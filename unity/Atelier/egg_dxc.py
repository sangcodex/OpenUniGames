"""Five moving paper cuts for the University Town campus."""
from math import cos, sin, tau, pi
from craft import Book, CREAM, CORE, GOLD, NAVY, tint
from egg_folds import INK, SILK, SEAL, JADE, HONEY, eye, facet, halo, star, multiples, fold


def gear(book, root, index, x, z, teeth, spokes, phase, c, edge):
    p=book.part('Gear'+str(index),(x,.108,z),(0,phase,0),parent=root)
    r=teeth*.06
    def pt(a,u):return (u*cos(a),u*sin(a))
    for i in range(teeth):
        p.flat([pt((i+v)*tau/teeth,u) for v,u in ((-.29,r-.076),(-.16,r+.081),(.16,r+.081),(.29,r-.076))],
               -.002,.024,c,edge=edge)
    p.ring((0,0,0),r-.067,.145,.026,c,n=2*teeth,edge=edge)
    p.ring((0,.003,0),r-.109,.024,.01,edge,n=2*teeth)
    for i in range(spokes):
        p.local(rot=(0,i*360/spokes,0))
        p.slab((r*.443,-.014,0),(r*.79,.025,.119),c,edge=edge)
        p.disc((r-.184,.009,0),.042,.016,SILK,n=9)
    p.local()
    p.disc((0,.005,0),r*.30,.029,c,n=teeth)
    p.ring((0,.009,0),r*.228,.037,.013,edge,n=teeth)
    p.disc((0,.013,0),r*.108,.032,SILK,n=8)
    p.flat([(.24*r,0),(.464*r,.081),(.641*r,0),(.464*r,-.081)],.014,.012,edge)


def orrery(book):
    square=book.part('U1',(21,0,-44))
    # The later edition has a fountain. Only the dial moves to the ring there.
    p=book.part('DialPlate',parent=square)
    p.disc((0,.074,0),4.226,.017,'213955','Card',96)
    for i,(r,w,c) in enumerate(((4.322,.079,'f5b83a'),(4.189,.031,'46cec4'),(3.726,.027,'97aeae'),(1.595,.02,'ab8d6a'))):
        p.ring((0,.078,0),r,w,.011,c,n=96)
    for j in range(72):
        p.local(rot=(0,j*5,0))
        if j%6==0:
            p.flat([(3.561,0),(3.91,-.109),(4.112,0),(3.91,.109)],.084,.009,'ffb532')
            p.flat([(3.561,0),(3.91,-.109),(4.112,0)],.086,.006,SILK)
        else:p.slab((4.01,.081,0),(.162,.008,.034),'e5cba1')
    p.local()
    # A = 0.12 m circular module. Sliding tangencies all share the same tooth pitch.
    gear(book,p,0,0,0,24,6,0,'e87b26','ffdd6d')
    gear(book,p,1,2.16,0,12,4,15,'21bda9','9ef8da')
    gear(book,p,2,-2.4,0,16,4,11.25,'ef5140','ffb058')
    gear(book,p,3,0,2.4,16,4,11.25,'4a93c0','badcda')
    gear(book,p,4,0,-2.16,12,4,15,'f1ba42','ffffb2')
    for i in range(4):
        p.local(rot=(0,i*90+45,0))
        for j in range(3):
            u=2.346+.58*abs(j-1);v=(j-1)*.472
            p.disc((u,.084,v),.072,.011,'e6f6e2',n=8)
            if j!=1:p.beam((2.346,.081,0),(u,.081,v),.029,'559696',depth=.008)
    hand=book.part('DialHand',parent=p)
    hand.flat([(0,3.642),(-.17,4.048),(0,4.385),(.17,4.048)],.116,.043,'ff3e26',edge='ffdc55')
    hand.flat([(0,3.642),(-.17,4.048),(0,4.385)],.121,.016,'ffaf36')
    hand.disc((0,.129,4.05),.065,.025,SILK,n=9)


