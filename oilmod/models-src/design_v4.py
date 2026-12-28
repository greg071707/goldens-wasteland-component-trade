# GW Oil Industry v0.4 models. Executed inside design.py (shares its globals: Mesh, materials, helpers).
# Style: chunky bevelled housings with inset panels, real game conveyor ports (cut from the game's conveyor block),
# status lights, and spinning / moving subparts where the block type can animate them without scripts:
#   thrusters (propeller system), hydrogen-engine type blocks (rotating "Propeller"/"Camshaft" parts, "Piston" parts).
import vports
from geom import rot_axis, rot_to, read_gwm

# Ladders painted onto big blocks can't be climbed (only Ladder-type blocks can, and these blocks collide as a solid box).
# v0.6 drops them; players use the GW Caged Ladder block instead.
Mesh._ladder_geom = Mesh.ladder
Mesh.ladder = lambda self, *a, **k: self

PANEL = "PaintedMetalScratched_Colorable"   # was PanelingColorable: a decal-atlas cutout material (random symbols, see-through holes with our UVs)
PANEL_D = "PaintedMetalScratched_VeryDark"
SCR = "PaintedMetalScratched_Colorable"
SCR_D = "PaintedMetalScratched_Darker"
EMIS = "Emissive"
ICON_COLORS.update({PANEL: (128, 134, 140, 0.3), PANEL_D: (80, 84, 88, 0.25), SCR: (126, 131, 136, 0.3), SCR_D: (82, 85, 89, 0.25),
                    "PaintedMetalScratched_Yellow": (200, 155, 40, 0.3), "Conveyor_Yellow": (230, 180, 40, 0.4),
                    EMIS: (90, 230, 120, 0.6), "PaintedMetal_Clean": (150, 155, 160, 0.4)})

# ------------------------------------------------------------------------------------------------ toolkit

def frame_axes(normal, up=None):
    n = np.asarray(normal, float); n = n / np.linalg.norm(n)
    if up is None:
        up = np.array([0, 1.0, 0]) if abs(n[1]) < 0.9 else np.array([0, 0, 1.0])
    u = np.cross(np.asarray(up, float), n); u /= np.linalg.norm(u)
    w = np.cross(n, u)
    return u, w, n           # u = right, w = up, n = out


def port(m, kind, pos, normal, line=False, up=None):
    """Real game conveyor port. kind: 'L' large grid, 'LS' large port on small grid, 'S' small port.
    pos = centre of the port on the block face. Geometry is added at finish()."""
    m.__dict__.setdefault("ports", []).append((kind, np.asarray(pos, float), np.asarray(normal, float), line, up))
    return m


PORT_DEPTH = {"L": 0.32, "LS": 0.2, "S": 0.05}


def finish(m, small_grid_scale=None):
    """Add port geometry + dummies. small_grid_scale: the mesh was designed at large-grid size and is scaled by this."""
    ports = m.__dict__.pop("ports", [])
    nc = nl = 0
    for kind, pos, normal, line, up in ports:
        if small_grid_scale:
            pos = pos * small_grid_scale
            kind = "S" if kind == "L" else kind
        u, w, n = frame_axes(normal, up)
        R = np.column_stack([u, w, n])
        piece, s = {"L": (vports.large(), 1.0), "LS": (vports.large(), 0.6), "S": (vports.small(), 1.0)}[kind]
        m.merge(piece, R, pos, s)
        d = PORT_DEPTH[kind]
        hw = (0.95 if kind != "S" else 0.2) * s + (0.12 if kind != "S" else 0.03) * s     # mounting collar round the port
        b = (0.13 if kind != "S" else 0.035) * s
        for sg in (-1, 1):
            m.obox(DARK, pos + u * sg * (hw - b / 2) - n * d / 2, u * b / 2, w * hw, n * d / 2)
            m.obox(DARK, pos + w * sg * (hw - b / 2) - n * d / 2, u * (hw - b), w * b / 2, n * d / 2)
        m.obox(VDARK, pos - n * (d + 0.007), u * (hw - 0.004), w * (hw - 0.004), n * 0.013)          # back plate, front 6 mm proud of the recess
        size = {"L": 2.37, "LS": 1.4, "S": 0.47}[kind]
        if line:
            nl += 1; name = "detector_conveyorline_%s%d" % ("small_" if kind == "S" else "", nl)
        else:
            nc += 1; name = "detector_conveyor_%s%03d" % ("small_" if kind == "S" else "", nc)
        m.dummies.append((name, u * size / 2, w * size / 2, n * size * 0.08, pos))
    return m


def scaled4(m, s):
    out = m.transformed(None, (0, 0, 0), s)
    out.ports = [(k, p, n, l, u) for k, p, n, l, u in getattr(m, "ports", [])]
    out.dummies = [(d[0], d[1] * s, d[2] * s, d[3] * s, d[4] * s) + tuple(d[5:]) for d in m.dummies]
    return out


def light(m, pos, normal, w=0.12, h=0.06):
    u, v, n = frame_axes(normal)
    pos = np.asarray(pos, float)
    m.obox(VDARK, pos - n * 0.01, u * (w / 2 + 0.02), v * (h / 2 + 0.02), n * 0.02)
    m.obox(EMIS, pos + n * 0.012, u * w / 2, v * h / 2, n * 0.006)
    return m


def louvre(m, ctr, normal, up, w, h, n=6, depth=0.06):
    """Framed vent with angled slats."""
    u, v, nn = frame_axes(normal, up)
    ctr = np.asarray(ctr, float)
    t = min(w, h) * 0.08
    for s_, ax, half_a, half_b in ((1, v, u * w / 2, v * t / 2), (-1, v, u * w / 2, v * t / 2), (1, u, u * t / 2, v * h / 2), (-1, u, u * t / 2, v * h / 2)):
        off = (h / 2 - t / 2) if ax is v else (w / 2 - t / 2)
        m.obox(DARK, ctr + ax * s_ * off, half_a, half_b, nn * depth / 2)
    m.obox(SOOT, ctr - nn * depth * 0.3, u * (w / 2 - t), v * (h / 2 - t), nn * depth * 0.1)
    sh = (h - 2 * t) / n
    a = math.radians(40)
    for i in range(n):
        c = ctr + v * (-h / 2 + t + sh * (i + 0.5))
        m.obox(VDARK, c, u * (w / 2 - t), (v * math.cos(a) + nn * math.sin(a)) * sh * 0.55, (nn * math.cos(a) - v * math.sin(a)) * 0.008)
    return m


