"""Fitted public rooms for the two Guangdong University of Finance and Economics campuses."""
from __future__ import annotations
from math import pi, sin, cos, ceil
from random import Random
from campus_rooms import Room
from campus_facades import BASE, WALL, LOBBY
from campus_sport import basket
from campus_seminars import ledger, columns, signals, scales
from craft import CORE, CREAM, KRAFT, GOLD, NAVY, RED, TEAL, tint
from fixtures import open_book, table_lamp
from gdufe_levels import section, paving, INKS, WHITE, OAK, SHADE, IRON, PITCH

PAPER=('eec279','ce6044','51918e','384e68','dfa97d','829a72','944f3c','b6cdd0')

class Floor(Room):
    def __init__(self,book,s,root,layout,i):
        self.site,self.book,self.layout,self.i=s,book,layout,i
        self.x,self.z=s.w/2-WALL,s.d/2-WALL
        self.frame=(0,0,0)
        self.key=sum(map(ord,s.id))+i*13
        self.rng=Random(self.key)
        self.ink=INKS[self.key%len(INKS)]
        self.title=layout['titles'][i]
        self.y=layout['heights'][i]
        self.h=LOBBY-.008 if not i else PITCH
        self.p=book.part(('Interior_'+s.id) if not i else f'Level_{s.id}_{i+1}',(0,self.y,0),parent=root)
        paving(book,self.p,s,layout,i,self.ink)

    def label(self,text,x,y,z,w,h=.28,angle=0,color='fff9dc'):
        self.layout.setdefault('labels',[]).append(dict(text=text,x=round(x,4),y=round(y+self.y,4),z=round(z,4),
            width=round(w,4),height=h,yaw=angle,ink=color,level=self.i))

    def board(self,text,x,y,z,w,h=.42,ink=None,angle=0):
        self.p.local((x,y,z),(0,angle,0))
        self.p.slab((0,0,0),(w,h,.046),ink or self.ink,'Kraft',CORE)
        self.p.slab((-w/2+.073,0,-.026),(.053,h-.065,.012),GOLD,'Gold')
        self.label(text,x,y,z,w-.23,h*.62,angle)
        self.turn(0,0)

    def lighting(self):
        s,p=self.site,self.p
        # Keep the lower lip above head height. Towers have a continuous
        # daylit circulation strip between the door, landing and two rooms.
        y=self.h-.4
        self.board(f'{self.i+1}F   {self.title}',0,y,-self.z+1.24, min(5.5,s.w*.41),.46)
        for side in (-1,1):
            x=side*min(1.72,s.w*.126)
            p.rod((x,y+.21,-self.z+1.24),(x,self.h,-self.z+1.24),.015,IRON,n=5)
        if len(self.layout['titles'])>1:
            a=self.layout['startZ']
            tx=self.layout['stairX']
            self.board(f'{self.i+1}F  楼梯',tx+1.81,1.65,a-.03,1.19,.38,IRON)
            p.slab((tx+1.81,1.24,a+.045),(.181,2.48,.127),'c3b397',edge=CORE)
            self.turn(tx+1.81,a+.045);self.solid(0,0,.181,.15,2.48)
            self.turn(0,0)
        if s.id=='Gymnasium' and self.i: return
        if s.id=='Gymnasium':return
        xs=(s.w/2-3.3,-s.w/2+5.16) if s.w>=15 else (s.w/2-2.42,)
        if s.form=='library':xs=(-self.x*.69,-self.x*.35,self.x*.34,self.x*.75)
        if s.id=='Tongxin' and self.i:xs=(-9.13,9.13,12.86)
        for x in xs:
            for j in range(max(1,int(s.d/3.13))):
                z=(j+.5)*s.d/max(1,int(s.d/3.13))-s.d/2
                p.slab((x,self.h-.189,z),(1.63,.065,.39),IRON,'Card',SHADE)
                p.slab((x,self.h-.229,z),(1.52,.022,.308),'fff4c9','Lamplight',CORE)
                p.slab((x,self.h-.243,z),(1.58,.008,.026),SHADE)
        if s.w>12 and s.id!='Tongxin':
            # Fire cabinet, evacuation strip and instruction card beside the stair.
            x=-self.x+.11;z=-self.z+.45
            p.slab((x,.68,z),(.21,1.18,.63),'a23d32','Kraft',CORE)
            p.slab((x+.111,.74,z),(.022,.83,.51),'713733')
            for k in (-.126,.126):
                p.rod((x+.13,.38,z+k),(x+.13,.97,z+k),.086,'dc5535',n=8)
                p.slab((x+.13,.88,z+k),(.18,.114,.119),WHITE)
            self.turn(x,z);self.solid(.056,0,.33,.65,1.28);self.turn(0,0)

    def shelf_bay(self,x,z,w=2.7,yaw=0,rows=5,kind='book'):
        self.turn(x,z,yaw)
        p=self.p; h=rows*.352+.126
        self.solid(0,0,w,.445,h)
        p.slab((0,h/2,.178),(w,h,.072),'76503e','Kraft',OAK)
        for edge in (-1,1):p.slab((edge*(w/2-.034),h/2,0),(.068,h,.418),OAK,'Kraft',CORE)
        for j in range(rows+1):
            y=.068+j*.352
            p.slab((0,y,-.027),(w-.126,.046,.392),'bf9065','Kraft','e2c092')
            if j==rows:continue
            count=round((w-.18)/(.36 if kind=='archive' else .156));step=(w-.18)/count
            for k in range(count):
                u=step*(k-(count-1)/2)
                if kind!='archive' and (k+3*j+self.key)%19==1:continue
                height=.287 if kind=='archive' else .198+self.rng.random()*.109
                dye=('9daeb5','dbbf87','dccba6')[(k+j)%3] if kind=='archive' else PAPER[(k*3+j+self.key)%8]
                p.slab((u,y+.024+height/2,-.021),(step-.012,height,.267),dye,'Book',tint(dye,.21))
                if k%3==1 or kind=='archive':
                    p.slab((u,y+.135,-.158),(step*.63,.054 if kind=='archive' else .028,.009),WHITE)
        p.slab((0,h-.012,0),(w+.04,.051,.49),self.ink,edge=CORE)

    def study(self,x,z,w=2.65,mode='book',paired=False):
        self.table(x,z,w,{'book':'desk','pc':'screen','light':'lamp','meal':'dining'}.get(mode,'desk'))
        if mode=='pc':
            self.p.slab((.56,.803,-.07),(.097,.043,.17),CREAM)
            self.p.slab((-.1,1.022,.131),(.38,.184,.009),'286986','Window')
            for k in range(5):
                self.p.slab((k*.063-.24,.957+k*.011,.12),(.04,.038+k*.022,.008),GOLD if k==3 else WHITE)
        elif mode=='light':
            self.p.slab((w*.28,.821,-.234),(.29,.04,.233),self.ink,'Book',WHITE)
        self.chair(x,z-.91,180)
        if paired:self.chair(x,z+.93)

    def counter(self,x,z,w,sign,mode='desk'):
        self.turn(x,z);p=self.p
        self.solid(0,0,w,.86,1.11,'Table')
        p.slab((0,.53,0),(w-.12,1.06,.72),self.ink,'Kraft',OAK)
        for j in range(int(w/.22)-1):
            p.slab((-w/2+.16+j*.22,.53,-.377),(.057,.92,.044),tint(self.ink,.17))
        p.slab((0,1.067,0),(w,.085,.864),'e9c497','Kraft',CORE)
        p.slab((w*.21,1.165,-.05),(.63,.103,.47),IRON)
        p.slab((w*.21,1.397,.043),(.6,.397,.064),'35485e',edge=CORE)
        p.slab((w*.21,1.397,.004),(.513,.31,.021),'64bdbc','Window')
        for i in range(3):
            p.slab((-w*.22,1.134+.051*i,0),(.51,.05,.32),PAPER[i],'Book',CREAM)
        self.board(sign,x,.692,z-.412,min(3.4,w-.24),.38,IRON)

    def screen(self,x,z,w,art=0):
        self.turn(x,z);p=self.p
        p.slab((0,1.66,0),(w,1.47,.113),IRON,'Kraft',OAK)
        p.slab((0,1.66,-.073),(w-.14,1.32,.043),'215759' if art!=3 else 'f4e5cd')
        p.slab((0,.91,-.15),(w,.054,.26),OAK,edge=CORE)
        for j in range(3):p.slab((.23+j*.17,.953,-.187),(.127,.034,.034),PAPER[j])
        p.local((x,1.63,z-.13),scale=(.73,.73,.73))
        (ledger,columns,signals,scales)[art](p)
        self.solid(0,-.044,w,.24,2.42);self.turn(0,0)

    def display(self,x,z,w=3.3,kind=0):
        self.turn(x,z);self.solid(0,0,w,.84,1.54,'Table');p=self.p
        p.slab((0,.43,0),(w-.26,.86,.64),self.ink,'Kraft',OAK)
        p.slab((0,.89,0),(w,.075,.84),OAK,edge=CORE)
        if kind==0:
            for j in range(9):
                h=.18+.061*j
                p.slab(((j-4)*w/10,.938+h/2,.055),(.156,h,.42),PAPER[j%8],'Book',WHITE)
        elif kind==1:
            for j in range(-2,3):
                v=j*w/5.75
                p.slab((v,1.066,.046),(.47,.26,.343),WHITE,edge=SHADE)
                p.slab((v,1.183,-.14),(.401,.072,.037),'568793')
                for side in (-1,1):p.beam((v+side*.281,1.2,0),(v,1.402,0),.056,'ad5239',depth=.49)
        else:
            p.local((x,.929,z));open_book(p,.73,RED,False)
            for k in (-1,1):p.disc((k*w*.314,.139,0),.182,.259,'ba7445','Kraft',8)
        self.turn(0,0)


