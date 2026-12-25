"""Street elevations with open glazing, cut-out windows and roof silhouettes."""
from math import ceil,cos,sin,pi,tau,radians
from random import Random
from campus_facades import sides,plaque
from campus_detail import canopy_tag
from craft import CREAM, CORE, CUT, GOLD, NAVY, KRAFT, Y, tint
from scut_levels import BASE, STEEL, INK, OAK, EDGE, CLAY, rail
from scut_arch import hip, arch, identifier, service_deck, screen, JADE, STONE, DARK, FRAME, BRICK
from joinery import wall

WHITE,GLASS,SHADOW,LAMP='f2eedf','78adb8','344d5a','ffe2a3'


def glazing(p,lo,hi,y,h,brick,seed,*,sill=.68,module=1.74,thick=.165,post=.128,blind=True):
    """Cut individual panes. Their transparent centres have no opaque backing."""
    w=hi-lo; mid=(lo+hi)*.5
    if w<.51:
        if w>.01: wall(p,mid,y+h/2,0,w,h,thick,brick,'Kraft',EDGE)
        return
    n=max(1,round(w/module))
    head=.244
    bottom=y+sill
    opening=h-sill-head
    wall(p,mid,y+sill/2,0,w,sill,thick,brick,'Kraft',DARK,'eee1c9')
    wall(p,mid,y+h-head/2,0,w,head,thick,brick,'Kraft',DARK,'efdec4')
    p.slab((mid,bottom-.027,-.021),(w,.061,.121),STONE,'Kraft',OAK)
    p.slab((mid,y+h-.171,-.037),(w,.083,.122),tint(brick,-.2),'Card',DARK)
    pitch=(w-post)/n
    for i in range(n+1):
        a=lo+post*.5+pitch*i
        wall(p,a,bottom+opening*.5,0,post,opening,thick,brick,'Book',EDGE,'f1e6cd')
        if i==n: continue
        u=a+pitch*.5; pane=pitch-post
        j=(i*17+seed*29+int(w*3))%23
        # A cool transparent layer with a dark transom and copper lip.
        v=.077
        p.face([(u+dx*pane*.5,bottom+dy*opening,v) for dx,dy in ((-1,0),(-1,1),(1,1),(1,0))],
               ('5897ab','50869b','76acb8','608ca2')[j%4],'Cellophane')
        p.slab((u,bottom+opening*.77,.046),(pane,.052,.055),INK)
        for sign in (-1,1):
            p.slab((u+sign*(pane-.036)/2,bottom+opening/2,.076),(.036,opening,.071),INK)
        if pane>1.48:
            p.slab((u,bottom+opening/2,.068),(.038,opening,.066),STEEL)
        if blind and (j<5 or j in (12,19)):
            drop=(.23+.118*(j%5))*opening
            wall(p,u,y+h-head-drop/2,.128,pane-.046,drop,.025,'bba27d' if j%4==0 else '8fa8a7','Book',OAK,'f9e6bf')
            p.slab((u,y+h-head-drop,.143),(pane-.023,.039,.047),STEEL)


def porch(h,p):
    """The first 2.5 metres remain clear for the visitor and lantern."""
    s=h.s; z=-h.z; base=h.heights[1]; c=h.ink
    p.local()
    if h.key=='D3':
        arch(p,0,1.59,1.58,-2.94,2.94,base+.31,z-.59,.51,'9d4232')
        for side in (-1,1):
            h.book.block((side*2.26,0,z-.299),1.36,.56,base,parent=p)
        plaque(h.book,s,p,(0,3.59,z-.647),4.21,FRAME,.458)
        return
    if h.key in ('Stacks','Library'): return
    if h.key=='Renhou':
        for side in (-1,1):
            p.slab((side*1.59,1.63,z-.224),(.326,3.26,.36),'823d2f','Book',DARK)
            p.slab((side*1.59,.32,z-.244),(.479,.64,.44),'767a76','Kraft',INK)
            h.book.block((side*1.59,.02,z-.234),.48,.45,3.32,parent=p)
            p.rod((side*2.05,2.37,z-.68),(side*2.05,2.996,z-.68),.242,'cf422d','Book',10,.228)
            p.rod((side*2.05,2.18,z-.68),(side*2.05,3.26,z-.68),.031,GOLD,'Gold',6)
        hip(p,0,z-.479,5.74,1.63,3.31,.643,'44655d')
        plaque(h.book,s,p,(0,2.92,z-.502),2.38,'62352a',.63)
        return
    reach=1.51 if h.key in ('Core','F3','Music','D1','Arena','Create','A1','F3Study','Forum') else .94
    span=min(s.w-.95,8.2 if s.form in ('gym','dining','teaching','core','research') else 5.14)
    trim=WHITE if not h.town else 'ebd5ad'
    p.slab((0,2.73,z-reach*.5),(span,.179,reach),INK if s.room!='canteen' else c,'Kraft',EDGE)
    p.slab((0,2.841,z-reach*.5),(span+.11,.05,reach+.1),trim,'Kraft',OAK)
    p.slab((0,2.615,z-reach*.76),(span-.26,.046,.081),LAMP,'Lamplight')
    h.book.block((0,2.62,z-reach*.5),span,reach,.27,parent=p)
    plaque(h.book,s,p,(0,2.978,z-reach-.081),min(span-.23,4.87),INK,.526)
    for j in (-1,1):
        for i in range(6):
            x=j*(.23+.177*i)
            p.slab((x,2.621,z-.41),(.054,.055,.657),OAK)
        p.slab((j*1.459,1.37,z-.16),(.23,.32,.13),LAMP,'Lamplight')
        p.slab((j*1.459,1.55,z-.16),(.274,.046,.17),INK)
    if h.key=='Cafe':
        for i in range(13):
            a=-2.512+i*.388
            p.panel([(a,2.69,z-.16),(a+.386,2.69,z-.16),(a+.386,2.47,z-1.42),(a,2.47,z-1.42)],
                    (0,-.041,0),CREAM if i%2 else h.ink,'Book',CORE)


