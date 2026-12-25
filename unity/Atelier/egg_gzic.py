"""GZIC: a building with eyes, stars in the gallery and a whale carrying a lighthouse."""
from math import sin, cos, pi, tau
from craft import Book, CREAM, CORE, GOLD, NAVY, tint
from egg_folds import INK, SILK, SEAL, JADE, HONEY, eye, facet, halo, star, multiples, fold


def eyes(book):
    # First edition's 2.942 m diameter circular reveals. The five-storey reprint
    # is matched to its fourth landing by the binder; both have the same centres in X.
    root=book.part('I1',(-54,0,-20),(0,180,0))
    for i,side in enumerate((-1,1)):
        reveal=book.part('Oculus'+str(i),(side*9.96,9.6156,9.95),parent=root)
        iris=book.part('Shutter'+str(i),parent=reveal)
        iris.oval((0,0,0),1.439,1.439,.076,'fff4d6',n=42,edge='752f28')
        halo(iris,(0,0,-.025),1.449,.104,.046,'e7b64b','Gold',36)
        halo(iris,(0,0,-.052),1.362,.071,.056,'224966','Card',36)
        for j in range(16):
            iris.local(rot=(0,0,j*22.5))
            iris.slab((0,1.401,-.059),(.041,.074,.032),INK)
        iris.local()
        pupil=book.part('Pupil'+str(i),(0,0,-.089),parent=iris)
        pupil.oval((0,0,0),.833,.849,.039,'107474',n=28)
        pupil.oval((0,0,-.025),.683,.703,.041,INK,n=22)
        for j in range(6):
            pupil.local(rot=(0,0,j*60))
            pupil.cut([(-.048,.772),(.059,.767),(.255,.649)],-.043,.013,'67c4af')
        pupil.local()
        pupil.oval((-.284,.271,-.071),.212,.211,.076,CREAM,'Lamplight',16)
        star(pupil,(.256,-.193,-.077),.206,'e9ffdd','Lamplight')
        brow=book.part('Brow'+str(i),(0,1.627,-.057),parent=reveal)
        halo(brow,(0,-1.72,0),1.805,.167,.13,'522534',n=18,start=49,end=131)
        for j in range(3):
            x=side*(.583+j*.227)
            brow.beam((x,.051-.299*j*.38,0),(x+side*.126,.359-.101*j,.014),.098,'522534')


def gallery(book):
    # Use the inside of each canopy bay. All suspended pieces clear a 1.6 m reader.
    root=book.part('I2',(-35,0,0))
    colors=('de5c3d','379ba9','de8e4c','4074a4','df5861','388578','f3b44b','419abb','e7642c','865aaf')
    for j in range(10):
        bay=book.part('SkyBay'+str(j),(0,3.49,(j-4.5)*3.355),parent=root)
        side=1 if j%2 else -1
        hue=colors[j];u=1.496*side;v=0
        y=-.72-.132*(j%3)
        bay.rod((u,0,v),(u,y,v),.011,'f5bf76',n=5)
        # Paper planets have separate polar caps, a scored equatorial band and oblique ring.
        planet=book.part('Planet'+str(j),(u,y,v),parent=bay)
        r=.278+.05*(j%3)
        facet(planet,(0,0,0),(r,r,r),hue,12,7,alternate=tint(hue,.14))
        planet.local(rot=(21+6*(j%3),0,side*(18+j%3*8)))
        planet.ring((0,.019,0),r*1.79,.066,.031,'ffe391','Lamplight',n=30)
        planet.ring((0,.009,0),r*1.451,.031,.02,'ffbb4a','Gold',n=27)
        planet.disc((0,r*.75,0),r*.655,.062,'ffaf62',n=13)
        # Small constellations cross the opposite slope of the roof.
        line=[]
        for i in range(6):
            x=side*(-2.231+i*.541);y=-.471-.232*sin(i*2.535+j*1.87)-.157*abs(x)
            z=sin(i*2.7+j)*.575
            line.append((x,y,z))
            star(bay,(x,y,z),.197 if i%3==0 else .124,'fff8b8','Lamplight',points=4+(i+j)%2,inset=.48)
            bay.rod((x,y+.064,z),(x,.055,z),.009,'ab8250',n=4)
        bay.stroke(line,.023,'ffe887','Lamplight')
        for sign in (-1,1):
            for k in range(4):
                x=2.293*sign; z=-1.401+k*.918
                star(bay,(x,-.786-.181*(k%2),z),.067,'fff7a3')
                bay.rod((x,-.791-.181*(k%2),z),(x,.012,z),.009,'f8cf6a',n=4)


