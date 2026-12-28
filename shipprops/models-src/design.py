#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""GW Ship Propellers models: 17 marine propeller designs in 5 cube sizes (1, 2, 3, 5, 7) for small and large grid.

    python3 design.py <gwm out dir> [--icons <dir>] [--preview <dir>] [--only Design[,Design]] [--sizes L1,S3] [-j 4]

Every block is a thruster-type block. Each (design, physical size) has two models:
  GW_Propeller_<Design>_<L|S><n>.mwm        the fixed part (stern tube, strut, duct, housing) + subpart_Propeller dummy
  GW_Propeller_<Design>_<L|S><n>_Rotor.mwm  the part that spins; the game spins it round its own local Z axis
plus one shared set of 3 build-stage models per cube size (GW_Propeller_Build_<L|S><n>_C1..3).
Small grid 5x5x5 is exactly as big as large grid 1x1x1 (2.5 m), so those two share their models.

Space Engineers model space: +X right, +Y up, -Z front. A thruster blows water out of its front (-Z) and pushes the
ship towards +Z. The WHOLE model (fixed part and the swept rotor) stays inside its n x n x n box (checked below).
Faces are written one-sided in the game's winding (a front face's (b-a)x(c-a) points against its normal); only thin
open sheets are written double-sided. Curved surfaces get smooth normals (smooth_normals).
Every model also gets two simpler versions for a distance (<name>_LOD1, _LOD2): the same shapes built again with fewer
segments and without bolts, weld seams and anodes, so nothing can bend or open up the way a reduced mesh does.
Uses the plane/oil mods' mesh toolkit (oilmod/models-src/geom.py) and model writer (oilmod/modelmaker).
"""
import math
import os
import sys
from contextlib import contextmanager

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "oilmod", "models-src"))
from geom import Mesh, rot_axis, rot_to, _n  # noqa: E402

# ------------------------------------------------------------------------------------------------ materials
HULL = "PaintedMetal_Colorable"            # takes the ship's paint
HULL2 = "PaintedMetalScratched_Colorable"
DARK = "PaintedMetal_Darker"
VDARK = "PaintedMetal_VeryDark"
SDARK = "PaintedMetalScratched_Darker"
BRONZE = "PaintedMetalScratched_Yellow"     # no real bronze in the game's safe materials: worn yellow metal is closest
YELLOW = "PaintedMetal_Yellow"
STEEL = "Metal_Dull"
SHINY = "Metal_Shiny"
CHROME = "Chrome"
BLACK = "BlackMetal"

ICON_COLORS = {
    HULL: (150, 158, 166, 0.4), HULL2: (138, 146, 154, 0.35), DARK: (92, 96, 100, 0.3), VDARK: (50, 52, 56, 0.3),
    SDARK: (86, 88, 90, 0.25), BRONZE: (196, 146, 52, 0.75), YELLOW: (222, 176, 40, 0.3), STEEL: (150, 150, 146, 0.55),
    SHINY: (192, 194, 198, 0.8), CHROME: (222, 222, 228, 0.95), BLACK: (36, 36, 38, 0.45),
}
Z = np.array([0.0, 0.0, 1.0])
SUBPART = "subpart_Propeller"
PI = math.pi


# ------------------------------------------------------------------------------------------------ mesh with outward refs
class SMesh(Mesh):
    """geom.Mesh that remembers, per triangle, how to tell its outside:
    ('p', point)       outside = away from point (convex pieces, lofted sections)
    ('ax', point, dir) outside = towards the axis line (inner wall of a bore)
    None               thin open sheet: written double-sided."""

    def __init__(self):
        super().__init__()
        self.refs = {}
        self.cur = None

    @contextmanager
    def solid(self, ref):
        old = self.cur
        self.cur = ref
        try:
            yield self
        finally:
            self.cur = old

    def sp(self, pt):                       # shorthand: convex solid around pt
        return self.solid(("p", np.asarray(pt, float)))

    def tri(self, mat, a, b, c, na=None, nb=None, nc=None):
        T = self._part(mat)[2]
        n0 = len(T)
        super().tri(mat, a, b, c, na, nb, nc)
        if len(T) > n0:
            self.refs.setdefault(mat, []).append(self.cur)

    def merge(self, other, R=None, t=(0, 0, 0), s=1.0):
        R = np.eye(3) if R is None else np.asarray(R, float)
        t = np.asarray(t, dtype=float)
        for mat, (P, N, T) in other.parts.items():
            Q = self._part(mat)
            base = len(Q[0])
            Q[0] += [R @ (np.asarray(p) * s) + t for p in P]
            Q[1] += [R @ np.asarray(n) for n in N]
            Q[2] += [(a + base, b + base, c + base) for a, b, c in T]
            rl = self.refs.setdefault(mat, [])
            for ref in getattr(other, "refs", {}).get(mat, [None] * len(T)):
                if ref is None:
                    rl.append(None)
                elif ref[0] == "p":
                    rl.append(("p", R @ (ref[1] * s) + t))
                else:
                    rl.append(("ax", R @ (ref[1] * s) + t, R @ ref[2]))
        return self

    def transformed(self, R=None, t=(0, 0, 0), s=1.0):
        return SMesh().merge(self, R, t, s)

    # ---- convex primitives with refs
    def cylz(self, side, cap, base, axis, r, length, seg, r1=None):
        base = np.asarray(base, float)
        with self.sp(base + _n(axis) * length / 2):
            self.frustum(side, cap, cap, base, axis, r, r if r1 is None else r1, length, seg)
        return self

    def boxz(self, mat, mn, mx):
        with self.sp((np.asarray(mn, float) + np.asarray(mx, float)) / 2):
            self.box(mat, mn, mx)
        return self

    def oboxz(self, mat, ctr, ax, ay, az):
        with self.sp(ctr):
            self.obox(mat, ctr, ax, ay, az)
        return self

    def beamz(self, mat, a, b, w, h=None, up=(0, 1, 0)):
        with self.sp((np.asarray(a, float) + np.asarray(b, float)) / 2):
            self.beam(mat, a, b, w, h, up)
        return self

    def bevelz(self, mat, mn, mx, b):
        with self.sp((np.asarray(mn, float) + np.asarray(mx, float)) / 2):
            self.bevel_box(mat, mn, mx, b)
        return self

    def domez(self, mat, ctr, axis, r, height, seg, rings):
        with self.sp(ctr):
            self.dome(mat, ctr, axis, r, height, seg, rings)
        return self

    def hullz(self, mat, pts):
        with self.sp(np.mean(np.asarray(pts, float), axis=0)):
            self.hull(mat, pts)
        return self

    def nut(self, mat, base, axis, r, length, seg, rings=5, blunt=0.12):
        """Rounded cone (propeller cap / boss nut) from base along axis."""
        base = np.asarray(base, float)
        ax = _n(axis)
        with self.sp(base):
            for j in range(rings):
                f0, f1 = j / rings, (j + 1) / rings
                ra = r * (math.sqrt(max(0.0, 1 - f0 ** 1.8)) * (1 - blunt) + blunt * (1 - f0))
                rb = r * (math.sqrt(max(0.0, 1 - f1 ** 1.8)) * (1 - blunt) + blunt * (1 - f1))
                self.frustum(mat, None, mat if j == rings - 1 else None, base + ax * length * f0, ax, ra,
                             max(rb, r * 0.02), length * (f1 - f0), seg)
        return self

    def revolve(self, mat, prof, seg, ctr=(0, 0, 0), axis=Z, a0=0.0, a1=2 * PI):
        """Surface of revolution of a closed (r, z) outline round axis through ctr (smooth normals round the axis)."""
        ctr = np.asarray(ctr, float)
        R = rot_to(axis) @ np.array([[1.0, 0, 0], [0, 0, 1.0], [0, -1.0, 0]])     # local (x, y, z) with z along axis
        cr = sum(p[0] for p in prof) / len(prof)
        cz = sum(p[1] for p in prof) / len(prof)
        full = abs(a1 - a0 - 2 * PI) < 1e-9
        for i in range(seg):
            t0, t1 = a0 + (a1 - a0) * i / seg, a0 + (a1 - a0) * (i + 1) / seg
            tm = (t0 + t1) / 2

            def P(t, rz):
                return ctr + R @ np.array([math.cos(t) * rz[0], math.sin(t) * rz[0], rz[1]])
            ref = ctr + R @ np.array([math.cos(tm) * cr, math.sin(tm) * cr, cz])
            with self.solid(("p", ref)):
                for j in range(len(prof)):
                    p0, p1 = prof[j], prof[(j + 1) % len(prof)]
                    self.quad(mat, P(t0, p0), P(t0, p1), P(t1, p1), P(t1, p0))
        if not full:                                    # close the cut ends
            for t in (a0, a1):
                with self.solid(("p", ctr + R @ np.array([math.cos((a0 + a1) / 2) * cr, math.sin((a0 + a1) / 2) * cr, cz]))):
                    pts = [ctr + R @ np.array([math.cos(t) * r, math.sin(t) * r, z]) for r, z in prof]
                    c = np.mean(pts, axis=0)
                    for j in range(len(pts)):
                        self.tri(mat, c, pts[j], pts[(j + 1) % len(pts)])
        return self

    def torus(self, mat, ctr, axis, Rmaj, rmin, seg, tseg=8, a0=0.0, a1=2 * PI):
        ctr = np.asarray(ctr, float)
        prof = [(Rmaj + rmin * math.cos(2 * PI * k / tseg), rmin * math.sin(2 * PI * k / tseg)) for k in range(tseg)]
        return self.revolve(mat, prof, seg, ctr, axis, a0, a1)

    def bore(self, mat, base, axis, r, length, seg):
        """Inner wall of a round hole (seen from inside)."""
        with self.solid(("ax", np.asarray(base, float), _n(axis))):
            self.frustum(mat, None, None, base, axis, r, r, length, seg)
        return self


# ------------------------------------------------------------------------------------------------ writer
def game_tris(mesh):
    """Triangles in the game's winding: [(mat, (a, b, c), (na, nb, nc))]; one-sided where the outside is known."""
    out = []
    for mat, (P, N, T) in mesh.parts.items():
        refs = mesh.refs.get(mat, [])
        for k, (ia, ib, ic) in enumerate(T):
            a, b, c = (np.asarray(P[i], float) for i in (ia, ib, ic))
            ns = [np.asarray(N[i], float) for i in (ia, ib, ic)]
            fr = np.cross(b - a, c - a)
            ref = refs[k] if k < len(refs) else None
            o = None
            if ref is not None:
                g = (a + b + c) / 3
                if ref[0] == "p":
                    o = g - ref[1]
                else:
                    d = g - ref[1]
                    o = -(d - ref[2] * (d @ ref[2]))
                if abs(fr @ o) < 1e-6 * np.linalg.norm(fr) * np.linalg.norm(o):
                    o = None                                    # can't tell: keep both sides
            sides = []
            if o is not None:
                sides.append(1 if fr @ o > 0 else -1)           # +1: outward = +fr
            else:
                sides = [1, -1]
            for s in sides:
                outn = fr * s
                nn = [n if n @ outn >= 0 else -n for n in ns]
                # front face: (b-a)x(c-a) points against the normal
                if s == 1:
                    out.append((mat, (a, c, b), (nn[0], nn[2], nn[1])))
                else:
                    out.append((mat, (a, b, c), tuple(nn)))
    return out


