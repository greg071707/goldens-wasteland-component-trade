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

namespace GwHacking
{
    public class HackingPlugin : GwBundles.Core.GwModule
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static HackingPlugin Instance { get; private set; }
        public HackConfig Config = new HackConfig();
        public Hacker Hacker { get; private set; }
        private string _cfgPath;
        private volatile bool _loaded;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwHacking.json");
            string err;
            if (!TryLoad(out err) && err != null) Log.Error("GwHacking: config could not be read (" + err + "). Using defaults.");
            if (!File.Exists(_cfgPath)) SaveConfig();
            Hacker = new Hacker(this);
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSession;
            Log.Info("GwHacking loaded. Enabled=" + Config.Enabled + ".");
        }

        private void OnSession(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded) { Hacker.OnLoaded(); _loaded = true; }
            else if (state == TorchSessionState.Unloading) { _loaded = false; Hacker.OnUnloading(); }
        }

        public override void Update()
        {
            if (!_loaded) return;
            try { Hacker.Tick(); }
            catch (Exception e) { Log.Error(e, "GwHacking tick failed."); }
        }

        public bool TryLoad(out string error)
        {
            error = null;
            if (!File.Exists(_cfgPath)) return false;
            try
            {
                var c = JsonConvert.DeserializeObject<HackConfig>(File.ReadAllText(_cfgPath));
                if (c == null) { error = "empty file"; return false; }
                if (c.HackerSubtypes == null) c.HackerSubtypes = new HackConfig().HackerSubtypes;
                if (c.FirewallSubtypes == null) c.FirewallSubtypes = new HackConfig().FirewallSubtypes;
                if (c.NeverHackTypes == null) c.NeverHackTypes = new System.Collections.Generic.List<string>();
                Config = c;
                return true;
            }
            catch (Exception e) { error = e.Message; return false; }
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwHacking could not save its config."); }
        }
    }
}
