"""Parked vehicles, covered bicycle parking and barrier-free kerbs.
The long side of each vehicle runs along local X. Positive X faces forward.
"""
from math import pi,cos,sin,tau
from craft import CORE,CREAM,CUT,NAVY,GOLD,RED,Y,TEAL,tint
from fixtures import bicycle
from joinery import wall
from scut_levels import STEEL,INK,CLAY,EDGE,OAK

WHITE,GLASS,RUBBER,ALLOY,LAMP,STOP='f5efe1','466677','28333b','ced0bd','ffeaa4','bd2c28'


def wheel(p,x,z,r,side):
    a=r*.96
    p.oval((x,a,z-.103),r,r,.206,RUBBER,'Book',24,'424448')
    v=z+side*.108
    p.oval((x,a,v-.016),r*.696,r*.696,.031,ALLOY,'Kraft',18,INK)
    v+=side*.02
    p.oval((x,a,v-.007),r*.531,r*.531,.014,INK,'Book',16)
    for j in range(6):
        t=j*tau/6
        p.beam((x,a,v+.021*side),(x+r*.567*cos(t),a+r*.567*sin(t),v+.021*side),r*.12,ALLOY)
    p.oval((x,a,v-.023),r*.222,r*.222,.046,WHITE,'Kraft',8,EDGE)


def car(p,index):
    c=('f2efdf','387688','ba5643','466783','ceb286')[index%5]
    w=.884;t=1.509 if index%2 else 1.429
    p.slab((0,.297,0),(4.176,.123,1.601),RUBBER,'Kraft',INK)
    body=[(-2.147,.334),(-2.218,.653),(-2.166,.973),(-1.444,1.067),(-.892,t),(.641,t),(1.373,.964),(2.023,.831),(2.181,.655),(2.146,.327)]
    p.cut(body,-w,w*2,c,'Kraft',tint(c,-.116),c)
    for side in (-1,1):
        v=side*(w+.016)
        for pts in ([(-1.32,1.047),(-.857,t-.071),(-.287,t-.071),(-.289,1.008)],[(-.198,1.002),(-.198,t-.071),(.61,t-.071),(1.217,.965)]):
            p.cut(pts,v-.018,.036,GLASS,'Window',INK,GLASS)
        p.stroke([(-1.279,.962,v),(-.122,.909,v),(1.56,.852,v)],.037,INK)
        p.stroke([(-.24,.931,v),(-.236,.424,v),(.995,.431,v),(1.112,.944,v)],.016,tint(c,-.33))
        for x in (-1.031,.112):p.slab((x,.83,v),(.189,.036,.073),ALLOY)
        p.slab((.921,1.035,side*.979),(.249,.122,.227),c,'Kraft',INK)
        p.slab((.801,1.039,side*1.021),(.041,.081,.162),GLASS,'Window')
        p.slab((0,.364,v),(3.81,.077,.043),tint(c,-.26))
        for x in (-1.404,1.412):wheel(p,x,side*.831,.341,side)
        p.slab((-2.207,.773,side*.647),(.079,.171,.389),STOP,'Book',EDGE)
        p.slab((2.151,.68,side*.62),(.09,.141,.407),LAMP,'Lamplight')
        p.slab((2.186,.655,side*.813),(.055,.092,.087),'ffac43','Lamplight')
        # Lightly raked, inset windscreens and a separate licence plate.
        x0,x1,y0=(.643,1.389,.953) if side==1 else (-.896,-1.435,1.077)
        p.panel([(x0,t+.008,-.77),(x0,t+.008,.77),(x1,y0+.024,.779),(x1,y0+.024,-.779)],(0,-.024,0),GLASS,'Window',INK,GLASS)
        for j in (-1,1):p.beam((x0,t+.01,j*.783),(x1,y0+.03,j*.781),.05,c)
        p.slab(((2.201 if side>0 else -2.219),.508,0),(.044,.159,.497),'296d98','Kraft',INK)
        for j in range(6):p.slab((side*2.25,.513,(j-2.5)*.063),(.021,.066,.034),WHITE)
    p.slab((-.089,t+.021,0),(1.27,.028,1.72),c,'Book',EDGE)
    p.slab((2.179,.624,0),(.046,.139,.674),INK)
    p.slab((2.211,.64,0),(.029,.024,.633),ALLOY)


