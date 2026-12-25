"""Ground floors, courtyard wings and residences for the GZIC paper model."""
from __future__ import annotations

from math import ceil, cos, pi, sin, tau

from campus_facades import BASE, LOBBY, WALL, Stock, frame, jambs, plaque, sides
from campus_plan import Plot
from craft import Book, Part, CREAM, PALE, tint
from garden import CANOPY, Y, cushion
from joinery import wall
from north_stock import DOOR, OPEN, STOREY

BRICK, CLAY, DARK = "a24b3c", "c26a50", "673932"
FRAME, GLASS, STONE = "223644", "436775", "e6ddca"
JADE, EAVE = "568470", "315955"


def arch(p: Part, x, spring, r, left, right, top, z, depth, brick):
    """Two jambs and a continuous vault, including the curved underside of the opening."""
    for a,b in ((left,x-r),(x+r,right)):
        wall(p,(a+b)/2,top/2,z,b-a,top,depth,brick,"Kraft",DARK,brick)
    curve = [(x-r*cos(j*pi/32),spring+r*sin(j*pi/32),z) for j in range(33)]
    p.band(curve,[(u,top,z) for u,_,_ in curve],(0,0,depth),brick,"Kraft",DARK,brick)
    for v in (z-.061,z+depth+.002):
        inner = [(u,y,v) for u,y,_ in curve]
        outer = [(x-(r+.154)*cos(j*pi/32),spring+(r+.154)*sin(j*pi/32),v) for j in range(33)]
        p.band(inner,outer,(0,0,.059),"733b32","Kraft","532f2d")
        for sign in (-1,1):
            wall(p,x+sign*(r+.077),spring/2,v,.154,spring,.059,"733b32","Kraft",DARK)


def glazing(p: Part, x, z, width, low, high, bays, rows=1, color=GLASS):
    """A continuous recessed curtain wall with a fine grid and split reflections."""
    h = high-low
    for i in range(bays):
        centre = x+width*((i+.5)/bays-.5)
        shade = tint(color, (.025,-.075,.09,0,-.035)[(i*3+rows)%5])
        wall(p,centre,low+h/2,z,width/bays,h,.062,shade,
             "Window" if i%4 in (1,2) else "Card",FRAME,FRAME)
        if rows>1 and width/bays>.52:
            for j in range(rows):
                # Interior blinds and a few warm transoms break the continuous reflection.
                variant = (i*17+j*37+int(width*11)+int(x*13))%23
                if variant>=6:
                    continue
                drop = (h/rows)*(.27+.06*variant)
                top = low+(j+1)*h/rows-.084
                wall(p,centre,top-drop/2,z-.018,width/bays-.083,drop,.023,
                     "d1ae83" if variant==0 else "779198" if variant%2 else "526f79",
                     "Window" if variant==0 else "Card",FRAME)
    for i in range(bays+1):
        p.slab((x+width*(i/bays-.5),low+h/2,z-.029),(.055,h,.091),FRAME)
    for j in range(1,rows):
        p.slab((x,low+h*j/rows,z-.055),(width,.087,.096),FRAME)


