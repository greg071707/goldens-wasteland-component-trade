#!/usr/bin/env python3
"""placeholder: writes one test model"""
import os, sys
out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
os.makedirs(out, exist_ok=True)
with open(os.path.join(out, "GWTestBox.gwm"), "w") as f:
    f.write("SOURCE -\nM PaintedMetal_Colorable\n")
    vs = [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1)]
    for v in vs: f.write("V %g %g %g 0 0 -1 0 0\n" % v)
    f.write("T 0 2 1\nT 0 3 2\n")
