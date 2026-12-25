"""Historic 1952 brick halls, gates, Tang eaves and clock spire for XISU Yanta."""
from __future__ import annotations

from dataclasses import replace
from math import ceil

from campus_facades import BASE, LOBBY, Stock, plaque, roof, shell, sides
from campus_plan import GROUND, OPEN, Plan, Plot
from craft import CORE, CREAM, CUT, GOLD, KRAFT, NAVY, PALE, SHADOW, TEAL, Book, Part, tint
from garden import blossom, tuft
from north_stock import STOREY
from xisu_yanta_arch import (
    BRICK,
    BRICK_DEEP,
    BRICK_WARM,
    GLASS,
    GOLD_TRIM,
    IRON,
    OCHRE,
    PLASTER,
    SLATE,
    SLATE_LIGHT,
    STONE,
    TIMBER,
    VERMILION,
    WARM_GLOW,
    arched_window,
    balcony_ironwork,
    cornice_band,
    dormer,
    fluted_column,
    fronton,
    heritage_spire,
    hip_roof,
    lantern_sconce,
    tang_roof,
)
from xisu_yanta_rooms import furnish

_PEONY_TONES = ("d94c64", "f399ab", "ffd166", CREAM)


def palette(s: Plot) -> Stock:
    """Assign 1950s red-brick, limestone plaster and vintage dark-slate roof stocks."""
    key = sum(map(ord, s.id))
    if s.form == "heritage":
        return Stock(BRICK, PLASTER, IRON, SLATE, BRICK_DEEP)
    if s.form == "han":
        return Stock("f2e4ca", PLASTER, TIMBER, SLATE, VERMILION)
    if s.form == "library":
        return Stock("e6dfd2", PLASTER, "2e6f70", SLATE, "5a6f75")
    if s.form == "admin":
        return Stock("e3cda9", PLASTER, IRON, SLATE, "8b5d3b")
    if s.form == "auditorium":
        return Stock("b84b39", PLASTER, IRON, SLATE, BRICK_DEEP)
    if s.form == "school":
        paper = (BRICK_WARM, "e8d7bb", BRICK, "dec6a3")[key % 4]
        return Stock(paper, PLASTER, IRON, SLATE, tint(paper, -0.32))
    if s.form == "teaching":
        paper = ("c45943", "ba4f3c")[key % 2]
        return Stock(paper, PLASTER, IRON, SLATE, BRICK_DEEP)
    if s.form == "lab":
        return Stock("e7dcc8", PLASTER, IRON, SLATE, "5a6f75")
    if s.form == "gym":
        return Stock("b54a3a", PLASTER, IRON, SLATE, BRICK_DEEP)
    if s.form == "dining":
        return Stock("cc6642", PLASTER, TIMBER, SLATE, "88412a")
    if s.form == "clinic":
        return Stock("f1e8d6", PLASTER, "2e6f70", SLATE, "567675")
    if s.form == "house":
        warm = ("c76148", "d68a5f", "bc553e", "dea476")[key % 4]
        roof_dye = "9e4633" if key % 2 == 0 else SLATE
        return Stock(warm, PLASTER, IRON, roof_dye, tint(warm, -0.30))
    return Stock(BRICK, PLASTER, IRON, SLATE, BRICK_DEEP)


def _brick_guard_tower(book: Book, p: Part, x: float, z: float, w: float, d: float, h: float) -> None:
    """Fold a 1952 red-brick gate guard tower with plaster quoins, hipped slate roof and lantern top."""
    p.slab((x, 0.28, z), (w + 0.24, 0.56, d + 0.24), STONE, "Kraft", CORE)
    p.slab((x, 0.64, z), (w + 0.14, 0.16, d + 0.14), OCHRE, "Card", CORE)
    p.slab((x, 0.72 + (h - 0.72) * 0.5, z), (w, h - 0.72, d), BRICK, "Kraft", BRICK_DEEP)
    # Corner limestone quoins.
    for sx in (-1, 1):
        for sz in (-1, 1):
            for tier in range(6):
                qy = 1.05 + tier * ((h - 1.55) / 6)
                qw = 0.28 if tier % 2 == 0 else 0.19
                p.slab((x + sx * (w * 0.5 - 0.04), qy, z + sz * (d * 0.5 - 0.04)), (qw, 0.34, qw), PLASTER, "Card", OCHRE)
    # Arched sentry windows on all four tower faces so 3/4 views stay architecturally rich.
    for sign in (-1, 1):
        p.local((x, 0, z + sign * d * 0.5), (0, 0 if sign < 0 else 180, 0))
        arched_window(p, 0.0, -0.02, min(1.24, w * 0.52), 1.48, 3.05, 3.88, BRICK, depth=0.10, border=0.09, glow=True)
        p.local((x + sign * w * 0.5, 0, z), (0, -90 * sign, 0))
        arched_window(p, 0.0, -0.02, min(1.48, d * 0.38), 1.72, 3.12, 3.92, BRICK, depth=0.10, border=0.09, glow=True)
    p.local()
    # Cornice belt with dentil frieze, hipped slate roof and glowing glass cupola lantern.
    p.slab((x, h - 0.18, z), (w + 0.36, 0.24, d + 0.36), PLASTER, "Card", OCHRE)
    for sign in (-1, 1):
        for k in range(-2, 3):
            p.slab((x + k * (w * 0.21), h - 0.34, z + sign * (d * 0.5 + 0.08)), (0.12, 0.11, 0.10), PLASTER, "Card")
            p.slab((x + sign * (w * 0.5 + 0.08), h - 0.34, z + k * (d * 0.19)), (0.10, 0.11, 0.12), PLASTER, "Card")
    hip_roof(p, x, h, z, w, d, 1.05, dye=SLATE, lip=0.26)
    # Stepped limestone base collar seated directly on the tower roof ridge with glazed iron cupola.
    cupola_y = h + 1.18
    p.slab((x, cupola_y + 0.06, z), (1.36, 0.20, 1.36), STONE, "Kraft", CORE)
    p.slab((x, cupola_y + 0.22, z), (1.18, 0.16, 1.18), PLASTER, "Card", OCHRE)
    p.slab((x, cupola_y + 0.64, z), (0.86, 0.72, 0.86), WARM_GLOW, "Lamplight")
    # Horizontal mid-glazing bar and crisp cream-stone corner pilasters framing all four glowing panes.
    p.slab((x, cupola_y + 0.62, z), (0.94, 0.048, 0.94), IRON)
    for sx in (-1, 1):
        for sz in (-1, 1):
            px, pz = x + sx * 0.46, z + sz * 0.46
            p.slab((px, cupola_y + 0.64, pz), (0.14, 0.76, 0.14), PLASTER, "Card", OCHRE)
        p.slab((x + sx * 0.44, cupola_y + 0.64, z), (0.045, 0.74, 0.045), IRON)
        p.slab((x, cupola_y + 0.64, z + sx * 0.44), (0.045, 0.74, 0.045), IRON)
    p.slab((x, cupola_y + 1.02, z), (1.26, 0.11, 1.26), PLASTER, "Card", OCHRE)
    hip_roof(p, x, cupola_y + 1.06, z, 1.18, 1.18, 0.56, dye=SLATE, lip=0.16)
    p.rod((x, cupola_y + 1.72, z), (x, cupola_y + 2.04, z), 0.048, GOLD_TRIM, "Gold", 8, 0.016)
    p.disc((x, cupola_y + 1.84, z), 0.115, 0.10, GOLD_TRIM, "Gold", 8)
    book.block((x, 0, z), w + 0.24, d + 0.24, h + 1.3, parent=p)


