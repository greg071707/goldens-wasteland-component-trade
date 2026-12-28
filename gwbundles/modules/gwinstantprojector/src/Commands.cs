// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Linq;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwInstantProjector
{
    [GwBundles.Core.GwLateCommands]
    internal class Commands : CommandModule
    {
        private PrinterPlugin P { get { return PrinterPlugin.Instance; } }

        private long Me { get { return Context.Player?.IdentityId ?? 0; } }

        // Nearest projector the player may use (within range), optionally by name.
        private MyProjectorBase Find(string name, bool mustBeRunning)
        {
            var character = Context.Player?.Character;
            if (character == null) return null;
            var pos = character.GetPosition();
            var range = P.Config.CommandRangeMeters;
            var sphere = new BoundingSphereD(pos, range);
            MyProjectorBase best = null;
            double bestD = double.MaxValue;
            foreach (var e in MyEntities.GetTopMostEntitiesInSphere(ref sphere))
            {
                var g = e as MyCubeGrid;
                if (g == null || g.IsPreview) continue;
                foreach (var fat in g.GetFatBlocks())
                {
                    var p = fat as MyProjectorBase;
                    if (p == null || p.Closed || !PrinterPlugin.MayUse(p, Me)) continue;
                    if (!string.IsNullOrEmpty(name) && PrinterPlugin.PName(p).IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (mustBeRunning ? !P.Jobs.Any(j => j.Projector == p) : p.ProjectedGrid == null) continue;
                    var d = Vector3D.DistanceSquared(p.WorldMatrix.Translation, pos);
                    if (d > range * range || d >= bestD) continue;
                    best = p; bestD = d;
                }
            }
            return best;
        }

        private string Rest(int from)
        {
            return string.Join(" ", Context.Args.Skip(from)).Trim().Trim('"');
        }

        private bool IsAdmin { get { return Context.Player == null || Context.Player.PromoteLevel >= MyPromoteLevel.Admin; } }

        // One command so "!print" alone works (named !print in the bundle: WastelandTools already owns the staff !weld): !print [name] | stop [name] | status | help | list | stopall | reload
        [Command("print", "Instant projector: !print [projector name] prints from the grid's cargo. Also: stop, status, help (admin: list, stopall, reload).")]
        [Permission(MyPromoteLevel.None)]
        public void Weld()
        {
            var sub = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "";
            switch (sub)
            {
                case "stop": StopCmd(); return;
                case "status": StatusCmd(); return;
                case "help": Help(); return;
                case "list": if (IsAdmin) { List(); return; } break;
                case "stopall": if (IsAdmin) { Context.Respond(P.StopAll()); return; } break;
                case "reload": if (IsAdmin) { Reload(); return; } break;
            }
            if (!P.Config.AllowChatCommand) { Context.Respond("Use a button panel button named 'Weld' to print."); return; }
            if (Context.Player == null) { Context.Respond("Run this in game."); return; }
            var name = Rest(0);
            var p = Find(name, false);
            if (p == null) { Context.Respond("No projector with a blueprint" + (name.Length > 0 ? " named '" + name + "'" : "") + " that you can use within " + P.Config.CommandRangeMeters + " m."); return; }
            Context.Respond(P.Start(p, Me));
        }

        private void StopCmd()
        {
            if (Context.Player == null) { Context.Respond("Use !print stopall from the console."); return; }
            var p = Find(Rest(1), true);
            Context.Respond(p == null ? "Nothing you can stop is printing near you." : P.Stop(p, Me, false));
        }

        private void StatusCmd()
        {
            var mine = P.Jobs.Where(j => Context.Player == null || PrinterPlugin.MayUse(j.Projector, Me)).ToList();
            Context.Respond(mine.Count == 0 ? "Nothing is printing." : string.Join("\n", mine.Select(j => j.Describe())));
        }

        private void Help()
        {
            Context.Respond("Instant projector: load a blueprint in a projector, put the components in the grid's cargo, then press a button panel button named 'Weld' " +
                            "(any action in its slot) or type !print. It builds block by block, no welders needed. 'Stop weld' / !print stop stops, 'Weld status' / !print status shows progress. " +
                            "Name the button 'Weld <projector name>' if the grid has several projectors.");
        }

        private void List()
        {
            var jobs = P.Jobs.ToList();
            Context.Respond(jobs.Count == 0 ? "No prints running." : string.Join("\n", jobs.Select(j => j.Describe() + " [started by identity " + j.StartedBy + "]")));
        }

        private void Reload()
        {
            P.LoadConfig();
            MgpBridge.Find(P.Torch);
            Context.Respond("Config reloaded. Multigrid Projector " + (MgpBridge.Available ? "found (" + MgpBridge.Version + ")." : "not found: single-grid only."));
        }
    }
}
