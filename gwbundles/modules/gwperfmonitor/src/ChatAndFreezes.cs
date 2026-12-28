// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using VRage.Game.Entity;
using VRageMath;

namespace GwPerfMonitor
{
    // Reads public chat for complaints (lag, rubber-banding, crashes...) and records freezes over FreezeMs.
    // Read-only: it never answers in chat, never blocks a message and never changes the world.
    public class ChatAndFreezes
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public class ChatLine { public DateTime Utc; public string Author; public ulong SteamId; public string Channel; public string Text; }

        private readonly PerfPlugin _p;
        private readonly ConcurrentQueue<ChatLine> _incoming = new ConcurrentQueue<ChatLine>();
        private readonly List<ChatLine> _recent = new List<ChatLine>();   // last 2 minutes, any public line
        public readonly List<string> RecentComplaints = new List<string>(); // for !perf complaints
        public readonly List<string> RecentFreezes = new List<string>();    // for !perf freezes
        private Regex _complaint;
        private int _added, _removed, _gen2;
        private DateTime _lastFreeze = DateTime.MinValue;

        private const string ComplaintHeader = "utc,author,channel,matched,message,sim_last_min,sim_low_5min,players,secs_since_freeze,author_x,author_y,author_z,grids_near_author";
        private const string FreezeHeader = "utc,freeze_ms,players,gen2_gc_in_tick,mem_change_mb,entities_added_60s,entities_removed_60s,grids,floating_objects,chat_last_60s";

        public ChatAndFreezes(PerfPlugin p) { _p = p; BuildRegex(); }

