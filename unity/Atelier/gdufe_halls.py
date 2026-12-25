"""Guangzhou campus. The concave gate, stepped reading hall and arcade clock."""
from dataclasses import replace
from math import cos, sin, pi, tau, degrees, atan2, hypot

from campus_plan import OPEN, Plan
from campus_facades import BASE, LOBBY, Stock, plaque, shell, roof
from campus_detail import canopy_tag
from gdufe_levels import PITCH as STOREY, envelope, write_sections
from gdufe_rooms import furnish
from gdufe_landmarks import belfry, library, industry, CONCRETE
from craft import Book, Part, CORE, CREAM, GOLD, KRAFT, NAVY, tint

STONE = "e9e5d5"
SLATE = "4a6677"
BRICK = "a53927"
GLASS = "387e91"

# The Guangzhou campus uses a restrained concrete, pale stone and blue-grey
# glazing palette.  The previous pass assigned saturated colours per form,
# which made unrelated buildings read like one repeated kit.  Keep the
# differences in massing and shade, then let the paper materials stay close to
# the built campus.
GDUFE_STOCK = {
    "admin": Stock("d9ddd9", "f5f6f1", "506b77", "727e80", "a6aea8"),
    "teaching": Stock("dfe4e0", "f7f8f4", "4d7180", "6d7c80", "a9b1aa"),
    "lab": Stock("cbd5d3", "eef3f0", "3e6875", "667579", "9da9a6"),
    "law": Stock("d4d5d0", "f3f1e9", "6a5550", "7d716c", "afa9a0"),
    "dining": Stock("d9cbbb", "f7f0e5", "4b6b73", "8b705b", "b59a7b"),
    "house": Stock("d2d8d4", "f0f3ee", "536b75", "748184", "a3aaa2"),
    "library": Stock("dce5e1", "f7f8f3", "416a76", "607579", "aab8b0"),
    "gym": Stock("cbd5d3", "eef2ee", "416b78", "687879", "a3aaa3"),
}


def campus_stock(site) -> Stock:
    """Use the measured campus family instead of a saturated form colour."""
    return GDUFE_STOCK[site.form]


def horizontal_band(p: Part, width: float, y: float, z: float, depth: float,
                    color: str, *, lip: str = CORE) -> None:
    """A shallow sunshade band used by the newer Guangzhou blocks."""
    p.slab((0, y, z), (width, .105, depth), color, "Card", lip)


def entry_canopy(book: Book, p: Part, width: float, depth: float, y: float,
                 z: float, color: str, glass: str) -> None:
    """A deep, low entrance canopy with a recessed glazed return."""
    p.slab((0, y, z), (width, .16, depth), color, "Card", CORE)
    p.slab((0, y-.11, z-depth*.43), (width-.28, .06, .12), glass, "Window", color)
    for side in (-1, 1):
        p.slab((side*(width*.5-.09), y-.58, z), (.16, 1.16, .16), color, "Kraft", CORE)
    book.block((0, y-.09, z), width, depth, .18, parent=p)


def teaching_facade(book: Book, s, p: Part, ink: Stock, top: float) -> None:
    """North teaching blocks with a central glazed stair bay and sunshades."""
    x, z = s.w/2, s.d/2
    base = BASE + LOBBY
    span = max(.8, top-base)
    bay = min(5.7, s.w*.25)
    p.slab((0, base+span*.5, -z-.24), (bay, span, .23), ink.sash, "Cellophane", ink.reveal)
    for side in (-1, 1):
        p.slab((side*(bay*.5+.11), base+span*.5, -z-.29), (.19, span+.1, .28), ink.reveal,
               "Kraft", ink.shade)
    for floor in range(max(1, s.floors-1)):
        y = base + floor*STOREY + .11
        horizontal_band(p, s.w+.28, y, -z-.37, .31, ink.reveal, lip=ink.sash)
        if floor % 2 == 0:
            horizontal_band(p, s.w-.72, y+.18, -z-.43, .08, ink.shade, lip=ink.shade)
    for side in (-1, 1):
        for i in range(3):
            a = (i+1)/4
            u = side*(bay*.5 + (s.w/2-bay*.5)*a)
            p.slab((u, base+span*.5, -z-.42), (.12, span+.2, .18), ink.reveal,
                   "Kraft", CORE)
    entry_canopy(book, p, min(s.w*.56, 10.2), 1.35, base-.08, -z-.67, ink.roof, ink.sash)


