"""Folded lakeshore, limestone bridges, heart garden and the west courts at Sanshui."""
from math import cos, sin, tau
from random import Random

from campus_plan import Plan, box_at, merge
from campus_ground import substrate
from campus_grove import dress
from gdufe_streets import streets
from campus_border import hem
from campus_sport import field, courts as ball_courts
from craft import Book, CREAM, CORE, GOLD, KRAFT, NAVY, Vector, tint
from garden import blossom


def spans(book, plan):
    # A low arched stone span on the teaching side, a flat pier deck at the east gate.
    for i, b in enumerate(plan.bridges):
        w, d = b['width'], b['depth']
        p = book.part('StreamBridge_'+str(i), (b['x'], 0, b['z']))
        n = int(w*2)
        def height(j):
            return .134 if i else .134+.86*(1-(2*j/n-1)**2)
        for j in range(n):
            x, y = (j+.5)*w/n-w/2, height(j+.5)
            p.slab((x,y-.076,0), (w/n-.004,.152,d), ('eadfbe','f2e5cc')[j%2], 'Kraft', CORE)
            book.block((x,0,0),w/n,d,y,role='Deck',parent=p)
            for side in (-1,1):
                z = side*(d/2-.1)
                p.slab((x,y+.08,z),(.5,.16,.22),'bd9775',edge=CORE)
                p.slab((x,y+.48,z),(.116,.68,.11),'fcf2d6')
                book.block((x,y,z),.5,.21,1.03,role='Rail',parent=p)
                for h,t in ((.83,.074),(.96,.13)):
                    p.beam((x-.25,height(j)+h,z),(x+.25,height(j+1)+h,z),t,'ebd2a2',depth=t)
                if j%4==0:
                    p.slab((x,y+.579,z),(.21,1.158,.22),'fdf1d3',edge=CORE)
                    p.disc((x,y+1.19,z),.17,.076,'d6b076','Kraft',8)
                    p.rod((x,y+1.23,z),(x,y+1.37,z),.14,'ffe2a7','Lamplight',6,.04)
                if i and j%8==5:
                    p.rod((x,-.38,z*.76),(x,y-.102,z*.76),.18,'958370',n=7)
        if not i:
            for side in (-1,1):
                for j in range(32):
                    x0, x1 = j*w/32-w/2, (j+1)*w/32-w/2
                    def soffit(x):
                        return max(-.31,.69-.015*x*x)
                    p.cut([(x0,soffit(x0)),(x1,soffit(x1)),(x1,height((j+1)*n/32)-.09),
                           (x0,height(j*n/32)-.09)],side*2.81-.08,.16,'c7a583','Kraft',CREAM)


