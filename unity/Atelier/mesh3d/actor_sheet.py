"""Orthographic Cycles proofs for blender_actor_qa.py. Requires Blender 5.3."""
from __future__ import annotations

import math
from pathlib import Path
from tempfile import TemporaryDirectory

import blf
import bpy
import imbuf
import numpy as np
from mathutils import Matrix, Quaternion, Vector

# Axes are in the character's bind frame (Blender +Y forward, +Z up).
# A delta on a child follows its parent. Always start from the bind pose.
POSES = (
    ("Reach", 0, (("LeftUpperArm", "Y", 115), ("RightUpperArm", "Y", -115))),
    ("High step", 55, (("LeftUpperLeg", "X", 93), ("LeftLowerLeg", "X", -95),
                       ("RightLowerArm", "X", 120), ("LeftUpperArm", "X", -25))),
    ("Seated", -55, (("LeftUpperLeg", "X", 90), ("RightUpperLeg", "X", 90),
                     ("LeftLowerLeg", "X", -93), ("RightLowerLeg", "X", -93),
                     ("LeftUpperArm", "X", 40), ("RightUpperArm", "X", 40))),
    ("Twist 45°", 0, (("Chest", "Z", 45), ("LeftLowerArm", "X", 95))),
)
LEGACY = {"LeftUpperArm": "ArmL", "RightUpperArm": "ArmR",
          "LeftUpperLeg": "LegL", "RightUpperLeg": "LegR"}
CELL = 300
HEADER = 86
FOOTER = 54
STEEL = (0.09, 0.22, 0.30)
TEAL = (0.02, 0.40, 0.40)


def stress_poses(meshes):
    """Characters with an egg/bean silhouette can have empty arm and leg groups."""
    weighted = {mesh.vertex_groups[g.group].name for mesh in meshes
                for v in mesh.data.vertices for g in v.groups if g.weight > 0.1}
    poses = list(POSES)
    if not weighted.intersection({"ArmL", "LeftUpperArm", "ArmR", "RightUpperArm"}):
        poses[0] = ("Lean", 0, (("Chest", "Y", 25), ("Head", "Y", -12)))
    if not weighted.intersection({"LegL", "LeftUpperLeg", "LegR", "RightUpperLeg"}):
        poses[1] = ("Bow", 55, (("Chest", "X", -30), ("Head", "X", -12)))
        poses[2] = ("Look up", -55, (("Chest", "X", 15), ("Head", "X", 25)))
    return poses


def pose(rig, rotations=()):
    """Apply a pose to either the original nine-joint cast or the articulated rig."""
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    for name, axis, angle in rotations:
        bone = rig.pose.bones.get(name) or rig.pose.bones.get(LEGACY.get(name, ""))
        if bone is None:
            continue  # Originals have no knee or elbow.
        bind = (rig.matrix_world @ bone.bone.matrix_local).to_quaternion()
        turn = Matrix.Rotation(math.radians(angle), 3, axis).to_quaternion()
        delta = bind.inverted() @ turn @ bind
        bone.rotation_mode = "QUATERNION"
        bone.rotation_quaternion = delta
        twist = rig.pose.bones.get(name + "Twist")
        if twist:
            twist.rotation_mode = "QUATERNION"
            twist.rotation_quaternion = Quaternion().slerp(delta, 0.5)
    bpy.context.view_layer.update()