def _yanta_main_gate(book: Book, p: Part, s: Plot) -> None:
    """Dignified 1952 historic brick-and-stone arched gateway with peony beds and name stele."""
    width, depth = s.w, s.d
    clear_half = max(4.65, min(width * 0.25, width * 0.5 - 3.6))
    tower_w = min(2.65, max(2.15, (width * 0.5 - clear_half) * 0.52))
    tower_d = min(4.35, max(3.6, depth * 0.78))
    tower_h = 5.75
    lintel_y = 5.18
    outer_x = width * 0.5 - 0.55

    for side in (-1, 1):
        tx = side * (clear_half + tower_w * 0.5)
        _brick_guard_tower(book, p, tx, 0.10, tower_w, tower_d, tower_h)

        # Flanking wing wall from tower out to corner brick pier.
        wing_inner = clear_half + tower_w
        wing_len = max(0.8, outer_x - wing_inner)
        if wing_len > 0.65:
            wx = side * (wing_inner + wing_len * 0.5)
            p.slab((wx, 0.98, 0.12), (wing_len, 1.96, 0.72), BRICK, "Kraft", BRICK_DEEP)
            p.slab((wx, 2.04, 0.12), (wing_len + 0.12, 0.16, 0.86), PLASTER, "Card", OCHRE)
            bars = max(3, round(wing_len / 0.34))
            for b_i in range(bars):
                bx = side * (wing_inner + (b_i + 0.5) * wing_len / bars)
                p.rod((bx, 2.12, 0.12), (bx, 3.04, 0.12), 0.024, IRON, n=5)
            p.slab((wx, 3.06, 0.12), (wing_len, 0.06, 0.08), IRON)
            book.block((wx, 0, 0.12), wing_len, 0.86, 3.12, parent=p)

        # Outer low brick pier with lantern cap.
        ox = side * outer_x
        p.slab((ox, 1.88, 0.12), (1.06, 3.76, 1.18), BRICK, "Kraft", BRICK_DEEP)
        p.slab((ox, 0.24, 0.12), (1.22, 0.48, 1.34), STONE, "Kraft", CORE)
        p.slab((ox, 3.82, 0.12), (1.24, 0.18, 1.36), PLASTER, "Card", OCHRE)
        hip_roof(p, ox, 3.91, 0.12, 1.08, 1.18, 0.42, dye=SLATE, lip=0.14)
        book.block((ox, 0, 0.12), 1.24, 1.36, 4.38, parent=p)

        # Flanking stone flowerbeds with blooming peonies (strictly outside central walk).
        bed_w = max(2.1, outer_x - clear_half - 0.55)
        bed_x = side * (clear_half + 0.45 + bed_w * 0.5)
        bed_z = -tower_d * 0.5 - 0.52
        if side < 0:
            p.slab((bed_x, 0.24, bed_z), (bed_w, 0.48, 0.96), STONE, "Kraft", CORE)
            p.slab((bed_x, 0.51, bed_z), (bed_w + 0.10, 0.08, 1.06), PLASTER, "Card", OCHRE)
            p.slab((bed_x, 0.53, bed_z), (bed_w - 0.14, 0.06, 0.78), "5b8f4a", "Leaf")
            blooms = max(4, round(bed_w / 0.65))
            for k in range(blooms):
                fx = bed_x + (k + 0.5 - blooms * 0.5) * (bed_w - 0.34) / blooms
                fz = bed_z + (0.14 if k % 2 == 0 else -0.14)
                tuft(p, (fx, 0.54, fz), 0.24, ("4a824a", "659851", "7faa56"), k + 3, 5)
                blossom(p, (fx, 0.80, fz), 0.17, _PEONY_TONES[k % 4], 6, 2, seed=k * 0.7)
            book.block((bed_x, 0, bed_z), bed_w + 0.10, 1.06, 0.82, role="Planter", parent=p)
        else:
            # Tidy peony flowerbed tucked cleanly behind the right-flank stele along the wing wall apron.
            small_w = max(1.4, outer_x - clear_half - tower_w - 0.12)
            if small_w >= 1.1:
                sx = side * (clear_half + tower_w + 0.12 + small_w * 0.5)
                sz = -1.24
                p.slab((sx, 0.24, sz), (small_w, 0.48, 0.84), STONE, "Kraft", CORE)
                p.slab((sx, 0.51, sz), (small_w + 0.08, 0.08, 0.92), PLASTER, "Card", OCHRE)
                p.slab((sx, 0.53, sz), (small_w - 0.12, 0.06, 0.66), "5b8f4a", "Leaf")
                for k in range(3):
                    fx = sx + (k - 1) * (small_w * 0.28)
                    blossom(p, (fx, 0.78, sz), 0.16, _PEONY_TONES[(k + 1) % 4], 6, 2, seed=k)
                book.block((sx, 0, sz), small_w + 0.08, 0.92, 0.80, role="Planter", parent=p)

        # Hanging warm iron lanterns on the inner faces of the twin brick towers.
        lantern_sconce(p, side * (clear_half - 0.24), 4.02, -tower_d * 0.34, scale=0.88)

    # Grand central limestone entablature, crest-free wrought-iron transom grille and pediment.
    span = clear_half * 2 + 0.36
    p.slab((0, lintel_y + 0.22, 0.05), (span, 0.44, 1.48), PLASTER, "Kraft", OCHRE)
    p.slab((0, lintel_y + 0.52, 0.05), (span + 0.24, 0.18, 1.68), BRICK, "Book", BRICK_DEEP)
    p.slab((0, lintel_y + 0.70, 0.05), (span + 0.42, 0.18, 1.84), PLASTER, "Card", OCHRE)
    hip_roof(p, 0, lintel_y + 0.79, 0.05, span + 0.14, 1.62, 0.68, dye=SLATE, lip=0.22)
    fronton(p, lintel_y + 0.74, -0.82, min(7.6, span * 0.76), 1.82, 1.24, roof_dye=SLATE, tympanum_dye=BRICK)

    # Refined wrought-iron transom grille spanning y = 4.18..5.02m (clean dark iron rails, brass diamond filigree).
    p.slab((0, 4.18, 0.05), (clear_half * 2, 0.082, 0.11), IRON, "Card")
    p.slab((0, 5.00, 0.05), (clear_half * 2, 0.082, 0.11), IRON, "Card")
    p.slab((0, 4.59, 0.05), (clear_half * 2, 0.044, 0.075), IRON)
    p.slab((0, 4.24, 0.05), (clear_half * 2, 0.022, 0.125), GOLD_TRIM, "Gold")
    pickets = max(20, round(clear_half * 2 / 0.40))
    for k in range(pickets + 1):
        px = (k / pickets - 0.5) * (clear_half * 2 - 0.28)
        p.rod((px, 4.18, 0.05), (px, 5.00, 0.05), 0.020, IRON, n=5)
        if k < pickets:
            mx = px + (clear_half * 2 - 0.28) / (2 * pickets)
            if k % 2 == 0:
                p.stroke(
                    [(mx, 4.74, 0.05), (mx + 0.10, 4.59, 0.05), (mx, 4.44, 0.05), (mx - 0.10, 4.59, 0.05), (mx, 4.74, 0.05)],
                    0.018,
                    GOLD_TRIM,
                    "Gold",
                )
            else:
                p.rod((mx, 4.22, 0.05), (mx, 4.55, 0.05), 0.016, IRON, n=5)
    for side in (-1, 1):
        p.stroke(
            [(side * (clear_half - 0.04), 3.68, 0.05), (side * (clear_half - 0.46), 4.02, 0.05), (side * (clear_half - 0.88), 4.16, 0.05)],
            0.044,
            IRON,
        )
    book.block((0, 4.12, 0.05), span + 0.42, 1.92, 2.86, parent=p)

    # Refined sculpted cream-limestone monument stele tucked cleanly on the right flank apron
    # (clear of the right brick tower plinth at x = 7.72 and arched glowing window at x = 5.68..6.92!).
    # Stepped stone collar pedestal lives on parent p so Plate_YantaMainGate bounds.min.z stays strictly 0.0
    # and CampusVisit.LetterSigns prints the school name flush in vermilion at z = -0.013.
    stone_x = 8.95
    stone_z = -tower_d * 0.5 - 0.88
    p.slab((stone_x, 0.12, stone_z + 0.36), (2.06, 0.24, 1.24), STONE, "Kraft", CORE)
    p.slab((stone_x, 0.34, stone_z + 0.36), (1.84, 0.20, 1.06), OCHRE, "Card", CORE)
    p.slab((stone_x, 0.52, stone_z + 0.36), (1.68, 0.16, 0.90), STONE, "Kraft", PLASTER)
    book.block((stone_x, 0.0, stone_z + 0.36), 2.08, 1.26, 0.60, parent=p)

    stone = book.part("Plate_" + s.id, (stone_x, 2.45, stone_z), parent=p)
    outline = [
        (-0.74, -1.85),
        (-0.79, 1.56),
        (-0.62, 1.84),
        (0.0, 1.95),
        (0.62, 1.84),
        (0.79, 1.56),
        (0.74, -1.85),
    ]
    stone.cut(outline, 0.0, 0.72, PLASTER, "Kraft", OCHRE)
    # Keep all trim strictly at z >= 0.03 so Unity's z = -0.013 vertical lettering never clips or floats.
    for side in (-1, 1):
        stone.slab((side * 0.67, -0.10, 0.06), (0.10, 3.24, 0.08), OCHRE, "Card")
        stone.slab((side * 0.72, -0.10, 0.39), (0.09, 3.36, 0.62), STONE, "Kraft")
    stone.slab((0, 1.66, 0.40), (1.66, 0.12, 0.74), BRICK, "Book")
    stone.slab((0, 1.74, 0.41), (1.72, 0.04, 0.78), GOLD_TRIM, "Gold")
    stone.slab((0, 1.84, 0.41), (1.78, 0.11, 0.80), OCHRE, "Card", PLASTER)
    book.block((0, -1.85, 0.38), 1.78, 0.84, 3.92, parent=stone)


