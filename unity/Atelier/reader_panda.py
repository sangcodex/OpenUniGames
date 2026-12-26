"""Darkroom club. A soft cap, bellows camera, film spool and instant prints."""
from math import tau,sin,cos
from reader_stock import (Reader, SIDES, GOLD, HONEY, BUTTER, INK, PAPER, WHITE, BLUSH, MINT, NAVY, SEA,
                          frame, light, dark, cut, dot, line, rim, shell, barrel, petal, fold,
                          flash, smile, diamond)

FUR='26253a'
CHARCOAL='3a3549'
CREAM='fff6e5'
SHADOW='ddd1c3'
CORAL='eb4960'
BERRY='ab2951'
PLUM='6f2542'
PINE='1c7475'
TURQ='38c6bb'
COAT='58c2ae'


def portrait(p):
    shape=[(1,.08),(.95,.47),(.71,.8),(.42,.96),(0,1),(-.42,.96),(-.71,.8),(-.95,.47),
           (-1,.08),(-1.03,-.31),(-.93,-.66),(-.66,-.87),(-.34,-.98),(0,-1),(.34,-.98),
           (.66,-.87),(.93,-.66),(1.03,-.31)]
    shell(p,[(-189,263,200,3),(-144,305,234,13),(-35,337,261,18),(96,317,252,21),
             (196,245,208,18),(247,139,126,17)], [CREAM,CREAM,'f5efde','ece2d5',SHADOW],pattern=shape)
    for s in SIDES:
        shell(p,[(-58,73,78,205,267*s),(-13,103,106,205,267*s),(41,111,113,205,267*s),
                 (103,83,88,205,267*s),(121,50,53,205,267*s)],
              [FUR,CHARCOAL,FUR,INK],n=14,flute=.04)
        shell(p,[(-70,39,44,199,264*s),(-64,57,61,204,267*s),(-50,69,73,205,267*s)],
              ['ac6972','5b4254'],n=14)
        # Ink patches lean away from the bridge of the nose.
        frame(p,(121*s,-13,-193),(0,0,s*33))
        dot(p,0,0,-1,73,FUR,h=96,d=9,n=16)
        dot(p,3*s,11,-3,63,CHARCOAL,h=79,n=14)
        frame(p)
        dot(p,205*s,-83,-197,37,BLUSH,h=19,n=10,d=11)
        for k in (-1,1):
            line(p,[(206+8*k,-75),(197+8*k,-88)],-200,5,'ffcfb6',s)
        line(p,[(73,83),(104,100),(128,97)],-195,10,FUR,s)
    shell(p,[(-244,54,45,-84),(-223,83,57,-83),(-187,101,66,-81)],
          [WHITE,CREAM],n=14)
    cut(p,[(-38,-54),(-21,-43),(21,-43),(38,-54),(24,-73),(0,-84),(-24,-73)],-253,18,FUR)
    dot(p,-12,-53,-257,8,'a8a2be',h=5,n=8)
    line(p,[(0,-79),(0,-96),(-21,-107),(-36,-99)],-247,7,FUR)
    line(p,[(0,-96),(19,-105),(34,-94)],-247,7,FUR)
    # A compact folded bamboo sprig tucked behind the ear.
    frame(p,(-238,123,-168),(0,23,20))
    line(p,[(-22,-54),(0,15),(38,63)],-5,10,PINE)
    petal(p,(-17,-32,-11),(-101,37,-16),31,13,'88ba4a','46a25d')
    petal(p,(-6,-4,-22),(10,97,-18),27,11,'99cb52','56a24c')
    petal(p,(0,4,-30),(83,58,-11),20,12,'bee958','45a769')
    dot(p,-11,-31,-42,20,GOLD,d=32,n=8)
    frame(p)


def cap(p):
    frame(p,(15,2,0),(0,10,-12))
    barrel(p,[(-34,206,192),(-18,218,196),(5,219,194),(26,243,216),
              (61,247,215,14,4),(100,218,174,24,3),(122,131,106,34,4),(128,53,65,27,5)],
           [PLUM,BERRY,CORAL,'e34261',CORAL,'ff6873',CORAL],n=16,flute=.065)
    p.rod((29,121,6),(41,159,5),17,BERRY,top=13)
    # Viewfinder patch on the cap band and gold pin on its left.
    dot(p,110,52,-217,49,PAPER,d=56,n=12)
    dot(p,110,52,-222,42,BERRY,d=8,n=12)
    flash(p,110,52,-227,34,GOLD,5,.49)
    for i in range(3):
        line(p,[(-54+23*i,28),(-41+23*i,39)],-219,8,CREAM)
    # A seam sweeps around the rear and breaks up the silhouette of the cap.
    p.beam((30,130,12),(65,110,137),8,BERRY)
    p.beam((65,110,137),(57,83,204),8,BERRY)
    p.beam((57,83,204),(35,12,207),8,BERRY)
    frame(p,(22,60,207),(0,180,-12))
    cut(p,[(-49,21),(47,21),(47,-29),(-49,-29)],-4,32,BERRY)
    for x in (-24,0,24):
        petal(p,(x-7,-12,-6),(x+7,8,-6),7,3,BUTTER,GOLD)
    frame(p)


