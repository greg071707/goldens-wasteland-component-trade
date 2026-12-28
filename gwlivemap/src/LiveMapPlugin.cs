// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using VRageMath;

namespace GwLiveMap
{
    public class LiveMapConfig
    {
        // Off until PushUrl and PushKey are filled in.
        public string PushUrl = "";
        public string PushKey = "";

        // optin: only players who typed !map show. all: every online player. none: planet only, no players.
        public string Mode = "optin";

        // Positions sent this many seconds late (0 = live).
        public int DelaySeconds = 0;

        // How often a snapshot is sent.
        public int SendSeconds = 5;

        // Send faction tags with names.
        public bool ShowFactionTags = true;

        // Players with this promote level or higher are never shown (0 = off, 4 = admins, 5 = owner).
        public int HideStaffLevel = 0;

        // Link shown by !map.
        public string MapUrl = "https://greg071707.github.io/goldens-wasteland-hub/map/";
    }

    public class Snapshot
    {
        public DateTime Taken;
        public string Json;
    }

    public class LiveMapPlugin : TorchPluginBase
    {
        public static LiveMapPlugin Instance;
        public LiveMapConfig Config = new LiveMapConfig();

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private readonly HashSet<ulong> _optIn = new HashSet<ulong>();
        private readonly Queue<Snapshot> _queue = new Queue<Snapshot>();
        private string _cfgPath, _optPath;
        private DateTime _next = DateTime.MinValue;
        private int _sending;
        private int _failures;
        public string LastResult = "nothing sent yet";

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            var dir = Path.Combine(StoragePath, "GwLiveMap");
            Directory.CreateDirectory(dir);
            _cfgPath = Path.Combine(dir, "GwLiveMap.json");
            _optPath = Path.Combine(dir, "optin.json");
            LoadConfig();
            try
            {
                if (File.Exists(_optPath))
                    foreach (var id in JsonConvert.DeserializeObject<List<ulong>>(File.ReadAllText(_optPath)) ?? new List<ulong>())
                        _optIn.Add(id);
            }
            catch (Exception e) { Log.Warn(e, "GwLiveMap could not read optin.json."); }
            _next = DateTime.UtcNow.AddSeconds(60);
            Log.Info("GwLiveMap loaded. Mode=" + Config.Mode + ", feed " + (string.IsNullOrWhiteSpace(Config.PushUrl) ? "OFF (no PushUrl)" : "on") + ".");
        }

        public void LoadConfig()
        {
            if (File.Exists(_cfgPath))
            {
                try { Config = JsonConvert.DeserializeObject<LiveMapConfig>(File.ReadAllText(_cfgPath)) ?? new LiveMapConfig(); }
                catch (Exception e) { Log.Warn(e, "GwLiveMap config unreadable, using defaults."); Config = new LiveMapConfig(); }
            }
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwLiveMap could not save its config."); }
        }

        public bool IsOptedIn(ulong steamId) { lock (_optIn) return _optIn.Contains(steamId); }

        public void SetOptIn(ulong steamId, bool on)
        {
            lock (_optIn)
            {
                if (on) _optIn.Add(steamId); else _optIn.Remove(steamId);
                try { File.WriteAllText(_optPath, JsonConvert.SerializeObject(_optIn.ToList())); }
                catch (Exception e) { Log.Warn(e, "GwLiveMap could not save optin.json."); }
            }
        }

        // Game thread, every tick. Reading positions takes well under a millisecond every few seconds.
        public override void Update()
        {
            var now = DateTime.UtcNow;
            if (now < _next) return;
            _next = now.AddSeconds(Math.Max(2, Config.SendSeconds));
            if (string.IsNullOrWhiteSpace(Config.PushUrl) || string.IsNullOrWhiteSpace(Config.PushKey)) return;
            if (MySession.Static == null || !MySession.Static.Ready) return;
            try
            {
                _queue.Enqueue(new Snapshot { Taken = now, Json = JsonConvert.SerializeObject(Collect()) });
                // Keep only what the delay needs.
                Snapshot due = null;
                while (_queue.Count > 0 && (now - _queue.Peek().Taken).TotalSeconds >= Math.Max(0, Config.DelaySeconds))
                    due = _queue.Dequeue();
                while (_queue.Count > 2000) _queue.Dequeue();
                if (due != null) Send(due.Json);
            }
            catch (Exception e) { Log.Error(e, "GwLiveMap snapshot failed."); }
        }

