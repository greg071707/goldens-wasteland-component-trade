"""Small mesh toolkit for GW Oil Industry models: primitives, transforms, .gwm writer and an SE-style icon renderer.

Space Engineers model space: +X right, +Y up, -Z forward (the block's front). Units are metres.
"""
import math

import os
import numpy as np


# Smoothness: round primitives get at least enough segments that no edge along the circumference is longer than
# SMOOTH_EDGE metres (models are designed at large-grid size), capped at SMOOTH_MAX segments.
SMOOTH_EDGE = 0.095          # v0.10: was 0.11
SMOOTH_MAX = 72
SMOOTH_MIN_R, SMOOTH_MIN_SEG = 0.1, 16   # v0.10: round parts 10 cm across or more get at least 16 sides all round


def _seg(seg, r, ang=2 * math.pi, lo=None):
    need = int(math.ceil(abs(ang) * max(r, 0.0) / SMOOTH_EDGE))
    if r >= SMOOTH_MIN_R:
        need = max(need, int(math.ceil(SMOOTH_MIN_SEG * abs(ang) / (2 * math.pi))))
    full = max(3, int(round(SMOOTH_MAX * abs(ang) / (2 * math.pi))))
    return max(seg if lo is None else lo, min(need, full))


def _n(v):
    v = np.asarray(v, dtype=float)
    l = np.linalg.norm(v)
    return v / l if l > 1e-12 else v


def rot_to(axis):
    """3x3 matrix that turns +Y into the given axis."""
    a = _n(axis)
    y = np.array([0.0, 1.0, 0.0])
    if np.allclose(a, y):
        return np.eye(3)
    if np.allclose(a, -y):
        return np.diag([1.0, -1.0, -1.0])
    v = np.cross(y, a)
    s = np.linalg.norm(v)
    c = float(np.dot(y, a))
    k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + k + k @ k * ((1 - c) / (s * s))


def rot_axis(axis, ang):
    a = _n(axis)
    k = np.array([[0, -a[2], a[1]], [a[2], 0, -a[0]], [-a[1], a[0], 0]])
    return np.eye(3) + math.sin(ang) * k + (1 - math.cos(ang)) * (k @ k)