def civic_facade(book: Book, s, p: Part, ink: Stock, top: float) -> None:
    """Low-key civic buildings with a solid plinth and a clear entrance bay."""
    x, z = s.w/2, s.d/2
    base = BASE + LOBBY
    span = max(.8, top-base)
    p.slab((0, base-.15, -z-.34), (s.w+.36, .34, .72), ink.shade, "Card", ink.paper)
    p.slab((0, base+span*.52, -z-.31), (min(6.4, s.w*.34), span*.92, .2), ink.sash,
           "Window", ink.reveal)
    for floor in range(max(1, s.floors-1)):
        y = base + floor*STOREY + .17
        horizontal_band(p, s.w+.16, y, -z-.42, .18, ink.reveal, lip=ink.shade)
    for side in (-1, 1):
        u = side*(s.w*.5-.52)
        p.slab((u, base+span*.5, -z-.39), (.42, span+.05, .26), ink.paper,
               "Kraft", ink.reveal)
    entry_canopy(book, p, min(s.w*.5, 8.2), 1.15, base-.07, -z-.7, ink.roof, ink.sash)


def lab_facade(book: Book, s, p: Part, ink: Stock, top: float) -> None:
    """Research blocks with a tall glazed core and deep vertical fins."""
    x, z = s.w/2, s.d/2
    base = BASE + LOBBY
    span = max(.8, top-base)
    core = min(7.2, s.w*.28)
    p.slab((0, base+span*.54, -z-.35), (core, span*.92, .24), ink.sash, "Window", ink.reveal)
    for side in (-1, 1):
        p.slab((side*(core*.5+.12), base+span*.52, -z-.38), (.22, span, .31), ink.reveal,
               "Kraft", ink.shade)
    count = max(4, round(s.w/3.0))
    for i in range(count+1):
        u = (s.w-.4)*(i/count-.5)
        p.slab((u, base+span*.52, -z-.48), (.12, span+.22, .19), ink.reveal,
               "Kraft", ink.shade)
    for floor in range(max(1, s.floors-1)):
        horizontal_band(p, s.w+.28, base+floor*STOREY+.12, -z-.45, .24, ink.paper, lip=ink.reveal)
    entry_canopy(book, p, min(s.w*.42, 9.4), 1.42, base-.08, -z-.72, ink.roof, ink.sash)


def dining_facade(book: Book, s, p: Part, ink: Stock, top: float) -> None:
    """Long dining halls with a broad sheltered edge and clerestory strip."""
    x, z = s.w/2, s.d/2
    base = BASE + LOBBY
    span = max(.8, top-base)
    p.slab((0, base-.11, -z-.48), (s.w+.58, .25, 1.02), ink.shade, "Card", ink.paper)
    p.slab((0, base+span*.72, -z-.44), (s.w+.18, .18, .3), ink.reveal, "Card", ink.sash)
    for i in range(max(3, round(s.w/2.5))):
        u = (s.w-.6)*(i/(max(3, round(s.w/2.5))-1)-.5)
        p.slab((u, base+span*.48, -z-.53), (.17, span*.72, .16), ink.paper,
               "Kraft", ink.reveal)
    entry_canopy(book, p, min(s.w*.74, 13.6), 1.62, base-.09, -z-.82, ink.roof, ink.sash)


