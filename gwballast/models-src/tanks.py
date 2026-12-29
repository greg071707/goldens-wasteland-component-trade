# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""The seven tanks. Every function draws one hull slice into k.m (a Kit) in a box with edge 1. See ../MODELS.md."""
import math

import numpy as np

import meshkit as K
from meshkit import _n, HULL, HULL2, DARK, VDARK, SDARK, YELLOW, STEEL, CHROME, BLACK, BRONZE, PI
from shapes import (RUBBER, WHITE, X, Y, Z, V, arc, tidy, mirror, Line, skin, inset, ring, face, bulkhead, rep, vent_valve)

WOOD = SDARK


def bez(p0, p1, p2, p3, n):
    out = []
    for i in range(n + 1):
        t = i / n
        a, b, c, d = (1 - t) ** 3, 3 * t * (1 - t) ** 2, 3 * t * t * (1 - t), t ** 3
        out.append((a * p0[0] + b * p1[0] + c * p2[0] + d * p3[0], a * p0[1] + b * p1[1] + c * p2[1] + d * p3[1]))
    return out


def on(cx, cy, r, a):
    return cx + r * math.cos(math.radians(a)), cy + r * math.sin(math.radians(a))


def smooth(k, full, mid, far):
    return (full, mid, far)[K.DETAIL]


def both(k, line, x, y):
    """Positions on the outline near (x, y) on the right and (-x, y) on the left."""
    return line.near(x, y), line.near(-x, y)


def end_hull(k, z, c, r, rin=None, webs=(), out=None, mat=HULL2):
    """Pressure hull end on the end plates (both ends): ring, dished door plate, web plates out to the outer hull."""
    m = k.m
    for w in (-1, 1):
        o = V(c[0], c[1], w * z)
        a = Z * w
        m.cylz(DARK, DARK, o, a, r, 0.008, k.sg(r, 12))
        m.cylz(mat, mat, o + a * 0.008, a, r * 0.93, 0.010, k.sg(r, 12), r * 0.88)
        if k.far:
            continue
        for ang in webs:                                                    # web plates with lightening holes
            d = V(math.cos(math.radians(ang)), math.sin(math.radians(ang)), 0)
            L = out(ang) if callable(out) else out
            m.beamz(DARK, o + d * r * 0.97 + a * 0.005, o + d * L + a * 0.005, 0.014, 0.012, up=(0, 0, 1))
        k.bolts(o + a * 0.008, a, r * 0.965, 12 if k.n == 1 else 24, r * 0.022)
        k.manhole(c[0], c[1], w * (z + 0.018), w, r * 0.42)


def deck(k, x, y0, y1, mat=WOOD, plank=0.03):
    """Planked casing deck, half width x, with gaps between the planks (plates lengthwise)."""
    m = k.m
    m.boxz(VDARK, (-x + 0.003, y0 - 0.004, -0.497), (x - 0.003, y0 + (y1 - y0) * 0.35, 0.497))
    if k.far:
        m.boxz(mat, (-x, y0, -0.5), (x, y1, 0.5))
        return
    n = max(3, int(round(2 * x / (plank if K.DETAIL == 0 else plank * 2.2))))
    w = 2 * x / n
    for i in range(n):
        a = -x + i * w
        m.boxz(mat, (a + w * 0.08, y0, -0.5), (a + w * 0.92, y1, 0.5))


def slots(k, count, frac, s0, s1, lim=0.455):
    """count openings along Z between -lim and lim, each frac of its share long. lim stays clear of the end recess."""
    p = 2 * lim / (count - 1 + frac)
    return [(min(s0, s1), max(s0, s1), -lim + i * p, -lim + (i + frac) * p) for i in range(count)]


def reach(ln, c):
    """Distance from c to just inside the outline, by angle."""
    def f(ang):
        d = V(math.cos(math.radians(ang)), math.sin(math.radians(ang)))
        best = 9.0
        for a, b in zip(ln.q, ln.q[1:]):
            e = b - a
            det = d[0] * -e[1] + e[0] * d[1]
            if abs(det) < 1e-12:
                continue
            w = a - V(*c)
            t = (w[0] * -e[1] + e[0] * w[1]) / det
            u = (d[0] * w[1] - d[1] * w[0]) / det
            if t > 0 and -1e-9 <= u <= 1 + 1e-9:
                best = min(best, t)
        return best - 0.028
    return f


