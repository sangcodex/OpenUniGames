"""Short revetments and four folded surprises, in the metres of each original bank."""
from math import atan2, cos, degrees, sin, tau
from random import Random

from campus_plan import merge
import shapely as sh
from craft import CREAM, CUT, GOLD, NAVY, RED, TEAL, Vector, tint


# Tile, dry edge, foliage, spacing. Use separate cuts for masonry and reed beds.
BANK = {
    'GdufeGz': ('a46749','dd9b65','488552',.89),
    'GdufeFs': ('819794','d5d5bb','639a65',1.57),
}


def rush(p, rng, green, plume):
    for k in range(7):
        a=k*tau/7
        u,v=cos(a),sin(a)
        h=rng.uniform(.21,.69)
        p.blade((u*.05,-.094,v*.05),(u*.33,h,v*.31),(-v*.049,0,u*.049),
                (-u*.062,.11,-v*.062),tint(green,rng.random()*.41),'Leaf')
    if plume:
        for k in (-1,1):
            h=rng.uniform(.58,.92)
            p.rod((0,-.09,0),(k*.12,h,0),.013,green,n=4)
            p.rod((k*.12,h,0),(k*.157,h+.18,0),.036,'ad6434',n=5,top=.024)


def bank(book, plan):
    rng=Random(429)
    base,edge,green,step=BANK[plan.name]
    blocked=merge([plan.guards.buffer(.65),plan.beds,plan.pavement.buffer(.19)] +
                  [s.outline.buffer(1.05) for s in plan.sites.values() if s.form=='dock'])
    if plan.name=='GdufeFs': blocked |= sh.box(20,-39,78,-32)
    sh.prepare(blocked)
    for tag,lake in plan.pools.items():
        if tag in ('Pool','Pool2'): continue
        path=lake.exterior
        count=round(path.length/step)
        # Local +Z points into the lake, even for the long inside edge of Lian.
        sense=1 if path.is_ccw else -1
        parts={}
        for j in range(count):
            t=(j+.5)*path.length/count
            centre=path.interpolate(t)
            if sh.dwithin(blocked,centre,.65): continue
            a,b=path.interpolate(t-.35),path.interpolate(t+.35)
            dx,dz=(b.x-a.x)*sense,(b.y-a.y)*sense
            angle=degrees(atan2(-dz,dx))
            key=j//90
            if key not in parts: parts[key]=book.part('Shallows_'+tag+'_'+str(key))
            p=parts[key]
            p.local((centre.x,0,centre.y),(0,angle,0))
            # Lay staggered stretches rather than ringing the whole lake with identical blocks.
            laid=(j%13)<(4 if plan.name=='GdufeFs' else 8)
            if laid:
                w=step*.945
                p.slab((0,-.044,-.078),(w,.156,.258),base,'Kraft')
                p.slab((0,.044,-.083),(w+.013,.031,.299),tint(edge,rng.random()*.19),'Kraft',base)
                if j%4==0:
                    p.slab((0,.067,-.08),(.125,.019,.333),GOLD,'Gold')
            else:
                for i in (-1,0,1):
                    r=rng.uniform(.115,.205)
                    x,z=i*step*.27,rng.uniform(.05,.22)
                    p.rod((x,-.12,z),(x-.043,r*.59,z),r*1.21,rng.choice(('647777','7e887b','b3b3a0')),
                          'Torn',6,r*.61)
            if j%13 in (9,10,12) or (not laid and j%2==0):
                p.local((centre.x-dz*.26,0,centre.y+dx*.26),(0,angle,0))
                rush(p,rng,green,j%3==0)
            if j%7==3:
                p.local((centre.x,0,centre.y),(0,angle,0))
                for k in range(3):
                    p.ring((0,-.016,.16),.51+.23*k,.019,.009,'ccf4d8','Washi',n=10,
                           start=25+k*13,end=145+k*9,ratio=.63)


def koi(p):
    # Raised spine, split fantail, and red patches on either side of the folded body.
    p.cut([(-.36,.01),(-.09,-.12),(.27,-.067),(.49,.109),(.23,.249),(-.04,.198)],
          -.115,.23,CREAM,'Origami','ffc35f')
    p.cut([(-.32,.03),(-.68,.22),(-.565,.017),(-.629,-.192)],-.035,.07,'ff703c','Origami',CUT)
    p.cut([(-.19,.135),(-.24,.319),(.141,.211)],-.029,.058,RED,'Origami',GOLD)
    for s in (-1,1):
        p.oval((.189,.155,.121*s-.006),.084,.067,.012,RED,n=7)
        p.oval((-.145,.022,.121*s-.006),.094,.063,.012,'ef683e',n=7)
        p.oval((.343,.114,.13*s-.009),.033,.034,.018,NAVY,n=8)
        p.blade((.134,.028,s*.099),(-.121,-.091,s*.31),(.087,.013,.043*s),(0,.068,0),'ffad3f')


def kingfisher(p):
    p.cut([(-.48,.036),(-.22,-.108),(.135,-.113),(.27,.115),(.091,.191)],-.115,.23,'f79036','Origami',CUT)
    p.cut([(-.67,-.082),(-.11,-.031),(.117,.177),(-.23,.126)],-.087,.174,'237887','Origami',NAVY)
    p.rod((.167,.024,0),(.198,.265,0),.176,'2181a4','Origami',7,.105)
    p.rod((.265,.137,0),(.61,.096,0),.058,NAVY,'Origami',5,0)
    for s in (-1,1):
        p.oval((.236,.166,s*.14-.013),.032,.038,.026,NAVY,n=8)
        p.oval((.16,.096,s*.15-.011),.053,.029,.022,CUT,n=7)
        for k in range(4):
            p.blade((.114-k*.062,.091,0),(-.165-k*.113,.66-k*.102,s*(.74-.079*k)),
                    (.111,0,0),(.024,.135,0),('51bfca','268aaa','2b759b','335d84')[k],'Origami')


MARGINS={
    'GdufeGz': ('Caiyuan',53.2,24.6,.128,18,koi),
    'GdufeFs': ('Lian',35,-70.45,.78,-18,kingfisher),
}


def shore(book,plan):
    bank(book,plan)
    tag,x,z,y,angle,fold=MARGINS[plan.name]
    if not plan.pools[tag].contains(sh.Point(x,z).buffer(.6)):
        raise ValueError('Keep the waterside figure over its own lake')
    ripple=book.part('Glints',(x,0,z))
    for j in range(3):
        ripple.ring((0,-.009,0),.41+.19*j,.026,.009,'ffefc0','Washi',n=21,
                    start=30*j,end=282+30*j,ratio=.68)
    for j in range(8):
        a=j*tau/8
        u,v=.79*cos(a),.054+.094*(j%3)
        ripple.local((u,v,.44*sin(a)),(0,angle,0))
        ripple.cut([(0,.095),(.021,.023),(.069,0),(.021,-.023),(0,-.095),(-.021,-.023),
                    (-.069,0),(-.021,.023)],-.007,.014,'ffdf7c','Lamplight')
    fold(book.part('ShoreSecret',(x,y,z),(0,angle,0)))
