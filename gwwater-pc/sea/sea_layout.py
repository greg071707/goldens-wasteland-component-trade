# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""What the tool that builds the sea (make_round_sea.py) and the one that paints it (paint_round_sea.py) both need to know.

The sea is a cube blown up to a ball, 160 cells along every edge, drawn as three sheets that lie in the same place:
  tones  one picture of the whole planet: how the water looks from far away. Sand in the shallows, then green, then dark
  waves  running waves over deep water, one tile per cell
  coast  the same waves in sixteen steps from sand to deep water, cut along the lines of equal colour
The waves vanish by themselves where they would be smaller than a few pixels, and the tones stay.

The cube is turned (TURN) so that the lines where the waves change their direction lie on land as far as possible.
"""
import os
import re

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates

R = 60000.0
CELLS = 160
LEVEL = -2.5                                     # the water lies this far from the 0 m of the height maps
LOW, HIGH = -1800.0, 3700.0                      # what black and white of the height maps mean
TURN = np.linalg.qr(np.array([[0.80613444, -0.03632339, 0.59061652], [0.45471886, 0.67672535, -0.57902812], [-0.37865291, 0.73533898, 0.56204854]]))[0]
TURN = TURN * np.sign((TURN * [[0.80613444, -0.03632339, 0.59061652], [0.45471886, 0.67672535, -0.57902812], [-0.37865291, 0.73533898, 0.56204854]]).sum(0))
# the six sides: right, up, out; right x up = out. Around the ring the waves run on from side to side. The top goes on
# from the second side and the bottom from the last one; at their other three edges the waves turn.
SIDES = [((0, 0, -1), (0, 1, 0), (1, 0, 0)), ((0, 0, 1), (0, 1, 0), (-1, 0, 0)), ((0, 0, 1), (1, 0, 0), (0, 1, 0)),
         ((-1, 0, 0), (0, 0, -1), (0, -1, 0)), ((1, 0, 0), (0, 1, 0), (0, 0, 1)), ((-1, 0, 0), (0, 1, 0), (0, 0, -1))]
TOP, BOTTOM, TOP_FITS, BOTTOM_FITS = 2, 3, 1, 5

# ---- colours, as the light that reaches the eye by day divided by 15 (what the game multiplies a cloud with)
DEEP = np.array((0.0210, 0.0325, 0.0470))        # Heavy weather: steel blue, almost no light comes back from the deep
WET = 0.42                                       # wet sand is darker than dry sand
CLEAR = np.array((1.3, 0.75, 0.85))              # how fast red, green and blue get lost with every metre of depth
SAND = np.array((0.2315, 0.1843, 0.1166))        # GW_ShoreGravel, three quarters of all shores
LUMA = np.array((0.2126, 0.7152, 0.0722))
STEPS = 16                                       # colour steps between sand and deep water, 6 % each: too little to see a line
EDGE = 0.03                                      # below this the water counts as deep: the step to deep water is as small as all others

# ---- places in the pictures
TONES = 4096                                     # px, the tones: 3 x 2 sides, 8 x 12 px for a cell
TONE_X, TONE_Y = 8, 12
WAVES = (2, 1)                                   # tiles beside and above each other: plain waves, calm waves
ROWS = [*range(0, STEPS, 2), *range(STEPS - 1, 0, -2)]     # the sixteen steps one below the other, 0 = at the beach. The game
                                                 # mixes in a little of the row above and below at the edge of a cell, so
                                                 # neighbours are never more than two steps apart, the last and the first included
GRID = 128                                       # cuts lie on this fine a grid in a cell: every picture place is then exact in
                                                 # a 16-bit float, and the waves run on over a cut without a jump
PATCHY = 0.035                                   # the lines of equal colour wander this much, in steps from 0 to 1: a long
                                                 # straight line is easy to see, a wandering one is not


def tone_corner(side):
    """Where a side of the cube starts in the picture of the tones, in px. Even numbers, so 16-bit floats hold them."""
    return 42 + (side % 3) * 1364, 64 + (side // 3) * 2048


def colour(depth, ground=SAND):
    """Water over this ground, by depth in metres."""
    s = np.asarray(ground) * WET
    return DEEP + (s - DEEP) * np.exp(-CLEAR * np.maximum(np.asarray(depth, float), 0)[..., None])


def step_of(c):
    """How far a colour is from deep water, on an even scale for the eye: 0 = deep, 1 = wet sand at the waterline."""
    top, low = np.log(SAND * WET @ LUMA), np.log(DEEP @ LUMA)
    return (np.log(np.maximum(c @ LUMA, 1e-6)) - low) / (top - low)


def depth_of(step):
    """The depth over sand where the water has this step."""
    d = np.linspace(0, 40, 40001)
    return float(np.interp(-step, -step_of(colour(d)), d))


LIMITS = [EDGE + (1 - EDGE) * k / STEPS for k in range(STEPS)]      # between deep, the outermost step, ... and the beach


class Planet:
    """Heights and ground of the planet, from its own maps."""
    FACES = ((2, False, 'front', (-1, 0), (-1, 1)), (2, True, 'back', (1, 0), (-1, 1)), (0, True, 'left', (-1, 2), (-1, 1)),
             (0, False, 'right', (1, 2), (-1, 1)), (1, True, 'up', (-1, 0), (-1, 2)), (1, False, 'down', (1, 0), (-1, 2)))

    def __init__(self, folder):
        d = os.path.join(folder, 'Data', 'PlanetDataFiles', 'GWWastelandS4')
        names = [f[2] for f in self.FACES]
        self.h = {n: np.asarray(Image.open(os.path.join(d, n + '.png'))).astype(np.float32) / 65535 * (HIGH - LOW) + LOW for n in names}
        self.m = {n: np.asarray(Image.open(os.path.join(d, n + '_mat.png')))[..., 0] for n in names}
        self.look = self.colours(os.path.join(folder, 'Data'))

    @staticmethod
    def colours(data):
        """The colour of every kind of ground, the one the game shows from far away."""
        def text(name):
            with open(os.path.join(data, name), encoding='utf-8-sig') as f:
                return f.read()
        far = {}
        for one in text('GW_VoxelMaterials.sbc').split('</VoxelMaterial>'):
            name, c = re.search(r'<SubtypeId>(\w+)</SubtypeId>', one), re.search(r'<Far3Color>\s*<X>([\d.]+)</X>\s*<Y>([\d.]+)</Y>\s*<Z>([\d.]+)</Z>', one)
            if name and c:
                far[name[1]] = [float(v) for v in c.groups()]
        look = np.tile(SAND, (256, 1))
        for name, value in re.findall(r'<Material Material="(\w+)" Value="(\d+)"', text('GW_PlanetGeneratorDefinitions.sbc')):
            if name in far:
                look[int(value)] = far[name]
        return look

    def each(self, p):
        a = np.abs(p)
        k = a.argmax(-1)
        for axis, plus, face, u, v in self.FACES:
            m = (k == axis) & ((p[..., axis] > 0) == plus)
            if m.any():
                q, s = a[..., axis][m], self.h[face].shape[0] - 1
                yield face, m, (u[0] * p[..., u[1]][m] / q + 1) / 2 * s, (v[0] * p[..., v[1]][m] / q + 1) / 2 * s

    def height(self, p):
        """Metres above the planet's 0 m under these directions, smooth between the pixels as in the game."""
        out = np.zeros(p.shape[:-1], np.float32)
        for face, m, x, y in self.each(p):
            out[m] = map_coordinates(self.h[face], [y, x], order=3, mode='nearest')
        return out

    def ground(self, p):
        """Colour of the ground."""
        out = np.zeros(p.shape[:-1] + (3,), np.float32)
        for face, m, x, y in self.each(p):
            s = self.m[face].shape[0] - 1
            out[m] = self.look[self.m[face][np.clip(np.rint(y).astype(int), 0, s), np.clip(np.rint(x).astype(int), 0, s)]]
        return out


