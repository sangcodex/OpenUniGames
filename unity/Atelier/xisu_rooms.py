"""Multilingual galleries, interpretation booths, studios and salons on the Chang'an sheet."""
from __future__ import annotations

from math import cos, sin, tau

from campus_detail import canopy_tag
from campus_life import dial, lesson, score_sheet
from campus_plan import Plot
from campus_rooms import Room
from campus_seminars import BINDING, PAIRS, chatter, pages, signals, streets, valley
from craft import CORE, GOLD, INK, KRAFT, NAVY, RED, SHADOW, TEAL, Book, Part, tint
from garden import CANOPY, tuft
from north_stock import CHAIR, DESK
from xisu_arch import (
    BRONZE,
    COLONNADE,
    CURTAIN_GLASS,
    IVORY,
    JADE_TEAL,
    LANTERN_RED,
    OCHRE_GOLD,
    ROOF_SLATE,
    SAND,
    SLATE_BLUE,
    SLATE_DARK,
    TERRACOTTA,
    WARM_LAMP,
)

for _site_id, _hue in (
    ("Admin", "843d2e"),
    ("Library", "2b5782"),
    ("Qizhi", "3c647e"),
    ("IntlCenter", "8c4b36"),
    ("TeachA", "33658a"),
    ("TeachB", "2d796c"),
    ("TeachE", "984b3e"),
    ("TeachG", "3c5a82"),
    ("TeachH", "8c4237"),
    ("LabB", "2b6d78"),
    ("Activity", "9e3b33"),
    ("DiningOne", "9a4835"),
    ("ZhongnanDining", "8f3f32"),
    ("XisuClinic", "2e7778"),
    ("Dorm2", "b55441"),
):
    BINDING.setdefault(_site_id, _hue)

for _site_id, _sketches in (
    ("TeachA", (chatter, pages)),
    ("TeachB", (signals, chatter)),
    ("TeachE", (pages, valley)),
    ("TeachG", (pages, chatter)),
    ("TeachH", (chatter, streets)),
    ("LabB", (signals, pages)),
):
    PAIRS.setdefault(_site_id, _sketches)


def _slug(site_id: str) -> str:
    return site_id if site_id.startswith("Xisu") else "Xisu" + site_id


def _tag(r: Room, width: float, height: float = 2.66, color: str = NAVY, depth: float = 0.28) -> None:
    r.turn(0, 0)
    canopy_tag(r.book, r.p, _slug(r.site.id), (0, height, r.z - depth), width, 0.52, color)


def _mini_camel(p: Part, x: float, y: float, z: float, scale: float = 1.0, *, facing: float = 1.0) -> None:
    """Fold a tiny origami Silk Road camel figurine."""
    s = scale
    f = facing
    dye = "c98448"
    p.slab((x, y + 0.16 * s, z), (0.28 * s, 0.11 * s, 0.10 * s), dye, "Origami", SHADOW)
    # Twin folded humps.
    for hx in (-0.065, 0.065):
        p.cut(
            [
                (x + (hx - 0.055) * s, y + 0.21 * s),
                (x + (hx + 0.055) * s, y + 0.21 * s),
                (x + hx * s, y + 0.30 * s),
            ],
            z - 0.04 * s,
            0.08 * s,
            tint(dye, 0.12),
            "Origami",
        )
    # Neck and head.
    p.beam((x + 0.12 * f * s, y + 0.19 * s, z), (x + 0.22 * f * s, y + 0.31 * s, z), 0.052 * s, dye)
    p.slab((x + 0.25 * f * s, y + 0.32 * s, z), (0.095 * s, 0.062 * s, 0.068 * s), tint(dye, 0.08), "Origami")
    # Four slender legs.
    for lx in (-0.10, 0.10):
        for lz in (-0.032, 0.032):
            p.rod((x + lx * s, y, z + lz * s), (x + lx * s, y + 0.14 * s, z + lz * s), 0.014 * s, SHADOW, n=5)


def _bankers_lamp(p: Part, x: float, y: float, z: float) -> None:
    """Place a warm emerald-green bankers' reading lamp with brass stem and Lamplight glow."""
    p.disc((x, y + 0.025, z), 0.115, 0.042, BRONZE, "Gold", 12, edge=GOLD)
    p.rod((x, y + 0.04, z), (x, y + 0.34, z), 0.024, GOLD, "Gold", 8)
    p.slab((x, y + 0.36, z), (0.28, 0.095, 0.16), "1f7a5a", "Card", GOLD)
    p.slab((x, y + 0.315, z), (0.23, 0.045, 0.12), WARM_LAMP, "Lamplight")


