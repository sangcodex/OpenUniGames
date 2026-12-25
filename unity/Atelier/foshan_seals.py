"""Twenty impressions cut for the Sanshui walk, keyed by site rather than index."""
from math import cos, sin, pi, tau
from campus_seals import _Die


class FoshanDie(_Die):
    def engrave(self, key):
        match key:
            case 'EastArch':
                for h in (0,8):
                    self.line(*(v for i in range(33) for v in (31+2.1*i,81-h-26*sin(pi*i/32))),w=4)
                self.bar(27,70,52,82)
                for x in (32,37,42,47): self.spot(x,76,1.7,0)
            case 'EastWalk':
                self.line(27,67,101,67,w=5)
                for i in range(6): self.line(34+i*12,52,34+i*12,77)
                self.line(30,55,98,55)
                self.ripples()
            case 'Plaza':
                for j in range(5): self.line(27+j*4,86-j*5,100-j*4,86-j*5)
                self.arc(64,55,13)
                for a in range(7):
                    x,y=cos(a*pi/6),sin(a*pi/6)
                    self.line(64+17*x,55-17*y,64+23*x,55-23*y)
            case 'Library':
                self.loop(28,41,72,39)
                for j in range(4):
                    self.line(29,41+j*9,99,41+j*9)
                    for x in range(36+j%2*6,98,14): self.line(x,41+j*9,x,50+j*9)
                for x in range(55,75,6): self.line(x,41,x,80,w=2)
                self.ripples(84)
            case 'Tuoxin':
                for x in (42,64,86):
                    self.arc(x,65,11,180,360)
                    self.line(x-11,64,x-11,82,x+11,82,x+11,64)
                self.cut(28,50,38,40,90,40,100,50)
                self.line(55,41,64,31,73,41)
            case 'Pier':
                self.line(31,67,49,80,79,80,98,67,68,70,58,70,31,67)
                self.cut(41,66,61,37,62,67)
                self.line(65,66,65,38,86,65,65,66)
                self.ripples(85)
            case 'StoneSpan':
                for y in (54,62):
                    self.line(*(v for i in range(29) for v in (29+i*2.5,y+16*((i-14)/14)**2)))
                for i in range(7):
                    x,y=34+i*10,53+12*((i-3)/3)**2
                    self.line(x,y,x,y-12)
                    self.spot(x,y-12,2.5)
                self.ripples(80)
            case 'Lixue':
                self.loop(32,39,64,48)
                for j in range(1,5): self.line(33,39+j*9,94,39+j*9,w=2)
                for x in (45,65,83): self.line(x,40,x,85)
                self.line(73,31,82,31,82,51,78,47,73,51,73,31)
            case 'Heart':
                self.line(*(v for i in range(61) for a in [i*tau/60] for v in
                           (64+31*sin(a)**3,58-1.8*(13*cos(a)-5*cos(2*a)-2*cos(3*a)-cos(4*a)))),w=4)
                for i in range(6): self.spot(64+8*cos(i*tau/6),62+8*sin(i*tau/6),3)
            case 'QinWalk':
                self.line(36,68,54,61,68,62,72,55,64,45,67,38,74,36,92,42,74,42,72,45,81,56,76,67,57,72,36,68)
                self.spot(72,39,2)
                self.line(62,72,60,81,54,84,69,85,69,71)
                self.ripples(89)
            case 'Mall':
                self.line(42,48,48,92,80,92,85,48,42,48,37,43,90,43,85,48)
                self.line(66,43,71,30,84,30)
                self.arc(65,68,13)
                for j in range(6): self.line(65,68,65+12*cos(j*tau/6),68+12*sin(j*tau/6),w=2)
            case 'Tongxin':
                for x in (32,74):
                    self.loop(x,36,22,53)
                    for j in range(4): self.line(x+6,42+6*j,x+16,42+6*j,w=2)
                self.bar(28,67,100,74)
                for i in range(3): self.line(58-i*2,79+5*i,70+i*2,79+5*i,w=2)
            case 'MealTwo':
                self.arc(64,60,30,0,180)
                self.line(34,60,94,60,94,66,34,66,34,60)
                for i in range(4): self.line(46+10*i,57,51+10*i,48,46+10*i,39,w=2)
            case 'Plum':
                for i in range(5):
                    a=tau*i/5
                    self.arc(64+18*sin(a),65-18*cos(a),13)
                self.spot(64,65,6)
            case 'MealOne':
                for i in range(3):
                    x=35+i*13
                    self.arc(x,70+i*6,7)
                    self.line(x-5,65+i*6,x+26,39+i*6,x+37,45+i*6,x+5,75+i*6)
                self.line(35,83,67,95,98,68)
            case 'WestGate':
                self.bar(27,45,101,53)
                for x in (34,76):
                    self.loop(x,52,18,33)
                    self.line(x+4,64,x+14,64)
                self.line(55,84,72,84)
            case 'Track': self._field(key)
            case 'LitCourt': self._basket('WestGym')
            case 'YouweiNine':
                self.book(92)
                self.arc(64,44,12)
                self.line(76,43,64,63,w=4)
            case 'MealThree':
                self.cut(36,56,64,42,92,56,64,68)
                self.line(47,64,47,75,64,82,81,75,81,64,93,57,93,77)
                self.spot(93,80,3)
                self.line(43,88,84,88)
            case _: raise ValueError('Missing Foshan stamp '+key)
        return self.page