def camera(p):
    for s in SIDES:
        p.beam((s*145,84,-10),(s*105,-5,-174),25,PLUM)
        p.beam((s*145,83,-17),(s*105,-3,-181),9,CORAL)
    for s in SIDES:
        cut(p,[(0,20),(92,96),(132,57),(104,11),(56,-5)],-128,60,MINT,s=s)
        line(p,[(0,18),(58,-5),(102,12)],-139,8,PINE,s)
        p.beam((s*120,61,-95),(s*97,-12,-184),26,PLUM)
    dot(p,0,42,-143,16,GOLD,d=34,n=9)
    # Machined shoulders, a leather body and concentric bevels around the lens.
    frame(p,(0,-64,-194),(7,0,0))
    outline=[(-137,57),(-122,72),(122,72),(137,57),(137,-62),(126,-73),(-126,-73),(-137,-62)]
    cut(p,outline,-20,107,FUR,edge='303549')
    cut(p,[(-137,44),(137,44),(137,-52),(-137,-52)],-25,19,'603741')
    cut(p,[(-137,51),(-137,69),(-125,81),(-59,81),(-45,103),(43,103),(60,80),(122,80),
           (137,68),(137,43),(-137,43)],-32,106,'fbe0ab',edge='c58854')
    cut(p,[(-126,-75),(124,-75),(134,-63),(-134,-63)],-29,42,'f7d292')
    cut(p,[(-40,63),(-31,88),(33,88),(41,63)],-37,14,INK)
    cut(p,[(-25,69),(-18,82),(22,82),(26,69)],-41,10,MINT)
    for x in (-94,92):
        p.rod((x,71,21),(x,96,21),25,FUR,n=10)
        p.rod((x,92,21),(x,102,21),22,GOLD,n=10)
    for j,(radius,col) in enumerate(((84,FUR),(75,'efca88'),(67,INK),(58,'82736a'),(52,INK),(45,'187e8d'),(36,'244672'))):
        dot(p,0,-6,-46-j*12,radius,col,d=18,n=18)
    flash(p,-8,3,-122,27,MINT)
    dot(p,18,-18,-124,8,WHITE,d=8,n=8)
    dot(p,102,13,-34,15,CORAL,d=12,n=9)
    for k in range(3):
        line(p,[(-119,-26+11*k),(-91,-26+11*k)],-30,5,GOLD)
    frame(p)


def print_photo(p):
    frame(p,(-142,-158,-146),(3,-11,-13))
    cut(p,[(-90,-97),(89,-97),(89,112),(-90,112)],-9,12,PAPER)
    cut(p,[(-76,-52),(75,-52),(75,99),(-76,99)],-13,5,SKY,back=SKY)
    dot(p,38,61,-17,22,'ffe89d',n=10)
    cut(p,[(-76,-52),(75,-52),(75,15),(42,30),(0,9),(-43,40),(-76,17)],-20,6,PINE)
    cut(p,[(-76,-52),(75,-52),(75,-23),(18,-4),(-51,-6),(-76,3)],-23,4,TURQ)
    cut(p,[(-36,-19),(-30,19),(-21,19),(-21,37),(-7,45),(12,38),(12,19),(23,19),(33,-19)],-26,7,PAPER)
    cut(p,[(-39,14),(-31,24),(25,24),(34,14)],-29,5,CORAL)
    for x in (-18,0,16):
        line(p,[(x,-15),(x,9)],-32,6,PLUM)
    line(p,[(-32,-70),(16,-70),(28,-66)],-12,4,BERRY)
    frame(p)
    dot(p,-67,-147,-178,23,FUR,d=56,n=10)


SKY='81d4e0'


def film(p):
    # A strip of exposed negatives unrolls round the spool in a loose S curve.
    frame(p,(0,-3,6),(0,180,0))
    p.rod((0,0,64),(0,0,-20),73,PLUM,n=10)
    for j,(r,colour) in enumerate(((110,INK),(100,'928b8c'),(90,'deb575'),(79,'f5dda1'))):
        dot(p,0,0,-66-j*7,r,colour,d=86 if j==0 else 9,n=16)
    for k in range(5):
        a=tau*k/5
        dot(p,52*sin(a),52*cos(a),-92,21,CHARCOAL,d=8,n=9)
    dot(p,0,0,-96,20,FUR,d=16,n=8)
    dot(p,0,0,-101,10,GOLD,d=8,n=8)
    path=[(44,-72,-39),(125,-90,-62),(203,-73,-68),(263,-38,-49),(321,-18,-14),(381,-31,22)]
    for i,((x,y,z),(u,v,w)) in enumerate(zip(path,path[1:])):
        def at(t,h,d=0):return (x+(u-x)*t,y+(v-y)*t+h,z+(w-z)*t+d)
        p.panel([at(0,51),at(1,51),at(1,-51),at(0,-51)],(0,0,6),INK)
        p.panel([at(.08,33,-3),at(.91,33,-3),at(.91,-33,-3),at(.08,-33,-3)],(0,0,11),
                [PINE,CORAL,HONEY,SEA,BERRY][i])
        for h in (-43,43):
            for t in (.08,.41,.74):
                p.panel([at(t,h-4,-4),at(t+.13,h-4,-4),at(t+.13,h+4,-4),at(t,h+4,-4)],(0,0,14),PAPER)
    frame(p)


def make():
    r=Reader('Panda',COAT,PAPER,PINE,CORAL,FUR,FUR,eye=(0,-201),crest=(0,222,-12),
             flair=(0,-31,127),hem=218,arm=PINE)
    portrait(r.head)
    p=r.eyes
    for s in SIDES:
        dot(p,108*s,0,-2,37,INK,h=43,n=14,d=12)
        dot(p,s*108-7,10,-7,15,PAPER,d=6,n=11)
        dot(p,s*108+15,-10,-7,6,MINT,d=6,n=7)
    cap(r.crest)
    camera(r.coat)
    print_photo(r.left)
    film(r.flair)
    r.save()


if __name__=='__main__':
    make()
