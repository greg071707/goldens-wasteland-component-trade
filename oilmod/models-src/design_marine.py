# GW Oil Industry v0.11: modular Marine Diesel Engine. Executed inside design.py after design_v4.py (shares its globals).
#
#   Front end (3x4x1 cells)  + Middle section (3x4x2, a V8 slice) x N  + Back end (3x4x1)
#   front + 2 middles + back has the size of the one-piece V16 (3x4x6) and looks like one engine.
#
# Every joint face (front's back, both middle faces, back's front) carries the same two ports: the shaft port on the
# crank axis and a conveyor port in the bottom cell row, so blocks placed in a row connect and line up.
# Walkway decks sit at the game's catwalk deck height (cell bottom + 0.25 m) on the outer half of the outer cells, so a
# vanilla full or half catwalk placed next to (or in line with) the engine continues the walkway.
#
# MARINE_STYLE is the one setting that picks the look the blocks are built in: "A" classic, "B" modern, "C" wasteland.
# (GWOIL_MARINE_STYLE overrides it for one run.) Block ids don't depend on the style, so switching needs nothing else.

MARINE_STYLE = os.environ.get("GWOIL_MARINE_STYLE", "A")
MARINE_STYLES = {"A": "Classic heavy marine diesel", "B": "Modern enclosed power module", "C": "Wasteland rig"}

MHX, MHY = 3.75, 5.0
MYA = -1.25                  # crank axis: shaft port centre on every joint face
MCONV_Y = -3.75              # conveyor port centre on every joint face (bottom cell row)
MDECK = -2.25                # deck top: bottom of the 2nd cell row + 0.25 m = the vanilla catwalk deck (mount height 0.1)
MDECK_X = 2.32               # deck from the crankcase side to the block side (covers the outer half cell = a half catwalk)
MPITCH = 1.25                # cylinder pitch: 4 cylinders a bank in a 5 m middle section
MJG = 0.006                  # parts that run through a joint stop 6 mm short of it (no faces in the port plane)


def _jg():
    """The joint gap in design units: 6 mm on the finished block also when the design is scaled to small grid."""
    return MJG / KIT.get("scale", 1.0)
_SN, _CS = math.sin(V16_BANK), math.cos(V16_BANK)
_Z = np.array([0, 0, 1.0])
CLEAN = "PaintedMetal_Clean"
SCR_Y = "PaintedMetalScratched_Yellow"


def _bk(s):
    return np.array([s * _SN, _CS, 0.0]), np.array([s * _CS, -_SN, 0.0])


def _BP(s, r, q=0.0, z=0.0):
    b, p = _bk(s)
    return np.array([0, MYA, z]) + b * r + p * q


def _ms(st):
    S = dict(st=st, body=PAINT, frame=PAINT, dark=DARK, head=DARK, cover=SCR_D, exh=DARK, pipe=PAINT, trim=YELLOW,
             door=DARK, flange=DARK)
    if st == "B":
        S.update(frame=VDARK, head=VDARK, cover=CLEAN, exh=VDARK, pipe=CLEAN, door=CLEAN, flange=VDARK)
    if st == "C":
        S.update(body=SCR, frame=SCR_D, dark=WORN, head=SCR_D, cover=PANEL_D, exh=SOOT, pipe=STEEL, trim=SCR_Y,
                 door=SCR_D, flange=WORN)
    return S


def zbar(m, mat, x0, y0, x1, y1, za, zb, ch):
    """Bar along Z with chamfered long edges and square ends (ends meet the next module without a groove)."""
    ch = max(0.0, min(ch, (x1 - x0) * 0.45, (y1 - y0) * 0.45))
    pts = [(x0 + ch, y0), (x1 - ch, y0), (x1, y0 + ch), (x1, y1 - ch), (x1 - ch, y1), (x0 + ch, y1), (x0, y1 - ch), (x0, y0 + ch)]
    m.prism(mat, pts, (0, 0, za), (1, 0, 0), (0, 1, 0), _Z, zb - za)
    return m


# ------------------------------------------------------------------------------------------- shared profile

def _adj(a, b, joints):
    """Stop 6 mm short of every end that is a joint face."""
    return a + (_jg() if a in joints else 0.0), b - (_jg() if b in joints else 0.0)


def m_deck(m, S, a, b, legs=()):
    """Walkways both sides: grating on the outer half cell, flush yellow edge, stringers, legs to the floor."""
    for sx in (-1, 1):
        def bx(mat, x0, x1, y0, y1):
            u, v = sorted((sx * x0, sx * x1))
            m.box(mat, (u, y0, a), (v, y1, b))
        bx(GRATE, MDECK_X, MHX - 0.13, MDECK - 0.1, MDECK)
        bx(S["trim"], MHX - 0.13, MHX, MDECK - 0.1, MDECK)                                     # edge, flush with the deck
        bx(S["dark"], MHX - 0.25, MHX, MDECK - 0.3, MDECK - 0.1)                               # outer stringer
        bx(S["dark"], MDECK_X, MDECK_X + 0.15, MDECK - 0.3, MDECK - 0.1)                       # inner stringer
        for z in legs:
            m.beam(S["dark"], (sx * 3.45, -MHY, z), (sx * 3.45, MDECK - 0.3, z), 0.14)
            m.beam(S["dark"], (sx * 2.95, -4.2, z), (sx * 3.45, MDECK - 0.55, z), 0.08)


