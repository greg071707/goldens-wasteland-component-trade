# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the round sea of the planet mod: one smooth ball of small triangles.

usage: python -I make_round_sea.py <planetdata folder> <out GW_SeaSphere.mwm>

The old sea was the game's cloud ball: 4,000 flat plates of up to 5.9 km. Their edges were a hard line on the water, and
between them the sea lay up to 149 m too low, which laid bare sea bed on every beach. This one is a cube blown up to a
ball, 160 cells along every edge. Between two corners the water is never more than 1.5 m lower than a perfect ball, and
the GwWater plugin sees that and floats everything on a plain sphere.

LEVEL: the water lies this far from the 0 m of the height maps. The moving waves (gwwater-pc/waves) lie on top of it, and
the middle of normal waves is 2.48 m higher, so with waves the sea is at 0 m.

Picture coordinates: one tile per cell, so all of them are small whole numbers, which a 16-bit float holds exactly. Where
two sides of the cube meet, the tiles of one side are turned by a quarter; the picture (paint_round_sea.py) looks the
same after a quarter turn, so no seam can be seen anywhere.

Over the planet's three dry pits the sea has holes: whole triangles are left out. The land around each pit is more than
2 km wide, so the edges of the holes are always inside the ground.
"""
import os
import struct
import sys

import numpy as np
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import find_dry_cuts as dry  # noqa: E402

R = 60000.0
CELLS = 160
LEVEL = -2.5
PICTURES = [('ColorMetalTexture', 'Textures\\GW\\Water\\GW_Sea_cm.dds'), ('AlphamaskTexture', 'Textures\\GW\\Water\\GW_Sea_alphamask.dds')]
# the six sides: right, up, out. right x up = out for all of them, so a side is never mirrored
SIDES = [((0, 0, -1), (0, 1, 0), (1, 0, 0)), ((0, 0, 1), (0, 1, 0), (-1, 0, 0)), ((1, 0, 0), (0, 0, -1), (0, 1, 0)),
         ((1, 0, 0), (0, 0, 1), (0, -1, 0)), ((1, 0, 0), (0, 1, 0), (0, 0, 1)), ((-1, 0, 0), (0, 1, 0), (0, 0, -1))]


def stored(p):
    """The game keeps x, y, z and a common factor as 16-bit floats. With the factor 1 a corner is up to 15 m off. Here every
    factor from 1 to 2 is tried and the one that puts the corner nearest to its height above the planet's middle is kept."""
    want = np.linalg.norm(p, axis=1)
    factors = (1 + np.arange(1024) / 1024.0)
    best, out = np.full(len(p), np.inf), np.zeros((len(p), 4), '<f2')
    for w in factors:
        q = (p / w).astype(np.float16).astype(np.float64)
        d = q * w
        err = np.abs(np.linalg.norm(d, axis=1) - want) + 0.002 * np.linalg.norm(d - p, axis=1)
        k = err < best
        best[k] = err[k]
        out[k, :3] = q[k]
        out[k, 3] = w
    return out


def ball():
    a = np.tan(np.linspace(-1, 1, CELLS + 1) * np.pi / 4)
    j, i = np.meshgrid(np.arange(CELLS + 1), np.arange(CELLS + 1), indexing='ij')
    i, j = i.ravel(), j.ravel()
    pos, uv, tri, right = [], [], [], []
    k = (np.arange(CELLS)[:, None] * (CELLS + 1) + np.arange(CELLS)[None]).ravel()
    for n, (r, u, o) in enumerate(SIDES):
        r, u, o = (np.array(v, float) for v in (r, u, o))
        assert np.allclose(np.cross(r, u), o)
        p = o + a[i][:, None] * r + a[j][:, None] * u
        pos.append(p / np.linalg.norm(p, axis=1, keepdims=True))
        right.append(np.broadcast_to(r, p.shape))
        uv.append(np.stack([i, j], 1).astype(float))
        a0, b0, c0, d0 = k, k + 1, k + CELLS + 2, k + CELLS + 1
        # the shorter diagonal of every cell
        q = pos[-1]
        ac = np.linalg.norm(q[a0] - q[c0], axis=1) <= np.linalg.norm(q[b0] - q[d0], axis=1)
        one = np.where(ac[:, None], np.stack([a0, b0, c0], 1), np.stack([a0, b0, d0], 1))
        two = np.where(ac[:, None], np.stack([a0, c0, d0], 1), np.stack([b0, c0, d0], 1))
        # turned like the game's own ball: (b-a) x (c-a) points inward
        tri.append(np.stack([one, two], 1).reshape(-1, 3)[:, ::-1] + n * (CELLS + 1) ** 2)
    pos = np.concatenate(pos)
    # corners on the cube's edges belong to two or three sides: they must be stored exactly alike
    _, first, back = np.unique(np.round(pos * 1e7).astype(np.int64), axis=0, return_index=True, return_inverse=True)
    one = stored(pos[first] * (1 + LEVEL / R))
    return pos, one[back.ravel()], np.concatenate(uv), np.concatenate(tri), np.concatenate(right)


