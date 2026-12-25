"""Shared plan view used by the Blender dies and the illustrated pocket maps."""
from __future__ import annotations

from dataclasses import dataclass, replace
from functools import cached_property
from math import cos, radians, sin
from pathlib import Path
import json
import os
import sys
from campus_folds import Terrace

if os.getenv("FOLDBOOK_DIECUT"):
    sys.path.insert(0, os.environ["FOLDBOOK_DIECUT"])
import shapely as sh
from shapely import affinity

RESOURCES = Path(__file__).resolve().parents[1] / "Assets" / "Campuses" / "Resources"
GROUND = .029
FLAT = {"green", "park", "road", "yard", "dock", "pool", "trail", "circle"}
SPORT = {"field", "court", "cricket"}
OPEN = FLAT | SPORT | {"gate", "stands", "bridge", "pavilion"}
XY = tuple[float, float]


def pairs(path: list[float]) -> list[XY]:
    return list(zip(path[::2], path[1::2], strict=True))


def box_at(x: float, z: float, w: float, d: float, yaw: float) -> sh.Polygon:
    rect = sh.box(x-w/2, z-d/2, x+w/2, z+d/2)
    return affinity.rotate(rect, -yaw, origin=(x, z))


@dataclass(frozen=True, kw_only=True)
class Plot:
    """The entrance is at local -Z. The front point is on the pavement."""

    id: str
    title: str
    form: str
    x: float
    z: float
    w: float
    d: float
    angle: float
    floors: int
    zone: int
    front: list[float]
    room: str = ""
    note: str = ""
    caption: str = ""

    wings: list[dict] | None = None

    @cached_property
    def blocks(self) -> tuple[Plot, ...]:
        if self.wings and (self.room or self.form in OPEN):
            raise ValueError(f"Only exterior groups may split into wings: {self.id}")
        extra = tuple(replace(self, id=f"{self.id}_Wing{i}", wings=None, **wing)
                      for i, wing in enumerate(self.wings or (), 1))
        return (self, *extra)

    @cached_property
    def outline(self) -> sh.Geometry:
        plates = [box_at(p.x, p.z, p.w, p.d, p.angle) for p in self.blocks]
        if len(plates)==1:
            return plates[0]
        for i, part in enumerate(plates):
            if any(part.distance(other) < .9 for other in plates[:i]):
                raise ValueError(f"Allow clearance for the folded eaves at {self.id}")
        return merge(plates)

    def world(self, x: float, z: float) -> XY:
        a = radians(self.angle)
        return self.x + x*cos(a) + z*sin(a), self.z - x*sin(a) + z*cos(a)


def merge(polygons) -> sh.Geometry:
    return sh.union_all(list(polygons), grid_size=.001)