def directions(side, i, j):
    """Directions of places on a side, in cells (0 to 160; a little more runs on over the edge)."""
    r, u, o = (np.array(v, float) for v in SIDES[side])
    a, b = np.tan((np.asarray(i) / (CELLS / 2) - 1) * np.pi / 4), np.tan((np.asarray(j) / (CELLS / 2) - 1) * np.pi / 4)
    p = (o + a[..., None] * r + b[..., None] * u) @ TURN.T
    return p / np.linalg.norm(p, axis=-1, keepdims=True)


def sag(side, i, j):
    """How far the flat triangles of the sea lie below a true ball, in metres."""
    ci, cj = (np.clip(np.floor(q).astype(int), 0, CELLS - 1) for q in (i, j))
    x, y = i - ci, j - cj
    g = np.arange(CELLS + 1.0)
    c = directions(side, *np.meshgrid(g, g))                       # [j, i]
    a, b, d, e = c[cj, ci], c[cj, ci + 1], c[cj + 1, ci + 1], c[cj + 1, ci]
    main = np.linalg.norm(a - d, axis=-1) <= np.linalg.norm(b - e, axis=-1)
    p = np.where(main[..., None],
                 np.where((x >= y)[..., None], a * (1 - x)[..., None] + b * (x - y)[..., None] + d * y[..., None],
                          a * (1 - y)[..., None] + e * (y - x)[..., None] + d * x[..., None]),
                 np.where((x + y <= 1)[..., None], a * (1 - x - y)[..., None] + b * x[..., None] + e * y[..., None],
                          d * (x + y - 1)[..., None] + e * (1 - x)[..., None] + b * (1 - y)[..., None]))
    return R * (1 - np.linalg.norm(p, axis=-1))


