// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game.Entity;
using VRage.Game.ModAPI;

namespace GwBundles.Core
{
    // One shared copy of the world lists that every module used to build for itself.
    //
    // Before: each of ~25 plugins walked the whole entity list (and the player list) on its own timer,
    // copying it each time. Now the first module that asks in a game tick builds the list, and every
    // other module, in this bundle or any other GW bundle, reuses it for the rest of that tick.
    // Grids are kept in a live set (added/removed as the game adds/removes them), so asking for
    // "all grids" costs nothing unless a grid actually spawned or despawned.
    //
    // The lists live in AppDomain data, which all GW bundles can see, and only hold game types,
    // so the bundles share them without depending on each other's DLLs.
    public static class GwShared
    {
        private const string Key = "GoldensWasteland.GwShared.v1";

        private static Dictionary<string, object> _store;
        public static Dictionary<string, object> Store
        {
            get
            {
                if (_store != null) return _store;
                lock (typeof(AppDomain))
                {
                    var d = AppDomain.CurrentDomain.GetData(Key) as Dictionary<string, object>;
                    if (d == null) { d = new Dictionary<string, object>(); AppDomain.CurrentDomain.SetData(Key, d); }
                    _store = d;
                    return d;
                }
            }
        }

        // ---- game thread ----
        private static int _gameThreadId = -1;
        internal static void MarkGameThread()
        {
            if (_gameThreadId == -1) _gameThreadId = Thread.CurrentThread.ManagedThreadId;
            lock (Store) { if (!Store.ContainsKey("gamethread")) Store["gamethread"] = _gameThreadId; }
        }
        public static bool OnGameThread
        {
            get
            {
                if (_gameThreadId == -1)
                {
                    object o; lock (Store) { if (Store.TryGetValue("gamethread", out o)) _gameThreadId = (int)o; }
                }
                return _gameThreadId != -1 && Thread.CurrentThread.ManagedThreadId == _gameThreadId;
            }
        }

        private static int Frame
        {
            get
            {
                var s = MySession.Static;
                return s != null ? s.GameplayFrameCounter : Environment.TickCount;
            }
        }

        private static T Get<T>(string k) where T : class
        {
            object o; return Store.TryGetValue(k, out o) ? o as T : null;
        }
        private static bool SameFrame(string k, int frame)
        {
            object o; return Store.TryGetValue(k, out o) && o is int && (int)o == frame;
        }

        // ---- all top-level entities, one copy per tick ----
        // Same contents as MyEntities.GetEntities(), safe to loop over while entities are added or removed.
        public static List<MyEntity> Entities
        {
            get
            {
                if (!OnGameThread) return MyEntities.GetEntities().ToList();
                var s = Store;
                lock (s)
                {
                    int f = Frame;
                    var list = Get<List<MyEntity>>("ent");
                    if (list != null && SameFrame("ent.f", f)) return list;
                    if (list == null) { list = new List<MyEntity>(4096); s["ent"] = list; }
                    list.Clear();
                    list.AddRange(MyEntities.GetEntities());
                    s["ent.f"] = f;
                    CountScan();
                    return list;
                }
            }
        }

        // ---- grids, kept live ----
        private sealed class GridSet
        {
            public object Session;
            public readonly HashSet<MyCubeGrid> Set = new HashSet<MyCubeGrid>();
            public List<MyCubeGrid> Snapshot = new List<MyCubeGrid>();
            public bool Dirty = true;
            public readonly List<MyPlanet> Planets = new List<MyPlanet>();
            public bool PlanetsDirty = true;
        }

        private static GridSet _grids;
        private static bool _hooked;

        private static GridSet EnsureGrids()
        {
            var sess = MySession.Static;
            if (_grids == null) _grids = new GridSet();
            if (!_hooked)
            {
                MyEntities.OnEntityAdd += OnAdd;
                MyEntities.OnEntityRemove += OnRemove;
                _hooked = true;
            }
            if (!ReferenceEquals(_grids.Session, sess))
            {
                // New world (or first use): fill from what is already loaded.
                lock (_grids)
                {
                    _grids.Set.Clear();
                    _grids.Planets.Clear();
                    _grids.Session = sess;
                    if (sess != null)
                        foreach (var e in MyEntities.GetEntities())
                        {
                            var g = e as MyCubeGrid;
                            if (g != null) _grids.Set.Add(g);
                        }
                    _grids.Dirty = true;
                    _grids.PlanetsDirty = true;
                }
            }
            return _grids;
        }