def _gallery(r: Room) -> None:
    """Silk Road camel-and-arch diorama, campus miniature under glass and calligraphy plates."""
    p = r.p
    z = r.z
    _tag(r, 4.16, 2.74, "843d2e", 0.31)

    # Overhead gallery coffer track beams with glowing spotlights.
    r.turn(0, 0)
    for vz in (-r.z * 0.48, 0.0, r.z * 0.44):
        p.slab((0, 3.28, vz), (r.x * 1.48, 0.075, 0.085), SLATE_DARK, "Kraft")
        for sx in (-r.x * 0.52, -r.x * 0.18, r.x * 0.18, r.x * 0.52):
            p.rod((sx, 3.26, vz), (sx, 3.12, vz), 0.052, SLATE_DARK, n=6, top=0.072)
            p.disc((sx, 3.12, vz), 0.062, 0.025, WARM_LAMP, "Lamplight", 8)

    # Back wall Silk Road relief mural with folded dunes, stone archway and caravan route.
    panel_w = min(7.4, max(4.2, 2 * r.x - 3.6))
    r.turn(0, z - 0.14)
    r.solid(0, 0, panel_w, 0.28, 3.06)
    p.slab((0, 1.54, 0), (panel_w, 2.86, 0.22), SLATE_BLUE, "Book", CORE)
    p.slab((0, 1.54, -0.12), (panel_w - 0.34, 2.48, 0.06), IVORY, "Kraft", SAND)

    # Layered folded desert dune relief across the lower mural.
    p.cut(
        [
            (-panel_w * 0.45, 0.34),
            (-panel_w * 0.26, 0.94),
            (-panel_w * 0.04, 0.72),
            (panel_w * 0.20, 1.06),
            (panel_w * 0.45, 0.34),
        ],
        -0.155,
        0.032,
        "dfb578",
        "Origami",
        CORE,
    )
    p.cut(
        [
            (-panel_w * 0.45, 0.34),
            (-panel_w * 0.14, 0.76),
            (panel_w * 0.12, 0.56),
            (panel_w * 0.38, 0.84),
            (panel_w * 0.45, 0.34),
        ],
        -0.175,
        0.028,
        TERRACOTTA,
        "Origami",
        GOLD,
    )
    # Gilded Silk Road route arc and glowing destination medallions.
    stops = [
        (-panel_w * 0.36, 1.24),
        (-panel_w * 0.18, 1.62),
        (0.0, 1.44),
        (panel_w * 0.19, 1.84),
        (panel_w * 0.35, 1.54),
    ]
    p.stroke([(sx, sy, -0.185) for sx, sy in stops], 0.038, GOLD, "Gold")
    for idx, (sx, sy) in enumerate(stops):
        p.oval((sx, sy, -0.195), 0.10, 0.10, 0.028, TERRACOTTA if idx % 2 == 0 else JADE_TEAL, "Book", n=12, edge=GOLD)
        p.slab((sx, sy - 0.22, -0.182), (0.48, 0.065, 0.022), SLATE_BLUE)

    # Miniature carved relief arch & camel caravan silhouettes on the mural ledge.
    p.slab((-panel_w * 0.28, 0.84, -0.195), (0.64, 0.58, 0.045), SAND, "Kraft", GOLD)
    p.slab((-panel_w * 0.28, 0.72, -0.215), (0.28, 0.36, 0.03), SLATE_DARK)
    for c_idx in range(3):
        cx = -panel_w * 0.08 + c_idx * 0.56
        p.slab((cx, 0.68, -0.20), (0.26, 0.12, 0.032), BRONZE, "Origami", GOLD)
        p.slab((cx + 0.14, 0.76, -0.20), (0.08, 0.12, 0.03), BRONZE, "Origami")

    # Side walls: framed gold-trimmed calligraphy display plates.
    vitrine_w = min(2.44, max(1.76, r.x * 0.34))
    vitrine_x = max(2.55 + vitrine_w * 0.5, min(r.x - 1.75 - vitrine_w * 0.5, r.x * 0.54))
    for side in (-1, 1):
        r.turn(side * (r.x - 0.16), 0.22, 90 * side)
        board_span = min(4.6, max(2.6, 2 * r.z - 3.2))
        r.solid(0, 0, board_span, 0.26, 2.78)
        p.slab((0, 1.48, 0), (board_span, 2.54, 0.20), SAND, "Kraft", CORE)
        for k in (-1, 0, 1):
            px = k * (board_span * 0.30)
            frame_w = board_span * 0.25
            # Gold-trimmed lacquer frame + ivory calligraphy scroll.
            p.slab((px, 1.52, -0.112), (frame_w + 0.08, 1.74, 0.038), GOLD, "Gold")
            p.slab((px, 1.52, -0.126), (frame_w, 1.64, 0.036), (TERRACOTTA, SLATE_BLUE, JADE_TEAL)[k + 1], "Book", GOLD)
            p.slab((px, 1.52, -0.145), (frame_w * 0.76, 1.38, 0.018), IVORY, "Card", CORE)
            # Stylized vertical calligraphy brushwork columns and vermilion stamp dot.
            for col in (-1, 0, 1):
                col_h = 0.88 - 0.14 * abs(col)
                p.slab((px + col * frame_w * 0.20, 1.56, -0.158), (0.048, col_h, 0.014), INK, "Book")
            p.slab((px - frame_w * 0.24, 1.02, -0.16), (0.085, 0.085, 0.016), LANTERN_RED, "Book")

        # Glass display vitrines flanking the gallery floor.
        if r.x >= 5.4:
            r.turn(side * vitrine_x, 0.30)
            r.solid(0, 0, vitrine_w, 1.22, 2.18, "Table")
            p.slab((0, 0.45, 0), (vitrine_w, 0.88, 1.18), TERRACOTTA if side < 0 else SLATE_BLUE, "Book", CORE)
            p.slab((0, 0.92, 0), (vitrine_w + 0.08, 0.08, 1.24), IVORY, "Card", GOLD)
            # Translucent glass showcase hood on slender brass posts.
            hx, hz = vitrine_w * 0.48, 0.56
            for sx in (-1, 1):
                for sz in (-1, 1):
                    p.rod((sx * hx, 0.96, sz * hz), (sx * hx, 2.12, sz * hz), 0.022, GOLD, "Gold", 6)
            p.slab((0, 2.14, 0), (vitrine_w + 0.02, 0.055, 1.18), KRAFT, "Card", GOLD)
            for sz in (-hz, hz):
                p.face([(-hx, 0.96, sz), (-hx, 2.12, sz), (hx, 2.12, sz), (hx, 0.96, sz)], "d8f0f2", "Tracing")
            for sx in (-hx, hx):
                p.face([(sx, 0.96, -hz), (sx, 2.12, -hz), (sx, 2.12, hz), (sx, 0.96, hz)], "cce8eb", "Tracing")

            if side < 0:
                # West vitrine: Silk Road miniature camel-and-arch relief diorama.
                p.slab((0, 0.975, 0), (vitrine_w - 0.16, 0.045, 1.02), "e5c48c", "Kraft", CORE)
                # Oasis turquoise ribbon & folded desert ridge.
                p.disc((0.54, 1.005, 0.18), 0.26, 0.015, "53a8b5", "Window", 14)
                p.cut([(-0.88, 1.00), (-0.42, 1.38), (0.14, 1.22), (0.76, 1.44), (0.94, 1.00)], 0.28, 0.16, "d69d5c", "Origami")
                # Miniature Silk Road arch gateway.
                p.slab((-0.62, 1.24, -0.04), (0.16, 0.48, 0.24), SAND, "Kraft", CORE)
                p.slab((-0.18, 1.24, -0.04), (0.16, 0.48, 0.24), SAND, "Kraft", CORE)
                p.slab((-0.40, 1.52, -0.04), (0.64, 0.14, 0.28), TERRACOTTA, "Book", GOLD)
                # Two folded origami camels passing the arch.
                _mini_camel(p, 0.16, 1.00, -0.08, scale=0.88, facing=1.0)
                _mini_camel(p, -0.40, 1.00, 0.06, scale=0.78, facing=1.0)
            else:
                # East vitrine: Chang'an campus miniature under glass.
                p.slab((0, 0.975, 0), (vitrine_w - 0.16, 0.045, 1.02), "89b06c", "Leaf")
                # Miniature Mingde Lake inlay & East-West axis path.
                p.disc((0.36, 1.005, -0.22), 0.30, 0.014, "4ca0b0", "Window", 16)
                p.slab((0.0, 1.004, 0.04), (vitrine_w - 0.26, 0.012, 0.14), IVORY)
                # Miniature Library with tiny dome.
                p.slab((-0.46, 1.18, 0.14), (0.58, 0.36, 0.44), IVORY, "Card", SAND)
                p.rod((-0.46, 1.36, 0.14), (-0.46, 1.52, 0.14), 0.14, SLATE_BLUE, "Origami", 8, 0.04)
                p.disc((-0.46, 1.53, 0.14), 0.04, 0.04, GOLD, "Gold", 6)
                # Miniature Admin with tiny clock belfry spire.
                p.slab((0.46, 1.16, 0.20), (0.56, 0.32, 0.32), "efe4d0", "Card", SAND)
                p.slab((0.46, 1.44, 0.20), (0.14, 0.26, 0.14), TERRACOTTA, "Book", GOLD)
                p.rod((0.46, 1.57, 0.20), (0.46, 1.72, 0.20), 0.07, ROOF_SLATE, "Origami", 4, 0.015)
                # Miniature cherry blossom clusters on the west lawn.
                for tx, tz in ((-0.78, -0.22), (-0.52, -0.26), (-0.22, -0.22)):
                    p.rod((tx, 1.00, tz), (tx, 1.14, tz), 0.02, KRAFT, n=5)
                    p.disc((tx, 1.16, tz), 0.095, 0.08, "f6a8b8", "Leaf", 8)
    r.turn(0, 0)


