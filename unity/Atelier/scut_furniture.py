"""Instanced paper furniture for the two SCUT campuses. Dimensions in metres."""
from math import cos, sin, pi, tau
from random import Random
from craft import CORE, CREAM, CUT, GOLD, NAVY, RED, TEAL, Y, tint
from fixtures import open_book, table_lamp
from joinery import SPINES, wall
from scut_levels import INK, STEEL, OAK, EDGE, CLAY
from garden import cushion

MILK,JADE,PINE,LIT,VIOLET='f9efd7','2e7468','1c4c4b','ffe8a6','79526d'


def chair(p,x,z,direction,c):
    for e in (-1,1):
        u=x+e*.203
        for v in (-1,1):p.beam((u,0,z+v*.204),(x+.176*e,.428,z+.166*v),.034,STEEL)
        p.beam((u,.394,z+.187*direction),(u,.924,z+.252*direction),.035,STEEL)
    p.slab((x,.445,z),(.473,.067,.457),c,'Book',EDGE)
    p.slab((x,.806,z+.239*direction),(.465,.211,.052),c,'Kraft',OAK)
    p.slab((x,.887,z+.239*direction),(.263,.024,.06),tint(c,.38))


def monitor(p,x,y,idx):
    p.slab((x,y+.035,.184),(.308,.046,.211),INK)
    p.slab((x,y+.18,.199),(.074,.242,.068),INK)
    wall(p,x,y+.401,.103,.679,.421,.071,INK,'Book',CORE,INK)
    wall(p,x,y+.415,.091,.617,.345,.015,'346775' if idx%2 else '294768','Window',INK)
    for k in range(5):
        width=.171+.08*((k+idx)%4)
        p.slab((x-.261+width/2,y+.531-k*.054,.078),(width,.021,.013),('ffdda0','96dac9','b4d9e6')[k%3])
    p.slab((x-.046,y+.026,-.144),(.508,.04,.188),INK)
    for k in range(4):p.slab((x-.051,y+.048,-.208+.042*k),(.458,.009,.024),'759092')
    p.disc((x+.301,y+.048,-.114),.059,.049,INK,n=8,depth=.097)


def study_pair(p,kind,idx):
    c=[JADE,'426986','a7593a','607553'][idx%4]
    w=1.86;d=.813;y=.754
    p.slab((0,y-.047,0),(w,.094,d),['dea660','d49562','d8b07e','ddad78'][idx%4],'Book',EDGE)
    for sign in (-1,1):
        u=sign*(w/2-.098)
        for side in (-1,1):p.slab((u,.341,side*.325),(.057,.682,.053),STEEL)
        p.slab((u,.18,0),(.047,.059,.676),INK)
        chair(p,sign*.447,-.681,-1,c)
    p.slab((0,.519,.303),(w-.23,.284,.048),STEEL if kind=='screen' else OAK,'Book',EDGE)
    if kind=='screen':
        for i,x in enumerate((-.451,.451)):monitor(p,x,y,idx+i)
    elif kind=='design':
        for i in range(2):
            x=(i-.5)*.83
            p.slab((x,.766,0),(.699,.022,.557),'f9f2d8','Book',EDGE)
            for k in range(4):p.slab((x-.19+k*.126,.783,-.069+.063*k),(.093,.009,.274),'51908a' if k%2 else 'b95739')
            p.slab((x,.789,-.241),(.53,.012,.033),INK)
            p.rod((x-.391,.829,-.22),(x-.391,.829,.209),.052,MILK,'Book',8)
    elif kind=='dining':
        for i in (-1,1):
            x=i*.456
            p.slab((x,.775,0),(.634,.039,.462),c,'Card',CORE)
            p.rod((x,.803,0),(x,.937,0),.09,MILK,'Book',10,.177)
            p.disc((x,.94,0),.159,.01,'c98a43',n=11)
            for j in range(6):p.disc((x+.091*cos(j*tau/6),.956,.092*sin(j*tau/6)),.043,.021,(RED,'80a648','f4da91')[j%3],n=5)
            for j in (-1,1):p.beam((x+.22+.02*j,.819,-.21),(x+.24+.02*j,.819,.201),.014,EDGE)
            p.rod((x-.248,.802,.146),(x-.248,.971,.146),.049,MILK,n=8,top=.061)
    else:
        p.local((-.408,y,.005),(0,idx*6-9,0));open_book(p,.459,c)
        if kind=='lamp':
            p.local((.292,y,.086),(0,24,0));table_lamp(p,c)
        else:
            p.local((.397,y,0),(0,-8,0))
            for i in range(3):p.slab((0,.027+.046*i,0),(.338,.047,.458),(c,MILK,'b6543d')[i],'Book',EDGE)
        p.local()
        p.rod((.712,y,.216),(.712,y+.238,.216),.056,c,n=9,top=.069)
        p.disc((.712,y+.254,.216),.079,.036,MILK,n=9)
        p.slab((-.031,y+.019,-.047),(.016,.021,.351),'a64437')
    if idx%3==1 and kind!='dining':
        p.slab((.456,.509,-.805),(.324,.386,.191),INK,'Kraft',EDGE)
        p.slab((.456,.467,-.929),(.267,.18,.062),OAK,'Kraft',EDGE)
        p.slab((.455,.541,-.967),(.192,.019,.013),GOLD)


