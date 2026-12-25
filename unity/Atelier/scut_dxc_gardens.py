"""Wenya Square, the two north lakes, and the path across the ring road."""
from math import sin, cos, tau
from campus_plan import Plan, box_at, merge
import shapely as sh
from campus_border import hem
from campus_ground import crossing, footbridge, substrate
from campus_grove import dress
from campus_sport import make_sports
from craft import Book, CORE, CREAM, CUT, GOLD, KRAFT, NAVY
from scut_gardens import banyan, kapok


def square(book, plan):
    s = plan.sites["Plaza"]
    p = book.part("WenyaRings",(s.x,0,s.z))
    p.disc((0,.036,0),11.16,.011,"edc591","Kraft",64)
    for i,r in enumerate((4.68,6.23,8.17,10.04,10.97)):
        p.ring((0,.05,0),r,.137,.011,CREAM if i%2 else "b6694a",n=64)
    for j in range(32):
        a = tau*j/32
        p.beam((4.67*cos(a),.062,4.67*sin(a)),(11*cos(a),.062,11*sin(a)),.039,KRAFT)
    p.disc((0,.055,0),4.44,.018,"85b84e","Origami",48)
    p.ring((0,.066,0),4.49,.145,.019,CUT,n=48)
    space = [s.outline, box_at(-1.43,-31.05,45,27,-60)]
    master = None
    for i in range(5):
        for side in (-1,1):
            for shift in (0, 2, -2, 3, -3, 4, -4):
                x,z = plan.sites["SouthGate"].world(side*4.81,9+13.5*i+shift)
                point = sh.Point(x,z)
                if plan.available.contains(point) and plan.pavement.distance(point) > .85 and plan.beds.distance(point)>2.5:
                    break
            else:
                raise ValueError(f"Keep the kapok clear of the walkway at {i}, side {side}")
            tree = (book.link(master,f"Avenue_{i}_{side}",(x,.03,z),(0,53*i,0)) if master
                    else book.part("Avenue_0",(x,.03,z)))
            if not master:
                master = tree
                kapok(tree)
            book.block((0,0,0),.55,.55,5,role="Trunk",parent=tree)
            space.append(box_at(x,z,4.11,4.11,0))
    return space


def lakes(book, plan):
    s = plan.sites["Pavilion"]
    p = book.part("Yifang",(s.x,0,s.z))
    for x in (-1.87,1.87):
        for z in (-1.87,1.87):
            p.rod((x,0,z),(x,3.19,z),.132,CREAM,n=8)
            book.block((x,0,z),.28,.28,3.24,parent=p)
    for j in range(4):
        p.local(rot=(0,j*90,0))
        for i in range(-6,6):
            def rim(k):
                return (k*.45,3.1+.45*(k/6)**4,-2.7)
            a,b = rim(i),rim(i+1)
            p.panel([a,b,(0,4.94,0)],(0,-.146,0),"3d796c" if i%2 else "315a60","Origami",CORE)
            p.beam(a,b,.093,GOLD)
    p.local()
    book.block((0,3,0),5.4,5.4,1.99,parent=p)
    x,z = plan.sites["Bank"].front
    pier = book.part("QinLanding",(x,0,z))
    for i in range(15):
        pier.slab(((i-7)*.32,.04,.51),(.31,.06,2.53),
                  ("d38f56","ad6441","edab62")[i%3],"Kraft",CORE)
    book.block((0,.02,.51),4.8,2.53,.05,role="Deck",parent=pier)
    # A paper islet stands in open water, with an aerial and boat exclusion volume.
    isle = book.part("Huxin",(53,0,82))
    isle.disc((0,.02,0),2.8,.32,KRAFT,"Torn",12)
    isle.disc((0,.217,0),2.67,.112,"99b750","Origami",12)
    book.block((0,-.38,0),5.7,5.7,1,parent=isle)
    tree = book.part("IslandTree",(0,.262,0),parent=isle)
    banyan(tree,1)
    book.block((0,0,0),.6,.6,4.8,role="Trunk",parent=tree)
    pool = book.part("SwimLanes",(-36,0,34))
    for side in (-1,1):
        for j in range(3):
            u = side*5+2*(j-1)
            pool.beam((u,.013,-8),(u,.013,8),.055,"f8d874")
    return [box_at(x,z,5,4,0),plan.sites["Swimming"].outline]


def make():
    plan = Plan("ScutDxc")
    for site in plan.sites.values():
        if site.form != "gate" or site.id == "SouthGate":
            continue
        for side in (-1,1):
            pier = sh.Point(site.world(side*(site.w/2-.87),0))
            if any(path.distance(pier)<1.45 for path in plan.sidewalks):
                raise ValueError(f"{site.id} pier too close to a walking route")
    book = Book(plan.name+"Gardens")
    substrate(book,plan)
    crossing(book,plan)
    footbridge(book,plan)
    make_sports(book,plan)
    hem(book,plan)
    from scut_streets import street
    reserve=street(book,plan,merge(square(book,plan)+lakes(book,plan)))
    dress(book,plan,reserve,tree=banyan)
    p = book.part("PearlRiver")
    p.slab((0,-1.76,0),(428,.67,442),"a2c693","Torn",CORE)
    p.local((121,0,-142),(0,-60,0))
    p.slab((0,-1.34,0),(417,.11,46),"71bcbd","Washi",NAVY)
    for i in range(-12,13):
        p.slab((i*14,-1.27,11*sin(i*1.74)),(6+(i%4),.023,.32),"c4dfd8")
    book.save()
