"""Lotus pond waterbirds, bridge lanterns, shore willows and stepped SilkPool fountains."""
from __future__ import annotations

from math import atan2, cos, degrees, hypot, pi, sin, tau
from random import Random

# Load FOLDBOOK_DIECUT before importing Shapely inside Blender.
from campus_plan import Plan, merge

import shapely as sh
from campus_river import pleats, willow
from craft import CORE, CREAM, GOLD, INK, Book, Part, Vector, Y, Z, tint
from garden import blossom, tuft

_SWAN_SHADE = "e9e2d1"
_SWAN_WING = "fffdf6"
_SWAN_FOLD = "d8ccb4"
_BILL_BASE = "de5d24"
_BILL_TIP = "f79535"
_STONE = "dfd4c0"
_GRANITE = "c5b7a1"
_GRANITE_DARK = "a49782"
_BOAT_TONES = (CREAM, "bfe8ec", "ffd6df", "ffe5a3")
_ORBIT_CLEARANCE = 1.85
_GUARD_CLEARANCE = 3.5
_DOCK_SWAN_CLEARANCE = 3.5
_DOCK_REED_CLEARANCE = 7.0
_MIN_ORBIT_RADIUS = 3.0


def white_waterbird(
    book: Book,
    index: int,
    x: float,
    z: float,
    radius: float,
    scale: float,
) -> None:
    """Fold an articulated white paper waterbird matching the KemingFlock pivot contract."""
    pivot = book.part(f"PoolOrbit{index}", (x, -0.043, z))
    body = book.part(f"Goose{index}", (0, 0, radius), parent=pivot, scale=(scale,) * 3)
    pleats(
        body,
        [
            (-0.688, 0.272, 0.017, 0.058),
            (-0.458, 0.151, 0.119, 0.196),
            (-0.196, 0.126, 0.212, 0.289),
            (0.126, 0.124, 0.197, 0.266),
            (0.338, 0.172, 0.128, 0.167),
            (0.414, 0.174, 0.026, 0.062),
        ],
        _SWAN_SHADE,
        CREAM,
        12,
    )
    for sign in (-1, 1):
        root = Vector((0.154, 0.184, 0.214 * sign))
        crest = Vector((-0.132, 0.354, 0.184 * sign))
        tail = Vector((-0.574, 0.326, 0.144 * sign))
        belly = Vector((-0.224, 0.106, 0.294 * sign))
        crease = Vector((-0.198, 0.248, 0.334 * sign))
        for a, b, tone in (
            (root, crest, _SWAN_WING),
            (crest, tail, CREAM),
            (tail, belly, _SWAN_SHADE),
            (belly, root, "f5efe1"),
        ):
            body.panel([a, b, crease], (0, -0.014, -0.018 * sign), tone, "Origami", _SWAN_FOLD)
        for i in range(5):
            start = (0.168 - 0.032 * i, 0.134 + 0.041 * i, (0.216 - 0.011 * i) * sign)
            end = (-0.562 + 0.062 * i, 0.312 + 0.043 * i, (0.188 - 0.022 * i) * sign)
            body.blade(
                start,
                end,
                Y * 0.108,
                Z * (0.172 * sign),
                tint(_SWAN_WING, 0.028 * i, _SWAN_SHADE),
                "Origami",
                fold=_SWAN_FOLD,
            )
        body.flat(
            [(-0.046, 0.122 * sign), (-0.254, 0.058 * sign), (-0.296, 0.208 * sign)],
            -0.069,
            0.029,
            "ea8534",
        )

    neck = book.part(f"GooseNeck{index}", (0.272, 0.212, 0), parent=body)
    sleeve = [
        (0, -0.046, 0.118),
        (0.092, 0.081, 0.112),
        (0.141, 0.206, 0.082),
        (0.116, 0.326, 0.073),
        (0.044, 0.432, 0.064),
        (-0.014, 0.552, 0.058),
        (-0.004, 0.654, 0.067),
        (0.056, 0.708, 0.083),
    ]
    previous: list[tuple[float, float, float]] | None = None
    for x0, y0, r in sleeve:
        ring = [(x0 + r * cos(i * tau / 10), y0, r * sin(i * tau / 10)) for i in range(10)]
        if previous is None:
            neck.face(ring, _SWAN_SHADE, "Origami")
        else:
            for i in range(10):
                shade = tint(_SWAN_WING, 0.035 * (i % 3), _SWAN_SHADE)
                neck.face([previous[i - 1], ring[i - 1], ring[i], previous[i]], shade, "Origami")
        previous = ring
    if previous is not None:
        neck.face(reversed(previous), CREAM, "Origami")

    head = book.part(f"GooseHead{index}", (0.056, 0.69, 0), parent=neck)
    pleats(
        head,
        [
            (-0.084, 0.003, 0.036, 0.052),
            (-0.043, 0.028, 0.091, 0.073),
            (0.049, 0.026, 0.115, 0.105),
            (0.136, 0.012, 0.085, 0.081),
            (0.162, -0.008, 0.046, 0.061),
        ],
        _SWAN_SHADE,
        CREAM,
    )
    head.rod((0.126, 0.024, 0), (0.154, 0.062, 0), 0.036, INK, n=8, top=0.024)
    pleats(
        head,
        [(0.121, 0.009, 0.055, 0.078), (0.192, -0.013, 0.043, 0.066), (0.284, -0.052, 0.025, 0.052)],
        _BILL_BASE,
        _BILL_TIP,
        8,
    )
    pleats(
        head,
        [(0.281, -0.051, 0.025, 0.051), (0.334, -0.072, 0.013, 0.033)],
        INK,
        "463c4b",
        8,
    )
    for sign in (-1, 1):
        head.oval((0.086, 0.058, 0.092 * sign), 0.023, 0.025, 0.015 * sign, INK, n=10)
        head.oval((0.094, 0.066, 0.108 * sign), 0.007, 0.008, 0.003 * sign, CREAM, n=6)

    wake = book.part(f"GooseWake{index}", (0, 0.02, 0), parent=body)
    for j in range(2):
        for start_angle in (34, 206):
            wake.ring(
                (-0.158 - j * 0.342, 0.007 * j, 0),
                0.63 + 0.324 * j,
                0.026,
                0.008,
                "dcfff6" if j == 0 else "9eece4",
                "Washi",
                20,
                start_angle,
                start_angle + 118,
                0.688,
            )


