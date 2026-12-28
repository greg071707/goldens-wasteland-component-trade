// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using Sandbox.Common.ObjectBuilders;
using VRage.ModAPI;
using VRage.Utils;
using VRageMath;

namespace GwHacking
{
    // Same numbers as the mod's states, so PC players' copy of the script shows the right lights and text.
    public enum HackState { Off = 0, NoEnemies = 1, Hacking = 2, Success = 3, NewTarget = 4 }

    public class HackerInfo
    {
        public MyFunctionalBlock Block;
        public HackState State = HackState.Off;
        public string Why = "";
        public MySlimBlock Target;
        public int Attempts;
        public int Chance;
        public int Taken;
        public DateTime NextTry = DateTime.MinValue;
    }

    public class Hacker
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private const ushort ModMessageId = 23889;   // the mod's own client message, for PC players' lights/info
        private const double SendRadius = 5000;

        private readonly HackingPlugin _plugin;
        private readonly Dictionary<long, HackerInfo> _hackers = new Dictionary<long, HackerInfo>();
        private readonly Dictionary<long, DateTime> _combatTagged = new Dictionary<long, DateTime>();
        private readonly Dictionary<string, DateTime> _warned = new Dictionary<string, DateTime>();
        private readonly Random _rng = new Random();
        private DateTime _nextFind = DateTime.MinValue;
        private int _tick;
        // New grids and newly placed blocks arrive through game events (queued, handled in Tick); the full scan of every
        // block on the server only runs every FullScanSeconds as a safety net.
        private readonly ConcurrentQueue<MyCubeGrid> _newGrids = new ConcurrentQueue<MyCubeGrid>();
        private readonly ConcurrentQueue<MyFunctionalBlock> _newBlocks = new ConcurrentQueue<MyFunctionalBlock>();
        private readonly HashSet<long> _hookedGrids = new HashSet<long>();
        private bool _entityHook;
        public bool Blocked;          // the mod's own script is running: stay off
        public string BlockedWhy = "";
        public int TakenTotal;

        private static readonly MyStringHash HackDamage = MyStringHash.GetOrCompute("Hacking");

        public Hacker(HackingPlugin plugin) { _plugin = plugin; }

        // Copy for commands (the Torch console may run them off the game thread).
        private volatile List<HackerInfo> _snapshot = new List<HackerInfo>();
        public IEnumerable<HackerInfo> All { get { return _snapshot; } }

        public void OnLoaded()
        {
            _hackers.Clear();
            _nextFind = DateTime.MinValue;
            Blocked = false;
            if (!SkipModScriptPatch.Patched)
            {
                Blocked = true;
                BlockedWhy = "the server could not be stopped from running the mod's own hacking script";
            }
            else if (SkipModScriptPatch.ModScriptLoaded())
            {
                Blocked = true;
                BlockedWhy = "the Hacking Computer mod's own script is loaded on the server";
            }
            if (Blocked) Log.Error("GwHacking is OFF: " + BlockedWhy + ". The mod's script does the hacking as before.");
            else Log.Info("GwHacking running. Mod script skipped " + SkipModScriptPatch.Skipped + " time(s).");
            if (!Blocked && !_entityHook) { MyEntities.OnEntityAdd += OnEntityAdd; _entityHook = true; }
        }

        public void OnUnloading()
        {
            if (_entityHook) { MyEntities.OnEntityAdd -= OnEntityAdd; _entityHook = false; }
            _hackers.Clear();
            _hookedGrids.Clear();
            MyCubeGrid g; while (_newGrids.TryDequeue(out g)) { }
            MyFunctionalBlock b; while (_newBlocks.TryDequeue(out b)) { }
        }

        // Only queue while the plugin runs, and only hacking computers, so nothing piles up while it is switched off.
        private void OnEntityAdd(MyEntity e)
        {
            var g = e as MyCubeGrid;
            if (g != null && _plugin.Config.Enabled && !Blocked) _newGrids.Enqueue(g);
        }

