"""CampusRig bind-space invariants and a real Blender skin round trip."""
import json
import shutil
import subprocess
from pathlib import Path

import pytest

np = pytest.importorskip("numpy")
from actor_rig import PROFILES, build_rig


@pytest.mark.parametrize("profile", sorted(PROFILES))
def test_published_profiles_have_unambiguous_joints_and_normalized_weights(profile):
    kind = "naiwa" if profile.startswith("naiwa_") else "cat"
    points = np.random.default_rng(1).uniform((-.48, -.35, 0), (.48, .35, 1), (800, 3))
    rig = build_rig(points, kind=kind, height=1., profile=profile)
    bones = {b.name: b for b in rig.bones}
    assert len(bones) == len(rig.bones)
    assert bones["Root"].parent is None
    for name, bone in bones.items():
        assert np.linalg.norm(bone.tail - bone.head) > 1.e-5
        if bone.parent:
            assert np.linalg.norm(bones[bone.parent].head - bone.head) > 1.e-5
        if name.endswith("Twist"):
            primary = bones[name.removesuffix("Twist")]
            assert primary.parent == bone.parent
            np.testing.assert_allclose(primary.head, bone.head)
            np.testing.assert_allclose(primary.tail, bone.tail)
    assert bones["Belly"].parent == "Spine"
    assert bones["Tassel"].parent == bones["Cowlick"].parent == "Head"
    assert bones["Collar"].parent == "Chest"
    assert {name: parent for name, parent, _ in rig.sockets} == {
        "Socket_HeadTop": "Head", "Socket_Face": "Head", "Socket_Back": "Chest",
        "Socket_Neck": "Neck", "Socket_HandL": "LeftHand", "Socket_HandR": "RightHand",
    }
    w = rig.weights
    assert w.min() >= 0
    np.testing.assert_allclose(w.sum(1), 1., atol=1e-8)
    assert np.count_nonzero(w, axis=1).max() <= 4
    if profile in {"naiwa_naidou", "naiwa_naidan"}:
        assert not any(w[:, i].any() for i, name in enumerate(bones) if "Arm" in name or "Hand" in name)
    if profile == "naiwa_naidan":
        assert not any(w[:, i].any() for i, name in enumerate(bones) if "Leg" in name or "Foot" in name)

    # A half turn and uniform rescale change bind space, never handedness.
    scale = np.array([-.92, -.92, .92])
    other = build_rig(points * scale, kind=kind, height=.92, front_sign=-1, profile=profile)
    np.testing.assert_allclose(other.weights, w, atol=1e-8)
    for original, rotated in zip(rig.bones, other.bones):
        np.testing.assert_allclose(rotated.head, original.head * scale)


def test_touching_parts_stay_separate_and_use_authored_landmarks():
    parts = ["Body", "ArmL", "ArmR", "LegL", "LegR", "EarL", "EarR",
             "Tail", "Tassel", "Cowlick", "Collar", "Head"]
    pivot = [-.315, .04, .402]
    rig = build_rig([pivot] * len(parts), kind="cat", height=1., parts=parts,
                    pivots={"LeftLowerArm": pivot, "Socket_HandL": [-.42, .05, .349]})
    names = [b.name for b in rig.bones]
    assert set(np.asarray(names)[rig.weights[1] > 0]) == {"LeftLowerArmTwist"}
    assert rig.weights[1, names.index("LeftLowerArmTwist")] == 1.
    assert rig.bones[names.index("LeftLowerArm")].head.tolist() == pivot
    assert {k: v.tolist() for k, _, v in rig.sockets}["Socket_HandL"] == [-.42, .05, .349]
    for part, row in zip(parts, rig.weights):
        active = {name for name, weight in zip(names, row) if weight > 0}
        if part in {"Body", "Head"}:
            assert active <= {"Hips", "Spine", "Chest", "Belly", "Neck", "Head"}
        elif part.startswith(("Arm", "Leg")):
            prefix = "Left" if part.endswith("L") else "Right"
            chain = {prefix + level + part[:-1] + twist for level in ("Upper", "Lower")
                     for twist in ("", "Twist")}
            allowed = {"Hips", prefix + "Foot"} if part.startswith("Leg") else {prefix + "Hand"}
            assert active <= allowed | chain
        else:
            assert active == {part}


