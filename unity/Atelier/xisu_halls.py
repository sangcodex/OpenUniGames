"""Colonnade gates, vaulted library, belfry admin hall, skywalks and dorms for XISU Chang'an."""
from __future__ import annotations

from math import ceil

from campus_detail import elevation, sport_hall
from campus_facades import BASE, LOBBY, Stock, plaque, shell, sides
from campus_plan import GROUND, OPEN, Plan, Plot
from craft import CORE, CREAM, CUT, GOLD, KRAFT, NAVY, RED, SHADOW, TEAL, Book, Part, tint
from fixtures import handrail
from north_stock import STOREY
from xisu_arch import (
    BRICK_DEEP,
    BRONZE,
    COLONNADE,
    CURTAIN_GLASS,
    GRANITE,
    IVORY,
    JADE_TEAL,
    LANTERN_RED,
    OCHRE_GOLD,
    ROOF_SLATE,
    SAND,
    SLATE_BLUE,
    SLATE_DARK,
    TERRACOTTA,
    WARM_GREY,
    WARM_LAMP,
    admin_modern_crown,
    arched_window_bay,
    barrel_vault_truss,
    classical_column,
    colonnade_pier,
    curtain_mullions,
    gabled_cornice_roof,
    hanging_paper_lantern,
    hipped_cornice_roof,
    lantern_finial,
    paper_flower_cluster,
    pediment_fronton,
    rice_cooker_dome,
    skylight_lantern,
    stair_tower_pavilion,
    stepped_cornice,
    tang_upturned_eave,
)
from xisu_rooms import furnish

_TEACH_BLADE_TONES = {
    "TeachA": TERRACOTTA,
    "TeachB": TERRACOTTA,
    "TeachC": TERRACOTTA,
    "TeachG": JADE_TEAL,
    "TeachH": JADE_TEAL,
    "TeachD": JADE_TEAL,
    "TeachE": OCHRE_GOLD,
    "TeachF": OCHRE_GOLD,
    "TeachI": OCHRE_GOLD,
}


def palette(s: Plot) -> Stock:
    """Assign XISU Chang'an Guanzhong ivory, terracotta and slate-blue stocks."""
    key = sum(map(ord, s.id))
    if s.form == "library":
        return Stock(IVORY, SAND, SLATE_BLUE, ROOF_SLATE, GRANITE)
    if s.form == "admin":
        return Stock("efe4d0", IVORY, SLATE_BLUE, ROOF_SLATE, "8f7e6a")
    if s.form == "school":
        return Stock(TERRACOTTA, IVORY, SLATE_BLUE, ROOF_SLATE, BRICK_DEEP)
    if s.form == "auditorium":
        return Stock("cc644d", IVORY, SLATE_BLUE, ROOF_SLATE, BRICK_DEEP)
    if s.form == "teaching":
        paper = (IVORY, TERRACOTTA, "ebe0cb", "ce6952")[key % 4]
        return Stock(paper, IVORY, SLATE_BLUE, ROOF_SLATE, tint(paper, -0.32))
    if s.form == "lab":
        return Stock("e7eceb", IVORY, SLATE_BLUE, ROOF_SLATE, "527082")
    if s.form == "research":
        return Stock("e3ceb0", IVORY, SLATE_BLUE, ROOF_SLATE, "8a6d4f")
    if s.form == "gym":
        return Stock("c85a45", IVORY, SLATE_BLUE, ROOF_SLATE, BRICK_DEEP)
    if s.form == "dining":
        return Stock("d97b49", IVORY, SLATE_BLUE, ROOF_SLATE, "8f4b2c")
    if s.form == "clinic":
        return Stock("f3ece0", IVORY, JADE_TEAL, ROOF_SLATE, "5c8282")
    if s.form == "house":
        warm = ("e8af82", "de996b", "ecd0ab")[key % 3]
        roof_tone = TERRACOTTA if key % 2 == 0 else "58697a"
        return Stock(warm, IVORY, SLATE_BLUE, roof_tone, tint(warm, -0.30))
    return Stock(TERRACOTTA, IVORY, SLATE_BLUE, ROOF_SLATE, BRICK_DEEP)


