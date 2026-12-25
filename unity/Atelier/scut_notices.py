"""SCUT event artwork. Every poster is a small composition of cut paper.
The programme is invented for the campus game. No real-world event dates.
"""
from math import cos,sin,pi,tau
from craft import CREAM,CORE,CUT,GOLD,RED,TEAL,INK as BLACK,NAVY,Y,tint
from scut_levels import INK,OAK,EDGE,STEEL,CLAY

WHITE,SUN,TEA='fff1cf','efb444','82ad88'


def print_art(p,kind,c):
    # Lower half of a folded A-frame poster, facing the street.
    z=-.134
    if kind=='boat':
        p.oval((.283,1.267,z),.146,.146,.013,SUN,n=22)
        for i in range(4):
            p.stroke([(j*.108-.536,.648+i*.083+.043*sin(j*1.43+i),z-.011*i) for j in range(11)],.035,(TEA,'83bfcb',WHITE,'5293a7')[i])
        p.cut([(-.423,1.091),(.401,1.091),(.221,.948),(-.267,.948)],z-.051,.026,WHITE,'Book',EDGE)
        p.cut([(-.069,1.108),(-.073,1.541),(.236,1.132)],z-.04,.021,'ef7f43','Origami',EDGE)
        p.cut([(-.104,1.114),(-.12,1.428),(-.336,1.114)],z-.036,.024,'a3cebc','Origami',EDGE)
    elif kind=='concert':
        for i in range(5):p.slab((0,.908+.081*i,z),(1.041,.014,.029),WHITE)
        for x,y in ((-.319,.891),(.122,1.094)):
            p.oval((x,y,z-.054),.137,.081,.036,SUN,'Gold',12)
            p.slab((x+.102,y+.204,z-.034),(.038,.413,.026),SUN)
        p.beam((-.218,1.288,z-.048),(.234,1.486,z-.048),.086,SUN)
        for i in range(-3,4):p.slab((.127*i,.643,z),(.104,.128,.036),TEA if i%2 else WHITE)
    elif kind=='basket':
        p.oval((-.011,1.027,z),.386,.386,.024,'ed8c3e','Book',32,EDGE)
        for side in (-1,1):
            p.stroke([(side*(.253-.126*cos(i*pi/10)),1.027-.303*cos(i*pi/10),z-.028) for i in range(11)],.022,INK)
        p.beam((-.382,1.027,z-.029),(.36,1.027,z-.029),.026,INK)
        p.beam((-.011,.653,z-.029),(-.011,1.407,z-.029),.026,INK)
        for i in range(5):p.slab(((i-2)*.162,.593,z),(.108,.032,.026),WHITE)
    elif kind=='wing':
        p.oval((-.143,1.091,z),.397,.393,.02,SUN,'Book',28)
        p.cut([(-.491,1.025),(.498,1.447),(-.043,.711),(-.126,.986)],z-.047,.012,WHITE,'Origami',EDGE)
        p.cut([(-.129,.992),(.495,1.441),(.011,.882)],z-.069,.012,'83b6c5','Origami',EDGE)
        p.stroke([(-.529,.638,z),(-.313,.78,z-.054),(-.251,.841,z-.049)],.028,WHITE)
    elif kind=='book':
        for sign in (-1,1):
            p.cut([(0,.71),(.471*sign,.862),(.471*sign,1.388),(0,1.226)],z-.037,.025,WHITE,'Book',EDGE)
            for j in range(5):p.beam((.052*sign,.818+j*.079,z-.057),(.401*sign,.944+j*.079,z-.057),.018,c)
        p.cut([(.226,1.36),(.226,1.113),(.284,1.169),(.337,1.157),(.337,1.4)],z-.068,.018,SUN,'Book')
        for i in range(3):p.slab((0,.609-i*.051,z),(.296+.16*i,.022,.031),'80baa1')
    else:
        p.oval((.254,1.339,z),.151,.151,.016,SUN,n=18)
        for j in range(4):
            u=-.406+j*.211
            p.cut([(u-.114,.641),(u+.138,1.151+.137*cos(j*2)),(u+.395,.641)],z-.027-j*.009,.019,
                  (TEA,'dd7348',WHITE,'70a9b3')[j],'Origami',EDGE)
        p.slab((0,.621,z-.072),(1.064,.061,.062),WHITE)


def poster(p,kind,c):
    for side in (-1,1):
        x=side*.674
        for v in (-1,1):p.beam((x,.029,v*.396),(x,2.321,0),.067,OAK,'Kraft')
        p.slab((x,.073,0),(.137,.083,.906),INK)
        p.slab((x,.737,0),(.036,.034,.653),STEEL)
    p.slab((0,1.327,0),(1.349,2.024,.139),OAK,'Kraft',EDGE)
    p.slab((0,1.333,-.084),(1.243,1.931,.032),WHITE,'Book',EDGE)
    p.slab((0,1.296,-.11),(1.159,1.652,.021),c,'Book',EDGE)
    p.slab((0,.517,-.128),(1.155,.242,.022),WHITE)
    for j in (-1,1):p.oval((j*.573,2.243,-.108),.034,.033,.019,INK,n=8)
    print_art(p,kind,c)


