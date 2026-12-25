"""Print the original cut plans for the pocket atlas. Requires only Pillow."""
from __future__ import annotations

import json
from math import cos, radians, sin, tau
from pathlib import Path

from PIL import Image, ImageDraw

from campus_folds import Terrace
from campus_ink import crowns, huanshi, sport
from campus_seals import print_seals

PAPER = Path(__file__).resolve().parents[1] / "Assets" / "Campuses" / "Resources"
PRINTS = PAPER.parent / "Prints"
CREAM = "#fffbed"
NAVY = "#173451"
SKIP = {"green", "park", "road", "yard", "dock", "pool", "trail", "circle"}


def atlas(name: str) -> None:
    data = json.loads((PAPER / f"{name}Plan.json").read_text(encoding="utf-8"))
    edge = data["edge"]
    x0, x1 = min(edge[::2]), max(edge[::2])
    z0, z1 = min(edge[1::2]), max(edge[1::2])
    density = 4096 / (x1 - x0)
    size = (4096, round((z1 - z0) * density))
    page = Image.new("RGBA", size, "#d8e2bd")
    draw = ImageDraw.Draw(page)

    def pixel(x: float, z: float) -> tuple[int, int]:
        return round((x-x0)*density), round((z1-z)*density)

    def rim(points: list[float]) -> list[tuple[int, int]]:
        return [pixel(x,z) for x,z in zip(points[::2],points[1::2],strict=True)]

    def disk(p: tuple[int,int], r: float, fill: str) -> None:
        x,y=p
        draw.ellipse((x-r,y-r,x+r,y+r),fill)

    def line(points: list[tuple[int,int]], width: float, fill: str) -> None:
        pen=max(1,round(width*density))
        draw.line(points,fill,pen,joint="curve")
        for p in points:
            disk(p,pen*.5,fill)

    def floor(s: dict, ink: str | None, shift: tuple[float,float]=(0,0), inset: float=0,
              outline: str | None=None) -> None:
        w=s.get("w",s.get("width"))*.5-inset
        d=s.get("d",s.get("depth"))*.5-inset
        a=radians(s["angle"])
        pts=[pixel(s["x"]+shift[0]+x*cos(a)+z*sin(a),s["z"]+shift[1]+z*cos(a)-x*sin(a))
             for x,z in ((-w,-d),(-w,d),(w,d),(w,-d))]
        draw.polygon(pts,ink,outline,width=3)

    if data.get("relief"):
        for i in range(13):
            x=-22-i*2.65
            z=-56-i*2.65
            draw.polygon([pixel(x0,z0),pixel(x,z0),pixel(x,z-11),
                          pixel(x-3,z-2),pixel(x-8,z),pixel(x0,z)],("#a0c499","#b6cfa0")[i%2])
    for rows in data.get("terraces",[]):
        fold=Terrace(**rows)
        for i,green in enumerate(("#afc68d","#b9d19c","#c4daa7","#d3dfb6")):
            draw.polygon([pixel(x,z) for x,z in fold.contour(i*fold.run/3)],green,"#8fb189",width=3)
    # Read the actual planted avenues from the latest outdoor model.
    cherry_zones=[(s["x"],s["z"]) for s in data["sites"] if s["id"] in ("CherryPlaza","CherryGrove")]
    ginkgo_zones=[(s["x"],s["z"]) for s in data["sites"] if s["id"]=="GinkgoWalk"]
    wutong_zones=[(s["x"],s["z"]) for s in data["sites"] if s["id"] in ("WutongWalk","WestWalk")]
    bamboo_zones=[(s["x"],s["z"]) for s in data["sites"] if s["id"]=="BambooCourt"]
    trees=Path(__file__).resolve().parent/"Exports"/f"{name}Gardens.folio"
    for j,(x,z,scale) in enumerate(crowns(trees)):
        radius=density*scale
        disk(pixel(x+.33,z-.28),radius*1.21,"#a2ba8b")
        disk(pixel(x,z),radius*1.24,"#699575")
        top=("#92b574","#9fb876","#7bad8b","#bcca8c")[j%4]
        if name=="YnuChenggong" and z>93 and abs(x)<42:
            top=("#ec8e99","#ffb2b8","#f098a5")[j%3]
        if name=="GdutDongfeng" and (abs(z-17.6)<.01 or x==-60 and z<0):
            top=("#f59f99","#efa5be","#e979a6")[j%3]
        if name=="YnuDonglu":
            if -104<x<2 and abs(abs(z-50)-4.4)<.01:
                top=("#eda336","#f7c73d","#ffe16b")[j%3]
            elif (-96<x<-73 and 23<z<43) or (abs(x)<31 and -101<z<-30):
                top=("#f68b89","#ffb7b3","#f19da3")[j%3]
        if name=="XisuChangan":
            if any((x-cx)**2+(z-cz)**2<28**2 for cx,cz in cherry_zones):
                top=("#ec8e99","#ffb2b8","#f098a5")[j%3]
            elif any(abs(x-gx)<16 and abs(z-gz)<44 for gx,gz in ginkgo_zones):
                top=("#f2c449","#e5ae34","#f8d866")[j%3]
        elif name=="XisuYanta":
            if any((x-bx)**2+(z-bz)**2<18**2 for bx,bz in bamboo_zones):
                top=("#5ea373","#74b57e","#4b8f68")[j%3]
            elif any(abs(x-wx)<38 and abs(z-wz)<18 for wx,wz in wutong_zones):
                top=("#c9a954","#b99b4c","#a4ab5c")[j%3]
        disk(pixel(x-.21,z+.17),radius*1.02,top)
    for s in data["sites"]:
        if s["form"] in {"green", "park", "yard", "circle"}:
            if name=="GdutLongdong" and s["form"]=="circle":
                continue
            if s["id"]=="Lavender":
                for i in range(13):
                    z=2.6+i*1.78
                    line([pixel(-36,z),pixel(-24,z+.7),pixel(-10,z+1.69)],1.41,
                         ("#aa79c7","#9773b0","#bd91ce")[i%3])
            elif name=="GdutDongfeng" and s["id"]=="WestCourt":
                floor(s,"#608d56",inset=1)
                floor(s,None,inset=2.18,outline=CREAM)
            elif s["form"]=="park":
                x,z=s["front"]
                disk(pixel(x,z),density*4.7,"#618970")
                disk(pixel(x,z),density*3,"#b1cc89")
            elif name=="ScutGzic" and s["form"]=="green":
                floor(s,"#acce79")
            else:
                floor(s,"#eeb482" if s["id"] in ("Plaza","Youth") else "#f7eacc")
    if name=="ScutGzic":
        # The palms are folded separately from the stock trees.
        for side in (-1,1):
            for z in (-105,-95,-80,-69):
                for i in range(7):
                    a=i*tau/7
                    x=8.36*side
                    line([pixel(x,z),pixel(x+1.38*cos(a),z+1.38*sin(a))],.63,"#41856a")
                disk(pixel(x,z),density*.56,"#97b94d")
    for add, ink in ((.55,"#c2b595"),(0,CREAM)):
        for road in data["roads"]:
            tone=ink
            if add==0 and road["kind"]=="street":
                tone="#8395a0"
            if add==0 and road["kind"]=="lane":
                tone="#ffedc4"
            line(rim(road["line"]),road["width"]+add,tone)
    for road in data["roads"]:
        if road["kind"]=="street":
            line(rim(road["line"]),.18,CREAM)
    for s in data["sites"]:
        if s["form"] in SKIP or s["form"] in ("bridge","court","field","cricket"):
            continue
        x,z=s["x"],s["z"]
        line([pixel(x,z),pixel(*s["front"])],min(2.7,s["w"]*.5),CREAM)
    if name=="Jiaogong":
        pad=pixel(126,3)
        for r,color in ((3.41,"#c77959"),(3.26,"#86ad76"),(1.94,CREAM),(1.7,NAVY),(.77,"#ffd246")):
            disk(pad,r*density,color)
        for s in data["sites"]:
            if s["id"]=="OldCourt":
                sport(s,draw,pixel,density)
            if s["id"]=="Parking":
                floor(s,"#95a599",outline=CREAM)
                for side in (-1,1):
                    for j in range(8):
                        x=s["x"]+(j-3.5)*1.84
                        line([pixel(x,s["z"]+side*1.34),pixel(x,s["z"]+side*4.1)],.16,CREAM)
    for w in data["waters"]:
        poly=rim(w["bank"])
        line(poly+poly[:1],1.1,"#fff5c9")
        draw.polygon(poly,"#74c9c4","#369c9c",width=6)
        draw.line(poly+poly[:1],"#489e9b",5)
    for bridge in data.get("crossings", []):
        floor(bridge,"#e2a264",outline=NAVY)
    if name=="GdutLongdong":
        sites={s["id"]:s for s in data["sites"]}
        court=sites["Plaza"]
        x,z=court["x"],court["z"]
        for r,c in ((13.6,"#bd6d49"),(12.9,CREAM),(11.9,"#8baf67"),(10.2,"#e5b570"),
                    (8.9,"#bd6d49"),(8.5,"#f1c78d"),(5.3,CREAM),(4.5,"#bd6d49")):
            disk(pixel(x,z),r*density,c)
        for j in range(16):
            a=radians(j*22.5)
            disk(pixel(x+7*cos(a),z+7*sin(a)),density,CREAM)
        for sign in (-1,1):
            line([pixel(x+sign*9,z),pixel(x+sign*13.6,z)],4.2,CREAM)
            line([pixel(x,z+sign*9),pixel(x,z+sign*13.6)],3.1,CREAM)
        stair=sites["Steps"]
        for j in range(8):
            x=stair["x"]+stair["w"]*((j+.5)/8-.5)
            ends=[pixel(x,stair["z"]+sign*stair["d"]/2) for sign in (-1,1)]
            line(ends,1,CREAM)
            line(ends,.28,"#b5744d")
    if name=="GdutJieyang":
        from jieyang_paper import landscape, rooftop
        landscape(data,pixel,line,floor)
    if name=="YnuDonglu":
        for index,row in enumerate(data["terraces"]):
            start=row["z"]-row["d"]/2
            steps=round(row["height"]*10)
            tread=row["run"]/steps
            half=6.25 if index<2 else 6.76
            for j in range(steps):
                z=start+j*tread
                line([pixel(-half,z),pixel(half,z)],tread,CREAM)
                line([pixel(-half,z),pixel(half,z)],.116,"#b58f6a")
        for x,z,r in ((0,-64,1.23),(0,0,1.93),(-29,-64,1.54),(32,-23,3.35)):
            for f,c in ((1,"#ab4533" if z>-64 else NAVY),(.74,CREAM),(.45,"#58acaf")):
                disk(pixel(x,z),density*r*f,c)
    if name=="YnuChenggong":
        for x,w,n,z,step in ((0,7,11,71,1.2),(-10.5,4.32,6,55,1.33),(10.5,4.32,6,55,1.33)):
            for j in range(n):
                y=z-j*step
                line([pixel(x-w,y),pixel(x+w,y)],step,CREAM)
                line([pixel(x-w,y),pixel(x+w,y)],.26,"#c2906c")
        for i in range(-2,3):
            disk(pixel(-12+i*5.16,-70.5),density*(1.07 if i else 2),CREAM)
        for x,z,r in ((41,9.7,2.4),(-44,99,2.76),(-105,0,4.97)):
            for f,c in ((1,"#b75b38"),(.79,CREAM),(.58,"#568781")):
                disk(pixel(x,z),density*r*f,c)
    if name=="ScutGzic":
        arcade=next(s for s in data["sites"] if s["id"]=="CoreBridge")
        bank=next(s for s in data["sites"] if s["id"]=="Bank")
        x,z=bank["front"]
        draw.rectangle([pixel(x-2.53,z+1.38),pixel(x+2.53,z-.96)],"#c98246",NAVY,width=3)
        floor(arcade,"#28695c",outline=NAVY)
        for i in range(11):
            x,z=arcade["x"],arcade["z"]+arcade["w"]*(i/10-.5)
            line([pixel(x-2.6,z),pixel(x+2.6,z)],.2,"#92bda2")
            if i%2:
                disk(pixel(x,z),density*.78,"#ffdc83")
    if name=="XisuChangan":
        by_id={s["id"]:s for s in data["sites"]}
        for a_id,b_id in (("TeachA","TeachB"),("TeachG","TeachH"),("TeachC","TeachD"),("TeachE","TeachF")):
            if a_id in by_id and b_id in by_id:
                sa,sb=by_id[a_id],by_id[b_id]
                if abs(sa["z"]-sb["z"])<3 and abs(sa["x"]-sb["x"])<46:
                    line([pixel(sa["x"],sa["z"]),pixel(sb["x"],sb["z"])],2.0,"#4a758f")
                    line([pixel(sa["x"],sa["z"]),pixel(sb["x"],sb["z"])],1.25,"#fffbed")
        if "Plaza" in by_id:
            pl=by_id["Plaza"]
            for f,c in ((3.6,"#c65b46"),(2.8,CREAM),(2.1,"#3c647e"),(1.1,"#e0a943")):
                disk(pixel(pl["x"],pl["z"]),density*f,c)
        if "CherryPlaza" in by_id:
            cp=by_id["CherryPlaza"]
            for f,c in ((4.2,"#3c647e"),(3.5,CREAM),(2.7,"#ec8e99"),(1.1,"#e0a943")):
                disk(pixel(cp["x"],cp["z"]),density*f,c)
    if name=="XisuYanta":
        by_id={s["id"]:s for s in data["sites"]}
        if "Plaza" in by_id:
            pl=by_id["Plaza"]
            for f,c in ((3.4,"#b84b39"),(2.6,CREAM),(1.8,"#36575f"),(.95,"#d8a142")):
                disk(pixel(pl["x"],pl["z"]),density*f,c)
        if "EastGarden" in by_id:
            eg=by_id["EastGarden"]
            for f,c in ((3.4,"#b84b39"),(2.6,"#f4e9d3"),(1.8,"#e6b347")):
                disk(pixel(eg["x"],eg["z"]),density*f,c)
    for s in data["sites"]:
        form=s["form"]
        if name=="GdutDongfeng" and s["id"]=="TableTennis":
            for j in range(-1,2):
                table=dict(s,x=s["x"]+j*5.7,w=3.1,d=1.77)
                floor(table,"#318588",outline=CREAM)
                floor(dict(table,w=.14,d=2),CREAM)
        if name=="GdutDongfeng" and s["id"]=="Plaza":
            for inset,dye in ((0,"#537849"),(.72,"#9bb949"),(1.63,CREAM)):
                floor(dict(s,w=6.2,d=6.4),dye,inset=inset)
            x,z=s["x"],s["z"]
            line([pixel(x,z),pixel(x,z+3.3)],.19,NAVY)
            draw.polygon([pixel(x,z+3.4),pixel(x+2.32,z+2.8),pixel(x,z+2)],"#df4039")
        if s["id"]=="YunGate":
            for side in (-1,1):
                pts=[pixel(side*(5.58+13*j/7),98.88+5.04*(j/7)**2) for j in range(8)]
                line(pts,1.73,"#c25b3e")
                for pos in (pts[0],pts[-1]):
                    disk(pos,1.72*density,"#743936")
                    disk(pos,1.28*density,"#ee9a69")
            continue
        if form=="pool" and s["id"]=="Swimming":
            for j in range(1,8):
                z=s["z"]+s["d"]*(j/8-.5)
                line([pixel(s["x"]+sign*s["w"]*.47,z) for sign in (-1,1)],.17,CREAM)
        if name=="GdufeFs":
            x,z=s["x"],s["z"]
            if s["id"]=="Heart":
                line([pixel(x+7*sin(a)**3,z+.41*(13*cos(a)-5*cos(2*a)-2*cos(3*a)-cos(4*a)))
                      for a in (j*tau/64 for j in range(65))],.91,"#cf5148")
            if s["id"]=="Volley":
                floor(s,"#438275",outline=CREAM)
                floor(dict(s,w=9,d=18),"#e49865",outline=CREAM)
                for j in (-3,0,3):
                    line([pixel(x-4.5,z+j),pixel(x+4.5,z+j)],.19,CREAM)
                continue
            if s["id"]=="Pier":
                floor(s,"#ba754b",outline=NAVY)
            if s["id"]=="Lawn":
                for sign in (-1,1):
                    floor(dict(s,d=4.9,z=z+sign*5.2),"#82b058")
        if form in SKIP or form=="pavilion":
            if name=="GdufeGz" and form=="pavilion":
                floor(s,"#ba8457",outline=NAVY)
                if s["id"]=="Bell":
                    x,z=s["x"],s["z"]
                    disk(pixel(x,z),2.51*density,CREAM)
                    line([pixel(x-1.46,z+.85),pixel(x,z),pixel(x+.59,z+1.7)],.32,NAVY)
            if s["id"] in ("Chulan","Pavilion","Clouds","HillRest","DawnGarden","SilkPavilion"):
                x,z=s["x"],s["z"]
                if s["id"] in ("Chulan","Pavilion","Clouds","HillRest"):
                    x,z=s["front"]
                disk(pixel(x,z),density*3.5,"#903d33")
                disk(pixel(x,z),density*2.6,"#de8151")
                disk(pixel(x,z),density*.7,CREAM)
            continue
        if form in {"court", "field", "cricket"}:
            sport(s,draw,pixel,density,blue=name=="GdutJieyang")
            continue
        if form=="bridge" and name=="GdutDongfeng":
            huanshi(data,s,draw,pixel,density)
            continue
        if form=="bridge":
            floor(s,"#c45835",outline=NAVY)
            floor(s,"#ffd246",inset=.46)
            for a in range(-16,17,2):
                if abs(a)>7:
                    line([pixel(s["x"]+a,s["z"]-1.12),pixel(s["x"]+a,s["z"]+1.12)],.24,"#8b4a38")
            continue
        slabs=[s,*s.get("wings",[])]
        if name=="GdufeGz" and s["id"]=="Books":
            slabs=[dict(s,w=s["w"]+9.93,d=s["d"]+3.11)]
        for slab in slabs:
            floor(slab,"#998a72",(.41,-.62))
        ink=("#e96742" if s["id"] in ("Museum","Library","WestLibrary","Culture")
             else "#698497" if s.get("room") else "#dd9568" if name=="Jiaogong" else "#e5b36f")
        if name=="GdutDxc":
            ink={"cube": "#364758", "engineering": "#5180a3" if s["id"] in ("Eng1","Eng2") else "#c1614e",
                 "lab": "#4c9987", "teaching": "#89ad71", "dining": "#e68747"}.get(form,ink)
        if name=="GdutLongdong":
            ink={"teaching":"#376677","library":"#44858f","lab":"#408d81","management":"#408d81",
                 "admin":"#ba6041","dining":"#e77535","house":"#db9661","gym":"#588ba1",
                 "gate":"#376677"}.get(form,ink)
        if name=="GdutJieyang":
            ink={"house":"#7b90a0","dining":"#e58a46","teaching":"#56a19b","lab":"#67aaa5",
                 "exchange":"#468697","admin":"#42858b","gate":"#c37948"}.get(form,"#cc664e")
        if name=="GdutDongfeng":
            ink={"house":"#d68155","seven":"#e28368","five":"#398d85","exhibit":"#315979",
                 "brick":"#bb5c3e","reindl":"#995046","dining":"#e6a349","gate":"#a0473e","clinic":"#67a487",
                 "library":"#d79050","stage":"#b74339"}.get(form,ink)
        if name=="YnuChenggong":
            ink={"house":"#d6855b","dining":"#daaa51","garden":"#4d8582","gym":"#568ca4",
                 "lab":"#bd6b50","school":"#d07757","gate":"#b9563f"}.get(form,"#bd573d")
        if name=="YnuDonglu":
            ink={"huize":"#c55337","cells":"#3b6c7a","hall":"#306e7c","tower":"#3b5169",
                 "courtHouse":"#488883","science":"#bb6448","gate":"#b05d43",
                 "residence":"#e7a332","dining":"#d97437"}.get(form,ink)
        if name=="ScutGzic":
            ink={"library":"#b4503c","core":"#a33a30","experiment":"#b4523b","lab":"#b96245",
                 "dining":"#e89341","house":"#d88963","highrise":"#ebbe86","gate":"#8d422e",
                 "teaching":"#b5573c"}.get(form,"#c36347")
        if name=="GdufeGz":
            ink={"library":"#276077","lab":"#418795","house":"#c4805b","gate":"#ad3e2c",
                 "teaching":"#6a9a92","dining":"#df7e3b"}.get(form,ink)
        if name=="GdufeFs":
            ink={"library":"#72534a", "house":"#cc5c3a", "lab":"#cc5c3a", "teaching":"#d36944",
                 "admin":"#496379", "college":"#b96a51", "gate":"#e6d7ae",
                 "centre":"#d2996b", "dining":"#357a78"}.get(form,ink)
        if name=="XisuChangan":
            ink={"library":"#3b6986","admin":"#c25b45","school":"#517c96","teaching":"#c96c50",
                 "lab":"#4f9085","research":"#5c7d99","auditorium":"#b85542","gym":"#4f86a1",
                 "dining":"#df8a49","clinic":"#5b9789","house":"#d99768","gate":"#b5523e"}.get(form,ink)
        if name=="XisuYanta":
            ink={"heritage":"#b84b39","library":"#36575f","han":"#a83e32","admin":"#c66749",
                 "school":"#4d7588","teaching":"#c56348","lab":"#4a8078","auditorium":"#a44539",
                 "gym":"#4b7c96","dining":"#d98345","clinic":"#568c82","house":"#cf885e","gate":"#a64436"}.get(form,ink)
        for slab in slabs:
            floor(slab,ink,outline="#735349")
            if min(slab["w"],slab["d"])>3.8:
                floor(slab,None,inset=.39,outline=CREAM)
        if name=="GdutLongdong" and form=="gate":
            # Leave all four through routes visible, including the teaching arch.
            floor({**s,"w":5.8 if s["id"]=="Teaching" else 7.6,"d":s["d"]+1.5},CREAM)
        if name=="GdutJieyang":
            rooftop(s,draw,pixel,density,disk,floor)
        if name=="GdufeFs":
            if s["id"]=="Library":
                floor(dict(s,w=32,d=10),"#76adae",outline=CREAM)
                for j in range(-10,11):
                    line([pixel(x+j*1.56,z-5),pixel(x+j*1.56,z+5)],.34,CREAM)
                line([pixel(x-23,z-8.3),pixel(x+23,z-8.3)],.67,"#f7be51")
            elif s["id"]=="Tongxin":
                floor(dict(s,w=11.87,d=18),"#719080",outline=CREAM)
                line([pixel(x-9.6,z-15),pixel(x-9.6,z+15)],.82,CREAM)
            elif s["id"]=="EastArch":
                line([pixel(x+.9,z-12),pixel(x+.9,z+14)],1.83,CREAM)
                line([pixel(x+2,z-18),pixel(x+2,z-7)],1.19,"#80593a")
        if name=="YnuChenggong" and form in ("tower","library","observatory"):
            r=min(s["w"],s["d"])*.41*density
            for q,c in ((1.11,CREAM),(1,"#27556c"),(.78,"#5cabba"),(.58,CREAM)):
                disk(pixel(s["x"],s["z"]),r*q,c)
        if form=="seven":
            floor(dict(s,w=12,d=8),"#acddcf",outline=CREAM)
            for side in (-1,1):
                p=pixel(s["x"]+side*7.07,s["z"]-s["d"]/2-.43)
                for r,c in ((1.58,"#793534"),(1.25,CREAM),(.92,"#f69e7a")):
                    disk(p,density*r,c)
        if name=="GdutDongfeng" and form=="five":
            floor(dict(s,x=s["x"]-.35*s["w"],w=.3*s["w"]),"#6eb0a2",inset=.44,outline=CREAM)
        if name=="ScutGzic":
            x,z=s["x"],s["z"]
            if s["id"]=="Stacks":
                for side in (-1,1):
                    wing=dict(s,x=x+side*9.6,w=9.8,d=s["d"]-2.2)
                    floor(wing,"#c9674b",outline=CREAM)
                    for k in range(-3,4):
                        rz=z+k*2.4
                        line([pixel(x+side*5.2,rz),pixel(x+side*14.0,rz)],.18,CREAM)
                floor(dict(s,w=9.4,d=s["d"]-2.0),"#8fc6cd",outline=CREAM)
                floor(dict(s,z=z-s["d"]/2+.75,w=12.8,d=2.2),CREAM,outline="#735349")
            if s["id"]=="Core":
                for i in range(3):
                    u,row=x+(-1)**i*.79,z+3.52*(i-1)
                    line([pixel(u-5,row),pixel(u+5,row)],1.95,"#264961")
                    line([pixel(u-5,row+.98),pixel(u+5,row+.98)],.23,CREAM)
            if s["id"]=="Chime":
                disk(pixel(x,z),2.11*density,NAVY)
                disk(pixel(x,z),1.82*density,"#ffc14e")
                line([pixel(x-1,z+.76),pixel(x,z),pixel(x+1,z+.76)],.35,NAVY)
        if name=="GdufeGz" and s["id"]=="Books":
            x,z=s["x"],s["z"]
            for j in range(5):
                half=8+j*1.36
                line([pixel(x-half,z-6+j*3),pixel(x+half,z-6+j*3)],1.32,CREAM)
        if s["id"]=="Courtyard":
            floor(s,"#99b677",inset=4.32,outline=CREAM)
        if form=="cube":
            floor(s,"#a1bfc5",inset=6.5,outline=CREAM)
            for col,row,dye in ((1,-1,"#399855"),(-1,-1,"#4791cf"),(1,1,"#f7be51"),(-1,1,"#e87c41")):
                x,z=s["x"]+col*6,s["z"]+row*6
                draw.rectangle([pixel(x-1.6,z+1.6),pixel(x+1.6,z-1.6)],dye)
        if s.get("room"):
            disk(pixel(*s["front"]),density*.91,NAVY)
    if data.get("storeys"):
        from scut_atlas import details
        details(data, PAPER, draw, density, line, disk, pixel, floor)
    mask=Image.new("L",size)
    ImageDraw.Draw(mask).polygon(rim(edge),255)
    draw.line(rim(edge)+rim(edge)[:1],"#996048",max(4,round(density*.56)))
    page.putalpha(mask)
    target=(round(size[0]*2048/size[1]),2048) if size[1]>size[0] else (2048,size[1]//2)
    page=page.resize(target,Image.Resampling.LANCZOS)
    page.save(PRINTS/f"{name}Ink.png")
    marks=[s["id"] for s in data["sites"] if s.get("note")]
    if name=="GdutDxc":
        from gdut_seals import GdutDie
        print_seals(marks,PRINTS/f"{name}Seals.png",GdutDie)
    elif name=="GdutLongdong":
        from longdong_seals import LongdongDie
        print_seals(marks,PRINTS/f"{name}Seals.png",LongdongDie)
    elif name=="GdutJieyang":
        from jieyang_seals import JieyangDie
        print_seals(marks,PRINTS/f"{name}Seals.png",JieyangDie)
    elif name=="GdutDongfeng":
        from dongfeng_seals import DongfengDie
        print_seals(marks,PRINTS/f"{name}Seals.png",DongfengDie)
    elif name=="YnuChenggong":
        from ynu_seals import YnuDie
        print_seals(marks,PRINTS/f"{name}Seals.png",YnuDie)
    elif name=="YnuDonglu":
        from donglu_seals import DongluDie
        print_seals(marks,PRINTS/f"{name}Seals.png",DongluDie)
    elif name=="ScutDxc":
        from scut_dxc_seals import TownDie
        print_seals(marks,PRINTS/f"{name}Seals.png",TownDie)
    elif name=="ScutGzic":
        from scut_seals import ScutDie
        print_seals(marks,PRINTS/f"{name}Seals.png",ScutDie)
    elif name=="GdufeGz":
        from gdufe_seals import GdufeDie
        print_seals(marks,PRINTS/f"{name}Seals.png",GdufeDie)
    elif name=="GdufeFs":
        from foshan_seals import FoshanDie
        print_seals(marks,PRINTS/f"{name}Seals.png",FoshanDie)
    elif name=="XisuChangan":
        from xisu_seals import XisuDie
        print_seals(marks,PRINTS/f"{name}Seals.png",XisuDie)
    elif name=="XisuYanta":
        from xisu_yanta_seals import XisuYantaDie
        print_seals(marks,PRINTS/f"{name}Seals.png",XisuYantaDie)
    else:
        print_seals(marks,PRINTS/f"{name}Seals.png")


if __name__=="__main__":
    for plan in sorted(PAPER.glob("*Plan.json")):
        atlas(plan.stem.removesuffix("Plan"))
