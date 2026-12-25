"""Kapok avenue, Caiyuan cascade, riverside and the north square."""
from math import sin, cos, tau
from random import Random

from campus_plan import Plan, box_at, merge
from campus_border import hem
from campus_ground import substrate, crossing
from campus_sport import make_sports
from campus_grove import dress
from gdufe_streets import streets
from campus_detail import canopy_tag
from craft import Book, CORE, CREAM, GOLD, NAVY, KRAFT, Vector
from garden import blossom


def waterfall(book, site):
    p = book.part("Stone_Caiyuan", (site.x, 0, site.z))
    rng = Random(1983)
    for step in range(3):
        y, z = 1.2*step, 1.2*step-1.26
        p.slab((0, (y+1.34)/2, z), (12, y+1.34, 1.2), "46636b", "Kraft", CORE)
        p.slab((0, y+1.36, z), (11.7, .04, 1.22), "67b8b8", "Ripple")
        for j in range(72):
            x = (j-35.5)*.16
            width = rng.uniform(.068, .157)
            p.slab((x, y+.76, z-.63), (width, 1.24, .05),
                   rng.choice(("7dbabc", "b5e4df", "4a99aa", "d2f1ef")), "Frost")
    p.slab((0, .12, -2.39), (12.3, .21, 1.05), "83cfcb", "Ripple", CORE)
    book.block((0, 0, -.42), 12.3, 5.06, 3.77, parent=p)
    rock = book.part("Inscription_GcFalls", (4.94, 2.28, -2.92), parent=p)
    rock.cut([(-1.3,-2.25), (-1.16,1.26), (-.51,2.11), (.36,2.22),
              (1.1,1.37), (1.29,-2.25)], 0, 1.25, "534740", "Torn", "71625c")
    book.block((0, -2.28, .62), 2.58, 1.25, 4.53, parent=rock)


def kapok(p):
    p.rod((0, 0, 0), (0, 5.6, 0), .255, "744835", "Kraft", 8, .075)
    for i in range(8):
        a = i*tau/4.4
        length = 2.1-.11*i
        x, z = cos(a)*length, sin(a)*length
        y = 3.32+.23*i
        p.rod((0, y-.68, 0), (x, y, z), .115, KRAFT, "Kraft", 7, .052)
        for k in (-1, 0, 1):
            tip = Vector((x+.27*k*sin(a), y+.31+.29*(k==0), z-.27*k*cos(a)))
            p.rod((x, y, z), tip, .054, KRAFT, n=5, top=.028)
            blossom(p, tip, .263, ("ed5335", "ff8053", "d84226")[k], 5, 2, seed=i*3+k)


def avenues(book, plan):
    reserve = [box_at(18, -152, 34, 14, 0), box_at(0, 90, 34, 28, 0),
               box_at(49, 23, 9, 6, 0), box_at(14, 15, 19, 13, 0),
               box_at(0, 131, 31, 22, 0), box_at(-2,-32,32,60,0)]
    for i, z in enumerate((-141, -136, -131, -126)):
        for side in (-1, 1):
            x = 18+side*4.1
            name = f"Crown_Kapok{i}_{side}"
            if i == 0 and side == -1:
                tree = first = book.part(name, (x, 0, z))
                kapok(tree)
            else:
                tree = book.link(first, name, (x, 0, z), (0, 37*i*side, 0))
            book.block((0, 0, 0), .51, .51, 5.6, role="Trunk", parent=tree)
            reserve.append(box_at(x, z, 3.2, 3.2, 0))
    for slug in ("Garden", "Pomegranate", "Grass"):
        s = plan.sites[slug]
        lawn = book.part("Read_"+slug, (s.x, 0, s.z))
        for side in (-1, 1):
            x, w = side*s.w*.302, s.w*.32
            lawn.slab((x, .058, 0), (w, .047, s.d*.68), "8db557", "Leaf", "6c9550")
            if slug == "Grass":
                continue
            for j in range(3):
                for k in range(4):
                    u, v = x+(j-1)*w/3, (k-1.5)*s.d*.145
                    lawn.disc((u, .176, v), .38, .195, "639345", "Leaf", 7)
                    blossom(lawn, Vector((u,.323,v)), .185, "ff8850" if slug=="Pomegranate" else CREAM,
                            6, 2, seed=k+j)
    return merge(reserve)


