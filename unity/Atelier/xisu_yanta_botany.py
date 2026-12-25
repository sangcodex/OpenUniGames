"""Old Xi'an plane trees, bamboo clusters, peony beds and vintage bicycles for XISU Yanta."""
from __future__ import annotations

from math import atan2, cos, degrees, hypot, radians, sin, tau
from random import Random

# Load FOLDBOOK_DIECUT before importing Shapely inside Blender.
from campus_plan import Plan, box_at, merge

import shapely as sh
from craft import CORE, CREAM, CUT, GOLD, KRAFT, NAVY, RED, TEAL, Book, Part, Vector, X, Y, Z, tint
from garden import blossom, cushion, tuft

_WUTONG_BARK = ("9d8e72", "7b6e56", "c5b799", "6e7654")
_WUTONG_CANOPY = ("67934c", "7ea54b", "a6b546", "c9b148", "53814b")
_FALLEN_LEAF = ("c87e38", "dfa541", "b45e32", "d3933b")
_BAMBOO_STALK = ("4b8c52", "5a9c5a", "3d7847", "6aa861")
_BAMBOO_LEAF = ("5fa258", "78b563", "4b8c50", "8dc26e")
_PEONY_COLORS = ("d94c64", "f292a7", "ffd166", CREAM)
_VINTAGE_BIKES = ("285c4a", "223b52", "9d3a32", "b88538", "3c696f")


def _mottled_bough(
    p: Part,
    path: list[Vector],
    radius: float,
    end: float = 0.032,
    edges: int = 7,
) -> None:
    """Sweep a mottled pale-and-olive plane-tree bark branch."""
    sections: list[list[Vector]] = []
    count = len(path) - 1
    for i, node in enumerate(path):
        axis = (path[min(count, i + 1)] - path[max(0, i - 1)]).normalized()
        v = axis.cross(Z if abs(axis.z) < 0.95 else X).normalized()
        u = axis.cross(v)
        r = radius + (end - radius) * (i / count) ** 0.80
        sections.append([node + (v * cos(a * tau / edges) + u * sin(a * tau / edges)) * r for a in range(edges)])
    for i, (a, b) in enumerate(zip(sections, sections[1:])):
        for c in range(edges):
            p.face([a[c - 1], a[c], b[c], b[c - 1]], _WUTONG_BARK[(c * 3 + i * 2) % 4], "Kraft")
    p.face(sections[-1], CUT, "Kraft")


def _wutong_leaf(p: Part, base: Vector, outward: Vector, size: float, dye: str) -> None:
    """Fold a broad palmate plane-tree leaf with three crisp folded lobes."""
    forward = outward.normalized()
    right = forward.cross(Y)
    if right.length_squared < 0.001:
        right = X
    right.normalize()
    up = right.cross(forward).normalized()
    stem = base + forward * (size * 0.24)
    p.rod(base, stem, max(0.008, size * 0.034), "96743b", "Kraft", 4, max(0.006, size * 0.022))
    tip = stem + forward * (size * 0.86) + up * (size * 0.08)
    for sign, shade in ((-1, dye), (1, tint(dye, 0.14, CREAM))):
        wing = stem + forward * (size * 0.42) + right * (sign * size * 0.56) + up * (size * 0.03)
        notch = stem + forward * (size * 0.54) + right * (sign * size * 0.24) + up * (size * 0.06)
        p.face([stem, tip, notch] if sign > 0 else [stem, notch, tip], shade, "Leaf")
        p.face([stem, notch, wing] if sign > 0 else [stem, wing, notch], tint(shade, -0.06), "Leaf")


