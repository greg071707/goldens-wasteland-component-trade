# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Paints the pictures of the round sea and writes its game textures.

usage: python paint_round_sea.py <planetdata folder> <mod folder> [tones|waves|coast ...]
  Textures/GW/Water/GW_Sea_cm.dds         the tones of the whole planet, from the real depth of its map
  Textures/GW/Water/GW_SeaWaves_cm.dds    running waves over deep water; beside them the same ones calmer
  Textures/GW/Water/GW_SeaCoast_cm.dds    the waves in sixteen steps from sand to deep water
  ..._alphamask.dds                       where a sheet can be seen: the waves end where they would be too small to see

sea_layout.py tells how the sheets work together. The game draws this sea as a cloud: a picture, lit by the sun, without shine
or mirroring. So the pictures themselves have the colours of a real sea: a windward face mirrors the sky, the lee stays dark,
light shines through the crests, and the deep gives almost nothing back.

Earlier the sea had a net of thin bright lines, which looked like the bottom of a clear pool. Real waves run with the wind.

The game multiplies the pictures with BRIGHT (set_round_sea.py), so they can be stored brighter and dark water gets finer steps.
"""
import os
import sys
import time
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(1, os.path.join(HERE, '..', 'waves'))
import bc7             # noqa: E402
import sea_layout as L  # noqa: E402

TILE = 589.0                         # metres, one cell
RES = 2048                           # px, one tile of waves
BRIGHT = 0.25
VANISH = 16.0                        # the waves are gone where a pixel is wider than this, in metres
WIND = 0.6                           # where the waves run, in radians from the right side of a tile
# waves of this length in metres, and how steep they are
OCTAVES = ((64, .055), (40, .085), (24, .085), (14, .07), (8, .055), (4.5, .042), (2.4, .030), (1.3, .016))
RIPPLES = ((3.4, .8), (2.0, 1), (1.25, .9), (.8, .5))      # small ripples from the wind: length in metres, how much of each
# how much of the drawing is left in each smaller size, from 2048 px down
KEEP = (1, 1, 1, .95, .8, .6, .4, .2)
CALM = 0.35                          # beside the lines where the waves turn
COAST = np.linspace(.92, .40, L.STEPS)   # how strong the waves are in each step, from deep water to the beach


def srgb(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.maximum(x, 1e-9) ** (1 / 2.4) - 0.055)


def lin(c):
    c = np.asarray(c, float) / 255
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def windy(res, seed):
    """Heights in metres of a windy sea that repeats with the tile, crests gathered as in real waves, and how much the water is
    pressed together (small = a crest about to break)."""
    f = np.fft.fftfreq(res, 1 / res) / TILE
    kz, kx = np.meshgrid(f, f, indexing='ij')
    k = np.maximum(np.hypot(kx, kz), 1e-9)
    rng = np.random.default_rng(seed)
    along = (kx * np.cos(WIND) + kz * np.sin(WIND)) / k
    q = 0
    for metres, steep in OCTAVES:
        a = np.fft.fft2(rng.normal(size=(res, res))) * np.exp(-(np.log(k * metres) / .30) ** 2)
        a = a * (.05 + np.abs(along) ** (5 if metres > 20 else 3 if metres > 6 else 1.6))
        a[0, 0] = 0
        q = q + a * steep / (np.sqrt((np.abs(a * 2 * np.pi * k) ** 2).sum()) / res ** 2)

    def back(a):
        return np.fft.ifft2(a).real
    much = 1.15
    h, dx, dz = back(q), back(q * 1j * kx / k), back(q * 1j * kz / k)
    jx, jz, jxz = (back(-q * 2 * np.pi * a * b / k) for a, b in ((kx, kx), (kz, kz), (kx, kz)))
    press = (1 + much * jx) * (1 + much * jz) - (much * jxz) ** 2
    j, i = np.meshgrid(np.arange(res), np.arange(res), indexing='ij')
    u, v, w = i.astype(float), j.astype(float), much * res / TILE
    for _ in range(8):
        u, v = (i - w * map_coordinates(dx, [v, u], order=1, mode='grid-wrap'), j - w * map_coordinates(dz, [v, u], order=1, mode='grid-wrap'))
    return map_coordinates(h, [v, u], order=1, mode='grid-wrap'), map_coordinates(press, [v, u], order=1, mode='grid-wrap')


def ripples(res, seed):
    """Small ripples on the big waves, seen from the wind's side: 1 = the usual steepness. Gusts make them rougher in patches."""
    f = np.fft.fftfreq(res, 1 / res) / TILE
    kz, kx = np.meshgrid(f, f, indexing='ij')
    k = np.maximum(np.hypot(kx, kz), 1e-9)
    rng = np.random.default_rng(seed)
    along = (kx * np.cos(WIND) + kz * np.sin(WIND)) / k
    q = 0
    for metres, much in RIPPLES:
        a = np.fft.fft2(rng.normal(size=(res, res))) * np.exp(-(np.log(k * metres) / .30) ** 2) * (.12 + np.abs(along) ** 1.5)
        q = q + a * 1j * along * k * much / (np.sqrt((np.abs(a * k) ** 2).sum()) / res ** 2)
    a = np.fft.ifft2(q).real
    gust = np.fft.ifft2(np.fft.fft2(rng.normal(size=(res, res))) * np.exp(-(k * 55) ** 2)).real
    return a / a.std() * np.clip(1 + .45 * gust / gust.std(), .3, 2)


