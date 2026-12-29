// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using GoldensWasteland.Water;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Network;
using VRageMath;

namespace GwWater
{
    // 1.7: haze under water, thicker and darker the deeper you are, as in a real sea. Works on Xbox.
    //
    // The game knows no water, but it has weather with fog, and every player's game gets the list of weathers from the
    // server. So a player near the sea gets a list of his own: balls around the middle of the planet, one inside the
    // other, each with the fog of one depth (Data/GW_WaterHaze.sbc of the planet mod, written by
    // gwwater-pc/sea/make_haze.py). His own game then takes the right one by the place of its camera, in every frame, so
    // nothing lags behind. The server's own weather is never touched, and the real weathers stay in every list.
    //
    // How the game reads such a list (MySectorWeatherComponent):
    //   which weather   the first entry whose region holds the camera, that is: nearer than Radius to the line from
    //                   StartPoint to EndPoint. Here that line is a dot in the middle of the planet, so the deepest entry
    //                   has to come first.
    //   how strong      the first entry whose ball around Position holds the camera: Intensity, weaker towards the rim of
    //                   that ball, and weaker far above the ground or deep inside it. It has to be just 1: with a little less
    //                   the waves on the surface still show from far below, with more things turn dark. So over the deep sea
    //                   the list begins with a ball that gets stronger on the way up as fast as the game makes it weaker (Even).
    public class Haze
    {
        public const string Prefix = "ZGwHaze_";
        public const double DarkLight = 4.3;                  // DARK in make_haze.py: the light that is gone at HazeDarkMeters
        public static Haze Current;                           // read by the patches
        public static string PatchState = "not patched";

        private const int LookTicks = 20, NearTicks = 8;      // how often a player is looked at; at the surface more often
        private const int FadeTicks = 9;                      // for one step from clear to thick or back
        private const int AgainTicks = 1200;                  // a list is sent again at least this often
        private const double Reach = 1500;                    // metres above the sea
        private const double Fine = 40;                       // every depth step this near to the player (m), every fourth beyond
        private const double Around = 800;                    // a player this near to water already has the list
        private const int Forever = 2000000000;               // MaxLife of our entries; nothing else has it
        private const double Up = 6000;                       // the middle of that first ball is this far above the player (m)
        private const double Part = 0.8, PartShows = 1 - Part * Part * Part;     // in a hole: where in the ball he is, of its radius
        private static readonly Vector3D Away = new Vector3D(0, 1e7, 0);         // the way of a storm he must not see is moved by this
        private const int MaxFaults = 5;

        private readonly WaterEngine _e;
        private readonly DeepSea _deep;
        private readonly Action<string> _info, _warn;
        private WaterSettings S { get { return _e.Settings; } }

        // One look of the water: for swimmers, for ships of some size, or from a dry room.
        public class Kind
        {
            public bool Room;                                 // a dry room under water
            public int Clear;                                 // how far one can see, in percent of what a swimmer sees
            public readonly List<Step> Steps = new List<Step>();     // from the surface down
        }

        public struct Step { public double Light; public string Name; }

        // Where a player is and how he looks at it.
        public struct Eye
        {
            public Vector3D Head;
            public Vector3D Off;                              // from there to the camera, as far as the server can know it
            public double Back;                               // how far the camera is behind him, m; 0 = he looks out of his own eyes
            public double Ship;                               // from the middle of the ship he steers to its end, m; 0 = on foot
        }

        public class Viewer
        {
            public ulong Who;
            public MyPlayer Player;
            public bool On;                                   // his game has our list
            public Kind Kind;
            public int NextLook, Seen, Sent = -100000, Turned = -100000;
            public double Top, Shift, Depth, Share;           // as sent
            public bool Real;                                 // up there he sees a real storm at its own strength
            public int Aside;                                 // the storms that are put away in his list
            public MyObjectBuilder_WeatherEffect First;       // the ball that makes up for the height above the ground; null = none
            public Kind SentKind;
            public int Entries;
        }

        private readonly List<Kind> _kinds = new List<Kind>();
        private readonly Dictionary<ulong, Viewer> _viewers = new Dictionary<ulong, Viewer>();
        private readonly List<ulong> _gone = new List<ulong>();
        private readonly List<MyObjectBuilder_WeatherEffect> _aside = new List<MyObjectBuilder_WeatherEffect>();
        private MySectorWeatherComponent _weather;
        private SeaSkin _skin;
        private double _skinSize;
        private string _why = "";                             // why there is no haze in this world; null = there is
        private int _tick, _faults;
        private bool _off;