def _stacks(r: Room) -> None:
    """Multilingual library with vaulted ceiling lantern, globe stand, catalogue and bankers' lamps."""
    p = r.p
    r.library()

    # Add warm green bankers' lamps and neatly stacked books onto the existing reading tables.
    offset = r.x * 0.464
    table_w = min(2.88, r.x * 0.366)
    rows = max(1, int((2 * r.z - 1.9) / 4.68))
    for side in (-1, 1):
        for j in range(rows):
            zz = (j - (rows - 1) / 2) * 4.68
            r.turn(offset * side, zz)
            _bankers_lamp(p, -table_w * 0.28, DESK, -0.06)
            # Small multilingual book stack beside each bankers' lamp.
            for b_i, b_dye in enumerate((TERRACOTTA, SLATE_BLUE, JADE_TEAL)):
                p.slab((0.06, DESK + 0.024 + b_i * 0.042, 0.18), (0.28 - b_i * 0.02, 0.038, 0.20), b_dye, "Book", IVORY)
    r.turn(0, 0)

    # Glowing vaulted ceiling lantern beams spanning the central reading atrium.
    beam_w = min(7.6, r.x * 0.62)
    for bz in (-r.z * 0.62, -r.z * 0.22, r.z * 0.18, r.z * 0.58):
        p.slab((0, 3.36, bz), (beam_w, 0.16, 0.22), KRAFT, "Kraft", GOLD)
        for seg in (-1.9, 0.0, 1.9):
            p.slab((seg, 3.25, bz), (1.35, 0.075, 0.18), WARM_LAMP, "Lamplight")
    for side_b in (-1, 1):
        p.slab((side_b * beam_w * 0.46, 3.38, 0.0), (0.20, 0.18, r.z * 1.48), KRAFT, "Kraft", SHADOW)

    # Wooden card-catalogue chest centered cleanly at the rear wall under XisuLibrary.
    cat_w = 3.58
    r.turn(0, r.z - 0.32)
    r.solid(0, 0, cat_w, 0.48, 2.38)
    p.slab((0, 1.06, 0), (cat_w, 2.12, 0.46), KRAFT, "Book", SHADOW)
    p.slab((0, 2.16, 0), (cat_w + 0.12, 0.10, 0.54), IVORY, "Card", GOLD)
    for row in range(5):
        for col in range(7):
            dx = (col - 3) * 0.47
            dy = 0.28 + row * 0.34
            p.slab((dx, dy, -0.245), (0.43, 0.29, 0.04), "cf9254", "Kraft", CORE)
            p.slab((dx, dy + 0.03, -0.272), (0.20, 0.09, 0.015), IVORY, "Card")
            p.slab((dx, dy - 0.06, -0.278), (0.11, 0.03, 0.025), GOLD, "Gold")
    r.turn(0, 0)

    # Flanking rear bookshelves on either side of the card-catalogue chest.
    if r.x > 10.2:
        wing_x = min(r.x - 2.6, cat_w * 0.5 + 3.4)
        for side in (-1, 1):
            r.shelf(side * wing_x, r.z - 0.32, 3.2, 0, 5)

    # Folded brass globe stand in the generous central-rear reading plaza (> 4m clear aisles).
    globe_z = r.z - 4.35
    r.turn(0, globe_z)
    r.solid(0, 0, 1.32, 1.32, 2.26, "Table")
    p.disc((0, 0.09, 0), 0.62, 0.18, KRAFT, "Kraft", 8, edge=GOLD)
    p.rod((0, 0.18, 0), (0, 0.96, 0), 0.28, "8c5432", "Kraft", 8, 0.18)
    p.disc((0, 1.00, 0), 0.42, 0.09, IVORY, "Card", 8, edge=GOLD)
    # Tilted brass meridian ring and faceted multilingual origami globe.
    g_cy = 1.66
    g_r = 0.48
    p.ring((0, g_cy, 0), g_r + 0.09, 0.045, 0.055, GOLD, "Gold", 28)
    p.rod((0, 1.02, 0), (0, g_cy - g_r - 0.05, 0), 0.045, GOLD, "Gold", 8)
    p.rod((-0.22, g_cy - 0.48, 0), (0.22, g_cy + 0.48, 0), 0.024, GOLD, "Gold", 8)
    for lat_i in range(-2, 3):
        lat_y = g_cy + lat_i * 0.15
        band_r = max(0.16, (g_r * g_r - (lat_i * 0.15) ** 2) ** 0.5)
        p.disc((0, lat_y + 0.07, 0), band_r, 0.135, ("468c9b", "3c7c8d", "529aa6")[lat_i % 3], "Origami", 14, edge=GOLD)
    # Gilded relief continent patches orbiting the globe equator.
    for c_k in range(5):
        ang = c_k * tau / 5
        p.slab(((g_r + 0.015) * cos(ang), g_cy + 0.06 * (1 if c_k % 2 else -1), (g_r + 0.015) * sin(ang)), (0.14, 0.18, 0.14), OCHRE_GOLD, "Gold")
    r.turn(0, 0)

    _tag(r, 4.5, 2.86, NAVY, 0.62)
    for sign in (-1, 1):
        p.rod((sign * 1.82, 2.96, r.z - 0.62), (sign * 1.82, 3.39, r.z - 0.62), 0.022, KRAFT, n=6)


