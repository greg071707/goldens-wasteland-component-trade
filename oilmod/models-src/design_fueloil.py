# Fuel Oil tanks (0.15). Exec'd by design.py after design_marine.py, shares its namespace.
# Heavy fuel oil has to be kept hot, so these are lagged (insulated, clad) tanks with steam heating coils,
# trace-heated pipes and thermometers: a different look from the painted Diesel tanks.

FO_CLAD = SOOT          # black cladding
FO_BAND = STEEL         # cladding straps


def _clad_cyl(m, base, axis, r, length, seg=48, pitch=0.9, w=0.06):
    """Lagged shell: black cladding with raised straps and overlapping sheet laps."""
    axis = np.asarray(axis, float); base = np.asarray(base, float)
    m.cyl(FO_CLAD, None, base, axis, r, length, seg)
    n = max(2, int(round(length / pitch)))
    for k in range(1, n):
        p = base + axis * (length * k / n)
        m.cyl(FO_BAND, None, p - axis * w / 2, axis, r + w * 0.4, w, seg)
        m.cyl(FO_CLAD, None, p + axis * w / 2, axis, r + w * 0.17, w * 1.7, seg)


def _steam_coil(m, ctr, normal, s=1.0):
    """Steam coil inlet + condensate outlet on a tank head: two flanged nozzles, valves, a steam trap and a thermometer."""
    n = np.asarray(normal, float); ctr = np.asarray(ctr, float)
    u = np.cross(n, [0, 1, 0]); u = u / np.linalg.norm(u)
    for sg, yoff in ((-1, 0.35), (1, -0.35)):
        a = ctr + u * sg * 0.45 * s + np.array([0, yoff * s, 0])
        b = a + n * 0.35 * s
        c = np.array([b[0], ctr[1] - 1.1 * s, b[2]])
        m.pipe(FO_BAND, [a, b, c], 0.06 * s, 0.14 * s, 10, flange_mat=DARK)
        valve(m, b + np.array([0, -0.3 * s, 0]), (0, 1, 0), 0.07 * s, n)
        m.bolts_ring(STEEL, a + n * 0.02 * s, n, 0.13 * s, 8, 0.025 * s)
    trap = np.array([ctr[0], ctr[1] - 1.1 * s, ctr[2]]) + n * 0.35 * s
    m.bevel_box(DARK, trap - np.array([0.55, 0.12, 0.12]) * s, trap + np.array([0.55, 0.12, 0.12]) * s, 0.03 * s)
    m.box(YELLOW, trap + np.array([-0.5, 0.12, -0.1]) * s, trap + np.array([-0.3, 0.14, 0.1]) * s)
    # thermometer on a well
    t0 = ctr + np.array([0, 0.95 * s, 0])
    m.cyl(STEEL, STEEL, t0, n, 0.04 * s, 0.25 * s, 8)
    gauge(m, t0 + n * 0.27 * s, n, 0.13 * s)