def m_low(m, S, joints, bed, crank, deck, legs=(), doors=()):
    """Bedplate, sump, crankcase (with joint flanges and doors), walkways. bed/crank/deck: (z0, z1) ranges;
    joints: the z values that are joint faces (parts stop 6 mm short of them)."""
    d = PORT_DEPTH["L"]
    a, b = _adj(*bed, joints)
    zbar(m, S["dark"], -3.0, -MHY + d, 3.0, -4.2, a, b, 0.08)                                   # bedplate
    for z in np.arange(bed[0] + 0.6, bed[1] - 0.3, 1.25):
        for sx in (-1, 1):
            m.box(VDARK, (sx * 2.8 - 0.18, -MHY, z - 0.2), (sx * 2.8 + 0.18, -MHY + d + 0.02, z + 0.2))   # chocks
    for z, raw in ((a, bed[0]), (b, bed[1])):
        if raw in joints:
            m.box(S["flange"], (-3.05, -4.25, z if z == a else z - 0.06), (3.05, -4.15, z + 0.06 if z == a else z))
    a, b = _adj(*crank, joints)
    zbar(m, S["cover"], -1.9, -4.2, 1.9, -3.0, a, b, 0.06)                                     # sump
    zbar(m, S["body"], -2.3, -3.0, 2.3, -0.4, a, b, 0.12)                                       # crankcase
    for z, raw in ((a, crank[0]), (b, crank[1])):
        if raw not in joints:
            continue
        z0, z1 = (z, z + 0.06) if z == a else (z - 0.06, z)                                     # joint flange
        for sx in (-1, 1):
            m.box(S["flange"], (sx * 2.3 - 0.05, -3.0, z0), (sx * 2.3 + 0.05, -0.4, z1))
            for y in np.linspace(-2.7, -0.7, 5):
                m.cyl(STEEL, STEEL, (sx * 2.35, y, (z0 + z1) / 2), (sx, 0, 0), 0.035, 0.03, 6)
        m.box(S["flange"], (-2.35, -0.45, z0), (2.35, -0.35, z1))
    for i, z in enumerate(doors):                                                               # crankcase doors
        for sx in (-1, 1):
            dm = SCR_Y if S["st"] == "C" and (i + (sx > 0)) % 3 == 1 else S["door"]           # C: odd spare doors
            m.bevel_box(dm, (sx * 2.3 - 0.05, -2.05, z - 0.42), (sx * 2.3 + 0.05, -0.6, z + 0.42), 0.03)
            m.cyl(STEEL, STEEL, (sx * 2.34, -1.33, z), (sx, 0, 0), 0.17, 0.1, 16)
            m.bolts_ring(STEEL, (sx * 2.35, -1.33, z), (sx, 0, 0), 0.33, 8, 0.035)
    hy = MDECK + 1.1                                                                            # handrail on the engine side
    for sx in (-1, 1):
        m.cyl(S["trim"], S["trim"], (sx * 2.52, hy, a + 0.02), _Z, 0.035, b - a - 0.04, 10)
        for z in np.arange(crank[0] + 0.62, crank[1] - 0.3, 1.25):
            m.beam(S["dark"], (sx * 2.3, hy, z), (sx * 2.52, hy, z), 0.04)
    m_deck(m, S, *_adj(*deck, joints), legs=legs)
    return m


def m_banks(m, S, za, zb, ja, jb):
    """Both cylinder banks from za to zb (frames, blocks, rocker covers, manifolds, fuel rails), camshaft trough,
    charge-air mains in the V. ja/jb: that end is a joint (stop short, pipe flanges); otherwise an end plate."""
    a, b = za + (_jg() if ja else 0), zb - (_jg() if jb else 0)
    zm, hz = (a + b) / 2, (b - a) / 2
    for s in (-1, 1):
        bb, p = _bk(s)
        m.obox(S["frame"], _BP(s, 1.3, 0, zm), bb * 0.72, p * 0.78, _Z * hz)                    # bank frame
        m.obox(S["dark"], _BP(s, 2.0, 0, zm), bb * 0.04, p * 0.86, _Z * hz)                     # crankcase deck
        if S["st"] == "B":
            continue                                                                             # B: under the enclosure
        m.obox(S["body"], _BP(s, 3.85, 0, zm), bb * 0.55, p * 0.62, _Z * hz)                    # cylinder block
        m.obox(S["dark"], _BP(s, 3.32, 0, zm), bb * 0.04, p * 0.7, _Z * hz)                     # block foot flange
        m.obox(S["cover"], _BP(s, 5.0, 0, zm), bb * 0.15, p * 0.45, _Z * hz)                    # rocker cover
        m.cyl(S["exh"], S["exh"], _BP(s, 4.75, 1.0, a), _Z, 0.32, b - a, 24)                    # exhaust manifold
        m.cyl(SHINY, SHINY, _BP(s, 4.2, -0.78, a), _Z, 0.06, b - a, 10)                         # fuel rail
        for z, jj in ((a, ja), (b, jb)):
            zz = z + (0.04 if z == a else -0.04)
            if not jj:                                                                          # end plate: past the bank end
                m.obox(S["dark"], _BP(s, 3.0, 0, z + (-0.04 if z == a else 0.04)), bb * 2.25, p * 0.9, _Z * 0.04)
            if jj:
                m.cyl(S["flange"], S["flange"], _BP(s, 4.75, 1.0, zz - 0.04), _Z, 0.38, 0.08, 24)   # manifold flange
    m.box(S["dark"], (-0.5, 0.45, a), (0.5, 0.6, b))                                            # cam trough
    for sx in (-1, 1):
        m.box(S["dark"], (sx * 0.5 - 0.06, 0.45, a), (sx * 0.5 + 0.06, 1.45, b))
        m.cyl(S["pipe"], S["pipe"], (sx * 0.95, 3.15, a), _Z, 0.24, b - a, 16)                  # charge-air main
        for z, jj in ((a, ja), (b, jb)):
            if jj:
                zz = z + (0.0 if z == a else -0.08)
                m.cyl(S["flange"], S["flange"], (sx * 0.95, 3.15, zz), _Z, 0.31, 0.08, 16)
    for z, jj in ((a, ja), (b, jb)):
        if not jj:
            m.box(S["dark"], (-0.5, 0.45, z - 0.05 if z == b else z), (0.5, 1.3, z if z == b else z + 0.05))
    return m


