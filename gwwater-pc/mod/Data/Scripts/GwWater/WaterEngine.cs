// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;
using BallastBlock = SpaceEngineers.Game.ModAPI.IMySpaceBall;
using IngameBallastBlock = SpaceEngineers.Game.ModAPI.Ingame.IMySpaceBall;
using LandingGear = SpaceEngineers.Game.ModAPI.IMyLandingGear;
using TimerBlock = SpaceEngineers.Game.ModAPI.IMyTimerBlock;

namespace GoldensWasteland.Water
{
    // 1.6: moving waves on top of the flat sea. The server plugin has them (gwwater/src/Waves.cs); the PC script leaves
    // this empty, so its sea stays flat. Points are measured from the planet's centre.
    public interface ISeaWaves
    {
        // Water above (+) or below (-) the calm sea at this point, m. rise: how fast it is coming up, m/s.
        double At(long ocean, Vector3D p, out double rise);
        // The water under a ship: the flat piece that fits best between "along" and "across" (level, half as long and
        // half as wide as the ship). lift: how high it is at the middle. tilt: which way it slopes up, metres per metre.
        // false when the sea is calm there.
        bool Under(long ocean, Vector3D middle, Vector3D along, Vector3D across, int points, out double lift, out Vector3D tilt);
        // What a ship under way meets: how high the water under it is (the mean of some points along its length) at
        // heights.Length moments, "seconds" apart, the middle one now. meets: how fast it goes against the waves, m/s.
        // false when the sea is calm there.
        bool Ahead(long ocean, Vector3D middle, Vector3D along, int points, Vector3D speed, double seconds, double[] heights, out Vector3D meets);
        // No wave is higher than this (m above the calm sea); 0 when there are none.
        double Highest { get; }
        // The calm sea lies this far above the water the planet mod draws, m (waves are laid on top of it).
        double Shift { get; }
    }

    // The water itself: buoyancy, drag, dry places and submarine ballast tanks.
    //
    // One copy of this file is used by two programs:
    //  - the GwWater Torch plugin (server only, works for Xbox players because the server moves every grid), and
    //  - the PC planet's mod script (single player, PC servers, and each PC player's own ship for smooth motion).
    // It only uses the mod API, so it compiles in both. The host program loads the settings, reads the sea
    // model, and calls Update() 60 times a second on the game thread.
    public class WaterEngine
    {
        public const string Version = "1.8.0";

        // In-process message id shared by the plugin and the PC script, so they never both push things up.
        public const long ModMessageId = 4721347213L;
        public const string PluginTag = "GwWater.Plugin";
        public const string ScriptTag = "GwWater.Script";

        public const float Dt = 1f / 60f;

        public WaterSettings Settings = new WaterSettings();
        public SeaSurface Surface;
        public string SurfaceInfo = "not loaded";

        // true: float every grid, player and item (server or single player). false: a PC client that only
        // predicts its own ship and character.
        public bool IsServer = true;

        // true: do nothing (the PC script steps aside when the server plugin is running).
        public bool Suspended;
        public string SuspendedWhy = "";

        // Bump after changing Settings so cached planets, dry areas and tank lists are rebuilt.
        public int Revision;

        public Action<string> Log = delegate { };

        // numbers for status messages
        public int GridsInWater, SubsInWater, PlayersInWater, ItemsInWater, Candidates, DryNow;

        // Lag protection (1.2): grids are updated every Stride ticks (1 = every tick). StrideWhy says why it is more.
        public int Stride = 1;
        public string StrideWhy = "";
        public int GridErrors;

        // Grids a player is steering in the water right now (replaced once a second, never changed in place, so the
        // host may read it from another thread). The host keeps those players' games from guessing the ship's motion.
        public HashSet<long> PilotedInWater = new HashSet<long>();
        // 1.5: the grids and oceans of the last scan, for the host's own checks (replaced, never changed in place).
        public IMyCubeGrid[] GridsNow = new IMyCubeGrid[0];
        public Ocean[] OceansNow = new Ocean[0];
        // 1.5: extra words for the depth line of the Submarine panel.
        public Func<Ocean, Vector3D, string> DepthNote;
        // 1.6: the host's waves, or null for a flat sea.
        public ISeaWaves Waves;
        // 1.6: the planet mod's own water is a sphere this many times as big as the sea level's (0.99996 = 2.5 m lower).
        public double WaterScale = 1;
        private double _simRatio = 1;
        private int _costStep;

        // ------------------------------------------------------------------ built-in dry areas

        // GW Wasteland S4 has three places below sea level that are not connected to the sea. Directions are
        // from the planet centre (planet frame = world axes). The probe is the deepest spot of each pit.
        public static readonly DryZone[] BuiltInDryZones =
        {
            new DryZone { Name = "Open-pit mine A", Planet = "GWWastelandS4", X = 0.29651, Y = -0.0002, Z = -0.95503, RadiusMeters = 4450,
                          ProbeX = 0.30051, ProbeY = 0.01165, ProbeZ = -0.95371, ProbeMaxHeight = -100 },
            new DryZone { Name = "Open-pit mine B", Planet = "GWWastelandS4", X = 0.86248, Y = -0.0002, Z = -0.50609, RadiusMeters = 4450,
                          ProbeX = 0.86355, ProbeY = 0.01223, ProbeZ = -0.50412, ProbeMaxHeight = -100 },
            new DryZone { Name = "Frozen falls chasm", Planet = "GWWastelandS4", X = 0.1811, Y = 0.9805, Z = 0.0763, RadiusMeters = 3750,
                          ProbeX = 0.17815, ProbeY = 0.97769, ProbeZ = 0.11129, ProbeMaxHeight = -100 },
        };

        // ------------------------------------------------------------------ data

        public class Ocean
        {
            public MyPlanet Planet;
            public long Id;
            public Vector3D Center;
            public double SeaRadius;
            public string Name;
            public ISeaWaves Waves;      // 1.6: null = the sea is flat
            public readonly List<Zone> Zones = new List<Zone>();

            // Signed height of a point above the calm sea (negative = under it), on the same flat
            // triangles the players see. Also gives the local water plane.
            public double Calm(Vector3D p, SeaSurface surface, out Vector3D normal, out double planeOffset)
            {
                var rel = p - Center;
                double r = rel.Length();
                double shift = Waves == null ? 0 : Waves.Shift;
                if (surface == null || r < 1)
                {
                    normal = r < 1 ? Vector3D.Up : rel / r;
                    planeOffset = SeaRadius + shift;
                    return r - planeOffset;
                }
                int hint = -1;
                double d;
                surface.PlaneAt(rel / r, ref hint, out normal, out d);
                planeOffset = d * SeaRadius + shift;
                return Vector3D.Dot(normal, rel) - planeOffset;
            }

            public double Calm(Vector3D p, SeaSurface surface)
            {
                Vector3D n; double off;
                return Calm(p, surface, out n, out off);
            }

            // The same above the water as it is right now, with its waves.
            public double Height(Vector3D p, SeaSurface surface, out double rise)
            {
                rise = 0;
                double h = Calm(p, surface);
                return Waves == null || h > 60 || h < -200 ? h : h - Waves.At(Id, p - Center, out rise);
            }

            public double Height(Vector3D p, SeaSurface surface)
            {
                double rise;
                return Height(p, surface, out rise);
            }

            // How far above the calm sea something can still be in the water.
            public double Room { get { return Waves == null ? 0 : Waves.Highest; } }

            public Zone DryZoneAt(Vector3D p)
            {
                if (Zones.Count == 0) return null;
                var d = p - Center;
                double len = d.Length();
                if (len < 1) return null;
                d /= len;
                for (int i = 0; i < Zones.Count; i++)
                {
                    var z = Zones[i];
                    if (z.Active && Vector3D.Dot(d, z.Dir) >= z.CosLimit) return z;
                }
                return null;
            }
        }

        public class Zone
        {
            public string Name;
            public Vector3D Dir;
            public double CosLimit;
            public double RadiusMeters;
            public bool Active;
            public bool BuiltIn;
            public int ExtraIndex = -1;
            public double ProbeHeight = double.NaN;
        }

        // Grids joined by rotors, pistons, connectors or landing gear share one set of tanks.
        public class BallastGroup
        {
            public long RootId;
            public int Tanks, Working;
            public double Slider = double.NaN;   // lift-weighted setting of the switched-on tanks, 0..200
            public double Authority;              // 0..1: share of the wanted lift the tanks can give fully under water
            public int Functional;                // tanks not wrecked (a wrecked tank is flooded: no lift)
            public double CapFull;                // kg the tanks lift fully under water and blown
            public double CapAvail;               // kg they lift right now (only the part of each tank under water counts)
            public int CapTick = -1000;
            public readonly List<BallastBlock> TankList = new List<BallastBlock>();
            public readonly List<double> TankLift = new List<double>();   // kg, per tank
            public readonly List<double> TankHeight = new List<double>(); // m, per tank (1x1x1 or 3x3x3)
            public double Mass;                   // kg, moving grids of the group
            public double Target, Current;        // lift as a multiple of weight
            public double VirtualKg;              // the tanks' own "virtual mass": the game pulls it down, the water cancels it
            public double Trim;                   // hold-depth trim (multiple of weight), only while holding
            public bool Holding;                  // slider in the hold band and the tanks fully in control
            public bool Fresh = true;
            public bool Moored;                   // 1.6: joined to a station or locked to the ground: waves don't move it
            public int ScanStamp = -1, AdvanceTick = -1, TrimTick = -1;
            public readonly HashSet<long> Members = new HashSet<long>();
        }

        private class GridFloater
        {
            public IMyCubeGrid Grid;
            public Ocean Ocean;
            public BallastGroup Group;
            public string Dry;          // null = real sea; else why it is dry
            public bool InWater;
            public double Submerged;
            public bool Debris;         // a few loose blocks: updated less often
            public bool Broken;         // threw an error: skipped until the next scan
            public bool HasPlane;       // 1.6: the water as this ship feels it right now (its own flat piece of a wave)
            public Vector3D Plane;
            public double PlaneOffset;
            public bool HasLift;        // 1.8: the water pushes it up right now, at LiftAt (grid-local, from the centre of mass)
            public Vector3D LiftAt;
            public int Phase;           // fixed turn order under lag protection (from the entity id, so a rescan keeps it)
        }

        // 1.6: how a ship sits on the waves. Kept by grid id, because the floaters are made new at every scan.
        private class Ride
        {
            public int Tick = -100000;
            public double Lift, Rise;       // the water under it: metres above the calm sea, and how fast that grows (m/s)
            public Vector3D Tilt, Turn;     // which way it slopes up (metres per metre), and how fast that turns (rad/s)
            public int WayTick = -100000;   // a ship under way: its height on its way over the waves, how fast it climbs, how steep
            public double WayLift, WayRise;
            public Vector3D WayTilt;
        }

        private struct ItemFloater
        {
            public IMyEntity Entity;
            public Ocean Ocean;
        }

        private class TankCache
        {
            public int BlocksCount = -1, Revision = -1, Stamp, Age;
            public Vector3 PropellerAxis;       // grid-local direction most propeller force works along; zero = none
            public float PropellerForce;        // N along that axis, all propellers
            public readonly List<BallastBlock> Tanks = new List<BallastBlock>();
            public readonly List<IMyThrust> Thrusters = new List<IMyThrust>();
            public readonly List<LandingGear> Gears = new List<LandingGear>();
            public int HullBlocks = -1, HullTick;   // 1.6: when the box below was worked out
            public Vector3D HullMiddle, HullHalf;   // grid-local, metres (see HullOf)
        }

        private class HudState
        {
            public bool Visible;
            public long Seat;
            public int Stamp;
            public readonly string[] Lines = new string[HudLines];
        }

        private const int HudLines = 6;
        private const string HudTitle = "Submarine";

        private int _tick, _scan, _seenRevision = -1, _hudStamp, _h2Timer;
        private readonly List<Ocean> _oceans = new List<Ocean>();
        private readonly Dictionary<long, Ocean> _oceanById = new Dictionary<long, Ocean>();
        private readonly List<GridFloater> _grids = new List<GridFloater>();
        private readonly Dictionary<long, GridFloater> _floaterById = new Dictionary<long, GridFloater>();
        // tick of each grid's last update: under lag protection the push covers exactly the ticks since then
        private readonly Dictionary<long, int> _lastFloatTick = new Dictionary<long, int>();
        private readonly HashSet<long> _piloted = new HashSet<long>();              // grids with someone at the controls
        private readonly Dictionary<long, int> _pilotedWetAt = new Dictionary<long, int>();
        private readonly List<ItemFloater> _items = new List<ItemFloater>();
        private readonly List<bool> _itemDry = new List<bool>();
        private readonly List<IMyCubeGrid> _shelters = new List<IMyCubeGrid>();
        private readonly Dictionary<long, BallastGroup> _groups = new Dictionary<long, BallastGroup>();
        private readonly Dictionary<long, TankCache> _tankCache = new Dictionary<long, TankCache>();
        private readonly Dictionary<string, double> _maxMass = new Dictionary<string, double>();
        private readonly Dictionary<long, HudState> _hud = new Dictionary<long, HudState>();
        private readonly Dictionary<long, Ride> _rides = new Dictionary<long, Ride>();
        private readonly List<IMyPlayer> _players = new List<IMyPlayer>();
        private readonly List<IMyVoxelBase> _voxels = new List<IMyVoxelBase>();
        private readonly HashSet<IMyEntity> _scratch = new HashSet<IMyEntity>();
        private readonly List<IMyCubeGrid> _groupScratch = new List<IMyCubeGrid>();
        private readonly List<long> _removeScratch = new List<long>();
        private readonly HashSet<long> _seenScratch = new HashSet<long>();
        private readonly Vector3D[] _corners = new Vector3D[8];
        private readonly double[] _cornerDepth = new double[8];
        private readonly string[] _lines = new string[HudLines];
        private static readonly List<BallastBlock> NoTanks = new List<BallastBlock>();
        private static readonly List<IMyThrust> NoThrusters = new List<IMyThrust>();
        private readonly Func<IMyEntity, bool> _collect;
        private readonly Func<IMyVoxelBase, bool> _isPlanet = v => v is MyPlanet;
        private IMyCubeGrid _clientGrid;

        private bool _scanSoon, _attached;

        // 1.3: thrusters the water switched off (block ids). The host saves them (SaveThrustersOff) so they are
        // switched back on after a restart too; a thruster a player switched off himself is never touched.
        private readonly HashSet<long> _thrustOff = new HashSet<long>();
        private readonly HashSet<long> _thrustSeen = new HashSet<long>();
        private readonly List<long> _thrustScratch = new List<long>();
        private readonly Dictionary<long, int> _notifyGrid = new Dictionary<long, int>();   // grid id -> 1 thrusters, 2 propellers
        private readonly Dictionary<long, int> _notifiedAt = new Dictionary<long, int>();   // player identity -> tick
        public bool ThrustersDirty;
        public int ThrustersOffCount { get { return _thrustOff.Count; } }
        private int _lastScan = int.MinValue / 2;

