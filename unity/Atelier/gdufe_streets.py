"""Street furniture and small events. All kerbside placements are checked against the actual plan."""
from __future__ import annotations
import json
from math import cos,sin,tau,pi,atan2,degrees,hypot,radians
from random import Random
import shapely as sh
from campus_plan import RESOURCES,box_at,merge
from campus_ground import stock
from craft import CORE,CREAM,NAVY,TEAL,RED,KRAFT,GOLD,tint,Vector
from garden import blossom

PAPER='fff2cf'; RUBBER='35434a'; STEEL='547781'; BRASS='c49a55'; VERMILION='ba4836'; SEA='247471'; MINT='91bdb2'

# A notice leads to a particular room and a physical object at the destination.
# These are in-world stories, with no calendar dates or purported real registrations.
ROUTES={
 'GdufeGz':[
 ('RedWall','迎新志愿站','同德楼的旧校牌','Tongde',1,'去同德楼一楼，在年份展板前找最早的那块校牌。','你在展台找到了旧校牌。把几次更名的字条按年份排好，新生导览册就多了一页。'),
 ('Pomegranate','开庭旁听','法槌落下之前','Debate',1,'勤学楼一层，去模拟法庭的审判席前取旁听笔记。','书记员把一页空白记录递给你。你写下双方都没有争议的那一句话。'),
 ('Ball','榴园篮球夜','看台上的加时赛','Gymnasium',2,'从北区体育综合馆左手边上楼，到二层看台找计分牌。','你认出了最后一次助攻。记分员给你的球票背面，画着那条弧线。'),
 ('Bell','珠算体验','一把算盘的旧账','Books',6,'图书馆六楼经济区，往进门左侧找一把有十三根档的算盘。','你把散落的算珠推回了原位，读出了旧账本末尾的合计数。'),
 ('Grass','论文工作坊','最后一条注释','Books',8,'去图书馆八楼的数字学习区，把借阅记录放回电脑旁。','文末的一条脚注指回了楼下的年鉴。你替学姐在页角夹了一张纸签。'),
 ('Square','创意市集','沙盘上的一盏灯','Industry',4,'到产教大楼 A 座四层的项目路演厅，看看讲台旁的方案。','模型街角补上了照明。路演结束，最受欢迎的竟是小小一盏灯。'),
 ('FirstMeal','广府风味周','早餐档最后一笼','SecondMeal',2,'到荔景餐厅二层的蒸点档前，找回试吃小票。','最后一笼虾饺刚揭盖。你把试吃券分给了排在后面的同学。'),
 ('Qiaoxin','桥畔写生','北区连廊速写','Lide',4,'去立德楼四层静音自习室找回落下的写生本。','写生本里，侨心桥栏杆的影子正好和作业纸上的横线接在一起。')],
 'GdufeFs':[
 ('Cycas','新生书游','白拱下的借阅证','Library',2,'过涟湖东桥，在图书馆二层总服务台补上借阅证的第一枚印。','借阅证夹着一张旧地图。沿着湖岸那条蓝线，你又找到了来时的白拱。'),
 ('Plaza','三水乡土展','西江边的旧码头','Library',3,'去图书馆三层地方文献区找一座小小的纸码头。','翻开地方志，三个码头名字出现在同一页。你把它们抄在了船票背面。'),
 ('Lawn','湖畔读书会','默识廊的灯','Library',5,'沿图书馆楼梯上到五楼，在默识廊的独立台灯边留一页书评。','台灯下有一张用过的借书卡。你在最后一格写了下一位读者的推荐书目。'),
 ('QinWalk','沁湖摄影社','镜头里的双翼','Tongxin',3,'上同心楼三层，从两翼间的连廊看向沁湖。','把取景框压低，两幢楼的倒影在湖里合上了一本书。'),
 ('Junction','案例辩论赛','二教的旁听席','Duxing',2,'到笃行楼二层的模拟法庭，在法槌前收好赛题。','两队抽到同一组材料。你听见了两种完全不同的开庭陈述。'),
 ('Heart','书院茶叙','心形花园的邀请','YouweiNine',2,'去有为书院 9 栋二层，在茶座前和学长交换便签。','便签上写着去西门的近路。你把自己画的心形花园夹在了背后。'),
 ('WestGate','社团开放日','一教的展示板','Lixue',4,'去励学楼四层智慧教室，在讲台前试读社团展示板。','散场后，你留下了最后一张投影片。里面是所有参与布展的名字。'),
 ('Pier','毕业夜市','靠窗多留一个座','MealThree',3,'到第三饭堂三层，帮毕业聚餐的同学收齐菜单。','四人桌旁真的又多了一把椅子。窗边的同学把合照折成了一架纸飞机。')]
}


