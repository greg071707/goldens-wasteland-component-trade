// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using GoldensWasteland.Water;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Audio;
using VRage.Game.ModAPI;
using VRage.Game.ObjectBuilders.Components;
using VRage.Utils;
using VRageMath;

namespace GwWater
{
    // 1.5: what the deep does to people and blocks. Server only, so it works for Xbox players.
    //
    // No air under water: the game asks the planet how much oxygen there is at a point. Under the surface the answer
    // becomes 0, and the game's own rules do the rest: an open helmet suffocates, a closed one uses the suit's oxygen,
    // and airtight rooms and cockpits keep the air they hold. Nothing else hurts a swimmer, so nobody is hurt twice.
    //
    // Crush depth (1.6): whatever comes close to the sea floor (CrushZoneMeters, anywhere in the sea) is warned for
    // CrushGraceSeconds and then breaks up block by block. Submarines above that are safe at any depth, and wrecks that
    // sank to the bottom clear themselves away. The work is spread out: a few blocks per tick over all grids, and only
    // a few may break in one.
    public class DeepSea
    {
        public static DeepSea Current;                       // read by the oxygen patch
        public static readonly MyStringHash Pressure = MyStringHash.GetOrCompute("Pressure");
        public static string OxygenState = "not patched";

        private const double HeadHeight = 1.75;              // a point is a player's feet: his mouth is this much higher
        private const int ForgetTicks = 3600;                // a ship that comes up for less than this gets no new grace time
        private const int StillInside = 90;                  // ticks since it was last seen in the zone
        private const double Safe = 1e9;                     // metres above the zone for a spot that can't be crushed
        private const double NearMeters = 40;                // people this close to a grid in the zone see its countdown
        private const int SmallGrid = 5;                     // no message to the owner for this few blocks

        private readonly WaterEngine _e;
        private readonly Action<string> _info, _warn;
        private WaterSettings S { get { return _e.Settings; } }

        public class Pressed
        {
            public MyCubeGrid Grid;
            public WaterEngine.Ocean Ocean;
            public int Entered, LastInside, PassStart = -1, Next;
            public int Size;                                 // blocks it had when it came in
            public bool Piece;                               // broke off a ship that was being crushed
            public double Above;                             // metres its lowest part is above the zone (negative = inside)
            public double Share;                             // part of a block's strength this pass takes
            public bool Harmed;                              // it really lost strength (not protected by a safe zone or plugin)
            public readonly List<MySlimBlock> Blocks = new List<MySlimBlock>();
        }

        private readonly Dictionary<long, Pressed> _pressed = new Dictionary<long, Pressed>();
        private readonly List<Pressed> _order = new List<Pressed>();
        private readonly List<long> _remove = new List<long>();
        private readonly Dictionary<MySlimBlock, float> _batch = new Dictionary<MySlimBlock, float>();
        private readonly Dictionary<string, int> _told = new Dictionary<string, int>();
        private readonly List<IMyPlayer> _players = new List<IMyPlayer>();
        private int _tick, _turn, _look, _faults, _logs, _logsFrom;

        public int GridsPressed { get { return _pressed.Count; } }
        public long BlocksBroken;
        public double MaxMs;                                 // slowest tick so far
        public string SlowestDid = "";
        public int TicksPressed, TicksOver5Ms;
        public double PressMs;                               // all of them together
        private const double TickBudgetMs = 1.0;             // no new block is started after this
        private int _did, _broke;
        private readonly System.Diagnostics.Stopwatch _watch = new System.Diagnostics.Stopwatch();

        public DeepSea(WaterEngine engine, Action<string> info, Action<string> warn)
        {
            _e = engine; _info = info; _warn = warn;
            _e.DepthNote = DepthNote;
        }

        public void Reset() { _pressed.Clear(); _order.Clear(); _told.Clear(); _faults = 0; }

        // ---------------------------------------------------------------- no air under water

        public static MethodInfo FindOxygen()
        {
            return typeof(MyPlanet).GetMethod("GetOxygenForPosition", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(Vector3D) }, null);
        }