@pytest.mark.parametrize(("kwargs", "message"), [
    ({"parts": ["Paw"]}, "part labels"),
    ({"parts": ["Body", "LegL"]}, "part labels"),
    ({"profile": "cat_teal"}, "Incompatible profile"),
    ({"pivots": {"LeftHand": [0, 0, np.nan]}}, "Invalid pivot"),
    ({"pivots": {"LefHand": [0, 0, 0]}}, "Unknown rig pivot"),
    ({"pivots": {"LeftHand": [0, 0, .1], "LeftLowerArm": [0, 0, .1]}}, "Degenerate joint"),
    ({"pivots": {"Chest": [0, 0, .075]}}, "Spine landmarks"),
])
def test_invalid_tags_and_joint_geometry_fail_before_binding(kwargs, message):
    with pytest.raises(ValueError, match=message):
        build_rig([[0, 0, 0]], kind="naiwa", height=1., **{"profile": "naiwa_classic", **kwargs})


@pytest.mark.skipif(shutil.which("blender") is None, reason="Blender CLI is required")
def test_blender_skin_round_trip(tmp_path):
    atelier = Path(__file__).resolve().parents[2]
    path = tmp_path / "sample.glb"
    report = tmp_path / "poses.json"
    # Small separated triangles sample every joint without private art files.
    script = f"""
import bpy, sys, json
import numpy as np
sys.path.insert(0, {str(atelier)!r})
from actor_rig import bind_actor, build_rig

bpy.ops.wm.read_factory_settings(use_empty=True)
rig = build_rig([[0, 0, 1]], kind='naiwa', height=1., profile='naiwa_classic')
points, parts, faces = [], [], []
for b in rig.bones:
    if b.name.endswith('Twist') or b.name == 'Root':
        continue
    tags = ('Arm' if 'Arm' in b.name or 'Hand' in b.name else 'Leg') + b.name[0]
    tag = tags if b.name.startswith(('Left', 'Right')) else 'Body'
    for pos in (b.head, (b.head + b.tail) / 2, b.tail):
        faces.append(tuple(range(len(points), len(points) + 3)))
        points.extend([pos, pos + [.002, 0, 0], pos + [0, .002, 0]])
        parts.extend([tag] * 3)

mesh = bpy.data.meshes.new('Sample')
mesh.from_pydata(points, [], faces)
mesh.update()
labels = sorted(set(parts))
attr = mesh.attributes.new('rig_part', 'INT', 'POINT')
attr.data.foreach_set('value', np.array([labels.index(p) for p in parts], dtype='i4'))
arm = None
for lod in range(2):
    obj = bpy.data.objects.new('LOD' + str(lod), mesh.copy())
    bpy.context.scene.collection.objects.link(obj)
    obj['rig_parts'] = json.dumps(labels)
    obj['rig_pivots'] = json.dumps(dict(Socket_HeadTop=[0, 0, .94]))
    bound = bind_actor(obj, kind='naiwa', height=1., armature=arm)
    assert arm is None or bound == arm
    arm = bound
    assert all(1 <= len(v.groups) <= 4 for v in obj.data.vertices)
    if lod:
        bpy.data.objects.remove(obj, do_unlink=True)
assert abs(bpy.data.objects['Socket_HeadTop'].matrix_world.translation.z - .94) < 1.e-5
# A translated seated thigh must not leave its half-rotation helper behind.
thigh = arm.pose.bones['LeftUpperLeg']
support = arm.pose.bones['LeftUpperLegTwist']
thigh.location = (0., .061, .015)
thigh.rotation_mode = 'XYZ'
thigh.rotation_euler[0] = 1.2
bpy.context.view_layer.update()
assert (thigh.head - support.head).length < 1.e-5
assert abs(support.matrix_basis.translation.length) < 1.e-5
thigh.location = (0., 0., 0.)
thigh.rotation_euler[0] = 0.
bpy.context.view_layer.update()
bpy.ops.export_scene.gltf(filepath={str(path)!r}, export_format='GLB', export_skins=True)
"""
    cmd = [shutil.which("blender"), "-b", "--factory-startup", "-t", "3", "--python-exit-code", "1"]
    subprocess.run([*cmd, "--python-expr", script], check=True, timeout=120)
    subprocess.run([*cmd, "-P", str(atelier / "blender_check_rig.py"), "--",
                    "--out", str(report), str(path)], check=True, timeout=120)
    poses = json.loads(report.read_text(encoding="utf-8"))[0]["poses"]
    assert set(poses) == {"T", "A", "reach", "elbow120", "high_step", "seat", "squat", "twist45", "look_up"}
    assert poses["elbow120"]["minimum_determinant"] >= .749