def _secondary_gate(book: Book, p: Part, s: Plot) -> None:
    """Classic red-brick pier portal with tiled coping, vintage lanterns and horizontal plaque."""
    width, depth = s.w, s.d
    height = 4.65
    pier_w = min(1.38, max(0.96, (width - 8.2) * 0.38))
    pier_x = width * 0.5 - pier_w * 0.5 - 0.16

    for side in (-1, 1):
        px = side * pier_x
        p.slab((px, 0.24, 0), (pier_w + 0.20, 0.48, depth * 0.84), STONE, "Kraft", CORE)
        p.slab((px, height * 0.5 + 0.12, 0), (pier_w, height - 0.24, depth * 0.72), BRICK, "Kraft", BRICK_DEEP)
        p.slab((px, height - 0.12, 0), (pier_w + 0.22, 0.22, depth * 0.82), PLASTER, "Card", OCHRE)
        hip_roof(p, px, height, 0, pier_w, depth * 0.76, 0.48, dye=SLATE, lip=0.16)
        p.rod((px, height + 0.68, 0), (px, height + 1.08, 0), 0.19, WARM_GLOW, "Lamplight", 6)
        p.rod((px, height + 1.08, 0), (px, height + 1.24, 0), 0.26, IRON, "Card", 6, 0.05)
        for zf in (-depth * 0.36 - 0.02, depth * 0.36 + 0.02):
            p.slab((px, height * 0.52, zf), (pier_w * 0.52, 1.48, 0.05), GLASS, "Window")
            p.slab((px, height * 0.52, zf), (0.045, 1.50, 0.07), PLASTER)
        book.block((px, 0, 0), pier_w + 0.22, depth * 0.86, height + 0.65, parent=p)

    beam_span = width - 2 * pier_w + 0.42
    p.slab((0, height - 0.26, 0), (beam_span, 0.52, depth * 0.68), PLASTER, "Kraft", OCHRE)
    hip_roof(p, 0, height, 0, beam_span - 0.20, depth * 0.72, 0.48, dye=SLATE, lip=0.16)
    # Transom grille under the lintel at y = 3.74..4.34m.
    p.slab((0, 3.78, 0), (beam_span - 0.4, 0.06, 0.08), IRON)
    for k in range(13):
        kx = (k / 12 - 0.5) * (beam_span - 0.8)
        p.rod((kx, 3.78, 0), (kx, 4.38, 0), 0.018, IRON, n=5)
    book.block((0, 3.74, 0), beam_span, depth * 0.80, 1.42, parent=p)
    plaque(book, s, p, (0, height - 0.26, -depth * 0.36 - 0.06), min(4.6, beam_span - 0.8), IRON, 0.64)


