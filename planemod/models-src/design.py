#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""GW Plane Parts models: decorative propellers, helicopter rotors, jet engines and a lift fan, small and large grid.

    python3 design.py <gwm out dir> [--icons <icon dir>] [--preview <png dir>]

Every block is a thruster-type block in the game (that is what makes the spinning part follow the throttle), but the
mod gives it no real force. Each block has two models:
  GWDeco_<name>.mwm        the fixed part (nacelle, mast, gearbox, duct) with a subpart_Propeller dummy
  GWDeco_<name>_Rotor.mwm  the part that spins (blades, fan, spinner); the game spins it round its own Z axis
plus 3 build-stage models.

Space Engineers model space: +X right, +Y up, -Z forward (the block's front). Thrusters blow air/flame out of the
front (-Z) and push the ship towards +Z. So for a nose propeller the blades sit at the +Z end and the block mounts
on its front (-Z) face; a pusher propeller is the mirror image.
Uses the oil mod's mesh toolkit (oilmod/models-src/geom.py) and model writer (oilmod/modelmaker).
"""
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "oilmod", "models-src"))
from geom import Mesh, write_gwm, construction_stage, render_icon, rot_axis, _n  # noqa: E402

PAINT = "PaintedMetal_Colorable"
PAINT2 = "PaintedMetalScratched_Colorable"
DARK = "PaintedMetal_Darker"
VDARK = "PaintedMetal_VeryDark"
YELLOW = "PaintedMetal_Yellow"
STEEL = "Metal_Dull"
SHINY = "Metal_Shiny"
CHROME = "Chrome"
BLACK = "BlackMetal"
RUBBER = "Rubber"
SCAFFOLD = "PaintedMetal_Yellow"

ICON_COLORS = {
    PAINT: (150, 156, 162, 0.4), PAINT2: (140, 146, 152, 0.35), DARK: (92, 96, 100, 0.3), VDARK: (46, 48, 52, 0.3),
    YELLOW: (222, 176, 40, 0.3), STEEL: (150, 150, 146, 0.55), SHINY: (190, 192, 196, 0.8), CHROME: (220, 220, 226, 0.95),
    BLACK: (36, 36, 38, 0.4), RUBBER: (30, 30, 30, 0.1),
}

Z = np.array([0.0, 0.0, 1.0])
SUBPART = "subpart_Propeller"


# ------------------------------------------------------------------------------------------------ shape helpers

AIRFOIL = None


def airfoil(n=14):
    """Closed cambered airfoil outline (chord 0..1 along x, thickness along y), leading edge at x=0."""
    global AIRFOIL
    if AIRFOIL is None:
        pts = []
        for i in range(n + 1):                         # upper surface, LE -> TE (cosine spacing)
            x = 0.5 * (1 - math.cos(math.pi * i / n))
            t = 0.12 * 5 * (0.2969 * math.sqrt(x) - 0.126 * x - 0.3516 * x * x + 0.2843 * x ** 3 - 0.1036 * x ** 4)
            c = 0.04 * (2 * 0.4 * x - x * x) / 0.16 if x < 0.4 else 0.04 * (1 - 0.8 + 2 * 0.4 * x - x * x) / 0.36
            pts.append((x, c + t))
        for i in range(n - 1, 0, -1):                  # lower surface, TE -> LE
            x = 0.5 * (1 - math.cos(math.pi * i / n))
            t = 0.12 * 5 * (0.2969 * math.sqrt(x) - 0.126 * x - 0.3516 * x * x + 0.2843 * x ** 3 - 0.1036 * x ** 4)
            c = 0.04 * (2 * 0.4 * x - x * x) / 0.16 if x < 0.4 else 0.04 * (1 - 0.8 + 2 * 0.4 * x - x * x) / 0.36
            pts.append((x, c - t))
        AIRFOIL = pts
    return AIRFOIL


def blade(m, mat, r0, r1, chord, pitch, thick=1.0, sections=10, tip_mat=None, tip_frac=0.0, sweep=0.0,
          spin_dir=1, angle=0.0, z=0.0, round_tip=True):
    """One lofted, twisted, tapered blade along +X from radius r0 to r1, rotating in the XY plane round Z.

    chord(f), pitch(f) are functions of f = 0..1 along the span (pitch in radians against the rotation plane).
    The blade is then turned by `angle` round Z. Leading edge leads in the spin direction.
    """
    prof = airfoil()
    rings = []
    for k in range(sections + 1):
        f = k / sections
        r = r0 + (r1 - r0) * f
        c = chord(f)
        if round_tip and f > 0.75:                     # elliptical tip
            c *= math.sqrt(max(0.0, 1 - ((f - 0.75) / 0.25) ** 2)) * 0.85 + 0.15
        p = pitch(f)
        # chord direction: mostly tangential (+Y * spin_dir), tilted towards +Z (air goes to -Z, ship pushed to +Z)
        cd = np.array([0.0, spin_dir * math.cos(p), math.sin(p)])
        td = np.array([0.0, -spin_dir * math.sin(p), math.cos(p)]) * spin_dir
        ring = []
        for x, y in prof:
            off = (0.3 - x) * c                         # quarter-chord on the span line, LE ahead
            q = np.array([r, 0.0, z]) + cd * off + td * y * c * thick + np.array([0, sweep * f * f, 0])
            ring.append(q)
        rings.append(ring)
    R = rot_axis(Z, angle)
    n = len(prof)
    nt = int(round(sections * (1 - tip_frac))) if tip_mat else sections + 1
    for k in range(sections):
        mk = tip_mat if (tip_mat and k >= nt) else mat
        for i in range(n):
            a, b = rings[k][i], rings[k][(i + 1) % n]
            c2, d = rings[k + 1][(i + 1) % n], rings[k + 1][i]
            m.quad(mk, R @ a, R @ b, R @ c2, R @ d)
    # root and tip caps
    for ring, mk in ((rings[0], mat), (rings[-1], tip_mat or mat)):
        ctr = np.mean(ring, axis=0)
        for i in range(n):
            m.tri(mk, R @ ctr, R @ ring[i], R @ ring[(i + 1) % n])
    return m


def spinner(m, mat, z0, r, length, seg=28):
    """Pointed nose cone along +Z from z0."""
    rings = 9
    for j in range(rings):
        f0, f1 = j / rings, (j + 1) / rings
        ra = r * math.sqrt(max(0.0, 1 - f0 ** 1.6))
        rb = r * math.sqrt(max(0.0, 1 - f1 ** 1.6))
        m.frustum(mat, None, None, (0, 0, z0 + length * f0), Z, ra, max(rb, 1e-4), length * (f1 - f0), seg)
    return m


def blades(m, n, **kw):
    ph = kw.pop("phase", 0.0)
    for i in range(n):
        blade(m, angle=ph + 2 * math.pi * i / n, **kw)
    return m


def bolt_ring(m, mat, z, r, n, size, axis=Z):
    for i in range(n):
        a = 2 * math.pi * i / n
        c = np.array([math.cos(a) * r, math.sin(a) * r, z])
        m.cyl(mat, mat, c, axis, size, size * 0.8, 6)
    return m


def flame_dummy(m, name, ctr, radius, length=1.0):
    # Matrix rows: X and Y set the flame radius (scale/2), row 3 points back (+Z) so Matrix.Forward is -Z (out the front)
    m.dummies.append((name, (radius * 2, 0, 0), (0, radius * 2, 0), (0, 0, length), np.asarray(ctr, float)))


def subpart_dummy(m, z, file):
    m.dummies.append((SUBPART + " file=" + file, (1, 0, 0), (0, 1, 0), (0, 0, 1), np.array([0.0, 0.0, z])))


# ------------------------------------------------------------------------------------------------ the parts
# Each builder returns (fixed mesh, rotor mesh, rotor z). Dimensions in metres; s = the block's cube size.

def prop_tractor(nb, s, D, length, pusher=False, hub_r=None, pitch0=0.62, pitch1=0.2, chord0=None, tips=True):
    """Nose propeller: gearbox + spinner + nb blades. Block 1x1x`length`, mounts on the front (-Z) face."""
    L = length * s
    h = s / 2
    hub_r = hub_r or s * 0.36
    fixed = Mesh()
    # mounting flange on the -Z face, then a tapered gearbox housing up to the propeller
    zf = -L / 2
    # no base plate (Greg 2026-12-16): the housing itself meets the block face, closed with a dark cap
    fixed.frustum(PAINT, DARK, None, (0, 0, zf), Z, h * 0.9, hub_r * 1.02, L - s * 0.2, 32)
    for k in range(4):                                       # cooling louvres on the housing
        a = math.pi / 4 + k * math.pi / 2
        d = np.array([math.cos(a), math.sin(a), 0])
        for j in range(3):
            zz = zf + s * 0.12 + j * (L - s * 0.42) / 3
            rr = h * 0.9 + (hub_r - h * 0.9) * (zz - zf) / L
            fixed.obox(VDARK, d * rr * 0.98 + Z * zz, d * s * 0.012, np.cross(Z, d) * s * 0.07, Z * s * 0.03)
    zr = L / 2 - s * 0.2                                     # rotor plane
    fixed.cyl(STEEL, STEEL, (0, 0, zr - s * 0.22), Z, hub_r * 0.55, s * 0.2, 20)     # shaft
    rotor = Mesh()
    rotor.cyl(SHINY, SHINY, (0, 0, -s * 0.06), Z, hub_r, s * 0.12, 28)               # hub plate
    spinner(rotor, PAINT, s * 0.06, hub_r, s * 0.55 + D * 0.04)
    R = D / 2
    c0 = chord0 or max(D * 0.085, s * 0.18)
    blades(rotor, nb, mat=BLACK, r0=hub_r * 0.55, r1=R, chord=lambda f: c0 * (0.75 + 0.6 * f - 0.55 * f * f),
           pitch=lambda f: pitch0 + (pitch1 - pitch0) * f, thick=1.3, sections=12,
           tip_mat=YELLOW if tips else None, tip_frac=0.12, z=0.0)
    # blade root cuffs
    for i in range(nb):
        a = 2 * math.pi * i / nb
        d = np.array([math.cos(a), math.sin(a), 0])
        rotor.cyl(STEEL, STEEL, d * hub_r * 0.8, d, c0 * 0.22, hub_r * 0.45, 12)
    if pusher:
        flip = np.diag([1.0, -1.0, -1.0])                    # turn 180 deg round X: blades at -Z, mount on +Z
        fixed = fixed.transformed(flip)
        rotor = rotor.transformed(flip)
        zr = -zr
        rotor_out = rotor
    else:
        rotor_out = rotor
    return fixed, rotor_out, zr


def radial_engine(s, size_xy, length, D, nb=3, ncyl=9):
    """Radial piston engine in a ring cowl with a nose propeller. Mounts on the front (-Z) face (the firewall)."""
    W = size_xy * s
    L = length * s
    h = W / 2
    fixed = Mesh()
    zf = -L / 2
    fixed.ring(DARK, (0, 0, zf + L * 0.06), Z, 0, h * 0.94 * 0.86, 40)                                     # firewall disc (no plate)
    ro = h * 0.94
    # cowling: tapered drum with a rolled lip, open at the front so the cylinders show
    fixed.frustum(PAINT, None, None, (0, 0, zf + L * 0.06), Z, ro * 0.86, ro, L * 0.62, 40)
    fixed.frustum(PAINT, None, None, (0, 0, zf + L * 0.68), Z, ro, ro * 0.97, L * 0.12, 40)
    fixed.torus_arc(CHROME, (0, 0, zf + L * 0.8), Z, (1, 0, 0), ro * 0.94, ro * 0.035, 2 * math.pi, 40, 8)
    fixed.frustum(VDARK, None, None, (0, 0, zf + L * 0.06), Z, ro * 0.84, ro * 0.92, L * 0.74, 40)       # inside
    # exhaust stubs round the back of the cowl
    for i in range(ncyl):
        a = 2 * math.pi * (i + 0.5) / ncyl
        d = np.array([math.cos(a), math.sin(a), 0])
        fixed.cyl(STEEL, VDARK, d * ro * 0.9 + Z * (zf + L * 0.2), _n(d * 0.6 - Z), W * 0.03, W * 0.1, 10)
    # crankcase and finned cylinders
    zc = zf + L * 0.62
    fixed.cyl(DARK, DARK, (0, 0, zc - L * 0.14), Z, ro * 0.36, L * 0.22, 28)
    for i in range(ncyl):
        a = 2 * math.pi * i / ncyl
        d = np.array([math.cos(a), math.sin(a), 0])
        base = d * ro * 0.34 + Z * zc
        fixed.cyl(STEEL, None, base, d, W * 0.075, ro * 0.42, 14)
        for j in range(6):
            fixed.cyl(DARK, DARK, base + d * (ro * 0.06 + j * ro * 0.06), d, W * 0.1, ro * 0.018, 14)
        fixed.cyl(CHROME, CHROME, base + d * ro * 0.42, d, W * 0.08, ro * 0.04, 14)          # head
        fixed.beam(STEEL, base + d * ro * 0.42 + Z * W * 0.04, d * ro * 0.3 + Z * (zc + L * 0.08), W * 0.012)  # pushrod
    # nose case + shaft
    fixed.dome(DARK, (0, 0, zc + L * 0.06), Z, ro * 0.3, L * 0.16, 24, 6)
    zr = zc + L * 0.24
    fixed.cyl(STEEL, STEEL, (0, 0, zc + L * 0.1), Z, ro * 0.08, zr - zc - L * 0.1, 14)
    rotor = Mesh()
    hub_r = ro * 0.24
    rotor.cyl(SHINY, SHINY, (0, 0, -W * 0.03), Z, hub_r, W * 0.06, 28)
    spinner(rotor, PAINT, W * 0.03, hub_r, L * 0.28)
    c0 = D * 0.09
    blades(rotor, nb, mat=BLACK, r0=hub_r * 0.6, r1=D / 2, chord=lambda f: c0 * (0.7 + 0.7 * f - 0.6 * f * f),
           pitch=lambda f: 0.7 - 0.5 * f, thick=1.2, sections=12, tip_mat=YELLOW, tip_frac=0.1)
    return fixed, rotor, zr


def main_rotor(s, length, D, nb=4):
    """Helicopter rotor mast with rotor head and long blades. Sits on the roof: mounts on its front (-Z) face."""
    L = length * s
    h = s / 2
    fixed = Mesh()
    zf = -L / 2
    fixed.bevel_box(DARK, (-h * 0.97, -h * 0.97, zf), (h * 0.97, h * 0.97, zf + L * 0.1), s * 0.03)        # deck plate
    fixed.frustum(PAINT, None, None, (0, 0, zf + L * 0.1), Z, h * 0.85, h * 0.62, L * 0.28, 32)           # gearbox
    fixed.dome(PAINT, (0, 0, zf + L * 0.38), Z, h * 0.62, L * 0.08, 32, 6)
    mr = s * 0.09
    zr = L / 2 - L * 0.12
    fixed.cyl(STEEL, STEEL, (0, 0, zf + L * 0.4), Z, mr, zr - zf - L * 0.4, 20)                           # mast
    # swashplate on the mast
    zs = zf + L * 0.58
    fixed.cyl(CHROME, CHROME, (0, 0, zs), Z, h * 0.42, s * 0.04, 28)
    fixed.cyl(DARK, DARK, (0, 0, zs - s * 0.05), Z, h * 0.48, s * 0.05, 28)
    for k in range(3):                                                                                  # servo rods
        a = 2 * math.pi * k / 3 + 0.3
        d = np.array([math.cos(a), math.sin(a), 0])
        fixed.beam(STEEL, d * h * 0.7 + Z * (zf + L * 0.3), d * h * 0.45 + Z * (zs - s * 0.05), s * 0.025)
    rotor = Mesh()
    rotor.cyl(DARK, DARK, (0, 0, -s * 0.1), Z, s * 0.2, s * 0.2, 24)                                   # hub
    rotor.dome(PAINT, (0, 0, s * 0.1), Z, s * 0.16, s * 0.12, 24, 5)
    R = D / 2
    chord = max(D * 0.045, s * 0.14)
    for i in range(nb):
        a = 2 * math.pi * i / nb
        d = np.array([math.cos(a), math.sin(a), 0])
        t = np.cross(Z, d)
        rotor.obox(STEEL, d * s * 0.36, d * s * 0.16, t * s * 0.06, Z * s * 0.05)                      # grip arm
        rotor.cyl(CHROME, CHROME, d * s * 0.5 - Z * s * 0.06, Z, s * 0.05, s * 0.12, 10)               # lag hinge
        rotor.beam(STEEL, d * s * 0.45 + t * s * 0.08, d * s * 0.25 - t * s * 0.18 - Z * s * 0.16, s * 0.03)  # pitch link
    blades(rotor, nb, mat=PAINT2, r0=s * 0.52, r1=R, chord=lambda f: chord * (1.0 if f < 0.92 else 0.8),
           pitch=lambda f: 0.16 - 0.1 * f, thick=0.9, sections=16, tip_mat=YELLOW, tip_frac=0.06, round_tip=False)
    return fixed, rotor, zr


def tail_rotor(s, D, nb=2):
    """Small 2-blade tail rotor on a gearbox. 1x1x1, mounts on front or back face."""
    h = s / 2
    fixed = Mesh()
    fixed.bevel_box(DARK, (-h * 0.9, -h * 0.9, -h), (h * 0.9, h * 0.9, -h + s * 0.08), s * 0.03)
    fixed.frustum(PAINT, None, None, (0, 0, -h + s * 0.08), Z, h * 0.8, h * 0.4, s * 0.5, 24)
    fixed.cyl(STEEL, STEEL, (0, 0, -h + s * 0.55), Z, s * 0.08, s * 0.25, 14)
    zr = h - s * 0.15
    rotor = Mesh()
    rotor.cyl(SHINY, SHINY, (0, 0, -s * 0.06), Z, s * 0.13, s * 0.12, 20)
    rotor.dome(DARK, (0, 0, s * 0.06), Z, s * 0.1, s * 0.08, 16, 4)
    c = max(D * 0.1, s * 0.12)
    blades(rotor, nb, mat=PAINT2, r0=s * 0.1, r1=D / 2, chord=lambda f: c, pitch=lambda f: 0.3 - 0.12 * f,
           thick=0.9, sections=8, tip_mat=YELLOW, tip_frac=0.15, round_tip=False)
    return fixed, rotor, zr


def jet_engine(s, size_xy, length, fan_blades=22):
    """Turbofan nacelle: intake lip + spinning fan + spinner at the back (+Z, faces the way the ship flies),
    nozzle with petals and a flame at the front (-Z). Mounts on its four sides like a vanilla thruster."""
    W = size_xy * s
    L = length * s
    R = W / 2 * 0.95
    zi = L / 2                       # intake end
    zn = -L / 2                      # nozzle end
    fixed = Mesh()
    # intake lip (rolled edge) and nacelle skin with a slight bulge
    fixed.torus_arc(CHROME, (0, 0, zi - R * 0.09), Z, (1, 0, 0), R * 0.9, R * 0.09, 2 * math.pi, 48, 10)
    prof = [(zi - R * 0.09, R * 0.99), (zi - L * 0.2, R), (zi - L * 0.45, R * 0.98), (zi - L * 0.7, R * 0.9), (zn + L * 0.12, R * 0.78)]
    for (z0, r0), (z1, r1) in zip(prof, prof[1:]):
        fixed.frustum(PAINT, None, None, (0, 0, z1), Z, r1, r0, z0 - z1, 48)
    # panel seams and access hatch
    for zz in (zi - L * 0.24, zi - L * 0.5):
        rr = R * 1.003
        fixed.frustum(VDARK, None, None, (0, 0, zz), Z, rr, rr, L * 0.008, 48)
    fixed.obox(DARK, np.array([0, -R * 0.985, zi - L * 0.38]), np.array([R * 0.25, 0, 0]), np.array([0, R * 0.02, 0]), Z * L * 0.08)
    # inner intake duct (dark) down to the fan face
    zfan = zi - R * 0.45
    fixed.frustum(VDARK, None, None, (0, 0, zfan - R * 0.05), Z, R * 0.82, R * 0.86, zi - zfan - R * 0.04, 48)
    fixed.cyl(VDARK, VDARK, (0, 0, zn + L * 0.25), Z, R * 0.8, zfan - zn - L * 0.27, 32)          # core plug behind fan
    # nozzle: dark-steel petals ring + inner cone
    zp = zn + L * 0.12
    npet = 16
    for i in range(npet):
        a0 = 2 * math.pi * i / npet
        a1 = 2 * math.pi * (i + 0.92) / npet
        p = lambda a, r, z: np.array([math.cos(a) * r, math.sin(a) * r, z])
        fixed.quad(STEEL, p(a0, R * 0.78, zp), p(a1, R * 0.78, zp), p(a1, R * 0.62, zn), p(a0, R * 0.62, zn))
        fixed.quad(VDARK, p(a0, R * 0.74, zp), p(a0, R * 0.58, zn), p(a1, R * 0.58, zn), p(a1, R * 0.74, zp))
        fixed.beam(DARK, p((a0 + a1) / 2, R * 0.79, zp), p((a0 + a1) / 2, R * 0.635, zn + L * 0.01), R * 0.02)   # actuator rib
    fixed.frustum(STEEL, None, None, (0, 0, zp), (0, 0, -1), R * 0.3, R * 0.05, L * 0.1, 24)              # exhaust cone
    fixed.ring(BLACK, (0, 0, zp + L * 0.01), Z, R * 0.3, R * 0.76, 48)
    flame_dummy(fixed, "thruster_flame_01_nodamage", (0, 0, zn + L * 0.02), R * 0.6, L * 0.5)
    # fan: many twisted wide-chord blades and a spinner
    rotor = Mesh()
    hub = R * 0.3
    rotor.cyl(DARK, None, (0, 0, -R * 0.08), Z, hub, R * 0.16, 32)
    spinner(rotor, SHINY, R * 0.08, hub, R * 0.4)
    blades(rotor, fan_blades, mat=SHINY, r0=hub * 0.9, r1=R * 0.84, chord=lambda f: R * (0.2 + 0.14 * f),
           pitch=lambda f: 0.95 - 0.55 * f, thick=0.5, sections=6, round_tip=False, sweep=R * 0.05)
    return fixed, rotor, zfan


def lift_fan(s, size_xy, depth):
    """VTOL lift fan: round duct with stator vanes and a ducted fan. Blows out the front (-Z); mounts on its sides."""
    W = size_xy * s
    T = depth * s
    R = W / 2 * 0.97
    fixed = Mesh()
    # square frame so it sits flush in a wing/hull, with a round duct through it
    fr = W / 2 * 0.99
    rin = R * 0.86
    seg = 48
    for i in range(seg):
        a0, a1 = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
        for zz, mat in ((T / 2, PAINT), (-T / 2, DARK)):
            def edge(a):
                c, sn = math.cos(a), math.sin(a)
                k = fr / max(abs(c), abs(sn))
                return np.array([c * k, sn * k, zz])
            pi0 = np.array([math.cos(a0) * rin, math.sin(a0) * rin, zz])
            pi1 = np.array([math.cos(a1) * rin, math.sin(a1) * rin, zz])
            fixed.quad(mat, pi0, pi1, edge(a1), edge(a0))
    fixed.box(DARK, (-fr, -fr, -T / 2), (fr, -fr + 0.001, T / 2))
    fixed.box(DARK, (-fr, fr - 0.001, -T / 2), (fr, fr, T / 2))
    fixed.box(DARK, (-fr, -fr, -T / 2), (-fr + 0.001, fr, T / 2))
    fixed.box(DARK, (fr - 0.001, -fr, -T / 2), (fr, fr, T / 2))
    fixed.cyl(VDARK, None, (0, 0, -T / 2), Z, rin, T, seg)                                         # duct wall
    fixed.torus_arc(CHROME, (0, 0, T / 2), Z, (1, 0, 0), rin + R * 0.02, R * 0.025, 2 * math.pi, seg, 8)
    # safety grille on the intake (+Z) and stator vanes + motor pod below the fan
    for k in range(-4, 5):
        y = k * rin / 5
        x = math.sqrt(max(0.0, rin * rin - y * y))
        fixed.beam(STEEL, (-x, y, T / 2 - T * 0.05), (x, y, T / 2 - T * 0.05), W * 0.008)
    zst = -T * 0.25
    for k in range(7):
        a = 2 * math.pi * k / 7
        d = np.array([math.cos(a), math.sin(a), 0])
        fixed.obox(DARK, d * (R * 0.18 + rin) / 2 + Z * zst, d * (rin - R * 0.18) / 2, np.cross(Z, d) * W * 0.008, Z * T * 0.12)
    fixed.cyl(DARK, DARK, (0, 0, -T / 2), Z, R * 0.18, T * 0.55, 24)
    zr = T * 0.12
    rotor = Mesh()
    rotor.cyl(SHINY, SHINY, (0, 0, -T * 0.06), Z, R * 0.17, T * 0.12, 24)
    rotor.dome(DARK, (0, 0, T * 0.06), Z, R * 0.17, T * 0.1, 24, 5)
    blades(rotor, 9, mat=PAINT2, r0=R * 0.15, r1=rin * 0.97, chord=lambda f: R * (0.3 - 0.06 * f),
           pitch=lambda f: 0.8 - 0.4 * f, thick=0.6, sections=7, round_tip=False)
    flame_dummy(fixed, "thruster_flame_01_nodamage", (0, 0, -T / 2), rin * 0.5, 0.01)
    return fixed, rotor, zr


# ------------------------------------------------------------------------------------------------ the block list
# name, grid, builder, size (x, y, z cubes) -- make_mod.py reads BLOCKS (keep the two in step)
SM, LG = 0.5, 2.5
BLOCKS = [
    # small grid
    ("Prop2_S", "Small", lambda: prop_tractor(2, SM, 2.6, 2), (1, 1, 1)),
    ("Prop3_S", "Small", lambda: prop_tractor(3, SM, 2.6, 2), (1, 1, 1)),
    ("Prop4_S", "Small", lambda: prop_tractor(4, SM, 2.4, 2), (1, 1, 1)),
    ("PusherProp3_S", "Small", lambda: prop_tractor(3, SM, 2.4, 2, pusher=True), (1, 1, 1)),
    ("Radial_S", "Small", lambda: radial_engine(SM, 3, 3, 3.0), (1, 1, 1)),
    ("MainRotor_S", "Small", lambda: main_rotor(SM, 3, 9.0, 4), (1, 1, 1)),
    ("TailRotor_S", "Small", lambda: tail_rotor(SM, 1.6, 2), (1, 1, 1)),
    ("Jet_S", "Small", lambda: jet_engine(SM, 3, 7), (1, 1, 1)),
    ("LiftFan_S", "Small", lambda: lift_fan(SM, 3, 1), (1, 1, 1)),
    # large grid
    ("Prop2_L", "Large", lambda: prop_tractor(2, LG, 8.0, 1, hub_r=0.7), (1, 1, 1)),
    ("Prop3_L", "Large", lambda: prop_tractor(3, LG, 8.0, 1, hub_r=0.7), (1, 1, 1)),
    ("Prop4_L", "Large", lambda: prop_tractor(4, LG, 7.5, 1, hub_r=0.7), (1, 1, 1)),
    ("PusherProp3_L", "Large", lambda: prop_tractor(3, LG, 7.5, 1, pusher=True, hub_r=0.7), (1, 1, 1)),
    ("Radial_L", "Large", lambda: radial_engine(LG, 1, 1, 6.5), (1, 1, 1)),
    ("MainRotor_L", "Large", lambda: main_rotor(LG, 2, 26.0, 5), (1, 1, 1)),
    ("TailRotor_L", "Large", lambda: tail_rotor(LG, 5.0, 3), (1, 1, 1)),
    ("Jet_L", "Large", lambda: jet_engine(LG, 1, 3), (1, 1, 1)),
    ("LiftFan_L", "Large", lambda: lift_fan(LG, 1, 1), (1, 1, 1)),
]


def write_model(mesh, path):
    """write_gwm, then move any "name file=x" dummy suffix behind the matrix where the model maker reads it."""
    write_gwm(mesh, path)
    lines = open(path).read().split("\n")
    for i, l in enumerate(lines):
        if l.startswith("DUMMY ") and " file=" in l:
            p = l.split(" ")
            lines[i] = " ".join([p[0], p[1]] + p[3:] + [p[2]])
    open(path, "w").write("\n".join(lines))


def assembled(fixed, rotor, zr, spin=0.0):
    m = Mesh().merge(fixed)
    m.merge(rotor, rot_axis(Z, spin), (0, 0, zr))
    return m


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    icons = sys.argv[sys.argv.index("--icons") + 1] if "--icons" in sys.argv else None
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    only = sys.argv[sys.argv.index("--only") + 1].split(",") if "--only" in sys.argv else None
    for name, grid, build, size in BLOCKS:
        if only and name not in only:
            continue
        fixed, rotor, zr = build()
        base = "GWDeco_" + name
        cube = SM if grid == "Small" else LG
        # every part takes a single block (Greg 2026-12-16); the model keeps its size and reaches through neighbours.
        # Slide it so the face it mounts by sits on the block's face.
        mn, mx = fixed.bounds()
        dz = 0.0
        if name.startswith(("Prop", "Radial", "MainRotor")):
            dz = -cube / 2 - mn[2]
        elif name.startswith("PusherProp"):
            dz = cube / 2 - mx[2]
        if dz:
            fixed = fixed.transformed(None, (0, 0, dz))
            fixed.dummies = []
            zr += dz
        subpart_dummy(fixed, zr, base + "_Rotor")
        write_model(fixed, os.path.join(out, base + ".gwm"))
        write_gwm(rotor, os.path.join(out, base + "_Rotor.gwm"))
        half = (size[0] * cube / 2, size[1] * cube / 2, size[2] * cube / 2)
        # build stages: the fixed part grows bottom-up in model space; the game shows no subpart until it is built
        for k, frac in enumerate((0.33, 0.66, 1.0)):
            st = construction_stage(fixed, frac, SCAFFOLD, half)
            write_gwm(st, os.path.join(out, "%s_C%d.gwm" % (base, k + 1)))
        print("%-16s fixed %6d tris  rotor %6d tris  bounds %s" % (name, fixed.tri_count(), rotor.tri_count(),
              np.round(assembled(fixed, rotor, zr).bounds(), 2).tolist()))
        if icons:
            os.makedirs(icons, exist_ok=True)
            img = render_icon(assembled(fixed, rotor, zr, 0.3), ICON_COLORS, 256, 3, yaw=-145.0, pitch=24.0)
            img.save(os.path.join(icons, base + ".png"))
        if preview:
            os.makedirs(preview, exist_ok=True)
            img = render_icon(assembled(fixed, rotor, zr, 0.3), ICON_COLORS, 512, 2, yaw=-145.0, pitch=24.0)
            img.save(os.path.join(preview, base + ".png"))


if __name__ == "__main__":
    main()
