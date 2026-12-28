#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the GW Ship Propellers mod (data only, no scripts: works on Xbox and PC) into shipprops/mod/.

17 marine propeller designs x 5 cube sizes (1, 2, 3, 5, 7) x 2 grids = 170 thruster blocks.
Balance (0.3, for the water of GwWater 1.4 and later): thrust and power depend ONLY on grid and size, never on the
design, and follow the plain Propeller of the GW Ballast Tank mod (1,200 kN for 2.4 MW, small 180 kN for 0.6 MW).
  ForceMagnitude = 400 kN * n^2.2 (large grid), 24 kN * n^2.2 (small grid): a bigger disc moves more water.
  MaxPowerConsumption = the plain propeller's watts per newton * n^-0.1, components and mass * n^2, PCU 25 + 10 n:
  one big propeller costs less of everything than many small ones with the same thrust.
Atmospheric thruster type that needs a planet's atmosphere (never works in space). The mod works on its own in any
world (personal Xbox/PC worlds included) with no plugin: there it is simply an electric atmospheric thruster. Only the
water rule needs server code: on Golden's Wasteland the GwWater plugin switches every GW_Propeller_* block off while it
is out of water (see ../SERVER-PLUGIN-NOTES.md). Nothing in this mod may depend on that plugin.

The GW Ballast Tank mod (1.3 and later) contains these blocks; the server loads them from there.

    python3 ../models-src/design.py <tmp> --icons ../models-src/icons -j 4     (renders the icons)
    python3 make_mod.py                (everything: .sbc, icons, thumbnail, metadata)
    python3 make_mod.py --data-only    (only the three .sbc files; no icons or Pillow needed)
    python3 make_mod.py --into <mod>   (puts blocks, icons and the built models into another mod's folder)
"""
import glob
import os
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "models-src"))
import design as D  # noqa: E402

MOD = os.path.join(HERE, "..", "mod")
ICONS_3D = os.path.join(HERE, "..", "models-src", "icons")
VERSION = "0.3"
PREFIX = "GW_Propeller_"


def sig(x, d=3):
    """Round to d significant figures."""
    if x == 0:
        return 0
    from math import floor, log10
    return round(x, -int(floor(log10(abs(x)))) + d - 1)


def force(g, n):
    """N."""
    return sig((400e3 if g == "L" else 24e3) * n ** 2.2)


def power(g, n):
    """MW. The plain propellers need 2 W per N (large grid) and 3.33 W per N (small grid)."""
    return sig(force(g, n) * (2.0 if g == "L" else 10.0 / 3) * n ** -0.1 / 1e6)


# for one 1x1x1; the plain propeller has 110 motors for 1,200 kN (small: 18 for 180 kN)
BASE_COMPONENTS = {
    "L": [("Construction", 20), ("MetalGrid", 4), ("LargeTube", 3), ("Motor", 30), ("SteelPlate", 15)],
    "S": [("Construction", 2), ("MetalGrid", 0.4), ("LargeTube", 0.3), ("Motor", 2), ("SteelPlate", 1)],
}


def components(g, n):
    return [(c, max(1, int(round(v * n * n)))) for c, v in BASE_COMPONENTS[g]]


# Ships one propeller of this size moves at 30 m/s in GwWater's sea, in tonnes, rounded down with some room.
# (That takes 14.25 kN per tonne up to 100 t, and 142.5 kN * sqrt(tonnes) above.)
GOOD_FOR = {"L": {1: 25, 2: 120, 3: 800, 5: 6000, 7: 20000}, "S": {1: 1.5, 2: 7, 3: 17, 5: 50, 7: 120}}


def spin(fam, n):
    """(full rps, idle rps, spin-up s, spin-down s): big props turn slowly."""
    full = 6.0 / n ** 0.6
    if fam == "Voith":
        full *= 0.4
    elif fam == "Paddle":
        full *= 0.3
    acc = min(6.0, 3.0 + 0.5 * n)
    return round(full, 2), round(full * 0.1, 3), acc, round(acc * 1.7, 1)


HOWTO = {
    "back": "Attach it by the flange on its back: the propeller then pushes the ship towards that flange. Rotate it to point any way.",
    "backfull": "Attach it by its back frame: it pushes the ship towards that side.",
    "top": "Attach it by the flange on its top so the pod hangs under the hull; it pushes the ship horizontally towards the pod's nose.",
    "topfull": "Attach it by its top plate under a flat hull bottom; the blades hang down and push the ship horizontally.",
    "sides4": "Build it into the hull: attach by any of the four sides of the tube. Water goes through the tunnel (bow/stern thruster).",
    "leftright": "Attach it by the bearing flange on its left or right side, so the wheel sits on the side of the hull.",
}

GRID_NAME = {"L": "Large", "S": "Small"}


def desc(key, fam, disp, mount, g, n):
    return ("Electric ship propeller. One of this size moves a ship of up to about %s t at 30 m/s: %s kN for %s MW at full throttle, "
            "the same for every design of this size (%dx%dx%d, %s grid). Works in a planet's atmosphere, never in space; on servers with "
            "the GwWater plugin (Golden's Wasteland) only in water. %s" % (
                format(GOOD_FOR[g][n], ",g"), format(force(g, n) / 1000, ",g"), format(power(g, n), "g"), n, n, n, GRID_NAME[g].lower(), HOWTO[mount]))


HEAD = '<?xml version="1.0" encoding="utf-8"?>\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n'


def write(name, body):
    os.makedirs(os.path.join(MOD, "Data"), exist_ok=True)
    with open(os.path.join(MOD, "Data", name), "w", encoding="utf-8", newline="\r\n") as f:
        f.write(HEAD + body + "</Definitions>\n")


def color(x, y, z, w):
    return "<X>%g</X><Y>%g</Y><Z>%g</Z><W>%g</W>" % (x, y, z, w)


def blocks():
    for key, fam, disp, build, mount in D.DESIGNS:
        for g in ("L", "S"):
            for n in D.SIZES:
                yield key, fam, disp, mount, g, n


def block(key, fam, disp, mount, g, n):
    sub = "%s%s_%s%d" % (PREFIX, key, g, n)
    tag = D.model_tag(g, n)
    model = "%s%s_%s" % (PREFIX, key, tag)
    full, idle, acc, dec = spin(fam, n)
    grid = GRID_NAME[g]
    mps = "".join('                <MountPoint Side="%s" StartX="%g" StartY="%g" EndX="%g" EndY="%g"%s />\n' % (
        s, round(x0, 4), round(y0, 4), round(x1, 4), round(y1, 4), ' Default="true"' if i == 0 else "")
        for i, (s, x0, y0, x1, y1) in enumerate(D.mount_points(mount, n)))
    comps = "".join('                <Component Subtype="%s" Count="%d" />\n' % c for c in components(g, n))
    c = (n - 1) // 2
    return """        <Definition xsi:type="MyObjectBuilder_ThrustDefinition">
            <Id>
                <TypeId>Thrust</TypeId>
                <SubtypeId>%(sub)s</SubtypeId>
            </Id>
            <DisplayName>%(disp)s %(n)dx%(n)dx%(n)d</DisplayName>
            <Icon>Textures\\GUI\\Icons\\%(sub)s.dds</Icon>
            <Description>%(desc)s</Description>
            <CubeSize>%(grid)s</CubeSize>
            <BlockTopology>TriangleMesh</BlockTopology>
            <Size x="%(n)d" y="%(n)d" z="%(n)d" />
            <ModelOffset x="0" y="0" z="0" />
            <Model>Models\\%(model)s.mwm</Model>
            <ThrusterType>Atmospheric</ThrusterType>
            <SilenceableByShipSoundSystem>true</SilenceableByShipSoundSystem>
            <Components>
%(comps)s            </Components>
            <CriticalComponent Subtype="Motor" Index="0" />
            <MountPoints>
%(mps)s            </MountPoints>
            <BuildProgressModels>
                <Model BuildPercentUpperBound="0.33" File="Models\\%(pre)sBuild_%(tag)s_C1.mwm" />
                <Model BuildPercentUpperBound="0.66" File="Models\\%(pre)sBuild_%(tag)s_C2.mwm" />
                <Model BuildPercentUpperBound="1.00" File="Models\\%(pre)sBuild_%(tag)s_C3.mwm" />
            </BuildProgressModels>
            <BlockPairName>%(pair)s</BlockPairName>
            <Center x="%(c)d" y="%(c)d" z="%(c)d" />
            <BuildTimeSeconds>%(bt)d</BuildTimeSeconds>
            <EdgeType>Light</EdgeType>
            <ResourceSinkGroup>Thrust</ResourceSinkGroup>
            <ForceMagnitude>%(force).0f</ForceMagnitude>
            <MaxPowerConsumption>%(power).6f</MaxPowerConsumption>
            <MinPowerConsumption>%(minp).7f</MinPowerConsumption>
            <SlowdownFactor>1</SlowdownFactor>
            <MinPlanetaryInfluence>0.3</MinPlanetaryInfluence>
            <MaxPlanetaryInfluence>1</MaxPlanetaryInfluence>
            <EffectivenessAtMinInfluence>0</EffectivenessAtMinInfluence>
            <EffectivenessAtMaxInfluence>1</EffectivenessAtMaxInfluence>
            <NeedsAtmosphereForInfluence>true</NeedsAtmosphereForInfluence>
            <FlameDamageLengthScale>0</FlameDamageLengthScale>
            <FlameDamage>0</FlameDamage>
            <FlameLengthScale>0</FlameLengthScale>
            <FlameIdleColor>%(fc)s</FlameIdleColor>
            <FlameFullColor>%(fc)s</FlameFullColor>
            <FlamePointMaterial>EngineThrustMiddle</FlamePointMaterial>
            <FlameLengthMaterial>EngineThrustMiddle</FlameLengthMaterial>
            <FlameFlare>%(flare)s</FlameFlare>
            <FlameVisibilityDistance>0</FlameVisibilityDistance>
            <FlameGlareQuerySize>0</FlameGlareQuerySize>
            <PropellerUsesPropellerSystem>true</PropellerUsesPropellerSystem>
            <PropellerSubpartEntityName>Propeller</PropellerSubpartEntityName>
            <PropellerRoundsPerSecondOnFullSpeed>%(full)g</PropellerRoundsPerSecondOnFullSpeed>
            <PropellerRoundsPerSecondOnIdleSpeed>%(idle)g</PropellerRoundsPerSecondOnIdleSpeed>
            <PropellerAccelerationTime>%(acc)g</PropellerAccelerationTime>
            <PropellerDecelerationTime>%(dec)g</PropellerDecelerationTime>
            <PropellerMaxVisibleDistance>%(vis)d</PropellerMaxVisibleDistance>
            <PrimarySound>%(sound)s</PrimarySound>
            <DamageEffectName>Damage_HeavyMech_Damaged</DamageEffectName>
            <DamagedSound>ParticleWeapExpl</DamagedSound>
            <DestroyEffect>%(destroy)s</DestroyEffect>
            <DestroySound>WepSmallWarheadExpl</DestroySound>
            <PCU>%(pcu)d</PCU>
            <IsAirTight>false</IsAirTight>
            <TieredUpdateTimes>
                <unsignedInt>100</unsignedInt>
                <unsignedInt>3600</unsignedInt>
                <unsignedInt>0</unsignedInt>
            </TieredUpdateTimes>
        </Definition>
""" % dict(sub=sub, disp=disp, n=n, desc=desc(key, fam, disp, mount, g, n), grid=grid, model=model, comps=comps,
           mps=mps, pre=PREFIX, tag=tag, pair="%s%s_%d" % (PREFIX, key, n), c=c,
           bt=round((15 if g == "L" else 6) * n ** 1.5), force=force(g, n), power=power(g, n),
           minp=sig(power(g, n) * 0.01), fc=color(0, 0, 0, 0),
           flare="SmallGridSmallThruster" if g == "S" else "LargeGridSmallThruster",
           full=full, idle=idle, acc=acc, dec=dec, vis=400 if g == "L" else 150,
           sound="LrgShipSmJetAtmo" if g == "L" else "SmShipSmJetAtmo",
           destroy="BlockDestroyedExplosion_Large" if g == "L" else "BlockDestroyedExplosion_Tiny", pcu=25 + 10 * n)


def font(size, bold=True):
    from PIL import ImageFont
    for f in (("DejaVuSans-Bold.ttf" if bold else "DejaVuSans.ttf"),
              "/usr/share/fonts/truetype/dejavu/" + ("DejaVuSans-Bold.ttf" if bold else "DejaVuSans.ttf")):
        try:
            return ImageFont.truetype(f, size)
        except OSError:
            pass
    return ImageFont.load_default()


def badge(img, n, g):
    """Size and grid label on the icon, so the 10 sizes of one design can be told apart in the G menu."""
    from PIL import ImageDraw
    im = img.convert("RGBA")
    d = ImageDraw.Draw(im)
    f = font(34)
    txt = "%dx%dx%d" % (n, n, n)
    w = d.textlength(txt, font=f)
    d.rounded_rectangle((6, 6, 18 + w, 48), 8, fill=(20, 26, 34, 200))
    d.text((12, 8), txt, fill=(240, 196, 70, 255), font=f)
    gl = "LARGE" if g == "L" else "SMALL"
    f2 = font(24)
    w2 = d.textlength(gl, font=f2)
    d.rounded_rectangle((250 - w2 - 12, 214, 250, 250), 8, fill=(20, 26, 34, 200))
    d.text((250 - w2 - 6, 217), gl, fill=(150, 200, 255, 255) if g == "L" else (170, 240, 160, 255), font=f2)
    return im


def save_icon(img, path):
    """DXT5 .dds. Each 4x4 block of that format has only two colours of its own, so nearly invisible edge pixels first
    get the colour of their neighbours: their own stray colours would show up as red dots along the edge."""
    import numpy as np
    from PIL import Image
    a = np.asarray(img.convert("RGBA")).astype(np.float64)
    al = a[..., 3:] / 255

    def soft(x, r=3):
        """Sum over the 7 x 7 pixels around each one."""
        for ax in (0, 1):
            c = np.cumsum(np.pad(x, [(r + 1, r) if k == ax else (0, 0) for k in range(3)]), axis=ax)
            x = np.take(c, range(2 * r + 1, c.shape[ax]), ax) - np.take(c, range(c.shape[ax] - 2 * r - 1), ax)
        return x
    near, weight = soft(a[..., :3] * al * (al > 0.4)), soft(al * (al > 0.4))
    a[..., :3] = np.where(al > 0.4, a[..., :3], near / np.maximum(weight, 1e-4))
    Image.fromarray(np.clip(np.rint(a), 0, 255).astype(np.uint8), "RGBA").save(path, pixel_format="DXT5")


def main():
    global MOD
    built = os.path.join(MOD, "Models")
    into = sys.argv[sys.argv.index("--into") + 1] if "--into" in sys.argv else None
    if into:
        MOD = into
    allb = list(blocks())
    write("GW_Propeller_CubeBlocks.sbc", "    <CubeBlocks>\n" + "".join(block(*b) for b in allb) + "    </CubeBlocks>\n")
    ids = "".join("                <string>Thrust/%s%s_%s%d</string>\n" % (PREFIX, b[0], b[4], b[5]) for b in allb)
    write("GW_Propeller_BlockCategories.sbc", """    <CategoryClasses>
        <Category xsi:type="MyObjectBuilder_GuiBlockCategoryDefinition">
            <Id>
                <TypeId>GuiBlockCategoryDefinition</TypeId>
                <SubtypeId />
            </Id>
            <DisplayName>GW Ship Propellers</DisplayName>
            <Name>GW Ship Propellers</Name>
            <StrictSearch>true</StrictSearch>
            <ItemIds>
%s            </ItemIds>
        </Category>
    </CategoryClasses>
""" % ids)
    groups = ""
    for fam, gname, icon_key in D.FAMILIES:
        members = [b for b in allb if b[1] == fam]
        bl = "".join('                <Block Type="MyObjectBuilder_Thrust" Subtype="%s%s_%s%d" />\n' % (PREFIX, b[0], b[4], b[5])
                     for g in ("L", "S") for b in members if b[4] == g)
        groups += """        <BlockVariantGroup>
            <Id Type="MyObjectBuilder_BlockVariantGroup" Subtype="GW_PropellerGroup_%s" />
            <Icon>Textures\\GUI\\Icons\\GW_PropellerGroup_%s.dds</Icon>
            <DisplayName>%s</DisplayName>
            <Description>Electric ship propellers (atmosphere only, never in space; water only on GwWater servers). Same thrust for every design of the same size.</Description>
            <Blocks>
%s            </Blocks>
        </BlockVariantGroup>
""" % (fam, fam, gname, bl)
    write("GW_Propeller_BlockVariantGroups.sbc", "    <BlockVariantGroups>\n" + groups + "    </BlockVariantGroups>\n")
    if "--data-only" in sys.argv:
        print("wrote %d blocks in %d groups (data only)" % (len(allb), len(D.FAMILIES)))
        return

    from PIL import Image, ImageDraw

    # ---- icons (DXT5 .dds), thumbnail, metadata
    icon_dir = os.path.join(MOD, "Textures", "GUI", "Icons")
    os.makedirs(icon_dir, exist_ok=True)
    for old in glob.glob(os.path.join(icon_dir, PREFIX + "*.dds")) + glob.glob(os.path.join(icon_dir, "GW_PropellerGroup_*.dds")):
        os.remove(old)
    missing = []
    for key, fam, disp, mount, g, n in allb:
        png = os.path.join(ICONS_3D, "%s%s_%s.png" % (PREFIX, key, D.model_tag(g, n)))
        if not os.path.exists(png):
            missing.append(png)
            continue
        save_icon(badge(Image.open(png), n, g), os.path.join(icon_dir, "%s%s_%s%d.dds" % (PREFIX, key, g, n)))
    for fam, gname, icon_key in D.FAMILIES:
        png = os.path.join(ICONS_3D, "%s%s_L3.png" % (PREFIX, icon_key))
        if os.path.exists(png):
            save_icon(Image.open(png), os.path.join(icon_dir, "GW_PropellerGroup_%s.dds" % fam))
    if missing:
        sys.exit("no rendered icons (run models-src/design.py <tmp> --icons models-src/icons): %s" % missing[:3])
    models = glob.glob(os.path.join(built, PREFIX + "*.mwm"))
    want = 6 * len(D.model_list()) + 27                          # block and rotor, each with two simpler ones; build stages
    if len(models) != want:
        print("WARNING: %d models in mod/Models (built by the GitHub workflow), %d wanted" % (len(models), want))
    if into:
        os.makedirs(os.path.join(MOD, "Models"), exist_ok=True)
        for old in glob.glob(os.path.join(MOD, "Models", PREFIX + "*.mwm")):
            os.remove(old)
        for f in models:
            shutil.copy(f, os.path.join(MOD, "Models"))
        print("put %d blocks in %d groups and %d models into %s" % (len(allb), len(D.FAMILIES), len(models), MOD))
        return

    th = Image.new("RGB", (512, 512), (28, 44, 60))
    for y in range(512):                                         # water gradient
        for_x = int(28 + 10 * y / 512), int(44 + 30 * y / 512), int(60 + 40 * y / 512)
        ImageDraw.Draw(th).line([(0, y), (511, y)], fill=for_x)
    picks = ["Screw4_L3", "Azipod_L3", "Kort4_L3", "PaddleWheel_L3"]
    for i, p in enumerate(picks):
        ic = Image.open(os.path.join(ICONS_3D, PREFIX + p + ".png")).convert("RGBA").resize((236, 236))
        th.paste(ic, (14 + (i % 2) * 250, 6 + (i // 2) * 214), ic)
    d = ImageDraw.Draw(th)
    d.text((256, 452), "GW Ship Propellers", fill=(240, 190, 60), font=font(40), anchor="mm")
    d.text((256, 490), "17 designs, 5 sizes, small and large grid", fill=(215, 225, 235), font=font(20, False), anchor="mm")
    th.save(os.path.join(MOD, "thumb.jpg"), quality=90)
    with open(os.path.join(MOD, "metadata.mod"), "w", encoding="utf-8") as f:
        f.write('<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>%s</ModVersion>\n</ModMetadata>\n' % VERSION)
    print("wrote %d blocks in %d groups" % (len(allb), len(D.FAMILIES)))


if __name__ == "__main__":
    main()