def gate(book: Book, s: Plot) -> None:
    """Dispatch gate construction for YantaMainGate, YantaNorthGate and YantaSouthGate."""
    p = book.part(s.id, (s.x, GROUND, s.z), (0, s.angle, 0))
    if s.id == "YantaMainGate":
        _yanta_main_gate(book, p, s)
    else:
        _secondary_gate(book, p, s)


def heritage_facade(p: Part, s: Plot, y: float, ink: Stock) -> float:
    """Fold historic brick and plaster upper storeys with sills, quoins, arches and balconies."""
    upper_floors = max(0, s.floors - 1)
    h = upper_floors * STOREY
    top = y + h
    # Closed horizontal cornice slab above ground floor (closes open room ceilings cleanly).
    p.slab((0, y + 0.072, 0), (s.w + 0.16, 0.144, s.d + 0.16), PLASTER, "Kraft", OCHRE)
    if not h:
        return top + 0.144
    p.slab((0, y + (h + 0.144) * 0.5, 0), (s.w, h - 0.144, s.d), ink.paper, "Book", tint(ink.paper, -0.07))

    arched = s.form in ("heritage", "auditorium") or s.id in ("GoetheHall", "ExpertHouse")
    chinese_timber = s.form == "han"
    residence = s.form == "house"
    academic = s.form in ("teaching", "school", "lab", "admin")

    for face, (fx, fz, yaw, width) in enumerate(sides(s)):
        p.local((fx, 0, fz), (0, yaw, 0))
        pitch_target = 1.92 if residence else 2.28
        count = max(3, round((width - 0.90) / pitch_target))
        step = (width - 0.88) / count
        pane = step * (0.68 if academic else 0.62)

        for j in range(upper_floors):
            floor_y = y + STOREY * j
            if j == 0 or j == upper_floors - 1 or residence or chinese_timber:
                band_dye = VERMILION if chinese_timber and j == upper_floors - 1 else OCHRE
                p.slab((0, floor_y + 0.095, -0.055), (width + 0.06, 0.15, 0.14), band_dye, "Kraft", CORE)
            for n in range(count):
                u = (n - (count - 1) * 0.5) * step
                dye = ("34697d", "3a7387", "4c8899", "2d586e", "447c8e")[(n * 3 + j * 7 + face) % 5]
                if chinese_timber:
                    # Traditional Chinese carved dark-timber lattice windows with warm/jade translucent panes.
                    is_lit = (n + j) % 3 == 0
                    p.slab((u, floor_y + 1.32, -0.044), (pane + 0.20, 1.78, 0.08), TIMBER, "Book", GOLD_TRIM)
                    p.slab((u, floor_y + 1.32, -0.108), (pane, 1.56, 0.038), "f4e2bd" if is_lit else "457780", "Lamplight" if is_lit else "Window")
                    for bar_x in (-pane * 0.24, 0.0, pane * 0.24):
                        p.slab((u + bar_x, floor_y + 1.32, -0.136), (0.042, 1.58, 0.032), TIMBER)
                    for bar_y in (floor_y + 0.90, floor_y + 1.32, floor_y + 1.74):
                        p.slab((u, bar_y, -0.136), (pane, 0.042, 0.032), TIMBER)
                    p.slab((u, floor_y + 0.44, -0.092), (pane + 0.18, 0.14, 0.12), VERMILION, "Book", TIMBER)
                elif arched and (face in (0, 2) or j == upper_floors - 1) and not residence:
                    arched_window(
                        p,
                        u,
                        -0.065,
                        min(pane, 1.34),
                        floor_y + 0.44,
                        floor_y + 1.56,
                        floor_y + 2.28,
                        ink.paper,
                        depth=0.09,
                        border=0.095,
                    )
                else:
                    p.slab((u, floor_y + 1.32, -0.042), (pane + 0.18, 1.72, 0.075), PLASTER, "Kraft", OCHRE)
                    p.slab((u, floor_y + 1.32, -0.082), (pane, 1.52, 0.042), dye, "Window")
                    p.slab((u, floor_y + 1.32, -0.112), (0.048, 1.54, 0.036), PLASTER)
                    p.slab((u, floor_y + 1.70, -0.112), (pane, 0.052, 0.042), OCHRE)
                    p.slab((u, floor_y + 0.52, -0.102), (pane + 0.22, 0.11, 0.22), OCHRE, "Kraft", CORE)

                if residence and face == 0 and n % 2 == 0:
                    balcony_ironwork(
                        p,
                        u,
                        floor_y + 0.12,
                        -0.02,
                        min(step * 0.92, 1.88),
                        0.66,
                        planter=(n + j) % 2 == 0,
                        seed=n * 3 + j,
                    )
                elif s.id == "GoetheHall" and face == 0 and j == upper_floors - 1 and n % 2 == 1:
                    balcony_ironwork(p, u, floor_y + 0.14, -0.02, min(step * 0.86, 1.62), 0.46, planter=True, seed=n)

        # Vertical brick/plaster pilasters, modernist stone reading fins, or HanCollege vermilion columns.
        if chinese_timber:
            for k in range(0, count + 1, 2):
                px = (k - count * 0.5) * step
                p.rod((px, y + 0.12, -0.10), (px, top, -0.10), 0.13, VERMILION, "Book", 8)
        elif s.form == "library":
            # Deep chamfered vertical cream-stone reading fins with subtle teal spandrel accents.
            for k in range(count + 1):
                px = (k - count * 0.5) * step
                p.slab((px, y + h * 0.5, -0.22), (0.24, h + 0.12, 0.42), PLASTER, "Kraft", OCHRE)
                p.slab((px, y + h * 0.5, -0.44), (0.10, h + 0.08, 0.05), "2e6f70", "Book")
            for j in range(upper_floors):
                fy = y + STOREY * j
                p.slab((0, fy + 0.22, -0.065), (width - 0.18, 0.24, 0.07), "2e6f70", "Book")
        elif academic or s.form == "heritage":
            for k in range(0, count + 1, 2):
                px = (k - count * 0.5) * step
                p.slab((px, y + h * 0.5, -0.12), (0.20, h, 0.24), PLASTER, "Kraft", OCHRE)
        for sign in (-1, 1):
            p.slab((sign * (width * 0.5 - 0.16), y + h * 0.5, -0.075), (0.30, h, 0.16), OCHRE, "Kraft", CORE)
    p.local()
    return top


