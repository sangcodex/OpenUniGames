"""Numerical parts of the actor bake. Input arrays are scene-linear, bottom row first."""

from __future__ import annotations

import json
import re
import struct

import numpy as np

MASK_NAME = "OpenCampus.Surface.v1"


# Scalar roughness and maximum warm-wrap response. Thickness modulates the latter.
SURFACES = {
    "vinyl": (0.36, 0.95),
    "skin": (0.38, 1.0),
    "fur": (0.54, 0.70),
    "cloth": (0.78, 0.10),
    "fabric": (0.78, 0.10),
    "sole": (0.68, 0.03),
    "leather": (0.48, 0.04),
    "metal": (0.22, 0.0),
    "glass": (0.10, 0.0),
    "eye": (0.17, 0.0),
    "hair": (0.48, 0.06),
    "mouth": (0.38, 0.45),
}


def surface_for(name: str, override: str | None = None) -> tuple[float, float] | None:
    """Explicit Blender material tags win over whole words in the material name."""
    if override is not None:
        if override not in SURFACES:
            raise ValueError(f"{name}: unknown oc_surface {override!r}")
        return SURFACES[override]
    for token in re.split("[^a-z]+", name.lower()):
        if token in SURFACES:
            return SURFACES[token]
    return None


def srgb(linear: np.ndarray) -> np.ndarray:
    """Encode only base color for the byte image writer. Never gamma encode data maps."""
    x = np.clip(linear, 0.0, 1.0)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1.0 / 2.4) - 0.055)


def bleed_indices(covered: np.ndarray, pixels: int) -> np.ndarray:
    """Extend all maps from the same interior donor. Never wrap to the opposite edge."""
    if pixels < 0 or covered.ndim != 2 or not np.any(covered):
        raise ValueError("Expected a non-empty UV coverage mask and non-negative margin")
    ids = np.arange(covered.size, dtype=np.int32).reshape(covered.shape)
    ids[~covered] = -1
    for _ in range(pixels):
        # One Chebyshev step. Resolve equal-distance ties deterministically.
        neighbors = ids.copy()
        np.maximum(neighbors[1:], ids[:-1], out=neighbors[1:])
        np.maximum(neighbors[:-1], ids[1:], out=neighbors[:-1])
        spread = neighbors.copy()
        np.maximum(spread[:, 1:], neighbors[:, :-1], out=spread[:, 1:])
        np.maximum(spread[:, :-1], neighbors[:, 1:], out=spread[:, :-1])
        np.copyto(ids, spread, where=ids < 0)
    return ids


def extend(data: np.ndarray, donors: np.ndarray, background: tuple[float, ...]) -> np.ndarray:
    """Fill gutters, without letting a negative donor index sample the final texel."""
    result = data.reshape(-1, data.shape[-1])[donors]
    result[donors < 0] = background
    return result


def tangent_rgb(rgb: np.ndarray) -> np.ndarray:
    """Normalize valid OpenGL +Y tangent vectors and neutralize back-facing cage hits."""
    v = rgb * 2.0 - 1.0
    v[v[..., 2] <= 0.0] = (0.0, 0.0, 1.0)
    return 0.5 + 0.5 * v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-8)


def pack_mask(bent: np.ndarray, surface: np.ndarray) -> np.ndarray:
    """Linear R=openness, G=roughness, B=signed curvature, A=thin-surface response."""
    occlusion, pointiness, interior = np.moveaxis(bent[..., :3], -1, 0)
    roughness, wrap, metal = np.moveaxis(surface[..., :3], -1, 0)
    # The inside AO probe is open in thick regions and occluded near a back wall.
    thin = 1.0 - np.clip(interior, 0.0, 1.0)
    response = wrap * (1.0 - metal) * (0.20 + 0.80 * thin)
    return np.stack((
        np.clip(occlusion, 0.0, 1.0),
        np.clip(roughness, 0.05, 1.0),
        np.clip(0.5 + 6.0 * (pointiness - 0.5), 0.0, 1.0),
        np.clip(response, 0.0, 1.0),
    ), axis=-1)


