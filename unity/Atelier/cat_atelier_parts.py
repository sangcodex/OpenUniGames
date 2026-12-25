"""Modular origami campus cat part pool for CatPaperActor runtime assembly.

Run with:
    blender -b --factory-startup --python-exit-code 1 -P Atelier/make.py -- cat_atelier_parts
"""
from __future__ import annotations

from collections.abc import Sequence
from math import cos, hypot, sin, tau

from craft import Book, Part, Vector, tint
from north_yeye_stock import (
    BLUE, CARAMEL, CARD, CREAM, EDGE, GOLD, INK, LAPIS, MILK, MINT,
    NAVY, PARCHMENT, RED, ROSE, PLAN, cut, line, mark, score,
)

HEAD_PIVOT = (0.0, 0.685, 0.0)
HEAD_CENTER_Y_WORLD = 1.030
HEAD_CENTER_Y_LOCAL = HEAD_CENTER_Y_WORLD - HEAD_PIVOT[1]
HEAD_RX = 0.580
HEAD_RY = 0.432

BASE_Z_FRONT = -CARD / 2.0
BASE_Z_BACK = CARD / 2.0

EAR_PIVOT_X = 0.360
EAR_PIVOT_Y = 1.280
EAR_HALF_Z = 0.029

# Layered z-offsets above base paper surfaces (every adjacent tier >= 0.0024 m).
COAT_A_DELTA = 0.0026
COAT_B_DELTA = 0.0052
BIB_DELTA = 0.0080
EYE_RIM_DELTA = 0.0090
IRIS_Z_WORLD = -0.0584
NOSE_Z_WORLD = -0.0562
KEEPSAKE_Z_WORLD = -0.0608

TAIL_ROOT = (-0.250, 0.330, 0.067)
KINK_THICKNESS = 0.020
KINK_STEP_Z = 0.024

LEAF_GREEN = "54907b"
LEAF_EDGE = "215d62"
CAMELLIA_DARK = "d94953"
CAMELLIA_LIGHT = "ef626a"
CAMELLIA_EDGE = "933d42"
NOSE_CORAL = "e07c7e"
GINKGO_GOLD = "f5b43b"
GINKGO_EDGE = "c98229"

# Base intact left-ear 2D silhouette in local ear space (strictly convex, CCW).
_EAR_LOCAL_CCW: tuple[PLAN, ...] = (
    (-0.285, 0.005),
    (-0.040, -0.105),
    (0.185, -0.185),
    (0.162, 0.068),
    (0.095, 0.322),
    (-0.108, 0.178),
)


def _signed_area(poly: Sequence[PLAN]) -> float:
    area = 0.0
    n = len(poly)
    for i in range(n):
        x0, y0 = poly[i]
        x1, y1 = poly[(i + 1) % n]
        area += x0 * y1 - x1 * y0
    return 0.5 * area


def _clean_polygon(points: Sequence[PLAN], eps: float = 1e-6) -> list[PLAN]:
    cleaned: list[PLAN] = []
    for pt in points:
        if not cleaned or hypot(pt[0] - cleaned[-1][0], pt[1] - cleaned[-1][1]) > eps:
            cleaned.append((float(pt[0]), float(pt[1])))
    if len(cleaned) > 1 and hypot(cleaned[0][0] - cleaned[-1][0], cleaned[0][1] - cleaned[-1][1]) <= eps:
        cleaned.pop()
    return cleaned


def _ensure_ccw(poly: Sequence[PLAN]) -> list[PLAN]:
    pts = _clean_polygon(poly)
    if _signed_area(pts) < 0.0:
        pts.reverse()
    return pts


def _ear_outline(side: int) -> list[PLAN]:
    pts = [(side * x, y) for x, y in _EAR_LOCAL_CCW]
    return _ensure_ccw(pts)


def clip_ear_horizontal(outline: Sequence[PLAN], clip_y: float) -> list[PLAN]:
    """Clip a 2D ear polygon against the half-plane y <= clip_y (Sutherland-Hodgman)."""
    poly = _ensure_ccw(outline)
    n = len(poly)
    if n < 3:
        raise ValueError("Ear outline requires at least 3 vertices")
    clipped: list[PLAN] = []
    for i in range(n):
        ax, ay = poly[i]
        bx, by = poly[(i + 1) % n]
        a_in = ay <= clip_y
        b_in = by <= clip_y
        if a_in and b_in:
            clipped.append((bx, by))
        elif a_in and not b_in:
            t = (clip_y - ay) / (by - ay)
            clipped.append((ax + t * (bx - ax), clip_y))
        elif not a_in and b_in:
            t = (clip_y - ay) / (by - ay)
            clipped.append((ax + t * (bx - ax), clip_y))
            clipped.append((bx, by))
    result = _clean_polygon(clipped)
    if len(result) < 3 or _signed_area(result) <= 1e-8:
        raise ValueError(f"Horizontal ear clip at y={clip_y} produced degenerate polygon")
    return result


def _ray_polygon_intersection(
    poly: Sequence[PLAN], origin: PLAN, target: PLAN
) -> tuple[int, float, PLAN]:
    ox, oy = origin
    dx = target[0] - ox
    dy = target[1] - oy
    best_s: float | None = None
    best_hit: tuple[int, float, PLAN] | None = None
    n = len(poly)
    for i in range(n):
        ax, ay = poly[i]
        bx, by = poly[(i + 1) % n]
        ex = bx - ax
        ey = by - ay
        denom = dx * ey - dy * ex
        if abs(denom) < 1e-12:
            continue
        aox = ax - ox
        aoy = ay - oy
        s = (aox * ey - aoy * ex) / denom
        t = (aox * dy - aoy * dx) / denom
        if s > 1e-7 and -1e-7 <= t <= 1.0 + 1e-7:
            t_clamped = max(0.0, min(1.0, t))
            if best_s is None or s < best_s:
                best_s = s
                best_hit = (i, t_clamped, (ox + s * dx, oy + s * dy))
    if best_hit is None:
        raise ValueError(f"V-notch ray from {origin} toward {target} missed ear outline")
    return best_hit