def automaton(book):
    # Tiny workbench mounted to the right of E5, with plan sheets and a winding key.
    p=book.part('I3',(10.52,0,41.24))
    p.slab((0,1.054,-.198),(3.606,.175,1.034),'21575d',edge='cc9257')
    p.slab((0,1.156,-.203),(3.546,.031,.961),'5c999b',edge=SILK)
    for j in range(12):
        p.slab(((j-5.5)*.282,1.175,-.626),(.026,.012,.11 if j%3==0 else .061),SILK)
    for side in (-1,1):
        x=1.41*side
        p.beam((x,.364,.189),(x,1.04,-.506),.092,'256e74')
        p.slab((x,.679,.183),(.1,.764,.106),'a7673b')
    p.local((1.196,1.182,-.147),(0,16,0))
    p.slab((0,0,0),(.725,.024,.71),'427ba5',edge='fff1cf')
    for j in range(8):
        for rot in (0,1):
            v=(j-3.5)*.078
            p.slab((v if rot else 0,.017,0 if rot else v),(.009 if rot else .622,.006,.622 if rot else .009),'90bcda')
    p.ring((0,.027,0),.22,.023,.011,SILK,n=16)
    p.local()
    for j in range(3):
        x=-1.448+j*.123
        p.rod((x,1.198,-.301),(x,1.198,.236),.053,('e85031','ebad23','1d5d9d')[j],n=6)
        p.rod((x,1.198,-.302),(x,1.198,-.411),.054,'e4b577',n=6,top=.008)
    body=book.part('Tinker',(0,1.188,-.197),parent=p)
    body.slab((0,.154,0),(.806,.239,.512),'1c6d73',edge='134359')
    for k in range(3):
        x=(k-1)*.308
        body.oval((x,.151,-.296),.149,.149,.571,'25324a',n=12)
        body.oval((x,.151,-.312),.089,.089,.087,HONEY,n=10)
        body.oval((x,.151,-.324),.046,.046,.027,'913826',n=7)
    body.slab((0,.435,.03),(.621,.398,.404),'df5a2c',edge='9e3b24')
    body.slab((0,.442,-.189),(.547,.303,.046),'215567',edge='113945')
    for j in range(5):
        body.slab((.195-.047*j,.479,-.221),(.029,.078,.012),'61cbc3' if j<4 else HONEY)
    body.oval((-.134,.45,-.235),.083,.083,.039,'ffec96','Lamplight',10)
    body.rod((0,.51,0),(0,.807,0),.112,'184654',n=10)
    head=book.part('TinkerGaze',(0,.939,0),parent=body)
    head.slab((0,0,0),(.853,.488,.484),'f39730',edge='e75d28')
    head.slab((0,0,-.231),(.773,.412,.114),'254551',edge='153744')
    for sign in (-1,1):
        x=.205*sign
        head.oval((x,.037,-.329),.184,.184,.159,'12273b',n=16)
        halo(head,(x,.037,-.346),.173,.028,.037,'66aeac',n=16)
        head.oval((x,.047,-.353),.112,.119,.037,'92e1dc','Window',n=14)
        head.oval((x,.044,-.378),.067,.077,.039,'15576c',n=12)
        head.oval((x-.019,.081,-.39),.026,.026,.015,CREAM,'Lamplight',8)
        head.slab((.445*sign,.012,0),(.092,.168,.195),JADE)
    head.beam((.086,.231,0),(.189,.478,.021),.043,INK)
    facet(head,(.189,.487,.021),(.067,.071,.068),'ff5741',8,5)
    head.slab((0,.23,-.187),(.892,.051,.371),'ffc046',edge='e25d28')
    key=book.part('Windup',(-.385,.426,.013),parent=body)
    key.rod((0,0,0),(-.32,0,0),.043,'f6b539','Gold',7)
    key.local((-.294,0,0),(0,90,0))
    for v in (-1,1):halo(key,(0,.112*v,0),.123,.046,.048,HONEY,'Gold',n=14)
    arm=book.part('Arm',(.329,.496,-.037),parent=body)
    arm.beam((0,0,0),(.229,.109,0),.09,JADE)
    arm.oval((.244,.127,-.081),.118,.118,.156,'d75c29',n=10)
    arm.oval((.244,.127,-.087),.064,.064,.034,INK,n=9)
    arm.beam((.248,.119,0),(.391,.353,0),.071,HONEY)
    arm.cut([(.351,.279),(.292,.491),(.361,.564),(.422,.428),(.557,.482),(.546,.348),(.454,.284)],-.051,.111,'467785',edge='183a59')


