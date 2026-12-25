"""Subject-specific chalk, overhead signs and folding diagrams for the open classrooms."""
from __future__ import annotations

from typing import TYPE_CHECKING

from campus_detail import canopy_tag
from craft import CREAM, NAVY, CORE, GOLD, CUT, Part
from joinery import wall

if TYPE_CHECKING:
    from campus_rooms import Room

MINT = "83dbc4"
PEACH = "ff9477"
PAPER = (CUT, PEACH, GOLD, MINT)
BINDING = {
    "MealOne": "a94c37", "MealTwo": "357e75", "MealThree": "385683", "Mall": "bc783c",
    "FirstMeal": "a6412e", "SecondMeal": "257468",
    "Assembly": "266a67", "International": "923b42", "Courtyard": "374c71",
    "Office": "315f77", "Public": "345082", "Law": "883e39",
    "Language": "347665", "Management": "965225",
    "House3": "ab4737", "House5": "368376", "House7": "735281",
    "WangjiangHall": "2b607d", "SouthDining": "954536", "NorthDining": "33785c",
    "EastFood": "285c72", "WestCanteen": "ad582c", "Museum": "bb6351",
    "Library": "2b5782",
    "WestThree": "9a4032", "EastOne": "296372", "EastTwo": "277960",
    "Eng1": "336494", "Eng3": "984135", "Lab2": "257753",
    "Teach1": "29664b", "Teach6": "397959", "Research": "385d81",
    "Wenhui": "305969", "Lixing": "8a3f2b", "Information": "256067",
    "Yuwei": "903b37", "Zhiwei": "356456", "Observatory": "24426b",
    "Auditorium": "a03535", "Mingyuan": "974039", "MockCourt": "89352e",
    "Stacks": "336591", "Ziyuan": "794671", "Nan": "3d775d",
    "D5Dining": "ac422c",
    "Waterside": "2a7972", "Inside": "ad532f",
    "Meal1": "aa4638", "Meal2": "236b65",
    "RoundLibrary": "efb63d", "EastMeal": "257777", "WestMeal": "b84a2f",
    "JLab3": "2d5377", "TeachOne": "386157", "TeachTwo": "356497", "SharedLab": "ad4a39",
    "CanteenOne": "a64a36", "CanteenTwo": "267975", "CanteenThree": "365c7c",
    "Dining": "984932", "Halal": "21695e", "Huize": "9f3926",
    "Zhigong": "86402d", "Yingqiu": "32596b", "Huaizhou": "475c76",
    "TeachA": "33658a", "TeachB": "2d796c", "TeachE": "984b3e",
    "TeachG": "3c5a82", "TeachH": "8c4237", "LabB": "2b6d78",
    "DiningOne": "984836", "ZhongnanDining": "ad5234",
    "IntlCollege": "345c7d", "ExamCenter": "2e706d",
    "YantaTeach2": "9d4939", "YantaTeach3": "884638", "YantaDining": "a64b35",
}


def line(p: Part, a, b, dye: str, layer: int = 0, size: float = .03) -> None:
    """Chalk strips sit on the blackboard, with an extra layer for highlights."""
    z = -.004 - layer * .007
    p.beam((*a, z), (*b, z), size, dye, "Book", depth=.008)


def dot(p: Part, x: float, y: float, radius: float, color: str, layer: int = 1) -> None:
    p.oval((x, y, -.008 - layer * .007), radius, radius, .008, color, "Book", n=14)


def columns(p: Part) -> None:
    last = None
    for i, h in enumerate((.28, .43, .31, .68, .57, .49, .83)):
        x = (i-3)*.318
        wall(p, x, h*.5-.49, -.008, .206, h, .008, MINT)
        point = x, h-.38
        if last:
            line(p, last, point, GOLD, 1)
        dot(p, *point, .052, PEACH, 2)
        last = point
    line(p, (-1.13, -.533), (1.13, -.533), CUT)


def ledger(p: Part) -> None:
    for index in range(2):
        x = -.584 if index == 0 else .584
        wall(p, x, .438, -.008, .97, .149, .008, PEACH if index == 0 else MINT)
        for j in range(5):
            width = (.77, .48, .63, .73, .34)[(index+j) % 5]
            wall(p, x-.48+width*.5, .216-j*.14, -.008, width, .038, .008, CUT)
        line(p, (x-.49, -.48), (x+.49, -.48), GOLD, 0, .056)
    line(p, (0, -.509), (0, .51), GOLD)


def scales(p: Part) -> None:
    line(p, (0, -.405), (0, .496), CUT, size=.049)
    line(p, (-.42, -.462), (.42, -.462), GOLD, size=.086)
    line(p, (-.89, .303), (.89, .303), GOLD, 1, .049)
    dot(p, 0, .303, .11, PEACH, 2)
    for sign in (-1, 1):
        x = sign*.728
        for side in (-1, 1):
            line(p, (x, .26), (x+side*.348, -.227), CUT)
        p.cut([(x-.386,-.22),(x-.28,-.37),(x+.28,-.37),(x+.386,-.22)], -.015, .008, MINT)
        dot(p, x, .303, .05, CREAM, 2)


