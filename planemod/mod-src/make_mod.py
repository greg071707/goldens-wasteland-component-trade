#!/usr/bin/env python3
"""Builds the GW Plane Parts mod (data only, no scripts: works on Xbox and PC) into planemod/mod/.

Decorative propellers, helicopter rotors, jet engines and a VTOL lift fan for small and large grids.
Every block is a thruster-type block, because that is the only script-free way to get a part that spins with the
throttle (the game's own "propeller system", the same one the vanilla atmospheric thrusters use), but:
  * ForceMagnitude is 1 newton, so it adds no propulsion you could ever notice (a 1-ton small ship gets 0.001 m/s^2),
  * it draws almost no power (0.000001 MW),
  * the jet flame does no damage.
Real thrusters still have to move the ship.

Spin: idle speed while the block is on and nobody is throttling its way, spins up to full speed (over
PropellerAccelerationTime seconds) while there is thrust demand in its direction, spins back down when you let go.
The jet exhaust flame length follows the actual throttle amount (analog stick / thrust override).

    python3 make_mod.py            (needs models-src/icons/*.png: python3 ../models-src/design.py <tmp> --icons ../models-src/icons)
"""
import glob
import os
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
MOD = os.path.join(HERE, "..", "mod")
ICONS_3D = os.path.join(HERE, "..", "models-src", "icons")
VERSION = "0.1"

FORCE_N = 1.0                 # newtons: as close to zero as the game's thrust maths safely allows
POWER_MW = 0.000001

# name, grid, size, kind, display name
BLOCKS = [
    ("Prop2_S", "Small", (1, 1, 2), "prop", "Propeller, 2 Blades"),
    ("Prop3_S", "Small", (1, 1, 2), "prop", "Propeller, 3 Blades"),
    ("Prop4_S", "Small", (1, 1, 2), "prop", "Propeller, 4 Blades"),
    ("PusherProp3_S", "Small", (1, 1, 2), "pusher", "Pusher Propeller"),
    ("Radial_S", "Small", (3, 3, 3), "radial", "Radial Engine with Propeller"),
    ("MainRotor_S", "Small", (1, 1, 3), "rotor", "Helicopter Main Rotor"),
    ("TailRotor_S", "Small", (1, 1, 1), "tail", "Helicopter Tail Rotor"),
    ("Jet_S", "Small", (3, 3, 7), "jet", "Jet Engine"),
    ("LiftFan_S", "Small", (3, 3, 1), "fan", "VTOL Lift Fan"),
    ("Prop2_L", "Large", (1, 1, 1), "prop", "Propeller, 2 Blades"),
    ("Prop3_L", "Large", (1, 1, 1), "prop", "Propeller, 3 Blades"),
    ("Prop4_L", "Large", (1, 1, 1), "prop", "Propeller, 4 Blades"),
    ("PusherProp3_L", "Large", (1, 1, 1), "pusher", "Pusher Propeller"),
    ("Radial_L", "Large", (1, 1, 1), "radial", "Radial Engine with Propeller"),
    ("MainRotor_L", "Large", (1, 1, 2), "rotor", "Helicopter Main Rotor"),
    ("TailRotor_L", "Large", (1, 1, 1), "tail", "Helicopter Tail Rotor"),
    ("Jet_L", "Large", (1, 1, 3), "jet", "Jet Engine"),
    ("LiftFan_L", "Large", (1, 1, 1), "fan", "VTOL Lift Fan"),
]

# rounds per second at full / idle, seconds to spin up / down
SPIN = {
    "prop": (4.5, 0.6, 3, 5), "pusher": (4.5, 0.6, 3, 5), "radial": (4.0, 0.5, 3, 6),
    "rotor": (2.2, 0.9, 6, 10), "tail": (6.0, 2.5, 4, 8), "jet": (7.0, 1.2, 4, 8), "fan": (6.0, 0.5, 2, 4),
}
VISIBLE = {"Small": 150, "Large": 400}     # metres: past this the part stops spinning on your screen (vanilla 60)

