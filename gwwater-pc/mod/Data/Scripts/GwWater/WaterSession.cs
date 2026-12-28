// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.Utils;
using VRageMath;

namespace GoldensWasteland.Water
{
    // A simple ocean for the GW Wasteland S4 planet (PC version of the planet mod).
    //
    // Things that dip below sea level float back up and water drag slows them down. Ships move with their
    // normal thrusters; there are no new blocks. This is the same logic as the GwWater server plugin that
    // Golden's Wasteland runs, packed as a mod script so it also works in single player and on servers
    // without that plugin.
    //
    // Who does what:
    //  - The server (or the single player game) floats every grid, player and dropped item near the sea.
    //  - Each player's own game also floats the ship they are flying and their own character, so the
    //    pilot sees the same motion the server works out instead of a wobble.
    [MySessionComponentDescriptor(MyUpdateOrder.BeforeSimulation)]
    public class WaterSession : MySessionComponentBase
    {
        public static WaterSession Instance;

        public const ushort NetChannel = 47213;
        private const string SettingsFile = "GwWater.xml";
        private const string SurfaceModel = "Models/GW/GW_SeaSphere.mwm";
        private const float Dt = 1f / 60f;

        public WaterSettings Settings = new WaterSettings();
        public SeaSurface Surface;
        public string SurfaceInfo = "not loaded";

        private bool _isServer, _ready, _broken;
        private int _tick;

        private readonly List<Ocean> _oceans = new List<Ocean>();
        private readonly List<Floater> _grids = new List<Floater>();
        private readonly List<Floater> _items = new List<Floater>();
        private readonly List<IMyPlayer> _players = new List<IMyPlayer>();
        private readonly HashSet<IMyEntity> _scratch = new HashSet<IMyEntity>();
        private readonly Vector3D[] _corners = new Vector3D[8];
        private readonly double[] _cornerDepth = new double[8];

        public int GridsInWater, PlayersInWater, ItemsInWater, Candidates;

        public class Ocean
        {
            public MyPlanet Planet;
            public Vector3D Center;
            public double SeaRadius;
            public string Name;

            // Signed height of a point above the water (negative = under water), on the same flat
            // triangles the players see. Also gives the local water plane.
            public double Height(Vector3D p, SeaSurface surface, out Vector3D normal, out double planeOffset)
            {
                var rel = p - Center;
                double r = rel.Length();
                if (surface == null || r < 1)
                {
                    normal = r < 1 ? Vector3D.Up : rel / r;
                    planeOffset = SeaRadius;
                    return r - SeaRadius;
                }
                int hint = -1;
                double d;
                surface.PlaneAt(rel / r, ref hint, out normal, out d);
                planeOffset = d * SeaRadius;
                return Vector3D.Dot(normal, rel) - planeOffset;
            }
        }

        private struct Floater
        {
            public IMyEntity Entity;
            public Ocean Ocean;
        }

        // ---------------------------------------------------------------- life cycle

        public override void LoadData()
        {
            Instance = this;
            _isServer = MyAPIGateway.Multiplayer == null || MyAPIGateway.Multiplayer.IsServer;
            MyAPIGateway.Multiplayer.RegisterSecureMessageHandler(NetChannel, OnNetMessage);
            if (!MyAPIGateway.Utilities.IsDedicated)
                MyAPIGateway.Utilities.MessageEnteredSender += OnChat;
        }

        public override void BeforeStart()
        {
            if (_isServer) LoadSettings();
            else SendToServer('R', "");
            LoadSurface();
            _ready = true;
            MyLog.Default.WriteLineAndConsole("GwWater (mod): ready. Sea level " + Settings.SeaLevelMeters + " m, surface " + SurfaceInfo + (_isServer ? ", server" : ", client") + ".");
        }

