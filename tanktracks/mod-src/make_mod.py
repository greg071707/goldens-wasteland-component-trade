#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the GW Tank Tracks mod data (SBC definitions, icons, metadata) into tanktracks/mod/.

Models (Models/*.mwm) are made separately by tanktracks/modelmaker on GitHub Actions.
Suspensions and wheels are cloned from the vanilla wheel definitions (vanilla_CubeBlocks_Wheels.sbc),
renamed to GWTrack* subtypes and tuned. Vanilla blocks are never redefined, so vanilla wheels stay untouched.
"""
import math
import os
import re
import sys

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
MOD = os.path.join(HERE, "..", "mod")
VANILLA = open(os.path.join(HERE, "vanilla_CubeBlocks_Wheels.sbc"), encoding="utf-8-sig").read()

KINDS = {
    #  key        name            propulsion x  friction x  description
    "Roadwheel": ("Track Road Wheel", 1.5, 3.0,
                  "Track piece: road wheel with the track belt over and under it. Line them up wheel to wheel along each side. Carries the weight and gives some drive. Cannot steer: on the Golden's Wasteland server the "
                  "GwTracks plugin turns the tank by driving each side (left stick or A/D)."),
    "Sprocket": ("Track Drive Sprocket", 4.0, 3.0,
                 "Track end with drive sprocket: the belt wraps round it. Put one at one end of each track (usually the back). Gives most of the pull. Cannot steer: on the "
                 "Golden's Wasteland server the GwTracks plugin turns the tank by driving each side."),
    "Idler": ("Track Idler", 0.0, 3.0,
              "Track end with idler: the belt wraps round it. Put one at the other end of each track (usually the front). No drive. Cannot steer."),
}
GRIDS = {"Large": "", "Small": "Small"}
SIZES = {"1x1": ("Suspension1x1", "RealWheel1x1"), "3x3": ("Suspension3x3", "RealWheel")}


def block(subtype):
    m = re.search(r"(        <Definition[^>]*>\s*<Id>\s*<TypeId>\w+</TypeId>\s*<SubtypeId>" + re.escape(subtype) +
                  r"</SubtypeId>.*?</Definition>\n)", VANILLA, re.S)
    if not m:
        sys.exit("vanilla block not found: " + subtype)
    return m.group(1)


def tag(text, name, value):
    new, n = re.subn(r"<%s>[^<]*</%s>" % (name, name), lambda _m: "<%s>%s</%s>" % (name, value, name), text, count=1)
    if n == 0 and name == "MirroringBlock":
        new, n = re.subn(r"(</MirroringZ>)", lambda _m: _m.group(1) + "\n            <MirroringBlock>%s</MirroringBlock>" % value, text, count=1)
    if n == 0:
        sys.exit("tag %s missing" % name)
    return new


def get(text, name):
    return float(re.search(r"<%s>([^<]*)</%s>" % (name, name), text).group(1))


def remove(text, name):
    return re.sub(r"\s*<%s>.*?</%s>" % (name, name), "", text, flags=re.S)


susp_defs, wheel_defs, link_defs, all_ids, report = [], [], [], [], []

for kind, (label, prop_x, fric_x, desc) in KINDS.items():
    for grid, gpre in GRIDS.items():
        for size, (vsusp, vwheel) in SIZES.items():
            for end, left in [(e, l) for e in ((None,) if kind == "Roadwheel" else ("A", "B")) for l in (False, True)]:
                mir = "mirrored" if left else ""
                side = "Left" if left else ""
                other = "" if left else "Left"
                ends = end or ""
                susp_id = "GWTrack%s%s%s%s%s" % (kind, grid, size, ends, side)
                wheel_id = "GWTrack%sWheel%s%s%s" % (kind, grid, size, side)
                pair_susp = "GWTrack%s%s%s" % (kind, size, side)
                pair_wheel = "GWTrack%sWheel%s%s" % (kind, size, side)
                icon = r"Textures\GUI\Icons\GWTrack%s.dds" % kind
                name = "%s%s %s %s%s" % (label, " End " + end if end else "", size, "" if grid == "Large" else "(small grid)", " Left" if left else "")
                name = re.sub(r"\s+", " ", name).strip()

                # suspension
                s = block("%s%s%s" % (gpre, vsusp, mir))
                v_prop, v_fric = get(s, "PropulsionForce"), get(s, "AxleFriction")
                s = tag(s, "SubtypeId", susp_id)
                s = tag(s, "DisplayName", name)
                s = tag(s, "Description", desc + (" End A and End B wrap the belt round opposite ends: if the curve faces into the track, use the other one." if end else ""))
                s = tag(s, "Icon", icon)
                s = tag(s, "BlockPairName", pair_susp)
                s = tag(s, "MirroringBlock", "GWTrack%s%s%s%s%s" % (kind, grid, size, ends, other))
                s = tag(s, "Model", r"Models\GWTrackBelt%s_%s%s.mwm" % ("End" + end if end else "Mid", grid, size))
                h0 = get(s, "MinHeight")
                s = tag(s, "MaxHeight", "%g" % (h0 + 0.01))
                s = tag(s, "RotorPart", pair_wheel)
                if "<MaxSteer>" in s:
                    s = tag(s, "MaxSteer", "0")
                else:
                    s = s.replace("</RotorPart>", "</RotorPart>\n            <MaxSteer>0</MaxSteer>", 1)
                s = tag(s, "PropulsionForce", "%g" % (v_prop * prop_x))
                s = tag(s, "AxleFriction", "%g" % (v_fric * fric_x))
                s = re.sub(r"\s*<!--.*?-->", "", s, flags=re.S)
                susp_defs.append(s)
                all_ids.append(("MotorSuspension", susp_id, left))
                report.append("%-34s propulsion %8g (vanilla %g)  axle friction %8g  steer 0" % (susp_id, v_prop * prop_x, v_prop, v_fric * fric_x))

                # wheel (one per kind; both ends share it)
                if end == "B":
                    continue
                w = block("%s%s%s" % (gpre, vwheel, mir))
                w = tag(w, "SubtypeId", wheel_id)
                w = tag(w, "DisplayName", name + " wheel")
                w = tag(w, "Icon", icon)
                w = tag(w, "Model", r"Models\GWTrack%s_%s%s.mwm" % (kind, grid, size))
                w = tag(w, "BlockPairName", pair_wheel)
                w = tag(w, "MirroringBlock", "GWTrack%sWheel%s%s%s" % (kind, grid, size, other))
                w = remove(w, "BuildProgressModels")
                w = re.sub(r"\s*<!--.*?-->", "", w, flags=re.S)
                wheel_defs.append(w)

LINKS = {}  # 1.1: the belt is part of the wheel blocks, no separate link blocks
LINK_COST = {"Large": [("SteelPlate", 12), ("Construction", 6), ("MetalGrid", 4)],
             "Small": [("SteelPlate", 2), ("Construction", 1)]}

for kind, (label, desc, faces) in LINKS.items():
    for grid in GRIDS:
        sid = "GWTrackLink%s%s" % (kind, grid)
        comps = "\n".join('                <Component Subtype="%s" Count="%d" />' % c for c in LINK_COST[grid])
        crit = LINK_COST[grid][-1][0]
        mps = "\n".join('                <MountPoint Side="%s" StartX="0" StartY="0" EndX="1" EndY="1"%s />' %
                        (f, ' Default="true"' if f == "Top" else "") for f in faces)
        link_defs.append(f"""        <Definition>
            <Id>
                <TypeId>CubeBlock</TypeId>
                <SubtypeId>{sid}</SubtypeId>
            </Id>
            <DisplayName>{label}{'' if grid == 'Large' else ' (small grid)'}</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWTrackLink{kind}.dds</Icon>
            <Description>{desc}</Description>
            <CubeSize>{grid}</CubeSize>
            <BlockTopology>TriangleMesh</BlockTopology>
            <Size x="1" y="1" z="1" />
            <ModelOffset x="0" y="0" z="0" />
            <Model>Models\\GWTrackLink{kind}_{grid}.mwm</Model>
            <Components>
{comps}
            </Components>
            <CriticalComponent Subtype="{crit}" Index="0" />
            <MountPoints>
{mps}
            </MountPoints>
            <BlockPairName>GWTrackLink{kind}</BlockPairName>
            <EdgeType>Light</EdgeType>
            <BuildTimeSeconds>{8 if grid == 'Large' else 3}</BuildTimeSeconds>
            <DeformationRatio>0.3</DeformationRatio>
            <IsAirTight>false</IsAirTight>
            <PCU>1</PCU>
        </Definition>
""")
        all_ids.append(("CubeBlock", sid, False))

HEAD = '<?xml version="1.0" encoding="utf-8"?>\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n'
os.makedirs(os.path.join(MOD, "Data"), exist_ok=True)
with open(os.path.join(MOD, "Data", "GWTrack_CubeBlocks.sbc"), "w", encoding="utf-8") as f:
    f.write(HEAD + "    <CubeBlocks>\n" + "".join(susp_defs + wheel_defs + link_defs) + "    </CubeBlocks>\n</Definitions>\n")

items = "\n".join("                <string>%s/%s</string>" % (t, s) for t, s, left in all_ids)
groups = ""
for gid, gname, gicon, pick in [
    ("GWTrackWheels", "GW Track Wheels", "GWTrackRoadwheel", lambda t, s: t == "MotorSuspension"),
    ("GWTrackLinks", "GW Track Links", "GWTrackLinkStraight", lambda t, s: t == "CubeBlock"),
]:
    if not any(pick(t, s) and not left for t, s, left in all_ids):
        continue
    blocks = "\n".join('                <Block Type="MyObjectBuilder_%s" Subtype="%s" />' % (t, s)
                       for t, s, left in all_ids if pick(t, s) and not left)
    groups += f"""        <BlockVariantGroup>
            <Id Type="MyObjectBuilder_BlockVariantGroup" Subtype="{gid}" />
            <Icon>Textures\\GUI\\Icons\\{gicon}.dds</Icon>
            <DisplayName>{gname}</DisplayName>
            <Description>{gname} for building tanks</Description>
            <Blocks>
{blocks}
            </Blocks>
        </BlockVariantGroup>
"""
with open(os.path.join(MOD, "Data", "GWTrack_BlockCategories.sbc"), "w", encoding="utf-8") as f:
    f.write(HEAD + f"""    <CategoryClasses>
        <Category xsi:type="MyObjectBuilder_GuiBlockCategoryDefinition">
            <Id>
                <TypeId>GuiBlockCategoryDefinition</TypeId>
                <SubtypeId />
            </Id>
            <DisplayName>GW Tank Tracks</DisplayName>
            <Name>GW Tank Tracks</Name>
            <StrictSearch>true</StrictSearch>
            <ItemIds>
{items}
            </ItemIds>
        </Category>
    </CategoryClasses>
    <BlockVariantGroups>
{groups}    </BlockVariantGroups>
</Definitions>
""")

# ------------------------------------------------------------------ icons (drawn, DXT5 DDS)
S = 256
BG, DARK, PAINT, RUBBER, LINE = (0, 0, 0, 0), (52, 56, 60, 255), (196, 150, 40, 255), (30, 30, 32, 255), (12, 12, 12, 255)


def wheel_icon(kind):
    im = Image.new("RGBA", (S, S), BG)
    d = ImageDraw.Draw(im)
    c, r = S / 2, S * 0.44
    if kind == "Sprocket":
        pts = []
        for i in range(26):
            a = i * math.pi * 2 / 26
            rr = r if i % 2 == 0 else r * 0.82
            pts.append((c + rr * math.cos(a), c + rr * math.sin(a)))
        d.polygon(pts, fill=DARK, outline=LINE)
        d.ellipse([c - r * .6, c - r * .6, c + r * .6, c + r * .6], fill=PAINT, outline=LINE, width=4)
    elif kind == "Idler":
        d.ellipse([c - r, c - r, c + r, c + r], fill=DARK, outline=LINE, width=5)
        d.ellipse([c - r * .8, c - r * .8, c + r * .8, c + r * .8], fill=PAINT, outline=LINE, width=4)
        for i in range(5):
            a = i * math.pi * 2 / 5
            x, y = c + r * .5 * math.cos(a), c + r * .5 * math.sin(a)
            d.ellipse([x - 14, y - 14, x + 14, y + 14], fill=DARK)
    else:
        d.ellipse([c - r, c - r, c + r, c + r], fill=RUBBER, outline=LINE, width=5)
        d.ellipse([c - r * .78, c - r * .78, c + r * .78, c + r * .78], fill=PAINT, outline=LINE, width=4)
        d.ellipse([c - r * .53, c - r * .53, c + r * .53, c + r * .53], outline=DARK, width=8)
    d.ellipse([c - r * .3, c - r * .3, c + r * .3, c + r * .3], fill=DARK, outline=LINE, width=4)
    for i in range(6):
        a = i * math.pi / 3
        x, y = c + r * .2 * math.cos(a), c + r * .2 * math.sin(a)
        d.ellipse([x - 7, y - 7, x + 7, y + 7], fill=PAINT)
    return im


def link_row(d, pts_along, normal_out):
    for (x0, y0), (x1, y1) in zip(pts_along, pts_along[1:]):
        nx, ny = normal_out
        d.polygon([(x0, y0), (x1, y1), (x1 + nx * 34, y1 + ny * 34), (x0 + nx * 34, y0 + ny * 34)], fill=DARK, outline=LINE)
        mx, my = (x0 + x1) / 2, (y0 + y1) / 2
        d.line([(mx, my), (mx + nx * 46, my + ny * 46)], fill=LINE, width=10)


def link_icon(kind):
    im = Image.new("RGBA", (S, S), BG)
    d = ImageDraw.Draw(im)
    d.rectangle([8, 8, S - 8, S - 8], outline=(90, 90, 90, 255), width=3)
    if kind == "Straight":
        xs = [20 + i * 36 for i in range(7)]
        link_row(d, [(x, 170) for x in xs], (0, 1))
    elif kind == "Slope":
        pts = [(24 + i * 34, 220 - i * 34) for i in range(7)]
        link_row(d, pts, (0.707, 0.707))
    else:
        cx, cy, r = 40, 40, 170
        pts = [(cx + r * math.sin(a), cy + r * math.cos(a)) for a in [i * math.pi / 2 / 6 for i in range(7)]]
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            ax, ay = (x0 + x1) / 2 - cx, (y0 + y1) / 2 - cy
            l = math.hypot(ax, ay)
            nx, ny = ax / l, ay / l
            d.polygon([(x0, y0), (x1, y1), (x1 + nx * 34, y1 + ny * 34), (x0 + nx * 34, y0 + ny * 34)], fill=DARK, outline=LINE)
    return im


icons = os.path.join(MOD, "Textures", "GUI", "Icons")
os.makedirs(icons, exist_ok=True)
for k in KINDS:
    wheel_icon(k).save(os.path.join(icons, "GWTrack%s.dds" % k), pixel_format="DXT5")
for k in LINKS:
    link_icon(k).save(os.path.join(icons, "GWTrackLink%s.dds" % k), pixel_format="DXT5")

# thumbnail
th = Image.new("RGBA", (640, 360), (36, 40, 44, 255))
for i, k in enumerate(KINDS):
    th.alpha_composite(wheel_icon(k).resize((170, 170)), (30 + i * 200, 30))
for i, k in enumerate(LINKS):
    th.alpha_composite(link_icon(k).resize((120, 120)), (80 + i * 180, 215))
th.convert("RGB").save(os.path.join(MOD, "thumb.jpg"), quality=90)

with open(os.path.join(MOD, "metadata.mod"), "w", encoding="utf-8") as f:
    f.write('<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
            'xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>1.2</ModVersion>\n</ModMetadata>\n')

with open(os.path.join(MOD, "blocks.txt"), "w") as f:
    f.write("\n".join(report) + "\n" + "\n".join("%s/%s" % (t, s) for t, s, l in all_ids if t == "CubeBlock") + "\n")
print("%d suspensions, %d wheels, %d link blocks" % (len(susp_defs), len(wheel_defs), len(link_defs)))