def wutong_tree(p: Part) -> None:
    """Fold an old Xi'an French plane tree with mottled bark, broad canopy and fallen leaves."""
    rng = Random(195205)
    trunk = [
        Vector((0, -0.09, 0)),
        Vector((0.025, 0.78, -0.015)),
        Vector((-0.045, 1.88, 0.028)),
        Vector((0.036, 2.74, -0.022)),
        Vector((0.11, 3.62, 0.06)),
    ]
    _mottled_bough(p, trunk, 0.285, 0.095, 8)
    for k in range(5):
        ang = k * tau / 5 + 0.18
        p.rod(
            (0.36 * cos(ang), -0.02, 0.36 * sin(ang)),
            (0.0, 0.34, 0.0),
            0.078,
            _WUTONG_BARK[k % 4],
            "Kraft",
            5,
            0.045,
        )

    for j in range(9):
        angle = j * 2.39996 + 0.24
        radial = X * cos(angle) + Z * sin(angle)
        tip = radial * (2.05 - 0.08 * j) + Y * (3.35 + 0.18 * j)
        start = trunk[2 if j < 4 else 3]
        elbow = start.lerp(tip, 0.52) + Y * 0.14
        _mottled_bough(p, [start, elbow, tip], 0.132, 0.034, 6)
        lateral = radial.cross(Y)
        for i in range(3):
            # Sculpted volumetric foliage puffs tilted organically along 3D bough axes (zero flat parasols).
            offset = lateral * ((i - 1) * 0.56) + radial * (0.28 if i == 1 else -0.14) + Y * (0.38 if i == 1 else -0.10 + rng.uniform(-0.10, 0.14))
            cluster = tip + offset
            normal = (radial * 0.72 + Y * 0.52 + lateral * (0.46 * (i - 1))).normalized()
            dye = _WUTONG_CANOPY[(j + i) % 5]
            p.disc(cluster, rng.uniform(0.46, 0.62), rng.uniform(0.46, 0.60), tint(dye, -0.06), "Leaf", 7, depth=rng.uniform(0.44, 0.60))
            cushion(p, cluster + normal * 0.24, rng.uniform(0.58, 0.74), 0.90, dye, normal, 23 * j + i, "Leaf")
            if i == 1:
                # Hanging spherical plane-tree seed ball under the bough.
                ball_top = cluster - Y * 0.22
                ball_low = ball_top - Y * 0.26
                p.rod(ball_top, ball_low, 0.012, "8e6c3b", "Kraft", 4)
                p.disc(ball_low, 0.068, 0.095, "b08946", "Kraft", 7)
        for k in range(2):
            leaf_dir = (radial * 0.82 + lateral * (0.48 if k == 0 else -0.48) + Y * 0.30).normalized()
            _wutong_leaf(p, tip + leaf_dir * 0.58, leaf_dir, 0.34, _WUTONG_CANOPY[(j + k + 2) % 5])

    crown = trunk[-1] + Y * 0.52
    p.disc(crown, 0.74, 0.64, _WUTONG_CANOPY[0], "Leaf", 8, depth=0.70)
    cushion(p, crown + Y * 0.26, 0.74, 0.90, _WUTONG_CANOPY[2], (Y * 0.76 + X * 0.42).normalized(), 101, "Leaf")
    cushion(p, crown + Y * 0.58 - Z * 0.18, 0.60, 0.90, _WUTONG_CANOPY[3], (Y * 0.72 - Z * 0.46).normalized(), 103, "Origami")

    # Fallen amber plane-tree leaves scattered around the base.
    for j in range(15):
        a = j * 2.39996 + 0.31
        d = X * cos(a) + Z * sin(a)
        spot = d * rng.uniform(0.48, 1.38) + Y * 0.018
        _wutong_leaf(p, spot, (d + Y * 0.05).normalized(), rng.uniform(0.18, 0.26), _FALLEN_LEAF[j % 4])


def bamboo_clump(p: Part) -> None:
    """Fold a lush multi-stalk segmented paper bamboo cluster with nodal rings and lance leaves."""
    rng = Random(195208)
    stalks = 8
    for i in range(stalks):
        ang = tau * i / stalks + rng.uniform(-0.18, 0.18)
        rad = rng.uniform(0.10, 0.42)
        base = Vector((rad * cos(ang), -0.05, rad * sin(ang)))
        lean = Vector((cos(ang), 0, sin(ang))) * rng.uniform(0.28, 0.72)
        height = rng.uniform(3.45, 5.15)
        segs = 8
        prev = base
        stalk_dye = _BAMBOO_STALK[i % 4]
        for s in range(1, segs + 1):
            t = s / segs
            nxt = base + lean * (t ** 1.45) + Y * (height * t)
            r0 = 0.052 * (1.0 - 0.52 * (s - 1) / segs)
            r1 = 0.052 * (1.0 - 0.52 * t)
            p.rod(prev, nxt, r0, stalk_dye, "Kraft", 6, r1)
            if s < segs:
                p.disc(nxt, r1 * 1.28, 0.026, "d7d8a3", "Card", 6)
            if s >= 4:
                for b_idx in range(2):
                    la = ang + (b_idx * 2 - 1) * 0.92 + s * 0.55
                    ld = Vector((cos(la), 0.36 - 0.08 * b_idx, sin(la))).normalized()
                    twig = nxt + ld * rng.uniform(0.24, 0.42)
                    p.rod(nxt, twig, 0.012, stalk_dye, "Leaf", 4, 0.007)
                    for leaf_k in range(3):
                        side_v = Vector((-sin(la), 0, cos(la)))
                        tip = twig + (ld * 0.85 + side_v * ((leaf_k - 1) * 0.44) - Y * 0.24) * rng.uniform(0.32, 0.50)
                        p.blade(
                            twig,
                            tip,
                            side_v * 0.068,
                            Y * 0.036,
                            _BAMBOO_LEAF[(i + s + leaf_k) % 4],
                            "Leaf",
                        )
            prev = nxt
    tuft(p, (0, 0.0, 0), 0.42, _BAMBOO_LEAF, 17, 7)


