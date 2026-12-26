"""A flight club tinkerer with a windmill rotor, acetate goggles and swept paper wings."""
from math import sin,cos,pi,tau
from reader_stock import (Reader, SIDES, INK, NAVY, GOLD, PAPER, WHITE, RED, BUTTER, HONEY, MINT,
                          frame, light, dark, cut, dot, line, rim, shell, barrel, petal, fold,
                          flash, gaze, smile, faces, diamond, strap)

SKIN='d68b62'
HAIR='352133'
DARK='492730'
BRONZE='994329'
LEATHER='b35831'
CARAMEL='dd8640'
SKY='51c9e1'
BLUE='227caa'
DEEP='164264'
ORANGE='ff7921'
SILVER='d8e6df'


def helmet(p):
    faces(p,SKIN,HAIR,False)
    # A shallow leather helmet cut with a broad opening below the brass goggles.
    shell(p,[(-171,224,85,140),(-134,289,125,139),(-47,322,155,126),(84,307,170,107),
             (172,290,169,82),(242,227,185,43),(273,141,131,28)],
          [BRONZE,LEATHER,LEATHER,BRONZE,LEATHER,BRONZE],n=16,flute=.07)
    cut(p,[(-210,96),(-116,120),(-39,77),(41,81),(118,109),(229,86),(182,154),(0,172),(-168,153)],
        -202,68,HAIR)
    # Asymmetrical locks swept across the forehead.
    for i,(x,y) in enumerate(((-221,18),(-164,54),(-121,24),(-50,36),(6,8),(57,40),(132,47),(177,16),(216,9))):
        petal(p,(x-57,145,-198),(x,y,-209),44 if i%2 else 51,17,HAIR,'542936')
    for s in SIDES:
        shell(p,[(-152,39,94,30,s*247),(-94,71,141,3,s*251),(11,75,168,1,s*241),
                (134,72,154,6,s*225),(205,41,127,3,s*196)],
              [LEATHER,BRONZE,LEATHER,BRONZE],n=12)
        petal(p,(s*222,76,-157),(s*220,-88,-181),39,19,HAIR,DARK)
        # Fold the earpiece into the side plane and add three little vents.
        frame(p,(s*286,-16,0),(0,-90*s,0))
        shell(p,[(-90,75,75,0),(-77,87,87,0),(-74,93,93,0),(-65,98,98,0),
                 (-59,109,109,0),(-46,118,118,0),(27,118,118,0),(42,103,103,0)],
              [BLUE,NAVY,NAVY,GOLD,GOLD,DARK,BRONZE])
        for j in range(3):
            line(p,[(-33,-23+j*22),(33,-23+j*22)],-94,10,DEEP)
        for i in range(8):
            a=tau*i/8
            dot(p,99*sin(a),99*cos(a),-70,5,PAPER,d=8,n=6)
        frame(p)
        # A white wing wraps outwards from the ear guard.
        for i in range(3):
            petal(p,(s*327,18-i*22,-88),(s*(445-27*i),133-i*43,-72),26,13,
                  PAPER if i!=2 else GOLD,SILVER if i!=2 else ORANGE)
        dot(p,s*317,-5,-106,36,GOLD,d=53,n=10)
        dot(p,s*317,-5,-111,19,ORANGE,d=8,n=10)
        # The strap connects to real brass bezels and several shades of blue glass.
        p.beam((s*289,79,-78),(s*182,135,-211),47,DARK)
        p.beam((s*287,97,-84),(s*189,149,-220),7,CARAMEL)
        x=s*116
        for j,(r,c) in enumerate(((117,DARK),(107,ORANGE),(102,GOLD),(91,INK),(83,BLUE),(73,SKY))):
            dot(p,x,166,-227-j*8,r,c,h=r*.84,n=18,d=64 if j==0 else 10)
        cut(p,[(x-68,147),(x-50,131),(x-23,117),(x+19,120),(x+59,146),
               (x+70,170),(x+30,156),(x-5,142),(x-39,140)],-269,6,'339ec0')
        cut(p,[(x-60,167),(x-51,193),(x-27,214),(x-5,219),(x-24,190),(x-43,166)],-272,6,'c2f3f4')
        line(p,[(x+8,202),(x-8,182)],-274,6,WHITE)
        dot(p,x+37,136,-274,7,MINT,n=8)
        line(p,[(72,22),(92,29),(127,41)],-201,12,HAIR,s)
        for u,v in ((50,-61),(64,-50),(40,-46)):
            dot(p,s*u,v,-199,4,BRONZE,n=6)
    dot(p,0,169,-258,18,GOLD,h=12,d=44,n=9)
    smile(p,-94,-201,'grin',1.21)
    # Seam and goggle strap continue around the nape.
    frame(p,(0,40,266),(0,180,0))
    for s in SIDES:
        p.beam((17*s,157,27),(17*s,0,-15),9,CARAMEL)
        p.beam((17*s,0,-15),(17*s,-134,18),9,CARAMEL)
        p.beam((0,20,-16),(129*s,20,-16),49,NAVY)
        p.beam((126*s,20,-16),(233*s,20,21),49,NAVY)
        p.beam((228*s,20,21),(295*s,20,131),49,NAVY)
    cut(p,[(-53,50),(53,50),(53,-11),(-53,-11)],-48,31,GOLD)
    cut(p,[(-38,39),(38,39),(38,0),(-38,0)],-51,8,DEEP)
    line(p,[(-29,26),(30,13)],-56,8,PAPER)
    frame(p)


