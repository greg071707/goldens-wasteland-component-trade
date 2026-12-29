// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;

namespace GoldensWasteland.Water
{
    // Water settings. The same class is used by the GwWater server plugin (saved as Instance/GwWater.json) and
    // by the PC planet's mod script (saved in the world as Storage/<mod>/GwWater.xml), so both behave the same.
    // Change them in game with "!water set <name> <value>" (plugin) or "/water set <name> <value>" (PC script).
    //
    // Lists start empty (null) on purpose: XML and JSON readers add to a list that already has items, which
    // would double the defaults every restart. Clamp() fills in the defaults after loading.
    public class WaterSettings
    {
        public bool Enabled = true;

        // Which version of the defaults this file was last saved with (0 = older than 1.6). Clamp() brings settings that
        // still have an old default up to the new one; anything an admin changed stays as it is.
        public int SettingsVersion = 0;
        public const int CurrentSettingsVersion = 6;

        // Planets that have an ocean (planet generator subtype). Empty list or "*" = every planet.
        public List<string> Planets;

        // Sea level in metres above the planet's base radius. GW Wasteland S4 has its coastline at 0 m,
        // where the planet mod draws its water layer. If you change this, the visible water stays put.
        public double SeaLevelMeters = 0;

        // Float things on exactly the flat triangles the planet mod draws the sea with. Off = a perfect sphere.
        public bool MatchVisibleSurface = true;
        // Plugin only: the sea model, read from the server's Content folder (same triangles as the planet mod's copy).
        public string SurfaceModel = "Models/Environment/Sky/CloudSphere.mwm";

        // Lift of a grid with Ballast Tanks at slider 100 ("normal boat"), when fully under water, as a multiple of
        // its weight (2 = floats about half under). The tanks can never give more than their own lift (BallastLift).
        // Dropped items float with this too.
        public double Buoyancy = 2.0;
        // 1.3: lift of a grid WITHOUT working Ballast Tanks (hull only), times its weight. 0 = only Ballast Tanks
        // make things float: every other ship, rover and wreck sinks. 2 = the 1.2 behaviour (everything floats).
        public double HullBuoyancy = 0;
        // 0..1. Share of the lift spread over the grid's corners (keeps boats upright).
        public double SelfRighting = 0.5;
        // Share of speed lost per second at full depth ...
        public double LinearDrag = 0.6;
        // 1.4: the same, but forward and back along a ship's propellers. Lower = propellers move ships faster.
        // Sideways, and for ships without propellers, LinearDrag counts.
        public double ForwardDrag = 0.25;
        // 1.4: heavy ships glide. Above GlideFromTonnes the drag along the propellers shrinks with the ship's weight:
        // times (GlideFromTonnes / weight) ^ HeavyShipGlide. At 0.5 a 6,000 t ship has about an eighth of the drag per
        // tonne, so 10 large propellers bring it to 30 m/s. 0 = every tonne costs the same (propellers per tonne).
        public double HeavyShipGlide = 0.5;
        public double GlideFromTonnes = 100;
        // 1.4: above this speed (m/s) the water holds a propeller ship back hard, however many propellers it has, so
        // small boats stay steerable. 0 = no limit.
        public double PropellerTopSpeed = 45;
        // ... plus this much per m/s (fast boats top out around 15-20 m/s).
        public double QuadraticDrag = 0.02;
        // Extra damping on bobbing up and down.
        public double VerticalDrag = 0.8;
        // Share of spin lost per second.
        public double AngularDrag = 1.5;
        // 1.3: waves. Bobbing and rocking at the waterline die out this much faster (per second; strongest when half
        // in the water, nothing deep under water or out of it). Turning on the spot is not slowed. 0 = off.
        public double SurfaceDamping = 3.0;
        // Smallest height (m) used for a grid, so flat rafts don't bounce. 1.6: 0.6 instead of 2.5, which held small-grid
        // boats so deep that their deck was under water.
        public double MinGridHeight = 0.6;
        // Grids heavier than this (kg) sink. 0 = everything floats.
        public double MaxFloatingMassKg = 0;

