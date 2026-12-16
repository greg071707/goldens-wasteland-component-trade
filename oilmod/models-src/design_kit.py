# GW Oil Industry v0.8 detail kit. Executed from design_v4.py (shares design.py's globals: Mesh, materials, helpers).
# Space Engineers style: plated housings with dark seams and chamfered panels, bolt heads, hatches, junction boxes with
# conduit, dial gauges, light strips, warning signs, hydraulic actuators, flanged joints. All geometry, no decal
# textures (decal atlases show random symbols with our planar UVs).

KIT = {"scale": 1.0}          # final scale of the model being built (0.2 while a large design is shrunk for small grid)
WHITE = "PlasticWhite"
MATTE = "BlackMattePlastic"


def tiny(size):
    """True when a detail of this size (design units) would end up under ~1 cm in game: skip it."""
    return size * KIT["scale"] < 0.012


def _v(x):
    return np.asarray(x, float)


def _unit(x):
    x = _v(x)
    return x / np.linalg.norm(x)


def panel_grid(m, ctr, u, w, n, A, B, mat=None, seam=VDARK, target=1.25, bolts=True):
    """Face plating: a grid of chamfered plates with dark V-seams between them.
    ctr = centre of the area on the face, A, B = half sizes along u, w, n = face normal. Plates stand 8 mm proud."""
    mat = mat or PANEL
    if A <= 0.03 or B <= 0.03:
        return m
    ctr, u, w, n = (_v(x) for x in (ctr, u, w, n))
    na = max(1, int(round(2 * A / target)))
    nb = max(1, int(round(2 * B / target)))
    g = min(0.035, max(0.006, 0.06 * min(A, B))) if na * nb > 1 else 0.0
    if g:
        m.obox(seam, ctr - n * 0.0015, u * A, w * B, n * 0.0045)
    pa = (2 * A - (na - 1) * g) / na
    pb = (2 * B - (nb - 1) * g) / nb
    bev = min(0.012, 0.15 * min(pa, pb))
    for i in range(na):
        for j in range(nb):
            c = ctr + u * (-A + pa / 2 + i * (pa + g)) + w * (-B + pb / 2 + j * (pb + g))
            m.slab(mat, c, u, w, n, pa / 2, pb / 2, 0.012, bev, -0.004)
            if bolts and min(pa, pb) > 0.7 and not tiny(0.03):
                for su in (-1, 1):
                    for sw in (-1, 1):
                        p = c + u * su * (pa / 2 - 0.07) + w * sw * (pb / 2 - 0.07) + n * 0.007
                        m.cyl(STEEL, STEEL, p, n, 0.022, 0.012, 6, smooth=False)
    return m


def _face_tokens(faces):
    out = []
    for tok in re.findall(r"[+-]?[xyz]", faces):
        k = "xyz".index(tok[-1])
        out += [(k, s) for s in ((1, -1) if len(tok) == 1 else ((1,) if tok[0] == "+" else (-1,)))]
    return out


def housing(m, mn, mx, bev, mat=PAINT, panel=PANEL, faces="xyz", margin=None, target=1.25, bolts=True, trim=None):
    """Bevelled box plated on the chosen faces (e.g. "xyz", "x+y", "-z") with a grid of chamfered panels and dark
    seams. trim: material for dark corner trims over the four edges along Y."""
    mn, mx = np.asarray(mn, float), np.asarray(mx, float)
    m.bevel_box(mat, mn, mx, bev)
    size = mx - mn
    mg = margin if margin is not None else bev * 1.4
    for k, sgn in _face_tokens(faces):
        a, b = [j for j in range(3) if j != k]
        if size[a] < mg * 3 or size[b] < mg * 3:
            continue
        c = (mn + mx) / 2
        c[k] = mx[k] if sgn > 0 else mn[k]
        n = np.zeros(3); n[k] = sgn
        u = np.zeros(3); u[a] = 1.0
        w = np.zeros(3); w[b] = 1.0
        panel_grid(m, c, u, w, n, size[a] / 2 - mg, size[b] / 2 - mg, panel, target=target, bolts=bolts)
    if trim:
        edge_trims(m, mn, mx, bev, trim)
    return m


