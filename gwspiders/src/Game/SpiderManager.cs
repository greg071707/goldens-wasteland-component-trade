using System;
using System.Collections.Generic;
using GwSpiders.Core;
using NLog;
using Sandbox.Engine.Voxels;
using Sandbox.Game;
using Sandbox.Game.AI;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ObjectBuilders.Components;
using VRage.Voxels;
using VRageMath;

namespace GwSpiders.Game
{
    /// <summary>
    /// Spawns, tracks and removes spiders, and runs the nests. The world's own spider spawner (EnableSpiders) stays off:
    /// everything here goes through the game's public NPC spawner on the server, so clients need nothing installed.
    /// Every call into game internals is guarded: one that breaks after a game update switches itself off with a log line.
    /// </summary>
    public class SpiderManager
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        readonly SpidersPlugin m_p;
        SpiderConfig C { get { return m_p.Config; } }
        NestStore Nests { get { return m_p.Nests; } }

        class Tracked
        {
            public MyPlayer.PlayerId? Pid;
            public DateTime Born;
            public DateTime? FarSince;
            public int NestId;
        }

        readonly Dictionary<long, Tracked> m_spiders = new Dictionary<long, Tracked>();
        readonly List<KeyValuePair<long, DateTime>> m_corpses = new List<KeyValuePair<long, DateTime>>();
        readonly Dictionary<int, DateTime> m_nestLastSpawn = new Dictionary<int, DateTime>();
        readonly Dictionary<int, HashSet<long>> m_nestGpsGiven = new Dictionary<int, HashSet<long>>();
        readonly HashSet<string> m_failed = new HashSet<string>();
        readonly Random m_rand = new Random();
        readonly List<MyEntity> m_tmpEntities = new List<MyEntity>();

        DateTime m_nextAmbient, m_nextRepair, m_nextNestCheck, m_nextAutoNest;
        public int SpawnedTotal, RemovedTotal, RepairedTotal, NestsDestroyed;

        public SpiderManager(SpidersPlugin p)
        {
            m_p = p;
            var now = DateTime.UtcNow;
            m_nextAmbient = now.AddSeconds(30);
            m_nextRepair = now.AddSeconds(10);
            m_nextNestCheck = now.AddSeconds(15);
            m_nextAutoNest = now.AddMinutes(5);
        }

        public int Count { get { return m_spiders.Count; } }
        public int CountForNest(int nestId) { int n = 0; foreach (var t in m_spiders.Values) if (t.NestId == nestId) n++; return n; }

        bool Guard(string what, Action a)
        {
            if (m_failed.Contains(what)) return false;
            try { a(); return true; }
            catch (Exception e)
            {
                m_failed.Add(what);
                Log.Error(e, "GwSpiders: '" + what + "' failed and is switched off until restart (game update?).");
                return false;
            }
        }

        T Guard<T>(string what, Func<T> f, T fallback)
        {
            if (m_failed.Contains(what)) return fallback;
            try { return f(); }
            catch (Exception e)
            {
                m_failed.Add(what);
                Log.Error(e, "GwSpiders: '" + what + "' failed and is switched off until restart (game update?).");
                return fallback;
            }
        }

        public string FailedParts { get { return m_failed.Count == 0 ? "none" : string.Join(", ", m_failed); } }

        // ------------------------------------------------------------------ main loop (called about once a second)

        public void Tick()
        {
            var now = DateTime.UtcNow;
            Guard("corpse clean-up", () => SweepCorpses(now));
            if (C.RepairBrokenWildlife && now >= m_nextRepair)
            {
                m_nextRepair = now.AddSeconds(C.RepairCheckSeconds);
                Guard("wildlife repair", () => RepairWildlife());
            }
            Guard("spider tracking", () => UpdateTracked(now));
            if (!C.Enabled) return;
            if (C.AmbientEnabled && now >= m_nextAmbient)
            {
                m_nextAmbient = now.AddSeconds(C.AmbientCheckSeconds);
                Guard("ambient spawns", () => AmbientSpawns());
            }
            if (C.NestsEnabled)
            {
                Guard("nest spawns", () => NestSpawns(now));
                if (now >= m_nextNestCheck)
                {
                    m_nextNestCheck = now.AddSeconds(C.NestCheckSeconds);
                    Guard("nest checks", () => CheckNests());
                }
                if (C.NestAutoMinutes > 0 && now >= m_nextAutoNest)
                {
                    m_nextAutoNest = now.AddMinutes(C.NestAutoMinutes);
                    Guard("automatic nests", () => AutoNest());
                }
            }
        }