def partition(r,x,z,w,word):
    # A framed, two-sided glazed partition with an open, navigable doorway.
    p=r.p;r.turn(x,z)
    for side in (-1,1):
        span=w*.5-1.01;u=side*(1.01+span*.5)
        p.slab((u,.447,0),(span,.894,.126),'c8ab89',edge=CORE)
        p.slab((u,1.577,0),(span,1.35,.034),'8eb7b9','Frost',CORE)
        for i in range(4):p.slab((side*(1.01+span*i/3),1.138,0),(.057,2.276,.162),IRON)
        r.solid(u,0,span,.165,2.3)
    p.slab((0,2.397,0),(w+.04,.277,.18),r.ink,edge=CORE)
    r.board(word,x,2.397,z-.121,2.74,.353,IRON)



def guangzhou_library(r):
    # With the door facing north, local +X is west and +Z is south.
    i,x,z=r.i,r.x,r.z
    bands=[('馆藏检索','密集书库'),('经典导读','循环教材'),('阅读角','赠刊阅览'),('教育与语言','哲学与社科'),
           ('自然科学','文学艺术'),('经济 · F','政法与历史'),('工具书与年鉴','外文原著'),('论文与数据','协作研习')]
    a,b=bands[i]
    if i in (0,1,2):
        r.board(a,-5.27,2.17,z-.21,3.61);r.board(b,5.38,2.17,z-.21,3.61)
    else:
        r.board(a,4.83,2.1,-z+.22,3.67,angle=180);r.board(b,0,2.16,z-.19,4.11)
    if i==0:
        r.counter(5.43,-z+3.5,5.13,'索书号检索')
        for j in range(4):
            r.shelf_bay(4.65+j*1.62,3.75,6.83,-90,5,'archive')
            r.p.slab((0,.04,-.216),(7.28,.057,.093),IRON)
            r.p.oval((2.76,1.01,-.247),.163,.163,.043,IRON,n=12)
            r.p.oval((2.76,1.01,-.252),.102,.102,.019,CREAM,n=10)
        for j in range(3):r.study(-4.63,-2.64+j*3.86,3.32,'pc')
        partition(r,6.75,-.38,7.49,'密集书库')
        r.shelf_bay(-9.37,-2.38,4.08,90)
    elif i==1:
        r.counter(5.21,-4.95,4.47,'教材回收 · 借阅')
        for j in range(3):
            r.shelf_bay(6.06,j*2.08+.31,5.98,0,4)
            r.study(-4.7,-4.92+4.28*j,3.47,'light',True)
        r.shelf_bay(-4.7,8.54,4.35,0,5);r.display(5.66,7.73,3.58,2)
    elif i==2:
        for k in range(5):r.shelf_bay(4.08+k*1.4,2.47,7.16,-90,3)
        for k in range(3):r.study(-4.71,-4.66+k*4.13,3.29,'light',True)
        r.display(6.25,-5.3,4.02,2)
        # Soft seats at the windows. A visitor sees the track between the uprights.
        for k in range(3):
            r.turn(8.7-k*2.82,7.98);r.solid(0,0,2.12,.782,.931,'Bench')
            r.p.slab((0,.263,0),(2.12,.488,.782),PAPER[k],'Kraft',CORE)
            r.p.slab((0,.719,.336),(2.12,.431,.129),PAPER[k],edge=CORE)
    elif i==7:
        for side in (-1,1):
            for row in range(2):
                for col in range(2):r.study(side*(3.41+col*3.11),-5.02+row*3.15,2.43,'pc')
        partition(r,5.74,1.41,7.82,'论文研讨室')
        r.study(5.72,4.64,3.93,'book',True);r.screen(5.72,z-.23,4.16,1)
        r.shelf_bay(-4.83,z-.48,4.48,0,4,'archive');r.study(-4.87,4.72,3.52,'light')
    else:
        for side in (-1,1):
            for row in range(3):
                xx=side*(3.32+row*1.75)
                r.shelf_bay(xx,-4.28,4.91,-90*side,4+(i+row)%2)
                if row<2 or side==1:r.shelf_bay(xx,3.46,4.55,90*side,5)
            r.study(4.36*side,7.48,3.95,'light')
        for j in range(3):r.study(9.11,-4.56+j*4.11,2.69,'pc' if i==5 else 'light')
        if i==5:
            r.turn(-9.42,-3.42,90)
            # Thirteen rods, the upper bead set above the divider.
            r.p.slab((0,1.37,0),(4.3,2.06,.2),'834532',edge=GOLD)
            for j in range(13):
                u=(j-6)*.302;r.p.rod((u,.48,-.158),(u,2.26,-.158),.02,CREAM,n=5)
                for k in range(6):r.p.disc((u,.56+k*.16+(.784 if k==5 else .202 if k>=j%5 else 0),-.185),.12,.13,GOLD,'Gold',8)
            r.p.slab((0,1.59,-.217),(4.27,.085,.242),OAK);r.solid(0,-.1,4.32,.522,2.4)


