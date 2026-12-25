"""Guanzhong scholar stonework, classical porticos and origami domes for XISU Chang'an."""
from __future__ import annotations

from math import cos, pi, sin, tau

from craft import CORE, CREAM, CUT, GOLD, LEAF, NAVY, SHADOW, Book, Part, Vector, tint

IVORY = "f7efe0"
TERRACOTTA = "c65b46"
BRICK_DEEP = "9e4231"
SLATE_BLUE = "3c647e"
SAND = "eadbc0"
COLONNADE = "ded4c2"
WARM_GREY = "b7aea0"
GRANITE = "8d867c"
CURTAIN_GLASS = "3f7d91"
BRONZE = "b4834b"
ROOF_SLATE = "334759"
JADE_TEAL = "2f7d78"
OCHRE_GOLD = "d9a148"
WARM_LAMP = "ffe394"
LANTERN_RED = "d44235"
BLUSH = "f49aa8"
SLATE_DARK = "263847"


def colonnade_pier(
    book: Book,
    p: Part,
    x: float,
    z: float,
    base: float,
    top: float,
    width: float = 0.48,
    *,
    collide: bool = True,
) -> None:
    """Build a fluted square Guanzhong stone colonnade pier with plinth and abacus."""
    height = top - base
    if height <= 0.4:
        return
    foot_h = min(0.26, height * 0.12)
    neck_h = min(0.24, height * 0.11)
    shaft_lo = base + foot_h
    shaft_hi = top - neck_h
    shaft_h = max(0.08, shaft_hi - shaft_lo)

    p.slab((x, base + foot_h * 0.34, z), (width + 0.16, foot_h * 0.68, width + 0.16), GRANITE, "Kraft", CORE)
    p.slab((x, base + foot_h * 0.84, z), (width + 0.08, foot_h * 0.32, width + 0.08), SAND, "Kraft", CORE)
    p.slab((x, shaft_lo + shaft_h * 0.5, z), (width, shaft_h, width), COLONNADE, "Kraft", IVORY)
    for sign in (-1, 1):
        flute = sign * width * 0.25
        p.slab((x + flute, shaft_lo + shaft_h * 0.5, z - width * 0.5 - 0.014), (0.048, shaft_h - 0.12, 0.026), IVORY)
        p.slab((x + flute, shaft_lo + shaft_h * 0.5, z + width * 0.5 + 0.014), (0.048, shaft_h - 0.12, 0.026), IVORY)
        p.slab((x + sign * (width * 0.5 + 0.014), shaft_lo + shaft_h * 0.5, z), (0.026, shaft_h - 0.14, 0.064), IVORY)
    p.slab((x, shaft_hi + neck_h * 0.28, z), (width + 0.10, neck_h * 0.56, width + 0.10), SAND, "Card", CORE)
    p.slab((x, top - neck_h * 0.22, z), (width + 0.18, neck_h * 0.44, width + 0.18), IVORY, "Card", SLATE_BLUE)
    if collide:
        book.block((x, base, z), width + 0.12, width + 0.12, height, parent=p)


def classical_column(
    book: Book,
    p: Part,
    x: float,
    z: float,
    base: float,
    top: float,
    radius: float = 0.24,
    *,
    collide: bool = True,
) -> None:
    """Build a tapered 12-sided classical column with stepped plinth, torus rings and abacus."""
    height = top - base
    if height <= 0.8:
        return
    plinth_w = 2.45 * radius
    for at, h, w, dye in (
        (base, 0.16, plinth_w + 0.08, GRANITE),
        (base + 0.16, 0.20, plinth_w, SAND),
        (top - 0.26, 0.14, plinth_w, SAND),
        (top - 0.12, 0.12, plinth_w + 0.10, IVORY),
    ):
        p.slab((x, at + h * 0.5, z), (w, h, w), dye, "Kraft", CORE)
    p.rod((x, base + 0.36, z), (x, top - 0.26, z), radius, IVORY, "Kraft", 12, radius * 0.88)
    for ring_y in (base + 0.41, top - 0.33):
        p.disc((x, ring_y + 0.045, z), radius * 1.14, 0.09, SAND, "Kraft", 12, edge=CORE)
    if collide:
        book.block((x, base, z), plinth_w + 0.06, plinth_w + 0.06, height, parent=p)


def pediment_fronton(
    p: Part,
    y: float,
    z: float,
    w: float,
    depth: float,
    rise: float,
    *,
    roof_dye: str = ROOF_SLATE,
    tympanum_dye: str = SAND,
) -> None:
    """Fold a classical triangular pediment with dentils, recessed tympanum and raking roof."""
    half = w * 0.5
    p.slab((0, y - 0.20, z + depth * 0.5), (w + 0.22, 0.40, depth), IVORY, "Kraft", CORE)
    p.slab((0, y - 0.34, z - 0.05), (w + 0.34, 0.07, 0.15), SAND, "Card", SLATE_BLUE)
    p.cut([(-half, y), (half, y), (0.0, y + rise)], z, depth, IVORY, "Kraft", SAND)
    inset = min(0.95, half * 0.22)
    p.cut(
        [(-half + inset, y + 0.14), (half - inset, y + 0.14), (0.0, y + rise - 0.24)],
        z - 0.022,
        0.036,
        tympanum_dye,
        "Kraft",
        CORE,
    )
    # Clean stepped plaster relief inside the recessed tympanum (no bullseye targets).
    p.slab((0.0, y + 0.36, z - 0.036), (w * 0.34, 0.14, 0.032), IVORY, "Card", SAND)
    p.slab((0.0, y + 0.58, z - 0.036), (w * 0.22, 0.10, 0.032), CREAM, "Card", GOLD)
    for side in (-1, 1):
        p.panel(
            [
                (0.0, y + rise + 0.04, z - 0.20),
                (side * (half + 0.26), y - 0.05, z - 0.20),
                (side * (half + 0.26), y - 0.05, z + depth),
                (0.0, y + rise + 0.04, z + depth),
            ],
            (0, -0.14, 0),
            roof_dye,
            "Book",
            IVORY,
        )
        p.beam((0.0, y + rise - 0.16, z - 0.16), (side * (half + 0.08), y - 0.15, z - 0.16), 0.10, CREAM)
    dentils = max(6, int(w / 0.46))
    for j in range(dentils):
        dx = ((j + 0.5) / dentils - 0.5) * (w - 0.36)
        p.slab((dx, y - 0.14, z - 0.075), (0.11, 0.14, 0.13), CREAM, "Kraft", CORE)
    p.slab((0.0, y + rise + 0.16, z - 0.10), (0.34, 0.26, 0.32), IVORY, "Card", GOLD)


