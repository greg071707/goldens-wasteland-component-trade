// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using GwSpiders.Core;
using NLog;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Managers.PatchManager;
using Torch.Session;

namespace GwSpiders.Game
{
    public class SpidersPlugin : GwBundles.Core.GwModule
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static SpidersPlugin Instance;

        public SpiderConfig Config = new SpiderConfig();
        public NestStore Nests = new NestStore();
        public SpiderManager Spiders;

        string m_cfgPath, m_nestPath;
        bool m_ready;
        int m_ticks;
        readonly List<KeyValuePair<DateTime, Action>> m_later = new List<KeyValuePair<DateTime, Action>>();

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            m_cfgPath = Path.Combine(StoragePath, "GwSpiders.json");
            m_nestPath = Path.Combine(StoragePath, "GwSpidersNests.json");
            Config = SpiderConfig.LoadOrCreate(m_cfgPath);
            if (Config.JoinFix) JoinFix.Install(torch.Managers.GetManager<PatchManager>());
            else Log.Warn("GwSpiders: join fix switched off in the config.");
            VanillaTakeover.Active = () => Config.TakeOverVanillaSpiders;
            VanillaTakeover.Install(torch.Managers.GetManager<PatchManager>());
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwSpiders loaded. Spawning " + (Config.Enabled ? "on" : "off") + ", max " + Config.MaxSpiders + " spiders, " + Config.MaxNests + " nests.");
        }

        void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                Nests = NestStore.Load(m_nestPath);
                if (NestStore.LastLoadFailed) Log.Error("GwSpiders: " + m_nestPath + " was unreadable; kept as .bad and started with no nests.");
                Spiders = new SpiderManager(this);
                m_ready = false; // finished on the first game-thread tick
            }
            else if (state == TorchSessionState.Unloading)
            {
                if (MySession.Static != null) MySession.Static.OnSavingCheckpoint -= OnWorldSaving;
                SaveNests();
                m_ready = false;
                Spiders = null;
            }
        }

        public void ReloadConfig() { Config = SpiderConfig.LoadOrCreate(m_cfgPath); }

        public void SaveConfig()
        {
            try { Config.Clamp(); File.WriteAllText(m_cfgPath, Newtonsoft.Json.JsonConvert.SerializeObject(Config, Newtonsoft.Json.Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwSpiders: could not save config"); }
        }

        /// <summary>Nests are written when the world saves, so after a crash both roll back to the same point.</summary>
        void SaveNests()
        {
            try { if (m_nestPath != null) Nests.Save(m_nestPath); }
            catch (Exception e) { Log.Error(e, "GwSpiders: could not save nests"); }
        }

        void OnWorldSaving(VRage.Game.MyObjectBuilder_Checkpoint _) { SaveNests(); }

        /// <summary>Runs <paramref name="a"/> on the game thread about <paramref name="seconds"/> from now.</summary>
        public void RunLater(double seconds, Action a) { m_later.Add(new KeyValuePair<DateTime, Action>(DateTime.UtcNow.AddSeconds(seconds), a)); }

        public override void Update()
        {
            if (MySession.Static == null || !MySession.Static.Ready || Spiders == null) return;
            if (!m_ready)
            {
                m_ready = true;
                try
                {
                    MySession.Static.OnSavingCheckpoint += OnWorldSaving;
                    int adopted = Spiders.AdoptExisting();
                    int broken = Config.RepairBrokenWildlife ? Spiders.RepairWildlife() : 0;
                    Log.Info("GwSpiders ready: " + Nests.Nests.Count + " nests, " + adopted + " spiders already in the world" + (broken > 0 ? ", " + broken + " broken wildlife bots fixed or removed" : "") + ".");
                }
                catch (Exception e) { Log.Error(e, "GwSpiders: start-up failed"); }
            }
            if (m_ticks % 3 == 0)
            {
                try { Spiders.SpawnFromQueue(); } // raid waves: one spider every 3 frames (20 a second)
                catch (Exception e) { Log.Error(e, "GwSpiders: raid spawn failed"); }
            }
            if (++m_ticks < 60) return; // about once a second
            m_ticks = 0;
            var now = DateTime.UtcNow;
            for (int i = m_later.Count - 1; i >= 0; i--)
            {
                if (m_later[i].Key > now) continue;
                var a = m_later[i].Value;
                m_later.RemoveAt(i);
                try { a(); } catch (Exception e) { Log.Error(e, "GwSpiders: delayed job failed"); }
            }
            try { Spiders.Tick(); }
            catch (Exception e) { Log.Error(e, "GwSpiders: tick failed"); }
        }
    }
}