def shuttle(p,index):
    c=('2a686f','a84f37')[index%2];a=3.652;d=1.084
    p.cut([(-a,.356),(-a,2.771),(-a+.162,2.927),(a-.423,2.927),(a,2.537),(a,.434),(a-.16,.294),(-a+.07,.293)],-d,2*d,WHITE,'Kraft','d9d9c9',WHITE)
    p.slab((0,.35,0),(7.22,.216,2.149),INK)
    p.slab((-.264,2.969,0),(6.524,.122,2.063),ALLOY,'Book',INK)
    p.slab((-.41,3.099,0),(2.394,.227,1.603),'e4dbcd','Book',INK)
    for i in range(2):
        u=-.941+i*1.043
        p.disc((u,3.24,0),.393,.033,'566a68',n=12)
        for v in (-.18,0,.18):p.slab((u+v,3.259,0),(.043,.029,.627),ALLOY)
    for side in (-1,1):
        v=side*(d+.019)
        p.slab((0,.626,v),(7.286,.497,.055),c,'Kraft',INK)
        p.slab((0,.937,v),(7.279,.081,.052),GOLD,'Gold')
        p.slab((-.128,2.031,v),(7.001,1.263,.047),INK)
        for i in range(7):
            x=-3.141+i*.962
            p.slab((x,2.033,v+side*.035),(.847,1.107,.053),['4a7883','4d6979','799999'][i%3],'Window',INK)
            p.slab((x,2.336,v+side*.067),(.857,.05,.024),INK)
            if i%3==0:p.slab((x,2.472,v+side*.08),(.824,.144,.033),'e7d09f','Book',EDGE)
            if i%3!=0:
                p.beam((x-.35,1.683,v+side*.065),(x-.13,2.149,v+side*.065),.05,'91b5b8','Cellophane')
        if side<0:
            for x in (1.992,2.495):
                p.slab((x,1.46,v-.101),(.491,2.187,.064),INK)
                p.slab((x,1.591,v-.146),(.391,1.713,.034),GLASS,'Window')
                p.slab((x,1.003,v-.173),(.397,.058,.019),GOLD)
        for u in (-2.127,2.779):wheel(p,u,side*1.051,.481,side)
        p.slab((-.134,1.174,v+side*.063),(3.16,.389,.043),c,'Book',INK)
        p.slab((-3.66,.93,side*.858),(.071,.27,.28),STOP,'Kraft',INK)
        p.slab((3.674,.883,side*.833),(.081,.206,.316),LAMP,'Lamplight')
        p.slab((3.746,.814,side*.826),(.041,.067,.272),'ff9d43','Lamplight')
        p.stroke([(3.426,2.579,v),(3.491,2.528,side*1.274),(3.782,2.437,side*1.272)],.059,INK)
        p.slab((3.778,2.318,side*1.276),(.078,.335,.196),INK,'Kraft',EDGE)
        p.slab((3.72,2.318,side*1.276),(.041,.302,.159),GLASS,'Window')
    p.slab((-3.66,1.996,0),(.061,1.301,1.942),GLASS,'Window',INK)
    p.slab((3.676,1.871,0),(.067,1.329,2.035),GLASS,'Window',INK)
    p.slab((3.716,2.376,0),(.046,.331,1.645),INK)
    p.slab((3.687,.583,0),(.054,.193,.586),GOLD,'Gold')
    for side in (-1,1):p.beam((3.711,1.268,side*.766),(3.727,1.55,side*.123),.036,INK)


def cart(p):
    p.slab((0,.347,0),(2.852,.262,1.31),STEEL,'Kraft',INK)
    p.slab((-.677,.851,0),(1.487,.747,1.257),'e3e4dc','Book',EDGE)
    p.slab((1.231,.644,0),(.432,.343,1.298),'94be9f','Kraft',INK)
    p.slab((.355,.648,0),(.512,.142,1.189),OAK)
    p.slab((.129,.856,0),(.107,.457,1.19),EDGE)
    p.slab((.09,1.877,0),(2.894,.126,1.511),'699669','Book',STEEL)
    for side in (-1,1):
        for x in (-.953,1.062):wheel(p,x,.618*side,.286,side)
        for x in (-1.272,1.21):p.beam((x,.558,.594*side),(x*.856,1.831,.606*side),.063,STEEL)
        p.slab((-.677,.829,.639*side),(1.36,.29,.047),STEEL)
        p.slab((1.444,.731,side*.44),(.064,.119,.243),LAMP,'Lamplight')
    p.panel([(1.314,.851,-.568),(1.314,.851,.568),(1.063,1.821,.568),(1.063,1.821,-.568)],(-.018,0,0),'7cbbc1','Cellophane')
    for j in range(3):
        p.slab((-1.07+.39*j,1.393,0),(.361,.344,.59),('dba15e','c38848','c69065')[j],'Kraft',EDGE)
        p.slab((-1.07+.39*j,1.561,0),(.059,.018,.613),WHITE)


def bicycles(guide,p,idx):
    p.slab((0,.009,0),(4.619,.02,2.219),'899987','Kraft',INK)
    for k in range(6):p.slab(((k-2.5)*.881,.029,0),(.039,.02,2.121),WHITE)
    for k in range(5):
        x=(k-2)*.881
        p.stroke([(x-.29,.029,.56),(x-.29,.711,.56),(x+.29,.711,.56),(x+.29,.029,.56)],.044,STEEL)
        if k==(idx%7):continue
        dye=[CLAY,JADE,'4d80ac','d19c40','428f98'][(k+idx)%5]
        guide.linked(p,('bike',dye),(x,.039,-.041),-90+((k+idx)%3-1)*4,lambda q:bicycle(q,dye))
    for sign in (-1,1):p.slab((sign*2.234,.067,0),(.069,.068,2.113),WHITE)


JADE='447d66'


def bay(p,w,d):
    p.slab((0,.013,0),(w,.031,d),'858c89','Kraft',EDGE)
    for side in (-1,1):
        p.slab((side*(w/2-.157),.043,0),(.099,.021,d-.23),WHITE)
        p.slab((0,.043,side*(d/2-.139)),(w-.261,.023,.091),WHITE)
        p.slab((side*(w/2-.209),.048,d*.353),(.139,.022,.613),GOLD)
        p.slab((side*min(1.24,w*.32),.127,d*.402),(.883,.161,.13),RUBBER)
        for t in (-.221,0,.221):p.slab((side*min(1.24,w*.32)+t,.217,d*.402),(.102,.028,.142),GOLD)
