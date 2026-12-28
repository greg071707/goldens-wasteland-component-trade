// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using GwTracks.Core;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Interfaces;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwTracks.Game
{
    /// <summary>
    /// Runs on the game thread. For every player driving a registered tank it reads their stick (W/S/A/D or the left stick)
    /// and pushes the left and right wheels in opposite directions to turn, like real tracks. Only the server runs this;
    /// nothing is installed on players' consoles or PCs.
    /// </summary>
    public class Driver
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        const int RescanTicks = 300;

        class TankState
        {
            public List<IMyMotorSuspension> Wheels = new List<IMyMotorSuspension>();
            public int SteeringWheels;
            public IMyFunctionalBlock Switch;
            public IMyFunctionalBlock ModeBlock;
            public bool ModeBlockWasOn;
            public int ScannedTick = int.MinValue;
            public int SeenTick;
            public readonly Dictionary<long, float> Sent = new Dictionary<long, float>();
        }

        readonly TracksPlugin m_plugin;
        readonly Dictionary<long, TankState> m_states = new Dictionary<long, TankState>();
        TracksConfig Cfg { get { return m_plugin.Config; } }

        public Driver(TracksPlugin plugin) { m_plugin = plugin; }

        // ------------------------------------------------------------------ helpers shared with the commands

        public static IMyShipController Seat(IMyPlayer player)
        {
            if (player == null || player.Controller == null || player.Controller.ControlledEntity == null) return null;
            return player.Controller.ControlledEntity.Entity as IMyShipController;
        }

        public static List<MyCubeGrid> Group(MyCubeGrid grid)
        {
            var nodes = MyCubeGridGroups.Static.GetGroups(GridLinkTypeEnum.Mechanical).GetGroupNodes(grid);
            return nodes != null && nodes.Count > 0 ? nodes.ToList() : new List<MyCubeGrid> { grid };
        }

        bool IsTrack(IMyMotorSuspension w) { return TrackBlocks.IsTrack(w.BlockDefinition.SubtypeId, Cfg.TrackSubtypePrefix); }

        /// <summary>The GW Tank Tracks wheels (road wheels, sprockets, idlers) on the vehicle. Vanilla wheels are never in this list.</summary>
        public List<IMyMotorSuspension> Wheels(MyCubeGrid grid)
        {
            var list = new List<IMyMotorSuspension>();
            foreach (var w in AllWheels(grid)) if (IsTrack(w)) list.Add(w);
            return list;
        }

        /// <summary>Every wheel suspension, vanilla included (only read, to spot half-tracks).</summary>
        public static List<IMyMotorSuspension> AllWheels(MyCubeGrid grid)
        {
            var list = new List<IMyMotorSuspension>();
            foreach (var g in Group(grid))
                foreach (var b in g.GetFatBlocks())
                {
                    var s = b as IMyMotorSuspension;
                    if (s != null && !s.Closed) list.Add(s);
                }
            return list;
        }

        /// <summary>Vanilla (or other mods') wheels with Steering on: a half-track's front wheels. Read only.</summary>
        int SteeringWheels(MyCubeGrid grid)
        {
            int n = 0;
            foreach (var w in AllWheels(grid)) if (!IsTrack(w) && w.IsAttached && w.Steering) n++;
            return n;
        }

        static bool IsOwnerSide(long ownerId, long playerId, bool factionToo)
        {
            if (ownerId == playerId) return true;
            if (!factionToo) return false;
            var f = MySession.Static.Factions.TryGetPlayerFaction(ownerId);
            return f != null && f.IsMember(playerId);
        }

        /// <summary>Null if the player may set up this tank, else the reason they can't.</summary>
        public string MayUse(IMyPlayer player, MyCubeGrid grid)
        {
            if (player.PromoteLevel >= MyPromoteLevel.Admin) return null;
            var owners = grid.BigOwners;
            if (owners == null || owners.Count == 0) return "'" + grid.DisplayName + "' has no owner. Take ownership first.";
            if (owners.Any(o => IsOwnerSide(o, player.IdentityId, Cfg.FactionMayUse))) return null;
            return Cfg.FactionMayUse ? "Only the owner of '" + grid.DisplayName + "' or their faction can set up its tracks."
                                     : "Only the owner of '" + grid.DisplayName + "' can set up its tracks.";
        }

        public void Notify(IMyPlayer player, string text)
        {
            try { MyVisualScriptLogicProvider.ShowNotification(text, Cfg.NotifyMs, "White", player.IdentityId); }
            catch (Exception e) { Log.Debug(e, "GwTracks: notification failed"); }
        }

        /// <summary>Set every track wheel on the tank to a mode. Vanilla wheels are not touched. Returns how many were set.</summary>
        public int ApplyPreset(MyCubeGrid grid, Preset p)
        {
            int n = 0;
            foreach (var w in Wheels(grid))
            {
                try
                {
                    w.Propulsion = true;
                    w.Strength = p.Strength;
                    w.Friction = p.Friction;
                    w.Power = p.Power;
                    SetSpeedLimit(w, p.SpeedLimit);
                    n++;
                }
                catch (Exception e) { Log.Warn(e, "GwTracks: could not set wheel " + w.EntityId); }
            }
            Forget(grid.EntityId);
            return n;
        }

        /// <summary>Stop pushing the wheels (clear overrides). Wheel settings stay as they are.</summary>
        public int Restore(MyCubeGrid grid)
        {
            int n = 0;
            foreach (var w in Wheels(grid))
            {
                try { w.PropulsionOverride = 0; n++; }
                catch (Exception e) { Log.Warn(e, "GwTracks: could not restore wheel " + w.EntityId); }
            }
            Forget(grid.EntityId);
            return n;
        }

        /// <summary>What the vehicle counts as right now, seen from this seat.</summary>
        public VehicleKind KindOf(IMyShipController seat, MyCubeGrid grid, out int trackWheels, out int steeringWheels)
        {
            var sides = new List<int>(); var steers = new List<bool>();
            trackWheels = 0;
            foreach (var w in Wheels(grid))
            {
                if (!w.IsAttached) continue;
                sides.Add(Drive.Side(Vector3D.Dot(w.GetPosition() - seat.CenterOfMass, seat.WorldMatrix.Right), w.CubeGrid.GridSize));
                steers.Add(false);
                trackWheels++;
            }
            steeringWheels = SteeringWheels(grid);
            for (int i = 0; i < steeringWheels; i++) { sides.Add(0); steers.Add(true); }
            return Classify.Of(sides, steers, Cfg.MinTrackWheelsPerSide);
        }

        static void SetSpeedLimit(IMyMotorSuspension w, float kmh)
        {
            // GUESS: the terminal id of the wheel "Speed Limit" slider. Ignored if the game calls it something else.
            try
            {
                var prop = w.GetProperty("Speed Limit");
                if (prop != null) w.SetValueFloat("Speed Limit", kmh);
            }
            catch (Exception) { }
        }

        // ------------------------------------------------------------------ the drive loop

        public void Tick(int tick)
        {
            foreach (var player in MySession.Static.Players.GetOnlinePlayers())
            {
                try { DriveOne(player, tick); }
                catch (Exception e) { Log.Warn(e, "GwTracks: drive failed for " + player.DisplayName); }
            }

            // Anyone who got out, switched off, or drove away: hand their wheels back to the game.
            foreach (var kv in m_states.ToList())
            {
                if (kv.Value.SeenTick == tick) continue;
                Release(kv.Value);
                if (tick - kv.Value.SeenTick > 3600) m_states.Remove(kv.Key);
            }
        }

        void DriveOne(IMyPlayer player, int tick)
        {
            var seat = Seat(player);
            if (seat == null || !seat.CanControlShip || !seat.IsWorking) return;
            var grid = seat.CubeGrid as MyCubeGrid;
            if (grid == null || grid.Physics == null || grid.IsStatic || grid.Closed) return;

            var st = State(grid, tick);
            var entry = m_plugin.Book.Get(grid.EntityId);

            // A [Tracks] switch on an unregistered vehicle sets it up without typing anything.
            if (entry == null && st.Switch != null && MayUse(player, grid) == null && Cfg.Default != null)
            {
                entry = new TankEntry { Mode = Cfg.Default.Name, Drive = true, Name = grid.DisplayName };
                m_plugin.Book.Tanks[grid.EntityId] = entry;
                m_plugin.MarkDirty();
                int n = ApplyPreset(grid, Cfg.Default);
                Notify(player, "Tracks set up: " + Cfg.Default.Label + " (" + n + " wheels)");
                st = State(grid, tick);
            }
            // [Tracks Mode] block toggled from the toolbar: next mode (registers the vehicle if needed).
            if (st.ModeBlock != null && st.ModeBlock.Enabled != st.ModeBlockWasOn)
            {
                st.ModeBlockWasOn = st.ModeBlock.Enabled;
                var next = Cfg.Next(entry != null ? entry.Mode : null);
                if (next != null && MayUse(player, grid) == null)
                {
                    if (entry == null) { entry = new TankEntry { Drive = true, Name = grid.DisplayName }; m_plugin.Book.Tanks[grid.EntityId] = entry; }
                    entry.Mode = next.Name;
                    m_plugin.MarkDirty();
                    ApplyPreset(grid, next);
                    st = State(grid, tick);
                    Notify(player, "Tracks mode: " + next.Label);
                }
            }

            // Not set up and auto-detect off: leave it alone. "!tracks off" registers a vehicle with Drive = false.
            if (entry == null && !Cfg.AutoDetect) return;
            bool on = (entry == null || entry.Drive) && (st.Switch == null || st.Switch.Enabled);
            if (!on) return;
            if (st.Wheels.Count == 0 || st.Wheels.Count > Cfg.MaxWheels) return;

            // Sort the track wheels by side. Steering vanilla wheels only count (half-track), they are never pushed.
            var com = seat.CenterOfMass;
            var rightDir = seat.WorldMatrix.Right;
            var sides = new List<int>(st.Wheels.Count);
            var steers = new List<bool>(st.Wheels.Count);
            var live = new List<IMyMotorSuspension>(st.Wheels.Count);
            foreach (var w in st.Wheels)
            {
                if (w.Closed || !w.IsAttached || !w.IsWorking) continue;
                live.Add(w);
                sides.Add(Drive.Side(Vector3D.Dot(w.GetPosition() - com, rightDir), w.CubeGrid.GridSize));
                steers.Add(false);
            }
            for (int i = 0; i < st.SteeringWheels; i++) { sides.Add(0); steers.Add(true); }
            var kind = Classify.Of(sides, steers, Cfg.MinTrackWheelsPerSide);
            if (kind == VehicleKind.Wheeled) return;     // a normal car: the game drives it

            st.SeenTick = tick;
            var move = seat.MoveIndicator;               // X: A/D or left stick sideways (right +), Z: W/S or stick forward (forward -)
            float forward = -move.Z, turn = move.X;
            var preset = entry != null ? (Cfg.Find(entry.Mode) ?? Cfg.Default) : null;
            float strength = Drive.TurnFor(entry, preset, Cfg.AutoTurn);
            if (kind == VehicleKind.HalfTrack) strength *= Cfg.HalfTrackTurnFactor;
            float left, right;
            if (!Drive.Mix(forward, turn, strength, Cfg.SwapTurn, out left, out right))
            {
                Release(st);                             // no turn input: the game drives the wheels normally
                return;
            }

            // Only track wheels get pushed. A half-track's vanilla front wheels steer as normal.
            for (int i = 0; i < live.Count; i++)
            {
                Send(st, live[i], Drive.ForWheel(sides[i], forward, left, right, Cfg.OverrideMode));
            }
        }

        TankState State(MyCubeGrid grid, int tick)
        {
            TankState st;
            if (!m_states.TryGetValue(grid.EntityId, out st)) { st = new TankState(); m_states[grid.EntityId] = st; }
            if (tick - st.ScannedTick < RescanTicks && st.Wheels.All(w => !w.Closed)) return st;

            st.ScannedTick = tick;
            st.Wheels = Wheels(grid);
            st.SteeringWheels = SteeringWheels(grid);
            foreach (var w in st.Wheels)   // leftover override from a save made mid-turn (see ClearStaleOverrides)
                if (!st.Sent.ContainsKey(w.EntityId) && w.PropulsionOverride != 0) { try { w.PropulsionOverride = 0; } catch (Exception) { } }
            var oldMode = st.ModeBlock;
            st.Switch = null; st.ModeBlock = null;
            foreach (var g in Group(grid))
                foreach (var b in g.GetFatBlocks())
                {
                    var f = b as IMyFunctionalBlock;
                    if (f == null || f is IMyMotorSuspension || string.IsNullOrEmpty(f.CustomName)) continue;
                    // Check the longer tag first: "[Tracks Mode]" also contains "[Tracks" but not "[Tracks]".
                    if (st.ModeBlock == null && f.CustomName.IndexOf(Cfg.ModeTag, StringComparison.OrdinalIgnoreCase) >= 0) st.ModeBlock = f;
                    else if (st.Switch == null && f.CustomName.IndexOf(Cfg.SwitchTag, StringComparison.OrdinalIgnoreCase) >= 0) st.Switch = f;
                }
            if (st.ModeBlock != null && st.ModeBlock != oldMode) st.ModeBlockWasOn = st.ModeBlock.Enabled;
            return st;
        }

        void Send(TankState st, IMyMotorSuspension w, float v)
        {
            float last;
            if (st.Sent.TryGetValue(w.EntityId, out last) && last == v) return;
            w.PropulsionOverride = v;
            st.Sent[w.EntityId] = v;
        }

        void Release(TankState st)
        {
            if (st.Sent.Count == 0) return;
            foreach (var w in st.Wheels)
            {
                float last;
                if (!st.Sent.TryGetValue(w.EntityId, out last) || last == 0) continue;
                try { if (!w.Closed) w.PropulsionOverride = 0; } catch (Exception) { }
            }
            st.Sent.Clear();
        }

        void Forget(long gridId)
        {
            TankState st;
            if (m_states.TryGetValue(gridId, out st)) { Release(st); st.ScannedTick = int.MinValue; }
        }

        /// <summary>
        /// After a restart: a world save made mid-turn keeps the wheels' propulsion override, which would make a parked tank
        /// creep by itself. Clears it on every track wheel in the world. Vanilla wheels are not touched.
        /// </summary>
        public int ClearStaleOverrides()
        {
            int n = 0;
            foreach (var e in MyEntities.GetEntities())
            {
                var g = e as MyCubeGrid;
                if (g == null || g.Closed) continue;
                foreach (var b in g.GetFatBlocks())
                {
                    var w = b as IMyMotorSuspension;
                    if (w == null || w.Closed || !IsTrack(w) || w.PropulsionOverride == 0) continue;
                    try { w.PropulsionOverride = 0; n++; } catch (Exception) { }
                }
            }
            return n;
        }

        public void ReleaseAll()
        {
            foreach (var st in m_states.Values) Release(st);
        }

        public int ActiveCount { get { return m_states.Values.Count(s => s.Sent.Count > 0); } }
    }
}
