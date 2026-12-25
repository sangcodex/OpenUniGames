"""GZIC's covered lake crossing, kapok, palm avenues and athletics grounds."""
from __future__ import annotations

from math import cos, sin
from random import Random

from campus_plan import Plan, box_at, merge
import shapely as sh
from campus_border import hem
from scut_arch import BRICK, DARK, arch, hip
from south_cycles import _roof, _stand
from campus_detail import canopy_tag
from campus_ground import crossing, substrate
from campus_grove import dress
from campus_margins import city_block
from campus_sport import make_sports
from craft import Book, Part, Vector, CORE, CREAM, CUT, GOLD, KRAFT, NAVY, RED, TEAL, tint
from garden import BLOOM, CANOPY, CYPRESS, LEMON, Y, blossom, bough, cushion

TILE, SHADE, CLAY = "27695c", "193e45", "b74733"


def gallery(book: Book, plan: Plan) -> None:
    """The canopy shares the exact axis and ends of the walkable bridge."""
    site = plan.sites["CoreBridge"]
    p = book.part("RainGallery", (site.x,0,site.z), (0,site.angle,0))
    half, edge = site.w/2, site.d/2-.14
    bays = 10
    for side in (-1,1):
        z = edge*side
        p.slab((0,3.26,z),(site.w+.51,.23,.19),"684939","Kraft",CORE)
        p.slab((0,3.137,z),(site.w+.32,.052,.088),"ffe889","Lamplight")
        p.slab((0,1.221,z),(site.w,.071,.157),GOLD,"Gold",CORE)
        for j in range(bays+1):
            x = (j/bays-.5)*(site.w-.45)
            p.slab((x,2.174,z),(.144,2.192,.17),"b99d75","Kraft",CORE)
            book.block((x,1.11,z),.15,.19,2.27,parent=p)
            for i in (-1,1):
                if 0 <= j+i <= bays:
                    p.beam((x,2.42,z),(x+.59*i,3.17,z),.101,GOLD)
            if j in (2,5,8):
                p.slab((x,-.13,z),(.626,.411,.56),"9c8d71",edge=CORE)
                p.slab((x,1.278,z),(.424,.114,.39),CLAY,"Kraft",CORE)
        for j in range(bays):
            a,b = (j/bays-.5)*site.w, ((j+1)/bays-.5)*site.w
            edge_z = z+side*.392
            p.panel([(a,3.53,edge_z),(a,4.06,0),(b,4.06,0),(b,3.53,edge_z)],
                    (0,-.18,0),tint(TILE,.028*(j%3)),"Origami",SHADE)
            for k in range(6):
                u = a+(k+.5)*(b-a)/6
                p.beam((u,3.545,edge_z),(u,4.08,0),.057,"458671")
        p.slab((0,3.434,z+side*.398),(site.w+.11,.151,.088),CUT,edge=KRAFT)
        # Open lattice between the braces below each eave.
        for j in range(bays):
            x = (j+.5-bays/2)*(site.w-.45)/bays
            p.slab((x,2.81,z),(3.36,.065,.1),"744639","Kraft")
            for k in range(-3,4):
                p.slab((x+k*.32,2.984,z),(.041,.317,.072),"94704c","Kraft")
        p.slab((0,3.409,z+side*.32),(site.w,.045,.107),"ffd083","Lamplight")
        p.slab((0,.115,z+side*.175),(site.w,.16,.14),"b5ae91","Kraft")
    p.slab((0,4.124,0),(site.w+.11,.171,.213),TILE,"Kraft",GOLD)
    for j in range(bays+1):
        x = (j/bays-.5)*(site.w-.45)
        p.slab((x,3.286,0),(.159,.183,edge*2+.19),CLAY,edge=CORE)
        if 0<j<bays:
            p.rod((x,3.008,0),(x,3.21,0),.038,GOLD,n=5)
            p.rod((x,2.642,0),(x,3.017,0),.173,"ffe397","Lamplight",8,.214)
            p.disc((x,2.656,0),.192,.06,RED,n=8)
    book.block((0,3.087,0),site.w+.33,site.d+.52,1.14,parent=p)
    for j,side in enumerate((-1,1)):
        canopy_tag(book,p,"GzicRain"+str(j),(half*side,3.273,0),3.01,.456,SHADE,-90*side)