def _orbit_valid(
    lake: sh.Geometry,
    guards: sh.Geometry,
    dock: sh.Point,
    x: float,
    z: float,
    r: float,
    dock_gap: float = _DOCK_SWAN_CLEARANCE,
) -> bool:
    if r < _MIN_ORBIT_RADIUS:
        return False
    center = sh.Point(x, z)
    if not lake.contains(center.buffer(r + _ORBIT_CLEARANCE, quad_segs=64)):
        return False
    orbit_disc = center.buffer(r, quad_segs=64)
    return orbit_disc.distance(guards) >= _GUARD_CLEARANCE and orbit_disc.distance(dock) >= dock_gap


def _select_orbits(
    lake: sh.Geometry,
    guards: sh.Geometry,
    dock: sh.Point,
) -> tuple[tuple[float, float, float, float], tuple[float, float, float, float]]:
    preferred = ((36.0, -34.0, 4.4, 1.02), (54.0, -36.0, 3.3, 0.94))
    a, b = preferred
    if (
        _orbit_valid(lake, guards, dock, a[0], a[1], a[2], 5.0)
        and _orbit_valid(lake, guards, dock, b[0], b[1], b[2], 5.0)
        and hypot(a[0] - b[0], a[1] - b[1]) >= a[2] + b[2] + 1.8
    ):
        return preferred

    core = lake.buffer(-(_MIN_ORBIT_RADIUS + _ORBIT_CLEARANCE), quad_segs=32)
    if core.is_empty:
        raise ValueError("YantaLake is too narrow for a 3.0m waterbird orbit")
    minx, minz, maxx, maxz = core.bounds
    for dock_gap in (5.0, _DOCK_SWAN_CLEARANCE):
        candidates: list[tuple[float, float, float]] = []
        x = round(minx)
        while x <= maxx:
            z = round(minz)
            while z <= maxz:
                if sh.contains_xy(core, x, z):
                    for r in (4.6, 4.4, 4.0, 3.6, 3.3, 3.0):
                        if _orbit_valid(lake, guards, dock, x, z, r, dock_gap):
                            candidates.append((r, float(x), float(z)))
                            break
                z += 1.0
            x += 1.0
        candidates.sort(key=lambda item: (-item[0], item[1]))
        best_score = -1.0
        best_pair: tuple[tuple[float, float, float, float], tuple[float, float, float, float]] | None = None
        for idx, (r0, x0, z0) in enumerate(candidates[:140]):
            for r1, x1, z1 in candidates[idx + 1 : 220]:
                dist = hypot(x0 - x1, z0 - z1)
                if dist < r0 + r1 + 1.8:
                    continue
                score = (r0 + r1) * 4.0 + min(dist, 24.0)
                if score > best_score:
                    best_score = score
                    first, second = sorted(((x0, z0, r0), (x1, z1, r1)), key=lambda item: item[0])
                    best_pair = (
                        (first[0], first[1], first[2], 1.02),
                        (second[0], second[1], second[2], 0.94),
                    )
        if best_pair is not None:
            return best_pair
    raise ValueError("Unable to place two valid waterbird orbits inside YantaLake")


