#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Turns the text models of design.py into the files of the 3D showcase (index.html next to this file).

    python3 export.py <gwm dir> <out dir>"""
import base64
import json
import os
import shutil
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
src, out = sys.argv[1], sys.argv[2]
sys.path.insert(0, os.path.join(HERE, "..", "models-src"))
from meshkit import ICON_COLORS  # noqa: E402

os.makedirs(os.path.join(out, "m"), exist_ok=True)
mats = list(ICON_COLORS)
b64 = lambda a: base64.b64encode(a.tobytes()).decode()
packs = {}                                                               # one file per look, with its sizes and build stages
for f in sorted(os.listdir(src)):
    if not f.startswith("GW_Ballast_") or "_LOD" in f:
        continue
    V, tris, cur = [], {}, None
    for line in open(os.path.join(src, f)):
        p = line.split()
        if p[0] == "V":
            V.append([float(x) for x in p[1:7]])
        elif p[0] == "M":
            cur = tris.setdefault(p[1], [])
        elif p[0] == "T":
            cur.append((int(p[1]), int(p[3]), int(p[2])))             # the web draws the other way round
    V = np.array(V)
    s = float(np.abs(V[:, :3]).max()) / 32000
    parts = [{"m": mats.index(m), "i": b64(np.array(t, dtype="<u4"))} for m, t in tris.items() if t]
    d = {"s": s, "v": b64(np.round(V[:, :3] / s).astype("<i2")), "n": b64(np.round(V[:, 3:] * 127).astype(np.int8)), "p": parts}
    look, tag = f[len("GW_Ballast_"):-4].split("_", 1)
    packs.setdefault(look, {})[tag] = d
total = 0
for look, d in packs.items():
    name = os.path.join(out, "m", look + ".json")
    with open(name, "w") as o:
        json.dump(d, o, separators=(",", ":"))
    total += os.path.getsize(name)
with open(os.path.join(out, "m", "materials.json"), "w") as o:
    json.dump([list(ICON_COLORS[m]) for m in mats], o)
shutil.copy(os.path.join(HERE, "index.html"), out)
print("%.1f MB" % (total / 1e6))