        protected override void UnloadData()
        {
            _ready = false;
            if (MyAPIGateway.Multiplayer != null)
                MyAPIGateway.Multiplayer.UnregisterSecureMessageHandler(NetChannel, OnNetMessage);
            if (MyAPIGateway.Utilities != null)
                MyAPIGateway.Utilities.MessageEnteredSender -= OnChat;
            _oceans.Clear(); _grids.Clear(); _items.Clear();
            Instance = null;
        }

        private void LoadSurface()
        {
            Surface = null;
            if (!Settings.MatchVisibleSurface) { SurfaceInfo = "perfect sphere"; return; }
            try
            {
                if (ModContext == null || ModContext.ModItem.Name == null || !MyAPIGateway.Utilities.FileExistsInModLocation(SurfaceModel, ModContext.ModItem))
                {
                    SurfaceInfo = "perfect sphere (" + SurfaceModel + " not found)";
                    return;
                }
                byte[] data;
                using (var reader = MyAPIGateway.Utilities.ReadBinaryFileInModLocation(SurfaceModel, ModContext.ModItem))
                {
                    var chunks = new List<byte[]>();
                    int total = 0;
                    while (true)
                    {
                        var chunk = reader.ReadBytes(65536);
                        if (chunk.Length == 0) break;
                        chunks.Add(chunk); total += chunk.Length;
                        if (total > 64 * 1024 * 1024) throw new Exception("model file too big");
                    }
                    data = new byte[total];
                    int at = 0;
                    foreach (var c in chunks) { Array.Copy(c, 0, data, at, c.Length); at += c.Length; }
                }
                Surface = SeaSurface.FromMwm(data);
                SurfaceInfo = SurfaceModel + " (" + Surface.TriangleCount + " triangles)";
            }
            catch (Exception e)
            {
                Surface = null;
                SurfaceInfo = "perfect sphere (could not read " + SurfaceModel + ")";
                MyLog.Default.WriteLineAndConsole("GwWater (mod): could not read the water surface model: " + e.Message);
            }
        }

        // ---------------------------------------------------------------- settings

        private void LoadSettings()
        {
            try
            {
                if (MyAPIGateway.Utilities.FileExistsInWorldStorage(SettingsFile, typeof(WaterSession)))
                {
                    string xml;
                    using (var r = MyAPIGateway.Utilities.ReadFileInWorldStorage(SettingsFile, typeof(WaterSession)))
                        xml = r.ReadToEnd();
                    Settings = MyAPIGateway.Utilities.SerializeFromXML<WaterSettings>(xml) ?? new WaterSettings();
                }
            }
            catch (Exception e)
            {
                MyLog.Default.WriteLineAndConsole("GwWater (mod): settings file unreadable, using defaults: " + e.Message);
                Settings = new WaterSettings();
            }
            Settings.Clamp();
            SaveSettings();
        }

        private void SaveSettings()
        {
            try
            {
                using (var w = MyAPIGateway.Utilities.WriteFileInWorldStorage(SettingsFile, typeof(WaterSession)))
                    w.Write(MyAPIGateway.Utilities.SerializeToXML(Settings));
            }
            catch (Exception e)
            {
                MyLog.Default.WriteLineAndConsole("GwWater (mod): could not save settings: " + e.Message);
            }
        }

        // Server: after a change, save and tell every client so their prediction matches.
        private void SettingsChanged(bool surfaceToo)
        {
            Settings.Clamp();
            SaveSettings();
            if (surfaceToo) LoadSurface();
            _oceans.Clear();
            _tick = 0;
            if (MyAPIGateway.Multiplayer.MultiplayerActive)
                MyAPIGateway.Multiplayer.SendMessageToOthers(NetChannel, Pack('S', MyAPIGateway.Utilities.SerializeToXML(Settings)));
        }

        // ---------------------------------------------------------------- update (game thread, 60 per second)

