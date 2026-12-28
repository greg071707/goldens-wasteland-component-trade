#!/usr/bin/env python3
"""Builds the GW Oil Industry mod (data only, works on Xbox and PC) into oilmod/mod/.

Every block is cloned from a base-game (non-DLC) vanilla definition in oilmod/vanilla/, renamed to a GW* subtype and
retuned. Vanilla blocks are never redefined. Models are the base-game ones for now; icons are drawn here.

Chain:
  Crude Oil (ore, mined like ice)
    -> Oil Distillation Tower / Oil Field Still (refinery type)
         -> Refined Diesel (ore type, so pumps pull it over conveyors)
         -> Fuel Oil (ore type)    -> Marine Diesel Engine (gas generator type) -> shaft power -> Shaft Generator
         -> Bitumen (ingot)        -> coked back into Refined Diesel + Fuel Oil + gravel in the tower
         -> Naphtha (ingot)        -> Plastic (component, assembler)
    Refined Diesel -> Diesel Pump (gas generator type) -> Diesel (gas)
         -> Diesel Tank, Diesel Thrusters (like hydrogen thrusters), Diesel Generator (like hydrogen engine)
"""
import glob
import math
import os
import re
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
VAN = os.path.join(HERE, "..", "vanilla")
MOD = os.path.join(HERE, "..", "mod")
VERSION = "0.15"
ICONS_3D = os.path.join(HERE, "..", "models-src", "icons")   # renders made by models-src/design.py --icons

CUBES = "".join(open(f, encoding="utf-8-sig").read() for f in sorted(glob.glob(os.path.join(VAN, "CubeBlocks", "*.sbc"))))

# ---- balance (see README for the maths) -------------------------------------------------------------------------
DIESEL_ENERGY = 0.0047        # MWh per litre of Diesel gas (hydrogen is 0.001556, so 3x denser)
SHAFT_L_PER_KG = 900          # Marine Diesel Engine: 1 kg Fuel Oil -> 900 L "shaft power" = 900 MW-seconds = 0.25 MWh (uranium 1 MWh)
GEN_MW = {"Large": 300, "Small": 15}   # Shaft Generator output, same as the large reactor on each grid
# The Shaft Generator (hydrogen engine type) uses MaxPowerOutput / FuelProductionToCapacityMultiplier litres per second
# (decompiled MyGasFueledPowerProducer.UpdateCapacity). With the multiplier at 1, 1 L of shaft power = 1 MW for 1 s.
COKING = [("Ore", "GWRefinedDiesel", 3), ("Ore", "GWFuelOil", 4), ("Ingot", "Stone", 2)]   # per 10 kg Bitumen
JET_POWER = 6.0 / 16.8       # Diesel Jet Engine: same MW-to-fuel maths as thrusters, far less fuel than vanilla atmo power
JET_FORCE = 1.25             # and 25% more push than the vanilla atmospheric thruster
CRACKER_YIELD = 1.15         # Catalytic Cracker: +15% output per kg in a refinery (Effectiveness), costs more power
PUMP_RATIO = 50               # litres of Diesel gas per kg of Refined Diesel
DISTILL = [                   # per 100 kg Crude Oil
    ("Ore", "GWRefinedDiesel", 35),
    ("Ore", "GWFuelOil", 30),
    ("Ingot", "GWBitumen", 15),
    ("Ingot", "GWNaphtha", 10),
]


def block(subtype, typ=r"\w+"):
    m = re.search(r"(<Definition[^>]*>\s*<Id>\s*<TypeId>" + typ + r"</TypeId>\s*<SubtypeId>" + re.escape(subtype) +
                  r"</SubtypeId>.*?</Definition>)", CUBES, re.S)
    if not m:
        sys.exit("vanilla block not found: " + repr(subtype))
    return m.group(1)


def tag(text, name, value, add_after=None):
    new, n = re.subn(r"<%s>.*?</%s>" % (name, name), lambda _m: "<%s>%s</%s>" % (name, value, name), text, count=1, flags=re.S)
    if n == 0:
        if add_after is None:
            sys.exit("tag %s missing" % name)
        new, n = re.subn(r"(</%s>)" % add_after, lambda _m: _m.group(1) + "\n            <%s>%s</%s>" % (name, value, name), text, count=1)
        if n == 0:
            sys.exit("anchor %s missing for %s" % (add_after, name))
    return new


def remove(text, name):
    return re.sub(r"\s*<%s>.*?</%s>" % (name, name), "", text, flags=re.S)


def num(text, name):
    return float(re.search(r"<%s>([^<]*)</%s>" % (name, name), text).group(1))


def components(text, comps):
    body = "\n".join('                <Component Subtype="%s" Count="%d" />' % c for c in comps)
    return tag(text, "Components", "\n" + body + "\n            ")


def gas_id(sub):
    return "\n                <TypeId>GasProperties</TypeId>\n                <SubtypeId>%s</SubtypeId>\n            " % sub


blocks, cat_ids, groups = [], [], {}


def make(src, sub, name, desc, icon, pair, group, edits=(), comps=None, src_type=r"\w+", src_def=None):
    d = src_def or block(src, src_type)
    d = re.sub(r"<SubtypeId>[^<]*</SubtypeId>", "<SubtypeId>%s</SubtypeId>" % sub, d, count=1)
    d = tag(d, "DisplayName", name)
    d = tag(d, "Description", desc, add_after="DisplayName")
    d = tag(d, "Icon", "Textures\\GUI\\Icons\\GWOil_%s.dds" % sub)
    d = tag(d, "Model", "Models\\GWOil_%s.mwm" % sub)
    d = tag(d, "BuildProgressModels", "\n" + "\n".join(
        '                <Model BuildPercentUpperBound="%.2f" File="Models\\GWOil_%s_C%d.mwm" />' % (b, sub, k + 1)
        for k, b in enumerate((0.33, 0.66, 1.0))) + "\n            ")
    d = tag(d, "BlockPairName", pair)
    d = remove(d, "GuiVisible")
    d = remove(d, "DLC")
    d = remove(d, "BlockVariants")
    d = tag(d, "Public", "true", add_after="Description")
    if comps:
        d = components(d, comps)
    for f in edits:
        d = f(d)
    typ = re.search(r"<TypeId>(\w+)</TypeId>", d).group(1)
    blocks.append(d)
    cat_ids.append("%s/%s" % (typ, sub))
    groups.setdefault(group, []).append("%s/%s" % (typ, sub))


def setter(name, value, after=None):
    return lambda d: tag(d, name, value, add_after=after)


# ---- Oil Distillation Tower (refinery type) ------------------------------------------------------------------------
make("LargeRefinery", "GWOilDistillationTower", "Oil Distillation Tower",
     "Splits Crude Oil into Refined Diesel, Fuel Oil, Bitumen and Naphtha (fractional distillation). Only refines Crude Oil.",
     "GWOilDistillationTower", "GWOilDistillationTower", "GWOilDistillers",
     edits=[setter("BlueprintClasses", "\n                <Class>GWOilDistilling</Class>\n            "),
            setter("RefineSpeed", "1.3"), setter("MaterialEfficiency", "1.0"),
            setter("OperationalPowerConsumption", "0.8")])
make("Blast Furnace", "GWOilFieldStill", "Oil Field Still",
     "Small, cheap oil still for early game. Slower than the Oil Distillation Tower and wastes a quarter of the oil.",
     "GWOilFieldStill", "GWOilFieldStill", "GWOilDistillers",
     edits=[setter("BlueprintClasses", "\n                <Class>GWOilDistilling</Class>\n            "),
            setter("RefineSpeed", "0.5"), setter("MaterialEfficiency", "0.75"),
            setter("OperationalPowerConsumption", "0.3")])

# ---- Diesel Pump (gas generator type): Refined Diesel -> Diesel gas ---------------------------------------------------
def pump(d):
    d = tag(d, "ProducedGases", """
                <GasInfo>
                    <Id>
                        <TypeId>GasProperties</TypeId>
                        <SubtypeId>GWDiesel</SubtypeId>
                    </Id>
                    <IceToGasRatio>%d</IceToGasRatio>
                </GasInfo>
            """ % PUMP_RATIO)
    d = tag(d, "BlueprintClasses", "\n                <Class>GWDieselFuel</Class>\n                <Class>GWDieselCans</Class>\n            ")
    d = remove(d, "IgnoredBlueprintClassesIcons")
    return d


make("", "GWDieselPumpLarge", "Diesel Pump",
     "Pumps Refined Diesel into Diesel fuel for Diesel Tanks, Diesel Thrusters and Diesel Generators. Pulls Refined Diesel over conveyors.",
     "GWDieselPump", "GWDieselPump", "GWDieselPumps", src_type="OxygenGenerator",
     edits=[pump, setter("IceConsumptionPerSecond", "10")],
     comps=[("SteelPlate", 100), ("Construction", 10), ("LargeTube", 4), ("Motor", 6), ("GWPlastic", 6), ("Computer", 5), ("SteelPlate", 20)])
