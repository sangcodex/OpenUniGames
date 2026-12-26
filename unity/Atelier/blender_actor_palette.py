"""Compare exported actors under the same white lights against an 18% gray surround."""

from __future__ import annotations

import argparse
import colorsys
import json
import sys
from math import ceil
from pathlib import Path
from tempfile import TemporaryDirectory

import blf
import bpy
import imbuf
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from blender_bake_actor import get_mesh, load_file, original_color

TILE = 240
WIDTH = TILE + TILE // 2 + 12
HEIGHT = TILE + 68


def sample(image, reference: list) -> dict:
    """Compare a 3x3 median in the unlit 8-bit base image, never in a lit screenshot."""
    u, v, target = reference
    expected = bytes.fromhex(target)
    if len(expected) != 3 or not (0 <= u < 1 and 0 <= v < 1) or image.is_float:
        raise ValueError("Expected [u, v, 'RRGGBB'] on an sRGB byte image")
    w, h = image.size
    x, y = int(w * u), int(h * v)
    pixels = np.empty((h, w, 4), np.float32)
    image.pixels.foreach_get(pixels.ravel())
    block = pixels[max(0, y - 1):y + 2, max(0, x - 1):x + 2, :3]
    actual = np.median(block, axis=(0, 1))
    rgb = np.rint(255 * actual).astype(int)
    linear = np.where(actual <= 0.04045, actual / 12.92, ((actual + 0.055) / 1.055) ** 2.4)
    return {
        "uv": [u, v], "target": target.upper(), "actual": bytes(rgb.tolist()).hex().upper(),
        "delta": int(np.max(np.abs(rgb - list(expected)))),
        "luminance": round(float(linear @ [0.2126, 0.7152, 0.0722]), 4),
        "saturation": round(float(colorsys.rgb_to_hsv(*actual)[1]), 4),
    }


def text(image, x: int, y: int, message: str, size: int) -> None:
    with blf.bind_imbuf(0, image):
        blf.size(0, size)
        blf.position(0, x, image.size[1] - y, 0)
        blf.color(0, 0.95, 0.95, 0.95, 1)
        blf.draw_buffer(0, message)


def render_row(scene, obj, sheet, x, y, samples):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 2
    scene.render.resolution_percentage = 100
    scene.render.use_persistent_data = True
    scene.render.dither_intensity = 0.0
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.world = bpy.data.worlds.new("18 percent")
    scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.18, 0.18, 0.18, 1)
    bounds = np.array([obj.matrix_world @ Vector(v) for v in obj.bound_box])
    center = Vector((bounds.max(axis=0) + bounds.min(axis=0)) * 0.5)
    scale = float(np.ptp(bounds, axis=0).max())
    bpy.ops.object.camera_add(location=center + Vector((0, 2.5, 0.07)) * scale)
    camera = scene.camera = bpy.context.object
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 1.10 * scale
    camera.rotation_euler = (center - camera.location).to_track_quat("-Z", "Y").to_euler()
    bpy.ops.object.light_add(type="AREA")
    light = bpy.context.object
    light.data.shape = "DISK"

    def tile(offset, power, radius, left, top, width):
        light.location = center + Vector(offset) * scale
        light.rotation_euler = (center - light.location).to_track_quat("-Z", "Y").to_euler()
        light.data.energy = power * scale**2
        light.data.size = radius * scale
        scene.render.resolution_x = scene.render.resolution_y = width
        bpy.ops.render.render(write_still=True)
        frame = imbuf.load(scene.render.filepath)
        with frame.with_buffer() as source, sheet.with_buffer(write=True) as target:
            np.asarray(target)[::-1][top:top + width, left:left + width] = np.asarray(source)[::-1]
        frame.free()

    tile((0.75, 2.0, 1.45), 56, 2.1, x, y, TILE)
    tile((1.7, 0.1, 0.6), 44, 0.85, x + TILE + 2, y, TILE // 2)
    tile((-0.35, -1.5, 0.85), 80, 1.4, x + TILE + 2, y + TILE // 2 + 2, TILE // 2)


def main(argv):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("files", nargs="+", type=Path)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--samples", type=int, default=16)
    parser.add_argument("--reference", type=Path, help='JSON mapping each stem to [u, v, "RRGGBB"]')
    parser.add_argument("--tolerance", type=int, default=5, help="Allowed absolute sRGB byte error")
    opts = parser.parse_args(argv)
    if not bpy.app.background or opts.samples < 1 or not 0 <= opts.tolerance <= 255:
        parser.error("Run in background with positive samples and a tolerance in [0,255]")
    if len({p.stem for p in opts.files}) != len(opts.files):
        parser.error("Use distinct file stems for the swatch report")
    refs = json.loads(opts.reference.read_text(encoding="utf-8")) if opts.reference else None
    cols = min(4, len(opts.files))
    sheet = imbuf.new((cols * WIDTH + 12, ceil(len(opts.files) / cols) * HEIGHT + 84))
    with sheet.with_buffer(write=True) as buffer:
        np.asarray(buffer)[:] = (41, 44, 47, 255)
    text(sheet, 14, 30, "Cast palette    /    18% gray", 22)
    text(sheet, 14, 56, "Soft key   ·   Side   /   Back", 16)
    if cols > 1:
        text(sheet, WIDTH, 30, f"Cycles   ·   Standard   ·   {opts.samples} spp", 18)
        if refs:
            text(sheet, WIDTH, 56, "Unlit swatches    /    Target   ·   Actual", 16)
    opts.out.mkdir(parents=True, exist_ok=True)
    readings = {}
    with TemporaryDirectory() as temp:
        for i, path in enumerate(opts.files):
            bpy.ops.wm.read_factory_settings(use_empty=True)
            obj = get_mesh(load_file(path), None, "low")
            bpy.context.scene.render.filepath = str(Path(temp) / "tile.png")
            x, y = 12 + (i % cols) * WIDTH, 76 + (i // cols) * HEIGHT
            render_row(bpy.context.scene, obj, sheet, x, y, opts.samples)
            y += TILE + 25
            text(sheet, x, y, path.stem, 18)
            if refs is None:
                continue
            row = readings[path.stem] = sample(original_color(obj), refs[path.stem])
            text(sheet, x, y + 23, f"#{row['actual']}    Y {row['luminance']:.2f}    S {row['saturation']:.2f}", 15)
            text(sheet, x + 272, y + 23, f"Delta {row['delta']}", 14)
            with sheet.with_buffer(write=True) as buffer:
                for j, key in enumerate(("target", "actual")):
                    left = x + 272 + 44 * j
                    np.asarray(buffer)[::-1][y - 16:y + 1, left:left + 42, :3] = list(bytes.fromhex(row[key]))
    imbuf.write(sheet, filepath=str(opts.out / "palette.png"))
    sheet.free()
    if readings:
        (opts.out / "swatches.json").write_text(json.dumps(readings, indent=2) + "\n", encoding="utf-8")
        if any(r["delta"] > opts.tolerance for r in readings.values()):
            raise ValueError("Out-of-tolerance palette. See swatches.json before publishing.")


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
