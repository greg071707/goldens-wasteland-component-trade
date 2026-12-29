// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using GoldensWasteland.Water;
using GwWater;
using Sandbox.Game.Entities;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Library.Collections;
using VRage.Serialization;
using VRage.Utils;
using VRageMath;

namespace DsHarness
{
    // CI ONLY. Haze under water (1.7). The lists that the plugin sends to the players are read back by the game's own weather
    // code, the way a player's game reads them, for cameras at many places and depths of the real planet.
    public static class HazeTests
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly FieldInfo List = typeof(MySectorWeatherComponent).GetField("m_weatherPlanetData", Any);
        private static readonly FieldInfo Near = typeof(MySectorWeatherComponent).GetField("m_closestPlanet", Any);
        private static readonly FieldInfo High = typeof(MySectorWeatherComponent).GetField("m_surfaceAltitude", Any);
        private static readonly FieldInfo Dirty = typeof(MySectorWeatherComponent).GetField("m_weatherDirty", Any);
        private static readonly FieldInfo Clock = typeof(Haze).GetField("_tick", Any);

        private static ServerWater _w;
        private static Haze _h;
        private static WaterEngine.Ocean _o { get { return _w.Engine.OceansNow.FirstOrDefault(); } }      // a new one now and then
        private static MySectorWeatherComponent _weather;
        private static Action<ulong, MyObjectBuilder_WeatherPlanetData[]> _real;
        private static readonly List<KeyValuePair<ulong, MyObjectBuilder_WeatherPlanetData[]>> Got = new List<KeyValuePair<ulong, MyObjectBuilder_WeatherPlanetData[]>>();
        private static MyCubeGrid _sealed, _boat, _open;
        private static Vector3D _sea;
        private static int _t = -1;
        private static ulong _who = 76561190000000001;

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWTEST haze: " + s); }

        private static void Check(bool ok, string what)
        {
            MyLog.Default.WriteLineAndConsole("GWTEST " + (ok ? "PASS " : "FAIL ") + what);
            if (!ok) MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.CiFail");
        }

        public static void Start(ServerWater w) { _w = w; _h = w.Haze; _t = 0; }

        public static void Tick()
        {
            if (_t < 0) return;
            _t++;
            try
            {
                if (_t == 1) Setup();
                else if (_t == 2) Skin();
                else if (_t == 3) Depths();
                else if (_t == 4) Behind();
                else if (_t == 5) Dry();
                else if (_t == 6) Storms();
                else if (_t == 7) Players();
                else if (_t == 8) Speed();
                else if (_t == 9) Lights();
                else if (_t == 11) Moving();
                else if (_t == 12) Wire();
                else if (_t == 10) { _w.SetWaves("normal"); _w.Waves.Pretend.Add(new Waves.Viewer { At = _o.Center + _sea * (_o.SeaRadius + 2) }); }
                else if (_t == 60 * 22) OnWaves();
                else if (_t == 60 * 22 + 2) { _w.SetWaves("off"); _w.Waves.Pretend.Clear(); }
                else if (_t == 60 * 40) Rooms();
                else if (_t == 60 * 40 + 1) Switches();
                else if (_t == 60 * 40 + 2) End();
            }
            catch (Exception e) { Check(false, "haze test at " + _t + ": " + e); End(); }
        }

        private static void End()
        {
            _t = -1;
            _w.Waves.Pretend.Clear();
            if (_real != null) _h.Send = _real;
            foreach (var g in new[] { _sealed, _boat, _open }) if (g != null && !g.Closed) g.Close();
            MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.PartDone");
        }

        // ---------------------------------------------------------------- a player's game

        private struct Seen { public string Name; public double Strength; public bool Water { get { return Name != null && Name.StartsWith(Haze.Prefix); } } }

        // What a player's game shows with this list when its camera is here.
        private static Seen Game(MyObjectBuilder_WeatherPlanetData[] list, Vector3D cam)
        {
            object a = List.GetValue(_weather), b = Near.GetValue(_weather), c = High.GetValue(_weather);
            try
            {
                List.SetValue(_weather, list.ToList());
                Near.SetValue(_weather, _o.Planet);
                High.SetValue(_weather, (float)((cam - _o.Center).Length() - (_o.Planet.GetClosestSurfacePointGlobal(cam) - _o.Center).Length()));
                MyObjectBuilder_WeatherEffect e;
                if (!_weather.GetWeather(cam, out e)) return new Seen();
                return new Seen { Name = e.Weather, Strength = _weather.GetWeatherIntensity(cam) };
            }
            finally { List.SetValue(_weather, a); Near.SetValue(_weather, b); High.SetValue(_weather, c); }
        }

        // The list a player at this place gets; null when he gets none.
        private static MyObjectBuilder_WeatherPlanetData[] For(Vector3D head, double back = 0, double ship = 0, Haze.Viewer v = null, Vector3D off = new Vector3D())
        {
            Got.Clear();
            v = v ?? new Haze.Viewer { Who = _who };
            _h.Look(v, new Haze.Eye { Head = head, Back = back, Ship = ship, Off = off });
            return v.On && Got.Count > 0 ? Got[Got.Count - 1].Value : null;
        }

        private static Vector3D Any1(Random r) { return Vector3D.Normalize(new Vector3D(r.NextDouble() * 2 - 1, r.NextDouble() * 2 - 1, r.NextDouble() * 2 - 1)); }

