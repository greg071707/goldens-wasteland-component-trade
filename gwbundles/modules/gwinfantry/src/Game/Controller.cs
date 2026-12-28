// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using GwInfantry.Core;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using SpaceEngineers.Game.Entities.Blocks;
using VRage.Game;
using Sandbox.Game.Entities.Cube;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwInfantry.Game
{
    /// <summary>Spawning, per-second order handling, death/respawn, offline storage and upkeep.</summary>
    public class Controller
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        readonly InfantryPlugin m_p;
        InfantryConfig C { get { return m_p.Config; } }
        NpcRegistry Reg { get { return m_p.Registry; } }

        readonly HashSet<ulong> m_wasOnline = new HashSet<ulong>();
        readonly HashSet<long> m_hooked = new HashSet<long>();
        readonly Dictionary<Guid, DateTime> m_nextArm = new Dictionary<Guid, DateTime>();
        readonly Dictionary<Guid, DateTime> m_digUntil = new Dictionary<Guid, DateTime>();
        readonly Dictionary<Guid, DateTime> m_digWalk = new Dictionary<Guid, DateTime>();
        DateTime m_lastCut;
        public readonly ProvocationLog Provoked = new ProvocationLog();
        // Bot player numbers by character, so a body that vanishes without a death event can still have its bot removed.
        readonly Dictionary<long, MyPlayer.PlayerId> m_serials = new Dictionary<long, MyPlayer.PlayerId>();
        // Bodies handed to the game for removal; closed by us on the next tick if the game didn't (e.g. still seated).
        readonly List<long> m_closeLater = new List<long>();
        // Dead soldiers' bodies, cleared once their backpack is out (see SweepCorpses).
        readonly List<KeyValuePair<long, DateTime>> m_corpses = new List<KeyValuePair<long, DateTime>>();
        const int CorpseMinutes = 5;

        public Controller(InfantryPlugin p) { m_p = p; }

        public static IReadOnlyList<string> StarterTools(InfantryConfig c) { return new[] { c.StarterWelder, c.StarterDrill }; }

        // ------------------------------------------------------------------ spawning

        /// <summary>Spawns the NPC's character with the starter kit (welder + drill) and the owner's faction. 0 on failure.</summary>
        public long Spawn(NpcRecord rec, MatrixD at, List<ItemStack> extraItems)
        {
            IMyNPCSpawnerSessionComponent spawner;
            if (!MyAPIGateway.Session.TryGetComponentByInterfaceType(out spawner) || spawner == null) { Log.Warn("GwInfantry: NPC spawner component missing."); return 0; }
            var fac = World.FactionOf(rec.OwnerIdentityId);
            if (fac == null) return 0;
            MyDefinitionId botDef;
            if (!MyDefinitionId.TryParse(C.BotDefinition, out botDef)) { Log.Warn("GwInfantry: bad BotDefinition " + C.BotDefinition); return 0; }
            // Don't put the soldier inside a wall or rock: find free space around the chest-height point.
            var probe = at.Translation + at.Up * 1.0;
            var free = Internals.FreeSpot(probe, 0.6f);
            if (!free.HasValue || Vector3D.Distance(free.Value, probe) > 6) { Log.Info("GwInfantry: no free space to place " + rec.Name + " near " + World.ToPos(at.Translation)); return 0; }
            var feet = free.Value - at.Up * 1.0;
            long id = spawner.SpawnBot(botDef, feet, at.Forward, at.Up, rec.Name, fac.Tag);
            var ch = World.Character(id);
            if (ch == null) return 0;
            var inv = ch.GetInventory();
            if (inv != null)
            {
                ch.SwitchToWeapon((MyDefinitionId?)null);
                inv.Clear(true);
                // No welder or drill: the game's combat AI fires whatever is in its hands, so soldiers only get those
                // for !npc weld / !npc dig (ManageTools). A rifle instead, unless the soldier brings its own.
                if (extraItems != null) foreach (var s in extraItems) World.Add(inv, s.ItemId, s.Amount);
                if (C.GiveStarterRifle && m_p.Gear.HeldRifle(ch) == null && !string.IsNullOrEmpty(C.StarterRifle) && World.Add(inv, C.StarterRifle, 1))
                {
                    var mag = m_p.Gear.AmmoFor(C.StarterRifle);
                    if (mag != null && C.StarterMagazines > 0) World.Add(inv, mag, C.StarterMagazines);
                }
                // HoldGun takes the rifle out on the next tick (not in the spawn tick).
            }
            rec.CharacterEntityId = id;
            rec.State = NpcState.Active;
            rec.CryoBlockEntityId = 0;
            Attach(rec, ch);
            ApplySuit(rec, ch);
            Internals.SetHealth(ch, C.Health, fill: true);
            if (!HasRifle(ch)) m_nextArm[rec.Id] = DateTime.UtcNow; // try cargo right away
            return id;
        }

        /// <summary>Hooks death and gives the soldier the infantry behavior tree. Safe to call again.</summary>
        public void Attach(NpcRecord rec, MyCharacter ch)
        {
            if (ch == null) return;
            Combat.MarkSoldier(ch.EntityId, true);
            Internals.UseInfantryTree(ch);
            if (m_hooked.Add(ch.EntityId)) ch.CharacterDied += OnDied;
            RememberSerial(ch);
        }

        void RememberSerial(MyCharacter ch)
        {
            if (ch == null || m_serials.ContainsKey(ch.EntityId)) return;
            var id = Internals.BotId(ch);
            if (id.HasValue) m_serials[ch.EntityId] = id.Value;
        }

        MyPlayer.PlayerId? TakeSerial(long characterEntityId, MyCharacter ch)
        {
            MyPlayer.PlayerId id;
            MyPlayer.PlayerId? result = m_serials.TryGetValue(characterEntityId, out id) ? id : Internals.BotId(ch);
            m_serials.Remove(characterEntityId);
            return result;
        }

        /// <summary>Removes a living soldier's body and its bot from the game, so the game can't respawn it by itself.</summary>
        void RemoveBody(MyCharacter ch)
        {
            var serial = TakeSerial(ch.EntityId, ch);
            if (Internals.RemoveBot(serial, removeCharacter: true)) m_closeLater.Add(ch.EntityId);
            else ch.Close();
        }

        public void Despawn(NpcRecord rec, bool keepGear)
        {
            var ch = World.Character(rec.CharacterEntityId);
            if (ch != null)
            {
                if (keepGear) rec.StoredItems = GearRules.ForBackpack(World.Items(ch.GetInventory()), StarterTools(C));
                // No RemovePilot here: a soldier pulled out of a seat or cryo pod and updated before it closes crashed
                // the server (NullReference in MyCharacterWeaponPositionComponent). Closing a seated body is safe.
                m_hooked.Remove(ch.EntityId);
                Internals.Forget(ch.EntityId);
                ch.CharacterDied -= OnDied;
                LeaveFaction(ch);
                RemoveBody(ch);
            }
            rec.CharacterEntityId = 0;
        }

        static void LeaveFaction(MyCharacter ch)
        {
            long npcId = ch.GetPlayerIdentityId();
            var f = npcId == 0 ? null : World.FactionOf(npcId);
            if (f != null) Sandbox.Game.Multiplayer.MyFactionCollection.KickMember(f.FactionId, npcId);
        }

        // Re-issuing Goto every second re-plans the path; only do it when the destination moved or the bot stopped.
        readonly Dictionary<Guid, Vector3D> m_lastDest = new Dictionary<Guid, Vector3D>();

        void MoveTo(NpcRecord rec, MyCharacter ch, Vector3D dest, float radius, bool aimAtTarget = false)
        {
            Vector3D last;
            bool same = Internals.IsNavigating(ch) && m_lastDest.TryGetValue(rec.Id, out last) && Vector3D.Distance(last, dest) < 2;
            if (!same)
            {
                m_lastDest[rec.Id] = dest;
                Internals.Goto(ch, dest, radius, null);
            }
            // Face the target while moving in a fight; otherwise face the way it walks instead of strafing.
            if (aimAtTarget) Internals.AimAtTarget(ch);
            else Internals.AimWithMovement(ch);
        }

        void Halt(NpcRecord rec, MyCharacter ch)
        {
            m_lastDest.Remove(rec.Id);
            Internals.Stop(ch);
        }

        // ------------------------------------------------------------------ the 1-second tick

        public void Tick(double seconds)
        {
            var online = World.OnlinePlayers();
            var now = DateTime.UtcNow;
            FinishRemovals();
            m_p.Seats.StepDismount();
            SweepCorpses(now);
            RunSpawnQueue(online, now);
            BuildFormations();
            RecordTrails(online);

            foreach (var steamId in online.Keys)
                if (!m_wasOnline.Contains(steamId)) OnOwnerJoined(online[steamId]);
            foreach (var steamId in m_wasOnline.ToList())
                if (!online.ContainsKey(steamId)) OnOwnerLeft(steamId);
            m_wasOnline.Clear();
            foreach (var k in online.Keys) m_wasOnline.Add(k);

            foreach (var rec in Reg.All.ToList())
            {
                IMyPlayer owner;
                bool isOn = online.TryGetValue(rec.OwnerSteamId, out owner);
                try
                {
                    if (isOn) Upkeep(rec, owner, now);
                    switch (rec.State)
                    {
                        case NpcState.Active: TickActive(rec, isOn ? owner : null, now); break;
                        case NpcState.Dead: TickDead(rec, owner, isOn, seconds); break;
                        case NpcState.InCryo: TickInCryo(rec, isOn ? owner : null); break;
                    }
                }
                catch (Exception e) { Log.Error(e, "GwInfantry: tick failed for " + rec.Name); }
            }
        }

        void TickActive(NpcRecord rec, IMyPlayer owner, DateTime now)
        {
            var ch = World.Character(rec.CharacterEntityId);
            if (ch == null || ch.Closed)
            {
                // Character vanished without a death event (cleanup, admin delete): treat as a death,
                // and take the bodiless bot out of the game so it can't come back on its own.
                Log.Warn("GwInfantry: " + rec.Name + "'s body disappeared without dying (removed by the game or another plugin); counted as a death.");
                Internals.RemoveBot(TakeSerial(rec.CharacterEntityId, null), removeCharacter: false);
                rec.CharacterEntityId = 0;
                MarkDead(rec, null);
                return;
            }
            if (ch.IsDead) return; // death event handles it
            // Before the offline check: a soldier loaded from the save while its owner is offline has no behavior tree yet,
            // and it must get one (a bot with no tree breaks world saves and downloads; BotSaveGuard covers that too).
            Internals.UseInfantryTree(ch);
            // Lent to a faction mate: follows them, even while the owner is offline.
            var leaderCh = LeaderCharacter(rec);
            if (owner == null && leaderCh == null)
            {
                // Owner offline (maybe a crash): stay on duty where they are for OfflineGraceSeconds, then pack up.
                SyncFaction(rec, ch);
                DateTime since;
                if (!m_offlineSince.TryGetValue(rec.OwnerSteamId, out since)) m_offlineSince[rec.OwnerSteamId] = since = now;
                if ((now - since).TotalSeconds < C.OfflineGraceSeconds) { Halt(rec, ch); return; }
                StoreForOffline(rec);
                return;
            }
            var ownerCh = leaderCh ?? owner.Character as MyCharacter;
            if (ownerCh == null || ownerCh.IsDead) { Internals.Stop(ch); return; }

            // A soldier on duty never belongs in a cryo pod; and its bot must be driving its body, or it just stands there.
            if (ch.Parent is Sandbox.Game.Entities.Blocks.MyCryoChamber) { PackUp(rec, "I ended up in a cryo pod, so I packed up. Type !npc deploy near a medical room."); return; }
            Internals.EnsureControl(ch, SerialOf(ch));
            if (CheckDetached(rec, ch, now)) return;
            Internals.SetHealth(ch, C.Health, fill: false);
            LimitJetpack(rec, ch, ownerCh, now);
            DuckUnderThings(rec, ch, now);
            UseDoors(rec, ch, now);
            if (rec.CopySkins) KeepDressed(rec, ch, ownerCh, now); // keeps soldiers dressed for players who joined since
            Internals.UseInfantryTree(ch);
            RememberSerial(ch);
            SyncFaction(rec, ch);
            ManageTools(rec, ch);
            AutoArm(rec, ch, now);
            Drive(rec, ch, ownerCh, now);
        }

        /// <summary>Soldiers in cryo wake up by themselves once their owner is back in the game with a living body.</summary>
        /// <summary>Cryo is gone (1.10.0): a soldier still recorded in a pod is packed up; !npc deploy brings it back at a medical room.</summary>
        void TickInCryo(NpcRecord rec, IMyPlayer owner)
        {
            PackUp(rec, null);
        }

        /// <summary>Takes the body out of the world (without pulling it out of any seat) and keeps the soldier packed up with its gear.</summary>
        void PackUp(NpcRecord rec, string tell)
        {
            Despawn(rec, keepGear: true);
            rec.State = NpcState.Stored;
            rec.Parked = true;
            rec.Stowed = false;
            rec.CryoBlockEntityId = 0;
            m_lastDest.Remove(rec.Id);
            if (tell != null) World.Tell(rec.OwnerIdentityId, rec.Name, tell);
            m_p.Save();
        }

        MyPlayer.PlayerId? SerialOf(MyCharacter ch)
        {
            MyPlayer.PlayerId id;
            return ch != null && m_serials.TryGetValue(ch.EntityId, out id) ? id : Internals.BotId(ch);
        }

        // ---------------------------------------------------------- rifle range

        /// <summary>Soldiers close in on a target only when it's beyond this (80% of the held rifle's reach).</summary>
        static double ApproachRange(MyCharacter ch)
        {
            var r = Combat.Installed ? Combat.HeldRifleRange(ch) : null;
            return r.HasValue ? Math.Max(45, r.Value * 0.8) : 45;
        }

        /// <summary>How far hostile mode looks for targets: HostileRange, or the held rifle's reach if that's farther.</summary>
        double SearchRange(MyCharacter ch)
        {
            var r = Combat.Installed ? Combat.HeldRifleRange(ch) : null;
            return Math.Max(C.HostileRange, r.HasValue ? r.Value : 0);
        }

        // ---------------------------------------------------------- lent soldiers (teams)

        /// <summary>Who the soldier follows: the faction mate it's lent to, else its owner (identity id).</summary>
        static long LeaderOf(NpcRecord r) { return r.LeaderIdentityId != 0 ? r.LeaderIdentityId : r.OwnerIdentityId; }

        /// <summary>The living, online faction mate a soldier is lent to; null when not lent or that player isn't here.</summary>
        MyCharacter LeaderCharacter(NpcRecord rec)
        {
            if (rec.LeaderIdentityId == 0) return null;
            var f = World.FactionOf(rec.OwnerIdentityId);
            if (f == null || !f.IsMember(rec.LeaderIdentityId)) { rec.LeaderIdentityId = 0; return null; } // left the faction: back to owner
            return World.CharacterOf(rec.LeaderIdentityId);
        }

        // ---------------------------------------------------------- detached bodies

        readonly Dictionary<Guid, int> m_detached = new Dictionary<Guid, int>();

        /// <summary>
        /// A soldier whose body has lost its bot (the game shows the unplugged icon; it stands there switched off) for
        /// 5 s gets a fresh body in the same spot, with its gear. True when it was replaced this tick.
        /// </summary>
        bool CheckDetached(NpcRecord rec, MyCharacter ch, DateTime now)
        {
            if (Internals.BodyHasBot(ch, SerialOf(ch))) { m_detached.Remove(rec.Id); return false; }
            int n;
            m_detached.TryGetValue(rec.Id, out n);
            m_detached[rec.Id] = ++n;
            if (n < 5) return false;
            // Far from every player the game can leave a bot idle/unlinked; that's harmless, so only replace a body
            // someone can actually see standing there switched off. Soldiers may stay away from players as long as they like.
            if (!AnyPlayerNear(ch.PositionComp.GetPosition(), C.DetachedRepairRange)) { m_detached[rec.Id] = 5; return false; }
            m_detached.Remove(rec.Id);
            Log.Warn("GwInfantry: " + rec.Name + " lost its AI; replacing its body.");
            PackUp(rec, "I lost contact, so I packed up with my gear. Type !npc deploy near a medical room.");
            return true;
        }

        static bool AnyPlayerNear(Vector3D pos, double range)
        {
            var players = new List<IMyPlayer>();
            GwBundles.Core.GwShared.GetPlayers(players, pl => !pl.IsBot && pl.Character != null);
            foreach (var pl in players)
                if (Vector3D.Distance(pl.Character.GetPosition(), pos) <= range) return true;
            return false;
        }

        void TickDead(NpcRecord rec, IMyPlayer owner, bool ownerOnline, double seconds)
        {
            double? dist = null;
            MyMedicalRoom room = null;
            if (ownerOnline && rec.RespawnSecondsLeft - seconds <= 0 && owner.Character != null)
            {
                double d;
                room = World.NearestMedRoom(rec.OwnerIdentityId, owner.Character.WorldMatrix.Translation, C.MedRoomRange, out d);
                if (room != null) dist = d;
            }
            var act = RespawnRules.OnTick(rec, ownerOnline, C.AutoRespawn ? dist : null, seconds, C);
            if (act == RespawnAction.RespawnNow) QueueSpawn(rec, () => { if (rec.State == NpcState.Dead) RespawnAt(rec, room); });
            else if (act == RespawnAction.NeedCommand && !C.AutoRespawn)
                World.Tell(rec.OwnerIdentityId, rec.Name, "I'm ready to come back. Get within " + C.MedRoomRange + " m of a medical room and type !npc respawn");
            else if (act == RespawnAction.NeedCommand)
                World.Tell(rec.OwnerIdentityId, rec.Name, "I'm ready, but there's no medical room within " + C.MedRoomRange + " m of you. Get near one and type !npc respawn");
        }

        public bool RespawnAt(NpcRecord rec, MyMedicalRoom room)
        {
            var m = World.MedRoomSpawn(room);
            if (Spawn(rec, m, rec.StoredItems) == 0)
            {
                World.Tell(rec.OwnerIdentityId, rec.Name, "Couldn't respawn at that medical room. Type !npc respawn to try again.");
                rec.State = NpcState.AwaitingRespawnCommand;
                return false;
            }
            rec.StoredItems = new List<ItemStack>();
            rec.Parked = false;
            rec.DiedAtUtc = null;
            rec.Order = new Order { Kind = OrderKind.Follow };
            World.Tell(rec.OwnerIdentityId, rec.Name, "Back on my feet at the medical room.");
            m_p.Save();
            return true;
        }

        // ------------------------------------------------------------------ orders

        // Formation: which slot each soldier takes, rebuilt every tick (see BuildFormations).
        readonly Dictionary<Guid, KeyValuePair<int, int>> m_slots = new Dictionary<Guid, KeyValuePair<int, int>>();
        readonly Dictionary<Guid, DateTime> m_nextScan = new Dictionary<Guid, DateTime>();
        readonly Dictionary<Guid, DateTime> m_nextEquip = new Dictionary<Guid, DateTime>();

        static bool IsFollowKind(OrderKind k) { return k == OrderKind.Follow || k == OrderKind.Recall || k == OrderKind.Exit; }

        /// <summary>Numbers each owner's walking soldiers within their group (all followers; or all holding the same spot).</summary>
        void BuildFormations()
        {
            m_slots.Clear();
            var groups = new Dictionary<string, List<NpcRecord>>();
            foreach (var r in Reg.All)
            {
                if (r.State != NpcState.Active) continue;
                var k = r.Order.Kind;
                string key;
                if (IsFollowKind(k)) key = LeaderOf(r) + "|follow";
                else if (k == OrderKind.Hold || k == OrderKind.Goto) key = r.OwnerSteamId + "|" + r.Order.Point;
                else continue;
                List<NpcRecord> g;
                if (!groups.TryGetValue(key, out g)) groups[key] = g = new List<NpcRecord>();
                g.Add(r);
            }
            foreach (var g in groups.Values)
            {
                g.Sort((a, b) => a.Id.CompareTo(b.Id));
                for (int i = 0; i < g.Count; i++) m_slots[g[i].Id] = new KeyValuePair<int, int>(i, g.Count);
            }
        }

        KeyValuePair<int, int> SlotOf(NpcRecord rec)
        {
            KeyValuePair<int, int> s;
            return m_slots.TryGetValue(rec.Id, out s) ? s : new KeyValuePair<int, int>(0, 1);
        }

        /// <summary>The owner's heading on the ground: where they're moving, or where they face when standing still.</summary>
        // The way each owner's formation faces. Follows the owner's walking direction; while the owner stands still it
        // stays put (it doesn't swing around as the owner looks about), so the soldiers stand still in formation.
        readonly Dictionary<long, Vector3D> m_heading = new Dictionary<long, Vector3D>();

        void Heading(MyCharacter owner, out Vector3D forward, out Vector3D right, out Vector3D up)
        {
            var pos = owner.PositionComp.GetPosition();
            up = World.UpAt(pos, owner.WorldMatrix.Up);
            var v = owner.Physics != null ? (Vector3D)owner.Physics.LinearVelocity : Vector3D.Zero;
            v -= up * Vector3D.Dot(v, up);
            Vector3D last;
            bool had = m_heading.TryGetValue(owner.EntityId, out last);
            if (v.LengthSquared() > 1.0) forward = v;
            else if (had) forward = last - up * Vector3D.Dot(last, up);
            else forward = owner.WorldMatrix.Forward - up * Vector3D.Dot(owner.WorldMatrix.Forward, up);
            if (forward.LengthSquared() < 1e-6) forward = Vector3D.CalculatePerpendicularVector(up);
            forward = Vector3D.Normalize(forward);
            m_heading[owner.EntityId] = forward;
            right = Vector3D.Normalize(Vector3D.Cross(forward, up));
        }

        Vector3D FollowSlot(NpcRecord rec, MyCharacter owner)
        {
            Vector3D f, r, u;
            Heading(owner, out f, out r, out u);
            var s = SlotOf(rec);
            var p = rec.FanOut
                ? FormationRules.FanSlot(World.ToPos(owner.PositionComp.GetPosition()), World.ToPos(-f), World.ToPos(r), s.Key, C.FanOutSpacing, C.FollowDistance)
                : FormationRules.FollowSlot(World.ToPos(owner.PositionComp.GetPosition()), World.ToPos(-f), World.ToPos(r), s.Key, s.Value, C.FormationSpacing, C.FollowDistance);
            return World.ToV(p);
        }

        // ---------------------------------------------------------- following: owner trails, formation checks, stuck detection

        // Each owner's recent path (oldest first), a point per metre walked, last ~120 m.
        readonly Dictionary<long, List<Pos>> m_trails = new Dictionary<long, List<Pos>>();
        readonly Dictionary<Guid, KeyValuePair<Vector3D, DateTime>> m_progress = new Dictionary<Guid, KeyValuePair<Vector3D, DateTime>>();
        readonly Dictionary<Guid, DateTime> m_stuckUntil = new Dictionary<Guid, DateTime>();

        void RecordTrails(Dictionary<ulong, IMyPlayer> online)
        {
            var seen = new HashSet<long>();
            foreach (var pl in online.Values)
            {
                var c = pl.Character as MyCharacter;
                if (c == null || c.IsDead) continue;
                seen.Add(c.EntityId);
                var pos = World.ToPos(c.PositionComp.GetPosition());
                List<Pos> t;
                if (!m_trails.TryGetValue(c.EntityId, out t)) m_trails[c.EntityId] = t = new List<Pos>();
                if (t.Count > 0)
                {
                    double d = t[t.Count - 1].DistanceTo(pos);
                    if (d > 40) t.Clear(); // respawned, teleported, or got in a fast vehicle: start a new trail
                    else if (d < 1.0) continue;
                }
                t.Add(pos);
                if (t.Count > 120) t.RemoveRange(0, t.Count - 120);
            }
            foreach (var k in m_trails.Keys.Where(k => !seen.Contains(k)).ToList()) m_trails.Remove(k);
        }

        /// <summary>
        /// Where a following soldier heads. In formation (!npc ffollow) its slot in the two columns, unless that slot is
        /// inside a wall, over a drop, on another floor than the owner, or the soldier just got stuck going there; then,
        /// and always for !npc follow, a spot on the owner's own path, in single file. That path goes up the same stairs
        /// and through the same doors the owner used.
        /// </summary>
        Vector3D FollowTarget(NpcRecord rec, MyCharacter owner, Vector3D me, DateTime now, out bool inFormation)
        {
            inFormation = false;
            var ownerPos = owner.PositionComp.GetPosition();
            DateTime stuck;
            bool wasStuck = m_stuckUntil.TryGetValue(rec.Id, out stuck) && now < stuck;
            bool atDoor = m_atDoor.Contains(rec.Id);
            if ((rec.Formation || rec.FanOut) && !wasStuck && !atDoor)
            {
                var slot = FollowSlot(rec, owner);
                if (SlotUsable(owner, ownerPos, slot, me)) { inFormation = true; return slot; }
            }
            var s = SlotOf(rec);
            // Single file; wider gaps at doors so the squad doesn't pile up in the doorway.
            double gap = atDoor ? Math.Max(C.DoorSpacing, 1.5) : Math.Max(1.5, C.FormationSpacing * 0.7);
            double back = C.FollowDistance + s.Key * gap;
            List<Pos> trail;
            if (!m_trails.TryGetValue(owner.EntityId, out trail)) trail = new List<Pos>();
            return World.ToV(FormationRules.TrailPoint(trail, World.ToPos(ownerPos), back));
        }

        // ------------------------------------------------------------------ doors

        readonly HashSet<Guid> m_atDoor = new HashSet<Guid>();
        static readonly HashSet<string> m_unknownGuns = new HashSet<string>();
        // Doors the soldiers opened, and when; closed again once nobody is near.
        readonly Dictionary<long, DateTime> m_openedDoors = new Dictionary<long, DateTime>();
        DateTime m_nextDoorClose;

        /// <summary>
        /// Notes whether the soldier is near a door (then it follows single file, DoorSpacing apart) and, while it is
        /// walking, opens a closed door of its owner's side within DoorOpenRange. Doors it opened shut again a few
        /// seconds after the last soldier is clear, so bases aren't left open (or venting air).
        /// </summary>
        void UseDoors(NpcRecord rec, MyCharacter ch, DateTime now)
        {
            m_atDoor.Remove(rec.Id);
            if (ch.Parent != null) return;
            var me = ch.PositionComp.GetPosition();
            var sphere = new BoundingSphereD(me, Math.Max(4, C.DoorOpenRange));
            var near = MyEntities.GetEntitiesInSphere(ref sphere);
            try
            {
                bool walking = Internals.IsNavigating(ch);
                foreach (var e in near)
                {
                    var door = e as Sandbox.ModAPI.IMyDoor;
                    if (door == null || door.Closed) continue;
                    m_atDoor.Add(rec.Id);
                    if (!walking || !door.IsFunctional || !door.Enabled) continue;
                    if (door.Status != Sandbox.ModAPI.Ingame.DoorStatus.Closed && door.Status != Sandbox.ModAPI.Ingame.DoorStatus.Closing) continue;
                    if (Vector3D.Distance(me, door.GetPosition()) > C.DoorOpenRange) continue;
                    if (door.OwnerId != 0 && !World.IsOwnerSide(rec.OwnerIdentityId, door.OwnerId)) continue;
                    door.OpenDoor();
                    m_openedDoors[door.EntityId] = now;
                }
            }
            finally { near.Clear(); }
            CloseDoorsBehind(now);
        }

        void CloseDoorsBehind(DateTime now)
        {
            if (m_openedDoors.Count == 0 || now < m_nextDoorClose) return;
            m_nextDoorClose = now.AddSeconds(1);
            foreach (var id in m_openedDoors.Keys.ToList())
            {
                var door = MyEntities.GetEntityById(id) as Sandbox.ModAPI.IMyDoor;
                if (door == null || door.Closed) { m_openedDoors.Remove(id); continue; }
                if ((now - m_openedDoors[id]).TotalSeconds < 4) continue;
                var pos = door.GetPosition();
                bool someoneThere = Reg.All.Any(r => r.State == NpcState.Active && World.Character(r.CharacterEntityId) is MyCharacter c && Vector3D.Distance(c.PositionComp.GetPosition(), pos) < 3);
                if (someoneThere) { m_openedDoors[id] = now; continue; }
                if (door.Status == Sandbox.ModAPI.Ingame.DoorStatus.Open || door.Status == Sandbox.ModAPI.Ingame.DoorStatus.Opening) door.CloseDoor();
                m_openedDoors.Remove(id);
            }
        }

        bool SlotUsable(MyCharacter owner, Vector3D ownerPos, Vector3D slot, Vector3D me)
        {
            var up = World.UpAt(ownerPos, owner.WorldMatrix.Up);
            // Owner and soldier on different levels (stairs, ramps, ladders): the flat formation doesn't fit.
            if (Math.Abs(Vector3D.Dot(me - ownerPos, up)) > 1.5) return false;
            var ownerChest = ownerPos + up * 1.2;
            var slotChest = slot + up * 1.2;
            IHitInfo hit;
            if (MyAPIGateway.Physics.CastRay(ownerChest, slotChest, out hit) && hit != null && !(hit.HitEntity is IMyCharacter)) return false; // wall between
            if (!MyAPIGateway.Physics.CastRay(slotChest, slot - up * 1.5, out hit) || hit == null) return false; // no floor there
            return true;
        }

        /// <summary>
        /// Soldiers walk. The jetpack stays on only when they really need it: no gravity, nothing under their feet
        /// (falling or over a drop), or stuck while their owner is well above or below them (cliff, ledge, shaft).
        /// </summary>
        void LimitJetpack(NpcRecord rec, MyCharacter ch, MyCharacter owner, DateTime now)
        {
            if (!Internals.JetpackOn(ch) || ch.Parent != null) return;
            var me = ch.PositionComp.GetPosition();
            var g = MyAPIGateway.Physics.CalculateNaturalGravityAt(me, out float _);
            if (g.LengthSquared() < 0.25) return; // space: flying is walking
            var up = -Vector3D.Normalize(g);
            IHitInfo hit;
            if (!MyAPIGateway.Physics.CastRay(me + up * 0.5, me - up * 4, out hit) || hit == null) return; // nothing to stand on
            DateTime stuck;
            bool wasStuck = m_stuckUntil.TryGetValue(rec.Id, out stuck) && now < stuck;
            if (wasStuck && Math.Abs(Vector3D.Dot(owner.PositionComp.GetPosition() - me, up)) > 6) return;
            Internals.JetpackOff(ch);
        }

        /// <summary>
        /// Crouches under low ceilings, pipes and vehicles (no headroom over the soldier, or stuck), and stands up again
        /// once there is room. The game itself refuses to stand a soldier up where it wouldn't fit.
        /// </summary>
        void DuckUnderThings(NpcRecord rec, MyCharacter ch, DateTime now)
        {
            if (ch.Parent != null || Internals.JetpackOn(ch)) return;
            var me = ch.PositionComp.GetPosition();
            var up = World.UpAt(me, ch.WorldMatrix.Up);
            IHitInfo hit;
            bool low = MyAPIGateway.Physics.CastRay(me + up * 0.4, me + up * 2.0, out hit) && hit != null && !(hit.HitEntity is IMyCharacter);
            if (!low)
            {
                // Something just ahead at head height but clear at waist height: a low gap to duck through.
                var fwd = ch.WorldMatrix.Forward;
                bool headBlocked = MyAPIGateway.Physics.CastRay(me + up * 1.6, me + up * 1.6 + fwd * 1.2, out hit) && hit != null && !(hit.HitEntity is IMyCharacter);
                bool waistClear = !(MyAPIGateway.Physics.CastRay(me + up * 0.6, me + up * 0.6 + fwd * 1.2, out hit) && hit != null);
                low = headBlocked && waistClear && Internals.IsNavigating(ch);
            }
            DateTime stuck;
            bool wasStuck = m_stuckUntil.TryGetValue(rec.Id, out stuck) && now < stuck;
            Internals.SetCrouch(ch, low || wasStuck);
        }

        /// <summary>Notices a soldier that hasn't moved a metre in 4 s while it should be walking; it then follows the owner's path for a while.</summary>
        void TrackProgress(NpcRecord rec, Vector3D me, double off, DateTime now)
        {
            if (off < 2.5) { m_progress.Remove(rec.Id); return; }
            KeyValuePair<Vector3D, DateTime> p;
            if (!m_progress.TryGetValue(rec.Id, out p) || Vector3D.Distance(p.Key, me) > 1.0)
            {
                m_progress[rec.Id] = new KeyValuePair<Vector3D, DateTime>(me, now);
                return;
            }
            if ((now - p.Value).TotalSeconds > 4)
            {
                m_stuckUntil[rec.Id] = now.AddSeconds(15);
                m_lastDest.Remove(rec.Id); // plan a fresh path
                m_progress.Remove(rec.Id);
            }
        }

        Vector3D SpreadSlot(NpcRecord rec, Vector3D center)
        {
            var up = World.UpAt(center, Vector3D.Up);
            var a = Vector3D.Normalize(Vector3D.CalculatePerpendicularVector(up));
            var b = Vector3D.Normalize(Vector3D.Cross(a, up));
            var s = SlotOf(rec);
            double gap = rec.Order.Spacing > 0 ? rec.Order.Spacing : rec.FanOut ? C.FanOutSpacing : C.FormationSpacing;
            return World.ToV(FormationRules.SpreadSlot(World.ToPos(center), World.ToPos(a), World.ToPos(b), s.Key, s.Value, gap));
        }

        void Drive(NpcRecord rec, MyCharacter ch, MyCharacter owner, DateTime now)
        {
            var me = ch.PositionComp.GetPosition();
            var ownerPos = owner.PositionComp.GetPosition();
            double toOwner = Vector3D.Distance(me, ownerPos);
            bool seated = ch.Parent is MyCockpit;
            Combat.MarkHostile(ch.EntityId, rec.Hostile);
            bool fighting = Internals.HasTarget(ch);

            if (seated)
            {
                if (rec.Order.Kind != OrderKind.Board && rec.Order.Kind != OrderKind.Exit) rec.Order = new Order { Kind = OrderKind.Board };
                return; // stays put (SeatLock stops the combat AI standing up); any other order gets them out
            }
            if (rec.Order.Kind == OrderKind.Board) rec.Order = new Order { Kind = OrderKind.Follow }; // seat gone or left it

            // Neutrals who shot the owner recently are fair game (only those).
            if (!fighting)
            {
                foreach (var attacker in Provoked.ActiveFor(rec.OwnerIdentityId, now, C))
                {
                    var target = FindCharacterOf(attacker, me, C.AttackRange);
                    if (target != null && Internals.SetTarget(ch, target)) { fighting = true; break; }
                }
            }
            // Hostile mode: go looking for enemy players, soldiers, NPCs and grids nearby.
            if (!fighting && rec.Hostile && rec.Order.Kind != OrderKind.Weld && rec.Order.Kind != OrderKind.Dig && rec.Order.Kind != OrderKind.Recall && rec.Order.Kind != OrderKind.Embark)
                fighting = PickHostileTarget(rec, ch, me, now);

            if (!fighting && !m_blockTargets.ContainsKey(rec.Id)) HoldGun(rec, ch, now);
            else if (fighting && !m_blockTargets.ContainsKey(rec.Id))
            {
                RifleBeyondRocketRange(rec, ch, me);
                if (C.LeadAim && !seated) m_aimers[ch.EntityId] = ch;
            }
            else if (Internals.HoldingTool(ch)) FightWithGun(rec, ch);
            bool shootingBlock = ShootBlock(rec, ch, me);

            switch (rec.Order.Kind)
            {
                case OrderKind.Follow:
                case OrderKind.Recall:
                case OrderKind.Exit:
                {
                    if (rec.Order.Kind == OrderKind.Recall && fighting) { Internals.ClearTarget(ch); fighting = false; }
                    if (fighting && toOwner > C.FollowLeash) { Internals.ClearTarget(ch); fighting = false; }
                    if (!fighting && rec.Order.Kind == OrderKind.Follow && m_p.Gear.StepBackpack(rec, ch)) return;
                    bool inFormation;
                    var slot = FollowTarget(rec, owner, me, now, out inFormation);
                    double off = Vector3D.Distance(me, slot);
                    TrackProgress(rec, me, off, now);
                    if (fighting)
                    {
                        // Keep up with the owner while shooting: walk to the slot facing the target once it falls behind.
                        if (off > C.FollowDistance * 2) MoveTo(rec, ch, slot, 1.5f, aimAtTarget: true);
                        return;
                    }
                    // Hysteresis: walk once more than 2.5 m off the slot, stop within 1 m; in between keep doing what it was.
                    bool walking = Internals.IsNavigating(ch);
                    if (off > 2.5 || (walking && off > 1)) MoveTo(rec, ch, slot, 0.8f);
                    else
                    {
                        Halt(rec, ch);
                        // Idle: stand on the spot looking the way the formation faces.
                        Vector3D f, r, u;
                        Heading(owner, out f, out r, out u);
                        if (rec.Formation && !rec.FanOut && rec.Order.Kind == OrderKind.Follow)
                        {
                            // !npc ffollow: look where the player is looking (left/right, kept level).
                            var look = owner.GetHeadMatrix(true).Forward;
                            var flat = look - u * Vector3D.Dot(look, u);
                            if (flat.LengthSquared() > 0.01) f = Vector3D.Normalize(flat);
                        }
                        Internals.FaceToward(ch, me + f * 30 + u * 1.5);
                        m_progress.Remove(rec.Id);
                        if (rec.Order.Kind != OrderKind.Follow) rec.Order = new Order { Kind = OrderKind.Follow };
                    }
                    return;
                }

                case OrderKind.Hold:
                case OrderKind.Goto:
                {
                    var spot = SpreadSlot(rec, World.ToV(rec.Order.Point));
                    if (fighting)
                    {
                        // Hostile mode presses towards targets out of rifle range, but never more than HostileRange from its spot.
                        Vector3D tp;
                        if (rec.Hostile && Internals.TargetPosition(ch, out tp) && Vector3D.Distance(me, tp) > ApproachRange(ch) && Vector3D.Distance(spot, tp) < SearchRange(ch))
                            MoveTo(rec, ch, tp, 30f, aimAtTarget: true);
                        return;
                    }
                    if (Vector3D.Distance(me, spot) > 2) MoveTo(rec, ch, spot, 1f);
                    else Halt(rec, ch);
                    return;
                }

                case OrderKind.Attack:
                {
                    if (!(MyEntities.GetEntityById(rec.Order.TargetEntityId) is MyCharacter))
                    {
                        // A block on an enemy grid (!npc attack aimed at a grid).
                        var blk = AttackBlock(rec);
                        if (blk == null || Vector3D.Distance(me, BlockPos(blk)) > C.AttackRange)
                        {
                            StopBlock(rec, ch);
                            World.Tell(rec.OwnerIdentityId, rec.Name, "Block destroyed or out of range. Following you.");
                            rec.Order = new Order { Kind = OrderKind.Follow };
                            return;
                        }
                        m_blockTargets[rec.Id] = blk;
                        if (!shootingBlock && Vector3D.Distance(me, BlockPos(blk)) > ApproachRange(ch) * 0.9) MoveTo(rec, ch, BlockPos(blk), 30f);
                        return;
                    }
                    var t = World.Character(rec.Order.TargetEntityId);
                    if (t == null || t.IsDead || Vector3D.Distance(me, t.PositionComp.GetPosition()) > C.AttackRange)
                    {
                        if (t != null && !t.IsDead) Internals.ClearTarget(ch);
                        World.Tell(rec.OwnerIdentityId, rec.Name, "Target down or out of range. Following you.");
                        rec.Order = new Order { Kind = OrderKind.Follow };
                        return;
                    }
                    if (!fighting) Internals.SetTarget(ch, t);
                    if (Vector3D.Distance(me, t.PositionComp.GetPosition()) > ApproachRange(ch)) MoveTo(rec, ch, t.PositionComp.GetPosition(), 30f, aimAtTarget: true);
                    return;
                }

                case OrderKind.Weld:
                    if (fighting) return;
                    m_p.Weld.Step(rec, ch);
                    return;

                case OrderKind.Embark:
                {
                    // Command map: walk to the vehicle and take a free seat once close (fights on the way if shot at).
                    if (fighting) return;
                    Vector3D seatPos;
                    var r = m_p.Seats.StepEmbark(rec, ch, me, out seatPos);
                    if (r == SeatService.EmbarkStep.Walk) MoveTo(rec, ch, seatPos, 1.5f);
                    else if (r == SeatService.EmbarkStep.Failed) { Halt(rec, ch); rec.Order = new Order { Kind = OrderKind.Hold, Point = World.ToPos(me) }; }
                    return;
                }

                case OrderKind.Dig:
                    if (fighting) return;
                    DateTime until;
                    if (!m_digUntil.TryGetValue(rec.Id, out until))
                    {
                        // Walk to its own spot first (set by !npc dig so the pits don't overlap); give up after 20 s.
                        var spot = World.ToV(rec.Order.Point);
                        if (!spot.Equals(Vector3D.Zero) && Vector3D.Distance(me, spot) > 1.2)
                        {
                            DateTime walking;
                            if (!m_digWalk.TryGetValue(rec.Id, out walking)) m_digWalk[rec.Id] = walking = now;
                            if ((now - walking).TotalSeconds < 20) { MoveTo(rec, ch, spot, 0.5f); return; }
                        }
                        m_digWalk.Remove(rec.Id);
                        Internals.Stop(ch);
                        var why = m_p.Foxhole.Begin(rec, ch);
                        if (why != null)
                        {
                            World.Tell(rec.OwnerIdentityId, rec.Name, why);
                            rec.Order = new Order { Kind = OrderKind.Hold, Point = World.ToPos(me) };
                            return;
                        }
                        m_digUntil[rec.Id] = now.AddSeconds(5);
                    }
                    else if (now >= until)
                    {
                        // One pit per second at most: several voxel cuts in the same tick left only one hole.
                        if ((now - m_lastCut).TotalSeconds < 0.9) return;
                        m_lastCut = now;
                        m_digUntil.Remove(rec.Id);
                        m_p.Foxhole.Finish(rec, ch);
                        // Hold at the bottom of the pit, or the soldier would climb back out to where it stood.
                        rec.Order = new Order { Kind = OrderKind.Hold, Point = World.ToPos(m_p.Foxhole.Bottom(me, ch.WorldMatrix.Up)) };
                        World.Tell(rec.OwnerIdentityId, rec.Name, "Foxhole dug. Holding here.");
                    }
                    return;
            }
        }


        /// <summary>
        /// Hostile mode target pick (every 2 s): the nearest enemy character (players, their soldiers, pirates,
        /// wildlife) within HostileRange, else the nearest working block of an enemy grid, weapons first.
        /// Enemy = hostile to the owner's faction; neutrals and allies are never picked here.
        /// </summary>
        bool PickHostileTarget(NpcRecord rec, MyCharacter ch, Vector3D me, DateTime now)
        {
            DateTime next;
            if (m_nextScan.TryGetValue(rec.Id, out next) && now < next) return false;
            m_nextScan[rec.Id] = now.AddSeconds(2);
            double range = SearchRange(ch);
            var near = World.InSphere(me, range);

            MyCharacter bestChar = null;
            double bestD = double.MaxValue;
            foreach (var c in near.OfType<MyCharacter>())
            {
                if (c == ch || c.IsDead) continue;
                long id = c.GetPlayerIdentityId();
                if (id == 0 || World.RelationTo(rec.OwnerIdentityId, id) != Relation.Hostile) continue;
                double d = Vector3D.Distance(me, c.PositionComp.GetPosition());
                if (d < bestD) { bestD = d; bestChar = c; }
            }
            if (bestChar != null) { if (m_blockTargets.Remove(rec.Id)) WeaponLock.Force(ch, null); return Internals.SetTarget(ch, bestChar); }

            MyCubeBlock bestBlock = null;
            double bestScore = double.MaxValue;
            // Out to 1.2 km there can be many grids: only look at blocks of the 3 nearest enemy grids.
            var enemyGrids = near.OfType<MyCubeGrid>()
                .Where(g => g.Physics != null && g.BigOwners.Count > 0 && World.RelationTo(rec.OwnerIdentityId, g.BigOwners[0]) == Relation.Hostile)
                .OrderBy(g => Vector3D.Distance(me, g.PositionComp.WorldVolume.Center) - g.PositionComp.WorldVolume.Radius)
                .Take(3);
            foreach (var g in enemyGrids)
            {
                foreach (var b in g.GetFatBlocks())
                {
                    if (!b.IsFunctional) continue;
                    double d = Vector3D.Distance(me, b.PositionComp.GetPosition());
                    if (d > range) continue;
                    double score = d - (b is Sandbox.Game.Weapons.MyUserControllableGun ? 1000 : 0);
                    if (score < bestScore) { bestScore = score; bestBlock = b; }
                }
            }
            if (bestBlock == null) return false;
            m_blockTargets[rec.Id] = bestBlock.SlimBlock;
            Internals.SetTargetBlock(ch, bestBlock.SlimBlock);
            return true;
        }

        // ------------------------------------------------------------------ shooting grids

        // The game's combat AI only shoots characters (its grid branches are pruned: they made soldiers hide and wander),
        // so the plugin aims and pulls the trigger itself at enemy blocks picked by hostile mode or !npc attack.
        readonly Dictionary<Guid, MySlimBlock> m_blockTargets = new Dictionary<Guid, MySlimBlock>();

        static bool BlockGone(MySlimBlock b)
        {
            return b == null || b.IsDestroyed || b.CubeGrid == null || b.CubeGrid.Closed || b.CubeGrid.MarkedForClose
                || (b.FatBlock != null && (b.FatBlock.Closed || !b.FatBlock.IsFunctional));
        }

        static Vector3D BlockPos(MySlimBlock b) { return b.CubeGrid.GridIntegerToWorld(b.Position); }

        void StopBlock(NpcRecord rec, MyCharacter ch)
        {
            m_fire.Remove(rec.Id);
            if (m_blockTargets.Remove(rec.Id) && ch != null) { Internals.StopShooting(ch); WeaponLock.Force(ch, null); }
        }

        /// <summary>True while the soldier is shooting its block target (in range, in sight, gun in hand).</summary>
        bool ShootBlock(NpcRecord rec, MyCharacter ch, Vector3D me)
        {
            MySlimBlock b;
            if (!m_blockTargets.TryGetValue(rec.Id, out b)) return false;
            if (BlockGone(b) || (!rec.Hostile && rec.Order.Kind != OrderKind.Attack)) { StopBlock(rec, ch); return false; }
            var pos = BlockPos(b);
            double dist = Vector3D.Distance(me, pos);
            // Rockets first against grids (in launcher range, not so close the blast hits the soldier), rifle otherwise.
            var launcher = m_p.Gear.LauncherWithRockets(ch);
            bool rockets = launcher != null && dist >= C.LauncherMinRange && dist <= m_p.Gear.LauncherRange(launcher);
            bool holdingGun = Internals.HoldingGun(ch);
            bool holdingLauncher = holdingGun && Internals.HoldingLauncher(ch);
            var want = rockets ? launcher : m_p.Gear.HeldRifle(ch);
            WeaponLock.Force(ch, want);
            if (!holdingGun || (rockets && !Internals.IsHolding(ch, launcher)) || (!rockets && holdingLauncher))
            {
                m_fire.Remove(rec.Id);
                Internals.StopShooting(ch);
                if (want != null) Internals.EquipGun(ch, want);
                return false;
            }
            double range = rockets ? m_p.Gear.LauncherRange(launcher) : (Combat.Installed ? (Combat.HeldRifleRange(ch) ?? 100f) : 100f);
            if (dist > range || !CanSee(ch, me, b.CubeGrid, pos))
            {
                m_fire.Remove(rec.Id);
                Internals.StopShooting(ch);
                return false;
            }
            m_fire[rec.Id] = new FireOrder { Ch = ch, Block = b, Rocket = rockets };
            return true;
        }

        readonly Dictionary<long, MyCharacter> m_aimers = new Dictionary<long, MyCharacter>();
        readonly List<long> m_aimDone = new List<long>();

        /// <summary>
        /// Every game tick, for soldiers the game's AI has fighting a player/NPC: point the aim where the round will meet
        /// the target. The game leads targets as if every round flew at a fixed speed, so rockets (which speed up, and
        /// fall in gravity) and slow modded rounds landed in front of or behind a moving target. This aims at the chest,
        /// leading by the real flight time of the held gun's round, relative to the soldier's own motion. The game's
        /// ShootTarget then fires whenever that aim is on target, exactly as before.
        /// </summary>
        public void UpdateAim()
        {
            if (m_aimers.Count == 0) return;
            m_aimDone.Clear();
            foreach (var kv in m_aimers)
            {
                var ch = kv.Value;
                if (ch == null || ch.Closed || ch.MarkedForClose || ch.IsDead || ch.Parent != null || !Internals.HoldingGun(ch)) { m_aimDone.Add(kv.Key); continue; }
                var t = Internals.TargetCharacter(ch);
                if (t == null) { m_aimDone.Add(kv.Key); continue; }
                var chest = t.PositionComp.GetPosition() + t.WorldMatrix.Up * (t.IsCrouching ? 0.8 : 1.2);
                var vel = t.Physics != null ? t.Physics.LinearVelocity : Vector3.Zero;
                if (t.Parent != null) vel = Internals.VelocityAt(t.GetTopMostParent() as VRage.Game.Entity.MyEntity, chest);
                Internals.FaceToward(ch, Internals.LeadPoint(ch, chest, vel));
            }
            foreach (var id in m_aimDone) m_aimers.Remove(id);
        }

        class FireOrder { public MyCharacter Ch; public MySlimBlock Block; public bool Rocket; }
        readonly Dictionary<Guid, FireOrder> m_fire = new Dictionary<Guid, FireOrder>();
        readonly List<Guid> m_fireDone = new List<Guid>();

        /// <summary>
        /// Every game tick, for soldiers shooting a grid: aim at the block (leading a moving grid; rockets also aimed
        /// above it by their drop in gravity) and pull the trigger only once the aim has settled on it (rockets 1 degree,
        /// rifles AimToleranceDeg). The once-a-second tick picks the target and gun; this does the shooting.
        /// </summary>
        public void UpdateFire()
        {
            if (m_fire.Count == 0) return;
            m_fireDone.Clear();
            foreach (var kv in m_fire)
            {
                var o = kv.Value;
                var ch = o.Ch;
                if (ch == null || ch.Closed || ch.MarkedForClose || ch.IsDead) { m_fireDone.Add(kv.Key); continue; }
                if (BlockGone(o.Block) || !m_blockTargets.ContainsKey(kv.Key)) { Internals.StopShooting(ch); m_fireDone.Add(kv.Key); continue; }
                var grid = o.Block.CubeGrid;
                var bp = BlockPos(o.Block);
                var aim = Internals.LeadPoint(ch, bp, Internals.VelocityAt(grid, bp));
                Internals.FaceToward(ch, aim);
                // Fire as soon as the aim is on the block (a block is a big target: 1.25 m large grid, half that small).
                double half = Math.Max(0.4, o.Block.CubeGrid.GridSize * 0.6);
                double d = Math.Max(1.0, Vector3D.Distance(ch.PositionComp.GetPosition(), aim));
                double tol = Math.Max(Math.Max(0.5, C.AimToleranceDeg), MathHelper.ToDegrees(Math.Atan(half / d)));
                if (Internals.AimErrorDeg(ch, aim) <= tol) Internals.StartShooting(ch);
                else Internals.StopShooting(ch);
            }
            foreach (var id in m_fireDone) m_fire.Remove(id);
        }

        static bool CanSee(MyCharacter ch, Vector3D me, MyCubeGrid grid, Vector3D pos)
        {
            var eye = me + ch.WorldMatrix.Up * 1.6;
            var hits = new List<IHitInfo>();
            MyAPIGateway.Physics.CastRay(eye, pos, hits);
            foreach (var h in hits)
            {
                var e = h.HitEntity;
                if (e == null || e == ch) continue;
                var top = e.GetTopMostParent();
                return top == grid || e == grid;
            }
            return true;
        }

        /// <summary>!npc attack on a grid: that block becomes the soldier's target.</summary>
        static MySlimBlock AttackBlock(NpcRecord rec)
        {
            var grid = MyEntities.GetEntityById(rec.Order.TargetEntityId) as MyCubeGrid;
            if (grid == null || grid.Closed) return null;
            var b = grid.GetCubeBlock(grid.WorldToGridInteger(World.ToV(rec.Order.Point)));
            return BlockGone(b) ? null : b;
        }

        /// <summary>Soldiers carry their rifle out while walking (not while welding or digging).</summary>
        readonly HashSet<Guid> m_toldNoGun = new HashSet<Guid>();

        /// <summary>
        /// In a fight the game's AI sometimes takes out the welder or drill and "welds" the enemy. Swap to the rifle;
        /// with no rifle, put the tool away (and tell the owner once).
        /// </summary>
        void FightWithGun(NpcRecord rec, MyCharacter ch)
        {
            var gun = m_p.Gear.HeldRifle(ch);
            var ammo = gun == null ? null : m_p.Gear.AmmoFor(gun);
            if (gun != null && (ammo == null || World.Count(ch.GetInventory(), ammo) > 0)) { Internals.EquipGun(ch, gun); return; }
            ch.SwitchToWeapon((MyDefinitionId?)null);
            if (m_toldNoGun.Add(rec.Id))
                World.Tell(rec.OwnerIdentityId, rec.Name, "I'm in a fight with no rifle or ammo. Put rifles and magazines in a container near me, or type !npc arm.");
        }

        /// <summary>
        /// Welder only during !npc weld, drill only during !npc dig; otherwise neither is in the soldier's inventory, so
        /// the game's combat AI can't take one out and "shoot" an enemy with it. A tool in its hands is put away first
        /// and taken out of the inventory on a later tick.
        /// </summary>
        void ManageTools(NpcRecord rec, MyCharacter ch)
        {
            var inv = ch.GetInventory();
            if (inv == null) return;
            NeedTool(ch, inv, C.StarterWelder, rec.Order.Kind == OrderKind.Weld);
            NeedTool(ch, inv, C.StarterDrill, rec.Order.Kind == OrderKind.Dig);
            // Has a better gun now (e.g. a modded rifle): hand back the free starter rifle, after switching off it,
            // so neither this code nor the game's own weapon pick ever takes the vanilla one again.
            var best = m_p.Gear.HeldRifle(ch);
            if (best != null && !string.IsNullOrEmpty(C.StarterRifle) && best != C.StarterRifle && World.Count(inv, C.StarterRifle) > 0)
            {
                // Put whatever gun is out away first (we can't always tell which one it is), take the starter rifle out
                // of the inventory on a later tick, then HoldGun draws the better gun right away.
                if (Internals.HoldingGun(ch) && !Internals.IsHolding(ch, best)) { ch.SwitchToWeapon((MyDefinitionId?)null); return; }
                inv.RemoveItemsOfType(World.Count(inv, C.StarterRifle), World.DefId(C.StarterRifle));
                m_nextEquip[rec.Id] = DateTime.UtcNow;
                Log.Info("GwInfantry: " + rec.Name + " switched to its " + best.Split('/')[1] + "; starter rifle handed back.");
            }
            // A gun in its hands that isn't in its inventory was handed out by the game at spawn (the bot definition's
            // starting rifle, launcher bundles). Put it away so soldiers only use guns they really carry.
            if (Internals.HoldingGun(ch) && rec.Order.Kind != OrderKind.Weld && rec.Order.Kind != OrderKind.Dig)
            {
                var held = Internals.HeldItemId(ch);
                bool carries = World.Items(inv).Any(s => s.ItemId.StartsWith("PhysicalGunObject/") && Internals.IsHolding(ch, s.ItemId));
                if (held != null && !carries)
                {
                    ch.SwitchToWeapon((MyDefinitionId?)null);
                    m_nextEquip[rec.Id] = DateTime.UtcNow;
                    if (m_freeGunLogged.Add(rec.Id)) Log.Info("GwInfantry: " + rec.Name + " was holding a " + held.Split('/').Last() + " it doesn't carry (game spawn gear); put away.");
                }
            }
            foreach (var it in World.Items(inv))
            {
                if (!it.ItemId.StartsWith("PhysicalGunObject/") || it.ItemId == C.StarterWelder || it.ItemId == C.StarterDrill || m_p.Gear.IsGun(it.ItemId)) continue;
                if (m_unknownGuns.Add(it.ItemId))
                    Log.Warn("GwInfantry: " + it.ItemId + " isn't recognised as a gun (its weapon definition lists no magazine). Add it to RifleItemIds in GwInfantry.json if soldiers should use it.");
            }
        }

        static void NeedTool(MyCharacter ch, Sandbox.Game.MyInventory inv, string itemId, bool want)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            int n = World.Count(inv, itemId);
            if (want) { if (n == 0) World.Add(inv, itemId, 1); return; }
            if (n == 0) return;
            if (Internals.HoldingTool(ch)) { ch.SwitchToWeapon((MyDefinitionId?)null); return; }
            inv.RemoveItemsOfType(n, World.DefId(itemId));
        }

        /// <summary>
        /// The game's AI draws the launcher against any player 50 m or more away and then just holds it while the target
        /// is too far for a rocket. Past the rocket's range the soldier uses its rifle instead (WeaponLock keeps the game
        /// from drawing the launcher again until the target is in rocket range).
        /// </summary>
        void RifleBeyondRocketRange(NpcRecord rec, MyCharacter ch, Vector3D me)
        {
            if (!Internals.HoldingLauncher(ch) || Internals.Reloading(ch)) return;
            Vector3D tp;
            if (!Internals.TargetPosition(ch, out tp)) return;
            var held = Internals.HeldItemId(ch);
            double r = held != null ? m_p.Gear.LauncherRange(held) : 0;
            if (r <= 0 || Vector3D.Distance(me, tp) <= r) return;
            var rifle = m_p.Gear.HeldRifle(ch);
            if (rifle != null) Internals.EquipGun(ch, rifle);
        }

        void HoldGun(NpcRecord rec, MyCharacter ch, DateTime now)
        {
            if (rec.Order.Kind == OrderKind.Weld || rec.Order.Kind == OrderKind.Dig) return;
            DateTime next;
            if (m_nextEquip.TryGetValue(rec.Id, out next) && now < next) return;
            m_nextEquip[rec.Id] = now.AddSeconds(5);
            var gun = m_p.Gear.HeldRifle(ch);
            if (gun == null) return;
            if (Internals.IsHolding(ch, gun)) return;
            Internals.EquipGun(ch, gun);
        }

        static MyCharacter FindCharacterOf(long identityId, Vector3D near, double range)
        {
            var players = new List<IMyPlayer>();
            GwBundles.Core.GwShared.GetPlayers(players, p => p.IdentityId == identityId);
            var c = players.Count > 0 ? players[0].Character as MyCharacter : null;
            if (c == null || c.IsDead || Vector3D.Distance(c.PositionComp.GetPosition(), near) > range) return null;
            return c;
        }

        void SyncFaction(NpcRecord rec, MyCharacter ch)
        {
            var ownerFac = World.FactionOf(rec.OwnerIdentityId);
            long npcId = ch.GetPlayerIdentityId();
            if (npcId == 0) return;
            var npcFac = World.FactionOf(npcId);
            if (ownerFac == null)
            {
                // Owner left their faction: the soldier must not stay in the old one (and maybe shoot its owner). Off duty until deploy.
                World.Tell(rec.OwnerIdentityId, rec.Name, "You left your faction, so I'm off duty. Join a faction and type !npc deploy.");
                StoreForOffline(rec);
                return;
            }
            if (npcFac != null && npcFac.FactionId == ownerFac.FactionId) return;
            Log.Info("GwInfantry: " + rec.Name + " was in " + (npcFac == null ? "no faction" : npcFac.Tag) + "; moved back to " + ownerFac.Tag + ".");
            if (npcFac != null) Sandbox.Game.Multiplayer.MyFactionCollection.KickMember(npcFac.FactionId, npcId);
            MySession.Static.Factions.AddPlayerToFactionServer(npcId, ownerFac.FactionId);
        }

        // ------------------------------------------------------------------ gear

        public bool HasRifle(MyCharacter ch) { return m_p.Gear.HeldRifle(ch) != null; }

        void AutoArm(NpcRecord rec, MyCharacter ch, DateTime now)
        {
            DateTime next;
            if (!m_nextArm.TryGetValue(rec.Id, out next) || now < next) return;
            m_nextArm.Remove(rec.Id);
            var reply = m_p.Gear.TryArm(rec, ch);
            if (HasRifle(ch)) { m_toldUnarmed.Remove(rec.Id); return; }
            // Keep trying every minute (you may stock a container later), but only say so once.
            m_nextArm[rec.Id] = now.AddSeconds(60);
            if (m_toldUnarmed.Add(rec.Id)) World.Tell(rec.OwnerIdentityId, rec.Name, reply);
        }

        readonly HashSet<Guid> m_toldUnarmed = new HashSet<Guid>();

        // ------------------------------------------------------------------ death

        void OnDied(MyCharacter ch)
        {
            try
            {
                var rec = Reg.FindByCharacter(ch.EntityId);
                var serial = TakeSerial(ch.EntityId, ch);
                m_hooked.Remove(ch.EntityId);
                Internals.Forget(ch.EntityId);
                ch.CharacterDied -= OnDied;
                if (rec == null) return;
                // Drop the free starter tools so dying can't be used to farm them. The rest goes into the death backpack.
                var inv = ch.GetInventory();
                if (inv != null)
                    foreach (var tool in StarterTools(C).Concat(string.IsNullOrEmpty(C.StarterRifle) ? new string[0] : new[] { C.StarterRifle }))
                        if (World.Count(inv, tool) > 0) inv.RemoveItemsOfType(1, World.DefId(tool));
                MarkDead(rec, ch);
                // The plugin respawns soldiers itself, so the dead bot must go: otherwise the game may respawn it too
                // (a second, uncontrolled soldier), and it keeps counting toward the bot limit. The body stays for now.
                Internals.RemoveBot(serial, removeCharacter: false);
                m_corpses.Add(new KeyValuePair<long, DateTime>(ch.EntityId, DateTime.UtcNow.AddMinutes(CorpseMinutes)));
            }
            catch (Exception e) { Log.Error(e, "GwInfantry: death handling failed"); }
        }

        void MarkDead(NpcRecord rec, MyCharacter body)
        {
            rec.State = NpcState.Dead;
            rec.RespawnSecondsLeft = C.RespawnSeconds;
            rec.DiedAtUtc = DateTime.UtcNow;
            rec.BackpackPos = body != null ? (Pos?)World.ToPos(body.PositionComp.GetPosition()) : null;
            rec.BackpackEntityId = 0;
            rec.CharacterEntityId = 0;
            m_digUntil.Remove(rec.Id);
            World.Tell(rec.OwnerIdentityId, rec.Name, C.AutoRespawn ? "I'm down! Back in " + C.RespawnSeconds + " s at a medical room near you." : "I'm down! In " + C.RespawnSeconds + " s you can bring me back: !npc respawn near a medical room.");
            m_p.Save();
        }

        // ------------------------------------------------------------------ owner offline / online

        void OnOwnerLeft(ulong steamId)
        {
            // Nothing packs up yet: TickActive gives the owner OfflineGraceSeconds to come back (game crash).
            if (!m_offlineSince.ContainsKey(steamId)) m_offlineSince[steamId] = DateTime.UtcNow;
        }

        void StoreForOffline(NpcRecord rec)
        {
            var ch = World.Character(rec.CharacterEntityId);
            if (ch == null) { rec.State = NpcState.Stored; rec.CharacterEntityId = 0; return; }
            // Packed up, gear and all; !npc deploy brings them back next to the owner. (No cryo pods: soldiers left
            // seated in pods came back from a restart in the wrong faction.)
            Despawn(rec, keepGear: true);
            rec.State = NpcState.Stored;
            rec.Parked = true;
            m_p.Save();
        }

        readonly Dictionary<ulong, DateTime> m_offlineSince = new Dictionary<ulong, DateTime>();

        void OnOwnerJoined(IMyPlayer owner)
        {
            m_offlineSince.Remove(owner.SteamUserId);
            var mine = Reg.ForOwner(owner.SteamUserId);
            int parked = mine.Count(r => r.State == NpcState.Stored && r.Parked);
            int down = mine.Count(r => (r.State == NpcState.Stored && !r.Parked) || r.State == NpcState.AwaitingRespawnCommand);
            if (parked > 0) World.Tell(owner.IdentityId, "Soldiers", parked + " soldier(s) packed up while you were away. Type !npc deploy within " + C.MedRoomRange.ToString("0") + " m of a medical room and they come out there, gear and all.");
            if (down > 0) World.Tell(owner.IdentityId, "Soldiers", down + " soldier(s) need a medical room: type !npc deploy within " + C.MedRoomRange.ToString("0") + " m of one.");
            foreach (var r in Reg.ForOwner(owner.SteamUserId)) r.OwnerIdentityId = owner.IdentityId;
        }

        /// <summary>
        /// !npc deploy and !npc respawn: packed-up and downed soldiers come out at a medical room within MedRoomRange
        /// of the owner, one at a time (SpawnIntervalSeconds apart), never all at once.
        /// </summary>
        public string Deploy(IMyPlayer owner, string onlyName)
        {
            var lines = new List<string>();
            int queued = 0;
            var ownerPos = owner.Character != null ? owner.Character.WorldMatrix.Translation : Vector3D.Zero;
            var steamId = owner.SteamUserId;
            foreach (var rec in Reg.ForOwner(owner.SteamUserId))
            {
                if (onlyName != null && !string.Equals(rec.Name, onlyName, StringComparison.OrdinalIgnoreCase)) continue;
                if (m_queuedIds.Contains(rec.Id)) { lines.Add(rec.Name + ": already on the way."); continue; }
                if (rec.State == NpcState.InCryo) PackUp(rec, null);
                if (rec.State == NpcState.Stored || rec.State == NpcState.AwaitingRespawnCommand || rec.State == NpcState.Dead)
                {
                    if (World.FactionOf(owner.IdentityId) == null) { lines.Add("Join a faction first."); break; }
                    double d;
                    var room = owner.Character == null || owner.Character.IsDead ? null : World.NearestMedRoom(rec.OwnerIdentityId, ownerPos, C.MedRoomRange, out d);
                    var why = RespawnRules.CheckCommand(rec, room == null ? (double?)null : Vector3D.Distance(room.PositionComp.GetPosition(), ownerPos), C);
                    if (why != null) { lines.Add(why); if (room == null) break; continue; }
                    if (rec.State == NpcState.Stored && !PayUpkeep(rec, owner, lines)) continue;
                    QueueSpawn(rec, () => SpawnAtMedRoom(rec, steamId, room));
                    queued++;
                }
            }
            m_p.Save();
            if (queued > 0)
                lines.Insert(0, queued == 1 ? "1 soldier coming out of the medical room." : queued + " soldiers coming out of the medical room, one every " + C.SpawnIntervalSeconds.ToString("0.#") + " s.");
            return lines.Count == 0 ? "Nobody to deploy." : string.Join("\n", lines);
        }

        bool PayUpkeep(NpcRecord rec, IMyPlayer owner, List<string> lines)
        {
            if (!rec.UpkeepUnpaid) return true;
            long owed = C.UpkeepPerDay;
            if (!World.TryCharge(owner.IdentityId, owed)) { lines.Add(rec.Name + ": needs " + HireRules.Credits(owed) + " SC upkeep first."); return false; }
            rec.UpkeepUnpaid = false;
            rec.LastUpkeepUtc = DateTime.UtcNow;
            return true;
        }

        // ------------------------------------------------------------------ spawn queue (staggered spawns)

        readonly List<KeyValuePair<Guid, Action>> m_spawnQueue = new List<KeyValuePair<Guid, Action>>();
        readonly HashSet<Guid> m_queuedIds = new HashSet<Guid>();
        DateTime m_nextSpawn;
        int m_spotIndex;

        /// <summary>Queues one soldier's spawn. False when that soldier is already queued.</summary>
        internal bool QueueSpawn(NpcRecord rec, Action run)
        {
            if (!m_queuedIds.Add(rec.Id)) return false;
            m_spawnQueue.Add(new KeyValuePair<Guid, Action>(rec.Id, run));
            return true;
        }

        internal bool IsQueued(Guid id) { return m_queuedIds.Contains(id); }

        /// <summary>Runs at most one queued spawn every SpawnIntervalSeconds.</summary>
        void RunSpawnQueue(Dictionary<ulong, IMyPlayer> online, DateTime now)
        {
            if (m_spawnQueue.Count == 0) { m_spotIndex = 0; return; }
            if (now < m_nextSpawn) return;
            var job = m_spawnQueue[0];
            m_spawnQueue.RemoveAt(0);
            m_queuedIds.Remove(job.Key);
            m_nextSpawn = now.AddSeconds(Math.Max(1, C.SpawnIntervalSeconds));
            if (Reg.All.Any(r => r.Id == job.Key))
            {
                try { job.Value(); }
                catch (Exception e) { Log.Error(e, "GwInfantry: queued spawn failed"); }
            }
            m_p.Save();
        }

        MyCharacter LiveOwner(ulong steamId)
        {
            IMyPlayer p;
            if (!World.OnlinePlayers().TryGetValue(steamId, out p)) return null;
            var ch = p.Character as MyCharacter;
            return ch == null || ch.IsDead ? null : ch;
        }

        void SpawnAtMedRoom(NpcRecord rec, ulong ownerSteamId, MyMedicalRoom room)
        {
            if (rec.State != NpcState.Stored && rec.State != NpcState.AwaitingRespawnCommand) return;
            if (room == null || room.Closed || !room.IsWorking)
            {
                rec.State = rec.State == NpcState.Stored ? NpcState.Stored : NpcState.AwaitingRespawnCommand;
                World.Tell(rec.OwnerIdentityId, rec.Name, "That medical room isn't working any more. Type !npc respawn near another one.");
                return;
            }
            RespawnAt(rec, room);
        }

        /// <summary>!npc hire: the new soldier is already on the books (Stored, Parked); this brings its body out at the medical room.</summary>
        internal void QueueHire(NpcRecord rec, MyMedicalRoom room, long refund)
        {
            QueueSpawn(rec, () =>
            {
                if (rec.State != NpcState.Stored || !rec.Parked) return;
                if (room != null && !room.Closed && room.IsWorking && Spawn(rec, World.MedRoomSpawn(room), null) != 0)
                {
                    rec.Parked = false;
                    rec.Order = new Order { Kind = OrderKind.Follow };
                    World.Tell(rec.OwnerIdentityId, rec.Name, "Reporting for duty at the medical room.");
                    return;
                }
                Reg.Remove(rec.Id);
                World.Refund(rec.OwnerIdentityId, refund);
                World.Tell(rec.OwnerIdentityId, rec.Name, "Couldn't come out of that medical room (blocked or not working). " + HireRules.Credits(refund) + " SC refunded.");
            });
        }

        /// <summary>A new !npc dig starts the walk-to-spot timer afresh.</summary>
        internal void ResetDig(Guid id) { m_digWalk.Remove(id); m_digUntil.Remove(id); }

        // ------------------------------------------------------------------ purge (one-time clean slate)

        /// <summary>
        /// Deletes every hired soldier: bodies (seated ones included, without pulling them out of their seats),
        /// orphan soldier bots and all records. No refunds. Returns how many records were removed.
        /// </summary>
        public int PurgeAll()
        {
            int n = 0;
            var known = new HashSet<long>();
            foreach (var rec in Reg.All.ToList())
            {
                try { Despawn(rec, keepGear: false); } catch (Exception e) { Log.Error(e, "GwInfantry: purge failed for " + rec.Name); }
                Reg.Remove(rec.Id);
                n++;
            }
            foreach (var orphan in Internals.OrphanSoldiers(known))
            {
                try { LeaveFaction(orphan); RemoveBody(orphan); } catch (Exception e) { Log.Error(e, "GwInfantry: purge failed for orphan " + orphan.EntityId); }
            }
            m_spawnQueue.Clear();
            m_queuedIds.Clear();
            m_p.Save();
            return n;
        }

        // ------------------------------------------------------------------ upkeep

        void Upkeep(NpcRecord rec, IMyPlayer owner, DateTime now)
        {
            if (C.UpkeepPerDay <= 0 || rec.UpkeepUnpaid) { if (C.UpkeepPerDay <= 0) rec.LastUpkeepUtc = now; return; }
            if (rec.LastUpkeepUtc == default(DateTime)) { rec.LastUpkeepUtc = now; return; }
            int days = UpkeepRules.DaysDue(rec.LastUpkeepUtc, now, C);
            if (days <= 0) return;
            long due = days * C.UpkeepPerDay;
            if (World.TryCharge(owner.IdentityId, due))
            {
                rec.LastUpkeepUtc = rec.LastUpkeepUtc.AddDays(days);
                World.Tell(owner.IdentityId, rec.Name, "Upkeep paid: " + HireRules.Credits(due) + " SC.");
                return;
            }
            World.Tell(owner.IdentityId, rec.Name, "You couldn't pay my upkeep (" + HireRules.Credits(due) + " SC). I'm going home. Type !npc deploy when you can pay.");
            if (rec.State == NpcState.Active || rec.State == NpcState.InCryo) Despawn(rec, keepGear: true);
            rec.State = NpcState.Stored;
            rec.UpkeepUnpaid = true;
            rec.LastUpkeepUtc = now;
            m_p.Save();
        }

        // ------------------------------------------------------------------ after a world load

        public void ReattachAll()
        {
            Reg.Reconcile(World.Exists);
            var known = new HashSet<long>();
            foreach (var rec in Reg.All)
            {
                if (rec.State == NpcState.Active) { Attach(rec, World.Character(rec.CharacterEntityId)); known.Add(rec.CharacterEntityId); }
                else if (rec.State == NpcState.InCryo)
                {
                    var ch = World.Character(rec.CharacterEntityId);
                    Internals.Suspend(ch);
                    if (ch != null && m_hooked.Add(ch.EntityId)) ch.CharacterDied += OnDied;
                    RememberSerial(ch);
                    known.Add(rec.CharacterEntityId);
                }
            }
            // Soldiers in the world that no record knows about (world and plugin state out of step after a crash): remove them.
            foreach (var orphan in Internals.OrphanSoldiers(known))
            {
                Log.Warn("GwInfantry: removing orphan soldier " + orphan.DisplayName + " (" + orphan.EntityId + ")");
                LeaveFaction(orphan);
                RemoveBody(orphan);
            }
        }

        // ------------------------------------------------------------------ clean-up

        void FinishRemovals()
        {
            foreach (var id in m_closeLater)
            {
                var c = World.Character(id);
                if (c == null || c.Closed || c.MarkedForClose) continue;
                c.Close();
            }
            m_closeLater.Clear();
        }

        /// <summary>
        /// A few minutes after death, closes the soldier's body once its backpack exists (the gear is in the backpack),
        /// or when the body has nothing left in it. Bodies that still hold gear and have no backpack are left alone.
        /// </summary>
        void SweepCorpses(DateTime now)
        {
            for (int i = m_corpses.Count - 1; i >= 0; i--)
            {
                if (now < m_corpses[i].Value) continue;
                var body = World.Character(m_corpses[i].Key);
                m_corpses.RemoveAt(i);
                if (body == null || body.Closed || body.MarkedForClose || !body.IsDead) continue;
                var inv = body.GetInventory();
                bool empty = inv == null || inv.GetItemsCount() == 0;
                if (empty || GearService.FindBag(body.PositionComp.GetPosition()) != null) body.Close();
            }
        }

        /// <summary>Called from the damage hook: a neutral who shoots an owner becomes a target of that owner's soldiers.</summary>
        public void OnOwnerShot(long ownerIdentityId, long attackerIdentityId)
        {
            if (attackerIdentityId == 0 || attackerIdentityId == ownerIdentityId) return;
            if (World.RelationTo(ownerIdentityId, attackerIdentityId) == Relation.Neutral)
                Provoked.Record(ownerIdentityId, attackerIdentityId, DateTime.UtcNow);
        }

        /// <summary>The owner of the soldier whose bot identity is <paramref name="npcIdentityId"/>, or 0 when it isn't a soldier.</summary>
        public long OwnerOfSoldierIdentity(long npcIdentityId)
        {
            if (npcIdentityId == 0) return 0;
            foreach (var r in Reg.All)
            {
                if (r.State != NpcState.Active) continue;
                var c = World.Character(r.CharacterEntityId);
                if (c != null && c.GetPlayerIdentityId() == npcIdentityId) return r.OwnerIdentityId;
            }
            return 0;
        }

        public bool OwnsAnySoldier(long identityId)
        {
            return Reg.All.Any(r => r.OwnerIdentityId == identityId && r.State == NpcState.Active);
        }

        /// <summary>Puts the saved suit (from !npc copysuit) on the soldier, if one is saved.</summary>
        public void ApplySuit(NpcRecord rec, MyCharacter ch)
        {
            if (ch == null) return;
            if (!string.IsNullOrEmpty(rec.SuitModel))
                Internals.ApplySuit(ch, rec.SuitModel, new Vector3((float)rec.SuitH, (float)rec.SuitS, (float)rec.SuitV));
            if (rec.CopySkins)
            {
                if (SavedProof(rec) != null) m_nextDress[rec.Id] = DateTime.UtcNow.AddSeconds(3); // body is new: dress it shortly
                else AskOwnerForSkins(rec, 10);
            }
        }

        readonly Dictionary<Guid, DateTime> m_nextDress = new Dictionary<Guid, DateTime>();

        static byte[] SavedProof(NpcRecord rec)
        {
            if (rec.SkinsLive || string.IsNullOrEmpty(rec.SkinProof)) return null;
            try { return Convert.FromBase64String(rec.SkinProof); } catch (FormatException) { return null; }
        }

        /// <summary>
        /// Saved skins (!npc copysuit): sends the saved proof again every 3 min. Live skins (!npc copysuit live) or
        /// nothing saved yet: asks the owner's game for its current proof.
        /// </summary>
        void KeepDressed(NpcRecord rec, MyCharacter ch, MyCharacter ownerCh, DateTime now)
        {
            var saved = SavedProof(rec);
            if (saved == null) { Skins.AskOwner(ownerCh, rec.SkinsLive ? 180 : 10); return; }
            DateTime next;
            if (m_nextDress.TryGetValue(rec.Id, out next) && now < next) return;
            m_nextDress[rec.Id] = now.AddSeconds(180);
            Skins.Dress(ch, saved);
        }

        /// <summary>The saved skin proof for a soldier's body (null when it follows its owner live or has none).</summary>
        public byte[] SavedProofOf(MyCharacter soldier)
        {
            foreach (var r in Reg.All)
                if (r.CharacterEntityId == soldier.EntityId) return r.CopySkins ? SavedProof(r) : null;
            return null;
        }

        // ---------------------------------------------------------- armor skins (see Skins)

        void AskOwnerForSkins(NpcRecord rec, double minSeconds)
        {
            var owner = World.CharacterOf(rec.OwnerIdentityId);
            if (owner != null) Skins.AskOwner(owner, minSeconds);
        }

        /// <summary>An owner's game sent its current skins: soldiers that copy them wear them too.</summary>
        public void OnOwnerSkin(MyCharacter owner, byte[] proof)
        {
            long id = owner.GetPlayerIdentityId();
            if (id == 0) return;
            foreach (var r in Reg.All)
            {
                if (!r.CopySkins || r.OwnerIdentityId != id || r.State != NpcState.Active) continue;
                // Saved skins stay as they were when !npc copysuit ran, whatever the owner wears later.
                if (!r.SkinsLive && !string.IsNullOrEmpty(r.SkinProof)) continue;
                if (!r.SkinsLive) { r.SkinProof = Convert.ToBase64String(proof); m_p.Save(); }
                var ch = World.Character(r.CharacterEntityId);
                if (ch != null && !ch.IsDead) Skins.Dress(ch, proof);
            }
        }

        public MyCharacter OwnerToCopySkinsFrom(MyCharacter soldier)
        {
            foreach (var r in Reg.All)
                if (r.CharacterEntityId == soldier.EntityId) return r.CopySkins && SavedProof(r) == null ? World.CharacterOf(r.OwnerIdentityId) : null;
            return null;
        }

        public void ArmSoon(NpcRecord rec) { m_nextArm[rec.Id] = DateTime.UtcNow; }
        /// <summary>Draw the best gun on the next tick (after !npc arm brought new ones).</summary>
        public void DrawBestSoon(NpcRecord rec) { m_nextEquip[rec.Id] = DateTime.UtcNow; }
        readonly HashSet<Guid> m_freeGunLogged = new HashSet<Guid>();
    }
}