def _headset_console(p: Part) -> None:
    """Place a dual interpreter console unit, gooseneck mics and folded headphones on a desk."""
    # Slanted interpreter control console with glowing status LEDs.
    p.slab((0.0, DESK + 0.045, 0.04), (0.52, 0.075, 0.24), SLATE_DARK, "Card", IVORY)
    for led_i, led_dye in enumerate((LANTERN_RED, WARM_LAMP, "64d28b", WARM_LAMP)):
        p.oval((-0.15 + led_i * 0.10, DESK + 0.088, 0.01), 0.018, 0.018, 0.015, led_dye, "Lamplight", n=6)
    # Dual gooseneck microphones.
    for mx in (-0.28, 0.28):
        p.rod((mx, DESK + 0.02, -0.05), (mx * 0.92, DESK + 0.25, -0.14), 0.013, NAVY, n=6)
        p.oval((mx * 0.92, DESK + 0.26, -0.15), 0.024, 0.024, 0.030, RED, "Lamplight", n=8)
    # Folded over-ear interpreter headphones.
    hx, hz = 0.42, -0.06
    for ear in (-1, 1):
        p.oval((hx + ear * 0.095, DESK + 0.065, hz), 0.034, 0.054, 0.048, SLATE_BLUE, "Card", n=10)
    p.stroke(
        [
            (hx - 0.095, DESK + 0.09, hz),
            (hx - 0.06, DESK + 0.175, hz),
            (hx + 0.06, DESK + 0.175, hz),
            (hx + 0.095, DESK + 0.09, hz),
        ],
        0.022,
        NAVY,
    )


def _interpretation(r: Room) -> None:
    """Simultaneous-interpretation hall with ON AIR lamps, 6 world clocks and dual consoles."""
    p = r.p
    z = r.z

    booth_span = min(8.6, max(4.2, 2 * r.x - 3.8))
    booth_count = 3 if booth_span >= 6.0 else 2
    unit_w = booth_span / booth_count
    booth_d = 1.18
    booth_z = z - booth_d * 0.5 - 0.04

    r.turn(0, booth_z)
    r.solid(0, 0, booth_span + 0.08, booth_d + 0.08, 2.68)
    p.slab((0, 1.31, 0), (booth_span, 2.58, booth_d), COLONNADE, "Kraft", SAND)
    p.slab((0, 2.54, -0.04), (booth_span + 0.16, 0.16, booth_d + 0.12), SLATE_BLUE, "Book", IVORY)

    for i in range(booth_count):
        bx = (i + 0.5 - booth_count * 0.5) * unit_w
        window_w = unit_w - 0.24
        p.slab((bx, 0.48, -booth_d * 0.5 + 0.04), (unit_w - 0.10, 0.92, 0.08), TERRACOTTA, "Book", SAND)
        p.slab((bx, 1.56, -booth_d * 0.5 + 0.05), (window_w, 1.16, 0.04), CURTAIN_GLASS, "Window")
        p.face(
            [
                (bx - window_w * 0.46, 1.02, -booth_d * 0.5 + 0.02),
                (bx + window_w * 0.46, 1.02, -booth_d * 0.5 + 0.02),
                (bx + window_w * 0.46, 2.10, -booth_d * 0.5 + 0.02),
                (bx - window_w * 0.46, 2.10, -booth_d * 0.5 + 0.02),
            ],
            "9ad0d8",
            "Cellophane",
        )
        # Dual interpreter consoles & folded headphones inside each soundproof booth.
        p.slab((bx, 0.94, -0.10), (window_w - 0.08, 0.06, 0.48), KRAFT, "Kraft", CORE)
        for seat_offset in (-0.34, 0.34):
            sx = bx + seat_offset
            p.slab((sx, 1.01, -0.14), (0.42, 0.06, 0.22), SLATE_DARK, "Card", IVORY)
            p.oval((sx - 0.08, 1.06, -0.22), 0.024, 0.024, 0.024, WARM_LAMP, "Lamplight", n=6)
            p.oval((sx + 0.08, 1.06, -0.22), 0.024, 0.024, 0.024, RED, "Lamplight", n=6)
            p.slab((sx, 1.19, -0.02), (0.34, 0.22, 0.03), NAVY, "Card")
            p.rod((sx, 1.02, -0.18), (sx, 1.24, -0.26), 0.012, NAVY, n=5)
            p.oval((sx + 0.14, 1.03, -0.16), 0.038, 0.046, 0.038, SLATE_BLUE, "Card", n=8)
        # Glowing red ON AIR booth indicator lamp mounted cleanly above each glass booth.
        p.slab((bx, 2.34, -booth_d * 0.5 - 0.05), (0.84, 0.22, 0.11), SLATE_DARK, "Card")
        p.slab((bx, 2.34, -booth_d * 0.5 - 0.095), (0.68, 0.13, 0.04), "ff483a", "Lamplight")
        for cap_s in (-1, 1):
            p.oval((bx + cap_s * 0.37, 2.34, -booth_d * 0.5 - 0.10), 0.034, 0.034, 0.024, GOLD, "Gold", n=8)
    for div in range(booth_count + 1):
        dx = (div - booth_count * 0.5) * unit_w
        p.slab((dx, 1.31, -booth_d * 0.5 + 0.04), (0.11, 2.56, 0.12), IVORY, "Card", SAND)

    # 6 international time-zone clocks flanking the central XisuQizhi canopy sign along the header.
    r.turn(0, 0)
    front_face = booth_z - booth_d * 0.5
    clock_xs = (-3.85, -3.05, -2.25, 2.25, 3.05, 3.85)
    clock_minutes = (0, 15, 25, 40, 50, 5)
    zone_dyes = (TERRACOTTA, JADE_TEAL, SLATE_BLUE, OCHRE_GOLD, "8d4c68", TEAL)
    for idx, (cx, minute) in enumerate(zip(clock_xs, clock_minutes, strict=True)):
        if abs(cx) < r.x - 0.65:
            p.local((cx, 2.98, front_face + 0.03), scale=(0.74, 0.74, 0.74))
            dial(r, 0.0, 0.0, 0.0, minute)
            p.local()
            p.slab((cx, 2.66, front_face - 0.03), (0.46, 0.075, 0.028), zone_dyes[idx], "Card", IVORY)
    canopy_tag(r.book, p, _slug(r.site.id), (0, 2.98, front_face - 0.04), min(3.4, booth_span * 0.44), 0.46, SLATE_BLUE)

    desk_w = min(1.88, max(1.42, (r.x - 3.65) * 0.92))
    desk_x = max(2.25 + desk_w * 0.5, min(r.x - 1.55 - desk_w * 0.5, r.x * 0.53))
    z_hi = front_face - 1.65
    z_lo = -r.z + 2.05
    if z_hi - z_lo >= 3.05:
        mid_z = (z_lo + z_hi) * 0.5
        rows_z = (mid_z - 1.48, mid_z + 1.48)
    else:
        rows_z = (max(-0.45, (z_lo + z_hi) * 0.5),)

    for side in (-1, 1):
        for zz in rows_z:
            r.table(side * desk_x, zz, desk_w, "screen")
            r.turn(side * desk_x, zz)
            _headset_console(p)
            r.chair(side * desk_x, zz - 0.88, 180)
    r.turn(0, 0)


