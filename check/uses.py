# Which mods' blocks does the world really use? usage: uses.py rep.json world_dir
import collections, gzip, json, os, re, sys
rep = json.load(open(sys.argv[1]))
p = [os.path.join(r, f) for r, _, fs in os.walk(sys.argv[2]) for f in fs if re.match(r"SANDBOX_.*\.sbs$", f)][0]
b = open(p, "rb").read(); t = (gzip.decompress(b) if b[:2] == b"\x1f\x8b" else b).decode("utf-8", "replace")
c = collections.Counter(re.findall(r'<MyObjectBuilder_CubeBlock[^>]*>\s*<SubtypeName>([^<]*)', t))
own = collections.defaultdict(set)
for m in rep.values():
    for k in m.get("defs", {}):
        if k.startswith("CubeBlocks|"): own[k.split("/", 1)[1]].add(m["name"])
print("blocks", sum(c.values()), "kinds", len(c))
tot = collections.Counter(); ex = collections.defaultdict(collections.Counter)
for s, n in c.items():
    if s and s in own: g = " + ".join(sorted(own[s])); tot[g] += n; ex[g][s] = n
for g, n in tot.most_common(): print("  USES", n, g, ex[g].most_common(6))
