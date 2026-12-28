# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""The wave models as plain arrays: a round patch of waves, and a flat sheet with the same waves painted on.

patch(size)  waves of real height out to FULL metres from the middle, then lower and lower, under the flat sheet at RIM.
sheet()      the sea from there to the horizon (SHEET metres). It is flat; its normal map shows the same waves.

Both follow the round planet (RADIUS) and use the same picture coordinates (x / CELL, z / CELL), so a patch fits its
sheet wherever it is put, as long as it is a whole number of cells away.

Heights are from the sheet's own level. Vertices are stored as 16-bit floats, so everything here is rounded the same way.
"""
import numpy as np
from scipy.spatial import Delaunay

import pattern as P

RADIUS = 60000.0
FULL, RIM = 340.0, 600.0
FINE, COARSE = P.CELL / 64, P.CELL / 32         # m between vertices: near the middle, and out at the rim
CLEAR = 0.25                                    # the deepest trough stays this far above the sheet
DIP = 0.8                                       # the rim ends this far below the sheet
SHEET = 12000.0


def half(a):
    return a.astype(np.float16).astype(np.float64)


def cap(r2):
    return -r2 / (np.sqrt(RADIUS ** 2 - r2) + RADIUS)


def fade(r):
    t = np.clip((RIM - r) / (RIM - FULL), 0, 1)
    return t * t * t * (t * (6 * t - 15) + 10)


def lift(size):
    """How far the middle of the waves is above the sheet. Calm waves lie as high as normal ones, so that ships and docks
    keep their waterline when the sea goes quiet near a beach."""
    return CLEAR - P.fields('normal' if size == 'calm' else size, 512, 'mesh')['h'].min()


def at(f, res, x, z):
    """Picks grid points out of a picture of one cell (the vertices are always on them)."""
    i, j = np.rint(x / P.CELL * res).astype(int) % res, np.rint(z / P.CELL * res).astype(int) % res
    return f[j, i]


def faces(p, longest):
    """Triangles between points, all turned so that (b-a) x (c-a) points down: the game's front side is then the top."""
    t = Delaunay(p).simplices
    a, b, c = p[t[:, 0]], p[t[:, 1]], p[t[:, 2]]
    keep = np.maximum(np.hypot(*(a - b).T), np.maximum(np.hypot(*(b - c).T), np.hypot(*(c - a).T))) < longest * 1.5
    t, a, b, c = t[keep], a[keep], b[keep], c[keep]
    s = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (c[:, 0] - a[:, 0])   # x cross z; y = -(x cross z)
    t = t[np.abs(s) > 1e-6]
    s = s[np.abs(s) > 1e-6]
    t[s < 0] = t[s < 0][:, [0, 2, 1]]
    return t


def order(p, t):
    """Triangles in small neighbouring groups and vertices in the order of use, which is what graphics cards like."""
    c = (p[t[:, 0]] + p[t[:, 1]] + p[t[:, 2]]) / 3
    q = ((c - c.min(0)) / (np.ptp(c, 0).max() + 1e-9) * 1023).astype(np.int64)
    key = np.zeros(len(t), np.int64)
    for b in range(10):
        key |= ((q[:, 0] >> b) & 1) << (2 * b) | ((q[:, 1] >> b) & 1) << (2 * b + 1)
    t = t[np.argsort(key, kind='stable')]
    used, first = np.unique(t.ravel(), return_index=True)
    new = np.full(len(p), -1)
    new[used[np.argsort(first)]] = np.arange(len(used))
    return used[np.argsort(first)], new[t]


def patch(size):
    n = int(RIM / FINE) + 2
    j, i = np.meshgrid(np.arange(-n, n + 1), np.arange(-n, n + 1), indexing='ij')
    x, z = i * FINE, j * FINE
    r = np.hypot(x, z)
    keep = (r < FULL + 2 * COARSE) | ((r < RIM + COARSE) & (i % 2 == 0) & (j % 2 == 0))
    x, z = x[keep], z[keep]
    keep, t = order(np.stack([x, z], 1), faces(np.stack([x, z], 1), COARSE))
    x, z = x[keep], z[keep]
    res = 512
    f = P.fields(size, res, 'mesh')
    w = fade(np.hypot(x, z))
    px, pz = half(x + w * at(f['dx'], res, x, z)), half(z + w * at(f['dz'], res, x, z))
    y = half(cap(px ** 2 + pz ** 2) + w * (lift(size) + at(f['h'], res, x, z)) - (1 - w) * DIP)
    nn = at(P.normal(f), res, x, z)
    up = np.stack([px / RADIUS, np.ones_like(px), pz / RADIUS], 1)
    nn = nn * w[:, None] + up * (1 - w[:, None]) + (up - [0, 1, 0]) * w[:, None]
    nn /= np.linalg.norm(nn, axis=1, keepdims=True)
    return {'p': np.stack([px, y, pz], 1), 'n': nn, 'uv': np.stack([x, z], 1) / P.CELL, 't': t, 'w': w}


def sheet():
    c = P.CELL
    n = int(SHEET / c) + 1
    j, i = np.meshgrid(np.arange(-n, n + 1), np.arange(-n, n + 1), indexing='ij')
    x, z = (i * c).ravel(), (j * c).ravel()
    keep = np.hypot(x, z) <= SHEET
    x, z = x[keep], z[keep]
    keep, t = order(np.stack([x, z], 1), faces(np.stack([x, z], 1), c))
    x, z = x[keep], z[keep]
    px, pz = half(x), half(z)
    r2 = px ** 2 + pz ** 2
    # rising a little with the distance (10 cm per km), so that rounding never lets the sheet below shine through
    y = half(cap(r2) + 0.1 * np.sqrt(r2) / 1000)
    n_ = np.stack([x / RADIUS, np.ones_like(x), z / RADIUS], 1)
    n_ /= np.linalg.norm(n_, axis=1, keepdims=True)
    return {'p': np.stack([px, y, pz], 1), 'n': n_, 'uv': np.stack([x, z], 1) / c, 't': t}


if __name__ == '__main__':
    for size in P.SIZES:
        m = patch(size)
        print(size, len(m['p']), 'vertices', len(m['t']), 'triangles; middle %.2f m above the sheet, crest %.2f' % (lift(size), (m['p'][:, 1] - cap((m['p'][:, [0, 2]] ** 2).sum(1))).max()))
        p = m['p']; a, b, c = (p[m['t'][:, k]] for k in range(3))
        q = np.cross(b - a, c - a)
        print('   turned the wrong way:', int((q[:, 1] > 0).sum()), ' smallest triangle %.2f m2' % (np.linalg.norm(q, axis=1).min() / 2))
    m = sheet()
    p = m['p']; a, b, c = (p[m['t'][:, k]] for k in range(3))
    mid = (a + b + c) / 3
    print('sheet', len(p), 'vertices', len(m['t']), 'triangles; lowest place %.2f m above a round sea' % (mid[:, 1] - cap(mid[:, 0] ** 2 + mid[:, 2] ** 2)).min())
