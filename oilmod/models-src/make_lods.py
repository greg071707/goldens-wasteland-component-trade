"""Distance detail levels (LODs) for GW block models.

Usage: python make_lods.py <gwm dir> [min_tris]

For every model in <gwm dir> with at least min_tris triangles (default 1500) this writes
<name>_LOD1.gwm (about 35 % of the triangles) and <name>_LOD2.gwm (about 10 %), and a line
"LOD <distance> <name>_LODn" is added to the model so OilModelMaker links them.

Why: the game draws every block at full detail unless the model lists LODs. Our models have
10-60k triangles each and no LODs, which costs a lot on Xbox when a base or ship has many of them.
Vanilla blocks switch to simpler models at a distance; this gives ours the same.

How (v0.13): separate pieces (welded by position across materials) smaller than a share of the LOD distance
are dropped, everything else is written exactly as in the full model (same triangles, normals, texture coordinates,
winding). Edge-collapse reduction was removed: it bent thin plates into slanted shingles and spikes.
LOD files carry no dummies (ports, subparts and flame points only matter on the full model).
"""
import math
import os
import sys

import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components


# (level, fraction of triangles kept, drop separate pieces smaller than this share of the model's size, keep open edges)
LEVELS = [(1, 0.002), (2, 0.0022)]   # (level, drop separate pieces smaller than this x the LOD distance: 0.12 m at 60 m, 0.35 m at 160 m)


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


def fmt(x):
    s = "%.5f" % x
    return "0.00000" if s == "-0.00000" else s


def piece_sizes(v, T):
    """Bounding-box diagonal of the separate piece (welded by position, across materials) each triangle belongs to."""
    key = np.round(v[:, :3] / 1e-3).astype(np.int64)
    _, inv = np.unique(key, axis=0, return_inverse=True)
    inv = inv.reshape(-1)
    wt = inv[T]
    n = int(inv.max()) + 1
    rows = np.concatenate([wt[:, 0], wt[:, 1], wt[:, 2]])
    cols = np.concatenate([wt[:, 1], wt[:, 2], wt[:, 0]])
    _, lab = connected_components(coo_matrix((np.ones(len(rows)), (rows, cols)), shape=(n, n)), directed=False)
    vl = lab[inv]
    lo = np.full((lab.max() + 1, 3), np.inf); hi = np.full((lab.max() + 1, 3), -np.inf)
    np.minimum.at(lo, vl, v[:, :3]); np.maximum.at(hi, vl, v[:, :3])
    return np.linalg.norm(hi - lo, axis=1)[vl[T[:, 0]]]


def make(path, min_tris):
    """v0.13: a LOD is the full model minus its small separate pieces (bolts, rivets, gauges, signs), written with the
    original triangles, normals, texture coordinates and face winding. No edge collapse: in 0.9-0.12 the quadric
    reduction folded thin plates into slanted shingles and spikes and turned round parts into hexagons, and the game
    shows LOD1 a few metres away on Xbox and lower quality settings."""
    head, v, parts = read(path)
    ntri = sum(len(t) for t in parts.values())
    if ntri < min_tris:
        return None
    name = os.path.splitext(os.path.basename(path))[0]
    mats = [m for m, t in parts.items() if len(t)]
    T = np.concatenate([parts[m] for m in mats])
    owner = np.concatenate([[i] * len(parts[m]) for i, m in enumerate(mats)])
    diag = piece_sizes(v, T)
    made = []
    for (level, min_piece), dist in zip(LEVELS, lod_distances(v)):
        keep = diag >= min_piece * dist
        body, vi, total = ["SOURCE -"], 0, 0
        for i, mat in enumerate(mats):
            sel = T[keep & (owner == i)]
            if len(sel) == 0:
                continue
            body.append("M " + mat)
            for tri in sel:
                for k in tri:
                    body.append("V " + " ".join(fmt(x) for x in v[k, :8]))
                body.append("T %d %d %d" % (vi, vi + 1, vi + 2))
                vi += 3
                total += 1
        lod_name = "%s_LOD%d" % (name, level)
        with open(os.path.join(os.path.dirname(path), lod_name + ".gwm"), "w", encoding="utf-8") as f:
            f.write("\n".join(body) + "\n")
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
