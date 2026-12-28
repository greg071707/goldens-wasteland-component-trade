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

namespace GwOfflineProtection
{
    public class OfflineProtectionPlugin : TorchPluginBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static OfflineProtectionPlugin Instance { get; private set; }
        public OpConfig Config = new OpConfig();
        public Protector Protector { get; private set; }

        private string _cfgPath;
        private volatile bool _loaded;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwOfflineProtection.json");
            string err;
            if (!TryLoad(out err) && err != null)
                Log.Error("GwOfflineProtection: config could not be read (" + err + "). Using defaults until it is fixed.");
            if (!File.Exists(_cfgPath)) SaveConfig();

            Protector = new Protector(this, Path.Combine(StoragePath, "GwOfflineProtection.state.json"));

            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSession;
            else Log.Warn("GwOfflineProtection: no session manager, the plugin will not run.");

            Log.Info("GwOfflineProtection loaded. TestMode=" + Config.TestMode + ", base radius " + Config.BaseRadiusMeters + " m.");
        }

        private void OnSession(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                Protector.OnLoaded();
                if (!Config.TestMode && Config.ImportOldState)
                    Log.Info("GwOfflineProtection: old state " + Protector.ImportOld(OldStatePath, false) + ".");
                _loaded = true;
            }
            else if (state == TorchSessionState.Unloading)
            {
                _loaded = false;
                Protector.OnUnloading();
            }
        }

        public override void Update()
        {
            if (!_loaded) return;
            try { Protector.Tick(); }
            catch (Exception e) { Log.Error(e, "GwOfflineProtection tick failed."); }
        }

        // Other plugins (e.g. hacking) can call this, directly or by reflection:
        // GwOfflineProtection.OfflineProtectionPlugin.IsGridProtected(gridEntityId)
        public static bool IsGridProtected(long gridId)
        {
            var i = Instance;
            return i != null && i.Protector != null && i.Protector.IsProtected(gridId);
        }

        public string OldStatePath { get { return Path.Combine(StoragePath, "OfflineProtection.state.txt"); } }

        public bool TryLoad(out string error)
        {
            error = null;
            if (!File.Exists(_cfgPath)) return false;
            try
            {
                var c = JsonConvert.DeserializeObject<OpConfig>(File.ReadAllText(_cfgPath));
                if (c == null) { error = "empty file"; return false; }
                if (c.ExtraOffTypes == null) c.ExtraOffTypes = new System.Collections.Generic.List<string>();
                Config = c;
                return true;
            }
            catch (Exception e) { error = e.Message; return false; }
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwOfflineProtection could not save its config."); }
        }
    }
}
