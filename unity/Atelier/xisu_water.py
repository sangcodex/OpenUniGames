"""White paper swans, weeping willows, bridge lanterns, lotus coves and MirrorPool jets."""
from __future__ import annotations

from math import atan2, cos, degrees, hypot, pi, sin, tau
from random import Random

# Load FOLDBOOK_DIECUT before importing Shapely inside Blender.
from campus_plan import Plan, box_at, merge

import shapely as sh
from campus_river import pleats
from craft import CORE, CREAM, GOLD, INK, KRAFT, NAVY, RED, TEAL, Book, Part, Vector, X, Y, Z, tint
from garden import blossom, bough, cushion, tuft

_SWAN_SHADE = "e9e2d1"
_SWAN_WING = "fffdf6"
_SWAN_FOLD = "d8ccb4"
_BILL_BASE = "de5d24"
_BILL_TIP = "f79535"
_STONE = "dfd4c0"
_GRANITE = "c5b7a1"
_GRANITE_DARK = "a99a84"
_WILLOW_PALETTE = ("437a54", "5c9354", "78ad5b", "9bc264", "b9d466")
_BOAT_TONES = (CREAM, "bfe8ec", "ffd6df", "ffe5a3")
_ORBIT_CLEARANCE = 1.85
_PREFERRED_CLEARANCE = 5.0
_GUARD_CLEARANCE = 3.5
_DOCK_SWAN_CLEARANCE = 3.5
_DOCK_REED_CLEARANCE = 7.0
_MIN_ORBIT_RADIUS = 3.2


def white_swan(
    book: Book,
    index: int,
    x: float,
    z: float,
    radius: float,
    scale: float,
) -> None:
    """Build an articulated white paper swan matching the KemingFlock pivot rig."""
    pivot = book.part(f"PoolOrbit{index}", (x, -.043, z))
    body = book.part(f"Goose{index}", (0, 0, radius), parent=pivot, scale=(scale,) * 3)
    pleats(
        body,
        [
            (-.688, .272, .017, .058),
            (-.458, .151, .119, .196),
            (-.196, .126, .212, .289),
            (.126, .124, .197, .266),
            (.338, .172, .128, .167),
            (.414, .174, .026, .062),
        ],
        _SWAN_SHADE,
        CREAM,
        12,
    )
    for sign in (-1, 1):
        root = Vector((.154, .184, .214 * sign))
        crest = Vector((-.132, .354, .184 * sign))
        tail = Vector((-.574, .326, .144 * sign))
        belly = Vector((-.224, .106, .294 * sign))
        crease = Vector((-.198, .248, .334 * sign))
        for a, b, tone in (
            (root, crest, _SWAN_WING),
            (crest, tail, CREAM),
            (tail, belly, _SWAN_SHADE),
            (belly, root, "f5efe1"),
        ):
            body.panel([a, b, crease], (0, -.014, -.018 * sign), tone, "Origami", _SWAN_FOLD)
        for i in range(5):
            start = (.168 - .032 * i, .134 + .041 * i, (.216 - .011 * i) * sign)
            end = (-.562 + .062 * i, .312 + .043 * i, (.188 - .022 * i) * sign)
            body.blade(
                start,
                end,
                Y * .108,
                Z * (.172 * sign),
                tint(_SWAN_WING, .028 * i, _SWAN_SHADE),
                "Origami",
                fold=_SWAN_FOLD,
            )
        body.flat(
            [(-.046, .122 * sign), (-.254, .058 * sign), (-.296, .208 * sign)],
            -.069,
            .029,
            "ea8534",
        )

    neck = book.part(f"GooseNeck{index}", (.272, .212, 0), parent=body)
    sleeve = [
        (0, -.046, .118),
        (.092, .081, .112),
        (.141, .206, .082),
        (.116, .326, .073),
        (.044, .432, .064),
        (-.014, .552, .058),
        (-.004, .654, .067),
        (.056, .708, .083),
    ]
    previous: list[tuple[float, float, float]] | None = None
    for x0, y0, r in sleeve:
        ring = [(x0 + r * cos(i * tau / 10), y0, r * sin(i * tau / 10)) for i in range(10)]
        if previous is None:
            neck.face(ring, _SWAN_SHADE, "Origami")
        else:
            for i in range(10):
                shade = tint(_SWAN_WING, .035 * (i % 3), _SWAN_SHADE)
                neck.face([previous[i - 1], ring[i - 1], ring[i], previous[i]], shade, "Origami")
        previous = ring
    if previous is not None:
        neck.face(reversed(previous), CREAM, "Origami")

    head = book.part(f"GooseHead{index}", (.056, .69, 0), parent=neck)
    pleats(
        head,
        [
            (-.084, .003, .036, .052),
            (-.043, .028, .091, .073),
            (.049, .026, .115, .105),
            (.136, .012, .085, .081),
            (.162, -.008, .046, .061),
        ],
        _SWAN_SHADE,
        CREAM,
    )
    head.rod((.126, .024, 0), (.154, .062, 0), .036, INK, n=8, top=.024)
    pleats(
        head,
        [(.121, .009, .055, .078), (.192, -.013, .043, .066), (.284, -.052, .025, .052)],
        _BILL_BASE,
        _BILL_TIP,
        8,
    )
    pleats(
        head,
        [(.281, -.051, .025, .051), (.334, -.072, .013, .033)],
        INK,
        "463c4b",
        8,
    )
    for sign in (-1, 1):
        head.oval((.086, .058, .092 * sign), .023, .025, .015 * sign, INK, n=10)
        head.oval((.094, .066, .108 * sign), .007, .008, .003 * sign, CREAM, n=6)

    wake = book.part(f"GooseWake{index}", (0, .02, 0), parent=body)
    for j in range(2):
        for start_angle in (34, 206):
            wake.ring(
                (-.158 - j * .342, .007 * j, 0),
                .63 + .324 * j,
                .026,
                .008,
                "dcfff6" if j == 0 else "9eece4",
                "Washi",
                20,
                start_angle,
                start_angle + 118,
                .688,
            )


