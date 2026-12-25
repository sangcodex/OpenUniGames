"""Guangzhou. Sloped corner piers, reading terraces, academic podiums and belfry."""
from math import sin,cos,pi,tau,atan2,hypot,degrees
from dataclasses import replace
from campus_facades import BASE,LOBBY,WALL,sides,windows,plaque,roof
from campus_detail import canopy_tag
from gdufe_levels import PITCH,ground,envelope,rail
from craft import CREAM,CORE,GOLD,NAVY,KRAFT,tint

STONE,CONCRETE,SLATE,GLASS,BRICK='e8e1d2','bfc5c2','465f6b','468799','993b32'


def library(book,s,root,p,ink):
    ground(book,s,root,p,ink)
    base=BASE+LOBBY
    # Two recessed base levels support six raking reading bands. Glass is a
    # skin with real openings on each side, never a solid box through a floor.
    for j in range(1,s.floors):
        k=j-1;y=base+k*PITCH
        w=s.w+2*1.28*k;d=s.d+.48*k
        step=replace(s,w=w,d=d)
        for idx,(x,z,yaw,width) in enumerate(sides(step)):
            p.local((x,0,z),(0,yaw,0))
            windows(p,-width/2,width/2,y,PITCH,ink,7*j+idx,tall=True,clear=True)
            for q in range(1,round(width/1.22)):
                u=width*(q/round(width/1.22)-.5)
                p.slab((u,y+1.36,-.048),(.048,2.12,.108),SLATE,edge=CORE)
            p.slab((0,y+.283,-.152),(width+.196,.677,.41),STONE,'Kraft',CONCRETE)
            p.slab((0,y+.673,-.219),(width+.217,.093,.447),SLATE)
            p.slab((0,y+PITCH-.34,-.227),(width+.36,.192,.574),STONE,edge=CORE)
            p.slab((0,y+PITCH-.237,-.46),(width+.54,.028,.129),CREAM,edge=CORE)
            if idx in (1,3) and j in (4,5,6):
                # Short-side recessed terrace. Finials stay off the walkable interior.
                p.slab((0,y+.078,-.976),(8.86,.167,1.82),'aa6545',edge=CORE)
                rail(p,(-4.31,y+.134,-1.79),(4.31,y+.134,-1.79),SLATE)
                for a in (-4.32,4.32):p.slab((a,y+1.41,-.944),(.214,2.86,1.88),BRICK,edge=CORE)
            book.block((x*(1-WALL/w),y,z*(1-WALL/d)),width,WALL,PITCH,yaw,parent=root)
            p.local()
        # Extensions around the central slab are cantilevered floor space.
        x0,z0=s.w/2-WALL,s.d/2-WALL
        for sign in (-1,1):
            for x,z,dx,dz in ((sign*(x0+.64*k),0,1.28*k,2*z0),(0,sign*(z0+.12*k),w-2*WALL,.24*k)):
                if min(dx,dz)<.002:continue
                p.slab((x,y-.078,z),(dx,.156,dz),'e8dcc5','Kraft',CORE,CREAM)
                book.block((x,y-.156,z),dx,dz,.156,role='Deck',parent=root)
            # Raked corner piers carry straight, uninterrupted diagonals up the four faces.
            for end in (-1,1):
                edge=sign*w/2
                shape=[(edge-sign*1.13,y-.013),(edge+sign*.43,y-.013),
                       (edge+sign*1.71,y+PITCH),(edge+sign*.15,y+PITCH)]
                p.cut(shape,end*d/2-1.034,2.068,STONE,'Kraft','b8b4a9')
                p.beam((edge-sign*.956,y,end*(d/2+1.057)),(edge+sign*.324,y+PITCH,end*(d/2+1.057)),.056,CONCRETE)
                p.beam((edge+sign*.25,y,end*(d/2+1.057)),(edge+sign*1.53,y+PITCH,end*(d/2+1.057)),.06,CREAM)
                book.block((sign*(w/2-.176),y,end*(d/2-.06)),1.83,2.02,PITCH,parent=root)
    top=base+7*PITCH
    p.slab((0,top+.131,0),(w+3.89,.862,d+2.45),STONE,edge=CORE)
    p.slab((0,top+.645,0),(w+4.01,.171,d+2.57),SLATE,edge=CONCRETE)
    p.slab((0,top+.781,0),(w+2.77,.12,d+1.44),'91a7a6')
    # Recessed roof lantern over the digital learning floor.
    for j in range(-6,7):
        p.slab((j*1.37,top+1.04,0),(1.329,.38,7.45),GLASS,'Window',SLATE)
        p.slab((j*1.37-.66,top+1.26,0),(.062,.061,7.54),CREAM)
    for sign in (-1,1):
        p.slab((sign*12.27,top+1.328,0),(3.4,1.02,11.7),STONE,edge=CORE)
        for j in range(7):p.slab((sign*12.27,top+1.896,(j-3)*1.522),(2.9,.132,1.347),SLATE,edge=CORE)
    book.block((0,top-.221,0),w+3.89,d+2.45,1.06,parent=root)
    canopy_tag(book,p,'GcLibrary',(w*.32,top+.175,-d/2-1.282),5.68,.874,SLATE)
    # Crescent brick plinth on the track side, glazed entrance on the north lawn.
    for j in range(28):
        def pt(k):
            a=(k-14)*pi/44;return sin(a)*14.68,cos(a)*5.46+8.83
        a,b=pt(j),pt(j+1)
        for k,c in enumerate((BRICK,'b56148','873f32',STONE)):
            y=2.73+k*.211
            p.beam((a[0],y,a[1]),(b[0],y,b[1]),.212,c,depth=.37)
        if j%3==1 and abs(a[0])>3.3:
            p.slab((a[0],1.352,a[1]),(.38,2.704,.38),BRICK,edge=CORE)
            book.block((a[0],0,a[1]),.38,.38,2.704,parent=root)
    for sign in (-1,1):
        u=sign*4.69
        p.beam((u,.119,-12.33),(u*.83,3.28,-10.63),.256,SLATE)
        p.beam((u,.119,-12.33),(u,3.2,-12.32),.132,STONE)
        book.block((u,0,-12.32),.25,.31,3.31,parent=root)
    for j in range(11):
        u=(j-5)*.905
        p.slab((u,3.34,-11.19),(.873,.092,2.62),'86b7bd','Cellophane',CORE)
        p.slab((u-.444,3.31,-11.19),(.051,.174,2.63),SLATE)
    p.slab((0,3.32,-12.53),(10.33,.17,.118),STONE)