class Mesh:
    def __init__(self):
        self.parts = {}          # material -> [positions(list of 3), normals, tris]
        self.uv_scale = 0.5
        self.dummies = []        # (name, row1, row2, row3, translation) written as DUMMY lines
        self.uv = {}             # material -> {vertex index: (u, v)} for meshes taken from game models (else planar UVs)
        self.tg = {}             # material -> [primitive id per triangle] (used to separate coplanar faces)
        self._gid = 0
        self._depth = 0
        self._gmax = 0
        self.outward = {}        # primitive id -> "convex" (closed convex solid) | "normal" (stored normals point out):
                                 # faces of those are written one-sided

    # ---- low level
    def _alloc(self):
        self._gmax = max(self._gmax, self._gid) + 1
        return self._gmax

    def _part(self, mat):
        if mat not in self.parts:
            self.parts[mat] = [[], [], []]
        return self.parts[mat]

    def tri(self, mat, a, b, c, na=None, nb=None, nc=None):
        a, b, c = (np.asarray(x, dtype=float) for x in (a, b, c))
        fn = np.cross(b - a, c - a)
        if np.linalg.norm(fn) < 1e-12:
            return
        fn = _n(fn)
        na = fn if na is None else _n(na)
        nb = fn if nb is None else _n(nb)
        nc = fn if nc is None else _n(nc)
        P, N, T = self._part(mat)
        i = len(P)
        P += [a, b, c]
        N += [na, nb, nc]
        T.append((i, i + 1, i + 2))
        self._tag(mat, len(T), self._gid)

    def _tag(self, mat, ntri, gid):
        g = self.tg.setdefault(mat, [])
        while len(g) < ntri - 1:
            g.append(-1)
        g.append(gid)

    def quad(self, mat, a, b, c, d, na=None, nb=None, nc=None, nd=None):
        self.tri(mat, a, b, c, na, nb, nc)
        self.tri(mat, a, c, d, na, nc, nd)

    def merge(self, other, R=None, t=(0, 0, 0), s=1.0):
        R = np.eye(3) if R is None else np.asarray(R)
        t = np.asarray(t, dtype=float)
        self._gid = g0 = self._alloc()
        maxg = 0
        for mat, (P, N, T) in other.parts.items():
            Q = self._part(mat)
            base = len(Q[0])
            Q[0] += [R @ (np.asarray(p) * s) + t for p in P]
            Q[1] += [R @ np.asarray(n) for n in N]
            for k, (a, b, c) in enumerate(T):
                Q[2].append((a + base, b + base, c + base))
                og = other.tg.get(mat, [])
                gg = og[k] if k < len(og) and og[k] >= 0 else 0
                maxg = max(maxg, gg)
                self._tag(mat, len(Q[2]), g0 + gg)
            for i, uv in other.uv.get(mat, {}).items():
                self.uv.setdefault(mat, {})[i + base] = uv
        self._gid = g0 + maxg + 1
        self._gmax = max(self._gmax, self._gid)
        self.outward.update({g0 + g: r for g, r in getattr(other, "outward", {}).items()})
        return self

    def transformed(self, R=None, t=(0, 0, 0), s=1.0):
        return Mesh().merge(self, R, t, s)

    def bounds(self):
        pts = [p for P, N, T in self.parts.values() for p in P]
        a = np.array(pts)
        return a.min(0), a.max(0)

    def tri_count(self):
        return sum(len(T) for P, N, T in self.parts.values())

    # ---- primitives (all return self so calls chain)
    def box(self, mat, mn, mx):
        mn, mx = np.asarray(mn, float), np.asarray(mx, float)
        c = [np.array([mx[0] if i & 1 else mn[0], mx[1] if i & 2 else mn[1], mx[2] if i & 4 else mn[2]]) for i in range(8)]
        for q in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)):
            self.quad(mat, *[c[i] for i in q])
        return self

    def obox(self, mat, ctr, ax, ay, az):
        ctr, ax, ay, az = (np.asarray(v, float) for v in (ctr, ax, ay, az))
        c = [ctr + (ax if i & 1 else -ax) + (ay if i & 2 else -ay) + (az if i & 4 else -az) for i in range(8)]
        for q in ((0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)):
            self.quad(mat, *[c[i] for i in q])
        return self

    def beam(self, mat, a, b, w, h=None, up=(0, 1, 0)):
        """Square/rect bar from point a to point b."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        h = w if h is None else h
        d = b - a
        L = np.linalg.norm(d)
        if L < 1e-9:
            return self
        f = d / L
        u = np.asarray(up, float)
        if abs(np.dot(u, f)) > 0.95:
            u = np.array([1.0, 0, 0]) if abs(f[0]) < 0.9 else np.array([0, 0, 1.0])
        r = _n(np.cross(f, u))
        u = np.cross(r, f)
        return self.obox(mat, (a + b) / 2, f * L / 2, u * h / 2, r * w / 2)

    def frustum(self, side, cap0, cap1, base, axis, r0, r1, length, seg=24, smooth=True, a0=0.0, a1=2 * math.pi, face=None):
        """Cone/cylinder piece from base along axis; caps (material or None) at each end.
        face="out": an open piece whose inside never shows (written one-sided)."""
        R = rot_to(axis)
        base = np.asarray(base, float)
        seg = _seg(seg, max(r0, r1), a1 - a0)
        full = abs(a1 - a0 - 2 * math.pi) < 1e-6
        slope = (r0 - r1) / length if length else 0
        for i in range(seg):
            t0 = a0 + (a1 - a0) * i / seg
            t1 = a0 + (a1 - a0) * (i + 1) / seg
            def P(t, r, y):
                return base + R @ np.array([math.cos(t) * r, y, math.sin(t) * r])
            def Nn(t):
                return R @ _n([math.cos(t), slope, math.sin(t)])
            p00, p10, p11, p01 = P(t0, r0, 0), P(t1, r0, 0), P(t1, r1, length), P(t0, r1, length)
            if smooth:
                self.quad(side, p00, p01, p11, p10, Nn(t0), Nn(t0), Nn(t1), Nn(t1))
            else:
                self.quad(side, p00, p01, p11, p10)
            if cap0 and r0 > 0:
                self.tri(cap0, base, p00, p10)
            if cap1 and r1 > 0:
                self.tri(cap1, base + R @ np.array([0, length, 0]), p11, p01)
        return self

    def cyl(self, side, cap, base, axis, r, length, seg=24, smooth=True, face=None):
        return self.frustum(side, cap, cap, base, axis, r, r, length, seg, smooth, face=face)

    def hull(self, mat, pts):
        """Convex hull of points with flat outward normals."""
        from scipy.spatial import ConvexHull
        P = np.asarray(pts, float)
        h = ConvexHull(P)
        c = P.mean(0)
        for a, b, d in h.simplices:
            A, B, D = P[a], P[b], P[d]
            if np.dot(np.cross(B - A, D - A), A - c) < 0:
                B, D = D, B
            self.tri(mat, A, B, D)
        return self

    def bevel_box(self, mat, mn, mx, b):
        """Axis-aligned box with chamfered edges and corners (b = chamfer size)."""
        mn, mx = np.asarray(mn, float), np.asarray(mx, float)
        b = min(b, float(np.min(mx - mn)) * 0.45)
        pts = []
        for i in range(8):
            c = np.array([mx[k] if i >> k & 1 else mn[k] for k in range(3)])
            inward = np.array([-1.0 if i >> k & 1 else 1.0 for k in range(3)])
            for k in range(3):
                q = c + inward * b
                q[k] = c[k]
                pts.append(q)
        return self.hull(mat, pts)

    def bevel_obox(self, mat, ctr, ax, ay, az, b):
        """Oriented box (half axes ax, ay, az) with chamfered edges and corners (b = chamfer size)."""
        ctr = np.asarray(ctr, float)
        A = [np.asarray(v, float) for v in (ax, ay, az)]
        L = [float(np.linalg.norm(v)) for v in A]
        U = [v / l for v, l in zip(A, L)]
        b = min(b, min(L) * 0.9)
        pts = []
        for i in range(8):
            sg = [1.0 if i >> k & 1 else -1.0 for k in range(3)]
            for k in range(3):
                q = ctr.copy()
                for j in range(3):
                    q = q + U[j] * sg[j] * (L[j] if j == k else L[j] - b)
                pts.append(q)
        return self.hull(mat, pts)

    def prism(self, mat, pts, ctr, u, w, n, t):
        """Convex polygon pts [(a, b)] in the plane (ctr, u, w), extruded from ctr to ctr + n*t (a closed solid)."""
        ctr, u, w, n = (np.asarray(v, float) for v in (ctr, u, w, n))
        lo = [ctr + u * a + w * b for a, b in pts]
        hi = [p + n * t for p in lo]
        k = len(pts)
        for i in range(1, k - 1):
            self.tri(mat, lo[0], lo[i + 1], lo[i])
            self.tri(mat, hi[0], hi[i], hi[i + 1])
        for i in range(k):
            j = (i + 1) % k
            self.quad(mat, lo[i], lo[j], hi[j], hi[i])
        return self

    def slab(self, mat, ctr, u, w, n, hw, hh, t, b, base=0.0):
        """Plate with chamfered top edges (12 triangles): bottom rectangle at ctr + n*base with half sizes hw, hh
        along u, w; top face at + n*t, inset by b."""
        ctr, u, w, n = (np.asarray(v, float) for v in (ctr, u, w, n))
        b = max(0.0, min(b, hw * 0.45, hh * 0.45))
        c0, c1 = ctr + n * base, ctr + n * (base + t)
        sq = ((-1, -1), (1, -1), (1, 1), (-1, 1))
        B = [c0 + u * sx * hw + w * sy * hh for sx, sy in sq]
        T = [c1 + u * sx * (hw - b) + w * sy * (hh - b) for sx, sy in sq]
        self.quad(mat, *T)
        self.quad(mat, *B[::-1])
        for i in range(4):
            j = (i + 1) % 4
            self.quad(mat, B[i], B[j], T[j], T[i])
        return self

    def ccyl(self, side, cap, base, axis, r, length, b, seg=24):
        """Cylinder with chamfered rims (b = chamfer size)."""
        a = _n(axis)
        base = np.asarray(base, float)
        b = min(b, r * 0.4, length * 0.4)
        self.frustum(side, cap, None, base, a, r - b, r, b, seg)
        self.frustum(side, None, None, base + a * b, a, r, r, length - 2 * b, seg)
        self.frustum(side, None, cap, base + a * (length - b), a, r, r - b, b, seg)
        return self

    def tube(self, mat, base, axis, r_out, r_in, length, seg=24):
        """Hollow tube with ring ends."""
        self.frustum(mat, None, None, base, axis, r_out, r_out, length, seg)
        self.frustum(mat, None, None, base, axis, r_in, r_in, length, seg)
        self.ring(mat, base, axis, r_in, r_out, seg)
        self.ring(mat, np.asarray(base, float) + _n(axis) * length, axis, r_in, r_out, seg)
        return self

    def ring(self, mat, ctr, axis, r_in, r_out, seg=24):
        seg = _seg(seg, r_out)
        R = rot_to(axis)
        ctr = np.asarray(ctr, float)
        for i in range(seg):
            t0, t1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
            P = lambda t, r: ctr + R @ np.array([math.cos(t) * r, 0, math.sin(t) * r])
            self.quad(mat, P(t0, r_in), P(t1, r_in), P(t1, r_out), P(t0, r_out))
        return self

    def dome(self, mat, ctr, axis, r, height=None, seg=24, rings=8):
        """Ellipsoidal head (half ellipsoid) bulging along axis from ctr."""
        h = r if height is None else height
        seg = _seg(seg, r)
        rings = max(rings, int(math.ceil(seg / 4)))
        R = rot_to(axis)
        ctr = np.asarray(ctr, float)
        for j in range(rings):
            p0, p1 = (math.pi / 2) * j / rings, (math.pi / 2) * (j + 1) / rings
            for i in range(seg):
                t0, t1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
                def P(t, p):
                    return ctr + R @ np.array([math.cos(t) * math.cos(p) * r, math.sin(p) * h, math.sin(t) * math.cos(p) * r])
                def Nn(t, p):
                    return R @ _n([math.cos(t) * math.cos(p) / r, math.sin(p) / h, math.sin(t) * math.cos(p) / r])
                self.quad(mat, P(t0, p0), P(t0, p1), P(t1, p1), P(t1, p0), Nn(t0, p0), Nn(t0, p1), Nn(t1, p1), Nn(t1, p0))
        return self

    def sphere(self, mat, ctr, r, seg=16):
        self.dome(mat, ctr, (0, 1, 0), r, r, seg, seg // 2)
        self.dome(mat, ctr, (0, -1, 0), r, r, seg, seg // 2)
        return self

    def torus_arc(self, mat, ctr, axis, start_dir, R_major, r_minor, ang, seg=12, tseg=12):
        """Pipe elbow: arc of a torus around axis, starting along start_dir from ctr, sweeping ang radians."""
        ax = _n(axis)
        s = _n(start_dir)
        ctr = np.asarray(ctr, float)
        seg = _seg(seg, R_major + r_minor, ang)
        tseg = _seg(tseg, r_minor)
        for i in range(seg):
            a0, a1 = ang * i / seg, ang * (i + 1) / seg
            c0 = ctr + rot_axis(ax, a0) @ s * R_major
            c1 = ctr + rot_axis(ax, a1) @ s * R_major
            d0 = rot_axis(ax, a0) @ s
            d1 = rot_axis(ax, a1) @ s
            for j in range(tseg):
                b0, b1 = 2 * math.pi * j / tseg, 2 * math.pi * (j + 1) / tseg
                def P(c, d, b):
                    n = math.cos(b) * d + math.sin(b) * ax
                    return c + n * r_minor, n
                (q00, n00), (q01, n01) = P(c0, d0, b0), P(c0, d0, b1)
                (q10, n10), (q11, n11) = P(c1, d1, b0), P(c1, d1, b1)
                self.quad(mat, q00, q10, q11, q01, n00, n10, n11, n01)
        return self

    def pipe(self, mat, pts, r, bend=None, seg=12, flange_mat=None):
        """Pipe through points with smooth elbows (bend radius defaults to 2r)."""
        pts = [np.asarray(p, float) for p in pts]
        bend = 2.0 * r if bend is None else bend
        # trim straight runs at the corners and add torus elbows
        starts, ends = [pts[0]], []
        for k in range(1, len(pts) - 1):
            a, b, c = pts[k - 1], pts[k], pts[k + 1]
            d1, d2 = _n(b - a), _n(c - b)
            cosang = float(np.clip(np.dot(d1, d2), -1, 1))
            ang = math.acos(cosang)
            if ang < 1e-3:
                ends.append(b); starts.append(b)
                continue
            trim = bend * math.tan(ang / 2)
            p_in, p_out = b - d1 * trim, b + d2 * trim
            ends.append(p_in); starts.append(p_out)
            ax = _n(np.cross(d1, d2))
            side = _n(np.cross(ax, d1))       # from elbow centre towards p_in is -side
            ctr = p_in + side * bend
            self.torus_arc(mat, ctr, ax, -side, bend, r, ang, max(4, int(ang / 0.13)), seg)
        ends.append(pts[-1])
        for s, e in zip(starts, ends):
            L = np.linalg.norm(e - s)
            if L > 1e-6:
                self.cyl(mat, None, s, e - s, r, L, seg, face="out")
        if flange_mat:
            for p, q in ((pts[0], pts[1]), (pts[-1], pts[-2])):
                d = _n(p - q)
                self.cyl(flange_mat, flange_mat, p - d * r * 0.4, d, r * 1.6, r * 0.4, seg)
        return self

    def handwheel(self, mat, ctr, axis, r, seg=16):
        self.torus_arc(mat, ctr, axis, rot_to(axis) @ np.array([1.0, 0, 0]), r, r * 0.12, 2 * math.pi, seg, 8)
        R = rot_to(axis)
        for k in range(3):
            t = 2 * math.pi * k / 3
            d = R @ np.array([math.cos(t), 0, math.sin(t)])
            self.beam(mat, ctr, np.asarray(ctr) + d * r, r * 0.12)
        return self

    def ladder(self, mat, base, up_len, width, out_dir, rung=0.3, bar=0.04, cage=None):
        """Vertical ladder at base (bottom centre), rails along +Y, rungs along the width direction (perp to out_dir)."""
        base = np.asarray(base, float)
        o = _n(out_dir)
        w = _n(np.cross(o, [0, 1, 0]))
        for s in (-1, 1):
            self.beam(mat, base + w * s * width / 2, base + w * s * width / 2 + np.array([0, up_len, 0]), bar)
        n = int(up_len / rung)
        for k in range(1, n + 1):
            y = np.array([0, k * rung, 0])
            self.beam(mat, base + y - w * width / 2, base + y + w * width / 2, bar * 0.7)
        if cage:
            # safety cage hoops and verticals, starting 2.2 m up
            y0 = min(2.2, up_len * 0.3)
            ctr = base + o * cage
            k = 0
            y = y0
            while y <= up_len:
                self.torus_arc(mat, ctr + np.array([0, y, 0]), (0, 1, 0), -w, cage, bar * 0.4, math.pi, 10, 6)
                y += 0.9
            for t in (0.25, 0.5, 0.75):
                ang = math.pi * t
                d = math.cos(ang) * -w + math.sin(ang) * o
                p = ctr + d * cage
                self.beam(mat, p + np.array([0, y0, 0]), p + np.array([0, up_len, 0]), bar * 0.6)
        return self

    def railing(self, mat, pts, h=1.0, post=0.04, closed=False):
        pts = [np.asarray(p, float) for p in pts]
        segs = list(zip(pts, pts[1:] + ([pts[0]] if closed else [])))
        for a, b in segs:
            L = np.linalg.norm(b - a)
            n = max(1, int(L / 1.2))
            for k in range(n + 1):
                p = a + (b - a) * k / n
                self.beam(mat, p, p + np.array([0, h, 0]), post)
            for f in (0.5, 1.0):
                self.beam(mat, a + np.array([0, h * f, 0]), b + np.array([0, h * f, 0]), post * 0.8)
        return self

    def round_platform(self, deck, rail, ctr, r_in, r_out, a0=0, a1=2 * math.pi, seg=32, h=1.0):
        ctr = np.asarray(ctr, float)
        n = max(4, int(seg * (a1 - a0) / (2 * math.pi)))
        for i in range(n):
            t0, t1 = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n
            P = lambda t, r, y=0: ctr + np.array([math.cos(t) * r, y, math.sin(t) * r])
            self.quad(deck, P(t0, r_in), P(t0, r_out), P(t1, r_out), P(t1, r_in))
            self.quad(deck, P(t0, r_in, -0.08), P(t1, r_in, -0.08), P(t1, r_out, -0.08), P(t0, r_out, -0.08))
            self.quad(deck, P(t0, r_out), P(t0, r_out, -0.08), P(t1, r_out, -0.08), P(t1, r_out))
        pts = [ctr + np.array([math.cos(a0 + (a1 - a0) * i / n) * r_out * 0.97, 0, math.sin(a0 + (a1 - a0) * i / n) * r_out * 0.97]) for i in range(n + 1)]
        self.railing(rail, pts, h, 0.04, closed=False)
        return self

    def bolts_ring(self, mat, ctr, axis, r, n, size):
        R = rot_to(axis)
        for k in range(n):
            t = 2 * math.pi * k / n
            p = np.asarray(ctr, float) + R @ np.array([math.cos(t) * r, 0, math.sin(t) * r])
            self.cyl(mat, mat, p, axis, size, size * 0.8, 6, smooth=False)
        return self

    def fins(self, mat, base, axis, r, length, n, depth, thick):
        """Cooling fins around a cylinder (electric motor look)."""
        R = rot_to(axis)
        base = np.asarray(base, float)
        for k in range(n):
            t = 2 * math.pi * k / n
            d = R @ np.array([math.cos(t), 0, math.sin(t)])
            ctr = base + _n(axis) * length / 2 + d * (r + depth / 2)
            tang = R @ np.array([-math.sin(t), 0, math.cos(t)])
            self.obox(mat, ctr, d * depth / 2, _n(axis) * length / 2, tang * thick / 2)
        return self


# ---------------------------------------------------------------------------------------------------------------- output

TWO_SIDED = {"GenericGlass", "GlassOutside", "GratingMetallic", "Grating"}


def game_tris(mesh, uv_scale=0.5, one_sided=True, meta=False):
    """The triangles exactly as write_gwm writes them: yields (mat, [(p, n, uv)] * 3 in written order, gid)
    (meta=True: (mat, tri, gid, triangle index, side)). Sides listed in mesh.hidden {(mat, index, side)} are faces
    found completely covered by a face a few millimetres in front of them (see separate) and are not written.
    Faces of closed convex primitives and back-to-back coplanar faces come out one-sided (outward); everything else
    double-sided (two triangles). Winding follows the game: seen from the side its normal points to, a triangle runs
    clockwise ((b-a)x(c-a) points away from the viewer)."""
    outward = getattr(mesh, "outward", {}) if one_sided else {}
    convex = {g for g, r in outward.items() if r == "convex"}
    cen = {}
    if convex:                                    # centre of every closed convex primitive
        for mat, (P, N, T) in mesh.parts.items():
            g = mesh.tg.get(mat, [])
            for k, (a, b, c) in enumerate(T):
                gid = g[k] if k < len(g) else -1
                if gid in convex:
                    cs = cen.setdefault(gid, [np.zeros(3), 0])
                    cs[0] = cs[0] + P[a] + P[b] + P[c]; cs[1] += 3
    for mat, (P, N, T) in mesh.parts.items():
        g = mesh.tg.get(mat, [])
        for ti, (a, b, c) in enumerate(T):
            tri = []
            UV = mesh.uv.get(mat, {})
            fraw = np.cross(P[b] - P[a], P[c] - P[a])
            fl = np.linalg.norm(fraw)
            nsum = np.asarray(N[a]) + N[b] + N[c]
            agree = fraw @ nsum >= 0                  # stored winding vs stored normals
            fns = fraw / fl if fl > 1e-12 else np.asarray(N[a], float)
            if fns @ nsum < 0:
                fns = -fns
            for i in (a, b, c):
                p, n = P[i], N[i]
                if i in UV:
                    tri.append((p, n, UV[i]))
                    continue
                # planar UVs from the triangle's face direction, oriented like a viewer outside that face sees it:
                # texture right = viewer's right, texture down (+v in DirectX) = world down on side faces
                fn = fns
                ab = np.abs(fn)
                if ab[0] >= ab[1] and ab[0] >= ab[2]:
                    uv = (-p[2] if fn[0] > 0 else p[2], -p[1])
                elif ab[2] >= ab[1]:
                    uv = (p[0] if fn[2] > 0 else -p[0], -p[1])
                else:
                    uv = (p[0], p[2] if fn[1] > 0 else -p[2])
                tri.append((p, n, (uv[0] * uv_scale, uv[1] * uv_scale)))
            only = getattr(mesh, "single", {}).get((mat, ti))       # +1/-1: keep the face whose normal is +/- the winding normal
            gid = g[ti] if ti < len(g) else -1
            rule = outward.get(gid) if mat not in TWO_SIDED else None
            if not only and rule == "convex" and gid in cen and fl > 1e-12:
                cs = cen[gid]
                d = (P[a] + P[b] + P[c]) / 3 - cs[0] / cs[1]
                dd = fraw @ d
                if abs(dd) > 1e-9 * fl:
                    only = 1 if dd > 0 else -1
            if only:
                sides = (only if agree else -only,)                     # relative to the stored vertex normals
            elif rule == "normal":
                sides = (1,)
            else:
                sides = (1, -1)
            hidden = getattr(mesh, "hidden", None)
            for side in sides:
                if hidden and (mat, ti, side) in hidden:
                    continue
                # game winding (checked on vanilla meshes): a front face's (b-a)x(c-a) points against its normal
                same = agree if side == 1 else not agree
                order = (0, 2, 1) if same else (0, 1, 2)
                out = [(tri[k][0], tri[k][1] * side, tri[k][2]) for k in order]
                yield (mat, out, gid, ti, side) if meta else (mat, out, gid)


def write_gwm(mesh, path, source="-", uv_scale=0.5, one_sided=True):
    """Write the text format read by oilmod/modelmaker (triangles from game_tris: same winding rules)."""
    lines = ["SOURCE " + source]
    if getattr(mesh, "nosrcports", False):
        lines.append("NOSRCPORTS")
    for d in getattr(mesh, "dummies", []):
        name, r1, r2, r3, t = d[:5]
        data = d[5] if len(d) > 5 else {}
        lines.append("DUMMY " + name + " " + " ".join("%.5f" % v for v in list(r1) + list(r2) + list(r3) + list(t)) +
                     "".join(" %s=%s" % kv for kv in data.items()))
    vi = 0
    bymat = {mat: [] for mat in mesh.parts}       # every material keeps its "M" line, in the same order as before
    for mat, tri, gid in game_tris(mesh, uv_scale, one_sided):
        bymat[mat].append(tri)
    for mat, tris in bymat.items():
        lines.append("M " + mat)
        for tri in tris:
            for p, nn, uv in tri:
                lines.append("V %.5f %.5f %.5f %.4f %.4f %.4f %.4f %.4f" % (p[0], p[1], p[2], nn[0], nn[1], nn[2], uv[0], uv[1]))
            lines.append("T %d %d %d" % (vi, vi + 1, vi + 2))
            vi += 3
    with open(path, "w") as f:
        f.write("\n".join(lines) + "\n")
    return vi


def settle_inside(mesh, half, margin=0.002, max_push=0.12, min_scale=0.88):
    """v0.14: pull parts that poke out of the block's box back inside it, so they don't clip into the next block.
    Pieces are separate connected parts (welded by position across materials). A piece that sticks out on one side is
    moved in by its overhang (up to max_push); one that sticks out on both sides of an axis is squeezed about its middle
    along that axis (to no less than min_scale). Returns (pieces fixed, worst overhang left in metres)."""
    half = np.asarray(half, float) - margin
    refs, pts = [], []
    for mat, (P, N, T) in mesh.parts.items():
        for i in range(len(P)):
            refs.append((mat, i)); pts.append(P[i])
    if not pts:
        return 0, 0.0
    A = np.asarray(pts, float)
    key = np.round(A / 1e-3).astype(np.int64)
    _, inv = np.unique(key, axis=0, return_inverse=True)
    inv = inv.reshape(-1)
    base, rows, cols = 0, [], []
    off = {}
    for mat, (P, N, T) in mesh.parts.items():
        off[mat] = base
        for a, b, c in T:
            rows += [inv[base + a], inv[base + b]]; cols += [inv[base + b], inv[base + c]]
        base += len(P)
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    n = int(inv.max()) + 1
    _, lab = connected_components(coo_matrix((np.ones(len(rows)), (rows, cols)), shape=(n, n)), directed=False)
    vl = lab[inv]
    fixed = 0
    for c in np.unique(vl[np.any(np.abs(A) > half + 1e-6, axis=1)]):
        idx = np.where(vl == c)[0]
        Q = A[idx]
        lo, hi = Q.min(0), Q.max(0)
        new = Q.copy()
        ok = True
        for ax in range(3):
            o_hi, o_lo = hi[ax] - half[ax], -half[ax] - lo[ax]
            if o_hi <= 0 and o_lo <= 0:
                continue
            if o_hi > 0 and o_lo > 0:
                sc = (2 * half[ax]) / (hi[ax] - lo[ax])
                if sc < min_scale:
                    ok = False; break
                mid = (hi[ax] + lo[ax]) / 2
                new[:, ax] = (new[:, ax] - mid) * sc          # the piece now spans the box exactly on this axis
            else:
                push = -o_hi if o_hi > 0 else o_lo
                if abs(push) > max_push:
                    ok = False; break
                new[:, ax] += push
                if new[:, ax].min() < -half[ax] - 1e-6 or new[:, ax].max() > half[ax] + 1e-6:
                    ok = False; break
        if not ok:
            continue
        for j, k in enumerate(idx):
            mat, i = refs[k]
            mesh.parts[mat][0][i] = new[j]
        A[idx] = new
        fixed += 1
    left = float(np.max(np.abs(A) - half - margin)) if len(A) else 0.0
    return fixed, max(0.0, left)


def construction_stage(mesh, frac, scaffold_mat, half_extent):
    """Build-progress model: triangles whose centre is below frac of the height, plus a scaffold frame."""
    mn, mx = mesh.bounds()
    cut = mn[1] + (mx[1] - mn[1]) * frac
    out = Mesh()
    # Whole parts (primitives) go in or out together, by the height of their middle. v0.13: before, single triangles
    # were cut, which left half quads as long dark spikes and open, see-through shells on the build stages.
    acc = {}
    for mat, (P, N, T) in mesh.parts.items():
        g = mesh.tg.get(mat, [])
        for k, (a, b, c) in enumerate(T):
            gid = g[k] if k < len(g) and g[k] > 0 else None
            if gid is None:
                continue
            lo, hi = acc.get(gid, (np.inf, -np.inf))
            ys = (P[a][1], P[b][1], P[c][1])
            acc[gid] = (min(lo, *ys), max(hi, *ys))
    keep_gid = {gid for gid, (lo, hi) in acc.items() if (lo + hi) / 2 <= cut}
    for mat, (P, N, T) in mesh.parts.items():          # keep primitive ids so one-sided faces stay one-sided
        g = mesh.tg.get(mat, [])
        for k, (a, b, c) in enumerate(T):
            gid = g[k] if k < len(g) and g[k] > 0 else None
            if (gid in keep_gid) if gid is not None else ((P[a][1] + P[b][1] + P[c][1]) / 3 <= cut):
                Q = out._part(mat)
                i = len(Q[0])
                Q[0] += [P[a], P[b], P[c]]
                Q[1] += [N[a], N[b], N[c]]
                Q[2].append((i, i + 1, i + 2))
                out._tag(mat, len(Q[2]), g[k] if k < len(g) and g[k] >= 0 else 0)
    out.outward = dict(getattr(mesh, "outward", {}))
    out._gid = out._gmax = max([max(v) for v in mesh.tg.values() if v] + [0]) + 1
    hx, hy, hz = half_extent
    w = min(hx, hy, hz) * 0.04
    corners = [(sx * hx * 0.97, sz * hz * 0.97) for sx in (-1, 1) for sz in (-1, 1)]
    for x, z in corners:
        out.beam(scaffold_mat, (x, -hy, z), (x, -hy + 2 * hy * max(frac, 0.3), z), w)
    for y in np.arange(-hy, -hy + 2 * hy * max(frac, 0.3) + 1e-6, max(hy * 0.5, 0.2)):
        for (x0, z0), (x1, z1) in (((-hx, -hz), (hx, -hz)), ((hx, -hz), (hx, hz)), ((hx, hz), (-hx, hz)), ((-hx, hz), (-hx, -hz))):
            out.beam(scaffold_mat, (x0 * 0.97, y, z0 * 0.97), (x1 * 0.97, y, z1 * 0.97), w * 0.8)
    return out


# ---------------------------------------------------------------------------------------------------------------- icons

def render_icon(mesh, colors, size=256, ss=3, yaw=-35.0, pitch=28.0, light=None, cull=False):
    """SE-style build-menu icon: the model seen from front-left and above, soft studio light, transparent background.

    colors: material -> (r, g, b, specular 0..1)
    """
    from PIL import Image
    S = size * ss
    tris, cols, nrms = [], [], []
    for mat, (P, N, T) in mesh.parts.items():
        col = colors.get(mat, (150, 150, 150, 0.3))
        for a, b, c in T:
            tris.append((P[a], P[b], P[c]))
            nrms.append((N[a], N[b], N[c]))
            cols.append(col)
    if not tris:
        return Image.new("RGBA", (size, size))
    tris = np.array(tris)          # (n,3,3)
    nrms = np.array(nrms)
    cols = np.array(cols, dtype=float)
    # camera: model front is -Z. Look from front-left-top towards +Z.
    yw, pt = math.radians(yaw), math.radians(pitch)
    Ry = np.array([[math.cos(yw), 0, math.sin(yw)], [0, 1, 0], [-math.sin(yw), 0, math.cos(yw)]])
    Rx = np.array([[1, 0, 0], [0, math.cos(pt), math.sin(pt)], [0, -math.sin(pt), math.cos(pt)]])   # tilt so we look down on the top
    V = Rx @ Ry
    v = tris @ V.T                  # view space; camera looks along +Z, model front (-Z) faces camera
    vn = nrms @ V.T
    mn = v.reshape(-1, 3).min(0)
    mx = v.reshape(-1, 3).max(0)
    span = max(mx[0] - mn[0], mx[1] - mn[1])
    scale = S * 0.86 / span
    cx, cy = (mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2
    sx = (cx - v[:, :, 0]) * scale + S / 2   # camera looks along +Z: screen right is -X
    sy = S / 2 - (v[:, :, 1] - cy) * scale
    sz = v[:, :, 2]
    zbuf = np.full((S, S), np.inf)
    img = np.zeros((S, S, 3))
    alpha = np.zeros((S, S))
    L1 = _n(light if light is not None else (-0.45, 0.75, -0.5))     # key light (view space), upper left front
    L2 = _n((0.7, 0.2, -0.3))                                       # fill from the right
    view = np.array([0, 0, -1.0])
    H1 = _n(L1 + view)
    if cull:      # game rule: a face is drawn only when its (b-a)x(c-a) points away from the camera (camera at -Z)
        cz = np.cross(v[:, 1] - v[:, 0], v[:, 2] - v[:, 0])[:, 2]
        keep = cz > 0
        tris, nrms, cols, v, vn, sx, sy, sz = tris[keep], nrms[keep], cols[keep], v[keep], vn[keep], sx[keep], sy[keep], sz[keep]
    for i in range(len(tris)):
        x0, x1 = int(max(0, math.floor(sx[i].min()))), int(min(S - 1, math.ceil(sx[i].max())))
        y0, y1 = int(max(0, math.floor(sy[i].min()))), int(min(S - 1, math.ceil(sy[i].max())))
        if x1 < x0 or y1 < y0:
            continue
        ax, ay, bx, by, qx, qy = sx[i, 0], sy[i, 0], sx[i, 1], sy[i, 1], sx[i, 2], sy[i, 2]
        den = (by - qy) * (ax - qx) + (qx - bx) * (ay - qy)
        if abs(den) < 1e-9:
            continue
        X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        w0 = ((by - qy) * (X - qx) + (qx - bx) * (Y - qy)) / den
        w1 = ((qy - ay) * (X - qx) + (ax - qx) * (Y - qy)) / den
        w2 = 1 - w0 - w1
        inside = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
        if not inside.any():
            continue
        z = w0 * sz[i, 0] + w1 * sz[i, 1] + w2 * sz[i, 2]
        zb = zbuf[y0:y1 + 1, x0:x1 + 1]
        m = inside & (z < zb)
        if not m.any():
            continue
        n = w0[..., None] * vn[i, 0] + w1[..., None] * vn[i, 1] + w2[..., None] * vn[i, 2]
        n = n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9)
        if np.dot(n[m].mean(0), view) < 0:            # back face: flip so double-sided shading works
            pass
        nf = n if cull else np.where((n @ view)[..., None] < 0, -n, n)   # face the camera (cull: show normals as written)
        d1 = np.clip(nf @ L1, 0, 1)
        d2 = np.clip(nf @ L2, 0, 1)
        spec = np.clip(nf @ H1, 0, 1) ** 24 * cols[i, 3]
        rim = (1 - np.clip(nf @ view, 0, 1)) ** 3 * 0.25
        base = cols[i, :3] / 255.0
        shade = 0.32 + 0.62 * d1 + 0.22 * d2
        c = base[None, None, :] * shade[..., None] + (spec + rim)[..., None] * 0.9
        zb[m] = z[m]
        img[y0:y1 + 1, x0:x1 + 1][m] = c[m]
        alpha[y0:y1 + 1, x0:x1 + 1][m] = 1.0
    # simple ambient occlusion from depth: darken pixels much farther than their neighbourhood
    try:
        from scipy.ndimage import minimum_filter
        zf = np.where(np.isinf(zbuf), np.nan, zbuf)
        near = minimum_filter(np.nan_to_num(zf, nan=1e9), size=max(3, S // 40))
        occl = np.clip((np.nan_to_num(zf, nan=0) - near) / (span * 0.25), 0, 1)
        img *= (1 - 0.35 * occl)[..., None]
    except Exception:
        pass
    rgba = np.dstack([np.clip(img, 0, 1) * 255, alpha * 255]).astype(np.uint8)
    im = Image.fromarray(rgba, "RGBA").resize((size, size), Image.LANCZOS)
    return im


def read_gwm(path):
    """Load a .gwm text mesh (ours or a vanilla mesh dump) into a Mesh (single-sided as stored)."""
    m = Mesh()
    mat, V = None, []
    for line in open(path, encoding="utf-8", errors="replace"):
        p = line.split()
        if not p:
            continue
        if p[0] == "M":
            mat = p[1]
        elif p[0] == "V":
            V.append([float(x) for x in p[1:9]])
        elif p[0] == "T":
            a, b, c = (V[int(i)] for i in p[1:4])
            P, N, T = m._part(mat)
            i = len(P)
            for k, v in enumerate((a, b, c)):
                P.append(np.array(v[:3]))
                N.append(np.array(v[3:6]))
                if len(v) >= 8:
                    m.uv.setdefault(mat, {})[i + k] = (v[6], v[7])
            T.append((i, i + 1, i + 2))
    return m


# ---------------------------------------------------------------------------------- primitive ids + coplanar fix

def _arg(a, k, i, name, d=None):
    return k[name] if name in k else (a[i] if len(a) > i else d)


def _rule_frustum(a, k):
    full = abs(_arg(a, k, 11, "a1", 2 * math.pi) - _arg(a, k, 10, "a0", 0.0) - 2 * math.pi) < 1e-6
    if full and (_arg(a, k, 1, "cap0") is not None or _arg(a, k, 5, "r0", 1) <= 0) and (_arg(a, k, 2, "cap1") is not None or _arg(a, k, 6, "r1", 1) <= 0):
        return "convex"
    return "normal" if k.get("face") == "out" and _arg(a, k, 9, "smooth", True) else None


def _rule_cyl(a, k):
    if _arg(a, k, 1, "cap") is not None:
        return "convex"
    return "normal" if k.get("face") == "out" and _arg(a, k, 7, "smooth", True) else None


_RULES = {"box": "convex", "obox": "convex", "bevel_box": "convex", "bevel_obox": "convex", "hull": "convex", "slab": "convex",
          "beam": "convex", "prism": "convex", "torus_arc": "normal", "dome": "normal",
          "cyl": _rule_cyl, "frustum": _rule_frustum,
          "ccyl": lambda a, k: "convex" if _arg(a, k, 1, "cap") is not None else None}


def _wrap(fn):
    rule0 = _RULES.get(fn.__name__)

    def w(self, *a, **k):
        rule = rule0(a, k) if callable(rule0) else rule0
        top = self._depth == 0
        saved = None
        if top:
            self._gid = self._alloc()
        elif rule:                         # a solid inside a composite part gets its own id (and one-sided faces)
            saved = self._gid
            self._gid = self._alloc()
        self._depth += 1
        try:
            return fn(self, *a, **k)
        finally:
            self._depth -= 1
            if rule and (top or saved is not None):
                self.outward[self._gid] = rule
            if saved is not None:
                self._gid = saved
    w.__name__ = fn.__name__
    w.__doc__ = fn.__doc__
    return w


for _name, _fn in list(vars(Mesh).items()):
    if callable(_fn) and not _name.startswith("_") and _name not in ("merge", "transformed", "bounds", "tri_count"):
        setattr(Mesh, _name, _wrap(_fn))


def _tri_sep(A, B, eps=2e-4):
    """2D triangles A, B (3x2): True if they do NOT overlap with positive area."""
    for T in (A, B):
        for i in range(3):
            e = T[(i + 1) % 3] - T[i]
            ax = np.array([-e[1], e[0]])
            pa, pb = A @ ax, B @ ax
            L = np.linalg.norm(ax) or 1
            if pa.max() <= pb.min() + eps * L or pb.max() <= pa.min() + eps * L:
                return True
    return False


def _clash_pairs(mesh):
    """Overlapping coplanar triangles of different primitives. Returns [(ti, tj)] with tri records
    (gid, mat, k, n, outward n, verts), ti from the earlier primitive."""
    tris, cen = [], {}
    for mat, (P, N, T) in mesh.parts.items():
        g = mesh.tg.get(mat, [])
        for k, (a, b, c) in enumerate(T):
            gid = g[k] if k < len(g) else -1
            if gid < 0:
                continue
            for i in (a, b, c):
                cs = cen.setdefault(gid, [np.zeros(3), 0])
                cs[0] = cs[0] + P[i]; cs[1] += 1
    for mat, (P, N, T) in mesh.parts.items():
        g = mesh.tg.get(mat, [])
        for k, (a, b, c) in enumerate(T):
            gid = g[k] if k < len(g) else -1
            if gid < 0:
                continue
            V = np.array([P[a], P[b], P[c]])
            n = np.cross(V[1] - V[0], V[2] - V[0])
            ln = np.linalg.norm(n)
            if ln < 1e-9:
                continue
            n = n / ln
            ctr = cen[gid][0] / cen[gid][1]
            side = 1 if (V.mean(0) - ctr) @ n >= -1e-6 else -1
            vn = np.mean([N[a], N[b], N[c]], axis=0)
            if np.linalg.norm(vn) > 0.5 and abs(vn @ n) > 0.3 and abs((V.mean(0) - ctr) @ n) < 1e-3:
                side = 1 if vn @ n > 0 else -1
            tris.append((gid, mat, k, n, n * side, V, float(n @ V[0]), a in mesh.uv.get(mat, {})))
    groups = {}
    for t in tris:
        n = t[3]
        sg = 1
        for comp in n:
            if abs(comp) > 1e-6:
                sg = 1 if comp > 0 else -1
                break
        groups.setdefault(tuple(np.round(n * sg, 3)) + (round(t[6] * sg / 0.003),), []).append(t)
    out = []
    for key, ts in groups.items():
        if len({t[0] for t in ts}) < 2:
            continue
        ts.sort(key=lambda t: t[0])
        n0 = np.array(key[:3]); n0 = n0 / np.linalg.norm(n0)
        u = np.cross(n0, [1, 0, 0] if abs(n0[0]) < 0.9 else [0, 1, 0]); u /= np.linalg.norm(u)
        v = np.cross(n0, u)
        P2 = [np.column_stack([t[5] @ u, t[5] @ v]) for t in ts]
        bb = [(p.min(0), p.max(0)) for p in P2]
        for j in range(len(ts)):
            for i in range(j):
                if ts[i][0] == ts[j][0]:
                    continue
                if (bb[i][0] >= bb[j][1] - 1e-4).any() or (bb[j][0] >= bb[i][1] - 1e-4).any():
                    continue
                if ts[i][1] == ts[j][1] and ts[i][4] @ ts[j][4] > 0 and not ts[i][7] and not ts[j][7]:
                    continue                      # same material, same planar UVs: identical pixels, no flicker
                if _tri_sep(P2[i], P2[j]):
                    continue
                out.append((ts[i], ts[j]))
    return out


def fix_coplanar(mesh, half=None, step=0.004, rounds=4):
    """Overlapping coplanar faces of different primitives flicker in game (faces are written double-sided).
    Back-to-back faces (a box sitting on another): both are written one-sided, facing out of their own primitive.
    Same-facing faces (a plate or stripe flush on a face): the later primitive moves a few mm out, once."""
    moved = {}
    for _ in range(rounds):
        shift = {}
        for ti, tj in _clash_pairs(mesh):
            if ti[4] @ tj[4] < 0:
                continue
            dj = tj[4] * step
            if tj[0] not in shift and (tj[0] not in moved or moved[tj[0]] @ dj > 0):
                shift[tj[0]] = dj
            elif ti[0] not in shift and (ti[0] not in moved or moved[ti[0]] @ -ti[4] > 0):
                shift[ti[0]] = -ti[4] * step
        if not shift:
            break
        for mat, (P, N, T) in mesh.parts.items():
            g = mesh.tg.get(mat, [])
            done = set()
            for k, (a, b, c) in enumerate(T):
                gid = g[k] if k < len(g) else -1
                if gid not in shift:
                    continue
                for i in (a, b, c):
                    if i in done:
                        continue
                    done.add(i)
                    p = P[i] + shift[gid]
                    if half is not None and (np.abs(p) > np.asarray(half) + 1e-4).any():
                        p = P[i] - shift[gid]
                    P[i] = p
        for k, v in shift.items():
            moved[k] = moved.get(k, 0) + v
    single = getattr(mesh, "single", {})
    solid = _gid_tris(mesh)
    for ti, tj in _clash_pairs(mesh):
        for t in (ti, tj):
            side = _outward_side(solid.get(t[0]), t[5], t[3])
            if side:                      # only when the primitive is closed and the side is certain
                single[(t[1], t[2])] = side
    mesh.single = single
    return len(moved), len(single)


def _gid_tris(mesh):
    out = {}
    for mat, (P, N, T) in mesh.parts.items():
        g = mesh.tg.get(mat, [])
        for k, (a, b, c) in enumerate(T):
            gid = g[k] if k < len(g) else -1
            if gid >= 0:
                out.setdefault(gid, []).append((P[a], P[b], P[c]))
    return {k: np.array(v, float) for k, v in out.items()}


def _ray_hits(TR, o, d):
    """Number of distinct hit distances of ray o + s*d (s > 0) with triangles TR (n,3,3)."""
    e1 = TR[:, 1] - TR[:, 0]
    e2 = TR[:, 2] - TR[:, 0]
    pv = np.cross(d, e2)
    det = np.einsum("ij,ij->i", e1, pv)
    ok = np.abs(det) > 1e-12
    inv = np.where(ok, 1.0 / np.where(ok, det, 1), 0)
    tv = o - TR[:, 0]
    u = np.einsum("ij,ij->i", tv, pv) * inv
    qv = np.cross(tv, e1)
    v = (qv @ d) * inv
    s = np.einsum("ij,ij->i", e2, qv) * inv
    hit = ok & (u >= -1e-7) & (v >= -1e-7) & (u + v <= 1 + 1e-7) & (s > 1e-5)
    return len(set(np.round(s[hit], 4)))


def _outward_side(TR, V, n):
    """+1 if n points out of the closed primitive TR, -1 if into it, 0 if unsure (open or odd shape)."""
    if TR is None:
        return 0
    votes = set()
    rng = np.random.default_rng(1)
    for w in ((1/3, 1/3, 1/3), (0.6, 0.2, 0.2), (0.2, 0.6, 0.2)):
        c = w[0] * V[0] + w[1] * V[1] + w[2] * V[2]
        d = n + rng.normal(0, 1e-3, 3)            # tiny tilt so rays don't run along edges
        d = d / np.linalg.norm(d)
        up = _ray_hits(TR, c + n * 1e-4, d) % 2
        dn = _ray_hits(TR, c - n * 1e-4, -d) % 2
        if up == 0 and dn == 1:
            votes.add(1)
        elif up == 1 and dn == 0:
            votes.add(-1)
        else:
            return 0
    return votes.pop() if len(votes) == 1 else 0


# ------------------------------------------------------------------------------- near-coplanar separation (v0.10)

def separate(pieces, half=None, gap=0.0045, check=0.00395, window=0.015, outer=6, passes=60, maxmove=0.009):
    """Z-fighting fix on the finished model, main mesh and subparts together in block space.

    pieces: [(mesh, R, t)] (main mesh first, R = I, t = 0; subparts placed like their dummies at rest).
    Works on exactly the triangles write_gwm writes. Every pair of parallel faces that overlap and are visible from the
    same side becomes a constraint along their normal: the faces must end up at least `gap` apart, in the order they
    already have (a decal stays on top, a recess stays behind; exactly coplanar faces put the smaller part on the
    outside of the bigger one). Pairs up to `window` apart are constraints too, so a move cannot create a new fight.
    The smaller primitive of a pair gives way, either by moving along the normal or by growing a few millimetres
    along it (a trim flush with both sides of a box can only be fixed by growing), by at most `maxmove` per pass
    (less than `window`, so no unseen face gets in the way). Main-model primitives stay inside the block. Returns (primitives changed, problems left at `check`)."""
    from check_coplanar import find_clashes, front_normals
    P, UV, NR, mid, own, back = [], [], [], [], [], []
    names = {}
    for pi, (m, R, t) in enumerate(pieces):
        R = np.asarray(R, float)
        t = np.asarray(t, float)
        for mat, tri, gid, ti, side in game_tris(m, meta=True):
            P.append([R @ p + t for p, n, uv in tri])
            NR.append([R @ n for p, n, uv in tri])
            UV.append([uv for p, n, uv in tri])
            mid.append(names.setdefault(mat, len(names)))
            own.append(pi * 10 ** 7 + max(gid, 0))
            back.append((pi, mat, ti, side))
    if not P:
        return 0, 0
    P, UV, NR = np.array(P, float), np.array(UV, float), np.array(NR, float)
    mid, own = np.array(mid), np.array(own)
    keys, inv = np.unique(own, return_inverse=True)
    inv = inv.reshape(-1)
    K = len(keys)
    order = np.argsort(inv, kind="stable")
    rows = np.split(order, np.nonzero(np.diff(inv[order]))[0] + 1)          # triangles of each primitive
    hb = None if half is None else np.asarray(half, float) + 1e-4
    ismain = keys // 10 ** 7 == 0
    changes = [[] for _ in range(K)]                                         # [(axis, x, delta, centre, h)]
    h_first = {}                                                             # extent of a part along an axis at the start
    left = 0
    for it in range(outer):
        pts = [P[r].reshape(-1, 3) for r in rows]
        lo = np.array([q.min(0) for q in pts])
        hi = np.array([q.max(0) for q in pts])
        cen = (lo + hi) / 2
        diag = np.linalg.norm(hi - lo, axis=1)
        f, _, _ = front_normals(P)
        pairs = find_clashes(P, mid, UV, NR, window, owner=own)
        if not pairs:
            left = 0
            break
        tc = P.mean(1)
        axes, cons = {}, {}
        hcache = {}

        def hk(k, akey):
            v = hcache.get((k, akey))
            if v is None:
                pr = pts[k] @ axes[akey]
                v = hcache[(k, akey)] = ((pr.max() - pr.min()) / 2, (pr.max() + pr.min()) / 2)
                h_first.setdefault((keys[k], akey), v[0])
            return v

        coplanar_dir = {}
        for i, j, d in pairs:
            n = f[i]
            r = np.round(n, 3)
            nz = r[np.nonzero(np.abs(r) > 1e-9)[0][0]]
            a = n if nz > 0 else -n
            akey = tuple(np.round(a * 200).astype(int))
            axes.setdefault(akey, a)
            sgn = 1.0 if n @ axes[akey] > 0 else -1.0
            ki, kj = inv[i], inv[j]

            def cpos(t_, k):
                h, c = hk(k, akey)
                return 0.0 if h < 1e-4 else float((tc[t_] @ axes[akey] - c) / h)
            ci, cj = cpos(i, ki), cpos(j, kj)
            if d < 1e-5:                       # coplanar: the smaller one goes outside the bigger one
                small, big, cs, cb = (kj, ki, cj, ci) if diag[kj] <= diag[ki] else (ki, kj, ci, cj)
                pk = (akey, min(ki, kj), max(ki, kj))
                if pk not in coplanar_dir:
                    coplanar_dir[pk] = (np.sign(cb) if abs(cb) > 0.25 else sgn)
                sigma = coplanar_dir[pk]
                ck = (akey, big, round(cb, 2), small, round(cs, 2), sigma)
            else:
                ck = (akey, ki, round(ci, 2), kj, round(cj, 2), sgn)
            rhs = gap - d
            if cons.get(ck, -1) < rhs:
                cons[ck] = rhs
        X = {}
        Dl = {}

        def D(k, akey, c):
            return X.get((k, akey), 0.0) + c * Dl.get((k, akey), 0.0)

        def fits(k, akey, x, dl):
            if not ismain[k] or hb is None:
                return True
            a = axes[akey]
            h, c = hk(k, akey)
            sh = a * x
            grow = np.abs(a) * dl
            lim = np.maximum(hb, np.maximum(np.abs(lo[k]), np.abs(hi[k])))   # parts already sticking out may not go further
            return not ((np.abs(lo[k] + sh - grow) > lim).any() or (np.abs(hi[k] + sh + grow) > lim).any())

        clist = list(cons.items())
        def apply(k, akey, c, dirn, amt):
            """Move face (primitive k, relative position c) by dirn*amt along the axis, by growing or moving k."""
            x0, d0 = X.get((k, akey), 0.0), Dl.get((k, akey), 0.0)
            h = hk(k, akey)[0]
            if abs(c) > 0.5:                   # grow (face on the outside of the move) or shrink (face moving inwards)
                d1 = d0 + np.sign(dirn * c) * amt / abs(c)
                if abs(d1) <= min(0.45 * h, maxmove) and h + d1 >= 0.5 * h_first[(keys[k], akey)] and \
                        fits(k, akey, x0, max(d1, 0.0)):
                    Dl[(k, akey)] = d1
                    return True
            x1 = x0 + dirn * amt
            if abs(x1) <= maxmove and fits(k, akey, x1, d0):
                X[(k, akey)] = x1
                return True
            return False

        npass = 0
        for npass in range(1, passes + 1):
            bad = 0
            for (akey, kA, cA, kB, cB, sigma), rhs in clist:
                viol = rhs + 1e-5 - sigma * (D(kB, akey, cB) - D(kA, akey, cA))
                if viol <= 2e-5:
                    continue
                bad += 1
                wA, wB = 1 / max(diag[kA], 1e-3), 1 / max(diag[kB], 1e-3)
                sB = viol * wB / (wA + wB)
                okB = apply(kB, akey, cB, sigma, sB)
                okA = apply(kA, akey, cA, -sigma, viol - sB)
                if not okB and okA:
                    apply(kA, akey, cA, -sigma, sB)
                elif okB and not okA:
                    apply(kB, akey, cB, sigma, viol - sB)
            if not bad:
                break
        if not X and not Dl:
            break
        touched = set()
        for (k, akey) in set(X) | set(Dl):
            x = X.get((k, akey), 0.0)
            dl = Dl.get((k, akey), 0.0)
            if abs(x) < 1e-9 and abs(dl) < 1e-9:
                continue
            a = axes[akey]
            h, c = hk(k, akey)
            changes[k].append((a, x, dl, c, h))
            r = rows[k]
            Q = P[r]
            proj = Q @ a - c
            Q = Q + a * x + (a[None, None, :] * (proj[..., None] * (dl / h if h > 1e-9 else 0.0)))
            P[r] = Q
            touched.add(k)
        left = len(find_clashes(P, mid, UV, NR, check, owner=own))
        if not left:
            break
    planes = [[] for _ in range(K)]
    left = len(find_clashes(P, mid, UV, NR, check))       # every fight counts now, also inside one part
    if left:                    # next: push or pull single face planes (the rest of the part stretches along)
        left = _plane_fix(P, mid, UV, NR, own, inv, rows, planes, gap, check, ismain, hb)
    if left:                    # last resort: a face completely covered by faces just in front of it is hidden: drop it
        left = _drop_hidden(pieces, P, mid, UV, NR, own, back, check)
    # bake into the meshes (same affine changes, applied in block space)
    moved = 0
    for k in range(K):
        if not changes[k] and not planes[k]:
            continue
        moved += 1
        pi, gid = divmod(int(keys[k]), 10 ** 7)
        m, R, t = pieces[pi]
        R = np.asarray(R, float)
        t = np.asarray(t, float)
        for mat, (Pm, Nm, Tm) in m.parts.items():
            g = m.tg.get(mat, [])
            seen = set()
            for ti, tri in enumerate(Tm):
                if max(g[ti] if ti < len(g) else -1, 0) != gid:
                    continue
                for vi in tri:
                    if vi in seen:
                        continue
                    seen.add(vi)
                    v = R @ np.asarray(Pm[vi], float) + t
                    for a, x, dl, c, h in changes[k]:
                        v = v + a * x + a * ((v @ a - c) * (dl / h if h > 1e-9 else 0.0))
                    for n, off, sh in planes[k]:
                        if abs(v @ n - off) < 3e-4:
                            v = v + n * sh
                    Pm[vi] = R.T @ (v - t)
    return moved, left


def fights(pieces, check=0.00395):
    """Z-fights left in the meshes as they will be written (main mesh and subparts in block space): the same count as
    check_coplanar.py gives for the written files. separate() counts on its own working copy; this counts the result."""
    from check_coplanar import find_clashes
    P, UV, NR, mid, names = [], [], [], [], {}
    for m, R, t in pieces:
        R, t = np.asarray(R, float), np.asarray(t, float)
        for mat, tri, gid in game_tris(m):
            P.append([R @ p + t for p, n, uv in tri])
            NR.append([R @ n for p, n, uv in tri])
            UV.append([uv for p, n, uv in tri])
            mid.append(names.setdefault(mat, len(names)))
    if not P:
        return 0
    return len(find_clashes(np.array(P, float), np.array(mid), np.array(UV, float), np.array(NR, float), check))


def _drop_hidden(pieces, P, mid, UV, NR, own, back, check, cover=0.015):
    """For every face still fighting, look whether the faces in front of it (same direction, less than `cover`
    ahead, same model piece so it holds while subparts turn) cover it completely; such a face can never be seen, so it
    is listed in the mesh's `hidden` set and not written. Returns the number of fights left."""
    from check_coplanar import find_clashes, front_normals, _basis, _bary
    clashes = find_clashes(P, mid, UV, NR, check)
    if not clashes:
        return 0
    f, _, _ = front_normals(P)
    piece = own // 10 ** 7
    near = find_clashes(P, mid * 0 + np.arange(len(mid)), UV, NR, cover, owner=own)  # every overlap, any material
    ahead = {}
    for i, j, d in near:
        if piece[i] == piece[j]:
            ahead.setdefault(i, []).append(j)          # j is in front of i
    rear = sorted({i for i, j, d in clashes})
    dropped = set()
    for i in rear:
        js = [j for j in ahead.get(i, []) if j not in dropped]
        if not js:
            continue
        u, v = _basis(f[i])
        T = np.stack([P[i] @ u, P[i] @ v], -1)
        c = T.mean(0)
        pts = [c] + [T[k] * 0.97 + c * 0.03 for k in range(3)] + [(T[k] + T[(k + 1) % 3]) / 2 * 0.97 + c * 0.03 for k in range(3)]
        pts += [(T[k] + c) / 2 for k in range(3)]
        pts = np.array(pts)
        Q = np.stack([np.stack([P[j] @ u, P[j] @ v], -1) for j in js])            # (m,3,2)
        covered = np.zeros(len(pts), bool)
        for q in Q:
            w = _bary(pts, np.repeat(q[None], len(pts), 0))
            covered |= w.min(1) > -1e-6
        if covered.all():
            dropped.add(i)
    for i in dropped:
        pi, mat, ti, side = back[i]
        m = pieces[pi][0]
        if not hasattr(m, "hidden"):
            m.hidden = set()
        m.hidden.add((mat, ti, side))
    keep = np.array([k not in dropped for k in range(len(P))])
    if not dropped:
        return len(clashes)
    idx = np.nonzero(keep)[0]
    return len(find_clashes(P[idx], mid[idx], UV[idx], NR[idx], check))