make("OxygenGeneratorSmall", "GWDieselPumpSmall", "Diesel Pump",
     "Pumps Refined Diesel into Diesel fuel for Diesel Tanks, Diesel Thrusters and Diesel Generators. Pulls Refined Diesel over conveyors.",
     "GWDieselPump", "GWDieselPump", "GWDieselPumps",
     edits=[pump, setter("IceConsumptionPerSecond", "2")],
     comps=[("SteelPlate", 8), ("Construction", 6), ("LargeTube", 1), ("Motor", 1), ("GWPlastic", 1), ("Computer", 3), ("SteelPlate", 2)])

# ---- Diesel Tanks -------------------------------------------------------------------------------------------------------
def tank(d):
    d = tag(d, "StoredGasId", gas_id("GWDiesel"))
    d = tag(d, "Capacity", "%d" % round(num(d, "Capacity") / 2))     # half the litres of hydrogen = 1.5x the energy
    d = tag(d, "BlueprintClasses", "\n                <Class>GWDieselCans</Class>\n            ")
    return d


for src, sub, name in [("LargeHydrogenTank", "GWDieselTankLarge", "Diesel Tank"),
                       ("LargeHydrogenTankSmall", "GWDieselTankLargeSmall", "Small Diesel Tank"),
                       ("SmallHydrogenTank", "GWDieselTankSmall", "Diesel Tank"),
                       ("SmallHydrogenTankSmall", "GWDieselTankSmallSmall", "Small Diesel Tank")]:
    make(src, sub, name, "Stores Diesel fuel for Diesel Thrusters and Diesel Generators. Holds half the litres of a hydrogen tank, but Diesel has 3x the energy per litre.",
         "GWDieselTank", "GWDieselTank" + ("S" if "SmallSmall" in sub or sub.endswith("LargeSmall") else "L"), "GWDieselTanks", edits=[tank])

# ---- Fuel Oil Tanks (0.15): store the heated fuel a Fuel Oil Heater makes, so a plant can stock up or a ship can carry it --
def fo_tank(d):
    d = tag(d, "StoredGasId", gas_id("GWShaftPower"))
    d = tag(d, "Capacity", "%d" % round(num(d, "Capacity") * 0.3))   # large: 4.5M L = 1,250 MWh, about 4 h of one 300 MW plant
    d = remove(d, "BlueprintClasses")
    return d


for src, sub, name in [("LargeHydrogenTank", "GWFuelOilTankLarge", "Fuel Oil Tank"),
                       ("LargeHydrogenTankSmall", "GWFuelOilTankLargeSmall", "Small Fuel Oil Tank"),
                       ("SmallHydrogenTank", "GWFuelOilTankSmall", "Fuel Oil Tank"),
                       ("SmallHydrogenTankSmall", "GWFuelOilTankSmallSmall", "Small Fuel Oil Tank")]:
    make(src, sub, name, "Lagged, steam-heated tank for Heated Fuel Oil. A Fuel Oil Heater fills it over conveyors, and Marine Diesel Engines "
         "and Shaft Generators draw from it, so a power plant keeps running while the heater catches up. Fill one at a refinery and fly it "
         "to another base to run a generator there.",
         "GWFuelOilTank", "GWFuelOilTank" + ("S" if "SmallSmall" in sub or sub.endswith("LargeSmall") else "L"), "GWFuelOilTanks", edits=[fo_tank])

# ---- Diesel Thrusters (work like hydrogen thrusters, burn Diesel) -------------------------------------------------------
def propeller(d):
    """Spin the model's "Propeller" subpart (compressor / fan) with the thrust, like the vanilla atmospheric thrusters."""
    small = "<CubeSize>Small</CubeSize>" in d
    for t, v in (("PropellerUsesPropellerSystem", "true"), ("PropellerSubpartEntityName", "Propeller"),
                 ("PropellerRoundsPerSecondOnFullSpeed", "3.0"), ("PropellerRoundsPerSecondOnIdleSpeed", "0.3"),
                 ("PropellerAccelerationTime", "3"), ("PropellerDecelerationTime", "6"),
                 ("PropellerMaxVisibleDistance", "60" if small else "250")):
        d = tag(d, t, v, add_after="ThrusterType") if "<%s>" % t not in d else tag(d, t, v)
    return d


def thrust(d):
    d = tag(d, "FuelConverter", """
                <FuelId>
                    <TypeId>GasProperties</TypeId>
                    <SubtypeId>GWDiesel</SubtypeId>
                </FuelId>
                <Efficiency>1</Efficiency>
            """)
    d = propeller(d)
    d = tag(d, "FlameIdleColor", "\n                <X>1</X>\n                <Y>0.45</Y>\n                <Z>0.1</Z>\n                <W>0.8</W>\n            ")
    d = tag(d, "FlameFullColor", "\n                <X>1</X>\n                <Y>0.35</Y>\n                <Z>0.05</Z>\n                <W>0.9</W>\n            ")
    return d


def thrust_comps(d):
    # same build as the hydrogen thruster, with some Plastic for seals and fuel lines
    comps = re.findall(r'<Component Subtype="(\w+)" Count="(\d+)" />', d)
    total = max(1, int(sum(int(c) for s, c in comps if s == "Construction") * 0.15))
    comps.insert(-1, ("GWPlastic", str(total)))
    return components(d, [(s, int(c)) for s, c in comps])


for src, sub, name in [("LargeBlockLargeHydrogenThrust", "GWDieselThrustLargeLarge", "Large Diesel Thruster"),
                       ("LargeBlockSmallHydrogenThrust", "GWDieselThrustLargeSmall", "Diesel Thruster"),
                       ("SmallBlockLargeHydrogenThrust", "GWDieselThrustSmallLarge", "Large Diesel Thruster"),
                       ("SmallBlockSmallHydrogenThrust", "GWDieselThrustSmallSmall", "Diesel Thruster")]:
    make(src, sub, name, "Burns Diesel from Diesel Tanks. Same push as a hydrogen thruster, works in atmosphere and space, and uses a third of the litres (Diesel is 3x denser).",
         "GWDieselThrust", "GWDieselThrust" + sub[-5:], "GWDieselThrusters", edits=[thrust, thrust_comps])

# ---- Marine Diesel Engine + Shaft Generator + Drive Shafts ---------------------------------------------------------------
# The engine is a gas generator: it burns Fuel Oil (pulled over conveyors) and puts out "shaft power" (a gas) through
# its shaft port. The generator is a hydrogen-engine type that turns shaft power into electricity. Drive Shafts are
# conveyor tubes, so the shaft power can run through them, or the generator can sit straight on the engine's shaft port.
def resize(x, y, z):
    def f(d):
        d = re.sub(r'<Size x="\d+" y="\d+" z="\d+"\s*/>', '<Size x="%d" y="%d" z="%d" />' % (x, y, z), d, count=1)
        d = re.sub(r'<ModelOffset [^>]*/>', '<ModelOffset x="0" y="0" z="0" />', d, count=1)
        d = remove(d, "MountPoints")          # no list = every face mounts
        d = remove(d, "Center")
        d = remove(d, "AutorotateMode")
        d = re.sub(r"\s*<Mirroring(Block|X|Y|Z)>[^<]*</Mirroring(Block|X|Y|Z)>", "", d)
        d = re.sub(r"<IsAirTight>true</IsAirTight>", "<IsAirTight>false</IsAirTight>", d)
        return d
    return f


def marine_engine(grid):
    def f(d):
        d = tag(d, "ProducedGases", """
                <GasInfo>
                    <Id>
                        <TypeId>GasProperties</TypeId>
                        <SubtypeId>GWShaftPower</SubtypeId>
                    </Id>
                    <IceToGasRatio>%d</IceToGasRatio>
                </GasInfo>
            """ % SHAFT_L_PER_KG)
        d = tag(d, "BlueprintClasses", "\n                <Class>GWEngineFuel</Class>\n            ")
        d = remove(d, "IgnoredBlueprintClassesIcons")
        d = tag(d, "IceConsumptionPerSecond", "%.5f" % (GEN_MW[grid] / SHAFT_L_PER_KG))
        d = tag(d, "OperationalPowerConsumption", "%g" % (0.1 if grid == "Large" else 0.005))
        d = tag(d, "IdlePowerConsumption", "0.001", add_after="OperationalPowerConsumption") if "<IdlePowerConsumption>" in d else d
        return d
    return f


def shaft_generator(grid):
    def f(d):
        d = tag(d, "FuelInfos", """
                <FuelInfo>
                    <Id>
                        <TypeId>GasProperties</TypeId>
                        <SubtypeId>GWShaftPower</SubtypeId>
                    </Id>
                </FuelInfo>
            """)
        d = tag(d, "MaxPowerOutput", "%g" % GEN_MW[grid])
        d = tag(d, "FuelProductionToCapacityMultiplier", "1")
        d = tag(d, "FuelCapacity", "%d" % (GEN_MW[grid] * 10))     # 10 s of full load in the flywheel/buffer
        return d
    return f