        public long Lists, Entries;                           // sent so far
        public Action<ulong, MyObjectBuilder_WeatherPlanetData[]> Send;      // the tests listen here
        public string Why { get { return _why; } }
        public List<Kind> Kinds { get { return _kinds; } }
        public Dictionary<ulong, Viewer> Viewers { get { return _viewers; } }

        public Haze(WaterEngine engine, DeepSea deep, Action<string> info, Action<string> warn)
        {
            _e = engine; _deep = deep; _info = info; _warn = warn;
            Send = SendList;
        }

        // ---------------------------------------------------------------- the game's own weather

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        public static readonly MethodInfo Sync = typeof(MySectorWeatherComponent).GetMethod("SyncIfDirty", Any, null, Type.EmptyTypes, null);
        public static readonly MethodInfo Join = typeof(MySectorWeatherComponent).GetMethod("RequestWeathersUpdate_Implementation", Any, null, Type.EmptyTypes, null);
        public static readonly MethodInfo SyncPrefix = typeof(Haze).GetMethod("BeforeSync", Any);
        public static readonly MethodInfo JoinSuffix = typeof(Haze).GetMethod("AfterJoin", Any);
        private static readonly FieldInfo Dirty = typeof(MySectorWeatherComponent).GetField("m_weatherDirty", Any);
        private static readonly Func<IMyEventOwner, Action<MyObjectBuilder_WeatherPlanetData[]>> Tell = FindTell();
        // where the server keeps how each player looks at things (his game tells it whenever he zooms or changes the view)
        private static readonly FieldInfo Cameras = typeof(MySession).GetField("Cameras", Any);
        private static readonly MethodInfo Camera = Cameras == null ? null : Cameras.FieldType.GetMethod("TryGetCameraSettings", Any);

        public static bool Ready { get { return Sync != null && Join != null && Dirty != null && Tell != null; } }

        private static Func<IMyEventOwner, Action<MyObjectBuilder_WeatherPlanetData[]>> FindTell()
        {
            var m = typeof(MySectorWeatherComponent).GetMethod("UpdateWeathersOnClient", Any, null, new[] { typeof(MyObjectBuilder_WeatherPlanetData[]) }, null);
            if (m == null || !m.IsStatic) return null;
            var d = (Action<MyObjectBuilder_WeatherPlanetData[]>)Delegate.CreateDelegate(typeof(Action<MyObjectBuilder_WeatherPlanetData[]>), m);
            return x => d;                                    // one and the same for every call: the game remembers it
        }

        private static void SendList(ulong to, MyObjectBuilder_WeatherPlanetData[] list)
        {
            MyMultiplayer.RaiseStaticEvent(Tell, list, new EndpointId(to));
        }

        // The real weather changed and the game is about to send everybody the plain list. Players under haze get their own.
        private static bool BeforeSync(MySectorWeatherComponent __instance)
        {
            var h = Current;
            if (h == null) return true;
            try { return h.Spread(__instance); }
            catch (Exception) { return true; }
        }

        private bool Spread(MySectorWeatherComponent weather)
        {
            if (weather != _weather || !(bool)Dirty.GetValue(weather)) return true;
            bool any = false;
            foreach (var v in _viewers.Values) any |= v.On;
            if (!any) return true;
            Dirty.SetValue(weather, false);
            foreach (var v in _viewers.Values) if (v.On) { v.Sent = -100000; v.NextLook = 0; }
            var plain = weather.GetWeatherPlanetData().ToArray();
            foreach (var c in Sandbox.Game.Multiplayer.Sync.Clients.GetClients())
            {
                Viewer v;
                if (c.SteamUserId == Sandbox.Game.Multiplayer.Sync.MyId || (_viewers.TryGetValue(c.SteamUserId, out v) && v.On)) continue;
                Send(c.SteamUserId, plain);
            }
            return false;
        }

        // A player's game asked for the weather (when he joins) and got the plain list.
        private static void AfterJoin()
        {
            var h = Current;
            if (h == null) return;
            try
            {
                Viewer v;
                if (h._viewers.TryGetValue(MyEventContext.Current.Sender.Value, out v)) { v.On = false; v.NextLook = 0; }
            }
            catch (Exception) { }
        }

