# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the sea files for the planet mod: two models and the DDS textures.

usage: python -I make_sea.py <GW_SeaSphere.mwm in> <painted textures folder> <mod folder out> [report .txt]

Models. The planet draws the sea with GW_SeaSphere.mwm, and GwWater floats ships on exactly its triangles, so every
triangle stays where it is, corner for corner. Only the texture coordinates change: in the old model one picture was
stretched once around the whole planet (377 km), so no wave could ever be seen. Here every quad gets its own four
corners with whole-number texture coordinates, so a tile repeats many times across it and still joins up with its
neighbours. (Coordinates are 16-bit floats: whole numbers this small are exact.)
  GW_SeaSphere.mwm: waves, a tile about 75 to 105 m wide and 100 m long
  GW_SeaFoam.mwm:   foam streaks and colour patches, about 700 to 980 m
Nearer the poles a quad gets narrower, so it gets fewer tiles across. That changes at a few fixed latitudes only.
Over the planet's three dry pits the sea gets holes (dry_cuts.json, made by find_dry_cuts.py): those triangles are
flattened to nothing, or cut in two over land. Everywhere there is real water the triangles are the old ones.

Textures. Textures/GW/Water/GW_Sea_<style>{,Foam}_{cm,alphamask}.dds. The planet file names the style (see README).
The game draws a cloud layer (the sea is one) with
    opacity = alphamask(uv * 2) * Color.W * 0.5 * min(distance / (radius / 12), 1) ^ 3