HEATER_DESC = ("Fuel oil heater and purifier. Pulls Fuel Oil over conveyors (bottom port), heats and cleans it and sends it on "
               "(top port) to the Marine Diesel Engine. One heater feeds one full-load engine: %g kg of Fuel Oil per second.")
ENGINE_DESC = ("V16 marine diesel engine, the heart of an oil power plant. Takes heated fuel from a Fuel Oil Heater "
               "(ports at the front: bottom and both sides) and turns its output shaft at the back; all 16 crossheads, the camshaft, "
               "both turbochargers, the damper with its belt drive (alternator and water pump), the flyball governor, the charge-air fans "
               "and the flywheel move while it runs. Connect a Shaft Generator straight onto the shaft flange, or run Drive Shafts to it. "
               "Every block of a shaft line turns the same way when the yellow arrows on them all point the same way (away from the engine).")


GEN_DESC = ("Shaft-driven generator. Put it on the Marine Diesel Engine's shaft flange (same floor level) or at the end of a Drive Shaft line. "
            "Gives %g MW at full load, the same as a large reactor. Place it with its yellow arrows pointing away from the engine.")


V16_ORDER = (0, 4, 2, 6, 1, 5, 3, 7)
V16_OFFSETS = [o / 8.0 for o in V16_ORDER] + [round((o / 8.0 + 1 / 16.0) % 1, 4) for o in V16_ORDER]   # PistonL0-7, PistonR0-7


def engine_v5(grid):
    # hydrogen-engine type (moving parts without scripts): passes the heated fuel through to the generator side
    # and keeps a token amount for itself so it runs while fuel is flowing
    def f(d):
        d = tag(d, "FuelInfos", """
                <FuelInfo>
                    <Id>
                        <TypeId>GasProperties</TypeId>
                        <SubtypeId>GWShaftPower</SubtypeId>
                    </Id>
                </FuelInfo>
            """)
        d = tag(d, "MaxPowerOutput", "0.01" if grid == "Large" else "0.001")
        d = tag(d, "FuelProductionToCapacityMultiplier", "1")
        d = tag(d, "FuelCapacity", "50")
        d = tag(d, "AnimationSpeed", "2", add_after="FuelProductionToCapacityMultiplier")
        d = tag(d, "PistonAnimationMin", "-0.6" if grid == "Large" else "-0.12", add_after="AnimationSpeed")
        d = tag(d, "PistonAnimationMax", "0", add_after="PistonAnimationMin")
        d = tag(d, "PistonAnimationOffsets", "".join("\n                <float>%g</float>" % v for v in V16_OFFSETS) + "\n            ",
                add_after="PistonAnimationMax")
        return d
    return f


make("", "GWFuelOilHeaterLarge", "Fuel Oil Heater", HEATER_DESC % round(GEN_MW["Large"] / SHAFT_L_PER_KG, 3),
     "GWFuelOilHeater", "GWFuelOilHeater", "GWMarineEngines", src_type="OxygenGenerator",
     edits=[marine_engine("Large")],
     comps=[("SteelPlate", 60), ("Construction", 30), ("LargeTube", 10), ("SmallTube", 20), ("Motor", 8), ("GWPlastic", 6),
            ("Computer", 5), ("SteelPlate", 20)])
make("OxygenGeneratorSmall", "GWFuelOilHeaterSmall", "Fuel Oil Heater", HEATER_DESC % round(GEN_MW["Small"] / SHAFT_L_PER_KG, 4),
     "GWFuelOilHeater", "GWFuelOilHeater", "GWMarineEngines",
     edits=[marine_engine("Small"), resize(1, 2, 1)],
     comps=[("SteelPlate", 6), ("Construction", 4), ("SmallTube", 4), ("Motor", 2), ("GWPlastic", 1), ("Computer", 1), ("SteelPlate", 2)])
make("LargeHydrogenEngine", "GWMarineEngineLarge", "Marine Diesel Engine", ENGINE_DESC,
     "GWMarineEngine", "GWMarineEngine", "GWMarineEngines",
     edits=[engine_v5("Large"), resize(3, 4, 6)],
     comps=[("SteelPlate", 400), ("Construction", 120), ("LargeTube", 60), ("MetalGrid", 80), ("Motor", 60), ("SmallTube", 80),
            ("GWPlastic", 40), ("Computer", 20), ("SteelPlate", 100)])
make("SmallHydrogenEngine", "GWMarineEngineSmall", "Marine Diesel Engine", ENGINE_DESC,
     "GWMarineEngine", "GWMarineEngine", "GWMarineEngines",
     edits=[engine_v5("Small"), resize(3, 4, 6)],
     comps=[("SteelPlate", 30), ("Construction", 20), ("LargeTube", 6), ("MetalGrid", 6), ("Motor", 8), ("SmallTube", 10),
            ("GWPlastic", 4), ("Computer", 4), ("SteelPlate", 10)])
make("LargeHydrogenEngine", "GWShaftGeneratorLarge", "Shaft Generator", GEN_DESC % GEN_MW["Large"],
     "GWShaftGenerator", "GWShaftGenerator", "GWShaftGenerators",
     edits=[shaft_generator("Large"), resize(3, 3, 4)],
     comps=[("SteelPlate", 200), ("Construction", 80), ("LargeTube", 20), ("Motor", 40), ("Superconductor", 40),
            ("GWPlastic", 20), ("Computer", 30), ("PowerCell", 4), ("SteelPlate", 60)])
make("SmallHydrogenEngine", "GWShaftGeneratorSmall", "Shaft Generator", GEN_DESC % GEN_MW["Small"],
     "GWShaftGenerator", "GWShaftGenerator", "GWShaftGenerators",
     edits=[shaft_generator("Small"), resize(3, 3, 4)],
     comps=[("SteelPlate", 20), ("Construction", 10), ("LargeTube", 3), ("Motor", 6), ("Superconductor", 4),
            ("GWPlastic", 3), ("Computer", 6), ("PowerCell", 1), ("SteelPlate", 6)])
SHAFT_DESC = ("Drive shaft between a Marine Diesel Engine and a Shaft Generator. Flanges at both ends; it carries the engine's shaft power "
              "through to the next block and spins while shaft power is flowing. Lay every shaft with its yellow arrows pointing away "
              "from the engine so the whole line turns the same way.")


def drive_shaft(d):
    # hydrogen-engine type (the only type that spins parts without scripts); it passes shaft power through its two flanges
    # and keeps a token amount for itself so it turns while the line is live
    d = tag(d, "FuelInfos", """
                <FuelInfo>
                    <Id>
                        <TypeId>GasProperties</TypeId>
                        <SubtypeId>GWShaftPower</SubtypeId>
                    </Id>
                </FuelInfo>
            """)
    d = tag(d, "MaxPowerOutput", "0.001")
    d = tag(d, "FuelProductionToCapacityMultiplier", "1")
    d = tag(d, "FuelCapacity", "1")
    d = tag(d, "AnimationSpeed", "3", add_after="FuelProductionToCapacityMultiplier")
    d = remove(d, "PrimarySound")
    return d


for src, sub, name, z, comps in [
        ("LargeHydrogenEngine", "GWDriveShaftLarge", "Drive Shaft", 1, [("SteelPlate", 6), ("Construction", 10), ("LargeTube", 2), ("Motor", 2), ("SteelPlate", 2)]),
        ("LargeHydrogenEngine", "GWDriveShaftLarge3", "Drive Shaft (3 long)", 3, [("SteelPlate", 16), ("Construction", 24), ("LargeTube", 6), ("Motor", 4), ("SteelPlate", 4)]),
        ("SmallHydrogenEngine", "GWDriveShaftSmall", "Drive Shaft", 1, [("SteelPlate", 1), ("Construction", 2), ("SmallTube", 2), ("Motor", 1), ("SteelPlate", 1)]),
        ("SmallHydrogenEngine", "GWDriveShaftSmall3", "Drive Shaft (3 long)", 3, [("SteelPlate", 2), ("Construction", 4), ("SmallTube", 4), ("Motor", 1), ("SteelPlate", 1)])]:
    make(src, sub, name, SHAFT_DESC, "GWDriveShaft", "GWDriveShaft" + ("3" if z == 3 else ""), "GWDriveShafts",
         edits=[drive_shaft, resize(1, 1, z)], comps=comps)

# ---- Modular Marine V16 Engines (v0.12): Link V16 / Front End V16 / Back End V16 -------------------------------------
# Each block is a whole working V16 (two V8 sections, 16 cylinders) and gives what a one-piece V16 + Shaft Generator gives
# (300 MW large / 15 MW small) from shaft power out of the Fuel Oil Heaters (one heater per engine block). All three are
# hydrogen-engine type (their parts move without scripts) and pass shaft power on through their ports like conveyors.
# Joint faces carry the shaft port (crank axis) one block above the conveyor port, centred: Link V16 has them on both ends,
# Front End V16 at its back (closed front with fuel inlets), Back End V16 at its front (output shaft flange at the back).
# Front End + Back End = one 32-cylinder engine that looks like one piece; Link V16s go between them for longer engines.
# Ids are the 0.11 ones (GWMarineMid = Link). Models: models-src/design_marine.py marine_v16 (MARINE_STYLE picks the look).
MOD_V16 = {"Front": ("Marine V16 Engine (Front End)", 5), "Mid": ("Marine V16 Engine (Link)", 4),
           "Back": ("Marine V16 Engine (Back End)", 5)}


