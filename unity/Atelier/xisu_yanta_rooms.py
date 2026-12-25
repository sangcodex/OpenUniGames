"""Historic 1952 archives, calligraphy room, salon, cinema and study halls for XISU Yanta."""
from __future__ import annotations

from math import cos, sin, tau

from campus_detail import canopy_tag
from campus_life import dial, lesson, score_sheet
from campus_plan import Plot
from campus_rooms import Room
from campus_seminars import BINDING, PAIRS, chatter, pages, signals, valley
from craft import CORE, CREAM, CUT, GOLD, INK, KRAFT, NAVY, PALE, RED, SHADOW, TEAL, Book, Part
from fixtures import open_book
from north_stock import CHAIR, DESK
from xisu_yanta_arch import (
    BRICK,
    BRICK_DEEP,
    BRICK_WARM,
    GOLD_TRIM,
    IRON,
    OCHRE,
    PLASTER,
    SLATE,
    STONE,
    TIMBER,
    VERMILION,
    WARM_GLOW,
    hip_roof,
    lantern_sconce,
)

for _site_id, _hue in (
    ("HeritageMain", "8f3b2e"),
    ("YantaLibrary", "2c5666"),
    ("YantaAdmin", "7f4a31"),
    ("HanCollege", "9c3329"),
    ("IntlCollege", "2f6178"),
    ("GoetheHall", "7e4535"),
    ("ExamCenter", "315d68"),
    ("YantaTeach2", "8b4636"),
    ("YantaTeach3", "39675c"),
    ("YantaAuditorium", "96322b"),
    ("YantaGym", "2c5d72"),
    ("YantaDining", "a14b30"),
    ("YantaClinic", "2b726f"),
    ("ExpertHouse", "8d4c37"),
):
    BINDING.setdefault(_site_id, _hue)

for _site_id, _sketches in (
    ("IntlCollege", (chatter, pages)),
    ("ExamCenter", (signals, pages)),
    ("YantaTeach2", (pages, chatter)),
    ("YantaTeach3", (chatter, valley)),
):
    PAIRS.setdefault(_site_id, _sketches)


def _slug(site_id: str) -> str:
    return site_id if site_id.startswith("Yanta") else "Yanta" + site_id


def _tag(r: Room, width: float, height: float = 2.66, color: str = IRON, depth: float = 0.28) -> None:
    r.turn(0, 0)
    canopy_tag(r.book, r.p, _slug(r.site.id), (0, height, r.z - depth), width, 0.52, color)


def _bankers_lamp(p: Part, x: float, y: float, z: float) -> None:
    """Fold a classic brass-and-emerald-glass library bankers' reading lamp."""
    p.disc((x, y + 0.025, z), 0.11, 0.036, GOLD_TRIM, "Gold", 12, edge=TIMBER)
    p.rod((x, y + 0.04, z), (x, y + 0.36, z), 0.018, GOLD_TRIM, "Gold", 6)
    p.slab((x, y + 0.38, z), (0.26, 0.095, 0.13), "267653", "Window")
    p.slab((x, y + 0.335, z), (0.27, 0.014, 0.14), GOLD_TRIM, "Gold")
    p.slab((x, y + 0.32, z), (0.20, 0.032, 0.08), WARM_GLOW, "Lamplight")


