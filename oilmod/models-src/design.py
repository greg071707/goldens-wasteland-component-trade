#!/usr/bin/env python3
"""GW Oil Industry model designs: real-world style equipment, built from simple primitives.

    python3 design.py <gwm out dir> [--icons <icon dir>] [--preview <png dir>] [--only name,...] [--jobs N]
    python3 design.py --marine-styles <png dir>     (modular Marine Engine: style-A/B/C.png, front + 2 middles + back)

Writes one .gwm per model (+ 3 build stages) for oilmod/modelmaker, and renders SE-style build-menu icons.
Ports: every conveyor port / upgrade port of the vanilla model we take dummies from gets a matching port flange,
so the visible connection points sit exactly where the game connects conveyors.
"""
import math
import os
import re
import sys

if "--jobs" in sys.argv:          # one maths thread per worker, or N workers x all cores fight over the CPU
    for _v in ("OMP_NUM_THREADS", "OPENBLAS_NUM_THREADS", "MKL_NUM_THREADS", "VECLIB_MAXIMUM_THREADS"):
        os.environ.setdefault(_v, "1")
import numpy as np  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from geom import Mesh, write_gwm, construction_stage, settle_inside, render_icon, rot_to, fix_coplanar, separate, fights  # noqa: E402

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


def port_dummy(m, name, t, normal, size):
    """Add a conveyor port dummy (name decides the kind: detector_conveyor_N has an inventory link,
    detector_conveyorline_N passes gas/items only, *_small_* is a small port). t sits on the block face."""
    n = np.asarray(normal, float)
    n = n / np.linalg.norm(n)
    u = rot_to(n) @ np.array([1.0, 0, 0])
    w = np.cross(n, u)
    m.dummies.append((name, u * size / 2, w * size / 2, n * size * 0.08, np.asarray(t, float)))
    return m


def port_flanges(m, src, kinds=("detector_conveyor", "detector_upgrade"), brace=False):
    """Square port frame at each conveyor/upgrade port of the vanilla model src (and of the mesh's own dummies).
    brace: also run frame bars across the block face through the port, so ports that would float are held by a frame."""
    half = ext(src) if src != "-" else None
    for name, r1, r2, r3, t in list(DUMMIES.get(src, [])) + list(m.dummies):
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


# ------------------------------------------------------------------------------- v0.3 thrusters (vanilla style)

def panel_seams(m, mn, mx, axis_skip, inset, mat=VDARK, n=2, w=None):
    """Thin dark panel lines on the side faces of the box mn..mx (not on faces along axis_skip)."""
    mn, mx = np.asarray(mn, float), np.asarray(mx, float)
    size = mx - mn
    w = w if w is not None else max(0.01, min(size) * 0.012)
    for k in range(3):
        if k == axis_skip:
            continue
        others = [j for j in range(3) if j != k]
        for sgn in (-1, 1):
            face = mx[k] if sgn > 0 else mn[k]
            # seams run along axis_skip, spaced along the remaining axis
            run = axis_skip
            across = [j for j in others if j != run][0]
            for i in range(1, n + 1):
                c = mn.copy()
                c[k] = face + sgn * w * 0.3
                c[across] = mn[across] + size[across] * i / (n + 1)
                a = c.copy(); a[run] = mn[run] + inset
                b = c.copy(); b[run] = mx[run] - inset
                up = np.zeros(3); up[k] = 1
                m.beam(mat, a, b, w, w, up)
    return m


