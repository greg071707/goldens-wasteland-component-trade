# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""The pictures of the waves: colour, normals and shine, painted from the same pattern as the models.

masks(size, res)   what is where on one cell: how deep or thin the water looks, foam, and the two normal maps
STYLES             colours. Nothing here is copied from another game: only numbers.
LIVE               the look that both tools take when none is named.
"""
import numpy as np
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree

import pattern as P

# foam: how much of the sea is white (percent of the most squeezed water: starts at, full at), length of the trail in m,
# how strong the trail is
FOAM = {'calm': (0.9, 0.15, 5.0, 0.55), 'normal': (5.0, 1.1, 10.0, 0.85), 'storm': (9.5, 2.4, 15.0, 1.0)}

LIVE = 'storm'   # the look that is on the server; the base sea and the waves must have the same one
# sRGB colours: deep water, thin water at the crests, foam; glow = how much light shines through the crests
STYLES = {
    'ocean': dict(name='Open ocean', deep=(4, 34, 52), mid=(6, 62, 82), crest=(34, 158, 160), foam=(226, 238, 238), gloss=0.82, glow=0.010),
    'storm': dict(name='Heavy weather', deep=(14, 27, 33), mid=(28, 50, 58), crest=(84, 124, 122), foam=(214, 220, 218), gloss=0.78, glow=0.004),
    'lagoon': dict(name='Lagoon', deep=(3, 74, 92), mid=(8, 122, 136), crest=(92, 210, 192), foam=(240, 248, 244), gloss=0.83, glow=0.012),
}


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def trail(a, length, res, seed=61):
    """The foam a crest leaves behind (-x): the wave runs on, the foam stays, spreads out, drifts apart and fades.
    Returns how fresh the foam is, 1 = just made."""
    f = 2 * np.pi * np.fft.fftfreq(res, 1.0 / res) / P.CELL
    kz, kx = np.meshgrid(f, f, indexing='ij')
    src = np.fft.fft2(a)
    out = np.zeros_like(a)
    steps = np.linspace(0, 1, 14) ** 1.4 * 2.6 * length
    for s in steps:
        wide = 0.15 + 0.13 * s                       # spreads to the sides
        long = 0.25 + 0.16 * s
        g = np.fft.ifft2(src * np.exp(1j * kx * s - 0.5 * (kz * wide) ** 2 - 0.5 * (kx * long) ** 2)).real
        out = np.maximum(out, g * (1 + 0.07 * s) * np.exp(-s / length))
    # the water under the foam moves too: bend the picture a little
    amp = 0.9 + 0.05 * length
    sx, sz = noise(res, 5.0, seed) * amp, noise(res, 4.0, seed + 1) * amp
    sz = sz + noise(res, 1.4, seed + 2) * 0.35
    i, j = np.meshgrid(np.arange(res), np.arange(res))
    return map_coordinates(out, [j + sz * res / P.CELL, i + sx * res / P.CELL], order=1, mode='grid-wrap')


def soft(a, metres, res, across=None):
    """Blurs a picture. across: how much along z, when that is not the same."""
    f = np.fft.fftfreq(res, 1.0 / res) * 2 * np.pi / P.CELL
    kz, kx = np.meshgrid(f, f, indexing='ij')
    return np.fft.ifft2(np.fft.fft2(a) * np.exp(-0.5 * ((kx * metres) ** 2 + (kz * (across or metres)) ** 2))).real


def noise(res, metres, seed, stretch=1.0):
    """Smooth random picture, about -1 to 1, that repeats with the cell. stretch > 1 = longer along x."""
    f = np.fft.fftfreq(res, 1.0 / res) * 2 * np.pi / P.CELL
    kz, kx = np.meshgrid(f, f, indexing='ij')
    q = np.fft.fft2(np.random.default_rng(seed).normal(size=(res, res)))
    r = np.fft.ifft2(q * np.exp(-0.5 * ((kx * stretch) ** 2 + kz ** 2) * metres ** 2)).real
    return r / r.std() * 0.5


def web(res, metres, seed, stretch=1.6):
    """Foam lace: thin lines around bubbles of open water. 1 = on a line."""
    rng = np.random.default_rng(seed)
    nx, nz = int(P.CELL / metres / stretch), int(P.CELL / metres)
    gx, gz = np.meshgrid(np.arange(nx), np.arange(nz))
    p = np.stack([(gx + rng.uniform(0, 1, gx.shape)) * nz / nx, gz + rng.uniform(0, 1, gx.shape)], -1).reshape(-1, 2) % nz
    c = (np.arange(res) + 0.5) / res * nz
    wx, wz = noise(res, metres * 0.5, seed + 1) * 0.35, noise(res, metres * 0.5, seed + 2) * 0.35
    x, z = np.meshgrid(c, c)
    d, _ = cKDTree(p, boxsize=nz).query(np.stack([(x + wx) % nz, (z + wz) % nz], -1), k=2, workers=-1)
    return np.clip(1 - (d[..., 1] - d[..., 0]) / 0.28, 0, 1)


def masks(size, res=2048):
    big, fine, full = P.fields(size, res, 'mesh'), P.fields(size, res, 'fine'), P.fields(size, res)
    h = big['h'] + fine['h'] * 0.6
    top = np.percentile(big['h'], 99.5)
    thin = smooth(-0.35 * top, 1.05 * top, h + 0.12 * top * noise(res, 5.0, 31))
    # where the water is pushed together. Mostly the bigger waves count, so foam lies in lines along the crests and
    # not in dots on every ripple
    sq = P.squeeze(full)
    sq = 0.8 * soft(sq, 0.9, res, 2.6) + 0.2 * sq
    start, whole, length, strong = FOAM[size]
    a, b = np.percentile(sq, start), np.percentile(sq, whole)
    made = np.clip((a - sq) / (a - b), 0, 1.6)
    crest = np.clip(soft(made, 0.18, res) * (0.85 + 0.5 * noise(res, 0.6, 33)), 0, 1)
    half = res // 2                                             # soft, so half the size is enough
    fresh = trail(np.clip(made, 0, 1).reshape(half, 2, half, 2).mean((1, 3)), length, half)
    fresh = np.clip(strong * map_coordinates(fresh, np.mgrid[0:res, 0:res] / 2 - 0.25, order=1, mode='grid-wrap'), 0, 1)
    # foam breaks up as it gets older: first small holes, then a net of thin lines, then nothing
    big_net, small_net = web(res, 2.9, 41), web(res, 1.2, 47)
    net = np.clip(np.maximum(big_net ** 0.8, 0.8 * small_net) * (0.80 + 0.35 * noise(res, 2.2, 35, 1.6)), 0, 1)
    old = smooth(-0.22, 0.22, fresh * 1.25 - (1 - net) - 0.10) * smooth(0.02, 0.35, fresh)
    foam = np.clip(np.maximum(smooth(0.12, 0.85, crest), old * (0.55 + 0.45 * smooth(0.1, 0.8, fresh))), 0, 1)
    milky = np.clip(fresh * 0.75 + crest * 0.3, 0, 1)          # air bubbles under the surface around the foam
    out = {'thin': np.clip(thin, 0, 1), 'foam': foam, 'milky': milky, 'patch': noise(res, 30.0, 39, 2.0)}
    for name, f in (('fine', fine), ('all', full)):
        n = np.stack([-f['hx'], -f['hz'], np.ones_like(f['hx'])], -1) if name == 'fine' else P.normal(f)[..., [0, 2, 1]]
        bump = soft(foam, 0.10, res) * 0.10                    # foam lies a little on top of the water
        gz, gx = np.gradient(bump, P.CELL / res)
        n = n + np.stack([-gx, -gz, 0 * gx], -1)
        out['n_' + name] = n / np.linalg.norm(n, axis=-1, keepdims=True)
    return out


def lin(c):
    c = np.asarray(c, float) / 255
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)


def colour(m, style):
    """Linear colour, shine and glow for one style."""
    s = STYLES[style]
    deep, mid, crest, foam = (lin(s[k]) for k in ('deep', 'mid', 'crest', 'foam'))
    t = m['thin'][..., None]
    c = deep * (1 - smooth(0, 0.62, t)) + mid * smooth(0, 0.62, t)
    c = c * (1 - smooth(0.55, 1.0, t)) + crest * smooth(0.55, 1.0, t)
    c = c * (1 + 0.10 * np.clip(m['patch'], -1.5, 1.5)[..., None])
    k = m['milky'][..., None]
    c = c * (1 - 0.55 * k) + (0.55 * crest + 0.10 * foam) * 0.55 * k
    f = m['foam'][..., None]
    c = c * (1 - f) + foam * f
    gloss = s['gloss'] * (1 - m['foam']) + 0.22 * m['foam']
    glow = s['glow'] * smooth(0.45, 1.0, m['thin']) * (1 - 0.6 * m['foam'])
    return c, gloss, glow


def levels(img, colour_space):
    """All smaller sizes. Colours are averaged as light (linear), normals and the rest as they are."""
    out = [img]
    while out[-1].shape[0] > 1:
        a = out[-1]
        out.append((a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4)
    r = []
    for a in out:
        if colour_space:
            a = np.concatenate([srgb(a[..., :3]), a[..., 3:]], -1)
        r.append(np.clip(np.rint(a * 255), 0, 255).astype(np.uint8))
    return r


def pictures(m, style, which, want=('cm', 'ng', 'add')):
    """The three pictures the game wants, as size levels: colour + metal, normal + gloss, shade + glow + paint.
    which: 'fine' for the wave patches (their big waves are real), 'all' for the flat sheet."""
    c, gloss, glow = colour(m, style)
    n = m['n_' + which]
    out = {}
    if 'cm' in want:
        out['cm'] = levels(np.concatenate([c, np.zeros(c.shape[:2] + (1,))], -1), True)
    if 'ng' in want:
        # The game turns the green channel over: +z is stored as less than a half. It also takes a direction shorter than 1
        # for many ripples in one pixel and makes the water duller there. Packing makes some a little too short, which would
        # put spots into the glints of the sun: 1 % longer keeps them clean.
        n = n * 1.01
        out['ng'] = levels(np.stack([n[..., 0] * 0.5 + 0.5, -n[..., 1] * 0.5 + 0.5, n[..., 2] * 0.5 + 0.5, gloss], -1), False)
    if 'add' in want:
        out['add'] = levels(np.stack([np.ones_like(glow), glow, np.zeros_like(glow), np.zeros_like(glow)], -1), True)
    return out
