# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Distance detail levels (LODs) for GW block models.

Usage: python make_lods.py <gwm dir> [min_tris]

For every model in <gwm dir> with at least min_tris triangles (default 1500) this writes
<name>_LOD1.gwm (about 35 % of the triangles) and <name>_LOD2.gwm (about 10 %), and a line
"LOD <distance> <name>_LODn" is added to the model so OilModelMaker links them.

Why: the game draws every block at full detail unless the model lists LODs. Our models have
10-60k triangles each and no LODs, which costs a lot on Xbox when a base or ship has many of them.
Vanilla blocks switch to simpler models at a distance; this gives ours the same.

How: per material, triangles are welded by position, back faces of double-sided pairs are dropped,
separate pieces too small to see at that distance are dropped, the rest is reduced with quadric edge collapse (pyfqmr, open edges kept in place), and every kept face is written
double-sided again (a far-away simplified shell must not show holes). Normals are smoothed across
edges under 30 degrees; texture coordinates come from the nearest original vertex facing the same way.
LOD files carry no dummies (ports, subparts and flame points only matter on the full model).
"""
import math
import os
import sys

import numpy as np
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

import pyfqmr

# (level, fraction of triangles kept, drop separate pieces smaller than this share of the model's size, keep open edges)
LEVELS = [(1, 0.35, 0.012, True), (2, 0.12, 0.04, False)]   # last: keep open edges in place


def read(path):
    head, parts = [], {}
    cur = None
    verts = []
    tris = {}
    for line in open(path, encoding="utf-8"):
        p = line.split()
        if not p:
            continue
        if p[0] == "V":
            verts.append([float(x) for x in p[1:9]])
        elif p[0] == "T":
            tris[cur].append((int(p[1]), int(p[2]), int(p[3])))
        elif p[0] == "M":
            cur = p[1]
            tris.setdefault(cur, [])
        else:
            head.append(line.rstrip("\n"))
    return head, np.array(verts, dtype=np.float64).reshape(-1, 8), {k: np.array(v, dtype=np.int64).reshape(-1, 3) for k, v in tris.items()}


def lod_distances(v):
    size = float((v[:, :3].max(0) - v[:, :3].min(0)).max()) if len(v) else 1.0
    d1 = min(60.0, max(12.0, 7.0 * size))
    d2 = min(160.0, max(35.0, 20.0 * size))
    return d1, d2


def weld(v, t):
    """Weld corners by position; drop degenerate faces. Returns (positions, faces, twin flag per face) with one face per twin pair."""
    pos = v[:, :3]
    key = np.round(pos / 1e-4).astype(np.int64)
    uniq, inv = np.unique(key, axis=0, return_inverse=True)
    inv = inv.reshape(-1)
    wp = np.zeros((len(uniq), 3))
    np.add.at(wp, inv, pos)
    wp /= np.bincount(inv, minlength=len(uniq))[:, None]
    wt = inv[t]
    wt = wt[(wt[:, 0] != wt[:, 1]) & (wt[:, 1] != wt[:, 2]) & (wt[:, 0] != wt[:, 2])]
    canon = np.sort(wt, axis=1)
    _, first, counts = np.unique(canon, axis=0, return_index=True, return_counts=True)
    order = np.argsort(first)
    return wp, wt[first[order]], counts[order] > 1


def drop_small(wp, wt, min_diag):
    """Remove separate pieces (bolts, signs, gauges) whose bounding-box diagonal is under min_diag metres."""
    if len(wt) == 0 or min_diag <= 0:
        return wt
    n = len(wp)
    rows = np.concatenate([wt[:, 0], wt[:, 1], wt[:, 2]])
    cols = np.concatenate([wt[:, 1], wt[:, 2], wt[:, 0]])
    g = coo_matrix((np.ones(len(rows)), (rows, cols)), shape=(n, n))
    _, lab = connected_components(g, directed=False)
    lo = np.full((lab.max() + 1, 3), np.inf); hi = np.full((lab.max() + 1, 3), -np.inf)
    np.minimum.at(lo, lab, wp); np.maximum.at(hi, lab, wp)
    big = np.linalg.norm(hi - lo, axis=1) >= min_diag
    return wt[big[lab[wt[:, 0]]]]


def simplify(wp, wt, keep, border=True):
    if len(wt) < 8:
        return wp, wt
    m = pyfqmr.Simplify()
    m.setMesh(wp.astype(np.float64), wt.astype(np.int32))
    # preserve_border keeps open edges (panel rims, pipe ends) in place, so thin parts don't fold into shards or holes
    m.simplify_mesh(target_count=max(4, int(len(wt) * keep)), aggressiveness=5, preserve_border=border, verbose=False)
    p2, t2, _ = m.getMesh()
    if len(t2) == 0:
        return None
    return np.asarray(p2, dtype=np.float64), np.asarray(t2, dtype=np.int64)


def smooth_normals(p, t, crease_deg=30.0):
    a, b, c = p[t[:, 0]], p[t[:, 1]], p[t[:, 2]]
    fn = np.cross(b - a, c - a)
    area = np.linalg.norm(fn, axis=1)
    ok = area > 1e-12
    p_ok = t[ok]
    fn = fn[ok] / area[ok][:, None]
    cos = math.cos(math.radians(crease_deg))
    # faces around each vertex
    vf = [[] for _ in range(len(p))]
    for fi, tri in enumerate(p_ok):
        for vi in tri:
            vf[vi].append(fi)
    corner_n = np.zeros((len(p_ok), 3, 3))
    for fi, tri in enumerate(p_ok):
        n0 = fn[fi]
        for k, vi in enumerate(tri):
            acc = np.zeros(3)
            for fj in vf[vi]:
                if np.dot(fn[fj], n0) >= cos:
                    acc += fn[fj]
            ln = np.linalg.norm(acc)
            corner_n[fi, k] = acc / ln if ln > 1e-9 else n0
    return p_ok, fn, corner_n


def fmt(x):
    s = "%.5f" % x
    return "0.00000" if s == "-0.00000" else s


def make(path, min_tris):
    head, v, parts = read(path)
    ntri = sum(len(t) for t in parts.values())
    if ntri < min_tris:
        return None
    name = os.path.splitext(os.path.basename(path))[0]
    tree = cKDTree(np.hstack([v[:, :3], v[:, 3:6] * 0.05]))
    d = lod_distances(v)
    made = []
    size = float((v[:, :3].max(0) - v[:, :3].min(0)).max())
    for (level, keep, small, border), dist in zip(LEVELS, d):
        out = ["SOURCE -"]
        vi = 0
        total = 0
        body = []
        for mat, t in parts.items():
            if len(t) == 0:
                continue
            wp, wt, twin = weld(v, t)
            for sides, sel in (((1,), ~twin), ((1, -1), twin)):
                if not sel.any():
                    continue
                tsel = drop_small(wp, wt[sel], small * size)
                if len(tsel) == 0:
                    continue
                r = simplify(wp, tsel, keep, border)
                if r is None:
                    continue
                p, tt = r
                tt, fn, cn = smooth_normals(p, tt)
                if len(tt) == 0:
                    continue
                body.append("M " + mat)
                # Game rule (as in our full models): a face's (b-a)x(c-a) points AGAINST its normal.
                # The kept face has geometric normal fn = (b-a)x(c-a); side 1 keeps its corner order with normal -fn,
                # side -1 (only for faces that were double-sided) reverses the corners with normal +fn.
                for side in sides:
                    for fi, tri in enumerate(tt):
                        order = (0, 1, 2) if side == 1 else (0, 2, 1)
                        for k in order:
                            q = p[tri[k]]
                            n = -cn[fi, k] * side
                            _, j = tree.query(np.concatenate([q, n * 0.05]))
                            uv = v[j, 6:8]
                            body.append("V " + " ".join(fmt(x) for x in (q[0], q[1], q[2], n[0], n[1], n[2], uv[0], uv[1])))
                        body.append("T %d %d %d" % (vi, vi + 1, vi + 2))
                        vi += 3
                        total += 1
        lod_name = "%s_LOD%d" % (name, level)
        with open(os.path.join(os.path.dirname(path), lod_name + ".gwm"), "w", encoding="utf-8") as f:
            f.write("\n".join(out + body) + "\n")
        made.append((dist, lod_name, total))
    with open(path, "a", encoding="utf-8") as f:
        for dist, lod_name, _ in made:
            f.write("LOD %s %s\n" % (fmt(dist), lod_name))
    return name, ntri, made


def main():
    src = sys.argv[1]
    min_tris = int(sys.argv[2]) if len(sys.argv) > 2 else 1500
    files = sorted(f for f in os.listdir(src) if f.endswith(".gwm") and "_LOD" not in f)
    before = after = 0
    for f in files:
        r = make(os.path.join(src, f), min_tris)
        if r is None:
            continue
        name, ntri, made = r
        before += ntri
        print("%-44s %6d tris -> %s" % (name, ntri, "  ".join("LOD%d %d @%.0fm" % (i + 1, n, d) for i, (d, _, n) in enumerate(made))))
    print("done")


if __name__ == "__main__":
    main()