def _east_gate(book: Book, p: Part, s: Plot) -> None:
    """Monumental red-brick-and-ivory XISU EastGate with sculpted granite name boulder."""
    width, depth = s.w, s.d
    lintel_y = 6.10
    clear_half = max(4.65, min(width * 0.24, width * 0.5 - 3.6))
    outer_half = max(clear_half + 2.8, width * 0.45)

    for side in (-1, 1):
        # Twin broad terracotta-and-ivory monumental gatehouse piers instead of thin pergola sticks.
        pier_cx = side * ((clear_half + outer_half) * 0.5)
        pier_w = max(2.8, outer_half - clear_half)
        pier_d = depth * 0.80
        p.slab((pier_cx, 0.28, 0.0), (pier_w + 0.36, 0.56, pier_d + 0.36), GRANITE, "Kraft", CORE)
        p.slab((pier_cx, 0.68, 0.0), (pier_w + 0.20, 0.24, pier_d + 0.20), SAND, "Card", CORE)
        p.slab((pier_cx, 3.40, 0.0), (pier_w, lintel_y - 0.80, pier_d), IVORY, "Kraft", SAND)
        # Bold terracotta-red modern brick recessed flanking frame panels with clear glazed mullions.
        for zf in (-pier_d * 0.5 - 0.02, pier_d * 0.5 + 0.02):
            out_dir = -1.0 if zf < 0 else 1.0
            # Shift and narrow the right pier's front window inward (-X) so Plate_EastGate never clips it.
            if side > 0 and out_dir < 0:
                win_cx = clear_half + 1.44
                frame_w = 2.04
                glass_w = 1.44
                mullion_xs = (-0.24, 0.24)
            else:
                win_cx = pier_cx
                frame_w = pier_w * 0.74
                glass_w = pier_w * 0.54
                mullion_xs = (-pier_w * 0.16, 0.0, pier_w * 0.16)
            p.slab((win_cx, 3.35, zf), (frame_w, 4.10, 0.08), TERRACOTTA, "Book", BRICK_DEEP)
            p.slab((win_cx, 3.35, zf + out_dir * 0.080), (glass_w, 3.05, 0.05), CURTAIN_GLASS, "Window")
            for gx in mullion_xs:
                p.slab((win_cx + gx, 3.35, zf + out_dir * 0.115), (0.055, 3.08, 0.04), IVORY)
            for gy in (2.35, 3.35, 4.35):
                p.slab((win_cx, gy, zf + out_dir * 0.115), (glass_w + 0.06, 0.055, 0.04), IVORY)
            # Crisp stone sill and lintel cap framing the glazed terracotta reveal.
            p.slab((win_cx, 1.27, zf + out_dir * 0.065), (frame_w + 0.16, 0.10, 0.18), IVORY, "Card", SAND)
            p.slab((win_cx, 5.43, zf + out_dir * 0.065), (frame_w + 0.16, 0.10, 0.18), IVORY, "Card", SAND)
        # Clean stone collar & outer shoulder pilaster.
        colonnade_pier(book, p, side * clear_half, -pier_d * 0.46, 0.0, lintel_y, 0.46, collide=False)
        colonnade_pier(book, p, side * outer_half, -pier_d * 0.46, 0.0, lintel_y, 0.46, collide=False)
        p.slab((pier_cx, lintel_y - 0.14, 0.0), (pier_w + 0.34, 0.28, pier_d + 0.34), IVORY, "Card", SAND)
        book.block((pier_cx, 0.0, 0.0), pier_w + 0.28, pier_d + 0.28, lintel_y, parent=p)

        # Low stone floral planters tucked cleanly beside the outer front apron.
        bed_z = -pier_d * 0.5 - 0.58
        if side < 0:
            p.slab((pier_cx, 0.22, bed_z), (pier_w + 0.12, 0.44, 0.88), GRANITE, "Kraft", CORE)
            p.slab((pier_cx, 0.48, bed_z), (pier_w + 0.20, 0.08, 0.96), IVORY, "Card", SAND)
            p.slab((pier_cx, 0.52, bed_z), (pier_w - 0.12, 0.08, 0.68), "5a8d4d", "Leaf")
            for k in range(3):
                fx = pier_cx + (k - 1) * (pier_w * 0.30)
                paper_flower_cluster(p, fx, 0.56, bed_z, seed=k * 5 + 3, scale=0.88)
            book.block((pier_cx, 0.0, bed_z), pier_w + 0.20, 0.96, 0.68, role="Planter", parent=p)

        # Warm glowing bronze lantern sconce on each inner pier face.
        hanging_paper_lantern(p, side * (clear_half - 0.42), lintel_y - 0.45, 0.0, radius=0.22, height=0.38)

    # Grand cantilevered horizontal lintel with overhang ears, recessed cornice dentils & soffit lights.
    lintel_w = width + 1.85
    p.slab((0, lintel_y + 0.26, 0), (lintel_w, 0.52, depth + 0.36), IVORY, "Kraft", SAND)
    # Warm recessed lintel soffit downlights spanning the clear driveway opening.
    for lx in (-3.6, -1.8, 0.0, 1.8, 3.6):
        for lz in (-1.25, 1.25):
            p.disc((lx, lintel_y - 0.002, lz), 0.21, 0.036, "e4dfd3", "Card", 12, edge="c9c3b6")
            p.disc((lx, lintel_y - 0.016, lz), 0.135, 0.024, WARM_LAMP, "Lamplight", 12)
    dentils = max(18, round(width / 0.85))
    for side_z in (-1, 1):
        zd = side_z * (depth * 0.5 + 0.22)
        for j in range(dentils):
            dx = ((j + 0.5) / dentils - 0.5) * (width + 0.60)
            p.slab((dx, lintel_y + 0.04, zd), (0.14, 0.10, 0.12), CREAM, "Kraft", CORE)
    p.slab((0, lintel_y + 0.68, 0), (lintel_w - 0.36, 0.34, depth + 0.20), TERRACOTTA, "Book", BRICK_DEEP)
    # Refined ivory pilaster dividers articulating the horizontal terracotta frieze.
    for side_z in (-1, 1):
        zf = side_z * (depth * 0.5 + 0.115)
        for px in (-outer_half, -clear_half, 0.0, clear_half, outer_half):
            p.slab((px, lintel_y + 0.68, zf), (0.18, 0.36, 0.055), IVORY, "Card", SAND)
    # Layered projecting stone cornice caps and crisp dark slate coping.
    p.slab((0, lintel_y + 0.90, 0), (lintel_w + 0.18, 0.12, depth + 0.42), SAND, "Kraft", CORE)
    p.slab((0, lintel_y + 1.03, 0), (lintel_w + 0.60, 0.18, depth + 0.80), IVORY, "Card", "d6d0c4")
    p.slab((0, lintel_y + 1.18, 0), (lintel_w + 0.26, 0.14, depth + 0.48), SLATE_BLUE, "Origami", SLATE_DARK)
    # Stepped cornice caps aligned over the two monumental gatehouse piers.
    for side in (-1, 1):
        pier_cx = side * ((clear_half + outer_half) * 0.5)
        pier_w = max(2.8, outer_half - clear_half)
        p.slab((pier_cx, lintel_y + 1.30, 0), (pier_w + 0.56, 0.12, depth + 0.52), IVORY, "Card", SAND)
        p.slab((pier_cx, lintel_y + 1.40, 0), (pier_w + 0.26, 0.10, depth + 0.26), SLATE_BLUE, "Book", SLATE_DARK)
        lantern_finial(p, pier_cx, lintel_y + 1.45, 0.0, scale=1.22, frame_dye=ROOF_SLATE)
    book.block((0, lintel_y, 0), lintel_w, depth + 0.5, 1.32, parent=p)

    # Multi-faceted natural origami granite boulder stele tucked cleanly on the outer right dais
    # (local X <= 10.76 < s.w/2=11.0, flat -Z face kept strictly at z=0.0 for Unity vertical script).
    stone_x = 9.34
    stone_z = -depth * 0.5 - 1.08
    p.slab((stone_x, 0.09, stone_z + 0.74), (2.84, 0.18, 1.84), GRANITE, "Kraft", CORE)
    p.slab((stone_x, 0.25, stone_z + 0.74), (2.58, 0.14, 1.62), SAND, "Kraft", IVORY)
    p.slab((stone_x, 0.34, stone_z + 0.74), (2.44, 0.05, 1.48), IVORY, "Card", CORE)

    stone = book.part("Plate_" + s.id, (stone_x, 2.74, stone_z), parent=p)
    outline = [
        (-1.08, -2.48),
        (-1.26, -1.24),
        (-1.14, 0.24),
        (-0.82, 1.64),
        (-0.24, 2.46),
        (0.16, 2.60),
        (0.76, 1.88),
        (1.16, 0.68),
        (1.30, -0.84),
        (1.06, -1.86),
        (0.84, -2.48),
    ]
    stone.cut(outline, 0.0, 1.48, "e9dcc5", "Torn", "bfa98c")
    # Crisp perimeter origami bevel facets keeping the central vertical inscription strip flat at z=0.
    stone.cut([outline[0], outline[1], outline[2], (-0.64, -0.58)], -0.016, 0.020, "d5c2a3", "Torn")
    stone.cut([outline[2], outline[3], outline[4], (-0.54, 1.24)], -0.022, 0.032, "f8f0df", "Kraft")
    stone.cut([outline[4], outline[5], outline[6], (0.28, 1.78)], -0.018, 0.026, "f3e6cf", "Kraft")
    stone.cut([outline[6], outline[7], outline[8], (0.64, 0.12)], -0.014, 0.020, "d2bfa0", "Kraft")
    stone.cut([outline[8], outline[9], outline[10], (0.58, -1.72)], -0.014, 0.022, "c2ac8d", "Torn")
    stone.cut([outline[0], (-0.58, -2.35), (0.58, -2.35), outline[10]], -0.014, 0.022, "bea686", "Torn")
    # Back-side sculpted facets so the boulder has 360-degree faceted craft.
    stone.cut([outline[1], outline[2], outline[3], (-0.12, 0.96)], 1.48, 0.08, "d9c9ae", "Torn")
    stone.cut([outline[6], outline[7], outline[8], (0.18, -0.42)], 1.48, 0.09, "c9b698", "Torn")
    book.block((0, -2.82, 0.74), 2.84, 1.84, 5.44, parent=stone)


def _portal_gate(book: Book, p: Part, s: Plot) -> None:
    """Tang-inspired upturned-eave gatehouse with lantern caps, transoms and flower planters."""
    width, depth = s.w, s.d
    height = 4.62
    pier_w = min(1.42, max(0.96, (width - 9.2) * 0.22))
    pier_x = width * 0.5 - pier_w * 0.5 - 0.18

    for side in (-1, 1):
        px = side * pier_x
        p.slab((px, height * 0.5, 0), (pier_w, height, depth * 0.84), TERRACOTTA, "Kraft", BRICK_DEEP)
        p.slab((px, 0.24, 0), (pier_w + 0.22, 0.48, depth * 0.92), GRANITE, "Kraft", CORE)
        p.slab((px, 0.56, 0), (pier_w + 0.12, 0.16, depth * 0.88), SAND, "Kraft", CORE)
        p.slab((px, height - 0.16, 0), (pier_w + 0.20, 0.26, depth * 0.92), IVORY, "Card", SAND)
        # Decorative glazed pier slits with vertical timber transom grilles.
        for z_face in (-depth * 0.42 - 0.02, depth * 0.42 + 0.02):
            p.slab((px, height * 0.54, z_face), (pier_w * 0.58, 1.72, 0.05), CURTAIN_GLASS, "Window")
            for bar in (-0.16, 0.0, 0.16):
                p.slab((px + bar, height * 0.54, z_face + (0.024 if z_face > 0 else -0.024)), (0.036, 1.74, 0.04), IVORY)
            for cross_y in (height * 0.38, height * 0.70):
                p.slab((px, cross_y, z_face + (0.024 if z_face > 0 else -0.024)), (pier_w * 0.58, 0.042, 0.04), SAND)
        book.block((px, 0, 0), pier_w + 0.20, depth * 0.92, height, parent=p)

        # Flanking stone flower planters beside the piers while keeping >= 9.0m clear walk.
        planter_x = side * (pier_x - pier_w * 0.5 - 0.82)
        planter_w = 1.38
        planter_d = depth * 0.62
        p.slab((planter_x, 0.14, 0), (planter_w + 0.12, 0.28, planter_d + 0.12), GRANITE, "Kraft", CORE)
        p.slab((planter_x, 0.42, 0), (planter_w, 0.34, planter_d), SAND, "Kraft", GRANITE)
        p.slab((planter_x, 0.62, 0), (planter_w + 0.08, 0.08, planter_d + 0.08), IVORY, "Card", SAND)
        p.slab((planter_x, 0.70, 0), (planter_w - 0.14, 0.12, planter_d - 0.14), "65984e", "Leaf")
        paper_flower_cluster(p, planter_x, 0.74, -0.32, seed=3 + side * 2, scale=0.88)
        paper_flower_cluster(p, planter_x, 0.74, 0.34, seed=8 + side * 3, scale=0.88)
        book.block((planter_x, 0, 0), planter_w + 0.10, planter_d + 0.10, 0.78, parent=p)

        # Illuminated lantern gatehouse cap crowning each pier.
        lantern_finial(p, px, height + 0.74, 0.0, scale=1.28, frame_dye=ROOF_SLATE)
        # Warm glowing paper lantern suspended under the side bay soffit.
        hanging_paper_lantern(p, planter_x, height - 0.02, 0.0, radius=0.22, height=0.34)

    # Overhead lintel with decorative vertical transom grilles and Tang upturned eaves.
    p.slab((0, height + 0.14, 0), (width + 0.40, 0.28, depth * 0.92), IVORY, "Kraft", SAND)
    clear_span = max(6.0, 2 * (pier_x - pier_w * 0.5 - 0.15))
    grille_bars = max(14, round(clear_span / 0.46))
    for side_z in (-1, 1):
        zg = side_z * (depth * 0.44)
        for j in range(grille_bars + 1):
            gx = (j / grille_bars - 0.5) * clear_span
            p.slab((gx, height + 0.44, zg), (0.052, 0.38, 0.065), SAND if j % 2 else IVORY, "Card", CORE)
        p.slab((0, height + 0.44, zg - side_z * 0.05), (clear_span, 0.34, 0.05), SLATE_BLUE, "Book", SHADOW)
    p.slab((0, height + 0.68, 0), (width + 0.64, 0.16, depth + 0.20), IVORY, "Card", SAND)

    tang_upturned_eave(
        p,
        height + 0.74,
        width * (0.76 if s.id == "SouthGate" else 0.72),
        depth * 0.88,
        1.18 if s.id == "SouthGate" else 0.96,
        dye=ROOF_SLATE if s.id == "NorthGate" else SLATE_BLUE,
    )
    book.block((0, height, 0), width + 0.44, depth, 1.05, parent=p)
    plaque(book, s, p, (0, height + 0.22, -depth * 0.5 - 0.08), min(4.8, width - 2 * pier_w - 0.8), NAVY, 0.66)


