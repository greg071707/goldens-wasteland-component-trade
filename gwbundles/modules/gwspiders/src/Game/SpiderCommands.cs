// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using GwSpiders.Core;
using Sandbox.Game.AI;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwSpiders.Game
{
    [Category("spiders")]
    [GwBundles.Core.GwLateCommands]
    internal class SpiderCommands : CommandModule
    {
        SpidersPlugin P { get { return SpidersPlugin.Instance; } }
        SpiderConfig C { get { return P.Config; } }
        SpiderManager S { get { return P.Spiders; } }

        string Arg(int i) { return Context.Args.Count > i ? Context.Args[i] : null; }

        bool Ready()
        {
            if (S == null) { Context.Respond("The world isn't loaded yet."); return false; }
            return true;
        }

        Vector3D? Here()
        {
            var ch = Context.Player?.Character;
            if (ch == null) { Context.Respond("Use this in game, on foot or in a seat."); return null; }
            return ch.GetPosition();
        }

        [Command("nests", "Spider nests near you (GPS of the closest).")]
        [Permission(MyPromoteLevel.None)]
        public void NestsNear()
        {
            if (!Ready()) return;
            var pos = Here();
            if (!pos.HasValue) return;
            var near = P.Nests.Nests.Where(n => n.Measured).OrderBy(n => Vector3D.Distance(new Vector3D(n.X, n.Y, n.Z), pos.Value)).FirstOrDefault();
            if (near == null) { Context.Respond("No spider nests right now."); return; }
            double d = Vector3D.Distance(new Vector3D(near.X, near.Y, near.Z), pos.Value);
            if (d > C.NestGpsRange * 2) { Context.Respond(P.Nests.Nests.Count + " nest(s) out there; none within " + (C.NestGpsRange * 2).ToString("0") + " m."); return; }
            Context.Respond("Closest nest: " + d.ToString("0") + " m. " + near.Gps(C.NestGpsName));
        }

        [Command("heat", "How loud your base is to the spiders (busy refineries, assemblers, drills draw attacks).")]
        [Permission(MyPromoteLevel.None)]
        public void Heat()
        {
            if (!Ready()) return;
            var pos = Here();
            if (!pos.HasValue) return;
            if (!C.NoiseEnabled) { Context.Respond("Base noise is switched off."); return; }
            Context.Respond(S.HeatReport(pos.Value));
        }

        [Command("evolution", "How far the spiders have evolved this season.")]
        [Permission(MyPromoteLevel.None)]
        public void Evolution()
        {
            if (!Ready()) return;
            if (!C.EvolutionEnabled) { Context.Respond("Spider evolution is switched off."); return; }
            double e = P.Nests.Evolution;
            var kinds = C.SpiderTiers.Where(t => t.MinEvolution <= e).Select(t => t.Type.Replace("SpaceSpider", "").Trim()).Select(t => t.Length == 0 ? "standard" : t.ToLowerInvariant());
            Context.Respond("Spider evolution: " + (e * 100).ToString("0.0") + "%. Health x" + EvolutionRules.HealthFactor(C, e).ToString("0.00") + ", waves x" + (1 + C.EvoWaveBonus * e).ToString("0.00") +
                            ". Kinds out there: " + string.Join(", ", kinds) + ". Killing nests speeds it up too.");
        }

        [Command("setevolution", "Admin: set spider evolution 0..1 (0 for a new season): !spiders setevolution 0")]
        [Permission(MyPromoteLevel.Admin)]
        public void SetEvolution()
        {
            if (!Ready()) return;
            double e;
            if (!double.TryParse(Arg(0) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out e)) { Context.Respond("Give a number from 0 to 1, e.g. !spiders setevolution 0.25"); return; }
            S.SetEvolution(e);
            Context.Respond("Spider evolution set to " + (P.Nests.Evolution * 100).ToString("0.0") + "%.");
        }

        [Command("expand", "Admin: send an expansion party out from a nest now to build a new one.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Expand()
        {
            if (!Ready()) return;
            var err = S.StartExpansion();
            Context.Respond(err == null ? "An expansion party is out building a nest (players near it were told)." : "No expansion: " + err + ".");
        }

                [Command("status", "Spiders, nests and the join fix.")]
        [Permission(MyPromoteLevel.Moderator)]
        public void Status()
        {
            if (!Ready()) return;
            var sb = new StringBuilder();
            sb.AppendLine("Spawning " + (C.Enabled ? "on" : "OFF") + ". Spiders " + S.OrdinaryCount + "/" + C.MaxSpiders + " + " + S.RaidCount + " raid spiders, nests " + P.Nests.Nests.Count + "/" + C.MaxNests + " (" + P.Nests.CleanUp.Count + " waiting for ground clean-up).");
            sb.AppendLine(S.RaidSummary());
            sb.AppendLine("Evolution " + (P.Nests.Evolution * 100).ToString("0.0") + "%, loud areas " + P.Nests.Heat.Count + ", expansion parties out " + S.Expansions + ".");
            try { sb.AppendLine("World bot limit " + MySession.Static.Settings.TotalBotLimit + ", free bot slots " + MyAIComponent.Static.GetAvailableUncontrolledBotsCount() + " (keeps " + C.ReserveBotSlots + " for others)."); } catch (Exception) { }
            sb.AppendLine("Join fix: " + (C.JoinFix ? "checkpoint " + JoinFix.CheckpointHooked + ", bots " + JoinFix.BotsHooked + ", clean-up " + JoinFix.CleanUpHooked : "off in config") +
                          "; joins served " + JoinFix.ClientCopies + ", bots left out of saves " + JoinFix.SkippedBots + ".");
            sb.AppendLine("Planet's own spiders: " + (!C.TakeOverVanillaSpiders ? "allowed (TakeOverVanillaSpiders off)" : VanillaTakeover.Installed ? "blocked (" + VanillaTakeover.Blocked + " refused)" : "NOT blocked: hook failed, turn Enable spiders off in the world settings") + ".");
            sb.AppendLine("Since start: spawned " + S.SpawnedTotal + ", removed " + S.RemovedTotal + ", wildlife repaired " + S.RepairedTotal + ", nests destroyed " + S.NestsDestroyed + ".");
            sb.Append("Parts switched off: " + S.FailedParts);
            Context.Respond(sb.ToString());
        }

        [Command("nest here", "Admin: raise a spider nest about 12 m in front of you.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Nest()
        {
            if (!Ready()) return;
            var ch = Context.Player?.Character;
            if (ch == null) { Context.Respond("Use this in game."); return; }
            var m = ch.WorldMatrix;
            var spot = m.Translation + m.Forward * (12 + C.NestRadius);
            string err;
            var rec = S.PlaceNest(spot, Context.Player.DisplayName, out err);
            Context.Respond(rec == null ? "No nest: " + err : "Nest #" + rec.Id + " raised. " + rec.Gps(C.NestGpsName));
        }

        [Command("nest auto", "Admin: put a nest out in the wild now, like the automatic ones.")]
        [Permission(MyPromoteLevel.Admin)]
        public void NestAuto()
        {
            if (!Ready()) return;
            var rec = S.AutoNest();
            Context.Respond(rec == null ? "No spot found (nest limit " + C.MaxNests + ", players on a planet, away from grids and other nests)." : "Nest #" + rec.Id + " raised. " + rec.Gps(C.NestGpsName));
        }

        [Command("nest list", "Admin: every nest with its GPS.")]
        [Permission(MyPromoteLevel.Admin)]
        public void NestList()
        {
            if (!Ready()) return;
            if (P.Nests.Nests.Count == 0) { Context.Respond("No nests."); return; }
            var sb = new StringBuilder();
            foreach (var n in P.Nests.Nests)
                sb.AppendLine("#" + n.Id + " " + (n.Measured ? "" : "(being raised) ") + n.CreatedUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC by " + n.CreatedBy + ", spiders " + S.CountForNest(n.Id) + ", next raid in " + RaidRules.Countdown(S.NextRaid(n) - DateTime.UtcNow) + "  " + n.Gps(C.NestGpsName));
            Context.Respond(sb.ToString().TrimEnd());
        }

        [Command("nest remove", "Admin: remove a nest by number (its rock is cleaned up): !spiders nest remove <#>.")]
        [Permission(MyPromoteLevel.Admin)]
        public void NestRemove()
        {
            if (!Ready()) return;
            int id;
            if (!int.TryParse((Arg(0) ?? "").TrimStart('#'), out id)) { Context.Respond("Which nest? !spiders nest list shows the numbers."); return; }
            Context.Respond(S.RemoveNest(id) ? "Nest #" + id + " removed; no more spiders or raids from it, and its rock goes back to normal ground once nobody is near." : "No nest #" + id + ".");
        }

        [Command("raid start", "Admin: launch a raid now from a nest: !spiders raid start [nest #] (default: the nest closest to you).")]
        [Permission(MyPromoteLevel.Admin)]
        public void RaidStart()
        {
            if (!Ready()) return;
            NestRecord n = null;
            int id;
            if (Arg(0) != null && int.TryParse(Arg(0).TrimStart('#'), out id)) n = P.Nests.Find(id);
            else
            {
                var pos = Here();
                if (!pos.HasValue) return;
                n = P.Nests.Nests.Where(x => x.Measured).OrderBy(x => Vector3D.Distance(new Vector3D(x.X, x.Y, x.Z), pos.Value)).FirstOrDefault();
            }
            if (n == null) { Context.Respond("No such nest. !spiders raid here launches one round you without a nest."); return; }
            int raid = S.StartRaid(n.Id, new Vector3D(n.X, n.Y, n.Z), Context.Player?.DisplayName ?? "console");
            Context.Respond("Raid " + raid + " launched from nest #" + n.Id + " at players within " + C.RaidTargetRange.ToString("0") + " m of it, for " + C.RaidMinutes + " min. Its next raid is in " + C.RaidEveryHours + " h.");
        }

        [Command("raid here", "Admin: launch a raid round you (no nest needed); everyone within RaidTargetRange of you is raided.")]
        [Permission(MyPromoteLevel.Admin)]
        public void RaidHere()
        {
            if (!Ready()) return;
            var pos = Here();
            if (!pos.HasValue) return;
            int raid = S.StartRaid(0, pos.Value, Context.Player.DisplayName);
            Context.Respond("Raid " + raid + " launched round you for " + C.RaidMinutes + " min (players within " + C.RaidTargetRange.ToString("0") + " m).");
        }

        [Command("raid stop", "Admin: end every raid now and remove all raid spiders.")]
        [Permission(MyPromoteLevel.Admin)]
        public void RaidStop()
        {
            if (!Ready()) return;
            Context.Respond("Raids stopped, " + S.StopRaids() + " raid spiders removed.");
        }

        [Command("raid status", "Admin: running raids and when each nest raids next.")]
        [Permission(MyPromoteLevel.Admin)]
        public void RaidStatus()
        {
            if (!Ready()) return;
            var sb = new StringBuilder(S.RaidSummary());
            var now = DateTime.UtcNow;
            foreach (var n in P.Nests.Nests.Where(x => x.Measured))
                sb.Append("\nNest #" + n.Id + ": next raid in " + RaidRules.Countdown(S.NextRaid(n) - now) + " (raids so far " + n.Raids + ")");
            if (!C.RaidsEnabled) sb.Append("\nAutomatic raids are OFF (RaidsEnabled).");
            Context.Respond(sb.ToString());
        }

        [Command("spawn", "Admin: spawn spiders near you: !spiders spawn [count].")]
        [Permission(MyPromoteLevel.Admin)]
        public void Spawn()
        {
            if (!Ready()) return;
            var pos = Here();
            if (!pos.HasValue) return;
            int n;
            if (!int.TryParse(Arg(0) ?? "1", out n)) n = 1;
            n = Math.Max(1, Math.Min(n, 10));
            var ch = Context.Player.Character;
            int got = S.SpawnGroup(pos.Value + ch.WorldMatrix.Forward * 25, n, 0, 0.5, 6);
            Context.Respond(got + " of " + n + " spawned" + (got < n ? " (spider limit " + C.MaxSpiders + ", free bot slots, or no ground there)." : "."));
        }

        [Command("clear", "Admin: remove every spider.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Clear()
        {
            if (!Ready()) return;
            Context.Respond(S.RemoveAll() + " spiders removed.");
        }

        [Command("fix", "Admin: repair or remove wildlife bots without a behavior tree now (what breaks joins).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Fix()
        {
            if (!Ready()) return;
            int n = S.RepairWildlife();
            Context.Respond(n == 0 ? "No broken wildlife bots." : n + " broken wildlife bot(s) repaired or removed; see the Torch log.");
        }

        [Command("on", "Admin: switch spider spawning on.")]
        [Permission(MyPromoteLevel.Admin)]
        public void On() { C.Enabled = true; P.SaveConfig(); Context.Respond("Spider spawning on."); }

        [Command("off", "Admin: switch spider spawning off (existing spiders stay until they despawn).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off() { C.Enabled = false; P.SaveConfig(); Context.Respond("Spider spawning off. !spiders clear removes the ones out there."); }

        [Command("here", "Admin: your distance from the planet's centre (for NoSpawnBelowPlanetRadius).")]
        [Permission(MyPromoteLevel.Admin)]
        public void HereCmd()
        {
            var pos = Here();
            if (!pos.HasValue) return;
            var planet = MyGamePruningStructure.GetClosestPlanet(pos.Value);
            if (planet == null) { Context.Respond("No planet near you."); return; }
            var p = pos.Value;
            var surface = planet.GetClosestSurfacePointGlobal(ref p);
            var centre = planet.PositionComp.GetPosition();
            Context.Respond("You: " + Vector3D.Distance(pos.Value, centre).ToString("0") + " m from the centre of " + planet.Generator.FolderName + "; ground under you: " + Vector3D.Distance(surface, centre).ToString("0") + " m.");
        }

        [Command("reload", "Admin: reload GwSpiders.json.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload() { P.ReloadConfig(); Context.Respond("GwSpiders config reloaded (join fix changes need a restart)."); }

        [Command("help", "Spider commands.")]
        [Permission(MyPromoteLevel.None)]
        public void Help()
        {
            Context.Respond("!spiders nests - closest spider nest (GPS)\n!spiders heat - how loud your base is\n!spiders evolution - how tough the spiders are now\n" +
                            "Admin: !spiders status | nest here | nest auto | nest list | nest remove <#> | raid start [#] | raid here | raid stop | raid status | expand | setevolution <0-1> | spawn [n] | clear | fix | on | off | here | reload");
        }
    }
}
