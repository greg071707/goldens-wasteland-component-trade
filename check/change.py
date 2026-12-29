# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Test only: changes the text of one block of an unpacked mod and adds one new block with a picture of its own.
# usage: change.py <mod folder>
import os, re, sys
done = False
for d, _, fs in os.walk(os.path.join(sys.argv[1], "Data")):
    for f in sorted(fs):
        p = os.path.join(d, f)
        if done or not f.lower().endswith(".sbc"): continue
        s = open(p, encoding="utf-8-sig").read()
        m = re.search(r"<CubeBlocks>.*?(<Definition\b.*?</Definition>)", s, re.S)
        if not m or "<Icon>" not in m[1] or "<SubtypeId>" not in m[1]: continue
        name = re.search(r"<SubtypeId>(.*?)</SubtypeId>", m[1])[1]
        s2 = s[:m.start(1)] + re.sub(r"<DisplayName>.*?</DisplayName>", "<DisplayName>Changed on purpose</DisplayName>", m[1], count=1) + s[m.end(1):]
        new = re.sub(r"<SubtypeId>.*?</SubtypeId>", "<SubtypeId>GW_TestOfTheCutter</SubtypeId>", m[1], count=1)
        new = re.sub(r"<Icon>.*?</Icon>", r"<Icon>Textures\\GW_Test\\new_icon.dds</Icon>", new, count=1)
        open(p, "w", encoding="utf-8").write(s2)
        head = s[:s.index("<CubeBlocks>")]
        open(os.path.join(sys.argv[1], "Data", "GW_Test.sbc"), "w", encoding="utf-8").write(head + "<CubeBlocks>" + new + "</CubeBlocks></Definitions>")
        os.makedirs(os.path.join(sys.argv[1], "Textures", "GW_Test"), exist_ok=True)
        open(os.path.join(sys.argv[1], "Textures", "GW_Test", "new_icon.dds"), "wb").write(os.urandom(5000))
        print("changed the text of", name, "in", f, "and added GW_TestOfTheCutter with a new icon"); done = True
if not done: sys.exit("no block found to change")
