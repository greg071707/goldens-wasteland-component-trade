# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the GW Ballast Tank mod's art and the mod.io upload zip.

usage: python -I make_ballast_mod.py <gwballast folder> <out folder> <version> <icons>

<icons>: the pictures rendered by models-src/design.py --icons. The block icons come from make_tank_looks.py.
Writes into <gwballast>/mod: thumb.jpg, metadata.mod.
Writes into <out>: GW-Ballast-Tank-<version>-modio-upload.zip (mod files at the zip root) and
GW-Ballast-Tank-logo.png (mod.io logo, 16:9).
"""
import os
import sys
import zipfile

from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
FONT_REG = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'


def text(d, xy, s, size, fill, bold=True, anchor='la', max_width=None):
    font = ImageFont.truetype(FONT if bold else FONT_REG, size)
    while max_width and size > 8 and d.textlength(s, font=font) > max_width:
        size -= 1
        font = ImageFont.truetype(FONT if bold else FONT_REG, size)
    d.text(xy, s, font=font, fill=fill, anchor=anchor)


def logo(w, h, icons):
    """mod.io logo / thumbnail: deep water gradient, the tank, title and the server-plugin note."""
    img = Image.new('RGB', (w, h))
    px = img.load()
    for y in range(h):
        t = y / float(h - 1)
        c = (int(8 + 10 * (1 - t)), int(40 + 60 * (1 - t)), int(70 + 90 * (1 - t)))
        for x in range(w):
            px[x, y] = c
    d = ImageDraw.Draw(img)
    # light rays
    rays = Image.new('L', (w, h), 0)
    rd = ImageDraw.Draw(rays)
    for i, x in enumerate(range(int(w * 0.05), w, int(w * 0.16))):
        rd.polygon([(x, 0), (x + w * 0.05, 0), (x - w * 0.10 + w * 0.02 * i, h), (x - w * 0.18 + w * 0.02 * i, h)], fill=26)
    rays = rays.filter(ImageFilter.GaussianBlur(w / 80))
    img = Image.composite(Image.new('RGB', (w, h), (160, 210, 240)), img, rays)
    for name, cx, cy, size in (('GW_BallastTank_SU_L3', 0.23, 0.29, 0.52), ('GW_BallastTank_DE_L3', 0.12, 0.70, 0.47), ('GW_BallastTank_NL_L3', 0.33, 0.70, 0.47)):
        art = Image.open(os.path.join(icons, name.replace('BallastTank', 'Ballast') + '.png')).convert('RGBA').resize((int(h * size),) * 2, Image.LANCZOS)
        img.paste(art, (int(w * cx - art.width / 2), int(h * cy - art.height / 2)), art)
    d = ImageDraw.Draw(img)
    tx = int(w * 0.46)
    room = int(w * 0.96) - tx
    text(d, (tx, int(h * 0.16)), 'BALLAST TANK', int(h * 0.12), (245, 248, 250), max_width=room)
    text(d, (tx, int(h * 0.31)), 'Submarines, ship propellers and real waves', int(h * 0.055), (190, 225, 245), bold=False, max_width=room)
    lines = ['Tanks in the style of 6 countries', 'Slider: 0 up, 100 float, 200 dive', '17 ship propellers in 5 sizes', 'Waves that rock boats']
    for i, s in enumerate(lines):
        text(d, (tx, int(h * (0.44 + 0.075 * i))), s, int(h * 0.05), (230, 236, 240), bold=False, max_width=room)
    d.rounded_rectangle([tx - 10, int(h * 0.76), int(w * 0.97), int(h * 0.90)], 12, fill=(150, 30, 30))
    text(d, (tx + 8, int(h * 0.83)), 'Needs GwWater 1.7.1 (server plugin)', int(h * 0.05), (255, 255, 255), anchor='lm', max_width=room - 20)
    text(d, (int(w * 0.98), int(h * 0.965)), "Golden's Wasteland", int(h * 0.035), (170, 200, 220), bold=False, anchor='rs')
    return img


def main():
    root, out, version = sys.argv[1], sys.argv[2], sys.argv[3]
    mod = os.path.join(root, 'mod')
    os.makedirs(out, exist_ok=True)
    lg = logo(1280, 720, sys.argv[4])
    lg.save(os.path.join(out, 'GW-Ballast-Tank-logo.png'))
    lg.resize((640, 360), Image.LANCZOS).save(os.path.join(mod, 'thumb.jpg'), quality=90)
    with open(os.path.join(mod, 'metadata.mod'), 'w', encoding='utf-8') as f:
        f.write('<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
                'xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>%s</ModVersion>\n</ModMetadata>\n' % version)
    waves = os.path.join(mod, 'Data', 'GW_Waves.sbc')
    if os.path.exists(waves) and not os.path.exists(os.path.join(mod, 'Textures', 'GW', 'Waves', 'GW_Wave_Normal_cm.dds')):
        sys.exit('the pictures of the waves are missing: run gwwater-pc/waves/build.py %s storm 2048 first' % mod)
    if not os.path.exists(os.path.join(mod, 'COPYRIGHT.txt')):
        sys.exit('COPYRIGHT.txt is missing at the root of the mod')
    zpath = os.path.join(out, 'GW-Ballast-Tank-%s-modio-upload.zip' % version)
    with zipfile.ZipFile(zpath, 'w', zipfile.ZIP_DEFLATED) as z:
        for dirpath, _, files in os.walk(mod):
            for fn in sorted(files):
                full = os.path.join(dirpath, fn)
                z.write(full, os.path.relpath(full, mod).replace(os.sep, '/'))
    with zipfile.ZipFile(zpath) as z:
        kinds = {}
        for i in z.infolist():
            k = '/'.join(i.filename.split('/')[:-1]) + ' ' + i.filename.rsplit('.', 1)[-1]
            n, raw, packed = kinds.get(k, (0, 0, 0))
            kinds[k] = (n + 1, raw + i.file_size, packed + i.compress_size)
        for k in sorted(kinds):
            print('  %-32s %4d files %7.1f MB, packed %6.1f MB' % ((k,) + (kinds[k][0], kinds[k][1] / 1048576, kinds[k][2] / 1048576)))
    print('wrote', zpath, '%.1f MB' % (os.path.getsize(zpath) / 1048576))


if __name__ == '__main__':
    main()
