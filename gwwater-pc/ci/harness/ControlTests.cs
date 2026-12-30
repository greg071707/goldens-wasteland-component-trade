// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using GoldensWasteland.Water;
using GwWater;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;
using IngameBall = SpaceEngineers.Game.ModAPI.Ingame.IMySpaceBall;
using TimerBlock = SpaceEngineers.Game.ModAPI.IMyTimerBlock;

namespace DsHarness
{
    // CI ONLY. 1.8 on the real game server: timer blocks that set the ballast tanks, and the center of buoyancy markers.
    public static class ControlTests
    {
        private static long Owner, Stranger;
        private static ServerWater _w;
        private static int _t = -1;
        private static Vector3D _dir, _x, _z;
        private static MyCubeGrid _sub, _other, _heavy;
        private static double _before;
        private static WaterEngine.Ocean _o { get { return _w.Engine.OceansNow.First(); } }

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWTEST controls: " + s); }

        private static void Check(bool ok, string what)
        {
            MyLog.Default.WriteLineAndConsole("GWTEST " + (ok ? "PASS " : "FAIL ") + what);
            if (!ok) MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.CiFail");
        }

        public static void Start(ServerWater w) { _w = w; _t = 0; }

        public static void Tick()
        {
            if (_t < 0) return;
            _t++;
            try { Step(); }
            catch (Exception e) { Check(false, "controls test at " + _t / 60 + " s: " + e); End(); }
        }

        private static void End()
        {
            _t = -1;
            foreach (var g in new[] { _sub, _other, _heavy }) if (g != null && !g.Closed) g.Close();
            MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.PartDone");
        }

        private static void Step()
        {
            if (_t == 1) { Owner = Person("GwWater owner"); Stranger = Person("GwWater stranger"); Names(); Build(); }
            else if (_t == 60 * 12) { Check(High(_sub) > -4, string.Format("submarine floats first, middle at {0:0.0} m", High(_sub))); _before = High(_sub); Timer("Down").Trigger(); }
            else if (_t == 60 * 12 + 30) Sliders("timer 'Down [Dive]', pressed", 200);
            else if (_t == 60 * 30) { Check(High(_sub) < _before - 5, string.Format("it dives: {0:0.0} m", High(_sub))); Markers("under water"); Hold().StartCountdown(); }
            else if (_t == 60 * 30 + 30) Sliders("countdown of the hold timer still runs", 200);
            else if (_t == 60 * 34) Sliders("timer 'Hold [ballast: 150 kg]', after its countdown", 150);
            else if (_t == 60 * 35) Timer("More").Trigger();
            else if (_t == 60 * 35 + 30) { Sliders("timer 'More [Ballast +20]'", 170); Timer("Plain").Trigger(); }
            else if (_t == 60 * 36) { Sliders("a timer with an ordinary name changes nothing", 170); Timer("Up").Trigger(); }
            else if (_t == 60 * 36 + 30) Sliders("timer 'Up [Blow]'", 0);
            else if (_t == 60 * 60) { Check(High(_sub) > -4, string.Format("it comes up again: {0:0.0} m", High(_sub))); Markers("at the surface"); Gps(); End(); }
        }

        // -------------------------------------------------------------------------------- timers

        private static void Names()
        {
            var want = new Dictionary<string, string>
            {
                { "Timer [Ballast 150]", "150" }, { "[ballast 0]", "0" }, { "[Ballast 999]", "200" }, { "[BALLAST: 62.5 kg]", "62.5" }, { "[Ballast +10]", "+10" }, { "a [Ballast -15] b", "-15" },
                { "[Blow]", "0" }, { "[float]", "100" }, { "[Ballast hold]", "150" }, { "x [Lights] [Dive]", "200" },
                { "Timer Block", "none" }, { "[Ballast]", "none" }, { "[Ballast x]", "none" }, { "[Ballast NaN]", "none" }, { "[150]", "none" }, { "[Ballast 150", "none" }, { "", "none" }, { "[Dive bomber]", "none" }
            };
            var bad = new List<string>();
            foreach (var k in want)
            {
                double v; bool change;
                string got = !WaterEngine.TimerOrder(k.Key, out v, out change) ? "none" : (change && v > 0 ? "+" : "") + v.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (got != k.Value) bad.Add(k.Key + " gave " + got);
            }
            Check(bad.Count == 0, "timer names: " + want.Count + " read, wrong: " + string.Join("; ", bad));
        }

