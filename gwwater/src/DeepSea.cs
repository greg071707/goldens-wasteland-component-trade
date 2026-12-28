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
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.ModAPI;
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
    // Crush depth: blocks in the lowest part of the sea (CrushZoneMeters above the deepest sea floor) lose strength
    // until they break. The work is spread out: a few blocks per tick over all grids, and only a few may break in one.
    public class DeepSea
    {
        public static DeepSea Current;                       // read by the oxygen patch
        public static readonly MyStringHash Pressure = MyStringHash.GetOrCompute("Pressure");
        public static string OxygenState = "not patched";

        private const double HeadHeight = 1.75;              // a point is a player's feet: his mouth is this much higher
        private const int PassTicks = 1200;                  // every block of a ship is pressed once in this time (20 s)
        private const int ForgetTicks = 3600;                // a ship that comes up for less than this gets no new grace time

        private readonly WaterEngine _e;
        private readonly Action<string> _info, _warn;
        private WaterSettings S { get { return _e.Settings; } }

        public class Pressed
        {
            public MyCubeGrid Grid;
            public WaterEngine.Ocean Ocean;
            public int Entered, LastInside, PassStart = -1, Next;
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
        private readonly Vector3D[] _corners = new Vector3D[8];
        private int _tick, _turn, _faults;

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
            // below deck on a ship that sticks out of the water: its hull keeps the sea out, open hatch or not
            var up = Vector3D.Normalize(p - o.Center);
            var grids = _e.GridsNow;
            for (int i = 0; i < grids.Length; i++)
            {
                var g = grids[i];
                if (g == null || g.MarkedForClose || g.Closed || g.WorldAABB.Contains(p) == ContainmentType.Disjoint) continue;
                if (WaterEngine.Encloses(g, p, up) && Highest(g, o) > 0.5) return false;
            }
            return true;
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

        // Distance from the planet's centre below which blocks are crushed. Measured up from the deepest sea floor.
        public double CrushRadius(WaterEngine.Ocean o)
        {
            return o.Planet.AverageRadius - S.DeepestSeaFloorMeters + S.CrushZoneMeters;
        }

        // Metres above the crush zone (negative = inside it).
        public double AboveCrush(WaterEngine.Ocean o, Vector3D p) { return (p - o.Center).Length() - CrushRadius(o); }

        private string DepthNote(WaterEngine.Ocean o, Vector3D p)
        {
            if (!S.CrushDepth) return "";
            double a = AboveCrush(o, p);
            if (a > 300) return "";
            return a > 0 ? string.Format(CultureInfo.InvariantCulture, ", CRUSH DEPTH {0:0} m below", a) : ", CRUSH DEPTH: GO UP";
        }

        // Game thread, every tick, after the water itself.
        public void Update()
        {
            _tick++;
            if (!S.Enabled || _e.Suspended) { if (_pressed.Count > 0) Reset(); return; }
            if (_faults >= 5) return;
            _watch.Restart();
            try
            {
                if (_tick % 60 == 40) { FindDeepGrids(); Warnings(); }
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

        private void FindDeepGrids()
        {
            if (S.CrushDepth)
            {
                var grids = _e.GridsNow;
                for (int i = 0; i < grids.Length; i++)
                {
                    var g = grids[i] as MyCubeGrid;
                    if (g == null || g.MarkedForClose || g.Closed || g.IsPreview || g.Physics == null) continue;
                    var o = _e.OceanAt(g.PositionComp.WorldAABB.Center);
                    if (o == null || !Deep(g, o)) continue;
                    Pressed p;
                    if (!_pressed.TryGetValue(g.EntityId, out p))
                    {
                        p = new Pressed { Grid = g, Ocean = o, Entered = PieceOfPressed(g) ? _tick - (int)(S.CrushGraceSeconds * 60) : _tick };
                        _pressed[g.EntityId] = p;
                        _order.Add(p);
                        if (g.BlocksCount > 5)
                            _info(string.Format(CultureInfo.InvariantCulture, "GwWater: {0} ({1} blocks) is in the crush zone.", g.DisplayName, g.BlocksCount));
                    }
                    p.LastInside = _tick;
                }
            }
            _remove.Clear();
            foreach (var kv in _pressed)
                if (!S.CrushDepth || kv.Value.Grid.Closed || kv.Value.Grid.MarkedForClose || _tick - kv.Value.LastInside > ForgetTicks) _remove.Add(kv.Key);
            foreach (var id in _remove) { _order.Remove(_pressed[id]); _pressed.Remove(id); }
        }

        private bool Deep(MyCubeGrid g, WaterEngine.Ocean o)
        {
            var vol = g.PositionComp.WorldVolume;
            double limit = CrushRadius(o);
            if ((vol.Center - o.Center).Length() - vol.Radius > limit) return false;
            if (o.DryZoneAt(vol.Center) != null) return false;
            Corners(g, _corners);
            for (int i = 0; i < 8; i++) if ((_corners[i] - o.Center).Length() < limit) return true;
            return false;
        }

        // A piece that broke off a ship that is being crushed gets no new grace time.
        private bool PieceOfPressed(MyCubeGrid g)
        {
            var c = g.PositionComp.WorldAABB.Center;
            for (int i = 0; i < _order.Count; i++)
                if (_order[i].Harmed && _order[i].Grid.PositionComp.WorldVolume.Contains(c) != ContainmentType.Disjoint) return true;
            return false;
        }

        private bool Due(Pressed p) { return _tick - p.LastInside <= 90 && _tick - p.Entered >= S.CrushGraceSeconds * 60; }

        private void Press()
        {
            int blocks = S.CrushBlocksPerTick, looks = blocks * 8, breaks = S.CrushBreaksPerTick;
            for (int n = 0; n < _order.Count && blocks > 0 && looks > 0 && breaks > 0 && _watch.Elapsed.TotalMilliseconds < TickBudgetMs; n++)
            {
                var p = _order[_turn++ % _order.Count];
                if (p.Grid.Closed || p.Grid.MarkedForClose || !Due(p)) continue;
                if (p.Next >= p.Blocks.Count)
                {
                    if (p.PassStart >= 0 && _tick - p.PassStart < PassTicks) continue;
                    // a slow pass (many ships at once) takes more per block, so the time a block lasts stays the same
                    p.Share = (p.PassStart < 0 ? PassTicks : Math.Min(_tick - p.PassStart, PassTicks * 5)) / (S.CrushMinutes * 3600);
                    p.PassStart = _tick;
                    p.Next = 0;
                    p.Blocks.Clear();
                    foreach (var b in p.Grid.GetBlocks()) p.Blocks.Add(b);
                }
                // an equal turn for every ship, so one big wreck can't hold up the rest
                int turn = Math.Max(1, blocks / Math.Min(_order.Count, 4));
                double limit = CrushRadius(p.Ocean);
                _batch.Clear();
                while (p.Next < p.Blocks.Count && turn > 0 && looks-- > 0 && breaks > 0 && _watch.Elapsed.TotalMilliseconds < TickBudgetMs)
                {
                    var b = p.Blocks[p.Next++];
                    if (b == null || b.CubeGrid != p.Grid || b.IsDestroyed) continue;
                    var pos = b.WorldPosition;
                    if ((pos - p.Ocean.Center).Length() >= limit) continue;
                    turn--; blocks--;
                    if (S.DryUnderground && _e.IsUnderground(p.Ocean, pos)) continue;      // rock holds the pressure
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
            // some blocks give in sooner than others (0.7 to 1.3 of the time), so a ship comes apart bit by bit
            int hash = (b.Position.X * 73856093) ^ (b.Position.Y * 19349663) ^ (b.Position.Z * 83492791);
            double luck = 0.7 + 0.6 * ((hash & 0x3FF) / 1023.0);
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
                if (o == null || o.Height(pos, _e.Surface) > 0) continue;
                if (S.NoOxygenUnderwater && !pl.Character.EnabledHelmet && pl.Character.OxygenLevel < 0.01f && NoAirAt(o.Planet, pos))
                    Tell(pl, "air", 900, "No air under water: close your helmet or get to a sealed room.");
                if (S.CrushDepth) CrushWarning(pl, pos, o);
            }
            _players.Clear();
            if (!S.CrushDepth) return;
            // the owner, when he is somewhere else
            for (int i = 0; i < _order.Count; i++)
            {
                var p = _order[i];
                if (!p.Harmed || !Due(p) || p.Grid.BlocksCount <= 5 || p.Grid.BigOwners.Count == 0) continue;
                long owner = p.Grid.BigOwners[0];
                if (Told("own" + p.Grid.EntityId, 18000)) continue;
                MyVisualScriptLogicProvider.SendChatMessage(p.Grid.DisplayName + " is being crushed at the bottom of the sea. Bring it up or it will be destroyed.", "Sea", owner, "Red");
            }
        }

        private void CrushWarning(IMyPlayer pl, Vector3D pos, WaterEngine.Ocean o)
        {
            var ent = pl.Controller == null || pl.Controller.ControlledEntity == null ? null : pl.Controller.ControlledEntity.Entity;
            var seat = ent as IMyCubeBlock;
            MyCubeGrid g = seat == null ? null : seat.CubeGrid as MyCubeGrid;
            Pressed p = null;
            if (g != null) _pressed.TryGetValue(g.EntityId, out p);
            else
                for (int i = 0; i < _order.Count && p == null; i++)
                    if (!_order[i].Grid.Closed && _order[i].Grid.PositionComp.WorldAABB.Contains(pos) != ContainmentType.Disjoint) p = _order[i];
            if (p != null && _tick - p.LastInside <= 90)
            {
                double left = S.CrushGraceSeconds - (_tick - p.Entered) / 60.0;
                Corners(p.Grid, _corners);
                double low = double.MaxValue;
                for (int i = 0; i < 8; i++) low = Math.Min(low, AboveCrush(o, _corners[i]));
                if (left > 0)
                    Tell(pl, "crush", 600, string.Format(CultureInfo.InvariantCulture, "CRUSH DEPTH: go up {0:0} m. The hull holds for {1:0} more seconds.", Math.Max(1, -low), left));
                else if (p.Harmed)
                    Tell(pl, "crush", 600, string.Format(CultureInfo.InvariantCulture, "THE SEA IS CRUSHING THE HULL: go up {0:0} m.", Math.Max(1, -low)));
                return;
            }
            if (o.DryZoneAt(pos) != null) return;
            double above = AboveCrush(o, pos);
            if (g != null)
            {
                Corners(g, _corners);
                for (int i = 0; i < 8; i++) above = Math.Min(above, AboveCrush(o, _corners[i]));
                if (above > 0 && above < S.CrushWarnMeters)
                    Tell(pl, "near", 900, string.Format(CultureInfo.InvariantCulture, "Crush depth is {0:0} m below you. Don't go deeper.", above));
            }
            else if (above < 0 && !_e.IsUnderground(o, pos))
                Tell(pl, "build", 18000, "You are at crush depth: anything built here is slowly destroyed.");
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

        public string StatusText()
        {
            return "No air under water: " + (S.NoOxygenUnderwater ? OxygenState : "off") + ". Crush depth: " +
                (S.CrushDepth ? string.Format(CultureInfo.InvariantCulture, "lowest {0:0} m of the sea ({1:0} m down and deeper), blocks last about {2:0.#} min after {3:0} s; {4} grids in it now, {5} blocks broken, {6:0.000} ms per tick while crushing, slowest {7:0.0} ms",
                    S.CrushZoneMeters, S.DeepestSeaFloorMeters - S.CrushZoneMeters, S.CrushMinutes, S.CrushGraceSeconds, _pressed.Count, BlocksBroken, TicksPressed == 0 ? 0 : PressMs / TicksPressed, MaxMs) : "off") +
                (_faults >= 5 ? " (STOPPED after errors, see the log)" : "") + ".";
        }

        public string HereText(Vector3D pos)
        {
            var o = _e.OceanAt(pos);
            if (o == null || !S.CrushDepth || o.Height(pos, _e.Surface) > 0) return "";
            double a = AboveCrush(o, pos);
            return a > 0 ? string.Format(CultureInfo.InvariantCulture, " Crush depth starts {0:0} m below you.", a)
                         : string.Format(CultureInfo.InvariantCulture, " You are {0:0} m inside the crush zone.", -a);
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
                var o = _e.OceanAt(g.PositionComp.WorldAABB.Center);
                if (o == null || !Deep(g, o)) continue;
                if (++n > 30) continue;
                var id = g.BigOwners.Count == 0 ? null : MySession.Static.Players.TryGetIdentity(g.BigOwners[0]);
                sb.AppendFormat(CultureInfo.InvariantCulture, "\n{0}: {1} blocks, {2}, owner {3}", g.DisplayName, g.BlocksCount,
                    g.IsStatic ? "station" : "ship", id == null ? "nobody" : id.DisplayName);
            }
            return n + " grids are in the crush zone (" + (S.DeepestSeaFloorMeters - S.CrushZoneMeters).ToString("0", CultureInfo.InvariantCulture) + " m down and deeper)." + sb;
        }
    }
}
