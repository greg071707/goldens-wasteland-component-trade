// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Game.Entities;
using Sandbox.Game.GameSystems;
using VRageMath;

namespace GwWheelStow
{
    // Working with vehicles the Concealment plugin hides (see ConcealmentBridge).
    public partial class WheelStowPlugin
    {
        // A hidden station this close to a vehicle may be its floor: it is shown along with the vehicle, and a
        // vehicle is never let go while one is still hidden this close. A hidden ship or vehicle touching it
        // (within MovingNeighbourMargin) could be what it stands on, so then the vehicle is not stowed.
        private const double NeighbourMargin = 25;
        private const double MovingNeighbourMargin = 5;

        private readonly Queue<long> _recentReveals = new Queue<long>();   // tick of every group shown in the last second
        private readonly HashSet<long> _revealWanted = new HashSet<long>(); // grids of hidden vehicles an admin asked to put back

        private void PruneRevealWindow()
        {
            while (_recentReveals.Count > 0 && _recentReveals.Peek() <= _tick - 60) _recentReveals.Dequeue();
        }

        // True while fewer than MaxRevealsPerSecond groups were shown in the last second.
        private bool RevealBudget()
        {
            return _recentReveals.Count < Math.Max(1, Config.MaxRevealsPerSecond);
        }

        private static HashSet<long> Ids(List<MyCubeGrid> grids)
        {
            return new HashSet<long>(grids.Select(g => g.EntityId));
        }

        // Hidden stations within NeighbourMargin of the vehicle (not the vehicle itself).
        private List<MyCubeGrid> HiddenFloors(List<MyCubeGrid> grids)
        {
            var box = Box(grids);
            box.Inflate(NeighbourMargin);
            return _conceal.HiddenNear(box, _tick, Ids(grids)).Where(g => g.IsStatic).ToList();
        }

        // Hidden ships or vehicles touching the vehicle.
        private List<MyCubeGrid> HiddenMovers(List<MyCubeGrid> grids)
        {
            var box = Box(grids);
            box.Inflate(MovingNeighbourMargin);
            return _conceal.HiddenNear(box, _tick, Ids(grids)).Where(g => !g.IsStatic).ToList();
        }

        // Something has to be shown before this vehicle can be worked on: the vehicle, or a station next to it.
        private bool NeedsReveal(List<MyCubeGrid> grids)
        {
            return grids.Any(ConcealmentBridge.LooksConcealed) || HiddenFloors(grids).Count > 0;
        }

        // Shows a hidden vehicle and the hidden stations next to it through Concealment, so the vehicle can be
        // worked on in this same tick. The planet builds its collision under the vehicle first, and the stations
        // are shown before the vehicle, so nothing shown can fall before it is held. When stowing, a vehicle is
        // left alone if a hidden ship or vehicle touches it, or if a station group next to it has a ship docked
        // (only stations are ever shown besides the vehicle itself). Returns false, with a reason, if anything
        // could not be shown; the vehicle then stays as it was (hidden, or held as a station).
        private bool RevealForWork(List<MyCubeGrid> grids, bool forRestore, out string why)
        {
            why = null;
            var selfHidden = grids.Where(ConcealmentBridge.LooksConcealed).ToList();
            var floors = HiddenFloors(grids);
            if (selfHidden.Count == 0 && floors.Count == 0) return true;
            if (!_conceal.CanReveal) { why = "Concealment hides it and its list could not be read"; return false; }
            if (!forRestore && HiddenMovers(grids).Count > 0) { why = "a hidden ship or vehicle is right next to it"; return false; }

            var own = selfHidden.Count > 0 ? _conceal.GroupsHolding(selfHidden) : new List<object>();
            if (selfHidden.Count > 0 && own.Count == 0) { why = "Concealment does not list it as hidden"; return false; }
            var others = new List<object>();
            if (floors.Count > 0)
            {
                foreach (var grp in _conceal.GroupsHolding(floors))
                    if (!own.Contains(grp)) others.Add(grp);
                if (others.Count == 0) { why = "a station next to it has its physics off and Concealment does not list it"; return false; }
                if (!forRestore)
                {
                    // Only groups that are all stations (a docked ship would be shown too).
                    foreach (var grp in others)
                    {
                        var members = _conceal.GridsOf(grp);
                        if (members.Any(m => !m.IsStatic)) { why = "a ship is docked at the station next to it"; return false; }
                    }
                }
            }

            PrefetchUnder(grids);
            foreach (var grp in others)
            {
                if (!_conceal.Reveal(grp)) { why = "Concealment did not show the station next to it"; return false; }
                _recentReveals.Enqueue(_tick);
            }
            foreach (var grp in own)
            {
                if (!_conceal.Reveal(grp)) { why = "Concealment did not show it (it may be busy hiding it)"; return false; }
                _recentReveals.Enqueue(_tick);
            }
            if (grids.Any(g => !g.Closed && ConcealmentBridge.LooksConcealed(g))) { why = "Concealment did not show all of it"; return false; }
            if (HiddenFloors(grids).Count > 0) { why = "a station next to it is still hidden"; return false; }
            return true;
        }

        // Asks the planet to build its collision under every grid of the vehicle now (see Geometry.PrefetchPlanet).
        private static void PrefetchUnder(List<MyCubeGrid> grids)
        {
            foreach (var g in grids)
            {
                var box = g.PositionComp.WorldAABB;
                var c = box.Center;
                var gravity = MyGravityProviderSystem.CalculateNaturalGravityInPoint(c);
                if (gravity.LengthSquared() < 0.01f) continue;
                var down = Vector3D.Normalize(gravity);
                Geometry.PrefetchPlanet(c, c + down * (box.HalfExtents.Length() + 3));
            }
        }

        // Wheels waiting to be placed by jobs that have started.
        private int WheelsQueued()
        {
            int n = 0;
            foreach (var j in _jobs.Values) if (j.Stage == 0) n += j.ToPlace.Count;
            return n;
        }

        private static string NameOf(List<MyCubeGrid> grids)
        {
            return grids.Count == 0 ? "" : grids.OrderByDescending(g => g.BlocksCount).First().DisplayName ?? "";
        }
    }
}
