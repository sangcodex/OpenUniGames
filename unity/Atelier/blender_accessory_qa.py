"""Measure and render the campus accessory fits in background Blender 5.3.

From unity, run:
    blender -b --factory-startup -t 3 --python-exit-code 1 \
        -P Atelier/blender_accessory_qa.py -- --out Build/Accessories
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

RESOURCES = Path(__file__).resolve().parents[1] / "Assets/Embodiment/Resources"
MODELS = RESOURCES / "Models3D"
SLOTS = {"hat": "HeadTop", "sign": "HandL", "glasses": "Face", "scarf": "Neck", "backpack": "Back"}
# glTFast reflects glTF X. Blender imports glTF -Z onto +Y and +Y onto +Z.
AXES = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))


def _vector(value):
    return Vector(tuple(value.get(c, 0.) for c in "xyz"))


def _load(path):
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(path.resolve()), disable_bone_shape=True)
    return [o for o in bpy.context.scene.objects if o not in before]


def _world(vertices, obj):
    coords = np.empty(len(vertices) * 3, dtype=np.float32)
    vertices.foreach_get("co", coords)
    matrix = np.asarray(obj.matrix_world)
    return coords.reshape(-1, 3) @ matrix[:3, :3].T + matrix[:3, 3]


def _placement(profile, name, h):
    data = profile[name]
    anchor = bpy.data.objects["Socket_" + SLOTS[name]].matrix_world.translation
    origin = anchor + AXES @ _vector(data["offset"]) * h
    x, y, z = np.radians(_vector(data.get("euler", {})))
    rotation = Matrix.Rotation(y, 3, "Y") @ Matrix.Rotation(x, 3, "X") @ Matrix.Rotation(z, 3, "Z")
    return origin, AXES @ rotation, h * data["size"]


def _prop(path, transform):
    origin, axes, size = transform
    objects = _load(path)
    points = np.vstack([_world(o.data.vertices, o) for o in objects if o.type == "MESH"])
    center = (points.min(0) + points.max(0)) * .5
    center[2] = points[:, 2].min()
    # Match DiyGlbLoader's ground and uniform height normalization.
    m = (Matrix.Translation(origin) @ (axes @ AXES.transposed()).to_4x4()
         @ Matrix.Scale(size / np.ptp(points[:, 2]), 4) @ Matrix.Translation(-Vector(center)))
    for obj in objects:
        if not obj.parent:
            obj.matrix_world = m @ obj.matrix_world
    bpy.context.view_layer.update()


def _measure(mesh, h, profile, props):
    points = _world(mesh.data.vertices, mesh)
    tree = BVHTree.FromPolygons(points.tolist(), [tuple(p.vertices) for p in mesh.data.polygons])

    def distance(point):
        return tree.find_nearest(point)[3] / h

    def local(xyz, name):
        pos, axes, scale = props[name]
        return (xyz - np.asarray(pos)) @ np.asarray(axes) / scale

    # Sample the lower gold trim on the original circular brim.
    pos, axes, size = props["hat"]
    gap = [distance(pos + axes @ Vector((1.034 * math.cos(a), .04, 1.034 * math.sin(a))) * size)
           for a in np.linspace(0, 2 * np.pi, 32, endpoint=False)]
    x, y, z = local(points, "hat").T
    plate = (np.abs(x) + np.abs(z) < 1.51) & (y > .76)

    pos, axes, size = props["sign"]
    flank = profile.get("flank", False)
    grip = pos + axes @ Vector((0., .038 if flank else .119, 0.)) * size
    x, y, z = local(points, "sign").T
    # A conservative box inside the rounded face. The grip should touch.
    badge = (np.abs(x) < .345) & (y > .305) & (y < .948) & (np.abs(z) < .086)

    origin, axes, _ = props["backpack"]
    back_gap = distance(origin)
    seated_gap = distance(origin + AXES @ Vector((0, .025, profile["seatedDepth"])) * h)
    origin, axes, size = props["glasses"]
    end = _vector(profile["temple"]) * h
    tips = [distance(origin + axes @ Vector((side * end.x, end.y, end.z))) for side in (-1, 1)]

    def lens_clearance(xyz):
        x, y, z = local(xyz, "glasses").T
        # Test inside both rims plus the bridge. The rear of the lens
        # lies 5% of its thickness in front of the holder origin.
        lens = (np.abs(x) - .5) ** 2 + y ** 2 < .38 ** 2
        bridge = (np.abs(x) < .22) & (np.abs(y - .046) < .04)
        samples = z[lens | bridge]
        if not len(samples):
            raise ValueError("No face under lenses")
        size = props["glasses"][2]
        return (samples.min() * size + .05 * max(.009, .22 * .33 * size)) / h

    clearances = {"rest": lens_clearance(points)}
    if mesh.data.shape_keys:
        for key in list(mesh.data.shape_keys.key_blocks)[1:]:
            clearances[key.name] = lens_clearance(_world(key.data, mesh))

    return {
        "brim_gap": float(np.median(gap)),
        "plate_intrusions": int(plate.sum()),
        "grip_to_surface": distance(grip),
        "badge_intrusions": int(badge.sum()),
        "temple_gap": max(tips),
        "lens_clearance": float(min(clearances.values())),
        "lens_worst_pose": min(clearances, key=clearances.get),
        "expressions_checked": len(clearances) - 1,
        "back_gap": back_gap,
        "seated_back_gap": seated_gap,
    }


def _failures(metrics, profile):
    # All distances are fractions of standing height. The handle has a
    # radius of roughly 7% of the sign height and may touch the skin.
    limits = {"brim_gap": .025, "plate_intrusions": 0, "temple_gap": .015,
              "grip_to_surface": .08 * profile["sign"]["size"], "badge_intrusions": 0,
              "back_gap": .005, "seated_back_gap": .005}
    failed = [key for key, limit in limits.items() if not 0 <= metrics[key] <= limit]
    if not metrics["lens_clearance"] >= .002:
        failed.append("lens_clearance")
    return failed


def _procedural(props, profile, h):
    # Use the same local dimensions as ActorSockets. Cylinder ends on rods
    # are flat in this preview. The game adds hemispherical caps.
    palette = {}

    def paint(code):
        obj = bpy.context.object
        if code not in palette:
            mat = bpy.data.materials.new(code)
            mat.use_nodes = True
            shader = mat.node_tree.nodes.get("Principled BSDF")
            rgb = tuple((b / 255.) ** 2.2 for b in bytes.fromhex(code))
            shader.inputs["Base Color"].default_value = (*rgb, 1.)
            shader.inputs["Roughness"].default_value = {"181B20": .14, "B8892D": .22}.get(code, .42)
            palette[code] = mat
        obj.data.materials.append(palette[code])
        for p in obj.data.polygons:
            p.use_smooth = len(p.vertices) <= 4
        return obj

    def point(xyz):
        return origin + axes @ Vector(xyz)

    def ball(xyz, radii, color):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, location=point(xyz))
        obj = paint(color)
        obj.scale = (radii[0], radii[2], radii[1])
        obj.rotation_euler = (axes @ AXES.transposed()).to_euler()

    def rod(start, end, radius, color):
        a, b = point(start), point(end)
        bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=radius, depth=(b - a).length,
                                            location=(a + b) / 2)
        paint(color).rotation_euler = (b - a).to_track_quat("Z", "Y").to_euler()

    origin, axes, size = props["glasses"]
    x, r = size * .5, size * .33
    thick, wire = max(.009, .22 * r), max(.004, .11 * r)
    z = -.55 * thick
    t = _vector(profile["temple"]) * h
    for side in (-1, 1):
        center = point((x * side, 0, z))
        bpy.ops.mesh.primitive_cylinder_add(vertices=22, radius=r, depth=thick, location=center)
        paint("181B20").rotation_euler.x = math.pi / 2
        bpy.ops.mesh.primitive_torus_add(major_radius=1.03 * r, minor_radius=wire, location=center,
                                        major_segments=24, minor_segments=10)
        paint("B8892D").rotation_euler.x = math.pi / 2
        hinge = (side * (x + 1.04 * r), .1 * r, z + .15 * thick)
        bend = (side * 1.025 * t.x, .1 * r, .44 * t.z)
        rod(hinge, bend, wire * .85, "B8892D")
        rod(bend, (side * t.x, t.y, t.z), wire * .85, "B8892D")
    rod((-x + .96 * r, .14 * r, z), (x - .96 * r, .14 * r, z), .9 * wire, "B8892D")

    origin, axes, size = props["backpack"]
    w = size * .5
    y, d = w * .78, w * .34
    ball((0, 0, d * .825), (w, y, d), "FFF4CF")
    ball((0, y * .38, d * 1.225), (.92 * w, .48 * y, .55 * d), "E6C78B")
    ball((0, y * .04, d * 1.635), (.22 * w, .22 * w, .28 * d), "E53C2A")
    charm = (.05 * w, -.45 * y, 1.905 * d)
    rod((0, y * .04, d * 1.815), charm, .024 * w, "E6C78B")
    ball(charm, (.12 * w, .14 * w, .2 * d), "E53C2A")

    origin, axes, size = props["scarf"]
    r = .5 * size
    width = min(.04 * h, .155 * r)
    depth = profile["neckDepth"] * h
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=width, location=origin,
                                    major_segments=24, minor_segments=12)
    paint("ED5031").scale.y = depth / size
    knot = Vector((-.42 * r, -.35 * width, -.475 * depth - .8 * width))
    ball(knot, (1.18 * width, 1.08 * width, 1.12 * width), "FFCC63")
    length = min(.18 * h, r)
    rod(knot, knot + length * Vector((.22, -.92, -.518)), .72 * width, "ED5031")
    rod(knot, knot + length * Vector((-.14, -.74, -.629)), .66 * width, "ED5031")


def _render(path, samples, face=None):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.max_bounces = 3
    scene.cycles.use_denoising = True
    scene.render.use_persistent_data = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.resolution_x = scene.render.resolution_y = 600
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new("Accessories")
    scene.world.color = (.82, .86, .92)
    bpy.context.view_layer.update()
    xyz = np.vstack([_world(o.data.vertices, o) for o in scene.objects if o.type == "MESH"])
    center = Vector((xyz.min(0) + xyz.max(0)) * .5)
    height = float(np.ptp(xyz[:, 2]))
    for offset, power in [((1.5, 1.7, 2.1), 105), ((-2, -1.5, 1.9), 115), ((-1.3, 2, .5), 40)]:
        bpy.ops.object.light_add(type="AREA", location=center + Vector(offset) * height)
        light = bpy.context.object
        light.data.energy, light.data.size = power * height ** 2, height * 1.9
        light.rotation_euler = (center - light.location).to_track_quat("-Z", "Y").to_euler()
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.type = "ORTHO"
    views = [("front", 0), ("profile", 70), ("back", 172)]
    if face is not None:
        views = [(f"angle-{deg:03d}", deg) for deg in range(0, 360, 45)]
        views.append(("face", 0))
    for view, degrees in views:
        a = math.radians(degrees)
        rotation = Vector((math.sin(a), -math.cos(a), -.08)).to_track_quat("-Z", "Y")
        axes = np.asarray(rotation.to_matrix())
        coords = xyz @ axes
        target = Vector(axes @ ((coords.min(0) + coords.max(0)) * .5))
        cam.rotation_euler = rotation.to_euler()
        cam.location = target + rotation @ Vector((0, 0, 3 * height))
        cam.data.ortho_scale = 1.08 * float(np.ptp(coords[:, :2], axis=0).max())
        if view == "face":
            cam.location = face + rotation @ Vector((0, 0, 3 * height))
            cam.data.ortho_scale = .62 * height
        scene.render.filepath = str(path / (view + ".png"))
        bpy.ops.render.render(write_still=True)


def inspect_actor(path, actor, profiles, out, samples, turntable=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objects = _load(path)
    mesh, = [o for o in objects if o.type == "MESH"]
    arm, = [o for o in objects if o.type == "ARMATURE"]
    row = profiles[(actor, arm.name)]
    for slot in ("backpack", "sign"):
        weights = row[slot].get("contact", [])
        if weights and (len(weights) > 4 or abs(sum(c["weight"] for c in weights) - 1) > 1e-4
                        or any(c["joint"] not in arm.data.bones or not 0 < c["weight"] <= 1
                               for c in weights)):
            raise ValueError(f"{actor} has invalid {slot} weights")
    height = float(np.ptp(_world(mesh.data.vertices, mesh)[:, 2]))
    props = {name: _placement(row, name, height) for name in SLOTS}
    metrics = _measure(mesh, height, row, props)
    metrics["failures"] = _failures(metrics, row)
    if samples:
        _prop(MODELS / "prop_mortarboard.bytes", props["hat"])
        _prop(MODELS / "prop_check_sign.bytes", props["sign"])
        _procedural(props, row, height)
        _render(out / path.stem, samples, props["glasses"][0] if turntable else None)
    return metrics


def main(argv):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--models", type=Path, default=MODELS, help="Catalog GLB or .bytes directory")
    parser.add_argument("--samples", type=int, default=8)
    parser.add_argument("--check-only", action="store_true")
    parser.add_argument("--turntable", action="store_true", help="Eight 45-degree views and a glasses close-up")
    parser.add_argument("names", nargs="*", help="Model stems. Omit for the entire cast.")
    args = parser.parse_args(argv)
    if not bpy.app.background or args.samples < 1:
        parser.error("Use background Blender and a positive sample count")
    profiles = json.loads((RESOURCES / "AccessoryFits.json").read_text(encoding="utf-8"))["profiles"]
    profiles = {(r["id"], r["rig"]): r for r in profiles}
    actors = json.loads((RESOURCES / "BuiltinActorsZh.json").read_text(encoding="utf-8"))["actors"]
    # The optional paper cast has its own rig and silhouette checks.
    catalog = {
        Path(a["resourceGlbPath"]).name: a["id"]
        for a in actors if a["resourceGlbPath"] and a["id"].startswith(("naiwa.", "cat."))
    }
    out = args.out.resolve()
    out.mkdir(parents=True, exist_ok=True)
    report = {}
    for name in args.names or catalog:
        if name not in catalog:
            parser.error(f"Unknown model {name}")
        path = args.models / (name + ".glb")
        if not path.is_file():
            path = path.with_suffix(".bytes")
        row = inspect_actor(path, catalog[name], profiles, out, 0 if args.check_only else args.samples,
                            args.turntable)
        report[name] = {k: round(v, 6) if isinstance(v, float) else v for k, v in row.items()}
        print(f"[FIT] {name} {report[name]}")
    (out / "fits.json").write_text(json.dumps(report, indent=2, allow_nan=False) + "\n", encoding="utf-8")
    failed = [name for name, row in report.items() if row["failures"]]
    if failed:
        raise ValueError(f"Check fits.json for accessory fit failures on {', '.join(failed)}")


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:])