so with the normal Color.W of 1 the sea is under 1% solid within a kilometre of the player, whatever the picture is.
That is why it could hardly be seen. A large Color.W makes it solid from a few metres away (WAVE_W); the foam layer
gets a smaller one, so it comes in with distance and breaks up the tiling (FOAM_W). The alpha picture repeats twice as
often as the colour, so the foam's colour picture holds its pattern 2 x 2.
"""
import io
import json
import math
import os
import struct
import sys

import numpy as np
from PIL import Image

COLS, ROWS = 64, 32
# tiles across one quad, by the row's latitude (degrees): waves, foam. Tiles down one quad: waves, foam.
BANDS = [(45.1, 56, 3), (62.0, 40, 2), (73.2, 25, 1), (84.5, 14, 1), (90.1, 6, 1)]
DOWN = (60, 3)
WAVE_W, FOAM_W = 1e9, 300          # solid from about 6 m, foam streaks from about 700 m, patches from 1 km
FOAM_ALTITUDE = -0.9999           # a hair above the sea (-1), so it is always drawn on top
STYLES = ('tropical', 'storm', 'wasteland')


class Mwm:
    """The model file: a header of names and offsets, then named sections."""

    def __init__(self, data):
        self.d, self.p = data, 0
        self.head = self.s()
        self.debug = [self.s() for _ in range(self.i())]
        tags = [(self.s(), self.i()) for _ in range(self.i())]
        order = sorted(tags, key=lambda t: t[1])
        ends = [o for _, o in order[1:]] + [len(data)]
        self.names = [n for n, _ in tags]
        self.body = {}
        self.order = [n for n, _ in order]
        for (n, o), e in zip(order, ends):
            self.p = o
            assert self.s() == n
            self.body[n] = data[self.p:e]

    def s(self):
        n = shift = 0
        while True:
            b = self.d[self.p]
            self.p += 1
            n |= (b & 127) << shift
            if not b & 128:
                break
            shift += 7
        r = self.d[self.p:self.p + n]
        self.p += n
        return r.decode()

    def i(self):
        v = struct.unpack_from('<i', self.d, self.p)[0]
        self.p += 4
        return v

    def write(self):
        def st(x):
            b = x.encode()
            assert len(b) < 128
            return bytes([len(b)]) + b
        head = st(self.head) + struct.pack('<i', len(self.debug)) + b''.join(st(x) for x in self.debug)
        size = len(head) + 4 + sum(len(st(n)) + 4 for n in self.names)
        off, out = {}, b''
        for n in self.order:
            off[n] = size + len(out)
            out += st(n) + self.body[n]
        return head + struct.pack('<i', len(self.names)) + b''.join(st(n) + struct.pack('<i', off[n]) for n in self.names) + out


def array(m, name, size):
    n = struct.unpack_from('<i', m.body[name])[0]
    b = m.body[name]
    assert len(b) == 4 + n * size, name
    return [b[4 + k * size:4 + (k + 1) * size] for k in range(n)]


def triangles(m):
    b = m.body['MeshParts']
    assert struct.unpack_from('<i', b)[0] == 1
    n = struct.unpack_from('<i', b, 8)[0]
    return list(struct.unpack_from('<%di' % n, b, 12)), b[12 + 4 * n:]


def add_holes(data, idx, uv, cuts):
    """Applies dry_cuts.json. The number of triangles stays the same: dropped ones become a point."""
    spare = list(cuts['drop'])
    for t in spare:
        idx[3 * t:3 * t + 3] = [idx[3 * t]] * 3
    for c in cuts['cut']:
        t, k = c['triangle'], c['corner']
        tri = [idx[3 * t + (k + j) % 3] for j in range(3)]
        new = []
        for p, w in zip(c['points'], c['weights']):
            near = tri[max(range(3), key=lambda j: w[j])]
            for n in data:
                data[n].append(struct.pack('<4e', *p, 1.0) if n == 'Vertices' else data[n][near])
            uv.append(tuple(sum(w[j] * uv[tri[j]][a] for j in range(3)) for a in (0, 1)))
            new.append(len(uv) - 1)
        if c['keep_corner']:
            idx[3 * t:3 * t + 3] = [tri[0], new[0], new[1]]
        else:
            idx[3 * t:3 * t + 3] = [new[0], tri[1], tri[2]]
            s = spare.pop()
            idx[3 * s:3 * s + 3] = [new[0], tri[2], new[1]]


def retile(src, layer, cuts):
    """The same triangles with new texture coordinates. layer 0 = waves, 1 = foam."""
    m = Mwm(src)
    keep = {'Vertices': 8, 'Normals': 4, 'Binormals': 4, 'Tangents': 4}
    data = {n: array(m, n, s) for n, s in keep.items()}
    uv = [struct.unpack('<2e', x) for x in array(m, 'TexCoords0', 4)]
    idx, rest = triangles(m)
    old_vertices = len(uv)
    add_holes(data, idx, uv, cuts)
    new = {n: [] for n in keep}
    tex, out, seen = [], [], {}
    for t in range(0, len(idx), 3):
        tri = idx[t:t + 3]
        us, vs = [uv[k][0] for k in tri], [uv[k][1] for k in tri]
        col = int(round(min(us) * COLS))
        row = int(round(min(vs) * ROWS))
        if len(set(tri)) == 1:
            col = min(col, COLS - 1)
            row = min(row, ROWS - 1)
        assert 0 <= max(us) * COLS - col <= 1.001 and 0 <= max(vs) * ROWS - row <= 1.001, 'triangle is not in one quad'
        lat = max(abs(90 - 180 * row / ROWS), abs(90 - 180 * (row + 1) / ROWS))
        across = next(b[1 + layer] for b in BANDS if lat <= b[0])
        for k in tri:
            u, v = uv[k][0] * COLS - col, uv[k][1] * ROWS - row
            key = (k, u, v, col, row)
            if key not in seen:
                seen[key] = len(tex)
                for n in keep:
                    new[n].append(data[n][k])
                tex.append(struct.pack('<2e', u * across, v * DOWN[layer]))
            out.append(seen[key])
    nv = len(tex)
    for n in keep:
        m.body[n] = struct.pack('<i', nv) + b''.join(new[n])
    m.body['TexCoords0'] = struct.pack('<i', nv) + b''.join(tex)
    b = m.body['MeshParts']
    m.body['MeshParts'] = b[:12] + struct.pack('<%di' % len(out), *out) + rest
    info = m.body['ModelInfo']
    assert struct.unpack_from('<2i', info) == (len(idx) // 3, old_vertices)
    m.body['ModelInfo'] = struct.pack('<2i', len(idx) // 3, nv) + info[8:]
    return m.write(), old_vertices, nv


def corners(data):
    m = Mwm(data)
    v = array(m, 'Vertices', 8)
    idx, _ = triangles(m)
    return [v[k] for k in idx], idx, m


def check(src, new, cuts):
    """Outside the holes every triangle corner is byte for byte the same; tiles join along every shared edge."""
    a, b = corners(src), corners(new)
    changed = {t for t in range(len(a[0]) // 3) if a[0][3 * t:3 * t + 3] != b[0][3 * t:3 * t + 3]}
    meant = set(cuts['drop']) | {c['triangle'] for c in cuts['cut']}
    assert len(a[0]) == len(b[0]) and changed <= meant, 'a triangle moved'
    m = b[2]
    uv = [struct.unpack('<2e', x) for x in array(m, 'TexCoords0', 4)]
    pos, idx = array(m, 'Vertices', 8), b[1]
    edges, bad, bad_lat = {}, 0, set()
    for t in range(0, len(idx), 3):
        if t // 3 in meant:
            continue
        assert all(x == int(x) and 0 <= x < 2048 for k in idx[t:t + 3] for x in uv[k]), 'texture coordinate not a small whole number'
        for i in range(3):
            p, q = idx[t + i], idx[t + (i + 1) % 3]
            key = tuple(sorted((pos[p], pos[q])))
            if pos[p] == pos[q]:
                continue
            d = tuple(abs(uv[p][c] - uv[q][c]) for c in (0, 1))
            if key in edges and edges[key] != d:
                bad += 1
                y = struct.unpack('<4e', pos[p])[1]
                bad_lat.add(round(math.degrees(math.asin(max(-1, min(1, y)))), 1))
            edges[key] = d
    return bad, sorted(bad_lat)


def light(rgb):
    x = np.asarray(rgb, np.float32) / 255
    return np.where(x <= 0.04045, x / 12.92, ((x + 0.055) / 1.055) ** 2.4)


def smaller(rgb):
    """Half the size. Averages light, not sRGB numbers, so thin white foam keeps its brightness from far away."""
    x = light(rgb)
    x = (x[0::2, 0::2] + x[1::2, 0::2] + x[0::2, 1::2] + x[1::2, 1::2]) / 4
    x = np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)
    return Image.fromarray((np.clip(x, 0, 1) * 255 + 0.5).astype(np.uint8))


# How far each size of the wave texture is eased toward the look's own average colour, a little darker. From the air and at the
# horizon the 90 m wave tile otherwise repeats like wallpaper and the averaged foam turns the sea pale grey.
FAR = {512: 0.05, 256: 0.2, 128: 0.4, 64: 0.65, 32: 0.85, 16: 0.95, 8: 1, 4: 1}


def dds(img, path, fmt, colour, far=False):
    """DXT with a full mip chain (Pillow writes one level at a time).

    img is RGB. colour: a colour texture, whose alpha is "metalness" (none, so 0). The alpha goes in after the
    shrinking: Pillow multiplies the colour by the alpha when it resizes RGBA, so with alpha 0 every smaller level
    turned black, and in the game the sea was black from about 50 m away.
    """
    levels, im, head = [], img, None
    deep = Image.new('RGB', img.size, tuple(int(v * 0.88 + 0.5) for v in np.asarray(img, np.float32).mean((0, 1)))) if far else None
    while True:
        level = im
        if colour:
            level = Image.blend(im, deep.resize(im.size), FAR.get(im.size[0], 0)) if far else im.copy()
            level.putalpha(0)
        buf = io.BytesIO()
        level.save(buf, 'DDS', pixel_format=fmt)
        back = Image.open(io.BytesIO(buf.getvalue())).convert('RGB')
        back = (light(back) if colour else np.asarray(back, np.float32) / 255).mean((0, 1))
        if head is None:
            head, first = bytearray(buf.getvalue()[:128]), back
        assert np.abs(back - first).max() < 0.15 and back.sum() > first.sum() / 3, \
            '%s: the %d px level has another colour: %s, not %s' % (path, im.size[0], back, first)
        levels.append(buf.getvalue()[128:])
        if min(im.size) <= 4:
            break
        im = smaller(im) if colour else im.resize((im.size[0] // 2, im.size[1] // 2), Image.BOX)
    struct.pack_into('<I', head, 8, struct.unpack_from('<I', head, 8)[0] | 0x20000)
    struct.pack_into('<I', head, 28, len(levels))
    struct.pack_into('<I', head, 108, struct.unpack_from('<I', head, 108)[0] | 0x8 | 0x400000)
    with open(path, 'wb') as f:
        f.write(head)
        for lv in levels:
            f.write(lv)


def main():
    src = open(sys.argv[1], 'rb').read()
    paint, out = sys.argv[2], sys.argv[3]
    report = []
    with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'dry_cuts.json')) as f:
        cuts = json.load(f)
    os.makedirs(os.path.join(out, 'Models', 'GW'), exist_ok=True)
    os.makedirs(os.path.join(out, 'Textures', 'GW', 'Water'), exist_ok=True)
    assert Mwm(src).write() == src, 'the model does not survive an unchanged rewrite'
    for layer, name in enumerate(('GW_SeaSphere', 'GW_SeaFoam')):
        new, before, after = retile(src, layer, cuts)
        bad, lats = check(src, new, cuts)
        with open(os.path.join(out, 'Models', 'GW', name + '.mwm'), 'wb') as f:
            f.write(new)
        report.append('%s: triangles unchanged outside the dry pits, %d -> %d vertices, tile joins off on %d edges, only at latitudes %s' % (name, before, after, bad, lats))
    for st in STYLES:
        for kind, tag in (('waves', ''), ('foam', 'Foam')):
            base = os.path.join(paint, '%s_%s' % (st, kind))
            to = os.path.join(out, 'Textures', 'GW', 'Water', 'GW_Sea_%s%s' % (st, tag))
            rgb = Image.open(base + '_rgb.png').convert('RGB')
            if tag:
                one, rgb = rgb, Image.new('RGB', (rgb.size[0] * 2, rgb.size[1] * 2))
                for k in range(4):
                    rgb.paste(one, (one.size[0] * (k % 2), one.size[1] * (k // 2)))
            dds(rgb, to + '_cm.dds', 'DXT5', True, far=not to.endswith('Foam'))
            a = Image.open(base + '_a.png').convert('L') if tag else Image.new('L', (64, 64), 255)
            dds(Image.merge('RGB', (a, a, a)), to + '_alphamask.dds', 'DXT1', False)
            report.append('%s: %d px' % (os.path.basename(to), rgb.size[0]))
    text = '\n'.join(report)
    print(text)
    if len(sys.argv) > 4:
        with open(sys.argv[4], 'w', encoding='utf-8') as f:
            f.write(text + '\n')


if __name__ == '__main__':
    main()