def _heritage_archive(r: Room) -> None:
    """1952 founding archive hall with timber panelling, clock cabinet and glass vitrines."""
    p = r.p
    z = r.z
    _tag(r, 4.48, 2.74, "8f3b2e", 0.32)

    # Rear arched mahogany wall panelling and vintage grandfather clock cabinet.
    panel_w = min(9.8, max(5.6, 2 * r.x - 4.4))
    r.turn(0, z - 0.14)
    r.solid(0, 0, panel_w, 0.28, 3.06)
    p.slab((0, 1.52, 0), (panel_w, 2.94, 0.18), TIMBER, "Kraft")
    p.slab((0, 2.96, -0.05), (panel_w + 0.20, 0.14, 0.28), OCHRE, "Card", GOLD_TRIM)
    for idx in range(-2, 3):
        ux = idx * (panel_w * 0.185)
        if idx == 0:
            continue
        p.slab((ux, 1.48, -0.10), (panel_w * 0.145, 2.18, 0.05), PLASTER, "Card")
        p.slab((ux, 2.02, -0.135), (panel_w * 0.108, 0.72, 0.03), (BRICK, SLATE, TEAL, OCHRE)[(idx + 2) % 4], "Book")
        for line_i in range(4):
            p.slab((ux, 1.32 - line_i * 0.14, -0.135), (panel_w * 0.095, 0.032, 0.018), IRON)

    # Central antique grandfather clock tucked cleanly against the back wall.
    r.turn(0, z - 0.38)
    r.solid(0, 0, 1.12, 0.56, 2.42)
    p.slab((0, 1.16, 0), (0.94, 2.28, 0.48), TIMBER, "Kraft")
    p.slab((0, 2.34, -0.02), (1.10, 0.14, 0.56), OCHRE, "Card", GOLD_TRIM)
    p.slab((0, 1.02, -0.24), (0.46, 0.96, 0.03), "9dc9d2", "Tracing")
    for side in (-1, 1):
        p.slab((side * 0.245, 1.02, -0.245), (0.03, 0.99, 0.038), GOLD_TRIM, "Gold")
    p.slab((0, 1.515, -0.245), (0.52, 0.03, 0.038), GOLD_TRIM, "Gold")
    p.slab((0, 0.525, -0.245), (0.52, 0.03, 0.038), GOLD_TRIM, "Gold")
    p.rod((0, 1.36, -0.19), (0, 0.74, -0.19), 0.016, GOLD_TRIM, "Gold", 6)
    p.oval((0, 0.72, -0.19), 0.095, 0.095, 0.024, GOLD_TRIM, "Gold", n=12)
    dial(r, 0, 1.88, -0.25, 52)

    # Two flanking museum glass display cabinets with 1952 miniature building & vintage dictionaries.
    case_w = min(2.64, max(1.96, r.x * 0.28))
    case_x = max(2.45 + case_w * 0.5, min(r.x - 2.15 - case_w * 0.5, r.x * 0.46))
    for side in (-1, 1):
        r.turn(side * case_x, 0.35)
        r.solid(0, 0, case_w, 1.24, 1.98, "Table")
        p.slab((0, 0.46, 0), (case_w, 0.88, 1.20), TIMBER, "Kraft")
        p.slab((0, 0.93, 0), (case_w + 0.08, 0.075, 1.28), OCHRE, "Card", GOLD_TRIM)
        for cx in (-case_w * 0.48, case_w * 0.48):
            for cz in (-0.58, 0.58):
                p.rod((cx, 0.97, cz), (cx, 1.92, cz), 0.022, IRON, n=6)
        p.slab((0, 1.94, 0), (case_w + 0.02, 0.055, 1.22), TIMBER, "Card", GOLD_TRIM)
        for zf in (-0.58, 0.58):
            p.face(
                [(-case_w * 0.47, 0.98, zf), (-case_w * 0.47, 1.91, zf), (case_w * 0.47, 1.91, zf), (case_w * 0.47, 0.98, zf)],
                "d2eded",
                "Tracing",
            )
        if side < 0:
            # Miniature 1952 HeritageMain brick hall model with tiny spire under glass.
            p.slab((0, 0.985, 0), (case_w - 0.22, 0.045, 0.98), "87ad67", "Leaf")
            p.slab((0, 1.22, 0), (1.36, 0.44, 0.62), BRICK, "Book")
            hip_roof(p, 0, 1.44, 0, 1.38, 0.64, 0.16, dye=SLATE, lip=0.05)
            p.slab((0, 1.66, 0), (0.30, 0.26, 0.30), PLASTER, "Card")
            p.rod((0, 1.79, 0), (0, 1.90, 0), 0.06, SLATE, "Kraft", 6, 0.01)
        else:
            # Vintage 1952 open bilingual dictionary volumes and stacked leather lexicons.
            p.slab((0, 0.985, 0), (case_w - 0.22, 0.045, 0.98), "9e3b30", "Book", GOLD_TRIM)
            before = p.frame
            p.local((case_x - 0.34, 1.01, 0.35), (0, -10, 0))
            open_book(p, 0.62, BRICK_DEEP, True)
            p.frame = before
            for b_idx, (bw, bh, dye) in enumerate(((0.46, 0.09, IRON), (0.42, 0.085, BRICK), (0.38, 0.08, SLATE))):
                p.slab((0.52, 1.05 + b_idx * 0.09, 0.04), (bw, bh, 0.56), dye, "Book")

        # Side archival shelves neatly along the outer walls.
        r.shelf(side * (r.x - 0.30), 0.30, min(4.2, 2 * r.z - 3.6), 90 * side, 4)
    r.turn(0, 0)