def _perimeter_chain(
    poly: Sequence[PLAN], start: tuple[int, float, PLAN], end: tuple[int, float, PLAN]
) -> list[PLAN]:
    n = len(poly)
    i_s, t_s, p_s = start
    i_e, t_e, p_e = end
    chain: list[PLAN] = [p_s]
    if i_s == i_e and t_s <= t_e:
        chain.append(p_e)
        return _clean_polygon(chain)
    idx = (i_s + 1) % n
    while True:
        chain.append(poly[idx])
        if idx == i_e:
            break
        idx = (idx + 1) % n
    chain.append(p_e)
    return _clean_polygon(chain)


def clip_ear_v_notch(
    outline: Sequence[PLAN], apex: PLAN, upper_target: PLAN, lower_target: PLAN
) -> list[PLAN]:
    """Subtract a 2D V-shaped wedge rooted at apex from a simple ear polygon."""
    poly = _ensure_ccw(outline)
    if len(poly) < 3:
        raise ValueError("Ear outline requires at least 3 vertices")
    hit_u = _ray_polygon_intersection(poly, apex, upper_target)
    hit_l = _ray_polygon_intersection(poly, apex, lower_target)
    chain_ul = _perimeter_chain(poly, hit_u, hit_l)
    chain_lu = _perimeter_chain(poly, hit_l, hit_u)
    area_ul = _signed_area([*chain_ul, apex])
    area_lu = _signed_area([*chain_lu, apex])
    if area_ul <= 1e-8 or area_lu <= 1e-8:
        raise ValueError("V-notch apex must lie strictly inside ear outline")
    # Discard the smaller boundary chain (inside the scissor wedge) and keep the main ear.
    kept_chain = chain_lu if area_ul < area_lu else chain_ul
    result = _clean_polygon([*kept_chain, apex])
    if len(result) < 3 or _signed_area(result) <= 1e-8:
        raise ValueError("V-notch ear clip produced degenerate polygon")
    return result


def _oval_points(cx: float, cy: float, rx: float, ry: float, n: int) -> list[PLAN]:
    return [(cx + cos(tau * i / n) * rx, cy + sin(tau * i / n) * ry) for i in range(n)]


def _front_patch(
    p: Part, outline: Sequence[PLAN], delta: float, thickness: float, color: str, edge: str = EDGE
) -> None:
    front_z = BASE_Z_FRONT - delta
    p.cut(outline, front_z, thickness, color, "Card", edge, color)


def _back_patch(
    p: Part, outline: Sequence[PLAN], delta: float, thickness: float, color: str, edge: str = EDGE
) -> None:
    rear_z = BASE_Z_BACK + delta
    p.cut(outline, rear_z - thickness, thickness, color, "Card", edge, color)


def _build_body(book: Book, root: Part) -> Part:
    p = book.part("Cat_Body_LOD0", parent=root)
    torso = [
        (-0.330, 0.273), (-0.311, 0.245), (0.311, 0.245), (0.330, 0.273),
        (0.330, 0.765), (0.304, 0.793), (-0.304, 0.793), (-0.330, 0.765),
    ]
    cut(p, torso, BASE_Z_FRONT, CARD, MILK, edge=EDGE)
    score(p, spacing=0.24)
    return p


def _build_head(book: Book, root: Part) -> Part:
    p = book.part("Cat_Head_LOD0", at=HEAD_PIVOT, parent=root)
    head_outline = _oval_points(0.0, HEAD_CENTER_Y_LOCAL, HEAD_RX, HEAD_RY, 28)
    cut(p, head_outline, BASE_Z_FRONT, CARD, MILK, edge=EDGE)
    # Side paper whiskers extend outside the cheek rim at mid-plane thickness.
    for side in (-1, 1):
        for idx in range(2):
            y = 0.270 - idx * 0.072
            slope = 0.026 if idx == 0 else -0.026
            whisker = [
                (0.515, y - 0.009),
                (0.515, y + 0.009),
                (0.655, y + 0.007 + slope),
                (0.651, y - 0.007 + slope),
            ]
            cut(p, whisker, -0.006, 0.012, INK, side=side, edge=INK)
    score(p, spacing=0.32)
    return p


def _build_folded_ear_solid(p: Part, side: int) -> None:
    """Build a single closed watertight 2-manifold origami folded ear (V - E + F = 2)."""
    # Four cross-section rings ordered from base -> crease -> bend shoulder -> folded tip.
    # Each ring is (x_inner, x_outer, y_front, y_back, z_front, z_back) before side mirroring.
    ring_specs = (
        (-0.255, 0.165, -0.135, -0.135, -0.028, 0.028),
        (-0.145, 0.145, 0.095, 0.115, -0.028, 0.028),
        (-0.115, 0.132, 0.135, 0.168, -0.074, -0.018),
        (-0.045, 0.105, 0.028, 0.068, -0.158, -0.110),
    )
    rings: list[list[Vector]] = []
    for xi, xo, yf, yb, zf, zb in ring_specs:
        # Order each ring around the ear cross-section so radial outward normals stay consistent.
        # Loop indices: 0=front-inner, 1=front-outer, 2=back-outer, 3=back-inner.
        pts = [
            Vector((side * xi, yf, zf)),
            Vector((side * xo, yf, zf)),
            Vector((side * xo, yb, zb)),
            Vector((side * xi, yb, zb)),
        ]
        if side < 0:
            # Mirroring X flips loop orientation; swap inner/outer pairs to keep outward normals.
            pts = [pts[1], pts[0], pts[3], pts[2]]
        rings.append(pts)

    # Bottom cap (normal downward along -Y) and tip cap (normal forward-down along flap end).
    r0 = rings[0]
    p.face([r0[0], r0[1], r0[2], r0[3]], EDGE, "Card")
    rn = rings[-1]
    p.face([rn[3], rn[2], rn[1], rn[0]], EDGE, "Card")

    # Side walls connecting consecutive rings: 0->1 is front face, 2->3 is back face, 1->2 & 3->0 are edges.
    wall_colors = (MILK, EDGE, MILK, EDGE)
    for k in range(len(rings) - 1):
        a = rings[k]
        b = rings[k + 1]
        for j in range(4):
            jn = (j + 1) % 4
            p.face([a[j], b[j], b[jn], a[jn]], wall_colors[j], "Card")


