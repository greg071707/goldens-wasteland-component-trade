// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using GwInfantry.Core;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Voxels;
using VRageMath;

namespace GwInfantry.Game
{
    /// <summary>Arming from cargo and fetching the death backpack.</summary>
    public class GearService
    {
        readonly InfantryPlugin m_p;
        InfantryConfig C { get { return m_p.Config; } }
        readonly Dictionary<string, string> m_ammoCache = new Dictionary<string, string>();
        readonly Dictionary<string, bool> m_launcherCache = new Dictionary<string, bool>();

        public GearService(InfantryPlugin p) { m_p = p; }

        /// <summary>Ammo magazine item id for a hand gun item id; null for tools and unknown items.</summary>
        public string AmmoFor(string gunItemId)
        {
            string ammo;
            if (m_ammoCache.TryGetValue(gunItemId, out ammo)) return ammo;
            ammo = null;
            var item = MyDefinitionManager.Static.GetPhysicalItemDefinition(World.DefId(gunItemId)) as MyWeaponItemDefinition;
            if (item != null)
            {
                MyWeaponDefinition wd;
                if (MyDefinitionManager.Static.TryGetWeaponDefinition(item.WeaponDefinitionId, out wd) && wd.AmmoMagazinesId != null && wd.AmmoMagazinesId.Length > 0)
                    ammo = World.ItemId(wd.AmmoMagazinesId[0]);
            }
            m_ammoCache[gunItemId] = ammo;
            return ammo;
        }

        /// <summary>Hand guns (vanilla or modded) are any PhysicalGunObject that uses magazines; config RifleItemIds are added.</summary>
        public bool IsGun(string itemId)
        {
            if (C.RifleItemIds.Contains(itemId)) return true;
            return itemId.StartsWith("PhysicalGunObject/") && AmmoFor(itemId) != null;
        }

        /// <summary>True for a hand gun whose magazine holds missiles (rocket launchers, vanilla or modded).</summary>
        public bool IsLauncher(string gunItemId)
        {
            bool v;
            if (m_launcherCache.TryGetValue(gunItemId, out v)) return v;
            v = false;
            try
            {
                var ammo = AmmoFor(gunItemId);
                var mag = ammo == null ? null : MyDefinitionManager.Static.GetAmmoMagazineDefinition(World.DefId(ammo));
                var ad = mag == null ? null : MyDefinitionManager.Static.GetAmmoDefinition(mag.AmmoDefinitionId);
                v = ad != null && ad.AmmoType == MyAmmoType.Missile;
            }
            catch { v = false; }
            m_launcherCache[gunItemId] = v;
            return v;
        }

        /// <summary>How far a gun's rounds fly (its first magazine's ammo max trajectory), or 0 when unknown.</summary>
        public double AmmoRange(string gunItemId)
        {
            try
            {
                var ammo = AmmoFor(gunItemId);
                var mag = ammo == null ? null : MyDefinitionManager.Static.GetAmmoMagazineDefinition(World.DefId(ammo));
                var ad = mag == null ? null : MyDefinitionManager.Static.GetAmmoDefinition(mag.AmmoDefinitionId);
                return ad == null ? 0 : Math.Max(0, (double)ad.MaxTrajectory);
            }
            catch { return 0; }
        }

        /// <summary>How far a soldier fires rockets from this launcher: LauncherMaxRange, or the rocket's own range when that is 0.</summary>
        public double LauncherRange(string launcherItemId)
        {
            double r = AmmoRange(launcherItemId);
            if (r <= 0) r = 300;
            return C.LauncherMaxRange > 0 ? Math.Min(C.LauncherMaxRange, r) : r;
        }

        /// <summary>A rocket launcher the soldier carries with rockets for it in its inventory, or null.</summary>
        public string LauncherWithRockets(MyCharacter ch)
        {
            var inv = ch.GetInventory();
            foreach (var s in World.Items(inv))
            {
                if (!IsGun(s.ItemId) || !IsLauncher(s.ItemId)) continue;
                var ammo = AmmoFor(s.ItemId);
                if (ammo != null && (World.Count(inv, ammo) > 0 || (Internals.IsHolding(ch, s.ItemId) && Internals.LoadedRounds(ch) > 0))) return s.ItemId;
            }
            return null;
        }

        readonly Dictionary<string, bool> m_moddedCache = new Dictionary<string, bool>();