def lobby(book: Book, s: Plot, p: Part, upper: Part, brick: str):
    """Windows are open to the furnished ground floor. Match each cut to its wall volume."""
    gym = s.room == "basket"
    h = 6 if gym else LOBBY if s.room else 2.94
    base = BASE+h
    top = base+(s.floors-1)*STOREY
    door = OPEN+.22
    ink = Stock(brick,STONE,FRAME,JADE,DARK)
    p.slab((0,BASE/2,0),(s.w,BASE,s.d),STONE,"Kraft",DARK)
    if s.room:
        book.block((0,0,0),s.w,s.d,BASE,role="Deck",parent=p)
    else:
        book.block((0,0,0),s.w,s.d,top,parent=p)
    light = s.id in ("Stacks","Core","Create","Forum","Cafe","Arena")
    for face,(x,z,angle,width) in enumerate(sides(s)):
        p.local((x,0,z),(0,angle,0))
        if face == 0:
            frame(p,ink,door,h,fixed=not s.room)
            jambs(book,p,door,z)
            if s.room:
                book.block((0,BASE+DOOR,z+WALL/2),door,WALL,h-DOOR,parent=p)
        spans = [(-width/2,-door/2),(door/2,width/2)] if face==0 else [(-width/2,width/2)]
        for a,b in spans:
            w = b-a
            mid = (a+b)/2
            if s.room:
                book.block((x*(1-WALL/s.w)+mid,BASE,z*(1-WALL/s.d)),w,WALL,h,angle,parent=p)
            n = max(2,round(w/(1.61 if light else 2.36)))
            jamb = .11 if light else .42 if s.form in ("engineering","experiment","teaching") else .28
            sill = .12 if light else .42 if s.form=="house" else .21
            wall(p,mid,BASE+sill/2,0,w,sill,WALL,brick,"Kraft",DARK,PALE)
            wall(p,mid,base-.17,0,w,.34,WALL,brick,"Kraft",DARK,PALE)
            bottom = BASE+sill
            clear = h-sill-.34
            pitch = (w-jamb)/n
            for k in range(n+1):
                u = a+jamb/2+k*pitch
                wall(p,u,bottom+clear/2,0,jamb,clear,WALL,FRAME if light else brick,"Kraft",DARK,PALE)
                if k==n:
                    continue
                centre = u+pitch/2
                wall(p,centre,bottom+clear/2,.083,pitch-jamb,clear,.019,
                     "94bec0" if s.room else GLASS,"Cellophane" if s.room else "Window",FRAME,GLASS)
                p.slab((centre,base-.83,.043),(pitch-jamb,.063,.065),FRAME)
                if not light:
                    p.slab((centre,bottom+clear/2,.05),(.052,clear,.063),FRAME)
    p.local()
    # Keep a continuous soffit when the next floor steps back from the street.
    upper.slab((0,base+.042,0),(s.w,.084,s.d),PALE,"Kraft",DARK)
    if s.id not in ("D3","F3","Stacks"):
        span = min(s.w-.35, {"shop":8.4,"dining":9,"gym":10,"core":8.2}.get(s.form,5.04))
        length = 1.24 if light or s.form=="dining" else .67 if s.room else .36
        cap = FRAME if light else STONE if s.form in ("house","highrise") else brick
        p.slab((0,2.62,-s.d/2-length/2),(span,.17,length),cap,"Kraft",DARK)
        p.slab((0,2.526,-s.d/2-length*.86),(span-.23,.025,.048),"ffdd98","Lamplight")
        book.block((0,2.52,-s.d/2-length/2),span,length,.19,parent=p)
        plaque(book,s,p,(0,2.88,-s.d/2-length-.018),min(4.79,span-.1),FRAME,.54)
    return base,top


def hip(p: Part, x, z, w, d, y, rise, color=JADE):
    """Deep four-sided metal eaves with a raised, flat roof lantern."""
    a,b = w/2,d/2
    inset = min(a*.59,b*.54,2.1)
    top = y+rise
    p.slab((x,y-.122,z),(w,.195,d),EAVE,"Kraft",STONE)
    corners = [(i,j) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))]
    lower = [(x+i*a,y,z+j*b) for i,j in corners]
    upper = [(x+i*(a-inset),top,z+j*(b-inset)) for i,j in corners]
    for i in range(4):
        a0,b0 = lower[i-1],lower[i]
        a1,b1 = upper[i-1],upper[i]
        p.panel([a0,b0,b1,a1],(0,-.102,0),tint(color,(.03,-.07,.08,0)[i]),"Origami",EAVE)
        p.beam(a0,a1,.083,tint(color,.22))
        n = ceil((w if i%2 else d)/.83)
        for k in range(1,n):
            def seam(u,v):
                return tuple(aa+(bb-aa)*k/n for aa,bb in zip(u,v))
            p.beam(seam(a0,b0),seam(a1,b1),.034,tint(color,.14))
    p.slab((x,top-.032,z),(w-2*inset,.13,d-2*inset),color,"Kraft",EAVE)
    p.slab((x,top+.083,z),((w-2*inset)*.83,.16,(d-2*inset)*.79),"769b9a","Window",STONE)


