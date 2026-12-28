// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using VRage.Game;
using VRageMath;

namespace GwPerfMonitor
{
    // GwPerfMonitor only READS the world. It never changes, switches or deletes anything.
    public class PerfConfig
    {
        // Seconds per summary row in perf-YYYY-MM-DD.csv.
        public int SampleSeconds = 60;

        // Minutes between full grid lists (grids-YYYY-MM-DD.csv). 0 = off.
        public int CensusMinutes = 60;

        // Grids read per game tick during a grid list, so it never causes a hitch.
        public int CensusGridsPerTick = 20;

        // Days of CSV files kept in Instance/GwPerfMonitor/data. Older files in that folder are removed.
        public int KeepDays = 14;

        // Discord webhook for lag alerts. Empty = no alerts.
        public string WebhookUrl = "";
        public double AlertSimSpeed = 0.7;
        public int AlertMinutes = 3;
        public int AlertCooldownMinutes = 30;

        // Optional: also send every row to a private receiver (Cloudflare Worker). Empty = files only.
        public string PushUrl = "";
        public string PushKey = "";

        // Chat complaints (public chat only; private messages are never read).
        public bool ReadChat = true;
        public bool ReadFactionChat = false;
        public string ComplaintWords = "lag,laggy,lagging,rubber,rubberband,rubberbanding,desync,stutter,freez,frozen,stuck,crash,crashed,kicked,disconnect,dc,timed out,timeout,ping,sim speed,simspeed,slow,teleport,glitch,bug,broken,cant build,can't build,server down,restart,fps,warped,jitter,clang";
        public int ComplaintRadiusM = 300;

        // A game tick longer than this (ms) is written to freezes-YYYY-MM-DD.csv.
        public int FreezeMs = 1000;

        // Grids farther than this from every player count as concealed (matches Concealment's ConcealDistance).
        public int ConcealDistanceM = 3000;
    }

    public class Sample
    {
        public DateTime Utc;
        public double SimAvg, SimMin, CpuLoad, TickMsAvg, TickMsMax;
        public int Hitches, Players, Grids, ActiveGrids, Floating, Characters;
        public long MemMb;
    }

    public class GridRow
    {
        public DateTime Utc;
        [JsonIgnore] public long Id;
        public string IdText { get { return Id.ToString(CultureInfo.InvariantCulture); } }
        public string Name, Owner, Faction, Size;
        public bool Static, Active;
        public int Blocks, Pcu, Subgrids, Pb, Timers, Sensors, Events, Projectors, Welders, Grinders, Drills,
                   Production, Turrets, Mech, Thrusters, Sorters, Wheels, Lights, Lcds, Gyros;
        public double Speed, NearestPlayerKm, X, Y, Z, Score;
    }

    public class PerfPlugin : TorchPluginBase
    {
        public static PerfPlugin Instance;
        public PerfConfig Config = new PerfConfig();

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private readonly object _fileLock = new object();

        private string _cfgPath, _dataDir;
        private readonly Stopwatch _tickWatch = new Stopwatch();
        private DateTime _sampleStart = DateTime.MinValue, _nextCensus = DateTime.MinValue, _lastAlert = DateTime.MinValue;
        private double _simSum, _simMin = double.MaxValue, _tickSum, _tickMax;
        private int _simCount, _tickCount, _hitches, _lowMinutes;

        // Last 24 hours of summary rows, for !perf.
        public readonly List<Sample> Recent = new List<Sample>();
        public List<GridRow> LastCensus = new List<GridRow>();
        public DateTime LastCensusUtc = DateTime.MinValue;

        // A grid list that is being read a few grids per tick.
        private List<MyCubeGrid> _censusQueue;
        private int _censusPos;
        private List<GridRow> _censusRows;
        private List<Vector3D> _censusPlayers;
        private DateTime _censusUtc;

        public ChatAndFreezes Chat;
        private long _lastMem;

        private static PropertyInfo _cpuProp;
        private static FieldInfo _cpuField;

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            var root = Path.Combine(StoragePath, "GwPerfMonitor");
            _dataDir = Path.Combine(root, "data");
            Directory.CreateDirectory(_dataDir);
            _cfgPath = Path.Combine(root, "GwPerfMonitor.json");
            if (File.Exists(_cfgPath))
            {
                try { Config = JsonConvert.DeserializeObject<PerfConfig>(File.ReadAllText(_cfgPath)) ?? new PerfConfig(); }
                catch { Config = new PerfConfig(); }
            }
            SaveConfig();

