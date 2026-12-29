# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the round sea of the planet mod: three sheets of small triangles that lie in the same place.

usage: python make_round_sea.py <planetdata folder> <out folder>
  Models/GW/GW_SeaSphere.mwm   the tones: every cell with water
  Models/GW/GW_SeaWaves.mwm    running waves: every cell with deep water, cut off where the shallows begin
  Models/GW/GW_SeaCoast.mwm    the shallows: cells cut along the lines of equal colour, one of sixteen steps for each piece

sea_layout.py tells what the sheets are for and where things lie in the pictures (paint_round_sea.py).

Every sheet is a part of the same ball: a cube blown up to a ball, 160 cells along every edge, corners at LEVEL. Between two
corners the water is never more than 1.5 m lower than a perfect ball, and the GwWater plugin sees that on the first sheet and
floats everything on a plain sphere.

LEVEL: the moving waves (gwwater-pc/waves) lie on top of it, and the middle of normal waves is 2.48 m higher, so with waves
the sea is at 0 m.

Over the planet's three dry pits the sea has holes: whole triangles are left out. The land around each pit is more than 2 km
wide, so the edges of the holes are always inside the ground. Cells that hold no water at all are left out too.
"""
import os
import struct
import sys
import time
from concurrent.futures import ProcessPoolExecutor

import mapbox_earcut
import numpy as np
from contourpy import contour_generator
from numba import njit, prange
from scipy import ndimage
from shapely import unary_union
from shapely.geometry import LineString
from shapely.ops import polygonize

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import find_dry_cuts as dry  # noqa: E402
import sea_layout as L       # noqa: E402

R, CELLS = L.R, L.CELLS
FINE = 16                    # looks at the water in this many steps along a cell (37 m)
SOFT = 0.012                 # lines of equal colour may be this far off, in cells (7 m), but never more than half a step. Where
                             # two of them would touch, which shows as one hard line, they are followed twice as closely
NARROW = 0.011               # where a step is narrower than this, in cells (6.5 m), only every second line is cut, or every fourth
UNDER = 0.35                 # the sheets go on this deep into the beach
LIFT = 0.15                  # the two sheets with waves lie this much higher than the tones, or a strip without waves shows at flat beaches
WARP = 0.6                   # a cell whose two triangles are this flat, in metres, is cut as one piece
SHEETS = {'GW_SeaSphere': 'GW_Sea', 'GW_SeaWaves': 'GW_SeaWaves', 'GW_SeaCoast': 'GW_SeaCoast'}


@njit(parallel=True, cache=True)
def nearest(p, aside, high):
    """The game keeps x, y, z and a common factor as 16-bit floats. With the factor 1 a corner is up to 15 m off. Here every
    factor from 1 to 2 is tried and the best place is kept: first the height above the planet's middle, then, by the weight
    aside, the place itself. high: it may not lie more than this many metres too high."""
    out = np.zeros((len(p), 4))
    for n in prange(len(p)):
        want = np.sqrt(p[n, 0] ** 2 + p[n, 1] ** 2 + p[n, 2] ** 2)
        best = 1e18
        q = np.zeros(3)
        for k in range(1024):
            f = 1 + k / 1024.0
            for c in range(3):
                x = p[n, c] / f
                e = max(np.floor(np.log2(max(abs(x), 1e-12))), -14.0) - 10
                s = 2.0 ** e
                q[c] = np.rint(x / s) * s
            d = np.sqrt(q[0] ** 2 + q[1] ** 2 + q[2] ** 2) * f - want
            far = np.sqrt((q[0] * f - p[n, 0]) ** 2 + (q[1] * f - p[n, 1]) ** 2 + (q[2] * f - p[n, 2]) ** 2)
            err = abs(d) + aside * far + (1.0 if d * R > high else 0.0)
            if err < best:
                best = err
                out[n, 0], out[n, 1], out[n, 2], out[n, 3] = q[0], q[1], q[2], f
    return out


def corners(level):
    """All corners of the ball: directions, and what the game stores for them. Corners on the cube's edges belong to two or
    three sides and are stored exactly alike."""
    g = np.arange(CELLS + 1.0)
    i, j = np.meshgrid(g, g)
    d = np.stack([L.directions(s, i, j) for s in range(6)])
    flat = d.reshape(-1, 3)
    _, first, back = np.unique(np.round(flat * 1e7).astype(np.int64), axis=0, return_index=True, return_inverse=True)
    one = nearest(flat[first] * (1 + level / R), 0.002, 1e9)
    return d, one[back.ravel()].reshape(d.shape[:3] + (4,))


def shorter(d):
    """True where the diagonal from the first corner of a cell to the third is the shorter one."""
    return np.linalg.norm(d[:-1, :-1] - d[1:, 1:], axis=-1) <= np.linalg.norm(d[:-1, 1:] - d[1:, :-1], axis=-1)


def on_sheet(c, main, x, y):
    """Places on the two flat triangles of a cell with the corners c (4, first to fourth, around the cell)."""
    x, y = np.asarray(x)[..., None], np.asarray(y)[..., None]
    a, b, d, e = c
    if main:
        return np.where(x >= y, a * (1 - x) + b * (x - y) + d * y, a * (1 - y) + e * (y - x) + d * x)
    return np.where(x + y <= 1, a * (1 - x - y) + b * x + e * y, d * (x + y - 1) + e * (1 - x) + b * (1 - y))


def moved(c, main, v, off):
    """Where on the sheet a corner really is: stored in 16 bits it lies a few metres beside its place v, by off. Its place in the
    picture has to go along, or the waves would be bent there."""
    x, y = v[:, 0], v[:, 1]
    a, b, d, e = c
    first = (x >= y if main else x + y <= 1)[:, None]
    right = np.where(first, b - a, d - e)
    up = np.where(first, d - b if main else e - a, e - a if main else d - b)
    xx, yy, xy = (right * right).sum(1), (up * up).sum(1), (right * up).sum(1)
    p, q = (off * right).sum(1), (off * up).sum(1)
    return v + np.stack([p * yy - q * xy, q * xx - p * xy], 1) / (xx * yy - xy * xy)[:, None]


def look(args):
    """Depth and colour step of the water on a fine net over one side."""
    folder, side, at, main = args
    planet = L.Planet(folder)
    n = CELLS * FINE + 1
    k = np.arange(n)
    cell = np.minimum(k // FINE, CELLS - 1)
    x, y = np.meshgrid(k / FINE - cell, k / FINE - cell)
    ci, cj = np.meshgrid(cell, cell)
    soft = L.smooth_ground(planet, side)
    depth, step = (np.zeros((n, n), np.float32) for _ in range(2))
    for r in range(0, n, 512):
        s = np.s_[r:r + 512]
        xi, yi, a, b = x[s][..., None], y[s][..., None], ci[s], cj[s]
        c0, c1, c2, c3 = at[b, a], at[b, a + 1], at[b + 1, a + 1], at[b + 1, a]
        p = np.where(main[b, a][..., None],
                     np.where(xi >= yi, c0 * (1 - xi) + c1 * (xi - yi) + c2 * yi, c0 * (1 - yi) + c3 * (yi - xi) + c2 * xi),
                     np.where(xi + yi <= 1, c0 * (1 - xi - yi) + c1 * xi + c3 * yi, c2 * (xi + yi - 1) + c3 * (1 - xi) + c1 * (1 - yi)))
        far = np.linalg.norm(p, axis=-1)
        depth[s] = far * R - R - planet.height(p / far[..., None])
        plain = L.step_of(L.colour(depth[s], L.ground_at(soft, a + x[s], b + y[s])))
        step[s] = plain + L.patches(p / far[..., None]) * np.clip(plain / 0.06, 0, 1)       # no patches over deep water
    return depth, step


def apart(depth, step):
    """How far apart the lines of equal colour are in this cell, in cells: the middle value of its shallows."""
    y, x = np.gradient(step, 1 / FINE)
    m = (step > L.EDGE) & (step < 1) & (depth > -UNDER)
    return (L.LIMITS[1] - L.LIMITS[0]) / max(np.median(np.hypot(x, y)[m]), 1e-6) if m.any() else 1.0


def between(a, x, y):
    """A value of a cell's net at a place."""
    x, y = min(max(x, 0), 0.99999) * FINE, min(max(y, 0), 0.99999) * FINE
    i, j = int(x), int(y)
    f, g = x - i, y - j
    return (a[j, i] * (1 - f) + a[j, i + 1] * f) * (1 - g) + (a[j + 1, i] * (1 - f) + a[j + 1, i + 1] * f) * g