        public override void UpdateBeforeSimulation()
        {
            if (!_ready || _broken || !Settings.Enabled || MyAPIGateway.Session == null) return;
            try
            {
                if (_tick++ % Settings.ScanIntervalTicks == 0) Scan();
                if (_oceans.Count == 0) return;

                int g = 0, it = 0;
                for (int i = 0; i < _grids.Count; i++)
                    if (FloatGrid((IMyCubeGrid)_grids[i].Entity, _grids[i].Ocean)) g++;
                if (Settings.FloatItems)
                    for (int i = 0; i < _items.Count; i++)
                        if (FloatSimple(_items[i].Entity, _items[i].Ocean, 0.5, Settings.Buoyancy, Settings.LinearDrag * 2, Dt)) it++;
                GridsInWater = g; ItemsInWater = it;

                if (Settings.FloatPlayers && _tick % 2 == 0) FloatPlayers();
            }
            catch (Exception e)
            {
                _broken = true;
                MyLog.Default.WriteLineAndConsole("GwWater (mod): update failed, water switched off for this session: " + e);
                if (!MyAPIGateway.Utilities.IsDedicated)
                    MyAPIGateway.Utilities.ShowMessage("GwWater", "Water script error, water is off until the world is reloaded. Details are in the game log.");
            }
        }

        // ---------------------------------------------------------------- finding what is near the water

        private void FindOceans()
        {
            _oceans.Clear();
            _scratch.Clear();
            MyAPIGateway.Entities.GetEntities(_scratch, e => e is MyPlanet);
            foreach (var e in _scratch)
            {
                var planet = e as MyPlanet;
                if (planet == null || planet.MarkedForClose || planet.Generator == null) continue;
                var sub = planet.Generator.Id.SubtypeName;
                if (Settings.Planets.Count > 0 && !Settings.Planets.Contains(sub)) continue;
                _oceans.Add(new Ocean
                {
                    Planet = planet,
                    Center = planet.PositionComp.GetPosition(),
                    SeaRadius = planet.AverageRadius + Settings.SeaLevelMeters,
                    Name = sub
                });
            }
            _scratch.Clear();
        }

        public void Scan()
        {
            FindOceans();
            _grids.Clear(); _items.Clear();
            if (_oceans.Count == 0) { Candidates = 0; return; }

            if (_isServer)
            {
                MyAPIGateway.Entities.GetEntities(_scratch, e =>
                {
                    if (e == null || e.MarkedForClose || e.Physics == null || !e.Physics.Enabled) return false;
                    var grid = e as IMyCubeGrid;
                    bool item = e is IMyFloatingObject;
                    if (grid == null && !item) return false;
                    if (grid != null && grid.IsStatic) return false;
                    var ocean = NearOcean(e, 150);
                    if (ocean == null) return false;
                    if (grid != null) _grids.Add(new Floater { Entity = e, Ocean = ocean });
                    else _items.Add(new Floater { Entity = e, Ocean = ocean });
                    return false;
                });
            }
            else
            {
                // A client only predicts the ship its player is flying; the server moves everything else.
                var grid = ControlledGrid();
                if (grid != null && grid.Physics != null && !grid.IsStatic)
                {
                    var ocean = NearOcean(grid, 150);
                    if (ocean != null) _grids.Add(new Floater { Entity = grid, Ocean = ocean });
                }
            }
            Candidates = _grids.Count + _items.Count;
        }

        private static IMyCubeGrid ControlledGrid()
        {
            var ctrl = MyAPIGateway.Session.ControlledObject;
            if (ctrl == null || ctrl.Entity == null) return null;
            var block = ctrl.Entity as IMyCubeBlock;
            return block != null ? block.CubeGrid : null;
        }

        private Ocean NearOcean(IMyEntity e, double margin)
        {
            var vol = e.WorldVolume;
            for (int i = 0; i < _oceans.Count; i++)
            {
                var o = _oceans[i];
                double d = (vol.Center - o.Center).Length();
                if (d - vol.Radius < o.SeaRadius * 1.001 + margin && d > o.SeaRadius - 3000) return o;
            }
            return null;
        }