def _orbit_valid(
    lake: sh.Geometry,
    guards: sh.Geometry,
    dock: sh.Point,
    x: float,
    z: float,
    r: float,
    bank_gap: float = _ORBIT_CLEARANCE,
    dock_gap: float = _DOCK_SWAN_CLEARANCE,
    guard_gap: float = _GUARD_CLEARANCE,
) -> bool:
    if r < _MIN_ORBIT_RADIUS:
        return False
    center = sh.Point(x, z)
    if not lake.contains(center.buffer(r + bank_gap, quad_segs=64)):
        return False
    orbit_disc = center.buffer(r, quad_segs=64)
    return orbit_disc.distance(guards) >= guard_gap and orbit_disc.distance(dock) >= dock_gap


def _select_orbits(
    lake: sh.Geometry,
    guards: sh.Geometry,
    dock: sh.Point,
) -> tuple[tuple[float, float, float, float], tuple[float, float, float, float]]:
    preferred = ((26.0, -37.0, 4.8, 1.02), (45.0, -39.0, 3.5, .94))
    a, b = preferred
    if (
        _orbit_valid(lake, guards, dock, a[0], a[1], a[2], _PREFERRED_CLEARANCE, 5.2, 5.2)
        and _orbit_valid(lake, guards, dock, b[0], b[1], b[2], _PREFERRED_CLEARANCE, 5.2, 5.2)
        and hypot(a[0] - b[0], a[1] - b[1]) >= a[2] + b[2] + 1.8
    ):
        return preferred

    core = lake.buffer(-(_MIN_ORBIT_RADIUS + _ORBIT_CLEARANCE), quad_segs=32)
    if core.is_empty:
        raise ValueError("MingdeLake is too narrow for a 3.2m waterbird orbit")
    minx, minz, maxx, maxz = core.bounds
    for dock_gap in (5.4, _DOCK_SWAN_CLEARANCE):
        candidates: list[tuple[float, float, float]] = []
        x = round(minx)
        while x <= maxx:
            z = round(minz)
            while z <= maxz:
                if sh.contains_xy(core, x, z):
                    for r in (4.8, 4.4, 4.0, 3.6, 3.35, 3.2):
                        if _orbit_valid(lake, guards, dock, x, z, r, _ORBIT_CLEARANCE, dock_gap):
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
                    first, second = sorted(
                        ((x0, z0, r0), (x1, z1, r1)),
                        key=lambda item: item[0],
                    )
                    best_pair = (
                        (first[0], first[1], first[2], 1.02),
                        (second[0], second[1], second[2], .94),
                    )
        if best_pair is not None:
            return best_pair
    raise ValueError("Unable to place two valid waterbird orbits inside MingdeLake")


def weeping_willow(p: Part) -> None:
    """Fold a weeping paper willow with trailing frond curtains kept above 2.98m."""
    rng = Random(710430)
    stem = [
        Vector((0, -.1, 0)),
        Vector((-.02, .56, .01)),
        Vector((.085, 1.76, -.01)),
        Vector((-.075, 2.58, -.06)),
        Vector((.22, 3.42, .03)),
        Vector((.31, 4.78, .18)),
    ]
    bough(p, stem, .248, .062)
    for k in range(6):
        angle = k * tau / 6 + .15
        p.rod(
            (.30 * cos(angle), .01, .30 * sin(angle)),
            (-.01, .28, .01),
            .065,
            "7c442e",
            "Kraft",
            5,
            .042,
        )
    for j in range(10):
        angle = j * 2.39996 + .12
        radial = X * cos(angle) + Z * sin(angle)
        right = radial.cross(Y)
        start = stem[3 if j < 5 else 4]
        crown = radial * (2.15 - .115 * j) + Y * (4.08 + j * .17)
        arm = start.lerp(crown, .54) + Y * .44
        bough(p, [start, arm, crown], .108, .022, 6)
        cushion(p, crown - Y * .08, .86, .72, _WILLOW_PALETTE[1 + j % 3], Y, j + 52)
        for k in range(5):
            u = (k - 2) * .36
            mid = crown + right * u + radial * (.28 + rng.random() * .34) + Y * (rng.random() * .36 - .08)
            p.rod(crown, mid, .022, _WILLOW_PALETTE[0], "Kraft", 4, .012)
            # Keep every frond curtain well above 2.98m for boat and lantern clearance.
            low = rng.uniform(3.04, 3.74)
            prev = mid
            for i in range(7):
                t = (i + 1) / 7
                nxt = (
                    mid
                    + radial * (.24 * sin(t * 2.65))
                    + Y * ((low - mid.y) * t)
                    + right * (.09 * t * t)
                )
                p.rod(prev, nxt, .016 - .006 * t, _WILLOW_PALETTE[0], "Leaf", 4, .015 - .007 * t)
                for sign in (-1, 1):
                    reach = rng.uniform(.17, .28)
                    delta = radial * (.14 + .06 * t) + right * (sign * reach) - Y * min(reach, max(.05, prev.y - 2.98))
                    p.blade(
                        prev,
                        prev + delta,
                        (right + Y * sign) * .062,
                        radial * .055,
                        _WILLOW_PALETTE[(i + k) % 4 + 1],
                        "Leaf",
                    )
                prev = nxt
    top_crown = stem[-1] + Y * .22
    cushion(p, top_crown, .92, .82, _WILLOW_PALETTE[2], Y, 109)