def _bridge_lanterns(book: Book, plan: Plan) -> None:
    """Mount four glowing red lanterns atop the corner handrail posts of YantaBridge."""
    if not plan.bridges:
        return
    mark = plan.bridges[0]
    w, d = mark["width"], mark["depth"]
    p = book.part("BridgeLanterns", (mark["x"], 0.0, mark["z"]), (0.0, mark["angle"], 0.0))
    for sx in (-1, 1):
        for sz in (-1, 1):
            lx = sx * (w * 0.5 - 0.16)
            lz = sz * (d * 0.5 - 0.085)
            # Slender dark iron bracket rising cleanly above the existing bridge handrail (y >= 1.04m).
            p.rod((lx, 1.04, lz), (lx, 2.02, lz), 0.036, "23394d", "Card", 6, 0.028)
            p.beam((lx, 1.98, lz), (lx, 1.98, lz - sz * 0.24), 0.038, "23394d")
            cz = lz - sz * 0.22
            p.rod((lx, 1.96, cz), (lx, 1.84, cz), 0.016, GOLD, "Gold", 5)
            p.rod((lx, 1.46, cz), (lx, 1.82, cz), 0.145, "ff5f42", "Lamplight", 6, 0.165)
            p.rod((lx, 1.82, cz), (lx, 1.92, cz), 0.21, "23394d", "Card", 6, 0.05)
            p.disc((lx, 1.44, cz), 0.155, 0.04, GOLD, "Gold", 6)
            p.rod((lx, 1.42, cz), (lx, 1.24, cz), 0.024, "b8352a", "Washi", 5, 0.01)


def _cattail(p: Part, x: float, z: float, h: float, seed: int) -> None:
    """Fold a cattail reed stalk cluster with velvety brown heads and grass tuft."""
    tuft(p, (x, -0.062, z), h * 0.88, ("467e58", "78a94a", "b7c052"), seed, 9)
    for k in range(2):
        ox = x + (0.09 if k else -0.06)
        oz = z + (0.05 if k else -0.05)
        sh_k = h * (0.94 if k == 0 else 0.78)
        p.rod((ox, -0.062, oz), (ox + 0.03, sh_k, oz), 0.015, "4a7e4f", "Leaf", 5, 0.010)
        p.rod((ox + 0.018, sh_k * 0.65, oz), (ox + 0.03, sh_k * 0.88, oz), 0.036, "6b3b24", "Kraft", 7, 0.032)


def _paper_boat(p: Part, x: float, z: float, yaw: float, scale: float, dye: str) -> None:
    """Fold a miniature floating origami paper boat with ripple ring."""
    p.local((x, -0.026, z), (0, yaw, 0), (scale, scale, scale))
    shade = tint(dye, 0.14, "94a8b0")
    keel_front = Vector((0.29, 0.055, 0))
    keel_back = Vector((-0.29, 0.055, 0))
    hull_fl = Vector((0.15, 0.005, 0.105))
    hull_fr = Vector((0.15, 0.005, -0.105))
    hull_bl = Vector((-0.15, 0.005, 0.105))
    hull_br = Vector((-0.15, 0.005, -0.105))
    gun_l = Vector((0, 0.092, 0.128))
    gun_r = Vector((0, 0.092, -0.128))
    sail_top = Vector((0, 0.235, 0))
    sail_fl = Vector((0.11, 0.048, 0.055))
    sail_fr = Vector((0.11, 0.048, -0.055))
    sail_bl = Vector((-0.11, 0.048, 0.055))
    sail_br = Vector((-0.11, 0.048, -0.055))
    for tri, tone in (
        ([keel_front, hull_fl, gun_l], dye),
        ([keel_back, gun_l, hull_bl], shade),
        ([hull_fl, hull_bl, gun_l], tint(dye, 0.06, CREAM)),
        ([keel_front, gun_r, hull_fr], shade),
        ([keel_back, hull_br, gun_r], dye),
        ([hull_br, hull_fr, gun_r], tint(dye, 0.06, CREAM)),
        ([hull_fl, hull_fr, hull_br, hull_bl], shade),
        ([sail_fl, sail_bl, sail_top], dye),
        ([sail_br, sail_fr, sail_top], tint(dye, 0.12, CREAM)),
        ([sail_fr, sail_fl, sail_top], shade),
        ([sail_bl, sail_br, sail_top], shade),
    ):
        p.face(tri, tone, "Origami")
    p.ring((0, -0.005, 0), 0.39, 0.024, 0.006, "d7fbf5", "Washi", 18, ratio=0.62)
    p.local()