        // Players float up and feel water drag.
        public bool FloatPlayers = true;
        public double PlayerBuoyancy = 1.3;
        public double PlayerDrag = 1.5;
        // 1.4: only push players who are really swimming, not while the jetpack is on or they stand on something.
        public bool CalmPlayers = true;
        // Keep players' hydrogen full while they swim, so the jetpack never runs dry at sea.
        public bool TopUpHydrogenInWater = false;

        // Dropped items and ore float too.
        public bool FloatItems = true;

        // How often (game ticks, 60 = 1 s) the water looks for new things near the sea.
        public int ScanIntervalTicks = 60;

        // ---- where there is NO water

        // The sea is one big sphere, so without this every hole below sea level would be full of water.
        // Places below the planet's original ground (mine shafts, tunnels, bases dug into the sea floor) are dry.
        public bool DryUnderground = true;
        // Players, items and small grids inside a closed grid (a submarine, an underwater base) stay dry:
        // they need a block of that grid above and below them.
        public bool DryInsideGrids = true;
        // Built-in dry areas for GW Wasteland S4: the two open-pit mines and the frozen-falls chasm go
        // 1,750 m below sea level but are not connected to the sea.
        public bool UseBuiltInDryZones = true;
        // More dry areas (admins: "!water dryhere <radius>" adds one where you stand).
        public List<DryZone> ExtraDryZones;

        // ---- submarines: Ballast Tank blocks (Space Ball blocks from the GW Ballast Tank mod)

        public bool Ballast = true;
        // Block subtypes that work as ballast tanks.
        public List<string> BallastSubtypes;
        // How fast the tanks fill or empty, in "times the grid's weight" per second.
        public double BallastChangePerSecond = 0.5;
        // 1.3: how much each tank can lift when it is fully under water and blown, in tonnes, as "Subtype=tonnes".
        // A 3x3x3 tank lifts 64 times a 1x1x1 tank (27 times the space), so one big tank beats many small ones.
        // A tank subtype that is not listed lifts DefaultBallastLiftTonnes.
        public List<string> BallastLift;
        public double DefaultBallastLiftTonnes = 40;
        // Extra lift (times the grid's weight) with the slider at 0 ("blow the tanks").
        public double BallastExtraLift = 1.0;

        // A small "Submarine" panel (depth, ballast, rising/sinking) for pilots of grids with ballast tanks.
        public bool SubmarineHud = true;
        // Players who switched that panel off ("!water hud off"), by Steam/Xbox id.
        public List<ulong> HudOff;

        // ---- waves (new in 1.6, plugin only; needs the GW Ballast Tank mod 1.3 and planet 1.9)

        // Real, moving waves around every player at sea, and ships that ride on them. Off until an admin turns it on.
        public bool Waves = false;
        // "calm" (half a metre), "normal" (1.5 m) or "storm" (3 m and up).
        public string WaveSize = "normal";
        // How fast the waves run, m/s.
        public double WaveSpeed = 6;
        // How much ships move with them: 1 = as the water does, 0 = not at all.
        public double WaveRocking = 1;
        // Where the sea is shallower than this (m) within 300 m of a player, his waves are calm, so the shoreline stays
        // where it is. 0 = the same waves everywhere.
        public double WaveShoreDepth = 10;
        // At most this many groups of players have waves around them at the same time.
        public int WavePatches = 4;

        // ---- haze under water (new in 1.7, plugin only; needs planet 2.0)

        // One sees a few dozen metres under water and no further, less the deeper it is, and it gets darker, as in a real
        // sea. Pilots see further, so they can steer, and dry rooms stay clear.
        public bool Haze = true;
        // "light", "normal" or "thick".
        public string HazeLook = "normal";
        // No daylight is left at this depth, m.
        public double HazeDarkMeters = 200;

        // ---- the deep (new in 1.5, plugin only)

