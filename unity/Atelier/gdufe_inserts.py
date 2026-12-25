"""Pop-up reading tables and room-specific exhibits. Dimensions in the room's local frame."""
from math import cos, sin, tau

from campus_facades import BASE, WALL, LOBBY
from craft import CORE, CREAM, CUT, GOLD, INK, KRAFT, NAVY, RED, TEAL, Vector, tint
from north_stock import DESK


LIBRARIES = {
    'GdufeGz': ('Books','913d35','ce7944'),
    'GdufeFs': ('Library','2b6667','73b6ad'),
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


def scales(p, size):
    p.disc((0,.055,0),.194,.055,NAVY,n=12)
    p.rod((0,.05,0),(0,size,0),.034,GOLD,'Gold',8,.022)
    p.stroke([(-size*.79,.88*size,0),(0,size,0),(size*.79,.88*size,0)],.037,GOLD,'Gold')
    for s in (-1,1):
        a=s*size*.71
        for i in range(3):
            t=tau*i/3
            p.rod((a,.89*size,0),(a+.166*cos(t),.38*size,.166*sin(t)),.009,INK,n=4)
        p.rod((a,.28*size,0),(a,.39*size,0),.082,'dd913c','Gold',10,.191)
        p.disc((a,.39*size,0),.169,.012,GOLD,n=10)


def wave_boat(p, size, ink):
    p.cut([(-size,.11*size),(-.58*size,-.23*size),(.54*size,-.23*size),(size,.11*size)],
          -size*.22,.44*size,ink,'Origami',CORE)
    for s in (-1,1):
        p.cut([(s*.83*size,.16*size),(0,.11*size),(s*.037*size,.88*size)],-.029,.058,
              CUT if s>0 else GOLD,'Origami',ink)


def installations(p,name,depth,ink,light):
    if name=='GdufeGz':
        # A timber counting frame. Each rod shows a different carry across the beam.
        length=depth-3.6
        for x in (-1.32,-.34,1.32):
            p.slab((x,3.207,0),(.13,.179,length),ink,'Kraft',KRAFT)
            for z in (-.4*length,0,.4*length):
                p.rod((x,3.21,z),(x,LOBBY,z),.039,KRAFT,n=6)
        for i in range(17):
            z=length*(i/16-.5)
            p.beam((-1.32,3.21,z),(1.32,3.21,z),.052 if i%16 else .137,ink)
            if not i%16: continue
            for j in range(7):
                x=(-1.08+.246*j+.132*(i%2)) if j<2 else (-.146+.213*(j-2)+.295*(j>=2+i%6))
                p.rod((x-.086,3.21,z),(x+.086,3.21,z),.163,light if (i+j)%4 else 'ffe39b',
                      'Kraft' if (i+j)%4 else 'Lamplight',8,.13)
    elif name=='GdufeFs':
        # Wave baffles and a fleet above the broad central reading steps.
        for j in range(16):
            z=(j-7.5)*.92
            for k in range(12):
                a,b=k*.74-4.44,k*.74-3.7
                def y(x): return 3.18+.167*sin(x*1.28+j*.61)
                p.cut([(a,y(a)),(b,y(b)),(b,3.51),(a,3.51)],z,.084,ink if j%3 else light,'Book',CUT)
                if j%3==0:
                    p.beam((a,y(a)-.017,z+.04),(b,y(b)-.017,z+.04),.041,'fff3b9','Lamplight')
        for j in range(7):
            x,z=(-1)**j*(1.11+j*.179),(j-3)*1.81
            p.local((x,2.635,z),(0,-32+j*11,0))
            p.rod((0,.23,0),(0,.905,0),.011,KRAFT,n=5)
            wave_boat(p,.44,light if j%2 else ink)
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
    if name=='GdufeGz':
        for i in range(4):
            w=.33+.047*i
            page.slab((-.168,.058+.102*i,0),(2*w,.095,.042),TEAL,'Window',ink)
            page.slab((-.168,.103+.102*i,0),(2*w+.055,.024,.064),CREAM,'Kraft',light)
            for k in range(-2,3):
                page.slab((-.168+k*.123,.06+.102*i,-.026),(.019,.09,.011),GOLD)
        page.slab((.463,.259,0),(.163,.518,.054),ink,'Book',CORE)
        page.oval((.463,.478,-.047),.128,.128,.097,GOLD,'Gold',n=16)
        page.oval((.463,.478,-.054),.098,.098,.012,CUT,n=16)
        page.stroke([(.463,.559,-.065),(.463,.478,-.065),(.519,.451,-.065)],.014,NAVY)
    elif name=='GdufeFs':
        for i in range(14):
            x=(i-6.5)*.093
            h=.062+.163*(1-(x/.68)**2)
            page.slab((x,h,0),(.092,.081,.063),ink if i%2 else light,'Book',CORE)
            page.slab((x,h+.065,0),(.018,.103,.042),KRAFT)
            page.slab((x,h+.12,0),(.093,.021,.053),GOLD)
        for x in (-.616,.616): page.slab((x,.061,0),(.072,.122,.06),ink)
        page.cut([(-.26,.322),(0,.569),(-.023,.337)],-.021,.042,RED,'Origami',GOLD)
        page.cut([(.009,.342),(.022,.583),(.29,.315)],-.021,.042,'f7bc50','Origami',GOLD)


def tribunal(p,z):
    # The judge's desk is higher than the two counsel tables.
    p.local((0,1.23,z-1.72))
    scales(p,.8)
    p.disc((1.24,.054,-.076),.21,.054,'743d26','Kraft',14)
    p.rod((1.24,.148,-.211),(1.24,.148,.076),.084,'914c28','Kraft',8)
    p.rod((1.24,.148,-.067),(1.63,.052,-.121),.033,KRAFT,n=7)
    for x in (-2.36,-1.92,2.61):
        p.slab((x,.037,0),(.392,.074,.514),NAVY if x<0 else RED,'Book',CORE)
        p.slab((x,.079,0),(.307,.014,.442),CUT)
        p.slab((x,.088,.096),(.203,.005,.046),TEAL)
    for x in (-3.14,3.14,-.91,.91):
        p.disc((x,.038,-.18),.112,.037,NAVY,n=10)
        p.rod((x,.045,-.18),(x,.321,.014),.016,INK,n=6)
        p.rod((x,.292,0),(x,.364,.057),.038,INK,n=7)
    p.local()
    for s in (-1,1): curtain(p,s*3.43,z-.19,.45,1.67,'93393a')


def paper_wing(p, span, ink):
    beak=(0,.12*span,-.55*span)
    for sign in (-1,1):
        ridge=(sign*.25*span,.17*span,.08*span)
        body=(0,-.19*span,.18*span)
        tail=(sign*.113*span,0,.43*span)
        p.panel([beak,ridge,body],(0,-.012,0),ink,'Origami',GOLD)
        p.panel([body,ridge,tail],(0,-.012,0),tint(ink,.21),'Origami',CORE)
        p.panel([beak,(sign*span,.33*span,.49*span),ridge],(0,-.012,0),CUT,'Origami',ink)


def post(p,z):
    p.local((0,1.18,z-1.84))
    for i,(x,h) in enumerate(((-1.85,.29),(-1.17,.24),(-.57,.39),(1.85,.26))):
        p.slab((x,h/2,0),(.517,h,.416),'dd9958','Kraft','b76436')
        p.slab((x,h+.005,0),(.103,.012,.42),CREAM)
        p.slab((x,h/2,-.211),(.103,h,.009),CREAM)
        p.slab((x+.126,h*.59,-.22),(.114,.098,.012),TEAL)
    p.slab((.71,.156,.012),(1.03,.312,.674),'378681','Book',NAVY)
    p.slab((.71,.347,.012),(.958,.075,.589),CUT,'Kraft',CORE)
    p.slab((.71,.184,-.333),(.498,.152,.028),INK)
    for i in range(4): p.slab((.556+i*.099,.18,-.35),(.051,.091,.014),'a4dfaf','Lamplight')
    p.local((.71,1.64,z-1.84),(0,24,0))
    paper_wing(p,.43,RED)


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
        elif name=='GdufeGz' and s.id=='Debate': tribunal(insert(),z)
        elif name=='GdufeFs' and s.id=='Mail': post(insert(),z)
        elif s.id in ('Tuoxin','Industry'):
            frame(insert(),z,ink if s.id=='Industry' else light)
        elif s.room=='exhibit':
            p=insert()
            for side in (-1,1): curtain(p,side*3.79,z-.21,.15,1.47,ink)
        elif s.room in ('class','studio') and s.id!='Lexue':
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