def _scholar_rock_group(p: Part, x: float, z: float, yaw: float, rng: Random, seed: int) -> None:
    """Fold an asymmetric outcrop of 3 angled grey-limestone shoreline rocks with moss tuft."""
    p.local((x, 0.0, z), (0.0, yaw, 0.0))
    tones = ("b3aa9c", "9b9284", "c8bfb0", "8c8376")
    specs = (
        (0.0, 0.0, rng.uniform(0.44, 0.58), rng.uniform(0.42, 0.62), 7),
        (rng.uniform(0.40, 0.58), rng.uniform(-0.20, 0.18), rng.uniform(0.28, 0.40), rng.uniform(0.26, 0.42), 6),
        (rng.uniform(-0.52, -0.32), rng.uniform(0.08, 0.26), rng.uniform(0.22, 0.34), rng.uniform(0.20, 0.32), 6),
    )
    for idx, (ox, oz, rad, h, sides) in enumerate(specs):
        p.disc((ox, h * 0.52, oz), rad, h, tones[(idx + seed) % 4], "Torn", sides, depth=rad * rng.uniform(0.76, 1.04))
        p.disc((ox + 0.04, h * 0.96, oz - 0.03), rad * 0.56, h * 0.28, tint(tones[(idx + seed) % 4], 0.14), "Torn", sides - 1, depth=rad * 0.48)
    if rng.random() < 0.78:
        tuft(p, (rng.uniform(-0.26, 0.26), 0.06, rng.uniform(0.24, 0.40)), rng.uniform(0.26, 0.38), ("477f54", "639952", "84b158"), seed, 6)
    p.local()


def _shore_landing(p: Part, x: float, z: float, yaw_deg: float) -> None:
    """Fold subtle low stone step-down slabs descending gently along an open dry bank curve."""
    p.local((x, 0.0, z), (0.0, yaw_deg, 0.0))
    for step_z, y_top, h, w, d, tone in (
        (0.80, 0.17, 0.14, 2.25, 0.76, _STONE),
        (0.24, 0.11, 0.14, 2.05, 0.60, _GRANITE),
        (-0.18, 0.05, 0.12, 1.85, 0.44, _GRANITE_DARK),
    ):
        p.slab((0.0, y_top - h * 0.5, step_z), (w, h, d), tone, "Kraft", tint(tone, -0.14))
        p.slab((0.0, y_top + 0.008, step_z), (w - 0.10, 0.016, d - 0.10), tint(tone, 0.10), "Card")
    for sx in (-1, 1):
        p.slab((sx * 1.06, 0.14, 0.50), (0.26, 0.26, 1.20), _GRANITE_DARK, "Kraft", "887f6f")
        p.slab((sx * 1.06, 0.285, 0.50), (0.30, 0.036, 1.26), _STONE, "Card")
    p.local()


def _shore_bollard(p: Part, x: float, z: float) -> None:
    """Fold a warm low granite-and-bronze shoreline bollard garden lantern (height 0.94m)."""
    p.local((x, 0.0, z))
    p.disc((0.0, 0.06, 0.0), 0.19, 0.12, _GRANITE_DARK, "Kraft", 6, edge="847a6b")
    p.rod((0.0, 0.11, 0.0), (0.0, 0.52, 0.0), 0.118, _GRANITE, "Kraft", 6, 0.108)
    p.disc((0.0, 0.54, 0.0), 0.132, 0.036, "3c3a39", "Card", 6)
    p.rod((0.0, 0.56, 0.0), (0.0, 0.78, 0.0), 0.088, "ffdf83", "Lamplight", 6, 0.092)
    for k in range(4):
        a = k * pi * 0.5 + pi * 0.25
        px, pz = 0.108 * cos(a), 0.108 * sin(a)
        p.rod((px, 0.55, pz), (px, 0.80, pz), 0.016, "2e3b46", "Card", 4)
    p.rod((0.0, 0.80, 0.0), (0.0, 0.91, 0.0), 0.165, "314959", "Card", 6, 0.025)
    p.disc((0.0, 0.93, 0.0), 0.034, 0.030, GOLD, "Gold", 6)
    p.local()


