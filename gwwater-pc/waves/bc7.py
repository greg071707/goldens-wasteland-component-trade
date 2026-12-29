# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Writes BC7 pictures (.dds) with nothing but numpy. Only BC7's mode 6 is used: one line of 16 colours per 4 x 4 block,
with alpha. That is a good fit for soft pictures like water, and every size level is written, checked and joined here.
"""
import struct

import numpy as np

WEIGHTS = np.array([0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64], np.int32)


def blocks(img):
    h, w, _ = img.shape
    return img.reshape(h // 4, 4, w // 4, 4, 4).transpose(0, 2, 1, 3, 4).reshape(-1, 16, 4)


def ends(e):
    """Endpoints as 7 bits per channel plus one shared last bit. The better of the two last bits is used."""
    best = None
    for p in (0, 1):
        q = np.clip(np.rint((e - p) / 2), 0, 127).astype(np.int32)
        err = ((q * 2 + p - e) ** 2 * [1, 1, 1, 1.5]).sum(1)
        if best is None:
            best = [q, np.full(len(e), p), err]
        else:
            b = err < best[2]
            best[0][b], best[1][b] = q[b], p
    return best[0], best[1]


def fit(px, a, b):
    qa, pa = ends(a)
    qb, pb = ends(b)
    ea, eb = qa * 2 + pa[:, None], qb * 2 + pb[:, None]
    pal = ((64 - WEIGHTS)[None, :, None] * ea[:, None] + WEIGHTS[None, :, None] * eb[:, None] + 32) >> 6      # n, 16, 4
    d = ((px[:, :, None, :] - pal[:, None]) ** 2).sum(-1)
    idx = d.argmin(-1)
    return qa, pa, qb, pb, idx, np.take_along_axis(d, idx[..., None], -1)[..., 0].sum(1)


def encode(img):
    """img: h x w x 4 bytes, h and w multiples of 4. Returns the blocks as bytes."""
    out = []
    allpx = blocks(img)
    for s in range(0, len(allpx), 32768):
        px = allpx[s:s + 32768].astype(np.float32)
        mean = px.mean(1, keepdims=True)
        c = px - mean
        cov = np.einsum('nki,nkj->nij', c, c)
        v = np.ones((len(px), 4), np.float32)
        for _ in range(8):                          # the main direction of the block's colours
            v = np.einsum('nij,nj->ni', cov, v) + 1e-6
            v /= np.linalg.norm(v, axis=1, keepdims=True)
        t = np.einsum('nki,ni->nk', c, v)
        a = np.clip(mean[:, 0] + v * t.min(1)[:, None], 0, 255)
        b = np.clip(mean[:, 0] + v * t.max(1)[:, None], 0, 255)
        r = list(fit(px, a, b))
        for _ in range(2):                          # better ends for the steps that were picked
            w = WEIGHTS[r[4]] / 64.0
            aa, bb, ab = ((1 - w) ** 2).sum(1), (w ** 2).sum(1), (w * (1 - w)).sum(1)
            pa, pb = np.einsum('nk,nki->ni', 1 - w, px), np.einsum('nk,nki->ni', w, px)
            det = aa * bb - ab * ab
            ok = det > 1e-3
            det = np.where(ok, det, 1)[:, None]
            na = np.where(ok[:, None], (bb[:, None] * pa - ab[:, None] * pb) / det, a)
            nb = np.where(ok[:, None], (aa[:, None] * pb - ab[:, None] * pa) / det, b)
            n = fit(px, np.clip(na, 0, 255), np.clip(nb, 0, 255))
            better = n[5] < r[5]
            for k in range(6):
                r[k][better] = n[k][better]
        qa, pa, qb, pb, idx, _ = r
        swap = idx[:, 0] > 7                         # the first step is stored without its top bit
        idx = np.where(swap[:, None], 15 - idx, idx).astype(np.uint64)
        qa, qb = np.where(swap[:, None], qb, qa).astype(np.uint64), np.where(swap[:, None], qa, qb).astype(np.uint64)
        pa, pb = np.where(swap, pb, pa).astype(np.uint64), np.where(swap, pa, pb).astype(np.uint64)
        lo = np.full(len(px), 1 << 6, np.uint64)
        at = 7
        for ch in range(4):
            for q in (qa, qb):
                lo |= q[:, ch] << np.uint64(at)
                at += 7
        lo |= pa << np.uint64(63)
        hi = pb | idx[:, 0] << np.uint64(1)
        at = 4
        for k in range(1, 16):
            hi |= idx[:, k] << np.uint64(at)
            at += 4
        out.append(np.stack([lo, hi], 1).astype('<u8').tobytes())
    return b''.join(out)


def dds(levels, srgb, pool=None):
    """levels: h x w x 4 byte pictures from large to small (down to 1 x 1). Returns the .dds file. pool: works on strips at once."""
    h, w = levels[0].shape[:2]
    head = struct.pack('<4s7I44x', b'DDS ', 124, 0xA1007, h, w, max(1, w // 4) * max(1, h // 4) * 16, 0, len(levels))
    head += struct.pack('<2I4s5I', 32, 4, b'DX10', 0, 0, 0, 0, 0) + struct.pack('<5I', 0x401008, 0, 0, 0, 0)
    head += struct.pack('<5I', 99 if srgb else 98, 3, 0, 1, 0)
    body = []
    for im in levels:
        hh, ww = im.shape[:2]
        if hh % 4 or ww % 4:
            im = np.tile(im, (4 // hh if hh < 4 else 1, 4 // ww if ww < 4 else 1, 1))
        body += (pool.map if pool else map)(encode, [im[r:r + 256] for r in range(0, im.shape[0], 256)])
    return head + b''.join(body)


def read(data, level=0):
    """One size level back as a picture (needs Pillow)."""
    import io
    from PIL import Image
    h, w = struct.unpack_from('<2I', data, 12)
    o = 148
    for _ in range(level):
        o += max(1, w // 4) * max(1, h // 4) * 16
        w, h = max(1, w // 2), max(1, h // 2)
    size = max(1, w // 4) * max(1, h // 4) * 16
    head = bytearray(data[:148])
    struct.pack_into('<2I', head, 12, max(4, h), max(4, w))
    struct.pack_into('<I', head, 28, 1)
    return np.asarray(Image.open(io.BytesIO(bytes(head) + data[o:o + size])).convert('RGBA'))[:h, :w]