        // ------------------------------------------------------------------ the join-fix half: broken wildlife

        /// <summary>
        /// Spiders and wolves left without a behavior tree get their definition's tree back. One that can't take it is
        /// removed with its body: a bot like that would break every player's join (see JoinFix) and does nothing anyway.
        /// Bots of other kinds (soldiers, station crews) are left to their own plugin or the game.
        /// </summary>
        public int RepairWildlife()
        {
            var ai = MyAIComponent.Static;
            if (ai == null || ai.Bots == null) return 0;
            var broken = new List<MyAgentBot>();
            foreach (var bot in ai.Bots.BotsDictionary.Values)
            {
                var agent = bot as MyAgentBot;
                if (agent == null || agent.AgentDefinition == null || agent.AgentDefinition.WildlifeCategory == MyWildlifeCategory.None) continue;
                if (!JoinFix.HasTree(agent)) broken.Add(agent);
            }
            int fixedCount = 0;
            foreach (var agent in broken)
            {
                string tree = agent.AgentDefinition.BotBehaviorTree.SubtypeName;
                bool ok = false;
                try
                {
                    ai.BehaviorTrees.RemoveBot(agent); // drop any half-made assignment first
                    ok = ai.BehaviorTrees.AssignBotToBehaviorTree(tree, agent) && JoinFix.HasTree(agent);
                }
                catch (Exception e) { Log.Warn(e, "GwSpiders: re-attaching tree '" + tree + "' failed"); }
                if (ok)
                {
                    fixedCount++;
                    RepairedTotal++;
                    Log.Warn("GwSpiders: " + JoinFix.Describe(agent) + " had no behavior tree; gave it '" + tree + "' back.");
                }
                else
                {
                    Log.Warn("GwSpiders: " + JoinFix.Describe(agent) + " had no behavior tree and couldn't take '" + tree + "'; removed it so it can't break joins.");
                    var ch = agent.AgentEntity;
                    if (ch != null) m_spiders.Remove(ch.EntityId);
                    if (agent.Player != null) ai.RemoveBot(agent.Player.Id, removeCharacter: true);
                    RemovedTotal++;
                }
            }
            return broken.Count;
        }

        // ------------------------------------------------------------------ tracking

        /// <summary>Takes over spiders already in the world (after a restart, or spawned by an admin), so they despawn too.</summary>
        public int AdoptExisting()
        {
            return Guard("adopt spiders", () =>
            {
                int n = 0;
                var ai = MyAIComponent.Static;
                if (ai == null || ai.Bots == null) return 0;
                foreach (var bot in ai.Bots.BotsDictionary.Values)
                {
                    var agent = bot as MyAgentBot;
                    if (agent?.AgentDefinition == null || agent.AgentDefinition.WildlifeCategory != MyWildlifeCategory.Spider) continue;
                    var ch = agent.AgentEntity;
                    if (ch == null || ch.IsDead || ch.MarkedForClose || m_spiders.ContainsKey(ch.EntityId)) continue;
                    Track(ch, 0);
                    n++;
                }
                return n;
            }, 0);
        }

        void Track(MyCharacter ch, int nestId)
        {
            var t = new Tracked { Born = DateTime.UtcNow, NestId = nestId };
            var bot = ch.BotLogic as MyAgentBot;
            if (bot != null && bot.Player != null) t.Pid = bot.Player.Id;
            m_spiders[ch.EntityId] = t;
            ch.CharacterDied += OnSpiderDied;
        }

        void OnSpiderDied(MyCharacter ch)
        {
            try
            {
                ch.CharacterDied -= OnSpiderDied;
                m_spiders.Remove(ch.EntityId);
                m_corpses.Add(new KeyValuePair<long, DateTime>(ch.EntityId, DateTime.UtcNow.AddSeconds(C.CorpseSeconds)));
                // The game takes the bot away itself (RemoveAfterDeath in the spider definition); the body stays to be looted.
            }
            catch (Exception) { }
        }