def m_cylinder(m, S, s, z, subs, idx):
    """One cylinder of a bank at z: crosshead guides, head, injector, branches, and its moving crosshead."""
    bb, p = _bk(s)
    m.cyl(S["dark"], S["dark"], _BP(s, 3.3, 0, z), -bb, 0.22, 0.12, 16)                        # stuffing box
    for sq in (-1, 1):
        m.obox(SHINY, _BP(s, 2.65, 0, z + sq * 0.235), bb * 0.63, p * 0.26, _Z * 0.025)          # crosshead guides
        m.obox(S["dark"], _BP(s, 2.65, 0, z + sq * 0.3), bb * 0.63, p * 0.34, _Z * 0.04)
    m.obox(VDARK, _BP(s, 2.045, 0, z), bb * 0.006, p * 0.2, _Z * 0.2)                            # rod slot
    if S["st"] != "B":
        m.obox(S["head"], _BP(s, 4.63, 0, z), bb * 0.22, p * 0.62, _Z * 0.58)                   # cylinder head
        m.bolts_ring(STEEL, _BP(s, 4.85, 0, z), bb, 0.48, 8, 0.05)
        m.cyl(STEEL, STEEL, _BP(s, 4.7, -0.55, z + 0.25), -p, 0.07, 0.3, 8)                      # injector
        m.pipe(STEEL, [_BP(s, 4.2, -0.78, z + 0.25), _BP(s, 4.55, -0.86, z + 0.25), _BP(s, 4.7, -0.86, z + 0.25)], 0.022, 0.06, 6)
        m.pipe(S["exh"], [_BP(s, 4.63, 0.6, z), _BP(s, 4.7, 0.8, z)], 0.15, None, 12)          # exhaust branch
        m.pipe(S["pipe"], [np.array([s * 0.95, 3.15, z]), _BP(s, 4.63, -0.6, z)], 0.11, None, 10)  # charge-air branch
        light(m, _BP(s, 3.85, 0.62, z) + p * 0.004, p, 0.16, 0.05)
    for sx in (s,):                                                                              # cam follower + pushrod
        m.box(STEEL, (sx * 0.2 - 0.05, 1.3, z - 0.05), (sx * 0.2 + 0.05, 1.42, z + 0.05))
        if S["st"] != "B":
            m.beam(STEEL, (sx * 0.2, 1.42, z), _BP(sx, 4.6, -0.45, z), 0.035)
    R = np.column_stack([np.cross(bb, _Z), bb, _Z])
    pt = Mesh()
    pt.bevel_box(SCR if S["st"] != "C" else SCR_D, (-0.3, -0.15, -0.19), (0.3, 0.15, 0.19), 0.04)   # crosshead
    pt.box(STEEL, (-0.22, -0.13, -0.205), (0.22, 0.13, -0.19)); pt.box(STEEL, (-0.22, -0.13, 0.19), (0.22, 0.13, 0.205))
    pt.cyl(SHINY, SHINY, (-0.36, 0, 0), (1, 0, 0), 0.08, 0.72, 12)                                # crosshead pin
    pt.cyl(CHROME, None, (0, 0.15, 0), (0, 1, 0), 0.1, 1.2, 16)                                  # piston rod
    for sz in (-1, 1):
        pt.beam(S["body"] if S["st"] != "B" else VDARK, (0, -0.1, sz * 0.1), (0, -1.2, sz * 0.1), 0.14, 0.06, (0, 0, 1))
    subs.append(("Piston%s%d" % ("L" if s < 0 else "R", idx), pt, R, _BP(s, 2.8, 0, z)))


def m_camshaft(zs, z0, z1):
    cam = Mesh()
    cam.cyl(SHINY, None, (0, 0, z0), (0, 0, 1), 0.1, z1 - z0, 16)
    for i, z in enumerate(zs):
        for k, dz in enumerate((-0.2, 0.2)):
            a = 2 * math.pi * (i / len(zs) + k * 0.25)
            dd = np.array([math.cos(a), math.sin(a), 0])
            cam.obox(STEEL, dd * 0.08 + [0, 0, z + dz], dd * 0.2, np.cross([0, 0, 1], dd) * 0.14, np.array([0, 0, 0.06]))
            cam.box(YELLOW, dd * 0.28 + [-0.025, -0.025, z + dz - 0.065], dd * 0.28 + [0.025, 0.025, z + dz - 0.055])
    return cam


# ------------------------------------------------------------------------------------------- style add-ons

def b_enclosure(m, S, za, zb, ja, jb, windows=()):
    """Style B: sealed power-module hood over both banks: sloped sills, side walls with inspection windows over the
    crossheads (they show the moving parts), roof with louvres, light strips along the top edges."""
    a, b = za + (_jg() if ja else 0), zb - (_jg() if jb else 0)
    zm, hz = (a + b) / 2, (b - a) / 2
    t = 0.04
    for sx in (-1, 1):
        def X(x):
            return sx * x
        # sloped sill from the crankcase top out to the wall
        A0, A1 = np.array([X(2.3), -0.4, 0]), np.array([X(3.1), 0.5, 0])
        d = A1 - A0; L = np.linalg.norm(d); u = d / L; n = np.array([sx * 0.747, -0.664, 0]) * -1
        n = np.array([u[1], -u[0], 0]) * (-1 if sx < 0 else 1)
        m.obox(PAINT, (A0 + A1) / 2 + [0, 0, zm] - n * t, u * L / 2, _Z * hz, n * t)
        # side wall x = 3.1 from y 0.5 to 2.9: solid below/above the window band y 0.62..1.22
        m.box(PAINT, (min(X(3.1), X(3.1 - 2 * t)), 0.5, a), (max(X(3.1), X(3.1 - 2 * t)), 0.62, b))
        m.box(PAINT, (min(X(3.1), X(3.1 - 2 * t)), 1.22, a), (max(X(3.1), X(3.1 - 2 * t)), 2.9, b))
        zs = sorted(windows)
        edges = [a] + [e for z in zs for e in (z - 0.4, z + 0.4)] + [b]
        for k in range(0, len(edges), 2):                                                       # mullions between windows
            if edges[k + 1] - edges[k] > 0.005:
                m.box(PAINT, (min(X(3.1), X(3.1 - 2 * t)), 0.62, edges[k]), (max(X(3.1), X(3.1 - 2 * t)), 1.22, edges[k + 1]))
        for z in zs:
            m.box(GLASS, (min(X(3.07), X(3.05)), 0.62, z - 0.4), (max(X(3.07), X(3.05)), 1.22, z + 0.4))
            m.box(VDARK, (min(X(3.1), X(3.13)), 0.58, z - 0.44), (max(X(3.1), X(3.13)), 0.62, z + 0.44))      # window frame
            m.box(VDARK, (min(X(3.1), X(3.13)), 1.22, z - 0.44), (max(X(3.1), X(3.13)), 1.26, z + 0.44))
        # roof slope (3.1, 2.9) -> (2.1, 4.1) and flat top
        A2, A3 = np.array([X(3.1), 2.9, 0]), np.array([X(2.1), 4.1, 0])
        d = A3 - A2; L = np.linalg.norm(d); u = d / L
        n = np.array([-u[1], u[0], 0]) * (1 if sx < 0 else -1)
        if n[1] < 0:
            n = -n
        m.obox(PAINT, (A2 + A3) / 2 + [0, 0, zm] - n * t, u * L / 2, _Z * hz, n * t)
        for z in np.arange(za + 0.625, zb, 1.25):                                               # roof louvres
            louvre(m, (A2 + A3) / 2 + [0, 0, z] + n * 0.002, n, _Z, 0.9, 0.55, 5, 0.05)
        m.box(PAINT, (min(X(2.1), X(0)), 4.1 - 2 * t, a), (max(X(2.1), X(0)), 4.1, b))          # flat top
        m.box(CLEAN, (min(X(3.12), X(3.04)), 2.62, a), (max(X(3.12), X(3.04)), 2.9, b))        # trim band
        light_strip(m, (X(3.121), 2.76, a + 0.05), (X(3.121), 2.76, b - 0.05), (sx, 0, 0), 0.06)
        m.box(CLEAN, (min(X(3.12), X(3.04)), 0.42, a), (max(X(3.12), X(3.04)), 0.5, b))
        for z in np.arange(za + 1.25, zb - 0.1, 2.5):                                           # status panel per section
            screen(m, (X(3.131), 2.0, z), (sx, 0, 0), (0, 1, 0), 0.5, 0.3, 4, seed=int(z * 10) % 9 + 3)
    m.box(CLEAN, (-0.35, 4.1, a), (0.35, 4.16, b))                                               # roof spine
    light_strip(m, (0, 4.161, a + 0.05), (0, 4.161, b - 0.05), (0, 1, 0), 0.08)
    for z, jj in ((a, ja), (b, jb)):
        if not jj:                                                                               # end wall of the hood
            zz = z + (0.0 if z == a else -0.06)
            pts = [(-2.3, -0.4), (2.3, -0.4), (3.1, 0.5), (3.1, 2.9), (2.1, 4.1), (-2.1, 4.1), (-3.1, 2.9), (-3.1, 0.5)]
            m.prism(PAINT, pts, (0, 0, zz), (1, 0, 0), (0, 1, 0), _Z, 0.06)
    return m