        // When an admin changes the weather by chat, his game sends its whole list to the server. Near the sea that list holds
        // our haze, which must not stay in the server's own, and his command hit the haze instead of the real weather.
        public void Tidy()
        {
            Vector3D? at = null;                              // where he is: the middle of all our balls but the first
            string put = null;
            bool any = false;
            foreach (var d in _weather.GetWeatherPlanetData())
            {
                if (d == null || d.Weathers == null) continue;
                for (int i = d.Weathers.Count - 1; i >= 0; i--)
                {
                    var w = d.Weathers[i];
                    bool named = w != null && w.Weather != null && w.Weather.StartsWith(Prefix, StringComparison.Ordinal);
                    if (w == null) continue;
                    bool far = Vector3D.Distance(w.Position, w.StartPoint) > 5e6;
                    if (!named && w.MaxLife != Forever)
                    {
                        if (far) { w.StartPoint -= Away; any = true; }       // see Moved
                        continue;
                    }
                    if (at == null || !far) at = w.Position;
                    if (!named) put = w.Weather;
                    d.Weathers.RemoveAt(i);
                    any = true;
                }
            }
            if (any) Dirty.SetValue(_weather, true);
            if (at == null) return;
            if (put != null) _weather.ReplaceWeather(put, at.Value);
            else _weather.RemoveWeather(at.Value);
        }

        // ---------------------------------------------------------------- session

        public void SessionLoaded()
        {
            _viewers.Clear(); _kinds.Clear();
            _tick = 0; _faults = 0; _off = false;
            _weather = MySession.Static == null ? null : MySession.Static.GetComponent<MySectorWeatherComponent>();
            foreach (var d in MyDefinitionManager.Static.GetWeatherDefinitions()) Add(d.Id.SubtypeName);
            foreach (var k in _kinds) k.Steps.Sort((a, b) => a.Light.CompareTo(b.Light));
            _kinds.RemoveAll(k => k.Steps[0].Light > 0);
            _kinds.Sort((a, b) => a.Room != b.Room ? a.Room.CompareTo(b.Room) : a.Clear.CompareTo(b.Clear));
            _why = !Ready ? "this version of the game works in another way"
                 : _weather == null ? "the world has no weather"
                 : !_kinds.Exists(k => !k.Room) ? "the planet mod has no haze (it needs 2.0 or newer)"
                 : null;
            Current = this;
            if (Ready && _weather != null) Tidy();            // in case a world was saved in just that moment
            if (_why != null) _info("GwWater: no haze under water: " + _why + ".");
            else _info("GwWater: haze under water is ready: " + _kinds.Count + " looks, " + _kinds[0].Steps.Count + " depths, water surface " +
                       (_skin == null ? "a plain ball" : "of " + _skin.Triangles + " triangles") + ".");
        }

        public void SessionUnloading() { if (Current == this) Current = null; _viewers.Clear(); }

        // The sea as it is drawn: the model of the planet mod, and how large it is drawn.
        public void Skin(SeaSkin skin, double size) { _skin = skin; _skinSize = size; }

        // ZGwHaze_<W or A><clearness>_<light>
        private void Add(string name)
        {
            if (name == null || !name.StartsWith(Prefix, StringComparison.Ordinal)) return;
            var part = name.Substring(Prefix.Length).Split('_');
            int clear, light;
            if (part.Length != 2 || part[0].Length < 2 || (part[0][0] != 'W' && part[0][0] != 'A')) return;
            if (!int.TryParse(part[0].Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out clear) || clear < 1) return;
            if (!int.TryParse(part[1], NumberStyles.None, CultureInfo.InvariantCulture, out light)) return;
            bool room = part[0][0] == 'A';
            var kind = _kinds.Find(k => k.Room == room && k.Clear == clear);
            if (kind == null) _kinds.Add(kind = new Kind { Room = room, Clear = clear });
            kind.Steps.Add(new Step { Light = light / 1000.0, Name = name });
        }

        // ---------------------------------------------------------------- every tick

