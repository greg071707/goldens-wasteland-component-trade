# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# What could be cut from the models without changing the picture: empty padding at the end of the files, and
# corners stored more than once (same place, direction and texture spot).
# usage: lean.py <folder with zips>
import os, struct, sys, zipfile
import numpy as np
MB = 1048576
def text(b, p):
    n = shift = 0
    while True:
        c = b[p]; p += 1; n |= (c & 127) << shift; shift += 7
        if c < 128: return b[p:p + n].decode("utf-8", "replace"), p + n
def index(b):
    _, p = text(b, 0); n = struct.unpack_from("<i", b, p)[0]; p += 4
    for _ in range(n): _, p = text(b, p)
    n = struct.unpack_from("<i", b, p)[0]; p += 4; at = {}
    for _ in range(n): k, p = text(b, p); at[k] = struct.unpack_from("<i", b, p)[0]; p += 4
    return at
WIDTH = {"Vertices": 8, "Normals": 4, "TexCoords0": 4, "Binormals": 4, "Tangents": 4, "TexCoords1": 4, "BlendIndices": 0, "BlendWeights": 0}
for f in sorted(os.listdir(sys.argv[1]), key=lambda f: -os.path.getsize(os.path.join(sys.argv[1], f))):
    z = zipfile.ZipFile(os.path.join(sys.argv[1], f)); pad = files = total = corners = unique = tris = 0; worst = []
    for i in z.infolist():
        if not i.filename.lower().endswith(".mwm"): continue
        b = z.read(i); files += 1; total += len(b); tail = len(b) - len(b.rstrip(b"\0")); tail = max(0, tail - 64); pad += tail
        at = index(b); cols = []; count = None
        for k, w in WIDTH.items():
            if k not in at or not w: continue
            _, p = text(b, at[k]); n = struct.unpack_from("<i", b, p)[0]; p += 4
            if n <= 0: continue
            if count is None: count = n
            if n != count: continue
            cols.append(np.frombuffer(b, dtype=np.uint8, count=n * w, offset=p).reshape(n, w))
        if not cols: continue
        a = np.ascontiguousarray(np.hstack(cols)); u = len(np.unique(a.view([("", a.dtype)] * a.shape[1])))
        corners += count; unique += u; worst.append((count - u, os.path.basename(i.filename), count, u))
        if "ModelInfo" in at: _, p = text(b, at["ModelInfo"]); tris += struct.unpack_from("<i", b, p)[0]
    if not files: continue
    print(f"{f}: {files} models, {total / MB:.0f} MB unpacked, empty padding {pad / MB:.0f} MB | {tris:,} triangles, {corners:,} corners stored, {unique:,} different ({100 * unique / max(corners, 1):.0f} percent), corner data {corners * 24 / MB:.0f} MB to {unique * 24 / MB:.0f} MB")
    for w in sorted(worst, reverse=True)[:4]: print(f"    {w[1]}: {w[2]:,} corners, {w[3]:,} different")
