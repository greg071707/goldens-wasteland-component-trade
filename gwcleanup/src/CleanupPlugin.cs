// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using VRage.Game;
using VRageMath;

namespace GwCleanup
{
    public class CleanupConfig
    {
        // true: only report what WOULD be deleted. false: really delete.
        public bool TestMode = true;

        // How often the world is scanned.
        public int ScanSeconds = 60;

        // Rule 1: tiny leftovers (missile batteries, warheads, thrusters, lone blocks).
        // Not static, not attached to anything, nobody in a seat, and unchanged and unmoved for TinyMinutes.
        // Player distance does NOT matter here: the junk sits around bases.
        public bool TinyEnabled = true;
        public int TinyMaxBlocks = 3;
        public int TinyMinutes = 120;

        // Rule 2: abandoned small-grid wrecks. Unpowered, no player within WreckRadius metres for WreckHours.
        public bool WreckEnabled = false;
        public int WreckHours = 36;
        public int WreckRadius = 1000;

        // Rule 3: big (large-grid) scraps. Large grid with LargeMaxBlocks blocks or fewer, unpowered,
        // no player within LargeRadius metres for LargeHours. Bigger large grids are never touched.
        public bool LargeEnabled = false;
        public int LargeMaxBlocks = 5;
        public int LargeHours = 12;
        public int LargeRadius = 500;

        // A grid whose name contains this text is never deleted.
        public string KeepTag = "[KEEP]";

        // Discord webhook that gets one message per cleanup (or per test report). Leave empty to skip.
        public string WebhookUrl = "";
    }

    public class Track
    {
        public DateTime Since;
        public int Blocks;
        public Vector3D Pos;
        public bool Reported;
    }

    public class CleanupPlugin : TorchPluginBase
    {
        public static CleanupPlugin Instance;
        public CleanupConfig Config = new CleanupConfig();
        public PvpLockdown Pvp;

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private readonly Dictionary<long, Track> _tracks = new Dictionary<long, Track>();
        private string _cfgPath;
        private DateTime _nextScan = DateTime.MinValue;

        public int LastCandidates;
        public int LastTracked;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwCleanup.json");
            if (File.Exists(_cfgPath))
            {
                try { Config = JsonConvert.DeserializeObject<CleanupConfig>(File.ReadAllText(_cfgPath)) ?? new CleanupConfig(); }
                catch { Config = new CleanupConfig(); }
            }
            SaveConfig();
            Pvp = new PvpLockdown(this, StoragePath);
            _nextScan = DateTime.UtcNow.AddSeconds(120);
            Log.Info("GwCleanup loaded. TestMode=" + Config.TestMode);
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwCleanup could not save its config."); }
        }

        // Called by Torch on the game thread, every tick.
        public override void Update()
        {
            try { if (Pvp != null) Pvp.Tick(); }
            catch (Exception e) { Log.Error(e, "GwCleanup PvP lockdown tick failed."); }

            var now = DateTime.UtcNow;
            if (now < _nextScan) return;
            _nextScan = now.AddSeconds(Math.Max(10, Config.ScanSeconds));
            try
            {
                var r = ScanCore(now, false, !Config.TestMode);
                if (r.Count == 0) return;
                var text = Summary(Config.TestMode ? "TEST (nothing deleted). Would delete " : "Deleted ", r);
                Log.Info(text.Replace('\n', ' '));
                Post(text);
            }
            catch (Exception e) { Log.Error(e, "GwCleanup scan failed."); }
        }

        public class ScanResult
        {
            public int Count;
            public List<string> Lines = new List<string>();
        }

        private static string Summary(string head, ScanResult r)
        {
            var sb = new StringBuilder(head + r.Count + " grid(s):\n");
            foreach (var line in r.Lines.Take(10)) sb.Append("- ").Append(line).Append('\n');
            if (r.Lines.Count > 10) sb.Append("...and " + (r.Lines.Count - 10) + " more\n");
            return sb.ToString();
        }

        // Admin command: look now. Ignores the waiting time and looks only for tiny leftovers.
        // apply = really delete them.
        public string RunNow(bool apply)
        {
            var r = ScanCore(DateTime.UtcNow, true, apply);
            if (r.Count == 0) return "No tiny loose grids found right now.";
            var text = Summary(apply ? "Deleted " : "Would delete ", r);
            Log.Info("Manual: " + text.Replace('\n', ' '));
            if (apply) Post("(manual) " + text);
            return text;
        }