def diesel_thruster(m, hx, h, exit_r, detail=1.0):
    """Vanilla-style diesel thruster, firing towards -Z, mounted at +Z (back face carries the conveyor ports).
    hx = half width, h = half depth."""
    zb = h                       # back (mount) face
    zh = h * 0.42                # front of the square housing
    bev = hx * 0.14
    # square armoured housing, colourable, with dark trim
    m.bevel_box(PAINT, (-hx * 0.99, -hx * 0.99, zh), (hx * 0.99, hx * 0.99, zb - h * 0.06), bev)
    m.bevel_box(DARK, (-hx * 0.96, -hx * 0.96, zb - h * 0.07), (hx * 0.96, hx * 0.96, zb), bev * 0.8)       # back plate
    m.cyl(DARK, DARK, (0, 0, zh + h * 0.01), (0, 0, -1), hx * 0.9, h * 0.05, 40)  # front mounting ring
    if detail > 0.5:
        for k in range(4):           # vent slots on each side
            a = k * math.pi / 2
            d = np.array([math.cos(a), math.sin(a), 0.0])
            t = np.array([-math.sin(a), math.cos(a), 0.0])
            for i in range(5):
                c = d * hx * 0.99 + t * hx * (-0.44 + i * 0.22) + np.array([0, 0, (zh + zb) / 2])
                m.obox(VDARK, c, d * hx * 0.01, t * hx * 0.06, np.array([0, 0, (zb - zh) * 0.25]))
    # shroud from the housing down to the chamber
    rs0 = hx * 0.86
    rc = exit_r * 0.55
    zs0 = zh - h * 0.04
    zs1 = zs0 - h * 0.22
    m.frustum(PAINT, None, None, (0, 0, zs0), (0, 0, -1), rs0, rc * 1.15, zs0 - zs1, 40)
    if detail > 0.5:
        m.bolts_ring(STEEL, (0, 0, zs0 - h * 0.01), (0, 0, -1), rs0 * 0.93, 16, hx * 0.035)
        for k in range(8):           # stiffening ribs on the shroud
            a = 2 * math.pi * (k + 0.5) / 8
            d = np.array([math.cos(a), math.sin(a), 0])
            m.beam(DARK, d * rs0 * 0.98 + np.array([0, 0, zs0]), d * rc * 1.2 + np.array([0, 0, zs1]), hx * 0.05, hx * 0.04, d)
    m.cyl(YELLOW, None, (0, 0, zs1), (0, 0, -1), rc * 1.16, h * 0.05, 32)
    m.cyl(DARK, DARK, (0, 0, zs1 - h * 0.05), (0, 0, -1), rc * 1.1, h * 0.05, 32)
    # bell nozzle: dark outer, sooty inner, ribs and a steel lip
    z0 = zs1 - h * 0.1
    z1 = -h * 0.985
    n = 8
    zs = np.linspace(z0, z1, n + 1)
    rt = rc
    rs = [rt + (exit_r - rt) * ((z0 - z) / (z0 - z1)) ** 0.7 for z in zs]
    for i in range(n):
        L = zs[i] - zs[i + 1]
        m.frustum(DARK, None, None, (0, 0, zs[i]), (0, 0, -1), rs[i], rs[i + 1], L, 40)
        m.frustum(SOOT, None, None, (0, 0, zs[i]), (0, 0, -1), rs[i] * 0.95, rs[i + 1] * 0.95, L, 40)
    m.torus_arc(STEEL, (0, 0, z1), (0, 0, 1), (1, 0, 0), exit_r * 0.985, exit_r * 0.03, 2 * math.pi, 40, 8)
    if detail > 0.5:
        for k in range(16):
            a = 2 * math.pi * k / 16
            d = np.array([math.cos(a), math.sin(a), 0])
            pts = [d * rs[i] * 1.005 + np.array([0, 0, zs[i]]) for i in range(0, n + 1, 2)]
            for i in range(len(pts) - 1):
                m.beam(VDARK, pts[i], pts[i + 1], exit_r * 0.03, exit_r * 0.02, d)
        mid = n // 2
        m.torus_arc(STEEL, (0, 0, zs[mid]), (0, 0, 1), (1, 0, 0), rs[mid] * 1.02, exit_r * 0.025, 2 * math.pi, 40, 8)
    return m


def thruster(src, detail):  # noqa: F811
    hx, hy, hz = ext(src)
    t, fl = _flame(src)
    m = Mesh()
    diesel_thruster(m, hx, hz, hx * 0.9, detail)
    port_flanges(m, src)
    return m, src


JET_PORTS = {   # rear (mount face) conveyor ports the vanilla atmospheric models lack
    r"Models\Cubes\large\AtmosphericThrusterLarge.mwm": ("detector_conveyorline_1", 2.37),
    r"Models\Cubes\large\AtmosphericThrusterSmall.mwm": ("detector_conveyorline_1", 2.37),
    r"Models\Cubes\small\AtmosphericThrusterLarge.mwm": ("detector_conveyorline_1", 1.4),
    r"Models\Cubes\small\AtmosphericThrusterSmall.mwm": ("detector_conveyorline_small_1", 0.47),
}


