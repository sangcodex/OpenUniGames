"""Shared hinges and folded card patterns for the six campus club readers.

Dimensions inside a mesh are millimetres. Hinge positions are in metres, in the
same right/up/north space as ExploreWalker. All portraits face south (-Z).
"""
from __future__ import annotations

from math import cos, pi, sin, tau
from craft import Book, Part, Vector, tint, ZERO

INK = '202036'
COCOA = '502535'
PAPER = 'fff6df'
WHITE = 'fffdf5'
GOLD = 'ffbd43'
HONEY = 'ec7c25'
BUTTER = 'ffe99e'
RED = 'ec3f39'
WINE = '941f38'
BLUSH = 'fa8374'
MINT = '8ae8d2'
SEA = '168d89'
NAVY = '193961'
SIDES = (-1,1)
MM = (.001,)*3


def frame(p, pos=ZERO, rot=ZERO):
    p.local(tuple(v*.001 for v in pos), rot, MM)


def dark(c, a=.22):
    return tint(c,a,INK)


def light(c, a=.23):
    return tint(c,a,WHITE)


def cut(p, pts, z, d, c, edge=None, s=1, back=None):
    p.cut([(s*x,y) for x,y in pts],z,d,c,edge=edge or dark(c),back=back)


def dot(p, x, y, z, r, c, h=None, d=4, n=12, edge=None):
    p.oval((x,y,z),r,h or r,d,c,n=n,edge=edge or dark(c))


def line(p, xy, z, w, c, s=1, d=None):
    pts=[(s*x,y,z) for x,y in xy]
    p.stroke(pts,w,c,depth=d or min(w,4))


def flash(p,x,y,z,r,c=GOLD,n=4,ratio=.38,angle=0,d=4):
    pts=[]
    for i in range(n*2):
        a=i*pi/n+angle
        v=r if not i%2 else r*ratio
        pts.append((x+v*sin(a),y+v*cos(a)))
    cut(p,pts,z,d,c)


def fold(p,vertices,peak,c,alt=None,depth=5,bevel=0):
    """A raised central crease with its own backing and cut edges."""
    outline=[Vector(v) for v in vertices]
    centre=Vector(peak)
    if sum(v.x*u.y-v.y*u.x for v,u in zip(outline,outline[1:]+outline[:1]))>0:
        outline.reverse()
    offset=Vector((0,0,depth))
    inset=[v+(centre-v).normalized()*bevel for v in outline] if bevel else outline
    lip=Vector((0,0,bevel))
    for i,a in enumerate(outline):
        j=(i+1)%len(outline)
        b=outline[j]
        p.face([inset[i],inset[j],centre],c if (a.x+b.x)/2 < centre.x else (alt or dark(c,.14)))
        if bevel:
            p.face([inset[i],a+lip,b+lip,inset[j]],light(c,.22))
        p.face([a+lip,a+offset,b+offset,b+lip],dark(c,.29))
        p.face([a+offset,centre+offset,b+offset],dark(c,.19))


def petal(p,a,b,half,depth,c,alt=None):
    """Tapered folded leaf, feather, lock of hair or fabric tongue."""
    v,w=Vector(a),Vector(b)
    axis=w-v
    side=Vector((-axis.y,axis.x,0)).normalized()*half
    pts=[v,v+.31*axis+side*.82,v+.62*axis+side,w,v+.61*axis-side*.91,v+.26*axis-side*.69]
    fold(p,pts,v+axis*.50+Vector((0,0,-depth)),c,alt)


def rings(p,loops,inks,vertical=True,flute=0):
    """Join successive cutting patterns into a capped, faceted solid."""
    n=len(loops[0])
    p.face(loops[0] if vertical else reversed(loops[0]),inks[0])
    p.face(reversed(loops[-1]) if vertical else loops[-1],inks[-1])
    for lo,hi,c in zip(loops,loops[1:],inks,strict=False):
        for i in range(n):
            j=(i+1)%n
            pts=[lo[i],hi[i],hi[j],lo[j]]
            pigment=dark(c,flute) if flute and i%2 else c
            p.face(pts if vertical else reversed(pts),pigment)