        // How far the drawn water is from the middle, by trying every triangle of the model.
        private static Vector3D[] _v; private static int[] _tri; private static double _size;
        private static double Drawn(Vector3D dir)
        {
            for (int t = 0; t + 2 < _tri.Length; t += 3)
            {
                Vector3D a = _v[_tri[t]];
                if (Vector3D.Dot(a, dir) < 0.9998) continue;
                Vector3D ab = _v[_tri[t + 1]] - a, ac = _v[_tri[t + 2]] - a;
                var p = Vector3D.Cross(dir, ac);
                double det = Vector3D.Dot(ab, p);
                if (Math.Abs(det) < 1e-16) continue;
                double u = Vector3D.Dot(-a, p) / det;
                var q = Vector3D.Cross(-a, ab);
                double w = Vector3D.Dot(dir, q) / det;
                if (u < -1e-9 || w < -1e-9 || u + w > 1 + 1e-9) continue;
                double r = Vector3D.Dot(ac, q) / det;
                if (r > 0) return r * _size;
            }
            return double.NaN;
        }

        private static List<Vector3D> Seas(int n, double from, double to, int seed)
        {
            var r = new Random(seed);
            var all = new List<Vector3D>();
            for (int i = 0; i < 200000 && all.Count < n; i++)
            {
                var d = Any1(r);
                double deep = -_o.Height(_o.Center + d * (_o.SeaRadius + _w.Engine.TerrainHeight(_o, d)), _w.Engine.Surface);
                if (deep > from && deep < to && _o.DryZoneAt(_o.Center + d * _o.SeaRadius) == null) all.Add(d);
            }
            return all;
        }

        private static double Deep(Vector3D dir) { return Drawn(dir) - (_o.SeaRadius + _w.Engine.TerrainHeight(_o, dir)); }

        // ---------------------------------------------------------------- the checks

        private static void Setup()
        {
            _weather = MySession.Static.GetComponent<MySectorWeatherComponent>();
            Check(_h.Why == null && Haze.PatchState == "on" && _o != null && _weather != null, "haze is ready: " + (_h.Why ?? "yes") + ", patches " + Haze.PatchState);
            if (_h.Why != null || _o == null || _weather == null) { End(); return; }
            _real = _h.Send;
            _h.Send = (to, list) => Got.Add(new KeyValuePair<ulong, MyObjectBuilder_WeatherPlanetData[]>(to, list));
            var k = _h.Kinds;
            Check(k.Count == 10 && k.All(x => x.Steps.Count == 78 && x.Steps[0].Light == 0 && x.Steps.Last().Light > 5) && k.Count(x => x.Room) == 3,
                  "the planet's haze: " + string.Join(", ", k.Select(x => (x.Room ? "room " : "water ") + x.Clear + " with " + x.Steps.Count + " steps to " + x.Steps.Last().Light)));
            // the model file, read a second time by hand
            var gen = _o.Planet.Generator;
            var layer = gen.CloudLayers.First(x => x.Model != null && x.Model.Contains("GW_SeaSphere"));
            double middle = (_o.Planet.AverageRadius + _o.Planet.MaximumRadius) / 2.0;
            _size = middle + (_o.Planet.MaximumRadius - middle) * layer.RelativeAltitude;
            SeaSurface.ReadMwm(ServerWater.ReadFile(layer.Model), out _v, out _tri);
            Log(_w.Engine.SurfaceInfo + ", drawn " + _size + " m, " + _tri.Length / 3 + " triangles, sea radius " + _o.SeaRadius);

            var dirs = Seas(1, 300, 2000, 77);
            _sea = dirs[0];
            var side = Vector3D.CalculatePerpendicularVector(_sea);
            double r = Drawn(_sea);
            _sealed = DeepTests.BuildAt("haze sealed", _o.Center + _sea * (r - 40), _sea, 7, 7, 7, true);
            _boat = DeepTests.BuildAt("haze boat", _o.Center + _sea * (r - 4) + side * 200, _sea, 7, 7, 7, true, true);
            _open = DeepTests.BuildAt("haze wreck", _o.Center + _sea * (r - 40) + side * 400, _sea, 7, 7, 7, true, true);
        }

        private static void Skin()
        {
            var r = new Random(4);
            var skin = new SeaSkin(ServerWater.ReadFile(_o.Planet.Generator.CloudLayers.First(x => x.Model != null && x.Model.Contains("GW_SeaSphere")).Model));
            double worst = 0; int n = 0, wrong = 0;
            for (int i = 0; i < 400; i++)
            {
                var d = Any1(r);
                double a = Drawn(d), b = skin.At(d) * _size;
                if (double.IsNaN(a) != double.IsNaN(b)) wrong++;
                else if (!double.IsNaN(a)) { n++; worst = Math.Max(worst, Math.Abs(a - b)); }
            }
            Check(wrong == 0 && worst < 0.002 && n > 100, string.Format("the plugin knows the drawn water to {0:0.0000} m at {1} places, {2} wrong", worst, n, wrong));
            int none = 0, open = 0; double most = 0;
            foreach (var d in Seas(4000, 15, 3000, 5))
            {
                double a = skin.At(d) * _size;
                open++;
                if (double.IsNaN(a)) none++; else most = Math.Max(most, Math.Abs(a - _o.SeaRadius));
            }
            Check(none == 0 && most < 1.6, string.Format("water is drawn over all of {0} places deeper than 15 m ({1} without), at most {2:0.00} m from the plain ball", open, none, most));
        }