def peony_bed(p: Part, radius: float = 1.12, seed: int = 0) -> None:
    """Fold a low Chang'an octagonal brick-and-stone peony and osmanthus planter."""
    rng = Random(710061 + seed)
    p.disc((0, 0.12, 0), radius, 0.20, "b84b39", "Kraft", 8, edge="913629")
    p.ring((0, 0.22, 0), radius + 0.04, 0.14, 0.075, "f4e9d3", "Card", 8, edge="cfc3ad")
    p.disc((0, 0.18, 0), radius - 0.10, 0.05, "5c8f4b", "Leaf", 8)
    for i in range(13):
        f = ((i + 0.5) / 13.0) ** 0.5
        ang = (i + seed) * 2.39996
        fx = cos(ang) * (radius - 0.20) * f
        fz = sin(ang) * (radius - 0.20) * f
        if i % 3 == 0:
            tuft(p, (fx, 0.18, fz), rng.uniform(0.26, 0.42), ("4c844a", "679c54", "86b25c"), seed + i, 6)
        else:
            stem_h = rng.uniform(0.26, 0.48)
            p.rod((fx, 0.18, fz), (fx, 0.18 + stem_h, fz), 0.015, "4a8248", "Leaf", 4, 0.010)
            blossom(
                p,
                (fx, 0.18 + stem_h, fz),
                rng.uniform(0.15, 0.225),
                _PEONY_COLORS[(i + seed) % 4],
                6,
                2,
                seed=seed + i * 0.4,
                stock="Washi",
            )


def bicycles(p: Part) -> None:
    """Fold a vintage five-bicycle student parking rack with woven baskets and steel hoops."""
    for z in (-0.18, 0.18):
        p.rod((-1.58, 0.055, z), (1.58, 0.055, z), 0.024, "425666", n=6)
    for slot in range(6):
        sx = (slot - 2.5) * 0.62
        p.stroke([(sx, 0.055, -0.18), (sx, 0.24, -0.07), (sx, 0.24, 0.07), (sx, 0.055, 0.18)], 0.024, "596e7d")
    for i, dye in enumerate(_VINTAGE_BIKES):
        p.local(((i - 2) * 0.69, 0, 0), (0, 78 + 3 * (i % 2), 0))
        for wheel_x in (-0.47, 0.47):
            rim = [(wheel_x + 0.298 * cos(tau * j / 16), 0.344 + 0.298 * sin(tau * j / 16), 0) for j in range(17)]
            p.stroke(rim, 0.046, NAVY)
            for k in range(4):
                t = k * tau / 8
                p.beam(
                    (wheel_x - 0.28 * cos(t), 0.344 - 0.28 * sin(t), 0),
                    (wheel_x + 0.28 * cos(t), 0.344 + 0.28 * sin(t), 0),
                    0.013,
                    CREAM,
                )
        p.stroke([(-0.47, 0.344, 0), (-0.204, 0.798, 0), (-0.058, 0.33, 0), (-0.47, 0.344, 0)], 0.046, dye)
        p.stroke([(-0.058, 0.33, 0), (0.344, 0.704, 0), (0.47, 0.344, 0)], 0.05, dye)
        p.beam((0.344, 0.704, 0), (-0.204, 0.734, 0), 0.046, dye)
        p.beam((0.344, 0.704, 0), (0.272, 1.012, 0), 0.035, CORE)
        p.rod((0.272, 1.012, -0.208), (0.272, 1.012, 0.208), 0.026, NAVY, n=6)
        p.slab((-0.204, 0.846, 0), (0.22, 0.084, 0.138), "6e412c")
        p.oval((-0.058, 0.33, -0.066), 0.088, 0.088, 0.048, KRAFT, n=10)
        p.slab((0.51, 0.792, 0), (0.224, 0.176, 0.254), "c5935a", "Kraft", "9a6e3e")
    p.local()


