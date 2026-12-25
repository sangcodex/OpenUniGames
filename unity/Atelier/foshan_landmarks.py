"""White entrance ribbon, library screens and the two teaching wings facing Qin Lake."""
from dataclasses import replace
from math import cos, sin, pi

from campus_detail import canopy_tag
from campus_facades import BASE, LOBBY, sides, windows, shell, plaque
from gdufe_levels import PITCH as STOREY, envelope, ground, rail
from craft import CREAM, CORE, NAVY, KRAFT, GOLD, tint

GLASS = '355b6a'
IVORY = 'f4ebd5'
LIME = 'e7cfaa'
BRONZE = '724b3d'


def gate(book, site, p):
    if site.id == 'WestGate':
        for side in (-1,1):
            x = side*6.4
            p.slab((x,1.98,0),(3.2,3.96,2.6),'c47654',edge=CORE)
            p.slab((x,2.11,-1.34),(2.74,1.57,.08),'366679','Window',IVORY)
            for j in range(5):
                p.slab((x+(j-2)*.52,2.1,-1.43),(.056,1.59,.11),IVORY)
            book.block((x,0,0),3.28,2.93,4,parent=p)
        for y,w,d,ink in ((4.2,18,3.84,IVORY),(4.62,19,4.01,'526375')):
            p.slab((0,y,0),(w,.42,d),ink,'Kraft',CORE)
        book.block((0,3.99,0),19,4,.84,parent=p)
        plaque(book,site,p,(0,4.34,-2.08),3.14,NAVY,.77)
        return
    # Sheet seams follow the two different radii of the voussoirs. The north
    # end turns up beyond the pier, the stone inscription sits at the south foot.
    def edge(x,t):
        y = 1.2 + 6.68*cos(pi*(x-.6)/25.6)
        return y + t*(1.32+.0057*x*x)
    for i in range(48):
        a,b = -12+i*.54,-12+(i+1)*.54
        for row in range(2):
            u,v=row*.5,(row+1)*.5
            shape=[(a,edge(a,u)),(b,edge(b,u)),(b,edge(b,v)),(a,edge(a,v))]
            p.cut(shape,-1.19,2.38,('efe5ce','f9f2df','f6eedb')[(i+row)%3],
                  'Origami','d3bfa1','efe7cc')
            p.beam((a,edge(a,u),-1.197),(a,edge(a,v),-1.197),.017,'b8a689')
        for t in (0,.5,1):
            p.beam((a,edge(a,t),-1.2),(b,edge(b,t),-1.2),.018,'ac9984')
        p.cut([(a,edge(a,1)),(b,edge(b,1)),(b,edge(b,1)+.11),(a,edge(a,1)+.11)],
              -1.245,2.49,'b5a183',edge='947c65')
        base=min(edge(a,0),edge(b,0))
        book.block(((a+b)/2,base,0),.54,2.41,max(edge(a,1),edge(b,1))-base+.11,parent=p)
    for x,w in ((-11.4,2.31),(13,2.92)):
        p.slab((x,1.02,0),(w,2.04,2.29),IVORY,edge=CORE)
        book.block((x,0,0),w,2.29,2.04,parent=p)
    p.slab((-13,.188,-1.55),(11.7,.376,1.57),'84614d','Kraft',CORE)
    p.slab((-13,1.62,-1.55),(11.24,2.55,1.07),'dfc8a3',edge=CORE)
    p.slab((-13,2.93,-1.55),(11.7,.16,1.35),IVORY,edge=CORE)
    board=book.part('Plate_EastArch',(-13,1.67,-2.105),parent=p)
    board.slab((0,0,0),(10.94,2.27,.058),'fff2d6',edge=CORE)
    book.block((-13,0,-1.55),11.7,1.57,3.01,parent=p)
    # The concertina barrier folds back against the north pier.
    for j in range(9):
        x=8.45+j*.35
        for u in (-1,1):
            p.beam((x,.18,0),(x+u*.37,1.35,0),.045,'66727b')
        p.disc((x,.103,0),.092,.15,NAVY,n=7)
    book.block((9.84,0,0),3.58,.24,1.38,parent=p)


