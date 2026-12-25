"""Guangzhou International Campus. Local -Z faces the approach of each site."""
from __future__ import annotations

from math import cos, pi, sin, tau
from random import Random

from campus_detail import canopy_tag
from campus_facades import plaque
from campus_plan import OPEN, Plan, Plot
from campus_rooms import Room
from joinery import wall
from craft import Book, Part, Vector, CREAM, CORE, GOLD, NAVY, TEAL, tint
from garden import Y, cushion
from scut_arch import (BRICK, CLAY, DARK, FRAME, GLASS, STONE, JADE, EAVE,
                       academic, arch, glazing, hip, identifier, innovation, lobby, public_hall,
                       residence, service_deck)

LIGHT, FOAM, TILE = "ffe19a", "ffeed3", "225956"


def entry(book: Book, s: Plot) -> None:
    p = book.part(s.id,(s.x,0,s.z),(0,s.angle,0))
    if s.id!="SouthGate":
        span = s.w*.31
        x = -s.w*.34
        p.slab((x,1.37,0),(span,2.74,.62),BRICK,"Kraft",DARK)
        p.slab((x,2.78,0),(span+.27,.19,1.07),STONE,"Kraft",DARK)
        plaque(book,s,p,(x,1.56,-.35),span*.91,FRAME,.54)
        book.block((x,0,0),span,.67,2.87,parent=p)
        if s.id=="NorthGate":
            for side in (-1,1):
                u = side*6.1
                p.slab((u,1.62,0),(.48,3.24,1.12),BRICK,"Kraft",DARK)
                book.block((u,0,0),.48,1.12,3.24,parent=p)
            hip(p,0,0,14.8,3.74,3.42,.88)
            book.block((0,3.19,0),14.8,3.74,1.31,parent=p)
        return
    hall = book.part("SouthArchHall",parent=p)
    eave,ridge = 4.69,7.29
    depth = 3.52
    # Each straight pier and each curved vault extend to the back elevation.
    for x,r,spring,left,right in ((-8,2.35,1.77,-13.4,-4),(0,3.17,1.82,-4,4),(8,2.35,1.77,4,13.4)):
        head = max(eave,spring+r+.23)
        arch(hall,x,spring,r,left,right,head,-depth/2,depth,"994a3c")
        for a,b in ((left,x-r),(x+r,right)):
            book.block(((a+b)/2,0,0),b-a,depth,head,parent=hall)
            for j in range(1,17):
                # Recessed horizontal mortar joints end at the arch reveal.
                hall.slab(((a+b)/2,j*.258,-depth/2-.008),(b-a-.034,.012,.023),"ad6751","Kraft")
        book.block((x,spring+r-.39,0),2*r,depth,head-spring-r+.4,parent=hall)
        if x:
            for dx in (-.78,.78):
                hall.rod((x+dx,3.17,0),(x+dx,4.1,0),.021,DARK,n=5)
                hall.rod((x+dx,2.79,0),(x+dx,3.22,0),.261,"ca4835","Kraft",10,.239)
                hall.disc((x+dx,2.81,0),.193,.049,GOLD,"Gold",10)
    # A gabled brick face over the central barrel vault, no gap below the ridge.
    for a,b,h in ((-13.4,-4,eave),(-4,4,5.22),(4,13.4,eave)):
        def roofline(u):
            return ridge-(ridge-eave)*abs(u)/13.4
        outline = [(a,h),(b,h),(b,roofline(b))]
        if a<0<b:
            outline.append((0,ridge))
        outline.append((a,roofline(a)))
        hall.cut(outline,-depth/2,depth,"994a3c","Kraft",DARK,"994a3c")
    for side in (-1,1):
        end = side*13.9
        hall.panel([(0,ridge,-2.13),(end,eave-.096,-2.13),(end,eave-.096,2.13),(0,ridge,2.13)],
                   (0,.162,0),"475c52","Kraft","273e39")
        for v in (-2.14,2.14):
            hall.beam((0,ridge+.057,v),(end,eave-.039,v),.071,"beb6a1")
        for j in range(27):
            u = (j+.5)*end/27
            hall.slab((u,roofline(u)+.174,0),(.052,.044,4.24),"647267")
    hall.slab((0,5.58,-1.783),(.239,.57,.071),FRAME)
    book.block((0,eave,0),26.8,depth,ridge-eave,parent=hall)
    # The name stone occupies a grass island. Two paved approaches pass beside it.
    z,w = -5.04,12.26
    p.slab((0,.113,z),(w-.45,.226,.64),"908c80","Kraft",DARK)
    p.slab((0,.87,z),(w,1.33,.58),"e7e4d9","Kraft","c5c2b8")
    for slug,y,height in (("Plate_SouthGate",1.08,.72),("Inscription_GzicSouth",.459,.384)):
        board = book.part(slug,(0,y,z-.29),parent=p)
        wall(board,0,0,-.017,w-.37,height,.019,"e7e4d9","Book","e7e4d9")
    book.block((0,0,z),w,.66,1.54,parent=p)