def bus(book):
    # A lost toy bus. Its route is the length of the existing station bench.
    p=book.part('I4',(-27,0,68),(0,180,0))
    for side in (-1,1):
        p.slab((0,.597,side*.186),(4.49,.011,.019),'f3ad48')
    for j in range(17): p.slab(((j-8)*.256,.597,0),(.119,.011,.027),SILK)
    q=book.part('Shuttle',(0,.61,0),parent=p)
    q.slab((0,.293,0),(1.469,.239,.504),'12655e',edge='125768')
    q.slab((0,.474,0),(1.452,.271,.482),'8ec8c7',edge='2b5b75')
    q.slab((0,.622,0),(1.482,.076,.531),'fff4ce',edge='d69d56')
    q.slab((0,.679,0),(.663,.053,.397),'dedac5')
    for j in range(6):
        q.slab((.071*j-.18,.714,0),(.033,.031,.299),'374754')
    for j in range(6):
        q.slab(((j-2.5)*.281,.477,0),(.041,.284,.509),SILK)
    q.slab((0,.352,0),(1.475,.07,.521),'ffbb33')
    q.slab((0,.182,0),(1.493,.055,.514),INK)
    for side in (-1,1):
        x=side*.706
        q.slab((x,.242,0),(.094,.107,.531),'f5efd0')
        for v in (-1,1):
            q.slab((x*1.071,.249,.17*v),(.034,.069,.136),'ffd451' if side>0 else 'ce3b29','Lamplight')
        q.oval((side*.491,.152,-.279),.143,.142,.558,INK,n=14)
        wheel=book.part('Tyre'+str(side),(side*.491,.152,-.286),parent=q)
        wheel.oval((0,0,0),.094,.092,.081,'b8e7db',n=10)
        wheel.oval((0,0,-.013),.044,.044,.048,INK,n=9)
        for j in range(4):
            wheel.local(rot=(0,0,j*90))
            wheel.oval((0,.067,-.014),.013,.013,.026,'187577',n=6)
    # Tiny cut faces are attached to the glazing like stickers, with a waving paw.
    for i in range(4):
        x=(i-1.99)*.281
        dye=['ee933d','f6e3bf','ae8060','f7bc50'][i]
        q.oval((x,.448,-.258),.099,.081,.036,dye,n=12)
        for side in (-1,1):
            q.cut([(x+side*.027,.511),(x+side*.084,.559),(x+side*.088,.478)],-.259,.027,dye)
            q.oval((x+side*.039,.453,-.269),.013,.016,.018,INK,n=8)
        q.oval((x,.425,-.273),.012,.009,.026,'b44d33',n=7)
    q.slab((.549,.474,-.26),(.203,.126,.051),'133852')
    for i in range(3):q.slab((.549+(i-1)*.047,.478,-.291),(.02,.062,.016),HONEY,'Lamplight')
    flag=book.part('Flag',(-.621,.654,.051),parent=q)
    flag.rod((0,0,0),(0,.316,0),.014,INK,n=5)
    flag.cut([(0,.164),(0,.324),(.304,.286),(.244,.218),(.296,.168)],0,.016,'ed5037')
    star(flag,(.109,.246,-.015),.055,HONEY,'Card',5,.49)
    stop=book.part('BenchStop',(-1.927,.594,.153),parent=p)
    stop.disc((0,.034,0),.119,.026,JADE,n=10)
    stop.rod((0,.031,0),(0,.818,0),.018,'276553',n=6)
    stop.oval((0,.756,-.056),.143,.142,.086,'186965',n=14)
    stop.oval((0,.756,-.069),.116,.116,.026,SILK,n=14)
    stop.slab((0,.756,-.087),(.144,.074,.043),JADE)
    for x in (-.041,.041):stop.oval((x,.707,-.105),.019,.019,.038,INK,n=7)