def c_rugged(m, S, za, zb, ja, jb, cyls=()):
    """Style C: rivet rows on the crankcase and banks, exposed service pipes with clamps and hose loops along both
    sides, heat wrap and soot on the exhausts, welded patch plates, stub stacks with blackened tips."""
    a, b = za + (_jg() if ja else 0), zb - (_jg() if jb else 0)
    for sx in (-1, 1):
        for y in (-2.15, -0.5):
            rivets(m, (sx * 2.301, y, a + 0.1), (sx * 2.301, y, b - 0.1), (sx, 0, 0), max(2, int((b - a) / 0.25)), 0.025)
        for x, r, mat in ((2.0, 0.07, STEEL), (2.2, 0.05, RUBBER)):                             # service pipes on the
            m.cyl(mat, mat, (sx * x, -0.4 + 0.03 + r, a), _Z, r, b - a, 10)                       # crankcase top
        for z in np.arange(za + 0.4, zb - 0.2, 0.8):
            m.box(S["dark"], (min(sx * 1.88, sx * 2.3), -0.4, z - 0.04), (max(sx * 1.88, sx * 2.3), -0.2, z + 0.04))   # clamps
        bb, p = _bk(sx)
        for z in np.arange(za + 0.3, zb - 0.1, 0.5):                                            # heat wrap bands
            m.cyl(VDARK, None, _BP(sx, 4.75, 1.0, z), _Z, 0.335, 0.1, 24)
        for z in np.arange(za + 0.3, zb - 0.2, 0.62):
            rivets(m, _BP(sx, 3.4, 0.625, z), _BP(sx, 4.3, 0.625, z), p, 4, 0.022)
        for q in (-0.45, 0.45):                                                                 # rocker cover rivet rows
            rivets(m, _BP(sx, 5.151, q * 0.85, a + 0.1), _BP(sx, 5.151, q * 0.85, b - 0.1), bb, max(2, int((b - a) / 0.3)), 0.02)
    for i, z in enumerate(cyls):                                                                 # welded patches, odd doors
        sx = -1 if i % 2 else 1
        if z + 0.625 < cyls[-1]:                                                                # riveted patch plate
            c = np.array([sx * 2.312, -1.25, z + 0.625])
            m.obox(WORN, c, np.array([0, 0.45, 0.04]), np.array([0, -0.02, 0.17]), np.array([sx * 0.012, 0, 0]))
            for dy in (-0.38, 0.38):
                rivets(m, c + [sx * 0.012, dy, -0.12], c + [sx * 0.012, dy, 0.12], (sx, 0, 0), 3, 0.02)
    return m


def c_stack(m, S, x, z, h):
    """Style C: stub exhaust stack with a blackened tip and a flap cap."""
    base = np.array([x, 2.6, z])
    m.cyl(SOOT, None, base, (0, 1, 0), 0.16, h, 16)
    m.cyl(STEEL, None, base + [0, h * 0.35, 0], (0, 1, 0), 0.175, 0.06, 16)
    m.tube(SOOT, base + [0, h, 0], (0, 1, 0), 0.19, 0.15, 0.12, 16)
    m.obox(SOOT, base + [0.0, h + 0.17, -0.05], np.array([0.2, 0, 0]), np.array([0, 0.012, 0]), np.array([0, 0, 0.2]))
    return m


def arrows(m, S, zc, sides=(-1, 1)):
    """Yellow shaft-direction arrows on the crankcase sides above the walkway, pointing +Z (to the output)."""
    for sx in sides:
        flow_arrow(m, (sx * 2.3, -1.85, zc), (sx, 0, 0), (0, 0, 1), 0.36, 0.2, S["trim"])


def joint_ports(m, z, normal):
    port(m, "L", (0, MYA, z), normal)                                                           # shaft port
    port(m, "L", (0, MCONV_Y, z), normal)                                                       # conveyor port


# ------------------------------------------------------------------------------------------- pieces