def diesel_jet(m, hx, hz, detail=1.0):
    """Vanilla-style diesel turbojet: square intake housing at the back (+Z, conveyor port), round nacelle,
    petal exhaust nozzle at the front (-Z)."""
    zb = hz
    zh = hz * 0.25                    # front of the housing
    bev = hx * 0.14
    m.bevel_box(PAINT, (-hx * 0.99, -hx * 0.99, zh), (hx * 0.99, hx * 0.99, zb - hz * 0.04), bev)
    m.bevel_box(DARK, (-hx * 0.96, -hx * 0.96, zb - hz * 0.045), (hx * 0.96, hx * 0.96, zb), bev * 0.8)
    # intake grilles on all four sides
    gz0, gz1 = zh + (zb - zh) * 0.18, zb - (zb - zh) * 0.22
    for k in range(4):
        a = k * math.pi / 2
        d = np.array([math.cos(a), math.sin(a), 0.0])
        t = np.array([-math.sin(a), math.cos(a), 0.0])
        zc = (gz0 + gz1) / 2
        m.obox(VDARK, d * hx * 0.985 + np.array([0, 0, zc]), d * hx * 0.02, t * hx * 0.62, np.array([0, 0, (gz1 - gz0) / 2]))
        m.obox(DARK, d * hx * 0.995 + t * hx * 0.66 + np.array([0, 0, zc]), d * hx * 0.012, t * hx * 0.05, np.array([0, 0, (gz1 - gz0) / 2 + hx * 0.05]))
        m.obox(DARK, d * hx * 0.995 - t * hx * 0.66 + np.array([0, 0, zc]), d * hx * 0.012, t * hx * 0.05, np.array([0, 0, (gz1 - gz0) / 2 + hx * 0.05]))
        if detail > 0.5:
            ns = 7
            for i in range(ns):
                z = gz0 + (gz1 - gz0) * (i + 0.5) / ns
                m.obox(GRATE if i % 2 else DARK, d * hx * 0.982 + np.array([0, 0, z]), d * hx * 0.012, t * hx * 0.61, np.array([0, 0, (gz1 - gz0) / ns * 0.28]))
    # transition collar and nacelle
    R = hx * 0.84
    m.bevel_box(DARK, (-hx * 0.9, -hx * 0.9, zh - hz * 0.04), (hx * 0.9, hx * 0.9, zh + hz * 0.005), bev * 0.7)
    zn = zh - hz * 0.04
    zx = -hz * 0.55                    # end of the nacelle
    m.cyl(PAINT, None, (0, 0, zn), (0, 0, -1), R, zn - zx, 40)
    if detail > 0.5:
        m.bolts_ring(STEEL, (0, 0, zn), (0, 0, -1), R * 1.04, 16, hx * 0.035)
        for z in (zn - (zn - zx) * 0.35, zn - (zn - zx) * 0.7):
            m.cyl(DARK, None, (0, 0, z), (0, 0, -1), R * 1.012, hz * 0.025, 40)
        m.cyl(YELLOW, None, (0, 0, zx + hz * 0.08), (0, 0, -1), R * 1.012, hz * 0.03, 40)
        # access hatch panels
        for sx in (-1, 1):
            m.obox(DARK, (sx * R * 1.0, 0, (zn + zx) / 2), (R * 0.02, 0, 0), (0, R * 0.32, 0), (0, 0, (zn - zx) * 0.18))
    # petal (iris) nozzle
    np_ = 18
    zp0, zp1 = zx, -hz * 0.985
    r0, r1 = R * 0.97, R * 0.72
    m.frustum(SOOT, None, None, (0, 0, zp0), (0, 0, -1), r0 * 0.92, r1 * 0.92, zp0 - zp1, 36)
    for k in range(np_):
        a = 2 * math.pi * (k + 0.5) / np_
        d = np.array([math.cos(a), math.sin(a), 0])
        tng = np.array([-math.sin(a), math.cos(a), 0])
        p0 = d * r0 + np.array([0, 0, zp0])
        p1 = d * r1 + np.array([0, 0, zp1])
        ax = (p1 - p0) / 2
        wid = 2 * math.pi * (r0 + r1) / 2 / np_ * 0.62
        m.obox(DARK if k % 2 else STEEL, (p0 + p1) / 2, ax, tng * wid, d * hx * 0.015)
    m.torus_arc(STEEL, (0, 0, zp0), (0, 0, 1), (1, 0, 0), r0, hx * 0.03, 2 * math.pi, 36, 8)
    # turbine cone seen through the exhaust
    m.frustum(STEEL, None, None, (0, 0, zx + hz * 0.2), (0, 0, -1), R * 0.4, R * 0.08, zx + hz * 0.2 - zp1 - hz * 0.02, 24)
    m.cyl(VDARK, VDARK, (0, 0, zx + hz * 0.25), (0, 0, -1), R * 0.88, hz * 0.03, 36)
    return m


def jet_engine(src):  # noqa: F811
    hx, hy, hz = ext(src)
    m = Mesh()
    diesel_jet(m, hx, hz, 0 if hx < 0.3 else 1)
    name, size = JET_PORTS[src]
    port_dummy(m, name, (0, 0, hz), (0, 0, 1), size)
    port_flanges(m, src)
    return m, src


# ---------------------------------------------------- v0.3 marine diesel engine + shaft generator + drive shafts
# Large-grid sizes (small grid = same model x0.2):
#   engine    3x4x6 cells  half (3.75, 5, 7.5)   crank axis y=-1.25, shaft port (0,-1.25,+7.5) facing +Z
#   generator 3x3x4 cells  half (3.75, 3.75, 5)  axis y=0, ports (0,0,-5) and (0,0,+5)
#   shafts    1x1x1 / 1x1x3, ports at the two Z faces
# The engine's shaft port lines up with the generator's -Z port when both stand on the same floor.

def scaled(m, s, small_ports):
    out = m.transformed(None, (0, 0, 0), s)
    for name, r1, r2, r3, t in m.dummies:
        if small_ports and name.startswith("detector_conveyor"):
            name = name.replace("detector_conveyorline_", "detector_conveyorline_small_").replace("detector_conveyor_", "detector_conveyor_small_")
        out.dummies.append((name, r1 * s, r2 * s, r3 * s, t * s))
    return out


def terminal_dummy(m, name, ctr, normal):
    n = np.asarray(normal, float)
    u = rot_to(n) @ np.array([1.0, 0, 0])
    w = np.cross(n, u)
    m.dummies.append((name, u * 0.35, w * 0.45, n * 0.3, np.asarray(ctr, float)))