        public WaterEngine()
        {
            _collect = e => { Collect(e); return false; };
        }

        // Call when the session has loaded / before it unloads: a grid that appears (pasted, spawned, or split off
        // by damage) is picked up within a few ticks instead of at the next regular scan.
        public void Attach()
        {
            if (_attached || MyAPIGateway.Entities == null) return;
            MyAPIGateway.Entities.OnEntityAdd += OnEntityAdded;
            MyVisualScriptLogicProvider.TimerBlockTriggeredEntityName += OnTimer;
            _attached = true;
        }

        public void Detach()
        {
            if (!_attached) return;
            if (MyAPIGateway.Entities != null) MyAPIGateway.Entities.OnEntityAdd -= OnEntityAdded;
            MyVisualScriptLogicProvider.TimerBlockTriggeredEntityName -= OnTimer;
            _attached = false;
        }

        private void OnEntityAdded(IMyEntity e)
        {
            if (e is IMyCubeGrid) _scanSoon = true;
        }

        // ------------------------------------------------------------------ update (game thread)

        public void Update()
        {
            if (Settings == null) return;
            if (!Settings.Enabled || Suspended)
            {
                if (_hud.Count > 0) HideAllHud();
                if (_thrustOff.Count > 0 && IsServer) RestoreAllThrusters();
                if (PilotedInWater.Count > 0) PilotedInWater = new HashSet<long>();
                GridsInWater = SubsInWater = PlayersInWater = ItemsInWater = DryNow = 0;
                _lastScan = _tick - 1000000;
                return;
            }
            if (_seenRevision != Revision)
            {
                _seenRevision = Revision;
                _oceanById.Clear(); _tankCache.Clear(); _maxMass.Clear();
                _lastScan = _tick - 1000000;
            }
            _tick++;
            if (_tick - _lastScan >= Settings.ScanIntervalTicks || (_scanSoon && _tick - _lastScan >= 5))
            {
                _scanSoon = false;
                _lastScan = _tick;
                Scan();
            }
            if (_oceans.Count == 0) return;

            if (_tick % 60 == 0) UpdateStride();
            if (IsServer && _tick % 20 == 5) UpdatePiloted();
            int stride = Stride;

            int g = 0, subs = 0;
            for (int i = 0; i < _grids.Count; i++)
            {
                var f = _grids[i];
                if (f.Broken) continue;
                // the tanks fill and empty every tick, whether or not the grid is updated this tick
                if (f.Group != null && f.Group.AdvanceTick != _tick)
                {
                    f.Group.Current = Approach(f.Group.Current, f.Group.Target, Settings.BallastChangePerSecond * Dt);
                    f.Group.AdvanceTick = _tick;
                }
                int s = f.Debris ? Math.Max(stride, 4) : stride;
                if (s <= 1 || (f.Phase + _tick) % s == 0)
                {
                    try { FloatGrid(f, StepsSinceLast(f, s)); }
                    catch (Exception e)
                    {
                        // one broken grid must never stop the water for everybody else
                        f.Broken = true; f.InWater = false;
                        if (++GridErrors <= 5)
                            Log("GwWater: skipped a grid after an error (" + SafeName(f.Grid) + "): " + e.Message);
                    }
                }
                if (f.InWater)
                {
                    g++;
                    if (f.Group != null && f.Group.Working > 0) subs++;
                }
            }
            GridsInWater = g; SubsInWater = subs;

            if (IsServer && Settings.FloatItems && (stride <= 1 || _tick % 2 == 0))
            {
                int it = 0;
                float itemStep = stride <= 1 ? Dt : Dt * 2;
                for (int i = 0; i < _items.Count; i++)
                    if (!_itemDry[i] && FloatSimple(_items[i].Entity, _items[i].Ocean, 0.5, Settings.Buoyancy, Settings.LinearDrag * 2, itemStep)) it++;
                ItemsInWater = it;
            }
            else if (!Settings.FloatItems) ItemsInWater = 0;

            int playerStride = stride <= 1 ? 2 : 4;
            if (Settings.FloatPlayers && _tick % playerStride == 0) FloatPlayers(Dt * playerStride);
            if (IsServer && _tick % 60 == 30) UpdateHud();
            if (IsServer && _tick % 30 == 15) ThrusterPass();
        }

        // ------------------------------------------------------------------ lag protection

        // The host (plugin) reports its average cost every few seconds. Above the budget the water updates less
        // often, one step at a time; well below it, it goes back to normal.
        public void ReportCost(double avgMs)
        {
            if (Settings.CostBudgetMs <= 0) { _costStep = 0; return; }
            if (avgMs > Settings.CostBudgetMs && _costStep < 3) _costStep++;
            else if (avgMs < Settings.CostBudgetMs * 0.4 && _costStep > 0) _costStep--;
        }

        // How many ticks this grid's push must cover: the real time since its last update (the turn order shifts
        // when the stride changes), or one turn when it was not updated lately.
        private int StepsSinceLast(GridFloater f, int s)
        {
            long id = f.Grid.EntityId;
            int last, steps = s;
            if (_lastFloatTick.TryGetValue(id, out last))
            {
                int gap = _tick - last;
                if (gap >= 1 && gap <= 2 * s) steps = gap;
            }
            _lastFloatTick[id] = _tick;
            return steps;
        }

        private void UpdateStride()
        {
            if (!IsServer) { Stride = 1; StrideWhy = ""; return; }
            float ratio = 1;
            try { ratio = MyAPIGateway.Physics.SimulationRatio; } catch (Exception) { ratio = 1; }
            if (float.IsNaN(ratio) || ratio <= 0) ratio = 1;
            _simRatio = _simRatio * 0.7 + Math.Min(1.0, ratio) * 0.3; // smoothed: one slow second does not count

            int stride = 1;
            var why = new StringBuilder();
            int max = Settings.MaxGridsEveryTick;
            if (max > 0 && _grids.Count > max)
            {
                stride = (_grids.Count + max - 1) / max;
                why.Append(_grids.Count).Append(" grids near the sea");
            }
            if (Settings.LowSimSpeed > 0 && _simRatio < Settings.LowSimSpeed)
            {
                stride *= 2;
                if (why.Length > 0) why.Append(", ");
                why.AppendFormat(CultureInfo.InvariantCulture, "sim speed {0:0.00}", _simRatio);
            }
            if (_costStep > 0)
            {
                stride += _costStep;
                if (why.Length > 0) why.Append(", ");
                why.Append("over the cost budget");
            }
            Stride = Math.Max(1, Math.Min(4, stride));
            StrideWhy = Stride > 1 ? why.ToString() : "";
        }

        private static string SafeName(IMyCubeGrid g)
        {
            try { return g == null ? "?" : g.DisplayName + " " + g.EntityId; } catch (Exception) { return "?"; }
        }

        private static bool Finite(Vector3 v)
        {
            return !(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z) ||
                     float.IsInfinity(v.X) || float.IsInfinity(v.Y) || float.IsInfinity(v.Z));
        }

        private static bool Finite(Vector3D v)
        {
            return !(double.IsNaN(v.X) || double.IsNaN(v.Y) || double.IsNaN(v.Z) ||
                     double.IsInfinity(v.X) || double.IsInfinity(v.Y) || double.IsInfinity(v.Z));
        }

        // ------------------------------------------------------------------ finding what is near the water

        private void RefreshOceans()
        {
            _oceans.Clear();
            _seenScratch.Clear();
            _voxels.Clear();
            if (MyAPIGateway.Session == null || MyAPIGateway.Session.VoxelMaps == null) return;
            MyAPIGateway.Session.VoxelMaps.GetInstances(_voxels, _isPlanet);
            foreach (var v in _voxels)
            {
                var planet = v as MyPlanet;
                if (planet == null || planet.MarkedForClose || planet.Closed || planet.Generator == null) continue;
                var sub = planet.Generator.Id.SubtypeName;
                if (!Settings.AllPlanets && !Contains(Settings.Planets, sub)) continue;
                Ocean o;
                if (!_oceanById.TryGetValue(planet.EntityId, out o))
                {
                    o = BuildOcean(planet, sub);
                    _oceanById[planet.EntityId] = o;
                }
                o.Center = planet.PositionComp.GetPosition();
                o.Waves = Waves;
                _oceans.Add(o);
                _seenScratch.Add(planet.EntityId);
            }
            _voxels.Clear();
            if (_oceanById.Count > _oceans.Count)
            {
                _removeScratch.Clear();
                foreach (var id in _oceanById.Keys) if (!_seenScratch.Contains(id)) _removeScratch.Add(id);
                foreach (var id in _removeScratch) _oceanById.Remove(id);
            }
        }

        private Ocean BuildOcean(MyPlanet planet, string sub)
        {
            var o = new Ocean
            {
                Planet = planet,
                Id = planet.EntityId,
                Center = planet.PositionComp.GetPosition(),
                SeaRadius = (planet.AverageRadius + Settings.SeaLevelMeters) * WaterScale,
                Name = sub
            };
            if (Settings.UseBuiltInDryZones)
                foreach (var z in BuiltInDryZones) AddZone(o, z, true, -1);
            for (int i = 0; i < Settings.ExtraDryZones.Count; i++) AddZone(o, Settings.ExtraDryZones[i], false, i);
            int on = 0;
            foreach (var z in o.Zones) if (z.Active) on++;
            if (o.Zones.Count > 0)
                Log("GwWater: " + sub + ": " + on + " of " + o.Zones.Count + " dry areas on. " + ZoneSummary(o));
            return o;
        }

        private void AddZone(Ocean o, DryZone z, bool builtIn, int index)
        {
            if (z == null) return;
            if (!string.IsNullOrEmpty(z.Planet) && !z.Planet.Equals(o.Name, StringComparison.OrdinalIgnoreCase)) return;
            var dir = new Vector3D(z.X, z.Y, z.Z);
            if (dir.LengthSquared() < 1e-12) return;
            dir.Normalize();
            double angle = Math.Min(Math.PI, Math.Max(0, z.RadiusMeters) / Math.Max(1, o.SeaRadius));
            var zone = new Zone
            {
                Name = string.IsNullOrEmpty(z.Name) ? (builtIn ? "dry area" : "extra dry area " + (index + 1)) : z.Name,
                Dir = dir,
                CosLimit = Math.Cos(angle),
                RadiusMeters = z.RadiusMeters,
                BuiltIn = builtIn,
                ExtraIndex = index,
                Active = true
            };
            var probe = new Vector3D(z.ProbeX, z.ProbeY, z.ProbeZ);
            if (probe.LengthSquared() > 1e-12)
            {
                probe.Normalize();
                zone.ProbeHeight = TerrainHeight(o, probe);
                // only remove water where the ground really is below sea level: never cover real sea
                zone.Active = zone.ProbeHeight <= z.ProbeMaxHeight;
            }
            o.Zones.Add(zone);
        }

        // Height of the planet's original ground (before any digging) straight above/below a direction,
        // relative to sea level, in metres.
        public double TerrainHeight(Ocean o, Vector3D dir)
        {
            double h = 0;
            for (int i = 0; i < 10; i++)
            {
                var s = o.Planet.GetClosestSurfacePointGlobal(o.Center + dir * (o.SeaRadius + h));
                double nh = (s - o.Center).Length() - o.SeaRadius;
                if (Math.Abs(nh - h) < 0.5) return nh;
                h = nh;
            }
            return h;
        }

        // A point at least 2 m below the planet's original ground: a mine shaft, a tunnel or a dug-in base. No sea there.
        public bool IsUnderground(Ocean o, Vector3D p)
        {
            var s = o.Planet.GetClosestSurfacePointGlobal(p);
            return (p - o.Center).Length() < (s - o.Center).Length() - 2.0;
        }

        public void Scan()
        {
            _scan++;
            RefreshOceans();
            _grids.Clear(); _items.Clear(); _itemDry.Clear(); _shelters.Clear(); _floaterById.Clear();
            DryNow = 0;
            if (_oceans.Count == 0) { Candidates = 0; return; }

            _clientGrid = IsServer ? null : ControlledGrid();
            _scratch.Clear();
            MyAPIGateway.Entities.GetEntities(_scratch, _collect);
            _scratch.Clear();

            if (!IsServer && _clientGrid != null)
            {
                // a client predicts its own ship and anything joined to it by rotors, pistons or hinges
                _groupScratch.Clear();
                MyAPIGateway.GridGroups.GetGroup(_clientGrid, GridLinkTypeEnum.Mechanical, _groupScratch);
                if (_groupScratch.Count == 0) _groupScratch.Add(_clientGrid);
                foreach (var g in _groupScratch)
                {
                    if (g == null || g.MarkedForClose || g.Physics == null || g.IsStatic || !g.Physics.Enabled) continue;
                    var o = NearOcean(g, 150);
                    if (o == null) continue;
                    var f = new GridFloater { Grid = g, Ocean = o, Phase = (int)(g.EntityId & 0xFFFF) };
                    _grids.Add(f);
                    _floaterById[g.EntityId] = f;
                }
            }

            for (int i = 0; i < _grids.Count; i++) PrepareGrid(_grids[i]);

            if (IsServer)
                for (int i = 0; i < _items.Count; i++)
                {
                    var e = _items[i].Entity;
                    var o = _items[i].Ocean;
                    var pos = e.WorldAABB.Center;
                    bool dry = o.Calm(pos, Surface) < 0.5 + o.Room && DryReason(o, pos, UpAt(pos, o), null) != null;
                    _itemDry.Add(dry);
                    if (dry) DryNow++;
                }

            // forget groups and tank lists not seen for a while
            _removeScratch.Clear();
            foreach (var kv in _groups) if (_scan - kv.Value.ScanStamp > 3) _removeScratch.Add(kv.Key);
            foreach (var id in _removeScratch) _groups.Remove(id);
            _removeScratch.Clear();
            foreach (var kv in _tankCache) if (_scan - kv.Value.Stamp > 3) _removeScratch.Add(kv.Key);
            foreach (var id in _removeScratch) _tankCache.Remove(id);
            _removeScratch.Clear();
            foreach (var kv in _lastFloatTick) if (!_floaterById.ContainsKey(kv.Key)) _removeScratch.Add(kv.Key);
            foreach (var id in _removeScratch) { _lastFloatTick.Remove(id); _rides.Remove(id); }

            Candidates = _grids.Count + _items.Count;
            GridsNow = _shelters.ToArray();
            OceansNow = _oceans.ToArray();
        }