def fig(p, index):
    # Two creased leaves per fan, with a ragged skirt of banyan roots.
    colors = ('3e8066','468c65','4e9564','649959','719948','3a7663')
    h = 3.4+.43*(index%4)
    p.rod((0,0,0),(0,h,0),.229,'795640','Kraft',7,.09)
    for i in range(6):
        a = tau*i/6
        x,z = cos(a),sin(a)
        y = h+.41*(i%2)
        p.rod((0,1.93,0),(1.46*x,y,1.46*z),.1,KRAFT,n=5,top=.043)
        dye = colors[(i//2+index)%6]
        for k in range(7):
            u,v = cos(k*tau/7),sin(k*tau/7)
            p.blade((1.22*x,y+.88,1.22*z),(1.22*x+1.31*u,y-.52,1.22*z+1.31*v),
                    (.65*v,0,-.65*u),(.27*u,.32,.27*v),dye,'Leaf')
        if i%2:
            for r in (1,1.12):
                p.rod((x*r,y-.2,z*r),(x*r,y-1.24-.06*i,z*r),.019,'966c49',n=4,top=.008)
    for i in range(9):
        x,z = cos(tau*i/9),sin(tau*i/9)
        p.blade((0,h+2,0),(1.77*x,h+.39,1.77*z),(.71*z,0,-.71*x),(.18*x,.27,.18*z),
                tint(colors[index%6],.16),'Leaf')


def palms(book, reserve):
    # Leave clear crossings to Houde, the southern lakeside walk and the
    # north path. The tree wells stop outside each path's full paved width.
    for side, row in ((-1,(162,158,144.2,140.5,136.4,126.9,123,119)),
                      (1,(162,158,146,142,137,128.3,123.7,119))):
        for j,x in enumerate(row):
            z=side*(4.35 if j<3 else 5.6)
            h=1.23 if j<3 else 3.76
            p=book.part(f'Palm_{j}_{side}',(x,0,z))
            p.disc((0,.101,0),1.17,.172,'d49f69','Kraft',10)
            p.disc((0,.198,0),1.1,.04,'89a84e','Leaf',10)
            for k in range(10):
                y=.21+k*(h-.21)/10
                p.rod((0,y,0),(0,y+(h-.21)/10,0),.19,'93633b','Kraft',7,.135)
            for k in range(18):
                a = k*tau/9+(k//9)*.36
                u,v=cos(a),sin(a)
                r=1.42 if k<9 else .93
                p.blade((0,h,0),(r*u,h+(-.49 if k<9 else .52),r*v),(-.254*v,0,.254*u),
                        (0,.78,0),'38754d' if k<9 else '75a043','Leaf',True)
            book.block((0,0,0),.42,.42,h,role='Trunk',parent=p)
            book.block((0,0,0),2.19,2.19,.218,role='Deck',parent=p)
            reserve.append(box_at(x,z,3.7,3.7,0))


def waterfront(book,plan):
    # Board ends and collision volumes share the same cut over the south bank.
    lib=plan.sites['Library']
    p=book.part('Read_Lakeside',(lib.x,0,lib.z))
    for x,z,w,d in ((0,-11.79,56,4.58),(-26,1,4,21),(26,1,4,21)):
        p.slab((x,.05,z),(w,.18,d),'f4dfba','Kraft','987357')
        book.block((x,0,z),w,d,.14,role='Deck',parent=p)
        count=round(max(w,d)/1.15)
        for j in range(1,count):
            u=j/count-.5
            at=(x+u*w,.142,z) if w>d else (x,.142,z+u*d)
            p.slab(at,(.023,.004,d) if w>d else (w,.004,.023),'cbb38d')
    for j in range(-11,12):
        x=j*2.48
        p.rod((x,-.35,-13.84),(x,0,-13.84),.14,'64584d',n=7)
        p.rod((x,.14,-13.84),(x,.85,-13.84),.052,'635448',n=7)
        p.disc((x,.86,-13.84),.092,.053,CREAM,n=7)
    for y in (.39,.66,.83):
        p.beam((-27.5,y,-13.84),(27.5,y,-13.84),.046,'846043')
    book.block((0,.14,-13.84),55,.15,.76,role='Rail',parent=p)
    for side in (-1,1):
        x=27.84*side
        p.beam((x,.82,-13.88),(x,.82,4.76),.07,'846043')
        book.block((x,.14,-4.56),.16,18.64,.74,role='Rail',parent=p)
        for j in range(10):
            z=-13.76+j*2.04
            p.rod((x,-.36,z),(x,.85,z),.083,'846043',n=6)
    p.slab((0,.053,12.03),(48,.052,5.05),'ecdbbb','Kraft',CORE)
    for j in range(31):
        p.slab(((j-15)*1.54,.082,12.03),(.029,.005,5.04),'ceaa82')
    for j in range(3):
        p.ring((-5,.044+j*.002,24),3.6+.47*j,.084,.007,'fff3d5',n=48)
    return box_at(lib.x,lib.z,58,32,0)


def banks(book, plan):
    reserve=[plan.sites[key].outline for key in ('Heart','Plaza','Lawn','Cycas','Pier')]
    reserve.extend([box_at(49,-10,46,10,0),box_at(157,0,35,45,0),box_at(126,62,42,38,0),waterfront(book,plan)])
    palms(book,reserve)
    forecourt=book.part('Read_Entry')
    forecourt.flat([(149,-19),(157,-19),(167,-13),(171,-8),(171,9),(166,14),(149,15)],
                   .047,.019,'e5d2af','Kraft',CREAM)
    for j in range(9):
        forecourt.slab((150+2.26*j,.051,0),(.033,.006,19),'c6a67c')
    for side in (-1,1):
        forecourt.slab((160,.055,side*2.85),(20,.006,.093),'fdf2cf')
        for j in range(11):
            forecourt.slab((156.3,.057,side*(j*.51+.25)),(.71,.007,.236),CREAM)
    p=book.part('Read_Heart',(-55,0,0))
    for j in range(84):
        a=tau*j/84
        x,z=7*sin(a)**3,.41*(13*cos(a)-5*cos(2*a)-2*cos(3*a)-cos(4*a))
        if abs(z)<2.71 or abs(x-5)<2.3 and z>0 or abs(x)<1.74 and z<0:
            continue
        p.disc((x,.109,z),.408,.14,'588552','Leaf',7)
        blossom(p,Vector((x,.241,z)),.233,('fe7668','f14758','fff4e5')[j%3],6,2,seed=j)
    p=book.part('Read_Lawn',(69,0,0))
    for side in (-1,1):
        p.slab((0,.048,side*5.2),(14,.027,4.87),'85b958','Leaf',CORE)
        for i in range(8):
            p.slab(((i-3.5)*1.65,.067,side*7.26),(1.61,.042,.38),'f8e5cb',edge=CORE)
    pier=plan.sites['Pier']
    p=book.part('PaperLanding',(pier.x,0,pier.z),(0,-42,0))
    for i in range(9):
        p.slab((0,.071,(i-4)*.35),(5,.112,.34),('bd7746','e3a05f')[i%2],'Kraft',CORE)
    book.block((0,0,0),5,3.15,.127,role='Deck',parent=p)
    for side in (-1,1):
        x=side*2.32
        p.rod((x,0,1.27),(x,.69,1.27),.109,KRAFT,n=8)
        p.disc((x,.69,1.27),.15,.084,GOLD,n=8)
        book.block((x,0,1.27),.31,.31,.75,parent=p)
    # The small pond is kept clear of skiffs.
    p=book.part('Read_Lotus')
    rng=Random(2004)
    for j in range(33):
        x,z=rng.uniform(-38,-24),rng.uniform(68,74)
        p.disc((x,.012+.001*j,z),.51,.041,'59995e','Leaf',9)
        if j%3: continue
        p.rod((x,0,z),(x,.43,z),.018,'699052',n=5)
        for k in range(9):
            u,v=cos(tau*k/9),sin(tau*k/9)
            p.blade((x,.39,z),(x+.34*u,.72+.12*(k%2),z+.34*v),(.139*v,0,-.139*u),
                    (.06*u,-.11,.06*v),'f78694' if k%2 else 'ffcede')
        p.disc((x,.55,z),.13,.09,GOLD,n=7)
    return merge(reserve)


def courts(book,plan):
    v=plan.sites['Volley']
    p=book.part(v.id,(v.x,0,v.z))
    p.slab((0,.047,0),(v.w,.038,v.d),'469e9b','Kraft',CORE)
    p.slab((0,.069,0),(9,.014,18),'e59861',edge=CREAM)
    for side in (-1,1):
        for z in (3,9):
            p.slab((0,.082,side*z),(9.08,.01,.07),CREAM)
        p.slab((4.5*side,.085,0),(.07,.01,18),CREAM)
        p.rod((5*side,0,0),(5*side,2.57,0),.062,NAVY,n=6)
    for j in range(9):
        p.beam((-5,1.54+.12*j,0),(5,1.54+.12*j,0),.014 if j<8 else .057,CREAM)
    for j in range(43):
        p.beam(((j-21)*.22,1.54,0),((j-21)*.22,2.5,0),.011,NAVY)
    book.block((0,0,0),10.16,.13,2.58,role='Rail',parent=p)
    book.block((0,0,0),17,22,.076,role='Deck',parent=p)
    s=plan.sites['LitCourt']
    for side in (-1,1):
        for end in (-1,1):
            p=book.part(f'Post_Court{side}_{end}',(s.x+side*7.84,0,s.z+end*9.81),(0,side*90,0))
            p.rod((0,0,0),(0,7,0),.127,NAVY,n=7,top=.073)
            p.slab((0,6.89,0),(1.49,.86,.14),NAVY,edge=CORE)
            for i in range(4):
                p.slab(((i%2-.5)*.71,6.89+(i//2-.5)*.411,-.092),(.61,.32,.07),'fff7cc','Lamplight')
            book.block((0,0,0),.26,.26,7,parent=p)


def make():
    plan=Plan('GdufeFs')
    book=Book(plan.name+'Gardens')
    substrate(book,plan)
    spans(book,plan)
    for s in plan.sites.values():
        if s.form in ('field','court') and s.id!='Volley':
            draw=field if s.form=='field' else ball_courts
            draw(book,book.part(s.id,(s.x,0,s.z),(0,s.angle,0)),s)
    courts(book,plan)
    hem(book,plan)
    layout=streets(book,plan,banks(book,plan))
    dress(book,plan,layout,tree=fig,spacing=17,scatter=442,flowers=370)
    book.part('DistantFold').slab((0,-1.55,0),(449,.56,402),'a7c8a9','Torn',CORE)
    book.save()
