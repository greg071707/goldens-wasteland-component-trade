"""Conveyor port pieces cut from the game's own conveyor models (so ports look exactly like in game).
large(): large-grid port, outer face at z=0 facing +Z, 1.9 m wide, ~0.67 m deep (goes into -Z).
small(): small-grid small port, outer face at z=0 facing +Z.

The game meshes (models-probe/meshes) are game files: the build workflow reads them on the runner and they are never
committed. Without them (a local run) a geometric stand-in of the same size is used, so the design script, the icons
and the coplanar checker still run; set GWOIL_MESHES to a folder with the dumps to use the real ones locally."""
import math
import os
import sys
import numpy as np
from geom import Mesh, read_gwm

HERE = os.path.dirname(os.path.abspath(__file__))
MESH = os.environ.get("GWOIL_MESHES") or os.path.join(HERE, "..", "models-probe", "meshes")
_cache = {}
_warned = []


def _have(name):
    if os.path.exists(os.path.join(MESH, name)):
        return True
    if not _warned:
        _warned.append(1)
        sys.stderr.write("vports: game conveyor meshes not found in %s; using stand-in ports (local preview only)\n" % MESH)
    return False


def _standin(w, depth, ring):
    """Stand-in port, outer face at z=0 facing +Z, drawn like the game's closed port: dark square frame round a
    yellow cover plate with chamfered corners, the plate a little behind the frame front."""
    m = Mesh()
    h = w / 2
    b = w * 0.06
    for s in (-1, 1):
        m.bevel_box("PaintedMetal_Darker", (s * (h - b / 2) - b / 2, -h, -depth), (s * (h - b / 2) + b / 2, h, 0), b * 0.3)
        m.bevel_box("PaintedMetal_Darker", (-h + b, s * (h - b / 2) - b / 2, -depth), (h - b, s * (h - b / 2) + b / 2, 0), b * 0.3)
    m.box("PaintedMetal_VeryDark", (-h + b, -h + b, -depth), (h - b, h - b, -depth * 0.8))
    c = h - b * 1.35                                                                  # cover plate, corners cut
    k = c * 0.28
    pts = [(-c + k, -c), (c - k, -c), (c, -c + k), (c, c - k), (c - k, c), (-c + k, c), (-c, c - k), (-c, -c + k)]
    m.prism("Conveyor_Yellow", pts, (0, 0, -depth * 0.8), (1, 0, 0), (0, 1, 0), (0, 0, 1), depth * 0.8 - w * 0.012)
    return m


def _crop(m, f, shift):
    out = Mesh()
    for mat, (P, N, T) in m.parts.items():
        for a, b, c in T:
            pts = np.array([P[a], P[b], P[c]])
            if mat in ("TextAtlas", "Doodads"):
                continue
            if f(pts):
                Q = out._part(mat)
                i = len(Q[0])
                Q[0] += [P[a] + shift, P[b] + shift, P[c] + shift]
                Q[1] += [N[a], N[b], N[c]]
                Q[2].append((i, i + 1, i + 2))
                UV = m.uv.get(mat, {})
                for k, v in enumerate((a, b, c)):
                    if v in UV:
                        out.uv.setdefault(mat, {})[i + k] = UV[v]
    return out


def large():
    if "L" not in _cache and not _have("Models_Cubes_Large_conveyor.gwm"):
        _cache["L"] = _standin(1.9, 0.67, 0.62)
    if "L" not in _cache:
        m = read_gwm(os.path.join(MESH, "Models_Cubes_Large_conveyor.gwm"))
        _cache["L"] = _crop(m, lambda t: t[:, 2].min() > 0.6 and np.abs(t[:, :2]).max() < 0.95 and (np.abs(t[:, 0]) + np.abs(t[:, 1])).max() < 1.62,
                            np.array([0, 0, -1.2705]))
    return _cache["L"]


def small():
    if "S" not in _cache and not _have("Models_Cubes_Small_conveyor.gwm"):
        _cache["S"] = _standin(0.38, 0.12, 0.12)
    if "S" not in _cache:
        m = read_gwm(os.path.join(MESH, "Models_Cubes_Small_conveyor.gwm"))
        _cache["S"] = _crop(m, lambda t: t[:, 2].min() > 0.12 and np.abs(t[:, :2]).max() < 0.2, np.array([0, 0, -0.25]))
    return _cache["S"]
