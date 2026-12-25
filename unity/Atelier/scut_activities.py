"""Original campus walks. Start at a printed poster and find a named exhibit.
Each station is composed in scene space. Never infer floors from world XZ.
"""
from math import cos,sin,radians
import shapely as sh
from campus_plan import box_at
from scut_levels import STEEL,INK,CLAY,EDGE
from scut_notices import poster,beacon


# A poster site, workshop, walk title, print, destination floor and a short
# observation. The last three strings appear on the hands-on activity card.
TOWN=[
 ('SouthPlaza','图书馆之夜','第八层的光','book','Library',8,
 '从文雅广场进图书馆。沿右边楼梯上八层，在报告厅找一枚金色纸签。',
 '熄灯前，最后一排还留着一把空椅。你坐下来，彩色砖屏把晚霞切成了一页页书签。',
 '哪一种窗外的构件，把光分成一道道竖影？','弧形砖屏','玻璃扶手'),
 ('Arbor','音乐社','钢琴旁的空座','concert','Music',1,
 '去音乐厅一层，绕过观众席，在三角钢琴旁认一认乐器的细节。',
 '演出还没开始。你把遗落在琴凳上的场刊摆正，扉页上写着全体演奏者的名字。',
 '钢琴上方用细杆撑起的是什么？','谱架','琴盖'),
 ('Plaza','设计协会','桥梁模型征集','wing','B1',2,
 '在 B1 二层的产品模型室，给桌边的纸桥样品补上一件构件。',
 '最后一根斜杆归位，两片纸终于能独自站立。你把成品留给下一组同学试验。',
 '斜杆能把四边形框架分成什么？','两个三角形','两个圆形'),
 ('Boxue','建筑学社','檐下看木作','art','Renhou',2,
 '绕琴湖走到仁厚里。登上二层的木构展廊，在天井外寻找记录牌。',
 '隔着木格窗，水声从天井传来。你把瓦口和木柱画在同一张速写纸上。',
 '站在二层向下看，院子中间是什么？','一座球架','露天庭院'),
 ('Bridge','电创社','给波形拍张照','wing','B5',2,
 '到 B5 二层信号实验室，找一张能看见曲线的演示台。',
 '屏幕上的曲线绕了一圈回到原位。记录本上第一次有了整齐的周期。',
 '哪件仪器的屏幕在显示波形？','示波器','显微镜'),
 ('Center','美食社','一盅两件','art','Meal1',2,
 '到第一饭堂的二层早茶档，在蒸笼和茶杯之间找到当天的纸签。',
 '你把最后一只虾饺夹给了同桌。托盘底下压着一张下次再来的手写邀约。',
 '茶点档口的招牌里有哪一种？','咖啡','叉烧包'),
 ('NorthGate','湖畔读书会','窗边的晚自习','book','E1',7,
 '去 E1 七层琴湖书房，在书桌边找一处适合做读书笔记的位置。',
 '灯罩下有一张无名便签。你在背面写下今天读到的好句，夹回原处。',
 '桌面上给书页补光的是什么？','阅读灯','比分牌'),
 ('Court','篮球社','加时前两分钟','basket','Arena',2,
 '从球场到体育馆，走上二层观众席，抬头看看对面的记分牌。',
 '欢呼声还停在最后一次传球上。你替场边的记录员核对了比分。',
 '记分牌上领先的一方多拿了几分？','两分','三分')]

