"""Spring cherry groves, golden ginkgo avenues, blossom beds, pergolas, bamboo and kiosks."""
from __future__ import annotations

from math import atan2, cos, degrees, hypot, pi, radians, sin, sqrt, tau
from random import Random

# Load FOLDBOOK_DIECUT before importing Shapely inside Blender.
from campus_plan import GROUND, Plan, box_at, merge

import shapely as sh
from craft import CORE, CREAM, CUT, GOLD, KRAFT, NAVY, RED, TEAL, Book, Part, Vector, X, Y, Z, tint
from garden import CANOPY, blossom, bough, cushion, tuft

_CHERRY_BARK = ("4a2d2a", "5d3934", "6e453e", "3f2523")
_CHERRY_CUSHIONS = ("f4a3b4", "ffc2ce", "ffe5ea", "e8889e")
_GINKGO_FOLIAGE = ("f2c449", "e5ae34", "f8d866", "d99b2b")
_BIKE_PAINTS = (TEAL, GOLD, "3c647e", RED, "54a3b5")
_BED_BLOOMS = ("d63e4f", "ff9eb2", "ff7e6b", GOLD, CREAM)
_BED_LEAVES = ("458355", "5d9852", "78ac58", "3c754d")
_BAMBOO_CULMS = ("4c8c51", "5e9e56", "3e7a49", "73ae5c")
_BAMBOO_LEAVES = ("4e8f53", "6aa657", "84ba5e", "3e794c")
_GRANITE = "d8ccb9"
_GRANITE_DARK = "b5a58d"
_TERRACOTTA = "c65b46"
_CEDAR = "8c4d35"


def _cherry_bough(
    p: Part,
    path: list[Vector],
    radius: float,
    end: float = .024,
    edges: int = 7,
) -> None:
    sections: list[list[Vector]] = []
    count = len(path) - 1
    for i, node in enumerate(path):
        axis = (path[min(count, i + 1)] - path[max(0, i - 1)]).normalized()
        v = axis.cross(Z if abs(axis.z) < .95 else X).normalized()
        u = axis.cross(v)
        r = radius + (end - radius) * (i / count) ** .82
        sections.append(
            [node + (v * cos(a * tau / edges) + u * sin(a * tau / edges)) * r for a in range(edges)]
        )
    for i, (a, b) in enumerate(zip(sections, sections[1:])):
        for c in range(edges):
            p.face([a[c - 1], a[c], b[c], b[c - 1]], _CHERRY_BARK[(c * 5 + i) % 4], "Kraft")
    p.face(sections[-1], CUT, "Kraft")