def _heritage_main_crown(book: Book, s: Plot, p: Part, base: float, top: float) -> None:
    """Soviet-classic 1952 6-column portico, triangular pediment, wing roofs and soaring clock spire."""
    z = -s.d * 0.5
    # Restrained 1952 4-column central masonry portico (differentiated from YantaLibrary).
    col_xs = (-5.85, -3.15, 3.15, 5.85)
    for cx in col_xs:
        fluted_column(book, p, cx, z - 0.78, 0.04, top + 0.08, 0.30, collide=True)
    # Recessed grand upper lintel & pediment spanning across the 4 columns.
    ped_w = 13.6
    p.slab((0, top + 0.14, z - 0.62), (ped_w + 0.36, 0.36, 1.48), PLASTER, "Kraft", OCHRE)
    fronton(p, top + 0.32, z - 1.24, ped_w, 2.24, 2.05, roof_dye=SLATE, tympanum_dye=BRICK)
    book.block((0, top - 0.20, z - 0.62), ped_w + 0.2, 1.48, 2.55, parent=p)

    # Symmetrical projecting wing end-pavilions with double arched windows and hipped roofs.
    upper_floors = max(1, s.floors - 1)
    for side in (-1, 1):
        wx = side * (s.w * 0.5 - 2.45)
        p.slab((wx, (base + top) * 0.5, z - 0.18), (4.55, top - base, 0.28), BRICK_WARM, "Kraft", BRICK_DEEP)
        for edge_s in (-1, 1):
            p.slab((wx + edge_s * 2.14, (base + top) * 0.5, z - 0.26), (0.28, top - base, 0.20), PLASTER, "Kraft", OCHRE)
        for j in range(upper_floors):
            fy = base + j * STOREY
            p.slab((wx, fy + 0.095, z - 0.30), (4.65, 0.14, 0.16), OCHRE, "Kraft", CORE)
            for k in (-1, 1):
                arched_window(
                    p,
                    wx + k * 0.98,
                    z - 0.34,
                    1.26,
                    fy + 0.44,
                    fy + 1.56,
                    fy + 2.28,
                    BRICK_WARM,
                    depth=0.10,
                    border=0.095,
                )
        hip_roof(p, wx, top + 0.08, z + 1.15, 4.85, 3.2, 0.92, dye=SLATE, lip=0.22)

    crown_y = cornice_band(p, top, s.w, s.d, accent=BRICK_DEEP, overhang=0.36)
    hip_roof(p, 0, crown_y, 0, s.w, s.d, 1.68, dye=SLATE, lip=0.28)
    for dx in (-8.2, 8.2):
        dormer(p, dx, crown_y + 0.28, -s.d * 0.5 + 0.42, 1.48, 1.12, 1.38, wall_dye=PLASTER, roof_dye=SLATE)
    # Soaring central stepped clock tower & spire!
    heritage_spire(p, crown_y + 1.72, 0.0, 4.6)