def stepped_cornice(
    p: Part,
    y: float,
    w: float,
    d: float,
    *,
    accent: str = SLATE_BLUE,
    overhang: float = 0.34,
) -> float:
    """Crown a block with a three-tier overhanging Guanzhong scholar cornice and dentils."""
    p.slab((0, y + 0.068, 0), (w + overhang * 0.68, 0.136, d + overhang * 0.68), SAND, "Kraft", CORE)
    p.slab((0, y + 0.18, 0), (w + overhang * 0.52, 0.095, d + overhang * 0.52), accent, "Book", SHADOW)
    p.slab((0, y + 0.285, 0), (w + overhang, 0.115, d + overhang), IVORY, "Card", SAND)
    dentils_x = max(5, round(w / 1.15))
    step_x = (w - 0.4) / dentils_x
    for side in (-1, 1):
        z_edge = side * (d * 0.5 + overhang * 0.34)
        for i in range(dentils_x):
            dx = (i + 0.5 - dentils_x * 0.5) * step_x
            p.slab((dx, y + 0.015, z_edge), (0.14, 0.085, 0.10), IVORY, "Kraft", CORE)
    dentils_z = max(3, round(d / 1.35))
    step_z = (d - 0.4) / dentils_z
    for side in (-1, 1):
        x_edge = side * (w * 0.5 + overhang * 0.34)
        for j in range(dentils_z):
            dz = (j + 0.5 - dentils_z * 0.5) * step_z
            p.slab((x_edge, y + 0.015, dz), (0.10, 0.085, 0.14), IVORY, "Kraft", CORE)
    return y + 0.34


def curtain_mullions(
    p: Part,
    x: float,
    z: float,
    width: float,
    base: float,
    top: float,
    bays: int,
    floors: int,
    *,
    frame: str = SLATE_BLUE,
) -> None:
    """Assemble a deeply recessed glazed international curtain panel facing local -Z."""
    height = top - base
    if width <= 0.4 or height <= 0.4 or bays < 1:
        return
    bay_w = width / bays
    glass_tones = ("347086", "43879c", "529cb0", "2d6276", "4b90a4")
    p.slab((x, base + height * 0.5, z + 0.065), (width + 0.18, height + 0.08, 0.095), frame, "Book", SHADOW)
    storey_h = height / max(1, floors)
    for row in range(max(1, floors)):
        y0 = base + row * storey_h
        pane_h = max(0.25, storey_h - 0.24)
        yc = y0 + 0.12 + pane_h * 0.5
        for col in range(bays):
            xc = x - width * 0.5 + (col + 0.5) * bay_w
            dye = glass_tones[(row * 3 + col * 2) % len(glass_tones)]
            pane_w = max(0.18, bay_w - 0.11)
            p.slab((xc, yc, z), (pane_w, pane_h, 0.036), dye, "Window")
            p.slab((xc, yc + pane_h * 0.18, z - 0.020), (pane_w, 0.036, 0.042), SAND)
        if row > 0:
            p.slab((x, y0, z - 0.030), (width + 0.10, 0.16, 0.095), SAND, "Kraft", CORE)
            p.slab((x, y0 - 0.06, z - 0.068), (width + 0.12, 0.045, 0.045), frame)
    for col in range(bays + 1):
        xm = x - width * 0.5 + col * bay_w
        mullion_w = 0.105 if col in (0, bays) else 0.062
        p.slab((xm, base + height * 0.5, z - 0.040), (mullion_w, height + 0.05, 0.11), IVORY, "Card", SAND)
    p.slab((x, top + 0.055, z - 0.058), (width + 0.26, 0.12, 0.18), IVORY, "Card", frame)


def arched_window_bay(
    p: Part,
    x: float,
    z: float,
    width: float,
    base: float,
    top: float,
    *,
    surround: str = IVORY,
    accent: str = TERRACOTTA,
) -> None:
    """Frame an upper-storey language-hall light with a folded polygonal voussoir arch."""
    radius = min(width * 0.46, (top - base) * 0.34)
    spring = top - radius - 0.12
    body_h = max(0.35, spring - base)
    pane_w = max(0.24, width - 0.22)

    p.slab((x, base + body_h * 0.5, z), (pane_w, body_h, 0.038), CURTAIN_GLASS, "Window")
    p.slab((x, base + body_h * 0.5, z - 0.026), (0.048, body_h, 0.050), surround)
    p.slab((x, base + body_h * 0.56, z - 0.028), (pane_w, 0.048, 0.052), SAND)
    p.slab((x, base - 0.045, z - 0.068), (width + 0.12, 0.10, 0.18), SAND, "Kraft", CORE)

    for side in (-1, 1):
        p.slab(
            (x + side * (width * 0.5 - 0.055), (base + spring) * 0.5, z - 0.040),
            (0.11, body_h + 0.06, 0.105),
            surround,
            "Kraft",
            CORE,
        )

    ring = [(x + radius * cos(k * pi / 10), spring + radius * sin(k * pi / 10)) for k in range(11)]
    p.cut([*ring, (x - radius, spring)], z + 0.004, 0.034, "4b8ca0", "Window")
    for k in (0, 5):
        seg = ring[k : k + 6]
        p.cut([*seg, (seg[-1][0], top), (seg[0][0], top)], z - 0.028, 0.076, accent, "Kraft", CORE)
    border = 0.115
    for k in range(10):
        a, b = k * pi / 10, (k + 1) * pi / 10
        p.cut(
            [
                ring[k],
                ring[k + 1],
                (x + (radius + border) * cos(b), spring + (radius + border) * sin(b)),
                (x + (radius + border) * cos(a), spring + (radius + border) * sin(a)),
            ],
            z - 0.045,
            0.048,
            surround if k % 2 else SAND,
            "Kraft",
            CORE,
        )
    # Central stone keystone crowning the voussoir arch.
    p.cut(
        [
            (x - 0.075, spring + radius - 0.03),
            (x + 0.075, spring + radius - 0.03),
            (x + 0.115, spring + radius + border + 0.07),
            (x - 0.115, spring + radius + border + 0.07),
        ],
        z - 0.072,
        0.082,
        surround,
        "Kraft",
        CORE,
    )


