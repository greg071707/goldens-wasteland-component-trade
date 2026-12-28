# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the GW Ballast Tank mod's art and the mod.io upload zip.

usage: python -I make_ballast_mod.py <gwballast folder> <out folder> <version>

Writes into <gwballast>/mod: Textures/GUI/Icons/GW_BallastTank.dds (block icon), thumb.jpg, metadata.mod.
Writes into <out>: GW-Ballast-Tank-<version>-modio-upload.zip (mod files at the zip root),
GW-Ballast-Tank-logo.png (mod.io logo, 16:9) and GW-Ballast-Tank-icon-preview.png.
"""
import io
import os
import struct
import sys
import zipfile

from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
FONT_REG = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'


def write_dds(img, path):
    """DXT5 with a full mip chain (Pillow writes one level; collect each level and patch the header)."""
    levels = []
    im = img
    while True:
        buf = io.BytesIO()
        im.save(buf, 'DDS', pixel_format='DXT5')
        levels.append(buf.getvalue()[128:])
        if min(im.size) < 4:
            break
        im = im.resize((max(1, im.size[0] // 2), max(1, im.size[1] // 2)), Image.LANCZOS)
    first = io.BytesIO()
    img.save(first, 'DDS', pixel_format='DXT5')
    hdr = bytearray(first.getvalue()[:128])
    struct.pack_into('<I', hdr, 8, struct.unpack_from('<I', hdr, 8)[0] | 0x20000)       # DDSD_MIPMAPCOUNT
    struct.pack_into('<I', hdr, 28, len(levels))
    struct.pack_into('<I', hdr, 108, struct.unpack_from('<I', hdr, 108)[0] | 0x8 | 0x400000)  # COMPLEX|MIPMAP
    with open(path, 'wb') as f:
        f.write(hdr)
        for lv in levels:
            f.write(lv)
    return len(levels)


def tank_art(size):
    """A steel ballast tank, half full of sea water, with up/down arrows. RGBA, transparent background."""
    s = size / 256.0
    img = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # tank body: a rounded capsule
    x0, y0, x1, y1 = 40 * s, 34 * s, 216 * s, 222 * s
    r = 58 * s
    d.rounded_rectangle([x0 + 6 * s, y0 + 8 * s, x1 + 6 * s, y1 + 8 * s], r, fill=(0, 0, 0, 110))          # shadow
    d.rounded_rectangle([x0, y0, x1, y1], r, fill=(70, 78, 86, 255), outline=(25, 28, 32, 255), width=int(6 * s))
    # water inside (lower half) with a wave line
    water = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    wd = ImageDraw.Draw(water)
    import math
    pts = []
    level = 128 * s
    for i in range(0, 101):
        x = x0 + (x1 - x0) * i / 100.0
        pts.append((x, level + 7 * s * math.sin(i / 100.0 * 2 * math.pi * 2)))
    pts += [(x1, y1), (x0, y1)]
    wd.polygon(pts, fill=(28, 120, 190, 255))
    mask = Image.new('L', (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle([x0 + 6 * s, y0 + 6 * s, x1 - 6 * s, y1 - 6 * s], r - 6 * s, fill=255)
    img.paste(water, (0, 0), Image.composite(water, Image.new('RGBA', (size, size)), mask).split()[3])
    d = ImageDraw.Draw(img)
    # highlight on the steel
    d.rounded_rectangle([x0 + 16 * s, y0 + 14 * s, x0 + 34 * s, y0 + 86 * s], 9 * s, fill=(160, 170, 180, 150))
    # bands
    for yy in (78, 178):
        d.line([(x0 + 4 * s, yy * s), (x1 - 4 * s, yy * s)], fill=(30, 34, 38, 255), width=int(5 * s))
    # arrows: up (white) and down (amber)
    cx = 128 * s
    d.polygon([(cx - 70 * s, 70 * s), (cx - 46 * s, 40 * s), (cx - 22 * s, 70 * s)], fill=(240, 244, 248, 255), outline=(20, 20, 20, 255))
    d.rectangle([cx - 54 * s, 70 * s, cx - 38 * s, 104 * s], fill=(240, 244, 248, 255), outline=(20, 20, 20, 255))
    d.polygon([(cx + 22 * s, 176 * s), (cx + 46 * s, 206 * s), (cx + 70 * s, 176 * s)], fill=(255, 176, 40, 255), outline=(20, 20, 20, 255))
    d.rectangle([cx + 38 * s, 142 * s, cx + 54 * s, 176 * s], fill=(255, 176, 40, 255), outline=(20, 20, 20, 255))
    return img


def text(d, xy, s, size, fill, bold=True, anchor='la', max_width=None):
    font = ImageFont.truetype(FONT if bold else FONT_REG, size)
    while max_width and size > 8 and d.textlength(s, font=font) > max_width:
        size -= 1
        font = ImageFont.truetype(FONT if bold else FONT_REG, size)
    d.text(xy, s, font=font, fill=fill, anchor=anchor)


def logo(w, h):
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
    art = tank_art(int(h * 0.78))
    img.paste(art, (int(w * 0.05), int(h * 0.11)), art)
    d = ImageDraw.Draw(img)
    tx = int(w * 0.46)
    room = int(w * 0.96) - tx
    text(d, (tx, int(h * 0.16)), 'BALLAST TANK', int(h * 0.12), (245, 248, 250), max_width=room)
    text(d, (tx, int(h * 0.31)), 'Submarines, ship propellers and real waves', int(h * 0.055), (190, 225, 245), bold=False, max_width=room)
    lines = ['Tanks: 100 floats, 150 holds depth', '200 dives, 0 comes up fast', '17 ship propellers in 5 sizes', 'Waves that rock boats']
    for i, s in enumerate(lines):
        text(d, (tx, int(h * (0.44 + 0.075 * i))), s, int(h * 0.05), (230, 236, 240), bold=False, max_width=room)
    d.rounded_rectangle([tx - 10, int(h * 0.76), int(w * 0.97), int(h * 0.90)], 12, fill=(150, 30, 30))
    text(d, (tx + 8, int(h * 0.83)), 'Needs GwWater 1.6 (server plugin)', int(h * 0.05), (255, 255, 255), anchor='lm', max_width=room - 20)
    text(d, (int(w * 0.98), int(h * 0.965)), "Golden's Wasteland", int(h * 0.035), (170, 200, 220), bold=False, anchor='rs')
    return img


def main():
    root, out, version = sys.argv[1], sys.argv[2], sys.argv[3]
    mod = os.path.join(root, 'mod')
    os.makedirs(out, exist_ok=True)
    icon = tank_art(256)
    icon_path = os.path.join(mod, 'Textures', 'GUI', 'Icons', 'GW_BallastTank.dds')
    os.makedirs(os.path.dirname(icon_path), exist_ok=True)
    print('icon mips', write_dds(icon, icon_path))
    bg = Image.new('RGBA', icon.size, (40, 44, 50, 255))
    Image.alpha_composite(bg, icon).save(os.path.join(out, 'GW-Ballast-Tank-icon-preview.png'))
    lg = logo(1280, 720)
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