def marine_engine(v4=False):
    """Two-stroke crosshead engine as on a cargo ship: bedplate, A-frame crankcase with doors, cylinder block,
    six cylinder covers with exhaust valves, exhaust and scavenge-air receivers, turbocharger, walkway, flywheel."""
    m = Mesh()
    HX, HY, HZ = 3.75, 5.0, 7.5
    ya = -1.25                                         # crank / shaft axis
    yb = -HY
    ncyl, z0, pitch = 6, -5.6, 1.85                    # cylinder centres along Z
    zc = [z0 + i * pitch for i in range(ncyl)]
    zf, zr = -6.8, zc[-1] + 1.0                        # engine body front / rear (flywheel behind)
    # bedplate and holding-down chocks
    m.bevel_box(DARK, (-2.9, yb + (0.33 if v4 else 0), zf - 0.4), (2.9, yb + 0.9, zr + 1.6), 0.12)
    for z in np.arange(zf - 0.1, zr + 1.5, 0.9):
        for sx in (-1, 1):
            m.box(VDARK, (sx * 3.05 - 0.15, yb, z - 0.18), (sx * 3.05 + 0.15, yb + 0.5, z + 0.18))
    # A-frame crankcase
    if v4:                                            # open frame: sump below, entablature above, crossheads visible
        m.bevel_box(PAINT, (-2.6, yb + 0.9, zf), (2.6, -2.15, zr), 0.12)
        m.bevel_box(PAINT, (-2.6, 0.3, zf), (2.6, 0.6, zr), 0.08)
        for z in (zf, zr):
            m.bevel_box(PAINT, (-2.6, -2.2, z - 0.15 if z == zr else z), (2.6, 0.35, z + 0.15 if z == zf else z), 0.06)
    else:
        m.bevel_box(PAINT, (-2.6, yb + 0.9, zf), (2.6, 0.6, zr), 0.18)
    for z in ([] if v4 else zc):                      # crankcase doors both sides + relief valves
        for sx in (-1, 1):
            m.bevel_box(DARK, (sx * 2.6 - 0.06, -3.4, z - 0.55), (sx * 2.6 + 0.06, -0.4, z + 0.55), 0.04)
            m.cyl(STEEL, STEEL, (sx * 2.66, -1.9, z), (sx, 0, 0), 0.22, 0.12, 16)
    for z in [zf] + [(a + b) / 2 for a, b in zip(zc, zc[1:])] + [zr]:          # frame columns
        for sx in (-1, 1):
            m.box(VDARK, (sx * 2.62 - 0.1, yb + 0.9, z - 0.12), (sx * 2.62 + 0.1, 0.6, z + 0.12))
            if v4:                                    # A-frame legs with diagonal stays
                m.bevel_box(PAINT, (sx * 2.2 - 0.22, -2.2, z - 0.16), (sx * 2.2 + 0.22, 0.3, z + 0.16), 0.04)
                m.beam(DARK, (sx * 2.2, -2.1, z), (sx * 1.0, 0.25, z), 0.14, 0.14, (0, 0, 1))
    # cylinder frame + jackets
    m.bevel_box(PAINT, (-2.1, 0.6, zf + 0.1), (2.1, 2.5, zr - 0.1), 0.15)
    m.box(DARK, (-2.25, 0.55, zf), (2.25, 0.7, zr))
    for z in zc:
        m.cyl(PAINT, None, (0, 2.5, z), (0, 1, 0), 0.82, 0.35, 28)               # liner top / jacket
        m.cyl(DARK, DARK, (0, 2.85, z), (0, 1, 0), 0.92, 0.35, 28)                # cylinder cover
        m.bolts_ring(STEEL, (0, 3.2, z), (0, 1, 0), 0.8, 12, 0.07)
        m.cyl(VDARK, VDARK, (0, 3.2, z), (0, 1, 0), 0.42, 0.75, 20)               # exhaust valve housing
        m.cyl(STEEL, STEEL, (0, 3.95, z), (0, 1, 0), 0.24, 0.55, 16)              # hydraulic actuator
        m.cyl(DARK, DARK, (0, 4.5, z), (0, 1, 0), 0.3, 0.12, 16)
        m.pipe(STEEL, [np.array([0.55, 3.0, z]), np.array([1.25, 3.0, z]), np.array([1.25, 2.6, z])], 0.06, 0.15, 8)   # fuel valves/injection pipes
        m.pipe(DARK, [np.array([-0.3, 3.55, z]), np.array([-1.6, 3.55, z]), np.array([-2.35, 3.1, z])], 0.28, 0.5, 14)  # exhaust branch
    # exhaust receiver (big, -X side, top) and scavenge-air receiver below it
    m.cyl(DARK, DARK, (-2.75, 3.1, zf - 0.2), (0, 0, 1), 0.85, zr - zf + 0.2, 32)
    m.dome(DARK, (-2.75, 3.1, zf - 0.2), (0, 0, -1), 0.85, 0.3, 32, 4)
    m.dome(DARK, (-2.75, 3.1, zr), (0, 0, 1), 0.85, 0.3, 32, 4)
    for z in np.linspace(zf, zr - 0.2, 7):
        m.cyl(STEEL, None, (-2.75, 3.1, z), (0, 0, 1), 0.88, 0.08, 32)
    m.cyl(PAINT, PAINT, (-2.75, 1.3, zf), (0, 0, 1), 0.6, zr - zf, 28)
    for z in zc:
        m.box(PAINT, (-2.5, 1.0, z - 0.3), (-2.05, 1.6, z + 0.3))
    # turbocharger + air cooler at the front end
    tc = np.array([-1.6, 3.3, -6.6])
    m.cyl(STEEL, STEEL, tc + np.array([-1.0, 0, 0]), (1, 0, 0), 0.72, 0.9, 28)    # turbine casing
    m.cyl(PAINT, PAINT, tc + np.array([-0.1, 0, 0]), (1, 0, 0), 0.5, 0.5, 24)
    m.cyl(SHINY, SHINY, tc + np.array([0.4, 0, 0]), (1, 0, 0), 0.82, 0.7, 28)     # compressor
    m.ring(GRATE, tc + np.array([1.1, 0, 0]), (1, 0, 0), 0.1, 0.7, 24)            # intake filter face
    m.pipe(DARK, [tc + np.array([-1.0, 0, 0.0]), np.array([-2.75, 3.3, -6.6]), np.array([-2.75, 3.1, zf - 0.6])], 0.42, 0.6, 16)
    m.pipe(SOOT, [tc + np.array([-1.4, 0.55, 0]), tc + np.array([-1.4, 1.5, 0])], 0.35, None, 16)   # exhaust uptake
    m.bevel_box(PAINT, (-2.0, -0.6, -7.45), (0.6, 2.2, zf - 0.05), 0.1)           # scavenge air cooler
    for x in np.linspace(-1.8, 0.4, 9):
        m.box(GRATE, (x - 0.08, -0.4, -7.47), (x + 0.08, 2.0, -7.43))
    m.pipe(PAINT, [tc + np.array([0.4, -0.8, 0]), np.array([-0.2, 2.2, -6.6])], 0.3, None, 14)
    m.pipe(PAINT, [np.array([-1.6, -0.6, -7.0]), np.array([-2.75, 0.0, -7.0]), np.array([-2.75, 1.3, zf - 0.3])], 0.3, 0.5, 14)
    # fuel pump/supply rail along +X, with the fuel inlet down to the floor ports
    m.cyl(STEEL, STEEL, (1.9, 2.2, zf), (0, 0, 1), 0.12, zr - zf, 10)
    m.pipe(STEEL, [np.array([1.9, 2.2, zf + 0.2]), np.array([2.0, 0.8, -6.4]), np.array([2.0, -3.6, -6.4]), np.array([0, -4.1, -6.25])], 0.12, 0.35, 10)
    # walkway on the +X (manoeuvring) side with railing and a ladder
    m.box(GRATE, (2.62, 0.55, zf - 0.3), (3.7, 0.65, zr + 0.2))
    for z in np.arange(zf, zr + 0.1, 1.5):
        m.beam(DARK, (2.65, 0.5, z), (3.6, -0.6, z), 0.1)
    m.railing(YELLOW, [(3.62, 0.65, zf - 0.25), (3.62, 0.65, zr + 0.15)], 1.0, 0.04)
    m.railing(YELLOW, [(2.7, 0.65, zr + 0.15), (3.62, 0.65, zr + 0.15)], 1.0, 0.04)
    m.ladder(YELLOW, (3.3, yb + 0.05, zf - 0.55), 0.6 - yb, 0.5, (0, 0, -1), 0.3, 0.035)
    # control stand (terminal) at the front of the walkway
    m.bevel_box(DARK, (2.9, 0.65, zf + 0.2), (3.55, 1.85, zf + 0.75), 0.05)
    m.box(GLASS, (2.88, 1.25, zf + 0.3), (2.9, 1.7, zf + 0.65))
    terminal_dummy(m, "detector_terminal_1", (3.0, 1.45, zf + 0.47), (-1, 0, 0))
    # flywheel, turning gear and output shaft / coupling
    if not v4:
        m.cyl(VDARK, VDARK, (0, ya, zr), (0, 0, 1), 2.25, 0.5, 48)
        m.cyl(DARK, None, (0, ya, zr + 0.05), (0, 0, 1), 2.28, 0.4, 48)
        for k in range(24):                                                    # turning marks
            a = 2 * math.pi * k / 24
            m.box(YELLOW, (2.29 * math.cos(a) - 0.04, ya + 2.29 * math.sin(a) - 0.04, zr + 0.1), (2.29 * math.cos(a) + 0.04, ya + 2.29 * math.sin(a) + 0.04, zr + 0.4))
    m.bevel_box(DARK, (1.6, yb + 0.9, zr + 0.6), (2.6, -2.2, zr + 1.5), 0.06)   # turning gear
    se = HZ - (0.62 if v4 else 0.15)
    m.cyl(STEEL, STEEL, (0, ya, zr + 0.5), (0, 0, 1), 0.65, se - zr - 0.5, 32)
    m.cyl(DARK, DARK, (0, ya, se - 0.4), (0, 0, 1), 1.05, 0.4, 36)               # coupling flange
    m.bolts_ring(STEEL, (0, ya, se), (0, 0, 1), 0.85, 10, 0.08)
    m.bevel_box(DARK, (-1.1, yb, zr + 0.9), (1.1, ya - 0.7, zr + 1.6), 0.08)     # thrust bearing pedestal
    if v4:
        return m
    # ports: two fuel inlets (bottom and -X side at the front), shaft output at the back
    port_dummy(m, "detector_conveyor_1", (0, -HY, -6.25), (0, -1, 0), 2.37)
    port_dummy(m, "detector_conveyor_2", (-HX, -3.75, -6.25), (-1, 0, 0), 2.37)
    port_dummy(m, "detector_conveyor_3", (HX, -3.75, -6.25), (1, 0, 0), 2.37)
    port_dummy(m, "detector_conveyor_4", (0, ya, HZ), (0, 0, 1), 2.37)
    port_flanges(m, "-")
    # pipe stubs from the side fuel ports into the bedplate
    for sx in (-1, 1):
        m.cyl(STEEL, STEEL, (sx * 2.9, -3.75, -6.25), (sx, 0, 0), 0.25, HX - 2.9 - 0.12, 12)
    return m


