"""Space planning for each storey. Keep circulation separate from furnishing.
All positions below are room-local and shared with navigation and labels.
"""
from math import ceil,cos,sin,radians,tau,pi
from types import SimpleNamespace
import shapely as sh
from campus_plan import box_at,merge
from campus_detail import canopy_tag
from campus_sport import basket
from campus_rooms import Room
from campus_life import service
from craft import CREAM,CUT,CORE,GOLD,RED,TEAL,NAVY,Y,tint
from scut_levels import HALF,RUN,RETURN,INK,STEEL,EDGE,OAK,CLAY
import scut_furniture as f


class Floor:
    def __init__(self,h,i):
        self.h,self.i,self.name,self.use=h,i,h.names[i],h.uses[i]
        self.key,self.x,self.z=h.key,h.x,h.z
        self.book,self.guide=h.book,h.guide
        self.dy=(h.heights[i+1] if i<len(h.heights)-1 else h.top)-h.heights[i]
        self.dye=[h.ink,'366e64','36587b','984535','527149'][i%5]
        self.seed=sum(map(ord,h.key))+i*11
        if i==0:
            self.room=Room(self.book,h.s,h.root)
            self.p=self.room.p;self.p.matrix.translation=(0,h.heights[i],0)
        else:self.p=self.book.part('Salon_'+h.key+'_'+str(i+1),(0,h.heights[i],0),parent=h.root)
        self.base=h.treads[i].buffer(-.135,join_style='mitre')-h.well.buffer(.115,join_style='mitre')
        self.taken=[]
        self.stage=None
        self.serial=0
        self.aisles=[]
        # One continuous entry spine and a transverse approach to BOTH flights.
        a,b=h.aims[2*i:2*i+2]
        first=h.xy(0,-.99);last=h.xy(0,0)
        self.aisles.append(sh.LineString([(0,-h.z),(a,b),(0,first[1]),first,last]).buffer(.732,cap_style=2,join_style=2))
        self.aisles.append(box_at(*h.xy(0,-.883),HALF*2+.14,1.81,h.a))
        self.aisles.append(sh.box(-.79,-h.z,.79,h.z-1.91))
        # In the libraries the floor directory and the activity route share
        # the gallery at the left of the atrium. Keep the full loop usable.
        for x,z,w,d in h.voids(i):
            rect=box_at(x,z,w,d,0)
            self.aisles.append(rect.buffer(1.36,join_style='mitre')-rect)
        if i==0 and h.key in ('Library','Stacks'):
            self.taken.append(box_at(-2.73,-h.z+2.73,1.84,1.21,0))
        if h.key=='Renhou':
            x,z,w,d=h.wells[0]
            for s in (-1,1):
                for t in (-1,1):self.taken.append(box_at(x+s*(w/2+.146),z+t*d/2,.231,.231,0))
        self.protected=merge(self.aisles)
        self.number=0
        self.contents=[]

    def valid(self,x,z,w,d,yaw=0,gap=.09,aisle=True):
        rect=box_at(x,z,w,d,yaw)
        if not self.base.contains(rect) or aisle and self.protected.intersects(rect):return False
        return not any(r.distance(rect)<gap+.001 for r in self.taken)

    def add(self,kind,x,z,w,d,height,build,yaw=0,role='Table',*,variant=0,gap=.09,aisle=True):
        if not self.valid(x,z,w,d,yaw,gap,aisle):return None
        self.taken.append(box_at(x,z,w,d,yaw))
        self.contents.append((kind,round(x,3),round(z,3),yaw))
        self.number+=1
        obj=self.guide.linked(self.p,(kind,variant),(x,0,z),yaw,build)
        self.book.block((0,0,0),w,d,height,role=role,parent=obj)
        return obj

    def sign(self,p,txt,u,y,v,size=.196,ink=CREAM,yaw=0):self.guide.label(p,txt,u,y,v,size,ink,yaw)

    def chair_pair(self,x,z,yaw=0,kind='desk'):
        idx=(self.seed+self.serial)%4;self.serial+=1
        def build(p):
            f.study_pair(p,kind,idx)
        # Depth is asymmetric. Shift the frame to centre the collision on both
        # the chair back and the desk, without padding the aisle in front.
        d=.292;a=radians(yaw)
        obj=self.add(kind,x,z,1.875,1.43,1.429 if kind in ('screen','lamp') else 1.03,build,yaw,variant=idx,gap=.185)
        if obj:
            obj.matrix.translation=(x+d*sin(a),0,z+d*cos(a))
            self.book.parts[-1].matrix.translation=(0,0,-d)
        return obj

    def shelf(self,x,z,yaw=0,low=False):
        idx=(self.seed+self.serial)%4;self.serial+=1
        return self.add('low' if low else 'shelf',x,z,2.279,.422,1.49 if low else 2.179,
                        lambda p:f.shelves(p,idx,3 if low else 5),yaw,'Wall',variant=idx,gap=.057)

    def work(self,x,z,yaw=0,kind='model'):
        idx=(self.seed+self.serial)%3;self.serial+=1
        return self.add(kind,x,z,2.29,.865,2.11 if kind in ('robot','boat') else 1.87,
                        lambda p:f.laboratory(p,kind,idx),yaw,variant=idx,gap=.296)

    def sofa(self,x,z,yaw=0):
        idx=(self.seed+self.serial)%3;self.serial+=1
        return self.add('sofa',x,z,2.011,.857,.986,lambda p:f.lounge(p,('527b6e','a4573d','4d718b')[idx]),yaw,'Seat',variant=idx)

    def round(self,x,z,food=False):
        idx=(self.seed+self.serial)%4;self.serial+=1
        return self.add('meal' if food else 'discussion',x,z,2.618,2.618,1.192,lambda p:f.round_table(p,idx,food),variant=idx,gap=.47)

    def pot(self,x,z,yaw=0):
        idx=(self.seed+self.serial)%3;self.serial+=1
        return self.add('planter',x,z,2.184,.861,1.086,lambda p:f.planter(p,idx),yaw,'Wall',variant=idx)

    def board(self,x,z,yaw=0,kind='slate',title=None):
        idx=(self.seed+self.serial)%3;self.serial+=1
        def build(p):
            dye=(f.JADE,INK,'375879')[idx]
            for u in (-1.29,1.29):
                p.slab((u,1.17,0),(.066,2.34,.078),STEEL)
                p.slab((u,.054,0),(.263,.087,.302),STEEL)
            p.slab((0,1.472,0),(2.814,1.487,.121),OAK,'Book',EDGE)
            p.slab((0,1.472,-.076),(2.706,1.38,.044),dye if kind=='slate' else f.MILK,'Book',EDGE)
            p.slab((0,.813,-.094),(2.636,.049,.151),INK)
            if kind=='slate':
                for j in range(3):
                    p.stroke([(-.096+.102*k,1.066+.219*j+.108*sin(k*.712+j+idx),-.112) for k in range(13)],.015,[f.LIT,CREAM,'81ecca'][j])
                    p.slab((-.697,1.524-.178*j,-.114),(.821-.11*j,.027,.021),CREAM)
                p.slab((.823,.854,-.127),(.193,.057,.082),f.MILK)
            else:
                for i in range(3):
                    u=(i-1)*.836
                    p.slab((u,1.412,-.107),(.739,.821,.019),['8eb8bd','d9b280','80a58c'][(i+idx)%3])
                    for k in range(3):
                        p.cut([(u-.341,1.082),(u-.137+k*.141,1.49+.147*sin(i+k)),(u+.344,1.082)],-.138-k*.006,.007,[STEEL,INK,CLAY][k],'Origami',EDGE)
                    p.oval((u+.171,1.693,-.133),.079,.078,.018,GOLD,n=12)
        p=self.add(kind,x,z,2.837,.331,2.354,build,yaw,'Wall',variant=idx)
        if p and title:self.sign(p,title,0,1.963,-.141,.149,CREAM if kind=='slate' else INK)
        return p

    def partition(self,x,z,length,yaw,topic,opaque=False):
        """Full-height room divider with a framed, open 1.48 m doorway."""
        width=1.48
        for side in (-1,1):
            a=radians(yaw);dx=side*(width+length)*.25
            u=x+dx*cos(a);v=z-dx*sin(a)
            if not self.valid(u,v,(length-width)/2,.14,yaw,.064,False):return False
        dy=self.dy-.19
        p=self.book.part('Divider_'+self.key+f'_{self.i}_{self.number}',(x,0,z),(0,yaw,0),self.p)
        self.number+=1
        for side in (-1,1):
            a=radians(yaw);dx=side*(width+length)*.25;w=(length-width)/2
            u=x+dx*cos(a);v=z-dx*sin(a)
            self.taken.append(box_at(u,v,w,.144,yaw))
            self.book.block((dx,0,0),w,.144,dy,parent=p)
            p.slab((dx,.423,0),(w,.846,.136),'ead8bc','Book',EDGE)
            p.slab((dx,(dy+2.32)*.5,0),(w,dy-2.32,.136),'efdcc1','Book',EDGE)
            p.slab((dx,1.578,0),(w,1.486,.047),'d9c3a6' if opaque else '75b2bf','Book' if opaque else 'Cellophane')
            for i in range(ceil(w/1.13)+1):
                p.slab((dx+w*(i/ceil(w/1.13)-.5),1.576,0),(.054,1.514,.125),STEEL)
            p.slab((dx,.868,0),(w,.084,.173),OAK)
            p.slab((side*width/2,1.16,0),(.097,2.32,.191),self.dye)
            p.slab((dx,1.41,0),(w,.067,.107),self.dye)
        p.slab((0,(dy+2.287)/2,0),(width,dy-2.287,.16),'e9d5b5','Book',EDGE)
        p.slab((0,2.315,0),(width+.162,.091,.19),self.dye)
        p.slab((0,2.541,-.093),(min(2.33,length-.109),.33,.059),self.dye,'Book',EDGE)
        self.sign(p,topic,0,2.541,-.142,min(.184,1.883/max(1,len(topic))))
        self.book.block((0,2.269,0),width,.191,dy-2.269,parent=p)
        return True

    def lights(self):
        h=self.h;p=self.p
        if self.use=='garden':return
        high=self.dy-.292
        if self.i+1<len(h.names):flat=h.treads[self.i+1]
        else:flat=h.treads[self.i]
        n=max(2,round(h.w/4.4));m=max(2,round(h.d/3.91))
        for j in range(n):
            for k in range(m):
                x=h.w*((j+.5)/n-.5);z=h.d*((k+.5)/m-.5)
                if not flat.contains(box_at(x,z,1.681,.492,0)) or h.well.distance(sh.Point(x,z))<.86:continue
                if self.use in ('tea','cafe','food','feast'):
                    p.rod((x,high+.082,z),(x,high-.39,z),.018,INK,n=5)
                    p.rod((x,high-.571,z),(x,high-.319,z),.273,self.dye,'Origami',9,.103)
                    p.disc((x,high-.564,z),.237,.034,f.LIT,'Lamplight',10)
                else:
                    p.slab((x,high,z),(1.481,.156,.336),STEEL if self.use!='clinic' else CREAM,'Book',EDGE)
                    p.slab((x,high-.083,z),(1.286,.039,.243),'fff3c8','Lamplight')
        if self.use in ('court','concert','auditorium'):return
        # Look back from the aisle to find the floor number and main destination.
        z=-self.z+.233
        p.slab((0,2.57,z),(3.262,.453,.141),self.dye,'Book',EDGE)
        self.sign(p,str(self.i+1)+'F   '+self.name,0,2.578,z+.088,min(.216,2.87/(3+len(self.name))),yaw=180)
        if self.i:
            for side in (-1,1):p.slab((side*1.307,(2.728+high)/2,z),(.026,max(.011,high-2.714),.026),STEEL)
        if not self.i and not h.town and h.key in ('Arena','B1c','C1','Cafe','Cheng','Core','Create','D1','D3','De','F3','F3Study','F5c','Forum','Stacks'):
            self.inscription()

    def inscription(self):
        y=2.83 if self.use!='court' else 3.041
        canopy_tag(self.book,self.p,'Gzic'+self.key,(0,y,self.z-.392),3.836,.476,self.dye)
        for u in (-1.491,1.491):self.p.slab((u,(y+self.dy-.18)/2,self.z-.371),(.027,self.dy-.18-y,.024),STEEL)


    def library(self):
        x,z=self.x,self.z
        atrium=bool(self.h.wells)
        international=self.key=='Stacks'
        use=self.use
        if self.key in ('Stacks','Library'):
            from scut_reading import collections
            collections(self)
        if use in ('exhibition','desk','services'):
            # Welcome desk, catalogue screen, notice frames and returned books.
            self.work(0,z-1.26,0,'reception')
            for side in (-1,1):
                self.work(side*2.64,z-1.26,0,'reception')
                self.board(side*4.63,z-.638,0,'exhibit','新书上架' if side<0 else '读者服务')
                self.pot(side*(x-.751),-z+2.091,90*side)
            if international and self.i==0:
                # A small lecture room inside the east wing of the library.
                self.partition(5.163,3.677,10.63,-90,'小报告厅')
                self.board(9.918,z-.52,0,'slate','城市与艺术')
                for k in range(3):
                    for u in (7.193,9.701,12.221):self.chair_pair(u,2.533+2.216*k,0,'desk')
                self.partition(-5.719,1.317,9.62,90,'展览厅')
            for side in (-1,1):
                for j in range(3):
                    self.board(side*(x-.619),z-2.13-3.403*j,side*90,'exhibit',('岭南的窗','纸上华园','水岸与桥')[j])
                    self.work(side*(x-2.983),z-2.053-j*3.46,side*90)
            self.round(-x+5.097,1.718)
            self.sofa(-x+4.814,-z+1.611,180)
            for side in (-1,1):
                self.shelf(side*6.397,z-.523)
                self.chair_pair(side*5.754,-z+2.563,0,'lamp')
            if not international:self.work(3.492,-1.013,0,'model')
        elif use in ('stacks','arts','rare','timber','periodicals'):
            labels={('Library',2):['自然科学','工业技术','数理基础','计算机','建筑设计'],
                    ('Library',3):['文学','艺术','历史','法学','经济学'],
                    ('Library',4):['中文期刊','外文期刊','过刊','社科期刊','自然科学'],
                    ('Library',5):['西文图书','学位论文','医学','学科索引','工具书'],
                    ('Stacks',2):['数理基础','自然科学','建筑设计','工程技术','计算机'],
                    ('Stacks',3):['文学','艺术','历史','外文图书','期刊']}.get((self.key,self.i),
                    ['文学与历史','自然科学','建筑与艺术','岭南文献','工程技术'])
            if use=='rare':
                self.partition(6.082,-3.842,10.441,-90,'国际特藏室')
                self.board(-10,z-.612,0,'exhibit','广州旧影')
            if use=='arts':
                self.partition(-5.038,1.814,7.34,90,'艺术阅览')
                for j in range(3):self.board(-x+.491,z-1.921-3.21*j,-90,'exhibit',('建筑','绘画','设计')[j])
            for side in (-1,1):
                for j in range(max(1,int((2*z-.24)/2.613))):
                    v=z-1.58-2.61*j
                    self.shelf(side*(x-.538),v,side*90)
                for j in range(int((x-1)/2.55)):
                    self.shelf(side*(2.326+j*2.55),z-.579)
                bays=3 if international else 2 if self.key=='Library' else 1
                for k in range(bays):
                    u=side*(x-2.73-2.032*k)
                    for j in range((2 if z<7 else 4)):
                        v=-z+4.486+j*2.671
                        if k==bays-1 and j%2 and use=='arts':continue
                        obj=self.shelf(u,v,side*90,use=='timber')
                        if obj:self.sign(obj,labels[(j+k+self.i)%5],.61,2.061 if use!='timber' else 1.314,-.068,.115)
                for k in range(max(1,int((x-1.07)/2.84))):
                    u=side*(2.617+k*2.71)
                    self.chair_pair(u,-z+1.412,180,'lamp')
                    self.chair_pair(u,z-2.343,0,'lamp')
                self.sofa(side*(x-2.119),-z+.921,180)
            if not atrium:
                self.board(0,z-.57,0,'exhibit','本月书单')
                for u in (-2.34,2.34):
                    self.chair_pair(u,1.941,0,'lamp');self.chair_pair(u,-.601,0,'lamp')
        else:self.common()

    def classroom(self):
        x,z,use=self.x,self.z,self.use
        if self.i and self.h.w<=16 and self.h.d>=14:
            self.partition(0,z-6.36,2*x-.871,0,str(100*(self.i+1)+1)+'  教室')
        elif (self.i and x>=9 or self.key in ('D3','F3','C1','B1a')) and not self.h.wells:
            self.partition(-x*.464,1.18,min(self.h.d-3.375,9.41),90,'分组工作室')
        elif self.i and self.use in ('design','computer','share'):
            self.partition(-x*.56,1.443,min(4.937,self.h.d-3.91),90,'小组讨论')
        for side in (-1,1):
            self.board(side*min(x*.46,3.27),z-.476,0,'slate' if side<0 else 'exhibit',self.name if side<0 else '课程海报')
        if use in ('class','lecture','computer','design'):
            p=self.p
            if use in ('class','lecture'):
                # Overhead projector, roll-down screen and lecturer's table.
                w=2.726
                wall=f.wall
                wall(p,0,1.717,z-.416,w,1.61,.079,INK,'Kraft',EDGE)
                wall(p,0,1.717,z-.44,w-.107,1.495,.039,'fff6dc','Book',EDGE)
                self.sign(p,self.name,0,1.982,z-.473,.204,self.dye)
                for k in range(5):p.slab((.22*(k-2),1.223+.056*k,z-.468),(.161,.163+.106*k,.026),self.dye)
                self.book.block((0,.914,z-.383),w,.13,1.61,parent=p)
                p.slab((0,self.dy-.486,1.14),(.593,.187,.462),f.MILK,'Book',EDGE)
                p.slab((0,self.dy-.327,1.14),(.089,.251,.093),INK)
                p.oval((.133,self.dy-.486,1.374),.077,.07,.043,f.LIT,'Lamplight',10)
                self.work(-x*.56,z-1.669,0,'reception')
            kind={'class':'desk','lecture':'desk','design':'design','computer':'screen'}[use]
            # Keep a metre between chair backs and the next row. The player
            # must be able to turn round and rejoin the route from any desk.
            for j in range(max(2,int((2*z-.671)/2.46))):
                v=z-2.721-2.48*j
                for side in (-1,1):
                    for k in range(max(1,int((x-1.26)/2.68))):
                        self.chair_pair(side*(2.218+2.91*k),v,0,kind)
            if self.key in ('F3','B1c','A1'):self.pot(-x+1.512,-z+.923)
        elif use=='share':
            for side in (-1,1):
                for j in range(3):
                    self.round(side*(x*.561),z-2.737-j*3.417)
                    self.round(side*2.638,z-2.882-j*3.468)
                self.sofa(side*(x-1.03),.271,90*side)
                self.chair_pair(side*(x-2.31),-z+1.661,180,'screen')
        elif use=='server':
            for side in (-1,1):
                for col in range(3):
                    for row in range(3):
                        self.add('server',side*(2.7+1.08*col),z-1.61-row*2.16,.98,.823,2.14,
                                 lambda p:f.cabinet(p,row),variant=row,gap=.047)
            self.chair_pair(-3,-z+1.693,0,'screen')
        else:
            kind=use if use in ('circuit','optics','boat','scope','robot') else 'model'
            for side in (-1,1):
                self.work(side*(x-.783),-1.232,side*90,kind)
                for j in range(3):
                    v=z-1.986-2.38*j
                    u=side*(x*.486)
                    self.work(u,v,0,kind) if j%2==0 else self.chair_pair(u,v,0,'design' if use in ('maker','boat') else 'screen')
                    if x>9:self.work(side*(x-2.18),v,0,kind)
                self.chair_pair(side*(x*.592),-z+1.49,180,'screen')
            if use=='maker':self.board(-x+.54,1.73,-90,'exhibit','工坊日记')

    def food(self):
        x,z=self.x,self.z
        if self.i==0 and self.use=='food':
            service(self.room);self.room.turn(0,0)
            self.taken.append(box_at(0,self.room.z-.68,self.room.x*1.53+.067,1.087,0))
        else:
            labels=('手冲咖啡','鲜奶','红茶') if self.use=='cafe' else ('虾饺','凤爪','叉烧包') if self.use=='tea' else ('烧味','小炒','糖水')
            for j in (-1,0,1):
                u=j*2.704
                obj=self.work(u,z-1.11,0,'reception') if j==0 else self.add('bar',u,z-1.11,2.29,.871,1.631,bar,0)
                if not obj:continue
                self.p.slab((u,2.231,z-1.287),(2.346,.458,.108),(CLAY,STEEL,'8f5831')[j+1],'Book',EDGE)
                self.sign(self.p,labels[j+1],u,2.231,z-1.367,.218)
                for sign in (-1,1):self.p.slab((u+sign*.863,(self.dy+2.269)/2,z-1.257),(.021,self.dy-2.421,.022),INK)
        for side in (-1,1):
            for j in range(3):
                if self.use in ('tea','cafe','feast'):
                    self.round(side*(x-.296)*.607,z-3.515-j*3.529,True)
                    self.sofa(side*(x-.783),z-3.591-j*3.276,90*side)
                else:
                    for k in range(max(1,int((x-1.263)/2.57))):self.chair_pair(side*(2.436+k*2.719),z-2.977-j*2.343,0,'dining')
            self.pot(side*(x-1.658),-z+.816)

    def common(self):
        x,z=self.x,self.z;use=self.use
        if use in ('desk','clinic','common'):
            self.work(0,z-1.36,0,'reception')
            for sign in (-1,1):
                self.work(sign*2.688,z-1.36,0,'reception')
                self.sofa(sign*(x-.756),z-2.793,90*sign)
            self.board(-x+.604,-1.013,-90,'exhibit','健康讲座' if use=='clinic' else '活动预告')
            self.pot(-x+1.626,-z+.956)
            if self.i and x>=7:self.partition(-3.781,1.12,5.29,90,'咨询室',True)
        if use in ('study','common','desk'):
            for side in (-1,1):
                for j in range(3):
                    self.shelf(side*(x-.543),z-1.682-j*2.651,90*side,True)
                self.shelf(side*2.39,z-.589)
                if use=='common':self.round(side*3.137,.111)
                for j in range(3):
                    self.chair_pair(side*(2.371+.107*(j%2)),z-2.625-j*2.478,0,'lamp' if use=='study' else 'desk')
                    self.chair_pair(side*(x-2.437),z-2.626-j*2.478,90*side,'lamp')
                self.sofa(side*3.349,-z+.865,180)
        elif use=='clinic':
            for j in range(3):
                for side in (-1,1):self.sofa(side*2.877,1.044-j*1.59,180)
        elif use=='dorm':
            self.partition(-x*.51,1.247,min(6.12,self.h.d-3.39),90,'宿舍样板间',True)
            for side in (-1,1):
                for j in range(4):
                    u=side*(x-.981)
                    v=z-1.667-2.351*j
                    idx=(self.i+j)%4
                    self.add('dorm',u,v,2.086,1.529,2.096,lambda p:f.dorm(p,idx),90*side,'Wall',variant=idx)
                self.shelf(side*2.163,z-.534,0,True)
                self.chair_pair(side*2.375,z-2.262,0,'lamp')
                self.sofa(side*2.726,-z+.896,180)
        else:
            for j in range(3):
                for side in (-1,1):
                    self.board(side*(x-.529),z-1.983-j*3.494,side*90,'exhibit',self.name)
                    self.work(side*(x-2.849),z-2.042-j*3.516,side*90,'model')
            for side in (-1,1):
                self.board(side*2.462,z-.531,0,'exhibit','城市记忆' if use=='heritage' else '作品展')
                self.sofa(side*2.989,-z+.916,180)
            if use=='heritage':
                # A sunken courtyard planting and clay pot below the open sky.
                a,b,w,d=self.h.wells[0]
                self.p.slab((a,.012,b),(w,.019,d),'9d9d89','Kraft',EDGE)
                for j in range(6):self.p.slab((a,.023,b+(j-2.5)*.534),(w,.007,.023),'666f69')
                self.pot(-1.776,b,-90)
                for side in (-1,1):self.partition(side*3.587,.232,6.717,90*side,'乡土建筑展' if side<0 else '木作与砖雕')


    def venue(self):
        p=self.p;x,z=self.x,self.z;use=self.use
        if use=='court':
            a,b,w,d=self.h.wells[0]
            r=x-1.261;v=z-4.588
            p.local((0,0,b))
            for i in range(ceil(2*r)):
                w0=2*r/ceil(2*r)
                p.slab((-r+(i+.5)*w0,.012,0),(w0-.015,.02,v*2),('e2ab75','edba7e')[i%2],'Book',EDGE)
            for side in (-1,1):
                p.slab((side*(r-.181),.031,0),(.06,.012,2*v-.29),CREAM)
                p.slab((0,.031,side*(v-.14)),(2*r-.31,.012,.062),CREAM)
                p.slab((side*(r-1.727),.034,0),(3.11,.011,2.844),self.dye)
                p.ring((side*(r-3.271),.044,0),1.417,.056,.009,CREAM,n=28)
                p.local((side*(r-.336),0,b),(0,90*side,0));basket(p,2.763)
                self.book.block((side*r,0,b),.56,.501,3.291,parent=p)
                p.local((0,0,b))
            p.ring((0,.047,0),1.43,.079,.011,STEEL,n=32)
            p.slab((0,.048,0),(.065,.01,2*v-.273),CREAM)
            p.local()
            for j in range(5):
                v0=b+(j-2)*1.66
                for side in (-1,1):p.beam((side*x,6.443,v0),(0,7.287,v0),.105,STEEL)
            return
        if use in ('stands','gallery'):
            if use=='stands':
                p.slab((0,1.98,z-.451),(4.781,1.585,.164),INK,'Book',EDGE)
                self.sign(p,'主队    42    :    39    客队',0,2.175,z-.563,.307,'ffe19a')
                self.sign(p,'第四节     02:16',0,1.612,z-.563,.229)
            for side in (-1,1):
                for j in range(2):
                    for k in range(int((x-1.084)/1.641)):
                        self.add('seat',side*(1.714+k*1.649),-z+.887+j*1.181,1.456,.822,.983,seat,0,'Seat',gap=.068)
            # The stair mouths stay open even in the smallest balcony.
            if use=='gallery':
                self.sofa(-x+.873,.244,-90)
                self.add('seat',-1.778,-z+.982,1.456,.822,.983,seat,0,'Seat',gap=.068)
            if use=='gallery':
                self.board(0,z-.534,0,'exhibit','演出季')
                self.shelf(-x+.576,-z+2.776,-90,True)
            return
        concert=use in ('orchestra','concert')
        radius=min(x-1.37,4.53)
        if concert:
            # A low, walkable stage. Keys and bench face the audience.
            y=.143;depth=3.646
            self.stage=(box_at(0,z-depth/2-.271,2*radius,depth,0),y)
            p.slab((0,y/2,z-depth/2-.271),(2*radius,y,depth),'ad6743','Book',EDGE)
            self.book.block((0,0,z-depth/2-.271),2*radius,depth,y,role='Deck',parent=p)
            for k in range(9):p.slab((0,y+.002,z-.573-.394*k),(2*radius,.005,.011),EDGE)
            piano=self.book.part('Piano_'+self.key+'_'+str(self.i),(-.914,y,z-1.919),(0,22,0),p)
            f.grand(piano)
            self.book.block((0,.01,0),1.561,2.106,1.815,parent=piano)
            self.book.block((0,0,-1.35),.837,.46,.536,role='Seat',parent=piano)
            self.taken.extend([box_at(-.914,z-1.919,1.63,2.22,22),box_at(-1.42,z-3.178,.863,.485,22)])
            for k in range(18):
                high=1.219+.879*(.5+.5*cos(.655*k))
                p.slab(((k-8.5)*.226,.432+high/2,z-.256),(.169,high,.112),'af6139' if k%2 else 'bf874c','Book',EDGE)
            for side in (-1,1):
                for j in range(5):
                    u=side*(radius-.984+.193*j)
                    p.slab((u,1.563,z-.523+.104*(j%2)),(.212,2.779,.185),'9b3028' if j%2 else 'b44232','Kraft',DARK)
                    p.slab((u,1.188,z-.636+.104*(j%2)),(.22,.073,.071),GOLD,'Gold')
        else:
            p.slab((0,1.712,z-.525),(radius*1.461,1.913,.141),INK,'Book',EDGE)
            p.slab((0,1.712,z-.628),(radius*1.407,1.762,.078),'fcf3d6','Book',EDGE)
            self.book.block((0,.716,z-.563),radius*1.47,.221,1.922,parent=p)
            self.sign(p,self.name,0,2.109,z-.699,.291,self.dye)
            for k in range(13):
                v=.311+.372*(.51+.461*sin(k*.498))
                p.slab(((k-6)*.317,1.061+.5*v,z-.689),(.243,v,.022),self.dye if k<9 else CLAY)
            self.work(-radius*.59,z-1.729,0,'reception')
        for side in (-1,1):
            for j in range(6):
                v=z-(4.58 if concert else 2.996)-1.218*j
                for k in range(max(1,int((x-1.234)/1.649))):
                    self.add('seat',side*(1.672+1.673*k),v,1.463,.826,.983,seat,0,'Seat')

    def garden(self):
        x,z=self.x,self.z;p=self.p
        for sign in (-1,1):
            for i in range(6):self.pot(sign*(2.283+i*2.381),sign*(z-.932))
            for j in range(3):self.pot(sign*(x-.936),z-1.589-j*2.63,90*sign)
        for side in (-1,1):
            self.sofa(-4.212,side*1.696,0 if side>0 else 180)
            self.round(2.761,1.537,True)
        for i in range(15):p.slab((-7.529+.44*i,2.906,.216),(.14,.16,5.719),OAK,'Book',EDGE)
        for v in (-2.357,2.771):
            p.slab((-4.448,2.756,v),(6.517,.187,.182),STEEL)
            for u in (-7.246,-1.672):
                p.slab((u,1.393,v),(.157,2.764,.158),STEEL)
                self.book.block((u,0,v),.171,.171,2.792,parent=p)
                self.taken.append(box_at(u,v,.171,.171,0))
        self.book.block((-4.437,2.65,.207),6.609,5.757,.376,parent=p)

    def furnish(self):
        self.lights()
        if self.key in ('Forum','Arena') and self.i==0 and not self.h.town:self.inscription()
        if self.use in ('court','stands','gallery','concert','orchestra','auditorium'):self.venue()
        elif self.use=='garden':self.garden()
        elif self.use in ('food','tea','feast','cafe'):self.food()
        elif self.use in ('exhibition','stacks','rare','arts','timber','periodicals','services') or self.key=='Library' and self.use=='desk':self.library()
        elif self.use in ('computer','design','class','lecture','share','robot','boat','circuit','maker','optics','scope','server'):self.classroom()
        else:self.common()
        if self.number<3 and self.use not in ('court','concert','orchestra','gallery','stands'):
            for sign in (-1,1):
                self.shelf(sign*2.51,self.z-.557,0,True)
                self.sofa(sign*2.686,-self.z+.828,180)
                self.chair_pair(sign*(self.x-1.82),.313,90*sign,'lamp')
        if self.number<2 and self.use!='court':print('SPARSE',self.key,self.i+1,self.name,self.number,flush=True)


