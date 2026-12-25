"""Lanes, paper groves, reading benches, park pavilions and the distant skyline."""
from __future__ import annotations

from math import atan2, ceil, cos, degrees, floor, hypot, sin, tau
from random import Random

import shapely as sh

from campus_border import street_edges, river_edges
from campus_margins import river_valley, old_lane, city_block
from campus_river import willow, flock, hills
from campus_plan import Plan, GROUND, OPEN, SPORT, box_at, merge
from craft import (
    Book, Part, KRAFT, NAVY, RED, CREAM, CUT, CORE, SHADOW, PALE, GOLD, TEAL,
    Vector, X, Y, Z, tint,
)
from fixtures import bench
from garden import bough, cushion, CANOPY, CYPRESS, EMBER, BLOOM, LEMON, blossom, tuft


def lamp(p: Part) -> None:
    p.rod((0,0,0),(0,.32,0),.164,NAVY,n=8,top=.115)
    p.rod((0,.32,0),(0,2.88,0),.072,"2b5463",n=6,top=.049)
    for h in (.32,2.61,2.8):
        p.disc((0,h,0),.092,.071,GOLD,"Gold",8,edge=SHADOW)
    p.rod((0,2.84,0),(0,3.36,0),.179,"ffdf83","Lamplight",6,.276)
    p.rod((0,3.36,0),(0,3.57,0),.353,NAVY,"Card",6,.084)
    p.disc((0,3.62,0),.06,.061,RED,n=6)
    for j in range(6):
        a=j*tau/6
        p.beam((.18*cos(a),2.84,.18*sin(a)),(.279*cos(a),3.36,.279*sin(a)),.031,TEAL)


