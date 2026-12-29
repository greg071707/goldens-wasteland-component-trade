# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Writes the waves as game files into the Ballast Tank mod.

usage: python build.py <mod folder> [style] [picture size]
  Models/GW/GW_Wave_<size>.mwm, GW_WaveFar_<size>.mwm      the patch of real waves, and the sea around it
  Textures/GW/Waves/GW_Wave_<size>_{cm,ng,add,far_ng}.dds
  Data/GW_Waves.sbc                                        one hidden block per model; the server plugin places them

The blocks can't be built, bumped into or saved. A mod with these files alone changes nothing: without the plugin no
wave ever appears.
"""
import os
import struct
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bc7           # noqa: E402
import mesh as M     # noqa: E402
import paint as A    # noqa: E402
import pattern as P  # noqa: E402

NAMES = {'calm': 'Calm', 'normal': 'Normal', 'storm': 'Storm'}
PICTURES = 'Textures\\GW\\Waves\\'
# The block itself hangs this far (m) under its waves, inside the rock below the deepest sea floor (1,086 m): nobody can
# shoot, drill or bump into it there. The server plugin reads this number from the block.
UNDER = 1250


def string(s):
    b = s.encode()
    assert len(b) < 128
    return bytes([len(b)]) + b


def pack(n, up=None):
    """The game stores a direction as x and y in 15 bits and the sign of z. For flat water z is near 0, where that is
    not very exact, so the best of the neighbouring values is used."""
    n = np.asarray(n, float)
    base = np.floor((n[:, :2] * 0.5 + 0.5) * 32767)
    best, err = None, None
    for i in (0, 1):
        for j in (-1, 0, 1, 2):
            q = np.clip(base + [i, j], 0, 32767)
            v = q / 32767 * 2 - 1
            z = np.sqrt(np.maximum(0, 1 - (v ** 2).sum(1))) * np.where(n[:, 2] > 0, 1, -1)
            e = ((v - n[:, :2]) ** 2).sum(1) + (z - n[:, 2]) ** 2
            if best is None:
                best, err = q.copy(), e.copy()
            else:
                b = e < err
                best[b], err[b] = q[b], e[b]
    a = best.astype(np.uint32)
    return (a[:, 0] | (n[:, 2] > 0).astype(np.uint32) << 15 | a[:, 1] << 16).astype('<u4').tobytes()


def model(m, name, normals):
    p, n, uv, t = m['p'], m['n'], m['uv'], m['t']
    assert len(p) < 65536
    x = np.array([1.0, 0, 0]) - n * n[:, :1]
    x /= np.linalg.norm(x, axis=1, keepdims=True)
    z = np.cross(x, n)
    count = struct.pack('<i', len(p))
    size = p.max(0) - p.min(0)
    middle = (p.max(0) + p.min(0)) / 2
    part = struct.pack('<iii', 1, 1000 + sum(map(ord, name)), t.size) + t.astype('<i4').tobytes() + b'\1' + string(name)
    tex = [('ColorMetalTexture', name + '_cm.dds'), ('NormalGlossTexture', normals), ('AddMapsTexture', name + '_add.dds')]
    part += struct.pack('<i', 3) + b''.join(string(k) + string(PICTURES + v) for k, v in tex) + struct.pack('<i', 0) + string('MESH')
    none = struct.pack('<i', 0)
    tags = [
        ('Dummies', none), ('Vertices', count + np.concatenate([p, np.ones((len(p), 1))], 1).astype('<f2').tobytes()),
        ('Normals', count + pack(n)), ('TexCoords0', count + uv.astype('<f2').tobytes()), ('Binormals', count + pack(z)),
        ('Tangents', count + pack(x)), ('TexCoords1', none), ('BlendIndices', none), ('BlendWeights', none), ('MeshParts', part),
        ('RescaleFactor', struct.pack('<f', 0.01)), ('UseChannelTextures', b'\0'),
        ('BoundingBox', struct.pack('<6f', *p.min(0), *p.max(0))),
        ('BoundingSphere', struct.pack('<4f', *middle, np.linalg.norm(p - middle, axis=1).max())), ('SwapWindingOrder', b'\0'),
        ('Sections', none), ('ModelInfo', struct.pack('<2i3f', len(t), len(p), *size)),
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


def paint(args):
    size, style, res, out = args
    name = 'GW_Wave_' + NAMES[size]
    m = A.masks(size, res)
    near = A.pictures(m, style, 'fine', ('cm', 'ng'))
    # the far sea is seen from 340 m and more, and the glow has no fine detail: smaller pictures will do
    far = A.pictures(m, style, 'all', ('ng', 'add'))
    files = {'_cm': (near['cm'], True), '_ng': (near['ng'], False), '_far_ng': (far['ng'][1:], False), '_add': (far['add'][2:], True)}
    done = []
    for k, (levels, colour) in files.items():
        data = bc7.dds(levels, colour)
        with open(os.path.join(out, name + k + '.dds'), 'wb') as o:
            o.write(data)
        # what was written must look like what was meant, at every size: a dark small size once turned the sea black
        worst = 0
        for i, want in enumerate(levels):
            got = bc7.read(data, i).astype(float)
            worst = max(worst, np.abs(got.reshape(-1, 4).mean(0) - want.reshape(-1, 4).mean(0)).max())
        assert worst < 6, (name + k, worst)
        done.append('%s%s.dds %d levels, %.2f MB, mean colour within %.1f' % (name, k, len(levels), len(data) / 2 ** 20, worst))
    return done


BLOCK = '''    <Definition>
      <Id>
        <TypeId>CubeBlock</TypeId>
        <SubtypeId>{id}</SubtypeId>
      </Id>
      <DisplayName>{title}</DisplayName>
      <Icon>Textures\\GUI\\Icons\\GW_BallastTankGroup.dds</Icon>
      <Description>Part of the moving sea on Golden's Wasteland. Placed by the server, can't be built.</Description>
      <Public>false</Public>
      <GuiVisible>false</GuiVisible>
      <CubeSize>Large</CubeSize>
      <BlockTopology>TriangleMesh</BlockTopology>
      <Size x="1" y="1" z="1" />
      <ModelOffset x="0" y="{under}" z="0" />
      <Model>Models\\GW\\{id}.mwm</Model>
      <HasPhysics>false</HasPhysics>
      <IsStandAlone>true</IsStandAlone>
      <Components>
        <Component Subtype="Construction" Count="1" />
      </Components>
      <CriticalComponent Subtype="Construction" Index="0" />
      <EdgeType>Light</EdgeType>
      <BuildTimeSeconds>1</BuildTimeSeconds>
      <PCU>1</PCU>
      <IsAirTight>false</IsAirTight>
      <PlaceDecals>false</PlaceDecals>
    </Definition>
'''


def main():
    mod = sys.argv[1]
    style = sys.argv[2] if len(sys.argv) > 2 else A.LIVE
    res = int(sys.argv[3]) if len(sys.argv) > 3 else 2048
    pics, models, data = (os.path.join(mod, *d) for d in (('Textures', 'GW', 'Waves'), ('Models', 'GW'), ('Data',)))
    for d in (pics, models, data):
        os.makedirs(d, exist_ok=True)
    blocks = ''
    sheet = M.sheet()
    for size, n in NAMES.items():
        near, far = 'GW_Wave_' + n, 'GW_WaveFar_' + n
        for id_, m, ng in ((near, M.patch(size), '_ng.dds'), (far, sheet, '_far_ng.dds')):
            with open(os.path.join(models, id_ + '.mwm'), 'wb') as o:
                o.write(model(m, near, near + ng))
            print('%s.mwm %d triangles' % (id_, len(m['t'])))
        blocks += BLOCK.format(id=near, title='Waves (%s)' % n.lower(), under=UNDER) + \
            BLOCK.format(id=far, title='Far sea (%s)' % n.lower(), under=UNDER)
    with open(os.path.join(data, 'GW_Waves.sbc'), 'w', newline='\r\n') as o:
        o.write('<?xml version="1.0" encoding="utf-8"?>\n<!-- Made by gwwater-pc/waves/build.py. Look: %s. -->\n'
                '<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">\n  <CubeBlocks>\n%s  </CubeBlocks>\n</Definitions>\n'
                % (A.STYLES[style]['name'], blocks))
    with ProcessPoolExecutor(min(3, os.cpu_count())) as ex:
        for lines in ex.map(paint, [(s, style, res, pics) for s in NAMES]):
            print('\n'.join(lines))


if __name__ == '__main__':
    main()
