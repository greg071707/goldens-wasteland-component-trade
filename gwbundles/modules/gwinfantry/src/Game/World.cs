// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using GwInfantry.Core;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using SpaceEngineers.Game.Entities.Blocks;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace GwInfantry.Game
{
    /// <summary>World lookups and small helpers shared by the services. Public mod API where it exists.</summary>
    public static class World
    {
        public static Pos ToPos(Vector3D v) { return new Pos(v.X, v.Y, v.Z); }
        public static Vector3D ToV(Pos p) { return new Vector3D(p.X, p.Y, p.Z); }

        public static MyCharacter Character(long entityId)
        {
            MyEntity e;
            return entityId != 0 && MyEntities.TryGetEntityById(entityId, out e) ? e as MyCharacter : null;
        }

        public static T Entity<T>(long entityId) where T : MyEntity
        {
            MyEntity e;
            return entityId != 0 && MyEntities.TryGetEntityById(entityId, out e) ? e as T : null;
        }

        public static bool Exists(long entityId)
        {
            MyEntity e;
            return entityId != 0 && MyEntities.TryGetEntityById(entityId, out e) && !e.Closed && !e.MarkedForClose;
        }

        public static Dictionary<ulong, IMyPlayer> OnlinePlayers()
        {
            var list = new List<IMyPlayer>();
            GwBundles.Core.GwShared.GetPlayers(list, p => !p.IsBot && p.SteamUserId != 0);
            var d = new Dictionary<ulong, IMyPlayer>();
            foreach (var p in list) d[p.SteamUserId] = p;
            return d;
        }

        /// <summary>"Up" against natural gravity at a point, or <paramref name="fallback"/> in space.</summary>
        public static Vector3D UpAt(Vector3D pos, Vector3D fallback)
        {
            float _;
            var g = MyAPIGateway.Physics.CalculateNaturalGravityAt(pos, out _);
            return g.LengthSquared() > 0.01 ? -Vector3D.Normalize(g) : Vector3D.Normalize(fallback);
        }

        /// <summary>The living character of an online player, or null.</summary>
        public static MyCharacter CharacterOf(long identityId)
        {
            var players = new List<IMyPlayer>();
            GwBundles.Core.GwShared.GetPlayers(players, p => p.IdentityId == identityId);
            var c = players.Count > 0 ? players[0].Character as MyCharacter : null;
            return c == null || c.IsDead ? null : c;
        }

        public static IMyFaction FactionOf(long identityId)
        {
            return MySession.Static.Factions.TryGetPlayerFaction(identityId);
        }

        /// <summary>True for the owner and members of the owner's faction.</summary>
        public static bool IsOwnerSide(long ownerIdentityId, long otherIdentityId)
        {
            if (otherIdentityId == 0) return false;
            if (otherIdentityId == ownerIdentityId) return true;
            var f = FactionOf(ownerIdentityId);
            return f != null && f.IsMember(otherIdentityId);
        }

        public static Relation RelationTo(long ownerIdentityId, long otherIdentityId)
        {
            if (otherIdentityId == ownerIdentityId) return Relation.Owner;
            var mine = FactionOf(ownerIdentityId);
            var theirs = FactionOf(otherIdentityId);
            if (mine != null && theirs != null && mine.FactionId == theirs.FactionId) return Relation.Faction;
            if (mine != null && theirs != null)
            {
                var rel = MySession.Static.Factions.GetRelationBetweenFactions(mine.FactionId, theirs.FactionId).Item1;
                if (rel == MyRelationsBetweenFactions.Friends) return Relation.Ally;
                if (rel == MyRelationsBetweenFactions.Neutral) return Relation.Neutral;
                return Relation.Hostile;
            }
            var r = MyIDModule.GetRelationPlayerPlayer(ownerIdentityId, otherIdentityId);
            if (r == MyRelationsBetweenPlayers.Self) return Relation.Owner;
            if (r == MyRelationsBetweenPlayers.Allies) return Relation.Ally;
            if (r == MyRelationsBetweenPlayers.Neutral) return Relation.Neutral;
            return Relation.Hostile;
        }

        /// <summary>Top-level entities in a sphere, in a fresh list (never the game's shared static list).</summary>
        public static List<MyEntity> InSphere(Vector3D at, double range)
        {
            var list = new List<MyEntity>();
            var sphere = new BoundingSphereD(at, range);
            MyGamePruningStructure.GetAllTopMostEntitiesInSphere(ref sphere, list);
            return list;
        }

        /// <summary>Owner/faction blocks of type T within range of a point, nearest first.</summary>
        public static List<T> OwnerBlocksNear<T>(long ownerIdentityId, Vector3D at, double range, Func<T, bool> filter = null) where T : MyCubeBlock
        {
            var result = new List<KeyValuePair<double, T>>();
            foreach (var e in InSphere(at, range))
            {
                var grid = e as MyCubeGrid;
                if (grid == null || grid.Physics == null) continue;
                foreach (var b in grid.GetFatBlocks<T>())
                {
                    if (!IsOwnerSide(ownerIdentityId, b.OwnerId)) continue;
                    var d = Vector3D.Distance(b.PositionComp.GetPosition(), at);
                    if (d > range) continue;
                    if (filter != null && !filter(b)) continue;
                    result.Add(new KeyValuePair<double, T>(d, b));
                }
            }
            return result.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToList();
        }

        public static MyMedicalRoom NearestMedRoom(long ownerIdentityId, Vector3D at, double range, out double distance)
        {
            var rooms = OwnerBlocksNear<MyMedicalRoom>(ownerIdentityId, at, range, r => r.IsWorking);
            distance = rooms.Count > 0 ? Vector3D.Distance(rooms[0].PositionComp.GetPosition(), at) : double.MaxValue;
            return rooms.FirstOrDefault();
        }

        public static MatrixD MedRoomSpawn(MyMedicalRoom room)
        {
            var rc = room.Components.Get<Sandbox.Game.EntityComponents.MyEntityRespawnComponentBase>() as VRage.Game.Components.MyRespawnComponent;
            if (rc != null) return rc.GetSpawnPosition();
            var m = room.WorldMatrix;
            m.Translation += m.Forward * room.BlockDefinition.Size.AbsMax();
            return m;
        }

        public static void Tell(long identityId, string from, string text)
        {
            MyVisualScriptLogicProvider.SendChatMessage(text, from ?? "Soldiers", identityId, "Blue");
        }

        // ---- credits (the vanilla bank, the balance players see in game) ----
        public static long Balance(long identityId) { return MyBankingSystem.GetBalance(identityId); }

        public static bool TryCharge(long identityId, long amount)
        {
            if (amount <= 0) return true;
            if (Balance(identityId) < amount) return false;
            return MyBankingSystem.ChangeBalance(identityId, -amount);
        }

        public static void Refund(long identityId, long amount)
        {
            if (amount > 0) MyBankingSystem.ChangeBalance(identityId, amount);
        }

        // ---- items ----
        /// <summary>Physical item id for a physical item or a hand item definition id; null when neither.</summary>
        public static string ItemIdOfAny(MyDefinitionId id)
        {
            if (Sandbox.Definitions.MyDefinitionManager.Static.GetPhysicalItemDefinition(id) != null) return ItemId(id);
            var phys = Sandbox.Definitions.MyDefinitionManager.Static.GetPhysicalItemForHandItem(id);
            return phys == null ? null : ItemId(phys.Id);
        }

        public static string ItemId(MyDefinitionId id)
        {
            var t = id.TypeId.ToString();
            if (t.StartsWith("MyObjectBuilder_")) t = t.Substring("MyObjectBuilder_".Length);
            return t + "/" + id.SubtypeName;
        }

        public static MyDefinitionId DefId(string itemId)
        {
            MyDefinitionId id;
            if (!MyDefinitionId.TryParse("MyObjectBuilder_" + itemId, out id)) MyDefinitionId.TryParse(itemId, out id);
            return id;
        }

        public static List<ItemStack> Items(MyInventory inv)
        {
            var list = new List<ItemStack>();
            if (inv == null) return list;
            foreach (var it in inv.GetItems())
                list.Add(new ItemStack(ItemId(it.Content.GetId()), (double)it.Amount));
            return list;
        }

        public static int Count(MyInventory inv, string itemId)
        {
            return inv == null ? 0 : (int)inv.GetItemAmount(DefId(itemId));
        }

        /// <summary>Adds an item; <paramref name="amount"/> may be fractional for ore and ingots.</summary>
        public static bool Add(MyInventory inv, string itemId, double amount)
        {
            if (inv == null || amount <= 0) return false;
            var def = DefId(itemId);
            var fp = (MyFixedPoint)amount;
            if (fp <= 0) return false;
            var ob = (MyObjectBuilder_PhysicalObject)MyObjectBuilderSerializer.CreateNewObject(def);
            if (!inv.CanItemsBeAdded(fp, def)) return false;
            inv.AddItems(fp, ob);
            return true;
        }

        /// <summary>Moves up to <paramref name="amount"/> whole items between inventories; returns how many moved.</summary>
        public static int Move(MyInventory from, MyInventory to, string itemId, int amount)
        {
            int have = Count(from, itemId);
            int n = Math.Min(have, amount);
            if (n <= 0) return 0;
            var def = DefId(itemId);
            if (!to.CanItemsBeAdded(n, def)) return 0;
            from.RemoveItemsOfType(n, def);
            Add(to, itemId, n);
            return n;
        }

        public static double CountExact(MyInventory inv, string itemId)
        {
            return inv == null ? 0 : (double)inv.GetItemAmount(DefId(itemId));
        }

        /// <summary>Moves up to <paramref name="amount"/> of an item (fractions allowed), as much as fits; returns how much moved.</summary>
        public static double MoveExact(MyInventory from, MyInventory to, string itemId, double amount)
        {
            if (from == null || to == null || amount <= 0) return 0;
            var def = DefId(itemId);
            var want = (MyFixedPoint)Math.Min(amount, (double)from.GetItemAmount(def));
            if (want <= 0) return 0;
            var fits = to.ComputeAmountThatFits(def);
            if (fits < want) want = fits;
            if (want <= 0) return 0;
            from.RemoveItemsOfType(want, def);
            Add(to, itemId, (double)want);
            return (double)want;
        }

        /// <summary>Moves all of an item, fractional amounts included (ore, ingots). Returns false if it didn't fit.</summary>
        public static bool MoveAll(MyInventory from, MyInventory to, string itemId)
        {
            if (from == null || to == null) return false;
            var def = DefId(itemId);
            var have = from.GetItemAmount(def);
            if (have <= 0) return true;
            if (!to.CanItemsBeAdded(have, def)) return false;
            from.RemoveItemsOfType(have, def);
            Add(to, itemId, (double)have);
            return true;
        }

        /// <summary>
        /// Every inventory the owner's side can use within range of any of the given points: cargo containers,
        /// connectors, sorters, cockpits, assemblers and so on, on grids of any size, subgrids included. A block counts
        /// when the owner or their faction owns it, or when it has no owner and the grid belongs to the owner's side.
        /// Weapons are skipped so soldiers never empty a turret. Nothing has to be walked to: items are moved directly.
        /// </summary>
        public static List<MyInventory> OwnerCargo(long ownerIdentityId, double range, params Vector3D[] points)
        {
            var list = new List<MyInventory>();
            var seen = new HashSet<long>();
            foreach (var at in points)
            {
                foreach (var e in InSphere(at, range))
                {
                    var grid = e as MyCubeGrid;
                    if (grid == null || grid.Physics == null) continue;
                    bool gridIsOurs = grid.BigOwners.Any(o => IsOwnerSide(ownerIdentityId, o));
                    foreach (var b in grid.GetFatBlocks())
                    {
                        if (b.InventoryCount == 0 || !seen.Add(b.EntityId)) continue;
                        if (b is Sandbox.Game.Weapons.MyUserControllableGun) continue;
                        if (b.OwnerId != 0 ? !IsOwnerSide(ownerIdentityId, b.OwnerId) : !gridIsOurs) continue;
                        var tb = b as MyTerminalBlock;
                        if (tb != null && b.OwnerId != 0 && !tb.HasPlayerAccess(ownerIdentityId)) continue;
                        if (Vector3D.Distance(b.PositionComp.GetPosition(), at) > range) continue;
                        for (int i = 0; i < b.InventoryCount; i++)
                        {
                            var inv = MyEntityExtensions.GetInventory(b, i);
                            if (inv != null) list.Add(inv);
                        }
                    }
                }
            }
            return list;
        }
    }
}
