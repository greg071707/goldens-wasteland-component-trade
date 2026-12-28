#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""GW Auto Farm model: a 1x1x1 large-grid planter bed with a robot gantry that plants and harvests.

    python3 design.py <gwm out dir> [--icons <icon dir>] [--preview <png dir>]

Uses the oil mod's mesh toolkit (oilmod/models-src/geom.py) and model writer (oilmod/modelmaker).
Space Engineers model space: +X right, +Y up, -Z forward (the block's front). Large cube = 2.5 m, centre at 0.
Ports: bottom face and back face centres (where a neighbour's conveyor port meets a 1x1x1 block).
"""
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "oilmod", "models-src"))
from geom import Mesh, write_gwm, construction_stage, render_icon, rot_to  # noqa: E402

PAINT = "PaintedMetal_Colorable"
DARK = "PaintedMetal_Darker"
VDARK = "PaintedMetal_VeryDark"
YELLOW = "PaintedMetal_Yellow"
STEEL = "Metal_Dull"
CHROME = "Chrome"
RUBBER = "Rubber"
GRATE = "GratingMetallic"
SOIL = "PlantedSoil"            # the vanilla farm plot's soil
LEAF = "PineBranches"           # alpha-masked foliage, sways in the wind
GLASS = "GenericGlass"
EMISSIVE = "Emissive"
SCAFFOLD = "PaintedMetal_Yellow"

ICON_COLORS = {
    PAINT: (138, 144, 150, 0.35), DARK: (92, 96, 100, 0.3), VDARK: (52, 54, 57, 0.25), YELLOW: (214, 168, 40, 0.3),
    STEEL: (158, 158, 152, 0.55), CHROME: (215, 215, 220, 0.95), RUBBER: (30, 30, 30, 0.1), GRATE: (112, 112, 106, 0.3),
    SOIL: (84, 60, 40, 0.05), LEAF: (70, 130, 45, 0.1), GLASS: (150, 190, 210, 0.9), EMISSIVE: (90, 220, 120, 0.2),
}

H = 1.25            # half a large cube
PORT = 2.6          # large conveyor port dummy size (vanilla rows are ~1.3 half-size)


def port_dummy(m, name, t, normal, size=PORT):
    n = np.asarray(normal, float)
    n = n / np.linalg.norm(n)
    u = rot_to(n) @ np.array([1.0, 0, 0])
    w = np.cross(n, u)
    m.dummies.append((name, u * size / 2, w * size / 2, n * size * 0.08, np.asarray(t, float)))


def terminal_dummy(m, name, ctr, normal):
    n = np.asarray(normal, float)
    u = rot_to(n) @ np.array([1.0, 0, 0])
    w = np.cross(n, u)
    m.dummies.append((name, u * 0.35, w * 0.45, n * 0.3, np.asarray(ctr, float)))


def port_frame(m, ctr, normal, size=1.0):
    """Square dark frame with a black hole, flush with the block face, so players see where conveyors connect."""
    n = np.asarray(normal, float)
    u = rot_to(n) @ np.array([1.0, 0, 0])
    w = np.cross(n, u)
    depth = 0.08
    c = np.asarray(ctr, float) - n * depth / 2
    b = size * 0.14
    for s in (-1, 1):
        m.obox(DARK, c + u * s * (size / 2 - b / 2), u * b / 2, w * size / 2, n * depth / 2)
        m.obox(DARK, c + w * s * (size / 2 - b / 2), u * (size / 2 - b), w * b / 2, n * depth / 2)
    m.obox(VDARK, c - n * depth * 0.3, u * (size / 2 - b), w * (size / 2 - b), n * depth * 0.2)


def plant(m, base, h, r, seed):
    """Crossed foliage cards (3 at 60 degrees) with a short stem: reads as a leafy crop from any side."""
    x, y, z = base
    rng = np.random.default_rng(seed)
    a0 = rng.uniform(0, math.pi)
    for k in range(3):
        a = a0 + k * math.pi / 3
        d = np.array([math.cos(a), 0, math.sin(a)]) * r
        lean = np.array([rng.uniform(-0.04, 0.04), 0, rng.uniform(-0.04, 0.04)])
        p0, p1 = np.array(base) - d, np.array(base) + d
        top = np.array([0, h, 0]) + lean
        m.quad(LEAF, p0, p1, p1 + top, p0 + top)
    m.cyl(STEEL, STEEL, (x, y - 0.02, z), (0, 1, 0), 0.012, h * 0.35, seg=6)


def auto_farm():
    m = Mesh()
    # ---- bed: steel base, colourable planter walls, soil
    m.box(DARK, (-H, -H, -H), (H, -H + 0.18, H))                         # base plate
    for s in (-1, 1):                                                   # skids under the base
        m.box(VDARK, (s * 0.95 - 0.1, -H, -H), (s * 0.95 + 0.1, -H + 0.05, H))
    wall_top = -0.55
    t = 0.12
    m.box(PAINT, (-H, -H + 0.18, -H), (H, wall_top, -H + t))           # front wall
    m.box(PAINT, (-H, -H + 0.18, H - t), (H, wall_top, H))             # back wall (below the machinery panel)
    m.box(PAINT, (-H, -H + 0.18, -H + t), (-H + t, wall_top, H - t))   # left
    m.box(PAINT, (H - t, -H + 0.18, -H + t), (H, wall_top, H - t))     # right
    for x0, z0 in ((-H, -H), (H - 0.16, -H), (-H, H - 0.16), (H - 0.16, H - 0.16)):   # corner caps
        m.box(DARK, (x0, wall_top, z0), (x0 + 0.16, wall_top + 0.04, z0 + 0.16))
    soil_y = wall_top - 0.08
    m.box(SOIL, (-H + t, -H + 0.18, -H + t), (H - t, soil_y, H - 0.55))
    # drip line hoses along each row
    rows_z = (-0.85, -0.35, 0.15)
    for z in rows_z:
        m.cyl(RUBBER, RUBBER, (-H + t, soil_y + 0.02, z + 0.12), (1, 0, 0), 0.018, 2 * (H - t), seg=8)
    # ---- crops: 3 rows x 4
    seed = 1
    for zi, z in enumerate(rows_z):
        for xi, x in enumerate((-0.82, -0.28, 0.28, 0.82)):
            h = 0.42 + 0.12 * ((xi + zi) % 3)
            plant(m, (x + 0.04 * (zi - 1), soil_y, z), h, 0.24, seed)
            seed += 1
    # ---- machinery panel along the back: pump, tank, control box (the conveyor port sits in its middle)
    panel_z0 = H - 0.55
    m.box(PAINT, (-H, -H + 0.18, panel_z0), (H, 0.75, H))
    m.bevel_box(DARK, (-H + 0.05, 0.75, panel_z0 + 0.05), (H - 0.05, 0.85, H - 0.05), 0.03)
    port_frame(m, (0, 0, H), (0, 0, 1), 1.0)
    # water tank (front-facing, left) and pump (right) on the panel's front face
    m.cyl(STEEL, STEEL, (-0.8, -0.5, panel_z0 - 0.2), (0, 1, 0), 0.2, 1.05, seg=20)
    m.dome(STEEL, (-0.8, 0.55, panel_z0 - 0.2), (0, 1, 0), 0.2, 0.08)
    for k in range(3):
        m.ring(DARK, (-0.8, -0.35 + k * 0.4, panel_z0 - 0.2), (0, 1, 0), 0.19, 0.215)
    m.pipe(STEEL, [(-0.8, -0.45, panel_z0 - 0.2), (-0.8, -0.45, panel_z0 - 0.45), (-0.8, soil_y + 0.02, panel_z0 - 0.45)], 0.03)
    # pump
    m.cyl(DARK, DARK, (0.75, -0.3, panel_z0 - 0.17), (1, 0, 0), 0.12, 0.35, seg=16)
    m.cyl(YELLOW, YELLOW, (0.55, -0.3, panel_z0 - 0.17), (1, 0, 0), 0.09, 0.2, seg=16)
    m.pipe(STEEL, [(0.55, -0.3, panel_z0 - 0.17), (0.3, -0.3, panel_z0 - 0.17), (0.3, 0.55, panel_z0 - 0.17)], 0.03)
    # control box with a green status screen
    m.box(DARK, (0.25, 0.1, panel_z0 - 0.12), (0.75, 0.6, panel_z0))
    m.box(EMISSIVE, (0.3, 0.2, panel_z0 - 0.125), (0.7, 0.5, panel_z0 - 0.12))
    terminal_dummy(m, "detector_terminal_1", (0.5, 0.35, panel_z0 - 0.15), (0, 0, -1))
    # ---- gantry: 4 posts, two rails along Z, a bridge across X with the plant/harvest head
    post = 0.07
    top = 0.95
    for sx in (-1, 1):
        for z in (-H + 0.08, panel_z0 - 0.05):
            m.box(STEEL, (sx * (H - 0.08) - post, wall_top, z - post), (sx * (H - 0.08) + post, top, z + post))
        m.box(DARK, (sx * (H - 0.09) - 0.08, top, -H + 0.02), (sx * (H - 0.09) + 0.08, top + 0.12, panel_z0 + 0.02))   # rail
        m.box(YELLOW, (sx * (H - 0.09) - 0.085, top + 0.12, -H + 0.02), (sx * (H - 0.09) + 0.085, top + 0.14, -H + 0.2))  # end stop
    m.box(DARK, (-H + 0.02, top + 0.05, panel_z0 - 0.1), (H - 0.02, top + 0.14, panel_z0 + 0.02))   # back cross tie
    bz = -0.3                                                            # bridge position over the middle row
    for sx in (-1, 1):                                                   # carriages on the rails
        m.box(YELLOW, (sx * (H - 0.1) - 0.1, top + 0.1, bz - 0.18), (sx * (H - 0.1) + 0.08, top + 0.26, bz + 0.18))
    m.box(YELLOW, (-H + 0.1, top + 0.14, bz - 0.08), (H - 0.1, top + 0.24, bz + 0.08))              # bridge beam
    m.box(DARK, (-H + 0.15, top + 0.24, bz - 0.03), (H - 0.15, top + 0.28, bz + 0.03))              # cable tray
    # head: trolley on the bridge, telescoping arm, gripper with seed hopper
    hx = -0.28
    m.box(DARK, (hx - 0.14, top + 0.02, bz - 0.13), (hx + 0.14, top + 0.24, bz + 0.13))
    m.cyl(CHROME, CHROME, (hx, top + 0.02, bz), (0, -1, 0), 0.045, 0.55, seg=12)
    m.cyl(STEEL, STEEL, (hx, top - 0.5, bz), (0, -1, 0), 0.032, 0.5, seg=12)
    m.box(DARK, (hx - 0.1, top - 1.08, bz - 0.08), (hx + 0.1, top - 0.98, bz + 0.08))
    for s in (-1, 1):                                                    # gripper fingers
        m.box(STEEL, (hx + s * 0.08 - 0.015, top - 1.25, bz - 0.05), (hx + s * 0.08 + 0.015, top - 1.08, bz + 0.05))
    m.frustum(YELLOW, YELLOW, YELLOW, (hx + 0.2, top - 0.25, bz), (0, 1, 0), 0.04, 0.09, 0.18, seg=12)   # seed hopper
    m.cyl(EMISSIVE, EMISSIVE, (hx - 0.15, top + 0.1, bz - 0.135), (0, 0, -1), 0.03, 0.01, seg=10)       # status light
    # sprinkler bar along the back cross tie with nozzles
    m.cyl(STEEL, STEEL, (-H + 0.2, top - 0.05, panel_z0 - 0.18), (1, 0, 0), 0.025, 2 * H - 0.4, seg=10)
    for x in (-0.8, -0.27, 0.27, 0.8):
        m.cyl(CHROME, CHROME, (x, top - 0.05, panel_z0 - 0.18), (0, -0.4, -1), 0.018, 0.08, seg=8)
    # ---- ports
    port_frame(m, (0, -H, 0), (0, -1, 0), 1.0)
    port_dummy(m, "detector_conveyor_1", (0, -H, 0), (0, -1, 0))
    port_dummy(m, "detector_conveyor_2", (0, 0, H), (0, 0, 1))
    return m


MODELS = {"GWAutoFarm": auto_farm}


def main():
    args = sys.argv[1:]
    out = args[0] if args and not args[0].startswith("--") else os.path.join(HERE, "out")
    icons = args[args.index("--icons") + 1] if "--icons" in args else None
    preview = args[args.index("--preview") + 1] if "--preview" in args else None
    os.makedirs(out, exist_ok=True)
    half = np.array([H, H, H])
    for name, fn in MODELS.items():
        mesh = fn()
        nv = write_gwm(mesh, os.path.join(out, "GWFarm_" + name + ".gwm"), "-")
        mn, mx = mesh.bounds()
        over = np.maximum(mx - half, -half - mn)
        print("%-20s %6d tris %7d verts  overhang x%.2f y%.2f z%.2f" % ((name, mesh.tri_count(), nv) + tuple(over)))
        for k, frac in enumerate((0.33, 0.66, 1.0)):
            st = construction_stage(mesh, frac * 0.85 if k < 2 else 0.97, SCAFFOLD, half)
            write_gwm(st, os.path.join(out, "GWFarm_%s_C%d.gwm" % (name, k + 1)), "-")
        if icons:
            os.makedirs(icons, exist_ok=True)
            render_icon(mesh, ICON_COLORS, 256).save(os.path.join(icons, name + ".png"))
        if preview:
            os.makedirs(preview, exist_ok=True)
            render_icon(mesh, ICON_COLORS, 512, 2).save(os.path.join(preview, name + ".png"))


if __name__ == "__main__":
    main()
