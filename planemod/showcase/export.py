#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Exports every GW Plane Parts model (as placed in game: 1 block, shifted to its mount face) to JSON for the
3D showcase page.   python3 export.py <out dir>"""
import base64, json, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "models-src"))
argv = sys.argv; sys.argv = [argv[0]]
import design as D  # noqa: E402
out = argv[1]
os.makedirs(os.path.join(out, "m"), exist_ok=True)
mats = list(D.ICON_COLORS.keys()) + ["Frame"]
COL = dict(D.ICON_COLORS); COL["Frame"] = (240, 190, 40, 0.2)


def pack(mesh, s):
    res = []
    for mat, (P, N, T) in mesh.parts.items():
        if not T:
            continue
        v = np.array([P[i] for t in T for i in t], dtype=float)
        q = np.clip(np.round(v / s), -32767, 32767).astype("<i2")
        res.append({"m": mats.index(mat), "v": base64.b64encode(q.tobytes()).decode()})
    return res


for name, grid, build, size in D.BLOCKS:
    fixed, rotor, zr = build()
    cube = D.SM if grid == "Small" else D.LG
    mn, mx = fixed.bounds()
    dz = 0.0
    if name.startswith(("Prop", "Radial", "MainRotor")):
        dz = -cube / 2 - mn[2]
    elif name.startswith("PusherProp"):
        dz = cube / 2 - mx[2]
    fixed = fixed.transformed(None, (0, 0, dz)); zr += dz
    a, b = D.assembled(fixed, rotor, zr).bounds()
    s = float(max(np.abs(a).max(), np.abs(b).max(), cube)) / 32000
    flame = None
    if name.startswith(("Jet", "LiftFan")):
        fmn, fmx = fixed.bounds()
        flame = {"z": float(fmn[2]), "r": float(min(fmx[0], fmx[1]) * (0.6 if name.startswith("Jet") else 0.5))}
    d = {"s": s, "cube": cube, "base": pack(fixed, s), "subs": [{"n": "Propeller", "R": [1, 0, 0, 0, 1, 0, 0, 0, 1], "t": [0, 0, zr], "p": pack(rotor, s)}],
         "min": a.tolist(), "max": b.tolist(), "flame": flame}
    with open(os.path.join(out, "m", "GWDeco_%s.json" % name), "w") as f:
        json.dump(d, f, separators=(",", ":"))
    print(name, os.path.getsize(os.path.join(out, "m", "GWDeco_%s.json" % name)) // 1024, "KB")
with open(os.path.join(out, "m", "materials.json"), "w") as f:
    json.dump([{"c": list(COL[m][:3]), "sp": COL[m][3], "e": 0} for m in mats], f)
