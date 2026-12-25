"""Chang'an ceremonial plaza, World Globe, Dawn Garden, scholar stone and 3-layer Qinling skyline."""
from __future__ import annotations

from itertools import pairwise
from math import atan2, cos, degrees, hypot, pi, radians, sin, tau
from random import Random

# Load FOLDBOOK_DIECUT before other modules import Shapely inside Blender.
from campus_plan import GROUND, Plan, Plot, box_at, merge

import shapely as sh
from campus_border import hem
from campus_ground import crossing, stock, substrate
from campus_grove import dress, gazebo
from campus_margins import copse
from campus_sport import make_sports
from craft import CORE, CREAM, GOLD, KRAFT, NAVY, RED, SHADOW, TEAL, Book, Part, Vector, tint
from garden import CANOPY, tuft
from xisu_botany import plantings
from xisu_water import mingde_lake, mirror_pool

_GRANITE = "d8ccb9"
_GRANITE_DARK = "b5a58d"
_SLATE_BLUE = "3c647e"
_TERRACOTTA = "c65b46"
_PETAL_PALETTE = ("f4a3b4", "ffc2ce", "ffe5ea", "e8889e")


def _find_clear_spot(
    plan: Plan,
    site: Plot,
    body_radius: float,
    front_clear: float = 2.35,
    road_clear: float = .75,
    anchor: tuple[float, float] | None = None,
    extra_blocked: sh.Geometry | None = None,
) -> tuple[float, float]:
    """Keep landmark colliders clear of every site doorway, entry and road edge."""
    min_front_dist = body_radius + front_clear
    fronts = [sh.Point(*s.front) for s in plan.sites.values()]
    blocked = [
        plan.beds.buffer(body_radius + .75),
        plan.sport.buffer(body_radius + .55),
        plan.wet.buffer(body_radius + .65),
        plan.entry.buffer(body_radius + 3.2),
    ]
    if extra_blocked is not None and not extra_blocked.is_empty:
        blocked.append(extra_blocked.buffer(body_radius + .45))
    safe_land = plan.land.buffer(-(body_radius + .55)) - merge(blocked)
    sh.prepare(safe_land)

    def ok(x: float, z: float) -> bool:
        pt = sh.Point(x, z)
        if not sh.contains_xy(safe_land, x, z):
            return False
        if any(pt.distance(f) < min_front_dist for f in fronts):
            return False
        return all(
            line.distance(pt) >= width * .5 + body_radius + road_clear
            for line, width in zip(plan.sidewalks, plan.widths, strict=True)
        )

    ax, az = anchor if anchor is not None else (site.x, site.z)
    if ok(ax, az):
        return ax, az

    fx, fz = site.front
    away = atan2(az - fz, ax - fx) if hypot(ax - fx, az - fz) > .05 else .5 * pi
    for radius in (i * .5 for i in range(1, 33)):
        for step in range(36):
            delta = (step // 2 + 1) * (tau / 36) * (1 if step % 2 == 0 else -1) if step else 0.0
            angle = away + delta
            cx = ax + radius * cos(angle)
            cz = az + radius * sin(angle)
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
        reach = outer_r if j % 2 == 0 else outer_r * .68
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


def _octagonal_deck_blocks(
    book: Book,
    parent: Part,
    radius: float,
    y_base: float,
    height: float,
) -> None:
    """Emit four inscribed Deck rectangles matching an octagonal plinth footprint."""
    sides = 8
    alpha = tau / (2 * sides)
    for j in range(sides // 2):
        normal = (2 * j + 1) * alpha
        book.block(
            (0, y_base, 0),
            2 * radius * sin(alpha),
            2 * radius * cos(alpha),
            height,
            90 - degrees(normal),
            role="Deck",
            parent=parent,
        )


def _plaza_medallion(book: Book, plan: Plan, plaza: Plot) -> None:
    """Lay a flush geometric sunburst stone pavement medallion (y <= 0.037, no wall colliders)."""
    p = book.part("Stone_PlazaMedallion", (plaza.x, plan.floor(plaza.x, plaza.z) - GROUND, plaza.z))
    r_outer = 4.65

    # Subtle framing corner brackets outside the main sunburst disc, all <= 0.033.
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.slab((sx * 6.8, .0312, sz * 5.6), (3.4, .0014, .18), _GRANITE, "Kraft")
            p.slab((sx * 8.4, .0318, sz * 4.4), (.18, .0012, 2.2), _GRANITE, "Kraft")

    p.disc((0, .0322, 0), r_outer, .0018, "f3e7d4", "Kraft", 48, edge=CORE)
    p.ring((0, .0334, 0), r_outer - .12, .20, .0012, _SLATE_BLUE, "Card", 48)
    p.ring((0, .0338, 0), 3.26, .15, .0012, _TERRACOTTA, "Book", 48)
    p.ring((0, .0342, 0), 1.92, .11, .0012, KRAFT, "Kraft", 36)

    for j in range(16):
        a = tau * j / 16
        ca, sa = cos(a), sin(a)
        r_in = 1.02
        r_mid = 2.68 if j % 2 == 0 else 2.42
        r_tip = 4.26 if j % 2 == 0 else 3.74
        w = .32 if j % 2 == 0 else .24
        dye = GOLD if j % 2 == 0 else ("d98452" if j % 4 == 1 else _SLATE_BLUE)
        p.flat(
            [
                (ca * r_in, sa * r_in),
                (ca * r_mid - sa * w, sa * r_mid + ca * w),
                (ca * r_tip, sa * r_tip),
                (ca * r_mid + sa * w, sa * r_mid - ca * w),
            ],
            .0352,
            .0012,
            dye,
            "Card",
        )

    for tick in range(24):
        a = tau * tick / 24
        r0 = 3.98 if tick % 3 == 0 else 4.08
        r1 = 4.30
        w = .044 if tick % 3 == 0 else .024
        nx, nz = -sin(a) * w, cos(a) * w
        p.flat(
            [
                (r0 * cos(a) - nx, r0 * sin(a) - nz),
                (r1 * cos(a) - nx, r1 * sin(a) - nz),
                (r1 * cos(a) + nx, r1 * sin(a) + nz),
                (r0 * cos(a) + nx, r0 * sin(a) + nz),
            ],
            .0358,
            .0010,
            GOLD if tick % 3 == 0 else CREAM,
            "Card",
        )

    _compass_star(p, .0365, .0010, 1.32, .24, _TERRACOTTA, GOLD)
    p.disc((0, .0370, 0), .34, .0008, GOLD, "Gold", 20)


def _world_globe(book: Book, plan: Plan, x: float, z: float) -> sh.Geometry:
    """Build the Chang'an World-Window armillary globe landmark on a stepped granite plinth."""
    base_y = plan.floor(x, z)
    g = book.part("Sculpture_WorldGlobe", (x, base_y, z))

    # Three walkable stepped octagonal granite plinth tiers.
    tiers = (
        (2.12, 0.00, .14, _GRANITE_DARK, "Kraft", CORE),
        (1.68, .14, .14, _GRANITE, "Kraft", CREAM),
        (1.24, .28, .14, "efe4d0", "Card", GOLD),
    )
    for radius, y0, h, dye, mat, edge in tiers:
        g.disc((0, y0 + h, 0), radius, h, dye, mat, 8, edge=edge)
        _octagonal_deck_blocks(book, g, radius, y0, h)
    g.ring((0, .432, 0), 1.16, .085, .016, GOLD, "Gold", 8)

    # Fluted granite pedestal shaft with terracotta relief panels and golden corner ribs.
    g.rod((0, .42, 0), (0, 1.50, 0), .68, _GRANITE, "Kraft", 8, .52)
    for k in range(4):
        a = k * pi * .5
        ca, sa = cos(a), sin(a)
        g.local((ca * .58, .96, sa * .58), (0, degrees(atan2(ca, sa)), 0))
        g.slab((0, 0, 0), (.38, .76, .05), _TERRACOTTA, "Book", tint(_TERRACOTTA, -.18))
        # Crisp protruding brass border frame surrounding the terracotta relief tablet.
        for sx in (-1, 1):
            g.slab((sx * .195, 0, .022), (.024, .79, .026), GOLD, "Gold")
        for sy in (-1, 1):
            g.slab((0, sy * .385, .022), (.41, .024, .026), GOLD, "Gold")
        g.slab((0, 0, .034), (.26, .58, .02), _SLATE_BLUE, "Card", tint(_SLATE_BLUE, -.16))
        g.local()
        da = a + pi * .25
        g.rod(
            (.66 * cos(da), .44, .66 * sin(da)),
            (.52 * cos(da), 1.50, .52 * sin(da)),
            .048,
            GOLD,
            "Gold",
            6,
            .04,
        )
    g.disc((0, 1.58, 0), .72, .11, _GRANITE_DARK, "Kraft", 8, edge=GOLD)
    g.disc((0, 1.65, 0), .64, .055, GOLD, "Gold", 8)
    # Warm upward accent glow collar illuminating the armillary core.
    g.ring((0, 1.69, 0), .48, .14, .042, "ffe28a", "Lamplight", 12)

    cy = 3.12
    # Four curved brass cradle brackets rising from pedestal capital to horizon ring.
    for k in range(4):
        a = k * pi * .5 + pi * .25
        ca, sa = cos(a), sin(a)
        pts = [
            Vector((ca * .46, 1.58, sa * .46)),
            Vector((ca * .96, 1.98, sa * .96)),
            Vector((ca * 1.38, 2.54, sa * 1.38)),
            Vector((ca * 1.44, cy, sa * 1.44)),
        ]
        g.stroke(pts, .075, GOLD, "Gold")

    # Horizontal horizon armillary ring with cardinal compass studs and warm glow jewels.
    g.ring((0, cy + .032, 0), 1.50, .115, .064, GOLD, "Gold", 32, edge=SHADOW)
    for k in range(8):
        a = k * tau / 8
        rx, rz = 1.45 * cos(a), 1.45 * sin(a)
        g.disc((rx, cy + .075, rz), .082, .054, _TERRACOTTA if k % 2 else GOLD, "Gold", 8)
        if k % 2 == 0:
            g.rod((rx, cy + .08, rz), (rx, cy + .18, rz), .044, "ffdf83", "Lamplight", 6, .024)

    # Intersecting brass meridian and colure armillary rings.
    g.local((0, cy, 0), (0, 20, 90))
    g.ring((0, .026, 0), 1.39, .095, .052, GOLD, "Gold", 32)
    g.local((0, cy, 0), (0, 110, 90))
    g.ring((0, .024, 0), 1.32, .088, .048, "d8a43e", "Gold", 32)

    # Tilted ecliptic band, polar axis spindle, and faceted teal-and-ivory origami globe sphere.
    g.local((0, cy, 0), (23.5, 18, 0))
    g.ring((0, .028, 0), 1.43, .135, .056, GOLD, "Gold", 32, edge=CORE)
    for k in range(12):
        a = k * tau / 12
        g.disc((1.36 * cos(a), .046, 1.36 * sin(a)), .052, .026, CREAM if k % 2 else "ffe28a", "Lamplight" if k % 3 == 0 else "Card", 6)

    # Diagonal polar axis rod and golden compass-arrow finial.
    g.rod((0, -1.46, 0), (0, 1.78, 0), .044, GOLD, "Gold", 8, .034)
    g.rod((0, 1.76, 0), (0, 2.08, 0), .098, GOLD, "Gold", 6, .008)
    g.disc((0, 1.72, 0), .135, .042, CREAM, "Card", 8, edge=GOLD)
    g.disc((0, -1.44, 0), .095, .062, GOLD, "Gold", 8)

    # Faceted teal-and-ivory origami globe sphere at the center.
    r_globe = .85
    n_lon = 16
    n_lat = 8
    ocean_tones = (TEAL, "2d8a96", "3b9ca6", _SLATE_BLUE)
    land_tones = (CREAM, "f2e3c2", "e5c88a")

    def is_land(lat_i: int, lon_i: int) -> bool:
        if lat_i in (2, 3, 4) and lon_i in (1, 2, 3, 4, 5):
            return True
        if lat_i in (4, 5) and lon_i in (2, 3):
            return True
        if lat_i in (2, 3, 4, 5) and lon_i in (10, 11):
            return True
        if lat_i in (5, 6) and lon_i in (6, 7):
            return True
        return lat_i == 1 and lon_i in (3, 4, 11)

    rings: list[list[Vector]] = []
    for li in range(n_lat + 1):
        phi = pi * li / n_lat
        y_p = r_globe * cos(phi)
        r_ring = r_globe * sin(phi)
        rings.append(
            [
                Vector((r_ring * cos(tau * lj / n_lon), y_p, r_ring * sin(tau * lj / n_lon)))
                for lj in range(n_lon)
            ]
        )
    for li in range(n_lat):
        for lj in range(n_lon):
            jn = (lj + 1) % n_lon
            p00, p01 = rings[li][lj], rings[li][jn]
            p10, p11 = rings[li + 1][lj], rings[li + 1][jn]
            land = is_land(li, lj)
            dye_a = land_tones[(li + lj) % len(land_tones)] if land else ocean_tones[(li + lj) % len(ocean_tones)]
            dye_b = tint(dye_a, -.09, SHADOW)
            if li == 0:
                g.face([p00, p10, p11], dye_a, "Origami")
            elif li == n_lat - 1:
                g.face([p00, p10, p01], dye_b, "Origami")
            else:
                g.face([p00, p10, p11], dye_a, "Origami")
                g.face([p00, p11, p01], dye_b, "Origami")

    g.ring((0, .018, 0), r_globe + .035, .042, .036, GOLD, "Gold", 24)
    g.local()

    book.block((0, .42, 0), 1.48, 1.48, 4.45, role="Wall", parent=g)
    return sh.Point(x, z).buffer(2.55)


def _plaza_flagpole(book: Book, plan: Plan, x: float, z: float) -> sh.Geometry:
    """Build the ceremonial stepped stone flagpole dais and pleated crimson origami banner."""
    base_y = plan.floor(x, z)
    m = book.part("Post_PlazaFlag", (x, base_y, z))

    for i in range(3):
        w = 3.24 - i * .52
        dye = _GRANITE if i % 2 else _GRANITE_DARK
        m.slab((0, .07 + i * .14, 0), (w, .14, w), dye, "Kraft", tint(dye, -.16))
        book.block((0, i * .14, 0), w, w, .14, role="Deck", parent=m)
    m.slab((0, .432, 0), (1.92, .024, 1.92), "efe4d0", "Card", GOLD)

    # Four subtle bronze corner finials on the upper dais ledge.
    for sx in (-1, 1):
        for sz in (-1, 1):
            cx, cz = sx * .88, sz * .88
            m.rod((cx, .43, cz), (cx, .62, cz), .068, _GRANITE_DARK, "Kraft", 6, .054)
            m.disc((cx, .64, cz), .062, .034, GOLD, "Gold", 6)

    # Tapered navy-and-gold flagpole mast with granite base collar and finial.
    m.rod((0, .43, 0), (0, .92, 0), .34, _GRANITE_DARK, "Kraft", 8, .22)
    m.disc((0, .95, 0), .24, .055, GOLD, "Gold", 8)
    m.rod((0, .96, 0), (0, 12.65, 0), .094, NAVY, "Kraft", 10, .052)
    for collar_y in (4.2, 8.6, 12.48):
        m.disc((0, collar_y, 0), .105, .062, GOLD, "Gold", 10)
    m.disc((0, 12.76, 0), .138, .175, GOLD, "Gold", 10)
    m.rod((0, 12.84, 0), (0, 13.12, 0), .062, GOLD, "Gold", 8, .008)
    book.block((0, .42, 0), .74, .74, 12.4, role="Wall", parent=m)

    # Billowing pleated crimson origami banner with crisp gold hoist cord and tassels.
    folds = [(0.0, 0.0), (.85, .12), (1.42, .26), (1.96, .14), (2.46, -.12), (2.86, -.20)]
    for (a, lo), (b, hi) in pairwise(folds):
        y_drop_a = .082 * a
        y_drop_b = .082 * b
        m.panel(
            [
                (a + .07, 10.52 - y_drop_a, lo),
                (b + .07, 10.52 - y_drop_b, hi),
                (b + .07, 12.42 - y_drop_b, hi),
                (a + .07, 12.42 - y_drop_a, lo),
            ],
            (0, 0, .026),
            tint(RED, abs(hi) * .28),
            "Origami",
            GOLD,
        )
    # Crisp golden vertical hoist trim and decorative twin gold tassels.
    m.rod((.09, 10.48, .013), (.09, 12.46, .013), .024, GOLD, "Gold", 6)
    m.rod((.09, 10.18, .013), (.09, 10.48, .013), .016, GOLD, "Gold", 5)
    m.rod((.09, 9.98, .013), (.09, 10.18, .013), .042, GOLD, "Gold", 6, .018)

    return sh.Point(x, z).buffer(2.35)


def ceremonial_plaza(book: Book, plan: Plan) -> sh.Geometry:
    """Build the sunburst stone medallion, World-Window globe sculpture and plaza flagpole."""
    plaza = plan.sites["Plaza"]
    _plaza_medallion(book, plan, plaza)

    gx, gz = _find_clear_spot(
        plan,
        plaza,
        body_radius=2.25,
        front_clear=3.0,
        road_clear=1.2,
        anchor=(89.0, 4.3),
    )
    globe_res = _world_globe(book, plan, gx, gz)

    fx, fz = _find_clear_spot(
        plan,
        plaza,
        body_radius=1.75,
        front_clear=3.0,
        road_clear=1.2,
        anchor=(79.5, 22.0),
        extra_blocked=globe_res,
    )
    flag_res = _plaza_flagpole(book, plan, fx, fz)

    print(
        plan.name,
        "plaza_globe",
        (round(gx, 2), round(gz, 2)),
        "plaza_flag",
        (round(fx, 2), round(fz, 2)),
    )
    return merge([globe_res, flag_res])


def _stone_lantern(p: Part) -> None:
    """Fold a miniature Guanzhong garden stone lantern with warm glowing Lamplight core."""
    # Hexagonal stepped granite lotus base.
    p.disc((0, .09, 0), .34, .09, _GRANITE_DARK, "Kraft", 6, edge=CORE)
    p.disc((0, .19, 0), .27, .10, _GRANITE, "Kraft", 6, edge=CREAM)
    p.rod((0, .20, 0), (0, 1.02, 0), .135, _GRANITE, "Kraft", 6, .108)
    p.disc((0, .62, 0), .155, .048, _GRANITE_DARK, "Kraft", 6)
    p.disc((0, 1.08, 0), .28, .085, _GRANITE_DARK, "Kraft", 6, edge=CREAM)
    p.disc((0, 1.155, 0), .24, .035, _GRANITE, "Card", 6)

    # Glowing amber Lamplight firebox framed by six slender stone lattice posts.
    p.rod((0, 1.16, 0), (0, 1.52, 0), .138, "ffdf83", "Lamplight", 6, .148)
    for k in range(6):
        a = k * tau / 6
        px, pz = .21 * cos(a), .21 * sin(a)
        p.rod((px, 1.16, pz), (px, 1.54, pz), .028, _GRANITE_DARK, "Kraft", 5)

    # Curved upturned hexagonal Guanzhong pagoda stone roof cap and finial jewel.
    eave_r = .38
    peak_y = 1.84
    base_y = 1.53
    for k in range(6):
        a0 = k * tau / 6
        a1 = (k + 1) * tau / 6
        amid = (a0 + a1) * .5
        shade = "6c777c" if k % 2 == 0 else "7c878b"
        eave = [
            (eave_r * cos(a0), base_y + .045, eave_r * sin(a0)),
            (eave_r * .92 * cos(amid), base_y - .01, eave_r * .92 * sin(amid)),
            (eave_r * cos(a1), base_y + .045, eave_r * sin(a1)),
        ]
        ridge = [
            (.08 * cos(a0), peak_y, .08 * sin(a0)),
            (.08 * cos(amid), peak_y, .08 * sin(amid)),
            (.08 * cos(a1), peak_y, .08 * sin(a1)),
        ]
        p.band(eave, ridge, (0, -.045, 0), shade, "Kraft", "535d61", _GRANITE_DARK)
        p.beam(eave[0], ridge[0], .034, _GRANITE, "Kraft")
        p.disc(eave[0], .028, .022, GOLD, "Gold", 6)
    p.disc((0, 1.87, 0), .105, .042, _GRANITE, "Card", 6)
    p.rod((0, 1.88, 0), (0, 1.99, 0), .058, GOLD, "Gold", 6, .012)


def _scholar_rock(p: Part, seed: int) -> None:
    """Fold a craggy multi-faceted Guanzhong origami scholar rock with moss tuft base."""
    rng = Random(7210 + seed)
    tones = ("cfc6b7", "b8ae9d", "dfd7c8", "9f9687")
    h = rng.uniform(1.05, 1.55)
    profile = [
        (-.48, .02),
        (-.56, h * .34),
        (-.36, h * .76),
        (-.08, h),
        (.24, h * .92),
        (.52, h * .58),
        (.44, .02),
    ]
    p.cut(profile, -.24, .48, tones[0], "Kraft", tones[3], tones[1])
    spur = [
        (-.28, .02),
        (-.34, h * .46),
        (.05, h * .72),
        (.36, h * .44),
        (.28, .02),
    ]
    p.cut(spur, .24, .16, tones[2], "Torn", tones[1])
    p.cut(spur, -.38, .14, tones[1], "Torn", tones[3])
    tuft(p, (-.36, -.02, .22), .30, CANOPY, seed * 3 + 1, 5)
    tuft(p, (.34, -.02, -.20), .28, CANOPY, seed * 3 + 2, 5)


def dawn_garden(book: Book, plan: Plan) -> sh.Geometry:
    """Place the Dawn Pavilion flanked by 4 Guanzhong stone lanterns and sculpted scholar rocks."""
    site = plan.sites["DawnGarden"]
    # Gazebo pillars sit at 5.8 * 0.42 = 2.436m (outer edge ~2.63m), step at 2.88m.
    gx, gz = _find_clear_spot(plan, site, body_radius=2.88, front_clear=2.32, road_clear=.45)
    gazebo(book, plan, "Read_DawnPavilion", gx, gz, 5.8, 6, 2)
    pavilion_pad = sh.Point(gx, gz).buffer(3.65)
    reserved: list[sh.Geometry] = [pavilion_pad]

    fronts = [sh.Point(*s.front) for s in plan.sites.values()]

    def spot_ok(x: float, z: float, r: float, blocked: list[sh.Geometry]) -> bool:
        pt = sh.Point(x, z)
        if not plan.land.buffer(-(r + .5)).contains(pt):
            return False
        if plan.beds.distance(pt) < r + 1.2 or plan.wet.distance(pt) < r + 1.0 or plan.sport.distance(pt) < r + 1.2:
            return False
        if plan.entry.distance(pt) < 5.0:
            return False
        if any(pt.distance(f) < r + 2.8 for f in fronts):
            return False
        if any(line.distance(pt) < w * .5 + r + .95 for line, w in zip(plan.sidewalks, plan.widths, strict=True)):
            return False
        return all(pt.distance(prev) >= r + .45 for prev in blocked)

    # Four miniature Guanzhong garden stone lanterns framing the hexagonal pavilion.
    lantern_anchors = (
        (gx - 4.7, gz - 1.2),
        (gx + 4.7, gz - 1.2),
        (gx - 3.6, gz + 3.6),
        (gx + 3.6, gz + 3.6),
    )
    master_lantern: Part | None = None
    lantern_count = 0
    for lx, lz in lantern_anchors:
        if not spot_ok(lx, lz, .45, reserved):
            continue
        name = f"Post_StoneLantern{lantern_count}"
        pos = (lx, plan.floor(lx, lz), lz)
        if master_lantern is None:
            lantern = book.part(name, pos)
            _stone_lantern(lantern)
            master_lantern = lantern
        else:
            lantern = book.link(master_lantern, name, pos)
        book.block((0, 0, 0), .54, .54, 1.98, role="Wall", parent=lantern)
        reserved.append(sh.Point(lx, lz).buffer(.75))
        lantern_count += 1

    # Four sculpted Guanzhong origami scholar rocks nestled beside the Dawn Garden bamboo backdrop.
    rock_anchors = (
        (gx - 6.0, gz + 2.2, 22.0),
        (gx + 5.2, gz + 2.2, -28.0),
        (gx - 2.2, gz + 6.4, 14.0),
        (gx + 2.4, gz + 6.2, -18.0),
    )
    rock_count = 0
    for rx, rz, ryaw in rock_anchors:
        if not spot_ok(rx, rz, .72, reserved):
            continue
        rock = book.part(f"Stone_DawnRock{rock_count}", (rx, plan.floor(rx, rz), rz), (0.0, ryaw, 0.0))
        _scholar_rock(rock, rock_count)
        book.block((0, 0, 0), 1.15, .86, 1.45, role="Wall", parent=rock)
        reserved.append(sh.Point(rx, rz).buffer(1.05))
        rock_count += 1

    print(plan.name, "dawn_lanterns", lantern_count, "dawn_rocks", rock_count)
    return merge(reserved)


def motto_stone(book: Book, plan: Plan) -> sh.Geometry:
    """Fold a Chang'an granite & warm kraft scholar stone plus a flat compass-rose inlay."""
    site = plan.sites["MottoStone"]
    mx, mz = _find_clear_spot(plan, site, body_radius=1.58, front_clear=2.32, road_clear=.85)
    fx, fz = site.front
    yaw = degrees(atan2(fx - mx, fz - mz)) if hypot(fx - mx, fz - mz) > .1 else site.angle
    base_y = plan.floor(mx, mz)

    stone = book.part("Stone_Motto", (mx, base_y, mz), (0.0, yaw, 0.0))
    stone.slab((0, .085, 0), (2.64, .17, 1.52), _GRANITE_DARK, "Kraft", "8d806e")
    stone.slab((0, .235, 0), (2.28, .13, 1.24), _GRANITE, "Kraft", "b7a995")
    stone.slab((0, .318, 0), (1.98, .036, .98), KRAFT, "Kraft", GOLD)

    front_profile = [
        (-1.04, .32),
        (-1.12, .94),
        (-.88, 1.56),
        (-.32, 1.88),
        (.36, 1.94),
        (.92, 1.66),
        (1.08, 1.06),
        (.98, .32),
    ]
    stone.cut(front_profile, -.31, .62, "e6dac5", "Kraft", _GRANITE_DARK, "d1c2aa")
    ridge_cap = [
        (-.84, .42),
        (-.91, 1.02),
        (-.64, 1.48),
        (-.12, 1.74),
        (.44, 1.78),
        (.82, 1.46),
        (.88, .88),
        (.76, .42),
    ]
    for z_face, thickness in ((.31, .055), (-.365, .055)):
        stone.cut(ridge_cap, z_face, thickness, "f2e8d6", "Card", CORE)

    for face_sign in (-1, 1):
        zf = face_sign * .372
        for col, bar_h in enumerate((1.16, 1.28, 1.24, 1.12)):
            bx = -.54 + col * .36
            stone.slab((bx, .98, zf), (.14, bar_h * .62, .026), _TERRACOTTA, "Book", tint(_TERRACOTTA, -.16))
            stone.slab((bx, .98 + bar_h * .35, zf), (.18, .048, .032), GOLD, "Gold")
        for k in range(4):
            ang = k * pi * .5
            dx, dy = .16 * cos(ang), .16 * sin(ang)
            stone.beam((.72, .68, zf), (.72 + dx, .68 + dy, zf), .036, GOLD, "Gold")

    book.block((0, 0, 0), 2.68, 1.56, 1.96, role="Wall", parent=stone)

    # Place a low compass-rose inlay (y <= 0.038, zero wall colliders) framing the approach.
    inlay_dist = min(2.45, max(1.85, hypot(fx - mx, fz - mz) * .55))
    ux = (fx - mx) / max(.01, hypot(fx - mx, fz - mz))
    uz = (fz - mz) / max(.01, hypot(fx - mx, fz - mz))
    ix, iz = mx + ux * inlay_dist, mz + uz * inlay_dist
    if not plan.land.buffer(-1.8).contains(sh.Point(ix, iz)) or plan.beds.distance(sh.Point(ix, iz)) < 1.6:
        ix, iz = site.x, site.z
    inlay = book.part("Stone_MottoCompass", (ix, plan.floor(ix, iz) - GROUND, iz))
    inlay.disc((0, .0325, 0), 1.56, .003, "efe2cb", "Kraft", 32, edge=CORE)
    inlay.ring((0, .0345, 0), 1.44, .11, .002, _SLATE_BLUE, "Card", 32)
    inlay.ring((0, .035, 0), 1.02, .075, .002, KRAFT, "Kraft", 32)
    _compass_star(inlay, .0372, .002, 1.28, .22, _TERRACOTTA, GOLD)
    inlay.disc((0, .038, 0), .18, .0015, GOLD, "Gold", 16)

    return merge([box_at(mx, mz, 3.1, 2.0, yaw), sh.Point(ix, iz).buffer(1.8)])


def cherry_plaza(book: Book, plan: Plan) -> sh.Geometry:
    """Lay a flat five-petal cherry blossom and compass paper medallion (y <= 0.038)."""
    site = plan.sites["CherryPlaza"]
    max_clear = min(
        plan.land.boundary.distance(sh.Point(site.x, site.z)) - .6,
        plan.beds.distance(sh.Point(site.x, site.z)) - .5,
    )
    radius = min(4.6, max(2.4, min(max_clear, min(site.w, site.d) * .45)))
    p = book.part("Stone_CherryPlaza", (site.x, plan.floor(site.x, site.z) - GROUND, site.z))

    p.disc((0, .032, 0), radius, .0025, "f7ede0", "Kraft", 40, edge=CORE)
    p.ring((0, .0338, 0), radius - .14, .16, .0018, _SLATE_BLUE, "Card", 40)
    p.ring((0, .0342, 0), radius * .68, .11, .0018, _TERRACOTTA, "Book", 40)

    for tick in range(20):
        a = tick * tau / 20
        r0 = radius - (.46 if tick % 5 == 0 else .34)
        r1 = radius - .17
        w = .045 if tick % 5 == 0 else .024
        n_x, n_z = -sin(a) * w, cos(a) * w
        p.flat(
            [
                (r0 * cos(a) - n_x, r0 * sin(a) - n_z),
                (r1 * cos(a) - n_x, r1 * sin(a) - n_z),
                (r1 * cos(a) + n_x, r1 * sin(a) + n_z),
                (r0 * cos(a) + n_x, r0 * sin(a) + n_z),
            ],
            .0352,
            .0015,
            GOLD if tick % 5 == 0 else CREAM,
            "Card",
        )

    for k in range(5):
        a = k * tau / 5 - .5 * pi
        petal_len = radius * .79
        cleft_len = radius * .67
        petal_outline = [
            (.22 * cos(a), .22 * sin(a)),
            (petal_len * .46 * cos(a - .36), petal_len * .46 * sin(a - .36)),
            (petal_len * .84 * cos(a - .23), petal_len * .84 * sin(a - .23)),
            (petal_len * cos(a - .085), petal_len * sin(a - .085)),
            (cleft_len * cos(a), cleft_len * sin(a)),
            (petal_len * cos(a + .085), petal_len * sin(a + .085)),
            (petal_len * .84 * cos(a + .23), petal_len * .84 * sin(a + .23)),
            (petal_len * .46 * cos(a + .36), petal_len * .46 * sin(a + .36)),
        ]
        p.flat(petal_outline, .0365, .002, _PETAL_PALETTE[k % 4], "Washi", "e07a93")

        spur_a = a + pi / 5
        spur_r = radius * .58
        p.flat(
            [
                (.24 * cos(spur_a), .24 * sin(spur_a)),
                (.42 * cos(spur_a - .16), .42 * sin(spur_a - .16)),
                (spur_r * cos(spur_a), spur_r * sin(spur_a)),
                (.42 * cos(spur_a + .16), .42 * sin(spur_a + .16)),
            ],
            .0368,
            .0018,
            GOLD,
            "Gold",
        )

    _compass_star(p, .0376, .0016, radius * .32, radius * .09, _TERRACOTTA, _SLATE_BLUE)
    p.ring((0, .0379, 0), radius * .22, .055, .0014, GOLD, "Gold", 20)
    p.disc((0, .038, 0), .21, .0014, CREAM, "Card", 16, edge=GOLD)
    return sh.Point(site.x, site.z).buffer(radius + .75)


def _window_band(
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
    win_h: float = 1.22,
    wrap_sides: bool = True,
) -> None:
    """Place clean recessed window bands with NO mismatched edge override on vertical glass."""
    hw, hd = width * .5, depth * .5
    bays = max(2, min(6, int(width / 2.7)))
    y = start_y
    floor_idx = 0
    while y < height - 0.85:
        lit_band = (floor_idx + index) % 4 == 0
        for k in range(bays):
            dx = width * ((k + .5) / bays - .5)
            win_w = width * .68 / bays
            is_lit = lit_band or ((floor_idx * 5 + k + index) % lit_mod == 0)
            wdye = "ffe08a" if is_lit else glass_dye
            wmat = "Lamplight" if is_lit else "Kraft"
            p.slab((dx, y, -(hd + .045)), (win_w, win_h, .07), wdye, wmat)
            p.slab((dx, y, -(hd + .09)), (.075, win_h, .036), mullion_dye, "Card")
            if k % 2 == 0:
                p.slab((dx, y, (hd + .045)), (win_w, win_h, .07), "ffe08a" if (k + floor_idx) % 4 == 0 else glass_dye, "Lamplight" if (k + floor_idx) % 4 == 0 else "Kraft")
        p.slab((0, y - win_h * .5 - .07, -(hd + .12)), (width - .22, .10, .24), sill_dye, "Card")
        if wrap_sides and depth >= 6.0:
            sbays = 2 if depth < 9.5 else 3
            for sx in (-1, 1):
                for sk in range(sbays):
                    dz = depth * ((sk + .5) / sbays - .5)
                    slit = (floor_idx + sk + index + (1 if sx > 0 else 0)) % (lit_mod + 1) == 0
                    p.slab((sx * (hw + .04), y, dz), (.07, win_h * .92, depth * .58 / sbays), "ffe08a" if slit else glass_dye, "Lamplight" if slit else "Kraft")
        y += step_y
        floor_idx += 1


def _town_block(
    p: Part,
    x: float,
    z: float,
    yaw: float,
    width: float,
    depth: float,
    height: float,
    dye: str,
    archetype: str,
    index: int,
    rng: Random,
) -> None:
    """Fold varied Chang'an University Town archetypes: courtyard, glass tower, pitched apt, low wing."""
    p.local((x, -1.38, z), (0, yaw, 0))
    hw = width * .5
    hd = depth * .5

    if archetype == "glass_tower":
        # Modern blue-teal University Town glass tower with silver spandrels and glowing crown penthouse.
        podium_h = min(4.6, height * .26)
        pod_dye = "cbd2d6" if index % 2 else "d7cdc0"
        p.slab((0, podium_h * .5, 0), (width + 1.4, podium_h, depth + 1.2), pod_dye, "Card", tint(pod_dye, -.12))
        p.slab((0, podium_h + .14, 0), (width + 1.7, .28, depth + 1.5), "e8eef0", "Card")
        glass_body = ("336076", "3c6d84", "2c556a")[index % 3]
        p.slab((0, podium_h + (height - podium_h) * .5, 0), (width, height - podium_h, depth), glass_body, "Card", tint(glass_body, -.10))
        # Crisp white/silver curtain-wall horizontal spandrel bands & vertical mullions.
        y = podium_h + 2.4
        f_i = 0
        while y < height - 1.0:
            p.slab((0, y, 0), (width + .18, .24, depth + .18), "dce5ea", "Card")
            if (f_i + index) % 3 == 0:
                p.slab((0, y - 1.15, -(hd + .06)), (width * .42, 1.12, .06), "ffdf8a", "Lamplight")
            if (f_i * 2 + index) % 4 == 1:
                p.slab((width * .20, y - 1.15, -(hd + .06)), (width * .24, 1.12, .06), "ffdf8a", "Lamplight")
            y += 3.0
            f_i += 1
        mullions = max(3, int(width / 2.2))
        for mk in range(mullions + 1):
            mx = -hw + mk * (width / mullions)
            p.slab((mx, podium_h + (height - podium_h) * .5, -(hd + .08)), (.12, height - podium_h, .10), "d3dfe5", "Card")
            p.slab((mx, podium_h + (height - podium_h) * .5, hd + .08), (.12, height - podium_h, .10), "c2d1da", "Card")
        # Stepped rooftop mechanical penthouse with subtle warm crown clerestory strip.
        p.slab((0, height + .22, 0), (width + .38, .44, depth + .38), "e5ecef", "Card")
        pw, pd = width * .56, depth * .58
        p.slab((0, height + 1.32, 0), (pw, 1.85, pd), "d2dde3", "Card", "a8b8c2")
        p.slab((0, height + 1.98, 0), (pw + .12, .26, pd + .12), "ffe293", "Lamplight")
        p.slab((0, height + 2.38, 0), (pw + .42, .30, pd + .42), "39596b", "Card")
        p.local()
        return

    if archetype == "courtyard":
        # Stepped mid-rise courtyard block with setback upper terrace & rooftop greenery.
        p.slab((0, height * .5, 0), (width, height, depth), dye, "Torn", tint(dye, -.08))
        p.slab((0, height + .18, 0), (width + .30, .36, depth + .30), CREAM, "Card", "bfb4a2")
        _window_band(p, width, depth, height, index, "48687a", CREAM, tint(dye, .20), lit_mod=5)
        # Side L-wing offset for authentic courtyard massing.
        wing_side = 1 if index % 2 else -1
        wing_h = height * rng.uniform(.62, .78)
        ww, wd = width * .36, depth * .62
        p.slab((wing_side * (hw + ww * .42), wing_h * .5, hd * .22), (ww, wing_h, wd), tint(dye, -.06), "Torn", tint(dye, -.14))
        p.slab((wing_side * (hw + ww * .42), wing_h + .16, hd * .22), (ww + .24, .32, wd + .24), CREAM, "Card")
        # Setback upper floor & skylight box + miniature rooftop terrace garden patches.
        uw, ud = width * .62, depth * .64
        uh = rng.uniform(2.6, 4.2)
        p.slab((-wing_side * width * .12, height + uh * .5, .25), (uw, uh, ud), tint(dye, .10), "Card", tint(dye, -.04))
        p.slab((-wing_side * width * .12, height + uh + .16, .25), (uw + .26, .32, ud + .26), CREAM, "Card")
        p.slab((-wing_side * width * .12, height + uh + .48, .25), (uw * .56, .34, ud * .44), "8db9ca", "Card")
        p.slab((wing_side * width * .28, height + .42, -.25), (width * .28, .20, depth * .58), "5b8c52", "Leaf")
        p.local()
        return

    if archetype == "pavilion_low":
        # Low neighbourhood commercial/amenity strip with shopfront awning and clerestory band.
        lh = min(7.2, height)
        p.slab((0, lh * .5, 0), (width, lh, depth), dye, "Torn", tint(dye, -.08))
        p.slab((0, lh + .18, 0), (width + .38, .34, depth + .38), "dfd4c2", "Card")
        _window_band(p, width, depth, lh, index, "4c6f82", CREAM, tint(dye, .18), lit_mod=4, start_y=1.9, step_y=2.8, win_h=1.35)
        shade = ("537881", "a45642", "578876", "c38443")[index % 4]
        p.panel(
            [(-hw * .92, 3.05, -hd - .02), (hw * .92, 3.05, -hd - .02), (hw * .92, 2.72, -hd - 1.38), (-hw * .92, 2.72, -hd - 1.38)],
            (0, -.12, 0),
            shade,
            "Kraft",
            CREAM,
        )
        # Subtle clerestory skylight monitor on flat terrace roof.
        p.slab((0, lh + .62, 0), (width * .56, .62, depth * .36), "e8eef0", "Card")
        p.slab((0, lh + .96, 0), (width * .62, .12, depth * .44), "486878", "Card")
        p.local()
        return

    # Default "apartment": pitched-roof University Town residential block with dormer & clean windows.
    p.slab((0, height * .5, 0), (width, height, depth), dye, "Torn", tint(dye, -.07))
    p.slab((0, height + .18, 0), (width + .32, .36, depth + .32), CREAM, "Card", "bfb4a2")
    roof_tone = ("6b5a4d", "8c4f41", "445f70", "7a5646")[index % 4]
    roof_h = rng.uniform(1.45, 2.05)
    for sign in (-1, 1):
        p.panel(
            [(-hw + .85, height + roof_h, 0.0), (hw - .85, height + roof_h, 0.0), (hw + .12, height + .38, (hd + .12) * sign), (-hw - .12, height + .38, (hd + .12) * sign)],
            (0, -.11, 0),
            roof_tone,
            "Kraft",
            tint(roof_tone, -.18),
        )
        p.panel(
            [((hw + .12) * sign, height + .38, hd + .12), ((hw - .85) * sign, height + roof_h, 0.0), ((hw + .12) * sign, height + .38, -(hd + .12))],
            (-.11 * sign, 0, 0),
            tint(roof_tone, -.09),
            "Kraft",
            tint(roof_tone, -.20),
        )
    p.slab((0, height + roof_h + .06, 0), (max(1.2, width - 1.5), .12, .18), "d6ccb8", "Card")
    # Small roof dormer or angled solar water-heater strip on pitched roof face.
    if index % 2 == 0:
        for dx in (-width * .22, width * .22):
            p.slab((dx, height + .95, -hd * .42), (1.35, .82, 1.15), tint(dye, .12), "Card")
            p.slab((dx, height + 1.40, -hd * .42), (1.52, .12, 1.32), tint(roof_tone, -.12), "Card")
            p.slab((dx, height + .92, -hd * .42 - .60), (.78, .50, .06), "ffe08a" if index % 4 == 0 else "4a697a", "Lamplight" if index % 4 == 0 else "Kraft")
    else:
        p.slab((0, height + roof_h * .64, -hd * .36), (width * .42, .10, 1.15), "2d4c63", "Card")

    _window_band(p, width, depth, height, index, "4c6b7c", CREAM, tint(dye, .22), lit_mod=5)
    shade = ("537881", "a45642", "578876", "c38443")[index % 4]
    p.panel(
        [(-hw * .86, 3.18, -hd - .02), (hw * .86, 3.18, -hd - .02), (hw * .86, 2.84, -hd - 1.25), (-hw * .86, 2.84, -hd - 1.25)],
        (0, -.14, 0),
        shade,
        "Kraft",
        CREAM,
    )
    p.local()


def horizon(book: Book, plan: Plan) -> None:
    """Fold 3-layer Qinling / Zhongnan origami ranges and Chang'an University Town margins."""
    p = book.part("DistantFold")
    rng = Random(710119)
    xmin, zmin, xmax, zmax = plan.edge.bounds
    cx = (xmin + xmax) * .5
    cz = (zmin + zmax) * .5

    # Elliptical Guanzhong plain tucked strictly inside the 360-degree mountain skirt (zero slab corners!).
    p.disc((cx, -1.40, cz), 420.0, 0.64, "a7bd82", "Card", 64, depth=382.0)
    rim = plan.edge.buffer(.22, join_style="mitre")
    apron = (rim.buffer(11.5, quad_segs=6) - rim) & sh.box(xmin - 40, zmin - 40, xmax + 40, zmax + 40)
    stock(p, apron, lambda *_: -1.08, "96b472", "Origami")
    stock(p, apron.boundary.buffer(.14, quad_segs=2) & apron, lambda *_: -1.02, "e5c68a", "Kraft")

    east_road_x = xmax + 9.5
    p.slab((east_road_x, -1.24, cz), (8.4, .12, (zmax - zmin) + 190), "818e96", "Kraft", "5e6a72")
    for dash_z in range(int(zmin) - 70, int(zmax) + 75, 6):
        p.slab((east_road_x, -1.16, dash_z), (.15, .014, 2.5), CREAM)

    south_road_z = min(zmin - 14.0, -134.0)
    p.slab((cx, -1.24, south_road_z), ((xmax - xmin) + 260, .12, 8.0), "818e96", "Kraft", "5e6a72")
    for dash_x in range(int(xmin) - 105, int(xmax) + 110, 6):
        p.slab((dash_x, -1.16, south_road_z), (2.5, .014, .15), CREAM)

    # Patchwork Guanzhong foothill fields between the south road and the Qinling toe.
    south_toe = min(-178.0, zmin - 58.0)
    foothill_strip = sh.box(xmin - 195, south_toe + 2.0, xmax + 195, south_road_z - 5.5) - rim.buffer(12.0)
    seeds = sh.MultiPoint(
        [(rng.uniform(xmin - 190, xmax + 190), rng.uniform(south_toe + 3.0, south_road_z - 6.0)) for _ in range(76)]
    )
    field_tones = ("b8c97e", "9cb976", "c4bf74", "8fae6c", "c8c182", "97b47c")
    for idx, cell in enumerate(sh.get_parts(sh.voronoi_polygons(seeds))):
        patch = (cell & foothill_strip).buffer(-.35, join_style="mitre")
        if not patch.is_empty:
            stock(p, patch, lambda *_, k=idx: -1.46 + .012 * (k % 8), rng.choice(field_tones), "Origami")

    # 3 deeply layered faceted origami Qinling / Zhongnan ranges strictly to the south (z < -176.5).
    south_axis_x = plan.sites["SouthGate"].x if "SouthGate" in plan.sites else -22.0
    cols = 68
    range_specs = (
        # Layer 0: Emerald-jade foothills
        (
            south_toe - 3.0,
            38.0,
            20.0,
            xmin - 245.0,
            xmax + 245.0,
            ("4a8470", "5a957e", "3d7162", "6ea388"),
            False,
        ),
        # Layer 1: Misty slate-blue mid-peaks
        (
            south_toe - 46.0,
            52.0,
            37.0,
            xmin - 285.0,
            xmax + 285.0,
            ("567f96", "6a93a9", "486e85", "7fa6b8"),
            False,
        ),
        # Layer 2: High snow-dusted distant Zhongnan skyline
        (
            south_toe - 104.0,
            68.0,
            56.0,
            xmin - 335.0,
            xmax + 335.0,
            ("7394ad", "86a6bd", "63839c", "9ab7ca"),
            True,
        ),
    )

    for layer, (z_front, depth, base_h, span_left, span_right, tones, snow_cap) in enumerate(range_specs):
        profiles: list[list[Vector]] = []
        for col in range(cols + 1):
            u = col / cols
            x = span_left + (span_right - span_left) * u
            taper = sin(pi * min(1.0, max(0.0, u))) ** .52
            curve_south = -(24.0 + 10.0 * layer) * (2.0 * u - 1.0) ** 2
            focus_peak = (13.0 + 5.5 * layer) * max(0.0, 1.0 - abs(x - south_axis_x) / (96.0 + 28.0 * layer))
            serration = (
                (9.8 + 3.0 * layer) * abs(sin(u * pi * (11.0 + 2.0 * layer) + layer * 1.15))
                + (5.8 + 1.8 * layer) * cos(u * pi * (23.0 - 2.0 * layer) + layer * .7)
                + rng.uniform(-3.0, 4.5)
            )
            peak_h = max(8.5, (base_h + serration + focus_peak) * taper)
            z0 = min(-176.8, z_front + curve_south + rng.uniform(-2.2, 1.8))
            z1 = z0 - depth * .34
            z2 = z0 - depth * .58
            z3 = z0 - depth
            profiles.append(
                [
                    Vector((x, -2.2, z0)),
                    Vector((x + rng.uniform(-1.8, 1.8), peak_h * .68, z1)),
                    Vector((x + rng.uniform(-2.4, 2.4), peak_h, z2)),
                    Vector((x, -2.5, z3)),
                ]
            )
        for col in range(cols):
            left_col = profiles[col]
            right_col = profiles[col + 1]
            ridge_peak = max(left_col[2].y, right_col[2].y)
            for seg in range(3):
                base_dye = tones[(seg + col % 2) % 4]
                mat = "Torn"
                if snow_cap and seg in (1, 2) and ridge_peak > 44.0:
                    snow_blend = .72 if seg == 1 and ridge_peak > 58.0 else .48
                    base_dye = tint(base_dye, snow_blend, "f4f9fc")
                    mat = "Snow" if seg == 1 and ridge_peak > 56.0 else "Torn"
                elif layer == 1 and seg == 1 and ridge_peak > 46.0:
                    base_dye = tint(base_dye, .26, "dce8ee")
                p.panel(
                    [left_col[seg], right_col[seg], left_col[seg + 1]],
                    (0, -.48, 0),
                    tint(base_dye, rng.uniform(-.05, .08)),
                    mat,
                    CORE,
                )
                p.panel(
                    [left_col[seg + 1], right_col[seg], right_col[seg + 1]],
                    (0, -.48, 0),
                    tint(base_dye, rng.uniform(-.10, .05)),
                    mat,
                    CORE,
                )

    # Subtle translucent origami cloud-mist bands floating between the three Qinling ranges.
    for band_idx, (mist_z, mist_y, mist_span) in enumerate(((-216.0, 12.5, 420.0), (-272.0, 24.0, 500.0))):
        for k in range(7):
            mx = cx + (k - 3) * (mist_span / 6.5) + rng.uniform(-14.0, 14.0)
            mz = mist_z + rng.uniform(-5.5, 5.5)
            mw = rng.uniform(34.0, 62.0)
            md = rng.uniform(4.5, 8.5)
            my = mist_y + rng.uniform(-2.0, 3.2)
            p.flat(
                [
                    (mx - mw * .5, mz),
                    (mx - mw * .24, mz - md),
                    (mx + mw * .28, mz - md * .8),
                    (mx + mw * .5, mz + md * .2),
                    (mx + mw * .18, mz + md),
                    (mx - mw * .26, mz + md * .7),
                ],
                my,
                .14,
                "e5f1f5" if band_idx == 0 else "eff6fa",
                "Washi",
            )

    for _ in range(48):
        fx = rng.uniform(xmin - 145, xmax + 145)
        fz = rng.uniform(south_toe - 8.0, south_toe + 2.5)
        if fz < -176.5:
            copse(
                p,
                fx,
                -1.45,
                fz,
                rng.uniform(4.8, 8.8),
                rng.choice(("4d836b", "5e9270", "6f9c68", "3f7466")),
                rng,
            )

    # Organic, varied Chang'an University Town fabric beyond North, East and West margins.
    town_tones = ("b8c4c8", "cbb9a4", "9fb5be", "cdb29b", "c7b8a8", "d4c5ae", "b9aea2")
    belt_greens = ("528a62", "689e64", "7ea95e", "477c5c")
    north_gate_x = plan.sites["NorthGate"].x if "NorthGate" in plan.sites else 42.0
    east_gate_z = plan.sites["EastGate"].z if "EastGate" in plan.sites else 12.0

    def pick_archetype(is_back: bool, idx: int) -> tuple[str, float, float, float]:
        roll = rng.random()
        if is_back:
            if roll < 0.34:
                return "glass_tower", rng.uniform(9.5, 13.8), rng.uniform(8.2, 10.6), rng.uniform(19.0, 31.0)
            if roll < 0.66:
                return "courtyard", rng.uniform(9.2, 13.4), rng.uniform(7.6, 9.6), rng.uniform(13.0, 21.0)
            return "apartment", rng.uniform(8.8, 12.6), rng.uniform(7.4, 9.0), rng.uniform(12.0, 22.0)
        if roll < 0.24:
            return "pavilion_low", rng.uniform(8.6, 12.8), rng.uniform(6.6, 8.2), rng.uniform(5.6, 7.6)
        if roll < 0.56:
            return "courtyard", rng.uniform(8.6, 11.8), rng.uniform(7.2, 8.8), rng.uniform(8.8, 14.5)
        if roll < 0.86:
            return "apartment", rng.uniform(8.2, 11.4), rng.uniform(7.0, 8.4), rng.uniform(8.5, 15.5)
        return "glass_tower", rng.uniform(8.4, 10.8), rng.uniform(7.6, 9.2), rng.uniform(14.0, 19.5)

    block_idx = 0
    # North margin: varied organic clusters with green avenue tree belt between row 0 and row 1.
    for row_i, row_off in enumerate((25.0, 52.0)):
        cursor = float(xmin - 56)
        end_x = float(xmax + 58)
        while cursor < end_x:
            arch, w, d, h = pick_archetype(row_i == 1, block_idx)
            nx = cursor + w * 0.5
            if abs(nx - north_gate_x) < 12.5 and row_i == 0:
                cursor += 15.0
                continue
            nz = zmax + row_off + rng.uniform(-3.8, 5.2)
            if plan.edge.distance(sh.Point(nx, nz)) >= 16.0:
                _town_block(p, nx, nz, 0.0, w, d, h, rng.choice(town_tones), arch, block_idx, rng)
                block_idx += 1
            gap = rng.uniform(4.2, 9.8) if rng.random() < 0.72 else rng.uniform(11.5, 17.5)
            if gap > 9.5:
                copse(p, nx + w * 0.5 + gap * 0.5, -1.26, nz, rng.uniform(4.2, 6.8), rng.choice(belt_greens), rng)
            cursor += w + gap

    # Green avenue tree belt between the two North rows.
    for bx in range(int(xmin) - 48, int(xmax) + 52, 15):
        if abs(bx - north_gate_x) < 9.5:
            continue
        copse(p, bx + rng.uniform(-3.0, 3.0), -1.24, zmax + 38.5 + rng.uniform(-2.2, 2.2), rng.uniform(4.8, 7.6), rng.choice(belt_greens), rng)

    # East margin: varied organic clusters with green avenue tree belt.
    for row_i, row_off in enumerate((27.0, 56.0)):
        cursor = float(zmin - 34)
        end_z = float(zmax + 44)
        while cursor < end_z:
            arch, w, d, h = pick_archetype(row_i == 1, block_idx)
            ez = cursor + w * 0.5
            if abs(ez - east_gate_z) < 13.0 and row_i == 0:
                cursor += 15.0
                continue
            ex = xmax + row_off + rng.uniform(-3.8, 5.5)
            if plan.edge.distance(sh.Point(ex, ez)) >= 18.0:
                _town_block(p, ex, ez, 90.0, w, d, h, rng.choice(town_tones), arch, block_idx, rng)
                block_idx += 1
            gap = rng.uniform(4.2, 9.8) if rng.random() < 0.72 else rng.uniform(11.5, 17.5)
            if gap > 9.5:
                copse(p, ex, -1.26, ez + w * 0.5 + gap * 0.5, rng.uniform(4.2, 6.8), rng.choice(belt_greens), rng)
            cursor += w + gap

    for bz in range(int(zmin) - 28, int(zmax) + 36, 15):
        if abs(bz - east_gate_z) < 10.5:
            continue
        copse(p, xmax + 41.5 + rng.uniform(-2.2, 2.2), -1.24, bz + rng.uniform(-3.0, 3.0), rng.uniform(4.8, 7.6), rng.choice(belt_greens), rng)

    # West margin: varied organic clusters with green avenue tree belt.
    for row_i, row_off in enumerate((25.0, 52.0)):
        cursor = float(zmin - 30)
        end_z = float(zmax + 40)
        while cursor < end_z:
            arch, w, d, h = pick_archetype(row_i == 1, block_idx)
            wz = cursor + w * 0.5
            wx = xmin - row_off - rng.uniform(-3.8, 5.2)
            if plan.edge.distance(sh.Point(wx, wz)) >= 16.0:
                _town_block(p, wx, wz, 270.0, w, d, h, rng.choice(town_tones), arch, block_idx, rng)
                block_idx += 1
            gap = rng.uniform(4.2, 9.8) if rng.random() < 0.72 else rng.uniform(11.5, 17.5)
            if gap > 9.5:
                copse(p, wx, -1.26, wz + w * 0.5 + gap * 0.5, rng.uniform(4.2, 6.8), rng.choice(belt_greens), rng)
            cursor += w + gap

    for bz in range(int(zmin) - 24, int(zmax) + 34, 15):
        copse(p, xmin - 38.5 + rng.uniform(-2.2, 2.2), -1.24, bz + rng.uniform(-3.0, 3.0), rng.uniform(4.8, 7.6), rng.choice(belt_greens), rng)

    # Full 360-degree layered distant mountain wrap (matching YnuDonglu) so NO aerial sees void.
    wrap_specs = ((262.0, 24.0, ("4e8a77", "5e9982", "447969")), (318.0, 42.0, ("638fa4", "75a0b5", "567e94")))
    for ring_i, (base_r, base_amp, ring_tones) in enumerate(wrap_specs):
        segs = 72
        ring_profiles: list[list[Vector]] = []
        for j in range(segs):
            a = tau * j / segs
            ca, sa = cos(a), sin(a)
            # Keep southern Qinling peaks taller & dramatic; wrap gentler ridges around W/N/E.
            south_weight = max(0.32, (-sa) * 0.72 + 0.52)
            peak_y = (base_amp + 10.0 * abs(cos(9.0 * a + ring_i)) + rng.uniform(-4.5, 7.5)) * south_weight
            rx_base = base_r * 1.18
            rz_base = base_r * 1.04
            ring_profiles.append(
                [
                    Vector((cx + ca * (rx_base - 40.0), -2.2, cz + sa * (rz_base - 36.0))),
                    Vector((cx + ca * (rx_base - 8.0), peak_y * 0.68, cz + sa * (rz_base - 6.0))),
                    Vector((cx + ca * (rx_base + 12.0), peak_y, cz + sa * (rz_base + 10.0))),
                    Vector((cx + ca * (rx_base + 58.0), -3.2, cz + sa * (rz_base + 52.0))),
                ]
            )
        for j in range(segs):
            pa = ring_profiles[j - 1]
            pb = ring_profiles[j]
            for seg_m in range(3):
                dye_w = ring_tones[(j + seg_m) % len(ring_tones)]
                if ring_i == 1 and seg_m == 1 and max(pa[2].y, pb[2].y) > 40.0:
                    dye_w = tint(dye_w, 0.35, "e6f0f5")
                p.panel([pa[seg_m], pb[seg_m], pb[seg_m + 1]], (0, -0.45, 0), tint(dye_w, rng.uniform(-0.04, 0.08)), "Torn", CORE)
                p.panel([pa[seg_m], pa[seg_m + 1], pb[seg_m + 1]], (0, -0.45, 0), tint(dye_w, rng.uniform(-0.08, 0.04)), "Torn", CORE)

    for step in range(4, int(rim.length), 14):
        pt = rim.buffer(6.4, join_style="mitre").boundary.interpolate(step)
        if (
            pt.y < zmin - 6.0
            or (abs(pt.x - north_gate_x) < 8.0 and pt.y > zmax)
            or (abs(pt.y - east_gate_z) < 8.0 and pt.x > xmax)
            or plan.edge.distance(pt) < 4.5
        ):
            continue
        copse(
            p,
            pt.x,
            -1.14,
            pt.y,
            rng.uniform(4.4, 7.2),
            rng.choice(("5f9368", "739f6c", "89a85f", "b59e56")),
            rng,
        )


def make() -> None:
    """Generate the XisuChanganGardens Blender master and exported folio."""
    plan = Plan("XisuChangan")
    book = Book(plan.name + "Gardens")
    substrate(book, plan)
    crossing(book, plan)
    make_sports(book, plan)
    pre_reserved = merge(
        [
            ceremonial_plaza(book, plan),
            dawn_garden(book, plan),
            motto_stone(book, plan),
            cherry_plaza(book, plan),
            mingde_lake(book, plan),
        ]
    )
    mirror_pool(book, plan)
    east_apron = sh.box(106.0, 2.0, 133.0, 22.0)
    botany_reserved = plantings(book, plan, merge([pre_reserved, east_apron]))
    hem(book, plan)
    dress(book, plan, merge([pre_reserved, botany_reserved, east_apron]))
    horizon(book, plan)
    book.save()