def _tea_salon(r: Room) -> None:
    """Cross-cultural tea and coffee salon with international pennant bunting overhead."""
    p = r.p
    _tag(r, 3.82, 2.58, "803f2e", 0.24)

    # Overhead colourful international paper pennant bunting criss-crossing high under the ceiling.
    r.turn(0, 0)
    bunting_colors = (LANTERN_RED, JADE_TEAL, GOLD, SLATE_BLUE, "5b9e56", "e88397")
    strings = (
        ((-r.x + 0.6, 3.16, -r.z + 1.2), (r.x - 0.6, 3.16, r.z - 1.2)),
        ((-r.x + 0.6, 3.16, r.z - 1.2), (r.x - 0.6, 3.16, -r.z + 1.2)),
        ((-r.x + 0.6, 3.14, 0.0), (r.x - 0.6, 3.14, 0.0)),
    )
    for s_idx, (a, b) in enumerate(strings):
        p.beam(a, b, 0.018, GOLD, "Gold")
        pennants = 11
        for k in range(1, pennants):
            t = k / pennants
            sag = 0.22 * (1.0 - (2.0 * t - 1.0) ** 2)
            px = a[0] + (b[0] - a[0]) * t
            py = a[1] - sag
            pz = a[2] + (b[2] - a[2]) * t
            dx = (b[0] - a[0]) / pennants * 0.36
            dz = (b[2] - a[2]) / pennants * 0.36
            dye = bunting_colors[(k + s_idx * 2) % len(bunting_colors)]
            p.panel(
                [(px - dx, py, pz - dz), (px + dx, py, pz + dz), (px, py - 0.30, pz)],
                (0, 0, 0.014),
                dye,
                "Origami",
                IVORY,
            )

    tapestry_w = min(3.2, max(2.0, r.x * 0.48))
    r.turn(0, r.z - 0.11)
    r.solid(0, 0, tapestry_w, 0.22, 2.32)
    p.slab((0, 1.36, 0), (tapestry_w, 1.88, 0.16), TERRACOTTA, "Book", GOLD)
    p.oval((0, 1.42, -0.10), 0.48, 0.48, 0.03, SAND, "Kraft", n=24, edge=GOLD)
    for ray in range(8):
        ang = ray * tau / 8
        p.beam((0, 1.42, -0.12), (0.36 * cos(ang), 1.42 + 0.36 * sin(ang), -0.12), 0.026, SLATE_BLUE)

    table_w = min(2.26, max(1.68, r.x * 0.34))
    salon_x = max(2.35 + table_w * 0.5, min(r.x - 1.55 - table_w * 0.5, r.x * 0.53))
    for side in (-1, 1):
        shelf_w = min(2.68, max(1.8, r.x - 2.3))
        r.shelf(side * salon_x, r.z - 0.29, shelf_w, 0, 4)

        r.turn(side * salon_x, -0.26)
        r.solid(0, 0, table_w, 1.22, 0.77, "Table")
        p.slab((0, 0.71, 0), (table_w, 0.115, 1.22), "a85b37", "Kraft", CORE)
        for leg in (-1, 1):
            p.slab((leg * (table_w * 0.38), 0.34, 0), (0.095, 0.67, 0.98), KRAFT, "Kraft")
        p.slab((0, 0.78, 0), (table_w * 0.72, 0.036, 0.86), JADE_TEAL if side < 0 else SLATE_BLUE, "Book", GOLD)

        if side < 0:
            # West table: Chinese clay teapot gongfu tea tray.
            p.slab((0.0, 0.82, 0.0), (1.18, 0.055, 0.68), "7c4928", "Kraft", CORE)
            for slat in range(-3, 4):
                p.slab((slat * 0.15, 0.852, 0.0), (0.03, 0.012, 0.60), "b67742")
            p.rod((0.32, 0.85, 0.0), (0.32, 1.09, 0.0), 0.175, TERRACOTTA, "Kraft", 12, 0.12)
            p.rod((0.24, 0.92, 0.0), (0.04, 1.08, 0.0), 0.052, TERRACOTTA, "Kraft", 10, 0.034)
            p.disc((0.32, 1.12, 0.0), 0.125, 0.042, SAND, "Kraft", 12)
            p.disc((0.32, 1.155, 0.0), 0.04, 0.035, GOLD, "Gold", 8)
            for cx_off in (-0.18, -0.42):
                for cz_off in (-0.16, 0.16):
                    p.rod((cx_off, 0.85, cz_off), (cx_off, 0.96, cz_off), 0.062, IVORY, "Card", 10, 0.088)
                    p.disc((cx_off, 0.962, cz_off), 0.080, 0.008, "c88f3b", n=10)
            p.rod((-0.78, 0.80, -0.14), (-0.78, 1.04, -0.14), 0.095, JADE_TEAL, "Kraft", 10, 0.095)
            p.disc((-0.78, 1.055, -0.14), 0.085, 0.03, GOLD, "Gold", 10)
        else:
            # East table: European coffee pot and 2-tier pastry stand display.
            p.disc((-0.34, 0.83, 0.0), 0.28, 0.028, IVORY, "Card", 14, edge=GOLD)
            p.rod((-0.34, 0.84, 0.0), (-0.34, 1.24, 0.0), 0.025, GOLD, "Gold", 8)
            p.disc((-0.34, 1.12, 0.0), 0.21, 0.026, IVORY, "Card", 14, edge=GOLD)
            for p_i in range(5):
                ang = p_i * tau / 5
                p.disc((-0.34 + 0.14 * cos(ang), 0.87, 0.14 * sin(ang)), 0.062, 0.042, "d99546", "Kraft", 8)
            for p_i in range(3):
                ang = p_i * tau / 3
                p.disc((-0.34 + 0.095 * cos(ang), 1.155, 0.095 * sin(ang)), 0.055, 0.036, "f2c272", "Kraft", 8)
                p.disc((-0.34 + 0.095 * cos(ang), 1.182, 0.095 * sin(ang)), 0.026, 0.018, LANTERN_RED, "Origami", 6)
            # Gleaming European coffee carafe & espresso cups on saucers.
            p.rod((0.40, 0.80, -0.04), (0.40, 1.16, -0.04), 0.125, SLATE_DARK, "Card", 12, 0.105)
            p.disc((0.40, 1.18, -0.04), 0.11, 0.035, GOLD, "Gold", 12)
            p.beam((0.52, 0.90, -0.04), (0.56, 1.12, -0.04), 0.032, GOLD, "Gold")
            for cz_off in (-0.24, 0.24):
                p.disc((0.06, 0.815, cz_off), 0.12, 0.018, IVORY, "Card", 12, edge=GOLD)
                p.rod((0.06, 0.825, cz_off), (0.06, 0.94, cz_off), 0.065, IVORY, "Card", 10, 0.088)
                p.disc((0.06, 0.942, cz_off), 0.078, 0.008, "5c3420", n=10)

        r.chair(side * salon_x, -0.26 - 0.90, 180)
        r.chair(side * salon_x, -0.26 + 0.90, 0)
    r.turn(0, 0)