# ------------------------------------------------------------------------------------------------ 0 the standard tank
def standard(k):
    m, n = k.m, k.n
    r = 0.392
    c = (0.0, -0.01)
    nseg = max(12, int(k.sg(r, 16)))
    pts = k.outline = tidy(arc(c[0], c[1], r, -90, 270, nseg))
    ln = Line(pts)
    sl, sr = ln.near(-0.13, -0.38), ln.near(0.13, -0.38)
    holes = []
    if not k.far:
        for s in (sr, sl):
            holes += slots(k, 2 * n, 0.52, s - 0.035, s + 0.035, 0.40)
    skin(m, HULL, ln, -0.47, 0.47, holes, 0.03)
    for h in holes:
        k.grille(ln, h, 4 if n == 1 else 3)
    # bolted ring flanges at both ends and dished ends: two tanks in a row close up flange on flange
    for w in (-1, 1):
        a = Z * w
        o = V(c[0], c[1], 0)
        m.revolve(DARK, [(r - 0.05, w * 0.5), (r + 0.035, w * 0.5), (r + 0.035, w * 0.468), (r - 0.05, w * 0.468)], nseg, o)
        rr = smooth(k, 5, 3, 1)
        for j in range(rr):                                                 # dished head, hollow side out so it stays in the box
            q0, q1 = (r - 0.05) * (1 - j / rr), (r - 0.05) * (1 - (j + 1) / rr)
            zf = lambda q: w * (0.485 - 0.07 * (1 - (q / (r - 0.05)) ** 2))
            for i in range(nseg):
                t0, t1 = 2 * PI * i / nseg, 2 * PI * (i + 1) / nseg
                P = lambda q, t: o + V(math.cos(t) * q, math.sin(t) * q, zf(q))
                with m.sp((P(q0, t0) + P(q1, t1)) / 2 - a * 0.1):
                    m.quad(HULL2, P(q0, t0), P(q0, t1), P(q1, t1), P(q1, t0))
        k.bolts(o - a * (-0.468) - a * 0.0, -a, r + 0.018, 16 if n == 1 else 32, 0.009 * k.k)
        if not k.far:
            k.manhole(c[0], c[1], w * 0.414, w, 0.11)
            for q in range(6):
                t = PI * q / 3
                d = V(math.cos(t), math.sin(t), 0)
                m.beamz(DARK, o + d * 0.13 + Z * w * 0.424, o + d * (r - 0.055) + Z * w * 0.478, 0.014, 0.014, up=(0, 0, 1))
    # hoops
    for z in rep(2 if n == 1 else 5, -0.42, 0.42):
        k.band(DARK, ln, z, 0.03 * k.k + 0.008, 0.013)
    if k.full and not k.tiny:
        for z in rep(1 if n == 1 else 4, -0.2 if n == 1 else -0.34, 0.2 if n == 1 else 0.34):
            k.band(HULL, ln, z + (0.0 if n == 1 else 0.0), 0.012, 0.004)
    # game-style corner cage: carries the tank in its box and gives flat faces to build on
    p = 0.476
    for sx in (-1, 1):
        for sy in (-1, 1):
            m.bevelz(DARK, (sx * p - 0.024, sy * p - 0.024, -0.5), (sx * p + 0.024, sy * p + 0.024, 0.5), 0.008)
            for z in ((-0.47, 0.47) if n == 1 else (-0.47, -0.16, 0.16, 0.47)):
                d = _n(V(sx, sy, 0))
                q = V(c[0], c[1], z) + d * (r - 0.005)
                m.beamz(DARK, V(sx * (p - 0.01), sy * (p - 0.01), z), q, 0.03 if n == 1 else 0.022, 0.05 if n == 1 else 0.035, up=(0, 0, 1))
    for w in (-1, 1):
        z = w * 0.476
        for s in (-1, 1):
            m.bevelz(DARK, (-0.456, s * p - 0.024, z - 0.022), (0.456, s * p + 0.024, z + 0.022), 0.008)
            m.bevelz(DARK, (s * p - 0.024, -0.456, z - 0.022), (s * p + 0.024, 0.456, z + 0.022), 0.008)
    k.foot("x+", 0.13, 0.115)
    k.foot("x-", 0.13, 0.115)
    k.foot("y-", 0.11, 0.108)
    k.foot("y+", 0.09, 0.125, w=0.0)
    # two main vents on top with their air pipe, blow bottles in the upper corners, level gauge on both sides
    vz = (-0.3, 0.3) if n == 1 else (-0.36, -0.22, 0.22, 0.36)
    for z in vz:
        vent_valve(k, V(0, c[1] + r - 0.006, z), 0.052 if n == 1 else 0.036)
    for sx in (-1, 1):
        x, y, rb = sx * 0.37, 0.365, 0.062
        nb = 1 if n == 1 else 2
        for i in range(nb):
            L = 0.84 / nb
            k.bottle(-0.42 + i * L + 0.004, -0.42 + (i + 1) * L - 0.05, x, y, rb, mat=YELLOW if n == 0 else HULL2, bands=2, valve=1)
        if not k.far:
            k.pipe(STEEL, [V(x, y, 0.4), V(x, 0.45, 0.4), V(0.0 + sx * 0.03, 0.45, 0.4)], 0.009 if n == 1 else 0.007)
            xg = sx * 0.445                                                  # level gauge: brass cocks, white scale, dark tube
            for y0 in (-0.2, 0.2):
                q = math.sqrt(r * r - (y0 - c[1]) ** 2)
                k.pipe(BRONZE, [V(sx * (q - 0.01), y0, 0.27), V(xg, y0, 0.27)], 0.011)
                m.cylz(BRONZE, BRONZE, V(xg, y0 - 0.018, 0.27), Y, 0.017, 0.036, 8)
            k.rod(CHROME, V(xg, -0.2, 0.27), V(xg, 0.2, 0.27), 0.009, CHROME)
            m.boxz(WHITE, (xg - 0.004 + sx * 0.0, -0.17, 0.288), (xg + 0.004, 0.17, 0.318))
            if k.full:
                for i in range(9):
                    m.boxz(BLACK, (xg - 0.0055, -0.16 + i * 0.04 - 0.003, 0.289), (xg + 0.0055, -0.16 + i * 0.04 + 0.003, 0.303 if i % 2 else 0.316))
            k.wheel(V(sx * (r - 0.012), -0.02, -0.27), V(sx, 0, 0), 0.05 if n == 1 else 0.04)
            m.cylz(DARK, DARK, V(sx * (r - 0.03), -0.02, -0.27), V(sx, 0, 0), 0.03, 0.034, 10)
    k.lamp(V(0.13, 0.4, 0.0) * 0.97 + V(0, -0.02, 0), V(0.32, 1, 0), 0.02)
    k.lamp(V(-0.13, 0.4, 0.0) * 0.97 + V(0, -0.02, 0), V(-0.32, 1, 0), 0.02)