def gate(book: Book, s: Plot) -> None:
    """Dispatch gate construction for EastGate, NorthGate and SouthGate."""
    p = book.part(s.id, (s.x, GROUND, s.z), (0, s.angle, 0))
    if s.id == "EastGate":
        _east_gate(book, p, s)
    else:
        _portal_gate(book, p, s)


def _library_steps(book: Book, root: Part, s: Plot) -> None:
    """Build twin symmetrical ceremonial entrance staircases flanking the open central bay."""
    # Front road centerline is 1.78m ahead of z_front (-s.d/2). Keep outer stair face at
    # z_front - 1.21 (0.57m clear of road centerline) and |x| >= 5.25 (clear of central bay).
    z_front = -s.d * 0.5
    stair_d = 1.20
    stair_cz = z_front - stair_d * 0.5 - 0.01
    steps = 5
    tread = 0.54
    rise = 0.15
    landing_h = (steps + 1) * rise
    landing_w = 2.60

    for side in (-1, 1):
        land_x = side * (5.25 + landing_w * 0.5)
        root.slab((land_x, GROUND + landing_h * 0.5, stair_cz), (landing_w, landing_h, stair_d), "e5d7bf", "Kraft", CORE)
        root.slab((land_x, GROUND + landing_h - 0.02, stair_cz - stair_d * 0.5 + 0.03), (landing_w + 0.04, 0.045, 0.06), IVORY, "Card", SAND)
        book.block((land_x, GROUND, stair_cz), landing_w, stair_d, landing_h, role="Deck", parent=root)

        outer_land = side * (5.25 + landing_w)
        for i in range(steps):
            h = rise * (steps - i)
            cx = outer_land + side * ((i + 0.5) * tread)
            root.slab((cx, GROUND + h * 0.5, stair_cz), (tread, h, stair_d), "dacbb3" if i % 2 else "e3d5bd", "Kraft", "a69683")
            root.slab((cx + side * (tread * 0.48), GROUND + h - 0.018, stair_cz), (0.045, 0.04, stair_d + 0.02), IVORY, "Card", CORE)
            book.block((cx, GROUND, stair_cz), tread, stair_d, h, role="Deck", parent=root)

        # Continuous white ceremonial handrails along the front rim of the landing and steps.
        rail_z = z_front - stair_d + 0.04
        inner_x = side * 5.32
        foot_x = outer_land + side * (steps * tread + 0.04)
        handrail(root, (inner_x, GROUND + landing_h, rail_z), (outer_land, GROUND + landing_h, rail_z), spacing=0.92, c=IVORY)
        handrail(root, (outer_land, GROUND + landing_h, rail_z), (foot_x, GROUND + rise, rail_z), spacing=0.92, c=IVORY)
        mid_rail_x = (inner_x + foot_x) * 0.5
        book.block((mid_rail_x, GROUND, rail_z), abs(foot_x - inner_x), 0.10, landing_h + 0.92, role="Rail", parent=root)

        # Carved stone newel pedestal aligned with the front handrail so the stair entry stays 1.0m clear.
        newel_x = foot_x + side * 0.16
        root.slab((newel_x, GROUND + 0.42, rail_z), (0.32, 0.84, 0.32), SAND, "Kraft", GRANITE)
        root.slab((newel_x, GROUND + 0.88, rail_z), (0.38, 0.10, 0.38), IVORY, "Card", CORE)
        lantern_finial(root, newel_x, GROUND + 0.93, rail_z, scale=0.66)
        book.block((newel_x, GROUND, rail_z), 0.32, 0.32, 1.56, role="Rail", parent=root)


