"""GDUFE public floors. Layout, guard rails and the player's routes share this section."""
from __future__ import annotations
import json
from dataclasses import replace
from math import ceil, cos, sin, pi
from campus_plan import RESOURCES
from campus_facades import BASE, LOBBY, WALL, shell, sides, windows
from craft import CORE, CREAM, KRAFT, GOLD, NAVY, tint

# Use public spaces only. Housing towers keep the residential storeys above the common rooms.
FLOORS = {
    'Books': ['密集书库与检索台','西区循环教材 · 东区经典导读','赠刊阅览区','综合图书 · 教育语言',
              '文艺与自然科学','政法历史与经济','外文书与年鉴','论文写作与数字学习'],
    'Library': ['自修室 · 悦习坊 · 报告厅','总服务台 · 政法与教材','文学艺术 · 经管与地方文献',
                '外文书墙 · 经典导读','厚积堂 · 默识廊 · 视听室'],
    'Tongxin': ['共享门厅与作品展','通识教室 · 临湖连廊','小组研讨室','数字实验室','案例讨论室','湖景自习室'],
    'Houde': ['办事大厅','校区记忆展','研讨室','会议室','阅览室'],
    'Hotel': ['接待前厅','茶歇与会客厅','会议厅'],
    'SouthStudy': ['明德门厅','研讨室','自习室','会议厅'],
    'Tongde': ['校史展厅','榴园旧物展','档案阅览室','校友会客厅'],
    'Debate': ['模拟法庭','庭审观摩室','案卷研读室','法律诊所课堂','辩论研讨室'],
    'Industry': ['产教成果展','商务实训室','数据实验室','项目路演厅','沙盘教室','创新工作室','创业研讨室'],
    'IndustryB': ['数智体验厅','项目路演厅','研讨室','设计工作室','商务实训室','数字实验室','成果展廊'],
    'Business': ['经管实验室','会计实训室','商务谈判室','金融实验室','创新工作坊'],
    'Gymnasium': ['比赛场 · 替补席','二层观赛廊'],
    'Gongxue': ['阶梯教室','会计课堂','案例研讨室','智慧教室','自习室','学术报告厅'],
    'Lixue': ['一教大教室','经济学课堂','小组研讨室','智慧教室','窗边自习室'],
    'Duxing': ['二教大教室','模拟法庭','案卷阅览室','实训教室','研讨室'],
    'Tuoxin': ['实验教学大厅','数据分析室','电子实验室','作品展厅'],
    'Service': ['综合窗口','咨询与会谈室','社团工作室'],
    'YouweiNine': ['有为讲堂','书院茶座','朋辈研习室'],
    'Youwei': ['书院门厅','读书沙龙','手作工坊'],
    'Clinic': ['导诊与取药','健康宣教室','咨询室'],
    'Shop': ['货架与收银台','文具与旧书交换'],
    'Mail': ['快递架与取件台'],
    'Mall': ['沿湖小吃街','沁湖茶座'],
    'FirstMeal': ['榴园早餐档','粤式小炒'],
    'SecondMeal': ['荔景风味档','广式茶点'],
    'MealOne': ['早餐档','烧味与汤粉','自选餐厅'],
    'MealTwo': ['风味档','糖水茶座','自选餐厅'],
    'MealThree': ['热菜档','砂锅与煲仔饭','毕业聚餐区'],
}
TEACHING = ['课程教室','小组研讨室','多媒体教室','静音自习室','案例分析室','学术报告厅']
INKS = ['225763','a44230','43766d','b36d38','415879','795772']
WHITE, SHADE, OAK, IRON = 'fff8dd','bba888','ba8154','344956'
PITCH = 3.04
LANE = 1.62

def section(s):
    titles = FLOORS.get(s.id)
    if titles is None:
        if s.form == 'house':
            titles = ['宿舍公共客厅','共享洗衣间与晾衣廊','楼层自习室']
        elif s.form == 'teaching':
            titles = TEACHING[:s.floors]
        else:
            raise ValueError(s.id)
    if not 1 <= len(titles) <= s.floors: raise ValueError(s.id)
    z0 = s.d/2 - min(s.d-2.55, 4.96)
    z1 = s.d/2 - 1.98
    levels = [round(BASE+.008 if i==0 else BASE+LOBBY+PITCH*(i-1),4) for i in range(len(titles))]
    # The raked library piers widen into the corner by the second landing.
    stair_x=-s.w/2+(2.56 if s.id=='Books' else 2.01)
    if s.id=='Shop': z0,z1=-.99,1.26
    return dict(site=s.id,titles=titles,heights=levels,stairX=round(stair_x,4),
                startZ=round(z0,4),endZ=round(z1,4),lane=LANE,
                growX=1.28 if s.id=='Books' else 0,growZ=.24 if s.id=='Books' else 0,
                ceiling=round(BASE+LOBBY+PITCH*(len(titles)-1),4))