def gate(book, site):
    p = book.part(site.id, (site.x, 0, site.z), (0, site.angle, 0))
    if site.id == "NorthArch":
        for side in (-1, 1):
            x = side*9
            p.slab((x, 1.69, 0), (6, 3.34, 3.3), SLATE, "Window")
            p.slab((x, 3.49, 0), (6.6, .25, 3.92), STONE, edge=CORE)
            for k in range(-3, 4):
                p.slab((x+k*.92, 1.69, -1.68), (.076, 3.34, .09), STONE)
            book.block((x, 0, 0), 6, 3.36, 3.62, parent=p)
        plaque(book, site, p, (9, 2.71, -1.8), 3.95, NAVY)
        return
    # Chords share endpoints. Use their exact spans for the walking volumes.
    for side in (-1, 1):
        for j in range(12):
            x = side*(4.8+j)
            z = -(j/7)**2
            dz = -((j+1)/7)**2-z
            span = hypot(1, dz)
            yaw = -degrees(atan2(dz*side, 1))
            centre = (x+side*.5, 0, z+dz/2)
            p.local(centre, (0, yaw, 0))
            p.slab((0, 1.48, 0), (span+.016, 2.96, .43), BRICK, "Kraft", "8e3728")
            p.slab((0, 3.04, 0), (span+.04, .17, .55), STONE, edge=CORE)
            for row in range(9):
                u=.22 if row%2 else -.24
                p.slab((u,(row+.5)*.329,-.221),(.016,.312,.016),'cd704e')
            for row in range(1, 9):
                p.slab((0, row*.329, -.22), (span, .012, .019), "c06141")
            p.slab((0, .31, -.56), (span+.011, .54, .64), "619051", "Leaf")
            book.block(centre, span, .44, 3.12, yaw, parent=p)
            book.block((centre[0], 0, centre[2]-.56), span, .68, .58, yaw, "Planter", p)
        p.local()
        for z in (-1.45, 1.45):
            x = side*4.59
            p.slab((x, 1.53, z), (.8, 3.06, .81), STONE, "Kraft", CORE)
            p.rod((x, 3.06, z), (x, 4.79, z), .182, CREAM, n=12)
            p.disc((x, 4.73, z), .64, .14, STONE, n=16)
            book.block((x, 0, z), .8, .81, 4.79, parent=p)
    for j in range(-6, 7):
        y = 4.91+.008*j*j
        p.slab((j, y, 0), (1.002, .262, 4.66), CREAM, "Kraft", CORE)
        p.slab((j, y+.172, 0), (1.004, .081, 4.81), STONE)
        if j%2==0:
            for z in (-1.63,0,1.63):
                p.disc((j,y-.14,z),.129,.03,'fff2bd','Lamplight',12)
        p.slab((j,y-.036,-2.372),(.996,.156,.083),'53717e',edge=CORE)
    book.block((0, 4.77, 0), 13, 4.81, .65, parent=p)
    sign = book.part("Plate_"+site.id, (-9.34, 1.78, -.887), (0, -10.5, 0), parent=p)
    sign.slab((0, 0, .12), (8.12, 1.94, .25), BRICK, "Kraft", "8e3728")


def residences(book, s, root, upper, ink):
    # Keep the ground floor at walking detail. A single band per storey
    # carries the repeating windows of the closed upper floors.
    base = shell(book, replace(s, floors=1), root, upper, ink, False)
    height = (s.floors-1)*STOREY
    top = base+height
    book.block((0, base, 0), s.w, s.d, height, parent=root)
    upper.slab((0, base+height/2, 0), (s.w,height,s.d), SLATE, "Window")
    for j in range(s.floors-1):
        y = base+STOREY*j
        upper.slab((0,y+.47,0), (s.w+.26,.94,s.d+.26), STONE, edge=CORE)
        for side in (-1,1):
            upper.slab((0,y+1.1,side*(s.d/2+.27)), (s.w,.13,.56), ink.paper, edge=CORE)
    for side in (-1,1):
        for axis in (0,1):
            span = s.w if axis==0 else s.d
            count = max(3, round(span/2.22))
            for j in range(count+1):
                a = (span-.18)*(j/count-.5)
                x,z = (a,side*s.d/2) if axis==0 else (side*s.w/2,a)
                upper.slab((x, base+height/2,z), (.19,height,.19), STONE)
    roof(upper, replace(s, form="admin"), ink, top, False)