            var sync = typeof(MySession).Assembly.GetType("Sandbox.Game.Multiplayer.Sync");
            if (sync != null)
            {
                _cpuProp = sync.GetProperty("ServerCPULoad", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (_cpuProp == null) _cpuField = sync.GetField("ServerCPULoad", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            }
            _nextCensus = DateTime.UtcNow.AddMinutes(5);
            Task.Run(() => ReadMemory());
            Chat = new ChatAndFreezes(this);
            if (Config.ReadChat) Chat.Attach(torch);
            Log.Info("GwPerfMonitor loaded (read-only). Data folder: " + _dataDir);
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwPerfMonitor could not save its config."); }
        }

        public override void Update()
        {
            try { Tick(); }
            catch (Exception e) { Log.Error(e, "GwPerfMonitor tick failed."); }
        }

        private void Tick()
        {
            if (MySession.Static == null || !MySession.Static.Ready) { _tickWatch.Reset(); return; }

            // Time between our Update calls = how long the last game tick took.
            if (_tickWatch.IsRunning)
            {
                double ms = _tickWatch.Elapsed.TotalMilliseconds;
                _tickSum += ms; _tickCount++;
                if (ms > _tickMax) _tickMax = ms;
                if (ms > 50) _hitches++;
                Chat.Tick(ms, _lastMem);
            }
            _lastMem = GC.GetTotalMemory(false);
            _tickWatch.Restart();

            double sim = Sandbox.Game.Multiplayer.Sync.ServerSimulationRatio;
            _simSum += sim; _simCount++;
            if (sim < _simMin) _simMin = sim;

            var now = DateTime.UtcNow;
            if (_sampleStart == DateTime.MinValue) _sampleStart = now;
            if ((now - _sampleStart).TotalSeconds >= Math.Max(10, Config.SampleSeconds)) FinishSample(now);

            if (_censusQueue != null) StepCensus();
            else if (Config.CensusMinutes > 0 && now >= _nextCensus) StartCensus(now);
        }

        private static double CpuLoad()
        {
            try
            {
                object v = _cpuProp != null ? _cpuProp.GetValue(null) : _cpuField != null ? _cpuField.GetValue(null) : null;
                return v == null ? -1 : Convert.ToDouble(v, Inv);
            }
            catch { return -1; }
        }

        // 0.2.1: every freeze on 2026-12-06 (44 of them, 1-9 s, 23:01-01:46 UTC) started within a second of this
        // method. It used to read RAM with Process.GetCurrentProcess().WorkingSet64, which on .NET Framework
        // lists every process on the (shared) host machine. RAM is now read on a background thread, and the
        // method times itself so a slow step is named in the log if it ever happens again.
        private readonly Stopwatch _sampleWatch = new Stopwatch();
        private long _memMb;

        private void FinishSample(DateTime now)
        {
            _sampleWatch.Restart();
            var s = new Sample
            {
                Utc = now,
                SimAvg = _simCount > 0 ? _simSum / _simCount : 0,
                SimMin = _simCount > 0 ? _simMin : 0,
                CpuLoad = CpuLoad(),
                TickMsAvg = _tickCount > 0 ? _tickSum / _tickCount : 0,
                TickMsMax = _tickMax,
                Hitches = _hitches,
                Players = RealPlayers(),
                MemMb = Interlocked.Read(ref _memMb)   // last background reading, at most a minute old
            };
            double msHeader = _sampleWatch.Elapsed.TotalMilliseconds;
            foreach (var e in MyEntities.GetEntities())
            {
                var g = e as MyCubeGrid;
                if (g != null)
                {
                    if (g.IsPreview || g.Closed) continue;
                    s.Grids++;
                    if (NearPlayer(g.PositionComp.GetPosition())) s.ActiveGrids++;
                }
                else if (e is MyFloatingObject) s.Floating++;
                else if (e is MyCharacter) s.Characters++;
            }
            double msEntities = _sampleWatch.Elapsed.TotalMilliseconds;
            _simSum = 0; _simCount = 0; _simMin = double.MaxValue; _tickSum = 0; _tickCount = 0; _tickMax = 0; _hitches = 0;
            _sampleStart = now;
            Chat.MinuteReset();

            Recent.Add(s);
            Recent.RemoveAll(r => (now - r.Utc).TotalHours > 24);
            WriteSample(s);
            CheckAlert(s, now);
            double msAll = _sampleWatch.Elapsed.TotalMilliseconds;
            if (msAll > 100)
                Log.Warn(string.Format(Inv, "GwPerfMonitor: the minute sample itself took {0:0} ms (cpu/players {1:0} ms, entity count {2:0} ms, rest {3:0} ms).",
                    msAll, msHeader, msEntities - msHeader, msAll - msEntities));
        }

        // Background thread only: Environment.WorkingSet asks Windows for this process alone (no process list).
        private void ReadMemory()
        {
            try { Interlocked.Exchange(ref _memMb, Environment.WorkingSet / (1024 * 1024)); }
            catch { }
        }

        private void CheckAlert(Sample s, DateTime now)
        {
            if (s.SimAvg < Config.AlertSimSpeed) _lowMinutes++; else _lowMinutes = 0;
            if (_lowMinutes < Math.Max(1, Config.AlertMinutes)) return;
            if ((now - _lastAlert).TotalMinutes < Config.AlertCooldownMinutes) return;
            _lastAlert = now;
            var text = string.Format(Inv, "Lag alert: sim speed {0:0.00} average for {1} min. {2} players, {3} active grids of {4}.",
                s.SimAvg, _lowMinutes, s.Players, s.ActiveGrids, s.Grids);
            var top = TopGrids(5);
            if (top.Count > 0) text += "\nBusiest grids at last check: " + string.Join("; ", top.Select(g => g.Name + " (" + g.Owner + ")"));
            Log.Warn(text.Replace('\n', ' '));
            Post(Config.WebhookUrl, JsonConvert.SerializeObject(new { content = text, allowed_mentions = new { parse = new string[0] } }), null);
        }

        // ---- Grid list, a few grids per tick ----

        private void StartCensus(DateTime now)
        {
            _censusUtc = now;
            _censusQueue = MyEntities.GetEntities().OfType<MyCubeGrid>().Where(g => !g.IsPreview && !g.Closed).ToList();
            _censusPos = 0;
            _censusRows = new List<GridRow>(_censusQueue.Count);
            _censusPlayers = new List<Vector3D>();
            foreach (var p in MySession.Static.Players.GetOnlinePlayers())
                if (p.Id.SerialId == 0 && p.Character != null && !p.Character.Closed) _censusPlayers.Add(p.Character.PositionComp.GetPosition());
        }

        private void StepCensus()
        {
            int end = Math.Min(_censusQueue.Count, _censusPos + Math.Max(1, Config.CensusGridsPerTick));
            for (; _censusPos < end; _censusPos++)
            {
                var g = _censusQueue[_censusPos];
                if (g == null || g.Closed || g.MarkedForClose) continue;
                try { _censusRows.Add(ReadGrid(g)); }
                catch (Exception e) { Log.Debug(e, "GwPerfMonitor skipped a grid."); }
            }
            if (_censusPos < _censusQueue.Count) return;

            LastCensus = _censusRows;
            LastCensusUtc = _censusUtc;
            _censusQueue = null;
            _nextCensus = DateTime.UtcNow.AddMinutes(Math.Max(5, Config.CensusMinutes));
            WriteCensus(_censusRows, _censusUtc);
        }

        public void CensusNow() { _nextCensus = DateTime.MinValue; }

        private GridRow ReadGrid(MyCubeGrid g)
        {
            var pos = g.PositionComp.GetPosition();
            var r = new GridRow
            {
                Utc = _censusUtc, Id = g.EntityId, Name = g.DisplayName ?? "",
                Size = g.GridSizeEnum == MyCubeSize.Large ? "L" : "S",
                Static = g.IsStatic, Active = false,
                Blocks = g.BlocksCount, Pcu = g.BlocksPCU,
                Speed = g.Physics != null ? g.Physics.LinearVelocity.Length() : 0,
                X = pos.X, Y = pos.Y, Z = pos.Z, NearestPlayerKm = -1
            };
            foreach (var p in _censusPlayers)
            {
                double km = Vector3D.Distance(p, pos) / 1000.0;
                if (r.NearestPlayerKm < 0 || km < r.NearestPlayerKm) r.NearestPlayerKm = km;
            }
            r.Active = r.NearestPlayerKm >= 0 && r.NearestPlayerKm * 1000.0 <= Config.ConcealDistanceM;
            var ownerId = g.BigOwners.Count > 0 ? g.BigOwners[0] : 0;
            if (ownerId != 0)
            {
                var ident = MySession.Static.Players.TryGetIdentity(ownerId);
                r.Owner = ident != null ? ident.DisplayName : ownerId.ToString(Inv);
                var fac = MySession.Static.Factions.TryGetPlayerFaction(ownerId);
                r.Faction = fac != null ? fac.Tag : "";
            }
            else { r.Owner = "nobody"; r.Faction = ""; }

            var mech = MyCubeGridGroups.Static.Mechanical.GetGroup(g);
            r.Subgrids = mech != null ? mech.Nodes.Count - 1 : 0;

            foreach (var b in g.GetFatBlocks())
            {
                if (b is Sandbox.ModAPI.Ingame.IMyProgrammableBlock) r.Pb++;
                else if (b is SpaceEngineers.Game.ModAPI.Ingame.IMyTimerBlock) r.Timers++;
                else if (b is Sandbox.ModAPI.Ingame.IMySensorBlock) r.Sensors++;
                else if (b is Sandbox.ModAPI.Ingame.IMyProjector) r.Projectors++;
                else if (b is Sandbox.ModAPI.Ingame.IMyShipWelder) r.Welders++;
                else if (b is Sandbox.ModAPI.Ingame.IMyShipGrinder) r.Grinders++;
                else if (b is Sandbox.ModAPI.Ingame.IMyShipDrill) r.Drills++;
                else if (b is Sandbox.ModAPI.Ingame.IMyProductionBlock) r.Production++;
                else if (b is Sandbox.ModAPI.Ingame.IMyLargeTurretBase) r.Turrets++;
                else if (b is Sandbox.ModAPI.Ingame.IMyMotorSuspension) r.Wheels++;
                else if (b is Sandbox.ModAPI.Ingame.IMyMechanicalConnectionBlock) r.Mech++;
                else if (b is Sandbox.ModAPI.Ingame.IMyThrust) r.Thrusters++;
                else if (b is Sandbox.ModAPI.Ingame.IMyConveyorSorter) r.Sorters++;
                else if (b is Sandbox.ModAPI.Ingame.IMyLightingBlock) r.Lights++;
                else if (b is Sandbox.ModAPI.Ingame.IMyTextPanel) r.Lcds++;
                else if (b is Sandbox.ModAPI.Ingame.IMyGyro) r.Gyros++;
                else if (b.BlockDefinition.Id.TypeId.ToString().IndexOf("EventController", StringComparison.OrdinalIgnoreCase) >= 0) r.Events++;
            }

            // Rough guess at how much this grid costs the server. Only grids that are not concealed count.
            r.Score = !r.Active ? 0 :
                r.Blocks / 200.0 + r.Pb * 3 + r.Projectors * 3 + r.Mech * 3 + r.Subgrids * 2 + r.Welders * 2 + r.Grinders * 2 +
                r.Drills * 2 + r.Production * 1.5 + r.Timers + r.Sensors + r.Events + r.Turrets * 0.5 + r.Sorters +
                r.Wheels + r.Thrusters * 0.1;
            return r;
        }

        public List<GridRow> TopGrids(int n)
        {
            return LastCensus.Where(g => g.Score > 0).OrderByDescending(g => g.Score).Take(n).ToList();
        }

        // ---- Files and optional push ----

        // Real players only: hired NPC soldiers (bots) have a non-zero serial id.
        public int RealPlayers()
        {
            return MySession.Static.Players.GetOnlinePlayers().Count(p => p.Id.SerialId == 0);
        }

        private List<Vector3D> _playerPos = new List<Vector3D>();
        private DateTime _playerPosAt = DateTime.MinValue;

        private bool NearPlayer(Vector3D pos)
        {
            if ((DateTime.UtcNow - _playerPosAt).TotalSeconds > 5)
            {
                _playerPosAt = DateTime.UtcNow;
                _playerPos = MySession.Static.Players.GetOnlinePlayers()
                    .Where(p => p.Id.SerialId == 0 && p.Character != null && !p.Character.Closed)
                    .Select(p => p.Character.PositionComp.GetPosition()).ToList();
            }
            double r2 = (double)Config.ConcealDistanceM * Config.ConcealDistanceM;
            foreach (var p in _playerPos) if (Vector3D.DistanceSquared(p, pos) <= r2) return true;
            return false;
        }

        // Appends one line to <prefix>YYYY-MM-DD.csv in the data folder, off the game thread.
        public void WriteLine(string prefix, string header, string line, DateTime utc)
        {
            var path = Path.Combine(_dataDir, prefix + utc.ToString("yyyy-MM-dd", Inv) + ".csv");
            Task.Run(() => Append(path, header, new[] { line }));
        }

        public static string Csv(string s)
        {
            if (s == null) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.IndexOfAny(new[] { ',', '"' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }

        private const string SampleHeader = "utc,sim_avg,sim_min,cpu_load,tick_ms_avg,tick_ms_max,hitches_over_50ms,players,grids,active_grids,floating_objects,characters,mem_mb";
        private const string GridHeader = "utc,entity_id,name,owner,faction,size,static,active,blocks,pcu,subgrids,pb,timers,sensors,event_controllers,projectors,welders,grinders,drills,production,turrets,rotors_pistons_hinges,thrusters,sorters,wheels,lights,lcds,gyros,speed_ms,nearest_player_km,x,y,z,score";

        private void WriteSample(Sample s)
        {
            var line = string.Format(Inv, "{0:yyyy-MM-ddTHH:mm:ssZ},{1:0.000},{2:0.000},{3:0.0},{4:0.00},{5:0.0},{6},{7},{8},{9},{10},{11},{12}",
                s.Utc, s.SimAvg, s.SimMin, s.CpuLoad, s.TickMsAvg, s.TickMsMax, s.Hitches, s.Players, s.Grids, s.ActiveGrids, s.Floating, s.Characters, s.MemMb);
            var path = Path.Combine(_dataDir, "perf-" + s.Utc.ToString("yyyy-MM-dd", Inv) + ".csv");
            Task.Run(() => { Append(path, SampleHeader, new[] { line }); ReadMemory(); });
            if (!string.IsNullOrWhiteSpace(Config.PushUrl))
                Post(Config.PushUrl, JsonConvert.SerializeObject(new { kind = "perf", rows = new[] { s } }), Config.PushKey);
        }

        private void WriteCensus(List<GridRow> rows, DateTime utc)
        {
            var lines = rows.Select(r => string.Join(",", new[]
            {
                utc.ToString("yyyy-MM-ddTHH:mm:ssZ", Inv), r.Id.ToString(Inv), Csv(r.Name), Csv(r.Owner), Csv(r.Faction), r.Size,
                r.Static ? "1" : "0", r.Active ? "1" : "0", I(r.Blocks), I(r.Pcu), I(r.Subgrids), I(r.Pb), I(r.Timers), I(r.Sensors),
                I(r.Events), I(r.Projectors), I(r.Welders), I(r.Grinders), I(r.Drills), I(r.Production), I(r.Turrets), I(r.Mech),
                I(r.Thrusters), I(r.Sorters), I(r.Wheels), I(r.Lights), I(r.Lcds), I(r.Gyros),
                r.Speed.ToString("0.0", Inv), r.NearestPlayerKm.ToString("0.00", Inv),
                r.X.ToString("0", Inv), r.Y.ToString("0", Inv), r.Z.ToString("0", Inv), r.Score.ToString("0.0", Inv)
            })).ToList();
            var path = Path.Combine(_dataDir, "grids-" + utc.ToString("yyyy-MM-dd", Inv) + ".csv");
            Task.Run(() => { Append(path, GridHeader, lines); Prune(); });
            if (!string.IsNullOrWhiteSpace(Config.PushUrl))
                for (int i = 0; i < rows.Count; i += 200)
                    Post(Config.PushUrl, JsonConvert.SerializeObject(new { kind = "grids", rows = rows.Skip(i).Take(200) }), Config.PushKey);
            Log.Info("GwPerfMonitor: listed " + rows.Count + " grids, " + rows.Count(r => r.Active) + " active.");
        }

        private static string I(int v) { return v.ToString(Inv); }

        private void Append(string path, string header, IEnumerable<string> lines)
        {
            try
            {
                lock (_fileLock)
                {
                    bool fresh = !File.Exists(path);
                    using (var w = new StreamWriter(path, true, new UTF8Encoding(false)))
                    {
                        if (fresh) w.WriteLine(header);
                        foreach (var l in lines) w.WriteLine(l);
                    }
                }
            }
            catch (Exception e) { Log.Warn(e, "GwPerfMonitor could not write " + path); }
        }

        // Removes only this plugin's own CSV files, only in its own data folder.
        private void Prune()
        {
            try
            {
                var cutoff = DateTime.UtcNow.AddDays(-Math.Max(1, Config.KeepDays));
                lock (_fileLock)
                    foreach (var f in Directory.GetFiles(_dataDir, "*.csv"))
                    {
                        var n = Path.GetFileName(f);
                        if ((n.StartsWith("perf-") || n.StartsWith("grids-") || n.StartsWith("freezes-")) && File.GetLastWriteTimeUtc(f) < cutoff) File.Delete(f);
                    }
            }
            catch (Exception e) { Log.Warn(e, "GwPerfMonitor could not tidy old files."); }
        }

        private static void Post(string url, string json, string key)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            Task.Run(async () =>
            {
                try
                {
                    var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
                    if (!string.IsNullOrEmpty(key)) req.Headers.Add("X-GW-Key", key);
                    using (await Http.SendAsync(req)) { }
                }
                catch { }
            });
        }
    }
}