def _build_ears(book: Book, root: Part) -> None:
    left_base = _ear_outline(1)
    right_base = _ear_outline(-1)

    ear_l_intact = book.part("Cat_EarL_Intact", at=(EAR_PIVOT_X, EAR_PIVOT_Y, 0.0), parent=root)
    ear_l_intact.cut(left_base, -EAR_HALF_Z, EAR_HALF_Z * 2.0, MILK, "Card", EDGE, MILK)

    ear_l_flat = book.part("Cat_EarL_FlatTNR", at=(EAR_PIVOT_X, EAR_PIVOT_Y, 0.0), parent=root)
    left_clipped = clip_ear_horizontal(left_base, clip_y=0.215)
    ear_l_flat.cut(left_clipped, -EAR_HALF_Z, EAR_HALF_Z * 2.0, MILK, "Card", EDGE, MILK)

    ear_l_fold = book.part("Cat_EarL_Folded", at=(EAR_PIVOT_X, EAR_PIVOT_Y, 0.0), parent=root)
    _build_folded_ear_solid(ear_l_fold, side=1)

    ear_r_intact = book.part("Cat_EarR_Intact", at=(-EAR_PIVOT_X, EAR_PIVOT_Y, 0.0), parent=root)
    ear_r_intact.cut(right_base, -EAR_HALF_Z, EAR_HALF_Z * 2.0, MILK, "Card", EDGE, MILK)

    ear_r_notch = book.part("Cat_EarR_NotchTNR", at=(-EAR_PIVOT_X, EAR_PIVOT_Y, 0.0), parent=root)
    right_notched = clip_ear_v_notch(
        right_base,
        apex=(-0.045, 0.135),
        upper_target=(-0.300, 0.220),
        lower_target=(-0.300, 0.035),
    )
    ear_r_notch.cut(right_notched, -EAR_HALF_Z, EAR_HALF_Z * 2.0, MILK, "Card", EDGE, MILK)

    ear_r_fold = book.part("Cat_EarR_Folded", at=(-EAR_PIVOT_X, EAR_PIVOT_Y, 0.0), parent=root)
    _build_folded_ear_solid(ear_r_fold, side=-1)


def _build_limbs(book: Book, root: Part) -> None:
    arm_outline = [
        (-0.053, -0.014), (-0.040, 0.037), (-0.002, 0.054), (0.050, 0.037),
        (0.082, -0.015), (0.150, -0.155), (0.136, -0.236), (0.080, -0.246),
        (0.025, -0.210), (-0.022, -0.136),
    ]
    leg_outline = [
        (-0.122, 0.004), (-0.096, 0.046), (0.079, 0.045), (0.124, 0.013),
        (0.124, -0.236), (0.102, -0.265), (-0.102, -0.265), (-0.124, -0.236),
    ]
    for side, suffix in ((1, "L"), (-1, "R")):
        arm = book.part(f"Cat_Arm{suffix}_Base", at=(side * 0.298, 0.563, -0.033), parent=root)
        cut(arm, arm_outline, -0.0155, 0.058, MILK, side=side, edge=EDGE)
        for j in range(2):
            tx = 0.076 + j * 0.030
            line(arm, [(tx, -0.232 + j * 0.005), (tx - 0.008, -0.205 + j * 0.005)],
                 -0.0182, 0.007, PARCHMENT, side=side, depth=0.0022)

        leg = book.part(f"Cat_Leg{suffix}_Base", at=(side * 0.204, 0.265, 0.0), parent=root)
        cut(leg, leg_outline, -0.031, 0.062, MILK, side=side, edge=EDGE)
        for j in (-1, 1):
            line(leg, [(0.038 * j, -0.220), (0.042 * j, -0.194)],
                 -0.0338, 0.007, PARCHMENT, depth=0.0022)