def _bridge_lanterns(book: Book, plan: Plan) -> None:
    """Flank all four railing corners of LakeBridge with red-and-timber lantern posts."""
    if not plan.bridges:
        return
    mark = plan.bridges[0]
    w, d = mark["width"], mark["depth"]
    part = book.part("Post_BridgeLanterns", (mark["x"], 0, mark["z"]), (0, mark["angle"], 0))
    half_x = w * .5 - .09
    rail_z = d * .5 - .085
    for sx in (-1, 1):
        for sz in (-1, 1):
            px = sx * half_x
            pz = sz * rail_z
            # Stay flush on the existing rail corner line without narrowing the deck.
            part.slab((px, .63, pz), (.138, .96, .138), "7c3f2e", "Kraft", tint("7c3f2e", -.16))
            part.slab((px, .22, pz), (.154, .12, .154), NAVY, "Card")
            part.slab((px, .285, pz), (.166, .026, .166), GOLD, "Gold")
            part.slab((px, 1.09, pz), (.166, .085, .166), GOLD, "Gold")
            part.rod((px, 1.13, pz), (px, 2.58, pz), .062, "a3352b", "Kraft", 8, .052)
            for collar_y in (1.55, 2.18, 2.52):
                part.disc((px, collar_y, pz), .078, .036, GOLD, "Gold", 8)
            # Extend the lantern arm slightly outward over the water so deck clearance stays full.
            hang_z = pz + sz * .26
            part.beam((px, 2.48, pz), (px, 2.48, hang_z + sz * .05), .058, "7c3f2e", "Kraft")
            part.beam((px, 2.24, pz), (px, 2.46, pz + sz * .18), .036, GOLD, "Gold")
            part.rod((px, 2.58, pz), (px, 2.74, pz), .092, "345a70", "Card", 6, .016)
            part.disc((px, 2.76, pz), .034, .034, GOLD, "Gold", 6)

            # Suspended hexagonal red-and-gold glowing lantern.
            part.rod((px, 2.46, hang_z), (px, 2.38, hang_z), .016, GOLD, "Gold", 6)
            part.rod((px, 2.38, hang_z), (px, 2.29, hang_z), .055, "b5332a", "Card", 6, .175)
            part.disc((px, 2.285, hang_z), .185, .028, GOLD, "Gold", 6)
            part.rod((px, 1.94, hang_z), (px, 2.27, hang_z), .128, "ffdf83", "Lamplight", 6, .138)
            for k in range(6):
                a = k * tau / 6
                rx, rz = cos(a) * .145, sin(a) * .145
                part.beam((px + rx, 1.94, hang_z + rz), (px + rx, 2.27, hang_z + rz), .022, "b5332a", "Card")
            part.disc((px, 1.925, hang_z), .158, .032, "b5332a", "Card", 6, edge=GOLD)
            part.rod((px, 1.76, hang_z), (px, 1.91, hang_z), .028, RED, "Washi", 6, .012)


def _paper_boat(p: Part, x: float, z: float, yaw: float, scale: float, dye: str) -> None:
    """Fold a miniature floating origami paper boat with ripple ring."""
    p.local((x, -.026, z), (0, yaw, 0), (scale, scale, scale))
    shade = tint(dye, .14, "94a8b0")
    keel_front = Vector((.29, .055, 0))
    keel_back = Vector((-.29, .055, 0))
    hull_fl = Vector((.15, .005, .105))
    hull_fr = Vector((.15, .005, -.105))
    hull_bl = Vector((-.15, .005, .105))
    hull_br = Vector((-.15, .005, -.105))
    gun_l = Vector((0, .092, .128))
    gun_r = Vector((0, .092, -.128))
    sail_top = Vector((0, .235, 0))
    sail_fl = Vector((.11, .048, .055))
    sail_fr = Vector((.11, .048, -.055))
    sail_bl = Vector((-.11, .048, .055))
    sail_br = Vector((-.11, .048, -.055))
    for tri, tone in (
        ([keel_front, hull_fl, gun_l], dye),
        ([keel_back, gun_l, hull_bl], shade),
        ([hull_fl, hull_bl, gun_l], tint(dye, .06, CREAM)),
        ([keel_front, gun_r, hull_fr], shade),
        ([keel_back, hull_br, gun_r], dye),
        ([hull_br, hull_fr, gun_r], tint(dye, .06, CREAM)),
        ([hull_fl, hull_fr, hull_br, hull_bl], shade),
        ([sail_fl, sail_bl, sail_top], dye),
        ([sail_br, sail_fr, sail_top], tint(dye, .12, CREAM)),
        ([sail_fr, sail_fl, sail_top], shade),
        ([sail_bl, sail_br, sail_top], shade),
    ):
        p.face(tri, tone, "Origami")
    p.ring((0, -.005, 0), .39, .024, .006, "d7fbf5", "Washi", 18, ratio=.62)
    p.local()


