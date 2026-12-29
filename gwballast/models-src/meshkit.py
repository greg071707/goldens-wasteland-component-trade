# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Mesh kit of the ballast tanks: SMesh (knows the outside of every triangle), game winding, smooth normals, .gwm writer
and the culled preview renderer. Taken from the ship propellers (shipprops/models-src/design.py, branch ship-props-mod)."""
import math
import os
import sys
from contextlib import contextmanager

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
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
    "PlasticWhite": (226, 226, 220, 0.15), "BlackMattePlastic": (44, 46, 48, 0.12), "Emissive": (70, 235, 120, 0.2), "Rubber": (38, 38, 40, 0.1),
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
    """Corners that share position, normal and texture point are written once (about a third of the file size)."""
    lines = ["SOURCE -"] + ["LOD %.1f %s" % x for x in lods]
    bymat = {}
    for mat, ps, ns in final_tris(mesh):
        bymat.setdefault(mat, []).append((ps, ns))
    vi, nt = 0, 0
    for mat, tl in bymat.items():
        lines.append("M " + mat)
        seen = {}
        for ps, ns in tl:
            fn = np.cross(ps[1] - ps[0], ps[2] - ps[0])
            ab = np.abs(fn)
            idx = []
            for p, n in zip(ps, ns):
                if ab[0] >= ab[1] and ab[0] >= ab[2]:
                    uv = (p[2], -p[1])
                elif ab[2] >= ab[1]:
                    uv = (p[0], -p[1])
                else:
                    uv = (p[0], p[2])
                v = "V %.4f %.4f %.4f %.3f %.3f %.3f %.4f %.4f" % (p[0], p[1], p[2], n[0], n[1], n[2], uv[0] * uv_scale, uv[1] * uv_scale)
                if v not in seen:
                    seen[v] = vi
                    vi += 1
                    lines.append(v)
                idx.append(seen[v])
            if len(set(idx)) == 3:
                lines.append("T %d %d %d" % tuple(idx))
                nt += 1
    with open(path, "w") as f:
        f.write("\n".join(lines) + "\n")
    return nt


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