        /// <summary>True for an item that comes from a mod (not the base game).</summary>
        public bool IsModded(string itemId)
        {
            bool v;
            if (m_moddedCache.TryGetValue(itemId, out v)) return v;
            try
            {
                var def = MyDefinitionManager.Static.GetPhysicalItemDefinition(World.DefId(itemId));
                v = def != null && def.Context != null && !def.Context.IsBaseGame;
            }
            catch { v = false; }
            m_moddedCache[itemId] = v;
            return v;
        }

        /// <summary>
        /// The soldier's main gun (never a launcher): one with ammo first, then modded before vanilla, the free starter
        /// rifle last. When its ammo runs out the next gun takes over.
        /// </summary>
        public string HeldRifle(MyCharacter ch)
        {
            var inv = ch.GetInventory();
            string best = null;
            int bestScore = -1;
            foreach (var s in World.Items(inv))
            {
                if (!IsGun(s.ItemId) || IsLauncher(s.ItemId)) continue;
                var ammo = AmmoFor(s.ItemId);
                bool hasAmmo = ammo == null || World.Count(inv, ammo) > 0 || (Internals.IsHolding(ch, s.ItemId) && Internals.LoadedRounds(ch) > 0);
                int score = (hasAmmo ? 4 : 0) + (IsModded(s.ItemId) ? 2 : 0) + (s.ItemId != C.StarterRifle ? 1 : 0);
                if (score > bestScore) { best = s.ItemId; bestScore = score; }
            }
            return best;
        }

        /// <summary>Takes 1 rifle and up to RifleMagazines of its magazines from owner/faction cargo near the soldier.</summary>
        public string TryArm(NpcRecord rec, MyCharacter ch)
        {
            var inv = ch.GetInventory();
            var points = new List<Vector3D> { ch.PositionComp.GetPosition() };
            var owner = World.CharacterOf(rec.OwnerIdentityId);
            if (owner != null) points.Add(owner.PositionComp.GetPosition());
            var cargos = World.OwnerCargo(rec.OwnerIdentityId, C.CargoRange, points.ToArray());
            if (cargos.Count == 0) return "None of your containers are within " + C.CargoRange.ToString("0") + " m of me or you. I'm unarmed.";
            var all = new List<ItemStack>();
            foreach (var c in cargos) all.AddRange(World.Items(c));
            var launcherNote = TakeLauncher(ch, inv, cargos, all);
            // Rifles and pistols, best first: modded before vanilla, the free starter rifle never.
            var guns = all.Select(s => s.ItemId).Distinct().Where(g => IsGun(g) && !IsLauncher(g) && g != C.StarterRifle)
                .OrderBy(g => IsModded(g) ? 0 : 1).ToList();
            var carried = World.Items(inv).Select(s => s.ItemId).Distinct().Where(g => IsGun(g) && !IsLauncher(g) && g != C.StarterRifle).ToList();
            var picks = GearRules.PickAssortment(all, guns, AmmoFor, carried, a => World.Count(inv, a), Math.Max(1, C.ArmGuns), Math.Max(1, C.ArmMagazinesPerGun));
            var tookGuns = new List<string>();
            int mags = 0;
            foreach (var pick in picks)
            {
                if (pick.GunId != null)
                {
                    bool moved = false;
                    foreach (var c in cargos) if (World.Move(c, inv, pick.GunId, 1) == 1) { moved = true; break; }
                    if (!moved) continue;
                    tookGuns.Add(pick.GunId.Split('/').Last());
                }
                int need = pick.Magazines;
                foreach (var c in cargos)
                {
                    if (need <= 0 || pick.AmmoId == null) break;
                    need -= World.Move(c, inv, pick.AmmoId, need);
                }
                mags += pick.Magazines - need;
            }
            if (tookGuns.Count == 0 && mags == 0)
            {
                if (carried.Count > 0) return "Already armed." + launcherNote;
                if (launcherNote != "") return "No rifles or pistols with ammo in your containers." + launcherNote;
                return guns.Count == 0
                    ? "Checked " + cargos.Count + " inventories within " + C.CargoRange.ToString("0") + " m: no hand guns. I'm unarmed."
                    : "Found " + string.Join(", ", guns.Select(g => g.Split('/').Last())) + " but no ammo for them. I'm unarmed.";
            }
            m_p.Controller.DrawBestSoon(rec);
            return "Took " + (tookGuns.Count > 0 ? string.Join(", ", tookGuns) + " and " : "") + mags + " magazines." + launcherNote;
        }