def hazard(m, a, b, normal, width, n=None):
    """Yellow/black hazard stripes along a->b on a face."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    L = np.linalg.norm(b - a); d = (b - a) / L
    nn = np.asarray(normal, float); nn = nn / np.linalg.norm(nn)
    side = np.cross(nn, d)
    n = n or max(2, int(L / width))
    seg = L / n
    for i in range(n):
        c = a + d * seg * (i + 0.5)
        m.obox(YELLOW if i % 2 == 0 else VDARK, c + nn * 0.004, d * seg / 2, side * width / 2, nn * 0.006)
    return m


def blades(m, mat, n, r_in, r_out, z, chord, twist_deg, thick, axis_mat=None):
    """Fan / turbine blades around +Z at height z."""
    for k in range(n):
        a = 2 * math.pi * k / n
        d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-math.sin(a), math.cos(a), 0])
        bl = Mesh().obox(mat, (0, 0, 0), d * (r_out - r_in) / 2, t * chord / 2, np.array([0, 0, thick / 2]))
        m.merge(bl, rot_axis(d, math.radians(twist_deg)), d * (r_in + r_out) / 2 + np.array([0, 0, z]))
    return m


def flow_arrow(m, pos, normal, direction, length, width, mat=None):
    """Yellow arrow plate on a surface (pos on the surface, normal out of it) pointing along direction: shows which way
    round a shaft-line block has to go (all Propeller parts of the line spin about +Z, so the arrows must agree)."""
    mat = mat or YELLOW
    n = np.asarray(normal, float)
    d = np.asarray(direction, float)
    d = d / np.linalg.norm(d)
    s = np.cross(n, d)
    pos = np.asarray(pos, float)
    t = max(width * 0.06, 0.004)
    hl = length * 0.42                                          # head length
    sl = length - hl
    tail = pos - d * length / 2
    m.obox(mat, tail + d * sl / 2 + n * t / 2, d * sl / 2, s * width * 0.18, n * t / 2)
    m.prism(mat, [(0, -width / 2), (hl, 0), (0, width / 2)], tail + d * sl, d, s, n, t)
    return m


# v0.10 moving-parts kit (all spin about the subpart's +Z: HydrogenEngine-type blocks turn every Propeller* part)

def pulley(r, w, mat=None, hub=None, spokes=0):
    """Grooved belt pulley about +Z from z = 0 to z = w: two flanges, groove, hub with bolts, paint mark."""
    mat, hub = mat or STEEL, hub or DARK
    p = Mesh()
    fw = w * 0.22
    p.cyl(mat, mat, (0, 0, 0), (0, 0, 1), r, fw, 32)
    p.cyl(mat, mat, (0, 0, w - fw), (0, 0, 1), r, fw, 32)
    p.cyl(VDARK, None, (0, 0, fw - w * 0.01), (0, 0, 1), r * 0.86, w - 2 * fw + w * 0.02, 32)      # belt groove
    if spokes:
        p.cyl(mat, mat, (0, 0, w * 0.35), (0, 0, 1), r * 0.62, w * 0.3, 28)
        for k in range(spokes):                                         # lightening holes read as spokes
            a = 2 * math.pi * (k + 0.5) / spokes
            p.cyl(VDARK, VDARK, (r * 0.42 * math.cos(a), r * 0.42 * math.sin(a), w * 0.34), (0, 0, 1), r * 0.12, w * 0.32, 12)
    p.cyl(hub, hub, (0, 0, w), (0, 0, 1), r * 0.36, w * 0.18, 20)
    p.bolts_ring(mat, (0, 0, w * 1.18), (0, 0, 1), r * 0.24, 6, r * 0.05)
    p.cyl(SHINY, SHINY, (0, 0, w * 1.18), (0, 0, 1), r * 0.1, w * 0.06, 12)
    a = 0.6
    p.obox(YELLOW, (r * 0.78 * math.cos(a), r * 0.78 * math.sin(a), w * 1.005), np.array([math.cos(a), math.sin(a), 0]) * r * 0.12,
           np.array([-math.sin(a), math.cos(a), 0]) * r * 0.035, np.array([0, 0, w * 0.012]))
    return p


def belt(m, pulleys, normal, z_off, r_belt, mat=None):
    """Static round belt wrapped round pulleys [(centre, radius)] lying in the plane with the given normal (the
    pulley grooves are at centre + normal*z_off). The pulleys spin under it, so a static belt still reads as running."""
    mat = mat or RUBBER
    u, w, n = frame_axes(normal)
    cs = [np.asarray(c, float) + n * z_off for c, r in pulleys]
    rs = [r for c, r in pulleys]
    g = sum(cs) / len(cs)
    ang = [math.atan2((c - g) @ w, (c - g) @ u) for c in cs]
    order = sorted(range(len(cs)), key=lambda i: ang[i])                # counter-clockwise round the loop
    P2 = [np.array([(cs[i] - g) @ u, (cs[i] - g) @ w]) for i in order]
    R = [rs[i] + r_belt * 0.4 for i in order]
    k = len(P2)
    nrm = []
    for i in range(k):                                                  # outer tangent from pulley i to i+1
        a, b = P2[i], P2[(i + 1) % k]
        L = np.linalg.norm(b - a)
        d = (b - a) / L
        dr = np.array([d[1], -d[0]])                                   # right of travel = outside of the loop
        sp = (R[i] - R[(i + 1) % k]) / L
        nn = dr * math.sqrt(max(0.0, 1 - sp * sp)) + d * sp
        nrm.append(nn)
        p0 = a + nn * R[i]
        p1 = b + nn * R[(i + 1) % k]
        q0 = g + u * p0[0] + w * p0[1]
        q1 = g + u * p1[0] + w * p1[1]
        m.cyl(mat, None, q0, q1 - q0, r_belt, float(np.linalg.norm(q1 - q0)), 10)
    for i in range(k):                                                  # wrap round each pulley
        n_in, n_out = nrm[i - 1], nrm[i]
        a_in, a_out = math.atan2(n_in[1], n_in[0]), math.atan2(n_out[1], n_out[0])
        sweep = (a_out - a_in) % (2 * math.pi)
        c = g + u * P2[i][0] + w * P2[i][1]
        m.torus_arc(mat, c, n, u * n_in[0] + w * n_in[1], R[i], r_belt, sweep, 24, 10)
    return m


def governor(sc):
    """Flyball (Watt) governor head turning about +Z: spindle, top cap, two arms with weights, sliding sleeve."""
    g = Mesh()
    g.cyl(SHINY, None, (0, 0, 0), (0, 0, 1), 0.035 * sc, 0.62 * sc, 12)
    g.cyl(DARK, DARK, (0, 0, 0.6 * sc), (0, 0, 1), 0.08 * sc, 0.06 * sc, 16)
    g.cyl(STEEL, STEEL, (0, 0, 0.18 * sc), (0, 0, 1), 0.07 * sc, 0.08 * sc, 16)                    # sleeve
    for k in (-1, 1):
        top = np.array([0, 0, 0.6 * sc])
        ball = np.array([k * 0.24 * sc, 0, 0.36 * sc])
        g.beam(STEEL, top, ball, 0.022 * sc, 0.022 * sc, (0, 1, 0))
        g.beam(STEEL, (k * 0.06 * sc, 0, 0.24 * sc), (ball + top) / 2, 0.016 * sc, 0.016 * sc, (0, 1, 0))
        g.sphere(SHINY, ball, 0.075 * sc, 16)
    g.box(YELLOW, (-0.012 * sc, 0.075 * sc, 0.6 * sc), (0.012 * sc, 0.081 * sc, 0.66 * sc))
    return g


FLIP_X = np.diag([1.0, -1.0, -1.0])        # 180 degrees about X: a part built facing +Z then faces -Z but still spins about +Z


def sub(name, mesh, origin, axis=(0, 0, 1), up=None):
    """A subpart: mesh in its own space (spins about its +Z); placed at origin with its Z along axis."""
    u, w, n = frame_axes(axis, up)
    return (name, mesh, np.column_stack([u, w, n]), np.asarray(origin, float))


# v0.8 detail kit: plated housings (replaces the single inset panel), hatches, gauges, junction boxes, conduit, ...
exec(compile(open(os.path.join(HERE, "design_kit.py")).read(), os.path.join(HERE, "design_kit.py"), "exec"))



# ------------------------------------------------------------------------------------------- thrusters

def holed_plate(m, mat, mn, mx, holes, panel=None):
    """Box mn..mx (a back plate on a Z face) with square openings for conveyor ports: holes = [(x, y, half)].
    panel: plate the +Z face with recessed panels (their tops stay 2 mm inside mx, so nothing pokes out of the block)."""
    xs = sorted({mn[0], mx[0]} | {v for x, y, h in holes for v in (x - h, x + h) if mn[0] < v < mx[0]})
    ys = sorted({mn[1], mx[1]} | {v for x, y, h in holes for v in (y - h, y + h) if mn[1] < v < mx[1]})
    top = mx[2] - (0.012 if panel else 0.0)
    for x0, x1 in zip(xs, xs[1:]):
        for y0, y1 in zip(ys, ys[1:]):
            cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
            if any(abs(cx - x) < h and abs(cy - y) < h for x, y, h in holes):
                continue
            m.box(mat, (x0, y0, mn[2]), (x1, y1, top))
            if panel and min(x1 - x0, y1 - y0) > 0.05:
                panel_grid(m, (cx, cy, mx[2] - 0.01), (1, 0, 0), (0, 1, 0), (0, 0, 1), (x1 - x0) / 2 - 0.012, (y1 - y0) / 2 - 0.012,
                           panel, bolts=False)
    return m


def back_holes(kind, zb_ports):
    k = {"LL": "L", "LS": "L", "SL": "LS", "SS": "S"}[kind]
    half = {"L": 2.37, "LS": 1.4, "S": 0.47}[k] / 2 + 0.03
    return [(x, y, half) for x, y in zb_ports]


def thruster4(hx, h, kind, sled, detail=1.0):
    """Diesel turbo-rocket: armoured back housing, a ducted compressor you can see spinning through the window band,
    a ring of combustor cans and a bell nozzle. Fires towards -Z; mount/back face +Z."""
    m = Mesh()
    zb = h
    zh = h * 0.3 if not sled else h * 0.25
    bev = hx * 0.12
    R = hx * 0.78
    yc = 0.0
    if sled:
        R = hx * 0.62
        yc = hx * 0.12
        # mounting sled along the bottom, full depth, carries the bottom port
        pdb = PORT_DEPTH["L" if kind == "LS" else "S"]
        housing(m, (-hx * 0.98, -hx + pdb + 0.01, -h * 0.55), (hx * 0.98, -hx * 0.5, zb - 0.01), bev * 0.6, DARK, PANEL_D)
        m.bevel_box(DARK, (-hx * 0.98, -hx, -h * 0.55), (hx * 0.98, -hx + pdb + 0.02, -h * 0.25), bev * 0.3)
        m.box(YELLOW, (-hx * 0.85, -hx * 0.62, -h * 0.556), (hx * 0.85, -hx * 0.56, -h * 0.55))
    # armoured back housing
    pd = PORT_DEPTH[{"LL": "L", "LS": "L", "SL": "LS", "SS": "S"}[kind]]
    ybot = -hx * 0.52 if sled else (-hx + PORT_DEPTH["L" if kind == "LL" else "S"] + 0.01)
    xs = hx * 0.99 if sled else hx - PORT_DEPTH["L" if kind == "LL" else "S"] - 0.01   # side ports like the hydrogen thruster
    ytop = hx * 0.99
    housing(m, (-xs, ybot, zh), (xs, ytop, zb - pd - 0.01), bev, trim=VDARK if detail > 0.5 else None)
    bp = [(0, 0)]
    holed_plate(m, DARK, (-hx * 0.97, max(ybot, -hx * 0.5) if sled else ybot + 0.02, zb - pd - 0.02), (hx * 0.97, hx * 0.97, zb - 0.005), back_holes(kind, bp),
                SCR_D if detail > 0.5 else None)
    zm = (zh + zb - pd) / 2
    if detail > 0.5:
        for sx in (-1, 1):
            if sled:
                louvre(m, (sx * hx * 0.995, hx * 0.3, (zh + zb) / 2), (sx, 0, 0), (0, 1, 0), (zb - zh) * 0.7, hx * 0.5, 5, hx * 0.04)
            else:
                louvre(m, (sx * (xs + 0.005), hx * 0.64, (zh + zb) / 2), (sx, 0, 0), (0, 1, 0), (zb - zh) * 0.7, hx * 0.26, 3, hx * 0.04)
        # top: twin status light strips along the front edge, maker's plate, warning sign on each side
        for sx in (-1, 1):
            light_strip(m, (sx * xs * 0.25, ytop + 0.008, zh + bev * 1.6), (sx * xs * 0.8, ytop + 0.008, zh + bev * 1.6), (0, 1, 0), hx * 0.05)
        nameplate(m, (0, ytop + 0.008, zm + (zb - zh) * 0.12), (0, 1, 0), (0, 0, -1), xs * 0.55, (zb - zh) * 0.18, seed=3)
        if not sled:
            for sx in (-1, 1):
                warning_sign(m, (sx * (xs + 0.008), hx * 0.64 - hx * 0.3, zm), (sx, 0, 0), (0, 1, 0), hx * 0.16, "hot")
                hatch(m, (sx * (xs + 0.008), -hx * 0.62, zm), (sx, 0, 0), (0, 1, 0), (zb - zh) * 0.5, hx * 0.32, hinge=-1)
                jz = zh + (zb - zh) * 0.16
                jbox(m, (sx * (xs + 0.008), ybot + hx * 0.16, jz), (sx, 0, 0), (0, 1, 0), hx * 0.12, hx * 0.1, hx * 0.05,
                     to=[(sx * (xs + 0.008 + hx * 0.025), ybot + hx * 0.05, jz), (sx * (xs - hx * 0.03), ybot + hx * 0.05, jz)])
        else:
            warning_sign(m, (hx * 0.55, ytop + 0.008, zb - pd - (zb - zh) * 0.3), (0, 1, 0), (0, 0, -1), hx * 0.14, "hot")
    # duct with a window band showing the compressor
    zd0, zd1 = zh, -h * 0.12
    c = np.array([0, yc, 0])
    m.ring(VDARK, c + [0, 0, zh - 0.002], (0, 0, -1), R * 1.04, R * 1.22, 40)
    if detail > 0.5:
        m.bolts_ring(STEEL, c + [0, 0, zh], (0, 0, -1), R * 1.13, 16, hx * 0.03)
    m.cyl(DARK, DARK, c + [0, 0, zd0 + h * 0.02], (0, 0, -1), R * 1.06, h * 0.06, 40)
    zw0, zw1 = zd0 - h * 0.08, zd0 - h * 0.08 - (zd0 - zd1) * 0.45
    m.cyl(PAINT, None, c + [0, 0, zd0], (0, 0, -1), R, zd0 - zw0, 40)
    m.cyl(PAINT, None, c + [0, 0, zw1], (0, 0, -1), R, zw1 - zd1, 40)
    m.cyl(SOOT, SOOT, c + [0, 0, zw0], (0, 0, -1), R * 0.35, zw0 - zw1, 20)                 # rotor shaft housing
    m.frustum(VDARK, None, None, c + [0, 0, zw0], (0, 0, -1), R * 0.92, R * 0.92, zw0 - zw1, 40)  # inner duct wall
    nb = 12 if detail > 0.5 else 8
    for k in range(nb):                                                                      # window bars (stator struts)
        a = 2 * math.pi * k / nb
        d = np.array([math.cos(a), math.sin(a), 0])
        m.beam(DARK, c + d * R * 0.99 + [0, 0, zw0], c + d * R * 0.99 + [0, 0, zw1], R * 0.07, R * 0.05, d)
    m.torus_arc(STEEL, c + [0, 0, zw0], (0, 0, 1), (1, 0, 0), R, R * 0.03, 2 * math.pi, 40, 6)
    m.torus_arc(STEEL, c + [0, 0, zw1], (0, 0, 1), (1, 0, 0), R, R * 0.03, 2 * math.pi, 40, 6)
    # combustor ring
    zc0, zc1 = zd1, zd1 - h * 0.18
    m.cyl(DARK, DARK, c + [0, 0, zc0], (0, 0, -1), R * 0.7, zc0 - zc1, 32)
    if detail > 0.5:
        zmf = zc0 - (zc0 - zc1) * 0.62                                                       # fuel manifold ring
        m.torus_arc(STEEL, c + [0, 0, zmf], (0, 0, 1), (1, 0, 0), R * 0.93, R * 0.03, 2 * math.pi, 48, 8)
        for k in range(8):
            a = 2 * math.pi * (k + 0.5) / 8
            d = np.array([math.cos(a), math.sin(a), 0])
            m.cyl(STEEL, STEEL, c + d * R * 0.8 + [0, 0, zc0 + h * 0.02], (0, 0, -1), R * 0.12, zc0 - zc1 + h * 0.02, 14)
            m.cyl(YELLOW, None, c + d * R * 0.8 + [0, 0, (zc0 + zc1) / 2 + h * 0.02], (0, 0, -1), R * 0.125, h * 0.03, 14)
            m.dome(STEEL, c + d * R * 0.8 + [0, 0, zc0 + h * 0.02], (0, 0, 1), R * 0.12, R * 0.05, 14, 3)   # can end caps
            m.pipe(STEEL, [c + d * R * 0.93 + [0, 0, zmf], c + d * R * 0.93 + [0, 0, zc0 + h * 0.035], c + d * R * 0.84 + [0, 0, zc0 + h * 0.035]],
                   R * 0.018, R * 0.04, 6)                                                    # injector feeds
        a = math.radians(-90)                                                                # feed from the housing
        m.pipe(STEEL, [np.array([0, -R * 0.93, zmf]) + c, np.array([0, -R * 1.12, zmf]) + c, np.array([0, -R * 1.12, zh - 0.01]) + c], R * 0.035, R * 0.08, 8)
        flange(m, c + [0, -R * 1.12, (zmf + zh) / 2], (0, 0, 1), R * 0.035)
    # bell nozzle
    exit_r = hx * (0.9 if not sled else 0.66)
    z0, z1 = zc1, -h * 0.985
    n = 8
    zs = np.linspace(z0, z1, n + 1)
    rt = R * 0.55
    rs = [rt + (exit_r - rt) * ((z0 - z) / (z0 - z1)) ** 0.75 for z in zs]
    for i in range(n):
        L = zs[i] - zs[i + 1]
        m.frustum(SCR_D, None, None, c + [0, 0, zs[i]], (0, 0, -1), rs[i], rs[i + 1], L, 40)
        m.frustum(SOOT, None, None, c + [0, 0, zs[i]], (0, 0, -1), rs[i] * 0.95, rs[i + 1] * 0.95, L, 40)
    m.torus_arc(STEEL, c + [0, 0, z1], (0, 0, 1), (1, 0, 0), exit_r * 0.985, exit_r * 0.03, 2 * math.pi, 40, 8)
    if detail > 0.5:
        for i in (3, 6):
            m.torus_arc(DARK, c + [0, 0, zs[i]], (0, 0, 1), (1, 0, 0), rs[i] * 1.01, exit_r * 0.035, 2 * math.pi, 40, 6)
        nrib = 16                                                                            # cooling channel ribs on the bell
        for k in range(nrib):
            a = 2 * math.pi * k / nrib
            d = np.array([math.cos(a), math.sin(a), 0])
            for i in range(1, n):
                pa = c + d * (rs[i] + R * 0.012) + [0, 0, zs[i]]
                pb = c + d * (rs[i + 1] + R * 0.012) + [0, 0, zs[i + 1]]
                m.beam(DARK, pa, pb, R * 0.022, R * 0.022, d)
        for k in range(4):                                                                   # gimbal-style actuators
            a = math.pi / 4 + k * math.pi / 2
            d = np.array([math.cos(a), math.sin(a), 0])
            actuator(m, c + d * R * 1.18 + [0, 0, zh - R * 0.04], c + d * (rs[4] + R * 0.07) + [0, 0, zs[4]], R * 0.045)
            m.obox(DARK, c + d * (rs[4] + R * 0.035) + [0, 0, zs[4]], d * R * 0.04, np.cross([0, 0, 1], d) * R * 0.07, np.array([0, 0, R * 0.05]))
    # ports
    if kind == "LL":                       # same places as the game's large hydrogen thruster: back, bottom, both sides
        port(m, "L", (0, 0, zb), (0, 0, 1), True)
        for n_ in ((0, -1, 0), (-1, 0, 0), (1, 0, 0)):
            port(m, "L", np.array(n_) * hx + [0, 0, zb - 1.25], n_, True)
    elif kind == "LS":
        port(m, "L", (0, 0, zb), (0, 0, 1), True); port(m, "L", (0, -h, 0), (0, -1, 0), True)
    elif kind == "SL":
        port(m, "LS", (0, 0, zb), (0, 0, 1), True)
        for n_ in ((0, -1, 0), (-1, 0, 0), (1, 0, 0)):
            port(m, "S", np.array(n_) * hx + [0, 0, zb - 0.25], n_, True)
    else:
        port(m, "S", (0, 0, zb), (0, 0, 1), True); port(m, "S", (0, -h, 0), (0, -1, 0), True)
    # spinning compressor (propeller system)
    rot = Mesh()
    rot.cyl(STEEL, STEEL, (0, 0, -(zw0 - zw1) * 0.45), (0, 0, 1), R * 0.36, (zw0 - zw1) * 0.9, 24)
    blades(rot, SHINY, 16 if detail > 0.5 else 10, R * 0.34, R * 0.9, 0.0, R * 0.22, 32, R * 0.025)
    blades(rot, STEEL, 16 if detail > 0.5 else 10, R * 0.34, R * 0.88, -(zw0 - zw1) * 0.3, R * 0.18, -28, R * 0.02)
    return m, [sub("Propeller", rot, c + [0, 0, (zw0 + zw1) / 2])]


THRUST4 = {"GWDieselThrustLargeLarge": ("LL", r"Models\Cubes\large\HydrogenThrusterLarge.mwm"),
           "GWDieselThrustLargeSmall": ("LS", r"Models\Cubes\large\HydrogenThrusterSmall.mwm"),
           "GWDieselThrustSmallLarge": ("SL", r"Models\Cubes\small\HydrogenThrusterLarge.mwm"),
           "GWDieselThrustSmallSmall": ("SS", r"Models\Cubes\small\HydrogenThrusterSmall.mwm")}


def make_thruster4(name):
    kind, src = THRUST4[name]
    hx, hy, h = ext(src)
    m, subs = thruster4(hx, h, kind, sled=kind in ("LS", "SS"), detail=0 if kind == "SS" else 1)
    m.nosrcports = True
    return m, src, subs

for _n in THRUST4:
    MODELS[_n] = (lambda n: (lambda: make_thruster4(n)))(_n)


# ------------------------------------------------------------------------------------------- jet engines

def jet4(hx, hz, kind, detail=1.0):
    """Diesel turbojet pod: square back housing with intake scoops, nacelle with a window onto the compressor,
    petal nozzle with the turbine wheel spinning inside. Fires -Z, mounts +Z."""
    m = Mesh()
    zb, zh = hz, hz * 0.42
    bev = hx * 0.12
    pd = PORT_DEPTH[{"LL": "L", "LS": "L", "SL": "LS", "SS": "S"}[kind]]
    pdb = PORT_DEPTH[{"LL": "L", "LS": "L", "SL": "S", "SS": "S"}[kind]]
    xs = hx - pdb - 0.01 if kind in ("LL", "SL") else hx * 0.99
    ytop = hx * 0.99
    housing(m, (-xs, -hx + pdb + 0.01, zh), (xs, ytop, zb - pd - 0.01), bev, trim=VDARK if detail > 0.5 else None)
    bp = [(0, 0)]
    holed_plate(m, DARK, (-hx * 0.97, -hx + pdb + 0.03, zb - pd - 0.02), (hx * 0.97, hx * 0.97, zb - 0.005), back_holes(kind, bp),
                SCR_D if detail > 0.5 else None)
    if detail > 0.5:
        zm = (zh + zb - pd) / 2
        for sx in (-1, 1):
            light_strip(m, (sx * xs * 0.25, ytop + 0.008, zh + bev * 1.6), (sx * xs * 0.8, ytop + 0.008, zh + bev * 1.6), (0, 1, 0), hx * 0.05)
        nameplate(m, (-xs * 0.35, ytop + 0.008, zm + (zb - zh) * 0.2), (0, 1, 0), (0, 0, -1), xs * 0.45, (zb - zh) * 0.12, seed=5)
    if detail > 0.5:
        for k in range(4):                                      # intake scoops on all four sides
            a = k * math.pi / 2
            d = np.array([math.cos(a), math.sin(a), 0.0]); t = np.array([-math.sin(a), math.cos(a), 0.0])
            if d[1] < -0.5 or (kind in ("LL", "SL") and abs(d[0]) > 0.5):
                continue                                        # faces with conveyor ports
            zc = zh + (zb - zh) * 0.45
            m.obox(DARK, d * hx * 0.93 + np.array([0, 0, zc]), d * hx * 0.07, t * hx * 0.62, np.array([0, 0, (zb - zh) * 0.36]))
            louvre(m, d * hx * 1.0 + np.array([0, 0, zc]), d, (0, 0, 1), hx * 1.1, (zb - zh) * 0.62, 6, hx * 0.05)
        light(m, (hx * 0.55, hx * 0.995, zb - (zb - zh) * 0.12), (0, 1, 0), hx * 0.22, hx * 0.045)
        if kind in ("LL", "SL"):                                 # side faces: hatch + warning sign above the side port
            for sx in (-1, 1):
                hatch(m, (sx * (xs + 0.008), hx * 0.62, zh + (zb - zh) * 0.3), (sx, 0, 0), (0, 1, 0), (zb - zh) * 0.32, hx * 0.36, hinge=1)
                warning_sign(m, (sx * (xs + 0.008), -hx * 0.6, zh + (zb - zh) * 0.22), (sx, 0, 0), (0, 1, 0), hx * 0.15, "!")
    R = hx * 0.82
    zn, zx = zh, -hz * 0.66
    m.ring(VDARK, (0, 0, zn - 0.002), (0, 0, -1), R * 1.02, R * 1.18, 40)
    zw0, zw1 = zn - hz * 0.05, zn - hz * 0.05 - (zn - zx) * 0.22         # compressor window
    m.cyl(PAINT, None, (0, 0, zn), (0, 0, -1), R, zn - zw0, 40)
    m.frustum(VDARK, None, None, (0, 0, zw0), (0, 0, -1), R * 0.93, R * 0.93, zw0 - zw1, 40)
    nb = 10 if detail > 0.5 else 6
    for k in range(nb):
        a = 2 * math.pi * k / nb
        d = np.array([math.cos(a), math.sin(a), 0])
        m.beam(DARK, d * R * 0.99 + [0, 0, zw0], d * R * 0.99 + [0, 0, zw1], R * 0.08, R * 0.05, d)
    m.torus_arc(STEEL, (0, 0, zw0), (0, 0, 1), (1, 0, 0), R, R * 0.03, 2 * math.pi, 40, 6)
    m.torus_arc(STEEL, (0, 0, zw1), (0, 0, 1), (1, 0, 0), R, R * 0.03, 2 * math.pi, 40, 6)
    m.cyl(PAINT, None, (0, 0, zw1), (0, 0, -1), R, zw1 - zx, 40)
    if detail > 0.5:
        hazard_ring(m, (0, 0, zn), (0, 0, -1), R * 1.006, zn - zw0 - hz * 0.004, 20)            # intake danger band
        for k in range(8):                                                                   # nacelle panel lines
            a = 2 * math.pi * (k + 0.5) / 8
            d = np.array([math.cos(a), math.sin(a), 0]); tg = np.array([-math.sin(a), math.cos(a), 0])
            m.obox(VDARK, d * (R + 0.002) + [0, 0, (zw1 + zx) / 2], d * 0.006, tg * R * 0.012, np.array([0, 0, (zw1 - zx) / 2 - hz * 0.01]))
        for sx in (-1, 1):                                                                   # nacelle access hatches
            hatch(m, (sx * (R + R * 0.012), 0, zw1 - (zw1 - zx) * 0.5), (sx, 0, 0), (0, 0, -1), R * 0.42, (zw1 - zx) * 0.28, SCR, hinge=-1)
        nact = 8                                                                             # nozzle petal actuators
        for k in range(nact):
            a = 2 * math.pi * k / nact
            d = np.array([math.cos(a), math.sin(a), 0])
            actuator(m, d * R * 1.03 + [0, 0, zx + hz * 0.09], d * (R * 0.9) + [0, 0, zx - (zx + hz * 0.985) * 0.45], R * 0.035)
        for z in np.linspace(zw1 - (zw1 - zx) * 0.25, zx + (zw1 - zx) * 0.15, 3):
            m.cyl(DARK, None, (0, 0, z), (0, 0, -1), R * 1.012, hz * 0.02, 40)
        m.cyl(YELLOW, None, (0, 0, zx + hz * 0.06), (0, 0, -1), R * 1.014, hz * 0.025, 40)
        for sx in (-1, 1):                                       # fuel manifolds along the sides
            m.cyl(STEEL, STEEL, (sx * R * 1.04, 0, zw1 - hz * 0.02), (0, 0, -1), R * 0.05, zw1 - zx - hz * 0.04, 10)
            for z in np.linspace(zw1 - hz * 0.08, zx + hz * 0.08, 4):
                m.box(DARK, (sx * R * 1.04 - R * 0.07, -R * 0.07, z - R * 0.04), (sx * R * 1.04 + R * 0.07, R * 0.07, z + R * 0.04))
    # petal nozzle
    npet = 16
    zp0, zp1 = zx, -hz * 0.985
    r0, r1 = R * 0.98, R * 0.74
    m.frustum(SOOT, None, None, (0, 0, zp0), (0, 0, -1), r0 * 0.9, r1 * 0.9, zp0 - zp1, 36)
    for k in range(npet):
        a = 2 * math.pi * (k + 0.5) / npet
        d = np.array([math.cos(a), math.sin(a), 0]); tg = np.array([-math.sin(a), math.cos(a), 0])
        p0 = d * r0 + np.array([0, 0, zp0]); p1 = d * r1 + np.array([0, 0, zp1])
        wid = 2 * math.pi * (r0 + r1) / 2 / npet * 0.6
        m.obox(SCR_D if k % 2 else STEEL, (p0 + p1) / 2, (p1 - p0) / 2, tg * wid, d * hx * 0.015)
    m.torus_arc(STEEL, (0, 0, zp0), (0, 0, 1), (1, 0, 0), r0, hx * 0.03, 2 * math.pi, 36, 8)
    # ports
    if kind == "LL":
        port(m, "L", (0, 0, zb), (0, 0, 1), True)
        for n_ in ((0, -1, 0), (-1, 0, 0), (1, 0, 0)):
            port(m, "L", np.array(n_) * hx + [0, 0, zb - 1.25], n_, True)
    elif kind == "LS":
        port(m, "L", (0, 0, zb), (0, 0, 1), True); port(m, "L", (0, -hx, 2.5), (0, -1, 0), True)
    elif kind == "SL":
        port(m, "LS", (0, 0, zb), (0, 0, 1), True)
        for n_ in ((0, -1, 0), (-1, 0, 0), (1, 0, 0)):
            port(m, "S", np.array(n_) * hx + [0, 0, zb - 0.25], n_, True)
    else:
        port(m, "S", (0, 0, zb), (0, 0, 1), True); port(m, "S", (0, -hx, 0.5), (0, -1, 0), True)
    # rotor: compressor in the window, long shaft, turbine wheel + tail cone in the nozzle
    zr = (zw0 + zw1) / 2
    rot = Mesh()
    zt = (zp0 + hz * 0.05) - zr
    rot.cyl(STEEL, STEEL, (0, 0, zt), (0, 0, 1), R * 0.16, -zt + (zw0 - zw1) * 0.4, 16)
    rot.cyl(VDARK, VDARK, (0, 0, -(zw0 - zw1) * 0.4), (0, 0, 1), R * 0.36, (zw0 - zw1) * 0.8, 24)
    blades(rot, SHINY, 18 if detail > 0.5 else 10, R * 0.34, R * 0.9, 0.0, R * 0.2, 35, R * 0.022)
    blades(rot, STEEL, 24 if detail > 0.5 else 12, R * 0.25, R * 0.66, zt, R * 0.12, -40, R * 0.02)
    rot.cyl(DARK, DARK, (0, 0, zt - R * 0.04), (0, 0, 1), R * 0.27, R * 0.08, 24)
    rot.frustum(STEEL, None, None, (0, 0, zt - R * 0.04), (0, 0, -1), R * 0.26, R * 0.02, (zt - R * 0.04) - (zp1 - zr) - hz * 0.03, 20)
    return m, [sub("Propeller", rot, (0, 0, zr))]


JET4 = {"GWDieselJetLargeLarge": ("LL", r"Models\Cubes\large\AtmosphericThrusterLarge.mwm"),
        "GWDieselJetLargeSmall": ("LS", r"Models\Cubes\large\AtmosphericThrusterSmall.mwm"),
        "GWDieselJetSmallLarge": ("SL", r"Models\Cubes\small\AtmosphericThrusterLarge.mwm"),
        "GWDieselJetSmallSmall": ("SS", r"Models\Cubes\small\AtmosphericThrusterSmall.mwm")}


def make_jet4(name):
    kind, src = JET4[name]
    hx, hy, hz = ext(src)
    m, subs = jet4(hx, hz, kind, 0 if kind == "SS" else 1)
    m.nosrcports = True
    return m, src, subs


for _n in JET4:
    MODELS[_n] = (lambda n: (lambda: make_jet4(n)))(_n)


# ------------------------------------------------------------------- shaft generator, drive shafts, diesel generator

def plinth(m, hx, hz, y0, th, mat=DARK):
    """Bevelled base skid with anchor pads and yellow edge marks."""
    m.bevel_box(mat, (-hx, y0, -hz), (hx, y0 + th, hz), th * 0.3)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.box(VDARK, (sx * hx * 0.9 - th * 0.6, y0 + th, sz * hz * 0.9 - th * 0.6), (sx * hx * 0.9 + th * 0.6, y0 + th * 1.25, sz * hz * 0.9 + th * 0.6))
            m.cyl(STEEL, STEEL, (sx * hx * 0.9, y0 + th * 1.25, sz * hz * 0.9), (0, 1, 0), th * 0.25, th * 0.2, 8)
    m.box(YELLOW, (-hx * 0.98, y0 + th * 0.35, -hz - 0.004), (hx * 0.98, y0 + th * 0.65, -hz + 0.01))
    m.box(YELLOW, (-hx * 0.98, y0 + th * 0.35, hz - 0.01), (hx * 0.98, y0 + th * 0.65, hz + 0.004))
    return m


def grille_disc(m, ctr, axis, r, n=8, mat=DARK):
    """Round guard grille (spokes + rings) over a fan."""
    ctr = np.asarray(ctr, float)
    u, w, a = frame_axes(axis)
    m.torus_arc(mat, ctr, a, u, r, r * 0.04, 2 * math.pi, 32, 6)
    m.torus_arc(mat, ctr, a, u, r * 0.55, r * 0.025, 2 * math.pi, 24, 6)
    for k in range(n):
        ang = 2 * math.pi * k / n
        d = u * math.cos(ang) + w * math.sin(ang)
        m.beam(mat, ctr + d * r * 0.12, ctr + d * r, r * 0.035, r * 0.035, a)
    m.cyl(mat, mat, ctr - a * r * 0.02, a, r * 0.13, r * 0.04, 12)
    return m


def fan_rotor(r, n=7, depth=None, mat=STEEL, hub=VDARK):
    f = Mesh()
    depth = depth or r * 0.25
    f.cyl(hub, hub, (0, 0, -depth / 2), (0, 0, 1), r * 0.22, depth, 16)
    blades(f, mat, n, r * 0.2, r * 0.95, 0.0, r * 0.34, 30, r * 0.03)
    return f


def shaft_generator4():
    m = Mesh()
    HX, HY, HZ = 3.75, 3.75, 5.0
    plinth(m, 3.6, 4.6, -HY, 0.5)
    R = 2.45
    zs0, zs1 = -3.0, 3.0
    # stator: ribbed drum with eight fin banks and clamp bands
    m.cyl(PAINT, None, (0, 0, zs0), (0, 0, 1), R, zs1 - zs0, 48)
    for k in range(8):
        a = 2 * math.pi * (k + 0.5) / 8
        d = np.array([math.cos(a), math.sin(a), 0])
        if d[1] < -0.5:
            continue
        for j in range(3):
            off = (j - 1) * 0.22
            t = np.array([-math.sin(a), math.cos(a), 0])
            m.obox(DARK, d * (R + 0.12) + t * off, d * 0.14, t * 0.035, np.array([0, 0, (zs1 - zs0) / 2 - 0.3]))
    for z in (zs0 + 0.25, 0.0, zs1 - 0.25):
        m.cyl(SCR_D, None, (0, 0, z - 0.12), (0, 0, 1), R + 0.3, 0.24, 48)
    for sx in (-1, 1):                                         # feet
        m.bevel_box(DARK, (sx * 2.3 - 0.55, -HY + 0.5, -2.6), (sx * 2.3 + 0.55, -1.3, 2.6), 0.08)
    # end bells
    for s in (-1, 1):
        z = zs1 if s > 0 else zs0
        m.frustum(DARK, DARK, None, (0, 0, z), (0, 0, s), R * 0.98, R * 0.7, 0.45, 48)
        m.bolts_ring(STEEL, (0, 0, z + s * 0.02), (0, 0, s), R * 0.92, 20, 0.07)
        for k in range(12):                                                                  # end-bell ribs
            a = 2 * math.pi * (k + 0.5) / 12
            d = np.array([math.cos(a), math.sin(a), 0])
            m.beam(DARK, d * R * 0.97 + [0, 0, z + s * 0.03], d * R * 0.71 + [0, 0, z + s * 0.43], 0.07, 0.1, d)
    # top: air cooler with a fan spinning in a shroud under a round guard
    ct = HY - 0.5
    housing(m, (-1.9, R - 0.15, -2.4), (1.9, ct, 2.4), 0.14, PAINT, PANEL)
    m.tube(DARK, (0, ct, 0.6), (0, 1, 0), 1.3, 1.22, 0.37, 48)
    m.cyl(VDARK, VDARK, (0, ct - 0.01, 0.6), (0, 1, 0), 1.22, 0.02, 48)
    grille_disc(m, (0, ct + 0.37, 0.6), (0, 1, 0), 1.24, 10)
    louvre(m, (0, R + 0.33, -2.405), (0, 0, -1), (0, 1, 0), 3.0, 0.8, 5, 0.05)
    for sx in (-1, 1):
        light_strip(m, (sx * 1.906, ct - 0.2, -2.0), (sx * 1.906, ct - 0.2, 2.0), (sx, 0, 0), 0.07)
    beacon(m, (-1.45, ct, -1.95), (0, 1, 0), 0.14)
    nameplate(m, (-1.0, ct + 0.006, -1.4), (0, 1, 0), (0, 0, -1), 0.9, 0.35, seed=21)
    # +X terminal cabinet: status lights, doors, high-voltage sign, cables down to the skid
    housing(m, (R + 0.05, -1.2, -1.4), (R + 0.95, 1.4, 1.4), 0.08, PAINT, PANEL_D, trim=VDARK)
    for i, y in enumerate((1.0, 0.75, 0.5)):
        light(m, (R + 0.955, y, -0.9), (1, 0, 0), 0.22, 0.08)
    hazard(m, (R + 0.96, -1.0, 0.3), (R + 0.96, -1.0, 1.2), (1, 0, 0), 0.12)
    hatch(m, (R + 0.962, 0.42, 0.42), (1, 0, 0), (0, 1, 0), 0.9, 1.35, SCR, hinge=1)
    warning_sign(m, (R + 0.962, -0.35, -0.9), (1, 0, 0), (0, 1, 0), 0.42, "bolt")
    m.box(VDARK, (R + 0.2, -1.32, -1.3), (R + 1.0, -1.2, 1.3))                                # cable tray
    for z in (-0.8, 0.0, 0.8):
        m.pipe(RUBBER, [np.array([R + 0.5, -1.2, z]), np.array([R + 0.5, -2.2, z]), np.array([R + 0.9, -3.0, z]), np.array([R + 0.9, -HY + 0.5, z])], 0.1, 0.35, 8)
        m.cyl(STEEL, STEEL, (R + 0.5, -1.36, z), (0, 1, 0), 0.14, 0.1, 12)                     # cable glands
    # stator: maker's plate, RTD junction box with conduit, earthing boss
    nameplate(m, (-R - 0.012, 0.0, -1.45), (-1, 0, 0), (0, 1, 0), 1.1, 0.42, seed=22)
    jbox(m, (-R - 0.01, 0.0, 1.4), (-1, 0, 0), (0, 1, 0), 0.5, 0.55, 0.2,
         to=[(-R - 0.1, -0.8, 1.4), (-2.3, -2.2, 1.4), (-2.3, -HY + 0.5, 1.4)])
    for sx in (-1, 1):
        for sz in (-1, 1):
            lift_lug(m, (sx * 3.6, -HY + 0.25, sz * 3.2), (sx, 0, 0), (0, 0, 1), 0.2)
    # bearing pedestals + exposed couplings (spin) at both ends
    subs = []
    for s in (-1, 1):
        zp = s * 3.85
        m.bevel_box(DARK, (-1.0, -HY + 0.5, zp - 0.35), (1.0, 0.2, zp + 0.35), 0.08)
        m.cyl(PAINT, PAINT, (0, 0, zp - 0.4), (0, 0, 1), 0.95, 0.8, 32)
        light(m, (0.7, 0.6, zp + s * 0.41), (0, 0, s), 0.12, 0.05)
        jbox(m, (0.5, -2.2, zp + s * 0.352), (0, 0, s), (0, 1, 0), 0.32, 0.36, 0.12,
             to=[(0.5, -2.9, zp + s * 0.41), (0.5, -2.9, zp + s * 0.6), (0.5, -HY + 0.5, zp + s * 0.6)])
        warning_sign(m, (-0.55, -1.75, zp + s * 0.352), (0, 0, s), (0, 1, 0), 0.32, "!")
        m.cyl(GLASS, GLASS, (-0.55, -0.62, zp + s * 0.35), (0, 0, s), 0.1, 0.02, 12)              # oil sight glass
        m.torus_arc(CHROME, (-0.55, -0.62, zp + s * 0.37), (0, 0, 1), (1, 0, 0), 0.1, 0.018, 2 * math.pi, 12, 5)
        cp = Mesh()                                           # coupling + brake disc, local z out of the machine
        cp.cyl(STEEL, STEEL, (0, 0, -0.5), (0, 0, 1), 0.5, 1.0, 28)
        cp.cyl(SCR_D, SCR_D, (0, 0, 0.15), (0, 0, 1), 1.35, 0.12, 40)
        for k in range(12):
            a = 2 * math.pi * k / 12
            cp.box(VDARK, (1.0 * math.cos(a) - 0.08, 1.0 * math.sin(a) - 0.08, 0.13), (1.0 * math.cos(a) + 0.08, 1.0 * math.sin(a) + 0.08, 0.3))
        cp.cyl(DARK, DARK, (0, 0, 0.35), (0, 0, 1), 0.95, 0.25, 32)
        cp.bolts_ring(STEEL, (0, 0, 0.6), (0, 0, 1), 0.75, 8, 0.08)
        cp.box(YELLOW, (0.55, -0.08, 0.36), (0.95, 0.08, 0.61))       # paint mark shows it turning
        # v0.10: both couplings spin about block +Z like every other shaft-line part (engine flywheel, drive shaft);
        # the input one used to be placed with its Z along -Z and so turned the other way. Its mesh is turned
        # 180 degrees about X instead, so it still faces out of the machine.
        if s < 0:
            cp = cp.transformed(np.diag([1.0, -1.0, -1.0]))
        subs.append(sub("Propeller%s" % ("Out" if s > 0 else "In"), cp, (0, 0, s * 4.0), (0, 0, 1)))
        # brake caliper (static) clamping the disc
        m.bevel_box(YELLOW, (-0.25, 1.1, s * 4.15 - 0.2), (0.25, 1.55, s * 4.15 + 0.2), 0.05)
    for sx in (-1, 1):                                         # shaft-line direction: engine side (-Z) to output (+Z)
        for z in (-2.0, 2.0):
            flow_arrow(m, (sx * 3.2, -HY + 0.5, z), (0, 1, 0), (0, 0, 1), 0.9, 0.34)
    fan = fan_rotor(1.1, 7)
    subs.append(sub("PropellerFan", fan, (0, ct + 0.19, 0.6), (0, 1, 0)))
    f2 = np.array([0.95, ct, -1.6])                                    # v0.10: second, smaller exciter cooling fan
    m.tube(DARK, f2, (0, 1, 0), 0.6, 0.54, 0.28, 36)
    m.cyl(VDARK, VDARK, f2 + [0, -0.01, 0], (0, 1, 0), 0.54, 0.02, 36)
    grille_disc(m, f2 + [0, 0.28, 0], (0, 1, 0), 0.56, 8)
    subs.append(sub("PropellerFan2", fan_rotor(0.5, 5), f2 + [0, 0.15, 0], (0, 1, 0)))
    port(m, "L", (0, 0, -HZ), (0, 0, -1)); port(m, "L", (0, 0, HZ), (0, 0, 1))
    return m, subs


def drive_shaft4(cells):
    m = Mesh()
    H, HZ = 1.25, 1.25 * cells
    m.bevel_box(DARK, (-1.05, -H, -HZ + 0.6), (1.05, -H + 0.2, HZ - 0.6), 0.05)
    for sx in (-1, 1):
        m.box(VDARK, (sx * 0.95 - 0.1, -H, -HZ + 0.6), (sx * 0.95 + 0.1, -H + 0.32, HZ - 0.6))
    zs = [0.0] if cells == 1 else [-HZ + 1.6, 0.0, HZ - 1.6]
    for z in zs:
        m.bevel_box(PAINT, (-0.8, -H + 0.2, z - 0.32), (0.8, -0.3, z + 0.32), 0.06)
        m.cyl(PAINT, PAINT, (0, 0, z - 0.34), (0, 0, 1), 0.7, 0.68, 28)
        m.cyl(DARK, None, (0, 0, z - 0.36), (0, 0, 1), 0.72, 0.08, 28)
        m.cyl(DARK, None, (0, 0, z + 0.28), (0, 0, 1), 0.72, 0.08, 28)
        m.cyl(YELLOW, YELLOW, (0, 0.7, z), (0, 1, 0), 0.07, 0.12, 10)
        light(m, (0.55, -0.6, z + 0.33), (0, 0, 1), 0.1, 0.05)
    # open safety cage (bars) so the turning shaft stays visible
    zc0, zc1 = -HZ + 0.66, HZ - 0.66
    for k in range(7):
        a = math.radians(-20 + 220 * k / 6)
        p = np.array([0.95 * math.cos(a), 0.95 * math.sin(a), 0])
        m.beam(YELLOW, p + [0, 0, zc0], p + [0, 0, zc1], 0.05, 0.05)
    for z in np.linspace(zc0, zc1, 2 + 2 * cells):
        m.torus_arc(YELLOW, (0, 0, z), (0, 0, 1), (math.cos(math.radians(-20)), math.sin(math.radians(-20)), 0), 0.95, 0.035, math.radians(220), 16, 6)
    for sz in (-1, 1):                                                  # end bulkheads carry the ports
        housing(m, (-1.2, -H + 0.02, HZ - 0.62 if sz > 0 else -HZ + 0.33), (1.2, H - 0.02, HZ - 0.33 if sz > 0 else -HZ + 0.62), 0.08, DARK, PANEL_D,
                faces="xy" + ("-z" if sz > 0 else "+z"))
        zi = sz * (HZ - 0.62) - sz * 0.006                              # inner face of the bulkhead
        warning_sign(m, (-0.78, 0.72, zi), (0, 0, -sz), (0, 1, 0), 0.3, "!")
        nameplate(m, (0.72, 0.82, zi), (0, 0, -sz), (0, 1, 0), 0.5, 0.2, lines=2, seed=40 + sz)
    for sx in (-1, 1):                                                  # hazard edges along the base
        hazard(m, (sx * 1.052, -H + 0.1, -HZ + 0.62), (sx * 1.052, -H + 0.1, HZ - 0.62), (sx, 0, 0), 0.1)
        for z in [zz + dz for zz in zs for dz in (-0.47, 0.47)]:        # shaft-line direction arrows (towards +Z)
            if abs(z) + 0.17 < HZ - 0.62:
                flow_arrow(m, (sx * 0.95, -H + 0.32, z), (0, 1, 0), (0, 0, 1), 0.32, 0.17)
    for z in zs:                                                        # bearing temperature sensors
        jbox(m, (-0.81, -0.75, z), (-1, 0, 0), (0, 1, 0), 0.2, 0.22, 0.08, label=False,
             to=[(-0.86, -1.0, z), (-0.86, -1.0, z + 0.5), (-0.86, -H + 0.2, z + 0.5)])
    sh = Mesh()
    L = 2 * HZ - 1.24
    sh.cyl(STEEL, None, (0, 0, -L / 2), (0, 0, 1), 0.38, L, 28)
    for s in (-1, 1):
        sh.cyl(DARK, DARK, (0, 0, s * (L / 2 - 0.12) - 0.12), (0, 0, 1), 0.85, 0.24, 32)
        sh.bolts_ring(STEEL, (0, 0, s * (L / 2 - 0.12) - s * 0.13), (0, 0, -s), 0.65, 8, 0.07)
    for z in np.linspace(-L / 2 + 0.6, L / 2 - 0.6, 2 * cells):
        sh.box(YELLOW, (-0.08, 0.36, z - 0.15), (0.08, 0.41, z + 0.15))          # marks show it spinning
    port(m, "L", (0, 0, -HZ), (0, 0, -1)); port(m, "L", (0, 0, HZ), (0, 0, 1))
    return m, [sub("Propeller", sh, (0, 0, 0))]


def genset4(hx, hy, hz, kind):
    """Diesel generator set: skid, inline engine with exposed valve springs (pistons), radiator fan, alternator."""
    m = Mesh()
    s = hx / 1.25
    pdb = PORT_DEPTH[kind]
    plinth(m, hx * 0.97, hz * 0.97, -hy + pdb + 0.005, 0.22 * s)
    yp = -hy + pdb + 0.005 + 0.22 * s                                   # skid deck
    y0 = -hy + pdb + 0.3 * s
    # base frame rails + cross members between the skid deck and the machinery (it used to float above the skid)
    for sx in (-1, 1):
        m.box(DARK, (sx * 0.62 * s - 0.07 * s, yp, -hz * 0.92), (sx * 0.62 * s + 0.07 * s, y0, hz * 0.9))
    for z in (-hz * 0.86, -hz * 0.42, hz * 0.05, hz * 0.45):
        m.box(VDARK, (-0.55 * s, yp, z - 0.05 * s), (0.55 * s, y0 - 0.005, z + 0.05 * s))
    for sx in (-1, 1):
        for sz in (-1, 1):
            lift_lug(m, (sx * hx * 0.97 * 1.0, yp - 0.11 * s, sz * hz * 0.62), (sx, 0, 0), (0, 0, 1), 0.12 * s)
    for sz in (-1, 1):                                                  # forklift pockets
        for sx in (-1, 1):
            m.box(VDARK, (sx * 0.45 * hx - 0.16 * s, yp - 0.17 * s, sz * hz * 0.97 - 0.006 * sz), (sx * 0.45 * hx + 0.16 * s, yp - 0.05 * s, sz * hz * 0.97 + 0.004 * sz))
    # engine block on rubber mounts
    zf, zr = -hz * 0.5, hz * 0.25
    housing(m, (-0.55 * s, y0, zf), (0.55 * s, y0 + 0.95 * s, zr), 0.08 * s, PAINT, PANEL)
    for sx in (-1, 1):
        for z in (zf + 0.2 * s, zr - 0.2 * s):
            m.box(RUBBER, (sx * 0.55 * s - 0.04 * s, y0 - 0.002, z - 0.08 * s), (sx * 0.55 * s + 0.1 * s, y0 + 0.07 * s, z + 0.08 * s))
    m.bevel_box(DARK, (-0.45 * s, y0 + 0.95 * s, zf + 0.05 * s), (0.45 * s, y0 + 1.15 * s, zr - 0.05 * s), 0.04 * s)   # head
    m.box(SOOT, (-0.36 * s, y0 + 1.15 * s, zf + 0.1 * s), (0.36 * s, y0 + 1.17 * s, zr - 0.1 * s))
    ncyl = 4
    subs = []
    zcs = np.linspace(zf + 0.25 * s, zr - 0.25 * s, ncyl)
    for i, z in enumerate(zcs):
        for xo in (-0.15 * s, 0.15 * s):
            pv = Mesh()                                                  # valve spring + rocker tip, moves up/down
            pv.cyl(STEEL, STEEL, (0, 0, 0), (0, 1, 0), 0.07 * s, 0.16 * s, 10)
            for j in range(4):
                pv.torus_arc(SHINY, (0, 0.02 * s + j * 0.035 * s, 0), (0, 1, 0), (1, 0, 0), 0.085 * s, 0.012 * s, 2 * math.pi, 10, 5)
            pv.box(DARK, (-0.04 * s, 0.16 * s, -0.12 * s), (0.04 * s, 0.2 * s, 0.12 * s))
            subs.append(("Piston%d%d" % (i, int(xo > 0)), pv, np.eye(3), np.array([xo, y0 + 1.17 * s, z])))
    # v0.10: belt drive on the engine front: crank pulley, water pump and charging alternator, all spinning
    fz = zf
    bc = [((0, y0 + 0.3 * s, fz), 0.15 * s), ((0, y0 + 0.78 * s, fz), 0.11 * s), ((-0.62 * s, y0 + 0.62 * s, fz), 0.075 * s)]
    belt(m, bc, (0, 0, -1), 0.1 * s, 0.014 * s)
    m.cyl(SCR_D, SCR_D, (0, y0 + 0.78 * s, fz), (0, 0, -1), 0.13 * s, 0.03 * s, 20)                    # pump body
    m.ccyl(PAINT, PAINT, (-0.62 * s, y0 + 0.62 * s, fz - 0.04 * s), (0, 0, 1), 0.12 * s, 0.24 * s, 0.02 * s, 20)   # alternator
    m.box(DARK, (-0.56 * s, y0 + 0.56 * s, fz + 0.05 * s), (-0.5 * s, y0 + 0.68 * s, fz + 0.15 * s))        # its bracket
    for (c, r), nm in zip(bc, ("Crank", "WaterPump", "Charger")):
        pl = pulley(r, 0.07 * s, spokes=4 if r > 0.1 * s else 0).transformed(FLIP_X)
        subs.append(sub("Propeller" + nm, pl, np.asarray(c) - [0, 0, 0.065 * s], (0, 0, 1)))
    # injection pump on +X with a steel line to every cylinder, oil filter, dipstick, maker's plate
    ipc = np.array([0.66 * s, y0 + 0.55 * s, zf + 0.42 * s])
    m.bevel_box(DARK, ipc - [0.08 * s, 0.22 * s, 0.22 * s], ipc + [0.08 * s, 0.22 * s, 0.22 * s], 0.025 * s)
    for i, z in enumerate(zcs):
        p0 = ipc + [0.0, 0.22 * s, (i - 1.5) * 0.09 * s]
        m.pipe(STEEL, [p0, np.array([p0[0], y0 + 1.06 * s, p0[2]]), np.array([0.5 * s, y0 + 1.06 * s, z]), np.array([0.44 * s, y0 + 1.06 * s, z])],
               0.012 * s, 0.05 * s, 6)
    m.cyl(SCR_D, SCR_D, (0.66 * s, y0 + 0.08 * s, zf + 0.82 * s), (0, 1, 0), 0.09 * s, 0.3 * s, 16)            # oil filter
    m.cyl(YELLOW, None, (0.66 * s, y0 + 0.28 * s, zf + 0.82 * s), (0, 1, 0), 0.093 * s, 0.03 * s, 16)
    m.cyl(STEEL, None, (0.5 * s, y0 + 0.8 * s, zr - 0.12 * s), (0, 1, 0), 0.01 * s, 0.35 * s, 6)                 # dipstick
    m.torus_arc(YELLOW, (0.5 * s, y0 + 1.19 * s, zr - 0.12 * s), (0, 0, 1), (1, 0, 0), 0.035 * s, 0.01 * s, 2 * math.pi, 10, 5)
    nameplate(m, (0.552 * s, y0 + 0.6 * s, zf + 0.95 * s), (1, 0, 0), (0, 1, 0), 0.34 * s, 0.14 * s, seed=11)
    m.ccyl(SCR_D, SCR_D, (-0.64 * s, y0 + 0.28 * s, zr - 0.5 * s), (0, 0, 1), 0.1 * s, 0.38 * s, 0.02 * s, 16)  # starter motor
    jbox(m, (-0.555 * s, y0 + 0.45 * s, zf + 0.35 * s), (-1, 0, 0), (0, 1, 0), 0.2 * s, 0.16 * s, 0.07 * s)
    # exhaust manifold + turbo + flex bellows + silencer with a rain flap
    m.pipe(SOOT, [np.array([-0.55 * s, y0 + 0.85 * s, zcs[0]]), np.array([-0.75 * s, y0 + 0.85 * s, zcs[0]]), np.array([-0.75 * s, y0 + 0.85 * s, zcs[-1]]),
                  np.array([-0.75 * s, y0 + 1.4 * s, zr + 0.2 * s])], 0.08 * s, 0.2 * s, 10)
    for z in zcs[1:-1]:
        m.pipe(SOOT, [np.array([-0.55 * s, y0 + 0.85 * s, z]), np.array([-0.67 * s, y0 + 0.85 * s, z])], 0.06 * s, None, 8)
    for i in range(4):
        m.torus_arc(STEEL, (-0.75 * s, y0 + (1.05 + i * 0.05) * s, zr + 0.2 * s - 0.0), (0, 1, 0), (1, 0, 0), 0.08 * s, 0.014 * s, 2 * math.pi, 12, 5)
    m.cyl(STEEL, STEEL, (-0.75 * s, y0 + 1.4 * s, zr + 0.2 * s), (0, 1, 0), 0.2 * s, 0.25 * s, 16)
    m.torus_arc(DARK, (-0.75 * s, y0 + 1.47 * s, zr + 0.2 * s), (0, 1, 0), (1, 0, 0), 0.2 * s, 0.015 * s, 2 * math.pi, 16, 5)
    m.torus_arc(DARK, (-0.75 * s, y0 + 1.58 * s, zr + 0.2 * s), (0, 1, 0), (1, 0, 0), 0.2 * s, 0.015 * s, 2 * math.pi, 16, 5)
    m.cyl(SOOT, SOOT, (-0.75 * s, y0 + 1.65 * s, zr + 0.2 * s), (0, 1, 0), 0.06 * s, 0.12 * s, 10)
    fl = np.array([-0.75 * s, y0 + 1.79 * s, zr + 0.2 * s])
    m.obox(SOOT, fl + [0, 0.01 * s, 0.01 * s], np.array([0.07 * s, 0, 0]), np.array([0, math.cos(0.35), -math.sin(0.35)]) * 0.004 * s,
           np.array([0, math.sin(0.35), math.cos(0.35)]) * 0.07 * s)
    warning_sign(m, (-0.75 * s - 0.205 * s, y0 + 1.52 * s, zr + 0.2 * s), (-1, 0, 0), (0, 1, 0), 0.13 * s, "hot")
    # radiator at the front: core behind a pusher fan in a shroud, filler cap, hoses to the engine
    rz = -hz * 0.92
    ry1 = min(hy * 0.95, y0 + 1.9 * s)
    housing(m, (-hx * 0.9, y0, rz), (hx * 0.9, ry1, rz + 0.35 * s), 0.06 * s, PAINT, PANEL_D, faces="x+y")
    fc = np.array([0, y0 + 0.9 * s, rz])
    vent(m, fc + [0, 0, -0.001], (0, 0, -1), (0, 1, 0), hx * 1.6, (ry1 - y0) * 0.9, 9)
    fs = 0.16 * s
    m.tube(DARK, fc - [0, 0, fs], (0, 0, 1), 0.7 * s, 0.64 * s, fs, 40)
    grille_disc(m, fc - [0, 0, fs + 0.01 * s], (0, 0, -1), 0.66 * s, 10)
    subs.append(sub("PropellerFan", fan_rotor(0.6 * s, 6), fc - [0, 0, fs * 0.5], (0, 0, -1)))
    m.cyl(STEEL, STEEL, (-0.65 * s, ry1, rz + 0.17 * s), (0, 1, 0), 0.06 * s, 0.06 * s, 12)
    m.cyl(YELLOW, YELLOW, (-0.65 * s, ry1 + 0.06 * s, rz + 0.17 * s), (0, 1, 0), 0.08 * s, 0.035 * s, 12)
    for sx, yy, ye in ((1, ry1 - 0.25 * s, y0 + 0.75 * s), (-1, y0 + 0.25 * s, y0 + 0.2 * s)):
        m.pipe(RUBBER, [np.array([sx * 0.42 * s, yy, rz + 0.35 * s]), np.array([sx * 0.42 * s, yy, rz + 0.55 * s]),
                        np.array([sx * 0.3 * s, ye, zf - 0.2 * s]), np.array([sx * 0.3 * s, ye, zf])], 0.06 * s, 0.12 * s, 10)
    light_strip(m, (-hx * 0.75, ry1 + 0.006, rz + 0.06 * s), (hx * 0.4, ry1 + 0.006, rz + 0.06 * s), (0, 1, 0), 0.05 * s)
    # alternator at the back with a terminal box, cables to the control box and a maker's plate
    ac = np.array([0, y0 + 0.5 * s, zr])
    m.cyl(PAINT, PAINT, ac, (0, 0, 1), 0.5 * s, hz * 0.55, 32)
    for z in np.linspace(zr + 0.1 * s, zr + hz * 0.5, 5):
        m.cyl(DARK, None, (0, y0 + 0.5 * s, z - 0.02 * s), (0, 0, 1), 0.53 * s, 0.04 * s, 32)
    for sx in (-1, 1):
        m.box(DARK, (sx * 0.38 * s - 0.08 * s, y0, zr + 0.15 * s), (sx * 0.38 * s + 0.08 * s, y0 + 0.2 * s, zr + hz * 0.5))   # feet
    tb = np.array([0.0, y0 + 1.0 * s, zr + hz * 0.3])
    jbox(m, tb - [0, 0.02 * s, 0], (0, 1, 0), (0, 0, 1), 0.36 * s, 0.3 * s, 0.16 * s, label=False)
    cable_bundle(m, [tb + [0.18 * s, 0.07 * s, -0.05 * s], tb + [0.55 * s, 0.07 * s, -0.05 * s], np.array([0.75 * s, y0 + 0.92 * s, zr + 0.06 * s])],
                 0.03 * s, 3)
    nameplate(m, ac + [-0.502 * s, 0.05 * s, hz * 0.27], (-1, 0, 0), (0, 1, 0), hz * 0.2, 0.16 * s, seed=12)
    warning_sign(m, ac + [-0.535 * s, -0.22 * s, hz * 0.11], (-1, 0, 0), (0, 1, 0), 0.15 * s, "bolt")
    if kind == "L":                                                     # rear bulkhead carrying the back port
        housing(m, (-hx * 0.96, y0, hz - 0.62), (hx * 0.96, hy * 0.96, hz - 0.33), 0.06, PAINT, PANEL_D, faces="xy-z")
        warning_sign(m, (-hx * 0.55, hy * 0.55, hz - 0.62 - 0.004), (0, 0, -1), (0, 1, 0), 0.32, "bolt")
        jbox(m, (hx * 0.55, hy * 0.5, hz - 0.62 - 0.004), (0, 0, -1), (0, 1, 0), 0.3, 0.36, 0.12,
             to=[(hx * 0.55, y0 + 0.15, hz - 0.68), (hx * 0.55, y0 + 0.15, hz - 0.62)])
    else:
        ae = zr + hz * 0.55
        m.tube(DARK, (0, y0 + 0.5 * s, ae), (0, 0, 1), 0.47 * s, 0.42 * s, 0.1 * s, 24)
        grille_disc(m, (0, y0 + 0.5 * s, ae + 0.1 * s), (0, 0, 1), 0.42 * s, 8)
        subs.append(sub("PropellerAlt", fan_rotor(0.38 * s, 9), (0, y0 + 0.5 * s, ae + 0.05 * s), (0, 0, 1)))
    # control box: screen, gauges, status strip; the engine's air intake on top (filter can, fan in a shroud)
    cb0, cb1 = np.array([0.62 * s, y0, zr - 0.6 * s]), np.array([hx * 0.95, y0 + 0.9 * s, zr + 0.1 * s])
    housing(m, cb0, cb1, 0.04 * s, PAINT, PANEL_D)
    screen(m, (cb1[0] + 0.004, y0 + 0.62 * s, zr - 0.25 * s), (1, 0, 0), (0, 1, 0), 0.4 * s, 0.24 * s, 4, seed=4)
    for i, y in enumerate((0.62, 0.36)):
        gauge2(m, ((cb0[0] + cb1[0]) / 2 + (i - 0.5) * 0.0, y0 + y * s, cb0[2] - 0.004), (0, 0, -1), 0.07 * s)
    m.cyl(YELLOW, YELLOW, ((cb0[0] + cb1[0]) / 2, y0 + 0.16 * s, cb0[2] - 0.004), (0, 0, -1), 0.06 * s, 0.02 * s, 12)    # e-stop
    m.cyl(MATTE, MATTE, ((cb0[0] + cb1[0]) / 2, y0 + 0.16 * s, cb0[2] - 0.024 * s), (0, 0, -1), 0.04 * s, 0.04 * s, 12)
    light_strip(m, (cb1[0] + 0.004, y0 + 0.15 * s, zr - 0.5 * s), (cb1[0] + 0.004, y0 + 0.15 * s, zr), (1, 0, 0), 0.04 * s)
    ic = np.array([0.9 * s, y0 + 0.9 * s, zr - 0.25 * s])
    m.cyl(DARK, DARK, ic, (0, 1, 0), 0.27 * s, 0.2 * s, 24)
    m.cyl(YELLOW, None, ic + [0, 0.08 * s, 0], (0, 1, 0), 0.272 * s, 0.03 * s, 24)
    m.tube(STEEL, ic + [0, 0.2 * s, 0], (0, 1, 0), 0.27 * s, 0.24 * s, 0.14 * s, 24)
    grille_disc(m, ic + [0, 0.345 * s, 0], (0, 1, 0), 0.25 * s, 6)
    m.pipe(DARK, [ic + [-0.2 * s, 0.1 * s, 0], np.array([0.6 * s, y0 + 1.0 * s, zr - 0.25 * s])], 0.06 * s, None, 10)
    subs.append(sub("PropellerIntake", fan_rotor(0.22 * s, 7), ic + [0, 0.27 * s, 0], (0, 1, 0), (0, 0, 1)))
    light(m, (hx * 0.955, y0 + 0.7 * s, zr - 0.3 * s - 0.24 * s), (1, 0, 0), 0.12 * s, 0.05 * s)
    if kind == "L":
        port(m, "L", (0, -hy, 1.25), (0, -1, 0)); port(m, "L", (0, 0, hz), (0, 0, 1))
    else:
        port(m, "S", (0.25, -hy, 0.5), (0, -1, 0)); port(m, "S", (0.25, -hy, -0.5), (0, -1, 0))
    out = []
    for sname, mm, R, t in subs:
        out.append((sname, mm, R, t))
    return m, out


def _scaled_build(fn, scale):
    KIT["scale"] = scale
    try:
        return fn()
    finally:
        KIT["scale"] = 1.0


def _gen(fn, small):
    m, subs = _scaled_build(fn, 0.2 if small else 1.0)
    if small:
        sm = scaled4(m, 0.2)
        sm.small_scale = None
        sm.ports = [(("S" if k == "L" else k), p * 0.2, n, l, u) for k, p, n, l, u in m.__dict__.get("ports", [])]
        subs = [(n_, mm.transformed(None, (0, 0, 0), 0.2), R, t * 0.2) for n_, mm, R, t in subs]
        return sm, "-", subs
    return m, "-", subs


MODELS["GWShaftGeneratorLarge"] = lambda: _gen(shaft_generator4, False)
MODELS["GWShaftGeneratorSmall"] = lambda: _gen(shaft_generator4, True)
MODELS["GWDriveShaftLarge"] = lambda: _gen(lambda: drive_shaft4(1), False)
MODELS["GWDriveShaftLarge3"] = lambda: _gen(lambda: drive_shaft4(3), False)
MODELS["GWDriveShaftSmall"] = lambda: _gen(lambda: drive_shaft4(1), True)
MODELS["GWDriveShaftSmall3"] = lambda: _gen(lambda: drive_shaft4(3), True)


def _genset(kind):
    if kind == "L":
        src = r"Models\Cubes\large\HydrogenEngine.mwm"
        m, subs = genset4(1.25, 1.25, 2.5, "L")
    else:
        src = r"Models\Cubes\small\HydrogenEngine.mwm"
        m0, subs0 = genset4(0.5, 0.5, 0.75, "S")
        Ry = np.array([[0, 0, 1.0], [0, 1, 0], [-1.0, 0, 0]])          # long axis Z -> X
        m = m0.transformed(Ry)
        m.ports = [(k, Ry @ p_, Ry @ n_, l, u) for k, p_, n_, l, u in m0.ports]
        subs = [(n_, mm, Ry @ R, Ry @ t) for n_, mm, R, t in subs0]
    m.nosrcports = True
    return m, src, subs


MODELS["GWDieselGeneratorLarge"] = lambda: _genset("L")
MODELS["GWDieselGeneratorSmall"] = lambda: _genset("S")


# ------------------------------------------------------------------------------------------- marine engine

def marine4():
    m = marine_engine(True)
    HX, HY, HZ = 3.75, 5.0, 7.5
    ya = -1.25
    d = PORT_DEPTH["L"]
    # fuel oil inlet modules either side at the front (each carries a side port), bottom port under the bedplate
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 2.85, sx * (HX - d)))
        housing(m, (x0, -HY + d, -7.42), (x1, -2.55, -5.08), 0.1, PAINT, PANEL_D, faces="yz")
        m.pipe(STEEL, [np.array([sx * 3.1, -2.55, -6.6]), np.array([sx * 3.1, -1.9, -6.6]), np.array([sx * 2.3, -1.9, -6.6])], 0.14, 0.35, 10)
        valve(m, (sx * 3.1, -2.2, -6.6), (0, 1, 0), 0.1, (sx, 0, 0))
        light(m, (sx * (HX - d) + sx * 0.004, -2.75, -5.4), (sx, 0, 0), 0.25, 0.08)
        hazard(m, (sx * (HX - d + 0.005), -2.65, -7.3), (sx * (HX - d + 0.005), -2.65, -5.2), (sx, 0, 0), 0.12)
    # output bulkhead + pedestal carrying the shaft port at the back
    housing(m, (-1.2, ya - 1.2, HZ - 0.62), (1.2, ya + 1.2, HZ - d), 0.08, DARK, PANEL_D, faces="xy")
    m.bevel_box(DARK, (-1.0, -HY + d, HZ - 0.7), (1.0, ya - 1.15, HZ - 0.4), 0.06)
    # status lights on the control stand and cylinder covers
    for i, y in enumerate((1.95, 2.15)):
        light(m, (2.89, y, -6.25), (-1, 0, 0), 0.14, 0.06)
    for z in (-5.6, -0.05, 3.65):
        light(m, (2.11, 1.9, z), (1, 0, 0), 0.2, 0.07)
    port(m, "L", (0, -HY, -6.25), (0, -1, 0))
    port(m, "L", (-HX, -3.75, -6.25), (-1, 0, 0))
    port(m, "L", (HX, -3.75, -6.25), (1, 0, 0))
    port(m, "L", (0, ya, HZ), (0, 0, 1))
    # ---- moving parts (hydrogen-engine type): crossheads + rods go up and down, crankshaft and flywheel turn
    subs = []
    zc = [-5.6 + i * 1.85 for i in range(6)]
    zf, zr = -6.8, zc[-1] + 1.0
    for i, z in enumerate(zc):
        for sx in (-1, 1):                                         # crosshead guides (static)
            m.box(SHINY, (sx * 0.5 - 0.05, -0.75, z - 0.2), (sx * 0.5 + 0.05, 0.3, z + 0.2))
            m.box(DARK, (sx * 0.62 - 0.07, -0.75, z - 0.25), (sx * 0.62 + 0.07, 0.3, z + 0.25))
        m.cyl(DARK, DARK, (0, 0.3, z), (0, 1, 0), 0.22, 0.3, 16)   # stuffing box
        for zb_ in (z - 0.92, z + 0.92):                           # main bearings
            m.bevel_box(DARK, (-0.55, -2.2, zb_ - 0.12), (0.55, ya + 0.15, zb_ + 0.12), 0.04)
        pt = Mesh()                                                # piston rod + crosshead + connecting rod (moves along Y)
        pt.cyl(CHROME, None, (0, -0.05, 0), (0, 1, 0), 0.1, 0.75, 16)
        pt.bevel_box(SCR, (-0.44, -0.3, -0.18), (0.44, 0.0, 0.18), 0.04)
        pt.box(STEEL, (-0.5, -0.26, -0.14), (-0.44, -0.04, 0.14)); pt.box(STEEL, (0.44, -0.26, -0.14), (0.5, -0.04, 0.14))
        pt.cyl(SHINY, SHINY, (-0.32, -0.15, 0), (1, 0, 0), 0.09, 0.64, 12)
        for sz in (-1, 1):
            pt.beam(PAINT, (0, -0.2, sz * 0.12), (0, -1.15, sz * 0.12), 0.16, 0.07, (0, 0, 1))
        pt.cyl(DARK, DARK, (0, -1.15, -0.2), (0, 0, 1), 0.17, 0.4, 14)
        subs.append(("Piston%d" % i, pt, np.eye(3), np.array([0.0, 0.0, z])))
    cs = Mesh()                                                    # crankshaft, local Z along the engine
    cs.cyl(SHINY, None, (0, 0, zf + 0.1), (0, 0, 1), 0.2, zr - zf - 0.2, 20)
    for i, z in enumerate(zc):
        a = 2 * math.pi * [0, 4, 2, 5, 1, 3][i] / 6
        d = np.array([math.cos(a), math.sin(a), 0])
        for dz in (-0.3, 0.3):
            cs.obox(SCR_D, d * 0.22 + [0, 0, z + dz], d * 0.42, np.cross([0, 0, 1], d) * 0.26, np.array([0, 0, 0.07]))
        cs.cyl(SHINY, None, d * 0.45 + [0, 0, z - 0.25], (0, 0, 1), 0.14, 0.5, 12)
        cs.box(YELLOW, d * 0.6 + [-0.03, -0.03, z - 0.31], d * 0.6 + [0.03, 0.03, z - 0.24])
    subs.append(("Camshaft", cs, np.eye(3), np.array([0.0, ya, 0.0])))
    fw = Mesh()                                                    # flywheel with turning marks
    fw.cyl(VDARK, VDARK, (0, 0, 0), (0, 0, 1), 2.25, 0.5, 48)
    fw.cyl(DARK, None, (0, 0, 0.05), (0, 0, 1), 2.28, 0.4, 48)
    fw.cyl(STEEL, STEEL, (0, 0, -0.05), (0, 0, 1), 0.7, 0.6, 24)
    for k in range(24):
        a = 2 * math.pi * k / 24
        fw.box(YELLOW, (2.29 * math.cos(a) - 0.04, 2.29 * math.sin(a) - 0.04, 0.1), (2.29 * math.cos(a) + 0.04, 2.29 * math.sin(a) + 0.04, 0.4))
    for k in range(6):
        a = 2 * math.pi * k / 6
        fw.cyl(SOOT, SOOT, (1.4 * math.cos(a), 1.4 * math.sin(a), -0.01), (0, 0, 1), 0.32, 0.52, 16)
    subs.append(("PropellerFlywheel", fw, np.eye(3), np.array([0.0, ya, zr])))
    return m, subs


def heater4():
    """Fuel oil heater + purifier skid (gas-generator type): steam heater shell, disc-stack separator, sludge tank.
    Fuel Oil in, heated fuel ("Shaft Power" for the engine) out. Ports top and bottom."""
    m = Mesh()
    hx, hy, hz = 1.25, 2.5, 1.25
    d = PORT_DEPTH["L"]
    yb, yt = -hy + d, hy - d
    housing(m, (-hx + 0.03, yb, -hz + 0.03), (hx - 0.03, yb + 0.4, hz - 0.03), 0.06, DARK, PANEL_D, faces="xz")
    housing(m, (-hx + 0.03, yt - 0.4, -hz + 0.03), (hx - 0.03, yt, hz - 0.03), 0.06, PAINT, PANEL, faces="xz")
    hazard(m, (-hx * 0.95, yb + 0.2, -hz + 0.02), (hx * 0.95, yb + 0.2, -hz + 0.02), (0, 0, -1), 0.12)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.beam(DARK, (sx * (hx - 0.12), yb + 0.4, sz * (hz - 0.12)), (sx * (hx - 0.12), yt - 0.4, sz * (hz - 0.12)), 0.14)
    y0, y1 = yb + 0.4, yt - 0.4
    # steam heater: horizontal shell with insulation bands and a bolted head (upper half)
    hc = np.array([0, y1 - 0.55, 0.15])
    m.cyl(SCR, None, hc + [-0.85, 0, 0], (1, 0, 0), 0.42, 1.5, 28)
    m.dome(SCR, hc + [-0.85, 0, 0], (-1, 0, 0), 0.42, 0.15, 28, 4)
    m.cyl(DARK, DARK, hc + [0.65, 0, 0], (1, 0, 0), 0.48, 0.14, 28)
    m.bolts_ring(STEEL, hc + [0.79, 0, 0], (1, 0, 0), 0.42, 12, 0.03)
    for x in (-0.5, 0.0, 0.4):
        m.cyl(DARK, None, hc + [x, 0, 0], (1, 0, 0), 0.44, 0.06, 28)
    gauge(m, hc + [-0.2, 0.0, -0.43], (0, 0, -1), 0.09)
    # disc-stack separator (lower half): motor, bowl casing, sludge outlet
    sc = np.array([-0.3, y0, -0.25])
    m.bevel_box(PAINT, sc + [-0.5, 0, -0.5], sc + [0.5, 0.5, 0.5], 0.06)
    m.frustum(SHINY, None, SHINY, sc + [0, 0.5, 0], (0, 1, 0), 0.42, 0.3, 0.45, 28)
    m.cyl(STEEL, STEEL, sc + [0, 0.95, 0], (0, 1, 0), 0.14, 0.2, 16)
    m.cyl(PAINT, PAINT, sc + [0.62, 0.05, 0], (0, 1, 0), 0.22, 0.55, 20)
    m.fins(DARK, sc + [0.62, 0.1, 0], (0, 1, 0), 0.22, 0.45, 10, 0.04, 0.015)
    light(m, sc + [0, 0.35, -0.505], (0, 0, -1), 0.16, 0.06)
    m.cyl(SCR_D, SCR_D, (0.65, y0, 0.55), (0, 1, 0), 0.3, 0.7, 20)                    # sludge tank
    m.pipe(STEEL, [sc + [0, 1.15, 0], sc + [0, 1.35, 0], hc + [-0.3, -0.42, -0.4] + [0, 0, 0]], 0.06, 0.15, 10)
    m.pipe(STEEL, [hc + [0.5, 0.42, 0], hc + [0.5, 0.75, 0], np.array([0.5, y1, -0.4])], 0.07, 0.18, 10)
    m.pipe(STEEL, [np.array([0.0, y0, -0.9]), sc + [-0.6, 0.3, -0.6] + [0.3, 0, 0.3]], 0.06, None, 10)
    valve(m, (0.5, y1 - 0.2, -0.4), (0, 1, 0), 0.07, (1, 0, 0))
    light(m, (hx - 0.12, y1 - 0.25, hz - 0.03), (0, 0, 1), 0.14, 0.05)
    # frame cross-bracing on the back and the -X side
    for a, b in (((-hx + 0.12, y0, hz - 0.12), (hx - 0.12, y1, hz - 0.12)), ((hx - 0.12, y0, hz - 0.12), (-hx + 0.12, y1, hz - 0.12)),
                 ((-hx + 0.12, y0, -hz + 0.12), (-hx + 0.12, y1, hz - 0.12)), ((-hx + 0.12, y0, hz - 0.12), (-hx + 0.12, y1, -hz + 0.12))):
        m.beam(DARK, a, b, 0.07, 0.07)
    for a, b in (((-hx + 0.12, y0, hz - 0.12), (hx - 0.12, y0, hz - 0.12)), ((-hx + 0.12, y1, hz - 0.12), (hx - 0.12, y1, hz - 0.12))):
        m.beam(DARK, a, b, 0.1, 0.1)
    # relief valve + steam trap on the heater shell, control box on the front-left post, signs
    rv = hc + [-0.4, 0.42, 0.0]
    m.cyl(DARK, DARK, rv, (0, 1, 0), 0.07, 0.12, 12)
    m.ccyl(STEEL, STEEL, rv + [0, 0.12, 0], (0, 1, 0), 0.06, 0.22, 0.015, 12)
    m.beam(YELLOW, rv + [0, 0.3, 0], rv + [0.22, 0.26, 0], 0.025)
    st = hc + [0.3, -0.62, -0.2]
    m.bevel_box(SCR_D, st - [0.09, 0.07, 0.09], st + [0.09, 0.07, 0.09], 0.02)
    m.pipe(STEEL, [hc + [0.3, -0.42, -0.2], st + [0, 0.07, 0]], 0.03, None, 8)
    m.pipe(STEEL, [st - [0, 0.07, 0], st - [0, 0.25, 0], st + [0.45, -0.25, 0]], 0.03, 0.08, 8)
    gauge(m, hc + [0.2, 0.25, -0.38], (0, 0, -1), 0.08)
    cbx = np.array([-hx + 0.2, y0 + 1.0, -hz + 0.05])
    jbox(m, cbx + [0.22, 0, 0], (0, 0, -1), (0, 1, 0), 0.36, 0.46, 0.12, to=[cbx + [0.22, -0.3, 0.06], cbx + [0.22, -0.3, 0.3], cbx + [0.22, -0.85, 0.3]])
    screen(m, cbx + [0.22, 0.06, -0.125], (0, 0, -1), (0, 1, 0), 0.26, 0.18, 3, seed=9)
    warning_sign(m, (hx - 0.12, y1 - 0.55, -hz + 0.05), (0, 0, -1), (0, 1, 0), 0.24, "hot")
    nameplate(m, sc + [0, 0.28, -0.505], (0, 0, -1), (0, 1, 0), 0.4, 0.14, lines=2, seed=13)
    port(m, "L", (0, -hy, 0), (0, -1, 0)); port(m, "L", (0, hy, 0), (0, 1, 0))
    m.nosrcports = True
    return m, []


def _heater(small):
    m, subs = _scaled_build(heater4, 0.2 if small else 1.0)
    if small:
        sm = scaled4(m, 0.2)
        sm.ports = [("S", p * 0.2, n, l, u) for k, p, n, l, u in m.__dict__.get("ports", [])]
        sm.nosrcports = True
        return sm, "-"
    return m, "-"


MODELS["GWFuelOilHeaterLarge"] = lambda: _heater(False)
MODELS["GWFuelOilHeaterSmall"] = lambda: _heater(True)
BIG_HALF["GWFuelOilHeaterLarge"] = (1.25, 2.5, 1.25)
BIG_HALF["GWFuelOilHeaterSmall"] = (0.25, 0.5, 0.25)
MODELS["GWMarineEngineLarge"] = lambda: _gen(marine4, False)
MODELS["GWMarineEngineSmall"] = lambda: _gen(marine4, True)


# ------------------------------------------------------------------------------------------- V16 marine engine (v0.6)

V16_BANK = math.radians(30)          # each bank leans 30 deg off vertical (60 deg V)
V16_Z = [-5.0 + i * 1.43 for i in range(8)]


def v16_engine():
    """Medium-speed V16 marine diesel: closed crankcase on a skid, two banks of eight cylinders with the crossheads and
    piston rods exposed between the crankcase deck and the cylinder blocks, a camshaft turning in an open trough in
    the V, twin turbochargers at the front and a flywheel at the back. Crank axis along Z at y = -1.25."""
    m = Mesh()
    HX, HY, HZ = 3.75, 5.0, 7.5
    ya = -1.25
    d = PORT_DEPTH["L"]
    z0, z1 = -5.75, 5.75                                     # cylinder blocks
    sn, cs_ = math.sin(V16_BANK), math.cos(V16_BANK)
    Z = np.array([0, 0, 1.0])

    def bank(s):
        b = np.array([s * sn, cs_, 0.0])                        # out along the cylinder
        p = np.array([s * cs_, -sn, 0.0])                       # sideways, away from the V
        return b, p

    def P(s, r, q=0.0, z=0.0):
        b, p = bank(s)
        return np.array([0, ya, 0.0]) + b * r + p * q + Z * z

    # skid, sump, crankcase with doors
    m.bevel_box(DARK, (-3.0, -HY + d, -7.3), (3.0, -4.2, 6.9), 0.1)
    for z in np.arange(-6.9, 6.8, 1.2):
        for sx in (-1, 1):
            m.box(VDARK, (sx * 2.8 - 0.18, -HY, z - 0.2), (sx * 2.8 + 0.18, -HY + d + 0.02, z + 0.2))
    m.bevel_box(SCR_D, (-1.9, -4.2, -5.9), (1.9, -3.0, 5.7), 0.1)
    housing(m, (-2.3, -3.0, -6.0), (2.3, -0.4, 5.8), 0.14, PAINT, PANEL_D, faces="z")
    for z in V16_Z:
        for sx in (-1, 1):
            m.bevel_box(DARK, (sx * 2.3 - 0.05, -2.6, z - 0.5), (sx * 2.3 + 0.05, -0.8, z + 0.5), 0.03)
            m.cyl(STEEL, STEEL, (sx * 2.34, -1.7, z), (sx, 0, 0), 0.2, 0.1, 16)
            m.bolts_ring(STEEL, (sx * 2.35, -1.7, z), (sx, 0, 0), 0.38, 8, 0.04)
            grab_rail(m, (sx * 2.35, -2.38, z - 0.22), (sx * 2.35, -2.38, z + 0.22), (sx, 0, 0), 0.025, 0.07, STEEL)
    hazard(m, (-2.2, -3.05, -6.02), (2.2, -3.05, -6.02), (0, 0, -1), 0.1)
    # each bank: frame, deck, exposed crosshead guides, cylinder block, heads, rocker cover, exhaust manifold
    for s in (-1, 1):
        b, p = bank(s)
        zm = (z0 + z1) / 2
        m.obox(PAINT, P(s, 1.3, 0, zm), b * 0.72, p * 0.78, Z * 5.85)                       # bank frame
        m.obox(DARK, P(s, 2.0, 0, zm), b * 0.04, p * 0.86, Z * 5.9)                         # crankcase deck
        m.obox(PAINT, P(s, 3.85, 0, zm), b * 0.55, p * 0.62, Z * (z1 - zm))                 # cylinder block
        m.obox(DARK, P(s, 3.32, 0, zm), b * 0.04, p * 0.7, Z * (z1 - zm + 0.05))            # block foot flange
        m.obox(SCR_D, P(s, 5.0, 0, zm), b * 0.15, p * 0.45, Z * (z1 - zm - 0.05))           # rocker cover
        for z in np.linspace(z0 + 0.4, z1 - 0.4, 5):
            m.obox(STEEL, P(s, 5.16, 0, z), b * 0.02, p * 0.12, Z * 0.06)                   # cover bolts
        m.cyl(DARK, DARK, P(s, 4.75, 1.0, -6.2), Z, 0.32, 11.9, 24)                         # exhaust manifold
        m.cyl(SHINY, SHINY, P(s, 4.2, -0.78, -5.6), Z, 0.06, 11.0, 10)                        # common-rail fuel line
        for z in np.linspace(-5.4, 5.2, 6):
            m.obox(DARK, P(s, 4.12, -0.7, z), b * 0.12, p * 0.1, Z * 0.05)                    # rail clamps
        for z in np.linspace(-6.0, 5.5, 8):
            m.cyl(STEEL, None, P(s, 4.75, 1.0, z), Z, 0.34, 0.08, 24)
        for zc in (-5.75, 5.75):
            for sq in (-1, 1):                                                              # frame columns at the ends
                m.obox(VDARK, P(s, 2.65, sq * 0.7, zc - 0.08 * np.sign(zc)), b * 0.65, p * 0.08, Z * 0.08)
        for i, z in enumerate(V16_Z):
            m.cyl(PAINT, None, P(s, 3.3, 0, z), b, 0.6, 1.1, 24)                             # liner jacket
            m.cyl(DARK, DARK, P(s, 3.3, 0, z), -b, 0.22, 0.12, 16)                          # stuffing box
            for sq in (-1, 1):                                                              # crosshead guides fore and aft
                m.obox(SHINY, P(s, 2.65, 0, z + sq * 0.235), b * 0.63, p * 0.26, Z * 0.025)
                m.obox(DARK, P(s, 2.65, 0, z + sq * 0.3), b * 0.63, p * 0.34, Z * 0.04)
            m.obox(VDARK, P(s, 2.045, 0, z), b * 0.006, p * 0.2, Z * 0.2)                    # rod slot in the deck
            m.obox(DARK, P(s, 4.63, 0, z), b * 0.22, p * 0.62, Z * 0.6)                     # cylinder head
            m.bolts_ring(STEEL, P(s, 4.85, 0, z), b, 0.5, 8, 0.05)
            m.cyl(STEEL, STEEL, P(s, 4.7, -0.55, z + 0.25), -p, 0.07, 0.3, 8)               # injector
            m.pipe(STEEL, [P(s, 4.2, -0.78, z + 0.25), P(s, 4.55, -0.86, z + 0.25), P(s, 4.7, -0.86, z + 0.25)], 0.022, 0.06, 6)
            m.pipe(DARK, [P(s, 4.63, 0.6, z), P(s, 4.7, 0.8, z)], 0.15, None, 12)   # exhaust branch
            light(m, P(s, 3.85, 0.62, z) + p * 0.004, p, 0.16, 0.05)
    # twin turbochargers at the front, in the V
    subs = []
    for s in (-1, 1):
        tc = np.array([s * 1.0, 3.6, 0.0])
        m.cyl(STEEL, STEEL, tc + [0, 0, -6.5], Z, 0.72, 0.5, 32)                            # turbine casing
        m.cyl(SHINY, None, tc + [0, 0, -7.15], Z, 0.66, 0.65, 32)                            # compressor housing
        m.tube(DARK, tc + [0, 0, -7.4], Z, 0.5, 0.42, 0.3, 28)                              # intake bell
        m.ring(STEEL, tc + [0, 0, -7.4], Z, 0.42, 0.56, 28)
        m.cyl(VDARK, VDARK, tc + [0, 0, -6.9], Z, 0.42, 0.02, 24)                           # back of the intake
        m.pipe(SOOT, [tc + [0, 0.5, -6.25], tc + [0, 1.25, -6.25]], 0.26, None, 16)        # exhaust stack
        m.cyl(STEEL, None, tc + [0, 1.25, -6.25], (0, 1, 0), 0.3, 0.08, 16)
        m.pipe(DARK, [P(s, 4.75, 1.0, -6.2), P(s, 4.75, 1.0, -6.25) + [0, 0.6, 0], tc + [s * 0.6, 0, -6.25]], 0.3, 0.45, 14)
        m.pipe(PAINT, [tc + [-s * 0.55, -0.2, -6.85], np.array([s * 0.95, 3.15, -5.9]), np.array([s * 0.95, 3.15, 5.4])], 0.24, 0.4, 14)  # charge air
        for z in V16_Z:
            m.pipe(PAINT, [np.array([s * 0.95, 3.15, z]), P(s, 4.63, -0.6, z)], 0.11, None, 10)
        tw = Mesh()                                                                          # compressor wheel
        tw.cyl(STEEL, STEEL, (0, 0, -0.05), (0, 0, 1), 0.1, 0.25, 16)
        tw.frustum(SHINY, None, None, (0, 0, 0.2), (0, 0, -1), 0.2, 0.05, 0.25, 16)
        blades(tw, SHINY, 11, 0.1, 0.4, 0.05, 0.16, 40, 0.025)
        subs.append(sub("PropellerTurbo%s" % ("L" if s < 0 else "R"), tw, tc + [0, 0, -7.2]))
    # camshaft trough in the V
    m.box(DARK, (-0.5, 0.45, -5.9), (0.5, 0.6, 5.7))
    for sx in (-1, 1):
        m.box(DARK, (sx * 0.5 - 0.06, 0.45, -5.9), (sx * 0.5 + 0.06, 1.45, 5.7))
    for z in (-5.85, 5.65):
        m.box(DARK, (-0.5, 0.45, z), (0.5, 1.3, z + 0.05 + 0 * z))
    for z in [(a + c) / 2 for a, c in zip(V16_Z, V16_Z[1:])]:
        m.box(STEEL, (-0.44, 0.6, z - 0.08), (0.44, 0.95, z + 0.08))                         # cam bearings
    for z in V16_Z:
        for sx in (-1, 1):                                                                   # cam followers / pushrods
            m.box(STEEL, (sx * 0.2 - 0.05, 1.3, z - 0.05), (sx * 0.2 + 0.05, 1.42, z + 0.05))
            m.beam(STEEL, (sx * 0.2, 1.42, z), P(sx, 4.6, -0.45, z), 0.035)
    cam = Mesh()
    cam.cyl(SHINY, None, (0, 0, -5.85), (0, 0, 1), 0.1, 11.45, 16)
    order = [0, 4, 2, 6, 1, 5, 3, 7]
    for i, z in enumerate(V16_Z):
        for k, dz in enumerate((-0.2, 0.2)):
            a = 2 * math.pi * (order[i] / 8 + k * 0.25)
            dd = np.array([math.cos(a), math.sin(a), 0])
            cam.obox(STEEL, dd * 0.08 + [0, 0, z + dz], dd * 0.2, np.cross([0, 0, 1], dd) * 0.14, np.array([0, 0, 0.06]))
            cam.box(YELLOW, dd * 0.28 + [-0.025, -0.025, z + dz - 0.065], dd * 0.28 + [0.025, 0.025, z + dz - 0.055])
    subs.append(("Camshaft", cam, np.eye(3), np.array([0.0, 1.05, 0.0])))
    # front: torsional damper on the crank nose, gear case, port modules either side, control stand
    m.bevel_box(PAINT, (-1.4, -3.0, -6.6), (1.4, 0.2, -6.0), 0.08)
    dmp = Mesh()
    dmp.cyl(VDARK, VDARK, (0, 0, -0.35), (0, 0, 1), 0.95, 0.35, 36)
    dmp.cyl(STEEL, STEEL, (0, 0, -0.42), (0, 0, 1), 0.3, 0.1, 16)
    for k in range(8):
        a = 2 * math.pi * k / 8
        dmp.box(YELLOW, (0.85 * math.cos(a) - 0.04, 0.85 * math.sin(a) - 0.04, -0.37), (0.85 * math.cos(a) + 0.04, 0.85 * math.sin(a) + 0.04, -0.35))
    # v0.10: belt drive in front of the damper (crank pulley on the damper turns with it; alternator and water pump
    # pulleys are their own spinning parts) and a flyball governor on the gear case
    dmp.merge(pulley(0.42, 0.17, spokes=5), FLIP_X, (0, 0, -0.43))
    belt(m, [((0, ya, -6.6), 0.42), ((-0.82, 0.72, -6.6), 0.21), ((0.82, 0.72, -6.6), 0.24)], (0, 0, -1), 0.515, 0.035)
    for sx, rr, nm in ((-1, 0.21, "Alternator"), (1, 0.24, "WaterPump")):
        c = np.array([sx * 0.82, 0.72, -6.6])
        m.bevel_box(DARK, (sx * 0.82 - 0.24, -0.1, -6.66), (sx * 0.82 + 0.24, 0.5, -6.6), 0.03)          # bracket on the case
        if sx < 0:
            m.cyl(PAINT, PAINT, c + [0, 0, -0.06], (0, 0, -1), 0.34, 0.24, 28)                           # alternator body
            for z in (-0.13, -0.22):
                m.cyl(DARK, None, c + [0, 0, z], (0, 0, 1), 0.355, 0.035, 28)
            m.box(VDARK, c + [-0.12, 0.3, -0.26], c + [0.12, 0.42, -0.1])                                # terminal block
            m.pipe(RUBBER, [c + [0, 0.42, -0.18], c + [0, 0.52, -0.18], np.array([-0.55, 1.24, -6.25]), np.array([-0.55, 0.2, -6.25])], 0.035, 0.12, 8)
        else:
            m.cyl(SCR_D, SCR_D, c + [0, 0, -0.06], (0, 0, -1), 0.26, 0.28, 24)                          # water pump body
            m.pipe(DARK, [c + [0.22, 0, -0.2], c + [0.25, 0, -0.2], c + [0.25, -0.6, -0.2], c + [0.25, -0.6, 0.0]], 0.09, 0.15, 12)
        pw = pulley(rr, 0.15)
        if sx < 0:                                                    # alternator cooling fan behind its pulley
            blades(pw, STEEL, 9, rr * 0.4, rr * 1.35, -0.08, rr * 0.4, 30, 0.012)
        subs.append(sub("Propeller" + nm, pw.transformed(FLIP_X), c + [0, 0, -0.44], (0, 0, 1)))
    gc = np.array([0.0, 0.2, -6.3])
    m.cyl(DARK, DARK, gc, (0, 1, 0), 0.22, 0.16, 24)                                                     # governor base
    m.bolts_ring(STEEL, gc + [0, 0.16, 0], (0, 1, 0), 0.17, 6, 0.025)
    m.cyl(STEEL, STEEL, gc + [0, 0.16, 0], (0, 1, 0), 0.1, 0.1, 16)
    for a in (0.8, 0.8 + 2 * math.pi / 3, 0.8 + 4 * math.pi / 3):                                        # guard posts + ring
        q = np.array([0.4 * math.cos(a), 0, 0.4 * math.sin(a)])
        m.beam(DARK, gc + q + [0, 0.02, 0], gc + q + [0, 1.2, 0], 0.035)
    m.torus_arc(YELLOW, gc + [0, 1.2, 0], (0, 1, 0), (1, 0, 0), 0.4, 0.02, 2 * math.pi, 28, 6)
    g = governor(1.0)
    subs.append(("PropellerGovernor", g, np.column_stack([[1.0, 0, 0], [0, 0, -1.0], [0, 1.0, 0]]), gc + [0, 0.26, 0]))
    subs.append(("PropellerDamper", dmp, np.eye(3), np.array([0.0, ya, -6.6])))
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 2.85, sx * (HX - d)))
        housing(m, (x0, -HY + d, -7.42), (x1, -2.55, -5.08), 0.1, PAINT, PANEL_D, faces="yz")
        m.pipe(STEEL, [np.array([sx * 3.1, -2.55, -6.6]), np.array([sx * 3.1, -1.9, -6.6]), np.array([sx * 2.3, -1.9, -6.3])], 0.14, 0.35, 10)
        valve(m, (sx * 3.1, -2.2, -6.6), (0, 1, 0), 0.1, (sx, 0, 0))
        light(m, (sx * (HX - d) + sx * 0.004, -2.75, -5.4), (sx, 0, 0), 0.25, 0.08)
        hazard(m, (sx * (HX - d + 0.005), -2.65, -7.3), (sx * (HX - d + 0.005), -2.65, -5.2), (sx, 0, 0), 0.12)
    m.pipe(STEEL, [np.array([0, -4.2, -6.25]), np.array([0, -3.4, -6.7]), np.array([1.2, -3.2, -6.7])], 0.14, 0.35, 10)
    # walkway along +X with railing, control stand
    m.box(GRATE, (2.35, -0.5, -5.0), (3.7, -0.4, 6.9))
    m.box(DARK, (2.35, -0.62, -5.0), (3.7, -0.5, -4.88)); m.box(DARK, (2.35, -0.62, 6.78), (3.7, -0.5, 6.9))
    for z in np.arange(-4.9, 6.9, 1.5):
        m.beam(DARK, (2.35, -2.9, z), (3.6, -0.55, z), 0.1)
    m.railing(YELLOW, [(3.62, -0.4, -4.95), (3.62, -0.4, 6.85)], 1.0, 0.04)
    m.railing(YELLOW, [(2.4, -0.4, 6.85), (3.62, -0.4, 6.85)], 1.0, 0.04)
    m.bevel_box(DARK, (2.9, -0.4, -4.9), (3.55, 0.8, -4.35), 0.05)
    m.box(GLASS, (2.88, 0.2, -4.8), (2.9, 0.65, -4.45))
    terminal_dummy(m, "detector_terminal_1", (3.0, 0.4, -4.62), (-1, 0, 0))
    for i, y in enumerate((0.9, 1.1)):
        light(m, (2.89, y - 0.6, -4.62 + 0.2 * (i - 0.5)), (-1, 0, 0), 0.1, 0.05)
    # charge-air cooler over the flywheel end, two intake fans pulling air through it (they spin while running)
    housing(m, (-1.8, 1.6, 6.0), (1.8, 4.1, 7.0), 0.08, PAINT, PANEL_D, faces="xy")
    for sx in (-1, 1):
        fc = np.array([sx * 0.85, 2.85, 7.0])
        m.tube(DARK, fc, (0, 0, 1), 0.78, 0.7, 0.3, 32)
        m.cyl(VDARK, VDARK, fc + [0, 0, 0.02], (0, 0, 1), 0.7, 0.02, 32)
        grille_disc(m, fc + [0, 0, 0.29], (0, 0, 1), 0.72, 10)
        subs.append(sub("PropellerIntake%s" % ("L" if sx < 0 else "R"), fan_rotor(0.66, 7), fc + [0, 0, 0.17], (0, 0, 1)))
    for sx in (-1, 1):
        m.pipe(PAINT, [np.array([sx * 0.95, 3.15, 5.4]), np.array([sx * 0.95, 3.15, 5.9])], 0.24, None, 14)
    # starting-air bottles on the front port modules, piped to the gear case
    for sx in (-1, 1):
        bc = np.array([sx * 3.1, -2.55, -5.55])
        m.cyl(SCR, None, bc, (0, 1, 0), 0.32, 1.9, 28)
        m.dome(SCR, bc + [0, 1.9, 0], (0, 1, 0), 0.32, 0.22, 28, 5)
        hazard_ring(m, bc + [0, 0.25, 0], (0, 1, 0), 0.325, 0.16, 12)
        m.cyl(DARK, DARK, bc + [0, 2.1, 0], (0, 1, 0), 0.1, 0.16, 12)
        m.handwheel(YELLOW, bc + [0, 2.32, 0], (0, 1, 0), 0.14)
        for y in (0.6, 1.5):
            m.torus_arc(DARK, bc + [0, y, 0], (0, 1, 0), (1, 0, 0), 0.335, 0.03, 2 * math.pi, 24, 5)
        m.pipe(STEEL, [bc + [0, 2.15, 0], bc + [0, 2.15, -0.75], np.array([sx * 1.2, bc[1] + 2.15, -6.3]), np.array([sx * 1.2, 0.18, -6.3])], 0.05, 0.15, 8)
    nameplate(m, (-3.14, -3.45, -7.425), (0, 0, -1), (0, 1, 0), 0.48, 0.34, seed=31)
    nameplate(m, (0.0, 4.106, 6.5), (0, 1, 0), (0, 0, -1), 1.8, 0.55, lines=2, seed=32)
    for sx in (-1, 1):
        beacon(m, (sx * 1.55, 4.1, 6.2), (0, 1, 0), 0.13)
        warning_sign(m, (sx * 1.205, ya + 0.6, HZ - 0.47), (sx, 0, 0), (0, 1, 0), 0.26, "!")
    m.box(YELLOW, (3.68, -0.75, -5.0), (3.72, -0.4, 6.9))                                     # walkway kick plate
    light_strip(m, (3.722, -0.6, -4.6), (3.722, -0.6, 6.5), (1, 0, 0), 0.07)
    screen(m, (2.886, 0.42, -4.62), (-1, 0, 0), (0, 1, 0), 0.36, 0.3, 4, seed=7)
    jbox(m, (-2.31, -1.05, -5.55), (-1, 0, 0), (0, 1, 0), 0.4, 0.5, 0.16,
         to=[(-2.42, -2.5, -5.55), (-2.42, -2.95, -5.55), (-2.9, -2.95, -5.55)])
    for sx in (-1, 1):
        for z in (-4.0, 4.0):
            lift_lug(m, (sx * 3.0, -4.55, z), (sx, 0, 0), (0, 0, 1), 0.22)
    # back: flywheel, output bulkhead with the shaft port
    housing(m, (-1.2, ya - 1.2, HZ - 0.62), (1.2, ya + 1.2, HZ - d), 0.08, DARK, PANEL_D, faces="xy")
    m.bevel_box(DARK, (-1.0, -HY + d, HZ - 0.7), (1.0, ya - 1.15, HZ - 0.4), 0.06)
    m.torus_arc(YELLOW, (0, ya, 6.15), (0, 0, 1), (1, 0, 0), 2.42, 0.05, math.pi, 32, 6)    # flywheel guard rail
    fw = Mesh()
    fw.cyl(VDARK, VDARK, (0, 0, 0), (0, 0, 1), 2.25, 0.5, 48)
    fw.cyl(DARK, None, (0, 0, 0.05), (0, 0, 1), 2.28, 0.4, 48)
    fw.cyl(SHINY, SHINY, (0, 0, 0.5), (0, 0, 1), 0.35, HZ - 0.62 - 5.85 - 0.5, 20)
    fw.cyl(STEEL, STEEL, (0, 0, -0.05), (0, 0, 1), 0.7, 0.6, 24)
    for k in range(24):
        a = 2 * math.pi * k / 24
        fw.box(YELLOW, (2.29 * math.cos(a) - 0.04, 2.29 * math.sin(a) - 0.04, 0.1), (2.29 * math.cos(a) + 0.04, 2.29 * math.sin(a) + 0.04, 0.4))
    for k in range(6):
        a = 2 * math.pi * k / 6
        fw.cyl(SOOT, SOOT, (1.4 * math.cos(a), 1.4 * math.sin(a), -0.01), (0, 0, 1), 0.32, 0.52, 16)
    subs.append(("PropellerFlywheel", fw, np.eye(3), np.array([0.0, ya, 5.85])))
    # ports: bottom + both sides at the front, shaft port at the back
    port(m, "L", (0, -HY, -6.25), (0, -1, 0))
    port(m, "L", (-HX, -3.75, -6.25), (-1, 0, 0))
    port(m, "L", (HX, -3.75, -6.25), (1, 0, 0))
    port(m, "L", (0, ya, HZ), (0, 0, 1))
    # moving parts: 16 crossheads with piston rods and connecting rods, sliding along their bank
    for s in (-1, 1):
        b, p = bank(s)
        R = np.column_stack([np.cross(b, Z), b, Z])
        for i, z in enumerate(V16_Z):
            pt = Mesh()
            pt.bevel_box(SCR, (-0.3, -0.15, -0.19), (0.3, 0.15, 0.19), 0.04)                 # crosshead
            pt.box(STEEL, (-0.22, -0.13, -0.205), (0.22, 0.13, -0.19)); pt.box(STEEL, (-0.22, -0.13, 0.19), (0.22, 0.13, 0.205))
            pt.cyl(SHINY, SHINY, (-0.36, 0, 0), (1, 0, 0), 0.08, 0.72, 12)                    # crosshead pin
            pt.cyl(CHROME, None, (0, 0.15, 0), (0, 1, 0), 0.1, 1.2, 16)                      # piston rod
            for sz in (-1, 1):
                pt.beam(PAINT, (0, -0.1, sz * 0.1), (0, -1.2, sz * 0.1), 0.14, 0.06, (0, 0, 1))   # connecting rod
            subs.append(("Piston%s%d" % ("L" if s < 0 else "R", i), pt, R, P(s, 2.8, 0, z)))
    return m, subs


MODELS["GWMarineEngineLarge"] = lambda: _gen(v16_engine, False)
MODELS["GWMarineEngineSmall"] = lambda: _gen(v16_engine, True)


# ------------------------------------------------------------------------------------------- refining

def tower4():
    """Fractionating column on a fired feed heater, flue stack, overhead condenser, draw-off downcomers,
    platforms, and a service wall on +Z with the eight upgrade sockets (the Catalytic Cracker plugs in there)."""
    m = Mesh()
    src = r"Models\Cubes\large\Refinery.mwm"
    HX, HY, HZ = 2.5, 5.0, 2.5
    d = PORT_DEPTH["L"]
    # fired feed heater (front, lower cell), carries the four ports
    housing(m, (-HX + d, -HY + d, -HZ + 0.03), (HX - d, -2.55, -0.1), 0.12, PAINT, PANEL, faces="z")
    m.bevel_box(SCR_D, (-HX + d + 0.1, -2.55, -HZ + 0.15), (HX - d - 0.1, -2.35, -0.2), 0.06)        # heater roof
    for x in (-1.45, -0.5, 0.5, 1.45):                                                             # burner ports
        c = np.array([x, -4.15, -HZ + 0.11])
        m.cyl(VDARK, VDARK, c + [0, 0, -0.02], (0, 0, -1), 0.24, 0.05, 16)
        m.cyl(EMIS, EMIS, c + [0, 0, -0.07], (0, 0, -1), 0.15, 0.01, 16)
        m.bolts_ring(STEEL, c + [0, 0, -0.07], (0, 0, -1), 0.2, 6, 0.025)
        m.pipe(STEEL, [c + [0.25, -0.45, -0.1], c + [0.25, -0.1, -0.1], c + [0.0, -0.1, -0.1]], 0.04, 0.08, 8)
    m.cyl(STEEL, STEEL, (-1.9, -4.62, -HZ + 0.1), (1, 0, 0), 0.07, 3.8, 10)                         # fuel header
    louvre(m, (0, -3.15, -HZ + 0.02), (0, 0, -1), (0, 1, 0), 3.6, 0.55, 6, 0.05)
    hazard(m, (-2.0, -2.75, -HZ + 0.025), (2.0, -2.75, -HZ + 0.025), (0, 0, -1), 0.14)
    # flue stack
    sc = np.array([-1.75, 0, -1.6])
    m.cyl(SCR_D, None, sc + [0, -2.35, 0], (0, 1, 0), 0.42, 0.6, 20)
    m.frustum(DARK, None, None, sc + [0, -1.75, 0], (0, 1, 0), 0.42, 0.3, 0.6, 20)
    m.cyl(SOOT, None, sc + [0, -1.15, 0], (0, 1, 0), 0.3, 5.95, 20)
    for y in (0.0, 2.2, 4.0):
        m.cyl(DARK, None, sc + [0, y, 0], (0, 1, 0), 0.34, 0.12, 20)
    m.cyl(VDARK, VDARK, sc + [0, 4.8, 0], (0, 1, 0), 0.36, 0.12, 20)
    # column on a skirt (back half)
    cc = np.array([0.35, 0, 0.45])
    R = 1.3
    m.cyl(DARK, None, cc + [0, -HY, 0], (0, 1, 0), R * 0.95, 2.45, 32)
    m.box(VDARK, cc + [-0.4, -HY + 0.1, -R * 0.96], cc + [0.4, -HY + 1.3, -R * 0.9])                 # skirt access opening
    m.cyl(PAINT, None, cc + [0, -2.55, 0], (0, 1, 0), R, 6.85, 40)
    m.dome(PAINT, cc + [0, 4.3, 0], (0, 1, 0), R, 0.55, 40, 6)
    for y in np.arange(-2.4, 4.3, 1.1):                                                             # tray-level stiffener rings
        m.cyl(SCR_D, None, cc + [0, y, 0], (0, 1, 0), R + 0.06, 0.1, 40)
    for y in (-1.6, 2.0):                                                                           # manways
        p = cc + [0, y, -R]
        m.cyl(DARK, DARK, p, (0, 0, -1), 0.36, 0.22, 20)
        m.bolts_ring(STEEL, p + [0, 0, -0.22], (0, 0, -1), 0.3, 10, 0.035)
        m.handwheel(YELLOW, p + [0, 0, -0.3], (0, 0, -1), 0.12)
    for k in range(16):                                                                    # cladding seams
        a = 2 * math.pi * (k + 0.5) / 16
        d = np.array([math.cos(a), 0, math.sin(a)]); tg = np.array([-math.sin(a), 0, math.cos(a)])
        m.obox(VDARK, cc + d * (R + 0.003) + [0, 0.85, 0], d * 0.005, tg * 0.014, np.array([0, 3.35, 0]))
    nameplate(m, cc + [0, -0.72, -R - 0.012], (0, 0, -1), (0, 1, 0), 0.9, 0.3, seed=51)
    for y in (-0.2, 2.9):                                                                    # level / temperature transmitters
        jb = cc + [-math.sqrt(R * R - 0.35 ** 2) - 0.01, y, -0.35]
        jbox(m, jb, (-1, 0, 0), (0, 1, 0), 0.26, 0.32, 0.13, to=[jb + [-0.08, -0.3, 0], jb + [-0.08, -2.35 - y + 0.05 + 0.3 - 0.3, 0]] if y < 0 else
             [jb + [-0.08, -0.3, 0], jb + [-0.08, -0.9, 0]])
    for sx in (-1, 1):                                                                       # flame signs on the heater roof edge
        warning_sign(m, (sx * 1.65, -2.45, -HZ + 0.148), (0, 0, -1), (0, 1, 0), 0.22, "flame")
    light_strip(m, (-1.0, -2.45, -HZ + 0.148), (1.0, -2.45, -HZ + 0.148), (0, 0, -1), 0.08)
    # draw-offs on +X dropping to the heater roof, each with a valve
    for k, y in enumerate((3.4, 2.0, 0.6, -0.8)):
        x = 1.95 - 0.12 * k
        z = -0.15 + 0.0 * k
        m.pipe(STEEL, [cc + [R - 0.05, y, -0.3 + 0.18 * k] - [0.35, 0, 0.45] + [0.35, 0, 0.45], np.array([x, y, -0.3 + 0.18 * k]), np.array([x, -2.35, -0.3 + 0.18 * k])], 0.07, 0.2, 10)
        valve(m, (x, y - 0.6, -0.3 + 0.18 * k), (0, 1, 0), 0.07, (1, 0, 0))
    # overhead vapour line to a finned condenser on -X, reflux back into the column
    top = cc + [0, 4.85, 0]
    m.pipe(STEEL, [cc + [0, 4.6, 0], top, np.array([-1.75, 4.85, 0.45]), np.array([-1.75, 3.2, 0.45])], 0.16, 0.4, 12)
    cd = np.array([-1.75, 2.55, 0.45])
    m.cyl(SCR, SCR, cd + [0, 0, -1.25], (0, 0, 1), 0.45, 2.5, 24)
    m.fins(DARK, cd + [0, 0, -1.1], (0, 0, 1), 0.45, 2.2, 14, 0.08, 0.03) if hasattr(m, "fins") else None
    for z in (-1.25, 1.25):
        m.cyl(DARK, DARK, cd + [0, 0, z - 0.06], (0, 0, 1), 0.52, 0.12, 24)
    m.pipe(STEEL, [cd + [0.0, -0.45, 1.0], cd + [0.0, -0.9, 1.0], cc + [-R + 0.05, 1.65, 0.55]], 0.06, 0.15, 8)
    m.beam(DARK, cd + [0, -0.4, -0.9], cd + [0.9, -1.2, -0.9], 0.1)
    m.beam(DARK, cd + [0, -0.4, 0.9], cd + [0.9, -1.2, 0.9], 0.1)
    # platforms (open toward +Z where the service wall is) + caged ladder
    for y in (0.9, 3.75):
        m.round_platform(GRATE, YELLOW, cc + [0, y, 0], R + 0.05, R + 0.7, math.pi * 0.62, math.pi * 2.38, 28, 0.85)
    m.ladder(YELLOW, cc + [0, -2.35, -R - 0.45] + [-0.9, 0, 0], 6.1, 0.45, (0, 0, -1), 0.3, 0.03, 0.4)
    # +Z service wall with the upgrade sockets
    for sx in (-1, 1):
        i_beam(m, (sx * 2.3, -HY + 0.05, 2.25), (sx * 2.3, HY - 0.1, 2.25), 0.3, DARK, (0, 0, 1))
    for y in (-3.75, -1.25, 1.25, 3.75):
        i_beam(m, (-2.3, y + 0.62, 2.25), (2.3, y + 0.62, 2.25), 0.22, DARK, (0, 1, 0))
        for sx in (-1, 1):
            c = np.array([sx * 1.25, y, 2.5])
            m.bevel_box(PAINT, c + [-0.55, -0.55, -0.42], c + [0.55, 0.55, -0.04], 0.06)
            m.box(YELLOW, c + [-0.5, -0.5, -0.04], c + [0.5, 0.5, -0.02])
            m.box(VDARK, c + [-0.36, -0.36, -0.03], c + [0.36, 0.36, -0.005])
            light(m, c + [0.38, 0.42, -0.02], (0, 0, 1), 0.1, 0.04)
            m.pipe(STEEL, [c + [0, -0.3, -0.42], c + [0, -0.3, -0.62], cc + [sx * 0.55, y - 0.3, R * 0.85] + [0, 0, 0]], 0.07, 0.15, 8)
    # control panel at the heater
    housing(m, (0.7, -2.35, -1.55), (1.6, -1.2, -1.05), 0.05, PAINT, PANEL_D)
    for i, x in enumerate((0.85, 1.05, 1.25)):
        light(m, (x, -1.45, -1.555), (0, 0, -1), 0.12, 0.05)
    gauge(m, (1.4, -1.8, -1.56), (0, 0, -1), 0.1)
    port(m, "L", (-1.25, -HY, -1.25), (0, -1, 0)); port(m, "L", (1.25, -HY, -1.25), (0, -1, 0))
    port(m, "L", (-HX, -3.75, -1.25), (-1, 0, 0)); port(m, "L", (HX, -3.75, -1.25), (1, 0, 0))
    m.nosrcports = True
    return m, src


def field_still4():
    """Pot still on a brick firebox: polished pot + column, swan-neck to a worm-tub condenser and a receiver."""
    m = Mesh()
    src = r"Models\Cubes\large\BasicRefinery.mwm"
    HX, HY, HZ = 1.25, 2.5, 1.25
    d = PORT_DEPTH["L"]
    housing(m, (-HX + 0.04, -HY + d, -HZ + 0.04), (HX - 0.04, -0.15, HZ - d), 0.1, SCR_D, PANEL_D)
    for y in np.arange(-HY + d + 0.25, -0.2, 0.32):                                                 # brick courses on the front
        m.box(VDARK, (-HX + 0.06, y, -HZ + 0.02), (HX - 0.06, y + 0.025, -HZ + 0.04))
    m.bevel_box(VDARK, (-0.55, -1.75, -HZ + 0.01), (0.55, -0.7, -HZ + 0.1), 0.03)                  # fire door
    m.box(EMIS, (-0.4, -1.55, -HZ + 0.0), (0.4, -1.35, -HZ + 0.01))
    m.handwheel(YELLOW, (0, -0.95, -HZ - 0.01), (0, 0, -1), 0.13)
    hazard(m, (-1.1, -0.4, -HZ + 0.03), (1.1, -0.4, -HZ + 0.03), (0, 0, -1), 0.1)
    # pot + column
    pc = np.array([-0.3, 0, 0.15])
    m.cyl(DARK, DARK, pc + [0, -0.15, 0], (0, 1, 0), 0.82, 0.12, 32)
    m.cyl(SHINY, None, pc + [0, -0.03, 0], (0, 1, 0), 0.78, 0.75, 32)
    m.dome(SHINY, pc + [0, 0.72, 0], (0, 1, 0), 0.78, 0.5, 32, 6)
    m.cyl(DARK, None, pc + [0, 0.4, 0], (0, 1, 0), 0.8, 0.06, 32)
    m.cyl(GLASS, GLASS, pc + [0, 0.35, -0.75], (0, 0, -1), 0.14, 0.05, 16)                         # sight glass
    m.bolts_ring(STEEL, pc + [0, 0.35, -0.8], (0, 0, -1), 0.17, 6, 0.02)
    m.cyl(SHINY, None, pc + [0, 1.15, 0], (0, 1, 0), 0.26, 1.0, 20)
    for y in (1.3, 1.6, 1.9):
        m.cyl(DARK, None, pc + [0, y, 0], (0, 1, 0), 0.31, 0.06, 20)
    m.dome(SHINY, pc + [0, 2.15, 0], (0, 1, 0), 0.26, 0.15, 20, 4)
    gauge(m, pc + [0, 1.75, -0.27], (0, 0, -1), 0.09)
    # swan neck to the worm tub
    tc = np.array([0.72, 0, -0.45])
    m.pipe(SHINY, [pc + [0, 2.25, 0], pc + [0, 2.35, 0], tc + [0, 2.35, 0], tc + [0, 1.35, 0]], 0.08, 0.22, 10)
    m.cyl(PAINT, DARK, tc + [0, -0.15, 0], (0, 1, 0), 0.45, 1.4, 24)
    m.cyl(VDARK, VDARK, tc + [0, 1.24, 0], (0, 1, 0), 0.41, 0.02, 24)
    for y in np.linspace(0.0, 1.1, 6):
        m.cyl(DARK, None, tc + [0, y, 0], (0, 1, 0), 0.47, 0.04, 24)
    m.pipe(STEEL, [tc + [0.0, 0.2, -0.45], tc + [0.0, 0.2, -0.7], tc + [-0.55, 0.2, -0.7], tc + [-0.55, -0.15, -0.7]], 0.05, 0.12, 8)
    # receiver drum with level glass
    rc = np.array([0.7, 0, 0.6])
    m.cyl(SCR, SCR, rc + [0, -0.15, 0], (0, 1, 0), 0.35, 0.9, 20)
    m.dome(SCR, rc + [0, 0.75, 0], (0, 1, 0), 0.35, 0.15, 20, 4)
    m.cyl(GLASS, GLASS, rc + [0.36, 0.0, 0], (0, 1, 0), 0.04, 0.6, 8)
    m.pipe(STEEL, [tc + [0.3, 0.0, 0.25], rc + [-0.1, 0.0, -0.3]], 0.05, None, 8)
    # chimney
    m.cyl(SOOT, None, (-0.95, -0.15, -0.95), (0, 1, 0), 0.16, 2.4, 14)       # v0.14: lower, so the rain cap stays in the block
    m.cyl(VDARK, VDARK, (-0.95, 2.15, -0.95), (0, 1, 0), 0.2, 0.08, 14)
    light(m, (HX - 0.035, -0.5, -0.5), (1, 0, 0), 0.18, 0.06)
    # fire door hinges + latch, flame sign, maker's plate, flanged joints, worm-tub water feed, receiver drain, rain cap
    for y in (-1.6, -0.85):
        m.cyl(DARK, DARK, (-0.6, y - 0.06, -HZ - 0.0), (0, 1, 0), 0.04, 0.12, 8)
    m.beam(STEEL, (0.48, -1.35, -HZ - 0.04), (0.48, -1.1, -HZ - 0.04), 0.03)
    for y in (-1.35, -1.1):
        m.beam(STEEL, (0.48, y, -HZ + 0.01), (0.48, y, -HZ - 0.05), 0.025)
    warning_sign(m, (0.85, -2.0, -HZ + 0.03), (0, 0, -1), (0, 1, 0), 0.26, "flame")
    nameplate(m, (-0.78, -2.05, -HZ + 0.03), (0, 0, -1), (0, 1, 0), 0.5, 0.2, lines=2, seed=52)
    flange(m, tc + [0, 1.75, 0], (0, 1, 0), 0.08)
    flange(m, pc + [0, 2.22, 0], (0, 1, 0), 0.08)
    # worm-tub water feed on the tub's back, inside the block (v0.14: it stuck 13 cm out of the side)
    m.pipe(STEEL, [tc + [0.0, 1.1, 0.45], tc + [0.0, 1.1, 0.6], tc + [0.0, 2.0, 0.6]], 0.04, 0.1, 8)
    valve(m, tc + [0.0, 1.55, 0.6], (0, 1, 0), 0.05, (1, 0, 0))
    m.pipe(STEEL, [rc + [0, -0.05, -0.36], rc + [0, -0.05, -0.55], rc + [0, -0.25, -0.55]], 0.035, 0.08, 8)
    valve(m, rc + [0, -0.05, -0.47], (0, 0, -1), 0.04, (0, 1, 0))
    m.frustum(VDARK, VDARK, None, (-0.95, 2.31, -0.95), (0, 1, 0), 0.3, 0.05, 0.16, 14)
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.4
        m.beam(DARK, (-0.95 + 0.18 * math.cos(a), 2.21, -0.95 + 0.18 * math.sin(a)), (-0.95 + 0.18 * math.cos(a), 2.33, -0.95 + 0.18 * math.sin(a)), 0.02)
    port(m, "L", (0, -HY, 0), (0, -1, 0)); port(m, "L", (0, -1.25, HZ), (0, 0, 1))
    m.nosrcports = True
    return m, src


MODELS["GWOilDistillationTower"] = tower4
MODELS["GWOilFieldStill"] = field_still4


# ------------------------------------------------------------------------------------------- pumps

def pump_station(m, hx, hy, hz, kind):
    """Fuel dispenser + transfer pump in a frame with a canopy. Ports top and bottom (centre)."""
    s = hx / 1.25
    d = PORT_DEPTH[kind]
    yb, yt = -hy + d, hy - d
    housing(m, (-hx + 0.03 * s, yb, -hz + 0.03 * s), (hx - 0.03 * s, yb + 0.4 * s, hz - 0.03 * s), 0.06 * s, DARK, PANEL_D, faces="xz")
    housing(m, (-hx + 0.03 * s, yt - 0.45 * s, -hz + 0.03 * s), (hx - 0.03 * s, yt, hz - 0.03 * s), 0.08 * s, PAINT, PANEL, faces="xz")
    m.box(EMIS, (-hx * 0.8, yt - 0.3 * s, -hz - 0.0), (hx * 0.8, yt - 0.18 * s, -hz + 0.03 * s))            # canopy light bar
    hazard(m, (-hx * 0.95, yb + 0.2 * s, -hz + 0.02 * s), (hx * 0.95, yb + 0.2 * s, -hz + 0.02 * s), (0, 0, -1), 0.12 * s)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.beam(DARK, (sx * (hx - 0.12 * s), yb + 0.4 * s, sz * (hz - 0.12 * s)), (sx * (hx - 0.12 * s), yt - 0.45 * s, sz * (hz - 0.12 * s)), 0.14 * s)
    y0, y1 = yb + 0.4 * s, yt - 0.45 * s
    # dispenser cabinet (front)
    housing(m, (-0.8 * s, y0, -0.95 * s), (0.8 * s, y0 + (y1 - y0) * 0.78, -0.15 * s), 0.07 * s, PAINT, PANEL)
    yc = y0 + (y1 - y0) * 0.6
    m.bevel_box(VDARK, (-0.6 * s, yc - 0.25 * s, -0.97 * s), (0.6 * s, yc + 0.3 * s, -0.9 * s), 0.03 * s)
    m.box(GLASS, (-0.52 * s, yc - 0.17 * s, -0.975 * s), (0.52 * s, yc + 0.22 * s, -0.965 * s))
    for i, x in enumerate((-0.35, 0.0, 0.35)):
        m.box(EMIS, ((x - 0.13) * s, yc + 0.05 * s, -0.98 * s), ((x + 0.13) * s, yc + 0.14 * s, -0.975 * s))
    m.box(YELLOW, (-0.8 * s, yc - 0.55 * s, -0.96 * s), (0.8 * s, yc - 0.45 * s, -0.95 * s))
    # nozzle holster + hose (+X side)
    hp = np.array([0.81 * s, yc - 0.7 * s, -0.55 * s])
    m.bevel_box(DARK, hp + [0, -0.12 * s, -0.12 * s], hp + [0.12 * s, 0.12 * s, 0.12 * s], 0.02 * s)
    m.beam(VDARK, hp + [0.12 * s, 0.05 * s, 0], hp + [0.2 * s, -0.25 * s, 0], 0.07 * s)
    m.box(YELLOW, hp + [0.08 * s, 0.03 * s, -0.04 * s], hp + [0.18 * s, 0.14 * s, 0.04 * s])
    m.pipe(RUBBER, [hp + [0.05 * s, 0.3 * s, -0.3 * s], hp + [0.3 * s, 0.3 * s, -0.3 * s], hp + [0.3 * s, -0.9 * s, -0.3 * s],
                    hp + [0.3 * s, -0.9 * s, 0.1 * s], hp + [0.2 * s, -0.25 * s, 0.05 * s]], 0.05 * s, 0.15 * s, 8)
    # transfer pump set (back): vertical motor with fins over a volute, and a filter pot
    pc = np.array([-0.35 * s, y0, 0.55 * s])
    m.cyl(SCR, SCR, pc, (0, 1, 0), 0.38 * s, 0.35 * s, 24)                                                # volute
    m.cyl(DARK, DARK, pc + [0, 0.35 * s, 0], (0, 1, 0), 0.22 * s, 0.25 * s, 16)
    m.cyl(PAINT, PAINT, pc + [0, 0.6 * s, 0], (0, 1, 0), 0.33 * s, 0.85 * s, 24)                           # motor
    m.fins(DARK, pc + [0, 0.65 * s, 0], (0, 1, 0), 0.33 * s, 0.75 * s, 12, 0.05 * s, 0.02 * s)
    m.cyl(VDARK, VDARK, pc + [0, 1.45 * s, 0], (0, 1, 0), 0.2 * s, 0.12 * s, 16)
    fc = np.array([0.5 * s, y0, 0.55 * s])
    m.cyl(SHINY, SHINY, fc, (0, 1, 0), 0.25 * s, 0.9 * s, 20)
    m.dome(SHINY, fc + [0, 0.9 * s, 0], (0, 1, 0), 0.25 * s, 0.12 * s, 20, 4)
    m.cyl(GLASS, GLASS, fc + [0, 0.45 * s, -0.25 * s], (0, 0, -1), 0.07 * s, 0.03 * s, 10)
    m.pipe(STEEL, [pc + [0.38 * s, 0.17 * s, 0], fc + [-0.25 * s, 0.17 * s, 0]], 0.07 * s, None, 10)
    m.pipe(STEEL, [fc + [0, 1.0 * s, 0], fc + [0, 1.35 * s, 0], fc + [0, 1.35 * s, -0.6 * s], fc + [-0.5 * s, 1.35 * s, -0.6 * s], fc + [-0.5 * s, y1 - y0, -0.6 * s]], 0.07 * s, 0.18 * s, 10)
    valve(m, fc + [0, 1.35 * s, -0.3 * s], (0, 0, 1), 0.07 * s, (1, 0, 0))
    gauge(m, fc + [0.26 * s, 0.6 * s, 0], (1, 0, 0), 0.08 * s)
    light(m, (hx - 0.12 * s, y1 - 0.25 * s, hz - 0.03 * s), (0, 0, 1), 0.14 * s, 0.05 * s)
    for sx in (-1, 1):                                                                     # crash bollards + post lights
        bp = np.array([sx * 0.98 * s, y0, -1.0 * s])
        m.ccyl(YELLOW, YELLOW, bp, (0, 1, 0), 0.07 * s, 0.85 * s, 0.015 * s, 16)
        for y in (0.3, 0.6):
            m.cyl(VDARK, None, bp + [0, y * s, 0], (0, 1, 0), 0.072 * s, 0.07 * s, 16)
        light_strip(m, (sx * (hx - 0.12 * s), y0 + 1.0 * s, -hz + 0.12 * s - 0.074 * s), (sx * (hx - 0.12 * s), y1 - 0.3 * s, -hz + 0.12 * s - 0.074 * s),
                    (0, 0, -1), 0.06 * s)
    warning_sign(m, (-0.8 * s - 0.006, yc - 0.1 * s, -0.55 * s), (-1, 0, 0), (0, 1, 0), 0.3 * s, "flame")
    nameplate(m, (0.0, yc - 0.85 * s, -0.955 * s), (0, 0, -1), (0, 1, 0), 0.7 * s, 0.22 * s, seed=61)


def diesel_pump_l4():
    m = Mesh()
    pump_station(m, 1.25, 2.5, 1.25, "L")
    port(m, "L", (0, -2.5, 0), (0, -1, 0)); port(m, "L", (0, 2.5, 0), (0, 1, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\large\OxygenGenerator.mwm"


def diesel_pump_s4():
    """Small grid (3x3x2): compact dispenser on a skid. Ports bottom and back."""
    m = Mesh()
    hx, hy, hz = 0.75, 0.75, 0.5
    d = PORT_DEPTH["S"]
    housing(m, (-0.72, -hy + d, -0.47), (0.72, -0.6, 0.5 - d), 0.03, DARK, PANEL_D, faces="xz")
    housing(m, (-0.55, -0.6, -0.42), (0.35, 0.6, 0.0), 0.04, PAINT, PANEL)
    m.bevel_box(VDARK, (-0.45, 0.12, -0.44), (0.25, 0.45, -0.4), 0.015)
    m.box(GLASS, (-0.4, 0.17, -0.445), (0.2, 0.4, -0.44))
    for x in (-0.28, -0.1, 0.08):
        m.box(EMIS, (x - 0.06, 0.3, -0.45), (x + 0.06, 0.35, -0.445))
    m.box(YELLOW, (-0.55, -0.05, -0.43), (0.35, 0.0, -0.42))
    hp = np.array([0.36, -0.1, -0.25])
    m.bevel_box(DARK, hp + [0, -0.06, -0.06], hp + [0.07, 0.06, 0.06], 0.01)
    m.beam(VDARK, hp + [0.07, 0.02, 0], hp + [0.12, -0.14, 0], 0.04)
    m.pipe(RUBBER, [hp + [0.0, 0.25, 0.1], hp + [0.2, 0.25, 0.1], hp + [0.2, -0.4, 0.1], hp + [0.12, -0.14, 0.0]], 0.025, 0.07, 8)
    pc = np.array([-0.2, -0.6, 0.25])                                                       # pump + motor (horizontal along X)
    m.cyl(SCR, SCR, pc + [0, 0.18, 0], (1, 0, 0), 0.17, 0.12, 20)
    m.cyl(PAINT, PAINT, pc + [0.12, 0.18, 0], (1, 0, 0), 0.15, 0.4, 20)
    m.fins(DARK, pc + [0.14, 0.18, 0], (1, 0, 0), 0.15, 0.36, 10, 0.025, 0.01)
    m.cyl(SHINY, SHINY, (0.55, -0.6, 0.22), (0, 1, 0), 0.12, 0.5, 16)
    m.dome(SHINY, (0.55, -0.1, 0.22), (0, 1, 0), 0.12, 0.06, 16, 3)
    m.pipe(STEEL, [pc + [0.52, 0.18, 0], np.array([0.43, -0.42, 0.25])], 0.035, None, 8)
    gauge(m, (0.55, -0.3, 0.1), (0, 0, -1), 0.05)
    light(m, (0.36, 0.45, -0.25), (1, 0, 0), 0.08, 0.03)
    light_strip(m, (-0.5, 0.606, -0.3), (0.3, 0.606, -0.3), (0, 1, 0), 0.03)
    warning_sign(m, (-0.556, 0.1, -0.21), (-1, 0, 0), (0, 1, 0), 0.14, "flame")
    for sx in (-1, 1):
        m.ccyl(YELLOW, YELLOW, (sx * 0.65, -0.6, -0.4), (0, 1, 0), 0.035, 0.35, 0.008, 12)
    port(m, "S", (0, -hy, 0.25), (0, -1, 0)); port(m, "S", (0, 0, hz), (0, 0, 1))
    m.nosrcports = True
    return m, r"Models\Cubes\small\OxygenGenerator.mwm"


MODELS["GWDieselPumpLarge"] = diesel_pump_l4
MODELS["GWDieselPumpSmall"] = diesel_pump_s4


# ------------------------------------------------------------------------------------------- tanks

def storage_tank(dep_bottom, side_y, mh=1.12):
    """Vertical storage tank (7.5 m cube design): ring footing, stiffener rings, cone roof with railing,
    level gauge, caged ladder, and two side valve manifolds (ports on +-X at side_y)."""
    m = Mesh()
    H = 3.75
    yb = -H + dep_bottom
    m.bevel_box(DARK, (-3.4, yb, -3.4), (3.4, yb + 0.3, 3.4), 0.1)
    R = 3.05
    body = 5.4 - max(0.0, dep_bottom - 0.33) - 0.1
    m.cyl(PAINT, None, (0, yb + 0.3, 0), (0, 1, 0), R, body, 48)
    yt = yb + 0.3 + body
    m.frustum(SCR_D, None, None, (0, yt, 0), (0, 1, 0), R + 0.05, 0.6, 0.9, 48)
    m.cyl(DARK, DARK, (0, yt + 0.9, 0), (0, 1, 0), 0.6, 0.12, 24)
    m.cyl(STEEL, STEEL, (0.9, yt + 0.6, 0.9), (0, 1, 0), 0.2, 0.55, 12)                                      # breather vent
    m.frustum(DARK, DARK, None, (0.9, yt + 1.15, 0.9), (0, 1, 0), 0.32, 0.1, 0.2, 12)
    for y in (yb + 0.3, yb + 2.0, yb + 3.7, yt - 0.12):
        m.cyl(SCR_D, None, (0, y, 0), (0, 1, 0), R + 0.06, 0.14, 48)
    m.cyl(YELLOW, None, (0, yb + 1.0, 0), (0, 1, 0), R + 0.01, 0.35, 48)
    pts = [np.array([math.cos(a) * (R - 0.05), yt + 0.05, math.sin(a) * (R - 0.05)]) for a in np.linspace(math.pi * 0.6, math.pi * 1.4, 7)]
    m.railing(YELLOW, pts, 0.9, 0.035)
    m.ladder(YELLOW, (-R - 0.2, yb + 0.3, 0.0), yt - yb - 0.2, 0.45, (-1, 0, 0), 0.3, 0.03)
    # level gauge (float board) on -Z
    gz = -R - 0.12
    m.cyl(STEEL, None, (0.9, yb + 0.6, gz), (0, 1, 0), 0.05, 4.8, 8)
    m.bevel_box(DARK, (0.6, yb + 0.6, gz - 0.06), (0.75, yb + 5.4, gz + 0.06), 0.02)
    m.box(YELLOW, (0.55, yb + 3.4, gz - 0.09), (0.8, yb + 3.55, gz + 0.09))
    m.bevel_box(VDARK, (-1.4, yb + 2.4, -R - 0.08), (-0.2, yb + 3.0, -R + 0.2), 0.03)                       # name plate
    m.box(YELLOW, (-1.32, yb + 2.48, -R - 0.09), (-0.28, yb + 2.56, -R - 0.08))
    # shell plate seams (staggered per course), roof seams, anchor chairs round the base
    courses = [yb + 0.3, yb + 2.0, yb + 3.7, yt - 0.12]
    for ci, (ya_, yb2) in enumerate(zip(courses, courses[1:])):
        for k in range(6):
            a = 2 * math.pi * (k + 0.5 * (ci % 2)) / 6 + 0.26
            d = np.array([math.cos(a), 0, math.sin(a)]); tg = np.array([-math.sin(a), 0, math.cos(a)])
            m.obox(VDARK, d * (R + 0.003) + [0, (ya_ + yb2) / 2 + 0.07, 0], d * 0.005, tg * 0.014, np.array([0, (yb2 - ya_) / 2 - 0.1, 0]))
    for k in range(12):
        a = 2 * math.pi * k / 12 + 0.13
        d = np.array([math.cos(a), 0, math.sin(a)])
        p0 = d * (R + 0.02) + [0, yt + 0.01, 0]
        p1 = d * 0.66 + [0, yt + 0.9 - 0.9 * (0.66 - 0.6) / (R + 0.05 - 0.6) + 0.01, 0]
        m.beam(VDARK, p0, p1, 0.03, 0.012, np.array([0, 1.0, 0]) - d * 0.35)
    for k in range(8):
        a = 2 * math.pi * (k + 0.5) / 8
        d = np.array([math.cos(a), 0, math.sin(a)]); tg = np.array([-math.sin(a), 0, math.cos(a)])
        base = d * R + [0, yb + 0.3, 0]
        for sg in (-1, 1):
            gusset(m, DARK, base + tg * sg * 0.12, base + tg * sg * 0.12 + d * 0.28, base + tg * sg * 0.12 + [0, 0.42, 0], 0.035)
        m.obox(DARK, base + d * 0.14 + [0, 0.43, 0], d * 0.15, tg * 0.16, np.array([0, 0.02, 0]))
        m.cyl(STEEL, STEEL, base + d * 0.16 + [0, 0.45, 0], (0, 1, 0), 0.04, 0.05, 6, smooth=False)
    # shell manway (+Z), roof hatch, foam chambers, flame sign, beacon
    mw = np.array([0, -0.5 + (yb - (-3.42)), R - 0.05])
    m.cyl(DARK, None, mw, (0, 0, 1), 0.36, 0.3, 28)
    m.ccyl(SCR_D, SCR_D, mw + [0, 0, 0.3], (0, 0, 1), 0.46, 0.1, 0.02, 28)
    m.bolts_ring(STEEL, mw + [0, 0, 0.4], (0, 0, 1), 0.4, 12, 0.035)
    grab_rail(m, mw + [-0.18, 0.18, 0.4], mw + [0.18, 0.18, 0.4], (0, 0, 1), 0.02, 0.07, STEEL)
    m.beam(DARK, mw + [0.46, 0, 0.35], mw + [0.62, 0, 0.0], 0.06)                                           # davit hinge
    rh = np.array([1.3, 0, -1.3])
    ry = yt + 0.9 * (R + 0.05 - math.hypot(rh[0], rh[2])) / (R + 0.05 - 0.6)
    m.cyl(DARK, None, rh + [0, ry - 0.25, 0], (0, 1, 0), 0.3, 0.42, 20)
    m.ccyl(SCR_D, SCR_D, rh + [0, ry + 0.17, 0], (0, 1, 0), 0.36, 0.08, 0.02, 20)
    m.beam(STEEL, rh + [-0.12, ry + 0.3, 0], rh + [0.12, ry + 0.3, 0], 0.03)
    for a in (math.radians(20), math.radians(160)):
        d = np.array([math.cos(a), 0, math.sin(a)])
        fc_ = d * (R + 0.18) + [0, yt - 0.35, 0]
        m.bevel_box(SCR_D, fc_ - [0.2, 0.2, 0.2], fc_ + [0.2, 0.2, 0.2], 0.04)
        m.pipe(STEEL, [fc_ - [0, 0.2, 0], d * (R + 0.18) + [0, yb + 0.6, 0], d * (R + 0.45) + [0, yb + 0.6, 0]], 0.06, 0.15, 8)
        for y in np.linspace(yb + 1.2, yt - 0.9, 3):
            m.obox(DARK, d * (R + 0.09) + [0, y, 0], d * 0.09, np.cross([0, 1, 0], d) * 0.07, np.array([0, 0.04, 0]))
    sa = math.radians(-60)
    sd = np.array([math.cos(sa), 0, math.sin(sa)])
    warning_sign(m, sd * (R + 0.04) + [0, -0.4 + (yb - (-3.42)), 0], sd, (0, 1, 0), 0.75, "flame")
    beacon(m, (0, yt + 1.02, 0), (0, 1, 0), 0.16)
    for sx in (-1, 1):                                                                                      # valve manifolds
        x0, x1 = sorted((sx * 2.75, sx * (H - 0.32)))
        housing(m, (x0, side_y - mh, -1.18), (x1, side_y + mh, 1.18), 0.08, PAINT, PANEL_D, faces="yz")
        m.pipe(STEEL, [np.array([sx * 3.1, side_y + mh, 0.6]), np.array([sx * 3.1, side_y + mh + 0.48, 0.6]), np.array([sx * 2.7, side_y + mh + 0.48, 0.6])], 0.13, 0.3, 10)
        valve(m, (sx * 3.1, side_y + mh + 0.23, 0.6), (0, 1, 0), 0.09, (sx, 0, 0))
        gauge(m, (sx * 3.1, side_y + mh + 0.18, -0.5), (0, 0, -1), 0.12)
        m.cyl(STEEL, STEEL, (sx * 3.1, side_y + mh, -0.5), (0, 1, 0), 0.03, 0.18, 6)
        light(m, (sx * (H - 0.32 + 0.004), side_y + mh - 0.17, -0.9), (sx, 0, 0), 0.22, 0.07)
    return m


def tank_ll4():
    m = storage_tank(0.33, -2.5)
    port(m, "L", (0, -3.75, 0), (0, -1, 0)); port(m, "L", (-3.75, -2.5, 0), (-1, 0, 0)); port(m, "L", (3.75, -2.5, 0), (1, 0, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\large\HydrogenTank.mwm"


def tank_sl4():
    s = 1.25 / 3.75
    m0 = _scaled_build(lambda: storage_tank(0.21 / s, -1.0 / s, 0.85), s)
    m = m0.transformed(None, (0, 0, 0), s)
    m.ports = []
    port(m, "LS", (0, -1.25, 0), (0, -1, 0)); port(m, "S", (-1.25, -1.0, 0), (-1, 0, 0)); port(m, "S", (1.25, -1.0, 0), (1, 0, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\small\HydrogenTank.mwm"


def day_tank(m, hx, hy, hz, kind):
    """Upright day tank in a frame, end housings carry the top/bottom ports."""
    s = hx / 1.25
    d = PORT_DEPTH[kind]
    for sg in (-1, 1):
        y0, y1 = sorted((sg * (hy - d), sg * (hy - 0.55 * s)))
        housing(m, (-hx + 0.03 * s, y0, -hz + 0.03 * s), (hx - 0.03 * s, y1, hz - 0.03 * s), 0.07 * s, DARK if sg < 0 else PAINT, PANEL_D, faces="xz")
        hazard(m, (-hx * 0.9, sg * (hy - 0.38 * s) - 0.0, -hz + 0.02 * s), (hx * 0.9, sg * (hy - 0.38 * s), -hz + 0.02 * s), (0, 0, -1), 0.1 * s)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.beam(DARK, (sx * (hx - 0.1 * s), -hy + 0.55 * s, sz * (hz - 0.1 * s)), (sx * (hx - 0.1 * s), hy - 0.55 * s, sz * (hz - 0.1 * s)), 0.12 * s)
    r = 0.95 * s
    L = 2 * hy - 2.3 * s
    m.cyl(PAINT, None, (0, -L / 2, 0), (0, 1, 0), r, L, 36)
    m.dome(PAINT, (0, L / 2, 0), (0, 1, 0), r, 0.5 * s, 36, 5)
    m.dome(PAINT, (0, -L / 2, 0), (0, -1, 0), r, 0.5 * s, 36, 5)
    for y in np.linspace(-L / 2 + 0.3 * s, L / 2 - 0.3 * s, 3):
        m.cyl(YELLOW if abs(y) < 0.01 else DARK, None, (0, y - 0.06 * s, 0), (0, 1, 0), r + 0.03 * s, 0.12 * s, 36)
    m.pipe(STEEL, [np.array([0, L / 2 + 0.45 * s, 0]), np.array([0, hy - 0.55 * s, 0])], 0.12 * s, None, 12)
    m.pipe(STEEL, [np.array([0, -L / 2 - 0.45 * s, 0]), np.array([0, -hy + 0.55 * s, 0])], 0.12 * s, None, 12)
    gx = r * 0.72
    m.cyl(GLASS, GLASS, (gx, -L / 2, -gx), (0, 1, 0), 0.05 * s, L, 8)                                        # sight tube
    m.cyl(STEEL, STEEL, (gx, -L / 2 - 0.05 * s, -gx), (0, 1, 0), 0.07 * s, 0.1 * s, 8)
    m.cyl(STEEL, STEEL, (gx, L / 2 - 0.05 * s, -gx), (0, 1, 0), 0.07 * s, 0.1 * s, 8)
    m.box(YELLOW, (gx - 0.07 * s, 0.25 * s, -gx - 0.07 * s), (gx + 0.07 * s, 0.33 * s, -gx + 0.07 * s))
    gauge(m, (0, L / 2 + 0.25 * s, -0.25 * s), (0, 0, -1), 0.1 * s)
    light(m, (hx - 0.03 * s + 0.004, hy - 0.8 * s, 0.0), (1, 0, 0), 0.2 * s, 0.07 * s)
    ya_, yb_ = -hy + 0.6 * s, hy - 0.6 * s
    for sx in (-1, 1):                                                                     # X-bracing on both sides
        xx = sx * (hx - 0.1 * s)
        m.beam(DARK, (xx, ya_, -hz + 0.1 * s), (xx, yb_, hz - 0.1 * s), 0.06 * s)
        m.beam(DARK, (xx, ya_, hz - 0.1 * s), (xx, yb_, -hz + 0.1 * s), 0.06 * s)
    warning_sign(m, (0, 0.55 * s, -r - 0.02 * s), (0, 0, -1), (0, 1, 0), 0.4 * s, "flame")
    nameplate(m, (0, -0.15 * s, -r - 0.015 * s), (0, 0, -1), (0, 1, 0), 0.5 * s, 0.18 * s, lines=2, seed=71)
    valve(m, (0, L / 2 + 0.7 * s, 0), (0, 1, 0), 0.07 * s, (1, 0, 0))
    valve(m, (0, -L / 2 - 0.7 * s, 0), (0, 1, 0), 0.07 * s, (1, 0, 0))


def tank_ls4():
    m = Mesh()
    day_tank(m, 1.25, 2.5, 1.25, "L")
    port(m, "L", (0, -2.5, 0), (0, -1, 0)); port(m, "L", (0, 2.5, 0), (0, 1, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\large\HydrogenTankSmall.mwm"


def tank_ss4():
    """Small grid 2x2x1: a strapped fuel cell in a cradle, ports on the end plates."""
    m = Mesh()
    d = PORT_DEPTH["S"]
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 0.38, sx * (0.5 - d)))
        housing(m, (x0, -0.48, -0.235), (x1, 0.4, 0.235), 0.015, DARK, PANEL_D, faces="x")
        light(m, (sx * (0.5 - d + 0.003), 0.25, 0.12), (sx, 0, 0), 0.05, 0.02)
    m.bevel_box(DARK, (-0.38, -0.48, -0.2), (0.38, -0.42, 0.2), 0.01)
    r = 0.2
    m.cyl(PAINT, None, (-0.28, 0.0, 0), (1, 0, 0), r, 0.56, 28)
    m.dome(PAINT, (0.28, 0.0, 0), (1, 0, 0), r, 0.08, 28, 4)
    m.dome(PAINT, (-0.28, 0.0, 0), (-1, 0, 0), r, 0.08, 28, 4)
    for x in (-0.18, 0.18):
        m.cyl(YELLOW, None, (x - 0.02, 0.0, 0), (1, 0, 0), r + 0.008, 0.04, 28)
        m.bevel_box(DARK, (x - 0.04, -0.42, -0.17), (x + 0.04, -0.14, 0.17), 0.01)
    m.cyl(DARK, DARK, (0.05, r - 0.02, 0.0), (0, 1, 0), 0.06, 0.06, 12)                                    # filler cap
    m.handwheel(YELLOW, (0.05, r + 0.05, 0.0), (0, 1, 0), 0.05)
    gauge(m, (-0.12, r - 0.03, -0.08), (0, 1, 0), 0.035)
    for sx in (-1, 1):
        m.pipe(STEEL, [np.array([sx * 0.33, 0.0, 0]), np.array([sx * 0.36, -0.25, 0]), np.array([sx * 0.4, -0.25, 0])], 0.025, 0.05, 8)
    nameplate(m, (0.0, 0.0, -r - 0.004), (0, 0, -1), (0, 1, 0), 0.2, 0.08, lines=2, seed=72)
    for sx in (-1, 1):
        warning_sign(m, (sx * (0.5 - d + 0.004), 0.12, -0.12), (sx, 0, 0), (0, 1, 0), 0.08, "flame")
    port(m, "S", (-0.5, -0.25, 0), (-1, 0, 0)); port(m, "S", (0.5, -0.25, 0), (1, 0, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\small\HydrogenTankSmall.mwm"


MODELS["GWDieselTankLarge"] = tank_ll4
MODELS["GWDieselTankSmall"] = tank_sl4
MODELS["GWDieselTankLargeSmall"] = tank_ls4
MODELS["GWDieselTankSmallSmall"] = tank_ss4


# ------------------------------------------------------------------------------------------- catalytic cracker

def cracker4():
    """Fluid catalytic cracking unit in miniature: slim reactor + fat regenerator joined by a U-bend riser and
    standpipes with slide valves, cyclone heads, catalyst hopper; +X service plate with two upgrade flanges."""
    m = Mesh()
    src = r"Models\Cubes\large\UpgradeEffectiveness.mwm"
    HX, HY, HZ = 1.25, 1.25, 2.5
    housing(m, (-1.2, -HY, -2.45), (1.2, -HY + 0.3, 2.45), 0.08, DARK, PANEL_D, faces="xz")
    # +X service plate with the two upgrade flanges
    housing(m, (0.85, -HY + 0.3, -2.4), (1.2, 1.0, 2.4), 0.07, PAINT, PANEL)
    for z in (-1.25, 1.25):
        c = np.array([1.2, -0.05, z])
        m.cyl(DARK, DARK, c, (1, 0, 0), 0.55, 0.03, 24)
        m.cyl(YELLOW, None, c + [0.0, 0, 0], (1, 0, 0), 0.57, 0.04, 24)
        m.bolts_ring(STEEL, c + [0.03, 0, 0], (1, 0, 0), 0.47, 8, 0.04)
        m.cyl(VDARK, VDARK, c + [0.03, 0, 0], (1, 0, 0), 0.3, 0.01, 20)
        light(m, c + [0.03, 0.42, 0.42], (1, 0, 0), 0.08, 0.04)
    hazard(m, (1.205, 0.85, -2.3), (1.205, 0.85, 2.3), (1, 0, 0), 0.1)
    yb = -HY + 0.3
    # reactor (slim, tall) at -Z, regenerator (fat) at +Z
    rc = np.array([-0.35, 0, -1.25])
    m.cyl(PAINT, None, rc + [0, yb, 0], (0, 1, 0), 0.5, 1.55, 28)
    m.dome(PAINT, rc + [0, yb + 1.55, 0], (0, 1, 0), 0.5, 0.25, 28, 4)
    m.frustum(SCR_D, None, None, rc + [0, yb, 0], (0, 1, 0), 0.3, 0.5, 0.25, 28)
    for y in (yb + 0.5, yb + 1.1):
        m.cyl(DARK, None, rc + [0, y, 0], (0, 1, 0), 0.53, 0.07, 28)
    gc = np.array([-0.3, 0, 1.0])
    m.cyl(SCR, None, gc + [0, yb + 0.15, 0], (0, 1, 0), 0.75, 1.05, 32)
    m.dome(SCR, gc + [0, yb + 1.2, 0], (0, 1, 0), 0.75, 0.35, 32, 5)
    m.frustum(DARK, None, None, gc + [0, yb, 0], (0, 1, 0), 0.45, 0.75, 0.15, 32)
    m.cyl(YELLOW, None, gc + [0, yb + 0.6, 0], (0, 1, 0), 0.76, 0.12, 32)
    for c, h in ((rc, yb + 1.8), (gc, yb + 1.55)):                                                     # cyclone heads
        m.cyl(STEEL, STEEL, c + [0.15, h, 0.0], (0, 1, 0), 0.12, 0.3, 12)
        m.cyl(STEEL, STEEL, c + [-0.18, h - 0.05, 0.1], (0, 1, 0), 0.1, 0.3, 12)
    # riser U-bend and standpipes with slide valves
    m.pipe(SCR_D, [rc + [-0.1, yb + 1.6, 0.25], rc + [-0.1, yb + 2.05, 0.25], gc + [-0.1, yb + 2.05, -0.3], gc + [-0.1, yb + 1.35, -0.3]], 0.13, 0.3, 12)
    m.pipe(STEEL, [gc + [-0.45, yb + 0.25, -0.55], gc + [-0.45, yb + 0.12, -0.9], rc + [-0.25, yb + 0.12, 0.45]], 0.09, 0.2, 10)
    valve(m, (rc[0] - 0.2, yb + 0.12, 0.0), (0, 0, 1), 0.09, (-1, 0, 0))
    # catalyst hopper
    hc = np.array([-0.75, 0, 0.0])
    m.frustum(PAINT, None, DARK, hc + [0, yb + 0.6, 0], (0, 1, 0), 0.12, 0.38, 0.45, 20)
    m.cyl(PAINT, DARK, hc + [0, yb + 1.05, 0], (0, 1, 0), 0.38, 0.35, 20)
    for sx in (-1, 1):
        m.beam(DARK, hc + [sx * 0.3, yb, sx * 0.0 - 0.25], hc + [sx * 0.3, yb + 0.75, -0.25], 0.06)
        m.beam(DARK, hc + [sx * 0.3, yb, 0.25], hc + [sx * 0.3, yb + 0.75, 0.25], 0.06)
    gauge(m, gc + [0.0, yb + 0.9, -0.76], (0, 0, -1), 0.09)
    gauge(m, rc + [-0.51, yb + 1.0, 0], (-1, 0, 0), 0.08)
    m.pipe(STEEL, [rc + [0.5, yb + 0.6, 0], np.array([0.85, yb + 0.6, rc[2]])], 0.08, None, 10)
    m.pipe(STEEL, [gc + [0.74, yb + 0.6, 0.15], np.array([0.85, yb + 0.6, gc[2] + 0.15])], 0.08, None, 10)
    # signs, maker's plate, status strip on the service plate; transmitter box on the regenerator; riser flanges
    warning_sign(m, (1.212, 0.5, 0.0), (1, 0, 0), (0, 1, 0), 0.3, "hot")
    nameplate(m, (1.212, -0.72, 0.0), (1, 0, 0), (0, 1, 0), 0.6, 0.22, seed=81)
    light_strip(m, (1.212, 0.88, -2.2), (1.212, 0.88, -1.9), (1, 0, 0), 0.06)
    light_strip(m, (1.212, 0.88, 1.9), (1.212, 0.88, 2.2), (1, 0, 0), 0.06)
    jbox(m, gc + [0.0, yb + 0.55, 0.755], (0, 0, 1), (0, 1, 0), 0.26, 0.3, 0.1,
         to=[gc + [0.0, yb + 0.12, 0.85], gc + [0.9, yb + 0.12, 0.85], np.array([0.86, yb + 0.12, gc[2] + 0.85])])
    flange(m, rc + [-0.1, yb + 1.85, 0.25], (0, 1, 0), 0.13)
    flange(m, gc + [-0.1, yb + 1.55, -0.3], (0, 1, 0), 0.13)
    for c in (rc, gc):
        for y in (yb + 0.3,):
            pass
    return m, src


MODELS["GWCatalyticCracker"] = cracker4


# ------------------------------------------------------------------------------------------- items (drops + icons)

ICON_COLORS.update({"BlackMattePlastic": (34, 34, 36, 0.35), "PlasticWhite": (225, 228, 230, 0.35), "ClothBag": (170, 160, 135, 0.1),
                    "Rubber": (40, 40, 42, 0.2)})


def drum(body, band, h=0.34, r=0.13):
    """Small steel drum with rolling hoops, chime rims and a bung."""
    m = Mesh()
    m.cyl(body, body, (0, -h / 2, 0), (0, 1, 0), r, h, 28)
    for y in (-h / 2, h / 2 - 0.012):
        m.cyl(DARK, None, (0, y, 0), (0, 1, 0), r + 0.006, 0.012, 28)
    for y in (-h * 0.18, h * 0.18):
        m.cyl(band, None, (0, y - 0.01, 0), (0, 1, 0), r + 0.008, 0.02, 28)
    m.cyl(band, None, (0, -0.03, 0), (0, 1, 0), r + 0.002, 0.06, 28)
    m.cyl(STEEL, STEEL, (r * 0.55, h / 2, 0), (0, 1, 0), 0.022, 0.012, 12)
    m.cyl(STEEL, STEEL, (-r * 0.55, h / 2, 0), (0, 1, 0), 0.014, 0.01, 10)
    return m


def item_diesel():
    return drum(YELLOW, VDARK), "-"


def item_fuel_oil():
    return drum("BlackMetal", YELLOW), "-"


def item_bitumen():
    """Block of bitumen in a torn paper wrap."""
    m = Mesh()
    m.bevel_box("BlackMattePlastic", (-0.13, -0.05, -0.08), (0.13, 0.05, 0.08), 0.02)
    m.bevel_box("ClothBag", (-0.135, -0.052, -0.04), (0.06, 0.052, 0.082), 0.01)
    m.box(VDARK, (0.06, -0.052, -0.04), (0.064, 0.052, 0.082))
    return m, "-"


def item_naphtha():
    """White HDPE canister with a yellow cap and handle."""
    m = Mesh()
    m.bevel_box("PlasticWhite", (-0.09, -0.13, -0.06), (0.09, 0.1, 0.06), 0.025)
    m.bevel_box("PlasticWhite", (-0.09, 0.1, -0.025), (0.02, 0.135, 0.025), 0.01)
    m.box(VDARK, (-0.07, 0.1, -0.015), (0.0, 0.12, 0.015))
    m.cyl("PlasticWhite", None, (0.055, 0.1, 0), (0, 1, 0), 0.028, 0.03, 16)
    m.cyl(YELLOW, YELLOW, (0.055, 0.13, 0), (0, 1, 0), 0.032, 0.025, 16)
    m.box(YELLOW, (-0.0905, -0.06, -0.05), (-0.0895, 0.04, 0.05))
    m.box(YELLOW, (0.0895, -0.06, -0.05), (0.0905, 0.04, 0.05))
    return m, "-"


def item_plastic():
    """Stack of plastic sheets strapped together."""
    m = Mesh()
    for i in range(5):
        y = -0.05 + i * 0.022
        m.bevel_box("PlasticWhite", (-0.15 + i * 0.003, y, -0.1), (0.15 - i * 0.002, y + 0.018, 0.1), 0.004)
    for x in (-0.08, 0.08):
        m.box(YELLOW, (x - 0.012, -0.052, -0.102), (x + 0.012, 0.062, 0.102))
    return m, "-"


def icon_crude():
    """Icon only: lumps of oily rock with a pool of crude."""
    m = Mesh()
    rng = np.random.default_rng(7)
    for c, r in (((-0.12, 0, 0), 0.16), ((0.12, -0.02, 0.05), 0.12), ((0.02, 0.03, -0.14), 0.11), ((0.1, 0.1, -0.05), 0.08)):
        pts = []
        for _ in range(28):
            v = rng.normal(size=3); v /= np.linalg.norm(v)
            pts.append(np.array(c) + v * r * rng.uniform(0.75, 1.1))
        m.hull("BlackMetal" if r > 0.1 else VDARK, pts)
    m.cyl("BlackMattePlastic", "BlackMattePlastic", (0.0, -0.13, 0.0), (0, 1, 0), 0.3, 0.01, 32)
    return m, "-"


def icon_diesel_gas():
    m = Mesh()
    m.dome(YELLOW, (0, 0, 0), (0, -1, 0), 0.12, 0.12, 24, 6)
    m.frustum(YELLOW, None, None, (0, 0, 0), (0, 1, 0), 0.12, 0.0, 0.22, 24)
    return m, "-"


def icon_shaft_power():
    m = Mesh()
    m.cyl(STEEL, STEEL, (0, 0, -0.03), (0, 0, 1), 0.14, 0.06, 32)
    for k in range(12):
        a = 2 * math.pi * k / 12
        d = np.array([math.cos(a), math.sin(a), 0]); t = np.array([-math.sin(a), math.cos(a), 0])
        m.obox(STEEL, d * 0.16, d * 0.025, t * 0.018, np.array([0, 0, 0.03]))
    m.cyl(DARK, DARK, (0, 0, -0.2), (0, 0, 1), 0.04, 0.4, 16)
    m.box(YELLOW, (-0.012, 0.04, 0.03), (0.012, 0.12, 0.034))
    return m, "-"


MODELS["GWItemRefinedDiesel"] = item_diesel
MODELS["GWItemFuelOil"] = item_fuel_oil
MODELS["GWItemBitumen"] = item_bitumen
MODELS["GWItemNaphtha"] = item_naphtha
MODELS["GWItemPlastic"] = item_plastic
ICON_ONLY = {"GWIconCrudeOil": icon_crude, "GWIconDiesel": icon_diesel_gas, "GWIconShaftPower": icon_shaft_power}
MODELS.update(ICON_ONLY)


# ------------------------------------------------------------------------------------------- GW Caged Ladder (v0.6)
# Ladder2 block. Climbing comes from the vanilla Ladder.mwm dummies (astronaut, TopLadder, pole_1/2, detector_ladder_01),
# copied in by the model maker from the SOURCE model, so rungs sit where the game's climb animation puts hands and feet.

def caged_ladder():
    m = Mesh()
    L = Mesh._ladder_geom
    zr = 1.0                                         # rung line (vanilla poles at z 0.999)
    rungs = [0.2083 + 0.4166 * k for k in range(-3, 3)]
    for sx in (-1, 1):                               # stringers + wall brackets
        m.box(YELLOW, (sx * 0.33 - 0.035, -1.25, zr - 0.04), (sx * 0.33 + 0.035, 1.25, zr + 0.04))
        for y in (-0.85, 0.85):
            m.box(DARK, (sx * 0.33 - 0.05, y - 0.06, zr + 0.04), (sx * 0.33 + 0.05, y + 0.06, 1.2))
            m.box(DARK, (sx * 0.33 - 0.1, y - 0.12, 1.2), (sx * 0.33 + 0.1, y + 0.12, 1.245))
            m.cyl(STEEL, STEEL, (sx * 0.33, y + 0.07, 1.245), (0, 0, -1), 0.022, 0.03, 8)
    for y in rungs:                                  # round rungs with grip knurl bands
        m.cyl(STEEL, STEEL, (-0.3, y, zr), (1, 0, 0), 0.025, 0.6, 12)
        m.cyl(VDARK, None, (-0.12, y, zr), (1, 0, 0), 0.028, 0.24, 12)
    # cage hoops: U-shaped, clear of the climber (stands at z 0.44), narrow enough for the small-grid block (1.5 m)
    # The cage is a subpart: a Box-physics block collides as its main model's bounding box, and the climber stands
    # inside the cage, so the main model stays as thin as the vanilla ladder (z 0.73..1.25).
    cage = Mesh()
    W, zf = 0.62, 0.12
    hoop = [(-W, zr + 0.02), (-W, 0.5), (-0.3, zf), (0.3, zf), (W, 0.5), (W, zr + 0.02)]
    for y in (-1.15, -0.4, 0.4, 1.15):
        cage.pipe(YELLOW, [np.array([x, y, z]) for x, z in hoop], 0.03, 0.18, 8)
        for sx in (-1, 1):
            cage.beam(YELLOW, (sx * W, y, zr + 0.02), (sx * 0.37, y, zr + 0.02), 0.04)
    for x, z in ((-W, 0.75), (-0.45, 0.3), (0.0, zf), (0.45, 0.3), (W, 0.75)):   # cage straps
        cage.box(YELLOW, (x - 0.025, -1.25, z - 0.025), (x + 0.025, 1.25, z + 0.025))
    return m, [("Cage", cage, np.eye(3), np.zeros(3))]


for _n in ("GWCagedLadder", "GWCagedLadderSmall"):
    MODELS[_n] = lambda: (lambda r: (r[0], r"Models\Cubes\large\Ladder.mwm", r[1]))(caged_ladder())
