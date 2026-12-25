"""Foshan Campus. Teaching galleries, orange ridge tiles and the two Youwei houses."""
from math import cos, sin, pi
from dataclasses import replace

from campus_plan import OPEN, Plan
from campus_facades import BASE, LOBBY, Stock, shell, roof
from campus_detail import canopy_tag
from gdufe_levels import PITCH as STOREY, envelope, write_sections
from gdufe_rooms import furnish
from craft import Book, CORE, CREAM, GOLD, KRAFT, NAVY, tint
from foshan_landmarks import gate, library, tongxin, IVORY, LIME, BRONZE

TILE='d95d36'
GLASS='365967'
STOCK = {
    'library': Stock('e7bb8c','ffe9be','485969','91654d',BRONZE),
    'centre': Stock('dbae89',IVORY,GLASS,'a59077','97664e'),
    'admin': Stock('dcba8b',IVORY,GLASS,'465664','835b49'),
    'teaching': Stock('eac8aa',IVORY,'437078',TILE,'a76d52'),
    'lab': Stock('c57156',IVORY,'805142',TILE,'844334'),
    'house': Stock('d68a6f',IVORY,'526575',TILE,'935348'),
    'college': Stock('bf6847','ffedce',GLASS,'708280','844637'),
    'dining': Stock('e1aa6b',IVORY,'328080','a55134','9e563a'),
    'shop': Stock('c79669',IVORY,'37716a','6a8887','874832'),
    'clinic': Stock('ebe4cf',CREAM,'387771','557475','6a694e'),
}


def hips(p,w,d,y,dye):
    x,z=w/2+.6,d/2+.58
    h=min(1.95,d*.17)
    ridge=max(.4,x-z*.84)
    p.slab((0,y+.08,0),(2*x,.16,2*z),IVORY,edge=CORE)
    y+=.17
    for sign in (-1,1):
        p.panel([(-x,y,sign*z),(x,y,sign*z),(ridge,y+h,0),(-ridge,y+h,0)],
                (0,-.091,0),tint(dye,.1) if sign>0 else dye,'Kraft',CORE)
        p.panel([(x*sign,y,-z),(x*sign,y,z),(ridge*sign,y+h,0)],(0,-.091,0),tint(dye,-.14),'Origami',CORE)
        for j in range(27):
            u=j/13-1
            p.beam((x*u,y+.026,z*sign),(ridge*u,y+h+.026,0),.035,tint(dye,.3))
    p.rod((-ridge-.15,y+h,0),(ridge+.15,y+h,0),.086,tint(dye,-.17),n=7)


def arcade(book,s,root,p,top):
    # Recessed gallery with actual negative space under each arch.
    z=-s.d/2-1.18
    n=7 if s.id=='Tuoxin' else 9
    bay=(s.w-.42)/n
    for j in range(n+1):
        x=(j-n/2)*bay
        p.slab((x,top/2,z),(.32,top,.35),IVORY,edge=CORE)
        book.block((x,0,z),.32,.35,top,parent=root)
        if j==n: break
        for floor in range(s.floors):
            level=BASE+LOBBY+floor*STOREY
            if floor>0:
                p.slab((x+bay/2,level-STOREY+.44,z+.06),(bay-.33,.86,.123),
                       'bc6547' if s.form=='lab' else 'eac9a3',edge=IVORY)
            for k in range(8):
                def at(i):
                    a=pi*i/8
                    return x+bay/2-(bay-.32)/2*cos(a),level-.87+.72*sin(a)
                a,b=at(k),at(k+1)
                p.cut([a,b,(b[0],level),(a[0],level)],z-.15,.3,IVORY,'Card',CORE)
                p.beam((*a,z-.163),(*b,z-.163),.051,'b79169')
    for j in range(s.floors):
        level=BASE+LOBBY+j*STOREY
        p.slab((0,level,z+.54),(s.w,.114,1.48),IVORY,edge=CORE)
        book.block((0,level-.88,z+.54),s.w,1.49,.94,parent=root)
    hips(p,s.w,s.d+1.64,top+.06,TILE)
    if s.id=='Tuoxin':
        p.slab((0,top+.79,0),(7.71,1.76,7.27),IVORY,edge=CORE)
        for x in (-2.46,0,2.46):
            p.slab((x,top+.98,-3.67),(1.76,1.11,.12),GLASS,'Window')
        hips(p,7.8,7.4,top+1.67,TILE)