# ------------------------------------------------------------------------------------------------ 1 Germany, Type VII
def germany(k):
    m, n = k.m, k.n
    c, r = (0.0, -0.03), 0.30
    ns = smooth(k, 16, 9, 5)
    P0, P1 = on(*c, r, -57), on(*c, r, 47)
    bulge = bez(P0, (0.33, -0.36), (0.485, -0.30), (0.484, -0.09), ns)[:-1] + bez((0.484, -0.09), (0.483, 0.09), (0.35, 0.19), P1, ns)
    ck = 0.085
    a0 = -math.degrees(math.acos(ck / r))
    a1 = math.degrees(math.acos(0.135 / r))
    right = [(0, -0.5), (ck, -0.5), (ck, c[1] + r * math.sin(math.radians(a0)))] + arc(*c, r, a0, -57, smooth(k, 3, 2, 1)) + bulge + \
        arc(*c, r, 47, a1, smooth(k, 3, 2, 1)) + [(0.155, 0.43), (0.145, 0.45), (0, 0.45)]
    pts = k.outline = mirror(right)
    ln = Line(pts)
    holes = []
    if not k.far:
        for sx in (1, -1):
            a, b = ln.near(sx * 0.146, 0.335), ln.near(sx * 0.152, 0.40)     # free-flooding slots of the casing
            holes += slots(k, 5 if n == 1 else 13, 0.62, a, b)
            a, b = ln.near(sx * 0.27, -0.325), ln.near(sx * 0.335, -0.30)    # flood openings under the saddle tanks
            holes += slots(k, 2 if n == 1 else 6, 0.55, a, b)
    skin(m, HULL, ln, -0.5, 0.5, holes, 0.022)
    for h in holes:
        if abs((h[1] - h[0])) > 0.066 or ln.at(h[0])[0][1] < -0.2:
            k.grille(ln, h, 5 if n == 1 else 3, 0.0035)
    zb = bulkhead(m, DARK, HULL2, pts, 0.016, 0.0375)
    end_hull(k, zb, c, r - 0.012, webs=(-35, -12, 12, 32, 148, 168, 192, 215), out=reach(ln, c))
    deck(k, 0.145, 0.45, 0.5)
    # saddle tank frames, riveted joint of the saddle on the pressure hull, weld seams
    fr = rep(2 if n == 1 else 6)
    for sx in (1, -1):
        a, b = sorted((ln.near(*(np.array(P0) * (sx, 1))), ln.near(*(np.array(P1) * (sx, 1)))))
        if not k.far:
            for z in fr:
                k.band(HULL, ln, z, 0.022 * k.k, 0.005, a + 0.004, b - 0.004)
        rows = [0.018, 0.034] if n == 1 else [0.014, 0.026]
        for s in rows:
            for e in (a + s, b - s):
                k.rivets(ln, [e], rep(18 if n == 1 else 32), 0.0062 * k.k)
        for z in fr:                                                        # rivets along the frames
            for dz in (-0.022 * k.k, 0.022 * k.k):
                k.rivets(ln, np.linspace(a + 0.05, b - 0.05, 18 if n == 1 else 22), [z + dz], 0.0055 * k.k)
        # vents on top of the saddle with a quick-opening lever, joined by the linkage rod
        s = ln.near(sx * 0.345, 0.155)
        p, nn, _ = ln.at(s)
        vz = (-0.25, 0.25) if n == 1 else (-0.38, -0.13, 0.13, 0.38)
        for z in vz:
            q = p + Z * z
            rv = 0.05 if n == 1 else 0.034
            k.flange(q - nn * 0.004, nn, rv, 0.014, DARK, 8)
            m.cylz(BRONZE, BRONZE, q + nn * 0.01, nn, rv * 0.68, 0.014, k.sg(rv, 8), rv * 0.5)
            if not k.far:
                m.beamz(STEEL, q + nn * 0.026, q + nn * 0.026 - Z * rv * 1.5, 0.010, 0.012)
                k.rod(STEEL, q + nn * 0.015 - Z * rv * 1.45, q + nn * 0.038 - Z * rv * 1.45, 0.008, STEEL)
        if not k.far:
            k.rod(STEEL, p + nn * 0.034 + Z * -0.47, p + nn * 0.034 + Z * 0.47, 0.005, STEEL)
        # high pressure air bottles beside the casing, with the blow pipe into the saddle tank
        x, y, rb = sx * 0.21, 0.262, 0.046
        nb = 1 if n == 1 else 3
        for i in range(nb):
            L = 0.98 / nb
            k.bottle(-0.49 + i * L, -0.49 + (i + 1) * L - 0.035, x, y, rb, HULL2, 2)
        if not k.far:
            for z in ([0.0] if n == 1 else [-0.33, 0.0, 0.33]):
                k.pipe(STEEL, [V(x, y + 0.02, z), V(x + sx * 0.055, y + 0.02, z), V(sx * 0.285, 0.18, z)], 0.0085 * (1 if n == 1 else 0.8))
        k.lamp(V(sx * 0.153, 0.42, 0.0), V(sx, 0, 0), 0.013 if n == 1 else 0.009)
    k.foot("x+", 0.07, 0.03, u=-0.08, t=0.014, ribs=False)
    k.foot("x-", 0.07, 0.03, u=-0.08, t=0.014, ribs=False)
    if not k.far:                                                           # ballast keel bolts and deck bollards
        for sx in (-1, 1):
            for z in rep(5 if n == 1 else 14):
                if k.full and not k.tiny:
                    m.cylz(STEEL, STEEL, V(sx * ck, -0.455, z), V(sx, 0, 0), 0.009 * k.k + 0.002, 0.006, 6)


# ------------------------------------------------------------------------------------------------ 2 USA, fleet boat
def usa(k):
    m, n = k.m, k.n
    c, r = (0.0, -0.035), 0.455
    aw = 50.0
    ns = smooth(k, 30, 16, 9)
    p1 = on(*c, r, aw)
    lower = arc(*c, r, -80, aw, ns)
    right = [(0, -0.485), (0.075, -0.485)] + lower
    xw = 0.262
    base = [(xw, p1[1] - 0.004), (xw - 0.006, 0.452), (0, 0.452)]
    pts = k.outline = mirror(right + base)
    ln = Line(pts)
    holes = []
    if not k.far:
        for sx in (1, -1):                                                  # flood ports along the bottom of the tanks
            a, b = ln.near(sx * 0.14, -0.468), ln.near(sx * 0.215, -0.436)
            holes += slots(k, 3 if n == 1 else 8, 0.6, a, b, 0.43)
    skin(m, HULL, ln, -0.5, 0.5, holes, 0.03)
    for h in holes:
        k.grille(ln, h, 5 if n == 1 else 3, 0.0035)
    zb = bulkhead(m, DARK, HULL2, pts, 0.014, 0.06)
    ri = 0.30
    end_hull(k, zb, (0, -0.045), ri, webs=[a for a in range(-150, 211, 30) if not 60 < a < 120], out=reach(ln, (0, -0.045)))
    # superstructure side plates with the half-round limber holes along their lower edge (Electric Boat pattern)
    nh = 5 if n == 1 else 14
    y0, y1 = p1[1] - 0.03, 0.452
    for sx in (-1, 1):
        L = 1.0 / nh
        rh = min(L * 0.36, 0.062)
        na = smooth(k, 8, 4, 0)
        t = 0.014
        x0, x1 = sx * (xw + 0.004), sx * (xw + 0.004 + t)
        yb = p1[1] - 0.002
        if k.far:
            m.boxz(HULL, (min(x0, x1), y0, -0.5), (max(x0, x1), y1, 0.5))
        else:
            for i in range(nh):
                z = -0.5 + L * (i + 0.5)
                cols = [(-L / 2, 0.0), (-rh, 0.0)] + [(-rh * math.cos(PI * j / na), rh * math.sin(PI * j / na)) for j in range(1, na)] + [(rh, 0.0), (L / 2, 0.0)]
                for (za, ha), (zc, hb) in zip(cols, cols[1:]):
                    solid = ha == 0 and hb == 0
                    qa, qb = (y0, y0) if solid else (yb + ha, yb + hb)
                    A = [V(x, y, z + zz) for x in (x0, x1) for y, zz in ((qa, za), (qb, zc), (y1, zc), (y1, za))]
                    with m.sp(np.mean(A, axis=0)):
                        m.quad(HULL, *A[4:])
                        m.quad(DARK, A[0], A[1], A[5], A[4])
                    if not solid:                                           # dark inside of the casing
                        with m.sp(V(x0 - sx * 0.05, (qa + qb) / 2, z + (za + zc) / 2)):
                            m.quad(BLACK, V(x0, y0, z + za), V(x0, y0, z + zc), V(x0, qb, z + zc), V(x0, qa, z + za))
        if not k.far:                                                       # row of small holes where the side meets the deck
            for z in rep(8 if n == 1 else 24):
                m.cylz(BLACK, BLACK, V(x1 - sx * 0.002, 0.415, z), V(sx, 0, 0), 0.012 if n == 1 else 0.0095, 0.004, 8)
            m.beamz(DARK, V(x1 + sx * 0.004, 0.446, -0.5), V(x1 + sx * 0.004, 0.446, 0.5), 0.012, 0.012)
    deck(k, xw + 0.012, 0.452, 0.487, WOOD, 0.036)
    if not k.far:                                                           # steel deck strakes along the edge, cleats
        for sx in (-1, 1):
            m.boxz(DARK, (min(sx * 0.225, sx * 0.275), 0.485, -0.4975), (max(sx * 0.225, sx * 0.275), 0.492, 0.4975))
            for z in ([0.0] if n == 1 else [-0.33, 0.33]):
                for d in (-0.045, 0.045):
                    m.cylz(DARK, DARK, V(sx * 0.16, 0.484, z + d), Y, 0.014 * k.k + 0.004, 0.0155, 8)
    # welded shell: butt welds round the hull, one seam along it
    if k.full:
        a, b = ln.near(0.09, -0.48), ln.near(*p1) - 0.01
        for sx in (1, -1):
            u, v = sorted((ln.near(sx * 0.09, -0.482), ln.near(sx * p1[0], p1[1])))
            for z in rep(2 if n == 1 else 5):
                k.band(HULL, ln, z, 0.010 * k.k + 0.002, 0.0028, u + 0.01, v - 0.01)
            for q in ((0.452, -0.09), (0.36, -0.315)):
                k.seam(HULL, ln, ln.near(sx * q[0], q[1]), -0.498, 0.498, 0.010, 0.003)
    # vent risers up the sides, hydraulic vent valves, blow line along the hull
    for sx in (-1, 1):
        s = ln.near(sx * 0.335, 0.27)
        vz = (-0.27, 0.27) if n == 1 else (-0.4, -0.14, 0.14, 0.4)
        for z in vz:
            p, nn, _ = ln.at(s)
            q = p + Z * z
            rv = 0.05 if n == 1 else 0.033
            k.flange(q - nn * 0.004, nn, rv, 0.016)
            m.cylz(HULL2, HULL2, q + nn * 0.01, nn, rv * 0.66, 0.03, k.sg(rv, 8), rv * 0.5)
            if not k.far:                                                   # hydraulic cylinder of the vent
                d = _n(np.cross(nn, Z)) * sx
                e = q + nn * 0.026
                m.cylz(STEEL, STEEL, e + Z * rv * 0.4, Z, rv * 0.26, rv * 1.7, 10)
                m.cylz(CHROME, CHROME, e, Z, rv * 0.12, rv * 0.6, 8)
        if not k.far:
            p, nn, _ = ln.at(ln.near(sx * 0.40, 0.18))
            k.rod(STEEL, p + nn * 0.012 - Z * 0.5, p + nn * 0.012 + Z * 0.5, 0.009 if n == 1 else 0.007, STEEL)
            for z in rep(3 if n == 1 else 8):
                m.oboxz(DARK, p + nn * 0.008 + Z * z, nn * 0.013, np.cross(nn, Z) * 0.015, Z * 0.008)
        k.lamp(V(sx * (xw + 0.018), 0.375, 0.0), V(sx, 0, 0), 0.014 if n == 1 else 0.009)
    k.foot("x+", 0.08, 0.055, u=-0.035, ribs=True)
    k.foot("x-", 0.08, 0.055, u=-0.035, ribs=True)
    k.foot("y-", 0.07, 0.02, t=0.014, ribs=False)
    m.boxz(DARK, (-0.06, 0.48, -0.09), (0.06, 0.5, 0.09))                    # salvage air connection cover on the deck
    if not k.far:
        m.cylz(BRONZE, BRONZE, V(0, 0.4995, 0), -Y, 0.035, 0.01, 12)


