"""Reimport exported CampusRigs and exercise their real skin in background Blender.

    blender -b --factory-startup --python-exit-code 1 -P Atelier/blender_check_rig.py -- \
        --out Build/poses.json Build/Cast/LOD0/*.glb
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector


def poses(arm, weighted):
    """All deltas in Blender actor space. Compensate for each authored rest angle."""
    arm_poses = (("T", 0), ("A", -1), ("reach", 3)) if "LeftUpperArm" in weighted else ()
    for label, height in arm_poses:
        rotations = {}
        for side, sign in (("Left", -1), ("Right", 1)):
            shoulder, elbow, hand = [arm.data.bones[side + part].head_local
                                     for part in ("UpperArm", "LowerArm", "Hand")]
            target = Vector((sign, .8 if label == "reach" else 0, height)).normalized()
            # The cat's head is wider than its shoulders. Raise the elbow
            # to the side before directing the forearm past the cheek.
            wide = label == "reach" and "EarL" in arm.data.bones
            arm_target = Vector((sign, .62, .88)).normalized() if wide else target
            upper = (elbow - shoulder).rotation_difference(arm_target)
            rotations[side + "UpperArm"] = upper
            rotations[side + "LowerArm"] = (hand - elbow).rotation_difference(upper.inverted() @ target)
        yield label, rotations

    def flex(degrees):
        return Quaternion((1, 0, 0), math.radians(degrees))

    if arm_poses:
        # Turn the actual forearm through 120°, including on an oblique A pose.
        wrist = arm.data.bones["LeftHand"].head_local
        elbow = arm.data.bones["LeftLowerArm"].head_local
        axis = (wrist - elbow).cross(Vector((0, 1, 0)))
        if axis.length < 1e-6:
            axis = (wrist - elbow).orthogonal()
        yield "elbow120", {"LeftLowerArm": Quaternion(axis, math.radians(120))}
    else:
        # The bean and egg retain hand sockets but have no arm geometry.
        yield "lean", {"Chest": Quaternion((0, 1, 0), math.radians(25))}
    if "LeftUpperLeg" in weighted:
        yield "high_step", {"LeftUpperLeg": flex(100), "LeftLowerLeg": flex(-96)}
        for label, hip, knee in (("seat", 90, -90), ("squat", 68, -118)):
            yield label, {side + joint: flex(angle) for side in ("Left", "Right")
                          for joint, angle in (("UpperLeg", hip), ("LowerLeg", knee), ("Foot", -hip - knee))}
    else:
        yield "bow", {"Chest": flex(-30), "Head": flex(-12)}
    yield "twist45", {"Spine": Quaternion((0, 0, 1), math.radians(20)),
                      "Chest": Quaternion((0, 0, 1), math.radians(25))}
    yield "look_up", {"Neck": flex(12), "Head": flex(23)}


def apply(arm, rotations):
    """glTF carries no Blender constraints. Match the game's sibling rotations."""
    for bone in arm.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
        name = bone.name.removesuffix("Twist")
        if name in rotations:
            delta = rotations[name]
            if name != bone.name:
                delta = Quaternion().slerp(delta, .5)
            bind = bone.bone.matrix_local.to_quaternion()
            bone.rotation_mode = "QUATERNION"
            bone.rotation_quaternion = bind.inverted() @ delta @ bind
    bpy.context.view_layer.update()


def _points(mesh):
    points = np.empty((len(mesh.vertices), 3), dtype=np.float32)
    mesh.vertices.foreach_get("co", points.ravel())
    return points.astype(float)