def warped(c):
    """How far the fourth corner of a cell lies off the plane of the other three, in metres."""
    a, b, d, e = c
    n = np.cross(b - a, d - a)
    return abs(np.dot(e - a, n)) / np.linalg.norm(n) * R


def cut(depth, step, main):
    """Cuts one cell along the lines of equal colour and along the beach. main: which diagonal parts its two triangles, None when
    the cell is flat. Gives pieces: step (0 = deep), corners, triangles."""
    g = np.linspace(0, 1, FINE + 1)
    lines = [LineString([(0, 0), (1, 0), (1, 1), (0, 1), (0, 0)])]
    if main is not None:
        lines.append(LineString([(0, 0), (1, 1)] if main else [(1, 0), (0, 1)]))
    far = apart(depth, step)
    every = 1 if far > NARROW else 2 if far > NARROW / 2 else 4
    net, edge = contour_generator(x=g, y=g, z=step), contour_generator(x=g, y=g, z=depth)
    equal = [LineString(q) for v in L.LIMITS[::every] for q in net.lines(v) if len(q) > 1]
    beach = [LineString(q) for q in edge.lines(-UNDER) if len(q) > 1]
    best, hard = [], np.inf
    for closer in (1, 2):
        soft = min(SOFT, far * every / 2) / closer
        found = faces(depth, step, lines + [q.simplify(soft) for q in equal] + [q.simplify(SOFT) for q in beach])
        now = touching(found, every)
        if now < hard * 0.8:
            best, hard = found, now
        if now < 0.05:
            break
    out = []
    for k, f in best:
        rings = [np.array(f.exterior.coords)[:-1]] + [np.array(h.coords)[:-1] for h in f.interiors]
        v = np.concatenate(rings)
        t = mapbox_earcut.triangulate_float64(v, np.cumsum([len(r) for r in rings]).astype(np.uint32)).reshape(-1, 3).astype(int)
        a, b, c = v[t[:, 0]], v[t[:, 1]], v[t[:, 2]]
        size = (b[:, 0] - a[:, 0]) * (c[:, 1] - a[:, 1]) - (b[:, 1] - a[:, 1]) * (c[:, 0] - a[:, 0])
        t[size > 0] = t[size > 0][:, ::-1]                  # turned like the game's own ball: (b-a) x (c-a) points inward
        out.append((k, v, t[np.abs(size) > 1e-7]))
    return out


