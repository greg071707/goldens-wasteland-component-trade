# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""The shape of the waves: one piece of windy sea that repeats exactly and slides along as a whole.

Everything that is drawn (models, pictures) and everything ships float on comes from this one pattern:

  * It repeats every CELL metres both ways, so a patch of waves can jump by whole cells and nobody can see it.
  * The whole pattern slides along +x at SPEED (the server moves it). A long wave with its crest across the wind really
    does that. A shorter wave only fits such a pattern when its crest stands at an angle: for a wave of length L that is
    cos(angle)^2 = L / LONGEST, the pattern behind every ship. About half of the small waves follow that rule; the rest
    are spread around the wind so the water does not look combed.
  * Crests are pointed and troughs are wide (Gerstner waves: the water also moves sideways, towards the crests).

Coordinates in metres: x = the way the waves go, y = up, z = x cross y.
"""
import numpy as np

CELL = 256.0
SPEED = 6.0                 # m/s
LONGEST = 80.0              # m
MESH_MIN = 11.0             # waves longer than this are in the models, shorter ones only in the pictures

# how high (1 = normal: crests about 1.5 m above the middle), how pointed
SIZES = {'calm': (0.33, 1.0), 'normal': (1.0, 1.0), 'storm': (1.9, 0.95)}

# The big waves: whole waves per cell along x and z, height in m, phase. The phases come from a search for a sea that is
# about equally rough everywhere, so no crest stands out and gives the repeating away.
SWELL = [
    (4, 0, .34, .52), (4, 1, .36, 1.79), (4, -1, .30, 1.36), (3, 1, .30, 1.75), (3, -1, .26, 4.96), (5, 1, .20, 5.58),
    (5, -1, .18, 2.0), (3, 0, .16, 3.48), (5, 2, .15, 1.12), (4, 2, .17, 5.03), (4, -2, .15, .73), (3, 2, .12, 5.52),
    (5, -2, .12, 2.23), (6, 1, .10, 2.34), (6, -2, .10, 1.21), (6, 3, .09, 3.27), (2, 1, .10, 2.2),
]
# the small waves: how steep they are (rms slope per octave) by the log2 of their length in metres
STEEP = ([-1.3, 0.0, 1.0, 2.0, 3.0, 4.0, 4.8, 5.4], [0.0, 0.045, 0.060, 0.068, 0.070, 0.066, 0.050, 0.0])


def grid(res):
    """Whole waves per cell (m along x, n along z) and the wave vectors, for a res x res picture (row = z, column = x)."""
    f = np.fft.fftfreq(res, 1.0 / res)
    n, m = np.meshgrid(f, f, indexing='ij')
    q = 2 * np.pi / CELL
    k = np.hypot(m, n) * q
    with np.errstate(divide='ignore'):
        lam = np.where(k > 0, 2 * np.pi / np.maximum(k, 1e-9), 1e9)
    return m.astype(int), n.astype(int), m * q, n * q, k, lam


def spectrum(size, res, seed=5):
    """Fourier picture of the height: complex amplitudes. The same waves at every resolution."""
    amp = SIZES[size][0]
    m, n, kx, kz, k, lam = grid(res)
    full = 1024
    rng = np.random.default_rng(seed)
    phase = rng.uniform(0, 2 * np.pi, (full, full))[n % full, m % full]
    luck = np.sqrt(-np.log(rng.uniform(1e-6, 1, (full, full))))[n % full, m % full]
    ok = (np.abs(m) < full // 2) & (np.abs(n) < full // 2) & (kx > 1e-9)
    kk = np.maximum(k, 1e-9)
    lg = np.log2(np.clip(lam, 0.01, 1e6))
    ang = np.arctan2(kz, kx)
    ship = np.minimum(np.arccos(np.sqrt(np.clip(lam / LONGEST, 0, 1))), np.radians(75))
    width = np.radians(np.interp(lg, [-1, 1, 3, 5, 6], [24, 20, 15, 12, 9]))
    along = 0.5 * np.exp(-0.5 * ((np.abs(ang) - ship) / width) ** 2) / (width * np.sqrt(2 * np.pi))
    around = np.cos(ang) ** 2 * 2 / np.pi
    spread = 0.5 * along + 0.5 * around             # adds up to 1 over the half circle
    steep = np.interp(lg, *STEEP)
    dk = (2 * np.pi / CELL) ** 2
    # slope^2 per octave = steep^2; an octave holds ln 2 * k^2 * dtheta of the wave plane
    a = np.sqrt(2 * steep ** 2 * spread * dk / (np.log(2) * kk ** 2)) / kk
    small = 0.45 + 0.55 * min(1.35, amp)            # ripples do not grow as much as the swell
    s = np.where(ok, a * np.where(lam > MESH_MIN, amp, small) * luck * np.exp(1j * phase), 0)
    for mm, nn, h, p in SWELL:
        s[nn % res, mm % res] += h * amp * np.exp(1j * p)
    return s


def fields(size, res, part='all'):
    """Height, sideways shift and slopes over one cell, each res x res (row = z, column = x).

    part: 'mesh' = only the waves that are in the models, 'fine' = only the ones that are not, 'all'.
    """
    m, n, kx, kz, k, lam = grid(res)
    s = spectrum(size, res)
    big = lam > MESH_MIN
    if part == 'mesh':
        s = np.where(big, s, 0)
    elif part == 'fine':
        s = np.where(big, 0, s)
    ch = np.where(big, SIZES[size][1], 0.4) * np.where(k > 0, 1 / np.maximum(k, 1e-9), 0)
    F = lambda a: np.fft.ifft2(a).real * res * res
    return {'h': F(s), 'dx': F(1j * kx * ch * s), 'dz': F(1j * kz * ch * s), 'hx': F(1j * kx * s), 'hz': F(1j * kz * s),
            'dxx': F(-kx * kx * ch * s), 'dzz': F(-kz * kz * ch * s), 'dxz': F(-kx * kz * ch * s)}


def normal(f):
    """Upward normals of the shifted surface."""
    tx = np.stack([1 + f['dxx'], f['hx'], f['dxz']], -1)
    tz = np.stack([f['dxz'], f['hz'], 1 + f['dzz']], -1)
    n = np.cross(tz, tx)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def squeeze(f):
    """How much the surface is pushed together: 1 = not at all, 0 = the crest is about to fold over."""
    return (1 + f['dxx']) * (1 + f['dzz']) - f['dxz'] ** 2


if __name__ == '__main__':
    for size in SIZES:
        f, g = fields(size, 512, 'mesh'), fields(size, 1024)
        n = normal(g)
        slope = lambda a: np.sqrt((a['hx'] ** 2 + a['hz'] ** 2).mean())
        print('%-7s height %.2f to %.2f m, rms %.2f; steepest %.0f deg, rms slope %.3f (models %.3f); squeeze min %.2f (models %.2f), 2%% below %.2f; sideways up to %.1f m' % (
            size, f['h'].min(), f['h'].max(), f['h'].std(), np.degrees(np.arccos(n[..., 1].min())), slope(g), slope(f), squeeze(g).min(), squeeze(f).min(),
            np.percentile(squeeze(g), 2), np.hypot(f['dx'], f['dz']).max()))