def _yanta_stacks(r: Room) -> None:
    """Classic timber library stacks, catalogue cabinet and emerald bankers' lamps."""
    p = r.p
    r.library()
    # Rear wood catalogue cabinet at centre back wall.
    r.turn(0, r.z - 0.34)
    r.solid(0, 0, 3.24, 0.52, 2.38)
    p.slab((0, 1.18, 0), (3.20, 2.32, 0.48), TIMBER, "Kraft")
    p.slab((0, 2.36, -0.02), (3.32, 0.10, 0.56), OCHRE, "Card", GOLD_TRIM)
    for row in range(5):
        for col in range(6):
            dx = (col - 2.5) * 0.48
            dy = 0.34 + row * 0.28
            p.slab((dx, dy, -0.25), (0.42, 0.22, 0.04), "c98d52", "Kraft")
            p.slab((dx, dy, -0.28), (0.14, 0.045, 0.02), GOLD_TRIM, "Gold")
    dial(r, 0, 2.02, -0.26, 18)

    if r.x > 8.6:
        for side in (-1, 1):
            r.shelf(side * min(r.x - 2.6, 5.2), r.z - 0.30, 3.2, 0, 5)
            _bankers_lamp(p, side * r.x * 0.464, DESK, 0.0)
    _tag(r, 4.46, 2.86, SLATE, 0.62)
    for sign in (-1, 1):
        p.rod((sign * 1.80, 2.96, r.z - 0.62), (sign * 1.80, 3.38, r.z - 0.62), 0.02, IRON, n=6)


def _admin_gallery(r: Room) -> None:
    """Framed multilingual script plates and vintage map tables inside Old Admin."""
    p = r.p
    z = r.z
    _tag(r, 4.06, 2.72, "7f4a31", 0.30)

    panel_w = min(6.6, max(3.8, 2 * r.x - 4.0))
    r.turn(0, z - 0.14)
    r.solid(0, 0, panel_w, 0.28, 2.96)
    p.slab((0, 1.50, 0), (panel_w, 2.82, 0.20), TIMBER, "Kraft")
    for idx in range(-2, 3):
        px = idx * (panel_w * 0.185)
        p.slab((px, 1.54, -0.12), (panel_w * 0.15, 1.96, 0.048), PLASTER, "Card")
        p.slab((px, 2.12, -0.15), (panel_w * 0.11, 0.32, 0.025), (BRICK, SLATE, TEAL, OCHRE, VERMILION)[idx + 2], "Book")
        for row in range(6):
            p.slab((px, 1.80 - row * 0.16, -0.15), (panel_w * (0.095 if row % 2 == 0 else 0.072), 0.036, 0.018), IRON)

    table_w = min(2.26, max(1.68, r.x * 0.32))
    table_x = max(2.35 + table_w * 0.5, min(r.x - 1.75 - table_w * 0.5, r.x * 0.52))
    for side in (-1, 1):
        r.turn(side * (r.x - 0.18), 0.18, 90 * side)
        board_w = min(4.2, max(2.4, 2 * r.z - 3.4))
        r.solid(0, 0, board_w, 0.26, 2.68)
        p.slab((0, 1.44, 0), (board_w, 2.42, 0.18), OCHRE, "Kraft")
        for k in (-1, 0, 1):
            kx = k * (board_w * 0.29)
            p.slab((kx, 1.48, -0.11), (board_w * 0.23, 1.56, 0.04), (BRICK, SLATE, TIMBER)[k + 1], "Book")
            p.oval((kx, 1.88, -0.14), 0.15, 0.15, 0.02, GOLD_TRIM, "Gold", n=12)

        r.turn(side * table_x, 0.12)
        r.solid(0, 0, table_w, 1.24, 0.94, "Table")
        p.slab((0, 0.44, 0), (table_w, 0.84, 1.20), TIMBER, "Kraft")
        p.slab((0, 0.89, 0), (table_w + 0.06, 0.07, 1.26), OCHRE, "Card", GOLD_TRIM)
        # Vintage folded parchment map sheet with Silk Road lines & brass compass marker.
        p.slab((0, 0.94, 0), (table_w - 0.22, 0.025, 0.98), PLASTER, "Card", KRAFT)
        p.stroke(
            [(-table_w * 0.34, 0.96, -0.22), (-0.12, 0.96, 0.14), (0.18, 0.96, -0.06), (table_w * 0.34, 0.96, 0.22)],
            0.032,
            VERMILION,
        )
        p.disc((0.0, 0.968, 0.0), 0.13, 0.02, GOLD_TRIM, "Gold", 14)
        r.chair(side * table_x, 0.12 - 0.94, 180)
    r.turn(0, 0)


