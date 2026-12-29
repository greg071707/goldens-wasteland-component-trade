# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# How heavy the models of each mod are to draw: triangles near and far away, and what fills the files.
# usage: models.py <folder with zips>
import collections, os, struct, sys, zipfile
MB = 1048576
class Bin:
    def __init__(self, b): self.b = b; self.p = 0
    def i(self): v = struct.unpack_from("<i", self.b, self.p)[0]; self.p += 4; return v
    def f(self): v = struct.unpack_from("<f", self.b, self.p)[0]; self.p += 4; return v
    def s(self):
        n = shift = 0
        while True:
            c = self.b[self.p]; self.p += 1; n |= (c & 127) << shift; shift += 7
            if c < 128: break
        v = self.b[self.p:self.p + n].decode("utf-8", "replace"); self.p += n; return v
def model(b):
    r = Bin(b); r.s(); v = [r.s() for _ in range(r.i())]
    m = {"tris": 0, "verts": 0, "lods": [], "parts": [], "sections": {}}
    at = {}
    for _ in range(r.i()): k = r.s(); at[k] = r.i()
    ends = sorted(list(at.values()) + [len(b)])
    for k, o in at.items(): m["sections"][k] = ends[ends.index(o) + 1] - o if o != ends[-1] else 0
    if "ModelInfo" in at: r.p = at["ModelInfo"]; r.s(); m["tris"] = r.i(); m["verts"] = r.i()
    if "LODs" in at:
        r.p = at["LODs"]; r.s()
        for _ in range(r.i()): d = r.f(); n = r.s(); r.s(); m["lods"].append((d, n))
    if "Dummies" in at:
        r.p = at["Dummies"]; r.s()
        for _ in range(r.i()):
            r.s(); r.p += 64
            for _ in range(r.i()):
                k = r.s(); x = r.s()
                if k == "file": m["parts"].append(x)
    return m
for f in sorted(os.listdir(sys.argv[1]), key=lambda f: -os.path.getsize(os.path.join(sys.argv[1], f))):
    z = zipfile.ZipFile(os.path.join(sys.argv[1], f)); M = {}; bad = 0; info = {}
    for i in z.infolist():
        n = i.filename.replace("\\", "/").lower()
        if not n.endswith(".mwm"): continue
        info[n] = i
        try: M[n] = model(z.read(i))
        except Exception as e: bad += 1
    if not M: continue
    def full(n, base):
        n = n.replace("\\", "/").lower(); n = n if n.endswith(".mwm") else n + ".mwm"
        return n if n in M else None
    islod = set(); ispart = set()
    for n, m in M.items():
        for d, l in m["lods"]:
            x = full(l, n)
            if x and x != n: islod.add(x)
        for p in m["parts"]:
            x = os.path.normpath(os.path.join(os.path.dirname(n), p.replace("\\", "/").lower())) + ".mwm"
            if x in M: ispart.add(x)
    main = [n for n in M if n not in islod]
    size = lambda l: f"{len(l)} models, {sum(M[n]['tris'] for n in l):,} triangles, {sum(info[n].file_size for n in l) / MB:.0f} MB unpacked, {sum(info[n].compress_size for n in l) / MB:.0f} MB zipped"
    print(f"\n=== {f}: {size(list(M))}, unreadable {bad}\n  near versions {size(main)}\n  far-away versions {size(islod)}\n  moving parts {len(ispart)}")
    sec = collections.Counter()
    for m in M.values():
        for k, v in m["sections"].items(): sec[k] += v
    print("  what fills the files:", ", ".join(f"{k} {v / MB:.1f} MB" for k, v in sec.most_common(9)))
    def ratio(n):
        got = [(d, M[full(l, n)]["tris"]) for d, l in M[n]["lods"] if full(l, n)]
        return got
    big = [n for n in main if M[n]["tris"] >= 3000]
    nolod = [n for n in big if not ratio(n)]
    print(f"  3,000 triangles or more: {len(big)}, of those with no far-away version: {size(nolod)}")
    lazy = [n for n in big if ratio(n) and min(t for _, t in ratio(n)) > 0.7 * M[n]["tris"]]
    print(f"  far-away versions that save under 30 percent: {len(lazy)} |", "; ".join(f"{os.path.basename(n)} {M[n]['tris']:,} then {ratio(n)}" for n in sorted(lazy, key=lambda n: -M[n]['tris'])[:6]))
    late = [n for n in big if ratio(n) and ratio(n)[0][0] >= 60]
    print(f"  first far-away version only from 60 m on: {len(late)}")
    for n in sorted(main, key=lambda n: -M[n]["tris"])[:14]:
        print(f"  heaviest {n} {M[n]['tris']:,} triangles {M[n]['verts']:,} corners {info[n].file_size / MB:.1f} MB, far away: " + (", ".join(f"{d:.0f} m {t:,}" for d, t in ratio(n)) or "none"))
    per = [info[n].file_size / max(M[n]["tris"], 1) for n in M if M[n]["tris"] > 500]
    if per: per.sort(); print(f"  bytes per triangle: middle {per[len(per) // 2]:.0f}, highest {per[-1]:.0f}")
    fat = sorted((n for n in M), key=lambda n: -info[n].file_size)[:3]
    for n in fat: print("  biggest file", n, f"{info[n].file_size / MB:.1f} MB", {k: round(v / MB, 2) for k, v in sorted(M[n]["sections"].items(), key=lambda x: -x[1])[:8]})
