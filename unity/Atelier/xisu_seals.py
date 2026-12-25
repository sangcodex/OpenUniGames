"""Twenty original woodcut stamp dies for Xi'an International Studies University, Chang'an Campus."""
from __future__ import annotations

from math import cos, exp, pi, sin, tau

from PIL import Image

from campus_seals import _Die

XISU_STAMPS: tuple[str, ...] = (
    "EastGate",
    "Admin",
    "MottoStone",
    "Library",
    "NorthGate",
    "Qizhi",
    "DawnGarden",
    "Mingde",
    "TeachA",
    "TeachB",
    "TeachG",
    "TeachH",
    "CherryPlaza",
    "CherryGrove",
    "GinkgoWalk",
    "LabB",
    "Activity",
    "Track",
    "ZhongnanDining",
    "SouthGate",
)


class XisuDie(_Die):
    """Engrave 128x128 monochrome stamp dies for the twenty XisuChangan stops.

    Example::

        die = XisuDie()
        impression = die.engrave("EastGate")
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

    def _sakura(self, cx: float, cy: float, scale: float, rot: float = 0.0) -> None:
        self.spot(cx, cy, scale * 1.12, 0)
        profile = (
            (0.24, 0.0),
            (0.42, -0.17),
            (0.62, -0.28),
            (0.80, -0.29),
            (0.94, -0.19),
            (1.00, -0.09),
            (0.82, 0.0),
            (1.00, 0.09),
            (0.94, 0.19),
            (0.80, 0.29),
            (0.62, 0.28),
            (0.42, 0.17),
        )
        for i in range(5):
            ang = -pi / 2 + rot + i * tau / 5
            ux, uy = cos(ang), sin(ang)
            vx, vy = -uy, ux
            pts: list[float] = []
            for r, s in profile:
                pts.extend((cx + scale * (r * ux + s * vx), cy + scale * (r * uy + s * vy)))
            self.cut(*pts)
        self.spot(cx, cy, scale * 0.30, 0)
        self.spot(cx, cy, scale * 0.12)

    def _petal(self, cx: float, cy: float, size: float, ang: float) -> None:
        ux, uy = cos(ang), sin(ang)
        vx, vy = -uy, ux
        shape = (
            (-0.95, 0.0),
            (-0.35, -0.45),
            (0.45, -0.52),
            (0.95, -0.22),
            (0.68, 0.0),
            (0.95, 0.22),
            (0.45, 0.52),
            (-0.35, 0.45),
        )
        pts: list[float] = []
        for r, s in shape:
            pts.extend((cx + size * (r * ux + s * vx), cy + size * (r * uy + s * vy)))
        self.cut(*pts)

    def _ginkgo_leaf(self, px: float, py: float, ang: float, scale: float, *, halo: bool = False) -> None:
        ux, uy = cos(ang), sin(ang)
        vx, vy = -uy, ux

        def world(r: float, s: float) -> tuple[float, float]:
            return px + r * ux + s * vx, py + r * uy + s * vy

        def contour(pad: float) -> list[float]:
            pts: list[float] = []
            pts.extend(world(-pad * 0.8, 0.0))
            pts.extend(world(0.38 * scale, -(0.34 * scale + pad)))
            steps = 24
            for i in range(steps + 1):
                theta = -0.94 + 1.88 * i / steps
                cleft = 0.29 * exp(-((theta / 0.21) ** 2))
                rho = scale * (1.01 - cleft) + pad
                pts.extend(world(rho * cos(theta), rho * sin(theta)))
            pts.extend(world(0.38 * scale, 0.34 * scale + pad))
            return pts

        if halo:
            self._knock(*contour(2.3))
        self.cut(*contour(0.0))
        s0 = world(0.04 * scale, 0.0)
        s1 = world(-0.28 * scale, 0.05 * scale if halo else -0.05 * scale)
        s2 = world(-0.58 * scale, 0.16 * scale if halo else -0.16 * scale)
        self.line(s0[0], s0[1], s1[0], s1[1], s2[0], s2[1], w=2.5)
        for deg in (-39, -25, -13, 13, 25, 39):
            th = deg * tau / 360
            p0 = world(0.22 * scale * cos(th), 0.22 * scale * sin(th))
            p1 = world(0.79 * scale * cos(th), 0.79 * scale * sin(th))
            self.line(p0[0], p0[1], p1[0], p1[1], w=1.6, ink=0)

    def _east_gate(self) -> None:
        self.bar(26, 40, 102, 43)
        self.bar(28, 44, 100, 50)
        for i in range(6):
            x = 33 + i * 11.2
            self.bar(x, 46, x + 5.4, 48, 0)
        for x in (33, 42, 72, 80):
            self.bar(x - 2.2, 50, x + 2.2, 83)
            self.bar(x - 3.1, 50, x + 3.1, 53)
            self.bar(x - 3.1, 80, x + 3.1, 83)
        self.line(48, 83, 48, 56, 66, 56, 66, 83, w=2)
        self._knock(84.2, 86, 84.2, 53, 91.5, 48.8, 98.8, 53, 98.8, 86)
        self.cut(86, 86, 86, 54, 91.5, 50.5, 97, 54, 97, 86)
        for j in range(4):
            y = 57 + j * 6.2
            self.bar(90.2, y, 92.8, y + 3.8, 0)
        self.bar(26, 84, 101, 87)
        self.line(51, 87, 44, 94, w=2.2)
        self.line(63, 87, 70, 94, w=2.2)

    def _admin(self) -> None:
        self.bar(29, 56, 47, 79)
        self.bar(81, 56, 99, 79)
        self.bar(27, 53, 47, 55.5)
        self.bar(81, 53, 101, 55.5)
        self.bar(45, 48, 83, 79)
        self.bar(43, 45, 85, 47.5)
        self.bar(53, 41.5, 75, 45)
        for side in (-1, 1):
            for dx in (23.5, 30.0):
                x = 64 + side * dx
                self.bar(x - 1.8, 60, x + 1.8, 65, 0)
                self.bar(x - 1.8, 68.5, x + 1.8, 73.5, 0)
        for x in (49.5, 55.5, 72.5, 78.5):
            self.bar(x - 1.5, 52, x + 1.5, 68, 0)
        self.bar(53, 71, 58, 79, 0)
        self.bar(70, 71, 75, 79, 0)
        self.bar(61.5, 40.5, 66.5, 80, 0)
        self.line(64, 82, 64, 31.5, w=2.8)
        self.cut(64, 31.5, 81, 35.8, 64, 40)
        self.bar(56, 81, 72, 84)
        self.bar(50, 84, 78, 87)
        self.bar(31, 89, 97, 92)

    def _motto_stone(self) -> None:
        self.cut(31, 83, 28, 66, 36, 49, 51, 43, 64, 49, 73, 62, 70, 83)
        self.line(36, 49, 48, 62, 44, 83, w=2.1, ink=0)
        self.line(64, 49, 48, 62, 71, 68, w=2.0, ink=0)
        self.spot(38, 67, 3.5, 0)
        for i, h in enumerate((12, 14, 13, 11)):
            x = 52 + i * 4.1
            self.bar(x, 65, x + 1.8, 65 + h, 0)
        self.bar(27, 84, 75, 88)
        self.line(29, 92, 95, 92, w=2.2)
        cx, cy = 84.0, 45.0
        self.arc(cx, cy, 10.2, w=2.1)
        for deg in (45, 135, 225, 315):
            rad = deg * tau / 360
            self.line(cx + 5 * cos(rad), cy + 5 * sin(rad), cx + 11.5 * cos(rad), cy + 11.5 * sin(rad), w=1.8)
        self._star(cx, cy, 15.0, 3.4, 4)
        self.spot(cx, cy, 2.1, 0)
        for sx, sy, sr in ((34, 38, 5.0), (57, 34, 4.4), (88, 73, 5.4)):
            self._star(sx, sy, sr, sr * 0.32, 4)

    def _library(self) -> None:
        self.bar(53, 30.8, 75, 33.5)
        self.bar(29, 33.5, 99, 36.4)
        self.bar(33, 36.4, 95, 59.5)
        self.bar(50, 38.0, 78, 58.5, 0)
        for j in range(1, 5):
            y = 38.0 + j * 4.1
            self.line(50, y, 78, y, w=1.6)
        for x in (57, 64, 71):
            self.line(x, 38.0, x, 58.5, w=1.6)
        for j in range(5):
            y = 38.3 + j * 4.05
            for x in (37, 43, 82.6, 88.6):
                self.bar(x, y, x + 2.4, y + 2.5, 0)
        self._knock(33, 56.8, 51, 57.8, 64, 64.5, 77, 57.8, 95, 56.8, 95, 64, 33, 64)
        self.book(91)

    def _north_gate(self) -> None:
        self.bar(37, 44, 91, 47)
        self.bar(45, 47, 48, 50)
        self.bar(80, 47, 83, 50)
        self.bar(33, 50, 95, 56)
        self.bar(53, 52, 75, 54, 0)
        for x in (44, 84):
            self.bar(x - 3, 56, x + 3, 82)
        for x in (52, 76):
            self.bar(x - 1.2, 56, x + 1.2, 82)
        for x in (30, 98):
            self.spot(x, 59, 9.0, 0)
            self.spot(x, 50, 6.6, 0)
            self.spot(x, 59, 7.4)
            self.spot(x, 50, 5.2)
            self.bar(x - 1.5, 65, x + 1.5, 82)
            self.line(x, 65, x - 3, 59, w=1.5, ink=0)
            self.line(x, 63, x + 3, 58, w=1.5, ink=0)
        self.line(26, 82, 102, 82, w=3)
        self.line(57, 74, 44, 93, w=2.5)
        self.line(71, 74, 84, 93, w=2.5)
        self.line(64, 75, 64, 80, w=2)
        self.line(64, 85, 64, 93, w=2.4)

    def _qizhi(self) -> None:
        self.arc(64, 58, 27, 180, 360, w=4.2)
        self.arc(64, 58, 22, 196, 344, w=2.0)
        self.loop(30, 55, 11, 22, 4, 3)
        self.bar(40, 57, 44, 75)
        self.loop(87, 55, 11, 22, 4, 3)
        self.bar(84, 57, 88, 75)
        self.line(36, 77, 41, 88, 58, 90, w=3.0)
        self.spot(61, 90, 3.8)
        self.line(61, 88, 61, 92, w=1.5, ink=0)
        for x, amp in ((49, 4), (54, 9), (59, 15), (64, 19), (69, 13), (74, 8), (79, 4)):
            self.line(x, 64 - amp, x, 64 + amp, w=2.8)
            self.spot(x, 64 - amp, 1.4)
            self.spot(x, 64 + amp, 1.4)

    def _dawn_garden(self) -> None:
        self.spot(64, 32.5, 2.5)
        self.line(39, 44.5, 43, 47.5, 64, 34, 85, 47.5, 89, 44.5, w=3)
        self.cut(42, 46.5, 64, 35.5, 86, 46.5, 82, 49.5, 46, 49.5)
        self.line(64, 36.5, 54, 49.5, w=1.7, ink=0)
        self.line(64, 36.5, 74, 49.5, w=1.7, ink=0)
        for x in (49, 57, 71, 79):
            self.bar(x - 1.2, 49.5, x + 1.2, 53.5)
        self.line(27, 59.5, 32, 62.5, 49, 53.5, 79, 53.5, 96, 62.5, 101, 59.5, w=3)
        self.cut(31, 61.5, 49, 53.5, 79, 53.5, 97, 61.5, 93, 65, 35, 65)
        self.line(53, 53.5, 45, 65, w=1.7, ink=0)
        self.line(75, 53.5, 83, 65, w=1.7, ink=0)
        for x in (38, 51, 77, 90):
            self.bar(x - 2, 65, x + 2, 85.5)
        self.bar(40, 78.5, 49, 81.5)
        self.bar(79, 78.5, 88, 81.5)
        self.arc(64, 81.5, 6.5, 180, 360, w=2.4)
        self.line(64, 72.5, 64, 69, w=2)
        self.line(57.5, 74.8, 55, 72.5, w=2)
        self.line(70.5, 74.8, 73, 72.5, w=2)
        self.bar(32, 85.5, 96, 88.5)
        self.bar(28, 90.5, 100, 93.5)

    def _mingde(self) -> None:
        self.cut(38, 67, 48, 60, 73, 60, 89, 52, 84, 72, 71, 79, 48, 79, 40, 73)
        self.cut(52, 61, 69, 45, 82, 54, 71, 66)
        self.line(51, 62, 69, 46, w=2.0, ink=0)
        self.line(53, 66, 69, 56, 81, 55, w=2.2, ink=0)
        self.line(48, 71, 73, 71, 83, 63, w=2.0, ink=0)
        self.line(44, 65, 39, 55, 42, 44, 39, 38, 35, 39, w=5.6)
        self.spot(36.5, 39.5, 5.2)
        self.spot(35.0, 38.6, 1.45, 0)
        self.cut(32, 38.5, 25, 42, 33, 43.5)
        self.line(92, 78, 95, 42, w=2.0)
        self.bar(93.2, 47, 96.4, 57)
        self.line(92, 77, 98, 62, 100, 54, w=2.0)
        self.ripples(84)

    def _teach_a(self) -> None:
        self.bar(31, 36, 50, 43)
        self.bar(27, 43, 54, 84)
        for row in range(4):
            y = 47 + row * 8.5
            for col in (30.5, 38.5, 46.5):
                self.bar(col, y, col + 3.8, y + 4.8, 0)
        self.bar(75, 42, 102, 44.5)
        self.bar(77, 44.5, 101, 84)
        for row in range(4):
            y = 48.5 + row * 8.3
            for col in (81, 91):
                self.bar(col, y, col + 4.8, y + 4.8, 0)
        self.bar(53, 49, 78, 52.5)
        for x in (57.5, 62.5, 67.5, 72.5):
            self.bar(x, 52.5, x + 1.8, 55)
        self.bar(53, 55, 78, 59)
        self.arc(65.5, 71, 11.5, 180, 360, w=3.4)
        self.bar(26, 85, 102, 88)
        self.line(61, 88, 56, 94, w=2.2)
        self.line(70, 88, 75, 94, w=2.2)

    def _teach_b(self) -> None:
        self.bar(40.2, 68, 43.8, 89)
        self.spot(42, 89, 3.2)
        self.arc(42, 56, 9.0, 0, 180, w=3.4)
        self.bar(31.3, 37, 34.7, 56)
        self.bar(49.3, 37, 52.7, 56)
        self.arc(42, 46.5, 14.8, 195, 232, w=2.0)
        self.loop(58, 35, 40, 23, 6, 3)
        self.cut(65, 57, 61, 64.5, 72, 57)
        self.line(66.5, 57, 64, 61, w=2.0, ink=0)
        self.line(64, 46.5, 68, 46.5, 71, 39.5, 75, 53.5, 79, 39, 83, 52.5, 86.5, 43, 89.5, 46.5, 93, 46.5, w=2.3)
        self.loop(61, 65, 36, 21, 5, 3)
        self.cut(88, 85, 92, 91.5, 81, 85)
        for x in (72, 79, 86):
            self.spot(x, 75.5, 2.4)

    def _teach_g(self) -> None:
        self.book(90)
        self.bar(40, 63, 45.5, 68.5)
        self.bar(34, 34, 55, 36.8)
        self.bar(38.5, 36.8, 50.5, 42.2)
        for vx in (37, 52):
            self.spot(vx, 41, 4.4)
            self.spot(vx, 41, 1.7, 0)
        self.bar(38.5, 43.5, 50.5, 55)
        self.bar(41.5, 45, 43.2, 54, 0)
        self.bar(45.8, 45, 47.5, 54, 0)
        self._knock(61, 76, 67, 63, 74, 45, 96, 31, 92, 52, 78, 67, 65, 77)
        self.cut(68, 66, 74, 47, 94, 33, 90, 51, 77, 65)
        self._knock(89, 45, 95, 42, 92, 48)
        self._knock(83, 55, 89, 53, 86, 59)
        self.line(70, 65, 91, 36, w=2.0, ink=0)
        self.line(63, 75, 70, 65, w=2.8)

    def _teach_h(self) -> None:
        self.arc(53, 68, 28, 198, 338, w=3.2)
        self.arc(53, 68, 12, 198, 338, w=2.4)
        for i in range(7):
            rad = (200 + i * 22.6) * tau / 360
            self.line(53, 68, 53 + 27.5 * cos(rad), 68 + 27.5 * sin(rad), w=2.1)
        self.spot(53, 68, 3.6)
        self.spot(53, 68, 1.3, 0)
        self.line(81, 34, 90, 34, 90, 39, w=2.2)
        self.bar(85.5, 39, 94.5, 42)
        self.spot(90, 50, 8.2)
        for y in (46, 50, 54):
            self.line(83, y, 97, y, w=1.6, ink=0)
        self.bar(86, 58, 94, 61)
        self.line(90, 61, 90, 69, w=2.2)
        self.line(87.5, 68, 92.5, 68, w=1.8)
        self.loop(31, 75, 7, 15, 2, 3)
        self.bar(33.5, 72.5, 35.5, 92.5)
        self.loop(90, 75, 7, 15, 2, 3)
        self.bar(92.5, 72.5, 94.5, 92.5)
        self.line(38, 77, 90, 77, w=2.5)
        self.line(38, 88, 90, 88, w=2.5)
        for x in (46, 55, 64, 73, 82):
            self.line(x, 80, x, 85, w=2.2)

    def _cherry_plaza(self) -> None:
        profile = (
            (9.5, 0.0),
            (14.5, -6.2),
            (20.5, -10.5),
            (26.5, -11.2),
            (31.2, -7.4),
            (33.6, -3.5),
            (28.4, 0.0),
            (33.6, 3.5),
            (31.2, 7.4),
            (26.5, 11.2),
            (20.5, 10.5),
            (14.5, 6.2),
        )
        for i in range(5):
            deg = -90 + i * 72
            self.arc(64, 64, 33.4, deg + 24, deg + 48, w=2.0)
            ang = deg * tau / 360
            ux, uy = cos(ang), sin(ang)
            vx, vy = -uy, ux
            pts: list[float] = []
            for r, s in profile:
                pts.extend((64 + r * ux + s * vx, 64 + r * uy + s * vy))
            self.cut(*pts)
        self.spot(64, 64, 11.4, 0)
        for i in range(5):
            ang = -pi / 2 + i * tau / 5
            self.line(64 + 11 * cos(ang), 64 + 11 * sin(ang), 64 + 18.5 * cos(ang), 64 + 18.5 * sin(ang), w=1.8, ink=0)
        self.spot(64, 64, 3.0)
        for k in range(10):
            ang = -pi / 2 + k * tau / 10
            self.line(64 + 4.2 * cos(ang), 64 + 4.2 * sin(ang), 64 + 8.6 * cos(ang), 64 + 8.6 * sin(ang), w=1.5)
            self.spot(64 + 9.0 * cos(ang), 64 + 9.0 * sin(ang), 1.35)

    def _cherry_grove(self) -> None:
        self.line(27, 46, 46, 41, 64, 36, 86, 39, w=4.2)
        self.line(46, 41, 55, 49, w=2.8)
        self.line(64, 36, 74, 31, w=2.2)
        self.spot(76.5, 31, 2.8)
        self._sakura(67, 50, 13.5, 0.2)
        self._sakura(41, 55, 10.5, -0.35)
        for px, py, sz, rot in ((36, 76, 6.4, 0.5), (56, 72, 6.2, 0.8), (81, 67, 6.4, 0.4), (69, 86, 6.0, 0.9)):
            self._petal(px, py, sz, rot)
        self.line(31, 86, 43, 89, 55, 86, w=1.9)
        self.line(76, 78, 88, 81, 97, 78, w=1.9)

    def _ginkgo_walk(self) -> None:
        self._ginkgo_leaf(56, 65, -2.18, 33.0, halo=False)
        self._ginkgo_leaf(65, 72, -0.82, 31.5, halo=True)
        self.line(35, 92, 93, 92, w=2.2)

    def _lab_b(self) -> None:
        self.bar(28, 38, 76, 86)
        for i in range(6):
            x = 31 + i * 7.6
            self.bar(x, 40.8, x + 4.2, 44.8, 0)
            self.bar(x, 79.2, x + 4.2, 83.2, 0)
        self.bar(32, 47.5, 72, 76.5, 0)
        self.spot(52, 62, 11.8)
        self.spot(52, 62, 4.6, 0)
        for k in range(6):
            ang = k * tau / 6
            self.line(
                52 + 4.4 * cos(ang),
                62 + 4.4 * sin(ang),
                52 + 12.6 * cos(ang + 0.72),
                62 + 12.6 * sin(ang + 0.72),
                w=1.8,
                ink=0,
            )
        self.bar(83.5, 42, 94.5, 56)
        self.spot(89, 42, 5.5)
        self.spot(89, 56, 5.5)
        for y in (41, 45.5, 50):
            self.line(85, y, 93, y, w=1.6, ink=0)
        self.arc(89, 56, 9.0, 0, 180, w=2.5)
        self.bar(87.5, 65, 90.5, 86)
        self.bar(81, 86, 97, 89)

    def _activity(self) -> None:
        self.cut(28, 39, 64, 32, 100, 39, 100, 44, 28, 44)
        for cx, r in ((41, 8.0), (64, 10.5), (87, 8.0)):
            self.arc(cx, 44, r, 0, 180, w=2.3)
        for side in (-1, 1):
            x = 64 + side * 34
            self.cut(x, 44, x - 17 * side, 44, x - 11 * side, 58, x - 5 * side, 68, x - 13 * side, 84, x, 84)
            self.line(x - 3 * side, 48, x - 8 * side, 63, w=1.9, ink=0)
            self.bar(min(x, x - 9 * side), 66.5, max(x, x - 9 * side), 69.5, 0)
        self.line(48, 47, 56, 59, w=2.0)
        self.line(80, 47, 72, 59, w=2.0)
        self._star(64, 68, 12.2, 5.0, 5)
        self.bar(29, 85, 99, 89)
        for fx in (47, 64, 81):
            self.spot(fx, 87, 1.4, 0)
        self.line(39, 93, 89, 93, w=2.0)

    def _track(self) -> None:
        self.loop(25, 45, 78, 44, 22, 3)
        self.loop(30, 50, 68, 34, 17, 2)
        self.loop(35, 55, 58, 24, 12, 2)
        self.line(60, 79, 60, 89, w=2.0)
        self.arc(54, 67, 9.0, w=2.5)
        pent: list[float] = []
        for k in range(5):
            ang = -pi / 2 + k * tau / 5
            pent.extend((54 + 4.2 * cos(ang), 67 + 4.2 * sin(ang)))
            self.line(
                54 + 3.8 * cos(ang),
                67 + 3.8 * sin(ang),
                54 + 8.6 * cos(ang),
                67 + 8.6 * sin(ang),
                w=1.8,
            )
        self.cut(*pent)
        self.bar(70.8, 43, 75.2, 57, 0)
        self.line(73, 75, 73, 32, w=2.6)
        self.cut(73, 32, 91, 36.5, 73, 41.5)

    def _zhongnan_dining(self) -> None:
        self.cut(27, 59, 85, 59, 79, 73, 67, 84, 45, 84, 33, 73)
        self.line(33, 66.5, 79, 66.5, w=2.1, ink=0)
        for x in (44, 56, 68):
            self.spot(x, 74.5, 2.3, 0)
        self.bar(45, 85, 67, 89)
        self.line(59, 38, 95, 33, w=2.6)
        self.line(59, 43, 96, 40, w=2.6)
        self.line(64, 39, 62, 49, 65, 59, w=4.0)
        self.line(72, 39, 70, 49, 72, 59, w=4.0)
        for sx in (38, 49):
            self.line(sx, 55, sx - 3, 48, sx + 3, 41, sx, 34, w=2.2)
        self.spot(89, 81, 11.4, 0)
        self.cut(79, 80, 81, 74.5, 89, 72.5, 97, 74.5, 99, 80)
        self.cut(79.5, 82.2, 98.5, 82.2, 96, 87, 82, 87)
        self.line(78, 89, 100, 89, w=2.2)

    def _south_gate(self) -> None:
        self.bar(34, 37, 94, 40)
        self.bar(26, 41, 102, 47)
        self.bar(50, 43, 78, 45, 0)
        self.bar(30, 47, 36, 85)
        self.bar(92, 47, 98, 85)
        self.line(39, 69, 49, 54, 58, 63, 70, 50, 80, 61, 89, 54, w=2.5)
        self.line(70, 50, 66, 62, w=1.8)
        self.cut(38, 84, 47, 68, 56, 76, 66, 61, 77, 73, 84, 66, 90, 84)
        self.line(66, 61, 62, 84, w=2.1, ink=0)
        self.line(47, 68, 51, 84, w=1.8, ink=0)
        self.line(84, 66, 82, 84, w=1.8, ink=0)
        self.bar(26, 85, 102, 88)
        self.line(46, 92, 82, 92, w=2.2)

    def engrave(self, key: str) -> Image.Image:
        dies = {
            "EastGate": self._east_gate,
            "Admin": self._admin,
            "MottoStone": self._motto_stone,
            "Library": self._library,
            "NorthGate": self._north_gate,
            "Qizhi": self._qizhi,
            "DawnGarden": self._dawn_garden,
            "Mingde": self._mingde,
            "TeachA": self._teach_a,
            "TeachB": self._teach_b,
            "TeachG": self._teach_g,
            "TeachH": self._teach_h,
            "CherryPlaza": self._cherry_plaza,
            "CherryGrove": self._cherry_grove,
            "GinkgoWalk": self._ginkgo_walk,
            "LabB": self._lab_b,
            "Activity": self._activity,
            "Track": self._track,
            "ZhongnanDining": self._zhongnan_dining,
            "SouthGate": self._south_gate,
        }
        if key not in dies:
            raise ValueError(f"Missing seal for {key}")
        dies[key]()
        return self.page
