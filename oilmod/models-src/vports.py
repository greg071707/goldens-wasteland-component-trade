"""Conveyor port pieces cut from the game's own conveyor models (so ports look exactly like in game).
large(): large-grid port, outer face at z=0 facing +Z, 1.9 m wide, ~0.67 m deep (goes into -Z).
small(): small-grid small port, outer face at z=0 facing +Z."""
import os
import numpy as np
from geom import Mesh, read_gwm

HERE = os.path.dirname(os.path.abspath(__file__))
MESH = os.path.join(HERE, "..", "models-probe", "meshes")
_cache = {}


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
    if "L" not in _cache:
        m = read_gwm(os.path.join(MESH, "Models_Cubes_Large_conveyor.gwm"))
        _cache["L"] = _crop(m, lambda t: t[:, 2].min() > 0.6 and np.abs(t[:, :2]).max() < 0.95 and (np.abs(t[:, 0]) + np.abs(t[:, 1])).max() < 1.62,
                            np.array([0, 0, -1.2705]))
    return _cache["L"]


def small():
    if "S" not in _cache:
        m = read_gwm(os.path.join(MESH, "Models_Cubes_Small_conveyor.gwm"))
        _cache["S"] = _crop(m, lambda t: t[:, 2].min() > 0.12 and np.abs(t[:, :2]).max() < 0.2, np.array([0, 0, -0.25]))
    return _cache["S"]