def library(book,s,root,p,ink):
    # Front colonnade to the lawn, brass fins to the water, deep cubby screens
    # across the short sides. Screens stand clear of the cut window openings.
    top=envelope(book,s,root,p,ink)
    x,z=s.w/2,s.d/2
    for side in (-1,1):
        for u in (4.52,9.03,13.54,18.05,22.55):
            p.slab((side*u,top/2,-z-2.91),(.57,top,.61),LIME,'Kraft',IVORY)
            book.block((side*u,.03,-z-2.91),.57,.61,top,parent=root)
            p.slab((side*u,top-.23,-z-1.43),(.46,.42,3.1),IVORY,edge=CORE)
        p.slab((side*(x-1.38),top*.5,-z-1.49),(2.81,top,3.03),ink.paper,edge=CORE)
        book.block((side*(x-1.38),0,-z-1.49),2.81,3.03,top,parent=root)
        for j in range(10):
            p.slab((side*(x-2.41)+side*j*.218,top*.5,-z-3.07),(.059,top-.53,.142),'b88b61')
        p.local((side*x,0,0),(0,-90*side,0))
        for j in range(12):
            u=-z+j*s.d/11
            p.slab((u,top*.52,-.48),(.146,top*.97,.67),BRONZE,edge='9c6d50')
            if j==11: continue
            bay=s.d/11
            for k in range(8):
                y=.81+k*(top-.98)/8
                p.slab((u+bay/2,y,-.52),(bay-.146,.156,.7),BRONZE,edge='bb9171')
                delta=(.27,.48,.69,.32,.53)[(k*3+j)%5]
                p.slab((u+bay*delta,y+.93,-.58),(.088,1.75,.46),'976750',edge=CORE)
                if (j+3*k)%4==1:
                    p.slab((u+bay*delta/2,y+.72,-.46),(bay*delta-.13,1.14,.07),IVORY,'Kraft',CORE)
        p.local()
        book.block((side*(x+.51),.67,0),.78,s.d,top-.5,parent=root)
    p.slab((0,top+.21,-1.24),(s.w+.6,.42,s.d+4.06),IVORY,'Kraft',CORE)
    p.slab((0,top-.28,-z-3.19),(s.w,.96,.48),ink.paper,edge=LIME)
    for j in range(43):
        u=(j-21)*1.08
        length=.69 if j%6 else 1.11
        p.slab((u,top*.51,z+length/2+.14),(.122,top-.29,length),'d3a754','Gold',LIME)
    book.block((0,0,z+.67),s.w,1.29,top,parent=root)
    canopy_tag(book,root,'FsLibrary',(0,4.32,-z-5.47),6.04,.87,BRONZE)
    for j in range(4):
        y=4.51+j*STOREY
        p.slab((0,y,z+1.24),(28,.15,.24),'d0a54f','Gold',LIME)
    # Narrow vertical perforations and the deep stone casing frame the side screens.
    for sign in (-1,1):
        for u in (-z+.49,z-.49):
            p.slab((sign*(x+.64),top*.5,u),(.57,top,.947),LIME,edge=IVORY)
            for k in range(1,6):
                for j in (-1,0,1):
                    p.slab((sign*(x+.94),top*k/6,u+.199*j),(.054,.862,.099),BRONZE)
        for k in range(9):
            u=sign*(.51+k*1.087)
            p.slab((u,2.34,z+1.093),(.079,3.21,.279),'b8843d','Gold',IVORY)
    # Glazed central skylight and a lattice of fins cast shadows on its panes.
    p.slab((0,top+.53,0),(31,.21,10),'538991','Window',CORE)
    for i in range(21):
        p.slab(((i-10)*1.56,top+.81,0),(.19,.46,10.47),IVORY,edge=CORE)
    for side in (-1,1):
        p.slab((0,top+1.03,5.17*side),(31.81,.31,.24),LIME,edge=CORE)
    for j in range(18):
        a,b=pi*j/18,pi*(j+1)/18
        pts=[(r*cos(t),4.34,-z-3.25-.34*r*sin(t)) for r,t in
             ((6.48,a),(6.48,b),(3.44,b),(3.44,a))]
        p.panel(pts,(0,-.29,0),('d59765','cb8855')[j%2],'Kraft',IVORY)
    p.slab((0,4.19,-z-1.67),(12.94,.31,3.33),IVORY,edge=CORE)
    book.block((0,4,-z-2.74),13,5.48,.37,parent=root)