def service_deck(p: Part, x, z, w, d, y, parapet, count=3):
    p.slab((x,y+.06,z),(w,.12,d),"adafa2","Kraft",parapet)
    for side in (-1,1):
        p.slab((x,y+.217,z+side*(d/2-.073)),(w,.26,.146),parapet,"Kraft",DARK)
        p.slab((x+side*(w/2-.073),y+.217,z),(.146,.26,d-.292),parapet,"Kraft",DARK)
    # Service stair and louvred fan housings, behind the street parapet.
    p.slab((x-w*.23,y+.61,z+d*.16),(w*.256,1,d*.28),parapet,"Kraft",DARK)
    p.slab((x-w*.23,y+1.15,z+d*.16),(w*.256+.2,.105,d*.28+.2),STONE)
    for k in range(count):
        u = x+.13*w+(k-(count-1)*.5)*.97
        p.slab((u,y+.345,z-.09*d),(.84,.45,1.24),"e5ddca","Kraft","9b9c91")
        p.disc((u,y+.588,z-.09*d),.32,.03,"566266",n=10)
        for v in (-.16,0,.16):
            p.slab((u+v,y+.61,z-.09*d),(.035,.037,.55),"b9bdb1")


def identifier(p: Part, label, x, y, z, unit=.71):
    """Raised white letterforms on the brick return, in local elevation coordinates."""
    shapes = {
        'D': [[(0,0),(0,1),(.45,1),(.74,.78),(.74,.22),(.45,0),(0,0)]],
        'F': [[(0,0),(0,1),(.69,1)],[(0,.53),(.55,.53)]],
        'C': [[(.74,.83),(.54,1),(.19,1),(0,.8),(0,.2),(.19,0),(.54,0),(.74,.17)]],
        'B': [[(0,0),(0,1),(.52,1),(.71,.84),(.71,.68),(.53,.52),(0,.52)],
              [(.53,.52),(.74,.37),(.74,.16),(.52,0),(0,0)]],
        '1': [[(.15,.73),(.38,1),(.38,0)]],
        '2': [[(0,.77),(.21,1),(.51,1),(.71,.81),(.71,.64),(0,0),(.74,0)]],
        '3': [[(0,.88),(.19,1),(.53,1),(.72,.82),(.72,.66),(.51,.5),(.24,.5)],
              [(.51,.5),(.72,.34),(.72,.16),(.53,0),(.19,0),(0,.14)]],
    }
    for i,c in enumerate(label):
        for line in shapes[c]:
            p.stroke([(x+(i-1+u+.135)*unit,y+v*unit,z) for u,v in line],unit*.14,CREAM,"Card",.078)


def screen(p: Part, x, z, w, y, h, color):
    """A brick breeze wall with open slots in a running bond."""
    n = max(3,round(w/.49))
    rows = max(4,round(h/.41))
    for j in range(rows):
        centre = y+h*(j+.5)/rows
        wall(p,x,centre-h*.26/rows,z,w,h*.48/rows,.19,color,"Kraft",DARK)
        for i in range(n):
            u = x+w*((i+.25+.5*(j%2))/n-.5)
            wall(p,u,centre+h*.24/rows,z,w*.5/n,h*.52/rows,.19,color,"Kraft",DARK)


def roof_garden(p: Part, w, d, top):
    """D1. Shaded walk between the lift and the stair, above the brick grid."""
    y = top+.14
    p.slab((0,y,0),(w-1,.06,d-1),"bea184","Kraft",STONE)
    for side in (-1,1):
        p.slab((0,y+.62,side*(d/2-.39)),(w-.62,.065,.064),FRAME)
        for j in range(17):
            p.slab(((w-.65)*(j/16-.5),y+.31,side*(d/2-.39)),(.047,.62,.043),FRAME)
    for x,z,length in ((-.21,-3.54,9.8),(3.7,3.49,5.82),(5.19,-1.46,3.18)):
        p.slab((x,y+.18,z),(length,.33,1.16),STONE,"Kraft","aaa492")
        p.slab((x,y+.37,z),(length-.12,.11,1.04),"70894f","Leaf")
        n = int(length/.55)
        for i in range(n):
            cushion(p,(x+length*((i+.5)/n-.5),y+.5,z+.12*(-1)**i),.47,.87,CANOPY[i%5],Y,i)
    for sign in (-1,1):
        for x in (-1.64,4.47):
            p.slab((x,y+.94,1.32+sign*1.53),(.16,1.87,.16),STONE,"Kraft",FRAME)
        p.slab((1.415,y+1.89,1.32+sign*1.53),(6.62,.17,.16),STONE)
    for j in range(15):
        p.slab((-1.82+.46*j,y+2.04,1.32),(.21,.15,3.49),"b87951","Kraft",DARK)


