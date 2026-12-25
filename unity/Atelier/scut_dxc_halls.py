"""Brick screens and folded roofs along SCUT's University Town axis."""
from math import cos, sin, radians

from campus_plan import OPEN, Plan
from campus_detail import canopy_tag, elevation
from campus_facades import Stock, plaque, roof, shell
from campus_rooms import Room
from craft import Book, CORE, CREAM, CUT, GOLD, KRAFT, NAVY, RED, tint

BRICK, TILE, GLASS = "b75540", "405e67", "397889"


def gate(book, s):
    p = book.part(s.id, (s.x, 0, s.z), (0, s.angle, 0))
    if s.id == "SouthGate":
        # Leave a walk-through on the right of the engraved stone.
        x = -4.95
        p.slab((x, .22, 0), (8.72, .4, 2.7), "b57952", "Kraft", CORE)
        p.slab((x, .48, 0), (8.29, .14, 2.46), CUT, "Book", KRAFT)
        p.cut([(-8.56,.55),(-8.04,1.74),(-6.61,2.07),(-3.28,2.16),
               (-1.79,1.69),(-1.26,.55)], -.59, 1.23, "e8cda2", "Kraft", KRAFT)
        plaque(book, s, p, (x,1.25,-.61), 5.91, "f5e6c2", .87)
        canopy_tag(book, p, "DxcSouth", (x,.271,-1.38), 5.58,.33,BRICK)
        for i in range(27):
            p.disc((x+.29*(i-13), .61, -.965), .184, .18,
                   ("dd4645","e27656","b82631")[i%3], "Origami", 6)
        book.block((x,.03,0),8.72,2.87,2.12,parent=p)
        return
    for side in (-1,1):
        x = side*(s.w/2-.87)
        p.slab((x,1.59,0),(1.23,3.16,1.57),BRICK,"Kraft",CORE)
        p.slab((x,3.21,0),(1.45,.17,1.79),CREAM,edge=KRAFT)
        p.slab((x,3.4,0),(.83,.22,.91),"ffe6a2","Lamplight")
        book.block((x,0,0),1.46,1.79,3.53,parent=p)
    plaque(book,s,p,(-s.w/2+.87,1.99,-.82),1.14,NAVY,.54)


from scut_levels import Guide, House
from scut_exteriors import envelope
from scut_rooms import interiors


def make():
    plan = Plan("ScutDxc")
    book = Book(plan.name+"Halls")
    guide = Guide(book,plan.name)
    for s in plan.sites.values():
        if s.form == "gate":
            gate(book,s)
        if s.form in OPEN:
            continue
        root = book.part(s.id,(s.x,0,s.z),(0,s.angle,0))
        paper = {"library":"a44e39","teaching":"cf7455","house":"e09067",
                 "highrise":"c27555","courtHouse":"bcad91","gym":"ada991",
                 "lab":"cf6747","school":"be5942"}.get(s.form,BRICK)
        if s.room:
            h=House(guide,s,root)
            envelope(h,paper)
            interiors(h)
            continue
        upper = book.part("Upper_"+s.id,parent=root)
        ink = Stock(paper,"f6e0bc","334e5b",TILE,tint(paper,-.31))
        y = shell(book,s,root,upper,ink,False)
        roof(upper,s,ink,y,False)
        elevation(book,s,root,upper,ink,False,y)
    from scut_displays import rooms
    rooms(book,plan)
    guide.write('Floors')
    book.save()