def _library_crown(book: Book, s: Plot, root: Part, upper: Part, top: float) -> None:
    """Monumental 5-storey library with twin stairs, loggia louvers and faceted origami dome."""
    base = BASE + (LOBBY if s.room else 2.94)
    z_front = -s.d * 0.5
    atrium_w = min(8.8, max(4.8, s.w * 0.40))
    atrium_top = top + 0.96

    _library_steps(book, root, s)

    # Crisp cantilevered porte-cochere canopy crowning the central bay above Plate_Library
    # (depth 1.12m stays 0.66m clear of road centerline; zero posts outside the open doorway).
    can_y = base - 0.11
    can_w = atrium_w + 1.08
    can_d = 1.12
    root.slab((0.0, can_y, z_front - can_d * 0.5), (can_w, 0.16, can_d), "ece8df", "Card", "c8c2b4")
    root.slab((0.0, can_y + 0.11, z_front - can_d * 0.5 - 0.02), (can_w + 0.18, 0.08, can_d + 0.12), SLATE_BLUE, "Book", SLATE_DARK)
    root.slab((0.0, can_y + 0.02, z_front - can_d - 0.02), (can_w - 0.6, 0.06, 0.045), "82c1cf", "Cellophane")
    for rib_x in (-3.6, -1.8, 0.0, 1.8, 3.6):
        root.slab((rib_x, can_y - 0.095, z_front - can_d * 0.52), (0.09, 0.055, can_d - 0.12), "d0cabd", "Card")
    for dl_x in (-3.1, -1.05, 1.05, 3.1):
        root.disc((dl_x, can_y - 0.085, z_front - can_d * 0.58), 0.16, 0.024, "e5e0d4", "Card", 10, edge="c4beb0")
        root.disc((dl_x, can_y - 0.098, z_front - can_d * 0.58), 0.10, 0.018, WARM_LAMP, "Lamplight", 10)

    # Central 5-storey glazed curtain atrium.
    curtain_mullions(
        upper,
        0.0,
        z_front - 0.24,
        atrium_w,
        base + 0.12,
        atrium_top,
        max(4, round(atrium_w / 1.45)),
        max(2, s.floors - 1),
        frame=SLATE_BLUE,
    )
    upper.slab((0, base + 0.08, z_front - 0.18), (atrium_w + 0.48, 0.14, 0.42), IVORY, "Card", SAND)

    # Flanking giant fluted atrium piers + reading-loggia balconies and colourful louvers.
    louver_palette = (TERRACOTTA, JADE_TEAL, OCHRE_GOLD)
    for side in (-1, 1):
        pier_x = side * (atrium_w * 0.5 + 0.32)
        colonnade_pier(book, upper, pier_x, z_front - 0.24, 0.0, atrium_top + 0.14, 0.48, collide=True)

        wing_inner = atrium_w * 0.5 + 0.78
        wing_outer = s.w * 0.5 - 0.38
        wing_span = wing_outer - wing_inner
        if wing_span >= 1.8:
            wing_cx = side * ((wing_inner + wing_outer) * 0.5)
            # Recessed reading-loggia decks, bronze rails and vertical sunshade louvers.
            upper_floors = max(1, s.floors - 1)
            for row in range(upper_floors):
                fy = base + row * STOREY
                upper.slab((wing_cx, fy - 0.05, z_front - 0.28), (wing_span + 0.18, 0.14, 0.58), IVORY, "Kraft", SAND)
                upper.slab((wing_cx, fy + 0.84, z_front - 0.52), (wing_span + 0.06, 0.055, 0.055), SLATE_BLUE)
                upper.slab((wing_cx, fy + 0.46, z_front - 0.52), (wing_span + 0.04, 0.032, 0.038), BRONZE)
            louvers = max(5, round(wing_span / 1.15))
            for idx in range(louvers + 1):
                lx = side * (wing_inner + idx * wing_span / louvers)
                is_major = idx in (0, louvers) or idx % 3 == 0
                if is_major:
                    colonnade_pier(book, upper, lx, z_front - 0.22, base, top, 0.30, collide=False)
                else:
                    blade_dye = louver_palette[idx % len(louver_palette)]
                    upper.slab((lx, (base + top) * 0.5, z_front - 0.34), (0.095, top - base - 0.08, 0.38), blade_dye, "Origami", IVORY)

    # Enrich East, West and North upper elevations with vertical sunshade fins and cornice sills.
    for face_idx, (fx, fz, yaw, fw) in enumerate(sides(s)):
        if face_idx == 0:
            continue
        upper.local((fx, 0, fz), (0, yaw, 0))
        upper_floors = max(1, s.floors - 1)
        for row in range(upper_floors):
            fy = base + row * STOREY
            upper.slab((0, fy - 0.04, -0.18), (fw + 0.14, 0.12, 0.34), IVORY, "Kraft", SAND)
        ribs = max(4, round(fw / 2.6))
        for k in range(ribs + 1):
            rx = (k / ribs - 0.5) * (fw - 0.36)
            dye = IVORY if k % 2 == 0 else louver_palette[(k + face_idx) % len(louver_palette)]
            upper.slab((rx, (base + top) * 0.5, -0.22), (0.14, top - base, 0.34), dye, "Origami", CORE)
    upper.local()

    # Atrium shallow brow cornice hood + grand stepped dentil cornice (no bulky hip fighting the drum).
    upper.slab((0, atrium_top + 0.14, z_front - 0.18), (atrium_w + 0.92, 0.18, 1.38), "ece8df", "Card", "c8c2b4")
    upper.slab((0, atrium_top + 0.28, z_front - 0.18), (atrium_w + 0.64, 0.11, 1.08), SLATE_BLUE, "Book", SLATE_DARK)
    crown_y = stepped_cornice(upper, top, s.w, s.d, accent=SLATE_BLUE, overhang=0.46)

    # Low refined stepped stone coping rim (retracted from the tall picket cage so the rounded dome breathes).
    cope_h = 0.28
    hw, hd = s.w * 0.5 - 0.22, s.d * 0.5 - 0.22
    for side_z in (-1, 1):
        upper.slab((0, crown_y + 0.10, side_z * hd), (s.w - 0.36, 0.20, 0.24), SAND, "Kraft", CORE)
        upper.slab((0, crown_y + cope_h, side_z * hd), (s.w - 0.28, 0.09, 0.30), "ece8df", "Card", SLATE_BLUE)
    for side_x in (-1, 1):
        upper.slab((side_x * hw, crown_y + 0.10, 0), (0.24, 0.20, s.d - 0.50), SAND, "Kraft", CORE)
        upper.slab((side_x * hw, crown_y + cope_h, 0), (0.30, 0.09, s.d - 0.42), "ece8df", "Card", SLATE_BLUE)

    # Compact integrated corner terrace bollards and lush rooftop corner planters softening podium-to-drum transition.
    for sx in (-1, 1):
        for sz in (-1, 1):
            lantern_finial(upper, sx * hw, crown_y + cope_h + 0.045, sz * hd, scale=0.68, frame_dye=SLATE_BLUE)
            px = sx * (s.w * 0.5 - 2.38)
            pz = sz * (s.d * 0.5 - 1.98)
            upper.slab((px, crown_y + 0.16, pz), (2.28, 0.32, 1.88), GRANITE, "Kraft", CORE)
            upper.slab((px, crown_y + 0.35, pz), (2.40, 0.07, 2.00), "ece8df", "Card", SAND)
            upper.slab((px, crown_y + 0.40, pz), (1.96, 0.12, 1.56), "558a4b", "Leaf")
            for k in range(3):
                off_x = (k - 1) * 0.56
                paper_flower_cluster(upper, px + off_x, crown_y + 0.46, pz + (0.22 if k % 2 else -0.22), seed=k * 7 + (sx + 2) * 3 + sz, scale=0.92)

    # Grand iconic rounded cream-and-silver 'rice cooker' Library shell spanning the roof footprint.
    rice_cooker_dome(
        upper,
        crown_y,
        rx=min(s.w * 0.42, 11.4),
        rz=min(s.d * 0.42, 7.6),
        drum_h=1.75,
        dome_h=4.65,
    )


def _admin_crown(book: Book, s: Plot, upper: Part, top: float) -> None:
    """Classical-modern 6-column pediment portico and soaring 9m+ belfry clock tower."""
    base = BASE + (LOBBY if s.room else 2.94)
    z_front = -s.d * 0.5
    # 6 classical round columns at z_front - 0.88 (front plinth stays 0.56m clear of front road).
    # Widened central bay (+/- 2.95) frames the doorway and Plate_Admin with zero overlap.
    col_xs = (-6.75, -4.85, -2.95, 2.95, 4.85, 6.75)
    col_z = z_front - 0.88
    portico_w = 14.3
    entab_y = top + 0.26

    for cx in col_xs:
        classical_column(book, upper, cx, col_z, 0.0, entab_y - 0.14, 0.24, collide=True)

    # Recessed spandrel arches and classical mullioned lights behind the 6 columns.
    for i in range(len(col_xs) - 1):
        left_x, right_x = col_xs[i], col_xs[i + 1]
        mid_x = (left_x + right_x) * 0.5
        bay_w = (right_x - left_x) - 0.34
        if bay_w >= 1.3:
            arched_window_bay(
                upper,
                mid_x,
                z_front - 0.12,
                min(bay_w, 2.45 if i == 2 else bay_w),
                base + 0.18,
                top - 0.12,
                surround=IVORY,
                accent=TERRACOTTA,
            )
    # Flanking outer wings beyond the 6-column portico.
    for side in (-1, 1):
        wing_x = side * (s.w * 0.5 - 2.35)
        if abs(wing_x) > 7.6:
            arched_window_bay(upper, wing_x, z_front - 0.08, 2.15, base + 0.18, top - 0.16, surround=IVORY, accent=SLATE_BLUE)
            for edge_off in (-1.35, 1.35):
                upper.slab((wing_x + edge_off, (base + top) * 0.5, z_front - 0.12), (0.24, top - base, 0.24), IVORY, "Kraft", SAND)

    # Triangular pediment crowning the 6-column portico.
    pediment_fronton(upper, entab_y + 0.16, col_z - 0.30, portico_w, 2.15, 2.05, roof_dye=ROOF_SLATE, tympanum_dye=SAND)
    book.block((0, entab_y - 0.24, z_front - 0.56), portico_w, 1.18, 2.45, parent=upper)

    # Stepped cornice, restrained modern hipped slate roof and symmetrical skylight clock pavilion.
    crown_y = stepped_cornice(upper, top, s.w, s.d, accent=SLATE_BLUE, overhang=0.40)
    hipped_cornice_roof(upper, 0, crown_y, 0, s.w - 0.12, s.d - 0.12, 1.15, dye=ROOF_SLATE, overhang=0.22)
    admin_modern_crown(upper, crown_y + 0.92, s.w, s.d)


def _language_hall(s: Plot, upper: Part, top: float) -> None:
    """Tall arched mullion windows, pilasters, steep hipped roof and glowing ridge lantern."""
    base = BASE + (LOBBY if s.room else 2.94)
    if top - base >= 1.8:
        bays = max(3, round((s.w - 1.4) / 2.65))
        pitch = (s.w - 1.2) / bays
        for face_sign, rot_y in ((-1, 0), (1, 180)):
            upper.local((0, 0, face_sign * s.d * 0.5), (0, rot_y, 0))
            for i in range(bays):
                bx = (i + 0.5 - bays * 0.5) * pitch
                arched_window_bay(
                    upper,
                    bx,
                    -0.06,
                    pitch * 0.74,
                    base + 0.18,
                    top - 0.14,
                    surround=IVORY,
                    accent=TERRACOTTA,
                )
            for i in range(bays + 1):
                px = (i - bays * 0.5) * pitch
                upper.slab((px, (base + top) * 0.5, -0.11), (0.22, top - base, 0.24), IVORY, "Kraft", SAND)
        upper.local()

    crown_y = stepped_cornice(upper, top, s.w, s.d, accent=SLATE_BLUE, overhang=0.36)
    hipped_cornice_roof(upper, 0, crown_y, 0, s.w, s.d, min(1.65, s.d * 0.16), dye=ROOF_SLATE, overhang=0.24)
    skylight_lantern(upper, crown_y + min(1.35, s.d * 0.12), min(7.2, s.w * 0.42), min(3.4, s.d * 0.30))


