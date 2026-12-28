// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.World;
using SpaceEngineers.Game.Entities.Blocks;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwInstantProjector
{
    // GW Instant Projector: press a button panel button named "Weld" (or type !print) and the projector
    // builds its projection block by block from the components in the grid's storage. No welders needed.
    public class PrinterPlugin : GwBundles.Core.GwModule
    {
        public static PrinterPlugin Instance;
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private Persistent<GwInstantProjectorConfig> _config;
        public GwInstantProjectorConfig Config { get { return _config?.Data ?? new GwInstantProjectorConfig(); } }

        private readonly Dictionary<long, PrintJob> _jobs = new Dictionary<long, PrintJob>();
        private bool _hooked;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            LoadConfig();
            var sm = torch.Managers.GetManager<TorchSessionManager>();
            if (sm != null) sm.SessionStateChanged += OnSessionState;
            Log.Info("GW Instant Projector loaded. Button panel button named 'Weld' or chat !print.");
        }

        public void LoadConfig()
        {
            var path = Path.Combine(StoragePath, GwInstantProjectorConfig.FileName);
            _config = Persistent<GwInstantProjectorConfig>.Load(path);
            _config.Save();
        }

        private void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                MgpBridge.Find(Torch);
                if (!_hooked)
                {
                    MyVisualScriptLogicProvider.ButtonPressedTerminalName += OnButtonPressed;
                    _hooked = true;
                }
            }
            else if (state == TorchSessionState.Unloading)
            {
                if (_hooked)
                {
                    MyVisualScriptLogicProvider.ButtonPressedTerminalName -= OnButtonPressed;
                    _hooked = false;
                }
                _jobs.Clear();
            }
        }

        public override void Dispose()
        {
            if (_hooked) MyVisualScriptLogicProvider.ButtonPressedTerminalName -= OnButtonPressed;
            _hooked = false;
            base.Dispose();
        }

        // ---------- game loop ----------

        public override void Update()
        {
            if (_jobs.Count == 0) return;
            if (!Config.Enabled)
            {
                foreach (var j in _jobs.Values) { j.Stop("printing was switched off by an admin"); Tell(j, "Print on '" + j.ProjectorName + "' stopped: printing is switched off.", true); }
                _jobs.Clear();
                return;
            }
            int actions = Math.Max(1, Config.MaxBlockActionsPerTick);
            List<long> done = null;
            foreach (var kv in _jobs)
            {
                var job = kv.Value;
                if (job.Projector != null && !job.Finished)
                {
                    var why = Blocked(job.Projector, job.StartedBy);
                    if (why != null) job.Stop(why);
                    else if (job.Projector.OwnerId != job.OwnerAtStart || !MayUse(job.Projector, job.StartedBy))
                        job.Stop("the projector changed owner or you lost access to it");
                }
                if (!job.Finished) try { job.Tick(ref actions); }
                catch (Exception e) { Log.Error(e, "Print job crashed"); job.Stop("an error (see server log)"); }
                if (job.Finished) (done ?? (done = new List<long>())).Add(kv.Key);
            }
            if (done == null) return;
            foreach (var id in done)
            {
                var job = _jobs[id];
                _jobs.Remove(id);
                var msg = job.StopReason == "done"
                    ? "'" + job.ProjectorName + "' finished printing: " + job.Placed + " blocks placed, " + job.Welded + " finished/repaired."
                    : "Print on '" + job.ProjectorName + "' stopped: " + job.StopReason + ". " + job.Placed + " blocks placed so far.";
                Tell(job, msg, true);
                Log.Info("Print ended: " + job.Describe() + " - " + job.StopReason);
            }
        }

        // ---------- starting / stopping ----------

        public string Start(MyProjectorBase p, long identityId)
        {
            var cfg = Config;
            if (!cfg.Enabled) return "Printing is switched off on this server.";
            if (p == null) return "No projector found.";
            if (!MayUse(p, identityId)) return "You don't have access to '" + PName(p) + "'.";
            if (_jobs.ContainsKey(p.EntityId)) return Status(p);
            var block = Blocked(p, identityId);
            if (block != null) return block;
            if (!p.AllowWelding) return "'" + PName(p) + "' can't build (console/hologram projectors only show).";
            if (!p.Enabled || !p.IsWorking) return "'" + PName(p) + "' is off or has no power.";
            if (p.ProjectedGrid == null) return "'" + PName(p) + "' has no blueprint loaded.";
            if (_jobs.Count >= cfg.MaxJobs) return "The server is already running " + _jobs.Count + " prints. Try again in a bit.";
            if (_jobs.Values.Count(j => j.StartedBy == identityId) >= cfg.MaxJobsPerPlayer) return "You already have " + cfg.MaxJobsPerPlayer + " prints running.";

            var job = new PrintJob(p, identityId, cfg);
            _jobs[p.EntityId] = job;
            Log.Info("Print started on '" + PName(p) + "' (" + p.EntityId + ") by identity " + identityId);
            var multi = cfg.UseMultigridProjector && MgpBridge.Available && MgpBridge.SubgridCount(p.EntityId) > 1;
            return "Printing '" + PName(p) + "'" + (multi ? " (multigrid, " + MgpBridge.SubgridCount(p.EntityId) + " grids)" : "") +
                   ". Components come from the grid's cargo. Press 'Stop weld' or type !print stop to stop.";
        }

        public string Stop(MyProjectorBase p, long identityId, bool admin)
        {
            PrintJob job;
            if (p == null || !_jobs.TryGetValue(p.EntityId, out job)) return "'" + PName(p) + "' is not printing.";
            if (!admin && !MayUse(p, identityId)) return "You don't have access to '" + PName(p) + "'.";
            _jobs.Remove(p.EntityId);
            Log.Info("Print stopped on '" + job.ProjectorName + "' by identity " + identityId + ": " + job.Describe());
            return "Stopped printing " + job.Describe() + ".";
        }

        public string Status(MyProjectorBase p)
        {
            PrintJob job;
            if (p == null || !_jobs.TryGetValue(p.EntityId, out job)) return "'" + PName(p) + "' is not printing.";
            return "Printing " + job.Describe() + ".";
        }

        public string StopAll()
        {
            var n = _jobs.Count;
            _jobs.Clear();
            return "Stopped " + n + " prints.";
        }

        public IEnumerable<PrintJob> Jobs { get { return _jobs.Values; } }

        public static string PName(MyProjectorBase p)
        {
            return p == null ? "?" : (p.CustomName?.ToString() ?? p.DisplayNameText);
        }

        // Anti-cheese: never print onto a grid that offline protection or the PvP lockdown has locked,
        // and never onto someone else's grid through a hacked or unowned projector (the grid's owners
        // must all be the player or their faction).
        public static string Blocked(MyProjectorBase p, long identityId)
        {
            var g = p.CubeGrid;
            if (g == null) return "the projector is gone";
            foreach (var n in ProjectorsGroup(g))
            {
                if (!n.Editable || !n.DestructibleBlocks) return "'" + n.DisplayName + "' is protected right now, so nothing can be built on it";
                if (identityId == 0) continue;
                var owners = n.BigOwners;
                if (owners == null) continue;
                foreach (var o in owners)
                {
                    if (o == 0 || o == identityId) continue;
                    var f = MySession.Static.Factions.TryGetPlayerFaction(o);
                    if (f == null || !f.IsMember(identityId)) return "'" + n.DisplayName + "' belongs to someone else, so you can't print onto it";
                }
            }
            return null;
        }

        private static List<MyCubeGrid> ProjectorsGroup(MyCubeGrid g)
        {
            var list = new List<MyCubeGrid> { g };
            var grp = MyCubeGridGroups.Static.Mechanical.GetGroup(g);
            if (grp != null) foreach (var node in grp.Nodes) if (node.NodeData != null && !list.Contains(node.NodeData)) list.Add(node.NodeData);
            return list;
        }

        public static bool MayUse(MyCubeBlock block, long identityId)
        {
            if (identityId == 0) return true;   // console
            if (block.OwnerId == 0) return true;
            if (block.OwnerId == identityId) return true;
            // Faction members only. "Share with all" projectors also report FactionShare, but a stranger must not
            // be able to start prints that spend the owner's cargo.
            var rel = block.GetUserRelationToOwner(identityId);
            return rel == MyRelationsBetweenPlayerAndBlock.FactionShare && SameFaction(block.OwnerId, identityId);
        }

        public static bool SameFaction(long a, long b)
        {
            if (a == b) return true;
            var fa = MySession.Static.Factions.TryGetPlayerFaction(a);
            var fb = MySession.Static.Factions.TryGetPlayerFaction(b);
            return fa != null && fb != null && fa.FactionId == fb.FactionId;
        }

        // Projectors on the same construct (rotors/pistons/hinges included), optionally filtered by name.
        public static List<MyProjectorBase> ProjectorsOn(MyCubeGrid grid, string nameFilter)
        {
            var list = new List<MyProjectorBase>();
            var nodes = MyCubeGridGroups.Static.GetGroups(GridLinkTypeEnum.Mechanical).GetGroupNodes(grid);
            foreach (var g in (IEnumerable<MyCubeGrid>)nodes ?? new[] { grid })
            {
                if (g == null || g.Closed || g.IsPreview) continue;
                foreach (var fat in g.GetFatBlocks())
                {
                    var p = fat as MyProjectorBase;
                    if (p == null || p.Closed) continue;
                    if (!string.IsNullOrEmpty(nameFilter) && PName(p).IndexOf(nameFilter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    list.Add(p);
                }
            }
            return list;
        }

        // ---------- button panels ----------

        // Button label rules (custom button name, or the panel's name if the button has none):
        //   "Weld" / "Print" [projector name]           start
        //   "Stop weld" / "Stop print" [projector name] stop
        //   "Weld status" / "Print status"              status
        // The button also needs any action in its toolbar slot (the game ignores empty slots).
        private void OnButtonPressed(string panelName, int button, long playerId, long blockId)
        {
            try
            {
                if (!Config.AllowButtons) return;
                MyEntity e;
                if (!MyEntities.TryGetEntityById(blockId, out e)) return;
                var panel = e as MyButtonPanel;
                if (panel == null) return;
                string label = panel.HasCustomButtonName(button) ? panel.GetCustomButtonName(button) : panelName;
                string filter;
                var action = ParseLabel(label, out filter);
                if (action == null) return;

                var projectors = ProjectorsOn(panel.CubeGrid, filter);
                string reply;
                if (action == "start")
                {
                    var usable = projectors.Where(p => p.ProjectedGrid != null && p.AllowWelding).ToList();
                    if (usable.Count == 0) reply = projectors.Count == 0 ? "No projector" + (filter.Length > 0 ? " named '" + filter + "'" : "") + " on this grid." : "No projector on this grid has a blueprint loaded.";
                    else reply = string.Join(" ", usable.Select(p => Start(p, playerId)));
                }
                else if (action == "stop")
                {
                    var running = projectors.Where(p => _jobs.ContainsKey(p.EntityId)).ToList();
                    reply = running.Count == 0 ? "Nothing is printing on this grid." : string.Join(" ", running.Select(p => Stop(p, playerId, false)));
                }
                else
                {
                    var running = projectors.Where(p => _jobs.ContainsKey(p.EntityId) && MayUse(p, playerId)).ToList();
                    reply = running.Count == 0 ? "Nothing you can see is printing on this grid." : string.Join(" ", running.Select(Status));
                }
                TellPlayer(playerId, reply, true);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Button press handling failed");
            }
        }

        public static string ParseLabel(string label, out string filter)
        {
            filter = "";
            if (string.IsNullOrWhiteSpace(label)) return null;
            var s = label.Trim();
            string[][] rules =
            {
                new[] { "stop weld", "stop" }, new[] { "stop print", "stop" },
                new[] { "weld status", "status" }, new[] { "print status", "status" },
                new[] { "weld", "start" }, new[] { "print", "start" },
                new[] { "[weld]", "start" }, new[] { "[print]", "start" },
            };
            foreach (var r in rules)
            {
                if (!s.StartsWith(r[0], StringComparison.OrdinalIgnoreCase)) continue;
                var rest = s.Substring(r[0].Length);
                // whole word only: "Welders" must not count as "Weld"
                if (rest.Length > 0 && char.IsLetterOrDigit(rest[0]) && !r[0].EndsWith("]")) continue;
                filter = rest.Trim(' ', ':', '-', '>').Trim();
                return r[1];
            }
            return null;
        }

        // ---------- messages ----------

        public static void Tell(PrintJob job, string msg, bool hud)
        {
            TellPlayer(job.StartedBy, msg, hud);
            if (job.Projector != null && job.Projector.OwnerId != 0 && job.Projector.OwnerId != job.StartedBy)
                TellPlayer(job.Projector.OwnerId, msg, false);
        }

        public static void TellPlayer(long identityId, string msg, bool hud)
        {
            if (identityId == 0) { Log.Info(msg); return; }
            try
            {
                MyVisualScriptLogicProvider.SendChatMessage(msg, "Printer", identityId, "Blue");
                if (hud) MyVisualScriptLogicProvider.ShowNotification(msg.Length > 120 ? msg.Substring(0, 117) + "..." : msg, 6000, "White", identityId);
            }
            catch (Exception e) { Log.Warn(e, "Could not message player"); }
        }
    }
}
