// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.IO;
using NLog;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;

namespace AltitudeGunLock
{
    public class AltitudeGunLockPlugin : GwBundles.Core.GwModule
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static AltitudeGunLockPlugin Instance { get; private set; }
        public GunLockConfig Settings { get; private set; }
        public GunLockService Service { get; private set; }
        public string ConfigPath { get; private set; }

        private volatile bool _sessionLoaded;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;

            ConfigPath = Path.Combine(StoragePath, "AltitudeGunLock.cfg");
            string error;
            Settings = GunLockConfig.LoadOrCreate(ConfigPath, out error);
            if (error != null)
                Log.Error("Altitude Gun Lock: " + ConfigPath + " could not be read (" + error + "). Using default settings until it is fixed.");

            Service = new GunLockService(Path.Combine(StoragePath, "AltitudeGunLock.state.txt"));

            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null)
                sessions.SessionStateChanged += OnSessionStateChanged;
            else
                Log.Warn("Altitude Gun Lock: no session manager found, the plugin will not run.");

            Log.Info("Altitude Gun Lock loaded: limit " + Settings.AltitudeLimitMeters + " m, enabled = " + Settings.Enabled);
        }

        private void OnSessionStateChanged(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                Service.OnSessionLoaded();
                _sessionLoaded = true;
            }
            else if (state == TorchSessionState.Unloading)
            {
                _sessionLoaded = false;
                Service.OnSessionUnloading();
            }
        }

        public override void Update()
        {
            if (_sessionLoaded)
                Service.Update(Settings);
        }

        public void SaveSettings()
        {
            Settings.Save(ConfigPath);
            Service.RequestScan();
        }

        public bool ReloadSettings(out string error)
        {
            GunLockConfig loaded;
            if (!GunLockConfig.TryLoad(ConfigPath, out loaded, out error))
                return false;
            Settings = loaded;
            Service.RequestScan();
            return true;
        }
    }
}