def _calligraphy_hall(r: Room) -> None:
    """Traditional Chinese culture room with ink-wash screen, calligraphy scrolls and guzheng."""
    p = r.p
    z = r.z
    _tag(r, 4.38, 2.74, VERMILION, 0.30)

    # Rear Tang mountain ink-wash folding screen.
    screen_w = min(7.8, max(4.6, 2 * r.x - 4.4))
    r.turn(0, z - 0.16)
    r.solid(0, 0, screen_w, 0.28, 2.94)
    p.slab((0, 1.48, 0), (screen_w, 2.86, 0.18), TIMBER, "Kraft")
    p.slab((0, 2.91, -0.02), (screen_w + 0.06, 0.055, 0.22), GOLD_TRIM, "Gold")
    p.slab((0, 1.48, -0.10), (screen_w - 0.34, 2.48, 0.045), PLASTER, "Washi")
    p.oval((screen_w * 0.24, 2.18, -0.135), 0.30, 0.30, 0.025, VERMILION, "Book", n=18, edge=GOLD_TRIM)
    for layer, (h_mid, shade) in enumerate(((1.68, "899da1"), (1.28, "566e75"), (0.94, "344a52"))):
        p.cut(
            [
                (-screen_w * 0.45, 0.26),
                (-screen_w * 0.28, h_mid + 0.36),
                (-screen_w * 0.06, h_mid - 0.14),
                (screen_w * 0.16, h_mid + 0.44),
                (screen_w * 0.34, h_mid + 0.08),
                (screen_w * 0.45, 0.26),
            ],
            -0.135 - layer * 0.024,
            0.022,
            shade,
            "Torn",
            CORE,
        )
    for rib in range(-2, 3):
        p.slab((rib * screen_w * 0.19, 1.48, -0.18), (0.06, 2.60, 0.05), TIMBER)

    # Overhead hanging red palace lanterns clear of walking height.
    r.turn(0, 0)
    for lx in (-r.x * 0.44, 0.0, r.x * 0.44):
        lantern_sconce(p, lx, 3.06, -0.35, scale=0.88, body_dye="ff6b4a")
        lantern_sconce(p, lx, 3.06, 2.15, scale=0.88, body_dye="ff6b4a")

    # Left wing: long mahogany calligraphy table with rice-paper scrolls, inkstones & brush rack.
    wing_w = min(2.85, max(2.05, r.x * 0.30))
    wing_x = max(2.45 + wing_w * 0.5, min(r.x - 1.85 - wing_w * 0.5, r.x * 0.48))
    r.turn(-wing_x, 0.18)
    r.solid(0, 0, wing_w, 1.24, 0.82, "Table")
    p.slab((0, 0.72, 0), (wing_w, 0.11, 1.22), TIMBER, "Kraft", CORE)
    for lx in (-wing_w * 0.40, wing_w * 0.40):
        for lz in (-0.48, 0.48):
            p.slab((lx, 0.34, lz), (0.10, 0.68, 0.10), TIMBER, "Kraft")
    # Unrolled cream rice-paper calligraphy scroll with black ink strokes.
    scroll_w = wing_w * 0.66
    p.slab((-0.14, 0.785, 0), (scroll_w, 0.018, 0.74), CREAM, "Washi", GOLD_TRIM)
    for end_s in (-1, 1):
        p.rod((-0.14 + end_s * (scroll_w * 0.5 + 0.03), 0.80, -0.40), (-0.14 + end_s * (scroll_w * 0.5 + 0.03), 0.80, 0.40), 0.032, TIMBER, n=8)
    for stroke_i in range(4):
        sx = -0.14 + (stroke_i - 1.5) * (scroll_w * 0.21)
        p.slab((sx, 0.80, 0.04), (0.045, 0.008, 0.46), INK)
    p.slab((-0.14 - scroll_w * 0.36, 0.80, -0.20), (0.07, 0.01, 0.07), VERMILION)
    # Inkstone & upright calligraphy brush rack.
    p.slab((wing_w * 0.32, 0.795, -0.24), (0.24, 0.04, 0.32), INK, "Kraft", SLATE)
    p.disc((wing_w * 0.32, 0.82, -0.24), 0.075, 0.012, "20242c", n=10)
    rack_x, rack_z = wing_w * 0.34, 0.24
    p.slab((rack_x, 0.79, rack_z), (0.38, 0.04, 0.12), TIMBER)
    for side in (-1, 1):
        p.rod((rack_x + side * 0.15, 0.80, rack_z), (rack_x + side * 0.15, 1.24, rack_z), 0.018, TIMBER, n=6)
    p.beam((rack_x - 0.18, 1.23, rack_z), (rack_x + 0.18, 1.23, rack_z), 0.028, TIMBER)
    for b_i in range(4):
        bx = rack_x + (b_i - 1.5) * 0.072
        p.rod((bx, 0.94, rack_z), (bx, 1.22, rack_z), 0.012, OCHRE, "Kraft", 6)
        p.rod((bx, 0.87, rack_z), (bx, 0.94, rack_z), 0.016, CREAM if b_i % 2 else INK, "Washi", 6, 0.005)
    r.chair(-wing_x, 0.18 - 0.92, 180)
    r.chair(-wing_x, 0.18 + 0.92, 0)

    # Right wing: carved display table holding a folded paper guzheng zither.
    r.turn(wing_x, 0.18)
    r.solid(0, 0, wing_w, 1.18, 0.96, "Table")
    p.slab((0, 0.42, 0), (wing_w, 0.78, 1.12), "6d3826", "Kraft")
    p.slab((0, 0.84, 0), (wing_w + 0.06, 0.065, 1.18), OCHRE, "Card", CORE)
    p.slab((0, 0.885, 0), (wing_w - 0.24, 0.025, 0.88), VERMILION, "Book", GOLD_TRIM)
    # Folded guzheng body on twin timber trestles.
    gz_len = min(2.12, wing_w - 0.42)
    for side in (-1, 1):
        p.slab((side * gz_len * 0.34, 0.96, 0), (0.12, 0.16, 0.44), TIMBER, "Kraft")
    p.slab((0, 1.07, 0), (gz_len, 0.11, 0.46), "a45633", "Kraft")
    p.slab((0, 1.135, 0), (gz_len - 0.08, 0.03, 0.38), "c77a48", "Card", CORE)
    for side in (-1, 1):
        p.slab((side * (gz_len * 0.44), 1.14, 0), (0.14, 0.06, 0.46), TIMBER, "Book", GOLD_TRIM)
    for s_idx in range(9):
        sz = (s_idx - 4) * 0.04
        bx = (s_idx - 4) * (gz_len * 0.062)
        p.beam((-gz_len * 0.40, 1.162, sz), (gz_len * 0.40, 1.162, sz), 0.008, GOLD_TRIM, "Gold")
        p.slab((bx, 1.165, sz), (0.025, 0.042, 0.022), CREAM, "Card")
    r.chair(wing_x, 0.18 - 0.92, 180)

    # Outer bookshelves for calligraphy manuals & classical literature.
    for side in (-1, 1):
        r.shelf(side * (r.x - 0.30), 0.35, min(3.8, 2 * r.z - 3.6), 90 * side, 4)
    r.turn(0, 0)