def patches(p):
    """Darker and lighter patches of water in these directions, 90 to 170 m wide, never more than PATCHY."""
    v, rng = np.zeros(p.shape[:-1]), np.random.default_rng(23)
    for metres, much in ((170, 0.62), (90, 0.5)):
        n = 64
        v += much * map_coordinates(rng.normal(size=(n, n, n)).astype(np.float32), [p[..., q] * R / metres for q in range(3)], order=1, mode='grid-wrap')
    return PATCHY * np.clip(v / 0.75, -1, 1)


def smooth_ground(planet, side, per=8, pad=5):
    """The colour of the sea bed near the shore as a soft map, a few cells over the edges; land takes the colour of the beach
    before it, so the first metres of water have no hard change where the ground does."""
    n = (CELLS + 2 * pad) * per
    g = (np.arange(n) + 0.5) / per - pad
    p = directions(side, *np.meshgrid(g, g))
    h, c = planet.height(p), planet.ground(p)
    sea = (h < LEVEL + 1).astype(np.float32)
    out, left = np.zeros(c.shape, np.float32), np.ones(sea.shape, np.float32)
    for wide in (2.5, 10, 40):
        w = gaussian_filter(sea, wide) + 1e-6
        s = np.stack([gaussian_filter(c[..., q] * sea, wide) / w for q in range(3)], -1)
        m = np.clip(w * 8, 0, 1) * left
        out += s * m[..., None]
        left -= m
    return out + SAND.astype(np.float32) * left[..., None]


def ground_at(soft, i, j, per=8, pad=5):
    at = [(np.asarray(j) + pad) * per - 0.5, (np.asarray(i) + pad) * per - 0.5]
    return np.stack([map_coordinates(soft[..., q], at, order=1, mode='nearest') for q in range(3)], -1)


def water(planet, side, i, j, soft):
    """Depth and colour of the water at places on a side."""
    p = directions(side, i, j)
    depth = LEVEL - sag(side, np.clip(i, 0, CELLS), np.clip(j, 0, CELLS)) - planet.height(p)
    return depth, colour(depth, ground_at(soft, i, j))


def turning(side):
    """Cells beside a line where the waves change their direction: [row, column]."""
    m = np.zeros((CELLS, CELLS), bool)
    if side == TOP or side == BOTTOM:
        fits = SIDES[TOP_FITS if side == TOP else BOTTOM_FITS][2]
        for v, sl in ((np.array(SIDES[side][0]), np.s_[:, -1]), (-np.array(SIDES[side][0]), np.s_[:, 0]),
                      (np.array(SIDES[side][1]), np.s_[-1, :]), (-np.array(SIDES[side][1]), np.s_[0, :])):
            if tuple(v) != tuple(fits):
                m[sl] = True
    else:
        if side != TOP_FITS:
            m[-1, :] = True
        if side != BOTTOM_FITS:
            m[0, :] = True
    return m
