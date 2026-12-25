"""Common paper cuts for the four hidden mechanisms. Local -Z is the illustrated face."""
from math import cos, sin, tau, radians
from mathutils import Vector
from craft import tint

INK = '202337'
SILK = 'fff4cf'
SEAL = 'cf3526'
JADE = '197c79'
HONEY = 'ffbd38'


def facet(p, centre, radii, color, n=10, rows=6, stock='Origami', lean=0, alternate=None):
    """Faceted, tapered paper shell, with poles instead of stacked caps."""
    x,y,z=centre
    w,h,d=radii
    def ring(j):
        a=tau*(j/rows-.5)/2
        r=cos(a)*(1+lean*sin(a))
        return [(x+w*r*cos(i*tau/n), y+h*sin(a), z+d*r*sin(i*tau/n)) for i in range(n)]
    down=ring(0)
    for j in range(rows):
        up=ring(j+1)
        for i in range(n):
            c=alternate if alternate and i%2 else color
            p.face([down[i-1],up[i-1],up[i],down[i]],tint(c,.052*(j-rows*.5)),stock)
        down=up


def halo(p, at, r, width, thickness, ink, stock='Card', n=24, start=0, end=360, aspect=1):
    x,y,z=at
    def path(a,b):
        return [(x+a*cos(u),y+b*sin(u),z) for u in (radians(start+(end-start)*i/n) for i in range(n+1))]
    p.band(path(r,r*aspect),path(r-width,r*aspect-width),(0,0,thickness),ink,stock)


def star(p, at, radius, ink=HONEY, stock='Lamplight', points=4, inset=.3, thickness=.012):
    x,y,z=at
    p.cut([(x+radius*sin(i*tau/(2*points))*(inset if i%2 else 1),
            y+radius*cos(i*tau/(2*points))*(inset if i%2 else 1)) for i in range(2*points)],
           z, thickness, ink,stock)


def eye(p, at, r, *, ink=INK, shine=SILK, aspect=1.24):
    x,y,z=at
    p.oval((x,y,z),r,r*aspect,.028,ink,n=14)
    p.oval((x-r*.31,y+r*.37,z-.006),r*.32,r*.33,.007,shine,n=8)


def fold(p, outline, peak, light, shadow, stock='Origami'):
    """Fold triangular facets along the edge of an arbitrary silhouette."""
    for i,b in enumerate(outline):
        p.face((outline[i-1],b,peak),light if i%2 else shadow,stock)


def multiples(book, parent, name, count, build, *, pos=None, rot=None, scale=None):
    for i in range(count):
        args=(name+str(i),pos(i) if pos else (0,0,0),rot(i) if rot else (0,0,0),parent,scale(i) if scale else (1,1,1))
        if i==0:
            part=book.part(*args)
            build(part)
        else:
            book.link(part,*args)
