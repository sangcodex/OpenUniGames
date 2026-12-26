"""Observatory club fawn. Two gold branches carry a pendant moon over the star chart."""
from math import sin,cos,tau
from reader_stock import (Reader, SIDES, INK, NAVY, GOLD, PAPER, WHITE, MINT, BUTTER, HONEY,
                          frame, light, dark, cut, dot, line, rim, shell, barrel, petal, fold,
                          flash, gaze, smile, diamond)

FAWN='d5824d'
BISCUIT='f6b969'
BROWN='693735'
CRUST='9b5235'
BLUE='343776'
SKY='4364a5'
NIGHT='22254c'
ICE='90e0ef'
IRIS='8177bf'


def moon(p,x,y,z,r,c):
    pts=[(.61,.82),(.05,1),(-.53,.86),(-.89,.48),(-1,0),(-.85,-.55),(-.38,-.91),
         (.16,-.99),(.67,-.74),(.96,-.27),(.49,-.5),(.08,-.44),(-.24,-.15),(-.31,.28),(.01,.64)]
    cut(p,[(x+u*r,y+v*r) for u,v in pts],z,7,c)


def face(p):
    shape=[(1,.02),(.90,.42),(.75,.75),(.43,.94),(0,1),(-.43,.94),(-.75,.75),(-.9,.42),
           (-1,.02),(-1.03,-.32),(-.81,-.68),(-.4,-.93),(0,-1),(.4,-.93),(.81,-.68),(1.03,-.32)]
    shell(p,[(-178,234,190,4),(-132,278,219,10),(-23,292,235,12),(99,266,211,13),
             (190,209,158,6),(224,103,91,5)], [BISCUIT,FAWN,FAWN,'bb6746',CRUST],
          pattern=shape,flute=.025)
    # The cream mask broadens over the cheekbones and folds under the chin.
    for s in SIDES:
        cut(p,[(0,-48),(51,8),(126,26),(216,-2),(238,-50),(222,-80),(181,-123),(95,-167),
               (0,-185)],-180,11,PAPER,s=s)
        petal(p,(197*s,-52,-175),(263*s,-36,-137),34,8,PAPER,'ffe8b7')
        dot(p,172*s,-70,-186,35,'f18a66',h=19,d=6)
        line(p,[(77,60),(107,68),(136,63)],-184,9,BROWN,s)
        # Soft spotted brow on both sides, carried across to the back.
        for x,y,r in ((147,97,11),(174,67,9),(113,118,8)):
            dot(p,s*x,y,-182,r,BUTTER,h=r*1.24,n=8)
        # Large cupped ears, tapered in profile.
        base=[(186*s,108,-45),(223*s,183,-42),(352*s,203,-9),(420*s,189,8),
              (396*s,133,0),(315*s,69,-20),(240*s,63,-41)]
        fold(p,base,(299*s,124,-97),FAWN,CRUST,40,bevel=9)
        petal(p,(231*s,103,-89),(390*s,178,-38),49,19,PAPER,'f5bb87')
        petal(p,(263*s,118,-105),(368*s,171,-61),28,10,'e8826c','f2a584')
        # Half-moon spectacles and a brass temple.
        rim(p,s*106,-19,-210,80,10,BROWN,h=76,n=20,depth=9)
        rim(p,s*106,-19,-215,78,6,GOLD,h=74,n=20)
        line(p,[(183,1),(205,5)],-208,10,CRUST,s)
        p.beam((s*202,5,-206),(s*274,19,-46),10,GOLD)
        dot(p,s*190,3,-216,10,BUTTER,d=9,n=8)
        line(p,[(151,29),(162,16)],-219,6,WHITE,s)
    line(p,[(-32,-10),(-14,0),(9,2),(31,-9)],-210,10,GOLD)
    shell(p,[(-236,62,42,-103),(-221,94,60,-96),(-171,113,73,-87)],[PAPER,'ffdfaa'],n=14)
    cut(p,[(-33,-76),(-20,-65),(20,-65),(33,-76),(24,-91),(0,-103),(-25,-90)],-246,15,BROWN)
    dot(p,-10,-75,-249,9,'ffd2ad',h=4,n=7)
    line(p,[(0,-97),(0,-117),(-15,-124),(-27,-119)],-241,6,BROWN)
    line(p,[(0,-117),(16,-124),(30,-116)],-241,6,BROWN)
    # A navy satin headband and the little compass mark at its centre.
    for s in SIDES:
        p.beam((s*171,115,-174),(s*240,90,-124),25,BLUE)
        p.beam((s*238,92,-127),(s*267,90,-39),21,BLUE)
        for x,y,z in ((233,92,-152),(243,75,-140),(223,69,-162)):
            dot(p,s*x,y,z,9,BUTTER,h=12,d=18,n=8)
    cut(p,[(-179,111),(-110,139),(0,151),(108,137),(178,111),(128,150),(0,187),(-128,150)],-187,37,BLUE)
    line(p,[(-177,111),(-109,138),(0,151),(107,138),(177,111)],-190,6,GOLD)
    diamond(p,0,108,-194,54,67,NIGHT)
    diamond(p,0,108,-199,45,56,GOLD)
    diamond(p,0,108,-204,36,45,BLUE)
    flash(p,0,108,-210,32,ICE,ratio=.33)
    dot(p,0,108,-215,8,WHITE,n=8)
    # Locks of soft folded fur and cream spots on the nape.
    frame(p,(0,23,215),(0,180,0))
    for s in SIDES:
        for x,y,r,z in [(63,34,17,-11),(103,5,15,-10),(21,-1,10,-12),(153,37,13,2),(129,60,11,0)]:
            dot(p,x*s,y,z,r,'f8c57e',h=r*.83,d=29,n=9)
        petal(p,(65*s,-32,-10),(101*s,-88,24),29,8,FAWN,BISCUIT)
    frame(p)


