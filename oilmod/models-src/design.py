#!/usr/bin/env python3
"""GW Oil Industry model designs: real-world style equipment, built from simple primitives.

    python3 design.py <gwm out dir> [--icons <icon dir>] [--preview <png dir>] [--only name,...]

Writes one .gwm per model (+ 3 build stages) for oilmod/modelmaker, and renders SE-style build-menu icons.
Ports: every conveyor port / upgrade port of the vanilla model we take dummies from gets a matching port flange,
so the visible connection points sit exactly where the game connects conveyors.
"""
import math
import os
import re
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from geom import Mesh, write_gwm, construction_stage, render_icon, rot_to  # noqa: E402

# materials (base-game, from the probe)
PAINT = "PaintedMetal_Colorable"       # takes the player's colour
DARK = "PaintedMetal_Darker"
VDARK = "PaintedMetal_VeryDark"
YELLOW = "PaintedMetal_Yellow"         # handrails, ladders, safety bands
STEEL = "Metal_Dull"                   # bare steel pipes, nozzles
SHINY = "Metal_Shiny"
CHROME = "Chrome"
RUBBER = "Rubber"
GRATE = "GratingMetallic"
SOOT = "BlackMetal"
WORN = "PaintedMetalScratched_Darker"
GLASS = "GenericGlass"
SCAFFOLD = "PaintedMetal_Yellow"

ICON_COLORS = {
    PAINT: (138, 144, 150, 0.35), DARK: (92, 96, 100, 0.3), VDARK: (52, 54, 57, 0.25), YELLOW: (214, 168, 40, 0.3),
    STEEL: (158, 158, 152, 0.55), SHINY: (196, 196, 192, 0.8), CHROME: (215, 215, 220, 0.95), RUBBER: (30, 30, 30, 0.1),
    GRATE: (112, 112, 106, 0.3), SOOT: (34, 33, 32, 0.1), WORN: (88, 84, 80, 0.2), GLASS: (150, 190, 210, 0.9),
}

# ---------------------------------------------------------------------------------------------------- vanilla dummies

DUMMIES = {}


def _load_dummies():
    path = os.path.join(HERE, "..", "models-probe", "dummies.txt")
    cur = None
    for line in open(path, encoding="utf-8", errors="replace"):
        if line.startswith("MODEL "):
            cur = line.split()[1]
            DUMMIES[cur] = []
        elif line.strip().startswith("DUMMY ") and cur:
            p = line.split()
            name = p[1]
            m = [float(x) for x in p[3:15]]
            DUMMIES[cur].append((name, np.array(m[0:3]), np.array(m[3:6]), np.array(m[6:9]), np.array(m[9:12])))


_load_dummies()


def port_flanges(m, src, kinds=("detector_conveyor", "detector_upgrade"), brace=False):
    """Square port frame at each conveyor/upgrade port of the vanilla model src.
    brace: also run frame bars across the block face through the port, so ports that would float are held by a frame."""
    half = ext(src)
    for name, r1, r2, r3, t in DUMMIES.get(src, []):
        if not name.startswith(kinds):
            continue
        rows = [r1, r2, r3]
        lens = [np.linalg.norm(r) for r in rows]
        thin = int(np.argmin(lens))
        big = sorted([l for i, l in enumerate(lens) if i != thin])
        # face normal: from the block centre towards the port; dummies sit on the block face
        axis = rows[thin] / lens[thin]
        k = int(np.argmax(np.abs(axis)))
        axis = np.zeros(3)
        axis[k] = 1.0 if t[k] >= 0 else -1.0
        upgrade = name.startswith("detector_upgrade")
        size = big[0] * (0.62 if upgrade else 0.78)
        depth = max(0.04, size * 0.12)
        u = rot_to(axis) @ np.array([1.0, 0, 0])
        w = np.cross(axis, u)
        ctr = t - axis * depth / 2
        frame = YELLOW if upgrade else DARK
        b = size * 0.16
        for s in (-1, 1):
            m.obox(frame, ctr + u * s * (size / 2 - b / 2), u * b / 2, w * size / 2, axis * depth / 2)
            m.obox(frame, ctr + w * s * (size / 2 - b / 2), u * (size / 2 - b), w * b / 2, axis * depth / 2)
        m.obox(SOOT, ctr - axis * depth * 0.3, u * (size / 2 - b), w * (size / 2 - b), axis * depth * 0.2)
        if brace:
            bw = max(0.03, size * 0.14)
            face = t.copy()
            face[k] = (half[k] - bw / 2) * axis[k]
            for d in (u, w):
                j = int(np.argmax(np.abs(d)))
                for sgn in (-1, 1):
                    end = face.copy()
                    end[j] = sgn * (half[j] - bw / 2)
                    start = face + d * sgn * np.sign(d[j]) * size / 2
                    if np.dot(end - start, d * sgn * np.sign(d[j])) > 0:
                        m.beam(DARK, start, end, bw)
            # frame around the face edges
            others = [i for i in range(3) if i != k]
            for i in others:
                j = [x for x in others if x != i][0]
                for sgn in (-1, 1):
                    a = face.copy(); a[i] = sgn * (half[i] - bw / 2); a[j] = -(half[j] - bw / 2)
                    bb = a.copy(); bb[j] = half[j] - bw / 2
                    m.beam(DARK, a, bb, bw)
    return m


def ext(src):
    """Half extents of the vanilla block (from the probe bounding box, snapped to the grid)."""
    for line in open(os.path.join(HERE, "..", "models-probe", "dummies.txt"), encoding="utf-8", errors="replace"):
        if line.startswith("MODEL " + src + " bbox"):
            v = [float(x) for x in line.split()[3:9]]
            cell = 2.5 if "\\large\\" in src else 0.5
            return np.array([max(cell / 2, round(max(-v[i], v[i + 3]) / (cell / 2)) * cell / 2) for i in range(3)])
    raise KeyError(src)


# ---------------------------------------------------------------------------------------------------------- helpers