        private static void OnAdd(MyEntity e)
        {
            var gs = _grids; if (gs == null) return;
            if (e is MyCubeGrid) lock (gs) { if (gs.Set.Add((MyCubeGrid)e)) gs.Dirty = true; }
            else if (e is MyPlanet) gs.PlanetsDirty = true;
        }

        private static void OnRemove(MyEntity e)
        {
            var gs = _grids; if (gs == null) return;
            if (e is MyCubeGrid) lock (gs) { if (gs.Set.Remove((MyCubeGrid)e)) gs.Dirty = true; }
            else if (e is MyPlanet) gs.PlanetsDirty = true;
        }

        // Every grid in the world. The list is rebuilt only when a grid spawned or despawned.
        // Loops still check Closed / MarkedForClose / Physics as before.
        public static List<MyCubeGrid> Grids
        {
            get
            {
                if (!OnGameThread) return MyEntities.GetEntities().OfType<MyCubeGrid>().ToList();
                var gs = EnsureGrids();
                lock (gs)
                {
                    if (gs.Dirty)
                    {
                        // New list rather than refilling: a caller may still be looping over the old one.
                        gs.Snapshot = new List<MyCubeGrid>(gs.Set);
                        gs.Dirty = false;
                    }
                    return gs.Snapshot;
                }
            }
        }

        public static List<MyPlanet> Planets
        {
            get
            {
                if (!OnGameThread) return MyEntities.GetEntities().OfType<MyPlanet>().ToList();
                var gs = EnsureGrids();
                if (gs.PlanetsDirty)
                {
                    gs.Planets.Clear();
                    foreach (var e in Entities) { var p = e as MyPlanet; if (p != null) gs.Planets.Add(p); }
                    gs.PlanetsDirty = false;
                }
                return gs.Planets;
            }
        }

        // ---- players, one copy per tick ----
        public static List<MyPlayer> OnlinePlayers
        {
            get
            {
                var sess = MySession.Static;
                if (sess == null || sess.Players == null) return new List<MyPlayer>();
                if (!OnGameThread) return sess.Players.GetOnlinePlayers().ToList();
                var s = Store;
                lock (s)
                {
                    int f = Frame;
                    var list = Get<List<MyPlayer>>("pl");
                    if (list != null && SameFrame("pl.f", f)) return list;
                    if (list == null) { list = new List<MyPlayer>(64); s["pl"] = list; }
                    list.Clear();
                    list.AddRange(sess.Players.GetOnlinePlayers());
                    s["pl.f"] = f;
                    return list;
                }
            }
        }

        // Drop-in for MyAPIGateway.Players.GetPlayers(list, filter): adds matching players to the list.
        public static void GetPlayers(List<IMyPlayer> into, Func<IMyPlayer, bool> collect = null)
        {
            if (into == null || MyAPIGateway.Players == null) return;
            if (!OnGameThread) { MyAPIGateway.Players.GetPlayers(into, collect); return; }
            List<IMyPlayer> all;
            var s = Store;
            lock (s)
            {
                int f = Frame;
                all = Get<List<IMyPlayer>>("ipl");
                if (all == null || !SameFrame("ipl.f", f))
                {
                    if (all == null) { all = new List<IMyPlayer>(64); s["ipl"] = all; }
                    all.Clear();
                    MyAPIGateway.Players.GetPlayers(all);
                    s["ipl.f"] = f;
                }
            }
            foreach (var p in all) if (collect == null || collect(p)) into.Add(p);
        }

        // ---- stats for !gw... status ----
        private static void CountScan()
        {
            object o; Store.TryGetValue("scans", out o);
            Store["scans"] = (o is long ? (long)o : 0L) + 1;
        }
        public static long EntityScans { get { object o; lock (Store) { Store.TryGetValue("scans", out o); } return o is long ? (long)o : 0L; } }

        // Every module in every GW bundle takes a number from here, so their once-a-second jobs
        // start on different ticks instead of all landing on the same one.
        public static int TakeSlot()
        {
            lock (Store)
            {
                object o; Store.TryGetValue("slot", out o);
                int n = o is int ? (int)o : 0;
                Store["slot"] = n + 1;
                return n;
            }
        }
    }
}