def signals(p: Part) -> None:
    for i in range(3):
        for j in range(4):
            x, y = i*.64-.64, (j-1.5)*.273
            if i<2:
                line(p, (x, y), (x+.64, y), CUT, size=.021)
                dy = -.273 if j%2 else .273
                line(p, (x, y), (x+.64, y+dy), MINT, 1, .018)
            dot(p, x, y, .079, PAPER[(i+j)%4], 2)
    for side in (-1, 1):
        line(p, (side*1.074, .36), (side*1.074, -.36), PEACH, size=.046)
        for end in (-1, 1):
            line(p, (side*1.074, end*.378), (side*.946, end*.378), PEACH)


def chatter(p: Part) -> None:
    for side in (-1, 1):
        x, y = side*.518, -side*.157
        p.cut([(x-.452,y+.295),(x+.448,y+.295),(x+.448,y-.213),(x+.198,y-.213),
               (x+.304,y-.395),(x-.07,y-.213),(x-.452,y-.213)], -.008, .008,
              MINT if side<0 else PEACH, "Book", CORE)
        for i in (-1, 0, 1):
            dot(p, x+i*.197, y+.032, .061, NAVY)
        for k in range(2):
            a = (.31+.16*k)*side
            line(p, (x+a, y+.362), (x+a*1.21, y+.455-k*.038), GOLD)


def streets(p: Part) -> None:
    stops = [(-1.118,.031),(-.71,.29),(-.317,-.11),(.23,-.11),(.672,.216),(1.035,.216)]
    for k, (x,y) in enumerate(stops):
        if k:
            line(p, stops[k-1], (x,y), CREAM, size=.062)
        dot(p, x, y, .083, PAPER[(k+1)%4])
        dot(p, x, y, .038, NAVY, 2)
        wall(p, x, y-.211, -.008, .208, .048, .008, MINT)


def pages(p: Part) -> None:
    for side in (-1,1):
        p.cut([(0,-.44),(.9*side,-.277),(.9*side,.53),(0,.332)],
              -.008,.008,CREAM if side<0 else MINT,"Book",CORE)
        for j in range(4):
            a = .18-.132*j
            line(p,(side*.144,a),(side*.734,a+.122),NAVY,1,.043)
    wall(p, 0, -.052, -.017, .055, .809, .009, PEACH)


def valley(p: Part) -> None:
    dot(p, .632, .298, .157, GOLD, 0)
    p.cut([(-1.157,-.133),(-.532,.468),(-.127,.13),(.187,.278),(.646,-.133)],-.008,.008,MINT)
    p.cut([(-.31,-.201),(.531,.114),(.734,-.031),(1.159,.258),(1.159,-.201)],-.015,.008,PEACH)
    for j in range(3):
        line(p, (-1.053+j*.257,-.265-j*.091), (1.129-j*.383,-.265-j*.091), CREAM)


PAIRS = {
    "Assembly": (signals, ledger), "International": (streets, chatter),
    "Courtyard": (pages, streets), "Office": (valley, ledger),
    "Public": (signals, pages), "Law": (scales, pages),
    "Management": (ledger, None), "Language": (chatter, valley),
}


def truss(p: Part) -> None:
    for y in (-.28,.28):
        line(p,(-1,y),(1,y),CUT)
    for n in range(6):
        x=n/3-1
        y=.28 if n%2 else -.28
        line(p,(x,y),(x+1/3,-y),MINT)
        dot(p,x,y,.042,GOLD,2)
    dot(p,1,-.28,.042,GOLD,2)


PAIRS.update({
    "Eng1": (signals, columns), "Eng3": (truss, scales), "Lab2": (truss, streets),
    "Teach1": (pages, signals), "Teach6": (streets, pages), "Research": (signals, truss),
    "Wenhui": (pages, valley), "Lixing": (truss, columns), "Information": (signals, ledger),
    "JLab3": (truss, signals), "TeachOne": (valley, pages),
    "TeachTwo": (columns, ledger), "SharedLab": (signals, columns),
    "TeachA": (chatter, pages), "TeachB": (signals, chatter), "TeachE": (pages, valley),
    "TeachG": (pages, chatter), "TeachH": (chatter, streets), "LabB": (signals, pages),
    "IntlCollege": (chatter, streets), "ExamCenter": (signals, pages),
    "YantaTeach2": (pages, chatter), "YantaTeach3": (valley, pages),
})


def chalk(room: Room, centre: float, width: float, side: int) -> None:
    """The board front is at -0.093 from the inside surface of the rear wall."""
    p, site, z = room.p, room.site, room.z
    scale = min(1.,width/2.8)
    p.local((centre,1.493,z-.093), scale=(scale,1,1))
    sketch = PAIRS[site.id][0 if side<0 else 1]
    if sketch:
        sketch(p)
    else:
        columns(p)
    room.turn(0,0)
    if side<0:
        canopy_tag(room.book,p,"Lesson"+site.id,(centre,2.482,z-.162),width*.93,.413,BINDING[site.id])
        for sign in (-1,1):
            p.slab((centre+sign*width*.352,2.438,z-.063),(.066,.236,.128),NAVY,"Kraft",CORE)
