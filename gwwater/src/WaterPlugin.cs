using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Planet;
using Sandbox.Game.GameSystems;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRageMath;

namespace GwWater
{
    // A simple ocean for planets. Server-side only: grids, players and dropped items that dip below sea level
    // get pushed up (they float) and slowed down by water drag. Ships move with their normal thrusters.
    // The server is in charge of physics, so this works for Xbox players with no client mod.
    public class WaterPlugin : TorchPluginBase
    {
        public static WaterPlugin Instance;
        public WaterConfig Config = new WaterConfig();

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private const float Dt = 1f / 60f;

        private string _cfgPath;
        private bool _loaded;
        private int _tick;

        private readonly List<Ocean> _oceans = new List<Ocean>();
        private readonly List<Floater> _grids = new List<Floater>();
        private readonly List<Floater> _items = new List<Floater>();
        private readonly Vector3D[] _corners = new Vector3D[8];
        private readonly double[] _cornerR = new double[8];

        // stats for !water status
        public int GridsInWater, PlayersInWater, ItemsInWater, Candidates;
        private readonly Stopwatch _watch = new Stopwatch();
        private double _msSum; private int _msCount;
        public double AvgMs;

        public class Ocean
        {
            public MyPlanet Planet;
            public Vector3D Center;
            public double SeaRadius;
            public string Name;
        }

        private struct Floater
        {
            public MyEntity Entity;
            public Ocean Ocean;
        }

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwWater.json");
            LoadConfig();
            var sessions = torch.Managers.GetManager<ITorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwWater loaded. Sea level " + Config.SeaLevelMeters + " m on " + (Config.Planets.Count == 0 ? "all planets" : string.Join(", ", Config.Planets)) + ".");
        }

        public void LoadConfig()
        {
            if (File.Exists(_cfgPath))
            {
                try { Config = JsonConvert.DeserializeObject<WaterConfig>(File.ReadAllText(_cfgPath)) ?? new WaterConfig(); }
                catch (Exception e) { Log.Warn(e, "GwWater config unreadable, using defaults."); Config = new WaterConfig(); }
            }
            SaveConfig();
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwWater could not save its config."); }
        }