        private List<MyPlanet> _planets = new List<MyPlanet>();
        private DateTime _planetsAt = DateTime.MinValue;
        private List<MyPlanet> Planets()
        {
            if (DateTime.UtcNow > _planetsAt)
            {
                _planets = MyEntities.GetEntities().OfType<MyPlanet>().ToList();
                _planetsAt = DateTime.UtcNow.AddMinutes(2);
            }
            return _planets;
        }

        private object Collect()
        {
            var mode = (Config.Mode ?? "optin").Trim().ToLowerInvariant();
            if (mode != "all" && mode != "none") mode = "optin";

            var planets = new List<object>();
            foreach (var p in Planets())
            {
                if (p == null || p.Closed) continue;
                var c = p.PositionComp.GetPosition();
                planets.Add(new
                {
                    name = p.StorageName ?? "",
                    gen = p.Generator != null ? p.Generator.Id.SubtypeName : "",
                    x = c.X, y = c.Y, z = c.Z,
                    rMin = p.MinimumRadius, rMax = p.MaximumRadius, rAvg = p.AverageRadius
                });
            }

            var players = new List<object>();
            int online = 0;
            foreach (var pl in MySession.Static.Players.GetOnlinePlayers())
            {
                if (pl == null || pl.Identity == null) continue;
                if (pl.Id.SerialId != 0 || pl.Id.SteamId == 0) continue;
                if (MySession.Static.Players.IdentityIsNpc(pl.Identity.IdentityId)) continue;
                online++;
                if (mode == "none") continue;
                if (mode == "optin" && !IsOptedIn(pl.Id.SteamId)) continue;
                if (Config.HideStaffLevel > 0 && (int)MySession.Static.GetUserPromoteLevel(pl.Id.SteamId) >= Config.HideStaffLevel) continue;
                var ch = pl.Character;
                if (ch == null || ch.IsDead || ch.Closed) continue;
                Vector3D pos = ch.PositionComp.GetPosition();
                string tag = "";
                if (Config.ShowFactionTags)
                {
                    var f = MySession.Static.Factions.GetPlayerFaction(pl.Identity.IdentityId);
                    if (f != null) tag = f.Tag ?? "";
                }
                players.Add(new
                {
                    // Short stable id so the page can follow a marker; not the Steam/Xbox id.
                    id = (pl.Identity.IdentityId % 100000000).ToString("x"),
                    name = pl.DisplayName ?? "",
                    tag,
                    x = pos.X, y = pos.Y, z = pos.Z,
                    ride = ch.Parent != null
                });
            }

            return new
            {
                mode,
                delay = Math.Max(0, Config.DelaySeconds),
                server = new { online, sim = Math.Round(Sync.ServerSimulationRatio, 2) },
                planets,
                players
            };
        }

        private void Send(string json)
        {
            if (Interlocked.Exchange(ref _sending, 1) == 1) return; // previous send still going
            var url = Config.PushUrl.TrimEnd('/') + "/push";
            var key = Config.PushKey;
            Task.Run(async () =>
            {
                try
                {
                    var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
                    req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
                    var res = await Http.SendAsync(req);
                    LastResult = DateTime.UtcNow.ToString("HH:mm:ss") + " UTC: " + (int)res.StatusCode;
                    if (res.IsSuccessStatusCode) _failures = 0;
                    else if (++_failures % 60 == 1) Log.Warn("GwLiveMap feed answered " + (int)res.StatusCode + ".");
                }
                catch (Exception e)
                {
                    LastResult = DateTime.UtcNow.ToString("HH:mm:ss") + " UTC: " + e.GetType().Name;
                    if (++_failures % 60 == 1) Log.Warn("GwLiveMap feed unreachable: " + e.Message);
                }
                finally { Interlocked.Exchange(ref _sending, 0); }
            });
        }
    }
}