def marine_mid(style=None):
    """Middle section, 3x4x2 cells: four cylinders a bank with their crossheads, a camshaft, ports on both joint faces."""
    S = _ms(style or MARINE_STYLE)
    m, subs = Mesh(), []
    HZ = 2.5
    zs = [-HZ + MPITCH * (i + 0.5) for i in range(4)]
    m_low(m, S, (-HZ, HZ), (-HZ, HZ), (-HZ, HZ), (-HZ, HZ), legs=(-1.25, 1.25), doors=zs)
    m_banks(m, S, -HZ, HZ, True, True)
    for s in (-1, 1):
        for i, z in enumerate(zs):
            m_cylinder(m, S, s, z, subs, i)
    for z in [(u + v) / 2 for u, v in zip(zs, zs[1:])]:
        m.box(STEEL, (-0.44, 0.6, z - 0.08), (0.44, 0.95, z + 0.08))                           # cam bearings
    subs.append(("Camshaft", m_camshaft(zs, -HZ + _jg() + 0.05, HZ - _jg() - 0.05), np.eye(3), np.array([0.0, 1.05, 0.0])))
    arrows(m, S, 0.0)
    if S["st"] == "B":
        b_enclosure(m, S, -HZ, HZ, True, True, windows=zs)
    if S["st"] == "C":
        c_rugged(m, S, -HZ, HZ, True, True, cyls=zs)
        for sx in (-1, 1):
            for z in (zs[0], zs[2]):
                c_stack(m, S, sx * 3.0, z + 0.3, 0.9)
    joint_ports(m, -HZ, (0, 0, -1))
    joint_ports(m, HZ, (0, 0, 1))
    return m, subs


def _front_gear(m, S, subs, zg):
    """Gear case at z = zg (front face), torsional damper with crank pulley, belt drive (alternator, water pump),
    flyball governor. All moving parts spin about +Z, except the governor (vertical)."""
    m.bevel_box(S["body"], (-1.4, -3.0, zg), (1.4, 0.2, zg + 0.6), 0.08)
    dmp = Mesh()
    dmp.cyl(VDARK, VDARK, (0, 0, -0.35), (0, 0, 1), 0.95, 0.35, 36)
    dmp.cyl(STEEL, STEEL, (0, 0, -0.42), (0, 0, 1), 0.3, 0.1, 16)
    for k in range(8):
        a = 2 * math.pi * k / 8
        dmp.box(YELLOW, (0.85 * math.cos(a) - 0.04, 0.85 * math.sin(a) - 0.04, -0.37), (0.85 * math.cos(a) + 0.04, 0.85 * math.sin(a) + 0.04, -0.35))
    dmp.merge(pulley(0.42, 0.17, spokes=5), FLIP_X, (0, 0, -0.43))
    subs.append(("PropellerDamper", dmp, np.eye(3), np.array([0.0, MYA, zg])))
    belt(m, [((0, MYA, zg), 0.42), ((-0.82, 0.72, zg), 0.21), ((0.82, 0.72, zg), 0.24)], (0, 0, -1), 0.515, 0.035)
    for sx, rr, nm in ((-1, 0.21, "Alternator"), (1, 0.24, "WaterPump")):
        c = np.array([sx * 0.82, 0.72, zg])
        m.bevel_box(S["dark"], (sx * 0.82 - 0.24, -0.1, zg - 0.06), (sx * 0.82 + 0.24, 0.5, zg), 0.03)
        if sx < 0:
            m.cyl(S["body"], S["body"], c + [0, 0, -0.06], (0, 0, -1), 0.34, 0.24, 28)
            for z in (-0.13, -0.22):
                m.cyl(S["dark"], None, c + [0, 0, z], (0, 0, 1), 0.355, 0.035, 28)
            m.box(VDARK, c + [-0.12, 0.3, -0.26], c + [0.12, 0.42, -0.1])
        else:
            m.cyl(S["cover"], S["cover"], c + [0, 0, -0.06], (0, 0, -1), 0.26, 0.28, 24)
            m.pipe(S["dark"], [c + [0.22, 0, -0.2], c + [0.25, 0, -0.2], c + [0.25, -0.6, -0.2], c + [0.25, -0.6, 0.0]], 0.09, 0.15, 12)
        pw = pulley(rr, 0.15)
        if sx < 0:
            blades(pw, STEEL, 9, rr * 0.4, rr * 1.35, -0.08, rr * 0.4, 30, 0.012)
        subs.append(sub("Propeller" + nm, pw.transformed(FLIP_X), c + [0, 0, -0.44], (0, 0, 1)))
    gc = np.array([0.0, 0.2, zg + 0.3])
    m.cyl(S["dark"], S["dark"], gc, (0, 1, 0), 0.22, 0.16, 24)
    m.bolts_ring(STEEL, gc + [0, 0.16, 0], (0, 1, 0), 0.17, 6, 0.025)
    m.cyl(STEEL, STEEL, gc + [0, 0.16, 0], (0, 1, 0), 0.1, 0.1, 16)
    if S["st"] == "B":                                                                           # B: glass dome over it
        m.dome(GLASS, gc + [0, 0.16, 0], (0, 1, 0), 0.42, 1.05, 24, 6)
    else:
        for a in (0.8, 0.8 + 2 * math.pi / 3, 0.8 + 4 * math.pi / 3):
            q = np.array([0.4 * math.cos(a), 0, 0.4 * math.sin(a)])
            m.beam(S["dark"], gc + q + [0, 0.02, 0], gc + q + [0, 1.2, 0], 0.035)
        m.torus_arc(S["trim"], gc + [0, 1.2, 0], (0, 1, 0), (1, 0, 0), 0.4, 0.02, 2 * math.pi, 28, 6)
    subs.append(("PropellerGovernor", governor(1.0), np.column_stack([[1.0, 0, 0], [0, 0, -1.0], [0, 1.0, 0]]), gc + [0, 0.26, 0]))


