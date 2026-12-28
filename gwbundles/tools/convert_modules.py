# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Turns each old plugin's source into a bundle module (run once; output is committed).
- TorchPluginBase -> GwModule
- whole-world scans -> the shared lists in GwShared
Files under a Shared/ folder (GwWater's engine, shared with the PC mod script) are left alone."""
import os, re, sys
root = sys.argv[1]
S = 'GwBundles.Core.GwShared'
report = []
for dp, dn, fn in os.walk(root):
    if os.sep + 'Shared' in dp: continue
    for f in fn:
        if not f.endswith('.cs'): continue
        p = os.path.join(dp, f); s = open(p, encoding='utf-8-sig').read(); o = s
        s = re.sub(r':\s*TorchPluginBase\b', ': GwBundles.Core.GwModule', s)
        s = re.sub(r'\(ITorchPlugin\)\(object\)this', 'Host', s)
        s = re.sub(r'\((TorchPluginBase|ITorchPlugin)\)this', '(GwBundles.Core.GwModule)this', s)
        s = re.sub(r'\[PatchShim\]', '[GwBundles.Core.GwPatchShim]', s)
        lines = s.split('\n')
        for i, l in enumerate(lines):
            if 'foreach' in l and 'MyEntities.GetEntities()' in l and 'OfType' not in l:
                nxt = '\n'.join(lines[i+1:i+4])
                if re.search(r'as MyCubeGrid', nxt) and not re.search(r'\bis My(?!CubeGrid)', nxt):
                    lines[i] = re.sub(r'MyEntities\.GetEntities\(\)(\.ToList\(\))?', S + '.Grids', l)
        s = '\n'.join(lines)
        s = re.sub(r'MyEntities\.GetEntities\(\)\.OfType<MyCubeGrid>\(\)', S + '.Grids', s)
        s = re.sub(r'MyEntities\.GetEntities\(\)\.OfType<MyPlanet>\(\)', S + '.Planets', s)
        s = re.sub(r'MyEntities\.GetEntities\(\)', S + '.Entities', s)
        s = re.sub(r'MySession\.Static\.Players\.GetOnlinePlayers\(\)', S + '.OnlinePlayers', s)
        s = re.sub(r'MyAPIGateway\.Players\.GetPlayers\(', S + '.GetPlayers(', s)
        if s != o:
            open(p, 'w', encoding='utf-8').write(s)
            report.append(os.path.relpath(p, root) + ': ' + ', '.join(k for k in ['GwModule','Grids','Planets','Entities','OnlinePlayers','GetPlayers'] if (k in s and k not in o) or (k=='GwModule' and 'GwModule' in s and 'GwModule' not in o)))
print('\n'.join(report))