def industry(book,s,root,p,ink):
    # Both towers turn towards Zhengxin Square. The podium is three levels
    # tall. Upper galleries sit back from the street on a narrower plan.
    ground(book,s,root,p,ink)
    side=1 if s.id=='IndustryB' else -1
    top=BASE+LOBBY+(s.floors-1)*PITCH
    for j in range(1,s.floors):
        y=BASE+LOBBY+(j-1)*PITCH
        for i,(x,z,a,w) in enumerate(sides(s)):
            p.local((x,0,z),(0,a,0))
            windows(p,-w/2,w/2,y,PITCH,ink,j+i,tall=True,clear=True)
            p.slab((0,y+.143,-.27),(w+.2,.433,.56),STONE,'Kraft',CORE)
            if i==0:
                for k in range(1,29):
                    u=w*(k/29-.5)
                    p.slab((u,y+1.624,-.162),(.11,PITCH-.323,.46),ink.reveal,edge=CONCRETE)
            book.block((x*(1-WALL/s.w),y,z*(1-WALL/s.d)),w,WALL,PITCH,a,parent=root)
            p.local()
    z=s.d/2
    h=BASE+LOBBY+2*PITCH
    # Projecting entrance gallery, paired frame and visible louvred plant.
    for j in range(17):
        u=(j-8)*2.03
        p.slab((u,h-.48,-z-1.18),(.16,1.57,2.47),STONE,edge=CORE)
        if abs(u)>3.1 and j%2==0:
            p.slab((u,h*.5,-z-1.81),(.277,h,.277),CONCRETE,edge=CORE)
            book.block((u,0,-z-1.81),.277,.277,h,parent=root)
    p.slab((0,h-.14,-z-1.236),(s.w+.29,.23,2.5),STONE,edge=CORE)
    p.slab((0,h+.207,-z-2.484),(s.w+.45,.62,.124),SLATE,edge=CORE)
    for end in (-1,1):
        u=side*(8+end*5.892)
        p.slab((u,(top+h)/2+.66,-z-.84),(.922,top-h+1.37,1.71),STONE,edge=CONCRETE)
    for j in range(4):
        u=side*(13.27-j*.862)
        p.slab((u,(top+h)/2,-z-1.059),(.323,top-h,1.481),CONCRETE,edge=CORE)
    for j in range(4):
        p.slab((side*6.36,h+1.12+PITCH*j,-z-1.065),(7.674,.644,1.32),STONE,edge=CORE)
    p.slab((side*8,top+.892,-z-.836),(12.527,1.122,1.816),STONE,edge=CORE)
    # The open upper roof frame and deep horizontal equipment louvres are
    # visible in the aerial view, mirroring the taller inner pier on A and B.
    roof(p,s,ink,top,False)
    for j in range(13):
        p.slab((side*(2.91+j*.858),top+1.49,0),(.196,2.59,s.d+.29),CONCRETE,edge=CORE)
    for sign in (-1,1):
        p.slab((side*8,top+2.71,sign*8.45),(12.39,.485,.598),STONE,edge=CORE)
    book.block((8*side,top,0),12.39,s.d+.212,2.977,parent=root)


