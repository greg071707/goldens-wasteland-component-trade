# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
# Builds Data/CubeBlocks/GW_OldConcreteIDs.sbc and Data/ResearchBlocks_OldConcreteIDs.sbc:
# a hidden copy of every Golden's Building Blocks block under its old AQD_ ID, so old blueprints and
# projections load instead of losing those blocks. Same models, stats and components (GW_Concrete).
import re, sys, glob, os
base = sys.argv[1]
def old_id(gw):
    for new, old in (("GW_CondensedArmor_", "AQD_Condensed_"), ("GW_BR_", "AQD_BR_"), ("GW_LG_", "AQD_LG_")):
        if gw.startswith(new): return old + gw[len(new):]
    return None
defs, ids = [], []
for f in sorted(glob.glob(os.path.join(base, "Data/CubeBlocks/*.sbc"))):
    s = open(f, encoding="utf-8-sig").read()
    for m in re.finditer(r"<Definition\b.*?</Definition>", s, re.S):
        d = m.group(0)
        sub = re.search(r"<SubtypeId>([^<]+)</SubtypeId>", d).group(1)
        old = old_id(sub)
        if not old: continue
        d = d.replace("<SubtypeId>%s</SubtypeId>" % sub, "<SubtypeId>%s</SubtypeId>" % old, 1)
        d = re.sub(r"<BlockPairName>([^<]*)</BlockPairName>", lambda p: "<BlockPairName>OLD_%s</BlockPairName>" % p.group(1), d, 1)
        if "<GuiVisible>" in d: d = re.sub(r"<GuiVisible>[^<]*</GuiVisible>", "<GuiVisible>false</GuiVisible>", d)
        else: d = d.replace("</Definition>", "<GuiVisible>false</GuiVisible></Definition>")
        d = re.sub(r"<DisplayName>([^<]*)</DisplayName>", lambda p: "<DisplayName>%s (old)</DisplayName>" % p.group(1), d, 1)
        defs.append(d); ids.append((old, sub))
hdr = '<?xml version="1.0" encoding="utf-8"?>\n<!-- Old AQD_ IDs, hidden from the G menu. Generated from this mod\'s own blocks by make_aliases.py. -->\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n<CubeBlocks>\n'
open(os.path.join(base, "Data/CubeBlocks/GW_OldConcreteIDs.sbc"), "w", encoding="utf-8").write(hdr + "\n".join(defs) + "\n</CubeBlocks>\n</Definitions>\n")
# research: unlock each old ID with the same groups as its new twin
rs = open(os.path.join(base, "Data/ResearchBlocks.sbc"), encoding="utf-8-sig").read()
out = []
for old, sub in ids:
    m = re.search(r'<ResearchBlock\b[^>]*>\s*<Id Type="CubeBlock" Subtype="%s"\s*/>.*?</ResearchBlock>' % re.escape(sub), rs, re.S)
    if m: out.append(m.group(0).replace('Subtype="%s"' % sub, 'Subtype="%s"' % old, 1))
open(os.path.join(base, "Data/ResearchBlocks_OldConcreteIDs.sbc"), "w", encoding="utf-8").write(
    '<?xml version="1.0"?>\n<Definitions xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">\n<ResearchBlocks>\n' + "\n".join(out) + "\n</ResearchBlocks>\n</Definitions>\n")
print(len(defs), "old IDs,", len(out), "research entries")
