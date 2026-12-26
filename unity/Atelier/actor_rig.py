"""Art-directed skinning for the campus cast. Units are Blender metres (+Y front).

The original cast mostly ships as fused surfaces with UV splits.
Use the calibrated masks below only for these meshes. New cages should supply
their part IDs and joint centres so that clothes and nearby limbs stay separate.
"""
from __future__ import annotations

import json
from dataclasses import dataclass
from typing import NamedTuple

import numpy as np


@dataclass(frozen=True)
class Profile:
    # Landmarks in fractions of standing height. XY offsets are relative to
    # the trunk, *not* to the bounding box (several tails are off-centre).
    center: tuple
    hip: tuple              # half spacing, height
    neck: float
    face: float
    arm: tuple              # shoulder, elbow, wrist, palm
    right: tuple = ()       # mirror unless posed asymmetrically
    ears: tuple = ()        # root and tip
    tail: tuple = ()        # root and first tangent


_CAT_ARM = ((.212, .00, .483), (.281, .013, .407), (.307, .021, .346), (.315, .032, .302))
_CAT_EARS = ((.166, .003, .843), (.214, .0, .98))
_CURL = ((-.065, -.190, .241), (-.242, -.235, .212))
_CLASSIC_ARM = ((.246, .0, .573), (.352, .012, .466), (.409, .062, .389), (.438, .099, .337))

# Measured from front, side and horizontal sections of the published GLBs.
# No arms are painted onto Naidou's face or Naidan's shell. Their unused
# chains retain hand sockets for props and future, separately labelled limbs.
PROFILES = {
    "naiwa_classic": Profile((0, -.005), (.14, .175), .616, .744, _CLASSIC_ARM),
    "naiwa_naifen": Profile((0, .002), (.134, .192), .642, .746,
        ((.224, .0, .568), (.311, .0, .474), (.356, .032, .388), (.37, .064, .329))),
    "naiwa_youth": Profile((0, -.018), (.151, .2), .609, .738,
        ((.263, .0, .502), (.343, .018, .519), (.414, .043, .532), (.451, .064, .546))),
    "naiwa_dapper": Profile((0, -.026), (.121, .132), .605, .731,
        ((.173, .053, .534), (.204, .174, .461), (.142, .249, .457), (.084, .273, .497)),
        right=((.173, .053, .534), (.205, .171, .454), (.127, .250, .463), (.061, .274, .432))),
    "naiwa_naishu": Profile((.022, -.016), (.16, .139), .509, .673,
        ((.213, .089, .428), (.293, .139, .351), (.301, .172, .306), (.283, .195, .282)),
        right=((.247, .045, .423), (.316, .105, .468), (.356, .151, .537), (.381, .180, .597)),
        ears=((.207, .0, .768), (.337, .01, .954)),
        tail=((-.032, -.245, .126), (-.193, -.255, .038))),
    "naiwa_naidou": Profile((0, .041), (.201, .198), .477, .598,
        ((.378, .0, .515), (.437, .018, .433), (.466, .058, .381), (.475, .084, .348))),
    "naiwa_naidan": Profile((0, -.006), (.168, .142), .634, .752,
        ((.351, .0, .573), (.407, .03, .486), (.439, .068, .409), (.453, .093, .377))),
    "cat_orange": Profile((.039, .058), (.122, .193), .521, .716, _CAT_ARM,
        ears=_CAT_EARS, tail=((-.041, -.186, .241), (-.2, -.271, .225))),
    "cat_inkwell": Profile((.05, .012), (.112, .188), .526, .709, _CAT_ARM,
        ears=_CAT_EARS, tail=((-.022, -.193, .238), (-.225, -.227, .194))),
    "cat_teal": Profile((.01, .032), (.12, .192), .541, .722,
        ((.206, .0, .506), (.286, .015, .451), (.32, .019, .387), (.331, .039, .348)),
        ears=_CAT_EARS, tail=_CURL),
    "cat_snow": Profile((-.078, .041), (.127, .19), .489, .686,
        ((.219, .021, .438), (.269, .065, .415), (.315, .128, .399), (.365, .177, .388)),
        ears=((.175, .0, .827), (.247, .0, .981)),
        tail=((.053, -.205, .247), (.197, -.272, .145))),
    "matcha_cat": Profile((.018, .023), (.123, .185), .503, .691,
        ((.217, .0, .452), (.275, .019, .398), (.298, .044, .341), (.304, .069, .295)),
        ears=_CAT_EARS, tail=_CURL),
}


