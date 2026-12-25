"""The Guangzhou sheet. Cut each event on its own removable hinge."""
from math import sin, cos, tau, pi
from craft import Book, CREAM, CORE, GOLD, NAVY, tint
from egg_folds import INK, SILK, SEAL, JADE, HONEY, eye, facet, fold, halo, multiples, star


def kapok(book):
    root=book.part('G1',(18,0,-133))
    # A small gathering of full blossoms among the loose, curled petals.
    def corolla(p):
        for j in range(5):
            p.local(rot=(0,72*j,0))
            p.blade((0,.036,0),(.04,.09,.345),(.134,0,0),(.02,.083,.008),
                    'f63e22',fold='ff7840')
            for side in (-1,1):
                p.rod((0,.064,0),(side*.037,.155,.05),.012,'ffd044',n=4,top=.017)
        p.local()
        p.disc((0,.112,0),.092,.064,'7b2531',n=10)
    multiples(book,root,'Bloom',6,corolla)
    def petals(p):
        for j,(x,y,z,c) in enumerate(((0,0,0,'ee3820'),(.35,.17,.38,'ffa633'),(-.56,-.07,.23,'f75522'))):
            p.local((x,y,z),(j*31,j*91,j*18))
            p.blade((0,0,0),(.21,.036,0),(0,0,.079),(0,.065,0),c,fold=tint(c,.29))
    multiples(book,root,'Petals',19,petals)


def dim_sum(book):
    root=book.part('G2',(-3,0,-18))
    deck=book.part('Trucks',(0,.068,1.28),parent=root)
    # Breached ends, a maple ply edge and two visible little trucks.
    for j in range(12):
        def rim(k,side):
            u=(k-6)/6
            return (u*.86,.237+.159*u**6,side*(.26-.123*u**8))
        deck.panel([rim(j,-1),rim(j,1),rim(j+1,1),rim(j+1,-1)],(0,-.068,0),
                   '21676e','Card','fac357','e54434')
    for side in (-1,1):
        x=.491*side
        deck.rod((x,.103,-.232),(x,.103,.232),.043,INK,n=6)
        deck.slab((x,.148,0),(.184,.08,.224),JADE)
        for front in (-1,1):
            z=front*.236
            deck.oval((x,.101,z-.069),.102,.099,.138,'f34c32',n=12)
            deck.oval((x,.101,z-.077),.061,.061,.154,SILK,n=10)
            deck.oval((x,.101,z-.084),.031,.031,.168,INK,n=9)
        deck.rod((side*.245,.375,0),(side*.158,.56,0),.063,INK,n=7)
        facet(deck,(side*.259,.323,-.022),(.18,.079,.151),'f34e27',8,4)
        deck.disc((side*.259,.295,-.022),.192,.044,SILK,n=10,depth=.153)
    p=book.part('HarGow',(0,.46,0),parent=deck)
    # The dough gathers along the top seam; a coral prawn tail sticks out of one end.
    facet(p,(0,.405,0),(.562,.452,.409),'fff2d1',14,9,lean=-.19,alternate='ffe1b0')
    for k in range(9):
        u=(k-4)/4; h=.992-.363*u*u; x=u*.478
        p.blade((x*.9,.526-.119*u*u,-.35+.16*u*u),(x-.073,h,-.007),(.078,.031,.006),
                (.008,.036,-.008),CREAM,fold='f3c383')
        p.blade((x*.9,.526-.119*u*u,.35-.16*u*u),(x-.073,h,-.007),(.078,.031,.006),
                (.008,.036,.008),'ffe9b9',fold='ffcc83')
    for j in range(2):
        p.blade((-.43,.393,.03),(-.78+j*.18,.701+j*.19,.065),(.071,-.04,.07),(0,0,-.065),'fb562e',fold='d43325')
    p.rod((-.513,.494,0),(-.587,.584,0),.093,'fd7939',n=7,top=.06)
    for side in (-1,1):
        p.rod((.46*side,.266,.063),(.677*side,.324+.125*side,-.01),.048,'713934',n=6)
        facet(p,(.683*side,.324+.125*side,-.01),(.089,.088,.088),SILK,8,4)
        x=side*.198
        p.oval((x,.442,-.423),.171,.127,.082,INK,n=12)
        p.oval((x,.44,-.429),.133,.094,.017,'186280',n=12)
        p.beam((x-.047,.388,-.443),(x+.01,.511,-.443),.031,CREAM)
        p.beam((x+.008,.39,-.443),(x+.047,.475,-.443),.012,'9de8e6')
        p.oval((.297*side,.271,-.347),.067,.039,.017,'ff866b',n=8)
    p.beam((-.069,.452,-.421),(.069,.452,-.421),.041,INK)
    halo(p,(0,.306,-.424),.083,.026,.021,INK,n=9,start=198,end=342,aspect=.83)
    p.cut([(-.465,.256),(-.173,.191),(.258,.234),(.42,.154),(.102,.03),(-.188,.047)],-.295,.097,'d93526')
    p.cut([(-.237,.192),(-.722,.241),(-.626,.106),(-.816,.029),(-.402,.058)],-.212,.055,'db2d2b')
    star(p,(.036,.135,-.307),.074,'fcba43','Card')
    def flash(q):
        star(q,(0,0,0),.172,'ffca35','Gold')
        star(q,(.19,.17,.05),.073,SILK,'Card')
    multiples(book,root,'Trick',5,flash)


