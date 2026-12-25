"""Pop-up reading tables and room-specific exhibits. Dimensions in the room's local frame."""
from math import cos, sin, tau

from campus_facades import WALL
from scut_levels import BASE
from craft import CORE, CREAM, CUT, GOLD, INK, KRAFT, NAVY, RED, TEAL, Vector, tint
from north_stock import DESK


LIBRARIES = {
    'ScutDxc': ('Library','243d65','5488a2'),
    'ScutGzic': ('Stacks','9e432f','d2784c'),
}


def curtain(p, x, z, low, width, color):
    # Gold cord binds the two cut faces of the pleated silk.
    for j in range(8):
        a,b=x+width*(j/8-.5),x+width*((j+1)/8-.5)
        u,v=z-.09*(j%2),z-.09*(1-j%2)
        p.panel([(a,low,u),(b,low,v),(b,3.39,v),(a,3.39,u)],(0,0,.016),
                color if j%2 else tint(color,.15),'Book',CORE)
        p.beam((a,low+.07,u-.014),(b,low+.07,v-.014),.027,GOLD,'Gold')
    p.beam((x-width/2-.09,3.42,z),(x+width/2+.09,3.42,z),.068,KRAFT)


def orbit(p, r, ink):
    # A tilted orrery built from separate card strips, including a small satellite.
    p.rod((0,-.19*r,0),(0,.19*r,0),.28*r,'ffe28a','Lamplight',10,.24*r)
    for i in range(3):
        def point(a):
            u=r*(.52+.24*i)
            return (u*cos(a),u*sin(a)*(.33 if i%2 else -.36),u*sin(a)*.85)
        p.stroke([point(tau*k/24) for k in range(25)],.019,ink if i==1 else GOLD,'Gold')
        x,y,z=point(.9+i*2.39)
        p.rod((x,y-.097*r,z),(x,y+.097*r,z),.116*r,(RED,TEAL,ink)[i],'Origami',7,.08*r)


def paper_wing(p, span, ink):
    beak=(0,.12*span,-.55*span)
    for sign in (-1,1):
        ridge=(sign*.25*span,.17*span,.08*span)
        body=(0,-.19*span,.18*span)
        tail=(sign*.113*span,0,.43*span)
        p.panel([beak,ridge,body],(0,-.012,0),ink,'Origami',GOLD)
        p.panel([body,ridge,tail],(0,-.012,0),tint(ink,.21),'Origami',CORE)
        p.panel([beak,(sign*span,.33*span,.49*span),ridge],(0,-.012,0),CUT,'Origami',ink)


def installations(p,name,depth,ink,light):
    if name=='ScutDxc':
        for j in (-1,0,1):
            x,z=j*1.6,j*2.26
            p.local((x,2.949,z),(0,22+j*43,0))
            p.rod((0,0,0),(0,.59,0),.022,KRAFT,n=6)
            orbit(p,1.24 if not j else .83,light)
            p.disc((0,.55,0),.36,.071,ink,n=12)
    else:
        for j in range(7):
            z=(j-3)*2.24
            p.local((0,0,z))
            for s in (-1,1):
                p.beam((0,3.22,0),(s*1.72,2.921,0),.087,ink,'Kraft')
                p.beam((s*1.72,2.921,0),(s*2.52,3.246,0),.085,light)
                p.beam((s*1.72,2.92,0),(s*1.72,3.4,0),.048,GOLD)
                p.beam((s*.11,3.162,0),(s*1.69,2.872,0),.037,'ffe4a0','Lamplight')
            x=.7*cos(j*1.55)
            p.local((x,2.717,z),(0,14*j-39,0))
            p.rod((0,0,0),(0,.807,0),.012,KRAFT,n=5)
            paper_wing(p,.66 if j%2 else .84,light)
    p.local()


def popup(book,root,name,depth,ink,light):
    # The book opens towards the viewer. Keep the full hinge sweep over the top of the case.
    top=book.part('BookCase',(-2.73,0,-depth/2+2.73),parent=root)
    book.block((0,0,0),1.82,1.19,1.04,role='Table',parent=top)
    top.slab((0,.095,0),(1.67,.16,1.021),ink,'Kraft',NAVY)
    top.slab((0,.54,0),(1.54,.73,.91),light,'Kraft',ink)
    for i in range(-6,7):
        top.slab((i*.116,.537,-.463),(.059,.718,.043),light,'Kraft',CORE)
    top.slab((0,.937,0),(1.82,.094,1.19),ink,'Book',KRAFT)
    top.slab((0,.995,0),(1.52,.024,1.041),GOLD,'Gold',ink)
    for s in (-1,1):
        top.slab((s*.357,1.028,0),(.698,.047,.979),CREAM,'Book',CORE)
        for j in range(3):
            top.slab((s*.395,1.054,-.429+j*.04),(.49-j*.08,.005,.014),ink)
    top.slab((.492,1.058,-.444),(.078,.012,.43),RED,'Book')
    page=book.part('PopUp',(0,1.077,-.187),parent=top)
    if name=='ScutDxc':
        for side in (-1,1):
            for j in range(6):
                x=(.162+j*.084)*side
                page.slab((x,.066+.023*j,0),(.066,.132+.046*j,.049),light,'Kraft',GOLD)
        page.oval((0,.302,-.021),.267,.267,.045,ink,n=24)
        page.oval((0,.302,-.032),.221,.221,.014,'f9ba51',n=24)
        page.oval((.045,.336,-.041),.18,.18,.012,ink,n=20)
        page.oval((.138,.341,-.046),.042,.042,.009,CREAM,n=6)
    else:
        for j in (-1,0,1):
            x=.424*j
            h=.51-abs(j)*.119
            page.slab((x,h/2,0),(.424,h,.061),ink,'Kraft',CORE)
            page.slab((x,h,0),(.427,.035,.081),CREAM,'Book',GOLD)
            page.oval((x,h-.204,-.039),.144,.144,.012,CUT,n=16)
            page.slab((x,(h-.204)/2,-.034),(.288,h-.204,.012),CUT)
            page.oval((x,h-.203,-.047),.113,.113,.008,TEAL,n=16)
            page.slab((x,(h-.203)/2,-.044),(.226,h-.203,.008),TEAL)


