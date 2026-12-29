// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using GoldensWasteland.Water;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace GwWater
{
    // 1.8: "!water cob" shows a player where the water pushes the ship up (center of buoyancy) and where its weight pulls
    // (center of gravity), like the game's own center of mass display. That one is drawn by the player's own game, which a
    // server can't add to on Xbox, so these are two GPS markers of that player only. They follow the ship.
    public class BuoyancyMarks
    {
        public const string LiftName = "Center of buoyancy", WeightName = "Center of gravity";
        private const string Note = "GwWater: goes away with !water cob";      // how markers left over from a crash are found again
        private const double Far = 150;             // m from the ship: the markers go away
        private const int Lasts = 10 * 60 * 60;     // ticks: 10 minutes
        private const int Every = 20;               // ticks between two looks at a ship

        private class Mark
        {
            public long Player;
            public IMyCubeGrid Grid;
            public IMyGps Lift, Weight;
            public int Until;
        }

        private readonly WaterEngine _engine;
        private readonly Dictionary<long, Mark> _marks = new Dictionary<long, Mark>();
        private readonly List<IMyPlayer> _players = new List<IMyPlayer>();
        private readonly List<long> _gone = new List<long>();
        private int _tick;

        public BuoyancyMarks(WaterEngine engine) { _engine = engine; }

        public int Count { get { return _marks.Count; } }

        // ---------------------------------------------------------------- command

        public string Command(IMyPlayer player, string onOff)
        {
            bool on, had = _marks.ContainsKey(player.IdentityId);
            if (string.IsNullOrEmpty(onOff) || !WaterEngine.ParseBool(onOff, out on)) on = !had;
            Remove(player.IdentityId);
            if (!on) return had ? "Markers off." : "The markers are off. !water cob shows them.";
            var grid = GridOf(player);
            if (grid == null) return "Sit in your ship, or stand next to it (it must be yours or your faction's), and type !water cob.";
            return Show(player.IdentityId, grid);
        }

        // The ship the player sits in, else the nearest one within 50 m that belongs to him or his faction: the markers
        // must not become a way to follow other people's submarines.
        private static IMyCubeGrid GridOf(IMyPlayer player)
        {
            var seat = player.Controller == null || player.Controller.ControlledEntity == null ? null : player.Controller.ControlledEntity.Entity as IMyShipController;
            if (seat != null) return seat.CubeGrid;
            if (player.Character == null) return null;
            var pos = player.Character.WorldAABB.Center;
            var near = new BoundingSphereD(pos, WaterEngine.NearbyTankMeters);
            IMyCubeGrid best = null;
            double bestD = WaterEngine.NearbyTankMeters;
            foreach (var e in MyAPIGateway.Entities.GetTopMostEntitiesInSphere(ref near))
            {
                var g = e as IMyCubeGrid;
                if (g == null || g.IsStatic || g.Physics == null || !Friendly(g, player.IdentityId)) continue;
                var box = g.WorldAABB;
                double d = Vector3D.Distance(pos, Vector3D.Clamp(pos, box.Min, box.Max));
                if (d < bestD || best == null) { bestD = d; best = g; }
            }
            return best;
        }

        public static bool Friendly(IMyCubeGrid g, long player)
        {
            if (g.BigOwners.Count == 0 || g.BigOwners.Contains(player)) return true;
            var mine = MyAPIGateway.Session.Factions.TryGetPlayerFaction(player);
            if (mine == null) return false;
            foreach (var id in g.BigOwners)
            {
                var f = MyAPIGateway.Session.Factions.TryGetPlayerFaction(id);
                if (f != null && f.FactionId == mine.FactionId) return true;
            }
            return false;
        }

        public string Show(long player, IMyCubeGrid grid)
        {
            Vector3D weight, lift, up;
            bool afloat;
            double balance;
            if (grid != null && grid.IsStatic) return "This is a station. Markers only work on ships.";
            if (!_engine.Centers(grid, out weight, out lift, out up, out afloat, out balance)) return "No center of buoyancy here: there is no sea planet near, or this is not a ship.";
            Remove(player);
            var gps = MyAPIGateway.Session.GPS;
            var m = new Mark { Player = player, Grid = grid, Until = _tick + Lasts };
            m.Weight = gps.Create(WeightName, Note, weight, true, false);
            m.Weight.GPSColor = new Color(255, 200, 60);
            m.Lift = gps.Create(LiftName, Note, lift, true, false);
            m.Lift.GPSColor = new Color(70, 170, 255);
            m.Weight.UpdateHash();
            m.Lift.UpdateHash();
            gps.AddGps(player, m.Weight);
            gps.AddGps(player, m.Lift);
            _marks[player] = m;
            return Text(grid, weight, lift, up, afloat, balance);
        }

        // In words, for a screen on which the two markers lie on top of each other.
        public static string Text(IMyCubeGrid grid, Vector3D weight, Vector3D lift, Vector3D up, bool afloat, double balance)
        {
            Vector3D d = lift - weight;
            double high = Vector3D.Dot(d, up), aside = (d - up * high).Length();
            string s = string.Format(CultureInfo.InvariantCulture, "{0}: the blue marker is the center of buoyancy (the water pushes up there), the yellow one the center of gravity. Buoyancy is {1:0.0} m {2} the weight{3}{4}. ",
                grid.DisplayName, Math.Abs(high), high >= 0 ? "above" : "below", aside >= 0.1 ? string.Format(CultureInfo.InvariantCulture, " and {0:0.0} m to the side", aside) : "", afloat ? "" : " (shown for the whole ship under water, because the water does not push it up right now)");
            s += balance >= 0.05 ? "Good balance: it stays upright under water, too." : "Top-heavy: it can roll over under water. Put heavy blocks lower.";
            if (afloat && high < 0) s += " (At the surface it is normal that the push is below the weight.)";
            return s + " Type !water cob again to switch the markers off.";
        }

        // ---------------------------------------------------------------- every tick

        public void Update()
        {
            _tick++;
            if (_marks.Count == 0 || _tick % Every != 0) return;
            _players.Clear();
            MyAPIGateway.Players.GetPlayers(_players);
            _gone.Clear();
            foreach (var m in _marks.Values)
            {
                IMyPlayer who = null;
                foreach (var p in _players) if (p.IdentityId == m.Player) who = p;
                if (who == null || _tick > m.Until || !Near(who, m.Grid) || !Follow(m)) _gone.Add(m.Player);
            }
            _players.Clear();
            foreach (var id in _gone) Remove(id);
        }

        private static bool Near(IMyPlayer p, IMyCubeGrid g)
        {
            if (g == null || g.MarkedForClose || g.Closed) return false;
            var pos = p.GetPosition();
            var box = g.WorldAABB;
            return Vector3D.Distance(pos, Vector3D.Clamp(pos, box.Min, box.Max)) <= Far;
        }

        // Moves the markers with the ship, a little ahead of it: the message takes time to arrive. false = no ship any more.
        public bool Follow(long player) { Mark m; return _marks.TryGetValue(player, out m) && Follow(m); }

        private bool Follow(Mark m)
        {
            Vector3D weight, lift, up;
            bool afloat;
            double balance;
            if (!_engine.Centers(m.Grid, out weight, out lift, out up, out afloat, out balance)) return false;
            Vector3D ahead = m.Grid.Physics.LinearVelocity * (Every / 120f);
            Move(m.Player, m.Weight, weight + ahead);
            Move(m.Player, m.Lift, lift + ahead);
            return true;
        }

        private static void Move(long player, IMyGps g, Vector3D to)
        {
            if (Vector3D.DistanceSquared(g.Coords, to) < 0.05 * 0.05) return;
            // the game finds the marker by its old hash and gives it the new place
            g.Coords = to;
            MyAPIGateway.Session.GPS.ModifyGps(player, g);
            g.UpdateHash();
        }

        // ---------------------------------------------------------------- away with them

        public void Remove(long player)
        {
            Mark m;
            if (!_marks.TryGetValue(player, out m)) return;
            _marks.Remove(player);
            var gps = MyAPIGateway.Session == null ? null : MyAPIGateway.Session.GPS;
            if (gps == null) return;
            gps.RemoveGps(player, m.Weight.Hash);
            gps.RemoveGps(player, m.Lift.Hash);
        }

        public void Clear()
        {
            foreach (var id in new List<long>(_marks.Keys)) Remove(id);
        }

        // Markers are saved with the world. After a crash, or a restart from an autosave, nobody would take them away.
        public int RemoveOld()
        {
            if (MyAPIGateway.Session == null || MyAPIGateway.Players == null) return 0;
            int n = 0;
            var everybody = new List<IMyIdentity>();
            MyAPIGateway.Players.GetAllIdentites(everybody);
            foreach (var who in everybody)
                foreach (var g in new List<IMyGps>(MyAPIGateway.Session.GPS.GetGpsList(who.IdentityId)))
                    if (g.Description == Note && (g.Name == LiftName || g.Name == WeightName)) { MyAPIGateway.Session.GPS.RemoveGps(who.IdentityId, g.Hash); n++; }
            return n;
        }
    }
}