        // No oxygen under the surface. Airtight rooms and cockpits, and closed helmets, work as usual.
        public bool NoOxygenUnderwater = true;
        // Blocks near the sea floor break. Off until an admin turns it on: what it breaks is gone for good.
        // "!water deep" lists what is in the zone, also while this is off.
        public bool CrushDepth = false;
        // 1.6: where. "floor" = the lowest CrushZoneMeters above the sea floor, wherever a ship is, so submarines can go
        // as deep as they like and only what lies on the bottom breaks. "depth" = everything deeper than CrushBelowMeters.
        // "deepest" = only the lowest CrushZoneMeters of the whole sea (the 1.5 way), measured up from
        // DeepestSeaFloorMeters below the planet's base radius (1,086 m on GW Wasteland S4, from its height maps).
        public string CrushWhere = "floor";
        public double CrushZoneMeters = 50;
        // "floor": water shallower than this never crushes, so docks and anything near the beach are safe.
        public double CrushMinDepthMeters = 40;
        public double CrushBelowMeters = 100;
        public double DeepestSeaFloorMeters = 1086;
        // A ship that enters the zone is only warned for this long ...
        public double CrushGraceSeconds = 60;
        // ... then it comes apart block by block, the first ones at once, the last one after about this long.
        public double CrushMinutes = 2;
        // Pilots are warned this far above the zone.
        public double CrushWarnMeters = 30;
        // Work per tick over all grids together: blocks pressed, and blocks that may break.
        public int CrushBlocksPerTick = 12;
        public int CrushBreaksPerTick = 2;

        // ---- thrusters and propellers (new in 1.3)

        // false: thrusters (hydrogen, ion, atmospheric) under water are switched off by the water and switched back
        // on when they come out. Only propellers push a ship under water.
        public bool ThrustersWorkUnderwater = false;
        // Propeller blocks (electric thrusters from the GW Ballast Tank mod). They only work in water.
        public List<string> PropellerSubtypes;
        public bool PropellersNeedWater = true;

        // ---- calm water for players (new in 1.4, server plugin)

        // A pilot's own game guesses his ship's motion without knowing about the water, so it jerks. On: while his
        // ship is in the water he sees the server's motion instead (smooth, but steering reacts a ping later).
        public bool SmoothPilotInWater = true;

        // ---- performance and lag protection (new in 1.2)

        // Above this many grids in the water, grids are updated in turns (every 2nd, 3rd or 4th tick, each with a
        // bigger step) so the cost stays flat. 0 = never.
        public int MaxGridsEveryTick = 120;
        // Loose debris (this many blocks or fewer and no cockpit or seat) is updated every 4th tick only.
        // 0 = treat debris like any other grid.
        public int DebrisMaxBlocks = 3;
        // When the server's sim speed stays below this, the water updates half as often to help it recover.
        // 0 = never.
        public double LowSimSpeed = 0.6;
        // Plugin only: when the water costs more than this (ms per tick, 5 s average) it updates less often. 0 = never.
        public double CostBudgetMs = 1.5;
        // At most this many dropped items float at once (the rest sink as usual). 0 = no items float.
        public int MaxFloatingItems = 300;

        public static readonly string[] DefaultPlanets = { "GWWastelandS4" };
        public static readonly string[] DefaultBallastSubtypes =
            { "GW_BallastTankLarge", "GW_BallastTank3x3Large", "GW_BallastTankSmall", "GW_BallastTank3x3Small" };
        public static readonly string[] DefaultBallastLift =
            { "GW_BallastTankLarge=40", "GW_BallastTank3x3Large=2560", "GW_BallastTankSmall=1", "GW_BallastTank3x3Small=64" };
        public static readonly string[] DefaultPropellerSubtypes = { "GW_PropellerLarge", "GW_PropellerSmall" };

        public const int MaxExtraDryZones = 64;
        public const int MaxListEntries = 32;
        public const int MaxHudOffEntries = 10000;
        public const int MaxThrustersOff = 50000; // thrusters the water switched off are kept by the host, not here