def piano(book):
    # Clear the two bollards at the music hall doors on the street edition.
    root=book.part('U2',(-26.45,0,-55.65))
    root.slab((0,.051,0),(9.36,.034,2.074),'3b3042',edge='bf8848')
    root.slab((0,.073,1.012),(9.31,.029,.062),'f9c657')
    for j in range(14):
        x=(j-6.5)*.65
        white=book.part('Key'+str(j),(x,.079,0),parent=root)
        white.slab((0,0,0),(.613,.023,1.906),SILK,edge='ce9149')
        white.slab((0,.014,-.846),(.608,.006,.042),'d2a367')
        if j%7 not in (2,6):
            root.slab((x+.325,.114,.398),(.302,.042,1.158),'172e48',edge='5c3d32')
            root.slab((x+.325,.139,-.114),(.294,.014,.037),'536279')
    def light(p):
        p.flat([(-.306,-.971),(.306,-.971),(.306,.954),(-.306,.954)],.105,.015,'fab22a','Lamplight')
        p.flat([(-.221,-.967),(.221,-.967),(.221,-.896),(-.221,-.896)],.111,.011,SEAL)
    multiples(book,root,'Strike',14,light,pos=lambda j:((j-6.5)*.65,0,0))
    def note(p):
        p.oval((-.027,0,0),.177,.13,.087,'aa342b',n=12)
        p.oval((-.027,0,-.014),.131,.09,.019,'ffb825','Gold',12)
        p.slab((.12,.286,.034),(.071,.59,.074),'bd392d')
        p.cut([(.084,.628),(.203,.557),(.318,.41),(.33,.218),(.263,.346),(.186,.396),(.084,.429)],
              -.012,.069,'e34b32',edge=HONEY)
        star(p,(-.188,.354,.027),.097,HONEY,'Gold')
    multiples(book,root,'Quaver',14,note)


def carp(book):
    root=book.part('U3',(25,0,80))
    # A split, hollow streamer hangs from each outer rafter. +X follows the breeze.
    for index,(x,c,d) in enumerate(((-1.93,'2786a2','86dddb'),(1.93,'db3829','ffac45'))):
        m=book.part('Kite'+str(index),(x,3.167,-2.515),parent=root)
        m.rod((0,.172,0),(0,-.462,0),.017,'cca44b',n=5)
        for j in range(2): m.beam((0,-.22,0),(0,-.772,(j-.5)*.537),.019,'ad6e33')
        p=book.part('Koi'+str(index),(0,-.756,0),parent=m)
        # The mouth faces outwards, leaving a view into the creased tube.
        def vertex(u,r,a):return (u,r*cos(a),r*sin(a))
        for j in range(14):
            a=j*tau/14;b=(j+1)*tau/14
            for i,(u,r,v,t,dye) in enumerate(((0,.289,.068,.297,SILK),(.068,.297,.413,.316,c),
                (.413,.316,.455,.312,HONEY),(.455,.312,1.091,.219,c),(1.091,.219,1.281,.167,d))):
                p.face((vertex(u,r,a),vertex(u,r,b),vertex(v,t,b),vertex(v,t,a)),tint(dye,(j%2)*.071))
        for side in (-1,1):
            for row in range(3):
                for k in range(3):
                    u=.537+.197*k+(row%2)*.057;y=(row-1)*.14
                    z=(.312-(u-.455)*.15)*side*(1 if row==1 else .863)
                    p.oval((u,y,z-.026),.091,.071,.058,d,n=9)
                    p.oval((u+.03,y,z-.032),.078,.058,.069,c,n=9)
            p.oval((.229,.046,.291*side-.041),.13,.131,.077,SILK,n=14)
            p.oval((.208,.042,.301*side-.052),.084,.088,.114,INK,n=14)
            p.oval((.19,.063,.328*side-.042),.027,.027,.087,CREAM,n=9)
            p.blade((.476,-.137,side*.192),(.927,-.309,.548*side),(.136,.114,.043),(.012,.132,.005),d,fold=c)
        p.blade((.377,.246,0),(1.084,.276,0),(.018,.222,0),(0,0,.061),c,fold=d)
        tail=book.part('Tail'+str(index),(1.272,0,0),parent=p)
        for side in (-1,1):
            fold(tail,[(0,0,-.12),(.008,side*.18,0),(.697,side*.39,.023),(.464,0,.05),(0,0,.11)],
                 (.327,.149*side,-.047),c,d)
            tail.beam((.08,side*.129,.018),(.576,side*.318,.017),.036,SILK)
        for j in range(3):
            m.beam((0,-.216,0),((j-1)*.086,-.591,.10),.019,HONEY)
        star(m,(0,-.211,-.024),.108,'f7cb41','Gold',5,.57)