def _han_college_crown(book: Book, s: Plot, p: Part, base: float, top: float) -> None:
    """Tang-inspired double-eave roof, vermilion columns, carved lattice screens and lanterns."""
    z = -s.d * 0.5
    # Flanking vermilion lacquered columns and richly carved lower wooden doorway screen trim.
    for side in (-1, 1):
        for cx in (3.25, 6.25, 9.25):
            if cx > s.w * 0.5 - 0.6:
                continue
            x = side * cx
            p.disc((x, 0.16, z - 0.72), 0.28, 0.24, STONE, "Kraft", 8, edge=CORE)
            p.rod((x, 0.28, z - 0.72), (x, base - 0.12, z - 0.72), 0.165, VERMILION, "Book", 12)
            p.slab((x, base - 0.24, z - 0.72), (0.48, 0.14, 0.48), TIMBER, "Kraft")
            p.slab((x, base - 0.16, z - 0.72), (0.52, 0.045, 0.52), GOLD_TRIM, "Gold")
            book.block((x, 0.04, z - 0.72), 0.46, 0.46, base, parent=p)
        # Sculpted low stone drum cheek-block flanking the wide-open central doorway.
        p.disc((side * 2.52, 0.18, z - 0.44), 0.21, 0.34, STONE, "Kraft", 10, edge=OCHRE)
        p.disc((side * 2.52, 0.46, z - 0.44), 0.17, 0.24, PLASTER, "Card", 10)
        # Carved lower wooden dado panels and lattice doorway screen trim (central walk unobstructed).
        if s.w >= 16:
            lx0 = side * 6.25
            p.slab((lx0, 0.60, z - 0.075), (4.68, 0.72, 0.09), "6c261f", "Book")
            for k in (-1, 0, 1):
                px = lx0 + k * 1.48
                p.slab((px, 0.60, z - 0.13), (1.16, 0.48, 0.032), TIMBER, "Kraft")
                p.stroke(
                    [(px - 0.46, 0.74, z - 0.155), (px + 0.46, 0.74, z - 0.155), (px + 0.46, 0.46, z - 0.155), (px - 0.46, 0.46, z - 0.155), (px - 0.46, 0.74, z - 0.155)],
                    0.022,
                    GOLD_TRIM,
                    "Gold",
                )
            p.slab((lx0, 0.98, z - 0.085), (4.76, 0.07, 0.12), VERMILION, "Book")
            for k in range(-6, 7):
                p.slab((lx0 + k * 0.36, 1.92, z - 0.06), (0.045, 1.88, 0.07), TIMBER, "Kraft")
            for ry in (1.36, 1.92, 2.48, 2.74, 2.86):
                p.slab((lx0, ry, z - 0.075), (4.62, 0.052, 0.085), TIMBER)
            for k in range(-3, 4):
                p.stroke(
                    [
                        (lx0 + k * 0.64 - 0.18, 2.61, z - 0.12),
                        (lx0 + k * 0.64, 2.73, z - 0.12),
                        (lx0 + k * 0.64 + 0.18, 2.61, z - 0.12),
                        (lx0 + k * 0.64, 2.49, z - 0.12),
                        (lx0 + k * 0.64 - 0.18, 2.61, z - 0.12),
                    ],
                    0.020,
                    GOLD_TRIM,
                    "Gold",
                )
        # Hanging glowing red silk palace lanterns along the entrance veranda and front eave corners.
        lantern_sconce(p, side * 2.58, 3.00, z - 0.68, scale=0.86, body_dye="ff5e3a", chain_len=0.22, silk=True)
        lantern_sconce(p, side * 6.25, 3.02, z - 0.98, scale=0.78, body_dye="ff6a42", chain_len=0.34, silk=True)
        lantern_sconce(p, side * (s.w * 0.5 + 0.96), top - 0.24, -(s.d * 0.5 + 0.88), scale=1.18, body_dye="ff5834", chain_len=0.58, silk=True)

    p.slab((0, base - 0.14, z - 0.72), (s.w - 0.6, 0.22, 0.28), TIMBER, "Book")
    p.slab((0, base - 0.26, z - 0.72), (s.w - 0.5, 0.045, 0.31), GOLD_TRIM, "Gold")
    tang_roof(p, s.w, s.d, top, eave_dye=SLATE, trim_dye=VERMILION)


def _yanta_library_crown(book: Book, s: Plot, p: Part, base: float, top: float) -> None:
    """Calm cream-stone and teal modernist reading hall (distinct from HeritageMain)."""
    z = -s.d * 0.5
    # Deep horizontal cantilevered entrance canopy with teal soffit ribs and warm under-eave edge glow.
    can_w = min(12.2, s.w * 0.54)
    p.slab((0, base + 0.12, z - 0.92), (can_w, 0.24, 1.84), PLASTER, "Card", OCHRE)
    p.slab((0, base + 0.29, z - 0.94), (can_w + 0.24, 0.10, 1.94), SLATE, "Book")
    p.slab((0, base + 0.01, z - 1.72), (can_w - 0.20, 0.055, 0.12), "2e6f70", "Book")
    p.slab((0, base - 0.012, z - 1.60), (can_w - 0.56, 0.036, 0.08), WARM_GLOW, "Lamplight")
    for k in range(-4, 5):
        p.slab((k * (can_w * 0.105), base - 0.015, z - 0.92), (0.09, 0.055, 1.62), "2e6f70", "Book")
    for side in (-1, 1):
        for cx in (3.15, 5.55):
            p.slab((side * cx, base * 0.5, z - 0.74), (0.34, base, 0.34), PLASTER, "Kraft", OCHRE)
            book.block((side * cx, 0.04, z - 0.74), 0.36, 0.36, base, parent=p)
    # Broad flat overhanging reading-hall cornice with rhythmic roof clerestory lantern.
    crown_y = cornice_band(p, top, s.w, s.d, accent="2e6f70", overhang=0.68, dentils=False)
    p.slab((0, crown_y + 0.20, 0), (s.w + 0.42, 0.40, s.d + 0.42), PLASTER, "Card", OCHRE)
    p.slab((0, crown_y + 0.48, 0), (s.w - 0.65, 0.22, s.d - 0.65), SLATE, "Origami", CORE)

    # Central glazed clerestory roof lantern with corner stone piers, pitched timber rafters & glowing edge trim.
    lw, ld, lh = min(11.6, s.w * 0.51), min(7.2, s.d * 0.47), 1.56
    ly = crown_y + 0.54
    p.slab((0, ly + 0.14, 0), (lw + 0.46, 0.28, ld + 0.46), PLASTER, "Kraft", OCHRE)
    p.slab((0, ly + 0.28 + lh * 0.5, 0), (lw - 0.12, lh, ld - 0.12), "5ea2b4", "Window")
    p.slab((0, ly + 0.28 + lh * 0.48, 0), (lw - 0.46, lh * 0.62, ld - 0.46), WARM_GLOW, "Lamplight")
    # Glowing horizontal edge trim band recessed cleanly beneath the lantern roof overhang.
    eave_y = ly + 0.28 + lh
    p.slab((0, eave_y - 0.02, 0), (lw + 0.22, 0.115, ld + 0.22), WARM_GLOW, "Lamplight")
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.slab((sx * (lw * 0.5), ly + 0.28 + lh * 0.5, sz * (ld * 0.5)), (0.28, lh + 0.06, 0.28), PLASTER, "Card", OCHRE)
    for sign in (-1, 1):
        zf = sign * (ld * 0.5 - 0.04)
        nx = max(5, round(lw / 1.12))
        for i in range(nx + 1):
            xm = (i / nx - 0.5) * (lw - 0.14)
            p.slab((xm, ly + 0.28 + lh * 0.5, zf), (0.085, lh + 0.04, 0.11), "2e6f70", "Book")
        xf = sign * (lw * 0.5 - 0.04)
        nz = max(4, round(ld / 1.12))
        for j in range(nz + 1):
            zm = (j / nz - 0.5) * (ld - 0.14)
            p.slab((xf, ly + 0.28 + lh * 0.5, zm), (0.11, lh + 0.04, 0.085), "2e6f70", "Book")
    # Exposed pitched timber rafters & cantilevered rafter tails framing the glazed roof lantern.
    ridge_half = max(0.2, (lw - ld) * 0.5)
    rise = 0.96
    hip_eave = eave_y + 0.275
    for i in range(9):
        rx = (i / 8 - 0.5) * (lw - 0.36)
        rt_x = max(-ridge_half, min(ridge_half, rx))
        for sign in (-1, 1):
            p.beam((rx, hip_eave - 0.09, sign * (ld * 0.5 + 0.56)), (rt_x, hip_eave + rise + 0.04, 0.0), 0.085, TIMBER, "Kraft")
            p.slab((rx, eave_y + 0.14, sign * (ld * 0.5 + 0.44)), (0.095, 0.11, 0.36), TIMBER, "Kraft")
    for sign in (-1, 1):
        for j in (-1, 0, 1):
            rz = j * (ld * 0.26)
            p.beam((sign * (lw * 0.5 + 0.56), hip_eave - 0.09, rz), (sign * ridge_half, hip_eave + rise + 0.04, 0.0), 0.082, TIMBER, "Kraft")
            p.slab((sign * (lw * 0.5 + 0.44), eave_y + 0.14, rz), (0.36, 0.11, 0.095), TIMBER, "Kraft")
    hip_roof(p, 0, eave_y + 0.04, 0, lw + 0.22, ld + 0.22, rise, dye=SLATE, lip=0.28)