def _weights(arm, obj, profile):
    names = list(arm.data.bones.keys())
    sockets = {s.name: s.parent_bone for s in arm.children if s.type == "EMPTY"}
    expected = {"Socket_HeadTop": "Head", "Socket_Face": "Head", "Socket_Back": "Chest",
                "Socket_Neck": "Neck", "Socket_HandL": "LeftHand", "Socket_HandR": "RightHand"}
    if any(sockets.get(key) != parent for key, parent in expected.items()):
        raise ValueError(f"Missing or misparented sockets: {sockets}")

    weights = np.zeros((len(obj.data.vertices), len(names)))
    columns = [names.index(group.name) for group in obj.vertex_groups]
    for v in obj.data.vertices:
        for g in v.groups:
            weights[v.index, columns[g.group]] = g.weight
    if not np.isfinite(weights).all() or weights.min() < 0 or not np.allclose(weights.sum(1), 1., atol=1e-5):
        raise ValueError("Invalid weights")
    if np.count_nonzero(weights, axis=1).max() > 4:
        raise ValueError("More than four joint influences")

    # Arm, leg, ear and tail islands can share a parent, never each other.
    weighted = {name for name, used in zip(names, weights.any(axis=0)) if used}
    owners = []
    for side in ("Left", "Right"):
        for region, tip in (("Arm", "Hand"), ("Leg", "Foot")):
            chain = [side + "Upper" + region, side + "Lower" + region, side + tip]
            for driver in chain[:2]:
                support = arm.data.bones[driver + "Twist"]
                bone = arm.data.bones[driver]
                if support.parent != bone.parent or (support.head_local - bone.head_local).length > .0001:
                    raise ValueError(f"{driver} support is not at the same pivot")
            group = chain + [joint + "Twist" for joint in chain[:2]]
            missing = profile == "naiwa_naidan" or (profile == "naiwa_naidou" and region == "Arm")
            if (missing and weighted.intersection(group)) or (not missing and not weighted.issuperset(group)):
                raise ValueError(f"Check {side} {region} weights on {profile}: {weighted.intersection(group)}")
            owners.append(weights[:, [names.index(n) for n in group]].sum(1) > 0)
    owners.extend(weights[:, names.index(n)] > 0 for n in ("EarL", "EarR", "Tail") if n in names)
    if np.any(np.sum(owners, axis=0) > 1):
        raise ValueError("Weights shared by unrelated appendages")
    return names, weights, weighted


def check(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path.resolve()), disable_bone_shape=True)
    arm, = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    obj, = [o for o in arm.children if o.type == "MESH"]
    if arm.name != "CampusRig" or not any(m.type == "ARMATURE" and m.object == arm for m in obj.modifiers):
        raise ValueError("Expected one skinned CampusRig")
    names, weights, weighted = _weights(arm, obj, path.stem)
    rest = _points(obj.data)
    edges = np.empty((len(obj.data.edges), 2), dtype=np.int32)
    obj.data.edges.foreach_get("vertices", edges.ravel())
    i, j = edges.T
    lengths = np.linalg.norm(rest[i] - rest[j], axis=1)
    valid = lengths > 1e-6
    if not valid.any():
        raise ValueError("Missing usable edges")
    result = {}
    for label, rotations in poses(arm, weighted):
        apply(arm, rotations)
        evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        vertices = _points(evaluated.data)
        if not np.isfinite(vertices).all():
            raise ValueError(f"Non-finite vertex in {label}")
        posed = np.linalg.norm(vertices[i] - vertices[j], axis=1)
        # Determinant is a local LBS volume proxy, not the volume of the
        # silhouette. Edge strain also sees differences between adjacent weights.
        matrices = np.array([(arm.pose.bones[n].matrix @ arm.data.bones[n].matrix_local.inverted()).to_3x3()
                             for n in names])
        local = (weights @ matrices.reshape(-1, 9)).reshape(-1, 3, 3)
        result[label] = {
            "minimum_determinant": round(float(np.linalg.det(local).min()), 5),
            "stretch_p995": round(float(np.quantile(posed[valid] / lengths[valid], .995)), 5),
            "stretch_max": round(float(np.max(posed[valid] / lengths[valid])), 5),
        }
    return result


def main(argv):
    if not bpy.app.background:
        raise RuntimeError("Run in background Blender. Each import starts with an empty scene.")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("files", type=Path, nargs="+", help="One or more articulated .glb or .bytes files")
    parser.add_argument("--out", type=Path, required=True, help="JSON pose measurements")
    args = parser.parse_args(argv)
    if args.out.resolve() in [path.resolve() for path in args.files]:
        parser.error("Choose an output path separate from the inputs")
    report, failures = [], []
    for path in args.files:
        result = check(path)
        report.append({"file": f"{path.parent.name}/{path.name}", "poses": result})
        for label, row in result.items():
            if row["minimum_determinant"] < .5 or row["stretch_p995"] > 3 or row["stretch_max"] > 6:
                failures.append(f"{path.name}: {label}")
        print(f"[RIG] {path.name}: {len(result)} poses")
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    if failures:
        raise ValueError(f"Inspect bend weights and pivots: {', '.join(failures)}")


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