def _cattail_cluster(p: Part, x: float, z: float, rng: Random, seed: int) -> None:
    """Fold reed blades and brown cattail seed spikes on slender stalks."""
    tuft(
        p,
        (x, -.062, z),
        rng.uniform(.46, .82),
        ("48805a", "6fa14f", "a9bc52"),
        seed,
        10,
    )
    for k in range(3):
        a = tau * k / 3 + seed * .41
        ox = x + cos(a) * rng.uniform(.06, .18)
        oz = z + sin(a) * rng.uniform(.06, .18)
        stalk_h = rng.uniform(.66, 1.06)
        head_base = stalk_h - rng.uniform(.22, .29)
        lean_x = ox + cos(a) * .07
        lean_z = oz + sin(a) * .07
        p.rod((ox, -.07, oz), (lean_x, stalk_h, lean_z), .013, "457d50", "Leaf", 5, .009)
        p.rod(
            (ox + cos(a) * .045, head_base, oz + sin(a) * .045),
            (lean_x, stalk_h - .05, lean_z),
            .028,
            "623d29" if k % 2 == 0 else "754b32",
            "Kraft",
            6,
            .025,
        )


def _scholar_rock_group(p: Part, x: float, z: float, yaw: float, rng: Random, seed: int) -> None:
    """Fold an asymmetric outcrop of 3-4 angled Guanzhong shoreline boulders with moss tufts."""
    p.local((x, 0.0, z), (0.0, yaw, 0.0))
    tones = ("b5aca0", "9e9588", "cbc2b2", "8e8577")
    specs = (
        (0.0, 0.0, rng.uniform(0.46, 0.62), rng.uniform(0.44, 0.66), 7),
        (rng.uniform(0.42, 0.62), rng.uniform(-0.22, 0.20), rng.uniform(0.30, 0.42), rng.uniform(0.28, 0.44), 6),
        (rng.uniform(-0.56, -0.34), rng.uniform(0.10, 0.28), rng.uniform(0.24, 0.36), rng.uniform(0.20, 0.34), 6),
    )
    for idx, (ox, oz, rad, h, sides) in enumerate(specs):
        p.disc((ox, h * 0.52, oz), rad, h, tones[(idx + seed) % 4], "Torn", sides, depth=rad * rng.uniform(0.76, 1.05))
        p.disc((ox + 0.04, h * 0.96, oz - 0.03), rad * 0.58, h * 0.30, tint(tones[(idx + seed) % 4], 0.14), "Torn", sides - 1, depth=rad * 0.50)
    if rng.random() < 0.78:
        tuft(p, (rng.uniform(-0.28, 0.28), 0.06, rng.uniform(0.26, 0.42)), rng.uniform(0.26, 0.38), ("477f54", "639952", "84b158"), seed, 6)
    p.local()


def _shore_landing(p: Part, x: float, z: float, yaw_deg: float) -> None:
    """Fold subtle low stone step-down slabs descending gently along an open dry bank curve."""
    p.local((x, 0.0, z), (0.0, yaw_deg, 0.0))
    # Steps sit mostly back on the dry embankment, staying clear of waterbird orbits.
    for idx, (step_z, y_top, h, w, d, tone) in enumerate((
        (0.82, 0.17, 0.14, 2.35, 0.78, _STONE),
        (0.26, 0.11, 0.14, 2.15, 0.62, _GRANITE),
        (-0.18, 0.05, 0.12, 1.95, 0.46, _GRANITE_DARK),
    )):
        p.slab((0.0, y_top - h * 0.5, step_z), (w, h, d), tone, "Kraft", tint(tone, -0.14))
        p.slab((0.0, y_top + 0.008, step_z), (w - 0.10, 0.016, d - 0.10), tint(tone, 0.10), "Card")
    for sx in (-1, 1):
        p.slab((sx * 1.12, 0.14, 0.52), (0.28, 0.26, 1.24), _GRANITE_DARK, "Kraft", "8d8373")
        p.slab((sx * 1.12, 0.285, 0.52), (0.32, 0.036, 1.30), _STONE, "Card")
    p.local()