def clock(book: Book, s: Plot) -> None:
    """A slim brick shaft, four white dials and a genuinely open bell chamber."""
    p = book.part(s.id,(s.x,0,s.z),(0,s.angle,0))
    h = 15.94
    p.slab((0,h/2,0),(2.33,h,2.33),"944533","Kraft",DARK)
    p.slab((0,.238,0),(2.91,.476,2.91),"a98d75","Kraft",DARK)
    for k in range(4):
        p.local((0,0,0),(0,90*k,0))
        for y in (3.92,7.56,11.25):
            wall(p,0,y,-1.184,.178,1.12,.052,FRAME)
            wall(p,0,y,-1.198,.064,.96,.031,LIGHT,"Lamplight")
        p.oval((0,14.39,-1.213),.912,.912,.097,FRAME,"Kraft",40)
        p.oval((0,14.39,-1.25),.831,.831,.056,"fff4d3","Lamplight",40)
        for j in range(12):
            dx,dy = sin(j*tau/12),cos(j*tau/12)
            p.beam((dx*.591,14.39+dy*.591,-1.291),(dx*.746,14.39+dy*.746,-1.291),.058,FRAME)
        p.stroke([(-.349,14.68,-1.34),(0,14.39,-1.34),(.441,14.79,-1.34)],.085,FRAME)
        p.slab((0,h,-1.22),(2.6,.19,.22),BRICK,"Kraft",DARK)
        for x in (-1.049,0):
            p.slab((x,h+1.84,-1.049),(.273,3.72,.273),BRICK,"Kraft",DARK)
        p.panel([(-1.32,h+3.71,-1.32),(0,h+5.33,0),(1.32,h+3.71,-1.32)],
                (0,-.131,0),JADE if k%2 else EAVE,"Origami",DARK)
        p.beam((-1.32,h+3.718,-1.32),(0,h+5.33,0),.06,JADE)
    p.local()
    p.slab((0,h+3.57,0),(2.48,.19,2.48),DARK)
    p.rod((0,h+.21,0),(0,h+3.55,0),.46,"ffc679","Lamplight",8,.27)
    p.rod((0,h+5.21,0),(0,h+6.02,0),.043,GOLD,"Gold",6,.009)
    book.block((0,0,0),2.91,2.91,h+6.02,parent=p)
    plaque(book,s,p,(0,1.53,-1.197),2.07,FRAME)


from scut_levels import Guide, House
from scut_exteriors import envelope
from scut_rooms import interiors


def make() -> None:
    plan = Plan("ScutGzic")
    book = Book(plan.name+"Halls")
    guide = Guide(book,plan.name)
    for site in plan.sites.values():
        if site.form=="gate":
            entry(book,site)
        if site.form in OPEN:
            continue
        if site.form=="tower":
            clock(book,site)
            continue
        for s in site.blocks:
            root = book.part(s.id,(s.x,0,s.z),(0,s.angle,0))
            brick = {"Create":STONE,"Arena":"e1daca","C1":"965044","D1":"b55d46",
                     "Health":"c49377","A5":"b87955","Cafe":"b46044","Core":"8c4035",
                     "D5Dining":"b36245","Nursery":"da9062","B1e":"864338"}.get(s.id,BRICK)
            if s.form=="house":
                brick = "ad604e" if s.id.startswith('F') else "984c3f"
            if s.form=="highrise":
                brick = "b67459"
            if s.room:
                h=House(guide,s,root)
                envelope(h,brick)
                interiors(h)
                continue
            upper = book.part("Upper_"+s.id,parent=root)
            base,top = lobby(book,s,root,upper,brick)
            if s.form in ("house","highrise"):
                residence(s,upper,base,top,brick)
            elif s.id=="Nursery":
                public_hall(s,upper,base,top,brick)
            else:
                academic(s,upper,base,top,brick)
    from scut_displays import rooms
    rooms(book,plan)
    guide.write('Floors')
    book.save()
