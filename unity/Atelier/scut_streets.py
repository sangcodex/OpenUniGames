"""A pedestrian-scale layer between the original road cuts and the planting.
Use the same road and doorway clearances as the in-game walking audit.
"""
from math import cos,sin,tau,pi,ceil,atan2,degrees,radians,hypot
from random import Random
from collections import Counter
import shapely as sh
from campus_plan import box_at,merge,GROUND
from craft import CREAM,CUT,GOLD,CORE,NAVY,RED,TEAL,INK as BLACK,Y,tint
from scut_levels import Guide,INK,STEEL,OAK,EDGE,CLAY
import scut_notices as notice
import scut_traffic as traffic

PALE,STONE='fff1cf','dad0bc'


def fountain(book,plan):
    s=plan.sites['Plaza'];p=book.part('WenyaFountain',(s.x,.069,s.z))
    p.disc((0,.107,0),4.08,.111,'ccac7f','Torn',64)
    p.disc((0,.369,0),3.86,.262,'578a85','Book',64)
    p.ring((0,.461,0),3.959,.401,.145,STONE,'Kraft',64,edge=EDGE)
    p.ring((0,.476,0),3.911,.053,.021,CREAM,n=64)
    p.disc((0,.409,0),3.583,.029,'4ab7bf','Ripple',64)
    for ring in (1.263,1.681,2.776,3.28):
        p.ring((0,.417,0),ring,.033,.008,'a8e1d4','Cellophane',56)
    for i in range(32):
        a=i*tau/32
        p.beam((3.565*cos(a),.47,3.565*sin(a)),(3.964*cos(a),.468,3.964*sin(a)),.027,EDGE,normal=Y)
        p.disc((3.342*cos(a),.438,3.342*sin(a)),.087,.017,'ffe397','Lamplight',9)
    p.disc((0,.551,0),1.005,.163,STEEL,'Book',24)
    p.rod((0,.531,0),(0,1.117,0),.584,STONE,'Kraft',12,.356)
    p.rod((0,1.009,0),(0,1.414,0),.291,'d59849','Gold',12,.833)
    p.disc((0,1.441,0),.813,.027,'69ced3','Ripple',24)
    spray=book.part('WenyaSpray',parent=p)
    for i in range(16):
        a=tau*i/16
        def jet(t):
            r=2.951-1.513*t
            return (r*cos(a),.433+(1.368+.489*(i%2))*4*t*(1-t),r*sin(a))
        for j in range(12):
            spray.rod(jet(j/12),jet((j+1)/12),.038 if j<6 else .025,'b4e8e1','Cellophane',5)
        q=jet(1)
        spray.ring(q,.199,.037,.013,'dbf2e7','Book',12)
        for j in range(3):
            u,v,w=jet(.683+.076*j)
            spray.disc((u+.08*cos(a),v-.041*j,w+.079*sin(a)),.044,.067,'eefbf3','Book',6)
        if i%2==0:
            for j in range(6):
                t=j/6;v=(j+1)/6
                spray.rod((t*.427*cos(a),1.441+t*1.273,t*.427*sin(a)),
                          (v*.427*cos(a),1.441+v*1.273,v*.427*sin(a)),.041,'8ddcdb','Cellophane',6)
    for i in range(24):
        a=tau*i/24;x,z=cos(a),sin(a)
        p.local((5.335*x,0,5.335*z),(0,-degrees(a),0))
        p.slab((0,.004,0),(.76,.012,.136),'b9724e')
        p.slab((.046,.011,0),(.413,.013,.048),GOLD,'Gold')
    p.local()
    # Tangential sections follow the circular rim. The central island cannot
    # accidentally be walked through from an oblique angle.
    for i in range(12):
        a=tau*i/12
        book.block((2.763*cos(a),0,2.763*sin(a)),2.361,2.073,.486,-i*30,'Rail',p)
    book.block((0,0,0),3.352,3.352,2.79,parent=p)


def drains(p):
    p.slab((0,.011,0),(.387,.019,.774),'4c5b5c','Book',INK)
    for k in range(9):p.slab((0,.027,(k-4)*.076),(.353,.015,.028),'a8b2a1')
    for sign in (-1,1):p.slab((sign*.161,.026,0),(.037,.017,.744),'a8b2a1')