def marine_section(grid, part):
    def f(d):
        d = tag(d, "FuelInfos", """
                <FuelInfo>
                    <Id>
                        <TypeId>GasProperties</TypeId>
                        <SubtypeId>GWShaftPower</SubtypeId>
                    </Id>
                </FuelInfo>
            """)
        d = tag(d, "FuelProductionToCapacityMultiplier", "1")
        d = tag(d, "AnimationSpeed", "2", add_after="FuelProductionToCapacityMultiplier")
        d = tag(d, "MaxPowerOutput", "%g" % GEN_MW[grid])
        d = tag(d, "FuelCapacity", "%d" % (GEN_MW[grid] * 10))
        d = tag(d, "PistonAnimationMin", "-0.6" if grid == "Large" else "-0.12", add_after="AnimationSpeed")
        d = tag(d, "PistonAnimationMax", "0", add_after="PistonAnimationMin")
        d = tag(d, "PistonAnimationOffsets", "".join("\n                <float>%g</float>" % v for v in V16_OFFSETS) + "\n            ",
                add_after="PistonAnimationMax")
        return d
    return f


MOD_HOW = (" Place them in a row on the same floor with all yellow arrows pointing the same way: Front End V16, any number of "
           "Link V16s, then a Back End V16. The shaft port sits one block above the conveyor port on every joint face, so "
           "the blocks join without gaps and look like one long engine. Every block is a full engine and makes up to %g MW. "
           "Walkways sit at catwalk height: vanilla catwalks and half catwalks continue them, and a GW Caged Ladder reaches them.")
MOD_DESC = {
    "Front": "A working 16-cylinder marine diesel with the closed front end: gear case with the torsional damper, belt drive, "
             "flyball governor and twin turbochargers. Fuel inlets at the bottom and both sides for a Fuel Oil Heater; shaft "
             "and conveyor ports on its back face join a Link V16 or a Back End V16.",
    "Mid": "A working 16-cylinder marine diesel with shaft and conveyor ports on both ends, so Link V16s chain front to back "
           "into bigger engines. Feed it from a Fuel Oil Heater or through the engine block in front of it.",
    "Back": "A working 16-cylinder marine diesel with the closed back end: flywheel, charge-air cooler with its fans and the "
            "output shaft flange. Shaft and conveyor ports on its front face join a Link V16 or a Front End V16. Put Drive "
            "Shafts or a Shaft Generator on the flange to use shaft power the engines don't burn.",
}
MOD_COMPS = {
    ("Mid", "Large"): [("SteelPlate", 320), ("Construction", 96), ("LargeTube", 48), ("MetalGrid", 64), ("Motor", 48), ("SmallTube", 64),
                       ("GWPlastic", 32), ("Computer", 12), ("SteelPlate", 80)],
    ("End", "Large"): [("SteelPlate", 380), ("Construction", 116), ("LargeTube", 56), ("MetalGrid", 76), ("Motor", 58), ("SmallTube", 76),
                       ("GWPlastic", 38), ("Computer", 18), ("SteelPlate", 95)],
    ("Mid", "Small"): [("SteelPlate", 24), ("Construction", 16), ("LargeTube", 6), ("MetalGrid", 6), ("Motor", 6), ("SmallTube", 8),
                       ("GWPlastic", 4), ("Computer", 2), ("SteelPlate", 8)],
    ("End", "Small"): [("SteelPlate", 29), ("Construction", 19), ("LargeTube", 7), ("MetalGrid", 7), ("Motor", 7), ("SmallTube", 10),
                       ("GWPlastic", 5), ("Computer", 3), ("SteelPlate", 10)],
}
for grid, src in (("Large", "LargeHydrogenEngine"), ("Small", "SmallHydrogenEngine")):
    for part, (name, z) in MOD_V16.items():
        desc = MOD_DESC[part] + MOD_HOW % GEN_MW[grid]
        make(src, "GWMarine%s%s" % (part, grid), name, desc, "GWMarine" + part, "GWMarine" + part, "GWMarineModular",
             edits=[marine_section(grid, part), resize(3, 4, z)], comps=MOD_COMPS[("Mid" if part == "Mid" else "End", grid)])


# ---- Diesel Generator (hydrogen engine type, burns Diesel) -------------------------------------------------------------
def engine(d):
    d = tag(d, "FuelInfos", """
                <FuelInfo>
                    <Id>
                        <TypeId>GasProperties</TypeId>
                        <SubtypeId>GWDiesel</SubtypeId>
                    </Id>
                </FuelInfo>
            """)
    d = tag(d, "MaxPowerOutput", "%g" % (num(d, "MaxPowerOutput") * 2))
    small = "<CubeSize>Small</CubeSize>" in d
    d = tag(d, "AnimationSpeed", "5" if not small else "8", add_after="FuelProductionToCapacityMultiplier")
    d = tag(d, "PistonAnimationMin", "-0.02" if small else "-0.05", add_after="AnimationSpeed")
    d = tag(d, "PistonAnimationMax", "0", add_after="PistonAnimationMin")
    d = tag(d, "PistonAnimationOffsets", "".join("\n                <float>%g</float>" % v for v in (0, 0.25, 0.5, 0.75, 0.75, 0, 0.25, 0.5)) + "\n            ",
            add_after="PistonAnimationMax")
    return d


for src, sub in [("LargeHydrogenEngine", "GWDieselGeneratorLarge"), ("SmallHydrogenEngine", "GWDieselGeneratorSmall")]:
    make(src, sub, "Diesel Generator", "Burns Diesel from Diesel Tanks for power. Twice the output of a hydrogen engine. Good backup power next to a Marine Diesel Engine.",
         "GWDieselGenerator", "GWDieselGenerator", "GWDieselGenerators", edits=[engine],
         comps=None)


def plastic_in_engine():
    for i, d in enumerate(blocks):
        if "GWDieselGenerator" in d:
            comps = [(s, int(c)) for s, c in re.findall(r'<Component Subtype="(\w+)" Count="(\d+)" />', d)]
            comps.insert(-1, ("GWPlastic", 6 if "Large" in d.split("</SubtypeId>")[0] else 1))
            blocks[i] = components(d, comps)


plastic_in_engine()


# ---- Catalytic Cracker (upgrade module): more output per kg from the tower, uses more power ------------------------
def cracker(d):
    d = tag(d, "Upgrades", """
                <MyUpgradeModuleInfo>
                    <UpgradeType>Effectiveness</UpgradeType>
                    <Modifier>%g</Modifier>
                    <ModifierType>Multiplicative</ModifierType>
                </MyUpgradeModuleInfo>
                <MyUpgradeModuleInfo>
                    <UpgradeType>PowerEfficiency</UpgradeType>
                    <Modifier>0.8</Modifier>
                    <ModifierType>Multiplicative</ModifierType>
                </MyUpgradeModuleInfo>
            """ % CRACKER_YIELD)
    return d


make("LargeEffectivenessModule", "GWCatalyticCracker", "Catalytic Cracker",
     "Upgrade module for the Oil Distillation Tower: cracks heavy oil into more product, +15% output per kg of Crude Oil, but the tower uses more power. Fits the tower's upgrade ports (back face).",
     "GWCatalyticCracker", "GWCatalyticCracker", "GWCatalyticCrackers",
     edits=[cracker],
     comps=[("SteelPlate", 80), ("Construction", 40), ("LargeTube", 10), ("SmallTube", 20), ("GWPlastic", 10), ("Motor", 4), ("Computer", 20), ("SteelPlate", 20)])


# ---- Diesel Jet Engines (atmospheric thruster type, burn Diesel) -------------------------------------------------
def jet(d):
    d = propeller(d)
    d = tag(d, "FuelConverter", """
                <FuelId>
                    <TypeId>GasProperties</TypeId>
                    <SubtypeId>GWDiesel</SubtypeId>
                </FuelId>
                <Efficiency>1</Efficiency>
            """, add_after="ThrusterType")
    d = tag(d, "MaxPowerConsumption", "%g" % round(num(d, "MaxPowerConsumption") * JET_POWER, 4))
    d = tag(d, "ForceMagnitude", "%d" % round(num(d, "ForceMagnitude") * JET_FORCE))
    d = tag(d, "FlameIdleColor", "\n                <X>0.9</X>\n                <Y>0.5</Y>\n                <Z>0.2</Z>\n                <W>0.5</W>\n            ")
    d = tag(d, "FlameFullColor", "\n                <X>1</X>\n                <Y>0.45</Y>\n                <Z>0.15</Z>\n                <W>0.7</W>\n            ")
    return d


