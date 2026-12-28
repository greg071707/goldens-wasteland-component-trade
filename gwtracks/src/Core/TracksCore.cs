// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace GwTracks.Core
{
    /// <summary>One way to set up every wheel on a tank. Values use the game's own terminal ranges.</summary>
    public class Preset
    {
        public string Name;
        public string Label;
        /// <summary>0-100 %</summary>
        public float Strength;
        /// <summary>0-100 %</summary>
        public float Friction;
        /// <summary>0-100 %</summary>
        public float Power;
        /// <summary>km/h</summary>
        public float SpeedLimit;
        /// <summary>How hard the tracks push against each other when turning, 0.1-1.</summary>
        public float Turn;

        public Preset() { }
        public Preset(string name, string label, float strength, float friction, float power, float speed, float turn)
        { Name = name; Label = label; Strength = strength; Friction = friction; Power = power; SpeedLimit = speed; Turn = turn; }
    }

    /// <summary>Instance/GwTracks.json. Written with these defaults on first start.</summary>
    public class TracksConfig
    {
        public bool Enabled = true;

        /// <summary>Game ticks between drive updates (60 ticks = 1 second). 6 = ten times a second.</summary>
        public int DriveEveryTicks = 6;

        /// <summary>A block on the tank whose name contains this is the toolbar on/off switch for track drive.</summary>
        public string SwitchTag = "[Tracks]";

        /// <summary>A block on the tank whose name contains this changes mode every time it's toggled on or off.</summary>
        public string ModeTag = "[Tracks Mode]";

        /// <summary>Owner only (false) or owner and the owner's faction (true).</summary>
        public bool FactionMayUse = true;

        /// <summary>How long on-screen messages stay, in milliseconds.</summary>
        public int NotifyMs = 2500;

        /// <summary>Fix-up if a test shows tanks turn the wrong way: relative (default), invertright, invertleft.</summary>
        public string OverrideMode = OverrideModes.Relative;

        /// <summary>Swap left and right turning if a test shows it backwards.</summary>
        public bool SwapTurn = false;

        /// <summary>Only blocks from the GW Tank Tracks mod are driven: suspension subtypes starting with this. Vanilla wheels are never touched.</summary>
        public string TrackSubtypePrefix = "GWTrack";

        /// <summary>No setup needed: any vehicle with at least MinTrackWheelsPerSide track wheels on each side drives like a tank.</summary>
        public bool AutoDetect = true;

        /// <summary>Track wheels (road wheels, sprockets, idlers) needed on EACH side before a vehicle counts as tracked.</summary>
        public int MinTrackWheelsPerSide = 2;

        /// <summary>Turn strength for auto-detected tanks that have no mode set (0.1-1).</summary>
        public float AutoTurn = 0.8f;

        /// <summary>Half-tracks (steering front wheels plus fixed track wheels): the tracks push this much of the normal turn, so the front wheels lead.</summary>
        public float HalfTrackTurnFactor = 0.5f;

        /// <summary>Most wheels one tank may have before the plugin refuses to drive it (server load guard).</summary>
        public int MaxWheels = 60;

        /// <summary>Modes players can pick. Order = the order the toolbar mode switch cycles through.</summary>
        public List<Preset> Presets = DefaultPresets();

        public static List<Preset> DefaultPresets()
        {
            // GUESSES until driven in game. Strength: higher = stiffer, less bounce.
            return new List<Preset>
            {
                new Preset("heavy", "Heavy (strong grip, steady)", 40, 100, 100, 50, 0.8f),
                new Preset("fast",  "Fast (less grip, higher speed)", 25, 70, 100, 100, 0.6f),
                new Preset("climb", "Climb (max grip, slow, stiff)", 60, 100, 100, 30, 1.0f),
            };
        }

        public Preset Find(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            return Presets.FirstOrDefault(p => string.Equals(p.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public Preset Default { get { return Presets.Count > 0 ? Presets[0] : null; } }

        /// <summary>The mode after this one, wrapping around. Unknown or empty gives the first.</summary>
        public Preset Next(string current)
        {
            if (Presets.Count == 0) return null;
            int i = Presets.FindIndex(p => string.Equals(p.Name, current, StringComparison.OrdinalIgnoreCase));
            return Presets[(i + 1) % Presets.Count];
        }

        public void Normalize()
        {
            if (DriveEveryTicks < 1) DriveEveryTicks = 1;
            if (DriveEveryTicks > 60) DriveEveryTicks = 60;
            if (string.IsNullOrWhiteSpace(SwitchTag)) SwitchTag = "[Tracks]";
            if (string.IsNullOrWhiteSpace(TrackSubtypePrefix)) TrackSubtypePrefix = "GWTrack";
            if (string.IsNullOrWhiteSpace(ModeTag)) ModeTag = "[Tracks Mode]";
            if (NotifyMs < 500) NotifyMs = 500;
            if (MaxWheels < 2) MaxWheels = 2;
            if (MinTrackWheelsPerSide < 1) MinTrackWheelsPerSide = 1;
            AutoTurn = Clamp(AutoTurn, 0.1f, 1f);
            HalfTrackTurnFactor = Clamp(HalfTrackTurnFactor, 0.1f, 1f);
            if (!OverrideModes.IsValid(OverrideMode)) OverrideMode = OverrideModes.Relative;
            if (Presets == null || Presets.Count == 0) Presets = DefaultPresets();
            Presets = Presets.Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name))
                             .GroupBy(p => p.Name.Trim().ToLowerInvariant()).Select(g => g.First()).ToList();
            foreach (var p in Presets)
            {
                p.Name = p.Name.Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(p.Label)) p.Label = p.Name;
                p.Strength = Clamp(p.Strength, 0, 100);
                p.Friction = Clamp(p.Friction, 0, 100);
                p.Power = Clamp(p.Power, 0, 100);
                p.SpeedLimit = Clamp(p.SpeedLimit, 1, 360);
                p.Turn = Clamp(p.Turn, 0.1f, 1f);
            }
        }

        static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }

        public static TracksConfig LoadOrCreate(string path)
        {
            TracksConfig cfg = null;
            try
            {
                if (File.Exists(path)) cfg = JsonConvert.DeserializeObject<TracksConfig>(File.ReadAllText(path),
                    new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            }
            catch (Exception) { cfg = null; }
            if (cfg == null) cfg = new TracksConfig();
            cfg.Normalize();
            try { File.WriteAllText(path, JsonConvert.SerializeObject(cfg, Formatting.Indented)); } catch (Exception) { }
            return cfg;
        }
    }

    public static class OverrideModes
    {
        public const string Relative = "relative";
        public const string InvertRight = "invertright";
        public const string InvertLeft = "invertleft";
        public static bool IsValid(string m) { return m == Relative || m == InvertRight || m == InvertLeft; }
    }

    public static class TrackBlocks
    {
        /// <summary>True for the mod's track wheels (GWTrackRoadwheel..., GWTrackSprocket..., GWTrackIdler...).</summary>
        public static bool IsTrack(string subtype, string prefix)
        {
            return !string.IsNullOrEmpty(subtype) && subtype.StartsWith(prefix ?? "GWTrack", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>A tank the plugin drives. Saved in Instance/GwTracks-tanks.json, keyed by grid id.</summary>
    public class TankEntry
    {
        public string Mode;
        /// <summary>Player's own turn sharpness, 1-10. 0 = use the mode's.</summary>
        public int TurnLevel;
        /// <summary>Track drive on (true) or wheels left to the game (false).</summary>
        public bool Drive = true;
        public string Name;
    }

    public class TankBook
    {
        public Dictionary<long, TankEntry> Tanks = new Dictionary<long, TankEntry>();

        public TankEntry Get(long id) { TankEntry e; return Tanks.TryGetValue(id, out e) ? e : null; }

        public static TankBook Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var b = JsonConvert.DeserializeObject<TankBook>(File.ReadAllText(path));
                    if (b != null && b.Tanks != null) return b;
                }
            }
            catch (Exception) { }
            return new TankBook();
        }

        public void Save(string path)
        {
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(this, Formatting.Indented));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
    }

    public enum VehicleKind { Wheeled, Tank, HalfTrack }

    public static class Classify
    {
        /// <summary>
        /// What a vehicle is. One entry per wheel: sides -1 left, +1 right, 0 middle; steers true = a normal (vanilla)
        /// wheel with Steering on, false = a track wheel. Tank = enough track wheels on both sides and no steering wheels.
        /// HalfTrack = the same plus steering wheels. Anything else is left alone.
        /// </summary>
        public static VehicleKind Of(IList<int> sides, IList<bool> steers, int minPerSide)
        {
            int left = 0, right = 0, steering = 0;
            for (int i = 0; i < sides.Count; i++)
            {
                if (steers[i]) { steering++; continue; }
                if (sides[i] < 0) left++;
                else if (sides[i] > 0) right++;
            }
            if (left < minPerSide || right < minPerSide) return VehicleKind.Wheeled;
            return steering > 0 ? VehicleKind.HalfTrack : VehicleKind.Tank;
        }
    }

    /// <summary>The pure maths of tank steering, kept free of game types so it can be tested.</summary>
    public static class Drive
    {
        public const float DeadZone = 0.05f;

        /// <summary>Turn sharpness for a tank: its own level (1-10) if set, else the mode's.</summary>
        public static float TurnFor(TankEntry e, Preset p, float fallback = 0.8f)
        {
            if (e != null && e.TurnLevel >= 1 && e.TurnLevel <= 10) return e.TurnLevel / 10f;
            return p != null ? p.Turn : fallback;
        }

        /// <summary>
        /// Left and right track power (-1..1) from stick input. forward: +1 = W, -1 = S. turn: +1 = D (right), -1 = A.
        /// Returns false when there is no turn input: then the game drives the wheels itself.
        /// </summary>
        public static bool Mix(float forward, float turn, float strength, bool swapTurn, out float left, out float right)
        {
            left = right = 0;
            if (swapTurn) turn = -turn;
            if (Math.Abs(turn) < DeadZone) return false;
            forward = Clamp1(forward);
            turn = Clamp1(turn) * strength;
            left = forward + turn;
            right = forward - turn;
            float big = Math.Max(Math.Abs(left), Math.Abs(right));
            if (big > 1f) { left /= big; right /= big; }
            left = Quantize(left);
            right = Quantize(right);
            return true;
        }

        /// <summary>Which track a wheel belongs to from its sideways distance (m) from the centre of mass: +1 right, -1 left, 0 middle.</summary>
        public static int Side(double sideways, double gridSize)
        {
            double middle = gridSize * 0.5;
            if (sideways > middle) return 1;
            if (sideways < -middle) return -1;
            return 0;
        }

        /// <summary>The override value for one wheel.</summary>
        public static float ForWheel(int side, float forward, float left, float right, string mode)
        {
            float v = side > 0 ? right : side < 0 ? left : Quantize(Clamp1(forward));
            if (mode == OverrideModes.InvertRight && side > 0) v = -v;
            if (mode == OverrideModes.InvertLeft && side < 0) v = -v;
            return v;
        }

        /// <summary>Round to 0.05 steps so tiny stick wobble doesn't send a network update every time.</summary>
        public static float Quantize(float v) { return (float)Math.Round(v * 20f) / 20f; }

        static float Clamp1(float v) { return v < -1 ? -1 : v > 1 ? 1 : v; }
    }
}