def _european_salon(r: Room) -> None:
    """European language & literature salon with espresso counter, shelves and bunting."""
    p = r.p
    z = r.z
    _tag(r, 4.18, 2.70, "7e4535", 0.30)

    # Rear warm espresso bar counter.
    bar_w = min(5.4, max(3.4, 2 * r.x - 6.8))
    r.turn(0, z - 0.56)
    r.solid(0, 0, bar_w, 0.92, 1.24, "Table")
    p.slab((0, 0.52, 0), (bar_w, 1.02, 0.84), TIMBER, "Kraft")
    p.slab((0, 1.06, 0), (bar_w + 0.12, 0.085, 0.94), PLASTER, "Card", OCHRE)
    # Espresso machine, stacked porcelain cups and pastry cloche.
    p.slab((-bar_w * 0.24, 1.32, 0.06), (0.74, 0.44, 0.46), IRON, "Card")
    p.slab((-bar_w * 0.24, 1.36, -0.18), (0.58, 0.18, 0.04), GOLD_TRIM, "Gold")
    for k in range(3):
        p.rod((-0.05 + k * 0.16, 1.10, -0.06), (-0.05 + k * 0.16, 1.22, -0.06), 0.055, CREAM, "Card", 10, 0.072)
    p.disc((bar_w * 0.26, 1.12, -0.04), 0.24, 0.03, OCHRE, "Card", 14)
    p.rod((bar_w * 0.26, 1.13, -0.04), (bar_w * 0.26, 1.34, -0.04), 0.21, "d9f2f2", "Tracing", 12, 0.14)

    # Floor-to-ceiling timber bookshelves flanking side walls.
    for side in (-1, 1):
        r.shelf(side * (r.x - 0.30), 0.25, min(4.8, 2 * r.z - 3.4), 90 * side, 5)
        r.shelf(side * (r.x - 1.95), z - 0.30, min(2.6, r.x - bar_w * 0.5 - 1.1), 0, 5)

    # European cafe reading tables on left and right with wide central aisle.
    cafe_x = max(2.65, min(r.x - 2.35, r.x * 0.48))
    for side in (-1, 1):
        for tz in (-1.35, 1.55):
            if abs(tz) > r.z - 2.15:
                continue
            r.turn(side * cafe_x, tz)
            r.solid(0, 0, 1.58, 1.06, 0.78, "Table")
            p.slab((0, 0.71, 0), (1.56, 0.095, 1.04), "9c5234", "Kraft", CORE)
            p.rod((0, 0.0, 0), (0, 0.68, 0), 0.085, IRON, n=8)
            p.disc((0, 0.04, 0), 0.34, 0.05, IRON, n=12)
            p.slab((0, 0.77, 0), (1.06, 0.022, 0.68), PLASTER, "Card", GOLD_TRIM)
            for cup in (-1, 1):
                p.rod((cup * 0.28, 0.78, -0.14), (cup * 0.28, 0.89, -0.14), 0.058, CREAM, "Card", 10, 0.078)
                p.disc((cup * 0.28, 0.895, -0.14), 0.068, 0.008, "5c3523", n=10)
            _bankers_lamp(p, 0.0, 0.78, 0.12)
            r.chair(side * cafe_x, tz - 0.86, 180)
            r.chair(side * cafe_x, tz + 0.86, 0)

    # Overhead colourful paper pennant bunting strings.
    r.turn(0, 0)
    pennant_colors = (BRICK, GOLD_TRIM, SLATE, TEAL, CREAM, VERMILION)
    for bz in (-1.45, 1.25):
        p.beam((-r.x + 0.45, 3.08, bz), (r.x - 0.45, 3.08, bz), 0.022, IRON)
        count = 11
        for i in range(count):
            px = (i + 0.5 - count * 0.5) * ((2 * r.x - 1.6) / count)
            p.cut(
                [(px - 0.20, 3.07), (px + 0.20, 3.07), (px, 2.72)],
                bz - 0.01,
                0.02,
                pennant_colors[i % len(pennant_colors)],
                "Origami",
            )


