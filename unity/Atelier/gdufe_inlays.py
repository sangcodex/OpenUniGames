"""Street, shore and indoor inserts for the available GDUFE scenes."""
from math import atan2, cos, degrees, hypot, sin, tau
from random import Random

from campus_plan import RESOURCES, Plan, box_at, merge
import shapely as sh
from craft import Book, CUT, GOLD, RED, tint
from gdufe_waterside import shore
from gdufe_inserts import rooms


# Border stock, joint, glaze and centres of cast pavement covers.
WALKS = {
    'GdufeGz': ('b46a53','793f38','dba763', [(18,-136),(13,-101),(0,110),(22,88),(-58,-18)]),
    'GdufeFs': ('6b9c90','35666d','97cabc', [(125,0),(49,0),(-50,0),(58,44),(34,-78)]),
}


def print_face(p, pts, height, ink):
    # Counter-clockwise in the plan looks down in the X,Y,Z workshop frame.
    a,b,c = pts[:3]
    if (b[0]-a[0])*(c[1]-a[1]) > (b[1]-a[1])*(c[0]-a[0]):
        pts = reversed(pts)
    p.face([(x,height,z) for x,z in pts],ink,'Kraft')


def emblem(p, name, color):
    base, dark, glaze, _ = color
    p.disc((0,.049,0),1.08,.021,dark,'Kraft',32)
    p.ring((0,.053,0),1.039,.049,.005,glaze,n=32)
    p.ring((0,.055,0),.858,.024,.008,CUT,n=32)
    for i in range(12):
        a=i*tau/12
        p.disc((.925*cos(a),.057,.925*sin(a)),.029,.009,CUT,n=6)
    if name=='GdufeGz':
        for j in range(5):
            a=j*tau/5
            def point(x,z): return (x*cos(a)-z*sin(a),x*sin(a)+z*cos(a))
            for side,ink in ((1,'ed653b'),(-1,'ff9562')):
                pts=[point(.12,0),point(.48,side*.268),point(.68,side*.21),point(.79,0)]
                p.flat(pts,.054,.006,ink)
        p.disc((0,.061,0),.232,.01,GOLD,'Gold',16)
        p.slab((0,.064,0),(.179,.008,.179),dark)
    elif name=='GdufeFs':
        for j in range(3):
            p.ring((0,.054,-.28+j*.239),.67,.062,.007,(base,glaze,CUT)[j],n=14,start=11,end=169,ratio=.59)
        p.flat([(-.43,-.24),(.43,-.24),(.201,-.489),(-.171,-.489)],.056,.009,'f7c85e')


def edge_tiles(p, name, colors, length, width, index):
    """Use printed faces for the long walks. Leave expansion joints in the road surface."""
    base,dark,glaze,_=colors
    a=length/2-.014
    b=width/2-.108
    for sign in (-1,1):
        def tile(x1,z1,x2,z2,ink,h=.036):
            pts=[(sign*(b-x),z) for x,z in ((x1,z1),(x2,z1),(x2,z2),(x1,z2))]
            print_face(p,pts,h,ink)
        ink = tint(base,(.12,.04,.24,.08,.17)[(index+sign)%5])
        tile(0,-a,.28,a,ink)
        tile(.34,-a,.383,a,dark)
        if name=='GdufeFs':
            for j in range(2):
                z=(j-.5)*a
                for side in (-1,1):
                    pts=[(sign*(b-x),v) for x,v in ((.033,z),(.14,z+side*a*.39),(.246,z))]
                    print_face(p,pts,.041,CUT if side==1 else glaze)
        elif index%2==0:
            tile(.051,-.096,.226,.096,glaze,.041)
            tile(.096,-.043,.182,.043,dark,.046)
        if index%9==2 and sign==(1 if index%2 else -1):
            tile(.019,-.286,.261,.286,dark,.048)
            for j in range(-3,4): tile(.047,j*.071-.014,.233,j*.071+.014,glaze,.052)
    if index%2==0:
        u=b-.41
        print_face(p,[(-u,a-.024),(u,a-.024),(u,a),(-u,a)],.035,'d3ae80')


def streets(book,plan):
    name=plan.name
    colors=WALKS[name]
    stamps=colors[-1]
    # Stop at cross streets, bridge abutments and raised forecourts. E3 has its own granite path.
    omit=[plan.guards.buffer(.35),plan.sport,plan.beds,plan.wet.buffer(.18)]
    omit += [s.outline for s in plan.sites.values() if s.form in ('yard','circle','dock','green')]
    if name=='GdufeFs': omit.append(box_at(49,-24,58,31,0))
    omit += [sh.Point(x,z).buffer(1.24) for x,z in stamps]
    for i,path in enumerate(plan.sidewalks):
        if plan.kinds[i]!='lane': continue
        for j,route in enumerate(plan.sidewalks):
            if j==i or route.disjoint(path): continue
            r=max(plan.widths[j],plan.widths[i])*.55
            omit.append(path.intersection(route).buffer(r,quad_segs=2))
    avoid=merge(omit)
    sh.prepare(avoid)
    paving={}
    for line,width,kind in zip(plan.sidewalks,plan.widths,plan.kinds,strict=True):
        if kind!='lane': continue
        for (x,z),(u,v) in zip(line.coords,line.coords[1:]):
            dx,dz=u-x,v-z
            run=hypot(dx,dz)
            count=int((run-1.6)/1.54)
            if count<1: continue
            length=(run-1.6)/count
            for i in range(count):
                f=(.8+(i+.5)*length)/run
                a,b=x+dx*f,z+dz*f
                if sh.dwithin(avoid,sh.Point(a,b),length*.5): continue
                key=(int(a>=0),int(b>=0))
                if key not in paving: paving[key]=book.part('Verge_%d%d'%key)
                p=paving[key]
                p.local((a,0,b),(0,degrees(atan2(dx,dz)),0))
                edge_tiles(p,name,colors,length,width,i)
    for j,(x,z) in enumerate(stamps):
        if not plan.ways['lane'].covers(sh.Point(x,z).buffer(1.1)):
            raise ValueError(f'{name}: off-centre pavement emblem {x,z}')
        if not j:
            first=book.part('Roundel_0',(x,0,z))
            emblem(first,name,colors)
        else: book.link(first,'Roundel_'+str(j),(x,0,z))
    if name=='GdufeGz':
        p=book.part('KapokFall')
        rng=Random(89)
        for j in range(104):
            x=(1 if j%2 else -1)*rng.uniform(2.03,4.04)
            z=rng.uniform(-11,6)
            p.local((18+x,.037,-133+z),(0,rng.random()*360,0))
            p.blade((0,0,0),(.176,.014,0),(0,0,.052),(0,.018,0),rng.choice((RED,'f07834','fba04c')))


def make():
    for name in WALKS:
        if not (RESOURCES/(name+"Plan.json")).is_file(): continue
        plan=Plan(name)
        book=Book(name+'Inlays')
        streets(book,plan)
        shore(book,plan)
        rooms(book,plan)
        book.save()
