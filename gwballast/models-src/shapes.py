# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Hull outlines, plates with real openings and fittings of the ballast tanks. Units: the block's edge is 1."""
import math

import numpy as np

import meshkit as K
from meshkit import _n, HULL, HULL2, DARK, VDARK, SDARK, YELLOW, STEEL, CHROME, BLACK, BRONZE, PI

RUBBER = "BlackMattePlastic"
WHITE = "PlasticWhite"
LAMP = "Emissive"
X, Y, Z = np.eye(3)


def V(*a):
    return np.array(a, float)


# ------------------------------------------------------------------------------------------------ outlines
def arc(cx, cy, r, a0, a1, n):
    """Points from angle a0 to a1 (degrees), n pieces."""
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n + 1)]


def tidy(pts, eps=1e-5):
    out = []
    for p in pts:
        if not out or math.dist(p, out[-1]) > eps:
            out.append(tuple(p))
    if math.dist(out[0], out[-1]) < eps:
        out.pop()
    return out


def mirror(right):
    """Closed outline (counter-clockwise) from its right half, given from the bottom to the top."""
    return tidy(list(right) + [(-x, y) for x, y in reversed(right)])


class Line:
    """An outline (closed or open, counter-clockwise = outside on the right) with positions along its length."""

    def __init__(self, pts, closed=True):
        self.p = [V(*q) for q in pts]
        self.closed = closed
        q = self.p + ([self.p[0]] if closed else [])
        self.q = q
        self.s = [0.0]
        for a, b in zip(q, q[1:]):
            self.s.append(self.s[-1] + np.linalg.norm(b - a))
        self.len = self.s[-1]

    def at(self, s):
        """(point, normal, tangent) in 3D at z = 0."""
        if self.closed:
            s %= self.len
        i = min(max(int(np.searchsorted(self.s, s, "right")) - 1, 0), len(self.q) - 2)
        a, b = self.q[i], self.q[i + 1]
        t = (b - a) / np.linalg.norm(b - a)
        p = a + t * (s - self.s[i])
        return V(p[0], p[1], 0), V(t[1], -t[0], 0), V(t[0], t[1], 0)

    def near(self, x, y):
        """Position along the outline closest to (x, y)."""
        best = (9, 0)
        w = V(x, y)
        for i, (a, b) in enumerate(zip(self.q, self.q[1:])):
            d = b - a
            L = np.linalg.norm(d)
            u = min(max((w - a) @ d / L, 0), L)
            best = min(best, (np.linalg.norm(a + d / L * u - w), self.s[i] + u))
        return best[1]


def skin(m, mat, line, z0, z1, holes=(), depth=0.02, floor=BLACK, wall=DARK, inside=False):
    """Plate along Z over an outline. holes = [(s0, s1, z0, z1)] are real openings with a rim wall and a dark floor."""
    holes = [h for h in holes if h[1] > h[0]]
    cuts = sorted(set([round(s, 6) for s in line.s] + [round(v, 6) for h in holes for v in h[:2] if 0 < v < line.len]))
    pts = []
    for s in cuts:                                                          # exact corner points, not a point beside them
        i = min(max(int(np.searchsorted(line.s, s + 1e-6, "right")) - 1, 0), len(line.q) - 2)
        a, b = line.q[i], line.q[i + 1]
        u = min(max((s - line.s[i]) / (line.s[i + 1] - line.s[i]), 0), 1)
        pts.append(a + (b - a) * u)
    sg = -1.0 if inside else 1.0
    for (s0, a), (s1, b) in zip(zip(cuts, pts), list(zip(cuts, pts))[1:]):
        L = np.linalg.norm(b - a)
        if L < 1e-6:
            continue
        t = (b - a) / L
        n = V(t[1], -t[0], 0) * sg
        mid = (s0 + s1) / 2
        hs = sorted((h[2], h[3]) for h in holes if h[0] < mid < h[1])
        z = z0
        A, B = V(a[0], a[1], 0), V(b[0], b[1], 0)

        def strip(za, zb, off=0.0, mt=mat):
            if zb - za > 1e-6:
                with m.sp((A + B) / 2 - n * (off + 0.02) + Z * (za + zb) / 2):
                    m.quad(mt, A - n * off + Z * za, B - n * off + Z * za, B - n * off + Z * zb, A - n * off + Z * zb)
        for ha, hb in hs:
            strip(z, ha)
            strip(ha, hb, depth, floor)
            for zz, d in ((ha, -1), (hb, 1)):                               # the two rim walls across Z
                with m.sp((A + B) / 2 - n * depth / 2 + Z * (zz + d * 0.01)):
                    m.quad(wall, A + Z * zz, B + Z * zz, B - n * depth + Z * zz, A - n * depth + Z * zz)
            z = hb
        strip(z, z1)
        for h in holes:                                                     # the two rim walls along Z
            for s, p, d in ((s0, A, -1), (s1, B, 1)):
                if abs(s - h[0 if d < 0 else 1]) < 2e-6 and h[0] < mid < h[1]:
                    with m.sp(p + V(t[0], t[1], 0) * d * 0.01 - n * depth / 2 + Z * (h[2] + h[3]) / 2):
                        m.quad(wall, p + Z * h[2], p + Z * h[3], p - n * depth + Z * h[3], p - n * depth + Z * h[2])
    return m