def whale(book):
    root=book.part('I5',(-107,0,-106.16),(0,180,0))
    q=book.part('SkyWhale',(0,6.4,0),parent=root)
    # Cross sections shift in height and width along the spine, meeting a narrow tail stock.
    outline=[(-2.98,.123,.42,.53),(-2.76,.071,.791,.834),(-2.317,.021,1.14,1.096),(-1.368,-.056,1.33,1.207),
             (-.191,-.094,1.301,1.224),(.721,-.126,1.073,1.061),(1.557,-.092,.766,.803),
             (2.184,.074,.482,.573),(2.821,.326,.258,.326),(3.21,.517,.178,.241)]
    def loop(item):
        x,y,h,w=item
        return [(x,y+h*cos(tau*i/16),w*sin(tau*i/16)) for i in range(16)]
    prev=loop(outline[0]);q.face(prev,'367698')
    for j,st in enumerate(outline[1:]):
        nxt=loop(st)
        for i in range(16):
            dye=('68c5ce' if i in (4,11) else ('f4f2d2' if j%2 else 'b3e2db') if 5<=i<11 else
                 '286888' if i in (2,3,12,13) else '234969')
            q.face([prev[i-1],prev[i],nxt[i],nxt[i-1]],tint(dye,.049*(j%3)))
        prev=nxt
    q.face(prev,'38799a')
    for side in (-1,1):
        z=side*1.143
        q.oval((-1.937,.081,z-.071),.189,.199,.144,INK,n=16)
        q.oval((-1.993,.136,z-.082),.061,.063,.16,SILK,n=9)
        q.oval((-1.624,-.12,z-.091),.164,.09,.183,'ff887c',n=12)
        q.stroke([(-2.986,-.18,.469*side),(-2.755,-.327,.763*side),(-2.41,-.422,1.064*side),
                  (-2.23,-.345,1.095*side)],.043,'1c3d58')
        for j in range(6):
            x=-1.493+j*.447
            q.oval((x,.496+.141*sin(j*1.47),side*(1.129-.076*(x+.621)**2)-.057),.069,.064,.136,'87d6c9',n=9)
        fin=book.part('Flipper'+str(side),(-.284,-.281,1.026*side),parent=q)
        fold(fin,[(0,0,0),(.526,.192,.129*side),(1.82,-.621,.991*side),(.841,-.663,.791*side),(.24,-.466,.319*side)],
             (.674,-.304,.617*side),'307d9c','429eae')
    tail=book.part('Flukes',(3.12,.46,0),parent=q)
    for side in (-1,1):
        fold(tail,[(0,0,0),(.049,.368,side*.547),(.589,.89,side*1.17),(1.028,.991,side*1.354),
                   (.919,.634,side*.729),(.669,.196,0)],(.392,.526,side*.594),'3583a1','225774')
    # A lighthouse with a gold railing, rotating signal and a red pennant.
    tower=book.part('Beacon',(-.478,1.096,0),parent=q)
    tower.disc((0,.121,0),.592,.153,'175374',n=12)
    for j in range(4):
        tower.rod((0,.122+j*.218,0),(0,.34+j*.218,0),.377-.033*j,SEAL if j%2==0 else SILK,n=12,top=.344-.033*j)
    tower.disc((0,1.041,0),.486,.086,'17415b',n=12)
    tower.rod((0,1.043,0),(0,1.406,0),.24,'ffdf6a','Lamplight',10)
    for j in range(8):
        x,z=.439*cos(j*tau/8),.439*sin(j*tau/8)
        tower.rod((x,1,z),(x,1.231,z),.016,HONEY,n=5)
        if j%2:tower.rod((x*.59,1,z*.59),(x*.59,1.416,z*.59),.023,INK,n=5)
    tower.ring((0,1.243,0),.456,.034,.039,HONEY,n=12)
    tower.rod((0,1.391,0),(0,1.667,0),.403,SEAL,n=10,top=.04)
    tower.rod((0,1.591,0),(0,2.05,0),.024,INK,n=6)
    tower.cut([(0,1.764),(0,2.04),(.483,1.975),(.389,1.867),(.52,1.809)],0,.022,'ee452e')
    beam=book.part('Beam',(0,1.226,0),parent=tower)
    beam.rod((.194,0,0),(2.39,0,0),.088,'fff3a5','Cellophane',9,top=.4)
    def bubble(p):
        facet(p,(0,0,0),(.123,.124,.122),'7adbe6',8,5,'Cellophane')
        halo(p,(0,0,0),.111,.014,.008,SILK,'Card',n=12,start=56,end=161)
    multiples(book,q,'Bubble',11,bubble)


def make():
    book=Book('ScutGzicEggInlays')
    for cut in (eyes,gallery,automaton,bus,whale):cut(book)
    book.save()
