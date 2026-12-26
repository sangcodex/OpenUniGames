"""One padded sRGB atlas per cage. Paint in the same coordinates as the rings."""
from math import tau

import numpy as np
from cast_topology import CELLS


def _rgb(code):
    return np.array(tuple(bytes.fromhex(code)), dtype=np.float32) / 255


def _ramp(a, b, x):
    t = np.clip((x-a)/(b-a), 0, 1)
    return t*t*(3 - 2*t)


def _paint(cage, cell, u, v):
    f, name = cage.form, cage.name
    cat = f.ear == "point"
    base = _rgb(f.skin)
    rgb = np.zeros((*np.broadcast_shapes(u.shape, v.shape), 3), np.float32) + base

    def ink(color, amount):
        rgb[:] += ((_rgb(color) if isinstance(color, str) else color) - rgb) * amount[..., None]

    def oval(x, y, w, h, feather=.08):
        return _ramp(1+feather, 1-feather, np.hypot(x/w, y/h))

    if cell == "Body":
        angle = tau*(u-.5)
        z = f.profile[0][0] + v*(f.profile[-1][0]-f.profile[0][0])
        x = cage.profile(z[:, 0])[0][:, None]*np.sin(angle)
        front = _ramp(.15, .37, np.cos(angle))
        # Keep the back seam colour constant across the last few texels.
        ink(base*[.93, .86, .78], .25*(1-np.cos(angle)))
        if f.belly:
            ink(f.belly, oval(x, z-(.315 if cat else .355),
                              .181 if cat else .192, .183 if cat else .19, .014)*front)
        if cat and name != "cat_inkwell":
            if name == "cat_teal":
                ink("A0E4D3", oval(x, z-.678, .263, .131, .49)*front)
            else:
                bib = .742 + .082*np.exp(-(x/.062)**2) - .21*np.abs(x)
                ink(f.belly, _ramp(.008, -.008, z-bib)*front*_ramp(.51, .555, z))
        if name in ("cat_orange", "matcha_cat", "cat_teal"):
            accent = {"cat_orange": "D4591F", "matcha_cat": "558451", "cat_teal": "399C9C"}[name]
            for i in (-1, 0, 1):
                stripe = oval(x-.082*i-(z-.906)*i*.27, z-.923, .027, .087-.023*abs(i))
                ink(accent, stripe*front)
            if name == "cat_orange":
                for delta in (-.036, .025):
                    ink(accent, oval(np.abs(angle)-1.07, z-.69-delta+.042*(np.abs(angle)-1),
                                     .56, .025, .08))
        if name == "cat_inkwell":
            moon = oval(x, z-.856, .047, .047)
            cut = oval(x+.017, z-.87, .041, .041)
            ink("FFCE6B", moon*(1-cut)*front)
        ex, ez, radius = f.eyes
        warm = "FFACC0" if name == "cat_snow" else "F0786D"
        ink(warm, oval(np.abs(x)-ex*1.43, z-ez+radius, .053, .029, .65)*front
            * (.72 if name == "matcha_cat" else .28))
        if cat:
            mz = f.smile[0]
            # Nose and whiskers wrap around the cheeks instead of floating on cards.
            ink("674042" if name != "cat_inkwell" else "FFF4D3",
                oval(x, z-mz-.024, .0027, .015)*front)
            tip = (z-mz-.044)/.015
            nose = _ramp(1.08, .94, np.hypot(x/.027, tip) - .19*tip)
            ink("B1555A", nose*front)
            ink("FF9994", nose*front*_ramp(-.8, .9, tip))
            for i in (-1, 0, 1):
                h = z-ez+.051-i*(.022+.058*(np.abs(angle)-.78))
                mark = oval(np.abs(angle)-.92, h, .246, .0048, .16)
                ink("FFE7C9" if name == "cat_inkwell" else "5E4441", mark*.83)
        if name == "naiwa_naidou":
            ink("FFBE49", oval(x, z-.46, .26, .195, .94)*.35*front)
    elif cell.startswith("Eye"):
        x, y = u*2-1, v*2-1
        # A shared catchlight direction across both irises, not a mirrored pair.
        iris = {"cat_orange": "7F4125", "cat_snow": "713846", "cat_teal": "245970",
                "cat_inkwell": "E5AB46", "matcha_cat": "923E37",
                "naiwa_youth": "B59E64", "naiwa_naishu": "8A6F39"}.get(name, "6F983C")
        size = .96 if cat or name in ("naiwa_naidan", "naiwa_dapper", "naiwa_naidou") else .72
        r = np.hypot(x, y)
        rgb[:] = _rgb("FFF4DA")
        ink("543630", _ramp(.898, .98, r))
        ink("392E23", _ramp(size+.022, size-.035, r))
        ink(_rgb(iris)*(.68+.65*_ramp(.65, -.69, y))[..., None], _ramp(size-.03, size-.085, r))
        pupil = .71 if name != "naiwa_youth" else .87
        ink("241C23", _ramp(size*pupil+.025, size*pupil-.028, r))
        ink("FFFEF7", oval(x-.246, y-.319, .176, .183))
        ink("FFF7D7", oval(x+.267, y+.289, .071, .074)*.85)
    elif cell == "Mouth":
        rgb[:] = _rgb("532D2C") if name != "cat_inkwell" else _rgb("FFF0CE")
        ink("F57678", oval(u-.49, v+.026, .365, .433, .09)*.93)
    elif cell.startswith("Arm"):
        if name in ("naiwa_classic", "naiwa_naifen"):
            ink("422320" if name == "naiwa_classic" else "FFC8CE", _ramp(.594, .82, v))
        if cat:
            ink("FFEDDB", _ramp(.587, .764, v))
            if name == "cat_snow":
                ink("EF9BAE", oval(u-.49, v-.874, .125, .085))
                for i in (-1, 0, 1):
                    ink("F99FB0", oval(u-.5-i*.115, v-.765, .044, .032))
    elif cell.startswith("Leg"):
        if cat:
            ink("FCEEDD" if name != "cat_snow" else "FFD0CB", _ramp(.37, .26, v))
        ink(base*.77, _ramp(.142, .062, v))
    elif cell.startswith("Ear"):
        ink("F59A96" if cat else "E59042", _ramp(.54, .705, v))
        ink("8A3625", _ramp(.738, 1, v)*.4)
    elif cell == "Tail":
        if name == "cat_orange":
            ink("DE5E1E", _ramp(-.12, .12, np.sin(v*32)))
        if name in ("cat_teal", "matcha_cat"):
            ink(base*.665, _ramp(.34, .9, v))
    elif cell == "Flower":
        rgb[:] = _rgb("C92345")
        ink("FF6476", .46+.4*np.cos(5*u*tau+v*7))
        ink("FFBE3F", _ramp(.816, .874, v))
    elif cell == "Hair":
        rgb[:] = _rgb("382328")
        ink("82503D", (.4+.29*np.cos(17*(u-.5)*tau + v*8*np.cos((u-.5)*tau-.16)))*.65)
    return np.clip(rgb, 0, 1)


