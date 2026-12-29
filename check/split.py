# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Test only. Cuts one big mod into smaller mods that each hold their own definitions and every file those point at.
# Block names stay the same. Files that several parts need are copied into each of them.
# usage: split.py <mod.zip> <out folder> <parts> [keep-unused]
import collections, os, re, sys, xml.etree.ElementTree as ET, zipfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from refs import Refs
ET.register_namespace("xsi", "http://www.w3.org/2001/XMLSchema-instance"); ET.register_namespace("xsd", "http://www.w3.org/2001/XMLSchema")
src, out, parts = sys.argv[1], sys.argv[2], int(sys.argv[3]); keep = "keep-unused" in sys.argv
z = zipfile.ZipFile(src); R = Refs(z); info = R.info; os.makedirs(out, exist_ok=True)
def ident(e):
    i = e.find("Id")
    if i is None: return None
    t = i.get("Type") or (i.findtext("TypeId") or ""); s = i.get("Subtype") or (i.findtext("SubtypeId") or "")
    return t.replace("MyObjectBuilder_", "") + "/" + s
# A unit is one definition, or a whole file when it can't be cut.
units = []; whole = []
for n in sorted(R.sbc):
    root = ET.fromstring(z.read(info[n]))
    for bi, box in enumerate(root):
        kids = [box] if box.find("Id") is not None or not len(box) else list(box)
        for k in kids:
            text = ET.tostring(k, encoding="unicode"); first = {r for r in (R.resolve(s) for s in R.strings(text)) if r}
            units.append({"file": n, "box": bi, "tag": box.tag, "inside": k is not box, "el": k, "id": ident(k), "need": first | R.closure(first)})
other = [n for n in info if n not in R.sbc]
used = set().union(*(u["need"] for u in units)) if units else set()
data = [n for n in other if n.startswith("data/") or "/" not in n]          # scripts, texts, mod info: stay together
rest = [n for n in other if n not in used and n not in data]
print(f"{len(units)} definitions in {len(R.sbc)} files, {len(used)} files used by them, {len(rest)} files nothing points at, {len(data)} other data files")
# Definitions that share files belong together. A file shared by many is copied into each part that needs it instead;
# "many" is lowered until no group is bigger than its share of the files.
users = collections.Counter(f for u in units for f in u["need"]); share = len(used) / parts
def group(limit):
    common = {f for f, c in users.items() if c > limit}; up = list(range(len(units))); seen = {}
    def find(a):
        while up[a] != a: up[a] = up[up[a]]; a = up[a]
        return a
    for i, u in enumerate(units):
        for k in [("f", f) for f in u["need"] if f not in common] + ([("i", u["id"])] if u["id"] else [("w", u["file"], u["box"])]):
            if k in seen: up[find(i)] = find(seen[k])
            else: seen[k] = i
    g = collections.defaultdict(list)
    for i in range(len(units)): g[find(i)].append(i)
    return list(g.values()), common
for limit in (200, 100, 60, 40, 24, 16, 12, 8, 6, 4, 3, 2):
    groups, common = group(limit); sizes = sorted((len(set().union(*(units[i]["need"] for i in g))) for g in groups), reverse=True)
    if sizes[0] <= share * 0.9: break
print(len(groups), "groups, biggest", sizes[:8], "files | copied where needed: files used by more than", limit, "things,", len(common), "files,", f"{sum(info[f].compress_size for f in common) / 1048576:.0f} MB")
bins = [{"units": [], "files": set()} for _ in range(parts)]
for g in sorted(groups, key=lambda g: -len(set().union(*(units[i]["need"] for i in g)))):
    need = set().union(*(units[i]["need"] for i in g)); room = [b for b in bins if len(b["files"] | need) <= share * 1.12] or [min(bins, key=lambda b: len(b["files"] | need))]
    extra = lambda b: sum(info[f].compress_size for f in need - b["files"]) if b["files"] else sum(info[f].compress_size for f in need) * 0.999
    b = min(room, key=lambda b: (round(extra(b) / 1048576, 1), len(b["files"]) + len(b["units"]) / 4)); b["units"] += g; b["files"] |= need
total = 0
for k, b in enumerate(bins, 1):
    p = os.path.join(out, f"part{k}.zip"); boxes = collections.defaultdict(lambda: collections.defaultdict(list))
    for i in sorted(b["units"]): u = units[i]; boxes[u["file"]][(u["box"], u["tag"], u["inside"])].append(u["el"])
    with zipfile.ZipFile(p, "w", zipfile.ZIP_DEFLATED, compresslevel=1) as w:
        for f, bx in boxes.items():
            root = ET.Element("Definitions")
            for (_, tag, inside), els in sorted(bx.items(), key=lambda x: x[0][0]):
                if inside: ET.SubElement(root, tag).extend(els)
                else: root.extend(els)
            w.writestr(info[f].filename, b'<?xml version="1.0"?>\n' + ET.tostring(root, encoding="utf-8"))
        names = set(b["files"]) - set(R.sbc)
        if k == 1: names |= set(data) | (set(rest) if keep else set())
        for f in names: w.writestr(info[f].filename, z.read(info[f]), zipfile.ZIP_STORED if f.endswith((".xwm", ".png", ".jpg")) else zipfile.ZIP_DEFLATED)
        count = len(w.namelist())
    total += os.path.getsize(p)
    kinds = collections.Counter("/".join(f.split("/")[:3]) for f in b["files"] if f.endswith(".mwm"))
    print(f"part{k}: {len(b['units'])} definitions, {count} files, {os.path.getsize(p) / 1048576:.0f} MB, mostly", ", ".join(a for a, _ in kinds.most_common(4)))
print(f"all parts {total / 1048576:.0f} MB, the one big mod {os.path.getsize(src) / 1048576:.0f} MB")
# Every file must find in its own part what it found in the one big mod. Files nothing points at don't count.
lost = []; loose = 0; unused = set(rest)
for k in range(1, parts + 1):
    P = Refs(zipfile.ZipFile(os.path.join(out, f"part{k}.zip")))
    for n in P.info:
        if n not in info or n in R.sbc: continue
        gone = R.out(n) - P.out(n)
        if n in unused: loose += len(gone)
        else: lost += [(k, n, g) for g in gone]
    text = {s for n in P.sbc for s in P.strings(P.z.read(P.info[n]).decode("utf-8", "replace"))}
    lost += [(k, "definitions", s) for s in text if R.resolve(s) and not P.resolve(s)]
print("references that no longer find their file:", len(lost), "| in files nothing uses:", loose)
for x in lost[:20]: print("  ", *x)
