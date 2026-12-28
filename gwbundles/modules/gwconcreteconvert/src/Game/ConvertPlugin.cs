// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using Newtonsoft.Json;
using NLog;
using Torch;
using Torch.API;

namespace GwConcreteConvert.Game
{
    // Replaces the old "gregs tools" concrete pack. Any old AQD concrete block that reaches the server, in a
    // blueprint loaded into a projector, a paste or a spawned grid, is switched to its twin in Golden's
    // Building Blocks Mod (mod.io 6572679) before the game reads it. Xbox players can't run scripts or
    // convert blueprints themselves, so the server does it for them.
    public class ConvertPlugin : GwBundles.Core.GwModule
    {
        static readonly Logger Log = LogManager.GetLogger("GwConcreteConvert");
        public static ConvertPlugin Instance { get; private set; }
        public ConvertConfig Config = new ConvertConfig();
        string _cfgPath;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwConcreteConvert.json");
            string err;
            if (!Reload(out err) && err != null) Log.Error("GwConcreteConvert: config could not be read (" + err + "). Using defaults.");
            if (!File.Exists(_cfgPath)) Save();
            Log.Info("GwConcreteConvert loaded. Enabled=" + Config.Enabled + ". Patched: " +
                     (Patches.Active.Count == 0 ? "none yet" : string.Join(", ", Patches.Active)) +
                     (Patches.Failed.Count == 0 ? "" : ". NOT patched: " + string.Join(", ", Patches.Failed)));
        }

        public bool Reload(out string error)
        {
            error = null;
            if (!File.Exists(_cfgPath)) return false;
            try
            {
                var c = JsonConvert.DeserializeObject<ConvertConfig>(File.ReadAllText(_cfgPath));
                if (c == null) { error = "empty file"; return false; }
                if (string.IsNullOrEmpty(c.PlayerMessage)) c.PlayerMessage = new ConvertConfig().PlayerMessage;
                Config = c;
                return true;
            }
            catch (Exception e) { error = e.Message; return false; }
        }

        public void Save()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwConcreteConvert could not save its config."); }
        }
    }
}