def i_beam(m, a, b, h, mat=DARK, up=(0, 1, 0)):
    """I-beam from a to b (flanges top/bottom)."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    u = np.asarray(up, float)
    m.beam(mat, a + u * h * 0.45, b + u * h * 0.45, h, h * 0.1, up)
    m.beam(mat, a - u * h * 0.45, b - u * h * 0.45, h, h * 0.1, up)
    m.beam(mat, a, b, h * 0.12, h * 0.9, up)
    return m


def gauge(m, at, facing, r):
    f = np.asarray(facing, float)
    m.cyl(CHROME, CHROME, at, f, r, r * 0.4, 16)
    m.cyl(GLASS, GLASS, np.asarray(at) + f * r * 0.4, f, r * 0.85, r * 0.05, 16)
    return m


def valve(m, at, pipe_axis, r, wheel_axis=(0, 1, 0)):
    at = np.asarray(at, float)
    a = np.asarray(pipe_axis, float)
    m.cyl(DARK, DARK, at - a * r * 1.3, a, r * 1.5, r * 2.6, 12)
    wa = np.asarray(wheel_axis, float)
    m.cyl(STEEL, None, at, wa, r * 0.25, r * 3.0, 8)
    m.handwheel(YELLOW, at + wa * r * 3.0, wa, r * 1.6)
    return m


def hazard_band(m, base, axis, r, h):
    m.cyl(YELLOW, None, base, axis, r * 1.003, h, 32)
    return m


# =========================================================================================================== models

def tower():
    """Oil Distillation Tower: crude column with trays, platforms, caged ladder, side draws, fired heater, condenser."""
    src = r"Models\Cubes\large\Refinery.mwm"
    hx, hy, hz = ext(src)          # 2.5, 5, 2.5
    m = Mesh()
    # concrete-look base slab and pipe rack wall at the back (upgrade ports live on the back face)
    m.box(WORN, (-hx, -hy, -hz), (hx, -hy + 0.25, hz))
    for x in (-hx + 0.15, hx - 0.15):
        m.beam(DARK, (x, -hy + 0.25, hz - 0.2), (x, hy - 0.3, hz - 0.2), 0.22)
    for y in np.arange(-hy + 1.2, hy, 1.25):
        m.beam(DARK, (-hx + 0.1, y, hz - 0.2), (hx - 0.1, y, hz - 0.2), 0.18)
    for k, x in enumerate((-1.9, -1.3, 1.3, 1.9)):
        m.cyl(STEEL, None, (x, -hy + 0.25, hz - 0.45), (0, 1, 0), 0.09, 2 * hy - 0.6, 10)
    # column
    cx, cz, r = 0.0, 0.55, 1.15
    y0, y1 = -hy + 1.6, hy - 0.75
    m.frustum(WORN, None, None, (cx, -hy + 0.25, cz), (0, 1, 0), r + 0.25, r + 0.05, 1.35, 28)   # skirt
    m.cyl(PAINT, None, (cx, y0, cz), (0, 1, 0), r, y1 - y0, 32)
    m.dome(PAINT, (cx, y1, cz), (0, 1, 0), r, 0.5, 32, 8)
    m.dome(PAINT, (cx, y0, cz), (0, -1, 0), r, 0.3, 32, 4)
    for y in np.arange(y0 + 0.6, y1, 0.75):                    # tray / weld seams
        m.cyl(STEEL, None, (cx, y, cz), (0, 1, 0), r + 0.025, 0.06, 32)
    hazard_band(m, (cx, y0 + 0.15, cz), (0, 1, 0), r, 0.18)
    # platforms (front half) with yellow railings, caged ladder on the front
    for y in (-1.6, 1.0, 3.35):
        m.round_platform(GRATE, YELLOW, (cx, y, cz), r + 0.02, r + 0.65, math.radians(150), math.radians(390), 30, 1.0)
    m.ladder(YELLOW, (cx - 0.0, -hy + 0.25, cz - r - 0.3), y1 - (-hy + 0.25), 0.45, (0, 0, -1), 0.3, 0.035, cage=0.38)
    # side draws (products) from column to the back rack
    for y, side in ((-0.4, 1), (0.6, -1), (1.8, 1), (3.0, -1)):
        p0 = np.array([cx + side * r, y, cz])
        m.pipe(STEEL, [p0, p0 + np.array([side * 0.45, 0, 0]), np.array([cx + side * 1.6, y, hz - 0.45]),
                       np.array([cx + side * 1.6, -hy + 0.6, hz - 0.45])], 0.08, 0.25, 10)
        valve(m, p0 + np.array([side * 0.35, 0, 0]), (side, 0, 0), 0.08, (0, 1, 0))
    # overhead vapour line to air-cooled condenser drum on top of the rack
    top = np.array([cx, y1 + 0.5, cz])
    m.pipe(STEEL, [top, top + np.array([0, 0.25, 0]), np.array([-1.6, hy - 0.15, cz]), np.array([-1.6, hy - 0.15, 1.6]),
                   np.array([-1.6, 1.3, 1.6])], 0.13, 0.35, 12)
    m.cyl(PAINT, None, (-1.6, -0.6, 1.6), (0, 1, 0), 0.42, 1.9, 20)            # reflux drum (vertical)
    m.dome(PAINT, (-1.6, 1.3, 1.6), (0, 1, 0), 0.42, 0.2, 20, 4)
    m.dome(PAINT, (-1.6, -0.6, 1.6), (0, -1, 0), 0.42, 0.2, 20, 4)
    gauge(m, (-1.6, 0.6, 1.17), (0, 0, -1), 0.09)
    # fired heater (box furnace) front-left with stack
    hb0, hb1 = np.array([-hx + 0.1, -hy + 0.25, -hz + 0.1]), np.array([-0.6, -hy + 2.3, -0.7])
    m.box(WORN, hb0, hb1)
    for x in np.arange(hb0[0] + 0.25, hb1[0], 0.3):
        m.box(DARK, (x, hb0[1], hb0[2] - 0.03), (x + 0.06, hb1[1], hb0[2]))
    m.box(SOOT, (hb0[0] + 0.4, hb0[1] + 0.2, hb0[2] - 0.05), (hb0[0] + 0.9, hb0[1] + 0.7, hb0[2]))     # burner door
    m.frustum(DARK, None, None, (-1.3, hb1[1], -1.3), (0, 1, 0), 0.45, 0.25, 0.4, 16)
    m.cyl(STEEL, None, (-1.3, hb1[1] + 0.4, -1.3), (0, 1, 0), 0.25, hy - hb1[1] - 0.6, 16)
    m.cyl(SOOT, None, (-1.3, hy - 0.5, -1.3), (0, 1, 0), 0.26, 0.3, 16)
    m.pipe(STEEL, [np.array([-0.6, -hy + 1.4, -1.0]), np.array([cx - 0.4, -hy + 1.4, -1.0]), np.array([cx, -hy + 1.4, cz - r + 0.1])], 0.14, 0.3, 12)
    # bottoms pump at front right
    pump_skid(m, (1.55, -hy + 0.25, -1.55), 0.55, (0, 0, 1))
    port_flanges(m, src)
    return m, src


def pump_skid(m, at, s, along=(1, 0, 0)):
    """Small horizontal centrifugal pump + motor on a base plate; s = overall length."""
    at = np.asarray(at, float)
    a = np.asarray(along, float)
    side = np.cross((0, 1, 0), a)
    m.obox(DARK, at + np.array([0, s * 0.05, 0]), a * s * 0.55, np.array([0, s * 0.05, 0]), side * s * 0.25)
    mc = at + np.array([0, s * 0.3, 0]) - a * s * 0.2
    m.cyl(PAINT, DARK, mc - a * s * 0.25, a, s * 0.2, s * 0.5, 16)
    m.fins(PAINT, mc - a * s * 0.22, a, s * 0.2, s * 0.44, 14, s * 0.035, s * 0.02)
    pc = at + np.array([0, s * 0.3, 0]) + a * s * 0.35
    m.cyl(STEEL, STEEL, pc - a * s * 0.08, a, s * 0.22, s * 0.16, 16)
    m.cyl(STEEL, None, pc + a * s * 0.08, a, s * 0.08, s * 0.2, 10)
    m.cyl(STEEL, None, pc + np.array([0, s * 0.18, 0]), (0, 1, 0), s * 0.07, s * 0.3, 10)
    return m


def field_still():
    """Oil Field Still: wood/coal-fired pot still with swan-neck, worm condenser barrel and chimney."""
    src = r"Models\Cubes\large\BasicRefinery.mwm"
    hx, hy, hz = ext(src)          # 1.25, 2.5, 1.25
    m = Mesh()
    fb1 = -hy + 1.15
    m.box(WORN, (-hx + 0.05, -hy, -hz + 0.05), (hx - 0.05, fb1, hz - 0.05))           # brick firebox
    for y in np.arange(-hy + 0.2, fb1, 0.22):
        m.box(DARK, (-hx + 0.03, y, -hz + 0.03), (hx - 0.03, y + 0.03, hz - 0.03))
    m.box(SOOT, (-0.35, -hy + 0.25, -hz), (0.35, -hy + 0.75, -hz + 0.05))           # fire door
    m.box(STEEL, (-0.4, -hy + 0.2, -hz - 0.04), (0.4, -hy + 0.25, -hz + 0.05))
    pc = np.array([-0.15, fb1, -0.1])
    m.dome(PAINT, pc, (0, -1, 0), 0.85, 0.2, 28, 4)
    m.cyl(PAINT, None, pc, (0, 1, 0), 0.85, 1.0, 28)
    m.dome(PAINT, pc + np.array([0, 1.0, 0]), (0, 1, 0), 0.85, 0.45, 28, 6)
    m.cyl(STEEL, None, pc + np.array([0, 1.0, 0]), (0, 1, 0), 0.87, 0.06, 28)
    m.cyl(SHINY, None, pc + np.array([0, 1.35, 0]), (0, 1, 0), 0.25, 0.45, 18)            # helmet neck
    m.sphere(SHINY, pc + np.array([0, 1.95, 0]), 0.3, 18)
    m.pipe(SHINY, [pc + np.array([0, 2.05, 0]), pc + np.array([0.45, 2.25, 0.35]), np.array([0.75, 1.95, 0.75]), np.array([0.75, 1.4, 0.75])], 0.07, 0.2, 10)
    m.cyl(WORN, DARK, (0.75, fb1, 0.75), (0, 1, 0), 0.4, 1.2, 20)                           # worm tub
    for y in (fb1 + 0.2, fb1 + 1.0):
        m.cyl(STEEL, None, (0.75, y, 0.75), (0, 1, 0), 0.415, 0.05, 20)
    m.pipe(STEEL, [np.array([0.75, fb1 + 0.3, 0.33]), np.array([0.75, fb1 + 0.3, 0.0]), np.array([0.75, fb1 - 0.1, -0.6])], 0.04, 0.12, 8)
    m.cyl(DARK, DARK, (0.75, fb1 - 0.45, -0.75), (0, 1, 0), 0.25, 0.4, 16)                 # collection drum
    m.cyl(SOOT, None, (-0.85, fb1, 0.85), (0, 1, 0), 0.16, hy - fb1 - 0.05, 14)            # chimney
    m.cyl(SOOT, None, (-0.85, hy - 0.25, 0.85), (0, 1, 0), 0.22, 0.2, 14)
    gauge(m, pc + np.array([0, 0.6, -0.86]), (0, 0, -1), 0.08)
    port_flanges(m, src)
    return m, src


def diesel_pump_large():
    """Diesel Pump (large): vertical in-line pump with motor on top, suction/discharge with valves, filter vessel."""
    src = r"Models\Cubes\large\OxygenGenerator.mwm"
    hx, hy, hz = ext(src)          # 1.25, 2.5, 1.25
    m = Mesh()
    m.box(DARK, (-hx + 0.05, -hy, -hz + 0.05), (hx - 0.05, -hy + 0.25, hz - 0.05))
    pc = np.array([0, -1.25, 0])
    m.cyl(PAINT, PAINT, pc + np.array([0, -0.45, 0]), (0, 1, 0), 0.55, 0.5, 24)          # volute casing
    m.cyl(PAINT, PAINT, pc + np.array([0, -0.95, 0]), (0, 1, 0), 0.3, 0.5, 16)           # pedestal
    m.bolts_ring(STEEL, pc + np.array([0, 0.05, 0]), (0, 1, 0), 0.48, 12, 0.03)
    m.cyl(DARK, DARK, pc + np.array([0, 0.05, 0]), (0, 1, 0), 0.25, 0.4, 16)             # lantern / coupling guard
    mc0 = pc + np.array([0, 0.45, 0])
    m.cyl(PAINT, DARK, mc0, (0, 1, 0), 0.5, 1.1, 24)                                    # motor
    m.fins(PAINT, mc0 + np.array([0, 0.05, 0]), (0, 1, 0), 0.5, 1.0, 20, 0.07, 0.03)
    m.cyl(VDARK, VDARK, mc0 + np.array([0, 1.1, 0]), (0, 1, 0), 0.45, 0.3, 24)           # fan cowl
    m.box(DARK, (0.45, mc0[1] + 0.4, -0.2), (0.75, mc0[1] + 0.8, 0.2))                   # terminal box
    for s in (-1, 1):                                                                    # suction/discharge to the side ports
        p0 = pc + np.array([0, -0.2, s * 0.5])
        m.pipe(STEEL, [p0, np.array([0, -1.25, s * (hz - 0.08)])], 0.18, None, 16, flange_mat=STEEL)
        valve(m, np.array([0, -1.45, s * 0.85]) + np.array([0, 0.2, 0]), (0, 0, 1), 0.12, (1, 0, 0))
    # filter/strainer vessel above, connected to the top port
    fc = np.array([0.0, 1.35, 0.0])
    m.cyl(PAINT, None, fc, (0, 1, 0), 0.5, 0.75, 24)
    m.dome(PAINT, fc + np.array([0, 0.75, 0]), (0, 1, 0), 0.5, 0.25, 24, 4)
    m.dome(PAINT, fc, (0, -1, 0), 0.5, 0.25, 24, 4)
    m.bolts_ring(STEEL, fc + np.array([0, 0.7, 0]), (0, 1, 0), 0.47, 14, 0.025)
    m.cyl(STEEL, None, fc + np.array([0, 1.0, 0]), (0, 1, 0), 0.15, hy - fc[1] - 1.05, 12)
    m.pipe(STEEL, [np.array([0, 1.1, 0]), np.array([0, 0.9, 0.0]), np.array([0.62, 0.9, 0.0]), np.array([0.62, -0.4, 0.0]), np.array([0.3, -0.7, 0.0])], 0.09, 0.2, 10)
    gauge(m, (0.0, 1.75, -0.52), (0, 0, -1), 0.1)
    for x in (-hx + 0.15, hx - 0.15):                                                    # frame posts
        for z in (-hz + 0.15, hz - 0.15):
            m.beam(DARK, (x, -hy + 0.25, z), (x, hy - 0.05, z), 0.1)
    m.box(DARK, (-hx + 0.05, hy - 0.15, -hz + 0.05), (hx - 0.05, hy - 0.05, hz - 0.05))
    port_flanges(m, src)
    return m, src


def diesel_pump_small():
    src = r"Models\Cubes\small\OxygenGenerator.mwm"
    hx, hy, hz = ext(src)          # 0.75, 0.75, 0.5
    m = Mesh()
    m.box(DARK, (-hx + 0.02, -hy, -hz + 0.02), (hx - 0.02, -hy + 0.06, hz - 0.02))
    big = Mesh()
    pump_skid(big, (0, 0, 0), 1.0, (1, 0, 0))
    m.merge(big, None, (0.05, -hy + 0.06, 0.05), 1.15)
    m.pipe(STEEL, [np.array([0.47, -hy + 0.62, 0.05]), np.array([0.47, -hy + 0.62, -0.3]), np.array([0.0, 0.0, -0.3]), np.array([0, 0, -hz + 0.05])], 0.05, 0.1, 10)
    m.cyl(PAINT, None, (-0.45, -hy + 0.06, -0.2), (0, 1, 0), 0.16, 0.9, 16)              # filter
    m.dome(PAINT, (-0.45, -hy + 0.96, -0.2), (0, 1, 0), 0.16, 0.08, 16, 3)
    gauge(m, (-0.45, 0.05, -0.37), (0, 0, -1), 0.04)
    port_flanges(m, src)
    return m, src


def horizontal_tank(m, L, r, ctr=(0, 0, 0), detail=1.0, saddle_floor=None):
    """Horizontal fuel tank along X on two saddles, ladder and walkway on top."""
    c = np.asarray(ctr, float)
    body = L - 2 * r * 0.5
    m.cyl(PAINT, None, c + np.array([-body / 2, 0, 0]), (1, 0, 0), r, body, 36)
    m.dome(PAINT, c + np.array([body / 2, 0, 0]), (1, 0, 0), r, r * 0.5, 36, 8)
    m.dome(PAINT, c + np.array([-body / 2, 0, 0]), (-1, 0, 0), r, r * 0.5, 36, 8)
    for x in np.linspace(-body / 2, body / 2, 5)[1:-1]:
        m.cyl(STEEL, None, c + np.array([x, 0, 0]), (1, 0, 0), r * 1.01, r * 0.02, 36)
    hazard_band(m, c + np.array([-r * 0.1, 0, 0]), (1, 0, 0), r, r * 0.12)
    fy = c[1] - r * 1.05 if saddle_floor is None else saddle_floor
    for x in (-body * 0.32, body * 0.32):
        m.box(DARK, (c[0] + x - r * 0.12, fy, c[2] - r * 0.8), (c[0] + x + r * 0.12, c[1] - r * 0.55, c[2] + r * 0.8))
        m.box(DARK, (c[0] + x - r * 0.2, fy, c[2] - r * 0.9), (c[0] + x + r * 0.2, fy + r * 0.06, c[2] + r * 0.9))
    top = c[1] + r
    m.cyl(STEEL, STEEL, c + np.array([body * 0.25, r * 0.95, 0]), (0, 1, 0), r * 0.22, r * 0.15, 20)    # manway
    m.bolts_ring(STEEL, c + np.array([body * 0.25, r * 1.1, 0]), (0, 1, 0), r * 0.2, 12, r * 0.012)
    m.cyl(STEEL, None, c + np.array([-body * 0.3, r * 0.95, -r * 0.3]), (0, 1, 0), r * 0.05, r * 0.4, 10)  # vent
    m.cyl(DARK, DARK, c + np.array([-body * 0.3, r * 1.35, -r * 0.3]), (0, 1, 0), r * 0.09, r * 0.12, 10)
    if detail > 0.5:
        w0, w1 = c[0] - body * 0.1, c[0] + body * 0.42
        m.box(GRATE, (w0, top + r * 0.02, c[2] - r * 0.25), (w1, top + r * 0.05, c[2] + r * 0.25))
        m.railing(YELLOW, [np.array([w0, top + r * 0.05, c[2] + r * 0.25]), np.array([w1, top + r * 0.05, c[2] + r * 0.25])], r * 0.38, r * 0.015)
        m.ladder(YELLOW, np.array([w0 - r * 0.15, fy, c[2] - r * 1.05]), top - fy, r * 0.18, (0, 0, -1), r * 0.12, r * 0.014)
    gauge(m, c + np.array([-body / 2 - r * 0.3, 0, -r * 0.55]), (-1, 0, -0.4), r * 0.06)
    return m


def tank_large_large():
    src = r"Models\Cubes\large\HydrogenTank.mwm"
    hx, hy, hz = ext(src)          # 3.75
    m = Mesh()
    m.box(WORN, (-hx, -hy, -hz), (hx, -hy + 0.2, hz))
    horizontal_tank(m, 2 * hx - 0.3, 2.35, (0, -0.4, 0), 1.0, saddle_floor=-hy + 0.2)
    # stub pipes from the shell to every port
    for p in ((0, hy, 0), (0, 0, -hz), (0, 0, hz), (-hx, 0, 0), (hx, 0, 0)):
        p = np.array(p, float)
        m.pipe(STEEL, [p * 0.98, p * 0.62 + np.array([0, -0.4, 0]) * (1 if p[1] == 0 else 0)], 0.18, None, 14)
    port_flanges(m, src)
    return m, src


def tank_large_small():
    src = r"Models\Cubes\large\HydrogenTankSmall.mwm"
    hx, hy, hz = ext(src)          # 1.25, 2.5, 1.25
    m = Mesh()
    r = 1.0
    m.cyl(PAINT, None, (0, -hy + 0.75, 0), (0, 1, 0), r, 2 * hy - 1.7, 32)
    m.dome(PAINT, (0, hy - 0.95, 0), (0, 1, 0), r, 0.45, 32, 6)
    m.dome(PAINT, (0, -hy + 0.75, 0), (0, -1, 0), r, 0.35, 32, 5)
    hazard_band(m, (0, 0.2, 0), (0, 1, 0), r, 0.15)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        p = np.array([math.cos(a) * 0.8, 0, math.sin(a) * 0.8])
        m.beam(DARK, p + np.array([0, -hy, 0]), p + np.array([0, -hy + 0.95, 0]), 0.14)
    m.ladder(YELLOW, (0.0, -hy, -r - 0.12), 2 * hy - 0.5, 0.36, (0, 0, -1), 0.28, 0.03)
    m.cyl(STEEL, None, (0, hy - 0.6, 0), (0, 1, 0), 0.16, 0.6, 12)
    m.cyl(STEEL, None, (0, -hy, 0), (0, 1, 0), 0.16, 0.5, 12)
    gauge(m, (0.55, 0.9, -0.85), (0.5, 0, -0.85), 0.09)
    port_flanges(m, src)
    return m, src


def tank_small_large():
    src = r"Models\Cubes\small\HydrogenTank.mwm"
    hx, hy, hz = ext(src)          # 1.25 (5x5x5 small)
    big, _ = tank_large_large()
    m = Mesh()
    m.merge(_strip_ports(big), None, (0, 0, 0), hx / 3.75)
    port_flanges(m, src)
    return m, src


def tank_small_small():
    src = r"Models\Cubes\small\HydrogenTankSmall.mwm"
    hx, hy, hz = ext(src)          # 0.5, 0.5, 0.25
    m = Mesh()
    horizontal_tank(m, 0.92, 0.2, (0, -0.25 + 0.2 + 0.04 - 0.0, 0), 0.0, saddle_floor=-hy)
    for s in (-1, 1):
        m.pipe(STEEL, [np.array([s * 0.47, -0.25, 0]), np.array([s * 0.36, -0.25, 0])], 0.04, None, 10)
    port_flanges(m, src)
    return m, src


PORT_TAG = "__ports__"


def _strip_ports(mesh):
    return mesh  # port flanges of the big model are harmless when scaled; kept for simplicity


def rocket(m, h, exit_r, flame_z, detail=1.0):
    """Liquid rocket engine firing towards -Z, mounted at +Z (h = half block size)."""
    zt = -flame_z  # unused
    zm = h                                  # mount face
    throat_z = h * 0.15
    rt, rc = exit_r * 0.28, exit_r * 0.36
    # bell nozzle (parabolic) from throat to exit at -h
    n = 10
    zs = np.linspace(throat_z, -h * 0.98, n + 1)
    rs = [rt + (exit_r - rt) * ((throat_z - z) / (throat_z + h * 0.98)) ** 0.6 for z in zs]
    for i in range(n):
        L = zs[i] - zs[i + 1]
        m.frustum(STEEL, None, None, (0, 0, zs[i]), (0, 0, -1), rs[i], rs[i + 1], L, 40)
        m.frustum(SOOT, None, None, (0, 0, zs[i]), (0, 0, -1), rs[i] * 0.97, rs[i + 1] * 0.97, L, 40)
    m.torus_arc(STEEL, (0, 0, -h * 0.98), (0, 0, 1), (1, 0, 0), exit_r, exit_r * 0.035, 2 * math.pi, 40, 8)
    zmid = (throat_z - h) / 2
    rmid = rt + (exit_r - rt) * 0.5 ** 0.6
    m.torus_arc(DARK, (0, 0, zmid), (0, 0, 1), (1, 0, 0), rmid * 1.03, exit_r * 0.05, 2 * math.pi, 32, 8)
    # throat, combustion chamber, injector dome
    m.frustum(STEEL, None, None, (0, 0, throat_z), (0, 0, 1), rt, rc, h * 0.12, 28)
    m.cyl(PAINT, None, (0, 0, throat_z + h * 0.12), (0, 0, 1), rc, h * 0.3, 28)
    m.dome(DARK, (0, 0, throat_z + h * 0.42), (0, 0, 1), rc, rc * 0.5, 28, 5)
    # gimbal + thrust frame at the mount face
    m.cyl(DARK, DARK, (0, 0, throat_z + h * 0.42 + rc * 0.4), (0, 0, 1), rc * 0.35, zm - (throat_z + h * 0.42 + rc * 0.4) - h * 0.06, 16)
    m.box(DARK, (-h * 0.92, -h * 0.92, zm - h * 0.06), (h * 0.92, h * 0.92, zm))
    m.box(VDARK, (-h * 0.75, -h * 0.75, zm - h * 0.07), (h * 0.75, h * 0.75, zm - h * 0.055))
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        m.beam(DARK, (sx * h * 0.8, sy * h * 0.8, zm - h * 0.06), (sx * rc * 0.4, sy * rc * 0.4, throat_z + h * 0.42 + rc * 0.45), h * 0.06)
    if detail > 0.5:
        # turbopump, gas generator and exhaust duct
        tp = np.array([rc * 1.7, 0, throat_z + h * 0.35])
        m.cyl(PAINT, PAINT, tp - np.array([0, 0, h * 0.18]), (0, 0, 1), rc * 0.45, h * 0.36, 20)
        m.cyl(STEEL, STEEL, tp + np.array([0, 0, h * 0.18]), (0, 0, 1), rc * 0.3, h * 0.12, 16)
        m.pipe(STEEL, [tp + np.array([-rc * 0.4, 0, 0]), np.array([rc * 0.95, 0, throat_z + h * 0.3])], rc * 0.14, None, 12)
        m.pipe(DARK, [tp + np.array([0, rc * 0.3, -h * 0.1]), tp + np.array([0, rc * 0.9, -h * 0.4]), np.array([rmid * 1.1, rc * 0.9, zmid])], rc * 0.13, rc * 0.4, 12)
        gg = np.array([-rc * 1.6, rc * 0.4, throat_z + h * 0.3])
        m.cyl(STEEL, STEEL, gg, (0, 0, 1), rc * 0.25, h * 0.25, 14)
        m.pipe(STEEL, [gg + np.array([0, 0, h * 0.25]), gg + np.array([0, 0, h * 0.45]), np.array([-h * 0.6, h * 0.6, zm - h * 0.08])], rc * 0.1, rc * 0.3, 10)
        m.pipe(STEEL, [np.array([0, -rc * 0.95, throat_z + h * 0.3]), np.array([0, -rc * 1.6, throat_z + h * 0.3]), np.array([h * 0.6, -h * 0.6, zm - h * 0.08])], rc * 0.12, rc * 0.4, 10)
    return m


def _flame(src):
    for name, r1, r2, r3, t in DUMMIES[src]:
        if name.startswith("thruster_flame"):
            return t, max(np.linalg.norm(r1), np.linalg.norm(r2))
    raise KeyError(src)


def thruster(src, detail):
    hx, hy, hz = ext(src)
    t, fl = _flame(src)
    m = Mesh()
    rocket(m, hz, min(hx * 0.92, fl * 0.5), t[2], detail)
    port_flanges(m, src, brace=True)
    return m, src


def power_plant_big(h):
    """Steam power station: boiler house, twin stacks, turbine-generator, roof cooler. h = half size."""
    s = h / 3.75
    m = Mesh()
    m.box(WORN, (-h, -h, -h), (h, -h + 0.2 * s, h))
    b0, b1 = np.array([-h + 0.1 * s, -h + 0.2 * s, -h + 0.6 * s]), np.array([0.6 * s, 1.2 * s, h - 0.1 * s])
    m.box(PAINT, b0, b1)                                                          # boiler house
    for x in np.arange(b0[0] + 0.2 * s, b1[0], 0.35 * s):                         # wall ribs
        m.box(DARK, (x, b0[1], b0[2] - 0.04 * s), (x + 0.06 * s, b1[1], b0[2]))
        m.box(DARK, (x, b0[1], b1[2]), (x + 0.06 * s, b1[1], b1[2] + 0.04 * s))
    m.box(DARK, b0 + np.array([-0.1, b1[1] - b0[1], -0.1]) * np.array([s, 1, s]), b1 + np.array([0.1 * s, 0.15 * s, 0.1 * s]))
    for i, x in enumerate((-2.6, -1.3)):
        m.box(GLASS, (x * s, -0.6 * s, b0[2] - 0.05 * s), ((x + 0.8) * s, 0.4 * s, b0[2]))
    m.box(DARK, (-0.9 * s, -h + 0.2 * s, b0[2] - 0.06 * s), (-0.1 * s, -1.5 * s, b0[2]))    # door
    for x, z in ((-2.4, 2.2), (-0.8, 2.2)):                                       # stacks
        m.frustum(PAINT, None, None, (x * s, 1.35 * s, z * s), (0, 1, 0), 0.55 * s, 0.4 * s, h - 1.35 * s - 0.05 * s, 24)
        hazard_band(m, (x * s, h - 0.9 * s, z * s), (0, 1, 0), 0.43 * s, 0.25 * s)
        m.cyl(SOOT, None, (x * s, h - 0.4 * s, z * s), (0, 1, 0), 0.42 * s, 0.35 * s, 24)
    # roof air cooler with fans
    c0 = np.array([-3.2 * s, 1.35 * s, -2.6 * s])
    m.box(DARK, c0, c0 + np.array([2.2 * s, 0.5 * s, 2.4 * s]))
    for fx in (0.6, 1.6):
        for fz in (0.6, 1.8):
            ctr = c0 + np.array([fx * s, 0.5 * s, fz * s])
            m.cyl(VDARK, None, ctr, (0, 1, 0), 0.42 * s, 0.12 * s, 20)
            m.ring(STEEL, ctr + np.array([0, 0.1 * s, 0]), (0, 1, 0), 0.05 * s, 0.4 * s, 20)
    # turbine-generator hall (open) on the right
    tz0, tz1 = -h + 0.6 * s, h - 0.6 * s
    m.box(WORN, (1.1 * s, -h + 0.2 * s, tz0), (h - 0.2 * s, -h + 1.0 * s, tz1))                     # pedestal
    m.cyl(PAINT, PAINT, (2.3 * s, -h + 2.0 * s, tz0 + 0.3 * s), (0, 0, 1), 1.0 * s, 2.6 * s, 28)     # turbine casing
    m.frustum(PAINT, PAINT, None, (2.3 * s, -h + 2.0 * s, tz0 + 0.3 * s), (0, 0, -1), 1.0 * s, 0.6 * s, 0.25 * s, 28)
    m.cyl(STEEL, None, (2.3 * s, -h + 2.0 * s, tz0 + 2.9 * s), (0, 0, 1), 0.25 * s, 0.4 * s, 16)       # shaft
    m.cyl(DARK, DARK, (2.3 * s, -h + 1.9 * s, tz0 + 3.3 * s), (0, 0, 1), 0.85 * s, 2.3 * s, 28)       # generator
    m.fins(DARK, (2.3 * s, -h + 1.9 * s, tz0 + 3.4 * s), (0, 0, 1), 0.85 * s, 2.1 * s, 24, 0.1 * s, 0.05 * s)
    m.pipe(STEEL, [np.array([0.6 * s, 0.2 * s, -1.6 * s]), np.array([1.6 * s, 0.2 * s, -1.6 * s]), np.array([2.3 * s, 0.2 * s, -2.0 * s]), np.array([2.3 * s, -h + 3.0 * s, -2.0 * s])], 0.28 * s, 0.7 * s, 16)
    m.pipe(STEEL, [np.array([0.6 * s, -1.0 * s, 0.4 * s]), np.array([1.5 * s, -1.0 * s, 0.4 * s]), np.array([1.5 * s, -h + 1.0 * s, 0.4 * s])], 0.18 * s, 0.4 * s, 12)
    valve(m, np.array([1.1 * s, 0.2 * s, -1.6 * s]), (1, 0, 0), 0.22 * s, (0, 1, 0))
    for z in (tz0, tz1):                                                           # hall columns + crane rail
        for x in (1.05 * s, h - 0.15 * s):
            m.beam(DARK, (x, -h + 0.2 * s, z), (x, h - 0.6 * s, z), 0.2 * s)
    for x in (1.05 * s, h - 0.15 * s):
        i_beam(m, (x, h - 0.7 * s, tz0), (x, h - 0.7 * s, tz1), 0.3 * s)
    # transformer with insulators front-right
    tr = np.array([2.3 * s, -h + 0.2 * s, -h + 0.35 * s])
    m.box(DARK, tr + np.array([-1.0, 0, -0.25]) * s, tr + np.array([1.0, 1.1, 0.25]) * s)
    for x in (-0.6, 0, 0.6):
        m.cyl(GLASS, None, tr + np.array([x * s, 1.1 * s, 0]), (0, 1, 0), 0.08 * s, 0.45 * s, 10)
        for y in (0.15, 0.3):
            m.cyl(GLASS, None, tr + np.array([x * s, (1.1 + y) * s, 0]), (0, 1, 0), 0.14 * s, 0.04 * s, 10)
    return m


def power_plant_small(h):
    """Compact boiler package: fire-tube boiler on a skid, stack, small turbo-generator."""
    s = h / 1.25
    m = Mesh()
    m.box(DARK, (-h, -h, -h), (h, -h + 0.12 * s, h))
    m.cyl(PAINT, None, (-0.95 * s, -0.35 * s, -0.25 * s), (1, 0, 0), 0.55 * s, 1.6 * s, 28)
    m.cyl(DARK, DARK, (-1.05 * s, -0.35 * s, -0.25 * s), (1, 0, 0), 0.58 * s, 0.12 * s, 28)
    m.cyl(DARK, DARK, (0.6 * s, -0.35 * s, -0.25 * s), (1, 0, 0), 0.58 * s, 0.12 * s, 28)
    m.bolts_ring(STEEL, (-1.06 * s, -0.35 * s, -0.25 * s), (-1, 0, 0), 0.5 * s, 14, 0.025 * s)
    for x in (-0.6, 0.35):
        m.box(DARK, ((x - 0.08) * s, -h + 0.12 * s, -0.75 * s), ((x + 0.08) * s, -0.75 * s, 0.25 * s))
    m.cyl(SOOT, None, (0.75 * s, 0.1 * s, 0.75 * s), (0, 1, 0), 0.16 * s, h - 0.12 * s, 16)
    m.pipe(STEEL, [np.array([0.45 * s, 0.05 * s, -0.25 * s]), np.array([0.75 * s, 0.05 * s, 0.75 * s])], 0.14 * s, None, 12)
    m.cyl(PAINT, PAINT, (-0.4 * s, -h + 0.42 * s, 0.75 * s), (1, 0, 0), 0.28 * s, 0.6 * s, 20)       # turbine
    m.cyl(DARK, DARK, (0.25 * s, -h + 0.42 * s, 0.75 * s), (1, 0, 0), 0.25 * s, 0.5 * s, 20)        # generator
    m.box(DARK, (-0.5 * s, -h + 0.12 * s, 0.5 * s), (0.8 * s, -h + 0.22 * s, 1.0 * s))
    m.pipe(STEEL, [np.array([-0.3 * s, 0.2 * s, -0.25 * s]), np.array([-0.3 * s, 0.35 * s, 0.4 * s]), np.array([-0.3 * s, -h + 0.7 * s, 0.75 * s])], 0.07 * s, 0.15 * s, 10)
    gauge(m, (-1.18 * s, 0.0, -0.25 * s), (-1, 0, 0), 0.08 * s)
    return m


def power_plant(src, big):
    hx, hy, hz = ext(src)
    m = power_plant_big(hx) if big else power_plant_small(hx)
    port_flanges(m, src, brace=not big)
    return m, src


def genset(m, L, W, H):
    """Diesel generator set along -Z (radiator front) .. +Z (alternator). Box L x W x H centred at origin."""
    hz, hx, hy = L / 2, W / 2, H / 2
    s = W / 2.5
    for x in (-hx * 0.75, hx * 0.75):
        i_beam(m, (x, -hy + 0.12 * s, -hz + 0.05), (x, -hy + 0.12 * s, hz - 0.05), 0.24 * s, DARK)
    m.box(DARK, (-hx * 0.9, -hy + 0.24 * s, -hz + 0.05), (hx * 0.9, -hy + 0.3 * s, hz - 0.05))
    base = -hy + 0.3 * s
    # radiator + fan guard at the front
    r0 = -hz + 0.05
    m.box(PAINT, (-hx * 0.9, base, r0), (hx * 0.9, base + 1.9 * s, r0 + 0.35 * s))
    m.box(GRATE, (-hx * 0.75, base + 0.15 * s, r0 - 0.02), (hx * 0.75, base + 1.75 * s, r0))
    m.ring(VDARK, (0, base + 0.95 * s, r0 + 0.37 * s), (0, 0, 1), 0.3 * s, 0.72 * s, 24)
    # engine block
    e0, e1 = r0 + 0.6 * s, r0 + 0.6 * s + 2.1 * s
    m.box(PAINT, (-0.55 * s, base + 0.2 * s, e0), (0.55 * s, base + 1.15 * s, e1))
    m.box(DARK, (-0.45 * s, base, e0 + 0.1 * s), (0.45 * s, base + 0.25 * s, e1 - 0.1 * s))              # oil pan
    m.box(VDARK, (-0.42 * s, base + 1.15 * s, e0 + 0.1 * s), (0.42 * s, base + 1.4 * s, e1 - 0.1 * s))   # valve cover
    for k in range(6):
        z = e0 + 0.25 * s + k * 0.32 * s
        m.cyl(STEEL, None, (0, base + 1.4 * s, z), (0, 1, 0), 0.05 * s, 0.06 * s, 8)
        m.pipe(STEEL, [np.array([0.55 * s, base + 0.95 * s, z]), np.array([0.75 * s, base + 0.95 * s, z]), np.array([0.75 * s, base + 1.25 * s, e0 + 1.0 * s])], 0.06 * s, 0.12 * s, 8)
    m.cyl(STEEL, None, (0.75 * s, base + 1.25 * s, e0 + 0.15 * s), (0, 0, 1), 0.1 * s, 1.75 * s, 12)      # exhaust manifold
    tc = np.array([0.82 * s, base + 1.45 * s, e0 + 0.2 * s])
    m.cyl(STEEL, STEEL, tc, (1, 0, 0), 0.2 * s, 0.25 * s, 16)                                             # turbo
    m.cyl(DARK, DARK, tc + np.array([-0.05 * s, 0, 0]), (-1, 0, 0), 0.17 * s, 0.2 * s, 16)
    m.pipe(STEEL, [tc + np.array([0.1 * s, 0.2 * s, 0]), tc + np.array([0.1 * s, 0.55 * s, 0]), np.array([0.1 * s, base + 2.05 * s, e0 + 0.2 * s])], 0.1 * s, 0.25 * s, 12)
    m.cyl(SOOT, DARK, (0.1 * s, base + 2.05 * s, e0 + 0.1 * s), (0, 0, 1), 0.28 * s, 1.5 * s, 20)       # silencer
    m.pipe(SOOT, [np.array([0.1 * s, base + 2.05 * s, e0 + 1.6 * s]), np.array([0.1 * s, base + 2.05 * s, e0 + 1.85 * s]), np.array([0.1 * s, hy - 0.02, e0 + 1.85 * s])], 0.1 * s, 0.2 * s, 12)
    m.cyl(STEEL, None, (-0.65 * s, base + 0.7 * s, e0 + 0.5 * s), (1, 0, 0), 0.18 * s, 0.12 * s, 12)    # oil filter
    m.box(DARK, (-0.9 * s, base + 0.4 * s, e0 + 1.1 * s), (-0.55 * s, base + 0.95 * s, e0 + 1.7 * s))   # fuel pump
    # alternator
    a0 = e1 + 0.05 * s
    m.cyl(DARK, DARK, (0, base + 0.75 * s, a0), (0, 0, 1), 0.7 * s, hz - 0.1 - a0, 28)
    m.fins(DARK, (0, base + 0.75 * s, a0 + 0.05 * s), (0, 0, 1), 0.7 * s, hz - 0.2 - a0, 20, 0.06 * s, 0.04 * s)
    m.box(PAINT, (-0.6 * s, base + 1.45 * s, a0 + 0.1 * s), (0.6 * s, base + 1.85 * s, hz - 0.15))        # control box
    m.box(GLASS, (-0.61 * s, base + 1.55 * s, a0 + 0.3 * s), (-0.6 * s, base + 1.75 * s, a0 + 0.6 * s))
    m.box(DARK, (-0.55 * s, base, a0 + 0.1 * s), (0.55 * s, base + 0.12 * s, hz - 0.1))
    return m


def diesel_generator_large():
    src = r"Models\Cubes\large\HydrogenEngine.mwm"
    hx, hy, hz = ext(src)          # 1.25, 1.25, 2.5
    m = Mesh()
    genset(m, 2 * hz, 2 * hx, 2 * hy)
    port_flanges(m, src)
    return m, src


def diesel_generator_small():
    src = r"Models\Cubes\small\HydrogenEngine.mwm"
    hx, hy, hz = ext(src)          # 0.75, 0.5, 0.5   (long axis X)
    g = Mesh()
    genset(g, 5.0, 2.5, 2.5)
    R = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)     # genset Z -> X
    m = Mesh()
    m.merge(g, R, (0, 0, 0), min(2 * hx / 5.0, 2 * hy / 2.5, 2 * hz / 2.5) * 0.98)
    port_flanges(m, src)
    return m, src


def catalytic_cracker():
    """Catalytic Cracker (upgrade module, 1x1x2): reactor + regenerator vessels with riser, standpipes and cyclones."""
    src = r"Models\Cubes\large\UpgradeEffectiveness.mwm"
    hx, hy, hz = ext(src)          # 1.25, 1.25, 2.5
    m = Mesh()
    m.box(DARK, (-hx, -hy, -hz), (hx, -hy + 0.15, hz))
    # connection panel on the right face (upgrade ports)
    m.box(DARK, (hx - 0.25, -hy + 0.15, -hz + 0.1), (hx - 0.05, hy - 0.2, hz - 0.1))
    # reactor (front)
    rc = np.array([-0.2, 0, -1.25])
    m.cyl(PAINT, None, rc + np.array([0, -0.5, 0]), (0, 1, 0), 0.75, 1.1, 28)
    m.dome(PAINT, rc + np.array([0, 0.6, 0]), (0, 1, 0), 0.75, 0.35, 28, 5)
    m.frustum(PAINT, None, None, rc + np.array([0, -0.5, 0]), (0, -1, 0), 0.75, 0.25, 0.5, 28)
    m.cyl(STEEL, None, rc + np.array([0, 0.9, 0]), (0, 1, 0), 0.14, 0.3, 12)
    # regenerator (back), larger with conical bottom
    gc = np.array([-0.2, 0, 1.15])
    m.cyl(PAINT, None, gc + np.array([0, -0.45, 0]), (0, 1, 0), 0.9, 1.25, 30)
    m.dome(PAINT, gc + np.array([0, 0.8, 0]), (0, 1, 0), 0.9, 0.3, 30, 5)
    m.frustum(PAINT, None, None, gc + np.array([0, -0.45, 0]), (0, -1, 0), 0.9, 0.3, 0.55, 30)
    for c, r in ((rc, 0.75), (gc, 0.9)):
        hazard_band(m, c + np.array([0, -0.1, 0]), (0, 1, 0), r, 0.1)
        for k in range(4):
            a = math.pi / 4 + k * math.pi / 2
            p = c + np.array([math.cos(a) * r * 0.8, 0, math.sin(a) * r * 0.8])
            m.beam(DARK, p + np.array([0, -hy + 0.15, 0]), p + np.array([0, -0.4, 0]), 0.1)
    # riser and standpipes (U-bends) between vessels
    m.pipe(STEEL, [rc + np.array([0, -1.0, 0]), rc + np.array([0, -1.05, 0.6]), gc + np.array([0, -1.05, -0.6]), gc + np.array([0, -1.0, 0])], 0.12, 0.3, 12)
    m.pipe(STEEL, [rc + np.array([0.5, 0.75, 0.3]), rc + np.array([0.5, 1.05, 0.9]), gc + np.array([0.5, 1.05, -0.6]), gc + np.array([0.5, 0.85, -0.3])], 0.1, 0.25, 12)
    valve(m, (rc + gc) / 2 + np.array([0, -1.05, 0]), (0, 0, 1), 0.1, (1, 0, 0))
    # cyclone separators on the regenerator roof
    for dx in (-0.35, 0.35):
        cc = gc + np.array([dx, 1.1, 0.0])
        m.cyl(STEEL, None, cc, (0, 1, 0), 0.16, 0.0 + hy - 1.1 - 0.05 - 0.0, 14)
    gauge(m, rc + np.array([-0.55, 0.2, -0.52]), (-0.7, 0, -0.7), 0.08)
    port_flanges(m, src)
    return m, src


def jet(m, hx, hz, mount_z):
    """Turbofan nacelle firing towards -Z; intake faces +Z (mount side) behind a support frame."""
    R = hx * 0.86
    zi = mount_z - hz * 0.14                 # intake lip
    ze = -hz * 0.97                          # exhaust end
    L = zi - ze
    # cowl
    m.torus_arc(STEEL, (0, 0, zi), (0, 0, 1), (1, 0, 0), R * 0.94, R * 0.06, 2 * math.pi, 40, 10)
    m.frustum(PAINT, None, None, (0, 0, zi), (0, 0, -1), R, R * 0.96, L * 0.45, 40)
    m.frustum(PAINT, None, None, (0, 0, zi - L * 0.45), (0, 0, -1), R * 0.96, R * 0.8, L * 0.25, 40)
    m.frustum(VDARK, None, None, (0, 0, zi), (0, 0, -1), R * 0.88, R * 0.86, L * 0.7, 40)          # inner duct
    for z in (zi - L * 0.2, zi - L * 0.45):
        m.cyl(DARK, None, (0, 0, z), (0, 0, 1), R * 1.005, L * 0.015, 40)
    # fan with spinner
    fz = zi - L * 0.12
    m.frustum(SHINY, None, None, (0, 0, fz), (0, 0, 1), R * 0.24, 0.0, R * 0.32, 24)
    m.cyl(VDARK, VDARK, (0, 0, fz - R * 0.1), (0, 0, 1), R * 0.24, R * 0.1, 24)
    nb = 22
    for k in range(nb):
        a = 2 * math.pi * k / nb
        d = np.array([math.cos(a), math.sin(a), 0])
        t = np.array([-math.sin(a), math.cos(a), 0])
        twist = rot_to((0, 0, 1))
        ctr = d * (R * 0.55) + np.array([0, 0, fz - R * 0.05])
        bl = Mesh().obox(STEEL, (0, 0, 0), d * R * 0.31, t * R * 0.09, np.array([0, 0, R * 0.012]))
        # pitch the blade about its radial axis
        from geom import rot_axis
        m.merge(bl, rot_axis(d, math.radians(35)), ctr)
    # core + exhaust: bypass nozzle ring and core cone
    m.frustum(DARK, None, None, (0, 0, zi - L * 0.7), (0, 0, -1), R * 0.8, R * 0.66, L * 0.18, 36)
    m.frustum(SOOT, None, None, (0, 0, zi - L * 0.55), (0, 0, -1), R * 0.55, R * 0.45, L * 0.45, 32)
    m.frustum(STEEL, None, None, (0, 0, ze + L * 0.08), (0, 0, -1), R * 0.3, 0.02, L * 0.08, 24)
    m.cyl(STEEL, None, (0, 0, zi - L * 0.55), (0, 0, -1), R * 0.3, L * 0.47, 24)
    # support frame between the mount face and the intake
    m.box(DARK, (-hx * 0.98, -hx * 0.98, mount_z - hz * 0.035), (hx * 0.98, -hx * 0.8, mount_z))
    m.box(DARK, (-hx * 0.98, hx * 0.8, mount_z - hz * 0.035), (hx * 0.98, hx * 0.98, mount_z))
    m.box(DARK, (-hx * 0.98, -hx * 0.8, mount_z - hz * 0.035), (-hx * 0.8, hx * 0.8, mount_z))
    m.box(DARK, (hx * 0.8, -hx * 0.8, mount_z - hz * 0.035), (hx * 0.98, hx * 0.8, mount_z))
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        m.beam(DARK, (sx * hx * 0.89, sy * hx * 0.89, mount_z - hz * 0.03), (sx * R * 0.68, sy * R * 0.68, zi - L * 0.3), hx * 0.07)
    return m


def jet_engine(src):
    hx, hy, hz = ext(src)
    t, fl = _flame(src)
    m = Mesh()
    jet(m, hx, hz, hz)
    port_flanges(m, src)
    return m, src


def jerry_can():
    """Diesel jerry can (item model, ~47 x 35 x 16 cm)."""
    m = Mesh()
    w, h, d = 0.35, 0.47, 0.165
    m.box(PAINT, (-w / 2, -h / 2, -d / 2), (w / 2, h / 2 - 0.05, d / 2))
    for s in (-1, 1):                                       # X-pressing on both faces
        z = s * d / 2
        for a, b in (((-w * 0.35, -h * 0.35), (w * 0.35, h * 0.3)), ((-w * 0.35, h * 0.3), (w * 0.35, -h * 0.35))):
            m.beam(DARK, (a[0], a[1], z), (b[0], b[1], z), 0.02, 0.008, (0, 0, 1))
    for x in (-0.09, 0.0, 0.09):                            # triple handle
        m.beam(PAINT, (x - 0.02, h / 2 - 0.05, 0), (x - 0.02, h / 2, 0), 0.025)
    m.beam(PAINT, (-0.12, h / 2, 0), (0.08, h / 2, 0), 0.025)
    m.cyl(DARK, DARK, (w / 2 - 0.07, h / 2 - 0.05, 0), (0.6, 0.8, 0), 0.03, 0.07, 12)   # spout cap
    return m, "-"


# ----------------------------------------------------------------------------------------------------- registry

MODELS = {
    "GWOilDistillationTower": tower,
    "GWOilFieldStill": field_still,
    "GWDieselPumpLarge": diesel_pump_large,
    "GWDieselPumpSmall": diesel_pump_small,
    "GWDieselTankLarge": tank_large_large,
    "GWDieselTankLargeSmall": tank_large_small,
    "GWDieselTankSmall": tank_small_large,
    "GWDieselTankSmallSmall": tank_small_small,
    "GWDieselThrustLargeLarge": lambda: thruster(r"Models\Cubes\large\HydrogenThrusterLarge.mwm", 1),
    "GWDieselThrustLargeSmall": lambda: thruster(r"Models\Cubes\large\HydrogenThrusterSmall.mwm", 1),
    "GWDieselThrustSmallLarge": lambda: thruster(r"Models\Cubes\small\HydrogenThrusterLarge.mwm", 1),
    "GWDieselThrustSmallSmall": lambda: thruster(r"Models\Cubes\small\HydrogenThrusterSmall.mwm", 0),
    "GWOilPowerPlantLargeLarge": lambda: power_plant(r"Models\Cubes\large\GeneratorLarge.mwm", True),
    "GWOilPowerPlantLargeSmall": lambda: power_plant(r"Models\Cubes\large\GeneratorSmall.mwm", False),
    "GWOilPowerPlantSmallLarge": lambda: power_plant(r"Models\Cubes\small\GeneratorLarge.mwm", True),
    "GWOilPowerPlantSmallSmall": lambda: power_plant(r"Models\Cubes\small\GeneratorSmall.mwm", False),
    "GWDieselGeneratorLarge": diesel_generator_large,
    "GWDieselGeneratorSmall": diesel_generator_small,
    "GWCatalyticCracker": catalytic_cracker,
    "GWDieselJetLargeLarge": lambda: jet_engine(r"Models\Cubes\large\AtmosphericThrusterLarge.mwm"),
    "GWDieselJetLargeSmall": lambda: jet_engine(r"Models\Cubes\large\AtmosphericThrusterSmall.mwm"),
    "GWDieselJetSmallLarge": lambda: jet_engine(r"Models\Cubes\small\AtmosphericThrusterLarge.mwm"),
    "GWDieselJetSmallSmall": lambda: jet_engine(r"Models\Cubes\small\AtmosphericThrusterSmall.mwm"),
    "GWJerryCan": jerry_can,
}

# block sizes for the jet engines / small blocks that the probe bbox under-reports (thrusters are deeper than their model)
BLOCK_HALF = {
    r"Models\Cubes\large\AtmosphericThrusterLarge.mwm": (3.75, 3.75, 6.25),
    r"Models\Cubes\large\AtmosphericThrusterSmall.mwm": (1.25, 1.25, 3.75),
    r"Models\Cubes\small\AtmosphericThrusterLarge.mwm": (0.75, 0.75, 1.25),
    r"Models\Cubes\small\AtmosphericThrusterSmall.mwm": (0.25, 0.25, 0.75),
}
_ext = ext


def ext(src):  # noqa: F811
    return np.array(BLOCK_HALF[src]) if src in BLOCK_HALF else _ext(src)


def main():
    args = sys.argv[1:]
    out = args[0] if args and not args[0].startswith("--") else os.path.join(HERE, "out")
    icons = args[args.index("--icons") + 1] if "--icons" in args else None
    preview = args[args.index("--preview") + 1] if "--preview" in args else None
    only = set(args[args.index("--only") + 1].split(",")) if "--only" in args else None
    os.makedirs(out, exist_ok=True)
    for name, fn in MODELS.items():
        if only and name not in only:
            continue
        mesh, src = fn()
        nv = write_gwm(mesh, os.path.join(out, "GWOil_" + name + ".gwm"), src)
        line = "%-28s %6d tris %7d verts" % (name, mesh.tri_count(), nv)
        if src != "-":
            half = ext(src)
            mn, mx = mesh.bounds()
            over = np.maximum(mx - half, -half - mn)
            line += "  overhang x%.2f y%.2f z%.2f" % tuple(over)
            for k, frac in enumerate((0.33, 0.66, 1.0)):
                st = construction_stage(mesh, frac * 0.85 if k < 2 else 0.97, SCAFFOLD, half)
                write_gwm(st, os.path.join(out, "GWOil_%s_C%d.gwm" % (name, k + 1)), src)
        print(line)
        if icons:
            os.makedirs(icons, exist_ok=True)
            render_icon(mesh, ICON_COLORS, 256).save(os.path.join(icons, name + ".png"))
        if preview:
            os.makedirs(preview, exist_ok=True)
            render_icon(mesh, ICON_COLORS, 512, 2).save(os.path.join(preview, name + ".png"))


if __name__ == "__main__":
    main()
