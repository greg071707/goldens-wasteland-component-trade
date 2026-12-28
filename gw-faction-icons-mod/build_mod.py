#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the "GW Faction Icons" data mod (no scripts, Xbox safe) from the pictures in icons/.

Only staff put pictures in icons/, and only after checking them. Each file is named after the order code the
GwFactionIcons plugin gave the player, e.g. icons/K7Q2.png. GW.png is the free server logo.

    python3 build_mod.py <version> <out_dir>

Writes <out_dir>/GW-Faction-Icons-<version>-modio-upload.zip (Data/, Textures/, metadata.mod, thumb.jpg at the
top: upload it as a new file on the mod.io listing) and <out_dir>/preview.png (every icon with its code).
Needs Pillow and ImageMagick ("convert").
"""
import os, re, shutil, subprocess, sys, tempfile, zipfile
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ICONS = os.path.join(HERE, "icons")
SIZE = 256
FOLDER = r"Textures\FactionLogo\GW"
NAME_OK = re.compile(r"^[A-Z0-9]{1,12}$")
FONT = next((f for f in ["/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
                         "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"] if os.path.exists(f)), None)


def font(size):
    return ImageFont.truetype(FONT, size) if FONT else ImageFont.load_default()


def find_icons():
    out, bad = [], []
    for fn in sorted(os.listdir(ICONS)):
        base, ext = os.path.splitext(fn)
        if ext.lower() not in (".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp"):
            continue
        code = base.strip().upper()
        if not NAME_OK.match(code):
            bad.append(fn)
            continue
        out.append((code, os.path.join(ICONS, fn)))
    if bad:
        sys.exit("These files need renaming to the order code (letters/numbers only, e.g. K7Q2.png): " + ", ".join(bad))
    codes = [c for c, _ in out]
    dupes = {c for c in codes if codes.count(c) > 1}
    if dupes:
        sys.exit("Two pictures for the same code: " + ", ".join(sorted(dupes)))
    # GW first, the rest by code. Order doesn't matter to the plugin (it finds icons by file name).
    out.sort(key=lambda t: (t[0] != "GW", t[0]))
    return out


def square(path):
    """Any picture -> 256x256 RGBA, whole picture kept, centred on a transparent square."""
    im = Image.open(path)
    im.seek(0)
    im = im.convert("RGBA")
    im.thumbnail((SIZE, SIZE), Image.LANCZOS)
    sq = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    sq.paste(im, ((SIZE - im.width) // 2, (SIZE - im.height) // 2), im)
    return sq


def to_dds(png, dds):
    subprocess.run(["convert", png, "-define", "dds:compression=dxt5", "-define", "dds:mipmaps=8", dds], check=True)


def sbc(codes):
    lines = "\n".join(f"    <Icon>{FOLDER}\\{c}.dds</Icon>" for c in codes)
    return f"""<?xml version="1.0" encoding="utf-8"?>
<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
  <Definition xsi:type="MyObjectBuilder_FactionIconsDefinition">
    <Id Type="MyObjectBuilder_FactionIconsDefinition" Subtype="GW_PlayerIcons" />
    <BackgroundColorRanges>
      <Color x="0" y="0" z="0" />
    </BackgroundColorRanges>
{lines}
  </Definition>
</Definitions>
"""


def preview(items, path):
    cols = 6
    cell = 150
    rows = max(1, (len(items) + cols - 1) // cols)
    sheet = Image.new("RGB", (cols * cell, rows * (cell + 26)), (40, 40, 44))
    d = ImageDraw.Draw(sheet)
    for n, (code, im) in enumerate(items):
        x, y = (n % cols) * cell, (n // cols) * (cell + 26)
        bg = Image.new("RGBA", (cell - 10, cell - 10), (90, 90, 96, 255))
        bg.alpha_composite(im.resize((cell - 10, cell - 10), Image.LANCZOS))
        sheet.paste(bg.convert("RGB"), (x + 5, y + 5))
        d.text((x + cell // 2, y + cell + 12), code, fill=(240, 240, 240), font=font(18), anchor="mm")
    sheet.save(path)


def thumb(items, path):
    t = Image.new("RGB", (640, 360), (28, 26, 24))
    d = ImageDraw.Draw(t)
    shown = items[:8]
    big = len(shown) <= 3
    sz = 230 if big else 130
    per_row = len(shown) if big else 4
    rows = 1 if big else (len(shown) + 3) // 4
    for n, (_, im) in enumerate(shown):
        r, col = divmod(n, per_row)
        in_row = min(per_row, len(shown) - r * per_row)
        x0 = (640 - in_row * (sz + 20) + 20) // 2
        y0 = (320 - rows * (sz + 10) + 10) // 2
        small = im.resize((sz, sz), Image.LANCZOS)
        t.paste(small.convert("RGB"), (x0 + col * (sz + 20), y0 + r * (sz + 10)), small)
    d.rectangle([0, 320, 640, 360], fill=(150, 30, 20))
    d.text((320, 340), "GOLDEN'S WASTELAND FACTION ICONS", fill=(255, 235, 200), font=font(22), anchor="mm")
    t.save(path, quality=90)


def main():
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    version, out_dir = sys.argv[1], os.path.abspath(sys.argv[2])
    os.makedirs(out_dir, exist_ok=True)
    icons = find_icons()
    if not icons:
        sys.exit("No pictures in icons/.")
    work = tempfile.mkdtemp()
    try:
        tex = os.path.join(work, "Textures", "FactionLogo", "GW")
        os.makedirs(tex)
        os.makedirs(os.path.join(work, "Data"))
        items = []
        for code, src in icons:
            sq = square(src)
            png = os.path.join(work, code + ".png")
            sq.save(png)
            to_dds(png, os.path.join(tex, code + ".dds"))
            os.remove(png)
            items.append((code, sq))
        with open(os.path.join(work, "Data", "GW_FactionIcons.sbc"), "w", encoding="utf-8") as f:
            f.write(sbc([c for c, _ in icons]))
        with open(os.path.join(work, "metadata.mod"), "w", encoding="utf-8") as f:
            f.write('<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
                    'xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>%s</ModVersion>\n</ModMetadata>\n' % version)
        thumb(items, os.path.join(work, "thumb.jpg"))
        preview(items, os.path.join(out_dir, "preview.png"))
        zpath = os.path.join(out_dir, f"GW-Faction-Icons-{version}-modio-upload.zip")
        with zipfile.ZipFile(zpath, "w", zipfile.ZIP_DEFLATED) as z:
            for root, _, files in os.walk(work):
                for fn in sorted(files):
                    full = os.path.join(root, fn)
                    z.write(full, os.path.relpath(full, work).replace(os.sep, "/"))
        print(f"{len(icons)} icon(s): {', '.join(c for c, _ in icons)}")
        print("Wrote", zpath)
    finally:
        shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    main()