        public void BuildRegex()
        {
            var words = (_p.Config.ComplaintWords ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(w => w.Trim()).Where(w => w.Length > 0).Select(Regex.Escape);
            _complaint = new Regex(@"\b(" + string.Join("|", words) + @")", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }

        public void Attach(ITorchBase torch)
        {
            MyEntities.OnEntityAdd += e => _added++;
            MyEntities.OnEntityRemove += e => _removed++;
            var sessions = torch.Managers.GetManager<ITorchSessionManager>();
            if (sessions == null) { Log.Warn("GwPerfMonitor: no session manager, chat reading off."); return; }
            sessions.SessionStateChanged += (session, state) =>
            {
                if (state != TorchSessionState.Loaded) return;
                var chat = session.Managers.GetManager<IChatManagerServer>();
                if (chat == null) { Log.Warn("GwPerfMonitor: no chat manager, chat reading off."); return; }
                chat.MessageProcessing += OnChat;
                Log.Info("GwPerfMonitor: reading public chat for complaints.");
            };
        }

        // Network thread: only queue, never block or consume the message.
        private void OnChat(TorchChatMessage msg, ref bool consumed)
        {
            try
            {
                var channel = msg.Channel.ToString();
                if (channel == "Private") return;
                if (channel == "Faction" && !_p.Config.ReadFactionChat) return;
                if (string.IsNullOrWhiteSpace(msg.Message)) return;
                _incoming.Enqueue(new ChatLine { Utc = DateTime.UtcNow, Author = msg.Author ?? "", SteamId = msg.AuthorSteamId ?? 0, Channel = channel, Text = msg.Message });
            }
            catch { }
        }

        // Game thread, every tick, after the tick time is known.
        public void Tick(double tickMs, long memBefore)
        {
            int gen2 = GC.CollectionCount(2);
            int gcInTick = gen2 - _gen2;
            _gen2 = gen2;

            ChatLine line;
            while (_incoming.TryDequeue(out line))
            {
                _recent.Add(line);
                if (!line.Text.StartsWith("!")) CheckComplaint(line);
            }
            var now = DateTime.UtcNow;
            _recent.RemoveAll(l => (now - l.Utc).TotalSeconds > 120);

            if (tickMs >= Math.Max(250, _p.Config.FreezeMs)) RecordFreeze(now, tickMs, gcInTick, memBefore);
        }

        public void MinuteReset() { _added = 0; _removed = 0; }

        private void CheckComplaint(ChatLine l)
        {
            var m = _complaint.Matches(l.Text);
            if (m.Count == 0) return;
            var matched = string.Join(" ", m.Cast<Match>().Select(x => x.Value.ToLowerInvariant()).Distinct());

            double simLast = -1, simLow = -1;
            if (_p.Recent.Count > 0)
            {
                simLast = _p.Recent[_p.Recent.Count - 1].SimAvg;
                var t = _p.Recent[_p.Recent.Count - 1].Utc;
                simLow = _p.Recent.Where(r => (t - r.Utc).TotalMinutes < 5).Min(r => r.SimMin);
            }
            Vector3D? pos = null;
            var player = GwBundles.Core.GwShared.OnlinePlayers
                .FirstOrDefault(p => p.Id.SerialId == 0 && (p.Id.SteamId == l.SteamId || p.DisplayName == l.Author));
            if (player != null && player.Character != null && !player.Character.Closed) pos = player.Character.PositionComp.GetPosition();

            string near = "";
            if (pos.HasValue)
            {
                var sphere = new BoundingSphereD(pos.Value, Math.Max(50, _p.Config.ComplaintRadiusM));
                var grids = MyEntities.GetTopMostEntitiesInSphere(ref sphere).OfType<MyCubeGrid>()
                    .Where(g => !g.IsPreview && !g.Closed).OrderByDescending(g => g.BlocksCount).Take(5)
                    .Select(g => g.DisplayName + " (" + g.BlocksCount + " blocks, " + Owner(g) + ")").ToList();
                near = string.Join("; ", grids);
            }
            double since = _lastFreeze == DateTime.MinValue ? -1 : (l.Utc - _lastFreeze).TotalSeconds;
            var p3 = pos ?? Vector3D.Zero;
            var row = string.Join(",", new[]
            {
                l.Utc.ToString("yyyy-MM-ddTHH:mm:ssZ", Inv), PerfPlugin.Csv(l.Author), l.Channel, PerfPlugin.Csv(matched), PerfPlugin.Csv(l.Text),
                simLast.ToString("0.00", Inv), simLow.ToString("0.00", Inv), _p.RealPlayers().ToString(Inv),
                since.ToString("0", Inv), pos.HasValue ? p3.X.ToString("0", Inv) : "", pos.HasValue ? p3.Y.ToString("0", Inv) : "",
                pos.HasValue ? p3.Z.ToString("0", Inv) : "", PerfPlugin.Csv(near)
            });
            _p.WriteLine("complaints-", ComplaintHeader, row, l.Utc);
            var shortText = string.Format(Inv, "{0:HH:mm} {1}: \"{2}\" (sim {3:0.00}, low {4:0.00})", l.Utc, l.Author,
                l.Text.Length > 80 ? l.Text.Substring(0, 80) + "..." : l.Text, simLast, simLow);
            RecentComplaints.Add(shortText);
            if (RecentComplaints.Count > 20) RecentComplaints.RemoveAt(0);
            Log.Info("GwPerfMonitor complaint: " + shortText);
        }

        private void RecordFreeze(DateTime now, double ms, int gcInTick, long memBefore)
        {
            _lastFreeze = now;
            long memAfter = GC.GetTotalMemory(false);
            int grids = 0, floating = 0;
            foreach (var e in GwBundles.Core.GwShared.Entities)
            {
                if (e is MyCubeGrid) grids++;
                else if (e is MyFloatingObject) floating++;
            }
            var chat = string.Join(" | ", _recent.Where(l => (now - l.Utc).TotalSeconds <= 60).Select(l => l.Author + ": " + l.Text));
            var row = string.Join(",", new[]
            {
                now.ToString("yyyy-MM-ddTHH:mm:ssZ", Inv), ms.ToString("0", Inv), _p.RealPlayers().ToString(Inv), gcInTick.ToString(Inv),
                ((memAfter - memBefore) / (1024.0 * 1024.0)).ToString("0", Inv), _added.ToString(Inv), _removed.ToString(Inv),
                grids.ToString(Inv), floating.ToString(Inv), PerfPlugin.Csv(chat)
            });
            _p.WriteLine("freezes-", FreezeHeader, row, now);
            var shortText = string.Format(Inv, "{0:HH:mm:ss} {1:0} ms, gen2 GC {2}, +{3}/-{4} entities in the minute", now, ms, gcInTick, _added, _removed);
            RecentFreezes.Add(shortText);
            if (RecentFreezes.Count > 20) RecentFreezes.RemoveAt(0);
            Log.Warn("GwPerfMonitor freeze: " + shortText);
        }

        private static string Owner(MyCubeGrid g)
        {
            var id = g.BigOwners.Count > 0 ? g.BigOwners[0] : 0;
            if (id == 0) return "nobody";
            var ident = MySession.Static.Players.TryGetIdentity(id);
            return ident != null ? ident.DisplayName : id.ToString(Inv);
        }
    }
}