def marine_front(style=None):
    """Front end, 3x4x1 cells: gear case with damper, belt drive and governor, twin turbochargers in the V, fuel
    inlet ports (bottom and both sides), control panel; joint ports at the back face."""
    S = _ms(style or MARINE_STYLE)
    m, subs = Mesh(), []
    HZ = 1.25
    d = PORT_DEPTH["L"]
    zg = -0.6                                                                                    # gear case front face
    m_low(m, S, (HZ,), (-1.05, HZ), (0.0, HZ), (-HZ, HZ))                                     # crankcase behind the gear case
    m_banks(m, S, 0.5, HZ, False, True)
    _front_gear(m, S, subs, zg)
    for sx in (-1, 1):                                                                           # port modules (side inlets)
        x0, x1 = sorted((sx * 2.85, sx * (MHX - d)))
        housing(m, (x0, -MHY + d, -1.17), (x1, MDECK - 0.32, 1.17), 0.1, S["body"], PANEL_D, faces="z")
    m.pipe(STEEL, [np.array([0, -4.2, 0.0]), np.array([0, -3.4, -0.65]), np.array([1.2, -3.2, -0.65])], 0.14, 0.35, 10)
    # turbochargers (V16 front, moved into this block), exhaust and charge-air pipes into the mains
    for s in (-1, 1):
        tc = np.array([s * 1.0, 3.6, 0.0])
        casing = S["exh"] if S["st"] == "C" else STEEL
        m.cyl(casing, casing, tc + [0, 0, -0.25], _Z, 0.72, 0.5, 32)                            # turbine casing
        m.cyl(SHINY if S["st"] != "C" else STEEL, None, tc + [0, 0, -0.9], _Z, 0.66, 0.65, 32)  # compressor housing
        m.tube(S["dark"], tc + [0, 0, -1.15], _Z, 0.5, 0.42, 0.3, 28)                          # intake bell
        m.ring(STEEL, tc + [0, 0, -1.15], _Z, 0.42, 0.56, 28)
        m.cyl(VDARK, VDARK, tc + [0, 0, -0.65], _Z, 0.42, 0.02, 24)
        if S["st"] == "C":
            m.pipe(SOOT, [tc + [0, 0.5, 0.0], tc + [0, 1.25, 0.0]], 0.26, None, 16)
            m.tube(SOOT, tc + [0, 1.25, 0.0], (0, 1, 0), 0.3, 0.24, 0.1, 16)
        elif S["st"] == "A":
            m.pipe(SOOT, [tc + [0, 0.5, 0.0], tc + [0, 1.25, 0.0]], 0.26, None, 16)             # exhaust stack
            m.cyl(STEEL, None, tc + [0, 1.25, 0.0], (0, 1, 0), 0.3, 0.08, 16)
        if S["st"] != "B":
            m.pipe(S["exh"], [_BP(s, 4.75, 1.0, 0.5), _BP(s, 4.75, 1.0, 0.0) + [0, 0.6, 0], tc + [s * 0.6, 0, 0.0]], 0.3, 0.45, 14)
        m.pipe(S["pipe"], [tc + [-s * 0.55, -0.2, -0.6], np.array([s * 0.95, 3.15, 0.35]), np.array([s * 0.95, 3.15, 0.5])], 0.24, 0.4, 14)
        tw = Mesh()
        tw.cyl(STEEL, STEEL, (0, 0, -0.05), (0, 0, 1), 0.1, 0.25, 16)
        tw.frustum(SHINY, None, None, (0, 0, 0.2), (0, 0, -1), 0.2, 0.05, 0.25, 16)
        blades(tw, SHINY, 11, 0.1, 0.4, 0.05, 0.16, 40, 0.025)
        subs.append(sub("PropellerTurbo%s" % ("L" if s < 0 else "R"), tw, tc + [0, 0, -0.95]))
    if S["st"] == "B":                                                                           # B: hood end over the turbos
        b_enclosure(m, S, -0.25, HZ, False, True, windows=())
    if S["st"] == "C":
        c_rugged(m, S, 0.5, HZ, False, True)
    # control panel on the right port module (front face) with the terminal
    cz = -1.17
    m.bevel_box(S["dark"], (2.95, -3.9, cz - 0.05), (3.55, -2.95, cz), 0.02)
    screen(m, (3.25, -3.3, cz - 0.051), (0, 0, -1), (0, 1, 0), 0.4, 0.3, 4, seed=7)
    for i, x in enumerate((3.08, 3.25, 3.42)):
        light(m, (x, -3.72, cz - 0.051), (0, 0, -1), 0.08, 0.04)
    terminal_dummy(m, "detector_terminal_1", (3.25, -3.4, cz - 0.3), (0, 0, -1))
    nameplate(m, (-3.2, -3.45, -1.171), (0, 0, -1), (0, 1, 0), 0.48, 0.34, seed=31)
    arrows(m, S, 0.65)
    port(m, "L", (0, -MHY, 0.0), (0, -1, 0))                                                    # fuel inlets
    port(m, "L", (-MHX, -3.75, 0.0), (-1, 0, 0))
    port(m, "L", (MHX, -3.75, 0.0), (1, 0, 0))
    joint_ports(m, HZ, (0, 0, 1))
    return m, subs


