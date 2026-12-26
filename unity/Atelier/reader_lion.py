"""A Cantonese lion dance hood, a studded waist drum and a scalloped mantle."""
from reader_stock import (Reader, SIDES, INK, NAVY, GOLD, RED, MINT, PAPER, WHITE, WINE, SEA,
                          BUTTER, HONEY, frame, light, dark, cut, dot, line, rim, shell, barrel,
                          petal, fold, flash, gaze, smile, faces, diamond, sin, cos, tau)

SCARLET='e82e2e'
ORANGE='ff6730'
SKIN='ffbe89'
HAIR='302034'


def mask(p):
    shell(p,[(-212,273,96,184),(-153,330,139,163),(34,351,154,139),(183,304,147,113),
             (254,199,107,90),(267,115,82,81)], [SCARLET,RED,SCARLET,WINE,SCARLET],flute=.06)
    for s in SIDES:
        # Layered fan ears and the soft white side fringe.
        ear=[(s*x,y,-51) for x,y in [(194,195),(251,292),(340,305),(389,259),(366,202),(306,165)]]
        fold(p,ear,(s*301,236,-54),WINE,SCARLET,77,bevel=11)
        cut(p,[(217,198),(269,280),(336,287),(375,255),(351,209),(303,185)],-58,14,GOLD,s=s)
        petal(p,(226*s,210,-61),(352*s,261,-62),45,17,SCARLET,ORANGE)
        shell(p,[(-154,46,98,28,271*s),(-100,78,136,35,257*s),(81,80,156,18,254*s),
                 (169,49,138,19,229*s)],[RED,SCARLET,WINE],n=12)
        for k,(x,y,r) in enumerate(((279,98,43),(294,49,38),(293,6,33),(284,-30,27),(269,-56,22))):
            dot(p,s*x,y,-183+k*3,r,PAPER,d=56,n=10,edge='e9b077')
        cut(p,[(210,88),(249,98),(271,46),(244,24),(238,-34),(196,12)],-207,24,GOLD,s=s)
        # Gold ear tassel, with a shaped knot and split fringe.
        line(p,[(289,8),(307,-90)],-77,11,GOLD,s)
        dot(p,306*s,-83,-92,24,SEA,d=32,n=8)
        dot(p,306*s,-83,-96,14,MINT,d=6,n=8)
        for j in (-1,0,1):
            petal(p,(306*s,-103,-80),((315+24*j)*s,-174+7*abs(j),-68),14,9,GOLD,ORANGE)
        # Each eye is a stepped rosette, backed by the mask shell.
        x,y=s*153,189
        dot(p,x,y,-231,127,WINE,h=119,d=83,n=18)
        dot(p,x,y,-240,118,GOLD,h=112,d=12,n=20)
        dot(p,x,y,-244,108,INK,h=102,d=7,n=20)
        dot(p,x,y,-251,99,WHITE,h=94,d=8,n=20)
        dot(p,x-8*s,y-8,-259,79,SEA,h=77,d=10,n=20)
        dot(p,x-12*s,y-10,-266,63,NAVY,d=9,n=18)
        dot(p,x-15*s,y-12,-271,48,INK,d=8,n=16)
        dot(p,x-35*s,y+13,-275,21,WHITE,d=5)
        dot(p,x+10*s,y-31,-275,9,MINT,d=5,n=8)
        # Curls of the eyebrow overlap in the direction of the brush.
        for j,(u,v,r) in enumerate(((56,247,36),(97,282,43),(148,302,47),(201,313,43),(243,325,34),(274,341,20))):
            dot(p,s*u,v,-267-j*1.5,r,PAPER,d=67,n=10,edge='efc690')
        cut(p,[(35,253),(87,299),(143,323),(212,333),(274,351),(248,324),(166,306),(105,285)],-282,8,WHITE,s=s)
        cut(p,[(64,90),(100,63),(165,58),(226,92),(259,144),(283,117),(255,66),(196,44),(106,43)],-231,34,ORANGE,s=s)
        line(p,[(69,93),(122,65),(192,71),(246,106)],-240,11,GOLD,s)
        for x,y in [(103,79),(143,70),(185,80),(215,98)]:
            dot(p,x*s,y,-246,7,PAPER,d=8,n=7)
    for s in SIDES:
        frame(p,(s*330,61,0),(0,-s*90,0))
        dot(p,0,0,-5,67,WINE,d=62,n=14)
        rim(p,0,0,-9,65,7,GOLD,n=14)
        cut(p,[(-27,-8),(-5,40),(19,19),(39,24),(29,-19),(0,-40),(-38,-28)],-11,4,ORANGE)
        line(p,[(-25,-19),(-12,11),(2,18),(17,7),(8,-8),(-2,-3)],-15,8,BUTTER)
    frame(p)
    diamond(p,0,231,-252,42,57,GOLD)
    diamond(p,0,231,-257,24,36,SEA)
    # Rounded red snout, gold curl and teeth above the actor's bangs.
    shell(p,[(-299,80,43,109),(-269,104,59,106),(-209,89,62,108)],[ORANGE,SCARLET],n=14)
    for s in SIDES:
        dot(p,38*s,113,-304,28,WINE,h=17,d=7)
        dot(p,36*s,107,-308,15,'70213c',h=9)
        line(p,[(64,95),(80,100),(95,117),(82,142),(59,149),(33,143)],-305,9,GOLD,s)
        cut(p,[(10,75),(50,70),(51,47),(43,37),(17,37)],-252,32,PAPER,s=s)
    dot(p,0,136,-312,11,BUTTER,h=6)
    # The rear is a separate lion-tail medallion on a ridged crimson field.
    frame(p,(0,64,268),(0,180,0))
    dot(p,0,0,-3,102,WINE,d=48)
    rim(p,0,0,-9,96,10,GOLD,n=16)
    for s in SIDES:
        line(p,[(6,68),(35,46),(51,15),(35,-23),(12,-20),(13,7),(28,7)],-14,12,PAPER,s)
    diamond(p,0,-52,-15,14,22,GOLD)
    frame(p)


