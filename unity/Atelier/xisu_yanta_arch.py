"""Historic 1952 red-brick, limestone, Tang-eave and ironwork joinery for XISU Yanta."""
from __future__ import annotations

from math import cos, pi, sin, tau

from craft import CORE, CREAM, CUT, GOLD, KRAFT, NAVY, SHADOW, Book, Part, tint

BRICK = "b84b39"
BRICK_WARM = "c75c47"
BRICK_DEEP = "963b2d"
PLASTER = "f4e9d3"
OCHRE = "dcc49b"
STONE = "cfc1a9"
SLATE = "36575f"
SLATE_LIGHT = "466b71"
IRON = "23394d"
TIMBER = "7b452f"
VERMILION = "b8352a"
GLASS = "386c7e"
WARM_GLOW = "ffe69c"
GOLD_TRIM = "d9ab4c"


def fluted_column(
    book: Book,
    p: Part,
    x: float,
    z: float,
    base: float,
    top: float,
    radius: float = 0.34,
    *,
    collide: bool = True,
) -> None:
    """Fold a classical fluted limestone column with stepped plinth, necking rings and abacus."""
    height = top - base
    if height <= 0.55:
        return
    width = 2.68 * radius
    foot_h = min(0.18, height * 0.08)
    plinth_h = min(0.22, height * 0.09)
    cap_h = min(0.16, height * 0.07)
    abacus_h = min(0.12, height * 0.06)
    shaft_lo = base + foot_h + plinth_h
    shaft_hi = top - cap_h - abacus_h
    shaft_h = max(0.12, shaft_hi - shaft_lo)

    p.slab((x, base + foot_h * 0.5, z), (width + 0.08, foot_h, width + 0.08), STONE, "Kraft", CORE)
    p.slab((x, base + foot_h + plinth_h * 0.5, z), (width * 0.90, plinth_h, width * 0.90), OCHRE, "Kraft", CORE)
    p.rod((x, shaft_lo, z), (x, shaft_hi, z), radius, PLASTER, "Kraft", 12, radius * 0.88)
    for k in range(6):
        ang = k * tau / 6
        fx = x + cos(ang) * radius * 0.94
        fz = z + sin(ang) * radius * 0.94
        p.beam((fx, shaft_lo + 0.08, fz), (fx, shaft_hi - 0.08, fz), 0.028, OCHRE)
    for ring_y, ring_r in ((shaft_lo + 0.05, radius * 1.12), (shaft_hi - 0.06, radius * 1.04)):
        p.disc((x, ring_y, z), ring_r, 0.085, OCHRE, "Kraft", 12, edge=CORE)
    p.slab((x, shaft_hi + cap_h * 0.5, z), (width * 0.96, cap_h, width * 0.96), PLASTER, "Card", CORE)
    p.slab((x, top - abacus_h * 0.5, z), (width + 0.12, abacus_h, width + 0.12), OCHRE, "Card", STONE)
    if collide:
        book.block((x, base, z), width + 0.08, width + 0.08, height, parent=p)


def fronton(
    p: Part,
    y: float,
    z: float,
    w: float,
    depth: float,
    h: float,
    *,
    roof_dye: str = SLATE,
    tympanum_dye: str = OCHRE,
) -> None:
    """Fold a classical triangular pediment with dentils, plaster tympanum and slate cornice."""
    half = w * 0.5
    p.slab((0, y - 0.18, z + depth * 0.5), (w + 0.14, 0.36, depth), PLASTER, "Kraft", CORE)
    p.slab((0, y - 0.30, z - 0.045), (w + 0.24, 0.068, 0.13), OCHRE, "Card", CORE)
    p.cut([(-half, y), (half, y), (0, y + h)], z, depth, PLASTER, "Kraft", OCHRE)
    inset_x = min(half * 0.24, 0.88)
    inset_y = min(h * 0.22, 0.26)
    p.cut(
        [(-half + inset_x, y + 0.12), (half - inset_x, y + 0.12), (0, y + h - inset_y)],
        z - 0.022,
        0.032,
        tympanum_dye,
        "Kraft",
        CORE,
    )
    # Clean architectural diamond stone relief (no red-white bullseye target ring).
    med_r = min(0.36, h * 0.22)
    med_y = y + h * 0.40
    p.cut(
        [(0, med_y + med_r), (med_r * 1.15, med_y), (0, med_y - med_r), (-med_r * 1.15, med_y)],
        z - 0.042,
        0.028,
        PLASTER,
        "Card",
        OCHRE,
    )
    p.slab((-half * 0.42, med_y - 0.04, z - 0.036), (half * 0.28, 0.075, 0.024), PLASTER, "Card")
    p.slab((half * 0.42, med_y - 0.04, z - 0.036), (half * 0.28, 0.075, 0.024), PLASTER, "Card")

    for side in (-1, 1):
        p.panel(
            [
                (0, y + h + 0.02, z - 0.20),
                (side * (half + 0.24), y - 0.05, z - 0.20),
                (side * (half + 0.24), y - 0.05, z + depth + 0.04),
                (0, y + h + 0.02, z + depth + 0.04),
            ],
            (0, -0.13, 0),
            roof_dye if side > 0 else tint(roof_dye, 0.09),
            "Origami",
            PLASTER,
        )
        p.beam((0, y + h - 0.16, z - 0.16), (side * (half + 0.06), y - 0.15, z - 0.16), 0.095, CREAM)
    p.slab((0, y + h + 0.05, z + depth * 0.5 - 0.08), (0.20, 0.12, depth + 0.24), tint(roof_dye, 0.16), "Kraft", CUT)

    dentil_count = max(5, int(w / 0.42))
    step = (w - 0.36) / dentil_count
    for j in range(dentil_count):
        dx = (j + 0.5 - dentil_count * 0.5) * step
        p.slab((dx, y - 0.13, z - 0.068), (0.11, 0.14, 0.12), CREAM, "Kraft", CORE)