def faces(depth, step, lines):
    """The pieces between the lines, each with its step, without those that lie deep in the beach."""
    out = []
    for f in polygonize(unary_union(lines, grid_size=1 / L.GRID)):
        q = f.centroid if f.contains(f.centroid) else f.representative_point()
        if between(depth, q.x, q.y) >= -UNDER:
            out.append((int(np.searchsorted(L.LIMITS, between(step, q.x, q.y))), f))
    return out


def touching(found, every):
    """How long the places are, in cells, where the colour jumps over a line, because two lines run into one."""
    sides, long = {}, 0.0
    for k, f in found:
        for ring in (f.exterior, *f.interiors):
            c = np.array(ring.coords)
            for a, b in zip(c[:-1].tolist(), c[1:].tolist()):
                e = (*a, *b) if a < b else (*b, *a)
                other = sides.setdefault(e, k)
                if abs(other - k) > every:
                    long += np.hypot(a[0] - b[0], a[1] - b[1])
    return long


def pieces(args):
    """The coast cells of one side: for each piece the cell, its step, its corners and triangles."""
    depth, step, main, cells = args
    out = []
    for j, i, flat in cells:
        s = np.s_[j * FINE:(j + 1) * FINE + 1, i * FINE:(i + 1) * FINE + 1]
        out += [(j, i) + q for q in cut(depth[s], step[s], None if flat else main[j, i])]
    return out


