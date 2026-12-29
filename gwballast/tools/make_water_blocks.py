# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the GW Ballast Tank mod's generated blocks from the game's own block definitions.

usage: python -I make_water_blocks.py <Space Engineers Content folder> <out .sbc> [report .txt]

Writes <out> (normally gwballast/mod/Data/GW_WaterBlocks_Generated.sbc) with:
  - GW_BallastTank3x3Large / GW_BallastTank3x3Small: 3x3x3 Ballast Tanks (Space Ball blocks, so the same Virtual
    Mass slider works). The shape (size, model, build stages, mount points) is copied from a vanilla 3x3x3 block
    of the same grid size (a gas tank if one is 3x3x3, else a cargo container: large grid "Large Cargo Container",
    small grid "Medium Cargo Container"). Since 1.4 the model and build stages are our own (make_tank_looks.py). GwWater gives them 64 times the lift of a 1x1x1 tank.
  - GW_PropellerLarge / GW_PropellerSmall: electric propellers, copies of the vanilla small atmospheric thruster
    (a spinning fan, runs on electricity) with PROPELLER_FORCE newtons. They keep the vanilla atmosphere curve
    (full strength in air as thick as at sea level, nothing in space), so they are never a free space thruster;
    near the sea GwWater switches them off out of the water and every other thruster off under water.