def _vintage_cinema(r: Room) -> None:
    """Vintage red-curtain cinema and drama hall inside YantaAuditorium."""
    p = r.p
    z = r.z
    stage_w = min(11.4, max(6.2, 2 * r.x - 3.6))
    stage_d = min(3.40, max(2.45, r.z * 0.48))
    apron_z = z - stage_d * 0.5 - 0.06

    r.turn(0, 0)
    p.slab((0, 0.10, apron_z), (stage_w, 0.19, stage_d), "b87347", "Kraft", OCHRE)
    r.solid(0, apron_z, stage_w, stage_d, 0.196, "Deck")

    # Warm brass stage footlights along front apron rim.
    for i in range(-3, 4):
        fx = i * (stage_w * 0.12)
        p.slab((fx, 0.20, apron_z - stage_d * 0.5 + 0.10), (0.31, 0.022, 0.14), GOLD_TRIM, "Gold")
        p.slab((fx, 0.23, apron_z - stage_d * 0.5 + 0.10), (0.26, 0.048, 0.10), WARM_GLOW, "Lamplight")

    # Glowing silver screen with folded mountain art.
    p.slab((0, 1.78, z - 0.16), (stage_w - 0.14, 3.16, 0.18), IRON, "Book")
    r.solid(0, z - 0.16, stage_w - 0.10, 0.24, 3.30)
    screen_w = stage_w * 0.68
    p.slab((0, 1.66, z - 0.245), (screen_w + 0.14, 2.48, 0.03), GOLD_TRIM, "Gold")
    p.slab((0, 1.66, z - 0.265), (screen_w, 2.34, 0.04), "e8f2f2", "Lamplight")
    p.oval((screen_w * 0.24, 2.12, z - 0.30), 0.36, 0.36, 0.03, GOLD, "Lamplight", n=20)
    for ridge_idx, (h_mid, shade) in enumerate(((1.64, "5e879c"), (1.28, "3a6d7a"), (0.96, "274c57"))):
        p.cut(
            [
                (-screen_w * 0.47, 0.52),
                (-screen_w * 0.24, h_mid + 0.26),
                (0.0, h_mid - 0.10),
                (screen_w * 0.22, h_mid + 0.32),
                (screen_w * 0.47, 0.52),
            ],
            z - 0.31 - ridge_idx * 0.032,
            0.03,
            shade,
            "Origami",
            CORE,
        )

    # Pleated crimson velvet curtains & scalloped valance.
    p.slab((0, 3.10, z - 0.46), (stage_w + 0.22, 0.48, 0.52), VERMILION, "Book")
    p.slab((0, 2.86, z - 0.48), (stage_w + 0.24, 0.042, 0.54), GOLD_TRIM, "Gold")
    wing_w = min(2.15, stage_w * 0.22)
    for side in (-1, 1):
        for pleat in range(6):
            cx = side * (stage_w * 0.5 - wing_w + 0.18 + pleat * (wing_w / 6))
            p.cut(
                [(cx - 0.15, 0.205), (cx + 0.15, 0.205), (cx + 0.21, 2.94), (cx - 0.21, 2.94)],
                z - 0.56 - 0.05 * (pleat % 2),
                0.088,
                "912521" if pleat % 2 else VERMILION,
                "Origami",
                GOLD_TRIM,
            )
        r.solid(side * (stage_w * 0.5 - wing_w * 0.5), z - 0.44, wing_w, 0.42, 2.92)

    canopy_tag(r.book, p, _slug(r.site.id), (0, 2.58, z - 0.38), min(4.3, stage_w * 0.52), 0.54, IRON)

    # Vintage red-upholstered cinema seating banks with wide central & side aisles.
    seats_per_row = 4 if r.x >= 7.8 else 3
    seat_pitch = 0.64
    bank_w = seats_per_row * seat_pitch + 0.12
    bank_x = 1.92 + bank_w * 0.5
    front_limit = -r.z + 2.15
    stage_limit = apron_z - stage_d * 0.5 - 1.72
    rows = max(1, min(3, int((stage_limit - front_limit) / 2.02) + 1)) if stage_limit >= front_limit else 0
    for side in (-1, 1):
        if bank_x + bank_w * 0.5 > r.x - 1.60:
            continue
        for row in range(rows):
            cz = stage_limit - row * 2.02
            r.turn(side * bank_x, cz, 180)
            r.solid(0, 0.02, bank_w, 0.56, 0.92, "Seat")
            p.beam((-bank_w * 0.46, CHAIR - 0.10, 0), (bank_w * 0.46, CHAIR - 0.10, 0), 0.055, IRON)
            for leg in (-1, 0, 1):
                lx = leg * (bank_w * 0.42)
                p.rod((lx, 0, -0.16), (lx, CHAIR - 0.08, -0.14), 0.032, IRON, n=6)
                p.rod((lx, 0, 0.18), (lx, CHAIR - 0.08, 0.16), 0.032, IRON, n=6)
            for k in range(seats_per_row):
                sx = (k + 0.5 - seats_per_row * 0.5) * seat_pitch
                p.slab((sx, CHAIR - 0.025, 0), (0.52, 0.055, 0.48), VERMILION, "Kraft", OCHRE)
                p.slab((sx, 0.74, 0.22), (0.50, 0.34, 0.055), BRICK_DEEP, "Book")
                p.slab((sx - 0.27, CHAIR + 0.12, 0.02), (0.045, 0.04, 0.42), TIMBER)
                if k == seats_per_row - 1:
                    p.slab((sx + 0.27, CHAIR + 0.12, 0.02), (0.045, 0.04, 0.42), TIMBER)
    r.turn(0, 0)


