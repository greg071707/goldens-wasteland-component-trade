# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Test only: rewrites a mod's models without the empty padding and without corners stored more than once, checks that
# every triangle still has exactly the same corners, and tells how much smaller the mod gets.
# usage: slim.py [--out folder] <mod.zip> ...   (--out writes the smaller mods there)
import os, struct, sys, zipfile, zlib
import numpy as np
MB = 1048576
WIDTH = {"Vertices": 8, "Normals": 4, "TexCoords0": 4, "Binormals": 4, "Tangents": 4, "TexCoords1": 4}
def text(b, p):
    n = shift = 0
    while True:
        c = b[p]; p += 1; n |= (c & 127) << shift; shift += 7
        if c < 128: return b[p:p + n].decode("utf-8", "replace"), p + n
def i32(b, p): return struct.unpack_from("<i", b, p)[0]
def head(b):
    _, p = text(b, 0); n = i32(b, p); p += 4; ver = 0
    for k in range(n):
        s, p = text(b, p)
        if "Version:" in s: ver = int(s.split("Version:")[1])
    n = i32(b, p); p += 4; at = {}; where = {}
    for _ in range(n): k, p = text(b, p); at[k] = i32(b, p); where[k] = p; p += 4
    return ver, at, where, p
def arrays(b, at):
    got = {}
    for k, w in WIDTH.items():
        if k not in at: continue
        _, p = text(b, at[k]); n = i32(b, p)
        if n > 0: got[k] = (p, n, np.frombuffer(b, dtype=np.uint8, count=n * w, offset=p + 4).reshape(n, w))
    return got
def indexruns(b, at, ver):
    _, p = text(b, at["MeshParts"]); parts = i32(b, p); p += 4; runs = []
    for _ in range(parts):
        p += 4; n = i32(b, p); p += 4; runs.append((p, n)); p += 4 * n
        has = b[p]; p += 1
        if not has: continue
        _, p = text(b, p); n = i32(b, p); p += 4
        for _ in range(2 * n): _, p = text(b, p)
        if ver >= 1068001:
            n = i32(b, p); p += 4
            for _ in range(2 * n): _, p = text(b, p)
        if ver < 1157001: p += 28
        t, p = text(b, p)
        if t == "GLASS": _, p = text(b, p); _, p = text(b, p); p += 1
    return runs
def slim(b):
    ver, at, where, after = head(b); arr = arrays(b, at); end = len(b.rstrip(b"\0"))
    order = sorted(at, key=lambda k: at[k]); last = order[-1]
    if last == "LODs":                                  # the last part is short, find its true end
        _, p = text(b, at[last]); n = i32(b, p); p += 4
        for _ in range(n): p += 4; _, p = text(b, p); _, p = text(b, p)
        end = p
    else: end = min(len(b), end + 16)
    if "MeshParts" not in at or not arr: return b[:end], None   # movement only, nothing to draw
    n = {v[1] for v in arr.values()}; runs = indexruns(b, at, ver)
    if len(n) != 1: return b[:end], None
    for k in ("BlendIndices", "BlendWeights"):          # moving skins: leave the corners alone
        if k in at and i32(b, text(b, at[k])[1]) > 0: return b[:end], None
    n = n.pop(); a = np.ascontiguousarray(np.hstack([arr[k][2] for k in arr])); v = a.view([("", a.dtype)] * a.shape[1]).ravel()
    _, first, inv = np.unique(v, return_index=True, return_inverse=True); inv = inv.ravel()
    rank = np.argsort(np.argsort(first)); keep = np.sort(first); new = rank[inv].astype("<i4")
    if len(keep) > 0.97 * n: return b[:end], None
    out = bytearray(b[:min(at.values())]); pos = {}
    for k in order:
        s = at[k]; e = end if k == last else at[order[order.index(k) + 1]]; pos[k] = len(out)
        if k in arr:
            p, _, x = arr[k]; out += b[s:p] + struct.pack("<i", len(keep)) + x[keep].tobytes()
        elif k == "MeshParts":
            c = s
            for p, m in runs: out += b[c:p] + new[np.frombuffer(b, dtype="<i4", count=m, offset=p)].tobytes(); c = p + 4 * m
            out += b[c:e]
        elif k == "ModelInfo":
            _, p = text(b, s); out += b[s:p + 4] + struct.pack("<i", len(keep)) + b[p + 8:e]
        else: out += b[s:e]
    for k, p in where.items(): struct.pack_into("<i", out, p, pos[k])
    out = bytes(out); ver2, at2, _, _ = head(out); arr2 = arrays(out, at2); runs2 = indexruns(out, at2, ver2)
    a2 = np.hstack([arr2[k][2] for k in arr2])
    for (p, m), (q, _) in zip(runs, runs2):
        if not np.array_equal(a[np.frombuffer(b, dtype="<i4", count=m, offset=p)], a2[np.frombuffer(out, dtype="<i4", count=m, offset=q)]): raise SystemExit("a corner changed")
    return out, (n, len(keep))
files_in = sys.argv[1:]; folder = None
if files_in[0] == "--out": folder = files_in[1]; files_in = files_in[2:]; os.makedirs(folder, exist_ok=True)
for f in files_in:
    z = zipfile.ZipFile(f); w = zipfile.ZipFile(os.path.join(folder, os.path.basename(f)), "w", zipfile.ZIP_DEFLATED, compresslevel=6) if folder else None
    was = zipped = now = nowz = same = files = corners = left = other = 0
    for i in z.infolist():
        if not i.filename.lower().endswith(".mwm"):
            other += i.compress_size
            if w: w.writestr(i, z.read(i))
            continue
        b = z.read(i); s, c = slim(b); files += 1; was += len(b); zipped += i.compress_size; now += len(s); nowz += len(zlib.compress(s, 9 if not w else 1))
        if c: corners += c[0]; left += c[1]
        if w: w.writestr(i.filename, s)
    print(f"{os.path.basename(f)}: {files} models checked, every triangle keeps its exact corners | unpacked {was / MB:.0f} MB to {now / MB:.0f} MB | zipped {zipped / MB:.1f} MB to {nowz / MB:.1f} MB | corners in the slimmed ones {corners:,} to {left:,} | whole mod zipped {(zipped + other) / MB:.0f} MB to {(nowz + other) / MB:.0f} MB")
    if w: w.close(); print("  written:", os.path.getsize(os.path.join(folder, os.path.basename(f))) / MB, "MB")