        private void Collect(IMyEntity e)
        {
            if (e == null || e.MarkedForClose || e.Closed || e.Physics == null) return;
            var grid = e as IMyCubeGrid;
            if (grid != null)
            {
                var o = NearOcean(e, 150);
                if (o == null) return;
                _shelters.Add(grid);
                if (!IsServer || grid.IsStatic || !e.Physics.Enabled) return;
                var f = new GridFloater { Grid = grid, Ocean = o, Debris = IsDebris(grid), Phase = (int)(grid.EntityId & 0xFFFF) };
                _grids.Add(f);
                _floaterById[grid.EntityId] = f;
                return;
            }
            if (IsServer && e is IMyFloatingObject && e.Physics.Enabled && _items.Count < Settings.MaxFloatingItems)
            {
                var o = NearOcean(e, 150);
                if (o != null) _items.Add(new ItemFloater { Entity = e, Ocean = o });
            }
        }

        // A few loose blocks with no cockpit, seat or remote control: wreckage that only needs to bob about.
        private bool IsDebris(IMyCubeGrid grid)
        {
            int max = Settings.DebrisMaxBlocks;
            var mg = grid as MyCubeGrid;
            if (max <= 0 || mg == null || mg.BlocksCount > max) return false;
            foreach (var b in mg.GetFatBlocks())
                if (b is IMyShipController) return false;
            return true;
        }

        private static IMyCubeGrid ControlledGrid()
        {
            if (MyAPIGateway.Session == null) return null;
            var ctrl = MyAPIGateway.Session.ControlledObject;
            if (ctrl == null || ctrl.Entity == null) return null;
            var block = ctrl.Entity as IMyCubeBlock;
            return block != null ? block.CubeGrid : null;
        }

        private Ocean NearOcean(IMyEntity e, double margin)
        {
            var vol = e.WorldVolume;
            for (int i = 0; i < _oceans.Count; i++)
            {
                var o = _oceans[i];
                double d = (vol.Center - o.Center).Length();
                if (d - vol.Radius < o.SeaRadius * 1.001 + margin && d > o.SeaRadius - 3000) return o;
            }
            return null;
        }

        public Ocean OceanAt(Vector3D pos)
        {
            if (_oceans.Count == 0) RefreshOceans();
            Ocean best = null; double bestD = double.MaxValue;
            for (int i = 0; i < _oceans.Count; i++)
            {
                var o = _oceans[i];
                double d = Math.Abs((pos - o.Center).Length() - o.SeaRadius);
                if (d < bestD) { bestD = d; best = o; }
            }
            return best;
        }

        public static Vector3D UpAt(Vector3D pos, Ocean o)
        {
            float interference;
            Vector3 gravity = MyAPIGateway.Physics.CalculateNaturalGravityAt(pos, out interference);
            float g = gravity.Length();
            if (g > 0.01f) return -gravity / g;
            var r = pos - o.Center;
            double len = r.Length();
            return len > 1 ? r / len : Vector3D.Up;
        }

        // ------------------------------------------------------------------ dry places

        // Why a point under the sea surface is dry, or null when it is real sea.
        public string DryReason(Ocean o, Vector3D p, Vector3D up, HashSet<long> ignoreGrids)
        {
            var z = o.DryZoneAt(p);
            if (z != null) return z.Name + " (dry area)";
            if (Settings.DryUnderground && IsUnderground(o, p)) return "underground";
            if (Settings.DryInsideGrids)
            {
                var g = ShelterAt(p, up, ignoreGrids);
                if (g != null) return "inside " + g.DisplayName;
            }
            return null;
        }

        public IMyCubeGrid ShelterAt(Vector3D p, Vector3D up, HashSet<long> ignoreGrids)
        {
            for (int i = 0; i < _shelters.Count; i++)
            {
                var g = _shelters[i];
                if (g == null || g.MarkedForClose || g.Closed) continue;
                if (ignoreGrids != null && ignoreGrids.Contains(g.EntityId)) continue;
                if (g.WorldAABB.Contains(p) == ContainmentType.Disjoint) continue;
                if (Encloses(g, p, up)) return g;
            }
            return null;
        }

        // True when the grid has a block above and below the point (within 20 m), or a block right there.
        public static bool Encloses(IMyCubeGrid g, Vector3D p, Vector3D up)
        {
            Vector3I c = g.WorldToGridInteger(p);
            if (g.CubeExists(c)) return true;
            var m = g.WorldMatrix;
            double du = Vector3D.Dot(m.Up, up), dr = Vector3D.Dot(m.Right, up), db = Vector3D.Dot(m.Backward, up);
            Vector3I step;
            if (Math.Abs(du) >= Math.Abs(dr) && Math.Abs(du) >= Math.Abs(db)) step = du > 0 ? Vector3I.Up : Vector3I.Down;
            else if (Math.Abs(dr) >= Math.Abs(db)) step = dr > 0 ? Vector3I.Right : Vector3I.Left;
            else step = db > 0 ? Vector3I.Backward : Vector3I.Forward;
            int n = g.GridSizeEnum == MyCubeSize.Large ? 8 : 40;
            bool roof = false;
            for (int k = 1; k <= n; k++)
                if (g.CubeExists(c + step * k)) { roof = true; break; }
            if (!roof) return false;
            for (int k = 1; k <= n; k++)
                if (g.CubeExists(c - step * k)) return true;
            return false;
        }

        // ------------------------------------------------------------------ ballast tanks

        private void PrepareGrid(GridFloater f)
        {
            var grid = f.Grid;
            _groupScratch.Clear();
            MyAPIGateway.GridGroups.GetGroup(grid, GridLinkTypeEnum.Physical, _groupScratch);
            if (_groupScratch.Count == 0) _groupScratch.Add(grid);
            long root = grid.EntityId;
            foreach (var g in _groupScratch) if (g != null && g.EntityId < root) root = g.EntityId;

            BallastGroup bg;
            if (!_groups.TryGetValue(root, out bg)) { bg = new BallastGroup { RootId = root }; _groups[root] = bg; }
            if (bg.ScanStamp != _scan)
            {
                bg.ScanStamp = _scan;
                bg.Members.Clear();
                foreach (var g in _groupScratch) if (g != null) bg.Members.Add(g.EntityId);
                ComputeBallast(bg, _groupScratch);
            }
            f.Group = bg;

            f.Dry = null;
            if (grid.Physics == null) return;
            var com = grid.Physics.CenterOfMassWorld;
            if (f.Ocean.Calm(com, Surface) < 1.0 + f.Ocean.Room)
            {
                f.Dry = DryReason(f.Ocean, com, UpAt(com, f.Ocean), bg.Members);
                if (f.Dry != null) DryNow++;
            }
        }

        private void ComputeBallast(BallastGroup bg, List<IMyCubeGrid> members)
        {
            bg.Tanks = 0; bg.Working = 0; bg.Functional = 0; bg.Moored = false;
            bg.TankList.Clear(); bg.TankLift.Clear(); bg.TankHeight.Clear();
            double mass = 0, capFull = 0, capOn = 0, weighted = 0, vkg = 0;
            foreach (var g in members)
            {
                if (g == null || g.MarkedForClose) continue;
                if (g.Physics != null && !g.IsStatic) mass += g.Physics.Mass;
                if (g.IsStatic) bg.Moored = true;
                if (!Settings.Ballast) continue;
                var tanks = TanksOf(g);
                if (Waves != null && !bg.Moored) bg.Moored = HoldsGround(g);
                for (int i = 0; i < tanks.Count; i++)
                {
                    var t = tanks[i];
                    if (t == null || t.Closed || t.MarkedForClose || t.CubeGrid != g) continue;
                    bg.Tanks++;
                    if (!t.IsFunctional) continue;           // wrecked: flooded, no lift (shoot a sub's tanks to sink it)
                    bg.Functional++;
                    double c = Settings.LiftKgOf(t.BlockDefinition.SubtypeName);
                    capFull += c;
                    bg.TankList.Add(t); bg.TankLift.Add(c); bg.TankHeight.Add(TankSize(t, g));
                    if (!t.IsWorking) continue;              // switched off: valves shut, its slider is not used
                    bg.Working++;
                    vkg += Math.Max(0, ((IngameBallastBlock)t).VirtualMass);
                    double w = Math.Max(c, 1);
                    capOn += w;
                    weighted += w * SliderOf(t);
                }
            }
            bg.Mass = mass;
            bg.VirtualKg = vkg;
            bg.CapFull = capFull;
            bg.CapTick = -1000;
            if (bg.Functional == 0)
            {
                bg.Slider = double.NaN;
                bg.Target = Settings.HullBuoyancy;   // no tanks: only the hull (0 by default = it sinks)
            }
            else if (bg.Working == 0)
            {
                bg.Slider = double.NaN;
                bg.Target = Settings.Buoyancy;       // all tanks off: floats like a normal boat, if the tanks can lift it
            }
            else
            {
                bg.Slider = weighted / capOn;
                bg.Target = MapSlider(bg.Slider);
            }
            double want = bg.Target * mass;
            bg.Authority = bg.Functional == 0 ? 0 : (want <= 1 ? 1 : Math.Min(1, (capFull + Settings.HullBuoyancy * mass) / want));
            // hold depth needs tanks that can carry the whole weight
            bool holding = bg.Working > 0 && capFull + Settings.HullBuoyancy * mass >= mass &&
                           bg.Slider >= HoldBandLow && bg.Slider <= HoldBandHigh;
            if (!holding) bg.Trim = 0;
            bg.Holding = holding;
            if (bg.Fresh) { bg.Current = bg.Target; bg.Fresh = false; }
        }

        // Height of a tank (m): 1x1x1 or 3x3x3 blocks of its grid.
        private static double TankSize(BallastBlock t, IMyCubeGrid g)
        {
            var b = (IMyCubeBlock)t;
            Vector3I d = b.Max - b.Min + Vector3I.One;
            return Math.Max(1, Math.Max(d.X, Math.Max(d.Y, d.Z))) * g.GridSize;
        }

        // Locked to the ground with its landing gear (on a beach, or a pier dug out of rock).
        private bool HoldsGround(IMyCubeGrid g)
        {
            TankCache tc;
            if (!_tankCache.TryGetValue(g.EntityId, out tc)) return false;
            for (int i = 0; i < tc.Gears.Count; i++)
            {
                var gear = tc.Gears[i];
                if (gear != null && !gear.Closed && gear.IsLocked && gear.GetAttachedEntity() is IMyVoxelBase) return true;
            }
            return false;
        }

        // Height above the water for a block of this grid: on the ship's own piece of wave, so its tanks and propellers
        // stay as deep as its hull while it rides up and down.
        private double HeightOn(IMyCubeGrid g, Ocean o, Vector3D p)
        {
            GridFloater f;
            if (o.Waves == null || !_floaterById.TryGetValue(g.EntityId, out f) || !f.HasPlane) return o.Calm(p, Surface);
            return Vector3D.Dot(f.Plane, p - o.Center) - f.PlaneOffset;
        }

        // Lift the group's tanks give right now (kg): each tank counts for the part of it that is under water.
        private double TankLiftNow(BallastGroup bg, Ocean o)
        {
            double sum = 0;
            for (int i = 0; i < bg.TankList.Count; i++)
            {
                var t = bg.TankList[i];
                if (t == null || t.Closed || t.MarkedForClose || !t.IsFunctional) continue;
                double hh = bg.TankHeight[i];
                double h = HeightOn(t.CubeGrid, o, t.GetPosition());
                sum += bg.TankLift[i] * MathHelper.Clamp((hh * 0.5 - h) / hh, 0, 1);
            }
            return sum;
        }

        // Slider (0..200) to lift as a multiple of weight. 100 (the block's default) = an ordinary boat.
        //   0 .. 100  more lift than normal, up to +BallastExtraLift at 0 ("blow the tanks")
        // 100 .. 140  less and less lift: the boat sits lower
        // 140 .. 160  exactly 1: neutral, the submarine holds its depth
        // 160 .. 200  less than 1: it sinks, faster the higher the slider (200 = no lift at all)
        public const double HoldBandLow = 140, HoldBandHigh = 160;
        // Hold-depth trim: while the slider is in the hold band the tanks trim themselves (up to +-HoldTrimMax of
        // the weight) so the submarine stops rising or sinking, whatever cargo it carries.
        private const double HoldTrimGain = 0.05, HoldTrimDamping = 0.05, HoldTrimMax = 0.15;

        public double MapSlider(double s)
        {
            double hull = Settings.Buoyancy;
            if (s <= 100) return hull + (100 - s) / 100.0 * Settings.BallastExtraLift;
            if (s < 140) return hull + (s - 100) / 40.0 * (1 - hull);
            if (s <= 160) return 1;
            return Math.Max(0, 1 - (s - 160) / 40.0);
        }

        public static string SliderMeaning(double s)
        {
            if (double.IsNaN(s)) return "no working tanks";
            if (s < 1) return "BLOW TANKS (most lift)";
            if (s < 99.5) return "RISE (extra lift)";
            if (s <= 100.5) return "NORMAL (floats like a boat)";
            if (s < 140) return "LESS LIFT (sits lower)";
            if (s <= 160) return "HOLD DEPTH";
            if (s < 199.5) return "DIVE";
            return "DIVE (full)";
        }

        // ------------------------------------------------------------------ timer blocks (1.8)

        // A timer block with [Ballast 150] in its name sets the slider of all Ballast Tanks of its ship to 150 when it
        // goes off. Also [Ballast +20] and [Ballast -20], and the words blow (0), float (100), hold (150) and dive (200),
        // alone or after "Ballast". It works through the name because an Xbox player's game can't get new buttons from
        // a server. false when there is nothing of this in the name.
        public static bool TimerOrder(string name, out double value, out bool change)
        {
            value = 0; change = false;
            for (int from = 0; name != null; )
            {
                int a = name.IndexOf('[', from), b = a < 0 ? -1 : name.IndexOf(']', a);
                if (b < 0) return false;
                from = a + 1;
                var s = name.Substring(a + 1, b - a - 1).Trim().ToLowerInvariant();
                bool named = s.StartsWith("ballast", StringComparison.Ordinal);
                if (named) s = s.Substring(7).Trim(' ', ':', '=');
                switch (s)
                {
                    case "blow": value = 0; return true;
                    case "float": value = 100; return true;
                    case "hold": value = 150; return true;
                    case "dive": value = 200; return true;
                }
                if (!named) continue;
                if (s.EndsWith("kg", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 2).Trim();
                double v;
                if (!double.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v) || double.IsNaN(v)) continue;
                change = s[0] == '+' || s[0] == '-';
                value = MathHelper.Clamp(v, change ? -200 : 0, 200);
                return true;
            }
            return false;
        }