def foshan_library(r):
    i,x,z=r.i,r.x,r.z
    if i==0:
        # Quiet desks on the lake side and a small lecture room at the south-east corner.
        for side in (-1,1):
            for j in range(4):
                u=side*(4.21+4.53*j)
                for k in (-3.21,.44):r.study(u,k,3.24,'light',True)
        for j in range(3):r.shelf_bay(7.35+j*3.45,5.76,5.14,90,4,'archive')
        partition(r,-12.15,2.54,12.72,'学术报告厅')
        r.screen(-12.15,z-.283,5.62,1)
        for j in range(2):
            for k in range(8):r.chair(-16.17+k*1.14,4.42+1.52*j,180)
        r.board('悦习坊',-4.35,2.31,z-.227,3.11)
        r.study(-4.28,6.56,3.12,'book',True)
        r.counter(5.22,-6.19,5.52,'自修室 · 座位登记')
    elif i==1:
        r.counter(6.1,-5.52,6.12,'总服务台 · 借还咨询')
        for side in (-1,1):
            for k in range(3):r.shelf_bay(side*(4.3+k*3.15),4.75,5.71,90*side)
            for k in (-4.99,-.38,4.45):r.study(side*16.26,k,3.82,'light',True)
        for j in range(3):r.display(-4.64-3.71*j,-4.45,2.93,2)
        r.board('政法图书 · D',-6.5,2.11,z-.194,3.72);r.board('循环教材 · 税干赠书',6.57,2.11,z-.194,4.51)
    elif i in (2,3):
        for side in (-1,1):
            for j in range(5):
                x0=side*(4.11+j*2.57)
                for dz in (-4.41,4.24):r.shelf_bay(x0,dz,4.78,90*side,5)
            for j in range(3):r.study(side*17.69,-4.95+4.67*j,3.94,'light',True)
            if i==3:
                for j in range(3):
                    r.shelf_bay(side*(3.28+3.73*j),z-.346,3.56,0,7)
                    r.shelf_bay(side*(7.52+3.73*j),-z+.345,3.56,180,7)
            else:r.display(side*8.12,.02,3.83,1 if side<0 else 2)
        r.board('岭南风物 · 地方文献' if i==2 else '原版外文书墙',0,2.13,z-.18,4.09)
    elif i==4:
        for u in (-15.17,15.17):
            partition(r,u,.52,8.72,'厚积堂' if u>0 else '研讨室')
            for k in (3.23,6.98):r.study(u,k,4.34,'book',True)
            r.screen(u+2.68,-.052,2.86,3 if u>0 else 2)
            for j in range(2):
                for k in range(6):r.chair(u+(k-2.5)*1.03,-4.86+j*1.46,180)
            r.board('红棉厅' if u>0 else '云海厅',u,2.22,-z+.21,3.16,angle=180)
        for side in (-1,1):
            for k in range(3):
                u=side*(3.64+2.08*k)
                r.study(u,-z+1.76,1.86,'light')
                r.p.local((u,0,-z+1.76))
                r.p.slab((0,1.113,.49),(1.81,.675,.049),'759b92',edge=CORE)
                for d in (-1,1):r.p.slab((d*.906,1.08,0),(.044,.6,1.04),OAK,edge=CORE)
            r.study(side*6.04,4.18,4.82,'book',True)
            r.display(side*5.22,7.43,4.33,1)
        r.board('默识廊',4.62,2.16,-z+.17,3.11,angle=180)
        r.board('湖畔展览区',0,2.22,z-.162,3.84)