def surface_regions(name):
    """Material overrides for the linear surface mask, in 1K reference pixels."""
    coat = "fur" if name.startswith("cat_") or name == "matcha_cat" else "vinyl"
    regions = []
    for cell, rect in CELLS.items():
        if (cell == "Hair") != (name == "naiwa_dapper") and rect[1] >= 736:
            continue
        if cell == "Flower" and name != "cat_snow":
            continue
        profile = {"Mouth": "mouth", "Hair": "hair", "Flower": "cloth"}.get(cell, coat)
        if cell.startswith("Eye"):
            profile = "eye"
        elif cell.startswith("Ear"):
            profile = "skin"
        regions.append([profile, *rect])
        if cell.startswith("Leg"):
            x0, y0, x1, _ = rect
            regions.append(["sole", x0, y0, x1, y0+26])
    return {"size": 1024, "regions": regions}


def atlas(cage):
    """Blender image coordinates, from bottom left. Clamp into every bleed skirt."""
    scale = 2**cage.lod
    size = 1024//scale
    pixels = np.ones((size, size, 4), dtype=np.float32)
    pixels[:, :, :3] = _rgb(cage.form.skin)
    for cell, (x0, y0, x1, y1) in CELLS.items():
        if (cell == "Hair") != (cage.name == "naiwa_dapper") and y0 >= 736:
            continue
        if cell.startswith(("Arm", "Leg", "Ear", "Tail")) and cell not in cage.parts:
            continue
        if cell == "Flower" and cage.name != "cat_snow":
            continue
        u = ((np.arange(x0, x1, scale) + scale*.5 - x0 - 8)/(x1-x0-16)).clip(0, 1)
        v = ((np.arange(y0, y1, scale) + scale*.5 - y0 - 8)/(y1-y0-16)).clip(0, 1)
        pixels[y0//scale:y1//scale, x0//scale:x1//scale, :3] = _paint(cage, cell, u[None, :], v[:, None])
    return pixels