class Sheet:
    """Collects triangles: directions, stored places, picture places."""

    def __init__(self):
        self.d, self.h, self.uv, self.t, self.r, self.n = [], [], [], [], [], 0

    def add(self, d, h, uv, t, r):
        self.d.append(d), self.h.append(h), self.uv.append(uv), self.t.append(t + self.n), self.r.append(np.broadcast_to(r, d.shape))
        self.n += len(d)

    def cells(self, d, h, uv, t, r):
        """Whole cells: four corners each, the same two triangles in every one."""
        n = len(d)
        self.add(d.reshape(-1, 3), h.reshape(-1, 4), uv.reshape(-1, 2), (t[None] + 4 * np.arange(n)[:, None, None]).reshape(-1, 3), r)

    def done(self):
        """Joins corners that are exactly alike."""
        d, h, uv, t, r = (np.concatenate(q) for q in (self.d, self.h, self.uv, self.t, self.r))
        key = np.concatenate([h.astype('<f2'), uv.astype('<f2')], 1).view(np.uint16)
        _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True)
        t = back.ravel()[t]
        t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]
        return d[first], h[first].astype('<f2'), uv[first], t, r[first]


def over_pits(pos, tri, ground, loud=True):
    a, b, c = (pos[tri[:, k]] for k in range(3))
    gone = np.zeros(len(tri), bool)
    for name, middle, radius, _ in dry.ZONES:
        m = np.array(middle) / np.linalg.norm(middle)
        e = np.cross([0, 1, 0] if abs(m[1]) < 0.9 else [1, 0, 0], m)
        e /= np.linalg.norm(e)
        n = np.cross(m, e)
        step, reach = 25.0, 9000.0
        x = np.arange(-reach, reach + 1, step) / R
        gx, gy = np.meshgrid(x, x)
        p = m + gx[..., None] * e + gy[..., None] * n
        p /= np.linalg.norm(p, axis=-1, keepdims=True)
        low = ground.height(p) < 1.0
        area, count = ndimage.label(low)
        pit = area == area[len(x) // 2, len(x) // 2]
        assert pit[len(x) // 2, len(x) // 2] and low[len(x) // 2, len(x) // 2], name
        far = np.arccos(np.clip(p @ m, -1, 1)) * R
        assert far[pit].max() < radius, name + ': the pit reaches out of its zone'
        for k in range(1, count + 1):                       # small ponds inside the same zone
            if far[area == k].max() < radius:
                pit |= area == k
        to_pit = ndimage.distance_transform_edt(~pit) * step
        to_sea = ndimage.distance_transform_edt(~(low & ~pit)) * step
        near = (a + b + c) @ m > 3 * np.cos((reach - 1000) / R)
        ids = np.nonzero(near)[0]
        hit = np.zeros(len(ids), bool)
        sea = np.full(len(ids), 1e9)
        for u in np.linspace(0, 1, 13):
            for v in np.linspace(0, 1 - u, 13):
                q = a[ids] * (1 - u - v) + b[ids] * u + c[ids] * v
                q /= (q @ m)[:, None]
                ix = np.rint((q @ e * R + reach) / step).astype(int)
                iy = np.rint((q @ n * R + reach) / step).astype(int)
                ok = (ix >= 0) & (iy >= 0) & (ix < len(x)) & (iy < len(x))
                ix, iy = np.clip(ix, 0, len(x) - 1), np.clip(iy, 0, len(x) - 1)
                hit |= ok & (to_pit[iy, ix] < 250)
                sea = np.minimum(sea, np.where(ok, to_sea[iy, ix], 1e9))
        gone[ids[hit]] = True
        if loud:
            print('%s: %.1f km2 of pit, %d triangles left out, the nearest real sea is %.0f m from them' % (
                name, pit.sum() * step * step / 1e6, hit.sum(), sea[hit].min()))
        assert not hit.any() or sea[hit].min() > 300, 'a hole reaches into the sea'
    return gone


def string(s):
    b = s.encode()
    return bytes([len(b)]) + b


def pack(n):
    """A direction as the game stores it: x and y in 15 bits, the sign of z in one."""
    q = np.clip(np.rint((n[:, :2] * 0.5 + 0.5) * 32767), 0, 32767).astype(np.uint32)
    return (q[:, 0] | (n[:, 2] > 0).astype(np.uint32) << 15 | q[:, 1] << 16).astype('<u4').tobytes()


def model(name, pos, half, uv, tri, right):
    keep, new = np.unique(tri.ravel(), return_inverse=True)
    pos, half, uv, right, tri = pos[keep], half[keep], uv[keep], right[keep], new.reshape(-1, 3)
    x = right - pos * (right * pos).sum(1, keepdims=True)
    x /= np.linalg.norm(x, axis=1, keepdims=True)
    pictures = [('ColorMetalTexture', 'Textures\\GW\\Water\\%s_cm.dds' % SHEETS[name]), ('AlphamaskTexture', 'Textures\\GW\\Water\\%s_alphamask.dds' % SHEETS[name])]
    count, none = struct.pack('<i', len(pos)), struct.pack('<i', 0)
    part = struct.pack('<iii', 1, 1, tri.size) + tri.astype('<i4').tobytes() + b'\1' + string('GW_SeaSurface' if name == 'GW_SeaSphere' else name)
    part += struct.pack('<i', len(pictures)) + b''.join(string(k) + string(v) for k, v in pictures) + struct.pack('<i', 0) + string('CLOUD_LAYER')
    tags = [
        ('Dummies', none), ('Vertices', count + half.astype('<f2').tobytes()), ('Normals', count + pack(pos)),
        ('TexCoords0', count + uv.astype('<f2').tobytes()), ('Binormals', count + pack(np.cross(pos, x))), ('Tangents', count + pack(x)),
        ('TexCoords1', none), ('BlendIndices', none), ('BlendWeights', none), ('MeshParts', part),
        ('RescaleFactor', struct.pack('<f', 0.01)), ('UseChannelTextures', b'\0'),
        ('BoundingBox', struct.pack('<6f', -1, -1, -1, 1, 1, 1)), ('BoundingSphere', struct.pack('<4f', 0, 0, 0, 1)), ('SwapWindingOrder', b'\0'),
        ('Sections', none), ('ModelInfo', struct.pack('<2i3f', len(tri), len(pos), 2, 2, 2)),
        ('Animations', struct.pack('<14i', 0, 11, *range(11), 0)[:52]), ('Bones', none), ('BoneMapping', none),
        ('HavokCollisionGeometry', none), ('PatternScale', struct.pack('<f', 1.0)), ('LODs', none),
    ]
    head = string('Debug') + struct.pack('<i', 1) + string('Version:01157002')
    at = len(head) + 4 + sum(len(string(k)) + 4 for k, _ in tags)
    index, body = b'', b''
    for k, v in tags:
        index += string(k) + struct.pack('<i', at + len(body))
        body += string(k) + v
    return head + struct.pack('<i', len(tags)) + index + body


def read(data):
    """Corners (in planet radii), picture places and triangles of a finished model."""
    import make_sea
    m = make_sea.Mwm(data)
    v = np.frombuffer(m.body['Vertices'][4:], '<f2').reshape(-1, 4).astype(float)
    b = m.body['MeshParts']
    t = np.frombuffer(b[12:12 + 4 * struct.unpack_from('<i', b, 8)[0]], '<i4').reshape(-1, 3)
    return v[:, :3] * v[:, 3:], np.frombuffer(m.body['TexCoords0'][4:], '<f2').reshape(-1, 2).astype(float), t


def area(p, t):
    return np.linalg.norm(np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]), axis=1).sum() / 2 * R * R / 1e6