        private static readonly double[] At = { 0.06, 0.2, 0.5, 1, 2, 4, 8, 15, 30, 60, 100, 150, 220, 350, 600, 900 };

        private static void Depths()
        {
            NoStorms();
            int under = 0, over = 0, bad = 0, foggy = 0, far = 0; double least = 9, most = 0, least25 = 9, most25 = 0; int longest = 0;
            string first = null;
            foreach (var d in Seas(90, 3, 3000, 6))
            {
                double top = Drawn(d), floor = Deep(d);
                foreach (var m in At)
                {
                    if (m > floor - 0.5) break;
                    var head = _o.Center + d * (top - m);
                    var v = new Haze.Viewer { Who = _who };
                    var list = For(head, 0, 0, v);
                    if (list == null) { bad++; first = first ?? "no list " + m + " m deep"; continue; }
                    longest = Math.Max(longest, list.Sum(x => x.Weathers.Count));
                    foreach (var by in new[] { 0, 0.4, -0.4, 6, -6, 25, -25 })
                    {
                        double z = m + by;
                        var cam = _o.Center + d * (top - z);
                        if (z > floor - 0.5) continue;
                        var s = Game(list, cam);
                        if (z < 0) { over++; if (s.Name != null) foggy++; continue; }
                        if (z < 0.05) continue;
                        under++;
                        int want = StepAt(v, z), is_ = Step(v, s.Name);
                        if (is_ < 0 || Math.Abs(is_ - want) > 1) { far++; first = first ?? string.Format("{0} at {1:0.00} m (player {2} m), wanted step {3}, got {4}", s.Name, z, m, want, is_); }
                        if (Math.Abs(by) < 10) { least = Math.Min(least, s.Strength); most = Math.Max(most, s.Strength); }
                        else { least25 = Math.Min(least25, s.Strength); most25 = Math.Max(most25, s.Strength); }
                    }
                }
                foreach (var m in new[] { 0.05, 0.3, 1.7, 5, 30, 200, 1200 })
                {
                    var head = _o.Center + d * (top + m);
                    var list = For(head);
                    over++;
                    if (list != null && Game(list, head).Name != null) foggy++;
                }
            }
            Check(bad == 0 && far == 0, string.Format("under water every camera gets the haze of its depth: {0} cameras, {1} wrong, {2} players without a list. {3}", under, far, bad, first));
            Check(least > 0.995 && most <= 1.001 && least25 > 0.96 && most25 <= 1.0005, string.Format("the haze shows whole: {0:0.0000} to {1:0.0000} of its strength, 25 m above or below the player {2:0.000} to {3:0.000}", least, most, least25, most25));
            Check(foggy == 0, string.Format("nothing of it above the water: {0} cameras, {1} in fog", over, foggy));
            Check(longest < 110, "longest list " + longest + " entries");

            // straight down in small steps: one step after the other, never back, never two at once
            var dir = _sea; double t0 = Drawn(dir); int last = -1, jumps = 0, back = 0; double begin = -1;
            var player = new Haze.Viewer { Who = _who };
            var mine = For(_o.Center + dir * (t0 - 30), 0, 0, player);
            for (double z = -0.5; z < 69; z += 0.02)
            {
                var s = Game(mine, _o.Center + dir * (t0 - z));
                int n = Step(player, s.Name);
                if (n >= 0 && begin < 0) begin = z;
                if (n < last) back++;
                if (n > last + 1 && last >= 0) jumps++;
                last = n;
            }
            Check(back == 0 && jumps == 0 && begin > 0 && begin < 0.06, string.Format("going down from the surface to 69 m the haze thickens step by step (to step {0}, {1} jumps, {2} back), from {3:0.00} m on", last, jumps, back, begin));
        }

        // Which step the haze should have at this depth, and which one a name is.
        private static int StepAt(Haze.Viewer v, double depth)
        {
            double light = depth * Haze.DarkLight / _w.Settings.HazeDarkMeters + v.Shift;
            int i = v.Kind.Steps.FindLastIndex(s => s.Light <= light);
            return Math.Max(i, 0);
        }

        private static int Step(Haze.Viewer v, string name) { return name == null ? -1 : v.Kind.Steps.FindIndex(s => s.Name == name); }

