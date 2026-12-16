# GW Oil Industry v0.4 models. Executed inside design.py (shares its globals: Mesh, materials, helpers).
# Style: chunky bevelled housings with inset panels, real game conveyor ports (cut from the game's conveyor block),
# status lights, and spinning / moving subparts where the block type can animate them without scripts:
#   thrusters (propeller system), hydrogen-engine type blocks (rotating "Propeller"/"Camshaft" parts, "Piston" parts).
import vports
from geom import rot_axis, rot_to, read_gwm

PANEL = "PanelingColorable"
PANEL_D = "PanelingDarker"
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
        m.obox(VDARK, pos - n * (d + 0.01), u * hw, w * hw, n * 0.01)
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


def housing(m, mn, mx, bev, mat=PAINT, panel=PANEL, faces="xyz", margin=None):
    """Bevelled box with recessed panel plates on its faces (the SE armour-panel look, our own layout)."""
    mn, mx = np.asarray(mn, float), np.asarray(mx, float)
    m.bevel_box(mat, mn, mx, bev)
    size = mx - mn
    mg = margin if margin is not None else bev * 1.4
    for k, ch in enumerate("xyz"):
        if ch not in faces:
            continue
        a, b = [j for j in range(3) if j != k]
        if size[a] < mg * 3 or size[b] < mg * 3:
            continue
        for sgn in (-1, 1):
            c = (mn + mx) / 2
            c[k] = (mx[k] if sgn > 0 else mn[k]) + sgn * 0.004
            ha = np.zeros(3); ha[a] = size[a] / 2 - mg
            hb = np.zeros(3); hb[b] = size[b] / 2 - mg
            hk = np.zeros(3); hk[k] = 0.006
            m.obox(panel, c, ha, hb, hk)
    return m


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


def sub(name, mesh, origin, axis=(0, 0, 1), up=None):
    """A subpart: mesh in its own space (spins about its +Z); placed at origin with its Z along axis."""
    u, w, n = frame_axes(axis, up)
    return (name, mesh, np.column_stack([u, w, n]), np.asarray(origin, float))