def academic(s: Plot, p: Part, base, top, brick):
    """D1's deep grid, workshop sun breaks, and the screened mechanical floors."""
    data = s.id == 'C3'
    arcade = s.id in ('C2','B1a','F1','Primary','F3Study')
    pierced = s.id in ('B1e','D1b','C1','A2')
    offset = -1 if s.id in ('D1','C2','B1c','A2','F1','Primary') else 1
    w,d = s.w,s.d
    h = top-base
    tower = (2.5 if data else 1.77) if not arcade else 1.2
    step = w*(.22 if pierced else .164)
    for face,(x,z,yaw,width) in enumerate(sides(s)):
        p.local((x,0,z),(0,yaw,0))
        long = face%2==0
        side = offset if face in (0,1) else -offset
        # End walls on the outer service spine are nearly blind. A full-height
        # stair slit turns the corner and connects to the plant room above it.
        if (face==1 and offset<0) or (face==3 and offset>0):
            wall(p,0,(base+top)/2,-.13,width,h,.27,brick,"Kraft",DARK)
            glazing(p,width*.29,-.16,.79,base+.06,top-.15,1,s.floors-1)
            if pierced or data:
                wall(p,-width*.16,(base+top)/2,-.21,width*.39,h-.6,.1,FRAME)
                screen(p,-width*.16,-.43,width*.39,base+.3,h-.6,brick)
            continue
        core = step if long else width*.095
        centre = side*(width-core)/2
        wall(p,centre,(base+top)/2,-.29,core,h,.61,brick,"Kraft",DARK)
        glazing(p,centre+side*core*.31,-.31,.46,base+.23,top-.28,1,s.floors-1,"315365")
        if not face and s.id[:2] in ('D1','C1','C2','C3','B1'):
            identifier(p,s.id[:2],centre-side*.31,top-.99,-.358,.62)
        span = width-core
        mid = -side*core/2
        n = max(3,round(span/(2.3 if arcade else 1.43 if s.id=='D1' else 1.88)))
        glazing(p,mid,.099,span,base+.08,top,n*2 if arcade else n,s.floors-1,
                "315366" if data else "4b7286")
        if not data and not arcade:
            for j in range(1,s.floors):
                p.slab((mid,base+j*STOREY-.56,.032),(span,.051,.084),FRAME)
        for i in range(n+1):
            u = mid+(span-.25)*(i/n-.5)
            wide = i in (0,n)
            post = .43 if wide or data else .17 if arcade else .25
            wall(p,u,(base+top)/2,-.34 if wide else -.24,post,h,.49,brick,"Kraft",DARK)
        for j in range(s.floors):
            y = base+j*STOREY
            wall(p,mid,y,-.27,span,.43 if data else .23,.45,brick,"Kraft",DARK)
            if j and arcade:
                p.slab((mid,y-.16,-.31),(span,.115,1.12),STONE,"Kraft",DARK)
                p.slab((mid,y+.31,-.73),(span,.059,.081),FRAME)
        if long and pierced:
            band = span*.38
            screen(p,mid+side*(span-band)/2,-.51,band,base+.21,h-.42,brick)
        if data:
            for row in range(8):
                p.slab((mid,base+.4+row*(h-.8)/7,-.51),(span,.137,.39),"907166","Kraft",DARK)
    p.local()
    if s.id in ("F1","F3Study","B1a"):
        hip(p,0,0,w+1.21,d+1.28,top+.36,1.08)
    else:
        service_deck(p,0,0,w+.6,d+.58,top,brick,0 if s.id=="D1" else 4 if data else 2)
    if s.id=="D1":
        roof_garden(p,w,d,top)
    if s.id in ('Primary','F1_Wing1'):
        return
    x = offset*(w-step)/2
    p.slab((x,top+tower/2,-d*.19),(step,tower,d*.49),brick,"Kraft",DARK)
    p.slab((x,top+tower,-d*.19),(step+.1,.137,d*.49+.19),STONE)
    for j in range(5):
        p.slab((x,top+.42+j*.13,-d*.435-.026),(step*.62,.084,.07),FRAME)