        // The camera behind the player or the ship.
        private static void Behind()
        {
            NoStorms();
            var r = new Random(8);
            int over = 0, foggy = 0, under = 0, clear = 0, off = 0, pulled = 0, n = 0; double least = 9, most = 0, leastLow = 9, mostLow = 0; string worst = ""; var all = new List<double>();
            foreach (var d in Seas(60, 60, 3000, 9).Concat(Seas(60, 12, 200, 10)))
            {
                bool low = n++ >= 60;                                      // close to the sea floor
                foreach (var back in new[] { 3.0, 10, 40, 120, 200 })
                {
                    double depth = r.NextDouble() * (low ? Deep(d) + 1 : 60) - (low ? 3 : 20);
                    var head = _o.Center + d * (Drawn(d) - depth);
                    var ahead = Vector3D.Normalize(Vector3D.Cross(Any1(r), d));
                    var start = (d * 5 - ahead * 12) / 13;                 // where the camera is until he turns it
                    var list = For(head, back, back * 0.6, null, start * back);
                    if (list == null) { clear++; continue; }
                    for (int i = 0; i < 12; i++)
                    {
                        var way = i == 0 ? start : Any1(r);
                        if (Vector3D.Dot(way, d) < -0.35) way = -way;      // hardly anybody looks up at his ship from far below
                        bool shorter; var cam = Pulled(head, way, back, out shorter);
                        double z = Drawn(Vector3D.Normalize(cam - _o.Center)) - (cam - _o.Center).Length();
                        var s = Game(list, cam);
                        if (z <= 0) { over++; if (s.Name != null) foggy++; }
                        else if (z > 0.1 + 0.02 * back)
                        {
                            under++; if (shorter) pulled++;
                            if (!s.Water) { clear++; continue; }
                            if (i == 0 && !shorter && Math.Abs(s.Strength - 1) > 0.002) off++;
                            if (low) { leastLow = Math.Min(leastLow, s.Strength); mostLow = Math.Max(mostLow, s.Strength); continue; }
                            if (s.Strength < least) worst = string.Format("{0} m behind, {1:0} m deep, {2:0} m over the ground", back, z, Over(cam));
                            least = Math.Min(least, s.Strength); most = Math.Max(most, s.Strength); all.Add(s.Strength);
                        }
                    }
                }
            }
            all.Sort();
            Check(foggy == 0 && over > 300, string.Format("camera behind the player, above the water: {0}, in fog: {1}", over, foggy));
            Check(clear == 0 && under > 1000 && off == 0 && least > 0.6 && most < 1.2 && all[all.Count / 50] > 0.93 && all[all.Count * 49 / 50] < 1.06,
                  string.Format("camera behind the player, under water: {0}, without haze: {1}, not whole where the camera normally is: {2}, turned away {3:0.000} ({4}) to {5:0.000}, 96 of 100 between {6:0.000} and {7:0.000}", under, clear, off, least, worst, most, all[all.Count / 50], all[all.Count * 49 / 50]));
            Check(pulled > 20 && leastLow > 0.99 && mostLow < 1.01, string.Format("close to the sea floor, {0} times pulled in front of the ground: {1:0.000} to {2:0.000}", pulled, leastLow, mostLow));
        }

        private static double Over(Vector3D p) { return (p - _o.Center).Length() - (_o.Planet.GetClosestSurfacePointGlobal(p) - _o.Center).Length(); }

        // Where the game puts the camera: in front of the ground, if there is any in the way.
        private static Vector3D Pulled(Vector3D head, Vector3D way, double back, out bool shorter)
        {
            var last = head; int n = Math.Max(2, (int)(back / 4));
            shorter = false;
            for (int k = 1; k <= n && !shorter; k++)
            {
                var p = head + way * (back * k / n);
                if (Over(p) < 0) shorter = true; else last = p;
            }
            return last;
        }

        // The weather that the game has made by itself since the start would show in some places.
        private static void NoStorms()
        {
            foreach (var p in _weather.GetWeatherPlanetData())
            {
                if (p == null || p.Weathers == null || p.Weathers.Count == 0) continue;
                foreach (var w in p.Weathers) Log("put away: " + w.Weather + ", " + w.Radius + " m, on a way of " + Vector3D.Distance(w.StartPoint, w.EndPoint) + " m");
                p.Weathers.Clear();
            }
        }

        private static void Dry()
        {
            NoStorms();
            int wrong = 0; string what = "";
            foreach (var z in _o.Zones.Where(x => x.BuiltIn))
                foreach (var m in new[] { 100.0, 600, 1200 })
                {
                    var list = For(_o.Center + z.Dir * (_o.SeaRadius - m));
                    if (list != null) { wrong++; what += " " + m + " m deep in a pit"; }
                }
            var r = new Random(12); int mines = 0, holes = 0, clear = 0; double least = 9, most = 0;
            for (int i = 0; i < 4000 && mines < 25; i++)
            {
                var d = Any1(r);
                double h = _w.Engine.TerrainHeight(_o, d);
                if (h < 15 || h > 400 || _o.DryZoneAt(_o.Center + d * _o.SeaRadius) != null) continue;
                mines++;
                foreach (var m in new[] { 3.0, 20, 200 }) if (For(_o.Center + d * (_o.SeaRadius - m)) != null) { wrong++; what += string.Format(" {0} m deep under {1:0} m of land", m, h); }
                if (h > 40 && For(_o.Center + d * (_o.SeaRadius + 1600)) != null) { wrong++; what += " high above land"; }
            }
            Check(wrong == 0 && mines == 25, "the dry pits, 25 mines under dry land and the sky stay clear: " + wrong + " wrong" + what);
            foreach (var d in Seas(25, 100, 3000, 13))
            {
                foreach (var m in new[] { 5, 15, 35 })
                {
                    holes++;
                    var head = _o.Center + d * (_o.SeaRadius + _w.Engine.TerrainHeight(_o, d) - m);
                    var list = For(head);
                    foreach (var by in new[] { 0, 0.5, -0.5 })
                    {
                        var s = list == null ? new Seen() : Game(list, head + d * by);
                        if (!s.Water) clear++; else { least = Math.Min(least, s.Strength); most = Math.Max(most, s.Strength); }
                    }
                }
            }
            Check(clear == 0 && least > 0.98 && most < 1.005, string.Format("holes dug 5, 15 and 35 m into the sea floor are full of water: {0}, {1} clear, {2:0.000} to {3:0.000} strong", holes, clear, least, most));
        }