def smooth_normals(gt, crease_deg):
    """Normals of the written triangles, averaged over the neighbours that meet at a corner in an angle under
    crease_deg (same material). Curved plates and blades then look round, and real edges stay sharp."""
    P = np.array([g[1] for g in gt])
    n = -np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])                 # the side that is seen
    area = np.linalg.norm(n, axis=1)
    n /= np.maximum(area, 1e-15)[:, None]
    e = [P[:, (k + 1) % 3] - P[:, k] for k in range(3)]
    e = [x / np.maximum(np.linalg.norm(x, axis=1), 1e-12)[:, None] for x in e]
    ang = np.stack([np.arccos(np.clip(-(e[k] * e[(k + 2) % 3]).sum(1), -1, 1)) for k in range(3)], 1)
    mats = {m: i for i, m in enumerate(sorted({g[0] for g in gt}))}
    key = np.concatenate([np.round(P.reshape(-1, 3) * 5000).astype(np.int64),
                          np.repeat([mats[g[0]] for g in gt], 3)[:, None]], 1)
    _, grp = np.unique(key, axis=0, return_inverse=True)
    grp = grp.ravel()
    order = np.argsort(grp, kind="stable")
    count = np.bincount(grp)
    start = np.concatenate([[0], np.cumsum(count)[:-1]])
    k = count[grp[order]]                                               # every corner with every corner of its group
    a = np.repeat(np.arange(len(order)), k)
    b = np.repeat(start[grp[order]], k) + (np.arange(k.sum()) - np.repeat(np.cumsum(k) - k, k))
    a, b = order[a], order[b]
    ok = (n[a // 3] * n[b // 3]).sum(1) > math.cos(math.radians(crease_deg))
    a, b = a[ok], b[ok]
    out = np.zeros((len(order), 3))
    np.add.at(out, a, n[b // 3] * (area[b // 3] * ang.reshape(-1)[b])[:, None])
    size = np.linalg.norm(out, axis=1)
    flat = np.repeat(n, 3, axis=0)
    out = np.where(size[:, None] > 1e-12, out / np.maximum(size, 1e-15)[:, None], flat)
    return [(g[0], g[1], tuple(out[3 * i:3 * i + 3])) for i, g in enumerate(gt)]


def final_tris(mesh):
    """What the game gets: one-sided faces in its winding with smooth normals."""
    gt = game_tris(mesh)
    return smooth_normals(gt, 42 if DETAIL == 0 else 50) if gt else gt


def write_gwm(mesh, path, uv_scale=0.5, lods=()):
    lines = ["SOURCE -"]
    lines += ["LOD %.1f %s" % x for x in lods]
    for name, r1, r2, r3, t, extra in mesh.dummies:
        lines.append("DUMMY " + name + " " + " ".join("%.5f" % v for v in list(r1) + list(r2) + list(r3) + list(t)) + extra)
    vi = 0
    bymat = {}
    for mat, ps, ns in final_tris(mesh):
        bymat.setdefault(mat, []).append((ps, ns))
    for mat, tl in bymat.items():
        lines.append("M " + mat)
        for ps, ns in tl:
            fn = np.cross(ps[1] - ps[0], ps[2] - ps[0])
            ab = np.abs(fn)
            for p, n in zip(ps, ns):
                if ab[0] >= ab[1] and ab[0] >= ab[2]:
                    uv = (p[2], -p[1])
                elif ab[2] >= ab[1]:
                    uv = (p[0], -p[1])
                else:
                    uv = (p[0], p[2])
                lines.append("V %.4f %.4f %.4f %.4f %.4f %.4f %.4f %.4f" % (p[0], p[1], p[2], n[0], n[1], n[2],
                                                                          uv[0] * uv_scale, uv[1] * uv_scale))
            lines.append("T %d %d %d" % (vi, vi + 1, vi + 2))
            vi += 3
    with open(path, "w") as f:
        f.write("\n".join(lines) + "\n")
    return vi // 3


# ------------------------------------------------------------------------------------------------ renderer (culled)
def render(mesh, size=256, ss=2, yaw=-35.0, pitch=26.0, cull=True, fit=None, bg=None):
    """SE-style icon of the game triangles, back faces culled exactly like the game (so holes would show)."""
    from PIL import Image
    S = size * ss
    gt = final_tris(mesh)
    if not gt:
        return Image.new("RGBA", (size, size))
    tris = np.array([g[1] for g in gt])
    nrms = np.array([g[2] for g in gt])
    cols = np.array([ICON_COLORS.get(g[0], (150, 150, 150, 0.3)) for g in gt], dtype=float)
    yw, pt = math.radians(yaw), math.radians(pitch)
    Ry = np.array([[math.cos(yw), 0, math.sin(yw)], [0, 1, 0], [-math.sin(yw), 0, math.cos(yw)]])
    Rx = np.array([[1, 0, 0], [0, math.cos(pt), math.sin(pt)], [0, -math.sin(pt), math.cos(pt)]])
    V = Rx @ Ry
    v = tris @ V.T
    vn = nrms @ V.T
    if cull:
        cz = np.cross(v[:, 1] - v[:, 0], v[:, 2] - v[:, 0])[:, 2]
        keep = cz > 0                                   # front face: winding normal points away from the camera
        v, vn, cols = v[keep], vn[keep], cols[keep]
    allp = (fit if fit is not None else tris.reshape(-1, 3)) @ V.T
    mn, mx = allp.min(0), allp.max(0)
    span = max(mx[0] - mn[0], mx[1] - mn[1])
    scale = S * 0.88 / span
    cx, cy = (mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2
    sx = (cx - v[:, :, 0]) * scale + S / 2
    sy = S / 2 - (v[:, :, 1] - cy) * scale
    sz = v[:, :, 2]
    zbuf = np.full((S, S), np.inf)
    img = np.zeros((S, S, 3))
    alpha = np.zeros((S, S))
    L1 = _n((-0.45, 0.75, -0.5))
    L2 = _n((0.7, 0.2, -0.3))
    view = np.array([0, 0, -1.0])
    H1 = _n(L1 + view)
    for i in range(len(v)):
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
        if not cull:
            n = np.where((n @ view)[..., None] < 0, -n, n)
        d1 = np.clip(n @ L1, 0, 1)
        d2 = np.clip(n @ L2, 0, 1)
        spec = np.clip(n @ H1, 0, 1) ** 24 * cols[i, 3]
        rim = (1 - np.clip(n @ view, 0, 1)) ** 3 * 0.2
        base = cols[i, :3] / 255.0
        shade = 0.34 + 0.6 * d1 + 0.2 * d2
        c = base[None, None, :] * shade[..., None] + (spec + rim)[..., None] * 0.85
        zb[m] = z[m]
        img[y0:y1 + 1, x0:x1 + 1][m] = c[m]
        alpha[y0:y1 + 1, x0:x1 + 1][m] = 1.0
    try:
        from scipy.ndimage import minimum_filter
        zf = np.where(np.isinf(zbuf), np.nan, zbuf)
        near = minimum_filter(np.nan_to_num(zf, nan=1e9), size=max(3, S // 40))
        occl = np.clip((np.nan_to_num(zf, nan=0) - near) / (span * 0.25), 0, 1)
        img *= (1 - 0.35 * occl)[..., None]
    except Exception:
        pass
    rgba = np.dstack([np.clip(img, 0, 1) * 255, alpha * 255]).astype(np.uint8)
    im = Image.fromarray(rgba, "RGBA")
    if bg is not None:
        b = Image.new("RGBA", im.size, bg)
        b.alpha_composite(im)
        im = b
    return im.resize((size, size), Image.LANCZOS)


# ------------------------------------------------------------------------------------------------ detail by size
DETAIL = 0                      # 0 = the full model, 1 and 2 = the simpler ones for a distance


def lod(B):
    """Segments round, blade sections, section points per side -- from the box edge B in metres."""
    k = math.log2(max(B, 0.5) / 0.5)
    seg = int(round(min(40, 12 + 5.5 * k)))
    sec = int(round(min(11, 4 + 1.5 * k)))
    pts = int(round(min(9, 4 + 1.0 * k)))
    if DETAIL == 1:
        return max(12, min(16, int(seg * 0.6))), max(3, int(sec * 0.55)), max(3, int(pts * 0.6))
    if DETAIL == 2:
        return 8, 2, 2
    return seg, sec, pts


def lod_distances(B):
    """From how far away (m) the two simpler models are shown."""
    return min(60.0, max(12.0, 7.0 * B)), min(160.0, max(35.0, 20.0 * B))


# ------------------------------------------------------------------------------------------------ blades
def section(kind, npt):
    """Blade section: x along the chord (+0.5 = leading edge, -0.5 = trailing edge) and the back (suction side) and
    face y offsets in units of the max thickness. Returns (xs, back, face), LE -> TE."""
    xs = [0.5 - (1 - math.cos(PI * i / npt)) / 2 for i in range(npt + 1)]     # clustered at the edges
    back, face = [], []
    for x in xs:
        u = 0.5 - x                                                            # 0 at LE, 1 at TE
        if kind == "ogival":
            yb = 0.07 + 0.93 * max(0.0, 1 - (2 * (x + 0.08)) ** 2)
            yf = -0.06 - 0.12 * (1 - (2 * x) ** 2)
        elif kind == "foil":
            t = 5 * (0.2969 * math.sqrt(u) - 0.126 * u - 0.3516 * u * u + 0.2843 * u ** 3 - 0.1036 * u ** 4)
            yb, yf = 0.05 + t * 0.475 + 0.25 * (1 - (2 * x) ** 2), -0.05 - t * 0.475 + 0.25 * (1 - (2 * x) ** 2)
        elif kind == "sym":
            t = 5 * (0.2969 * math.sqrt(u) - 0.126 * u - 0.3516 * u * u + 0.2843 * u ** 3 - 0.1036 * u ** 4)
            yb, yf = 0.04 + t * 0.48, -0.04 - t * 0.48
        elif kind == "wedge":                                                  # surface-piercing: blunt trailing edge
            yb, yf = 0.08 + 0.92 * u ** 0.75, -0.04
        else:
            yb, yf = 0.5, -0.5
        back.append(yb)
        face.append(yf)
    return xs, back, face


def section_ring(kind, npt):
    """Closed outline [(x, y)] (back LE->TE, then face TE->LE) and, per outline point, its camber-line point."""
    xs, back, face = section(kind, npt)
    pts = [(x, y) for x, y in zip(xs, back)] + [(xs[j], face[j]) for j in range(npt, -1, -1)]
    cam = [(x, (yb + yf) / 2) for x, yb, yf in zip(xs, back, face)]
    cams = cam + cam[::-1]
    return pts, cams


def loft(m, mat, rings, cams):
    """Skin between section rings; each face's outside is judged from the camber line at its own chord station
    (sections need not be convex), the end caps from the neighbouring section."""
    n = len(rings[0])
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            ref = (cams[k][i] + cams[k][j] + cams[k + 1][i] + cams[k + 1][j]) / 4
            with m.sp(ref):
                m.quad(mat, rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i])
    for ring, nb in ((rings[0], rings[1]), (rings[-1], rings[-2])):
        ctr = np.mean(ring, axis=0)
        with m.sp(np.mean(nb, axis=0)):
            for i in range(n):
                m.tri(mat, ctr, ring[i], ring[(i + 1) % n])


TIP = 0.78                      # span fraction where the rounding of a blade tip starts


def blade(m, mat, rh, R, theta0, nsec, npt, chord, pd, D, zc=0.0, thick=lambda f: 0.12, skew=lambda f: 0.0,
          rake=lambda f: 0.0, kind="ogival", spin=1, tip_bend=None):
    """Marine propeller blade wrapped on cylinders round Z, from hub radius rh to tip radius R (never beyond R).

    chord(f): chord in metres at span fraction f; pd: pitch/diameter ratio; skew(f): radians the blade lags against
    the spin; rake(f): axial shift in metres (negative = aft, downstream = -Z); tip_bend(f): extra axial shift
    (Kappel tips). The blade screws towards +Z when it turns towards +theta, so it pushes water out at -Z."""
    prof, cam = section_ring(kind, npt)
    rings, cams = [], []
    nsec += 2                                       # two extra sections for the rounded tip
    ntip = max(2, int(round(nsec * 0.42)))          # the round tip (chord_fn: from TIP on) gets its own, evenly turned
    stations = [TIP * k / (nsec - ntip) for k in range(nsec - ntip)] + \
               [TIP + (1 - TIP) * math.sin(PI / 2 * k / ntip) for k in range(ntip + 1)]
    for f in stations:
        r = min(rh * 0.9 + (R - rh * 0.9) * f, R)
        phi = math.atan2(pd * D, 2 * PI * r)
        c = max(chord(f), 1e-4)
        t = thick(f) * c
        dz = rake(f) + (tip_bend(f) if tip_bend else 0.0)

        def place(x, y):
            s, q = x * c, y * t
            arc = s * math.cos(phi) - q * math.sin(phi)
            ax = s * math.sin(phi) + q * math.cos(phi)
            th = theta0 + spin * (arc / r - skew(f))
            return np.array([r * math.cos(th), r * math.sin(th), zc + ax + dz])
        rings.append([place(x, y) for x, y in prof])
        cams.append([place(x, y) for x, y in cam])
    loft(m, mat, rings, cams)
    zs = [p[2] for p in rings[0]]
    return min(zs), max(zs)


def chord_fn(nb, R, rh, ear, shape="std"):
    """Chord distribution giving expanded area ratio ear over nb blades (mean chord * span * nb = ear * pi R^2)."""
    def tip(f):
        """Elliptic tip rounding over the outer 22 % of the span (chord goes to ~3 % at the tip)."""
        t = max(0.0, (f - TIP) / (1 - TIP))
        return 0.03 + 0.97 * math.sqrt(max(0.0, 1 - t * t))

    def base(f):
        if shape == "cleaver":
            return raw(f)
        return raw(f) * tip(f)

    def raw(f):
        if shape == "narrow":
            return (0.75 + 0.5 * f - 0.6 * f * f) * math.sqrt(max(0.0, 1 - f ** 3)) + 0.06
        if shape == "wide":
            return (0.7 + 0.9 * f - 0.5 * f * f) * math.sqrt(max(0.0, 1 - f ** 6)) + 0.12
        if shape == "cleaver":
            return (0.6 + 0.8 * f) * (1.0 if f < 0.9 else math.sqrt(max(0.0, 1 - ((f - 0.9) / 0.1) ** 2)) * 0.6 + 0.4)
        return (0.62 + 0.9 * f - 0.55 * f * f) * math.sqrt(max(0.0, 1 - f ** 4)) + 0.08
    mean = sum(base(i / 200) for i in range(201)) / 201
    cm = ear * PI * R * R / (nb * (R - rh))
    return lambda f: cm * base(f) / mean


def prop(m, mat, nb, R, rh, D, lv, zc=0.0, ear=0.6, pd=1.0, phase=0.0, **kw):
    seg, nsec, npt = lv
    shape = kw.pop("shape", "std")
    ch = kw.pop("chord", None) or chord_fn(nb, R, rh, ear, shape)
    zr = [1e9, -1e9]
    for i in range(nb):
        a, b = blade(m, mat, rh, R, phase + 2 * PI * i / nb, nsec, npt, ch, pd, D, zc=zc, **kw)
        zr = [min(zr[0], a), max(zr[1], b)]
    return zr


# ------------------------------------------------------------------------------------------------ shared parts
def flange(m, mat, face, a, B, thick=0.03):
    """Square mounting plate of half-size a on a face of the box ('back' +Z, 'top' +Y, 'left' -X, 'right' +X)."""
    h = B / 2
    t = B * thick
    e = min(a * 0.12, t * 0.6)
    if face == "back":
        m.bevelz(mat, (-a, -a, h - t), (a, a, h), e)
    elif face == "top":
        m.bevelz(mat, (-a, h - t, -a), (a, h, a), e)
    elif face == "right":
        m.bevelz(mat, (h - t, -a, -a), (h, a, a), e)
    elif face == "left":
        m.bevelz(mat, (-h, -a, -a), (-h + t, a, a), e)


def bolts(m, mat, ctr, axis, r, n, size, seg=6):
    if DETAIL:
        return
    R = rot_to(axis)
    for k in range(n):
        t = 2 * PI * (k + 0.5) / n
        p = np.asarray(ctr, float) + R @ np.array([math.cos(t) * r, 0, math.sin(t) * r])
        m.cylz(mat, mat, p, axis, size, size * 0.7, seg)


def seam(m, ctr, axis, r, B, seg, mat=SDARK):
    """Weld bead: thin ring (torus) of radius r round axis."""
    if DETAIL:
        return
    m.torus(mat, ctr, axis, r, B * 0.0035, seg, 4)


def anode(m, p, out, along, B, size=1.0, mat=STEEL):
    """Sacrificial zinc anode: chamfered slab lying on a surface at p (out = surface normal, along = its long axis)."""
    if DETAIL:
        return
    out, along = _n(out), _n(along)
    side = np.cross(out, along)
    L, W, T = B * 0.07 * size, B * 0.03 * size, B * 0.014 * size
    e = min(W, T) * 0.4
    pts = []
    for sl, sw, st in ((L, W, 0.0), (L - 2 * e, W - 2 * e, T)):
        for a in (-1, 1):
            for b in (-1, 1):
                pts.append(np.asarray(p, float) + along * a * sl / 2 + side * b * sw / 2 + out * (st - T * 0.25))
    m.hullz(mat, pts)
    for a in (-1, 1):                                                      # two strap bolts
        m.cylz(STEEL, STEEL, np.asarray(p, float) + along * a * (L / 2 - e * 0.4) + out * (T * 0.6), out, W * 0.18, T * 0.35, 6)


def flange_bolts(m, face, a, B, mat=STEEL):
    """Corner bolts on a square mounting flange (heads on the inner face, towards the block centre)."""
    if DETAIL:
        return
    h = B / 2
    t = B * 0.03
    q = a * 0.8
    for x in (-q, q):
        for y in (-q, q):
            if face == "back":
                m.cylz(mat, mat, (x, y, h - t), (0, 0, -1), B * 0.014, B * 0.009, 6)
            elif face == "top":
                m.cylz(mat, mat, (x, h - t, y), (0, -1, 0), B * 0.014, B * 0.009, 6)
            elif face in ("left", "right"):
                sx = 1 if face == "right" else -1
                m.cylz(mat, mat, (sx * (h - t), x, y), (-sx, 0, 0), B * 0.014, B * 0.009, 6)


def stern_tube(m, B, a, z_end, r_end, lv, mat=HULL, fins=True):
    """Flange on the back face and a smooth bulged stern-tube fairing forward (towards -Z) to the propeller hub, with a
    rope guard collar over the hub joint, weld seams, anodes and bolted flange."""
    seg = lv[0]
    h = B / 2
    t = B * 0.03
    flange(m, DARK, "back", a, B)
    flange_bolts(m, "back", a, B)
    r0 = min(a * 0.78, B * 0.2)
    L = (h - t) - z_end
    # fairing: one revolved solid, cosine-bulged outline (smooth normals round the axis)
    def rad(u):                                                        # u = 0 at the flange, 1 at the hub
        return r_end + (r0 - r_end) * (0.5 + 0.5 * math.cos(PI * u ** 1.25)) + (r0 - r_end) * 0.08 * math.sin(PI * u)
    nst = 7
    z_in = z_end + max(B * 0.003, 0.005)                               # its end lies inside the collar: two faces in one plane flicker
    prof = [(0.0, h - t)] + [(rad(i / nst), max(h - t - L * i / nst, z_in)) for i in range(nst + 1)] + [(0.0, z_in)]
    m.revolve(mat, prof, seg)
    seam(m, (0, 0, h - t - L * 0.4), Z, rad(0.4), B, seg)                  # weld seam between the fairing courses
    # rope guard: steel collar over the hub joint, chamfered aft edge
    rg = r_end * 1.12
    lg = min(B * 0.045, L * 0.3)
    m.revolve(STEEL, [(0.0, z_end + lg), (rg, z_end + lg), (rg, z_end + B * 0.006), (rg * 0.93, z_end), (0.0, z_end)], seg)
    if fins:
        for k in range(4):                                                                         # stiffener gussets
            ang = PI / 4 + k * PI / 2
            d = np.array([math.cos(ang), math.sin(ang), 0.0])
            sd = np.cross(Z, d) * B * 0.012
            ro = min(a * 0.95, r0 * 1.35)
            tri = [d * r0 * 0.95 + Z * (h - t), d * ro + Z * (h - t), d * r0 * 0.9 + Z * (h - t - L * 0.3)]
            m.hullz(mat, [p + sd for p in tri] + [p - sd for p in tri])
    if L > B * 0.12:                                                       # two anodes on the fairing flanks
        for sx in (-1, 1):
            anode(m, (sx * rad(0.6), 0, h - t - L * 0.6), (sx, 0, 0), Z, B, 0.8)
    bolts(m, STEEL, (0, 0, h - t), Z * -1, r0 * 1.12 if r0 * 1.12 < a * 0.92 else a * 0.88, 8, B * 0.012)


def boss(m, mat, zb, zt, rb, rt, seg, B, seam_mat=SDARK):
    """Propeller boss from zb (aft) to zt (fore): slight barrel, chamfered fore edge, weld seam at the aft end."""
    L = zt - zb
    c = min(L * 0.12, rt * 0.18)
    prof = [(0.0, zt), (rt - c, zt), (rt, zt - c), (rt * 0.5 + rb * 0.5 + (rt + rb) * 0.015, zb + L * 0.5), (rb, zb), (0.0, zb)]
    m.revolve(mat, prof, seg)
    seam(m, (0, 0, zb + B * 0.002), Z, rb, B, seg, seam_mat)


def mount_cells(n, small_flange=False):
    """Half size, in cells, of the square mounting flange; the block's mount point is exactly that square."""
    return 0.22 * n if small_flange else max(0.5, 0.21 * n)


def mount_half(n, cell, small_flange=False):
    return mount_cells(n, small_flange) * cell


def mount_points(mount, n):
    """[(side, x0, y0, x1, y1)] for the block definition, first one is the default."""
    full = [(0.0, 0.0, float(n), float(n))]
    def sq(a):
        return [(n / 2 - a, n / 2 - a, n / 2 + a, n / 2 + a)]
    if mount == "back":
        return [("Back",) + r for r in sq(mount_cells(n))]
    if mount == "backfull":
        return [("Back",) + r for r in full]
    if mount == "top":
        return [("Top",) + r for r in sq(mount_cells(n))]
    if mount == "topfull":
        return [("Top",) + r for r in full]
    if mount == "sides4":
        return [(s,) + full[0] for s in ("Bottom", "Top", "Left", "Right")]
    if mount == "leftright":
        return [(s,) + sq(mount_cells(n, True))[0] for s in ("Right", "Left")]
    raise ValueError(mount)


# ------------------------------------------------------------------------------------------------ designs
# Every builder gets (B box edge m, n cubes, cell m) and returns (fixed SMesh, rotor SMesh (spins round its own Z),
# R (3x3 rotor->model), t (rotor origin in the model)).

I3 = np.eye(3)
R_VERT = np.array([[1.0, 0, 0], [0, 0, 1.0], [0, -1.0, 0]]).T @ np.eye(3)   # placeholder, set below
# columns = rotor's local X, Y, Z in the model
R_UP = np.column_stack(([1.0, 0, 0], [0, 0, -1.0], [0, 1.0, 0]))       # local Z -> model +Y (VSP)
R_SIDE = np.column_stack(([0, 1.0, 0], [0, 0, 1.0], [1.0, 0, 0]))      # local Z -> model +X (paddle wheel)


def screw(B, n, cell, nb=4, ear=0.6, pd=1.0, shape="std", skew_deg=12, rake_deg=6, mat=BRONZE, kind="ogival",
          hubr=0.095, tip_bend=None, cp=False, nut_mat=None, housing=HULL, hub_len=None, Rfrac=0.47, thick0=0.2):
    lv = lod(B)
    seg = lv[0]
    h = B / 2
    R = B * Rfrac
    D = 2 * R
    rh = B * hubr
    a = mount_half(n, cell)
    rotor = SMesh()
    sk = math.radians(skew_deg)
    rk = B * math.tan(math.radians(rake_deg)) * 0.47
    z0, z1 = prop(rotor, mat, nb, R, rh, D, lv, ear=ear, pd=pd, shape=shape, kind=kind,
                  skew=lambda f: sk * (f ** 1.7 - 0.25 * f), rake=lambda f: -rk * f,
                  thick=lambda f: thick0 * (1 - 0.75 * f) + 0.03, tip_bend=tip_bend)
    hl0 = max(z1 - z0 + B * 0.03, B * 0.12) if hub_len is None else hub_len * B
    zt, zb = (z0 + z1) / 2 + hl0 / 2, (z0 + z1) / 2 - hl0 / 2
    if cp:
        # controllable pitch: big round hub, blades on round palms (flanges) with bolts
        with rotor.sp((0, 0, (zt + zb) / 2)):
            prof = [(rh * 0.85, zt), (rh, zt - hl0 * 0.2), (rh * 1.02, (zt + zb) / 2), (rh, zb + hl0 * 0.2), (rh * 0.8, zb)]
            rotor.revolve(DARK if mat != DARK else HULL, [(0.0, zt)] + prof + [(0.0, zb)], seg)
        for i in range(nb):
            ang = 2 * PI * i / nb
            d = np.array([math.cos(ang), math.sin(ang), 0.0])
            pr = rh * 0.62
            rotor.cylz(mat, mat, d * rh * 0.86 + Z * ((zt + zb) / 2), d, pr, rh * 0.16, max(10, seg // 2))
            bolts(rotor, STEEL, d * rh * 1.02 + Z * ((zt + zb) / 2), d, pr * 0.8, 6, B * 0.006)
    else:
        boss(rotor, mat, zb, zt, rh * 0.98, rh * 0.86, seg, B)
    # cone nut aft (towards -Z), within the box
    nl = min(B * 0.2, (zb - (-h)) - B * 0.015)
    rotor.nut(nut_mat or mat, (0, 0, zb), (0, 0, -1), rh * (0.98 if not cp else 0.8), nl, seg, blunt=0.15)
    zr = 0.0
    fixed = SMesh()
    stern_tube(fixed, B, a, zt + B * 0.01, rh * (0.86 if not cp else 0.82), lv, mat=housing)
    return fixed, rotor, I3, np.array([0.0, 0.0, zr])


def contra(B, n, cell):
    lv = lod(B)
    seg = lv[0]
    h = B / 2
    a = mount_half(n, cell)
    rh = B * 0.09
    R1, R2 = B * 0.47, B * 0.43
    ear = 0.5
    rotor = SMesh()
    sk = math.radians(14)
    z0, z1 = prop(rotor, BRONZE, 4, R2, rh, 2 * R2, lv, ear=ear, pd=0.95, phase=PI / 4, skew=lambda f: sk * f ** 1.7,
                  thick=lambda f: 0.18 * (1 - 0.75 * f) + 0.03)
    hl = z1 - z0 + B * 0.02
    boss(rotor, BRONZE, (z0 + z1) / 2 - hl / 2, (z0 + z1) / 2 + hl / 2, rh * 0.95, rh, seg, B)
    nl = B * 0.16
    rotor.nut(BRONZE, (0, 0, (z0 + z1) / 2 - hl / 2), (0, 0, -1), rh * 0.95, nl, seg)
    # place: nut tip at -h + margin
    zr = -h + B * 0.02 + nl + hl / 2 - (z0 + z1) / 2
    fixed = SMesh()
    # front (forward, +Z) set: opposite blade hand, on its own hub right ahead of the rear set. It is part of the
    # rotor so both screws spin: the game spins only one subpart per thruster, and true opposite rotation would need
    # a script, which Xbox can't run, so both sets turn together (same direction).
    fz = zr + (z1 + z0) / 2 + hl / 2 + B * 0.015
    fr = SMesh()
    q0, q1 = prop(fr, BRONZE, 4, R1, rh, 2 * R1, lv, ear=ear, pd=1.0, spin=-1, skew=lambda f: sk * f ** 1.7,
                  thick=lambda f: 0.18 * (1 - 0.75 * f) + 0.03)
    fh = q1 - q0 + B * 0.02
    rotor.merge(fr, None, (0, 0, fz + fh / 2 - (q0 + q1) / 2 - zr))
    boss(rotor, BRONZE, fz - zr, fz - zr + fh, rh, rh * 1.02, seg, B)
    # short steel shaft with a seam ring joining the two hubs (they now turn as one part)
    zg = (z0 + z1) / 2 + hl / 2
    rotor.cylz(STEEL, None, (0, 0, zg - B * 0.002), Z, rh * 0.8, fz - zr - zg + B * 0.004, seg)
    seam(rotor, (0, 0, zg), Z, rh * 0.95, B, seg)
    stern_tube(fixed, B, a, fz + fh, rh * 1.02, lv)
    return fixed, rotor, I3, np.array([0.0, 0.0, zr])


def nozzle_profile(Ri, Ro, L, zc):
    """Kort nozzle (19A-like) section as a closed (r, z) outline; water comes in at +Z (inlet) and leaves at -Z."""
    t = Ro - Ri
    return [(Ri + t * 0.55, zc + L / 2), (Ri + t * 0.85, zc + L * 0.45), (Ro, zc + L * 0.3), (Ro, zc - L * 0.05),
            (Ro - t * 0.25, zc - L * 0.35), (Ri + t * 0.2, zc - L / 2), (Ri + t * 0.03, zc - L * 0.48),
            (Ri, zc - L * 0.1), (Ri, zc + L * 0.08), (Ri + t * 0.12, zc + L * 0.32), (Ri + t * 0.3, zc + L * 0.46)]


def kort(B, n, cell):
    lv = lod(B)
    seg = max(lv[0], 16)
    h = B / 2
    a = mount_half(n, cell)
    Ro, Ri = B * 0.48, B * 0.405
    R = Ri - B * 0.008
    rh = B * 0.09
    rotor = SMesh()
    z0, z1 = prop(rotor, BRONZE, 4, R, rh, 2 * R, lv, ear=0.62, pd=1.0, shape="wide", kind="foil",
                  thick=lambda f: 0.16 * (1 - 0.6 * f) + 0.04)
    hl = z1 - z0 + B * 0.02
    zb = (z0 + z1) / 2 - hl / 2
    boss(rotor, BRONZE, zb, zb + hl, rh, rh * 0.95, seg, B)
    rotor.nut(BRONZE, (0, 0, zb), (0, 0, -1), rh, B * 0.14, seg)
    zr = -B * 0.12
    L = B * 0.5
    fixed = SMesh()
    fixed.revolve(HULL, nozzle_profile(Ri, Ro, L, zr), seg * 2)
    for zz in (zr + L * 0.12, zr - L * 0.02):                            # weld seams round the nozzle shell
        seam(fixed, (0, 0, zz), Z, Ro, B, seg * 2)
    for sx in (-1, 1):                                                   # anodes on the nozzle flanks
        anode(fixed, (sx * Ro, -B * 0.1, zr + L * 0.05), (sx, 0, 0), Z, B, 0.9)
    zt = zr + zb + hl
    stern_tube(fixed, B, a, zt + B * 0.008, rh * 0.95, lv, fins=False)
    # struts from the stern tube to the nozzle inlet (upstream of the blades)
    zs = zr + L * 0.38
    for k in range(4):
        ang = PI / 4 + k * PI / 2
        d = np.array([math.cos(ang), math.sin(ang), 0.0])
        rr = rh * 1.2 + (zs - zt) * 0 + B * 0.05
        p0 = d * rr + Z * (zs + B * 0.06)
        p1 = d * (Ri + (Ro - Ri) * 0.3) + Z * zs
        fixed.beamz(DARK, p0, p1, B * 0.05, B * 0.016, up=(0, 0, 1))
    # headbox (rudder-stock style) on top joining the nozzle to the flange region
    hx, y0, y1, za, zb2 = B * 0.03, Ro * 0.92, Ro - B * 0.01, zr - L * 0.2, zr + L * 0.38
    e = B * 0.008                                                        # chamfered top edges
    fixed.hullz(HULL, [np.array([x, y0, z]) for x in (-hx, hx) for z in (za, zb2)] +
                [np.array([x, y1 - e, z]) for x in (-hx, hx) for z in (za, zb2)] +
                [np.array([x, y1, z]) for x in (-hx + e, hx - e) for z in (za + e, zb2 - e)])
    return fixed, rotor, I3, np.array([0.0, 0.0, zr])


def pumpjet(B, n, cell):
    lv = lod(B)
    seg = max(lv[0], 16)
    h = B / 2
    a = mount_half(n, cell)
    Ro, Ri = B * 0.48, B * 0.36
    L = B * 0.62
    zc = -B * 0.12
    R = Ri - B * 0.008
    rh = B * 0.12
    rotor = SMesh()
    z0, z1 = prop(rotor, VDARK, 9, R, rh, 2 * R, (lv[0], max(4, lv[1] - 2), max(4, lv[2] - 1)), ear=0.9, pd=1.2,
                  shape="wide", kind="foil", skew=lambda f: math.radians(25) * f ** 1.5,
                  thick=lambda f: 0.12 * (1 - 0.6 * f) + 0.03)
    hl = z1 - z0 + B * 0.02
    rotor.cylz(DARK, DARK, (0, 0, (z0 + z1) / 2 - hl / 2), Z, rh, hl, seg)
    zr = zc + L * 0.18
    fixed = SMesh()
    t = Ro - Ri
    prof = [(Ri + t * 0.4, zc + L / 2), (Ri + t * 0.8, zc + L * 0.45), (Ro, zc + L * 0.3), (Ro, zc - L * 0.1),
            (Ri + t * 0.55, zc - L * 0.45), (Ri + t * 0.25, zc - L / 2), (Ri, zc - L * 0.35), (Ri, zc + L * 0.3),
            (Ri + t * 0.15, zc + L * 0.46)]
    fixed.revolve(HULL, prof, seg * 2)
    for zz in (zc + L * 0.15, zc - L * 0.05):
        seam(fixed, (0, 0, zz), Z, Ro, B, seg * 2)
    for sx in (-1, 1):
        anode(fixed, (sx * Ro, 0, zc + L * 0.05), (sx, 0, 0), Z, B, 0.9)
    # hub body: forward fairing from the stern tube, aft tail cone carrying the stator row
    zt = zr + (z0 + z1) / 2 + hl / 2
    stern_tube(fixed, B, a, zt + B * 0.008, rh, lv, fins=False)
    ztail = zr + (z0 + z1) / 2 - hl / 2 - B * 0.008
    fixed.cylz(DARK, None, (0, 0, ztail), (0, 0, -1), rh, B * 0.1, seg, r1=rh * 0.92)
    fixed.nut(DARK, (0, 0, ztail - B * 0.1), (0, 0, -1), rh * 0.92, min(B * 0.22, ztail - B * 0.1 + h - B * 0.02), seg, blunt=0.1)
    # stator vanes (fixed, 11) behind the rotor
    zs = ztail - B * 0.06
    nsv = 11
    sv_lv = (seg, max(3, lv[1] - 3), max(4, lv[2] - 2))
    for i in range(nsv):
        blade(fixed, DARK, rh * 0.95, Ri + B * 0.01, 2 * PI * i / nsv + 0.1, sv_lv[1], sv_lv[2],
              lambda f: B * 0.09, 3.0, 2 * R, zc=zs, thick=lambda f: 0.1, kind="sym", spin=-1)
    return fixed, rotor, I3, np.array([0.0, 0.0, zr])


def strut(m, mat, x0, top, bottom, z, chord, thick, seg):
    """Streamlined vertical strut (lens section) from y=top to y=bottom, centred on z, leading edge at +Z."""
    prof = []
    for i in range(seg // 2 + 1):
        u = i / (seg // 2)
        zz = chord / 2 - u * chord
        w = thick / 2 * (1 - (2 * u - 0.6) ** 2 / 1.96) ** 0.6 if True else 0
        prof.append((w, zz))
    pts = [(x, zz) for x, zz in prof] + [(-x, zz) for x, zz in prof[::-1][1:-1]]
    ctr = np.array([x0, (top + bottom) / 2, z])
    with m.sp(ctr):
        n = len(pts)
        for i in range(n):
            (xa, za), (xb, zb) = pts[i], pts[(i + 1) % n]
            m.quad(mat, (x0 + xa, top, z + za), (x0 + xb, top, z + zb), (x0 + xb, bottom, z + zb), (x0 + xa, bottom, z + za))
        cb = np.array([x0, bottom, z])
        for i in range(n):
            (xa, za), (xb, zb) = pts[i], pts[(i + 1) % n]
            m.tri(mat, cb, (x0 + xb, bottom, z + zb), (x0 + xa, bottom, z + za))
            m.tri(mat, np.array([x0, top, z]), (x0 + xa, top, z + za), (x0 + xb, top, z + zb))


def strut_root(m, yt, z, chord, thick, B):
    """Flared bracket where a pod strut meets the slewing ring."""
    yb = yt - B * 0.07
    pts = []
    for y, c, w in ((yt, chord * 1.22, thick * 1.9), (yb, chord * 0.92, thick * 0.92)):
        for zz in (-c / 2, c / 2):
            for x in (-w / 2, w / 2):
                pts.append(np.array([x, y, z + zz]))
        pts.append(np.array([0.0, y, z + c / 2 + chord * 0.05]))           # pointed leading/trailing edges
        pts.append(np.array([0.0, y, z - c / 2 - chord * 0.05]))
    m.hullz(HULL, pts)


def pod(B, n, cell, kind):
    """Azimuth pods hanging under the hull: flange on the top face, slewing ring, strut, pod and propeller."""
    lv = lod(B)
    seg = max(lv[0], 14)
    h = B / 2
    a = mount_half(n, cell)
    fixed = SMesh()
    flange(fixed, DARK, "top", a, B)
    flange_bolts(fixed, "top", a, B)
    # slewing ring / turntable under the flange
    yt = h - B * 0.03
    rr = min(a * 0.9, B * 0.2)
    fixed.cylz(HULL, HULL, (0, yt, 0), (0, -1, 0), rr, B * 0.05, seg)
    fixed.cylz(STEEL, STEEL, (0, yt - B * 0.05, 0), (0, -1, 0), rr * 0.86, B * 0.025, seg)
    bolts(fixed, STEEL, (0, yt - B * 0.05, 0), (0, -1, 0), rr * 0.93, 12, B * 0.008)
    rotor = SMesh()
    if kind == "zdrive":
        Ro, Ri = B * 0.29, B * 0.24
        R = Ri - B * 0.006
        rh = B * 0.075
        yax = -h + Ro + B * 0.02
        z0, z1 = prop(rotor, BRONZE, 4, R, rh, 2 * R, lv, ear=0.65, pd=1.0, shape="wide", kind="foil",
                      thick=lambda f: 0.16 * (1 - 0.6 * f) + 0.04)
        hl = z1 - z0 + B * 0.02
        zb = (z0 + z1) / 2 - hl / 2
        boss(rotor, BRONZE, zb, zb + hl, rh, rh * 0.95, seg, B)
        rotor.nut(BRONZE, (0, 0, zb), (0, 0, -1), rh, B * 0.09, seg)
        Ln = B * 0.36
        zn = -h + B * 0.02 + Ln / 2
        zr = zn + Ln * 0.05
        fixed.revolve(HULL, nozzle_profile(Ri, Ro, Ln, zn), seg * 2, ctr=(0, yax, 0))
        # gear pod (lower gearbox) forward of the propeller
        zpb = zr + zb + hl + B * 0.006
        pr = B * 0.085
        fixed.cylz(HULL, None, (0, yax, zpb), Z, rh * 0.95, B * 0.03, seg, r1=pr)
        fixed.cylz(HULL, None, (0, yax, zpb + B * 0.03), Z, pr, B * 0.2, seg)
        fixed.domez(HULL, (0, yax, zpb + B * 0.23), Z, pr, B * 0.1, seg, 5)
        seam(fixed, (0, yax, zpb + B * 0.03), Z, pr, B, seg)
        seam(fixed, (0, yax, zpb + B * 0.23), Z, pr, B, seg)
        seam(fixed, (0, yax, zn), Z, Ro, B, seg * 2)
        for sx in (-1, 1):
            anode(fixed, (sx * pr, yax, zpb + B * 0.13), (sx, 0, 0), Z, B, 0.6)
        # strut from turntable to pod, and a skeg fin under the pod
        strut(fixed, HULL, 0.0, yt - B * 0.07, yax + pr * 0.5, zpb + B * 0.14, B * 0.26, B * 0.08, seg)
        strut_root(fixed, yt - B * 0.075, zpb + B * 0.14, B * 0.26, B * 0.08, B)
        fixed.hullz(DARK, [np.array([x, y, z]) for x in (-B * 0.012, B * 0.012) for y, z in
                           ((yax - pr * 0.6, zpb + B * 0.04), (yax - pr * 0.6, zpb + B * 0.24), (yax - Ro * 0.98 + B * 0.02, zpb + B * 0.08))])
        # nozzle support: ring bracket from the pod to the nozzle top
        fixed.beamz(DARK, (0, yax + pr * 0.6, zpb + B * 0.04), (0, yax + Ri + B * 0.01, zn + Ln * 0.25), B * 0.035, B * 0.04, up=(1, 0, 0))
        return fixed, rotor, I3, np.array([0.0, yax, zr])
    # azipod: torpedo motor pod, pulling propeller at its forward (+Z) end
    R = B * 0.3
    rh = B * 0.07
    yax = -h + R + B * 0.02
    z0, z1 = prop(rotor, BRONZE, 4, R, rh, 2 * R, lv, ear=0.7, pd=1.05, shape="std",
                  skew=lambda f: math.radians(20) * f ** 1.8, thick=lambda f: 0.18 * (1 - 0.75 * f) + 0.03)
    hl = z1 - z0 + B * 0.02
    zb = (z0 + z1) / 2 - hl / 2
    rotor.cylz(BRONZE, None, (0, 0, zb), Z, rh * 1.0, hl, seg, r1=rh * 0.95)
    seam(rotor, (0, 0, zb + hl), Z, rh * 0.95, B, seg)
    rotor.nut(BRONZE, (0, 0, zb + hl), Z, rh * 0.95, B * 0.1, seg)          # spinner points forward (+Z)
    zr = h - B * 0.02 - B * 0.1 - hl - zb                                     # spinner tip at +h - margin
    pr = B * 0.12
    zfront = zr + zb - B * 0.006
    fixed.cylz(HULL, None, (0, yax, zfront), (0, 0, -1), rh * 1.0, B * 0.04, seg, r1=pr * 0.9)
    fixed.cylz(HULL, None, (0, yax, zfront - B * 0.04), (0, 0, -1), pr * 0.9, B * 0.06, seg, r1=pr)
    Lp = B * 0.32
    fixed.cylz(HULL, None, (0, yax, zfront - B * 0.1), (0, 0, -1), pr, Lp, seg)
    zend = zfront - B * 0.1 - Lp
    fixed.nut(HULL, (0, yax, zend), (0, 0, -1), pr, min(B * 0.25, zend + h - B * 0.02), seg, blunt=0.2)
    for zz in (zfront - B * 0.13, zfront - B * 0.1 - Lp * 0.8):                # cooling bands
        fixed.cylz(DARK, None, (0, yax, zz), (0, 0, -1), pr + max(B * 0.0018, 0.002), B * 0.015, seg)
    strut(fixed, HULL, 0.0, yt - B * 0.07, yax + pr * 0.4, zfront - B * 0.24, B * 0.3, B * 0.09, seg)
    strut_root(fixed, yt - B * 0.075, zfront - B * 0.24, B * 0.3, B * 0.09, B)
    for zz in (zfront - B * 0.04, zfront - B * 0.1, zend):                    # weld seams on the pod casing
        seam(fixed, (0, yax, zz), Z, pr * (0.9 if zz == zfront - B * 0.04 else 1.0), B, seg)
    for sx in (-1, 1):
        anode(fixed, (sx * pr, yax - pr * 0.25, zend + Lp * 0.45), (sx, -0.3, 0), Z, B, 0.7)
    # bottom fin
    fixed.hullz(DARK, [np.array([x, y, z]) for x in (-B * 0.01, B * 0.01) for y, z in
                       ((yax - pr * 0.7, zend + B * 0.06), (yax - pr * 0.7, zend + B * 0.26), (yax - pr - B * 0.12, zend + B * 0.04))])
    return fixed, rotor, I3, np.array([0.0, yax, zr])


def square_bore_face(m, mat, z, half, r, seg, ref):
    """Square plate at z with a round hole of radius r (one end of the tunnel block)."""
    with m.sp(ref):
        for i in range(seg):
            a0, a1 = 2 * PI * i / seg, 2 * PI * (i + 1) / seg

            def edge(a):
                c, s = math.cos(a), math.sin(a)
                k = half / max(abs(c), abs(s))
                return np.array([c * k, s * k, z])
            m.quad(mat, np.array([math.cos(a0) * r, math.sin(a0) * r, z]), np.array([math.cos(a1) * r, math.sin(a1) * r, z]),
                   edge(a1), edge(a0))


def tunnel_frame(m, B, h, hb, hz, hs, rb, seg):
    """What makes the tunnel thruster a machine and not a cube: edge frame, ribs, hatches and bolted mouth rings."""
    w = B * 0.042
    e = B * 0.007
    c, k = hb - w / 2, h - w / 2
    for sx in (-1, 1):
        for sy in (-1, 1):                                               # twelve bevelled edge beams, long ones between
            m.bevelz(HULL2, (sx * c - w / 2, sy * c - w / 2, -h), (sx * c + w / 2, sy * c + w / 2, h), e)
    f = w - 2 * max(0.02 * w, 0.0016)                                    # a little thinner: no two faces in one plane
    for z in (-k, k):
        for sx in (-1, 1):
            m.bevelz(HULL2, (sx * c - f / 2, -c, z - f / 2), (sx * c + f / 2, c, z + f / 2), e)
            m.bevelz(HULL2, (-c, sx * c - f / 2, z - f / 2), (c, sx * c + f / 2, z + f / 2), e)
    t = hb - hs                                                          # room between plate and outer edge
    for sx in (-1, 1):
        for zz in (-B * 0.2, B * 0.2):                                   # two frames (ribs) round the unit
            r = t * 0.8
            m.bevelz(HULL2, (sx * hs - r, -c, zz - B * 0.012), (sx * hs + r, c, zz + B * 0.012), e * 0.5)
            m.bevelz(HULL2, (-c, sx * hs - r, zz - B * 0.012), (c, sx * hs + r, zz + B * 0.012), e * 0.5)
    # motor cover on top, inspection hatches on the flanks, anodes
    m.cylz(DARK, DARK, (0, hs - B * 0.004, 0), (0, 1, 0), B * 0.135, B * 0.004 + t * 0.45, seg)
    m.cylz(HULL, HULL, (0, hs, 0), (0, 1, 0), B * 0.1, t * 0.62, seg)
    bolts(m, STEEL, (0, hs + t * 0.45, 0), (0, 1, 0), B * 0.118, 12, B * 0.0055)
    m.cylz(DARK, DARK, (0, -hs + B * 0.004, 0), (0, -1, 0), B * 0.085, B * 0.004 + t * 0.45, seg)
    bolts(m, STEEL, (0, -hs - t * 0.45, 0), (0, -1, 0), B * 0.07, 8, B * 0.0055)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (hs - B * 0.004), sx * (hs + t * 0.45)))
        m.bevelz(DARK, (x0, -B * 0.13, -B * 0.12), (x1, B * 0.13, B * 0.12), e * 0.5)
        for y in (-0.112, 0.0, 0.112):
            for z in (-0.102, 0.102):
                if not DETAIL:
                    m.cylz(STEEL, STEEL, (sx * (hs + t * 0.44), y * B, z * B), (sx, 0, 0), B * 0.0055, t * 0.2, 6)
        for z in (-0.33, 0.33):
            anode(m, (sx * hs, B * 0.0, z * B), (sx, 0, 0), (0, 1, 0), B, 1.1)
            for y in (-0.3, 0.3):
                anode(m, (sx * hs, y * B, z * B), (sx, 0, 0), (0, 1, 0), B, 1.1)
    # bolted ring round each mouth, corner plates
    for sz in (-1, 1):
        zz = sz * hz
        top = sz * (h - B * 0.007)
        prof = [(rb + B * 0.008, zz - sz * B * 0.004), (rb + B * 0.008, top), (rb + B * 0.03, top), (rb + B * 0.0345, zz - sz * B * 0.004)]
        m.revolve(DARK, prof if sz > 0 else prof[::-1], seg)
        bolts(m, STEEL, (0, 0, top), (0, 0, sz), rb + B * 0.0235, 24, B * 0.0055)
        for sx in (-1, 1):
            for sy in (-1, 1):
                q = hb - w * 0.9
                g = B * 0.1
                tri = [np.array([sx * q, sy * q, 0]), np.array([sx * (q - g), sy * q, 0]), np.array([sx * q, sy * (q - g), 0])]
                m.hullz(DARK, [p_ + Z * z_ for p_ in tri for z_ in (zz - sz * B * 0.004, zz + sz * B * 0.009)])
                if not DETAIL:
                    for a_, b_ in ((0.26, 0.26), (0.62, 0.17), (0.17, 0.62)):
                        m.cylz(STEEL, STEEL, (sx * (q - g * a_), sy * (q - g * b_), zz + sz * B * 0.0085), (0, 0, sz), B * 0.007, B * 0.006, 6)


def tunnel(B, n, cell):
    lv = lod(B)
    seg = max(lv[0], 16) // 4 * 4
    h = B / 2
    hb = h * 0.995
    rb = B * 0.42
    fixed = SMesh()
    dz, ds = B * 0.02, B * 0.018                                         # how deep the plates lie inside the edge frame
    hz, hs = h - dz, hb - ds
    for z in (hz, -hz):                                                  # end plates with the round tunnel mouth
        square_bore_face(fixed, HULL, z, hb - B * 0.004, rb, seg, (0, 0, 0))
    with fixed.sp((0, 0, 0)):                                            # four outer sides
        for sx in (-1, 1):
            fixed.quad(HULL, (sx * hs, -hs, -hz), (sx * hs, hs, -hz), (sx * hs, hs, hz), (sx * hs, -hs, hz))
            fixed.quad(HULL, (-hs, sx * hs, -hz), (hs, sx * hs, -hz), (hs, sx * hs, hz), (-hs, sx * hs, hz))
    tunnel_frame(fixed, B, h, hb, hz, hs, rb, seg)
    fixed.bore(VDARK, (0, 0, -h + B * 0.006), Z, rb, B - B * 0.012, seg)
    for z in (h, -h):                                                    # rolled mouth lip
        fixed.torus(STEEL, (0, 0, z - math.copysign(B * 0.012, z)), Z, rb + B * 0.004, B * 0.013, seg, 6)
    # protective grating at both ends: flat vertical bars, round cross bars behind them, a frame ring
    nbar = 5 if B < 1.6 else 9
    ncross = 3 if B < 1.6 else 5
    for z in (h - B * 0.04, -h + B * 0.04):
        zi = z + math.copysign(B * 0.02, -z)                             # cross bars sit just inside the flat bars
        for k in range(nbar):
            x = (k - (nbar - 1) / 2) * 2 * rb / (nbar + 1)
            y = math.sqrt(max(rb * rb - x * x, 0)) * 0.995
            fixed.beamz(STEEL, (x, -y, z), (x, y, z), B * 0.012, B * 0.03, up=(0, 0, 1))
        for k in range(ncross):
            y = (k - (ncross - 1) / 2) * 2 * rb / (ncross + 1)
            x = math.sqrt(max(rb * rb - y * y, 0)) * 0.995
            fixed.cylz(STEEL, STEEL, (-x, y, zi), (1, 0, 0), B * 0.007, 2 * x, 6)
        fixed.torus(DARK, (0, 0, (z + zi) / 2), Z, rb - B * 0.01, B * 0.012, seg, 6)
    # gear pod in the middle of the tunnel on a vertical column (motor sits above in the hull)
    pr = B * 0.1
    zp = B * 0.1
    fixed.cylz(HULL, None, (0, 0, zp - B * 0.02), Z, pr * 0.85, B * 0.16, seg, r1=pr)
    fixed.domez(HULL, (0, 0, zp + B * 0.14), Z, pr, B * 0.08, seg, 4)
    strut(fixed, HULL, 0.0, rb + B * 0.01, pr * 0.5, zp + B * 0.07, B * 0.17, B * 0.05, seg)
    rotor = SMesh()
    R = rb - B * 0.01
    rh = B * 0.085
    z0, z1 = prop(rotor, BRONZE, 4, R, rh, 2 * R, lv, ear=0.75, pd=0.8, shape="wide", kind="sym",
                  thick=lambda f: 0.16 * (1 - 0.6 * f) + 0.04)
    hl = z1 - z0 + B * 0.02
    zb = (z0 + z1) / 2 - hl / 2
    rotor.cylz(BRONZE, None, (0, 0, zb), Z, rh, hl, seg)
    rotor.nut(BRONZE, (0, 0, zb), (0, 0, -1), rh, B * 0.08, seg)
    zr = zp - B * 0.02 - (zb + hl)
    return fixed, rotor, I3, np.array([0.0, 0.0, zr])


def rimdrive(B, n, cell):
    lv = lod(B)
    seg = max(lv[0], 16) * 2
    h = B / 2
    fixed = SMesh()
    Ro, Ri = B * 0.48, B * 0.37
    L = B * 0.34
    zc = -B * 0.06
    t = Ro - Ri
    prof = [(Ri + t * 0.3, zc + L / 2), (Ro - t * 0.15, zc + L / 2), (Ro, zc + L * 0.35), (Ro, zc - L * 0.35),
            (Ro - t * 0.15, zc - L / 2), (Ri + t * 0.3, zc - L / 2), (Ri, zc - L * 0.38), (Ri, zc + L * 0.38)]
    fixed.revolve(HULL, prof, seg)
    fixed.torus(DARK, (0, 0, zc), Z, Ro + B * 0.002, B * 0.012, seg, 6)                 # motor band
    for zz in (zc + L * 0.3, zc - L * 0.3):
        seam(fixed, (0, 0, zz), Z, Ro - B * 0.001, B, seg)
    # back frame: square outline on the back face with four arms to the ring
    w = B * 0.035
    hb = h * 0.995 - w / 2
    zf = h - w / 2
    e = B * 0.006
    for s_ in (-1, 1):                                                     # wide bevelled frame plates, bolted along their length
        m0, m1 = sorted((s_ * (hb + w / 2), s_ * (hb - w * 1.1)))
        fixed.bevelz(DARK, (m0, -hb - w / 2, zf - w / 2), (m1, hb + w / 2, h), e)
        d_ = max(w * 0.04, 0.0016)
        fixed.bevelz(DARK, (-hb, m0, zf - w / 2 + d_), (hb, m1, h - d_), e)
        for q in (-0.5, -0.25, 0.0, 0.25, 0.5):
            if not DETAIL:
                fixed.cylz(STEEL, STEEL, (s_ * (hb - w * 0.3), q * B * 0.8, zf - w * 0.48), (0, 0, -1), w * 0.2, w * 0.2, 6)
                fixed.cylz(STEEL, STEEL, (q * B * 0.8, s_ * (hb - w * 0.3), zf - w * 0.44), (0, 0, -1), w * 0.2, w * 0.2, 6)
    for k in range(4):
        ang = PI / 4 + k * PI / 2
        d = np.array([math.cos(ang), math.sin(ang), 0.0])
        corner = np.array([math.copysign(hb - w * 0.7, d[0]), math.copysign(hb - w * 0.7, d[1]), zf - w / 2])
        foot = d * (Ro - t * 0.5) + Z * (zc + L * 0.4)
        fixed.beamz(HULL2, corner, foot, w * 1.5, w * 0.9, up=(0, 0, 1))
        fixed.beamz(DARK, corner - Z * w * 0.2, foot - Z * w * 0.1, w * 0.45, w * 1.7, up=(0, 0, 1))   # stiffening web
        fixed.cylz(DARK, DARK, d * (Ro - t * 0.5) + Z * (zc + L * 0.42), Z, w * 1.15, L * 0.12, max(8, seg // 4))   # foot on the ring
        sx_, sy_ = math.copysign(1.0, d[0]), math.copysign(1.0, d[1])        # corner gusset plate and bolt
        cpt = np.array([sx_ * hb, sy_ * hb, 0.0])
        tri = [cpt, cpt - np.array([sx_ * w * 2.2, 0, 0]), cpt - np.array([0, sy_ * w * 2.2, 0])]
        fixed.hullz(DARK, [p + Z * zz for p in tri for zz in (zf - w * 0.65, zf + w * 0.5)])
        if not DETAIL:
            fixed.cylz(STEEL, STEEL, cpt - np.array([sx_ * w * 0.75, sy_ * w * 0.75, 0]) + Z * (zf - w * 0.65), (0, 0, -1), w * 0.22, w * 0.25, 6)
    # power box on the lower frame plate with its cable up to the motor ring
    yb = -hb + w * 0.3
    fixed.bevelz(HULL, (-B * 0.07, yb - w * 0.3, zf - w * 2.6), (B * 0.07, yb + w * 1.6, zf - w * 0.4), e)
    fixed.bevelz(DARK, (-B * 0.05, yb + w * 0.05, zf - w * 2.75), (B * 0.05, yb + w * 1.25, zf - w * 2.5), e * 0.5)
    if DETAIL < 2:
        for sx_ in (-1, 1):
            fixed.cylz(SDARK, None, (sx_ * B * 0.035, yb + w * 0.7, zf - w * 2.6), (0, -0.12, -1), w * 0.24, zf - w * 2.6 - zc - L * 0.42, 8)
    # rotor: inner rim ring with blades pointing inwards, empty centre
    rotor = SMesh()
    rr0, rr1 = Ri - B * 0.006, Ri - B * 0.04
    rotor.revolve(SHINY, [(rr0, L * 0.3), (rr0, -L * 0.3), (rr1, -L * 0.26), (rr1, L * 0.26)], seg)
    nb = 7
    rin = B * 0.13
    lvb = lod(B)
    for i in range(nb):
        # blade from the rim (root) inwards to rin (free tip); built as an outward blade then flipped in radius
        bm = SMesh()
        blade(bm, SHINY, rin / 0.9, rr1 + B * 0.01, 2 * PI * i / nb, lvb[1], lvb[2],
              lambda f: B * (0.12 + 0.07 * f), 1.1, 2 * rr1, thick=lambda f: 0.12, kind="foil",
              skew=lambda f: math.radians(-18) * (1 - f) ** 1.5)
        rotor.merge(bm)
    return fixed, rotor, I3, np.array([0.0, 0.0, zc])


def vsp(B, n, cell):
    """Voith-Schneider: rotor plate flush with the top, 5 vertical blades hanging down, guard plate below."""
    lv = lod(B)
    seg = max(lv[0], 16)
    h = B / 2
    fixed = SMesh()
    hb = h * 0.99
    t = B * 0.035
    # top housing plate (full face) with a round recess ring
    fixed.bevelz(DARK, (-hb, h - t, -hb), (hb, h, hb), t * 0.4)
    Rp = B * 0.42
    fixed.cylz(STEEL, None, (0, h - t, 0), (0, -1, 0), Rp + B * 0.012, B * 0.02, seg * 2)
    seam(fixed, (0, h - t - B * 0.02, 0), (0, 1, 0), Rp + B * 0.012, B, seg * 2)
    # guard: ring plate below the blades, held by four posts at the corners
    yg = -h + B * 0.05
    fixed.revolve(HULL, [(Rp * 0.55, yg + B * 0.02), (Rp + B * 0.04, yg + B * 0.02), (Rp + B * 0.05, yg), (Rp + B * 0.04, yg - B * 0.02),
                         (Rp * 0.55, yg - B * 0.02)], seg * 2, axis=(0, 1, 0))
    for k in range(6):
        ang = 2 * PI * k / 6
        d = np.array([math.cos(ang), 0.0, math.sin(ang)])
        fixed.beamz(DARK, d * Rp * 0.57 + np.array([0, yg, 0]), d * (Rp + B * 0.03) + np.array([0, yg, 0]), B * 0.02, B * 0.03)
    for sx in (-1, 1):
        for sz in (-1, 1):
            p = np.array([sx * h * 0.86, 0, sz * h * 0.86])
            fixed.beamz(DARK, p + np.array([0, h - t, 0]), p + np.array([0, yg - B * 0.02, 0]), B * 0.03, B * 0.03)
            fixed.beamz(DARK, p + np.array([0, yg, 0]), _n(p) * (Rp + B * 0.035) + np.array([0, yg, 0]), B * 0.035, B * 0.025)
    # rotor in its own frame: Z = up (model +Y). Plate at z = 0, blades hang down (-Z)
    rotor = SMesh()
    tp = B * 0.03
    rotor.cylz(HULL, HULL, (0, 0, 0), (0, 0, -1), Rp, tp, seg * 2)
    rotor.cylz(DARK, DARK, (0, 0, -tp), (0, 0, -1), B * 0.1, B * 0.03, seg)
    bolts(rotor, STEEL, (0, 0, -tp), (0, 0, -1), Rp * 0.9, 10, B * 0.008)
    nb = 5
    rbl = Rp * 0.74
    Lb = (h - t - B * 0.012) - tp - (yg + B * 0.04)                            # blade length down to just above the guard
    cb = B * 0.17
    for i in range(nb):
        ang = 2 * PI * i / nb
        d = np.array([math.cos(ang), math.sin(ang), 0.0])
        tg = np.array([-math.sin(ang), math.cos(ang), 0.0])
        pitch = math.radians(14) * math.cos(ang)                            # blades at different angles (the cycloid)
        cd = tg * math.cos(pitch) + d * math.sin(pitch)
        nd = np.cross(Z, cd)
        prof, cam = section_ring("sym", max(4, lv[2]))
        top, bot = -tp + max(B * 0.004, 0.005), -tp - Lb                        # rooted inside the plate
        ctr = d * rbl
        rings, cams = [], []
        for zz, sc in ((top, 1.0), (top - Lb * 0.5, 1.0), (bot + Lb * 0.06, 0.92), (bot, 0.75)):
            rings.append([ctr + cd * x * cb * sc + nd * y * cb * 0.16 * sc + Z * zz for x, y in prof])
            cams.append([ctr + cd * x * cb * sc + nd * y * cb * 0.16 * sc + Z * zz for x, y in cam])
        loft(rotor, STEEL, rings, cams)
        rotor.cylz(DARK, DARK, ctr + Z * (-tp), (0, 0, -1), cb * 0.32, B * 0.03, max(8, seg // 2))       # blade bearing
    zr = h - t - B * 0.012
    return fixed, rotor, R_UP, np.array([0.0, zr, 0.0])


def paddle(B, n, cell):
    """Paddle wheel on a horizontal axle across the thrust axis (along X), half-cover paddle box on top."""
    lv = lod(B)
    seg = max(lv[0], 16)
    h = B / 2
    a = mount_half(n, cell, True)
    fixed = SMesh()
    for face in ("right", "left"):
        flange(fixed, DARK, face, a, B)
        flange_bolts(fixed, face, a, B)
    Rw = B * 0.43
    W = B * 0.36                                                          # half width of the wheel (along X)
    # paddle box: half cylinder on top + two side half-discs with sunburst ribs
    Rc0, Rc1 = B * 0.455, B * 0.485
    xs = W + B * 0.03
    # model: axle along X; angle measured in the Y-Z plane, upper half = y >= 0
    Rx = np.column_stack(([0, 1.0, 0], [0, 0, 1.0], [1.0, 0, 0]))         # local (x, y, z) -> model, local z = model X

    def cover(r0, r1, x0, x1, mat):
        for i in range(seg):
            a0, a1 = PI * i / seg, PI * (i + 1) / seg
            P = lambda aa, r, x: np.array([x, r * math.sin(aa), r * math.cos(aa)])
            am = (a0 + a1) / 2
            with fixed.sp(np.array([(x0 + x1) / 2, (r0 + r1) / 2 * math.sin(am), (r0 + r1) / 2 * math.cos(am)])):
                fixed.quad(mat, P(a0, r1, x0), P(a1, r1, x0), P(a1, r1, x1), P(a0, r1, x1))
                fixed.quad(mat, P(a0, r0, x1), P(a1, r0, x1), P(a1, r0, x0), P(a0, r0, x0))
                fixed.quad(mat, P(a0, r0, x0), P(a1, r0, x0), P(a1, r1, x0), P(a0, r1, x0))
                fixed.quad(mat, P(a0, r1, x1), P(a1, r1, x1), P(a1, r0, x1), P(a0, r0, x1))
        for aa in (0.0, PI):
            with fixed.sp(np.array([(x0 + x1) / 2, 0.0, (r0 + r1) / 2 * math.cos(aa) * 0.98])):
                P = lambda r, x: np.array([x, 0.0, r * math.cos(aa)])
                fixed.quad(mat, P(r0, x0), P(r1, x0), P(r1, x1), P(r0, x1))
    cover(Rc0, Rc1, -xs, xs, HULL)
    for sx in (-1, 1):                                                     # open side frames: arch, base rail, ribs
        xp = sx * (xs + B * 0.006)
        fixed.torus(HULL2, (xp, 0, 0), (1, 0, 0), Rc1 - B * 0.012, B * 0.014, seg, 6, a0=-PI / 2 + 0.015, a1=PI / 2 - 0.015)   # ends inside the rail
        fixed.beamz(HULL2, (xp, B * 0.004, -Rc1 * 0.985), (xp, B * 0.004, Rc1 * 0.985), B * 0.024, B * 0.024, up=(1, 0, 0))
        fixed.torus(DARK, (xp, 0, 0), (1, 0, 0), B * 0.1, B * 0.012, max(8, seg // 2), 6, a0=-PI / 2, a1=PI / 2)
        for k in range(1, 8):                                              # sunburst ribs
            aa = PI * k / 8
            d = np.array([0.0, math.sin(aa), math.cos(aa)])
            fixed.beamz(DARK, np.array([xp, 0, 0]) + d * B * 0.1, np.array([xp, 0, 0]) + d * (Rc1 - B * 0.02),
                        B * 0.014, B * 0.014, up=(1, 0, 0))
        # axle bearing bosses between the flange and the wheel
        fixed.cylz(DARK, DARK, (sx * (h - B * 0.03), 0, 0), (-sx, 0, 0), B * 0.07, h - B * 0.03 - W - B * 0.005, seg)
    # rotor (local z = model X): two rims with 8 spokes, axle, 8 flat paddles
    rotor = SMesh()
    nr = 8
    rotor.cylz(STEEL, STEEL, (0, 0, -W), Z, B * 0.045, 2 * W, seg)
    for zz in (-W + B * 0.02, W - B * 0.02):
        rotor.torus(HULL, (0, 0, zz), Z, Rw - B * 0.02, B * 0.016, seg * 2, 6)
        rotor.torus(HULL, (0, 0, zz), Z, Rw * 0.55, B * 0.012, seg, 6)
        rotor.cylz(DARK, DARK, (0, 0, zz - B * 0.03), Z, B * 0.08, B * 0.06, seg)
        for k in range(nr):
            ang = 2 * PI * (k + 0.5) / nr
            d = np.array([math.cos(ang), math.sin(ang), 0.0])
            rotor.beamz(HULL, d * B * 0.07 + Z * zz, d * (Rw - B * 0.02) + Z * zz, B * 0.018, B * 0.018, up=(0, 0, 1))
    for k in range(nr):
        ang = 2 * PI * k / nr
        d = np.array([math.cos(ang), math.sin(ang), 0.0])
        tg = np.cross(Z, d)
        rotor.oboxz(SDARK, d * (Rw - B * 0.075), d * B * 0.075, tg * B * 0.012, Z * (W - B * 0.005))
        rotor.beamz(DARK, d * (Rw - B * 0.15) + Z * (-W + B * 0.02), d * (Rw - B * 0.15) + Z * (W - B * 0.02), B * 0.012, B * 0.012)
    return fixed, rotor, R_SIDE, np.array([0.0, -B * 0.0, 0.0])


# ------------------------------------------------------------------------------------------------ the design list
# key, family, display name, builder(B, n, cell), mount faces (block sides), icon view (yaw, pitch)
DESIGNS = [
    ("Screw3", "Screw", "Ship Screw, 3 Blades", lambda B, n, c: screw(B, n, c, nb=3, ear=0.5, pd=1.0, shape="wide", skew_deg=10), "back"),
    ("Screw4", "Screw", "Ship Screw, 4 Blades", lambda B, n, c: screw(B, n, c, nb=4, ear=0.6, pd=0.95), "back"),
    ("Screw5", "Screw", "Ship Screw, 5 Blades", lambda B, n, c: screw(B, n, c, nb=5, ear=0.72, pd=0.9, skew_deg=16), "back"),
    ("ScrewCP", "Screw", "Controllable Pitch Screw, 4 Blades", lambda B, n, c: screw(B, n, c, nb=4, ear=0.55, pd=0.85, shape="narrow", skew_deg=8, cp=True, hubr=0.15, nut_mat=DARK, thick0=0.17), "back"),
    ("Scimitar7", "Special", "Scimitar Screw, 7 Blades (Submarine)", lambda B, n, c: screw(B, n, c, nb=7, ear=0.8, pd=1.15, shape="narrow", skew_deg=48, rake_deg=10, mat=BLACK, hubr=0.12, housing=VDARK, thick0=0.14), "back"),
    ("Skew5", "Special", "Highly Skewed Screw, 5 Blades", lambda B, n, c: screw(B, n, c, nb=5, ear=0.75, pd=1.0, shape="wide", skew_deg=36, rake_deg=4, thick0=0.15), "back"),
    ("TipRaked4", "Special", "Tip-Raked Screw, 4 Blades", lambda B, n, c: screw(B, n, c, nb=4, ear=0.62, pd=0.95, skew_deg=18, rake_deg=0, Rfrac=0.46,
                                                                                tip_bend=lambda f: B * 0.09 * max(0.0, (f - 0.7) / 0.3) ** 2.2), "back"),
    ("Cleaver3", "Special", "Surface-Piercing Cleaver, 3 Blades", lambda B, n, c: screw(B, n, c, nb=3, ear=0.62, pd=1.4, shape="cleaver", skew_deg=-6, rake_deg=12, mat=CHROME, kind="wedge", thick0=0.13), "back"),
    ("Kort4", "Ducted", "Kort Nozzle Propeller, 4 Blades", kort, "back"),
    ("PumpJet", "Ducted", "Pump-Jet", pumpjet, "back"),
    ("Contra4", "Contra", "Contra-Rotating Screws, 4+4 Blades", contra, "back"),
    ("ZDrive", "Azimuth", "Z-Drive Azimuth Thruster", lambda B, n, c: pod(B, n, c, "zdrive"), "top"),
    ("Azipod", "Azimuth", "Azipod (Pulling Propeller)", lambda B, n, c: pod(B, n, c, "azipod"), "top"),
    ("Tunnel", "Tunnel", "Tunnel Bow Thruster", tunnel, "sides4"),
    ("RimDrive", "Tunnel", "Rim-Drive Thruster (Hubless)", rimdrive, "backfull"),
    ("VoithSchneider", "Voith", "Voith-Schneider Propeller", vsp, "topfull"),
    ("PaddleWheel", "Paddle", "Paddle Wheel", paddle, "leftright"),
]
FAMILIES = [
    ("Screw", "Ship Screws", "Screw4"),
    ("Special", "Special Blades", "Scimitar7"),
    ("Ducted", "Ducted Propellers", "Kort4"),
    ("Contra", "Contra-Rotating Screws", "Contra4"),
    ("Azimuth", "Azimuth Pods", "Azipod"),
    ("Tunnel", "Tunnel and Rim Thrusters", "Tunnel"),
    ("Voith", "Voith-Schneider Propellers", "VoithSchneider"),
    ("Paddle", "Paddle Wheels", "PaddleWheel"),
]
SIZES = [1, 2, 3, 5, 7]
GRIDS = {"L": 2.5, "S": 0.5}
ICON_VIEW = {"top": (-35.0, 14.0), "topfull": (-35.0, 12.0), "leftright": (-40.0, 8.0)}


def model_tag(grid, n):
    """Small 5x5x5 is the same 2.5 m box as large 1x1x1: they share models."""
    return "L1" if (grid == "S" and n == 5) else "%s%d" % (grid, n)


def model_list():
    """Unique (design, tag, B, n, cell) to build."""
    seen = []
    for key, fam, disp, build, mount in DESIGNS:
        for g in ("L", "S"):
            for n in SIZES:
                tag = model_tag(g, n)
                if (key, tag) not in [(s[0], s[1]) for s in seen]:
                    seen.append((key, tag, n * GRIDS[g], n, GRIDS[g]))
    return seen


def build(key, B, n, cell):
    d = [x for x in DESIGNS if x[0] == key][0]
    fixed, rotor, R, t = d[3](B, n, cell)
    return fixed, rotor, np.asarray(R, float), np.asarray(t, float)


def swept_bounds(rotor, R, t):
    """Model-space bounds of the rotor turned through a full revolution."""
    P = np.array([p for P_, N_, T_ in rotor.parts.values() for p in P_])
    rad = np.sqrt(P[:, 0] ** 2 + P[:, 1] ** 2).max()
    z0, z1 = P[:, 2].min(), P[:, 2].max()
    corners = [np.array([x, y, z]) for x in (-rad, rad) for y in (-rad, rad) for z in (z0, z1)]
    W = np.array([R @ c + t for c in corners])
    return W.min(0), W.max(0)


def assembled(fixed, rotor, R, t, spin=0.0):
    m = SMesh().merge(fixed)
    m.merge(rotor, R @ rot_axis(Z, spin), t)
    return m


def subpart_dummy(m, R, t, file):
    m.dummies.append((SUBPART, R[:, 0], R[:, 1], R[:, 2], t, " file=" + file))


def construction(B, frac):
    """Shared build stage: yellow scaffold cube growing from the bottom, with a dark keel plate."""
    m = SMesh()
    h = B / 2 * 0.98
    w = B * 0.035
    top = -h + 2 * h * frac
    m.bevelz(DARK, (-h * 0.6, -h, -h * 0.6), (h * 0.6, -h + B * 0.03, h * 0.6), B * 0.01)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.beamz(YELLOW, (sx * (h - w / 2), -h, sz * (h - w / 2)), (sx * (h - w / 2), top, sz * (h - w / 2)), w, w)
    levels = sorted(set([-h + w / 2] + [y for y in np.linspace(-h + w / 2, h - w / 2, 4) if y <= top + 1e-6]))
    for y in levels:
        for (x0, z0), (x1, z1) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            m.beamz(YELLOW, (x0 * (h - w / 2), y, z0 * (h - w / 2)), (x1 * (h - w / 2), y, z1 * (h - w / 2)), w * 0.8, w * 0.8)
    if frac > 0.5:                                                       # diagonal braces and the hub frame
        for sx in (-1, 1):
            m.beamz(YELLOW, (sx * (h - w / 2), -h + w, -(h - w / 2)), (sx * (h - w / 2), min(top, h) - w, h - w / 2), w * 0.6, w * 0.6)
        m.cylz(STEEL, STEEL, (0, 0, h * 0.9), (0, 0, -1), B * 0.09, B * 0.5 * frac, 12)
    if frac >= 1.0:
        m.cylz(DARK, DARK, (0, -h * 0.2, 0), (0, 1, 0), B * 0.25, B * 0.04, 16)
    return m


def check_fit(name, fixed, rotor, R, t, B):
    h = B / 2 + B * 0.002
    a, b = fixed.bounds()
    c, d = swept_bounds(rotor, R, t)
    mn, mx = np.minimum(a, c), np.maximum(b, d)
    bad = (mn < -h).any() or (mx > h).any()
    return bad, mn, mx


def write_lods(key, B, n, cell, base, t0, out):
    """The two simpler versions of both parts. Returns the LOD lines for the full models and their triangle counts."""
    global DETAIL
    far, count = lod_distances(B), []
    lines = {"": [], "_Rotor": []}
    for level in (1, 2):
        DETAIL = level
        fixed, rotor, R, t = build(key, B, n, cell)
        if not np.allclose(t, t0):                                       # the hub is a little shorter with fewer segments
            rotor = SMesh().merge(rotor, None, np.linalg.inv(R) @ (t - t0))
        total = 0
        for part, mesh in (("", fixed), ("_Rotor", rotor)):
            name = "%s%s_LOD%d" % (base, part, level)
            total += write_gwm(mesh, os.path.join(out, name + ".gwm"))
            lines[part].append((far[level - 1], name))
        count.append(total)
    DETAIL = 0
    return lines, count


def do_one(args):
    key, tag, B, n, cell, out, icons, preview = args
    fixed, rotor, R, t = build(key, B, n, cell)
    base = "GW_Propeller_%s_%s" % (key, tag)
    bad, mn, mx = check_fit(base, fixed, rotor, R, t, B)
    subpart_dummy(fixed, R, t, base + "_Rotor")
    lods, simpler = write_lods(key, B, n, cell, base, t, out)
    nf = write_gwm(fixed, os.path.join(out, base + ".gwm"), lods=lods[""])
    nr = write_gwm(rotor, os.path.join(out, base + "_Rotor.gwm"), lods=lods["_Rotor"])
    msg = "%-40s fixed %6d  rotor %6d tris (written)  far %5d %5d  box %.1f m  extent %s .. %s%s" % (
        base, nf, nr, simpler[0], simpler[1], B, np.round(mn / B, 3).tolist(), np.round(mx / B, 3).tolist(),
        "  OUTSIDE THE BOX" if bad else "")
    mount = [x for x in DESIGNS if x[0] == key][0][4]
    yaw, pitch = ICON_VIEW.get(mount, (-35.0, 26.0))
    if icons or preview:
        asm = assembled(fixed, rotor, R, t, 0.35)
        hh = B / 2
        boxpts = np.array([[x, y, z] for x in (-hh, hh) for y in (-hh, hh) for z in (-hh, hh)])
        if icons:
            os.makedirs(icons, exist_ok=True)
            render(asm, 256, 2, yaw, pitch).save(os.path.join(icons, base + ".png"))
        if preview:
            os.makedirs(preview, exist_ok=True)
            render(asm, 384, 2, yaw, pitch, fit=boxpts).save(os.path.join(preview, base + ".png"))
    return msg, bad, nf + nr


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    arg = lambda k: sys.argv[sys.argv.index(k) + 1] if k in sys.argv else None
    icons, preview = arg("--icons"), arg("--preview")
    only = arg("--only").split(",") if arg("--only") else None
    sizes = arg("--sizes").split(",") if arg("--sizes") else None
    jobs = int(arg("-j") or 1)
    work = [(k, tag, B, n, c, out, icons, preview) for k, tag, B, n, c in model_list()
            if (not only or k in only) and (not sizes or tag in sizes)]
    if jobs > 1:
        from multiprocessing import Pool
        with Pool(jobs) as p:
            res = p.map(do_one, work, chunksize=1)
    else:
        res = [do_one(w) for w in work]
    bad = 0
    for msg, b, _ in res:
        print(msg)
        bad += b
    if not only:
        for g in ("L", "S"):
            for nn in SIZES:
                tag = model_tag(g, nn)
                if g == "S" and nn == 5:
                    continue
                B = nn * GRIDS[g]
                for k, frac in enumerate((0.33, 0.66, 1.0)):
                    write_gwm(construction(B, frac), os.path.join(out, "GW_Propeller_Build_%s_C%d.gwm" % (tag, k + 1)))
        with open(os.path.join(out, "probe-models.txt"), "w") as f:
            f.write("Models\\Cubes\\large\\AtmosphericThrusterSmall.mwm\n")
    if bad:
        sys.exit("%d models reach outside their box" % bad)


if __name__ == "__main__":
    main()
