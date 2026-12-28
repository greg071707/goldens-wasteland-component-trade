// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using VRage.Game.Entity;

namespace GwCleanup
{
    // Saved to Instance/GwCleanupPvp.json so a server restart during PvP keeps the lockdown
    // and still knows which blocks to switch back on afterwards.
    public class PvpState
    {
        public bool Active;
        public DateTime StartedUtc;
        // Entity ids of blocks that were ON when !pvp ran. Only these come back on at !pvpoff.
        public List<long> WasOn = new List<long>();
        // Same blocks by grid name + position + block type, so a block still comes back on if its grid
        // got a new entity id during PvP (hangar save/load, !fixship cut-and-paste).
        public List<BlockRef> WasOnRefs = new List<BlockRef>();
    }

    public class BlockRef
    {
        public long Id;
        public string Grid;
        public int X, Y, Z;
        public string Def;

        public static BlockRef Of(MyFunctionalBlock b)
        {
            return new BlockRef
            {
                Id = b.EntityId,
                Grid = b.CubeGrid != null ? b.CubeGrid.DisplayName : "",
                X = b.Min.X, Y = b.Min.Y, Z = b.Min.Z,
                Def = b.BlockDefinition.Id.ToString()
            };
        }

        public string Key() { return (Grid ?? "") + "|" + X + "," + Y + "," + Z + "|" + Def; }
    }

    // !pvp: welders, drills, refineries, assemblers, projectors, lights and pistons are switched off
    // and kept off (switched off again if anyone turns them on) until !pvpoff.
    // !pvpoff: switches back on only the blocks that were on before !pvp.
    public class PvpLockdown
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly CleanupPlugin _plugin;
        private readonly string _path;
        private PvpState _state = new PvpState();
        private HashSet<long> _wasOn = new HashSet<long>();
        private List<BlockRef> _wasOnRefs = new List<BlockRef>();

        // Blocks being held off. Rechecked every second; the whole world is rescanned
        // every RescanSeconds to pick up blocks built, pasted or loaded during PvP.
        private List<MyFunctionalBlock> _held = new List<MyFunctionalBlock>();
        private DateTime _nextHold = DateTime.MinValue;
        private DateTime _nextRescan = DateTime.MinValue;
        private const int RescanSeconds = 15;

        public int ForcedOffCount; // times a player turned a locked block back on and it was switched off again

        public PvpLockdown(CleanupPlugin plugin, string storagePath)
        {
            _plugin = plugin;
            _path = Path.Combine(storagePath, "GwCleanupPvp.json");
            if (File.Exists(_path))
            {
                try { _state = JsonConvert.DeserializeObject<PvpState>(File.ReadAllText(_path)) ?? new PvpState(); }
                catch (Exception e) { Log.Warn(e, "GwCleanup could not read GwCleanupPvp.json; PvP lockdown starts as off."); _state = new PvpState(); }
            }
            if (_state.WasOn == null) _state.WasOn = new List<long>();
            if (_state.WasOnRefs == null) _state.WasOnRefs = new List<BlockRef>();
            _wasOn = new HashSet<long>(_state.WasOn);
            _wasOnRefs = _state.WasOnRefs;
            if (_state.Active) Log.Info("GwCleanup: PvP lockdown was active before the restart; it stays on (" + _wasOn.Count + " blocks to restore later).");
        }

        public bool Active { get { return _state.Active; } }

        private void Save()
        {
            try
            {
                _state.WasOn = _wasOn.ToList();
                _state.WasOnRefs = _wasOnRefs;
                File.WriteAllText(_path, JsonConvert.SerializeObject(_state, Formatting.Indented));
            }
            catch (Exception e) { Log.Warn(e, "GwCleanup could not save GwCleanupPvp.json."); }
        }

