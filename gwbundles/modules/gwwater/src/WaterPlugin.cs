// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.IO;
using GoldensWasteland.Water;
using Newtonsoft.Json;
using NLog;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;

namespace GwWater
{
    // A simple ocean for planets, plus submarines. Server-side only: grids, players and dropped items that dip
    // below sea level get pushed up (they float) and slowed down by water drag. Grids with Ballast Tank blocks
    // (GW Ballast Tank mod, a data-only Space Ball block) dive, hold depth and surface with the block's slider.
    // The server is in charge of physics, so this works for Xbox players with no client mod.
    // The water itself is WaterEngine (shared with the PC planet's mod script); ServerWater runs it.
    public class WaterPlugin : GwBundles.Core.GwModule
    {
        public static WaterPlugin Instance;
        public readonly ServerWater Water = new ServerWater();

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            Water.Info = s => Log.Info(s);
            Water.Warn = s => Log.Warn(s);
            Water.Serialize = s => JsonConvert.SerializeObject(s, Formatting.Indented);
            Water.Deserialize = text => JsonConvert.DeserializeObject<WaterSettings>(text,
                new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            Water.ConfigPath = Path.Combine(StoragePath, "GwWater.json");
            Water.LoadConfig();
            var sessions = torch.Managers.GetManager<ITorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            else Log.Warn("GwWater: no session manager, the water will not start.");
            Log.Info("GwWater " + WaterEngine.Version + " loaded.");
        }

        private void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded) Water.SessionLoaded();
            else if (state == TorchSessionState.Unloading) Water.SessionUnloading();
        }

        // Game thread, every tick (60 per second).
        public override void Update()
        {
            Water.Update();
        }

        public override void Dispose()
        {
            Water.SessionUnloading();
            base.Dispose();
        }
    }
}