def lilies(book: Book, plan: Plan) -> None:
    basin = plan.pools["CampusLake"]
    fringe = basin.buffer(-.381) - basin.buffer(-1.31) - plan.guards.buffer(.37) - plan.signs.buffer(1.7)
    sh.prepare(fringe)
    p = book.part("FoldedLotus")
    rng = Random(777)
    for n in range(2100):
        x,z = rng.uniform(-72,74),rng.uniform(-14,14)
        if not sh.contains_xy(fringe,x,z):
            continue
        r = rng.uniform(.14,.316)
        # Each lily pad has a triangular slit cut towards the current.
        p.flat([(x,z)]+[(x+r*cos(t*.59),z+r*sin(t*.59)) for t in range(11)],
               -.017+.0003*(n%11),.014,rng.choice(("43875a","77bb69","4c9c7d")),"Leaf",CORE)
        if n%4 == 1:
            top=Vector((x,.14,z))
            p.rod((x,-.06,z),top,.012,TEAL,"Leaf",5)
            blossom(p,top,.238,("ffc2b5","fff8df","ef7f7f")[n%3],seed=n)


def banyan(p: Part, index: int) -> None:
    """Two layers of broad leaves on each fork, with a few hanging roots."""
    rng = Random(901+index)
    palette = (CANOPY, CYPRESS, LEMON, CYPRESS, CANOPY, CANOPY)[index]
    if index == 1:
        # Narrow evergreens break up the sight line between broad canopies.
        p.rod((0,0,0),(0,6.47,0),.137,"89745b","Kraft",6,.042)
        for i in range(4):
            y = 1.85+i*.98
            p.rod((0,y,0),(0,y+2.13,0),1.07-i*.157,palette[i],"Leaf",9,.036)
        return
    trunk = [Vector(q) for q in ((0,-.05,0),(.02,.5,-.01),(-.06,1.66,.01),
                                 (.05,2.45,0),(.12,3.12,0),(-.12,4.52,.19))]
    bough(p,trunk,.244,.044,6)
    for j in range(7):
        a = j*2.39996
        radial = Vector((cos(a),0,sin(a)))
        across = Vector((-sin(a),0,cos(a)))
        tip = radial*rng.uniform(1.31,1.65)*(1-j/9)+Y*(3.41+j*.329)
        root = trunk[3+j//4]
        joint = root.lerp(tip,.57)-Y*.19
        bough(p,[root,joint,tip],.108,.038,5)
        if j<3:
            p.rod(joint,joint-Y*rng.uniform(.44,.98),.028,"955136","Kraft",4,.011)
        for k in range(2):
            normal = (radial*(1.1-.6*k)+Y*(.64+.84*k)).normalized()
            at = tip+across*(.44*k-.22)+Y*(k*.39-.11)
            cushion(p,at,rng.uniform(1.08,1.36),.88,palette[(j+k)%5],normal,2*j+k)
        for sign in (-1,1):
            edge = tip+radial*.84+across*(sign*.44)
            p.blade(edge,edge+radial*.46+Y*.17,across*.22,Y*.136,palette[2+j%3],"Leaf")
        if index==4 and j%2==0:
            blossom(p,tip+radial*1.07,.246,palette[3],forward=(radial+Y).normalized(),seed=j)


def palm(p: Part) -> None:
    """Arched pinnate leaves on a ringed royal palm, one mesh for the avenue."""
    p.rod((0,0,0),(0,5.25,0),.222,"917257","Kraft",9,.132)
    for j in range(17):
        p.disc((0,.23+j*.28,0),.229-.0048*j,.049,"bda480","Kraft",9)
    p.rod((0,4.72,0),(0,5.54,0),.171,"73914c","Leaf",9,.119)
    for j in range(15):
        a = j*2.39996
        d = Vector((cos(a),0,sin(a)))
        lateral = Vector((-sin(a),0,cos(a)))
        lift = j/14
        def stem(t):
            return d*((2.52-lift*1.16)*t)+Y*(5.31+t*(1.95+lift*.84)-t*t*(2.97-1.89*lift))
        p.stroke([stem(i/6) for i in range(7)],.036,"91a64a","Leaf")
        for side in (-1,1):
            for i in range(8):
                t = .06+.115*i
                width = .48*sin((.14+t)*2.81)**.59
                a0, a1 = stem(t), stem(t+.113)
                tip = stem(t+.17)+lateral*(side*width)-Y*(width*.89)
                p.face([a0,a1,tip], ("347752","548f49","77a64e")[j%3], "Leaf")
                p.face([a0,tip,tip-d*.153+Y*.043], ("4b8c51","689e4c","93ba52")[j%3], "Leaf")
    p.ring((0,.052,0),.91,.12,.035,"f2dfba","Kraft",16)
    p.disc((0,.039,0),.79,.019,"657b42","Leaf",16)
    for i in range(22):
        axis = Vector((cos(2.4*i),0,sin(2.4*i)))
        start = axis*.43+Y*.043
        p.blade(start,start+Y*(.18+i%4*.051)+axis*.28,Y.cross(axis)*.13,Y*.17,CANOPY[1+i%4],"Leaf")


def forecourt(book: Book, plan: Plan):
    """Cut the lawn around the cross streets. Keep the entire lakeside sight line low."""
    p = book.part("AxisPaving")
    for side in (-1,1):
        for south,north in ((-107,-88.26),(-83.72,-61.38)):
            mid = (south+north)/2
            # Flush granite strips, with expansion joints across the middle walk.
            p.slab((side*2.72,.037,mid),(.22,.014,north-south),"b49775","Kraft")
            for x in (4.84,9.18):
                w = 3.25 if x<5 else 1.52
                p.slab((side*x,.04,mid),(w,.019,north-south),"92b95e","Leaf")
                for i in range(5):
                    z = south+(north-south)*(i+.5)/5
                    p.slab((side*x,.051,z),(w-.05,.009,(north-south)*.095),"9ac266","Leaf")
        for z in (-109,-91,-81,-62):
            for i in range(5):
                p.slab((side*(.35+.53*i),.051,z),(.29,.013,1.26),"fff1cc")
    for j in range(23):
        z = -106+2*j
        if abs(z+86)>2.4:
            p.slab((0,.036,z),(5.16,.01,.032),"ccae8c")
    # Leave the lakeside lawn across from D3 and the clock free of tall trees.
    return [box_at(-46,-22,41,15.5,0), box_at(-25,-19,17,15,0),
            box_at(0,-54.25,32,4.7,0),box_at(0,-115.5,31,14,0)]



def kapok(p: Part) -> None:
    """Leafless red silk-cotton flowers on a tiered crown in the spring garden."""
    rng = Random(403)
    up = Vector((0,1,0))
    p.rod((0,0,0),(0,5,0),.223,"8d5041","Kraft",7,.077)
    for i in range(12):
        a = 2.4*i
        h = 2.2+i*.235
        radial = Vector((cos(a),0,sin(a)))
        across = Vector((-sin(a),0,cos(a)))
        root = up*h
        fork = root+radial*(1.19-i*.048)+up*.46
        p.rod(root,fork,.09,"8d5041","Kraft",6,.055)
        for side in (-1,1):
            tip = fork+radial*(.9-i*.042)+across*(side*.48)+up*rng.uniform(.3,.73)
            p.rod(fork,tip,.059,"834436","Kraft",5,.027)
            for offset in (-1,0,1):
                point = tip+across*(offset*.226)+up*rng.uniform(-.12,.19)
                if offset:
                    p.rod(tip,point,.029,"854438","Kraft",5,.019)
                blossom(p,point,rng.uniform(.176,.247),rng.choice(("ce3624","ed4d22","ee652e")),
                        forward=radial+up*.68+across*offset,seed=a+side)
    for i in range(9):
        a = 2.4*i
        r = rng.uniform(.4,1.92)
        blossom(p,(cos(a)*r,.028,sin(a)*r),.151,"ea4225",seed=a)


def lawn_letters(book: Book, plan: Plan):
    """Fold the two tiers of the GZIC photo spot on the lawn beside the D3 approach."""
    x,z = -57.93,-26.12
    pad = box_at(x,z,3.97,1.07,0)
    if not plan.available.contains(pad):
        raise ValueError("Keep the D3 entrance and lake walk clear")
    p = book.part("Stone_Gzic",(x,.029,z),(0,180,0))
    p.slab((0,.105,0),(3.81,.21,.84),"ede1ca","Kraft","b3aa99")
    p.slab((0,.233,0),(3.67,.055,.73),CREAM,"Kraft",CORE)
    # Solid cutouts keep both the coloured faces and the pale returns legible at an angle.
    c = [(.72,.73),(.53,.89),(.22,.89),(0,.67),(0,.21),(.2,0),(.54,0),(.73,.18),
         (.6,.31),(.47,.19),(.29,.19),(.19,.29),(.19,.6),(.3,.7),(.48,.7),(.59,.6)]
    g = c[:7]+[(.73,.15),(.73,.51),(.38,.51),(.38,.36),(.55,.36)]+c[9:]
    letters = [(-1.65,g),(-.79,[(0,.89),(.73,.89),(.73,.74),(.26,.19),(.71,.19),
                                (.71,0),(-.02,0),(-.02,.15),(.45,.7),(0,.7)]),
               (.15,[(0,0),(.22,0),(.22,.89),(0,.89)]),(.59,c)]
    for u,outline in letters:
        p.cut([(u+a+.22*b,.258+b) for a,b in outline],-.173,.36,"e5622e","Kraft",CREAM,"cc562b")
    p.cut([(-.68,1.138),(-.45,1.138),(-.26,1.96),(-.49,1.96)],-.16,.32,"e5622e","Kraft",CREAM)
    heart = [(0,0),(-.45,.43),(-.49,.65),(-.36,.83),(-.13,.82),(0,.68),
             (.13,.82),(.36,.83),(.49,.65),(.45,.43)]
    p.cut([(.27+a,1.124+b) for a,b in heart],-.178,.36,"cf3032","Kraft",CREAM,"b92e28")
    book.block((0,0,0),3.81,.84,.26,role="Bench",parent=p)
    book.block((0,.26,0),3.24,.36,.89,parent=p)
    book.block((0,1.15,0),1.46,.36,.82,parent=p)
    return pad


def lakeside(book: Book, plan: Plan):
    """Low hipped porch by the clock, planted borders and covered bicycle stands."""
    p = book.part("Trellis_ClockCourt",(-46.94,.029,-27.14),(0,180,0))
    space = [box_at(-46.94,-27.14,7.51,4.19,0), lawn_letters(book,plan)]
    for side in (-1,1):
        z = side*1.28
        for x in (-1.922,0,1.922):
            arch(p,x,1.81,.775,x-.961,x+.961,2.92,z-.26,.52,BRICK)
        for x in (-2.883,-.961,.961,2.883):
            book.block((x,0,z),.37,.52,2.92,parent=p)
        p.slab((side*2.79,.44,0),(.62,.124,2.04),"b68158","Kraft",DARK)
        p.slab((side*2.79,.2,0),(.51,.41,1.82),BRICK,"Kraft",DARK)
        book.block((side*2.79,0,0),.64,2.04,.49,role="Bench",parent=p)
    p.slab((0,3.1,0),(5.76,.42,3.07),"48626c","Window",DARK)
    hip(p,0,0,6.92,4.16,3.48,.86)
    book.block((0,2.31,0),6.92,4.16,2.33,parent=p)

    rack = None
    for j,(x,z,yaw) in enumerate(((-22,-25,180),(-40,26,0),(51,25.9,0),(27,-47,90),(-24,-114,180))):
        pad = box_at(x,z,4.86,2.52,yaw)
        if pad.intersects(plan.pavement | plan.beds | plan.wet):
            raise ValueError(f"Cycle parking in a passage at {x},{z}")
        name = f"Trellis_Cycles{j}"
        if rack is None:
            rack = instance = book.part(name,(x,.031,z),(0,yaw,0))
            _stand(rack,True)
            _roof(rack,True)
        else:
            instance = book.link(rack,name,(x,.031,z),(0,yaw,0))
        book.block((0,0,0),4.71,2.2,2.64,parent=instance)
        space.append(pad)

    # Rosettes frame the view without covering the dial and the two round stair windows.
    bed = None
    for j,(x,z,angle) in enumerate(((-62,-26,0),(-65.98,-26,0),(-32,-24.7,0),(-14,-26,90),
                                  (8,-28,0),(13,-28,0),(-8,-30,0),(-13,-30,0),(-10,-120.8,90),
                                  (10,-120.8,90),(-6.3,-56,0),(6.3,-56,0),(-11.3,-56,0),(11.3,-56,0),
                                  (-25,26.2,0),(-17,26.2,0),(30,26.5,0),(38,26.5,0))):
        outline = box_at(x,z,3.97,.85,angle)
        if outline.intersects(plan.pavement | plan.beds | plan.wet | plan.signs):
            continue
        name = f"Read_Azalea{j}"
        if bed is None:
            bed = node = book.part(name,(x,.029,z),(0,angle,0))
            bed.slab((0,.115,0),(3.96,.23,.84),"c4aa8c","Kraft",CORE)
            bed.slab((0,.26,0),(4.01,.079,.89),"e7d9bd","Kraft",CORE)
            bed.slab((0,.306,0),(3.81,.026,.69),"655035")
            for i in range(16):
                tip = Vector(((i-7.5)*.232,.42+.044*(i%3),.135*(-1)**i))
                cushion(bed,tip,.367,.83,CANOPY[i%4],Y,i)
                cushion(bed,tip+Y*.069,.269,.89,CYPRESS[1+i%4],Y,i+1)
                if i%5:
                    blossom(bed,tip+Y*.162,.115,("c4495b","e5776e","fff1ca")[i%3],seed=i)
        else:
            node = book.link(bed,name,(x,.029,z),(0,angle,0))
        book.block((0,0,0),4,.89,.57,role="Bench",parent=node)
        space.append(outline)
    return space


def path_details(book: Book, plan: Plan):
    # Keep both gate inscriptions clear from the south approach.
    space = forecourt(book,plan) + lakeside(book,plan)
    master = None
    for side in (-1,1):
        for j,z in enumerate((-105,-95,-80,-69)):
            x = side*8.36
            if master is None:
                master = tree = book.part("Palm_0",(x,.029,z))
                palm(tree)
            else:
                tree = book.link(master,"Palm_%d_%d"%(side,j),(x,.029,z),(0,j*53+side*31,0))
            book.block((0,0,0),.51,.51,4.9,role="Trunk",parent=tree)
            space.append(sh.Point(x,z).buffer(2))
    space.append(box_at(0,-85,20.5,63,0))
    # Roofed stop at the D5 dorms. A route plate faces the bus lane.
    stop = book.part("PaperBusStop",(-27,0,68),(0,180,0))
    for side in (-1,1):
        stop.slab((side*2.26,1.54,0),(.16,3.08,.176),TILE,edge=CORE)
    stop.slab((0,.51,0),(4.68,.16,.631),CLAY,edge=CORE)
    stop.slab((0,1.58,.233),(4.39,1.8,.044),"88ccca","Cellophane")
    stop.slab((0,3.109,-.239),(5.8,.214,1.96),TILE,"Kraft",CORE)
    canopy_tag(book,stop,"GzicBus",(0,2.746,-.28),4.07,.45,NAVY)
    book.block((0,0,0),4.8,.64,3.23,role="Bench",parent=stop)
    space.append(box_at(-27,68,5.98,2.24,0))
    # A short landing on dry ground leaves the open water free of obstacles.
    x,z = plan.sites["Bank"].front
    pier = book.part("PaperLanding",(x,0,z))
    for j in range(16):
        pier.slab(((j-7.5)*.317,.022,.213),(.302,.063,2.346),
                  ("b77244","dd9b5c","d18c59")[j%3],"Kraft",CORE)
    book.block((0,0,.213),5.072,2.346,.0535,role="Deck",parent=pier)
    for side in (-1,1):
        u = side*2.252
        pier.rod((u,0,1.183),(u,.441,1.183),.106,NAVY,n=8)
        pier.disc((u,.479,1.183),.168,.092,GOLD,"Gold",8)
        book.block((u,0,1.183),.33,.33,.53,parent=pier)
    space.append(box_at(x,z+.213,5.21,2.51,0))
    for i,(x,z) in enumerate(((36,97),(44,99),(39,87.6))):
        if not sh.contains_xy(plan.available,x,z):
            raise ValueError("Leave the kapok grove walkable")
        if i==0:
            stem = tree = book.part("Crown_Kapok",(x,.029,z))
            kapok(tree)
        else:
            tree = book.link(stem,"Crown_Kapok"+str(i),(x,.029,z),(0,41*i,0))
        book.block((0,0,0),.49,.49,4.85,role="Trunk",parent=tree)
        space.append(sh.Point(x,z).buffer(2.43))
    # Outdoor steps on either side of the central aisle below E3.
    paper = book.part("LibrarySteps",(1,0,-27))
    for side in (-1,1):
        x=side*6.6
        for i in range(3):
            z=-2.32+i*.647
            h=.29*(3-i)
            paper.slab((x,h*.5,z),(4.631,h,.63),"d37746","Kraft",CORE)
            paper.slab((x,h+.015,z),(4.684,.037,.657),CUT,"Book",KRAFT)
            book.block((x,.021,z),4.69,.643,h+.029,role="Bench",parent=paper)
        space.append(box_at(x+1,-28.6,5.1,2.32,0))
    return merge(space)


def backdrop(book: Book) -> None:
    """A separate board under the deck carries the paper hills beyond Panyu."""
    p = book.part("DistantFold")
    rng = Random(1952)
    p.slab((-31,-1.781,0),(423,.522,415),"a3c79b","Torn",CORE)
    p.slab((-31,-1.478,167),(422,.063,34),"73babc","Washi",TILE)
    for j in range(96):
        p.disc((rng.uniform(-230,172),-1.43,rng.uniform(151,182)),rng.uniform(1,4),
               .009,"c4e2d5","Washi",8,depth=.17)
    for i in range(24):
        x=-184+i*14
        city_block(p,x, rng.uniform(191,200),1,rng.uniform(6,11),rng.uniform(7,26),
                   rng.choice(("b4bfa9","94b9bc","dfbb99","90acb2")),i)
    # Stagger low, continuous ridgelines beyond the southern neighbourhoods.
    # The clock and the gabled courtyard remain the high points from the lake.
    for layer,dye in enumerate(("98b7b0","759f8b")):
        ridge = []
        toe = []
        for i in range(39):
            x = -239+i*10.9
            h = 12+5*sin(.43*i)+3*cos(.79*i+layer)+rng.uniform(-2,2)-layer*4
            z = -198+layer*21+rng.uniform(-5,4)
            ridge.append((x,h,z))
            toe.append((x+rng.uniform(-4,4),-1.8,z+14))
        for i in range(1,len(ridge)):
            p.face([ridge[i-1],toe[i-1],ridge[i]],tint(dye,rng.uniform(-.09,.05)),"Origami")
            p.face([toe[i-1],toe[i],ridge[i]],tint(dye,rng.uniform(-.13,.05)),"Origami")
    for row,(centre,count) in enumerate(((-136,5),(-53,4),(42,6),(119,3))):
        for i in range(count):
            x = centre+(i-(count-1)*.5)*11.63
            h = (9,15,11,7)[row]+rng.uniform(-2,4)
            city_block(p,x,-154+rng.uniform(-2,3),-1,rng.uniform(7.8,10.2),h,
                       ("b4b7ab","d1bb99","acc6c4","c69b83")[(i+row)%4],row+i)


def make() -> None:
    plan = Plan("ScutGzic")
    book = Book(plan.name+"Gardens")
    substrate(book,plan)
    crossing(book,plan)
    gallery(book,plan)
    make_sports(book,plan)
    lilies(book,plan)
    hem(book,plan)
    from scut_streets import street
    reserve=street(book,plan,path_details(book,plan))
    dress(book,plan,reserve,tree=banyan)
    backdrop(book)
    book.save()
