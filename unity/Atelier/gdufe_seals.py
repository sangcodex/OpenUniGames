"""Souvenirs of the Guangzhou walk, in the order of the plan."""
from math import sin, cos, tau
from campus_seals import _Die


class GdufeDie(_Die):
    def engrave(self, key):
        match key:
            case "RedWall":
                self.line(29,58,56,64,66,64,66,83,30,77,29,58)
                self.line(53,46,91,42,99,48,61,53,53,46)
                for x in (65, 90):
                    self.bar(x,53,x+4,84)
                for x in range(34,62,6):
                    self.bar(x,64+(x-34)/6,x+3,69+(x-34)/6)
            case "Kapok":
                for j in range(5):
                    a=j*tau/5
                    x,y=64+19*sin(a),64-19*cos(a)
                    self.arc(x,y,13)
                    self.line(64,64,x,y,w=2)
                self.spot(64,64,8)
            case "Bell":
                self.loop(46,32,36,63)
                self.arc(64,69,15)
                self.line(55,63,64,69,70,58)
                for x in (54,64,74):
                    self.loop(x-3,38,6,11,3,2)
            case "Lingyun":
                self.loop(38,33,28,56)
                self.loop(69,48,22,41)
                for y in range(40,85,8):
                    self.line(42,y,62,y,w=2)
                    if y>=56:
                        self.line(73,y,87,y,w=2)
            case "Gongxue":
                self.loop(29,43,70,43)
                self.line(30,59,98,59)
                for j,x in enumerate(range(37,97,9)):
                    self.line(x,44,x,84,w=2)
                    for y in (50,65+j%3*3,73+j%3*3):
                        self.spot(x,y,3.5)
            case "Debate":
                self._law()
            case "Business":
                self._management()
            case "Pomegranate":
                self.arc(64,69,23)
                self.line(55,47,51,34,63,40,73,33,72,47)
                for x,y in ((55,66),(66,58),(73,70),(60,78)):
                    self.spot(x,y,4)
            case "Caiyuan":
                for j,x in enumerate(range(35,93,6)):
                    self.line(x,42,x,72+j%3*3,w=2)
                self.line(33,41,95,41,w=4)
                self.line(36,61,92,61)
                self.ripples()
            case "Qiaoxin":
                self._crossing()
            case "Ferry":
                self.line(32,65,48,79,79,79,96,65,32,65)
                self.cut(61,33,61,60,38,60)
                self.cut(66,39,88,60,66,60)
                self.ripples()
            case "Books":
                for i in range(6):
                    self.bar(28+4*i,43+8*i,100-4*i,47+8*i)
                self.line(28,43,48,84,80,84,100,43)
            case "Square":
                self.cut(26,55,64,40,102,55,64,70)
                self.line(44,66,44,76,64,84,84,76,84,66)
                self.line(94,57,94,75,w=2)
                self.spot(94,76,3)
            case "NorthArch":
                self.line(29,81,34,54,42,46,83,46,94,54,99,81,29,81,w=4)
                self.windows(61)
            case "Industry":
                self.loop(37,35,54,57)
                for j in range(5):
                    self.line(45,j*9+46,82-j%2*10,j*9+46)
                self.line(55,69,63,77,86,50,w=5)
            case "Lide":
                self.book()
            case "Track":
                self._field(key)
            case "FirstMeal":
                self._food("EastFood")
            case "EastHouse":
                self._lounge("House5")
            case "Club":
                self._culture()
            case _:
                raise ValueError("Unknown campus stamp "+key)
        return self.page