def pinwheel(p):
    # The axle is a local Y hinge at the rotor centre. The strut stays on the helmet.
    for i in range(3):
        frame(p,(0,0,0),(0,120*i+20,0))
        p.flat([(17,-17),(105,-29),(183,-54),(221,-41),(225,2),(161,21),(69,11),(17,12)],
               4,14,ORANGE,edge=BRONZE,back=RED)
        p.flat([(161,-45),(183,-54),(221,-41),(225,2),(175,16)],7,5,PAPER,edge=PAPER)
        p.panel([(22,6,-15),(184,7,-46),(126,23,-3),(18,8,8)],(0,-4,0),GOLD)
        p.flat([(161,-45),(178,-48),(191,12),(175,16)],10,7,BLUE,edge=BLUE)
    frame(p)
    barrel(p,[(-33,28,28),(-8,47,47),(12,47,47),(48,24,24),(53,12,12)],
           [DEEP,NAVY,GOLD,ORANGE],n=10)


def glider(p):
    p.rod((-116,-160,-102),(-165,-145,-123),25,DARK,n=8)
    frame(p,(-174,-124,-131),(37,25,33))
    # Two sharp folds run toward the nose of an actual paper plane.
    for s in SIDES:
        p.panel([(0,83,-133),(s*138,-44,99),(s*34,-13,75)],(0,-7,0),PAPER,edge=GOLD,back=SILVER)
        p.panel([(0,83,-133),(s*34,-13,75),(0,-59,88)],(0,0,6),SKY,edge=BLUE,back=BLUE)
        p.panel([(s*85,0,21),(s*124,-38,93),(s*88,-26,80),(s*60,11,19)],(0,0,4),RED)
    p.beam((0,83,-133),(0,-60,88),8,ORANGE)
    frame(p)


def wings(p):
    p.rod((0,0,-85),(0,0,97),79,NAVY,n=12)
    for s in SIDES:
        fold(p,[(s*38,63,13),(s*199,108,33),(s*427,160,80),(s*371,59,87),(s*65,-49,55)],
             (s*198,43,27),PAPER,SILVER,29)
        fold(p,[(s*60,19,58),(s*385,77,103),(s*324,0,93),(s*81,-62,66)],
             (s*220,2,70),SKY,BLUE,17)
        fold(p,[(s*45,-10,31),(s*311,0,78),(s*246,-66,70),(s*53,-110,55)],
             (s*180,-37,46),PAPER,SILVER,22)
        for x in (280,309):
            p.beam((s*x,121,101),(s*(x-43),48,92),19,ORANGE)
        p.beam((s*84,58,52),(s*408,151,94),12,GOLD)
        p.beam((s*77,-75,65),(s*228,-51,88),13,RED)
    frame(p,(0,4,118),(0,180,0))
    for j,(r,c) in enumerate(((97,DEEP),(86,GOLD),(70,NAVY),(54,BLUE))):
        dot(p,0,0,-j*8,r,c,d=68 if j==0 else 10,n=16)
    flash(p,0,0,-31,49,PAPER,n=5,ratio=.51,d=11)
    dot(p,0,0,-35,12,ORANGE,n=8)
    frame(p)


def make():
    r=Reader('Pilot',ORANGE,NAVY,LEATHER,LEATHER,BLUE,DARK,eye=(-21,-198),crest=(0,356,0),
             flair=(0,-23,116),hem=185,arm=LEATHER)
    helmet(r.head)
    barrel(r.head,[(247,62,57),(284,49,51),(302,24,24),(349,18,18)],
           [DARK,GOLD,DEEP],n=10)
    gaze(r.eyes,96,25,35,HAIR)
    pinwheel(r.crest)
    glider(r.left)
    wings(r.flair)
    p=r.coat
    for s in SIDES:
        cut(p,[(0,42),(111,100),(147,66),(102,20),(30,-6)],-137,54,PAPER,s=s)
        strap(p,[(s*118,55,105),(s*135,106,56),(s*135,120,-39),
                 (s*135,83,-132),(s*65,-3,-153),(s*70,-124,-153)],29,11,DEEP)
        p.stroke([(s*135,83,-137),(s*65,-3,-159),(s*70,-124,-159)],5,SKY)
        cut(p,[(39,-35),(91,-35),(91,-68),(39,-68)],-161,16,GOLD,s=s)
        line(p,[(51,-52),(80,-52)],-165,12,NAVY,s)
    line(p,[(0,40),(0,-122)],-156,8,DARK)
    for k in range(5):
        line(p,[(-9,-11-k*22),(9,-11-k*22)],-161,5,BUTTER)
    barrel(p,[(-134,193,159),(-105,188,157)],[DARK],n=14)
    cut(p,[(-42,-103),(42,-103),(42,-138),(-42,-138)],-164,19,GOLD)
    cut(p,[(-28,-112),(28,-112),(28,-130),(-28,-130)],-169,11,LEATHER)
    r.save()


if __name__=='__main__':
    make()
