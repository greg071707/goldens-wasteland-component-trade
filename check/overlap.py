# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Things that more than one of our mods defines (the last mod in the list wins), and files that really nothing uses.
# usage: overlap.py <folder with zips>
import collections, os, sys, xml.etree.ElementTree as ET, zipfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from refs import Refs
MB = 1048576; who = collections.defaultdict(list); count = {}
for f in sorted(os.listdir(sys.argv[1])):
    z = zipfile.ZipFile(os.path.join(sys.argv[1], f)); R = Refs(z); ids = {}
    for n in R.sbc:
        root = ET.fromstring(z.read(R.info[n]))
        for box in root:
            for e in ([box] if box.find("Id") is not None else list(box)):
                i = e.find("Id")
                if i is None: continue
                t = (i.get("Type") or i.findtext("TypeId") or "").replace("MyObjectBuilder_", ""); s = i.get("Subtype") or i.findtext("SubtypeId") or ""
                models = sorted({R.resolve(x) for x in R.strings(ET.tostring(e, encoding="unicode")) if R.resolve(x)})
                ids[t + "/" + s] = tuple((m, R.info[m].CRC) for m in models)
    count[f] = len(ids)
    for k, v in ids.items(): who[k].append((f, v))
    used = R.closure(R.roots); left = [n for n in R.info if n not in used and n not in R.roots]
    print(f, len(ids), "definitions | really unused:", len(left), "files", f"{sum(R.info[n].compress_size for n in left) / MB:.1f} MB zipped {sum(R.info[n].file_size for n in left) / MB:.1f} MB unpacked |", "; ".join(sorted(left, key=lambda n: -R.info[n].compress_size)[:5]))
pairs = collections.defaultdict(list)
for k, l in who.items():
    if len(l) > 1: pairs[tuple(f for f, _ in l)].append((k, len({v for _, v in l}) == 1))
print()
for p, l in sorted(pairs.items(), key=lambda x: -len(x[1])):
    print("both define", len(l), "things, with the same files", sum(s for _, s in l), "|", " and ".join(f"{f} ({count[f]} in all)" for f in p), "|", ", ".join(k for k, _ in l[:12]))
g = {k for k, l in who.items() if any(f == "6581987.zip" for f, _ in l)}
only = sorted(k for k in g if not any(f == "6633491.zip" for f, _ in who[k]))
print("\nGenerators mod: things the pack does not have:", len(only), "of", len(g), "|", ", ".join(only[:60]))