        // Puts every setting back into a safe range. Bad values (typos in the json, NaN, Infinity, huge numbers)
        // could otherwise throw grids into space or crash the physics, so nothing is trusted as written.
        public void Clamp()
        {
            if (SettingsVersion < CurrentSettingsVersion) Upgrade();
            if (Planets == null) Planets = new List<string>(DefaultPlanets);
            Planets = Distinct(Planets);
            if (BallastSubtypes == null) BallastSubtypes = new List<string>(DefaultBallastSubtypes);
            BallastSubtypes = Distinct(BallastSubtypes);
            // a 1.2 config lists only the two small tanks: add the new 3x3x3 tanks so they work after an upgrade
            foreach (var d in DefaultBallastSubtypes)
                if (!BallastSubtypes.Exists(x => x.Equals(d, StringComparison.OrdinalIgnoreCase)) && BallastSubtypes.Count < MaxListEntries)
                    BallastSubtypes.Add(d);
            if (BallastLift == null) BallastLift = new List<string>(DefaultBallastLift);
            BallastLift = Distinct(BallastLift);
            BallastLift.RemoveAll(x => { string n; double t; return !ParseLift(x, out n, out t); });
            if (PropellerSubtypes == null) PropellerSubtypes = new List<string>(DefaultPropellerSubtypes);
            PropellerSubtypes = Distinct(PropellerSubtypes);

            if (ExtraDryZones == null) ExtraDryZones = new List<DryZone>();
            ExtraDryZones.RemoveAll(z => z == null || !z.Sanitize());
            if (ExtraDryZones.Count > MaxExtraDryZones) ExtraDryZones.RemoveRange(MaxExtraDryZones, ExtraDryZones.Count - MaxExtraDryZones);
            if (HudOff == null) HudOff = new List<ulong>();
            var seen = new HashSet<ulong>();
            HudOff.RemoveAll(id => id == 0 || !seen.Add(id));
            if (HudOff.Count > MaxHudOffEntries) HudOff.RemoveRange(0, HudOff.Count - MaxHudOffEntries);
            if (string.IsNullOrWhiteSpace(SurfaceModel) || !SurfaceModel.EndsWith(".mwm", StringComparison.OrdinalIgnoreCase) || SurfaceModel.Contains(".."))
                SurfaceModel = "Models/Environment/Sky/CloudSphere.mwm";

            ScanIntervalTicks = Range(ScanIntervalTicks, 1, 600);
            SeaLevelMeters = Range(SeaLevelMeters, -5000, 5000, 0);
            Buoyancy = Range(Buoyancy, 0, 10, 2.0);
            SelfRighting = Range(SelfRighting, 0, 1, 0.5);
            LinearDrag = Range(LinearDrag, 0, 10, 0.6);
            ForwardDrag = Range(ForwardDrag, 0, 10, 0.25);
            HeavyShipGlide = Range(HeavyShipGlide, 0, 1, 0.5);
            GlideFromTonnes = Range(GlideFromTonnes, 1, 1000000, 100);
            PropellerTopSpeed = Range(PropellerTopSpeed, 0, 300, 45);
            QuadraticDrag = Range(QuadraticDrag, 0, 1, 0.02);
            VerticalDrag = Range(VerticalDrag, 0, 10, 0.8);
            AngularDrag = Range(AngularDrag, 0, 10, 1.5);
            SurfaceDamping = Range(SurfaceDamping, 0, 20, 3.0);
            MinGridHeight = Range(MinGridHeight, 0.2, 100, 0.6);
            MaxFloatingMassKg = Range(MaxFloatingMassKg, 0, 1e10, 0);
            PlayerBuoyancy = Range(PlayerBuoyancy, 0, 5, 1.3);
            PlayerDrag = Range(PlayerDrag, 0, 20, 1.5);
            BallastChangePerSecond = Range(BallastChangePerSecond, 0.01, 100, 0.5);
            HullBuoyancy = Range(HullBuoyancy, 0, 10, 0);
            DefaultBallastLiftTonnes = Range(DefaultBallastLiftTonnes, 0, 1e6, 40);
            BallastExtraLift = Range(BallastExtraLift, 0, 5, 1.0);
            MaxGridsEveryTick = Range(MaxGridsEveryTick, 0, 100000);
            DebrisMaxBlocks = Range(DebrisMaxBlocks, 0, 50);
            LowSimSpeed = Range(LowSimSpeed, 0, 0.95, 0.6);
            CostBudgetMs = Range(CostBudgetMs, 0, 50, 1.5);
            MaxFloatingItems = Range(MaxFloatingItems, 0, 5000);
            WaveSize = WaveName(WaveSize) ?? "normal";
            WaveSpeed = Range(WaveSpeed, 0, 15, 6);
            WaveRocking = Range(WaveRocking, 0, 2, 1);
            WaveShoreDepth = Range(WaveShoreDepth, 0, 200, 10);
            WavePatches = Range(WavePatches, 0, 8);
            HazeLook = HazeName(HazeLook) ?? "normal";
            HazeDarkMeters = Range(HazeDarkMeters, 30, 2000, 200);
            CrushWhere = CrushPlace(CrushWhere) ?? "floor";
            CrushZoneMeters = Range(CrushZoneMeters, 0, 5000, 50);
            CrushMinDepthMeters = Range(CrushMinDepthMeters, 5, 5000, 40);
            CrushBelowMeters = Range(CrushBelowMeters, 5, 20000, 100);
            DeepestSeaFloorMeters = Range(DeepestSeaFloorMeters, 0, 20000, 1086);
            CrushMinutes = Range(CrushMinutes, 0.1, 1440, 2);
            CrushGraceSeconds = Range(CrushGraceSeconds, 0, 3600, 60);
            CrushWarnMeters = Range(CrushWarnMeters, 0, 1000, 30);
            CrushBlocksPerTick = Range(CrushBlocksPerTick, 1, 200);
            CrushBreaksPerTick = Range(CrushBreaksPerTick, 1, 50);
        }