        public void Update()
        {
            _tick++;
            if (_why != null || _off) return;
            try
            {
                if (_tick % 30 == 1) Tidy();
                if (!S.Enabled || !S.Haze || _e.Suspended) { Clear(); return; }
                if (_tick % 30 == 1) Gather();
                foreach (var v in _viewers.Values)
                {
                    if (_tick < v.NextLook) continue;
                    Eye eye;
                    v.NextLook = _tick + LookTicks;
                    if (See(v.Player, out eye)) Look(v, eye); else Off(v);
                }
            }
            catch (Exception e)
            {
                if (++_faults < MaxFaults) { _warn("GwWater: haze under water failed (" + _faults + " of " + MaxFaults + "): " + e); return; }
                _off = true;
                _warn("GwWater: haze under water is off until the next restart: " + e);
                try { Clear(); } catch (Exception) { _viewers.Clear(); }
            }
        }

        // Everybody gets the plain weather back.
        public void Clear()
        {
            if (_viewers.Count == 0) return;
            foreach (var v in _viewers.Values) Off(v);
            _viewers.Clear();
        }

        private void Off(Viewer v)
        {
            if (!v.On) return;
            v.On = false;
            Send(v.Who, _weather.GetWeatherPlanetData().ToArray());
            Lists++;
        }

        private void Gather()
        {
            int n = 0;
            foreach (var p in MySession.Static.Players.GetOnlinePlayers())
            {
                if (p == null || p.Id.SerialId != 0 || p.Id.SteamId == 0 || p.Id.SteamId == Sandbox.Game.Multiplayer.Sync.MyId) continue;
                Viewer v;
                if (!_viewers.TryGetValue(p.Id.SteamId, out v))
                    _viewers[p.Id.SteamId] = v = new Viewer { Who = p.Id.SteamId, NextLook = _tick + n * 3 % LookTicks };
                v.Player = p;
                v.Seen = _tick;
                n++;
            }
            _gone.Clear();
            foreach (var v in _viewers.Values) if (v.Seen != _tick) _gone.Add(v.Who);
            foreach (var id in _gone) _viewers.Remove(id);
        }

        private static bool See(MyPlayer p, out Eye eye)
        {
            eye = new Eye();
            var c = p == null || p.Controller == null ? null : p.Controller.ControlledEntity;
            var e = c == null ? null : c.Entity;
            if (e == null || e.Closed || e.MarkedForClose) return false;
            var m = e.PositionComp.WorldMatrixRef;
            var man = e as MyCharacter;
            var block = e as MyCubeBlock;
            eye.Head = m.Translation + m.Up * (man != null ? 1.6 : 0.4);
            if (block != null && block.CubeGrid != null) eye.Ship = Math.Max(1, block.CubeGrid.PositionComp.LocalVolume.Radius);
            eye.Back = Behind(p, e.EntityId, man != null);
            // that is how the game puts the camera until he turns it: straight behind a man, a little above a ship
            if (eye.Back > 0) eye.Off = (man != null ? m.Backward : (m.Backward * 12 + m.Up * 5) / 13) * eye.Back;
            return eye.Head.IsValid();
        }

        private static double Behind(MyPlayer p, long entity, bool man)
        {
            if (Camera == null) return 0;
            var a = new object[] { p.Id, entity, man, null };
            if (!(bool)Camera.Invoke(Cameras.GetValue(MySession.Static), a)) return 0;
            var s = a[3] as MyEntityCameraSettings;
            return s == null || s.IsFirstPerson ? 0 : MathHelper.Clamp(s.Distance, 0, 500);
        }

        // ---------------------------------------------------------------- one player

