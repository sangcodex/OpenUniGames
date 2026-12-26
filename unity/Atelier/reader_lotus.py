"""Natural history club. A lotus leaf rain hat, a tiny frog and a herbarium."""
from math import sin,cos,tau
from reader_stock import (Reader, SIDES, GOLD, PAPER, WHITE, SEA, RED, INK, BUTTER, HONEY, MINT,
                          frame, light, dark, cut, dot, line, rim, shell, barrel, petal, fold,
                          flash, gaze, smile, faces, strap)

SKIN='ffc89f'
HAIR='4c2630'
CHESTNUT='80372c'
RUST='b85132'
LEAF='32a272'
JADE='0b7766'
LIME='b6de5d'
SPRING='71ba58'
POND='115665'
PINK='fc7290'
ROSE='c13559'
COAT='ffb52e'


def leaf_hat(p):
    # A real pleated, scalloped 3-D brim. One wedge is slit to the centre like a lotus leaf.
    frame(p,(0,197,10),(-7,0,7))
    sections=26
    def at(i,row):
        a=tau*(i+.8)/sections
        crease=1 if i%2 else -1
        if row==0: return (0,81,0)
        r=[0,146,279,391][row]+[0,3,7,17][row]*crease
        if i==2 and row==3:r*=.73
        y=[0,96,44,9][row]+crease*[0,5,9,13][row]+[0,4,9,21][row]*sin(3*a+.4)
        if row>=2:y+=29*cos(a)
        return (r*sin(a),y,-.89*r*cos(a))
    for i in range(sections):
        j=(i+1)%sections
        for row in range(3):
            pts=[at(i,row),at(j,row),at(j,row+1),at(i,row+1)]
            if not row: pts=pts[1:]
            c=[SPRING,LEAF,JADE][row] if i%2 else ['9ed457','62c15b','27a875'][row]
            p.panel(pts,(0,-13,0),c,edge='b1d877',back=JADE if i%2 else LEAF)
        # A rolled rim joins the scallops without flattening the folds.
        p.rod(at(i,3),at(j,3),8,LIME if i%2 else 'b1d877',n=6)
        if i%2:
            for row in range(3):
                p.rod(at(i,row),at(i,row+1),5 if row<2 else 3,LIME,n=5)
    barrel(p,[(-63,253,188),(-41,283,209),(-14,294,218),(11,291,215)],
            [POND,JADE,LIME],n=18,flute=.05)
    # Dew beads nest in the large outer pleats.
    for i in (3,7,10,15,21,23):
        x,y,z=at(i,2)
        rad=17 if i%3 else 24
        shell(p,[(z-rad,rad*.6,rad*.63,y+13,x),(z,rad,rad,y+14,x),(z+rad,rad*.45,rad*.48,y+17,x)],
              ['8bece1','57b7a7'],n=10)
        dot(p,x-4,y+19,z-rad-4,rad*.27,WHITE,n=7)
    frame(p)


def lotus(p):
    frame(p,(-241,50,-118),(8,-17,17))
    for s in SIDES:
        petal(p,(0,0,-18),(s*103,50,0),31,18,SPRING,LIME)
        petal(p,(0,-3,-28),(s*86,85,21),35,16,'ffc9c8',PINK)
    petal(p,(0,0,-25),(0,149,5),53,20,'ffd9cc','fc91a2')
    for s in SIDES:
        petal(p,(0,-8,-43),(s*46,123,-35),37,16,PINK,'ffafbd')
        petal(p,(0,-9,-66),(s*77,60,-51),29,15,ROSE,PINK)
    petal(p,(0,-18,-72),(-8,89,-58),36,19,'ff9ca4','f65876')
    dot(p,0,-7,-80,25,GOLD,h=12,n=9)
    # A small tree frog peeking out from the other side of the hat.
    frame(p,(133,64,-119),(-4,13,-6))
    shell(p,[(-48,53,29,13),(-21,76,43,19),(38,69,46,24),(66,45,31,20)],
          [LIME,SPRING,LEAF],n=12)
    dot(p,0,10,-52,48,'e8f7a7',h=24,d=6)
    for s in SIDES:
        dot(p,39*s,49,-38,33,SPRING,d=56)
        dot(p,39*s,49,-44,24,PAPER,d=9)
        dot(p,35*s,50,-50,14,INK,d=7)
        dot(p,35*s-4,55,-54,4,WHITE,n=7)
        dot(p,48*s,16,-54,12,PINK,h=5)
        dot(p,62*s,-4,-39,22,LEAF,h=12,d=40)
    smile(p,17,-57,'smile',.52)
    frame(p)