def relief(res=RES, seed=3):
    """The drawing of the waves as a factor for every pixel, 1 on average, for the colour of deep water."""
    h, press = windy(res, seed)
    step = TILE / res
    gx, gz = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2 / step, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2 / step
    face = -(gx * np.cos(WIND) + gz * np.sin(WIND))
    face, high = face / face.std(), h / h.std()
    b = np.exp(.84 * np.tanh(face / 2) + .10 * np.clip(high, -2, 2) - .30 * np.tanh(ripples(res, seed + 1) / 1.6))
    b /= b.mean()
    c = L.DEEP * b[..., None] + np.array((.0007, .0012, .0016)) * np.maximum(b - 1, 0)[..., None]
    c = c + np.array((.0022, .0082, .0086)) * smooth(.8, 2.6, high)[..., None]
    foam = smooth(.42, .22, press)[..., None] * .8
    c = c * (1 - foam) + np.array((.20, .24, .27)) * foam
    return c / c.mean((0, 1))


def halves(a):
    out = [a]
    while min(out[-1].shape[:2]) > 1:
        a = out[-1]
        out.append((a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4)
    return out


def weaker(r, much):
    """The same drawing with less contrast, still 1 on average."""
    r = np.exp(np.log(np.maximum(r, .05)) * much)
    return r / r.mean((0, 1))


def sheet_of(tiles, across):
    """Joins tiles (each one a list of its sizes) to one picture and gives all its sizes, down to one pixel."""
    out = []
    for k in range(min(len(t) for t in tiles)):
        rows = [np.concatenate([t[k] for t in tiles[r:r + across]], 1) for r in range(0, len(tiles), across)]
        out.append(np.concatenate(rows, 0))
    while max(out[-1].shape[:2]) > 1:
        a = out[-1]
        if a.shape[0] > 1:
            a = (a[::2] + a[1::2]) / 2
        if a.shape[1] > 1:
            a = (a[:, ::2] + a[:, 1::2]) / 2
        out.append(a)
    return out


def side_tones(args):
    """One side of the cube in the picture of the tones, with a rim that runs on over the edges."""
    folder, side = args
    planet = L.Planet(folder)
    pad = 5
    i = (np.arange(-pad * L.TONE_X, (L.CELLS + pad) * L.TONE_X) + .5) / L.TONE_X
    j = (np.arange(-pad * L.TONE_Y, (L.CELLS + pad) * L.TONE_Y) + .5) / L.TONE_Y
    i, j = np.meshgrid(i, j)
    depth, c = L.water(planet, side, i, j, L.smooth_ground(planet, side))
    # further inland than the picture's own softness reaches, the land takes the colours of the water before it, or far shores
    # would get a pale rim of sand
    sea = (depth > 0).astype(np.float32)
    far, left = np.zeros_like(c), np.ones(sea.shape)
    for wide in (4, 12, 40):
        w = gaussian_filter(sea, wide) + 1e-6
        s = np.stack([gaussian_filter(c[..., q] * sea, wide) / w for q in range(3)], -1)
        m = np.clip(w * 8, 0, 1) * left
        far += s * m[..., None]
        left = left - m
    far += L.DEEP * left[..., None]
    m = smooth(-2, -5, depth)[..., None]
    c = c * (1 - m) + far * m
    # wide patches of rougher and calmer water, so the far sea is not one even colour
    p = L.directions(side, i, j)
    v = np.zeros(depth.shape)
    rng = np.random.default_rng(11)
    for metres, much in ((9000, .5), (4200, .35), (1900, .25)):
        n = int(2 * L.R / metres) + 6
        v += much * map_coordinates(rng.normal(size=(n, n, n)), [(p[..., q] * L.R / metres + n / 2) for q in range(3)], order=3, mode='wrap')
    c = c * np.exp(.055 * np.clip(v / .45, -2, 2) * smooth(3, 12, depth))[..., None]
    return side, c


def tones(folder, pool):
    out = np.tile(L.DEEP, (L.TONES, L.TONES, 1))
    for side, c in pool.map(side_tones, [(folder, s) for s in range(6)]):
        x, y = L.tone_corner(side)
        x, y = x - 5 * L.TONE_X, y - 5 * L.TONE_Y
        out[y:y + c.shape[0], x:x + c.shape[1]] = c
    return halves(out)


def pixels(levels, seed=5):
    """Light to stored bytes. A little noise hides the steps between two shades of dark water."""
    rng, out = np.random.default_rng(seed), []
    for a in levels:
        b = srgb(a / BRIGHT) * 255
        out.append(np.concatenate([np.clip(np.rint(b + rng.uniform(-.5, .5, b.shape[:2] + (1,))), 0, 255), np.zeros(b.shape[:2] + (1,))], -1).astype(np.uint8))
    return out


def write(path, levels, colour, pool):
    data = bc7.dds(levels, colour, pool)
    for i, want in enumerate(levels):            # every size must have the right colour: a dark small size once turned the sea black
        if min(want.shape[:2]) >= 4 and max(want.shape[:2]) <= 1024:
            got, wish = (lin(q[..., :3].reshape(-1, 3)).mean(0) for q in (bc7.read(data, i), want))
            assert np.abs(got - wish).max() < 0.02 * wish.max() + 1e-6, (path, i, got, wish)
    with open(path, 'wb') as f:
        f.write(data)
    print('%s: %d x %d, %d sizes, %.1f MB' % (os.path.basename(path), levels[0].shape[1], levels[0].shape[0], len(levels), len(data) / 2 ** 20), flush=True)


def mask(width, height, metres):
    """White while the pixels are finer than VANISH, then black: metres = how wide a pixel of the first size is."""
    out = []
    while True:
        out.append(np.full((height, width, 4), 255 if metres < VANISH else 0, np.uint8))
        if width == height == 1:
            return out
        width, height, metres = max(1, width // 2), max(1, height // 2), metres * 2


def main():
    folder, out = sys.argv[1], os.path.join(sys.argv[2], 'Textures', 'GW', 'Water')
    want = sys.argv[3:] or ['tones', 'waves', 'coast']
    os.makedirs(out, exist_ok=True)
    start = time.time()
    with ProcessPoolExecutor(4) as pool:
        if 'tones' in want:
            write(os.path.join(out, 'GW_Sea_cm.dds'), pixels(tones(folder, pool)), True, pool)
            write(os.path.join(out, 'GW_Sea_alphamask.dds'), mask(64, 64, 0), False, pool)
        if 'waves' in want or 'coast' in want:
            r = relief()
            size = [weaker(a, k) for a, k in zip(halves(r), KEEP + (0,) * 9)]
        if 'waves' in want:
            tiles = [[L.DEEP * a for a in size], [L.DEEP * weaker(a, CALM) for a in size]]
            write(os.path.join(out, 'GW_SeaWaves_cm.dds'), pixels(sheet_of(tiles, L.WAVES[0])), True, pool)
            write(os.path.join(out, 'GW_SeaWaves_alphamask.dds'), mask(1024, 512, TILE / 1024), False, pool)
        if 'coast' in want:
            edges = L.LIMITS + [1.0]
            tiles = []
            for e in range(L.STEPS):                                  # 0 = at the beach
                k = L.STEPS - 1 - e
                c = L.colour(np.array(L.depth_of((edges[k] + edges[k + 1]) / 2)))
                # a tile is half as high as the waves' own: the waves are drawn at half the size along that way
                tiles.append([c * weaker((a[::2] + a[1::2]) / 2, COAST[k]) for a in size if a.shape[0] > 1])
            write(os.path.join(out, 'GW_SeaCoast_cm.dds'), pixels(sheet_of([tiles[e] for e in L.ROWS], 1)), True, pool)
            write(os.path.join(out, 'GW_SeaCoast_alphamask.dds'), mask(256, 256 * L.STEPS, TILE / 512), False, pool)
    print('%.0f s' % (time.time() - start))


if __name__ == '__main__':
    main()