        private ScanResult ScanCore(DateTime now, bool force, bool apply)
        {
            var result = new ScanResult();
            if (MySession.Static == null) return result;
            if (!force && !Config.TinyEnabled && !Config.WreckEnabled && !Config.LargeEnabled) return result;

            var players = new List<Vector3D>();
            foreach (var p in MySession.Static.Players.GetOnlinePlayers())
            {
                var c = p.Character;
                if (c != null && !c.Closed) players.Add(c.PositionComp.GetPosition());
            }

            var seen = new HashSet<long>();
            var doomed = new List<MyCubeGrid>();
            var reports = new List<string>();

            foreach (var entity in MyEntities.GetEntities().ToList())
            {
                var grid = entity as MyCubeGrid;
                if (grid == null || grid.Closed || grid.MarkedForClose) continue;
                if (grid.Physics == null || grid.IsStatic || grid.IsPreview) continue;
                seen.Add(grid.EntityId);

                var name = grid.DisplayName ?? "";
                if (!string.IsNullOrEmpty(Config.KeepTag) &&
                    name.IndexOf(Config.KeepTag, StringComparison.OrdinalIgnoreCase) >= 0) { _tracks.Remove(grid.EntityId); continue; }
                if (HasPilot(grid) || Attached(grid)) { _tracks.Remove(grid.EntityId); continue; }

                int blocks = grid.CubeBlocks.Count;
                var pos = grid.PositionComp.GetPosition();

                Track t;
                if (!_tracks.TryGetValue(grid.EntityId, out t))
                {
                    t = new Track { Since = now, Blocks = blocks, Pos = pos };
                    _tracks[grid.EntityId] = t;
                }
                else if (t.Blocks != blocks || Vector3D.DistanceSquared(t.Pos, pos) > 4.0)
                {
                    t.Since = now; t.Blocks = blocks; t.Pos = pos; t.Reported = false;
                }

                bool large = grid.GridSizeEnum == MyCubeSize.Large;
                string rule = null;
                double hours = (now - t.Since).TotalHours;

                if (force)
                {
                    if (blocks <= Config.TinyMaxBlocks) rule = "tiny";
                }
                else if (Config.TinyEnabled && blocks <= Config.TinyMaxBlocks)
                {
                    if ((now - t.Since).TotalMinutes >= Config.TinyMinutes) rule = "tiny";
                }
                else if (Config.LargeEnabled && large && blocks <= Config.LargeMaxBlocks)
                {
                    if (NearPlayer(players, pos, Config.LargeRadius)) t.Since = now;
                    else if (hours >= Config.LargeHours && !HasPower(grid)) rule = "large scrap";
                }
                else if (Config.WreckEnabled && !large)
                {
                    if (NearPlayer(players, pos, Config.WreckRadius)) t.Since = now;
                    else if (hours >= Config.WreckHours && !HasPower(grid)) rule = "small wreck";
                }
                if (rule == null) continue;

                if (!force && !apply)
                {
                    if (t.Reported) continue;
                    t.Reported = true;
                }
                doomed.Add(grid);
                reports.Add(Describe(grid, rule, blocks, pos));
            }

            foreach (var id in _tracks.Keys.Where(k => !seen.Contains(k)).ToList()) _tracks.Remove(id);
            LastTracked = _tracks.Count;
            if (!force) LastCandidates = doomed.Count;

            if (apply)
            {
                foreach (var g in doomed)
                {
                    try { g.Close(); _tracks.Remove(g.EntityId); }
                    catch (Exception e) { Log.Warn(e, "GwCleanup could not close a grid."); }
                }
            }

            result.Count = doomed.Count;
            result.Lines = reports;
            return result;
        }

        private static string Describe(MyCubeGrid g, string rule, int blocks, Vector3D pos)
        {
            string owner = "no owner";
            try
            {
                var id = g.BigOwners.FirstOrDefault();
                if (id != 0)
                {
                    var ident = MySession.Static.Players.TryGetIdentity(id);
                    owner = ident != null ? ident.DisplayName : "owner " + id;
                }
            }
            catch { }
            return string.Format("{0} [{1}] {2} block(s), {3}, at {4:0},{5:0},{6:0}",
                g.DisplayName, rule, blocks, owner, pos.X, pos.Y, pos.Z);
        }

        private static bool NearPlayer(List<Vector3D> players, Vector3D pos, int radius)
        {
            double r2 = (double)radius * radius;
            foreach (var p in players) if (Vector3D.DistanceSquared(p, pos) < r2) return true;
            return false;
        }