def barrel(p,rows,inks,n=12,flute=.05):
    """(height, half-width, half-depth[, centre-x, centre-z]) from bottom up."""
    loops=[]
    for y,w,r,*xy in rows:
        x,z=xy or (0,0)
        loops.append([(x+w*sin((i+.5)*tau/n), y, z-r*cos((i+.5)*tau/n)) for i in range(n)])
    rings(p,loops,inks,flute=flute)


def shell(p,rows,inks,n=16,flute=0,pattern=None):
    """(depth, half-width, half-height, centre-y[, centre-x]) from face to back."""
    shape=pattern or [(cos(tau*i/n),sin(tau*i/n)) for i in range(n)]
    loops=[]
    for z,w,r,y,*cx in rows:
        x=cx[0] if cx else 0
        loops.append([(x+w*a,y+r*b,z) for a,b in shape])
    rings(p,loops,inks,False,flute)


def rim(p,x,y,z,r,w,c,h=None,n=20,depth=5):
    def loop(rx,ry):
        return [(x+rx*cos(i*tau/n),y+ry*sin(i*tau/n),z) for i in range(n+1)]
    p.band(loop(r,h or r),loop(r-w,(h or r)-w),(0,0,depth),c,edge=dark(c,.2))


def diamond(p,x,y,z,w,h,c):
    cut(p,[(x-w,y),(x,y+h),(x+w,y),(x,y-h)],z,4,c)


def faces(p,skin,hair,ears=True):
    outline=[(1,0),(.96,.42),(.73,.79),(.4,.96),(0,1),(-.4,.96),(-.73,.79),(-.96,.42),
             (-1,0),(-.96,-.44),(-.78,-.75),(-.45,-.94),(0,-1),(.45,-.94),(.78,-.75),(.96,-.44)]
    shell(p,[(-195,225,166,-17),(-156,266,198,-8),(-46,279,216,0),(76,254,209,3),(153,171,143,12)],
          [skin,dark(skin,.065),dark(skin,.13),dark(skin,.2)],pattern=outline)
    shell(p,[(-95,277,221,22),(-24,302,242,19),(102,284,227,19),(195,222,185,27),(236,114,114,28)],
          [hair,light(hair,.035),hair,dark(hair,.16)],flute=.045)
    for s in SIDES:
        if ears:
            dot(p,s*259,-54,-100,39,skin,h=47,d=72)
            dot(p,s*268,-55,-103,21,dark(skin,.22),h=27)
        dot(p,s*157,-75,-198,37,BLUSH,h=17)
        for x in (149,164):
            line(p,[(x+3,-69),(x-3,-79)],-201,4,light(BLUSH,.55),s,2)


def gaze(p,x=94,r=28,h=39,color=INK,wink=False,brows=False):
    for s in SIDES:
        if s<0 and wink:
            line(p,[(x+36,6),(x+7,17),(x-24,-4),(x+34,-2)],-4,11,color,s)
        else:
            dot(p,s*x,0,-4,r,color,h=h,d=6,n=16)
            dot(p,s*x-7,h*.37,-8,r*.32,WHITE,h=r*.36,d=4,n=9)
            dot(p,s*x+8,-h*.39,-7,r*.15,light(color,.6),d=3,n=8)
        if brows:
            line(p,[(x-20,h+17),(x+7,h+24),(x+21,h+21)],-2,8,color,s)


def smile(p,y,z,kind='grin',w=1,c=COCOA):
    if kind=='grin':
        cut(p,[(x*w,y+v) for x,v in [(-34,8),(-16,3),(13,2),(35,10),(27,-12),(13,-26),(-6,-28),(-20,-20)]],z,5,c)
        cut(p,[(x*w,y+v) for x,v in [(-18,-18),(-8,-12),(6,-10),(18,-13),(11,-21),(-6,-24)]],z-3,3,BLUSH)
    else:
        line(p,[(-29*w,y+5),(-12*w,y-7),(7*w,y-9),(24*w,y-1),(30*w,y+7)],z,7,c)