# Local walkable viewing position of each exhibit, measured from the hall centre.
GOALS={
    'RedWall':(-3.46,6.07),
    'Pomegranate':(0,2.35),
    'Ball':(0,-5.29),
    'Bell':(-8.41,-3.42),
    'Grass':(1.79,-4.34),
    'Square':(0,5.54),
    'FirstMeal':(-1.13,4.08),
    'Qiaoxin':(3.27,3.25),
    'Cycas':(6.1,-6.74),
    'Plaza':(-8.12,-0.988),
    'Lawn':(4.71,-6.37),
    'QinWalk':(0.05,-8.14),
    'Junction':(0,4.4),
    'Heart':(0,0),
    'WestGate':(0,4.1),
    'Pier':(9.23,-3.16),
}


def wheel(p,x,y,z,r):
    for d,rad,color in ((.068,r,RUBBER),(.083,r*.64,'bac8c6'),(.098,r*.28,SLATE)):
        p.rod((x-d,y,z),(x+d,y,z),rad,color,'Kraft',12)
SLATE='394d5d'


def vehicle(p,kind,ink):
    # +Z is forward. Wheelbase and bumpers are in metres relative to a 1.6 m visitor.
    bus=kind=='bus'; cart=kind=='cart'; van=kind=='van'
    w,d,h={'bus':(2.34,7.66,2.93),'cart':(1.49,3.51,1.96),'van':(1.94,4.57,2.13),'car':(1.83,4.23,1.51)}[kind]
    x,z=w*.5,d*.5; sill=1.08 if bus else .831 if not cart else .652
    p.slab((0,.35,0),(w-.11,.241,d-.23),RUBBER,edge=CORE)
    p.slab((0,(.401+sill)/2,0),(w,sill-.401,d),ink,'Kraft',tint(ink,-.22))
    for sign in (-1,1):
        for end in (-1,1):wheel(p,sign*(x-.036),.414 if bus else .307,end*d*.309,.411 if bus else .302)
        p.slab((0,.375,z*sign),(w-.074,.168,.121),SLATE,edge=STEEL)
        p.slab((0,.579,z*sign),(w*.28,.162,.046),SEA,edge=CORE)
        for end in (-1,1):
            p.slab((end*(x-.218),sill-.139,sign*(z+.026)),(.347,.138,.057),'ffeba2' if sign>0 else 'bf3b2c','Lamplight',CORE)
        p.slab((sign*(x+.012),sill-.086,0),(.04,.107,d*.713),BRASS if bus or cart else PAPER)
        p.rod((sign*x,sill+.14,z*.61),(sign*(x+.129),sill+.209,z*.59),.031,SLATE,n=6)
        p.slab((sign*(x+.126),sill+.242,z*.59),(.125,.124,.236),SLATE,edge=CORE)
    if cart:
        for a in (-.98,0,.91):
            p.slab((0,.78,a),(1.237,.172,.49),PAPER,edge=CORE)
            p.slab((0,1.047,a-.221),(1.237,.512,.119),PAPER,edge=CORE)
        for u in (-.67,.67):
            for v in (-1.46,.02,1.44):p.rod((u,.637,v),(u,1.9,v),.038,SLATE,n=6)
        p.slab((0,1.33,1.45),(1.32,1.07,.044),'96ccd0','Cellophane',CORE)
        p.slab((0,1.938,0),(w+.09,.123,d-.12),ink,edge=CORE)
        return
    cut=.088 if bus or van else .67
    for sign in (-1,1):
        p.panel([(sign*(x-.012),sill,-z+cut),(sign*(x-.012),sill,z-cut),
                 (sign*(x-.133),h-.131,z-2.11*cut),(sign*(x-.133),h-.131,-z+1.67*cut)],
                (-sign*.052,0,0),'406979','Window',SLATE)
        count=7 if bus else 3 if van else 2
        for i in range(count+1):
            a=i/count
            b=-z+cut+(d-2*cut)*a;t=-z+1.67*cut+(d-3.78*cut)*a
            p.beam((sign*x,sill,b),(sign*(x-.119),h-.089,t),.069,ink)
            if i>0:p.slab((sign*(x+.023),sill-.227,b-.231),(.04,.047,.157),SLATE)
        p.panel([(-x,sill,sign*(z-cut)),(x,sill,sign*(z-cut)),(x-.136,h-.127,sign*(z-(2.11 if sign>0 else 1.67)*cut)),
                 (-x+.136,h-.127,sign*(z-(2.11 if sign>0 else 1.67)*cut))],(0,0,-sign*.044),'547f90','Window',STEEL)
    p.slab((0,h-.073,-.22*cut),(w-.185,.147,d-3.62*cut),PAPER if bus else ink,edge=CORE)
    if bus:
        p.slab((0,h-.332,z-.092),(w-.38,.344,.114),SLATE)
        for k in range(3):p.slab((0,h+.1,(k-1)*1.82),(1.41,.204,1.01),'c8d2c8',edge=CORE)
        p.slab((x+.023,1.42,z-1.45),(.074,2.12,1.21),SLATE,edge=CORE)
        for k in (-1,1):p.slab((x+.072,1.733,z-1.45+k*.29),(.042,1.22,.476),'7aadb0','Window',CORE)


