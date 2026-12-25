"""Layered landscape, cut water edges, approaches, steps and actual bridge decks."""
from __future__ import annotations

from math import atan2, ceil, cos, degrees, hypot, sin, tau
from random import Random

import numpy as np
import shapely as sh

from campus_plan import Plan, GROUND, pairs, merge
from craft import Book, Part, Y, CREAM, GOLD, CORE, NAVY, KRAFT, CUT, RED, TEAL, PALE, SHADOW, tint
from fixtures import handrail


def stock(part: Part, region, height, color: str, material: str = "Card") -> None:
    for poly in sh.get_parts(sh.set_precision(region, .001)):
        if poly.area < .00001:
            continue
        triangles = sh.constrained_delaunay_triangles(poly)
        for face in sh.get_parts(triangles):
            points = list(face.exterior.coords)[:3]
            if face.exterior.is_ccw:
                points.reverse()
            part.face([(x, height(x, z), z) for x,z in points], color, material)


def partition(land, masks, facets) -> dict:
    """One owner per cell, assigned in print order before folding the hill."""
    lines = [shape.boundary for shape in [*masks, *facets] if not shape.is_empty]
    edges = sh.union_all(lines, grid_size=.001)
    cells = sh.get_parts(sh.polygonize(sh.get_parts(edges)))
    points = sh.point_on_surface(cells)
    sh.prepare(land)
    keep = sh.contains(land, points)
    cells, points = cells[keep], points[keep]

    def owner(polygons):
        result = np.full(len(points), -1)
        for i, shape in enumerate(polygons):
            sh.prepare(shape)
            result[(result < 0) & sh.covers(shape, points)] = i
        if np.any(result < 0):
            raise ValueError("No paper under a courtyard face")
        return result

    by_stock = {}
    for material, fold, cell in zip(owner(masks), owner(facets), cells, strict=True):
        by_stock.setdefault(material, {}).setdefault(fold, []).append(cell)
    return by_stock


def substrate(book: Book, plan: Plan) -> None:
    page = book.part("BindingBoard")
    page.flat(list(plan.edge.exterior.coords)[:-1], -.36, .52, "d19959", "Corrugated", "c07b4e", "8d684b")
    page.flat(list(plan.edge.exterior.coords)[:-1], -.89, .13, NAVY, "Book", "82363c")
    for component in plan.facets():
        for line in sh.get_parts(plan.land.boundary & component):
            if line.length <= .001:
                continue
            coords = list(line.coords)
            for (x,z),(u,v) in zip(coords, coords[1:]):
                for y1,y2,color in [(0,.064,"edbc71"),(.064,.143,"cc7144"),(.143,None,"a7573b")]:
                    a,b = plan.floor(x,z), plan.floor(u,v)
                    page.face([(x,a-y1,z),(u,b-y1,v),(u,b-y2 if y2 else -.36,v),
                               (x,a-y2 if y2 else -.36,z)],color,"Kraft")
    verge = plan.edge - plan.edge.buffer(-.31,join_style="mitre")
    road = plan.ways["street"]
    curb = road.buffer(.19,quad_segs=2) - road
    alleys = plan.ways["lane"]
    path = plan.ways["path"]
    seams = plan.pavement.boundary.buffer(.116,quad_segs=2)
    court = plan.sites["Youth" if plan.old else "Plaza"].outline
    wet = plan.wet
    links = merge([s.outline.buffer(.45,quad_segs=2) for s in plan.sites.values() if s.room])
    strata = [
        (verge, "b54b37", "Kraft"), (road, "778594", "Kraft"), (curb, "efd6a2", "Card"),
        (plan.banks, "f5c77e", "Torn"), (court, "ee9f73", "Kraft"),
        (seams, "d0a36a", "Kraft"), (alleys, "f6d79d" if plan.old else "ffe4b5", "Card"),
        (path, "fff0cd", "Card"), (links, "d99a69", "Kraft"),
        (plan.pavement.buffer(.5), "eab884", "Torn"),
        (wet.buffer(1.28), "b0cc73", "Torn"),
        (plan.beds.buffer(.63), "e2bb92", "Kraft"),
        (plan.land, "9abc76" if plan.old else "b1c974", "Origami")]
    # A single noded cut determines both sides of every inlay. Successive
    # differences rounded independently can leave slivers on a diagonal.
    facets = list(plan.facets())
    masks = [s for s, _, _ in strata]
    cells = partition(plan.land, masks, facets)
    for i, (_, color, material) in enumerate(strata):
        if i not in cells:
            continue
        p = book.part(f"CourtyardStock_{i:02}")
        for pieces in cells[i].values():
            stock(p, sh.coverage_union_all(pieces), plan.floor, color, material)
    # Narrow ink rule along the folded book edge.
    pin = plan.edge.buffer(-.156)
    stock(page,pin.boundary.buffer(.034) & plan.land,lambda x,z: plan.floor(x,z)+.004,GOLD,"Gold")
    for n,kind in enumerate(plan.kinds):
        if kind == "street":
            street_lines(page, plan.sidewalks[n], plan.widths[n], plan)
    if plan.pools:
        water(book, plan)


