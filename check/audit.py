# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Looks inside one of our mod zips: what takes the space, what nothing uses, what is in there twice.
# usage: audit.py <mod.zip> <game Content folder>
import collections, os, re, struct, sys, xml.etree.ElementTree as ET, zipfile, zlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from refs import Refs
z = zipfile.ZipFile(sys.argv[1]); R = Refs(z); info = R.info
MB = 1048576
def mb(x): return f"{x / MB:.1f} MB"
def size(names): return f"{len(names)} files, {mb(sum(info[n].compress_size for n in names))} zipped, {mb(sum(info[n].file_size for n in names))} unpacked"
print("ALL", size(list(info)))
by = collections.defaultdict(list)
for n in info: by[os.path.splitext(n)[1]].append(n)
for e, l in sorted(by.items(), key=lambda x: -sum(info[n].compress_size for n in x[1])): print("  type", e or "(none)", size(l))
top = collections.defaultdict(list)
for n in info: top["/".join(n.split("/")[:2])].append(n)
for e, l in sorted(top.items(), key=lambda x: -sum(info[n].compress_size for n in x[1]))[:30]: print("  folder", e, "|", size(l))
print("\nDEFINITION FILES", len(R.sbc))
kinds = collections.Counter(); paths = collections.Counter()
for n in R.sbc:
    try: root = ET.fromstring(z.read(info[n]))
    except Exception as e: print("  cannot read", n, e); continue
    for k in root:
        c = len(k) if len(k) and k.find("Id") is None else 1; kinds[k.tag] += c
for k, c in kinds.most_common(25): print("  ", k, c)
big = sorted(R.sbc, key=lambda n: -info[n].file_size)[:12]
for n in big: print("  biggest", n, mb(info[n].file_size), "points at", len(R.out(n)), "files of the mod")
used = R.closure(R.roots)
unused = [n for n in info if n not in used and n not in R.roots]
print("\nNOTHING POINTS AT", size(unused))
g = collections.defaultdict(list)
for n in unused: g["/".join(n.split("/")[:4])].append(n)
for e, l in sorted(g.items(), key=lambda x: -sum(info[n].compress_size for n in x[1]))[:40]: print("  unused", e, "|", size(l))
for n in sorted(unused, key=lambda n: -info[n].compress_size)[:25]: print("  biggest unused", n, mb(info[n].compress_size))
dup = collections.defaultdict(list)
for n, i in info.items():
    if i.file_size > 1024: dup[(i.CRC, i.file_size)].append(n)
extra = [n for l in dup.values() if len(l) > 1 for n in l[1:]]
print("\nTHE SAME FILE TWICE OR MORE: extra copies", size(extra))
for l in sorted((l for l in dup.values() if len(l) > 1), key=lambda l: -info[l[0]].compress_size * (len(l) - 1))[:25]: print("  ", len(l), "x", mb(info[l[0]].compress_size), "|", " | ".join(l[:3]))
if len(sys.argv) > 2 and os.path.isdir(sys.argv[2]):
    sizes = collections.defaultdict(list)
    for n, i in info.items(): sizes[i.file_size].append(n)
    same = []
    for d, _, fs in os.walk(sys.argv[2]):
        for f in fs:
            p = os.path.join(d, f)
            if not f.lower().endswith((".mwm", ".dds", ".xwm")): continue
            s = os.path.getsize(p)
            if s < 1024 or s not in sizes: continue
            c = zlib.crc32(open(p, "rb").read())
            for n in sizes[s]:
                if info[n].CRC == c: same.append(n)
    same = sorted(set(same)); print("\nEXACT COPIES OF FILES THE GAME ALREADY HAS (only models can be checked, the server has few pictures)", size(same))
    for n in sorted(same, key=lambda n: -info[n].compress_size)[:15]: print("  ", n, mb(info[n].compress_size))
print("\nPICTURES")
kind = collections.defaultdict(list); fmt = collections.defaultdict(list); nomip = []
for n in by.get(".dds", []):
    with z.open(info[n]) as f: h = f.read(148)
    if h[:4] != b"DDS ": continue
    hh, w = struct.unpack("<II", h[12:20]); mips = struct.unpack("<I", h[28:32])[0]; four = h[84:88]
    name = four.decode("latin1") if four.strip(b"\0") else "raw" + str(struct.unpack("<I", h[88:92])[0])
    if four == b"DX10": name = "DX10-" + str(struct.unpack("<I", h[128:132])[0])
    kind[max(w, hh)].append(n); fmt[name].append(n)
    if mips <= 1 and max(w, hh) >= 512: nomip.append(n)
for s, l in sorted(kind.items(), reverse=True): print("  longest side", s, "|", size(l))
for s, l in sorted(fmt.items(), key=lambda x: -sum(info[n].compress_size for n in x[1])): print("  format", s, "|", size(l))
print("  512 or bigger without smaller versions", size(nomip))
for n in sorted(by.get(".dds", []), key=lambda n: -info[n].compress_size)[:25]: print("  biggest", n, mb(info[n].compress_size), "zipped", mb(info[n].file_size), "unpacked")
print("\nMODELS")
m = by.get(".mwm", []); lod = [n for n in m if re.search(r"lod\d", n)]
print("  far-away versions (LOD)", size(lod)); print("  the rest", size([n for n in m if n not in set(lod)]))
main = [n for n in m if n not in set(lod)]
for limit in (1, 2, 5, 10): print("  models over", limit, "MB unpacked", size([n for n in main if info[n].file_size > limit * MB]))
haslod = [n for n in main if any("lod" in x for x in R.out(n))]
print("  models over 1 MB with no far-away version", size([n for n in main if info[n].file_size > MB and n not in set(haslod)]))
for n in sorted(m, key=lambda n: -info[n].file_size)[:25]: print("  biggest", n, mb(info[n].file_size), "far-away versions:", sum("lod" in x for x in R.out(n)))