        private void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded) { _loaded = true; _tick = 0; }
            else if (state == TorchSessionState.Unloading)
            {
                _loaded = false;
                _oceans.Clear(); _grids.Clear(); _items.Clear();
            }
        }

        // Game thread, every tick (60 per second).
        public override void Update()
        {
            if (!_loaded || MySession.Static == null || !Config.Enabled) return;
            _watch.Restart();
            try
            {
                if (_tick++ % Math.Max(1, Config.ScanIntervalTicks) == 0) Scan();
                if (_oceans.Count == 0) return;

                int g = 0, it = 0;
                for (int i = 0; i < _grids.Count; i++)
                    if (FloatGrid((MyCubeGrid)_grids[i].Entity, _grids[i].Ocean)) g++;
                if (Config.FloatItems)
                    for (int i = 0; i < _items.Count; i++)
                        if (FloatSimple(_items[i].Entity, _items[i].Ocean, 0.5, Config.Buoyancy, Config.LinearDrag * 2)) it++;
                GridsInWater = g; ItemsInWater = it;

                if (Config.FloatPlayers && _tick % 2 == 0) FloatPlayers();
            }
            catch (Exception e)
            {
                Log.Error(e, "GwWater update failed; switching the water off until !water on.");
                Config.Enabled = false;
            }
            finally
            {
                _watch.Stop();
                _msSum += _watch.Elapsed.TotalMilliseconds;
                if (++_msCount >= 300) { AvgMs = _msSum / _msCount; _msSum = 0; _msCount = 0; }
            }
        }

        // ---------------------------------------------------------------- finding what is near the water

        public void Scan()
        {
            _oceans.Clear();
            foreach (var planet in MyPlanets.GetPlanets())
            {
                if (planet == null || planet.MarkedForClose || planet.Generator == null) continue;
                var sub = planet.Generator.Id.SubtypeName;
                if (Config.Planets.Count > 0 && !Config.Planets.Contains(sub)) continue;
                _oceans.Add(new Ocean
                {
                    Planet = planet,
                    Center = planet.PositionComp.GetPosition(),
                    SeaRadius = planet.AverageRadius + Config.SeaLevelMeters,
                    Name = sub
                });
            }

            _grids.Clear(); _items.Clear();
            if (_oceans.Count == 0) { Candidates = 0; return; }
            foreach (var e in MyEntities.GetEntities())
            {
                if (e == null || e.MarkedForClose || e.Physics == null || !e.Physics.Enabled) continue;
                var grid = e as MyCubeGrid;
                bool item = e is MyFloatingObject;
                if (grid == null && !item) continue;
                if (grid != null && (grid.IsStatic || grid.IsPreview)) continue;
                var ocean = NearOcean(e, 150);
                if (ocean == null) continue;
                if (grid != null) _grids.Add(new Floater { Entity = e, Ocean = ocean });
                else _items.Add(new Floater { Entity = e, Ocean = ocean });
            }
            Candidates = _grids.Count + _items.Count;
        }

        // The ocean whose surface the entity is below (or within margin metres of).
        private Ocean NearOcean(MyEntity e, double margin)
        {
            var vol = e.PositionComp.WorldVolume;
            for (int i = 0; i < _oceans.Count; i++)
            {
                var o = _oceans[i];
                double d = (vol.Center - o.Center).Length();
                if (d - vol.Radius < o.SeaRadius + margin && d > o.SeaRadius - 3000) return o;
            }
            return null;
        }

        public Ocean OceanAt(Vector3D pos)
        {
            Ocean best = null; double bestD = double.MaxValue;
            foreach (var o in _oceans)
            {
                double d = (pos - o.Center).Length() - o.SeaRadius;
                if (Math.Abs(d) < bestD) { bestD = Math.Abs(d); best = o; }
            }
            return best;
        }

        // ---------------------------------------------------------------- grids

        private bool FloatGrid(MyCubeGrid grid, Ocean o)
        {
            if (grid.MarkedForClose || grid.Physics == null || grid.IsStatic || !grid.Physics.Enabled) return false;
            var phys = grid.Physics;
            var vol = grid.PositionComp.WorldVolume;
            if ((vol.Center - o.Center).Length() - vol.Radius > o.SeaRadius) return false; // all of it above water

            float mass = phys.Mass;
            if (mass <= 0) return false;
            if (Config.MaxFloatingMassKg > 0 && mass > Config.MaxFloatingMassKg) return false;

            // the 8 corners of the grid's box, and how far each is from the planet centre
            var box = grid.PositionComp.LocalAABB;
            var wm = grid.PositionComp.WorldMatrixRef;
            double rMin = double.MaxValue, rMax = double.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var local = new Vector3D((i & 1) == 0 ? box.Min.X : box.Max.X,
                                         (i & 2) == 0 ? box.Min.Y : box.Max.Y,
                                         (i & 4) == 0 ? box.Min.Z : box.Max.Z);
                Vector3D w;
                Vector3D.Transform(ref local, ref wm, out w);
                _corners[i] = w;
                double r = (w - o.Center).Length();
                _cornerR[i] = r;
                if (r < rMin) rMin = r;
                if (r > rMax) rMax = r;
            }
            double height = Math.Max(rMax - rMin, Config.MinGridHeight);
            double sub = MathHelper.Clamp((o.SeaRadius - rMin) / height, 0, 1);
            if (sub <= 0) return false;

            Vector3D com = phys.CenterOfMassWorld;
            Vector3 gravity = MyGravityProviderSystem.CalculateNaturalGravityInPoint(com);
            float g = gravity.Length();
            Vector3 up = g > 0.01f ? -gravity / g : (Vector3)Vector3D.Normalize(com - o.Center);
            if (g < 0.01f) g = 9.81f;

            // lift
            float lift = (float)(mass * g * Config.Buoyancy * sub);
            float spread = (float)MathHelper.Clamp(Config.SelfRighting, 0, 1);
            if (spread < 1)
                phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, up * lift * (1 - spread), com, null);
            if (spread > 0)
            {
                double wSum = 0;
                for (int i = 0; i < 8; i++) wSum += MathHelper.Clamp((o.SeaRadius - _cornerR[i]) / height, 0, 1);
                if (wSum > 1e-6)
                    for (int i = 0; i < 8; i++)
                    {
                        double w = MathHelper.Clamp((o.SeaRadius - _cornerR[i]) / height, 0, 1);
                        if (w <= 0) continue;
                        phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, up * (float)(lift * spread * w / wSum), _corners[i], null);
                    }
            }

            // water drag: slows the grid down, more the faster it goes
            Vector3 v = phys.LinearVelocity;
            float speed = v.Length();
            if (speed > 0.01f)
            {
                float k = (float)Math.Min(0.5, (Config.LinearDrag + Config.QuadraticDrag * speed) * sub * Dt);
                float vert = Vector3.Dot(v, up);
                float kv = (float)Math.Min(0.5, Config.VerticalDrag * sub * Dt);
                Vector3 dv = -v * k - up * vert * kv;
                phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, dv * (mass / Dt), com, null);
            }
            Vector3 av = phys.AngularVelocity;
            if (av.LengthSquared() > 1e-6f)
                phys.AngularVelocity = av * (float)(1 - Math.Min(0.5, Config.AngularDrag * sub * Dt));
            return true;
        }

        // ---------------------------------------------------------------- small things: items, players

        // Pushes a small entity up and slows it down by changing its speed directly. halfHeight in metres.
        private bool FloatSimple(MyEntity e, Ocean o, double halfHeight, double buoyancy, double drag)
        {
            if (e.MarkedForClose || e.Physics == null || !e.Physics.Enabled) return false;
            Vector3D pos = e.PositionComp.WorldAABB.Center;
            double r = (pos - o.Center).Length();
            double sub = MathHelper.Clamp((o.SeaRadius - (r - halfHeight)) / (2 * halfHeight), 0, 1);
            if (sub <= 0) return false;
            Vector3 gravity = MyGravityProviderSystem.CalculateNaturalGravityInPoint(pos);
            float g = gravity.Length();
            if (g < 0.01f) return false;
            Vector3 up = -gravity / g;
            float step = Dt * 2; // called every other tick for players; items use the same small step
            Vector3 v = e.Physics.LinearVelocity;
            v += up * (float)(g * buoyancy * sub * step);
            v *= (float)(1 - Math.Min(0.5, drag * sub * step));
            e.Physics.LinearVelocity = v;
            return true;
        }

        private int _hydrogenTimer;

        private void FloatPlayers()
        {
            int n = 0;
            bool topUp = Config.TopUpHydrogenInWater && (++_hydrogenTimer % 60 == 0); // about every 2 s
            foreach (var player in MySession.Static.Players.GetOnlinePlayers())
            {
                var c = player.Character;
                if (c == null || c.IsDead || c.MarkedForClose || c.Parent != null || c.Physics == null) continue;
                var o = OceanAt(c.PositionComp.GetPosition());
                if (o == null) continue;
                if (FloatSimple(c, o, 0.9, Config.PlayerBuoyancy, Config.PlayerDrag))
                {
                    n++;
                    if (topUp) MyVisualScriptLogicProvider.SetPlayersHydrogenLevel(player.Identity.IdentityId, 1f);
                }
            }
            PlayersInWater = n;
        }

        // Height of a point above (+) or below (-) sea level, or NaN when no ocean planet is near.
        public double HeightAboveSea(Vector3D pos, out string planet)
        {
            if (_oceans.Count == 0) Scan();
            var o = OceanAt(pos);
            planet = o == null ? null : o.Name;
            return o == null ? double.NaN : (pos - o.Center).Length() - o.SeaRadius;
        }
    }
}