        // Settings saved by an older version hold that version's defaults, so a better default would never arrive.
        private void Upgrade()
        {
            // 1.6: the crush zone follows the sea floor, is thinner and works faster
            if (CrushZoneMeters == 200) CrushZoneMeters = 50;
            if (CrushMinutes == 10) CrushMinutes = 2;
            if (CrushWarnMeters == 100) CrushWarnMeters = 30;
            // 1.6: small-grid boats float with their deck above the water
            if (MinGridHeight == 2.5) MinGridHeight = 0.6;
            SettingsVersion = CurrentSettingsVersion;
        }

        // "calm", "normal" or "storm"; null when it is none of them.
        public static string WaveName(string s)
        {
            if (s == null) return null;
            s = s.Trim().ToLowerInvariant();
            return s == "calm" || s == "normal" || s == "storm" ? s : null;
        }

        // "light", "normal" or "thick"; null when it is none of them.
        public static string HazeName(string s)
        {
            if (s == null) return null;
            s = s.Trim().ToLowerInvariant();
            return s == "light" || s == "normal" || s == "thick" ? s : null;
        }

        // "floor", "depth" or "deepest"; null when it is none of them.
        public static string CrushPlace(string s)
        {
            if (s == null) return null;
            s = s.Trim().ToLowerInvariant();
            return s == "floor" || s == "depth" || s == "deepest" ? s : null;
        }

