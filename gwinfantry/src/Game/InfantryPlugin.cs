using System;
using System.IO;
using GwInfantry.Core;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;
using VRage.Game.ModAPI;
using VRage.Game.Entity;
using VRage.ModAPI;

namespace GwInfantry.Game
{
    public class InfantryPlugin : TorchPluginBase
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static InfantryPlugin Instance;

        public InfantryConfig Config = new InfantryConfig();
        public NpcRegistry Registry = new NpcRegistry();
        public Controller Controller;
        public GearService Gear;
        public SeatService Seats;
        public WeldService Weld;
        public FoxholeService Foxhole;

        string m_cfgPath, m_statePath;
        bool m_ready;
        int m_ticks;
        DateTime m_lastTick = DateTime.UtcNow;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            m_cfgPath = Path.Combine(StoragePath, "GwInfantry.json");
            m_statePath = Path.Combine(StoragePath, "GwInfantryState.json");
            Config = InfantryConfig.LoadOrCreate(m_cfgPath);
            Controller = new Controller(this);
            Gear = new GearService(this);
            Seats = new SeatService(this);
            Weld = new WeldService(this);
            Foxhole = new FoxholeService(this);

            Skins.OwnerSkinSeen = (owner, proof) => Controller.OnOwnerSkin(owner, proof);
            Skins.OwnerToCopy = soldier => Controller.OwnerToCopySkinsFrom(soldier);
            Skins.SavedProof = soldier => Controller.SavedProofOf(soldier);
            Skins.Install(torch.Managers.GetManager<Torch.Managers.PatchManager.PatchManager>());
            Combat.Install(torch.Managers.GetManager<Torch.Managers.PatchManager.PatchManager>());
            SeatLock.KeepSeated = pilot => { var r = Registry.FindByCharacter(pilot.EntityId); return r != null && r.State == NpcState.Active && r.Order.Kind == OrderKind.Board; };
            SeatLock.Install(torch.Managers.GetManager<Torch.Managers.PatchManager.PatchManager>());

            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwInfantry loaded. Hire price " + Config.HirePrice + ", upkeep/day " + Config.UpkeepPerDay + ", limits " + Config.MaxPerPlayer + "/" + Config.MaxPerServer);
        }

        void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                Registry = NpcRegistry.Load(m_statePath);
                if (NpcRegistry.LastLoadFailed) Log.Error("GwInfantry: " + m_statePath + " was unreadable; kept as .bad and started empty.");
                m_ready = false; // finished on the first game-thread tick
            }
            else if (state == TorchSessionState.Unloading)
            {
                if (MySession.Static != null) MySession.Static.OnSavingCheckpoint -= OnWorldSaving;
                m_ready = false;
            }
        }

        public void ReloadConfig() { Config = InfantryConfig.LoadOrCreate(m_cfgPath); }

        public void SaveConfig()
        {
            try { File.WriteAllText(m_cfgPath, Newtonsoft.Json.JsonConvert.SerializeObject(Config, Newtonsoft.Json.Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwInfantry: could not save config"); }
        }

        /// <summary>
        /// Soldier state is written only when the world is saved (and on shutdown), so it never gets ahead of the
        /// world: after a crash both roll back to the same point, with no free or duplicated soldiers or gear.
        /// Calls from events are kept for readability; they do nothing.
        /// </summary>
        public void Save() { }

        void SaveNow()
        {
            try { if (m_statePath != null) Registry.Save(m_statePath); }
            catch (Exception e) { Log.Error(e, "GwInfantry: could not save state"); }
        }

        void OnWorldSaving(VRage.Game.MyObjectBuilder_Checkpoint _) { SaveNow(); }

        public override void Update()
        {
            if (!Config.Enabled || MySession.Static == null || !MySession.Static.Ready) return;
            if (!m_ready)
            {
                try
                {
                    Internals.InstallTree();
                    if (Config.WorldBotLimit > 0 && Internals.SetWorldBotLimit(Config.WorldBotLimit))
                        Log.Info("GwInfantry: world bot limit set to " + Config.WorldBotLimit);
                    if (Config.PurgeAllOnStart)
                    {
                        int gone = Controller.PurgeAll();
                        Config.PurgeAllOnStart = false;
                        SaveConfig();
                        Log.Warn("GwInfantry: purge done, deleted " + gone + " soldier records and their bodies (one-time clean slate).");
                    }
                    Controller.ReattachAll();
                    MyAPIGateway.Session.DamageSystem.RegisterBeforeDamageHandler(0, OnDamage);
                    MySession.Static.OnSavingCheckpoint += OnWorldSaving;
                    Log.Info("GwInfantry ready: " + Registry.All.Count + " soldiers on record.");
                }
                catch (Exception e) { Log.Error(e, "GwInfantry: start-up failed"); }
                m_ready = true;
                m_lastTick = DateTime.UtcNow;
            }
            if (++m_ticks < 60) return;
            m_ticks = 0;
            var now = DateTime.UtcNow;
            double secs = Math.Min(5, (now - m_lastTick).TotalSeconds);
            m_lastTick = now;
            try { Controller.Tick(secs); }
            catch (Exception e) { Log.Error(e, "GwInfantry: tick failed"); }
        }

        void OnDamage(object target, ref VRage.Game.ModAPI.MyDamageInformation info)
        {
            try
            {
                var victim = target as IMyCharacter;
                if (victim == null) return;
                long victimId = (victim as MyCharacter)?.GetPlayerIdentityId() ?? 0;
                if (victimId == 0 || !Controller.OwnsAnySoldier(victimId)) return;
                Controller.OnOwnerShot(victimId, AttackerIdentity(info.AttackerId));
            }
            catch (Exception) { /* never break damage */ }
        }

        static long AttackerIdentity(long attackerEntityId)
        {
            MyEntity e;
            if (attackerEntityId == 0 || !MyEntities.TryGetEntityById(attackerEntityId, out e)) return 0;
            var ch = e as MyCharacter;
            if (ch != null) return ch.GetPlayerIdentityId();
            // Hand guns implement IMyHandheldGunObject<T>; read its OwnerIdentityId without naming T.
            var prop = e.GetType().GetProperty("OwnerIdentityId");
            if (prop != null && prop.PropertyType == typeof(long)) return (long)prop.GetValue(e);
            var block = e as MyCubeBlock;
            if (block != null) return block.OwnerId;
            var grid = e as MyCubeGrid;
            if (grid != null && grid.BigOwners.Count > 0) return grid.BigOwners[0];
            return 0;
        }

        public override void Dispose()
        {
            base.Dispose();
        }
    }
}
