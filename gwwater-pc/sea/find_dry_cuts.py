# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Finds which triangles of the sea model hang over the planet's dry pits, so the visible sea can have holes there.

usage: python -I find_dry_cuts.py <planetdata folder> <GW_SeaSphere.mwm> <out .json>

The three pits (two open-pit mines and the frozen-falls chasm) go far below sea level but hold no water, and the sea
is one sphere, so without holes a clearly visible sea would lie across them like a lid. A triangle with no real sea
outside the pit is dropped whole. One that covers a bit of both is cut in two over the land between them.
Run it again only when the planet's height maps or its dry areas (WaterEngine.BuiltInDryZones) change.
"""
import json
import os
import struct
import sys

import numpy as np
from PIL import Image

R = 60000.0
LOW, HIGH = -1800.0, 3700.0          # HillParams -0.03 .. 0.0616667 of the radius
ZONES = [('Open-pit mine A', (0.29651, -0.0002, -0.95503), 4450, (0.30051, 0.01165, -0.95371)),
         ('Open-pit mine B', (0.86248, -0.0002, -0.50609), 4450, (0.86355, 0.01223, -0.50412)),
         ('Frozen falls chasm', (0.1811, 0.9805, 0.0763), 3750, (0.17815, 0.97769, 0.11129))]


class Ground:
    def __init__(self, folder):
        d = os.path.join(folder, 'Data', 'PlanetDataFiles', 'GWWastelandS4')
        self.f = {n: np.asarray(Image.open(os.path.join(d, n + '.png'))).astype(np.float64) / 65535
                  for n in ('front', 'back', 'left', 'right', 'up', 'down')}

    def height(self, p):
        """Metres above sea level for points given as directions from the planet's centre."""
        a = np.abs(p)
        k = a.argmax(-1)
        x, y, z = p[..., 0], p[..., 1], p[..., 2]
        out = np.zeros(x.shape)
        for axis, plus, face, u, v in ((2, False, 'front', -x, -y), (2, True, 'back', x, -y), (0, True, 'left', -z, -y),
                                       (0, False, 'right', z, -y), (1, True, 'up', -x, -z), (1, False, 'down', x, -z)):
            m = (k == axis) & ((p[..., axis] > 0) == plus)
            h, q = self.f[face], a[..., axis][m]
            s = h.shape[0] - 1
            iu = np.clip(((u[m] / q + 1) / 2 * s).round().astype(int), 0, s)
            iv = np.clip(((v[m] / q + 1) / 2 * s).round().astype(int), 0, s)
            out[m] = h[iv, iu]
        return out * (HIGH - LOW) + LOW


def on_grid(target, normal, along, reach=300.0):
    """A point the model can store exactly (16-bit floats) that lies in the triangle's plane next to target, so the
    sea left beside a cut stays exactly as flat as it was."""
    axes = []
    for c in range(3):
        base = np.float16(target[c])
        vals, lo, hi = [base], base, base
        while abs(float(hi) - target[c]) * R < reach and len(vals) < 400:
            hi = np.nextafter(hi, np.float16(np.inf))
            lo = np.nextafter(lo, np.float16(-np.inf))
            vals += [hi, lo]
        axes.append(np.array(sorted(set(float(v) for v in vals))))
    main = int(np.abs(normal).argmax())
    o = [c for c in range(3) if c != main]
    # for each stored value on the steep axis, solve for one other axis and round it to the grid
    g0, g1 = np.meshgrid(axes[o[0]], axes[o[1]], indexing='ij')
    need = (np.dot(normal, target) - normal[o[0]] * g0 - normal[o[1]] * g1) / normal[main]
    got = need.astype(np.float16).astype(np.float64)
    off = np.abs((got - need) * normal[main]) * R
    p = np.zeros(g0.shape + (3,))
    p[..., o[0]], p[..., o[1]], p[..., main] = g0, g1, got
    d = (p - target) * R
    side = np.linalg.norm(d - (d @ along)[..., None] * along, axis=-1)
    ok = (off < 0.15) & (side < 12)
    for flat, wide in ((0.3, 40), (0.5, 120)):
        if not ok.any():
            ok = (off < flat) & (side < wide)
    score = np.where(ok, np.linalg.norm(d, axis=-1), 1e9)
    i = np.unravel_index(score.argmin(), score.shape)
    assert score[i] < 1e8, 'no storable point near the cut'
    return p[i], float(off[i]), float(side[i])


