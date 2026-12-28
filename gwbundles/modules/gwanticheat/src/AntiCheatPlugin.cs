// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using Newtonsoft.Json;
using NLog;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;

namespace GwAntiCheat
{
    public class AntiCheatPlugin : GwBundles.Core.GwModule
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static AntiCheatPlugin Instance { get; private set; }
        public AntiCheatConfig Config = new AntiCheatConfig();
        public Guard Guard { get; private set; }
        public ITorchBase TorchBase { get; private set; }
        private string _cfgPath;
        private volatile bool _loaded;
        private int _tick;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            TorchBase = torch;
            _cfgPath = Path.Combine(StoragePath, "GwAntiCheat.json");
            string err;
            if (!TryLoad(out err) && err != null) Log.Error("GwAntiCheat: config could not be read (" + err + "). Using defaults.");
            SaveConfig(); // writes new settings into an older file too
            Guard = new Guard(this);
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSession;
            Log.Info("GwAntiCheat loaded. Enabled=" + Config.Enabled + ".");
        }

        private void OnSession(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded) { Guard.Reset(); _loaded = true; Log.Info("GwAntiCheat running."); }
            else if (state == TorchSessionState.Unloading) { _loaded = false; Guard.Reset(); }
        }

        public override void Update()
        {
            if (!_loaded || !Config.Enabled) return;
            if (++_tick < Math.Max(5, Config.CheckEveryTicks)) return;
            _tick = 0;
            try { Guard.Check(); }
            catch (Exception e) { Log.Error(e, "GwAntiCheat check failed."); }
        }

        public bool TryLoad(out string error)
        {
            error = null;
            if (!File.Exists(_cfgPath)) return false;
            try
            {
                var c = JsonConvert.DeserializeObject<AntiCheatConfig>(File.ReadAllText(_cfgPath));
                if (c == null) { error = "empty file"; return false; }
                if (c.ExemptSteamIds == null) c.ExemptSteamIds = new System.Collections.Generic.List<ulong>();
                if (c.KnownStaffSteamIds == null) c.KnownStaffSteamIds = new System.Collections.Generic.List<ulong>();
                Config = c;
                return true;
            }
            catch (Exception e) { error = e.Message; return false; }
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwAntiCheat could not save its config."); }
        }
    }
}