def over_pits(pos, tri, planetdata):
    ground = dry.Ground(planetdata)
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
        print('%s: %.1f km2 of pit, %d triangles left out, the nearest real sea is %.0f m from them' % (
            name, pit.sum() * step * step / 1e6, hit.sum(), sea[hit].min()))
        assert sea[hit].min() > 300, 'a hole reaches into the sea'
    return gone


def string(s):
    b = s.encode()
    return bytes([len(b)]) + b


def pack(n):
    """A direction as the game stores it: x and y in 15 bits, the sign of z in one."""
    q = np.clip(np.rint((n[:, :2] * 0.5 + 0.5) * 32767), 0, 32767).astype(np.uint32)
    return (q[:, 0] | (n[:, 2] > 0).astype(np.uint32) << 15 | q[:, 1] << 16).astype('<u4').tobytes()


def model(pos, half, uv, tri, right):
    keep, new = np.unique(tri.ravel(), return_inverse=True)
    pos, half, uv, right, tri = pos[keep], half[keep], uv[keep], right[keep], new.reshape(-1, 3)
    x = right - pos * (right * pos).sum(1, keepdims=True)
    x /= np.linalg.norm(x, axis=1, keepdims=True)
    count, none = struct.pack('<i', len(pos)), struct.pack('<i', 0)
    part = struct.pack('<iii', 1, 1, tri.size) + tri.astype('<i4').tobytes() + b'\1' + string('GW_SeaSurface')
    part += struct.pack('<i', len(PICTURES)) + b''.join(string(k) + string(v) for k, v in PICTURES) + struct.pack('<i', 0) + string('CLOUD_LAYER')
    tags = [
        ('Dummies', none), ('Vertices', count + half.tobytes()), ('Normals', count + pack(pos)),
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


def check(data):
    import make_sea
    m = make_sea.Mwm(data)
    v = np.frombuffer(m.body['Vertices'][4:], '<f2').reshape(-1, 4).astype(float)
    p = v[:, :3] * v[:, 3:]
    b = m.body['MeshParts']
    t = np.frombuffer(b[12:12 + 4 * struct.unpack_from('<i', b, 8)[0]], '<i4').reshape(-1, 3)
    r = np.linalg.norm(p, axis=1) * R - R
    print('%d vertices, %d triangles, %.1f MB' % (len(p), len(t), len(data) / 1e6))
    print('corners %.3f to %.3f m from the 0 m level' % (r.min(), r.max()))
    a, b, c = (p[t[:, k]] for k in range(3))
    n = np.cross(b - a, c - a)
    size = np.linalg.norm(n, axis=1) / 2
    assert ((n * a).sum(1) < 0).all(), 'a triangle is the wrong way round'
    # the lowest point of a flat triangle is the one nearest to the planet's middle
    low = np.minimum.reduce([np.linalg.norm(a * (1 - u - w) + b * u + c * w, axis=1) for u in np.linspace(0, 1, 9) for w in np.linspace(0, 1 - u, 9)])
    print('lowest water %.2f m, triangles %.2f to %.2f km2' % (low.min() * R - R, size.min() * R * R / 1e6, size.max() * R * R / 1e6))
    # no gaps: outside the holes every edge has exactly two triangles, corner for corner the same
    _, at = np.unique(p, axis=0, return_inverse=True)
    q = at.ravel()[t]
    e = np.sort(np.concatenate([q[:, [0, 1]], q[:, [1, 2]], q[:, [2, 0]]]), axis=1)
    _, times = np.unique(e, axis=0, return_counts=True)
    print('edges with one triangle (around the three holes): %d, with more than two: %d' % ((times == 1).sum(), (times > 2).sum()))
    return (times == 1).sum()


def main():
    pos, half, uv, tri, right = ball()
    data = model(pos, half, uv, tri, right)
    assert check(data) == 0, 'the ball has gaps'
    tri = tri[~over_pits(pos, tri, sys.argv[1])]
    data = model(pos, half, uv, tri, right)
    check(data)
    with open(sys.argv[2], 'wb') as f:
        f.write(data)


if __name__ == '__main__':
    main()
