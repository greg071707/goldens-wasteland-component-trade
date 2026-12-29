# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Compares the mod error lines of two loads.  usage: errs.py <lines of the first load> <lines of this load>
import collections, sys
a, b = (collections.Counter(l.strip() for l in open(p, encoding="utf-8-sig", errors="replace") if l.strip()) for p in sys.argv[1:3])
print(f"  ERRS first {sum(a.values())} lines, {len(a)} different | this one {sum(b.values())} lines, {len(b)} different")
for name, only in (("only in the first", a.keys() - b.keys()), ("only in this one", b.keys() - a.keys())):
    print(f"  ERRS {name}: {len(only)}")
    for l in sorted(only)[:15]: print("    ", l[:230])
d = sorted(((b[k] - a[k], k) for k in a.keys() & b.keys() if a[k] != b[k]), key=lambda t: -abs(t[0]))
print(f"  ERRS same line, other count: {len(d)}, together {sum(n for n, _ in d):+d}")
for n, l in d[:10]: print(f"     {n:+d} ({a[l]} to {b[l]})", l[:200])