        /// <summary>
        /// !npc arm: tops the soldier's rockets up to LauncherRockets, taking a launcher too if it has none and the
        /// containers hold one with rockets for it. Returns a sentence to add to the reply ("" when nothing to do).
        /// </summary>
        string TakeLauncher(MyCharacter ch, Sandbox.Game.MyInventory inv, List<Sandbox.Game.MyInventory> cargos, List<ItemStack> all)
        {
            if (C.LauncherRockets <= 0) return "";
            string launcher = World.Items(inv).Select(s => s.ItemId).FirstOrDefault(g => IsGun(g) && IsLauncher(g));
            bool took = false;
            if (launcher == null)
            {
                launcher = all.Select(s => s.ItemId).Distinct().Where(g => IsGun(g) && IsLauncher(g)
                    && AmmoFor(g) != null && all.Any(s => s.ItemId == AmmoFor(g) && s.Amount >= 1))
                    .OrderBy(g => IsModded(g) ? 0 : 1).FirstOrDefault();
                if (launcher == null) return "";
                foreach (var c in cargos) if (World.Move(c, inv, launcher, 1) == 1) { took = true; break; }
                if (!took) return "";
            }
            var ammo = AmmoFor(launcher);
            if (ammo == null) return "";
            int need = C.LauncherRockets - World.Count(inv, ammo);
            int got = 0;
            foreach (var c in cargos)
            {
                if (need - got <= 0) break;
                got += World.Move(c, inv, ammo, need - got);
            }
            if (!took && got == 0) return "";
            return " " + (took ? "Took a " + launcher.Split('/').Last() + " and " : "Took ") + got + " rockets.";
        }

        /// <summary>
        /// !npc stash: moves everything except the held gun, its magazines (up to RifleMagazines) and the welder and drill
        /// into the owner's containers within CargoRange of the owner, nearest first, else into the owner's own inventory.
        /// </summary>
        public string Stash(NpcRecord rec, MyCharacter ch, MyCharacter owner)
        {
            var inv = ch.GetInventory();
            if (inv == null) return "nothing to stash.";
            var gun = HeldRifle(ch);
            var ammo = gun == null ? null : AmmoFor(gun);
            var launcher = World.Items(inv).Select(s => s.ItemId).FirstOrDefault(g => IsGun(g) && IsLauncher(g));
            var rockets = launcher == null ? null : AmmoFor(launcher);
            var targets = new List<Sandbox.Game.MyInventory>();
            if (owner != null)
            {
                targets.AddRange(World.OwnerCargo(rec.OwnerIdentityId, C.CargoRange, owner.PositionComp.GetPosition()));
                var own = owner.GetInventory();
                if (own != null) targets.Add(own);
            }
            if (targets.Count == 0) return "none of your containers are in range.";
            int moved = 0, left = 0;
            foreach (var item in World.Items(inv).Select(i => i.ItemId).Distinct().ToList())
            {
                double keep = 0;
                if (item == gun) keep = 1;
                else if (item == ammo) keep = C.RifleMagazines;
                else if (item == launcher) keep = 1;
                else if (item == rockets) keep = C.LauncherRockets;
                else if (item == C.StarterWelder || item == C.StarterDrill) keep = 1;
                double extra = World.CountExact(inv, item) - keep;
                if (extra <= 0.0001) continue;
                foreach (var t in targets)
                {
                    double m = World.MoveExact(inv, t, item, extra);
                    extra -= m;
                    if (m > 0) moved++;
                    if (extra <= 0.0001) break;
                }
                if (extra > 0.0001) left++;
            }
            if (moved == 0 && left == 0) return "only carrying their kit.";
            return left == 0 ? "stashed everything extra." : "stashed what fit; your containers are full.";
        }