def _activity_canopy(s: Plot, upper: Part, top: float) -> None:
    """Sweeping multi-tier folded accordion origami shell roof, banners and glowing sconces."""
    base = BASE + (LOBBY if s.room else 2.94)
    z_front = -s.d * 0.5
    fascia_w = min(s.w - 1.4, max(5.6, s.w * 0.74))
    if top - base >= 1.4:
        curtain_mullions(
            upper,
            0.0,
            z_front - 0.14,
            fascia_w,
            base + 0.12,
            top - 0.06,
            max(4, round(fascia_w / 1.5)),
            max(1, s.floors - 1),
            frame=SLATE_BLUE,
        )
        fins = max(5, round(fascia_w / 2.2))
        fin_step = fascia_w / fins
        for i in range(fins + 1):
            fx = (i / fins - 0.5) * fascia_w
            upper.slab((fx, (base + top) * 0.5, z_front - 0.24), (0.11, top - base - 0.06, 0.28), BRONZE, "Card", GOLD)
            # Recessed warm vermilion & gold folded origami colonnade banners between outer bays.
            if i < fins and abs(fx + fin_step * 0.5) > 2.2:
                bx = fx + fin_step * 0.5
                bh = min(2.05, (top - base) * 0.72)
                by_top = top - 0.22
                by_bot = by_top - bh
                b_dye = LANTERN_RED if i % 2 == 0 else TERRACOTTA
                upper.cut(
                    [
                        (bx - 0.36, by_top),
                        (bx + 0.36, by_top),
                        (bx + 0.36, by_bot + 0.28),
                        (bx, by_bot),
                        (bx - 0.36, by_bot + 0.28),
                    ],
                    z_front - 0.26,
                    0.032,
                    b_dye,
                    "Origami",
                    GOLD,
                )
                upper.slab((bx, by_top + 0.02, z_front - 0.27), (0.82, 0.055, 0.055), GOLD, "Gold")
                upper.slab((bx, by_bot + 0.42, z_front - 0.29), (0.48, 0.045, 0.02), GOLD, "Gold")

    # Exterior glowing lantern sconces flanking the front concourse high above head height.
    sconce_xs = [side * off for side in (-1, 1) for off in (3.4, min(s.w * 0.5 - 1.2, 7.6))]
    for sx in sconce_xs:
        upper.slab((sx, 2.68, z_front - 0.14), (0.14, 0.10, 0.28), BRONZE, "Card")
        upper.slab((sx, 2.48, z_front - 0.24), (0.24, 0.36, 0.24), WARM_LAMP, "Lamplight")
        upper.slab((sx, 2.70, z_front - 0.24), (0.30, 0.07, 0.30), SLATE_BLUE, "Card", GOLD)

    crown_y = stepped_cornice(upper, top, s.w, s.d, accent=SLATE_BLUE, overhang=0.40)

    # Tier 1: Wide sweeping folded origami accordion shell across the full hall.
    waves = max(6, round(s.w / 2.2))
    span_x = s.w + 0.88
    half_z = s.d * 0.5 + 0.48
    seg = span_x / waves
    for i in range(waves):
        x0 = -span_x * 0.5 + i * seg
        xm = x0 + seg * 0.5
        x1 = x0 + seg
        arch_lift = 0.34 * (1.0 - abs((i + 0.5) / waves - 0.5) * 2.0)
        crest = crown_y + 0.84 + arch_lift
        valley = crown_y + 0.16
        p1 = [(x0, valley, -half_z), (xm, crest, -half_z - 0.22), (xm, crest, half_z + 0.22), (x0, valley, half_z)]
        p2 = [(xm, crest, -half_z - 0.22), (x1, valley, -half_z), (x1, valley, half_z), (xm, crest, half_z + 0.22)]
        upper.panel(p1, (0, -0.075, 0), IVORY if i % 2 == 0 else SAND, "Origami", SLATE_BLUE)
        upper.panel(p2, (0, -0.075, 0), SAND if i % 2 == 0 else "e3d2b4", "Origami", SLATE_BLUE)
        upper.beam((xm, crest, -half_z - 0.22), (xm, crest, half_z + 0.22), 0.085, SLATE_BLUE)

    # Glowing backlit foyer skylight ribbon collar supporting Tier 2.
    t2_w = s.w * 0.72
    t2_d = s.d * 0.64
    ribbon_y = crown_y + 1.02
    upper.slab((0, ribbon_y + 0.28, 0), (t2_w - 0.22, 0.52, t2_d - 0.22), WARM_LAMP, "Lamplight")
    upper.slab((0, ribbon_y + 0.28, 0), (t2_w, 0.58, t2_d), "7bc4d2", "Cellophane")
    for k in range(7):
        mx = (k / 6 - 0.5) * (t2_w - 0.24)
        for sz in (-1, 1):
            upper.slab((mx, ribbon_y + 0.28, sz * (t2_d * 0.5)), (0.09, 0.62, 0.10), IVORY, "Card")

    # Tier 2: Elevated central origami accordion shell crown.
    t2_base = ribbon_y + 0.58
    t2_waves = max(4, waves - 2)
    t2_seg = (t2_w + 0.64) / t2_waves
    t2_hz = t2_d * 0.5 + 0.36
    for i in range(t2_waves):
        x0 = -(t2_w + 0.64) * 0.5 + i * t2_seg
        xm = x0 + t2_seg * 0.5
        x1 = x0 + t2_seg
        crest = t2_base + 0.92 + 0.28 * (1.0 - abs((i + 0.5) / t2_waves - 0.5) * 2.0)
        valley = t2_base + 0.12
        q1 = [(x0, valley, -t2_hz), (xm, crest, -t2_hz - 0.18), (xm, crest, t2_hz + 0.18), (x0, valley, t2_hz)]
        q2 = [(xm, crest, -t2_hz - 0.18), (x1, valley, -t2_hz), (x1, valley, t2_hz), (xm, crest, t2_hz + 0.18)]
        upper.panel(q1, (0, -0.075, 0), TERRACOTTA if i % 2 == 0 else IVORY, "Origami", GOLD)
        upper.panel(q2, (0, -0.075, 0), IVORY if i % 2 == 0 else SAND, "Origami", GOLD)
        upper.beam((xm, crest, -t2_hz - 0.18), (xm, crest, t2_hz + 0.18), 0.09, GOLD, "Gold")


def _gym_stadium(upper: Part, s: Plot, ink: Stock, top: float) -> None:
    """Arched barrel-vault steel-truss stadium roof above terracotta sport fascia."""
    sport_hall(upper, s, ink, top, False)
    barrel_vault_truss(upper, top, s.w, s.d, rise=2.75, rib_count=9)
    # Glowing concourse lantern sconces flanking the stadium entrance.
    z_front = -s.d * 0.5
    for sx in (-6.8, -3.6, 3.6, 6.8):
        upper.slab((sx, 2.75, z_front - 0.16), (0.14, 0.10, 0.28), SLATE_BLUE, "Card")
        upper.slab((sx, 2.55, z_front - 0.26), (0.24, 0.36, 0.24), WARM_LAMP, "Lamplight")
        upper.slab((sx, 2.78, z_front - 0.26), (0.30, 0.07, 0.30), TERRACOTTA, "Card", GOLD)