        public Ocean OceanAt(Vector3D pos)
        {
            Ocean best = null; double bestD = double.MaxValue;
            foreach (var o in _oceans)
            {
                double d = Math.Abs((pos - o.Center).Length() - o.SeaRadius);
                if (d < bestD) { bestD = d; best = o; }
            }
            return best;
        }

        // ---------------------------------------------------------------- grids

        private bool FloatGrid(IMyCubeGrid grid, Ocean o)
        {
            if (grid.MarkedForClose || grid.Physics == null || grid.IsStatic || !grid.Physics.Enabled) return false;
            var phys = grid.Physics;
            var vol = grid.WorldVolume;
            if ((vol.Center - o.Center).Length() - vol.Radius > o.SeaRadius * 1.001) return false; // all of it above water

            float mass = phys.Mass;
            if (mass <= 0) return false;
            if (Settings.MaxFloatingMassKg > 0 && mass > Settings.MaxFloatingMassKg) return false;

            // the water plane under the grid, then how deep each of the 8 corners of the grid's box is
            Vector3D com = phys.CenterOfMassWorld;
            Vector3D plane; double planeOffset;
            o.Height(com, Surface, out plane, out planeOffset);
            var box = grid.LocalAABB;
            var wm = grid.WorldMatrix;
            double dMin = double.MaxValue, dMax = double.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var local = new Vector3D((i & 1) == 0 ? box.Min.X : box.Max.X,
                                         (i & 2) == 0 ? box.Min.Y : box.Max.Y,
                                         (i & 4) == 0 ? box.Min.Z : box.Max.Z);
                Vector3D w = Vector3D.Transform(local, wm);
                _corners[i] = w;
                double depth = planeOffset - Vector3D.Dot(plane, w - o.Center); // + = under water
                _cornerDepth[i] = depth;
                if (depth < dMin) dMin = depth;
                if (depth > dMax) dMax = depth;
            }
            double height = Math.Max(dMax - dMin, Settings.MinGridHeight);
            double sub = MathHelper.Clamp(dMax / height, 0, 1);
            if (sub <= 0) return false;

            float interference;
            Vector3 gravity = MyAPIGateway.Physics.CalculateNaturalGravityAt(com, out interference);
            float g = gravity.Length();
            Vector3 up = g > 0.01f ? -gravity / g : (Vector3)Vector3D.Normalize(com - o.Center);
            if (g < 0.01f) g = 9.81f;

