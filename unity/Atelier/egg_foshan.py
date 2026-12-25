"""Sanshui: a southern lion, a butterfly garden and the two different rhythms of a lake."""
from math import sin, cos, pi, tau
from craft import Book, CREAM, CORE, GOLD, NAVY, tint
from egg_folds import INK, SILK, SEAL, JADE, HONEY, facet, fold, halo, eye, multiples, star


def lion(book):
    # The bamboo terrace clips around the outer rail, 25 cm to the east of centre.
    dock=book.part('F1',(100.25,0,0))
    for i in (-1,1):
        dock.beam((i*.57,.38,2.96),(i*.57,1.09,3.84),.073,'91402c')
        dock.beam((i*.57,1.071,2.94),(i*.57,1.071,3.833),.076,'eaae43')
    dock.slab((0,1.1,3.548),(1.471,.103,1.11),'a2312c','Kraft',HONEY)
    dock.slab((0,1.166,3.548),(1.311,.039,1.051),'ce5030')
    # An accordion brocade conceals the lift, without touching the bridge floor.
    drape=book.part('Brocade',(0,1.178,3.743),parent=dock)
    for j in range(8):
        r=.59-.018*j; height=j*.125
        edge=[(r*cos(i*tau/16),height+.022*(i%2),r*.633*sin(i*tau/16)) for i in range(16)]
        top=[((r-.059)*cos(i*tau/16),height+.141,(r-.059)*.633*sin(i*tau/16)) for i in range(16)]
        for i in range(16):
            drape.face([edge[i-1],top[i-1],top[i],edge[i]],('d62c2c','f4a634','b6202a','fa5023')[j%4])
    for side in (-1,1):
        facet(dock,(side*.402,1.278,3.289),(.203,.121,.205),'df4330',8,4)
        for j in range(3):
            dock.oval((side*.406+(j-1)*.086,1.257,3.096),.047,.057,.081,SILK,n=7)
    p=book.part('Lion',(0,1.91,3.65),parent=dock)
    facet(p,(0,.026,.071),(.941,.801,.785),'d53625',16,10,alternate='ed4725')
    # Scalloped fur, lacquered ear shells, a painted white-and-turquoise eye on each side.
    for side in (-1,1):
        for k in range(8):
            a=(-.84+.239*k)
            x,z=side*(.64+.213*cos(a)),.141-.26*cos(a)
            p.blade((x*.77,.57*sin(a),z),
                    (x*1.305,.93*sin(a)+.084,z-.24),(.025,.141,.116),(.041,0,-.081),
                    'fbc739' if k%2 else 'ffedbd',fold='e59335')
        p.oval((side*.812,.568,-.19),.268,.275,.113,HONEY,n=14)
        p.oval((side*.814,.57,-.206),.213,.209,.034,'a32234',n=14)
        star(p,(side*.814,.561,-.229),.172,SILK,'Card',5,.57)
        x=side*.451
        p.oval((x,.174,-.651),.485,.462,.229,'7c2432',n=24)
        halo(p,(x,.167,-.68),.462,.042,.041,HONEY,'Gold')
        p.oval((x,.166,-.711),.405,.403,.144,'fbf2d7',n=24)
        halo(p,(x,.169,-.724),.372,.04,.019,'de4c2d')
        for i in range(11):
            a=pi*(i/10)*1.21-.28
            qx=x+side*.435*cos(a);qy=.171+.42*sin(a)
            p.blade((qx,qy,-.685),(qx+.156*side*cos(a),qy+.167*sin(a),-.734),
                    (.078*sin(a),-.089*side*cos(a),0),(0,0,-.088),SILK,fold='ffce6e')
        iris=book.part('Gaze'+str(side),(x,.171,-.748),parent=p)
        iris.oval((0,0,0),.304,.298,.046,'138783',n=20)
        halo(iris,(0,0,-.017),.259,.021,.023,'8ee9be',n=16)
        iris.oval((0,0,-.031),.212,.221,.037,INK,n=18)
        iris.oval((-.073,.083,-.045),.068,.068,.022,CREAM,n=12)
        iris.oval((.083,-.08,-.043),.028,.028,.017,CREAM,n=9)
        iris.slab((0,.016,-.041),(.32,.029,.032),INK)
        for j in range(3):
            p.stroke([(.37*side,-.301+.054*j,-.72),(.73*side,-.353+.082*j,-.631),
                      (side*(1.012+j*.035),-.349+.137*j,-.699)],.034,SILK)
        facet(p,(side*.134,-.151,-.784),(.194,.139,.19),'f04b2c',9,5)
        p.oval((side*.119,-.158,-.967),.056,.034,.024,'78273a',n=9)
        for j in range(2):
            p.slab(((.209+j*.18)*side,-.314,-.827),(.151,.129,.133),SILK)
    # Forehead mirror, horn and tasselled lower mandible.
    p.oval((0,.67,-.557),.239,.25,.172,'ffbe32','Gold',n=18)
    p.oval((0,.669,-.573),.184,.187,.041,'248983',n=16)
    star(p,(0,.665,-.594),.151,SILK,'Card',6,.55)
    p.rod((0,.717,.046),(0,1.044,.162),.159,'f5ac28','Gold',8,top=.04)
    for i in range(5):
        u=(i-2)*.102
        p.blade((0,.637,-.119),(u,1.036-.072*abs(i-2),-.126),(.078,0,.013),(0,0,-.171),
                'ee3826' if i%2 else 'ff8050',fold='8e283a')
    p.oval((0,-.354,-.659),.592,.219,.169,'6d2231',n=18)
    jaw=book.part('Mandible',(0,-.27,-.246),parent=p)
    jaw.disc((0,-.091,-.423),.599,.137,'bd272d',n=18,depth=.427,edge='95212b')
    jaw.disc((0,-.082,-.424),.455,.027,'f05c4c',n=16,depth=.37)
    for i in range(-6,7):
        x=i*.077
        jaw.blade((x,-.16,-.738+.68*x*x),(x*1.18,-.615+.247*abs(i/6),-.73+.67*x*x),
                  (.068,0,0),(0,0,-.08),SILK,fold='eeb85a')
    bunch=book.part('Lettuce',(0,-.412,-.968),parent=p)
    for i in range(11):
        a=i*tau/11
        bunch.blade((0,.027,0),(.298*cos(a),-.283+.143*sin(a),.181*sin(a)),(.103,0,.036),
                    (.038*cos(a),.027,-.117),('99d535','308854','68b93c')[i%3],vein=True)
    bunch.rod((0,.089,0),(0,-.085,0),.063,'dbea96',n=6,top=.087)
    bunch.slab((0,-.071,-.034),(.186,.057,.133),'c93725')