def arena(book, s, root, upper, ink):
    top = envelope(book, s, root, upper, ink)+.58
    # The projecting fascia wraps around the upper bowl, above the entrance.
    for side in (-1, 1):
        for j in range(3):
            y = top-.94+.82*j
            upper.slab((0, y, side*(s.d/2+.27)), (s.w+.96, .67, .48), STONE, edge=CORE)
            upper.slab((side*(s.w/2+.26), y, 0), (.45, .67, s.d+.04), STONE, edge=CORE)
        for j in range(19):
            x = (j-9)*1.92
            upper.slab((x, top-.17, side*(s.d/2+.55)), (.112, 2.65, .11), SLATE)
    upper.slab((0, top+.1, 0), (s.w+.18, .2, s.d+.2), STONE, edge=CORE)
    for j in range(16):
        pitch = s.w/16
        x = (j-7.5)*pitch
        for side in (-1, 1):
            upper.panel([(x-pitch/2, top+2, 0), (x+pitch/2, top+2, 0),
                         (x+pitch/2, top+.64, side*s.d/2), (x-pitch/2, top+.64, side*s.d/2)],
                        (0,-.1,0), "a9c7cb" if j%4 else GLASS, "Origami", CORE)
    canopy_tag(book, upper, "GcArena", (0, top-.18, -s.d/2-.66), 10, 1.47, NAVY)
    book.block((0, top, 0), s.w+.94, s.d+1.06, 2, parent=root)
    for face in (-1,1):
        for j in range(48):
            u=(j-23.5)*.795
            upper.slab((u,4.39,face*(s.d/2+.391)),(.114,3.38,.614),ink.reveal if j%4 else ink.roof,edge=CORE)
        for j in range(-3,4):
            x=j*4.68
            if not j:continue
            upper.slab((x,1.68,face*(s.d/2+.78)),(.275,3.36,.291),STONE,edge=CORE)
            book.block((x,0,face*(s.d/2+.78)),.28,.291,3.38,parent=root)
        upper.slab((0,3.46,face*(s.d/2+.812)),(s.w+.56,.22,1.61),STONE,edge=CORE)


def make():
    plan = Plan("GdufeGz")
    book = Book(plan.name+"Halls")
    sections=[]
    for s in plan.sites.values():
        if s.form == "gate":
            gate(book, s)
        if s.id == "Bell":
            belfry(book, s)
        if s.form in OPEN:
            continue
        ink = campus_stock(s)
        root = book.part(s.id, (s.x, 0, s.z), (0, s.angle, 0))
        upper = book.part("Upper_"+s.id, parent=root)
        if s.form == "library":
            library(book, s, root, upper, ink)
        elif s.form == "gym":
            arena(book, s, root, upper, ink)
        elif s.id in ("Industry","IndustryB"):
            industry(book,s,root,upper,ink)
        elif s.form == "house" and not s.room:
            residences(book, s, root, upper, ink)
        else:
            top = envelope(book,s,root,upper,ink) if s.room else shell(book,s,root,upper,ink,False)
            roof(upper, replace(s,form='admin') if s.form=='house' else s, ink, top, False)
            if s.form in ('teaching','law'):
                teaching_facade(book,s,upper,ink,top)
                if s.id in ('Lide','Gongxue','Lexue','Shangxue','Minxue'):
                    wing=-1 if s.id in ('Lexue','Shangxue') else 1
                    u=wing*(s.w/2-1.58)
                    upper.slab((u,(top+1.2)*.5,-s.d/2-.683),(2.94,top+1.2,1.18),STONE,edge=CONCRETE)
                    for j in range(5):
                        upper.slab((u+(j-2)*.44,top*.5+.39,-s.d/2-1.297),(.215,top-.924,.068),SLATE,'Window')
                    book.block((u,0,-s.d/2-.68),2.94,1.26,top+1.24,parent=root)
            elif s.form=='lab':lab_facade(book,s,upper,ink,top)
            elif s.form=='admin':civic_facade(book,s,upper,ink,top)
            elif s.form=='dining':dining_facade(book,s,upper,ink,top)
            elif s.form=='house':
                for k in range(1,s.floors):
                    y=BASE+LOBBY+(k-1)*STOREY
                    for sign in (-1,1):
                        upper.slab((0,y+.04,sign*(s.d/2+.42)),(s.w+.24,.124,.89),STONE,edge=CORE)
                        upper.slab((0,y+.937,sign*(s.d/2+.81)),(s.w,.12,.127),CREAM,edge=CORE)
                        for j in range(15):
                            u=s.w*(j/14-.5)
                            upper.slab((u,y+.44,sign*(s.d/2+.81)),(.057,.911,.067),SLATE)
                            if (k+j)%6==0:
                                upper.slab((u+.29,y+1.16,sign*(s.d/2+.76)),(.642,.731,.081),('dcab72','6b9a9f','c4765a')[j%3],'Kraft',CORE)
        if s.room:sections.append(furnish(book,s,root))
    write_sections(plan,sections)
    book.save()