INTERNATIONAL=[
 ('Plaza','图书馆导读','沿着中庭读一本书','book','Stacks',4,
 '走到中轴草坪尽头的 E3 图书馆，沿开敞中庭上四层，寻找国际特藏室旁的纸签。',
 '玻璃栏杆把书架映成两排，向下望还能看见咖啡座。一本岭南旧影在这里找到了读者。',
 '从四层回廊可俯瞰哪处空间？','中庭','露天球场'),
 ('ReadingTerrace','实验开放日','圆窗观测计划','art','D3',5,
 '从钟楼旁的砖拱进 D3，上五层圆窗观测廊，看看沿途的楼梯。',
 '圆窗把钟楼和天空一起装进了取景框。你把纸上第一条弧线描得很慢。',
 '楼梯旁最显眼的洞口是什么形状？','三角形','圆形'),
 ('Core','智造社','屋顶种植日志','wing','D1',5,
 '去 D1，经过四层工程展厅，再上一段楼梯，到露天花园的花架下。',
 '风从透空的木架上穿过。你给花槽添了一块日期牌，又把水壶放回了阴影里。',
 '花架的顶部由什么组成？','一排木格栅','整面砖墙'),
 ('Chime','船模社','纸船的吃水线','boat','B1a',3,
 '寻找西南侧 B1a 的三层海洋工程展，给纸船模型检查风帆。',
 '你用一小段细线固定了风帆。桌子没有海浪，船头却已经朝着湖面了。',
 '船模上迎风的白色薄片是什么？','船锚','帆'),
 ('D5Dining','双创工坊','折出一双翅膀','wing','Create',1,
 '去 E5 双创中心一层的试飞工坊，看看两侧纸翼为什么需要对称。',
 '第一次试飞只滑出去半张桌子。折齐两侧机翼后，纸飞机稳稳穿过了圆庭。',
 '若希望纸飞机直飞，先检查哪一项？','左右机翼是否对称','纸的颜色'),
 ('Bus','医学科普社','把世界放大','art','C1',3,
 '从校巴站出发，过桥去 C1 三层的仪器示教室，寻找装有小镜头的观察台。',
 '在微缩的世界里，一片纸也有山谷。你把看到的纤维纹理画进观察本。',
 '这里用于放大观察的仪器是哪种？','示波器','显微镜'),
 ('NorthYard','咖啡角','临湖的一张小桌','boat','Cafe',2,
 '回到北岸的湖边小店。上二层，在茶座里找一处窗边的位置。',
 '杯沿印着湖水的颜色。你把回程车票夹进书里，决定沿长廊再散一步。',
 '小店的点单牌上写着哪种饮品？','手冲咖啡','酸梅汤'),
 ('NorthGate','篮球社','决胜一投','basket','Arena',2,
 '前往 D6 体育馆，沿场边楼梯上二层，到观众席寻找记分牌。',
 '最后两分钟，球鞋与地板摩擦的声音从场上传到看台。你记下了这一刻的比分。',
 '记分牌上的主队得分是多少？','39','42')]


def roll(town):return TOWN if town else INTERNATIONAL