def butterflies(book):
    root=book.part('F2',(-55,0,0))
    # Three related screenprints share geometry within each colourway.
    masters={}
    for i in range(24):
        c,d=(('ea3159','fe9a6c'),('fe6c34','ffcb44'),('b93367','ff859f'))[i%3]
        body=book.part('Flutter'+str(i),parent=root)
        if i==0:
            stalk=book.part('Body0',parent=body)
            stalk.rod((0,-.095,0),(0,.092,0),.021,INK,n=6,top=.032)
            for side in (-1,1):
                stalk.beam((0,.065,0),(side*.059,.141,0),.012,INK)
        else: book.link(stalk,'Body'+str(i),(0,0,0),parent=body)
        for side in (-1,1):
            key=(i%3,side); name=('Left' if side<0 else 'Right')+str(i)
            if key in masters:
                book.link(masters[key],name,(0,0,0),parent=body);continue
            p=masters[key]=book.part(name,parent=body)
            p.local(scale=(side,1,1))
            for j,edge in enumerate(([(.002,0),(.081,.142),(.245,.221),(.321,.198),(.305,.069),(.203,-.046)],
                                     [(.002,-.025),(.166,.011),(.241,-.074),(.184,-.156),(.106,-.182),(.032,-.119)])):
                p.cut(edge,0,.015,'6b213c')
                p.cut([(x*.867,y*.857) for x,y in edge],-.01,.013,c if j==0 else d)
                for k in range(2):
                    p.oval((.191+.046*k,.104+.027*k if j==0 else -.059-.029*k,-.014),.023,.018,.006,SILK,n=6)
            p.beam((.012,.017,-.019),(.232,.173,-.019),.011,HONEY)