def _academic_hall(upper: Part, s: Plot, top: float, ink: Stock) -> None:
    """Pitched scholar roofs, skylight ridges, warm belt courses and zone-coded entrance canopies."""
    base = BASE + (LOBBY if s.room else 2.94)
    key = sum(map(ord, s.id))
    is_teach = s.id in _TEACH_BLADE_TONES
    blade_dye = _TEACH_BLADE_TONES.get(s.id, SLATE_BLUE if s.form in ("lab", "research") else SAND)

    # Zone-themed colour-coded origami sunshade blades, recessed sills and warm horizontal belt bands.
    if top > base + 0.3:
        upper_floors = max(1, s.floors - 1)
        for side in (-1, 1):
            upper.local(rot=(0, 180 if side == 1 else 0, 0))
            for j in range(upper_floors):
                y = base + j * STOREY
                upper.slab((0, y - 0.05, -s.d * 0.5 - 0.22), (s.w + 0.18, 0.13, 0.48), IVORY, "Kraft", CORE)
                upper.slab((0, y - 0.10, -s.d * 0.5 - 0.46), (s.w + 0.20, 0.055, 0.048), blade_dye)
                # Warm brick-and-stone horizontal accent belt between mid-level storeys on TeachA..I.
                if is_teach and j == 1:
                    upper.slab((0, y - 0.22, -s.d * 0.5 - 0.14), (s.w + 0.12, 0.14, 0.24), blade_dye, "Book", tint(blade_dye, -0.25))
                # Recessed window sills grounding each bay.
                bays = max(4, round(s.w / 2.6))
                for b in range(bays):
                    bx = ((b + 0.5) / bays - 0.5) * (s.w - 1.2)
                    upper.slab((bx, y + 0.72, -s.d * 0.5 - 0.10), (1.35, 0.075, 0.18), SAND, "Kraft", CORE)
            count = max(4, ceil(s.w / 2.75))
            for i in range(count + 1):
                x = (i / count - 0.5) * (s.w - 0.20)
                upper.slab((x, (base + top) * 0.5, -s.d * 0.5 - 0.28), (0.11, top - base, 0.46), blade_dye, "Origami", IVORY)
        upper.local()
        # Wrap warm horizontal stone-and-accent belt bands across the East and West end walls too.
        for side_x in (-1, 1):
            wx = side_x * (s.w * 0.5 + 0.10)
            upper.slab((wx, base - 0.05, 0), (0.20, 0.14, s.d + 0.16), IVORY, "Kraft", CORE)
            if is_teach and upper_floors >= 2:
                mid_y = base + STOREY - 0.14
                upper.slab((wx, mid_y, 0), (0.22, 0.16, s.d + 0.18), blade_dye, "Book", tint(blade_dye, -0.25))
            upper.slab((wx, top - 0.16, 0), (0.20, 0.14, s.d + 0.16), SAND, "Kraft", CORE)
        # End-wall corner pilasters anchoring the silhouette.
        for side_x in (-1, 1):
            for side_z in (-1, 1):
                upper.slab(
                    (side_x * (s.w * 0.5 - 0.28), (base + top) * 0.5, side_z * (s.d * 0.5 - 0.14)),
                    (0.56, top - base, 0.36),
                    ink.paper,
                    "Kraft",
                    SAND,
                )

    # Distinct colour-coded entrance canopy spanning above casing() and Plate_Teach* on TeachA..I (no road overlap, no posts).
    if is_teach:
        z_front = -s.d * 0.5
        can_y = max(base - 0.14, BASE + 2.36 + 0.92)
        can_w = min(s.w - 3.6, 8.6)
        can_d = 1.04
        upper.slab((0.0, can_y, z_front - can_d * 0.5), (can_w, 0.11, can_d), IVORY, "Kraft", SAND)
        upper.slab((0.0, can_y + 0.14, z_front - can_d * 0.5 - 0.04), (can_w + 0.28, 0.19, can_d + 0.18), blade_dye, "Card", tint(blade_dye, -0.22))
        for br_x in (-can_w * 0.42, can_w * 0.42):
            upper.beam((br_x, can_y - 0.38, z_front - 0.08), (br_x, can_y - 0.04, z_front - can_d + 0.14), 0.075, BRONZE)
        for dl_x in (-2.4, 0.0, 2.4):
            upper.disc((dl_x, can_y - 0.055, z_front - can_d * 0.64), 0.135, 0.022, WARM_LAMP, "Lamplight", 10)

    # Deep cornice + varied hipped or gabled pitched roof (zero flat boxy roofs!).
    crown_y = stepped_cornice(upper, top, s.w, s.d, accent=blade_dye, overhang=0.34)
    rise = min(1.65, s.d * 0.15)
    roof_dye = ROOF_SLATE if s.form == "lab" else (SLATE_BLUE if key % 3 == 0 else ROOF_SLATE)
    if key % 2 == 0:
        hipped_cornice_roof(upper, 0, crown_y, 0, s.w, s.d, rise, dye=roof_dye, overhang=0.24)
    else:
        gabled_cornice_roof(upper, 0, crown_y, 0, s.w, s.d, rise, dye=roof_dye, overhang=0.26, gable_dye=IVORY)

    # Subtle pitched skylight ridge monitor + folded roof dormers enriching TeachA..I silhouettes.
    if is_teach:
        y_ridge = crown_y + 0.18 + rise
        mon_w = min(s.w - 7.8, 10.2)
        if mon_w >= 4.0:
            mon_d = 1.68
            upper.slab((0.0, y_ridge - 0.06, 0.0), (mon_w + 0.24, 0.28, mon_d + 0.24), IVORY, "Kraft", SAND)
            upper.slab((0.0, y_ridge + 0.20, 0.0), (mon_w - 0.24, 0.24, mon_d - 0.26), "f6e2ae", "Lamplight")
            upper.slab((0.0, y_ridge + 0.22, 0.0), (mon_w, 0.30, mon_d), "7bc4d2", "Cellophane")
            for sz_m in (-1, 1):
                upper.panel(
                    [
                        (-mon_w * 0.5 - 0.10, y_ridge + 0.38, sz_m * (mon_d * 0.5 + 0.10)),
                        (mon_w * 0.5 + 0.10, y_ridge + 0.38, sz_m * (mon_d * 0.5 + 0.10)),
                        (mon_w * 0.5 + 0.10, y_ridge + 0.72, 0.0),
                        (-mon_w * 0.5 - 0.10, y_ridge + 0.72, 0.0),
                    ],
                    (0, -0.04, 0),
                    blade_dye,
                    "Origami",
                    IVORY,
                )
            rib_n = max(4, round(mon_w / 1.9))
            for k in range(rib_n + 1):
                rx = (k / rib_n - 0.5) * mon_w
                for sz_m in (-1, 1):
                    upper.slab((rx, y_ridge + 0.22, sz_m * (mon_d * 0.5 + 0.02)), (0.065, 0.32, 0.075), IVORY, "Card")
            upper.beam((-mon_w * 0.5 - 0.12, y_ridge + 0.73, 0.0), (mon_w * 0.5 + 0.12, y_ridge + 0.73, 0.0), 0.075, IVORY)
        # Pair of crisp subtle dormer vents rising cleanly above the front roof slope.
        dorm_z = -s.d * 0.26
        dorm_y = crown_y + 0.64
        for dx in (-s.w * 0.24, s.w * 0.24):
            upper.slab((dx, dorm_y + 0.36, dorm_z), (1.44, 0.72, 1.38), IVORY, "Kraft", SAND)
            upper.slab((dx, dorm_y + 0.42, dorm_z - 0.71), (0.88, 0.38, 0.04), CURTAIN_GLASS, "Window")
            upper.slab((dx, dorm_y + 0.76, dorm_z), (1.62, 0.10, 1.52), blade_dye, "Card", IVORY)

    # Corner stair-tower lantern pavilion(s) rising cleanly above the eaves.
    tower_side = -1 if key % 2 == 0 else 1
    tx = tower_side * (s.w * 0.5 - 1.95)
    tz = s.d * 0.5 - 1.75
    stair_tower_pavilion(upper, tx, crown_y + 0.08, tz, 3.3, 3.0, 2.05, wall_dye=IVORY, roof_dye=blade_dye)
    if s.w >= 21.0:
        stair_tower_pavilion(upper, -tx, crown_y + 0.08, tz, 2.9, 2.8, 1.65, wall_dye=SAND, roof_dye=roof_dye)


def _canteen_hall(upper: Part, s: Plot, top: float) -> None:
    """Warm timber-slat entrance pergola, hanging glowing paper lanterns and roof lantern."""
    z_front = -s.d * 0.5
    pergola_y = 3.22
    pergola_w = min(s.w - 1.0, max(9.6, s.w * 0.84))
    pergola_d = 0.96

    # Cantilevered timber-slat entrance pergola (anchored into upper wall with knee braces).
    upper.slab((0, pergola_y + 0.08, z_front - pergola_d * 0.5), (pergola_w + 0.18, 0.11, 0.12), BRONZE, "Kraft", SHADOW)
    upper.slab((0, pergola_y + 0.08, z_front - pergola_d + 0.06), (pergola_w + 0.24, 0.14, 0.14), "8f4b2c", "Kraft", GOLD)
    slats = max(12, round(pergola_w / 0.72))
    for i in range(slats + 1):
        sx = (i / slats - 0.5) * pergola_w
        upper.slab((sx, pergola_y + 0.14, z_front - pergola_d * 0.5), (0.075, 0.11, pergola_d + 0.12), "c47b47", "Kraft", CORE)
    braces = max(4, round(pergola_w / 3.4))
    for k in range(braces + 1):
        bx = (k / braces - 0.5) * (pergola_w - 0.6)
        if abs(bx) < 1.9:
            continue
        upper.beam((bx, pergola_y - 0.42, z_front - 0.06), (bx, pergola_y + 0.04, z_front - pergola_d + 0.10), 0.085, "8f4b2c")

    # String of glowing red-and-gold folded paper lanterns hanging beneath the pergola eaves.
    lanterns = max(5, round(pergola_w / 2.2))
    for j in range(lanterns):
        lx = ((j + 0.5) / lanterns - 0.5) * (pergola_w - 1.2)
        if abs(lx) < 1.65:
            continue
        hanging_paper_lantern(upper, lx, pergola_y + 0.02, z_front - pergola_d + 0.18, radius=0.20, height=0.28)
        if j < lanterns - 1:
            nx = ((j + 1.5) / lanterns - 0.5) * (pergola_w - 1.2)
            if abs(nx) >= 1.65:
                upper.beam((lx, pergola_y - 0.06, z_front - pergola_d + 0.18), (nx, pergola_y - 0.06, z_front - pergola_d + 0.18), 0.024, GOLD, "Gold")

    crown_y = stepped_cornice(upper, top, s.w, s.d, accent=TERRACOTTA, overhang=0.34)
    hipped_cornice_roof(upper, 0, crown_y, 0, s.w, s.d, min(1.55, s.d * 0.15), dye=TERRACOTTA if s.id == "ZhongnanDining" else ROOF_SLATE, overhang=0.26)
    skylight_lantern(upper, crown_y + min(1.12, s.d * 0.11), min(7.6, s.w * 0.44), min(3.8, s.d * 0.34), glass="86c6cf")