def residence(s: Plot, p: Part, base, top, brick):
    """Balcony slabs between brick bookends on D5/F5. G5 has paired vertical bays."""
    w,d = s.w,s.d
    tower = s.form=='highrise'
    north = s.id.startswith('G5North')
    west = s.id.startswith('D') or s.id in ('Cheng','De','A4')
    seed = sum((i+1)*ord(c) for i,c in enumerate(s.id))
    split = .62 if s.id in ('Cheng','F5c','F5d','D5fg') else .33
    if tower:
        split = .5
    h = top-base
    core = 'a56851' if north else brick
    for face,(x,z,yaw,width) in enumerate(sides(s)):
        p.local((x,0,z),(0,yaw,0))
        if face%2:
            wall(p,0,(base+top)/2,-.085,width,h,.25,core,"Kraft",DARK)
            for u in (-width*.31,width*.16) if tower else (-width*.29,):
                glazing(p,u,-.118,1.03 if tower else 1.56,base+.08,top-.16,2,s.floors-1,"284354")
                wall(p,u+.27,(base+top)/2,-.26,.145,h,.16,core)
            if not tower:
                for j in range(s.floors-1):
                    wall(p,width*.21,base+1.23+j*STOREY,-.12,1.42,1.32,.04,FRAME,"Window",STONE)
                    for k in range(5):
                        p.slab((width*.21,base+.71+j*STOREY+k*.26,-.17),(1.52,.083,.14),"c6b8a3")
            continue
        end = 1.49 if north else 1.07 if west else .76
        span = w-2*end
        n = max(3,round(span/(2.74 if tower else 2.18)))
        glazing(p,0,.16,span,base+.02,top,n*2,s.floors-1,"395465")
        for side in (-1,1):
            wall(p,side*(w-end)/2,(base+top)/2,-.45,end,h,.71,core,"Kraft",DARK)
        if north:
            wall(p,0,(base+top)/2,-.63,1.13,h,.92,core,"Kraft",DARK)
        elif tower:
            # A continuous recessed stair slot beside the projecting balcony stack.
            u = (span/2-.53)*(1 if face==0 else -1)
            wall(p,u,(base+top)/2,-.94,1.09,h,.99,FRAME,"Kraft",DARK)
            for j in range(s.floors-1):
                wall(p,u,base+1.25+STOREY*j,-.97,.71,1.96,.08,"658492","Window",FRAME)
        for j in range(s.floors-1):
            y = base+j*STOREY
            reach = .81 if face==0 else .51
            if tower:
                reach = .48 if north else .84
            trim = STONE if not west else "dcc5ab"
            if west and j==s.floors-2:
                reach += .24
            p.slab((0,y+.045,-reach/2),(span+.16,.17,reach+.43),trim,"Kraft",DARK)
            for k in range(1,n):
                u = span*(k/n-.5)
                p.slab((u,y+1.27,-reach*.36),(.093,2.4,reach+.21),trim,"Kraft",DARK)
            for side in (-1,1):
                width = span*(split if side<0 else 1-split)-.14
                mid = side*(span-width)/2
                rail = "ae9785" if west else "92a8b0" if north else "c4cecb"
                wall(p,mid,y+.49,-reach-.14,width,.42 if west else .58,.091,rail if j%3!=1 else "8b9b9a","Kraft",FRAME)
                p.slab((mid,y+.942,-reach-.14),(width,.071,.107),FRAME)
                if face==0:
                    for k in range(1,ceil(width/.57)):
                        u = mid+width*(k/ceil(width/.57)-.5)
                        p.slab((u,y+.558,-reach-.202),(.033,.739,.037),trim)
            if west and face==0:
                # Recessed end balconies on the D5 court, with brick privacy screens.
                side = -1 if seed%2 else 1
                wall(p,side*(span/2-.64),y+1.26,-.931,1.32,2.45,.15,brick,"Kraft",DARK)
                for k in range(4):
                    wall(p,side*(span/2-.64),y+1.16+k*.21,-.956,.87,.082,.052,FRAME)
            if not tower and face==0 and (j+seed)%3:
                # Small changes of use at balcony scale, with clear circulation behind.
                u = span*((j*3+seed)%n+.5)/n-span/2
                p.slab((u,y+1.83,-.31),(1.28,.041,.04),FRAME)
                fabrics = ("e8ca9d","628090","eff1e0","ab5c48","77a897")
                for k in range(2+(j+seed)%2):
                    cloth = fabrics[(seed+j+k)%len(fabrics)]
                    p.slab((u+.39*(k-1),y+1.54,-.33),(.29,.55+.095*k,.045),cloth,"Kraft")
    p.local()
    service_deck(p,0,0,w+.19,d+.23,top,core,2)
    if west:
        for side in (-1,1):
            p.slab((0,top+.61,side*(d/2-.79)),(w-.26,.17,1.73),STONE,"Kraft",DARK)
        p.slab(((w/2-1.03)*(-1 if seed%2 else 1),top+.92,0),(1.94,1.84,d+.18),core,"Kraft",DARK)
    elif north:
        # Recess the headhouse into a pair of taller parapet blades.
        for sign in (-1,1):
            p.slab((sign*(w/2-1.07),top+.74,0),(1.28,1.48,d-.05),core,"Kraft",DARK)
        p.slab((0,top+1.51,0),(w-.5,.17,d-.58),"baa794","Kraft",DARK)
    elif tower:
        # A hollow brick crown carries a narrow pergola over the south block.
        for side in (-1,1):
            p.slab((side*(w/2-.42),top+.97,0),(.84,1.94,d+.18),core,"Kraft",DARK)
            p.slab((0,top+1.86,side*(d/2-.12)),(w,.39,.42),core,"Kraft",DARK)
        for j in range(7):
            p.slab(((j-3)*(w-1.3)/7,top+1.87,0),(.22,.18,d-.31),"bd896f","Kraft",DARK)
    else:
        for sign in (-1,1):
            p.slab((sign*(w/2-.42),top+.58,0),(.81,1.16,d+.14),brick,"Kraft",DARK)
            p.slab((0,top+1.12,sign*(d/2-.23)),(w,.265,.42),brick,"Kraft",DARK)
        for j in range(6):
            p.slab(((j-2.5)*(w-1.4)/6,top+1.21,0),(.18,.155,d-.18),"c6876f")