        private static TimerBlock Timer(string start)
        {
            return _sub.GetFatBlocks().OfType<TimerBlock>().First(t => t.CustomName.StartsWith(start));
        }

        private static TimerBlock Hold() { var t = Timer("Hold"); t.TriggerDelay = 2; return t; }

        private static List<float> Read(MyCubeGrid g, long owner)
        {
            return g.GetFatBlocks().Where(b => b is IngameBall && b.OwnerId == owner).Select(b => ((IngameBall)b).VirtualMass).ToList();
        }

        private static void Sliders(string what, float want)
        {
            var own = Read(_sub, Owner);
            var theirs = Read(_sub, Stranger).Concat(Read(_other, Owner)).ToList();
            Check(own.Count == 6 && own.All(v => Math.Abs(v - want) < 0.05f) && theirs.Count == 2 && theirs.All(v => Math.Abs(v - 100) < 0.05f),
                  what + ": tanks at " + string.Join(", ", own) + " (" + want + " wanted), a stranger's tank and the next ship at " + string.Join(", ", theirs) + " (100 wanted)");
        }

        // -------------------------------------------------------------------------------- markers

        private static void Markers(string where)
        {
            // the water sees the hull by the weight of its blocks (1.6), so even a deck of heavy armour leaves a ship in balance
            foreach (var g in new[] { _sub, _heavy })
            {
                Vector3D weight, lift, up; bool afloat; double balance;
                bool ok = _w.Engine.Centers(g, out weight, out lift, out up, out afloat, out balance);
                Vector3D d = lift - weight;
                double high = Vector3D.Dot(d, up), aside = (d - up * high).Length();
                Check(ok && (afloat || g == _sub && where == "under water") && Vector3D.Distance(weight, g.Physics.CenterOfMassWorld) < 0.01 && Math.Abs(high) < 5 && aside < 3 && balance > 0.05,
                      string.Format("centers of {0} {1}: buoyancy {2:0.00} m above the weight, {3:0.00} m aside, balance {4:0.00} m, pushed up now: {5}", g.DisplayName, where, high, aside, balance, afloat));
                Log(BuoyancyMarks.Text(g, weight, lift, up, afloat, balance));
            }
            Check(Above(_heavy) < Above(_sub), string.Format("a heavy deck brings the two centers closer: {0:0.00} m, without it {1:0.00} m", Above(_heavy), Above(_sub)));
        }

        private static double Above(MyCubeGrid g)
        {
            Vector3D weight, lift, up; bool afloat; double balance;
            _w.Engine.Centers(g, out weight, out lift, out up, out afloat, out balance);
            return balance;
        }

        // Nobody can join the test server, so the markers are made for a made-up player and read back from the server's list.
        private static void Gps()
        {
            long me = Person("GwWater test");
            Log(_w.Marks.Show(me, _sub));
            var a = Mine(me);
            Check(a.Count == 2 && a.All(g => g.ShowOnHud) && a.Any(g => Vector3D.Distance(g.Coords, _sub.Physics.CenterOfMassWorld) < 0.1), "two markers: " + string.Join(", ", a.Select(g => g.Name)));
            _sub.PositionComp.SetPosition(_sub.PositionComp.GetPosition() + _x * 40);
            bool ok = _w.Marks.Follow(me);
            var b = Mine(me);
            Vector3D weight, lift, up; bool afloat; double balance;
            _w.Engine.Centers(_sub, out weight, out lift, out up, out afloat, out balance);
            Check(ok && b.Count == 2 && b.All(g => g.ShowOnHud) && Vector3D.Distance(b.First(g => g.Name == BuoyancyMarks.LiftName).Coords, lift) < 2 && Vector3D.Distance(b.First(g => g.Name == BuoyancyMarks.WeightName).Coords, weight) < 2,
                  "the markers go along when the ship moves 40 m: " + b.Count + " markers");
            _w.Marks.Remove(me);
            Check(Mine(me).Count == 0 && _w.Marks.Count == 0, "markers off: " + Mine(me).Count + " left");
            _w.Marks.Show(me, _sub);
            int old = _w.Marks.RemoveOld();
            Check(old == 2 && Mine(me).Count == 0, "markers left over in a saved world are taken away: " + old);
            _w.Marks.Clear();
            Check(BuoyancyMarks.Friendly(_sub, Owner) && !BuoyancyMarks.Friendly(_sub, me), "only the owner's side gets markers on a ship standing next to it");
        }