        private readonly List<IMyCubeGrid> _timerGrids = new List<IMyCubeGrid>();

        // The game calls this on the server right after a timer block went off (name: the entity's name, which is its id
        // unless a world maker gave it another one).
        private void OnTimer(string name, string gridName, string type, string subtype)
        {
            if (!IsServer || Suspended || Settings == null || !Settings.Enabled || !Settings.Ballast) return;
            try
            {
                long id;
                IMyEntity e;
                if (!(long.TryParse(name, out id) && MyAPIGateway.Entities.TryGetEntityById(id, out e)) && !MyAPIGateway.Entities.TryGetEntityByName(name, out e)) return;
                var timer = e as TimerBlock;
                double value; bool change;
                if (timer != null && TimerOrder(timer.CustomName, out value, out change)) SetBallast(timer, value, change);
            }
            catch (Exception x) { Log("GwWater: a timer block could not set the ballast: " + x.Message); }
        }

        // The tanks of the timer's own ship with its rotors, pistons and hinges, not of a ship docked to it, and only the
        // ones its owner may use. Returns how many there were.
        public int SetBallast(IMyTerminalBlock by, double value, bool change)
        {
            _timerGrids.Clear();
            MyAPIGateway.GridGroups.GetGroup(by.CubeGrid, GridLinkTypeEnum.Mechanical, _timerGrids);
            if (_timerGrids.Count == 0) _timerGrids.Add(by.CubeGrid);
            int n = 0;
            foreach (var g in _timerGrids)
                foreach (var t in TanksOf(g))
                {
                    if (t == null || t.Closed || t.MarkedForClose || !t.HasPlayerAccess(by.OwnerId)) continue;
                    if (change && !t.IsWorking) continue;       // a tank that is off reads 0: nothing to add to
                    var tank = (IngameBallastBlock)t;
                    n++;
                    float want = (float)MathHelper.Clamp(change ? SliderOf(t) + value : value, 0, 200);
                    if (Math.Abs(tank.VirtualMass - want) > 0.02f) tank.VirtualMass = want;
                }
            _timerGrids.Clear();
            return n;
        }

        private List<BallastBlock> TanksOf(IMyCubeGrid g)
        {
            var mg = g as MyCubeGrid;
            if (mg == null) return NoTanks;
            TankCache tc;
            if (!_tankCache.TryGetValue(g.EntityId, out tc)) { tc = new TankCache(); _tankCache[g.EntityId] = tc; }
            tc.Stamp = _scan;
            if (tc.BlocksCount == mg.BlocksCount && tc.Revision == Revision && tc.Age++ < 10) return tc.Tanks;
            tc.Tanks.Clear();
            tc.Thrusters.Clear();
            tc.Gears.Clear();
            foreach (var b in mg.GetFatBlocks())
            {
                var t = b as BallastBlock;
                if (t != null && Contains(Settings.BallastSubtypes, WaterSettings.PlainTankOf(t.BlockDefinition.SubtypeName) ?? t.BlockDefinition.SubtypeName)) { tc.Tanks.Add(t); continue; }
                var th = b as IMyThrust;
                if (th != null) { tc.Thrusters.Add(th); continue; }
                var gear = b as LandingGear;
                if (gear != null) tc.Gears.Add(gear);
            }
            tc.PropellerAxis = AxisOf(tc.Thrusters, g, out tc.PropellerForce);
            tc.BlocksCount = mg.BlocksCount;
            tc.Revision = Revision;
            tc.Age = 0;
            return tc.Tanks;
        }

        private List<IMyThrust> ThrustersOf(IMyCubeGrid g)
        {
            TanksOf(g); // refreshes the cache
            TankCache tc;
            return _tankCache.TryGetValue(g.EntityId, out tc) ? tc.Thrusters : NoThrusters;
        }

        // The tank's slider as 0..200, whatever the block's maximum is.
        private double SliderOf(BallastBlock t)
        {
            double max;
            var sub = t.BlockDefinition.SubtypeName ?? "";
            if (!_maxMass.TryGetValue(sub, out max))
            {
                max = 200;
                var def = MyDefinitionManager.Static.GetCubeBlockDefinition(t.BlockDefinition) as MySpaceBallDefinition;
                if (def != null && def.MaxVirtualMass > 0) max = def.MaxVirtualMass;
                _maxMass[sub] = max;
            }
            double v = ((IngameBallastBlock)t).VirtualMass;
            return MathHelper.Clamp(v / max * 200.0, 0, 200);
        }

        private const double Steady = 1.25;     // the water holds a hull as if it were at least this much wider than it is high

        private double _hullKg;
        private Vector3D _hullSum, _hullSquares;
        private Func<IMySlimBlock, bool> _addToHull;

        // 1.6: the box the water sees. It is not the box around everything, but the solid box that weighs and turns like
        // the ship's own blocks: for a plain hull that is the same box, while a mast, a crane arm or a propeller hanging
        // out at the back hardly counts. Before, a mast made a boat sit so deep that its deck was under water or tipped it
        // over, and a big propeller pulled the bow down. Worked out anew when blocks come or go, at most once a second.
        private void HullOf(IMyCubeGrid g, out Vector3D middle, out Vector3D half)
        {
            var box = g.LocalAABB;
            middle = box.Center;
            half = box.HalfExtents;
            var mg = g as MyCubeGrid;
            if (mg == null) return;
            TankCache tc;
            if (!_tankCache.TryGetValue(g.EntityId, out tc))
            {
                TanksOf(g);
                if (!_tankCache.TryGetValue(g.EntityId, out tc)) return;
            }
            if (tc.HullBlocks != mg.BlocksCount && (tc.HullBlocks < 0 || _tick - tc.HullTick >= 60))
            {
                if (_addToHull == null) _addToHull = AddToHull;
                _hullKg = 0; _hullSum = Vector3D.Zero; _hullSquares = Vector3D.Zero;
                g.GetBlocks(null, _addToHull);
                tc.HullBlocks = mg.BlocksCount;
                tc.HullTick = _tick;
                if (_hullKg <= 0) { tc.HullMiddle = middle; tc.HullHalf = half; }
                else
                {
                    Vector3D m = _hullSum / _hullKg, spread = _hullSquares / _hullKg - m * m;
                    tc.HullMiddle = m * g.GridSize;
                    tc.HullHalf = new Vector3D(Math.Sqrt(3 * Math.Max(0, spread.X)), Math.Sqrt(3 * Math.Max(0, spread.Y)), Math.Sqrt(3 * Math.Max(0, spread.Z))) * g.GridSize;
                }
            }
            middle = tc.HullMiddle;
            half = Vector3D.Min(half, tc.HullHalf);
        }

        // 1.6: where the water sees the hull: its middle straight above or below the centre of mass (up to 0.3 of its
        // height, so a deck cargo does not tip it over), and the way from there to its top.
        private void HullAt(IMyCubeGrid grid, Vector3D com, Vector3D up, out Vector3D middle, out Vector3D half, out Vector3D mast, out int upright)
        {
            var wm = grid.WorldMatrix;
            HullOf(grid, out middle, out half);
            Vector3D weight = grid.Physics.CenterOfMassLocal;
            double ax = Vector3D.Dot(up, wm.Right), ay = Vector3D.Dot(up, wm.Up), az = Vector3D.Dot(up, wm.Backward);
            upright = Math.Abs(ay) >= Math.Abs(ax) && Math.Abs(ay) >= Math.Abs(az) ? 1 : Math.Abs(ax) >= Math.Abs(az) ? 0 : 2;
            double tall = upright == 0 ? half.X : upright == 1 ? half.Y : half.Z, above = upright == 0 ? middle.X - weight.X : upright == 1 ? middle.Y - weight.Y : middle.Z - weight.Z;
            mast = upright == 0 ? wm.Right : upright == 1 ? wm.Up : wm.Backward;
            middle = com + mast * MathHelper.Clamp(above, -0.3 * tall, 0.3 * tall);
            mast *= tall * Math.Sign(upright == 0 ? ax : upright == 1 ? ay : az);           // from the middle to the top
        }

        private const double Keel = 0.2;

        // 1.8: the centre of gravity and the centre of buoyancy of a grid, in the world. Afloat it is the very point the
        // water pushes at. On land (or in a dry dock) it is where the water would push with the whole hull under water.
        // balance: how far that last point is above the weight, m. Less than 0 = the ship is top-heavy under water. (At the
        // surface the push is often below the weight, like with any boat, and it still stays upright.)
        public bool Centers(IMyCubeGrid grid, out Vector3D gravity, out Vector3D buoyancy, out Vector3D up, out bool afloat, out double balance)
        {
            gravity = buoyancy = up = Vector3D.Zero;
            afloat = false; balance = 0;
            if (grid == null || grid.MarkedForClose || grid.Closed || grid.IsStatic || grid.Physics == null) return false;
            var com = grid.Physics.CenterOfMassWorld;
            var o = OceanAt(com);
            if (o == null || !Finite(com)) return false;
            gravity = com;
            up = UpAt(com, o);
            Vector3D middle, half, mast;
            int upright;
            HullAt(grid, com, up, out middle, out half, out mast, out upright);
            buoyancy = com + (middle - com + mast * Keel) * MathHelper.Clamp(Settings.SelfRighting, 0, 1);
            balance = Vector3D.Dot(buoyancy - com, up);
            GridFloater f;
            if (_floaterById.TryGetValue(grid.EntityId, out f) && f.InWater && f.HasLift)
            {
                afloat = true;
                buoyancy = com + Vector3D.TransformNormal(f.LiftAt, grid.WorldMatrix);
            }
            return true;
        }

        private bool AddToHull(IMySlimBlock b)
        {
            var def = b.BlockDefinition as MyCubeBlockDefinition;
            double kg = def != null && def.Mass > 0 ? def.Mass : 1;
            Vector3D at = new Vector3D(b.Min + b.Max) * 0.5, size = new Vector3D(b.Max - b.Min + Vector3I.One);
            _hullKg += kg;
            _hullSum += at * kg;
            _hullSquares += (at * at + size * size / 12) * kg;
            return false;                       // only looked at: nothing goes into a list
        }

        // Ballast state of the group a grid belongs to, or null when the grid is not near the sea.
        public BallastGroup BallastOf(IMyCubeGrid grid)
        {
            if (grid == null) return null;
            GridFloater f;
            return _floaterById.TryGetValue(grid.EntityId, out f) ? f.Group : null;
        }

        // Where the water does nothing for this grid right now (null = real sea or not in water).
        public string DryReasonOf(IMyCubeGrid grid)
        {
            GridFloater f;
            return grid != null && _floaterById.TryGetValue(grid.EntityId, out f) ? f.Dry : null;
        }

        public bool IsInWater(IMyCubeGrid grid)
        {
            GridFloater f;
            return grid != null && _floaterById.TryGetValue(grid.EntityId, out f) && f.InWater;
        }

        private static double Approach(double cur, double target, double step)
        {
            if (cur < target) return Math.Min(target, cur + step);
            if (cur > target) return Math.Max(target, cur - step);
            return cur;
        }

        // ------------------------------------------------------------------ grids