def _build_tails(book: Book, root: Part) -> None:
    tx, ty, tz = TAIL_ROOT

    long_tail = book.part("Cat_Tail_Long", at=(tx, ty, tz), parent=root)
    long_shape = [
        (0.030, -0.045), (-0.240, -0.015), (-0.425, 0.065), (-0.575, 0.330),
        (-0.525, 0.435), (-0.425, 0.440), (-0.305, 0.215), (-0.195, 0.125),
        (0.030, 0.095),
    ]
    cut(long_tail, long_shape, -0.014, 0.028, MILK, edge=EDGE)

    half_bob = book.part("Cat_Tail_HalfBob", at=(tx, ty, tz), parent=root)
    bob_shape = [
        (0.030, -0.048), (-0.205, -0.015), (-0.330, 0.105), (-0.310, 0.205),
        (-0.210, 0.220), (-0.115, 0.120), (0.030, 0.092),
    ]
    cut(half_bob, bob_shape, -0.014, 0.028, MILK, edge=EDGE)

    # Three-segment Qilin short-kink tail chain with root-local hinges and staggered z-planes.
    # Rest pose extends along -X so runtime coupled Z-rotations (+22 / -64 / +72 deg) form a crisp Z-fold.
    k0_pos = (tx, ty, tz)
    k0 = book.part("Cat_Tail_Kink0", at=k0_pos, parent=root)
    k0_shape = [
        (0.036, -0.044), (-0.175, -0.012), (-0.205, 0.038),
        (-0.175, 0.088), (0.036, 0.056),
    ]
    cut(k0, k0_shape, -KINK_THICKNESS / 2.0, KINK_THICKNESS, MILK, edge=EDGE)

    k1_pos = (k0_pos[0] - 0.168, k0_pos[1] + 0.038, k0_pos[2] + KINK_STEP_Z)
    k1 = book.part("Cat_Tail_Kink1", at=k1_pos, parent=root)
    k1_shape = [
        (0.036, -0.042), (-0.158, -0.004), (-0.186, 0.044),
        (-0.156, 0.092), (0.036, 0.052),
    ]
    cut(k1, k1_shape, -KINK_THICKNESS / 2.0, KINK_THICKNESS, MILK, edge=EDGE)

    k2_pos = (k1_pos[0] - 0.150, k1_pos[1] + 0.044, k1_pos[2] + KINK_STEP_Z)
    k2 = book.part("Cat_Tail_Kink2", at=k2_pos, parent=root)
    k2_shape = [
        (0.034, -0.038), (-0.135, -0.008), (-0.172, 0.044),
        (-0.140, 0.096), (-0.065, 0.092), (0.034, 0.048),
    ]
    cut(k2, k2_shape, -KINK_THICKNESS / 2.0, KINK_THICKNESS, MILK, edge=EDGE)

    bunny = book.part("Cat_Tail_Bunny", at=(tx, ty, tz), parent=root)
    bunny_shape = [
        (0.010, -0.055), (-0.075, -0.095), (-0.175, -0.055), (-0.215, 0.035),
        (-0.185, 0.130), (-0.095, 0.165), (-0.005, 0.125), (0.035, 0.040),
    ]
    cut(bunny, bunny_shape, -0.017, 0.034, MILK, edge=EDGE)

    curl = book.part("Cat_Tail_Curl", at=(tx, ty, tz), parent=root)
    curl_shape = [
        (0.030, -0.044), (-0.220, -0.025), (-0.410, 0.055), (-0.475, 0.215),
        (-0.425, 0.355), (-0.285, 0.385), (-0.190, 0.310), (-0.205, 0.215),
        (-0.285, 0.210), (-0.315, 0.275), (-0.365, 0.235), (-0.335, 0.125),
        (-0.195, 0.075), (0.030, 0.088),
    ]
    cut(curl, curl_shape, -0.014, 0.028, MILK, edge=EDGE)


