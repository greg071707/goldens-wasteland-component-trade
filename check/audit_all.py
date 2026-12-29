# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# A short look at every mod: what takes the download, what nothing points at, copies, picture sizes, sound formats.
# usage: audit_all.py <folder with zips>
import collections, os, struct, sys, zipfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from refs import Refs
MB = 1048576
seen = collections.defaultdict(list)
for f in sorted(os.listdir(sys.argv[1]), key=lambda f: -os.path.getsize(os.path.join(sys.argv[1], f))):
    p = os.path.join(sys.argv[1], f); z = zipfile.ZipFile(p); R = Refs(z); info = R.info
    def size(names): return f"{len(names)} files, {sum(info[n].compress_size for n in names) / MB:.1f} MB zipped, {sum(info[n].file_size for n in names) / MB:.1f} MB unpacked"
    print(f"\n=== {f} {os.path.getsize(p) / MB:.1f} MB |", size(list(info)))
    by = collections.defaultdict(list)
    for n in info: by[os.path.splitext(n)[1]].append(n)
    for e, l in sorted(by.items(), key=lambda x: -sum(info[n].compress_size for n in x[1]))[:9]: print("  type", e or "(none)", size(l))
    used = R.closure(R.roots); unused = [n for n in info if n not in used and n not in R.roots]
    print("  nothing points at", size(unused), "|", ", ".join(sorted(unused, key=lambda n: -info[n].compress_size)[:6]))
    dup = collections.defaultdict(list)
    for n, i in info.items():
        if i.file_size > 1024: dup[(i.CRC, i.file_size)].append(n); seen[(i.CRC, i.file_size)].append((f, i.compress_size))
    print("  extra copies inside the mod", size([n for l in dup.values() if len(l) > 1 for n in l[1:]]))
    dds = collections.defaultdict(list)
    for n in by.get(".dds", []):
        h = z.open(info[n]).read(148)
        if h[:4] == b"DDS ": dds[max(struct.unpack("<II", h[12:20]))].append(n)
    for s, l in sorted(dds.items(), reverse=True)[:5]: print("  pictures, longest side", s, "|", size(l))
    png = collections.defaultdict(list)
    for n in by.get(".png", []):
        h = z.open(info[n]).read(33)
        if h[:8] == b"\x89PNG\r\n\x1a\n": w, hh, bits, kind = struct.unpack(">IIBB", h[16:26]); png[(w, hh, bits, {0: "grey", 2: "RGB", 3: "palette", 6: "RGBA"}.get(kind, kind))].append(n)
    for s, l in sorted(png.items(), key=lambda x: -sum(info[n].file_size for n in x[1]))[:8]:
        raw = s[0] * s[1] * s[2] / 8 * {"grey": 1, "RGB": 3, "RGBA": 4}.get(s[3], 1) * len(l)
        print("  png", s, "|", size(l), f"| {raw / MB:.0f} MB of raw pixels |", ", ".join(l[:3]))
    for n in by.get(".wav", []) + by.get(".xwm", []):
        h = z.open(info[n]).read(60)
        if h[:4] != b"RIFF": continue
        tag, ch, rate, bps = struct.unpack("<HHII", h[20:32])
        if info[n].file_size > 200000: print(f"  sound {n} {h[8:12].decode('latin1')} codec {tag:#x} {ch} ch {rate} Hz {bps * 8 // 1000} kbit/s {info[n].file_size / MB:.1f} MB, about {info[n].file_size / max(bps, 1):.0f} s")
    big = sorted(info, key=lambda n: -info[n].compress_size)[:8]
    print("  biggest:", "; ".join(f"{n} {info[n].compress_size / MB:.1f}/{info[n].file_size / MB:.1f} MB" for n in big))
both = [(k, v) for k, v in seen.items() if len({m for m, _ in v}) > 1]
print(f"\nThe same file in more than one mod: {len(both)} files, {sum(v[0][1] * (len(v) - 1) for _, v in both) / MB:.1f} MB zipped could be saved only by merging those mods")
pairs = collections.Counter(tuple(sorted({m for m, _ in v})) for _, v in both)
for k, c in pairs.most_common(8): print("  ", k, c)