def points(objects):
    """Read evaluated positions, including skinning, in world space."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    chunks = []
    for obj in objects:
        evaluated = obj.evaluated_get(depsgraph)
        positions = np.empty(len(evaluated.data.vertices) * 3, dtype=np.float32)
        evaluated.data.vertices.foreach_get("co", positions)
        world = np.asarray(evaluated.matrix_world)
        chunks.append(positions.reshape(-1, 3) @ world[:3, :3].T + world[:3, 3])
    return np.concatenate(chunks)


def _studio(scene, center, height, samples):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.render.use_persistent_data = True
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.world = bpy.data.worlds.new("Studio")
    scene.world.color = (0.72, 0.72, 0.72)
    for offset, power in [((1.5, 1.7, 2.1), 105), ((-2, -1.5, 1.9), 115),
                          ((-1.3, 2, 0.5), 40)]:
        bpy.ops.object.light_add(type="AREA", location=center + Vector(offset) * height)
        light = bpy.context.object
        light.data.energy = power * height**2
        light.data.shape = "DISK"
        light.data.size = 1.9 * height
        light.rotation_euler = (center - light.location).to_track_quat("-Z", "Y").to_euler()
    bpy.ops.object.camera_add()
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    scene.camera.data.clip_start = height * 0.01
    scene.camera.data.clip_end = height * 20


def _camera_rotation(degrees):
    angle = math.radians(degrees)
    return Vector((math.sin(angle), -math.cos(angle), -0.04)).to_track_quat("-Z", "Y")


def _fit(coords, angle):
    axes = np.asarray(_camera_rotation(angle).to_matrix())
    projected = coords @ axes
    mid = (projected.min(0) + projected.max(0)) * 0.5
    return Vector(axes @ mid), float(np.ptp(projected[:, :2], axis=0).max() * 1.10)


def _label(image, x, y, text, size=18, color=STEEL):
    with blf.bind_imbuf(0, image):
        blf.size(0, size)
        blf.position(0, x, image.size[1] - y, 0)
        blf.color(0, *color, 1.0)
        blf.draw_buffer(0, text)


def _render(scene, image, x, y, pixels, angle, target, width):
    camera = scene.camera
    camera.rotation_euler = _camera_rotation(angle).to_euler()
    camera.location = target + _camera_rotation(angle) @ Vector((0, 0, width * 3))
    camera.data.ortho_scale = width
    scene.render.resolution_x = scene.render.resolution_y = pixels
    bpy.ops.render.render(write_still=True)
    tile = imbuf.load(scene.render.filepath)
    with tile.with_buffer() as src, image.with_buffer(write=True) as dst:
        rgba = np.asarray(src).astype(np.float32)
        alpha = rgba[:, :, 3:] / 255
        base = np.asarray(dst)[image.size[1] - y - pixels:image.size[1] - y, x:x + pixels, :3]
        base[:] = rgba[:, :, :3] * alpha + base * (1 - alpha)
    tile.free()


def render_sheet(path: Path, stats, samples: int):
    """Compose eight equal-scale views, a close-up and four pose proofs as a PNG."""
    scene = bpy.context.scene
    meshes = [o for o in scene.objects if o.type == "MESH"]
    rig = next(o for o in scene.objects if o.type == "ARMATURE")
    pose(rig)
    xyz = points(meshes)
    height = float(np.ptp(xyz[:, 2]))
    center = Vector((xyz.min(0) + xyz.max(0)) * 0.5)
    face = scene.objects.get("Socket_Face")
    face_z = face.matrix_world.translation.z if face else center.z + height * 0.22
    _studio(scene, center, height, samples)
    image = imbuf.new((6 * CELL, 3 * CELL + HEADER + FOOTER))
    with image.with_buffer(write=True) as buffer:
        canvas = np.asarray(buffer)[::-1]
        canvas[:] = (248, 248, 246, 255)
        canvas[:HEADER] = (22, 48, 63, 255)
        canvas[-FOOTER:] = (232, 237, 236, 255)
        canvas[HEADER:HEADER + 2 * CELL, 4 * CELL:] = (229, 240, 239, 255)
        canvas[HEADER + 2 * CELL:-FOOTER, :4 * CELL] = (245, 240, 230, 255)
        for n in range(1, 5):
            canvas[HEADER:-FOOTER, CELL * n - 2:CELL * n + 2] = 255
        canvas[HEADER + CELL - 2:HEADER + CELL + 2, :4 * CELL] = 255
        canvas[HEADER + 2 * CELL - 2:HEADER + 2 * CELL + 2] = 255
    _label(image, 28, 54, path.stem, 34, (1, 1, 1))
    _label(image, 4 * CELL + 24, 51, "ORIGAMI CAMPUS     /     CHARACTER PROOF", 21, (0.68, 0.87, 0.84))
    with TemporaryDirectory(prefix="actor-proof-") as tmp:
        scene.render.filepath = str(Path(tmp) / "frame.png")
        views = [_fit(xyz, i * 45) for i in range(8)]
        scale = max(size for _, size in views)
        for i, (target, _) in enumerate(views):
            x, y = i % 4 * CELL, HEADER + i // 4 * CELL
            _render(scene, image, x + 20, y + 4, CELL - 40, i * 45, target, scale)
            _label(image, x + 18, y + CELL - 14, f"{i * 45:03d}°", color=TEAL)
        # A curled tail can shift the bounding box away from the face.
        crown = xyz[(xyz[:, 2] > face_z - height * 0.08) & (xyz[:, 1] > center.y)]
        if len(crown):
            center.x = (crown[:, 0].min() + crown[:, 0].max()) / 2
        center.z = face_z
        _render(scene, image, 4 * CELL + 4, HEADER + 4, 2 * CELL - 8, 0, center, height * 0.65)
        _label(image, 4 * CELL + 20, HEADER + 32, "FACE", color=TEAL)
        y = HEADER + 2 * CELL
        for i, (title, angle, rotations) in enumerate(stress_poses(meshes)):
            pose(rig, rotations)
            target, scale = _fit(points(meshes), angle)
            _render(scene, image, i * CELL + 20, y + 4, CELL - 40, angle, target, scale)
            _label(image, i * CELL + 18, y + CELL - 14, title)
        pose(rig)
    x = 4 * CELL + 28
    _label(image, x, y + 42, "ASSET METRICS", 20, TEAL)
    for i, (key, value) in enumerate(stats.items()):
        _label(image, x, y + 90 + i * 36, key, 20)
        _label(image, x + 290, y + 90 + i * 36, value, 20)
    _label(image, 25, image.size[1] - 19,
           "000°   Unity −Z     /     Orthographic     ·     45° intervals     /     Pose frames fitted individually")
    _label(image, 4 * CELL + 26, image.size[1] - 19, f"Blender {bpy.app.version_string}    ·    Cycles    ·    {samples} spp")
    imbuf.write(image, filepath=str(path))
    image.free()