def _build_coats_and_bibs(book: Book, root: Part) -> None:
    # 1. Parted curtain bangs on the head (pivot aligned with Cat_Head_LOD0).
    bangs = book.part("Cat_Coat_Bangs", at=HEAD_PIVOT, parent=root)
    front_bang = [
        (-0.562, HEAD_CENTER_Y_LOCAL + 0.120),
        (-0.515, HEAD_CENTER_Y_LOCAL + 0.060),
        (-0.325, HEAD_CENTER_Y_LOCAL + 0.075),
        (-0.115, HEAD_CENTER_Y_LOCAL + 0.115),
        (0.000, HEAD_CENTER_Y_LOCAL + 0.215),
        (0.115, HEAD_CENTER_Y_LOCAL + 0.115),
        (0.325, HEAD_CENTER_Y_LOCAL + 0.075),
        (0.515, HEAD_CENTER_Y_LOCAL + 0.060),
        (0.562, HEAD_CENTER_Y_LOCAL + 0.120),
        (0.495, HEAD_CENTER_Y_LOCAL + 0.245),
        (0.335, HEAD_CENTER_Y_LOCAL + 0.362),
        (0.155, HEAD_CENTER_Y_LOCAL + 0.418),
        (0.000, HEAD_CENTER_Y_LOCAL + 0.428),
        (-0.155, HEAD_CENTER_Y_LOCAL + 0.418),
        (-0.335, HEAD_CENTER_Y_LOCAL + 0.362),
        (-0.495, HEAD_CENTER_Y_LOCAL + 0.245),
    ]
    _front_patch(bangs, front_bang, COAT_A_DELTA, 0.0030, MILK)
    back_cap = [
        (-0.545, HEAD_CENTER_Y_LOCAL + 0.080),
        (-0.460, HEAD_CENTER_Y_LOCAL + 0.270),
        (-0.250, HEAD_CENTER_Y_LOCAL + 0.395),
        (0.000, HEAD_CENTER_Y_LOCAL + 0.428),
        (0.250, HEAD_CENTER_Y_LOCAL + 0.395),
        (0.460, HEAD_CENTER_Y_LOCAL + 0.270),
        (0.545, HEAD_CENTER_Y_LOCAL + 0.080),
        (0.000, HEAD_CENTER_Y_LOCAL + 0.145),
    ]
    _back_patch(bangs, back_cap, COAT_A_DELTA, 0.0030, MILK)

    # 2. Tuxedo cape and split coattail back panel.
    tuxedo = book.part("Cat_Coat_Tuxedo", parent=root)
    for side in (-1, 1):
        lapel = [
            (0.328, 0.272), (0.310, 0.248), (0.145, 0.248), (0.105, 0.420),
            (0.175, 0.625), (0.255, 0.788), (0.302, 0.788), (0.328, 0.762),
        ]
        _front_patch(tuxedo, [(side * x, y) for x, y in lapel], COAT_A_DELTA, 0.0030, MILK)
    back_coat = [
        (-0.326, 0.275), (-0.305, 0.250), (-0.045, 0.250), (0.000, 0.355),
        (0.045, 0.250), (0.305, 0.250), (0.326, 0.275), (0.326, 0.762),
        (0.300, 0.788), (-0.300, 0.788), (-0.326, 0.762),
    ]
    _back_patch(tuxedo, back_coat, COAT_A_DELTA, 0.0030, MILK)

    # 3. Calico bold asymmetric layered quilt patches across torso and back.
    calico = book.part("Cat_Coat_Calico", parent=root)
    _front_patch(
        calico,
        [(-0.325, 0.470), (-0.115, 0.435), (-0.065, 0.635), (-0.145, 0.786),
         (-0.300, 0.786), (-0.325, 0.760)],
        COAT_A_DELTA, 0.0030, MILK,
    )
    _front_patch(
        calico,
        [(0.110, 0.250), (0.305, 0.250), (0.325, 0.275), (0.325, 0.515),
         (0.165, 0.540), (0.085, 0.380)],
        COAT_B_DELTA, 0.0030, CREAM,
    )
    _front_patch(
        calico,
        [(0.055, 0.615), (0.295, 0.585), (0.325, 0.760), (0.298, 0.786),
         (0.095, 0.786)],
        COAT_A_DELTA, 0.0030, MILK,
    )
    _back_patch(
        calico,
        [(-0.322, 0.390), (-0.035, 0.365), (0.045, 0.625), (-0.085, 0.785),
         (-0.300, 0.785), (-0.322, 0.760)],
        COAT_A_DELTA, 0.0030, MILK,
    )
    _back_patch(
        calico,
        [(0.015, 0.255), (0.305, 0.255), (0.322, 0.280), (0.322, 0.625),
         (0.095, 0.585), (-0.025, 0.415)],
        COAT_B_DELTA, 0.0030, CREAM,
    )

    # 4. Tortoiseshell fragmented geometric speckles across torso and back.
    tortie = book.part("Cat_Coat_Tortie", parent=root)
    front_shards = (
        [(-0.295, 0.640), (-0.165, 0.610), (-0.145, 0.735), (-0.275, 0.755)],
        [(0.155, 0.545), (0.295, 0.525), (0.310, 0.665), (0.185, 0.680)],
        [(-0.275, 0.320), (-0.130, 0.295), (-0.105, 0.435), (-0.250, 0.460)],
        [(0.125, 0.290), (0.275, 0.275), (0.285, 0.395), (0.155, 0.415)],
        [(-0.085, 0.535), (0.055, 0.505), (0.085, 0.635), (-0.055, 0.665)],
        [(-0.075, 0.305), (0.065, 0.290), (0.075, 0.415), (-0.055, 0.435)],
    )
    for idx, shard in enumerate(front_shards):
        _front_patch(tortie, shard, COAT_A_DELTA, 0.0030, MILK if idx % 2 == 0 else CREAM)
    back_shards = (
        [(-0.275, 0.560), (-0.085, 0.535), (-0.055, 0.715), (-0.255, 0.745)],
        [(0.075, 0.470), (0.280, 0.450), (0.295, 0.645), (0.105, 0.675)],
        [(-0.245, 0.295), (-0.045, 0.280), (-0.025, 0.435), (-0.220, 0.455)],
        [(0.065, 0.275), (0.265, 0.275), (0.275, 0.395), (0.095, 0.410)],
    )
    for idx, shard in enumerate(back_shards):
        _back_patch(tortie, shard, COAT_A_DELTA, 0.0030, MILK if idx % 2 == 0 else CREAM)

    # 5. Tabby forehead M-mark and dorsal chevron stripes built via line().
    tabby = book.part("Cat_Coat_Tabby", parent=root)
    z_front_line = BASE_Z_FRONT - COAT_B_DELTA
    z_back_line = BASE_Z_BACK + COAT_B_DELTA
    # Forehead M-mark
    line(
        tabby,
        [(-0.150, 1.255), (-0.115, 1.390), (0.000, 1.295), (0.115, 1.390), (0.150, 1.255)],
        z_front_line, 0.026, MILK, depth=0.0024,
    )
    line(tabby, [(0.000, 1.428), (0.000, 1.315)], z_front_line, 0.022, MILK, depth=0.0024)
    # Cheek tabby stripes
    for side in (-1, 1):
        line(tabby, [(0.385, 1.125), (0.515, 1.155)], z_front_line, 0.020, MILK, side=side, depth=0.0024)
        line(tabby, [(0.405, 1.045), (0.535, 1.055)], z_front_line, 0.018, MILK, side=side, depth=0.0024)
    # Back dorsal spine stripe and three chevron ribs
    line(tabby, [(0.000, 0.765), (0.000, 0.305)], z_back_line, 0.032, MILK, depth=0.0024)
    for row_y in (0.675, 0.545, 0.415):
        line(
            tabby,
            [(-0.285, row_y - 0.042), (0.000, row_y + 0.030), (0.285, row_y - 0.042)],
            z_back_line, 0.026, MILK, depth=0.0024,
        )

    # 6. Siamese / colorpoint mask, ear-tip caps, and limb-tip mittens.
    pointed = book.part("Cat_Coat_Pointed", parent=root)
    mask_outline = _oval_points(0.0, 0.965, 0.345, 0.195, 20)
    _front_patch(pointed, mask_outline, COAT_A_DELTA, 0.0030, MILK)
    for side in (-1, 1):
        # Ear tip cap (placed above ear front/back at +-EAR_HALF_Z).
        tip_poly = [
            (side * (EAR_PIVOT_X - 0.065), EAR_PIVOT_Y + 0.205),
            (side * (EAR_PIVOT_X + 0.095), EAR_PIVOT_Y + 0.322),
            (side * (EAR_PIVOT_X + 0.135), EAR_PIVOT_Y + 0.175),
        ]
        pointed.cut(tip_poly, -EAR_HALF_Z - 0.0030, 0.0028, MILK, "Card", EDGE, MILK)
        pointed.cut(tip_poly, EAR_HALF_Z + 0.0002, 0.0028, MILK, "Card", EDGE, MILK)
        # Arm paw-tip mittens (arm front toe line at -0.0523, arm back at +0.0095).
        paw_poly = [
            (side * (0.298 + 0.030), 0.563 - 0.155),
            (side * (0.298 + 0.145), 0.563 - 0.148),
            (side * (0.298 + 0.136), 0.563 - 0.236),
            (side * (0.298 + 0.080), 0.563 - 0.246),
            (side * (0.298 + 0.025), 0.563 - 0.210),
        ]
        pointed.cut(paw_poly, -0.0548, 0.0024, MILK, "Card", EDGE, MILK)
        pointed.cut(paw_poly, 0.0119, 0.0024, MILK, "Card", EDGE, MILK)
        # Leg boot-tip socks (leg front toe line at -0.0349, leg back at +0.0310).
        boot_poly = [
            (side * (0.204 - 0.122), 0.265 - 0.155),
            (side * (0.204 + 0.122), 0.265 - 0.155),
            (side * (0.204 + 0.122), 0.265 - 0.236),
            (side * (0.204 + 0.100), 0.265 - 0.264),
            (side * (0.204 - 0.100), 0.265 - 0.264),
            (side * (0.204 - 0.122), 0.265 - 0.236),
        ]
        pointed.cut(boot_poly, -0.0374, 0.0024, MILK, "Card", EDGE, MILK)
        pointed.cut(boot_poly, 0.0334, 0.0024, MILK, "Card", EDGE, MILK)

    # 7. Back saddle and stylized origami heart patch.
    saddle = book.part("Cat_Coat_Saddle", parent=root)
    heart_saddle = [
        (0.000, 0.365), (0.245, 0.525), (0.275, 0.655), (0.195, 0.745),
        (0.085, 0.745), (0.000, 0.675), (-0.085, 0.745), (-0.195, 0.745),
        (-0.275, 0.655), (-0.245, 0.525),
    ]
    _back_patch(saddle, heart_saddle, COAT_A_DELTA, 0.0030, MILK)
    for side in (-1, 1):
        shoulder_tab = [
            (0.185, 0.788), (0.302, 0.788), (0.326, 0.762),
            (0.326, 0.675), (0.220, 0.695),
        ]
        _front_patch(saddle, [(side * x, y) for x, y in shoulder_tab], COAT_A_DELTA, 0.0030, MILK)

    # 8. Chest triangular bib.
    bib_tri = book.part("Cat_Bib_Triangle", parent=root)
    _front_patch(
        bib_tri,
        [(-0.255, 0.715), (0.255, 0.715), (0.000, 0.355)],
        BIB_DELTA, 0.0032, MILK, edge=PARCHMENT,
    )
    _front_patch(
        bib_tri,
        [(-0.265, 0.735), (0.265, 0.735), (0.245, 0.688), (-0.245, 0.688)],
        BIB_DELTA + 0.0026, 0.0024, CREAM, edge=PARCHMENT,
    )

    # 9. Chest rounded ascot bib with pleated collar bow.
    bib_ascot = book.part("Cat_Bib_Ascot", parent=root)
    ascot_body = [
        (-0.245, 0.715), (0.245, 0.715), (0.225, 0.565), (0.145, 0.480),
        (0.000, 0.455), (-0.145, 0.480), (-0.225, 0.565),
    ]
    _front_patch(bib_ascot, ascot_body, BIB_DELTA, 0.0028, MILK, edge=PARCHMENT)
    for side in (-1, 1):
        wing = [(0.000, 0.692), (0.125, 0.742), (0.135, 0.642)]
        _front_patch(
            bib_ascot, [(side * x, y) for x, y in wing],
            BIB_DELTA + 0.0024, 0.0022, CREAM, edge=PARCHMENT,
        )
    _front_patch(
        bib_ascot,
        [(-0.036, 0.718), (0.036, 0.718), (0.036, 0.666), (-0.036, 0.666)],
        BIB_DELTA + 0.0048, 0.0022, MILK, edge=PARCHMENT,
    )