def edge_trims(m, mn, mx, bev, mat=VDARK):
    """Dark trims over the four chamfered edges of a bevel_box that run along Y (the SE corner-post look)."""
    if bev < 0.02:
        return m
    h = (mx[1] - mn[1]) / 2 - bev * 1.2
    if h <= 0:
        return m
    yc = (mn[1] + mx[1]) / 2
    for sx in (-1, 1):
        for sz in (-1, 1):
            x = mx[0] if sx > 0 else mn[0]
            z = mx[2] if sz > 0 else mn[2]
            n = _unit((sx, 0, sz))
            u = _unit((sz, 0, -sx))
            c = np.array([x - sx * bev / 2, yc, z - sz * bev / 2])
            m.slab(mat, c, u, np.array([0, 1.0, 0]), n, bev * 0.62, h, bev * 0.18, bev * 0.12, -bev * 0.05)
    return m


def screws(m, ctr, u, w, n, hw, hh, r, inset=None):
    """Four screw heads at the corners of a rectangle on a face."""
    if tiny(r * 2):
        return m
    inset = r * 2.2 if inset is None else inset
    for su in (-1, 1):
        for sw in (-1, 1):
            m.cyl(STEEL, STEEL, _v(ctr) + u * su * (hw - inset) + w * sw * (hh - inset), n, r, r * 0.55, 6, smooth=False)
    return m


def hatch(m, ctr, normal, up=None, w=0.8, h=1.0, mat=None, hinge=-1):
    """Bolted access hatch: dark rim, chamfered door, hinge barrels on one side, pull handle on the other."""
    u, v, n = frame_axes(normal, up)
    ctr = _v(ctr)
    mat = mat or SCR
    s = min(w, h)
    fr = s * 0.07
    m.slab(VDARK, ctr, u, v, n, w / 2 + fr, h / 2 + fr, s * 0.03, fr * 0.4, -s * 0.01)
    m.slab(mat, ctr, u, v, n, w / 2, h / 2, s * 0.045, s * 0.03, 0.0)
    top = ctr + n * s * 0.045
    for sy in (-1, 1):
        p = ctr + u * hinge * (w / 2 + fr * 0.2) + v * sy * h * 0.3 + n * s * 0.03
        m.cyl(DARK, DARK, p - v * h * 0.08, v, fr * 0.42, h * 0.16, 8)
    hp = top - u * hinge * (w / 2 - fr * 1.8)
    hl = min(h * 0.16, s * 0.3)
    m.beam(STEEL, hp - v * hl + n * s * 0.08, hp + v * hl + n * s * 0.08, fr * 0.38)
    for sy in (-1, 1):
        m.beam(STEEL, hp + v * sy * hl, hp + v * sy * hl + n * s * 0.08, fr * 0.32)
    screws(m, top, u, v, n, w / 2, h / 2, fr * 0.28, fr * 1.1)
    return m


def gauge2(m, ctr, normal, r, up=None):
    """Dial gauge: dark case, chrome bezel, white dial with ticks and a dark needle."""
    u, v, n = frame_axes(normal, up)
    ctr = _v(ctr)
    m.cyl(DARK, DARK, ctr, n, r * 1.02, r * 0.35, 16)
    m.torus_arc(CHROME, ctr + n * r * 0.36, n, u, r * 0.94, r * 0.09, 2 * math.pi, 16, 6)
    m.cyl(WHITE, WHITE, ctr + n * r * 0.3, n, r * 0.87, r * 0.07, 16)
    f = ctr + n * r * 0.37
    if not tiny(r * 0.15):
        for k in range(7):
            a = math.radians(225 - 45 * k)
            d = u * math.cos(a) + v * math.sin(a)
            m.obox(VDARK, f + d * r * 0.72, d * r * 0.1, np.cross(n, d) * r * 0.025, n * r * 0.01)
    a = math.radians(70)
    d = u * math.cos(a) + v * math.sin(a)
    m.obox(MATTE, f + d * r * 0.3 + n * r * 0.01, d * r * 0.38, np.cross(n, d) * r * 0.04, n * r * 0.015)
    m.cyl(MATTE, MATTE, f, n, r * 0.09, r * 0.05, 8)
    return m