        // A real storm over the sea: seen above the water, the haze below it.
        private static void Storms()
        {
            var up = _o.Center + _sea * (Drawn(_sea) + 20);
            var down = _o.Center + _sea * (Drawn(_sea) - 20);
            var real = _weather.GetWeatherPlanetData().FirstOrDefault(x => x.PlanetId == _o.Planet.EntityId);
            if (real == null) { real = new MyObjectBuilder_WeatherPlanetData { PlanetId = _o.Planet.EntityId, Weathers = new List<MyObjectBuilder_WeatherEffect>() }; _weather.GetWeatherPlanetData().Add(real); }
            var before = real.Weathers.ToList();
            real.Weathers.Clear();
            Seen no = Game(For(up), up);
            var middle = _o.Center + Vector3D.Normalize(_sea + Vector3D.CalculatePerpendicularVector(_sea) * 0.03) * _o.SeaRadius;
            real.Weathers.Add(new MyObjectBuilder_WeatherEffect { Weather = "GW_GroundFog", Position = middle, StartPoint = middle, Velocity = new Vector3D(1, 2, 3), Radius = 5000, Intensity = 0.7f });
            Seen plain = Game(_weather.GetWeatherPlanetData().ToArray(), up), ours = Game(For(up), up);
            var list = For(down); Seen under = Game(list, down);
            var fly = _o.Center + _sea * (Drawn(_sea) + 2); Seen low = Game(For(fly), fly), lowPlain = Game(_weather.GetWeatherPlanetData().ToArray(), fly);
            bool whole = real.Weathers.Count == 1 && list.Single(x => x.PlanetId == _o.Planet.EntityId).Weathers.Last() == real.Weathers[0];
            real.Weathers.Clear();
            Passing(real);
            real.Weathers.Clear(); real.Weathers.AddRange(before);
            Check(no.Name == null && ours.Name == "GW_GroundFog" && Math.Abs(ours.Strength - plain.Strength) < 0.01 && Math.Abs(low.Strength - lowPlain.Strength) < 0.01 && low.Name == ours.Name,
                  string.Format("a storm above the sea looks as always: {0} {1:0.000}, without the haze {2} {3:0.000}", ours.Name, ours.Strength, plain.Name, plain.Strength));
            Check(under.Water && under.Strength > 0.9 && whole, string.Format("20 m below that storm: {0} {1:0.000}; the server's own list is untouched: {2}", under.Name, under.Strength, whole));
        }

        // A storm on its way over this place, still 20 km off: there the game takes its look at no strength at all.
        private static void Passing(MyObjectBuilder_WeatherPlanetData real)
        {
            var side = Vector3D.CalculatePerpendicularVector(_sea); double top = Drawn(_sea);
            var from = _o.Center + _sea * _o.SeaRadius - side * 20000;
            var storm = new MyObjectBuilder_WeatherEffect { Weather = "GW_GroundFog", StartPoint = from, Position = from, Velocity = side * 40, Life = 10, MaxLife = 60000, Radius = 5000, Intensity = 0.7f };
            real.Weathers.Add(storm);
            Func<Vector3D, Seen> plain = p => Game(_weather.GetWeatherPlanetData().ToArray(), p);
            Vector3D swim = _o.Center + _sea * (top + 1.6), boat = _o.Center + _sea * (top + 3), sub = _o.Center + _sea * (top - 5), off = (_sea * 5 - side * 12) / 13 * 60;
            Vector3D below = boat + (side * 4 - _sea * 3) / 5 * 60;
            var before = plain(swim);
            var a = Game(For(swim), swim);
            var v = new Haze.Viewer { Who = _who }; var list = For(boat, 60, 30, v, off);
            Seen b = Game(list, below), c = Game(list, boat + off);
            var w = new Haze.Viewer { Who = _who }; list = For(sub, 60, 30, w, off);
            Seen e = Game(list, sub + off), f = Game(list, sub + side * 40);
            // when an admin changes the weather, his list goes to the server: the storm he does not see comes back as it was
            var his = list.Single(x => x.PlanetId == _o.Planet.EntityId).Weathers.Where(x => !x.Weather.StartsWith(Haze.Prefix)).ToList();
            real.Weathers.Clear(); real.Weathers.AddRange(his);
            _h.Tidy();
            bool kept = real.Weathers.Count == 1 && real.Weathers[0] != storm && Vector3D.Distance(real.Weathers[0].StartPoint, from) < 0.001 && Vector3D.Distance(real.Weathers[0].EndPoint, storm.EndPoint) < 0.001 &&
                        real.Weathers[0].Position == storm.Position && real.Weathers[0].Radius == storm.Radius && real.Weathers[0].Intensity == storm.Intensity && (bool)Dirty.GetValue(_weather);
            Dirty.SetValue(_weather, false);
            real.Weathers.Clear(); real.Weathers.Add(storm);
            // now it comes: 3 km away
            storm.Position = _o.Center + _sea * _o.SeaRadius - side * 3000;
            var g = Game(For(boat, 60, 30, v, off), boat + off); var h = Game(For(sub, 60, 30, w, off), sub + off); var now = plain(sub + off);
            // and is gone again
            storm.Position = _o.Center + _sea * _o.SeaRadius + side * 6000;
            var i = Game(For(boat, 60, 30, v, off), below);
            Check(before.Name == "GW_GroundFog" && before.Strength == 0 && a.Name == null && c.Name == null && e.Name == null && kept, "a storm that only passes by later shows nowhere above the water, and the server keeps it: " + kept);
            Check(b.Water && Math.Abs(b.Strength - 1) < 0.05 && f.Water && Math.Abs(f.Strength - 1) < 0.05 && i.Water && Math.Abs(i.Strength - 1) < 0.05,
                  string.Format("and the haze is whole: a boat's camera turned under water {0:0.000}, a submarine near the surface {1:0.000}, after the storm {2:0.000}", b.Strength, f.Strength, i.Strength));
            Check(now.Name == "GW_GroundFog" && now.Strength > 0.3 && g.Name == now.Name && h.Name == now.Name && Math.Abs(g.Strength - now.Strength) < 0.02 && Math.Abs(h.Strength - now.Strength) < 0.02,
                  string.Format("when it comes both see it as always: {0:0.000} and {1:0.000}, without the haze {2:0.000}", g.Strength, h.Strength, now.Strength));
        }