def tongxin(book,s,root,p,ink):
    rise=BASE+LOBBY
    canopy_tag(book,root,'FsTongxin',(0,4.69,-11.88),6.82,1.09,'36737c')
    for x in (-2.84,2.84):
        p.slab((x,4.41,-11.79),(.117,1.17,.149),BRONZE)
    for i in range(7):
        z=-11.12-i*.512
        y=.112-i*.012
        root.slab((0,y/2,z),(7.49,y,.512),IVORY,edge=CORE)
        book.block((0,0,z),7.49,.512,y,role='Deck',parent=root)
    for side in (-1,1):
        root.slab((side*4.32,.33,-12.3),(1.09,.6,3.55),LIME,edge=CORE)
        root.slab((side*4.32,.75,-12.3),(.98,.33,3.42),'679040','Leaf',CORE)
        book.block((side*4.32,0,-12.3),1.09,3.55,.94,parent=root)
    ground(book,s,root,p,ink)
    # The centre opens to the sky above the low link. The two end walls
    # are deliberately blind, with the classroom ribbons facing one another.
    p.slab((0,rise-.092,1.63),(13.29,.184,17.41),LIME,edge=CORE)
    for j in range(5):
        y=rise+j*STOREY
        p.slab((0,y+.136,-10.38),(13.38,.29,.24),LIME,edge=CORE)
        rail(p,(-6.71,y,-10.3),(6.71,y,-10.3),BRONZE)
        book.block((0,y,-10.3),13.41,.19,1.09,role='Rail',parent=root)
        for side in (-1,1):
            book.block((side*6.61,y,-7.2),.197,.51,1.13,role='Rail',parent=root)
    p.slab((0,rise+5*STOREY+.119,-8.91),(13.41,.237,3.64),LIME,edge=CORE)
    for side in (-1,1):
        x=10.82*side
        wing=replace(s,w=8.36,d=21)
        y0=rise
        h=5*STOREY
        for u,z,a,width in sides(wing):
            if a==0:
                book.block((x,y0,z+.09),width,.205,h,parent=root)
                p.slab((x,y0+h/2,z),(width,h,.56),ink.paper,edge=CORE)
                for i in range(7):
                    p.slab((x+side*(i-3),y0+h/2,z-.288),(.025,h,.021),'ba8e6f')
                # Narrow glazed stair slit against the inside corner of each wing.
                centre=x-side*2.71
                p.slab((centre,y0+h/2,z-.35),(2.24,h,.13),GLASS,'Window',CORE)
                for j in range(5):
                    p.slab((centre,y0+STOREY*j+.13,z-.48),(2.34,.28,.26),IVORY,edge=CORE)
                for i in (-1,0,1):
                    p.slab((centre+i*1.09,y0+h/2,z-.442),(.083,h,.11),BRONZE)
                continue
            # Cut an actual open entrance into each inward-facing wing.
            inner=abs(x+u)<7
            lo,hi=-width/2,width/2
            if inner:
                if a==90:hi-=3.15
                else:lo+=3.15
            p.local((u+x,0,z),(0,a,0))
            for k in range(5):
                windows(p,lo,hi,y0+STOREY*k,STOREY,ink,k,tall=True,clear=True)
            book.block((x+u*(1-.173/wing.w),y0,z*(1-.173/wing.d)-(lo+hi)*.5*sin(a*pi/180)),hi-lo,.173,h,a,parent=root)
            p.local()
        p.slab((x,y0+h+.16,0),(8.76,.32,20.19),IVORY,edge=CORE)
        for j in range(2,8):
            p.slab((x-side*4.41,y0+h/2,(j-3.5)*2.69),(.39,h,.28),BRONZE,edge=CORE)
        book.block((x,rise+h,0),8.91,21,.32,parent=root)
    p.slab((0,rise,-11.18),(31.12,1.18,1.74),ink.paper,edge=CORE)
    book.block((0,rise-.59,-11.18),31.12,1.74,1.18,parent=root)
    # Guard-desk fan of sloping glass at the right-hand end of the gallery.
    for j in range(14):
        a,b=j*pi/14,(j+1)*pi/14
        def point(t,y,r): return (9.6+r*cos(t),y,-10.61-r*sin(t))
        p.panel([point(a,.16,3.13),point(b,.16,3.13),point(b,2.63,3.72),point(a,2.63,3.72)],
                (0,-.061,0),'66a5ac','Window',CORE)
        p.beam(point(a,.15,3.16),point(a,2.64,3.75),.096,NAVY)
        p.panel([(9.6,3.18,-10.61),point(a,3.18,3.91),point(b,3.18,3.91)],(0,-.61,0),LIME,edge=CORE)
    for j in range(7):
        dx=j-3
        d=(3.67**2-dx**2)**.5
        book.block((9.6+dx,0,-10.58-d/2),1,d,3.14,parent=root)