def bike(p,ink):
    for a in (-.563,.563):
        for k in range(14):
            def point(j):return (0,.322+.312*cos(tau*j/14),a+.312*sin(tau*j/14))
            p.rod(point(k),point(k+1),.028,RUBBER,n=5)
            if k%2==0:p.beam((0,.322,a),point(k),.012,STEEL)
        p.rod((-.077,.322,a),(.077,.322,a),.047,STEEL,n=6)
    for a,b in [((.322,-.56),(.33,.013)),((.322,-.56),(.782,-.165)),((.782,-.165),(.33,.013)),
                ((.33,.013),(.792,.434)),((.782,-.165),(.692,.451)),((.322,.56),(.999,.404))]:
        p.rod((0,*a),(0,*b),.036,ink,n=6)
    p.slab((0,.843,-.222),(.183,.074,.264),RUBBER,edge=CORE)
    p.rod((-.31,1.001,.409),(.31,1.001,.409),.036,RUBBER,n=6)
    p.slab((0,.811,.681),(.35,.238,.311),ink,'Kraft',PAPER)
    for k in range(4):p.slab((0,.731+k*.054,.842),(.301,.025,.008),SLATE)
    p.rod((-.171,.346,.016),(.171,.346,.016),.034,STEEL,n=6)


def booth(p,ink):
    for x in (-1.52,1.52):
        for z in (-1.08,1.08):p.rod((x,0,z),(x,2.26,z),.044,STEEL,n=6)
    for s in (-1,1):
        p.panel([(-1.69,2.28,s*1.24),(1.69,2.28,s*1.24),(.76,2.96,0),(-.76,2.96,0)],(0,-.057,0),tint(ink,.06*s),'Origami',CORE)
        p.panel([(s*1.69,2.28,-1.24),(s*1.69,2.28,1.24),(s*.76,2.96,0)],(0,-.057,0),tint(ink,-.17),'Kraft',CORE)
        p.slab((0,2.14,s*1.231),(3.39,.29,.074),ink,edge=CORE)
    p.slab((0,.401,-.71),(2.744,.802,.686),ink,edge=CORE)
    p.slab((0,.824,-.71),(2.88,.072,.753),PAPER,edge=CORE)
    for k in range(4):
        for j in range(3+k%2):
            p.slab(((k-1.5)*.619,.885+.041*j,-.734),(.387,.039,.306),(MINT,BRASS,VERMILION,SEA)[k],'Book',PAPER)
    p.slab((0,1.384,.973),(2.62,1.36,.1),PAPER,edge=BRASS)
    for j in range(5):
        p.slab(((j-2)*.485,1.36,.903),(.421,.63+.114*(j%3),.034),(SEA,VERMILION,BRASS,SLATE,MINT)[j],edge=CORE)
        p.oval(((j-2)*.485,1.49,.873),.126,.126,.017,PAPER,n=8)