def check(files, planet, ground):
    """Reads the finished models back: a true ball, water everywhere it belongs, and no water where none belongs."""
    p, _, t = read(files['GW_SeaSphere'])
    r = np.linalg.norm(p, axis=1) * R - R
    print('tones: %d corners, %d triangles, %.1f MB; corners %.3f to %.3f m from the 0 m level' % (len(p), len(t), len(files['GW_SeaSphere']) / 1e6, r.min(), r.max()))
    a, b, c = (p[t[:, k]] for k in range(3))
    assert ((np.cross(b - a, c - a) * a).sum(1) < 0).all(), 'a triangle is the wrong way round'
    low = np.minimum.reduce([np.linalg.norm(a * (1 - u - w) + b * u + c * w, axis=1) for u in np.linspace(0, 1, 9) for w in np.linspace(0, 1 - u, 9)])
    print('lowest water %.2f m' % (low.min() * R - R))
    print('corners more than 0.1 m off: %d' % (np.abs(r - L.LEVEL) > 0.1).sum())
    assert np.abs(r - L.LEVEL).max() < 0.4 and (np.abs(r - L.LEVEL) > 0.1).mean() < 0.01 and low.min() * R - R > L.LEVEL - 1.7, 'not a true ball any more: the plugin floats things on a sphere'
    # a rim of the sheet may only lie inside the ground: over land or around a pit
    _, at = np.unique(p, axis=0, return_index=True, return_inverse=True)[1:]
    q = at.ravel()[t]
    e = np.sort(np.concatenate([q[:, [0, 1]], q[:, [1, 2]], q[:, [2, 0]]]), axis=1)
    e, times = np.unique(e, axis=0, return_counts=True)
    assert times.max() == 2, 'an edge with three triangles'
    first = np.unique(p, axis=0, return_index=True)[1]
    rim, bare = e[times == 1], 0
    for u in np.linspace(0, 1, 9):
        m = p[first[rim[:, 0]]] * (1 - u) + p[first[rim[:, 1]]] * u
        f = np.linalg.norm(m, axis=1)
        bare += (planet.height(m / f[:, None]) < f * R - R).sum()
    print('rim of the sheet: %d edges, %d of their %d places without ground above them' % (len(rim), bare, len(rim) * 9))
    assert bare == 0, 'the sea ends in the open'
    whole = area(p, t)
    parts = {}
    for n in ('GW_SeaWaves', 'GW_SeaCoast'):
        p2, uv, t2 = read(files[n])
        r = np.linalg.norm(p2, axis=1) * R - R
        parts[n] = area(p2, t2)
        print('%s: %d corners, %d triangles, %.1f MB; corners %.2f to %.2f m; picture places %.3f to %.3f' % (
            n, len(p2), len(t2), len(files[n]) / 1e6, r.min(), r.max(), uv.min(), uv.max()))
        tile = uv[t2] * ((2, 0) if n == 'GW_SeaWaves' else (0, L.STEPS))
        assert (tile.max(1) - np.floor(tile.min(1) + 1e-4) < 1 + 1e-4).all(), 'a triangle reaches into the next picture'
        # where pieces meet the waves have to run on: the same place in the tile, or its other end
        at, first, back = np.unique(p2, axis=0, return_index=True, return_inverse=True)
        place = uv * ((2, 1) if n == 'GW_SeaWaves' else (1, L.STEPS))
        jump = np.abs((place - place[first][back.ravel()] + 0.5) % 1 - 0.5).max(1) * 589
        print('   corners where the waves jump: %.2f %% by more than 0.3 m, %.2f %% by more than 1 m' % (100 * (jump > 0.3).mean(), 100 * (jump > 1).mean()))
        assert r.max() < L.LEVEL + LIFT + 0.3 and r.min() > L.LEVEL + LIFT - 2.2, 'a corner lies too high or too low'
    print('sea %.0f km2, waves on %.0f km2, coast on %.0f km2' % (whole, parts['GW_SeaWaves'], parts['GW_SeaCoast']))
    return whole, parts