def marine_back(style=None):
    """Back end, 3x4x1 cells: flywheel, output shaft with its flange port at the back face, charge-air cooler with two
    fans over it; joint ports at the front face."""
    S = _ms(style or MARINE_STYLE)
    m, subs = Mesh(), []
    HZ = 1.25
    d = PORT_DEPTH["L"]
    m_low(m, S, (-HZ,), (-HZ, 0.65), (-HZ, -0.45), (-HZ, HZ), legs=(1.1,))                    # crankcase stops at the flywheel
    m_banks(m, S, -HZ, -0.5, True, False)
        # flywheel (spins about +Z), output bulkhead with the shaft port
    housing(m, (-1.2, MYA - 1.2, HZ - 0.62), (1.2, MYA + 1.2, HZ - d), 0.08, S["dark"], PANEL_D, faces="xy")
    m.bevel_box(S["dark"], (-1.0, -MHY + d, HZ - 0.7), (1.0, MYA - 1.15, HZ - 0.4), 0.06)
    m.torus_arc(S["trim"], (0, MYA, 0.0), (0, 0, 1), (1, 0, 0), 2.33, 0.03, math.pi, 32, 6)        # flywheel guard
    for sx in (-1, 1):
        m.beam(S["dark"], (sx * 2.33, MYA, 0.0), (sx * 2.33, -4.2, 0.0), 0.05)
    fw = Mesh()
    L = HZ - 0.62 - (-0.4) - 0.5
    fw.cyl(VDARK, VDARK, (0, 0, 0), (0, 0, 1), 2.25, 0.5, 48)
    fw.cyl(S["dark"], None, (0, 0, 0.05), (0, 0, 1), 2.28, 0.4, 48)
    fw.cyl(SHINY, SHINY, (0, 0, 0.5), (0, 0, 1), 0.35, L, 20)
    fw.cyl(STEEL, STEEL, (0, 0, -0.05), (0, 0, 1), 0.7, 0.6, 24)
    for k in range(24):
        a = 2 * math.pi * k / 24
        fw.box(YELLOW, (2.29 * math.cos(a) - 0.04, 2.29 * math.sin(a) - 0.04, 0.1), (2.29 * math.cos(a) + 0.04, 2.29 * math.sin(a) + 0.04, 0.4))
    for k in range(6):
        a = 2 * math.pi * k / 6
        fw.cyl(SOOT, SOOT, (1.4 * math.cos(a), 1.4 * math.sin(a), -0.01), (0, 0, 1), 0.32, 0.52, 16)
    subs.append(("PropellerFlywheel", fw, np.eye(3), np.array([0.0, MYA, -0.4])))
    # charge-air cooler over the flywheel end, two fans (they spin while running)
    housing(m, (-1.8, 1.6, -0.25), (1.8, 4.1, 0.75), 0.08, S["body"], PANEL_D, faces="xy")
    for sx in (-1, 1):
        fc = np.array([sx * 0.85, 2.85, 0.75])
        m.tube(S["dark"], fc, (0, 0, 1), 0.78, 0.7, 0.3, 32)
        m.cyl(VDARK, VDARK, fc + [0, 0, 0.02], (0, 0, 1), 0.7, 0.02, 32)
        grille_disc(m, fc + [0, 0, 0.29], (0, 0, 1), 0.72, 10)
        subs.append(sub("PropellerIntake%s" % ("L" if sx < 0 else "R"), fan_rotor(0.66, 7), fc + [0, 0, 0.17], (0, 0, 1)))
        m.cyl(S["pipe"], None, np.array([sx * 0.95, 3.15, -0.5]), _Z, 0.24, 0.27, 16)                # mains into the cooler
    if S["st"] == "B":
        b_enclosure(m, S, -HZ, -0.3, True, False, windows=())
        for sx in (-1, 1):
            light_strip(m, (sx * 1.801, 2.2, -0.2), (sx * 1.801, 2.2, 0.7), (sx, 0, 0), 0.06)
    if S["st"] == "C":
        c_rugged(m, S, -HZ, -0.5, True, False)
        for sx in (-1, 1):
            c_stack(m, S, sx * 3.0, -0.9, 1.2)
    nameplate(m, (0.0, 4.106, 0.25), (0, 1, 0), (0, 0, -1), 1.8, 0.55, lines=2, seed=32)
    for sx in (-1, 1):
        beacon(m, (sx * 1.55, 4.1, 0.0), (0, 1, 0), 0.13)
    arrows(m, S, -0.95)
    joint_ports(m, -HZ, (0, 0, -1))
    port(m, "L", (0, MYA, HZ), (0, 0, 1))                                                        # output shaft flange
    return m, subs


MARINE_PIECES = {"Front": (marine_front, (MHX, MHY, 1.25)), "Mid": (marine_mid, (MHX, MHY, 2.5)), "Back": (marine_back, (MHX, MHY, 1.25))}


# ------------------------------------------------------------------------------------------- v0.12 full V16 blocks
# Greg's ask (2026-12-22): every block is a whole working V16. "Link" V16 = two middle sections (16 cylinders) with the
# shaft + conveyor ports on both ends, so Link V16s chain front to back into longer engines. "Front End" V16 = closed
# front (gear case, turbos, fuel inlets) + 16 cylinders, ports at the back. "Back End" V16 = 16 cylinders + flywheel and
# output flange, ports at the front. Front End + Back End = a 32-cylinder engine that looks like one piece; put Link V16s
# between them for longer ones. On every joint face the shaft port is one block above the conveyor port, centred.

def _joint_coupling(m, S, z):
    """Inside one block, where two sections meet: shaft coupling and a conveyor duct instead of a pair of ports."""
    d = PORT_DEPTH["L"] + 0.02
    m.cyl(S["flange"], S["flange"], (0, MYA, z - d), _Z, 0.95, 2 * d, 36)                       # coupling flange pair
    m.cyl(STEEL, STEEL, (0, MYA, z - 0.05), _Z, 1.0, 0.1, 36)
    for k in range(10):
        a = 2 * math.pi * k / 10
        m.cyl(SHINY, SHINY, (0.82 * math.cos(a), MYA + 0.82 * math.sin(a), z - 0.12), _Z, 0.05, 0.24, 8)
    m.bevel_box(S["dark"], (-1.0, MCONV_Y - 1.0, z - d), (1.0, MCONV_Y + 1.0, z + d), 0.05)     # conveyor duct
    m.box(S["trim"], (-1.02, MCONV_Y + 0.6, z - 0.06), (1.02, MCONV_Y + 0.72, z + 0.06))



def _clip_poly(poly, axis, val, keep_less):
    """Sutherland-Hodgman: keep the part of poly (list of (pos, normal)) with p[axis] <= val (keep_less) or >= val."""
    out = []
    n = len(poly)
    for i in range(n):
        (a, na), (b, nb) = poly[i], poly[(i + 1) % n]
        da = (val - a[axis]) if keep_less else (a[axis] - val)
        db = (val - b[axis]) if keep_less else (b[axis] - val)
        if da >= 0:
            out.append((a, na))
        if (da >= 0) != (db >= 0):
            t = da / (da - db)
            out.append((a + (b - a) * t, na + (nb - na) * t))
    return out