        // The game's own messages, an admin's chat command, and a send to somebody who is not there.
        private static void Players()
        {
            var head = _o.Center + _sea * (Drawn(_sea) - 12);
            var v = new Haze.Viewer { Who = _who };
            var list = For(head, 0, 0, v);
            _h.Viewers[v.Who] = v;
            v.NextLook = int.MaxValue;
            Dirty.SetValue(_weather, true);
            Haze.Sync.Invoke(_weather, null);
            Check(!(bool)Dirty.GetValue(_weather) && v.NextLook == 0 && v.Sent < 0 && v.On, "when the real weather changes, a player under haze gets a new list of his own");
            v.On = false;
            Dirty.SetValue(_weather, true);
            Haze.Sync.Invoke(_weather, null);
            Check(!(bool)Dirty.GetValue(_weather), "with nobody under haze the game sends its weather itself");
            _h.Viewers.Clear();

            // "/weather clear" and "/weather replace" by an admin at sea: his game sends his whole list, ours in it
            var mine = _weather.GetWeatherPlanetData();
            var real = mine.First(x => x.PlanetId == _o.Planet.EntityId);
            var before = real.Weathers.ToList();
            var storm = new MyObjectBuilder_WeatherEffect { Weather = "GW_GroundFog", Position = head, StartPoint = head, Radius = 800, Intensity = 1 };
            var ours = list.First(x => x.PlanetId == _o.Planet.EntityId).Weathers.Where(x => x.Weather.StartsWith(Haze.Prefix)).ToList();
            real.Weathers.Clear(); real.Weathers.AddRange(ours.Skip(1)); real.Weathers.Add(storm);
            _h.Tidy();
            int left = real.Weathers.Count; bool dirty = (bool)Dirty.GetValue(_weather);
            real.Weathers.Clear(); real.Weathers.AddRange(ours); real.Weathers.Add(storm);
            string was = ours[0].Weather; ours[0].Weather = "GW_AshFall";
            _h.Tidy();
            ours[0].Weather = was;
            Check(left == 0 && dirty && real.Weathers.Count == 1 && storm.Weather == "GW_AshFall", "an admin at sea can still clear or replace the weather, and none of the haze stays in the server's list: " + left + " left, then " + string.Join(", ", real.Weathers.Select(x => x.Weather)));
            real.Weathers.Clear(); real.Weathers.AddRange(before);
            Dirty.SetValue(_weather, false);

            _real(_who, list);
            Check(true, "a list for a player who has just left does no harm");
        }

        private static void Speed()
        {
            var r = new Random(3);
            var all = new List<Haze.Viewer>(); var eyes = new List<Haze.Eye>();
            foreach (var d in Seas(40, 100, 3000, 15))
            {
                all.Add(new Haze.Viewer { Who = _who });
                eyes.Add(new Haze.Eye { Head = _o.Center + d * (Drawn(d) - r.NextDouble() * 80 + 20), Back = r.Next(2) * 12, Ship = r.Next(2) * 25 });
            }
            for (int i = 0; i < all.Count; i++) _h.Look(all[i], eyes[i]);
            var clock = Stopwatch.StartNew();
            const int times = 50;
            for (int k = 0; k < times; k++)
                for (int i = 0; i < all.Count; i++)
                {
                    var e = eyes[i];
                    e.Head += Vector3D.Normalize(e.Head - _o.Center) * ((k & 1) == 0 ? 0.3 : -0.3);
                    _h.Look(all[i], e);
                }
            double ms = clock.Elapsed.TotalMilliseconds / times / all.Count;
            long sent = _h.Lists;
            clock.Restart();
            for (int i = 0; i < all.Count; i++) { all[i].On = false; _h.Look(all[i], eyes[i]); }
            double each = clock.Elapsed.TotalMilliseconds / all.Count;
            // looked at every 20 ticks, near the surface every 8
            Check(ms * 40 / 8 < 0.5, string.Format("40 players at sea cost at most {0:0.000} ms per tick ({1:0.000} ms a look, {2:0.000} ms with a new list, {3} lists sent)", ms * 40 / 8, ms, each, sent));
            Log("a list has " + all.Average(x => x.Entries).ToString("0") + " entries");
        }