def shaft_generator():
    """Shaft-driven alternator: ribbed housing on a bedplate, bearing pedestals at both ends, air cooler on top."""
    m = Mesh()
    HX, HY, HZ = 3.75, 3.75, 5.0
    R = 2.55
    m.bevel_box(DARK, (-3.3, -HY, -4.4), (3.3, -HY + 0.6, 4.4), 0.1)            # bedplate
    for sx in (-1, 1):                                                           # feet
        m.box(PAINT, (sx * 2.6 - 0.5, -HY + 0.6, -3.0), (sx * 2.6 + 0.5, -1.2, 3.0))
    m.cyl(PAINT, None, (0, 0, -3.1), (0, 0, 1), R, 6.2, 48)
    m.cyl(DARK, DARK, (0, 0, -3.3), (0, 0, 1), R * 0.92, 0.2, 48)
    m.cyl(DARK, DARK, (0, 0, 3.1), (0, 0, 1), R * 0.92, 0.2, 48)
    for z in np.linspace(-2.7, 2.7, 9):                                           # cooling ribs
        m.cyl(DARK, None, (0, 0, z - 0.06), (0, 0, 1), R + 0.08, 0.12, 48)
    for k in range(4):                                                            # lifting lugs
        a = math.pi / 4 + k * math.pi / 2
        if math.sin(a) > 0:
            m.box(YELLOW, (R * 0.7 * math.cos(a) - 0.1, R * 0.7 * math.sin(a), -3.2), (R * 0.7 * math.cos(a) + 0.1, R * 0.7 * math.sin(a) + 0.5, -2.9))
    # air-to-water cooler and terminal box on top
    m.bevel_box(PAINT, (-1.6, R - 0.3, -2.6), (1.6, HY - 0.05, 2.6), 0.1)
    for z in np.linspace(-2.2, 2.2, 12):
        m.box(GRATE, (-1.62, R + 0.1, z - 0.08), (1.62, HY - 0.3, z + 0.08))
    m.pipe(STEEL, [np.array([1.6, HY - 0.4, -1.8]), np.array([2.3, HY - 0.4, -1.8]), np.array([2.3, -2.6, -1.8])], 0.1, 0.3, 10)
    m.pipe(STEEL, [np.array([1.6, HY - 0.4, 1.8]), np.array([2.3, HY - 0.4, 1.8]), np.array([2.3, -2.6, 1.8])], 0.1, 0.3, 10)
    m.bevel_box(DARK, (R - 0.2, -0.6, -1.0), (R + 0.6, 0.9, 1.0), 0.06)          # terminal box (+X)
    m.box(YELLOW, (R + 0.6, 0.6, -0.25), (R + 0.62, 0.8, 0.25))
    for z in (-0.6, 0.0, 0.6):                                                    # cable glands + cables to the floor
        m.pipe(RUBBER, [np.array([R + 0.3, -0.6, z]), np.array([R + 0.3, -1.4, z]), np.array([R + 0.7, -2.4, z]), np.array([R + 0.7, -HY + 0.6, z])], 0.09, 0.3, 8)
    terminal_dummy(m, "detector_terminal_1", (R + 0.62, 0.15, 0.0), (1, 0, 0))
    # bearing pedestals + shaft through both ends, coupling flanges at the ports
    for s in (-1, 1):
        m.bevel_box(DARK, (-0.9, -HY + 0.6, s * 3.35 - 0.4), (0.9, 0.6, s * 3.35 + 0.4), 0.08)
        m.cyl(VDARK, VDARK, (0, 0, s * 3.35 - 0.45), (0, 0, 1), 0.85, 0.9, 32)
        m.cyl(STEEL, None, (0, 0, s * 3.8 - (0.6 if s > 0 else 0)), (0, 0, 1), 0.55, 0.6, 28)
        m.cyl(DARK, DARK, (0, 0, s * (HZ - 0.2) - 0.2), (0, 0, 1), 1.0, 0.4, 36)
        m.bolts_ring(STEEL, (0, 0, s * (HZ - 0.02)), (0, 0, s), 0.82, 10, 0.08)
    port_dummy(m, "detector_conveyor_1", (0, 0, -HZ), (0, 0, -1), 2.37)
    port_dummy(m, "detector_conveyor_2", (0, 0, HZ), (0, 0, 1), 2.37)
    port_flanges(m, "-")
    return m


