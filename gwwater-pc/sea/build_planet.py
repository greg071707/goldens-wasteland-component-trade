# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Puts the round sea into the newest planet mod zip and writes the new upload zip.

usage: python -I build_planet.py <newest planet zip> <sea folder> <out zip> [new version]

<sea folder> holds the three models of the sea in Models/GW (make_round_sea.py) and their pictures in Textures/GW/Water
(paint_round_sea.py). Only the sea changes: its models, its pictures, its layers in the planet definition, and the haze under
water (make_haze.py, written here because it depends on the air of the planet); the old foam and the pictures of the old
looks go. COPYRIGHT.txt goes to the root, the same one as in the Ballast Tank mod. With a version, the two places that name
the planet's version get it too. Every other file is copied as it is, and the result is checked against the input.
Stops when the zip is not the planet the sea was made for: its heights and its ground decide where the sea has holes over the
dry pits and how the shallows look.
"""
import hashlib
import os
import re
import sys
import zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import make_haze      # noqa: E402
import set_round_sea  # noqa: E402

SBC = 'Data/GW_PlanetGeneratorDefinitions.sbc'
MOD = 'metadata.mod'
HEIGHTS = 'Data/PlanetDataFiles/GWWastelandS4/'
OWNER = 'COPYRIGHT.txt'
HAZE = 'Data/GW_WaterHaze.sbc'
NEW = ['Models/GW/%s.mwm' % m for m, _ in set_round_sea.SHEETS] + ['Textures/GW/Water/%s_%s.dds' % (t, k) for _, t in set_round_sea.SHEETS for k in ('cm', 'alphamask')]


def old(name):
    """Sea files of earlier versions that nothing uses any more."""
    return name == 'Models/GW/GW_SeaFoam.mwm' or name.startswith('Textures/GW/Water/GW_Sea')


def main():
    src, sea, out = sys.argv[1:4]
    z = zipfile.ZipFile(src)
    names = {i.filename.replace('\\', '/'): i for i in z.infolist() if not i.is_dir()}
    if SBC not in names:
        sys.exit('no %s at the root of this zip' % SBC)
    scripts = [n for n in names if n.lower().endswith(('.cs', '.dll'))]
    if scripts:
        sys.exit('this is the PC version with scripts, not the Xbox one: ' + ', '.join(scripts))
    for face in ('front', 'back', 'left', 'right', 'up', 'down'):
        for kind in ('', '_mat'):
            with open(os.path.join(HERE, '..', 'planetdata', HEIGHTS + face + kind + '.png'), 'rb') as f:
                if hashlib.sha256(f.read()).digest() != hashlib.sha256(z.read(names[HEIGHTS + face + kind + '.png'])).digest():
                    sys.exit('%s%s.png changed: run make_round_sea.py and paint_round_sea.py again with the new maps first' % (face, kind))

    new = {}
    for n in NEW:
        with open(os.path.join(sea, n), 'rb') as f:
            new[n] = f.read()
    owner = os.path.join(HERE, '..', '..', 'gwballast', 'mod', OWNER)
    if not os.path.exists(owner):
        sys.exit('gwballast/mod/%s is missing' % OWNER)
    with open(owner, 'rb') as f:
        new[OWNER] = f.read()
    text = z.read(names[SBC]).decode('utf-8-sig')
    new[SBC] = set_round_sea.put(text).encode()
    if len(sys.argv) > 4:
        new[MOD] = z.read(names[MOD])
        for n, where in ((MOD, rb'(<ModVersion>)[^<]*'), (SBC, rb'(<DisplayName>GW Wasteland S4 v)[^<]*')):
            new[n], times = re.subn(where, lambda m: m[1] + sys.argv[4].encode(), new[n])
            if times != 1:
                sys.exit('%s names the version %d times' % (n, times))
    new[HAZE] = make_haze.text(new[SBC].decode())[0].encode()
    kept = [n for n in names if n not in new and not old(n)]
    left = b'\n'.join(z.read(names[n]) for n in kept if n.lower().endswith('.sbc')) + new[SBC]
    for n in names:
        if old(n) and n not in new and os.path.basename(n).rsplit('.', 1)[0].replace('_cm', '').replace('_alphamask', '').encode() + b'.' in left:
            sys.exit('something still uses ' + n)
    with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as o:
        for n in kept:
            o.writestr(n, z.read(names[n]))
        for n, b in new.items():
            o.writestr(n, b)

    r = zipfile.ZipFile(out)
    if r.testzip():
        sys.exit('the new zip is damaged')
    crc = {i.filename: i.CRC for i in r.infolist()}
    bad = [n for n in kept if crc.get(n) != names[n].CRC]
    if bad or len(crc) != len(kept) + len(new):
        sys.exit('files changed that should not: %s' % bad)
    gone = [n for n in names if n not in crc]
    print('%s: %d files kept as they were, %d new or changed, %d old ones out (%s), %.0f MB' % (
        out, len(kept), len(new), len(gone), ', '.join(gone), os.path.getsize(out) / 1e6))


if __name__ == '__main__':
    main()