def belfry(book,s):
    p=book.part(s.id,(s.x,0,s.z))
    p.slab((0,.109,0),(4.64,.218,4.64),STONE,edge=CORE)
    for sign in (-1,1):
        for far in (-1,1):
            p.slab((sign*1.246,6.21,far*1.246),(1.544,12.05,1.544),STONE,'Kraft',CONCRETE)
            book.block((sign*1.246,0,far*1.246),1.544,1.544,12.24,parent=p)
    for j in range(4):
        p.local(rot=(0,90*j,0))
        # Dark central reveal, open transverse bands and joints in ashlar cladding.
        p.slab((0,6.223,-1.63),(.924,12.08,.127),'456773','Window')
        for k in range(23):
            y=.333+k*.526
            for sign in (-1,1):
                p.slab((1.24*sign,y,-2.023),(1.541,.021,.024),'aea8a1')
            if k%3==0:p.slab((0,y,-1.935),(.96,.113,.192),SLATE)
        for side in (-1,1):
            p.slab((1.311*side,6.22,-2.03),(.018,11.99,.017),'aaa8a3')
        p.slab((0,13.635,-1.917),(4.143,3.17,.337),STONE,edge=CORE)
        p.slab((0,13.643,-2.106),(2.181,2.191,.087),'fcf7e7','Lamplight',CONCRETE)
        for k in range(60):
            a=tau*k/60.0;l=.743 if k%5==0 else .865
            p.beam((l*sin(a),13.643+l*cos(a),-2.168),(.953*sin(a),13.643+.953*cos(a),-2.168),.052 if k%5==0 else .019,SLATE)
        p.beam((0,13.643,-2.19),(.627,14.151,-2.19),.055,NAVY)
        p.beam((0,13.643,-2.211),(-.42,14.027,-2.211),.076,NAVY)
        p.oval((0,13.643,-2.251),.09,.09,.063,GOLD,'Gold')
        for x in (-1.795,-.538,.538,1.795):
            p.slab((x,16.85,-1.777),(.27,2.98,.392),STONE,edge=CORE)
        for x,w in ((-1.162,.49),(0,.403),(1.162,.49)):
            for k in range(10):
                def edge(n):return (x+w*cos(pi*n/10),17.57+w*sin(pi*n/10))
                a,b=edge(k),edge(k+1)
                p.cut([a,b,(b[0],18.312),(a[0],18.312)],-1.973,.392,STONE,'Kraft','ad9f8a')
                p.beam((*a,-1.99),(*b,-1.99),.039,CONCRETE)
    p.local()
    for y,w,h in ((12.034,4.31,.177),(15.367,4.37,.31),(18.382,4.08,.174),(18.536,4.24,.112)):
        p.slab((0,y,0),(w,h,w),STONE,edge=CONCRETE)
    p.rod((0,15.936,0),(0,17.536,0),.772,'b57f43','Gold',16,.42)
    p.rod((0,17.525,0),(0,18.319,0),.157,SLATE,n=8)
    p.disc((0,15.949,0),.861,.122,GOLD,'Gold',16)
    p.disc((0,15.704,0),.122,.28,SLATE,n=8)
    book.block((0,0,0),4.14,4.14,18.6,parent=p)
    plaque(book,s,p,(0,2.2,-2.16),2.39,NAVY)
