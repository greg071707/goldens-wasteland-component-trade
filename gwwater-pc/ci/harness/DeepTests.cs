// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using GoldensWasteland.Water;
using GwWater;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.GameSystems;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Interfaces;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace DsHarness
{
    // CI ONLY. Air under water (1.5) and crush depth (1.6: the last metres above the sea floor, everywhere), on the real
    // game server: real grids, rooms, characters and damage.
    public static class DeepTests
    {
        private static ServerWater _w;
        private static int _t = -1;
        private static WaterEngine.Ocean _o;
        private static Vector3D _dir, _side, _shore, _shallow;
        private static readonly Dictionary<string, MyCubeGrid> G = new Dictionary<string, MyCubeGrid>();
        private static readonly Dictionary<string, int> Blocks = new Dictionary<string, int>();
        private static readonly Dictionary<string, MyCharacter> C = new Dictionary<string, MyCharacter>();
        private static readonly Dictionary<string, float> Health = new Dictionary<string, float>();
        private static long _guarded;
        private static double _slowFrame;
        private static int _slowFrames;
        private static readonly System.Diagnostics.Stopwatch Frame = new System.Diagnostics.Stopwatch();

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWTEST deep: " + s); }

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
            if (_t > 330) { double f = Frame.Elapsed.TotalMilliseconds; if (f > 50) _slowFrames++; _slowFrame = Math.Max(_slowFrame, f); }
            Frame.Restart();
            try { Step(); }
            catch (Exception e) { Check(false, "deep test: " + e); End(); }
        }

        private static void End()
        {
            _t = -1;
            MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.PartDone");
        }

        private static float Air(Vector3D p) { return MyOxygenProviderSystem.GetOxygenInPoint(p); }
        private static Vector3D At(double fromCentre, double aside = 0) { return _o.Center + _dir * fromCentre + _side * aside; }

        // This high above the sea floor, this far aside of a place.
        private static Vector3D OnFloor(Vector3D dir, double high, double aside = 0)
        {
            var d = Vector3D.Normalize(dir + _side * (aside / _o.SeaRadius));
            return _o.Center + d * (_o.SeaRadius + _w.Engine.TerrainHeight(_o, d) + high);
        }

        // A real piece of sea with this much water over fairly level ground.
        private static Vector3D FindSea(double from, double to)
        {
            var rnd = new Random(23);
            for (int i = 0; i < 60000; i++)
            {
                var d = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                var floor = OnFloor(d, 0);
                double depth = -_o.Height(floor, _w.Engine.Surface);
                if (depth < from || depth > to || _o.DryZoneAt(floor) != null) continue;
                bool level = true;
                foreach (var side in new[] { _side, Vector3D.Cross(d, _side) })
                    foreach (var m in new[] { -15.0, 15.0 })
                    {
                        var e = Vector3D.Normalize(d + side * (m / _o.SeaRadius));
                        if (Math.Abs(_w.Engine.TerrainHeight(_o, e) - _w.Engine.TerrainHeight(_o, d)) > 3) level = false;
                    }
                if (level) return d;
            }
            Check(false, "no sea found that is " + from + " to " + to + " m deep");
            return _dir;
        }

        private static void Step()
        {
            if (_t == 1) Setup();
            else if (_t == 180) AirChecks();
            else if (_t == 240) { Characters(); NothingYet(); }
            else if (_t == 300) Move("sealed hull", At(Sea() - 60, 300));   // sealed at the surface, then dives
            else if (_t == 370) OnlyInside();
            else if (_t == 900) CharacterChecks();
            else if (_t == 60 * 11) Soon();
            else if (_t == 60 * 40) Note("after 40 s");
            else if (_t == 60 * 85) { CrushChecks(); End(); }
        }

        private static double Sea() { double h = _o.Height(_o.Center + _dir * _o.SeaRadius, _w.Engine.Surface); return _o.SeaRadius - h; }

        private static void Setup()
        {
            var ss = MySession.Static.Settings;
            var gm = ss.GetType().GetField("GameMode"); gm.SetValue(ss, Enum.Parse(gm.FieldType, "Survival"));
            ss.EnableOxygen = true; ss.EnableOxygenPressurization = true; ss.DestructibleBlocks = true;
            _w.Settings.CrushDepth = true; _w.Settings.CrushMinutes = 0.5; _w.Settings.CrushGraceSeconds = 5;
            _w.SettingsChanged(false);
            Check(DeepSea.OxygenState == "on", "the game's oxygen method is found and patched (" + DeepSea.OxygenState + ")");

            _o = _w.Engine.OceansNow.FirstOrDefault();
            if (_o == null) { Check(false, "no ocean"); End(); return; }
            // the deepest sea floor in the settings must fit the real planet
            var rnd = new Random(11);
            double low = 0; int bad = 0;
            for (int i = 0; i < 4000; i++)
            {
                var d = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                if (_o.DryZoneAt(_o.Center + d * _o.SeaRadius) != null) continue;
                double h = _w.Engine.TerrainHeight(_o, d);
                if (h < -_w.Settings.DeepestSeaFloorMeters - 3) bad++;
                if (h < low) { low = h; _dir = d; }
            }
            Check(bad == 0 && low < -_w.Settings.DeepestSeaFloorMeters + 25, string.Format("deepest sea floor found {0:0.0} m, setting {1:0} m, deeper spots {2}", low, _w.Settings.DeepestSeaFloorMeters, bad));
            _side = Vector3D.Normalize(Vector3D.Cross(_dir, Math.Abs(_dir.X) < 0.9 ? Vector3D.Right : Vector3D.Up));
            _shore = FindSea(60, 100);
            _shallow = FindSea(15, 30);

            Build("on the bottom", OnFloor(_dir, 20), 5, 1, 5, false);
            Build("wreck", OnFloor(_dir, 25, 200), 21, 5, 21, false);
            Build("half in", OnFloor(_dir, 50, -200), 3, 21, 3, false);
            Build("above the zone", OnFloor(_dir, 75, 100), 5, 1, 5, false);
            Build("guarded", OnFloor(_dir, 20, -100), 5, 1, 5, false);
            Build("one block", OnFloor(_dir, 1.5, 60), 1, 1, 1, false);
            BuildAt("on the bottom near the shore", OnFloor(_shore, 5), _shore, 5, 1, 5, false);
            BuildAt("in shallow water", OnFloor(_shallow, 3), _shallow, 5, 1, 5, false);
            _guarded = G["guarded"].EntityId;
            MyAPIGateway.Session.DamageSystem.RegisterBeforeDamageHandler(0, Guard);
            Build("dug in", OnFloor(_dir, -40), 5, 1, 5, false);
            var mine = _o.Zones.First(z => z.BuiltIn);
            BuildAt("in the mine", _o.Center + mine.Dir * (_o.SeaRadius - 1600), mine.Dir, 5, 1, 5, false);
            Build("boat", At(Sea() - 4, 500), 7, 7, 7, true, true);                    // -12.75 to +4.75 m, open hatch
            Build("open wreck", At(Sea() - 60, 600), 7, 7, 7, true, true);             // same, on the bottom of a shallow sea
            Build("sealed hull", At(Sea() + 30, 300), 7, 7, 7, true);
            Log("deepest found " + low.ToString("0.0") + ", near the shore " + Depth(_shore).ToString("0.0") + " m deep, shallow " + Depth(_shallow).ToString("0.0") + " m deep");
            Places();
        }

        private static double Depth(Vector3D dir) { return -_o.Height(OnFloor(dir, 0), _w.Engine.Surface); }

        // Where the crush zone is, without any grid: the function that the ships, the warnings and the panel all use.
        private static void Places()
        {
            var d = _w.Deep;
            double floor = d.AboveCrush(_o, OnFloor(_dir, 10)), over = d.AboveCrush(_o, OnFloor(_dir, 80)), mid = d.AboveCrush(_o, At(Sea() - 500));
            Check(Math.Abs(floor + 40) < 1 && Math.Abs(over - 30) < 1 && mid > 300, string.Format("10 m above the deepest floor is {0:0.0} m from the edge of the zone, 80 m is {1:0.0}, 500 m deep is {2:0.0}", floor, over, mid));
            double shore = d.AboveCrush(_o, OnFloor(_shore, 1)), shallow = d.AboveCrush(_o, OnFloor(_shallow, 1)), dug = d.AboveCrush(_o, OnFloor(_dir, -40));
            Check(shore < 0 && shallow > 0 && dug > 1e6, string.Format("the bottom near the shore is inside ({0:0.0}), shallow water is not ({1:0.0}), a base dug into the ground is not ({2:0})", shore, shallow, dug));
            string here = d.HereText(OnFloor(_dir, 10)), high = d.HereText(OnFloor(_dir, 80));
            Check(here.Contains("in the crush zone") && high.Contains("30 m above the crush zone"), "!water here at the bottom:" + here + " | and 80 m above it:" + high);
            _w.Engine.SetValue("CrushWhere", "depth"); _w.SettingsChanged(false);
            double a = d.AboveCrush(_o, At(Sea() - 90)), b = d.AboveCrush(_o, At(Sea() - 110));
            _w.Engine.SetValue("CrushWhere", "deepest"); _w.SettingsChanged(false);
            double c = d.AboveCrush(_o, OnFloor(_shore, 1)), e = d.AboveCrush(_o, OnFloor(_dir, 5));
            var no = _w.Engine.SetValue("CrushWhere", "nowhere");
            _w.Engine.SetValue("CrushWhere", "floor"); _w.SettingsChanged(false);
            Check(a > 0 && b < 0 && c > 0 && e < 0 && no != null && _w.Settings.CrushWhere == "floor",
                  string.Format("the other two ways: below 100 m {0:0.0} / {1:0.0}, only the deepest sea {2:0.0} / {3:0.0}", a, b, c, e));
            var p = new DeepSea.Pressed { Grid = G["wreck"], Above = -12.4 };
            string t1 = DeepSea.CrushText(p, true, 46.2), t2 = DeepSea.CrushText(p, false, 9.9), t3 = DeepSea.CrushText(p, true, -1);
            Check(t1 == "CRUSH DEPTH! Go up 13 m! The sea breaks your ship in 47 s" && t2 == "CRUSH DEPTH! The sea breaks DEEP wreck in 10 s" && t3 == "THE SEA IS CRUSHING YOUR SHIP! Go up 13 m!",
                  "what players read: " + t1 + " | " + t2 + " | " + t3);
        }

        private static void Guard(object target, ref MyDamageInformation info)
        {
            var b = target as VRage.Game.ModAPI.IMySlimBlock;
            if (b != null && b.CubeGrid != null && b.CubeGrid.EntityId == _guarded) info.Amount = 0;
        }

        private static void AirChecks()
        {
            var above = Air(At(Sea() + 5)); var head = Air(At(Sea() - 1)); var under = Air(At(Sea() - 3)); var deep = Air(At(Sea() - 500));
            Check(above > 0.3f && head > 0.3f, "air above the water " + above + " and with the head out " + head);
            Check(under == 0 && deep == 0, "no air 3 m and 500 m under water: " + under + ", " + deep);
            var mine = _o.Zones.First(z => z.BuiltIn);
            float pit = Air(_o.Center + mine.Dir * (_o.SeaRadius - 1000));
            Check(pit > 0.3f, "the open-pit mine has air 1,000 m below sea level: " + pit);
            var hole = Air(_o.Center + _dir * (_o.SeaRadius + _w.Engine.TerrainHeight(_o, _dir) - 20));
            Check(hole == 0, "a hole dug into the sea floor has no air: " + hole);
            // a tunnel under dry land, below sea level
            var rnd = new Random(5);
            for (int i = 0; i < 5000; i++)
            {
                var d = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                double h = _w.Engine.TerrainHeight(_o, d);
                if (h < 10 || h > 60) continue;
                float t = Air(_o.Center + d * (_o.SeaRadius - 200));
                Check(t > 0.3f, string.Format("a tunnel 200 m below sea level under dry land ({0:0} m high) has air: {1}", h, t));
                break;
            }
            float boat = Air(G["boat"].PositionComp.WorldAABB.Center), wreck = Air(G["open wreck"].PositionComp.WorldAABB.Center);
            Check(boat > 0.3f, "below the waterline inside a boat that sticks out, open hatch: " + boat);
            Check(wreck == 0, "inside an open wreck under water: " + wreck);
        }

        private static void Characters()
        {
            Person("open helmet under water", At(Sea() - 20, -300), false);
            Person("closed helmet under water", At(Sea() - 20, -330), true);
            Person("open helmet high in the air", At(Sea() + 2000, -360), false);
            Person("open helmet below deck on a boat", G["boat"].PositionComp.WorldAABB.Center, false);
            // both inside the outline of that boat: on its roof, and in the water next to its hull
            var hull = G["boat"].WorldMatrix;
            Person("open helmet on the deck of a boat", hull.Translation + hull.Up * 8.9 - hull.Right * 5, false);
            Person("open helmet under water beside a boat", hull.Translation + hull.Right * 10 - hull.Up * 2.5, false);
            Person("open helmet in the sealed hull", G["sealed hull"].PositionComp.WorldAABB.Center, false);
            var room = Room("sealed hull");
            Log("sealed hull at the surface: airtight " + (room != null && room.IsAirtight) + ", oxygen " + (room == null ? -1 : room.OxygenLevel(2.5f)));
        }

        private static MyOxygenRoom Room(string grid)
        {
            var gas = G[grid].GridSystems.GasSystem;
            var b = gas == null ? null : gas.GetSafeOxygenBlock(G[grid].PositionComp.WorldAABB.Center);
            return b == null ? null : b.Room;
        }

        private static void Person(string name, Vector3D pos, bool helmet)
        {
            var ob = new MyObjectBuilder_Character
            {
                CharacterModel = "Default_Astronaut", SubtypeName = "Default_Astronaut", EntityId = 0,
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled,
                PositionAndOrientation = new MyPositionAndOrientation(pos, _side, _dir), NeedsOxygenFromSuit = !helmet /* true = the helmet is open */, Health = 100,
                StoredGases = new List<MyObjectBuilder_Character.StoredGas>
                {
                    new MyObjectBuilder_Character.StoredGas { Id = Sandbox.Game.Entities.Character.Components.MyCharacterOxygenComponent.OxygenId, FillLevel = 1 }
                }
            };
            var c = MyEntities.CreateFromObjectBuilderAndAdd(ob, false) as MyCharacter;
            if (c == null) { Check(false, "could not make a character: " + name); return; }
            C[name] = c;
            Health[name] = ((IMyDestroyableObject)c).Integrity;
            Log("character " + name + ": health " + Health[name] + ", helmet " + ((VRage.Game.ModAPI.IMyCharacter)c).EnabledHelmet);
        }

        private static void Move(string grid, Vector3D to)
        {
            var g = G[grid];
            var by = to - g.PositionComp.GetPosition();
            g.PositionComp.SetPosition(to);
            MyCharacter c;
            if (C.TryGetValue("open helmet in the sealed hull", out c)) c.PositionComp.SetPosition(c.PositionComp.GetPosition() + by);
        }

        private static void CharacterChecks()
        {
            foreach (var kv in C)
            {
                var c = kv.Value;
                float now = c.IsDead || c.Closed ? 0 : ((IMyDestroyableObject)c).Integrity;
                bool dies = kv.Key.StartsWith("open helmet under water");
                Check(dies ? now < Health[kv.Key] - 5 : now >= Health[kv.Key] - 0.5f,
                      kv.Key + (dies ? " suffocates" : " is fine") + ": health " + Health[kv.Key] + " -> " + now + ", air there " + c.EnvironmentOxygenLevel);
            }
            var room = Room("sealed hull");
            Check(room != null && room.IsAirtight && room.OxygenLevel(2.5f) > 0.3f, "a hull sealed at the surface keeps its air 60 m down: " +
                  (room == null ? "no room" : "airtight " + room.IsAirtight + ", oxygen " + room.OxygenLevel(2.5f)));
            foreach (var c in C.Values) if (!c.Closed) c.Close();
        }

        private static int Left(string n) { var g = G[n]; return g.Closed || g.MarkedForClose ? 0 : g.BlocksCount; }

        private static void Note(string when)
        {
            Log(when + ": " + string.Join(", ", G.Keys.Select(n => n + " " + Left(n) + "/" + Blocks[n])) + " | " + _w.Deep.StatusText());
        }

        private static void NothingYet()
        {
            var lost = G.Keys.Where(n => Left(n) != Blocks[n]).ToList();
            Check(lost.Count == 0 && _w.Deep.GridsPressed >= 5, "nothing breaks during the warning: " + _w.Deep.GridsPressed + " grids in the zone, " + (lost.Count == 0 ? "all whole" : "broken: " + string.Join(", ", lost)));
        }

        // Just after the warning, before the tower breaks in two and its upper part sinks into the zone as well.
        private static void OnlyInside()
        {
            int inside = 0, hurt = 0, above = 0, wrong = 0;
            foreach (var b in G["half in"].GetBlocks())
            {
                double a = _w.Deep.AboveCrush(_o, b.WorldPosition);
                bool broken = b.Integrity - b.AccumulatedDamage < b.MaxIntegrity - 0.01f;
                if (a < 0) { inside++; if (broken) hurt++; }
                else { above++; if (broken) wrong++; }
            }
            Check(above > 60 && wrong == 0 && hurt > inside / 2, string.Format("a tower half in the zone is only pressed in its lower half: {0} of {1} blocks inside the zone, {2} of {3} above it", hurt, inside, wrong, above));
        }

        private static void Soon()
        {
            Note("after 11 s");
            Check(Left("wreck") < Blocks["wreck"] && Left("wreck") > Blocks["wreck"] / 5, "a wreck comes apart as soon as the warning is over: " + Left("wreck") + " of " + Blocks["wreck"] + " blocks left");
        }

        private static void CrushChecks()
        {
            Note("after 85 s");
            foreach (var n in new[] { "on the bottom", "on the bottom near the shore", "one block" })
                Check(Left(n) == 0, n + " is destroyed: " + Left(n) + " of " + Blocks[n] + " left");
            Check(Left("wreck") < Blocks["wreck"] / 20, "a big wreck of " + Blocks["wreck"] + " blocks is destroyed: " + Left("wreck") + " left");
            foreach (var n in new[] { "above the zone", "in shallow water", "guarded", "dug in", "in the mine", "boat", "open wreck" })
                Check(Left(n) == Blocks[n], n + " is untouched: " + Left(n) + " of " + Blocks[n]);
            double avg = _w.Deep.PressMs / Math.Max(1, _w.Deep.TicksPressed);
            Check(avg < 1.0 && _w.Deep.TicksOver5Ms <= 5, string.Format("the crush work is light: {0:0.000} ms per tick over {1} ticks, {2} over 5 ms, slowest {3:0.0} ms ({4}); longest gap between game ticks {5:0} ms, {6} over 50 ms",
                avg, _w.Deep.TicksPressed, _w.Deep.TicksOver5Ms, _w.Deep.MaxMs, _w.Deep.SlowestDid, _slowFrame, _slowFrames));
            Log(_w.Deep.ListText().Replace('\n', ' '));
            foreach (var e in MyEntities.GetEntities().ToList())
            {
                var g = e as MyCubeGrid;
                if (g != null && g.DisplayName != null && g.DisplayName.StartsWith("DEEP")) g.Close();
            }
        }

        private static void Build(string name, Vector3D pos, int sx, int sy, int sz, bool hollow, bool hatch = false) { BuildAt(name, pos, _dir, sx, sy, sz, hollow, hatch); }

        public static MyCubeGrid BuildAt(string name, Vector3D pos, Vector3D up, int sx, int sy, int sz, bool hollow, bool hatch = false)
        {
            var ob = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = MyCubeSize.Large, IsStatic = true, DisplayName = "DEEP " + name,
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled,
                PositionAndOrientation = new MyPositionAndOrientation(pos, Vector3D.CalculatePerpendicularVector(up), up)
            };
            int hx = sx / 2, hy = sy / 2, hz = sz / 2;
            for (int x = -hx; x <= hx; x++)
                for (int y = -hy; y <= hy; y++)
                    for (int z = -hz; z <= hz; z++)
                    {
                        bool shell = Math.Abs(x) == hx || Math.Abs(y) == hy || Math.Abs(z) == hz;
                        if (hollow && !shell || hatch && y == hy && x == 1 && z == 1) continue;
                        ob.CubeBlocks.Add(new MyObjectBuilder_CubeBlock { SubtypeName = (x + z) % 2 == 0 ? "LargeBlockArmorBlock" : "LargeHeavyBlockArmorBlock", Min = new SerializableVector3I(x, y, z) });
                    }
            // the game only works out rooms on grids with a block that uses gas
            if (hollow) ob.CubeBlocks.Add(new MyObjectBuilder_AirVent { SubtypeName = "", Min = new SerializableVector3I(-hx + 1, -hy + 1, -hz + 1), Enabled = false });
            var g = MyEntities.CreateFromObjectBuilderAndAdd(ob, false) as MyCubeGrid;
            if (g == null) { Check(false, "could not build " + name); return null; }
            G[name] = g; Blocks[name] = g.BlocksCount;
            return g;
        }
    }
}