class Bone(NamedTuple):
    name: str
    parent: str | None
    head: np.ndarray
    tail: np.ndarray


class Rig(NamedTuple):
    bones: list[Bone]
    sockets: list[tuple[str, str, np.ndarray]]
    weights: np.ndarray  # one column per bone, including the unweighted root


_SIDES = (("Left", "L", -1), ("Right", "R", 1))
_PARTS = {"Head", "Body", "ArmL", "ArmR", "LegL", "LegR", "EarL", "EarR",
          "Tail", "Tassel", "Cowlick", "Collar"}


def _landmarks(profile, parts, overrides):
    cx, cy = profile.center
    half, hip = profile.hip
    # New control cages use a body-centred origin. Their own landmarks
    # replace the off-centre coordinates of the fused reference sculpts.
    if "Socket_HeadTop" in overrides:
        cx, cy = overrides["Socket_HeadTop"][:2]
    if "LeftUpperLeg" in overrides and "RightUpperLeg" in overrides:
        hip = .5 * (overrides["LeftUpperLeg"][2] + overrides["RightUpperLeg"][2])
    neck = overrides["Socket_Neck"][2] if "Socket_Neck" in overrides else profile.neck
    span = neck - hip
    positions = {
        "Root": (cx, cy, 0),
        "Hips": (cx, cy, hip),
        "Spine": (cx, cy, hip + .246 * span),
        "Belly": (cx, cy + .086, hip + .367 * span),
        "Chest": (cx, cy, hip + .676 * span),
        "Neck": (cx, cy, neck - .026),
        "Head": (cx, cy, neck + .018),
        "HeadTip": (cx, cy, .887),
        "Tassel": (cx - .14, cy, .948),
        "Cowlick": (cx, cy, .932),
        "Collar": (cx, cy + .137, neck - .039),
    }
    for side, short, sign in _SIDES:
        arm = profile.right if sign > 0 and profile.right else profile.arm
        leg = ((half, 0, hip), (half, .011, hip * .62),
               (half, .0, hip * .306), (half, .108, .025))
        for chain, labels in ((arm, ("UpperArm", "LowerArm", "Hand", "HandTip")),
                              (leg, ("UpperLeg", "LowerLeg", "Foot", "FootTip"))):
            for label, (x, y, z) in zip(labels, chain):
                positions[side + label] = (cx + sign * x, cy + y, z)
        if profile.ears or "Ear" + short in parts:
            for label, (x, y, z) in zip(("Ear" + short, "Ear" + short + "Tip"),
                                      profile.ears or _CAT_EARS):
                positions[label] = (cx + sign * x, cy + y, z)
    if profile.tail or "Tail" in parts:
        for label, (x, y, z) in zip(("Tail", "TailTip"), profile.tail or _CURL):
            positions[label] = (cx + x, cy + y, z)
    for side, short, _ in _SIDES:
        if "Socket_Hand" + short in overrides:
            positions[side + "HandTip"] = overrides["Socket_Hand" + short]
    for key, value in overrides.items():
        if key not in positions and key not in _SOCKETS:
            raise ValueError(f"Unknown rig pivot {key}")
        positions[key] = value
    return {key: np.asarray(value, dtype=float) for key, value in positions.items()}