def lotus(book):
    root=book.part('F3',(-33.86,0,67.97))
    p=book.part('SeedPod',parent=root)
    for i,(x,z,r) in enumerate(((0,0,1.46),(-1.38,.73,.75),(.94,-.81,.683))):
        edge=[(x+r*cos(a*.194+i),z+r*sin(a*.194+i)) for a in range(31)]
        p.flat([(x,z)]+edge,.057+i*.019,.053,('286d5e','629b4a','46865c')[i],edge='70b152')
        for j in range(0,31,3):
            a,b=edge[j]
            p.beam((x,.068+i*.019,z),(a,.068+i*.019,b),.018,'9cc764')
    p.rod((0,0,0),(0,.698,0),.052,'436f41',n=8,top=.131)
    p.rod((0,.632,0),(0,1.076,0),.111,'d98e23',n=11,top=.281)
    p.disc((0,1.083,0),.282,.053,'ffd758','Lamplight',n=14)
    for j in range(16):
        a=j*tau/16;u,v=cos(a),sin(a)
        p.beam((.147*u,.799,.147*v),(.354*u,1.16,.354*v),.019,'f19828')
        p.rod((.354*u,1.13,.354*v),(.354*u,1.193,.354*v),.045,'ffee6d','Lamplight',5)
    for j in range(3):
        def petal(q):
            c,d=[('d44565','f2737c'),('ffa1ae','f25d76'),('fff1cc','ff97a0')][j]
            q.blade((0,0,0),(0,1.123-.105*j,.066),(.394-.048*j,0,0),(0,.038,.179),c,fold=d,vein=True)
            q.blade((0,.027,-.009),(0,1.123-.105*j,.067),(.23-.042*j,0,0),(0,0,.217),tint(c,.27),fold=c)
        multiples(book,root,'Corolla'+str(j)+'_',8,petal,pos=lambda i:(0,.584+.088*j,0),rot=lambda i:(57-16*j,45*i+22*j,0))
    def spark(q):
        facet(q,(0,0,0),(.049,.059,.049),'ffef87',6,4,'Lamplight')
        star(q,(0,0,.002),.115,'fffbc1')
        q.oval((0,0,.006),.124,.115,.009,'ffe77a','Cellophane',8)
    multiples(book,root,'Mote',17,spark)


def courier(book):
    # A tiny postal shelf on the right side of the entrance, away from the door.
    root=book.part('F4',(-115.579,-.233,-56.306),(0,-54,0))
    root.slab((2.37,1.405,-2.69),(2.112,.104,1.441),'1d6761',edge='cc9f53')
    for sign in (-1,1):
        x=2.37+sign*.746
        root.beam((x,.827,-2.014),(x,1.372,-3.211),.081,'116858')
        root.slab((x,1.06,-2.027),(.09,.666,.18),'216050')
    for j in range(2):
        x=1.693+.092*j;y=1.547+.169*j;z=-2.954
        root.local((x,y,z),(0,-14+27*j,0))
        root.slab((0,0,0),(.567,.168,.476),'c37c48' if j==0 else 'e4b46f',edge='92523a')
        root.slab((0,0,0),(.084,.181,.491),'ebd2a6')
        root.slab((.151,.007,-.244),(.162,.096,.012),CREAM)
        for k in range(4):root.slab((.101+.018*k,0,-.253),(.008,.056,.009),INK)
    root.local()
    body=book.part('Snail',(2.58,1.47,-3.046),parent=root)
    facet(body,(0,.131,0),(.588,.129,.201),'f7b441',14,5)
    facet(body,(.301,.293,0),(.212,.293,.195),'ffce55',10,7)
    facet(body,(.374,.476,-.053),(.246,.232,.207),'f7b641',12,7)
    for side in (-1,1):
        body.rod((.359+side*.119,.567,-.061),(.399+side*.174,.817,-.082),.026,'ffb53c',n=6,top=.039)
        facet(body,(.399+side*.174,.808,-.081),(.099,.099,.083),'ffcc5c',8,5)
        body.oval((.406+side*.177,.821,-.167),.069,.068,.031,SILK,n=11)
        eye(body,(.421+side*.177,.818,-.178),.036)
        body.oval((.385+side*.139,.459,-.23),.048,.026,.015,'e56438',n=8)
    halo(body,(.384,.484,-.269),.078,.019,.012,'723829',n=10,start=201,end=336)
    facet(body,(-.154,.449,.003),(.364,.368,.257),'128379',16,9,alternate='15716f')
    body.oval((-.154,.449,-.225),.305,.295,.118,'104d54',n=18)
    path=[]
    for j in range(42):
        a=j*.297+.57;r=.025+.00561*j
        path.append((-.158+cos(a)*r,.45+sin(a)*r,-.263))
    body.stroke(path,.036,'f0bb55',depth=.043)
    for peg in path: body.oval((peg[0],peg[1],peg[2]-.022),.018,.018,.044,'f0bb55',n=7)
    # A tied bundle of air mail and a miniature envelope with a wax seal.
    body.local((-.164,.883,-.004),(0,0,-7))
    for j in range(3):
        body.slab((0,j*.061,0),(.643-j*.039,.059,.411),[SILK,'fdd189',CREAM][j],edge='cf8743')
    body.slab((0,.064,0),(.046,.195,.431),SEAL)
    body.slab((0,.064,0),(.658,.193,.041),SEAL)
    body.local((-.343,.812,-.231),(0,0,8))
    body.slab((0,0,0),(.334,.221,.022),SILK)
    body.cut([(-.165,.105),(0,-.021),(.165,.105)],-.023,.011,'efb572')
    body.oval((0,0,-.034),.034,.034,.011,SEAL,n=10)
    body.local()
    bolt=book.part('WingMail',(2.47,2.628,-3.11),parent=root)
    for i in range(3):
        bolt.slab((-.112-.057*i,.023*i,.005),(.15+.033*i,.011,.019),HONEY)
    bolt.cut([(-.084,-.027),(.237,.08),(.039,-.098),(.028,-.011)],-.02,.011,'fff5d6')
    bolt.cut([(.237,.08),(.026,-.013),(.041,-.099)],-.038,.019,'c66d32')


