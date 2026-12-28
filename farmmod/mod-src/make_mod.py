#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the GW Auto Farm mod (data only, works on Xbox and PC) into farmmod/mod/.

One block, the Auto Farm (large grid, 1x1x1). It is an assembler-type block with one "crop" per seed type:
queue a crop once with Repeat on and it keeps planting (takes seeds + ice from the conveyor system) and harvesting
(puts the crops into its output, pushed to cargo over conveyors) for as long as it has seeds, ice and power.

Golden's Wasteland's world runs assemblers at AssemblerSpeedMultiplier 18, so the block's AssemblySpeed is 1/18 and
blueprint seconds are real seconds there. If that world setting changes, change SERVER_SPEED below and rebuild.
The block sets IgnoreEfficiencyMultiplier (inputs are exactly 1 seed + the ice, whatever the world's assembler
efficiency) and EnableDisassembly false (crops can't be turned back into seeds and ice here).

Vanilla farm plot (for comparison): 20 min x the seed's GrowthTimeMultiplier
  (Mushrooms 12, Vegetables 20, Grain 30, Fruit 35 min), 2 or 3 crops per seed (Random.Next(2, 4)), needs a player to plant and harvest.
Auto Farm: 1.5x the vanilla time and 2 crops per seed, so about 53% of the food per block, but no player needed.
"""
import glob
import os
import shutil
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
MOD = os.path.join(HERE, "..", "mod")
ICONS_3D = os.path.join(HERE, "..", "models-src", "icons")
VERSION = "0.1"

# ---- balance ----------------------------------------------------------------------------------------------------
SERVER_SPEED = 18             # world AssemblerSpeedMultiplier
VANILLA_PLOT_MINUTES = 20     # vanilla FarmPlot PlantGrowthMinutes (x seed GrowthTimeMultiplier)
SLOWER = 1.5                  # Auto Farm takes this many times the vanilla growth time
CROPS_PER_SEED = 2            # vanilla gives 2 or 3
ICE_KG_PER_MINUTE = 0.5       # real ice used per minute of growing (water for the drip lines)
POWER_MW = 0.05               # while growing (vanilla farm plot 0.02 MW; the gantry and pump need a bit more)
STANDBY_MW = 0.002

CROPS = [
    # seed subtype, crop type id, crop subtype, name, seed GrowthTimeMultiplier (vanilla), crop icon
    ("Mushrooms", "ConsumableItem", "Mushrooms", "Mushrooms", 0.6, r"Textures\GUI\Icons\Items\FoodContainer_Mushroom.dds"),
    ("Vegetables", "ConsumableItem", "Vegetables", "Vegetables", 1.0, r"Textures\GUI\Icons\Items\FoodContainer_Vegetable.dds"),
    ("Grain", "PhysicalObject", "Grain", "Grain", 1.5, r"Textures\GUI\Icons\Items\FoodContainer_Grain.dds"),
    ("Fruit", "ConsumableItem", "Fruit", "Fruit", 1.75, r"Textures\GUI\Icons\Items\FoodContainer_Fruit.dds"),
]

HEAD = '<?xml version="1.0" encoding="utf-8"?>\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n'


def write(name, body):
    os.makedirs(os.path.join(MOD, "Data"), exist_ok=True)
    with open(os.path.join(MOD, "Data", name), "w", encoding="utf-8", newline="\r\n") as f:
        f.write(HEAD + body + "</Definitions>\n")


def fmt(x):
    return ("%.4f" % x).rstrip("0").rstrip(".")


# ---- blueprints -------------------------------------------------------------------------------------------------
bps, entries, table = [], [], []
for i, (seed, ctype, csub, name, mult, icon) in enumerate(CROPS):
    minutes = VANILLA_PLOT_MINUTES * mult * SLOWER
    seconds = minutes * 60
    ice_real = ICE_KG_PER_MINUTE * minutes
    sub = "GWAutoFarm_%d_%s" % ((i + 1) * 10, seed)
    bps.append("""        <Blueprint>
            <Id>
                <TypeId>BlueprintDefinition</TypeId>
                <SubtypeId>%s</SubtypeId>
            </Id>
            <DisplayName>Grow %s</DisplayName>
            <Icon>%s</Icon>
            <Prerequisites>
                <Item Amount="%s" TypeId="SeedItem" SubtypeId="%s" />
                <Item Amount="%s" TypeId="Ore" SubtypeId="Ice" />
            </Prerequisites>
            <Results>
                <Item Amount="%d" TypeId="%s" SubtypeId="%s" />
            </Results>
            <BaseProductionTimeInSeconds>%s</BaseProductionTimeInSeconds>
        </Blueprint>
""" % (sub, name, icon, fmt(1), seed, fmt(ice_real), CROPS_PER_SEED, ctype, csub, fmt(seconds)))
    entries.append('        <Entry Class="GWAutoFarmCrops" BlueprintSubtypeId="%s" />' % sub)
    van = VANILLA_PLOT_MINUTES * mult
    table.append((name, van, minutes, ice_real, 2.5 / van * 60, CROPS_PER_SEED / minutes * 60))

write("GWFarm_Blueprints.sbc", "    <Blueprints>\n" + "".join(bps) + "    </Blueprints>\n")
write("GWFarm_BlueprintClasses.sbc", """    <BlueprintClasses>
        <Class>
            <Id>
                <TypeId>BlueprintClassDefinition</TypeId>
                <SubtypeId>GWAutoFarmCrops</SubtypeId>
            </Id>
            <DisplayName>Crops</DisplayName>
            <Description>Crops the Auto Farm plants and harvests</Description>
            <Icon>Textures\\GUI\\Icons\\buttons\\Garden.dds</Icon>
            <HighlightIcon>Textures\\GUI\\Icons\\buttons\\Garden.dds</HighlightIcon>
            <FocusIcon>Textures\\GUI\\Icons\\buttons\\GardenFocus.dds</FocusIcon>
        </Class>
    </BlueprintClasses>
    <BlueprintClassEntries>
""" + "\n".join(entries) + "\n    </BlueprintClassEntries>\n")

# ---- block ------------------------------------------------------------------------------------------------------
DESC = ("Plants and harvests crops by itself, slower than a Farm Plot. "
        "Pick a crop in the production tab, turn on Repeat, and keep seeds and ice in a connected cargo container. "
        "Crops go out to cargo over the conveyors. "
        "Mushrooms %d min, Vegetables %d min, Grain %d min, Fruit %d min per seed, %d crops each."
        % tuple([round(t[2]) for t in table] + [CROPS_PER_SEED]))
block = r"""        <Definition xsi:type="MyObjectBuilder_AssemblerDefinition">
            <Id>
                <TypeId>Assembler</TypeId>
                <SubtypeId>GWAutoFarm</SubtypeId>
            </Id>
            <DisplayName>Auto Farm</DisplayName>
            <Icon>Textures\GUI\Icons\GWFarm_GWAutoFarm.dds</Icon>
            <Description>%s</Description>
            <CubeSize>Large</CubeSize>
            <BlockTopology>TriangleMesh</BlockTopology>
            <Size x="1" y="1" z="1" />
            <ModelOffset x="0" y="0" z="0" />
            <Model>Models\GWFarm_GWAutoFarm.mwm</Model>
            <Components>
                <Component Subtype="InteriorPlate" Count="20" />
                <Component Subtype="Construction" Count="30" />
                <Component Subtype="SmallTube" Count="12" />
                <Component Subtype="Motor" Count="6" />
                <Component Subtype="Computer" Count="6" />
                <Component Subtype="Construction" Count="10" />
                <Component Subtype="InteriorPlate" Count="10" />
            </Components>
            <CriticalComponent Subtype="Computer" Index="0" />
            <MountPoints>
                <MountPoint Side="Bottom" StartX="0" StartY="0" EndX="1" EndY="1" Default="true" />
                <MountPoint Side="Back" StartX="0" StartY="0" EndX="1" EndY="0.8" />
                <MountPoint Side="Front" StartX="0" StartY="0" EndX="1" EndY="0.28" />
                <MountPoint Side="Left" StartX="0" StartY="0" EndX="1" EndY="0.28" />
                <MountPoint Side="Right" StartX="0" StartY="0" EndX="1" EndY="0.28" />
            </MountPoints>
            <BuildProgressModels>
                <Model BuildPercentUpperBound="0.33" File="Models\GWFarm_GWAutoFarm_C1.mwm" />
                <Model BuildPercentUpperBound="0.66" File="Models\GWFarm_GWAutoFarm_C2.mwm" />
                <Model BuildPercentUpperBound="1.00" File="Models\GWFarm_GWAutoFarm_C3.mwm" />
            </BuildProgressModels>
            <BlockPairName>GWAutoFarm</BlockPairName>
            <EdgeType>Light</EdgeType>
            <BuildTimeSeconds>30</BuildTimeSeconds>
            <ResourceSinkGroup>Factory</ResourceSinkGroup>
            <InventoryMaxVolume>1</InventoryMaxVolume>
            <InventorySize>
                <X>1</X>
                <Y>1</Y>
                <Z>1</Z>
            </InventorySize>
            <StandbyPowerConsumption>%s</StandbyPowerConsumption>
            <OperationalPowerConsumption>%s</OperationalPowerConsumption>
            <BlueprintClasses>
                <Class>GWAutoFarmCrops</Class>
            </BlueprintClasses>
            <AssemblySpeed>%s</AssemblySpeed>
            <IgnoreEfficiencyMultiplier>true</IgnoreEfficiencyMultiplier>
            <EnableDisassembly>false</EnableDisassembly>
            <DamageEffectName>Damage_HeavyMech_Damaged</DamageEffectName>
            <DamagedSound>ParticleHeavyMech</DamagedSound>
            <PrimarySound>BlockAssembler</PrimarySound>
            <ActionSound>BlockAssemblerProcess</ActionSound>
            <DestroyEffect>BlockDestroyedExplosion_Large</DestroyEffect>
            <DestroySound>WepSmallWarheadExpl</DestroySound>
            <PCU>40</PCU>
            <MirroringY>Z</MirroringY>
            <MirroringZ>Y</MirroringZ>
            <IsAirTight>false</IsAirTight>
        </Definition>
""" % (DESC, fmt(STANDBY_MW), fmt(POWER_MW), "%.6f" % (1.0 / SERVER_SPEED))
write("GWFarm_CubeBlocks.sbc", "    <CubeBlocks>\n" + block + "    </CubeBlocks>\n")

write("GWFarm_BlockCategories.sbc", """    <CategoryClasses>
        <Category xsi:type="MyObjectBuilder_GuiBlockCategoryDefinition">
            <Id>
                <TypeId>GuiBlockCategoryDefinition</TypeId>
                <SubtypeId />
            </Id>
            <DisplayName>GW Farming</DisplayName>
            <Name>GW Farming</Name>
            <StrictSearch>true</StrictSearch>
            <ItemIds>
                <string>Assembler/GWAutoFarm</string>
            </ItemIds>
        </Category>
    </CategoryClasses>
""")

# ---- models, icon, thumbnail, metadata ----------------------------------------------------------------------------
icon_png = os.path.join(ICONS_3D, "GWAutoFarm.png")
if not os.path.exists(icon_png):
    sys.exit("no rendered icon: run models-src/design.py --icons models-src/icons first")
icon_dir = os.path.join(MOD, "Textures", "GUI", "Icons")
os.makedirs(icon_dir, exist_ok=True)
Image.open(icon_png).convert("RGBA").save(os.path.join(icon_dir, "GWFarm_GWAutoFarm.dds"))
models = sorted(glob.glob(os.path.join(MOD, "Models", "GWFarm_*.mwm")))
if len(models) < 4:
    print("WARNING: models missing in mod/Models (built by the GitHub workflow): %d found" % len(models))

th = Image.new("RGB", (512, 512), (24, 30, 20))
ic = Image.open(icon_png).convert("RGBA").resize((420, 420))
th.paste(ic, (46, 10), ic)
d = ImageDraw.Draw(th)
try:
    font = ImageFont.truetype("DejaVuSans-Bold.ttf", 42)
except OSError:
    font = ImageFont.load_default()
d.text((256, 470), "GW Auto Farm", fill=(150, 210, 90), font=font, anchor="mm")
th.save(os.path.join(MOD, "thumb.jpg"), quality=90)
with open(os.path.join(MOD, "metadata.mod"), "w", encoding="utf-8") as f:
    f.write('<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>%s</ModVersion>\n</ModMetadata>\n' % VERSION)

print("%-11s %8s %8s %8s %14s %14s" % ("crop", "vanilla", "auto", "ice kg", "vanilla /h", "auto /h"))
for name, van, auto, ice, vph, aph in table:
    print("%-11s %6.0f m %6.1f m %8.1f %14.1f %14.1f" % (name, van, auto, ice, vph, aph))
print("(vanilla per hour uses 2.5 crops per harvest (2 or 3), and counts no time for a player to replant)")