def jbox(m, ctr, normal, up=None, w=0.4, h=0.5, d=0.15, mat=DARK, to=None, r=None, label=True):
    """Electrical junction box with lid seam, screws, cable gland at the bottom and an optional conduit to `to`."""
    u, v, n = frame_axes(normal, up)
    ctr = _v(ctr)
    m.bevel_obox(mat, ctr + n * d / 2, u * w / 2, v * h / 2, n * d / 2, min(w, h, d) * 0.15)
    m.obox(VDARK, ctr + n * d * 0.72, u * (w / 2 + d * 0.015), v * (h / 2 + d * 0.015), n * d * 0.03)
    screws(m, ctr + n * d, u, v, n, w / 2, h / 2, min(w, h) * 0.035)
    if label and not tiny(w * 0.3):
        m.obox(YELLOW, ctr + n * (d + 0.002) + v * h * 0.18, u * w * 0.3, v * h * 0.07, n * 0.003)
        m.obox(VDARK, ctr + n * (d + 0.004) + v * h * 0.18, u * w * 0.22, v * h * 0.018, n * 0.002)
    r = r or min(w, d) * 0.16
    g = ctr + n * d * 0.5 - v * h / 2
    m.cyl(STEEL, STEEL, g, -v, r * 1.35, r * 1.2, 8)
    if to is not None:
        pts = [g - v * r * 1.2] + [_v(p) for p in (to if isinstance(to[0], (list, tuple, np.ndarray)) else [to])]
        conduit(m, pts, r)
    return m


def conduit(m, pts, r, mat=DARK, every=0.9, clamp=STEEL):
    """Cable conduit through points with clamp bands along straight runs."""
    pts = [_v(p) for p in pts]
    m.pipe(mat, pts, r, r * 3.0, 8)
    if tiny(r * 2):
        return m
    for a, b in zip(pts, pts[1:]):
        L = np.linalg.norm(b - a)
        if L < every * 0.8:
            continue
        d = (b - a) / L
        k = int(L / every)
        for i in range(1, k + 1):
            p = a + d * (L * i / (k + 1))
            m.cyl(clamp, clamp, p - d * r * 0.6, d, r * 1.35, r * 1.2, 8)
    return m


def light_strip(m, a, b, normal, w, mat=EMIS):
    """Emissive strip in a dark channel from a to b, standing on a face with the given normal."""
    a, b = _v(a), _v(b)
    n = _unit(normal)
    L = np.linalg.norm(b - a)
    d = (b - a) / L
    s = np.cross(n, d)
    m.obox(VDARK, (a + b) / 2 + n * w * 0.1, d * (L / 2 + w * 0.4), s * w * 0.9, n * w * 0.25)
    m.obox(mat, (a + b) / 2 + n * w * 0.36, d * L / 2, s * w * 0.45, n * w * 0.04)
    return m


def nameplate(m, ctr, normal, up=None, w=0.6, h=0.25, mat=None, lines=3, seed=0):
    """Riveted maker's plate: chamfered plate, yellow logo block, raised text lines, corner rivets."""
    u, v, n = frame_axes(normal, up)
    ctr = _v(ctr)
    mat = mat or SCR_D
    t = h * 0.06
    m.slab(mat, ctr, u, v, n, w / 2, h / 2, t, t * 0.8, -t * 0.3)
    top = ctr + n * t * 0.7
    m.obox(YELLOW, top - u * (w / 2 - h * 0.32), u * h * 0.22, v * h * 0.3, n * t * 0.35)
    rng = np.random.default_rng(seed)
    x0, x1 = -w / 2 + h * 0.65, w / 2 - h * 0.15
    for i in range(lines):
        y = h * 0.28 - i * (h * 0.56 / max(1, lines - 1)) if lines > 1 else 0.0
        L = (x1 - x0) * (rng.uniform(0.55, 0.95) if i else 1.0)
        m.obox(WHITE if i == 0 else STEEL, top + u * (x0 + L / 2) + v * y, u * L / 2, v * h * (0.06 if i == 0 else 0.04), n * t * 0.3)
    screws(m, top, u, v, n, w / 2, h / 2, h * 0.05, h * 0.1)
    return m