for src, sub, name in [("LargeBlockLargeAtmosphericThrust", "GWDieselJetLargeLarge", "Large Diesel Jet Engine"),
                       ("LargeBlockSmallAtmosphericThrust", "GWDieselJetLargeSmall", "Diesel Jet Engine"),
                       ("SmallBlockLargeAtmosphericThrust", "GWDieselJetSmallLarge", "Large Diesel Jet Engine"),
                       ("SmallBlockSmallAtmosphericThrust", "GWDieselJetSmallSmall", "Diesel Jet Engine")]:
    make(src, sub, name, "Turbofan that burns Diesel from Diesel Tanks. Only works in atmosphere (like an atmospheric thruster), 25% more push, and sips fuel compared to Diesel Thrusters.",
         "GWDieselJet", "GWDieselJet" + sub[-5:], "GWDieselJets", edits=[jet, thrust_comps])

# ---- write SBC files ----------------------------------------------------------------------------------------------------
HEAD = '<?xml version="1.0" encoding="utf-8"?>\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n'
os.makedirs(os.path.join(MOD, "Data"), exist_ok=True)


def write(name, body):
    with open(os.path.join(MOD, "Data", name), "w", encoding="utf-8", newline="\r\n") as f:
        f.write(HEAD + body + "</Definitions>\n")


# ---- GW Caged Ladder (Ladder2 type: climbable; v0.6) -----------------------------------------------------------------
# The big oil blocks collide as solid boxes, so ladders drawn on them can't be climbed; this block goes next to them.
def _ladder_def(subtype_xml):
    for m_ in re.finditer(r"<Definition\b.*?</Definition>", CUBES, re.S):
        if "<TypeId>Ladder2</TypeId>" in m_.group(0) and subtype_xml in m_.group(0):
            return m_.group(0).replace("<SubtypeId />", "<SubtypeId></SubtypeId>")
    sys.exit("vanilla ladder not found: " + subtype_xml)


LADDER_DESC = ("Climbable caged ladder in the oil equipment's safety yellow. Stack it up the side of a Distillation Tower, "
               "Diesel Tank or Marine Engine to reach the top without a jetpack. Mounts on its back face.")
make("", "GWCagedLadder", "GW Caged Ladder", LADDER_DESC, "GWCagedLadder", "GWCagedLadder", "GWLadders",
     src_def=_ladder_def("<SubtypeId />"))
make("", "GWCagedLadderSmall", "GW Caged Ladder", LADDER_DESC, "GWCagedLadderSmall", "GWCagedLadder", "GWLadders",
     src_def=_ladder_def("<SubtypeId>LadderSmall</SubtypeId>"))


# ---- Sounds (v0.7): our own synthesised loops (sounds-src/make_sounds.py), one per kind of machine ------------------
sys.path.insert(0, os.path.join(HERE, "..", "sounds-src"))
import make_sounds  # noqa: E402
SOUNDS = {  # cue: (generator, max distance m, volume)
    "GWMarineV16": (make_sounds.marine_v16, 80, 1.0), "GWDieselGen": (make_sounds.diesel_gen, 45, 0.8),
    "GWShaftGen": (make_sounds.shaft_gen, 35, 0.6), "GWDriveShaft": (make_sounds.drive_shaft, 15, 0.35),
    "GWTower": (make_sounds.tower, 60, 0.8), "GWPump": (make_sounds.pump, 25, 0.5), "GWHeater": (make_sounds.heater, 25, 0.5),
}
for cue, (fn, _d, _v) in SOUNDS.items():
    x = make_sounds.norm(fn())
    make_sounds.save(cue + "_Loop", x)
    make_sounds.save(cue + "_Start", make_sounds.fade_in(x[: make_sounds.SR], 0.8))
    make_sounds.save(cue + "_End", make_sounds.fade_out(x[: make_sounds.SR], 0.9))
write("GWOil_Audio.sbc", "    <Sounds>\n" + "".join("""        <Sound>
            <Id>
                <TypeId>MyObjectBuilder_AudioDefinition</TypeId>
                <SubtypeId>%s</SubtypeId>
            </Id>
            <Category>BLOCK</Category>
            <MaxDistance>%d</MaxDistance>
            <UpdateDistance>%d</UpdateDistance>
            <Volume>%g</Volume>
            <Loopable>true</Loopable>
            <RealisticFilter>realShipFilter</RealisticFilter>
            <Waves>
                <Wave Type="D3">
                    <Start>Audio\\GWOil\\%s_Start.wav</Start>
                    <Loop>Audio\\GWOil\\%s_Loop.wav</Loop>
                    <End>Audio\\GWOil\\%s_End.wav</End>
                </Wave>
            </Waves>
        </Sound>
""" % (cue, d_, d_ + 10, v_, cue, cue, cue) for cue, (_f, d_, v_) in SOUNDS.items()) + "    </Sounds>\n")
BLOCK_SOUND = [("GWMarineEngine", "PrimarySound", "GWMarineV16"), ("GWMarineMid", "PrimarySound", "GWMarineV16"), ("GWMarineFront", "PrimarySound", "GWMarineV16"), ("GWMarineBack", "PrimarySound", "GWMarineV16"), ("GWDieselGenerator", "PrimarySound", "GWDieselGen"),
               ("GWShaftGenerator", "PrimarySound", "GWShaftGen"), ("GWDriveShaft", "PrimarySound", "GWDriveShaft"),
               ("GWOilDistillationTower", "PrimarySound", "GWTower"), ("GWOilFieldStill", "PrimarySound", "GWTower"),
               ("GWDieselPump", "GenerateSound", "GWPump"), ("GWFuelOilHeater", "GenerateSound", "GWHeater")]
for i, d in enumerate(blocks):
    sub_ = re.search(r"<SubtypeId>(.*?)</SubtypeId>", d).group(1)
    for pre, tg, cue in BLOCK_SOUND:
        if sub_.startswith(pre):
            blocks[i] = tag(d, tg, cue, add_after="DamagedSound")


write("GWOil_CubeBlocks.sbc", "    <CubeBlocks>\n        " + "\n        ".join(blocks) + "\n    </CubeBlocks>\n")

ITEMS = {
    # sub: (type, name, icon, mass, volume, model, symbol, material)
    "CrudeOil": ("Ore", "Crude Oil", "GWCrudeOil", 1, 0.37, "Models\\Components\\Sphere.mwm", "Oil", "Stone"),
    "GWRefinedDiesel": ("Ore", "Refined Diesel", "GWRefinedDiesel", 1, 0.25, "Models\\GWOil_GWItemRefinedDiesel.mwm", "Dsl", "Stone"),
    "GWFuelOil": ("Ore", "Fuel Oil", "GWFuelOil", 1, 0.2, "Models\\GWOil_GWItemFuelOil.mwm", "FO", "Stone"),
    "GWBitumen": ("Ingot", "Bitumen", "GWBitumen", 1, 0.1, "Models\\GWOil_GWItemBitumen.mwm", "Bit", "Metal"),
    "GWNaphtha": ("Ingot", "Naphtha", "GWNaphtha", 1, 0.25, "Models\\GWOil_GWItemNaphtha.mwm", "Nap", "Metal"),
}
items = []
for sub, (typ, name, icon, mass, vol, model, sym, mat) in ITEMS.items():
    items.append("""        <PhysicalItem>
            <Id>
                <TypeId>%s</TypeId>
                <SubtypeId>%s</SubtypeId>
            </Id>
            <DisplayName>%s</DisplayName>
            <Icon>Textures\\GUI\\Icons\\%s.dds</Icon>
            <Size>
                <X>0.07</X>
                <Y>0.07</Y>
                <Z>0.07</Z>
            </Size>
            <Mass>%g</Mass>
            <Volume>%g</Volume>
            <Model>%s</Model>
            <PhysicalMaterial>%s</PhysicalMaterial>
            <MinimumOfferAmount>1000</MinimumOfferAmount>
            <MaximumOfferAmount>10000</MaximumOfferAmount>
            <MinimumOrderAmount>1000</MinimumOrderAmount>
            <MaximumOrderAmount>20000</MaximumOrderAmount>
            <CanPlayerOrder>true</CanPlayerOrder>
            <CanPlayerOffer>true</CanPlayerOffer>
        </PhysicalItem>""" % (typ, sub, name, icon, mass, vol, model, mat))