class Plan:
    """Read only original coordinates and linework. No survey images are needed."""

    def __init__(self, name: str) -> None:
        data = json.loads((RESOURCES / f"{name}Plan.json").read_text(encoding="utf-8"))
        self.name = data["name"]
        self.storeys = data.get("storeys", False)
        self.old = name == "Jiaogong"
        self.entry = sh.Point(*data["entry"][:2])
        self.sites = {s["id"]: Plot(**s) for s in data["sites"]}
        self.edge = sh.Polygon(pairs(data["edge"]))
        self.pools = {w["id"]: sh.Polygon(pairs(w["bank"])) for w in data["waters"]}
        self.channels = {w["id"] for w in data["waters"] if w["navigable"]}
        self.wet = merge(self.pools.values())
        self.land = self.edge - self.wet
        self.overpass = data.get("overpass")
        self.relief = data.get("relief")
        self.terraces = [Terrace(**t) for t in data.get("terraces", [])]
        self.bridges = data.get("crossings", [])
        self.beds = merge(p.outline for p in self.sites.values() if p.form not in OPEN)
        self.sport = merge(p.outline for p in self.sites.values() if p.form in SPORT or p.id == "OldCourt")
        self.guards = merge([p.outline for p in self.sites.values()
                             if p.form in ("gate", "bridge", "pavilion", "stands", "circle")] +
                            [box_at(b["x"], b["z"], b["width"], b["depth"], b["angle"]) for b in self.bridges])
        self.signs = merge(sh.Point(*p.front).buffer(1.75) for p in self.sites.values())
        self.sidewalks = [sh.LineString(pairs(r["line"])) for r in data["roads"]]
        self.widths = [r["width"] for r in data["roads"]]
        self.kinds = [r["kind"] for r in data["roads"]]
        self.ways = {}
        for key in ("street", "lane", "path"):
            strips = [line.buffer(w/2, quad_segs=3) for line, w, kind in
                      zip(self.sidewalks, self.widths, self.kinds, strict=True) if kind == key]
            if key == "path":
                for p in self.sites.values():
                    if p.form not in OPEN and p.w >= 3:
                        entrance = sh.LineString([p.front, p.world(0, -p.d/2)])
                        if entrance.length > .001:
                            strips.append(entrance.buffer(min(p.w*.31, 1.55), quad_segs=4))
                    elif p.form in ("circle", "yard", "green", "pavilion"):
                        strips.append(p.outline.buffer(.3, quad_segs=2))
            self.ways[key] = merge(strips) & self.edge
        self.pavement = merge(self.ways.values())
        self.check_streets()
        self.banks = self.land & self.wet.buffer(.43, quad_segs=4)
        self.available = self.land - merge([self.beds.buffer(.78), self.sport.buffer(.55),
            self.guards.buffer(.53), self.signs, self.pavement.buffer(.29), self.banks])
        if self.name != name or not self.land.is_valid or len(self.sites) != len(data["sites"]):
            raise ValueError("Invalid campus sheet")
        for site in self.sites.values():
            if not self.edge.contains(sh.Point(*site.front)) or min(site.w, site.d) <= 0:
                raise ValueError(f"Misplaced entrance at {site.id}")

    def check_streets(self) -> None:
        """Check the width of each actual inlay before adding porches and props."""
        spans = merge(box_at(b["x"], b["z"], b["width"], b["depth"], b["angle"])
                      for b in self.bridges)
        shores = self.wet - spans
        solids = self.beds | self.sport | merge(s.outline for s in self.sites.values()
                                                if s.form == "stands")
        if len(sh.get_parts(self.pavement)) != 1:
            raise ValueError(f"{self.name} has an isolated street or doorway")
        for index, (r, w, kind) in enumerate(zip(self.sidewalks,self.widths,self.kinds,strict=True)):
            if w <= 0 or not r.is_simple or r.length <= 0:
                raise ValueError(f"{self.name} road {index} has a broken path")
            band = r.buffer(w/2, quad_segs=3)
            if (solids & band).area > .000001 or (shores & band).area > .000001:
                raise ValueError(f"{self.name} road {index} overlaps a building, court or bank")
            if kind != "street" and not self.edge.covers(band):
                raise ValueError(f"{self.name} road {index} runs off the page")

    def floor(self, x: float, z: float) -> float:
        if self.terraces:
            return GROUND + sum(t.lift(x,z) for t in self.terraces)
        if not self.relief:
            return GROUND
        a,b,c,d,e,slope = self.relief
        offset = min(-x-a, -z-b)
        return GROUND + (min(c,max(0,offset)) + min(e-d,max(0,offset-d)))*slope

    def facets(self):
        """Intersect the pavement with planar folds before triangulation."""
        if self.terraces:
            remaining = self.edge
            if self.relief:
                raise ValueError("Use only one terrain profile per sheet")
            for t in self.terraces:
                base, top = t.contour(0), t.contour(t.run)
                footprint = sh.Polygon(base)
                if not remaining.contains(footprint):
                    raise ValueError("Nest each terrace on the previous landing")
                # A fountain may sit on a flat landing. Boats still require the
                # base waterline, and a bank must never straddle a fold.
                landing = sh.Polygon(top)
                for key, pool in self.pools.items():
                    if footprint.intersects(pool) and (key in self.channels or not landing.contains(pool)):
                        raise ValueError(f"Cannot fold through the water at {key}")
                yield remaining - footprint
                for i in range(len(base)):
                    yield sh.Polygon([base[i-1],base[i],top[i],top[i-1]])
                remaining = landing
            yield remaining
            return
        if not self.relief:
            yield self.edge
            return
        a,b,c,d,e,_ = self.relief
        xmin, zmin, _, _ = self.edge.bounds
        remaining = self.edge
        size = max(self.edge.bounds[2]-xmin, self.edge.bounds[3]-zmin)*2
        ridge = sh.Polygon([(-a-size,-b-size),(-a+size,-b+size),(-a-size,-b+size)])
        for level in (0,c,d,e):
            window = sh.box(xmin-1, zmin-1, -a-level, -b-level)
            band = remaining - window
            yield band & ridge
            yield band - ridge
            remaining = remaining & window
        yield remaining
