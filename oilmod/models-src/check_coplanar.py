#!/usr/bin/env python3
"""Z-fighting checker for GW Oil Industry models.

    python3 check_coplanar.py <gwm dir> [--gap 0.00395] [--only Name,...] [-v]

Reads the .gwm files exactly as the game gets them (after design.py wrote them), puts every model together with its
subparts in block space (subparts placed by their subpart_* dummies, at rest), and reports every pair of faces that
would fight for the same pixels:
  * both faces are visible from the same side (game winding: a front face's (b-a)x(c-a) points away from the viewer;
    back faces are culled, so two one-sided faces back to back never fight),
  * they are parallel, closer than --gap (default 4 mm, 3.95 for float rounding) and overlap by more than 0.5 mm,
  * and they would not look identical: different material, or the same material with different texture coordinates
    or normals where they overlap.
Main models and build stages (_C1.._C3) are checked; LOD files and subpart files are checked as part of their model.
Exit code 1 when anything is found. find_clashes() is also used by design.py to separate faces before writing.
"""
import os
import sys

import numpy as np

GAP = 0.00395          # "at least 4 mm" (a 4.0 mm offset passes despite float rounding)
EPS = 0.0005           # overlaps narrower than 0.5 mm are ignored: faces that only share an edge can overlap by the
                       # rounding of the .gwm text, and a sliver that thin is far below one pixel


def _basis(n):
    a = np.array([1.0, 0, 0]) if abs(n[0]) < 0.9 else np.array([0, 1.0, 0])
    u = np.cross(n, a)
    u /= np.linalg.norm(u)
    return u, np.cross(n, u)


def front_normals(P):
    """Front-face normals of written triangles (n,3,3): the game draws a face when (b-a)x(c-a) points away from the
    viewer, so the visible side is -(b-a)x(c-a)."""
    f = -np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])
    L = np.linalg.norm(f, axis=1)
    ok = L > 1e-12
    f[ok] /= L[ok, None]
    return f, ok, L / 2


def _bary(p, T):
    """Barycentric coordinates of 2D points p (k,2) in 2D triangles T (k,3,2); rows with degenerate T get -1."""
    a, b, c = T[:, 0], T[:, 1], T[:, 2]
    v0, v1, v2 = b - a, c - a, p - a
    den = v0[:, 0] * v1[:, 1] - v1[:, 0] * v0[:, 1]
    bad = np.abs(den) < 1e-14
    den = np.where(bad, 1.0, den)
    w1 = (v2[:, 0] * v1[:, 1] - v1[:, 0] * v2[:, 1]) / den
    w2 = (v0[:, 0] * v2[:, 1] - v2[:, 0] * v0[:, 1]) / den
    w = np.stack([1 - w1 - w2, w1, w2], axis=1)
    w[bad] = -1
    return w


def _overlap(A, B, eps):
    """(k,) True where 2D triangles A[k] and B[k] overlap with positive area (no separating axis with eps margin)."""
    sep = np.zeros(len(A), bool)
    for T in (A, B):
        for i in range(3):
            e = T[:, (i + 1) % 3] - T[:, i]
            ax = np.stack([-e[:, 1], e[:, 0]], axis=1)
            L = np.linalg.norm(ax, axis=1)
            ok = L > 1e-14
            ax = ax / np.where(ok, L, 1.0)[:, None]
            pa = np.einsum("kij,kj->ki", A, ax)
            pb = np.einsum("kij,kj->ki", B, ax)
            sep |= ok & ((pa.max(1) <= pb.min(1) + eps) | (pb.max(1) <= pa.min(1) + eps))
    return ~sep


