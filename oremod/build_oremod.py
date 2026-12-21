#!/usr/bin/env python3
"""Build a planet ore-override mod from ore layers.

Each layer (layers/*.json) adds one ore to a planet: its ore mapping (Start/Depth) and where the deposits go.
Layers are merged into ONE override of the planet definition, because Space Engineers keeps only one
definition per planet: two ore mods for the same planet would replace each other. To combine ore mods,
add more layer files and rebuild; each layer gets the next free ore value in the blue channel of the
*_mat.png maps, and the planet's own ores stay where they are.

usage: build_oremod.py <unpacked planet mod> <out mod dir> [--layers a.json b.json] [--diameter 120000]
The out mod must load with priority above the planet mod (it carries the whole planet definition and data files).
"""
import argparse, json, math, os, re, shutil, random
import numpy as np
from PIL import Image, ImageDraw

FACES = ["front", "back", "left", "right", "up", "down"]
N = 2048
HERE = os.path.dirname(os.path.abspath(__file__))

def tangent(i):  # pixel index -> cube tangent coordinate in [-1, 1]
    return (2.0 * (np.asarray(i, float) + 0.5) / N) - 1.0

def direction(x, y):  # face-local unit direction of pixel (x right, y down)
    u, v = tangent(x), tangent(y)
    d = np.stack([u, v, np.ones_like(u)], -1)
    return d / np.linalg.norm(d, axis=-1, keepdims=True)

def pixel_size_m(x, y, radius):  # ground size of one pixel at (x, y)
    a, b = direction(x, y), direction(x + 1, y)
    return float(np.arccos(np.clip((a * b).sum(), -1, 1)) * radius)

