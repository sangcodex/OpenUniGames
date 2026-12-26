"""Generate eight small, original skinned GLBs for the AvatarImportAudit Editor check."""

from __future__ import annotations

import argparse
import json
import math
import struct
from copy import deepcopy
from pathlib import Path

import numpy as np

# Rigify's contiguous DEF-spine chain and Mixamo's prefixed naming exercise
# name detection. The VRM examples deliberately use opaque, repeated node names.
SPINE = ("hips", "spine", "chest", "upperChest", "neck", "neckTip", "head")
LIMBS = ("UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot")
MORPHS = ("happy", "angry", "sad", "blink")


def joint_name(family: str, bone: str) -> str:
    if family.startswith("vrm"):
        return "Joint"
    if bone in SPINE:
        i = SPINE.index(bone)
        if family == "rigify":
            return "DEF-spine" + (f".{i:03}" if i else "")
        return "mixamorig:" + ("Hips", "Spine", "Spine1", "Spine2", "Neck", "Neck1", "Head")[i]
    side = "Left" if bone.startswith("left") else "Right"
    i = LIMBS.index(bone[len(side):])
    if family == "rigify":
        return "DEF-" + ("upper_arm", "forearm", "hand", "thigh", "shin", "foot")[i] + "." + side[0]
    return "mixamorig:" + side + ("Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot")[i]


def vrm_metadata(family: str, bones: dict, mesh_node: int, spring: int) -> dict:
    ids = {name: node for name, node in bones.items() if name != "neckTip"}
    if family == "vrm0":
        return {"VRM": {
            "specVersion": "0.0", "exporterVersion": "Fixture 1",
            "meta": {"title": "Campus mannequin", "author": "OpenCampus", "licenseName": "CC0"},
            "humanoid": {"humanBones": [{"bone": k, "node": v} for k, v in ids.items()]},
            "blendShapeMaster": {"blendShapeGroups": [
                {"presetName": name, "binds": [{"mesh": 0, "index": i, "weight": 80 if i < 3 else 100}]}
                for i, name in enumerate(("joy", "angry", "sorrow", "blink"))
            ]},
            "secondaryAnimation": {"boneGroups": [{"bones": [spring], "center": -1, "stiffiness": 0.7}]}
        }}
    if family == "vrm1":
        return {
            "VRMC_vrm": {
                "specVersion": "1.0",
                "meta": {"name": "Campus mannequin", "authors": ["OpenCampus"],
                         "licenseUrl": "https://vrm.dev/licenses/1.0/"},
                "humanoid": {"humanBones": {k: {"node": v} for k, v in ids.items()}},
                "expressions": {"preset": {
                    name: {"morphTargetBinds": [{"node": mesh_node, "index": i, "weight": 0.8 if i < 3 else 1}]}
                    for i, name in enumerate(MORPHS)
                }},
            },
            "VRMC_springBone": {"specVersion": "1.0", "springs": [
                {"joints": [{"node": spring, "stiffness": 0.7}, {"node": spring + 1}]}
            ]},
        }
    return {}