def warning_sign(m, ctr, normal, up=None, size=0.4, icon="bolt"):
    """Yellow warning triangle with a black border and a black icon (bolt = high voltage, flame, hot = wavy lines,
    "!" = general). Pure geometry, so it can't come out upside down."""
    u, v, n = frame_axes(normal, up)
    ctr = _v(ctr)
    t = size * 0.03
    r = size * 0.55
    corners = [ctr + (u * math.cos(a) + v * math.sin(a)) * r for a in (math.pi / 2, math.pi * 7 / 6, -math.pi / 6)]
    m.hull(YELLOW, [c + n * z for c in corners for z in (0.0, t)])
    top = n * t
    for i in range(3):
        a, b = corners[i], corners[(i + 1) % 3]
        mid = (a + b) / 2
        inward = _unit(ctr - mid)
        m.beam(VDARK, a + (ctr - a) * 0.1 + top, b + (ctr - b) * 0.1 + top, size * 0.06, t * 0.8, n)
    c = ctr - v * r * 0.12 + top
    bw = size * 0.05
    if icon == "!":
        m.beam(VDARK, c + v * r * 0.4, c - v * r * 0.05, bw, t * 0.8, n)
        m.beam(VDARK, c - v * r * 0.18, c - v * r * 0.26, bw, t * 0.8, n)
    elif icon == "flame":
        pts = [c + v * r * 0.45, c - u * r * 0.22 - v * r * 0.1, c - u * r * 0.12 - v * r * 0.3, c + u * r * 0.12 - v * r * 0.3,
               c + u * r * 0.22 - v * r * 0.1]
        m.hull(VDARK, [p + n * z for p in pts for z in (0.0, t * 0.8)])
    elif icon == "hot":
        for x in (-0.18, 0.0, 0.18):
            p = [c + u * r * x + v * r * y + u * r * 0.06 * math.sin(y * 9) for y in np.linspace(-0.3, 0.4, 5)]
            for a, b in zip(p, p[1:]):
                m.beam(VDARK, a, b, bw * 0.7, t * 0.8, n)
    else:   # bolt
        p = [c + v * r * 0.45 + u * r * 0.1, c - u * r * 0.1 + v * r * 0.02, c + u * r * 0.1 + v * r * 0.0, c - v * r * 0.32 - u * r * 0.08]
        for a, b in zip(p, p[1:]):
            m.beam(VDARK, a, b, bw, t * 0.8, n)
    return m


def hazard_ring(m, ctr, axis, r, width, n=16):
    """Yellow/black segmented band round a cylinder of radius r (starting at ctr, along axis)."""
    for i in range(n):
        a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        m.frustum(YELLOW if i % 2 == 0 else VDARK, None, None, ctr, axis, r, r, width, 4, True, a0, a1)
    return m


def beacon(m, ctr, normal, r):
    """Warning beacon: dark base, emissive lens and a three-bar guard."""
    n = _unit(normal)
    ctr = _v(ctr)
    u, v, _ = frame_axes(n)
    m.ccyl(DARK, DARK, ctr, n, r * 1.25, r * 0.5, r * 0.12, 16)
    m.cyl(EMIS, None, ctr + n * r * 0.5, n, r * 0.8, r * 0.7, 16)
    m.dome(EMIS, ctr + n * r * 1.2, n, r * 0.8, r * 0.55, 16, 4)
    if not tiny(r * 0.2):
        for k in range(3):
            a = 2 * math.pi * k / 3
            d = u * math.cos(a) + v * math.sin(a)
            m.beam(DARK, ctr + d * r * 1.0 + n * r * 0.5, ctr + d * r * 1.0 + n * r * 1.85, r * 0.1)
        m.torus_arc(DARK, ctr + n * r * 1.85, n, u, r * 1.0, r * 0.06, 2 * math.pi, 16, 6)
    return m