# ------------------------------------------------------------------------------------------------ 3 Britain, T class
def britain(k):
    m, n = k.m, k.n
    c, r = (0.0, 0.0), 0.315
    ns = smooth(k, 12, 7, 4)
    P0, P1 = on(*c, r, -76), on(*c, r, 24)
    tank = [P0] + bez((0.115, -0.375), (0.25, -0.46), (0.40, -0.40), (0.455, -0.24), ns) + bez((0.455, -0.24), (0.50, -0.10), (0.485, 0.06), (0.43, 0.118), ns)[1:] + [P1]
    a1 = math.degrees(math.acos(0.105 / r))
    ck = 0.06
    a0 = -math.degrees(math.acos(ck / r))
    right = [(0, -0.485), (ck, -0.485), (ck, c[1] + r * math.sin(math.radians(a0)))] + tank + arc(*c, r, 24, a1, smooth(k, 8, 5, 3))[1:] + \
        [(0.115, 0.44), (0.105, 0.452), (0, 0.452)]
    pts = k.outline = mirror(right)
    ln = Line(pts)
    holes = []
    if not k.far:
        for sx in (1, -1):
            a, b = ln.near(sx * 0.215, -0.408), ln.near(sx * 0.285, -0.395)
            holes += slots(k, 2 if n == 1 else 5, 0.4, a, b)
    skin(m, HULL, ln, -0.5, 0.5, holes, 0.03)
    zb = bulkhead(m, DARK, HULL2, pts, 0.016, 0.0375)
    end_hull(k, zb, c, r - 0.012, webs=(-60, -40, -20, 0, 180, 200, 220, 240), out=reach(ln, c))
    deck(k, 0.105, 0.452, 0.487, SDARK, 0.05)
    for sx in (1, -1):
        a, b = sorted((ln.near(sx * 0.13, -0.385), ln.near(sx * 0.43, 0.118)))
        # in-and-out plating: every second strake stands proud, double rows of rivets on the laps
        e = np.linspace(a, b, 6)
        for i in (1, 3):
            if not k.far:
                hs = [h for h in holes if h[0] < e[i + 1] and h[1] > e[i]]
                strake(k, ln, e[i], e[i + 1], 0.0085)
        for i, q in enumerate(e[1:-1]):
            sgn = 1 if i % 2 == 0 else -1
            for d in ((0.012, 0.028) if n == 1 else (0.010, 0.021)):
                k.rivets(ln, [q + sgn * d], rep(20 if n == 1 else 24), 0.006 * k.k + 0.0006, off=0.0085)
        for z in rep(2 if n == 1 else 5):                                   # butt straps
            if not k.far:
                k.band(HULL, ln, z, 0.05 * k.k, 0.0125, a, b)
            for dz in (-0.013 * k.k, 0.013 * k.k):
                k.rivets(ln, np.linspace(a + 0.02, b - 0.02, 20 if n == 1 else 24), [z + dz], 0.0055 * k.k + 0.0005, off=0.0125)
        # Kingston valve chests under the tank, worked by rod and wheel on the tank top
        for h in holes:
            if (h[0] + h[1]) / 2 and ln.at(h[0])[0][0] * sx > 0:
                k.grille(ln, h, 4, 0.004)
        sk = ln.near(sx * 0.37, 0.155)
        for z in ([-0.25, 0.25] if n == 1 else rep(5)):
            p, nn, _ = ln.at(sk)
            q = p + Z * z
            rw = 0.045 if n == 1 else 0.03
            k.flange(q - nn * 0.004, nn, rw * 0.85, 0.014)
            if not k.far:
                m.cylz(DARK, DARK, q + nn * 0.008, nn, rw * 0.4, 0.03, 10, rw * 0.26)
                k.wheel(q + nn * 0.03, nn, rw)
        # main vents on the shoulder with their bonnet, a blow pipe with branches, round free-flood holes in the casing
        s = ln.near(*on(*c, r, 44)) if sx > 0 else ln.near(*on(*c, r, 136))
        p, nn, _ = ln.at(s)
        if not k.far:
            k.rod(STEEL, p + nn * 0.02 - Z * 0.5, p + nn * 0.02 + Z * 0.5, 0.0125 if n == 1 else 0.0095, STEEL)
            for z in ([0.0] if n == 1 else [-0.3, 0.0, 0.3]):
                p2, n2, _ = ln.at(ln.near(sx * 0.33, 0.14))
                k.pipe(STEEL, [p + nn * 0.02 + Z * z, p + nn * 0.05 + Z * z, p2 + n2 * 0.03 + Z * z, p2 - n2 * 0.01 + Z * z], 0.0095 if n == 1 else 0.007)
                m.cylz(BRONZE, BRONZE, p + nn * 0.02 + Z * (z - 0.018), Z, 0.02 if n == 1 else 0.015, 0.036, 10)
            for z in rep(4 if n == 1 else 11):
                x = sx * 0.1135
                m.cylz(DARK, DARK, V(x - sx * 0.004, 0.395, z), V(sx, 0, 0), 0.034 if n == 1 else 0.026, 0.0065, 12)
                m.cylz(BLACK, BLACK, V(x, 0.395, z), V(sx, 0, 0), 0.027 if n == 1 else 0.021, 0.0045, 12)
        p, nn, _ = ln.at(ln.near(*on(*c, r, 62 if sx > 0 else 118)))
        for z in ([-0.27, 0.27] if n == 1 else [-0.4, -0.13, 0.13, 0.4]):
            vent_valve(k, p + Z * z - nn * 0.004, 0.038 if n == 1 else 0.026, nn)
        k.lamp(V(sx * 0.116, 0.345, 0.0), V(sx, 0, 0), 0.013 if n == 1 else 0.009)
    k.foot("x+", 0.07, 0.03, u=-0.08, t=0.014, ribs=False)
    k.foot("x-", 0.07, 0.03, u=-0.08, t=0.014, ribs=False)
    k.foot("y-", 0.055, 0.02, t=0.012, ribs=False)
    m.bevelz(DARK, (-0.075, 0.48, -0.16 / k.n - 0.03), (0.075, 0.5, 0.16 / k.n + 0.03), 0.004)