def write_sections(plan,data):
    (RESOURCES/(plan.name+'Floors.json')).write_text(json.dumps({'buildings':data},ensure_ascii=False,indent=2)+'\n', encoding='utf-8',newline='\n')
    print(plan.name, len(data),'buildings',sum(len(s['titles']) for s in data),'public floors',flush=True)


def ground(book,s,root,upper,ink):
    # Keep the common casing and the real two-leaf opening on the street.
    # The first suspended slab is cut around the stairwell below.
    shell(book,replace(s,form='admin' if s.form in ('library','gym') else s.form, floors=1,
                       room='lounge' if s.room=='basket' else s.room),root,upper,ink,False)


def envelope(book,s,root,p,ink):
    ground(book,s,root,p,ink)
    height = BASE+LOBBY+(s.floors-1)*PITCH
    visible = len(section(s)['titles'])
    for i,(x,z,a,w) in enumerate(sides(s)):
        p.local((x,0,z),(0,a,0))
        for j in range(1,s.floors):
            base=BASE+LOBBY+(j-1)*PITCH
            windows(p,-w/2,w/2,base,PITCH,ink,11*j+3*i,tall=s.form not in ('house','college'),
                    clear=j<visible,narrow=s.form=='house')
            if i in (0,2):
                p.slab((0,base+.04,-.102),(w+.08,.135,.21),ink.reveal,'Card',ink.shade)
        if s.floors>1:
            book.block((x*(1-WALL/s.w),BASE+LOBBY,z*(1-WALL/s.d)),w,WALL,(s.floors-1)*PITCH,a,parent=root)
    p.local()
    if visible<s.floors:
        y=BASE+LOBBY+PITCH*(visible-1)
        p.slab((0,y+.052,0),(s.w-.33,.104,s.d-.33),WHITE,edge=SHADE)
        book.block((0,y,0),s.w,s.d,height-y,parent=root)
    return height


def rail(p,a,b,dye=IRON):
    length=sum((a[i]-b[i])**2 for i in range(3))**.5
    def point(t,h):return tuple(a[k]+(b[k]-a[k])*t+(h if k==1 else 0) for k in range(3))
    for h,r,c in ((.995,.041,OAK),(.22,.016,dye),(.67,.016,dye)):
        p.rod(point(0,h),point(1,h),r,c,'Kraft',6)
    n=ceil(length/.73)
    for j in range(n+1):p.rod(point(j/n,.01),point(j/n,.99),.024,dye,n=5)


def stair(book,p,s,layout,i,accent):
    x,a,b=layout['stairX'],layout['startZ'],layout['endZ']
    rise=(layout['heights'][i+1]-layout['heights'][i])*.5
    n=ceil(rise/.18)
    # Each frame starts at the lower end. The collision ramp follows the
    # nosings, so even short analogue steps climb without vertical bobbing.
    for k in range(2):
        cx=x+LANE*(k-.5);z0,z1=(a,b) if k==0 else (b,a)
        y=k*rise
        for j in range(n):
            z=z0+(z1-z0)*(j+.5)/n
            h=y+rise*(j+1)/n
            p.slab((cx,h-.066,z),(LANE-.032,.132,(b-a)/n),('e9ddc5','f3ebd8')[j%2],'Card',SHADE)
            p.slab((cx,h+.003,z-(z1-z0)*.405/n),(LANE-.098,.006,.033),accent if j in (0,n-1) else 'af996f')
        book.block((cx,y,(a+b)*.5),LANE,b-a,rise,180*k,'Ramp',p,rise)
        for sign in (-1,1):
            px=cx+sign*(LANE/2-.05)
            rail(p,(px,y+.103,z0),(px,y+rise+.046,z1))
            p.beam((px,y-.02,z0),(px,y+rise-.105,z1),.123,accent)
    depth=s.d/2-WALL-.05-b
    p.slab((x,rise-.071,b+depth*.5),(LANE*2,.142,depth),'e9ddc5','Card',SHADE)
    book.block((x,rise-.142,b+depth*.5),LANE*2,depth,.142,role='Deck',parent=p)
    # No side entry into a flight and no shortcut across the central rail.
    for dx in (-LANE,0,LANE):
        book.block((x+dx,0,(a+b)*.5),.093,b-a,2*rise+1,role='Rail',parent=p)
    # The outside stringer also encloses the cut on the cantilevered floors.
    outer=x-LANE-.025
    p.slab((outer,rise,(a+b+depth)*.5),(.075,2*rise,b+depth-a),'dbcbb6',edge=SHADE)
    book.block((outer,0,b+depth*.5),.092,depth,rise*2+.05,parent=p)
    if s.id=='Books':
        p.slab((x,rise,b+depth-.014),(LANE*2,2*rise,.063),'dbceb6',edge=SHADE)
        book.block((x,0,b+depth-.014),LANE*2,.071,2*rise,parent=p)
    xx=x+LANE+.05
    p.slab((xx,rise,b+depth*.5),(.092,2*rise,depth),'d5c6a9',edge=CORE)
    p.slab((xx-.056,rise+1.27,b+depth*.5),(.026,.28,depth-.19),accent)
    book.block((xx,0,b+depth*.5),.095,depth,rise*2+.05,parent=p)
    # Casing on the long edge prevents a walk underneath or over a balustrade.
    p.slab((xx,1.28,(a+b)*.5),(.085,2.56,b-a),tint(accent,.5),'Kraft',CORE)
    for j in range(6):
        p.slab((xx-.061,1.27,a+(b-a)*(j+.5)/6),(.054,2.54,.047),accent)
    # A folded directional arrow on the approach, clear of the front corridor.
    for sign in (-1,1):
        p.beam((x-LANE/2,.024,a-.185),(x-LANE/2+sign*.19,.024,a-.43),.051,accent)
    p.slab((x-LANE/2,.024,a-.49),(.061,.011,.56),accent)