def strap(p,path,width,depth,color,across=(1,0,0)):
    """Bend a leather strap around a shoulder with folded side edges."""
    points=[Vector(point) for point in path]
    profile=[(-.8,-1),(.8,-1),(1,-.55),(1,.55),(.8,1),(-.8,1),(-1,.55),(-1,-.55)]
    loops=[]
    for i,point in enumerate(points):
        tangent=(points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
        normal=Vector(across).cross(tangent).normalized()
        span=tangent.cross(normal)
        loops.append([point+(span*x*width+normal*y*depth)*.5 for x,y in profile])
    rings(p,loops,[color]*(len(loops)-1),flute=.18)


def sleeve(p,end,cloth,lining,trim):
    """Shoulder cap, pleated sleeve and turned cuff in one continuous shell."""
    v=Vector(end)
    axis=v.normalized()
    u=axis.cross(Vector((0,0,1))).normalized()
    w=u.cross(axis)
    profile=[(-.18,35),(-.05,54),(.12,61),(.55,67),(.78,72),(.81,80),
             (.87,83),(.95,83),(1,80),(1.035,74),(1.05,54)]
    loops=[[v*t+r*(u*cos(i*tau/10)+w*sin(i*tau/10)) for i in range(10)] for t,r in profile]
    rings(p,loops,[dark(cloth),cloth,cloth,cloth,lining,lining,trim,light(trim),lining,dark(lining)],flute=.045)


def boot(p,shoe,trim):
    # Match the ten sole samples in ExploreFooting.Plant. The tread sits at 0 mm.
    barrel(p,[(0,74,104.34,0,-26),(7,81,109,0,-24),(16,84,113,0,-23),
              (25,84,113,0,-23),(32,80,109,0,-23),(66,77,103,0,-20),
              (86,65,77,0,-6),(96,64,67),(100,68,73),(108,68,73),(113,61,66)],
           [INK,dark(shoe,.38),PAPER,dark(PAPER,.15),shoe,light(shoe,.12),shoe,
            dark(trim),trim,light(trim)],n=10)
    dot(p,0,52,-131,17,trim,h=11,d=14,n=6)


class Reader:
    def __init__(self,name,coat,trim,lining,shoe,sock,gloves,eye=(0,-196),crest=(0,162,0),
                 flair=(0,-30,120),hem=199,arm=None):
        self.book=Book('Classmate'+name)
        self.coat=self.part('Coat',(0,374,0))
        self.head=self.part('Hood',(0,345,16),self.coat)
        self.eyes=self.part('Eyes',(0,eye[0],eye[1]),self.head)
        self.crest=self.part('Crest',crest,self.head)
        self.flair=self.part('Flair',flair,self.coat)
        p=self.coat
        barrel(p,[(95,116,99),(143,97,85),(202,89,80)],[dark(coat,.13),lining],n=12)
        barrel(p,[(-178,hem-22,131),(-157,hem,149),(-129,hem+2,151),(38,166,131),(105,138,113),(131,97,82)],
               [lining,trim,coat,coat,dark(coat,.16)],n=14,flute=.07)
        barrel(p,[(82,131,112),(96,156,128),(106,161,135),(118,159,132),(143,118,96)],
               [dark(lining),lining,trim,light(coat)],n=14)
        self.left=self.part('Loose',(-140,59,0),self.coat)
        self.right=self.part('Grip',(137,56,-37),self.coat)
        for part,s,end,hand in [(self.left,-1,(-99,-121,-57),(-118,-169,-93)),(self.right,1,(144,34,-59),(187,46,-74))]:
            sleeve(part,end,arm or coat,lining,trim)
            x,y,z=hand
            shell(part,[(z-49,36,33,y-2,x),(z-24,56,53,y,x),(z+24,55,52,y,x),(z+48,33,33,y,x)],
                  [gloves,gloves,dark(gloves,.12)],n=10)
            dot(part,x-27*s,y+19,z-47,24,light(gloves,.1),h=25,d=44,n=9)
        for s,key in [(-1,'L'),(1,'R')]:
            p=self.part('Shin'+key,(s*92,60,0))
            barrel(p,[(0,43,43),(73,51,48),(92,53,51),(114,53,52),(190,61,57)],
                   [sock,trim,lining,sock],n=10)
            p=self.part('Boot'+key,(s*92,0,0))
            boot(p,shoe,trim)

    def part(self,name,at,parent=None):
        p=self.book.part(name,tuple(v*.001 for v in at),parent=parent)
        frame(p)
        return p

    def save(self):
        if any(not p.faces or set(p.grades)!={'Card'} for p in self.book.parts):
            raise ValueError('Each hinge should use one roll of card and have visible geometry.')
        self.book.save()