def drive_shaft(cells):
    """Intermediate shaft: steel shaft on bearing pedestals with a base frame, coupling flanges at both ends."""
    m = Mesh()
    H = 1.25
    HZ = 1.25 * cells
    r = 0.42
    m.cyl(STEEL, None, (0, 0, -HZ + 0.25), (0, 0, 1), r, 2 * HZ - 0.5, 32)
    for s in (-1, 1):
        m.cyl(DARK, DARK, (0, 0, s * (HZ - 0.12) - 0.13), (0, 0, 1), 0.95, 0.26, 36)
        m.bolts_ring(STEEL, (0, 0, s * (HZ - 0.01)), (0, 0, s), 0.78, 8, 0.07)
    nb = 1 if cells == 1 else 2
    zs = [0.0] if nb == 1 else [-HZ + 1.6, HZ - 1.6]
    for z in zs:
        m.bevel_box(PAINT, (-0.75, -H, z - 0.35), (0.75, -0.35, z + 0.35), 0.06)      # pedestal
        m.cyl(PAINT, PAINT, (0, 0, z - 0.35), (0, 0, 1), 0.68, 0.7, 28)               # bearing housing
        m.cyl(DARK, None, (0, 0, z - 0.37), (0, 0, 1), 0.7, 0.08, 28)
        m.cyl(DARK, None, (0, 0, z + 0.29), (0, 0, 1), 0.7, 0.08, 28)
        m.cyl(YELLOW, YELLOW, (0, 0.68, z), (0, 1, 0), 0.08, 0.12, 10)                 # grease nipple
    m.box(DARK, (-1.1, -H, -HZ + 0.3), (1.1, -H + 0.18, HZ - 0.3))                     # base frame
    for sx in (-1, 1):
        m.box(VDARK, (sx * 1.0 - 0.1, -H, -HZ + 0.3), (sx * 1.0 + 0.1, -H + 0.35, HZ - 0.3))
    # yellow safety guard over the shaft between the bearings
    for z0_, z1_ in ([(-HZ + 0.4, -0.45), (0.45, HZ - 0.4)] if nb == 1 else [(-HZ + 0.4, zs[0] - 0.45), (zs[0] + 0.45, zs[1] - 0.45), (zs[1] + 0.45, HZ - 0.4)]):
        if z1_ - z0_ > 0.2:
            m.frustum(YELLOW, None, None, (0, 0, z0_), (0, 0, 1), 0.62, 0.62, z1_ - z0_, 24, True, math.radians(160), math.radians(380))
    port_dummy(m, "detector_conveyorline_1", (0, 0, -HZ), (0, 0, -1), 2.37)
    port_dummy(m, "detector_conveyorline_2", (0, 0, HZ), (0, 0, 1), 2.37)
    return m