def kerb(p):
    for j in range(4):
        p.slab((0,.041,(j-1.5)*.675),(.186,.082,.664),('dac9ac','c4bdab','e7d5b6','cec7ac')[j],'Kraft','a8a190')


def strip(p):
    p.slab((0,.007,0),(.302,.014,2.338),'dbab50','Book','a47743')
    for k in range(6):
        for j in (-1,0,1):p.slab((j*.084,.019,(k-2.5)*.39),(.034,.011,.302),'f5ce6e')


def arrow(p):
    p.flat([(-.079,-.853),(.079,-.853),(.079,.176),(.296,.176),(0,.83),(-.296,.176),(-.079,.176)],.028,.009,PALE)


def crossing(p,w):
    n=round(w/.546)
    for i in range(n):p.slab(((i-(n-1)/2)*w/n,.027,0),(.288,.012,1.911),PALE)
    for sign in (-1,1):
        p.slab((0,.026,sign*1.14),(w-.148,.013,.077),PALE)
        p.slab((sign*(w/2-.237),.031,0),(.431,.013,2.078),'dbab50')
        for j in range(8):
            for k in (-1,0,1):
                p.disc((sign*(w/2-.237)+k*.116,.046,(j-3.5)*.242),.039,.014,'f5ce6e','Book',6)


def paving(guide,plan):
    towns=guide.town
    book=guide.book
    border=plan.land.buffer(-.17)-merge([plan.sport,plan.beds,plan.guards,plan.banks])
    sh.prepare(border)
    parents={};joints=book.part('PavingJoints')
    for idx,(way,width,kind) in enumerate(zip(plan.sidewalks,plan.widths,plan.kinds)):
        if way.length<5:continue
        if kind=='street':key='street'
        elif kind=='lane':key='lane'
        else:key='path'
        if key not in parents:parents[key]=book.part('WalkEdge_'+key)
        holder=parents[key]
        step=2.7 if kind!='path' else 2.04
        others=merge([l.buffer(w/2+.079,quad_segs=2) for i,(l,w) in enumerate(zip(plan.sidewalks,plan.widths))
                      if i!=idx and l.distance(way)<width+w and l.length>1])
        for k in range(int((way.length-.51)/step)):
            s=(k+.5)*step
            a,b=way.interpolate(s-step*.499),way.interpolate(s+step*.499)
            if a.distance(b)<step*.984:continue
            mx,mz=(a.x+b.x)/2,(a.y+b.y)/2
            phi=atan2(b.x-a.x,b.y-a.y);yaw=degrees(phi)
            if not sh.contains_xy(border,mx,mz):continue
            if others.distance(sh.Point(mx,mz))<.51:continue
            joints.local((mx,GROUND,mz),(0,yaw,0))
            if kind!='street' and not (not towns and idx==1):
                joints.slab((0,.007,0),(width-.11,.009,.027),'bc9773' if kind=='lane' else 'd0b28c','Book',EDGE)
                for side in (-1,1):
                    joints.slab((side*(width/2-.17),.009,0),(.069,.01,step-.019),'c8a881','Kraft',EDGE)
                if k%2==0:
                    for sign in (-1,1):joints.slab((sign*.493,.008,step*.25),(.017,.009,step*.49),'d9b38b')
            if kind=='path':continue
            for sign in (-1,1):
                def place(name,shift,fn,angle=0):
                    x=mx+sign*shift*cos(phi);z=mz-sign*shift*sin(phi)
                    if not sh.contains_xy(border,x,z) or others.distance(sh.Point(x,z))<1.121:return
                    guide.linked(holder,('road',name),(x,GROUND,z),yaw+angle,fn)
                if k%4==0 and sign==1:place('drain',width/2-.336,drains)
                if not plan.pavement.contains(sh.Point(mx+sign*(width/2+.165)*cos(phi),mz-sign*(width/2+.165)*sin(phi))):
                    place('kerb',width/2+.004,kerb)
                if kind=='lane' and sign<0:place('tactile',width/2-.487,strip)
                if kind=='street' and k%12==(0 if sign<0 else 6):place('arrow',width*.231,arrow,180 if sign<0 else 0)
            if kind=='lane' and width>=4 and k%10==2 and idx!=1:place('arrow',width*.17,arrow)
    joints.local()
    stripes=[(-57,36,0,5.771),(-58,-23,0,5.761),(-57,59.8,0,5.722),(14,9.7,0,3.26),(45,16,0,3.32),
             (45.24,-58.128,-60,5.621),(76.593,-76.221,-60,5.644),(22,130,0,3.2),(-17,30,0,3.22)] if towns else [
             (-8,-125,90,5.063),(8,-125,90,5.063),(-17,-125,90,4.969),(23,-125,90,4.981),(-17,-59,90,3.918),
             (-24,73,90,3.767),(-46,43,90,3.452),(23,-86,90,3.622),(0,69.4,0,5.087),(56,22,90,3.887),(-35,22,90,3.839),
             (0,105,0,4.879),(-70,-73,0,3.349)]
    for i,(x,z,yaw,width) in enumerate(stripes):
        p=book.part('Crosswalk_'+str(i),(x,GROUND,z),(0,yaw,0));crossing(p,width)
    for s in plan.sites.values():
        if not s.room:continue
        x,z=s.world(0,-s.d/2-1.271)
        p=book.part('DoorApron_'+s.id,(x,.034,z),(0,s.angle,0))
        for i in range(6):
            for j in range(3):
                p.slab(((i-2.5)*.452,.009,(j-1)*.617),(.441,.017,.606),('d4b998','e2cba6','c9b79d','dfc8a5')[(i*7+j)%4],'Kraft',EDGE)
        for j in range(2):p.slab((0,.021,-.859+j*.111),(2.646,.012,.041),STEEL)
    print('Scored routes',plan.name,len(plan.sidewalks),len(stripes),flush=True)



