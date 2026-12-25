"""Open floor plates, stair wells and circulation for both SCUT campuses.

One plan drives the slabs, ramp colliders, near-door signs and the route graph.
Coordinates are in metres, local -Z faces the main entrance.
"""
from __future__ import annotations
import json
from math import ceil, cos, radians, sin, tau
from pathlib import Path
import shapely as sh

from campus_plan import RESOURCES, box_at, merge
from craft import CORE, CREAM, CUT, GOLD, NAVY, Part, TEAL, tint
from scut_programme import TOWN, TOWN_USE, INTERNATIONAL, INTERNATIONAL_USE

INK, STEEL, OAK, EDGE, CLAY = '233e50', '336367', 'b57950', '825238', 'ad4f3b'
BASE = .116
RUN, RETURN, HALF = 3.04, 1.68, 1.72


class Guide:
    def __init__(self, book, campus):
        self.book = book
        self.campus = campus
        self.town = campus == 'ScutDxc'
        self.houses, self.prints, self.stops = [], [], []
        self.parts = {}

    def write(self, suffix):
        data = dict(houses=self.houses, prints=self.prints, stops=self.stops)
        (RESOURCES / (self.campus+suffix+'.json')).write_text(
            json.dumps(data, ensure_ascii=False, separators=(',', ':'))+'\n', encoding='utf-8')

    def label(self, owner, text, x, y, z, size, ink=CREAM, yaw=0):
        self.prints.append(dict(part=owner.name, text=text, x=round(x,4), y=round(y,4), z=round(z,4),
                                size=round(size,4), ink=ink, yaw=yaw))

    def linked(self, parent, key, pos, yaw, build):
        name = 'Fit_'+parent.name+'_'+str(len(self.book.parts))
        if key in self.parts:
            return self.book.link(self.parts[key], name, pos, (0,yaw,0), parent)
        p = self.parts[key] = self.book.part(name,pos,(0,yaw,0),parent)
        build(p)
        return p