def strake(k, ln, s0, s1, t, mat=HULL):
    """One plate strake standing proud of the hull."""
    cuts = [s0] + [s for s in ln.s if s0 + 1e-4 < s < s1 - 1e-4] + [s1]
    P = [ln.at(s)[0] for s in cuts]
    N = []
    for i in range(len(P) - 1):
        d = _n(P[i + 1] - P[i])
        N.append(V(d[1], -d[0], 0))
    C = [N[0]] + [_n(a + b) for a, b in zip(N, N[1:])] + [N[-1]]
    for i in range(len(P) - 1):
        a, b, na, nb = P[i], P[i + 1], C[i], C[i + 1]
        za, zb = -Z * 0.5, Z * 0.5
        with k.m.sp((a + b) / 2 - N[i] * 0.02):
            k.m.quad(mat, a + na * t + za, b + nb * t + za, b + nb * t + zb, a + na * t + zb)
        for w in (za, zb):
            with k.m.sp((a + b) / 2):
                k.m.quad(DARK, a + w, b + w, b + nb * t + w, a + na * t + w)
    for p, nn, d in ((P[0], C[0], P[1] - P[0]), (P[-1], C[-1], P[-2] - P[-1])):
        with k.m.sp(p + d * 0.5):
            k.m.quad(mat, p - Z * 0.5, p + nn * t - Z * 0.5, p + nn * t + Z * 0.5, p + Z * 0.5)