# ------------------------------------------------------------------------------------------- thrusters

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
    housing(m, (-hx * 0.99, -hx * 0.99 if not sled else -hx * 0.52, zh), (hx * 0.99, hx * 0.99, zb - pd - 0.01), bev)
    m.bevel_box(DARK, (-hx * 0.97, -hx * 0.97 if not sled else -hx * 0.5, zb - pd - 0.02), (hx * 0.97, hx * 0.97, zb - 0.005), bev * 0.4)
    if detail > 0.5:
        for sx in (-1, 1):
            louvre(m, (sx * hx * 0.995, hx * 0.3 if not sled else hx * 0.3, (zh + zb) / 2), (sx, 0, 0), (0, 1, 0), (zb - zh) * 0.7, hx * 0.5, 5, hx * 0.04)
        light(m, (hx * 0.6, hx * 0.995, (zh + zb) / 2), (0, 1, 0), hx * 0.25, hx * 0.05)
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
        for k in range(8):
            a = 2 * math.pi * (k + 0.5) / 8
            d = np.array([math.cos(a), math.sin(a), 0])
            m.cyl(STEEL, STEEL, c + d * R * 0.8 + [0, 0, zc0 + h * 0.02], (0, 0, -1), R * 0.12, zc0 - zc1 + h * 0.02, 14)
            m.cyl(YELLOW, None, c + d * R * 0.8 + [0, 0, (zc0 + zc1) / 2 + h * 0.02], (0, 0, -1), R * 0.125, h * 0.03, 14)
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
    # ports
    if kind == "LL":
        port(m, "L", (-2.5, 0, zb), (0, 0, 1), True); port(m, "L", (2.5, 0, zb), (0, 0, 1), True)
    elif kind == "LS":
        port(m, "L", (0, 0, zb), (0, 0, 1), True); port(m, "L", (0, -h, 0), (0, -1, 0), True)
    elif kind == "SL":
        port(m, "LS", (0, 0, zb), (0, 0, 1), True); port(m, "S", (0, -h, 0.5), (0, -1, 0), True)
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
    housing(m, (-hx * 0.99, -hx * 0.99 + (pdb if kind != "LL" else 0), zh), (hx * 0.99, hx * 0.99, zb - pd - 0.01), bev)
    m.bevel_box(DARK, (-hx * 0.97, -hx * 0.97 + (pdb if kind != "LL" else 0), zb - pd - 0.02), (hx * 0.97, hx * 0.97, zb - 0.005), bev * 0.4)
    if detail > 0.5:
        for k in range(4):                                      # intake scoops on all four sides
            a = k * math.pi / 2
            d = np.array([math.cos(a), math.sin(a), 0.0]); t = np.array([-math.sin(a), math.cos(a), 0.0])
            zc = zh + (zb - zh) * 0.45
            m.obox(DARK, d * hx * 0.93 + np.array([0, 0, zc]), d * hx * 0.07, t * hx * 0.62, np.array([0, 0, (zb - zh) * 0.36]))
            louvre(m, d * hx * 1.0 + np.array([0, 0, zc]), d, (0, 0, 1), hx * 1.1, (zb - zh) * 0.62, 6, hx * 0.05)
        light(m, (hx * 0.55, hx * 0.995, zb - (zb - zh) * 0.12), (0, 1, 0), hx * 0.22, hx * 0.045)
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
        port(m, "L", (-2.5, 0, zb), (0, 0, 1), True); port(m, "L", (2.5, 0, zb), (0, 0, 1), True)
    elif kind == "LS":
        port(m, "L", (0, 0, zb), (0, 0, 1), True); port(m, "L", (0, -hx, 2.5), (0, -1, 0), True)
    elif kind == "SL":
        port(m, "LS", (0, 0, zb), (0, 0, 1), True); port(m, "S", (0, -hx, 1.0), (0, -1, 0), True)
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
    # top: air cooler with a spinning fan under a round guard
    housing(m, (-1.9, R - 0.15, -2.4), (1.9, HY - 0.25, 2.4), 0.14, PAINT, PANEL)
    m.cyl(VDARK, VDARK, (0, HY - 0.27, 0.6), (0, 1, 0), 1.25, 0.03, 32)
    grille_disc(m, (0, HY - 0.2, 0.6), (0, 1, 0), 1.2, 10)
    louvre(m, (0, R + 0.6, -2.405), (0, 0, -1), (0, 1, 0), 3.0, 0.7, 5, 0.05)
    # +X terminal cabinet with status lights and cables
    housing(m, (R + 0.05, -1.2, -1.4), (R + 0.95, 1.4, 1.4), 0.08, PAINT, PANEL_D)
    for i, y in enumerate((1.0, 0.75, 0.5)):
        light(m, (R + 0.955, y, -0.9), (1, 0, 0), 0.22, 0.08)
    hazard(m, (R + 0.96, -1.0, 0.3), (R + 0.96, -1.0, 1.2), (1, 0, 0), 0.12)
    for z in (-0.8, 0.0, 0.8):
        m.pipe(RUBBER, [np.array([R + 0.5, -1.2, z]), np.array([R + 0.5, -2.2, z]), np.array([R + 0.9, -3.0, z]), np.array([R + 0.9, -HY + 0.5, z])], 0.1, 0.35, 8)
    # bearing pedestals + exposed couplings (spin) at both ends
    subs = []
    for s in (-1, 1):
        zp = s * 3.85
        m.bevel_box(DARK, (-1.0, -HY + 0.5, zp - 0.35), (1.0, 0.2, zp + 0.35), 0.08)
        m.cyl(PAINT, PAINT, (0, 0, zp - 0.4), (0, 0, 1), 0.95, 0.8, 32)
        light(m, (0.7, 0.6, zp + s * 0.41), (0, 0, s), 0.12, 0.05)
        cp = Mesh()                                           # coupling + brake disc, local z out of the machine
        cp.cyl(STEEL, STEEL, (0, 0, -0.5), (0, 0, 1), 0.5, 1.0, 28)
        cp.cyl(SCR_D, SCR_D, (0, 0, 0.15), (0, 0, 1), 1.35, 0.12, 40)
        for k in range(12):
            a = 2 * math.pi * k / 12
            cp.box(VDARK, (1.0 * math.cos(a) - 0.08, 1.0 * math.sin(a) - 0.08, 0.13), (1.0 * math.cos(a) + 0.08, 1.0 * math.sin(a) + 0.08, 0.3))
        cp.cyl(DARK, DARK, (0, 0, 0.35), (0, 0, 1), 0.95, 0.25, 32)
        cp.bolts_ring(STEEL, (0, 0, 0.6), (0, 0, 1), 0.75, 8, 0.08)
        cp.box(YELLOW, (0.55, -0.08, 0.36), (0.95, 0.08, 0.61))       # paint mark shows it turning
        subs.append(sub("Propeller%s" % ("Out" if s > 0 else "In"), cp, (0, 0, s * 4.0), (0, 0, s)))
        # brake caliper (static) clamping the disc
        m.bevel_box(YELLOW, (-0.25, 1.1, s * 4.15 - 0.2), (0.25, 1.55, s * 4.15 + 0.2), 0.05)
    fan = fan_rotor(1.1, 7)
    subs.append(sub("PropellerFan", fan, (0, HY - 0.6, 0.6), (0, 1, 0)))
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
        housing(m, (-1.2, -H + 0.02, HZ - 0.62 if sz > 0 else -HZ + 0.33), (1.2, H - 0.02, HZ - 0.33 if sz > 0 else -HZ + 0.62), 0.08, DARK, PANEL_D, faces="xy")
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
    y0 = -hy + pdb + 0.3 * s
    # engine block
    zf, zr = -hz * 0.5, hz * 0.25
    housing(m, (-0.55 * s, y0, zf), (0.55 * s, y0 + 0.95 * s, zr), 0.08 * s, PAINT, PANEL)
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
    # exhaust manifold + turbo + silencer
    m.pipe(SOOT, [np.array([-0.55 * s, y0 + 0.85 * s, zcs[0]]), np.array([-0.75 * s, y0 + 0.85 * s, zcs[0]]), np.array([-0.75 * s, y0 + 0.85 * s, zcs[-1]]),
                  np.array([-0.75 * s, y0 + 1.4 * s, zr + 0.2 * s])], 0.08 * s, 0.2 * s, 10)
    m.cyl(STEEL, STEEL, (-0.75 * s, y0 + 1.4 * s, zr + 0.2 * s), (0, 1, 0), 0.2 * s, 0.35 * s, 16)
    m.cyl(SOOT, SOOT, (-0.75 * s, y0 + 1.75 * s, zr + 0.2 * s), (0, 1, 0), 0.06 * s, 0.25 * s, 10)
    # radiator at the front with its fan behind a guard
    rz = -hz * 0.92
    housing(m, (-hx * 0.9, y0, rz), (hx * 0.9, min(hy * 0.95, y0 + 1.9 * s), rz + 0.35 * s), 0.06 * s, PAINT, PANEL_D, faces="xy")
    fc = np.array([0, y0 + 0.9 * s, rz - 0.003])
    m.cyl(VDARK, VDARK, fc + [0, 0, 0.02 * s], (0, 0, 1), 0.68 * s, 0.02 * s, 32)
    grille_disc(m, fc, (0, 0, -1), 0.66 * s, 10)
    subs.append(sub("PropellerFan", fan_rotor(0.6 * s, 6), fc + [0, 0, 0.12 * s], (0, 0, -1)))
    # alternator at the back with an exposed cooling fan
    m.cyl(PAINT, PAINT, (0, y0 + 0.5 * s, zr), (0, 0, 1), 0.5 * s, hz * 0.55, 32)
    for z in np.linspace(zr + 0.1 * s, zr + hz * 0.5, 5):
        m.cyl(DARK, None, (0, y0 + 0.5 * s, z - 0.02 * s), (0, 0, 1), 0.53 * s, 0.04 * s, 32)
    if kind == "L":                                                     # rear bulkhead carrying the back port
        housing(m, (-hx * 0.96, y0, hz - 0.62), (hx * 0.96, hy * 0.96, hz - 0.33), 0.06, PAINT, PANEL_D, faces="xy")
    else:
        m.cyl(VDARK, VDARK, (0, y0 + 0.5 * s, zr + hz * 0.55), (0, 0, 1), 0.45 * s, 0.03 * s, 24)
        grille_disc(m, (0, y0 + 0.5 * s, zr + hz * 0.58), (0, 0, 1), 0.42 * s, 8)
        subs.append(sub("PropellerAlt", fan_rotor(0.38 * s, 9), (0, y0 + 0.5 * s, zr + hz * 0.54), (0, 0, 1)))
    # control box + lights
    housing(m, (0.62 * s, y0, zr - 0.6 * s), (hx * 0.95, y0 + 0.9 * s, zr + 0.1 * s), 0.04 * s, PAINT, PANEL_D)
    light(m, (hx * 0.955, y0 + 0.7 * s, zr - 0.3 * s), (1, 0, 0), 0.12 * s, 0.05 * s)
    if kind == "L":
        port(m, "L", (0, -hy, 1.25), (0, -1, 0)); port(m, "L", (0, 0, hz), (0, 0, 1))
    else:
        port(m, "S", (0.25, -hy, 0.5), (0, -1, 0)); port(m, "S", (0.25, -hy, -0.5), (0, -1, 0))
    out = []
    for sname, mm, R, t in subs:
        out.append((sname, mm, R, t))
    return m, out


def _gen(fn, small):
    m, subs = fn()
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