def main():
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import make_sea
    ground = Ground(sys.argv[1])
    for name, _, _, probe in ZONES:
        h = ground.height(np.array([probe]))[0]
        print('%s: ground at its probe %.0f m' % (name, h))
        assert h < -1500, 'the height map is read the wrong way round'
    raw, _, _ = make_sea.corners(open(sys.argv[2], 'rb').read())
    tri = np.array([struct.unpack('<4e', b)[:3] for b in raw], np.float64).reshape(-1, 3, 3)
    uv = np.random.default_rng(1).random((30000, 2))
    uv[uv.sum(1) > 1] = 1 - uv[uv.sum(1) > 1]
    bary = np.stack([1 - uv.sum(1), uv[:, 0], uv[:, 1]], 1)
    drop, cut, lost = [], [], []
    for name, c, radius, _ in ZONES:
        c = np.array(c) / np.linalg.norm(c)
        for t in range(len(tri)):
            q = bary @ tri[t]
            r = np.linalg.norm(q, axis=1)
            ang = np.arccos(np.clip(q @ c / r, -1, 1)) * R
            if ang.min() > radius or np.linalg.norm(np.cross(tri[t][1] - tri[t][0], tri[t][2] - tri[t][0])) < 1e-9:
                continue
            low = ground.height(q) < (r - 1) * R
            pit, sea = low & (ang <= radius), low & (ang > radius)
            if pit.mean() < 0.0005:
                continue
            if sea.mean() < 0.0005:
                drop.append(t)
                continue
            # try every straight cut across a corner: keep the side with the sea
            best = None
            for apex in range(3):
                b1, b2 = bary[:, (apex + 1) % 3], bary[:, (apex + 2) % 3]
                for s1 in np.linspace(0.04, 0.96, 47):
                    for s2 in np.linspace(0.04, 0.96, 47):
                        e = b1 / s1 + b2 / s2 - 1            # < 0: on the corner's side
                        for keep_apex in (True, False):
                            k = e < 0 if keep_apex else e > 0
                            wrong = (pit & k).sum() + 3 * (sea & ~k).sum()
                            if best is None or wrong < best[0]:
                                best = (wrong, apex, s1, s2, keep_apex, (sea & ~k).mean(), (pit & k).mean())
            _, apex, s1, s2, keep_apex, gone, left = best
            a, b1, b2 = tri[t][apex], tri[t][(apex + 1) % 3], tri[t][(apex + 2) % 3]
            n = np.cross(b1 - a, b2 - a)
            n /= np.linalg.norm(n)
            pts, bars = [], []
            for b, s, j in ((b1, s1, 1), (b2, s2, 2)):
                p, off, side = on_grid(a + (b - a) * s, n, (b - a) / np.linalg.norm(b - a))
                w = np.linalg.lstsq(np.vstack([np.stack([a, b1, b2], 1), np.ones(3)]), np.append(p, 1), rcond=None)[0]
                pts.append([float(x) for x in p])
                bars.append([float(x) for x in w])
                lost.append((off, side))
            # judge the cut as it will really be stored
            s1, s2 = bars[0][1], bars[1][2]
            e = bary[:, (apex + 1) % 3] / s1 + bary[:, (apex + 2) % 3] / s2 - 1
            k = e < 0 if keep_apex else e > 0
            gone, left = (sea & ~k).mean(), (pit & k).mean()
            cut.append({'triangle': t, 'corner': apex, 'keep_corner': bool(keep_apex), 'points': pts, 'weights': bars})
            print('%s: triangle %d cut, real sea lost %.2f%%, pit still covered %.2f%% of the triangle' % (name, t, gone * 100, left * 100))
    print('dropped %d triangles, cut %d; cut corners are at most %.2f m off the flat water and %.0f m to the side' % (
        len(drop), len(cut), max([x[0] for x in lost] or [0]), max([x[1] for x in lost] or [0])))
    with open(sys.argv[3], 'w') as f:
        json.dump({'drop': drop, 'cut': cut}, f, indent=1)


if __name__ == '__main__':
    main()