def street_floor(h,p,brick):
    s=h.s; y=BASE; height=h.heights[1]-BASE
    p.slab((0,.055,0),(s.w,.092,s.d),'dcbb94','Kraft',EDGE)
    h.book.block((0,.005,0),s.w,s.d,BASE-.005,role='Deck',parent=p)
    door=2.55
    for face,(x,z,yaw,width) in enumerate(sides(s)):
        p.local((x,0,z),(0,yaw,0))
        spans=[(-width/2,-door/2),(door/2,width/2)] if face==0 else [(-width/2,width/2)]
        for a,b in spans:
            clear=h.key in ('Core','Create','Stacks','Library','Cafe','Music')
            glazing(p,a,b,y,height,brick,face*7+2,sill=.172 if clear else .493,
                    module=1.41 if clear else 1.92,post=.121 if clear else .295,blind=not clear)
            mid=(a+b)/2
            h.book.block((x*(1-.168/s.w)+mid,BASE,z*(1-.168/s.d)),b-a,.168,height,yaw,parent=p)
        if face==0:
            wall(p,0,y+2.426+(height-2.426)/2,0,door,height-2.426,.166,brick,'Kraft',EDGE)
            p.slab((0,y+2.39,-.017),(door,.103,.24),INK,'Kraft',EDGE)
            h.book.block((0,y+2.34,z+.03),door,.24,height-2.34,parent=p)
            for side in (-1,1):
                # Open the two glass leaves flat against the reveals.
                u=side*(door/2-.068)
                p.slab((u,y+1.175,.016),(.136,2.35,.235),INK,'Book',CORE)
                p.slab((u-side*.054,y+1.175,-.112),(.031,2.349,.034),GOLD,'Gold')
                h.book.block((u,y,z+.016),.136,.251,2.37,parent=p)
                xx=side*(door/2+.594)
                p.slab((xx,y+1.16,-.083),(1.16,2.32,.031),'8ac8c2','Cellophane')
                for t in (.056,1.03,2.281):p.slab((xx,y+t,-.097),(1.16,.046,.049),STEEL)
                p.slab((xx+side*.55,y+1.16,-.094),(.063,2.322,.068),INK)
                p.rod((xx+side*.37,.91,-.19),(xx+side*.37,1.52,-.19),.022,'cea75a','Gold',6)
            p.slab((0,.068,-.32),(2.34,.069,.646),STONE,'Kraft',EDGE)
            h.book.block((0,.02,z-.32),2.34,.64,.081,role='Deck',parent=p)
    p.local()
    porch(h,p)


def upper_walls(h,p,brick):
    s=h.s; key=h.key; x=h.x; z=h.z; top=h.top
    for face,(u,v,yaw,width) in enumerate(sides(s)):
        p.local((u,0,v),(0,yaw,0))
        # Upper volumes vary independently from the ground-level storefronts.
        for j,y in enumerate(h.heights[1:s.floors],1):
            high=h.heights[j+1] if j+1<len(h.heights) else top
            height=high-y
            ends=[(-width/2,width/2)]
            if face==0 and key in ('D3','F3'):
                wing=6.08 if key=='D3' else 5.42
                ends=[(-x+wing,x-wing)]
            elif key=='Renhou' and face%2==1:
                ends=[(-width*.23,width*.23)]
                for side in (-1,1):wall(p,side*width*.365,y+height*.5,0,width*.27,height,.19,brick,'Kraft',DARK)
            if key=='Core' and not face:
                # Glass setbacks follow the three offset lintels at the lake.
                inset=(.28,.094,.19)[j-1]
                p.local((u,0,v-inset),(0,yaw,0))
            for a,b in ends:
                light=key in ('Library','Stacks','Core','Create','Music','F3','D3','Arena')
                glazing(p,a,b,y,height,brick,23*face+j*3+len(key),sill=.39 if light else .716,
                        module=1.36 if key in ('Stacks','Create','Core') else 1.74 if face%2==0 else 2.08,
                        post=.079 if light else .173,blind=key not in ('Stacks','D3','Arena'))
            p.local((u,0,v),(0,yaw,0))
        if s.floors>1:
            # Continuous structural walls stop below the parapet of D1.
            h.book.block((u*(1-.181/s.w),h.heights[1]-.186,v*(1-.181/s.d)),width,.181,top-h.heights[1]+.186,yaw,parent=p)
    p.local()


