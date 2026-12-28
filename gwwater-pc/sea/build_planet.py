# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Puts the sea into the newest planet mod zip and writes the new upload zip.

usage: python -I build_planet.py <newest planet zip> <sea folder from make_sea.py> <tropical|storm|wasteland> <out zip>

Only the sea changes: its two models, the look's four textures and the sea's layers in the planet definition. Every
other file is copied as it is, and the result is checked against the input. Stops when the zip is not the planet the
sea was made for (its heights decide where the sea has holes over the dry pits).
"""
import hashlib
import os
import subprocess
import sys
import tempfile
import zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
SBC = 'Data/GW_PlanetGeneratorDefinitions.sbc'
OLD_TEXTURES = ('Textures/GW/Water/GW_SeaSurface_cm.dds', 'Textures/GW/Water/GW_SeaSurface_alphamask.dds')
HEIGHTS = 'Data/PlanetDataFiles/GWWastelandS4/'


def main():
    src, sea, look, out = sys.argv[1:5]
    z = zipfile.ZipFile(src)
    names = {i.filename.replace('\\', '/'): i for i in z.infolist() if not i.is_dir()}
    if SBC not in names:
        sys.exit('no %s at the root of this zip' % SBC)
    scripts = [n for n in names if n.lower().endswith(('.cs', '.dll'))]
    if scripts:
        sys.exit('this is the PC version with scripts, not the Xbox one: ' + ', '.join(scripts))
    for face in ('front', 'back', 'left', 'right', 'up', 'down'):
        with open(os.path.join(HERE, '..', 'planetdata', HEIGHTS + face + '.png'), 'rb') as f:
            if hashlib.sha256(f.read()).digest() != hashlib.sha256(z.read(names[HEIGHTS + face + '.png'])).digest():
                sys.exit('the heights of %s.png changed: run find_dry_cuts.py and make_sea.py again first' % face)

    new = {}
    for m in ('GW_SeaSphere', 'GW_SeaFoam'):
        new['Models/GW/%s.mwm' % m] = os.path.join(sea, 'Models/GW', m + '.mwm')
    for t in ('', 'Foam'):
        for kind in ('cm', 'alphamask'):
            n = 'Textures/GW/Water/GW_Sea_%s%s_%s.dds' % (look, t, kind)
            new[n] = os.path.join(sea, n)
    with tempfile.TemporaryDirectory() as tmp:
        sbc = os.path.join(tmp, 'planet.sbc')
        with open(sbc, 'wb') as f:
            f.write(z.read(names[SBC]))
        subprocess.run([sys.executable, '-I', os.path.join(HERE, 'set_sea_look.py'), sbc, look], check=True)
        new[SBC] = sbc
        drop = set(new) | set(OLD_TEXTURES)
        with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as o:
            for n, i in names.items():
                if n not in drop:
                    o.writestr(n, z.read(i))
            for n, path in new.items():
                o.write(path, n)

    r = zipfile.ZipFile(out)
    if r.testzip():
        sys.exit('the new zip is damaged')
    crc = {i.filename: i.CRC for i in r.infolist()}
    kept = [n for n in names if n not in drop]
    bad = [n for n in kept if crc.get(n) != names[n].CRC]
    if bad or len(crc) != len(kept) + len(new):
        sys.exit('files changed that should not: %s' % bad)
    print('%s: %d files kept as they were, %d sea files new, %.0f MB' % (out, len(kept), len(new), os.path.getsize(out) / 1e6))


if __name__ == '__main__':
    main()