def _road_verge_points(
    plan: Plan,
    focus: sh.Geometry,
    step: float,
    offsets: tuple[float, ...],
) -> list[tuple[float, float, float]]:
    candidates: list[tuple[float, float, float]] = []
    for line, width in zip(plan.sidewalks, plan.widths, strict=True):
        if line.distance(focus) > 26.0:
            continue
        length = int(line.length)
        for dist in range(2, max(2, length - 1), max(2, int(round(step)))):
            a = line.interpolate(dist)
            if a.distance(focus) > 28.0:
                continue
            b = line.interpolate(min(line.length, dist + 0.25))
            heading = atan2(b.y - a.y, b.x - a.x)
            for offset in offsets:
                for side in (-1, 1):
                    px = a.x - sin(heading) * side * (width * 0.5 + offset)
                    pz = a.y + cos(heading) * side * (width * 0.5 + offset)
                    yaw = -degrees(heading) + (180.0 if side < 0 else 0.0)
                    candidates.append((px, pz, yaw))
    return candidates


def plantings(book: Book, plan: Plan, extra_reserved: sh.Geometry | None = None) -> sh.Geometry:
    """Place verified French plane trees, bamboo court clumps, peony beds and bicycle racks."""
    rng = Random(195209)
    front_clear = merge(sh.Point(*s.front).buffer(5.08) for s in plan.sites.values())
    entry_clear = plan.entry.buffer(5.8)
    approaches = sh.MultiLineString(
        [[s.front, s.world(0, -s.d * 0.5 - 8.5)] for s in plan.sites.values() if s.room]
    ).buffer(1.65, quad_segs=3)

    landmark_pads: list[sh.Geometry] = []
    for key, pad_r in (("FoundingStele", 4.6), ("SilkPavilion", 4.8), ("EastGarden", 5.2)):
        if key in plan.sites:
            site = plan.sites[key]
            landmark_pads.append(sh.Point(site.x, site.z).buffer(pad_r))
    if extra_reserved is not None and not extra_reserved.is_empty:
        landmark_pads.append(extra_reserved.buffer(0.65))

    exclusions = merge(
        [
            plan.beds.buffer(2.35),
            plan.pavement.buffer(0.98),
            plan.wet.buffer(1.35),
            plan.sport.buffer(1.85),
            plan.guards.buffer(2.25),
            plan.signs,
            approaches,
            front_clear,
            entry_clear,
            *landmark_pads,
        ]
    )
    tree_safe = (plan.available - exclusions) & plan.edge.buffer(-1.95)
    bike_safe = (plan.available - exclusions) & plan.edge.buffer(-1.60)
    bed_safe = (plan.available - exclusions) & plan.edge.buffer(-1.65)
    sh.prepare(tree_safe)
    sh.prepare(bike_safe)
    sh.prepare(bed_safe)

    placed_trees: list[tuple[float, float, float]] = []
    reserved_boxes: list[sh.Geometry] = []
    dies: dict[str, Part] = {}
    counts = {"Wutong": 0, "Bamboo": 0}

    def add_tree(kind: str, x: float, z: float, min_gap: float = 4.35) -> bool:
        if not sh.contains_xy(tree_safe, x, z):
            return False
        if any(hypot(x - ux, z - uz) < max(min_gap, ur) for ux, uz, ur in placed_trees):
            return False
        idx = counts[kind]
        name = f"Crown_{kind}{idx:02d}"
        pos = (x, plan.floor(x, z), z)
        rot = (0.0, rng.uniform(0.0, 360.0), 0.0)
        scale = 1.0 if idx == 0 else rng.uniform(0.90, 1.12)
        if kind not in dies:
            node = book.part(name, pos, rot, scale=(scale,) * 3)
            if kind == "Wutong":
                wutong_tree(node)
            else:
                bamboo_clump(node)
            dies[kind] = node
        else:
            node = book.link(dies[kind], name, pos, rot, scale=(scale,) * 3)
        trunk_w = 0.56 if kind == "Wutong" else 0.72
        book.block((0, 0, 0), trunk_w, trunk_w, 2.5, role="Trunk", parent=node)
        counts[kind] += 1
        placed_trees.append((x, z, min_gap))
        reserved_boxes.append(box_at(x, z, (3.65 if kind == "Wutong" else 2.55) * scale, (3.65 if kind == "Wutong" else 2.55) * scale, 0))
        return True

    # 1. Lush BambooCourt clusters (plus cultural bamboo framing near HanCollege & SilkPavilion).
    han_bamboo_clear = plan.sites["HanCollege"].outline.buffer(4.85) if "HanCollege" in plan.sites else None
    bamboo_candidates: list[tuple[float, float]] = []
    if "BambooCourt" in plan.sites:
        bc = plan.sites["BambooCourt"]
        span_x = max(bc.w, 18.0)
        span_z = max(bc.d, 18.0)
        cols = max(4, int(span_x / 3.4))
        rows = max(4, int(span_z / 3.4))
        yaw_rad = radians(bc.angle)
        for row in range(-rows // 2, rows // 2 + 1):
            for col in range(-cols // 2, cols // 2 + 1):
                lx = col * 3.4 + (row % 2) * 1.45 + rng.uniform(-0.3, 0.3)
                lz = row * 3.3 + rng.uniform(-0.3, 0.3)
                wx = bc.x + lx * cos(yaw_rad) + lz * sin(yaw_rad)
                wz = bc.z - lx * sin(yaw_rad) + lz * cos(yaw_rad)
                bamboo_candidates.append((wx, wz))
    for anchor_key in ("HanCollege", "SilkPavilion"):
        if anchor_key in plan.sites:
            anc = plan.sites[anchor_key]
            # Keep bamboo culms strictly >= 4.85m off HanCollege wall footprint edges.
            for ring_r in (max(anc.w, anc.d) * 0.5 + 5.2, max(anc.w, anc.d) * 0.5 + 8.0):
                for k in range(14):
                    a = tau * k / 14 + 0.18
                    bamboo_candidates.append((anc.x + ring_r * cos(a), anc.z + ring_r * sin(a)))
    for bx, bz in bamboo_candidates:
        if counts["Bamboo"] >= 24:
            break
        if han_bamboo_clear is not None and sh.contains_xy(han_bamboo_clear, bx, bz):
            continue
        add_tree("Bamboo", bx, bz, 3.25)

    # 2. Iconic old Xi'an French plane trees (Crown_Wutong00..43) lining WutongWalk, WestWalk & avenues.
    wutong_candidates: list[tuple[float, float]] = []
    for avenue_key in ("WutongWalk", "WestWalk", "Plaza", "SouthYard", "LinguaGarden"):
        if avenue_key not in plan.sites:
            continue
        av = plan.sites[avenue_key]
        limit_dist = (36.0 if avenue_key == "WutongWalk" else 22.0) + max(av.w, av.d) * 0.5
        focus = sh.Point(av.x, av.z).buffer(max(av.w, av.d) * 0.5 + 8.0)
        for line, width in zip(plan.sidewalks, plan.widths, strict=True):
            if line.distance(focus) > 18.0:
                continue
            steps = int(line.length)
            for dist in range(2, max(2, steps - 1), 5):
                a = line.interpolate(dist)
                if a.distance(sh.Point(av.x, av.z)) > limit_dist:
                    continue
                b = line.interpolate(min(line.length, dist + 0.25))
                heading = atan2(b.y - a.y, b.x - a.x)
                for side in (-1, 1):
                    for offset in (1.35, 1.85, 2.45):
                        wx = a.x - sin(heading) * side * (width * 0.5 + offset)
                        wz = a.y + cos(heading) * side * (width * 0.5 + offset)
                        if sh.contains_xy(tree_safe, wx, wz):
                            wutong_candidates.append((wx, wz))
                            break
        if avenue_key == "WutongWalk":
            along = max(av.w, av.d, 44.0)
            horizontal = av.w >= av.d
            yaw_rad = radians(av.angle)
            steps = max(8, int(along / 5.0))
            for idx in range(-steps // 2, steps // 2 + 1):
                u = idx * 5.0
                for side in (-1, 1):
                    for v in (3.4, 4.8, 6.2):
                        lx = u if horizontal else side * v
                        lz = side * v if horizontal else u
                        wx = av.x + lx * cos(yaw_rad) + lz * sin(yaw_rad)
                        wz = av.z - lx * sin(yaw_rad) + lz * cos(yaw_rad)
                        wutong_candidates.append((wx, wz))

    # Fallback verges along all main lanes to guarantee a lush plane-tree canopy up to 44 trees.
    for line, width, kind in zip(plan.sidewalks, plan.widths, plan.kinds, strict=True):
        if kind == "path":
            continue
        for dist in range(4, max(4, int(line.length) - 2), 7):
            a = line.interpolate(dist)
            b = line.interpolate(min(line.length, dist + 0.25))
            heading = atan2(b.y - a.y, b.x - a.x)
            for side in (-1, 1):
                wx = a.x - sin(heading) * side * (width * 0.5 + 1.65)
                wz = a.y + cos(heading) * side * (width * 0.5 + 1.65)
                wutong_candidates.append((wx, wz))

    for wx, wz in wutong_candidates:
        if counts["Wutong"] >= 44:
            break
        add_tree("Wutong", wx, wz, 4.45)

    # 3. Chang'an peony & osmanthus flowerbeds tucked into scenic lawn pockets.
    placed_beds: list[tuple[float, float]] = []
    bed_die: Part | None = None
    bed_anchors = [
        plan.sites[k]
        for k in ("Plaza", "LinguaGarden", "EastGarden", "SouthYard", "HeritageMain", "YantaLibrary", "HanCollege")
        if k in plan.sites
    ]
    for anc in bed_anchors:
        for ring_r in (max(anc.w, anc.d) * 0.5 + 3.2, max(anc.w, anc.d) * 0.5 + 6.8):
            for k in range(12):
                if len(placed_beds) >= 14:
                    break
                a = tau * k / 12 + 0.25
                fx = anc.x + ring_r * cos(a)
                fz = anc.z + ring_r * sin(a)
                if not bed_safe.contains(sh.Point(fx, fz).buffer(1.35)):
                    continue
                if any(hypot(fx - tx, fz - tz) < 3.1 for tx, tz, _ in placed_trees):
                    continue
                if any(hypot(fx - ox, fz - oz) < 7.5 for ox, oz in placed_beds):
                    continue
                idx = len(placed_beds)
                name = f"Sprig_Peony{idx:02d}"
                pos = (fx, plan.floor(fx, fz), fz)
                rot = (0.0, rng.uniform(0.0, 360.0), 0.0)
                if bed_die is None:
                    bed = book.part(name, pos, rot)
                    peony_bed(bed, 1.10, idx)
                    bed_die = bed
                else:
                    bed = book.link(bed_die, name, pos, rot)
                book.block((0, 0, 0), 2.18, 2.18, 0.55, role="Planter", parent=bed)
                placed_beds.append((fx, fz))
                reserved_boxes.append(sh.Point(fx, fz).buffer(1.65))

    # 4. Vintage student bicycle racks (Read_Bikes00..09) near teaching, dining and residential hubs.
    bike_hubs = [
        s.outline
        for s in plan.sites.values()
        if s.form in ("teaching", "school", "lab", "house", "dining")
    ]
    placed_bikes: list[tuple[float, float]] = []
    master_rack: Part | None = None
    if bike_hubs:
        hub_union = merge(bike_hubs)
        for bx, bz, byaw in _road_verge_points(plan, hub_union, 7.0, (1.95, 2.35, 2.85)):
            if len(placed_bikes) >= 10:
                break
            if any(hypot(bx - ox, bz - oz) < 11.5 for ox, oz in placed_bikes):
                continue
            footprint = box_at(bx, bz, 3.76, 1.92, byaw)
            if not bike_safe.contains(footprint):
                continue
            if any(hypot(bx - tx, bz - tz) < 3.45 for tx, tz, _ in placed_trees):
                continue
            if any(hypot(bx - px, bz - pz) < 3.0 for px, pz in placed_beds):
                continue
            idx = len(placed_bikes)
            name = f"Read_Bikes{idx:02d}"
            pos = (bx, plan.floor(bx, bz), bz)
            if master_rack is None:
                rack = book.part(name, pos, (0.0, byaw, 0.0))
                bicycles(rack)
                master_rack = rack
            else:
                rack = book.link(master_rack, name, pos, (0.0, byaw, 0.0))
            book.block((0, 0, 0), 3.48, 1.64, 1.05, role="Bench", parent=rack)
            placed_bikes.append((bx, bz))
            reserved_boxes.append(footprint)

    print(
        plan.name,
        "wutong",
        counts["Wutong"],
        "bamboo",
        counts["Bamboo"],
        "peonies",
        len(placed_beds),
        "bikes",
        len(placed_bikes),
    )
    return merge(reserved_boxes) if reserved_boxes else sh.Polygon()