def fo_storage(dep_bottom, side_y, mh=1.12):
    """7.5 m: horizontal lagged fuel oil tank on saddles, top walkway, steam coils on the front head."""
    m = Mesh()
    H = 3.75
    yb = -H + dep_bottom
    m.bevel_box(DARK, (-3.3, yb, -3.4), (3.3, yb + 0.25, 3.4), 0.08)                     # skid
    for z in (-3.35, 3.35):
        hazard(m, (-3.2, yb + 0.12, z), (3.2, yb + 0.12, z), (0, 0, 1 if z > 0 else -1), 0.12)
    R = 2.35
    yc = yb + 0.25 + 0.55 + R
    L = 4.7
    _clad_cyl(m, (0, yc, -L / 2), (0, 0, 1), R, L)
    for sg in (-1, 1):                                                                    # dished heads
        m.dome(FO_CLAD, (0, yc, sg * L / 2), (0, 0, sg), R, 0.6, 48, 6)
        m.cyl(FO_BAND, None, (0, yc, sg * L / 2 - 0.04), (0, 0, 1), R + 0.03, 0.08, 48)
    for z in (-1.6, 1.6):                                                                 # saddles
        m.bevel_box(DARK, (-1.9, yb + 0.25, z - 0.22), (1.9, yc - R * 0.75, z + 0.22), 0.04)
        m.bevel_box(SCR_D, (-1.95, yb + 0.25, z - 0.3), (1.95, yb + 0.4, z + 0.3), 0.03)
        for sx in (-1, 1):
            gusset(m, DARK, (sx * 1.9, yb + 0.4, z), (sx * 1.9, yc - R * 0.75, z), (sx * 1.5, yb + 0.4, z), 0.05)
        m.cyl(STEEL, None, (0, yc, z - 0.12), (0, 0, 1), R + 0.04, 0.24, 48)               # wear plate
    # trace-heated pipes under the tank (lagged, with small steam tracers)
    for x in (-0.9, 0.9):
        m.cyl(FO_CLAD, FO_CLAD, (x, yb + 0.55, -3.1), (0, 0, 1), 0.12, 6.2, 12)
        m.cyl(FO_BAND, FO_BAND, (x + 0.15, yb + 0.47, -3.1), (0, 0, 1), 0.025, 6.2, 6)
        for z in np.linspace(-2.8, 2.8, 6):
            m.cyl(FO_BAND, None, (x, yb + 0.55, z), (0, 0, 1), 0.135, 0.05, 12)
    # top walkway + railing + manway + gooseneck vent
    ytop = yc + R
    m.bevel_box(GRATE, (-0.6, ytop - 0.02, -2.2), (0.6, ytop + 0.06, 2.2), 0.01)
    for sx in (-1, 1):
        m.railing(YELLOW, [np.array([sx * 0.6, ytop + 0.06, z]) for z in (-2.2, -0.7, 0.7, 2.2)], 0.65, 0.03)
    m.cyl(DARK, None, (0, ytop - 0.2, 1.1), (0, 1, 0), 0.38, 0.5, 24)
    m.ccyl(SCR_D, SCR_D, (0, ytop + 0.3, 1.1), (0, 1, 0), 0.46, 0.09, 0.02, 24)
    m.bolts_ring(STEEL, (0, ytop + 0.39, 1.1), (0, 1, 0), 0.4, 12, 0.03)
    m.pipe(STEEL, [np.array([0.0, ytop - 0.1, -1.2]), np.array([0.0, ytop + 0.45, -1.2]), np.array([0.0, ytop + 0.45, -1.6]),
                   np.array([0.0, ytop + 0.2, -1.6])], 0.1, 0.18, 12)
    m.cyl(GRATE, GRATE, (0, ytop + 0.12, -1.6), (0, 1, 0), 0.12, 0.08, 12)
    beacon(m, (0.45, ytop + 0.06, 2.0), (0, 1, 0), 0.12)
    # front head: steam coil, level gauge, nameplate, hot + flame signs, placed on the dished head's surface
    def fz(x, y, out=0.0):
        rho2 = (x * x + (y - yc) ** 2) / (R * R)
        return -(L / 2 + 0.6 * math.sqrt(max(0.0, 1.0 - rho2))) - out
    _steam_coil(m, (0.0, yc - 0.45, fz(0.0, yc) + 0.08), (0, 0, -1), 1.5)
    gx = -1.4
    zt = fz(gx, yc) - 0.16
    m.cyl(GLASS, GLASS, (gx, yc - 1.3, zt), (0, 1, 0), 0.06, 2.6, 8)
    for yy in (yc - 1.3, yc + 1.3):
        m.cyl(STEEL, STEEL, (gx, yy - 0.06, zt), (0, 1, 0), 0.09, 0.12, 8)
        m.beam(STEEL, (gx, yy, zt), (gx, yy, fz(gx, yy) + 0.05), 0.05)
    m.box(YELLOW, (gx - 0.12, yc + 0.35, zt - 0.08), (gx + 0.12, yc + 0.43, zt + 0.08))
    nameplate(m, (1.25, yc + 0.35, fz(1.25, yc + 0.35, 0.03)), (0, 0, -1), (0, 1, 0), 0.8, 0.3, lines=3, seed=91)
    warning_sign(m, (1.25, yc - 0.55, fz(0.85, yc - 0.3, 0.03)), (0, 0, -1), (0, 1, 0), 0.6, "hot")
    # back head: manway with davit, temperature transmitter, drain
    bz = L / 2 + 0.6
    mw = np.array([0.0, yc - 0.2, bz - 0.12])
    m.cyl(DARK, None, mw, (0, 0, 1), 0.45, 0.3, 28)
    m.ccyl(SCR_D, SCR_D, mw + [0, 0, 0.3], (0, 0, 1), 0.55, 0.1, 0.02, 28)
    m.bolts_ring(STEEL, mw + [0, 0, 0.4], (0, 0, 1), 0.48, 14, 0.035)
    grab_rail(m, mw + [-0.2, 0.22, 0.4], mw + [0.2, 0.22, 0.4], (0, 0, 1), 0.02, 0.07, STEEL)
    m.pipe(DARK, [mw + [0.55, -0.1, 0.35], mw + [0.75, -0.1, 0.35], mw + [0.75, 0.9, 0.35], mw + [0.25, 0.9, 0.35]], 0.05, 0.12, 8)
    tt = np.array([-1.2, yc + 0.7, L / 2 + 0.5])
    m.cyl(STEEL, STEEL, tt, (0, 0, 1), 0.04, 0.2, 8)
    m.bevel_box(DARK, tt + [-0.14, -0.14, 0.2], tt + [0.14, 0.14, 0.38], 0.03)
    light(m, tt + [0, 0, 0.385], (0, 0, 1), 0.14, 0.05)
    m.pipe(STEEL, [np.array([0.9, yc - R + 0.25, L / 2 + 0.25]), np.array([0.9, yc - R + 0.25, L / 2 + 0.55]), np.array([0.9, yb + 0.45, L / 2 + 0.55])], 0.06, 0.12, 8)
    valve(m, (0.9, yb + 0.75, L / 2 + 0.55), (0, 1, 0), 0.06, (0, 0, 1))
    for sx in (-1, 1):
        dy = 1.0
        warning_sign(m, (sx * (math.sqrt(R * R - dy * dy) + 0.06), yc + dy, -0.9), (sx, 0, 0), (0, 1, 0), 0.7, "flame")
    for sx in (-1, 1):                                                                    # side manifolds (port housings)
        x0, x1 = sorted((sx * 2.75, sx * (H - 0.32)))
        housing(m, (x0, side_y - mh, -1.18), (x1, side_y + mh, 1.18), 0.08, DARK, PANEL_D, faces="yz")
        m.pipe(FO_CLAD, [np.array([sx * 3.05, side_y + mh, 0.55]), np.array([sx * 3.05, yc - 0.6, 0.55]),
                         np.array([sx * (R * 0.8), yc - 0.6, 0.55])], 0.14, 0.3, 10)
        valve(m, (sx * 3.05, side_y + mh + 0.35, 0.55), (0, 1, 0), 0.09, (sx, 0, 0))
        gauge(m, (sx * 3.05, side_y + mh + 0.2, -0.5), (0, 0, -1), 0.12)
        m.cyl(STEEL, STEEL, (sx * 3.05, side_y + mh, -0.5), (0, 1, 0), 0.03, 0.2, 6)
        light(m, (sx * (H - 0.32 + 0.004), side_y + mh - 0.17, -0.9), (sx, 0, 0), 0.22, 0.07)
    return m