def _drama_stage(r: Room) -> None:
    """Drama auditorium with glowing stage footlights, pleated curtains and starry Qinling backdrop."""
    p = r.p
    z = r.z
    stage_w = min(11.4, max(5.6, 2 * r.x - 3.2))
    stage_d = min(3.45, max(2.4, r.z * 0.52))
    apron_z = z - stage_d * 0.5 - 0.06
    apron_front = apron_z - stage_d * 0.5

    r.turn(0, 0)
    p.slab((0, 0.102, apron_z), (stage_w, 0.19, stage_d), "c48453", "Kraft", SAND)
    r.solid(0, apron_z, stage_w, stage_d, 0.198, "Deck")

    # Warm glowing stage footlights mounted along the front apron lip (zero walk obstruction).
    lamps = max(7, round(stage_w / 1.35))
    for i in range(lamps):
        fx = ((i + 0.5) / lamps - 0.5) * (stage_w - 1.1)
        p.slab((fx, 0.135, apron_front - 0.03), (0.28, 0.11, 0.09), SLATE_DARK, "Card")
        p.slab((fx, 0.145, apron_front - 0.068), (0.20, 0.075, 0.035), WARM_LAMP, "Lamplight")

    # Overhead theatrical spotlight truss pointing down toward the stage.
    truss_z = apron_front - 0.95
    p.beam((-stage_w * 0.44, 3.24, truss_z), (stage_w * 0.44, 3.24, truss_z), 0.075, SLATE_DARK)
    for spot_x in (-stage_w * 0.32, -stage_w * 0.11, stage_w * 0.11, stage_w * 0.32):
        p.rod((spot_x, 3.24, truss_z), (spot_x, 3.04, truss_z + 0.18), 0.075, SLATE_DARK, n=8, top=0.095)
        p.disc((spot_x, 3.04, truss_z + 0.18), 0.085, 0.025, WARM_LAMP, "Lamplight", 8)

    # Backlit paper Qinling starry backdrop on stage.
    p.slab((0, 1.74, z - 0.15), (stage_w - 0.16, 3.12, 0.18), "1d3452", "Book", CORE)
    p.slab((0, 3.09, z - 0.44), (stage_w + 0.28, 0.52, 0.52), "9b2624", "Book", GOLD)
    # Ornate golden pelmet trim & scalloped curtain fringe along the proscenium top.
    p.slab((0, 2.84, z - 0.71), (stage_w + 0.22, 0.065, 0.05), GOLD, "Gold")
    r.solid(0, z - 0.15, stage_w - 0.12, 0.24, 3.30)

    # Glowing moon & starry Qinling twilight sky.
    p.oval((stage_w * 0.20, 2.18, z - 0.26), 0.48, 0.48, 0.04, WARM_LAMP, "Lamplight", n=24)
    for s_idx in range(28):
        sx = ((s_idx * 37) % 100 / 100.0 - 0.5) * (stage_w * 0.74)
        sy = 1.65 + ((s_idx * 53) % 100 / 100.0) * 1.12
        sr = 0.042 if s_idx % 4 == 0 else 0.024
        p.oval((sx, sy, z - 0.255), sr, sr, 0.018, WARM_LAMP, "Lamplight", n=6)
    # Four layered pleated paper Qinling mountain ridges.
    ridge_tones = ("5d89a3", "437c8c", "2d6070", "1e4454")
    for ridge_idx in range(4):
        h_mid = 1.76 - ridge_idx * 0.26
        p.cut(
            [
                (-stage_w * 0.40, 0.21),
                (-stage_w * 0.25, h_mid + 0.22),
                (-stage_w * 0.06, h_mid - 0.16),
                (stage_w * 0.12, h_mid + 0.34),
                (stage_w * 0.29, h_mid + 0.04),
                (stage_w * 0.40, 0.21),
            ],
            z - 0.27 - 0.042 * ridge_idx,
            0.036,
            ridge_tones[ridge_idx],
            "Origami",
            CORE,
        )

    # Deep layered pleated crimson stage curtains with golden tie-back cords.
    wing_w = min(2.25, stage_w * 0.23)
    for side in (-1, 1):
        for pleat in range(8):
            cx = side * (stage_w * 0.5 - wing_w + 0.14 + pleat * (wing_w / 8))
            p.cut(
                [(cx - 0.14, 0.205), (cx + 0.14, 0.205), (cx + 0.20, 2.94), (cx - 0.20, 2.94)],
                z - 0.56 - 0.055 * (pleat % 2),
                0.092,
                "9b2824" if pleat % 2 else RED,
                "Origami",
                GOLD,
            )
        p.slab((side * (stage_w * 0.5 - wing_w * 0.48), 1.32, z - 0.65), (wing_w * 0.92, 0.085, 0.085), GOLD, "Gold")
        r.solid(side * (stage_w * 0.5 - wing_w * 0.5), z - 0.44, wing_w, 0.42, 2.92)

    canopy_tag(r.book, p, _slug(r.site.id), (0, 2.54, z - 0.38), min(4.2, stage_w * 0.52), 0.54, NAVY)

    seats_per_row = 4 if r.x >= 7.5 else 3
    seat_pitch = 0.64
    bank_w = seats_per_row * seat_pitch + 0.12
    bank_x = 1.85 + bank_w * 0.5
    front_limit = -r.z + 2.05
    stage_limit = apron_front - 1.65
    rows = max(1, min(3, int((stage_limit - front_limit) / 1.98) + 1)) if stage_limit >= front_limit else 0
    for side in (-1, 1):
        if bank_x + bank_w * 0.5 > r.x - 1.55:
            continue
        for row in range(rows):
            cz = stage_limit - row * 1.98
            r.turn(side * bank_x, cz, 180)
            r.solid(0, 0.02, bank_w, 0.56, 0.92, "Seat")
            p.beam((-bank_w * 0.46, CHAIR - 0.10, 0), (bank_w * 0.46, CHAIR - 0.10, 0), 0.055, NAVY)
            for leg in (-1, 0, 1):
                lx = leg * (bank_w * 0.42)
                p.rod((lx, 0, -0.16), (lx, CHAIR - 0.08, -0.14), 0.032, NAVY, n=6)
                p.rod((lx, 0, 0.18), (lx, CHAIR - 0.08, 0.16), 0.032, NAVY, n=6)
            for k in range(seats_per_row):
                sx = (k + 0.5 - seats_per_row * 0.5) * seat_pitch
                p.slab((sx, CHAIR - 0.025, 0), (0.52, 0.055, 0.48), TERRACOTTA, "Kraft", SAND)
                p.slab((sx, 0.74, 0.22), (0.50, 0.34, 0.055), TERRACOTTA, "Book", GOLD)
                p.slab((sx - 0.27, CHAIR + 0.12, 0.02), (0.045, 0.04, 0.42), KRAFT)
                if k == seats_per_row - 1:
                    p.slab((sx + 0.27, CHAIR + 0.12, 0.02), (0.045, 0.04, 0.42), KRAFT)
    r.turn(0, 0)