# ------------------------------------------------------------------------------------------------ 4 Soviet Union, double hull
def soviet(k):
    m, n = k.m, k.n
    ns = smooth(k, 34, 18, 10)
    top, bot = 0.462, -0.485
    right = [(0, bot), (0.12, bot)]
    for i in range(1, ns):                                                  # broad, smooth light hull with a flat walking deck
        t = -PI / 2 + PI * i / ns
        e = 2 / 2.35
        x = 0.483 * math.copysign(abs(math.cos(t)) ** e, 1)
        y = (bot + top) / 2 + (top - bot) / 2 * math.copysign(abs(math.sin(t)) ** e, math.sin(t))
        if x > 0.135:
            right.append((x, y))
    right += [(0.13, top), (0, top)]
    pts = k.outline = mirror(right)
    ln = Line(pts)
    sc = lambda sx, y: ln.near(sx * 0.5, y)
    holes = []
    if not k.far:
        for sx in (1, -1):
            for y0, y1, cnt, fr in ((-0.335, -0.265, 2 if n == 1 else 6, 0.62), (0.245, 0.283, 3 if n == 1 else 9, 0.66)):
                a = min(ln.s, key=lambda s: 9 if ln.at(s)[0][0] * sx < 0.2 else abs(ln.at(s)[0][1] - y0))
                b = min(ln.s, key=lambda s: 9 if ln.at(s)[0][0] * sx < 0.2 or abs(s - a) < 1e-6 else abs(ln.at(s)[0][1] - y1))
                holes += slots(k, cnt, fr, a, b, 0.41)
    skin(m, HULL, ln, -0.5, 0.5, holes, 0.035)
    for h in holes:
        k.grille(ln, h, 6 if n == 1 else 4, 0.004)
    zb = bulkhead(m, DARK, VDARK, pts, 0.016, 0.075)
    ri, ci = 0.285, (0.0, -0.02)
    end_hull(k, zb, ci, ri, webs=(0, 90, 180, 270), out=reach(ln, ci))
    if not k.far:                                                           # air bottles between the hulls, seen on the ends
        for w in (-1, 1):
            for a in (-62, -38, -20, 20, 38, 62):
                for q in (a, 180 - a):
                    R = 0.375 if abs(a) < 30 else 0.385
                    p = V(ci[0] + R * math.cos(math.radians(q)), ci[1] + R * math.sin(math.radians(q)), w * (zb - 0.002))
                    rb = 0.045
                    m.cylz(HULL2, HULL2, p, Z * w, rb, 0.028, k.sg(rb, 10))
                    m.cylz(HULL2, HULL2, p + Z * w * 0.028, Z * w, rb, 0.018, k.sg(rb, 10), rb * 0.55)
                    m.cylz(BRONZE, BRONZE, p + Z * w * 0.046, Z * w, rb * 0.25, 0.014, 6)
    # rubber tiles against sonar: rows with gaps, a few have come off
    u, v = ln.near(0.13, bot), ln.near(0.30, 0.42)
    if not k.far:
        th = 0.0085
        nz = 5 if n == 1 else 12
        rng = np.random.default_rng(941)
        for sx in (1, -1):
            a, b = sorted((ln.near(sx * 0.13, bot), ln.near(sx * 0.31, 0.43)))
            stops = [s for s in ln.s if a - 1e-6 <= s <= b + 1e-6]
            step = max(1, int(round(len(stops) / (9 if n == 1 else 17))))
            rows = [stops[i:i + step + 1] for i in range(0, len(stops) - 1, step)]
            for ri_, row in enumerate(rows):
                if len(row) < 2:
                    continue
                for j in range(nz):
                    za, zb_ = -0.5 + j / nz, -0.5 + (j + 1) / nz
                    if any(h[0] < row[-1] - 1e-6 and h[1] > row[0] + 1e-6 for h in holes):
                        continue
                    if K.DETAIL == 0 and rng.random() < 0.045 and 0 < j < nz - 1:
                        continue
                    tile(k, ln, row, za + 0.004, zb_ - 0.004, th, 0.0035)
    else:
        for sx in (1, -1):
            strake(k, ln, *sorted((ln.near(sx * 0.13, bot), ln.near(sx * 0.31, 0.43))), 0.0085, RUBBER)
    # hinged vent covers on the shoulder, casing deck, draught marks
    for sx in (-1, 1):
        for z in ([-0.25, 0.25] if n == 1 else rep(5)):
            w, d = (0.055, 0.085) if n == 1 else (0.045, 0.06)
            q = V(sx * 0.215, top - 0.0, z)
            ps, nn, tt = ln.at(ln.near(sx * 0.215, 0.5))
            q = ps + Z * z
            m.hullz(DARK, [q + tt * i * (w + 0.01) + Z * j * (d + 0.01) + nn * h for i in (-1, 1) for j in (-1, 1) for h in (-0.01, 0.009)])
            m.hullz(HULL2, [q + tt * i * (w - e) + Z * j * (d - e) + nn * h for i in (-1, 1) for j in (-1, 1) for h, e in ((0.0, 0), (0.016, 0), (0.021, 0.006))])
            if not k.far:
                for j in (-0.55, 0.55):
                    k.rod(STEEL, q + tt * sx * (w + 0.004) + nn * 0.012 + Z * (d * j - 0.014), q + tt * sx * (w + 0.004) + nn * 0.012 + Z * (d * j + 0.014), 0.009, STEEL)
                m.beamz(STEEL, q - tt * sx * w * 0.6 + nn * 0.024 - Z * d * 0.35, q - tt * sx * w * 0.6 + nn * 0.024 + Z * d * 0.35, 0.008, 0.008)
    m.boxz(DARK, (-0.115, top - 0.004, -0.498), (0.115, top + 0.012, 0.498))
    if not k.far:
        for i in rep(5 if n == 1 else 14):                                   # anti-slip bars of the walkway and its rail
            m.boxz(VDARK, (-0.1, top + 0.01, i - 0.012 * k.k), (0.1, top + 0.017, i + 0.012 * k.k))
        k.rod(STEEL, V(0.128, top + 0.02, -0.5), V(0.128, top + 0.02, 0.5), 0.006, STEEL)
        k.rod(STEEL, V(-0.128, top + 0.02, -0.5), V(-0.128, top + 0.02, 0.5), 0.006, STEEL)
        for z in rep(4 if n == 1 else 10):
            for sx in (-1, 1):
                m.boxz(DARK, (sx * 0.128 - 0.005, top - 0.006, z - 0.006), (sx * 0.128 + 0.005, top + 0.02, z + 0.006))
        for sx in (-1, 1):                                                  # white draught marks
            for i, y in enumerate(np.linspace(-0.2, 0.2, 9)):
                p, nn, tt = ln.at(ln.near(sx * 0.5, y))
                m.oboxz(WHITE, p + nn * 0.0092 + Z * 0.42, nn * 0.0012, tt * 0.004, Z * (0.02 if i % 2 == 0 else 0.011))
    k.lamp(V(0.17, top + 0.004, 0.0), Y, 0.016 if n == 1 else 0.011)
    k.lamp(V(-0.17, top + 0.004, 0.0), Y, 0.016 if n == 1 else 0.011)
    for s in ("x+", "x-"):
        k.foot(s, 0.07, 0.03, u=-0.01, t=0.0145, ribs=False)
    k.foot("y-", 0.10, 0.02, t=0.0145, ribs=False)
    m.bevelz(DARK, (-0.08, top, -0.10), (0.08, 0.5, 0.10), 0.006)


def tile(k, ln, row, z0, z1, t, gap):
    a = ln.at(row[0])[0]
    P = [ln.p[int(np.argmin([abs(s - q) for q in ln.s[:len(ln.p)]]))] if min(abs(s - q) for q in ln.s[:len(ln.p)]) < 1e-6 else None for s in row]
    P = [V(p[0], p[1], 0) if p is not None else ln.at(s)[0] for p, s in zip(P, row)]
    N = []
    for i in range(len(P) - 1):
        d = _n(P[i + 1] - P[i])
        N.append(V(d[1], -d[0], 0))
    C = [N[0]] + [_n(p + q) for p, q in zip(N, N[1:])] + [N[-1]]
    P[0] = P[0] + _n(P[1] - P[0]) * gap
    P[-1] = P[-1] - _n(P[-1] - P[-2]) * gap
    m = k.m
    for i in range(len(P) - 1):
        p, q = P[i], P[i + 1]
        with m.sp((p + q) / 2 - N[i] * 0.02 + Z * (z0 + z1) / 2):
            m.quad(RUBBER, p + C[i] * t + Z * z0, q + C[i + 1] * t + Z * z0, q + C[i + 1] * t + Z * z1, p + C[i] * t + Z * z1)
        if K.DETAIL == 0:
            for z, d in ((z0, 1), (z1, -1)):
                with m.sp((p + q) / 2 + Z * (z + d * 0.01)):
                    m.quad(RUBBER, p + Z * z, q + Z * z, q + C[i + 1] * t + Z * z, p + C[i] * t + Z * z)
    if K.DETAIL == 0:
        for p, c, o in ((P[0], C[0], P[1]), (P[-1], C[-1], P[-2])):
            with m.sp((p + o) / 2 + Z * (z0 + z1) / 2):
                m.quad(RUBBER, p + Z * z0, p + c * t + Z * z0, p + c * t + Z * z1, p + Z * z1)