def make():
    r=Reader('Lion',RED,GOLD,WINE,'cd2e30',NAVY,SKIN,eye=(-35,-197),crest=(0,263,-55),
             flair=(0,110,99),arm=SCARLET,hem=187)
    p=r.head
    faces(p,SKIN,HAIR)
    for s in SIDES:
        petal(p,(210*s,142,-152),(238*s,-72,-167),48,32,HAIR)
        line(p,[(67,17),(103,32),(136,30)],-204,12,HAIR,s)
    for i,(x,y) in enumerate(((-182,7),(-135,48),(-73,35),(-3,12),(61,51),(126,41),(189,20))):
        petal(p,(x-24,131,-194),(x,y,-206),53,15,HAIR,light(HAIR,.08))
    gaze(r.eyes,x=98,r=25,h=34)
    smile(p,-100,-200,'grin',1.06)
    mask(p)
    # The festive horn rocks on the same hinge as the old paper sprout.
    p=r.crest
    barrel(p,[(-12,66,62),(12,73,62),(40,59,51),(98,33,34,0,22),(129,10,12,0,49)],
           [WINE,GOLD,SEA,MINT],n=10,flute=.17)
    barrel(p,[(46,56,53,0,5),(59,53,50,0,9)],[GOLD],n=10)
    dot(p,0,69,-46,20,SCARLET,d=22,n=10)
    dot(p,0,69,-50,11,BUTTER,d=4,n=8)
    # Raised braid and knotted closures just below the jaw.
    for s in SIDES:
        line(r.coat,[(0,66),(54,66),(80,83)],-125,9,GOLD,s)
        dot(r.coat,31*s,66,-133,10,HONEY,d=18,n=8)
    # Drum skins, visible pegs and lacing on a real cylindrical barrel.
    p=r.coat
    for s in SIDES:
        line(p,[(134,79),(83,17),(69,-57)],-145,22,NAVY,s)
        line(p,[(134,79),(83,17),(69,-57)],-149,6,GOLD,s)
        for k in range(3):
            dot(p,s*(136+11*k),-15-k*43,-112,12,GOLD,d=38,n=8)
    frame(p,(0,-65,-173),(12,0,0))
    shell(p,[(-88,111,111,0),(-74,126,126,0),(10,131,131,0),(42,111,111,0)],
          [GOLD,WINE,SCARLET],n=18,flute=.1)
    dot(p,0,0,-92,103,PAPER,d=11,n=18)
    rim(p,0,0,-98,113,15,SCARLET,n=18)
    for i in range(18):
        a=tau*i/18
        dot(p,106*sin(a),106*cos(a),-103,5,BUTTER,d=6,n=6)
    diamond(p,0,0,-97,64,67,WINE)
    diamond(p,0,0,-99,55,57,RED)
    flash(p,0,0,-104,38,BUTTER,n=5,ratio=.55)
    dot(p,0,0,-108,10,GOLD)
    frame(p)
    p=r.left
    p.rod((-86,-229,-53),(-206,-12,-121),10,NAVY)
    p.rod((-195,-32,-114),(-202,-18,-118),13,GOLD)
    shell(p,[(-154,20,20,0,-213),(-138,38,38,0,-213),(-105,35,36,0,-213),(-92,24,24,0,-213)],
          [RED,SCARLET,WINE],n=10)
    flash(p,-213,0,-157,16,PAPER)
    p=r.flair
    p.panel([(-115,4,0),(115,4,0),(126,-76,43),(-126,-76,43)],(0,0,32),WINE)
    for k in range(3):
        z=36+k*18
        for s in SIDES:
            cut(p,[(0,-62*k+32),(135,-51*k+23),(203,-64*k-28),(163,-59*k-86),(61,-61*k-93),(0,-69*k-126)],
                z,21,WINE,s=s,back=(WINE if k%2 else SCARLET))
            for j in range(5):
                x=j*37
                y=-110-64*k+10*j
                dot(p,s*x,y,z+22,29,GOLD,d=8,n=9)
                dot(p,s*x,y+10,z+28,26,RED if k!=2 else PAPER,d=8,n=9)
    for s in SIDES:
        line(p,[(0,-148),(71,-143),(148,-135)],101,8,GOLD,s)
        line(p,[(0,-178),(71,-173),(148,-149)],99,7,GOLD,s)
    diamond(p,0,-159,103,42,34,BUTTER)
    diamond(p,0,-159,108,31,25,SEA)
    r.save()


if __name__=='__main__':
    make()