def _same_look(A, B, UVa, UVb, Na, Nb):
    """(k,) True where same-material triangles A, B would draw identical pixels where they overlap (same texture
    coordinates and normals at a common point)."""
    ca, cb = A.mean(1), B.mean(1)
    cands = [ca, cb, (ca + cb) / 2]
    for T, c in ((A, ca), (B, cb)):
        for k in range(3):
            cands.append(T[:, k] * 0.9 + c * 0.1)
            cands.append((T[:, k] + T[:, (k + 1) % 3]) / 2 * 0.9 + c * 0.1)
    same = np.zeros(len(A), bool)
    found = np.zeros(len(A), bool)
    for p in cands:
        wa, wb = _bary(p, A), _bary(p, B)
        ok = ~found & (wa.min(1) > 1e-6) & (wb.min(1) > 1e-6)
        if not ok.any():
            continue
        du = np.abs(np.einsum("ki,kij->kj", wa, UVa) - np.einsum("ki,kij->kj", wb, UVb)).max(1)
        na = np.einsum("ki,kij->kj", wa, Na)
        nb = np.einsum("ki,kij->kj", wb, Nb)
        na /= np.maximum(np.linalg.norm(na, axis=1), 1e-9)[:, None]
        nb /= np.maximum(np.linalg.norm(nb, axis=1), 1e-9)[:, None]
        same |= ok & (du < 1e-3) & (np.einsum("ij,ij->i", na, nb) > 0.999)
        found |= ok
    return same | ~found                  # no common interior point found: treat as touching only


def find_clashes(P, mats, UV, NR, gap=GAP, min_area=1e-7, eps=EPS, owner=None):
    """Pairs (i, j, d) of written triangles that fight for pixels. P (n,3,3) positions, mats (n,) material ids,
    UV (n,3,2), NR (n,3,3) vertex normals, d = distance of j's centre in front of i's along their common normal
    (>= 0; measured at the centres so the rounding of written vertices cannot tilt it).
    owner (n,): optional primitive key; pairs of the same owner are skipped (callers that move whole primitives)."""
    mats = np.asarray(mats)
    f, ok, area = front_normals(P)
    idx = np.nonzero(ok & (area > min_area))[0]
    if not len(idx):
        return []
    cen = P[idx].mean(1)
    out = []
    seen = set()
    groups = []
    for shift in (0.0, 0.5):        # two grids of 0.03-wide normal cells, half a cell apart: faces parallel within
        key = np.floor(f[idx] / 0.03 + shift).astype(np.int64)     # 0.8 degrees always share a cell in one of them
        _, inv = np.unique(key, axis=0, return_inverse=True)
        inv = inv.reshape(-1)
        srt = np.argsort(inv, kind="stable")
        groups += np.split(srt, np.nonzero(np.diff(inv[srt]))[0] + 1)
    for ks in groups:
        if len(ks) < 2:
            continue
        n = f[idx[ks]].mean(0)
        n /= np.linalg.norm(n)
        u, v = _basis(n)
        offk = cen[ks] @ n                                           # plane offsets along the cell's common normal
        order = np.argsort(offk)
        ii = idx[ks][order]
        o = offk[order]
        m = len(ii)
        b1 = np.searchsorted(o, o + gap, side="left")
        cnt = np.maximum(b1 - np.arange(1, m + 1), 0)
        if not cnt.sum():
            continue
        T2 = np.stack([P[ii] @ u, P[ii] @ v], axis=-1)              # (m,3,2)
        lo, hi = T2.min(1), T2.max(1)
        A_all = np.repeat(np.arange(m), cnt)
        start = np.repeat(np.cumsum(cnt) - cnt, cnt)
        B_all = A_all + 1 + (np.arange(len(A_all)) - start)
        for c0 in range(0, len(A_all), 2000000):
            a, b = A_all[c0:c0 + 2000000], B_all[c0:c0 + 2000000]
            sel = (lo[b, 0] < hi[a, 0] - eps) & (hi[b, 0] > lo[a, 0] + eps) & (lo[b, 1] < hi[a, 1] - eps) & (hi[b, 1] > lo[a, 1] + eps)
            a, b = a[sel], b[sel]
            i, j = ii[a], ii[b]
            sel = np.einsum("ij,ij->i", f[i], f[j]) >= 0.9999
            if owner is not None:
                sel &= owner[i] != owner[j]
            a, b, i, j = a[sel], b[sel], i[sel], j[sel]
            if not len(a):
                continue
            sel = _overlap(T2[a], T2[b], eps)
            a, b, i, j = a[sel], b[sel], i[sel], j[sel]
            sm = mats[i] == mats[j]
            if sm.any():
                k = np.nonzero(sm)[0]
                drop = _same_look(T2[a[k]], T2[b[k]], UV[i[k]], UV[j[k]], NR[i[k]], NR[j[k]])
                keep = np.ones(len(a), bool)
                keep[k[drop]] = False
                a, b, i, j = a[keep], b[keep], i[keep], j[keep]
            for pr in zip(i.tolist(), j.tolist(), (o[b] - o[a]).tolist()):
                if (pr[0], pr[1]) not in seen:
                    seen.add((pr[0], pr[1]))
                    out.append(pr)
    return out