        private static bool HasPilot(MyCubeGrid grid)
        {
            foreach (var b in grid.GetFatBlocks())
            {
                var sc = b as MyShipController;
                if (sc != null && sc.Pilot != null) return true;
            }
            return false;
        }

        // Attached to another grid (connector, landing gear, merge block, rotor, piston...) = part of a base or ship.
        private static bool Attached(MyCubeGrid grid)
        {
            var phys = MyCubeGridGroups.Static.Physical.GetGroup(grid);
            if (phys != null && phys.Nodes.Count > 1) return true;
            var mech = MyCubeGridGroups.Static.Mechanical.GetGroup(grid);
            return mech != null && mech.Nodes.Count > 1;
        }

        // True when any enabled, working power producer (reactor, solar, charged battery...) is on the grid.
        private static bool HasPower(MyCubeGrid grid)
        {
            foreach (var b in grid.GetFatBlocks())
            {
                var prod = b as Sandbox.ModAPI.Ingame.IMyPowerProducer;
                if (prod == null || !b.IsFunctional) continue;
                var fb = b as Sandbox.ModAPI.Ingame.IMyFunctionalBlock;
                if (fb != null && !fb.Enabled) continue;
                if (prod.MaxOutput > 0f) return true;
            }
            return false;
        }

        public void PostPublic(string text) { Post(text); }

        private void Post(string text)
        {
            var url = Config.WebhookUrl;
            if (string.IsNullOrWhiteSpace(url)) return;
            Task.Run(async () =>
            {
                try
                {
                    var body = JsonConvert.SerializeObject(new
                    {
                        content = text.Length > 1900 ? text.Substring(0, 1900) : text,
                        allowed_mentions = new { parse = new string[0] }
                    });
                    await Http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));
                }
                catch { }
            });
        }
    
        // One-off, admin only: switch blocks off or on across every grid. Nothing keeps running.
        // group: cosmetic (lights, sound blocks, LCD/text panels), vents (air vents), production
        // (assemblers and refineries, never survival kits) or all. Grids with the keep tag are skipped.
        public string SwitchBlocks(string group, bool enable, bool apply)
        {
            if (MySession.Static == null) return "World not ready.";
            bool cosmetic = group == "cosmetic" || group == "all";
            bool vents = group == "vents" || group == "all";
            bool production = group == "production" || group == "all";
            int lights = 0, sounds = 0, panels = 0, airvents = 0, prod = 0, grids = 0;

            foreach (var entity in MyEntities.GetEntities().ToList())
            {
                var grid = entity as MyCubeGrid;
                if (grid == null || grid.Closed || grid.MarkedForClose || grid.Physics == null || grid.IsPreview) continue;
                var name = grid.DisplayName ?? "";
                if (!string.IsNullOrEmpty(Config.KeepTag) &&
                    name.IndexOf(Config.KeepTag, StringComparison.OrdinalIgnoreCase) >= 0) continue;

                bool touched = false;
                foreach (var b in grid.GetFatBlocks())
                {
                    var fb = b as Sandbox.ModAPI.Ingame.IMyFunctionalBlock;
                    if (fb == null || fb.Enabled == enable) continue;
                    if (cosmetic && b is Sandbox.ModAPI.Ingame.IMyLightingBlock) lights++;
                    else if (cosmetic && b is SpaceEngineers.Game.ModAPI.Ingame.IMySoundBlock) sounds++;
                    else if (cosmetic && b is Sandbox.ModAPI.Ingame.IMyTextPanel) panels++;
                    else if (vents && b is SpaceEngineers.Game.ModAPI.Ingame.IMyAirVent) airvents++;
                    else if (production && (b is Sandbox.ModAPI.Ingame.IMyAssembler || b is Sandbox.ModAPI.Ingame.IMyRefinery)
                             && b.BlockDefinition.Id.TypeId.ToString().IndexOf("SurvivalKit", StringComparison.OrdinalIgnoreCase) < 0) prod++;
                    else continue;
                    touched = true;
                    if (apply) fb.Enabled = enable;
                }
                if (touched) grids++;
            }

            var found = lights + " lights, " + sounds + " sound blocks, " + panels + " LCD/text panels, " +
                        airvents + " air vents, " + prod + " assemblers/refineries on " + grids + " grids";
            var verb = enable ? "on" : "off";
            Log.Info("SwitchBlocks " + group + " " + verb + " apply=" + apply + ": " + found);
            if (apply) Post("(manual) Switched " + verb + " " + group + " blocks: " + found);
            return (apply ? "Switched " + verb + ": " : "Would switch " + verb + ": ") + found + ".";
        }
}
}
