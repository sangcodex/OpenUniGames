"""Audit shape keys on the *imported* mesh, optionally rendering a Cycles sheet."""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import bpy
import imbuf
import numpy as np
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from blender_cast_faces import EYES, _areas


def check(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path), disable_bone_shape=True)
    bpy.context.view_layer.update()
    obj, = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    mesh = obj.data
    keys = mesh.shape_keys.key_blocks
    if list(keys.keys())[1:] != list(EYES) or any(k.value != 0 for k in keys[1:]):
        raise ValueError(f"{path.name}: shape names, order or default weights differ")
    poses = np.empty((len(keys), len(mesh.vertices), 3))
    for key, row in zip(keys, poses):
        data = np.empty(row.size, dtype=np.float32)
        key.data.foreach_get("co", data)
        row[:] = data.reshape(-1, 3)
    distances = np.linalg.norm(poses[1:] - poses[0], axis=2)
    if not np.isfinite(poses).all() or (distances.max(axis=1) < 1e-5).any():
        raise ValueError(f"{path.name}: non-finite or empty shape")
    mesh.calc_loop_triangles()
    tri = np.array([p.vertices[:] for p in mesh.loop_triangles])
    moved = (distances > 1e-6).any(axis=0)
    tri = tri[moved[tri].any(axis=1)]
    a, b, c = poses[0, tri].transpose(1, 0, 2)
    normal = np.cross(b-a, c-a)
    area = np.linalg.norm(normal, axis=1)
    if area.min() <= 0:
        raise ValueError("Degenerate rest triangle")
    projection = _areas(poses, tri, (normal / area[:, None])[:, None])
    minimum = float(np.min(projection/area[:, None, None, None]))
    if minimum <= 0:
        raise ValueError(f"{path.name}: inspect face folding during a crossfade ({minimum})")
    return keys, {"file": path.name, "shapes": list(EYES), "moving_vertices": int(moved.sum()),
                  "min_area_coefficient": round(minimum, 6)}


def render(path, keys, samples):
    # Reuse the studio and labels from the optional character QA tools.
    from mesh3d.actor_sheet import TEAL, _label, _studio, points

    scene = bpy.context.scene
    xyz = points([o for o in scene.objects if o.type == "MESH"])
    height = float(np.ptp(xyz[:, 2]))
    face = scene.objects["Socket_Face"].matrix_world.translation
    target = Vector((0., face.y*.64, face.z-height*.04))
    _studio(scene, target, height, samples)
    cell, header = 340, 74
    image = imbuf.new((5*cell, 6*cell+header))
    with image.with_buffer(write=True) as buffer:
        canvas = np.asarray(buffer)[::-1]
        canvas[:] = (247, 247, 244, 255)
        canvas[:header] = (22, 48, 63, 255)
        canvas[header+4*cell:] = (227, 238, 237, 255)
        for i in range(1, 6):
            canvas[header+cell*i-2:header+cell*i+2] = 255
            canvas[header:, cell*i-2:cell*i+2] = 255
    _label(image, 24, 49, path.stem, 32, (1, 1, 1))
    _label(image, 3*cell, 45, f"IMPORTED SHAPES      /      Cycles    ·    {samples} spp", 21, (.66, .9, .88))
    views = [(0, 0), (45, 0), (90, 0), (0, 30), (0, -30)]
    frames = [(s, a, p) for s in ("Neutral", "WinkTongue", "PuffedAngry", "BellyLaugh") for a, p in views]
    frames += [(s, 0, 0) for s in ("Blink", "Smile", "SideGlance", "ShockPanic", "MartialFocus",
                                    "MouthOpen", "LookLeft", "LookRight", "LookUp", "LookDown")]
    with TemporaryDirectory() as tmp:
        scene.render.filepath = str(Path(tmp) / "tile.png")
        camera = scene.camera
        camera.data.ortho_scale = height*.54
        pixels = cell-36
        scene.render.resolution_x = scene.render.resolution_y = pixels
        for i, (name, yaw, pitch) in enumerate(frames):
            for key in keys[1:]:
                key.value = float(key.name == name or (name == "Blink" and key.name.startswith("Blink_")))
            a, p = math.radians(yaw), math.radians(pitch)
            direction = Vector((math.sin(a)*math.cos(p), -math.cos(a)*math.cos(p), -math.sin(p)))
            camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
            camera.location = target - direction*height*2
            bpy.ops.render.render(write_still=True)
            tile = imbuf.load(scene.render.filepath)
            x, y = i%5*cell, header+i//5*cell
            with tile.with_buffer() as src, image.with_buffer(write=True) as dst:
                rgba = np.asarray(src).astype(np.float32)
                alpha = rgba[:, :, 3:] / 255
                top = image.size[1] - y - 4
                base = np.asarray(dst)[top-pixels:top, x+18:x+18+pixels, :3]
                base[:] = rgba[:, :, :3]*alpha + base*(1-alpha)
            tile.free()
            _label(image, x+18, y+cell-10, name, 18, TEAL)
            if i < 20:
                _label(image, x+cell-130, y+cell-10, f"{yaw:03}°    {pitch:+}°", 17)
    imbuf.write(image, filepath=str(path))
    image.free()


def main(argv):
    if not bpy.app.background:
        raise RuntimeError("Use a fresh background Blender process")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--render", action="store_true")
    parser.add_argument("--samples", type=int, default=8)
    parser.add_argument("assets", type=Path, nargs="+")
    args = parser.parse_args(argv)
    args.out.mkdir(parents=True, exist_ok=True)
    report = []
    for asset in args.assets:
        keys, row = check(asset)
        report.append(row)
        print(f"[FACE] {asset.name}: {row['min_area_coefficient']}", flush=True)
        if args.render:
            render(args.out / (asset.stem + ".png"), keys, args.samples)
    (args.out / "shapes.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:])