def portrait(p):
    faces(p,SKIN,HAIR,False)
    # Uneven paper fringe, side locks and two weighted, woven braids.
    cut(p,[(-227,109),(-149,47),(-54,88),(41,68),(136,71),(231,52),(236,174),(151,209),(-153,205),(-226,170)],-194,87,HAIR)
    for i,(x,y) in enumerate(((-183,32),(-141,70),(-87,55),(-18,76),(36,39),(92,58),(158,33),(194,6))):
        petal(p,(x+49,183,-165),(x,y,-215),54 if i<6 else 43,19,HAIR,'612a31')
    for s in SIDES:
        petal(p,(s*213,157,-141),(235*s,-120,-152),54,29,HAIR,'602e32')
        petal(p,(s*261,117,-80),(275*s,-73,-83),47,18,CHESTNUT,HAIR)
        for k in range(3):
            x,y,z=s*(256+12*k),-85-k*49,-72-14*k
            shell(p,[(z-53,29,35,y,x),(z-15,56,56,y,x),(z+19,51,58,y,x),(z+44,25,27,y,x)],
                  [CHESTNUT,HAIR,HAIR],n=10)
            petal(p,(x-43*s,y+31,z-39),(x+19*s,y-37,z-54),23,9,HAIR,CHESTNUT)
        for k in (-1,1):
            petal(p,(275*s,-233,-142),((275+19*k)*s,-301,-150),22,9,CHESTNUT,HAIR)
        dot(p,275*s,-229,-160,29,PINK,h=18,d=66,n=9)
        for k in (-1,1):
            petal(p,(275*s,-229,-165),((275+51*k)*s,-223,-170),17,8,PINK,ROSE)
        dot(p,275*s,-229,-174,14,GOLD,n=8)
        line(p,[(72,40),(104,50),(129,46)],-201,10,CHESTNUT,s)
        for x,y in [(69,-57),(46,-51),(54,-68)]:
            dot(p,x*s,y,-199,4,RUST,d=5,n=6)
    smile(p,-91,-202,'grin',.95)
    frame(p,(0,0,233),(0,180,0))
    for i in range(-3,4):
        x=i*63
        petal(p,(x*.81,155,26+abs(i)*12),(x,-145+abs(i)*12,8+abs(i)*9),52,74,HAIR,'5a2e37')
    for s in SIDES:
        petal(p,(s*226,102,61),(s*246,-83,93),40,31,CHESTNUT,HAIR)
    frame(p)


def notebook(p):
    frame(p,(-146,-152,-153),(-11,-14,-16))
    cut(p,[(-87,105),(80,105),(91,96),(91,-102),(-87,-102)],-7,57,JADE,edge=POND)
    cut(p,[(-68,101),(77,101),(87,91),(87,-98),(-68,-98)],0,40,PAPER)
    cut(p,[(-81,98),(-67,98),(-67,-97),(-81,-97)],-13,8,LIME)
    cut(p,[(-51,79),(69,79),(69,-73),(-51,-73)],-11,5,PAPER)
    cut(p,[(-75,78),(69,78),(69,-78),(-75,-78)],49,9,POND)
    petal(p,(0,-42,62),(-50,39,64),17,4,LEAF,LIME)
    petal(p,(0,-42,62),(44,50,64),23,4,LEAF,LIME)
    for y in (62,0,-62):
        dot(p,-70,y,-18,6,GOLD,n=7)
    line(p,[(-23,-51),(-7,-8),(16,36)],-16,5,JADE)
    petal(p,(-12,-19,-17),(-30,27,-16),13,4,SPRING,JADE)
    petal(p,(-11,-26,-17),(44,6,-16),14,5,LIME,JADE)
    for i in range(5):
        a=tau*i/5
        dot(p,18+18*sin(a),39+18*cos(a),-22,13,PINK,n=7)
    dot(p,18,39,-27,11,GOLD,n=8)
    line(p,[(11,-50),(44,-50)],-16,4,ROSE)
    cut(p,[(28,-103),(51,-103),(51,-141),(40,-129),(28,-141)],7,4,RED)
    frame(p)


def make():
    r=Reader('Lotus',COAT,PAPER,HONEY,JADE,MINT,SKIN,eye=(-5,-198),crest=(0,210,0),
             flair=(0,40,130),hem=206,arm=COAT)
    p=r.head
    portrait(p)
    gaze(r.eyes,100,26,36,HAIR,wink=True)
    # The cap and flower are separate paper pieces, so the frog bobs without moving the head.
    leaf_hat(p)
    lotus(r.crest)
    notebook(r.left)
    p=r.coat
    for s in SIDES:
        cut(p,[(0,59),(126,93),(149,47),(77,-13),(14,17)],-144,52,PAPER,s=s)
        line(p,[(12,29),(74,0),(134,49)],-148,6,SPRING,s)
        cut(p,[(79,-55),(157,-39),(153,-96),(134,-111),(94,-112),(80,-99)],-143,47,HONEY,s=s)
        line(p,[(77,-54),(157,-39)],-148,10,BUTTER,s)
        petal(p,(s*8,29,-152),(s*72,63,-151),19,8,LEAF,JADE)
    dot(p,0,31,-162,19,ROSE,d=15)
    line(p,[(0,27),(0,-144)],-150,8,HONEY)
    for y in (0,-51,-102):
        dot(p,0,y,-158,11,JADE,d=13,n=8)
    # A woven plant basket mounted between the shoulder blades, filled with folded cuttings.
    p=r.flair
    for s in SIDES:
        p.beam((s*67,-111,-64),(s*87,-103,31),35,'984e35')
        strap(p,[(s*93,33,-103),(s*98,20,-37),(s*102,-7,21),(s*101,-58,52)],
              26,13,'ac663e')
    barrel(p,[(-174,109,69,0,39),(-154,124,77,0,40),(-39,141,91,0,43),(-23,144,91,0,43)],
           ['8a462b','cc7541','8d4635'],n=12,flute=.14)
    for k in range(3):
        y=-144+k*38
        barrel(p,[(y,129+6*k,83+4*k,0,43),(y+14,132+6*k,86+4*k,0,43)],['f9bc63'],n=12)
    frame(p,(0,0,35),(0,180,0))
    for i in range(-3,4):
        petal(p,(16*i,-43,-19),(i*59,82-abs(i)*21,-68-abs(i)*10),34,18,JADE if i%2 else SPRING,LEAF if i%2 else LIME)
    for k in range(7):
        a=tau*k/7
        dot(p,53+22*sin(a),14+22*cos(a),-111,17,PAPER,d=22,n=8)
    dot(p,53,14,-116,19,COAT,d=11,n=9)
    frame(p)
    r.save()


if __name__=='__main__':
    make()
