"""Study spaces informed by the public SCUT library collections guide.
Smaller rooms and galleries are arranged for the game, not a floor survey.
"""
from math import cos,sin,pi
from craft import CREAM,CORE,GOLD,KRAFT,RED,TEAL
from scut_levels import INK,STEEL,OAK,CLAY,EDGE
from scut_furniture import platform,monitor,chair,JADE,LIT,MILK


def folios(p,idx=0):
    # A hand-bound volume under a sloping glass case, with exhibition labels.
    platform(p,c=INK)
    for side in (-1,1):
        centre=side*.53
        p.slab((centre,.974,0),(.865,.096,.62),INK,'Kraft',GOLD)
        for end in (-1,1):
            p.slab((centre+end*.212,1.062,0),(.409,.12,.586),MILK,'Book',KRAFT)
            for j in range(6):
                x=centre+end*(.064+j*.057)
                for lo in range(4):
                    p.slab((x,1.126,-.201+lo*.103),(.017,.008,.062+.023*cos(lo*3+j+idx)),EDGE)
        p.slab((centre+.37,1.133,.207),(.075,.016,.085),RED)
        p.slab((centre,1.187,-.277),(.239,.053,.095),CLAY,'Book',GOLD)
    for s in (-1,1):
        for t in (-1,1):p.slab((s*1.104,1.169,t*.381),(.027,.478,.029),GOLD)
        p.slab((0,1.159,s*.383),(2.247,.48,.022),'88baca','Cellophane')
        p.slab((s*1.109,1.159,0),(.022,.48,.761),'88baca','Cellophane')
    p.slab((0,1.41,0),(2.252,.03,.789),'93c0bb','Cellophane')


def serials(p):
    # Face-out periodicals on four ledges, colour-coded by subject.
    p.slab((0,.953,.129),(2.223,1.906,.086),STEEL,'Kraft',EDGE)
    for s in (-1,1):p.slab((s*1.102,.963,0),(.06,1.926,.479),OAK,'Book',EDGE)
    for j in range(4):
        y=.12+j*.443
        p.slab((0,y,-.03),(2.191,.049,.473),OAK,'Book',EDGE)
        p.slab((0,y+.075,-.234),(2.159,.049,.037),GOLD)
        for i in range(6):
            x=(i-2.5)*.352
            c=('9f4040','3d8a85','cd9255','366289','b9633c')[(i+j)%5]
            p.slab((x,y+.213,-.024),(.277,.358,.17),c,'Book',KRAFT)
            p.slab((x,y+.344,-.115),(.219,.04,.015),CREAM)
            p.oval((x,y+.208,-.126),.069,.066,.021,MILK if i%2 else GOLD,n=9)
            p.slab((x,y+.108,-.116),(.193,.013,.017),CREAM)


def terminals(p):
    platform(p,c=STEEL)
    for x in (-.493,.493):
        monitor(p,x,.936,0)
        p.slab((x,.716,-.432),(.67,.15,.065),INK,'Kraft',EDGE)
        p.slab((x,.72,-.472),(.586,.047,.029),LIT,'Lamplight')
        p.slab((x,.613,-.49),(.19,.163,.035),MILK)
        for i in range(5):p.slab((x,.606+.016*i,-.513),(.133,.005,.019),STEEL)


def amphitheatre(p):
    for k in range(3):
        z=(k-1)*.816;h=.371*(k+1)
        p.slab((0,h*.5,z),(5.64,h,.817),OAK,'Kraft',EDGE)
        p.slab((0,h-.038,z),(5.709,.076,.823),'e6b477','Book',EDGE)
        p.slab((0,h-.094,z-.41),(5.636,.026,.029),INK)
        for j in range(6):
            x=(j-2.5)*.918
            if (j+k)%4:
                p.slab((x,h+.044,z-.093),(.691,.087,.489),[STEEL,CLAY,JADE][(j+k)%3],'Book',EDGE)
            else:
                p.slab((x,h+.047,z),(.384,.094,.287),INK,'Book',MILK)
                p.slab((x+.042,h+.124,z),(.328,.061,.264),CLAY,'Book',MILK)


def listening(p):
    platform(p,c=OAK)
    for x in (-.59,.59):
        p.slab((x,.96,0),(.869,.071,.611),INK,'Kraft',GOLD)
        p.disc((x-.095,1.022,-.029),.239,.051,'232d3b','Book',24)
        p.disc((x-.095,1.053,-.029),.091,.013,CLAY,'Book',16)
        p.beam((x+.126,1.065,.212),(x-.046,1.071,.041),.025,GOLD)
        p.rod((x+.274,1.027,-.112),(x+.274,1.53,-.112),.018,STEEL,n=6)
        p.stroke([(x+.274+.129*cos(j*pi/10),1.383+.16*sin(j*pi/10),-.112) for j in range(11)],.024,INK)
        for sign in (-1,1):p.oval((x+.274+.124*sign,1.341,-.112),.046,.094,.115,INK,n=10)


def collections(room):
    def exhibit(key,x,z,w,d,height,make,caption,yaw=0):
        p=room.add(key,x,z,w,d,height,make,yaw,gap=.12)
        if not p:return
        if key=='serials':
            p.slab((0,2.022,0),(1.58,.252,.078),INK,'Kraft',EDGE)
            room.sign(p,caption,0,2.021,-.053,.141)
        elif key=='steps':
            p.slab((0,.186,-1.247),(1.68,.264,.034),INK)
            room.sign(p,caption,0,.193,-1.282,.151)
        elif key!='terminals':room.sign(p,caption,0,.572,-.466,.163)
        else:
            p.slab((0,.331,-.444),(1.671,.283,.038),INK)
            room.sign(p,caption,0,.338,-.478,.153)
    if room.key=='Library':
        if room.i==1:
            exhibit('terminals',-5.934,-1.088,2.32,.99,1.679,terminals,'自助借还')
            exhibit('serials',-10.254,4.61,2.317,.55,2.21,serials,'预约取书')
        elif room.i==2:room.chair_pair(-8.89,1.69,0,'screen')
        elif room.i==4:
            for j,txt in enumerate(('自然科学期刊','社会科学期刊','过刊阅览','外文期刊')):
                exhibit('serials',-12.971+j*2.49,.129,2.312,.562,2.211,serials,txt)
        elif room.i==5:
            exhibit('folios',-7.12,1.913,2.31,.92,1.49,folios,'学位论文展')
        return
    if room.i==0:
        for u in (7.852,11.104):exhibit('folios',u,7.181,2.317,.945,1.492,folios,'古籍展')
    elif room.i==1:
        exhibit('terminals',7.891,-5.29,2.316,.97,1.692,terminals,'自助借还')
        for x in (-11.612,-8.218):exhibit('serials',x,-5.716,2.31,.563,2.22,serials,'新书推荐')
        for j in (-1,1):room.round(j*6.6,4.892,True)
    elif room.i==2:exhibit('steps',-9.428,-5.361,5.767,2.546,1.264,amphitheatre,'阶梯阅览区',180)
    elif room.i==3:
        exhibit('listening',-9.451,-5.889,2.348,.924,1.596,listening,'音乐坊',180)
        exhibit('folios',8.306,-5.61,2.317,.945,1.492,folios,'国际特藏')
        room.chair_pair(-9.686,6.412,0,'screen')
        exhibit('serials',8.236,7.983,2.317,.561,2.22,serials,'中外文报刊')
