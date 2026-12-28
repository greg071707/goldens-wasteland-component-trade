// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GwInfantry.Core;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using SpaceEngineers.Game.Entities.Blocks;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwInfantry.Game
{
    /// <summary>
    /// Command map link: sends each player who has the command map open a picture of their squad (soldiers, their own
    /// vehicles and stations as 3D blocks, what the soldiers can see, the ground round them) through the gw-command
    /// worker, and carries out the orders they give there. One HTTP round trip every few seconds, off the game thread;
    /// nothing at all is built for players who don't have the page open.
    /// </summary>
    public class CommandLink
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        readonly InfantryPlugin m_p;
        InfantryConfig C { get { return m_p.Config; } }
        public CommandLink(InfantryPlugin p) { m_p = p; }

        readonly object m_lock = new object();
        HashSet<ulong> m_watch = new HashSet<ulong>();
        readonly Queue<MapOrder> m_inbox = new Queue<MapOrder>();
        readonly List<object> m_newLinks = new List<object>();
        readonly List<string> m_revoke = new List<string>();
        int m_busy;
        DateTime m_next = DateTime.MinValue;
        int m_failures;
        public string LastResult = "nothing sent yet";
        public int OrdersDone;

        readonly Dictionary<ulong, Vector3D> m_focus = new Dictionary<ulong, Vector3D>();
        readonly Dictionary<ulong, List<object>> m_log = new Dictionary<ulong, List<object>>();
        readonly Dictionary<long, KeyValuePair<string, DateTime>> m_sentShape = new Dictionary<long, KeyValuePair<string, DateTime>>();
        readonly Dictionary<ulong, Terrain> m_terrain = new Dictionary<ulong, Terrain>();
        readonly Random m_rng = new Random();

        class Terrain { public Vector3D Center; public DateTime At; public object Data; }

        /// <summary>A terrain patch being sampled a slice at a time (at most ~2 ms of game time per update).</summary>
        class TerrainJob
        {
            public Vector3D Focus, O, Up, East, North;
            public MyPlanet Planet;
            public int N, Next;
            public double Step;
            public List<double> H;
        }
        readonly Dictionary<ulong, TerrainJob> m_terrainJobs = new Dictionary<ulong, TerrainJob>();

        public bool On { get { return !string.IsNullOrWhiteSpace(C.CommandUrl) && !string.IsNullOrWhiteSpace(C.CommandKey); } }

        public int Watchers { get { lock (m_lock) return m_watch.Count; } }

        // ------------------------------------------------------------------ chat side

        /// <summary>!npc link: a 6-letter code the player types on the command map page (valid 10 minutes).</summary>
        public string NewLink(IMyPlayer p)
        {
            var code = CommandRules.NewLinkCode(m_rng);
            lock (m_lock)
                m_newLinks.Add(new { code, steam = p.SteamUserId.ToString(), name = p.DisplayName ?? "", exp = UnixMs(DateTime.UtcNow.AddMinutes(10)) });
            m_next = DateTime.MinValue; // send it now
            return code;
        }

        /// <summary>!npc unlink: signs every browser out of this player's command map.</summary>
        public void Unlink(ulong steam)
        {
            lock (m_lock) m_revoke.Add(steam.ToString());
            m_next = DateTime.MinValue;
        }

        // ------------------------------------------------------------------ once a second, game thread

        public void Tick()
        {
            if (!On) return;
            ApplyOrders();
            var now = DateTime.UtcNow;
            if (now < m_next || Volatile.Read(ref m_busy) == 1) return;
            HashSet<ulong> watch;
            lock (m_lock) watch = new HashSet<ulong>(m_watch);
            m_next = now.AddSeconds(Math.Max(1, watch.Count > 0 ? C.CommandPushSeconds : C.CommandIdleSeconds));
            Payload payload;
            try { payload = Build(watch); }
            catch (Exception e) { Log.Error(e, "GwInfantry: command map snapshot failed"); return; }
            Send(payload);
        }

        static long UnixMs(DateTime utc) { return (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds; }

        class Payload
        {
            public long t;
            public List<object> links, players;
            public List<string> revoke;
            public List<GridShape> grids;
        }

        Payload Build(HashSet<ulong> watch)
        {
            List<object> links; List<string> revoke;
            lock (m_lock)
            {
                links = new List<object>(m_newLinks); m_newLinks.Clear();
                revoke = new List<string>(m_revoke); m_revoke.Clear();
            }
            m_pendingLinks = links; m_pendingRevoke = revoke;
            var players = new List<object>();
            var grids = new List<GridShape>();
            if (watch.Count > 0)
            {
                var online = World.OnlinePlayers();
                var shapesWanted = new Dictionary<long, MyCubeGrid>();
                foreach (var steam in watch)
                {
                    IMyPlayer p;
                    object state = online.TryGetValue(steam, out p) ? StateOf(p, shapesWanted) : OfflineState(steam);
                    players.Add(new { steam = steam.ToString(), state });
                }
                // Block shapes: only grids that changed or were never sent, two per update (big stations take a moment).
                int budget = 2;
                foreach (var g in shapesWanted.Values)
                {
                    if (budget == 0) break;
                    var key = ShapeKeyOf(g);
                    KeyValuePair<string, DateTime> sent;
                    if (m_sentShape.TryGetValue(g.EntityId, out sent))
                    {
                        double age = (DateTime.UtcNow - sent.Value).TotalSeconds;
                        if (sent.Key == key && age < 1800) continue;
                        // A big base being welded changes every second: redraw it at most once a minute (10 s for small grids).
                        if (age < (g.BlocksCount > 5000 ? 60 : 10)) continue;
                    }
                    // Blocks are read here (game thread); gzip and JSON happen on the sending thread.
                    grids.Add(new GridShape { id = g.EntityId.ToString(), key = key, size = g.GridSize, Cells = ReadShape(g) });
                    m_sentShape[g.EntityId] = new KeyValuePair<string, DateTime>(key, DateTime.UtcNow);
                    budget--;
                }
            }
            return new Payload { t = UnixMs(DateTime.UtcNow), links = links, revoke = revoke, players = players, grids = grids };
        }

        class GridShape
        {
            public string id, key, body;
            public float size;
            [JsonIgnore] public List<CommandRules.BlockCell> Cells;
        }

        List<object> m_pendingLinks = new List<object>();
        List<string> m_pendingRevoke = new List<string>();

        void Send(Payload payload)
        {
            if (Interlocked.Exchange(ref m_busy, 1) == 1) return;
            var url = C.CommandUrl.TrimEnd('/') + "/push";
            var key = C.CommandKey;
            var links = m_pendingLinks; var revoke = m_pendingRevoke;
            Task.Run(async () =>
            {
                bool ok = false;
                try
                {
                    foreach (var gs in payload.grids) if (gs.Cells != null) { gs.body = CommandRules.Pack(gs.Cells); gs.Cells = null; }
                    var json = JsonConvert.SerializeObject(payload);
                    var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
                    req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
                    var res = await Http.SendAsync(req).ConfigureAwait(false);
                    var body = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                    LastResult = DateTime.UtcNow.ToString("HH:mm:ss") + " UTC: " + (int)res.StatusCode;
                    if (res.IsSuccessStatusCode)
                    {
                        ok = true;
                        m_failures = 0;
                        var reply = JsonConvert.DeserializeObject<PushReply>(body) ?? new PushReply();
                        var w = new HashSet<ulong>();
                        foreach (var s in reply.Watch ?? new List<string>()) { ulong id; if (ulong.TryParse(s, out id)) w.Add(id); }
                        lock (m_lock)
                        {
                            m_watch = w;
                            foreach (var o in reply.Orders ?? new List<MapOrder>()) if (m_inbox.Count < 500) m_inbox.Enqueue(o);
                        }
                    }
                    else if (++m_failures % 30 == 1) Log.Warn("GwInfantry: command map worker answered " + (int)res.StatusCode + ".");
                }
                catch (Exception e)
                {
                    LastResult = DateTime.UtcNow.ToString("HH:mm:ss") + " UTC: " + e.GetType().Name;
                    if (++m_failures % 30 == 1) Log.Warn("GwInfantry: command map worker unreachable: " + e.Message);
                }
                finally
                {
                    if (!ok)
                    {
                        // Try link codes and sign-outs again next time; forget shapes so they are re-sent.
                        lock (m_lock) { m_newLinks.InsertRange(0, links); m_revoke.InsertRange(0, revoke); }
                        m_shapesDirty = true;
                    }
                    Interlocked.Exchange(ref m_busy, 0);
                }
            });
        }

        volatile bool m_shapesDirty;

        class PushReply
        {
            public List<string> Watch;
            public List<MapOrder> Orders;
        }

        // ------------------------------------------------------------------ what a player sees

        object OfflineState(ulong steam)
        {
            var soldiers = m_p.Registry.All.Where(r => r.OwnerSteamId == steam)
                .Select(r => new { id = CommandRules.IdOf(r.Id), name = r.Name, state = r.State.ToString().ToLowerInvariant() }).ToList();
            return new { online = false, soldiers, log = LogOf(steam) };
        }

        static double R2(double v) { return Math.Round(v, 2); }
        static double[] V(Vector3D v) { return new[] { R2(v.X), R2(v.Y), R2(v.Z) }; }

        object StateOf(IMyPlayer p, Dictionary<long, MyCubeGrid> shapesWanted)
        {
            if (m_shapesDirty) { m_sentShape.Clear(); m_shapesDirty = false; }
            var me = p.Character as MyCharacter;
            bool alive = me != null && !me.IsDead;
            var eyes = new List<Vector3D>();
            Vector3D? mePos = alive ? me.PositionComp.GetPosition() : (Vector3D?)null;
            if (mePos.HasValue) eyes.Add(mePos.Value);

            var mine = m_p.Registry.All.Where(r => r.OwnerSteamId == p.SteamUserId || (r.LeaderIdentityId != 0 && r.LeaderIdentityId == p.IdentityId)).ToList();
            var myBodies = new HashSet<long>();
            var soldiers = new List<object>();
            foreach (var r in mine)
            {
                var ch = r.State == NpcState.Active ? World.Character(r.CharacterEntityId) : null;
                if (ch != null) myBodies.Add(ch.EntityId);
                if (ch == null)
                {
                    soldiers.Add(new { id = CommandRules.IdOf(r.Id), name = r.Name, state = r.State == NpcState.Active ? "lost" : r.State.ToString().ToLowerInvariant(), lent = r.OwnerSteamId != p.SteamUserId });
                    continue;
                }
                var pos = ch.PositionComp.GetPosition();
                eyes.Add(pos);
                var seat = ch.Parent as MyCockpit;
                soldiers.Add(new
                {
                    id = CommandRules.IdOf(r.Id),
                    name = r.Name,
                    state = "active",
                    p = V(pos),
                    hp = (int)(ch.StatComp?.Health?.Value ?? 0),
                    hpMax = (int)C.Health,
                    order = r.Order.Kind.ToString().ToLowerInvariant(),
                    to = r.Order.Kind == OrderKind.Goto || r.Order.Kind == OrderKind.Hold ? V(World.ToV(r.Order.Point)) : null,
                    hostile = r.Hostile,
                    seat = seat != null && seat.CubeGrid != null ? seat.CubeGrid.EntityId.ToString() : null,
                    armed = m_p.Controller.HasRifle(ch),
                    lent = r.OwnerSteamId != p.SteamUserId,
                });
            }

            Vector3D focus;
            if (!m_focus.TryGetValue(p.SteamUserId, out focus))
                focus = eyes.Count > 1 ? eyes.Skip(mePos.HasValue ? 1 : 0).Aggregate(Vector3D.Zero, (a, b) => a + b) / (eyes.Count - (mePos.HasValue ? 1 : 0)) : mePos ?? Vector3D.Zero;
            if (!focus.Equals(Vector3D.Zero)) eyes.Add(focus);

            var grids = new List<object>();
            var contacts = new List<object>();
            if (eyes.Count > 0)
            {
                // One query round each eye (you, each soldier, the view centre), skipping eyes close to one already done.
                double reach = Math.Max(C.CommandGridRange, C.CommandSightRange);
                var near = new List<MyEntity>();
                var seenIds = new HashSet<long>();
                var done = new List<Vector3D>();
                foreach (var eye in eyes)
                {
                    if (done.Any(d => Vector3D.Distance(d, eye) < 100)) continue;
                    done.Add(eye);
                    foreach (var e in World.InSphere(eye, reach)) if (seenIds.Add(e.EntityId)) near.Add(e);
                }
                var gridList = new List<KeyValuePair<double, MyCubeGrid>>();
                foreach (var e in near)
                {
                    var g = e as MyCubeGrid;
                    if (g != null)
                    {
                        if (g.Physics == null || g.Closed || g.MarkedForClose || g.BlocksCount == 0) continue;
                        var vol = g.PositionComp.WorldVolume;
                        double d = eyes.Min(x => Vector3D.Distance(x, vol.Center)) - vol.Radius;
                        long owner = g.BigOwners.Count > 0 ? g.BigOwners[0] : 0;
                        bool ours = owner != 0 && World.IsOwnerSide(p.IdentityId, owner);
                        if (d > (ours ? C.CommandGridRange : C.CommandSightRange)) continue;
                        gridList.Add(new KeyValuePair<double, MyCubeGrid>(d, g));
                        continue;
                    }
                    var c = e as MyCharacter;
                    if (c == null || c.IsDead || c == me || myBodies.Contains(c.EntityId)) continue;
                    var cp = c.PositionComp.GetPosition();
                    if (eyes.Min(x => Vector3D.Distance(x, cp)) > C.CommandSightRange) continue;
                    long cid = c.GetPlayerIdentityId();
                    var rel = cid == 0 ? Relation.Hostile : World.RelationTo(p.IdentityId, cid);
                    string kind = m_p.Registry.FindByCharacter(c.EntityId) != null ? "soldier" : c.IsBot ? "npc" : "player";
                    if (contacts.Count < 150)
                        contacts.Add(new { id = c.EntityId.ToString(), name = c.DisplayName ?? "", kind, rel = RelName(rel), p = V(cp) });
                }
                foreach (var kv in gridList.OrderBy(k => k.Key).Take(Math.Max(1, C.CommandMaxGrids)))
                {
                    var g = kv.Value;
                    long owner = g.BigOwners.Count > 0 ? g.BigOwners[0] : 0;
                    var rel = owner == 0 ? Relation.Neutral : World.RelationTo(p.IdentityId, owner);
                    bool ours = owner != 0 && World.IsOwnerSide(p.IdentityId, owner);
                    int free = 0, total = 0;
                    if (ours)
                        foreach (var s in g.GetFatBlocks<MyCockpit>())
                        {
                            if (s is Sandbox.Game.Entities.Blocks.MyCryoChamber || !s.IsFunctional) continue;
                            total++;
                            if (s.Pilot == null) free++;
                        }
                    var wm = g.WorldMatrix;
                    var vol = g.PositionComp.WorldVolume;
                    grids.Add(new
                    {
                        id = g.EntityId.ToString(),
                        name = ours || rel == Relation.Ally ? g.DisplayName : (g.IsStatic ? "Station" : "Grid"),
                        rel = owner == 0 ? "none" : RelName(rel),
                        size = g.GridSize,
                        stat = g.IsStatic,
                        m = new[] { R4(wm.Right.X), R4(wm.Right.Y), R4(wm.Right.Z), R4(wm.Up.X), R4(wm.Up.Y), R4(wm.Up.Z), R4(wm.Backward.X), R4(wm.Backward.Y), R4(wm.Backward.Z), R2(wm.Translation.X), R2(wm.Translation.Y), R2(wm.Translation.Z) },
                        c = V(vol.Center),
                        r = R2(vol.Radius),
                        blocks = g.BlocksCount,
                        key = ShapeKeyOf(g),
                        seats = free,
                        seatsTotal = total,
                    });
                    shapesWanted[g.EntityId] = g;
                }
            }

            return new
            {
                online = true,
                alive,
                name = p.DisplayName ?? "",
                me = mePos.HasValue ? V(mePos.Value) : null,
                meSeat = alive && me.Parent is MyCockpit ? ((MyCockpit)me.Parent).CubeGrid.EntityId.ToString() : null,
                focus = focus.Equals(Vector3D.Zero) ? null : V(focus),
                planets = Planets(),
                soldiers,
                grids,
                contacts,
                terrain = focus.Equals(Vector3D.Zero) ? null : TerrainAt(p.SteamUserId, focus),
                log = LogOf(p.SteamUserId),
                limits = new { order = C.CommandMaxOrderDistance, sight = C.CommandSightRange },
            };
        }

        static double R4(double v) { return Math.Round(v, 5); }

        static string RelName(Relation r)
        {
            switch (r)
            {
                case Relation.Owner: return "own";
                case Relation.Faction: return "faction";
                case Relation.Ally: return "ally";
                case Relation.Neutral: return "neutral";
                default: return "enemy";
            }
        }

        List<object> m_planets; DateTime m_planetsAt;
        List<object> Planets()
        {
            if (m_planets != null && DateTime.UtcNow < m_planetsAt) return m_planets;
            m_planets = new List<object>();
            foreach (var pl in MyEntities.GetEntities().OfType<MyPlanet>())
            {
                if (pl == null || pl.Closed) continue;
                var c = pl.PositionComp.GetPosition();
                m_planets.Add(new { name = pl.StorageName ?? "", gen = pl.Generator != null ? pl.Generator.Id.SubtypeName : "", x = R2(c.X), y = R2(c.Y), z = R2(c.Z), rMin = pl.MinimumRadius, rMax = pl.MaximumRadius, rAvg = pl.AverageRadius });
            }
            m_planetsAt = DateTime.UtcNow.AddMinutes(5);
            return m_planets;
        }

        /// <summary>
        /// Ground heights round the focus point for the page's close-up view: a square of samples on the planet's
        /// surface, as heights above the centre sample along "up". Rebuilt when the focus moves 60 m or after a minute.
        /// </summary>
        object TerrainAt(ulong steam, Vector3D focus)
        {
            Terrain t;
            bool have = m_terrain.TryGetValue(steam, out t);
            if (have && Vector3D.Distance(t.Center, focus) < 60 && (DateTime.UtcNow - t.At).TotalSeconds < 60) return t.Data;
            object old = have && Vector3D.Distance(t.Center, focus) < 200 ? t.Data : null; // shown until the new patch is ready
            try
            {
                TerrainJob job;
                if (!m_terrainJobs.TryGetValue(steam, out job) || Vector3D.Distance(job.Focus, focus) > 60)
                {
                    var planet = MyGamePruningStructure.GetClosestPlanet(focus);
                    if (planet == null || planet.Closed || Vector3D.Distance(focus, planet.PositionComp.GetPosition()) > planet.MaximumRadius * 1.3)
                    {
                        m_terrainJobs.Remove(steam);
                        m_terrain[steam] = new Terrain { Center = focus, At = DateTime.UtcNow, Data = null };
                        return null;
                    }
                    var pc = planet.PositionComp.GetPosition();
                    var f = focus;
                    var o = planet.GetClosestSurfacePointGlobal(ref f);
                    var up = Vector3D.Normalize(o - pc);
                    var refAxis = Math.Abs(up.Y) < 0.9 ? Vector3D.Up : Vector3D.Right;
                    var east = Vector3D.Normalize(Vector3D.Cross(refAxis, up));
                    int n = Math.Max(9, Math.Min(81, C.CommandTerrainSamples));
                    job = new TerrainJob { Focus = focus, Planet = planet, O = o, Up = up, East = east, North = Vector3D.Cross(up, east), N = n, Step = Math.Max(2, Math.Min(50, C.CommandTerrainStep)), H = new List<double>(n * n) };
                    m_terrainJobs[steam] = job;
                }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                double half = (job.N - 1) / 2.0;
                while (job.Next < job.N * job.N && sw.Elapsed.TotalMilliseconds < 2)
                {
                    for (int k = 0; k < 64 && job.Next < job.N * job.N; k++, job.Next++)
                    {
                        int i = job.Next / job.N, j = job.Next % job.N;
                        var q = job.O + job.East * ((j - half) * job.Step) + job.North * ((i - half) * job.Step);
                        var sp = job.Planet.GetClosestSurfacePointGlobal(ref q);
                        job.H.Add(Vector3D.Dot(sp - job.O, job.Up));
                    }
                }
                if (job.Next < job.N * job.N) return old;
                m_terrainJobs.Remove(steam);
                var data = new { o = V(job.O), up = V6(job.Up), e = V6(job.East), n = V6(job.North), step = job.Step, count = job.N, h = CommandRules.PackHeights(job.H) };
                m_terrain[steam] = new Terrain { Center = focus, At = DateTime.UtcNow, Data = data };
                return data;
            }
            catch (Exception e)
            {
                Log.Warn(e, "GwInfantry: command map terrain failed");
                m_terrainJobs.Remove(steam);
                m_terrain[steam] = new Terrain { Center = focus, At = DateTime.UtcNow, Data = null };
                return null;
            }
        }

        static double[] V6(Vector3D v) { return new[] { Math.Round(v.X, 6), Math.Round(v.Y, 6), Math.Round(v.Z, 6) }; }

        static string ShapeKeyOf(MyCubeGrid g)
        {
            return CommandRules.ShapeKey(g.BlocksCount, g.Min.X, g.Min.Y, g.Min.Z, g.Max.X, g.Max.Y, g.Max.Z);
        }

        List<CommandRules.BlockCell> ReadShape(MyCubeGrid g)
        {
            var cells = new List<CommandRules.BlockCell>(Math.Min(g.BlocksCount, C.CommandMaxGridBlocks));
            foreach (var b in g.GetBlocks())
            {
                if (cells.Count >= C.CommandMaxGridBlocks) break;
                var size = b.Max - b.Min + Vector3I.One;
                cells.Add(new CommandRules.BlockCell
                {
                    MinX = Clamp16(b.Min.X), MinY = Clamp16(b.Min.Y), MinZ = Clamp16(b.Min.Z),
                    SizeX = (byte)Math.Max(1, Math.Min(255, size.X)), SizeY = (byte)Math.Max(1, Math.Min(255, size.Y)), SizeZ = (byte)Math.Max(1, Math.Min(255, size.Z)),
                    Kind = KindOf(b),
                });
            }
            return cells;
        }

        static short Clamp16(int v) { return (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, v)); }

        static CommandRules.BlockKind KindOf(MySlimBlock b)
        {
            var sub = b.BlockDefinition != null ? b.BlockDefinition.Id.SubtypeName ?? "" : "";
            if (sub.IndexOf("Window", StringComparison.OrdinalIgnoreCase) >= 0 || sub.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0) return CommandRules.BlockKind.Glass;
            var fb = b.FatBlock;
            if (fb == null) return CommandRules.BlockKind.Armor;
            if (fb is Sandbox.Game.Entities.Blocks.MyCryoChamber) return CommandRules.BlockKind.Cryo;
            if (fb is MyCockpit) return CommandRules.BlockKind.Seat;
            if (fb is Sandbox.ModAPI.IMyDoor) return CommandRules.BlockKind.Door;
            if (fb is MyMedicalRoom) return CommandRules.BlockKind.Medical;
            if (fb is Sandbox.ModAPI.IMyUserControllableGun) return CommandRules.BlockKind.Weapon;
            return CommandRules.BlockKind.Functional;
        }

        // ------------------------------------------------------------------ order results shown on the page

        void Note(ulong steam, string text)
        {
            List<object> l;
            if (!m_log.TryGetValue(steam, out l)) m_log[steam] = l = new List<object>();
            l.Add(new { t = UnixMs(DateTime.UtcNow), text });
            if (l.Count > 12) l.RemoveAt(0);
        }

        List<object> LogOf(ulong steam)
        {
            List<object> l;
            return m_log.TryGetValue(steam, out l) ? new List<object>(l) : new List<object>();
        }

        // ------------------------------------------------------------------ carrying out orders

        void ApplyOrders()
        {
            List<MapOrder> todo;
            lock (m_lock) { todo = m_inbox.ToList(); m_inbox.Clear(); }
            if (todo.Count == 0) return;
            m_next = DateTime.MinValue; // send the result straight away so the map shows it quickly
            var online = World.OnlinePlayers();
            foreach (var o in todo)
            {
                ulong steam;
                ulong.TryParse(o.Steam, out steam);
                try
                {
                    var why = CommandRules.Check(o);
                    if (why != null) { if (steam != 0) Note(steam, "Order refused: " + why + "."); continue; }
                    IMyPlayer p;
                    if (!online.TryGetValue(steam, out p)) { Note(steam, "You're not in the game: soldiers only take orders while you are."); continue; }
                    Note(steam, Apply(o, p));
                    OrdersDone++;
                }
                catch (Exception e)
                {
                    Log.Error(e, "GwInfantry: command map order failed");
                    if (steam != 0) Note(steam, "That order failed on the server.");
                }
            }
        }

        string Apply(MapOrder o, IMyPlayer p)
        {
            var steam = p.SteamUserId;
            if (o.Kind == "focus") { m_focus[steam] = new Vector3D(o.X.Value, o.Y.Value, o.Z.Value); return "Map view moved."; }
            if (World.FactionOf(p.IdentityId) == null) return "Join a faction to command your soldiers.";
            var ids = new HashSet<string>(o.Ids.Select(i => Guid.Parse(i).ToString("N")));
            var npcs = m_p.Registry.All.Where(r => r.State == NpcState.Active && ids.Contains(CommandRules.IdOf(r.Id))
                && (r.OwnerSteamId == steam || (r.LeaderIdentityId != 0 && r.LeaderIdentityId == p.IdentityId))).ToList();
            if (npcs.Count == 0) return "None of those soldiers are on duty.";
            var bodies = npcs.ToDictionary(r => r.Id, r => World.Character(r.CharacterEntityId));
            npcs = npcs.Where(r => bodies[r.Id] != null).ToList();
            if (npcs.Count == 0) return "Those soldiers have no body right now (down or packed up).";

            switch (o.Kind)
            {
                case "move":
                case "attackmove":
                {
                    var pt = new Vector3D(o.X.Value, o.Y.Value, o.Z.Value);
                    long gridId;
                    var onGrid = long.TryParse(o.Grid, out gridId) ? World.Entity<MyCubeGrid>(gridId) : null;
                    if (onGrid == null) pt = SnapToGround(pt);
                    int sent = 0, far = 0;
                    foreach (var r in npcs)
                    {
                        var ch = bodies[r.Id];
                        if (Vector3D.Distance(ch.PositionComp.GetPosition(), pt) > C.CommandMaxOrderDistance) { far++; continue; }
                        if (ch.Parent is MyCockpit) Internals.Unseat(ch);
                        m_p.Seats.Forget(r.Id);
                        r.Order = new Order { Kind = OrderKind.Goto, Point = World.ToPos(pt), Spacing = onGrid != null ? 1.5 : 0 };
                        if (o.Kind == "attackmove") r.Hostile = true;
                        sent++;
                    }
                    var msg = sent + " soldier(s) " + (o.Kind == "attackmove" ? "attack-moving" : "moving") + (onGrid != null ? " into " + Label(onGrid, p) : "") + ".";
                    if (far > 0) msg += " " + far + " too far away (over " + (C.CommandMaxOrderDistance / 1000).ToString("0.#") + " km).";
                    return msg;
                }

                case "hold":
                    foreach (var r in npcs)
                    {
                        if (bodies[r.Id].Parent is MyCockpit) continue;
                        m_p.Seats.Forget(r.Id);
                        r.Order = new Order { Kind = OrderKind.Hold, Point = World.ToPos(bodies[r.Id].PositionComp.GetPosition()) };
                    }
                    return npcs.Count + " soldier(s) holding where they are.";

                case "follow":
                case "recall":
                    foreach (var r in npcs)
                    {
                        if (bodies[r.Id].Parent is MyCockpit) Internals.Unseat(bodies[r.Id]);
                        m_p.Seats.Forget(r.Id);
                        r.Order = new Order { Kind = o.Kind == "follow" ? OrderKind.Follow : OrderKind.Recall };
                    }
                    return npcs.Count + " soldier(s) " + (o.Kind == "follow" ? "following you." : "coming back to you.");

                case "embark":
                {
                    var grid = World.Entity<MyCubeGrid>(long.Parse(o.Grid));
                    if (grid == null) return "That vehicle isn't there any more.";
                    long owner = grid.BigOwners.Count > 0 ? grid.BigOwners[0] : 0;
                    if (owner == 0 || !World.IsOwnerSide(p.IdentityId, owner)) return "Soldiers only get into your own or your faction's vehicles.";
                    int going = 0, far = 0, already = 0;
                    foreach (var r in npcs)
                    {
                        var ch = bodies[r.Id];
                        var seat = ch.Parent as MyCockpit;
                        if (seat != null && seat.CubeGrid == grid) { already++; continue; }
                        if (Vector3D.Distance(ch.PositionComp.GetPosition(), grid.PositionComp.WorldVolume.Center) > C.CommandMaxOrderDistance) { far++; continue; }
                        if (seat != null) Internals.Unseat(ch);
                        m_p.Seats.Forget(r.Id);
                        r.Order = new Order { Kind = OrderKind.Embark, TargetEntityId = grid.EntityId };
                        going++;
                    }
                    var msg = going + " soldier(s) heading for " + Label(grid, p) + " to take seats.";
                    if (already > 0) msg += " " + already + " already aboard.";
                    if (far > 0) msg += " " + far + " too far away.";
                    return msg;
                }

                case "disembark":
                    return m_p.Seats.Dismount(npcs);

                case "dig":
                    foreach (var r in npcs)
                    {
                        if (bodies[r.Id].Parent is MyCockpit) continue;
                        r.Order = new Order { Kind = OrderKind.Dig, Point = World.ToPos(bodies[r.Id].PositionComp.GetPosition()) };
                        m_p.Controller.ResetDig(r.Id);
                    }
                    return npcs.Count + " soldier(s) digging in.";

                case "weld":
                    foreach (var r in npcs)
                    {
                        if (bodies[r.Id].Parent is MyCockpit) Internals.Unseat(bodies[r.Id]);
                        r.Order = new Order { Kind = OrderKind.Weld };
                    }
                    return npcs.Count + " soldier(s) welding your blocks near them.";

                case "hostile":
                case "defensive":
                    foreach (var r in npcs) r.Hostile = o.Kind == "hostile";
                    return npcs.Count + " soldier(s) " + (o.Kind == "hostile" ? "hunting enemies nearby." : "only shooting back now.");

                case "attack":
                {
                    long tid;
                    if (long.TryParse(o.Target, out tid))
                    {
                        var target = World.Character(tid);
                        if (target == null || target.IsDead) return "That target is gone.";
                        long ident = target.GetPlayerIdentityId();
                        var rel = ident == 0 ? Relation.Hostile : World.RelationTo(p.IdentityId, ident);
                        bool provoked = ident != 0 && m_p.Controller.Provoked.IsProvoked(p.IdentityId, ident, DateTime.UtcNow, C);
                        if (!TargetRules.MayShoot(rel, provoked))
                            return rel == Relation.Neutral ? "They only attack neutrals who shot you in the last " + (C.NeutralProvokedSeconds / 60) + " min." : "They won't attack friends.";
                        foreach (var r in npcs)
                        {
                            if (bodies[r.Id].Parent is MyCockpit) Internals.Unseat(bodies[r.Id]);
                            m_p.Seats.Forget(r.Id);
                            r.Order = new Order { Kind = OrderKind.Attack, TargetEntityId = tid };
                        }
                        return npcs.Count + " soldier(s) attacking " + (target.DisplayName ?? "the target") + ".";
                    }
                    var grid = World.Entity<MyCubeGrid>(long.Parse(o.Grid));
                    if (grid == null) return "That grid is gone.";
                    long gOwner = grid.BigOwners.Count > 0 ? grid.BigOwners[0] : 0;
                    if (gOwner == 0 || World.RelationTo(p.IdentityId, gOwner) != Relation.Hostile) return "They only shoot grids owned by enemies.";
                    var at = new Vector3D(o.X.Value, o.Y.Value, o.Z.Value);
                    foreach (var r in npcs)
                    {
                        if (bodies[r.Id].Parent is MyCockpit) Internals.Unseat(bodies[r.Id]);
                        m_p.Seats.Forget(r.Id);
                        r.Order = new Order { Kind = OrderKind.Attack, TargetEntityId = grid.EntityId, Point = World.ToPos(at) };
                    }
                    return npcs.Count + " soldier(s) firing on the enemy " + (grid.IsStatic ? "station." : "grid.");
                }
            }
            return "Unknown order.";
        }

        static string Label(MyCubeGrid g, IMyPlayer p) { return g.DisplayName ?? (g.IsStatic ? "the station" : "the vehicle"); }

        /// <summary>A ground point picked on the map: put it on the planet's real surface (the page's terrain is coarser).</summary>
        static Vector3D SnapToGround(Vector3D pt)
        {
            try
            {
                var planet = MyGamePruningStructure.GetClosestPlanet(pt);
                if (planet == null) return pt;
                var pc = planet.PositionComp.GetPosition();
                var q = pt;
                var s = planet.GetClosestSurfacePointGlobal(ref q);
                // Only when the click was near the ground (not a point up in the air over a cliff edge).
                if (Math.Abs(Vector3D.Distance(pt, pc) - Vector3D.Distance(s, pc)) < 40) return s + Vector3D.Normalize(s - pc) * 0.3;
            }
            catch (Exception) { }
            return pt;
        }
    }
}