def fo_tank_ll():
    m = fo_storage(0.33, -2.5)
    port(m, "L", (0, -3.75, 0), (0, -1, 0)); port(m, "L", (-3.75, -2.5, 0), (-1, 0, 0)); port(m, "L", (3.75, -2.5, 0), (1, 0, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\large\HydrogenTank.mwm"


def fo_tank_sl():
    s = 1.25 / 3.75
    m0 = _scaled_build(lambda: fo_storage(0.21 / s, -1.0 / s, 0.85), s)
    m = m0.transformed(None, (0, 0, 0), s)
    m.ports = []
    port(m, "LS", (0, -1.25, 0), (0, -1, 0)); port(m, "S", (-1.25, -1.0, 0), (-1, 0, 0)); port(m, "S", (1.25, -1.0, 0), (1, 0, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\small\HydrogenTank.mwm"


def fo_tank_ls():
    """Large grid 1x2x1: upright lagged service tank with a heated cone bottom, ports top and bottom."""
    m = Mesh()
    hx, hy, hz = 1.25, 2.5, 1.25
    d = PORT_DEPTH["L"]
    for sg in (-1, 1):
        y0, y1 = sorted((sg * (hy - d), sg * (hy - 0.5)))
        housing(m, (-hx + 0.03, y0, -hz + 0.03), (hx - 0.03, y1, hz - 0.03), 0.07, DARK, PANEL_D, faces="xz")
        hazard(m, (-hx * 0.9, sg * (hy - 0.34), -hz + 0.02), (hx * 0.9, sg * (hy - 0.34), -hz + 0.02), (0, 0, -1), 0.1)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.beam(DARK, (sx * (hx - 0.1), -hy + 0.5, sz * (hz - 0.1)), (sx * (hx - 0.1), hy - 0.5, sz * (hz - 0.1)), 0.12)
    r = 0.92
    y0, y1 = -0.9, 1.45
    _clad_cyl(m, (0, y0, 0), (0, 1, 0), r, y1 - y0, 40, 0.6, 0.04)
    m.dome(FO_CLAD, (0, y1, 0), (0, 1, 0), r, 0.35, 40, 5)
    m.frustum(FO_CLAD, None, None, (0, y0, 0), (0, -1, 0), r, 0.25, 0.75, 40)              # heated cone bottom
    m.cyl(FO_BAND, None, (0, y0 - 0.03, 0), (0, 1, 0), r + 0.03, 0.06, 40)
    m.pipe(STEEL, [np.array([0, y0 - 0.75, 0]), np.array([0, -hy + 0.5, 0])], 0.1, None, 12)
    m.pipe(STEEL, [np.array([0, y1 + 0.3, 0]), np.array([0, hy - 0.5, 0])], 0.1, None, 12)
    valve(m, (0, y0 - 1.0, 0), (0, 1, 0), 0.07, (1, 0, 0))
    valve(m, (0, y1 + 0.55, 0), (0, 1, 0), 0.07, (1, 0, 0))
    # steam coil stubs + trace line spiralling down the cone, thermometer, level tube
    for sg, yy in ((-1, 0.9), (1, -0.4)):
        a = np.array([sg * 0.35, yy, -r + 0.02]); b = a + [0, 0, -0.22]; c = np.array([sg * 0.35, -hy + 0.55, -r - 0.2])
        m.pipe(FO_BAND, [a, b, c], 0.045, 0.1, 8, flange_mat=DARK)
    for k in range(10):
        a0 = k * 0.9; a1 = a0 + 0.9
        t0, t1 = k / 10, (k + 1) / 10
        rr0 = r + 0.03 - (r - 0.25) * t0; rr1 = r + 0.03 - (r - 0.25) * t1
        p0 = np.array([math.cos(a0) * rr0, y0 - 0.7 * t0, math.sin(a0) * rr0])
        p1 = np.array([math.cos(a1) * rr1, y0 - 0.7 * t1, math.sin(a1) * rr1])
        m.beam(FO_BAND, p0, p1, 0.03)
    m.cyl(STEEL, STEEL, (0.0, 1.1, -r + 0.02), (0, 0, -1), 0.035, 0.2, 8)
    gauge(m, (0.0, 1.1, -r - 0.2), (0, 0, -1), 0.11)
    gx = r * 0.7
    m.cyl(GLASS, GLASS, (gx, y0, gx), (0, 1, 0), 0.045, y1 - y0, 8)
    warning_sign(m, (0, 0.35, -r - 0.03), (0, 0, -1), (0, 1, 0), 0.4, "hot")
    nameplate(m, (0, -0.35, -r - 0.02), (0, 0, -1), (0, 1, 0), 0.5, 0.18, lines=2, seed=93)
    light(m, (hx - 0.03 + 0.004, hy - 0.75, 0.0), (1, 0, 0), 0.2, 0.07)
    for sx in (-1, 1):
        xx = sx * (hx - 0.1)
        m.beam(DARK, (xx, -hy + 0.55, -hz + 0.1), (xx, hy - 0.55, hz - 0.1), 0.06)
        m.beam(DARK, (xx, -hy + 0.55, hz - 0.1), (xx, hy - 0.55, -hz + 0.1), 0.06)
    port(m, "L", (0, -2.5, 0), (0, -1, 0)); port(m, "L", (0, 2.5, 0), (0, 1, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\large\HydrogenTankSmall.mwm"


def fo_tank_ss():
    """Small grid 2x2x1: lagged fuel oil cell on a cradle with steam stubs, ports on the end plates."""
    m = Mesh()
    d = PORT_DEPTH["S"]
    for sx in (-1, 1):
        x0, x1 = sorted((sx * 0.38, sx * (0.5 - d)))
        housing(m, (x0, -0.48, -0.235), (x1, 0.4, 0.235), 0.015, DARK, PANEL_D, faces="x")
        light(m, (sx * (0.5 - d + 0.003), 0.25, 0.12), (sx, 0, 0), 0.05, 0.02)
    m.bevel_box(DARK, (-0.38, -0.48, -0.2), (0.38, -0.43, 0.2), 0.01)
    r = 0.2
    _clad_cyl(m, (-0.27, 0.02, 0), (1, 0, 0), r, 0.54, 28, 0.14, 0.012)
    for sx in (-1, 1):
        m.dome(FO_CLAD, (sx * 0.27, 0.02, 0), (sx, 0, 0), r, 0.08, 28, 4)
    for x in (-0.2, 0.2):
        m.bevel_box(DARK, (x - 0.035, -0.43, -0.16), (x + 0.035, -0.12, 0.16), 0.01)
    for sg in (-1, 1):                                                                    # steam stubs
        a = np.array([sg * 0.08, 0.02 + r - 0.01, 0.05])
        m.pipe(FO_BAND, [a, a + [0, 0.07, 0], a + [sg * 0.08, 0.07, 0]], 0.014, 0.03, 8)
    m.cyl(STEEL, STEEL, (0.0, 0.02 + r - 0.01, -0.09), (0, 1, 0), 0.012, 0.05, 6)
    gauge(m, (0.0, 0.02 + r + 0.05, -0.09), (0, 1, 0), 0.03)
    for sx in (-1, 1):
        m.pipe(STEEL, [np.array([sx * 0.33, 0.0, 0]), np.array([sx * 0.36, -0.25, 0]), np.array([sx * 0.4, -0.25, 0])], 0.025, 0.05, 8)
    nameplate(m, (0.0, 0.02, -r - 0.004), (0, 0, -1), (0, 1, 0), 0.18, 0.07, lines=2, seed=94)
    for sx in (-1, 1):
        warning_sign(m, (sx * (0.5 - d + 0.004), 0.12, -0.12), (sx, 0, 0), (0, 1, 0), 0.08, "hot")
    port(m, "S", (-0.5, -0.25, 0), (-1, 0, 0)); port(m, "S", (0.5, -0.25, 0), (1, 0, 0))
    m.nosrcports = True
    return m, r"Models\Cubes\small\HydrogenTankSmall.mwm"


MODELS["GWFuelOilTankLarge"] = fo_tank_ll
MODELS["GWFuelOilTankSmall"] = fo_tank_sl
MODELS["GWFuelOilTankLargeSmall"] = fo_tank_ls
MODELS["GWFuelOilTankSmallSmall"] = fo_tank_ss
