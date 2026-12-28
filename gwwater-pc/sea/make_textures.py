# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Paints the sea textures: original art, made only from maths (noise, cell patterns), no copied images.

usage: python -I make_textures.py <out folder> [size, default 2048]

For each style writes <style>_waves_rgb.png (one tile, about 100 m of sea) and <style>_foam_{rgb,a}.png (about 1 km:
foam streaks and colour patches that hide the tile's repetition). Every image repeats seamlessly.
make_sea.py turns them into the game's DDS files; its notes say how the game uses the alpha picture.
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy.spatial import cKDTree

# deep water, body, sunlit wave crest, foam (sRGB)
STYLES = {
    'tropical': dict(deep=(4, 74, 104), body=(8, 126, 146), crest=(62, 214, 196), foam=(236, 253, 246), foam_amount=1.0, rough=0.9, seed=0),
    'storm': dict(deep=(8, 40, 44), body=(20, 78, 76), crest=(74, 148, 122), foam=(214, 226, 214), foam_amount=1.5, rough=1.35, seed=100),
    'wasteland': dict(deep=(5, 26, 38), body=(10, 60, 72), crest=(30, 142, 140), foam=(226, 208, 170), foam_amount=0.85, rough=1.0, seed=200),
}


def noise(n, seed, scale, power=1.8, wind=None, stretch=3.0):
    """Seamless noise, 0 mean, unit spread. scale: waves per tile where it is strongest."""
    rng = np.random.default_rng(seed)
    fy = np.fft.fftfreq(n, 1.0 / n)[:, None].astype(np.float32)
    fx = np.fft.rfftfreq(n, 1.0 / n)[None, :].astype(np.float32)
    if wind is not None:
        c, s = np.cos(wind), np.sin(wind)
        a, b = fx * c + fy * s, (-fx * s + fy * c) * stretch
        f = np.hypot(a, b)
    else:
        f = np.hypot(fx, fy)
    amp = np.where(f > 0, (f / scale) ** 2 / (1 + (f / scale) ** (2 + 2 * power)), 0)
    spec = amp * np.exp(2j * np.pi * rng.random(amp.shape))
    h = np.fft.irfft2(spec, s=(n, n))
    return (h / h.std()).astype(np.float32)


def cells(n, seed, count, warp):
    """Distance to the nearest cell border of a wobbly cell pattern (seamless), 0 on the border."""
    rng = np.random.default_rng(seed)
    g = int(round(count ** 0.5))
    pts = ((np.stack(np.meshgrid(np.arange(g), np.arange(g)), -1).reshape(-1, 2) + rng.random((g * g, 2)) * 0.95) / g) % 1.0
    y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n
    q = np.stack([(x + warp[0] / g) % 1.0, (y + warp[1] / g) % 1.0], -1).reshape(-1, 2)
    q[q >= 1.0] = 0.0
    d, _ = cKDTree(pts, boxsize=1.0).query(q, k=2, workers=-1)
    return ((d[:, 1] - d[:, 0]) * g).reshape(n, n).astype(np.float32)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def steps(x, k, soft):
    """Brush-like flat bands with soft edges."""
    y = np.clip(x, 0, 1) * k
    f = np.floor(y)
    return (f + smooth(0.5 - soft, 0.5 + soft, y - f)) / k


def mix(a, b, t):
    return a + (b - a) * t[..., None]


def col(c):
    return np.array(c, np.float32) / 255


def shift(img, dx, dy):
    return np.roll(np.roll(img, dy, 0), dx, 1)


def waves(st, n):
    k = st['seed']
    r = st['rough']
    wind = 0.55
    swell = noise(n, k + 11, 5, 2.4, wind, 2.6)
    chop = noise(n, k + 12, 14, 2.2, wind + 0.35, 1.8)
    ripple = noise(n, k + 13, 46, 2.0, wind - 0.3, 1.6)
    wx, wy = noise(n, k + 14, 7, 2.4), noise(n, k + 15, 7, 2.4)
    h = swell * 0.62 + chop * 0.36 * r + ripple * 0.10
    h = h / h.std()
    level = smooth(-1.9, 2.1, h)
    paint = steps(level + ripple * 0.012, 6, 0.16) * 0.72 + level * 0.28
    img = mix(np.broadcast_to(col(st['deep']), (n, n, 3)), col(st['body']), smooth(0.08, 0.55, paint))
    img = mix(img, col(st['crest']), smooth(0.52, 1.0, paint) * 0.92)
    # light from one side: a bright lip on the sunny face of each wave, shade behind it
    slope = shift(h, 5, -4) - h
    slope /= slope.std()
    img = img * (1 + 0.13 * np.clip(slope, -2, 2))[..., None]
    # foam: a net of wobbly cell borders, thick on crests, broken up in the troughs
    net = cells(n, k + 21, 64, (wx * 0.34 + ripple * 0.035, wy * 0.34 + chop * 0.05))
    fine = cells(n, k + 22, 324, (wx * 0.5 + ripple * 0.06, wy * 0.5))
    patch = smooth(-0.35, 1.5, h + noise(n, k + 23, 4, 2.0) * 0.75)
    width = 0.012 + 0.105 * patch * st['foam_amount']
    line = 1 - smooth(width * 0.75, width * 1.25 + 0.012, net)
    line *= smooth(0.04, 0.22, patch)
    lace = (1 - smooth(0.05, 0.11, fine)) * smooth(0.52, 0.86, patch) * 0.75
    foam = np.clip(np.maximum(line, lace), 0, 1)
    # a soft glow under the foam so the lines sit in the water
    under = (1 - smooth(0.0, 0.34, net)) * smooth(0.05, 0.6, patch) * 0.45
    img = mix(img, col(st['crest']) * 1.04, under * (1 - foam))
    img = mix(img, col(st['foam']) * 0.80, shift(foam, -4, 5) * 0.28 * (1 - foam))
    img = mix(img, col(st['foam']), foam)
    glint = smooth(2.1, 2.7, ripple + slope * 0.6) * (1 - foam) * 0.55
    img = mix(img, col(st['foam']), glint)
    return img


def foam(st, n):
    k = st['seed']
    wind = 0.55
    band = noise(n, k + 31, 5, 2.0, wind, 5.0)
    streak = noise(n, k + 32, 34, 1.7, wind, 6.0)
    broad = noise(n, k + 33, 4, 1.5)
    rip = noise(n, k + 34, 60, 1.6)
    f = smooth(1.6, 3.1, streak + band * 0.8 + rip * 0.3) * st['foam_amount']
    dark = smooth(0.1, 1.7, -broad)
    light = smooth(0.1, 1.7, broad)
    img = np.broadcast_to(col(st['body']), (n, n, 3))
    img = mix(img, col(st['deep']), dark)
    img = mix(img, col(st['crest']), light)
    f = np.clip(f, 0, 1)
    img = mix(img, col(st['foam']), f)
    # patches show from above a kilometre, streaks a little earlier (the game fades this layer in with distance)
    return img, np.clip(np.maximum(0.17 * dark, 0.13 * light) * (1 - f) + 0.8 * f, 0, 1)


def save(path, img, a=None):
    Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path + '_rgb.png')
    if a is not None:
        Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path + '_a.png')


def main():
    out = sys.argv[1]
    n = int(sys.argv[2]) if len(sys.argv) > 2 else 2048
    os.makedirs(out, exist_ok=True)
    for name, st in STYLES.items():
        save(os.path.join(out, name + '_waves'), waves(st, n))
        save(os.path.join(out, name + '_foam'), *foam(st, n // 2))
        print(name, 'done')


if __name__ == '__main__':
    main()