def _build_face_features(book: Book, root: Part) -> None:
    eye_pivot_z = BASE_Z_FRONT - EYE_RIM_DELTA
    for side, suffix in ((1, "L"), (-1, "R")):
        eye = book.part(f"Cat_Eye{suffix}", at=(side * 0.230, 1.050, eye_pivot_z), parent=root)
        # Outer dark eye frame + inner white sclera disc.
        mark(eye, 0.0, 0.0, -0.0002, 0.056, 0.072, INK, depth=0.0024, n=14, edge=INK)
        mark(eye, 0.0, 0.0, -0.0026, 0.046, 0.061, MILK, depth=0.0022, n=14, edge=CREAM)

        iris = book.part(f"Cat_Iris{suffix}", at=(side * 0.230, 1.050, IRIS_Z_WORLD), parent=root)
        # Neutral MILK iris disc (tintable per eye for heterochromia) + slit pupil + glint.
        mark(iris, 0.0, 0.0, -0.0002, 0.036, 0.046, MILK, depth=0.0024, n=12, edge=CREAM)
        mark(iris, 0.0, 0.0, -0.0026, 0.015, 0.029, INK, depth=0.0022, n=10, edge=INK)
        mark(iris, -0.012, 0.015, -0.0050, 0.010, 0.012, MILK, depth=0.0020, n=8, edge=MILK)

    nose = book.part("Cat_Nose", at=(0.0, 0.940, NOSE_Z_WORLD), parent=root)
    nose_shield = [
        (-0.048, 0.026), (0.048, 0.026), (0.054, 0.014),
        (0.009, -0.028), (-0.009, -0.028), (-0.054, 0.014),
    ]
    cut(nose, nose_shield, -0.0002, 0.0030, NOSE_CORAL, edge=CARAMEL)
    # Classic W-shaped cat smile curve below the nose.
    line(nose, [(0.0, -0.026), (0.0, -0.048)], -0.0004, 0.011, INK, depth=0.0024)
    for side in (-1, 1):
        line(
            nose,
            [(0.0, -0.046), (0.028, -0.064), (0.064, -0.062), (0.090, -0.042)],
            -0.0004, 0.011, INK, side=side, depth=0.0024,
        )