        public void Look(Viewer v, Eye eye)
        {
            var o = _e.OceanAt(eye.Head);
            double top = o == null ? double.NaN : Water(o, eye);
            if (double.IsNaN(top)) { Off(v); return; }

            double depth = top - (eye.Head - o.Center).Length();
            var want = Wanted(o, eye, depth);
            // nobody sees a change while the camera is in the air; under water it goes step by step
            if (!v.On || v.Kind == null || depth < -eye.Back - 1) v.Kind = want;
            else if (v.Kind != want)
            {
                if (_tick - v.Turned >= FadeTicks) { v.Kind = Next(v.Kind, want); v.Turned = _tick; }
                v.NextLook = _tick + FadeTicks;
            }
            bool near = Math.Abs(depth) < 6;
            if (near) v.NextLook = Math.Min(v.NextLook, _tick + NearTicks);

            double shift = SunShift(Vector3D.Dot(Vector3D.Normalize(eye.Head - o.Center), (Vector3D)MySector.DirectionToSunNormalized));
            var cam = eye.Head + eye.Off;
            double air = o.Planet.AtmosphereRadius, high = OverGround(o, cam), storm;
            if (high < 0 && eye.Back > 0) { cam = eye.Head; high = OverGround(o, cam); }     // the game pulls it in front of the ground
            if (high < 0 && eye.Back > 12) high = 0;          // his ship is in a hole: nobody knows whether his camera is
            int aside;
            bool real = Storm(cam, eye.Back + 100, out storm, out aside) && (cam - o.Center).Length() > top;     // up there it is the real weather that shows
            if (!real) storm = 1;
            Vector3D one = cam, two = cam;
            var first = real ? null : Even(o, eye, cam, high, depth, air, v.Kind.Steps[0].Name, out one, out two);
            double wrong = real != v.Real ? 1 : real ? Math.Abs(storm - v.Share) * Weaker(high, air) : Math.Max(Change(v.First, first, one), Change(v.First, first, two));
            double allowed = real ? 0.015 : depth < -1 ? 0.04 : _tick - v.Sent < 60 ? 0.02 : 0.006;

            if (v.On && v.Kind == v.SentKind && Math.Abs(top - v.Top) < (near ? 0.1 : 1) && Math.Abs(shift - v.Shift) < 0.03 &&
                wrong < allowed && aside == v.Aside && Math.Abs(depth - v.Depth) < Fine / 2 && _tick - v.Sent < AgainTicks) return;

            var list = Balls(v.Kind, o.Center, eye.Head, top, depth, shift, storm, Math.Max(Fine, eye.Back + 10));
            v.First = first;
            if (first != null) list.Insert(0, first);
            v.Entries = list.Count;
            v.Top = top; v.Shift = shift; v.Depth = depth; v.Share = storm; v.Real = real; v.Aside = aside; v.SentKind = v.Kind; v.Sent = _tick; v.On = true;
            Lists++; Entries += list.Count;
            Send(v.Who, With(o.Planet.EntityId, list));
        }

        // How far the visible water is from the planet's middle where he is (or next to him); NaN: no sea here, or one he is
        // kept away from by dry land.
        public double Water(WaterEngine.Ocean o, Eye eye)
        {
            double calm = o.Calm(eye.Head, _e.Surface);
            if (!(calm < Reach) || calm < -3000 || o.DryZoneAt(eye.Head) != null) return double.NaN;
            var rel = eye.Head - o.Center;
            double r = rel.Length();
            var dir = rel / r;
            // a mine under dry land. A hole in the sea floor is full of water.
            var ground = o.Planet.GetClosestSurfacePointGlobal(eye.Head);
            if (r < (ground - o.Center).Length() - 2 && o.Calm(ground, _e.Surface) > 0) return double.NaN;

            double drawn = Drawn(dir, o.SeaRadius);
            if (double.IsNaN(drawn))
            {
                var side = Vector3D.CalculatePerpendicularVector(dir);
                var other = Vector3D.Cross(dir, side);
                for (int i = 0; i < 8 && double.IsNaN(drawn); i++)
                {
                    double a = i * Math.PI / 4;
                    drawn = Drawn(Vector3D.Normalize(dir + (side * Math.Cos(a) + other * Math.Sin(a)) * (Around / r)), o.SeaRadius);
                }
                if (double.IsNaN(drawn)) return double.NaN;
            }
            var waves = o.Waves;
            if (waves != null)
            {
                // the moving waves lie over the planet's own water. A swimmer's haze goes up and down with them, for everybody
                // else it starts below the deepest trough.
                double middle = o.SeaRadius + waves.Shift, rise, h = waves.At(o.Id, rel, out rise);
                drawn = Math.Max(drawn, eye.Back <= 0 && Math.Abs(r - middle) < 8 ? middle + h + rise * 0.1 - 0.05 : middle - 0.7 * waves.Highest);
            }
            // a camera behind him looks at a place where the water may lie a little lower
            return drawn - 0.03 - 0.01 * Math.Min(eye.Back, 100);
        }

        private double Drawn(Vector3D dir, double sea)
        {
            return _skin == null ? sea : _skin.At(dir) * _skinSize;
        }

