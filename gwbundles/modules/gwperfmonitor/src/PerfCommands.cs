// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwPerfMonitor
{
    [Category("perf")]
    [GwBundles.Core.GwLateCommands]
    internal class PerfCommands : CommandModule
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [Command("now", "Sim speed now and over the last 10 and 60 minutes.")]
        [Permission(MyPromoteLevel.Moderator)]
        public void Now()
        {
            var p = PerfPlugin.Instance;
            if (p.Recent.Count == 0) { Context.Respond("No data yet. The first row comes about a minute after start."); return; }
            var last = p.Recent[p.Recent.Count - 1];
            var t = last.Utc;
            var ten = p.Recent.Where(r => (t - r.Utc).TotalMinutes < 10).ToList();
            var hour = p.Recent.Where(r => (t - r.Utc).TotalMinutes < 60).ToList();
            Context.Respond(string.Format(Inv,
                "Sim speed: last minute {0:0.00} (low {1:0.00}). 10 min avg {2:0.00}, low {3:0.00}. 60 min avg {4:0.00}, low {5:0.00}.\n" +
                "{6} players, {7} active grids of {8}, {9} floating objects, {10} hitches over 50 ms last minute, {11} MB RAM.",
                last.SimAvg, last.SimMin, ten.Average(r => r.SimAvg), ten.Min(r => r.SimMin),
                hour.Average(r => r.SimAvg), hour.Min(r => r.SimMin),
                last.Players, last.ActiveGrids, last.Grids, last.Floating, last.Hitches, last.MemMb));
        }

        [Command("grids", "The 10 busiest active grids from the last grid check (rough score).")]
        [Permission(MyPromoteLevel.Moderator)]
        public void Grids()
        {
            var p = PerfPlugin.Instance;
            var top = p.TopGrids(10);
            if (top.Count == 0) { Context.Respond("No grid check yet. Type !perf check to run one now."); return; }
            var sb = new StringBuilder("Busiest active grids (checked " + (int)(DateTime.UtcNow - p.LastCensusUtc).TotalMinutes + " min ago):\n");
            foreach (var g in top)
                sb.AppendFormat(Inv, "{0:0} {1} ({2}) {3} blocks, {4} PB, {5} rotors/pistons, {6} subgrids, {7} projectors\n",
                    g.Score, g.Name, g.Owner, g.Blocks, g.Pb, g.Mech, g.Subgrids, g.Projectors);
            Context.Respond(sb.ToString());
        }

        [Command("complaints", "The last 10 chat complaints the monitor saw, with sim speed at the time.")]
        [Permission(MyPromoteLevel.Moderator)]
        public void Complaints()
        {
            var c = PerfPlugin.Instance.Chat.RecentComplaints;
            Context.Respond(c.Count == 0 ? "No complaints seen since the last restart." : "Recent complaints:\n" + string.Join("\n", c.Skip(Math.Max(0, c.Count - 10))));
        }

        [Command("freezes", "The last 10 freezes over the freeze limit since the last restart.")]
        [Permission(MyPromoteLevel.Moderator)]
        public void Freezes()
        {
            var f = PerfPlugin.Instance.Chat.RecentFreezes;
            Context.Respond(f.Count == 0 ? "No freezes since the last restart." : "Recent freezes:\n" + string.Join("\n", f.Skip(Math.Max(0, f.Count - 10))));
        }

        [Command("check", "Start a grid check now (reads every grid over a few seconds, changes nothing).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Check()
        {
            PerfPlugin.Instance.CensusNow();
            Context.Respond("Grid check started. Type !perf grids in a few seconds.");
        }
    }
}