def square(book, plan):
    s = plan.sites["NameStone"]
    rock = book.part("Stone_GcNorth", (s.x, 0, s.z), (0,180,0))
    rock.cut([(-4.43,.02), (-3.91,1.38), (-2.84,1.8), (3.66,1.69), (4.48,.02)],
             -.57, 1.14, "e5bb7d", "Kraft", "9d6641")
    canopy_tag(book, rock, "GcNorth", (0,.913,-.64), 6.11, 1.02, "a03821")
    book.block((0,0,0), 8.96, 1.38, 1.8, parent=rock)
    plaza = plan.sites["Square"]
    p = book.part("Read_Zhengxin", (plaza.x,0,plaza.z))
    for i in range(4):
        p.ring((0,.045,0), 4.3+i*.8, .127, .018, "c5834f", n=48)
    for side in (-1,1):
        for j in range(3):
            x = side*(10+.64*j)
            p.beam((x, .15, -1.37), (x+side*.62, 3.53+.78*j, 1.25), .37, GOLD, "Gold")
            p.beam((x, .15, 1.37), (x+side*.62, 3.53+.78*j, -1.25), .36, "c58340")
        book.block((side*10.98, 0, 0), 2.62, 3.1, 5.32, parent=p)
    dock = plan.sites["Ferry"]
    p = book.part("PaperLanding", (dock.x,0,dock.z+.33))
    for i in range(8):
        p.slab((0,.073,(i-3.5)*.31), (5,.088,.301), "cd8b52", edge=CORE)
    book.block((0,0,0), 5, 2.48, .117, role="Deck", parent=p)


def commons(book, plan):
    flag = plan.sites["Flag"]
    p = book.part("Read_Flag", (flag.x,0,flag.z))
    p.slab((0,.24,0), (3.2,.48,2.1), CREAM, edge=CORE)
    p.rod((0,.48,0), (0,10,0), .083, NAVY, n=8)
    book.block((0,0,0), 3.2,2.1,.48, parent=p)
    book.block((0,0,0), .17,.17,10, parent=p)
    s = plan.sites["Steps"]
    p = book.part("Read_Steps",(s.x,0,s.z))
    # The public stair has open landings along both sides.
    for j in range(12):
        h = .04+.102*min(j+1,12-j)
        z = (j-5.5)*.62
        p.slab((0,h/2,z), (16,h,.62), "e5d7c3", edge=CORE)
        p.slab((0,h+.005,z-.26), (16,.01,.065), "b28b56")
        book.block((0,0,z),16,.62,h,role="Deck",parent=p)
    s = plan.sites["Club"]
    p = book.part("Read_Bay",(s.x,0,s.z))
    for j in range(4):
        r = 14.2+j*.47
        for side in (-1,1):
            x = r*side
            p.slab((x,.052,0),(.46,.036,27),"c86140",edge=CREAM)
            for k in range(24):
                a,b = k*tau/48,(k+1)*tau/48
                pts = [(rad*cos(t),.07,side*(13.5+rad*sin(t)))
                       for t,rad in ((a,r-.23),(a,r+.23),(b,r+.23),(b,r-.23))]
                p.panel(pts,(0,-.036,0),"c86140","Kraft",CREAM)
    skate = plan.sites["Skate"]
    p = book.part("Read_Skate",(skate.x,0,skate.z))
    p.slab((0,.042,0),(17,.042,11),"5badae",edge=CREAM)
    for side in (-1,1):
        for i in range(6):
            x = side*(4+i*.67)
            h = .098+.019*i*i
            p.slab((x,h/2,0),(.67,h,7),"e6a053",edge=CORE)
            book.block((x,0,0),.67,7,h,role="Deck",parent=p)
    canopy_tag(book,p,"GcBay",(0,1.45,5.12),7.6,1.21,NAVY)
    for x in (-3.3,3.3):
        p.slab((x,.75,5.24),(.13,1.5,.14),KRAFT)
    book.block((0,0,5.18),7.6,.23,2.06,parent=p)