def _auditorium_crown(book: Book, s: Plot, p: Part, base: float, top: float) -> None:
    """Mid-century Soviet civic theater colonnade fronton, scalloped marquee and stage fly-house."""
    z = -s.d * 0.5
    # Four flanking columns clear of the wide central theater entrance.
    for side in (-1, 1):
        for cx in (3.20, 5.85):
            fluted_column(book, p, side * cx, z - 0.78, 0.04, top + 0.06, 0.31, collide=True)
    # Scalloped vintage cinema marquee fascia above the lobby canopy (y >= 3.92m).
    mq_w = 10.6
    p.slab((0, 4.02, z - 0.86), (mq_w, 0.50, 1.32), VERMILION, "Book")
    p.slab((0, 3.79, z - 0.88), (mq_w + 0.10, 0.045, 1.38), GOLD_TRIM, "Gold")
    p.slab((0, 4.24, z - 0.88), (mq_w + 0.10, 0.045, 1.38), GOLD_TRIM, "Gold")
    p.slab((0, 4.30, z - 0.90), (mq_w + 0.22, 0.12, 1.44), PLASTER, "Card", OCHRE)
    for k in range(15):
        bx = (k - 7) * (mq_w * 0.064)
        p.oval((bx, 4.02, z - 1.54), 0.07, 0.07, 0.036, WARM_GLOW, "Lamplight", n=8)
    book.block((0, 3.74, z - 0.86), mq_w + 0.22, 1.48, 0.68, parent=p)

    fronton(p, top + 0.18, z - 1.08, 13.8, 2.15, 1.98, roof_dye=SLATE, tympanum_dye=BRICK_WARM)
    crown_y = cornice_band(p, top, s.w, s.d, accent=BRICK_DEEP, overhang=0.38)
    hip_roof(p, 0, crown_y, 0, s.w, s.d, 1.62, dye=SLATE, lip=0.28)
    # Raised theater stage fly-tower silhouette at the rear half.
    fly_w, fly_d, fly_h = s.w * 0.62, s.d * 0.36, 2.05
    fly_z = s.d * 0.5 - fly_d * 0.5 - 0.45
    p.slab((0, crown_y + fly_h * 0.5, fly_z), (fly_w, fly_h, fly_d), BRICK, "Kraft", BRICK_DEEP)
    hip_roof(p, 0, crown_y + fly_h, fly_z, fly_w, fly_d, 0.85, dye=SLATE, lip=0.20)


def _dining_crown(s: Plot, p: Part, top: float) -> None:
    """Timber-slat entrance eave, glowing red-and-gold lanterns and clerestory roof monitor."""
    z = -s.d * 0.5
    eave_w = min(s.w - 0.8, max(7.2, s.w * 0.68))
    p.slab((0, 3.92, z - 0.62), (eave_w, 0.14, 1.24), TIMBER, "Kraft")
    p.slab((0, 3.84, z - 0.64), (eave_w + 0.06, 0.032, 1.28), GOLD_TRIM, "Gold")
    slats = max(8, round(eave_w / 0.75))
    for i in range(slats + 1):
        sx = (i / slats - 0.5) * (eave_w - 0.2)
        p.slab((sx, 4.02, z - 0.62), (0.08, 0.10, 1.32), OCHRE, "Kraft", TIMBER)
    lantern_count = 5 if eave_w >= 8.5 else 3
    for k in range(lantern_count):
        lx = (k + 0.5 - lantern_count * 0.5) * (eave_w * 0.78 / lantern_count)
        lantern_sconce(p, lx, 3.44, z - 1.06, scale=0.72, body_dye="ff714c")

    crown_y = cornice_band(p, top, s.w, s.d, accent=TIMBER, overhang=0.34)
    hip_roof(p, 0, crown_y, 0, s.w, s.d, min(1.52, s.d * 0.15), dye=SLATE, lip=0.28)
    if s.w >= 14:
        mw, md = s.w * 0.46, s.d * 0.34
        my = crown_y + min(1.52, s.d * 0.15) * 0.72
        p.slab((0, my + 0.42, 0), (mw, 0.84, md), PLASTER, "Kraft", OCHRE)
        for sign in (-1, 1):
            p.slab((0, my + 0.44, sign * (md * 0.5 + 0.02)), (mw - 0.36, 0.48, 0.04), WARM_GLOW, "Lamplight")
        hip_roof(p, 0, my + 0.84, 0, mw, md, 0.62, dye=SLATE, lip=0.18)


