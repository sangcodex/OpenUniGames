"""Quad cages for the campus vinyl cast. Standalone NumPy, no bpy required.

The body has one dorsal cut. Three holes in its front grid are woven back
into the same surface as eyelid/iris and lip rings. Limbs are closed vinyl
pieces, with cross-sections on both sides of each pivot. No decimation.
"""
from __future__ import annotations

import itertools
from math import asin, cos, pi, sin, sqrt, tau

import numpy as np
from cast_profiles import CAST

# Atlas cells in pixels at 1024. Leave an eight-pixel skirt on every side.
CELLS = {
    "Body": (0, 0, 640, 1024),
    "EyeL": (640, 0, 832, 192), "EyeR": (832, 0, 1024, 192),
    "Mouth": (640, 192, 832, 320), "Flower": (832, 192, 1024, 320),
    "ArmL": (640, 320, 832, 544), "ArmR": (832, 320, 1024, 544),
    "LegL": (640, 544, 832, 736), "LegR": (832, 544, 1024, 736),
    "EarL": (640, 736, 832, 896), "EarR": (832, 736, 1024, 896),
    "Tail": (640, 896, 1024, 1024), "Hair": (640, 736, 1024, 1024),
}


def _unit(vec):
    return vec / np.linalg.norm(vec)


def _profile(rows):
    """Piecewise cubic Hermite on squared radii gives round, not pointed, poles."""
    data = np.array(rows, float)
    z, values = data[:, 0], data[:, 1:]
    values[:, :2] **= 2
    delta = np.diff(values, axis=0) / np.diff(z)[:, None]
    slopes = np.zeros_like(values)
    slopes[0], slopes[-1] = delta[0], delta[-1]
    left, right = delta[:-1], delta[1:]
    np.divide(2 * left * right, left + right, out=slopes[1:-1], where=left * right > 0)

    def evaluate(h):
        h = np.clip(h, z[0], z[-1])
        i = np.clip(np.searchsorted(z, h) - 1, 0, len(z) - 2)
        dz = z[i + 1] - z[i]
        t = ((h - z[i]) / dz)[..., None]
        d = dz[..., None]
        result = ((1 - t)**2 * ((1 + 2*t) * values[i] + t * d * slopes[i])
                  + t**2 * ((3 - 2*t) * values[i+1] - (1 - t) * d * slopes[i+1]))
        result[..., :2] = np.sqrt(np.maximum(0, result[..., :2]))
        return np.moveaxis(result, -1, 0)

    return evaluate