Copying from the game's files keeps every field the game expects (models, sounds, mount points) correct for the
current game version. The script fails loudly when something it needs is missing.
"""
import copy
import glob
import os
import sys
import xml.etree.ElementTree as ET

XSI = 'http://www.w3.org/2001/XMLSchema-instance'
ET.register_namespace('xsi', XSI)
ET.register_namespace('xsd', 'http://www.w3.org/2001/XMLSchema')

# Newtons, chosen with GwWater 1.4's water drag: one large propeller moves a half-sunk 500 t ship at about 10 m/s and
# a 100 t one at about 28 m/s; one small propeller moves a 20 t boat at about 24 m/s. (Up to 1.3 a propeller had 75%
# of the vanilla small atmospheric thruster's force, too little to move a loaded ship.) Power use stays vanilla.
PROPELLER_FORCE = {'Large': 1200000, 'Small': 180000}

TANK_DESC = ('Big submarine ballast tank (3x3x3). Lifts {lift} when fully under water with its slider at 0: 64 times a '
             '1x1x1 Ballast Tank, so one big tank beats many small ones. Slider: 0 = blow tanks, 100 = normal boat, '
             '140 to 160 = hold depth, 200 = dive. A timer block with [Ballast 150] in its name (or [Blow], [Float], '
             '[Hold], [Dive]) sets all tanks when it goes off. Wrecked tanks flood. Only Ballast Tanks make ships float. '
             'Works on servers running GwWater (Golden\'s Wasteland).')
PROP_DESC = ('Electric propeller. Pushes a ship through water. Near the sea it only runs under water (it switches '
             'itself off above the water), and under water every other thruster stops, so boats and submarines need '
             'propellers. In space it does nothing. '
             'Works on servers running GwWater (Golden\'s Wasteland).')


def xsi_type(el):
    return el.get('{%s}type' % XSI, '')


def load_definitions(content):
    files = sorted(glob.glob(os.path.join(content, 'Data', '**', '*.sbc'), recursive=True))
    if not files:
        sys.exit('no .sbc files under %s/Data' % content)
    defs = {}
    for f in files:
        try:
            root = ET.parse(f).getroot()
        except ET.ParseError:
            continue
        cubes = root.find('CubeBlocks')
        if cubes is None:
            continue
        for d in cubes.findall('Definition'):
            sub = d.findtext('Id/SubtypeId')
            typ = d.findtext('Id/TypeId')
            if sub is None or typ is None:
                continue
            defs[(typ.strip(), sub.strip())] = d
    return defs


def size_of(d):
    s = d.find('Size')
    if s is None:
        return None
    return tuple(int(s.get(a, '1')) for a in ('x', 'y', 'z'))


def is_dlc(d):
    return d.find('DLC') is not None


REPORT = []
REPORT_PATH = None


def write_report():
    if REPORT_PATH:
        with open(REPORT_PATH, 'w', encoding='utf-8') as f:
            f.write('\n'.join(REPORT) + '\n')


def fail(msg):
    REPORT.append('FAILED: ' + msg)
    write_report()
    sys.exit(msg)


def pick_3x3x3(defs, cube_size):
    """A vanilla 3x3x3 block of this grid size to borrow the shape from: a gas tank first, else a cargo container.

    (Large grid: the Large Cargo Container is 3x3x3. Small grid: the Medium Cargo Container is 3x3x3, the small
    grid "Large" container is 5x3x5.)"""
    tanks, containers, others = [], [], []
    for (typ, sub), d in defs.items():
        if (d.findtext('CubeSize') or '').strip() != cube_size or size_of(d) != (3, 3, 3) or is_dlc(d):
            continue
        if typ in ('OxygenTank', 'GasTank') or 'Tank' in sub:
            tanks.append((sub, d))
        elif typ == 'CargoContainer':
            containers.append((sub, d))
        else:
            others.append('%s/%s' % (typ, sub))
    REPORT.append('%s grid 3x3x3 blocks without DLC: tanks %s, containers %s, others %s' % (
        cube_size, sorted(x[0] for x in tanks) or '-', sorted(x[0] for x in containers) or '-', sorted(others) or '-'))
    for group in (sorted(tanks, key=lambda x: x[0]), sorted(containers, key=lambda x: x[0])):
        if group:
            return group[0]
    fail('no vanilla 3x3x3 tank or cargo container for %s grid' % cube_size)


def text_el(tag, text):
    e = ET.Element(tag)
    e.text = text
    return e


SHAPE_TAGS = ['Size', 'ModelOffset', 'Model', 'BuildProgressModels', 'MountPoints', 'Center', 'MirroringX',
              'MirroringY', 'MirroringZ', 'BlockTopology', 'UseModelIntersection']


def make_tank(defs, cube_size, subtype, lift_text):
    src_sub, src = pick_3x3x3(defs, cube_size)
    big = cube_size == 'Large'
    d = ET.Element('Definition', {'{%s}type' % XSI: 'MyObjectBuilder_SpaceBallDefinition'})
    ident = ET.SubElement(d, 'Id')
    ident.append(text_el('TypeId', 'SpaceBall'))
    ident.append(text_el('SubtypeId', subtype))
    d.append(text_el('DisplayName', 'Ballast Tank 3x3x3'))
    d.append(text_el('Icon', r'Textures\GUI\Icons\GW_BallastTankGroup.dds'))
    d.append(text_el('Description', TANK_DESC.format(lift=lift_text)))
    d.append(text_el('CubeSize', cube_size))
    d.append(text_el('GuiVisible', 'true'))
    for tag in SHAPE_TAGS:
        e = src.find(tag)
        if e is not None:
            d.append(copy.deepcopy(e))
    # 1.4: our own model and build stages (tools/make_tank_looks.py)
    tag = 'L3' if big else 'S3'
    d.find('Icon').text = r'Textures\GUI\Icons\%s.dds' % subtype
    d.find('Model').text = r'Models\GW_Ballast_Std_%s.mwm' % tag
    stages = d.find('BuildProgressModels')
    for m in list(stages):
        stages.remove(m)
    for i, upto in enumerate(('0.50', '1.00')):
        ET.SubElement(stages, 'Model', {'BuildPercentUpperBound': upto, 'File': r'Models\GW_Ballast_Std_%s_C%d.mwm' % (tag, i + 1)})
    if d.find('BlockTopology') is None:
        d.append(text_el('BlockTopology', 'TriangleMesh'))
    comps = ET.SubElement(d, 'Components')
    # 27 times the space of a 1x1x1 tank for about 15 times its parts: condensed is cheaper too
    parts = ([('SteelPlate', 450), ('Construction', 300), ('SmallTube', 300), ('Motor', 120), ('Computer', 90), ('SteelPlate', 600)]
             if big else
             [('SteelPlate', 60), ('Construction', 60), ('SmallTube', 60), ('Motor', 30), ('Computer', 30), ('SteelPlate', 60)])
    for sub, n in parts:
        ET.SubElement(comps, 'Component', {'Subtype': sub, 'Count': str(n)})
    ET.SubElement(d, 'CriticalComponent', {'Subtype': 'Motor', 'Index': '0'})
    for tag, val in [('BlockPairName', 'GW_BallastTank3x3'), ('EdgeType', 'Light'),
                     ('BuildTimeSeconds', '120' if big else '40'), ('MaxVirtualMass', '200'),
                     ('RequiredPowerInput', '0.0'), ('DamageEffectName', 'Damage_HeavyMech_Damaged'),
                     ('DamagedSound', 'ParticleHeavyMech'), ('EmissiveColorPreset', 'GravityBlock'),
                     ('DestroyEffect', 'BlockDestroyedExplosion_Large' if big else 'BlockDestroyedExplosion_Small'),
                     ('DestroySound', 'WepSmallWarheadExpl'), ('PCU', '25'), ('IsAirTight', 'false')]:
        d.append(text_el(tag, val))
    return d, src_sub


def set_text(d, tag, value):
    e = d.find(tag)
    if e is None:
        e = ET.SubElement(d, tag)
    e.text = value


def pick_small_atmo(defs, cube_size):
    """The vanilla small atmospheric thruster of this grid size (subtype LargeBlockSmallAtmosphericThrust /
    SmallBlockSmallAtmosphericThrust in current versions); falls back to any non-DLC small atmospheric thruster."""
    prefix = 'LargeBlock' if cube_size == 'Large' else 'SmallBlock'
    for name in (prefix + 'SmallAtmosphericThrust', prefix + 'SmallAtmosphericThruster'):
        if ('Thrust', name) in defs:
            return name, defs[('Thrust', name)]
    atmo = sorted((sub, d) for (typ, sub), d in defs.items()
                  if typ == 'Thrust' and (d.findtext('ThrusterType') or '').strip() == 'Atmospheric'
                  and (d.findtext('CubeSize') or '').strip() == cube_size and not is_dlc(d))
    REPORT.append('%s grid atmospheric thrusters without DLC: %s' % (cube_size, [x[0] for x in atmo] or '-'))
    small = [x for x in atmo if 'Small' in x[0][len(prefix):]]
    if small:
        return small[0]
    fail('no vanilla small atmospheric thruster for %s grid' % cube_size)


def make_propeller(defs, cube_size, subtype):
    src_sub, src = pick_small_atmo(defs, cube_size)
    d = copy.deepcopy(src)
    d.find('Id/SubtypeId').text = subtype
    set_text(d, 'DisplayName', 'Propeller')
    set_text(d, 'Description', PROP_DESC)
    set_text(d, 'BlockPairName', 'GW_Propeller')
    set_text(d, 'GuiVisible', 'true')
    for tag in ('DLC', 'BlockVariants'):
        for e in d.findall(tag):
            d.remove(e)
    force = float(d.findtext('ForceMagnitude'))
    set_text(d, 'ForceMagnitude', '%d' % PROPELLER_FORCE[cube_size])
    # The vanilla atmosphere curve stays: full strength in thick air (sea level and below, so under water), no
    # thrust in space. GwWater switches propellers off out of the water near the sea; far from it they are an
    # atmospheric thruster, so they never become a free electric space thruster.
    # no exhaust that burns things behind it
    set_text(d, 'FlameDamageLengthScale', '0')
    set_text(d, 'FlameDamage', '0')
    return d, src_sub, force


def main():
    global REPORT_PATH
    if len(sys.argv) not in (3, 4):
        sys.exit(__doc__)
    content, out = sys.argv[1], sys.argv[2]
    REPORT_PATH = sys.argv[3] if len(sys.argv) == 4 else None
    defs = load_definitions(content)
    REPORT.append('read %d block definitions from %s' % (len(defs), content))
    root = ET.Element('Definitions')
    cubes = ET.SubElement(root, 'CubeBlocks')
    report = REPORT
    for cube, sub, lift in [('Large', 'GW_BallastTank3x3Large', '2,560 t'), ('Small', 'GW_BallastTank3x3Small', '64 t')]:
        d, src = make_tank(defs, cube, sub, lift)
        cubes.append(d)
        report.append('%s: shape from %s (size %s, model %s, %d build stages, %d mount points)' % (
            sub, src, size_of(d), d.findtext('Model'), len(d.findall('BuildProgressModels/Model')),
            len(d.findall('MountPoints/MountPoint'))))
    for cube, sub in [('Large', 'GW_PropellerLarge'), ('Small', 'GW_PropellerSmall')]:
        d, src, force = make_propeller(defs, cube, sub)
        cubes.append(d)
        report.append('%s: copy of %s (size %s, type %s, power %s MW), force %.0f -> %s N, influence %s..%s, effectiveness %s..%s, needs atmosphere %s' % (
            sub, src, size_of(d), d.findtext('ThrusterType'), d.findtext('MaxPowerConsumption'), force, d.findtext('ForceMagnitude'),
            d.findtext('MinPlanetaryInfluence'), d.findtext('MaxPlanetaryInfluence'), d.findtext('EffectivenessAtMinInfluence'),
            d.findtext('EffectivenessAtMaxInfluence'), d.findtext('NeedsAtmosphereForInfluence')))
    # the propellers' block group, with the vanilla thruster's own icon
    groups = ET.SubElement(root, 'BlockVariantGroups')
    g = ET.SubElement(groups, 'BlockVariantGroup')
    ET.SubElement(g, 'Id', {'Type': 'MyObjectBuilder_BlockVariantGroup', 'Subtype': 'GW_PropellerGroup'})
    icon = cubes.findall('Definition')[-1].findtext('Icon') or r'Textures\GUI\Icons\GW_BallastTankGroup.dds'
    g.append(text_el('Icon', icon))
    g.append(text_el('DisplayName', 'Propeller'))
    g.append(text_el('Description', 'Electric propeller: the only thruster that works under water (GwWater).'))
    blocks = ET.SubElement(g, 'Blocks')
    for sub in ('GW_PropellerLarge', 'GW_PropellerSmall'):
        ET.SubElement(blocks, 'Block', {'Type': 'MyObjectBuilder_Thrust', 'Subtype': sub})
    ET.indent(root, '  ')
    body = ET.tostring(root, encoding='unicode')
    with open(out, 'w', encoding='utf-8') as f:
        f.write('<?xml version="1.0" encoding="utf-8"?>\n')
        f.write('<!-- Generated by gwballast/tools/make_water_blocks.py from the game\'s own block files. Do not edit by hand. -->\n')
        f.write(body + '\n')
    report.append('wrote ' + out)
    write_report()
    for line in report:
        print(line)


if __name__ == '__main__':
    main()