        /// <summary>After a respawn: walk to the old backpack, if it still exists, is close enough and nobody hostile is near it.</summary>
        public bool StepBackpack(NpcRecord rec, MyCharacter ch)
        {
            if (!rec.BackpackPos.HasValue) return false;
            var at = World.ToV(rec.BackpackPos.Value);
            var me = ch.PositionComp.GetPosition();
            var bag = FindBag(at);
            if (bag == null || Vector3D.Distance(me, at) > C.BackpackFetchRange || HostileNear(rec.OwnerIdentityId, at, 50))
            {
                rec.BackpackPos = null;
                m_p.Controller.ArmSoon(rec);
                return false;
            }
            var bagPos = bag.PositionComp.GetPosition();
            if (Vector3D.Distance(me, bagPos) > 2.5) { Internals.Goto(ch, bagPos, 1.5f, null); return true; }
            var from = MyEntityExtensions.GetInventory(bag);
            var to = ch.GetInventory();
            bool full = false;
            if (from != null && to != null)
                foreach (var id in World.Items(from).Select(s => s.ItemId).Distinct().ToList())
                    if (!World.MoveAll(from, to, id)) full = true;
            rec.BackpackPos = null;
            World.Tell(rec.OwnerIdentityId, rec.Name, full ? "Got most of my gear back; my pockets are full, the rest is still in the backpack." : "Got my gear back.");
            m_p.Controller.ArmSoon(rec);
            return false;
        }

        public static MyInventoryBagEntity FindBag(Vector3D at)
        {
            return World.InSphere(at, 6).OfType<MyInventoryBagEntity>().OrderBy(b => Vector3D.DistanceSquared(b.PositionComp.GetPosition(), at)).FirstOrDefault();
        }

        static bool HostileNear(long ownerIdentityId, Vector3D at, double range)
        {
            var players = new List<IMyPlayer>();
            GwBundles.Core.GwShared.GetPlayers(players);
            foreach (var p in players)
            {
                if (p.Character == null || p.Character.IsDead) continue;
                if (Vector3D.Distance(p.Character.WorldMatrix.Translation, at) > range) continue;
                if (World.RelationTo(ownerIdentityId, p.IdentityId) == Relation.Hostile) return true;
            }
            return false;
        }
    }

    /// <summary>Getting soldiers into and out of seats.</summary>
    public class SeatService
    {
        readonly InfantryPlugin m_p;
        public SeatService(InfantryPlugin p) { m_p = p; }

        class DismountJob { public Guid RecId; public int Index; public int Count; }
        readonly Queue<DismountJob> m_dismount = new Queue<DismountJob>();

        /// <summary>
        /// !npc dismount: seated soldiers get out and are put down on the ground round their vehicle, spread evenly,
        /// two a second (all at once once crashed the server), then hold there.
        /// </summary>
        public string Dismount(IEnumerable<NpcRecord> npcs)
        {
            var byGrid = new Dictionary<long, List<NpcRecord>>();
            foreach (var rec in npcs)
            {
                var ch = World.Character(rec.CharacterEntityId);
                var seat = ch == null ? null : ch.Parent as MyCockpit;
                if (seat == null || seat.CubeGrid == null) continue;
                List<NpcRecord> l;
                if (!byGrid.TryGetValue(seat.CubeGrid.EntityId, out l)) byGrid[seat.CubeGrid.EntityId] = l = new List<NpcRecord>();
                l.Add(rec);
            }
            int n = 0;
            foreach (var l in byGrid.Values)
                for (int i = 0; i < l.Count; i++) { m_dismount.Enqueue(new DismountJob { RecId = l[i].Id, Index = i, Count = l.Count }); n++; }
            return n == 0 ? "Nobody is seated." : n + " dismounting round the vehicle, two a second. They hold there; !npc follow to move on.";
        }

        /// <summary>Called every plugin tick: gets up to two queued soldiers out and onto the ground round their vehicle.</summary>
        public void StepDismount()
        {
            for (int done = 0; done < 2 && m_dismount.Count > 0; done++)
            {
                var job = m_dismount.Dequeue();
                var rec = m_p.Registry.All.FirstOrDefault(r => r.Id == job.RecId);
                if (rec == null || rec.State != NpcState.Active) continue;
                var ch = World.Character(rec.CharacterEntityId);
                var seat = ch == null ? null : ch.Parent as MyCockpit;
                if (seat == null) continue;
                var grid = seat.CubeGrid;
                var spot = DismountSpot(grid, job.Index, job.Count);
                Internals.Unseat(ch);
                if (ch.Parent != null) { World.Tell(rec.OwnerIdentityId, rec.Name, "I can't get out of this seat."); continue; }
                Vector3D at = ch.PositionComp.GetPosition();
                if (spot.HasValue)
                {
                    var center = grid.PositionComp.WorldVolume.Center;
                    Internals.Teleport(ch, spot.Value, World.UpAt(spot.Value, grid.WorldMatrix.Up), spot.Value - center);
                    at = spot.Value;
                }
                rec.Order = new Order { Kind = OrderKind.Hold, Point = World.ToPos(at) };
            }
        }