def _skeleton(p):
    bones = []

    def add(label, parent, end):
        head = p[label]
        tail = p[end] if isinstance(end, str) else head + end
        if np.linalg.norm(tail - head) < 1e-5 or (parent and np.linalg.norm(head - p[parent]) < 1e-5):
            raise ValueError(f"Degenerate joint {label}")
        bones.append(Bone(label, parent, head, tail))
        if label.endswith(("Arm", "Leg")):
            # Sibling, not child: same pivot and bind frame, half the rotation.
            bones.append(Bone(label + "Twist", parent, head, tail))

    add("Root", None, "Hips")
    add("Hips", "Root", "Spine")
    add("Spine", "Hips", "Chest")
    add("Chest", "Spine", "Neck")
    add("Neck", "Chest", "Head")
    add("Head", "Neck", "HeadTip")
    add("Belly", "Spine", (0, 0, .08))
    add("Collar", "Chest", (0, .03, -.045))
    add("Tassel", "Head", (0, 0, -.08))
    add("Cowlick", "Head", (0, 0, .066))
    for side, short, _ in _SIDES:
        for parent, labels in (("Chest", ("UpperArm", "LowerArm", "Hand")),
                               ("Hips", ("UpperLeg", "LowerLeg", "Foot"))):
            for index, label in enumerate(labels):
                name = side + label
                add(name, parent, side + labels[index + 1] if index < 2 else name + "Tip")
                parent = name
        if "Ear" + short in p:
            add("Ear" + short, "Head", "Ear" + short + "Tip")
    if "Tail" in p:
        add("Tail", "Hips", "TailTip")
    return bones


_SOCKETS = {"Socket_HeadTop": "Head", "Socket_Face": "Head", "Socket_Neck": "Neck",
            "Socket_Back": "Chest", "Socket_HandL": "LeftHand", "Socket_HandR": "RightHand"}


def _sockets(v, parts, p, face_height):
    x, y, z = v.T
    cx, cy = p["Head"][:2]
    torso = (np.abs(x - p["Chest"][0]) < .09) & (parts == "Body")
    head = (np.abs(x - cx) < .09) & (parts == "Head")
    face = head & (np.abs(z - face_height) < .076)
    back = torso & (np.abs(z - p["Chest"][2]) < .068)
    sockets = {
        "Socket_HeadTop": (cx, cy, z[head].max(initial=.8)),
        "Socket_Face": (cx, y[face].max(initial=cy + .035) + .012, face_height),
        "Socket_Back": (p["Chest"][0], y[back].min(initial=cy - .035) - .012, p["Chest"][2]),
        "Socket_Neck": p["Neck"] + (0, .019, 0),
    }
    for side, short, _ in _SIDES:
        sockets["Socket_Hand" + short] = .3 * p[side + "Hand"] + .7 * p[side + "HandTip"]
    return [(name, parent, p.get(name, np.asarray(sockets[name]))) for name, parent in _SOCKETS.items()]


def _cast_masks(v, name, profile):
    """Repaint the fused reference sculpts in horizontal slices.

    The silhouettes differ even within each family. The inner arm contour is
    specified from low to high, in (height, half width) pairs. In particular,
    the swept tail, crossed hands and waving arm make the bounding box a poor
    guide to either handedness or where the shoulders start.
    """
    x, y, z = v.T
    x, y = x - profile.center[0], y - profile.center[1]
    ax = np.abs(x)
    parts = np.where(z >= profile.neck, "Head", "Body").astype("<U8")
    if name == "naiwa_naidan":
        return parts

    half, hip = profile.hip
    leg = (z < hip + .016) & (np.abs(ax - half) < .126) & ((np.abs(y) < .139) | (z < hip * .58))
    parts[leg] = np.where(x[leg] < 0, "LegL", "LegR")
    if name == "naiwa_naidou":
        return parts

    arm_windows = {
        "naiwa_classic": ((.278, .33), (.383, .305), (.526, .24), (.632, .203)),
        "naiwa_naifen": ((.245, .29), (.416, .28), (.52, .248), (.651, .194)),
        "naiwa_youth": ((.382, .316), (.476, .275), (.544, .27), (.648, .323)),
        "cat_snow": ((.287, .286), (.385, .24), (.486, .19), (.502, .18)),
        "cat_teal": ((.291, .282), (.383, .267), (.467, .221), (.56, .187)),
        "matcha_cat": ((.212, .265), (.343, .25), (.432, .218), (.519, .18)),
    }
    if name == "naiwa_dapper":
        # The raised index fingers lie in front of the face, not inside it.
        arm = ((z > .292) & (z < .654) & (y > .308 - .398 * ax))
        arm |= (ax > .215) & (y > .028) & (z > .392) & (z < .565)
    elif name == "naiwa_naishu":
        arm = ((x < -.263) & (y > .076) & (z > .2) & (z < .487))
        arm |= (x > .26) & (y > -.027) & (z > .357) & (z < .685)
    else:
        window = arm_windows.get(name, ((.225, .265), (.333, .246), (.455, .216), (.536, .177)))
        low, high = window[0][0], window[-1][0]
        arm = (z > low) & (z < high) & (ax > np.interp(z, *zip(*window))) & (y > -.134)
    parts[arm] = np.where(x[arm] < 0, "ArmL", "ArmR")

    if profile.ears:
        if name == "naiwa_naishu":
            ears = (ax > .217) & (z > .661)
        else:
            ears = (ax > .117) & (z > .805) & (ax + z > 1.043) & (y < .113)
        parts[ears] = np.where(x[ears] < 0, "EarL", "EarR")
    if profile.tail:
        u = x if name == "cat_snow" else -x
        tail = (u > -.013) & (z < .315) & (y < -.216 + .18 * u)
        tail |= (u > .265) & (y < -.103) & (z < .68)
        if name == "naiwa_naishu":
            tail = (y < -.16) & ((z < .1) | ((x < -.383) & (z < .309)))
        parts[tail] = "Tail"
    return parts