def hipped_cornice_roof(
    p: Part,
    x: float,
    y: float,
    z: float,
    w: float,
    d: float,
    rise: float,
    *,
    dye: str = ROOF_SLATE,
    overhang: float = 0.26,
) -> None:
    """Fold a four-facet hipped scholar roof above an overhanging ivory eave."""
    a, b = w * 0.5 + overhang, d * 0.5 + overhang
    p.slab((x, y + 0.075, z), (2 * a, 0.15, 2 * b), IVORY, "Kraft", CORE)
    p.slab((x, y + 0.175, z), (2 * a + 0.08, 0.055, 2 * b + 0.08), SAND, "Card", SLATE_BLUE)
    y_eave = y + 0.205
    mid = max(0.05, a - b)
    crest = max(0.05, b - a)
    rim = [(x + i * a, y_eave, z + j * b) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    ridge = [(x + i * mid, y_eave + rise, z + j * crest) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for j in range(4):
        p.panel(
            [rim[j - 1], rim[j], ridge[j], ridge[j - 1]],
            (0, -0.068, 0),
            tint(dye, (0.08, 0.0, 0.04, 0.11)[j]),
            "Origami",
            SHADOW,
        )
        p.beam(rim[j], ridge[j], 0.088, tint(dye, 0.22), "Kraft")
    # Standing-seam ribs along the two longer slopes for crisp silhouette rhythm.
    if mid > 0.45:
        ribs = max(3, int(mid / 0.85))
        for k in range(ribs):
            u = (k + 0.5) / ribs - 0.5
            rx = x + u * 2 * mid
            for side in (-1, 1):
                p.beam((rx, y_eave + 0.02, z + side * b), (rx, y_eave + rise + 0.02, z + side * crest), 0.032, tint(dye, 0.26))
    p.slab((x, y_eave + rise, z), (2 * mid + 0.16, 0.12, 2 * crest + 0.16), tint(dye, 0.16), "Kraft", CUT)


def gabled_cornice_roof(
    p: Part,
    x: float,
    y: float,
    z: float,
    w: float,
    d: float,
    rise: float,
    *,
    dye: str = ROOF_SLATE,
    overhang: float = 0.28,
    gable_dye: str = IVORY,
) -> None:
    """Fold a crisp pitched gabled roof with standing seams, gable vents and ridge beam."""
    a, b = w * 0.5 + overhang, d * 0.5 + overhang
    p.slab((x, y + 0.075, z), (2 * a, 0.15, 2 * b), IVORY, "Kraft", CORE)
    y_eave = y + 0.155
    for side in (-1, 1):
        p.panel(
            [
                (x - a, y_eave, z + side * b),
                (x + a, y_eave, z + side * b),
                (x + a, y_eave + rise, z),
                (x - a, y_eave + rise, z),
            ],
            (0, -0.078, 0),
            dye if side > 0 else tint(dye, 0.10),
            "Origami",
            SHADOW,
        )
        # Gable end triangles tucked inside the roof overhang.
        gx = x + side * (w * 0.5)
        p.panel(
            [(gx, y_eave, z - d * 0.5), (gx, y_eave + rise - 0.04, z), (gx, y_eave, z + d * 0.5)],
            (-side * 0.10, 0, 0),
            gable_dye,
            "Kraft",
            SAND,
        )
        p.slab((gx + side * 0.035, y_eave + rise * 0.46, z), (0.045, rise * 0.28, min(1.4, d * 0.22)), SLATE_BLUE, "Card", IVORY)
        ribs = max(4, round(w / 1.45))
        for j in range(ribs):
            rx = x - a + (j + 0.5) * (2 * a / ribs)
            p.beam((rx, y_eave + 0.025, z + side * b), (rx, y_eave + rise + 0.025, z), 0.032, tint(dye, 0.24))
    p.beam((x - a - 0.04, y_eave + rise + 0.04, z), (x + a + 0.04, y_eave + rise + 0.04, z), 0.11, tint(dye, 0.18), "Kraft")


def tang_upturned_eave(
    p: Part,
    y: float,
    w: float,
    d: float,
    rise: float,
    *,
    dye: str = ROOF_SLATE,
) -> None:
    """Fold Tang-inspired concave upturned eaves with swept corners and bold ridge."""
    segs = 6
    half_x = w * 0.5 + 0.42
    half_z = d * 0.5 + 0.42
    ridge_x = max(0.6, w * 0.34)

    def eave_pt(j: int, side: int) -> tuple[float, float, float]:
        t = abs(j / segs)
        return (j * (half_x / segs), y + 0.10 + 0.44 * (t ** 4), side * half_z)

    def ridge_pt(j: int) -> tuple[float, float, float]:
        t = abs(j / segs)
        return (j * (ridge_x / segs), y + rise + 0.14 * (t ** 6), 0.0)

    for side in (-1, 1):
        for i in range(-segs, segs):
            e0, e1 = eave_pt(i, side), eave_pt(i + 1, side)
            r0, r1 = ridge_pt(i), ridge_pt(i + 1)
            tone_a = dye if i % 2 == 0 else tint(dye, 0.09)
            tone_b = tint(dye, 0.05) if i % 2 == 0 else tint(dye, 0.13)
            p.panel([e0, e1, r1], (0, -0.09, 0), tone_a, "Origami", CORE)
            p.panel([e0, r1, r0], (0, -0.09, 0), tone_b, "Origami", CORE)
            p.beam(e0, e1, 0.11, IVORY)
            p.beam(e0, r0, 0.052, tint(dye, 0.25))
        # Swept gable end triangles closing the upturned roof ends.
        tip_e_neg = eave_pt(segs * side, -1)
        tip_e_pos = eave_pt(segs * side, 1)
        tip_r = ridge_pt(segs * side)
        p.panel([tip_r, tip_e_pos, tip_e_neg], (0, -0.09, 0), tint(dye, 0.14), "Origami", CORE)
        # Abstract geometric ridge end finials (upturned Tang roof blocks).
        p.beam(tip_r, (tip_r[0] + side * 0.42, tip_r[1] + 0.28, 0.0), 0.14, SLATE_BLUE)
        p.slab((tip_r[0] + side * 0.44, tip_r[1] + 0.32, 0.0), (0.14, 0.18, 0.18), GOLD, "Gold")
    p.slab((0, y + rise + 0.06, 0), (ridge_x * 2 + 0.24, 0.15, 0.20), tint(dye, 0.16), "Kraft", GOLD)


def lantern_finial(
    p: Part,
    x: float,
    y: float,
    z: float,
    *,
    scale: float = 1.0,
    body_dye: str = WARM_LAMP,
    frame_dye: str = SLATE_BLUE,
) -> None:
    """Place a glowing 4-sided scholar lantern post with Lamplight core and hipped cap."""
    s = scale
    p.slab((x, y + 0.06 * s, z), (0.44 * s, 0.12 * s, 0.44 * s), GRANITE, "Kraft", CORE)
    p.slab((x, y + 0.15 * s, z), (0.34 * s, 0.07 * s, 0.34 * s), IVORY, "Card", SAND)
    core_h = 0.42 * s
    cy = y + 0.185 * s + core_h * 0.5
    p.slab((x, cy, z), (0.24 * s, core_h, 0.24 * s), body_dye, "Lamplight")
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.rod(
                (x + sx * 0.135 * s, y + 0.17 * s, z + sz * 0.135 * s),
                (x + sx * 0.135 * s, y + 0.185 * s + core_h + 0.02 * s, z + sz * 0.135 * s),
                0.024 * s,
                frame_dye,
                n=6,
            )
    cap_y = y + 0.185 * s + core_h
    p.slab((x, cap_y + 0.04 * s, z), (0.42 * s, 0.08 * s, 0.42 * s), frame_dye, "Card", IVORY)
    p.rod((x, cap_y + 0.08 * s, z), (x, cap_y + 0.24 * s, z), 0.18 * s, frame_dye, "Origami", 4, 0.03 * s)
    p.disc((x, cap_y + 0.26 * s, z), 0.055 * s, 0.07 * s, GOLD, "Gold", 8)


def hanging_paper_lantern(
    p: Part,
    x: float,
    y: float,
    z: float,
    *,
    radius: float = 0.22,
    height: float = 0.32,
    dye: str = LANTERN_RED,
) -> None:
    """Suspend a folded glowing red-and-gold paper lantern hanging downward from y."""
    p.rod((x, y, z), (x, y - 0.16, z), 0.016, SLATE_DARK, n=5)
    top_y = y - 0.16
    mid_y = top_y - height * 0.5
    bot_y = top_y - height
    p.disc((x, top_y, z), radius * 0.58, 0.045, GOLD, "Gold", 8)
    p.rod((x, top_y - 0.02, z), (x, mid_y, z), radius * 0.62, dye, "Origami", 8, radius)
    p.rod((x, mid_y, z), (x, bot_y + 0.02, z), radius, dye, "Origami", 8, radius * 0.62)
    # Glowing equatorial warm band inside the paper folds.
    p.rod((x, mid_y + height * 0.18, z), (x, mid_y - height * 0.18, z), radius * 1.03, WARM_LAMP, "Lamplight", 8, radius * 1.03)
    p.disc((x, bot_y, z), radius * 0.54, 0.045, GOLD, "Gold", 8)
    p.rod((x, bot_y - 0.02, z), (x, bot_y - 0.17, z), 0.028, dye, "Origami", 6, 0.014)


def paper_flower_cluster(
    p: Part,
    x: float,
    y: float,
    z: float,
    seed: int = 0,
    *,
    scale: float = 1.0,
) -> None:
    """Fold a crisp cluster of crimson, blush and gold origami blossoms on leaf stems."""
    bloom_dyes = (LANTERN_RED, BLUSH, GOLD, "e85a6a", "ffd166")
    leaf_dyes = ("4e8a4a", "659e54", "3b7346")
    for k in range(5):
        ang = tau * k / 5.0 + seed * 0.47
        reach = 0.24 * scale * (0.75 + 0.35 * ((k + seed) % 2))
        tip = Vector((x + cos(ang) * reach, y + 0.16 * scale, z + sin(ang) * reach))
        side = Vector((-sin(ang), 0.0, cos(ang))) * (0.065 * scale)
        p.blade((x, y, z), tip, side, Vector((0.0, 0.07 * scale, 0.0)), leaf_dyes[(k + seed) % 3], "Leaf")
    for b in range(3):
        ang = tau * b / 3.0 + seed * 0.83
        off = 0.13 * scale if b > 0 else 0.02 * scale
        stem_h = (0.28 + 0.09 * ((b + seed) % 2)) * scale
        bx = x + cos(ang) * off
        bz = z + sin(ang) * off
        by = y + stem_h
        p.rod((x + cos(ang) * off * 0.35, y, z + sin(ang) * off * 0.35), (bx, by, bz), 0.015 * scale, LEAF, "Leaf", 5)
        petal_dye = bloom_dyes[(seed + b) % len(bloom_dyes)]
        petal_r = (0.115 + 0.02 * (b % 2)) * scale
        for pet in range(5):
            pa = tau * pet / 5.0 + b * 0.4
            pt = Vector((bx + cos(pa) * petal_r, by + 0.035 * scale, bz + sin(pa) * petal_r))
            pw = Vector((-sin(pa), 0.0, cos(pa))) * (0.048 * scale)
            p.blade((bx, by, bz), pt, pw, Vector((0.0, 0.032 * scale, 0.0)), petal_dye, "Origami")
        p.disc((bx, by + 0.032 * scale, bz), 0.036 * scale, 0.025 * scale, GOLD, "Gold", 6)


def rice_cooker_dome(
    p: Part,
    y: float,
    rx: float,
    rz: float,
    *,
    drum_h: float = 1.65,
    dome_h: float = 4.35,
) -> None:
    """Fold XISU Chang'an's iconic rounded cream-and-silver 'rice cooker' Library shell."""
    n = 24
    # Stepped elliptical plinth collar grounding the shell smoothly on the library podium.
    # Remember craft.py disc(center, r, thick) places top at center.y and extrudes down by thick.
    p.disc((0, y + 0.28, 0), rx + 1.18, 0.28, IVORY, "Kraft", n, depth=rz + 1.18, edge="ded8ca")
    p.disc((0, y + 0.42, 0), rx + 0.72, 0.14, "e5e0d4", "Card", n, depth=rz + 0.72, edge="c9c3b6")
    p.disc((0, y + 0.50, 0), rx + 0.36, 0.08, SLATE_BLUE, "Book", n, depth=rz + 0.36, edge=SLATE_DARK)
    drum_y = y + 0.50

    # Full-height recessed curved glass clerestory drum wrapped in ivory stone vertical ribs.
    # No frame color on edge= so the vertical glazing stays crisp and reflective behind mullions.
    p.disc((0, drum_y + drum_h, 0), rx - 0.08, drum_h, "3c7c92", "Window", n, depth=rz - 0.08)
    # Slim recessed warm clerestory transom light band tucked cleanly under the dome collar.
    p.disc((0, drum_y + drum_h - 0.01, 0), rx - 0.055, 0.14, "f5dfa2", "Lamplight", n, depth=rz - 0.055)
    # Slim horizontal champagne-silver spandrel ring splitting the drum clerestory height.
    p.disc((0, drum_y + drum_h * 0.52, 0), rx + 0.02, 0.075, "e2ddd0", "Card", n, depth=rz + 0.02, edge="c7c1b3")
    for k in range(n):
        ang = tau * k / n
        mx = (rx + 0.07) * cos(ang)
        mz = (rz + 0.07) * sin(ang)
        p.rod((mx, drum_y - 0.04, mz), (mx, drum_y + drum_h + 0.08, mz), 0.125, IVORY, "Kraft", 6)
    # Horizontal brushed champagne-silver cornice collar separating the drum and rounded dome lid.
    p.disc((0, drum_y + drum_h + 0.28, 0), rx + 0.56, 0.28, "ece8df", "Card", n, depth=rz + 0.56, edge="ccc6b8")
    p.disc((0, drum_y + drum_h + 0.39, 0), rx + 0.26, 0.11, "d9d4c8", "Card", n, depth=rz + 0.26, edge="b5afa1")
    p.disc((0, drum_y + drum_h + 0.45, 0), rx + 0.12, 0.06, SLATE_BLUE, "Book", n, depth=rz + 0.12, edge=SLATE_DARK)

    # Smooth rounded cream/champagne-silver segmented dome shell with a wide circular skylight oculus.
    dome_y = drum_y + drum_h + 0.44
    rings = 8
    shell_tones = ("f0ede5", "e6e2d8", "f4f1ea", "dedad0")

    def pt(i: int, j: int, extra: float = 0.0) -> tuple[float, float, float]:
        a = tau * i / n
        # Full sculptural lid profile curving smoothly up to an oculus plateau.
        phi = (pi * 0.45) * (j / rings)
        scale_r = cos(phi) ** 0.68
        lift_y = sin(phi) ** 0.86
        x_p = (rx + 0.16 + extra) * scale_r * cos(a)
        z_p = (rz + 0.16 + extra) * scale_r * sin(a)
        return (x_p, dome_y + (dome_h + extra * 0.5) * lift_y, z_p)

    for i in range(n):
        for j in range(rings):
            # Continuous recessed glazed skylight collar band near the upper dome rim.
            is_band = j == rings - 1
            dye = "4d90a6" if is_band else shell_tones[(i + j) % len(shell_tones)]
            stock = "Window" if is_band else "Origami"
            quad = [pt(i, j), pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1)]
            p.panel(quad, (0, -0.07, 0), dye, stock, CORE)
        if i % 2 == 0:
            p.stroke([pt(i, j, 0.032) for j in range(rings + 1)], 0.052, "cbc5b8", "Card")
    for j in (2, 4, 6):
        p.stroke([pt(i, j, 0.038) for i in range(n + 1)], 0.052, "c2bcb0", "Card")

    # Iconic flat circular skylight oculus cap with radial champagne-silver mullions.
    top_scale = cos(pi * 0.45) ** 0.68
    top_rx = (rx + 0.16) * top_scale
    top_rz = (rz + 0.16) * top_scale
    top_y = dome_y + dome_h * (sin(pi * 0.45) ** 0.86)
    p.disc((0, top_y + 0.09, 0), top_rx + 0.18, 0.22, "ece8df", "Kraft", n, depth=top_rz + 0.18, edge="c9c2b4")
    p.disc((0, top_y + 0.21, 0), top_rx * 0.90, 0.08, "f6e1ad", "Lamplight", n, depth=top_rz * 0.90)
    p.disc((0, top_y + 0.24, 0), top_rx * 0.92, 0.06, "549bb2", "Cellophane", n, depth=top_rz * 0.92)
    # 12 crisp radial skylight mullions joining the outer curb to an inner hub ring.
    hub_rx, hub_rz = top_rx * 0.26, top_rz * 0.26
    for k in range(12):
        ang = tau * k / 12
        p.beam(
            (hub_rx * cos(ang), top_y + 0.285, hub_rz * sin(ang)),
            (top_rx * 0.94 * cos(ang), top_y + 0.285, top_rz * 0.94 * sin(ang)),
            0.068,
            IVORY,
            "Card",
        )
    p.ring((0, top_y + 0.30, 0), top_rx * 0.58, 0.09, 0.045, "e6e1d6", "Card", n, ratio=top_rz / top_rx)
    p.disc((0, top_y + 0.295, 0), hub_rx, 0.06, "e8e3d8", "Card", 16, depth=hub_rz, edge="b8b2a5")
    p.disc((0, top_y + 0.335, 0), hub_rx * 0.55, 0.04, WARM_LAMP, "Lamplight", 16, depth=hub_rz * 0.55)


def admin_modern_crown(p: Part, y: float, w: float, d: float) -> None:
    """Restrained modern-classic skylight lantern & clock frieze for Chang'an Admin."""
    cw = min(w * 0.46, 10.6)
    cd = min(d * 0.56, 6.8)
    p.slab((0, y + 0.14, 0), (cw + 0.52, 0.28, cd + 0.52), SAND, "Kraft", CORE)
    p.slab((0, y + 0.86, 0), (cw, 1.18, cd), IVORY, "Kraft", SAND)
    # Clean horizontal glazed clerestory band wrapping all four faces (no frame edge on glass).
    for sign in (-1, 1):
        p.slab((0, y + 0.90, sign * (cd * 0.5 + 0.03)), (cw - 0.8, 0.62, 0.06), "3d788e", "Window")
        p.slab((sign * (cw * 0.5 + 0.03), y + 0.90, 0), (0.06, 0.62, cd - 0.8), "3d788e", "Window")
        for k in range(-3, 4):
            p.slab((k * (cw * 0.12), y + 0.90, sign * (cd * 0.5 + 0.06)), (0.08, 0.68, 0.06), IVORY, "Card")
    p.slab((0, y + 1.54, 0), (cw + 0.72, 0.18, cd + 0.72), SLATE_BLUE, "Book", CORE)
    p.slab((0, y + 1.72, 0), (cw + 0.92, 0.18, cd + 0.92), IVORY, "Card", SAND)
    # Gently pitched hipped glazed skylight lantern crowning the Admin pavilion (no church spire).
    p.slab((0, y + 1.84, 0), (cw - 0.24, 0.08, cd - 0.24), SLATE_BLUE, "Book", CORE)
    p.slab((0, y + 1.91, 0), (cw - 0.96, 0.06, cd - 0.96), "f6e3b4", "Lamplight")
    sx, sz = (cw - 0.72) * 0.5, (cd - 0.72) * 0.5
    ridge_x = max(0.8, sx - sz)
    rim = [(-sx, y + 1.90, -sz), (sx, y + 1.90, -sz), (sx, y + 1.90, sz), (-sx, y + 1.90, sz)]
    crest = [(-ridge_x, y + 2.52, 0.0), (ridge_x, y + 2.52, 0.0), (ridge_x, y + 2.52, 0.0), (-ridge_x, y + 2.52, 0.0)]
    for j in range(4):
        p.panel([rim[j - 1], rim[j], crest[j], crest[j - 1]], (0, -0.045, 0), "6ab4c4", "Cellophane")
        p.beam(rim[j], crest[j], 0.075, "d2cbbd", "Card")
    for k in range(-2, 3):
        rx = k * (ridge_x * 0.48)
        for sz_sign in (-1, 1):
            p.beam((rx, y + 1.92, sz_sign * sz), (rx, y + 2.52, 0.0), 0.052, "e3ded3", "Card")
    p.beam((-ridge_x, y + 2.54, 0.0), (ridge_x, y + 2.54, 0.0), 0.09, BRONZE, "Card")
    # Subtle central clock medallion set cleanly above the portico pediment frieze.
    p.slab((0, y + 0.98, -cd * 0.5 - 0.05), (1.16, 1.16, 0.09), IVORY, "Card", SAND)
    p.oval((0, y + 0.98, -cd * 0.5 - 0.095), 0.44, 0.44, 0.06, GOLD, "Gold", n=20, edge=SLATE_BLUE)
    p.oval((0, y + 0.98, -cd * 0.5 - 0.135), 0.35, 0.35, 0.036, CREAM, "Card", n=18)
    p.slab((0, y + 1.07, -cd * 0.5 - 0.16), (0.035, 0.19, 0.02), NAVY)
    p.slab((0.085, y + 0.98, -cd * 0.5 - 0.16), (0.16, 0.035, 0.02), NAVY)


def origami_dome_lantern(
    p: Part,
    y: float,
    radius: float,
    *,
    drum_h: float = 1.25,
    dome_h: float = 3.15,
    base_w: float = 11.4,
    base_d: float = 8.8,
) -> None:
    """Build a soaring faceted origami glass-and-slate dome over a glowing clerestory ring."""
    # Stepped rectangular terrace base grounding the dome on the Library roof.
    p.slab((0, y + 0.16, 0), (base_w, 0.32, base_d), IVORY, "Kraft", SAND)
    p.slab((0, y + 0.37, 0), (base_w - 0.46, 0.11, base_d - 0.46), SLATE_BLUE, "Book", CORE)
    drum_base = y + 0.425

    n = 12
    p.disc((0, drum_base + 0.10, 0), radius + 0.36, 0.20, SAND, "Kraft", n, edge=CORE)
    # Illuminated clerestory ring with glowing Lamplight backing and ivory mullions.
    p.rod((0, drum_base + 0.12, 0), (0, drum_base + drum_h, 0), radius - 0.18, WARM_LAMP, "Lamplight", n)
    p.rod((0, drum_base + 0.12, 0), (0, drum_base + drum_h, 0), radius + 0.02, "76b8c7", "Cellophane", n)
    for i in range(n):
        ang = tau * i / n
        mx = (radius + 0.08) * cos(ang)
        mz = (radius + 0.08) * sin(ang)
        p.rod((mx, drum_base + 0.10, mz), (mx, drum_base + drum_h + 0.08, mz), 0.10, IVORY, "Card", 6)
        p.rod((mx, drum_base + 0.12, mz), (mx, drum_base + drum_h + 0.06, mz), 0.045, GOLD, "Gold", 6)
    p.disc((0, drum_base + drum_h + 0.10, 0), radius + 0.28, 0.18, IVORY, "Card", n, edge=SLATE_BLUE)

    # Faceted origami vaulted dome with alternating glazed and slate gores + brass ribs.
    dome_y = drum_base + drum_h + 0.18
    rings = 5

    def pt(i: int, j: int, extra: float = 0.0) -> tuple[float, float, float]:
        a = tau * i / n
        phi = (pi * 0.5) * (j / rings)
        r = (radius + extra) * cos(phi)
        return (r * cos(a), dome_y + (dome_h + extra * 0.7) * sin(phi), r * sin(a))

    glass_tones = ("3c889e", "4ea1b3", "2f7388", "5cb3bf")
    for i in range(n):
        for j in range(rings):
            is_glass = (i % 2 == 0) or (j == 0)
            dye = glass_tones[(i // 2 + j) % len(glass_tones)] if is_glass else (ROOF_SLATE if j % 2 else SLATE_BLUE)
            stock = "Window" if is_glass else "Origami"
            quad = [pt(i, j), pt(i + 1, j), pt(i + 1, j + 1)]
            if j < rings - 1:
                quad.append(pt(i, j + 1))
            p.panel(quad, (0, -0.06, 0), dye, stock, CORE)
        # Exposed brass structural meridian rib on every facet crease.
        p.stroke([pt(i, j, 0.05) for j in range(rings + 1)], 0.078, GOLD, "Gold")
    for j in (1, 3):
        p.stroke([pt(i, j, 0.045) for i in range(n + 1)], 0.055, IVORY, "Card")

    # Crowning octagonal cupola lantern with glowing Lamplight core and golden finial.
    cup_y = dome_y + dome_h - 0.12
    p.disc((0, cup_y + 0.08, 0), 0.96, 0.16, IVORY, "Kraft", 8, edge=GOLD)
    p.rod((0, cup_y + 0.14, 0), (0, cup_y + 0.86, 0), 0.66, WARM_LAMP, "Lamplight", 8)
    for k in range(8):
        ang = tau * k / 8
        p.rod((0.76 * cos(ang), cup_y + 0.12, 0.76 * sin(ang)), (0.76 * cos(ang), cup_y + 0.88, 0.76 * sin(ang)), 0.055, SLATE_BLUE, n=6)
    p.disc((0, cup_y + 0.92, 0), 1.02, 0.12, SLATE_BLUE, "Card", 8, edge=GOLD)
    p.rod((0, cup_y + 0.96, 0), (0, cup_y + 1.82, 0), 0.88, ROOF_SLATE, "Origami", 8, 0.04)
    p.rod((0, cup_y + 1.80, 0), (0, cup_y + 2.48, 0), 0.06, GOLD, "Gold", 8, 0.015)
    p.disc((0, cup_y + 2.02, 0), 0.15, 0.15, GOLD, "Gold", 10)


def clock_belfry_tower(p: Part, y: float, z_center: float = 0.0, width: float = 3.8) -> None:
    """Build a soaring 9m+ clock and belfry spire with 4 illuminated dials and brass bell."""
    # Stepped pedestal collar anchoring tower onto the attic.
    p.slab((0, y + 0.24, z_center), (width + 0.86, 0.48, width + 0.86), SAND, "Kraft", CORE)
    p.slab((0, y + 0.56, z_center), (width + 0.46, 0.18, width + 0.46), IVORY, "Card", SLATE_BLUE)

    # Brick-and-ivory square clock shaft (+3.6m).
    shaft_base = y + 0.65
    shaft_h = 3.65
    shaft_top = shaft_base + shaft_h
    p.slab((0, shaft_base + shaft_h * 0.5, z_center), (width, shaft_h, width), TERRACOTTA, "Kraft", BRICK_DEEP)
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.slab(
                (sx * (width * 0.5 - 0.16), shaft_base + shaft_h * 0.5, z_center + sz * (width * 0.5 - 0.16)),
                (0.42, shaft_h + 0.04, 0.42),
                IVORY,
                "Kraft",
                SAND,
            )
    # 4-face illuminated golden clock dials facing all 4 cardinal directions.
    dial_y = shaft_base + shaft_h * 0.56
    for yaw in (0, 90, 180, 270):
        p.local((0, 0, z_center), (0, yaw, 0))
        face_z = -width * 0.5 - 0.04
        p.slab((0, shaft_base + 0.42, face_z - 0.02), (width * 0.64, 0.16, 0.12), SAND, "Kraft", CORE)
        p.oval((0, dial_y, face_z), 0.96, 0.96, 0.11, BRONZE, "Kraft", n=24, edge=GOLD)
        p.oval((0, dial_y, face_z - 0.045), 0.82, 0.82, 0.045, WARM_LAMP, "Lamplight", n=24)
        for mark in range(12):
            ang = mark * tau / 12
            r_dot = 0.044 if mark % 3 == 0 else 0.028
            p.oval((0.68 * cos(ang), dial_y + 0.68 * sin(ang), face_z - 0.072), r_dot, r_dot, 0.022, NAVY, n=6)
        p.beam((0, dial_y, face_z - 0.095), (0.34, dial_y + 0.42, face_z - 0.095), 0.052, NAVY)
        p.beam((0, dial_y, face_z - 0.095), (-0.28, dial_y + 0.18, face_z - 0.095), 0.062, BRICK_DEEP)
        p.oval((0, dial_y, face_z - 0.115), 0.075, 0.075, 0.045, GOLD, "Gold", n=8)
    p.local()

    # Overhanging belfry cornice deck.
    p.slab((0, shaft_top + 0.12, z_center), (width + 0.64, 0.24, width + 0.64), IVORY, "Card", SLATE_BLUE)
    p.slab((0, shaft_top + 0.30, z_center), (width + 0.24, 0.12, width + 0.24), SAND, "Kraft", CORE)

    # Open arched belfry chamber (+2.45m) with hanging folded brass bell.
    bel_base = shaft_top + 0.36
    bel_h = 2.45
    bel_top = bel_base + bel_h
    pier_off = width * 0.5 - 0.34
    for sx in (-1, 1):
        for sz in (-1, 1):
            px, pz = sx * pier_off, z_center + sz * pier_off
            p.slab((px, bel_base + bel_h * 0.5, pz), (0.62, bel_h, 0.62), IVORY, "Kraft", SAND)
            p.slab((px, bel_base + 0.14, pz), (0.74, 0.28, 0.74), SAND, "Kraft", CORE)
            p.slab((px, bel_top - 0.14, pz), (0.74, 0.28, 0.74), SAND, "Card", SLATE_BLUE)
    # 4 open voussoir arches framing the belfry openings.
    span = max(1.4, width - 1.32)
    for yaw in (0, 90, 180, 270):
        p.local((0, 0, z_center), (0, yaw, 0))
        arch_z = -width * 0.5 + 0.08
        radius = span * 0.5
        spring = bel_top - radius - 0.20
        ring = [(radius * cos(k * pi / 10), spring + radius * sin(k * pi / 10)) for k in range(11)]
        for k in (0, 5):
            seg = ring[k : k + 6]
            p.cut([*seg, (seg[-1][0], bel_top), (seg[0][0], bel_top)], arch_z, 0.42, SAND, "Kraft", CORE)
        for k in range(10):
            a, b = k * pi / 10, (k + 1) * pi / 10
            p.cut(
                [
                    ring[k],
                    ring[k + 1],
                    ((radius + 0.13) * cos(b), spring + (radius + 0.13) * sin(b)),
                    ((radius + 0.13) * cos(a), spring + (radius + 0.13) * sin(a)),
                ],
                arch_z - 0.03,
                0.06,
                IVORY if k % 2 else TERRACOTTA,
                "Card",
                CORE,
            )
        # Low belfry balustrade rail across the bottom of each open arch.
        p.slab((0, bel_base + 0.24, arch_z + 0.16), (span, 0.48, 0.14), SAND, "Kraft", IVORY)
    p.local()

    # Hanging folded brass bell suspended from a dark yoke beam inside the belfry.
    p.beam((-pier_off, bel_top - 0.22, z_center), (pier_off, bel_top - 0.22, z_center), 0.16, SLATE_DARK)
    p.rod((0, bel_base + 0.72, z_center), (0, bel_top - 0.22, z_center), 0.085, SLATE_DARK, n=8)
    p.rod((0, bel_base + 0.92, z_center), (0, bel_base + 1.88, z_center), 0.66, "c9923e", "Gold", 14, 0.34)
    p.disc((0, bel_base + 0.96, z_center), 0.78, 0.14, GOLD, "Gold", 14)
    p.disc((0, bel_base + 0.74, z_center), 0.16, 0.18, BRONZE, "Gold", 8)
    # Soft warm uplight glow inside the open belfry chamber.
    p.disc((0, bel_base + 0.06, z_center), 0.52, 0.06, WARM_LAMP, "Lamplight", 12)

    # Upper cornice + stepped slate pyramid spire + golden finial (+3.5m).
    p.slab((0, bel_top + 0.12, z_center), (width + 0.56, 0.24, width + 0.56), IVORY, "Card", SLATE_BLUE)
    spire_base = bel_top + 0.24
    spire_h = 2.45
    half = width * 0.5 + 0.18
    rim = [(i * half, spire_base, z_center + j * half) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    apex = (0.0, spire_base + spire_h, z_center)
    for j in range(4):
        p.panel([rim[j - 1], rim[j], apex], (0, -0.09, 0), tint(ROOF_SLATE, (0.08, 0.0, 0.05, 0.12)[j]), "Origami", SLATE_DARK)
        p.beam(rim[j], apex, 0.11, SLATE_BLUE, "Kraft")
    # Stepped mid-spire collar band.
    p.slab((0, spire_base + spire_h * 0.45, z_center), (half * 1.18, 0.12, half * 1.18), GOLD, "Gold")
    p.rod((0, spire_base + spire_h - 0.04, z_center), (0, spire_base + spire_h + 1.05, z_center), 0.09, GOLD, "Gold", 8, 0.02)
    p.disc((0, spire_base + spire_h + 0.42, z_center), 0.18, 0.20, GOLD, "Gold", 10)


def barrel_vault_truss(
    p: Part,
    y: float,
    w: float,
    d: float,
    rise: float = 2.65,
    *,
    rib_count: int = 9,
) -> None:
    """Fold an arched barrel-vault stadium roof with exposed white paper ribs and teal skylights."""
    half_x = w * 0.5 + 0.28
    half_z = d * 0.5 + 0.28
    segs = 10
    p.slab((0, y + 0.10, 0), (w + 0.64, 0.20, d + 0.64), IVORY, "Card", SLATE_BLUE)
    y0 = y + 0.20

    def arch_pt(x_pos: float, k: int, extra_r: float = 0.0) -> tuple[float, float, float]:
        t = (k / segs) * 2.0 - 1.0  # -1 .. +1 across Z
        angle = t * (pi * 0.44)
        zz = t * half_z
        yy = y0 + (rise + extra_r) * cos(angle)
        return (x_pos, yy, zz)

    # Vault roof shell alternating slate-blue ribs and translucent blue-teal Cellophane skylight bands.
    bays = max(6, rib_count - 1)
    dx = (2.0 * half_x) / bays
    for b in range(bays):
        x0 = -half_x + b * dx
        x1 = x0 + dx
        skylight_bay = (b % 2 == 1)
        for k in range(segs):
            p00, p01 = arch_pt(x0, k), arch_pt(x0, k + 1)
            p10, p11 = arch_pt(x1, k), arch_pt(x1, k + 1)
            is_clere = skylight_bay and (2 <= k <= segs - 3)
            dye = "6ec1ce" if is_clere else (SLATE_BLUE if (b + k) % 2 == 0 else ROOF_SLATE)
            stock = "Cellophane" if is_clere else "Origami"
            p.panel([p00, p10, p11, p01], (0, -0.07, 0), dye, stock, CORE)

    # Exposed external white paper arch truss ribs spanning across the barrel vault.
    for r_idx in range(bays + 1):
        rx = -half_x + r_idx * dx
        outer_pts = [arch_pt(rx, k, 0.34) for k in range(segs + 1)]
        inner_pts = [arch_pt(rx, k, 0.05) for k in range(segs + 1)]
        p.stroke(outer_pts, 0.14, IVORY, "Card")
        p.stroke(inner_pts, 0.10, SAND, "Kraft")
        for k in range(segs):
            p.beam(inner_pts[k], outer_pts[k], 0.07, IVORY)
            p.beam(inner_pts[k], outer_pts[k + 1], 0.055, SLATE_BLUE)
        p.beam(inner_pts[-1], outer_pts[-1], 0.07, IVORY)

    # Longitudinal ridge purlins tying the external arch ribs together.
    for k in (2, 5, 8):
        p.beam(arch_pt(-half_x, k, 0.34), arch_pt(half_x, k, 0.34), 0.09, IVORY)

    # Crisp terracotta ribbed gable ends closing East and West ends of the vault.
    for side in (-1, 1):
        gx = side * (w * 0.5 + 0.08)
        arc_pts = [arch_pt(gx, k, 0.0) for k in range(segs + 1)]
        for k in range(segs):
            p.panel(
                [(gx, y0, arc_pts[k][2]), (gx, y0, arc_pts[k + 1][2]), arc_pts[k + 1], arc_pts[k]],
                (-side * 0.12, 0, 0),
                TERRACOTTA if k % 2 == 0 else tint(TERRACOTTA, 0.12),
                "Torn",
                BRICK_DEEP,
            )
            if 2 <= k <= segs - 3:
                mid_z = (arc_pts[k][2] + arc_pts[k + 1][2]) * 0.5
                rib_h = min(arc_pts[k][1], arc_pts[k + 1][1]) - y0 - 0.22
                if rib_h > 0.3:
                    p.slab((gx + side * 0.06, y0 + 0.12 + rib_h * 0.5, mid_z), (0.06, rib_h, 0.14), IVORY, "Card")


def stair_tower_pavilion(
    p: Part,
    x: float,
    y: float,
    z: float,
    w: float = 3.2,
    d: float = 3.0,
    h: float = 1.95,
    *,
    wall_dye: str = IVORY,
    roof_dye: str = ROOF_SLATE,
) -> None:
    """Crown an academic wing corner with an illuminated stair-tower lantern pavilion."""
    p.slab((x, y + h * 0.5, z), (w, h, d), wall_dye, "Kraft", SAND)
    # Upper clerestory ribbon glowing softly under the pavilion eave (no frame edge on Cellophane).
    clere_y = y + h - 0.44
    p.slab((x, clere_y, z), (w + 0.05, 0.46, d + 0.05), "76b8c7", "Cellophane")
    p.slab((x, clere_y, z), (w - 0.16, 0.28, d - 0.16), WARM_LAMP, "Lamplight")
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.slab((x + sx * (w * 0.5 - 0.06), y + h * 0.5, z + sz * (d * 0.5 - 0.06)), (0.22, h + 0.04, 0.22), SAND, "Card", CORE)
    hipped_cornice_roof(p, x, y + h, z, w + 0.10, d + 0.10, 0.62, dye=roof_dye, overhang=0.22)


def skylight_lantern(
    p: Part,
    y: float,
    w: float,
    d: float,
    *,
    glass: str = "5ca4b8",
) -> None:
    """Build a glowing stepped clerestory skylight lantern for hall and canteen roofs."""
    p.slab((0, y + 0.14, 0), (w + 0.44, 0.28, d + 0.44), IVORY, "Kraft", SAND)
    p.slab((0, y + 0.32, 0), (w + 0.22, 0.09, d + 0.22), SLATE_BLUE, "Book", CORE)
    clerestory_h = 0.86
    yc = y + 0.365 + clerestory_h * 0.5
    p.slab((0, yc, 0), (w - 0.30, clerestory_h - 0.14, d - 0.30), WARM_LAMP, "Lamplight")
    p.slab((0, yc, 0), (w - 0.12, clerestory_h, d - 0.12), glass, "Cellophane")

    for sign in (-1, 1):
        zf = sign * (d * 0.5 - 0.04)
        count_x = max(3, round(w / 1.15))
        for i in range(count_x + 1):
            xm = (i / count_x - 0.5) * (w - 0.14)
            p.slab((xm, yc, zf), (0.075, clerestory_h + 0.04, 0.095), IVORY, "Card", SAND)
        xf = sign * (w * 0.5 - 0.04)
        count_z = max(2, round(d / 1.15))
        for j in range(count_z + 1):
            zm = (j / count_z - 0.5) * (d - 0.14)
            p.slab((xf, yc, zm), (0.095, clerestory_h + 0.04, 0.075), IVORY, "Card", SAND)

    hipped_cornice_roof(p, 0, y + 0.365 + clerestory_h, 0, w + 0.12, d + 0.12, 0.78, dye=SLATE_BLUE, overhang=0.24)


def clock_crown(p: Part, y: float, z_front: float, span: float = 3.6) -> None:
    """Keep compatibility wrapper routing to the full 4-face clock and belfry tower."""
    clock_belfry_tower(p, y, z_front + 1.25, min(3.8, max(3.2, span)))
