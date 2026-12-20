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

        // Planets that have an ocean (planet generator subtype). Empty list or "*" = every planet.
        public List<string> Planets;

        // Sea level in metres above the planet's base radius. GW Wasteland S4 has its coastline at 0 m,
        // where the planet mod draws its water layer. If you change this, the visible water stays put.
        public double SeaLevelMeters = 0;

        // Float things on exactly the flat triangles the planet mod draws the sea with. Off = a perfect sphere.
        public bool MatchVisibleSurface = true;
        // Plugin only: the sea model, read from the server's Content folder (same triangles as the planet mod's copy).
        public string SurfaceModel = "Models/Environment/Sky/CloudSphere.mwm";

        // Lift when a grid is fully under water, as a multiple of its weight. 2 = floats about half under.
        public double Buoyancy = 2.0;
        // 0..1. Share of the lift spread over the grid's corners (keeps boats upright).
        public double SelfRighting = 0.5;
        // Share of speed lost per second at full depth ...
        public double LinearDrag = 0.6;
        // ... plus this much per m/s (fast boats top out around 15-20 m/s).
        public double QuadraticDrag = 0.02;
        // Extra damping on bobbing up and down.
        public double VerticalDrag = 0.8;
        // Share of spin lost per second.
        public double AngularDrag = 1.5;
        // Smallest height (m) used for a grid, so flat rafts don't bounce.
        public double MinGridHeight = 2.5;
        // Grids heavier than this (kg) sink. 0 = everything floats.
        public double MaxFloatingMassKg = 0;

        // Players float up and feel water drag.
        public bool FloatPlayers = true;
        public double PlayerBuoyancy = 1.3;
        public double PlayerDrag = 1.5;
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
        // How much grid one working tank can control, in tonnes (0 = no limit). Big subs need more tanks.
        public double BallastTonnesPerLargeTank = 1000;
        public double BallastTonnesPerSmallTank = 50;
        // Extra lift (times the grid's weight) with the slider at 0 ("blow the tanks").
        public double BallastExtraLift = 1.0;

        // A small "Submarine" panel (depth, ballast, rising/sinking) for pilots of grids with ballast tanks.
        public bool SubmarineHud = true;
        // Players who switched that panel off ("!water hud off"), by Steam/Xbox id.
        public List<ulong> HudOff;

        public static readonly string[] DefaultPlanets = { "GWWastelandS4" };
        public static readonly string[] DefaultBallastSubtypes = { "GW_BallastTankLarge", "GW_BallastTankSmall" };

        public void Clamp()
        {
            if (Planets == null) Planets = new List<string>(DefaultPlanets);
            Planets = Distinct(Planets);
            if (BallastSubtypes == null) BallastSubtypes = new List<string>(DefaultBallastSubtypes);
            BallastSubtypes = Distinct(BallastSubtypes);
            if (ExtraDryZones == null) ExtraDryZones = new List<DryZone>();
            ExtraDryZones.RemoveAll(z => z == null);
            if (HudOff == null) HudOff = new List<ulong>();
            var seen = new HashSet<ulong>();
            HudOff.RemoveAll(id => !seen.Add(id));
            if (SurfaceModel == null) SurfaceModel = "Models/Environment/Sky/CloudSphere.mwm";

            if (ScanIntervalTicks < 1) ScanIntervalTicks = 1;
            if (ScanIntervalTicks > 600) ScanIntervalTicks = 600;
            if (Buoyancy < 0) Buoyancy = 0;
            if (SelfRighting < 0) SelfRighting = 0;
            if (SelfRighting > 1) SelfRighting = 1;
            if (MinGridHeight < 0.5) MinGridHeight = 0.5;
            if (LinearDrag < 0) LinearDrag = 0;
            if (QuadraticDrag < 0) QuadraticDrag = 0;
            if (VerticalDrag < 0) VerticalDrag = 0;
            if (AngularDrag < 0) AngularDrag = 0;
            if (PlayerBuoyancy < 0) PlayerBuoyancy = 0;
            if (PlayerDrag < 0) PlayerDrag = 0;
            if (BallastChangePerSecond < 0.01) BallastChangePerSecond = 0.01;
            if (BallastChangePerSecond > 100) BallastChangePerSecond = 100;
            if (BallastTonnesPerLargeTank < 0) BallastTonnesPerLargeTank = 0;
            if (BallastTonnesPerSmallTank < 0) BallastTonnesPerSmallTank = 0;
            if (BallastExtraLift < 0) BallastExtraLift = 0;
            if (BallastExtraLift > 5) BallastExtraLift = 5;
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