def apply_regions(surface: np.ndarray, layout: dict) -> None:
    """Paint rectangular material cells, in atlas pixels measured from bottom left."""
    extent = layout["size"]
    if type(extent) is not int or extent <= 0:
        raise ValueError("Specify a positive integer region reference size")
    height, width = surface.shape[:2]
    for profile, left, bottom, right, top in layout["regions"]:
        if profile not in SURFACES:
            raise ValueError(f"Unknown atlas surface {profile!r}")
        if not (0 <= left < right <= extent and 0 <= bottom < top <= extent):
            raise ValueError(f"Invalid rectangle for {profile!r}")
        x0, x1 = round(left * width / extent), round(right * width / extent)
        y0, y1 = round(bottom * height / extent), round(top * height / extent)
        if x1 <= x0 or y1 <= y0:
            raise ValueError(f"Sub-pixel region for {profile!r}")
        surface[y0:y1, x0:x1, :3] = (*SURFACES[profile], float(profile == "metal"))


def reduce_mask(mask: np.ndarray, size: int) -> np.ndarray:
    """Box filter data *after* bleed, never alpha-composite the thickness channel."""
    height, width, channels = mask.shape
    if height != width or size < 1 or height % size:
        raise ValueError("Mask size must evenly divide bake resolution")
    ratio = height // size
    if ratio == 1:
        return mask
    return mask.reshape(size, ratio, size, ratio, channels).mean(axis=(1, 3))


def embed_mask(glb: bytes, png: bytes) -> bytes:
    """Attach an unmodified RGBA PNG to a fresh, single-material Blender GLB.

    R is standard glTF occlusion. Feeding a channel separator to the exporter can
    re-encode the image and lose GBA. Append the original PNG after all mesh data
    instead so vertex, skin and morph accessors retain their original offsets.
    """
    if len(png) < 26 or not png.startswith(b"\x89PNG\r\n\x1a\n") or png[24:26] != b"\x08\x06":
        raise ValueError("Expected an 8-bit RGBA PNG")
    if len(glb) < 28 or glb[:12] != struct.pack("<4sII", b"glTF", 2, len(glb)):
        raise ValueError("Expected a Blender GLB 2.0 export")
    length, kind = struct.unpack_from("<I4s", glb, 12)
    end = 20 + length
    if kind != b"JSON" or length % 4 or end + 8 > len(glb):
        raise ValueError("Invalid GLB JSON chunk")
    data = glb[end + 8:]
    if len(data) % 4 or glb[end:end + 8] != struct.pack("<I4s", len(data), b"BIN\0"):
        raise ValueError("Expected one aligned GLB buffer")
    doc = json.loads(glb[20:end])
    if len(doc["buffers"]) != 1 or len(doc["materials"]) != 1 or "occlusionTexture" in doc["materials"][0]:
        raise ValueError("Expected one local buffer and one material without occlusion")
    doc["materials"][0]["occlusionTexture"] = {"index": len(doc["textures"])}
    doc["textures"].append({"name": MASK_NAME, "source": len(doc["images"])})
    doc["images"].append({"name": MASK_NAME, "mimeType": "image/png", "bufferView": len(doc["bufferViews"])})
    doc["bufferViews"].append({"buffer": 0, "byteOffset": len(data), "byteLength": len(png)})
    doc["buffers"][0]["byteLength"] = len(data) + len(png)
    meta = json.dumps(doc, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    meta += b" " * (-len(meta) % 4)
    data += png + b"\0" * (-len(png) % 4)
    header = struct.pack("<4sIII4s", b"glTF", 2, 28 + len(meta) + len(data), len(meta), b"JSON")
    return header + meta + struct.pack("<I4s", len(data), b"BIN\0") + data
