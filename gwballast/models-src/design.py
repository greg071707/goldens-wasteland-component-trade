#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""GW Ballast Tank models: one standard tank and six after real submarines, each 1x1x1 and 3x3x3, large and small grid.

    python3 design.py <gwm out dir> [--icons <dir>] [--only Key[,Key]] [--sizes L1,S3] [-j 4]

A tank is a slice of a submarine's hull with its long axis along Z. The cross-section is the same at the front and the
back, so tanks placed in a row join into one long hull. Large and small grid use the same shapes (small = 1/5 size).
Everything is designed for a box with edge 1 (x, y, z from -0.5 to 0.5) and scaled to the block's size at the end.
Space Engineers model space: +X right, +Y up, -Z front. Nothing sticks out of the box (checked).
The block is a Space Ball: the game can't move any part of it, so valves and hatches are fixed; the lamps (Emissive)
show on / off. What is taken from the real boats and what is our own is written down in ../MODELS.md.
"""
import os
import sys

import numpy as np

import meshkit as K
from meshkit import SMesh, YELLOW
from meshkit import HULL, HULL2, DARK, SDARK
import shapes as S
from shapes import Kit, V

from tanks import DESIGNS  # noqa: E402


# ------------------------------------------------------------------------------------------------ blocks
SIZES = [("L", 1, 2.5), ("L", 3, 7.5), ("S", 1, 0.5), ("S", 3, 1.5)]


def model_name(key, g, n):
    return "GW_Ballast_%s_%s%d" % (key, g, n)


def build(key, B, n):
    m = SMesh()
    k = Kit(m, B, n)
    dict((d[0], d[2]) for d in DESIGNS)[key](k)
    m.kit = k
    return m


def stage(k, step):
    """Build stages: 1 = ring frames and stringers on the keel, 2 = the hull half plated from the bottom up, inner hulls in.
    Always whole parts, never cut triangles. A yellow frame shows the block's box."""
    out = SMesh()
    q = Kit(out, k.B, k.n)
    pts = list(k.outline)
    skin = S.Line(pts)
    pts = S.inset(pts, 0.006)
    inn = S.inset(pts, 0.035)
    ln = S.Line(pts)
    t = 0.010
    for z in np.linspace(-0.485, 0.485, 4 if k.n == 1 else 8):
        for w in (-1, 1):
            S.ring(out, HULL2, pts, inn, z + w * t, w)
        S.skin(out, HULL2, ln, z - t, z + t)
        S.skin(out, HULL2, S.Line(inn), z - t, z + t, inside=True)
    for f in np.linspace(0, 1, 13)[:-1]:                                    # stringers
        p, nn, tt = ln.at(f * ln.len)
        out.oboxz(DARK, p - nn * 0.016, nn * 0.010, tt * 0.010, S.Z * 0.49)
    if step == 2:
        cut = 0.02
        run = []
        for a, b in zip(skin.q, skin.q[1:]):
            if max(a[1], b[1]) <= cut:
                run.append((a, b))
        for a, b in run:
            one = S.Line([tuple(a), tuple(b)], closed=False)
            S.skin(out, HULL, one, -0.496, 0.496)
            S.skin(out, SDARK, S.Line([tuple(a), tuple(b)], closed=False), -0.496, 0.496, inside=True)
        for c, r in getattr(k, "inner", None) or [((0.0, -0.03), 0.27)]:
            out.cylz(HULL2, DARK, V(c[0], c[1], -0.47), S.Z, r - 0.004, 0.94, q.sg(r, 12))
    h, w = 0.4905, 0.018
    for sx in (-1, 1):
        for sz in (-1, 1):
            out.beamz(YELLOW, V(sx * h, -h, sz * h), V(sx * h, h, sz * h), w, w)
    for y in (-h, h):
        for a, b in (((-h, -h), (h, -h)), ((h, -h), (h, h)), ((h, h), (-h, h)), ((-h, h), (-h, -h))):
            out.beamz(YELLOW, V(a[0], y, a[1]), V(b[0], y, b[1]), w, w)
    return out


def do_one(a):
    key, g, n, B, out, icons = a
    name = model_name(key, g, n)
    K.DETAIL = 0
    m = build(key, B, n)
    lo, hi = m.bounds()
    bad = (np.abs(lo) > 0.5005).any() or (np.abs(hi) > 0.5005).any()
    lods, cnt = [], []
    far = K.lod_distances(B)
    for lv in (1, 2):
        K.DETAIL = lv
        cnt.append(K.write_gwm(build(key, B, n).transformed(s=B), os.path.join(out, "%s_LOD%d.gwm" % (name, lv))))
        lods.append((far[lv - 1], "%s_LOD%d" % (name, lv)))
    nt = K.write_gwm(m.transformed(s=B), os.path.join(out, name + ".gwm"), lods=lods)
    K.DETAIL = 1
    simple = build(key, B, n).kit
    for i in range(2):
        cnt.append(K.write_gwm(stage(simple, i + 1).transformed(s=B), os.path.join(out, "%s_C%d.gwm" % (name, i + 1))))
    K.DETAIL = 0
    if icons:
        os.makedirs(icons, exist_ok=True)
        K.render(m, 256, 2, -38, 22).save(os.path.join(icons, name + ".png"))
    return "%-28s %6d tris  far %5d %5d  stages %5d %5d  x %.3f..%.3f y %.3f..%.3f z %.3f..%.3f%s" % (
        (name, nt) + tuple(cnt) + (lo[0], hi[0], lo[1], hi[1], lo[2], hi[2], "  OUTSIDE THE BOX" if bad else "")), bad


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)

    def arg(k):
        return sys.argv[sys.argv.index(k) + 1] if k in sys.argv else None
    only = arg("--only").split(",") if arg("--only") else None
    sizes = arg("--sizes").split(",") if arg("--sizes") else None
    work = [(d[0], g, n, B, out, arg("--icons")) for d in DESIGNS for g, n, B in SIZES
            if (not only or d[0] in only) and (not sizes or "%s%d" % (g, n) in sizes)]
    from multiprocessing import Pool
    with Pool(int(arg("-j") or 1)) as p:
        res = p.map(do_one, work, chunksize=1)
    for t, _ in res:
        print(t)
    with open(os.path.join(out, "probe-models.txt"), "w") as f:
        f.write("Models\\Cubes\\large\\SpaceBallBlock.mwm\nModels\\Cubes\\small\\SpaceBallBlock.mwm\n"
                "Models\\Cubes\\large\\HydrogenTank.mwm\nModels\\Cubes\\small\\OxygenStorage.mwm\n")
    if any(b for _, b in res):
        sys.exit("a model reaches outside its box")


if __name__ == "__main__":
    main()