def _ramp(value):
    t = np.clip(value, 0., 1.)
    return t * t * (3. - 2. * t)


def _limb_weights(points, start, hinge, distal, *, authored, leg):
    # For an isolated elbow flexion the half-angle sibling splits a
    # 120-degree arc into two 60-degree arcs. Combining two adjacent
    # rotations therefore retains at least cos(30) of the radius.
    a = hinge - start
    b = distal - hinge
    first, second = np.linalg.norm(a), np.linalg.norm(b)
    a, b = a / first, b / second
    bisector = a + b
    if np.linalg.norm(bisector) < .01:
        raise ValueError("Invalid limb with a folded-back bind pose")
    s = ((points - start) @ a) / first
    h = ((points - hinge) @ (bisector / np.linalg.norm(bisector)))
    h = h / np.where(h < 0, first, second)
    d = ((points - distal) @ b) / second

    if leg and authored:
        # The leg is wider than a segment. A cubic B-spline along the
        # horizontal rings spreads each bend over four adjacent controls:
        # hips, hip support, thigh, knee support, shin, foot. Bias the
        # crease behind the knee and keep the extended toe with the boot.
        if not start[2] > hinge[2] > distal[2] > 0:
            raise ValueError("Leg landmarks must descend from hip to ankle above the sole")
        z = points[:, 2]
        rear = _ramp((hinge[1] - points[:, 1]) / .092)
        h = (hinge[2] - z) / np.where(
            z > hinge[2], (hinge[2] - distal[2]) * 1.2, hinge[2] - distal[2])
        t = 3. + h * 1.56
        t = np.where(z < distal[2], 4.56 + (1 - z / distal[2]) * 2.1, t)
        t += rear * .35 * _ramp((t - 1.9) / 1.25) * _ramp((4.65 - t) / .8)
        toe = _ramp((points[:, 1] - .016) / .104)
        t += 1.04 * toe * _ramp((t - 2.7) / 1.55)
        center = np.floor(t).astype(int)
        u = t - center
        coefficients = np.column_stack(((1 - u)**3, 4 - 6*u*u + 3*u**3,
                                         1 + 3*u + 3*u*u - 3*u**3, u**3)) / 6.
        w = np.zeros((len(points), 6))
        for k in range(4):
            w[np.arange(len(points)), np.clip(center + k - 1, 0, 5)] += coefficients[:, k]
        return w
    # Separate authored capsules overlap the trunk and need to rotate as
    # limbs even behind the socket. Fused shoulders blend into the chest.
    root = _ramp((s + .38) / .45) if not authored else np.ones(len(points))
    upper = _ramp((s + (.12 if authored else -.07)) / .54)
    # The inside of the flexed joint is thicker than a segment on short
    # mascot limbs. Spread the turn across the adjacent support courses.
    bend = np.clip((h + .61) / .61, 0., 1.)
    lower = np.clip(h / .61, 0., 1.)
    if leg:
        # Keep all vertices of the sole on the foot, including the toe.
        hand = _ramp(((distal[2] - points[:, 2]) / second + .483) / .626)
    else:
        hand = _ramp((d + .38) / .73)
    return np.column_stack((1 - root, root * (1 - upper) * (1 - bend),
                            root * upper * (1 - bend), root * bend * (1 - lower),
                            root * bend * lower * (1 - hand), root * bend * lower * hand))