        private static double OverGround(WaterEngine.Ocean o, Vector3D cam)
        {
            return (cam - o.Center).Length() - (o.Planet.GetClosestSurfacePointGlobal(cam) - o.Center).Length();
        }

        // The game shows less of a weather far above the ground and deep inside it.
        public static double Weaker(double overGround, double air)
        {
            if (overGround < 0) { double q = 2 * Math.Min(-overGround, 100) / 100; return 1 - Math.Min(q * q, 1); }
            return 1 - MathHelper.Clamp(overGround * overGround * 0.04 / air - 0.25, 0, 1);
        }

        // What a list has to make up for. In a hole more than 45 m deep the haze gets weaker, from 50 m on the game shows none.
        private static double Needs(double weaker) { return weaker < 0.05 ? 1 : 1 / Math.Max(weaker, 0.2); }

        // How strong such a list is at a place, before the game makes it weaker.
        private static double Shows(MyObjectBuilder_WeatherEffect first, Vector3D cam)
        {
            double part = first == null ? 1 : Vector3D.Distance(cam, first.Position) / first.Radius;
            return part < 1 ? (1 - part * part * part) * first.Intensity : 1;
        }

        // How much a new list would change there.
        private static double Change(MyObjectBuilder_WeatherEffect old, MyObjectBuilder_WeatherEffect now, Vector3D cam)
        {
            double to = Shows(now, cam);
            return Math.Abs(Shows(old, cam) - to) / Math.Max(to, 0.01);
        }

        // The first entry of the list: how strong the haze is around the player. The game weakens every weather high above the
        // ground, and the sea is deep. This is a ball with its middle 6 km above him, and its own fall towards the rim undoes that,
        // on the way up and down. Two places are just right: where his camera is (or right under the surface, when it is in the
        // air), and one further down, where it goes when he turns it. null = the game takes nothing away here.
        private static MyObjectBuilder_WeatherEffect Even(WaterEngine.Ocean o, Eye eye, Vector3D cam, double high, double depth, double air, string name, out Vector3D one, out Vector3D two)
        {
            var up = Vector3D.Normalize(eye.Head - o.Center);
            one = two = cam;
            if (high < 0) return Hole(cam, up, high, 1 + 0.3 * eye.Back, air, name);
            var side = cam - eye.Head;
            double by = Vector3D.Dot(side, up), back = Math.Max(eye.Back, 5), ground = OverGround(o, eye.Head);
            double a = Math.Min(by, depth), b = a - Math.Max(0.6 * (a + back), 3.5);
            double strong = Needs(Weaker(a < by ? Math.Max(ground + a, 0) : high, air)), below = Needs(Weaker(Math.Max(ground + b, 0), air));
            if (strong < 1.0001) return null;
            side -= up * by;
            if (side.LengthSquared() > 1e-6) side.Normalize(); else side = Vector3D.Zero;
            one = a < by ? Place(eye, up, side, a) : cam;
            two = Place(eye, up, side, b);
            // the ball around the middle with strong at the one and below at the other place; its rim stays far below him
            double da = Cube(eye, a), db = Cube(eye, b), rim = Cube(eye, Math.Min(-1.5 * back, b - 50));
            below = MathHelper.Clamp(below, strong * (rim - db) / (rim - da), strong * (1 - 1e-6));
            double q = strong / below, size = (q * db - da) / (q - 1);
            return Ball(name, eye.Head + up * Up, Math.Pow(size, 1 / 3.0), strong / (1 - da / size), up);
        }

        // A camera this much higher than his head (m), as far away as his is.
        private static Vector3D Place(Eye eye, Vector3D up, Vector3D side, double high)
        {
            return eye.Head + up * high + side * Math.Sqrt(Math.Max(eye.Back * eye.Back - high * high, 0));
        }

        // Its distance from the middle of the ball, cubed.
        private static double Cube(Eye eye, double high) { return Math.Pow(Up * Up + eye.Back * eye.Back - 2 * Up * high, 1.5); }