def shelves(p,idx,rows=5):
    rng=Random(871+idx*103);w=2.27;top=.094+rows*.37;edge=[EDGE,STEEL,CLAY,'ad824a'][idx%4]
    p.slab((0,top/2,.167),(w,top,.057),'675344','Kraft',EDGE)
    for u in (-1,0,1):p.slab((u*(w*.5-.026),top/2,0),(.049,top,.394),edge,'Kraft',CORE)
    for i in range(rows+1):
        p.slab((0,i*.37+.067,0),(w-.05,.054,.41),'c38c53','Kraft',EDGE)
        if i==rows:continue
        for side in (-1,1):
            u=-1.066 if side<0 else .057;end=u+1.012
            while u+.081<end:
                sw=min(end-u,rng.uniform(.065,.143));sh=rng.uniform(.213,.302);dye=rng.choice(SPINES)
                p.slab((u+sw/2,.094+.37*i+sh/2,-.019),(sw-.009,sh,.292),dye,'Book',tint(dye,.139))
                p.slab((u+sw/2,.137+.37*i,-.169),(sw-.017,.025,.013),MILK)
                if rng.random()<.34:p.slab((u+sw/2,sh+.043+.37*i,-.169),(sw-.015,.021,.012),GOLD,'Gold')
                u+=sw+rng.choice([0,0,0,0,.066])
    p.slab((.607,top+.117,0),(.764,.235,.097),edge,'Book',CORE)
    for j in (-1,1):p.slab((.607+j*.23,top+.117,-.063),(.178,.027,.015),CREAM)


def lounge(p,c):
    for sign in (-1,1):
        p.slab((sign*.916,.367,0),(.168,.624,.837),c,'Kraft',EDGE)
        for j in (-1,1):p.slab((sign*.84,.073,j*.304),(.116,.146,.138),EDGE)
        p.slab((sign*.411,.382,-.039),(.803,.213,.656),tint(c,.18),'Book',CORE)
    p.slab((0,.198,0),(1.742,.148,.803),c,'Kraft',EDGE)
    p.slab((0,.612,.318),(1.87,.641,.198),c,'Book',EDGE)
    p.local((.566,.68,.039),(9,0,17));p.slab((0,0,0),(.361,.347,.144),'d0924d','Origami',EDGE);p.local()