        // A submarine that dives, one that cruises over hills, and a swimmer who goes down and up: what the game shows just before
        // each new list, and what that costs on the line.
        private static void Moving()
        {
            NoStorms();
            int now = (int)Clock.GetValue(_h), tick = now;
            foreach (var way in new[] { "a submarine dives with 10 m/s", "a submarine 100 m down cruises with 40 m/s", "a boat on the surface with 40 m/s", "a swimmer dives with 4 m/s" })
            {
                double least = 9, most = 0, seconds = 0; int lists = 0, looks = 0, wrong = 0; long bytes = 0;
                foreach (var start in Seas(12, 700, 3000, 22))
                {
                    var d = start; var side = Vector3D.CalculatePerpendicularVector(d);
                    bool swim = way.Contains("swimmer"), dive = way.Contains("dives"), boat = way.Contains("surface");
                    double z = boat ? -2 : dive ? 1 : 100, speed = swim ? 4 : dive ? 10 : 40, back = swim ? 0 : 30;
                    var v = new Haze.Viewer { Who = _who }; MyObjectBuilder_WeatherPlanetData[] list = null;
                    for (int i = 0; i < 240; i++, seconds += 1 / 3.0)          // 80 s, a look every 20 ticks
                    {
                        if (dive) z += speed / 3; else d = Vector3D.Normalize(d + side * (speed / 3 / _o.SeaRadius));
                        double top = _o.SeaRadius;
                        if (z > top - (_o.SeaRadius + _w.Engine.TerrainHeight(_o, d)) - 20) break;
                        var head = _o.Center + d * (top - z);
                        var ahead = Vector3D.Normalize(Vector3D.Cross(Vector3D.Cross(d, side), d));
                        var off = swim ? new Vector3D() : (d * 5 - ahead * 12) / 13 * back;
                        if (list != null && z > 0)
                        {
                            var s = Game(list, head + off); looks++;
                            if (!s.Water) { if (z > 12) wrong++; }
                            else { least = Math.Min(least, s.Strength); most = Math.Max(most, s.Strength); }
                        }
                        Clock.SetValue(_h, tick += 20);
                        var got = For(head, back, swim ? 0 : 20, v, off);
                        if (got != null) { list = got; lists++; bytes += Size(got); }
                    }
                }
                Check(wrong == 0 && (looks == 0 || (least > 0.97 && most < 1.03)), string.Format("{0}: {1:0.000} to {2:0.000} strong between two lists, {3} looks, {4} without haze, {5:0.0} lists and {6:0.0} kB a second", way, looks == 0 ? 0 : least, most, looks, wrong, lists / seconds, bytes / seconds / 1000));
            }
            Clock.SetValue(_h, now);
        }

        private static BitStream _line;
        private static MyObjectBuilder_WeatherPlanetData[] Send(MyObjectBuilder_WeatherPlanetData[] list, out int bytes)
        {
            _line = _line ?? new BitStream();
            _line.ResetWrite();
            MySerializer.Write(_line, ref list);
            bytes = _line.BytePosition;
            _line.ResetRead();
            MyObjectBuilder_WeatherPlanetData[] copy;
            MySerializer.CreateAndRead(_line, out copy);
            return copy;
        }

        private static int Size(MyObjectBuilder_WeatherPlanetData[] list) { int n; Send(list, out n); return n; }

        // The list as it comes out at the other end of the line, through the game's own network code.
        private static void Wire()
        {
            int n = 0, wrong = 0, biggest = 0; string what = "";
            foreach (var d in Seas(20, 100, 3000, 23))
                foreach (var z in new[] { 0.5, 20, 90 })
                {
                    var head = _o.Center + d * (Drawn(d) - z);
                    int size; var list = For(head); var copy = Send(list, out size);
                    biggest = Math.Max(biggest, size);
                    foreach (var by in new[] { 0, -0.3, 3, 40 })
                    {
                        var cam = head - d * by; n++;
                        Seen a = Game(list, cam), b = Game(copy, cam);
                        if (a.Name != b.Name || Math.Abs(a.Strength - b.Strength) > 1e-6) { wrong++; what = string.Format(" {0} {1:0.000} became {2} {3:0.000}", a.Name, a.Strength, b.Name, b.Strength); }
                    }
                }
            Check(n > 200 && wrong == 0 && biggest < 20000, string.Format("the haze is the same after it went over the line: {0} cameras, {1} wrong, biggest list {2} bytes{3}", n, wrong, biggest, what));
        }

        private static void Lights()
        {
            double noon = Haze.SunShift(1), low = Haze.SunShift(0.2), set = Haze.SunShift(0), night = Haze.SunShift(-1), last = -1;
            bool down = true;
            for (double s = 1; s >= 0; s -= 0.01) { double x = Haze.SunShift(s); if (x < last - 1e-9) down = false; last = x; }
            Check(noon == 0 && low > 0.5 && low < 2 && set >= 3.9 && night < set && night > 2 && down,
                  string.Format("darker with a low sun: noon {0:0.00}, low sun {1:0.00}, sunset {2:0.00}, midnight {3:0.00} (the game darkens the night by itself)", noon, low, set, night));
            foreach (var look in new[] { "light", "thick", "normal" })
            {
                _w.SetHaze(look);
                var v = new Haze.Viewer { Who = _who }; For(_o.Center + _sea * (Drawn(_sea) - 20), 0, 0, v);
                var p = new Haze.Viewer { Who = _who }; For(_o.Center + _sea * (Drawn(_sea) - 20), 60, 40, p);
                Log(look + ": a swimmer sees " + v.Kind.Clear / 2 + " m, the pilot of an 80 m ship from behind " + p.Kind.Clear / 2 + " m");
                Check(v.Kind.Clear == (look == "light" ? 150 : look == "thick" ? 67 : 100) && p.Kind.Clear > v.Kind.Clear, look + " haze: " + v.Kind.Clear + " and " + p.Kind.Clear);
            }
        }

