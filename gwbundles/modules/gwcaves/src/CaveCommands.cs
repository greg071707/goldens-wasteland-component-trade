// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Linq;
using Sandbox.ModAPI;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwCaves
{
    [Category("caves")]
    [GwBundles.Core.GwLateCommands]
    internal class CaveCommands : CommandModule
    {
        [Command("nearest", "Adds a GPS marker to the nearest cave entrance.")]
        [Permission(MyPromoteLevel.None)]
        public void Nearest()
        {
            var p = CavesPlugin.Instance;
            var player = Context.Player;
            if (player == null) { Context.Respond("Run this in game."); return; }
            if (!p.Config.PlayersCanFindCaves && player.PromoteLevel < MyPromoteLevel.Admin) { Context.Respond("Cave finding is off on this server. Go exploring!"); return; }
            var pos = player.GetPosition();
            string bestName = null; Vector3D best = Vector3D.Zero; double bestD = double.MaxValue;
            foreach (var planet in p.CavePlanets())
            {
                PlanetCaves pc;
                if (p.Saved == null || !p.Saved.Planets.TryGetValue(CavesPlugin.MapId(planet), out pc) || !pc.Done) continue;
                var centre = planet.PositionComp.GetPosition();
                foreach (var sys in pc.Systems)
                    foreach (var e in sys.Entrances)
                    {
                        var w = centre + new Vector3D(e[0], e[1], e[2]);
                        double d = Vector3D.Distance(w, pos);
                        if (d < bestD) { bestD = d; best = w; bestName = sys.Name; }
                    }
            }
            if (bestName == null) { Context.Respond("No caves found yet."); return; }
            AddGps(player.IdentityId, "Cave: " + bestName, best);
            Context.Respond("Nearest cave entrance: " + bestName + ", " + (bestD / 1000).ToString("0.0") + " km away. Added to your GPS.");
        }

        [Command("status", "Shows whether the caves are carved.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var p = CavesPlugin.Instance;
            if (p.Saved == null) { Context.Respond("GwCaves state file is unreadable; see the Torch log."); return; }
            if (p.Saved.Planets.Count == 0) { Context.Respond("No caves planned yet (they are made at the next server start)."); return; }
            foreach (var pc in p.Saved.Planets.Values)
            {
                double vol = pc.Prims.Sum(x => x.Volume());
                Context.Respond(pc.MapId + ": " + pc.Systems.Count + " cave systems, " +
                                pc.Systems.Sum(s => s.Large) + " large + " + pc.Systems.Sum(s => s.Small) + " small chambers, " +
                                pc.Systems.Sum(s => s.Entrances.Count) + " entrances, " + (vol / 1e6).ToString("0.0") + " million m3. " +
                                (pc.Done ? "Carved " + pc.CarvedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + "." :
                                    "Carving " + pc.BlocksDone + "/" + pc.BlocksTotal + " blocks, continues next restart."));
            }
        }

        [Command("list", "Adds a GPS marker for every cave entrance to you (admin).")]
        [Permission(MyPromoteLevel.Admin)]
        public void List()
        {
            var p = CavesPlugin.Instance;
            int n = 0;
            foreach (var planet in p.CavePlanets())
            {
                PlanetCaves pc;
                if (p.Saved == null || !p.Saved.Planets.TryGetValue(CavesPlugin.MapId(planet), out pc)) continue;
                var centre = planet.PositionComp.GetPosition();
                foreach (var sys in pc.Systems)
                {
                    int k = 0;
                    foreach (var e in sys.Entrances)
                    {
                        var w = centre + new Vector3D(e[0], e[1], e[2]);
                        k++;
                        if (Context.Player != null) AddGps(Context.Player.IdentityId, "Cave: " + sys.Name + " #" + k, w);
                        Context.Respond(sys.Name + " #" + k + ": GPS:" + sys.Name + " " + k + ":" + w.X.ToString("0") + ":" + w.Y.ToString("0") + ":" + w.Z.ToString("0") + ":");
                        n++;
                    }
                }
            }
            Context.Respond(n + " cave entrances" + (Context.Player != null ? " added to your GPS." : "."));
        }

        [Command("recarve", "Carves the planned caves again (fixes caves lost in a crash). Players nearby must rejoin. Add confirm.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Recarve()
        {
            if (Context.Args.Count == 0 || !Context.Args[0].Equals("confirm", StringComparison.OrdinalIgnoreCase))
            {
                Context.Respond("This re-carves every cave now, which can freeze the server for a minute or more, and players near a cave must rejoin to see it. " +
                                "Restarting the server does the same check by itself. To do it now: !caves recarve confirm");
                return;
            }
            var p = CavesPlugin.Instance;
            if (p.Saved == null) { Context.Respond("GwCaves state file is unreadable; see the Torch log."); return; }
            foreach (var planet in p.CavePlanets())
            {
                PlanetCaves pc;
                if (!p.Saved.Planets.TryGetValue(CavesPlugin.MapId(planet), out pc)) continue;
                pc.Done = false; pc.BlocksDone = 0;
                CaveCells.Write(p.CellsPath, p.Saved);
                var r = new CaveCarver(planet, pc).Carve(DateTime.UtcNow.AddSeconds(Math.Max(10, p.Config.MaxCarveSecondsPerStartup)));
                Context.Respond(r);
            }
            p.SaveState();
        }

        private static void AddGps(long identityId, string name, Vector3D pos)
        {
            try
            {
                var gps = MyAPIGateway.Session.GPS.Create(name, "Cave entrance (GwCaves)", pos, true, false);
                MyAPIGateway.Session.GPS.AddGps(identityId, gps);
            }
            catch (Exception e) { CavesPlugin.Log.Warn(e, "GwCaves could not add a GPS marker."); }
        }
    }
}
