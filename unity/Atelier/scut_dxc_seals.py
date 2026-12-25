"""Twenty impressions, keyed by site so a reordered walk retains its illustrations."""
from campus_seals import _Die


class TownDie(_Die):
    def engrave(self, key):
        match key:
            case "SouthGate":
                self.line(23,83,34,53,54,45,84,45,103,83,23,83,w=4)
                self.windows(61)
                self.line(32,89,96,89)
            case "Arbor":
                for x in (38,90):
                    self.line(x,87,x,48,x-9,35,x,48,x+10,38)
                    self.arc(x,48,13)
                    self.line(x,67,64,58,x,89)
                self.line(64,65,64,76)
                self.line(64,84,64,94)
            case "Plaza":
                self._plaza()
            case "Library":
                self.book(88)
                for s in (-1,1):
                    self.line(64,53,64+s*12,51,64+s*30,40,64+s*30,52)
                    for x in (5,12,19,26):
                        self.bar(63+s*x,51-x/3,65+s*x,55)
            case "Music":
                self.line(48,80,48,44,85,34,85,69,w=5)
                self.line(48,52,85,42,w=4)
                for x,y in ((40,80),(77,69)):
                    self.spot(x,y,10)
            case "Forum":
                self._assembly()
            case "Moon":
                self.spot(59,54,22)
                self.spot(68,48,19,0)
                self.ripples()
            case "B5":
                self.loop(30,38,68,47,4)
                self.line(38,75,49,64,58,69,73,52,80,57,90,45)
                self.bar(61,84,67,90)
                self.bar(46,91,82,94)
            case "A1":
                self.loop(30,38,68,47)
                self.line(40,74,53,47,66,74,61,64,45,64)
                self.line(74,55,82,48,82,74,75,74,89,74)
                self.bar(29,88,99,91)
            case "Yun":
                for x,y in ((39,44),(66,35),(85,57)):
                    self.line(x,75,x,y)
                    self.cut(x,y,x+11,y+12,x,y+22,x-11,y+12)
                self.ripples()
            case "Bridge":
                self.arc(64,90,40,200,340,w=4)
                self.arc(64,90,29,200,340)
                self.ripples()
            case "Bank":
                self.line(24,61,45,83,83,83,104,61,64,76,24,61)
                self.line(40,66,64,38,88,66,64,76,64,38)
                self.ripples(88)
            case "Pavilion":
                self.cut(23,48,40,52,64,32,88,52,105,48,94,59,34,59)
                for x in (39,87):
                    self.bar(x-2,59,x+2,83)
                self.bar(32,82,96,86)
                self.ripples(89)
            case "Renhou":
                self.house()
                self.loop(55,67,18,21)
            case "E1":
                self.cut(24,50,64,31,104,50,64,66)
                self.line(41,62,41,76,64,84,87,76,87,62,64,72,41,62)
                self.line(99,52,99,77)
                self.spot(99,78,4)
            case "GradYard":
                self.line(28,37,28,91,28,47,65,51,100,47,100,91)
                self.line(43,48,43,79,82,79,82,49)
                self.line(43,70,82,70)
            case "Arena":
                self._basket(key)
            case "Track":
                self._field(key)
            case "Crossing":
                self._crossing()
            case "Meal1":
                self._food(key)
            case _:
                raise ValueError("Missing University Town seal for "+key)
        return self.page