        void SweepCorpses(DateTime now)
        {
            for (int i = m_corpses.Count - 1; i >= 0; i--)
            {
                if (m_corpses[i].Value > now) continue;
                MyEntity e;
                if (MyEntities.TryGetEntityById(m_corpses[i].Key, out e) && !e.MarkedForClose) e.Close();
                m_corpses.RemoveAt(i);
            }
        }

        void UpdateTracked(DateTime now)
        {
            if (m_spiders.Count == 0) return;
            var players = PlayerPositions();
            var gone = new List<long>();
            foreach (var kv in m_spiders)
            {
                MyEntity e;
                var ch = MyEntities.TryGetEntityById(kv.Key, out e) ? e as MyCharacter : null;
                if (ch == null || ch.MarkedForClose || ch.IsDead) { gone.Add(kv.Key); continue; }
                var pos = ch.PositionComp.GetPosition();
                double nearest = Nearest(players, pos);
                var t = kv.Value;
                if (nearest > C.DespawnDistance) { if (!t.FarSince.HasValue) t.FarSince = now; }
                else t.FarSince = null;
                double far = t.FarSince.HasValue ? (now - t.FarSince.Value).TotalSeconds : 0;
                if (DespawnRules.ShouldDespawn(C, nearest, far, (now - t.Born).TotalMinutes))
                {
                    RemoveSpider(ch, t);
                    gone.Add(kv.Key);
                }
            }
            foreach (var id in gone) m_spiders.Remove(id);
        }

        void RemoveSpider(MyCharacter ch, Tracked t)
        {
            ch.CharacterDied -= OnSpiderDied;
            var pid = t != null && t.Pid.HasValue ? t.Pid : ((ch.BotLogic as MyAgentBot)?.Player?.Id);
            if (pid.HasValue && pid.Value.SerialId != 0) MyAIComponent.Static.RemoveBot(pid.Value, removeCharacter: true);
            else if (!ch.MarkedForClose) ch.Close();
            RemovedTotal++;
        }

        /// <summary>Removes every spider this plugin knows about (admin command).</summary>
        public int RemoveAll()
        {
            AdoptExisting();
            int n = 0;
            foreach (var kv in new List<KeyValuePair<long, Tracked>>(m_spiders))
            {
                MyEntity e;
                var ch = MyEntities.TryGetEntityById(kv.Key, out e) ? e as MyCharacter : null;
                if (ch != null && !ch.MarkedForClose) { RemoveSpider(ch, kv.Value); n++; }
            }
            m_spiders.Clear();
            return n;
        }

        // ------------------------------------------------------------------ players and places

        struct PlayerSpot { public long IdentityId; public Vector3D Pos; }

        List<PlayerSpot> PlayerPositions()
        {
            var list = new List<PlayerSpot>();
            foreach (var p in MySession.Static.Players.GetOnlinePlayers())
            {
                if (p == null || !p.IsRealPlayer || p.Id.SerialId != 0) continue;
                var ch = p.Character;
                if (ch == null || ch.IsDead) continue;
                list.Add(new PlayerSpot { IdentityId = p.Identity.IdentityId, Pos = ch.PositionComp.GetPosition() });
            }
            return list;
        }

        static double Nearest(List<PlayerSpot> players, Vector3D pos)
        {
            double best = double.MaxValue;
            foreach (var p in players) best = Math.Min(best, Vector3D.Distance(p.Pos, pos));
            return best;
        }

        static Vector3D UpAt(Vector3D pos)
        {
            Vector3D g = MyGravityProviderSystem.CalculateNaturalGravityInPoint(pos);
            if (g.LengthSquared() < 1e-6) return Vector3D.Zero;
            return -Vector3D.Normalize(g);
        }

        bool IsNight(Vector3D pos)
        {
            return Guard("day/night", () =>
            {
                var up = UpAt(pos);
                if (up == Vector3D.Zero) return false;
                return Vector3D.Dot(up, (Vector3D)MySector.DirectionToSunNormalized) < -0.05;
            }, false);
        }