def _contact_gate(vertices, edges, parts):
    """Blend to the torso along the *surface*, never across a gap to a hand.

    Weld split UV/normal vertices only while measuring the distance to each
    painted boundary. Relaxation is bounded by the short support band. A
    tiny edge gets a proportionally tiny gradient, even on uneven triangles.
    """
    unique, first, group = np.unique(vertices.round(5), axis=0, return_index=True, return_inverse=True)
    group = group.ravel()
    a, b = group[np.asarray(edges, dtype=np.int32)].T
    i, j = np.r_[a, b], np.r_[b, a]
    tags = parts[first]
    seam = tags[i] != tags[j]
    edge = np.linalg.norm(unique[i] - unique[j], axis=1)
    span = np.where(np.char.startswith(tags, "Arm"), .094, .065)
    distance = np.full(len(unique), .094)
    np.minimum.at(distance, i[seam], .5 * edge[seam])
    keep = (tags[i] != "Body") & (tags[i] != "Head") & ~seam
    i, j, edge = i[keep], j[keep], edge[keep]
    for _ in range(32):
        previous = distance.copy()
        np.minimum.at(distance, i, previous[j] + edge)
        if np.array_equal(previous, distance):
            break
    return _ramp(distance / span)[group]


def _paint(vertices, parts, p, bones, *, authored, edges):
    _, y, z = vertices.T
    index = {bone.name: i for i, bone in enumerate(bones)}
    weights = np.zeros((len(vertices), len(bones)), dtype=float)
    names = ("Hips", "Spine", "Chest", "Neck", "Head")
    # Use a separate belly branch. Its squash/stretch cannot scale the neck,
    # shoulders or head as it did when Belly was an ancestor of Chest.
    hip_z, neck_z = p["Hips"][2], p["Neck"][2]
    spine = _ramp((z - hip_z) / .125)
    chest = _ramp((z - p["Spine"][2]) / (p["Chest"][2] - p["Spine"][2]))
    # A narrow collar band folds the back of the shell during a head turn.
    # Grade the neck into the shoulders over a span proportional to head
    # depth. The mouth and eye rings travel rigidly with Head.
    depth = np.ptp(y[parts == "Head"]) if (parts == "Head").any() else .45
    span = np.clip(depth * .58, .22, .53)
    turn = np.clip(1 + (z - neck_z - .062) / span, 0., 1.)
    turn = .75 * turn + .25 * _ramp(turn)
    neck = turn * (1 - turn)
    head = turn - .32 * neck
    low = 1 - head - neck
    belly = _ramp((y - p["Belly"][1] + .025) / .124) * low
    trunk = np.column_stack(((1 - spine) * (1 - chest) * low, spine * (1 - chest) * low,
                             chest * low, neck, head))
    weights[:, [index[n] for n in names]] = trunk * (1 - belly[:, None])
    weights[:, index["Belly"]] = belly
    blend_contact = not authored and edges is not None
    if blend_contact:
        body = weights.copy()

    for side, short, _ in _SIDES:
        for part, parent, end in (("Arm", "Chest", "Hand"), ("Leg", "Hips", "Foot")):
            mask = parts == part + short
            first, second, last = side + "Upper" + part, side + "Lower" + part, side + end
            labels = parent, first + "Twist", first, second + "Twist", second, last
            weights[mask] = 0
            weights[np.ix_(mask, [index[n] for n in labels])] = _limb_weights(
                vertices[mask], p[first], p[second], p[last], authored=authored, leg=part == "Leg")

    for name, parent in (("EarL", "Head"), ("EarR", "Head"), ("Tail", "Hips"),
                         ("Tassel", "Head"), ("Cowlick", "Head"), ("Collar", "Chest")):
        mask = parts == name
        if not mask.any():
            continue
        d = np.linalg.norm(vertices[mask] - p[name], axis=1)
        blend = _ramp(d / (.107 if name == "Tail" else .082))
        weights[mask] = 0
        weights[mask, index[parent]] = 1. - blend
        weights[mask, index[name]] = blend

    if blend_contact:
        gate = _contact_gate(vertices, edges, parts)[:, None]
        weights = body * (1 - gate) + weights * gate
    weights[weights < .0001] = 0
    # Stable tie-breaking is important on a centre line or a mirrored pair.
    cut = np.argsort(-weights, axis=1, kind="stable")[:, 4:]
    np.put_along_axis(weights, cut, 0., axis=1)
    sums = weights.sum(axis=1, keepdims=True)
    if not np.isfinite(sums).all() or (sums <= 0).any():
        raise ValueError("Non-finite or unweighted vertex")
    return weights / sums