def _shore_bollard(p: Part, x: float, z: float) -> None:
    """Fold a warm low granite-and-bronze shoreline bollard garden lantern (height 0.94m)."""
    p.local((x, 0.0, z))
    p.disc((0.0, 0.06, 0.0), 0.19, 0.12, _GRANITE_DARK, "Kraft", 6, edge="857b6c")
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


def _shoreline_willows(book: Book, plan: Plan, lake: sh.Geometry) -> sh.Geometry:
    """Plant graceful weeping paper willows along open dry south and east lake banks."""
    rng = Random(202604)
    front_clear = merge(sh.Point(*s.front).buffer(4.8) for s in plan.sites.values())
    approaches = sh.MultiLineString(
        [[s.front, s.world(0, -s.d * .5 - 8.5)] for s in plan.sites.values() if s.room]
    ).buffer(1.7, quad_segs=3)
    willow_safe = (
        plan.land
        - merge(
            [
                plan.beds.buffer(2.25),
                plan.pavement.buffer(1.2),
                plan.wet.buffer(1.05),
                plan.sport.buffer(1.8),
                plan.guards.buffer(3.4),
                plan.signs,
                approaches,
                front_clear,
                plan.entry.buffer(5.5),
            ]
        )
    ) & plan.edge.buffer(-1.85)
    sh.prepare(willow_safe)

    preferred_spots = [
        (55.4, -21.6),
        (56.8, -49.5),
        (53.4, -55.0),
        (46.2, -57.3),
        (38.2, -58.4),
        (29.8, -58.3),
        (21.4, -56.0),
        (15.4, -49.2),
    ]
    ring = lake.buffer(1.85, quad_segs=16).boundary
    fallback_spots = []
    for dist in range(0, int(ring.length), 3):
        pt = ring.interpolate(dist)
        if pt.y < -20.0 and pt.x > 13.0 and not (22.0 <= pt.x <= 48.0 and pt.y > -26.0):
            fallback_spots.append((pt.x, pt.y))

    placed: list[tuple[float, float]] = []
    reserved: list[sh.Geometry] = []
    master: Part | None = None
    for wx, wz in [*preferred_spots, *fallback_spots]:
        if len(placed) >= 8:
            break
        if not sh.contains_xy(willow_safe, wx, wz):
            continue
        if any(hypot(wx - px, wz - pz) < 6.4 for px, pz in placed):
            continue
        idx = len(placed)
        name = f"Crown_Willow{idx:02d}"
        pos = (wx, plan.floor(wx, wz), wz)
        # Turn the gentle trunk lean loosely toward the water center.
        to_lake = degrees(atan2(-38.0 - wz, 34.0 - wx))
        rot = (0.0, to_lake + rng.uniform(-35.0, 35.0), 0.0)
        scale = 1.0 if idx == 0 else rng.uniform(.93, 1.08)
        if master is None:
            tree = book.part(name, pos, rot, scale=(scale,) * 3)
            weeping_willow(tree)
            master = tree
        else:
            tree = book.link(master, name, pos, rot, scale=(scale,) * 3)
        book.block((0, 0, 0), .50, .50, 2.5, role="Trunk", parent=tree)
        placed.append((wx, wz))
        reserved.append(box_at(wx, wz, 4.2 * scale, 4.2 * scale, 0.0))
    print(plan.name, "willows", len(placed))
    return merge(reserved) if reserved else sh.Polygon()