class Cage:
    def __init__(self, name, lod):
        if lod not in (0, 1, 2):
            raise ValueError("LOD must be 0, 1 or 2")
        self.name, self.lod = name, lod
        self.form = CAST[name]
        self.profile = _profile(self.form.profile)
        self.points, self.parts = [], []
        self.faces, self.uv = [], []
        self.pivots = {}
        self.features = {}
        self._starts = []
        self._body()
        for sign, side, full in ((-1, "L", "Left"), (1, "R", "Right")):
            if self.form.arm:
                self._arm(sign, side, full)
            if self.form.leg:
                self._leg(sign, side, full)
            if self.form.ear:
                self._ear(sign, side)
        if self.form.tail:
            self._tail()
        if name == "cat_snow":
            self._flower()
        if name == "naiwa_dapper":
            self._hair()
        self._finish()

    def _vertex(self, point, part):
        index = len(self.points)
        self.points.append(point)
        self.parts.append(part)
        return index

    def _face(self, ids, uv, cell):
        x0, y0, x1, y1 = CELLS[cell]
        self.faces.append(tuple(ids))
        self.uv.append(tuple(((x0 + 8 + u * (x1 - x0 - 16)) / 1024,
                              (y0 + 8 + v * (y1 - y0 - 16)) / 1024)
                             for u, v in uv))

    def _shell(self, cell, rings, part, *, sections=None, holes=()):
        """Weld the back seam and collapse the first and last rows to poles."""
        self._starts.append(len(self.faces))
        n = len(rings[1])
        m = len(rings) - 1
        rows = []
        for j, ring in enumerate(rings):
            row = []
            for i, p in enumerate(ring):
                if any(x0 < i < x1 and y0 < j < y1 for x0, x1, y0, y1, _ in holes):
                    row.append(None)
                else:
                    label = part(p) if callable(part) else part
                    row.append(self._vertex(p, label))
            rows.append(row * n if len(row) == 1 else row)

        def coord(i, j):
            if sections is None:
                return i / n, j / m
            return sections[0][i], sections[1][j]

        for j in range(m):
            for i in range(n):
                if any(x0 <= i < x1 and y0 <= j < y1 for x0, x1, y0, y1, _ in holes):
                    continue
                indices = [(i, j), (i, j+1), (i+1, j+1), (i+1, j)]
                uv = [coord(a, b) for a, b in indices]
                if j == 0 or j == m-1:
                    k = 0 if j == 0 else 1
                    uv[k] = ((uv[0][0] + uv[3][0]) / 2, uv[k][1])
                    del indices[3-k]
                    del uv[3-k]
                self._face([rows[b][a % n] for a, b in indices], uv, cell)

        for x0, x1, y0, y1, name in holes:
            border = ([(x0, y) for y in range(y0, y1)]
                      + [(x, y1) for x in range(x0, x1)]
                      + [(x1, y) for y in range(y1, y0, -1)]
                      + [(x, y0) for x in range(x1, x0, -1)])
            self._feature(name, [rows[y][x] for x, y in border],
                          [coord(x, y) for x, y in border])

    def _body(self):
        f, lod = self.form, self.lod
        # Redistribute meridians towards the eyes and retain an uncut nose bridge.
        ex, ez, radius = f.eyes
        mz, _, opening, rise = f.smile
        w = self.profile(ez)[0]
        a = asin((ex - 1.38*radius) / w)
        b = asin(min(.94, (ex + 1.38*radius) / w))
        inner = (2, 2, 1)[lod]
        side = (6, 4, 2)[lod]
        simple = not f.arm
        q = ((20, 15, 9) if simple else (14, 10, 5))[lod]
        half = np.r_[np.linspace(0, a, inner+1), np.linspace(a, b, side+1)[1:],
                     np.linspace(b, pi/2, q-inner-side+1)[1:],
                     np.linspace(pi/2, pi, q+1)[1:]]
        angles = np.r_[-half[:0:-1], half]
        bottom, top = f.profile[0][0], f.profile[-1][0]
        eb, et = ez - radius*1.31, ez + radius*1.33
        mb = mz - max(.036, opening*1.48)
        mt = min(eb, mz + max(.032, opening + rise + .006))
        # Keep support courses around the neck, even at LOD2.
        n = ((31, 21, 12) if simple else (23, 15, 8))[lod]
        heights = list(bottom + (mb-bottom)*(1 - np.cos(np.linspace(0, pi/2, n+1))))
        for z in (f.neck-.016, f.neck, f.neck+.016):
            if bottom < z < mb and min(abs(z-h) for h in heights) > (.008, .014, .035)[lod]:
                heights.append(z)
        heights.sort()
        mouth0 = len(heights)-1
        # Anchor the outer lip corners on the centreline of the aperture.
        below = (2, 2, 1)[lod]
        heights.extend(np.linspace(mb, mz, below+1)[1:])
        heights.extend(np.linspace(mz, mt, (3, 2, 2)[lod])[1:])
        mouth1 = len(heights)-1
        if eb > mt + .003:
            heights.append(eb)
        eye0 = len(heights)-1
        heights.extend(np.linspace(eb, et, side+1)[1:])
        eye1 = len(heights)-1
        heights.extend(et + (top-et)*np.sin(np.linspace(0, pi/2, (12, 8, 5)[lod])[1:]))
        heights[0], heights[-1] = bottom, top
        rings = []
        for z, (rx, ry, cy) in zip(heights, self.profile(heights).T):
            ring = [(rx*sin(a), cy+ry*cos(a), z) for a in angles[:-1]]
            rings.append(ring[:1] if z in (top, bottom) else ring)
        mid, edge = 2*q, inner+side
        lip = min(edge, max(2, int(np.searchsorted(half, asin(1.32*f.smile[1]/self.profile(mz)[0])))))
        holes = [(mid-edge, mid-inner, eye0, eye1, "EyeL"),
                 (mid+inner, mid+edge, eye0, eye1, "EyeR"),
                 (mid-lip, mid+lip, mouth0, mouth1, "Mouth")]
        self._shell("Body", rings, lambda p: "Head" if p[2] > f.neck else "Body",
                    sections=(angles/tau + .5, (np.asarray(heights)-bottom)/(top-bottom)),
                    holes=holes)
        self._smile()
        self.pivots["Socket_HeadTop"] = (0, 0, 1 if self.name == "naiwa_dapper" else top)
        _, depth, y = self.profile(ez)
        self.pivots["Socket_Face"] = (0, y+depth+.008, ez)
        self.pivots["Socket_Neck"] = (0, .035, f.neck)
        _, depth, y = self.profile(f.neck-.1)
        self.pivots["Socket_Back"] = (0, y-depth-.003, f.neck-.1)

    def _smile(self):
        # Bend skin and lips together after unwrapping. The falloff reaches
        # past the corners of the mouth rather than pinching the last loop.
        z0, width, _, rise = self.form.smile
        pts = np.array(self.points)
        x, y, z = pts.T
        u = np.abs(x)/width
        lip = rise * .5 * (1 - np.cos(pi*np.minimum(1, u)))
        if self.form.ear == "point":
            lip += .0075*np.exp(-(u/.44)**2)
        falloff = np.exp(-((z-z0)/.046)**2 - (u/1.88)**6)
        ex, ez, eye_radius = self.form.eyes
        eyelid = np.hypot(np.abs(x)-ex, z-ez)
        falloff *= np.clip((eyelid-eye_radius)/.032, 0, 1)
        pts[:, 2] += lip * falloff * (y > 0)
        self.points = list(pts)

    def _feature(self, name, outer, coords):
        """Bridge a rectangle on the face to concentric rings, sharing the rim."""
        f = self.form
        eye = name != "Mouth"
        if eye:
            cx, cz, width = f.eyes
            if name == "EyeL":
                cx = -cx
            height = width
        else:
            cz, width, height, _ = f.smile
            cx = 0
        rect = np.array(coords)
        border = np.array([self.points[k] for k in outer])
        # Trace rays in the feature plane so the corners meet the ellipse
        # without folding the long, narrow quads around a smile.
        guide = height if eye else max(.023, height)
        phi = np.arctan2((border[:, 0] - cx)/width, (border[:, 2] - cz)/guide)
        u, v = np.sin(phi), np.cos(phi)
        bottom, top = f.profile[0][0], f.profile[-1][0]
        self.features[name] = []
        support = 3 if self.lod == 0 else 2
        inner = ((.96, .83, .71, .55, .31), (.91, .7, .45), (.72,))[self.lod]
        for step, r in enumerate([1.] * support + list(inner) + [0.]):
            t = min(1., (step+1)/support)
            x = cx + u*width*r
            z = cz + v*height*r
            rx, ry, cy = self.profile(z)
            angle = np.arcsin(np.clip(x / rx, -.99, .99))
            angle = (rect[:, 0]-.5)*tau*(1-t) + angle*t
            z = border[:, 2]*(1-t) + z*t
            rx, ry, cy = self.profile(z)
            relief = (.016 if eye else -.007)*(1 - r*r)
            if t < 1:
                relief = sin(t*pi)*(.002 if eye else .0009)
            points = np.column_stack((rx*np.sin(angle), cy+ry*np.cos(angle)+relief, z))
            if step == support:
                coords = np.column_stack((.5+.5*u, .5+.5*v))
            if step < support:
                tex = np.column_stack((angle/tau+.5, (z-bottom)/(top-bottom)))
            else:
                tex = np.column_stack((.5+.5*r*u, .5+.5*r*v))
            ring = []
            for j, pos in enumerate(points[:1] if r == 0 else points):
                k = self._vertex(pos, "Head")
                ring.append(k)
                self.features[name].append((k, float(u[j]*r), float(v[j]*r), t))
            for i, a in enumerate(outer):
                j = (i+1) % len(outer)
                ids, uv = [a, outer[j]], [coords[i], coords[j]]
                if r:
                    ids.extend((ring[j], ring[i]))
                    uv.extend((tex[j], tex[i]))
                else:
                    ids.append(ring[0])
                    uv.append(tex[0])
                self._face(ids, uv, "Body" if step < support else name)
            outer, coords = ring, tex

    def _arm(self, sign, suffix, prefix):
        sx, sz, px, py, pz, rad = self.form.arm
        start = np.array([sign*sx, 0., sz])
        hand = np.array([sign*px, py, pz])
        direction = _unit(hand-start)
        along = np.cross(direction, (0, 1, 0))
        across = _unit(along)
        front = np.cross(across, direction)
        palm = hand - .025*direction
        elbow = start*.48 + palm*.52
        self.pivots.update({prefix+"UpperArm": start, prefix+"LowerArm": elbow,
                            prefix+"Hand": palm, "Socket_Hand"+suffix: hand})
        # Shoulder cap, biceps, three elbow supports, wrist cuff and shaped mitt.
        rows = [(-.222, 0), (-.183, .58), (-.115, .87), (0., 1.), (.135, 1.08),
                (.26, 1.06), (.36, 1.), (.412, .971), (.474, .956), (.54, .957),
                (.602, .957), (.702, .947), (.776, .914), (.849, .876),
                (.914, .863), (1., .882), (1.07, .82), (1.138, .66),
                (1.186, .43), (1.218, .215), (1.229, 0)]
        count = (24, 16, 8)[self.lod]
        rows = self._sample(rows, [0, 2, 3, 5, 7, 8, 9, 11, 13, 15, 17, 18, 20],
                            [0, 3, 6, 8, 10, 13, 16, 20])
        rings = []
        for t, r in rows:
            center = start + (hand-start)*t
            center[1] -= .017 * sin(pi * max(0, min(1, t)))
            ring = []
            for a in np.arange(count) * tau/count:
                spread = max(0, min(1, (t-.84)*4.8))
                # A thumb ridge on the inside and three shallow finger valleys.
                thumb = max(0, -sign*sin(a))**5 * max(0, cos(a)) * 1.09
                volume = 1 + spread*(thumb + .058*cos(4*a))
                point = center + (across*sin(a)*volume + front*cos(a))*r*rad
                notch = max(0., cos(3*pi*cos(a)))**3
                point -= direction * (rad * .233 * notch * spread * r)
                ring.append(point)
            rings.append(ring if r else [center])
        self._shell("Arm"+suffix, rings, "Arm"+suffix)

    def _sample(self, rows, medium, far):
        return rows if self.lod == 0 else [rows[i] for i in (medium if self.lod == 1 else far)]

    def _leg(self, sign, suffix, prefix):
        offset, hip, r = self.form.leg
        x = sign*offset
        self.pivots[prefix+"UpperLeg"] = (x, .042, hip*.85)
        self.pivots[prefix+"LowerLeg"] = (x, .012, hip*.581)
        self.pivots[prefix+"Foot"] = (x, 0, hip*.218)
        # Flat sole and rounded toe, ankle, knee and hip rings.
        toe = .18 if self.name in ("naiwa_naidou", "naiwa_youth") else .6
        rows = [(0, 0, .5), (0, .59, .56), (.023, .88, .57), (.064, .984, .61),
                (.143, 1, .66), (.218, .958, .58), (.292, .897, .32),
                (.343, .874, .102), (.432, .914, .02), (.51, .951, 0), (.581, .97, 0),
                (.646, .992, 0), (.708, 1.024, 0), (.824, 1.071, 0), (.966, 1.1, 0),
                (1.124, 1.065, 0), (1.27, .933, 0), (1.392, .67, 0),
                (1.455, .37, 0), (1.485, 0, 0)]
        rows = self._sample(rows, [0, 2, 3, 5, 7, 9, 10, 11, 13, 14, 16, 18, 19],
                            [0, 2, 4, 7, 10, 13, 15, 19])
        count = (20, 14, 8)[self.lod]
        rings = []
        for t, scale, advance in rows:
            front = r * advance * toe
            ring = []
            for a in np.arange(count)*tau/count - pi:
                extent = r * scale
                paw = max(0, cos(a))**3 * .22*cos(10*a) if self.form.ear == "point" else 0.
                y = front + (extent + front*scale)*cos(a) + front*paw
                ring.append((x + extent*sin(a), y, t*hip))
            rings.append(ring if scale else ring[:1])
        self._shell("Leg"+suffix, rings, "Leg"+suffix)

    def _ear(self, sign, suffix):
        mouse = self.form.ear == "round"
        # Trace from the back pole over the pinna to the recessed inner bowl.
        rows = [(-1, 0), (-.9, .47), (-.65, .79), (-.32, .955), (0, 1),
                (.36, .98), (.6, .897), (.677, .802), (.59, .707), (.348, .61),
                (.13, .46), (.018, .22), (0, 0)]
        rows = self._sample(rows, [0, 2, 4, 6, 7, 8, 9, 11, 12], [0, 2, 4, 7, 9, 12])
        count = (20, 14, 8)[self.lod]
        rings = []
        for d, r in rows:
            ring = []
            for a in np.arange(count)*tau/count - pi:
                u, v = sin(a)*r, cos(a)*r
                if mouse:
                    p = (.268 + u*.153, .007 + .121*d - u*.047, .84 + .16*v)
                else:
                    taper = 1 - .51*v
                    p = (.18 + .091*u*taper + .053*v, .012 + .074*d - .027*u,
                         .872 + .128*v)
                ring.append((p[0]*sign, *p[1:]))
            rings.append(ring if r else ring[:1])
        self.pivots["Ear"+suffix] = (sign*(.192 if mouse else .16), .0, .819)
        self._shell("Ear"+suffix, rings, "Ear"+suffix)

    def _tail(self):
        path = np.array(self.form.tail)
        self.pivots["Tail"] = path[0]
        self.pivots["TailTip"] = path[1]
        count = (14, 10, 6)[self.lod]
        radius = .019 if self.form.ear == "round" else .05
        # Interpolating Hermite curve with a parallel-transported section.
        steps = (23, 15, 9)[self.lod]
        s = np.linspace(0, len(path)-1, steps)
        tangent = np.gradient(path, axis=0)
        centers = []
        for param in s:
            i = min(int(param), len(path)-2)
            t = param-i
            centers.append((1-t)**2 * ((1+2*t)*path[i] + t*tangent[i])
                           + t*t * ((3-2*t)*path[i+1] - (1-t)*tangent[i+1]))
        normal = np.array([0., 0., 1.])
        cap = .012 if self.form.ear == "round" else .035
        rings = [[centers[0] - cap*_unit(tangent[0])]]
        for i, (center, delta) in enumerate(zip(centers, np.gradient(centers, axis=0))):
            axis = _unit(delta)
            side = _unit(np.cross(axis, normal))
            normal = np.cross(side, axis)
            r = radius * (.89 if i in (0, steps-1) else 1)
            if self.form.ear == "round":
                r *= 1 - .32*i/steps
            rings.append([center + r*(side*sin(a) + normal*cos(a))
                          for a in np.arange(count)*tau/count])
        axis = _unit(tangent[-1])
        for alpha in (.78, 1.22):
            c = centers[-1] + r*sin(alpha)*axis
            rings.append([c + r*cos(alpha)*(side*sin(a)+normal*cos(a))
                          for a in np.arange(count)*tau/count])
        rings.append([centers[-1] + r*axis])
        self._shell("Tail", rings, "Tail")

    def _flower(self):
        rows = [(-.018, 0), (-.012, .7), (0, .96), (.017, 1), (.027, .83),
                (.021, .64), (.035, .574), (.027, .32), (.036, .234), (.04, 0)]
        rows = self._sample(rows, [0, 2, 3, 5, 6, 7, 9], [0, 3, 6, 9])
        count = (30, 20, 10)[self.lod]
        rings = []
        for d, scale in rows:
            ring = []
            for a in np.arange(count)*tau/count:
                t = .077 * scale * (1 + .135*cos(5*a + 32*d))
                ring.append((.217 + t*sin(a) + d*.66, .132 - t*sin(a)*.64 + d*.77,
                             .854 + t*cos(a)))
            rings.append(ring if scale else ring[:1])
        self._shell("Flower", rings, "Head")

    def _hair(self):
        count, steps = ((52, 15), (34, 10), (18, 5))[self.lod]
        rings = [[(0., 0., .779)]]
        for t in np.linspace(0, 1, steps, endpoint=False):
            ring = []
            for a in np.arange(count)*tau/count - pi:
                forehead = min(1., max(0., (cos(a)-.24)/.43))
                hairline = .657 + .19*forehead - .03*max(0, -cos(a))
                hairline += (.008*sin(3*a) - .019*max(0, cos(a-.42))**45)*forehead
                top = sin(t*pi/2)
                z = hairline + (1-hairline)*top
                ridge = cos(17*a + 8*t*cos(a-.16))
                radius = sqrt(1 - (max(0., z-.765)/.235)**2)
                swept = max(0, (z-.855)/.145)
                parting = max(0, cos(a-.49))**58
                width = (.211 + .054*sin(t*pi) + .007*ridge - .016*parting)*radius
                ring.append((width*sin(a) - .05*swept*swept,
                             width*cos(a) + .042*max(0, cos(a))*radius + .012, z))
            rings.append(ring)
        rings.append([(-.05, 0, 1.)])
        self._shell("Hair", rings, "Head")

    def _finish(self):
        pts = np.asarray(self.points, dtype=float)
        bottom, top = min(pts[:, 2]), max(pts[:, 2])
        if abs(bottom) > 1e-7 or abs(top - 1.) > 1e-7:
            raise ValueError(f"{self.name} outside standing bounds: {bottom}..{top}")
        self.points = pts
        # Closed articulated pieces may have opposite winding after reflection.
        bounds = self._starts + [len(self.faces)]
        for begin, end in itertools.pairwise(bounds):
            tris = [(f[0], f[k-1], f[k]) for f in self.faces[begin:end] for k in range(2, len(f))]
            a, b, c = pts[np.asarray(tris)].transpose(1, 0, 2)
            if np.sum(a*np.cross(b, c)) < 0:
                for i in range(begin, end):
                    self.faces[i] = self.faces[i][::-1]
                    self.uv[i] = self.uv[i][::-1]

    @property
    def triangles(self):
        return sum(len(face)-2 for face in self.faces)