def poster(p,ink,index):
    # Hinged A-frame, a duplex print, a folded corner and a different motif per theme.
    for s in (-1,1):
        for t in (-1,1):p.beam((s*.553,0,t*.445),(s*.553,1.959,0),.065,'80593e')
        p.slab((0,1.132,s*.091),(1.139,1.614,.051),PAPER,'Kraft',BRASS)
        p.slab((0,1.661,s*.127),(1.077,.453,.042),ink,edge=CORE)
        p.slab((0,.558,s*.128),(1.048,.266,.045),ink,edge=CORE)
    p.rod((-.638,1.976,0),(.638,1.976,0),.047,BRASS,'Gold',8)
    for j in range(6):
        a=tau*j/6
        if index%3==0:p.oval((.164*sin(a),1.06+.178*cos(a),-.156-j*.003),.106,.107,.021,ink,n=9)
        elif index%3==1:p.slab(((j-2.5)*.139,.958+.034*(j%3),-.159),(.109,.438+.069*(j%3),.062),[ink,BRASS,SEA][j%3],'Book',CORE)
        else:p.beam((.31*cos(a),1.046+.31*sin(a),-.174),(.31*cos(a+pi/3),1.046+.31*sin(a+pi/3),-.174),.067,ink)
    if index%3!=1:p.oval((0,1.059,-.19),.116,.116,.034,BRASS,'Gold',10)
    p.cut([(.341,.363),(.548,.363),(.548,.552)],-.162,.035,BRASS,edge=CORE)



def paving(book,plan):
    # A restrained, warm grey road with separated red aggregate cycle-edge strips.
    skip=[plan.wet.buffer(.2),plan.guards,plan.sport,plan.beds]
    skip.extend(s.outline for s in plan.sites.values() if s.form in ('yard','green','dock'))
    if plan.name=='GdufeFs':skip += [box_at(49,-22,57,27,0),box_at(155,0,23,24,0)]
    omit=merge(skip)
    grey=plan.ways['lane']-omit
    base=book.part('LanePaper')
    stock(base,grey,lambda x,z:.0308,'949b9f' if plan.name=='GdufeGz' else '879a9c','Kraft')
    stock(base,(grey.buffer(.32)-grey)-omit,lambda x,z:.0312,'dad1bf','Card')
    stock(base,grey-grey.buffer(-.083),lambda x,z:.032,'fff2d6','Card')
    stock(base,grey.buffer(-.138)-grey.buffer(-.241),lambda x,z:.0322,'cf8b56','Card')
    # Junction markings stop at the actual corners, never crossing a bridge or lawn.
    lanes=[l for l,k in zip(plan.sidewalks,plan.kinds) if k=='lane']
    crossings=[]
    for j,(path,width,kind) in enumerate(zip(plan.sidewalks,plan.widths,plan.kinds)):
        if kind!='lane':continue
        for other in plan.sidewalks:
            if other==path:continue
            for point in sh.get_parts(path.intersection(other)):
                if point.geom_type=='Point' and not any(point.distance(t)<4 for t in crossings):crossings.append(point)
    junctions=merge(pt.buffer(2.76,quad_segs=2) for pt in crossings)
    for j,(line,width,kind) in enumerate(zip(plan.sidewalks,plan.widths,plan.kinds)):
        if kind!='lane':continue
        for (x,z),(u,v) in zip(line.coords,line.coords[1:]):
            angle=-degrees(atan2(v-z,u-x));length=hypot(u-x,v-z)
            if length<2.25:continue
            for n in range(1,int(length/3.45)):
                d=n*3.45;dx=x+(u-x)*d/length;dz=z+(v-z)*d/length
                if not grey.covers(box_at(dx,dz,1.4,.148,angle)) or junctions.contains(sh.Point(dx,dz)):continue
                base.local((dx,0,dz),(0,angle,0))
                base.slab((0,.039,0),(1.24,.004,.072),'fff5c9')
                if n%4==1:
                    for k in (-1,1):
                        a=k*(width*.5-.409)
                        base.slab((0,.044,a),(.592,.012,.286),SLATE,edge=CORE)
                        for m in range(6):base.slab(((m-2.5)*.092,.054,a),(.042,.009,.241),STEEL)
            for point in crossings:
                dist=(point.x-x)*(u-x)/length+(point.y-z)*(v-z)/length
                if not -.1<=dist<=length+.1 or sh.LineString([(x,z),(u,v)]).distance(point)>.1:continue
                d=dist+(3.15 if dist<length*.5 else -3.15)
                if d<1.27 or d>length-1.27:continue
                dx=x+(u-x)*d/length;dz=z+(v-z)*d/length
                if not grey.covers(box_at(dx,dz,2.2,width-.352,angle)):continue
                base.local((dx,0,dz),(0,angle,0))
                for k in range(7):base.slab((0,.058,(k-3)*(width-.8)/6),(1.939,.007,.273),PAPER)
                for sign in (-1,1):base.slab((sign*1.14,.058,0),(.083,.007,width-.41),BRASS)
    base.local()
    # Small warm brick pavers flank pedestrian shortcuts. Separate the surface
    # from the embossed main-road roundels in the close-up assembly.
    clear=plan.ways['path']-(omit|grey.buffer(.49))
    for route,width,kind in zip(plan.sidewalks,plan.widths,plan.kinds):
        if kind!='path':continue
        for n in range(2,int(route.length)-1,2):
            a,b=route.interpolate(n),route.interpolate(n+.1)
            yaw=-degrees(atan2(b.y-a.y,b.x-a.x))
            if not clear.covers(box_at(a.x,a.y,.71,width-.37,yaw)):continue
            base.local((a.x,0,a.y),(0,yaw,0))
            base.slab((0,.033,0),(.021,.005,width-.38),'d6b697')
            for sign in (-1,1):
                for k in range(3):base.slab(((k-1)*.212,.036,sign*(width/2-.268)),(.19,.008,.129),('bc7654','d4936c','aa7655')[k])
    base.local()


