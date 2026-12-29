# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Gives the Ballast Tanks their own models and adds the country looks (see ../MODELS.md).

    python3 ../models-src/design.py <tmp> --icons <icons> -j 4      (renders the icons)
    python3 make_tank_looks.py <icons folder>                       (icons and block files)
    python3 make_tank_looks.py --data-only                          (only the block files, no Pillow needed)

The four tanks of 1.0 to 1.3 (Data/GW_BallastTank.sbc and Data/GW_WaterBlocks_Generated.sbc) keep their ids, sizes, mount
points, parts and lift; only their models and icons change. Every country tank in Data/GW_BallastTank_Countries.sbc is a
copy of the plain tank of its size with another id, name, model and icon, so no look is stronger than another. GwWater
reads the lift from the id: GW_BallastTank_<country>_<L|S><1|3>.
"""
import copy
import os
import re
import sys
import xml.etree.ElementTree as ET

HERE = os.path.dirname(os.path.abspath(__file__))
MOD = os.path.join(HERE, "..", "mod")
DATA = os.path.join(MOD, "Data")
XSI = "{http://www.w3.org/2001/XMLSchema-instance}type"
ET.register_namespace("xsi", "http://www.w3.org/2001/XMLSchema-instance")
# key, name, what the look is taken from (one sentence for the player)
LOOKS = [
    ("DE", "Germany (Type VII)", "Looks like a German Type VII U-boat: round pressure hull, saddle tanks on the sides, narrow planked deck."),
    ("US", "USA (Fleet Boat)", "Looks like an American fleet submarine: full round double hull, wide planked deck with half round drain holes."),
    ("UK", "Britain (T Class)", "Looks like a British T class submarine: riveted saddle tanks, valve wheels, tall narrow casing."),
    ("SU", "Soviet Union (Double Hull)", "Looks like a Soviet double hull submarine: smooth hull covered in black rubber tiles, some fallen off."),
    ("JP", "Japan (I-400)", "Looks like the Japanese I-400: two pressure hulls side by side and a black coat below the waterline."),
    ("NL", "Netherlands (Dolfijn)", "Looks like the Dutch Dolfijn: three pressure hulls in a triangle."),
]
BASE = {"L1": "GW_BallastTankLarge", "L3": "GW_BallastTank3x3Large", "S1": "GW_BallastTankSmall", "S3": "GW_BallastTank3x3Small"}
TAGS = ("L1", "L3", "S1", "S3")
ICON = "Textures\\GUI\\Icons\\%s.dds"


def model_xml(key, tag, pad="      "):
    m = "GW_Ballast_%s_%s" % (key, tag)
    return ("<Model>Models\\%s.mwm</Model>" % m,
            '<BuildProgressModels>\n%s  <Model BuildPercentUpperBound="0.50" File="Models\\%s_C1.mwm" />\n'
            '%s  <Model BuildPercentUpperBound="1.00" File="Models\\%s_C2.mwm" />\n%s</BuildProgressModels>' % (pad, m, pad, m, pad))


def sub1(pattern, new, text):
    out, n = re.subn(pattern, lambda _: new, text, count=1, flags=re.S)
    if n != 1:
        sys.exit("not found: " + pattern)
    return out


def patch_plain():
    """New models and icons for the four plain tanks, everything else in the files stays as it is."""
    for name in ("GW_BallastTank.sbc", "GW_WaterBlocks_Generated.sbc"):
        path = os.path.join(DATA, name)
        s = open(path, encoding="utf-8", newline="").read()
        parts = re.split(r"(?=<Definition xsi:type=)", s)
        for i, p in enumerate(parts):
            for tag, sub in BASE.items():
                if "<SubtypeId>%s</SubtypeId>" % sub in p.split("</Id>")[0]:
                    model, stages = model_xml("Std", tag)
                    p = sub1(r"<Model>Models[^<]*</Model>", model, p)
                    p = sub1(r"<BuildProgressModels>.*?</BuildProgressModels>", stages, p)
                    p = sub1(r"<Icon>[^<]*</Icon>", "<Icon>%s</Icon>" % (ICON % sub), p)
                    parts[i] = p
        s = "".join(parts)
        if name == "GW_BallastTank.sbc":
            ids = [i for i, _, _ in blocks()]
            rows = "".join('        <Block Type="MyObjectBuilder_SpaceBall" Subtype="%s" />\n' % i for i in ids)
            s = sub1(r"<Blocks>.*?</Blocks>", "<Blocks>\n%s      </Blocks>" % rows, s)
            s = re.sub(r" *<string>SpaceBall/[^<]*</string>\n", "", s)
            s = sub1(r"<ItemIds>\n", "<ItemIds>\n" + "".join("        <string>SpaceBall/%s</string>\n" % i for i in ids), s)
            s = sub1(r"(?<=GW_BallastTankGroup\" />)\s*<Icon>[^<]*</Icon>", "\n      <Icon>%s</Icon>" % (ICON % "GW_BallastTankGroup"), s)
        open(path, "w", encoding="utf-8", newline="").write(s)


def blocks():
    """(id, look, size tag) in the order of the build menu: a grid's plain tanks first, then each country."""
    for g in "LS":
        for key in ["Std"] + [k[0] for k in LOOKS]:
            for n in "13":
                yield (BASE[g + n] if key == "Std" else "GW_BallastTank_%s_%s%s" % (key, g, n)), key, g + n


