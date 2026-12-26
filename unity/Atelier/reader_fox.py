"""Campus post. Triangular facets, an airmail satchel, a wax seal and a white-tipped brush."""
from math import sin,cos,tau
from reader_stock import (Reader, SIDES, INK, NAVY, GOLD, PAPER, WHITE, RED, WINE, BUTTER, HONEY,
                          frame, light, dark, cut, dot, line, rim, shell, barrel, petal, fold, rings,
                          flash, gaze, smile, diamond, strap)

RUSSET='e45527'
FUR='ff8235'
GINGER='ff9d47'
EMBER='ae3425'
STOUT='52233a'
BLUE='20518a'
INKBLUE='1c3159'
SKY='579dc4'
SALMON='ff9784'


def letter(p,x,y,z,w,seal=True):
    h=w*.66
    def xy(pts):return [(x+u*w,y+v*h) for u,v in pts]
    cut(p,xy([(-1,1),(1,1),(1,-1),(-1,-1)]),z,10,PAPER,edge='e6bb7d')
    cut(p,xy([(-1,.93),(0,-.41),(1,.93)]),z-3,4,'cea475')
    cut(p,xy([(-1,1),(0,-.26),(1,1)]),z-6,4,WHITE)
    for s in SIDES:
        for k in range(4):
            a=-.85+k*.45
            cut(p,xy([(s*.83,a),(s*.99,a+.13),(s*.99,a+.32),(s*.83,a+.19)]),z-9,3,RED if k%2 else BLUE)
    if seal:
        dot(p,x,y-h*.12,z-12,w*.235,WINE,h=w*.24,d=9,n=10)
        dot(p,x,y-h*.10,z-16,w*.19,RED,d=6,n=10)
        flash(p,x,y-h*.10,z-20,w*.11,BUTTER,n=4)


def portrait(p):
    shape=[(1,.03),(.83,.39),(.72,.79),(.4,.97),(0,1),(-.4,.97),(-.72,.79),(-.83,.39),
           (-1,.03),(-1.13,-.3),(-.78,-.60),(-.38,-.86),(0,-1),(.38,-.86),(.78,-.60),(1.13,-.3)]
    shell(p,[(-169,255,181,8),(-121,304,222,18),(5,308,234,24),(124,254,193,22),(205,146,127,18)],
          [FUR,RUSSET,RUSSET,EMBER],pattern=shape,flute=.025)
    for s in SIDES:
        # Hollow folded ears, dark tip over coral and cream.
        verts=[(s*81,143,-52),(s*149,252,-70),(s*301,365,27),(s*324,214,58),
               (s*308,80,35),(s*200,56,-14)]
        fold(p,verts,(s*234,161,-98),FUR,RUSSET,55,bevel=10)
        fold(p,[(s*189,280,-47),(s*301,368,26),(s*321,237,38),(s*283,258,-4),(s*259,228,-26)],
             (s*263,293,-32),STOUT,INK,28)
        cut(p,[(148,138),(208,215),(284,277),(296,170),(267,101),(215,92)],-81,79,STOUT,s=s)
        cut(p,[(164,123),(222,197),(274,242),(277,153),(255,106),(210,97)],-91,16,SALMON,s=s)
        petal(p,(s*208,96,-94),(s*266,203,-92),37,22,PAPER,'ffdbaf')
        for j in range(2):
            petal(p,(s*(222+j*9),96,-94),(s*(218+j*47),159-12*j,-107),18,12,PAPER,'ffcf97')
        # Layered cheek tufts taper towards the muzzle.
        fold(p,[(s*116,-27,-173),(s*232,23,-176),(s*347,21,-159),(s*303,-24,-161),
                (s*361,-44,-142),(s*207,-129,-172),(s*59,-142,-175)],(s*236,-56,-190),
             PAPER,'ffe5bc',21)
        cut(p,[(0,-66),(92,-42),(198,-22),(264,-20),(269,-61),(197,-110),(87,-154),(0,-174)],
            -182,30,PAPER,s=s)
        cut(p,[(0,97),(78,44),(51,-16),(0,-83)],-176,12,GINGER,s=s)
        dot(p,s*192,-60,-192,35,SALMON,h=15,d=9)
        line(p,[(82,54),(128,75),(157,77)],-177,14,STOUT,s)
        line(p,[(166,48),(186,60)],-177,8,BUTTER,s)
        # Two fine whiskers continue around the cheek.
        for k in range(2):
            p.beam((s*228,-56-k*17,-191),(s*(303-12*k),-44-k*25,-172),5,'b94d35')
    shell(p,[(-257,49,35,-96),(-222,89,51,-98),(-177,132,68,-95)],[PAPER,'fff0c8'],n=12)
    cut(p,[(-36,-63),(-21,-55),(19,-55),(36,-63),(29,-78),(0,-96),(-29,-78)],-269,22,STOUT)
    dot(p,-11,-66,-273,8,WHITE,h=4,n=7)
    for s in SIDES:
        line(p,[(0,-95),(0,-108),(21,-117),(37,-108)],-261,6,STOUT,s)
    frame(p,(0,10,204),(0,180,0))
    for s in SIDES:
        petal(p,(s*54,78,-9),(s*165,-64,8),58,28,RUSSET,FUR)
        petal(p,(s*115,69,-6),(s*232,-11,48),53,27,RUSSET,GINGER)
        petal(p,(s*5,-9,-13),(s*78,-122,5),51,11,RUSSET,EMBER)
    frame(p)