        /// <summary>A free spot on the ground just outside the grid, slot <paramref name="index"/> of <paramref name="count"/> round it; null if none.</summary>
        static Vector3D? DismountSpot(MyCubeGrid grid, int index, int count)
        {
            var vol = grid.PositionComp.WorldVolume;
            var center = vol.Center;
            var up = World.UpAt(center, grid.WorldMatrix.Up);
            var a = Vector3D.Normalize(Vector3D.CalculatePerpendicularVector(up));
            var b = Vector3D.Normalize(Vector3D.Cross(a, up));
            double r = vol.Radius + 2.5;
            var hits = new List<VRage.Game.ModAPI.IHitInfo>();
            for (int k = 0; k < 6; k++)
            {
                double ang = 2 * Math.PI * (index + k / 6.0) / Math.Max(1, count);
                var p = center + (a * Math.Cos(ang) + b * Math.Sin(ang)) * r;
                var ground = p;
                hits.Clear();
                MyAPIGateway.Physics.CastRay(p + up * vol.Radius, p - up * (vol.Radius + 40), hits);
                foreach (var h in hits)
                {
                    var e = h.HitEntity;
                    if (e == null) continue;
                    if (e.GetTopMostParent() == grid) continue;
                    if (e is VRage.Game.ModAPI.IMyCharacter) continue;
                    ground = h.Position;
                    break;
                }
                var free = Internals.FreeSpot(ground + up * 1.0, 0.6f);
                if (free.HasValue && Vector3D.Distance(free.Value, ground + up * 1.0) <= 4) return free.Value - up * 1.0;
            }
            return null;
        }

        /// <summary>The grid the owner is seated in, else standing on/next to (within 15 m), owned by the owner's side.</summary>
        static MyCubeGrid OwnerGrid(IMyPlayer owner)
        {
            var oc = owner.Character as MyCharacter;
            if (oc == null) return null;
            var seat = oc.Parent as MyCockpit;
            if (seat != null) return seat.CubeGrid;
            var pos = oc.PositionComp.GetPosition();
            return World.InSphere(pos, 15).OfType<MyCubeGrid>()
                .Where(g => g.Physics != null && g.BigOwners.Any(o => World.IsOwnerSide(owner.IdentityId, o)))
                .OrderBy(g => Vector3D.DistanceSquared(g.PositionComp.WorldAABB.Center, pos)).FirstOrDefault();
        }

        public string Board(IEnumerable<NpcRecord> npcs, IMyPlayer owner)
        {
            var grid = OwnerGrid(owner);
            if (grid == null) return "Sit in or stand next to your vehicle (within 15 m), then type !npc board.";
            var ownerSeat = (owner.Character as MyCharacter)?.Parent;
            List<MyCockpit> seats = grid.GetFatBlocks<MyCockpit>()
                .Where(c => c.Pilot == null && c.IsFunctional && !(c is Sandbox.Game.Entities.Blocks.MyCryoChamber) && c != ownerSeat
                    && World.IsOwnerSide(owner.IdentityId, c.OwnerId == 0 ? owner.IdentityId : c.OwnerId))
                .ToList();
            int seated = 0, left = 0;
            foreach (var rec in npcs)
            {
                var ch = World.Character(rec.CharacterEntityId);
                if (ch == null || ch.IsDead || ch.Parent is MyCockpit) continue;
                bool ok = false;
                while (seats.Count > 0 && !ok)
                {
                    var s = seats[0];
                    seats.RemoveAt(0);
                    ok = Internals.Seat(s, ch);
                }
                if (ok) { Internals.Stop(ch); rec.Order = new Order { Kind = OrderKind.Board }; seated++; }
                else left++;
            }
            return "Seated " + seated + (left > 0 ? ", " + left + " had no free seat." : ".");
        }

        public enum EmbarkStep { Walk, Seated, Failed }

        readonly Dictionary<Guid, long> m_seatClaim = new Dictionary<Guid, long>();
        readonly Dictionary<Guid, DateTime> m_embarkSince = new Dictionary<Guid, DateTime>();

