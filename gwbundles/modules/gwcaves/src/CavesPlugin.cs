// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;

namespace GwCaves
{
    // Settings, saved as Instance/GwCaves.json. Layout settings only matter BEFORE the caves are first carved.
    public class CavesConfig
    {
        public bool Enabled = true;
        // Planet generator subtypes that get caves.
        public List<string> Planets = new List<string> { "GWWastelandS4" };
        // Same seed = same caves. Change only before the first carve.
        public int Seed = 4242;
        // Number of separate cave systems on the planet.
        public int CaveSystems = 14;
        public int LargeChambersMin = 1, LargeChambersMax = 2;
        public int SmallChambersMin = 3, SmallChambersMax = 5;
        // Chamber radius across (m) and floor-to-roof height (m).
        public double LargeRadiusMin = 45, LargeRadiusMax = 70, LargeHeightMin = 30, LargeHeightMax = 45;
        public double SmallRadiusMin = 14, SmallRadiusMax = 24, SmallHeightMin = 10, SmallHeightMax = 16;
        // Tunnel radius (m). 6-8 m fits rovers and small ships.
        public double TunnelRadiusMin = 6, TunnelRadiusMax = 8;
        public int EntrancesMin = 2, EntrancesMax = 3;
        // Entrance ramp steepness (0.3 = about 17 degrees, drivable).
        public double EntranceSlope = 0.3;
        // Sea level above the planet's base radius (same as GwWater). Caves stay above it so nothing floats inside.
        public double SeaLevelMeters = 0;
        public double MinFloorAboveSea = 25;
        public double MinLandAboveSea = 120;
        public double RoofThickness = 20;
        // Cave systems are at least this far apart, and never placed within KeepAwayFromGrids of a base.
        public double SystemSpacing = 4000;
        public double KeepAwayFromGrids = 500;
        // Carving stops after this many seconds per startup and carries on at the next restart.
        public double MaxCarveSecondsPerStartup = 300;
        // Each startup, check a few cave spots are still open (e.g. after a crash before the world saved) and re-carve if not.
        public bool VerifyOnStartup = true;
        // Lets every player use !caves nearest.
        public bool PlayersCanFindCaves = true;
    }

    public class PlanetCaves
    {
        public string MapId;
        public int Seed;
        public DateTime PlannedUtc;
        public List<CaveSystem> Systems = new List<CaveSystem>();
        public List<Prim> Prims = new List<Prim>();
        public int BlocksDone;
        public int BlocksTotal;
        public bool Done;
        public DateTime CarvedUtc;
    }

    public class CavesState
    {
        public Dictionary<string, PlanetCaves> Planets = new Dictionary<string, PlanetCaves>();
    }

    public class CavesPlugin : GwBundles.Core.GwModule
    {
        public static readonly Logger Log = LogManager.GetLogger("GwCaves");
        public static CavesPlugin Instance { get; private set; }

        public CavesConfig Config = new CavesConfig();
        public CavesState Saved = new CavesState();
        private string _cfgPath, _statePath;
        public string CellsPath { get; private set; }
        private bool _loaded, _startupDone;
        private int _ticksSinceLoad;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwCaves.json");
            _statePath = Path.Combine(StoragePath, "GwCavesState.json");
            CellsPath = Path.Combine(StoragePath, "GwCaves.cells.json");
            if (File.Exists(_cfgPath))
            {
                try { Config = JsonConvert.DeserializeObject<CavesConfig>(File.ReadAllText(_cfgPath)) ?? new CavesConfig(); }
                catch (Exception e) { Log.Warn(e, "GwCaves config unreadable, using defaults."); Config = new CavesConfig(); }
            }
            SaveConfig();
            if (File.Exists(_statePath))
            {
                try { Saved = JsonConvert.DeserializeObject<CavesState>(File.ReadAllText(_statePath)) ?? new CavesState(); }
                catch (Exception e) { Log.Error(e, "GwCaves state unreadable. NOT planning new caves until it is fixed or deleted."); Saved = null; }
            }
            var sessions = torch.Managers.GetManager<ITorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwCaves loaded.");
        }