def cascade(book):
    root=book.part('G3',(61.25,0,19))
    def cash(p):
        # Four ruled faces of the central square meet a circular outer edge.
        paths=[[],[]]
        for j in range(25):
            u,v=cos(j*tau/24),sin(j*tau/24)
            r=.098/max(abs(u),abs(v))
            paths[0].append((r*u,r*v,-.037))
            paths[1].append((.349*u,.349*v,-.037))
        p.band(*paths,(0,0,.074),'ffb428','Card','944725','eca33c')
        halo(p,(0,0,-.057),.348,.045,.115,'ffd755','Gold')
        for j in range(4):
            p.local(rot=(0,0,90*j))
            p.slab((0,.114,0),(.259,.033,.102),'ffdc71','Gold')
            p.slab((0,.226,0),(.125,.036,.095),'a65721')
            p.slab((0,.22,0),(.027,.109,.09),'b55d22')
            p.slab((.166,.162,0),(.046,.045,.093),'ffe896','Gold')
    multiples(book,root,'Cash',13,cash)
    def stream(p):
        for j,c in enumerate(('badfff','fff3b7','8edace')):
            x=(j-1)*.109
            p.blade((x,-.15*j,0),(x*1.19,-.29-.26*j,.015),(.032,0,0),(0,0,-.025),c)
    multiples(book,root,'Foam',13,stream)


def cuckoo(book):
    # The arched hatch sits against the north face, below the original clock.
    p=book.part('G4',(20,0,7),(0,180,0))
    p.slab((0,5.13,-2.13),(1.862,1.796,.403),'783c2a','Kraft',CORE)
    p.cut([(-1.17,5.83),(0,6.985),(1.17,5.83)],-2.369,.292,'984b35',edge='522536')
    p.slab((0,5.01,-2.371),(1.35,1.551,.093),'2a2130')
    p.oval((0,5.72,-2.434),.681,.58,.126,'2a2130')
    for side in (-1,1):
        p.beam((0,6.93,-2.297),(side*1.19,5.806,-2.297),.186,JADE,depth=.662)
        p.beam((0,6.912,-2.636),(side*1.21,5.777,-2.636),.062,'ffcb54')
        p.slab((side*.837,5.034,-2.356),(.156,1.43,.132),'cf803b')
        for j in range(5):
            p.slab((side*.838,4.556+.257*j,-2.435),(.106,.047,.036),SILK)
    p.slab((0,4.279,-2.499),(2.073,.193,1.023),JADE,edge='e1a052')
    star(p,(0,6.491,-2.44),.182,GOLD,'Gold')
    pend=book.part('Pendulum',(0,4.25,-2.476),parent=p)
    pend.rod((0,0,0),(0,-1.146,0),.041,'e38925',n=6)
    pend.oval((0,-1.106,-.073),.28,.28,.146,HONEY,'Gold',16)
    pend.oval((0,-1.106,-.082),.211,.211,.01,JADE,n=16)
    star(pend,(0,-1.106,-.099),.16,SILK,'Card')
    bird=book.part('Cuckoo',(0,4.394,-2.81),parent=p)
    for side in (-1,1):
        bird.slab((side*.157,.054,-.052),(.141,.089,.237),'f5a537')
    facet(bird,(0,.483,0),(.436,.511,.401),'208d90',12,8,lean=-.16)
    facet(bird,(0,.415,-.188),(.336,.329,.287),'ef6241',10,6)
    facet(bird,(0,.995,0),(.508,.441,.465),'1d5069',14,8)
    for side in (-1,1):
        bird.oval((side*.218,1.015,-.418),.209,.214,.147,SILK,n=14)
        eye(bird,(side*.207,1.015,-.436),.091)
        bird.oval((side*.334,.854,-.336),.07,.043,.026,'ff876a',n=8)
        wing=book.part('Wing'+str(side),(.347*side,.728,.008),parent=bird)
        for j in range(3):
            wing.blade((0,0,0),(.596*side,-.101-.184*j,.181-j*.124),(.049,.129,0),(.011,0,-.156),
                       ('1b657d','31a6a2','1f8083')[j])
    for j in range(3):
        bird.blade((0,1.283,0),((j-1)*.229,1.724-.091*abs(j-1),.151),(.103,0,.013),(0,0,-.099),'ec4931')
    fold(bird,[(-.169,.913,-.408),(0,1.031,-.445),(.169,.913,-.408),(0,.779,-.431)],(0,.855,-.731),'ffc336','e88025')


def graduation(book):
    root=book.part('G5',(0,0,131))
    def hat(p):
        p.rod((0,-.304,0),(0,0,0),.339,'20324b',n=10,top=.389)
        p.disc((0,-.204,0),.371,.049,'ab3032',n=10)
        p.slab((0,0,0),(1.039,.068,1.039),'263454',edge='121f30')
        p.disc((0,.059,0),.075,.058,GOLD,'Gold',9)
        p.rod((0,.063,0),(.516,.054,-.469),.019,HONEY,n=5)
        p.rod((.516,.054,-.469),(.604,-.229,-.557),.015,HONEY,n=5)
        p.rod((.626,-.424,-.603),(.604,-.181,-.555),.092,'ffbf31',n=7,top=.027)
        p.disc((.606,-.207,-.556),.063,.053,'e34025',n=7)
    multiples(book,root,'Cap',9,hat)
    def curls(p):
        for i,c in enumerate(('da3542',JADE,'ffc326','ff8e50','8d5a93')):
            p.local(((i-2)*.48,sin(i*1.83)*.655,cos(i*1.11)*.64),(i*71,33*i,20*i))
            p.slab((0,0,0),(.095,.22,.011),c)
    multiples(book,root,'Curls',14,curls)


def make():
    book=Book('GdufeGzEggInlays')
    for cut in (kapok,dim_sum,cascade,cuckoo,graduation): cut(book)
    book.save()