        private void OnFatBlockAdded(MyCubeBlock b)
        {
            var fb = b as MyFunctionalBlock;
            var cfg = _plugin.Config;
            if (fb == null || !cfg.Enabled || Blocked || cfg.HackerSubtypes == null) return;
            if (cfg.HackerSubtypes.Contains(fb.BlockDefinition.Id.SubtypeName)) _newBlocks.Enqueue(fb);
        }

        private void Hook(MyCubeGrid g)
        {
            if (!_hookedGrids.Add(g.EntityId)) return;
            g.OnFatBlockAdded += OnFatBlockAdded;
            g.OnClose += x => _hookedGrids.Remove(x.EntityId);
        }

        private void Consider(MyFunctionalBlock fb, HackConfig cfg)
        {
            if (fb == null || fb.Closed || fb.MarkedForClose || !cfg.HackerSubtypes.Contains(fb.BlockDefinition.Id.SubtypeName)) return;
            if (!_hackers.ContainsKey(fb.EntityId)) _hackers[fb.EntityId] = new HackerInfo { Block = fb };
        }

        // Grids that appeared (pasted, spawned, split off) and blocks placed since the last tick.
        private void DrainNew(HackConfig cfg)
        {
            MyCubeGrid g;
            int grids = 0;
            while (grids++ < 200 && _newGrids.TryDequeue(out g))
            {
                if (g == null || g.Closed || g.MarkedForClose || g.IsPreview) continue;
                Hook(g);
                foreach (var b in g.GetFatBlocks()) Consider(b as MyFunctionalBlock, cfg);
            }
            MyFunctionalBlock fb;
            while (_newBlocks.TryDequeue(out fb)) Consider(fb, cfg);
        }

        public void Tick()
        {
            if (Blocked || !_plugin.Config.Enabled || MySession.Static == null) return;
            if (++_tick % 10 != 0) return;   // 6 times a second is plenty
            var now = DateTime.UtcNow;
            var cfg = _plugin.Config;

            DrainNew(cfg);
            if (now >= _nextFind) { FindHackers(cfg); _nextFind = now.AddSeconds(Math.Max(15, cfg.FullScanSeconds)); }
            _snapshot = _hackers.Values.ToList();
            if (_hackers.Count == 0) return;

            var online = new HashSet<long>(MySession.Static.Players.GetOnlinePlayers().Where(p => p != null && p.Identity != null).Select(p => p.Identity.IdentityId));
            var activePerGroup = new Dictionary<string, int>();

            var all = _hackers.Values.OrderBy(x => x.Block.EntityId).ToList();
            foreach (var h in all) if (now < h.NextTry) CountActive(h, activePerGroup);
            foreach (var h in all)
            {
                if (now < h.NextTry) continue;
                h.NextTry = now.AddSeconds(Math.Max(0.5, cfg.AttemptSeconds));
                try { Step(h, cfg, online, activePerGroup, now); }
                catch (Exception e) { Log.Warn(e, "GwHacking: hacking computer " + h.Block.EntityId + " failed a step."); h.Target = null; }
            }

            _snapshot = _hackers.Values.ToList();
            if (_combatTagged.Count > 500)
                foreach (var k in _combatTagged.Where(kv => kv.Value < now.AddMinutes(-10)).Select(kv => kv.Key).ToList()) _combatTagged.Remove(k);
        }

        private void CountActive(HackerInfo h, Dictionary<string, int> active)
        {
            if (h.State != HackState.Hacking && h.State != HackState.Success && h.State != HackState.NewTarget) return;
            if (h.Block == null || h.Block.Closed) return;
            var key = SlotKey(h.Block);
            int n; active.TryGetValue(key, out n); active[key] = n + 1;
        }