def branch(p):
    for s in SIDES:
        # Beam sections shrink outward, with smaller tines growing towards the sky.
        joints=[(119,0,4,31),(157,83,-5,28),(224,118,-6,23),(264,174,7,18),(274,237,17,10)]
        def grow(path):
            for a,b in zip(path,path[1:]):
                x,y,z,w=a;u,v,t,r=b
                p.rod((s*x,y,z),(s*u,v,t),w,GOLD,n=7,top=r)
                dot(p,s*u,v,t-r*.71,r*.94,GOLD,d=r*1.44,n=7,edge=HONEY)
            x,y,z,w=path[-1]
            dot(p,s*x,y,z-w,w,BUTTER,d=w*2,n=7)
        grow(joints)
        grow([(154,77,-5,21),(127,139,-4,16),(134,190,-4,9)])
        grow([(207,111,-6,19),(211,163,-32,14),(207,203,-35,8)])
        grow([(257,163,6,17),(307,170,19,15),(344,207,27,8)])
        for i in range(2):
            a,b=12+i*16,23+i*16
            p.rod((s*(119+a*.46),a,2),(s*(119+b*.46),b,1),35,BLUE if i==0 else BUTTER,n=8)
    p.rod((337,198,25),(337,104,17),3.8,BUTTER,n=5)
    moon(p,337,74,5,45,GOLD)
    flash(p,351,85,-2,17,ICE)
    p.rod((-335,204,22),(-335,131,12),3.3,GOLD,n=5)
    flash(p,-335,121,2,35,BUTTER,5,.52,d=13)
    flash(p,-335,121,-3,19,GOLD,5,.54)
    for s in SIDES:
        petal(p,(s*22,34,-137),(s*100,89,-103),29,10,CRUST,FAWN)


def telescope(p):
    # Brass and midnight-blue telescope, held at the lower end. Local -Z points out of the lens.
    frame(p,(-137,-153,-114),(39,43,-19))
    for a,b,r,c in [(131,84,28,NIGHT),(115,101,36,GOLD),(85,54,34,HONEY),(54,-26,41,BLUE),
                    (-25,-44,46,GOLD),(-43,-134,54,SKY),(-132,-158,58,GOLD),(-156,-214,64,NIGHT),
                    (-209,-227,71,GOLD),(-225,-233,64,INK)]:
        p.rod((0,0,a),(0,0,b),r,c,n=14)
    dot(p,0,0,-237,55,'278faa',d=6,n=14)
    dot(p,0,0,-239,43,'3e639d',d=3,n=14)
    flash(p,-11,7,-242,27,ICE)
    dot(p,24,-20,-242,7,WHITE,n=8)
    frame(p)


def make():
    r=Reader('Deer',BLUE,GOLD,NIGHT,BROWN,SKY,BISCUIT,eye=(-18,-188),crest=(0,157,1),
             flair=(0,117,97),hem=223,arm=SKY)
    face(r.head)
    gaze(r.eyes,106,24,32,BROWN)
    branch(r.crest)
    telescope(r.left)
    p=r.coat
    for s in SIDES:
        cut(p,[(0,36),(128,89),(146,23),(79,-10),(0,9)],-148,57,SKY,s=s)
        line(p,[(0,4),(68,-15),(142,20)],-151,8,GOLD,s)
        line(p,[(0,-13),(43,-91),(88,-140)],-154,7,IRIS,s)
        for x,y,h in [(120,-55,17),(95,-108,13),(152,-102,11)]:
            flash(p,s*x,y,-137,h,BUTTER,d=36)
    rim(p,0,16,-159,54,8,GOLD)
    dot(p,0,16,-157,48,NIGHT,d=18)
    moon(p,-1,16,-169,34,BUTTER)
    flash(p,11,25,-172,12,ICE)
    for y in (-61,-99,-137):
        diamond(p,0,y,-158,8,13,GOLD)
    # A broad pleated cape carries a readable constellation across the whole back.
    p=r.flair
    frame(p,(0,-156,83),(24,180,0))
    cut(p,[(-123,153),(0,172),(123,153),(185,47),(264,-99),(156,-132),(0,-156),
           (-156,-132),(-264,-99),(-185,47)],0,17,BLUE,NIGHT)
    for s in SIDES:
        fold(p,[(88*s,149,-2),(122*s,151,-2),(185*s,47,-2),(261*s,-97,-2),
                (191*s,-117,-2)],(179*s,-14,-18),SKY,BLUE)
        line(p,[(0,-151),(155,-127),(262,-95)],-8,10,GOLD,s)
        line(p,[(0,-134),(153,-112),(249,-83)],-12,5,ICE,s)
    # Register the chart in the same sloping plane as the cloth.
    frame(p,(0,-149,92),(24,180,0))
    line(p,[(-145,-24),(-70,11),(-15,-36),(65,1),(112,-25),(130,33),(68,63),(65,1)],0,6,ICE)
    for j,(x,y) in enumerate(((-145,-24),(-70,11),(-15,-36),(65,1),(112,-25),(130,33),(68,63))):
        flash(p,x,y,-7,21 if j%3==0 else 13,BUTTER,d=9)
    for x,y in [(-157,-72),(98,-62),(-84,63),(16,47),(29,-81),(148,-43)]:
        dot(p,x,y,-5,5,WHITE,n=6)
    r.save()


if __name__=='__main__':
    make()