def ducks(book):
    root=book.part('U4',(-31,0,34))
    for i in range(5):
        if i>1:
            book.link(chick,'Duck'+str(i),(0,0,i),parent=root)
            continue
        q=book.part('Duck'+str(i),(0,0,i),parent=root)
        if i:chick=q
        feather='fff3d9' if i==0 else 'ffd042'
        facet(q,(0,.203,0),(.361,.309,.474),feather,12,7)
        facet(q,(0,.537,-.227),(.31,.289,.301),feather,12,8)
        for side in (-1,1):
            q.blade((.293*side,.263,-.207),(.388*side,.285,.423),(.026,.135,0),(.103*side,0,0),
                    'ffc147' if i else 'ffdab4',fold='e9963b' if i else 'efd5a2')
            if i:
                eye(q,(side*.135,.553,-.497),.036)
                q.oval((side*.181,.488,-.473),.046,.024,.023,'ff8957',n=9)
            else:
                q.oval((side*.134,.565,-.538),.127,.096,.082,INK,n=12)
                q.oval((side*.134,.565,-.551),.096,.071,.033,'21949b',n=12)
                q.beam((side*.135-.041,.532,-.578),(side*.135,.609,-.578),.023,CREAM)
                q.beam((side*.226,.569,-.486),(side*.317,.58,-.254),.043,INK)
        q.disc((0,.475,-.535),.159,.05,'ff8531',n=10,depth=.142,edge='da4c21')
        q.disc((0,.418,-.534),.128,.031,'e36929',n=10,depth=.123)
        q.blade((0,.225,.313),(0,.517,.579),(.157,0,0),(0,.111,0),feather)
        if not i:
            q.slab((0,.57,-.551),(.059,.054,.023),INK)
            q.disc((0,.744,-.227),.247,.079,'df3928',n=16)
            q.disc((0,.786,-.227),.239,.058,'df3928',n=16)
            q.disc((0,.746,-.414),.24,.026,'e9462c',n=15,depth=.184)
            q.oval((0,.794,-.469),.071,.067,.066,CREAM,n=9)
            q.slab((0,.79,-.481),(.095,.027,.021),SEAL)
            q.slab((0,.79,-.481),(.027,.095,.021),SEAL)
            for j in range(8):
                q.ring((0,.127,0),.564,.127,.138,SEAL if j%2 else SILK,n=5,start=j*45,end=j*45+45,ratio=1.093)
        else:
            for j in (-1,1):
                q.blade((0,.763,-.21),(.061*j,.921,-.117),(.042,.005,0),(0,.006,-.046),'fdb324')
    def wake(p):
        for i in range(2):
            p.ring((0,.014,-.294+i*.204),.57+i*.13,.042,.017,'f4fbec',n=21,start=190,end=350,ratio=1.36)
            p.ring((0,.017,.354+i*.204),.62+i*.19,.026,.021,'d9f1f0',n=18,start=12,end=170,ratio=.78)
    multiples(book,root,'Wake',5,wake)


