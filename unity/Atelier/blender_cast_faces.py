"""Weave the vinyl cast's shape keys into the eyelid and lip loops before export.

Uses the controls in blender_cast.py. No new mesh, display card, material or
draw call. The runtime looks up each shape by name.
"""
from __future__ import annotations

import sys
from pathlib import Path

import numpy as np

# Order is fixed across all characters and levels. Values are (left closure,
# right closure, eyebrow slope, horizontal and vertical pupil shift).
EYES = {
    "Blink_L": (1, 0, 0, 0, 0),
    "Blink_R": (0, 1, 0, 0, 0),
    "Smile": (.12, .12, 0, 0, 0),
    "BellyLaugh": (.97, .97, 0, 0, 0),
    "SideGlance": (.24, .24, -.08, -.23, 0),
    "ShockPanic": (-.14, -.14, 0, 0, .06),
    "WinkTongue": (1, 0, 0, 0, 0),
    "PuffedAngry": (.29, .29, .29, 0, 0),
    "MartialFocus": (.55, .55, .34, 0, 0),
    "MouthOpen": (0, 0, 0, 0, 0),
    "LookLeft": (0, 0, 0, -.19, 0),
    "LookRight": (0, 0, 0, .19, 0),
    "LookUp": (0, 0, 0, 0, .15),
    "LookDown": (0, 0, 0, 0, -.15),
}

# Width multiplier, half-open height and additional corner lift, in fractions
# of standing height. The smile already present in the rest pose is retained.
LIPS = {
    "Smile": (1.11, .009, .006),
    "BellyLaugh": (1.13, .022, .004),
    "SideGlance": (.83, .006, -.004),
    "ShockPanic": (.51, .023, -.01),
    "WinkTongue": (1.02, .019, .001),
    "PuffedAngry": (.72, .006, -.016),
    "MartialFocus": (.92, .004, -.011),
    "MouthOpen": (1., .02, 0),
}


def _surface(cage, x, z):
    rx, ry, y = cage.profile(z)
    return y + ry*np.sqrt(np.maximum(0, 1-(x/rx)**2))


def _constraints(cage):
    """Keep both triangulations of every quad facing outwards."""
    movable = np.zeros(len(cage.points), dtype=bool)
    for feature in cage.features.values():
        movable[[k for k, *_ in feature]] = True
    tri = np.array([(f[i-2], f[i-1], f[i]) for f in cage.faces
                    if any(movable[k] for k in f) for i in range(1 if len(f) == 3 else 4)])
    a, b, c = cage.points[tri].transpose(1, 0, 2)
    normal = np.cross(b-a, c-a)
    unit = normal / np.linalg.norm(normal, axis=1)[:, None]
    forward = np.broadcast_to((0., 1., 0.), normal.shape)
    axes = np.stack((unit, forward), axis=1)
    area = np.sum(normal[:, None] * axes, axis=-1)
    if area.min() <= 0:
        raise ValueError("Feature already folded in the rest cage")
    return tri, axes, area, movable


def _areas(poses, tri, axes):
    # For a convex blend with weights w, projected signed area is w.T A w.
    # Check every coefficient, including the cross terms between expressions.
    a, b, c = poses[:, tri].transpose(2, 1, 0, 3)
    x = np.cross(axes[:, :, None], (b-a)[:, None])
    matrix = x @ (c-a)[:, None].swapaxes(-1, -2)
    return (matrix + matrix.swapaxes(-1, -2))*.5