WHAT = {
    "prop": "Nose (tractor) propeller. Attach it by the back plate.",
    "pusher": "Pusher propeller for the back of a plane. Attach it by the back plate.",
    "radial": "Radial piston engine in a cowling with a 3-blade propeller. Attach it by the firewall plate.",
    "rotor": "Helicopter main rotor on a mast. Put it on the roof; it spins faster while you climb or hover.",
    "tail": "Two/three-blade helicopter tail rotor. Attach it by either end plate.",
    "jet": "Turbofan jet engine: the intake fan spins up and the exhaust flame grows with your throttle. The flame does no damage.",
    "fan": "Ducted lift fan for VTOL craft and hovercraft. Attach it by its sides.",
}

HEAD = '<?xml version="1.0" encoding="utf-8"?>\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n'


def write(name, body):
    os.makedirs(os.path.join(MOD, "Data"), exist_ok=True)
    with open(os.path.join(MOD, "Data", name), "w", encoding="utf-8", newline="\r\n") as f:
        f.write(HEAD + body + "</Definitions>\n")


def mp(side, x0, y0, x1, y1, default=False):
    return '                <MountPoint Side="%s" StartX="%g" StartY="%g" EndX="%g" EndY="%g"%s />\n' % (
        side, x0, y0, x1, y1, ' Default="true"' if default else "")


def mounts(kind, size):
    sx, sy, sz = size
    if kind in ("prop", "radial", "rotor"):
        return mp("Front", 0, 0, sx, sy, True)
    if kind == "pusher":
        return mp("Back", 0, 0, sx, sy, True)
    if kind == "tail":
        return mp("Front", 0, 0, sx, sy, True) + mp("Back", 0, 0, sx, sy)
    if kind == "jet":                 # strip along the middle of each side, like a round nacelle
        a, b = (1, 2) if sx == 3 else (0, 1)
        z0, z1 = (1, sz - 1) if sz > 3 else (0.5, sz - 0.5)
        return (mp("Top", a, z0, b, z1, True) + mp("Bottom", a, z0, b, z1) +
                mp("Left", z0, a, z1, b) + mp("Right", z0, a, z1, b))
    if kind == "fan":
        return (mp("Left", 0, 0, sz, sy, True) + mp("Right", 0, 0, sz, sy) +
                mp("Top", 0, 0, sx, sz) + mp("Bottom", 0, 0, sx, sz))
    raise ValueError(kind)


def components(grid, kind):
    big = {"radial": 2, "rotor": 2, "jet": 3}.get(kind, 1)
    if grid == "Small":
        return [("SteelPlate", 2 * big), ("Construction", 6 * big), ("SmallTube", 2 * big), ("Motor", 1 * big), ("Construction", 2)]
    return [("SteelPlate", 10 * big), ("Construction", 25 * big), ("LargeTube", 2 * big), ("Motor", 4 * big), ("Construction", 5)]


def color(x, y, z, w):
    return "<X>%g</X><Y>%g</Y><Z>%g</Z><W>%g</W>" % (x, y, z, w)


DECO_LINE = "DECORATION ONLY: adds zero propulsion (no real thrust) and uses almost no power. Real thrusters still move your ship."