def stepped_class(r):
    x,z=r.x,r.z;i=r.i
    seminar=any(word in r.title for word in ('研讨','茶座','会谈','谈判','小组','会议','辩论','沙龙'))
    pc=any(word in r.title for word in ('数据','实训','电子','实验','媒体','智慧','数字','金融','创新'))
    read=any(word in r.title for word in ('阅览','自习','研习','研读'))
    if r.site.id=='Tongxin' and i:
        for side in (-1,1):
            u=side*10.66
            r.screen(u if side>0 else -8.86,z-.79,5.32 if side>0 else 3.39,(i+side)%4)
            r.board('湖景研习室' if side>0 else '教学工作坊',u,2.29,-z+3.38,3.31)
            for row in range(4 if side>0 else 3):
                for k in range(2 if side>0 else 1):
                    r.study(u+(k-.5)*3.14 if side>0 else -8.55,-z+5.33+row*3.72,2.72,'pc' if pc else 'light',seminar)
        return
    if read:
        r.shelf_bay(0,z-.39,min(x*.82,5.14),rows=5)
        for side in (-1,1):
            desk=min(3.2,x*.485)
            u=side*max(2.81,x*.412)
            if side<0:
                desk=min(desk,x-5.13)
                u=max(u,r.layout['stairX']+2.07+desk/2)
            for j in range(max(1,int((2*z-2.9)/2.95))):
                r.study(u,-z+3.14+j*2.93,desk,'light')
        if x>7.2:r.shelf_bay(x-.47,.16,min(6.71,z),-90)
        return
    r.screen(0,z-.22,min(5.94,x*.88),r.key%4)
    if seminar:
        for side in (-1,1):
            u=side*(min(5.18,max(2.9,x*.41)))
            desk=min(x*.48,4.66)
            if side<0:
                desk=min(desk,x-5.15)
                u=max(u,r.layout['stairX']+2.11+desk/2)
            r.study(u,.37,desk,'light',True)
            if desk>2.7:
                for k in (-1,1):r.chair(u+k*min(1.02,desk*.36),-.54,180)
        if z>=5.4:r.display(0,z-1.8,3.28,2)
        if x>9:r.shelf_bay(x-.5,0,4.5,-90,4)
        return
    if z>4.3:r.table(0,z-1.58,min(3.25,x*.47),'screen' if pc else 'desk')
    # Centre aisle and the front 1.7 m cross aisle reach every stair. The
    # left bay stops before the stairwell even in the narrow Lexue block.
    for side in (-1,1):
        limit=x-(4.47 if side<0 else .72)
        count=max(0,min(4,int((limit-1.14)/2.24)))
        rows=max(1,int((2*z-3.63)/2.14))
        for k in range(count):
            for j in range(rows):
                u=side*(2.61+k*2.42);v=-z+3.21+j*2.14
                r.study(u,v,2.057,'pc' if pc else 'book')
        if x>9.08:r.board('实训投影' if pc else '课程板书',side*x*.59,2.11,z-.21,2.67)



