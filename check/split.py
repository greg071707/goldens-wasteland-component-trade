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
# Definitions that share files belong together, unless a file is shared by very many.
users = collections.Counter(f for u in units for f in u["need"]); common = {f for f, c in users.items() if c > max(24, len(units) // 60)}
up = list(range(len(units)))
def find(a):
    while up[a] != a: up[a] = up[up[a]]; a = up[a]
    return a
seen = {}
for i, u in enumerate(units):
    keys = [("f", f) for f in u["need"] if f not in common] + ([("i", u["id"])] if u["id"] else [("w", u["file"], u["box"])])
    for k in keys:
        if k in seen: up[find(i)] = find(seen[k])
        else: seen[k] = i
groups = collections.defaultdict(list)
for i in range(len(units)): groups[find(i)].append(i)
print(len(groups), "groups, biggest", sorted((len(g) for g in groups.values()), reverse=True)[:8], "| files shared by many:", len(common))
bins = [{"units": [], "files": set()} for _ in range(parts)]
for g in sorted(groups.values(), key=lambda g: -len(set().union(*(units[i]["need"] for i in g)))):
    need = set().union(*(units[i]["need"] for i in g))
    b = min(bins, key=lambda b: (len(b["files"] | need) + len(b["units"]) / 4, len(b["units"]))); b["units"] += g; b["files"] |= need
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