def grove(p, index):
    # Shared low-poly crowns keep the long views down the central axis light.
    shades = ("448d71", "65925b", "7bab70", "428874", "8eb257", "649d81")
    h = 3.6+.35*(index%3)
    p.rod((0,0,0),(0,h,0),.21,KRAFT,n=7,top=.08)
    for i in range(5):
        a = tau*i/5
        x,z = 1.04*cos(a),1.04*sin(a)
        y = h+.38*(i%2)
        p.rod((0,1.95,0),(x,y,z),.086,KRAFT,n=5,top=.05)
        p.rod((x,y-.51,z),(x,y+.61,z),1.23,shades[(index+i%2)%6],"Leaf",7,.71)
    p.rod((0,h+.28,0),(0,h+1.67,0),1.72,shades[(index+2)%6],"Leaf",8,.67)


def make():
    plan = Plan("GdufeGz")
    book = Book(plan.name+"Gardens")
    substrate(book, plan)
    # Qiaoxin is a pale concrete pedestrian bridge. Step up onto a tiled
    # span above the gardens, then descend flush to the Lexue approach.
    bridge=plan.sites['Qiaoxin']
    deck=book.part('StreamBridge_0',(bridge.x,0,bridge.z),(0,bridge.angle,0))
    for j in range(48):
        x=(j-23.5)*.5
        h=.043+min(j+1,48-j,13)*.137
        deck.slab((x,h-.119,0),(.5,.238,4.92),'f0e9d8','Kraft',CORE)
        deck.slab((x,h+.002,0),(.013,.004,4.89),'b2ada1')
        book.block((x,h-.238,0),.5,4.92,.238,role='Deck',parent=deck)
        for side in (-1,1):
            line=side*2.372
            deck.slab((x,h-.13,line),(.5,.52,.22),'e2dfce',edge=CORE)
            if j%2==0:deck.rod((x,h,line),(x,h+.974,line),.048,'5b7276',n=6)
            book.block((x,h,line),.5,.141,1.04,role='Rail',parent=deck)
            if j in (4,11,18,29,36,43):
                deck.slab((x,(h-.183)/2,side*1.7),(.34,h-.183,.34),'eee8da',edge=CORE)
            if j<47:
                h1=.043+min(j+2,47-j,13)*.137
                for dy in (.317,.51,.7,.964):
                    deck.rod((x,h+dy,line),(x+.5,h1+dy,line),.026 if dy<.9 else .047,'566976',n=5)
            if j in (12,15,18,29,32,35):
                for k in range(7):
                    deck.rod((x+(k-3)*.138,h+.19,line+side*.097),(x+(k-3)*.146,h-.29-.047*(k%4),line+side*.139),.072,('729453','508271')[k%2],'Leaf',5,.021)

    bridge = plan.sites["Qiaoxin"]
    for side in (-1, 1):
        x,z = bridge.world(0,side*(bridge.d/2-.06))
        p = book.part("Read_Bridge"+str(side), (x, 0, z), (0, bridge.angle+(180 if side>0 else 0), 0))
        canopy_tag(book, p, "GcBridge"+str(side), (0,1.717,-.11), 3.36, .61, NAVY)
    waterfall(book, plan.sites["Caiyuan"])
    square(book, plan)
    commons(book, plan)
    make_sports(book, plan)
    hem(book, plan)
    layout=streets(book,plan,avenues(book,plan))
    dress(book,plan,layout,tree=grove,spacing=16,scatter=334,flowers=330)
    paper = book.part("DistantFold")
    paper.slab((0,-1.55,0), (375,.56,396), "a7c8a9", "Torn", CORE)
    book.save()