def _canteen_lanterns(r: Room) -> None:
    """Hang warm hexagonal Chang'an paper lanterns high beneath the YantaDining ceiling."""
    p = r.p
    r.turn(0, 0)
    for vz in (-r.z * 0.44, 0.0, r.z * 0.42):
        for k in range(6):
            a, b = tau * k / 6, tau * (k + 1) / 6
            p.beam((1.06 * cos(a), 3.12, vz + 1.06 * sin(a)), (1.06 * cos(b), 3.12, vz + 1.06 * sin(b)), 0.082, BRICK)
            p.beam(
                (1.00 * cos(a), 3.06, vz + 1.00 * sin(a)),
                (1.00 * cos(b), 3.06, vz + 1.00 * sin(b)),
                0.050,
                WARM_GLOW,
                "Lamplight",
            )
            if k % 2 == 0:
                p.rod((1.06 * cos(a), 3.15, vz + 1.06 * sin(a)), (1.06 * cos(a), 3.44, vz + 1.06 * sin(a)), 0.015, IRON, n=5)


def _clinic(r: Room) -> None:
    """Campus health clinic with apothecary cabinets, cross emblem, desks and exam beds."""
    p = r.p
    z = r.z
    _tag(r, 3.52, 2.60, TEAL, 0.24)

    lane_x = max(2.42, min(3.25, r.x - 2.65))
    cab_w = min(2.48, max(1.82, (r.x - 2.15) * 0.70))

    for sign in (-1, 1):
        cx = sign * lane_x
        r.turn(cx, z - 0.31)
        r.solid(0, 0, cab_w, 0.56, 2.44)
        p.slab((0, 1.22, 0), (cab_w, 2.40, 0.54), PLASTER, "Kraft")
        for drawer in range(4):
            p.slab((-cab_w * 0.24, 0.48 + drawer * 0.46, -0.28), (cab_w * 0.34, 0.38, 0.08), "8fc9c8", "Book")
            p.slab((-cab_w * 0.24, 0.48 + drawer * 0.46, -0.33), (0.20, 0.055, 0.04), IRON)
        for cw, ch in ((0.92, 0.26), (0.26, 0.92)):
            p.slab((cab_w * 0.20, 1.26, -0.29), (cw, ch, 0.065), TEAL)

    if r.z >= 4.45:
        for sign in (-1, 1):
            cx = sign * lane_x
            bed_w = min(2.26, cab_w)
            r.turn(cx, 1.26)
            r.solid(0, 0, bed_w, 1.00, 0.74, "Table")
            p.slab((0, 0.31, 0), (bed_w - 0.04, 0.56, 0.96), TEAL, "Kraft")
            p.slab((0, 0.63, 0), (bed_w, 0.12, 1.00), PLASTER, "Book", CORE)
            p.slab((-bed_w * 0.30, 0.75, 0), (0.56, 0.11, 0.78), "c1e0cf", "Book", CORE)

            desk_w = min(1.88, cab_w)
            r.table(cx, -1.48, desk_w, "screen")
            r.chair(cx, -1.48 - 0.89, 180)
    else:
        r.table(-lane_x, -0.32, min(1.86, cab_w), "screen")
        r.chair(-lane_x, -0.32 - 0.89, 180)
        bed_w = min(2.18, cab_w)
        r.turn(lane_x, -0.15)
        r.solid(0, 0, bed_w, 1.00, 0.74, "Table")
        p.slab((0, 0.31, 0), (bed_w - 0.04, 0.56, 0.96), TEAL, "Kraft")
        p.slab((0, 0.63, 0), (bed_w, 0.12, 1.00), PLASTER, "Book", CORE)
        p.slab((-bed_w * 0.30, 0.75, 0), (0.54, 0.11, 0.78), "c1e0cf", "Book", CORE)
    r.turn(0, 0)