def roof_light(p,h,brick):
    a,b,w,d=h.wells[0]
    z0,z1=-h.z-.136,h.z+.136
    x0,x1=-h.x-.133,h.x+.134
    for l,r,start,end in ((x0,a-w/2,z0,z1),(a+w/2,x1,z0,z1),(a-w/2,a+w/2,z0,b-d/2),(a-w/2,a+w/2,b+d/2,z1)):
        p.slab(((l+r)/2,h.top+.091,(start+end)/2),(r-l,.182,end-start),'819395','Kraft',brick,CREAM)
    if h.key=='Renhou': return
    # Twin-pitch skylight. From every floor one can see through to the sky.
    for side in (-1,1):
        u=a+side*(w/2+.16)
        p.panel([(a,h.top+1,b-d*.52),(u,h.top+.19,b-d*.52),(u,h.top+.19,b+d*.52),(a,h.top+1,b+d*.52)],
                (0,-.033,0),'9abeca','Cellophane',STEEL)
        for i in range(11):
            z=b+(i-5)*d*.104
            p.beam((a,h.top+1.02,z),(u,h.top+.21,z),.101,WHITE,'Kraft')
        for sign in (-1,1):
            p.cut([(a,h.top+.08),(a,h.top+1),(u,h.top+.18)],b+sign*d/2,.11,STONE,'Book',INK)
    p.slab((a,h.top+1.03,b),(.195,.138,d*1.07),STEEL)

def moon_library(h,p):
    """Curved, open red-brick galleries facing the fountain at Wenya Square."""
    low,high=h.heights[1],h.top
    z=-h.z
    for sign in (-1,1):
        for u in (3.58,5.23):
            x=sign*u
            p.rod((x,.04,z-1.52),(x,low,z-1.52),.212,'e8d0a6','Kraft',10)
            p.disc((x,.44,z-1.52),.273,.412,INK,n=10)
            h.book.block((x,.03,z-1.52),.51,.51,low,parent=p)
        # A return screen on the lake side, with a stepped silhouette.
        end=sign*(h.x-.68)
        p.slab((end,high/2+.52,z-.23),(1.26,high+1.04,.68),'994538','Kraft',DARK)
        h.book.block((end,.02,z-.257),1.29,.62,high+1.12,parent=p)
        for j,y in enumerate(h.heights[1:]):
            p.slab((0,y-.078,h.z+.22),(h.w+.37,.31,.65),'c16a4f','Book',DARK)
            p.slab((sign*(h.x+.184),y-.078,0),(.61,.31,h.d+.19),'b35b42','Book',DARK)
            for k in range(7):
                p.slab((sign*(h.x+.32),y+.32+k*.349,z+1.78),(.415,.127,3.54),'d49069','Kraft',DARK)
        for k in range(5):
            p.slab((sign*(h.x+.183),(high+low)/2,z+4.48+1.58*k),(.45,high-low,.146),STONE)
    for k in range(18):
        p.slab(((k-8.5)*1.303,(high+low)/2,h.z+.16),(.148,high-low,.419),STONE)
    p.slab((0,low-.285,z-1.12),(11.9,.372,2.36),'a14735','Kraft',DARK)
    p.slab((0,low-.49,z-1.25),(12.25,.101,2.79),'e3d1af','Kraft',EDGE)
    h.book.block((0,low-.58,z-1.29),12.25,2.74,.62,parent=p)
    h.book.part('Plate_'+h.key,(0,low-.769,z-2.401),parent=h.root).slab((0,0,0),(4.02,.472,.081),INK,'Book',EDGE)
    canopy_tag(h.book,p,'DxcReading',(0,low+.066,z-2.414),9.24,.756,'9d3d2d')
    for j in range(5):p.slab(((j-2)*2.15,low-.552,z-1.46),(1.46,.021,.092),LAMP,'Lamplight')
    # Each tangent bay has an independent soffit, pierced brickwork and a
    # setback parapet. Only the end bays touch the paving.
    r=25.65; step=radians(4.4); span=2*r*sin(step/2)
    for i in range(-9,10):
        a=i*step
        x,v=r*sin(a),z-.65-r*(1-cos(a))
        base=low+.39 if abs(i)<4 else low-.12
        p.local((x,0,v),(0,4.4*i,0))
        brick=['a44934','b75b3d','bd674a','b35237'][i%4]
        for j,y in enumerate(h.heights[1:]+[high]):
            if j==0 and abs(i)<4: continue
            reach=max(.72,-v+z+.59)
            p.slab((0,y+.021,.066),(span+.03,.482,.427),brick,'Torn',DARK)
            p.slab((0,y+.171,-.147),(span+.017,.108,.137),'de925d','Kraft',DARK)
            # A trapezoid returns each strip to the straight library wall.
            def xy(u):return ((r-u)*sin(step/2),u)
            end=reach/max(.63,cos(a)) if abs(i)<8 else 2.18
            l,v0=xy(0);rr,v1=xy(end)
            p.flat([(-l,v0),(l,v0),(rr,v1),(-rr,v1)],y,.194,'aa6045','Book',DARK)
        for u in ((-.47,) if abs(i)<4 else (-.41,.084)):
            b=.092 if abs(i)<4 else .276
            p.slab((u*span,(base+high)/2,-.052),(b,high-base,.422),brick,'Torn','dc9068')
        # Wide cream spandrels and slender glazing bars separate the middle
        # reading hall from the taller red bookends and faceted wings.
        if abs(i)<4:
            for j,y in enumerate(h.heights[2:]):
                p.slab((0,y+.081,-.186),(span+.069,.566,.279),STONE,'Book','ad6f4d')
                p.slab((0,y-.181,-.32),(span+.031,.121,.084),'925039')
                p.slab((0,y+1.621,-.081),(span,2.588,.049),'5897a7','Cellophane')
                p.slab((0,y+1.618,-.119),(.052,2.746,.088),STEEL)
        if abs(i) in (6,7,8):
            for j in range(7):
                y=low+(j+.48)*h.rise
                for m in (-.23,.23):p.slab((0,y+m,.025),(span,.118,.376),'a44830','Kraft',DARK)
        if abs(i) in (4,5):
            p.slab((0,(base+high)*.5,.19),(span,high-base,.346),'a54d37','Kraft',DARK)
            for j in range(7):
                y=low+(j+.49)*h.rise
                p.slab((.249,y,-.043),(.673,2.165,.047),'346170','Window',INK)
                p.slab((.249,y-.934,-.106),(.889,.174,.219),STONE)
                p.slab((.249,y+.424,-.095),(.667,.061,.111),INK)
        if abs(i)==9:
            p.slab((0,(high+1.16)/2,.643),(span+.108,high+1.16,1.44),'9f4534','Book',DARK)
            for j in range(17):p.slab((0,.48+1.558*j,-.102),(span+.05,.049,.064),'bf7153')
            h.book.block((x+.64*sin(a),.01,v+.64*cos(a)),span+.12,1.52,high+1.25,4.4*i,parent=p)
        p.slab((0,high+.85,.116),(.161,1.69,.18),'f8deaf')
        p.slab((0,high+1.64,.746),(span+.11,.211,2.216),'92402f','Kraft',DARK)
        p.slab((0,high+1.779,.746),(span+.12,.068,2.25),STONE)
    p.local()
    a=-9*step
    canopy_tag(h.book,p,'DxcTower',((r-.377)*sin(a),high-2.563,z-.65-r+(r-.377)*cos(a)),1.53,6.47,'f6e9c5',-39.6)
    for sign in (-1,1):service_deck(p,sign*9.66,1.37,10.51,8.14,high+.185,'9a483b',2)
    h.book.block((0,low-.14,z-.987),h.w+1.24,1.964,high-low+1.9,parent=p)
    for side in (-1,1):
        for j in range(4):
            a=side*(5+j)*step
            h.book.block((r*sin(a),low-.14,z-.65-r*(1-cos(a))),span+.21,1.06,high-low+1.96,side*(5+j)*4.4,parent=p)


