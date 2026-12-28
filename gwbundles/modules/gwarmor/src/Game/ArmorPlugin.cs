// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using GwArmor.Core;
using NLog;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;

namespace GwArmor.Game
{
    public class ArmorPlugin : GwBundles.Core.GwModule
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static ArmorPlugin Instance;

        public ArmorConfig Config = new ArmorConfig();
        public readonly QuoteBook Quotes = new QuoteBook();
        public Converter Converter;
        public Catalog Catalog;

        string m_cfgPath;
        volatile bool m_loaded;

        public string Storage { get { return StoragePath; } }

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            m_cfgPath = Path.Combine(StoragePath, "GwArmor.json");
            Config = ArmorConfig.LoadOrCreate(m_cfgPath);
            Converter = new Converter(this);

            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            else Log.Warn("GwArmor: no session manager found, the plugin will not run.");
            Log.Info("GwArmor loaded. Refund " + Config.RefundPercent + "%, cooldown " + Config.CooldownSeconds + " s, tiers: " + string.Join(", ", Config.AllowedTiers));
        }

        void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded) { Catalog = null; m_loaded = true; }
            else if (state == TorchSessionState.Unloading) { m_loaded = false; Catalog = null; }
        }

        /// <summary>The armor catalog, built from the loaded definitions (mods included) on first use.</summary>
        public Catalog GetCatalog()
        {
            if (Catalog != null) return Catalog;
            Catalog = Defs.BuildCatalog();
            Log.Info("GwArmor: " + Catalog.Count + " convertible armor blocks found.");
            foreach (var w in Catalog.Warnings) Log.Debug("GwArmor catalog: " + w);
            var skin = Skins.Pick(Config.ConcreteSkin, Defs.SkinNames());
            Log.Info("GwArmor: concrete skin setting '" + Config.ConcreteSkin + "' -> " + (skin ?? "(keep each block's skin)"));
            return Catalog;
        }

        public void ReloadConfig() { Config = ArmorConfig.LoadOrCreate(m_cfgPath); }

        public override void Update()
        {
            if (!m_loaded || MySession.Static == null || !MySession.Static.Ready) return;
            try { Converter.Tick(); }
            catch (Exception e) { Log.Error(e, "GwArmor: tick failed"); }
        }
    }
}