        private void FindHackers(HackConfig cfg)
        {
            var seen = new HashSet<long>();
            foreach (var e in MyEntities.GetEntities().ToList())
            {
                var g = e as MyCubeGrid;
                if (g == null || g.Closed || g.IsPreview) continue;
                Hook(g);
                foreach (var b in g.GetFatBlocks())
                {
                    var fb = b as MyFunctionalBlock;
                    if (fb == null || !cfg.HackerSubtypes.Contains(fb.BlockDefinition.Id.SubtypeName)) continue;
                    seen.Add(fb.EntityId);
                    Consider(fb, cfg);
                }
            }
            foreach (var id in _hackers.Keys.Where(k => !seen.Contains(k)).ToList()) _hackers.Remove(id);
        }

        private void Step(HackerInfo h, HackConfig cfg, HashSet<long> online, Dictionary<string, int> active, DateTime now)
        {
            var hb = h.Block;
            if (hb == null || hb.Closed || hb.MarkedForClose) { _hackers.Remove(hb == null ? 0 : hb.EntityId); return; }
            var owner = hb.OwnerId;

            if (owner == 0 || MySession.Static.Players.IdentityIsNpc(owner)) { SetOff(h, "Block must be owned by a player"); return; }
            if (!hb.IsFunctional || !hb.Enabled) { SetOff(h, "Switched off or damaged"); return; }
            if (!Powered(hb.CubeGrid)) { SetOff(h, "No power"); return; }
            if (cfg.RequireHackerOnline && !online.Contains(owner)) { SetOff(h, "Owner is offline"); return; }
            if (InSafeZone(hb.PositionComp.GetPosition())) { SetOff(h, "Inside a safe zone"); return; }

            var key = SlotKey(hb);
            int used; active.TryGetValue(key, out used);
            if (used >= Math.Max(1, cfg.MaxActivePerGroup)) { SetOff(h, "Waiting: another hacking computer is already working on this grid"); return; }

            // What this computer can reach: its own grid's rotor/piston/connector group and grids its group is
            // landing-gear-locked to (direct links only, not through a third party's hub).
            var grids = Direct(hb.CubeGrid);
            var targets = new List<MySlimBlock>();
            MySlimBlock firewall = null;
            foreach (var g in grids)
            {
                if (cfg.RespectOfflineProtection && Protected(g)) continue;
                foreach (var fat in g.GetFatBlocks())
                {
                    var slim = fat.SlimBlock;
                    if (!Hackable(slim, owner, cfg)) continue;
                    targets.Add(slim);
                    if (firewall == null && IsWorkingFirewall(fat, cfg)) firewall = slim;
                }
            }
            if (targets.Count == 0) { h.Target = null; h.Attempts = 0; Set(h, HackState.NoEnemies, "No enemy blocks reachable"); return; }

            // Pick: a working firewall always first, else keep going on the current block, else a random one.
            if (firewall != null && h.Target != firewall) { h.Target = firewall; h.Attempts = 0; }
            else if (h.Target == null || !targets.Contains(h.Target)) { h.Target = targets[_rng.Next(targets.Count)]; h.Attempts = 0; }
            else if (h.Attempts >= Math.Max(1, cfg.AttemptsBeforeSwitch) && firewall == null && targets.Count > 1)
            {
                h.Target = targets.Where(t => t != h.Target).ElementAt(_rng.Next(targets.Count - 1));
                h.Attempts = 0;
                Set(h, HackState.NewTarget, "Too many failed attempts, switching targets");
                active[key] = used + 1;
                return;
            }

            active[key] = used + 1;
            var target = h.Target;
            h.Chance = ChanceFor(target, hb.CubeGrid, cfg);
            h.Attempts++;
            TagCombat(target, hb, cfg, online, now);
            WarnDefenders(target, hb, cfg, online, now);

            if (_rng.Next(h.Chance) == 0)
            {
                // Re-check right before taking it.
                if (!Hackable(target, owner, cfg) || (cfg.RespectOfflineProtection && Protected(target.CubeGrid))) { h.Target = null; return; }
                Take(target, owner);
                h.Taken++; TakenTotal++;
                var name = Name(target);
                h.Target = null; h.Attempts = 0;
                Set(h, HackState.Success, "Took " + name);
                if (cfg.TellHacker) Say(owner, "Hacking computer took over '" + name + "' on " + (target.CubeGrid.DisplayName ?? "a grid") + ".");
                Log.Info("GwHacking: " + Who(owner) + " hacked '" + name + "' (" + target.BlockDefinition.Id.SubtypeName + ") on grid " + target.CubeGrid.DisplayName + " [" + target.CubeGrid.EntityId + "] from " + Who(target.OwnerId) + ".");
            }
            else Set(h, HackState.Hacking, "Hacking " + Name(target) + ", 1 in " + h.Chance);
        }