def terracotta_library(h,p):
    """E3. Paired leaning fins and a clear, glazed valley over the foyer."""
    from garden import cushion
    from craft import Vector
    random=Random(612)
    x,d,lo,hi=h.x,h.z,h.heights[1],h.top
    for end in (0,180):
        p.local((0,0,0),(0,end,0))
        z=-d-.193
        for side in (-1,1):
            def at(u,t,v):
                inner=1.57+t*4.14; outer=x-.13+t*3.46
                return side*(inner+(outer-inner)*u),lo+(hi-lo)*t,z+v
            for i in range(24):
                u=i/23
                brick=('ba6148','a7503a','c86c50','ad533e')[i%4]
                p.panel([at(u,0,.102),at(u,0,-.75),at(u,1,-.75),at(u,1,.102)],
                        (side*.177,0,0),brick,'Kraft','d9875f',DARK)
                if i%4==0:
                    for j in range(1,4):
                        a,b,v=at(u,j/4,-.796)
                        p.slab((a,b,v),(.24,.134,.114),STONE)
            p.beam(at(0,0,-.79),at(0,1,-.79),.124,WHITE,'Book',.225)
            for j in range(4):
                a,b,c=at(0,j/4,-.08);e,_,_=at(1,j/4,-.08)
                p.slab(((a+e)/2,b+.122,c),(abs(a-e),.51,.293),'a25140','Kraft',DARK)
            # Green shoulders fold up almost to the underside of the reading bay.
            a,b=side*4.85,side*(x-.22)
            v0,v1=z-(2.73 if not end else 1.01),z+.154
            p.panel([(a,.061,v0),(b,.061,v0),(b,lo-.262,v1),(side*3.481,lo-.262,v1)],
                    (0,-.084,.05),'85a550','Leaf','467255')
            for u in (a,b):
                e=side*3.481 if u==a else u
                p.panel([(u,.05,v0),(e,lo-.247,v1),(e,.05,v1)],(side*.12,0,0),STONE,'Kraft',EDGE)
            norm=Vector((0,v1-v0,-(lo-.323))).normalized()
            for i in range(110):
                r=random.uniform(.021,.972);t=random.uniform(.02,.951)
                q=Vector(((a+(b-a)*r)*(1-t)+(side*3.481+(b-side*3.481)*r)*t,.061+t*(lo-.323),v0+(v1-v0)*t))
                if i<22:cushion(p,q+norm*.04,.154+.076*(i%3),.76,('6e9546','97bd5d','58894a')[i%3],norm,i)
                else:p.blade(q,q+Y*random.uniform(.141,.311),(.092,0,0),norm*.067,'b2c65c','Leaf')
            p.beam((side*4.74,.05,v0-.049),(side*3.31,lo-.26,v0-.049),.38,STONE,'Book',.42)
            p.slab((side*3.31,lo-.259,(v0+v1)/2),(.381,.298,v1-v0+.15),STONE)
            h.book.block((side*(x+3.36)/2,.01,(-1 if end else 1)*(v1+v0)/2),x-3.36,v1-v0,lo-.129,parent=p)
        p.slab((0,lo-.214,(v1+v0)/2),(7.099,.239,v1-v0+.56),WHITE,'Book',OAK)
        p.slab((0,lo-.378,v0),(6.45,.046,.141),LAMP,'Lamplight')
        # Hollow, white projecting reading window and an upper curtain wall.
        centre=lo+1.675
        for s in (-1,1):
            p.slab((0,centre+1.085*s,z-.901),(15.66,.24,2.12),WHITE,'Kraft','b2ad9b')
            p.slab((s*7.691,centre,z-.901),(.278,2.162,2.12),WHITE,'Kraft','b2ad9b')
        for k in range(23):
            p.slab(((k-11)*.68,centre,z-1.783),(.054,1.94,.111),INK)
        p.slab((0,centre,z-1.77),(15.18,1.932,.021),'6dabbc','Cellophane')
        p.slab((0,hi+.109,z-.427),(2*x+7.05,.375,1.63),'a6593e','Kraft',DARK)
        for k in range(-5,6):p.slab((k*1.069,(hi+lo)*.5,z),(.076,hi-lo,.28),FRAME)
    p.local()
    plaque(h.book,h.s,h.root,(0,lo-.753,-d-3.182),5.36,FRAME,.614)
    h.book.block((0,lo-.46,-d-1.56),7.09,3.18,.57,parent=p)
    for side in (-1,1):
        for j in range(24):
            z=-d+.119+j*(h.d-.238)/23
            p.beam((side*(x+.095),lo,z),(side*(x+3.46),hi,z),.331,'b75d43','Kraft',.159)
        for j in range(5):
            width=.257+.828*j
            p.slab((side*(x+width*.5),lo+3.48*j,.01),(width,.327,h.d+.58),'a34634','Kraft',EDGE)
        service_deck(p,side*10.152,0,12.37,h.d+.38,hi+.189,'984735',5)
        for i in range(11):p.slab((side*10.12,hi+.671,-8.69+i*.58),(10.21,.092,.173),WHITE)
        h.book.block((side*(x+1.719),lo,0),3.455,h.d,hi-lo+.59,parent=p)
        h.book.block((0,lo,side*(d+.892)),h.w+7.03,1.87,hi-lo+.61,parent=p)
    # Atrium edges read as continuous light oak balconies inside the cut.
    for i,y in enumerate(h.heights[1:],1):
        for sign in (-1,1):
            p.slab((0,y-.093,sign*4.269),(6.71,.167,.061),'bf7649','Book',EDGE)
            p.slab((sign*3.348,y-.093,0),(.061,.167,8.47),'bf7649','Book',EDGE)
            for k in range(10):
                p.slab((sign*(3.62+.237*k),y-.253,.1),(.051,.14,13.34),'b7794b','Book',EDGE)
            p.slab((sign*6.082,y-.251,.1),(.071,.139,13.312),'fff2bf','Lamplight')