class Street:
    def __init__(self,book,plan,reserve):
        self.g=Guide(book,plan.name);self.town=self.g.town
        self.b,self.plan=book,plan
        # Derive all protected footprints from the authored landscape, including
        # the pergolas and planters which share the original reservation area.
        def world(p):
            mat=p.matrix
            while p.parent:
                p=p.parent;mat=p.matrix @ mat
            return mat
        volumes=[]
        for part in book.parts:
            if part.role in ('','Deck','Ramp','Threshold'):continue
            m=world(part);a,b,c,_=part.extents
            if m.translation.y>2.41:continue
            volumes.append(box_at(m.translation.x,m.translation.z,a,c,degrees(atan2(m[0][2],m[0][0]))))
        self.original=reserve
        portal=[sh.LineString([s.world(0,-s.d/2+.25),s.world(0,-s.d/2-4.16)]).buffer(1.34) for s in plan.sites.values() if s.room]
        if self.town:
            portal.extend([sh.Point(21,-44).buffer(4.77),box_at(97,-88,21.81,5.12,-60),box_at(1,-30,33.6,14.07,-60)])
        else:portal.extend([box_at(0,-119.34,30,6.687,0),box_at(0,-42,30.561,26.366,0)])
        walkways=merge([line.buffer(.857,cap_style=1,quad_segs=3)for line in plan.sidewalks])
        self.solid=merge([plan.beds.buffer(.588),plan.sport.buffer(.56),plan.guards.buffer(.08),plan.banks,plan.signs,plan.entry.buffer(2.62),
                          merge(volumes).buffer(.27),merge(portal),walkways])
        self.spare=plan.land.buffer(-.47)-self.solid
        sh.prepare(self.spare)
        self.placed=[];self.count=Counter()
        self.holders={}

    def can(self,x,z,w,d,yaw,margin=.263):
        rect=box_at(x,z,w,d,yaw)
        if not self.spare.contains(rect):return False
        return not any(rect.distance(v)<margin for v in self.placed)

    def prop(self,kind,x,z,w,d,yaw):
        self.placed.append(box_at(x,z,w,d,yaw))
        self.count[kind]+=1
        return self.b.part('Street_'+kind+str(self.count[kind]),(x,GROUND,z),(0,yaw,0))

    def near(self,site,w,d,front=True,clear=0,spread=1):
        s=self.plan.sites[site];x,z=s.front
        # Face the approaching walker. Search the same side of the path first.
        options=[]
        variants=[s.angle,s.angle-35,s.angle+35,s.angle-90,s.angle+90,0,90,-90,180]
        for dist in [2.371,3.06,3.902,4.84,5.866,7.261,8.741,10.958,12.382]:
            for step in range(24):
                rad=radians(s.angle)+tau*step/24
                u=x+sin(rad)*dist;v=z+cos(rad)*dist
                yaw=degrees(rad)
                if s.room and sin(rad-radians(s.angle))**2<.287:continue
                if not self.can(u,v,w,d,yaw):continue
                a,b=u-1.38*sin(rad),v-1.38*cos(rad)
                if front and not self.spare_for_feet(a,b):continue
                road=self.plan.pavement.distance(sh.Point(u,v))
                if road<clear:continue
                score=abs(road-.66)+.167*dist+.103*abs(90-abs((yaw-s.angle+180)%360-180))/90
                if (step>=12)!=bool(spread):score+=.54
                if abs(yaw-s.angle)>263:score-=.09
                options.append((score,u,v,yaw))
            if dist>4.83 and options:break
        if not options:return None
        return min(options)[1:]

    def spare_for_feet(self,x,z):
        p=sh.Point(x,z)
        if self.plan.beds.distance(p)<.68 or self.plan.sport.distance(p)<.62 or self.plan.banks.distance(p)<.53 or not self.plan.land.contains(p):return False
        return not any(p.distance(v)<.71 for v in self.placed)

    def vehicle(self,kind,idx,x,z,yaw):
        isbus=kind=='Bus';cart=kind=='Cart'
        w,d=(8.283,3.001) if isbus else (3.73,2.19) if cart else (5.186,2.541)
        if not self.can(x,z,w,d,yaw,.161):return False
        p=self.prop(kind,x,z,w,d,yaw)
        traffic.bay(p,w,d)
        if isbus:
            bus=self.g.linked(p,('bus',idx%2),(0,.044,0),0,lambda q:traffic.shuttle(q,idx))
            for sign in (-1,1):self.g.label(bus,'华南理工大学  ·  校园巴士',-.13,1.174,sign*1.216,.203,CREAM,0 if sign<0 else 180)
            self.g.label(bus,'校内环线',3.769,2.377,0,.213,'ffce71',-90)
            self.b.block((0,.015,0),7.415,2.437,3.224,parent=p)
        elif cart:
            cart=self.g.linked(p,'cart',(0,.044,0),0,traffic.cart)
            for side in (-1,1):self.g.label(cart,'校园配送',-.677,.817,side*.688,.177,CREAM,0 if side<0 else 180)
            self.b.block((0,.015,0),2.929,1.48,1.971,parent=p)
        else:
            car=self.g.linked(p,('car',idx%5),(0,.044,0),0,lambda q:traffic.car(q,idx))
            self.b.block((0,.013,0),4.434,1.921,1.564,parent=p)
        return True

    def parked(self):
        plan=self.plan
        if not self.town:
            # Park opposite the D5 shelter, in the strip between the paired
            # lanes. The path to the poster and the path across the road stay open.
            for x in (-26.4,-25.2,-23.5,-22.1,-20.5,-17.8,-15.6):
                if self.vehicle('Bus',0,x,75.99,180):
                    print('D5 bus bay',x,75.99,flush=True)
                    break
            else:raise ValueError('D5 bus bay no longer fits between the two lanes')
        # Set out pairs of recessed parallel spaces beside the major roads.
        entries=([(15,49,1,'Car'),(15,105,1,'Bus'),(15,78,1,'Car'),(0,31,-1,'Cart'),(0,49,1,'Car'),
                  (0,18,1,'Car'),(1,78,1,'Car'),(3,36,-1,'Cart'),(5,23,1,'Car'),(4,115,-1,'Car'),
                  (4,54,-1,'Cart'),(3,83,1,'Car'),(5,62,-1,'Car'),(2,35,1,'Cart'),(15,15,-1,'Car')]
                 if self.town else [(0,123,1,'Car'),(0,163,-1,'Bus'),(0,61,1,'Car'),(0,184,1,'Car'),(0,281,1,'Car'),
                  (0,396,-1,'Car'),(46,8,1,'Cart'),(9,29,-1,'Car'),(5,42,1,'Car'),(6,41,1,'Car'),
                  (6,81,1,'Cart'),(45,43,1,'Cart'),(43,48,-1,'Car'),(44,81,-1,'Car'),(60,31,1,'Cart'),
                  (47,91,-1,'Car'),(7,128,-1,'Car'),(0,436,1,'Bus')])
        for idx,(n,distance,side,kind) in enumerate(entries):
            l=plan.sidewalks[n];width=plan.widths[n];found=False
            for offset in (0,3,-3,6,-6,9,-9,11,-11):
                v=distance+offset
                if v<3 or v>l.length-3:continue
                a=l.interpolate(v-2.9);b=l.interpolate(v+2.9)
                if a.distance(b)<5.771:continue
                t=atan2(b.y-a.y,b.x-a.x)
                shift=width/2+(1.57 if kind=='Bus' else 1.365 if kind=='Car' else 1.133)
                for sign in (side,-side):
                    x=(a.x+b.x)/2-sin(t)*sign*shift;z=(a.y+b.y)/2+cos(t)*sign*shift
                    if sh.Point(x,z).distance(plan.pavement)<.481:continue
                    if not self.vehicle(kind,idx,x,z,-degrees(t)+(180 if sign>0 else 0)):continue
                    if kind=='Car' and idx%3!=0:
                        self.vehicle(kind,idx+2,x+5.797*cos(t),z+5.797*sin(t),-degrees(t)+(180 if sign>0 else 0))
                    found=True;break
                if found:break
        # Bike racks and lockers follow the academic and residential entrances.
        for idx,key in enumerate(('B1','B2','B5','A1','A3','B9','A5','Meal1','Meal2','GradYard','C7','Center','Music','Arena','E1') if self.town else
                                 ('F3','Stacks','B1c','D3','D1','A5','Health','F5c','Arena','NorthYard','Create','D5Dining')):
            q=self.near(key,4.72,2.22,False,.503,idx%2)
            if not q:continue
            x,z,yaw=q
            p=self.prop('Rack',x,z,4.722,2.224,yaw)
            traffic.bicycles(self.g,p,idx)
            self.b.block((0,.006,0),4.535,2.012,1.236,parent=p)
        for k in (('Meal1','C7','GradYard','Center') if self.town else ('Cheng','F5c','D5Dining')):
            q=self.near(k,3.912,1.311,True,.31,0)
            if q:
                x,z,yaw=q;p=self.prop('Locker',x,z,3.912,1.311,yaw)
                notice.locker(p);self.b.block((0,0,0),3.641,.927,2.23,parent=p)
                self.g.label(p,'校园驿站   /   自助取件',0,1.912,-.539,.194)

    def direction(self,key,targets):
        q=self.near(key,2.157,.62,True,.123)
        if not q:return
        x,z,yaw=q;p=self.prop('Guide',x,z,2.157,.62,yaw)
        arrows=[]
        self.b.block((0,.009,0),.551,.491,3.148,parent=p)
        self.b.block((0,1.517,0),2.041,.213,1.448,parent=p)
        # Match arrows to the real direction of each destination. The back
        # face is printed separately, with left and right reversed.
        v=radians(yaw)
        for i,k in enumerate(targets):
            s=self.plan.sites[k];dx,dz=s.front[0]-x,s.front[1]-z
            dx,dz=dx*cos(v)-dz*sin(v),dx*sin(v)+dz*cos(v)
            icon=('↑' if dz>0 else '↓') if abs(dz)>abs(dx)*1.33 else '←' if dx<0 else '→'
            arrows.append(icon)
            label=s.caption or s.title
            if '·' in label:label=label.split('·')[-1].strip()
            short={'广州国际校区图书馆':'E3 图书馆','大学城校区图书馆':'图书馆','师生服务中心':'智核','学生社区服务中心':'社区中心','吴贤铭智能工程学院':'D1','研究生宿舍二期':'研究生宿舍'}
            label=short.get(label,label)
            for side in (-1,1):
                arrow=icon if side<0 else {'←':'→','→':'←','↓':'↑','↑':'↓'}[icon]
                self.g.label(p,arrow+' '+label,0,2.702-.469*i,-.174 if side<0 else .106,min(.213,1.398/(len(label)+2)),CREAM,0 if side<0 else 180)
        notice.blades(p,'284d66' if self.town else '934331',arrows)

    def notices(self):
        dest=({'SouthPlaza':('Music','Library','B1'),'Arbor':('Library','B5','B8'),'Plaza':('Library','Forum','Moon'),
               'Boxue':('A2','Bridge','A4'),'A1':('Library','A3','Forum'),'Bridge':('A2','B10','Bank'),'Qin':('Pavilion','Renhou','E1'),
               'Center':('Meal2','Pavilion','Arena'),'EastOne':('Meal1','Crossing','C7'),'Crossing':('Meal1','Arena','Library'),
               'NorthGate':('E1','Qin','Center'),'WestGate':('Music','Library','Track'),'Shangxue':('Library','A1','EastGate')}
               if self.town else {'SouthGate':('D1','Stacks','Forum'),'Plaza':('D1','Stacks','F3'),'Spine':('C1','Stacks','F3'),
               'ReadingTerrace':('Core','AxisBridge','F3'),'Core':('Chime','CoreBridge','Stacks'),'D3':('C3','Core','Chime'),
               'Bank':('CoreBridge','AxisBridge','Lotus'),'EastYard':('Stacks','F3','Forum'),'Bus':('WestGate','Arena','NorthGate'),
               'NorthYard':('D5Dining','NorthGate','F5c'),'Cafe':('Cheng','Create','EastBridge'),'D5Dining':('Health','Bus','Create'),
               'Cheng':('CoreBridge','Cafe','Bus'),'SouthTrack':('B1a','C1','D3'),'NorthGate':('Arena','Track','Grove')})
        for key,targets in dest.items():self.direction(key,targets)
        for idx,s in enumerate(self.plan.sites.values()):
            if not s.room or idx%3:continue
            q=self.near(s.id,2.022,.966,False,.12,0)
            if not q:continue
            x,z,yaw=q;p=self.prop('Sort',x,z,2.022,.966,yaw)
            notice.litter(p)
            self.b.block((0,.016,0),1.933,.734,1.324,parent=p)
            for j,tag in enumerate(('可回收','厨余','其他')):self.g.label(p,tag,(j-1)*.576,.396,-.332,.116)
        if self.town:
            line=self.plan.sidewalks[0];n=6
        else:line=self.plan.sidewalks[1];n=4
        for i in range(n):
            dist=13.151+12.32*i if self.town else 11.53+i*12.28
            c=line.interpolate(dist);q=line.interpolate(dist+.5);a=atan2(q.x-c.x,q.y-c.y)
            for side in (-1,1):
                shift=(4.242 if self.town else 5.283)*side
                x=c.x+cos(a)*shift;z=c.y-sin(a)*shift
                yaw=degrees(a)
                if not self.can(x,z,1.881,.68,yaw):continue
                p=self.prop('Flag',x,z,1.881,.68,yaw)
                notice.banner(p,('be4f37','285d73','327662')[i%3],i)
                self.b.block((0,0,0),.772,.636,4.27,parent=p)
                self.g.label(p,('校园','艺术','创意','社团','读书','春日')[i],.486,3.051,-.089,.247)
                self.g.label(p,('开放日','展演','市集','招新','月','漫游')[i],.486,2.769,-.089,.207)
        for k in (('SouthGate','Library','Music','B1','A3','Center','Meal1','NorthGate') if self.town else ('SouthGate','Stacks','D3','Forum','Cheng','D1','NorthGate')):
            site=self.plan.sites[k]
            for side in (-1,1):
                for shift in (1.776,2.512,3.248):
                    x,z=site.world(side*shift,-site.d/2-1.483)
                    if self.can(x,z,.419,.442,0,.154):
                        p=self.prop('Post',x,z,.419,.442,0);notice.bollard(p)
                        self.b.block((0,0,0),.297,.297,.841,parent=p)

    def finish(self):
        self.g.write('Streets')
        print('STREET',self.plan.name,self.count,flush=True)
        return merge([self.original,merge(self.placed).buffer(.346)])


def street(book,plan,reserve):
    if plan.name=='ScutDxc':fountain(book,plan)
    st=Street(book,plan,reserve)
    paving(st.g,plan)
    from scut_activities import displays
    displays(st)
    st.parked()
    st.notices()
    return st.finish()