        /// <summary>
        /// Command map "embark": the soldier walks to the nearest free seat of the vehicle in its order and gets in
        /// once within EmbarkSeatRange, or within 25 m after 20 s / 40 m after 45 s of trying (seats inside cabins are hard to path to).
        /// Each soldier claims a seat so a squad spreads over the seats instead of queueing for one.
        /// </summary>
        public EmbarkStep StepEmbark(NpcRecord rec, MyCharacter ch, Vector3D me, out Vector3D seatPos)
        {
            seatPos = me;
            var C = m_p.Config;
            var grid = World.Entity<MyCubeGrid>(rec.Order.TargetEntityId);
            if (grid == null || grid.Closed || grid.MarkedForClose)
            {
                World.Tell(rec.OwnerIdentityId, rec.Name, "That vehicle is gone. Holding here.");
                Forget(rec.Id);
                return EmbarkStep.Failed;
            }
            var now = DateTime.UtcNow;
            DateTime since;
            if (!m_embarkSince.TryGetValue(rec.Id, out since)) m_embarkSince[rec.Id] = since = now;
            var taken = new HashSet<long>();
            foreach (var kv in m_seatClaim)
            {
                if (kv.Key == rec.Id) continue;
                var other = m_p.Registry.All.FirstOrDefault(r => r.Id == kv.Key);
                if (other != null && other.State == NpcState.Active && other.Order.Kind == OrderKind.Embark) taken.Add(kv.Value);
            }
            long ownerId = rec.OwnerIdentityId;
            MyCockpit best = null;
            double bestD = double.MaxValue;
            foreach (var c in grid.GetFatBlocks<MyCockpit>())
            {
                if (c.Pilot != null || !c.IsFunctional || c is Sandbox.Game.Entities.Blocks.MyCryoChamber || taken.Contains(c.EntityId)) continue;
                if (!World.IsOwnerSide(ownerId, c.OwnerId == 0 ? ownerId : c.OwnerId)) continue;
                double d = Vector3D.Distance(me, c.PositionComp.GetPosition());
                if (d < bestD) { bestD = d; best = c; }
            }
            if (best == null)
            {
                World.Tell(rec.OwnerIdentityId, rec.Name, "No free seat left in " + grid.DisplayName + ". Holding here.");
                Forget(rec.Id);
                return EmbarkStep.Failed;
            }
            m_seatClaim[rec.Id] = best.EntityId;
            seatPos = best.PositionComp.GetPosition();
            double trying = (now - since).TotalSeconds;
            // Seats sit inside cabins the path finder can't always reach: get in anyway when close and stuck for a while.
            bool close = bestD <= C.EmbarkSeatRange || (bestD <= 25 && trying > 20) || (bestD <= 40 && trying > 45);
            if (!close) return EmbarkStep.Walk;
            if (Internals.Seat(best, ch))
            {
                Internals.Stop(ch);
                rec.Order = new Order { Kind = OrderKind.Board };
                Forget(rec.Id);
                return EmbarkStep.Seated;
            }
            return EmbarkStep.Walk;
        }

        public void Forget(Guid id) { m_seatClaim.Remove(id); m_embarkSince.Remove(id); }

        public string Exit(IEnumerable<NpcRecord> npcs)
        {
            int n = 0;
            foreach (var rec in npcs)
            {
                var ch = World.Character(rec.CharacterEntityId);
                if (ch == null || !(ch.Parent is MyCockpit)) continue;
                Internals.Unseat(ch);
                rec.Order = new Order { Kind = OrderKind.Follow };
                n++;
            }
            return n == 0 ? "Nobody was seated." : n + " got out.";
        }
    }

    /// <summary>Welding the owner's (or faction's) unfinished or damaged blocks.</summary>
    public class WeldService
    {
        readonly InfantryPlugin m_p;
        InfantryConfig C { get { return m_p.Config; } }
        readonly Dictionary<Guid, string> m_lastShort = new Dictionary<Guid, string>();
        // Roughly a basic hand welder: integrity points added per second the soldier welds.
        const float WeldPerSecond = 1.0f;

        readonly Dictionary<Guid, MySlimBlock> m_current = new Dictionary<Guid, MySlimBlock>();

        public WeldService(InfantryPlugin p) { m_p = p; }