def grove_tree(p: Part, index: int) -> None:
    rng=Random(901+index)
    palette=(CANOPY,CYPRESS,LEMON,EMBER,BLOOM,CANOPY)[index]
    trunk=[Vector(q) for q in ((0,-.05,0),(.02,.5,-.01),(-.06,1.66,.01),(.05,2.45,0),(.12,3.12,0),(-.12,4.52,.19))]
    bough(p,trunk,.244,.044)
    for k in range(5):
        a=k*tau/5
        p.rod((.291*cos(a),.012,.291*sin(a)),(.01,.262,-.005),.062,"83402b","Kraft",5,.042)
    for j in range(8):
        angle=j*2.399
        d = X*cos(angle)+Z*sin(angle)
        tip = d*rng.uniform(.92,1.71)*(1-j/11)+Y*(3.4+j*.299)
        start = trunk[3+j//5]
        joint = start.lerp(tip,.47)-Y*.141
        bough(p,[start,joint,tip],.108,.035,6)
        for k in range(3):
            normal = (d*(.95-k*.25)+Y*(.81+.48*k)).normalized()
            q=tip+Y*(k-.5)*.247+d.cross(Y)*(.238*(k-1))
            dye = palette[(k+j%3)%5]
            radius = rng.uniform(.82,1.29)
            cushion(p,q,radius,.846,dye,normal,j*3+k)
        for k in range(6):
            a=k*tau/6
            stem = X*cos(a)+Z*sin(a)
            q=tip+.74*stem+Y*rng.uniform(-.35,.42)
            if index==4 and k%2:
                blossom(p,q,.23,palette[3],forward=(stem+Y).normalized(),seed=j)
            else:
                p.blade(q,q+stem*.57+Y*.256,stem.cross(Y)*.22,Y*.17,palette[2+k%3],"Leaf")


def gazebo(book: Book, plan: Plan, name: str, x: float,z: float, w: float, count: int, turns: int) -> None:
    h = plan.floor(x,z)
    p=book.part(name,(x,h,z))
    radius=w*.42
    p.disc((0,.144,0),radius+.44,.18,"ddaa70","Kraft",count,edge="914f3a")
    p.disc((0,.168,0),radius+.38,.024,PALE,"Card",count,edge=CREAM)
    for i in range(count):
        a=(i+.5)*tau/count
        x0,z0=radius*cos(a),radius*sin(a)
        p.rod((x0,.165,z0),(x0,3.19,z0),.112,"a73e2b","Kraft",8)
        p.rod((x0,.159,z0),(x0,.51,z0),.168,NAVY,"Card",8,.15)
        p.disc((x0,2.84,z0),.168,.131,GOLD,"Gold",8)
        book.block((x0,.16,z0),.26,.26,3,parent=p)
    # Every pair of opposite edges spans an inscribed rectangle. Their
    # union is exactly the even-sided polygon, including its pointed ends.
    # Press both tiers to match the projecting lower step.
    for r,h in ((radius+.44,.144),(radius+.38,.168)):
        alpha=tau/(2*count)
        for j in range(count//2):
            normal=(2*j+1)*alpha
            book.block((0,0,0),2*r*sin(alpha),2*r*cos(alpha),h,
                       90-degrees(normal),role="Deck",parent=p)
    for tier in range(turns):
        base=3.1+tier*.95
        r=radius*(1.43-tier*.39)
        for j in range(count):
            a,b=(j+.5)*tau/count,(j+1.5)*tau/count
            def tip(t, span, height):
                return (cos(t)*span,height,sin(t)*span)
            last=tier==turns-1
            core=.16 if last else r*.59
            peak=base+(1.41 if last else .86)
            eave=[tip(a,r,base+.185),tip((a+b)/2,r*.98,base-.06),tip(b,r,base+.185)]
            ridge=[tip(t,core,peak) for t in (a,(a+b)/2,b)]
            p.band(eave,ridge,(0,-.116,0),"30526c" if j%2 else "3c6779","Origami",CORE,"843d2e")
            p.beam(eave[0],ridge[0],.087,TEAL)
        if not last:
            p.rod((0,base+.79,0),(0,base+1.41,0),core,"ac4831",n=count)
    p.rod((0,peak-.12,0),(0,peak+.49,0),.24,"ffc443","Gold",count,.025)


def pocket_garden(book: Book, plan: Plan) -> None:
    if plan.old:
        gazebo(book,plan,"ChulanReading", -94.75,21.23,5.7,6,1)
        p=book.part("YouthSeal",(-85.5,GROUND,-5.1))
        p.disc((0,.018,0),3.6,.024,"efba83",n=8)
        p.ring((0,.03,0),3.156,.061,.009,CREAM,n=8)
        p.ring((0,.032,0),1.7,.069,.008,"ac663e",n=24)
        for j in range(12):
            a=j*tau/12
            p.flat([(cos(a)*.16,sin(a)*.16),(cos(a-.21)*1.12,sin(a-.21)*1.12),
                    (cos(a)*1.54,sin(a)*1.54),(cos(a+.21)*1.12,sin(a+.21)*1.12)],
                   .031,.009,TEAL if j%2 else RED)
    else:
        gazebo(book,plan,"Ridge", -50,-70.5,5.7,6,2)
        gazebo(book,plan,"CloudRoof", -59.5,-114,6.4,8,1)


def horizon(book: Book, plan: Plan) -> None:
    rng=Random(3942)
    p=book.part("DistantFold")
    if plan.old:
        street_edges(p,Random(2191))
        old_lane(p,plan,Random(1971))
        # Narrow silhouettes of the city outside the two gates.
        for x in range(-112,228,10):
            if abs(x)<9 or abs(x-217)<9 or x>=220:
                continue
            for side in (-1,1):
                edge = 58 if x<0 else 41
                z=(edge if side>0 else -53)+side*rng.uniform(9,21)
                w,h=rng.uniform(7,9.43),rng.uniform(6,19)
                dye=rng.choice(("c69475","d89f85","afbec5","d3aa81"))
                city_block(p,x,z,side,w,h,dye,x//10+side*2)
    else:
        river_edges(p,Random(983))
        river_valley(p,plan,Random(8377))
        hills(p,plan)
        flock(book,plan)


def dress(book: Book, plan: Plan, furniture: sh.Geometry, *, tree=grove_tree, spacing=8, scatter=1650, flowers=810) -> None:
    rng=Random(1969 if plan.old else 2014)
    scut=plan.name in ("ScutGzic","ScutDxc") and getattr(plan,"storeys",False)
    variants={}
    used=[]
    lamps=[]
    chairs=[]
    seedbeds=[]
    obstacles = plan.beds | plan.guards | plan.sport | furniture
    if plan.old:
        obstacles=obstacles | sh.Point(-94.75,21.23).buffer(3.7)
    # Keep street lamps, benches and crowns to the sides of the sight line
    # between a visitor approaching on foot and the lettering above the door.
    approaches = sh.MultiLineString([[s.front,s.world(0,-s.d/2-8.42)]
                                     for s in plan.sites.values() if s.room])
    aprons = approaches.buffer(1.33,quad_segs=3)
    frontage = plan.beds | plan.guards
    reserve = plan.land.buffer(-.51) - merge([obstacles.buffer(.56),plan.signs,aprons,
                                              plan.banks,plan.pavement.buffer(.25)])
    sh.prepare(reserve)
    def place(x: float, z: float, radius: float):
        # Leave a pocket of open sky above the two arrival forecourts.
        if plan.entry.distance(sh.Point(x,z)) < 2.96 + radius*1.66:
            return False
        if not sh.contains_xy(reserve,x,z):
            return False
        if min(((x-u)**2+(z-v)**2-(radius+r)**2 for u,v,r in used),default=1)<0:
            return False
        used.append((x,z,radius))
        return True
    def copy(name,kind,x,z,yaw,scale,draw):
        base=(x,plan.floor(x,z),z)
        if kind not in variants:
            node=book.part(name,base,(0,yaw,0),scale=(scale,)*3)
            variants[kind]=node
            draw(node)
            return node
        return book.link(variants[kind],name,base,(0,yaw,0),scale=(scale,)*3)
    for line,width,kind in zip(plan.sidewalks,plan.widths,plan.kinds,strict=True):
        lamp_spacing=(22 if kind!="path" else 34) if scut else (15 if kind!="path" else 20)
        for n in range(3,int(line.length),lamp_spacing):
            a,b=line.interpolate(n),line.interpolate(n+.2)
            t=atan2(b.y-a.y,b.x-a.x)
            for side in (1,-1):
                x=a.x-sin(t)*side*(width*.5+.61)
                z=a.y+cos(t)*side*(width*.5+.61)
                if plan.floor(x,z)>GROUND+.03 or not place(x,z,.91):
                    continue
                if rng.random()<.34 and reserve.buffer(.22).contains(box_at(x,z,2.18,.78,-degrees(t))):
                    yaw=-degrees(t)+(180 if side<0 else 0)
                    seat=copy(f"Read_{len(chairs):03}","chair",x,z,yaw,1,bench)
                    book.block((0,0,.024),2.09,.668,1.288,role="Bench",parent=seat)
                    chairs.append(seat)
                else:
                    light=copy(f"Post_{len(lamps):03}","lamp",x,z,0,1,lamp)
                    book.block((0,0,0),.256,.256,2.84,role="Wall",parent=light)
                    lamps.append(light)
                break
    grove = 0
    def plant(x,z,forced=None):
        nonlocal grove
        # Preserve the sight line from the east gate across the pool to the
        # museum sign, and the central aisle through the college library.
        if plan.old and -55 < x < -12 and abs(z-18) < 2.18:
            return
        if plan.name=="Tonglu" and -34 < z < 20 and abs(x-z*.344) < 2.28:
            return
        index = forced if forced is not None else rng.choice((0,0,1,1,2,3,4,5) if plan.old else (0,1,2,3,3,4,5))
        scale=rng.uniform(.86,1.36 if plan.old else 1.25)
        gap=scale*1.79
        if not place(x,z,gap):
            return
        if obstacles.distance(sh.Point(x,z))<scale*1.92 or plan.edge.boundary.distance(sh.Point(x,z))<scale*1.09:
            used.pop()
            return
        shore = "Keming" in plan.pools and plan.pools["Keming"].distance(sh.Point(x,z))<5.48
        # Keep the original rooted trunk and collision volume. Prune only the
        # crown above its fork, according to the wall and doorway clearances.
        # Group widths by quarters so adjacent trees can share a mesh.
        point=sh.Point(x,z)
        clearance=min(frontage.distance(point)-.51,approaches.distance(point)-.62)
        width=max(.25,min(3.25,.25*floor(clearance*4/scale)))
        def foliage(p: Part) -> None:
            if shore:
                willow(p)
            else:
                tree(p,index)
            span=max(hypot(u,v) for u,v,_ in p.vertices)
            if span>width:
                # Part stores Blender XYZ with +Z up. Below the fork all
                # sections remain on the original scale, including roots.
                factor=width/span
                def fold(h):
                    return 1-(1-factor)*max(0,min(1,(h-1.79)/.57))
                p.vertices=[(u*fold(h),v*fold(h),h) for u,v,h in p.vertices]
                p.lookup.clear()

        family="willow" if shore else index
        trunk=copy(f"Crown_{grove:04}",(family,width),x,z,rng.random()*360,scale,foliage)
        book.block((0,0,0),.466,.476,2.39,role="Trunk",parent=trunk)
        grove+=1
    for line,width,kind in zip(plan.sidewalks,plan.widths,plan.kinds,strict=True):
        if kind=="path":
            continue
        for n in range(3,int(line.length)-1,6 if plan.old else 15 if scut else spacing):
            a,b=line.interpolate(n),line.interpolate(n+.1)
            angle=atan2(b.y-a.y,b.x-a.x)
            for side in (-1,1):
                x=a.x-sin(angle)*side*(width*.5+1.06)
                z=a.y+cos(angle)*side*(width*.5+1.06)
                plant(x,z)
    x0,z0,x1,z1=plan.edge.bounds
    for _ in range(1700 if plan.old else 460 if scut else scatter):
        x,z = rng.uniform(x0,x1), rng.uniform(z0,z1)
        if not plan.old and x<-24 and z<-55:
            plant(x,z,1 if rng.random()<.65 else 3)
        elif plan.old or rng.random()>.32:
            plant(x,z)
    for j in range(710 if plan.old else flowers):
        x,z=rng.uniform(x0,x1),rng.uniform(z0,z1)
        if not place(x,z,.38):
            continue
        def leaves(p):
            # Offset the three paper centres around the stem cluster so their
            # flat discs never coincide, even on the smallest linked clump.
            for n in range(6):
                angle=tau*n/6+rng.uniform(-.117,.117)
                r=rng.uniform(.209,.318)
                base=Vector((r*cos(angle),-.029,r*sin(angle)))
                height=rng.uniform(.19,.31)
                tuft(p,base,height,LEMON,n,4)
                if n%2:
                    tip=base+Y*(height+.054)
                    p.rod(base,tip,.012,CYPRESS[1],"Leaf",5,.009)
                    blossom(p,tip,.095,rng.choice((GOLD,RED,"ffa977",CREAM)),seed=n)
        shrub=copy(f"Sprig_{len(seedbeds):03}",f"shrub{j%6}",x,z,j%180,rng.uniform(.65,1.22),leaves)
        seedbeds.append(shrub)
    print(plan.name, "trees", grove, "lamps", len(lamps), "benches", len(chairs), "flowers", len(seedbeds))