        // steps: how many ticks this update stands for (1 normally, up to 4 under lag protection). The forces are
        // applied for one physics step, so they are scaled up to give the same push as "steps" normal updates.
        private bool FloatGrid(GridFloater f, int steps)
        {
            var grid = f.Grid;
            var o = f.Ocean;
            var bg = f.Group;
            if (steps < 1) steps = 1;
            float dt = Dt * steps;
            double factor = bg != null ? bg.Current : Settings.Buoyancy;
            f.InWater = false; f.Submerged = 0; f.HasPlane = false; f.HasLift = false;
            if (grid.MarkedForClose || grid.Closed || grid.Physics == null || grid.IsStatic || !grid.Physics.Enabled) return false;
            if (f.Dry != null) return false;
            var phys = grid.Physics;
            var vol = grid.WorldVolume;
            if ((vol.Center - o.Center).Length() - vol.Radius > o.SeaRadius * 1.001) return false; // all of it above water

            float mass = phys.Mass;
            if (mass <= 0 || float.IsNaN(mass) || float.IsInfinity(mass)) return false;
            if (Settings.MaxFloatingMassKg > 0 && mass > Settings.MaxFloatingMassKg) return false;

            // the water plane under the grid, then how deep each of the 8 corners of its hull is
            Vector3D com = phys.CenterOfMassWorld;
            if (!Finite(com)) return false;
            Vector3D plane; double planeOffset;
            double calm = o.Calm(com, Surface, out plane, out planeOffset);
            // 1.6: the hull as the water sees it. It lies level however the weight lies in it: its middle is right above
            // or below the centre of mass (up to 0.3 of its height, so a deck cargo does not tip it over).
            var wm = grid.WorldMatrix;
            Vector3D middle, half, mast;
            int upright;
            HullAt(grid, com, plane, out middle, out half, out mast, out upright);
            double rise = 0;                    // 1.6: how the water itself moves under the ship, m/s and rad/s
            Vector3 sway = Vector3.Zero;
            bool waves = o.Waves != null && Math.Abs(calm) < vol.Radius + 10;    // deeper down the sea is calm
            if (waves && !f.Debris)
                RideWaves(f, com, middle, half, dt, ref plane, ref planeOffset, out rise, out sway);
            else if (waves)
            {
                planeOffset += o.Waves.At(o.Id, com - o.Center, out rise);
                f.HasPlane = true; f.Plane = plane; f.PlaneOffset = planeOffset;
            }
            // How deep the middle of the hull is, and how high the hull stands in the water with its present tilt.
            Vector3D x = wm.Right, y = wm.Up, z = wm.Backward;
            double cx = Math.Abs(Vector3D.Dot(plane, x)), cy = Math.Abs(Vector3D.Dot(plane, y)), cz = Math.Abs(Vector3D.Dot(plane, z));
            double high = 2 * (cx * half.X + cy * half.Y + cz * half.Z), height = Math.Max(high, Settings.MinGridHeight);
            double sub = MathHelper.Clamp((planeOffset - Vector3D.Dot(plane, middle - o.Center)) / height + 0.5, 0, 1);
            if (sub <= 0) return false;

            // The 8 corners that keep the ship upright. A narrow, high ship gets the corners of a wider one: it would be
            // on its side all the time otherwise.
            double wide = Steady * (upright == 0 ? half.X : upright == 1 ? half.Y : half.Z);
            Vector3D ex = x * (upright == 0 ? half.X : Math.Max(half.X, wide)), ey = y * (upright == 1 ? half.Y : Math.Max(half.Y, wide)), ez = z * (upright == 2 ? half.Z : Math.Max(half.Z, wide));
            double span = 2 * (Math.Abs(Vector3D.Dot(plane, ex)) + Math.Abs(Vector3D.Dot(plane, ey)) + Math.Abs(Vector3D.Dot(plane, ez))), pad = Math.Max(0, Settings.MinGridHeight - span) / 2;
            for (int i = 0; i < 8; i++)
            {
                Vector3D w = middle + ((i & 1) == 0 ? -ex : ex) + ((i & 2) == 0 ? -ey : ey) + ((i & 4) == 0 ? -ez : ez);
                _corners[i] = w;
                _cornerDepth[i] = (planeOffset - Vector3D.Dot(plane, w - o.Center) + pad) / (span + 2 * pad);   // share of the span under water
            }

            float interference;
            Vector3 gravity = MyAPIGateway.Physics.CalculateNaturalGravityAt(com, out interference);
            float g = gravity.Length();
            Vector3 up = g > 0.01f ? -gravity / g : (Vector3)Vector3D.Normalize(com - o.Center);
            if (g < 0.01f) g = 9.81f;

            // Read the velocity BEFORE adding any force: AddForce changes LinearVelocity at once, and drag worked out
            // from the pushed velocity fights the lift (that made a neutral submarine sink 0.19 m/s in the first test).
            Vector3 v = phys.LinearVelocity;
            if (!Finite(v)) return false; // the game's physics already broke this grid: never feed it more
            // Under lag protection the grid is pushed only every few ticks and falls freely in between, so the speed
            // read now is the low point of that cycle. Drag and the hold trim use the cycle's average instead.
            if (steps > 1) v += up * ((steps - 1) * 0.5f * g * Dt);
            float vUp = Vector3.Dot(v, up);
            if (bg != null && bg.Holding && Math.Abs(bg.Current - bg.Target) < 1e-6)
            {
                // hold depth: trim the lift until the submarine neither rises nor sinks. Only slow drift is trimmed;
                // a fast fall or climb is left to the drag so the trim does not overshoot.
                if (bg.TrimTick != _tick)
                {
                    // time since the group was last trimmed (its grids may be updated on different ticks)
                    int ticks = bg.TrimTick < 0 ? steps : Math.Max(1, Math.Min(8, _tick - bg.TrimTick));
                    bg.TrimTick = _tick;
                    if (sub >= 0.999 && Math.Abs(vUp) < 0.5f)
                        bg.Trim = MathHelper.Clamp(bg.Trim - HoldTrimGain * vUp * Dt * ticks, -HoldTrimMax, HoldTrimMax);
                }
                factor += MathHelper.Clamp(bg.Trim - HoldTrimDamping * vUp, -HoldTrimMax, HoldTrimMax);
            }

            // lift: the ballast tanks set how much is wanted, and can never give more than they hold (1.3).
            // A grid without working tanks only has the hull's lift (HullBuoyancy, 0 by default: it sinks).
            double capKg = 0;
            if (bg != null && bg.Functional > 0)
            {
                if (_tick - bg.CapTick >= 6 || bg.CapTick > _tick) { bg.CapAvail = TankLiftNow(bg, o); bg.CapTick = _tick; }
                capKg = bg.Mass > 0 ? bg.CapAvail * (mass / bg.Mass) : 0; // each grid of the group gets its share
            }
            double hullKg = Settings.HullBuoyancy * mass * sub;
            double wantKg = mass * Math.Max(0, factor) * sub;
            double liftKg = Math.Min(wantKg, capKg + hullKg);
            double lift = liftKg * g * steps;
            double spread = MathHelper.Clamp(Settings.SelfRighting, 0, 1);
            // 1.4: every part of the lift points straight up, so many pushes at different spots are exactly the same as
            // one push at their weighted middle: the same lift and the same righting turn, with one call to the
            // physics instead of up to nine (plus one for every tank).
            double pushSum = 0;
            Vector3D pushAt = Vector3D.Zero;    // weighted offset from the centre of mass
            if (lift > 0)
            {
                pushSum += lift;
                double wSum = 0;
                Vector3D arm = Vector3D.Zero;
                for (int i = 0; i < 8; i++)
                {
                    double w = MathHelper.Clamp(_cornerDepth[i], 0, 1);
                    wSum += w;
                    arm += (_corners[i] - com) * w;
                }
                if (wSum > 1e-6) pushAt += arm * (lift * spread / wSum);
                pushAt += mast * (lift * spread * Keel);    // a little like a keel: deep under water it still turns a ship level
                f.LiftAt = Vector3D.TransformNormal(pushAt / lift, MatrixD.Transpose(wm));
                f.HasLift = true;
            }

            // the game pulls every working tank down with its "virtual mass" (the slider value in kg) as if it
            // were real weight; in the water that would make the slider's effect depend on the hull size, so it is cancelled
            if (bg != null && bg.Working > 0 && Settings.Ballast)
            {
                var tanks = TanksOf(grid);
                for (int i = 0; i < tanks.Count; i++)
                {
                    var t = tanks[i];
                    if (t == null || t.Closed || t.MarkedForClose || t.CubeGrid != grid || !t.IsWorking) continue;
                    double vm = ((IngameBallastBlock)t).VirtualMass;
                    if (vm <= 0) continue;
                    double push = vm * g * sub * steps;
                    pushSum += push;
                    pushAt += (t.GetPosition() - com) * push;
                }
            }
            if (pushSum > 0)
                phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, up * (float)pushSum, com + pushAt / pushSum, null);