def _build_keepsakes(book: Book, root: Part) -> None:
    # 1. Mini library card chest badge.
    card = book.part("Cat_Keepsake_Card", at=(0.135, 0.515, KEEPSAKE_Z_WORLD), parent=root)
    cut(card, [(-0.072, -0.054), (0.072, -0.054), (0.072, 0.054), (-0.072, 0.054)],
        -0.0004, 0.0036, CREAM, edge=EDGE)
    cut(card, [(-0.068, 0.026), (0.068, 0.026), (0.068, 0.050), (-0.068, 0.050)],
        -0.0030, 0.0024, BLUE, edge=NAVY)
    cut(card, [(-0.058, -0.036), (-0.014, -0.036), (-0.014, 0.012), (-0.058, 0.012)],
        -0.0030, 0.0024, MINT, edge=LAPIS)
    line(card, [(0.004, 0.004), (0.058, 0.004)], -0.0030, 0.008, INK, depth=0.0020)
    line(card, [(0.004, -0.016), (0.052, -0.016)], -0.0030, 0.007, CARAMEL, depth=0.0020)
    line(card, [(0.004, -0.034), (0.042, -0.034)], -0.0030, 0.007, CARAMEL, depth=0.0020)
    # Lanyard clip tab at top edge.
    cut(card, [(-0.016, 0.052), (0.016, 0.052), (0.012, 0.082), (-0.012, 0.082)],
        -0.0002, 0.0030, RED, edge=CARAMEL)

    # 2. Origami ginkgo leaf headpiece.
    leaf = book.part("Cat_Keepsake_Leaf", at=(-0.220, 1.385, KEEPSAKE_Z_WORLD), parent=root)
    ginkgo_fan = [
        (0.000, -0.015), (-0.095, 0.062), (-0.112, 0.132), (-0.052, 0.162),
        (0.000, 0.112), (0.052, 0.162), (0.112, 0.132), (0.095, 0.062),
    ]
    cut(leaf, ginkgo_fan, -0.0004, 0.0036, GINKGO_GOLD, edge=GINKGO_EDGE)
    line(leaf, [(0.000, -0.072), (0.000, -0.008)], -0.0002, 0.014, CARAMEL, depth=0.0030)
    for angle_x in (-0.052, 0.000, 0.052):
        tip_y = 0.095 if angle_x == 0.0 else 0.132
        line(leaf, [(0.000, 0.005), (angle_x, tip_y)], -0.0030, 0.007, CREAM, depth=0.0020)

    # 3. Five-petal red camellia headpiece (3-colored depth cycle prevents adjacent overlap).
    flower = book.part("Cat_Keepsake_Flower", at=(-0.330, 1.340, KEEPSAKE_Z_WORLD - 0.0010), parent=root)
    for side in (-1, 1):
        leaf_poly = [(-0.025, -0.015), (-0.125, 0.045), (-0.145, -0.025), (-0.055, -0.065)]
        cut(flower, leaf_poly, 0.0018, 0.0026, LEAF_GREEN, side=side, edge=LEAF_EDGE)
    petal_tiers = (0, 1, 2, 0, 1)
    for i in range(5):
        angle = tau * i / 5.0
        px = 0.062 * sin(angle)
        py = 0.064 * cos(angle)
        tier = petal_tiers[i]
        mark(
            flower, px, py, -0.0008 - 0.0022 * tier, 0.052, 0.054,
            CAMELLIA_DARK if i % 2 else CAMELLIA_LIGHT,
            depth=0.0020, n=10, edge=CAMELLIA_EDGE,
        )
    mark(flower, 0.0, 0.0, -0.0076, 0.032, 0.032, GOLD, depth=0.0022, n=10, edge=GINKGO_EDGE)

    # 4. Canteen little rice-spoon chest charm.
    spoon = book.part("Cat_Keepsake_Spoon", at=(-0.115, 0.545, KEEPSAKE_Z_WORLD), parent=root)
    spoon_outline = [
        (-0.014, 0.088), (0.014, 0.088), (0.018, -0.012),
        (0.048, -0.036), (0.054, -0.084), (0.032, -0.122),
        (-0.032, -0.122), (-0.054, -0.084), (-0.048, -0.036),
        (-0.018, -0.012),
    ]
    cut(spoon, spoon_outline, -0.0004, 0.0040, PARCHMENT, edge=CARAMEL)
    mark(spoon, 0.0, -0.075, -0.0030, 0.032, 0.030, CREAM, depth=0.0022, n=10, edge=EDGE)
    mark(spoon, 0.0, 0.070, -0.0030, 0.011, 0.011, RED, depth=0.0022, n=8, edge=CARAMEL)

    # 5. Origami little neckerchief bow.
    scarf = book.part("Cat_Keepsake_Scarf", at=(0.0, 0.675, KEEPSAKE_Z_WORLD), parent=root)
    band = [(-0.295, 0.034), (0.295, 0.034), (0.285, -0.034), (-0.285, -0.034)]
    cut(scarf, band, 0.0002, 0.0030, RED, edge=tint(RED, 0.35, INK))
    line(scarf, [(-0.275, -0.016), (0.275, -0.016)], -0.0024, 0.009, GOLD, depth=0.0020)
    for side in (-1, 1):
        # Origami bow wings
        bow = [(0.000, 0.000), (0.112, 0.056), (0.128, -0.048)]
        cut(scarf, bow, -0.0028, 0.0026, tint(RED, 0.12, ROSE), side=side, edge=RED)
        # Swallowtail hanging ends
        tail_ribbon = [(0.012, -0.022), (0.075, -0.030), (0.115, -0.145),
                       (0.068, -0.122), (0.036, -0.155)]
        cut(scarf, tail_ribbon, -0.0004, 0.0026, RED, side=side, edge=tint(RED, 0.35, INK))
    # Center knot
    cut(scarf, [(-0.032, 0.032), (0.032, 0.032), (0.032, -0.032), (-0.032, -0.032)],
        -0.0056, 0.0028, GOLD, edge=CARAMEL)