def _dorm_hall(upper: Part, s: Plot, top: float, ink: Stock) -> None:
    """Warm hipped dorm roof with folded dormer gables, slatted balconies, boxes and AC louvers."""
    crown_y = stepped_cornice(upper, top, s.w, s.d, accent=ink.roof, overhang=0.28)
    rise = min(1.55, s.d * 0.16)
    hipped_cornice_roof(upper, 0, crown_y, 0, s.w, s.d, rise, dye=ink.roof, overhang=0.26)

    # Folded dormer gables tucked along the front roof slope.
    dormers = 3 if s.w >= 17.0 else 2
    dormer_z = -s.d * 0.28
    dormer_y = crown_y + 0.38
    for i in range(dormers):
        dx = ((i + 0.5) / dormers - 0.5) * (s.w - 4.2)
        dw, dh, dd = 1.65, 0.86, 1.45
        upper.slab((dx, dormer_y + dh * 0.5, dormer_z), (dw, dh, dd), IVORY, "Kraft", SAND)
        upper.slab((dx, dormer_y + dh * 0.52, dormer_z - dd * 0.5 - 0.02), (dw * 0.62, dh * 0.56, 0.04), CURTAIN_GLASS, "Window")
        upper.slab((dx, dormer_y + dh * 0.52, dormer_z - dd * 0.5 - 0.045), (0.04, dh * 0.58, 0.04), IVORY)
        # Pitched triangular dormer roof cap.
        half_w = dw * 0.5 + 0.16
        for side_d in (-1, 1):
            upper.panel(
                [
                    (dx, dormer_y + dh + 0.48, dormer_z - dd * 0.5 - 0.16),
                    (dx + side_d * half_w, dormer_y + dh - 0.02, dormer_z - dd * 0.5 - 0.16),
                    (dx + side_d * half_w, dormer_y + dh - 0.02, dormer_z + dd * 0.68),
                    (dx, dormer_y + dh + 0.48, dormer_z + dd * 0.68),
                ],
                (0, -0.055, 0),
                tint(ink.roof, 0.08 if side_d > 0 else -0.06),
                "Origami",
                CORE,
            )
        upper.cut(
            [(dx - half_w + 0.12, dormer_y + dh), (dx + half_w - 0.12, dormer_y + dh), (dx, dormer_y + dh + 0.44)],
            dormer_z - dd * 0.5 - 0.02,
            0.05,
            SAND,
            "Card",
            CORE,
        )

    if s.floors < 2:
        return

    base0 = BASE + (LOBBY if s.room else 2.94)
    z_front = -s.d * 0.5
    bays = max(4, round((s.w - 0.8) / 3.0))
    step = (s.w - 0.72) / bays
    washi_tones = ("519da4", "f0c36f", "d86d6a", "78a869", "79a3c4")

    for row in range(s.floors - 1):
        y = base0 + row * STOREY
        high = min(STOREY - 0.12, top - y - 0.08)
        if high <= 0.4:
            continue
        # Projecting balcony slab + rhythmic horizontal rail slats.
        upper.slab((0, y - 0.03, z_front - 0.39), (s.w - 0.36, 0.13, 0.76), IVORY, "Kraft", SAND)
        for slat_y in (0.28, 0.52, 0.76, 0.96):
            upper.slab((0, y + slat_y, z_front - 0.75), (s.w - 0.34, 0.055 if slat_y > 0.9 else 0.036, 0.055), SLATE_BLUE if slat_y > 0.9 else IVORY)
        for k in range(bays + 1):
            dx = (k - bays * 0.5) * step
            upper.slab((dx, y + high * 0.5, z_front - 0.38), (0.12, high, 0.70), IVORY, "Kraft", SAND)
            if k >= bays:
                continue
            bx = dx + step * 0.5
            # Subtle vertical pickets inside each bay.
            for sub in (-0.28, 0.0, 0.28):
                upper.slab((bx + sub * step, y + 0.48, z_front - 0.74), (0.03, 0.88, 0.032), SAND)
            # Miniature exterior AC louver box tucked neatly beside alternating dividers.
            if (k + row) % 2 == 0:
                ac_x = dx + 0.42
                upper.slab((ac_x, y + 0.34, z_front - 0.22), (0.52, 0.38, 0.28), WARM_GREY, "Kraft", SLATE_BLUE)
                upper.oval((ac_x - 0.08, y + 0.34, z_front - 0.37), 0.13, 0.13, 0.025, SLATE_DARK, "Card", n=10)
                for grille_i in range(3):
                    upper.slab((ac_x + 0.14, y + 0.24 + grille_i * 0.10, z_front - 0.37), (0.14, 0.03, 0.02), IVORY)
            # Colourful folded Washi laundry or curtains.
            if (k + row * 2) % 3 == 0:
                upper.slab(
                    (bx + 0.16, y + 0.66, z_front - 0.79),
                    (min(0.64, step * 0.36), 0.48, 0.042),
                    washi_tones[(k + row) % len(washi_tones)],
                    "Washi",
                    IVORY,
                )
            # Terracotta flower box with leaf tufts and tiny folded blossoms.
            elif (k + row) % 3 == 1:
                upper.slab((bx, y + 0.16, z_front - 0.58), (0.58, 0.22, 0.26), TERRACOTTA, "Kraft", BRICK_DEEP)
                upper.slab((bx, y + 0.30, z_front - 0.58), (0.52, 0.11, 0.20), "699b52", "Leaf")
                for fl_i, fl_dye in enumerate((LANTERN_RED, GOLD, "f49aa8")):
                    upper.disc((bx + (fl_i - 1) * 0.15, y + 0.38, z_front - 0.58), 0.055, 0.03, fl_dye, "Origami", 6)


def _civic_hall(book: Book, s: Plot, root: Part, upper: Part, ink: Stock, top: float) -> None:
    """Crisp pitched scholar roof, dentil cornice and classical trim for civic/clinic halls."""
    crown_y = stepped_cornice(upper, top, s.w, s.d, accent=ink.sash, overhang=0.30)
    hipped_cornice_roof(upper, 0, crown_y, 0, s.w, s.d, min(1.35, s.d * 0.14), dye=ink.roof, overhang=0.22)
    if s.form == "clinic" or s.id in ("StudentService", "FacultyHouse"):
        skylight_lantern(upper, crown_y + min(0.95, s.d * 0.10), min(5.4, s.w * 0.36), min(2.8, s.d * 0.28))
    elevation(book, s, root, upper, ink, False, top)


def skywalks(book: Book, plan: Plan) -> None:
    """Span three elevated X-truss skylight skywalks at y >= 3.88 m with zero ground piers."""
    pairs = (("TeachA", "TeachB"), ("TeachG", "TeachH"), ("TeachE", "TeachF"))
    p: Part | None = None
    for id_a, id_b in pairs:
        if id_a not in plan.sites or id_b not in plan.sites:
            continue
        a = plan.sites[id_a]
        b = plan.sites[id_b]
        ax0, az0, ax1, az1 = a.outline.bounds
        bx0, bz0, bx1, bz1 = b.outline.bounds

        ox0, ox1 = max(ax0, bx0), min(ax1, bx1)
        oz0, oz1 = max(az0, bz0), min(az1, bz1)

        bridge_w = 2.08
        y_deck = 3.98
        y_eave = 6.32

        accent = _TEACH_BLADE_TONES.get(id_a, SLATE_BLUE)
        if ox1 - ox0 >= 2.4:
            z_lo, z_hi = min(az1, bz1), max(az0, bz0)
            span = z_hi - z_lo
            if 1.0 <= span <= 32.0:
                if p is None:
                    p = book.part("Skywalks")
                cx = (ox0 + ox1) * 0.5
                cz = (z_lo + z_hi) * 0.5
                _build_skywalk_span(book, p, cx, cz, bridge_w, span + 0.28, y_deck, y_eave, along_z=True, accent=accent)
                continue

        if oz1 - oz0 >= 2.4:
            x_lo, x_hi = min(ax1, bx1), max(ax0, bx0)
            span = x_hi - x_lo
            if 1.0 <= span <= 32.0:
                if p is None:
                    p = book.part("Skywalks")
                cz = (oz0 + oz1) * 0.5
                cx = (x_lo + x_hi) * 0.5
                _build_skywalk_span(book, p, cx, cz, span + 0.28, bridge_w, y_deck, y_eave, along_z=False, accent=accent)