items.append("""        <PhysicalItem xsi:type="MyObjectBuilder_OxygenContainerDefinition">
            <Id>
                <TypeId>GasContainerObject</TypeId>
                <SubtypeId>GWDieselCan</SubtypeId>
            </Id>
            <DisplayName>Diesel Jerry Can</DisplayName>
            <Description>Carries Diesel by hand. Fill it at a Diesel Pump or Diesel Tank, empty it into a vehicle's Diesel Tank. Optional: nothing needs it.</Description>
            <Icon>Textures\\GUI\\Icons\\GWOil_GWJerryCan.dds</Icon>
            <Size>
                <X>0.35</X>
                <Y>0.47</Y>
                <Z>0.17</Z>
            </Size>
            <Mass>4</Mass>
            <Volume>25</Volume>
            <Model>Models\\GWOil_GWJerryCan.mwm</Model>
            <PhysicalMaterial>Metal</PhysicalMaterial>
            <StoredGasId>
                <TypeId>GasProperties</TypeId>
                <SubtypeId>GWDiesel</SubtypeId>
            </StoredGasId>
            <Capacity>150</Capacity>
            <MinimumOfferAmount>5</MinimumOfferAmount>
            <MaximumOfferAmount>10</MaximumOfferAmount>
            <MinimumOrderAmount>20</MinimumOrderAmount>
            <MaximumOrderAmount>50</MaximumOrderAmount>
            <DepositAllEnabled>false</DepositAllEnabled>
            <CanPlayerOrder>true</CanPlayerOrder>
            <CanPlayerOffer>true</CanPlayerOffer>
        </PhysicalItem>""")
write("GWOil_PhysicalItems.sbc", "    <PhysicalItems>\n" + "\n".join(items) + "\n    </PhysicalItems>\n")

write("GWOil_Components.sbc", """    <Components>
        <Component>
            <Id>
                <TypeId>Component</TypeId>
                <SubtypeId>GWPlastic</SubtypeId>
            </Id>
            <DisplayName>Plastic</DisplayName>
            <Description>Made from Naphtha in an assembler. Used for seals and fuel lines in diesel and oil blocks.</Description>
            <Icon>Textures\\GUI\\Icons\\GWPlastic.dds</Icon>
            <Size>
                <X>0.2</X>
                <Y>0.1</Y>
                <Z>0.1</Z>
            </Size>
            <Mass>2</Mass>
            <Volume>2</Volume>
            <Model>Models\\GWOil_GWItemPlastic.mwm</Model>
            <PhysicalMaterial>Metal</PhysicalMaterial>
            <MaxIntegrity>15</MaxIntegrity>
            <DropProbability>0.5</DropProbability>
            <Health>10</Health>
            <MinimumOfferAmount>1000</MinimumOfferAmount>
            <MaximumOfferAmount>5000</MaximumOfferAmount>
            <MinimumOrderAmount>100</MinimumOrderAmount>
            <MaximumOrderAmount>1000</MaximumOrderAmount>
            <CanPlayerOrder>true</CanPlayerOrder>
            <CanPlayerOffer>true</CanPlayerOffer>
        </Component>
    </Components>
""")

write("GWOil_GasProperties.sbc", """    <GasProperties>
        <Gas>
            <Id>
                <TypeId>MyObjectBuilder_GasProperties</TypeId>
                <SubtypeId>GWDiesel</SubtypeId>
            </Id>
            <DisplayName>Diesel</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWDiesel.dds</Icon>
            <!-- MWh/litres (hydrogen 0.001556) -->
            <EnergyDensity>%g</EnergyDensity>
            <CanPlayerOffer>false</CanPlayerOffer>
        </Gas>
        <Gas>
            <Id>
                <TypeId>MyObjectBuilder_GasProperties</TypeId>
                <SubtypeId>GWShaftPower</SubtypeId>
            </Id>
            <DisplayName>Heated Fuel Oil</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWShaftPower.dds</Icon>
            <!-- 1 L = 1 MW for one second -->
            <EnergyDensity>%.7f</EnergyDensity>
            <CanPlayerOffer>false</CanPlayerOffer>
        </Gas>
    </GasProperties>
""" % (DIESEL_ENERGY, 1 / 3600))

res = "\n".join('                <Item Amount="%g" TypeId="%s" SubtypeId="%s" />' % (a, t, s) for t, s, a in DISTILL)
coke = "\n".join('                <Item Amount="%g" TypeId="%s" SubtypeId="%s" />' % (a, t, s) for t, s, a in COKING)
write("GWOil_Blueprints.sbc", """    <Blueprints>
        <Blueprint>
            <Id>
                <TypeId>BlueprintDefinition</TypeId>
                <SubtypeId>GWCrudeOilDistilling</SubtypeId>
            </Id>
            <DisplayName>Crude Oil distilling</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWCrudeOil.dds</Icon>
            <Prerequisites>
                <Item Amount="100" TypeId="Ore" SubtypeId="CrudeOil" />
            </Prerequisites>
            <Results>
%s
            </Results>
            <BaseProductionTimeInSeconds>4</BaseProductionTimeInSeconds>
            <IsPrimary>true</IsPrimary>
        </Blueprint>
        <Blueprint>
            <Id>
                <TypeId>BlueprintDefinition</TypeId>
                <SubtypeId>GWRefinedDieselToGas</SubtypeId>
            </Id>
            <DisplayName>Diesel</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWDiesel.dds</Icon>
            <Prerequisites>
                <Item Amount="1" TypeId="Ore" SubtypeId="GWRefinedDiesel" />
            </Prerequisites>
            <Result Amount="0.9" TypeId="Ingot" SubtypeId="Stone" />
            <BaseProductionTimeInSeconds>0.1</BaseProductionTimeInSeconds>
        </Blueprint>
        <Blueprint>
            <Id>
                <TypeId>BlueprintDefinition</TypeId>
                <SubtypeId>GWBitumenCoking</SubtypeId>
            </Id>
            <DisplayName>Bitumen coking</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWBitumen.dds</Icon>
            <Prerequisites>
                <Item Amount="10" TypeId="Ingot" SubtypeId="GWBitumen" />
            </Prerequisites>
            <Results>
%s
            </Results>
            <BaseProductionTimeInSeconds>3</BaseProductionTimeInSeconds>
        </Blueprint>
        <Blueprint>
            <Id>
                <TypeId>BlueprintDefinition</TypeId>
                <SubtypeId>GWFuelOilToShaft</SubtypeId>
            </Id>
            <DisplayName>Fuel Oil</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWFuelOil.dds</Icon>
            <Prerequisites>
                <Item Amount="1" TypeId="Ore" SubtypeId="GWFuelOil" />
            </Prerequisites>
            <Result Amount="0.9" TypeId="Ingot" SubtypeId="Stone" />
            <BaseProductionTimeInSeconds>0.1</BaseProductionTimeInSeconds>
        </Blueprint>
        <Blueprint>
            <Id>
                <TypeId>BlueprintDefinition</TypeId>
                <SubtypeId>GWPlasticComponent</SubtypeId>
            </Id>
            <DisplayName>Plastic</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWPlastic.dds</Icon>
            <Prerequisites>
                <Item Amount="3" TypeId="Ingot" SubtypeId="GWNaphtha" />
            </Prerequisites>
            <Result Amount="1" TypeId="Component" SubtypeId="GWPlastic" />
            <BaseProductionTimeInSeconds>2</BaseProductionTimeInSeconds>
            <IsPrimary>true</IsPrimary>
        </Blueprint>
        <Blueprint>
            <Id>
                <TypeId>BlueprintDefinition</TypeId>
                <SubtypeId>GWDieselCan</SubtypeId>
            </Id>
            <DisplayName>Diesel Jerry Can</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWOil_GWJerryCan.dds</Icon>
            <Prerequisites>
                <Item Amount="20" TypeId="Ingot" SubtypeId="Iron" />
                <Item Amount="2" TypeId="Component" SubtypeId="GWPlastic" />
            </Prerequisites>
            <Result Amount="1" TypeId="GasContainerObject" SubtypeId="GWDieselCan" />
            <BaseProductionTimeInSeconds>8</BaseProductionTimeInSeconds>
            <IsPrimary>true</IsPrimary>
        </Blueprint>
        <Blueprint>
            <Id>
                <TypeId>BlueprintDefinition</TypeId>
                <SubtypeId>GWDieselCanRefill</SubtypeId>
            </Id>
            <DisplayName>Diesel Jerry Can</DisplayName>
            <Icon>Textures\\GUI\\Icons\\GWOil_GWJerryCan.dds</Icon>
            <Prerequisites>
                <Item Amount="1" TypeId="GasContainerObject" SubtypeId="GWDieselCan" />
            </Prerequisites>
            <Result Amount="0.9" TypeId="Ingot" SubtypeId="Stone" />
            <BaseProductionTimeInSeconds>0.1</BaseProductionTimeInSeconds>
        </Blueprint>
    </Blueprints>
""" % (res, coke))

