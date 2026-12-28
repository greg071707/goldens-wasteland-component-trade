#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Exports the GW Ship Propellers models to JSON for the 3D showcase page (index.html next to this file).

    python3 export.py <out dir> [--grids L,S]

Writes <out>/m/<Design>.json (for every size: fixed part + rotor with its placement), m/materials.json and
m/catalog.json (families, designs, sizes and the per-size stats from make_mod.py)."""
import base64
import json
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "models-src"))
sys.path.insert(0, os.path.join(HERE, "..", "mod-src"))
argv = sys.argv
sys.argv = [argv[0]]
import design as D  # noqa: E402

out = argv[1]
grids = argv[argv.index("--grids") + 1].split(",") if "--grids" in argv else ["L", "S"]
os.makedirs(os.path.join(out, "m"), exist_ok=True)
mats = list(D.ICON_COLORS.keys())


def pack(mesh, s):
    """Game triangles (one-sided where the game draws them one-sided) as int16 positions and int8 normals (the smooth ones the game gets), grouped by material."""
    by = {}
    for mat, ps, ns in D.final_tris(mesh):
        by.setdefault(mat, []).append(((ps[0], ps[2], ps[1]), (ns[0], ns[2], ns[1])))    # web winding: counter-clockwise from the outside
    res = []
    for mat, tl in by.items():
        v = np.array([t[0] for t in tl], dtype=float).reshape(-1, 3)
        w = np.array([t[1] for t in tl], dtype=float).reshape(-1, 3)
        q = np.clip(np.round(v / s), -32767, 32767).astype("<i2")
        w = np.round(w / np.maximum(np.linalg.norm(w, axis=1, keepdims=True), 1e-9) * 127).astype(np.int8)
        res.append({"m": mats.index(mat), "v": base64.b64encode(q.tobytes()).decode(), "n": base64.b64encode(w.tobytes()).decode()})
    return res


total, packs = 0, {}
for key, tag, B, n, cell in D.model_list():
    if tag[0] not in grids:
        continue
    fixed, rotor, R, t = D.build(key, B, n, cell)
    a, b = D.check_fit(key, fixed, rotor, R, t, B)[1:]
    ext = max(np.abs(np.array(m.bounds())).max() for m in (fixed, rotor))
    s = float(ext * 1.01) / 32000
    d = {"s": s, "cube": B, "base": pack(fixed, s),
         "subs": [{"n": "Propeller", "R": [float(x) for x in R.reshape(-1)], "t": [float(x) for x in t], "p": pack(rotor, s)}],
         "min": a.tolist(), "max": b.tolist()}
    packs.setdefault(key, {})[tag] = d
    print(key, tag, a.tolist(), b.tolist())
for key, d in packs.items():        # one file per design with all its sizes
    fn = os.path.join(out, "m", key + ".json")
    with open(fn, "w") as f:
        json.dump(d, f, separators=(",", ":"))
    total += os.path.getsize(fn)
with open(os.path.join(out, "m", "materials.json"), "w") as f:
    json.dump([{"c": list(D.ICON_COLORS[m][:3]), "sp": D.ICON_COLORS[m][3]} for m in mats], f)

import make_mod as M  # noqa: E402

cat = {"families": [{"id": f, "name": nm, "icon": ic} for f, nm, ic in D.FAMILIES],
       "designs": [{"id": k, "fam": fam, "name": disp, "mount": mount, "how": M.HOWTO[mount]} for k, fam, disp, b, mount in D.DESIGNS],
       "sizes": D.SIZES, "grids": grids, "cell": D.GRIDS,
       "stats": {g: {str(n): {"force": M.force(g, n), "power": M.power(g, n), "tonnes": M.GOOD_FOR[g][n], "pcu": 25 + 10 * n,
                             "comp": M.components(g, n), "tag": D.model_tag(g, n),
                             "spin": {fam: M.spin(fam, n) for fam, _, _ in D.FAMILIES}} for n in D.SIZES} for g in ("L", "S")}}
with open(os.path.join(out, "m", "catalog.json"), "w") as f:
    json.dump(cat, f, separators=(",", ":"))
print("total %.1f MB" % (total / 1e6))