# ------------------------------------------------------------------------------------------------ 5 Japan, I-400
def japan(k):
    m, n = k.m, k.n
    cx, cy, r = 0.225, -0.10, 0.258
    ab = math.degrees(math.acos(-0.10 / r))                                 # the two circles are joined by fillets top and bottom
    ns = smooth(k, 34, 18, 10)
    a = arc(cx, cy, r, -(180 - 62), 106, ns)
    x0 = cx + r * math.cos(math.radians(106))
    yt = cy + r * math.sin(math.radians(106))
    right = [(0, cy - r * 0.80), (0.06, cy - r * 0.82)] + a + [(x0 + 0.004, 0.30), (0.19, 0.40), (0.186, 0.448), (0, 0.448)]
    pts = k.outline = mirror(right)
    ln = Line(pts)
    wl = -0.06
    holes = []
    if not k.far:
        for sx in (1, -1):
            s0, s1 = ln.near(sx * 0.163, 0.312), ln.near(sx * 0.183, 0.378)
            holes += slots(k, 6 if n == 1 else 16, 0.55, s0, s1)            # free-flooding holes of the casing
            s0, s1 = ln.near(sx * 0.27, -0.355), ln.near(sx * 0.345, -0.33)
            holes += slots(k, 2 if n == 1 else 6, 0.5, s0, s1)
    skin(m, HULL, ln, -0.5, 0.5, holes, 0.024)
    for h in holes:
        if ln.at(h[0])[0][1] < 0:
            k.grille(ln, h, 5 if n == 1 else 3, 0.0035)
    zb = bulkhead(m, DARK, HULL2, pts, 0.016, 0.0375)
    for sx in (-1, 1):
        end_hull(k, zb, (sx * cx, cy), r - 0.045, webs=(-90, -45, 0, 45, 90) if sx > 0 else (90, 135, 180, 225, 270), out=r - 0.026)
    deck(k, 0.184, 0.448, 0.487, WOOD, 0.034)
    # sound-absorbing coat from the waterline down to the bilge keel, bilge keels
    for sx in (1, -1):
        u, v = sorted((ln.near(sx * 0.33, -0.342), ln.near(sx * 0.48, wl)))
        k_coat(k, ln, u, v, 0.007, [h for h in holes if ln.at(h[0])[0][1] < 0])
        p, nn, tt = ln.at(ln.near(sx * 0.405, -0.285))
        m.hullz(DARK, [p + tt * i * 0.010 - nn * 0.01 + Z * z for i in (-1, 1) for z in (-0.498, 0.498)] + [p + nn * 0.045 + tt * i * 0.003 + Z * z for i in (-1, 1) for z in (-0.498, 0.498)])
        # frames of the outer plating with rivets
        u, v = sorted((ln.near(sx * 0.482, wl + 0.02), ln.near(sx * 0.165, yt + 0.005)))
        for z in rep(2 if n == 1 else 6):
            if not k.far:
                k.band(HULL, ln, z, 0.024 * k.k, 0.005, u, v)
            for dz in (-0.021 * k.k, 0.021 * k.k):
                k.rivets(ln, np.linspace(u + 0.015, v - 0.015, 14 if n == 1 else 24), [z + dz], 0.0058 * k.k)
        # two parallel degaussing cables along the gunwale in clips
        if not k.far:
            for q in (0.418, 0.436):
                x = sx * 0.1965
                k.rod(BLACK, V(x, q, -0.5), V(x, q, 0.5), 0.0075, BLACK)
            for z in rep(4 if n == 1 else 11):
                m.boxz(STEEL, (min(sx * 0.185, sx * 0.206), 0.405, z - 0.007), (max(sx * 0.185, sx * 0.206), 0.447, z + 0.007))
        # vents on the crown of each cylinder, bottles in the corner between cylinder and casing
        p, nn, _ = ln.at(ln.near(sx * (cx + 0.115), 0.2))
        for z in ([-0.27, 0.27] if n == 1 else [-0.4, -0.14, 0.14, 0.4]):
            vent_valve(k, p + Z * z - nn * 0.004, 0.044 if n == 1 else 0.03, nn)
        x, y, rb = sx * 0.222, 0.205, 0.046
        nb = 1 if n == 1 else 3
        for i in range(nb):
            L = 0.98 / nb
            k.bottle(-0.49 + i * L, -0.49 + (i + 1) * L - 0.035, x, y, rb, HULL2, 2)
        if not k.far:
            for z in ([0.0] if n == 1 else [-0.33, 0.0, 0.33]):
                k.pipe(STEEL, [V(x, y, z), V(x + sx * 0.07, y + 0.005, z), V(sx * 0.335, 0.115, z)], 0.0085 if n == 1 else 0.0065)
        k.lamp(ln.at(ln.near(sx * 0.187, 0.392))[0] + V(0, 0, 0.5 / (6 if n == 1 else 16) * 0), V(sx, -0.25, 0), 0.010 if n == 1 else 0.007)
    # keel between the cylinders down to the bottom of the box
    m.bevelz(DARK, (-0.055, -0.5, -0.5), (0.055, cy - r * 0.75, 0.5), 0.012)
    for z in rep(3 if n == 1 else 8):
        for sx in (-1, 1):
            if not k.far:
                m.hullz(DARK, [V(sx * 0.05, y, z + d) for y in (-0.49, -0.30) for d in (-0.007, 0.007)] + [V(sx * 0.19, -0.35, z + d) for d in (-0.007, 0.007)])
    k.foot("x+", 0.07, 0.035, u=-0.1, t=0.014, ribs=False)
    k.foot("x-", 0.07, 0.035, u=-0.1, t=0.014, ribs=False)
    m.bevelz(DARK, (-0.09, 0.482, -0.10), (0.09, 0.5, 0.10), 0.004)


def k_coat(k, ln, s0, s1, t, holes):
    """Thick coat on a stretch of the hull, left open round the flood holes."""
    lim = max([h[1] for h in holes if h[1] < (s0 + s1) / 2 and h[1] > s0] + [s0])
    hi = min([h[0] for h in holes if h[0] > (s0 + s1) / 2 and h[0] < s1] + [s1])
    strake(k, ln, lim + 0.006, hi - 0.006, t, RUBBER)