def cherry_tree(p: Part) -> None:
    """Fold a blooming spring cherry tree with dark bark and layered five-petal clusters."""
    rng = Random(1504)
    trunk = [
        Vector((0, -.09, 0)),
        Vector((.032, .64, .018)),
        Vector((-.058, 1.72, .036)),
        Vector((.046, 2.48, -.018)),
        Vector((.142, 3.34, .126)),
    ]
    _cherry_bough(p, trunk, .236, .062, 8)
    for k in range(5):
        angle = k * tau / 5 + .22
        p.rod(
            (.29 * cos(angle), -.02, .29 * sin(angle)),
            (.01, .28, -.01),
            .064,
            _CHERRY_BARK[k % 4],
            "Kraft",
            5,
            .04,
        )
    for ring_y in (.46, .88, 1.31):
        p.ring((0, ring_y, 0), .205 - ring_y * .032, .018, .022, "7a4f46", "Kraft", 12)

    for j in range(9):
        angle = j * 2.39996 + .18
        radial = X * cos(angle) + Z * sin(angle)
        tip = radial * (1.76 - .078 * j) + Y * (3.02 + .155 * j)
        start = trunk[2 if j < 5 else 3]
        elbow = start.lerp(tip, .54) - Y * .16
        _cherry_bough(p, [start, elbow, tip], .112, .026, 6)
        lateral = radial.cross(Y)
        for i in range(4):
            # Volumetric layered blossom clusters tilted strongly outward (no flat horizontal pancakes).
            offset = lateral * ((i % 2) * .56 - .28) + radial * (.26 * (i // 2) - .10) + Y * ((i // 2) * .48 - .12 + .14 * (j % 2))
            cluster = tip + offset
            normal = (radial * .76 + Y * .54 + lateral * (.44 if i % 2 else -.44)).normalized()
            dye = _CHERRY_CUSHIONS[(j + i) % 4]
            if i == 0:
                p.disc(cluster, rng.uniform(.38, .48), rng.uniform(.34, .44), tint(dye, -.07), "Washi", 7, depth=rng.uniform(.36, .48))
            cushion(p, cluster + normal * .08, rng.uniform(.56, .72), .90, dye, normal, 11 * j + i, "Washi")
            for k in range(2):
                bloom_at = cluster + normal * .22 + lateral * (.38 * k - .19)
                blossom(
                    p,
                    bloom_at,
                    rng.uniform(.17, .26),
                    _CHERRY_CUSHIONS[(j + i + k) % 4],
                    5,
                    1,
                    normal,
                    j * 5 + i * 2 + k,
                    GOLD,
                    "Washi",
                )

    top_crown = trunk[-1] + Y * .44
    p.disc(top_crown - Y * .08, .54, .48, _CHERRY_CUSHIONS[3], "Washi", 8, depth=.52)
    cushion(p, top_crown, .66, .92, _CHERRY_CUSHIONS[1], (Y * .78 + X * .42).normalized(), 97, "Washi")
    cushion(p, top_crown + Y * .26 - X * .22, .52, .88, _CHERRY_CUSHIONS[0], (Y * .72 - X * .46 + Z * .28).normalized(), 98, "Washi")
    for k in range(5):
        a = k * tau / 5
        d = X * cos(a) + Z * sin(a)
        blossom(
            p,
            top_crown + d * .42 + Y * .22,
            .22,
            _CHERRY_CUSHIONS[k % 4],
            5,
            1,
            (Y + d * .4).normalized(),
            k,
            GOLD,
            "Washi",
        )

    for j in range(14):
        a = j * 2.39996
        d = X * cos(a) + Z * sin(a)
        spot = d * rng.uniform(.44, 1.18)
        p.blade(
            spot + Y * .018,
            spot + d * .15 + Y * .02,
            Y.cross(d) * .054,
            Y * .018,
            _CHERRY_CUSHIONS[j % 4],
            "Washi",
        )


def _ginkgo_fan(
    p: Part,
    base: Vector,
    outward: Vector,
    size: float,
    dye: str,
) -> None:
    forward = outward.normalized()
    right = forward.cross(Y)
    if right.length_squared < .001:
        right = X
    right.normalize()
    up = right.cross(forward).normalized()
    stem_tip = base + forward * (size * .26)
    p.rod(base, stem_tip, max(.008, size * .035), "b5832b", "Kraft", 4, max(.006, size * .025))
    cleft = stem_tip + forward * (size * .58) + up * (size * .07)
    for sign, shade in ((-1, dye), (1, tint(dye, .14, CREAM))):
        inner_tip = stem_tip + forward * (size * .76) + right * (sign * size * .14) + up * (size * .08)
        outer_mid = stem_tip + forward * (size * .64) + right * (sign * size * .48) + up * (size * .03)
        outer_wing = stem_tip + forward * (size * .36) + right * (sign * size * .54) - up * (size * .02)
        for p1, p2 in ((cleft, inner_tip), (inner_tip, outer_mid), (outer_mid, outer_wing)):
            p.face([stem_tip, p1, p2] if sign > 0 else [stem_tip, p2, p1], shade, "Leaf")


def ginkgo_tree(p: Part) -> None:
    """Fold an upright tapered ginkgo trunk with fan-shaped golden autumn foliage."""
    rng = Random(1952)
    trunk = [
        Vector((0, -.09, 0)),
        Vector((.014, .82, -.01)),
        Vector((-.018, 1.96, .014)),
        Vector((.016, 3.08, -.008)),
        Vector((-.01, 4.12, .012)),
        Vector((.008, 5.04, 0)),
    ]
    bough(p, trunk, .232, .045, 8)
    for k in range(5):
        a = k * tau / 5 + .11
        p.rod(
            (.28 * cos(a), -.02, .28 * sin(a)),
            (0, .31, 0),
            .062,
            "8c5335",
            "Kraft",
            5,
            .038,
        )

    tiers = (
        (2.42, 1.54, 6, .82),
        (3.38, 1.18, 6, .72),
        (4.24, .82, 5, .60),
    )
    branch_id = 0
    for tier_idx, (base_y, reach, count, pad_r) in enumerate(tiers):
        anchor = trunk[2 + tier_idx]
        for j in range(count):
            angle = tau * j / count + tier_idx * .52 + rng.uniform(-.12, .12)
            radial = X * cos(angle) + Z * sin(angle)
            # Stagger vertical cluster heights organically to break up flat stacked wedding-cake tiers.
            y_jitter = rng.uniform(-.24, .28) + (.16 if j % 2 else -.10)
            tip = radial * (reach * rng.uniform(.86, 1.10)) + Y * (base_y + .42 + y_jitter)
            mid = anchor.lerp(tip, .52) - Y * .06
            bough(p, [anchor, mid, tip], .094 - tier_idx * .018, .022, 5)
            lateral = radial.cross(Y)
            normal = (radial * .80 + Y * .54 + lateral * rng.uniform(-.28, .28)).normalized()
            dye = _GINKGO_FOLIAGE[(branch_id + tier_idx) % 4]
            p.disc(tip, pad_r * .56, pad_r * .52, tint(dye, -.08), "Leaf", 7, depth=pad_r * .52)
            cushion(p, tip + normal * .08, pad_r * .82, .90, dye, normal, 17 + branch_id, "Leaf")
            cushion(
                p,
                tip + Y * .28 - radial * .14,
                pad_r * .64,
                .90,
                _GINKGO_FOLIAGE[(branch_id + 2) % 4],
                (radial * .54 + Y * .72 + lateral * (.36 if j % 2 else -.36)).normalized(),
                41 + branch_id,
                "Origami",
            )
            for k in range(3):
                fan_dir = (radial * .84 + lateral * ((k - 1) * .55) + Y * (.32 + .14 * (k % 2))).normalized()
                _ginkgo_fan(
                    p,
                    tip + fan_dir * (pad_r * .58),
                    fan_dir,
                    .34 - tier_idx * .03,
                    _GINKGO_FOLIAGE[(branch_id + k) % 4],
                )
            branch_id += 1

    spire = trunk[-1] + Y * .24
    p.disc(spire, .52, .48, _GINKGO_FOLIAGE[1], "Leaf", 7, depth=.52)
    cushion(p, spire + Y * .08, .66, .92, _GINKGO_FOLIAGE[2], (Y * .80 + X * .36).normalized(), 88, "Origami")
    cushion(p, spire + Y * .38, .48, .92, _GINKGO_FOLIAGE[0], (Y * .78 - Z * .38).normalized(), 89, "Origami")
    for k in range(5):
        a = k * tau / 5 + .3
        d = (X * cos(a) * .55 + Z * sin(a) * .55 + Y * .82).normalized()
        _ginkgo_fan(p, spire + Y * .18 + d * .26, d, .3, _GINKGO_FOLIAGE[k % 4])

    for j in range(12):
        a = j * 2.39996 + .4
        d = X * cos(a) + Z * sin(a)
        spot = d * rng.uniform(.38, .96) + Y * .018
        _ginkgo_fan(p, spot, (d + Y * .08).normalized(), .19, _GINKGO_FOLIAGE[j % 4])


def bamboo_clump(p: Part) -> None:
    """Fold a Dawn Garden clump of segmented green bamboo culms with raised nodes and leaves."""
    rng = Random(710901)
    cushion(p, (0, .06, 0), .56, .88, "4a7e4a", Y, 31, "Leaf")
    tuft(p, (0, -.02, 0), .34, _BAMBOO_LEAVES, 19, 7)

    culm_specs = (
        (0.0, 0.0, 4.95, .048, .08, .05),
        (.18, .12, 4.42, .044, .24, .16),
        (-.19, .14, 4.65, .045, -.22, .19),
        (.21, -.16, 3.92, .041, .28, -.22),
        (-.16, -.18, 4.18, .042, -.24, -.26),
        (.04, .24, 3.56, .038, .06, .34),
        (-.24, -.02, 3.35, .036, -.36, -.04),
    )
    for idx, (bx, bz, height, base_r, lean_x, lean_z) in enumerate(culm_specs):
        segs = max(6, int(height / .52))
        prev = Vector((bx, -.04, bz))
        culm_dye = _BAMBOO_CULMS[idx % len(_BAMBOO_CULMS)]
        for s in range(segs):
            t1 = (s + 1) / segs
            bend = t1 * t1
            nxt = Vector((bx + lean_x * bend, height * t1, bz + lean_z * bend))
            r0 = base_r * (1.0 - .48 * (s / segs))
            r1 = base_r * (1.0 - .48 * t1)
            p.rod(prev, nxt, r0, culm_dye, "Leaf", 6, r1)
            # Crisp raised bamboo node ring between culm internodes.
            if s < segs - 1:
                p.disc(nxt, r1 + .012, .024, "b7cf7a", "Kraft", 6)
            if t1 >= .42:
                twig_count = 3 if t1 > .68 else 2
                for tw in range(twig_count):
                    a = tau * (tw + idx * .37 + s * .41) / twig_count
                    out = (X * cos(a) + Z * sin(a)).normalized()
                    twig_end = nxt + out * rng.uniform(.32, .56) + Y * rng.uniform(.14, .34)
                    p.rod(nxt, twig_end, .011, "437848", "Leaf", 4, .006)
                    for leaf_i in range(3):
                        la = a + (leaf_i - 1) * .48
                        ld = (X * cos(la) + Z * sin(la)).normalized()
                        leaf_start = nxt.lerp(twig_end, .55 + .22 * leaf_i)
                        leaf_tip = leaf_start + ld * rng.uniform(.28, .44) + Y * rng.uniform(-.04, .18)
                        p.blade(
                            leaf_start,
                            leaf_tip,
                            ld.cross(Y) * .048,
                            Y * .026,
                            _BAMBOO_LEAVES[(idx + s + leaf_i) % len(_BAMBOO_LEAVES)],
                            "Leaf",
                        )
            prev = nxt


def blossom_bed_rect(p: Part, seed: int) -> None:
    """Fold a low stone-edged rectangular multi-color seasonal blossom border."""
    rng = Random(4410 + seed)
    length, width = 3.08, 1.12
    p.slab((0, .075, 0), (length, .15, width), _GRANITE_DARK, "Kraft", "8d8272")
    p.slab((0, .145, 0), (length - .12, .028, width - .12), _TERRACOTTA, "Book")
    rim_t = .12
    for sz in (-1, 1):
        p.slab((0, .195, sz * (width * .5 - rim_t * .5)), (length + .06, .062, rim_t), CREAM, "Card", "d6ccb9")
    for sx in (-1, 1):
        p.slab((sx * (length * .5 - rim_t * .5), .195, 0), (rim_t, .062, width - 2 * rim_t - .02), CREAM, "Card", "d6ccb9")
    p.slab((0, .168, 0), (length - .26, .036, width - .26), "558a4b", "Leaf")

    for k in range(5):
        mx = (k - 2) * .56
        mz = rng.uniform(-.16, .16)
        cushion(p, (mx, .24, mz), rng.uniform(.34, .44), .76, _BED_LEAVES[k % 4], Y, seed * 7 + k)
        tuft(p, (mx + rng.uniform(-.15, .15), .17, mz), rng.uniform(.24, .36), CANOPY, seed + k, 5)

    for i in range(20):
        u = ((i + .5) / 20 - .5) * (length - .44)
        v = ((i % 3) - 1) * .24 + rng.uniform(-.08, .08)
        stem_h = rng.uniform(.26, .56)
        base = Vector((u, .17, v))
        tip = Vector((u + rng.uniform(-.06, .06), .17 + stem_h, v + rng.uniform(-.05, .05)))
        p.rod(base, tip, .014, _BED_LEAVES[0], "Leaf", 4, .01)
        out = Vector((rng.uniform(-.35, .35), 1.0, rng.uniform(-.35, .35))).normalized()
        blossom(
            p,
            tip,
            rng.uniform(.135, .195),
            _BED_BLOOMS[(i + seed) % len(_BED_BLOOMS)],
            5 if i % 2 == 0 else 6,
            2 if i % 3 == 0 else 1,
            out,
            seed * 13 + i,
            GOLD,
            "Washi",
        )


def blossom_bed_oval(p: Part, seed: int) -> None:
    """Fold an oval granite-curbed flowerbed bursting with multi-color folded blossoms."""
    rng = Random(5520 + seed)
    rx, rz = 1.24, .92
    p.disc((0, .11, 0), rx, .18, _GRANITE_DARK, "Kraft", 24, depth=rz, edge=CORE)
    p.ring((0, .205, 0), rx + .035, .115, .062, CREAM, "Card", 24, ratio=rz / rx, edge=CORE)
    p.ring((0, .095, 0), rx + .025, .07, .032, _TERRACOTTA, "Book", 24, ratio=rz / rx)
    p.disc((0, .165, 0), rx - .10, .042, "588d4d", "Leaf", 24, depth=rz - .10)

    for k in range(4):
        a = k * tau / 4 + .3
        cx, cz = cos(a) * .42, sin(a) * .30
        cushion(p, (cx, .23, cz), .38, .82, _BED_LEAVES[k % 4], Y, seed * 5 + k)
        tuft(p, (cx, .17, cz), rng.uniform(.26, .38), CANOPY, seed + k * 3, 5)

    for i in range(16):
        f = sqrt((i + .5) / 16)
        a = (i + seed) * 2.39996
        bx = cos(a) * (rx - .20) * f
        bz = sin(a) * (rz - .18) * f
        h = rng.uniform(.28, .58)
        tip = Vector((bx, .17 + h, bz))
        p.rod((bx, .17, bz), tip, .014, _BED_LEAVES[0], "Leaf", 4, .01)
        out = Vector((bx * .45, 1.0, bz * .45)).normalized()
        blossom(
            p,
            tip,
            rng.uniform(.14, .205),
            _BED_BLOOMS[(i + seed) % len(_BED_BLOOMS)],
            5 if i % 2 == 0 else 6,
            2 if i % 3 == 0 else 1,
            out,
            seed * 9 + i,
            GOLD,
            "Washi",
        )


def sprig_blossom(p: Part, seed: int) -> None:
    """Fold a brushable low turf floral cluster that yields gently under footsteps."""
    rng = Random(6630 + seed)
    cushion(p, (0, .16, 0), .56, .78, _BED_LEAVES[1], Y, seed)
    for j in range(10):
        a = tau * j / 10 + seed * .17
        d = X * cos(a) + Z * sin(a)
        base = d * rng.uniform(.08, .44) - Y * .03
        tip = base + d * .09 + Y * rng.uniform(.28, .54)
        p.rod(base, tip, .013, _BED_LEAVES[0], "Leaf", 4, .009)
        p.blade(base + Y * .12, tip + d * .16, Y.cross(d) * .088, Y * .05, _BED_LEAVES[j % 4], "Leaf")
        blossom(
            p,
            tip,
            rng.uniform(.12, .165),
            _BED_BLOOMS[(j + seed) % len(_BED_BLOOMS)],
            5,
            1,
            (Y + d * .6).normalized(),
            seed + j,
            GOLD,
            "Washi",
        )


def cherry_arbor(p: Part, seed: int = 0) -> None:
    """Fold a timber-and-blossom garden pergola arch draped in pink wisteria and cherry blooms."""
    rng = Random(8100 + seed)
    post_x = 1.64
    post_z = .76
    post_h = 2.86

    # Four stone plinth bases and cedar columns with side lattice trellises.
    for sx in (-1, 1):
        px = sx * post_x
        p.slab((px, .11, 0), (.42, .22, 1.92), _GRANITE_DARK, "Kraft", "8e8373")
        p.slab((px, .245, 0), (.34, .055, 1.80), _GRANITE, "Card", "c2b6a4")
        for sz in (-1, 1):
            pz = sz * post_z
            p.slab((px, .34, pz), (.22, .14, .22), NAVY, "Card")
            p.slab((px, .415, pz), (.24, .026, .24), GOLD, "Gold")
            p.rod((px, .42, pz), (px, post_h, pz), .086, _CEDAR, "Kraft", 8, .078)
            p.disc((px, 2.74, pz), .115, .048, GOLD, "Gold", 8)
            p.beam((px, 2.38, pz), (px - sx * .44, 2.84, pz), .068, _CEDAR, "Kraft")

        # Side timber trellis slats and diagonal lattice.
        for rail_y in (.64, 1.48, 2.32, 2.78):
            p.beam((px, rail_y, -post_z), (px, rail_y, post_z), .052, _CEDAR, "Kraft")
        for k in range(4):
            y0 = .68 + k * .52
            y1 = y0 + .50
            p.beam((px, y0, -post_z + .08), (px, y1, post_z - .08), .028, KRAFT, "Kraft")
            p.beam((px, y1, -post_z + .08), (px, y0, post_z - .08), .028, KRAFT, "Kraft")

        # Low trellis base blossoms climbing each side pier.
        for k in range(3):
            bz = (k - 1) * .48
            tuft(p, (px, .26, bz), .34, _BED_LEAVES, seed + k * 3 + (1 if sx > 0 else 0), 5)
            blossom(
                p,
                (px - sx * .09, .54 + .06 * (k % 2), bz),
                .155,
                _CHERRY_CUSHIONS[(k + seed) % 4],
                5,
                1,
                Vector((-sx * .6, .8, 0)).normalized(),
                k + seed,
                GOLD,
                "Washi",
            )

    # Twin main tie beams and gently arched pergola rafters + purlins.
    for sz in (-1, 1):
        pz = sz * post_z
        p.beam((-post_x - .36, 2.86, pz), (post_x + .36, 2.86, pz), .115, _CEDAR, "Kraft", depth=.135)
        p.beam((-post_x - .42, 2.95, pz), (post_x + .42, 2.95, pz), .055, GOLD, "Gold")

    for i in range(7):
        rx = (i - 3) * .60
        arch_lift = .24 * cos((rx / (post_x + .3)) * pi * .5)
        p.beam((rx, 2.96 + arch_lift, -1.16), (rx, 2.96 + arch_lift, 1.16), .076, _CEDAR, "Kraft", depth=.092)
    for pz in (-.96, -.48, 0.0, .48, .96):
        p.beam((-post_x - .34, 3.16, pz), (post_x + .34, 3.16, pz), .048, KRAFT, "Kraft")

    # Warm hanging pergola lanterns well above head clearance.
    for lx in (-.68, .68):
        p.rod((lx, 2.98, 0), (lx, 2.84, 0), .016, GOLD, "Gold", 6)
        p.disc((lx, 2.83, 0), .12, .028, _TERRACOTTA, "Card", 6, edge=GOLD)
        p.rod((lx, 2.58, 0), (lx, 2.81, 0), .095, "ffdf83", "Lamplight", 6, .105)
        p.disc((lx, 2.56, 0), .11, .024, _TERRACOTTA, "Card", 6, edge=GOLD)

    # Billowing pink folded cherry & wisteria crown clouds and cascading hanging racemes.
    for i in range(9):
        cx = (i - 4) * .46 + rng.uniform(-.06, .06)
        cz = rng.uniform(-.58, .58)
        cy = 3.24 + .18 * cos((cx / 2.1) * pi * .5)
        cushion(
            p,
            (cx, cy, cz),
            rng.uniform(.54, .74),
            .84,
            _CHERRY_CUSHIONS[(i + seed) % 4],
            Y,
            71 + i + seed * 5,
            "Washi",
        )
        if i % 2 == 0:
            cushion(
                p,
                (cx + .14, cy + .12, -cz * .6),
                .44,
                .82,
                _BED_LEAVES[i % 4],
                Y,
                91 + i,
                "Leaf",
            )

    for j in range(16):
        rx = ((j + .5) / 16 - .5) * 3.55
        rz = (1 if j % 2 == 0 else -1) * rng.uniform(.46, 1.02)
        top_y = 3.06 + .16 * cos((rx / 2.2) * pi * .5)
        drop = rng.uniform(.38, .72)
        p.rod((rx, top_y, rz), (rx, top_y - drop, rz), .012, _BED_LEAVES[0], "Leaf", 4, .008)
        tiers = 4
        for t in range(tiers):
            f = t / tiers
            ty = top_y - .08 - f * drop
            rad = .145 * (1.0 - .48 * f)
            dye = ("d97496", "e8889e", "f4a3b4", "ffc2ce", "ffe5ea")[(j + t) % 5]
            blossom(p, (rx, ty, rz), rad, dye, 5, 1, -Y, j * 3 + t, GOLD, "Washi")


def book_kiosk(p: Part, seed: int = 0) -> None:
    """Fold a vintage paper campus book-swap and bilingual notice kiosk with tiled roof."""
    rng = Random(9200 + seed)
    # Stepped granite base plinth.
    p.slab((0, .065, 0), (2.22, .13, .92), _GRANITE_DARK, "Kraft", "8e8373")
    p.slab((0, .155, 0), (2.06, .05, .78), _GRANITE, "Card", "c2b6a4")

    # Twin corner posts with brackets.
    for sx in (-1, 1):
        px = sx * .92
        p.slab((px, .26, 0), (.18, .16, .22), NAVY, "Card")
        p.slab((px, .348, 0), (.20, .026, .24), GOLD, "Gold")
        p.rod((px, .36, 0), (px, 2.36, 0), .072, _CEDAR, "Kraft", 8, .064)
        p.disc((px, 2.24, 0), .098, .042, GOLD, "Gold", 8)
        p.beam((px, 1.98, 0), (px - sx * .26, 2.28, 0), .048, _CEDAR, "Kraft")

    # Lower miniature book-swap cubby cabinet filled with colourful folded books.
    p.slab((0, .68, 0), (1.76, .58, .38), _CEDAR, "Kraft", tint(_CEDAR, -.18))
    p.slab((0, .43, 0), (1.68, .045, .42), KRAFT, "Kraft", tint(KRAFT, -.14))
    p.slab((0, .97, 0), (1.80, .058, .44), KRAFT, "Kraft", tint(KRAFT, -.14))
    for div_x in (-.58, 0.0, .58):
        p.slab((div_x, .70, 0), (.036, .50, .42), tint(_CEDAR, -.12), "Kraft")
    book_tones = (RED, TEAL, GOLD, NAVY, "d47b49", "54a3b5", CREAM, "a85672")
    for side in (-1, 1):
        bz = side * .175
        for idx in range(11):
            bx = -.72 + idx * .142
            bh = rng.uniform(.22, .32)
            bw = rng.uniform(.055, .082)
            tilt_x = .03 if idx in (3, 8) else 0.0
            btone = book_tones[(idx + seed) % len(book_tones)]
            p.slab((bx + tilt_x, .46 + bh * .5, bz), (bw, bh, .12), btone, "Book", tint(btone, -.12))
            p.slab((bx + tilt_x, .46 + bh * .72, bz + side * .063), (bw * .86, .022, .008), GOLD, "Gold")

    # Upper double-sided cork noticeboard with pinned colourful paper flyers.
    p.slab((0, 1.62, 0), (1.78, 1.12, .12), _CEDAR, "Kraft", tint(_CEDAR, -.18))
    poster_tones = (CREAM, "ffd8e0", "c8eaf0", "fff0b8", "d9eed4", "ffe0c2")
    for side in (-1, 1):
        z_board = side * .066
        p.slab((0, 1.62, z_board), (1.62, .96, .016), "c99d6b", "Kraft")
        for row in range(2):
            for col in range(4):
                px = -.56 + col * .375 + rng.uniform(-.025, .025)
                py = 1.84 - row * .42 + rng.uniform(-.02, .02)
                pw = rng.uniform(.24, .30)
                ph = rng.uniform(.30, .36)
                z_flyer = side * (.080 + .004 * ((row + col) % 2))
                dye = poster_tones[(row * 4 + col + seed) % len(poster_tones)]
                p.slab((px, py, z_flyer), (pw, ph, .008), dye, "Card")
                header_dye = RED if (row + col) % 3 == 0 else (TEAL if (row + col) % 3 == 1 else NAVY)
                p.slab((px, py + ph * .34, z_flyer + side * .006), (pw - .03, .048, .005), header_dye, "Book")
                for ln in range(3):
                    p.slab((px, py + .03 - ln * .068, z_flyer + side * .006), (pw * .72, .016, .004), "55636e", "Card")
                p.oval((px, py + ph * .44, z_flyer + side * .009), .018, .018, .006 * side, GOLD, "Gold", 8)

    # Warm glowing under-eave soffit strip illuminating both sides of the noticeboard.
    for side in (-1, 1):
        p.slab((0, 2.26, side * .24), (1.68, .042, .064), "ffe08a", "Lamplight")

    # Pitched tiled Guanzhong mini-roof with upturned eaves and ridge scroll beam.
    eave_y = 2.28
    ridge_y = 2.82
    roof_w = 1.32
    eave_z = .72
    for side in (-1, 1):
        for seg in range(7):
            x0 = -roof_w + seg * (2 * roof_w / 7)
            x1 = x0 + (2 * roof_w / 7)
            shade = "30526c" if seg % 2 == 0 else "3c6779"
            p.panel(
                [(x0, eave_y, side * eave_z), (x1, eave_y, side * eave_z), (x1 * .86, ridge_y, 0.0), (x0 * .86, ridge_y, 0.0)],
                (0, -.068, 0),
                shade,
                "Origami",
                CORE,
                "7c3f2e",
            )
        p.beam((-roof_w, eave_y + .01, side * eave_z), (roof_w, eave_y + .01, side * eave_z), .055, CREAM, "Card")
    for sx in (-1, 1):
        p.panel(
            [(sx * roof_w, eave_y, -eave_z), (sx * roof_w, eave_y, eave_z), (sx * roof_w * .86, ridge_y, 0.0)],
            (-sx * .06, 0, 0),
            "2a4860",
            "Origami",
            CORE,
        )
        p.disc((sx * (roof_w * .88 + .06), ridge_y + .07, 0), .062, .048, GOLD, "Gold", 8)
    p.slab((0, ridge_y + .04, 0), (roof_w * 1.76, .085, .105), CREAM, "Card", GOLD)


def bicycles(p: Part) -> None:
    """Fold a linked five-bicycle student parking rack with wheel slots and baskets."""
    for z in (-.18, .18):
        p.rod((-1.58, .055, z), (1.58, .055, z), .024, "4b6478", n=6)
    for slot in range(6):
        sx = (slot - 2.5) * .62
        p.stroke(
            [(sx, .055, -.18), (sx, .24, -.07), (sx, .24, .07), (sx, .055, .18)],
            .024,
            "5f7a8e",
        )
    for i, dye in enumerate(_BIKE_PAINTS):
        p.local(((i - 2) * .69, 0, 0), (0, 77 + 3 * (i % 2), 0))
        for wheel_x in (-.47, .47):
            rim = [
                (wheel_x + .298 * cos(tau * j / 16), .344 + .298 * sin(tau * j / 16), 0)
                for j in range(17)
            ]
            p.stroke(rim, .046, NAVY)
            for k in range(4):
                t = k * tau / 8
                p.beam(
                    (wheel_x - .28 * cos(t), .344 - .28 * sin(t), 0),
                    (wheel_x + .28 * cos(t), .344 + .28 * sin(t), 0),
                    .013,
                    CREAM,
                )
        p.stroke([(-.47, .344, 0), (-.204, .798, 0), (-.058, .33, 0), (-.47, .344, 0)], .046, dye)
        p.stroke([(-.058, .33, 0), (.344, .704, 0), (.47, .344, 0)], .05, dye)
        p.beam((.344, .704, 0), (-.204, .734, 0), .046, dye)
        p.beam((.344, .704, 0), (.272, 1.012, 0), .035, CORE)
        p.rod((.272, 1.012, -.208), (.272, 1.012, .208), .026, NAVY, n=6)
        p.slab((-.204, .846, 0), (.22, .084, .138), NAVY)
        p.oval((-.058, .33, -.066), .088, .088, .048, KRAFT, n=10)
        p.slab((.51, .792, 0), (.224, .176, .254), dye, "Kraft", tint(dye, -.16))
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
            b = line.interpolate(min(line.length, dist + .25))
            heading = atan2(b.y - a.y, b.x - a.x)
            for offset in offsets:
                for side in (-1, 1):
                    px = a.x - sin(heading) * side * (width * .5 + offset)
                    pz = a.y + cos(heading) * side * (width * .5 + offset)
                    yaw = -degrees(heading) + (180.0 if side < 0 else 0.0)
                    candidates.append((px, pz, yaw))
    return candidates


def _scatter_cherry_petals(
    book: Book,
    plan: Plan,
    cherry_spots: list[tuple[float, float]],
) -> None:
    """Scatter hundreds of tiny V-creased folded pink petals at y=0.034 around cherry zones."""
    rng = Random(202605)
    petal_zone = (
        plan.land.buffer(-.42)
        - merge([plan.beds.buffer(.35), plan.wet.buffer(.35), plan.sport.buffer(.45)])
    )
    if "CherryPlaza" in plan.sites:
        cp = plan.sites["CherryPlaza"]
        petal_zone = petal_zone - sh.Point(cp.x, cp.z).buffer(4.75)
    sh.prepare(petal_zone)

    part = book.part("Carpet_CherryPetals")
    placed: list[tuple[float, float]] = []

    def drop(x: float, z: float, dye: str) -> bool:
        if not sh.contains_xy(petal_zone, x, z):
            return False
        if any((x - ox) ** 2 + (z - oz) ** 2 < .058 for ox, oz in placed):
            return False
        y0 = plan.floor(x, z) - GROUND + .034
        ang = rng.uniform(0.0, tau)
        length = rng.uniform(.095, .155)
        half_w = length * .44
        fwd = Vector((cos(ang), 0.0, sin(ang)))
        right = Vector((-sin(ang), 0.0, cos(ang)))
        tail = Vector((x, y0, z)) - fwd * (length * .42)
        tip = Vector((x, y0 + .0018, z)) + fwd * (length * .58)
        left_wing = Vector((x, y0 + .0036, z)) + fwd * (length * .12) - right * half_w
        right_wing = Vector((x, y0 + .0036, z)) + fwd * (length * .12) + right * half_w
        part.face([tail, left_wing, tip], dye, "Washi")
        part.face([tail, tip, right_wing], tint(dye, .12, CREAM), "Washi")
        placed.append((x, z))
        return True

    # Ring CherryPlaza medallion and blanket CherryGrove & cherry tree verges.
    if "CherryPlaza" in plan.sites:
        cp = plan.sites["CherryPlaza"]
        for k in range(110):
            a = rng.uniform(0.0, tau)
            r = rng.uniform(4.85, 8.8)
            drop(cp.x + r * cos(a), cp.z + r * sin(a), _CHERRY_CUSHIONS[k % 4])

    if "CherryGrove" in plan.sites:
        cg = plan.sites["CherryGrove"]
        for k in range(120):
            dx = rng.uniform(-12.5, 12.5)
            dz = rng.uniform(-6.5, 7.5)
            drop(cg.x + dx, cg.z + dz, _CHERRY_CUSHIONS[k % 4])

    for idx, (cx, cz) in enumerate(cherry_spots):
        for k in range(8):
            a = rng.uniform(0.0, tau)
            r = rng.uniform(.65, 3.1)
            drop(cx + r * cos(a), cz + r * sin(a), _CHERRY_CUSHIONS[(idx + k) % 4])

    print(plan.name, "cherry_petals", len(placed))


def _scatter_ginkgo_leaves(
    book: Book,
    plan: Plan,
    ginkgo_spots: list[tuple[float, float]],
) -> None:
    """Scatter hundreds of golden fan-shaped fallen ginkgo leaves at y=0.034 along GinkgoWalk."""
    rng = Random(202611)
    leaf_zone = (
        plan.land.buffer(-.42)
        - merge([plan.beds.buffer(.35), plan.wet.buffer(.35), plan.sport.buffer(.45)])
    )
    sh.prepare(leaf_zone)

    part = book.part("Carpet_GinkgoLeaves")
    placed: list[tuple[float, float]] = []

    def drop(x: float, z: float, dye: str) -> bool:
        if not sh.contains_xy(leaf_zone, x, z):
            return False
        if any((x - ox) ** 2 + (z - oz) ** 2 < .068 for ox, oz in placed):
            return False
        y0 = plan.floor(x, z) - GROUND + .034
        ang = rng.uniform(0.0, tau)
        size = rng.uniform(.115, .178)
        fwd = Vector((cos(ang), 0.0, sin(ang)))
        right = Vector((-sin(ang), 0.0, cos(ang)))
        stem = Vector((x, y0, z)) - fwd * (size * .42)
        cleft = Vector((x, y0 + .0016, z)) + fwd * (size * .36)
        l_tip = Vector((x, y0 + .0036, z)) + fwd * (size * .58) - right * (size * .22)
        l_wing = Vector((x, y0 + .0032, z)) + fwd * (size * .24) - right * (size * .52)
        r_tip = Vector((x, y0 + .0036, z)) + fwd * (size * .58) + right * (size * .22)
        r_wing = Vector((x, y0 + .0032, z)) + fwd * (size * .24) + right * (size * .52)
        shade = tint(dye, .14, CREAM)
        part.face([stem, l_wing, l_tip], dye, "Leaf")
        part.face([stem, l_tip, cleft], dye, "Leaf")
        part.face([stem, cleft, r_tip], shade, "Leaf")
        part.face([stem, r_tip, r_wing], shade, "Leaf")
        placed.append((x, z))
        return True

    if "GinkgoWalk" in plan.sites:
        gw = plan.sites["GinkgoWalk"]
        for k in range(180):
            gx = gw.x + rng.uniform(-27.0, 27.0)
            side = 1 if k % 2 == 0 else -1
            gz = gw.z + side * rng.uniform(1.85, 5.4)
            drop(gx, gz, _GINKGO_FOLIAGE[k % 4])

    for idx, (gx, gz) in enumerate(ginkgo_spots):
        for k in range(8):
            a = rng.uniform(0.0, tau)
            r = rng.uniform(.65, 3.2)
            drop(gx + r * cos(a), gz + r * sin(a), _GINKGO_FOLIAGE[(idx + k) % 4])

    print(plan.name, "ginkgo_leaves", len(placed))


def plantings(
    book: Book,
    plan: Plan,
    pre_reserved: sh.Geometry | None = None,
) -> sh.Geometry:
    """Place pergolas, kiosks, bamboo, blossom beds, cherry groves, ginkgo walks and bike racks."""
    rng = Random(200609)
    front_clear = merge(sh.Point(*s.front).buffer(4.6) for s in plan.sites.values())
    tree_front_clear = merge(sh.Point(*s.front).buffer(5.08) for s in plan.sites.values())
    entry_clear = plan.entry.buffer(5.6)
    approaches = sh.MultiLineString(
        [[s.front, s.world(0, -s.d * .5 - 8.5)] for s in plan.sites.values() if s.room]
    ).buffer(1.65, quad_segs=3)

    landmark_pads: list[sh.Geometry] = []
    for key, pad_r in (("DawnGarden", 4.4), ("MottoStone", 4.0), ("CherryPlaza", 5.2)):
        if key in plan.sites:
            site = plan.sites[key]
            landmark_pads.append(sh.Point(site.x, site.z).buffer(pad_r))
    if pre_reserved is not None and not pre_reserved.is_empty:
        landmark_pads.append(pre_reserved.buffer(.65))

    base_exclusions = merge(
        [
            plan.beds.buffer(1.45),
            plan.pavement.buffer(.98),
            plan.wet.buffer(1.15),
            plan.sport.buffer(1.65),
            plan.guards.buffer(1.95),
            plan.signs,
            approaches,
            front_clear,
            entry_clear,
            *landmark_pads,
        ]
    )
    prop_safe = (plan.land - base_exclusions) & plan.edge.buffer(-1.65)
    sh.prepare(prop_safe)

    reserved_boxes: list[sh.Geometry] = []
    prop_footprints: list[sh.Geometry] = []

    def reserve_prop(poly: sh.Geometry) -> None:
        reserved_boxes.append(poly)
        prop_footprints.append(poly.buffer(.65))

    # 1. Two blossom-draped timber pergola arches beside CherryPlaza and CherryGrove.
    arbor_targets = (
        ("CherryPlaza", [(-106.0, 49.0, 0.0), (-111.5, 26.8, 0.0), (-100.5, 26.8, 0.0)]),
        ("CherryGrove", [(-61.0, 95.5, 0.0), (-71.5, 95.5, 0.0), (-66.0, 97.5, 0.0)]),
    )
    placed_arbors = 0
    for arbor_idx, (site_key, anchors) in enumerate(arbor_targets):
        if site_key not in plan.sites:
            continue
        site = plan.sites[site_key]
        chosen: tuple[float, float, float] | None = None
        for ax, az, ayaw in anchors:
            fp = box_at(ax, az, 4.4, 2.55, ayaw)
            if prop_safe.contains(fp) and not any(fp.intersects(prev) for prev in prop_footprints):
                chosen = (ax, az, ayaw)
                break
        if chosen is None:
            for r in range(5, 22, 2):
                for k in range(24):
                    a = tau * k / 24
                    ax, az = site.x + r * cos(a), site.z + r * sin(a)
                    for ayaw in (0.0, 90.0):
                        fp = box_at(ax, az, 4.4, 2.55, ayaw)
                        if prop_safe.contains(fp) and not any(fp.intersects(prev) for prev in prop_footprints):
                            chosen = (ax, az, ayaw)
                            break
                    if chosen is not None:
                        break
                if chosen is not None:
                    break
        if chosen is not None:
            ax, az, ayaw = chosen
            arbor = book.part(f"Read_CherryArbor{arbor_idx}", (ax, plan.floor(ax, az), az), (0.0, ayaw, 0.0))
            cherry_arbor(arbor, arbor_idx)
            book.block((-1.64, 0, 0), .56, 1.86, 3.0, role="Wall", parent=arbor)
            book.block((1.64, 0, 0), .56, 1.86, 3.0, role="Wall", parent=arbor)
            reserve_prop(box_at(ax, az, 4.6, 2.75, ayaw))
            placed_arbors += 1

    # 2. Three vintage paper book-swap / bilingual notice kiosks along GinkgoWalk verges.
    kiosk_anchors = [
        (-76.0, 10.2, 0.0),
        (-48.0, 1.85, 180.0),
        (-22.0, 10.2, 0.0),
        (-84.0, 1.85, 180.0),
        (-62.0, 10.2, 0.0),
        (-38.0, 10.2, 0.0),
    ]
    placed_kiosks: list[tuple[float, float]] = []
    master_kiosk: Part | None = None
    for kx, kz, kyaw in kiosk_anchors:
        if len(placed_kiosks) >= 3:
            break
        if any(hypot(kx - ox, kz - oz) < 16.0 for ox, oz in placed_kiosks):
            continue
        fp = box_at(kx, kz, 2.85, 1.55, kyaw)
        if not prop_safe.contains(fp) or any(fp.intersects(prev) for prev in prop_footprints):
            continue
        idx = len(placed_kiosks)
        name = f"Read_Kiosk{idx:02d}"
        pos = (kx, plan.floor(kx, kz), kz)
        if master_kiosk is None:
            kiosk = book.part(name, pos, (0.0, kyaw, 0.0))
            book_kiosk(kiosk, idx)
            master_kiosk = kiosk
        else:
            kiosk = book.link(master_kiosk, name, pos, (0.0, kyaw, 0.0))
        book.block((0, 0, 0), 2.30, 1.02, 2.65, role="Wall", parent=kiosk)
        placed_kiosks.append((kx, kz))
        reserve_prop(box_at(kx, kz, 3.05, 1.75, kyaw))

    # 3. DawnGarden segmented green folded paper bamboo grove surrounding Read_DawnPavilion.
    placed_bamboo: list[tuple[float, float]] = []
    if "DawnGarden" in plan.sites:
        dg = plan.sites["DawnGarden"]
        bamboo_safe = (
            plan.land
            - merge(
                [
                    plan.beds.buffer(1.8),
                    plan.pavement.buffer(1.05),
                    plan.wet.buffer(1.15),
                    plan.sport.buffer(1.5),
                    plan.guards.buffer(1.8),
                    plan.signs,
                    approaches,
                    front_clear,
                    entry_clear,
                    *( [pre_reserved.buffer(.85)] if pre_reserved is not None and not pre_reserved.is_empty else [] ),
                ]
            )
        ) & plan.edge.buffer(-1.6)
        sh.prepare(bamboo_safe)
        master_bamboo: Part | None = None
        bamboo_spots = [
            (61.5, -1.0),
            (65.0, .6),
            (68.4, .4),
            (71.2, -1.2),
            (59.6, -4.4),
            (71.4, -4.6),
            (60.6, 2.8),
            (64.2, 3.6),
            (68.2, 3.4),
            (71.0, 2.2),
            (58.4, -0.4),
            (66.2, 6.2),
        ]
        for bx, bz in bamboo_spots:
            if len(placed_bamboo) >= 12:
                break
            if hypot(bx - dg.x, bz - dg.z) < 4.25:
                continue
            if not sh.contains_xy(bamboo_safe, bx, bz):
                continue
            if any(hypot(bx - ox, bz - oz) < 2.65 for ox, oz in placed_bamboo):
                continue
            idx = len(placed_bamboo)
            name = f"Crown_Bamboo{idx:02d}"
            pos = (bx, plan.floor(bx, bz), bz)
            rot = (0.0, rng.uniform(0.0, 360.0), 0.0)
            scale = 1.0 if idx == 0 else rng.uniform(.88, 1.12)
            if master_bamboo is None:
                clump = book.part(name, pos, rot, scale=(scale,) * 3)
                bamboo_clump(clump)
                master_bamboo = clump
            else:
                clump = book.link(master_bamboo, name, pos, rot, scale=(scale,) * 3)
            book.block((0, 0, 0), .54, .54, 2.8, role="Trunk", parent=clump)
            placed_bamboo.append((bx, bz))
            reserve_prop(box_at(bx, bz, 2.4 * scale, 2.4 * scale, 0.0))

    # 4. Stone-edged multi-color BlossomBeds flanking EastGate, Admin, Library, MottoStone, CherryPlaza.
    bed_specs: list[tuple[str, float, float, float]] = [
        # Near EastGate & eastern Plaza approaches
        ("rect", 107.2, 1.2, 0.0),
        ("rect", 111.8, -1.6, 0.0),
        ("rect", 116.4, -1.6, 0.0),
        ("rect", 99.2, 1.2, 0.0),
        ("rect", 97.6, 22.4, 0.0),
        ("oval", 107.4, 22.0, 0.0),
        # Near Admin south approach & garden verges
        ("rect", 85.4, 23.0, 0.0),
        ("rect", 93.4, 23.0, 0.0),
        ("rect", 79.6, 23.0, 0.0),
        ("oval", 84.0, 44.2, 0.0),
        ("oval", 94.0, 44.2, 0.0),
        # Near Library verges (west side and south LanguageWalk green)
        ("rect", 14.5, 22.5, 90.0),
        ("rect", 14.5, 29.0, 90.0),
        ("rect", 14.5, 35.5, 90.0),
        ("rect", 24.0, 7.6, 0.0),
        ("rect", 32.0, 7.6, 0.0),
        ("rect", 40.0, 7.6, 0.0),
        # Near MottoStone verges
        ("rect", 57.6, 17.5, 0.0),
        ("rect", 57.6, 7.6, 0.0),
        ("rect", 66.0, 7.6, 0.0),
        ("oval", 71.2, 18.6, 0.0),
        ("oval", 60.4, 22.4, 0.0),
        # Near CherryPlaza verges (framing south, north and west approaches)
        ("rect", -112.0, 26.2, 0.0),
        ("rect", -100.4, 26.2, 0.0),
        ("oval", -112.4, 48.2, 0.0),
        ("oval", -99.8, 48.2, 0.0),
        ("rect", -114.6, 22.6, 0.0),
        ("rect", -100.4, 22.6, 0.0),
        ("oval", -123.6, 35.8, 0.0),
    ]
    bed_dies: dict[tuple[str, int], Part] = {}
    placed_beds: list[tuple[float, float]] = []
    for kind, bx, bz, byaw in bed_specs:
        w_check, d_check = (3.55, 1.55) if kind == "rect" else (2.85, 2.25)
        fp = box_at(bx, bz, w_check, d_check, byaw)
        if not prop_safe.contains(fp) or any(fp.intersects(prev) for prev in prop_footprints):
            continue
        idx = len(placed_beds)
        variant = idx % 3
        key = (kind, variant)
        name = f"BlossomBed_{idx:02d}"
        pos = (bx, plan.floor(bx, bz), bz)
        if key not in bed_dies:
            bed = book.part(name, pos, (0.0, byaw, 0.0))
            if kind == "rect":
                blossom_bed_rect(bed, variant)
            else:
                blossom_bed_oval(bed, variant)
            bed_dies[key] = bed
        else:
            bed = book.link(bed_dies[key], name, pos, (0.0, byaw, 0.0))
        if kind == "rect":
            book.block((0, 0, 0), 3.16, 1.18, .36, role="Planter", parent=bed)
        else:
            book.block((0, 0, 0), 2.48, 1.86, .36, role="Planter", parent=bed)
        placed_beds.append((bx, bz))
        reserve_prop(box_at(bx, bz, w_check + .25, d_check + .25, byaw))

    # Brushable low floral sprigs around key garden pockets (no colliders, sway on pass).
    sprig_dies: dict[int, Part] = {}
    placed_sprigs: list[tuple[float, float]] = []
    for site_key in ("EastGate", "Admin", "Library", "MottoStone", "CherryPlaza"):
        if site_key not in plan.sites:
            continue
        site = plan.sites[site_key]
        for k in range(32):
            if len(placed_sprigs) >= 48:
                break
            a = tau * k / 32 + rng.uniform(-.1, .1)
            r = rng.uniform(5.2, 14.5)
            sx, sz = site.x + r * cos(a), site.z + r * sin(a)
            pt = sh.Point(sx, sz)
            if not sh.contains_xy(prop_safe, sx, sz):
                continue
            if any(pt.distance(fp) < .55 for fp in prop_footprints):
                continue
            if any(hypot(sx - ox, sz - oz) < 1.95 for ox, oz in placed_sprigs):
                continue
            idx = len(placed_sprigs)
            variant = idx % 4
            name = f"Sprig_Blossom{idx:02d}"
            pos = (sx, plan.floor(sx, sz), sz)
            rot = (0.0, rng.uniform(0.0, 360.0), 0.0)
            sc = rng.uniform(.86, 1.14)
            if variant not in sprig_dies:
                sp = book.part(name, pos, rot, scale=(sc,) * 3)
                sprig_blossom(sp, variant)
                sprig_dies[variant] = sp
            else:
                book.link(sprig_dies[variant], name, pos, rot, scale=(sc,) * 3)
            placed_sprigs.append((sx, sz))

    # 5. Spring cherry groves, golden ginkgo avenues and student bicycle racks.
    tree_exclusions = merge(
        [
            plan.beds.buffer(2.25),
            plan.pavement.buffer(.95),
            plan.wet.buffer(1.25),
            plan.sport.buffer(1.85),
            plan.guards.buffer(2.25),
            plan.signs,
            approaches,
            tree_front_clear,
            entry_clear,
            *landmark_pads,
            *prop_footprints,
        ]
    )
    tree_safe = (plan.available - tree_exclusions) & plan.edge.buffer(-1.85)
    bike_safe = (plan.available - tree_exclusions) & plan.edge.buffer(-1.55)
    sh.prepare(tree_safe)
    sh.prepare(bike_safe)

    placed_trees: list[tuple[float, float, float]] = []
    cherry_spots: list[tuple[float, float]] = []
    ginkgo_spots: list[tuple[float, float]] = []
    dies: dict[str, Part] = {}
    counts = {"Cherry": 0, "Ginkgo": 0}

    def add_tree(kind: str, x: float, z: float, min_gap: float = 3.95) -> bool:
        if not sh.contains_xy(tree_safe, x, z):
            return False
        if any(hypot(x - ux, z - uz) < max(min_gap, ur) for ux, uz, ur in placed_trees):
            return False
        idx = counts[kind]
        name = f"Crown_{kind}{idx:02d}"
        pos = (x, plan.floor(x, z), z)
        rot = (0.0, rng.uniform(0.0, 360.0), 0.0)
        scale = 1.0 if idx == 0 else rng.uniform(.91, 1.11)
        if kind not in dies:
            tree = book.part(name, pos, rot, scale=(scale,) * 3)
            if kind == "Cherry":
                cherry_tree(tree)
            else:
                ginkgo_tree(tree)
            dies[kind] = tree
        else:
            tree = book.link(dies[kind], name, pos, rot, scale=(scale,) * 3)
        book.block((0, 0, 0), .52, .52, 2.5, role="Trunk", parent=tree)
        counts[kind] += 1
        placed_trees.append((x, z, min_gap))
        if kind == "Cherry":
            cherry_spots.append((x, z))
        else:
            ginkgo_spots.append((x, z))
        reserved_boxes.append(box_at(x, z, 3.35 * scale, 3.35 * scale, 0))
        return True

    cherry_candidates: list[tuple[float, float]] = []
    if "CherryPlaza" in plan.sites:
        cp = plan.sites["CherryPlaza"]
        cp_focus = cp.outline.buffer(4.0)
        for px, pz, _ in _road_verge_points(plan, cp_focus, 4.6, (1.35, 1.85, 2.4)):
            cherry_candidates.append((px, pz))
        start_r = max(5.6, max(cp.w, cp.d) * .5 + 2.0)
        for ring_i in range(4):
            r = start_r + ring_i * 4.1
            spokes = 16 + ring_i * 4
            for k in range(spokes):
                a = tau * k / spokes + ring_i * .21
                cherry_candidates.append((cp.x + r * cos(a), cp.z + r * sin(a)))

    if "CherryGrove" in plan.sites:
        cg = plan.sites["CherryGrove"]
        span_x = max(cg.w, 28.0)
        span_z = max(cg.d, 28.0)
        cols = max(5, int(span_x / 4.1))
        rows = max(5, int(span_z / 4.1))
        yaw_rad = radians(cg.angle)
        for row in range(-rows // 2, rows // 2 + 1):
            for col in range(-cols // 2, cols // 2 + 1):
                lx = col * 4.1 + (row % 2) * 1.85 + rng.uniform(-.35, .35)
                lz = row * 4.0 + rng.uniform(-.35, .35)
                wx = cg.x + lx * cos(yaw_rad) + lz * sin(yaw_rad)
                wz = cg.z - lx * sin(yaw_rad) + lz * cos(yaw_rad)
                cherry_candidates.append((wx, wz))
        for px, pz, _ in _road_verge_points(plan, cg.outline.buffer(4.0), 4.8, (1.35, 1.9)):
            cherry_candidates.append((px, pz))

    for garden_key in ("DawnGarden", "BookGarden"):
        if garden_key in plan.sites:
            gs = plan.sites[garden_key]
            for ring_r in (7.8, 11.4):
                for k in range(12):
                    a = tau * k / 12 + .26
                    cherry_candidates.append((gs.x + ring_r * cos(a), gs.z + ring_r * sin(a)))

    for cx, cz in cherry_candidates:
        if counts["Cherry"] >= 42:
            break
        add_tree("Cherry", cx, cz, 3.85)

    ginkgo_candidates: list[tuple[float, float]] = []
    for avenue_key in ("GinkgoWalk", "LanguageWalk", "SouthWalk"):
        if avenue_key not in plan.sites:
            continue
        av = plan.sites[avenue_key]
        limit_dist = (28.0 if avenue_key == "GinkgoWalk" else 16.0) + max(av.w, av.d) * .5
        focus = sh.Point(av.x, av.z).buffer(max(av.w, av.d) * .5 + 6.0)
        for line, width in zip(plan.sidewalks, plan.widths, strict=True):
            if line.distance(focus) > 16.0:
                continue
            steps = int(line.length)
            for dist in range(2, max(2, steps - 1), 5):
                a = line.interpolate(dist)
                if a.distance(sh.Point(av.x, av.z)) > limit_dist:
                    continue
                b = line.interpolate(min(line.length, dist + .25))
                heading = atan2(b.y - a.y, b.x - a.x)
                for side in (-1, 1):
                    for offset in (1.3, 1.75, 2.25):
                        gx = a.x - sin(heading) * side * (width * .5 + offset)
                        gz = a.y + cos(heading) * side * (width * .5 + offset)
                        if sh.contains_xy(tree_safe, gx, gz):
                            ginkgo_candidates.append((gx, gz))
                            break
        if avenue_key == "GinkgoWalk":
            along = max(av.w, av.d, 38.0)
            horizontal = av.w >= av.d
            yaw_rad = radians(av.angle)
            steps = max(7, int(along / 4.8))
            for idx in range(-steps // 2, steps // 2 + 1):
                u = idx * 4.8
                for side in (-1, 1):
                    for v in (3.2, 4.4, 5.8):
                        lx = u if horizontal else side * v
                        lz = side * v if horizontal else u
                        wx = av.x + lx * cos(yaw_rad) + lz * sin(yaw_rad)
                        wz = av.z - lx * sin(yaw_rad) + lz * cos(yaw_rad)
                        ginkgo_candidates.append((wx, wz))

    for gx, gz in ginkgo_candidates:
        if counts["Ginkgo"] >= 38:
            break
        add_tree("Ginkgo", gx, gz, 4.15)

    # 6. Dense spring pink petal drift and golden autumn fallen ginkgo leaves.
    _scatter_cherry_petals(book, plan, cherry_spots)
    _scatter_ginkgo_leaves(book, plan, ginkgo_spots)

    # 7. Student bicycle racks along teaching, lab, dorm and dining verges.
    bike_hubs = [
        s.outline
        for s in plan.sites.values()
        if s.form in ("teaching", "lab", "house", "dining")
    ]
    placed_bikes: list[tuple[float, float]] = []
    master_rack: Part | None = None
    if bike_hubs:
        hub_union = merge(bike_hubs)
        for bx, bz, byaw in _road_verge_points(plan, hub_union, 7.0, (1.95, 2.35, 2.8)):
            if len(placed_bikes) >= 12:
                break
            if any(hypot(bx - ox, bz - oz) < 11.5 for ox, oz in placed_bikes):
                continue
            footprint = box_at(bx, bz, 3.76, 1.92, byaw)
            if not bike_safe.contains(footprint):
                continue
            if any(hypot(bx - tx, bz - tz) < 3.4 for tx, tz, _ in placed_trees):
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
        "arbors",
        placed_arbors,
        "kiosks",
        len(placed_kiosks),
        "bamboo",
        len(placed_bamboo),
        "beds",
        len(placed_beds),
        "sprigs",
        len(placed_sprigs),
        "cherry",
        counts["Cherry"],
        "ginkgo",
        counts["Ginkgo"],
        "bikes",
        len(placed_bikes),
    )
    return merge(reserved_boxes) if reserved_boxes else sh.Polygon()