def yanta_lake(book: Book, plan: Plan) -> sh.Geometry:
    """Populate YantaLake with two orbiting waterbirds, lotus/cattails, shore willows and bridge lanterns."""
    lake = plan.pools["YantaLake"]
    dock = sh.Point(*plan.sites["YantaDock"].front)
    orbits = _select_orbits(lake, plan.guards, dock)
    placed_envelopes: list[sh.Geometry] = []
    for index, (x, z, r, scale) in enumerate(orbits):
        if r < _MIN_ORBIT_RADIUS:
            raise ValueError(f"Waterbird {index} orbit radius {r:.2f}m is below {_MIN_ORBIT_RADIUS}m")
        envelope = sh.Point(x, z).buffer(r + _ORBIT_CLEARANCE, quad_segs=64)
        orbit_disc = sh.Point(x, z).buffer(r, quad_segs=64)
        if not lake.contains(envelope):
            raise ValueError(f"Waterbird {index} orbit ({x}, {z}, r={r}) crosses YantaLake bank")
        bank_clr = lake.boundary.distance(orbit_disc)
        dock_clr = orbit_disc.distance(dock)
        guard_clr = orbit_disc.distance(plan.guards)
        if bank_clr < 5.0:
            raise ValueError(f"Waterbird {index} bank clearance {bank_clr:.2f}m is below 5.0m")
        if guard_clr < 5.0:
            raise ValueError(f"Waterbird {index} bridge clearance {guard_clr:.2f}m is below 5.0m")
        if dock_clr < 5.0:
            raise ValueError(f"Waterbird {index} dock clearance {dock_clr:.2f}m is below 5.0m")
        if any(envelope.intersects(prev) for prev in placed_envelopes):
            raise ValueError("YantaLake waterbird orbits overlap")
        placed_envelopes.append(envelope)
        white_waterbird(book, index, x, z, r, scale)

    _bridge_lanterns(book, plan)

    rng = Random(195207)
    reeds = book.part("Reeds")
    # Sculpted granite embankment coping, low step-down landings, scholar-rock outcrops and warm bollards.
    landings_placed: list[sh.Point] = []
    bollards_placed: list[sh.Point] = []
    rocks_placed: list[sh.Point] = []

    def outward_normal(ring: sh.LineString, dist: float) -> tuple[sh.Point, float, float, float]:
        pt = ring.interpolate(dist)
        nxt = ring.interpolate((dist + 0.5) % ring.length)
        tx, tz = nxt.x - pt.x, nxt.y - pt.y
        ln = max(1e-6, hypot(tx, tz))
        tx, tz = tx / ln, tz / ln
        nx, nz = -tz, tx
        if lake.contains(sh.Point(pt.x + nx * 0.65, pt.y + nz * 0.65)):
            nx, nz = -nx, -nz
        return pt, tx, nx, nz

    for ring in sh.get_parts(lake.boundary):
        if not isinstance(ring, sh.LineString):
            continue
        step_stone = 1.60
        for k in range(int(ring.length / step_stone)):
            dist = k * step_stone
            pt, tx, nx, nz = outward_normal(ring, dist)
            if pt.distance(dock) < 2.2 or pt.distance(plan.guards) < 1.8:
                continue
            nxt = ring.interpolate(min(ring.length, dist + 0.45))
            ang = degrees(atan2(nxt.y - pt.y, nxt.x - pt.x))
            stone_dye = "a9a18e" if k % 3 else ("cbc2ad" if k % 2 else "bab09a")
            reeds.local((pt.x, 0.0, pt.y), (0, -ang, 0))
            reeds.slab((0, 0.055 + (0.012 if k % 4 == 0 else 0.0), 0), (step_stone * 0.94, 0.16, 0.50), stone_dye, "Kraft", tint(stone_dye, -0.18))
            reeds.slab((0, 0.148, 0), (step_stone * 0.92, 0.048, 0.56), "cfc6b2" if k % 2 else "dcd3bf", "Card", "99907f")
            reeds.local()

            dry_pt = sh.Point(pt.x + nx * 0.95, pt.y + nz * 0.95)
            far_dry = sh.Point(pt.x + nx * 1.45, pt.y + nz * 1.45)
            open_dry = (
                plan.pavement.distance(dry_pt) >= 1.55
                and plan.beds.distance(far_dry) >= 1.45
                and pt.distance(dock) >= 9.0
                and pt.distance(plan.guards) >= 6.0
                and not lake.contains(dry_pt)
            )
            if (
                open_dry
                and len(landings_placed) < 3
                and all(pt.distance(prev) >= 17.0 for prev in landings_placed)
                and (pt.y < -44.0 or (pt.x > 63.0 and pt.y < -33.0))
            ):
                yaw_out = degrees(atan2(nx, nz))
                _shore_landing(reeds, pt.x, pt.y, yaw_out)
                landings_placed.append(pt)
                continue
            if (
                open_dry
                and len(bollards_placed) < 6
                and k % 10 == 4
                and all(dry_pt.distance(prev) >= 13.0 for prev in bollards_placed)
                and all(dry_pt.distance(prev) >= 2.2 for prev in landings_placed)
            ):
                _shore_bollard(reeds, dry_pt.x, dry_pt.y)
                bollards_placed.append(dry_pt)
                continue
            if (
                len(rocks_placed) < 6
                and k % 12 == 3
                and plan.pavement.distance(dry_pt) >= 1.15
                and plan.beds.distance(dry_pt) >= 1.25
                and pt.distance(dock) >= 6.5
                and pt.distance(plan.guards) >= 4.5
                and all(dry_pt.distance(prev) >= 12.0 for prev in rocks_placed)
                and all(dry_pt.distance(prev) >= 2.6 for prev in landings_placed)
                and all(dry_pt.distance(prev) >= 2.0 for prev in bollards_placed)
            ):
                _scholar_rock_group(reeds, pt.x + nx * 0.42, pt.y + nz * 0.42, rng.uniform(0.0, 360.0), rng, k)
                rocks_placed.append(dry_pt)

    # Rich, layered, asymmetric lotus-pad & cattail coves (5 distinct coves with calm open water between).
    excluded = dock.buffer(_DOCK_REED_CLEARANCE + 0.15) | plan.guards.buffer(_GUARD_CLEARANCE + 0.12)
    for env in placed_envelopes:
        excluded = excluded | env.buffer(0.28)
    fringe = lake.buffer(-0.32, quad_segs=8) - lake.buffer(-2.85, quad_segs=8) - excluded
    sh.prepare(fringe)

    cove_angles = (0.36, 1.48, 2.58, 4.10, 5.48)
    cove_spread = 0.40
    cx_lake, cz_lake = 44.0, -34.5

    def cove_weight(wx: float, wz: float) -> float:
        ang = atan2(wz - cz_lake, wx - cx_lake) % tau
        best = 0.0
        for center_a in cove_angles:
            diff = abs((ang - center_a + pi) % tau - pi)
            if diff < cove_spread:
                best = max(best, 1.0 - diff / cove_spread)
        return best

    for inset, step_len in ((0.58, 0.58), (1.32, 0.78), (1.98, 0.96)):
        for ring in sh.get_parts(lake.buffer(-inset, quad_segs=8).boundary):
            if not isinstance(ring, sh.LineString):
                continue
            steps = int(ring.length / step_len)
            for i in range(steps):
                pt = ring.interpolate(step_len * i)
                w_cove = cove_weight(pt.x, pt.y)
                if w_cove <= 0.08:
                    continue
                if rng.random() > (0.28 + 0.62 * w_cove) * (0.86 if inset < 1.5 else 0.58):
                    continue
                if (
                    not sh.contains_xy(fringe, pt.x, pt.y)
                    or pt.distance(dock) < _DOCK_REED_CLEARANCE
                    or pt.distance(plan.guards) < _GUARD_CLEARANCE
                ):
                    continue
                x = pt.x + rng.uniform(-0.22, 0.22)
                z = pt.y + rng.uniform(-0.22, 0.22)
                sample = sh.Point(x, z)
                if (
                    not sh.contains_xy(fringe, x, z)
                    or sample.distance(dock) < _DOCK_REED_CLEARANCE
                    or sample.distance(plan.guards) < _GUARD_CLEARANCE
                ):
                    continue
                if inset < 1.05 and w_cove > 0.42 and rng.random() < 0.36:
                    _cattail(reeds, x, z, rng.uniform(0.60, 0.96), i + int(inset * 100))
                else:
                    pad_count = 2 if rng.random() < 0.62 else 3
                    for pi_idx in range(pad_count):
                        ox = x + rng.uniform(-0.34, 0.34) if pi_idx else x
                        oz = z + rng.uniform(-0.34, 0.34) if pi_idx else z
                        if not sh.contains_xy(fringe, ox, oz):
                            continue
                        pad_r = rng.uniform(0.24, 0.43)
                        reeds.disc(
                            (ox, -0.014 + pi_idx * 0.004, oz),
                            pad_r,
                            0.016,
                            rng.choice(("5ca461", "4a946b", "79b052", "53975d")),
                            "Leaf",
                            10,
                            depth=pad_r * rng.uniform(0.78, 0.92),
                            edge="467c56",
                        )
                    if rng.random() < (0.50 if inset < 1.8 else 0.34):
                        stem_h = rng.uniform(0.18, 0.38)
                        reeds.rod((x, -0.068, z), (x, stem_h, z), 0.017, "458a65", "Leaf", 5)
                        blossom(
                            reeds,
                            (x, stem_h, z),
                            rng.uniform(0.21, 0.295),
                            rng.choice(("ffb9c7", "eb7294", CREAM)),
                            7,
                            2,
                            seed=i * 0.37 + inset,
                            stock="Washi",
                        )
                    elif rng.random() < 0.28:
                        bud_h = rng.uniform(0.20, 0.34)
                        reeds.rod((x, -0.068, z), (x + 0.03, bud_h, z), 0.013, "458a65", "Leaf", 5)
                        reeds.rod((x + 0.03, bud_h - 0.01, z), (x + 0.04, bud_h + 0.13, z), 0.046, "f498ae", "Washi", 6, 0.008)

    # Tuck 4 delicate folded origami paper boats near sheltered YantaLake coves.
    placed_boats: list[tuple[float, float]] = []
    boat_zone = lake.buffer(-1.05, quad_segs=8) - lake.buffer(-2.2, quad_segs=8) - dock.buffer(8.0) - plan.guards.buffer(4.5)
    for env in placed_envelopes:
        boat_zone = boat_zone - env.buffer(1.4)
    sh.prepare(boat_zone)
    for ring in sh.get_parts(lake.buffer(-1.42, quad_segs=8).boundary):
        if not isinstance(ring, sh.LineString):
            continue
        for dist in range(4, int(ring.length), 16):
            if len(placed_boats) >= 4:
                break
            pt = ring.interpolate(dist)
            if not sh.contains_xy(boat_zone, pt.x, pt.y):
                continue
            if any(hypot(pt.x - bx, pt.y - bz) < 9.0 for bx, bz in placed_boats):
                continue
            _paper_boat(reeds, pt.x, pt.y, rng.uniform(0.0, 360.0), rng.uniform(0.95, 1.15), _BOAT_TONES[len(placed_boats) % len(_BOAT_TONES)])
            placed_boats.append((pt.x, pt.y))
    print(plan.name, "landings", len(landings_placed), "bollards", len(bollards_placed), "rock_groups", len(rocks_placed), "boats", len(placed_boats))

    # Weeping willows along the southern bank of YantaLake (strictly clear of roads, dock, bridge & fronts).
    _, minz, _, maxz = lake.bounds
    mid_z = (minz + maxz) * 0.5
    front_clear = merge(sh.Point(*s.front).buffer(5.05) for s in plan.sites.values())
    willow_safe = (
        plan.available
        - merge(
            [
                plan.beds.buffer(2.4),
                plan.pavement.buffer(1.15),
                plan.wet.buffer(1.15),
                plan.sport.buffer(1.8),
                plan.guards.buffer(3.2),
                plan.signs,
                front_clear,
                dock.buffer(7.2),
            ]
        )
    ) & plan.edge.buffer(-2.0)
    sh.prepare(willow_safe)

    placed_willows: list[tuple[float, float]] = []
    willow_die: Part | None = None
    for ring in sh.get_parts(lake.buffer(2.15, quad_segs=10).boundary):
        if not isinstance(ring, sh.LineString):
            continue
        for dist in range(2, int(ring.length), 6):
            if len(placed_willows) >= 6:
                break
            pt = ring.interpolate(dist)
            if pt.y > mid_z - 1.5:
                continue
            if not sh.contains_xy(willow_safe, pt.x, pt.y):
                continue
            if any(hypot(pt.x - wx, pt.y - wz) < 6.5 for wx, wz in placed_willows):
                continue
            idx = len(placed_willows)
            name = f"Crown_Willow{idx:02d}"
            pos = (pt.x, plan.floor(pt.x, pt.y), pt.y)
            rot = (0.0, rng.uniform(0.0, 360.0), 0.0)
            scale = 1.0 if idx == 0 else rng.uniform(0.92, 1.08)
            if willow_die is None:
                tree = book.part(name, pos, rot, scale=(scale,) * 3)
                willow(tree)
                willow_die = tree
            else:
                tree = book.link(willow_die, name, pos, rot, scale=(scale,) * 3)
            book.block((0, 0, 0), 0.50, 0.50, 2.45, role="Trunk", parent=tree)
            placed_willows.append((pt.x, pt.y))
    return merge([sh.Point(wx, wz).buffer(3.2) for wx, wz in placed_willows]) if placed_willows else sh.Polygon()


