"""Plane-tree gardens, Founding Stele, Silk Pavilion and Giant Wild Goose Pagoda skyline."""
from __future__ import annotations

from math import atan2, cos, degrees, hypot, pi, sin, tau
from random import Random

# Load FOLDBOOK_DIECUT before other modules import Shapely inside Blender.
from campus_plan import GROUND, Plan, Plot, box_at, merge

import shapely as sh
from campus_border import hem
from campus_ground import crossing, stock, substrate
from campus_grove import dress, gazebo
from campus_margins import copse
from campus_sport import make_sports
from craft import CORE, CREAM, GOLD, KRAFT, NAVY, RED, SHADOW, Book, Part, Vector, tint
from garden import blossom, tuft
from xisu_yanta_botany import plantings
from xisu_yanta_water import silk_pool, yanta_lake

_GRANITE = "d6cab6"
_GRANITE_DARK = "b2a28b"
_BRICK = "b84b39"
_SLATE = "36575f"
_OCHRE = "dcc49b"
_GOLD_TRIM = "d9ab4c"
_OSMANTHUS = ("f4c24d", "ffe07a", "e3a638", "f9d25c")
_PAGODA_BRICK = ("c88d5b", "be814f", "d49b69", "b57647")


def _find_clear_spot(
    plan: Plan,
    site: Plot,
    body_radius: float,
    front_clear: float = 2.35,
    road_clear: float = 0.78,
) -> tuple[float, float]:
    """Keep garden landmark colliders clear of every site doorway and road centreline."""
    min_front_dist = body_radius + front_clear
    min_road_dist = body_radius + road_clear
    fronts = [sh.Point(*s.front) for s in plan.sites.values()]
    safe_land = plan.land.buffer(-(body_radius + 0.55)) - merge(
        [
            plan.beds.buffer(body_radius + 0.78),
            plan.sport.buffer(body_radius + 0.55),
            plan.wet.buffer(body_radius + 0.65),
        ]
    )
    sh.prepare(safe_land)

    def ok(x: float, z: float) -> bool:
        pt = sh.Point(x, z)
        if not sh.contains_xy(safe_land, x, z):
            return False
        if any(pt.distance(f) < min_front_dist for f in fronts):
            return False
        return all(line.distance(pt) >= min_road_dist for line in plan.sidewalks)

    if ok(site.x, site.z):
        return site.x, site.z

    fx, fz = site.front
    away = atan2(site.z - fz, site.x - fx) if hypot(site.x - fx, site.z - fz) > 0.05 else 0.5 * pi
    for radius in (i * 0.5 for i in range(1, 33)):
        for step in range(36):
            delta = (step // 2 + 1) * (tau / 36) * (1 if step % 2 == 0 else -1) if step else 0.0
            angle = away + delta
            cx = site.x + radius * cos(angle)
            cz = site.z + radius * sin(angle)
            if ok(cx, cz):
                return cx, cz
    raise ValueError(f"No unobstructed garden spot near {site.id}")


def _compass_star(
    p: Part,
    y_top: float,
    thickness: float,
    outer_r: float,
    inner_r: float,
    primary_dye: str,
    secondary_dye: str,
) -> None:
    for j in range(8):
        angle = j * tau / 8
        reach = outer_r if j % 2 == 0 else outer_r * 0.68
        flank = inner_r
        a_left = angle - pi / 8
        a_right = angle + pi / 8
        p.flat(
            [
                (0.0, 0.0),
                (flank * cos(a_left), flank * sin(a_left)),
                (reach * cos(angle), reach * sin(angle)),
                (flank * cos(a_right), flank * sin(a_right)),
            ],
            y_top,
            thickness,
            primary_dye if j % 2 == 0 else secondary_dye,
            "Card",
        )


def founding_stele(book: Book, plan: Plan) -> sh.Geometry:
    """Sculpt the 1952 commemorative stele on a stepped octagonal granite plinth with floral ring."""
    site = plan.sites["FoundingStele"]
    sx, sz = _find_clear_spot(plan, site, body_radius=2.05, front_clear=2.35, road_clear=0.82)
    fx, fz = site.front
    yaw = degrees(atan2(fx - sx, fz - sz)) if hypot(fx - sx, fz - sz) > 0.1 else site.angle
    base_y = plan.floor(sx, sz)

    p = book.part("Stone_FoundingStele", (sx, base_y, sz), (0.0, yaw, 0.0))
    # Stepped octagonal granite plinth + encircling peony floral ring.
    p.disc((0, 0.12, 0), 1.92, 0.24, _GRANITE_DARK, "Kraft", 8, edge=CORE)
    p.disc((0, 0.28, 0), 1.62, 0.14, _GRANITE, "Kraft", 8, edge=CREAM)
    p.ring((0, 0.34, 0), 1.56, 0.32, 0.10, "5a8e4a", "Leaf", 16)
    peony_tones = ("d94c64", "f399ab", "ffd166", CREAM)
    for k in range(12):
        ang = k * tau / 12 + 0.13
        bx, bz = 1.40 * cos(ang), 1.40 * sin(ang)
        tuft(p, (bx, 0.34, bz), 0.22, ("4a824a", "679c54", "86b25c"), k + 5, 4)
        blossom(p, (bx, 0.54, bz), 0.15, peony_tones[k % 4], 6, 2, seed=k * 0.5, stock="Washi")

    p.disc((0, 0.44, 0), 1.12, 0.18, _OCHRE, "Kraft", 8, edge=CORE)
    p.slab((0, 0.62, 0), (1.36, 0.20, 0.78), _GRANITE, "Kraft", "b6aa96")

    # Tall carved 1952 granite monument shaft with architectural relief bars and lotus cap.
    shaft_profile = [
        (-0.56, 0.72),
        (-0.52, 3.05),
        (-0.36, 3.24),
        (0.36, 3.24),
        (0.52, 3.05),
        (0.56, 0.72),
    ]
    p.cut(shaft_profile, -0.24, 0.48, "f2e7d2", "Kraft", _OCHRE)
    for z_face in (-0.255, 0.255):
        p.slab((0, 1.92, z_face), (0.84, 1.96, 0.03), _BRICK, "Book", tint(_BRICK, -0.16))
        # Crisp recessed gold corner trim rails around the brick commemorative tablet.
        for sx in (-1, 1):
            p.slab((sx * 0.43, 1.92, z_face), (0.028, 2.00, 0.038), _GOLD_TRIM, "Gold")
        for sy in (-1, 1):
            p.slab((0, 1.92 + sy * 0.99, z_face), (0.88, 0.028, 0.038), _GOLD_TRIM, "Gold")
        for col, h_frac in enumerate((0.76, 0.86, 0.82, 0.78)):
            bx = (col - 1.5) * 0.17
            p.slab((bx, 1.92, z_face + (-0.022 if z_face < 0 else 0.022)), (0.065, h_frac * 1.45, 0.02), _GOLD_TRIM, "Gold")
        p.oval((0, 2.74, z_face + (-0.024 if z_face < 0 else 0.024)), 0.14, 0.14, 0.022, _GOLD_TRIM, "Gold", n=12)
    p.slab((0, 3.30, 0), (1.32, 0.14, 0.76), _OCHRE, "Card", tint(_OCHRE, -0.16))
    p.slab((0, 3.44, 0), (1.16, 0.14, 0.64), _SLATE, "Book", tint(_SLATE, -0.12))
    p.slab((0, 3.515, 0), (1.20, 0.024, 0.68), _GOLD_TRIM, "Gold")
    p.rod((0, 3.51, 0), (0, 3.92, 0), 0.16, _GOLD_TRIM, "Gold", 8, 0.04)
    p.disc((0, 3.94, 0), 0.11, 0.14, _GOLD_TRIM, "Gold", 8)

    book.block((0, 0, 0), 3.25, 3.25, 3.95, role="Wall", parent=p)
    return sh.Point(sx, sz).buffer(2.55)


def silk_pavilion(book: Book, plan: Plan) -> sh.Geometry:
    """Place the two-tier octagonal Tang-eave reading pavilion strictly clear of SilkPavilion.front."""
    site = plan.sites["SilkPavilion"]
    gx, gz = _find_clear_spot(plan, site, body_radius=2.92, front_clear=2.35, road_clear=0.52)
    gazebo(book, plan, "Read_SilkPavilion", gx, gz, 5.8, 8, 2)
    return sh.Point(gx, gz).buffer(3.75)


def east_garden(book: Book, plan: Plan) -> sh.Geometry:
    """Lay a flat osmanthus blossom compass medallion (y <= 0.038, zero wall colliders)."""
    site = plan.sites["EastGarden"]
    max_clear = min(
        plan.land.boundary.distance(sh.Point(site.x, site.z)) - 0.6,
        plan.beds.distance(sh.Point(site.x, site.z)) - 0.5,
    )
    radius = min(4.4, max(2.4, min(max_clear, min(site.w, site.d) * 0.45)))
    p = book.part("Stone_EastGarden", (site.x, plan.floor(site.x, site.z) - GROUND, site.z))

    p.disc((0, 0.032, 0), radius, 0.0025, "f5ebd8", "Kraft", 40, edge=CORE)
    p.ring((0, 0.0338, 0), radius - 0.14, 0.15, 0.0018, _SLATE, "Card", 40)
    p.ring((0, 0.0342, 0), radius * 0.68, 0.11, 0.0018, _BRICK, "Book", 40)

    for tick in range(16):
        a = tick * tau / 16
        r0 = radius - (0.44 if tick % 4 == 0 else 0.30)
        r1 = radius - 0.16
        w = 0.044 if tick % 4 == 0 else 0.022
        nx, nz = -sin(a) * w, cos(a) * w
        p.flat(
            [
                (r0 * cos(a) - nx, r0 * sin(a) - nz),
                (r1 * cos(a) - nx, r1 * sin(a) - nz),
                (r1 * cos(a) + nx, r1 * sin(a) + nz),
                (r0 * cos(a) + nx, r0 * sin(a) + nz),
            ],
            0.0352,
            0.0015,
            _GOLD_TRIM if tick % 4 == 0 else CREAM,
            "Card",
        )

    # Ring of golden four-petal Chang'an osmanthus blossoms.
    for k in range(8):
        ang = k * tau / 8
        cx = radius * 0.50 * cos(ang)
        cz = radius * 0.50 * sin(ang)
        pr = radius * 0.15
        for j in range(4):
            pa = ang + j * pi * 0.5 + pi * 0.25
            px = cx + cos(pa) * pr * 0.42
            pz = cz + sin(pa) * pr * 0.42
            p.flat(
                [
                    (cx, cz),
                    (px + cos(pa - 0.55) * pr * 0.55, pz + sin(pa - 0.55) * pr * 0.55),
                    (cx + cos(pa) * pr * 1.15, cz + sin(pa) * pr * 1.15),
                    (px + cos(pa + 0.55) * pr * 0.55, pz + sin(pa + 0.55) * pr * 0.55),
                ],
                0.0365,
                0.0018,
                _OSMANTHUS[(k + j) % 4],
                "Washi",
            )
        p.disc((cx, 0.0372, cz), pr * 0.18, 0.0014, _BRICK, "Book", 10)

    _compass_star(p, 0.0376, 0.0016, radius * 0.34, radius * 0.10, _BRICK, _SLATE)
    p.ring((0, 0.0379, 0), radius * 0.20, 0.052, 0.0014, _GOLD_TRIM, "Gold", 20)
    p.disc((0, 0.038, 0), 0.20, 0.0014, CREAM, "Card", 16, edge=_GOLD_TRIM)
    return sh.Point(site.x, site.z).buffer(radius + 0.75)


def _giant_wild_goose_pagoda(p: Part, x: float, z: float, rng: Random) -> None:
    """Fold the iconic 7-storey Tang Giant Wild Goose Pagoda rising on the eastern horizon."""
    p.local((x, -1.60, z))
    # Grand two-tier stepped square brick-and-stone Tang podium.
    p.slab((0, 1.35, 0), (31.0, 2.70, 31.0), "a4896c", "Kraft", "856d53")
    p.slab((0, 2.82, 0), (31.6, 0.24, 31.6), _OCHRE, "Card", "bea680")
    p.slab((0, 3.80, 0), (26.4, 1.72, 26.4), "b69a7a", "Kraft", "947b5f")
    p.slab((0, 4.78, 0), (27.0, 0.24, 27.0), "e7d7bc", "Card", "c8b698")
    for yaw in (0, 90, 180, 270):
        p.local((x, -1.60, z), (0, yaw, 0))
        p.slab((0, 2.35, -14.6), (5.2, 4.70, 3.6), "c2a888", "Kraft", "9b8366")
        for step_i in range(5):
            sy = 0.45 + step_i * 0.85
            sz = -16.8 + step_i * 0.65
            p.slab((0, sy, sz), (4.2, 0.78, 0.82), _OCHRE, "Card", "bea680")
    p.local((x, -1.60, z))

    # Seven tapering square Tang brick storeys with corbelled projecting dark-slate eaves & arched niches.
    storey_specs = (
        (21.2, 8.2),
        (19.0, 7.6),
        (16.9, 7.0),
        (14.9, 6.4),
        (13.0, 5.9),
        (11.1, 5.4),
        (9.3, 4.9),
    )
    cur_y = 4.90
    for level, (w, h) in enumerate(storey_specs):
        body_dye = _PAGODA_BRICK[level % len(_PAGODA_BRICK)]
        p.slab((0, cur_y + h * 0.5, 0), (w, h, w), body_dye, "Torn", tint(body_dye, -0.06))
        # Subtle vertical Tang brick pilasters & central arched niche on all four faces.
        for yaw in (0, 90, 180, 270):
            p.local((x, -1.60, z), (0, yaw, 0))
            zf = -w * 0.5
            pils = 5 if w >= 15.0 else 3
            for k in range(pils):
                px = (k - (pils - 1) * 0.5) * (w * 0.78 / max(1, pils - 1))
                p.slab((px, cur_y + h * 0.5, zf - 0.14), (0.48, h - 0.32, 0.28), tint(body_dye, -0.14), "Kraft")
            niche_w = max(1.65, w * 0.17)
            niche_h = max(2.25, h * 0.48)
            ny = cur_y + niche_h * 0.5 + 0.55
            p.slab((0, ny, zf - 0.16), (niche_w, niche_h, 0.22), "3b2d26", "Book")
            p.oval((0, ny + niche_h * 0.48, zf - 0.16), niche_w * 0.5, niche_w * 0.42, 0.22, "3b2d26", "Book", n=12)
            # Subtle warm lantern glow inside alternating storey niches.
            if level in (0, 2, 4, 6):
                p.slab((0, ny - 0.12, zf - 0.22), (niche_w * 0.52, niche_h * 0.54, 0.08), "ffdf8a", "Lamplight")
        p.local((x, -1.60, z))

        # Projecting stepped brick corbel course + dark-slate Tang layered eave.
        eave_y = cur_y + h
        p.slab((0, eave_y + 0.22, 0), (w + 1.35, 0.44, w + 1.35), tint(body_dye, -0.10), "Kraft", tint(body_dye, -0.22))
        p.slab((0, eave_y + 0.62, 0), (w + 2.45, 0.36, w + 2.45), _OCHRE, "Kraft", "bea680")
        outer = w * 0.5 + 1.65
        inner = (storey_specs[level + 1][0] * 0.5 + 0.18) if level < 6 else (w * 0.44)
        eave_rise = 0.92 if level < 6 else 1.25
        rim = [(i * outer, eave_y + 0.78, j * outer) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        top_r = [(i * inner, eave_y + 0.78 + eave_rise, j * inner) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for side_j in range(4):
            p.panel(
                [rim[side_j - 1], rim[side_j], top_r[side_j], top_r[side_j - 1]],
                (0, -0.22, 0),
                _SLATE if side_j % 2 == 0 else "45666e",
                "Origami",
                SHADOW,
            )
            p.beam(rim[side_j], top_r[side_j], 0.26, "284148")
        cur_y = eave_y + 0.78 + eave_rise * 0.65

    # Faceted square Tang pyramid cap + golden-bronze lotus spire finial (total height ~59m).
    cap_w = 8.4
    apex = (0.0, cur_y + 4.4, 0.0)
    cap_rim = [(i * cap_w * 0.52, cur_y + 0.35, j * cap_w * 0.52) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for j in range(4):
        p.panel([cap_rim[j - 1], cap_rim[j], apex], (0, -0.18, 0), _SLATE if j % 2 == 0 else "466b71", "Origami", SHADOW)
        p.beam(cap_rim[j], apex, 0.24, _GOLD_TRIM, "Gold")
    finial_y = cur_y + 4.25
    p.disc((0, finial_y + 0.35, 0), 1.45, 0.55, _GOLD_TRIM, "Gold", 12)
    p.rod((0, finial_y + 0.55, 0), (0, finial_y + 2.65, 0), 0.92, _GOLD_TRIM, "Gold", 12, 0.42)
    p.rod((0, finial_y + 2.55, 0), (0, finial_y + 6.45, 0), 0.34, _GOLD_TRIM, "Gold", 10, 0.08)
    for ring_h in (3.2, 4.1, 5.0):
        p.disc((0, finial_y + ring_h, 0), 0.68 - (ring_h - 3.0) * 0.14, 0.18, GOLD, "Gold", 10)
    p.disc((0, finial_y + 6.55, 0), 0.42, 0.62, GOLD, "Gold", 10)
    p.local()

    # Tang-inspired stepped park plaza terraces surrounding the Giant Wild Goose Pagoda podium.
    p.slab((x, -1.32, z), (84.0, 0.42, 74.0), "dad2b8", "Kraft", "aba28a")
    p.slab((x, -1.06, z), (58.0, 0.24, 52.0), "e7dfcc", "Card", "c8b89a")
    # Deep teal reflecting pools framed by low granite coping curbs and delicate lotus accents.
    for dy_x in (-19.5, 19.5):
        p.slab((x + dy_x, -1.04, z), (9.6, 0.10, 38.0), "1f5361", "Card")
        p.slab((x + dy_x, -0.96, z), (8.6, 0.08, 36.6), "4894a2", "Cellophane")
        for curb_s in (-1, 1):
            p.slab((x + dy_x + curb_s * 4.55, -0.92, z), (0.55, 0.24, 37.8), _GRANITE, "Kraft", _GRANITE_DARK)
            p.slab((x + dy_x, -0.92, z + curb_s * 18.7), (9.65, 0.24, 0.55), _GRANITE, "Kraft", _GRANITE_DARK)
        # Subtle twin fountain plumes inside each reflecting pool.
        for fz in (-8.5, 8.5):
            p.disc((x + dy_x, -0.90, z + fz), 0.72, 0.16, _GRANITE, "Card", 8)
            p.rod((x + dy_x, -0.82, z + fz), (x + dy_x, 0.15, z + fz), 0.12, "b4f3f5", "Frost", 6, 0.03)
    # Four low Tang-style corner pavilions flanking the Pagoda's reflecting-pool plaza.
    for sx in (-1, 1):
        for sz in (-1, 1):
            px, pz = x + sx * 33.5, z + sz * 26.5
            p.local((px, -1.08, pz))
            p.slab((0, 0.22, 0), (5.8, 0.44, 5.8), _GRANITE, "Kraft", _GRANITE_DARK)
            p.slab((0, 0.50, 0), (4.8, 0.14, 4.8), "ebe2ce", "Card")
            for csx in (-1, 1):
                for csz in (-1, 1):
                    p.rod((csx * 1.95, 0.56, csz * 1.95), (csx * 1.95, 3.65, csz * 1.95), 0.19, _BRICK, "Kraft", 8, 0.17)
            # Glowing warm Tang pavilion lantern hung beneath the upturned eave peak.
            p.rod((0, 3.65, 0), (0, 2.55, 0), 0.32, "ffdf8a", "Lamplight", 6, 0.36)
            p.slab((0, 3.72, 0), (4.6, 0.24, 4.6), _BRICK, "Kraft", "8f3829")
            # Upturned dark-slate Tang hipped pavilion roof.
            p.slab((0, 4.02, 0), (6.6, 0.28, 6.6), _SLATE, "Origami", "274046")
            apex = (0.0, 6.15, 0.0)
            rim = [(rx * 3.45, 4.05, rz * 3.45) for rx, rz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            for j in range(4):
                p.panel([rim[j - 1], rim[j], apex], (0, -0.14, 0), _SLATE if j % 2 == 0 else "466b71", "Origami", SHADOW)
                p.beam(rim[j], apex, 0.18, _GOLD_TRIM, "Gold")
            p.rod((0, 6.08, 0), (0, 7.15, 0), 0.22, _GOLD_TRIM, "Gold", 8, 0.05)
            p.local()
    # Surrounding Tang temple park cypress/osmanthus copses framing the distant pagoda podium.
    for k in range(28):
        ang = tau * k / 28 + 0.12
        # Leave western front axial approach slightly wider so sightline stays crisp & open.
        if 2.65 <= ang <= 3.65:
            continue
        r = rng.uniform(34.0, 50.0) if k % 2 else rng.uniform(25.0, 34.0)
        copse(
            p,
            x + cos(ang) * r,
            -1.15,
            z + sin(ang) * r,
            rng.uniform(6.2, 11.2),
            rng.choice(("42735c", "548464", "3b6959", "6e9654")),
            rng,
        )


def _xian_window_band(
    p: Part,
    width: float,
    depth: float,
    height: float,
    index: int,
    glass_dye: str,
    mullion_dye: str,
    sill_dye: str,
    lit_mod: int = 5,
    start_y: float = 2.0,
    step_y: float = 3.0,
    win_h: float = 1.18,
) -> None:
    """Emit crisp slate-glass and warm golden Lamplight windows with NO edge color overwrite."""
    hw, hd = width * 0.5, depth * 0.5
    bays = max(2, min(6, int(width / 2.6)))
    y = start_y
    fi = 0
    while y < height - 0.85:
        for k in range(bays):
            dx = width * ((k + 0.5) / bays - 0.5)
            lit = (index + fi * 3 + k) % lit_mod == 0
            p.slab(
                (dx, y, -(hd + 0.045)),
                (width * 0.64 / bays, win_h, 0.075),
                "ffdf8a" if lit else glass_dye,
                "Lamplight" if lit else "Kraft",
            )
            p.slab((dx, y, -(hd + 0.09)), (0.08, win_h, 0.036), mullion_dye, "Card")
        p.slab((0, y - win_h * 0.5 - 0.07, -(hd + 0.11)), (width - 0.24, 0.095, 0.22), sill_dye, "Card")
        for side_s in (-1, 1):
            p.slab((side_s * (hw + 0.04), y, 0.0), (0.07, win_h * 0.92, min(2.4, depth * 0.34)), "ffdf8a" if (index + fi + side_s) % (lit_mod + 1) == 0 else glass_dye, "Lamplight" if (index + fi + side_s) % (lit_mod + 1) == 0 else "Kraft")
        y += step_y
        fi += 1


def _xian_urban_block(
    p: Part,
    bx: float,
    bz: float,
    yaw: float,
    w: float,
    d: float,
    h: float,
    archetype: str,
    dye: str,
    idx: int,
    rng: Random,
) -> None:
    """Fold varied Xi'an South City blocks: traditional alley siheyuan, mid courtyard, brick apt, glass."""
    p.local((bx, -1.38, bz), (0, yaw, 0))
    hw, hd = w * 0.5, d * 0.5

    if archetype == "alley_siheyuan":
        # Low traditional grey-brick sloped-roof Xi'an alley block with warm timber shopfronts.
        ah = min(6.8, h)
        brick_tone = ("7d8184", "8f8c85", "707578", "9a9387")[idx % 4]
        p.slab((0, ah * 0.5, 0), (w, ah, d), brick_tone, "Torn", tint(brick_tone, -0.10))
        p.slab((0, ah + 0.14, 0), (w + 0.36, 0.28, d + 0.36), "c8c3b8", "Card")
        # Dark-charcoal pitched Xi'an tiled roof with upturned ridge beam.
        rh = 1.65
        for sign in (-1, 1):
            p.panel(
                [(-hw - 0.18, ah + 0.28, (hd + 0.28) * sign), (hw + 0.18, ah + 0.28, (hd + 0.28) * sign), (hw - 0.55, ah + rh, 0.0), (-hw + 0.55, ah + rh, 0.0)],
                (0, -0.10, 0),
                "464f54",
                "Kraft",
                "2c3337",
            )
            p.panel(
                [((hw + 0.18) * sign, ah + 0.28, hd + 0.28), ((hw - 0.55) * sign, ah + rh, 0.0), ((hw + 0.18) * sign, ah + 0.28, -(hd + 0.28))],
                (-0.10 * sign, 0, 0),
                "3a4246",
                "Kraft",
                "272d31",
            )
        p.slab((0, ah + rh + 0.06, 0), (max(1.2, w - 0.9), 0.16, 0.20), "31383c", "Card")
        # Warm timber shopfront mullions, amber window glow & red paper lanterns under the eave.
        _xian_window_band(p, w, d, ah, idx, "4a6573", "7a4833", "c2bcb0", lit_mod=3, start_y=1.8, step_y=2.6, win_h=1.22)
        p.panel(
            [(-hw * 0.90, 2.95, -hd - 0.02), (hw * 0.90, 2.95, -hd - 0.02), (hw * 0.90, 2.58, -hd - 1.32), (-hw * 0.90, 2.58, -hd - 1.32)],
            (0, -0.12, 0),
            ("8e3f32", "5a6d5a", "6f4b37")[idx % 3],
            "Kraft",
            CREAM,
        )
        for lx in (-hw * 0.55, hw * 0.55):
            p.rod((lx, 2.25, -hd - 1.12), (lx, 2.55, -hd - 1.12), 0.16, "ff8050", "Lamplight", 6, 0.14)
        p.local()
        return

    if archetype == "courtyard_mid":
        # Stepped mid-rise courtyard block with setback upper terrace & rooftop garden strip.
        p.slab((0, h * 0.5, 0), (w, h, d), dye, "Torn", tint(dye, -0.08))
        p.slab((0, h + 0.18, 0), (w + 0.30, 0.34, d + 0.30), CREAM, "Card", "bfb4a2")
        _xian_window_band(p, w, d, h, idx, "496878", CREAM, tint(dye, 0.18), lit_mod=5)
        uw, ud = w * 0.62, d * 0.64
        uh = rng.uniform(2.6, 3.8)
        side_x = -0.14 * w if idx % 2 else 0.14 * w
        p.slab((side_x, h + uh * 0.5, 0.25), (uw, uh, ud), tint(dye, 0.08), "Card", tint(dye, -0.06))
        p.slab((side_x, h + uh + 0.15, 0.25), (uw + 0.24, 0.28, ud + 0.24), CREAM, "Card")
        p.slab((-side_x * 2.0, h + 0.40, -0.25), (w * 0.26, 0.20, d * 0.58), "5b8c52", "Leaf")
        p.local()
        return

    if archetype == "glass_mid":
        # Restrained modern blue-teal glass/stone mid-rise strictly kept off the Pagoda sightline.
        pod_h = min(4.2, h * 0.28)
        p.slab((0, pod_h * 0.5, 0), (w + 1.0, pod_h, d + 1.0), "d4cec2", "Card")
        gb = ("386377", "427083", "31576a")[idx % 3]
        p.slab((0, pod_h + (h - pod_h) * 0.5, 0), (w, h - pod_h, d), gb, "Card", tint(gb, -0.10))
        y = pod_h + 2.4
        fi = 0
        while y < h - 0.9:
            p.slab((0, y, 0), (w + 0.16, 0.22, d + 0.16), "dfe6ea", "Card")
            if (fi + idx) % 3 == 0:
                p.slab((0, y - 1.1, -(hd + 0.06)), (w * 0.44, 1.05, 0.06), "ffdf8a", "Lamplight")
            y += 2.9
            fi += 1
        p.slab((0, h + 0.20, 0), (w + 0.34, 0.36, d + 0.34), "e6ecef", "Card")
        p.slab((0, h + 1.05, 0), (w * 0.54, 1.35, d * 0.54), "d4dfe4", "Card")
        p.slab((0, h + 1.56, 0), (w * 0.58, 0.20, d * 0.58), "ffe293", "Lamplight")
        p.slab((0, h + 1.88, 0), (w * 0.72, 0.26, d * 0.72), "385668", "Card")
        mullions = max(3, int(w / 2.2))
        for mk in range(mullions + 1):
            mx = -hw + mk * (w / mullions)
            p.slab((mx, pod_h + (h - pod_h) * 0.5, -(hd + 0.08)), (0.12, h - pod_h, 0.10), "d3dfe5", "Card")
            p.slab((mx, pod_h + (h - pod_h) * 0.5, hd + 0.08), (0.12, h - pod_h, 0.10), "c2d1da", "Card")
        p.local()
        return

    # "brick_apt": warm Xi'an pitched-roof apartment block with dormer gables & clean slate/amber windows.
    roof_tones = ("705a4d", "8e4f42", "49636c", "5b5958")
    p.slab((0, h * 0.5, 0), (w, h, d), dye, "Torn", tint(dye, -0.07))
    p.slab((0, h + 0.18, 0), (w + 0.32, 0.36, d + 0.32), CREAM, "Card", "bfb4a2")
    tone = roof_tones[idx % len(roof_tones)]
    for sign in (-1, 1):
        p.panel(
            [(-hw + 0.85, h + 1.58, 0), (hw - 0.85, h + 1.58, 0), (hw + 0.10, h + 0.38, (hd + 0.12) * sign), (-hw - 0.10, h + 0.38, (hd + 0.12) * sign)],
            (0, -0.11, 0),
            tone,
            "Kraft",
            tint(tone, -0.18),
        )
        p.panel(
            [((hw + 0.10) * sign, h + 0.38, hd + 0.12), ((hw - 0.85) * sign, h + 1.58, 0), ((hw + 0.10) * sign, h + 0.38, -(hd + 0.12))],
            (-0.11 * sign, 0, 0),
            tint(tone, -0.09),
            "Kraft",
            tint(tone, -0.20),
        )
    p.slab((0, h + 1.63, 0), (max(1.2, w - 1.45), 0.12, 0.18), "d6ccb8", "Card")
    _xian_window_band(p, w, d, h, idx, "4a697a", CREAM, tint(dye, 0.20), lit_mod=5)
    shade = ("537881", "a45642", "578876", "c38443")[idx % 4]
    p.panel(
        [(-hw * 0.85, 3.18, -hd), (hw * 0.85, 3.18, -hd), (hw * 0.85, 2.86, -hd - 1.25), (-hw * 0.85, 2.86, -hd - 1.25)],
        (0, -0.14, 0),
        shade,
        "Kraft",
        CREAM,
    )
    p.local()


def horizon(book: Book, plan: Plan) -> None:
    """Fold Chang'an South Road, Xi'an city blocks, the 7-storey Giant Wild Goose Pagoda and Qinling."""
    p = book.part("DistantFold")
    rng = Random(710061)
    xmin, zmin, xmax, zmax = plan.edge.bounds
    cx = (xmin + xmax) * 0.5
    cz = (zmin + zmax) * 0.5

    # Elliptical Guanzhong plain tucked strictly inside the 360-degree mountain skirt (zero slab corners!).
    p.disc((cx, -1.40, cz), 452.0, 0.64, "aab984", "Card", 64, depth=398.0)
    rim = plan.edge.buffer(0.22, join_style="mitre")
    apron = (rim.buffer(11.0, quad_segs=6) - rim) & sh.box(xmin - 36, zmin - 36, xmax + 36, zmax + 36)
    stock(p, apron, lambda *_: -1.08, "96b274", "Origami")
    stock(p, apron.boundary.buffer(0.14, quad_segs=2) & apron, lambda *_: -1.02, "e5c68a", "Kraft")

    # Chang'an South Road boulevard running North-South right outside the east campus wall.
    changan_x = xmax + 9.5
    p.slab((changan_x, -1.24, cz), (9.6, 0.12, (zmax - zmin) + 210), "7b8892", "Kraft", "5e6a72")
    for dash_z in range(int(zmin) - 85, int(zmax) + 90, 6):
        p.slab((changan_x, -1.16, dash_z), (0.16, 0.014, 2.6), CREAM)
    for side_x in (changan_x - 4.4, changan_x + 4.4):
        p.slab((side_x, -1.18, cz), (0.18, 0.02, (zmax - zmin) + 210), "e7cf9d", "Card")

    # Cross avenue extending cleanly east from Chang'an South Road right up to the Pagoda plaza apron.
    pagoda_x = xmax + 110.0
    pagoda_z = 58.0
    p.slab((changan_x + 28.0, -1.24, pagoda_z - 28), (50.0, 0.12, 7.6), "818e96", "Kraft", "5e6a72")
    p.slab((pagoda_x - 54.0, -1.24, pagoda_z - 14), (24.0, 0.12, 34.0), "818e96", "Kraft", "5e6a72")
    p.slab((pagoda_x - 48.0, -1.22, pagoda_z), (22.0, 0.14, 14.0), "d5ccb5", "Card")
    south_road_z = min(zmin - 14.0, -120.0)
    p.slab((cx, -1.24, south_road_z), ((xmax - xmin) + 240, 0.12, 8.0), "818e96", "Kraft", "5e6a72")
    for dash_x in range(int(xmin) - 90, int(xmax) + 100, 6):
        p.slab((dash_x, -1.16, south_road_z), (2.5, 0.014, 0.15), CREAM)

    # THE ICONIC 7-STOREY TANG GIANT WILD GOOSE PAGODA on the eastern skyline!
    _giant_wild_goose_pagoda(p, pagoda_x, pagoda_z, rng)

    # Organic, varied Xi'an South City fabric keeping YantaMainGate/WutongWalk/YantaLake -> Pagoda 100% open!
    town_tones = ("c2a992", "b8b8ba", "cdb199", "a8b6bd", "d2be9e", "b9a494", "9ea4a8")
    belt_greens = ("52845e", "659460", "7aa058", "467559")
    main_gate_z = plan.sites["YantaMainGate"].z if "YantaMainGate" in plan.sites else 8.0
    north_gate_x = plan.sites["YantaNorthGate"].x if "YantaNorthGate" in plan.sites else 0.0
    south_gate_x = plan.sites["YantaSouthGate"].x if "YantaSouthGate" in plan.sites else 0.0

    def pick_xian_arch(is_back: bool) -> tuple[str, float, float, float]:
        roll = rng.random()
        if is_back:
            if roll < 0.25:
                return "glass_mid", rng.uniform(9.2, 12.8), rng.uniform(7.8, 9.6), rng.uniform(16.0, 23.0)
            if roll < 0.62:
                return "courtyard_mid", rng.uniform(9.0, 12.6), rng.uniform(7.2, 8.8), rng.uniform(11.0, 18.0)
            return "brick_apt", rng.uniform(8.6, 11.8), rng.uniform(7.0, 8.4), rng.uniform(10.5, 19.0)
        if roll < 0.42:
            return "alley_siheyuan", rng.uniform(8.4, 12.2), rng.uniform(6.6, 8.2), rng.uniform(4.8, 6.8)
        if roll < 0.72:
            return "courtyard_mid", rng.uniform(8.4, 11.4), rng.uniform(7.0, 8.4), rng.uniform(8.0, 13.0)
        return "brick_apt", rng.uniform(8.0, 11.0), rng.uniform(6.8, 8.2), rng.uniform(7.8, 13.5)

    block_idx = 0
    # East flank: KEEP ez in [-6, 86] 100% clear so Pagoda sightline is panoramic from EVERY campus vantage!
    for row_i, row_off in enumerate((27.0, 52.0)):
        cursor = float(zmin - 36)
        end_z = float(zmax + 44)
        while cursor < end_z:
            arch, w, d, h = pick_xian_arch(row_i == 1)
            ez = cursor + w * 0.5
            if abs(ez - main_gate_z) < 13.0 or -6.0 <= ez <= 86.0:
                cursor += 12.0
                continue
            ex = xmax + row_off + rng.uniform(-3.0, 4.8)
            if plan.edge.distance(sh.Point(ex, ez)) >= 18.0:
                _xian_urban_block(p, ex, ez, 90.0, w, d, h, arch, rng.choice(town_tones), block_idx, rng)
                block_idx += 1
            gap = rng.uniform(4.5, 10.5) if rng.random() < 0.72 else rng.uniform(12.0, 17.0)
            if gap > 9.5 and not (-6.0 <= ez + w * 0.5 + gap * 0.5 <= 86.0):
                copse(p, ex, -1.26, ez + w * 0.5 + gap * 0.5, rng.uniform(4.2, 6.6), rng.choice(belt_greens), rng)
            cursor += w + gap

    # North flank: varied Xi'an city blocks + green avenue tree belt between row 0 and row 1.
    for row_i, row_off in enumerate((25.0, 51.0)):
        cursor = float(xmin - 48)
        end_x = float(xmax + 64)
        while cursor < end_x:
            arch, w, d, h = pick_xian_arch(row_i == 1)
            nx = cursor + w * 0.5
            if abs(nx - north_gate_x) < 11.5 and row_i == 0:
                cursor += 14.0
                continue
            nz = zmax + row_off + rng.uniform(-3.0, 4.8)
            if plan.edge.distance(sh.Point(nx, nz)) >= 16.0:
                _xian_urban_block(p, nx, nz, 0.0, w, d, h, arch, rng.choice(town_tones), block_idx, rng)
                block_idx += 1
            gap = rng.uniform(4.5, 10.0) if rng.random() < 0.72 else rng.uniform(12.0, 17.5)
            if gap > 9.5:
                copse(p, nx + w * 0.5 + gap * 0.5, -1.26, nz, rng.uniform(4.2, 6.8), rng.choice(belt_greens), rng)
            cursor += w + gap

    for bx in range(int(xmin) - 42, int(xmax) + 54, 15):
        if abs(bx - north_gate_x) < 9.0:
            continue
        copse(p, bx + rng.uniform(-2.8, 2.8), -1.24, zmax + 38.0 + rng.uniform(-2.2, 2.2), rng.uniform(4.6, 7.2), rng.choice(belt_greens), rng)

    # West flank: varied Xi'an city blocks + green avenue tree belt between row 0 and row 1.
    for row_i, row_off in enumerate((25.0, 51.0)):
        cursor = float(zmin - 30)
        end_z = float(zmax + 36)
        while cursor < end_z:
            arch, w, d, h = pick_xian_arch(row_i == 1)
            wz = cursor + w * 0.5
            wx = xmin - row_off - rng.uniform(-3.0, 4.8)
            if plan.edge.distance(sh.Point(wx, wz)) >= 16.0:
                _xian_urban_block(p, wx, wz, -90.0, w, d, h, arch, rng.choice(town_tones), block_idx, rng)
                block_idx += 1
            gap = rng.uniform(4.5, 10.0) if rng.random() < 0.72 else rng.uniform(12.0, 17.5)
            if gap > 9.5:
                copse(p, wx, -1.26, wz + w * 0.5 + gap * 0.5, rng.uniform(4.2, 6.8), rng.choice(belt_greens), rng)
            cursor += w + gap

    for bz in range(int(zmin) - 24, int(zmax) + 32, 15):
        copse(p, xmin - 38.0 + rng.uniform(-2.2, 2.2), -1.24, bz + rng.uniform(-2.8, 2.8), rng.uniform(4.6, 7.2), rng.choice(belt_greens), rng)

    # Soft outer park tree groves softening the transition on the outer flanks of the Pagoda corridor.
    for gx, gz, gr in (
        (xmax + 64.0, 86.0, 7.2), (xmax + 72.0, 92.0, 8.0), (xmax + 58.0, 94.0, 6.2),
        (xmax + 66.0, -4.0, 6.8), (xmax + 76.0, -10.0, 7.6), (xmax + 54.0, -8.0, 5.8),
        (xmax + 88.0, 84.0, 6.6), (xmax + 88.0, 12.0, 6.4),
    ):
        copse(p, gx, -1.24, gz, gr, rng.choice(belt_greens), rng)

    # Two-ring 360-degree distant Guanzhong foothill wrap so NO aerial sees flat slab corners.
    for ring_i, (wrap_r_x, wrap_r_z, base_amp, ring_tones) in enumerate((
        (332.0, 290.0, 26.0, ("6c9492", "7da2a0", "5f8888")),
        (415.0, 362.0, 44.0, ("7f9faf", "90aec0", "7091a3")),
    )):
        w_segs = 72
        w_profiles: list[list[Vector]] = []
        for j in range(w_segs):
            a = tau * j / w_segs
            ca, sa = cos(a), sin(a)
            south_bias = max(0.45, (-sa) * 0.62 + 0.55)
            pk = (base_amp + 10.0 * abs(cos(8.0 * a + ring_i * 0.9)) + rng.uniform(-3.0, 5.5)) * south_bias
            w_profiles.append(
                [
                    Vector((cx + ca * (wrap_r_x - 38.0), -2.2, cz + sa * (wrap_r_z - 34.0))),
                    Vector((cx + ca * (wrap_r_x - 4.0), pk * 0.66, cz + sa * (wrap_r_z - 4.0))),
                    Vector((cx + ca * (wrap_r_x + 14.0), pk, cz + sa * (wrap_r_z + 12.0))),
                    Vector((cx + ca * (wrap_r_x + 62.0), -3.2, cz + sa * (wrap_r_z + 56.0))),
                ]
            )
        for j in range(w_segs):
            pa, pb = w_profiles[j - 1], w_profiles[j]
            for seg_m in range(3):
                dye_w = ring_tones[(j + seg_m) % 3]
                p.panel([pa[seg_m], pb[seg_m], pb[seg_m + 1]], (0, -0.42, 0), tint(dye_w, rng.uniform(-0.04, 0.06)), "Torn", CORE)
                p.panel([pa[seg_m], pa[seg_m + 1], pb[seg_m + 1]], (0, -0.42, 0), tint(dye_w, rng.uniform(-0.08, 0.04)), "Torn", CORE)

    # Distant misty southern Qinling silhouette far to the south (z < -175).
    south_toe = min(-178.0, zmin - 72.0)
    span_left = xmin - 240.0
    span_right = xmax + 260.0
    cols = 54
    ridge_palettes = (
        ("6b948e", "7da39b", "5e8783", "8cb0a7"),
        ("7d9eb0", "91b0c0", "6e8fa2", "a3bfcd"),
    )
    for layer in range(2):
        z_front = south_toe - (4.0 if layer == 0 else 56.0)
        depth = 40.0 if layer == 0 else 54.0
        base_h = 19.0 if layer == 0 else 33.0
        profiles: list[list[Vector]] = []
        for col in range(cols + 1):
            u = col / cols
            x = span_left + (span_right - span_left) * u
            taper = sin(pi * min(1.0, max(0.0, u))) ** 0.55
            curve_south = -22.0 * (2.0 * u - 1.0) ** 2
            serration = (
                8.5 * abs(sin(u * pi * 9.0 + layer * 1.2))
                + 5.0 * cos(u * pi * 19.0 + layer * 0.6)
                + rng.uniform(-2.6, 3.6)
            )
            peak_h = max(6.5, (base_h + serration) * taper)
            z0 = min(-176.5, z_front + curve_south + rng.uniform(-2.0, 1.6))
            z1 = z0 - depth * 0.35
            z2 = z0 - depth * 0.58
            z3 = z0 - depth
            profiles.append(
                [
                    Vector((x, -2.2, z0)),
                    Vector((x + rng.uniform(-1.6, 1.6), peak_h * 0.65, z1)),
                    Vector((x + rng.uniform(-2.0, 2.0), peak_h, z2)),
                    Vector((x, -2.4, z3)),
                ]
            )
        tones = ridge_palettes[layer]
        for col in range(cols):
            left_col = profiles[col]
            right_col = profiles[col + 1]
            for seg in range(3):
                base_dye = tones[(seg + col % 2) % 4]
                p.panel(
                    [left_col[seg], right_col[seg], left_col[seg + 1]],
                    (0, -0.42, 0),
                    tint(base_dye, rng.uniform(-0.05, 0.08)),
                    "Torn",
                    CORE,
                )
                p.panel(
                    [left_col[seg + 1], right_col[seg], right_col[seg + 1]],
                    (0, -0.42, 0),
                    tint(base_dye, rng.uniform(-0.09, 0.05)),
                    "Torn",
                    CORE,
                )

    # Boulevard trees along Chang'an South Road and perimeter verge copses.
    for step in range(4, int(rim.length), 14):
        pt = rim.buffer(6.4, join_style="mitre").boundary.interpolate(step)
        if (
            pt.y < zmin - 6.0
            or abs(pt.x - north_gate_x) < 8.5 and pt.y > zmax
            or abs(pt.x - south_gate_x) < 8.5 and pt.y < zmin
            or abs(pt.y - main_gate_z) < 9.5 and pt.x > xmax
            or plan.edge.distance(pt) < 4.5
        ):
            continue
        copse(
            p,
            pt.x,
            -1.14,
            pt.y,
            rng.uniform(4.6, 7.6),
            rng.choice(("629058", "7ea056", "94a852", "b89d4e")),
            rng,
        )


def make() -> None:
    """Generate the XisuYantaGardens Blender master and exported folio."""
    plan = Plan("XisuYanta")
    book = Book(plan.name + "Gardens")
    substrate(book, plan)
    crossing(book, plan)
    make_sports(book, plan)
    stele_pad = founding_stele(book, plan)
    pavilion_pad = silk_pavilion(book, plan)
    garden_pad = east_garden(book, plan)
    willow_pad = yanta_lake(book, plan)
    silk_pool(book, plan)
    # Exclude Chang'an South Road outer curb (removes Read_001 bench off asphalt) and gate apron.
    curb_clear = merge([sh.box(123.4, -90.0, 131.0, 90.0), sh.box(102.0, 0.5, 123.5, 15.5)])
    landmarks = merge([stele_pad, pavilion_pad, garden_pad, willow_pad, curb_clear])
    botany_pad = plantings(book, plan, landmarks)
    reserved = merge([landmarks, botany_pad])
    hem(book, plan)
    dress(book, plan, reserved)
    horizon(book, plan)
    book.save()