def innovation(s: Plot, p: Part, base, top):
    """E5. A shaded rectangular gallery links offset studios around a circular court."""
    white, shadow = "f2efe3", "9daab0"
    terrace = base+2.13
    for x,z,yaw,length in sides(s):
        p.local((x,0,z),(0,yaw,0))
        glazing(p,0,.89,length-1.66,base,terrace,round(length/1.13),1,"384f60")
        p.slab((0,base+.074,.19),(length+1.07,.19,1.67),white,"Kraft",shadow)
        n = round(length/.44)
        for j in range(n+1):
            p.slab(((length-.13)*(j/n-.5),base+1.07,-.32),(.093,1.92,.54),white,"Kraft",shadow)
        p.slab((0,terrace-.12,-.4),(length+.97,.32,.48),white,"Kraft",shadow)
        p.slab((0,terrace+.29,-.42),(length+.87,.48,.047),"7f9ea4","Cellophane")
        p.slab((0,terrace+.55,-.42),(length+.92,.061,.08),FRAME)
    p.local()
    p.slab((0,terrace-.1,0),(s.w+.44,.26,s.d+.43),"d6c9b7","Kraft",shadow)

    # Fold the opaque west wall around its corner. The east studio steps back
    # to expose the court, with two levels of glazing facing the lake.
    for west,x,z,w,d,cap in ((True,-4.29,-.58,8.46,9.48,top-.88),
                             (False,5.94,1.43,4.87,8.17,top)):
        h = cap-terrace
        faces = ((x,z-d/2,0,w),(x-w/2,z,90,d),(x,z+d/2,180,w),(x+w/2,z,-90,d))
        for face,(u,v,yaw,length) in enumerate(faces):
            p.local((u,0,v),(0,yaw,0))
            glazing(p,0,.11,length,terrace,cap,round(length/.74),2,"294356")
            p.slab((0,cap-.23,0),(length+.45,.51,.45),white,"Kraft",shadow)
            p.slab((0,terrace+.39,0),(length+.34,.72,.37),white,"Kraft",shadow)
            if west and face==0:
                wall(p,1.18,cap-1.37,-.33,6.24,2.75,.46,white,"Kraft",shadow)
                for i,j in ((0,1),(1,0),(2,1),(2,2),(3,0),(4,0),(6,1),(7,2),(7,3),(9,2)):
                    wall(p,-1.21+i*.48,cap-2.38+j*.42,-.354,.34,.31,.05,FRAME,"Window",shadow)
            elif (west and face==1) or (not west and face==2):
                wall(p,-length*.18,terrace+h/2,-.21,length*.65,h,.39,white,"Kraft",shadow)
            elif face%2:
                for j in range(1,5):
                    wall(p,length*(j/5-.5),terrace+h/2,-.07,.11,h,.25,white)
        p.local()
        p.slab((x,cap-.06,z),(w+.46,.18,d+.47),white,"Kraft",shadow)
        p.slab((x,cap+.04,z+.55),(w*.62,.077,d*.39),"638092","Window",shadow)
        for k in range(7):
            p.slab((x+w*.103*(k-3),cap+.098,z+.55),(.083,.084,d*.41),white)
    p.slab((1.7,terrace+2.32,3.17),(3.82,.36,1.93),white,"Kraft",shadow)
    for sign in (-1,1):
        p.slab((1.7,terrace+.48,3.17+sign*.89),(3.61,.88,.1),white,"Kraft",shadow)
    x,z = 1.77,-1.18
    p.disc((x,terrace+.08,z),1.51,.065,"7eaa67","Leaf",32)
    for j in range(3):
        p.ring((x,terrace+.16+.16*j,z),1.57-.26*j,.25,.14+.16*j,STONE,"Kraft",32,36,317,edge=shadow)
    for j in range(10):
        a = j*tau/10
        cushion(p,(x+.52*cos(a),terrace+.24,z+.52*sin(a)),.37,.83,CANOPY[j%5],Y,j)
    for side in (-1,1):
        p.slab((4.12*side,terrace+.18,-5.86),(6.46,.31,.47),"84a166","Leaf",shadow)