        public void Step(NpcRecord rec, MyCharacter ch)
        {
            var center = World.ToV(rec.Order.Point);
            MySlimBlock block;
            // Keep welding the same block until it's done; only search again then (a search walks blocks in the sphere).
            if (!m_current.TryGetValue(rec.Id, out block) || block == null || block.IsDestroyed || block.CubeGrid == null || block.CubeGrid.Closed
                || (block.IsFullIntegrity && !block.HasDeformation))
            {
                block = FindWork(rec.OwnerIdentityId, center);
                m_current[rec.Id] = block;
            }
            if (block == null)
            {
                World.Tell(rec.OwnerIdentityId, rec.Name, "Done welding.");
                rec.Order = new Order { Kind = OrderKind.Hold, Point = World.ToPos(ch.PositionComp.GetPosition()) };
                m_lastShort.Remove(rec.Id);
                return;
            }
            Vector3D bpos;
            block.ComputeWorldCenter(out bpos);
            var me = ch.PositionComp.GetPosition();
            if (Vector3D.Distance(me, bpos) > 4) { Internals.Goto(ch, bpos, 3f, null); return; }
            Internals.Stop(ch);
            EquipWelder(ch);

            var inv = ch.GetInventory();
            // Pull missing components from cargo into the soldier, then into the block.
            var missing = new Dictionary<string, int>();
            ((IMySlimBlock)block).GetMissingComponents(missing);
            if (missing.Count > 0)
            {
                var cargos = World.OwnerCargo(rec.OwnerIdentityId, C.CargoRange, bpos);
                foreach (var kv in missing)
                {
                    string id = "Component/" + kv.Key;
                    int need = kv.Value - World.Count(inv, id);
                    foreach (var c in cargos) { if (need <= 0) break; need -= World.Move(c, inv, id, need); }
                }
                ((IMySlimBlock)block).MoveItemsToConstructionStockpile(inv);
            }
            float before = block.Integrity;
            ((IMySlimBlock)block).IncreaseMountLevel(WeldPerSecond * block.BlockDefinition.IntegrityPointsPerSec, rec.OwnerIdentityId, inv, 0f, false, MyOwnershipShareModeEnum.Faction);
            if (block.Integrity <= before && !block.IsFullIntegrity)
            {
                var have = new Dictionary<string, int>();
                ((IMySlimBlock)block).GetMissingComponents(have);
                var first = have.Keys.FirstOrDefault() ?? "components";
                string last;
                if (!m_lastShort.TryGetValue(rec.Id, out last) || last != first)
                {
                    World.Tell(rec.OwnerIdentityId, rec.Name, "Out of " + first + ". Put some in a cargo container near me.");
                    m_lastShort[rec.Id] = first;
                }
            }
        }

        void EquipWelder(MyCharacter ch)
        {
            var welder = World.DefId(C.StarterWelder);
            if (ch.EquippedTool != null && ch.EquippedTool is Sandbox.Game.Weapons.MyWelder) return;
            if (World.Count(ch.GetInventory(), C.StarterWelder) > 0) ch.SwitchToWeapon(welder);
        }

        MySlimBlock FindWork(long ownerIdentityId, Vector3D center)
        {
            MySlimBlock best = null;
            double bestD = double.MaxValue;
            var sphere = new BoundingSphereD(center, C.WeldRange);
            var blocks = new HashSet<MySlimBlock>();
            foreach (var grid in World.InSphere(center, C.WeldRange).OfType<MyCubeGrid>())
            {
                if (grid.Physics == null) continue;
                blocks.Clear();
                grid.GetBlocksInsideSphere(ref sphere, blocks);
                foreach (var b in blocks)
                {
                    if (b.IsFullIntegrity && !b.HasDeformation) continue;
                    long owner = b.OwnerId != 0 ? b.OwnerId : b.BuiltBy;
                    if (!World.IsOwnerSide(ownerIdentityId, owner)) continue;
                    Vector3D p;
                    b.ComputeWorldCenter(out p);
                    double d = Vector3D.Distance(p, center);
                    if (d <= C.WeldRange && d < bestD) { bestD = d; best = b; }
                }
            }
            return best;
        }
    }

    /// <summary>Digging a foxhole in voxel terrain.</summary>
    public class FoxholeService
    {
        static readonly NLog.Logger Log = NLog.LogManager.GetCurrentClassLogger();
        readonly InfantryPlugin m_p;
        InfantryConfig C { get { return m_p.Config; } }
        public FoxholeService(InfantryPlugin p) { m_p = p; }