def _build_npc_merged_lod1(book: Book, root: Part) -> None:
    """Single compact merged mesh for distant campus cats (400..2,800 vertices)."""
    p = book.part("Cat_NpcMerged_LOD1", parent=root)

    # Torso (12-gon).
    torso = [
        (-0.330, 0.275), (-0.310, 0.245), (-0.155, 0.243), (0.155, 0.243), (0.310, 0.245),
        (0.330, 0.275), (0.330, 0.765), (0.304, 0.793), (0.150, 0.795),
        (-0.150, 0.795), (-0.304, 0.793), (-0.330, 0.765),
    ]
    cut(p, torso, BASE_Z_FRONT, CARD, MILK, edge=EDGE)

    # Head (36-gon smooth silhouette) plus cheek whiskers.
    head_outline = _oval_points(0.0, HEAD_CENTER_Y_WORLD, HEAD_RX, HEAD_RY, 36)
    cut(p, head_outline, BASE_Z_FRONT, CARD, MILK, edge=EDGE)
    for side in (-1, 1):
        for idx in range(2):
            wy = 0.955 - idx * 0.072
            slope = 0.026 if idx == 0 else -0.026
            whisker = [
                (0.515, wy - 0.009), (0.515, wy + 0.009),
                (0.652, wy + 0.007 + slope), (0.648, wy - 0.007 + slope),
            ]
            cut(p, whisker, -0.006, 0.012, INK, side=side, edge=INK)

    # Ears (6-gon outer + 3-gon inner paper tint).
    for side in (-1, 1):
        ear_world = [(side * EAR_PIVOT_X + x, EAR_PIVOT_Y + y) for x, y in _ear_outline(side)]
        p.cut(ear_world, -EAR_HALF_Z, EAR_HALF_Z * 2.0, MILK, "Card", EDGE, MILK)
        inner_tri = [
            (side * (EAR_PIVOT_X - 0.125), EAR_PIVOT_Y + 0.015),
            (side * (EAR_PIVOT_X + 0.062), EAR_PIVOT_Y + 0.195),
            (side * (EAR_PIVOT_X + 0.118), EAR_PIVOT_Y - 0.055),
        ]
        p.cut(inner_tri, -EAR_HALF_Z - 0.0028, 0.0024, CREAM, "Card", PARCHMENT, CREAM)

    # Arms (10-gon each).
    arm_local = [
        (-0.053, -0.014), (-0.040, 0.037), (-0.002, 0.054), (0.050, 0.037),
        (0.082, -0.015), (0.150, -0.155), (0.136, -0.236), (0.080, -0.246),
        (0.025, -0.210), (-0.022, -0.136),
    ]
    for side in (-1, 1):
        arm_world = [(side * (0.298 + x), 0.563 + y) for x, y in arm_local]
        p.cut(arm_world, -0.0485, 0.058, MILK, "Card", EDGE, MILK)

    # Legs (8-gon each, grounded at y=0).
    leg_local = [
        (-0.122, 0.004), (-0.096, 0.046), (0.079, 0.045), (0.124, 0.013),
        (0.124, -0.236), (0.102, -0.265), (-0.102, -0.265), (-0.124, -0.236),
    ]
    for side in (-1, 1):
        leg_world = [(side * (0.204 + x), 0.265 + y) for x, y in leg_local]
        p.cut(leg_world, -0.031, 0.062, MILK, "Card", EDGE, MILK)

    # Tail (12-gon simplified curve).
    tx, ty, tz = TAIL_ROOT
    tail_world = [
        (tx + 0.030, ty - 0.045), (tx - 0.145, ty - 0.032), (tx - 0.295, ty + 0.005),
        (tx - 0.435, ty + 0.085), (tx - 0.535, ty + 0.220), (tx - 0.570, ty + 0.345),
        (tx - 0.515, ty + 0.435), (tx - 0.425, ty + 0.435), (tx - 0.345, ty + 0.295),
        (tx - 0.265, ty + 0.175), (tx - 0.145, ty + 0.115), (tx + 0.030, ty + 0.095),
    ]
    p.cut(tail_world, tz - 0.014, 0.028, MILK, "Card", EDGE, MILK)

    # Simplified bib, eyes, brows, nose, and smile for crisp distant silhouette.
    _front_patch(p, [(-0.240, 0.715), (0.240, 0.715), (0.000, 0.365)], COAT_A_DELTA, 0.0028, CREAM, edge=PARCHMENT)
    for side in (-1, 1):
        mark(p, side * 0.230, 1.050, BASE_Z_FRONT - 0.0056, 0.048, 0.066, INK, depth=0.0024, n=22, edge=INK)
        mark(p, side * 0.230 - 0.013, 1.069, BASE_Z_FRONT - 0.0082, 0.014, 0.017, MILK, depth=0.0020, n=12, edge=MILK)
        mark(p, side * 0.230 + 0.016, 1.028, BASE_Z_FRONT - 0.0082, 0.006, 0.007, CREAM, depth=0.0020, n=8, edge=CREAM)
        brow = [
            (0.175, 1.150), (0.215, 1.168), (0.265, 1.166), (0.295, 1.154),
            (0.292, 1.142), (0.260, 1.152), (0.215, 1.154), (0.178, 1.140),
        ]
        cut(p, brow, BASE_Z_FRONT - 0.0056, 0.0024, INK, side=side, edge=INK)
    nose_poly = [(-0.048, 0.966), (0.048, 0.966), (0.054, 0.954), (0.008, 0.912), (-0.008, 0.912), (-0.054, 0.954)]
    p.cut(nose_poly, BASE_Z_FRONT - 0.0064, 0.0028, NOSE_CORAL, "Card", CARAMEL, NOSE_CORAL)
    for side in (-1, 1):
        line(
            p, [(0.0, 0.896), (0.030, 0.878), (0.072, 0.884)],
            BASE_Z_FRONT - 0.0066, 0.010, INK, side=side, depth=0.0022,
        )


def make() -> None:
    book = Book("CatAtelierParts")
    root = book.part("CatAtelier")
    _build_body(book, root)
    _build_head(book, root)
    _build_ears(book, root)
    _build_limbs(book, root)
    _build_tails(book, root)
    _build_coats_and_bibs(book, root)
    _build_face_features(book, root)
    _build_keepsakes(book, root)
    _build_npc_merged_lod1(book, root)
    book.save()