def paving(book,p,s,layout,i,accent):
    x,z=s.w/2-WALL,s.d/2-WALL
    cut=layout['stairX']+LANE+.107
    a=layout['startZ']
    def panel(l,r,front,back,tone):
        if r<=l or back<=front: raise ValueError(s.id)
        w,d=r-l,back-front;cx,cz=(l+r)/2,(front+back)/2
        if i:
            p.slab((cx,-.078,cz),(w,.156,d),tone,'Kraft','b09875',WHITE)
            book.block((cx,-.156,cz),w,d,.156,role='Deck',parent=p)
        else:
            p.slab((cx,-.004,cz),(w,.008,d),tone,'Kraft',CORE)
            book.block((cx,-.008,cz),w,d,.008,role='Deck',parent=p)
        for j in range(1,ceil(w/1.24)):
            p.slab((l+j*1.24,.001,cz),(.009,.002,d),'c6b59f')
        for j in range(1,ceil(d/1.24)):
            p.slab((cx,.0025,front+j*1.24),(w,.002,.008),'c6b59f')
    stone=('eee6d6','f4e5ca','eae5d9')[i%3]
    if i==0: panel(-x,x,-z,z,stone)
    else:
        panel(-x,cut,-z,a,stone)
        if s.id=='Tongxin':
            panel(cut,-6.64,-z,z,stone); panel(6.64,x,-z,z,stone)
            panel(-6.64,6.64,-z,-z+3.15,'e2c59d')
            rail(p,(-6.64,0,-z+3.1),(6.64,0,-z+3.1))
            book.block((0,0,-z+3.1),13.28,.12,1.04,role='Rail',parent=p)
        elif s.id=='Gymnasium':
            panel(cut,x,-z,-z+3.35,'ddb887');panel(cut,cut+1.32,-z+3.35,z,stone)
            rail(p,(cut+1.29,0,-z+3.31),(x,0,-z+3.31));rail(p,(cut+1.29,0,-z+3.31),(cut+1.29,0,z))
            book.block(((x+cut+1.3)/2,0,-z+3.31),x-cut-1.3,.103,1.04,role='Rail',parent=p)
            book.block((cut+1.29,0,1.65),.103,2*z-3.29,1.04,role='Rail',parent=p)
        else:panel(cut,x,-z,z,stone)
        # Barrier protects the unused half of the stairwell on the last floor.
        if i==len(layout['heights'])-1:
            cx=layout['stairX']-LANE/2
            rail(p,(cx-LANE/2,0,a),(cx+LANE/2,0,a))
            book.block((cx,0,a),LANE,.088,1.04,role='Rail',parent=p)
            if s.id=='Books':
                rail(p,(layout['stairX']-LANE,0,a),(layout['stairX']-LANE,0,z))
                book.block((layout['stairX']-LANE,0,(a+z)/2),.1,z-a,1.04,role='Rail',parent=p)
                rail(p,(layout['stairX']-LANE,0,z),(cut,0,z))
                book.block((layout['stairX'],0,z),2*LANE,.1,1.04,role='Rail',parent=p)
            rail(p,(cut-.051,0,a),(cut-.051,0,z))
            book.block((cut-.051,0,(z+a)/2),.094,z-a,1.04,role='Rail',parent=p)
    # Continuous line linking the entrance to the stairs. Two narrow brass
    # inlays distinguish the western and eastern campus paper stocks.
    for k,c in ((-.117,accent),(.115,GOLD)):
        p.slab((0,.006,-z+.79+k),(x*2-.34,.005,.052),c)
    if not (i and s.id in ('Gymnasium','Tongxin')):
        for dx in (-.78,.78):p.slab((dx,.009,0),(.044,.004,2*z-.29),accent)
    if i+1<len(layout['titles']): stair(book,p,s,layout,i,accent)