def _big(fn, small):
    m = fn()
    return (scaled(m, 0.2, True) if small else m), "-"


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
    "GWMarineEngineLarge": lambda: _big(marine_engine, False),
    "GWMarineEngineSmall": lambda: _big(marine_engine, True),
    "GWShaftGeneratorLarge": lambda: _big(shaft_generator, False),
    "GWShaftGeneratorSmall": lambda: _big(shaft_generator, True),
    "GWDriveShaftLarge": lambda: _big(lambda: drive_shaft(1), False),
    "GWDriveShaftLarge3": lambda: _big(lambda: drive_shaft(3), False),
    "GWDriveShaftSmall": lambda: _big(lambda: drive_shaft(1), True),
    "GWDriveShaftSmall3": lambda: _big(lambda: drive_shaft(3), True),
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


BIG_HALF = {}
for _n_, _h_ in (("GWMarineEngine", (3.75, 5.0, 7.5)), ("GWShaftGenerator", (3.75, 3.75, 5.0)), ("GWDriveShaft", (1.25, 1.25, 1.25)), ("GWDriveShaft3", (1.25, 1.25, 3.75))):
    _base, _three = (_n_[:-1], True) if _n_.endswith("3") else (_n_, False)
    BIG_HALF[_base + "Large" + ("3" if _three else "")] = _h_
    BIG_HALF[_base + "Small" + ("3" if _three else "")] = tuple(v * 0.2 for v in _h_)


exec(compile(open(os.path.join(HERE, "design_v4.py")).read(), os.path.join(HERE, "design_v4.py"), "exec"))
exec(compile(open(os.path.join(HERE, "design_marine.py")).read(), os.path.join(HERE, "design_marine.py"), "exec"))
exec(compile(open(os.path.join(HERE, "design_fueloil.py")).read(), os.path.join(HERE, "design_fueloil.py"), "exec"))