        private void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded) { _loaded = true; _ticksSinceLoad = 0; _startupDone = false; }
            else if (state == TorchSessionState.Unloading) { _loaded = false; SaveState(); }
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwCaves could not save its config."); }
        }

        public void SaveState()
        {
            if (Saved == null) return;
            try
            {
                var tmp = _statePath + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(Saved, Formatting.Indented));
                if (File.Exists(_statePath)) File.Delete(_statePath);
                File.Move(tmp, _statePath);
            }
            catch (Exception e) { Log.Warn(e, "GwCaves could not save its state."); }
        }

        public override void Update()
        {
            if (!_loaded || _startupDone || MySession.Static == null) return;
            // Wait a little: GwVoxelRefill does its startup pass at tick 10, caves come after it.
            if (++_ticksSinceLoad < 30) return;
            _startupDone = true;
            if (!Config.Enabled || Saved == null) return;
            try { StartupPass(); }
            catch (Exception e) { Log.Error(e, "GwCaves startup pass failed."); }
        }

        public IEnumerable<MyPlanet> CavePlanets()
        {
            var want = new HashSet<string>(Config.Planets ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (var e in GwBundles.Core.GwShared.Entities.ToList())
            {
                var p = e as MyPlanet;
                if (p == null || p.Closed || p.MarkedForClose || p.Generator == null) continue;
                if (want.Count == 0 || want.Contains(p.Generator.Id.SubtypeName)) yield return p;
            }
        }

        public static string MapId(MyPlanet map)
        {
            // Must match GwVoxelRefill's VoxelWorker.MapId.
            return string.IsNullOrEmpty(map.StorageName) ? "entity-" + map.EntityId : map.StorageName;
        }

        private void StartupPass()
        {
            bool carvedSomething = false;
            var deadline = DateTime.UtcNow.AddSeconds(Math.Max(10, Config.MaxCarveSecondsPerStartup));
            foreach (var planet in CavePlanets())
            {
                var id = MapId(planet);
                PlanetCaves pc;
                if (!Saved.Planets.TryGetValue(id, out pc))
                {
                    pc = PlanFor(planet);
                    if (pc == null) continue;
                    Saved.Planets[id] = pc;
                    SaveState();
                }
                // Tell GwVoxelRefill where the caves are BEFORE carving, so it doesn't treat them as mining holes.
                CaveCells.Write(CellsPath, Saved);

                var carver = new CaveCarver(planet, pc);
                if (pc.Done && Config.VerifyOnStartup)
                {
                    int probes;
                    int closed = carver.CountClosedProbes(out probes);
                    // Many spots solid = the carving was lost (crash before save). A few = someone filled them in; leave those.
                    if (probes > 0 && closed * 4 >= probes)
                    {
                        Log.Warn("GwCaves: " + closed + " cave spot(s) on " + id + " are solid again (world not saved after carving, or refilled). Re-carving.");
                        pc.Done = false; pc.BlocksDone = 0;
                    }
                }
                if (pc.Done) continue;
                var r = carver.Carve(deadline);
                carvedSomething = true;
                Log.Info("GwCaves on " + id + ": " + r);
                SaveState();
                if (pc.Done) carver.LogStorageSize();
            }
            if (carvedSomething) SaveWorld();
        }

        public PlanetCaves PlanFor(MyPlanet planet)
        {
            var c = Config;
            var s = new PlanSettings
            {
                Seed = c.Seed, CaveSystems = c.CaveSystems, SeaRadius = planet.AverageRadius + c.SeaLevelMeters,
                LargeMin = c.LargeChambersMin, LargeMax = c.LargeChambersMax, SmallMin = c.SmallChambersMin, SmallMax = c.SmallChambersMax,
                LargeRadiusMin = c.LargeRadiusMin, LargeRadiusMax = c.LargeRadiusMax, LargeHeightMin = c.LargeHeightMin, LargeHeightMax = c.LargeHeightMax,
                SmallRadiusMin = c.SmallRadiusMin, SmallRadiusMax = c.SmallRadiusMax, SmallHeightMin = c.SmallHeightMin, SmallHeightMax = c.SmallHeightMax,
                TunnelRadiusMin = c.TunnelRadiusMin, TunnelRadiusMax = c.TunnelRadiusMax, EntrancesMin = c.EntrancesMin, EntrancesMax = c.EntrancesMax,
                EntranceSlope = c.EntranceSlope, MinFloorAboveSea = c.MinFloorAboveSea, MinLandAboveSea = c.MinLandAboveSea,
                RoofThickness = c.RoofThickness, SystemSpacing = c.SystemSpacing, KeepAwayFromGrids = c.KeepAwayFromGrids
            };
            var start = DateTime.UtcNow;
            var plan = CavePlanner.Plan(s, new GameSurface(planet), m => Log.Info(m));
            if (plan.Systems.Count == 0)
            {
                Log.Warn("GwCaves found no room for caves on " + MapId(planet) + " (radius " + planet.AverageRadius + "). Check SeaLevelMeters / MinLandAboveSea.");
                return null;
            }
            double vol = plan.Prims.Sum(p => p.Volume());
            Log.Info("GwCaves planned " + plan.Systems.Count + " cave systems, " + plan.Prims.Count + " shapes, about " +
                     (vol / 1e6).ToString("0.0") + " million m3 of rock to remove, in " + (DateTime.UtcNow - start).TotalSeconds.ToString("0.0") + " s.");
            return new PlanetCaves
            {
                MapId = MapId(planet), Seed = c.Seed, PlannedUtc = DateTime.UtcNow, Systems = plan.Systems, Prims = plan.Prims
            };
        }

        private void SaveWorld()
        {
            try
            {
                Torch.Save();
                Log.Info("GwCaves asked Torch to save the world so the caves are kept.");
            }
            catch (Exception e) { Log.Warn(e, "GwCaves could not trigger a world save; the caves are saved at the next normal save."); }
        }
    }
}
