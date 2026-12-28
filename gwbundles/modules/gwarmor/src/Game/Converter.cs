// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GwArmor.Core;
using Newtonsoft.Json.Linq;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace GwArmor.Game
{
    /// <summary>
    /// Finds the grid a player looks at, checks it may be converted, takes / gives back components, and swaps the
    /// armor by rebuilding the grid group from its object builder (same entity ids, same positions, colors, skins,
    /// owners, inventories and block settings; only the armor subtypes change).
    ///
    /// Why a rebuild: the game has no "change this block's type in place". Removing and placing armor block by
    /// block can split a grid in two halfway through, so the whole group is saved, edited and spawned back at once.
    /// </summary>
    public class Converter
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();

        readonly ArmorPlugin m_plugin;
        Job m_job; // one rebuild at a time

        public Converter(ArmorPlugin plugin) { m_plugin = plugin; }

        ArmorConfig Cfg { get { return m_plugin.Config; } }

        public bool Busy { get { return m_job != null; } }

        // ------------------------------------------------------------------ target + checks

        /// <summary>The grid the player's character looks at (or sits in), or null with a reason.</summary>
        public MyCubeGrid LookedAt(IMyPlayer player, out string why)
        {
            why = null;
            var ch = player.Character;
            if (ch == null || ch.IsDead) { why = "You need to be in game and alive."; return null; }

            var controlled = player.Controller != null && player.Controller.ControlledEntity != null ? player.Controller.ControlledEntity.Entity as IMyCubeBlock : null;
            if (controlled != null) return controlled.CubeGrid as MyCubeGrid;

            var head = ch.GetHeadMatrix(false, true);
            var from = head.Translation;
            var to = from + head.Forward * Cfg.LookRange;
            var hits = new List<IHitInfo>();
            MyAPIGateway.Physics.CastRay(from, to, hits);
            foreach (var h in hits)
            {
                if (h.HitEntity == null) continue;
                var top = h.HitEntity.GetTopMostParent();
                if (top == ch) continue;
                var grid = top as MyCubeGrid;
                if (grid != null && !grid.IsPreview && grid.Physics != null) return grid;
            }
            why = "Look at the base or vehicle you want to change (within " + (int)Cfg.LookRange + " m) and try again.";
            return null;
        }

        public static List<MyCubeGrid> Group(MyCubeGrid grid, GridLinkTypeEnum type)
        {
            var nodes = MyCubeGridGroups.Static.GetGroups(type).GetGroupNodes(grid);
            return nodes != null && nodes.Count > 0 ? nodes.ToList() : new List<MyCubeGrid> { grid };
        }

        /// <summary>The main grid of the group (most blocks) for names and ownership.</summary>
        public static MyCubeGrid Main(List<MyCubeGrid> group)
        {
            return group.OrderByDescending(g => g.BlocksCount).First();
        }

        bool PvpLockdownOn()
        {
            if (!Cfg.BlockDuringPvpLockdown) return false;
            try
            {
                var path = Path.Combine(m_plugin.Storage, "GwCleanupPvp.json");
                if (!File.Exists(path)) return false;
                var j = JObject.Parse(File.ReadAllText(path));
                return j.Value<bool?>("Active") ?? false;
            }
            catch (Exception) { return false; }
        }

        static bool IsOwnerSide(long ownerId, long playerId, bool factionToo)
        {
            if (ownerId == playerId) return true;
            if (!factionToo) return false;
            var f = MySession.Static.Factions.TryGetPlayerFaction(ownerId);
            return f != null && f.IsMember(playerId);
        }

        /// <summary>Everything that must be true before a quote or a conversion. Returns the problem, or null.</summary>
        public string Check(IMyPlayer player, List<MyCubeGrid> group, bool admin)
        {
            var main = Main(group);
            if (Busy) return "Another conversion is running. Try again in a few seconds.";
            if (PvpLockdownOn()) return "Armor changes are paused during the PvP lockdown.";

            if (!admin)
            {
                var owners = main.BigOwners;
                if (owners == null || owners.Count == 0) return "'" + main.DisplayName + "' has no owner. Take ownership first.";
                if (!owners.Where(o => o != 0).All(o => IsOwnerSide(o, player.IdentityId, Cfg.FactionMayConvert)))  // every main owner, so a hacked block can't unlock an enemy base
                    return Cfg.FactionMayConvert ? "Only the owner of '" + main.DisplayName + "' or their faction can change its armor." : "Only the owner of '" + main.DisplayName + "' can change its armor.";
            }

            var physical = Group(main, GridLinkTypeEnum.Physical);
            if (physical.Count > group.Count)
            {
                var extra = physical.Where(g => !group.Contains(g)).Select(g => g.DisplayName).Distinct().Take(5);
                return "Undock first: these are docked or locked to it (connector or landing gear): " + string.Join(", ", extra) + ".";
            }

            int blocks = group.Sum(g => g.BlocksCount);
            if (blocks > Cfg.MaxBlocksInGroup) return "'" + main.DisplayName + "' has " + blocks.ToString("N0") + " blocks; the limit is " + Cfg.MaxBlocksInGroup.ToString("N0") + ". Ask an admin.";

            foreach (var g in group)
            {
                if (g.IsPreview || g.Physics == null || g.Closed || g.MarkedForClose) return "That grid can't be changed right now.";
                if (!g.IsStatic && g.Physics.LinearVelocity.Length() > Cfg.MaxSpeed) return "Stop the vehicle first (it must be standing still).";
            }

            // nobody may sit in or control any block of the group (cockpits, cryo pods, turrets, remote control)
            var ids = new HashSet<long>(group.Select(g => g.EntityId));
            foreach (var g in group)
                foreach (var c in g.GetFatBlocks<MyCockpit>())
                    if (c.Pilot != null) return "Everyone must leave the seats and cryo pods first (" + (c.CustomName != null ? c.CustomName.ToString() : "a seat") + " is in use).";
            var players = new List<IMyPlayer>();
            GwBundles.Core.GwShared.GetPlayers(players);
            foreach (var p in players)
            {
                var blk = p.Controller != null && p.Controller.ControlledEntity != null ? p.Controller.ControlledEntity.Entity as IMyCubeBlock : null;
                if (blk != null && blk.CubeGrid != null && ids.Contains(blk.CubeGrid.EntityId)) return p.DisplayName + " is controlling a block on it. Everyone must let go first.";
            }
            return null;
        }

        // ------------------------------------------------------------------ plan + inventories

        public Plan PlanFor(List<MyCubeGrid> group, string tier)
        {
            var cat = m_plugin.GetCatalog();
            var blocks = new List<GridBlock>();
            foreach (var g in group)
                foreach (var b in g.GetBlocks())
                    blocks.Add(new GridBlock(Defs.Id(b.BlockDefinition.Id), b.IsFullIntegrity && b.BuildLevelRatio >= 1f));
            return Planner.Build(cat, blocks, tier, Cfg.RefundPercent);
        }

        /// <summary>Inventories of the group's blocks that the player may use, cargo containers first.</summary>
        public static List<MyInventory> Inventories(List<MyCubeGrid> group, long identityId)
        {
            var cargo = new List<MyInventory>();
            var other = new List<MyInventory>();
            foreach (var g in group)
                foreach (var b in g.GetFatBlocks())
                {
                    if (b.InventoryCount == 0) continue;
                    var t = b as MyTerminalBlock;
                    if (t == null || !t.HasPlayerAccess(identityId)) continue;
                    for (int i = 0; i < b.InventoryCount; i++)
                    {
                        var inv = MyEntityExtensions.GetInventory(b, i);
                        if (inv == null) continue;
                        if (b is MyCargoContainer) cargo.Add(inv); else other.Add(inv);
                    }
                }
            cargo.AddRange(other);
            return cargo;
        }

        static MyDefinitionId Comp(string subtype) { return new MyDefinitionId(typeof(MyObjectBuilder_Component), subtype); }

        public static Dictionary<string, long> Available(List<MyInventory> invs, IEnumerable<string> comps)
        {
            var d = new Dictionary<string, long>();
            foreach (var c in comps)
            {
                var id = Comp(c);
                long n = 0;
                foreach (var inv in invs) n += (long)Math.Floor((double)inv.GetItemAmount(id));
                d[c] = n;
            }
            return d;
        }

        /// <summary>Removes exactly the amounts in <paramref name="pay"/>; false (and nothing removed) if short.</summary>
        static bool Take(List<MyInventory> invs, Dictionary<string, long> pay)
        {
            if (Planner.Missing(PlanOf(pay), Available(invs, pay.Keys)).Count > 0) return false;
            var taken = new List<KeyValuePair<MyInventory, KeyValuePair<string, long>>>();
            foreach (var kv in pay)
            {
                long left = kv.Value;
                var id = Comp(kv.Key);
                foreach (var inv in invs)
                {
                    if (left <= 0) break;
                    long have = (long)Math.Floor((double)inv.GetItemAmount(id));
                    long n = Math.Min(have, left);
                    if (n <= 0) continue;
                    inv.RemoveItemsOfType((MyFixedPoint)(double)n, id);
                    taken.Add(new KeyValuePair<MyInventory, KeyValuePair<string, long>>(inv, new KeyValuePair<string, long>(kv.Key, n)));
                    left -= n;
                }
                if (left > 0)
                {
                    // should not happen (checked above); put back what was taken
                    foreach (var t in taken) AddTo(t.Key, t.Value.Key, t.Value.Value);
                    return false;
                }
            }
            return true;
        }

        static Plan PlanOf(Dictionary<string, long> pay)
        {
            var p = new Plan();
            foreach (var kv in pay) p.Net[kv.Key] = kv.Value;
            return p;
        }

        static long AddTo(MyInventory inv, string comp, long n)
        {
            var id = Comp(comp);
            long fit = n;
            while (fit > 0 && !inv.CanItemsBeAdded((MyFixedPoint)(double)fit, id)) fit /= 2;
            if (fit <= 0) return 0;
            var ob = (MyObjectBuilder_PhysicalObject)MyObjectBuilderSerializer.CreateNewObject(id);
            inv.AddItems((MyFixedPoint)(double)fit, ob);
            return fit;
        }

        /// <summary>Puts components into the inventories; returns what didn't fit.</summary>
        static Dictionary<string, long> Give(List<MyInventory> invs, IEnumerable<KeyValuePair<string, long>> items)
        {
            var lost = new Dictionary<string, long>();
            foreach (var kv in items)
            {
                long left = kv.Value;
                foreach (var inv in invs)
                {
                    while (left > 0)
                    {
                        long put = AddTo(inv, kv.Key, left);
                        if (put <= 0) break;
                        left -= put;
                    }
                    if (left <= 0) break;
                }
                if (left > 0) lost[kv.Key] = left;
            }
            return lost;
        }

        // ------------------------------------------------------------------ the conversion

        class Job
        {
            public string Tier;
            public ulong SteamId;
            public long IdentityId;
            public string Name;
            public List<MyObjectBuilder_CubeGrid> Original;   // before anything changed (also the backup file)
            public List<MyObjectBuilder_CubeGrid> Converted;  // what gets spawned
            public HashSet<long> GridIds;
            public int Wait;
            public int Stage;                                 // 0 wait for close, 1 spawning, 2 fallback spawning
            public List<IMyEntity> Spawned = new List<IMyEntity>();
            public int Expected;
            public int Failed;
            public string Done;                               // message for the player when finished
            public DateTime Started;
            public readonly object Lock = new object();
        }

        /// <summary>Takes payment, saves a backup and closes the grids. The new grids spawn over the next ticks.</summary>
        public string Start(IMyPlayer player, List<MyCubeGrid> group, string tier, Plan plan)
        {
            var main = Main(group);
            var invs = Inventories(group, player.IdentityId);
            var pay = plan.ToPay.ToDictionary(kv => kv.Key, kv => kv.Value);
            var missing = Planner.Missing(plan, Available(invs, pay.Keys));
            if (missing.Count > 0) return "Not enough in the base any more. Still needed: " + Planner.List(missing, Defs.ComponentName) + ". Nothing changed.";

            // 1) backup of the untouched group
            var original = group.Select(g => (MyObjectBuilder_CubeGrid)g.GetObjectBuilder(true)).ToList();
            string backup;
            try { backup = Backups.Save(m_plugin, original, main.DisplayName, player.DisplayName, tier); }
            catch (Exception e)
            {
                Log.Error(e, "GwArmor: backup failed, conversion cancelled");
                return "Could not save a backup copy, so nothing was changed. Tell an admin.";
            }

            // 2) payment and refund
            if (!Take(invs, pay)) return "Not enough in the base any more. Nothing changed.";
            var lost = Give(invs, plan.ToRefund);

            // 3) edit the object builders (taken after payment so the cargo is right)
            var converted = group.Select(g => (MyObjectBuilder_CubeGrid)g.GetObjectBuilder(true)).ToList();
            var cat = m_plugin.GetCatalog();
            var skin = Skins.Pick(Cfg.ConcreteSkin, Defs.SkinNames());
            int changed = 0;
            foreach (var gob in converted)
            {
                gob.LinearVelocity = Vector3.Zero;
                gob.AngularVelocity = Vector3.Zero;
                foreach (var b in gob.CubeBlocks)
                {
                    var from = Defs.Id(b.GetId());
                    string to;
                    KeyValuePair<string, int> swap;
                    if (!plan.Swaps.TryGetValue(from, out swap)) continue;
                    to = swap.Key;
                    if (b.IntegrityPercent < 1f || b.BuildPercent < 1f) continue; // skipped as damaged/unfinished in the plan
                    b.SubtypeName = to.Substring(to.IndexOf('/') + 1);
                    b.IntegrityPercent = 1f;
                    b.BuildPercent = 1f;
                    b.ConstructionStockpile = null;
                    if (skin != null && Skins.NeedsConcreteSkin(to)) b.SkinSubtypeId = skin;
                    changed++;
                }
            }
            if (changed != plan.Converted)
                Log.Warn("GwArmor: planned " + plan.Converted + " blocks but edited " + changed + " on '" + main.DisplayName + "'.");

            // 4) close the old grids; Tick() spawns the new ones once they are gone
            m_job = new Job
            {
                Tier = tier,
                SteamId = player.SteamUserId,
                IdentityId = player.IdentityId,
                Name = main.DisplayName,
                Original = original,
                Converted = converted,
                GridIds = new HashSet<long>(group.Select(g => g.EntityId)),
                Started = DateTime.UtcNow,
            };
            foreach (var g in group) g.Close();

            Log.Info("GwArmor: " + player.DisplayName + " converting '" + main.DisplayName + "' (" + group.Count + " grids, " + changed + " blocks) to " + tier
                     + ". Paid " + Planner.List(pay) + "; refunded " + Planner.List(plan.ToRefund) + (lost.Count > 0 ? "; did not fit: " + Planner.List(lost) : "") + ". Backup " + backup);

            var msg = "Changing " + changed.ToString("N0") + " blocks on '" + main.DisplayName + "' to " + Tiers.Label(tier) + ". It will vanish for a moment and come back.";
            if (lost.Count > 0) msg += "\nThe cargo was full, so these were lost: " + Planner.List(lost, Defs.ComponentName) + ".";
            m_job.Done = "'" + main.DisplayName + "' is now " + Tiers.Label(tier) + " (" + changed.ToString("N0") + " blocks).";
            return msg;
        }

        /// <summary>Admin restore: replaces the grids with a backup file's copy.</summary>
        public string Restore(List<MyObjectBuilder_CubeGrid> grids, string name, IMyPlayer admin)
        {
            if (Busy) return "Another conversion is running. Try again in a few seconds.";
            var ids = new HashSet<long>(grids.Select(g => g.EntityId));
            foreach (var id in ids)
            {
                IMyEntity e;
                if (MyAPIGateway.Entities.TryGetEntityById(id, out e) && e != null) e.Close();
            }
            m_job = new Job
            {
                Tier = "restore",
                SteamId = admin != null ? admin.SteamUserId : 0,
                IdentityId = admin != null ? admin.IdentityId : 0,
                Name = name,
                Original = grids,
                Converted = grids,
                GridIds = ids,
                Started = DateTime.UtcNow,
                Done = "Restored '" + name + "' from its backup.",
            };
            Log.Info("GwArmor: restoring '" + name + "' from backup (" + grids.Count + " grids).");
            return "Restoring '" + name + "'...";
        }

        public void Tick()
        {
            var job = m_job;
            if (job == null) return;

            if (job.Stage == 0)
            {
                // wait until every old grid is really gone (entity ids are reused), at most ~5 s
                job.Wait++;
                bool gone = job.GridIds.All(id => !MyAPIGateway.Entities.EntityExists(id));
                if (!gone && job.Wait < 300) return;
                if (!gone) Log.Warn("GwArmor: old grids of '" + job.Name + "' still present after 5 s; spawning anyway.");
                Spawn(job, job.Converted);
                job.Stage = 1;
                return;
            }

            List<IMyEntity> ready;
            int failed;
            lock (job.Lock)
            {
                if (job.Spawned.Count + job.Failed < job.Expected) return;
                ready = job.Spawned.ToList();
                failed = job.Failed;
            }

            if (failed == 0)
            {
                foreach (var e in ready) MyAPIGateway.Entities.AddEntity(e, true);
                Tell(job.IdentityId, job.Stage == 1 ? job.Done : "Something went wrong, so '" + job.Name + "' was put back as it was (components refunded). Tell an admin.");
                if (job.Stage == 2) Log.Error("GwArmor: '" + job.Name + "' restored to its original after a failed spawn.");
                else Log.Info("GwArmor: '" + job.Name + "' done in " + (DateTime.UtcNow - job.Started).TotalSeconds.ToString("0.0") + " s.");
                m_job = null;
                return;
            }

            foreach (var e in ready) { try { e.Close(); } catch (Exception) { } }
            if (job.Stage == 1 && !ReferenceEquals(job.Original, job.Converted))
            {
                Log.Error("GwArmor: " + failed + " grid(s) of '" + job.Name + "' failed to spawn converted; spawning the original copy.");
                job.Stage = 2;
                Spawn(job, job.Original);
                return;
            }
            Log.Error("GwArmor: '" + job.Name + "' could not be spawned. Restore it with !armor admin restore (backup folder " + Cfg.BackupFolder + ").");
            Tell(job.IdentityId, "'" + job.Name + "' could not be rebuilt. An admin can restore it from the backup. Sorry!");
            m_job = null;
        }

        void Spawn(Job job, List<MyObjectBuilder_CubeGrid> grids)
        {
            lock (job.Lock)
            {
                job.Spawned.Clear();
                job.Failed = 0;
                job.Expected = grids.Count;
            }
            foreach (var ob in grids)
            {
                try
                {
                    MyAPIGateway.Entities.CreateFromObjectBuilderParallel(ob, false, e =>
                    {
                        lock (job.Lock)
                        {
                            if (e != null) job.Spawned.Add(e); else job.Failed++;
                        }
                    });
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "GwArmor: spawn of grid " + ob.DisplayName + " threw");
                    lock (job.Lock) job.Failed++;
                }
            }
        }

        public static void Tell(long identityId, string text)
        {
            if (identityId == 0 || string.IsNullOrEmpty(text)) return;
            MyVisualScriptLogicProvider.SendChatMessage(text, "Armor", identityId, "Blue");
        }
    }
}