        // With the moving waves on, a swimmer's haze starts at the wave he is in.
        private static void OnWaves()
        {
            var waves = _o.Waves;
            if (waves == null) { Check(false, "the waves did not start"); return; }
            double worst = 0; int n = 0; double low = 9, high = -9; var r = new Random(16);
            var side = Vector3D.CalculatePerpendicularVector(_sea);
            for (int i = 0; i < 60; i++)
            {
                var d = Vector3D.Normalize(_sea + (side * (r.NextDouble() - 0.5) + Vector3D.Cross(_sea, side) * (r.NextDouble() - 0.5)) * 400 / _o.SeaRadius);
                double middle = _o.SeaRadius + waves.Shift, rise, h = waves.At(_o.Id, d * middle, out rise);
                var eye = new Haze.Eye { Head = _o.Center + d * (middle + h - 0.4) };
                double top = _h.Water(_o, eye);
                if (double.IsNaN(top)) { Check(false, "no water at a wave"); return; }
                double off = top - (middle + h);
                low = Math.Min(low, h); high = Math.Max(high, h); n++;
                worst = Math.Max(worst, Math.Abs(off));
                eye.Back = 8;
                if (_h.Water(_o, eye) > middle + low) worst = 9;
            }
            Check(worst < 0.5 && high - low > 1 && n == 60, string.Format("with waves on, a swimmer's haze begins within {0:0.00} m of the wave he is in ({1:0.0} to {2:0.0} m high)", worst, low, high));
        }

        private static void Rooms()
        {
            Vector3D dry = _sealed.PositionComp.WorldAABB.Center, boat = _boat.PositionComp.WorldAABB.Center, wreck = _open.PositionComp.WorldAABB.Center, beside = dry + Vector3D.CalculatePerpendicularVector(_sea) * 14;
            var a = new Haze.Viewer { Who = _who }; var la = For(dry, 0, 0, a);
            var b = new Haze.Viewer { Who = _who }; var lb = For(boat, 0, 0, b);
            var c = new Haze.Viewer { Who = _who }; For(wreck, 0, 0, c);
            var d = new Haze.Viewer { Who = _who }; For(beside, 0, 0, d);
            Check(a.On && a.Kind.Room && Game(la, dry).Name.Contains("_A800_"), "a sealed room 40 m down is clear: " + Game(la, dry).Name);
            Check(b.On && b.Kind.Room && Game(lb, boat).Name.Contains("_A800_"), "below the waterline inside a boat, open hatch, is clear: " + Game(lb, boat).Name);
            Check(!c.Kind.Room && !d.Kind.Room, "inside an open wreck and beside the sealed hull it is water");
            // he opens the door and swims out: step by step, not at once
            var seen = new List<string> { a.Kind.Room + " " + a.Kind.Clear };
            var k = a.Kind; int guard = 0;
            while (k != d.Kind && guard++ < 30) { k = _h.Next(k, d.Kind); seen.Add(k.Room + " " + k.Clear); }
            var back = new List<string>(); guard = 0;
            while (k != a.Kind && guard++ < 30) { k = _h.Next(k, a.Kind); back.Add(k.Room + " " + k.Clear); }
            Check(seen.Count > 4 && seen.Count < 14 && back.Count > 4 && back.Count < 14, "from a room into the water it fades: " + string.Join(", ", seen) + " | and back: " + string.Join(", ", back));
        }

        private static void Switches()
        {
            var v = new Haze.Viewer { Who = _who };
            For(_o.Center + _sea * (Drawn(_sea) - 20), 0, 0, v);
            _h.Viewers[v.Who] = v;
            Got.Clear();
            string off = _w.SetHaze("off");
            _w.Update();
            var last = Got.Count > 0 ? Got[Got.Count - 1].Value : null;
            Check(last != null && !v.On && last.All(x => x.Weathers == null || !x.Weathers.Any(y => y.Weather.StartsWith(Haze.Prefix))) && _h.Viewers.Count == 0, "!water haze off: " + off + " Everybody gets the plain weather back.");
            string on = _w.SetHaze("on"), bad = _w.SetHaze("purple"), how = _w.SetHaze("");
            Check(on.Contains("ON") && bad.StartsWith("Use") && how.Contains("Use !water haze"), "!water haze on: " + on + " | wrong word: " + bad + " | " + how);
            string set = _w.Engine.SetValue("HazeDarkMeters", "120");
            double was = _w.Settings.HazeDarkMeters; _w.Engine.SetValue("HazeDarkMeters", "5"); _w.SettingsChanged(false);
            double least = _w.Settings.HazeDarkMeters; _w.Engine.SetValue("HazeDarkMeters", "200"); _w.SettingsChanged(false);
            Check(set == null && was == 120 && least >= 30 && _w.Settings.HazeDarkMeters == 200 && _w.Engine.SetValue("HazeLook", "purple") != null, "the settings can be changed and stay sensible: " + was + ", " + least);
            Log(_w.StatusText());
        }
    }
}