write("GWOil_BlueprintClasses.sbc", """    <BlueprintClasses>
        <Class>
            <Id>
                <TypeId>BlueprintClassDefinition</TypeId>
                <SubtypeId>GWOilDistilling</SubtypeId>
            </Id>
            <DisplayName>Crude Oil</DisplayName>
            <Description>Distils Crude Oil</Description>
            <Icon>Textures\\GUI\\Icons\\GWCrudeOil.dds</Icon>
            <HighlightIcon>Textures\\GUI\\Icons\\GWCrudeOil.dds</HighlightIcon>
            <FocusIcon>Textures\\GUI\\Icons\\GWCrudeOil.dds</FocusIcon>
            <InputConstraintIcon>Textures\\GUI\\Icons\\filter_ore.dds</InputConstraintIcon>
            <OutputConstraintIcon>Textures\\GUI\\Icons\\filter_ingot.dds</OutputConstraintIcon>
        </Class>
        <Class>
            <Id>
                <TypeId>BlueprintClassDefinition</TypeId>
                <SubtypeId>GWDieselFuel</SubtypeId>
            </Id>
            <DisplayName>Refined Diesel</DisplayName>
            <Description>Refined Diesel</Description>
            <Icon>Textures\\GUI\\Icons\\GWRefinedDiesel.dds</Icon>
            <HighlightIcon>Textures\\GUI\\Icons\\GWRefinedDiesel.dds</HighlightIcon>
            <FocusIcon>Textures\\GUI\\Icons\\GWRefinedDiesel.dds</FocusIcon>
            <InputConstraintIcon>Textures\\GUI\\Icons\\filter_ore.dds</InputConstraintIcon>
            <InputConstraintDescription>Refined Diesel</InputConstraintDescription>
        </Class>
        <Class>
            <Id>
                <TypeId>BlueprintClassDefinition</TypeId>
                <SubtypeId>GWEngineFuel</SubtypeId>
            </Id>
            <DisplayName>Fuel Oil</DisplayName>
            <Description>Fuel Oil</Description>
            <Icon>Textures\\GUI\\Icons\\GWFuelOil.dds</Icon>
            <HighlightIcon>Textures\\GUI\\Icons\\GWFuelOil.dds</HighlightIcon>
            <FocusIcon>Textures\\GUI\\Icons\\GWFuelOil.dds</FocusIcon>
            <InputConstraintIcon>Textures\\GUI\\Icons\\filter_ore.dds</InputConstraintIcon>
            <InputConstraintDescription>Fuel Oil</InputConstraintDescription>
        </Class>
        <Class>
            <Id>
                <TypeId>BlueprintClassDefinition</TypeId>
                <SubtypeId>GWDieselCans</SubtypeId>
            </Id>
            <DisplayName>Diesel Jerry Cans</DisplayName>
            <Description>Diesel Jerry Cans</Description>
            <Icon>Textures\\GUI\\Icons\\GWOil_GWJerryCan.dds</Icon>
            <HighlightIcon>Textures\\GUI\\Icons\\GWOil_GWJerryCan.dds</HighlightIcon>
            <FocusIcon>Textures\\GUI\\Icons\\GWOil_GWJerryCan.dds</FocusIcon>
            <InputConstraintIcon>Textures\\GUI\\Icons\\filter_ore.dds</InputConstraintIcon>
        </Class>
    </BlueprintClasses>
    <BlueprintClassEntries>
        <Entry Class="GWOilDistilling" BlueprintSubtypeId="GWCrudeOilDistilling" />
        <Entry Class="GWOilDistilling" BlueprintSubtypeId="GWBitumenCoking" />
        <Entry Class="GWEngineFuel" BlueprintSubtypeId="GWFuelOilToShaft" />
        <Entry Class="GWDieselFuel" BlueprintSubtypeId="GWRefinedDieselToGas" />
        <Entry Class="Components" BlueprintSubtypeId="GWPlasticComponent" />
        <Entry Class="GWDieselCans" BlueprintSubtypeId="GWDieselCanRefill" />
        <Entry Class="SimpleEquipment" BlueprintSubtypeId="GWDieselCan" />
        <Entry Class="EliteEquipment" BlueprintSubtypeId="GWDieselCan" />
    </BlueprintClassEntries>
""")

write("GWOil_VoxelMaterials.sbc", """    <VoxelMaterials>
        <VoxelMaterial xsi:type="MyObjectBuilder_Dx11VoxelMaterialDefinition">
            <Id>
                <TypeId>VoxelMaterialDefinition</TypeId>
                <SubtypeId>CrudeOil_01</SubtypeId>
            </Id>
            <MaterialTypeName>Rock</MaterialTypeName>
            <MinedOre>CrudeOil</MinedOre>
            <MinedOreRatio>5</MinedOreRatio>
            <CanBeHarvested>true</CanBeHarvested>
            <IsRare>true</IsRare>
            <SpawnsInAsteroids>true</SpawnsInAsteroids>
            <AsteroidGeneratorSpawnProbabilityMultiplier>3</AsteroidGeneratorSpawnProbabilityMultiplier>
            <!-- placeholder look: base-game dark stone textures until we make our own oil-rock textures -->
            <VoxelHandPreview>Textures\\Voxels\\Stone_05_Thumbnail.dds</VoxelHandPreview>
            <ColorMetalXZnY>Textures\\Voxels\\Stone_05_ForAxisXZ_cm.dds</ColorMetalXZnY>
            <NormalGlossXZnY>Textures\\Voxels\\Stone_05_ForAxisXZ_ng.dds</NormalGlossXZnY>
            <ExtXZnY>Textures\\Voxels\\Dummy_add.dds</ExtXZnY>
            <ColorMetalXZnYFar1>Textures\\Voxels\\Stone_05_ForAxisXZ_cm.dds</ColorMetalXZnYFar1>
            <NormalGlossXZnYFar1>Textures\\Voxels\\Stone_05_ForAxisXZ_ng.dds</NormalGlossXZnYFar1>
            <ExtXZnYFar1>Textures\\Voxels\\Dummy_add.dds</ExtXZnYFar1>
            <ColorMetalXZnYFar2>Textures\\Voxels\\Stone_05_ForAxisXZ_distance_cm.dds</ColorMetalXZnYFar2>
            <NormalGlossXZnYFar2>Textures\\Voxels\\Stone_05_ForAxisXZ_distance_ng.dds</NormalGlossXZnYFar2>
            <ExtXZnYFar2>Textures\\Voxels\\Dummy_add.dds</ExtXZnYFar2>
            <ExtDetailScale>0.005</ExtDetailScale>
            <InitialScale>2</InitialScale>
            <ScaleMultiplier>6</ScaleMultiplier>
            <InitialDistance>4</InitialDistance>
            <DistanceMultiplier>4</DistanceMultiplier>
            <Far3Distance>2000</Far3Distance>
            <Far3Color>
                <X>0.05</X>
                <Y>0.04</Y>
                <Z>0.03</Z>
                <W>1.0</W>
            </Far3Color>
            <LandingEffect>Landing_Jet_Ground_Dust</LandingEffect>
            <ColorKey Hex="#1E140A"/>
        </VoxelMaterial>
    </VoxelMaterials>
""")

# Build menu: one category plus variant groups (one G-menu slot per block family)
GROUP_NAMES = {
    "GWOilDistillers": ("Oil Distillers", "GWOilDistillationTower"),
    "GWDieselPumps": ("Diesel Pumps", "GWDieselPump"),
    "GWDieselTanks": ("Diesel Tanks", "GWDieselTank"),
    "GWFuelOilTanks": ("Fuel Oil Tanks", "GWFuelOilTank"),
    "GWDieselThrusters": ("Diesel Thrusters", "GWDieselThrust"),
    "GWMarineEngines": ("Marine Diesel Engines", "GWMarineEngine"),
    "GWShaftGenerators": ("Shaft Generators", "GWShaftGenerator"),
    "GWDriveShafts": ("Drive Shafts", "GWDriveShaft"),
    "GWMarineModular": ("Marine V16 Engines (Front / Link / Back)", "GWMarineMid"),
    "GWDieselGenerators": ("Diesel Generators", "GWDieselGenerator"),
    "GWCatalyticCrackers": ("Catalytic Cracker", "GWCatalyticCracker"),
    "GWDieselJets": ("Diesel Jet Engines", "GWDieselJet"),
    "GWLadders": ("GW Caged Ladder", "GWCagedLadder"),
}
cat = "\n".join("                <string>%s</string>" % i for i in cat_ids)
vg = []
for g, ids in groups.items():
    name, _ = GROUP_NAMES[g]
    icon = "GWOil_" + ids[0].split("/")[1]
    vg.append("""        <BlockVariantGroup>
            <Id Type="MyObjectBuilder_BlockVariantGroup" Subtype="%s" />
            <Icon>Textures\\GUI\\Icons\\%s.dds</Icon>
            <DisplayName>%s</DisplayName>
            <Description>GW Oil Industry</Description>
            <Blocks>
%s
            </Blocks>
        </BlockVariantGroup>""" % (g, icon, name, "\n".join('                <Block Type="MyObjectBuilder_%s" Subtype="%s" />' % tuple(i.split("/")) for i in ids)))
write("GWOil_BlockCategories.sbc", """    <CategoryClasses>
        <Category xsi:type="MyObjectBuilder_GuiBlockCategoryDefinition">
            <Id>
                <TypeId>GuiBlockCategoryDefinition</TypeId>
                <SubtypeId />
            </Id>
            <DisplayName>GW Oil Industry</DisplayName>
            <Name>GW Oil Industry</Name>
            <StrictSearch>true</StrictSearch>
            <ItemIds>
%s
            </ItemIds>
        </Category>
    </CategoryClasses>
    <BlockVariantGroups>
%s
    </BlockVariantGroups>
""" % (cat, "\n".join(vg)))

