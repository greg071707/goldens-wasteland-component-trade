// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using VRage.ObjectBuilders;

namespace GwFactionIcons
{
    // Paid custom faction icons, with a staff check on every picture.
    //
    // 1. A faction leader types !icon buy: the price is taken from their Space Credits and they get a code.
    // 2. They post the picture in Discord with the code. Staff look at it.
    // 3. Staff type !icon approve <code> (or !icon reject <code>, which refunds).
    // 4. Staff put the picture in the GW Faction Icons mod (named <code>.png) and upload the new mod version.
    //    Nothing can show in game until staff do this, so no unchecked picture ever reaches players.
    // 5. After the next restart the plugin finds the picture in the mod and sets it as the faction's icon.
    // Paid icons are locked to the faction that paid for them.
    public class IconsPlugin : GwBundles.Core.GwModule
    {
        public static IconsPlugin Instance;
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public IconsConfig Config = new IconsConfig();
        public OrderBook Book = new OrderBook();

        private string _cfgPath, _ordersPath;
        private bool _loaded;
        private int _tick;
        private readonly List<KeyValuePair<DateTime, ulong>> _resend = new List<KeyValuePair<DateTime, ulong>>();
        private static readonly Random Rng = new Random();
        private const string CodeChars = "ACDEFHJKMNPQRTUVWXY3479";

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwFactionIcons.json");
            _ordersPath = Path.Combine(StoragePath, "GwFactionIcons-orders.json");
            LoadAll();
            FactionIconApi.Init();
            IconPatches.Apply(torch);

            var sessions = torch.Managers.GetManager<ITorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwFactionIcons loaded. " + Book.Orders.Count + " order(s).");
        }

