"""Small mesh toolkit for GW Oil Industry models: primitives, transforms, .gwm writer and an SE-style icon renderer.

Space Engineers model space: +X right, +Y up, -Z forward (the block's front). Units are metres.
"""
import math

import numpy as np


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

    # ---- low level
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

    def quad(self, mat, a, b, c, d, na=None, nb=None, nc=None, nd=None):
        self.tri(mat, a, b, c, na, nb, nc)
        self.tri(mat, a, c, d, na, nc, nd)

    def merge(self, other, R=None, t=(0, 0, 0), s=1.0):
        R = np.eye(3) if R is None else np.asarray(R)
        t = np.asarray(t, dtype=float)
        for mat, (P, N, T) in other.parts.items():
            Q = self._part(mat)
            base = len(Q[0])
            Q[0] += [R @ (np.asarray(p) * s) + t for p in P]
            Q[1] += [R @ np.asarray(n) for n in N]
            Q[2] += [(a + base, b + base, c + base) for a, b, c in T]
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

    def frustum(self, side, cap0, cap1, base, axis, r0, r1, length, seg=24, smooth=True, a0=0.0, a1=2 * math.pi):
        """Cone/cylinder piece from base along axis; caps (material or None) at each end."""
        R = rot_to(axis)
        base = np.asarray(base, float)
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

    def cyl(self, side, cap, base, axis, r, length, seg=24, smooth=True):
        return self.frustum(side, cap, cap, base, axis, r, r, length, seg, smooth)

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

    def tube(self, mat, base, axis, r_out, r_in, length, seg=24):
        """Hollow tube with ring ends."""
        self.frustum(mat, None, None, base, axis, r_out, r_out, length, seg)
        self.frustum(mat, None, None, base, axis, r_in, r_in, length, seg)
        self.ring(mat, base, axis, r_in, r_out, seg)
        self.ring(mat, np.asarray(base, float) + _n(axis) * length, axis, r_in, r_out, seg)
        return self

    def ring(self, mat, ctr, axis, r_in, r_out, seg=24):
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
            self.torus_arc(mat, ctr, ax, -side, bend, r, ang, max(4, int(ang / 0.2)), seg)
        ends.append(pts[-1])
        for s, e in zip(starts, ends):
            L = np.linalg.norm(e - s)
            if L > 1e-6:
                self.cyl(mat, None, s, e - s, r, L, seg)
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

def write_gwm(mesh, path, source="-", uv_scale=0.5):
    """Write the text format read by oilmod/modelmaker. Every face is written double-sided."""
    lines = ["SOURCE " + source]
    if getattr(mesh, "nosrcports", False):
        lines.append("NOSRCPORTS")
    for d in getattr(mesh, "dummies", []):
        name, r1, r2, r3, t = d[:5]
        data = d[5] if len(d) > 5 else {}
        lines.append("DUMMY " + name + " " + " ".join("%.5f" % v for v in list(r1) + list(r2) + list(r3) + list(t)) +
                     "".join(" %s=%s" % kv for kv in data.items()))
    vi = 0
    for mat, (P, N, T) in mesh.parts.items():
        lines.append("M " + mat)
        for (a, b, c) in T:
            tri = []
            for i in (a, b, c):
                p, n = P[i], N[i]
                ab = np.abs(n)
                if ab[0] >= ab[1] and ab[0] >= ab[2]:
                    uv = (p[2], p[1])
                elif ab[1] >= ab[2]:
                    uv = (p[0], p[2])
                else:
                    uv = (p[0], p[1])
                tri.append((p, n, (uv[0] * uv_scale, uv[1] * uv_scale)))
            for side in (1, -1):
                order = (0, 1, 2) if side == 1 else (0, 2, 1)
                for k in order:
                    p, n, uv = tri[k]
                    nn = n * side
                    lines.append("V %.4f %.4f %.4f %.4f %.4f %.4f %.4f %.4f" % (p[0], p[1], p[2], nn[0], nn[1], nn[2], uv[0], uv[1]))
                lines.append("T %d %d %d" % (vi, vi + 1, vi + 2))
                vi += 3
    with open(path, "w") as f:
        f.write("\n".join(lines) + "\n")
    return vi


def construction_stage(mesh, frac, scaffold_mat, half_extent):
    """Build-progress model: triangles whose centre is below frac of the height, plus a scaffold frame."""
    mn, mx = mesh.bounds()
    cut = mn[1] + (mx[1] - mn[1]) * frac
    out = Mesh()
    for mat, (P, N, T) in mesh.parts.items():
        for a, b, c in T:
            if (P[a][1] + P[b][1] + P[c][1]) / 3 <= cut:
                out.tri(mat, P[a], P[b], P[c], N[a], N[b], N[c])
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

def render_icon(mesh, colors, size=256, ss=3, yaw=-35.0, pitch=28.0, light=None):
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
        nf = np.where((n @ view)[..., None] < 0, -n, n)   # face the camera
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
            V.append([float(x) for x in p[1:7]])
        elif p[0] == "T":
            a, b, c = (V[int(i)] for i in p[1:4])
            P, N, T = m._part(mat)
            i = len(P)
            for v in (a, b, c):
                P.append(np.array(v[:3]))
                N.append(np.array(v[3:6]))
            T.append((i, i + 1, i + 2))
    return m