        // A finite number inside [min, max]; NaN or Infinity becomes the default.
        public static double Range(double v, double min, double max, double fallback)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) v = fallback;
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public static int Range(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        // "Subtype=tonnes" -> name and tonnes (0 to 1,000,000). false when the entry is not usable.
        public static bool ParseLift(string entry, out string subtype, out double tonnes)
        {
            subtype = null; tonnes = 0;
            if (string.IsNullOrWhiteSpace(entry)) return false;
            int eq = entry.IndexOf('=');
            if (eq <= 0 || eq >= entry.Length - 1) return false;
            subtype = entry.Substring(0, eq).Trim();
            if (subtype.Length == 0) return false;
            if (!double.TryParse(entry.Substring(eq + 1).Trim(), System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out tonnes)) return false;
            if (double.IsNaN(tonnes) || double.IsInfinity(tonnes) || tonnes < 0 || tonnes > 1e6) return false;
            return true;
        }

        // The country looks of the Ballast Tank mod are named GW_BallastTank_<country>_<L|S><1|3>. Each one counts and lifts as the
        // plain tank of its grid and size, so new looks need no setting. null for every other block.
        public static string PlainTankOf(string subtype)
        {
            if (subtype == null || !subtype.StartsWith("GW_BallastTank_", StringComparison.Ordinal)) return null;
            if (subtype.EndsWith("_L1", StringComparison.Ordinal)) return "GW_BallastTankLarge";
            if (subtype.EndsWith("_L3", StringComparison.Ordinal)) return "GW_BallastTank3x3Large";
            if (subtype.EndsWith("_S1", StringComparison.Ordinal)) return "GW_BallastTankSmall";
            if (subtype.EndsWith("_S3", StringComparison.Ordinal)) return "GW_BallastTank3x3Small";
            return null;
        }

        // Lift of one tank of this subtype, in kg (fully under water, fully blown).
        public double LiftKgOf(string subtype)
        {
            if (BallastLift != null && subtype != null)
                foreach (var e in BallastLift)
                {
                    string n; double t;
                    if (ParseLift(e, out n, out t) && n.Equals(subtype, StringComparison.OrdinalIgnoreCase)) return t * 1000.0;
                }
            string plain = PlainTankOf(subtype);
            if (plain != null) return LiftKgOf(plain);
            return DefaultBallastLiftTonnes * 1000.0;
        }

        public bool AllPlanets
        {
            get { return Planets == null || Planets.Count == 0 || Planets.Contains("*"); }
        }

        private static List<string> Distinct(List<string> list)
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in list)
            {
                if (string.IsNullOrWhiteSpace(s)) continue;
                var t = s.Trim();
                if (seen.Add(t)) result.Add(t);
                if (result.Count >= MaxListEntries) break;
            }
            return result;
        }
    }

    // A round area where the sea has no effect, as seen from the planet's centre.
    // X, Y, Z: direction from the planet centre (any length). RadiusMeters: size at sea level.
    // Probe (optional): a spot that must really be below sea level for the area to switch on, so a dry area
    // never removes real sea if the planet is changed. Leave the probe at 0, 0, 0 to skip that check.
    public class DryZone
    {
        public string Name = "";
        public string Planet = "";   // planet generator subtype; empty = any planet
        public double X, Y, Z;
        public double RadiusMeters = 1000;
        public double ProbeX, ProbeY, ProbeZ;
        public double ProbeMaxHeight = -100; // the ground at the probe must be at least this far below sea level

        // false when the area is unusable (no direction); otherwise puts its numbers into a safe range
        public bool Sanitize()
        {
            X = WaterSettings.Range(X, -1e9, 1e9, 0);
            Y = WaterSettings.Range(Y, -1e9, 1e9, 0);
            Z = WaterSettings.Range(Z, -1e9, 1e9, 0);
            if (X * X + Y * Y + Z * Z < 1e-12) return false;
            RadiusMeters = WaterSettings.Range(RadiusMeters, 10, 50000, 1000);
            ProbeX = WaterSettings.Range(ProbeX, -1e9, 1e9, 0);
            ProbeY = WaterSettings.Range(ProbeY, -1e9, 1e9, 0);
            ProbeZ = WaterSettings.Range(ProbeZ, -1e9, 1e9, 0);
            ProbeMaxHeight = WaterSettings.Range(ProbeMaxHeight, -100000, 100000, -100);
            if (Name == null) Name = "";
            if (Name.Length > 64) Name = Name.Substring(0, 64);
            if (Planet == null) Planet = "";
            return true;
        }

        public DryZone Copy()
        {
            return new DryZone
            {
                Name = Name, Planet = Planet, X = X, Y = Y, Z = Z, RadiusMeters = RadiusMeters,
                ProbeX = ProbeX, ProbeY = ProbeY, ProbeZ = ProbeZ, ProbeMaxHeight = ProbeMaxHeight
            };
        }
    }
}