def round_table(p,idx,food=False):
    dye=['497366','b35743','486788','957541'][idx%4]
    p.disc((0,.073,0),.343,.063,INK,n=14)
    p.rod((0,.069,0),(0,.699,0),.069,STEEL,n=8)
    p.disc((0,.751,0),.682,.073,'cf9460','Book',20,edge=EDGE)
    for i in range(4):
        p.local((0,0,0),(0,i*90,0))
        chair(p,0,1.044,1,dye)
        if food:
            p.disc((0,.789,.431),.157,.039,MILK,n=11)
            p.rod((-.217,.752,.34),(-.217,.942,.34),.056,dye,n=7,top=.072)
            for k in (-1,1):p.slab((.217+k*.018,.77,.404),(.011,.019,.321),EDGE)
            for j in range(3):p.disc((.072*cos(j*2),.817,.431+.066*sin(j*2)),.061,.031,('e59753','67954d','c65833')[j],n=6)
        elif i%2==0:
            p.slab((0,.777,.393),(.297,.048,.382),MILK,'Book',dye)
            for j in range(4):p.slab((0,.803,.299+.046*j),(.218,.006,.015),INK)
        else:p.rod((0,.751,.397),(0,.911,.397),.068,MILK,n=9,top=.074)
    p.local()
    p.rod((0,.751,0),(0,.96,0),.142,dye,'Kraft',8,.091)
    for j in range(5):
        q=(.134*cos(j*1.25),1.113+.129*(j%2),.14*sin(j*1.25))
        p.beam((0,.931,0),q,.021,STEEL)
        p.rod(q,(q[0],q[1]+.07,q[2]),.038,'eda14f' if j%2 else MILK,'Origami',6,.083)


def platform(p,w=2.28,d=.845,c=JADE):
    p.slab((0,.434,0),(w-.101,.832,d-.097),c,'Kraft',EDGE)
    p.slab((0,.877,0),(w,.096,d),MILK,'Book',OAK)
    for k in range(5):
        u=(k-2)*(w-.167)/5
        p.slab((u,.447,-d/2+.038),((w-.167)/5-.018,.673,.034),'e0c4a0','Kraft',STEEL)
        p.slab((u,.685,-d/2-.013),(.143,.027,.061),INK)