def build(family: str, variant: int) -> tuple[dict, bytes]:
    # Only the generic glTF examples intentionally rotate their bind axes.
    axis = {"vrm0": 180, "vrm1": 0, "mixamo": 90 * variant, "rigify": -35 * variant}[family]
    angle = math.radians(axis)
    c, s = math.cos(angle), math.sin(angle)
    rotation = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    scale = ({"mixamo": 100, "rigify": 0.01}.get(family, 0.75) if variant else 1.0)
    offset = np.array((0.18, -0.21, 0.04)) * scale * variant
    down = math.radians(35 if variant and family in {"mixamo", "rigify"} else 0)
    nodes, centers, ids = [], [], {}

    def joint(name, parent, position):
        i = ids[name] = len(nodes)
        point = rotation @ (np.asarray(position) * scale) + offset
        local = point.copy()
        if parent:
            local -= centers[ids[parent]]
            nodes[ids[parent]].setdefault("children", []).append(i)
        centers.append(point)
        nodes.append({"name": joint_name(family, name), "translation": local.tolist()})

    for i, y in enumerate((0.78, 0.96, 1.10, 1.23, 1.31, 1.36, 1.49)):
        joint(SPINE[i], SPINE[i - 1] if i else None, (0, y, 0))
    for side, sign in (("left", 1), ("right", -1)):
        for i, distance in enumerate((0, 0.26, 0.5)):
            joint(side + LIMBS[i], side + LIMBS[i - 1] if i else "upperChest",
                  (sign * (0.21 + distance * math.cos(down)), 1.24 - distance * math.sin(down), 0))
        for i, y in enumerate((0.78, 0.44, 0.1)):
            joint(side + LIMBS[3 + i], side + LIMBS[2 + i] if i else "hips", (0.115 * sign, y, 0))

    # Build one skinned mesh from low-resolution ellipsoids. Each part has a
    # single joint, making inverse bind matrices and motion easy to inspect.
    positions, normals, joints, colors, faces = [], [], [], [], []
    ink, skin, white = (0.11, 0.16, 0.25), (0.99, 0.75, 0.52), (1.0, 0.96, 0.87)
    coat = (0.82, 0.34, 0.25) if variant else (0.10, 0.55, 0.54)
    changes = {name: [] for name in MORPHS}

    def part(bone, local, radius, tint, basis=None, feature=""):
        if basis is None:
            basis = np.eye(3)
        start = len(positions)
        i = ids[bone]
        for ring in range(9):
            theta = math.pi * ring / 8
            for j in range(12 if 0 < ring < 8 else 1):
                phi = math.pi * j / 6
                n = np.array([math.sin(theta) * math.cos(phi), math.cos(theta), math.sin(theta) * math.sin(phi)])
                positions.append(centers[i] + rotation @ (basis @ (n * radius) + local) * scale)
                normals.append(rotation @ basis @ (n / radius))
                joints.append([i, 0, 0, 0])
                colors.append(tint)
                for name in MORPHS:
                    dy = 0.0
                    if feature == "mouth" and name in ("happy", "sad"):
                        dy = (0.04 if name == "happy" else -0.04) * (n[0] ** 2 - 0.33)
                    if feature == "brow" and name == "angry":
                        dy = np.sign(local[0]) * n[0] * 0.03
                    if feature == "eye" and name == "blink":
                        dy = -n[1] * radius[1] * 0.94
                    changes[name].append((0, dy * scale, 0))
        for j in range(12):
            a, b = start + 1 + j, start + 1 + (j + 1) % 12
            faces.extend(((start, b, a), (start + 85, a + 72, b + 72)))
            for k in range(0, 72, 12):
                faces.extend(((a + k, b + k, a + k + 12), (b + k, b + k + 12, a + k + 12)))

    part("hips", (0, 0, 0), (0.21, 0.14, 0.14), ink)
    part("spine", (0, 0, 0), (0.23, 0.20, 0.16), coat)
    part("chest", (0, 0.02, 0), (0.235, 0.22, 0.16), coat)
    part("chest", (0, 0.19, 0), (0.146, 0.065, 0.13), white)
    for y in (0.10, 0.0, -0.10):
        part("chest", (0, y, 0.14), (0.018, 0.018, 0.026), white)
    for key in (k for k in ids if k not in SPINE):
        i = ids[key]
        if key.endswith("Foot"):
            part(key, (0, 0, 0.04), (0.097, 0.10, 0.15), ink)
            part(key, (0, -0.061, 0.04), (0.095, 0.039, 0.14), white)
        elif key.endswith("Hand"):
            part(key, (0, 0, 0), (0.08, 0.077, 0.08), skin)
        else:
            along = rotation.T @ (centers[i + 1] - centers[i]) / scale
            y = along / np.linalg.norm(along)
            basis = np.array([[y[1], y[0], 0], [-y[0], y[1], 0], [0, 0, 1]])
            r = 0.075 if "Arm" in key else 0.095
            part(key, along / 2, (r, np.linalg.norm(along) / 2 + 0.055, r), coat if "Arm" in key else ink, basis)

    part("head", (0, 0.0, 0), (0.224, 0.215, 0.205), skin)
    part("head", (0, 0.127, -0.022), (0.239, 0.142, 0.222), ink)
    part("head", (0, -0.066, 0.187), (0.057, 0.010, 0.015), ink, feature="mouth")
    for sign in (-1, 1):
        part("head", (sign * 0.21, -0.026, 0.005), (0.041, 0.05, 0.036), skin)
        part("head", (sign * 0.083, 0.007, 0.185), (0.017, 0.028, 0.016), ink, feature="eye")
        part("head", (sign * 0.086, 0.054, 0.173), (0.031, 0.009, 0.017), ink, feature="brow")
        part("head", (sign * 0.12, -0.035, 0.162), (0.026, 0.014, 0.011), (0.98, 0.53, 0.40))

    blob, accessors, views = bytearray(), [], []

    def add(array, shape, bounds=False, index=False):
        values = np.asarray(array, dtype="<u2" if index else "<f4")
        raw = values.tobytes()
        views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(raw)})
        attr = {"bufferView": len(views) - 1, "count": len(values), "componentType": 5123 if index else 5126, "type": shape}
        if bounds:
            attr.update(min=values.min(axis=0).tolist(), max=values.max(axis=0).tolist())
        accessors.append(attr)
        blob.extend(raw + bytes(-len(raw) % 4))
        return len(accessors) - 1

    matrices = np.tile(np.eye(4), (len(nodes), 1, 1))
    matrices[:, 3, :3] = -np.array(centers)
    skin_data = {"joints": list(range(len(nodes))), "skeleton": 0, "inverseBindMatrices": add(matrices, "MAT4")}
    attributes = {
        "POSITION": add(positions, "VEC3", True),
        "NORMAL": add(normals / np.linalg.norm(normals, axis=1, keepdims=True), "VEC3"),
        "COLOR_0": add(colors, "VEC3"), "JOINTS_0": add(joints, "VEC4", index=True),
        "WEIGHTS_0": add([[1, 0, 0, 0]] * len(positions), "VEC4"),
    }
    primitive = {"attributes": attributes, "indices": add(np.ravel(faces), "SCALAR", index=True), "material": 0}
    if family.startswith("vrm"):
        primitive["targets"] = [{"POSITION": add(changes[name], "VEC3", True)} for name in MORPHS]
    spring = len(nodes)
    nodes[ids["head"]]["children"] = [spring]
    nodes.extend([{"name": "Strand", "children": [spring + 1]}, {"name": "Tip", "translation": [0, 0.1 * scale, 0]}])
    body = len(nodes)
    nodes.append({"mesh": 0, "skin": 0, "name": "Body"})
    doc = {
        "asset": {"version": "2.0", "generator": "OpenCampus avatar import fixture"},
        "scene": 0, "scenes": [{"nodes": [0, body]}], "nodes": nodes, "skins": [skin_data],
        "meshes": [{"primitives": [primitive]}], "materials": [{"pbrMetallicRoughness": {"metallicFactor": 0}}],
        "buffers": [{"byteLength": len(blob)}], "bufferViews": views, "accessors": accessors,
    }
    ext = vrm_metadata(family, ids, body, spring)
    if ext:
        doc.update(extensionsUsed=list(ext), extensions=ext)
    return doc, bytes(blob)