def build_rig(vertices, *, kind, height, front_sign=1.0, profile=None, parts=None,
              pivots=None, edges=None):
    """Return bind-space joints, sockets and four-influence weights, without bpy.

    Positions and optional pivot overrides use the *same* Blender metre space
    as vertices. Give new cages explicit part names (one string per vertex).
    """
    vertices = np.asarray(vertices, dtype=float)
    if (vertices.ndim != 2 or vertices.shape[1] != 3 or not len(vertices)
            or not np.isfinite(vertices).all()):
        raise ValueError("Expected finite XYZ coordinates for every vertex")
    if kind not in ("cat", "naiwa") or not np.isfinite(height) or height <= 0 or front_sign not in (1, -1):
        raise ValueError("Expected cat or naiwa, positive height and front_sign +/-1")
    if profile is None:
        if parts is None:
            raise ValueError("Supply a named profile or explicit cage parts")
        profile = "cat_teal" if kind == "cat" else "naiwa_classic"
    if profile not in PROFILES or profile.startswith("naiwa_") != (kind == "naiwa"):
        raise ValueError(f"Incompatible profile {profile!r} for {kind}")
    fit = PROFILES[profile]
    scale = np.array([front_sign, front_sign, 1.]) * height
    v = vertices / scale
    authored = parts is not None
    if not authored:
        parts = _cast_masks(v, profile, fit)
    parts = np.asarray(parts, dtype=str)
    if parts.shape != (len(vertices),) or set(parts) - _PARTS:
        raise ValueError(f"Invalid part labels or count: {sorted(set(parts.ravel()) - _PARTS)}")
    overrides = {}
    for name, value in (pivots or {}).items():
        point = np.asarray(value, dtype=float)
        if point.shape != (3,) or not np.isfinite(point).all():
            raise ValueError(f"Invalid pivot {name}")
        overrides[name] = point / scale

    p = _landmarks(fit, set(parts), overrides)
    if not p["Hips"][2] < p["Spine"][2] < p["Chest"][2] < p["Neck"][2] < p["Head"][2]:
        raise ValueError("Spine landmarks must ascend from hips to head")
    bones = _skeleton(p)
    sockets = _sockets(v, parts, p, fit.face)
    weights = _paint(v, parts, p, bones, authored=authored, edges=edges)
    return Rig([Bone(b.name, b.parent, b.head * scale, b.tail * scale) for b in bones],
               [(name, parent, point * scale) for name, parent, point in sockets], weights)


