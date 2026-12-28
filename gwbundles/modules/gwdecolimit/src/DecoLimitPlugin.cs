// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;
using VRage.Game.Entity;
using VRage.Groups;

namespace GwDecoLimit
{
    // GwDecoLimit: keeps at most N spinning decorative parts (GW Plane Parts mod, subtypes GWDeco_*) switched on per ship.
    // A ship = a grid plus everything joined to it by rotors, hinges, pistons and wheels (mechanical group).
    // Extra parts are switched off (they stay on the ship as decoration, they just stop spinning) and the owner is told once a minute.
    // Only ships that have GWDeco blocks are checked, every CheckSeconds, on the game thread.
    public class DecoLimitPlugin : GwBundles.Core.GwModule
    {
        public static DecoLimitPlugin Instance;
        internal static readonly Logger Log = LogManager.GetLogger("GwDecoLimit");
        public DecoConfig Config;
        string _configPath;

        readonly HashSet<MyCubeGrid> _grids = new HashSet<MyCubeGrid>();
        readonly Dictionary<long, DateTime> _lastWarn = new Dictionary<long, DateTime>();
        bool _running;
        int _tick;
        public int SwitchedOffTotal;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _configPath = Path.Combine(StoragePath, "GwDecoLimit", "config.json");
            Config = DecoConfig.Load(_configPath);
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwDecoLimit 0.1.0 loaded. Enabled=" + Config.Enabled + ", max spinning parts per ship=" + Config.MaxPerShip + ". Commands: !decolimit");
        }

        public void SaveConfig() { Config.Save(_configPath); }

        public static bool IsDeco(MyCubeBlock b)
        {
            return b is MyThrust && b.BlockDefinition.Id.SubtypeName.StartsWith("GWDeco_", StringComparison.Ordinal);
        }

        void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                MyEntities.OnEntityAdd += OnEntityAdd;
                foreach (var e in GwBundles.Core.GwShared.Entities) OnEntityAdd(e);
                _running = true;
                Log.Info("Watching " + _grids.Count + " grids with decorative parts.");
            }
            else if (state == TorchSessionState.Unloading)
            {
                _running = false;
                MyEntities.OnEntityAdd -= OnEntityAdd;
                _grids.Clear();
            }
        }

        void OnEntityAdd(MyEntity e)
        {
            var g = e as MyCubeGrid;
            if (g == null) return;
            g.OnFatBlockAdded += b => { if (IsDeco(b)) _grids.Add(g); };
            if (g.GetFatBlocks().Any(IsDeco)) _grids.Add(g);
        }

        public override void Update()
        {
            base.Update();
            if (!_running || !Config.Enabled) return;
            if (++_tick < Math.Max(1, Config.CheckSeconds) * 60) return;
            _tick = 0;
            try { CheckAll(); }
            catch (Exception ex) { Log.Warn(ex, "Check failed"); }
        }

        public void CheckAll()
        {
            _grids.RemoveWhere(g => g == null || g.Closed || g.MarkedForClose);
            var done = new HashSet<MyCubeGrid>();
            foreach (var g in _grids.ToList())
            {
                if (done.Contains(g)) continue;
                var ship = new List<MyCubeGrid>();
                var grp = Config.CountConnectedSubgrids ? MyCubeGridGroups.Static.Mechanical.GetGroup(g) : null;
                if (grp != null) foreach (var n in grp.Nodes) ship.Add(n.NodeData); else ship.Add(g);
                foreach (var s in ship) done.Add(s);
                var on = ship.SelectMany(s => s.GetFatBlocks()).Where(IsDeco).Cast<MyThrust>()
                             .Where(t => t.Enabled && !t.Closed).OrderBy(t => t.EntityId).ToList();
                if (on.Count <= Config.MaxPerShip) continue;
                var extra = on.Skip(Config.MaxPerShip).ToList();
                foreach (var t in extra) t.Enabled = false;
                SwitchedOffTotal += extra.Count;
                Warn(g, on.Count, extra.Count);
            }
        }

        void Warn(MyCubeGrid g, int had, int off)
        {
            long owner = g.BigOwners.Count > 0 ? g.BigOwners[0] : 0;
            Log.Info("Grid '" + g.DisplayName + "' had " + had + " spinning decor parts on; switched " + off + " off (max " + Config.MaxPerShip + ").");
            if (owner == 0 || string.IsNullOrEmpty(Config.Message)) return;
            DateTime last;
            if (_lastWarn.TryGetValue(owner, out last) && (DateTime.UtcNow - last).TotalSeconds < 60) return;
            _lastWarn[owner] = DateTime.UtcNow;
            var msg = Config.Message.Replace("{ship}", g.DisplayName).Replace("{max}", Config.MaxPerShip.ToString()).Replace("{off}", off.ToString());
            MyVisualScriptLogicProvider.SendChatMessage(msg, "Server", owner);
        }
    }

    // Settings, kept in Instance/GwDecoLimit/config.json. Edit while the server is off, or use !decolimit in game.
    public class DecoConfig
    {
        public bool Enabled = true;
        // How many GW Plane Parts decor blocks (props, rotors, jets, fans) may be switched on at once per ship.
        public int MaxPerShip = 6;
        // true = a ship counts with everything joined by rotors/hinges/pistons/wheels; false = each grid on its own.
        public bool CountConnectedSubgrids = true;
        public int CheckSeconds = 10;
        public string Message = "{ship}: only {max} spinning decor parts (props, rotors, jets) can run per ship on this server, so {off} were switched off. They still look the part, they just don't spin.";

        public static DecoConfig Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var c = JsonConvert.DeserializeObject<DecoConfig>(File.ReadAllText(path));
                    if (c != null) { c.Save(path); return c; }
                }
            }
            catch (Exception) { }
            var d = new DecoConfig();
            d.Save(path);
            return d;
        }

        public void Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch (Exception) { }
        }
    }
}