def countries():
    base = {}
    for name in ("GW_BallastTank.sbc", "GW_WaterBlocks_Generated.sbc"):
        for d in ET.parse(os.path.join(DATA, name)).getroot().iter("Definition"):
            base[d.findtext("Id/SubtypeId")] = d
    root = ET.Element("Definitions")
    cubes = ET.SubElement(root, "CubeBlocks")
    info = {k: (n, t) for k, n, t in LOOKS}
    for sub, key, tag in blocks():
        if key == "Std":
            continue
        d = copy.deepcopy(base[BASE[tag]])
        d.find("Id/SubtypeId").text = sub
        d.find("DisplayName").text = "Ballast Tank%s, %s" % (" 3x3x3" if tag[1] == "3" else "", info[key][0])
        d.find("Description").text = info[key][1] + " Works exactly like the plain tank of this size. " + d.findtext("Description")
        d.find("Icon").text = ICON % sub
        d.find("Model").text = "Models\\GW_Ballast_%s_%s.mwm" % (key, tag)
        for i, m in enumerate(d.findall("BuildProgressModels/Model")):
            m.set("File", "Models\\GW_Ballast_%s_%s_C%d.mwm" % (key, tag, i + 1))
        d.find("BlockPairName").text = "GW_BallastTank_%s_%s" % (key, tag[1])
        cubes.append(d)
    ET.indent(root, "  ")
    with open(os.path.join(DATA, "GW_BallastTank_Countries.sbc"), "w", encoding="utf-8") as f:
        f.write('<?xml version="1.0" encoding="utf-8"?>\n<!-- Written by gwballast/tools/make_tank_looks.py. Do not edit by hand. -->\n')
        f.write(ET.tostring(root, encoding="unicode") + "\n")
    return len(cubes)


def icons(src):
    from PIL import Image, ImageDraw, ImageFont

    def font(size):
        return ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", size)

    def save(im, name):
        """DXT5. Nearly clear edge pixels take the colour of the solid ones, else they show as odd coloured dots."""
        import numpy as np
        from scipy.ndimage import uniform_filter
        a = np.asarray(im).astype(float)
        al = np.where(a[..., 3:] > 102, a[..., 3:], 0)
        near = uniform_filter(a[..., :3] * al, (7, 7, 0)) / np.maximum(uniform_filter(al, (7, 7, 0)), 1e-3)
        a[..., :3] = np.where(al > 0, a[..., :3], near)
        im = Image.fromarray(np.clip(a.round(), 0, 255).astype(np.uint8), "RGBA")
        im.save(os.path.join(MOD, *(ICON % name).split("\\")), pixel_format="DXT5")

    for sub, key, tag in blocks():
        im = Image.open(os.path.join(src, "GW_Ballast_%s_%s.png" % (key, tag))).convert("RGBA")
        if tag == "L3" and key == "Std":
            save(im, "GW_BallastTankGroup")
        d = ImageDraw.Draw(im)
        for text, size, right, col in (("%sx%sx%s" % ((tag[1],) * 3), 34, False, (240, 196, 70, 255)),
                                       ("LARGE" if tag[0] == "L" else "SMALL", 24, True, (150, 200, 255, 255) if tag[0] == "L" else (170, 240, 160, 255))):
            w = d.textlength(text, font=font(size))
            x, y = (244 - w, 217) if right else (12, 8)
            d.rounded_rectangle((x - 6, y - 3, x + w + 6, y + size + 6), 8, fill=(20, 26, 34, 200))
            d.text((x, y), text, fill=col, font=font(size))
        if key != "Std":                                             # the country's letters, bottom left
            d.rounded_rectangle((6, 214, 18 + d.textlength(key, font=font(24)), 250), 8, fill=(20, 26, 34, 200))
            d.text((12, 217), key, fill=(240, 240, 240, 255), font=font(24))
        save(im, sub)


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    patch_plain()
    print("country tanks:", countries())
    if sys.argv[1] != "--data-only":
        icons(sys.argv[1])