        private void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                _loaded = true;
                var mp = session.Managers.GetManager<IMultiplayerManagerBase>();
                if (mp != null) mp.PlayerJoined += p =>
                {
                    if (Config.ResendOnJoin && p != null)
                        lock (_resend) _resend.Add(new KeyValuePair<DateTime, ulong>(DateTime.UtcNow.AddSeconds(30), p.SteamId));
                };
                Log.Info("GwFactionIcons: " + FactionIconApi.CountModIcons(Config.IconFolder) + " picture(s) found in the GW Faction Icons mod.");
            }
            else if (state == TorchSessionState.Unloading) _loaded = false;
        }

        public override void Update()
        {
            base.Update();
            if (!_loaded || MySession.Static == null) return;
            if (++_tick % 600 != 0) return; // about every 10 s
            try
            {
                PromoteApproved();
                DoResends();
            }
            catch (Exception e) { Log.Warn(e, "GwFactionIcons update"); }
        }

        // ---------- files ----------

        public void LoadAll()
        {
            try
            {
                if (File.Exists(_cfgPath)) Config = JsonConvert.DeserializeObject<IconsConfig>(File.ReadAllText(_cfgPath)) ?? new IconsConfig();
                if (File.Exists(_ordersPath)) Book = JsonConvert.DeserializeObject<OrderBook>(File.ReadAllText(_ordersPath)) ?? new OrderBook();
            }
            catch (Exception e) { Log.Error(e, "GwFactionIcons: could not read config/orders, using defaults."); }
            SaveConfig();
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Error(e, "GwFactionIcons: could not save config"); }
        }

        public void SaveOrders()
        {
            try { File.WriteAllText(_ordersPath, JsonConvert.SerializeObject(Book, Formatting.Indented)); }
            catch (Exception e) { Log.Error(e, "GwFactionIcons: could not save orders"); }
        }

        // ---------- rules ----------

        public bool MayUse(string code, long factionId)
        {
            if (Config.FreeIcons.Any(f => string.Equals(f, code, StringComparison.OrdinalIgnoreCase))) return true;
            if (factionId == 0) return false;
            return Book.Orders.Any(o => o.FactionId == factionId && string.Equals(o.Code, code, StringComparison.OrdinalIgnoreCase)
                && (o.Status == OrderStatus.Approved || o.Status == OrderStatus.Live));
        }

        public IconOrder Find(string code)
        {
            return Book.Orders.FirstOrDefault(o => string.Equals(o.Code, (code ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsOpen(IconOrder o) { return o.Status == OrderStatus.Paid || o.Status == OrderStatus.Approved; }

        public string NewCode()
        {
            for (int tries = 0; tries < 1000; tries++)
            {
                var sb = new StringBuilder();
                for (int i = 0; i < 4; i++) sb.Append(CodeChars[Rng.Next(CodeChars.Length)]);
                var c = sb.ToString();
                if (Find(c) == null && !Config.FreeIcons.Any(f => string.Equals(f, c, StringComparison.OrdinalIgnoreCase))) return c;
            }
            return "X" + DateTime.UtcNow.Ticks.ToString().Substring(10);
        }

        public string Instructions(string code)
        {
            return (Config.SubmitInstructions ?? "").Replace("{code}", code).Replace("{discord}", Config.DiscordLink ?? "");
        }

        // Approved orders become Live as soon as their picture is in the loaded mod (after the restart that loads it).
        public void PromoteApproved()
        {
            bool changed = false;
            foreach (var o in Book.Orders.Where(x => x.Status == OrderStatus.Approved).ToList())
            {
                SerializableDefinitionId g;
                int i;
                if (!FactionIconApi.TryFindIcon(o.Code, Config.IconFolder, out g, out i)) continue;
                if (MySession.Static.Factions.TryGetFactionById(o.FactionId) == null) continue; // faction gone: staff can !icon move
                if (!FactionIconApi.SetIcon(o.FactionId, g, i, Config.ForceWhiteIconColor)) continue;

                foreach (var old in Book.Orders.Where(x => x.FactionId == o.FactionId && x.Status == OrderStatus.Live && x != o))
                    old.Status = OrderStatus.Replaced;
                o.Status = OrderStatus.Live;
                changed = true;
                Log.Info("GwFactionIcons: icon " + o.Code + " is live for [" + o.FactionTag + "]");
                if (Config.AnnounceLive) FactionIconApi.TellAll("[" + o.FactionTag + "] has a new custom faction icon!");
                FactionIconApi.Tell(o.BuyerId, "Your custom faction icon " + o.Code + " is now live. If you switch away from it, pick it again in the faction screen or type !icon use.");
                Staff("Icon " + o.Code + " for [" + o.FactionTag + "] is now live in game.");
            }
            if (changed) SaveOrders();
        }

        // Re-sends every live icon that a faction is currently showing (all players, or one).
        public int Resend(ulong target)
        {
            int n = 0;
            foreach (var o in Book.Orders.Where(x => x.Status == OrderStatus.Live))
            {
                var cur = FactionIconApi.CurrentIconPath(o.FactionId);
                if (!string.Equals(FactionIconApi.CodeFromPath(cur, Config.IconFolder), o.Code, StringComparison.OrdinalIgnoreCase)) continue;
                SerializableDefinitionId g;
                int i;
                if (!FactionIconApi.TryFindIcon(o.Code, Config.IconFolder, out g, out i)) continue;
                if (FactionIconApi.SetIcon(o.FactionId, g, i, Config.ForceWhiteIconColor, target)) n++;
            }
            return n;
        }

        private void DoResends()
        {
            List<ulong> due;
            lock (_resend)
            {
                var now = DateTime.UtcNow;
                due = _resend.Where(r => r.Key <= now).Select(r => r.Value).ToList();
                _resend.RemoveAll(r => r.Key <= now);
            }
            foreach (var steam in due.Distinct()) Resend(steam);
        }

        // ---------- staff Discord channel ----------

        public void Staff(string text)
        {
            var url = Config.StaffWebhook;
            if (string.IsNullOrWhiteSpace(url)) return;
            Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                    using (var wc = new WebClient())
                    {
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                        wc.Encoding = Encoding.UTF8;
                        wc.UploadString(url, JsonConvert.SerializeObject(new { content = "**Faction icons:** " + text }));
                    }
                }
                catch (Exception e) { Log.Warn("GwFactionIcons: staff webhook failed: " + e.Message); }
            });
        }
    }
}
