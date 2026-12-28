# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Paints the picture of the round sea and writes its two game textures.

usage: python paint_round_sea.py <mod folder> [style: storm (live)|ocean|lagoon] [size, default 2048]
  Textures/GW/Water/GW_Sea_cm.dds, GW_Sea_alphamask.dds

The game draws this sea as a cloud: a picture, lit by the sun, without shine or mirroring. So the picture itself has to
have the colour that the real waves (gwwater-pc/waves) have from far away: TARGET, measured in the preview. Then the edge of
the waves, 12 km out, can't be seen.

One tile is one cell of make_round_sea.py, about 590 m. It looks the same after a quarter turn, so it fits together
across the edges of the cube, and it has no big shapes that the eye could find again in the next tile. The smaller sizes
fade to one even colour, because hundreds of tiles up to the horizon would otherwise make stripes.
"""
import os
import sys

import numpy as np
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'waves'))
import bc7           # noqa: E402
import paint as W    # noqa: E402

TILE = 589.0
# light that reaches the eye from the far waves by day, divided by 15 (what the game multiplies a cloud with)
TARGET = {'ocean': (0.068, 0.135, 0.204), 'storm': (0.076, 0.114, 0.168), 'lagoon': (0.078, 0.232, 0.322)}
# how much of the drawing is left in each smaller size
KEEP = {2048: 1, 1024: 1, 512: 0.9, 256: 0.7, 128: 0.4, 64: 0.2, 32: 0.08}


def turned(a):
    """The sum of a picture and its three quarter turns: looks the same after a quarter turn."""
    return a + np.rot90(a) + np.rot90(a, 2) + np.rot90(a, 3)


def ripples(res, metres, seed, wide=0.42):
    """Smooth random waves of about this length that repeat with the tile, unit spread, as a spectrum."""
    f = np.fft.fftfreq(res, 1.0 / res) / TILE
    k = np.hypot(*np.meshgrid(f, f)) * metres
    q = np.fft.fft2(np.random.default_rng(seed).normal(size=(res, res)))
    q = q * np.exp(-((np.log(np.maximum(k, 1e-6))) / wide) ** 2)
    q = np.fft.fft2(turned(np.fft.ifft2(q).real))
    return q / np.fft.ifft2(q).real.std()


def sharp(q, res, much):
    """Pushes the water together under the crests, as real waves do: narrow bright crests, wide dark troughs."""
    f = np.fft.fftfreq(res, 1.0 / res)
    kz, kx = np.meshgrid(f, f, indexing='ij')
    k = np.maximum(np.hypot(kx, kz), 1e-9)
    h, dx, dz = (np.fft.ifft2(q * w).real for w in (1, 1j * kx / k, 1j * kz / k))
    j, i = np.meshgrid(np.arange(res), np.arange(res), indexing='ij')
    m = much * res / TILE
    u, v = i.astype(float), j.astype(float)
    for _ in range(5):
        u, v = i - m * map_coordinates(dx, [v, u], order=1, mode='grid-wrap'), j - m * map_coordinates(dz, [v, u], order=1, mode='grid-wrap')
    return map_coordinates(h, [v, u], order=1, mode='grid-wrap')


def lace(res, metres, seed):
    """Thin lines around cells of open water, 1 on a line; the same after a quarter turn."""
    rng = np.random.default_rng(seed)
    n = int(TILE / metres / 2)
    p = rng.uniform(-0.5, 0.5, (n * n, 2))
    p = np.concatenate([p, np.stack([-p[:, 1], p[:, 0]], 1), -p, np.stack([p[:, 1], -p[:, 0]], 1)])
    c = (np.arange(res) + 0.5) / res - 0.5
    x, z = np.meshgrid(c, c)
    d, _ = cKDTree((p + 0.5) % 1.0, boxsize=1.0).query(np.stack([(x + 0.5) % 1.0, (z + 0.5) % 1.0], -1), k=2, workers=-1)
    return np.clip(1 - (d[..., 1] - d[..., 0]) * TILE / metres / 0.16, 0, 1)


def picture(style, res):
    s = W.STYLES[style]
    mean = np.array(TARGET[style])
    h = sharp(ripples(res, 34, 3) + 0.62 * ripples(res, 19, 5) + 0.36 * ripples(res, 10, 7) + 0.2 * ripples(res, 5, 9), res, 1.35)
    fine = sharp(ripples(res, 5.5, 15) + 0.6 * ripples(res, 2.6, 17), res, 0.25)
    # around the middle and the corners of a tile the four turned pictures are alike and add up: calm that down
    c = (np.arange(res) + 0.5) / res * 2 * np.pi
    near = np.maximum(np.exp(-(2 + np.cos(c)[None] + np.cos(c)[:, None]) * 60), np.exp(-(2 - np.cos(c)[None] - np.cos(c)[:, None]) * 60))
    h, fine = (a / a.std() * (1 - 0.6 * near) for a in (h, fine))
    t = np.clip(0.42 + 0.17 * h + 0.07 * fine, 0, 1)
    t = (0.45 * t + 0.55 * t * t * 1.55)[..., None]
    c = mean * 0.52 * (1 - t) + (mean * 1.35 + W.lin(s['crest']) * 0.12) * t
    # small white caps on the highest crests
    cap = W.smooth(1.9, 3.0, h + 0.45 * fine) * (0.25 + 0.75 * lace(res, 4.0, 21))
    c = c * (1 - cap[..., None]) + (mean * 0.4 + W.lin(s['foam']) * 0.45) * cap[..., None]
    c = turned(c) / 4                                        # takes away the last rounding differences
    return c * mean / c.mean((0, 1))


def main():
    out = os.path.join(sys.argv[1], 'Textures', 'GW', 'Water')
    style = sys.argv[2] if len(sys.argv) > 2 else W.LIVE
    res = int(sys.argv[3]) if len(sys.argv) > 3 else 2048
    os.makedirs(out, exist_ok=True)
    c = picture(style, res)
    assert np.abs(c - np.rot90(c)).max() < 1e-9, 'a quarter turn changes the picture'
    mean = c.mean((0, 1))
    levels, a = [], c
    while True:
        k = KEEP.get(a.shape[0], 1 if a.shape[0] > 2048 else 0)
        b = mean + (a - mean) * k
        b = np.concatenate([W.srgb(b), np.zeros(b.shape[:2] + (1,))], -1)
        levels.append(np.clip(np.rint(b * 255), 0, 255).astype(np.uint8))
        if a.shape[0] == 1:
            break
        a = (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
    data = bc7.dds(levels, True)
    # every size must have the same colour: a dark small size once turned the sea black
    for i, want in enumerate(levels):
        if min(want.shape[:2]) < 4:
            continue
        got = W.lin(bc7.read(data, i).reshape(-1, 4)[:, :3]).mean(0)
        assert np.abs(got / mean - 1).max() < 0.06, (i, got, mean)
    with open(os.path.join(out, 'GW_Sea_cm.dds'), 'wb') as f:
        f.write(data)
    white = [np.full((n, n, 4), 255, np.uint8) for n in (64, 32, 16, 8, 4, 2, 1)]
    with open(os.path.join(out, 'GW_Sea_alphamask.dds'), 'wb') as f:
        f.write(bc7.dds(white, False))
    print('%s: %d px, %d sizes, %.1f MB, mean colour %s' % (W.STYLES[style]['name'], res, len(levels), len(data) / 2 ** 20, np.rint(W.srgb(mean) * 255).astype(int)))


if __name__ == '__main__':
    main()