def hall(book,s,root,p,ink):
    top=envelope(book,s,root,p,ink) if s.room else shell(book,s,root,p,ink,False)
    z = s.d/2
    if s.form in ('teaching','lab'):
        arcade(book,s,root,p,top)
        return
    if s.id=='Houde':
        hips(p,s.w,s.d,top,'435465')
        for side in (-1,1):
            for j in range(10):
                p.slab((side*(3.63+j*.91),top/2,-z-.36),(.133,top,.47),LIME,edge=CORE)
            book.block((side*7.7,0,-z-.28),8.54,.61,top,parent=root)
        p.local((0,0,-z-.9))
        hips(p,6.58,2.42,3.41,'435465')
        p.local()
        return
    roof(p,replace(s,form='admin') if s.form=='house' else s,ink,top,False)
    if s.form=='house':
        for side in (-1,1):
            x=side*(s.w/2-1.13)
            p.slab((x,top/2+.75,-z-.49),(1.79,top+1.5,.94),IVORY,edge=CORE)
            book.block((x,0,-z-.49),1.79,.96,top+1.51,parent=root)
            for j in range(s.floors):
                y=1.22+STOREY*j
                p.slab((x,y,-z-.988),(1.22,1.64,.073),GLASS,'Window',CORE)
        for j in range(1,s.floors):
            y=top-(STOREY if s.room else 2.5)*j+.91
            p.slab((0,y-.93,-z-.43),(s.w+.04,.147,.93),IVORY,edge=CORE)
            p.slab((0,y-.02,-z-.88),(s.w,.068,.082),GLASS)
            for k in range(int(s.w/.65)):
                p.slab(((k+.5-int(s.w/.65)*.5)*.65,y-.47,-z-.86),(.034,.91,.047),BRONZE)
            for k in range(int(s.w/3)-2):
                x=(k-(int(s.w/3)-3)/2)*2.97
                if (k+j)%3:
                    p.slab((x,y,-z-.831),(.69,.69,.069),('e6c074','67909d','b34c42')[(k+j*2)%3],'Washi',CORE)
    if s.form=='college':
        for j in range(21):
            x=(j-10)*s.w/21
            p.slab((x,top/2+2,-z-.38),(.24,top-4,.47),ink.paper,edge=LIME)
        for j in range(1,s.floors):
            y=BASE+LOBBY+(j-1)*STOREY
            p.slab((0,y+.27,-z-.418),(s.w,.49,.26),'b86247',edge=CORE)
        p.slab((0,top+.62,0),(s.w+2.21,.18,s.d+1.94),'6c8982',edge=IVORY)
        for level in (3.94,top-.68,top+.38):
            p.slab((0,level,-z-.63),(s.w+.91,.236,1.37),IVORY,edge=CORE)
        for j in range(11):
            p.slab(((j-5)*.71,3.68,-z-.96),(.59,1.21,.4),LIME,edge=CORE)
        canopy_tag(book,root,'Fs'+s.id,(0,3.57,-z-1.19),6.41,.9,BRONZE)
    if s.form in ('dining','shop'):
        count=round(s.w/.68)
        for j in range(count):
            a,b=s.w*(j/count-.5),s.w*((j+1)/count-.5)
            if abs((a+b)/2)<2.88: continue
            p.panel([(a,3.09,-z),(b,3.09,-z),(b,2.62,-z-1.26),(a,2.62,-z-1.26)],
                    (0,-.063,0),IVORY if j%2 else ink.roof,'Origami',CORE)
        book.block((0,2.53,-z-.63),s.w,1.26,.56,parent=root)


def make():
    plan=Plan('GdufeFs')
    book=Book(plan.name+'Halls')
    sections=[]
    for s in plan.sites.values():
        if s.form in OPEN and s.form!='gate': continue
        root=book.part(s.id,(s.x,0,s.z),(0,s.angle,0))
        if s.form=='gate':
            gate(book,s,root)
            continue
        p=book.part('Upper_'+s.id,parent=root)
        ink=STOCK[s.form]
        if s.form=='dining':
            color={'MealThree':'385683','MealOne':'ad5132','MealTwo':'3e8985','Mall':'bc783c'}[s.id]
            ink=replace(ink,roof=color)
        if s.id=='Library': library(book,s,root,p,ink)
        elif s.id=='Tongxin': tongxin(book,s,root,p,ink)
        else: hall(book,s,root,p,ink)
        if s.room: sections.append(furnish(book,s,root))
    write_sections(plan,sections)
    book.save()