def lift_lug(m, ctr, normal, along, size):
    """Lifting eye welded on a pad."""
    n, a = _unit(normal), _unit(along)
    ctr = _v(ctr)
    s = np.cross(n, a)
    m.slab(DARK, ctr, a, s, n, size * 0.7, size * 0.45, size * 0.12, size * 0.06, -size * 0.02)
    m.obox(DARK, ctr + n * size * 0.45, a * size * 0.45, s * size * 0.12, n * size * 0.35)
    m.torus_arc(STEEL, ctr + n * size * 0.62, s, a, size * 0.32, size * 0.08, 2 * math.pi, 12, 6)
    return m


def actuator(m, a, b, r, mat=DARK):
    """Hydraulic actuator from a to b: barrel, chrome rod, clevis eyes and a hose loop."""
    a, b = _v(a), _v(b)
    L = np.linalg.norm(b - a)
    d = (b - a) / L
    up = np.array([0, 1.0, 0]) if abs(d[1]) < 0.9 else np.array([1.0, 0, 0])
    s = _unit(np.cross(d, up))
    m.ccyl(mat, mat, a + d * r * 0.8, d, r, L * 0.55, r * 0.2, 12)
    m.cyl(CHROME, CHROME, a + d * (r * 0.8 + L * 0.55), d, r * 0.45, L * 0.45 - r * 1.6, 10)
    for p, dd in ((a, d), (b, -d)):
        m.obox(DARK, p + dd * r * 0.4, dd * r * 0.45, s * r * 0.35, np.cross(dd, s) * r * 0.7)
        m.cyl(STEEL, STEEL, p + dd * r * 0.4 - s * r * 0.55, s, r * 0.3, r * 1.1, 8)
    if not tiny(r * 0.3):
        h0 = a + d * (r * 0.8 + L * 0.1) + np.cross(d, s) * r
        h1 = a + d * (r * 0.8 + L * 0.48) + np.cross(d, s) * r
        m.pipe(RUBBER, [h0, h0 + np.cross(d, s) * r * 0.6, h1 + np.cross(d, s) * r * 0.6, h1], r * 0.18, r * 0.4, 6)
    return m


def flange(m, ctr, axis, r, mat=DARK, n=8):
    """Bolted pipe flange pair at ctr round a pipe of radius r."""
    a = _unit(axis)
    ctr = _v(ctr)
    m.ccyl(mat, mat, ctr - a * r * 0.32, a, r * 1.75, r * 0.3, r * 0.06, 16)
    m.ccyl(mat, mat, ctr + a * r * 0.02, a, r * 1.75, r * 0.3, r * 0.06, 16)
    if not tiny(r * 0.25):
        m.bolts_ring(STEEL, ctr + a * r * 0.32, a, r * 1.45, n, r * 0.16)
    return m


def gusset(m, mat, p0, p1, p2, t):
    """Triangular stiffener plate through three points, thickness t."""
    p0, p1, p2 = _v(p0), _v(p1), _v(p2)
    n = _unit(np.cross(p1 - p0, p2 - p0))
    return m.hull(mat, [p + n * s * t / 2 for p in (p0, p1, p2) for s in (-1, 1)])


def screen(m, ctr, normal, up=None, w=0.5, h=0.3, bars=4, seed=1):
    """Status display: dark bezel, black face, emissive bar-graph readout and a white header line."""
    u, v, n = frame_axes(normal, up)
    ctr = _v(ctr)
    t = min(w, h) * 0.06
    m.slab(DARK, ctr, u, v, n, w / 2, h / 2, t, t * 0.6, -t * 0.4)
    f = ctr + n * t * 0.6
    m.obox(MATTE, f, u * (w / 2 - t * 1.2), v * (h / 2 - t * 1.2), n * t * 0.1)
    rng = np.random.default_rng(seed)
    iw = w - t * 4
    m.obox(WHITE, f + n * t * 0.15 + v * (h / 2 - t * 2.6) - u * (iw / 2 - iw * 0.2), u * iw * 0.2, v * h * 0.035, n * t * 0.06)
    bw = iw / bars * 0.6
    for i in range(bars):
        bh = (h - t * 7) * rng.uniform(0.35, 1.0)
        x = -iw / 2 + iw / bars * (i + 0.5)
        m.obox(EMIS, f + n * t * 0.15 + u * x - v * (h / 2 - t * 1.8 - bh / 2), u * bw / 2, v * bh / 2, n * t * 0.06)
    return m


