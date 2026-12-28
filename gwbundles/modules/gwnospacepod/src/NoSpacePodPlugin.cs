// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using NLog;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Managers.PatchManager;
using Torch.Session;

namespace GwNoSpacePod
{
    // GwNoSpacePod: removes the space pod respawn option. Planet drop pods and medical rooms stay.
    public class NoSpacePodPlugin : GwBundles.Core.GwModule
    {
        public static NoSpacePodPlugin Instance;
        internal static readonly Logger Log = LogManager.GetLogger("GwNoSpacePod");

        public SpacePodConfig Config;
        string _configPath;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _configPath = Path.Combine(StoragePath, "GwNoSpacePod", "config.json");
            Config = SpacePodConfig.Load(_configPath);
            RespawnPatches.Install(torch.Managers.GetManager<PatchManager>());
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwNoSpacePod 0.1.0 loaded. Enabled=" + Config.Enabled + ", hide from respawn screen=" + Config.HideFromRespawnScreen +
                     ", redirect to planet pod=" + Config.RedirectToPlanetPod + ". Admin commands: !spacepod status|list|on|off");
        }

        void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state != TorchSessionState.Loaded) return;
            try { foreach (var line in RespawnPatches.DescribeShips()) Log.Info("Respawn ship: " + line); }
            catch (Exception e) { Log.Warn(e, "Could not list respawn ships."); }
        }

        public void SaveConfig() { Config.Save(_configPath); }
    }
}