def red_court(h,p):
    """Real open circular reveals face the upper flight and teaching gallery."""
    lab=h.key=='D3';wing=6.08 if lab else 5.42
    x,z,t,lo=h.x,-h.z,h.top,h.heights[1]
    c='a64f3c' if lab else 'b2583f'
    for side in (-1,1):
        u=side*(x-wing/2)
        if lab or side>0:
            r=wing*.335;centre=h.heights[3]+1.76;edge=wing/2
            # The view through this window is of the same staircase that
            # the player climbs. No dummy flight or backing card in the hole.
            inner=[];outer=[];ring=[]
            for i in range(49):
                a=i*tau/48;dx,dy=cos(a),sin(a);q=edge/max(abs(dx),abs(dy))
                inner.append((u+r*dx,centre+r*dy,z-.633))
                outer.append((u+q*dx,centre+q*dy,z-.633))
                ring.append((u+(r+.181)*dx,centre+(r+.181)*dy,z-.714))
            p.band(outer,inner,(0,0,.683),c,'Kraft','703d2f',STONE)
            p.band(ring,[(xx,yy,v-.081) for xx,yy,v in inner],(0,0,.084),tint(c,-.22),'Book',DARK)
            for j in range(24):
                p.beam(inner[j*2],ring[j*2],.038,STONE)
            for a,b in ((lo,centre-edge),(centre+edge,t+.14)):
                if b<=a:continue
                wall(p,u,(a+b)/2,z-.63,wing,b-a,.701,c,'Kraft',DARK,STONE)
                for j in range(1,ceil((b-a)/.33)):
                    p.slab((u,a+j*.33,z-.638),(wing-.034,.015,.024),'be6e4e')
            p.face(inner[:-1],'8ac3c2','Cellophane')
            identifier(p,h.key,u+side*(wing*.5-1.05),t-1.29,z-.779,.843)
        else:
            for i,y in enumerate(h.heights[1:]):
                p.local((0,0,z))
                glazing(p,u-wing/2,u+wing/2,y,3.48,c,i+2,sill=.233)
                p.local()
                p.slab((u,y-.056,z-.62),(wing,.176,1.383),STONE,'Book',DARK)
                rail(None,p,(u-wing/2,z-1.22),(u+wing/2,z-1.22),INK,y)
        for sign in (-1,1):
            p.slab((u+sign*(wing*.5-.15),t/2,z-.42),(.299,t,.963),c,'Kraft',DARK)
            h.book.block((u+sign*(wing*.5-.15),.02,z-.42),.3,.967,t,parent=p)
        h.book.block((u,lo-.19,z-.384),wing,.832,t-lo+.3,parent=p)
        hip(p,u,0,wing+.93,h.d+1.03,t+.268,1.117)
        p.slab((u,t+.068,0),(wing,.17,h.d),STONE)
        p.local((side*x,0,0),(0,-side*90,0))
        for i in range(10):
            p.slab(((i-4.5)*(h.d-.35)/9,(t+lo)/2,-.153),(.263,t-lo,.493),c,'Kraft',DARK)
        for y in h.heights[1:]:p.slab((0,y,-.219),(h.d,.223,.53),c,'Kraft',DARK)
        p.local()
    hip(p,0,.76,2*(x-wing),h.d-.68,t+.246,.821)
    for j in range(7 if lab else 11):
        u=(j-(3 if lab else 5))*(.945 if lab else .566)
        head=t+(1.61-abs(u)*.558 if lab else .14)
        wall(p,u,(head+lo)*.5,z-.746,.209,head-lo,.695,c,'Kraft',DARK)
    if lab:
        p.cut([(-2.9,t),(0,t+1.71),(2.9,t)],z-.064,.18,'466471','Window',FRAME)
        p.stroke([(-2.96,t,z-.54),(0,t+1.74,z-.54),(2.96,t,z-.54)],.228,c,'Kraft',.83)
    else:
        p.slab((0,t+.19,z-.39),(6.13,.32,1.389),c,'Kraft',DARK)
    for j,y in enumerate(h.heights[1:]):
        p.slab((0,y,h.z+.09),(h.w+.36,.218,.41),c,'Kraft',DARK)
        for side in (-1,1):
            length=x-wing-3.13
            p.slab((side*(3.13+length/2),y,z-.34),(length,.236,.817),c,'Kraft',DARK)
            for k in range(4):
                p.slab((side*(3.13+k*length/3),y+1.74,z-.23),(.208,3.48,.5),c,'Kraft',DARK)
    h.book.block((0,t,0),h.w,h.d,1.78,parent=p)


