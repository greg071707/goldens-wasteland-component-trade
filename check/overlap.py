import json, sys
r = json.load(open(sys.argv[1])); seen = {}
for w, m in r.items():
    for k, h in m.get("defs", {}).items():
        seen.setdefault(k, []).append((m["name"], h[-1]))
        if len(h) > 1: print("TWICE IN ONE MOD", m["name"], k, len(h))
pairs = {}
for k, v in seen.items():
    if len(v) > 1: pairs.setdefault(" + ".join(n for n, _ in v), []).append(k + ("" if len({h for _, h in v}) > 1 else " (same)"))
for p, ks in sorted(pairs.items(), key=lambda x: -len(x[1])): print("OVERLAP", len(ks), p, "\n    ", "; ".join(ks[:60]))
tot = [sum(m.get(x, 0) for m in r.values()) / 1e6 for x in ("zip", "unpacked", "dds", "mwm")]
print("TOTAL MB zip/unpacked/dds/mwm", tot)