def canteen(r):
    counters={'FirstMeal':['肠粉','云吞','烧味','炖汤','糖水'],'SecondMeal':['煲仔饭','炒粉','蒸点','甜汤','凉茶'],
              'MealOne':['鲜粥','布拉肠','蒸包','米粉','烧腊'],'MealTwo':['双皮奶','陈皮红豆','小炒','甜水','卤味'],
              'MealThree':['三水河鲜','煲仔饭','叉烧饭','濑粉','老火汤'],'Mall':['豆浆','萝卜糕','凉茶','蒸饺','点心']}
    r.turn(0,0);p=r.p;x,z=r.x,r.z
    n=3 if x<7.5 else 5
    w=(2*x-4.85)/n
    start=-x+4.13
    for k in range(n):
        u=start+(k+.5)*w
        dye=INKS[(r.i+k)%len(INKS)]
        r.turn(u,z-.75);r.solid(0,0,w-.043,1.43,2.47,'Table')
        p.slab((0,1.18,.48),(w-.047,2.36,.26),tint(dye,.37),edge=CORE)
        p.slab((0,.49,-.11),(w-.052,.97,.95),dye,'Kraft',OAK)
        p.slab((0,1.002,-.114),(w-.013,.092,1.18),'e7d7b6','Card',CORE)
        for sign in (-1,1):
            p.slab((sign*(w/2-.094),1.53,-.55),(.064,1.03,.077),IRON)
            p.slab((sign*w*.201,1.091,-.216),(w*.339,.079,.449),IRON,edge=CREAM)
            for j in range(4):
                p.disc((sign*w*.201+(.49-j%2)*w*.137,1.139,-.3+j//2*.175),.091,.051,PAPER[(j+k)%8],n=6)
        p.slab((0,1.598,-.54),(w-.179,.047,.49),WHITE,edge=SHADE)
        p.slab((0,2.184,-.083),(w-.074,.41,1.29),dye,edge=CORE)
        word=counters[r.site.id][(k+r.i)%5]
        r.board(word,u,2.166,z-1.5,w-.152,.41,dye)
    for side in (-1,1):
        for k in range(max(0,int((x-(4.07 if side<0 else .3)-1.07)/2.62))):
            for j in range(max(1,int((z*2-3.16)/3.52))):
                r.study(side*(2.63+k*2.73),-z+3.08+j*3.48,2.11,'meal',z>5)
    if x>7.14:
        r.turn(x-.58,-z+1.51);r.solid(0,0,.81,1.07,1.32)
        p.slab((0,.605,0),(.77,1.21,1.04),IRON,edge=CORE)
        for k in range(5):p.slab((-.39,.47+.135*k,0),(.043,.054,.923),WHITE)


def exhibits(r):
    i=r.i;x,z=r.x,r.z
    # Dated history, a scale model and an archive table leave a central view.
    years=('1983   广东财经学院','1985   广东商学院','2000   三水办学','2013   广东财经大学')
    history=r.site.id=='Tongde'
    for side in (-1,1):
        u=side*max(2.84,min(x*.415,6.42))
        for k in range(2 if z>5.02 else 1):
            v=(-z+3.44+k*4.36) if z>5.02 else .57
            r.display(u,v,min(3.61,x*.438),(k+i+(side>0))%3)
        word=years[(i*2+(side==1))%4] if history else ('创意样本' if side<0 else '项目成果')
        width=min(4.48,x*.62)
        r.turn(u,z-.24);p=r.p
        p.slab((0,1.412,0),(width,2.11,.185),WHITE,edge=OAK)
        r.solid(0,0,width,.217,2.47)
        for j in range(8):
            v=(j-3.5)*width/9;h=.42+.085*((r.key+j*5)%8)
            p.slab((v,.69+h/2,-.117),(width/10,h,.043),PAPER[(i+j)%8],edge=SHADE)
            for k in range(2):p.slab((v,.842+k*.15,-.145),(width*.074,.069,.018),WHITE)
        r.board(word,u,2.165,z-.391,width,.472)
    if x>8:
        r.board('广财校史' if history else '学生创作',0,2.18,z-.282,2.81,.492,IRON)
        r.display(0,z-1.83,3.19,1)


def lounge(r):
    x,z=r.x,r.z;p=r.p
    if r.i==1 and r.site.form=='house':
        for j in range(5):
            u=(j-2)*1.04;r.turn(u,z-.71)
            p.slab((0,.571,0),(.96,1.142,.934),'e4e2d5','Kraft',CORE)
            p.oval((0,.536,-.501),.331,.331,.062,IRON,n=16)
            p.oval((0,.536,-.514),.245,.245,.021,'5b8894','Frost',16)
            p.slab((.136,.97,-.49),(.49,.111,.037),NAVY)
            r.solid(0,0,.98,1.1,1.156)
        for j in range(3):
            u=x-1.61-j*1.11;r.turn(u,.42)
            p.rod((0,1.99,-1.09),(0,1.99,1.09),.031,IRON,n=6)
            for d in (-1,1):p.rod((0,0,d*1.09),(0,1.99,d*1.09),.031,IRON,n=6)
            p.slab((0,1.45,.23),(.086,1.16,1.17),PAPER[j],'Kraft',WHITE)
            r.solid(0,0,.24,2.21,2)
        r.board('自助洗衣',0,1.88,z-.189,2.93)
        return
    r.counter(0,z-1.46,min(x*.84,5.33),'楼栋服务' if r.site.form=='house' else '来访登记')
    if x>6.14:
        for side in (-1,1):
            u=side*min(x-1.71,max(3.01,x*.511))
            if side<0:u=-min(abs(u),x-4.85)
            if abs(u)<2.24:continue
            r.turn(u,-.55);r.solid(0,0,2.43,.91,.86,'Bench')
            p.slab((0,.262,0),(2.43,.465,.91),r.ink,edge=CORE)
            p.slab((0,.737,.39),(2.43,.495,.165),tint(r.ink,.23),edge=CORE)
            for k in (-1,0,1):p.slab((k*.742,.499,-.041),(.704,.142,.71),tint(r.ink,.341),edge=CORE)
            if z>4.88:
                r.turn(u,-1.79);p.slab((0,.448,0),(1.727,.082,.652),OAK,edge=CORE)
                for d in (-1,1):p.slab((d*.69,.217,0),(.087,.432,.58),IRON)
                r.solid(0,0,1.734,.656,.491,'Table')
        r.shelf_bay(x-.347,.178,min(3.33,z),-90,4)


def court(r):
    p=r.p;z=r.z-1.72
    r.turn(0,z);r.solid(0,0,7.56,1.04,1.23,'Table')
    p.slab((0,.59,0),(7.4,1.16,.96),'844235','Kraft',KRAFT)
    p.slab((0,1.191,0),(7.56,.076,1.04),'bd8651',edge=CORE)
    for j in range(-8,9):p.slab((j*.409,.602,-.494),(.056,.91,.058),'c79866')
    for k in (-1,0,1):r.chair(k*2.36,z+.935)
    r.board('模拟法庭',0,2.227,r.z-.173,4.27,.537,'99372e')
    for d in (-1,1):
        r.table(d*3.22,.37,3.06,'desk')
        for k in range(3):
            r.chair(d*(1.83+1.38*k),-1.07,180)
            r.chair(d*(1.83+1.38*k),-2.614,180)


def arena(r):
    p=r.p;x,z=r.x,r.z
    if r.i:
        for j in range(38):
            if j%10 in (0,9):continue
            u=(j-18.5)*.83
            r.turn(u,-z+2.51); r.solid(0,0,.61,.595,.891,'Bench')
            p.slab((0,.224,0),(.47,.448,.53),IRON)
            p.slab((0,.461,0),(.61,.09,.609),PAPER[j%3],edge=CORE)
            p.slab((0,.681,-.264),(.61,.438,.079),PAPER[j%3],edge=CORE)
        return
    r.turn(2.02,.06); w=24.1;d=11.05
    for j in range(30):p.slab((0,.014,(j-14.5)*d/30),(w,.025,d/30-.01),('eac287','e4b475')[j%2],'Kraft',OAK)
    p.slab((0,.035,0),(.061,.013,d),WHITE);p.ring((0,.042,0),1.54,.058,.012,WHITE,n=40)
    p.disc((0,.042,0),1.31,.012,r.ink,n=32)
    for sign in (-1,1):
        p.slab((0,.038,sign*d/2),(w,.012,.071),WHITE)
        p.slab((sign*w/2,.038,0),(.068,.012,d),WHITE)
        p.slab((sign*(w/2-2.04),.041,0),(4.014,.012,3.61),r.ink)
        p.ring((sign*(w/2-4.05),.053,0),1.44,.052,.014,WHITE,n=28)
        p.ring((sign*(w/2-.65),.054,0),4.72,.052,.017,WHITE,n=40,start=90 if sign>0 else -90,end=270 if sign>0 else 90)
    for sign in (-1,1):
        r.turn(2.02+sign*12.08,.06,sign*90);basket(p,3.05);r.solid(0,.34,.49,.55,3.42)
        r.turn(2.02+sign*3.2,z-.46);p.slab((0,.38,0),(5.67,.133,.64),OAK,edge=CORE)
        for j in (-2,0,2):p.slab((j,.19,0),(.132,.38,.53),IRON)
        r.solid(0,0,5.67,.64,.46,'Bench')
    r.turn(0,0)
    for j in range(13):
        u=(j-6)*3.04
        p.beam((u,6.21,-z),(u,6.21,z),.098,IRON)
        for k in range(-6,6):
            p.beam((u,6.21+(k%2)*.775,k*z/6),(u,6.21+((k+1)%2)*.775,(k+1)*z/6),.061,IRON)
        for v in (-3.1,3.1):p.slab((u,6.17,v),(.67,.082,.93),'fff2ba','Lamplight')
    r.board('主队   32     08:24     30   客队',2.02,4.644,z-.27,6.53,1.17,IRON)


def counter(r):
    # Clinic dispensary, parcel pigeonholes and the west shop have distinct contents.
    p=r.p
    clinic=r.site.room=='clinic'
    post=r.site.room=='parcel'
    centre=1.36 if r.site.id=='Shop' else 0
    r.turn(centre,r.z-.46)
    p.slab((0,1.31,0),(6.31,2.6,.54),'51625e' if clinic else '996344',edge=CORE)
    r.solid(0,0,6.31,.54,2.61)
    for j in range(5):
        for i in range(9):
            x,y=(i-4)*.677,.34+j*.494
            ink=('e5c18d','ce8b4d','e3a96c')[(i+j)%3] if post else ('f5ebd7','9dcbb8','aac3d0')[j%3]
            if post and (i+j*3)%7==0: continue
            p.slab((x,y,-.32),(.59,.402,.115),ink,edge=CORE)
            if post:
                p.slab((x,y,-.382),(.074,.401,.01),'bd8147')
            p.slab((x-.103,y,-.395),(.207,.085,.01),NAVY if clinic else CREAM)
    r.turn(centre,r.z-1.84)
    p.slab((0,.56,0),(5,1.12,.75),'488681' if clinic else 'd39d61',edge=CORE)
    p.slab((0,1.15,0),(5.12,.06,.89),WHITE,edge=CORE)
    r.solid(0,0,5.12,.89,1.18,'Table')
    if clinic:
        for sign in (-1,1):
            for j in range(3):
                r.chair(sign*5.14,(-2.96 if sign<0 else -.79)+j*.79,90*sign)
    elif not post:
        r.shelf(5.33,-.24,2.4,90,3)


def furnish(book,s,root):
    levels=section(s)
    for i,title in enumerate(levels['titles']):
        r=Floor(book,s,root,levels,i)
        r.lighting()
        if s.id=='Books': guangzhou_library(r)
        elif s.id=='Library': foshan_library(r)
        elif s.id=='Gymnasium':arena(r)
        elif s.room=='canteen':canteen(r)
        elif s.room in ('parcel','shop','clinic') and i==0:
            counter(r)
            r.board({'clinic':'取药窗口','parcel':'校内寄递','shop':'游学超市'}[s.room],1.36 if s.id=='Shop' else 0,2.32,r.z-.83,3.69)
        elif s.id=='Shop':
            r.shelf_bay(1.61,r.z-.42,5.72,0,4)
            r.display(2.92,-.09,2.74,2)
            r.board('旧书交换',1.61,2.13,r.z-.61,3.12)
        elif '模拟法庭' in title:court(r)
        elif '展' in title or '旧书' in title or title=='数智体验厅':exhibits(r)
        elif ('洗衣' in title or '门厅' in title or '客厅' in title or '窗口' in title or
              title in ('接待前厅','办事大厅','茶歇与会客厅','咨询室')):lounge(r)
        else:stepped_class(r)
    return levels
