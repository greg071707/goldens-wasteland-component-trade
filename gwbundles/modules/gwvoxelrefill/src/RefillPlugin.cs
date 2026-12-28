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
using VRage.Game.Entity;
using VRage.ModAPI;

namespace GwVoxelRefill
{
    // Settings, saved as Instance/GwVoxelRefill.json.
    public class RefillConfig
    {
        // Master switch.
        public bool Enabled = true;

        // Fill in mined holes every time the server starts (before anyone is in).
        public bool RefillOnStartup = true;

        // A hole is only filled when nobody has dug in that 16 m cube for this many hours.
        // Keeps the plugin from filling a hole someone is still mining.
        public double QuietHours = 2;

        // Weekly ore reset: the day and server-clock hour it becomes due.
        public DayOfWeek OreResetDay = DayOfWeek.Sunday;
        public int OreResetHour = 0;

        // true: ores come back only at a restart ON the reset day. A missed Sunday waits for the next one.
        // false: the first restart on or after the reset day catches up.
        public bool OreResetOnlyOnResetDay = true;

        // Never touch voxels within this many metres of a grid or a character (offline players included).
        // Bases built down in a hole stay as they are.
        public double KeepAwayMeters = 15;

        // Voxel materials whose mined ore is in this list are NOT ore (they come back right away).
        // Everything else (iron, gold, uranium, ice...) is ore and only comes back on reset day.
        public List<string> NotOre = new List<string> { "Stone", "Organic" };

        // Material used where ore was dug out and the hole is filled during the week.
        // Empty = use the most common non-ore material in that same 16 m cube (matches the ground around it).
        public string FillMaterial = "";

        // Also track asteroids (Season 4 is planet-only, so off).
        public bool IncludeAsteroids = false;
    }

    // What has been dug, saved as Instance/GwVoxelRefillState.json so a restart remembers it.
    public class MapState
    {
        // cell key -> last time someone dug there (UTC ticks). Holes not filled yet.
        public Dictionary<long, long> Holes = new Dictionary<long, long>();
        // cells dug since the last ore reset. Ore here comes back on reset day.
        public HashSet<long> OreCells = new HashSet<long>();
    }

    public class RefillState
    {
        public DateTime LastOreResetUtc = DateTime.MinValue;
        public Dictionary<string, MapState> Maps = new Dictionary<string, MapState>();
    }

    public class RefillPlugin : GwBundles.Core.GwModule
    {
        public static RefillPlugin Instance;
        public RefillConfig Config = new RefillConfig();
        public RefillState Saved = new RefillState();
        public VoxelWorker Worker;

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private string _cfgPath, _statePath;
        private bool _loaded, _startupDone;
        private int _ticksSinceLoad;
        private DateTime _nextSave = DateTime.MaxValue;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwVoxelRefill.json");
            _statePath = Path.Combine(StoragePath, "GwVoxelRefillState.json");
            if (File.Exists(_cfgPath))
            {
                try { Config = JsonConvert.DeserializeObject<RefillConfig>(File.ReadAllText(_cfgPath)) ?? new RefillConfig(); }
                catch (Exception e) { Log.Warn(e, "GwVoxelRefill config unreadable, using defaults."); Config = new RefillConfig(); }
            }
            SaveConfig();
            if (File.Exists(_statePath))
            {
                try { Saved = JsonConvert.DeserializeObject<RefillState>(File.ReadAllText(_statePath)) ?? new RefillState(); }
                catch (Exception e) { Log.Warn(e, "GwVoxelRefill state unreadable, starting empty."); Saved = new RefillState(); }
            }
            Worker = new VoxelWorker(this);

            var sessions = torch.Managers.GetManager<ITorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwVoxelRefill loaded. Tracking " + Saved.Maps.Count + " voxel map(s).");
        }

        private void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded) { _loaded = true; _ticksSinceLoad = 0; }
            else if (state == TorchSessionState.Unloading)
            {
                _loaded = false;
                Worker.Detach();
                SaveState();
            }
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwVoxelRefill could not save its config."); }
        }

        public void SaveState()
        {
            try
            {
                var tmp = _statePath + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(Saved));
                if (File.Exists(_statePath)) File.Delete(_statePath);
                File.Move(tmp, _statePath);
            }
            catch (Exception e) { Log.Warn(e, "GwVoxelRefill could not save its state."); }
        }

        // Game thread, every tick.
        public override void Update()
        {
            if (!_loaded || MySession.Static == null) return;
            try
            {
                if (!_startupDone)
                {
                    // Give the world a few ticks to finish adding entities, then hook the planets and run the startup pass.
                    if (++_ticksSinceLoad < 10) return;
                    _startupDone = true;
                    Worker.AttachAll();
                    if (Config.Enabled) StartupPass();
                    _nextSave = DateTime.UtcNow.AddMinutes(5);
                    return;
                }
                if (DateTime.UtcNow >= _nextSave)
                {
                    _nextSave = DateTime.UtcNow.AddMinutes(5);
                    SaveState();
                }
            }
            catch (Exception e) { Log.Error(e, "GwVoxelRefill update failed."); }
        }

        private void StartupPass()
        {
            var now = DateTime.UtcNow;
            if (OreResetDue(now))
            {
                var r = Worker.OreReset();
                Saved.LastOreResetUtc = now;
                Log.Info("GwVoxelRefill weekly ore reset: " + r);
            }
            if (Config.RefillOnStartup)
            {
                var r = Worker.Refill(Config.QuietHours);
                Log.Info("GwVoxelRefill startup refill: " + r);
            }
            SaveState();
        }

        // Start of the most recent reset day at the reset hour, in server local time, as UTC.
        public DateTime LastResetMomentUtc(DateTime nowUtc)
        {
            var local = nowUtc.ToLocalTime();
            int back = ((int)local.DayOfWeek - (int)Config.OreResetDay + 7) % 7;
            var moment = local.Date.AddDays(-back).AddHours(Math.Max(0, Math.Min(23, Config.OreResetHour)));
            if (moment > local) moment = moment.AddDays(-7);
            return moment.ToUniversalTime();
        }

        public bool OreResetDue(DateTime nowUtc)
        {
            var moment = LastResetMomentUtc(nowUtc);
            if (Saved.LastOreResetUtc >= moment) return false;
            if (Config.OreResetOnlyOnResetDay && nowUtc.ToLocalTime().DayOfWeek != Config.OreResetDay) return false;
            return true;
        }

        public DateTime NextResetMomentUtc(DateTime nowUtc)
        {
            return LastResetMomentUtc(nowUtc).AddDays(7);
        }

        public static IEnumerable<MyVoxelBase> VoxelMaps(bool includeAsteroids)
        {
            foreach (var e in GwBundles.Core.GwShared.Entities.ToList())
            {
                var v = e as MyVoxelBase;
                if (v == null || v.Closed || v.MarkedForClose) continue;
                if (v is MyPlanet || (includeAsteroids && v is MyVoxelMap)) yield return v;
            }
        }
    }
}