DARK='592b27'


def seat(p):
    for side in (-1,1):
        f.chair(p,side*.356,-.042,-1,'aa4135')
        p.slab((side*.356,.696,-.262),(.528,.361,.102),'a73c34','Kraft',EDGE)
        p.slab((side*.356,.894,-.256),(.513,.055,.116),'d67d5e','Book',EDGE)
    for x in (-.68,0,.68):p.slab((x,.622,-.03),(.073,.069,.49),OAK)


def bar(p):
    f.platform(p,c=CLAY)
    p.slab((-.524,1.255,.06),(.655,.652,.56),INK,'Book',EDGE)
    p.slab((-.524,1.214,-.241),(.566,.354,.096),f.MILK,'Kraft',EDGE)
    for i in range(4):
        x=.135+i*.249
        p.rod((x,.932,-.023),(x,1.132,-.023),.064,f.MILK,n=8,top=.082)
        p.disc((x,1.137,-.023),.073,.021,EDGE,n=8)
    for j in range(2):p.oval((-.657+.261*j,1.48,-.237),.064,.064,.074,GOLD,'Gold',9)


def interiors(h):
    floors=[]
    for i in range(len(h.names)):
        from scut_activities import activity_at
        room=Floor(h,i)
        room.furnish()
        activity_at(room)
        floors.append(room)
    def layout(room):
        data=[]
        for obj in room.taken:
            a,b,c,d=obj.bounds
            data.extend([round((a+c)/2,3),round((b+d)/2,3),round(c-a,3),round(d-b,3),0])
        for box in h.voids(room.i):data.extend([*box,1])
        return dict(rects=data)
    h.guide.houses[-1]['layout']=[layout(room) for room in floors]
    return floors