def _expert_lounge(r: Room) -> None:
    """Classic 1950s hospitality lounge with tea service, armchairs and bookshelves."""
    p = r.p
    r.lounge()
    # Add vintage clay teapot & cups on both lounge tables for hospitality warmth.
    for side in (-1, 1):
        xx = side * (r.x * 0.48)
        r.turn(xx, 0)
        p.disc((0.36, DESK + 0.025, -0.14), 0.19, 0.028, OCHRE, "Card", 12)
        p.rod((0.36, DESK + 0.04, -0.14), (0.36, DESK + 0.24, -0.14), 0.125, BRICK_WARM, "Kraft", 10, 0.088)
        p.disc((0.36, DESK + 0.26, -0.14), 0.092, 0.036, OCHRE, "Kraft", 10)
        for cup in (-1, 1):
            p.rod((-0.02 + cup * 0.14, DESK + 0.03, 0.22), (-0.02 + cup * 0.14, DESK + 0.13, 0.22), 0.048, CREAM, "Card", 10, 0.064)
    _tag(r, 3.68, 2.52, "8d4c37", 0.34)


def _studio_baffles(r: Room) -> None:
    """Mount warm timber acoustic ceiling baffles inside ExamCenter."""
    p = r.p
    r.turn(0, 0)
    count = max(3, min(6, int(r.z * 1.2)))
    for i in range(count):
        vz = (i + 0.5 - count * 0.5) * ((2 * r.z - 1.6) / count)
        p.slab((0, 3.28, vz), (min(5.4, r.x * 1.15), 0.10, 0.08), OCHRE, "Kraft", SLATE)


def furnish(book: Book, s: Plot, root: Part) -> None:
    """Populate a walkable XISU Yanta interior and emit its exact unique inscriptions."""
    if not s.room:
        return
    r = Room(book, s, root)
    r.mat()
    if s.room == "heritage":
        _heritage_archive(r)
    elif s.room == "stacks":
        _yanta_stacks(r)
    elif s.room == "gallery":
        _admin_gallery(r)
    elif s.room == "calligraphy":
        _calligraphy_hall(r)
    elif s.room == "salon":
        _european_salon(r)
    elif s.room == "cinema":
        _vintage_cinema(r)
    elif s.room in ("class", "studio"):
        r.classroom()
        if s.room == "studio":
            _studio_baffles(r)
        lesson(r)
    elif s.room == "basket":
        r.gym()
        score_sheet(r)
    elif s.room == "canteen":
        r.canteen()
        _canteen_lanterns(r)
    elif s.room == "clinic":
        _clinic(r)
    elif s.room == "lounge":
        _expert_lounge(r)
    else:
        raise ValueError(f"Unknown XISU Yanta room {s.room!r} at {s.id}")