def public_hall(s: Plot, p: Part, base, top, brick):
    """Long public windows, auditorium and sports lantern."""
    w,d = s.w,s.d
    arena = s.id=='Arena'
    small = s.id in ('Nursery','Cafe')
    if arena:
        top = base+2.3
    for i,(x,z,yaw,width) in enumerate(sides(s)):
        p.local((x,0,z),(0,yaw,0))
        n = round(width/1.3)
        glazing(p,0,.068,width,base,top,n,max(1,s.floors-1),"527783")
        for j in range(max(1,s.floors-1)):
            y = base+STOREY*j
            p.slab((0,y+.19,-.13),(width+.34,.41,.61),brick,"Kraft",DARK)
        for j in range(n+1):
            u = (width-.26)*(j/n-.5)
            p.slab((u,(base+top)/2,-.162),(.174,top-base,.52),STONE if arena else brick,"Kraft",DARK)
        if small and not i:
            for k in range(n):
                u = width*((k+.5)/n-.5)
                c = ("d77450","f3cb7d","529683")[k%3] if s.id=='Nursery' else ("ecddc2","467963")[k%2]
                p.panel([(u+v*width/n,base+.19-r*.62,-.21-r) for v,r in ((-.5,0),(.5,0),(.5,1),(-.5,1))],
                        (0,-.08,0),c,"Kraft",DARK)
    p.local()
    if arena or s.id=='Forum':
        p.slab((0,top+.064,0),(w+1.26,.21,d+1.17),brick,"Kraft",STONE)
        # A clear span made of shallow folded trusses with north lights.
        n = 7 if arena else 4
        for i in range(n):
            a,b = (i/n-.5)*w,((i+1)/n-.5)*w
            peak = 1.35 if arena else .91
            p.panel([(a,top+.18,-d/2),(a,top+.18,d/2),(b,top+peak,d/2),(b,top+peak,-d/2)],
                    (0,-.08,0),"aec7bb" if arena else "a36048","Origami",STONE)
            p.slab((b,top+peak/2,0),(.096,peak,d),"7499ab","Window",FRAME)
            for side in (-1,1):
                p.cut([(a,top+.16),(b,top+.16),(b,top+peak)],side*d/2,.083,brick,"Kraft",STONE)
    elif small or s.id=='D5Dining':
        hip(p,0,0,w+1.17,d+1.17,top+.22,.96,"417968" if not small else "849a7d")
    else:
        service_deck(p,0,0,w+.87,d+.87,top,brick)