# ---- icons (256x256 DDS, drawn here) --------------------------------------------------------------------------------
ICON_DIR = os.path.join(MOD, "Textures", "GUI", "Icons")
os.makedirs(ICON_DIR, exist_ok=True)
S = 256
OIL, AMBER, ORANGE, STEEL, DARK = (24, 16, 10, 255), (240, 170, 40, 255), (235, 110, 25, 255), (150, 158, 165, 255), (55, 60, 66, 255)


def canvas():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def drop(dr, cx, cy, r, fill, outline=(255, 255, 255, 60)):
    dr.polygon([(cx, cy - 2.1 * r), (cx - r * 0.95, cy - r * 0.2), (cx + r * 0.95, cy - r * 0.2)], fill=fill)
    dr.ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill)
    dr.ellipse([cx - r * 0.45, cy - r * 0.35, cx - r * 0.15, cy + r * 0.05], fill=outline)


def barrel(dr, x0, y0, x1, y1, body, band):
    dr.rounded_rectangle([x0, y0, x1, y1], radius=14, fill=body)
    for t in (0.22, 0.5, 0.78):
        y = y0 + (y1 - y0) * t
        dr.rectangle([x0, y - 5, x1, y + 5], fill=band)


def flame(dr, cx, cy, h, w):
    dr.polygon([(cx, cy - h), (cx - w, cy), (cx - w * 0.4, cy + h * 0.25), (cx + w * 0.4, cy + h * 0.25), (cx + w, cy)], fill=ORANGE)
    dr.polygon([(cx, cy - h * 0.6), (cx - w * 0.5, cy), (cx, cy + h * 0.15), (cx + w * 0.5, cy)], fill=AMBER)


def save(im, name):
    im.save(os.path.join(ICON_DIR, name + ".dds"))


def ic_crude():
    im, dr = canvas()
    dr.polygon([(40, 200), (70, 120), (120, 90), (190, 100), (225, 160), (210, 215), (120, 230)], fill=(40, 34, 30, 255))
    dr.polygon([(70, 120), (120, 90), (150, 130), (100, 160)], fill=(70, 62, 55, 255))
    drop(dr, 150, 170, 38, OIL)
    return im


def ic_ingot(color):
    im, dr = canvas()
    dr.polygon([(40, 170), (90, 110), (220, 110), (200, 170)], fill=tuple(min(255, c + 40) for c in color[:3]) + (255,))
    dr.polygon([(40, 170), (200, 170), (200, 210), (40, 210)], fill=color)
    dr.polygon([(200, 170), (220, 110), (220, 150), (200, 210)], fill=tuple(max(0, c - 30) for c in color[:3]) + (255,))
    return im


def ic_diesel_ore():
    im, dr = canvas()
    barrel(dr, 70, 50, 186, 220, (180, 40, 30, 255), (120, 25, 20, 255))
    drop(dr, 128, 150, 22, AMBER)
    return im


def ic_gas():
    im, dr = canvas()
    drop(dr, 128, 150, 60, AMBER)
    return im


def ic_plastic():
    im, dr = canvas()
    dr.rounded_rectangle([50, 70, 206, 186], radius=30, fill=(225, 225, 215, 255))
    dr.rounded_rectangle([80, 100, 176, 156], radius=18, fill=(190, 200, 205, 255))
    return im


def ic_tower():
    im, dr = canvas()
    dr.rounded_rectangle([95, 20, 160, 236], radius=30, fill=STEEL)
    cols = [(250, 220, 120), (245, 190, 70), (235, 150, 60), (215, 100, 60), (150, 50, 50), (90, 50, 30)]
    for i, c in enumerate(cols):
        dr.rectangle([102, 45 + i * 30, 153, 68 + i * 30], fill=c + (255,))
    for i in range(4):
        dr.rectangle([160, 55 + i * 45, 225, 65 + i * 45], fill=DARK)
    dr.rectangle([30, 180, 95, 236], fill=(120, 60, 40, 255))
    return im


def ic_still():
    im, dr = canvas()
    dr.ellipse([50, 90, 170, 210], fill=(170, 110, 60, 255))
    dr.rectangle([100, 40, 120, 100], fill=(170, 110, 60, 255))
    dr.line([(110, 45), (210, 90), (210, 200)], fill=STEEL, width=12)
    flame(dr, 110, 240, 40, 35)
    return im


def ic_pump():
    im, dr = canvas()
    dr.rectangle([60, 60, 196, 220], fill=STEEL)
    dr.rectangle([75, 80, 181, 140], fill=DARK)
    drop(dr, 128, 185, 22, AMBER)
    dr.rectangle([196, 100, 236, 120], fill=DARK)
    return im


def ic_tank():
    im, dr = canvas()
    dr.rounded_rectangle([40, 50, 216, 216], radius=60, fill=(180, 40, 30, 255))
    dr.rectangle([40, 120, 216, 146], fill=(120, 25, 20, 255))
    drop(dr, 128, 125, 28, AMBER)
    return im


def ic_thrust():
    im, dr = canvas()
    dr.polygon([(70, 40), (186, 40), (210, 150), (46, 150)], fill=STEEL)
    dr.rectangle([90, 40, 166, 70], fill=DARK)
    flame(dr, 128, 200, 60, 70)
    dr.polygon([(80, 150), (176, 150), (128, 250)], fill=(60, 50, 45, 180))
    flame(dr, 128, 200, 50, 55)
    return im


def ic_plant():
    im, dr = canvas()
    dr.rectangle([30, 120, 210, 230], fill=STEEL)
    for x in (55, 110, 165):
        dr.rectangle([x, 50, x + 25, 120], fill=(170, 60, 50, 255))
        dr.ellipse([x - 10, 15, x + 35, 50], fill=(110, 110, 110, 200))
    dr.polygon([(150, 140), (125, 185), (145, 185), (130, 225), (180, 170), (158, 170), (175, 140)], fill=AMBER)
    return im


def ic_engine():
    im, dr = canvas()
    dr.rectangle([40, 90, 216, 210], fill=STEEL)
    for i in range(4):
        dr.rectangle([60 + i * 40, 50, 85 + i * 40, 95], fill=DARK)
    drop(dr, 100, 160, 24, AMBER)
    dr.polygon([(170, 120), (150, 160), (165, 160), (152, 195), (192, 150), (175, 150), (188, 120)], fill=AMBER)
    return im


# item icons: 3D renders of the item models (models-src/design_v4.py), like the game's own item icons
for icon, render in (("GWCrudeOil", "GWIconCrudeOil"), ("GWRefinedDiesel", "GWItemRefinedDiesel"), ("GWFuelOil", "GWItemFuelOil"),
                     ("GWBitumen", "GWItemBitumen"), ("GWNaphtha", "GWItemNaphtha"), ("GWPlastic", "GWItemPlastic"),
                     ("GWDiesel", "GWIconDiesel"), ("GWShaftPower", "GWIconShaftPower")):
    Image.open(os.path.join(ICONS_3D, render + ".png")).convert("RGBA").save(os.path.join(ICON_DIR, icon + ".dds"))
# block + jerry can icons: 3D renders of the models (SE style), converted to DDS
for png in sorted(glob.glob(os.path.join(ICONS_3D, "*.png"))):
    if os.path.basename(png).startswith(("GWItem", "GWIcon")):
        continue
    Image.open(png).convert("RGBA").save(os.path.join(ICON_DIR, "GWOil_" + os.path.basename(png)[:-4] + ".dds"))
missing = [i for i in cat_ids if not os.path.exists(os.path.join(ICON_DIR, "GWOil_" + i.split("/")[1] + ".dds"))]
if missing:
    sys.exit("no rendered icon for: " + ", ".join(missing))

# thumbnail + metadata
th = Image.new("RGB", (512, 512), (28, 22, 18))
d = ImageDraw.Draw(th)
for i, n in enumerate(["GWOil_GWOilDistillationTower", "GWOil_GWMarineEngineLarge", "GWOil_GWDieselThrustLargeLarge", "GWOil_GWDieselJetLargeLarge"]):
    ic = Image.open(os.path.join(ICON_DIR, n + ".dds")).resize((200, 200))
    th.paste(ic, (40 + (i % 2) * 232, 30 + (i // 2) * 210), ic)
try:
    font = ImageFont.truetype("DejaVuSans-Bold.ttf", 40)
except OSError:
    font = ImageFont.load_default()
d.text((256, 470), "GW Oil Industry", fill=(240, 170, 40), font=font, anchor="mm")
th.save(os.path.join(MOD, "thumb.jpg"), quality=90)
with open(os.path.join(MOD, "metadata.mod"), "w", encoding="utf-8") as f:
    f.write('<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>%s</ModVersion>\n</ModMetadata>\n' % VERSION)

print("blocks:", len(blocks))
for i in cat_ids:
    print("  ", i)