def lake_core(h,p):
    z=-h.z
    for j,(offset,reach,inset) in enumerate(((.89,1.53,.32),(-.614,.43,.89),(-1.21,1.83,.12))):
        y=h.heights[j+1];w=h.w-inset;d=reach+.29
        cap=.86 if j==2 else .53 if j==0 else .296
        for a,b in ((y,.473),(y+h.rise-cap,cap)):
            p.slab((offset,a+b/2,z-d/2+.178),(w,b,d),'8b4034','Kraft',DARK)
            p.slab((offset,a+b/2,h.z+.21),(w,b,.72),'904337','Kraft',DARK)
            for side in (-1,1):
                p.slab((offset+side*(w/2-.26),a+b/2,-reach/2),(.52,b,h.d+reach),'8b4034','Kraft',DARK)
        for side in (-1,1):
            p.slab((offset+side*(w/2-.172),y+1.74,z-d/2+.172),(.344,3.48,d),'994738','Kraft',DARK)
        for n in range(1,15):
            p.slab((offset+(n/15-.5)*w,y+1.74,z-reach+.14),(.059,3.16,.149),INK)
        if j==1:
            p.slab((offset,y+.056,z-.74),(w,.141,1.72),WHITE,'Book',DARK)
            rail(None,p,(offset-w/2,z-1.511),(offset+w/2,z-1.511),STEEL,y+.124)
        p.slab((offset,y+3.457-cap,z-reach+.117),(w-.75,.049,.067),LAMP,'Lamplight')
        h.book.block((offset,y,z-reach/2),w,reach,3.48,parent=p)
    service_deck(p,-.81,-.687,h.w+.35,h.d+1.67,h.top,'8b4034',4)


def white_studios(h,p):
    a,b,w,d=h.wells[0];top=h.top
    # Rounded balcony fascia wraps the square-edged accessible gallery.
    for y in h.heights[1:]+[top]:
        for j in range(32):
            angle=j*tau/32
            p.local((a+2.137*sin(angle),y,b+2.137*cos(angle)),(0,360*j/32,0))
            p.slab((0,-.091,0),(.458,.242,.187),WHITE,'Book',STEEL)
            if y==top:p.slab((0,.31,0),(.456,.698,.158),WHITE)
        p.local()
    for face,(x,z,yaw,width) in enumerate(sides(h.s)):
        p.local((x,0,z),(0,yaw,0))
        for j,y in enumerate(h.heights[1:]):
            p.slab((0,y+.14,-.24),(width+1.57,.408,1.41),WHITE,'Book','8b9a9f')
            p.slab((0,y+h.rise-.24,-.21),(width+1.51,.581,1.143),WHITE,'Book','9eacab')
            if j==0 or face==1:
                n=round(width/.427)
                for i in range(n+1):p.slab((width*(i/n-.5),y+1.69,-.5),(.11,2.74,.67),WHITE,'Book','b4bdc0')
            elif not face:
                u=-3.91 if j==2 else 4.51
                p.slab((u,y+1.61,-.391),(7.96,2.739,1.36),WHITE,'Book','b0b8b2')
                for i,k in ((0,1),(1,1),(1,2),(3,0),(4,0),(4,1),(5,3),(6,0),(7,2),(9,1),(9,2),(10,3)):
                    p.slab((u-2.87+i*.543,y+.86+k*.47,-1.079),(.366,.367,.039),INK,'Window')
                    p.slab((u-2.87+i*.543,y+.66+k*.47,-1.127),(.41,.037,.108),'c4cfd0')
        p.local()
    for side in (-1,1):
        p.slab((side*5.632,top+.599,.697),(5.61,1.1+side*.617,8.92),WHITE,'Book','b5bec0')
        p.slab((side*5.632,top+1.17+side*.31,.697),(4.012,.09,4.883),'5a8189','Window',FRAME)
        for k in range(8):p.slab((side*5.632,top+1.22+side*.31,.697+(k-3.5)*.64),(4.19,.088,.095),WHITE)