def _build_skywalk_span(
    book: Book,
    p: Part,
    cx: float,
    cz: float,
    size_x: float,
    size_z: float,
    y_deck: float,
    y_eave: float,
    *,
    along_z: bool,
    accent: str = SLATE_BLUE,
) -> None:
    """Build one X-truss skywalk with flush end portals, translucent skylight and glowing soffit."""
    p.slab((cx, y_deck, cz), (size_x, 0.20, size_z), IVORY, "Kraft", SAND)
    p.slab((cx, y_deck - 0.13, cz), (size_x - 0.06, 0.07, size_z - 0.06), SLATE_BLUE, "Book", CORE)
    # Warm glowing Lamplight ceiling strip along the underside soffit (no frame edge on Lamplight).
    soffit_x = size_x * 0.34 if along_z else size_x - 0.85
    soffit_z = size_z - 0.85 if along_z else size_z * 0.34
    p.slab((cx, y_deck - 0.18, cz), (soffit_x, 0.04, soffit_z), WARM_LAMP, "Lamplight")

    length = size_z if along_z else size_x
    half_w = (size_x if along_z else size_z) * 0.5 - 0.07
    bays = max(5, round(length / 1.85))
    bay_len = (length - 0.24) / bays
    ridge_y = y_eave + 0.64

    # Refined architectural end portal collars seated flush against the adjacent building walls.
    portal_h = y_eave - 3.88 + 0.22
    for end_sign in (-1, 1):
        if along_z:
            ez = cz + end_sign * (size_z * 0.5 - 0.14)
            p.slab((cx, 3.88 + portal_h * 0.5, ez), (size_x + 0.36, portal_h, 0.30), IVORY, "Kraft", SAND)
            p.slab((cx, y_eave + 0.18, ez), (size_x + 0.54, 0.16, 0.42), accent, "Card", tint(accent, -0.24))
            p.cut(
                [
                    (cx - half_w - 0.18, y_eave + 0.24),
                    (cx + half_w + 0.18, y_eave + 0.24),
                    (cx, ridge_y + 0.16),
                ],
                ez - 0.18,
                0.36,
                IVORY,
                "Card",
                accent,
            )
        else:
            ex = cx + end_sign * (size_x * 0.5 - 0.14)
            p.slab((ex, 3.88 + portal_h * 0.5, cz), (0.30, portal_h, size_z + 0.36), IVORY, "Kraft", SAND)
            p.slab((ex, y_eave + 0.18, cz), (0.42, 0.16, size_z + 0.54), accent, "Card", tint(accent, -0.24))
            p.panel(
                [
                    (ex - 0.18, y_eave + 0.24, cz - half_w - 0.18),
                    (ex - 0.18, y_eave + 0.24, cz + half_w + 0.18),
                    (ex - 0.18, ridge_y + 0.16, cz),
                ],
                (0.36, 0.0, 0.0),
                IVORY,
                "Card",
                accent,
            )

    for side in (-1, 1):
        if along_z:
            rx = cx + side * half_w
            p.slab((rx, y_deck + 0.52, cz), (0.08, 0.84, size_z - 0.08), SAND, "Kraft", IVORY)
            p.slab((rx, y_deck + 0.98, cz), (0.11, 0.08, size_z - 0.04), SLATE_BLUE)
            p.slab((rx, y_eave, cz), (0.13, 0.14, size_z + 0.08), IVORY, "Card", SLATE_BLUE)
            p.slab((rx, (y_deck + 1.02 + y_eave) * 0.5, cz), (0.032, y_eave - y_deck - 1.10, size_z - 0.16), "8fc5d1", "Cellophane")
            for k in range(bays + 1):
                pz = cz - (length - 0.24) * 0.5 + k * bay_len
                p.beam((rx, y_deck + 0.10, pz), (rx, y_eave - 0.06, pz), 0.086, IVORY)
                if k < bays:
                    nz = pz + bay_len
                    # Diagonal X-truss girder web struts.
                    p.beam((rx, y_deck + 0.14, pz), (rx, y_eave - 0.10, nz), 0.056, SLATE_BLUE)
                    p.beam((rx, y_eave - 0.10, pz), (rx, y_deck + 0.14, nz), 0.056, SLATE_BLUE)
            # Pitched translucent skylight slope.
            p.panel(
                [
                    (cx + side * (half_w + 0.14), y_eave + 0.06, cz - size_z * 0.5),
                    (cx + side * (half_w + 0.14), y_eave + 0.06, cz + size_z * 0.5),
                    (cx, ridge_y, cz + size_z * 0.5),
                    (cx, ridge_y, cz - size_z * 0.5),
                ],
                (0, -0.04, 0),
                "96d4dd",
                "Cellophane",
                IVORY,
            )
            for k in range(bays + 1):
                pz = cz - (length - 0.24) * 0.5 + k * bay_len
                p.beam((cx + side * (half_w + 0.14), y_eave + 0.06, pz), (cx, ridge_y, pz), 0.065, IVORY)
        else:
            rz = cz + side * half_w
            p.slab((cx, y_deck + 0.52, rz), (size_x - 0.08, 0.84, 0.08), SAND, "Kraft", IVORY)
            p.slab((cx, y_deck + 0.98, rz), (size_x - 0.04, 0.08, 0.11), SLATE_BLUE)
            p.slab((cx, y_eave, rz), (size_x + 0.08, 0.14, 0.13), IVORY, "Card", SLATE_BLUE)
            p.slab((cx, (y_deck + 1.02 + y_eave) * 0.5, rz), (size_x - 0.16, y_eave - y_deck - 1.10, 0.032), "8fc5d1", "Cellophane")
            for k in range(bays + 1):
                px = cx - (length - 0.24) * 0.5 + k * bay_len
                p.beam((px, y_deck + 0.10, rz), (px, y_eave - 0.06, rz), 0.086, IVORY)
                if k < bays:
                    nx = px + bay_len
                    # Diagonal X-truss girder web struts.
                    p.beam((px, y_deck + 0.14, rz), (nx, y_eave - 0.10, rz), 0.056, SLATE_BLUE)
                    p.beam((px, y_eave - 0.10, rz), (nx, y_deck + 0.14, rz), 0.056, SLATE_BLUE)
            # Pitched translucent skylight slope.
            p.panel(
                [
                    (cx - size_x * 0.5, y_eave + 0.06, cz + side * (half_w + 0.14)),
                    (cx + size_x * 0.5, y_eave + 0.06, cz + side * (half_w + 0.14)),
                    (cx + size_x * 0.5, ridge_y, cz),
                    (cx - size_x * 0.5, ridge_y, cz),
                ],
                (0, -0.04, 0),
                "96d4dd",
                "Cellophane",
                IVORY,
            )
            for k in range(bays + 1):
                px = cx - (length - 0.24) * 0.5 + k * bay_len
                p.beam((px, y_eave + 0.06, cz + side * (half_w + 0.14)), (px, ridge_y, cz), 0.065, IVORY)

    # Central roof ridge beam.
    if along_z:
        p.beam((cx, ridge_y + 0.02, cz - size_z * 0.5), (cx, ridge_y + 0.02, cz + size_z * 0.5), 0.10, SLATE_BLUE)
    else:
        p.beam((cx - size_x * 0.5, ridge_y + 0.02, cz), (cx + size_x * 0.5, ridge_y + 0.02, cz), 0.10, SLATE_BLUE)

    # Bottom collider sits strictly at y = 3.88 m (>= 3.85 m) with zero ground piers.
    book.block((cx, 3.88, cz), size_x, size_z, ridge_y - 3.88 + 0.12, parent=p)


def make() -> None:
    """Generate Blender master and folio cuts for XisuChanganHalls."""
    plan = Plan("XisuChangan")
    book = Book(plan.name + "Halls")
    for site in plan.sites.values():
        if site.form == "gate":
            gate(book, site)
        if site.form in OPEN:
            continue
        ink = palette(site)
        for s in site.blocks:
            root = book.part(s.id, (s.x, plan.floor(s.x, s.z) - GROUND, s.z), (0, s.angle, 0))
            upper = book.part("Upper_" + s.id, parent=root)
            top = shell(book, s, root, upper, ink, False)

            if s.id == "Library" or s.form == "library":
                _library_crown(book, s, root, upper, top)
            elif s.id == "Admin":
                _admin_crown(book, s, upper, top)
            elif s.id in ("Qizhi", "IntlCenter") or s.form == "school":
                _language_hall(s, upper, top)
            elif s.id == "Activity" or s.form == "auditorium":
                _activity_canopy(s, upper, top)
            elif s.form in ("teaching", "lab", "research"):
                _academic_hall(upper, s, top, ink)
            elif s.form == "gym":
                _gym_stadium(upper, s, ink, top)
            elif s.form == "dining":
                _canteen_hall(upper, s, top)
            elif s.form == "house":
                _dorm_hall(upper, s, top, ink)
            else:
                _civic_hall(book, s, root, upper, ink, top)

            if s.room:
                furnish(book, s, root)

    skywalks(book, plan)
    book.save()