        // Which blocks the lockdown covers. Survival kits are left alone so players can still respawn.
        public static bool Covered(MyFunctionalBlock b)
        {
            if (b is Sandbox.ModAPI.Ingame.IMyShipWelder) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyShipDrill) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyProjector) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyLightingBlock) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyPistonBase) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyRefinery || b is Sandbox.ModAPI.Ingame.IMyAssembler)
                return b.BlockDefinition.Id.TypeId.ToString().IndexOf("SurvivalKit", StringComparison.OrdinalIgnoreCase) < 0;
            return false;
        }

        private static string Kind(MyFunctionalBlock b)
        {
            if (b is Sandbox.ModAPI.Ingame.IMyShipWelder) return "welders";
            if (b is Sandbox.ModAPI.Ingame.IMyShipDrill) return "drills";
            if (b is Sandbox.ModAPI.Ingame.IMyProjector) return "projectors";
            if (b is Sandbox.ModAPI.Ingame.IMyLightingBlock) return "lights";
            if (b is Sandbox.ModAPI.Ingame.IMyPistonBase) return "pistons";
            if (b is Sandbox.ModAPI.Ingame.IMyRefinery) return "refineries";
            return "assemblers";
        }

        private static List<MyFunctionalBlock> FindCovered()
        {
            var list = new List<MyFunctionalBlock>();
            foreach (var entity in MyEntities.GetEntities().ToList())
            {
                var grid = entity as MyCubeGrid;
                if (grid == null || grid.Closed || grid.MarkedForClose || grid.Physics == null || grid.IsPreview) continue;
                foreach (var fat in grid.GetFatBlocks())
                {
                    var b = fat as MyFunctionalBlock;
                    if (b != null && !b.Closed && Covered(b)) list.Add(b);
                }
            }
            return list;
        }

        private static string Counts(IEnumerable<MyFunctionalBlock> blocks)
        {
            var groups = blocks.GroupBy(Kind).OrderBy(g => g.Key).Select(g => g.Count() + " " + g.Key).ToList();
            return groups.Count == 0 ? "nothing" : string.Join(", ", groups);
        }

        // !pvp
        public string Start()
        {
            if (MySession.Static == null) return "World not ready.";
            var all = FindCovered();

            if (_state.Active)
            {
                // Already on: do NOT record again, or blocks we switched off would be remembered as "off before PvP".
                var stray = all.Where(b => b.Enabled).ToList();
                foreach (var b in stray) b.Enabled = false;
                _held = all;
                return "PvP lockdown is already ON (since " + _state.StartedUtc.ToString("HH:mm") + " UTC). " +
                       (stray.Count > 0 ? "Switched off " + stray.Count + " blocks that were on again." : "Nothing to change.");
            }

            var on = all.Where(b => b.Enabled).ToList();
            _wasOn = new HashSet<long>(on.Select(b => b.EntityId));
            _wasOnRefs = on.Select(BlockRef.Of).ToList();
            _state.Active = true;
            _state.StartedUtc = DateTime.UtcNow;
            Save(); // save the list BEFORE switching, so a crash can't lose it

            foreach (var b in on)
            {
                try { b.Enabled = false; }
                catch (Exception e) { Log.Warn(e, "GwCleanup could not switch off block " + b.EntityId); }
            }
            _held = all;
            _nextHold = DateTime.UtcNow.AddSeconds(1);
            _nextRescan = DateTime.UtcNow.AddSeconds(RescanSeconds);
            ForcedOffCount = 0;

            var text = "PvP lockdown ON. Switched off " + Counts(on) + " (" + on.Count + " blocks, will come back on at !pvpoff). " +
                       (all.Count - on.Count) + " were already off and will stay off.";
            Log.Info(text);
            _plugin.PostPublic("PvP lockdown ON: switched off " + Counts(on) + ".");
            Broadcast("PvP has started. Welders, drills, refineries, assemblers, projectors, lights and pistons are switched off and stay off until PvP ends.");
            return text;
        }

        // !pvpoff
        public string Stop()
        {
            if (MySession.Static == null) return "World not ready.";
            if (!_state.Active) return "PvP lockdown is not on. Nothing to switch back on.";

            int restored = 0, gone = 0, moved = 0;
            var back = new List<MyFunctionalBlock>();
            var done = new HashSet<long>();

            // Blocks that exist now, by grid name + position + type, for blocks whose entity id changed.
            Dictionary<string, List<MyFunctionalBlock>> byKey = null;

            // Old state files (no refs) fall back to plain ids.
            var refs = _wasOnRefs.Count > 0 ? _wasOnRefs : _wasOn.Select(id => new BlockRef { Id = id }).ToList();
            foreach (var r in refs)
            {
                MyEntity ent;
                var b = MyEntities.TryGetEntityById(r.Id, out ent) ? ent as MyFunctionalBlock : null;
                if (b == null || b.Closed || b.MarkedForClose)
                {
                    b = null;
                    if (!string.IsNullOrEmpty(r.Def))
                    {
                        if (byKey == null)
                            byKey = FindCovered().GroupBy(x => BlockRef.Of(x).Key()).ToDictionary(g => g.Key, g => g.ToList());
                        List<MyFunctionalBlock> cands;
                        // Only when exactly one block matches, so two grids with the same name can't mix up.
                        if (byKey.TryGetValue(r.Key(), out cands) && cands.Count == 1 && !_wasOn.Contains(cands[0].EntityId))
                        {
                            b = cands[0];
                            moved++;
                        }
                    }
                    if (b == null) { gone++; continue; }
                }
                if (!done.Add(b.EntityId)) continue;
                try { b.Enabled = true; restored++; back.Add(b); }
                catch (Exception e) { Log.Warn(e, "GwCleanup could not switch on block " + b.EntityId); }
            }

            _state.Active = false;
            _wasOn.Clear();
            _wasOnRefs = new List<BlockRef>();
            _held.Clear();
            Save();

            var text = "PvP lockdown OFF. Switched back on " + Counts(back) + " (" + restored + " blocks). " +
                       "Blocks that were off before !pvp, or were built during PvP, stay off." +
                       (moved > 0 ? " " + moved + " of them were found on a grid that got a new id (hangar or !fixship)." : "") +
                       (gone > 0 ? " " + gone + " remembered blocks could not be found (destroyed, ground down, or the grid was renamed or moved into a same-named copy)." : "");
            Log.Info(text);
            _plugin.PostPublic("PvP lockdown OFF: switched back on " + restored + " blocks.");
            Broadcast("PvP is over. Blocks that were on before PvP are switched back on.");
            return text;
        }

        // !pvp status
        public string Status()
        {
            if (!_state.Active) return "PvP lockdown is OFF.";
            var mins = (int)(DateTime.UtcNow - _state.StartedUtc).TotalMinutes;
            return "PvP lockdown is ON (for " + mins + " min). " + _wasOn.Count + " blocks will come back on at !pvpoff. " +
                   "Holding " + _held.Count + " blocks off; switched off again " + ForcedOffCount + " times after players turned them on.";
        }

        // Called every tick from CleanupPlugin.Update (game thread).
        public void Tick()
        {
            if (!_state.Active || MySession.Static == null || !MySession.Static.Ready) return;
            var now = DateTime.UtcNow;

            if (now >= _nextRescan)
            {
                _nextRescan = now.AddSeconds(RescanSeconds);
                try { _held = FindCovered(); }
                catch (Exception e) { Log.Warn(e, "GwCleanup PvP rescan failed."); }
                _nextHold = now; // check the fresh list right away
            }

            if (now < _nextHold) return;
            _nextHold = now.AddSeconds(1);

            for (int i = _held.Count - 1; i >= 0; i--)
            {
                var b = _held[i];
                if (b == null || b.Closed || b.MarkedForClose) { _held.RemoveAt(i); continue; }
                if (!b.Enabled) continue;
                try { b.Enabled = false; ForcedOffCount++; }
                catch (Exception e) { Log.Warn(e, "GwCleanup could not hold block " + b.EntityId + " off."); }
            }
        }

        private static void Broadcast(string text)
        {
            try { MyVisualScriptLogicProvider.SendChatMessage(text, "Server", 0, "Red"); }
            catch (Exception e) { Log.Warn(e, "GwCleanup could not send the PvP chat message."); }
        }
    }
}
