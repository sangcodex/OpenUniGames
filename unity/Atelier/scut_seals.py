"""Twenty dies for a walk from the brick gate to the kapok garden."""
from __future__ import annotations

from math import cos, sin, tau

from PIL import Image
from campus_seals import _Die


class ScutDie(_Die):
    def _piers(self):
        self.line(25, 53, 64, 35, 103, 53, w=4)
        self.line(29, 53, 29, 89, 99, 89, 99, 53, w=4)
        self.line(24, 53, 104, 53, w=4)
        for centre, radius in ((40, 10), (64, 12), (88, 10)):
            spring = 84
            arch = []
            for j in range(25):
                angle = 3.141592653589793*j/24
                arch.extend((centre-radius*cos(angle), spring-radius*sin(angle)))
            self.line(*arch, w=4)
            self.line(centre-radius, spring, centre-radius, 89, w=4)
            self.line(centre+radius, spring, centre+radius, 89, w=4)
        self.line(25, 94, 103, 94, w=3)

    def _stacks(self):
        # Splayed sun blades frame the trapezoidal skylight over the reading bay.
        self.line(21,39,107,39,100,73,28,73,21,39,w=4)
        for side in (-1,1):
            for i in range(5):
                self.line(64+side*(15+5*i),40,64+side*(4+5*i),72,w=3)
        self.bar(40,56,88,69,0)
        self.loop(41,57,46,10,pen=3)
        self.line(32,90,43,79,85,79,96,90,w=4)
        self.line(48,89,48,80,80,80,80,89,w=3)
        self.line(27,91,101,91,w=3)

    def _windows(self):
        for j in range(3):
            start = 38 if j != 1 else 28
            top = 39+j*15
            self.loop(start, top, 62, 14)
            for i in range(1, 8):
                x = start+8*i
                self.line(x, top+3, x, top+11, w=2)
        self.bar(42, 84, 46, 91)
        self.bar(82, 84, 86, 91)
        self.bar(37, 90, 91, 93)

    def _stairs(self):
        self.arc(64, 64, 33, w=4)
        for y, rise in ((47, 1), (78, -1)):
            for j in range(7):
                x = 43+j*6
                h = y+rise*2*j
                self.line(x, h, x+6, h, x+6, h+rise*2, w=2)
        self.line(42, 51, 80, 62, 42, 74, w=3)
        self.bar(77, 60, 94, 65)

    def _dial(self):
        self.cut(44, 43, 64, 29, 84, 43)
        self.loop(48, 44, 32, 47)
        self.arc(64, 60, 12)
        self.line(57, 56, 64, 60, 70, 53, w=2)
        for x in (57, 64, 71):
            self.bar(x-1, 76, x+1, 87)
        self.bar(42, 90, 86, 94)
        for x in (24, 88):
            self.line(x, 60, x+16, 60, w=2)
            self.line(x+4, 50, x+12, 53, w=2)

    def _gallery(self):
        self.cut(26, 51, 39, 40, 89, 40, 102, 51)
        for x in (32, 53, 75, 96):
            self.bar(x-2, 50, x+2, 75)
        for x in (43, 64, 85):
            self.line(x, 51, x, 57, w=2)
            self.spot(x, 61, 4)
        self.line(25, 70, 103, 70, w=2)
        self.bar(24, 74, 104, 78)
        self.ripples()

    def _ferry(self):
        self.cut(61, 33, 61, 64, 32, 64)
        self.line(68, 38, 68, 64, 89, 64, 68, 38)
        self.cut(27, 69, 101, 69, 87, 80, 41, 80)
        self.ripples(85)

    def _lesson(self):
        self.loop(29, 41, 70, 43, 3, 4)
        self.line(37, 58, 43, 55, 49, 67, 54, 48, 68, 48)
        self.line(58, 55, 65, 65, w=2)
        self.line(58, 65, 65, 55, w=2)
        self.spot(76, 55, 2)
        self.spot(87, 55, 2)
        self.arc(81, 58, 9, 17, 163, w=2)
        self.bar(75, 76, 91, 81)
        self.line(40, 89, 88, 89, w=4)

    def _gear(self):
        self.arc(64, 64, 26, w=6)
        self.arc(64, 64, 11, w=4)
        for i in range(10):
            a = tau*i/10
            self.line(64+24*cos(a), 64+24*sin(a), 64+33*cos(a), 64+33*sin(a), w=8)
            if i%2 == 0:
                self.line(64+10*cos(a), 64+10*sin(a), 64+21*cos(a), 64+21*sin(a))

    def _vein(self):
        self.line(41, 80, 37, 65, 44, 49, 59, 41, 91, 35, 91, 58, 86, 72, 77, 81,
                  59, 85, 41, 80, w=4)
        self.line(32, 91, 83, 44)
        for j in range(3):
            x, y = 49+10*j, 75-9*j
            self.line(x, y, x, y-16, w=2)
            self.line(x, y, x+16, y, w=2)

    def _shell(self):
        self.line(54, 85, 29, 60, 34, 48, 46, 44, 53, 36, 64, 38, 75, 36, 82, 44,
                  94, 48, 99, 60, 74, 85, 78, 91, 50, 91, 54, 85)
        for x in (36, 46, 55, 64, 73, 82, 92):
            self.line(64+(x-64)*.24, 84, x, 44+abs(x-64)*.43, w=2)
        self.bar(55, 84, 73, 87)

    def _chip(self):
        self.loop(39, 39, 50, 50, 4, 4)
        self.loop(48, 48, 32, 32)
        self.spot(57, 57, 3)
        self.line(76, 60, 65, 60, 65, 70, 53, 70, w=2)
        for k in range(5):
            x = 46+9*k
            for y, end in ((40, 30), (88, 98)):
                self.line(x, y, x, end)
                self.line(y, x, end, x)

    def _bus(self):
        self.loop(35, 38, 58, 48, 7, 4)
        self.loop(42, 49, 44, 20, 2)
        self.bar(52, 43, 76, 46)
        self.line(64, 51, 64, 66, w=2)
        self.bar(55, 76, 73, 79)
        for x in (45, 83):
            self.spot(x, 76, 4)
            self.bar(x-4, 86, x+4, 92)
        for x in (29, 99):
            self.bar(x-2, 53, x+2, 65)

    def _hoop(self):
        self.ball(65, 47, 15)
        self.line(29, 67, 99, 67, w=5)
        for x in (37, 50, 63, 76):
            self.line(x, 69, x+9, 89, x+13, 69, w=2)
        self.line(36, 69, 46, 91, 82, 91, 92, 69)
        self.line(29, 51, 37, 57, w=2)
        self.line(99, 51, 91, 57, w=2)

    def _laps(self):
        for i in range(3):
            h = 52-i*10
            self.loop(27+i*5, 38+i*5, 74-i*10, h, h//2)
        self.line(71, 37, 71, 51, w=4)
        self.line(49, 64, 79, 64, w=3)
        self.line(70, 56, 79, 64, 70, 72)

    def _shelf(self):
        for x, h, w in ((35, 46, 11), (47, 37, 12), (60, 44, 10)):
            self.loop(x, h, w, 39+44-h, 1)
            self.bar(x, h+7, x+w, h+10)
        self.line(71, 42, 82, 39, 94, 79, 83, 82, 71, 42)
        self.bar(28, 87, 100, 91)

    def _lamp(self):
        self.bar(37, 87, 91, 92)
        self.line(48, 87, 37, 63, 58, 43, w=5)
        self.arc(38, 63, 7)
        self.cut(53, 44, 65, 33, 89, 50, 65, 68)
        self.arc(77, 57, 8, 325, 500)
        for x, y in ((71, 73), (84, 69), (91, 62)):
            self.line(x, y, x+4, y+7, w=2)

    def _noodles(self):
        self.arc(64, 60, 32, 0, 180, w=4)
        self.bar(31, 58, 97, 63)
        self.bar(51, 91, 77, 95)
        self.line(41, 70, 87, 70, w=2)
        for x in (47, 54, 61):
            self.line(x, 60, x+3, 53, x, 44, x+4, 39, w=2)
        self.line(41, 43, 88, 32)
        self.line(42, 47, 92, 40)
        for x in (54, 64, 74):
            self.spot(x, 77, 2)

    def _pilot(self):
        self.line(28, 59, 99, 36, 79, 87, 59, 73, 49, 87, 48, 69, 28, 59, w=4)
        self.line(49, 86, 53, 69, 98, 37, 48, 69, w=2)
        self.line(53, 69, 61, 74)
        self.line(28, 79, 39, 73, w=2)
        self.line(34, 86, 41, 81, w=2)

    def _kapok(self):
        for k in range(5):
            a = tau*(k/5-.25)
            self.arc(64+21*cos(a), 64+21*sin(a), 15, w=4)
        self.spot(64, 64, 12, 0)
        self.spot(64, 64, 7)
        for k in range(10):
            a = tau*k/10
            self.line(64, 64, 64+15*cos(a), 64+15*sin(a), w=2)
            self.spot(64+15*cos(a), 64+15*sin(a), 2)

    def engrave(self, key: str) -> Image.Image:
        motifs = {
            "SouthGate": self._piers, "Stacks": self._stacks, "Core": self._windows,
            "D3": self._stairs, "Chime": self._dial, "CoreBridge": self._gallery,
            "Bank": self._ferry, "F3": self._lesson, "D1": self._gear, "C1": self._vein,
            "B1a": self._shell, "B1e": self._chip, "NorthGate": self._bus,
            "Arena": self._hoop, "Track": self._laps, "Cheng": self._shelf, "De": self._lamp,
            "D5Dining": self._noodles, "Create": self._pilot, "Grove": self._kapok,
        }
        motifs[key]()
        return self.page