def activity_at(floor):
    """Install the brass ticket stand on the edge of a clear, reachable aisle."""
    h=floor.h
    for index,row in enumerate(roll(h.town)):
        if row[4]!=h.key or row[5]!=floor.i+1:continue
        # Look for a free space next to an exhibit, never in a stair mouth.
        walkable=floor.base.buffer(-.336,join_style='mitre')-h.well.buffer(.439)
        if floor.taken:walkable=walkable-sh.union_all(floor.taken).buffer(.391)
        aim=sh.Point(*h.aims[2*floor.i:2*floor.i+2])
        choices=[]
        for j in range(-int(h.z*2)+2,int(h.z*2)-1):
            z=j*.5
            for k in range(-int(h.x*2)+2,int(h.x*2)-1):
                x=k*.5
                if abs(x)<.979 or z< -h.z+2.61 or not sh.contains_xy(walkable,x,z):continue
                if not floor.valid(x,z,.763,.49,0,.173):continue
                for angle in (0,90,-90,180):
                    a=radians(angle);u=x-1.26*sin(a);v=z-1.26*cos(a)
                    if not walkable.contains(sh.LineString([(u,v),(x,z)])):continue
                    if h.well.distance(sh.Point(u,v))<.83:continue
                    side=-1 if h.key in ('Library','Music','D1','D3','B1a','Arena','Stacks') else 1
                    centre=sh.Point(side*min(3.33,h.x*.53),h.z*.187)
                    if h.key=='Arena':centre=sh.Point(-h.x+1.37,-h.z+2.76)
                    if h.key=='Music':centre=sh.Point(-2.481,.669)
                    if h.key=='Stacks':centre=sh.Point(7.36,-3.821)
                    # Prefer a direct, unobstructed line to the reserved doorway.
                    score=centre.distance(sh.Point(x,z))+.61*abs(angle)/90
                    if not walkable.covers(sh.LineString([(u,v),aim])):score+=3.08
                    choices.append((score,x,z,angle,u,v))
        if h.key=='Cafe':
            # Mount the small notice on the beverage counter, leaving both
            # chairs and the only path alongside the stair well untouched.
            p=h.book.part('Ticket_'+row[0],(0,1.426,h.z-1.619),parent=floor.p)
            p.slab((0,0,0),(.821,.339,.073),'f9d587','Book',EDGE)
            h.label(p,'寻迹  '+str(index+1).zfill(2),0,.004,-.053,.147,INK)
            h.guide.stops.append(dict(key=row[0],part=p.name,site=h.key,level=floor.i+1,x=0,z=h.z-2.863,
                                      action=row[8],options=[row[9],row[10]],answer=index%2))
            continue
        if not choices:raise ValueError('No activity stand in '+h.key)
        _,x,z,angle,u,v=min(choices)
        def lift(u,v):
            if floor.stage and floor.stage[0].covers(sh.Point(u,v)):return floor.stage[1]
            return 0
        p=h.book.part('Ticket_'+row[0],(x,lift(x,z),z),(0,angle,0),floor.p)
        beacon(p)
        h.book.block((0,0,0),.72,.467,1.538,parent=p)
        h.label(p,'寻迹  '+str(index+1).zfill(2),0,1.069,-.057,.123,INK)
        h.label(p,'寻迹  '+str(index+1).zfill(2),0,1.069,.057,.123,INK,180)
        h.guide.stops.append(dict(key=row[0],part=p.name,site=h.key,level=floor.i+1,x=u,z=v,lift=lift(u,v),
                                  action=row[8],options=[row[9],row[10]],answer=index%2))


def displays(st):
    for index,row in enumerate(roll(st.town)):
        site,heading,title,kind,dest,level,hint,body,*_=row
        pos=st.near(site,1.596,1.086,True,.007,index%2)
        if not pos:raise ValueError('No poster position for '+site)
        x,z,yaw=pos
        p=st.prop('Poster',x,z,1.602,1.092,yaw)
        c=(STEEL,CLAY,'255371','8a4838','356a69','85484d','346485','af512e')[index]
        poster(p,kind,c)
        st.b.block((0,.013,0),1.427,.834,2.398,parent=p)
        st.g.label(p,title,0,1.953,-.138,min(.175,1.036/len(title)))
        st.g.label(p,heading,0,1.687,-.142,.114,'f6de9a')
        st.g.label(p,'校园寻迹   /   '+str(index+1).zfill(2),0,.512,-.148,.097,INK)
        p.slab((0,1.314,.087),(1.217,1.869,.041),c,'Book',EDGE)
        st.g.label(p,title,0,1.563,.132,min(.182,1.062/len(title)),yaw=180)
        st.g.label(p,'活动招募',0,1.063,.132,.167,'ffdd92',180)
        st.g.stops.append(dict(key=site,part=p.name,site=site,heading=heading,title=title,destination=dest,
                              floor=level,hint=hint,body=body,x=round(x,4),z=round(z,4),yaw=round(yaw,3)))
        rad=radians(yaw)
        st.placed.append(box_at(x-sin(rad)*1.2,z-cos(rad)*1.2,1.398,1.426,yaw))