def main():
    folder, out = sys.argv[1:3]
    start = time.time()

    def clock(what):
        print('%4.0f s  %s' % (time.time() - start, what), flush=True)

    ground, planet = dry.Ground(folder), L.Planet(folder)
    d, h = corners(L.LEVEL)
    at = h[..., :3] * h[..., 3:]
    high = corners(L.LEVEL + LIFT)[1]
    top_at = high[..., :3] * high[..., 3:]
    main_ = [shorter(d[s]) for s in range(6)]
    with ProcessPoolExecutor(4) as pool:
        seen = list(pool.map(look, [(folder, s, at[s], main_[s]) for s in range(6)]))
        clock('the water of all six sides looked at')
        tones, waves, coast = Sheet(), Sheet(), Sheet()
        jobs, count = [], np.zeros(3, int)
        for s, (depth, step) in enumerate(seen):
            top = np.full((CELLS, CELLS), -1e9)
            edge = np.full((CELLS, CELLS), -1e9)
            for v in range(FINE + 1):
                for u in range(FINE + 1):
                    k = np.s_[v:v + CELLS * FINE:FINE, u:u + CELLS * FINE:FINE]
                    top = np.maximum(top, depth[k][:CELLS, :CELLS])
                    edge = np.maximum(edge, np.where(depth[k][:CELLS, :CELLS] > -UNDER, step[k][:CELLS, :CELLS], -1e9))
            wet, deep = top > -1.5, edge < L.EDGE
            x0, y0 = L.tone_corner(s)
            r = np.array(L.SIDES[s][0], float) @ L.TURN.T
            calm = L.turning(s)
            for main_way, order in ((True, [[0, 1, 2], [0, 2, 3]]), (False, [[0, 1, 3], [1, 2, 3]])):
                j, i = np.nonzero(wet & (main_[s] == main_way))
                jj, ii = np.stack([j, j, j + 1, j + 1], 1), np.stack([i, i + 1, i + 1, i], 1)
                t = np.array(order)[:, ::-1]
                uv = np.stack([(x0 + L.TONE_X * ii) / L.TONES, (y0 + L.TONE_Y * jj) / L.TONES], -1)
                tones.cells(d[s, jj, ii], h[s, jj, ii], uv, t, r)
                k = deep[j, i]
                jj, ii = jj[k], ii[k]
                uv = np.stack([(calm[j[k], i[k]][:, None] + np.array([0, 1, 1, 0])) / 2, jj.astype(float)], -1)
                waves.cells(d[s, jj, ii], high[s, jj, ii], uv, t, r)
            jobs.append((depth, step, main_[s], [(j, i, warped((at[s, j, i], at[s, j, i + 1], at[s, j + 1, i + 1], at[s, j + 1, i])) < WARP)
                                                        for j, i in zip(*np.nonzero(wet & ~deep))]))
            count += (wet.sum(), (wet & deep).sum(), (wet & ~deep).sum())
        clock('cells with water %d, all deep %d, at a coast %d' % tuple(count))
        for s, found in enumerate(pool.map(pieces, jobs)):
            r = np.array(L.SIDES[s][0], float) @ L.TURN.T
            calm = L.turning(s)
            around = lambda j, i: [top_at[s, j, i], top_at[s, j, i + 1], top_at[s, j + 1, i + 1], top_at[s, j + 1, i]]
            places = [on_sheet(around(j, i), main_[s][j, i], v[:, 0], v[:, 1]) for j, i, _, v, _ in found]
            if not places:
                continue
            p = np.concatenate(places)
            q = nearest(p, 0.05, 0.05)
            corner = np.concatenate([np.isin(v, (0, 1)).all(1) for _, _, _, v, _ in found])
            n = 0
            for (j, i, k, v, t), c in zip(found, places):
                m = np.s_[n:n + len(v)]
                n += len(v)
                hh = q[m].copy()
                at_ = hh[:, :3] * hh[:, 3:] - c
                for w in np.nonzero(corner[m])[0]:                   # the cell's own corners stay exactly the same
                    hh[w], at_[w] = high[s, j + int(v[w, 1]), i + int(v[w, 0])], 0
                dd = c / np.linalg.norm(c, axis=1, keepdims=True)
                # On the edge of a cell both neighbours take the corner as lying right on it, although it is stored a metre or two
                # beside it: a jump of the waves there would show as a line, the small stretch does not.
                # The coarsest steps that a 16-bit float has anywhere in the pictures are used in all of them, so two pieces round alike.
                x, y = (np.rint(np.where(np.isin(v, (0, 1)), v, moved(around(j, i), main_[s][j, i], v, at_)) * (1024, 256)) / (1024, 256)).T
                if k == 0:
                    waves.add(dd, hh, np.stack([(calm[j, i] + np.clip(x, 0, 1)) / 2, y], 1), t, r)     # or a hair of the other tile shows
                else:
                    # from -0.5 to 0.5, where a 16-bit float has the finest steps
                    row = L.ROWS.index(L.STEPS - k)
                    row -= L.STEPS * (row >= L.STEPS // 2)
                    coast.add(dd, hh, np.stack([x, (row + np.clip(y, 0, 1)) / L.STEPS], 1), t, r)
    clock('coast cut')
    files = {}
    for name, sheet in (('GW_SeaSphere', tones), ('GW_SeaWaves', waves), ('GW_SeaCoast', coast)):
        pos, half, uv, tri, right = sheet.done()
        tri = tri[~over_pits(pos, tri, ground, name == 'GW_SeaSphere')]
        files[name] = model(name, pos, half, uv, tri, right)
        clock(name)
    check(files, planet, ground)
    os.makedirs(os.path.join(out, 'Models', 'GW'), exist_ok=True)
    for name, data in files.items():
        with open(os.path.join(out, 'Models', 'GW', name + '.mwm'), 'wb') as f:
            f.write(data)


if __name__ == '__main__':
    main()