def arched_window(
    p: Part,
    x: float,
    z: float,
    span: float,
    bottom: float,
    spring: float,
    top: float,
    brick_dye: str = BRICK,
    *,
    depth: float = 0.14,
    border: float = 0.11,
    glow: bool = False,
    fanlight_dye: str | None = None,
) -> None:
    """Frame a tall arched masonry light with radial fanlight mullions, voussoirs and keystone."""
    radius = min(span * 0.5, max(0.24, top - spring - 0.08))
    body_h = max(0.32, spring - bottom)
    pane_w = max(0.28, span - 0.12)
    glass_dye = WARM_GLOW if glow else GLASS
    glass_stock = "Lamplight" if glow else "Window"
    fan_dye = fanlight_dye if fanlight_dye is not None else (IRON if glow else PLASTER)

    p.slab((x, bottom + body_h * 0.5, z), (pane_w, body_h, 0.04), glass_dye, glass_stock)
    p.slab((x, bottom + body_h * 0.5, z - 0.028), (0.048, body_h, 0.046), TIMBER)
    p.slab((x, bottom + body_h * 0.58, z - 0.028), (pane_w, 0.048, 0.046), TIMBER)
    p.slab((x, bottom + body_h * 0.26, z - 0.028), (pane_w, 0.038, 0.042), PLASTER)

    p.slab((x, bottom - 0.055, z - 0.075), (span + 0.22, 0.11, 0.22), OCHRE, "Kraft", CORE)
    for side in (-1, 1):
        p.slab((x + side * (span * 0.44), bottom - 0.14, z - 0.08), (0.11, 0.11, 0.16), STONE, "Kraft", CORE)
        p.slab(
            (x + side * (span * 0.5 + 0.055), (bottom + spring) * 0.5, z - 0.032),
            (0.11, body_h + 0.04, 0.092),
            PLASTER,
            "Kraft",
            CORE,
        )

    segs = 12
    ring = [(x + radius * cos(k * pi / segs), spring + radius * sin(k * pi / segs)) for k in range(segs + 1)]
    p.cut([*ring, (x - radius, spring)], z + 0.004, 0.034, WARM_GLOW if glow else "498294", glass_stock)
    # Delicate radial fanlight mullions (springline bar, 5 radial spokes and inner semicircular hub arc).
    mull_z = z - 0.024
    p.beam((x - radius + 0.02, spring, mull_z), (x + radius - 0.02, spring, mull_z), 0.038, fan_dye)
    inner_r = radius * 0.42
    for k in range(1, 6):
        ang = k * pi / 6
        p.beam(
            (x + cos(ang) * inner_r, spring + sin(ang) * inner_r, mull_z),
            (x + cos(ang) * (radius - 0.015), spring + sin(ang) * (radius - 0.015), mull_z),
            0.030,
            fan_dye,
        )
    hub_pts = [(x + inner_r * cos(k * pi / 8), spring + inner_r * sin(k * pi / 8), mull_z) for k in range(9)]
    p.stroke(hub_pts, 0.028, fan_dye)
    p.disc((x, spring + 0.018, mull_z), 0.042, 0.032, fan_dye, "Card", 8)

    for k in (0, 6):
        half_arc = ring[k : k + 7]
        p.cut([*half_arc, (half_arc[-1][0], top), (half_arc[0][0], top)], z - 0.018, depth, brick_dye, "Kraft", CORE)
    for k in range(segs):
        a, b = k * pi / segs, (k + 1) * pi / segs
        p.cut(
            [
                ring[k],
                ring[k + 1],
                (x + (radius + border) * cos(b), spring + (radius + border) * sin(b)),
                (x + (radius + border) * cos(a), spring + (radius + border) * sin(a)),
            ],
            z - 0.046,
            0.048,
            PLASTER if k % 2 == 0 else OCHRE,
            "Kraft",
            CORE,
        )
    # Carved stepped limestone keystone centered over the fanlight crown.
    p.cut(
        [
            (x - 0.095, spring + radius - 0.04),
            (x + 0.095, spring + radius - 0.04),
            (x + 0.155, spring + radius + border + 0.10),
            (x - 0.155, spring + radius + border + 0.10),
        ],
        z - 0.082,
        0.092,
        PLASTER,
        "Card",
        OCHRE,
    )
    p.cut(
        [
            (x - 0.052, spring + radius + 0.02),
            (x + 0.052, spring + radius + 0.02),
            (x + 0.082, spring + radius + border + 0.05),
            (x - 0.082, spring + radius + border + 0.05),
        ],
        z - 0.106,
        0.032,
        OCHRE,
        "Card",
    )