class Kerb:
    def __init__(self,book,plan,reserved):
        self.book,self.plan=book,plan
        self.used=[];self.labels=[];self.notices=[];self.models={};self.count={}
        self.rng=Random(11014 if plan.name=='GdufeGz' else 11015)
        self.paths=merge(l.buffer(.98,quad_segs=2) for l in plan.sidewalks)
        self.avoid=merge([plan.beds.buffer(1.33),plan.guards.buffer(.4),plan.sport.buffer(.52),plan.signs,plan.wet.buffer(.37),
                          plan.entry.buffer(2.37),reserved,self.paths])
        self.available=plan.land.buffer(-.47)-self.avoid
        sh.prepare(self.available)
    def check(self,x,z,w,d,yaw,gap=.37):
        shape=box_at(x,z,w,d,yaw)
        return self.available.contains(shape) and all(not sh.dwithin(shape,s,gap) for s in self.used)
    def get(self,point,w,d,radius,limit=17):
        x,z=point
        for j in range(int((limit-radius)*2.5)+1):
            r=radius+j*.4
            for k in range(16):
                a=tau*((k*5)%16)/16
                u,v=x+r*sin(a),z+r*cos(a)
                if not self.check(u,v,w,d,degrees(a),.83):continue
                if not self.plan.land.contains(sh.LineString([(u,v),point])):continue
                return u,v,degrees(a)
        raise ValueError(f'No kerbside place at {point}')
    def place(self,slug,coords,w,d,h,draw,master=None,pad=.31):
        x,z,a=coords;p=self.book
        n=self.count[slug]=self.count.get(slug,0)+1
        name=f'Street_{slug}_{n}'
        self.used.append(box_at(x,z,w+pad,d+pad,a))
        if master and master in self.models:
            t=p.link(self.models[master],name,(x,.033,z),(0,a,0))
        else:
            t=p.part(name,(x,.033,z),(0,a,0));draw(t)
            if master:self.models[master]=t
        p.block((0,0,0),w,d,h,parent=t)
        return name
    def label(self,slug,text,x,y,z,w,h,ink=PAPER,angle=0):
        self.labels.append(dict(site=slug,text=text,x=x,y=y,z=z,width=w,height=h,yaw=angle,ink=ink))
    def events(self):
        for index,(where,what,title,dest,floor,hint,ending) in enumerate(ROUTES[self.plan.name]):
            at=self.plan.sites[where].front
            ink=(SEA,VERMILION,'4d6282','a25e38')[index%4]
            loc=self.get(at,1.28,.91,2.16,24)
            name=self.place('Poster',loc,1.28,.91,2,lambda p:poster(p,ink,index))
            for sign in (-1,1):
                self.label(name,what,0,1.667,sign*.193,1.017,.216,angle=180 if sign>0 else 0)
                self.label(name,'社团活动',0,.565,sign*.196,.864,.119,angle=180 if sign>0 else 0)
            x,z,a=loc
            self.notices.append(dict(id=where,poster=name,heading=what,title=title,destination=dest,floor=floor,
                hint=hint,ending=ending,x=round(x,4),z=round(z,4),yaw=round(a,3),
                goalX=GOALS[where][0],goalZ=GOALS[where][1]))
            if index in (0,1,2,5,6):
                try:spot=self.get(at,3.36,2.54,4.09,13)
                except ValueError:continue
                n=self.place('Booth',spot,3.36,2.54,2.83,lambda p:booth(p,ink))
                self.label(n,what,0,2.137,-1.293,2.907,.211)
                self.label(n,'报名与咨询',0,.482,-1.068,2.53,.221)
    def directions(self,keys):
        def sign(t):
            t.slab((0,1.19,0),(.123,2.38,.128),SLATE,edge=CORE)
            t.slab((0,.106,0),(.51,.197,.42),STEEL,edge=CORE)
            t.slab((0,2.409,0),(.309,.158,.264),BRASS)
            for j in range(3):
                y=2.132-j*.374
                t.slab((0,y,0),(1.735,.341,.169),(SEA,SLATE,'99503b')[j],edge=CORE)
                t.slab((-.77,y,-.097),(.064,.267,.025),BRASS)
        for origin,goals in keys:
            spot=self.get(self.plan.sites[origin].front,1.77,.427,2.61,18);x,z,a=spot
            key=self.place('Sign',spot,1.74,.364,2.478,sign,'sign')
            for j,goal in enumerate(goals):
                target=self.plan.sites[goal]
                title={'Library':'涟湖图书馆','YouweiNine':'有为书院','Tongde':'校史馆','Books':'图书馆','Gymnasium':'体育综合馆',
                       'Industry':'产教楼 A 座','Tongxin':'同心楼','EastArch':'东门','Club':'大湾体育公园','Lixue':'励学楼',
                       'Gongxue':'博学楼','Debate':'模拟法庭','Mall':'沁湖商城'}.get(goal,target.title.split(' · ')[0])
                for face in (0,180):
                    ang=atan2(target.front[0]-x,target.front[1]-z)-radians(a+face)
                    arrow='↑↗→↘↓↙←↖'[round(ang*4/pi)%8]
                    self.label(key,title+'  '+arrow,0,2.132-j*.374,-.119 if face==0 else .119,1.436,.217,angle=face)
    def park(self):
        # A turnout touches the main lane, never the travel line. Use measured
        # clearances for the car, cycle stand and folded mirrors before adding trees.
        slots=[];plan=self.plan
        for line,w,k in zip(plan.sidewalks,plan.widths,plan.kinds):
            if k not in ('lane','path'):continue
            for (x,z),(u,v) in zip(line.coords,line.coords[1:]):
                angle=atan2(v-z,u-x);length=hypot(u-x,v-z)
                for n in range(5,int(length)-3,7):
                    for side in (-1,1):
                        yaw=-degrees(angle)+(180 if side<0 else 0)
                        slots.append((x+cos(angle)*n,z+sin(angle)*n,yaw,w,k))
        self.rng.shuffle(slots)
        for j,kind in enumerate(('bus','bus','cart','cart','van','van')+('car',)*10+('bike',)*16+('bin',)*18):
            w,d,h={'bus':(2.53,7.86,3.17),'cart':(1.59,3.61,2.04),'van':(2.12,4.73,2.16),'car':(1.99,4.37,1.539),
                   'bike':(2.91,1.94,1.18),'bin':(1.14,.527,1.054)}[kind]
            for x,z,a,width,k in slots:
                offset=width*.5+.393+(w if kind not in ('bike','bin') else d)*.5
                xx=x+sin(radians(a))*offset;zz=z+cos(radians(a))*offset
                if k=='path' and kind not in ('bike','bin'):continue
                angle=a+(90 if kind not in ('bike','bin') else 0)
                if not self.check(xx,zz,w+.38,d+.48,angle,1.05):continue
                if box_at(xx,zz,w+.13,d+.19,angle).intersects(plan.pavement):continue
                ink={'bus':SEA,'cart':VERMILION,'van':'d6ab67'}.get(kind,('eee7d4','7bafad','57637a','d5755a')[j%4])
                def draw(t):
                    t.slab((0,.002,0),(w+.392,.022,d+.489),'a89d8d' if kind!='bin' else 'c6bdae','Kraft',CORE)
                    if kind=='bin':
                        for v,c in ((-.278,SEA),(.278,'547998')):
                            t.slab((v,.485,0),(.524,.969,.488),c,edge=CORE)
                            t.slab((v,.985,0),(.547,.076,.519),SLATE,edge=CORE)
                            t.slab((v,.797,-.249),(.408,.162,.027),'284149')
                            t.oval((v,.437,-.248),.129,.129,.028,PAPER,n=8)
                    elif kind=='bike':
                        for m in range(3):
                            t.local(((m-1)*.889,.012,0),(0,0,0));bike(t,('e29736',TEAL,'c24a33')[m])
                            t.slab((0,.031,.534),(.334,.097,.601),STEEL,edge=CORE)
                    else:
                        for sign in (-1,1):
                            t.slab((sign*(w/2+.083),.017,0),(.071,.006,d+.359),CREAM)
                            t.slab((0,.017,sign*(d/2+.145)),(w+.146,.006,.058),CREAM)
                        vehicle(t,kind,ink)
                name=self.place(kind,(xx,zz,angle),w,d,h,draw,(kind,ink) if kind=='car' else kind)
                if kind=='bus':
                    self.label(name,'广财  ·  校园线',0,2.609,3.813,1.812,.243,angle=180)
                    for side in (-1,1):self.label(name,'校园接驳',side*1.224,.693,0,2.001,.212,angle=-90*side)
                if kind=='bin':
                    for sign,label in ((-1,'可回收'),(1,'其他')):self.label(name,label,sign*.278,.192,-.275,.423,.081)
                break
    def finish(self):
        file=RESOURCES/(self.plan.name+'Walks.json')
        file.write_text(json.dumps(dict(labels=self.labels,events=self.notices),ensure_ascii=False,indent=2)+'\n',encoding='utf-8',newline='\n')
        print(self.plan.name,self.count,flush=True)
        return merge(self.used)