# ------------------------------------------------------------------------------------------------ 6 Netherlands, Dolfijn
def netherlands(k):
    m, n = k.m, k.n
    T, L_ = ((0.0, 0.215), 0.222), ((0.232, -0.222), 0.222)
    ns = smooth(k, 10, 6, 3)
    # rounded triangular outer hull: circles round the three cylinders joined by straight sides
    e = 0.026
    d = V(L_[0][0] - T[0][0], L_[0][1] - T[0][1], 0)
    a = math.degrees(math.atan2(d[1], d[0])) + 90                            # outside normal of the right side
    right = [(0, L_[0][1] - 0.222 - e)] + arc(*L_[0], 0.222 + e, -90, a, ns * 2) + arc(*T[0], 0.222 + e, a, 70, ns) + [(0.07, 0.468), (0, 0.468)]
    pts = k.outline = mirror(right)
    ln = Line(pts)
    cyl = [(T[0], T[1]), (L_[0], L_[1]), ((-L_[0][0], L_[0][1]), L_[1])]
    # the three pressure hulls run through; the casing is left off between its frames so they can be seen
    k.inner = cyl
    for (c, r) in cyl:
        sg = k.sg(r, 16)
        m.cylz(HULL, None, V(c[0], c[1], -0.472), Z, r, 0.944, sg)
        cl = Line(arc(c[0], c[1], r, -90, 270, sg)[:-1])
        for z in rep(3 if n == 1 else 9, -0.44, 0.44):
            if not k.far:
                k.band(HULL2, cl, z, 0.016 * k.k + 0.004, 0.012)
        for w in (-1, 1):
            o = V(c[0], c[1], w * 0.472)
            m.cylz(DARK, DARK, o, Z * w, r, 0.006, sg)
            m.cylz(HULL2, HULL2, o + Z * w * 0.004, Z * w, r * 0.9, 0.007, sg, r * 0.82)
            if not k.far:
                k.bolts(o + Z * w * 0.006, Z * w, r * 0.95, 12 if n == 1 else 24, r * 0.026)
                k.manhole(c[0], c[1], w * 0.4825, w, r * 0.40)
    # frames of the outer hull
    inn = inset(pts, 0.042)
    fz = [-0.4875, 0.4875] + ([0.0] if n == 1 else [-0.325, -0.1625, 0.0, 0.1625, 0.325])
    for z in fz:
        t = 0.0125 if abs(z) > 0.4 else 0.011
        for w in (-1, 1):
            ring(m, DARK, pts, inn, z + w * t, w)
        skin(m, HULL, ln, z - t, z + t)
        skin(m, DARK, Line(inn), z - t, z + t, inside=True)
    # plating of the outer hull: a band along the bottom corners and a strip along the crown, with flood slots
    sides = []
    for sx in (1, -1):
        u, v = sorted((ln.near(sx * 0.10, -0.5), ln.near(sx * 0.475, -0.17)))
        sides.append((u, v))
        s0, s1 = sorted((ln.near(sx * 0.18, -0.47), ln.near(sx * 0.255, -0.47)))
        holes = [] if k.far else slots(k, 2 if n == 1 else 6, 0.6, s0, s1)
        plate(k, ln, u, v, holes, 0.012)
        for h in holes:
            k.grille(ln, h, 5 if n == 1 else 3, 0.0035)
        if not k.far:
            for s in (u + 0.012, v - 0.012):
                k.rivets(ln, [s], rep(16 if n == 1 else 30), 0.0058 * k.k + 0.0004)
        # stringers along the sides
        for f in (0.34, 0.60) if n == 1 else (0.28, 0.46, 0.64):
            q = V(0.47, -0.13, 0) * (1 - f) + V(0.235, 0.32, 0) * f
            p, nn, tt = ln.at(ln.near(sx * q[0], q[1]))
            m.oboxz(HULL, p - nn * 0.012, nn * 0.0115, tt * 0.012, Z * 0.476)
    s = ln.near(0, 0.5)
    u, v = ln.near(0.12, 0.455), ln.near(-0.12, 0.455)
    plate(k, ln, u, v, [], 0.012)
    # ballast air: bottles in the hollow between the cylinders and on both flanks, blow manifold
    for x, y, rb in ((0, -0.045, 0.062), (0, -0.40, 0.045), (0.232, 0.095, 0.052), (-0.232, 0.095, 0.052)):
        nb = 1 if n == 1 else 3
        for i in range(nb):
            L = 0.94 / nb
            k.bottle(-0.468 + i * L, -0.468 + (i + 1) * L - 0.03, x, y, rb, YELLOW if x else HULL2, 2)
    for sx in (-1, 1):
        if not k.far:
            for z in ([-0.22, 0.22] if n == 1 else [-0.405, -0.245, -0.08, 0.08, 0.245, 0.405]):
                k.pipe(STEEL, [V(sx * 0.232, 0.095, z), V(sx * 0.30, 0.05, z), V(sx * 0.31, -0.03, z)], 0.0085 if n == 1 else 0.0062)
        p, nn, _ = ln.at(ln.near(sx * 0.16, 0.42))
        for z in ([-0.24, 0.24] if n == 1 else [-0.405, -0.08, 0.08, 0.405]):   # vents on the crown cylinder
            d = V(sx * 0.62, 0.785, 0)
            vent_valve(k, V(T[0][0], T[0][1], z) + d * (T[1] - 0.004), 0.034 if n == 1 else 0.024, d)
    # walkway on the crown and flat keel strip, feet
    m.boxz(DARK, (-0.075, 0.462, -0.498), (0.075, 0.488, 0.498))
    if not k.far:
        for z in rep(6 if n == 1 else 18):
            m.boxz(VDARK, (-0.062, 0.486, z - 0.02 * k.k), (0.062, 0.493, z + 0.02 * k.k))
    m.bevelz(DARK, (-0.055, 0.485, -0.08), (0.055, 0.5, 0.08), 0.004)
    k.foot("y-", 0.10, 0.035, t=0.014, ribs=False)
    for s_, sx in (("x+", 1), ("x-", -1)):
        k.foot(s_, 0.075, 0.03, u=-0.19, t=0.014, ribs=False)
        q, nn, _ = ln.at(ln.near(sx * 0.36, 0.10))
        k.lamp(q + Z * 0.0, nn, 0.013 if n == 1 else 0.009)


def plate(k, ln, s0, s1, holes, t):
    """A stretch of outer hull plating (outside, inside and both long edges)."""
    P = [ln.at(s0 + 1e-6)[0]] + [V(*ln.q[i], 0) for i, s in enumerate(ln.s) if s0 + 1e-4 < s < s1 - 1e-4] + [ln.at(s1 - 1e-6)[0]]
    L = Line([(p[0], p[1]) for p in P], closed=False)
    hs = [(h[0] - s0, h[1] - s0, h[2], h[3]) for h in holes]
    skin(k.m, HULL, L, -0.476, 0.476, hs, t * 0.9)
    q = []
    for i, p in enumerate(P):
        a, b = P[max(i - 1, 0)], P[min(i + 1, len(P) - 1)]
        d = _n(b - a)
        q.append(p - V(d[1], -d[0], 0) * t)
    skin(k.m, SDARK, Line([(p[0], p[1]) for p in q], closed=False), -0.476, 0.476, inside=True)
    for p, i, o in ((P[0], q[0], P[1]), (P[-1], q[-1], P[-2])):
        with k.m.sp((p + o) / 2):
            k.m.quad(DARK, p - Z * 0.476, i - Z * 0.476, i + Z * 0.476, p + Z * 0.476)


# key, display name, builder, short text
DESIGNS = [
    ("Std", "Ballast Tank", standard),
    ("DE", "Ballast Tank, Germany (Type VII)", germany),
    ("US", "Ballast Tank, USA (Fleet Boat)", usa),
    ("UK", "Ballast Tank, Britain (T Class)", britain),
    ("SU", "Ballast Tank, Soviet Union (Double Hull)", soviet),
    ("JP", "Ballast Tank, Japan (I-400)", japan),
    ("NL", "Ballast Tank, Netherlands (Dolfijn)", netherlands),
]