def mingde_lake(book: Book, plan: Plan) -> sh.Geometry:
    """Populate Mingde Lake with orbiting swans, lotus coves, boats, bridge lamps and willows."""
    lake = plan.pools["MingdeLake"]
    dock = sh.Point(*plan.sites["Mingde"].front)
    orbits = _select_orbits(lake, plan.guards, dock)
    placed_envelopes: list[sh.Geometry] = []
    for index, (x, z, r, scale) in enumerate(orbits):
        if r < _MIN_ORBIT_RADIUS:
            raise ValueError(f"Waterbird {index} orbit radius {r:.2f}m is below 3.2m")
        envelope = sh.Point(x, z).buffer(r + _ORBIT_CLEARANCE, quad_segs=64)
        orbit_disc = sh.Point(x, z).buffer(r, quad_segs=64)
        if not lake.contains(envelope):
            raise ValueError(f"Waterbird {index} orbit ({x}, {z}, r={r}) crosses MingdeLake bank")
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
            raise ValueError("MingdeLake waterbird orbits overlap")
        placed_envelopes.append(envelope)
        white_swan(book, index, x, z, r, scale)

    _bridge_lanterns(book, plan)

    rng = Random(1952)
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
        step_stone = 1.65
        for k in range(int(ring.length / step_stone)):
            dist = k * step_stone
            pt, tx, nx, nz = outward_normal(ring, dist)
            if pt.distance(dock) < 2.2 or pt.distance(plan.guards) < 1.8:
                continue
            nxt = ring.interpolate(min(ring.length, dist + 0.45))
            ang = degrees(atan2(nxt.y - pt.y, nxt.x - pt.x))
            stone_dye = _GRANITE if k % 3 else (_STONE if k % 2 else "bab09a")
            reeds.local((pt.x, 0.0, pt.y), (0, -ang, 0))
            reeds.slab((0, 0.055 + (0.012 if k % 4 == 0 else 0.0), 0), (step_stone * 0.94, 0.16, 0.52), stone_dye, "Kraft", tint(stone_dye, -0.18))
            reeds.slab((0, 0.148, 0), (step_stone * 0.92, 0.048, 0.58), _STONE if k % 2 else "d7ccb6", "Card", "9c9282")
            reeds.local()

            # Check dry outward space for landings, grouped scholar rocks and shoreline bollards.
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
                and all(pt.distance(prev) >= 18.0 for prev in landings_placed)
                and (pt.y < -47.0 or (pt.x > 54.0 and pt.y < -30.0))
            ):
                # Local +Z points outward onto the dry shore.
                yaw_out = degrees(atan2(nx, nz))
                _shore_landing(reeds, pt.x, pt.y, yaw_out)
                landings_placed.append(pt)
                continue
            if (
                open_dry
                and len(bollards_placed) < 6
                and k % 11 == 5
                and all(dry_pt.distance(prev) >= 14.0 for prev in bollards_placed)
                and all(dry_pt.distance(prev) >= 2.2 for prev in landings_placed)
            ):
                _shore_bollard(reeds, dry_pt.x, dry_pt.y)
                bollards_placed.append(dry_pt)
                continue
            if (
                len(rocks_placed) < 6
                and k % 13 == 2
                and plan.pavement.distance(dry_pt) >= 1.15
                and plan.beds.distance(dry_pt) >= 1.25
                and pt.distance(dock) >= 6.5
                and pt.distance(plan.guards) >= 4.5
                and all(dry_pt.distance(prev) >= 13.0 for prev in rocks_placed)
                and all(dry_pt.distance(prev) >= 2.6 for prev in landings_placed)
                and all(dry_pt.distance(prev) >= 2.0 for prev in bollards_placed)
            ):
                _scholar_rock_group(reeds, pt.x + nx * 0.42, pt.y + nz * 0.42, rng.uniform(0.0, 360.0), rng, k)
                rocks_placed.append(dry_pt)

    # Rich, layered, asymmetric lotus-pad & cattail coves (5 organic coves, broad calm stretches between).
    excluded = dock.buffer(_DOCK_REED_CLEARANCE + .15) | plan.guards.buffer(_GUARD_CLEARANCE + .12)
    for env in placed_envelopes:
        excluded = excluded | env.buffer(.35)
    fringe = lake.buffer(-.35, quad_segs=8) - lake.buffer(-2.85, quad_segs=8) - excluded
    sh.prepare(fringe)

    cove_angles = (0.42, 1.58, 2.52, 4.18, 5.42)
    cove_spread = 0.38
    cx_lake, cz_lake = 34.0, -37.5

    def cove_weight(wx: float, wz: float) -> float:
        ang = atan2(wz - cz_lake, wx - cx_lake) % tau
        best = 0.0
        for center_a in cove_angles:
            diff = abs((ang - center_a + pi) % tau - pi)
            if diff < cove_spread:
                best = max(best, 1.0 - diff / cove_spread)
        return best

    for inset, step_len in ((0.62, 0.58), (1.38, 0.78), (2.05, 0.96)):
        for ring in sh.get_parts(lake.buffer(-inset, quad_segs=8).boundary):
            if not isinstance(ring, sh.LineString):
                continue
            steps = int(ring.length / step_len)
            for i in range(steps):
                pt = ring.interpolate(step_len * i)
                w_cove = cove_weight(pt.x, pt.y)
                if w_cove <= 0.08:
                    continue
                if rng.random() > (0.28 + 0.62 * w_cove) * (0.85 if inset < 1.5 else 0.58):
                    continue
                if (
                    not sh.contains_xy(fringe, pt.x, pt.y)
                    or pt.distance(dock) < _DOCK_REED_CLEARANCE
                    or pt.distance(plan.guards) < _GUARD_CLEARANCE
                ):
                    continue
                x = pt.x + rng.uniform(-.22, .22)
                z = pt.y + rng.uniform(-.22, .22)
                sample = sh.Point(x, z)
                if (
                    not sh.contains_xy(fringe, x, z)
                    or sample.distance(dock) < _DOCK_REED_CLEARANCE
                    or sample.distance(plan.guards) < _GUARD_CLEARANCE
                ):
                    continue
                if inset < 1.05 and w_cove > 0.42 and rng.random() < 0.36:
                    _cattail_cluster(reeds, x, z, rng, i + int(inset * 100))
                else:
                    # Clustered pair/trio of varied-green overlapping lotus pads.
                    pad_count = 2 if rng.random() < 0.62 else 3
                    for pi_idx in range(pad_count):
                        ox = x + rng.uniform(-.34, .34) if pi_idx else x
                        oz = z + rng.uniform(-.34, .34) if pi_idx else z
                        if not sh.contains_xy(fringe, ox, oz):
                            continue
                        pad_r = rng.uniform(.21, .40)
                        reeds.disc(
                            (ox, -.014 + pi_idx * .004, oz),
                            pad_r,
                            .016,
                            rng.choice(("5fa663", "4c966d", "7cb353", "4f8c5b", "68ab5a")),
                            "Leaf",
                            10,
                            depth=pad_r * rng.uniform(.78, .94),
                            edge="437552",
                        )
                    if rng.random() < (0.48 if inset < 1.8 else 0.34):
                        stem_h = rng.uniform(.16, .38)
                        reeds.rod((x, -.068, z), (x, stem_h, z), .016, "458a65", "Leaf", 5)
                        blossom(
                            reeds,
                            (x, stem_h, z),
                            rng.uniform(.19, .275),
                            rng.choice(("ffc6cf", "ed7c9c", "ff9eb4", CREAM)),
                            8,
                            2,
                            seed=i * .37 + inset,
                            stock="Washi",
                        )
                    elif rng.random() < 0.30:
                        bud_h = rng.uniform(.20, .35)
                        reeds.rod((x, -.068, z), (x + .03, bud_h, z), .013, "458a65", "Leaf", 5)
                        reeds.rod((x + .03, bud_h - .01, z), (x + .04, bud_h + .13, z), .046, "f498ae", "Washi", 6, .008)
    print(plan.name, "landings", len(landings_placed), "bollards", len(bollards_placed), "rock_groups", len(rocks_placed))

    # Tuck miniature floating origami paper boats cleanly near sheltered reed coves.
    placed_boats: list[tuple[float, float]] = []
    boat_zone = lake.buffer(-1.05, quad_segs=8) - lake.buffer(-2.2, quad_segs=8) - dock.buffer(8.2) - plan.guards.buffer(4.5)
    for env in placed_envelopes:
        boat_zone = boat_zone - env.buffer(1.4)
    sh.prepare(boat_zone)
    for ring in sh.get_parts(lake.buffer(-1.38, quad_segs=8).boundary):
        if not isinstance(ring, sh.LineString):
            continue
        for dist in range(3, int(ring.length), 14):
            if len(placed_boats) >= 7:
                break
            pt = ring.interpolate(dist)
            if not sh.contains_xy(boat_zone, pt.x, pt.y):
                continue
            if any(hypot(pt.x - bx, pt.y - bz) < 8.5 for bx, bz in placed_boats):
                continue
            yaw = rng.uniform(0.0, 360.0)
            _paper_boat(
                reeds,
                pt.x,
                pt.y,
                yaw,
                rng.uniform(.95, 1.18),
                _BOAT_TONES[len(placed_boats) % len(_BOAT_TONES)],
            )
            placed_boats.append((pt.x, pt.y))

    return _shoreline_willows(book, plan, lake)


