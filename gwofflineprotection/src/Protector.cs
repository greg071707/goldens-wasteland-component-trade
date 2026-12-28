// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwOfflineProtection
{
    public class OffRec
    {
        public long GridId;
        public DateTime SinceUtc;
    }

    // Saved to Instance/GwOfflineProtection.state.json so a restart keeps "last seen" times
    // and still knows which blocks to switch back on.
    public class OpState
    {
        public Dictionary<long, DateTime> LastSeen = new Dictionary<long, DateTime>();
        public Dictionary<long, OffRec> Off = new Dictionary<long, OffRec>();
        // Grids we made indestructible/uneditable: grid id -> original flags (1 = was destructible, 2 = was editable).
        public Dictionary<long, int> Locked = new Dictionary<long, int>();
        // True once the old OfflineProtection.state.txt was taken over.
        public bool ImportedOld;
        // When each station was first seen (a new station only counts as a base after StationMinAgeHours).
        public Dictionary<long, DateTime> StationSeen = new Dictionary<long, DateTime>();
        public bool StationsSeeded;
        // One-time after taking over the old plugin: unlock any player grid it left indestructible/uneditable.
        public bool StrayUnlockPending;
    }

    public class Station
    {
        public MyCubeGrid Grid;
        public HashSet<long> Owners;
        public HashSet<long> Factions;
        public BoundingBoxD Box;
    }

    // One physically connected set of grids (a ship with its rotors/pistons/wheels, docked or locked parts).
    public class GroupInfo
    {
        public List<MyCubeGrid> Grids = new List<MyCubeGrid>();
        public MyCubeGrid Main;
        public HashSet<long> Owners = new HashSet<long>();
        public HashSet<long> Factions = new HashSet<long>();
        public bool Unowned;       // debris / nobody owns it / only NPCs own it: never protected
        public bool IsBase;        // contains a friendly station grid itself
        public bool Away;          // every owner (and faction mate) offline long enough
        public bool Eligible;      // is a base or within BaseRadiusMeters of one
        public bool InCombat;      // hit within CombatMinutes
        public bool Protect;
        public double BaseDistance = double.MaxValue;
        public string BaseName = "";

        public string Name { get { return Main == null ? "?" : (string.IsNullOrEmpty(Main.DisplayName) ? "Grid " + Main.EntityId : Main.DisplayName); } }
    }

    public class Protector
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private const string Prefix = "MyObjectBuilder_";
        private const string ChatAuthor = "Offline Protection";

        private static readonly HashSet<string> Automation = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TimerBlock", "MyProgrammableBlock", "ProgrammableBlock", "SensorBlock", "EventControllerBlock",
            "BasicMissionBlock", "PathRecorderBlock", "FlightMovementBlock", "DefensiveCombatBlock",
            "OffensiveCombatBlock", "TurretControlBlock"
        };
        private static readonly HashSet<string> Tools = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ShipWelder", "ShipGrinder", "Drill" };
        private static readonly HashSet<string> Production = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Refinery", "Assembler" };

        private readonly OfflineProtectionPlugin _plugin;
        private readonly string _statePath;
        private OpState _state = new OpState();
        private bool _dirty;

        // Read by the damage handler from other threads: always replaced, never changed in place.
        private volatile HashSet<long> _protected = new HashSet<long>();
        private volatile bool _testMode = true;
        private readonly ConcurrentDictionary<long, DateTime> _lastHit = new ConcurrentDictionary<long, DateTime>();

        private bool _handlerRegistered;
        private DateTime _loadedAt = DateTime.UtcNow;
        private DateTime _nextScan = DateTime.MaxValue;
        private HashSet<long> _onlineLastScan = new HashSet<long>();
        private bool _firstScan = true;

        public List<GroupInfo> LastGroups = new List<GroupInfo>();
        public DateTime LastScanUtc = DateTime.MinValue;

        public Protector(OfflineProtectionPlugin plugin, string statePath)
        {
            _plugin = plugin;
            _statePath = statePath;
            LoadState();
        }

        public void OnLoaded()
        {
            _loadedAt = DateTime.UtcNow;
            _firstScan = true;
            _nextScan = _loadedAt.AddSeconds(15);
            if (!_handlerRegistered)
            {
                MyAPIGateway.Session.DamageSystem.RegisterBeforeDamageHandler(0, BeforeDamage);
                _handlerRegistered = true; // damage handlers can't be removed; it checks the live set every hit
            }
        }

        public void OnUnloading()
        {
            _protected = new HashSet<long>();
            SaveState();
        }

        public void RequestScan() { _nextScan = DateTime.UtcNow; }

        private readonly System.Diagnostics.Stopwatch _scanWatch = new System.Diagnostics.Stopwatch();
        private int _slowScans;
        public double LastScanMs;

        private DateTime _nextLoginPoll = DateTime.MinValue;
        private readonly HashSet<long> _pollOnline = new HashSet<long>();

        public void Tick()
        {
            var now = DateTime.UtcNow;
            // Every 2 s: if someone just joined, check at once so their grids unlock and switch back on right away.
            if (now >= _nextLoginPoll && _nextScan != DateTime.MaxValue)
            {
                _nextLoginPoll = now.AddSeconds(2);
                bool joined = false;
                var cur = new HashSet<long>();
                foreach (var p in MySession.Static.Players.GetOnlinePlayers())
                    if (p != null && p.Identity != null) { cur.Add(p.Identity.IdentityId); if (!_pollOnline.Contains(p.Identity.IdentityId)) joined = true; }
                _pollOnline.Clear(); _pollOnline.UnionWith(cur);
                if (joined) _nextScan = now;
            }
            if (now < _nextScan) return;
            _nextScan = now.AddSeconds(Math.Max(5, _plugin.Config.ScanSeconds));
            _scanWatch.Restart();
            Scan(now);
            LastScanMs = _scanWatch.Elapsed.TotalMilliseconds;
            // The check runs on the game thread: say so when it takes long enough to be felt (first 20 times).
            if (LastScanMs > 50 && _slowScans < 20)
            {
                _slowScans++;
                Log.Warn("GwOfflineProtection: protection check took " + LastScanMs.ToString("0") + " ms (" + (LastGroups == null ? 0 : LastGroups.Count) + " grid groups).");
            }
        }

        // ---------- damage ----------

        private void BeforeDamage(object target, ref MyDamageInformation info)
        {
            long gridId = GridIdOf(target);
            if (gridId == 0) return;
            if (_protected.Contains(gridId))
            {
                if (!_testMode) info.Amount = 0f;
                return;
            }
            if (info.AttackerId != 0 && info.AttackerId != gridId && info.Type != MyDamageType.Deformation)
                _lastHit[gridId] = DateTime.UtcNow;
        }

        private static long GridIdOf(object target)
        {
            var slim = target as IMySlimBlock;
            if (slim != null) return slim.CubeGrid != null ? slim.CubeGrid.EntityId : 0;
            var block = target as IMyCubeBlock;
            if (block != null) return block.CubeGrid != null ? block.CubeGrid.EntityId : 0;
            var grid = target as IMyCubeGrid;
            if (grid != null) return grid.EntityId;
            return 0;
        }

        // ---------- the scan ----------

        private void Scan(DateTime now)
        {
            if (MySession.Static == null) return;
            var cfg = _plugin.Config;
            _testMode = cfg.TestMode;

            // Who is online.
            var online = new HashSet<long>();
            foreach (var p in MySession.Static.Players.GetOnlinePlayers())
            {
                if (p == null || p.Identity == null) continue;
                online.Add(p.Identity.IdentityId);
                _state.LastSeen[p.Identity.IdentityId] = now;
                _dirty = true;
            }
            var justJoined = _firstScan ? new List<long>() : online.Where(id => !_onlineLastScan.Contains(id)).ToList();
            _onlineLastScan = online;
            _firstScan = false;

            // All grids, and the stations that count as bases.
            var all = new List<MyCubeGrid>();
            foreach (var e in MyEntities.GetEntities().ToList())
            {
                var g = e as MyCubeGrid;
                if (g == null || g.Closed || g.MarkedForClose || g.IsPreview) continue;
                all.Add(g);
            }
            var stations = new List<Station>();
            var stationIds = new Dictionary<long, Station>();
            foreach (var g in all)
            {
                if (!g.IsStatic || g.BlocksCount < cfg.MinStationBlocks) continue;
                if (WheelStowHeld(g.EntityId)) continue; // a parked vehicle GwWheelStow made static is not a base
                DateTime first;
                if (!_state.StationSeen.TryGetValue(g.EntityId, out first))
                {
                    // Bases that already exist when the plugin is first installed count straight away.
                    first = _state.StationsSeeded ? now : DateTime.MinValue;
                    _state.StationSeen[g.EntityId] = first;
                    _dirty = true;
                }
                if (first != DateTime.MinValue && (now - first).TotalHours < cfg.StationMinAgeHours) continue;
                var owners = RealOwners(g);
                if (owners.Count == 0) continue;
                var s = new Station { Grid = g, Owners = owners, Factions = FactionsOf(owners), Box = g.PositionComp.WorldAABB };
                stations.Add(s);
                stationIds[g.EntityId] = s;
            }

            // Evaluate each connected group.
            var visited = new HashSet<long>();
            var groups = new List<GroupInfo>();
            var wasProtected = _protected;
            var awayCache = new Dictionary<long, bool>();
            foreach (var g in all)
            {
                if (visited.Contains(g.EntityId)) continue;
                var gi = new GroupInfo();
                foreach (var n in GroupOf(g))
                {
                    if (n == null || n.Closed || !visited.Add(n.EntityId)) continue;
                    gi.Grids.Add(n);
                }
                if (gi.Grids.Count == 0) continue;
                Evaluate(gi, stations, stationIds, online, awayCache, wasProtected, now, cfg);
                groups.Add(gi);
            }

            var newProtected = new HashSet<long>();
            foreach (var gi in groups)
                if (gi.Protect)
                    foreach (var n in gi.Grids) newProtected.Add(n.EntityId);

            // Switch blocks off on protected grids (and keep them off), back on when an owner is back.
            int switchedOff = 0, switchedOn = 0;
            int locked = 0, unlocked = 0;
            if (!cfg.TestMode)
                foreach (var gi in groups)
                    if (gi.Protect)
                    {
                        switchedOff += HoldOff(gi, now, cfg);
                        foreach (var n in gi.Grids) if (Lock(n)) locked++;
                    }
            // Any grid we (or the old plugin) locked that is no longer protected becomes destructible again.
            // Far-away ships and debris locked by the old plugin are freed here on the first check.
            if (_state.Locked.Count > 0)
            {
                var keep = cfg.TestMode ? new HashSet<long>() : newProtected;
                foreach (var kv in _state.Locked.ToList())
                {
                    if (keep.Contains(kv.Key)) continue;
                    var g = MyEntities.GetEntityById(kv.Key) as MyCubeGrid;
                    if (g == null)
                    {
                        continue; // not loaded right now, or gone

                    }
                    if (cfg.TestMode) continue; // the old plugin may still own these locks
                    Unlock(g, kv.Value);
                    _state.Locked.Remove(kv.Key);
                    _dirty = true;
                    unlocked++;
                }
            }
            var backGrids = new HashSet<long>();
            foreach (var gi in groups)
                if (!gi.Away)
                    foreach (var n in gi.Grids) backGrids.Add(n.EntityId);
            switchedOn = Restore(backGrids, now);

            int gained = newProtected.Count(id => !wasProtected.Contains(id));
            int lost = wasProtected.Count(id => !newProtected.Contains(id));
            if (!_state.StationsSeeded) { _state.StationsSeeded = true; _dirty = true; }
            if (!cfg.TestMode) GuardOwnership(groups);
            if (!cfg.TestMode && _state.StrayUnlockPending)
            {
                int stray = 0;
                foreach (var gi in groups)
                {
                    if (gi.Unowned || gi.Protect) continue;
                    foreach (var n in gi.Grids)
                        if (!n.DestructibleBlocks || !n.Editable) { n.DestructibleBlocks = true; n.Editable = true; _state.Locked.Remove(n.EntityId); stray++; }
                }
                _state.StrayUnlockPending = false;
                _dirty = true;
                Log.Info("GwOfflineProtection: unlocked " + stray + " player grids the old plugin had left locked.");
            }
            _protected = newProtected;
            LastGroups = groups;
            LastScanUtc = now;

            if (gained > 0 || lost > 0 || switchedOff > 0 || switchedOn > 0 || locked > 0 || unlocked > 0)
            {
                int outside = groups.Count(x => x.Away && !x.Unowned && !x.Eligible);
                Log.Info((cfg.TestMode ? "TEST (nothing protected): would protect " : "Protected ") + newProtected.Count +
                         " grids (+" + gained + " -" + lost + "). Offline grids outside base range: " + outside +
                         ". Blocks off +" + switchedOff + ", back on +" + switchedOn + ", held off " + _state.Off.Count +
                         ". Grids locked +" + locked + ", unlocked +" + unlocked + ".");
            }

            // Old lastHit entries.
            var cutoff = now.AddMinutes(-Math.Max(1, cfg.CombatMinutes) * 2);
            foreach (var kv in _lastHit.ToList())
                if (kv.Value < cutoff) { DateTime x; _lastHit.TryRemove(kv.Key, out x); }

            if (cfg.LoginReport)
                foreach (var id in justJoined) TellAtLogin(id, groups, cfg);

            if (_dirty) SaveState();
        }

        private void Evaluate(GroupInfo gi, List<Station> stations, Dictionary<long, Station> stationIds, HashSet<long> online,
                              Dictionary<long, bool> awayCache, HashSet<long> wasProtected, DateTime now, OpConfig cfg)
        {
            gi.Main = gi.Grids.OrderByDescending(x => x.BlocksCount).First();
            foreach (var n in gi.Grids)
                foreach (var o in RealOwners(n)) gi.Owners.Add(o);
            if (gi.Owners.Count == 0) { gi.Unowned = true; return; }
            gi.Factions = FactionsOf(gi.Owners);

            gi.Away = gi.Owners.All(o => IsAway(o, online, awayCache, now, cfg));

            // Friendly base: a station of the same owner, or (FactionShares) of the same faction.
            foreach (var n in gi.Grids)
            {
                Station own;
                if (stationIds.TryGetValue(n.EntityId, out own) && Friendly(own, gi, cfg))
                {
                    gi.IsBase = true;
                    gi.BaseDistance = 0;
                    gi.BaseName = n.DisplayName ?? "";
                    break;
                }
            }
            if (!gi.IsBase)
            {
                foreach (var s in stations)
                {
                    if (!Friendly(s, gi, cfg)) continue;
                    foreach (var n in gi.Grids)
                    {
                        double d = BoxDistance(s.Box, n.PositionComp.WorldAABB.Center);
                        if (d < gi.BaseDistance) { gi.BaseDistance = d; gi.BaseName = s.Grid.DisplayName ?? ""; }
                    }
                }
            }
            gi.Eligible = gi.BaseDistance <= cfg.BaseRadiusMeters;

            DateTime hit;
            var combatCut = now.AddMinutes(-Math.Max(0, cfg.CombatMinutes));
            gi.InCombat = gi.Grids.Any(n => _lastHit.TryGetValue(n.EntityId, out hit) && hit > combatCut);
            bool already = gi.Grids.Any(n => wasProtected.Contains(n.EntityId));

            gi.Protect = gi.Away && gi.Eligible && (already || !gi.InCombat);
        }

        private bool IsAway(long owner, HashSet<long> online, Dictionary<long, bool> cache, DateTime now, OpConfig cfg)
        {
            bool r;
            if (cache.TryGetValue(owner, out r)) return r;
            r = PersonAway(owner, online, now, cfg);
            if (r && cfg.FactionShares)
            {
                var f = MySession.Static.Factions.TryGetPlayerFaction(owner);
                if (f != null)
                    foreach (var m in f.Members)
                        if (m.Key != owner && !MySession.Static.Players.IdentityIsNpc(m.Key) && !PersonAway(m.Key, online, now, cfg)) { r = false; break; }
            }
            cache[owner] = r;
            return r;
        }

        private bool PersonAway(long id, HashSet<long> online, DateTime now, OpConfig cfg)
        {
            if (online.Contains(id)) return false;
            DateTime seen;
            if (!_state.LastSeen.TryGetValue(id, out seen)) seen = _loadedAt;
            // Restart/crash grace: anyone seen in the hour before this start counts as "just left" at the start,
            // so a restart doesn't protect, lock and switch off the bases of players who are about to reconnect.
            else if (seen < _loadedAt && (_loadedAt - seen).TotalMinutes <= cfg.RestartGraceMinutes) seen = _loadedAt;
            return (now - seen).TotalMinutes >= cfg.OfflineMinutes;
        }

        private static bool Friendly(Station s, GroupInfo gi, OpConfig cfg)
        {
            if (s.Owners.Overlaps(gi.Owners)) return true;
            return cfg.FactionShares && s.Factions.Overlaps(gi.Factions);
        }

        private static double BoxDistance(BoundingBoxD box, Vector3D p)
        {
            var c = Vector3D.Clamp(p, box.Min, box.Max);
            return Vector3D.Distance(c, p);
        }

        private static HashSet<long> RealOwners(MyCubeGrid g)
        {
            var r = new HashSet<long>();
            if (g.BigOwners == null) return r;
            foreach (var o in g.BigOwners)
                if (o != 0 && !MySession.Static.Players.IdentityIsNpc(o)) r.Add(o);
            return r;
        }

        private static HashSet<long> FactionsOf(IEnumerable<long> owners)
        {
            var r = new HashSet<long>();
            foreach (var o in owners)
            {
                var f = MySession.Static.Factions.TryGetPlayerFaction(o);
                if (f != null) r.Add(f.FactionId);
            }
            return r;
        }

        private static IEnumerable<MyCubeGrid> GroupOf(MyCubeGrid g)
        {
            // Mechanical = rotors, hinges, pistons, suspensions. Connectors and landing gear do NOT join groups,
            // so nobody can dock or lock onto a protected grid to break its protection.
            var grp = MyCubeGridGroups.Static.Mechanical.GetGroup(g);
            if (grp == null) return new[] { g };
            var list = new List<MyCubeGrid>();
            foreach (var node in grp.Nodes) list.Add(node.NodeData);
            if (!list.Contains(g)) list.Add(g);
            return list;
        }

        // ---------- blocks ----------

        public static bool ShouldSwitchOff(MyFunctionalBlock b, OpConfig cfg)
        {
            var type = b.BlockDefinition.Id.TypeId.ToString();
            if (type.StartsWith(Prefix, StringComparison.Ordinal)) type = type.Substring(Prefix.Length);
            if (type.Equals("SurvivalKit", StringComparison.OrdinalIgnoreCase)) return false;
            if (cfg.KeepWeaponsOn && (b is Sandbox.ModAPI.Ingame.IMyUserControllableGun ||
                type.Equals("Searchlight", StringComparison.OrdinalIgnoreCase))) return false;
            if (cfg.OffAllExceptKeepOn)
            {
                if (cfg.KeepOnTypes != null)
                    foreach (var k in cfg.KeepOnTypes)
                        if (!string.IsNullOrWhiteSpace(k) && type.IndexOf(k.Trim(), StringComparison.OrdinalIgnoreCase) >= 0) return false;
                return true;
            }
            if (cfg.OffWeapons && b is Sandbox.ModAPI.Ingame.IMyUserControllableGun) return true;
            if (cfg.OffAutomation && Automation.Contains(type)) return true;
            if (cfg.OffShipTools && Tools.Contains(type)) return true;
            if (cfg.OffProduction && Production.Contains(type)) return true;
            if (cfg.OffProjectors && type.Equals("Projector", StringComparison.OrdinalIgnoreCase)) return true;
            if (cfg.ExtraOffTypes != null && cfg.ExtraOffTypes.Count > 0)
            {
                var sub = b.BlockDefinition.Id.SubtypeName ?? "";
                var both = type + "/" + sub;
                foreach (var raw in cfg.ExtraOffTypes)
                {
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    var e = raw.Trim();
                    if (e.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) e = e.Substring(Prefix.Length);
                    if (e.Equals(type, StringComparison.OrdinalIgnoreCase) || e.Equals(both, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            return false;
        }

        // What happens to a block type on a protected grid. It depends only on the block's definition and class, so it is
        // worked out once per type (per loaded config) instead of with string compares on every block every scan.
        private const byte KeepOn = 0, OffNoRestore = 1, OffRestore = 2;
        private readonly Dictionary<MyDefinitionId, byte> _typeDecision = new Dictionary<MyDefinitionId, byte>();
        private OpConfig _decisionCfg;

        private byte Decide(MyFunctionalBlock b, OpConfig cfg)
        {
            if (!ReferenceEquals(cfg, _decisionCfg)) { _typeDecision.Clear(); _decisionCfg = cfg; }
            var id = b.BlockDefinition.Id;
            byte d;
            if (_typeDecision.TryGetValue(id, out d)) return d;
            d = MatchesType(b, cfg.OffNoRestoreTypes) ? OffNoRestore : ShouldSwitchOff(b, cfg) ? OffRestore : KeepOn;
            _typeDecision[id] = d;
            return d;
        }

        private int HoldOff(GroupInfo gi, DateTime now, OpConfig cfg)
        {
            int n = 0;
            foreach (var g in gi.Grids)
                foreach (var fat in g.GetFatBlocks())
                {
                    var b = fat as MyFunctionalBlock;
                    if (b == null || !b.Enabled) continue;
                    var d = Decide(b, cfg);
                    if (d == OffNoRestore)
                    {
                        // e.g. ore detectors: switched off and NOT switched back on at login.
                        b.Enabled = false;
                        n++;
                        continue;
                    }
                    if (d != OffRestore) continue;
                    b.Enabled = false;
                    if (!_state.Off.ContainsKey(b.EntityId))
                        _state.Off[b.EntityId] = new OffRec { GridId = g.EntityId, SinceUtc = now };
                    _dirty = true;
                    n++;
                }
            return n;
        }

        private static bool MatchesType(MyFunctionalBlock b, List<string> list)
        {
            if (list == null || list.Count == 0) return false;
            var type = b.BlockDefinition.Id.TypeId.ToString();
            if (type.StartsWith(Prefix, StringComparison.Ordinal)) type = type.Substring(Prefix.Length);
            var both = type + "/" + (b.BlockDefinition.Id.SubtypeName ?? "");
            foreach (var raw in list)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var e = raw.Trim();
                if (e.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) e = e.Substring(Prefix.Length);
                if (e.Equals(type, StringComparison.OrdinalIgnoreCase) || e.Equals(both, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // Anti-hacking: remembers who owned each block of a protected grid. If a block changes to an owner
        // outside the grid's owners/faction while protected (hacking computer, ownership tricks), it is given back.
        private Dictionary<long, long> _ownerSnap = new Dictionary<long, long>();
        public int OwnershipReverts;

        private void GuardOwnership(List<GroupInfo> groups)
        {
            var next = new Dictionary<long, long>();
            foreach (var gi in groups)
            {
                if (!gi.Protect) continue;
                foreach (var g in gi.Grids)
                    foreach (var fat in g.GetFatBlocks())
                    {
                        var b = fat as MyCubeBlock;
                        if (b == null || b.IDModule == null) continue;
                        long was;
                        if (!_ownerSnap.TryGetValue(b.EntityId, out was)) { next[b.EntityId] = b.OwnerId; continue; }
                        if (b.OwnerId != was && !gi.Owners.Contains(b.OwnerId) && !SameFaction(b.OwnerId, gi))
                        {
                            Log.Warn("GwOfflineProtection: block " + b.EntityId + " on protected grid '" + g.DisplayName +
                                     "' changed owner to " + b.OwnerId + " while protected; giving it back to " + was + ".");
                            b.ChangeBlockOwnerRequest(was, b.IDModule.ShareMode);
                            OwnershipReverts++;
                        }
                        next[b.EntityId] = was;
                    }
            }
            _ownerSnap = next;
        }

        private static bool SameFaction(long id, GroupInfo gi)
        {
            if (id == 0) return false;
            var f = MySession.Static.Factions.TryGetPlayerFaction(id);
            return f != null && gi.Factions.Contains(f.FactionId);
        }

        // GwWheelStow (optional): public static bool GwWheelStow.WheelStowPlugin.IsHeld(long gridId), game thread only.
        private System.Reflection.MethodInfo _isHeld;
        private DateTime _nextHeldLookup = DateTime.MinValue;

        private bool WheelStowHeld(long gridId)
        {
            if (_isHeld == null)
            {
                if (DateTime.UtcNow < _nextHeldLookup) return false;
                _nextHeldLookup = DateTime.UtcNow.AddMinutes(5);
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = asm.GetType("GwWheelStow.WheelStowPlugin", false);
                    var m = t == null ? null : t.GetMethod("IsHeld", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(long) }, null);
                    if (m != null && m.ReturnType == typeof(bool)) { _isHeld = m; Log.Info("GwOfflineProtection: GwWheelStow found; parked vehicles it holds never count as bases."); break; }
                }
                if (_isHeld == null) return false;
            }
            try { return (bool)_isHeld.Invoke(null, new object[] { gridId }); }
            catch { return false; }
        }

        // For other plugins (hacking): true while this grid is offline-protected.
        public bool IsProtected(long gridId) { return !_plugin.Config.TestMode && _protected.Contains(gridId); }

        // Switch back on recorded blocks that now sit on a grid whose owner is back.
        // Looks the block up by id, so splits/merges since then don't matter.
        private int Restore(HashSet<long> backGrids, DateTime now)
        {
            if (_state.Off.Count == 0) return 0;
            int n = 0;
            foreach (var kv in _state.Off.ToList())
            {
                var b = MyEntities.GetEntityById(kv.Key) as MyFunctionalBlock;
                if (b == null || b.CubeGrid == null)
                {
                    // Block gone (destroyed or ground). Keep the record a while in case its grid is just not loaded.
                    if ((now - kv.Value.SinceUtc).TotalDays > 30) { _state.Off.Remove(kv.Key); _dirty = true; }
                    continue;
                }
                if (!backGrids.Contains(b.CubeGrid.EntityId)) continue;
                if (!b.Enabled) b.Enabled = true;
                _state.Off.Remove(kv.Key);
                _dirty = true;
                n++;
            }
            return n;
        }

        private bool Lock(MyCubeGrid g)
        {
            if (_state.Locked.ContainsKey(g.EntityId)) { g.DestructibleBlocks = false; g.Editable = false; return false; }
            int flags = (g.DestructibleBlocks ? 1 : 0) | (g.Editable ? 2 : 0);
            g.DestructibleBlocks = false;
            g.Editable = false;
            _state.Locked[g.EntityId] = flags;
            _dirty = true;
            return true;
        }

        private static void Unlock(MyCubeGrid g, int flags)
        {
            g.DestructibleBlocks = (flags & 1) != 0;
            g.Editable = (flags & 2) != 0;
        }

        // Takes over the old OfflineProtection plugin's Instance/OfflineProtection.state.txt once:
        // "seen p<identity> <ticks>", "off <blockId>", "lock <gridId> <flags>". The old file is left untouched.
        public string ImportOld(string path, bool force)
        {
            if (_state.ImportedOld && !force) return "already imported";
            if (!File.Exists(path)) return "no old state file";
            int seen = 0, off = 0, locks = 0;
            foreach (var raw in File.ReadAllLines(path))
            {
                var parts = raw.Trim().Split(' ');
                long a; long b; int f;
                if (parts.Length == 3 && parts[0] == "seen" && parts[1].StartsWith("p") &&
                    long.TryParse(parts[1].Substring(1), out a) && long.TryParse(parts[2], out b))
                {
                    var t = new DateTime(b, DateTimeKind.Utc);
                    DateTime cur;
                    if (!_state.LastSeen.TryGetValue(a, out cur) || cur < t) { _state.LastSeen[a] = t; seen++; }
                }
                else if (parts.Length == 2 && parts[0] == "off" && long.TryParse(parts[1], out a))
                {
                    if (!_state.Off.ContainsKey(a)) { _state.Off[a] = new OffRec { GridId = 0, SinceUtc = DateTime.UtcNow }; off++; }
                }
                else if (parts.Length == 3 && parts[0] == "lock" && long.TryParse(parts[1], out a) && int.TryParse(parts[2], out f))
                {
                    if (!_state.Locked.ContainsKey(a)) { _state.Locked[a] = f; locks++; }
                }
            }
            _state.ImportedOld = true;
            _state.StrayUnlockPending = true;
            _dirty = true;
            SaveState();
            return "imported " + seen + " last-seen times, " + off + " switched-off blocks, " + locks + " locked grids";
        }

        // Admin: switch every block we switched off back on and forget them (for removing the plugin).
        public int RestoreAll()
        {
            int n = 0;
            foreach (var kv in _state.Off.ToList())
            {
                var b = MyEntities.GetEntityById(kv.Key) as MyFunctionalBlock;
                if (b != null && !b.Enabled) { b.Enabled = true; n++; }
                _state.Off.Remove(kv.Key);
            }
            foreach (var kv in _state.Locked.ToList())
            {
                var g = MyEntities.GetEntityById(kv.Key) as MyCubeGrid;
                if (g != null) Unlock(g, kv.Value);
                _state.Locked.Remove(kv.Key);
            }
            _protected = new HashSet<long>();
            _dirty = true;
            SaveState();
            return n;
        }

        public int HeldOffCount { get { return _state.Off.Count; } }

        // ---------- messages ----------

        public static string Km(double m)
        {
            if (m == double.MaxValue) return "none";
            return m < 1000 ? ((int)m) + " m" : (m / 1000.0).ToString("0.0") + " km";
        }

        private void TellAtLogin(long id, List<GroupInfo> groups, OpConfig cfg)
        {
            var mine = groups.Where(g => !g.Unowned && g.Owners.Contains(id)).ToList();
            var outside = mine.Where(g => !g.Eligible).ToList();
            if (outside.Count == 0) return;
            var names = string.Join(", ", outside.OrderByDescending(g => g.Main.BlocksCount).Take(5).Select(g => g.Name));
            if (outside.Count > 5) names += " and " + (outside.Count - 5) + " more";
            var msg = outside.Count + " of your grids are more than " + Km(cfg.BaseRadiusMeters) +
                      " from a friendly base, so they get NO protection while you're offline: " + names +
                      ". Park them near your base. Type !protection to check.";
            MyVisualScriptLogicProvider.SendChatMessage(msg, ChatAuthor, id, "Red");
        }

        public string PlayerReport(long id)
        {
            var cfg = _plugin.Config;
            if (LastScanUtc == DateTime.MinValue) return "Offline protection hasn't checked the world yet. Try again in a minute.";
            var mine = LastGroups.Where(g => !g.Unowned && g.Owners.Contains(id))
                                 .OrderBy(g => g.Eligible).ThenByDescending(g => g.Main.BlocksCount).ToList();
            if (mine.Count == 0) return "You don't own any grids.";
            var sb = new StringBuilder();
            sb.Append("Offline protection: only grids within ").Append(Km(cfg.BaseRadiusMeters))
              .Append(" of a friendly base (a station with ").Append(cfg.MinStationBlocks).Append("+ blocks) are protected ")
              .Append(cfg.OfflineMinutes).Append(" min after you").Append(cfg.FactionShares ? " and your faction" : "").Append(" log off.\n");
            int shown = 0;
            foreach (var g in mine)
            {
                if (shown++ >= 15) { sb.Append("...and ").Append(mine.Count - 15).Append(" more\n"); break; }
                if (g.IsBase) sb.Append("[SAFE] ").Append(g.Name).Append(": base\n");
                else if (g.Eligible) sb.Append("[SAFE] ").Append(g.Name).Append(": ").Append(Km(g.BaseDistance)).Append(" from ").Append(g.BaseName).Append('\n');
                else if (g.BaseDistance == double.MaxValue) sb.Append("[NOT PROTECTED] ").Append(g.Name).Append(": you have no friendly base\n");
                else sb.Append("[NOT PROTECTED] ").Append(g.Name).Append(": ").Append(Km(g.BaseDistance)).Append(" from ").Append(g.BaseName).Append('\n');
            }
            return sb.ToString().TrimEnd();
        }

        public string AdminStatus()
        {
            var cfg = _plugin.Config;
            var gs = LastGroups;
            int prot = gs.Count(g => g.Protect);
            int outside = gs.Count(g => g.Away && !g.Unowned && !g.Eligible);
            int combat = gs.Count(g => g.Away && g.Eligible && !g.Protect && g.InCombat);
            int unowned = gs.Count(g => g.Unowned);
            return (cfg.TestMode ? "TEST MODE (nothing is protected or switched off). " : "") +
                   "Groups: " + gs.Count + ". " + (cfg.TestMode ? "Would protect: " : "Protected: ") + prot +
                   ". Offline but outside " + Km(cfg.BaseRadiusMeters) + " of a base (no protection): " + outside +
                   ". Waiting out combat: " + combat + ". Unowned debris: " + unowned +
                   ". Blocks held off: " + _state.Off.Count + ". Last check " + (LastScanUtc == DateTime.MinValue ? "never" : ((int)(DateTime.UtcNow - LastScanUtc).TotalSeconds) + " s ago, took " + LastScanMs.ToString("0") + " ms") + ".";
        }

        private static string OwnerLabel(long id)
        {
            var f = MySession.Static.Factions.TryGetPlayerFaction(id);
            if (f != null) return "[" + f.Tag + "] " + f.Name;
            var ident = MySession.Static.Players.TryGetIdentity(id);
            return ident != null ? ident.DisplayName : "Player " + id;
        }

        private static string LabelOf(GroupInfo g)
        {
            var names = new SortedSet<string>(g.Owners.Select(OwnerLabel));
            return string.Join(", ", names);
        }

        // !unprotected: who has a base that is NOT offline-protected right now.
        public string UnprotectedReport()
        {
            if (LastScanUtc == DateTime.MinValue) return "Not checked yet. Try again in a minute.";
            var labels = new SortedDictionary<string, int>();
            foreach (var g in LastGroups)
            {
                if (g.Unowned || !g.IsBase || g.Protect) continue;
                var l = LabelOf(g);
                int c; labels.TryGetValue(l, out c); labels[l] = c + 1;
            }
            if (labels.Count == 0) return "Every base is offline-protected right now.";
            var sb = new StringBuilder("Bases NOT protected right now (owner online, just logged off, or recently in a fight):\n");
            int i = 0;
            foreach (var kv in labels)
            {
                if (i++ >= 25) { sb.Append("...and ").Append(labels.Count - 25).Append(" more\n"); break; }
                sb.Append(kv.Key).Append(": ").Append(kv.Value).Append(" base grid(s)\n");
            }
            return sb.ToString().TrimEnd();
        }

        // !protect list (admin): who is protected right now.
        public string ProtectedList()
        {
            if (LastScanUtc == DateTime.MinValue) return "Not checked yet. Try again in a minute.";
            var labels = new SortedDictionary<string, int>();
            foreach (var g in LastGroups)
            {
                if (!g.Protect) continue;
                var l = LabelOf(g);
                int c; labels.TryGetValue(l, out c); labels[l] = c + g.Grids.Count;
            }
            if (labels.Count == 0) return "Nobody is offline-protected right now." + (_plugin.Config.TestMode ? " (TEST MODE)" : "");
            var sb = new StringBuilder((_plugin.Config.TestMode ? "TEST MODE, would protect: " : "Protected: ") + labels.Count + " owners\n");
            int i = 0;
            foreach (var kv in labels)
            {
                if (i++ >= 40) { sb.Append("...and ").Append(labels.Count - 40).Append(" more\n"); break; }
                sb.Append(kv.Key).Append(": ").Append(kv.Value).Append(" grid(s)\n");
            }
            return sb.ToString().TrimEnd();
        }

        // ---------- state ----------

        private void LoadState()
        {
            try
            {
                if (File.Exists(_statePath))
                    _state = JsonConvert.DeserializeObject<OpState>(File.ReadAllText(_statePath)) ?? new OpState();
            }
            catch (Exception e) { Log.Warn(e, "GwOfflineProtection could not read its state file; starting fresh."); _state = new OpState(); }
            if (_state.LastSeen == null) _state.LastSeen = new Dictionary<long, DateTime>();
            if (_state.Off == null) _state.Off = new Dictionary<long, OffRec>();
            if (_state.Locked == null) _state.Locked = new Dictionary<long, int>();
            if (_state.StationSeen == null) _state.StationSeen = new Dictionary<long, DateTime>();
        }

        private void SaveState()
        {
            try
            {
                var tmp = _statePath + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(_state));
                if (File.Exists(_statePath)) File.Delete(_statePath);
                File.Move(tmp, _statePath);
                _dirty = false;
            }
            catch (Exception e) { Log.Warn(e, "GwOfflineProtection could not save its state."); }
        }
    }
}