def block(name, grid, size, kind, disp):
    sub = "GWDeco_" + name
    full, idle, acc, dec = SPIN[kind]
    s = "Sm" if grid == "Small" else "Lrg"
    sound = s + ("ShipLrgJetAtmo" if kind in ("jet", "rotor", "radial") else "ShipSmJetAtmo")
    flare = ("SmallGridLargeThruster" if grid == "Small" else "LargeGridLargeThruster") if kind == "jet" else \
            ("SmallGridSmallThruster" if grid == "Small" else "LargeGridSmallThruster")
    if kind == "jet":
        fl = (1.6, color(0.25, 0.35, 0.8, 0.6), color(1.0, 0.55, 0.22, 0.95))
    else:
        fl = (0.7, color(0.3, 0.3, 0.3, 0.35), color(0.3, 0.3, 0.3, 0.6))
    comps = "".join('                <Component Subtype="%s" Count="%d" />\n' % c for c in components(grid, kind))
    center = "".join([])
    cx, cy, cz = [(n - 1) // 2 for n in size]
    desc = "%s %s" % (DECO_LINE, WHAT[kind])
    return """        <Definition xsi:type="MyObjectBuilder_ThrustDefinition">
            <Id>
                <TypeId>Thrust</TypeId>
                <SubtypeId>%(sub)s</SubtypeId>
            </Id>
            <DisplayName>%(disp)s (Decor)</DisplayName>
            <Icon>Textures\\GUI\\Icons\\%(sub)s.dds</Icon>
            <Description>%(desc)s</Description>
            <CubeSize>%(grid)s</CubeSize>
            <BlockTopology>TriangleMesh</BlockTopology>
            <Size x="%(sx)d" y="%(sy)d" z="%(sz)d" />
            <ModelOffset x="0" y="0" z="0" />
            <Model>Models\\%(sub)s.mwm</Model>
            <ThrusterType>Atmospheric</ThrusterType>
            <SilenceableByShipSoundSystem>true</SilenceableByShipSoundSystem>
            <Components>
%(comps)s            </Components>
            <CriticalComponent Subtype="Construction" Index="0" />
            <MountPoints>
%(mounts)s            </MountPoints>
            <BuildProgressModels>
                <Model BuildPercentUpperBound="0.33" File="Models\\%(sub)s_C1.mwm" />
                <Model BuildPercentUpperBound="0.66" File="Models\\%(sub)s_C2.mwm" />
                <Model BuildPercentUpperBound="1.00" File="Models\\%(sub)s_C3.mwm" />
            </BuildProgressModels>
            <BlockPairName>%(pair)s</BlockPairName>
            <Center x="%(cx)d" y="%(cy)d" z="%(cz)d" />
            <BuildTimeSeconds>%(bt)d</BuildTimeSeconds>
            <EdgeType>Light</EdgeType>
            <ResourceSinkGroup>Thrust</ResourceSinkGroup>
            <ForceMagnitude>%(force)g</ForceMagnitude>
            <MaxPowerConsumption>%(power)g</MaxPowerConsumption>
            <MinPowerConsumption>0.0000001</MinPowerConsumption>
            <SlowdownFactor>1</SlowdownFactor>
            <MinPlanetaryInfluence>0.3</MinPlanetaryInfluence>
            <MaxPlanetaryInfluence>1</MaxPlanetaryInfluence>
            <EffectivenessAtMinInfluence>0</EffectivenessAtMinInfluence>
            <EffectivenessAtMaxInfluence>1</EffectivenessAtMaxInfluence>
            <NeedsAtmosphereForInfluence>true</NeedsAtmosphereForInfluence>
            <FlameDamageLengthScale>0</FlameDamageLengthScale>
            <FlameDamage>0</FlameDamage>
            <FlameLengthScale>%(fls)g</FlameLengthScale>
            <FlameIdleColor>%(fic)s</FlameIdleColor>
            <FlameFullColor>%(ffc)s</FlameFullColor>
            <FlamePointMaterial>EngineThrustMiddle</FlamePointMaterial>
            <FlameLengthMaterial>EngineThrustMiddle</FlameLengthMaterial>
            <FlameFlare>%(flare)s</FlameFlare>
            <FlameVisibilityDistance>%(vis)d</FlameVisibilityDistance>
            <FlameGlareQuerySize>%(glare)g</FlameGlareQuerySize>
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
            <PCU>12</PCU>
            <IsAirTight>false</IsAirTight>
            <TieredUpdateTimes>
                <unsignedInt>100</unsignedInt>
                <unsignedInt>3600</unsignedInt>
                <unsignedInt>0</unsignedInt>
            </TieredUpdateTimes>
        </Definition>
""" % dict(sub=sub, disp=disp, desc=desc, grid=grid, sx=size[0], sy=size[1], sz=size[2], comps=comps,
           mounts=mounts(kind, size), pair="GWDeco_" + name[:-2], cx=cx, cy=cy, cz=cz,
           bt=8 if grid == "Small" else 20, force=FORCE_N, power=POWER_MW, fls=fl[0], fic=fl[1], ffc=fl[2],
           flare=flare, vis=VISIBLE[grid], glare=0.25 if grid == "Small" else 1.0, full=full, idle=idle, acc=acc,
           dec=dec, sound=sound, destroy="BlockDestroyedExplosion_Tiny" if grid == "Small" else "BlockDestroyedExplosion_Large")


write("GWDeco_CubeBlocks.sbc", "    <CubeBlocks>\n" + "".join(block(*b) for b in BLOCKS) + "    </CubeBlocks>\n")

ids = "".join("                <string>Thrust/GWDeco_%s</string>\n" % b[0] for b in BLOCKS)
write("GWDeco_BlockCategories.sbc", """    <CategoryClasses>
        <Category xsi:type="MyObjectBuilder_GuiBlockCategoryDefinition">
            <Id>
                <TypeId>GuiBlockCategoryDefinition</TypeId>
                <SubtypeId />
            </Id>
            <DisplayName>GW Plane Parts (Decor)</DisplayName>
            <Name>GW Plane Parts (Decor)</Name>
            <StrictSearch>true</StrictSearch>
            <ItemIds>
%s            </ItemIds>
        </Category>
    </CategoryClasses>
""" % ids)

GROUPS = [
    ("GWDecoPropellers", "Propellers (Decor)", ["Prop2", "Prop3", "Prop4", "PusherProp3", "Radial"]),
    ("GWDecoRotors", "Helicopter Rotors (Decor)", ["MainRotor", "TailRotor"]),
    ("GWDecoJets", "Jet Engines and Lift Fans (Decor)", ["Jet", "LiftFan"]),
]
groups = ""
for gid, gname, members in GROUPS:
    bl = "".join('                <Block Type="MyObjectBuilder_Thrust" Subtype="GWDeco_%s_%s" />\n' % (m, g) for g in ("L", "S") for m in members)
    groups += """        <BlockVariantGroup>
            <Id Type="MyObjectBuilder_BlockVariantGroup" Subtype="%s" />
            <Icon>Textures\\GUI\\Icons\\GWDeco_%s_S.dds</Icon>
            <DisplayName>%s</DisplayName>
            <Description>%s</Description>
            <Blocks>
%s            </Blocks>
        </BlockVariantGroup>
""" % (gid, members[0] if gid != "GWDecoPropellers" else "Prop3", gname, DECO_LINE, bl)
write("GWDeco_BlockVariantGroups.sbc", "    <BlockVariantGroups>\n" + groups + "    </BlockVariantGroups>\n")

# ---- icons, thumbnail, metadata ------------------------------------------------------------------------------------
icon_dir = os.path.join(MOD, "Textures", "GUI", "Icons")
os.makedirs(icon_dir, exist_ok=True)
missing = []
for b in BLOCKS:
    png = os.path.join(ICONS_3D, "GWDeco_%s.png" % b[0])
    if not os.path.exists(png):
        missing.append(png)
        continue
    Image.open(png).convert("RGBA").save(os.path.join(icon_dir, "GWDeco_%s.dds" % b[0]))
if missing:
    sys.exit("no rendered icons (run models-src/design.py <tmp> --icons models-src/icons): %s" % missing[:3])
models = sorted(glob.glob(os.path.join(MOD, "Models", "GWDeco_*.mwm")))
if len(models) < 5 * len(BLOCKS):
    print("WARNING: models missing in mod/Models (built by the GitHub workflow): %d of %d" % (len(models), 5 * len(BLOCKS)))

th = Image.new("RGB", (512, 512), (40, 52, 66))
picks = ["Jet_S", "Prop3_S", "MainRotor_S", "Radial_S"]
for i, p in enumerate(picks):
    ic = Image.open(os.path.join(ICONS_3D, "GWDeco_%s.png" % p)).convert("RGBA").resize((236, 236))
    th.paste(ic, (14 + (i % 2) * 250, 6 + (i // 2) * 216), ic)
d = ImageDraw.Draw(th)
try:
    font = ImageFont.truetype("DejaVuSans-Bold.ttf", 40)
    small = ImageFont.truetype("DejaVuSans.ttf", 20)
except OSError:
    font = small = ImageFont.load_default()
d.text((256, 455), "GW Plane Parts", fill=(240, 190, 60), font=font, anchor="mm")
d.text((256, 492), "decorative props, rotors and jets", fill=(210, 215, 220), font=small, anchor="mm")
th.save(os.path.join(MOD, "thumb.jpg"), quality=90)
with open(os.path.join(MOD, "metadata.mod"), "w", encoding="utf-8") as f:
    f.write('<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>%s</ModVersion>\n</ModMetadata>\n' % VERSION)
print("wrote %d blocks" % len(BLOCKS))