class House:
    def __init__(self, guide, site, root):
        self.guide, self.s, self.root = guide, site, root
        self.book, self.town = guide.book, guide.town
        self.key = key = site.id
        self.names = (TOWN if self.town else INTERNATIONAL)[key].split('|')
        self.uses = (TOWN_USE if self.town else INTERNATIONAL_USE)[key].split()
        self.w, self.d = site.w, site.d
        self.x, self.z = x,z = site.w/2,site.d/2
        self.terrace = key == 'D1'
        assert len(self.names) == len(self.uses) == site.floors+int(self.terrace), (key,self.names)
        self.ink = {'Stacks':'963f32', 'Library':'224e72', 'D3':'b25239', 'Core':'893c38',
                    'D1':'366f64', 'Create':'1f787e','Music':'8e3541','Renhou':'47635d',
                    'Arena':'2e6a76','Meal1':'b44f32','D5Dining':'994037'}.get(key, ('2e6c68','275478','9c4935')[sum(map(ord,key))%3])
        self.rise = 3.25 if key not in ('Stacks','D3','F3','Core') else 3.48
        self.heights = [BASE]+[round(BASE+3.68+self.rise*j,4) for j in range(len(self.names)-1)]
        self.top = self.heights[-1]+(0 if self.terrace else 4.12 if key=='Arena' else self.rise)
        self.a = 90 if key in ('D3','F3','Arena') else 0
        if self.a:
            self.sx,self.sz = x-5.38, -z+2.44
        else:
            off = {'Stacks':4.14,'Core':3.29,'Create':2.64}.get(key,2.4)
            self.sx,self.sz = x-off, max(-2.12,2.66-z)
        # The mouth opens onto the transverse aisle on every storey.
        self.well = box_at(*self.xy(0,(RUN+RETURN)/2), 2*HALF, RUN+RETURN,self.a)
        assert sh.box(-x+.29,-z+.29,x-.29,z-.29).contains(self.well), key
        self.wells = []
        if key=='Stacks': self.wells=[(0,0,6.72,8.56)]
        if key=='Library': self.wells=[(-.48,0,4.42,4.08)]
        if key=='Create': self.wells=[(-.41,0,4.38,4.38)]
        if key=='Arena': self.wells=[(-1.23,.92,self.w-6.74,self.d-8.54)]
        if key=='Music': self.wells=[(-1.87,1.49,5.47,4.76)]
        if key=='Forum': self.wells=[(-1.93,1.34,self.w-7.81,4.12)]
        if key=='Renhou': self.wells=[(-.72,-.44,3.62,3.43)]
        for cx,cz,w,d in self.wells:
            assert self.well.distance(box_at(cx,cz,w,d,0))>.15, key
        self.treads = []
        self.aims = []
        for i,h in enumerate(self.heights):
            u,v = 0,-z+1.84
            if i>0 and key in ('D3','F3'): v = -z+3.18
            self.aims.extend((u,round(v,4)))
        guide.houses.append(dict(id=key, names=self.names, heights=self.heights, x=self.sx, z=self.sz,
            angle=self.a, half=HALF, run=RUN, landing=RETURN, aims=self.aims, terrace=self.terrace))

    def xy(self,u,v):
        a=radians(self.a)
        return self.sx+u*cos(a)+v*sin(a), self.sz-u*sin(a)+v*cos(a)

    def label(self,p,*args,**kw): self.guide.label(p,*args,**kw)

    def voids(self,i):
        if i == 0: return []
        if self.key in ('Music','Forum') and i>1: return []
        return self.wells

    def plate(self,i):
        # Split the slab into rectangles for headroom and walk sampling. Every
        # railing borders a real hole. No invisible deck through the atrium.
        y=self.heights[i]
        p=self.book.part('Plateau_'+self.key+'_'+str(i+1),(0,y,0),parent=self.root)
        x,z=self.x-.115,self.z-.115
        bounds=sh.box(-x,-z,x,z)
        cuts=[self.well] if i else []
        for a,b,w,d in self.voids(i):
            cuts.append(box_at(a,b,w,d,0))
            for side in (-1,1):
                rail(self.book,p,(a-w/2,b+side*d/2),(a+w/2,b+side*d/2),self.ink)
                rail(self.book,p,(a+side*w/2,b-d/2),(a+side*w/2,b+d/2),self.ink)
        floor=bounds-merge(cuts)
        self.treads.append(floor)
        xs=sorted(set([a for hole in [bounds]+cuts for a in hole.bounds[::2]]))
        colour=['e8d6b9','e4d2b2','ecdcc1','dfceaf'][i%4]
        if self.uses[i] in ('concert','orchestra','court','timber','rare'): colour='c78c57'
        if self.uses[i]=='garden': colour='d5bc9a'
        if self.key=='Stacks':colour='e2ddd0' if i in (0,1,4) else 'e1bf9a'
        for left,right in zip(xs,xs[1:]):
            if right-left < .0001: continue
            for line in sh.get_parts(floor.intersection(sh.LineString([((left+right)/2,-z),((left+right)/2,z)]))):
                lo,hi=line.bounds[1::2]
                if hi-lo < .0001: continue
                thick=.177 if i else .09
                size=(right-left,thick,hi-lo)
                u,v=(left+right)/2,(lo+hi)/2
                p.slab((u,-thick/2,v),size,colour,'Book',EDGE if i else OAK,'fff0d5')
                self.book.block((u,-thick,v),size[0],size[2],thick,role='Deck',parent=p)
        # A recessed brass perimeter, scored tiles and a runner to the stair.
        def line(a,b,width,ink):
            for l in sh.get_parts(sh.LineString([a,b]).intersection(floor)):
                if l.length<.025: continue
                (x0,z0),(x1,z1)=l.coords[0],l.coords[-1]
                p.slab(((x0+x1)/2,.002,(z0+z1)/2),(max(width,abs(x0-x1)),.003,max(width,abs(z0-z1))),ink)
        for k in range(1,ceil(x*1.48)):
            xx=-x+1.35*k
            line((xx,-z),(xx,z),.012,tint(colour,-.124))
        for k in range(1,ceil(z*1.48)):
            zz=-z+1.35*k
            line((-x,zz),(x,zz),.012,tint(colour,-.135))
        for sign in (-1,1):
            line((sign*(x-.24),-z),(sign*(x-.24),z),.05,EDGE)
        if self.uses[i] not in ('court','garden'):
            end=-z+2.48
            p.slab((0,.006,(end-z)/2),(1.76,.007,2.48),self.ink,'Book',CORE)
            for s in (-1,1):
                p.slab((s*.783,.011,(end-z)/2),(.026,.003,2.44),'f5d298')
            # Arrow in the entrance mat points down the open cross aisle.
            for s in (-1,1):
                p.beam((.26*s,.016,end-.46),(0,.016,end-.23),.044,CREAM,depth=.006,normal=UP)
        return p

    def circulation(self):
        for i in range(len(self.names)): self.plate(i)
        for i,y in enumerate(self.heights):
            # Railings are continuous across flights but never close the two
            # ends when the same landing serves both an up and a down flight.
            last=i==len(self.names)-1
            p=self.book.part(f'Stair_{self.key}_{i+1}',(self.sx,y,self.sz),(0,self.a,0),self.root)
            if i==0 or last:
                x=HALF*(-1 if last else 1)
                rail(self.book,p,(0,0),(x,0),self.ink)
                if not i:
                    p.slab((x/2,.455,0),(HALF-.06,.862,.092),self.ink,'Book',EDGE)
                    self.label(p,'楼梯   ↑',x/2,.55,-.061,.25)
            if last: continue
            dy=self.heights[i+1]-y
            # Two real half flights. The thin handrail follows the continuous
            # sole ramp. Steps are centred on this ramp to halve the sole error.
            for side in (-1,1):
                left=side==-1
                x=side*HALF/2
                base=0 if left else dy/2
                p.local((x,base,0 if left else RUN),(0,0 if left else 180,0))
                count=11 if i==0 else 10
                rise,step=dy/(2*count),RUN/count
                for j in range(count):
                    t=(j+.5)*rise
                    p.slab((0,t-rise*.5,(j+.5)*step),(HALF-.04,rise,step), 'efd7af' if j%2 else 'eacfaa','Book','be8861')
                    p.slab((0,t+.005,j*step+.025),(HALF-.09,.01,.043),INK if j else 'b6492d')
                p.panel([(-HALF*.49,-.083,0),(HALF*.49,-.083,0),(HALF*.49,dy*.5-.083,RUN),(-HALF*.49,dy*.5-.083,RUN)],
                        (0,-.114,0),CREAM,'Kraft',EDGE)
                for wall in (-1,1):
                    u=wall*(HALF/2-.036)
                    for j in range(0,count+1):
                        v=j*step; h=j*rise
                        p.slab((u,h+.436,v),(.033,.948,.038),STEEL)
                    for h,r,c in ((.913,.063,EDGE),(.347,.034,STEEL),(-.023,.117,self.ink)):
                        p.beam((u,h,0),(u,h+dy/2,RUN),r,c,'Kraft')
                p.local()
                self.book.block((x,base,RUN/2),HALF,RUN,dy/2,0 if left else 180,'Ramp',p,dy/2)
            p.slab((0,dy/2-.078,RUN+RETURN/2),(2*HALF,.156,RETURN),'e2c6a5','Book',EDGE,CREAM)
            self.book.block((0,dy/2-.156,RUN+RETURN/2),HALF*2,RETURN,.156,role='Deck',parent=p)
            # Guard rails alongside the entire opening, including below a
            # high landing. The centre guard stops just before the turn.
            self.book.block((0,-.04,RUN/2-.056),.093,RUN-.07,dy+1.05,role='Rail',parent=p)
            for side in (-1,1):
                x=HALF*side
                self.book.block((x,-.04,(RUN+RETURN)/2),.093,RUN+RETURN,dy+1.02,role='Rail',parent=p)
                rail(None,p,(x,RUN),(x,RUN+RETURN),self.ink,dy/2)
                p.slab((x,.502*dy,RUN+RETURN),(.107,dy,.105),STEEL)
            rail(None,p,(-HALF,RUN+RETURN),(HALF,RUN+RETURN),self.ink,dy/2)
            self.book.block((0,-.04,RUN+RETURN),2*HALF,.106,dy+1.04,role='Rail',parent=p)
            p.slab((0,dy/2+1.49,RUN+RETURN-.062),(1.49,.545,.084),self.ink,'Book',CORE)
            self.label(p,f'{i+1}F   /   {i+2}F',0,dy/2+1.49,RUN+RETURN-.117,.248)
            for side in (-1,1):
                p.slab((.67*side,dy/2+.036,RUN+RETURN*.5),(.73,.022,.067),self.ink)
            # Projecting ribbon sign visible from the aisle, above head height.
            p.slab((0,2.47,-.18),(3.22,.425,.094),self.ink,'Kraft',EDGE)
            for u in (-1.3,1.3):p.slab((u,(dy+2.49)/2,-.18),(.027,dy-2.49,.026),STEEL)
            self.label(p,f'{i+1}F   ↑   {i+2}F  {self.names[i+1]}',0,2.47,-.242,.183)


from craft import Y as UP


def rail(book,p,a,b,dye,y=0):
    x,z=a; u,v=b
    dx,dz=u-x,v-z
    length=abs(dx)+abs(dz)
    n=max(2,ceil(length/.78))
    for i in range(n+1):
        p.slab((x+dx*i/n,y+.491,z+dz*i/n),(.051,.982,.051),STEEL)
    for h,t,col in ((.973,.077,EDGE),(.14,.083,dye),(.57,.036,dye)):
        p.slab(((x+u)/2,y+h,(z+v)/2),(max(abs(dx),.081),t,max(abs(dz),.081)),col,'Book')
    p.slab(((x+u)/2,y+.521,(z+v)/2),(max(abs(dx),.029),.757,max(abs(dz),.029)),'79b6bd','Cellophane')
    if book:
        book.block(((x+u)*.5,y,(z+v)*.5),max(abs(dx),.095),max(abs(dz),.095),1.02,role='Rail',parent=p)