def banner(p,c,kind):
    p.slab((0,.089,0),(.756,.168,.61),STEEL,'Kraft',INK)
    p.rod((0,.169,0),(0,4.189,0),.058,INK,n=7)
    p.disc((0,4.231,0),.087,.078,GOLD,'Gold',8)
    for y in (1.696,3.986):p.slab((.401,y,0),(1.154,.047,.061),STEEL)
    p.cut([(.062,1.688),(.464,1.938),(.912,1.688),(.912,3.936),(.062,3.936)],-.044,.038,c,'Origami',EDGE)
    for i in range(4):
        p.slab((.167+.204*i,2.36,-.071),(.115,.266+sin(1.119*i+1)*.296,.041),WHITE)
    p.oval((.48,3.56,-.079),.216,.216,.034,SUN,n=16)
    p.cut([(.278,3.481),(.687,3.674),(.464,3.377),(.437,3.483)],-.104,.021,WHITE,'Origami',EDGE)


def blades(p,c,arrows):
    p.slab((0,.164,0),(.51,.327,.454),'a29887','Kraft',EDGE)
    p.slab((0,1.577,0),(.159,2.914,.154),INK,'Kraft',EDGE)
    p.slab((0,3.081,0),(.219,.106,.221),GOLD,'Gold')
    for i in range(3):
        y=2.701-i*.469
        s={'←':-1,'→':1}.get(arrows[i],0)
        dye=(c,STEEL,'8e492f')[i]
        if s:
            p.cut([(-s*.857,y-.201),(s*.836,y-.201),(s*1.07,y),(s*.836,y+.201),(-s*.857,y+.201)],-.131,.219,dye,'Book',EDGE)
        else:p.slab((0,y,-.022), (1.928,.402,.219),dye,'Book',EDGE)
        for side in (-1,1):p.oval((side*.79,y,-.148),.027,.027,.032,GOLD,"Gold",8)
    for j in range(4):p.slab((0,.718+j*.107,-.084),(.116,.067,.031),WHITE)


def locker(p):
    p.slab((0,1.056,0),(3.611,2.081,.816),STEEL,'Kraft',INK)
    p.slab((0,2.18,-.111),(3.884,.144,1.303),WHITE,'Book',EDGE)
    p.slab((0,1.916,-.46),(3.651,.302,.117),CLAY,'Book',EDGE)
    for i in range(8):
        x=(i-3.5)*.443
        for j in range(4):
            y=.298+j*.417
            p.slab((x,y,-.416),(.408,.389,.047),[WHITE,'e7cc9c','bdd1c3'][int((i*3+j*7)%7==2)+int((i+j)%5==0)],'Book',EDGE)
            p.slab((x+.11,y+.079,-.451),(.097,.045,.033),STEEL)
            p.slab((x-.12,y+.117,-.448),(.084,.048,.028),CLAY)
    p.slab((.216,1.203,-.478),(.611,.822,.127),INK,'Book',EDGE)
    p.slab((.217,1.306,-.552),(.479,.378,.046),'69afb5','Window',INK)
    for k in range(3):p.slab((.226,1.036-k*.058,-.554),(.203,.026,.03),WHITE)


def litter(p):
    for i in range(3):
        u=(i-1)*.576
        c=('376b8d','598561','8e5443')[i]
        p.slab((u,.454,0),(.54,.876,.592),c,'Kraft',INK)
        p.slab((u,.89,0),(.572,.098,.643),tint(c,.21),'Kraft',INK)
        p.slab((u,.733,-.305),(.408,.174,.061),INK)
        p.slab((u,.624,-.331),(.422,.027,.098),WHITE)
        p.ring((u,.949,0),.148,.036,.011,WHITE,n=10)
    p.slab((0,1.274,.012),(1.977,.134,.919),STEEL,'Kraft',EDGE)
    for side in (-1,1):p.slab((side*.916,.611,.123),(.073,1.224,.126),INK)


def bollard(p):
    p.disc((0,.102,0),.182,.095,INK,n=10)
    p.rod((0,.082,0),(0,.806,0),.106,STEEL,'Kraft',10,.093)
    p.disc((0,.73,0),.109,.114,WHITE,n=10)
    p.disc((0,.832,0),.111,.061,GOLD,'Gold',10)


def beacon(p):
    p.disc((0,.081,0),.331,.076,INK,'Kraft',10)
    p.rod((0,.06,0),(0,.391,0),.12,STEEL,'Kraft',9,.094)
    p.disc((0,.381,0),.192,.066,GOLD,'Gold',9)
    p.rod((0,.38,0),(0,1.274,0),.038,INK,n=7)
    p.slab((0,1.058,0),(.759,.479,.051),INK,'Book',EDGE)
    p.slab((0,1.061,-.033),(.701,.412,.02),'f9d587','Book',EDGE)
    p.slab((0,1.061,.033),(.701,.412,.02),'f9d587','Book',EDGE)
    p.cut([(-.231,1.428),(.241,1.604),(-.029,1.263),(-.073,1.399)],-.041,.083,CLAY,'Origami',EDGE)
    p.cut([(-.073,1.401),(.242,1.604),(.016,1.374)],-.062,.029,GOLD,'Gold',EDGE)