        /// <summary>Checks the spot and starts the drilling look; null when allowed, else why not.</summary>
        public string Begin(NpcRecord rec, MyCharacter ch)
        {
            var site = Survey(rec.OwnerIdentityId, ch.PositionComp.GetPosition(), ch.WorldMatrix.Up);
            var why = FoxholeRules.Check(site, C);
            if (why != null) { Log.Info("GwInfantry: " + rec.Name + " can't dig here: " + why); return why; }
            if (World.Count(ch.GetInventory(), C.StarterDrill) > 0) ch.SwitchToWeapon(World.DefId(C.StarterDrill));
            return null;
        }

        public void Finish(NpcRecord rec, MyCharacter ch)
        {
            var pos = ch.PositionComp.GetPosition();
            var up = GravityUp(pos, ch.WorldMatrix.Up);
            var voxel = VoxelAt(pos);
            if (voxel == null) return;
            // Cut a capsule whose bottom is FoxholeDepth below the feet (chest deep: the soldier can still shoot over the
            // edge); the soldier drops into it.
            double r = C.FoxholeRadius;
            var top = pos + up * 0.6;
            var bottom = pos - up * Math.Max(0.05, C.FoxholeDepth - r);
            voxel.RequestVoxelOperationCapsule(top, bottom, (float)r, MatrixD.Identity, 0, MyVoxelBase.OperationType.Cut);
            Log.Info("GwInfantry: " + rec.Name + " dug a foxhole in " + (voxel.StorageName ?? voxel.DisplayName ?? "voxel") + " at " + World.ToPos(pos));
            ch.SwitchToWeapon((MyDefinitionId?)null);
        }

        /// <summary>The bottom of the pit dug at <paramref name="feet"/>, where the soldier holds afterwards.</summary>
        public Vector3D Bottom(Vector3D feet, Vector3D charUp)
        {
            return feet - GravityUp(feet, charUp) * C.FoxholeDepth;
        }

        static Vector3D GravityUp(Vector3D pos, Vector3D fallback)
        {
            var g = MyAPIGateway.Physics.CalculateNaturalGravityAt(pos, out float _);
            return g.LengthSquared() > 0.01 ? -Vector3D.Normalize(g) : fallback;
        }

        static MyVoxelBase VoxelAt(Vector3D pos)
        {
            var box = new BoundingBoxD(pos - 3, pos + 3);
            var list = new List<MyVoxelBase>();
            MyGamePruningStructure.GetAllVoxelMapsInBox(ref box, list);
            foreach (var v in list)
            {
                var root = v.RootVoxel ?? v;
                if (root != null) return root;
            }
            return null;
        }

        FoxholeSite Survey(long ownerIdentityId, Vector3D pos, Vector3D charUp)
        {
            var up = GravityUp(pos, charUp);
            var site = new FoxholeSite { NearestForeignGridDistance = double.MaxValue };
            var probe = new BoundingBoxD(pos - up * 1.5 - 0.2, pos - up * 1.5 + 0.2);
            site.OnVoxel = VoxelAt(pos - up * 1.0) != null && MyAPIGateway.Session.VoxelMaps.GetVoxelMapWhoseBoundingBoxIntersectsBox(ref probe, null) != null;

            // Grid right under the feet?
            var hits = new List<VRage.Game.ModAPI.IHitInfo>();
            MyAPIGateway.Physics.CastRay(pos + up * 0.2, pos - up * (C.FoxholeDepth + 1), hits);
            site.GridBelow = hits.Any(h => h.HitEntity is IMyCubeGrid);

            foreach (var grid in World.InSphere(pos, C.FoxholeForeignGridClearance + 50).OfType<MyCubeGrid>())
            {
                if (grid.Physics == null) continue;
                bool foreign = grid.BigOwners.Count > 0 && !grid.BigOwners.Any(o => World.IsOwnerSide(ownerIdentityId, o));
                if (!foreign) continue;
                var closest = grid.PositionComp.WorldAABB.Distance(pos);
                if (closest < site.NearestForeignGridDistance) site.NearestForeignGridDistance = closest;
            }

            foreach (var zone in MySessionComponentSafeZones.SafeZones)
            {
                if (zone == null || !zone.Enabled) continue;
                // Any safe zone that forbids drilling at this spot blocks the foxhole.
                if (!zone.IsActionAllowed(VRage.Game.ObjectBuilders.Components.MySafeZoneAction.Drilling, 0L, null, null, pos)) site.InForeignSafeZone = true;
            }
            return site;
        }
    }
}
