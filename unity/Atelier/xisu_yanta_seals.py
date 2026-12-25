"""Twenty original woodcut stamp dies for Xi'an International Studies University, Yanta Campus."""
from __future__ import annotations

from math import cos, pi, sin, tau

from PIL import Image

from campus_seals import _Die

XISU_YANTA_STAMPS: tuple[str, ...] = (
    "YantaMainGate",
    "Plaza",
    "FoundingStele",
    "HeritageMain",
    "YantaLibrary",
    "WutongWalk",
    "YantaDock",
    "YantaBridge",
    "HanCollege",
    "IntlCollege",
    "GoetheHall",
    "ExamCenter",
    "SilkPavilion",
    "BambooCourt",
    "YantaTeach2",
    "YantaAuditorium",
    "Track",
    "YantaDining",
    "ExpertHouse",
    "YantaNorthGate",
)


class XisuYantaDie(_Die):
    """Engrave 128x128 monochrome stamp dies for the twenty XisuYanta stops.

    Example::

        die = XisuYantaDie()
        impression = die.engrave("YantaMainGate")
        assert impression.mode == "L"
        assert impression.size == (640, 640)
    """

    def _knock(self, *xy: float) -> None:
        self.d.polygon(self.points(xy), 0)

    def _star(self, cx: float, cy: float, outer: float, inner: float, points: int = 4) -> None:
        coords: list[float] = []
        for k in range(points * 2):
            ang = -pi / 2 + k * pi / points
            radius = outer if k % 2 == 0 else inner
            coords.extend((cx + radius * cos(ang), cy + radius * sin(ang)))
        self.cut(*coords)

    def _lotus_pad(self, cx: float, cy: float, rx: float, ry: float, notch_deg: float) -> None:
        pts: list[float] = []
        steps = 28
        start = notch_deg + 16.0
        span = 328.0
        for i in range(steps + 1):
            ang = (start + span * i / steps) * tau / 360.0
            pts.extend((cx + rx * cos(ang), cy + ry * sin(ang)))
        pts.extend((cx, cy))
        self.cut(*pts)
        for offset in (75.0, 145.0, 215.0, 285.0):
            ang = (notch_deg + offset) * tau / 360.0
            self.line(cx, cy, cx + rx * 0.78 * cos(ang), cy + ry * 0.78 * sin(ang), w=1.2, ink=0)

    def _plane_leaf(self, cx: float, cy: float, scale: float) -> None:
        """Draw a broad five-lobed French plane-tree (Platanus) leaf with palmate venation."""
        # Hand-sculpted symmetrical palmate plane-tree silhouette with broad webbed lobes & crisp teeth.
        half_contour = (
            (0.00, -1.16),
            (0.11, -0.92),
            (0.22, -0.96),
            (0.20, -0.74),
            (0.35, -0.78),
            (0.32, -0.52),
            (0.56, -0.60),
            (0.64, -0.74),
            (0.84, -0.56),
            (0.76, -0.44),
            (1.06, -0.34),
            (0.82, -0.18),
            (0.92, -0.06),
            (0.62, 0.04),
            (0.86, 0.20),
            (0.60, 0.28),
            (0.66, 0.42),
            (0.34, 0.34),
            (0.16, 0.36),
            (0.00, 0.24),
        )
        pts: list[float] = []
        for x, y in half_contour:
            pts.extend((cx + x * scale, cy + y * scale))
        for x, y in reversed(half_contour[:-1]):
            pts.extend((cx - x * scale, cy + y * scale))
        self.cut(*pts)
        # Gracefully curved petiole stem descending toward the boulevard.
        self.line(
            cx,
            cy + scale * 0.20,
            cx - scale * 0.05,
            cy + scale * 0.50,
            cx + scale * 0.05,
            cy + scale * 0.78,
            w=2.8,
        )
        # Bold palmate veins carved in negative space from the cordate leaf base.
        base_x, base_y = cx, cy + scale * 0.16
        veins = (
            (0.00, -0.96, ((0.38, 0.20, -0.58), (0.64, 0.16, -0.78))),
            (0.86, -0.32, ((0.46, 0.64, -0.52), (0.72, 0.72, -0.14))),
            (-0.86, -0.32, ((0.46, -0.64, -0.52), (0.72, -0.72, -0.14))),
            (0.64, 0.20, ()),
            (-0.64, 0.20, ()),
        )
        for tx, ty, twigs in veins:
            vx, vy = cx + tx * scale, cy + ty * scale
            self.line(base_x, base_y, vx, vy, w=1.8, ink=0)
            for frac, bx, by in twigs:
                sx = base_x + (vx - base_x) * frac
                sy = base_y + (vy - base_y) * frac
                self.line(sx, sy, cx + bx * scale, cy + by * scale, w=1.25, ink=0)
            if tx == 0.0:
                for frac, bx, by in twigs:
                    sx = base_x + (vx - base_x) * frac
                    sy = base_y + (vy - base_y) * frac
                    self.line(sx, sy, cx - bx * scale, cy + by * scale, w=1.25, ink=0)

    def _yanta_main_gate(self) -> None:
        # Twin historic 1952 red-brick guard towers flanking a grand masonry arch.
        for side in (-1, 1):
            tx = 54.5 + side * 22.0
            # Hipped brick tower roof + glowing lantern finial.
            self.cut(tx - 9.5, 48, tx, 38.5, tx + 9.5, 48, tx + 7.5, 50, tx - 7.5, 50)
            self.bar(tx - 2.3, 35.0, tx + 2.3, 39.2)
            self.bar(tx - 1.0, 36.2, tx + 1.0, 38.1, 0)
            # Brick tower body with recessed niche window and masonry ticks.
            self.bar(tx - 7.5, 50, tx + 7.5, 84)
            self.bar(tx - 7.5, 53.5, tx + 7.5, 55.2, 0)
            self.bar(tx - 2.8, 60, tx + 2.8, 71, 0)
            self.spot(tx, 60, 2.8, 0)
            self.bar(tx - 6.0, 76, tx + 6.0, 77.6, 0)
        # Central arched gateway bridge and wrought-iron transom grille.
        self.bar(39.5, 46, 69.5, 51)
        self.bar(43.5, 47.6, 65.5, 49.4, 0)
        self.bar(39.5, 51, 69.5, 66)
        self.spot(54.5, 67, 12.2, 0)
        self.bar(42.3, 67, 66.7, 84, 0)
        self.arc(54.5, 67, 12.2, 180, 360, w=2.4)
        for dx in (-7.2, -2.4, 2.4, 7.2):
            self.line(54.5 + dx, 56.0, 54.5 + dx, 65.0, w=1.5)
        self.line(42.5, 65.0, 66.5, 65.0, w=2.0)
        # Sculpted vertical school-name stone monolith on the right foreground.
        self._knock(85.2, 86, 85.2, 51, 91.8, 46.8, 98.4, 51, 98.4, 86)
        self.cut(86.8, 86, 86.8, 52, 91.8, 48.5, 96.8, 52, 96.8, 86)
        for j in range(4):
            y = 55.5 + j * 6.5
            self.bar(90.6, y, 93.0, y + 4.1, 0)
        # Threshold steps and welcoming approach lines.
        self.bar(26, 84, 98, 87)
        self.line(48.5, 87, 41.0, 94, w=2.2)
        self.line(60.5, 87, 68.0, 94, w=2.2)

    def _plaza(self) -> None:
        # Rising sunburst rays across the ceremonial courtyard sky.
        cx, cy = 64.0, 72.0
        for deg in (-165, -146, -127, -108, -72, -53, -34, -15):
            rad = deg * tau / 360.0
            r0 = 15.0
            r1 = 36.0 if abs(deg + 90) in (37, 75) else 29.0
            self.line(cx + r0 * cos(rad), cy + r0 * sin(rad), cx + r1 * cos(rad), cy + r1 * sin(rad), w=2.1)
        self.arc(cx, cy, 13.0, 180, 360, w=2.6)
        # Ceremonial flagpole with billowing pleated banner.
        self.bar(61.5, 31, 66.5, 75, 0)
        self.line(64, 76, 64, 30.5, w=3.0)
        self.spot(64, 30.2, 2.5)
        self.cut(64, 33, 75, 31.5, 85, 35.5, 95, 33.5, 92, 46.5, 82, 48.0, 72, 44.5, 64, 46.5)
        self.line(69, 37.5, 79, 36.5, 88, 39.2, w=1.7, ink=0)
        self.line(69, 42.2, 79, 41.0, 87, 43.4, w=1.7, ink=0)
        # Stepped ceremonial plinth and sunburst courtyard paving arcs.
        self.bar(53, 75, 75, 78.5)
        self.bar(45, 79, 83, 82.5)
        self.bar(28, 84, 100, 87)
        for y, dx in ((90, 26), (94, 19)):
            self.line(64 - dx, y, 64 + dx, y, w=2.0)
        for s in (-1, 1):
            self.line(64 + s * 8, 87, 64 + s * 18, 95, w=1.9)

    def _founding_stele(self) -> None:
        # 1952 commemorative stele on a stepped granite plinth.
        self.cut(36, 48, 52, 37, 68, 48, 65, 51, 39, 51)
        self.bar(41, 51, 63, 81)
        # Carved border frame and inscribed strokes in negative space.
        self.line(44.2, 54.5, 59.8, 54.5, 59.8, 77.5, 44.2, 77.5, 44.2, 54.5, w=1.5, ink=0)
        for i, h in enumerate((13.0, 15.5, 14.0)):
            x = 48.0 + i * 4.0
            self.bar(x - 0.8, 58.0, x + 0.8, 58.0 + h, 0)
        # Stepped commemorative plinth and small floral collar.
        self.bar(35, 81.5, 69, 85)
        self.bar(29, 85.5, 75, 89)
        self.line(29, 92.5, 95, 92.5, w=2.2)
        # Star compass emblem rising to the upper right.
        cx, cy = 83.5, 48.0
        self.arc(cx, cy, 11.2, w=2.1)
        for deg in (45, 135, 225, 315):
            rad = deg * tau / 360.0
            self.line(cx + 5.5 * cos(rad), cy + 5.5 * sin(rad), cx + 12.2 * cos(rad), cy + 12.2 * sin(rad), w=1.8)
        self._star(cx, cy, 16.0, 3.6, 4)
        self.spot(cx, cy, 2.2, 0)
        # Delicate accent stars framing the founding sky.
        self._star(33, 39, 4.6, 1.5, 4)
        self._star(87, 74, 5.2, 1.7, 4)

    def _heritage_main(self) -> None:
        # Iconic 1952 Soviet-classic columned pediment hall and soaring clock spire.
        # Tall stepped clock tower and needle spire.
        self.line(64, 29.0, 64, 36.5, w=2.4)
        self.cut(59.5, 38.5, 64, 31.5, 68.5, 38.5)
        self.bar(57.5, 38.5, 70.5, 49.5)
        self.spot(64, 44.0, 4.3, 0)
        self.line(64, 44.0, 64, 40.8, w=1.4)
        self.line(64, 44.0, 66.8, 44.5, w=1.4)
        self.bar(55, 49.5, 73, 52.5)
        # Classical triangular pediment (fronton).
        self.cut(41, 61.5, 64, 51.5, 87, 61.5)
        self.line(48, 59.5, 64, 53.5, 80, 59.5, 48, 59.5, w=1.6, ink=0)
        self.bar(39, 61.5, 89, 64.2)
        # Six fluted classical columns across the central portico.
        for x in (44.0, 51.6, 59.2, 68.8, 76.4, 84.0):
            self.bar(x - 1.6, 64.2, x + 1.6, 83.5)
            self.bar(x - 2.3, 81.5, x + 2.3, 83.5)
        # Symmetrical heritage side wings with hipped roofs and tall windows.
        for side in (-1, 1):
            wx0 = 64 + side * 25
            wx1 = 64 + side * 39
            lo, hi = min(wx0, wx1), max(wx0, wx1)
            self.cut(lo, 65.5, (lo + hi) * 0.5, 60.0, hi, 65.5)
            self.bar(lo, 65.5, hi, 83.5)
            for dx in (3.5, 9.5):
                x = lo + dx
                self.bar(x, 68.5, x + 2.8, 73.5, 0)
                self.bar(x, 76.0, x + 2.8, 80.8, 0)
        # Stepped ceremonial base.
        self.bar(30, 84.0, 98, 87.0)
        self.bar(26, 88.5, 102, 91.5)

    def _yanta_library(self) -> None:
        # Grand vintage arched library window with rose fanlight mullions.
        cx, cy = 64.0, 53.0
        self.arc(cx, cy, 22.0, 180, 360, w=3.2)
        self.arc(cx, cy, 15.0, 180, 360, w=2.0)
        self.line(42, 53, 42, 70, w=3.2)
        self.line(86, 53, 86, 70, w=3.2)
        self.line(42, 53, 86, 53, w=2.4)
        self.line(42, 62, 86, 62, w=1.9)
        for x in (53, 64, 75):
            self.line(x, 53, x, 70, w=1.9)
        for deg in (-150, -120, -90, -60, -30):
            rad = deg * tau / 360.0
            self.line(cx, cy, cx + 21.5 * cos(rad), cy + 21.5 * sin(rad), w=1.7)
        # Knockout halo so the foreground leather volumes pop cleanly.
        self._knock(28, 66, 98, 66, 98, 93, 28, 93)
        # Bottom thick leather volume (pages facing right).
        self.bar(31, 80, 95, 91)
        self.bar(34.5, 82.6, 89.5, 88.4, 0)
        self.line(37, 84.7, 87, 84.7, w=1.4)
        self.line(37, 86.8, 87, 86.8, w=1.4)
        self.bar(31, 80, 37, 91)
        # Middle vintage hardcover spine with raised leather bands.
        self.bar(36, 69, 91, 79)
        for x in (44, 52, 76, 84):
            self.bar(x - 1.1, 69, x + 1.1, 79, 0)
        self.bar(58, 72.5, 70, 75.5, 0)
        # Bookmark ribbon hanging gracefully over the spine edge with clean halo.
        self._knock(77.4, 78.2, 85.6, 78.2, 85.6, 96.0, 81.5, 92.8, 77.4, 96.0)
        self.cut(79, 77, 84, 77, 84, 95, 81.5, 91.5, 79, 95)

    def _wutong_walk(self) -> None:
        # Sunlit boulevard perspective beneath a broad French plane-tree leaf.
        self.line(28, 86, 100, 86, w=2.2)
        self.line(54, 86, 44, 94, w=2.2)
        self.line(74, 86, 84, 94, w=2.2)
        self.line(64, 88, 64, 94, w=1.8)
        # Distant boulevard tree-line crowns framing the sunlit avenue horizon.
        for sx in (34, 94):
            self.spot(sx, 80.5, 3.6)
            self.line(sx, 82.5, sx, 86.0, w=1.8)
        # Warm afternoon sun beams peeking from the upper-right sky.
        for x0, y0, x1, y1 in ((86, 36, 94, 33), (89, 43, 98, 42), (88, 51, 96, 53)):
            self.line(x0, y0, x1, y1, w=2.0)
        # Broad 5-lobed French plane-tree leaf (Platanus) centered boldly.
        self._plane_leaf(63.0, 61.5, 25.5)

    def _yanta_dock(self) -> None:
        # White swan gliding smoothly across lotus pads and pond ripples.
        # Blooming lotus flower on slender stem to the right.
        self.line(88, 75, 91, 64, 92, 56, w=2.2)
        self.cut(92, 44, 95.5, 53, 92, 58, 88.5, 53)
        self.cut(84, 49, 91, 55, 90, 59, 84, 56)
        self.cut(100, 49, 93, 55, 94, 59, 100, 56)
        # Floating notched lotus pads along the waterline.
        self._lotus_pad(89.0, 75.5, 10.5, 5.0, 20.0)
        self._lotus_pad(35.0, 77.0, 9.5, 4.6, 155.0)
        # Graceful gliding white swan with arched neck and layered wing feathers.
        self._knock(36, 62, 49, 54, 75, 52, 79, 76, 42, 78)
        self.cut(40, 65, 49, 58, 68, 58, 79, 52, 75, 69, 66, 76, 49, 76, 42, 70)
        self.cut(52, 59, 65, 47, 74, 54, 66, 64)
        self.line(52, 60, 65, 48.5, w=1.9, ink=0)
        self.line(54, 64, 66, 56, 74, 55, w=2.0, ink=0)
        self.line(49, 69, 68, 69, 75, 62, w=1.9, ink=0)
        self.line(45, 64, 41, 54, 43, 44, 40, 38, 36, 39, w=5.2)
        self.spot(37.5, 39.5, 4.8)
        self.spot(36.0, 38.6, 1.4, 0)
        self.cut(33, 38.5, 26.5, 42, 34, 43.5)
        self.ripples(83)

    def _yanta_bridge(self) -> None:
        # Arched timber footbridge with glowing lanterns over pond waves.
        # Upper railing arc and timber deck arc.
        self.arc(64, 96, 44, 218, 322, w=3.0)
        self.arc(64, 98, 34, 214, 326, w=4.4)
        self.arc(64, 100, 29, 216, 324, w=2.2)
        # Vertical timber balustrade spindles along the span.
        for deg in range(224, 320, 11):
            rad = deg * tau / 360.0
            x0, y0 = 64 + 44 * cos(rad), 96 + 44 * sin(rad)
            x1, y1 = 64 + 34 * cos(rad), 98 + 34 * sin(rad)
            self.line(x0, y0, x1, y1, w=1.9)
        # Stone bridge abutments at both ends.
        self.cut(26, 79, 36, 73, 39, 79, 26, 79)
        self.cut(102, 79, 92, 73, 89, 79, 102, 79)
        # Twin glowing hexagonal lanterns perched above the central bridge posts.
        for side in (-1, 1):
            lx = 64 + side * 17.5
            self.line(lx, 54, lx, 38, w=2.5)
            self.bar(lx - 5.2, 36.5, lx + 5.2, 39.0)
            self.cut(lx - 4.2, 39.0, lx + 4.2, 39.0, lx + 5.2, 44.5, lx + 3.8, 49.0, lx - 3.8, 49.0, lx - 5.2, 44.5)
            self.bar(lx - 2.1, 41.2, lx + 2.1, 46.8, 0)
            self.line(lx, 41.2, lx, 46.8, w=1.2)
            # Subtle lantern glow ticks.
            self.line(lx + side * 7.8, 44.0, lx + side * 11.2, 44.0, w=1.5)
            self.line(lx + side * 6.8, 39.2, lx + side * 9.8, 37.2, w=1.5)
        self.ripples(83)

    def _han_college(self) -> None:
        # Sweeping Tang upturned eave, unrolled calligraphy scroll, and brush.
        # Tang double-curved eave canopy across the top.
        self.spot(64, 32.0, 2.2)
        self.line(27, 42.0, 34, 45.0, 64, 34.0, 94, 45.0, 101, 42.0, w=3.2)
        self.cut(33, 44.5, 64, 35.5, 95, 44.5, 90, 48.0, 38, 48.0)
        self.line(64, 36.5, 51, 48.0, w=1.6, ink=0)
        self.line(64, 36.5, 77, 48.0, w=1.6, ink=0)
        # Partially unrolled horizontal calligraphy handscroll.
        self.bar(31, 56, 36, 86)
        self.bar(32.6, 52.5, 34.4, 89.5)
        self.bar(88, 56, 93, 86)
        self.bar(89.6, 52.5, 91.4, 89.5)
        self.line(36, 58, 88, 58, w=2.5)
        self.line(36, 84, 88, 84, w=2.5)
        # Graceful vertical ink-brush calligraphy columns on the scroll paper.
        self.line(43, 63, 43, 78, w=2.3)
        self.line(40, 66.5, 47, 65.5, w=1.9)
        self.line(41, 72.5, 46.5, 72.0, w=1.9)
        self.line(52.5, 63.5, 52.5, 76.0, w=2.2)
        self.line(50, 69.0, 56, 67.5, 54.5, 75.5, w=1.9)
        # Tiny vermilion-style seal square at the left scroll margin.
        self.bar(76, 72, 82, 78)
        self.bar(77.8, 73.8, 80.2, 76.2, 0)
        # Diagonal Chinese calligraphy brush sweeping onto the scroll.
        self._knock(56, 79, 64, 70, 88, 41, 95, 46, 70, 76, 59, 82)
        self.line(69, 70, 90, 44, w=4.4)
        for t in (0.30, 0.62):
            bx = 69 + (90 - 69) * t
            by = 70 + (44 - 70) * t
            self.line(bx - 2.4, by - 1.9, bx + 2.4, by + 1.9, w=1.5, ink=0)
        # Crisp collar band and full tapered ink-dipped brush tip.
        self.line(66.5, 68.5, 71.5, 72.5, w=2.0, ink=0)
        self.cut(70.5, 71.5, 65.5, 67.5, 59.5, 74.5, 56.5, 81.5, 64.0, 78.5)
        self.line(62.5, 74.5, 66.5, 70.5, w=1.4, ink=0)

    def _intl_college(self) -> None:
        # Meridian globe paired with twin linked dialogue bubbles.
        gx, gy, r = 51.0, 58.0, 20.5
        self.arc(gx, gy, r, w=3.0)
        self.line(gx - r, gy, gx + r, gy, w=1.9)
        self.line(gx, gy - r, gx, gy + r, w=1.9)
        self.arc(gx - 21, gy, 30, -39, 39, w=1.9)
        self.arc(gx + 21, gy, 30, 141, 219, w=1.9)
        self.arc(gx, gy - 26, 29, 52, 128, w=1.8)
        self.arc(gx, gy + 26, 29, 232, 308, w=1.8)
        # Globe cradle arc and pedestal stand.
        self.arc(gx, gy, r + 4.5, 45, 195, w=2.4)
        self.line(gx, gy + r + 4.5, gx, 89, w=2.8)
        self.bar(gx - 12, 88, gx + 12, 91.5)
        # Upper dialogue bubble (with clean halo over globe edge).
        self._knock(61, 35, 99, 35, 99, 59, 73, 59, 64, 66, 64, 59, 61, 59)
        self.loop(63, 37, 34, 20, 5, 3)
        self.cut(68, 56, 64, 63, 75, 56)
        self.line(69.5, 56, 67, 60, w=1.8, ink=0)
        self.line(70, 44.5, 90, 44.5, w=2.2)
        self.line(70, 50.0, 84, 50.0, w=2.2)
        # Lower linked reply bubble.
        self._knock(66, 62, 98, 62, 98, 86, 91, 86, 91, 92, 82, 86, 66, 86)
        self.loop(68, 64, 28, 19, 5, 3)
        self.cut(89, 82, 92, 89, 82, 82)
        for x in (75.5, 82.0, 88.5):
            self.spot(x, 73.5, 2.2)

    def _goethe_hall(self) -> None:
        # European arched salon window, steaming porcelain coffee cup, and quill.
        # Tall arched mullioned window in the upper-left background.
        self.arc(48, 49, 15, 180, 360, w=2.6)
        self.line(33, 49, 33, 66, w=2.6)
        self.line(63, 49, 63, 66, w=2.6)
        self.line(33, 49, 63, 49, w=1.9)
        self.line(48, 34, 48, 62, w=1.8)
        self.line(33, 57, 63, 57, w=1.7)
        # Steaming European coffee cup on a saucer in the foreground.
        self._knock(32, 64, 76, 64, 76, 91, 32, 91)
        self.cut(36, 68, 66, 68, 64, 80, 58, 85, 44, 85, 38, 80)
        self.line(40, 73, 62, 73, w=1.8, ink=0)
        self.arc(65.5, 76, 6.2, -75, 80, w=2.8)
        self.bar(31, 86, 71, 89.5)
        self.line(37, 92, 65, 92, w=2.0)
        # Rising espresso steam wisps curling cleanly in front of the arched window.
        for sx in (43, 51, 59):
            self.line(sx, 65, sx - 2.6, 59, sx + 2.4, 53, sx, 48, w=4.4, ink=0)
            self.line(sx, 65, sx - 2.6, 59, sx + 2.4, 53, sx, 48, w=2.1)
        # Feathered European quill tilted diagonally on the right.
        self._knock(68, 84, 74, 68, 84, 42, 99, 35, 95, 58, 81, 76, 71, 86)
        self.cut(74, 72, 79, 53, 96, 38, 92, 57, 81, 70)
        self._knock(91, 49, 97, 46, 94, 52)
        self._knock(86, 59, 92, 57, 89, 63)
        self.line(76, 71, 93, 42, w=1.9, ink=0)
        self.line(69, 82, 76, 71, w=2.8)

    def _exam_center(self) -> None:
        # Lined answer sheet, hourglass timer, and sharpened exam pencil.
        # Upright lined answer sheet with circled answer bubbles.
        self.loop(30, 35, 39, 52, 3, 3)
        self.line(36, 44, 62, 44, w=2.4)
        for row, filled in enumerate((0, 2, 1, 3)):
            y = 52.5 + row * 7.5
            self.line(36, y, 44, y, w=1.9)
            for col in range(4):
                bx = 49.0 + col * 4.5
                if col == filled:
                    self.spot(bx, y, 1.8)
                else:
                    self.arc(bx, y, 1.7, w=1.3)
        # Hourglass timer standing firmly on the right.
        self._knock(69, 36, 97, 36, 97, 81, 69, 81)
        hx = 83.0
        self.bar(hx - 11.5, 38, hx + 11.5, 41.2)
        self.bar(hx - 11.5, 76.8, hx + 11.5, 80.0)
        self.line(hx - 9.2, 41.2, hx - 9.2, 76.8, w=2.0)
        self.line(hx + 9.2, 41.2, hx + 9.2, 76.8, w=2.0)
        self.line(hx - 7.5, 41.2, hx - 7.5, 47.5, hx - 1.5, 59.0, hx - 7.5, 70.5, hx - 7.5, 76.8, w=2.1)
        self.line(hx + 7.5, 41.2, hx + 7.5, 47.5, hx + 1.5, 59.0, hx + 7.5, 70.5, hx + 7.5, 76.8, w=2.1)
        # Upper and lower sand pyramids + falling trickle.
        self.cut(hx - 5.2, 49.0, hx + 5.2, 49.0, hx, 57.2)
        self.cut(hx, 67.0, hx - 6.0, 75.8, hx + 6.0, 75.8)
        self.line(hx, 59.5, hx, 66.5, w=1.4)
        # Sharpened exam pencil resting horizontally beneath the answer sheet.
        self._knock(36, 83.5, 92, 83.5, 92, 93.5, 36, 93.5)
        self.bar(46, 85.5, 84, 91.5)
        self.line(48, 88.5, 82, 88.5, w=1.4, ink=0)
        self.cut(46, 85.5, 37, 88.5, 46, 91.5)
        self.bar(85.5, 85.5, 90.0, 91.5)

    def _silk_pavilion(self) -> None:
        # Double-eave octagonal Chinese reading pavilion.
        self.spot(64, 31.2, 2.6)
        self.line(64, 31.2, 64, 36.0, w=2.2)
        # Upper sweeping upturned octagonal roof.
        self.line(38, 45.0, 42, 47.8, 64, 34.5, 86, 47.8, 90, 45.0, w=3.0)
        self.cut(41, 47.0, 64, 36.2, 87, 47.0, 82, 50.0, 46, 50.0)
        self.line(64, 37.0, 54, 50.0, w=1.7, ink=0)
        self.line(64, 37.0, 74, 50.0, w=1.7, ink=0)
        # Clerestory lattice band between eaves.
        for x in (49, 57, 71, 79):
            self.bar(x - 1.3, 50.0, x + 1.3, 54.5)
        # Broad lower sweeping double-eave roof.
        self.line(26, 61.5, 31, 64.5, 48, 54.5, 80, 54.5, 97, 64.5, 102, 61.5, w=3.2)
        self.cut(30, 63.5, 48, 54.5, 80, 54.5, 98, 63.5, 93, 66.8, 35, 66.8)
        self.line(52, 54.5, 44, 66.8, w=1.7, ink=0)
        self.line(76, 54.5, 84, 66.8, w=1.7, ink=0)
        # Four octagonal perimeter columns, curved balustrades, and hanging lantern.
        for x in (37, 50, 78, 91):
            self.bar(x - 1.9, 66.8, x + 1.9, 85.5)
        self.bar(39, 77.5, 48.5, 80.5)
        self.bar(79.5, 77.5, 89, 80.5)
        self.line(64, 66.8, 64, 71.5, w=1.8)
        self.spot(64, 74.5, 3.6)
        self.bar(62.8, 72.8, 65.2, 76.2, 0)
        # Two-tier octagonal stone plinth.
        self.bar(31, 85.5, 97, 88.8)
        self.bar(27, 90.5, 101, 93.5)

    def _bamboo_court(self) -> None:
        # Circular courtyard moon gate framed by tall jointed bamboo stalks.
        cx, cy, r = 64.0, 62.5, 25.5
        self.arc(cx, cy, r + 3.5, 145, 395, w=3.6)
        self.arc(cx, cy, r - 1.5, 148, 392, w=1.8)
        # Small tiled coping ridge above the moon gate and stepped sill below.
        self.line(48, 33.5, 64, 30.5, 80, 33.5, w=2.8)
        self.bar(36, 84.5, 92, 88.0)
        self.bar(31, 89.5, 97, 92.5)
        # Three slender jointed bamboo stalks rising across the courtyard opening.
        stalks = (
            (51.0, 84.5, 45.0, 34.0),
            (63.0, 84.5, 67.5, 32.0),
            (76.0, 84.5, 82.0, 41.0),
        )
        for x0, y0, x1, y1 in stalks:
            self.line(x0, y0, x1, y1, w=5.6, ink=0)
            self.line(x0, y0, x1, y1, w=3.2)
            for t in (0.24, 0.50, 0.76):
                nx = x0 + (x1 - x0) * t
                ny = y0 + (y1 - y0) * t
                self.line(nx - 3.6, ny, nx + 3.6, ny, w=2.1)
                self.line(nx - 2.6, ny + 1.5, nx + 2.6, ny + 1.5, w=1.1, ink=0)
        # Sharp sword-shaped bamboo leaves arching left and right.
        leaves = (
            (47.0, 52.0, -2.55, 14.0),
            (48.0, 54.0, -2.10, 12.0),
            (46.0, 42.0, -0.55, 13.0),
            (65.5, 47.0, -0.45, 15.0),
            (65.0, 49.0, -0.85, 12.5),
            (64.5, 60.0, -2.50, 13.0),
            (79.5, 57.0, -0.35, 14.0),
            (79.0, 59.0, 0.10, 12.0),
        )
        for bx, by, ang, length in leaves:
            ux, uy = cos(ang), sin(ang)
            vx, vy = -uy, ux
            self._knock(
                bx - 1.0 * ux,
                by - 1.0 * uy,
                bx + length * 0.42 * ux + 4.0 * vx,
                by + length * 0.42 * uy + 4.0 * vy,
                bx + (length + 1.5) * ux,
                by + (length + 1.5) * uy,
                bx + length * 0.42 * ux - 4.0 * vx,
                by + length * 0.42 * uy - 4.0 * vy,
            )
            self.cut(
                bx,
                by,
                bx + length * 0.42 * ux + 2.5 * vx,
                by + length * 0.42 * uy + 2.5 * vy,
                bx + length * ux,
                by + length * uy,
                bx + length * 0.42 * ux - 2.5 * vx,
                by + length * 0.42 * uy - 2.5 * vy,
            )

    def _yanta_teach2(self) -> None:
        # 1950s pitched red-brick teaching hall with three crisp dormer windows.
        # Pitched hip roof silhouette with carved horizontal tile ridges.
        self.cut(26, 56.5, 36, 40.5, 92, 40.5, 102, 56.5)
        self.line(35, 45.5, 93, 45.5, w=1.4, ink=0)
        self.line(31, 51.0, 97, 51.0, w=1.4, ink=0)
        # Three charming gable dormer windows punched across the roof slope.
        for dx in (45.0, 64.0, 83.0):
            self._knock(dx - 6.2, 55.5, dx - 6.2, 47.5, dx, 42.2, dx + 6.2, 47.5, dx + 6.2, 55.5)
            self.cut(dx - 5.2, 55.0, dx - 5.2, 48.0, dx, 43.5, dx + 5.2, 48.0, dx + 5.2, 55.0)
            self.bar(dx - 2.2, 49.0, dx + 2.2, 53.8, 0)
        # Cornice band and brick facade.
        self.bar(27, 57.0, 101, 59.8)
        self.bar(30, 59.8, 98, 85.0)
        # Upper and lower classroom windows flanking the central arched portal.
        for x in (36, 46, 56, 72, 82, 92):
            self.bar(x - 2.3, 63.0, x + 2.3, 70.0, 0)
        for x in (36, 46, 82, 92):
            self.bar(x - 2.3, 74.0, x + 2.3, 81.0, 0)
        # Central arched entrance portal with keystone detail.
        self.bar(58.0, 74.5, 70.0, 85.0, 0)
        self.spot(64.0, 74.5, 6.0, 0)
        self.bar(62.8, 64.5, 65.2, 68.0, 0)
        # Ground plinth and entrance steps.
        self.bar(26, 85.5, 102, 88.5)
        self.bar(48, 89.5, 80, 92.5)

    def _yanta_auditorium(self) -> None:
        # Vintage cinema marquee, swept velvet curtains, and 35mm film reel.
        # Retro cinema marquee crown with twinkling bulb dots.
        self.cut(40, 35.5, 64, 31.0, 88, 35.5, 88, 38.0, 40, 38.0)
        self.bar(29, 38.0, 99, 45.5)
        for i in range(7):
            self.spot(35.5 + i * 9.5, 41.7, 1.55, 0)
        # Swept velvet stage curtains framing left and right.
        for side in (-1, 1):
            x = 64 + side * 34
            self.cut(x, 45.5, x - 16 * side, 45.5, x - 11 * side, 59, x - 5 * side, 68, x - 13 * side, 84, x, 84)
            self.line(x - 3.5 * side, 49, x - 8 * side, 63, w=1.8, ink=0)
            self.bar(min(x, x - 9 * side), 66.5, max(x, x - 9 * side), 69.2, 0)
        # Vintage 35mm cinema film reel centered on the stage.
        cx, cy = 64.0, 63.5
        self.spot(cx, cy, 14.5)
        self.spot(cx, cy, 3.2, 0)
        for k in range(5):
            ang = -pi / 2 + k * tau / 5
            self.spot(cx + 8.3 * cos(ang), cy + 8.3 * sin(ang), 3.1, 0)
        # Perforated film strip unspooling cleanly across the stage apron.
        self.bar(31, 84.5, 97, 92.0)
        for i in range(8):
            fx = 34.5 + i * 7.8
            self.bar(fx, 86.4, fx + 4.4, 90.0, 0)

    def _track(self) -> None:
        # Vintage campus wooden grandstand overlooking nested oval running lanes.
        # Pitched grandstand canopy roof with twin festive corner pennants.
        self.cut(32, 44.5, 42, 36.0, 86, 36.0, 96, 44.5)
        self.line(42, 40.0, 86, 40.0, w=1.6, ink=0)
        for sx in (43.5, 84.5):
            self.line(sx, 36.5, sx, 29.8, w=1.8)
            self.cut(sx, 29.8, sx + 7.5, 32.3, sx, 34.8)
        # Support columns and tiered wooden spectator bleachers.
        for x in (36.5, 55.0, 73.0, 91.5):
            self.bar(x - 1.3, 44.5, x + 1.3, 58.5)
        for y in (48.5, 52.3, 56.0):
            self.line(36.5, y, 91.5, y, w=2.2)
        # Nested oval stadium running track lanes below the grandstand.
        self.loop(26, 61.5, 76, 30.5, 15.2, 3)
        self.loop(31.5, 66.0, 65, 21.5, 10.8, 2)
        self.loop(36.5, 70.5, 55, 12.5, 6.2, 2)
        # Crisp sprint finish-line ticks across the near straightaway.
        for dx in (-4.0, 4.0):
            self.line(64 + dx, 83.0, 64 + dx, 92.0, w=2.0)
        self.bar(61.5, 85.5, 66.5, 89.5)

    def _yanta_dining(self) -> None:
        # Steaming Yangrou Paomo bowl paired with a crisp Xi'an Roujiamo flatbread.
        # Ceramic spoon tucked into the paomo bowl on the left.
        self.line(31, 41, 44, 59, w=3.2)
        self.spot(31, 40.5, 3.6)
        # Heaped paomo bread cubes and savory garnishes crowning the bowl rim.
        for bx, by, r in ((43, 56.5, 4.0), (52, 54.5, 4.4), (62, 55.5, 4.2), (70, 57.0, 3.5)):
            self.spot(bx, by, r)
        # Deep traditional Yangrou Paomo ceramic bowl.
        self.cut(28, 59, 82, 59, 77, 73, 66, 84, 44, 84, 33, 73)
        self.line(33, 66.0, 77, 66.0, w=2.0, ink=0)
        for x in (43, 55, 67):
            self.spot(x, 74.5, 2.3, 0)
        self.bar(44, 85, 66, 89)
        # Rising aromatic broth steam curls.
        for sx in (45, 56, 67):
            self.line(sx, 50, sx - 2.6, 43, sx + 2.6, 37, sx, 31.5, w=2.2)
        # Crisp Xi'an Roujiamo flatbread pocket in foreground right (with clean halo).
        self.spot(87.0, 77.5, 14.2, 0)
        # Upper scored Baiji flatbread dome.
        self.cut(75, 76.5, 78, 69.0, 87, 66.0, 96, 69.0, 99, 76.5)
        self.arc(87, 72.5, 5.8, 195, 345, w=1.6, ink=0)
        # Savory shredded braised meat filling visible inside the crisp cleft.
        self.line(77.5, 78.8, 82.0, 77.4, 87.0, 79.4, 92.0, 77.4, 96.5, 78.8, w=2.5)
        # Lower flatbread base and serving plate line.
        self.cut(76.5, 81.5, 97.5, 81.5, 94.5, 86.8, 79.5, 86.8)
        self.line(74, 89.5, 100, 89.5, w=2.2)

    def _expert_house(self) -> None:
        # Brick hospitality villa with wrought-iron balcony and warm tea kettle.
        # Pitched brick villa roof and cozy chimney with warm smoke wisp.
        self.bar(34, 35, 40, 46)
        self.line(37, 33, 35, 29.5, 39, 27.5, w=1.6)
        self.cut(26, 50.5, 53, 35.5, 80, 50.5, 77, 53.0, 29, 53.0)
        self.bar(30, 53.0, 76, 84.5)
        # Second-floor arched balcony doors and wrought-iron railing.
        for x in (40.5, 53.0, 65.5):
            self.bar(x - 3.0, 57.5, x + 3.0, 66.5, 0)
            self.spot(x, 57.5, 3.0, 0)
        self.bar(32, 65.5, 74, 68.0)
        self.line(33, 65.5, 33, 72.0, w=2.2)
        self.line(73, 65.5, 73, 72.0, w=2.2)
        self.line(33, 71.5, 73, 71.5, w=2.2)
        for x in range(39, 70, 6):
            self.line(x, 66.5, x, 71.5, w=1.5)
        # Ground-floor arched entrance and warm flanking window.
        self.bar(36.0, 74.5, 43.0, 81.5, 0)
        self.bar(48.5, 74.5, 57.5, 84.5, 0)
        self.spot(53.0, 74.5, 4.5, 0)
        self.bar(26, 85.0, 78, 88.0)
        # Foreground right warm hospitality tea kettle with crisp silhouette halo.
        kx, ky = 84.5, 76.5
        self.spot(kx, ky + 1.0, 13.8, 0)
        self.arc(kx, ky - 5.5, 9.2, 185, 355, w=5.6, ink=0)
        self.line(kx - 7.0, ky + 1.0, kx - 13.5, ky - 4.0, kx - 15.0, ky - 8.5, w=5.6, ink=0)
        self.spot(kx, ky + 1.5, 10.2)
        self.bar(kx - 7.5, ky + 9.0, kx + 7.5, ky + 12.0)
        self.line(kx - 6.8, ky + 2.0, kx + 6.8, ky + 2.0, w=1.7, ink=0)
        self.spot(kx, ky - 9.0, 2.2)
        self.arc(kx, ky - 5.5, 8.8, 192, 348, w=2.4)
        # Graceful curved pouring spout and welcoming tea steam.
        self.line(kx - 8.5, ky + 1.0, kx - 14.0, ky - 3.8, kx - 15.4, ky - 8.2, w=2.5)
        self.line(kx - 16.0, ky - 11.2, kx - 17.8, ky - 15.8, kx - 14.6, ky - 20.2, w=4.2, ink=0)
        self.line(kx - 16.0, ky - 11.2, kx - 17.8, ky - 15.8, kx - 14.6, ky - 20.2, w=1.9)

    def _yanta_north_gate(self) -> None:
        # Tree-lined historic brick gate framing the 7-storey Giant Wild Goose Pagoda.
        # Framing historic gate piers and overhanging boulevard tree canopies.
        for side in (-1, 1):
            px = 64 + side * 32.0
            self.bar(px - 4.2, 60, px + 4.2, 85)
            self.bar(px - 5.6, 57, px + 5.6, 60)
            self.bar(px - 2.2, 52.5, px + 2.2, 57)
            self.bar(px - 1.0, 53.7, px + 1.0, 55.8, 0)
            # Overhanging leafy boughs framing the upper gate corners.
            self.spot(px - side * 1.0, 44.0, 7.6)
            self.spot(px - side * 8.5, 38.5, 5.6)
            self.line(px - side * 1.5, 45.0, px - side * 6.5, 40.0, w=1.4, ink=0)
        # Iconic 7-storey Tang Giant Wild Goose Pagoda rising in the open gateway.
        # Lotus-gourd spire finial at top.
        self.line(64, 28.8, 64, 34.2, w=2.2)
        self.spot(64, 31.8, 1.9)
        # Seven tapering square Tang storeys with crisp projecting eaves & niches.
        y = 34.6
        for tier in range(7):
            half_w = 5.2 + tier * 1.78
            eave_w = half_w + 2.6
            h = 4.6 + tier * 0.42
            # Projecting Tang eave cornice with crisp shadow separator line beneath.
            self.cut(64 - eave_w, y + 1.8, 64 - half_w + 0.5, y, 64 + half_w - 0.5, y, 64 + eave_w, y + 1.8)
            self.line(64 - half_w + 0.4, y + 2.1, 64 + half_w - 0.4, y + 2.1, w=1.1, ink=0)
            # Brick storey shaft.
            self.bar(64 - half_w, y + 2.3, 64 + half_w, y + h + 1.6)
            # Tiny arched Tang window niche down the centerline.
            if tier >= 1:
                nh = min(2.8, h * 0.52)
                self.bar(62.9, y + 2.8, 65.1, y + 2.8 + nh, 0)
            y += h + 1.7
        # Stepped pagoda podium and gateway threshold with perspective walk.
        self.bar(46, 80.5, 82, 84.5)
        self.bar(26, 85.0, 102, 88.2)
        self.line(54, 88.2, 45, 94.5, w=2.2)
        self.line(74, 88.2, 83, 94.5, w=2.2)

    def engrave(self, key: str) -> Image.Image:
        dies = {
            "YantaMainGate": self._yanta_main_gate,
            "Plaza": self._plaza,
            "FoundingStele": self._founding_stele,
            "HeritageMain": self._heritage_main,
            "YantaLibrary": self._yanta_library,
            "WutongWalk": self._wutong_walk,
            "YantaDock": self._yanta_dock,
            "YantaBridge": self._yanta_bridge,
            "HanCollege": self._han_college,
            "IntlCollege": self._intl_college,
            "GoetheHall": self._goethe_hall,
            "ExamCenter": self._exam_center,
            "SilkPavilion": self._silk_pavilion,
            "BambooCourt": self._bamboo_court,
            "YantaTeach2": self._yanta_teach2,
            "YantaAuditorium": self._yanta_auditorium,
            "Track": self._track,
            "YantaDining": self._yanta_dining,
            "ExpertHouse": self._expert_house,
            "YantaNorthGate": self._yanta_north_gate,
        }
        if key not in dies:
            raise ValueError(f"Missing seal for {key}")
        dies[key]()
        return self.page