def theatre(book):
    # Two jointed shadow puppets. A bird makes a bow; the crab holds up a claw in reply.
    base=book.part('U5',(89.78,0,82.28))
    p=book.part('ShadowPlay',(0,1.807,-.04),parent=base)
    p.slab((0,0,.053),(3.51,1.917,.081),'f2cf84','Lamplight','7d4929')
    for side in (-1,1):
        p.slab((side*1.802,0,.025),(.181,2.159,.118),'902f2b','Book','4b2830')
        p.slab((side*1.688,0,-.024),(.032,1.943,.031),'c78935')
        p.slab((0,side*1.047,.019),(4.055,.171,.181),'a4392e','Kraft','642539')
        p.slab((0,side*.921,-.02),(3.415,.056,.074),'b47822')
        for k in range(7):
            p.slab((side*1.802,(k-3)*.264,-.039),(.093,.164,.014),'e99f36')
        for j in range(9):
            x=side*(j+.5)*.188
            p.cut([(x-.094,.916),(x+.094,.916),(x,.814-.026*(j%2))],-.06,.088,'b63929',edge='753224')
            p.oval((x,.821-.026*(j%2),-.093),.033,.036,.053,'e8942e',n=7)
        for j in range(7):
            x=(1.271+.061*j)*side
            p.blade((x,-.876,-.071),(x+side*.129*sin(j),-.591+.203*cos(j*4),-.09),
                    (.035,.018,0),(.01,.021,-.013),'6c3a32',fold='402632')
    p.oval((.949,.439,-.019),.25,.25,.034,'d14725',n=21)
    p.stroke([(-1.663,-.644,-.029),(-1.23,-.678,-.029),(-.709,-.596,-.029),(.04,-.687,-.029),
              (.659,-.598,-.029),(1.127,-.671,-.029),(1.66,-.633,-.029)],.023,'883924')
    ink='332139'
    for x in (-.918,-.741):
        p.stroke([(x,-.133,-.099),(x-.019,-.362,-.098),(x+.053,-.63,-.098),(x+.16,-.613,-.098)],.038,ink)
    p.oval((-.853,-.033,-.127),.39,.204,.047,ink,n=16)
    p.cut([(-.841,.098),(-1.343,.136),(-1.079,-.063)],-.122,.053,ink)
    p.blade((-.616,.023,-.148),(-1.296,.228,-.141),(.013,.136,0),(0,.033,-.025),'873626',fold='ac4127')
    for i in range(3):p.beam((-.768,.016+i*.037,-.177),(-1.151,.068+i*.044,-.177),.017,HONEY)
    neck=book.part('Heron',(-.574,-.073,-.11),parent=p)
    neck.stroke([(0,0,0),(.163,.146,0),(.069,.391,0),(.26,.586,0)],.083,ink)
    neck.oval((.286,.573,-.042),.163,.088,.066,ink,n=12)
    neck.oval((.322,.592,-.062),.024,.024,.024,SILK,'Lamplight',8)
    neck.cut([(.404,.594),(.853,.535),(.389,.522)],-.04,.043,'762f23')
    neck.cut([(.231,.659),(-.159,.724),(.17,.575)],-.021,.033,ink)
    crab=book.part('Crab',(.62,-.46,-.091),parent=p)
    crab.oval((0,0,-.043),.229,.154,.065,'8a252a',n=14)
    for side in (-1,1):
        crab.beam((.091*side,.043,0),(.111*side,.196,0),.024,ink)
        crab.oval((side*.117,.18,-.024),.046,.049,.051,ink,n=8)
        for j in range(3):
            x=side*(.252+j*.057)
            crab.stroke([(.14*side,-.054+.053*j,0),(x,-.063+.051*j,0),(x+.066*side,-.164+.043*j,0)],.032,ink)
        hand=book.part('Claw'+str(side),(.139*side,.052,-.016),parent=crab)
        hand.local(scale=(side,1,1))
        hand.stroke([(0,0,0),(.161,.081,0),(.188,.192,0)],.052,ink)
        hand.cut([(.167,.153),(.071,.281),(.081,.353),(.208,.286),(.331,.377),(.307,.234),(.242,.159)],
                 -.028,.062,'87202b',edge=ink)
    # A rolled cloth hangs by day in the exact same reveal.
    roll=book.part('Scroll',(0,2.843,-.11),parent=base)
    roll.rod((-1.823,0,0),(1.823,0,0),.107,'972f2b',n=9)
    for side in (-1,1):
        roll.rod((side*1.73,0,0),(side*1.921,0,0),.123,HONEY,n=9)
        roll.slab((side*1.461,-.137,0),(.118,.462,.065),SEAL)


def make():
    book=Book('ScutDxcEggInlays')
    for cut in (orrery,piano,carp,ducks,theatre): cut(book)
    book.save()