def ancestral_house(h,p):
    # Four tiled pitches fold around a real open light well. The two ridges
    # have swallows' tails, small finials and a row of clay drip tiles.
    x,z=h.x,h.z;roof=h.top
    a,b,w,d=h.wells[0]
    for sign in (-1,1):
        u=a+sign*(w/2+.146)
        for v in (b-d/2,b+d/2):
            p.slab((u,roof/2,v),(.205,roof,.205),'84382d','Book',DARK)
            h.book.block((u,.05,v),.208,.208,roof,parent=p)
            p.slab((u,roof-.39,v),(.567,.22,.562),EDGE)
        for side in (-1,1):
            front=side==-1
            e=side*(z+.74);i=b+side*(d/2+.01);ridge=(e+i)/2
            v=i if sign<0 else e
            p.panel([(-x-.48,roof+1.29,ridge),(x+.48,roof+1.29,ridge),(x+.48,roof+.07,v),(-x-.48,roof+.07,v)],
                    (0,-.15,0),'425c60','Origami',INK)
            for m in range(-33,34):
                q=m*(x+.39)/33
                p.beam((q,roof+1.338,ridge),(q,roof+.118,v),.086,'5d7874' if m%3 else '69827d','Kraft')
            if sign<0:continue
            p.slab((0,roof+1.429,ridge),(h.w+1.16,.253,.224),'57776e','Book',EDGE)
            for t in (-1,1):
                p.stroke([(t*(x-.92),roof+1.471,ridge),(t*(x+.28),roof+1.66,ridge),(t*(x+.62),roof+1.991,ridge)],.18,STONE,'Book')
                p.slab((t*(x+.14),roof+.597,ridge),(.235,1.367,abs(i-e)+.17),'848b86','Kraft',INK)
            for k in range(-2,3):
                p.slab((k*2.78,roof-.36,e-side*.51),(.251,.646,.469),'823d2c')
        v=a+sign*w*.5;end=sign*(x+.42)
        p.slab(((v+end)*.5,roof+.318,b),(abs(end-v),.292,d+.26),'3f5858','Book',EDGE)
        for k in range(15):p.slab(((v+end)*.5,roof+.49,b+(k-7)*d/14),(abs(end-v),.093,.081),'607872')
        for k in range(4):
            u=sign*(2.67+k*1.44)
            p.slab((u,roof*.5,-z-.172),(.166,roof,.278),'80392a','Kraft',DARK)
            h.book.block((u,.03,-z-.135),.181,.292,roof,parent=p)
            for y in (1.68,4.92):
                for j in range(4):p.slab((u+.192+.305*j,y,-z-.073),(.043,2.13,.084),EDGE)
                for dy in (-.96,-.68,.68,.96):p.slab((u+.657,y+dy,-z-.085),(1.31,.042,.071),EDGE)
    h.book.block((0,roof,0),h.w+.92,h.d+1.41,1.86,parent=p)


def music_shell(h,p):
    t=h.top
    for side in (-1,1):
        a=side*h.x
        for i in range(7):
            z=-h.z+.39+i*(h.d-.78)/6
            high=t+.33+1.379*sin(pi*i/6)
            p.beam((a*.99,3.72,z),(a*1.098,high,z),.284,'ae4b37','Book',.53)
            p.beam((a*1.098,high,z),(0,high+1.03,z),.18,STONE)
            if i==6:break
            nextz=z+(h.d-.78)/6
            nxt=t+.33+1.379*sin(pi*(i+1)/6)
            p.panel([(0,high+1.03,z),(a*1.098,high,z),(a*1.098,nxt,nextz),(0,nxt+1.03,nextz)],
                    (0,-.13,0),'b44737' if i%2 else 'cc694c','Origami',DARK)
        for k in range(6):
            u=side*(2.03+k*.674)
            p.slab((u,(t+3.64)/2,-h.z-.34),(.307,t-3.64,.725),'b1533f','Book','d78860')
            p.slab((u,4.21,-h.z-.728),(.198,.671,.072),GOLD,'Gold')
    # An oversized, scored music stave and note suspended in the glass foyer.
    for k in range(5):p.slab((0,6.38+k*.328,-h.z-.23),(3.98,.045,.091),'ffcc7c','Gold')
    for x,y in ((-.656,6.652),(.447,7.03)):
        p.oval((x,y,-h.z-.39),.315,.198,.143,'f6deb3','Gold',18)
        p.slab((x+.25,y+.819,-h.z-.348),(.091,1.658,.11),'f6deb3','Gold')
    p.beam((-.41,8.218,-h.z-.339),(.716,8.616,-h.z-.339),.23,'f6deb3','Gold')
    h.book.block((0,t,0),h.w+.68,h.d,2.97,parent=p)