def _create_armature(rig, height):
    import bpy
    from mathutils import Matrix, Vector

    occupied = [name for name in ("CampusRig", *_SOCKETS) if name in bpy.data.objects]
    if occupied:
        raise ValueError(f"Bind one character per scene, or reuse its armature: {occupied}")

    # UniversalRigMapper deliberately routes "ActorArmature*" to the old
    # single-segment waddle. Use a distinct name for the articulated tree.
    data = bpy.data.armatures.new("CampusRig")
    arm = bpy.data.objects.new("CampusRig", data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    try:
        for spec in rig.bones:
            bone = data.edit_bones.new(spec.name)
            bone.head, bone.tail = Vector(spec.head), Vector(spec.tail)
            if spec.parent:
                bone.parent = data.edit_bones[spec.parent]
    finally:
        bpy.ops.object.mode_set(mode="OBJECT")

    for spec in rig.bones:
        if spec.name.endswith("Twist"):
            # Blender authoring counterpart of CreatureLocomotion3D. glTF
            # stores the skin and rest transforms but not these constraints.
            copy = arm.pose.bones[spec.name].constraints.new("COPY_ROTATION")
            copy.target = arm
            copy.subtarget = spec.name.removesuffix("Twist")
            copy.owner_space = copy.target_space = "LOCAL"
            copy.influence = .5
            location = arm.pose.bones[spec.name].constraints.new("COPY_LOCATION")
            location.target = arm
            location.subtarget = copy.subtarget
            location.owner_space = location.target_space = "LOCAL"
    for name, parent, point in rig.sockets:
        node = bpy.data.objects.new(name, None)
        node.empty_display_size = .035 * height
        bpy.context.scene.collection.objects.link(node)
        node.parent = arm
        node.parent_type = "BONE"
        node.parent_bone = parent
        bone = data.bones[parent]
        joint = Matrix.Translation(bone.tail_local - bone.head_local) @ bone.matrix_local
        node.matrix_parent_inverse = joint.inverted()
        node.matrix_world = Matrix.Translation(Vector(point))
    bpy.context.view_layer.update()
    return arm


def bind_actor(mesh_obj, *, kind, height, front_sign=1.0, profile=None, parts=None, pivots=None,
               armature=None):
    """Bind an unparented mesh with applied transforms. Return the armature object."""
    if mesh_obj.parent or not mesh_obj.matrix_world.is_identity or any(
            m.type == "ARMATURE" for m in mesh_obj.modifiers):
        raise ValueError("Apply transforms on an unbound mesh before binding")
    mesh = mesh_obj.data
    vertices = np.empty((len(mesh.vertices), 3), dtype=np.float32)
    edges = np.empty((len(mesh.edges), 2), dtype=np.int32)
    mesh.vertices.foreach_get("co", vertices.ravel())
    mesh.edges.foreach_get("vertices", edges.ravel())
    if parts is None and "rig_part" in mesh.attributes:
        attr = mesh.attributes["rig_part"]
        if attr.domain != "POINT" or attr.data_type != "INT":
            raise ValueError("rig_part must be an integer point-domain attribute")
        ids = np.empty(len(mesh.vertices), dtype=np.int32)
        attr.data.foreach_get("value", ids)
        labels = json.loads(mesh_obj["rig_parts"])
        if (ids < 0).any() or (ids >= len(labels)).any():
            raise ValueError("rig_part ID out of range")
        parts = np.asarray(labels)[ids]
    if pivots is None and "rig_pivots" in mesh_obj:
        pivots = json.loads(mesh_obj["rig_pivots"])
    rig = build_rig(vertices, kind=kind, height=height, front_sign=front_sign, profile=profile,
                    parts=parts, pivots=pivots, edges=edges)

    if armature is None:
        armature = _create_armature(rig, height)
    else:
        # All LODs of one character must share a bind pose. Multiple sets of
        # Socket_* empties in one scene get Blender suffixes and break lookup.
        if armature.type != "ARMATURE" or not armature.matrix_world.is_identity:
            raise ValueError("Expected an armature with applied transforms")
        for spec in rig.bones:
            bone = armature.data.bones.get(spec.name)
            if (bone is None or not np.allclose(bone.head_local, spec.head, atol=1e-6)
                    or not np.allclose(bone.tail_local, spec.tail, atol=1e-6)):
                raise ValueError(f"Bind pose mismatch at {spec.name}")
    mesh_obj.vertex_groups.clear()
    for spec, column in zip(rig.bones, rig.weights.T):
        group = mesh_obj.vertex_groups.new(name=spec.name)
        for index in np.flatnonzero(column).tolist():
            group.add([index], float(column[index]), "REPLACE")
    mesh_obj.parent = armature
    mesh_obj.modifiers.new(name="CampusSkin", type="ARMATURE").object = armature
    return armature
