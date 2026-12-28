// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using VRageMath;

namespace GwMusic
{
    public class MusicZone
    {
        public string Name = "";
        public double X, Y, Z;
        public double Radius = 500;
        public string Track = "radio"; // a song name/number, or "radio"
    }

    public class MusicConfig
    {
        // Played to each player shortly after they join ("" = off). A song name, or "radio".
        public string JoinTrack = "";
        public int JoinDelaySeconds = 25;

        // Areas with their own music: players hear it when they enter, normal music again when they leave.
        public List<MusicZone> Zones = new List<MusicZone>();

        // Let players use !music play / radio / normal for themselves.
        public bool PlayersMayChoose = true;
    }

    public class MusicPlugin : GwBundles.Core.GwModule
    {
        public static MusicPlugin Instance;
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public MusicConfig Config = new MusicConfig();
        private string _cfgPath;
        private bool _loaded;
        private int _tick;
        private readonly List<KeyValuePair<DateTime, ulong>> _joins = new List<KeyValuePair<DateTime, ulong>>();
        private readonly Dictionary<ulong, string> _inZone = new Dictionary<ulong, string>();

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwMusic.json");
            Load();
            MusicApi.Init();
            var sessions = torch.Managers.GetManager<ITorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSession;
        }

        private void OnSession(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                _loaded = true;
                var mp = session.Managers.GetManager<IMultiplayerManagerBase>();
                if (mp != null) mp.PlayerJoined += p =>
                {
                    if (p != null && !string.IsNullOrWhiteSpace(Config.JoinTrack))
                        lock (_joins) _joins.Add(new KeyValuePair<DateTime, ulong>(DateTime.UtcNow.AddSeconds(Config.JoinDelaySeconds), p.SteamId));
                };
                Log.Info("GwMusic: " + MusicApi.Tracks().Count + " song(s) in the GW Music mod.");
            }
            else if (state == TorchSessionState.Unloading) _loaded = false;
        }

        public void Load()
        {
            try { if (File.Exists(_cfgPath)) Config = JsonConvert.DeserializeObject<MusicConfig>(File.ReadAllText(_cfgPath)) ?? new MusicConfig(); }
            catch (Exception e) { Log.Error(e, "GwMusic: bad GwMusic.json, using defaults"); }
            Save();
        }

        public void Save()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Error(e, "GwMusic: could not save config"); }
        }

        // "radio", "normal" or a song -> played for one player (steam 0 + identity -1 = everyone). Returns what played, or null.
        public string Play(string what, ulong steamId, long identityId)
        {
            what = (what ?? "").Trim();
            if (what.Equals("radio", StringComparison.OrdinalIgnoreCase)) { MusicApi.PlayRadio(identityId); return "GW radio"; }
            if (what.Equals("normal", StringComparison.OrdinalIgnoreCase)) { MusicApi.Normal(steamId); return "normal game music"; }
            var t = MusicApi.Find(what);
            if (t == null) return null;
            MusicApi.PlayTrack(t.Cue, steamId);
            return t.Name;
        }

        public override void Update()
        {
            base.Update();
            if (!_loaded || MySession.Static == null) return;
            if (++_tick % 300 != 0) return; // about every 5 s
            try { Joins(); Zones(); }
            catch (Exception e) { Log.Warn(e, "GwMusic update"); }
        }

        private void Joins()
        {
            List<ulong> due;
            lock (_joins)
            {
                var now = DateTime.UtcNow;
                due = _joins.Where(j => j.Key <= now).Select(j => j.Value).ToList();
                _joins.RemoveAll(j => j.Key <= now);
            }
            foreach (var steam in due.Distinct())
                Play(Config.JoinTrack, steam, MySession.Static.Players.TryGetIdentityId(steam, 0));
        }

        private void Zones()
        {
            if (Config.Zones.Count == 0 && _inZone.Count == 0) return;
            var online = new HashSet<ulong>();
            foreach (var p in GwBundles.Core.GwShared.OnlinePlayers)
            {
                var steam = p.Id.SteamId;
                online.Add(steam);
                var ch = p.Character;
                if (ch == null || ch.IsDead) continue;
                var pos = ch.PositionComp.GetPosition();
                var zone = Config.Zones.FirstOrDefault(z => Vector3D.DistanceSquared(pos, new Vector3D(z.X, z.Y, z.Z)) <= z.Radius * z.Radius);
                string was;
                _inZone.TryGetValue(steam, out was);
                var now = zone == null ? null : zone.Name;
                if (now == was) continue;
                if (zone != null) { Play(zone.Track, steam, p.Identity.IdentityId); _inZone[steam] = now; }
                else { MusicApi.Normal(steam); _inZone.Remove(steam); }
            }
            foreach (var gone in _inZone.Keys.Where(k => !online.Contains(k)).ToList()) _inZone.Remove(gone);
        }
    }
}
