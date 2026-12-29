# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Reads a server log: how long the load took and where the waits were.  usage: phases.py <label> <log>
import re, sys
from datetime import datetime
L = []
for l in open(sys.argv[2], encoding="utf-8", errors="replace"):
    m = re.match(r"(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3}) - Thread:\s*(\d+) ->\s*(.*)", l)
    if m: L.append((datetime.strptime(m.group(1), "%Y-%m-%d %H:%M:%S.%f"), m.group(2), m.group(3).strip()))
def at(p):
    for t, _, s in L:
        if re.search(p, s): return t
a, b, w = at(r"Loading session:"), at(r"Game ready"), at(r"HARNESS MODE")
print(f"LOAD {sys.argv[1]}: loading session to game ready {(b - a).total_seconds():.1f} s" if a and b else f"LOAD {sys.argv[1]}: not finished")
main = [x for x in L if x[1] == "1" and a and x[0] >= a and (not b or x[0] <= b)]
gaps = sorted(((main[i + 1][0] - main[i][0]).total_seconds(), main[i][2][:90], main[i + 1][2][:90]) for i in range(len(main) - 1))[::-1][:12]
for g, x, y in gaps:
    if g > 0.4: print(f"  wait {g:.1f} s between [{x}] and [{y}]")