        public static readonly MethodInfo OxygenSuffix = typeof(DeepSea).GetMethod("AfterOxygen", BindingFlags.Static | BindingFlags.NonPublic);

        private static void AfterOxygen(MyPlanet __instance, Vector3D worldPoint, ref float __result)
        {
            if (__result <= 0) return;
            var d = Current;
            if (d == null) return;
            try { if (d.NoAirAt(__instance, worldPoint)) __result = 0; }
            catch (Exception) { }                            // unsure: leave the game's own answer
        }

        // 1.6: people on a ship with vents or gas tanks. The game gives everybody inside the outline of such a ship the air
        // of one outer corner of it, and at sea that corner is under water: an open helmet would suffocate on deck.
        // A sealed room keeps its own air; everywhere else it counts where the person is.
        public static MethodInfo FindRoom()
        {
            return typeof(MyGridGasSystem).GetMethod("GetSafeOxygenBlock", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(Vector3D) }, null);
        }

        public static readonly MethodInfo RoomSuffix = typeof(DeepSea).GetMethod("AfterRoom", BindingFlags.Static | BindingFlags.NonPublic);

        private static void AfterRoom(Vector3D position, ref MyOxygenBlock __result)
        {
            var d = Current;
            if (d == null || __result == null || __result.Room == null || __result.Room.IsAirtight) return;
            try { if (d.AtSea(position)) __result = new MyOxygenBlock(); }
            catch (Exception) { }
        }

        private bool AtSea(Vector3D p)
        {
            if (!S.Enabled || _e.Suspended || !S.NoOxygenUnderwater) return false;
            var o = _e.OceanAt(p);
            return o != null && o.Calm(p, _e.Surface) < 500;
        }

        public bool NoAirAt(MyPlanet planet, Vector3D p)
        {
            if (!S.Enabled || _e.Suspended || !S.NoOxygenUnderwater) return false;
            WaterEngine.Ocean o = null;
            var oceans = _e.OceansNow;
            for (int i = 0; i < oceans.Length; i++) if (oceans[i].Planet == planet) { o = oceans[i]; break; }
            if (o == null || o.Height(p, _e.Surface) > -HeadHeight) return false;
            if (o.DryZoneAt(p) != null) return false;
            // a mine under dry land has air; a hole dug into the sea floor has none (a sealed base there keeps its own)
            var ground = planet.GetClosestSurfacePointGlobal(p);
            double rGround = (ground - o.Center).Length();
            if ((p - o.Center).Length() < rGround - 2 && o.Height(ground, _e.Surface) > 0) return false;
            return !HullKeepsDry(o, p);
        }

        // Below deck on a ship that sticks out of the water: its hull keeps the sea out, open hatch or not.
        public bool HullKeepsDry(WaterEngine.Ocean o, Vector3D p)
        {
            var up = Vector3D.Normalize(p - o.Center);
            var grids = _e.GridsNow;
            for (int i = 0; i < grids.Length; i++)
            {
                var g = grids[i];
                if (g == null || g.MarkedForClose || g.Closed || g.WorldAABB.Contains(p) == ContainmentType.Disjoint) continue;
                if (WaterEngine.Encloses(g, p, up) && Highest(g, o) > 0.5) return true;
            }
            return false;
        }

        private static void Corners(IMyCubeGrid g, Vector3D[] to)
        {
            var box = g.LocalAABB; var m = g.WorldMatrix;
            for (int i = 0; i < 8; i++)
                to[i] = Vector3D.Transform(new Vector3D((i & 1) == 0 ? box.Min.X : box.Max.X, (i & 2) == 0 ? box.Min.Y : box.Max.Y,
                                                        (i & 4) == 0 ? box.Min.Z : box.Max.Z), m);
        }

        private double Highest(IMyCubeGrid g, WaterEngine.Ocean o)
        {
            var c = new Vector3D[8];
            Corners(g, c);
            double best = double.MinValue;
            for (int i = 0; i < 8; i++) best = Math.Max(best, o.Height(c[i], _e.Surface));
            return best;
        }

        // ---------------------------------------------------------------- crush depth

        // Metres above the planet's original ground (negative = under it).
        private static double OverGround(WaterEngine.Ocean o, Vector3D p)
        {
            return (p - o.Center).Length() - (o.Planet.GetClosestSurfacePointGlobal(p) - o.Center).Length();
        }

        // Metres a spot is above the crush zone, negative = inside it. The planet's height maps are only looked at (once)
        // for spots that are deep enough. Rock holds the pressure: a base dug into the ground is never in the zone.
        public double AboveCrush(WaterEngine.Ocean o, Vector3D p)
        {
            double above, ground;
            if (S.CrushWhere == "deepest")
            {
                above = (p - o.Center).Length() - (o.Planet.AverageRadius - S.DeepestSeaFloorMeters + S.CrushZoneMeters);
                if (above >= 0) return above;
                ground = OverGround(o, p);
            }
            else if (S.CrushWhere == "depth")
            {
                above = S.CrushBelowMeters + o.Calm(p, _e.Surface);
                if (above >= 0) return above;
                ground = OverGround(o, p);
            }
            else
            {
                above = S.CrushMinDepthMeters + o.Calm(p, _e.Surface);
                if (above > 100 + S.CrushWarnMeters) return above;
                ground = OverGround(o, p);
                above = Math.Max(above, ground - S.CrushZoneMeters);
            }
            return S.DryUnderground && ground < -2 ? Safe : above;
        }

        // The same for a whole grid: its lowest value, from points spread over its box.
        public double AboveCrush(WaterEngine.Ocean o, MyCubeGrid g)
        {
            var vol = g.PositionComp.WorldVolume;
            if (o.DryZoneAt(vol.Center) != null) return Safe;
            double above = AboveCrush(o, vol.Center);
            if (above < Safe && above > vol.Radius * 2 + 50) return above - vol.Radius;
            var box = g.PositionComp.LocalAABB;
            var m = g.PositionComp.WorldMatrixRef;
            int n = vol.Radius > 25 ? 3 : 2;                 // the corners; for a big ship also the middles between them
            for (int i = 0; i < n * n * n; i++)
            {
                var part = new Vector3(i % n, i / n % n, i / (n * n)) / (n - 1);
                above = Math.Min(above, AboveCrush(o, Vector3D.Transform(box.Min + box.Size * part, m)));
            }
            return above;
        }

        private bool InZone(WaterEngine.Ocean o, MyCubeGrid g, out double above)
        {
            above = AboveCrush(o, g);
            return above < 0 && MySessionComponentSafeZones.IsActionAllowed(g, MySafeZoneAction.Damage);
        }

        private string DepthNote(WaterEngine.Ocean o, Vector3D p)
        {
            if (!S.CrushDepth) return "";
            double a = AboveCrush(o, p);
            if (a > 100 + S.CrushWarnMeters) return "";
            return string.Format(CultureInfo.InvariantCulture, a > 0 ? ", crush zone {0:0} m below" : ", CRUSH ZONE: GO UP {0:0} m", Math.Abs(a));
        }

        // Every block of a ship is pressed once in this many ticks: 24 times until the last one breaks.
        private int PassTicks { get { return (int)MathHelper.Clamp(S.CrushMinutes * 3600 / 24, 60, 1200); } }

        // Game thread, every tick, after the water itself.
        public void Update()
        {
            _tick++;
            if (!S.Enabled || _e.Suspended) { if (_pressed.Count > 0) Reset(); return; }
            if (_faults >= 5) return;
            _watch.Restart();
            try
            {
                if (S.CrushDepth) LookForGrids();
                if (_tick % 30 == 10) CheckPressed();
                if (_tick % 60 == 40) Warnings();
                if (_order.Count > 0) Press();
            }
            catch (Exception ex)
            {
                _faults++;
                _warn("GwWater: crush depth failed (" + _faults + " of 5, then it stays off until a restart): " + ex);
            }
            _watch.Stop();
            double ms = _watch.Elapsed.TotalMilliseconds;
            if (_did > 0) { TicksPressed++; PressMs += ms; }
            if (ms > 5) TicksOver5Ms++;
            if (ms > MaxMs) { MaxMs = ms; SlowestDid = _did + " blocks pressed, " + _broke + " broken"; }
            _did = _broke = 0;
        }

        // A few of the grids near the sea every tick, each of them about once a second.
        private void LookForGrids()
        {
            var grids = _e.GridsNow;
            for (int i = (grids.Length + 59) / 60; i > 0; i--)
            {
                if (++_look >= grids.Length) _look = 0;
                var g = grids[_look] as MyCubeGrid;
                if (g == null || g.MarkedForClose || g.Closed || g.IsPreview || g.Physics == null || _pressed.ContainsKey(g.EntityId)) continue;
                var o = _e.OceanAt(g.PositionComp.WorldAABB.Center);
                double above;
                if (o != null && InZone(o, g, out above)) Enter(g, o, above);
            }
        }

        private void Enter(MyCubeGrid g, WaterEngine.Ocean o, double above)
        {
            bool piece = PieceOfPressed(g);
            var p = new Pressed { Grid = g, Ocean = o, Above = above, Piece = piece, Size = g.BlocksCount, LastInside = _tick,
                                  Entered = piece ? _tick - (int)(S.CrushGraceSeconds * 60) : _tick };
            _pressed[g.EntityId] = p;
            _order.Add(p);
            if (piece) return;
            var at = g.PositionComp.WorldAABB.Center;
            Log(string.Format(CultureInfo.InvariantCulture, "GwWater: {0} ({1} blocks, owner {2}) is in the crush zone, {3:0} m deep and {4:0} m above the sea floor. It breaks in {5:0} s.",
                g.DisplayName, p.Size, Owner(g), -o.Calm(at, _e.Surface), OverGround(o, at), S.CrushGraceSeconds));
            if (p.Size > SmallGrid && g.BigOwners.Count > 0 && !Told("own" + g.EntityId, 18000))
                MyVisualScriptLogicProvider.SendChatMessage(string.Format(CultureInfo.InvariantCulture,
                    "{0} is at crush depth near the sea floor. It breaks in {1:0} seconds unless it goes up.", g.DisplayName, S.CrushGraceSeconds), "Sea", g.BigOwners[0], "Red");
        }

        // Twice a second: are the grids we know still in the zone, and which can be forgotten?
        private void CheckPressed()
        {
            for (int i = _order.Count - 1; i >= 0; i--)
            {
                var p = _order[i];
                bool gone = p.Grid.Closed || p.Grid.MarkedForClose;
                double above;
                if (!gone && S.CrushDepth && InZone(p.Ocean, p.Grid, out above)) { p.LastInside = _tick; p.Above = above; }
                if (!gone && S.CrushDepth && _tick - p.LastInside <= ForgetTicks) continue;
                _order.RemoveAt(i);
                _remove.Add(p.Grid.EntityId);
                if (p.Harmed && !p.Piece)
                    Log(string.Format(CultureInfo.InvariantCulture, gone ? "GwWater: {0} ({1} blocks) is gone, {3:0} s after it came into the crush zone."
                                                                         : "GwWater: {0} left the crush zone with {2} of {1} blocks.",
                        p.Grid.DisplayName, p.Size, gone ? 0 : p.Grid.BlocksCount, (_tick - p.Entered) / 60.0));
            }
            foreach (var id in _remove) _pressed.Remove(id);
            _remove.Clear();
        }

        // At most 30 lines in 10 minutes, so a rain of wreckage can't fill the server's log.
        private void Log(string text)
        {
            if (_tick - _logsFrom > 36000) { _logsFrom = _tick; _logs = 0; }
            if (_logs < 30) _info(text);
            else if (_logs == 30) _info("GwWater: more grids are in the crush zone (!water deep lists them).");
            _logs++;
        }

        private static string Owner(MyCubeGrid g)
        {
            var id = g.BigOwners.Count == 0 ? null : MySession.Static.Players.TryGetIdentity(g.BigOwners[0]);
            return id == null ? "nobody" : id.DisplayName;
        }

        // A piece that broke off a ship that is being crushed gets no new grace time.
        private bool PieceOfPressed(MyCubeGrid g)
        {
            var c = g.PositionComp.WorldAABB.Center;
            for (int i = 0; i < _order.Count; i++)
                if (_order[i].Harmed && _order[i].Grid.PositionComp.WorldVolume.Contains(c) != ContainmentType.Disjoint) return true;
            return false;
        }

        private bool Inside(Pressed p) { return _tick - p.LastInside <= StillInside; }

        // Seconds until it starts to break (negative = it is breaking).
        private double SecondsLeft(Pressed p) { return S.CrushGraceSeconds - (_tick - p.Entered) / 60.0; }

        private void Press()
        {
            int blocks = S.CrushBlocksPerTick, looks = blocks * 8, breaks = S.CrushBreaksPerTick, pass = PassTicks;
            for (int n = 0; n < _order.Count && blocks > 0 && looks > 0 && breaks > 0 && _watch.Elapsed.TotalMilliseconds < TickBudgetMs; n++)
            {
                var p = _order[_turn++ % _order.Count];
                if (p.Grid.Closed || p.Grid.MarkedForClose || !Inside(p) || SecondsLeft(p) > 0) continue;
                if (p.Next >= p.Blocks.Count)
                {
                    if (p.PassStart >= 0 && _tick - p.PassStart < pass) continue;
                    // a slow pass (many ships at once) takes more per block, so the time a block lasts stays the same
                    p.Share = (p.PassStart < 0 ? pass : Math.Min(_tick - p.PassStart, pass * 5)) / (S.CrushMinutes * 3600);
                    p.PassStart = _tick;
                    p.Next = 0;
                    p.Blocks.Clear();
                    foreach (var b in p.Grid.GetBlocks()) p.Blocks.Add(b);
                }
                // an equal turn for every ship, so one big wreck can't hold up the rest
                int turn = Math.Max(1, blocks / Math.Min(_order.Count, 4));
                _batch.Clear();
                while (p.Next < p.Blocks.Count && turn > 0 && looks-- > 0 && breaks > 0 && _watch.Elapsed.TotalMilliseconds < TickBudgetMs)
                {
                    var b = p.Blocks[p.Next++];
                    if (b == null || b.CubeGrid != p.Grid || b.IsDestroyed || AboveCrush(p.Ocean, b.WorldPosition) >= 0) continue;
                    turn--; blocks--;
                    _did++;
                    if (Squeeze(p, b)) { breaks--; _broke++; }
                }
                if (p.Next >= p.Blocks.Count) p.Blocks.Clear();
                if (_batch.Count > 0 && SomeoneSees(p.Grid)) MySlimBlock.SendDamageBatch(_batch, Pressure, 0);
            }
        }

        // Takes this pass's share of the block's strength. True when it broke.
        private bool Squeeze(Pressed p, MySlimBlock b)
        {
            // the same time for every kind of block: undo the game's armour multipliers
            double mult = b.BlockDefinition.GeneralDamageMultiplier * b.DamageRatio;
            if (mult <= 0.0001) return false;
            // every block has its own strength: the first ones go at once, the last ones after the full CrushMinutes, so a
            // ship visibly comes apart as soon as the warning time is over
            int hash = (b.Position.X * 73856093) ^ (b.Position.Y * 19349663) ^ (b.Position.Z * 83492791);
            double luck = 0.03 + 0.97 * ((hash & 0x3FF) / 1023.0);
            float damage = (float)(b.MaxIntegrity * p.Share / luck / mult);
            if (damage <= 0) return false;
            float before = b.Integrity - b.AccumulatedDamage;
            b.DoDamage(damage, Pressure, false, null, 0);
            if (b.IsDestroyed || b.CubeGrid != p.Grid) { p.Harmed = true; BlocksBroken++; return true; }
            if (b.Integrity - b.AccumulatedDamage < before) { p.Harmed = true; _batch[b] = damage; }
            return false;
        }

        // Players' games only hear about cracks in ships they have loaded.
        private bool SomeoneSees(MyCubeGrid g)
        {
            var at = g.PositionComp.GetPosition();
            double r = MySession.Static.Settings.SyncDistance + g.PositionComp.WorldVolume.Radius;
            foreach (var pl in MySession.Static.Players.GetOnlinePlayers())
                if (pl != null && pl.Character != null && Vector3D.DistanceSquared(pl.GetPosition(), at) < r * r) return true;
            return false;
        }

        // ---------------------------------------------------------------- warnings (once a second)

        private void Warnings()
        {
            if (_told.Count > 2000) _told.Clear();
            _players.Clear();
            MyAPIGateway.Players.GetPlayers(_players);
            foreach (var pl in _players)
            {
                if (pl == null || pl.IsBot || pl.Character == null || pl.Character.IsDead) continue;
                var pos = pl.GetPosition();
                var o = _e.OceanAt(pos);
                if (o == null || o.Calm(pos, _e.Surface) > 0) continue;
                if (S.NoOxygenUnderwater && !pl.Character.EnabledHelmet && pl.Character.OxygenLevel < 0.01f && NoAirAt(o.Planet, pos))
                    Tell(pl, "air", 900, "No air under water: close your helmet or get to a sealed room.");
                if (S.CrushDepth) CrushWarning(pl, pos, o);
            }
            _players.Clear();
        }

        // Once a second for everyone aboard or next to a grid in the zone: the seconds it still has.
        private void CrushWarning(IMyPlayer pl, Vector3D pos, WaterEngine.Ocean o)
        {
            var ent = pl.Controller == null || pl.Controller.ControlledEntity == null ? null : pl.Controller.ControlledEntity.Entity;
            var seat = ent as IMyCubeBlock;
            var g = seat == null ? null : seat.CubeGrid as MyCubeGrid;
            Pressed p = null;
            if (g != null) _pressed.TryGetValue(g.EntityId, out p);
            else p = NearestPressed(pos);
            if (p != null && Inside(p))
            {
                double left = SecondsLeft(p);
                if (left > 0)
                {
                    MyVisualScriptLogicProvider.ShowNotification(CrushText(p, g != null, left), 1050, "Red", pl.IdentityId);
                    int s = (int)Math.Ceiling(left);
                    if (s <= 10 || s % 15 == 0 || !Told("beep" + pl.IdentityId, 3600)) MyVisualScriptLogicProvider.PlayHudSound(MyGuiSounds.HudBleep, pl.IdentityId);
                }
                else if (p.Harmed) Tell(pl, "crush", 240, CrushText(p, g != null, left));
                return;
            }
            if (o.DryZoneAt(pos) != null) return;
            if (g != null)
            {
                double above = AboveCrush(o, g);
                if (above > 0 && above < S.CrushWarnMeters)
                    Tell(pl, "near", 900, string.Format(CultureInfo.InvariantCulture, "The crush zone is {0:0} m below you. Don't go deeper.", above));
            }
            else if (AboveCrush(o, pos) < 0)
                Tell(pl, "build", 18000, string.Format(CultureInfo.InvariantCulture, "You are at crush depth: anything built or left here breaks after {0:0} seconds.", S.CrushGraceSeconds));
        }

        public static string CrushText(Pressed p, bool aboard, double left)
        {
            string what = aboard ? "your ship" : p.Grid.DisplayName;
            string up = aboard ? string.Format(CultureInfo.InvariantCulture, " Go up {0:0} m!", Math.Max(1, Math.Ceiling(-p.Above))) : "";
            return left > 0 ? string.Format(CultureInfo.InvariantCulture, "CRUSH DEPTH!{0} The sea breaks {1} in {2:0} s", up, what, Math.Ceiling(left))
                            : "THE SEA IS CRUSHING " + what.ToUpperInvariant() + "!" + up;
        }

        private Pressed NearestPressed(Vector3D pos)
        {
            Pressed best = null;
            double bestD = NearMeters;
            for (int i = 0; i < _order.Count; i++)
            {
                var p = _order[i];
                if (p.Grid.Closed || !Inside(p)) continue;
                var vol = p.Grid.PositionComp.WorldVolume;
                double d = (vol.Center - pos).Length() - vol.Radius;
                if (d < bestD) { best = p; bestD = d; }
            }
            return best;
        }

        private bool Told(string key, int ticks)
        {
            int last;
            if (_told.TryGetValue(key, out last) && _tick - last < ticks) return true;
            _told[key] = _tick;
            return false;
        }

        private void Tell(IMyPlayer pl, string what, int every, string text)
        {
            if (!Told(what + pl.IdentityId, every)) MyVisualScriptLogicProvider.ShowNotification(text, 5000, "Red", pl.IdentityId);
        }

        // ---------------------------------------------------------------- text for chat commands

        private string Where()
        {
            var c = CultureInfo.InvariantCulture;
            return S.CrushWhere == "depth" ? string.Format(c, "everything deeper than {0:0} m", S.CrushBelowMeters)
                 : S.CrushWhere == "deepest" ? string.Format(c, "the lowest {0:0} m of the sea ({1:0} m down and deeper)", S.CrushZoneMeters, S.DeepestSeaFloorMeters - S.CrushZoneMeters)
                 : string.Format(c, "the last {0:0} m above the sea floor, where it is more than {1:0} m deep", S.CrushZoneMeters, S.CrushMinDepthMeters);
        }

        public string StatusText()
        {
            return "No air under water: " + (S.NoOxygenUnderwater ? OxygenState : "off") + ". Crush depth: " +
                (S.CrushDepth ? string.Format(CultureInfo.InvariantCulture, "{0}; {1:0} s warning, then gone within {2:0.#} min; {3} grids in it now, {4} blocks broken, {5:0.000} ms per tick while crushing, slowest {6:0.0} ms",
                    Where(), S.CrushGraceSeconds, S.CrushMinutes, _pressed.Count, BlocksBroken, TicksPressed == 0 ? 0 : PressMs / TicksPressed, MaxMs) : "off") +
                (_faults >= 5 ? " (STOPPED after errors, see the log)" : "") + ".";
        }

        public string HereText(Vector3D pos)
        {
            var o = _e.OceanAt(pos);
            if (o == null || o.Calm(pos, _e.Surface) > 0) return "";
            var c = CultureInfo.InvariantCulture;
            double ground = OverGround(o, pos);
            string text = ground < -2 ? "" : string.Format(c, " The sea floor is {0:0} m below you.", Math.Max(0, ground));
            if (!S.CrushDepth) return text;
            double a = AboveCrush(o, pos);
            if (a >= Safe / 2) return text + " You are inside rock: nothing is crushed here.";
            return text + (a > 0 ? string.Format(c, " You are {0:0} m above the crush zone ({1}).", a, Where())
                                 : string.Format(c, " You are in the crush zone: anything here breaks after {0:0} s. It ends {1:0} m above you.", S.CrushGraceSeconds, -a));
        }

        // Every grid in the crush zone, for the admins. Works with CrushDepth off too, to look before switching it on.
        public string ListText()
        {
            var sb = new StringBuilder();
            int n = 0;
            foreach (var x in _e.GridsNow)
            {
                var g = x as MyCubeGrid;
                if (g == null || g.MarkedForClose || g.Closed || g.Physics == null) continue;
                var at = g.PositionComp.WorldAABB.Center;
                var o = _e.OceanAt(at);
                double above;
                if (o == null || !InZone(o, g, out above)) continue;
                if (++n > 30) continue;
                sb.AppendFormat(CultureInfo.InvariantCulture, "\n{0}: {1} blocks, {2}, owner {3}, {4:0} m deep, {5:0} m above the sea floor", g.DisplayName, g.BlocksCount,
                    g.IsStatic ? "station" : "ship", Owner(g), -o.Calm(at, _e.Surface), OverGround(o, at));
            }
            return n + " grids are in the crush zone (" + Where() + ")." + sb;
        }
    }
}
