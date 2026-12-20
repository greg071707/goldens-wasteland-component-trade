#!/usr/bin/env python3
"""Builds the GW Ship Propellers mod (data only, no scripts: works on Xbox and PC) into shipprops/mod/.

17 marine propeller designs x 5 cube sizes (1, 2, 3, 5, 7) x 2 grids = 170 thruster blocks.
Balance: thrust and power depend ONLY on grid and size, never on the design.
  m = box edge in large-grid cells (large: m = n, small: m = n / 5, since 5 small cells = 1 large cell)
  ForceMagnitude = 160,000 N * m^3.25, MaxPowerConsumption = 0.4 MW * m^3
  So two propellers in the same size box give the same thrust on either grid (small 5x5x5 = large 1x1x1):
  no small-grid subgrid trick, and one big propeller beats many small ones.
Atmospheric thruster type that needs a planet's atmosphere (never works in space). The mod works on its own in any
world (personal Xbox/PC worlds included) with no plugin: there it is simply an electric atmospheric thruster. Only the
water rule needs server code: on Golden's Wasteland the GwWater plugin switches every GW_Propeller_* block off while it
is out of water (see ../SERVER-PLUGIN-NOTES.md). Nothing in this mod may depend on that plugin.

    python3 ../models-src/design.py <tmp> --icons ../models-src/icons -j 4     (renders the icons)
    python3 make_mod.py                (everything: .sbc, icons, thumbnail, metadata)
    python3 make_mod.py --data-only    (only the three .sbc files; no icons or Pillow needed)
"""
import glob
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "models-src"))
import design as D  # noqa: E402

MOD = os.path.join(HERE, "..", "mod")
ICONS_3D = os.path.join(HERE, "..", "models-src", "icons")
VERSION = "0.1"
PREFIX = "GW_Propeller_"


def sig(x, d=3):
    """Round to d significant figures."""
    if x == 0:
        return 0
    from math import floor, log10
    return round(x, -int(floor(log10(abs(x)))) + d - 1)


def edge(g, n):
    """Box edge in large-grid cells."""
    return float(n) if g == "L" else n / 5.0


def force(g, n):
    return sig(160000.0 * edge(g, n) ** 3.25)


def power(g, n):
    return sig(0.4 * edge(g, n) ** 3)


BASE_COMPONENTS = [("Construction", 10), ("MetalGrid", 4), ("LargeTube", 2), ("Motor", 8), ("SteelPlate", 20)]


def components(g, n):
    k = edge(g, n) ** 3
    return [(c, max(1, int(round(v * k)))) for c, v in BASE_COMPONENTS]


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
    return ("Electric ship propeller. Works inside a planet's atmosphere, never in space; on servers with the GwWater "
            "plugin (Golden's Wasteland) it only works in water. Thrust is the same for every design of the same size: %s kN for %s MW at full "
            "throttle (%dx%dx%d, %s grid). %s" % (format(force(g, n) / 1000, ",g"), format(power(g, n), "g"), n, n, n,
                                                   GRID_NAME[g].lower(), HOWTO[mount]))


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
    im = img.copy()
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


def main():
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
    for old in glob.glob(os.path.join(icon_dir, "*.dds")):
        os.remove(old)
    missing = []
    for key, fam, disp, mount, g, n in allb:
        png = os.path.join(ICONS_3D, "%s%s_%s.png" % (PREFIX, key, D.model_tag(g, n)))
        if not os.path.exists(png):
            missing.append(png)
            continue
        badge(Image.open(png).convert("RGBA"), n, g).save(os.path.join(icon_dir, "%s%s_%s%d.dds" % (PREFIX, key, g, n)), pixel_format="DXT5")
    for fam, gname, icon_key in D.FAMILIES:
        png = os.path.join(ICONS_3D, "%s%s_L3.png" % (PREFIX, icon_key))
        if os.path.exists(png):
            Image.open(png).convert("RGBA").save(os.path.join(icon_dir, "GW_PropellerGroup_%s.dds" % fam), pixel_format="DXT5")
    if missing:
        sys.exit("no rendered icons (run models-src/design.py <tmp> --icons models-src/icons): %s" % missing[:3])
    models = glob.glob(os.path.join(MOD, "Models", PREFIX + "*.mwm"))
    want = 2 * len(D.model_list()) + 27
    if len(models) < want:
        print("WARNING: models missing in mod/Models (built by the GitHub workflow): %d of %d" % (len(models), want))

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