# ---------------------------------------------------------------------------------------------------- .gwm files

def read_gwm(path):
    """(dummies [(name, R, t, data)], P (n,3,3), mats [str], UV (n,3,2), NR (n,3,3))."""
    dummies, V, P, mats = [], [], [], []
    cur = None
    for line in open(path, encoding="utf-8", errors="replace"):
        p = line.split()
        if not p:
            continue
        if p[0] == "V":
            V.append([float(x) for x in p[1:9]])
        elif p[0] == "T":
            P.append([int(x) for x in p[1:4]])
            mats.append(cur)
        elif p[0] == "M":
            cur = p[1]
        elif p[0] == "DUMMY":
            vals = [float(x) for x in p[2:14]]
            data = dict(kv.split("=", 1) for kv in p[14:] if "=" in kv)
            R = np.column_stack([vals[0:3], vals[3:6], vals[6:9]])
            dummies.append((p[1], R, np.array(vals[9:12]), data))
    V = np.array(V, float).reshape(-1, 8)
    T = np.array(P, int).reshape(-1, 3)
    return dummies, V[T][:, :, 0:3], mats, V[T][:, :, 6:8], V[T][:, :, 3:6]


def assemble(path, R=np.eye(3), t=np.zeros(3), depth=0):
    """A model with its subparts (recursively), in the model's space. Returns P, mats, UV, NR, src labels."""
    d = os.path.dirname(path)
    dummies, P, mats, UV, NR = read_gwm(path)
    P = P @ R.T + t
    NR = NR @ R.T
    label = [os.path.basename(path)[:-4]] * len(mats)
    parts = [(P, list(mats), UV, NR, label)]
    for name, Rs, ts, data in dummies:
        if name.startswith("subpart_") and "file" in data and depth < 4:
            f = os.path.join(d, data["file"] + ".gwm")
            if os.path.exists(f):
                parts.append(assemble(f, R @ Rs, R @ ts + t, depth + 1))
    P = np.concatenate([q[0] for q in parts])
    mats = sum((q[1] for q in parts), [])
    UV = np.concatenate([q[2] for q in parts])
    NR = np.concatenate([q[3] for q in parts])
    label = sum((q[4] for q in parts), [])
    return P, mats, UV, NR, label


def subpart_files(d):
    out = set()
    for f in os.listdir(d):
        if f.endswith(".gwm") and "_LOD" not in f:
            for line in open(os.path.join(d, f), encoding="utf-8", errors="replace"):
                if line.startswith("DUMMY subpart_"):
                    for kv in line.split()[14:]:
                        if kv.startswith("file="):
                            out.add(kv[5:] + ".gwm")
                elif line.startswith(("V ", "M ")):
                    break
    return out


def check_file(path, gap=GAP):
    P, mats, UV, NR, label = assemble(path)
    names = sorted(set(mats))
    mid = np.array([names.index(m) for m in mats])
    return find_clashes(P, mid, UV, NR, gap), P, mats, label


def main():
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    d = args[0]
    gap = float(args[args.index("--gap") + 1]) if "--gap" in args else GAP
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    verbose = "-v" in args
    subs = subpart_files(d)
    files = sorted(f for f in os.listdir(d) if f.endswith(".gwm") and "_LOD" not in f and f not in subs)
    if only:
        files = [f for f in files if any(f[:-4].endswith("_" + o) or ("_" + o + "_C") in f for o in only)]
    total = 0
    for f in files:
        clashes, P, mats, label = check_file(os.path.join(d, f), gap)
        total += len(clashes)
        print("%-44s %5d problem%s" % (f[:-4], len(clashes), "" if len(clashes) == 1 else "s"))
        for i, j, dd in clashes[: (50 if verbose else 3)]:
            c = (P[i].mean(0) + P[j].mean(0)) / 2
            print("    at (%.3f, %.3f, %.3f) gap %.1f mm: %s [%s] / %s [%s]" % (c[0], c[1], c[2], abs(dd) * 1000, mats[i], label[i],
                                                                          mats[j], label[j]))
    print("TOTAL %d coplanar problem%s in %d models" % (total, "" if total == 1 else "s", len(files)))
    sys.exit(1 if total else 0)


if __name__ == "__main__":
    main()
