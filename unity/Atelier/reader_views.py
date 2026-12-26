"""Render the paper-reader model sheets and optional card portraits in Blender 5.3."""

import argparse
import math
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

import blf
import bpy
import imbuf
import numpy as np
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
MODELS = HERE.parent / "Assets/Embodiment/Resources/Models3D"
NAMES = ("Student", "Lion", "Deer", "Lotus", "Fox", "Panda", "Pilot", "Ajian3D")
VIEWS = ("Front", "Three-quarter", "Profile", "Back", "Top")
CELL = 288
HEADER = 108
GUTTER = 175


def load_reader(name):
    if name == "Ajian3D":
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=str(MODELS / "student_ajian.bytes"), disable_bone_shape=True)
        # The glTF cast faces +Y in Blender. Paper hinges face -Y.
        for obj in bpy.context.scene.objects:
            if obj.parent is None:
                obj.matrix_world = Matrix.Rotation(math.pi, 4, "Z") @ obj.matrix_world
    else:
        stem = name if name == "Student" else "Classmate" + name
        bpy.ops.wm.open_mainfile(filepath=str(HERE / "Models" / (stem + ".blend")))
        if name == "Student":
            # Show the classic scarf. Omit the optional backpack and lantern.
            for part in ("Paper backpack", "Bamboo handle", "Suspension and rims",
                         "Folded amber lantern", "Silk knot"):
                bpy.data.objects[part].hide_render = True
    bpy.context.view_layer.update()


def studio(samples):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.render.use_persistent_data = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.film_transparent = True
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new("Reading room")
    scene.world.color = (.76, .77, .81)
    scene.view_settings.view_transform = "Standard"
    for at, energy in [((-1.6, -2.4, 2.7), 122), ((1.2, 1.3, 2.5), 95), ((2, -2, 1), 31)]:
        bpy.ops.object.light_add(type="AREA", location=at)
        lamp = bpy.context.object
        lamp.data.energy = energy
        lamp.data.shape = "DISK"
        lamp.data.size = 2
        lamp.rotation_euler = (Vector((0, 0, .6)) - lamp.location).to_track_quat("-Z", "Y").to_euler()
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    return scene


def render(scene, path, angle, pixels=CELL, width=1.245, center=(0, 0, .57)):
    eye = scene.camera
    eye.data.ortho_scale = width
    # At the pole keep screen-up aligned with the back of the head.
    if angle is None:
        eye.rotation_euler = (0, 0, 0)
    else:
        eye.rotation_euler = (math.pi / 2, 0, math.radians(angle))
    eye.location = Vector(center) + eye.rotation_euler.to_matrix() @ Vector((0, 0, 4))
    scene.render.resolution_x = scene.render.resolution_y = pixels
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def label(sheet, x, baseline, title, size, color):
    with blf.bind_imbuf(0, sheet):
        blf.size(0, size)
        blf.color(0, *color, 1)
        blf.position(0, x, sheet.size[1] - baseline, 0)
        blf.draw_buffer(0, title)


def board(names, mask):
    views = VIEWS[:-1] if mask else VIEWS
    sheet = imbuf.new((GUTTER + CELL * len(views), HEADER + CELL * len(names)))
    with sheet.with_buffer(write=True) as buffer:
        canvas = np.asarray(buffer)[::-1]
        canvas[:] = (0, 0, 0, 255) if mask else (250, 247, 239, 255)
        if not mask:
            canvas[HEADER + CELL::CELL] = (218, 222, 217, 255)
        canvas[:HEADER] = (25, 52, 66, 255)
        canvas[HEADER:, :GUTTER] = (30, 67, 77, 255)
    title = "Silhouettes" if mask else "Five views"
    label(sheet, 24, 42, f"Paper readers     /     {title}", 28, (1, 1, 1))
    ink = (.67, .88, .83)
    label(sheet, sheet.size[0] - 374, 40, "ORTHOGRAPHIC    /    1.245 m per cell", 18, ink)
    for col, view in enumerate(views):
        label(sheet, GUTTER + col * CELL + 36, 88, view, 21, ink)
    for row, name in enumerate(names):
        y = HEADER + row * CELL + CELL // 2
        label(sheet, 24, y - 10, f"{row + 1:02d}", 17, ink)
        label(sheet, 24, y + 22, "Ajian" if name == "Student" else name, 23, (1, 1, 1))
    return sheet


def place(sheet, col, row, rgba, mask):
    x, y = GUTTER + col * CELL, HEADER + row * CELL
    with sheet.with_buffer(write=True) as buffer:
        dest = np.asarray(buffer)[::-1][y:y + CELL, x:x + CELL, :3]
        # These are opaque meshes. Coverage comes from the geometry, never luminance.
        alpha = rgba[:, :, 3:]
        if mask:
            dest[:] = alpha
        else:
            dest[:] = dest + (rgba[:, :, :3] - dest) * (alpha / 255)


def build(args):
    out = args.out.resolve()
    out.mkdir(parents=True, exist_ok=True)
    if args.portraits:
        (out / "portraits").mkdir(exist_ok=True)
    names = args.names or NAMES
    color, masks = board(names, False), board(names, True)
    with TemporaryDirectory(dir=out) as work:
        frame = Path(work) / "frame.png"
        for row, name in enumerate(names):
            load_reader(name)
            scene = studio(args.samples)
            for col, angle in enumerate((0, 45, 90, 180, None)):
                render(scene, frame, angle)
                tile = imbuf.load(str(frame))
                with tile.with_buffer() as pixels:
                    rgba = np.asarray(pixels)[::-1].astype(np.float32)
                tile.free()
                place(color, col, row, rgba, False)
                if col < 4:
                    place(masks, col, row, rgba, True)
            if args.portraits:
                render(scene, out / "portraits" / (name + ".png"), 0, 256, 1.175)
    for sheet, filename in [(color, "views.png"), (masks, "silhouettes.png")]:
        imbuf.write(sheet, filepath=str(out / filename))
        sheet.free()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--portraits", action="store_true")
    parser.add_argument("--samples", type=int, default=8)
    parser.add_argument("--names", nargs="+", choices=NAMES)
    build(parser.parse_args(sys.argv[sys.argv.index("--") + 1:]))