        // ---------- rules ----------

        private bool Hackable(MySlimBlock slim, long hacker, HackConfig cfg)
        {
            if (slim == null || slim.FatBlock == null || slim.IsDestroyed) return false;
            var fat = slim.FatBlock;
            // Built and not broken is enough: switching a block off or cutting power must not make it immune.
            if (fat.Closed || !fat.IsFunctional) return false;
            var o = fat.OwnerId;
            if (o == 0 || o == hacker) return false;
            // Only real enemies: never a faction mate (whatever the block's share setting) or a faction at peace.
            if (!IsEnemy(o, hacker)) return false;
            var type = fat.BlockDefinition.Id.TypeId.ToString();
            foreach (var t in cfg.NeverHackTypes)
                if (!string.IsNullOrEmpty(t) && type.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0) return false;
            if (!cfg.HackBlocksWithoutComputers && Computers(slim) == 0) return false;
            if (InSafeZone(fat.PositionComp.GetPosition())) return false;
            return true;
        }

        private static bool IsWorkingFirewall(MyCubeBlock fat, HackConfig cfg)
        {
            var fb = fat as MyFunctionalBlock;
            return fb != null && cfg.FirewallSubtypes.Contains(fb.BlockDefinition.Id.SubtypeName) && fb.IsFunctional && fb.Enabled && Powered(fb.CubeGrid);
        }

        private int ChanceFor(MySlimBlock target, MyCubeGrid hackerGrid, HackConfig cfg)
        {
            int computers = Computers(target);
            double chance = Math.Max(cfg.MinChance, computers * cfg.ChanceMultiplier);
            if (target.CubeGrid != hackerGrid) chance *= Math.Max(1, cfg.SubgridMultiplier);
            return (int)Math.Max(1, Math.Min(int.MaxValue / 2, Math.Round(chance)));
        }

        private static int Computers(MySlimBlock s)
        {
            int computers = 0;
            var comps = s.BlockDefinition.Components;
            if (comps != null)
                foreach (var c in comps)
                    if (c.Definition != null && c.Definition.Id.SubtypeName == "Computer") computers += c.Count;
            return computers;
        }

        // Offline protection (old plugin and GwOfflineProtection) makes protected grids indestructible and uneditable.
        public static bool Protected(MyCubeGrid g)
        {
            if (g == null) return false;
            if (!g.DestructibleBlocks || !g.Editable) return true;
            return GwOfflineProtectionSays(g.EntityId);
        }

