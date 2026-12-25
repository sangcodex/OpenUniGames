"""Print SCUT landmarks and the exact locations of the eight walk posters."""
import json
from math import cos,sin,radians,tau


def details(data,resources,draw,density,line,disk,pixel,floor):
    sites={s['id']:s for s in data['sites']}
    navy,paper,teal='#21475a','#ffedc6','#2c776d'
    if data['name']=='ScutDxc':
        q=sites['Plaza'];x,z=q['x'],q['z']
        for i in range(32):
            a=tau*i/32
            line([pixel(x+r*cos(a),z+r*sin(a)) for r in (4.43,10.9)],.18,'#af714c')
        for r in (6.46,8.47,10.98):
            line([pixel(x+r*cos(tau*i/48),z+r*sin(tau*i/48)) for i in range(49)],.253,paper)
        for r,ink in ((4.41,navy),(4.05,paper),(3.6,'#388e9b'),(2.38,'#8fcecb'),(.736,paper)):
            disk(pixel(x,z),r*density,ink)
        s=sites['Library'];t=radians(s['angle'])
        def point(a,b):return pixel(s['x']+a*cos(t)+b*sin(t),s['z']-a*sin(t)+b*cos(t))
        for w,c in ((2.91,'#733f38'),(1.92,'#bb583a'),(.38,paper)):
            a=[radians(i*4.4) for i in range(-9,10)]
            line([point(25.65*sin(v),-6.65-25.65*(1-cos(v))) for v in a],w,c)
        floor(dict(s,w=4.43,d=4.08),'#77bdc8',outline=paper)
        for k in ('Music','Renhou'):
            s=sites[k];floor(s,teal if k=='Renhou' else '#ae5b37',inset=.57,outline=paper)
            if k=='Renhou':floor(dict(s,w=4.11,d=3.68),'#b0ca84',outline=paper)
            else:
                for j in range(5):line([pixel(s['x']+j*1.54-3,s['z']+3.67),pixel(s['x']+j*1.54-3,s['z']-3.67)],.37,paper)
        for r,c in ((2.85,teal),(2.22,'#8abd6d')):disk(pixel(53,82),r*density,c)
    elif data['name']=='ScutGzic':
        s=sites['D1'];floor(s,'#a2b871',inset=.73,outline=paper)
        for i in range(7):
            x=s['x']-7.48+i
            line([pixel(x,s['z']-2.74),pixel(x,s['z']+2.68)],.47,'#f0cb8e')
    guide=json.loads((resources/(data['name']+'Streets.json')).read_text(encoding='utf-8'))
    for event in guide['stops']:
        x,z=event['x'],event['z']
        for r,ink in ((1.831,paper),(1.49,navy)):
            draw.polygon([pixel(x+r*i,z+r*j) for i,j in ((1,0),(0,1),(-1,0),(0,-1))],ink)
        disk(pixel(x,z),density*.701,'#ffca56')