def mirror_pool(book: Book, plan: Plan) -> None:
    """Fold concentric stone stepping curbs, luminous turquoise jets and lilies in MirrorPool."""
    pool = plan.pools["MirrorPool"]
    inner = pool.buffer(-1.35, quad_segs=8)
    if inner.is_empty:
        inner = pool.buffer(-.65, quad_segs=8)
    minx, minz, maxx, maxz = inner.bounds
    cx = (minx + maxx) * .5
    cz = (minz + maxz) * .5
    horizontal = (maxx - minx) >= (maxz - minz)
    span = (maxx - minx) if horizontal else (maxz - minz)
    pminx, pminz, pmaxx, pmaxz = pool.bounds

    p = book.part("Stone_MirrorPool", (cx, 0, cz))

    # Inner submerged stone step-curb perimeter strictly inside MirrorPool bounds.
    pw = (pmaxx - pminx) - .36
    pd = (pmaxz - pminz) - .36
    curb_w = .34
    for sz in (-1, 1):
        p.slab((0, -.018, sz * (pd * .5 - curb_w * .5)), (pw, .072, curb_w), _GRANITE, "Kraft", _GRANITE_DARK)
        p.slab((0, .024, sz * (pd * .5 - curb_w * .5)), (pw - .06, .016, curb_w - .08), _STONE, "Card")
    for sx in (-1, 1):
        p.slab((sx * (pw * .5 - curb_w * .5), -.018, 0), (curb_w, .072, pd - 2 * curb_w - .02), _GRANITE, "Kraft", _GRANITE_DARK)
        p.slab((sx * (pw * .5 - curb_w * .5), .024, 0), (curb_w - .08, .016, pd - 2 * curb_w - .08), _STONE, "Card")

    offsets = (-1, 0, 1) if span >= 8.4 else (0,)
    step = min(5.8, span * .32) if len(offsets) > 1 else 0.0
    nozzle_centres: list[tuple[float, float]] = []

    for idx in offsets:
        dx = idx * step if horizontal else 0.0
        dz = 0.0 if horizontal else idx * step
        if not pool.buffer(-1.15).contains(sh.Point(cx + dx, cz + dz)):
            continue
        nozzle_centres.append((dx, dz))
        is_center = idx == 0
        scale = 1.08 if is_center else .78
        top_y = .50 * scale
        basin_r = .80 * scale

        # Delicate concentric octagonal stone stepping curbs around each fountain.
        p.disc((dx, .015, dz), basin_r * 1.92, .11, _GRANITE_DARK, "Kraft", 8, edge=CORE)
        p.disc((dx, .095, dz), basin_r * 1.48, .09, _GRANITE, "Kraft", 8, edge=CREAM)
        p.ring((dx, .148, dz), basin_r * 1.44, .09, .024, _STONE, "Card", 8)
        for k in range(4):
            a = k * pi * .5 + pi * .25
            r0 = basin_r * 1.05
            r1 = basin_r * 1.88
            p.beam(
                (dx + r0 * cos(a), .095, dz + r0 * sin(a)),
                (dx + r1 * cos(a), .055, dz + r1 * sin(a)),
                .085,
                GOLD,
                "Gold",
            )

        p.rod((dx, .08, dz), (dx, top_y, dz), basin_r * .56, _GRANITE, "Kraft", 12, basin_r * .34)
        p.disc((dx, top_y + .052, dz), basin_r + .08, .078, _STONE, "Kraft", 16, edge=CORE)
        p.disc((dx, top_y + .064, dz), basin_r - .05, .022, "44cbd6", "Ripple", 16)
        # Illuminated turquoise basin uplight ring and luminous crystal plume.
        p.ring((dx, top_y + .082, dz), basin_r * .64, .11, .024, "68f4ef", "Lamplight", 16)
        p.disc((dx, top_y + .108, dz), .20 * scale, .054, GOLD, "Gold", 12)

        if is_center:
            upper_y = top_y + .42
            p.rod((dx, top_y + .10, dz), (dx, upper_y, dz), .20, _STONE, "Kraft", 10, .14)
            p.disc((dx, upper_y + .032, dz), .44, .056, _STONE, "Card", 12, edge=GOLD)
            p.ring((dx, upper_y + .065, dz), .28, .068, .02, "7ef8f4", "Lamplight", 12)
            plume_base = upper_y + .06
            plume_h = .88
        else:
            plume_base = top_y + .09
            plume_h = .62 * scale

        p.rod(
            (dx, plume_base, dz),
            (dx, plume_base + plume_h, dz),
            .105 * scale,
            "86f2f4",
            "Lamplight",
            8,
            .028,
        )
        p.rod(
            (dx, plume_base + .04, dz),
            (dx, plume_base + plume_h + .14, dz),
            .135 * scale,
            "c8fbfb",
            "Frost",
            8,
            .02,
        )
        jet_count = 12 if is_center else 8
        for j in range(jet_count):
            angle = (j + .5) * tau / jet_count
            radial = Vector((cos(angle), 0, sin(angle)))
            origin = Vector((dx, plume_base + .02, dz))
            reach = 1.32 if is_center else 1.06
            peak = .68 if is_center else .48
            arc_pts = [
                origin
                + radial * (scale * (.18 + reach * k / 11))
                + Y * (scale * peak * sin(pi * k / 11) - (plume_base + .06) * (k / 11) ** 1.32)
                for k in range(12)
            ]
            p.stroke(arc_pts, .034 * scale, "cffbf8", "Frost")
        p.ring((dx, -.016, dz), 1.62 * scale, .054, .012, "bbfef2", "Washi", 28)
        p.ring((dx, -.020, dz), 2.18 * scale, .038, .009, "8ef2ea", "Washi", 28)

    # Floating glowing lotus lanterns between the fountain islands.
    for lx, lz in ((-3.0, -1.55), (-3.0, 1.55), (3.0, -1.55), (3.0, 1.55)):
        if pool.buffer(-.85).contains(sh.Point(cx + lx, cz + lz)):
            p.disc((lx, -.014, lz), .26, .015, "539a68", "Leaf", 10, edge="3e754e")
            blossom(p, (lx, .035, lz), .17, "ffd0da", 8, 2, seed=lx + lz, inner="ffe482", stock="Washi")
            p.rod((lx, .038, lz), (lx, .125, lz), .055, "ffdf83", "Lamplight", 6, .038)

    rng = Random(2005)
    lily_zone = pool.buffer(-.78, quad_segs=8)
    lminx, lminz, lmaxx, lmaxz = lily_zone.bounds
    placed_lilies: list[tuple[float, float]] = []
    for attempt in range(260):
        if len(placed_lilies) >= 32:
            break
        wx = rng.uniform(lminx, lmaxx)
        wz = rng.uniform(lminz, lmaxz)
        if not sh.contains_xy(lily_zone, wx, wz):
            continue
        lx, lz = wx - cx, wz - cz
        if any(hypot(lx - nx, lz - nz) < 2.15 for nx, nz in nozzle_centres):
            continue
        if any(hypot(lx - ox, lz - oz) < .65 for ox, oz in placed_lilies):
            continue
        placed_lilies.append((lx, lz))
        pad_r = rng.uniform(.17, .29)
        p.disc(
            (lx, -.018, lz),
            pad_r,
            .015,
            rng.choice(("5ca368", "4c926e", "77ae58")),
            "Leaf",
            9,
            depth=pad_r * .8,
            edge="457956",
        )
        if len(placed_lilies) % 2 == 0:
            blossom(
                p,
                (lx, .058, lz),
                rng.uniform(.125, .175),
                rng.choice((CREAM, "ffd0d9", "f7a8ba")),
                7,
                2,
                seed=attempt * .41,
                stock="Washi",
            )