        // In a hole the game shows less of it with every metre down. The middle of the ball is far below him.
        // reach: how far the camera may be from where the server thinks it is, m.
        private static MyObjectBuilder_WeatherEffect Hole(Vector3D cam, Vector3D up, double high, double reach, double air, string name)
        {
            double needs = Needs(Weaker(high, air)), perMeter = (Weaker(high + reach, air) - Weaker(high - reach, air)) / (2 * reach) * needs;
            if (needs < 1.0001 && Math.Abs(perMeter) < 1e-5) return null;
            double size = Math.Min(3 * Part * Part / PartShows / Math.Max(perMeter, 1e-9), 50000);
            return Ball(name, cam - up * (Part * size), size, needs / PartShows, up);
        }

        private static MyObjectBuilder_WeatherEffect Ball(string name, Vector3D middle, double radius, double strong, Vector3D up)
        {
            return new MyObjectBuilder_WeatherEffect
            {
                Weather = name, Position = middle, Radius = (float)radius, Intensity = (float)strong,
                StartPoint = middle + up * 1e7,               // the region that says which weather it is: where nobody ever is
                Velocity = new Vector3D(3e-10, 0, 0), Life = 5000, MaxLife = Forever
            };
        }

        // The lower the sun, the higher up it gets dark. sun: 1 = overhead, 0 = at the horizon. As light, see make_haze.py.
        public static double SunShift(double sun)
        {
            double day = MathHelper.Clamp((sun + 0.06) / 0.5, 0, 1);
            double s = Math.Min(4, -2 * Math.Log(Math.Max(day, 1e-6)));
            return sun < 0 ? s + 2.2 * Math.Log(1 + 0.5 * sun) : s;           // the game itself darkens fog at night
        }

        // The real storms around a place: is it in one, and how strong is that one there? A storm that only passes by later (or did
        // before) shows here too, at no strength at all. With the strength of our list it would show whole, so it is put away (Moved).
        private bool Storm(Vector3D p, double around, out double strength, out int aside)
        {
            bool any = false;
            strength = 0; aside = 0;
            _aside.Clear();
            foreach (var planet in _weather.GetWeatherPlanetData())
            {
                if (planet == null || planet.Weathers == null) continue;
                foreach (var w in planet.Weathers)
                {
                    if (w == null || !(w.Radius > 0)) continue;
                    double d = Vector3D.Distance(p, w.Position) / w.Radius;
                    if (d < 1)
                    {
                        if (!any) strength = (1 - d * d * d) * w.Intensity;
                        any = true;
                        continue;
                    }
                    Vector3D a = w.StartPoint, b = w.EndPoint;
                    double way = a == b ? d * w.Radius : Vector3D.Distance(p, VRage.Utils.MyUtils.GetClosestPointOnLine(ref a, ref b, ref p));
                    if (way >= w.Radius + around) continue;
                    _aside.Add(w);
                    aside = unchecked(aside * 31 + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(w));
                }
            }
            return any;
        }

        // ---------------------------------------------------------------- how clear the water is

        private Kind Wanted(WaterEngine.Ocean o, Eye eye, double depth)
        {
            bool inside = depth > 0 && (eye.Back <= 0 || (eye.Ship <= 0 && eye.Back < 12)) && (Airtight(eye.Head) || _deep.HullKeepsDry(o, eye.Head));
            double see = 50;                                  // a swimmer, m
            if (eye.Ship > 0) see = 1.6 * eye.Ship + 45;      // a pilot has to see his own ship
            if (eye.Back > 0) see = Math.Max(50, 3 * eye.Back + 15);
            double much = S.HazeLook == "light" ? 1.5 : S.HazeLook == "thick" ? 0.67 : 1;
            return Nearest(inside, inside ? 800 : see * 2 * much) ?? Nearest(false, see * 2 * much);
        }

        public Kind Nearest(bool room, double clear)
        {
            Kind best = null;
            double off = double.MaxValue;
            foreach (var k in _kinds)
            {
                double d = Math.Abs(Math.Log(k.Clear / clear));
                if (k.Room == room && d < off) { off = d; best = k; }
            }
            return best;
        }

        // One step from the one towards the other. Between water and a room it changes where both are about as clear.
        public Kind Next(Kind from, Kind to)
        {
            var goal = to;
            if (from.Room != to.Room)
            {
                goal = Nearest(to.Room, from.Clear);
                if (Math.Abs(Math.Log((double)goal.Clear / from.Clear)) < 0.25) return goal;
            }
            Kind best = null;
            foreach (var k in _kinds)
            {
                if (k.Room != from.Room || k.Clear == from.Clear || (k.Clear > from.Clear) != (goal.Clear > from.Clear)) continue;
                if (best == null || Math.Abs(k.Clear - from.Clear) < Math.Abs(best.Clear - from.Clear)) best = k;
            }
            return best ?? goal;
        }

