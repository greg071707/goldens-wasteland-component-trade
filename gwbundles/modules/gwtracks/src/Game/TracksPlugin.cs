// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using GwTracks.Core;
using NLog;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;

namespace GwTracks.Game
{
    public class TracksPlugin : GwBundles.Core.GwModule
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static TracksPlugin Instance;

        public TracksConfig Config = new TracksConfig();
        public TankBook Book = new TankBook();
        public Driver Driver;

        string m_cfgPath, m_bookPath;
        volatile bool m_loaded;
        bool m_dirty;
        int m_tick;
        bool m_cleaned;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            m_cfgPath = Path.Combine(StoragePath, "GwTracks.json");
            m_bookPath = Path.Combine(StoragePath, "GwTracks-tanks.json");
            Config = TracksConfig.LoadOrCreate(m_cfgPath);
            Book = TankBook.Load(m_bookPath);
            Driver = new Driver(this);

            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            else Log.Warn("GwTracks: no session manager found, the plugin will not run.");
            Log.Info("GwTracks loaded. " + Book.Tanks.Count + " tanks known, modes: " + string.Join(", ", Config.Presets.ConvertAll(p => p.Name)));
        }

        void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded) { m_loaded = true; m_cleaned = false; m_tick = 0; }
            else if (state == TorchSessionState.Unloading)
            {
                m_loaded = false;
                try { Driver.ReleaseAll(); } catch (Exception e) { Log.Error(e, "GwTracks: release on unload failed"); }
                SaveBookNow();
            }
        }

        public void ReloadConfig() { Config = TracksConfig.LoadOrCreate(m_cfgPath); }

        /// <summary>Save the tank list soon (batched, so many changes write once).</summary>
        public void MarkDirty() { m_dirty = true; }

        void SaveBookNow()
        {
            try { Book.Save(m_bookPath); m_dirty = false; }
            catch (Exception e) { Log.Error(e, "GwTracks: could not save " + m_bookPath); }
        }

        public override void Update()
        {
            if (!m_loaded || MySession.Static == null || !MySession.Static.Ready) return;
            m_tick++;
            if (!m_cleaned && m_tick > 120)
            {
                m_cleaned = true;
                try { Log.Info("GwTracks: cleared " + Driver.ClearStaleOverrides() + " leftover wheel overrides from the last save."); }
                catch (Exception e) { Log.Error(e, "GwTracks: leftover override cleanup failed"); }
            }
            try
            {
                if (Config.Enabled && m_tick % Config.DriveEveryTicks == 0) Driver.Tick(m_tick);
                else if (!Config.Enabled && m_tick % 60 == 0) Driver.ReleaseAll();
            }
            catch (Exception e) { Log.Error(e, "GwTracks: tick failed"); }
            if (m_dirty && m_tick % 600 == 0) SaveBookNow();
        }

        public override void Dispose()
        {
            try { if (Driver != null) Driver.ReleaseAll(); } catch (Exception) { }
            if (m_dirty) SaveBookNow();
            base.Dispose();
        }
    }
}
