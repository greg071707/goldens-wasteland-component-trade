// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using GoldensWasteland.Water;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Planet;
using Sandbox.ModAPI;
using VRage.FileSystem;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwWater
{
    // The server side of GwWater without anything Torch-specific, so the same code also runs in the CI test
    // server. Holds the settings, reads the sea model from the game's Content folder, runs the shared
    // WaterEngine and tells the PC planet's water script (if a world has it) to stand by.
    public class ServerWater
    {
        public readonly WaterEngine Engine = new WaterEngine();
        public WaterSettings Settings { get { return Engine.Settings; } }

        public readonly DeepSea Deep;
        public readonly Waves Waves;
        public readonly Haze Haze;
        public readonly BuoyancyMarks Marks;

        public string ConfigPath;
        public Func<WaterSettings, string> Serialize;
        public Func<string, WaterSettings> Deserialize;
        public Action<string> Info = delegate { };
        public Action<string> Warn = delegate { };

        public bool Loaded { get; private set; }
        public double AvgMs { get; private set; }
        public string ScriptState { get; private set; }

        private readonly Stopwatch _watch = new Stopwatch();
        private double _msSum;
        private int _msCount, _tick, _scriptSeenTick = -100000, _signalRevision = -1;
        // crash recovery (1.2): after an error the water pauses 10 s and tries again; after MaxFaults errors it
        // stays off until "!water on". It is never switched off in GwWater.json, so a restart brings it back.
        private const int MaxFaults = 5;
        private int _faults, _pausedUntil = -1;
        private bool _stoppedByErrors;
        public string FaultText = "";
        private string _signal;

        public ServerWater()
        {
            ScriptState = "";
            Engine.IsServer = true;
            Engine.Log = s => Info(s);
            Deep = new DeepSea(Engine, s => Info(s), s => Warn(s));
            Waves = new Waves(Engine, s => Info(s), s => Warn(s));
            Haze = new Haze(Engine, Deep, s => Info(s), s => Warn(s));
            Marks = new BuoyancyMarks(Engine);
        }

        // ---------------------------------------------------------------- settings

        public void LoadConfig()
        {
            WaterSettings s = null;
            if (ConfigPath != null && File.Exists(ConfigPath))
            {
                try { s = Deserialize(File.ReadAllText(ConfigPath)); }
                catch (Exception e) { Warn("GwWater: config unreadable, using defaults: " + e.Message); }
            }
            Engine.Settings = s ?? new WaterSettings();
            Engine.Settings.Clamp();
            Engine.Revision++;
            SaveConfig();
        }

        public void SaveConfig()
        {
            if (ConfigPath == null) return;
            // a stop after repeated errors is for this run only: the file keeps the water on, so a restart brings it
            // back even if another setting (or a player's "!water hud") is saved while it is stopped
            bool stoppedByErrors = _stoppedByErrors && !Engine.Settings.Enabled;
            try
            {
                if (stoppedByErrors) Engine.Settings.Enabled = true;
                File.WriteAllText(ConfigPath, Serialize(Engine.Settings));
            }
            catch (Exception e) { Warn("GwWater: could not save the config: " + e.Message); }
            finally { if (stoppedByErrors) Engine.Settings.Enabled = false; }
        }

        // After a change: clamp, save, rebuild caches (and re-read the sea model if asked).
        public void SettingsChanged(bool surfaceToo)
        {
            Engine.Settings.Clamp();
            SaveConfig();
            if (surfaceToo && Loaded) LoadSurface();
            Engine.Revision++;
        }

        // ---------------------------------------------------------------- session

        // 1.3: the thrusters the water switched off (block ids) are kept next to the config, so a restart can switch
        // them back on when they come out of the water.
        private string ThrustersPath { get { return ConfigPath == null ? null : Path.Combine(Path.GetDirectoryName(ConfigPath), "GwWater-thrusters.txt"); } }

        private void LoadThrusters()
        {
            var path = ThrustersPath;
            if (path == null || !File.Exists(path)) return;
            try { Engine.LoadThrustersOff(File.ReadAllText(path)); }
            catch (Exception e) { Warn("GwWater: could not read " + path + ": " + e.Message); }
        }

        public void SaveThrusters()
        {
            var path = ThrustersPath;
            if (path == null) return;
            try { File.WriteAllText(path, Engine.SaveThrustersOff()); }
            catch (Exception e) { Warn("GwWater: could not save " + path + ": " + e.Message); }
        }

        public void SessionLoaded()
        {
            LoadSurface();
            LoadThrusters();
            if (MyAPIGateway.Utilities != null)
                MyAPIGateway.Utilities.RegisterMessageHandler(WaterEngine.ModMessageId, OnModMessage);
            _tick = 0;
            Engine.Revision++;
            Engine.Attach();
            Deep.Reset();
            DeepSea.Current = Deep;
            Waves.SessionLoaded();
            Haze.SessionLoaded();
            try { Marks.RemoveOld(); } catch (Exception e) { Warn("GwWater: could not take away old buoyancy markers: " + e.Message); }
            Loaded = true;
            Info("GwWater " + WaterEngine.Version + ": water " + (Settings.Enabled ? "ON" : "OFF") + ", sea level " + Settings.SeaLevelMeters +
                 " m on " + (Settings.AllPlanets ? "all planets" : string.Join(", ", Settings.Planets)) + ", surface " + Engine.SurfaceInfo + ".");
        }

        public void SessionUnloading()
        {
            if (!Loaded) return;
            Loaded = false;
            DeepSea.Current = null;
            Deep.Reset();
            try { Waves.SessionUnloading(); } catch (Exception) { }
            Haze.SessionUnloading();
            try { Engine.HideAllHud(); } catch (Exception) { }
            try { Marks.Clear(); } catch (Exception) { }
            SmoothPilot.Grids = null;
            try { SaveThrusters(); } catch (Exception) { }   // not switched back on: the saved world keeps them off
            try { Engine.Detach(); } catch (Exception) { }
            if (MyAPIGateway.Utilities != null)
                MyAPIGateway.Utilities.UnregisterMessageHandler(WaterEngine.ModMessageId, OnModMessage);
        }

        private int _planets;                                // how many there were when the sea was read
        private static List<MyPlanet> Planets { get { return MyPlanets.GetPlanets() ?? new List<MyPlanet>(); } }

        public void LoadSurface()
        {
            _planets = Planets.Count;
            Engine.Surface = null;
            Engine.WaterScale = 1;
            Waves.Base = 0;
            Haze.Skin(null, 0);
            if (!Settings.MatchVisibleSurface) { Engine.SurfaceInfo = "perfect sphere (MatchVisibleSurface off)"; return; }
            if (RoundSea()) return;
            try
            {
                var path = Path.Combine(MyFileSystem.ContentPath, Settings.SurfaceModel);
                Engine.Surface = SeaSurface.FromMwm(File.ReadAllBytes(path));
                Engine.SurfaceInfo = Settings.SurfaceModel + " (" + Engine.Surface.TriangleCount + " triangles)";
            }
            catch (Exception e)
            {
                Engine.SurfaceInfo = "perfect sphere (could not read " + Settings.SurfaceModel + ")";
                Warn("GwWater: could not read the water surface model, using a perfect sphere: " + e.Message);
            }
        }

        // 1.6: a planet mod can bring its own smooth sea. Then there are no flat plates to look up: the water is a
        // sphere, exactly as large as that model is drawn.
        private bool RoundSea()
        {
            foreach (var planet in Planets)
            {
                var gen = planet.Generator;
                if (gen == null || gen.CloudLayers == null) continue;
                if (!Settings.AllPlanets && !WaterEngine.Contains(Settings.Planets, gen.Id.SubtypeName)) continue;
                foreach (var layer in gen.CloudLayers)
                {
                    if (string.IsNullOrEmpty(layer.Model) || !Path.IsPathRooted(layer.Model)) continue;     // the game's own model
                    double middle = (planet.AverageRadius + planet.MaximumRadius) / 2.0;
                    double drawn = middle + (planet.MaximumRadius - middle) * layer.RelativeAltitude;
                    if (Math.Abs(drawn - planet.AverageRadius) > 100) continue;                             // real clouds
                    try
                    {
                        double size, top;
                        var model = ReadFile(layer.Model);
                        if (!SeaSurface.IsRound(model, out size, out top)) continue;
                        Engine.WaterScale = size * drawn / planet.AverageRadius;
                        Haze.Skin(new SeaSkin(model), drawn);
                        Waves.Base = (top - size) * drawn;
                        Engine.SurfaceInfo = "smooth sphere, " + Path.GetFileName(layer.Model) + " of the planet mod, " +
                                             ((Engine.WaterScale - 1) * planet.AverageRadius).ToString("0.0") + " m";
                        return true;
                    }
                    catch (Exception e) { Warn("GwWater: could not read the planet's sea model " + layer.Model + ": " + e.Message); }
                }
            }
            return false;
        }

        // also reads files inside a mod that is still a zip
        public static byte[] ReadFile(string path)
        {
            using (var f = MyFileSystem.OpenRead(path))
            {
                if (f == null) throw new FileNotFoundException(path);
                using (var all = new MemoryStream()) { f.CopyTo(all); return all.ToArray(); }
            }
        }

        // ---------------------------------------------------------------- update (game thread, every tick)

        public void Update()
        {
            if (!Loaded || MyAPIGateway.Session == null) return;
            _tick++;
            if (_tick < _pausedUntil) { SmoothPilot.Grids = null; return; }
            _watch.Restart();
            try
            {
                // tell the PC water script (if the world has it) that this plugin does the water; also right after a
                // pause, because the script takes over while the plugin is quiet and must stand by again at once
                if (_tick % 60 == 1 || _tick == _pausedUntil) SendSignal();
                if (Planets.Count != _planets)
                {
                    // a planet that comes into a running world brings its own sea
                    LoadSurface();
                    Engine.Revision++;
                    Info("GwWater: the planets changed, surface " + Engine.SurfaceInfo + ".");
                }
                Waves.Update();
                Engine.Update();
                Deep.Update();
                Haze.Update();
                Marks.Update();
                // PC players with the planet's water script work the water out themselves: leave their games alone
                SmoothPilot.Grids = Settings.Enabled && Settings.SmoothPilotInWater && !ScriptPresent ? Engine.PilotedInWater : null;
                if (_tick % 600 == 300 && Engine.ThrustersDirty) SaveThrusters();
            }
            catch (Exception e)
            {
                _faults++;
                if (_faults >= MaxFaults)
                {
                    Warn("GwWater: update failed " + _faults + " times, the water is off until an admin types !water on: " + e);
                    FaultText = "Stopped after " + _faults + " errors (see the Torch log). !water on starts it again.";
                    _stoppedByErrors = true;
                    Engine.Settings.Enabled = false; // not saved as off (see SaveConfig): a restart turns it back on
                    Engine.Revision++;               // the PC script and the clients hear that it is off
                }
                else
                {
                    Warn("GwWater: update failed (" + _faults + " of " + MaxFaults + "), pausing the water for 10 s: " + e);
                    FaultText = _faults + " errors so far (see the Torch log).";
                    _pausedUntil = _tick + 600;
                }
            }
            finally
            {
                _watch.Stop();
                _msSum += _watch.Elapsed.TotalMilliseconds;
                if (++_msCount >= 300)
                {
                    AvgMs = _msSum / _msCount; _msSum = 0; _msCount = 0;
                    Engine.ReportCost(AvgMs);
                }
            }
        }

        private void SendSignal()
        {
            if (_signal == null || _signalRevision != Engine.Revision)
            {
                _signal = WaterEngine.PluginTag + "|" + WaterEngine.Version + "|" + MyAPIGateway.Utilities.SerializeToXML(Engine.Settings);
                _signalRevision = Engine.Revision;
            }
            MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, _signal);
        }

        private void OnModMessage(object payload)
        {
            var s = payload as string;
            if (s == null || !s.StartsWith(WaterEngine.ScriptTag + "|", StringComparison.Ordinal)) return;
            _scriptSeenTick = _tick;
            ScriptState = s.Substring(WaterEngine.ScriptTag.Length + 1);
        }

        // Called when the host stops driving the water while the session goes on.
        public void Stop() { SmoothPilot.Grids = null; Engine.HideAllHud(); Waves.Clear(); Haze.Clear(); Marks.Clear(); }

        public bool ScriptPresent { get { return _tick - _scriptSeenTick < 180; } }

        public string StatusText()
        {
            var text = Engine.StatusText() + " Cost " + AvgMs.ToString("0.000") + " ms per tick.";
            if (ScriptPresent) text += " The PC planet's water script is in this world and stands by (" + ScriptState + ").";
            text += " Smooth piloting: " + (Settings.SmoothPilotInWater ? SmoothPilot.State : "off") + ".";
            text += " " + Waves.StatusText();
            text += " " + Deep.StatusText();
            text += " " + Haze.StatusText();
            if (FaultText.Length > 0) text += " " + FaultText;
            return text;
        }

        // ---------------------------------------------------------------- helpers for commands

        public void ResetFaults() { _faults = 0; _pausedUntil = -1; _stoppedByErrors = false; FaultText = ""; Engine.GridErrors = 0; }

        public string Hud(ulong steamId, long identityId, string onOff)
        {
            bool on;
            if (string.IsNullOrEmpty(onOff) || !WaterEngine.ParseBool(onOff, out on))
                return "Submarine panel is " + (Settings.HudOff.Contains(steamId) ? "OFF" : "ON") + " for you. Use !water hud on|off.";
            if (on) Settings.HudOff.Remove(steamId);
            else if (!Settings.HudOff.Contains(steamId)) Settings.HudOff.Add(steamId);
            Engine.ResetHud(identityId);
            SaveConfig();
            return "Submarine panel " + (on ? "ON" : "OFF") + ".";
        }

        // "!water waves on|off|calm|normal|storm"
        public string SetWaves(string what)
        {
            what = (what ?? "").Trim().ToLowerInvariant();
            bool on;
            if (what.Length == 0) return Waves.StatusText() + " Use !water waves on, off, calm, normal or storm.";
            if (WaterSettings.WaveName(what) != null) { Settings.WaveSize = WaterSettings.WaveName(what); Settings.Waves = true; }
            else if (WaterEngine.ParseBool(what, out on)) Settings.Waves = on;
            else return "Use !water waves on, off, calm, normal or storm.";
            SettingsChanged(false);
            return Settings.Waves
                ? "Waves are ON, size " + Settings.WaveSize + ". They come up around players at sea within a few seconds."
                : "Waves are OFF: the sea goes flat.";
        }

        // "!water haze on|off|light|normal|thick"
        public string SetHaze(string what)
        {
            what = (what ?? "").Trim().ToLowerInvariant();
            bool on;
            if (what.Length == 0) return Haze.StatusText() + " Use !water haze on, off, light, normal or thick.";
            if (WaterSettings.HazeName(what) != null) { Settings.HazeLook = WaterSettings.HazeName(what); Settings.Haze = true; }
            else if (WaterEngine.ParseBool(what, out on)) Settings.Haze = on;
            else return "Use !water haze on, off, light, normal or thick.";
            SettingsChanged(false);
            return Haze.Why != null ? Haze.StatusText()
                : Settings.Haze ? "Haze under water is ON, " + Settings.HazeLook + ". Everybody at sea sees it within a second."
                : "Haze under water is OFF: the sea is clear.";
        }

        public string Here(Vector3D pos) { return Engine.HereText(pos) + Deep.HereText(pos); }

        public string Sub(IMyCubeGrid grid) { return Engine.SubText(grid) + " " + WaterEngine.SliderHelp(); }

        // 1.3.1: a player who is not sitting in a grid gets the nearest grid with Ballast Tanks (a lone tank has no seat).
        public string SubNear(Vector3D pos)
        {
            var g = Engine.NearestTankGrid(pos, WaterEngine.NearbyTankMeters);
            if (g == null)
                return "Sit in your submarine's cockpit, or stand within " + WaterEngine.NearbyTankMeters + " m of a grid with Ballast Tanks in or near the sea. " + WaterEngine.SliderHelp();
            return "Nearest grid with Ballast Tanks: " + Sub(g);
        }
    }
}
