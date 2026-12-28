# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Turn every triangle so the game draws it from the side its normal points to.

Usage: python fix_winding.py <gwm dir>

The game draws a face when (b-a)x(c-a) points AWAY from the viewer, i.e. against the face's normal (checked on the
base-game meshes). The Auto Farm 0.1/0.2 models were written with the old geometry helper, which wound every face the
other way. Each face was double-sided, so the block was not see-through, but the face the game drew was the one whose
normal points inward, so the block was lit from behind (dark where light hits it). This swaps two corners of every
triangle that breaks the rule.
"""
import os
import sys

import numpy as np


def fix(path):
    lines = open(path, encoding="utf-8").read().split("\n")
    verts = []
    for l in lines:
        if l.startswith("V "):
            verts.append([float(x) for x in l.split()[1:7]])
    v = np.array(verts).reshape(-1, 6)
    flipped = 0
    for i, l in enumerate(lines):
        if not l.startswith("T "):
            continue
        a, b, c = (int(x) for x in l.split()[1:4])
        cr = np.cross(v[b, :3] - v[a, :3], v[c, :3] - v[a, :3])
        n = v[a, 3:6] + v[b, 3:6] + v[c, 3:6]
        if float(np.dot(cr, n)) > 0:
            lines[i] = "T %d %d %d" % (a, c, b)
            flipped += 1
    open(path, "w", encoding="utf-8").write("\n".join(lines))
    return flipped


if __name__ == "__main__":
    d = sys.argv[1]
    for f in sorted(os.listdir(d)):
        if f.endswith(".gwm"):
            print("%-40s %6d faces turned" % (f, fix(os.path.join(d, f))))