        bool GridNear(Vector3D pos, double radius)
        {
            var sphere = new BoundingSphereD(pos, radius);
            m_tmpEntities.Clear();
            MyGamePruningStructure.GetAllTopMostEntitiesInSphere(ref sphere, m_tmpEntities);
            bool found = false;
            foreach (var e in m_tmpEntities) if (e is MyCubeGrid && !e.MarkedForClose) { found = true; break; }
            m_tmpEntities.Clear();
            return found;
        }

        static bool SafeZoneAllows(Vector3D pos)
        {
            return MySessionComponentSafeZones.IsActionAllowed(pos, MySafeZoneAction.Damage);
        }

        /// <summary>A spot on the ground between minR and maxR from centre, clear of grids and safe zones; null if none found.</summary>
        Vector3D? GroundSpot(Vector3D centre, double minR, double maxR, double gridClearance, int tries = 6)
        {
            var planet = MyGamePruningStructure.GetClosestPlanet(centre);
            if (planet == null) return null;
            var up = UpAt(centre);
            if (up == Vector3D.Zero) return null;
            var tangent = Vector3D.Normalize(Vector3D.CalculatePerpendicularVector(up));
            var bitangent = Vector3D.Cross(up, tangent);
            for (int i = 0; i < tries; i++)
            {
                double ang = m_rand.NextDouble() * Math.PI * 2;
                double r = minR + m_rand.NextDouble() * (maxR - minR);
                var p = centre + (tangent * Math.Cos(ang) + bitangent * Math.Sin(ang)) * r;
                p = planet.GetClosestSurfacePointGlobal(ref p);
                if (C.NoSpawnBelowPlanetRadius > 0 && Vector3D.Distance(p, planet.PositionComp.GetPosition()) < C.NoSpawnBelowPlanetRadius) continue;
                if (!SafeZoneAllows(p)) continue;
                if (gridClearance > 0 && GridNear(p, gridClearance)) continue;
                return p;
            }
            return null;
        }

        // ------------------------------------------------------------------ spawning

        int BotRoom()
        {
            return Guard("read bot limit", () => MyAIComponent.Static.GetAvailableUncontrolledBotsCount(), 0);
        }

        /// <summary>Spawns up to <paramref name="wanted"/> spiders around a ground spot. Returns how many came.</summary>
        public int SpawnGroup(Vector3D around, int wanted, int nestId, double spread)
        {
            int allowed = SpawnRules.Allowed(wanted, m_spiders.Count, C.MaxSpiders, BotRoom(), C.ReserveBotSlots);
            if (allowed <= 0) return 0;
            IMyNPCSpawnerSessionComponent spawner;
            if (!MyAPIGateway.Session.TryGetComponentByInterfaceType(out spawner) || spawner == null)
            {
                if (m_failed.Add("npc spawner")) Log.Warn("GwSpiders: the game's NPC spawner is missing; no spiders can spawn.");
                return 0;
            }
            var planet = MyGamePruningStructure.GetClosestPlanet(around);
            int n = 0;
            for (int i = 0; i < allowed; i++)
            {
                var spot = GroundSpot(around, 0.5, spread, 0, 4);
                if (!spot.HasValue || planet == null) continue;
                var up = UpAt(spot.Value);
                if (up == Vector3D.Zero) continue;
                var fwd = Vector3D.Normalize(Vector3D.CalculatePerpendicularVector(up));
                var pos = spot.Value + up * 0.5;
                var m = MatrixD.CreateWorld(pos, fwd, up);
                var free = MyEntities.FindFreePlace(ref m, (Vector3)up, 2f);
                if (free.HasValue) pos = free.Value;
                planet.CorrectSpawnLocation(ref pos, 2.0);

                MyDefinitionId def;
                var type = C.SpiderTypes[m_rand.Next(C.SpiderTypes.Count)];
                if (!MyDefinitionId.TryParse("MyObjectBuilder_AnimalBot/" + type, out def)) { Log.Warn("GwSpiders: bad spider type '" + type + "'"); continue; }
                long id = spawner.SpawnBot(def, pos, fwd, up);
                MyEntity e;
                var ch = id != 0 && MyEntities.TryGetEntityById(id, out e) ? e as MyCharacter : null;
                if (ch == null) break; // bot limit or spawner refused: stop for this round
                Track(ch, nestId);
                SpawnedTotal++;
                n++;
            }
            return n;
        }