def _clinic(r: Room) -> None:
    """Campus health clinic cabinets, illuminated cross emblem, consultation desks and beds."""
    p = r.p
    z = r.z
    _tag(r, 3.52, 2.60, TEAL, 0.24)

    lane_x = max(2.38, min(3.35, r.x - 2.65))
    cab_w = min(2.58, max(1.85, (r.x - 2.1) * 0.72))

    for sign in (-1, 1):
        cx = sign * lane_x
        r.turn(cx, z - 0.31)
        r.solid(0, 0, cab_w, 0.56, 2.46)
        p.slab((0, 1.22, 0), (cab_w, 2.42, 0.54), IVORY, "Kraft", SAND)
        for drawer in range(4):
            p.slab((-cab_w * 0.24, 0.48 + drawer * 0.47, -0.28), (cab_w * 0.34, 0.39, 0.08), "8fc9c8", "Book")
            p.slab((-cab_w * 0.24, 0.48 + drawer * 0.47, -0.33), (0.20, 0.055, 0.04), SLATE_BLUE)
        for cw, ch in ((0.96, 0.27), (0.27, 0.96)):
            p.slab((cab_w * 0.20, 1.26, -0.29), (cw, ch, 0.065), TEAL)
        # Soft illuminated cabinet crown light box.
        p.slab((0, 2.30, -0.27), (cab_w * 0.84, 0.14, 0.06), WARM_LAMP, "Lamplight")

    if r.z >= 4.45:
        for sign in (-1, 1):
            cx = sign * lane_x
            bed_w = min(2.34, cab_w)
            r.turn(cx, 1.18)
            r.solid(0, 0, bed_w, 1.02, 0.74, "Table")
            p.slab((0, 0.31, 0), (bed_w - 0.04, 0.56, 0.98), TEAL, "Kraft")
            p.slab((0, 0.63, 0), (bed_w, 0.12, 1.02), IVORY, "Book", CORE)
            p.slab((-bed_w * 0.31, 0.75, 0), (0.58, 0.11, 0.80), "c1e0cf", "Book", CORE)

            desk_w = min(1.94, cab_w)
            r.table(cx, -1.42, desk_w, "screen")
            r.chair(cx, -1.42 - 0.89, 180)
    else:
        r.table(-lane_x, -0.32, min(1.92, cab_w), "screen")
        r.chair(-lane_x, -0.32 - 0.89, 180)
        bed_w = min(2.24, cab_w)
        r.turn(lane_x, -0.15)
        r.solid(0, 0, bed_w, 1.02, 0.74, "Table")
        p.slab((0, 0.31, 0), (bed_w - 0.04, 0.56, 0.98), TEAL, "Kraft")
        p.slab((0, 0.63, 0), (bed_w, 0.12, 1.02), IVORY, "Book", CORE)
        p.slab((-bed_w * 0.31, 0.75, 0), (0.56, 0.11, 0.80), "c1e0cf", "Book", CORE)
    r.turn(0, 0)


def _canteen_lanterns(r: Room) -> None:
    """Hang warm Chang'an hexagonal folded paper pendant lanterns in DiningOne and ZhongnanDining."""
    p = r.p
    r.turn(0, 0)
    for vz in (-r.z * 0.48, 0.0, r.z * 0.42):
        for k in range(6):
            a, b = tau * k / 6, tau * (k + 1) / 6
            # Outer terracotta hexagonal wooden crown + glowing warm inner Lamplight ring.
            p.beam((1.12 * cos(a), 3.14, vz + 1.12 * sin(a)), (1.12 * cos(b), 3.14, vz + 1.12 * sin(b)), 0.088, TERRACOTTA)
            p.beam((1.06 * cos(a), 3.04, vz + 1.06 * sin(a)), (1.06 * cos(b), 3.04, vz + 1.06 * sin(b)), 0.056, WARM_LAMP, "Lamplight")
            p.beam((0.92 * cos(a), 2.94, vz + 0.92 * sin(a)), (0.92 * cos(b), 2.94, vz + 0.92 * sin(b)), 0.044, GOLD, "Gold")
            if k % 2 == 0:
                p.rod((1.12 * cos(a), 3.16, vz + 1.12 * sin(a)), (1.12 * cos(a), 3.48, vz + 1.12 * sin(a)), 0.016, NAVY, n=5)
                p.rod((1.08 * cos(a), 2.98, vz + 1.08 * sin(a)), (1.08 * cos(a), 2.74, vz + 1.08 * sin(a)), 0.022, LANTERN_RED, "Origami", 5, 0.010)
        p.disc((0, 3.08, vz), 0.34, 0.10, WARM_LAMP, "Lamplight", 6)


def _studio_baffles(r: Room) -> None:
    """Add overhead acoustic paper baffles and glowing softbox ceiling strips."""
    p = r.p
    r.turn(0, 0)
    count = max(3, min(7, int(r.z * 1.4)))
    for i in range(count):
        vz = (i + 0.5 - count * 0.5) * ((2 * r.z - 1.6) / count)
        p.slab((0, 3.29, vz), (min(5.6, r.x * 1.15), 0.11, 0.08), SAND, "Kraft", SLATE_BLUE)
        if i % 2 == 1:
            p.slab((0, 3.22, vz), (min(3.4, r.x * 0.55), 0.05, 0.16), WARM_LAMP, "Lamplight")