def disc(cx, cy, r_m, radius):
    """Pixels whose centre lies within r_m metres of pixel (cx, cy); never empty."""
    span = int(math.ceil(r_m / pixel_size_m(cx, cy, radius))) + 1
    xs, ys = np.meshgrid(np.arange(cx - span, cx + span + 1), np.arange(cy - span, cy + span + 1))
    c = direction(np.array(cx), np.array(cy))
    ang = np.arccos(np.clip((direction(xs, ys) * c).sum(-1), -1, 1)) * radius
    m = ang <= r_m
    m[span, span] = True
    return list(zip(xs[m].tolist(), ys[m].tolist()))

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("planet"); ap.add_argument("out")
    ap.add_argument("--layers", nargs="*", default=None)
    ap.add_argument("--diameter", type=float, default=120000.0)
    ap.add_argument("--version", default="0.1")
    a = ap.parse_args()
    radius = a.diameter / 2
    layers = a.layers or sorted(os.path.join(HERE, "layers", f) for f in os.listdir(os.path.join(HERE, "layers")) if f.endswith(".json"))
    sbc_path = os.path.join(a.planet, "Data", "GW_PlanetGeneratorDefinitions.sbc")
    sbc = open(sbc_path, encoding="utf-8").read()
    subtype = re.search(r"<SubtypeId>([^<]+)</SubtypeId>", sbc).group(1)
    lo, hi = (float(v) for v in re.search(r'<HillParams Min="([-\d.]+)" Max="([-\d.]+)"', sbc).groups())
    used_ore = sorted({int(v) for v in re.findall(r'<Ore Value="(\d+)"', sbc)})
    used_mat = {int(v) for v in re.findall(r'<Material Material="[^"]+" Value="(\d+)"', sbc)}
    mat_by_name = {n: int(v) for n, v in re.findall(r'<Material Material="([^"]+)" Value="(\d+)"', sbc)}
    src = os.path.join(a.planet, "Data", "PlanetDataFiles", subtype)

    hmap = {f: np.array(Image.open(os.path.join(src, f + ".png"))).astype(np.float32) for f in FACES}
    mats = {f: np.array(Image.open(os.path.join(src, f + "_mat.png")).convert("RGB")) for f in FACES}
    yy, xx = np.mgrid[0:N, 0:N]
    psize = np.arccos(np.clip((direction(xx, yy) * direction(xx + 1, yy)).sum(-1), -1, 1)) * radius
    hmin, hmax = min(h.min() for h in hmap.values()), max(h.max() for h in hmap.values())
    allh = np.concatenate([h[::8, ::8].ravel() for h in hmap.values()])

    ore_lines, mat_lines, report, wells_all = [], [], [], []
    next_ore = max(used_ore) + 1
    next_mat = max(used_mat) + 5
    for lp in layers:
        L = json.load(open(lp))
        rng = random.Random(L.get("seed", 1))
        val = next_ore; next_ore += 1
        ore_lines.append(f'      <Ore Value="{val}" Type="{L["ore"]}" Start="{L["start"]}" Depth="{L["depth"]}"/>  <!-- layer {os.path.basename(lp)} -->')
        seep = None
        if L.get("surface_seep"):
            seep = next_mat; next_mat += 5
            mat_lines.append(f'      <Material Material="{L["ore"]}" Value="{seep}" MaxDepth="3"/>  <!-- {L["name"]} seen at the surface -->')
        avoid = {mat_by_name[n] for n in L.get("avoid_surface", []) if n in mat_by_name}
        # candidate field centres, per face
        cands = []
        for f in FACES:
            h = (lo + (hi - lo) * (hmap[f] - 0) / 65535.0) * radius
            gy, gx = np.gradient(h)
            slope = np.degrees(np.arctan(np.hypot(gx, gy) / psize))
            ok = slope <= L.get("max_slope_deg", 15)
            ok &= ~np.isin(mats[f][..., 0], list(avoid))
            ore = mats[f][..., 2] > 0
            k = L.get("clear_of_other_ores_px", 3)
            if k:
                from scipy.ndimage import binary_dilation
                ore = binary_dilation(ore, iterations=k)
            ok &= ~ore
            # the lowest basins may hold water (PC water mod): keep wells above that height percentile
            ok &= hmap[f] >= np.percentile(allh, L.get("skip_lowest_percent", 0))
            m = 48; ok[:m] = ok[-m:] = False; ok[:, :m] = ok[:, -m:] = False
            ys, xs = np.nonzero(ok[::8, ::8]); ys *= 8; xs *= 8
            floor = np.percentile(allh, L.get("skip_lowest_percent", 0))
            low = 1.0 - np.clip((hmap[f][ys, xs] - floor) / max(1.0, hmax - floor), 0, 1)
            w = low ** 3 if L.get("prefer_low_ground", True) else np.ones_like(low)
            cands += [(float(wi), f, int(x), int(y)) for wi, x, y in zip(w, xs, ys)]
            mats[f + "_ok"] = ok
        tot = sum(c[0] for c in cands)
        fields = []
        tries = 0
        while len(fields) < L["fields"] and tries < 20000:
            tries += 1
            r = rng.random() * tot
            for c in cands:
                r -= c[0]
                if r <= 0: break
            _, f, x, y = c
            d = direction(np.array(x), np.array(y))
            if any(g[0] == f and math.acos(min(1, float((direction(np.array(g[1]), np.array(g[2])) * d).sum()))) * radius < L["field_spacing_m"] for g in fields):
                continue
            fields.append((f, x, y))
        for fi, (f, x, y) in enumerate(fields):
            n = rng.randint(*L["wells_per_field"])
            wells = [(x, y)]
            for _ in range(200):
                if len(wells) >= n: break
                px = psize[y, x]
                bx, by = rng.choice(wells)
                dist = rng.uniform(*L["well_spacing_m"]) / px
                ang = rng.uniform(0, 2 * math.pi)
                nx, ny = int(round(bx + dist * math.cos(ang))), int(round(by + dist * math.sin(ang)))
                if not (0 <= nx < N and 0 <= ny < N) or not mats[f + "_ok"][ny, nx]: continue
                if min(math.hypot(nx - wx, ny - wy) * px for wx, wy in wells) < L["well_spacing_m"][0]: continue
                wells.append((nx, ny))
            for wx, wy in wells:
                for qx, qy in disc(wx, wy, L["well_radius_m"], radius):
                    mats[f][qy, qx, 2] = val
                    if seep: mats[f][qy, qx, 0] = seep
                wells_all.append((L["name"], f"field {fi + 1}", f, wx, wy, round(psize[wy, wx], 1)))
        report.append(f'{L["name"]}: ore value {val}, {L["ore"]} Start {L["start"]} m Depth {L["depth"]} m, surface material {seep}, {len(fields)} fields, {sum(1 for w in wells_all if w[0] == L["name"])} wells')

    # write the mod
    if os.path.exists(a.out): shutil.rmtree(a.out)
    dst = os.path.join(a.out, "Data", "PlanetDataFiles", subtype); os.makedirs(dst)
    for f in FACES:
        shutil.copy(os.path.join(src, f + ".png"), dst)
        Image.fromarray(mats[f]).save(os.path.join(dst, f + "_mat.png"))
    sbc = sbc.replace("    </OreMappings>", "\n".join(ore_lines) + "\n    </OreMappings>", 1)
    if mat_lines:
        sbc = sbc.replace("    </CustomMaterialTable>", "\n".join(mat_lines) + "\n    </CustomMaterialTable>", 1)
    open(os.path.join(a.out, "Data", "GW_PlanetGeneratorDefinitions.sbc"), "w", encoding="utf-8").write(sbc)
    open(os.path.join(a.out, "metadata.mod"), "w").write(f'<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>{a.version}</ModVersion>\n</ModMetadata>\n')
    with open(os.path.join(a.out, "..", "wells.csv"), "w") as w:
        w.write("ore,field,face,x,y,pixel_m\n")
        for r in wells_all: w.write(",".join(map(str, r)) + "\n")
    # preview: cube cross, height shaded, wells in red
    cell = 512; img = Image.new("RGB", (cell * 4, cell * 3), (16, 14, 12)); d = ImageDraw.Draw(img)
    pos = {"up": (1, 0), "left": (0, 1), "front": (1, 1), "right": (2, 1), "back": (3, 1), "down": (1, 2)}
    for f, (cx, cy) in pos.items():
        g = ((hmap[f] - hmin) / max(1.0, hmax - hmin) * 200 + 30).astype(np.uint8)
        tile = Image.fromarray(np.stack([g, g * 0.95, g * 0.85], -1).astype(np.uint8)).resize((cell, cell))
        img.paste(tile, (cx * cell, cy * cell)); d.text((cx * cell + 8, cy * cell + 6), f, fill=(255, 220, 120))
        for r in wells_all:
            if r[2] == f:
                x, y = cx * cell + r[3] * cell / N, cy * cell + r[4] * cell / N
                d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=(230, 40, 30), outline=(0, 0, 0))
    img.save(os.path.join(a.out, "..", "ore-preview.png"))
    print("\n".join(report))
    print("pixel size at face centre %.1f m, corner %.1f m" % (psize[N // 2, N // 2], psize[2, 2]))

if __name__ == "__main__":
    main()