def cut_box(m, lo, hi):
    """Cut the box lo..hi out of every surface of m (so a port recess on a block face is open, not covered by the
    wall it sits in). Triangles are split along the box planes; the parts inside the box are dropped."""
    lo, hi = np.asarray(lo, float), np.asarray(hi, float)
    # the outside of a box as 6 disjoint convex regions: each a list of (axis, value, keep_less)
    regions = [[(0, lo[0], True)], [(0, hi[0], False)],
               [(0, lo[0], False), (0, hi[0], True), (1, lo[1], True)], [(0, lo[0], False), (0, hi[0], True), (1, hi[1], False)],
               [(0, lo[0], False), (0, hi[0], True), (1, lo[1], False), (1, hi[1], True), (2, lo[2], True)],
               [(0, lo[0], False), (0, hi[0], True), (1, lo[1], False), (1, hi[1], True), (2, hi[2], False)]]
    for mat, (P, N, T) in m.parts.items():
        if not T:
            continue
        tg = m.tg.get(mat, [])
        PA = np.asarray(P, float)
        TV = PA[np.asarray(T, int)]                                     # (ntri, 3, 3)
        hit = ~(np.any(TV.max(1) <= lo + 1e-9, 1) | np.any(TV.min(1) >= hi - 1e-9, 1))
        if not hit.any():
            continue
        newT, newG = [], []
        for k, (ia, ib, ic) in enumerate(T):
            g = tg[k] if k < len(tg) else -1
            if not hit[k]:
                newT.append((ia, ib, ic)); newG.append(g)
                continue
            V = [PA[i] for i in (ia, ib, ic)]
            for reg in regions:
                poly = [(V[j], np.asarray(N[i], float)) for j, i in enumerate((ia, ib, ic))]
                for ax, val, kl in reg:
                    poly = _clip_poly(poly, ax, val, kl)
                    if len(poly) < 3:
                        break
                if len(poly) < 3:
                    continue
                for j in range(1, len(poly) - 1):
                    tri = (poly[0], poly[j], poly[j + 1])
                    if np.linalg.norm(np.cross(tri[1][0] - tri[0][0], tri[2][0] - tri[0][0])) < 1e-10:
                        continue
                    base = len(P)
                    for q, nq in tri:
                        P.append(q); N.append(nq / (np.linalg.norm(nq) or 1.0))
                    newT.append((base, base + 1, base + 2)); newG.append(g)
        T[:] = newT
        m.tg[mat] = newG
    return m


def open_joint_ports(m, z, normal_z):
    """Open the wall behind both joint ports on the face at z, so the game conveyor ports show (not a flat panel)."""
    hw = 1.08
    d = PORT_DEPTH["L"]
    za, zb = (z - 0.05, z + d - 0.008) if normal_z < 0 else (z - d + 0.008, z + 0.05)
    for py in (MYA, MCONV_Y):
        cut_box(m, (-hw, py - hw, za), (hw, py + hw, zb))

def marine_v16(kind, style=None):
    """kind: "Link" (mid+mid), "Front" (front+mid+mid), "Back" (mid+mid+back). One block, one V16 (two V8 sections)."""
    st = style or MARINE_STYLE
    S = _ms(st)
    parts = {"Link": ["Mid", "Mid"], "Front": ["Front", "Mid", "Mid"], "Back": ["Mid", "Mid", "Back"]}[kind]
    halves = [MARINE_PIECES[p][1][2] for p in parts]
    total = 2 * sum(halves)
    out, subs = Mesh(), []
    out.ports, out.dummies = [], []
    z, mid_no, joints = -total / 2, 0, []
    for name, h in zip(parts, halves):
        m, ps = MARINE_PIECES[name][0](st)
        t = np.array([0, 0, z + h])
        lo, hi = z, z + 2 * h
        out.merge(m, None, t)
        for k, p, n, l, u in m.__dict__.get("ports", []):
            q = p + t
            internal = abs(q[2] - lo) < 1e-6 and lo > -total / 2 + 1e-6 or abs(q[2] - hi) < 1e-6 and hi < total / 2 - 1e-6
            if not internal:
                out.ports.append((k, q, n, l, u))
        out.dummies += [(d[0], d[1], d[2], d[3], d[4] + t) + tuple(d[5:]) for d in m.dummies]
        for nm, sm, R, tt in ps:
            if name == "Mid":
                if nm.startswith("Piston"):
                    nm = "Piston%s%d" % (nm[6], int(nm[7:]) + 4 * mid_no)
                elif nm == "Camshaft" and mid_no:
                    nm = "Camshaft%d" % (mid_no + 1)
            subs.append((nm, sm, R, tt + t))
        if name == "Mid":
            mid_no += 1
        if hi < total / 2 - 1e-6:
            joints.append(hi)
        z = hi
    for zj in joints:
        _joint_coupling(out, S, zj)
    if kind in ("Link", "Back"):
        open_joint_ports(out, -total / 2, -1)
    if kind in ("Link", "Front"):
        open_joint_ports(out, total / 2, 1)
    return out, subs


MARINE_V16 = {"Mid": "Link", "Front": "Front", "Back": "Back"}      # block id part -> kind (ids kept from 0.11)
for _p, _k in MARINE_V16.items():
    _h = (MHX, MHY, sum(MARINE_PIECES[p][1][2] for p in {"Link": ["Mid", "Mid"], "Front": ["Front", "Mid", "Mid"],
                                                           "Back": ["Mid", "Mid", "Back"]}[_k]))
    BIG_HALF["GWMarine%sLarge" % _p] = _h
    BIG_HALF["GWMarine%sSmall" % _p] = tuple(v * 0.2 for v in _h)
    MODELS["GWMarine%sLarge" % _p] = (lambda k: lambda: _gen(lambda: marine_v16(k), False))(_k)
    MODELS["GWMarine%sSmall" % _p] = (lambda k: lambda: _gen(lambda: marine_v16(k), True))(_k)


def marine_assembly(style, mids=2):
    """front + mids x middle + back in a row along Z, with ports and moving parts, for the style previews."""
    parts = [("Front", 1.25)] + [("Mid", 2.5)] * mids + [("Back", 1.25)]
    total = sum(2 * h for _, h in parts)
    z = -total / 2
    full = Mesh()
    for name, h in parts:
        m, subs = MARINE_PIECES[name][0](style)
        finish(m)
        t = np.array([0, 0, z + h])
        full.merge(m, None, t)
        for _n, sm, R, tt in subs:
            full.merge(sm, R, R @ np.zeros(3) + tt + t)
        z += 2 * h
    return full


def marine_style_previews(out, size=1024):
    os.makedirs(out, exist_ok=True)
    paths = []
    for st in "ABC":
        full = marine_assembly(st)
        p = os.path.join(out, "style-%s.png" % st)
        render_icon(full, ICON_COLORS, size, 2).save(p)
        paths.append(p)
    return paths