def _lab_broadcast_gear(r: Room) -> None:
    """Tuck a folded broadcast studio camera on tripod and audio mixing desk by the rear corners."""
    p = r.p
    # Rear-left corner: folded broadcast studio camera on a 3-leg tripod (> 1.7m clear of desks).
    cam_x = -r.x + 1.55
    cam_z = r.z - 1.12
    r.turn(cam_x, cam_z, -36)
    r.solid(0, 0, 0.96, 0.96, 1.88)
    # 3 splayed tripod legs meeting a central head column.
    for leg in range(3):
        ang = leg * tau / 3 + 0.35
        p.rod((0.40 * cos(ang), 0.0, 0.40 * sin(ang)), (0.0, 1.24, 0.0), 0.026, SLATE_DARK, n=6)
        p.disc((0.40 * cos(ang), 0.02, 0.40 * sin(ang)), 0.045, 0.03, BRONZE, n=6)
    p.rod((0, 1.12, 0), (0, 1.44, 0), 0.052, NAVY, n=8)
    p.slab((0, 1.44, 0), (0.28, 0.08, 0.32), SLATE_BLUE, "Card", GOLD)
    # Broadcast camera housing, stepped lens barrel, matte box hood, tally lamp and monitor.
    p.slab((0, 1.62, 0.04), (0.34, 0.30, 0.58), SLATE_DARK, "Card", IVORY)
    p.rod((0, 1.62, -0.24), (0, 1.62, -0.52), 0.11, NAVY, "Card", 12, 0.13)
    p.slab((0, 1.62, -0.56), (0.34, 0.26, 0.14), SLATE_DARK, "Kraft", GOLD)
    p.oval((0, 1.62, -0.64), 0.10, 0.10, 0.02, CURTAIN_GLASS, "Window", n=12)
    p.slab((0, 1.82, -0.18), (0.14, 0.08, 0.09), RED, "Lamplight")
    p.slab((0.24, 1.66, 0.12), (0.05, 0.20, 0.26), CURTAIN_GLASS, "Window")

    # Rear-right corner: audio mixing desk console tucked cleanly by the rear wall.
    mix_x = r.x - 1.52
    mix_z = r.z - 0.88
    r.turn(mix_x, mix_z, 0)
    r.solid(0, 0, 1.86, 0.92, 1.38, "Table")
    p.slab((0, 0.40, 0), (1.82, 0.78, 0.84), SLATE_DARK, "Kraft", CORE)
    p.slab((0, 0.84, 0), (1.88, 0.10, 0.92), "9b5d38", "Kraft", GOLD)
    # Sloped mixing desk surface with fader tracks, EQ knobs and glowing VU meter bridge.
    p.slab((0, 0.94, 0.04), (1.58, 0.12, 0.62), SLATE_BLUE, "Card", IVORY)
    for ch in range(8):
        fx = (ch - 3.5) * 0.175
        p.slab((fx, 1.01, -0.06), (0.022, 0.02, 0.30), SLATE_DARK)
        knob_z = -0.12 + 0.06 * ((ch * 3) % 4)
        p.slab((fx, 1.03, knob_z), (0.055, 0.032, 0.045), IVORY if ch % 2 else TERRACOTTA)
        p.oval((fx, 1.015, 0.20), 0.024, 0.024, 0.02, GOLD if ch % 3 else TEAL, n=6)
    # Glowing dual VU meter bridge and flanking studio monitor speakers.
    p.slab((0, 1.14, 0.30), (1.22, 0.22, 0.14), SLATE_DARK, "Card")
    for side_vu in (-0.34, 0.34):
        p.slab((side_vu, 1.15, 0.22), (0.44, 0.12, 0.025), WARM_LAMP, "Lamplight")
    for side_sp in (-0.82, 0.82):
        p.slab((side_sp, 1.12, 0.28), (0.28, 0.38, 0.24), NAVY, "Book")
        p.oval((side_sp, 1.06, 0.15), 0.088, 0.088, 0.02, BRONZE, "Gold", n=10)
        p.oval((side_sp, 1.22, 0.15), 0.044, 0.044, 0.02, IVORY, n=8)
    r.turn(0, 0)


def _classroom_accents(r: Room) -> None:
    """Add warm ceiling cove beams and rear outer corner potted paper plants."""
    p = r.p
    r.turn(0, 0)
    for side in (-1, 1):
        p.slab((side * r.x * 0.56, 3.36, 0.0), (0.14, 0.12, r.z * 1.72), KRAFT, "Kraft", SAND)
        if r.x >= 9.2:
            r.turn(side * (r.x - 0.78), r.z - 0.78)
            r.solid(0, 0, 0.56, 0.56, 0.96, "Planter")
            p.rod((0, 0, 0), (0, 0.56, 0), 0.22, TERRACOTTA, "Kraft", 8, 0.29)
            tuft(p, (0, 0.54, 0), 0.36, CANOPY, 17 + side * 4, 7)
    r.turn(0, 0)


def _lounge_accents(r: Room) -> None:
    """Hang warm study pendants and a framed Qinling paper relief on the Dorm2 lounge wall."""
    p = r.p
    r.turn(0, 0)
    for side in (-1, 1):
        lx = side * (r.x * 0.48)
        p.rod((lx, 3.45, 0.0), (lx, 2.78, 0.0), 0.018, NAVY, n=5)
        p.rod((lx, 2.78, 0.0), (lx, 2.54, 0.0), 0.12, TERRACOTTA, "Origami", 10, 0.34)
        p.disc((lx, 2.53, 0.0), 0.28, 0.06, WARM_LAMP, "Lamplight", 10)
    # Framed paper mountain relief centered neatly under XisuDorm2 on the rear wall.
    r.turn(0, r.z - 0.14)
    p.slab((0, 1.38, 0), (2.76, 1.48, 0.12), SAND, "Kraft", GOLD)
    p.slab((0, 1.38, -0.07), (2.46, 1.22, 0.03), "356880", "Book")
    p.cut([(-1.12, 0.82), (-0.42, 1.54), (0.18, 1.18), (0.68, 1.62), (1.12, 0.82)], -0.10, 0.025, JADE_TEAL, "Origami")
    p.oval((0.62, 1.72, -0.11), 0.16, 0.16, 0.02, WARM_LAMP, "Lamplight", n=12)
    r.turn(0, 0)


def _gym_pendants(r: Room) -> None:
    """Add glowing stadium pendant lights along the XisuGym roof trusses."""
    p = r.p
    r.turn(0, 0)
    for vz in (-r.z * 0.45, 0.0, r.z * 0.45):
        for vx in (-r.x * 0.42, 0.0, r.x * 0.42):
            p.rod((vx, 5.18, vz), (vx, 4.92, vz), 0.03, SLATE_DARK, n=6)
            p.disc((vx, 4.90, vz), 0.34, 0.09, WARM_LAMP, "Lamplight", 10)


def furnish(book: Book, s: Plot, root: Part) -> None:
    """Populate a walkable XISU Chang'an room and emit its globally unique inscriptions."""
    if not s.room:
        return
    r = Room(book, s, root)
    r.mat()
    if s.room == "gallery":
        _gallery(r)
    elif s.room == "stacks":
        _stacks(r)
    elif s.room == "interp":
        _interpretation(r)
    elif s.room == "tea":
        _tea_salon(r)
    elif s.room in ("class", "studio"):
        r.classroom()
        if s.room == "studio":
            _studio_baffles(r)
            if s.id == "LabB":
                _lab_broadcast_gear(r)
        else:
            _classroom_accents(r)
        lesson(r)
    elif s.room == "stage":
        _drama_stage(r)
    elif s.room == "basket":
        r.gym()
        _gym_pendants(r)
        score_sheet(r)
    elif s.room == "canteen":
        r.canteen()
        _canteen_lanterns(r)
    elif s.room == "clinic":
        _clinic(r)
    elif s.room == "lounge":
        r.lounge()
        _lounge_accents(r)
        r.turn(0, 0)
        canopy_tag(r.book, r.p, _slug(s.id), (0, 2.45, r.z - 0.42), 3.4, 0.52, TERRACOTTA)
    else:
        raise ValueError(f"Unknown XISU room {s.room!r} at {s.id}")