            // lift
            float lift = (float)(mass * g * Settings.Buoyancy * sub);
            float spread = (float)MathHelper.Clamp(Settings.SelfRighting, 0, 1);
            if (spread < 1)
                phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, up * lift * (1 - spread), com, null);
            if (spread > 0)
            {
                double wSum = 0;
                for (int i = 0; i < 8; i++) wSum += MathHelper.Clamp(_cornerDepth[i] / height, 0, 1);
                if (wSum > 1e-6)
                    for (int i = 0; i < 8; i++)
                    {
                        double w = MathHelper.Clamp(_cornerDepth[i] / height, 0, 1);
                        if (w <= 0) continue;
                        phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, up * (float)(lift * spread * w / wSum), _corners[i], null);
                    }
            }

            // water drag: slows the grid down, more the faster it goes
            Vector3 v = phys.LinearVelocity;
            float speed = v.Length();
            if (speed > 0.01f)
            {
                float k = (float)Math.Min(0.5, (Settings.LinearDrag + Settings.QuadraticDrag * speed) * sub * Dt);
                float vert = Vector3.Dot(v, up);
                float kv = (float)Math.Min(0.5, Settings.VerticalDrag * sub * Dt);
                Vector3 dv = -v * k - up * vert * kv;
                phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, dv * (mass / Dt), com, null);
            }
            Vector3 av = phys.AngularVelocity;
            if (av.LengthSquared() > 1e-6f)
                phys.AngularVelocity = av * (float)(1 - Math.Min(0.5, Settings.AngularDrag * sub * Dt));
            return true;
        }

        // ---------------------------------------------------------------- small things: items, players

        // Pushes a small entity up and slows it down by changing its speed directly. halfHeight in metres.
        private bool FloatSimple(IMyEntity e, Ocean o, double halfHeight, double buoyancy, double drag, float step)
        {
            if (e.MarkedForClose || e.Physics == null || !e.Physics.Enabled) return false;
            Vector3D pos = e.WorldAABB.Center;
            Vector3D n; double off;
            double h = o.Height(pos, Surface, out n, out off);
            double sub = MathHelper.Clamp((halfHeight - h) / (2 * halfHeight), 0, 1);
            if (sub <= 0) return false;
            float interference;
            Vector3 gravity = MyAPIGateway.Physics.CalculateNaturalGravityAt(pos, out interference);
            float g = gravity.Length();
            if (g < 0.01f) return false;
            Vector3 up = -gravity / g;
            Vector3 v = e.Physics.LinearVelocity;
            v += up * (float)(g * buoyancy * sub * step);
            v *= (float)(1 - Math.Min(0.5, drag * sub * step));
            e.Physics.LinearVelocity = v;
            return true;
        }

        private void FloatPlayers()
        {
            int n = 0;
            if (_isServer)
            {
                _players.Clear();
                MyAPIGateway.Players.GetPlayers(_players);
                foreach (var player in _players)
                    if (FloatCharacter(player.Character)) n++;
                _players.Clear();
            }
            else if (MyAPIGateway.Session.Player != null && FloatCharacter(MyAPIGateway.Session.Player.Character)) n++;
            PlayersInWater = n;
        }

        private bool FloatCharacter(IMyCharacter c)
        {
            if (c == null || c.IsDead || c.MarkedForClose || c.Parent != null || c.Physics == null) return false;
            var o = OceanAt(c.GetPosition());
            return o != null && FloatSimple(c, o, 0.9, Settings.PlayerBuoyancy, Settings.PlayerDrag, Dt * 2);
        }

        // Height of a point above (+) or below (-) sea level, or NaN when no ocean planet is near.
        public double HeightAboveSea(Vector3D pos, out string planet)
        {
            if (_oceans.Count == 0) FindOceans();
            var o = OceanAt(pos);
            planet = o == null ? null : o.Name;
            if (o == null) return double.NaN;
            Vector3D n; double off;
            return o.Height(pos, Surface, out n, out off);
        }

        // ---------------------------------------------------------------- chat commands

        private void OnChat(ulong sender, string text, ref bool sendToOthers)
        {
            if (text == null) return;
            var t = text.Trim();
            if (!(t.Equals("/water", StringComparison.OrdinalIgnoreCase) || t.StartsWith("/water ", StringComparison.OrdinalIgnoreCase))) return;
            sendToOthers = false;
            var args = t.Length > 6 ? t.Substring(6).Trim() : "";
            string first = args.Split(' ')[0].ToLowerInvariant();

            if (first == "" || first == "here") { Reply(HereText()); return; }
            if (first == "help") { Reply(HelpText()); return; }
            if (first == "status" && _isServer) { Reply(StatusText()); return; }

            if (_isServer)
            {
                ulong me = MyAPIGateway.Session.Player != null ? MyAPIGateway.Session.Player.SteamUserId : 0;
                Reply(RunAdminCommand(args, me, true));
            }
            else SendToServer('C', args);
        }

        private string HereText()
        {
            var me = MyAPIGateway.Session.Player != null ? MyAPIGateway.Session.Player.Character : null;
            if (me == null) return "Spawn in first.";
            string planet;
            double h = HeightAboveSea(me.GetPosition(), out planet);
            if (double.IsNaN(h)) return "No ocean planet here.";
            if (Math.Abs(h) > 50000) return "You are far from the sea of " + planet + ".";
            return h >= 0 ? string.Format("{0:0.0} m above sea level ({1}).", h, planet)
                          : string.Format("{0:0.0} m under water ({1}).", -h, planet);
        }

        private static string HelpText()
        {
            return "/water - how high above (or deep under) the sea you are\n" +
                   "/water status - what is floating\n" +
                   "Admins: /water on|off, /water sealevel <m>, /water set <name> <value>, /water set (list), /water reload";
        }

        private string StatusText()
        {
            return string.Format("Water {0}. Oceans: {1}. Floating now: {2} grids, {3} players, {4} items ({5} near the sea). Surface: {6}.",
                Settings.Enabled ? (_broken ? "ON but stopped by an error" : "ON") : "OFF",
                _oceans.Count == 0 ? "none" : string.Join(", ", _oceans.ConvertAll(o => o.Name)),
                GridsInWater, PlayersInWater, ItemsInWater, Candidates, SurfaceInfo);
        }

        // Server side. local = typed on this machine (single player or the host).
        private string RunAdminCommand(string args, ulong sender, bool local)
        {
            bool admin = (local && !MyAPIGateway.Multiplayer.MultiplayerActive) ||
                         (sender != 0 && MyAPIGateway.Session.GetUserPromoteLevel(sender) >= MyPromoteLevel.Admin) ||
                         (local && MyAPIGateway.Session.OnlineMode == MyOnlineModeEnum.OFFLINE);
            var parts = args.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string cmd = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";
            if (cmd == "status") return StatusText();
            if (!admin) return "Only admins can change the water.";

            switch (cmd)
            {
                case "on": Settings.Enabled = true; _broken = false; SettingsChanged(false); return "Water is ON.";
                case "off": Settings.Enabled = false; SettingsChanged(false); return "Water is OFF.";
                case "reload": LoadSettings(); SettingsChanged(true); _broken = false; return "Settings reloaded. " + StatusText();
                case "sealevel":
                    double m;
                    if (parts.Length < 2 || !double.TryParse(parts[1], out m)) return "Sea level is " + Settings.SeaLevelMeters + " m. Use /water sealevel <metres>.";
                    Settings.SeaLevelMeters = m; SettingsChanged(false);
                    return "Sea level set to " + m + " m. The visible water layer does not move with it.";
                case "set":
                    if (parts.Length < 3) return ListSettings();
                    string err = SetValue(parts[1], parts[2]);
                    if (err != null) return err;
                    SettingsChanged(parts[1].Equals("MatchVisibleSurface", StringComparison.OrdinalIgnoreCase));
                    return parts[1] + " = " + parts[2];
                default:
                    return HelpText();
            }
        }

        private string ListSettings()
        {
            var s = Settings;
            return "Buoyancy " + s.Buoyancy + ", SelfRighting " + s.SelfRighting + ", LinearDrag " + s.LinearDrag +
                   ", QuadraticDrag " + s.QuadraticDrag + ", VerticalDrag " + s.VerticalDrag + ", AngularDrag " + s.AngularDrag +
                   ", MinGridHeight " + s.MinGridHeight + ", MaxFloatingMassKg " + s.MaxFloatingMassKg +
                   ", FloatPlayers " + s.FloatPlayers + ", PlayerBuoyancy " + s.PlayerBuoyancy + ", PlayerDrag " + s.PlayerDrag +
                   ", FloatItems " + s.FloatItems + ", MatchVisibleSurface " + s.MatchVisibleSurface +
                   ", ScanIntervalTicks " + s.ScanIntervalTicks + ", Planets " + (s.Planets.Count == 0 ? "(all)" : string.Join(",", s.Planets));
        }

        // Mod scripts can't use reflection, so each setting is listed by hand.
        private string SetValue(string name, string value)
        {
            double d; bool b; int i;
            bool isD = double.TryParse(value, out d), isB = bool.TryParse(value, out b), isI = int.TryParse(value, out i);
            var s = Settings;
            switch (name.ToLowerInvariant())
            {
                case "buoyancy": if (!isD) break; s.Buoyancy = d; return null;
                case "selfrighting": if (!isD) break; s.SelfRighting = d; return null;
                case "lineardrag": if (!isD) break; s.LinearDrag = d; return null;
                case "quadraticdrag": if (!isD) break; s.QuadraticDrag = d; return null;
                case "verticaldrag": if (!isD) break; s.VerticalDrag = d; return null;
                case "angulardrag": if (!isD) break; s.AngularDrag = d; return null;
                case "mingridheight": if (!isD) break; s.MinGridHeight = d; return null;
                case "maxfloatingmasskg": if (!isD) break; s.MaxFloatingMassKg = d; return null;
                case "sealevelmeters": if (!isD) break; s.SeaLevelMeters = d; return null;
                case "playerbuoyancy": if (!isD) break; s.PlayerBuoyancy = d; return null;
                case "playerdrag": if (!isD) break; s.PlayerDrag = d; return null;
                case "floatplayers": if (!isB) break; s.FloatPlayers = b; return null;
                case "floatitems": if (!isB) break; s.FloatItems = b; return null;
                case "matchvisiblesurface": if (!isB) break; s.MatchVisibleSurface = b; return null;
                case "enabled": if (!isB) break; s.Enabled = b; return null;
                case "scanintervalticks": if (!isI) break; s.ScanIntervalTicks = i; return null;
                case "planets":
                    s.Planets = value == "*" ? new List<string>() : new List<string>(value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    return null;
                default: return "Unknown setting " + name + ". " + ListSettings();
            }
            return "Bad value for " + name + ": " + value;
        }

        private static void Reply(string text)
        {
            MyAPIGateway.Utilities.ShowMessage("GwWater", text);
        }

        // ---------------------------------------------------------------- network
        // Messages: one type letter + UTF-8 text.
        //   R  client -> server  "send me the settings"
        //   S  server -> client  settings XML
        //   C  client -> server  admin command text
        //   T  server -> client  reply text to show in chat

        private static byte[] Pack(char type, string text)
        {
            return Encoding.UTF8.GetBytes(type + text);
        }

        private void SendToServer(char type, string text)
        {
            MyAPIGateway.Multiplayer.SendMessageToServer(NetChannel, Pack(type, text));
        }

        private void OnNetMessage(ushort channel, byte[] data, ulong sender, bool fromServer)
        {
            try
            {
                if (data == null || data.Length == 0) return;
                var msg = Encoding.UTF8.GetString(data);
                char type = msg[0];
                var text = msg.Substring(1);
                if (_isServer)
                {
                    if (type == 'R')
                        MyAPIGateway.Multiplayer.SendMessageTo(NetChannel, Pack('S', MyAPIGateway.Utilities.SerializeToXML(Settings)), sender);
                    else if (type == 'C')
                        MyAPIGateway.Multiplayer.SendMessageTo(NetChannel, Pack('T', RunAdminCommand(text, sender, false)), sender);
                }
                else if (fromServer)
                {
                    if (type == 'S')
                    {
                        bool surfaceBefore = Settings.MatchVisibleSurface;
                        Settings = MyAPIGateway.Utilities.SerializeFromXML<WaterSettings>(text) ?? new WaterSettings();
                        Settings.Clamp();
                        if (_ready && surfaceBefore != Settings.MatchVisibleSurface) LoadSurface();
                        _oceans.Clear();
                    }
                    else if (type == 'T') Reply(text);
                }
            }
            catch (Exception e)
            {
                MyLog.Default.WriteLineAndConsole("GwWater (mod): bad network message: " + e.Message);
            }
        }
    }
}