def streets(book,plan,reserved):
    paving(book,plan)
    lay=Kerb(book,plan,reserved)
    lay.events()
    directions=[('Plaza',('Gongxue','Pomegranate','RedWall')),('Kapok',('Debate','Club','Tongde')),('Pomegranate',('Gongxue','Club','Tongde')),
       ('Ball',('Steps','Bell','Gongxue')),('Bell',('Qiaoxin','Books','FirstMeal')),('Ferry',('Lexue','Qiaoxin','Caiyuan')),
       ('FirstMeal',('Gymnasium','Books','Lanyue')),('Grass',('Industry','NorthArch','Books')),('Track',('Gymnasium','Books','Square')),
       ('Square',('Books','Industry','NorthArch')),('Business',('Debate','Gongxue','RedWall')),('Lide',('Lexue','Qiaoxin','Books'))] if plan.name=='GdufeGz' else [
       ('Cycas',('Library','Houde','Tongxin')),('Lawn',('Library','Tuoxin','EastArch')),('Plaza',('Lixue','Library','Pier')),
       ('Junction',('Lixue','Duxing','Library')),('Heart',('YouweiNine','MealOne','WestGate')),('WestGate',('Clinic','Track','Mail')),
       ('QinWalk',('Tongxin','Mall','Library')),('MealTwo',('Peach','Mall','Lixue')),('MealThree',('Youwei','Mail','WestGate')),
       ('LotusPath',('Plum','MealTwo','MealOne')),('Mall',('Tongxin','Peach','QinWalk')),('Track',('Ball','MealOne','WestGate')),
       ('Shore',('Pier','Library','Houde')),('Pier',('Shore','Duxing','MealThree'))]
    lay.directions(directions);lay.park()
    return merge([reserved,lay.finish()])