def shower(book):
    root=book.part('F5',(81,0,53.8))
    p=book.part('RainCloud',(0,4.6,0),parent=root)
    for i,(x,y,z,r) in enumerate(((-1.863,-.093,.37,.823),(-.971,.218,.316,1.192),(.178,.593,.7,1.334),
                                   (1.371,.033,.487,.931),(1.941,-.194,0,.596),(.198,-.159,-.081,1.111))):
        facet(p,(x,y,z),(r*1.13,r*.877,r),['98bbda','dbeaff','eff7ff','accde2','9ccdd4','c0def4'][i],10,6)
    def drop(q):
        for j in range(3):
            x=(j-1)*.305;y=-abs(sin(3.85*j))*.469
            q.rod((x,y,0),(x+.019,y+.209,.016),.052,'73d8f3',n=5,top=.003)
            q.rod((x,y-.064,0),(x,y,0),.013,'b9f2ff',n=5,top=.05)
    multiples(book,root,'Rain',17,drop)
    def splash(q):
        q.ring((0,.013,0),.538,.043,.016,'e5faff',n=18)
        q.ring((0,.012,0),.348,.027,.012,'9aeeee',n=14)
    multiples(book,root,'Shimmer',8,splash)
    arco=book.part('Prism',(0,.103,1.65),parent=root)
    for j,c in enumerate(('f34c40','ff892e','ffcf42','69b878','289daa','537fc3','955baf')):
        halo(arco,(0,0,.018*j),5.522-.184*j,.186,.128,c,'Card',n=44,start=0,end=180,aspect=.747)
    sun=book.part('Peep',(1.33,4.156,.77),parent=root)
    sun.oval((0,0,0),.827,.827,.139,'ffb62b',n=18,edge=HONEY)
    for i in range(12):
        sun.local(rot=(0,0,i*30))
        sun.cut([(-.134,.892),(0,1.221),(.134,.892)],0,.081,'ffba25')
    sun.local()
    for sign in (-1,1):
        halo(sun,(sign*.293,.039,-.048),.15,.044,.058,INK,n=10,start=0,end=180,aspect=.739)
        sun.oval((sign*.452,-.093,-.022),.094,.054,.014,'f0782d',n=8)
    halo(sun,(0,-.12,-.052),.197,.036,.045,'8c3d2c',n=10,start=196,end=344,aspect=.73)


def make():
    book=Book('GdufeFsEggInlays')
    for make_part in (lion,butterflies,lotus,courier,shower): make_part(book)
    book.save()