def build(name):
    """Run a model function: returns (mesh with ports+subpart dummies, src, [(subname, mesh)], preview mesh)."""
    r = MODELS[name]()
    mesh, src = r[0], r[1]
    subs = r[2] if len(r) > 2 else []
    if getattr(mesh, "ports", None):
        finish(mesh, getattr(mesh, "small_scale", None))
    half = ext(src) if src != "-" else BIG_HALF.get(name)
    if half is not None:
        mesh.settled = settle_inside(mesh, half)
    mesh.moved = fix_coplanar(mesh, half)
    for sname, smesh, R, t in subs:
        fix_coplanar(smesh)
    # z-fighting: faces closer than 4 mm (exactly coplanar or nearly), main model and subparts together in block space
    mesh.sep = separate_all([(mesh, np.eye(3), np.zeros(3))] + [(smesh, R, t) for sname, smesh, R, t in subs], half)
    full = Mesh().merge(mesh)
    out = []
    for sname, smesh, R, t in subs:
        f = "GWOil_%s_%s" % (name, sname)
        mesh.dummies.append(("subpart_" + sname, R[:, 0], R[:, 1], R[:, 2], t, {"file": f}))
        full.merge(smesh, R, t)
        out.append((f, smesh))
    return mesh, src, out, full


def separate_all(pieces, half, rounds=6):
    """geom.separate() again while fights are left in the meshes (counted on the result with geom.fights, the same count
    check_coplanar.py gives the written file): each round starts from the moved parts, so the next one usually clears
    what the last could not. If some are still stuck, up to 3 wider rounds (6.5 mm gap, 15 mm moves) shake them loose,
    each followed by normal rounds. Returns (parts moved in all rounds, fights left)."""
    moved = 0
    for wide in range(4):
        if wide:
            moved += separate(pieces, half, gap=0.0065, maxmove=0.015)[0]
        for _ in range(rounds if not wide else 2):
            m, _left = separate(pieces, half)
            moved += m
            left = fights(pieces, 0.0042)          # a little over the checker's 3.95 mm: the written file rounds vertices
            if not left:
                return moved, 0
    return moved, left


def make_one(name, out, icons=None, preview=None):
    """Build one model: write its .gwm, subpart and build-stage files, icon and preview. Returns the log line."""
    mesh, src, subs, full = build(name)
    if name in globals().get("ICON_ONLY", {}):
        if icons:
            os.makedirs(icons, exist_ok=True)
            render_icon(full, ICON_COLORS, 256).save(os.path.join(icons, name + ".png"))
        return None
    nv = write_gwm(mesh, os.path.join(out, "GWOil_" + name + ".gwm"), src)
    for f, smesh in subs:
        write_gwm(smesh, os.path.join(out, f + ".gwm"), "-")
    line = "%-28s %6d tris %7d verts  fix %s sep %s settle %s" % (name, mesh.tri_count(), nv, getattr(mesh, "moved", ""), getattr(mesh, "sep", ""), getattr(mesh, "settled", ""))
    half = ext(src) if src != "-" else BIG_HALF.get(name)
    if half is not None:
        half = np.asarray(half, float)
        mn, mx = full.bounds()
        over = np.maximum(mx - half, -half - mn)
        line += "  overhang x%.2f y%.2f z%.2f" % tuple(over)
        for k, frac in enumerate((0.33, 0.66, 1.0)):
            st = construction_stage(full, frac * 0.85 if k < 2 else 0.97, SCAFFOLD, half)
            left = separate_all([(st, np.eye(3), np.zeros(3))], half)[1]
            if left:
                line += "  C%d left %d" % (k + 1, left)
            write_gwm(st, os.path.join(out, "GWOil_%s_C%d.gwm" % (name, k + 1)), src)
    if icons:
        os.makedirs(icons, exist_ok=True)
        render_icon(full, ICON_COLORS, 256).save(os.path.join(icons, name + ".png"))
    if preview:
        os.makedirs(preview, exist_ok=True)
        render_icon(full, ICON_COLORS, 512, 2).save(os.path.join(preview, name + ".png"))
    return line


def _job(a):
    return make_one(*a)


def main():
    """design.py [out dir] [--icons dir] [--preview dir] [--only A,B] [--jobs N]   (--jobs: build N models at once)"""
    args = sys.argv[1:]
    if "--marine-styles" in args:
        for p in marine_style_previews(args[args.index("--marine-styles") + 1]):
            print(p)
        return
    out = args[0] if args and not args[0].startswith("--") else os.path.join(HERE, "out")
    icons = args[args.index("--icons") + 1] if "--icons" in args else None
    preview = args[args.index("--preview") + 1] if "--preview" in args else None
    only = set(args[args.index("--only") + 1].split(",")) if "--only" in args else None
    jobs = int(args[args.index("--jobs") + 1]) if "--jobs" in args else 1
    os.makedirs(out, exist_ok=True)
    names = [n for n in MODELS if not only or n in only]
    work = [(n, out, icons, preview) for n in names]
    if jobs > 1:
        import multiprocessing as mp
        import scipy.spatial  # noqa: F401  load it once before forking: importing it inside a forked worker can fail on macOS
        ctx = mp.get_context(os.environ.get("GWOIL_MP") or ("fork" if "fork" in mp.get_all_start_methods() else "spawn"))  # Windows: spawn
        with ctx.Pool(jobs) as pool:
            for line in pool.imap_unordered(_job, work):
                if line:
                    print(line, flush=True)
    else:
        for w in work:
            line = make_one(*w)
            if line:
                print(line, flush=True)


if __name__ == "__main__" and not os.environ.get("NOMAIN"):
    main()