        private bool Airtight(Vector3D p)
        {
            var grids = _e.GridsNow;
            for (int i = 0; i < grids.Length; i++)
            {
                var g = grids[i] as MyCubeGrid;
                if (g == null || g.MarkedForClose || g.Closed || g.PositionComp.WorldAABB.Contains(p) == ContainmentType.Disjoint) continue;
                if (g.IsRoomAtPositionAirtight(g.WorldToGridInteger(p))) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- the list

        // top: how far the water's surface is from the planet's middle. share: how strong, where Even does not reach. fine: within
        // this many metres of the player no step is left out.
        public List<MyObjectBuilder_WeatherEffect> Balls(Kind kind, Vector3D middle, Vector3D at, double top, double depth, double shift, double share, double fine)
        {
            double perMeter = DarkLight / S.HazeDarkMeters, to = double.MaxValue;
            var list = new List<MyObjectBuilder_WeatherEffect>();
            for (int i = kind.Steps.Count - 1; i >= 0; i--)
            {
                double from = (kind.Steps[i].Light - shift) / perMeter;
                bool last = from <= 0 || i == 0;              // the one right under the surface
                bool near = from < depth + fine && to > depth - fine;
                to = from;
                if (!last && i % 4 != 0 && !near) continue;
                list.Add(new MyObjectBuilder_WeatherEffect
                {
                    Weather = kind.Steps[i].Name, Position = at, StartPoint = middle, Radius = (float)(top - Math.Max(from, 0)), Intensity = (float)share,
                    // EndPoint is StartPoint + Velocity * MaxLife / 60: a hundredth of a metre away, so the game measures from there.
                    // In the middle of a long life the game leaves Intensity alone.
                    Velocity = new Vector3D(3e-10, 0, 0), Life = 5000, MaxLife = Forever
                });
                if (last) break;
            }
            return list;
        }

        // A storm that he must not see. It has to stay in his list: when an admin changes the weather, his list goes to the server.
        private static MyObjectBuilder_WeatherEffect Moved(MyObjectBuilder_WeatherEffect w)
        {
            return new MyObjectBuilder_WeatherEffect
            {
                Weather = w.Weather, Position = w.Position, StartPoint = w.StartPoint + Away, Velocity = w.Velocity, Radius = w.Radius, Intensity = w.Intensity,
                Life = w.Life, MaxLife = w.MaxLife, NextLightning = w.NextLightning, NextLightningCharacter = w.NextLightningCharacter, NextLightningGrid = w.NextLightningGrid
            };
        }

        // The haze first, then the real weather.
        private MyObjectBuilder_WeatherPlanetData[] With(long planet, List<MyObjectBuilder_WeatherEffect> haze)
        {
            var ours = new MyObjectBuilder_WeatherPlanetData { PlanetId = planet, Weathers = haze };
            var all = new List<MyObjectBuilder_WeatherPlanetData> { ours };
            foreach (var d in _weather.GetWeatherPlanetData())
            {
                if (d == null) continue;
                if (d.PlanetId != planet) { all.Add(d); continue; }
                ours.NextWeather = d.NextWeather;
                if (d.Weathers == null) continue;
                foreach (var w in d.Weathers) haze.Add(_aside.Contains(w) ? Moved(w) : w);
            }
            return all.ToArray();
        }

        public string StatusText()
        {
            if (_why != null) return "Haze under water: none, " + _why + ".";
            if (_off) return "Haze under water: stopped after " + _faults + " errors (see the Torch log), until the next restart.";
            if (!S.Haze) return "Haze under water: off.";
            int on = 0, under = 0;
            foreach (var v in _viewers.Values) { if (v.On) on++; if (v.On && v.Depth > 0) under++; }
            return "Haze under water: " + S.HazeLook + ", dark from " + S.HazeDarkMeters.ToString("0", CultureInfo.InvariantCulture) + " m down, " +
                   on + (on == 1 ? " player" : " players") + " near the sea, " + under + " under water.";
        }
    }
}