def pack(doc: dict, binary: bytes) -> bytes:
    text = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    text += b" " * (-len(text) % 4)
    return (struct.pack("<4sIII4s", b"glTF", 2, 28 + len(text) + len(binary), len(text), b"JSON") + text
            + struct.pack("<I4s", len(binary), b"BIN\0") + binary)


def edge_cases(directory: Path):
    """Keep all test data out of Assets, including invalid binaries."""
    reject = directory / "reject"
    reject.mkdir(exist_ok=True)
    doc, blob = build("vrm1", 0)
    (reject / "singular-bind.glb").write_bytes(pack(doc, bytes(64) + blob[64:]))
    weights = doc["bufferViews"][5]["byteOffset"]
    (reject / "unweighted.glb").write_bytes(pack(doc, blob[:weights] + bytes(16) + blob[weights + 16:]))
    (reject / "truncated.glb").write_bytes(pack(doc, blob)[:-4])
    duplicate = pack(doc, blob).replace(b'"version":"2.0","generator"', b'"version":"2.0","version"  ')
    assert len(duplicate) == len(pack(doc, blob)) and duplicate != pack(doc, blob)
    (reject / "duplicate.glb").write_bytes(duplicate)
    cases = [
        ("external", ["buffers", 0, "uri"], "https://example.invalid/model.bin"),
        ("overflow", ["accessors", 1, "count"], 2**64),
        ("missing", ["meshes", 0, "primitives", 0, "attributes", "POSITION"], None),
        ("negative", ["scenes", 0, "nodes", 0], -1),
        ("bad-index", ["meshes", 0, "primitives", 0, "indices"], 99),
        ("bad-extent", ["bufferViews", 0, "byteLength"], len(blob) + 1),
        ("bad-texture", ["textures"], [{"source": 1}]),
        ("bad-material", ["materials", 0, "pbrMetallicRoughness", "roughnessFactor"], 2),
        ("bad-bounds", ["accessors", 1, "max"], [-20, -20, -20]),
        ("upside-down", ["nodes", 6, "translation"], [0, -1, 0]),
        ("cycle", ["nodes", 6, "children"], [0]),
        ("bad-skin", ["skins", 0, "joints", 0], 100),
        ("bad-spring", ["extensions", "VRMC_springBone", "springs", 0, "joints", 0, "node"], 100),
        ("bad-morph", ["extensions", "VRMC_vrm", "expressions", "preset", "happy", "morphTargetBinds", 0, "index"], 9),
    ]
    for name, path, replacement in cases:
        copy = entry = deepcopy(doc)
        for key in path[:-1]:
            entry = entry[key]
        if replacement is None:
            del entry[path[-1]]
        else:
            entry[path[-1]] = replacement
        (reject / f"{name}.glb").write_bytes(pack(copy, blob))

    for family in ("mixamo", "rigify"):
        doc, blob = build(family, 0)
        doc["nodes"][6]["translation"] = [0, -1, 0]
        (reject / f"{family}-upside-down.glb").write_bytes(pack(doc, blob))

    # 200 indexed triangles in the first primitive. A second healthy primitive
    # catches dilution of a per-primitive threshold by the global face count.
    positions = np.tile(np.array([[0, 0, 0], [1, 1, 0], [0, 0, 1]], dtype="<f4"), (202, 1))
    indices = np.arange(606, dtype="<u2")
    size = positions.nbytes + indices.nbytes
    static = {
        "asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}],
        "nodes": [{"mesh": 0}], "buffers": [{"byteLength": size}],
        "bufferViews": [{"buffer": 0, "byteLength": positions.nbytes},
                        {"buffer": 0, "byteOffset": positions.nbytes, "byteLength": indices.nbytes}],
        "accessors": [
            {"bufferView": 0, "count": 606, "componentType": 5126, "type": "VEC3", "min": [0, 0, 0], "max": [1, 1, 1]},
            {"bufferView": 1, "count": 600, "componentType": 5123, "type": "SCALAR"},
            {"bufferView": 1, "byteOffset": 12, "count": 600, "componentType": 5123, "type": "SCALAR"},
        ],
        "meshes": [{"primitives": [{"attributes": {"POSITION": 0}, "indices": a} for a in (1, 2)]}],
    }

    def emit(path):
        path.write_bytes(pack(static, positions.tobytes() + indices.tobytes()))

    def package(slug):
        dst = directory / "manual" / "Avatars" / slug
        dst.mkdir(parents=True, exist_ok=True)
        entry = {"slug": slug, "displayName": slug, "glbFile": f"{slug}.glb",
                 "kind": "avatar", "targetHeightMeters": 1.6, "locomotion": "HumanoidStylized"}
        (dst / "manifest.json").write_text(json.dumps(entry), encoding="utf-8")
        emit(dst / entry["glbFile"])

    package("static")
    doc, blob = build("vrm1", 0)
    presets = doc["extensions"]["VRMC_vrm"]["expressions"]["preset"]
    presets["blink"]["isBinary"] = True
    presets["happy"]["overrideBlink"] = "block"
    presets["angry"]["overrideBlink"] = "blend"
    (directory / "manual" / "binary.vrm").write_bytes(pack(doc, blob))
    positions[0] = positions[1]
    package("pole")
    positions[3] = positions[4]
    emit(reject / "too-many-poles.glb")
    positions[3] = 0
    indices[0] = 1
    emit(reject / "repeated-index.glb")
    indices[0] = 606
    emit(reject / "vertex-outside.glb")
    indices[0] = 0
    positions[0, 0] = np.nan
    emit(reject / "nonfinite.glb")
    positions[0] = 0
    positions[:, 1] = 0
    emit(reject / "flat.glb")
    positions[:] = 0
    emit(reject / "collapsed.glb")


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("directory", type=Path)
    directory = cli.parse_args().directory
    directory.mkdir(parents=True, exist_ok=True)
    for family in ("vrm0", "vrm1", "mixamo", "rigify"):
        suffix = "vrm" if family.startswith("vrm") else "glb"
        for variant in (0, 1):
            (directory / f"{family}_{variant}.{suffix}").write_bytes(pack(*build(family, variant)))
    edge_cases(directory)