def cornice_band(
    p: Part,
    y: float,
    w: float,
    d: float,
    *,
    accent: str = BRICK_DEEP,
    overhang: float = 0.32,
    dentils: bool = True,
) -> float:
    """Crown a brick wall with a three-tier vintage plaster and stone dentil cornice."""
    p.slab((0, y + 0.065, 0), (w + overhang * 0.65, 0.13, d + overhang * 0.65), OCHRE, "Kraft", CORE)
    p.slab((0, y + 0.17, 0), (w + overhang * 0.48, 0.085, d + overhang * 0.48), accent, "Book", SHADOW)
    p.slab((0, y + 0.27, 0), (w + overhang, 0.115, d + overhang), PLASTER, "Card", OCHRE)
    if dentils:
        count = max(4, round(w / 1.25))
        step = (w - 0.36) / count
        for side in (-1, 1):
            zf = side * (d * 0.5 + overhang * 0.34)
            for i in range(count):
                dx = (i + 0.5 - count * 0.5) * step
                p.slab((dx, y + 0.018, zf), (0.13, 0.078, 0.09), PLASTER, "Kraft", CORE)
    return y + 0.33


def hip_roof(
    p: Part,
    x: float,
    y: float,
    z: float,
    w: float,
    d: float,
    rise: float,
    *,
    dye: str = SLATE,
    lip: float = 0.28,
) -> None:
    """Four folded slate or terracotta roof facets with overhanging cornice and ridge cap."""
    a, b = w * 0.5 + lip, d * 0.5 + lip
    p.slab((x, y + 0.085, z), (2 * a, 0.17, 2 * b), PLASTER, "Kraft", CORE)
    p.slab((x, y + 0.20, z), (2 * a + 0.09, 0.062, 2 * b + 0.09), OCHRE, "Card", PLASTER)
    y_eave = y + 0.235
    mid, crest = max(0.05, a - b), max(0.05, b - a)
    rim = [(x + i * a, y_eave, z + j * b) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    ridge = [(x + i * mid, y_eave + rise, z + j * crest) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for j in range(4):
        p.panel(
            [rim[j - 1], rim[j], ridge[j], ridge[j - 1]],
            (0, -0.072, 0),
            tint(dye, (0.09, 0.0, 0.05, 0.12)[j]),
            "Origami",
            SHADOW,
        )
        p.beam(rim[j], ridge[j], 0.092, tint(dye, 0.20), "Kraft")
    p.slab((x, y_eave + rise, z), (2 * mid + 0.16, 0.12, 2 * crest + 0.16), tint(dye, 0.14), "Kraft", CUT)
    if mid > 0.35:
        for side in (-1, 1):
            p.disc((x + side * mid, y_eave + rise + 0.11, z), 0.12, 0.10, GOLD_TRIM, "Gold", 8)


def dormer(
    p: Part,
    x: float,
    y: float,
    z: float,
    w: float = 1.48,
    h: float = 1.12,
    d: float = 1.38,
    *,
    wall_dye: str = PLASTER,
    roof_dye: str = SLATE,
) -> None:
    """Fold a pitched dormer window rising out of a vintage slate or terracotta roof."""
    p.slab((x, y + h * 0.45, z + d * 0.5), (w, h * 0.90, d), wall_dye, "Kraft", OCHRE)
    p.slab((x, y + h * 0.46, z - 0.025), (w * 0.66, h * 0.62, 0.036), GLASS, "Window")
    p.slab((x, y + h * 0.46, z - 0.048), (0.042, h * 0.64, 0.042), TIMBER)
    p.slab((x, y + h * 0.54, z - 0.048), (w * 0.68, 0.04, 0.042), TIMBER)
    p.slab((x, y + h * 0.14, z - 0.06), (w * 0.78, 0.075, 0.13), OCHRE, "Card", CORE)
    half = w * 0.5 + 0.14
    peak = y + h * 0.90 + 0.44
    p.cut([(x - w * 0.5, y + h * 0.88), (x + w * 0.5, y + h * 0.88), (x, peak)], z, d, wall_dye, "Card", OCHRE)
    for side in (-1, 1):
        p.panel(
            [
                (x, peak + 0.02, z - 0.12),
                (x + side * half, y + h * 0.84, z - 0.12),
                (x + side * half, y + h * 0.84, z + d + 0.06),
                (x, peak + 0.02, z + d + 0.06),
            ],
            (0, -0.065, 0),
            roof_dye if side > 0 else tint(roof_dye, 0.10),
            "Origami",
            SHADOW,
        )
    p.slab((x, peak + 0.04, z + d * 0.5 - 0.03), (0.11, 0.075, d + 0.22), tint(roof_dye, 0.18), "Kraft")


def heritage_spire(p: Part, y: float, z_offset: float = 0.0, base_w: float = 4.6) -> None:
    """Build a soaring multi-tier 1952 Soviet-classic clock tower and starless spire."""
    # Tier 1: Red-brick plinth drum with corner cream pilasters and balustrade parapet.
    drum_h = 2.45
    p.slab((0, y + drum_h * 0.5, z_offset), (base_w, drum_h, base_w), BRICK, "Kraft", BRICK_DEEP)
    p.slab((0, y + 0.18, z_offset), (base_w + 0.42, 0.36, base_w + 0.42), STONE, "Kraft", CORE)
    p.slab((0, y + drum_h + 0.14, z_offset), (base_w + 0.46, 0.28, base_w + 0.46), PLASTER, "Card", OCHRE)
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.slab(
                (sx * (base_w * 0.5 - 0.12), y + drum_h * 0.5, z_offset + sz * (base_w * 0.5 - 0.12)),
                (0.38, drum_h - 0.12, 0.38),
                PLASTER,
                "Kraft",
                OCHRE,
            )
            p.slab(
                (sx * (base_w * 0.5 + 0.14), y + drum_h + 0.52, z_offset + sz * (base_w * 0.5 + 0.14)),
                (0.32, 0.48, 0.32),
                OCHRE,
                "Card",
                CORE,
            )
    # Recessed cream limestone drum panels so the compact clock tower base reads articulated.
    for yaw in (0, 90, 180, 270):
        p.local((0, 0, z_offset), (0, yaw, 0))
        zf = -base_w * 0.5 - 0.018
        p.slab((0, y + drum_h * 0.52, zf), (base_w * 0.56, 0.10, 0.06), OCHRE, "Card")
        p.slab((0, y + drum_h * 0.52 + 0.58, zf), (base_w * 0.58, 0.08, 0.07), PLASTER, "Card")
        p.slab((0, y + drum_h * 0.52 - 0.58, zf), (base_w * 0.58, 0.08, 0.07), PLASTER, "Card")
        for side in (-1, 1):
            p.slab((side * (base_w * 0.27), y + drum_h * 0.52, zf), (0.08, 1.18, 0.06), PLASTER, "Card")
        for k in range(-2, 3):
            p.slab((k * (base_w * 0.14), y + drum_h - 0.04, zf - 0.04), (0.11, 0.10, 0.08), PLASTER, "Card")
    p.local()

    # Tier 2: Four-face vintage clock chamber with glowing dials.
    clock_y = y + drum_h + 0.28
    clock_w = base_w * 0.78
    clock_h = 2.65
    p.slab((0, clock_y + clock_h * 0.5, z_offset), (clock_w, clock_h, clock_w), PLASTER, "Kraft", OCHRE)
    for yaw in (0, 90, 180, 270):
        p.local((0, 0, z_offset), (0, yaw, 0))
        zf = -clock_w * 0.5
        for side in (-1, 1):
            p.slab((side * (clock_w * 0.5 - 0.14), clock_y + clock_h * 0.5, zf - 0.04), (0.28, clock_h, 0.14), BRICK, "Kraft", CORE)
        dial_y = clock_y + clock_h * 0.54
        p.oval((0, dial_y, zf - 0.045), 0.84, 0.84, 0.08, OCHRE, "Kraft", n=24, edge=GOLD_TRIM)
        p.oval((0, dial_y, zf - 0.078), 0.72, 0.72, 0.032, WARM_GLOW, "Lamplight", n=24)
        for mark in range(12):
            ang = mark * tau / 12
            r_mark = 0.58
            p.oval((r_mark * cos(ang), dial_y + r_mark * sin(ang), zf - 0.098), 0.032, 0.032, 0.018, IRON, n=6)
        p.beam((0, dial_y, zf - 0.112), (0.28, dial_y + 0.36, zf - 0.112), 0.042, IRON)
        p.beam((0, dial_y, zf - 0.112), (-0.26, dial_y + 0.14, zf - 0.112), 0.052, BRICK_DEEP)
        p.oval((0, dial_y, zf - 0.128), 0.062, 0.062, 0.038, GOLD_TRIM, "Gold", n=10)
    p.local()

    # Tier 3: Open arched lantern belvedere with glowing inner core.
    belfry_y = clock_y + clock_h
    p.slab((0, belfry_y + 0.12, z_offset), (clock_w + 0.54, 0.24, clock_w + 0.54), PLASTER, "Card", OCHRE)
    p.slab((0, belfry_y + 0.30, z_offset), (clock_w + 0.30, 0.14, clock_w + 0.30), SLATE, "Book", CORE)
    lantern_y = belfry_y + 0.37
    lantern_h = 1.15
    lantern_r = clock_w * 0.34
    p.rod((0, lantern_y, z_offset), (0, lantern_y + lantern_h, z_offset), lantern_r * 0.58, WARM_GLOW, "Lamplight", 8)
    for k in range(8):
        ang = k * tau / 8 + pi / 8
        cx = cos(ang) * lantern_r
        cz = z_offset + sin(ang) * lantern_r
        p.rod((cx, lantern_y, cz), (cx, lantern_y + lantern_h, cz), 0.11, PLASTER, "Kraft", 8, 0.095)
        p.disc((cx, lantern_y + 0.08, cz), 0.15, 0.10, OCHRE, "Kraft", 8)
        p.disc((cx, lantern_y + lantern_h - 0.08, cz), 0.15, 0.10, OCHRE, "Kraft", 8)
    cap_y = lantern_y + lantern_h
    p.disc((0, cap_y + 0.12, z_offset), lantern_r + 0.44, 0.22, PLASTER, "Card", 8, edge=OCHRE)
    p.disc((0, cap_y + 0.28, z_offset), lantern_r + 0.26, 0.12, GOLD_TRIM, "Gold", 8)

    # Tier 4: Faceted dark-slate steeple and starless golden orb finial.
    spire_y = cap_y + 0.34
    spire_h = 1.55
    base_r = lantern_r + 0.14
    apex = (0.0, spire_y + spire_h, z_offset)
    ring = [(cos(k * tau / 8 + pi / 8) * base_r, spire_y, z_offset + sin(k * tau / 8 + pi / 8) * base_r) for k in range(8)]
    for k in range(8):
        a, b = ring[k - 1], ring[k]
        p.panel([a, b, apex], (0, -0.06, 0), SLATE if k % 2 == 0 else SLATE_LIGHT, "Origami", SHADOW)
        p.beam(a, apex, 0.055, GOLD_TRIM, "Gold")
    p.rod((0, spire_y + spire_h - 0.10, z_offset), (0, spire_y + spire_h + 0.95, z_offset), 0.085, GOLD_TRIM, "Gold", 8, 0.024)
    p.disc((0, spire_y + spire_h + 0.28, z_offset), 0.17, 0.12, GOLD_TRIM, "Gold", 10)
    p.disc((0, spire_y + spire_h + 0.96, z_offset), 0.11, 0.18, GOLD_TRIM, "Gold", 10)


def tang_roof(
    p: Part,
    w: float,
    d: float,
    top: float,
    *,
    eave_dye: str = SLATE,
    trim_dye: str = VERMILION,
) -> None:
    """Fold a Tang-inspired curved double-eave roof with upturned corner tips."""
    # Lower bracket frieze (dougong-inspired vermilion fascia and carved timber brackets).
    p.slab((0, top + 0.10, 0), (w + 0.34, 0.20, d + 0.34), trim_dye, "Book")
    p.slab((0, top + 0.26, 0), (w + 0.48, 0.14, d + 0.48), TIMBER, "Kraft")
    for side in (-1, 1):
        nx = max(5, round(w / 1.9))
        for i in range(nx):
            bx = (i + 0.5 - nx * 0.5) * (w - 0.6) / nx
            p.slab((bx, top + 0.22, side * (d * 0.5 + 0.26)), (0.28, 0.18, 0.44), TIMBER, "Kraft")
            p.slab((bx, top + 0.14, side * (d * 0.5 + 0.36)), (0.22, 0.06, 0.16), GOLD_TRIM, "Gold")
        nz = max(3, round(d / 1.9))
        for j in range(nz):
            bz = (j + 0.5 - nz * 0.5) * (d - 0.6) / nz
            p.slab((side * (w * 0.5 + 0.26), top + 0.22, bz), (0.44, 0.18, 0.28), TIMBER, "Kraft")
            p.slab((side * (w * 0.5 + 0.36), top + 0.14, bz), (0.16, 0.06, 0.22), GOLD_TRIM, "Gold")

    def eave_tier(base_y: float, span_w: float, span_d: float, rise: float, sweep: float, open_top: bool) -> float:
        hx = span_w * 0.5 + 1.15
        hz = span_d * 0.5 + 1.05
        rx = max(0.35, span_w * 0.5 - span_d * 0.30) if not open_top else span_w * 0.38
        rz = 0.0 if not open_top else span_d * 0.34
        segs = 6

        def eave_pt(u: float, side_z: int) -> tuple[float, float, float]:
            lift = sweep * (abs(u) ** 4)
            return (u * hx, base_y + lift, side_z * hz)

        def ridge_pt(u: float, side_z: int) -> tuple[float, float, float]:
            return (u * rx, base_y + rise + (0.14 * (abs(u) ** 6) if not open_top else 0.0), side_z * rz)

        def end_pt(v: float, side_x: int) -> tuple[float, float, float]:
            lift = sweep * (abs(v) ** 4)
            return (side_x * hx, base_y + lift, v * hz)

        for sign in (-1, 1):
            for i in range(-segs, segs):
                u0, u1 = i / segs, (i + 1) / segs
                p0, p1 = eave_pt(u0, sign), eave_pt(u1, sign)
                r0, r1 = ridge_pt(u0, sign), ridge_pt(u1, sign)
                tone = eave_dye if (i + segs) % 2 == 0 else SLATE_LIGHT
                p.panel([p0, p1, r1, r0], (0, -0.11, 0), tone, "Origami", CORE, trim_dye)
                p.beam(p0, p1, 0.13, SLATE)
                p.beam(p0, r0, 0.068, tint(eave_dye, 0.22))
            for i in range(-segs, segs):
                v0, v1 = i / segs, (i + 1) / segs
                q0, q1 = end_pt(v0, sign), end_pt(v1, sign)
                t0 = ridge_pt(float(sign), -1 if v0 < 0 else 1) if open_top else (sign * rx, base_y + rise + 0.14, 0.0)
                t1 = ridge_pt(float(sign), -1 if v1 < 0 else 1) if open_top else (sign * rx, base_y + rise + 0.14, 0.0)
                if open_top:
                    t0 = (sign * rx, base_y + rise, v0 * rz)
                    t1 = (sign * rx, base_y + rise, v1 * rz)
                tone = SLATE_LIGHT if (i + segs) % 2 == 0 else eave_dye
                if open_top:
                    p.panel([q0, q1, t1, t0], (0, -0.11, 0), tone, "Origami", CORE, trim_dye)
                else:
                    p.panel([q0, q1, t0], (0, -0.11, 0), tone, "Origami", CORE, trim_dye)
                p.beam(q0, q1, 0.13, SLATE)
                p.beam(q0, t0, 0.068, tint(eave_dye, 0.22))

        for sx in (-1, 1):
            for sz in (-1, 1):
                corner = (sx * hx, base_y + sweep, sz * hz)
                hip_top = (sx * rx, base_y + rise + (0.0 if open_top else 0.14), sz * rz)
                p.beam(corner, hip_top, 0.14, tint(eave_dye, 0.18), "Kraft")
                p.beam(corner, (sx * (hx + 0.36), base_y + sweep + 0.28, sz * (hz + 0.32)), 0.11, GOLD_TRIM, "Gold")

        if not open_top:
            # Layered slate-and-gold main ridge with carved Chiwen dragon-tail finials at both ends.
            p.slab((0, base_y + rise + 0.15, 0), (rx * 2 + 0.36, 0.22, 0.30), SLATE, "Kraft")
            p.slab((0, base_y + rise + 0.28, 0), (rx * 2 + 0.24, 0.075, 0.20), GOLD_TRIM, "Gold")
            saddle_n = max(4, round(rx * 1.4))
            for k in range(-saddle_n, saddle_n + 1):
                sx_pos = k * (rx * 0.92 / max(1, saddle_n))
                p.slab((sx_pos, base_y + rise + 0.34, 0), (0.08, 0.07, 0.24), SLATE_LIGHT, "Card")
            for side in (-1, 1):
                fx = side * (rx + 0.06)
                fy = base_y + rise + 0.18
                p.beam((side * (rx - 0.14), fy, 0), (side * (rx + 0.56), fy + 0.72, 0), 0.19, GOLD_TRIM, "Gold")
                p.cut(
                    [
                        (fx, fy - 0.04),
                        (fx + side * 0.36, fy + 0.02),
                        (fx + side * 0.56, fy + 0.42),
                        (fx + side * 0.44, fy + 0.88),
                        (fx + side * 0.14, fy + 0.98),
                        (fx - side * 0.06, fy + 0.68),
                        (fx + side * 0.12, fy + 0.38),
                        (fx - side * 0.10, fy + 0.16),
                    ],
                    -0.09,
                    0.18,
                    GOLD_TRIM,
                    "Gold",
                    VERMILION,
                )
                p.oval((fx + side * 0.18, fy + 0.70, -0.105), 0.08, 0.08, 0.036, VERMILION, "Book", n=10)
                p.oval((fx + side * 0.18, fy + 0.70, 0.105), 0.08, 0.08, 0.036, VERMILION, "Book", n=10)
        return base_y + rise

    # Lower Tang eave skirt -> clerestory lantern neck -> upper curved hip-and-gable Tang roof.
    mid_y = eave_tier(top + 0.30, w, d, 1.35, 0.56, open_top=True)
    neck_w, neck_d, neck_h = w * 0.72, d * 0.64, 1.18
    p.slab((0, mid_y + neck_h * 0.5, 0), (neck_w, neck_h, neck_d), PLASTER, "Kraft", OCHRE)
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.rod(
                (sx * (neck_w * 0.5 - 0.02), mid_y + 0.08, sz * (neck_d * 0.5 - 0.02)),
                (sx * (neck_w * 0.5 - 0.02), mid_y + neck_h + 0.02, sz * (neck_d * 0.5 - 0.02)),
                0.095,
                VERMILION,
                "Book",
                8,
            )
    for side in (-1, 1):
        zf = side * (neck_d * 0.5 + 0.02)
        p.slab((0, mid_y + neck_h * 0.52, zf), (neck_w * 0.84, neck_h * 0.58, 0.04), WARM_GLOW, "Lamplight")
        for ry in (0.28, 0.52, 0.76):
            p.slab((0, mid_y + neck_h * ry, side * (neck_d * 0.5 + 0.048)), (neck_w * 0.86, 0.055, 0.045), TIMBER)
        for k in range(-4, 5):
            lx = k * (neck_w * 0.098)
            p.slab((lx, mid_y + neck_h * 0.52, side * (neck_d * 0.5 + 0.048)), (0.062, neck_h * 0.64, 0.05), TIMBER)
        xf = side * (neck_w * 0.5 + 0.02)
        p.slab((xf, mid_y + neck_h * 0.52, 0), (0.04, neck_h * 0.58, neck_d * 0.80), WARM_GLOW, "Lamplight")
        for k in range(-2, 3):
            lz = k * (neck_d * 0.16)
            p.slab((side * (neck_w * 0.5 + 0.048), mid_y + neck_h * 0.52, lz), (0.05, neck_h * 0.64, 0.062), TIMBER)
    p.slab((0, mid_y + neck_h + 0.07, 0), (neck_w + 0.30, 0.14, neck_d + 0.30), trim_dye, "Book")
    p.slab((0, mid_y + neck_h + 0.17, 0), (neck_w + 0.40, 0.08, neck_d + 0.40), TIMBER, "Kraft")
    eave_tier(mid_y + neck_h + 0.21, neck_w, neck_d, 2.25, 0.68, open_top=False)


def balcony_ironwork(
    p: Part,
    x: float,
    y: float,
    z: float,
    w: float,
    d: float = 0.68,
    *,
    planter: bool = False,
    seed: int = 0,
) -> None:
    """Attach a projecting vintage plaster balcony with wrought-iron rails and optional flowerbox."""
    p.slab((x, y + 0.08, z - d * 0.5), (w, 0.14, d), PLASTER, "Kraft", OCHRE)
    for side in (-1, 1):
        p.slab((x + side * (w * 0.38), y - 0.06, z - d * 0.32), (0.14, 0.18, d * 0.52), STONE, "Kraft", CORE)
    rail_z = z - d + 0.05
    p.slab((x, y + 0.88, rail_z), (w, 0.062, 0.068), IRON, "Card", CORE)
    p.slab((x, y + 0.22, rail_z), (w, 0.042, 0.052), IRON)
    for side in (-1, 1):
        px = x + side * (w * 0.5 - 0.04)
        p.slab((px, y + 0.88, z - d * 0.5), (0.058, 0.06, d), IRON)
        p.slab((px, y + 0.52, rail_z), (0.058, 0.72, 0.058), IRON)
    bars = max(4, round(w / 0.28))
    for i in range(1, bars):
        bx = x + (i / bars - 0.5) * (w - 0.12)
        p.rod((bx, y + 0.16, rail_z), (bx, y + 0.86, rail_z), 0.018, IRON, n=5)
    # Central ironwork diamond scroll accent.
    p.stroke(
        [
            (x, y + 0.74, rail_z - 0.012),
            (x + 0.19, y + 0.54, rail_z - 0.012),
            (x, y + 0.34, rail_z - 0.012),
            (x - 0.19, y + 0.54, rail_z - 0.012),
            (x, y + 0.74, rail_z - 0.012),
        ],
        0.026,
        GOLD_TRIM,
        "Gold",
    )
    if planter:
        bw = min(0.76, w * 0.48)
        p.slab((x, y + 0.27, rail_z + 0.14), (bw, 0.21, 0.22), BRICK_WARM, "Kraft", BRICK_DEEP)
        p.slab((x, y + 0.40, rail_z + 0.14), (bw - 0.08, 0.09, 0.17), "5a8d4d", "Leaf")
        bloom_tones = ("e66270", "f4b84a", "f59cb0", CREAM)
        for k in range(3):
            p.disc((x + (k - 1) * bw * 0.26, y + 0.47, rail_z + 0.14), 0.075, 0.042, bloom_tones[(seed + k) % 4], "Washi", 7)


def lantern_sconce(
    p: Part,
    x: float,
    y: float,
    z: float,
    *,
    scale: float = 1.0,
    body_dye: str = WARM_GLOW,
    chain_len: float = 0.16,
    silk: bool = False,
) -> None:
    """Hang a hexagonal iron lantern or rounded glowing silk palace lantern with crimson tassel."""
    r = 0.22 * scale
    h = 0.42 * scale
    cord = max(0.08, chain_len) * scale
    if silk:
        p.rod((x, y + h * 0.52, z), (x, y + h * 0.52 + cord, z), 0.020 * scale, IRON, n=6)
        p.rod((x, y - h * 0.50, z), (x, y - h * 0.26, z), r * 0.72, body_dye, "Lamplight", 10, r * 1.12)
        p.rod((x, y - h * 0.26, z), (x, y + h * 0.26, z), r * 1.12, body_dye, "Lamplight", 10, r * 1.12)
        p.rod((x, y + h * 0.26, z), (x, y + h * 0.50, z), r * 1.12, body_dye, "Lamplight", 10, r * 0.72)
        p.disc((x, y + h * 0.51, z), r * 0.80, 0.065 * scale, GOLD_TRIM, "Gold", 10, edge=TIMBER)
        p.disc((x, y - h * 0.51, z), r * 0.80, 0.065 * scale, GOLD_TRIM, "Gold", 10, edge=TIMBER)
        for ry in (-0.22, 0.0, 0.22):
            p.disc((x, y + h * ry, z), r * 1.135, 0.018 * scale, GOLD_TRIM, "Gold", 10)
        p.rod((x, y - h * 0.54, z), (x, y - h * 0.54 - 0.14 * scale, z), 0.042 * scale, GOLD_TRIM, "Gold", 8, 0.028 * scale)
        p.rod((x, y - h * 0.68, z), (x, y - h * 0.68 - 0.28 * scale, z), 0.046 * scale, VERMILION, "Washi", 6, 0.016 * scale)
        return
    p.rod((x, y + h * 0.5, z), (x, y + h * 0.5 + cord, z), 0.022 * scale, IRON, n=6)
    p.rod((x, y - h * 0.5, z), (x, y + h * 0.5, z), r * 0.88, body_dye, "Lamplight", 6, r * 1.02)
    p.rod((x, y + h * 0.5, z), (x, y + h * 0.5 + 0.14 * scale, z), r * 1.32, IRON, "Card", 6, r * 0.35)
    p.disc((x, y - h * 0.5 - 0.02 * scale, z), r * 0.96, 0.05 * scale, IRON, "Card", 6, edge=GOLD_TRIM)
    for k in range(6):
        ang = k * tau / 6
        p.beam(
            (x + cos(ang) * r * 0.92, y - h * 0.5, z + sin(ang) * r * 0.92),
            (x + cos(ang) * r * 1.05, y + h * 0.5, z + sin(ang) * r * 1.05),
            0.022 * scale,
            IRON,
        )
    p.rod((x, y - h * 0.5 - 0.04 * scale, z), (x, y - h * 0.5 - 0.20 * scale, z), 0.028 * scale, VERMILION, "Washi", 6, 0.012 * scale)