def laboratory(p,kind,idx):
    platform(p,c=STEEL)
    if kind=='boat':
        for x in (-.471,.513):p.rod((x,.931,0),(x,1.106,0),.046,EDGE,n=7)
        for s in (-1,1):
            p.panel([(-.987,1.282,0),(-.698,1.283,s*.251),(.644,1.282,s*.272),(.989,1.371,0),(.664,1.077,0),(-.693,1.077,0)],(0,-.017,0),RED if s==-1 else CLAY,'Origami',CORE)
        p.flat([(-.967,0),(-.69,-.247),(.638,-.27),(.974,0),(.638,.27),(-.69,.247)],1.283,.036,MILK)
        p.slab((-.341,1.421,0),(.695,.274,.354),MILK,'Book',EDGE)
        p.slab((-.331,1.479,-.192),(.573,.094,.033),INK)
        p.rod((.157,1.281,0),(.157,2.061,0),.023,STEEL,n=7)
        p.cut([(.178,2.028),(.178,1.376),(.77,1.376)],-.017,.035,'5eaba8','Origami',EDGE)
    elif kind=='robot':
        p.disc((0,1.115,0),.324,.189,STEEL,n=12)
        pts=[(0,1.066,0),(-.424,1.62,0),(.089,2.003,0),(.638,1.701,0)]
        p.stroke(pts,.176,'d48e32','Kraft',.295)
        for x,y,z in pts[1:]:
            p.oval((x,y,-.194),.124,.124,.391,INK,n=10)
            p.oval((x,y,-.21),.068,.068,.032,MILK,n=9)
        for j in (-1,1):p.stroke([(.636,1.69,0),(.639+j*.124,1.552,0),(.622+j*.108,1.397,0)],.048,STEEL)
        p.slab((.628,1.01,0),(.287,.169,.246),CLAY)
    elif kind=='optics':
        p.slab((0,.966,0),(2.019,.082,.376),INK)
        for k in range(5):
            x=(k-2)*.413
            p.slab((x,1.211,0),(.042,.419,.081),STEEL)
            p.rod((x-.032,1.487,0),(x+.032,1.487,0),.218,STEEL,n=12)
            p.rod((x-.047,1.487,0),(x+.048,1.487,0),.173,'86d0c8','Cellophane',12)
        p.beam((-.93,1.49,0),(.931,1.49,0),.022,'ff7652','Lamplight')
    elif kind=='scope':
        for x in (-.521,.521):
            p.slab((x,.982,0),(.443,.095,.539),MILK)
            p.stroke([(x,1,.159),(x,1.529,.182),(x,1.67,-.08)],.117,MILK,'Kraft',.122)
            p.slab((x,1.261,-.031),(.358,.048,.311),INK)
            p.rod((x,1.436,-.077),(x,1.873,-.22),.071,INK,n=8)
            p.disc((x,1.297,-.077),.069,.021,LIT,'Lamplight',10)
            p.oval((x,1.466,.096),.102,.102,.098,STEEL,n=9)
    elif kind=='circuit':
        for i in (-1,1):
            x=i*.517
            wall(p,x,1.254,-.112,.86,.502,.372,MILK,'Kraft',INK)
            wall(p,x-.097,1.262,-.149,.527,.361,.069,INK,'Window',EDGE)
            p.stroke([(x-.33+k*.029,1.26+.106*sin(k*.71+idx+i),-.16) for k in range(17)],.014,'89efab','Lamplight')
            for v in (1.17,1.34):p.oval((x+.298,v,-.217),.054,.054,.094,STEEL,n=8)
            p.slab((x,.957,-.263),(.647,.054,.203),JADE)
            for j in range(7):p.slab((x+(j-3)*.081,.999,-.239),(.044,.045,.092),INK if j%2 else GOLD)
    elif kind=='reception':
        monitor(p,-.437,.926,1)
        for j in range(5):p.slab((.541,.958+j*.054,.021),(.482,.051,.366),[CLAY,STEEL,INK][j%3],'Book',EDGE)
        p.slab((.895,1.1,-.182),(.17,.344,.089),JADE,'Book',EDGE)
    else:
        for i in (-1,1):
            x=i*.521
            p.slab((x,.946,0),(.844,.04,.697),STEEL,'Book',EDGE)
            for j in range(5):
                v=(j-2)*.143;top=.09+(.4+.31*cos(j*1.52+i+idx))*(.66 if j%2 else 1)
                p.slab((x+v,.966+top*.5,.058+.127*sin(j)),(.114,top,.306),[MILK,CLAY,'dda557',STEEL,'8aafa6'][j],'Book',EDGE)
                p.slab((x+v,.977+top,.058+.127*sin(j)),(.133,.028,.332),MILK)


def grand(p):
    # Curved piano case with a lid, strings, foot pedals and keys.
    profile=[(-.762,-.84),(.762,-.84),(.762,.089),(.651,.237),(.341,.316),(.081,.851),(-.124,.988),(-.486,.963),(-.762,.769)]
    for x,z in ((-.629,-.63),(.629,-.63),(-.467,.76)):
        p.rod((x,.07,z),(x,.69,z),.051,INK,'Kraft',8,.091)
        p.disc((x,.079,z),.081,.052,GOLD,'Gold',8)
    p.flat(profile,.992,.319,INK,'Book','131f2b')
    p.flat([(x*.926,z*.898) for x,z in profile],1.013,.021,OAK,'Book',GOLD)
    for i in range(22):
        x=(i-11)*.057;p.beam((x,1.031,-.469),(x,1.031,.764 if i<12 else .081),.012,GOLD,'Gold')
    p.slab((0,.733,-.887),(1.467,.099,.381),INK)
    p.slab((0,.819,-.964),(1.341,.076,.236),MILK,'Book',EDGE)
    for k in range(36):
        x=(k-17.5)*.036
        p.slab((x,.861,-.961),(.003,.008,.24),INK)
        if k%7 not in (0,3):p.slab((x,.892,-.925),(.022,.071,.135),INK)
    p.panel([(x,1.047+(x+.762)*.5,z) for x,z in profile],(0,.049,0),INK,'Book',GOLD)
    p.beam((.63,.974,-.153),(.637,1.746,-.139),.043,GOLD,'Gold')
    p.slab((0,.486,-1.349),(.79,.101,.396),'622c29','Book',EDGE)
    for x in (-.297,.297):p.slab((x,.22,-1.349),(.094,.447,.219),INK)
    for x in (-.107,0,.107):p.slab((x,.111,-.796),(.047,.043,.277),GOLD,'Gold')