def peaked_cap(p):
    frame(p,(0,0,-12),(0,0,-8))
    barrel(p,[(-43,213,171),(-20,234,188),(12,225,197),(34,228,199),(82,257,206),
              (118,241,190),(132,185,142)],[INKBLUE,BLUE,GOLD,BLUE,BLUE,SKY],n=16,flute=.065)
    visor=[(-224,-88),(-178,-185),(-110,-235),(0,-253),(110,-235),(178,-185),(224,-88)]
    loops=[[(x*scale,y,(z+88)*scale-88) for x,z in visor]
           for y,scale in [(-16,.94),(-9,1),(-2,1.02),(4,1.02),(14,.95)]]
    rings(p,loops,[INKBLUE,GOLD,INKBLUE,BLUE])
    for s in SIDES:
        dot(p,s*168,31,-155,18,GOLD,d=59,n=9)
        for k in range(3):
            cut(p,[(47,101-15*k),(127-16*k,121-19*k),(110-14*k,96-16*k),(48,82-14*k)],-197,44,BUTTER if k==0 else GOLD,s=s)
    dot(p,0,75,-216,62,INKBLUE,d=34,n=12)
    rim(p,0,75,-223,59,8,GOLD,n=12)
    letter(p,0,75,-225,37,False)
    frame(p)


def brush(p):
    # A swept and tapering tail. A ring follows the tangent at each turn of the spine.
    from craft import Vector
    path=[(0,0,0,40),(68,-77,73,68),(193,-68,125,98),(301,1,116,118),
          (353,91,82,112),(375,148,74,91),(414,212,63,64),(447,273,46,30),(463,296,29,2)]
    loops=[]
    for i,(x,y,z,r) in enumerate(path):
        centre=Vector((x,y,z))
        tangent=(Vector(path[min(len(path)-1,i+1)][:3])-Vector(path[max(0,i-1)][:3])).normalized()
        u=tangent.cross(Vector((0,0,1))).normalized()
        v=tangent.cross(u)
        loop=[]
        for k in range(10):
            t=k*tau/10
            tuft=26 if i==5 and k%2 else 0
            loop.append(centre+r*(u*cos(t)+v*sin(t)*.83)+tangent*tuft)
        loops.append(loop)
    p.face(list(reversed(loops[0])),EMBER)
    p.face(loops[-1],PAPER)
    for i,(a,b) in enumerate(zip(loops,loops[1:])):
        for k in range(10):
            c=[EMBER,RUSSET,RUSSET,FUR,FUR,'fff0c9',PAPER,PAPER][i]
            p.face([a[k-1],a[k],b[k],b[k-1]],c if k%2 else light(c,.15))


def make():
    r=Reader('Fox',BLUE,GOLD,INKBLUE,'7d3529',STOUT,STOUT,eye=(0,-181),crest=(0,176,0),
             flair=(0,-47,111),hem=189,arm=BLUE)
    portrait(r.head)
    gaze(r.eyes,119,25,37,STOUT)
    peaked_cap(r.crest)
    brush(r.flair)
    p=r.coat
    for s in SIDES:
        cut(p,[(0,53),(112,92),(140,54),(56,5),(0,9)],-147,61,PAPER,s=s)
        cut(p,[(0,26),(144,67),(89,-12),(0,-42)],-153,68,SKY,s=s)
        line(p,[(15,-27),(88,-1),(134,50)],-157,7,GOLD,s)
        for y in (-49,-102):
            dot(p,s*62,y,-153,11,GOLD,d=35,n=8)
    cut(p,[(-24,49),(24,49),(12,17),(29,-32),(0,-55),(-29,-32),(-12,17)],-162,21,RED)
    strap(p,[(-145,79,-92),(-122,61,-167),(-57,10,-170),(51,-68,-170),(141,-103,-168)],
          33,15,'823834',across=(1,1,0))
    line(p,[(-122,61),(-57,10),(51,-68),(141,-103)],-179,4,'f6b665')
    for s in SIDES:
        line(p,[(122*s,62),(79*s,39)],-131,10,GOLD)
        strap(p,[(s*146,74,-95),(s*139,119,-48),(s*139,116,31),(s*146,73,81)],31,15,'8c3d31')
    p.beam((-149,72,77),(0,-46,154),31,'823834')
    p.beam((0,-46,154),(131,-96,116),31,'823834')
    frame(p,(134,-94,-143),(3,-12,11))
    cut(p,[(-95,42),(84,42),(87,-69),(67,-82),(-74,-82),(-91,-69)],-34,89,'a8402c',edge='792a2a')
    frame(p,(133,-36,-146),(0,-12,6))
    letter(p,0,0,-21,69,False)
    frame(p,(134,-94,-143),(3,-12,11))
    cut(p,[(-95,42),(86,42),(86,-11),(0,-36),(-95,-11)],-47,17,'d85a29')
    dot(p,0,-27,-54,18,GOLD,d=11,n=8)
    r.left.rod((-116,-171,-113),(-114,-176,-174),30,STOUT,n=8)
    dot(r.left,-113,-174,-188,24,STOUT,h=22,d=22,n=9)
    frame(r.left,(-155,-124,-163),(-9,12,18))
    letter(r.left,0,0,-6,124)
    # Rear address lines and stamp remain legible from the walking camera.
    from craft import turn
    r.left.frame = r.left.frame @ turn(0,180,0)
    for k in range(3):
        line(r.left,[(-62,17-23*k),(50-12*k,17-23*k)],-9,4,BLUE)
    cut(r.left,[(65,64),(102,64),(102,22),(65,22)],-9,6,RED)
    flash(r.left,83,43,-13,12,PAPER)
    r.save()


if __name__=='__main__':
    make()