def shapes(cage):
    """Relax tight lip corners without moving the rest pose or the outer rim."""
    poses = np.stack([cage.points] + [target(cage, name) for name in EYES])
    tri, axes, area, movable = _constraints(cage)
    can_move = np.any(poses != poses[0], axis=2) & movable
    active = np.arange(len(tri))
    for step in range(120):
        if step % 20 == 0:
            active = np.arange(len(tri))
        metric = _areas(poses, tri[active], axes[active])
        deficit = .03*area[active, :, None, None] - metric
        face, plane, i, j = np.where(deficit > 1e-9)
        if not len(face):
            if len(active) == len(tri):
                return dict(zip(EYES, poses[1:]))
            active = np.arange(len(tri))
            continue
        index = active[face]
        ids = tri[index]
        a, b, c = poses[j[:, None], ids].transpose(1, 0, 2)
        gradient = np.cross(np.stack((b-c, c-a, a-b), axis=1), axes[index, plane, None])
        gradient *= can_move[i[:, None], ids, None]
        size = np.sum(gradient**2, axis=(1, 2))
        distance = deficit[face, plane, i, j] / np.maximum(size, 1e-16)
        delta = gradient*distance[:, None, None]
        # Average simultaneous constraints touching a single vertex.
        flat = i[:, None]*len(cage.points) + ids
        unique, inverse = np.unique(flat.ravel(), return_inverse=True)
        count = np.bincount(inverse)
        change = np.zeros((len(unique), 3))
        np.add.at(change, inverse, delta.reshape(-1, 3))
        poses.reshape(-1, 3)[unique] += .65*change/count[:, None]
        active = np.unique(index)
    if np.min(_areas(poses, tri, axes)/area[:, :, None, None]) <= 0:
        raise ValueError(f"{cage.name}: folded eyelid or lip during a blend")
    return dict(zip(EYES, poses[1:]))


def target(cage, name):
    """Return a new absolute shape. Support rings fade into the original skin."""
    points = cage.points.copy()
    left, right, slope, horizontal, vertical = EYES[name]
    radius = cage.form.eyes[2]
    for part, changes in cage.features.items():
        ids, u, v, weight = np.asarray(changes).T
        idx = ids.astype(int)
        x, y, z = points[idx].T
        rest = _surface(cage, x, z)
        if part == "Mouth":
            if name not in LIPS:
                continue
            scale, opened, lift = LIPS[name]
            center, width, height, _ = cage.form.smile
            x += weight * u*width*(scale-1)
            if name == "MouthOpen":
                opened = max(height+.006, opened)
            # Keep the upper lip clear of the eyes on short faces.
            clearance = cage.form.eyes[1] - 1.31*radius - center
            opened = min(opened, max(height, clearance*.96))
            dz = (opened-height)*v + lift*(u*u-.4)
            z += weight*(dz - max(0, opened-height)*.37)
            if name == "WinkTongue":
                protrude = np.maximum(0, -v)*(1-u*u)*weight
                z -= .007*protrude
                y += .013*protrude
        else:
            side = -1 if part == "EyeL" else 1
            close = left if side == -1 else right
            if not (close or slope or horizontal or vertical):
                continue
            # Shift the iris, tapering to zero at the eyelid. Squash the globe
            # into a shallow arc on closure, leaving a positive lid aperture.
            pupil = np.clip((1 - np.hypot(u, v))/.39, 0, 1)
            x += radius * horizontal * pupil
            arc = (.23 if name == "BellyLaugh" else -.12)*(1-u*u)
            z += radius*(pupil*vertical + weight*(close*(arc-.925*v) + side*slope*u))
            y -= np.maximum(0, y-rest)*max(0, close)*.89
        points[idx] = np.column_stack((x, y+_surface(cage, x, z)-rest, z))

    if name == "PuffedAngry":
        ex, ez, _ = cage.form.eyes
        x, y, z = points.T
        cheeks = np.exp(-((np.abs(x)-ex*1.35)/.064)**2 - ((z-ez+.059)/.05)**2)
        y += .014*cheeks * (y > .1) * (cheeks > .005) * (np.asarray(cage.parts) == "Head")
    return points


def add_keys(obj, cage, height):
    obj.shape_key_add(name="Basis", from_mix=False)
    for name, pose in shapes(cage).items():
        key = obj.shape_key_add(name=name, from_mix=False)
        key.data.foreach_set("co", (pose*height).astype(np.float32).ravel())
        key.value = 0.
    obj.active_shape_key_index = 0
    obj.data.update()


if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    from blender_cast import main
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [], before_export=add_keys)