def _gym_crown(s: Plot, p: Part, top: float) -> None:
    """Historic brick gymnasium with arched high clerestory windows and vaulted slate gable roof."""
    for side in (-1, 1):
        p.local((side * s.w * 0.5, 0, 0), (0, -90 * side, 0))
        bays = max(4, round((s.d - 1.4) / 2.6))
        step = (s.d - 1.2) / bays
        for j in range(bays):
            u = (j + 0.5 - bays * 0.5) * step
            arched_window(p, u, -0.06, step * 0.66, top - 2.35, top - 1.15, top - 0.42, BRICK, depth=0.09, border=0.08)
    p.local()
    # Closed solid ceiling/roof deck for gym so OpenSky is completely covered.
    p.slab((0, top + 0.08, 0), (s.w + 0.24, 0.16, s.d + 0.24), PLASTER, "Kraft", OCHRE)
    crown_y = cornice_band(p, top + 0.16, s.w, s.d, accent=BRICK_DEEP, overhang=0.36)
    hip_roof(p, 0, crown_y, 0, s.w, s.d, 1.95, dye=SLATE, lip=0.30)
    # Central skylight ridge monitor along the sports court.
    p.slab((0, crown_y + 2.02, 0), (s.w * 0.54, 0.56, 2.2), "6aa9bc", "Window")
    hip_roof(p, 0, crown_y + 2.30, 0, s.w * 0.56, 2.35, 0.58, dye=SLATE_LIGHT, lip=0.14)


def _clinic_crown(s: Plot, p: Part, top: float) -> None:
    """Crisp cream-and-jade heritage clinic with architectural cross relief and slate hip roof."""
    z = -s.d * 0.5
    crown_y = cornice_band(p, top, s.w, s.d, accent="2e6f70", overhang=0.34)
    p.slab((0, crown_y + 0.44, z - 0.14), (2.4, 1.15, 0.26), PLASTER, "Card", OCHRE)
    for cw, ch in ((0.78, 0.22), (0.22, 0.78)):
        p.slab((0, crown_y + 0.46, z - 0.29), (cw, ch, 0.06), TEAL, "Book")
    hip_roof(p, 0, crown_y, 0, s.w, s.d, min(1.38, s.d * 0.14), dye=SLATE, lip=0.28)


def _classic_roof_with_dormers(s: Plot, p: Part, top: float, ink: Stock) -> None:
    """Pitched slate or terracotta hipped roof accented with historic dormer windows."""
    crown_y = cornice_band(p, top, s.w, s.d, accent=ink.shade, overhang=0.32)
    rise = min(1.58, max(0.85, s.d * 0.15))
    hip_roof(p, 0, crown_y, 0, s.w, s.d, rise, dye=ink.roof, lip=0.26)
    if s.w >= 12.0 and s.d >= 8.0:
        count = 3 if s.w >= 19.0 else 2
        span = s.w * 0.58
        for i in range(count):
            dx = (i + 0.5 - count * 0.5) * (span / max(1, count - 1)) if count > 1 else 0.0
            dormer(p, dx, crown_y + 0.26, -s.d * 0.5 + 0.36, 1.42, 1.04, 1.32, wall_dye=PLASTER, roof_dye=ink.roof)
    if s.id == "YantaAdmin":
        # Modest central classical lantern cupola crowning Old Admin.
        cy = crown_y + rise + 0.14
        p.slab((0, cy + 0.52, 0), (2.5, 1.04, 2.5), PLASTER, "Kraft", OCHRE)
        p.slab((0, cy + 0.56, 0), (1.8, 0.58, 2.54), WARM_GLOW, "Lamplight")
        hip_roof(p, 0, cy + 1.04, 0, 2.55, 2.55, 0.82, dye=SLATE, lip=0.18)
        p.disc((0, cy + 2.12, 0), 0.12, 0.16, GOLD_TRIM, "Gold", 8)


def make() -> None:
    """Generate Blender master and folio cuts for XisuYantaHalls."""
    plan = Plan("XisuYanta")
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
            if s.room == "basket":
                top = shell(book, s, root, upper, ink, False)
                _gym_crown(s, upper, top)
                book.block((0, top, 0), s.w, s.d, 2.4, parent=root)
            else:
                base = shell(book, replace(s, floors=1), root, upper, ink, False)
                top = heritage_facade(upper, s, base, ink)
                book.block((0, base, 0), s.w, s.d, max(0.35, top - base), parent=root)

                if s.id == "HeritageMain":
                    _heritage_main_crown(book, s, upper, base, top)
                elif s.id == "HanCollege" or s.form == "han":
                    _han_college_crown(book, s, upper, base, top)
                elif s.id == "YantaLibrary" or s.form == "library":
                    _yanta_library_crown(book, s, upper, base, top)
                elif s.id == "YantaAuditorium" or s.form == "auditorium":
                    _auditorium_crown(book, s, upper, base, top)
                elif s.form == "dining":
                    _dining_crown(s, upper, top)
                elif s.form == "clinic":
                    _clinic_crown(s, upper, top)
                else:
                    _classic_roof_with_dormers(s, upper, top, ink)

            if s.room:
                furnish(book, s, root)
    book.save()