def pinup(p,z,dye,mode):
    # Illustration in relief over the side aisles, below the row of lights.
    for side in (-1,1):
        p.local((side*3.21,2.703,z-.32))
        p.slab((0,0,0),(2.231,.89,.049),dye,'Book',CORE)
        for x in (-.85,.85): p.rod((x,.411,0),(x,.823,0),.014,KRAFT,n=5)
        for j in range(9):
            x=(j-4)*.227
            h=.193+.421*(.5+.5*sin((1 if mode else 2.13)*j+side))
            if mode:
                p.cut([(x-.109,-.317),(x,-.317+h),(x+.191,-.317)],-.044-j*.004,.026,
                      (CUT,'d79852','7cbbbb')[j%3],'Origami',GOLD)
            else:
                p.slab((x,h/2-.335,-.039),(.133,h,.04),GOLD if j%3 else CREAM)
                p.oval((x,h-.26,-.054),.037,.037,.021,CUT,n=6)
        p.slab((0,-.364,-.054),(2.06,.028,.035),GOLD)


def frame(p,z,ink):
    # A suspended triangulated model between the two banked work surfaces.
    p.local((0,2.612,-.54))
    for s in (-1,1):
        for x in (-1.74,1.74): p.rod((x,.014,s*.368),(x,.93,s*.368),.012,INK,n=5)
        for i in range(10):
            x=(i-5)*.406
            p.stroke([(x,0,s*.367),(x+.203,.436,s*.367),(x+.406,0,s*.367)],.047,ink)
            p.beam((x,0,-.367),(x,0,.367),.039,KRAFT)
        p.beam((-2.03,.428,s*.367),(2.03,.428,s*.367),.061,ink)
    p.slab((0,0,0),(4.11,.094,.85),NAVY,'Kraft',CORE)
    p.slab((0,-.062,0),(3.93,.037,.24),'fff1b6','Lamplight')


def rooms(book,plan):
    name=plan.name
    library,ink,light=LIBRARIES[name]
    for s in plan.sites.values():
        if not s.room: continue
        z=s.d/2-WALL
        def insert():
            return book.part('Insert_'+s.id,(s.x,BASE,s.z),(0,s.angle,0))
        if s.id==library:
            p=insert()
            installations(p,name,s.d,ink,light)
            popup(book,p,name,s.d,ink,light)
        elif name=='ScutDxc' and s.id=='Music':
            # The new concert hall opens to a second-floor gallery. Only run
            # the baffles over the stalls, leaving the well and stair open.
            p=insert()
            for j in range(9):
                u=-4.35+j*.63
                p.slab((u,3.33,-z+1.791),(.128,.337,3.089),'ae6a41','Book',KRAFT)
                if j%2:p.slab((u,3.139,-z+1.791),(.074,.044,3.086),'fff2bd','Lamplight')
        elif s.id in ('D3','Create','B5'):
            frame(insert(),z,ink if s.id in ('D3','B5') else light)
        elif s.room=='exhibit':
            p=insert()
            for side in (-1,1): curtain(p,side*3.79,z-.21,.15,1.47,ink)
        elif s.room in ('class','studio'):
            seed=sum(map(ord,s.id))
            pinup(insert(),z,ink if seed%3 else light,seed%2)
        elif s.room=='canteen' and s.d>=9:
            p=insert()
            for j in range(-2,3):
                x,z0=(j*.94),-z+2.11+.32*(j%2)
                y=2.61+.18*(j%2)
                p.rod((x,y,z0),(x,3.54,z0),.018,NAVY,n=5)
                p.rod((x,y,z0),(x,y+.36,z0),.319,ink if j%2 else light,'Origami',8,.131)
                p.disc((x,y-.004,z0),.276,.028,'fff0b6','Lamplight',n=8)
                p.ring((x,y+.011,z0),.326,.029,.04,GOLD,'Gold',n=8)