def inset(pts, d):
    """Outline moved inwards by d (corners by the mean of their two normals)."""
    out = []
    k = len(pts)
    for i in range(k):
        a, b, c = (V(*pts[(i + j) % k]) for j in (-1, 0, 1))
        n1, n2 = _n(V((b - a)[1], -(b - a)[0])), _n(V((c - b)[1], -(c - b)[0]))
        n = n1 + n2
        n = n / max(n @ n1, 0.5) if np.linalg.norm(n) > 1e-6 else n1 * 0
        out.append(tuple(b - n * d))
    return out


def ring(m, mat, outer, inner, z, face):
    """Flat ring between two outlines with the same number of points, facing face (+1 = +Z)."""
    k = len(outer)
    for i in range(k):
        j = (i + 1) % k
        o0, o1, i0, i1 = (V(p[0], p[1], z) for p in (outer[i], outer[j], inner[i], inner[j]))
        with m.sp((o0 + o1 + i0 + i1) / 4 - Z * face * 0.05):
            m.tri(mat, o0, o1, i1)
            m.tri(mat, o0, i1, i0)


def ears(pts):
    """Triangles (index triples) of a simple counter-clockwise polygon."""
    idx = list(range(len(pts)))
    out = []

    def cr(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    while len(idx) > 3:
        best = None
        for k in range(len(idx)):
            a, b, c = idx[k - 1], idx[k], idx[(k + 1) % len(idx)]
            A, B, C = pts[a], pts[b], pts[c]
            ar = cr(A, B, C)
            if ar <= 1e-12:
                if abs(ar) <= 1e-12:
                    best = (9, k, None)
                    break
                continue
            if any(cr(A, B, pts[q]) >= -1e-12 and cr(B, C, pts[q]) >= -1e-12 and cr(C, A, pts[q]) >= -1e-12
                   for q in idx if q not in (a, b, c)):
                continue
            e = [math.dist(A, B), math.dist(B, C), math.dist(C, A)]
            quality = ar / max(e) ** 2
            if best is None or quality > best[0]:
                best = (quality, k, (a, b, c))
        if best is None:
            raise ValueError("outline crosses itself")
        if best[2]:
            out.append(best[2])
        idx.pop(best[1])
    out.append(tuple(idx))
    return out


def face(m, mat, pts, z, way):
    """Flat closed face of an outline at z, facing way (+1 = +Z)."""
    c = np.mean(np.array(pts), axis=0)
    for t in ears(pts):
        q = [V(pts[i][0], pts[i][1], z) for i in t]
        with m.sp(np.mean(q, axis=0) - Z * way * 0.05):
            m.tri(mat, *q)
    return c


def bulkhead(m, mat, rim, pts, lip=0.018, deep=0.022):
    """Both ends of a hull slice: a rim flush with the box, then the end plate a little deeper."""
    inn = inset(pts, lip)
    for w in (-1, 1):
        ring(m, rim, pts, inn, w * 0.5, w)
        skin(m, rim, Line(inn), min(w * 0.5, w * (0.5 - deep)), max(w * 0.5, w * (0.5 - deep)), inside=True)
        face(m, mat, inn, w * (0.5 - deep), w)
    return 0.5 - deep


# ------------------------------------------------------------------------------------------------ fittings
class Kit:
    """Fittings at the detail of one block: B = box edge in metres, n = 1 or 3 cubes."""

    def __init__(self, m, B, n):
        self.m, self.B, self.n = m, B, n
        self.seg = K.lod(B)[0]
        self.full = K.DETAIL == 0
        self.far = K.DETAIL == 2
        self.tiny = B < 0.6                                                 # 0.5 m block: no rivets nobody can see
        self.k = 1.0 if n == 1 else 0.62                                    # size of a fitting (a 3x3x3 has more, smaller ones)

    def sg(self, r, lo=6):
        """Pieces round a circle of radius r (box units)."""
        f = {0: 1.0, 1: 0.6, 2: 0.4}[K.DETAIL]
        return int(max(lo if K.DETAIL < 2 else 5, min(self.seg * 1.4, 10 + 90 * r) * f))

    def rod(self, mat, a, b, r, cap=None, lo=6):
        a, b = np.asarray(a, float), np.asarray(b, float)
        self.m.cylz(mat, cap, a, b - a, r, np.linalg.norm(b - a), self.sg(r, lo))

    def pipe(self, mat, pts, r, bend=None):
        pts = [np.asarray(p, float) for p in pts]
        if self.far:
            for a, b in zip(pts, pts[1:]):
                self.rod(mat, a, b, r)
            return
        bend = bend or r * 2.2
        cur = pts[0]
        for i in range(1, len(pts) - 1):
            d1, d2 = _n(pts[i] - pts[i - 1]), _n(pts[i + 1] - pts[i])
            ang = math.acos(min(1, max(-1, d1 @ d2)))
            if ang < 0.05:
                continue
            tr = min(bend * math.tan(ang / 2), np.linalg.norm(pts[i] - cur) * 0.95, np.linalg.norm(pts[i + 1] - pts[i]) * 0.45)
            R = tr / math.tan(ang / 2)
            p0 = pts[i] - d1 * tr
            self.rod(mat, cur, p0, r)
            side = _n(d2 - d1 * (d1 @ d2))
            c = p0 + side * R
            ns = max(2, int(ang / 0.4)) if self.full else 2
            ts = self.sg(r)
            for k in range(ns):                                             # elbow
                rings = []
                for a in (ang * k / ns, ang * (k + 1) / ns):
                    rad = -side * math.cos(a) + d1 * math.sin(a)
                    ax = np.cross(d1, side)
                    rings.append((c + rad * R, [c + rad * R + (rad * math.cos(2 * PI * j / ts) + ax * math.sin(2 * PI * j / ts)) * r for j in range(ts)]))
                with self.m.sp((rings[0][0] + rings[1][0]) / 2):
                    for j in range(ts):
                        q = (j + 1) % ts
                        self.m.quad(mat, rings[0][1][j], rings[0][1][q], rings[1][1][q], rings[1][1][j])
            cur = pts[i] + d2 * tr
        self.rod(mat, cur, pts[-1], r)

    def bolts(self, ctr, axis, r, n, size, mat=STEEL):
        if self.full and not self.tiny:
            K_bolts(self.m, mat, ctr, axis, r, n, size)

    def flange(self, p, axis, r, t=0.01, mat=DARK, n=8):
        a = _n(axis)
        self.m.cylz(mat, mat, np.asarray(p, float), a, r, t, self.sg(r, 8))
        self.bolts(np.asarray(p, float) + a * t, a, r * 0.82, n, r * 0.09)

    def wheel(self, p, axis, r, mat=YELLOW):
        """Handwheel with three spokes on a stem."""
        a = _n(axis)
        p = np.asarray(p, float)
        self.rod(CHROME, p, p + a * r * 1.0, r * 0.13, CHROME)
        c = p + a * r * 0.9
        self.m.torus(mat, c, a, r, r * 0.12, self.sg(r, 12), 6 if self.full else 4)
        u = _n(np.cross(a, X if abs(a[0]) < 0.9 else Y))
        w = np.cross(a, u)
        if not self.far:
            for k in range(3):
                d = u * math.cos(2 * PI * k / 3) + w * math.sin(2 * PI * k / 3)
                self.m.beamz(mat, c, c + d * r, r * 0.16, r * 0.12)

    def foot(self, side, s=0.12, reach=0.1, u=0.0, w=0.0, t=0.02, mat=HULL2, ribs=True):
        """Mounting foot: bolted plate flush with a side of the box and a boxed web back to the hull."""
        ax = {"x+": X, "x-": -X, "y+": Y, "y-": -Y}[side]
        a, b = (Y, Z) if side[0] == "x" else (X, Z)
        c = ax * 0.5 + a * u + b * w
        sg = self.sg(s, 12)
        self.m.cylz(mat, mat, c - ax * t, ax, s, t - 0.004, sg, s * 0.96)
        self.m.cylz(HULL2, None, c - ax * reach, ax, s * 0.72, reach - t + 0.002, sg)
        if ribs and not self.far:
            for j in range(6):
                d = a * math.cos(PI * j / 3) + b * math.sin(PI * j / 3)
                e = np.cross(ax, d) * 0.006
                self.m.hullz(DARK, [q + e * i for i in (-1, 1) for q in (c - ax * t + d * s * 0.6, c - ax * t + d * s * 0.94, c - ax * reach + d * s * 0.6)])
        self.bolts(c - ax * 0.005, ax, s * 0.85, 12, min(s * 0.055, 0.0055))
        if not self.far:                                                    # blank cover in the middle
            self.m.cylz(DARK, DARK, c - ax * 0.005, ax, s * 0.62, 0.0035, sg)

    def bottle(self, z0, z1, x, y, r, mat=HULL2, bands=2, valve=1, neck=True):
        """High pressure air bottle along Z with round ends, straps and a valve head."""
        d = r * 0.75
        s = self.sg(r, 8)
        rr = {0: 4, 1: 2, 2: 1}[K.DETAIL]
        self.m.cylz(mat, None, V(x, y, z0 + d), Z, r, z1 - z0 - 2 * d, s)
        self.m.domez(mat, V(x, y, z1 - d), Z, r, d, s, rr) if not K.DETAIL else self.m.cylz(mat, mat, V(x, y, z1 - d), Z, r, d * 0.8, s, r * 0.55)
        self.m.domez(mat, V(x, y, z0 + d), -Z, r, d, s, rr) if not K.DETAIL else self.m.cylz(mat, mat, V(x, y, z0 + d), -Z, r, d * 0.8, s, r * 0.55)
        if self.far:
            return
        for i in range(bands):
            zz = z0 + d + (z1 - z0 - 2 * d) * (i + 0.5) / bands
            self.m.cylz(DARK, DARK, V(x, y, zz - r * 0.12), Z, r * 1.06, r * 0.24, s)
        if neck:
            ze = z1 if valve > 0 else z0
            self.m.cylz(BRONZE, BRONZE, V(x, y, ze - valve * r * 0.1), Z * valve, r * 0.3, r * 0.5, 8)
            self.m.cylz(BRONZE, BRONZE, V(x, y, ze + valve * r * 0.22), Y, r * 0.16, r * 0.55, 6)

    def lamp(self, p, normal, r):
        """Working lamp: glows in the block's state colour."""
        n = _n(normal)
        self.m.cylz(DARK, DARK, np.asarray(p, float) - n * r * 0.3, n, r * 1.35, r * 0.7, self.sg(r, 8))
        self.m.cylz(LAMP, LAMP, np.asarray(p, float) + n * r * 0.35, n, r, r * 0.55, self.sg(r, 8), r * 0.65)

    def manhole(self, x, y, z, way, r, mat=HULL2):
        """Oval-looking bolted manhole cover on an end plate."""
        a = Z * way
        self.m.cylz(DARK, DARK, V(x, y, z), a, r, 0.006, self.sg(r, 10))
        self.m.cylz(mat, mat, V(x, y, z + way * 0.006), a, r * 0.86, 0.006, self.sg(r, 10))
        self.bolts(V(x, y, z + way * 0.012), a, r * 0.72, 10, r * 0.06)

    def rivets(self, line, s_list, z_list, r, mat=HULL, off=0.0):
        """Round-head rivets on an outline."""
        if not self.full or self.B < 2:
            return
        for s in s_list:
            p, n, t = line.at(s)
            for z in z_list:
                if abs(z) + r > 0.4995:
                    continue
                q = p + n * off + Z * z
                with self.m.sp(q - n * r):
                    self.m.frustum(mat, None, mat, q - n * r * 0.2, n, r, r * 0.55, r * 0.75, 5)

    def band(self, mat, line, z, w, t, s0=None, s1=None, step=None):
        """Raised strap round the hull (weld seam, frame, lap strip) from s0 to s1."""
        s0 = 0.0 if s0 is None else s0
        s1 = line.len if s1 is None else s1
        cuts = [s0] + [s for s in line.s if s0 + 1e-4 < s < s1 - 1e-4] + [s1]
        P = [line.at(s)[0] for s in cuts]
        segn = []
        for a, b in zip(P, P[1:]):
            d = _n(b - a)
            segn.append(V(d[1], -d[0], 0))
        whole = line.closed and s1 - s0 > line.len - 1e-6
        cn = []
        for i in range(len(P)):                                             # joined corners: no notches between the pieces
            a = segn[i - 1] if i else (segn[-1] if whole else segn[0])
            b = segn[i] if i < len(segn) else (segn[0] if whole else segn[-1])
            v = a + b
            cn.append(v / max(v @ a, 0.6))
        for i in range(len(P) - 1):
            a, b, na, nb = P[i], P[i + 1], cn[i], cn[i + 1]
            q = [[p - n * 0.002 + Z * (z + e) for e in (-w / 2, w / 2)] + [p + n * t + Z * (z + e) for e in (-w / 2 + t * 0.4, w / 2 - t * 0.4)]
                 for p, n in ((a, na), (b, nb))]
            with self.m.sp(sum(q[0] + q[1]) / 8):
                self.m.quad(mat, q[0][2], q[1][2], q[1][3], q[0][3])        # top, then the two flanks
                self.m.quad(mat, q[0][0], q[1][0], q[1][2], q[0][2])
                self.m.quad(mat, q[0][3], q[1][3], q[1][1], q[0][1])
                if not whole and i == 0:
                    self.m.quad(mat, q[0][0], q[0][2], q[0][3], q[0][1])
                if not whole and i == len(P) - 2:
                    self.m.quad(mat, q[1][0], q[1][2], q[1][3], q[1][1])

    def seam(self, mat, line, s, z0, z1, w, t):
        """Raised strip along Z at one position of the outline."""
        p, n, tt = line.at(s)
        self.m.hullz(mat, [p + tt * a + n * b + Z * z for z in (z0, z1) for a, b in ((-w / 2, -0.004), (w / 2, -0.004), (-w / 2 + t * 0.4, t), (w / 2 - t * 0.4, t))])

    def grille(self, line, h, bars, r=0.004, mat=STEEL):
        """Bars across an opening made with skin(): h = (s0, s1, z0, z1)."""
        if self.far:
            return
        for i in range(bars):
            z = h[2] + (h[3] - h[2]) * (i + 0.5) / bars
            a, na, _ = line.at(h[0] + 1e-4)
            b, nb, _ = line.at(h[1] - 1e-4)
            self.m.beamz(mat, a - na * 0.006 + Z * z, b - nb * 0.006 + Z * z, r * 2, r * 2)


def K_bolts(m, mat, ctr, axis, r, n, size):
    R = K.rot_to(axis)
    for k in range(n):
        t = 2 * PI * (k + 0.5) / n
        m.cylz(mat, mat, np.asarray(ctr, float) + R @ V(math.cos(t) * r, 0, math.sin(t) * r), axis, size, size * 0.8, 6)


def rep(n, a=-0.5, b=0.5):
    """Middles of n equal pieces between a and b."""
    return [a + (b - a) * (i + 0.5) / n for i in range(n)]


def vent_valve(k, p, r, axis=Y, lamp=True):
    """Main vent: riser, bolted flange, mushroom cap on a yoke."""
    p, a = np.asarray(p, float), _n(axis)
    m = k.m
    m.cylz(HULL2, HULL2, p, a, r * 0.72, r * 0.7, k.sg(r, 8))
    k.flange(p + a * r * 0.55, a, r, r * 0.22)
    m.cylz(BRONZE, BRONZE, p + a * r * 1.0, a, r * 0.86, r * 0.18, k.sg(r, 8), r * 0.6)
    m.cylz(CHROME, CHROME, p + a * r * 1.1, a, r * 0.16, r * 0.5, 8)