def silk_pool(book: Book, plan: Plan) -> None:
    """Fold stepped stone fountain basins, spray arcs and turquoise water lilies inside SilkPool."""
    pool = plan.pools["SilkPool"]
    inner = pool.buffer(-1.25, quad_segs=8)
    if inner.is_empty:
        inner = pool.buffer(-0.60, quad_segs=8)
    minx, minz, maxx, maxz = inner.bounds
    cx = (minx + maxx) * 0.5
    cz = (minz + maxz) * 0.5
    horizontal = (maxx - minx) >= (maxz - minz)
    span = (maxx - minx) if horizontal else (maxz - minz)

    p = book.part("Stone_SilkPool", (cx, 0, cz))
    offsets = (-1, 0, 1) if span >= 8.2 else (0,)
    step = min(5.2, span * 0.30) if len(offsets) > 1 else 0.0
    nozzle_centres: list[tuple[float, float]] = []

    for idx in offsets:
        dx = idx * step if horizontal else 0.0
        dz = 0.0 if horizontal else idx * step
        if not pool.buffer(-1.05).contains(sh.Point(cx + dx, cz + dz)):
            continue
        nozzle_centres.append((dx, dz))
        scale = 1.0 if idx == 0 else 0.78
        # Two-tier stepped octagonal stone fountain basin.
        r1 = 0.84 * scale
        y1 = 0.34 * scale
        p.disc((dx, y1 * 0.5, dz), r1, y1 + 0.12, _GRANITE, "Kraft", 8, edge=CORE)
        p.disc((dx, y1 + 0.04, dz), r1 + 0.08, 0.07, _STONE, "Card", 8, edge=CORE)
        p.disc((dx, y1 + 0.05, dz), r1 - 0.06, 0.018, "4ec4cf", "Ripple", 8)

        r2 = 0.52 * scale
        y2 = 0.72 * scale
        p.rod((dx, y1, dz), (dx, y2, dz), r2 * 0.48, _GRANITE, "Kraft", 8, r2 * 0.34)
        p.disc((dx, y2 + 0.04, dz), r2 + 0.06, 0.06, _STONE, "Card", 8, edge=CORE)
        p.disc((dx, y2 + 0.05, dz), r2 - 0.05, 0.016, "66d6df", "Ripple", 8)
        p.disc((dx, y2 + 0.08, dz), 0.14 * scale, 0.05, GOLD, "Gold", 8)
        p.rod((dx, y2 + 0.07, dz), (dx, y2 + 0.48 * scale, dz), 0.082 * scale, "a6ecee", "Frost", 8, 0.020)

        for j in range(8):
            angle = (j + 0.5) * tau / 8
            radial = Vector((cos(angle), 0, sin(angle)))
            origin = Vector((dx, y2 + 0.06, dz))
            arc_pts = [
                origin
                + radial * (scale * (0.20 + 1.06 * k / 11))
                + Y * (scale * 0.42 * sin(pi * k / 11) - (y2 + 0.08) * (k / 11) ** 1.35)
                for k in range(12)
            ]
            p.stroke(arc_pts, 0.030 * scale, "d9fbf8", "Frost")
        p.ring((dx, -0.018, dz), 1.36 * scale, 0.046, 0.011, "c8fcef", "Washi", 24)

    rng = Random(195210)
    lily_zone = pool.buffer(-0.58, quad_segs=8)
    pminx, pminz, pmaxx, pmaxz = lily_zone.bounds
    placed_lilies: list[tuple[float, float]] = []
    for attempt in range(220):
        if len(placed_lilies) >= 24:
            break
        wx = rng.uniform(pminx, pmaxx)
        wz = rng.uniform(pminz, pmaxz)
        if not sh.contains_xy(lily_zone, wx, wz):
            continue
        lx, lz = wx - cx, wz - cz
        if any(hypot(lx - nx, lz - nz) < 1.65 for nx, nz in nozzle_centres):
            continue
        if any(hypot(lx - ox, lz - oz) < 0.68 for ox, oz in placed_lilies):
            continue
        placed_lilies.append((lx, lz))
        pad_r = rng.uniform(0.17, 0.28)
        p.disc(
            (lx, -0.018, lz),
            pad_r,
            0.015,
            rng.choice(("52a37a", "429078", "6bb068")),
            "Leaf",
            9,
            depth=pad_r * 0.8,
            edge="3f7762",
        )
        if len(placed_lilies) % 2 == 0:
            blossom(
                p,
                (lx, 0.056, lz),
                rng.uniform(0.12, 0.165),
                rng.choice((CREAM, "b8f0ea", "ffd3dd")),
                6,
                2,
                seed=attempt * 0.41,
                stock="Washi",
            )