            // water drag: slows the grid down, more the faster it goes
            // 1.3 waves: at the waterline bobbing and rocking also make waves, which takes their energy away. Without
            // this a small, light grid (a lone small-grid 3x3x3 tank in the test) could rock and bob for ever,
            // because the corner lift is only a rough copy of real buoyancy. Strongest half in the water, nothing
            // when fully under water (dive speeds stay the same) or out of it.
            // 1.6: a ship at the waterline follows the water, so it is slowed down against a rising and tilting wave, not
            // against a still sea. Under water nothing of that is left.
            float surfW = (float)(4 * sub * (1 - sub));
            float speed = v.Length();
            float lifted = (float)rise * surfW;
            sway *= surfW;
            if (speed > 0.01f || Math.Abs(lifted) > 0.01f)
            {
                float k = (float)Math.Min(0.5, (Settings.LinearDrag + Settings.QuadraticDrag * speed) * sub * dt);
                float vert = Vector3.Dot(v, up);
                float kv = (float)Math.Min(0.5, (Settings.VerticalDrag * sub + Settings.SurfaceDamping * surfW) * dt);
                Vector3 dv = -v * k + up * (lifted * k - (vert - lifted) * kv);
                // 1.4: a hull with propellers slips through the water along them and still resists sideways, so
                // propellers move a ship properly while it does not slide around like on ice.
                TankCache pc;
                if (_tankCache.TryGetValue(grid.EntityId, out pc) && pc.PropellerAxis.LengthSquared() > 0.5f)
                {
                    Vector3 axis = Vector3.TransformNormal(pc.PropellerAxis, (Matrix)wm);
                    axis -= up * Vector3.Dot(axis, up);     // level travel only: diving and surfacing keep their speed
                    float al = axis.Length();
                    if (al > 0.5f)
                    {
                        axis /= al;
                        double shipMass = bg != null && bg.Mass > mass ? bg.Mass : mass;
                        float along = Vector3.Dot(v, axis);
                        float kf = (float)Math.Min(0.5, (Math.Min(Settings.ForwardDrag, Settings.LinearDrag) + Settings.QuadraticDrag * speed) *
                                                        GlideFactor(Settings, shipMass) * sub * dt);
                        dv += axis * (along * (k - kf));
                        // the speed limit brakes a little harder than the propellers push, never like a wall
                        double over = Math.Abs(along) - Settings.PropellerTopSpeed;
                        if (Settings.PropellerTopSpeed > 0 && over > 0 && sub > 0.05)
                            dv -= axis * (float)(Math.Sign(along) * Math.Min(over * Math.Min(0.5, TopSpeedGrip * dt), (pc.PropellerForce / shipMass + 10) * dt));
                    }
                }
                phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, dv * (mass / Dt), com, null);
            }
            Vector3 av = phys.AngularVelocity;
            if (av.LengthSquared() > 1e-6f || sway.LengthSquared() > 1e-6f)
            {
                av = sway + (av - sway) * (float)(1 - Math.Min(0.5, Settings.AngularDrag * sub * dt));
                if (surfW > 0 && Settings.SurfaceDamping > 0)
                {
                    // rocking (pitch and roll) only: turning on the spot is left alone
                    Vector3 turn = up * Vector3.Dot(av, up) + sway;
                    av = turn + (av - turn) * (float)(1 - Math.Min(0.5, Settings.SurfaceDamping * surfW * dt));
                }
                phys.AngularVelocity = av;
            }
            f.InWater = true; f.Submerged = sub;
            return true;
        }

        // ------------------------------------------------------------------ waves (1.6)

        private const double RideSeconds = 0.25;        // a ship feels the water a little late: no jerks
        private const double FastShip = 25;             // m/s: here a ship rolls only half as far as the waves lean
        private const double SteepestRide = 0.35;       // metres per metre
        // A ship under way skips from crest to crest: it follows the lowest way over the waves on which it never falls
        // faster than Drop and never climbs harder than Climb. So a slow ship goes up and down with every wave, and a fast
        // small boat doesn't run through the crests with its deck under water, and is not thrown about either.
        private const double UnderWay = 3, WellUnderWay = 8;    // m/s: from here on, and from here on only like this
        private const double Drop = 6, Climb = 8, WayStep = 0.125;                      // m/s2, m/s2, s
        private const int WayReach = 16, WayRound = 7, WayMiddle = WayReach + WayRound + 1, WayTicks = 3;
        private readonly double[] _way = new double[2 * WayMiddle + 1], _wayOver = new double[2 * WayRound + 3];

        // Replaces the calm water under a ship by the flat piece of wave it lies on, and tells how that piece moves.
        // A long ship lies on several waves at once, so it hardly moves; a small boat follows every one.
        private void RideWaves(GridFloater f, Vector3D com, Vector3D middle, Vector3D half, float dt, ref Vector3D plane, ref double planeOffset, out double rise, out Vector3 sway)
        {
            var o = f.Ocean;
            var grid = f.Grid;
            double lift = 0;
            Vector3D tilt = Vector3D.Zero;
            Ride r = null;
            if (f.Group == null || !f.Group.Moored)
            {
                var wm = grid.WorldMatrix;
                // the ship's sides laid flat on the water; the longest one is "along"
                Vector3D a = Level(wm.Right, plane) * half.X, b = Level(wm.Up, plane) * half.Y, c = Level(wm.Backward, plane) * half.Z;
                double la = a.LengthSquared(), lb = b.LengthSquared(), lc = c.LengthSquared();
                Vector3D along = la >= lb && la >= lc ? a : (lb >= lc ? b : c);
                double len = along.Length();
                if (len > 0.1)
                {
                    along /= len;
                    Vector3D across = Vector3D.Cross(plane, along);
                    double l = Math.Abs(Vector3D.Dot(a, along)) + Math.Abs(Vector3D.Dot(b, along)) + Math.Abs(Vector3D.Dot(c, along));
                    double w = Math.Abs(Vector3D.Dot(a, across)) + Math.Abs(Vector3D.Dot(b, across)) + Math.Abs(Vector3D.Dot(c, across));
                    if (o.Waves.Under(o.Id, middle - o.Center, along * l, across * w, l > 8 ? 5 : 3, out lift, out tilt))
                    {
                        if (!_rides.TryGetValue(grid.EntityId, out r)) { r = new Ride(); _rides[grid.EntityId] = r; }
                        Vector3D v = grid.Physics.LinearVelocity;
                        v = Finite(v) ? Level(v, plane) : Vector3D.Zero;
                        double speed = v.Length();
                        if (speed > UnderWay && Way(o, r, middle, along * l, l > 8 ? 5 : 3, v))
                        {
                            double fast = Math.Min(1, (speed - UnderWay) / (WellUnderWay - UnderWay)), roll = 1 / (1 + speed * speed / (FastShip * FastShip));
                            Vector3D ahead = v / speed, side = tilt - ahead * Vector3D.Dot(tilt, ahead);
                            fast = fast * fast * (3 - 2 * fast);
                            lift += (r.WayLift + r.WayRise * (_tick - r.WayTick) * Dt - lift) * fast;
                            tilt += (r.WayTilt + side * roll - tilt) * fast;
                        }
                        lift = (lift + Vector3D.Dot(tilt, com - middle)) * Settings.WaveRocking;
                        tilt *= Settings.WaveRocking;
                        double steep = tilt.Length();
                        if (steep > SteepestRide) tilt *= SteepestRide / steep;
                    }
                }
            }
            if (r == null && !_rides.TryGetValue(grid.EntityId, out r)) { r = new Ride(); _rides[grid.EntityId] = r; }
            if (_tick - r.Tick > 30) { r.Lift = lift; r.Tilt = tilt; r.Rise = 0; r.Turn = Vector3D.Zero; }
            else
            {
                double part = 1 - Math.Exp(-dt / RideSeconds);
                double dl = (lift - r.Lift) * part;
                Vector3D dn = (tilt - r.Tilt) * part;
                r.Lift += dl; r.Tilt += dn;
                r.Rise = dl / dt;
                r.Turn = Vector3D.Cross(dn / dt, plane);   // the turn that takes the water's upward direction along
            }
            r.Tick = _tick;
            rise = r.Rise;
            sway = r.Turn;

            Vector3D on = com - plane * (Vector3D.Dot(plane, com - o.Center) - planeOffset - r.Lift);
            plane = Vector3D.Normalize(plane - r.Tilt);
            planeOffset = Vector3D.Dot(plane, on - o.Center);
            f.HasPlane = true; f.Plane = plane; f.PlaneOffset = planeOffset;
        }

        // The way of a ship over the waves (see Drop): its height now, how fast that changes and how steep the way is.
        private bool Way(Ocean o, Ride r, Vector3D middle, Vector3D along, int points, Vector3D speed)
        {
            if (_tick - r.WayTick < WayTicks && r.WayTick <= _tick) return true;    // worked out just now
            Vector3D meets;
            if (!o.Waves.Ahead(o.Id, middle - o.Center, along, points, speed, WayStep, _way, out meets)) return false;
            // first the water with every crest widened to a fall of "Drop", then its dips rounded to a climb of "Climb"
            // (both at once would leave sharp dips, so the first one is made wider by what the second one takes back)
            const double wide = 0.5 * Drop * Climb / (Drop + Climb) * WayStep * WayStep, round = 0.5 * Climb * WayStep * WayStep;
            for (int i = 0; i < _wayOver.Length; i++)
            {
                double top = double.MinValue;
                for (int k = -WayReach; k <= WayReach; k++) top = Math.Max(top, _way[i + WayReach + k] - wide * k * k);
                _wayOver[i] = top;
            }
            double before = double.MaxValue, now = double.MaxValue, after = double.MaxValue;
            for (int k = -WayRound; k <= WayRound; k++)
            {
                double add = round * k * k;
                int i = WayRound + 1 + k;
                before = Math.Min(before, _wayOver[i - 1] + add); now = Math.Min(now, _wayOver[i] + add); after = Math.Min(after, _wayOver[i + 1] + add);
            }
            double fast = meets.Length();
            r.WayLift = now;
            r.WayRise = (after - before) / (2 * WayStep);
            r.WayTilt = fast > 1 ? meets * (r.WayRise / (fast * fast)) : Vector3D.Zero;
            r.WayTick = _tick;
            return true;
        }

        private static Vector3D Level(Vector3D v, Vector3D up) { return v - up * Vector3D.Dot(v, up); }

        // ------------------------------------------------------------------ calm water (1.4)


        // Grids someone is steering, and the ones among them that are in the water (kept 2 s after they leave it, so a
        // ship skipping over the surface does not switch back and forth).
        private void UpdatePiloted()
        {
            _piloted.Clear();
            _players.Clear();
            MyAPIGateway.Players.GetPlayers(_players);
            foreach (var p in _players)
            {
                if (p == null || p.Controller == null || p.Controller.ControlledEntity == null) continue;
                var block = p.Controller.ControlledEntity.Entity as IMyCubeBlock;
                if (block == null || block.CubeGrid == null) continue;
                long id = block.CubeGrid.EntityId;
                _piloted.Add(id);
                GridFloater f;
                if (!p.IsBot && _floaterById.TryGetValue(id, out f) && f.InWater) _pilotedWetAt[id] = _tick;
            }
            _players.Clear();
            if (_pilotedWetAt.Count == 0 && PilotedInWater.Count == 0) return;
            var wet = new HashSet<long>();
            _removeScratch.Clear();
            foreach (var kv in _pilotedWetAt)
                if (_tick - kv.Value > 120 || !_piloted.Contains(kv.Key)) _removeScratch.Add(kv.Key);
                else wet.Add(kv.Key);
            foreach (var id in _removeScratch) _pilotedWetAt.Remove(id);
            PilotedInWater = wet;
        }

        // ------------------------------------------------------------------ small things: items, players

        // Pushes a small entity up and slows it down by changing its speed directly. halfHeight in metres.
        private bool FloatSimple(IMyEntity e, Ocean o, double halfHeight, double buoyancy, double drag, float step)
        {
            if (e.MarkedForClose || e.Closed || e.Physics == null || !e.Physics.Enabled) return false;
            Vector3D pos = e.WorldAABB.Center;
            double rise;
            double h = o.Height(pos, Surface, out rise);
            double sub = MathHelper.Clamp((halfHeight - h) / (2 * halfHeight), 0, 1);
            if (sub <= 0) return false;
            float interference;
            Vector3 gravity = MyAPIGateway.Physics.CalculateNaturalGravityAt(pos, out interference);
            float g = gravity.Length();
            if (g < 0.01f) return false;
            Vector3 up = -gravity / g;
            Vector3 v = e.Physics.LinearVelocity;
            if (!Finite(v)) return false;
            v += up * (float)(g * buoyancy * sub * step);
            Vector3 water = up * (float)rise;
            v = water + (v - water) * (float)(1 - Math.Min(0.5, drag * sub * step));
            e.Physics.LinearVelocity = v;
            return true;
        }

        private void FloatPlayers(float step)
        {
            int n = 0;
            bool topUp = false;
            if (IsServer && Settings.TopUpHydrogenInWater && _tick - _h2Timer >= 120) { topUp = true; _h2Timer = _tick; } // about every 2 s
            if (IsServer)
            {
                _players.Clear();
                MyAPIGateway.Players.GetPlayers(_players);
                foreach (var player in _players)
                {
                    if (player == null || !FloatCharacter(player.Character, step)) continue;
                    n++;
                    if (topUp) MyVisualScriptLogicProvider.SetPlayersHydrogenLevel(player.IdentityId, 1f);
                }
                _players.Clear();
            }
            else if (MyAPIGateway.Session.Player != null && FloatCharacter(MyAPIGateway.Session.Player.Character, step)) n++;
            PlayersInWater = n;
        }

        private bool FloatCharacter(IMyCharacter c, float step)
        {
            if (c == null || c.IsDead || c.MarkedForClose || c.Closed || c.Parent != null || c.Physics == null) return false;
            var pos = c.WorldAABB.Center;
            var o = OceanAt(pos);
            if (o == null || o.Height(pos, Surface) > 0.9) return false;
            if (DryReason(o, pos, UpAt(pos, o), null) != null) return false;
            if (!PushesPlayer(c)) return true;
            return FloatSimple(c, o, 0.9, Settings.PlayerBuoyancy, Settings.PlayerDrag, step);
        }

        // 1.4: a player's own game moves his character, and it knows nothing about the water. Pushing him while his
        // jetpack holds him still, or while he stands on something, makes the two games correct each other all the
        // time (the shaking and lag Xbox players saw). So only a player who is really swimming is pushed.
        public bool PushesPlayer(IMyCharacter c)
        {
            if (!Settings.CalmPlayers) return true;
            var ctl = c as VRage.Game.ModAPI.Interfaces.IMyControllableEntity;
            if (ctl != null && ctl.EnabledThrusts) return false;
            var m = c.CurrentMovementState;
            return m == MyCharacterMovementEnum.Falling || m == MyCharacterMovementEnum.Jump ||
                   m == MyCharacterMovementEnum.Flying || m == MyCharacterMovementEnum.Died;
        }

        // Height of a point above (+) or below (-) sea level, or NaN when no ocean planet is near.
        public double HeightAboveSea(Vector3D pos, out string planet)
        {
            var o = OceanAt(pos);
            planet = o == null ? null : o.Name;
            if (o == null) return double.NaN;
            return o.Calm(pos, Surface);
        }

        // ------------------------------------------------------------------ submarine panel (server)

        private void UpdateHud()
        {
            _hudStamp++;
            if (Settings.SubmarineHud && Settings.Ballast)
            {
                _players.Clear();
                MyAPIGateway.Players.GetPlayers(_players);
                foreach (var p in _players)
                {
                    if (p == null || p.IsBot || p.Controller == null || p.Controller.ControlledEntity == null) continue;
                    if (Settings.HudOff.Contains(p.SteamUserId)) continue;
                    var seat = p.Controller.ControlledEntity.Entity as IMyShipController;
                    if (seat == null || seat.CubeGrid == null) continue;
                    GridFloater f;
                    if (!_floaterById.TryGetValue(seat.CubeGrid.EntityId, out f) || f.Group == null || f.Group.Tanks == 0) continue;
                    FillHudLines(f, seat, _lines);
                    ShowHud(p.IdentityId, seat.EntityId, _lines);
                }
                _players.Clear();
            }
            if (_hud.Count == 0) return;
            _removeScratch.Clear();
            foreach (var kv in _hud) if (kv.Value.Stamp != _hudStamp) _removeScratch.Add(kv.Key);
            foreach (var id in _removeScratch)
            {
                if (_hud[id].Visible) MyVisualScriptLogicProvider.SetQuestlog(false, "", id);
                _hud.Remove(id);
            }
        }

        private void ShowHud(long identityId, long seatId, string[] lines)
        {
            HudState s;
            if (!_hud.TryGetValue(identityId, out s)) { s = new HudState(); _hud[identityId] = s; }
            s.Stamp = _hudStamp;
            if (!s.Visible || s.Seat != seatId)
            {
                MyVisualScriptLogicProvider.SetQuestlog(true, HudTitle, identityId);
                for (int i = 0; i < HudLines; i++)
                {
                    MyVisualScriptLogicProvider.AddQuestlogDetail(lines[i], false, false, identityId);
                    s.Lines[i] = lines[i];
                }
                s.Visible = true;
                s.Seat = seatId;
                return;
            }
            for (int i = 0; i < HudLines; i++)
                if (s.Lines[i] != lines[i])
                {
                    MyVisualScriptLogicProvider.ReplaceQuestlogDetail(i, lines[i], false, identityId);
                    s.Lines[i] = lines[i];
                }
        }

        public void HideAllHud()
        {
            foreach (var kv in _hud)
                if (kv.Value.Visible) MyVisualScriptLogicProvider.SetQuestlog(false, "", kv.Key);
            _hud.Clear();
        }

        // Forget the panel state for one player so it is drawn again from scratch (after "!water hud on").
        public void ResetHud(long identityId)
        {
            HudState s;
            if (!_hud.TryGetValue(identityId, out s)) return;
            if (s.Visible) MyVisualScriptLogicProvider.SetQuestlog(false, "", identityId);
            _hud.Remove(identityId);
        }

        private void FillHudLines(GridFloater f, IMyShipController seat, string[] lines)
        {
            var o = f.Ocean;
            var bg = f.Group;
            var pos = seat.GetPosition();
            double h = o.Calm(pos, Surface);
            var up = UpAt(pos, o);
            if (f.Dry != null) lines[0] = "Out of the water: " + f.Dry;
            else if (h < 0)
            {
                double floorBelow = (pos - o.Center).Length() - o.SeaRadius - TerrainHeight(o, Vector3D.Normalize(pos - o.Center));
                lines[0] = string.Format(CultureInfo.InvariantCulture, "Depth {0:0} m, sea floor {1:0} m below", -h, Math.Max(0, floorBelow));
                if (DepthNote != null) lines[0] += DepthNote(o, pos);
            }
            else lines[0] = "Surfaced";

            lines[1] = double.IsNaN(bg.Slider)
                ? "Ballast: no working tanks"
                : string.Format(CultureInfo.InvariantCulture, "Ballast {0:0} kg: {1}", bg.Slider, SliderMeaning(bg.Slider));

            if (Math.Abs(bg.Target - bg.Current) > 0.005)
                lines[2] = string.Format(CultureInfo.InvariantCulture, "Lift {0:0.00} x weight, going to {1:0.00}", bg.Current, bg.Target);
            else if (bg.Holding)
                lines[2] = string.Format(CultureInfo.InvariantCulture, "Lift {0:0.00} x weight, auto trim {1}{2:0.0}%",
                    bg.Current + bg.Trim, bg.Trim >= 0 ? "+" : "-", Math.Abs(bg.Trim * 100));
            else
                lines[2] = string.Format(CultureInfo.InvariantCulture, "Lift {0:0.00} x weight", bg.Current);

            double vz = f.Grid.Physics != null ? Vector3D.Dot(f.Grid.Physics.LinearVelocity, up) : 0;
            lines[3] = Math.Abs(vz) < 0.1 ? "Steady"
                : string.Format(CultureInfo.InvariantCulture, vz > 0 ? "Rising {0:0.0} m/s" : "Sinking {0:0.0} m/s", Math.Abs(vz));

            if (bg.Functional == 0)
                lines[4] = bg.Tanks + (bg.Tanks == 1 ? " tank, wrecked: no lift, sinking" : " tanks, all wrecked: no lift, sinking");
            else
                lines[4] = string.Format(CultureInfo.InvariantCulture, "Tanks lift {0:0} t, ship {1:0} t{2}",
                    bg.CapFull / 1000, bg.Mass / 1000,
                    bg.CapFull < bg.Mass ? ": TOO HEAVY, add tanks" : (bg.Working < bg.Functional ? " (" + (bg.Functional - bg.Working) + " off)" : ""));
            lines[5] = ThrusterLine(f.Grid);
        }

        // ------------------------------------------------------------------ thrusters and propellers (1.3)

        public const string PropellerPrefix = "GW_Propeller_";

        public bool IsPropeller(IMyThrust t)
        {
            if (t == null) return false;
            string sub = t.BlockDefinition.SubtypeName;
            // Every block of the GW Ship Propellers mod (GW_Propeller_<Design>_<grid><size>) counts as a propeller too,
            // so new designs and sizes need no config change.
            return Contains(Settings.PropellerSubtypes, sub)
                || (sub != null && sub.StartsWith(PropellerPrefix, StringComparison.Ordinal));
        }

        // Height (m) of the block's narrowest side: a propeller's blades reach about half of this from its centre.
        public static double BladeSize(IMyThrust t)
        {
            var b = (IMyCubeBlock)t;
            Vector3I d = b.Max - b.Min + Vector3I.One;
            return Math.Max(1, Math.Min(d.X, Math.Min(d.Y, d.Z))) * b.CubeGrid.GridSize;
        }

        // Whether the water keeps this thruster switched off, for its centre at this height above the water.
        // 1.4: a propeller runs as long as part of it is in the water (before, one whose middle sat on the waterline
        // switched on and off with every ripple). The switch-off and switch-on heights differ, so nothing flickers.
        public static bool KeepOff(WaterSettings s, bool propeller, bool isOff, double height, double bladeSize)
        {
            if (propeller) return s.PropellersNeedWater && height > bladeSize * (isOff ? 0.2 : 0.45);
            return !s.ThrustersWorkUnderwater && height < (isOff ? bladeSize * 0.25 : 0);
        }

        private bool MustBeOff(IMyThrust t, double height)
        {
            return KeepOff(Settings, IsPropeller(t), _thrustOff.Contains(t.EntityId), height, BladeSize(t));
        }

        // The grid-local axis most of the propeller force works along (zero without propellers).
        private Vector3 AxisOf(List<IMyThrust> thrusters, IMyCubeGrid g, out float force)
        {
            force = 0;
            Vector3 sum = Vector3.Zero;
            for (int i = 0; i < thrusters.Count; i++)
            {
                var t = thrusters[i];
                if (t == null || t.Closed || !t.IsFunctional || !IsPropeller(t)) continue;
                sum += Vector3.Abs(Base6Directions.GetVector(t.Orientation.Forward)) * t.MaxThrust;
            }
            if (sum.LengthSquared() < 1) return Vector3.Zero;
            force = Math.Max(sum.X, Math.Max(sum.Y, sum.Z));
            if (sum.X >= sum.Y && sum.X >= sum.Z) return Vector3.Right;
            return sum.Y >= sum.Z ? Vector3.Up : Vector3.Backward;
        }

        private const double TopSpeedGrip = 20;     // per second

        // 1.4: share of the drag along the propellers that is left for a ship of this weight (kg).
        public static double GlideFactor(WaterSettings s, double mass)
        {
            double from = s.GlideFromTonnes * 1000;
            return mass <= from || s.HeavyShipGlide <= 0 ? 1 : Math.Pow(from / mass, s.HeavyShipGlide);
        }

        // Steady speed (m/s) of a ship pushed by this force: where the push equals the water's drag.
        public static double TopSpeed(WaterSettings s, double force, double mass, double submerged)
        {
            if (force <= 0 || mass <= 0) return 0;
            double a = force / mass / Math.Max(0.05, submerged) / GlideFactor(s, mass);
            double k1 = Math.Min(s.ForwardDrag, s.LinearDrag), k2 = s.QuadraticDrag;
            double top = k2 < 1e-6 ? (k1 < 1e-6 ? 1000 : a / k1) : (-k1 + Math.Sqrt(k1 * k1 + 4 * k2 * a)) / (2 * k2);
            return s.PropellerTopSpeed > 0 ? Math.Min(top, s.PropellerTopSpeed) : top;
        }

        // Twice a second (server): switch thrusters off under water and propellers off out of it, and switch back
        // on only the ones the water switched off.
        private void ThrusterPass()
        {
            _thrustSeen.Clear();
            _notifyGrid.Clear();
            for (int i = 0; i < _grids.Count; i++)
            {
                var f = _grids[i];
                if (f.Broken || f.Grid == null || f.Grid.MarkedForClose || f.Grid.Closed) continue;
                var list = ThrustersOf(f.Grid);
                for (int k = 0; k < list.Count; k++)
                {
                    var t = list[k];
                    if (t == null || t.Closed || t.MarkedForClose || t.CubeGrid != f.Grid) continue;
                    _thrustSeen.Add(t.EntityId);
                    if (!t.IsFunctional) continue;
                    double h = f.Dry == null ? HeightOn(f.Grid, f.Ocean, t.GetPosition()) : 1e6;
                    Apply(t, MustBeOff(t, h), f.Grid);
                }
            }
            // thrusters switched off earlier on grids no longer near the sea (towed away, or loaded from a restart)
            if (_thrustOff.Count > 0)
            {
                _thrustScratch.Clear();
                foreach (var id in _thrustOff) if (!_thrustSeen.Contains(id)) _thrustScratch.Add(id);
                int budget = 200;
                foreach (var id in _thrustScratch)
                {
                    if (budget-- <= 0) break;
                    IMyEntity e;
                    var t = MyAPIGateway.Entities.TryGetEntityById(id, out e) ? e as IMyThrust : null;
                    if (t == null || t.Closed || t.MarkedForClose) { _thrustOff.Remove(id); ThrustersDirty = true; continue; }
                    var pos = t.GetPosition();
                    var o = OceanAt(pos);
                    double h = o == null ? 1e6 : o.Calm(pos, Surface);
                    if (h < 100 && DryReason(o, pos, UpAt(pos, o), null) != null) h = 1e6;
                    Apply(t, MustBeOff(t, h), t.CubeGrid);
                }
            }
            if (_notifyGrid.Count > 0) NotifyPilots();
        }

        private void Apply(IMyThrust t, bool off, IMyCubeGrid grid)
        {
            long id = t.EntityId;
            if (off)
            {
                if (!t.Enabled) return;                 // already off (by us, or by the player: leave it)
                if (_thrustOff.Count >= WaterSettings.MaxThrustersOff) return;
                t.Enabled = false;
                _thrustOff.Add(id);
                ThrustersDirty = true;
                if (grid != null)
                {
                    int flag = IsPropeller(t) ? 2 : 1, old;
                    _notifyGrid.TryGetValue(grid.EntityId, out old);
                    _notifyGrid[grid.EntityId] = old | flag;
                }
            }
            else if (_thrustOff.Remove(id))
            {
                if (!t.Enabled) t.Enabled = true;
                ThrustersDirty = true;
            }
        }

        // Tell a seated pilot why his thrusters or propellers just stopped (at most every 20 s each).
        private void NotifyPilots()
        {
            _players.Clear();
            MyAPIGateway.Players.GetPlayers(_players);
            foreach (var p in _players)
            {
                if (p == null || p.IsBot || p.Controller == null || p.Controller.ControlledEntity == null) continue;
                var seat = p.Controller.ControlledEntity.Entity as IMyShipController;
                if (seat == null || seat.CubeGrid == null) continue;
                int flags;
                if (!_notifyGrid.TryGetValue(seat.CubeGrid.EntityId, out flags)) continue;
                int last;
                if (_notifiedAt.TryGetValue(p.IdentityId, out last) && _tick - last < 1200) continue;
                _notifiedAt[p.IdentityId] = _tick;
                string msg = (flags & 1) != 0
                    ? "Thrusters don't work under water: they switch back on above it. Use propellers to move under water."
                    : "Propellers only work in water: they switch back on when they are under water.";
                MyVisualScriptLogicProvider.ShowNotification(msg, 5000, "Red", p.IdentityId);
            }
            _players.Clear();
            if (_notifiedAt.Count > 500) _notifiedAt.Clear();
        }

        // Switch back on every thruster the water switched off (water switched off, or this copy stands by).
        public void RestoreAllThrusters()
        {
            foreach (var id in _thrustOff)
            {
                IMyEntity e;
                var t = MyAPIGateway.Entities.TryGetEntityById(id, out e) ? e as IMyThrust : null;
                if (t != null && !t.Closed && !t.MarkedForClose && !t.Enabled) t.Enabled = true;
            }
            _thrustOff.Clear();
            ThrustersDirty = true;
        }

        // For the host to save and load the list (comma-separated block ids).
        public string SaveThrustersOff()
        {
            ThrustersDirty = false;
            var sb = new StringBuilder();
            foreach (var id in _thrustOff) { if (sb.Length > 0) sb.Append(','); sb.Append(id.ToString(CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }

        public void LoadThrustersOff(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (var part in text.Split(','))
            {
                long id;
                if (_thrustOff.Count >= WaterSettings.MaxThrustersOff) break;
                if (long.TryParse(part.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id != 0) _thrustOff.Add(id);
            }
        }

        // One line for the panel and "sub": thrusters stopped by the water and propellers working.
        private string ThrusterLine(IMyCubeGrid grid)
        {
            if (grid == null) return "";
            var list = ThrustersOf(grid);
            int stopped = 0, props = 0, propsOn = 0, noPower = 0;
            double fx = 0, fy = 0, fz = 0;      // full force per direction pair; opposite propellers do not add up
            double rx = 0, ry = 0, rz = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i];
                if (t == null || t.Closed) continue;
                if (!IsPropeller(t)) { if (_thrustOff.Contains(t.EntityId)) stopped++; continue; }
                props++;
                if (!t.IsWorking) { if (t.IsFunctional && t.Enabled) noPower++; continue; }
                propsOn++;
                switch (t.Orientation.Forward)
                {
                    case Base6Directions.Direction.Right: fx += t.MaxThrust; break;
                    case Base6Directions.Direction.Left: rx += t.MaxThrust; break;
                    case Base6Directions.Direction.Up: fy += t.MaxThrust; break;
                    case Base6Directions.Direction.Down: ry += t.MaxThrust; break;
                    case Base6Directions.Direction.Backward: fz += t.MaxThrust; break;
                    default: rz += t.MaxThrust; break;
                }
            }
            if (props == 0 && stopped == 0) return "No propellers";
            string more = "";
            if (noPower > 0) more = propsOn == 0 ? ": NO POWER" : ", " + noPower + " without power";
            if (propsOn > 0)
            {
                GridFloater f;
                double mass = grid.Physics == null ? 0 : grid.Physics.Mass, sub = 1;
                if (_floaterById.TryGetValue(grid.EntityId, out f))
                {
                    if (f.Group != null && f.Group.Mass > 0) mass = f.Group.Mass;
                    if (f.InWater) sub = f.Submerged;
                }
                double push = Math.Max(Math.Max(Math.Max(fx, rx), Math.Max(fy, ry)), Math.Max(fz, rz));
                double top = TopSpeed(Settings, push, mass, sub);
                more += top < 3
                    ? ", TOO WEAK for this weight: add propellers"
                    : string.Format(CultureInfo.InvariantCulture, ", about {0:0} m/s flat out", Math.Min(top, 100));
            }
            return string.Format(CultureInfo.InvariantCulture, "Propellers {0}/{1} on{2}{3}", propsOn, props, more,
                stopped > 0 ? ", " + stopped + " thruster" + (stopped == 1 ? "" : "s") + " off under water" : "");
        }

        // ------------------------------------------------------------------ text for chat commands

        public string StatusText()
        {
            var sb = new StringBuilder();
            sb.Append("Water ").Append(Settings.Enabled ? (Suspended ? "standing by (" + SuspendedWhy + ")" : "ON") : "OFF").Append(". ");
            if (_oceans.Count == 0) sb.Append("No ocean planet loaded. ");
            else
            {
                sb.Append("Oceans: ");
                for (int i = 0; i < _oceans.Count; i++)
                {
                    var o = _oceans[i];
                    int on = 0;
                    foreach (var z in o.Zones) if (z.Active) on++;
                    if (i > 0) sb.Append(", ");
                    sb.Append(o.Name);
                    if (o.Zones.Count > 0) sb.Append(" (dry areas ").Append(on).Append(" of ").Append(o.Zones.Count).Append(" on)");
                }
                sb.Append(". ");
            }
            sb.AppendFormat(CultureInfo.InvariantCulture, "In water now: {0} grids ({1} with ballast tanks), {2} players, {3} items ({4} near the sea, {5} kept dry). ",
                GridsInWater, SubsInWater, PlayersInWater, ItemsInWater, Candidates, DryNow);
            sb.Append("Surface: ").Append(SurfaceInfo).Append(". ");
            sb.AppendFormat(CultureInfo.InvariantCulture, "Sim speed {0:0.00}. ", _simRatio);
            if (Stride > 1) sb.Append("Lag protection: grids updated every ").Append(Stride).Append(" ticks (").Append(StrideWhy).Append("). ");
            else sb.Append("Grids updated every tick. ");
            if (_thrustOff.Count > 0) sb.Append(_thrustOff.Count).Append(" thrusters/propellers switched off by the water. ");
            if (GridErrors > 0) sb.Append(GridErrors).Append(" grid errors skipped (see the log).");
            return sb.ToString().TrimEnd();
        }

        public string HereText(Vector3D pos)
        {
            var o = OceanAt(pos);
            if (o == null) return "No ocean planet here.";
            double h = o.Calm(pos, Surface);
            if (Math.Abs(h) > 50000) return "You are far from the sea of " + o.Name + ".";
            if (h >= 0) return string.Format(CultureInfo.InvariantCulture, "{0:0.0} m above sea level ({1}).", h, o.Name);
            var dry = DryReason(o, pos, UpAt(pos, o), null);
            if (dry != null) return string.Format(CultureInfo.InvariantCulture, "{0:0.0} m below sea level, but dry here: {1}.", -h, dry);
            return string.Format(CultureInfo.InvariantCulture, "{0:0.0} m under water ({1}).", -h, o.Name);
        }

        // 1.3.1: "sub" also works for a player standing next to a grid with Ballast Tanks (a lone tank has no seat).
        public const double NearbyTankMeters = 50;

        // The grid with Ballast Tanks nearest to pos (0 m when pos is inside its box), among the grids near the sea.
        // null when none is within maxMeters.
        public IMyCubeGrid NearestTankGrid(Vector3D pos, double maxMeters)
        {
            IMyCubeGrid best = null;
            double bestD = maxMeters;
            for (int i = 0; i < _grids.Count; i++)
            {
                var f = _grids[i];
                var g = f.Grid;
                if (g == null || g.MarkedForClose || g.Closed || f.Group == null || f.Group.Tanks == 0) continue;
                var box = g.WorldAABB;
                double d = Vector3D.Distance(pos, Vector3D.Clamp(pos, box.Min, box.Max));
                if (d <= bestD) { bestD = d; best = g; }
            }
            return best;
        }

        public string SubText(IMyCubeGrid grid)
        {
            if (grid == null) return "Sit in your submarine's cockpit (or stand next to its Ballast Tanks) first.";
            GridFloater f;
            if (!_floaterById.TryGetValue(grid.EntityId, out f)) return grid.DisplayName + " is not near the sea.";
            var bg = f.Group;
            if (bg == null) return grid.DisplayName + ": no data yet, try again in a second.";
            var sb = new StringBuilder();
            sb.Append(grid.DisplayName).Append(": ");
            if (f.Dry != null) sb.Append("out of the water (").Append(f.Dry).Append("). ");
            else if (f.InWater) sb.AppendFormat(CultureInfo.InvariantCulture, "{0:0}% under water. ", f.Submerged * 100);
            else sb.Append("above the water. ");
            if (bg.Functional == 0)
            {
                // tanks that are still being built count as wrecked: no lift until they are welded up
                if (bg.Tanks > 0)
                    sb.Append(bg.Tanks == 1 ? "Its ballast tank is" : "All " + bg.Tanks + " of its ballast tanks are")
                      .Append(" wrecked or not fully built: no lift until welded up. ");
                sb.Append(Settings.HullBuoyancy > 0
                    ? "No working ballast tanks: it floats on its hull (lift " + Settings.HullBuoyancy.ToString("0.0#", CultureInfo.InvariantCulture) + " x weight)."
                    : "No working ballast tanks: it sinks. Only Ballast Tanks make a ship float.");
            }
            else
            {
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0} of {1} ballast tanks switched on, {2} not wrecked. They lift {3:0} t, the ship weighs {4:0} t{5}. ",
                    bg.Working, bg.Tanks, bg.Functional, bg.CapFull / 1000, bg.Mass / 1000, bg.CapFull < bg.Mass ? " (too heavy: add tanks)" : "");
                if (!double.IsNaN(bg.Slider))
                {
                    sb.AppendFormat(CultureInfo.InvariantCulture, "Slider {0:0} kg = {1}. ", bg.Slider, SliderMeaning(bg.Slider));
                    // the slider is the vanilla "Virtual Mass" one: more mass = more water in the tanks = it sinks
                    if (bg.Slider > HoldBandHigh) sb.Append("To float, drag the slider down to 100 (0 = rise fast). ");
                    else if (bg.Slider >= HoldBandLow) sb.Append("It stays at this depth: drag the slider below 140 to come up. ");
                }
                sb.AppendFormat(CultureInfo.InvariantCulture, "Lift {0:0.00} x weight (target {1:0.00}).", bg.Current, bg.Target);
            }
            sb.Append(' ').Append(ThrusterLine(grid)).Append('.');
            return sb.ToString();
        }

        public static string SliderHelp()
        {
            return "Ballast Tank slider: 0 = blow tanks (most lift), 100 = normal boat, 140-160 = hold depth (trims itself), 200 = dive. " +
                   "A 3x3x3 tank lifts 64 times a 1x1x1 tank. Only Ballast Tanks float a ship, thrusters stop under water: use propellers. " +
                   "Timer block: put [Ballast 150] in its name (any number 0-200, or [Blow], [Float], [Hold], [Dive]) and it sets all tanks when it goes off.";
        }

        public string ZonesText()
        {
            if (_oceans.Count == 0) RefreshOceans();
            var sb = new StringBuilder();
            foreach (var o in _oceans)
            {
                sb.Append(o.Name).Append(": ").Append(o.Zones.Count == 0 ? "no dry areas." : ZoneSummary(o)).Append('\n');
            }
            if (sb.Length == 0) sb.Append("No ocean planet loaded.");
            sb.Append("Extra dry areas in the settings: ").Append(Settings.ExtraDryZones.Count).Append(". Built-in areas: ")
              .Append(Settings.UseBuiltInDryZones ? "on" : "off").Append('.');
            return sb.ToString();
        }

        private static string ZoneSummary(Ocean o)
        {
            var sb = new StringBuilder();
            foreach (var z in o.Zones)
            {
                if (sb.Length > 0) sb.Append("; ");
                sb.Append(z.BuiltIn ? "" : "#" + (z.ExtraIndex + 1) + " ").Append(z.Name).Append(' ')
                  .Append(z.Active ? "ON" : "OFF").AppendFormat(CultureInfo.InvariantCulture, " (radius {0:0} m", z.RadiusMeters);
                if (!double.IsNaN(z.ProbeHeight))
                    sb.AppendFormat(CultureInfo.InvariantCulture, ", ground {0:0} m", z.ProbeHeight);
                sb.Append(')');
            }
            return sb.ToString();
        }

        // Adds a dry area centred where the admin stands. The host saves the settings and bumps Revision.
        public string AddDryZoneHere(Vector3D pos, double radius, string name)
        {
            var o = OceanAt(pos);
            if (o == null) return "No ocean planet here.";
            if (!(radius >= 10 && radius <= 50000)) return "Radius must be 10 to 50000 m.";
            if (Settings.ExtraDryZones.Count >= WaterSettings.MaxExtraDryZones)
                return "There are already " + Settings.ExtraDryZones.Count + " extra dry areas (the most allowed). Remove one first.";
            var dir = Vector3D.Normalize(pos - o.Center);
            Settings.ExtraDryZones.Add(new DryZone
            {
                Name = string.IsNullOrWhiteSpace(name) ? "dry area " + (Settings.ExtraDryZones.Count + 1) : (name.Trim().Length > 64 ? name.Trim().Substring(0, 64) : name.Trim()),
                Planet = o.Name,
                X = Math.Round(dir.X, 6), Y = Math.Round(dir.Y, 6), Z = Math.Round(dir.Z, 6),
                RadiusMeters = radius
            });
            return string.Format(CultureInfo.InvariantCulture, "Added dry area #{0} ({1:0} m radius) on {2}. Nothing floats inside it.",
                Settings.ExtraDryZones.Count, radius, o.Name);
        }

        public string RemoveDryZone(int number)
        {
            if (number < 1 || number > Settings.ExtraDryZones.Count)
                return "There is no extra dry area #" + number + ". There are " + Settings.ExtraDryZones.Count + ".";
            var z = Settings.ExtraDryZones[number - 1];
            Settings.ExtraDryZones.RemoveAt(number - 1);
            return "Removed dry area #" + number + " (" + z.Name + ").";
        }

        public string ListSettings()
        {
            var s = Settings;
            var c = CultureInfo.InvariantCulture;
            return string.Format(c,
                "Enabled {0}, SeaLevelMeters {1}, Buoyancy {2}, SelfRighting {3}, LinearDrag {4}, QuadraticDrag {5}, VerticalDrag {6}, " +
                "AngularDrag {7}, MinGridHeight {8}, MaxFloatingMassKg {9}, FloatPlayers {10}, PlayerBuoyancy {11}, PlayerDrag {12}, " +
                "TopUpHydrogenInWater {13}, FloatItems {14}, MatchVisibleSurface {15}, ScanIntervalTicks {16}, DryUnderground {17}, " +
                "DryInsideGrids {18}, UseBuiltInDryZones {19}, Ballast {20}, BallastChangePerSecond {21}, HullBuoyancy {22}, " +
                "DefaultBallastLiftTonnes {23}, BallastExtraLift {24}, SubmarineHud {25}, Planets {26}, BallastSubtypes {27}, " +
                "MaxGridsEveryTick {28}, DebrisMaxBlocks {29}, LowSimSpeed {30}, CostBudgetMs {31}, MaxFloatingItems {32}, " +
                "BallastLift {33}, ThrustersWorkUnderwater {34}, PropellersNeedWater {35}, PropellerSubtypes {36}, SurfaceDamping {37}, " +
                "ForwardDrag {38}, CalmPlayers {39}, SmoothPilotInWater {40}, " +
                "HeavyShipGlide {41}, GlideFromTonnes {42}, PropellerTopSpeed {43}, " +
                "NoOxygenUnderwater {44}, CrushDepth {45}, CrushZoneMeters {46}, DeepestSeaFloorMeters {47}, CrushMinutes {48}, " +
                "CrushGraceSeconds {49}, CrushWarnMeters {50}, CrushBlocksPerTick {51}, CrushBreaksPerTick {52}, " +
                "CrushWhere {53}, CrushMinDepthMeters {54}, CrushBelowMeters {55}, " +
                "Waves {56}, WaveSize {57}, WaveSpeed {58}, WaveRocking {59}, WaveShoreDepth {60}, WavePatches {61}, " +
                "Haze {62}, HazeLook {63}, HazeDarkMeters {64}",
                s.Enabled, s.SeaLevelMeters, s.Buoyancy, s.SelfRighting, s.LinearDrag, s.QuadraticDrag, s.VerticalDrag,
                s.AngularDrag, s.MinGridHeight, s.MaxFloatingMassKg, s.FloatPlayers, s.PlayerBuoyancy, s.PlayerDrag,
                s.TopUpHydrogenInWater, s.FloatItems, s.MatchVisibleSurface, s.ScanIntervalTicks, s.DryUnderground,
                s.DryInsideGrids, s.UseBuiltInDryZones, s.Ballast, s.BallastChangePerSecond, s.HullBuoyancy,
                s.DefaultBallastLiftTonnes, s.BallastExtraLift, s.SubmarineHud,
                s.AllPlanets ? "*" : string.Join(",", s.Planets), string.Join(",", s.BallastSubtypes),
                s.MaxGridsEveryTick, s.DebrisMaxBlocks, s.LowSimSpeed, s.CostBudgetMs, s.MaxFloatingItems,
                string.Join(",", s.BallastLift), s.ThrustersWorkUnderwater, s.PropellersNeedWater, string.Join(",", s.PropellerSubtypes),
                s.SurfaceDamping, s.ForwardDrag, s.CalmPlayers, s.SmoothPilotInWater,
                s.HeavyShipGlide, s.GlideFromTonnes, s.PropellerTopSpeed,
                s.NoOxygenUnderwater, s.CrushDepth, s.CrushZoneMeters, s.DeepestSeaFloorMeters, s.CrushMinutes,
                s.CrushGraceSeconds, s.CrushWarnMeters, s.CrushBlocksPerTick, s.CrushBreaksPerTick,
                s.CrushWhere, s.CrushMinDepthMeters, s.CrushBelowMeters,
                s.Waves, s.WaveSize, s.WaveSpeed, s.WaveRocking, s.WaveShoreDepth, s.WavePatches,
                s.Haze, s.HazeLook, s.HazeDarkMeters);
        }

        // Changes one setting by name (no reflection, so it also works in a mod script).
        // Returns null when done, else an error. The host clamps, saves and bumps Revision.
        public string SetValue(string name, string value)
        {
            if (string.IsNullOrEmpty(name) || value == null) return "Use: set <name> <value>. " + ListSettings();
            double d; int i; bool b;
            bool isD = double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && !double.IsNaN(d) && !double.IsInfinity(d);
            bool isI = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out i);
            bool isB = ParseBool(value, out b);
            var s = Settings;
            switch (name.ToLowerInvariant())
            {
                case "enabled": if (!isB) break; s.Enabled = b; return null;
                case "sealevelmeters": if (!isD) break; s.SeaLevelMeters = d; return null;
                case "buoyancy": if (!isD) break; s.Buoyancy = d; return null;
                case "selfrighting": if (!isD) break; s.SelfRighting = d; return null;
                case "lineardrag": if (!isD) break; s.LinearDrag = d; return null;
                case "forwarddrag": if (!isD) break; s.ForwardDrag = d; return null;
                case "heavyshipglide": if (!isD) break; s.HeavyShipGlide = d; return null;
                case "glidefromtonnes": if (!isD) break; s.GlideFromTonnes = d; return null;
                case "propellertopspeed": if (!isD) break; s.PropellerTopSpeed = d; return null;
                case "nooxygenunderwater": if (!isB) break; s.NoOxygenUnderwater = b; return null;
                case "crushdepth": if (!isB) break; s.CrushDepth = b; return null;
                case "crushwhere":
                    if (WaterSettings.CrushPlace(value) == null) return "CrushWhere can be floor, depth or deepest.";
                    s.CrushWhere = WaterSettings.CrushPlace(value);
                    return null;
                case "waves": if (!isB) break; s.Waves = b; return null;
                case "wavesize":
                    if (WaterSettings.WaveName(value) == null) return "WaveSize can be calm, normal or storm.";
                    s.WaveSize = WaterSettings.WaveName(value);
                    return null;
                case "wavespeed": if (!isD) break; s.WaveSpeed = d; return null;
                case "waverocking": if (!isD) break; s.WaveRocking = d; return null;
                case "waveshoredepth": if (!isD) break; s.WaveShoreDepth = d; return null;
                case "wavepatches": if (!isI) break; s.WavePatches = i; return null;
                case "haze": if (!isB) break; s.Haze = b; return null;
                case "hazelook":
                    if (WaterSettings.HazeName(value) == null) return "HazeLook can be light, normal or thick.";
                    s.HazeLook = WaterSettings.HazeName(value);
                    return null;
                case "hazedarkmeters": if (!isD) break; s.HazeDarkMeters = d; return null;
                case "crushmindepthmeters": if (!isD) break; s.CrushMinDepthMeters = d; return null;
                case "crushbelowmeters": if (!isD) break; s.CrushBelowMeters = d; return null;
                case "crushzonemeters": if (!isD) break; s.CrushZoneMeters = d; return null;
                case "deepestseafloormeters": if (!isD) break; s.DeepestSeaFloorMeters = d; return null;
                case "crushminutes": if (!isD) break; s.CrushMinutes = d; return null;
                case "crushgraceseconds": if (!isD) break; s.CrushGraceSeconds = d; return null;
                case "crushwarnmeters": if (!isD) break; s.CrushWarnMeters = d; return null;
                case "crushblockspertick": if (!isI) break; s.CrushBlocksPerTick = i; return null;
                case "crushbreakspertick": if (!isI) break; s.CrushBreaksPerTick = i; return null;
                case "calmplayers": if (!isB) break; s.CalmPlayers = b; return null;
                case "smoothpilotinwater": if (!isB) break; s.SmoothPilotInWater = b; return null;
                case "quadraticdrag": if (!isD) break; s.QuadraticDrag = d; return null;
                case "verticaldrag": if (!isD) break; s.VerticalDrag = d; return null;
                case "angulardrag": if (!isD) break; s.AngularDrag = d; return null;
                case "surfacedamping": if (!isD) break; s.SurfaceDamping = d; return null;
                case "mingridheight": if (!isD) break; s.MinGridHeight = d; return null;
                case "maxfloatingmasskg": if (!isD) break; s.MaxFloatingMassKg = d; return null;
                case "floatplayers": if (!isB) break; s.FloatPlayers = b; return null;
                case "playerbuoyancy": if (!isD) break; s.PlayerBuoyancy = d; return null;
                case "playerdrag": if (!isD) break; s.PlayerDrag = d; return null;
                case "topuphydrogeninwater": if (!isB) break; s.TopUpHydrogenInWater = b; return null;
                case "floatitems": if (!isB) break; s.FloatItems = b; return null;
                case "matchvisiblesurface": if (!isB) break; s.MatchVisibleSurface = b; return null;
                case "scanintervalticks": if (!isI) break; s.ScanIntervalTicks = i; return null;
                case "dryunderground": if (!isB) break; s.DryUnderground = b; return null;
                case "dryinsidegrids": if (!isB) break; s.DryInsideGrids = b; return null;
                case "usebuiltindryzones": if (!isB) break; s.UseBuiltInDryZones = b; return null;
                case "ballast": if (!isB) break; s.Ballast = b; return null;
                case "ballastchangepersecond": if (!isD) break; s.BallastChangePerSecond = d; return null;
                case "hullbuoyancy": if (!isD) break; s.HullBuoyancy = d; return null;
                case "defaultballastlifttonnes": if (!isD) break; s.DefaultBallastLiftTonnes = d; return null;
                case "thrustersworkunderwater": if (!isB) break; s.ThrustersWorkUnderwater = b; return null;
                case "propellersneedwater": if (!isB) break; s.PropellersNeedWater = b; return null;
                case "ballastlift":
                    {
                        var list = new List<string>(value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                        foreach (var x in list) { string n; double t; if (!WaterSettings.ParseLift(x, out n, out t)) return "Bad entry " + x + ": use Subtype=tonnes,Subtype=tonnes"; }
                        s.BallastLift = list;
                        return null;
                    }
                case "propellersubtypes":
                    s.PropellerSubtypes = new List<string>(value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    return null;
                case "ballastextralift": if (!isD) break; s.BallastExtraLift = d; return null;
                case "submarinehud": if (!isB) break; s.SubmarineHud = b; return null;
                case "maxgridseverytick": if (!isI) break; s.MaxGridsEveryTick = i; return null;
                case "debrismaxblocks": if (!isI) break; s.DebrisMaxBlocks = i; return null;
                case "lowsimspeed": if (!isD) break; s.LowSimSpeed = d; return null;
                case "costbudgetms": if (!isD) break; s.CostBudgetMs = d; return null;
                case "maxfloatingitems": if (!isI) break; s.MaxFloatingItems = i; return null;
                case "planets":
                    s.Planets = new List<string>(value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    return null;
                case "ballastsubtypes":
                    s.BallastSubtypes = new List<string>(value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    return null;
                default:
                    return "Unknown setting " + name + ". " + ListSettings();
            }
            return "Bad value for " + name + ": " + value;
        }

        public static bool ParseBool(string v, out bool b)
        {
            b = false;
            if (v == null) return false;
            var t = v.Trim().ToLowerInvariant();
            if (t == "1" || t == "true" || t == "on" || t == "yes") { b = true; return true; }
            if (t == "0" || t == "false" || t == "off" || t == "no") { b = false; return true; }
            return false;
        }

        public static bool Contains(List<string> list, string s)
        {
            if (list == null || s == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i], s, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