def dorm(p,idx):
    c=[STEEL,CLAY,'46779b','85965a'][idx%4]
    for u in (-.981,.981):
        for v in (-.435,.435):p.slab((u,1.036,v),(.065,2.073,.065),STEEL)
        p.slab((u,1.885,0),(.068,.069,.881),STEEL)
    p.slab((0,1.627,0),(2.043,.112,.928),OAK,'Book',EDGE)
    p.slab((0,1.745,0),(1.946,.134,.868),MILK,'Book',EDGE)
    p.slab((.316,1.825,0),(1.278,.123,.879),c,'Book',EDGE)
    for i in range(7):p.slab((-.219+.182*i,1.894,0),(.038,.018,.876),tint(c,.27))
    p.slab((-.693,1.866,0),(.379,.118,.61),CREAM,'Book',EDGE)
    for j in range(2):p.slab((.178,1.905+.138*j,-.442),(1.611,.039,.04),STEEL)
    for j in range(6):p.slab((-.749,.19+.28*j,-.433),(.478,.041,.042),STEEL)
    p.slab((-.521,.862,-.435),(.044,1.712,.043),STEEL)
    p.slab((-.048,.734,.057),(1.103,.077,.663),OAK,'Book',EDGE)
    monitor(p,-.076,.774,idx)
    chair(p,-.051,-.465,-1,c)
    p.slab((.715,.786,.061),(.488,1.573,.796),'d8ab7e','Kraft',EDGE)
    p.slab((.715,.81,-.351),(.423,1.427,.049),MILK,'Book',EDGE)
    p.slab((.646,.809,-.394),(.039,.192,.044),INK)


def cabinet(p,idx):
    p.slab((0,1.068,0),(.962,2.136,.694),INK,'Kraft',STEEL)
    for j in range(11):
        y=.227+j*.162
        p.slab((0,y,-.36),(.826,.127,.04),STEEL,'Kraft',EDGE)
        p.slab((-.13,y,-.385),(.416,.064,.019),NAVY)
        for k in range(3):p.slab((.197+k*.066,y,-.386),(.034,.033,.022),LIT if (k+j+idx)%4 else '6cefc9','Lamplight')


def planter(p,idx):
    p.slab((0,.236,0),(2.122,.471,.798),'e5d5b4','Kraft',EDGE)
    p.slab((0,.482,0),(2.161,.062,.857),MILK,'Book',OAK)
    p.slab((0,.515,0),(1.977,.043,.723),'71503b','Kraft',EDGE)
    for k in range(8):
        x=(k-3.5)*.245;z=.149*(1 if k%2 else -1)
        cushion(p,(x,.656,z),.298,.83,('72934f','98ad5e','4b805a')[(k+idx)%3],Y,k)
        if k%3==0:
            p.rod((x,.583,z),(x,1.046,z),.023,STEEL,n=5)
            p.rod((x,1.047,z),(x,1.183,z),.054,('d96845','f9b237','f9f5d1')[idx%3],'Origami',7,.132)