def street_lines(p: Part, path, width: float, plan: Plan) -> None:
    for k in range(1, int(path.length)-1, 4):
        a,b = path.interpolate(k), path.interpolate(k+2.34)
        # Keep the wide face on the road even on diagonal street segments.
        p.beam((a.x,.036,a.y), (b.x,.036,b.y), .115, "fff4c7", depth=.012, normal=Y)
    for side in (-1,1):
        line = path.offset_curve(side*(width/2-.29),quad_segs=2)
        stock(p,line.buffer(.045)&plan.land,lambda *_:.044,"fef2bf")
    stripes = {"Jiaogong": [(0,18,0),(217,12,0)], "Tonglu": [(10.8,25.14,107.5),(-119,28,43)],
               "GdutDxc": [(-122,123,90),(-100,127.45,90),(-55,133.21,90),(0,139.88,90)]}
    for x,z,angle in stripes.get(plan.name, ()):
        if path.distance(sh.Point(x,z))>width:
            continue
        p.local((x,0,z),(0,angle,0))
        for j in range(12):
            p.slab(((j-5.5)*width/14,.055,0),(width/28,.008,2.7),CREAM)
        p.local()


def water(book: Book, plan: Plan) -> None:
    rng = Random(719)
    # Follow the connected shoreline through the mouth of Keming's brook.
    # The inlet and lake retain individual editable meshes but share one cut.
    depth = []
    shore = plan.wet
    for i in range(4):
        inner = shore.buffer(-(.49+i*.38),quad_segs=4) if i<3 else sh.Polygon()
        depth.append(shore-inner)
        shore = inner
    basins = partition(plan.wet, list(plan.pools.values()), [plan.wet])
    for k, name in enumerate(plan.pools):
        shape = sh.coverage_union_all(basins[k][0])
        anchor = shape.representative_point()
        level = plan.floor(anchor.x, anchor.y)-GROUND if plan.terraces else 0
        p = book.part("Basin_"+name,(0,level,0))
        surface = book.part("Surface_"+name,(0,level,0))
        for i, dye in enumerate(("84ddd0","41b8bd","26869e","207284")):
            stock(p, shape & depth[i], lambda *_,n=i:-.11-.032*n, dye, "Card")
        stock(surface,shape,lambda *_:-.043,"64dcdf","Ripple")
        for _ in range(round(shape.area*.31)):
            x,z = (rng.uniform(a,b) for a,b in zip(shape.bounds[:2],shape.bounds[2:]))
            if not shape.contains(sh.Point(x,z).buffer(.52)):
                continue
            length = rng.uniform(.16,.48)
            p.flat([(x-length,z),(x,z+.028),(x+length,z),(x+.09,z-.023)],-.034,.008,
                   rng.choice(("d4fff2","9debde","f3f5ce")),"Washi")
        if name=="Welcome":
            p.rod((-39,-.13,18),(-39,.54,18),.33,KRAFT,top=.21)
            p.disc((-39,.62,18),.67,.08,"d3a970",edge="954834")
            for j in range(9):
                a=j*tau/9
                arc=[]
                for k in range(9):
                    t=k/8
                    arc.append((-39+cos(a)*t*1.26,.57+3.8*t*(1-t)-.59*t,18+sin(a)*t*1.26))
                p.stroke(arc,.028,"ddfff7","Frost")
            p.rod((-39,.64,18),(-39,1.62,18),.13,"acede9","Frost",8,.019)
            p.ring((-39,-.026,18),1.38,.035,.008,"ecfff9",n=32)