def vent(m, ctr, normal, up=None, w=0.6, h=0.4, n=5, mat=DARK):
    """Recessed vent: frame, dark well and round bars."""
    u, v, nn = frame_axes(normal, up)
    ctr = _v(ctr)
    t = min(w, h) * 0.1
    for sg in (-1, 1):
        m.obox(mat, ctr + v * sg * (h / 2 - t / 2) + nn * t * 0.3, u * w / 2, v * t / 2, nn * t * 0.4)
        m.obox(mat, ctr + u * sg * (w / 2 - t / 2) + nn * t * 0.3, u * t / 2, v * (h / 2 - t), nn * t * 0.4)
    m.obox(SOOT, ctr - nn * t * 0.15, u * (w / 2 - t), v * (h / 2 - t), nn * t * 0.08)
    for i in range(n):
        y = -h / 2 + t + (h - 2 * t) * (i + 0.5) / n
        m.cyl(STEEL, None, ctr + v * y - u * (w / 2 - t) + nn * t * 0.15, u, (h - 2 * t) / n * 0.32, w - 2 * t, 8)
    return m


def rivets(m, a, b, normal, n, r):
    """Row of rivet heads from a to b on a face."""
    if tiny(r * 2):
        return m
    a, b = _v(a), _v(b)
    nn = _unit(normal)
    for i in range(n):
        p = a + (b - a) * (i / max(1, n - 1))
        m.dome(STEEL, p, nn, r, r * 0.6, 6, 2)
    return m


def grab_rail(m, a, b, normal, r, standoff=None, mat=YELLOW):
    """Handrail from a to b, held off the face by two posts."""
    a, b = _v(a), _v(b)
    n = _unit(normal)
    so = standoff or r * 5
    m.pipe(mat, [a, a + n * so, b + n * so, b], r, r * 2.2, 8)
    for p in (a, b):
        m.cyl(DARK, DARK, p - n * r * 0.3, n, r * 1.8, r * 0.6, 8)
    return m


def cable_bundle(m, pts, r, k=3, mat=RUBBER, spread=None):
    """k parallel cables through the same path (offset sideways in the plane of the first bend)."""
    pts = [_v(p) for p in pts]
    d0 = _unit(pts[1] - pts[0])
    side = np.cross(d0, [0, 1.0, 0]) if abs(d0[1]) < 0.9 else np.cross(d0, [1.0, 0, 0])
    side = _unit(side)
    spread = spread or r * 2.4
    for i in range(k):
        off = side * (i - (k - 1) / 2) * spread
        m.pipe(mat, [p + off for p in pts], r, r * 3 + abs(i - (k - 1) / 2) * spread, 6)
    return m


def i_section(m, a, b, h, mat=DARK, up=(0, 1, 0)):
    """Small I-beam from a to b (web along `up`), used for frames and pipe supports."""
    return i_beam(m, a, b, h, mat, up)


def gauge(m, at, facing, r):          # noqa: F811  every model's gauges become proper dials
    return gauge2(m, at, facing, r)


def valve(m, at, pipe_axis, r, wheel_axis=(0, 1, 0)):   # noqa: F811
    """Gate valve: flanged body, bonnet, stem and handwheel."""
    at = _v(at)
    a = _unit(pipe_axis)
    wa = _unit(wheel_axis)
    m.ccyl(DARK, DARK, at - a * r * 1.3, a, r * 1.5, r * 2.6, r * 0.25, 12)
    for sg in (-1, 1):
        m.ccyl(DARK, DARK, at + a * sg * r * 1.3 - a * r * 0.15, a, r * 1.85, r * 0.3, r * 0.06, 12)
        if not tiny(r * 0.3):
            m.bolts_ring(STEEL, at + a * sg * r * 1.3 - a * r * 0.15 * (1 - sg), a * sg, r * 1.55, 6, r * 0.16)
    m.ccyl(SCR_D, SCR_D, at, wa, r * 0.9, r * 1.6, r * 0.15, 10)
    m.cyl(STEEL, None, at + wa * r * 1.6, wa, r * 0.25, r * 1.4, 8)
    m.handwheel(YELLOW, at + wa * r * 3.0, wa, r * 1.6)
    return m