        private static long Person(string name) { return MySession.Static.Players.CreateNewIdentity(name).IdentityId; }

        private static List<IMyGps> Mine(long id) { return new List<IMyGps>(MyAPIGateway.Session.GPS.GetGpsList(id)); }

        // -------------------------------------------------------------------------------- the ships

        private static double High(MyCubeGrid g) { return _o.Calm(g.Physics.CenterOfMassWorld, _w.Engine.Surface); }

        private static void Build()
        {
            var rnd = new Random(21);
            for (int i = 0; ; i++)
            {
                if (i > 80000) throw new Exception("no open sea on this planet");
                _dir = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                if (_o.Zones.All(p => Math.Acos(MathHelper.Clamp(Vector3D.Dot(p.Dir, _dir), -1, 1)) * _o.SeaRadius > p.RadiusMeters + 3000) && _w.Engine.TerrainHeight(_o, _dir) < -400) break;
            }
            _x = Vector3D.Normalize(Vector3D.Cross(Math.Abs(_dir.X) < 0.9 ? Vector3D.Right : Vector3D.Up, _dir));
            _z = Vector3D.Cross(_dir, _x);
            _sub = Ship("sub", 0, false, true);
            _other = Ship("next ship", 60, false, false);
            _heavy = Ship("heavy deck", 120, true, false);
        }

        private static MyCubeGrid Ship(string name, double at, bool deck, bool timers)
        {
            var up = Vector3D.Normalize(_dir + _x * at / _o.SeaRadius);
            var ob = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = MyCubeSize.Large, DisplayName = name, PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled,
                PositionAndOrientation = new MyPositionAndOrientation(_o.Center + up * (_o.SeaRadius + 1), -Vector3D.Normalize(_z - up * Vector3D.Dot(_z, up)), up)
            };
            for (int x = 0; x < 5; x++)
                for (int y = 0; y < 3; y++)
                    for (int z = 0; z < 11; z++)
                    {
                        bool tank = timers || deck ? x == 2 && y == 1 && z >= 2 && z <= 8 : x == 2 && y == 1 && z == 5;
                        MyObjectBuilder_CubeBlock b;
                        if (tank)
                        {
                            b = PropTests.Tank("GW_BallastTankLarge", x, y, z);
                            b.Owner = timers && z == 8 ? Stranger : Owner;
                        }
                        else if (x == 1 && y == 1 && z == 5) b = Own(PropTests.Battery("LargeBlockBatteryBlock", 3f, x, y, z));
                        else b = new MyObjectBuilder_CubeBlock { SubtypeName = deck && y == 2 ? "LargeHeavyBlockArmorBlock" : "LargeBlockArmorBlock", Min = new SerializableVector3I(x, y, z) };
                        ob.CubeBlocks.Add(b);
                    }
            if (timers)
            {
                var names = new[] { "Down [Dive]", "Hold [ballast: 150 kg]", "More [Ballast +20]", "Plain timer", "Up [Blow]" };
                for (int i = 0; i < names.Length; i++)
                    ob.CubeBlocks.Add(Own(new MyObjectBuilder_TimerBlock { SubtypeName = "TimerBlockLarge", CustomName = names[i], Enabled = true, Delay = 2000, Min = new SerializableVector3I(2, 3, 1 + 2 * i) }));
            }
            var g = (MyCubeGrid)MyEntities.CreateFromObjectBuilderAndAdd(ob, false);
            Log(name + ": " + g.BlocksCount + " blocks, " + g.Physics.Mass / 1000 + " t");
            return g;
        }

        private static MyObjectBuilder_CubeBlock Own(MyObjectBuilder_CubeBlock b) { b.Owner = Owner; return b; }
    }
}