        private static MethodInfo _opCheck;
        private static bool _opLooked, _opBroken;
        private static DateTime _opLastWarn = DateTime.MinValue;
        // GwOfflineProtection.OfflineProtectionPlugin.IsGridProtected(long) when that plugin is installed.
        // Fails closed: if the plugin is there but can't be asked, every grid counts as protected.
        private static bool GwOfflineProtectionSays(long gridId)
        {
            try
            {
                if (!_opLooked)
                {
                    var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("GwOfflineProtection.OfflineProtectionPlugin", false)).FirstOrDefault(x => x != null);
                    if (t != null) _opCheck = t.GetMethod("IsGridProtected", BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(long) }, null);
                    _opBroken = t != null && _opCheck == null;
                    _opLooked = true;
                    if (_opCheck != null) Log.Info("GwHacking: GwOfflineProtection found, its protected grids can't be hacked.");
                    else if (_opBroken) Log.Error("GwHacking: GwOfflineProtection is installed but has no IsGridProtected(long). No grid can be hacked until both plugins match.");
                }
                if (_opBroken) return true;
                return _opCheck != null && (bool)_opCheck.Invoke(null, new object[] { gridId });
            }
            catch (Exception e)
            {
                if ((DateTime.UtcNow - _opLastWarn).TotalSeconds > 60) { _opLastWarn = DateTime.UtcNow; Log.Warn(e, "GwHacking: GwOfflineProtection check failed, treating grids as protected."); }
                return true;
            }
        }

        private static bool Powered(MyCubeGrid g)
        {
            try
            {
                var d = g.GridSystems != null ? g.GridSystems.ResourceDistributor : null;
                if (d == null) return false;
                return d.ResourceStateByType(MyResourceDistributorComponent.ElectricityId).ToString() != "NoPower";
            }
            catch { return true; }
        }

        private static bool InSafeZone(Vector3D p)
        {
            foreach (var z in MySessionComponentSafeZones.SafeZones)
            {
                if (z == null || !z.Enabled || z.Closed) continue;
                if (z.Shape == MySafeZoneShape.Sphere)
                {
                    if (Vector3D.DistanceSquared(z.PositionComp.GetPosition(), p) <= (double)z.Radius * z.Radius) return true;
                }
                else if (z.PositionComp.WorldAABB.Contains(p) != ContainmentType.Disjoint) return true;
            }
            return false;
        }

        private static bool FactionMateOnline(long owner, HashSet<long> online)
        {
            var f = MySession.Static.Factions.TryGetPlayerFaction(owner);
            return f != null && f.Members.Keys.Any(online.Contains);
        }

        // Decided by the two players and their factions, never by the block's share setting
        // (so "share with all" can't make blocks immune, and unshared faction blocks are never hackable).
        private static bool IsEnemy(long owner, long hacker)
        {
            if (owner == 0 || owner == hacker) return false;
            if (SameFaction(owner, hacker)) return false;
            return MyIDModule.GetRelationPlayerPlayer(owner, hacker) == MyRelationsBetweenPlayers.Enemies;
        }

        // One active-computer slot per attacking side (faction, or player) per linked cluster of grids,
        // so a defender's or a third party's computer can't hold the attacker's slot.
        private static string SlotKey(MyFunctionalBlock hb)
        {
            var f = MySession.Static.Factions.TryGetPlayerFaction(hb.OwnerId);
            return GroupKey(hb.CubeGrid) + ":" + (f != null ? "f" + f.FactionId : "p" + hb.OwnerId);
        }

        private static List<MyCubeGrid> Direct(MyCubeGrid g)
        {
            var set = new HashSet<MyCubeGrid> { g };
            var list = new List<IMyCubeGrid>();
            MyAPIGateway.GridGroups.GetGroup(g, GridLinkTypeEnum.Physical, list);
            foreach (var x in list) { var m = x as MyCubeGrid; if (m != null && !m.Closed) set.Add(m); }
            list.Clear();
            MyAPIGateway.GridGroups.GetGroup(g, GridLinkTypeEnum.NoContactDamage, list);
            foreach (var x in list) { var m = x as MyCubeGrid; if (m != null && !m.Closed) set.Add(m); }
            return set.ToList();
        }

        private static bool SameFaction(long a, long b)
        {
            var fa = MySession.Static.Factions.TryGetPlayerFaction(a);
            return fa != null && fa.IsMember(b);
        }

        // Every grid linked to g through any chain of rotor/piston/connector (Physical) or landing gear
        // (NoContactDamage) links, so one hacking computer limit covers the whole cluster.
        private static List<MyCubeGrid> Reachable(MyCubeGrid g)
        {
            var seen = new HashSet<MyCubeGrid> { g };
            var todo = new Queue<MyCubeGrid>(); todo.Enqueue(g);
            var list = new List<IMyCubeGrid>();
            while (todo.Count > 0 && seen.Count < 20000)
            {
                var cur = todo.Dequeue();
                foreach (var kind in new[] { GridLinkTypeEnum.Physical, GridLinkTypeEnum.NoContactDamage })
                {
                    list.Clear();
                    MyAPIGateway.GridGroups.GetGroup(cur, kind, list);
                    foreach (var x in list)
                    {
                        var m = x as MyCubeGrid;
                        if (m != null && !m.Closed && seen.Add(m)) todo.Enqueue(m);
                    }
                }
            }
            return seen.ToList();
        }

        private static long GroupKey(MyCubeGrid g)
        {
            return Reachable(g).Min(x => x.EntityId);
        }

        // ---------- actions ----------

        // The same two steps the mod used: clear the owner on the server, then a normal ownership request,
        // which the game sends to every player.
        private static void Take(MySlimBlock target, long newOwner)
        {
            var fat = target.FatBlock;
            fat.ChangeOwner(0, MyOwnershipShareModeEnum.Faction);
            fat.ChangeBlockOwnerRequest(newOwner, MyOwnershipShareModeEnum.Faction);
        }

        private void TagCombat(MySlimBlock target, MyFunctionalBlock hacker, HackConfig cfg, HashSet<long> online, DateTime now)
        {
            if (!cfg.CountAsCombat) return;
            // Only while a defender is online: it stops them logging off mid-hack, but can't be used to keep an
            // already-offline player's base from ever getting its protection.
            var owners = new HashSet<long>(target.CubeGrid.BigOwners ?? new List<long>()) { target.OwnerId };
            if (!owners.Any(o => IsEnemy(o, hacker.OwnerId) && (online.Contains(o) || FactionMateOnline(o, online)))) return;
            DateTime last;
            var gid = target.CubeGrid.EntityId;
            if (_combatTagged.TryGetValue(gid, out last) && (now - last).TotalSeconds < Math.Max(5, cfg.CombatTagSeconds)) return;
            _combatTagged[gid] = now;
            try { ((IMySlimBlock)target).DoDamage(0.001f, HackDamage, true, null, hacker.EntityId); }
            catch (Exception e) { Log.Debug(e, "GwHacking combat tag failed."); }
        }

        private void WarnDefenders(MySlimBlock target, MyFunctionalBlock hacker, HackConfig cfg, HashSet<long> online, DateTime now)
        {
            if (!cfg.WarnDefenders) return;
            var grid = target.CubeGrid;
            var owners = new HashSet<long>(grid.BigOwners ?? new List<long>()) { target.OwnerId };
            foreach (var o in owners)
            {
                if (o == 0 || !online.Contains(o)) continue;
                var k = o + ":" + grid.EntityId;
                DateTime last;
                if (_warned.TryGetValue(k, out last) && (now - last).TotalSeconds < Math.Max(10, cfg.WarnDefenderEverySeconds)) continue;
                _warned[k] = now;
                Say(o, "WARNING: your grid '" + grid.DisplayName + "' is being hacked by a hacking computer ('" + hacker.CustomName + "' on " + hacker.CubeGrid.DisplayName + "). Destroy it or switch it off. A working firewall gets hacked first.");
            }
        }

        private void SetOff(HackerInfo h, string why)
        {
            h.Target = null; h.Attempts = 0;
            Set(h, HackState.Off, why);
        }

        private void Set(HackerInfo h, HackState s, string why)
        {
            bool changed = h.State != s || s == HackState.Hacking || s == HackState.Success;
            h.State = s; h.Why = why;
            if (changed) SendToPcClients(h);
        }

        // Feeds PC players' copy of the mod script (lights, sound, terminal text). Xbox players get chat instead.
        private void SendToPcClients(HackerInfo h)
        {
            try
            {
                var msg = new byte[28];
                Array.Copy(BitConverter.GetBytes(h.Block.EntityId), 0, msg, 0, 8);
                Array.Copy(BitConverter.GetBytes((int)h.State), 0, msg, 8, 4);
                Array.Copy(BitConverter.GetBytes(h.Target != null && h.Target.FatBlock != null ? h.Target.FatBlock.EntityId : 0L), 0, msg, 12, 8);
                Array.Copy(BitConverter.GetBytes(h.Chance), 0, msg, 20, 4);
                Array.Copy(BitConverter.GetBytes(h.Attempts), 0, msg, 24, 4);
                var pos = h.Block.PositionComp.GetPosition();
                foreach (var p in MySession.Static.Players.GetOnlinePlayers())
                {
                    if (p == null || p.Character == null || p.Id.SteamId == 0) continue;
                    if (Vector3D.DistanceSquared(p.Character.PositionComp.GetPosition(), pos) > SendRadius * SendRadius) continue;
                    MyAPIGateway.Multiplayer.SendMessageTo(ModMessageId, msg, p.Id.SteamId);
                }
            }
            catch (Exception e) { Log.Debug(e, "GwHacking: client update failed."); }
        }

        public static void Say(long identity, string text)
        {
            try { MyVisualScriptLogicProvider.SendChatMessage(text, "Hacking", identity, "Red"); }
            catch (Exception e) { Log.Debug(e, "GwHacking chat failed."); }
        }

        private static string Name(MySlimBlock s)
        {
            var t = s.FatBlock as MyTerminalBlock;
            if (t != null && !string.IsNullOrEmpty(t.CustomName.ToString())) return t.CustomName.ToString();
            return s.BlockDefinition.DisplayNameText;
        }

        private static string Who(long identity)
        {
            var id = MySession.Static.Players.TryGetIdentity(identity);
            return id != null ? id.DisplayName : identity.ToString();
        }

        // ---------- reports ----------

        public string PlayerReport(long identity)
        {
            var mine = _snapshot.Where(h => h.Block != null && h.Block.OwnerId == identity).ToList();
            if (Blocked) return "Hacking is handled by the mod's own script right now.";
            if (mine.Count == 0) return "You own no hacking computers. Build one on (or connect it to) an enemy grid to take its blocks one by one. Their firewalls get hacked first.";
            var sb = new StringBuilder("Your hacking computers:\n");
            foreach (var h in mine)
                sb.Append("- ").Append(h.Block.CustomName).Append(" on ").Append(h.Block.CubeGrid.DisplayName).Append(": ").Append(h.Why)
                  .Append(h.State == HackState.Hacking ? " (attempt " + h.Attempts + ")" : "").Append(", taken ").Append(h.Taken).Append('\n');
            return sb.ToString().TrimEnd();
        }

        public string AdminStatus()
        {
            if (Blocked) return "GwHacking is OFF: " + BlockedWhy + ".";
            var c = _plugin.Config;
            var sb = new StringBuilder();
            sb.Append("GwHacking ").Append(c.Enabled ? "on" : "disabled in config").Append(". Hacking computers: ").Append(_snapshot.Count)
              .Append(", hacking now: ").Append(_snapshot.Count(h => h.State == HackState.Hacking || h.State == HackState.Success))
              .Append(", blocks taken since start: ").Append(TakenTotal).Append(".\n");
            foreach (var h in _snapshot.Where(x => x.State != HackState.Off || x.Why != "").Take(15))
                sb.Append("- ").Append(Who(h.Block.OwnerId)).Append(" '").Append(h.Block.CustomName).Append("' on ").Append(h.Block.CubeGrid.DisplayName).Append(": ").Append(h.Why).Append('\n');
            return sb.ToString().TrimEnd();
        }
    }
}