        void AmbientSpawns()
        {
            var players = PlayerPositions();
            foreach (var p in players)
            {
                var planet = MyGamePruningStructure.GetClosestPlanet(p.Pos);
                if (planet == null || UpAt(p.Pos) == Vector3D.Zero) continue;
                var pos = p.Pos;
                var surface = planet.GetClosestSurfacePointGlobal(ref pos);
                if (Vector3D.Distance(surface, p.Pos) > C.MaxPlayerHeightAboveGround) continue;
                if (!SafeZoneAllows(p.Pos)) continue;
                if (m_rand.NextDouble() >= SpawnRules.ChanceFor(C, IsNight(p.Pos))) continue;
                if (NearCount(p.Pos, 300) >= C.AmbientMaxNearPlayer) continue;
                var spot = GroundSpot(p.Pos, C.AmbientMinDistance, C.AmbientMaxDistance, C.NoSpawnNearGridMeters);
                if (!spot.HasValue) continue;
                int want = SpawnRules.GroupSize(C.AmbientGroupMin, C.AmbientGroupMax, m_rand.NextDouble());
                SpawnGroup(spot.Value, want, 0, 6);
            }
        }

        int NearCount(Vector3D pos, double r)
        {
            int n = 0;
            foreach (var id in m_spiders.Keys)
            {
                MyEntity e;
                if (MyEntities.TryGetEntityById(id, out e) && Vector3D.Distance(e.PositionComp.GetPosition(), pos) <= r) n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ nests

        void NestSpawns(DateTime now)
        {
            if (Nests.Nests.Count == 0) return;
            var players = PlayerPositions();
            foreach (var n in Nests.Nests)
            {
                if (!n.Measured) continue;
                var c = new Vector3D(n.X, n.Y, n.Z);
                double nearest = Nearest(players, c);
                DateTime last;
                double since = m_nestLastSpawn.TryGetValue(n.Id, out last) ? (now - last).TotalSeconds : double.MaxValue;
                if (!NestRules.ShouldSpawn(C, nearest, CountForNest(n.Id), since)) continue;
                m_nestLastSpawn[n.Id] = now;
                int want = Math.Min(SpawnRules.GroupSize(C.NestGroupMin, C.NestGroupMax, m_rand.NextDouble()), C.NestMaxAlive - CountForNest(n.Id));
                var up = UpAt(c);
                SpawnGroup(c + up * n.Radius, want, n.Id, n.Radius * 2.5);
            }
        }

        MyVoxelBase NestVoxel(NestRecord n)
        {
            MyEntity e;
            if (n.PlanetEntityId != 0 && MyEntities.TryGetEntityById(n.PlanetEntityId, out e) && e is MyVoxelBase) return (MyVoxelBase)e;
            return MyGamePruningStructure.GetClosestPlanet(new Vector3D(n.X, n.Y, n.Z));
        }

        /// <summary>Sum of voxel content (0..255 per 1 m voxel) in a cube of half-size <paramref name="half"/> round <paramref name="c"/>.</summary>
        static long Measure(MyVoxelBase vox, Vector3D c, double half)
        {
            var root = vox.RootVoxel ?? vox;
            var wmin = c - half;
            var wmax = c + half;
            Vector3I vmin, vmax;
            MyVoxelCoordSystems.WorldPositionToVoxelCoord(root.PositionLeftBottomCorner, ref wmin, out vmin);
            MyVoxelCoordSystems.WorldPositionToVoxelCoord(root.PositionLeftBottomCorner, ref wmax, out vmax);
            vmin += root.StorageMin;
            vmax += root.StorageMin;
            root.Storage.ClampVoxelCoord(ref vmin);
            root.Storage.ClampVoxelCoord(ref vmax);
            var data = new MyStorageData();
            data.Resize(vmin, vmax);
            root.Storage.ReadRange(data, MyStorageDataTypeFlags.Content, 0, vmin, vmax);
            long sum = 0;
            for (int i = 0; i < data.SizeLinear; i++) sum += data.Content(i);
            return sum;
        }

        double MeasureHalf(NestRecord n) { return n.Radius * 1.7; }

        /// <summary>
        /// Raises a nest: a pile of three rocks on the ground (filled into the planet's own terrain, so it is synced to
        /// every player like any terrain edit and needs no mod). It's measured 3 s later, once the fill is done.
        /// </summary>
        public NestRecord PlaceNest(Vector3D near, string by, out string error)
        {
            error = null;
            var planet = MyGamePruningStructure.GetClosestPlanet(near);
            var up = UpAt(near);
            if (planet == null || up == Vector3D.Zero) { error = "Nests can only go on a planet."; return null; }
            var p = near;
            var surface = planet.GetClosestSurfacePointGlobal(ref p);
            if (!SafeZoneAllows(surface)) { error = "That spot is in a safe zone."; return null; }
            double r = C.NestRadius;
            var centre = surface + up * (r * 0.35);
            byte mat;
            if (!NestMaterial(planet, surface - up * 1.0, out mat)) { error = "Couldn't find the voxel material '" + C.NestMaterial + "'."; return null; }

            var rec = Nests.Add(centre.X, centre.Y, centre.Z, r, planet.EntityId, by, DateTime.UtcNow);
            rec.ContentBefore = Measure(planet, centre, MeasureHalf(rec));
            var tangent = Vector3D.Normalize(Vector3D.CalculatePerpendicularVector(up));
            var bitangent = Vector3D.Cross(up, tangent);
            planet.RequestVoxelOperationSphere(centre, (float)r, mat, MyVoxelBase.OperationType.Fill);
            planet.RequestVoxelOperationSphere(centre + tangent * (r * 0.9) - up * (r * 0.25), (float)(r * 0.62), mat, MyVoxelBase.OperationType.Fill);
            planet.RequestVoxelOperationSphere(centre - bitangent * (r * 0.85) - up * (r * 0.3), (float)(r * 0.5), mat, MyVoxelBase.OperationType.Fill);
            m_p.RunLater(3, () => Guard("nest measure", () => FinishNest(rec)));
            Log.Info("GwSpiders: nest #" + rec.Id + " placed by " + by + " at " + rec.Gps("Nest"));
            return rec;
        }

        bool NestMaterial(MyVoxelBase planet, Vector3D below, out byte index)
        {
            index = 0;
            if (!string.IsNullOrWhiteSpace(C.NestMaterial))
            {
                var d = Sandbox.Definitions.MyDefinitionManager.Static.GetVoxelMaterialDefinition(C.NestMaterial.Trim());
                if (d == null) return false;
                index = d.Index;
                return true;
            }
            var ground = planet.GetMaterialAt(ref below);
            if (ground != null) { index = ground.Index; return true; }
            var stone = Sandbox.Definitions.MyDefinitionManager.Static.GetVoxelMaterialDefinition("Stone_01");
            if (stone == null) return false;
            index = stone.Index;
            return true;
        }

        void FinishNest(NestRecord rec)
        {
            if (Nests.Find(rec.Id) == null) return;
            var vox = NestVoxel(rec);
            if (vox == null) { Nests.Nests.Remove(rec); return; }
            rec.ContentFull = Measure(vox, new Vector3D(rec.X, rec.Y, rec.Z), MeasureHalf(rec));
            // Less than a fifth of a solid 1 m-radius ball added: the fill was refused (safe zone, protected area).
            if (rec.ContentFull - rec.ContentBefore < 255L * 4 / 5)
            {
                Log.Warn("GwSpiders: nest #" + rec.Id + " couldn't be raised there (no rock was added); dropped.");
                Nests.Nests.Remove(rec);
                return;
            }
            rec.Measured = true;
            m_nestLastSpawn[rec.Id] = DateTime.UtcNow.AddSeconds(-C.NestSpawnSeconds / 2.0);
        }

        void CheckNests()
        {
            var players = PlayerPositions();
            foreach (var n in new List<NestRecord>(Nests.Nests))
            {
                if (!n.Measured) continue;
                var vox = NestVoxel(n);
                if (vox == null) continue;
                var c = new Vector3D(n.X, n.Y, n.Z);
                double nearest = Nearest(players, c);
                // Only measure nests someone could be digging at: nobody near means nothing changed.
                if (nearest <= C.NestGpsRange + 200)
                {
                    long now = Measure(vox, c, MeasureHalf(n));
                    if (NestRules.IsDestroyed(C, n, now)) { DestroyNest(n, players); continue; }
                }
                if (C.NestGps) GiveGps(n, players);
            }
        }

        void DestroyNest(NestRecord n, List<PlayerSpot> players)
        {
            Nests.Nests.Remove(n);
            m_nestLastSpawn.Remove(n.Id);
            NestsDestroyed++;
            foreach (var t in m_spiders.Values) if (t.NestId == n.Id) t.NestId = 0; // its spiders become ordinary ones
            RemoveGps(n);
            var c = new Vector3D(n.X, n.Y, n.Z);
            Log.Info("GwSpiders: nest #" + n.Id + " destroyed at " + n.Gps("Nest"));
            if (C.AnnounceNestDestroyed)
                foreach (var p in players)
                    if (Vector3D.Distance(p.Pos, c) <= C.NestGpsRange)
                        MyVisualScriptLogicProvider.SendChatMessage("The spider nest is destroyed.", "Spiders", p.IdentityId, "Green");
        }

        public bool RemoveNest(int id)
        {
            var n = Nests.Find(id);
            if (n == null) return false;
            DestroyNest(n, new List<PlayerSpot>());
            return true;
        }

        IMyGps NestGpsFor(NestRecord n)
        {
            return MyAPIGateway.Session.GPS.Create(C.NestGpsName + " #" + n.Id, "Spiders keep coming until it's dug out or blown up.", new Vector3D(n.X, n.Y, n.Z), true, false);
        }

        void GiveGps(NestRecord n, List<PlayerSpot> players)
        {
            HashSet<long> given;
            if (!m_nestGpsGiven.TryGetValue(n.Id, out given)) m_nestGpsGiven[n.Id] = given = new HashSet<long>();
            var c = new Vector3D(n.X, n.Y, n.Z);
            foreach (var p in players)
            {
                if (given.Contains(p.IdentityId) || Vector3D.Distance(p.Pos, c) > C.NestGpsRange) continue;
                given.Add(p.IdentityId);
                Guard("nest GPS", () =>
                {
                    // Skip a player who still has it from before a restart.
                    var gps = NestGpsFor(n);
                    foreach (var g in MyAPIGateway.Session.GPS.GetGpsList(p.IdentityId)) if (g.Hash == gps.Hash) return;
                    MyAPIGateway.Session.GPS.AddGps(p.IdentityId, gps);
                    MyVisualScriptLogicProvider.SendChatMessage("You found a spider nest. Dig it out or blow it up to stop the spiders.", "Spiders", p.IdentityId, "Red");
                });
            }
        }

        void RemoveGps(NestRecord n)
        {
            m_nestGpsGiven.Remove(n.Id);
            if (!C.NestGps) return;
            Guard("nest GPS removal", () =>
            {
                int hash = NestGpsFor(n).Hash;
                foreach (var id in MySession.Static.Players.GetAllIdentities())
                    MyAPIGateway.Session.GPS.RemoveGps(id.IdentityId, hash);
            });
        }

        /// <summary>A new nest out in the wild near a random player on a planet, away from bases and other nests.</summary>
        public NestRecord AutoNest()
        {
            if (Nests.Nests.Count >= C.MaxNests) return null;
            var players = PlayerPositions();
            if (players.Count == 0) return null;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                var p = players[m_rand.Next(players.Count)];
                if (UpAt(p.Pos) == Vector3D.Zero) continue;
                var spot = GroundSpot(p.Pos, C.NestMinDistanceFromPlayer, C.NestMaxDistanceFromPlayer, C.NestMinDistanceFromGrids, 8);
                if (!spot.HasValue) continue;
                bool tooClose = false;
                foreach (var n in Nests.Nests) if (Vector3D.Distance(new Vector3D(n.X, n.Y, n.Z), spot.Value) < C.NestMinDistanceBetween) { tooClose = true; break; }
                if (tooClose) continue;
                string err;
                var rec = PlaceNest(spot.Value, "auto", out err);
                if (rec != null) return rec;
            }
            return null;
        }
    }
}