def ordinary(h,p,brick):
    x,z,s,t=h.x,h.z,h.s,h.top
    dorm=s.form in ('house','highrise')
    shade=tint(brick,-.19)
    for i,(u,v,yaw,width) in enumerate(sides(s)):
        p.local((u,0,v),(0,yaw,0))
        for j,y in enumerate(h.heights[1:s.floors]):
            lip=.89 if i%2==0 and dorm else .387
            p.slab((0,y+.027,-lip/2),(width+lip*.74,.236,lip+.27),STONE if h.town or dorm else brick,'Book',EDGE)
            p.slab((0,y+.162,-lip+.023),(width+.358,.051,.125),shade)
            if i%2==0 and dorm:
                count=max(3,round(width/3.16))
                for k in range(count+1):
                    a=(width-.26)*(k/count-.5)
                    p.slab((a,y+1.58,-.412),(.162,3.164,1.05),brick,'Kraft',EDGE)
                    if k==count:continue
                    b=(width-.26)*((k+.5)/count-.5)
                    p.slab((b,y+.478,-.914),((width-.26)/count,.625,.065),'84a9ae','Cellophane')
                    if (k*7+j*11+len(h.key))%5==0:
                        p.slab((b,y+1.121,-.959),(.706,.857,.056),('c9835f','467988','7b9e80')[k%3],'Book',EDGE)
                    if (k+j)%4==0:
                        p.slab((b+.693,y+.51,-.326),(.813,.578,.446),WHITE,'Book',STEEL)
                        p.oval((b+.692,y+.509,-.576),.215,.215,.041,STEEL,n=10)
                        for dy in (-.101,0,.101):p.slab((b+.691,y+.51+dy,-.589),(.395,.016,.027),STONE)
                p.slab((0,y+.995,-.921),(width,.071,.073),INK)
                for k in range(count*3+1):p.slab(((width-.26)*(k/(count*3)-.5),y+.568,-.911),(.037,.83,.044),INK)
        if not dorm:
            n=max(3,round(width/(2.6 if h.town else 1.922)))
            for j in range(n+1):
                a=(width-.25)*(j/n-.5)
                y=h.heights[1]
                p.slab((a,(t+y)/2,-.226),(.263 if j in (0,n) or not h.town else .132,t-y,.5),brick,'Kraft',shade)
                if j not in (0,n) and (h.key in ('D1','B1a','C1') or i%2==0 and h.town):
                    p.slab((a+.191,(t+y)/2,-.312),(.072,t-y,.449),WHITE if h.town else CLAY)
        p.local()
    if h.key=='Arena':
        peak=(0,t+3.842,0)
        for xx,zz,turn,width in sides(s):
            a=radians(turn)
            def eave(q):return xx*1.078+cos(a)*q*width*.541,t+.35+1.39*abs(q),zz*1.078-sin(a)*q*width*.541
            for k in range(-9,9):
                a0,b0=eave(k/9),eave((k+1)/9)
                p.panel([a0,b0,peak],(0,-.117,0),'e7e9df' if k%2 else 'b7d3cf','Origami',INK)
                p.beam(a0,peak,.082,WHITE)
                p.beam(a0,b0,.13,STEEL)
                p.panel([a0,b0,(b0[0],t,b0[2]),(a0[0],t,a0[2])],(0,-.026,0),'69878d','Window',INK)
        p.slab((0,t+3.873,0),(2.13,.49,2.13),STEEL,'Book',EDGE)
        p.slab((0,t+4.151,0),(2.75,.105,2.75),WHITE)
        h.book.block((0,t,0),h.w,h.d,3.98,parent=p)
    elif h.terrace:
        for side in (-1,1):
            rail(h.book,p,(-x+.18,side*(z-.18)),(x-.18,side*(z-.18)),h.ink,t)
            rail(h.book,p,(side*(x-.18),-z+.18),(side*(x-.18),z-.18),h.ink,t)
        p.slab((h.sx,t+2.653,h.sz+2.03),(4.18,.187,5.82),WHITE,'Book',STEEL)
        h.book.block((h.sx,t+2.556,h.sz+2.03),4.18,5.82,.187,parent=p)
        for side in (-1,1):
            for v in (0,4.65):
                p.slab((h.sx+side*1.73,t+1.31,h.sz+v),(.114,2.63,.117),STEEL)
                h.book.block((h.sx+side*1.73,t,h.sz+v),.119,.118,2.6,parent=p)
    elif h.key in ('Forum','Cafe','Health','Cheng','De') or s.form=='dining':
        hip(p,0,0,h.w+.94,h.d+.88,t+.217,1.18,'855048' if h.town else JADE)
    else:
        service_deck(p,0,0,h.w+.52,h.d+.54,t,brick,3 if x<9 else 5)
    code=h.key
    if len(code)<=3 and code[0] in 'ABCDEF' and code[1].isdigit():
        end=-1 if h.town else 1
        u=end*(x-1.256)
        p.slab((u,t-1.283,-z-.51),(2.517,2.473,.248),h.ink if h.town else shade,'Kraft',DARK)
        if len(code)==2 and code[0] in 'BCDF' and code[1] in '123':identifier(p,code,u,t-1.77,-z-.692,1.078)
        else:h.label(p,code,u,t-1.25,-z-.683,1.071)
        p.slab((u,t-2.247,-z-.674),(1.826,.045,.061),GOLD,'Gold')
    if not h.town and h.key in ('Cheng','De','D1','C1','C3'):
        screen(p,-x+1.314,-z-.671,2.55,h.heights[1]+.13,t-h.heights[1]-.28,brick)


def envelope(h,brick):
    if h.key=='Renhou': brick='858b83'
    p=h.book.part('Upper_'+h.key,parent=h.root)
    street_floor(h,h.root,brick)
    upper_walls(h,p,brick)
    # A roof is one independent collision lid, leaving every room below open.
    if not h.terrace:
        if h.key in ('Stacks','Library','Create','Renhou'):roof_light(p,h,brick)
        elif h.key in ('Music','D3','F3','Arena'):
            p.slab((0,h.top+.076,0),(h.w+.139,.152,h.d+.139),'718387','Kraft',EDGE,CREAM)
        h.book.block((0,h.top,0),h.w,h.d,.318,parent=p)
    fn={'Library':moon_library,'Stacks':terracotta_library,'D3':red_court,'F3':red_court,
        'Renhou':ancestral_house,'Music':music_shell,'Core':lake_core,'Create':white_studios}.get(h.key)
    if fn:fn(h,p)
    else:ordinary(h,p,brick)
    h.circulation()