def crossing(book: Book, plan: Plan) -> None:
    if plan.old:
        footbridge(book,plan)
        return
    for i,mark in enumerate(plan.bridges):
        x,z = mark["x"],mark["z"]
        w,d = mark["width"],mark["depth"]
        deck = book.part(f"StreamBridge_{i}",(x,0,z),(0,mark["angle"],0))
        deck.slab((0,.051,0),(w,.129,d),"a56143","Kraft",CORE)
        count = ceil(w/.38)
        for n in range(count):
            deck.slab(((n+.5)*w/count-w/2,.127,0),(w/count-.009,.023,d-.04),
                      ("e3a66b","edb577","dd9960")[n%3],"Kraft",CUT)
        book.block((0,.015,0),w,d,.1235,role="Deck",parent=deck)
        for s in (-1,1):
            line = (d/2-.085)*s
            handrail(deck,(-w/2+.09,.137,line),(w/2-.09,.137,line),c="95443f",h=.97)
            book.block((0,.138,line),w,.145,1.01,role="Rail",parent=deck)
            deck.beam((-w/2,.11,line),(w/2,.11,line),.16,NAVY,depth=.14)
            for u in (-.37,.37):
                deck.rod((u*w,-.38,line),(u*w,.096,line),.131,"6b5e58",n=6)


def footbridge(book: Book, plan: Plan) -> None:
    site = plan.sites["Crossing"]
    span, rise, stock = plan.overpass
    half, run, level = site.d/2, site.w/2, GROUND
    y = level+rise
    p = book.part("Overpass", (site.x,0,site.z), (0,site.angle,0))
    p.slab((0,y-.187,0),(span*2,.3,site.d),NAVY,"Corrugated","2d5c6f")
    p.slab((0,y-.018,0),(span*2,.036,site.d-.04),"e8b283","Kraft",CUT)
    book.block((0,y-stock,0),span*2,site.d,stock,role="Deck",parent=p)
    # The visible diagonal cheeks close the space under the approaches. The
    # ramp collider interpolates the same top edge from the foot to the lip.
    for s in (-1,1):
        x=s*5.45
        for lane in (-.83,.83):
            p.rod((x,level,lane),(x,y-.34,lane),.32,"e1c69e",n=8,top=.395)
            p.rod((x,level,lane),(x,.32,lane),.43,NAVY,n=8)
            book.block((x,level,lane),.72,.72,y-.34,role="Wall",parent=p)
        p.cut([(s*run,level),(s*span,level),(s*span,y-.04)],-half,2*half,
              "347d7a","Corrugated",NAVY)
        book.block((s*(span+run)/2,level,0),site.d,run-span,rise,-90*s,"Ramp",p,rise)
        # The vertical end of the diagonal cheek is a solid abutment.
        # Neither the street below nor the top of the deck owns its interior.
        book.block((s*(span+.095),level,0),.19,site.d,rise-stock,role="Wall",parent=p)
        steps = ceil((run-span)/.34)
        for i in range(steps):
            a,b=i/steps,(i+1)/steps
            x0,x1=s*(run-(run-span)*a),s*(run-(run-span)*b)
            lo,hi=level+rise*a,level+rise*b
            dye = "efc48f" if i%2 else "eeb37c"
            p.panel([(x0,lo,-half+.09),(x1,hi,-half+.09),(x1,hi,half-.09),(x0,lo,half-.09)],
                    (0,-.033,0),dye,"Kraft",SHADOW)
            p.beam((x0,lo+.003,-half+.09),(x0,lo+.003,half-.09),.025,CUT,depth=.012)
        for h in (-1,1):
            side=h*(half-.069)
            # Seat the full 78 mm post foot on the ramp and share the last
            # column with the level deck. No metal lip in the turning lane.
            start=run-.08
            bottom=level+rise*(run-start)/(run-span)
            handrail(p,(s*start,bottom,side),(s*span,y,side),h=1.03,c=NAVY,shared_end=True)
            p.beam((s*start,bottom+.101,side),(s*span,y+.101,side),.155,"de6f3f")
            # Continuous side panels end at the scored edge, never above the rail.
            count=12
            for j in range(count):
                centre = (j+.5)/count
                top = level+1.03+rise*centre
                book.block((s*(run-centre*(run-span)),level,side),(run-span)/count,.15,
                           top-level,role="Rail",parent=p)
        side=s*(half-.069)
        handrail(p,(-span,y,side),(span,y,side),h=1.03,c=NAVY)
        book.block((0,y,side),span*2,.15,1.05,role="Rail",parent=p)
        for j in range(-6,7):
            p.slab((j,y+.43,side),(.9,.55,.042),"54a8ad" if j%3 else "e6894a","Card",CUT)
        p.slab((0,y-.116,s*half),(span*2,.142,.042),"e6b847","Gold")