def _plane_fix(P, mid, UV, NR, own, inv, rows, planes, gap, check, ismain, hb, rounds=25):
    """Fights the whole-part moves could not settle: move just the face plane of one part (every vertex of that part
    lying in the plane, so side walls stretch along and no crack opens) away from the other face, keeping their
    order. Of the possible moves (front face forward or rear face back, by the missing distance or by a full gap more)
    the one that leaves the fewest fights around that part is taken, if it helps; main-model parts stay inside the
    block. Returns fights left."""
    from check_coplanar import find_clashes, front_normals
    tlo, thi = P.min(1), P.max(1)

    def local(k, Q):
        """fights involving part k if its triangles were Q"""
        r = rows[k]
        lo, hi = Q.reshape(-1, 3).min(0) - 0.02, Q.reshape(-1, 3).max(0) + 0.02
        near = np.nonzero(((tlo <= hi) & (thi >= lo)).all(1))[0]
        near = near[inv[near] != k]
        idx = np.concatenate([r, near])
        PP = np.concatenate([Q, P[near]])
        return len(find_clashes(PP, mid[idx], UV[idx], NR[idx], check))

    for _ in range(rounds):
        clashes = find_clashes(P, mid, UV, NR, check)
        if not clashes:
            return 0
        f, _, _ = front_normals(P)
        done = set()
        for i, j, d in clashes:
            ki, kj = inv[i], inv[j]
            if ki in done or kj in done:
                continue
            n = f[i]
            best = None
            for k, t, sgn in ((kj, j, 1.0), (ki, i, -1.0)):           # front face forward or rear face back
                r = rows[k]
                Q = P[r]
                off = float(P[t][0] @ n)
                mask = np.abs(Q @ n - off) < 3e-4
                base = local(k, Q)
                th = np.ptp(Q @ n)
                for need in (gap - d + 1e-5, 2 * gap - d, 3 * gap - d, -(gap + d + 1e-5)):   # last: pass the other face
                    Q2 = Q + mask[..., None] * (n * sgn * need)
                    if np.ptp(Q2 @ n) < 0.5 * th - 1e-6:                 # never flatten a part (or turn it inside out)
                        continue
                    if ismain[k] and hb is not None:
                        lim = np.maximum(hb, np.abs(Q.reshape(-1, 3)).max(0))
                        if (np.abs(Q2.reshape(-1, 3)) > lim).any():
                            continue
                    score = local(k, Q2) - base
                    if best is None or score < best[0]:
                        best = (score, k, Q2, n, off, sgn * need)
            if best is None or best[0] >= 0:
                continue
            _, k, Q2, n, off, sh = best
            P[rows[k]] = Q2
            tlo[rows[k]], thi[rows[k]] = Q2.min(1), Q2.max(1)
            planes[k].append((n, off, float(sh)))
            done.add(k)
        if not done:
            break
    return len(find_clashes(P, mid, UV, NR, check))
