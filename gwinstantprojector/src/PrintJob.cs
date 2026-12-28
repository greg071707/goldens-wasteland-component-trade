// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using NLog;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.ObjectBuilders.Components;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace GwInstantProjector
{
    // One running print: builds the projection of one projector block by block from the grid's storage.
    public class PrintJob
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly FieldInfo OriginalBuildersField =
            typeof(MyProjectorBase).GetField("m_originalGridBuilders", BindingFlags.Instance | BindingFlags.NonPublic);

        private struct Candidate
        {
            public MySlimBlock Preview;
            public int Subgrid;       // MGP subgrid index, 0 for vanilla
        }

        public readonly MyProjectorBase Projector;
        public readonly long StartedBy;      // identity id
        public readonly long OwnerAtStart;
        public readonly string ProjectorName;
        public bool UsesMgp { get; private set; }

        public int Placed { get; private set; }
        public int Welded { get; private set; }
        public string StopReason { get; private set; }
        public bool Finished { get { return StopReason != null; } }

        private readonly GwInstantProjectorConfig _cfg;
        private List<Candidate> _list = new List<Candidate>();
        private int _cursor;
        private double _budget;           // seconds of build time available
        private Storage _storage;
        private int _storageAgeTicks;
        private int _cooldownTicks;       // wait before starting the next scan cycle
        private int _idleTicks;
        private int _lastRemaining = int.MaxValue;
        private int _placedSinceChange;   // blocks placed since RemainingBlocks last changed (it is recounted every ~2 s)
        // Blocks this print placed or welded that are not finished yet (only when WaitForAllComponents is off,
        // or when a repair ran short). A print is not "done" while any of these are unfinished.
        private readonly HashSet<MySlimBlock> _unfinished = new HashSet<MySlimBlock>();
        private int _waitMsgTicks;
        private bool _cycleProgress;
        private int _cycleBlocked;        // buildable-looking blocks that failed for other reasons
        private int _cycleWaiting;        // blocks skipped because components are missing
        private readonly Dictionary<MyDefinitionId, int> _cycleNeeds = new Dictionary<MyDefinitionId, int>();
        private readonly Dictionary<string, int> _tmpMissing = new Dictionary<string, int>();
        public string LastWaiting { get; private set; } = "";

        public PrintJob(MyProjectorBase projector, long startedBy, GwInstantProjectorConfig cfg)
        {
            Projector = projector;
            StartedBy = startedBy;
            OwnerAtStart = projector.OwnerId;
            ProjectorName = projector.CustomName?.ToString() ?? projector.DisplayNameText;
            _cfg = cfg;
        }

        public long Owner { get { return Projector.OwnerId != 0 ? Projector.OwnerId : StartedBy; } }

        public void Stop(string reason)
        {
            if (StopReason == null) StopReason = reason;
        }

        // Called every game tick. 'actions' is the shared per-tick block budget for all jobs.
        public void Tick(ref int actions)
        {
            if (Finished) return;
            if (Projector == null || Projector.Closed || Projector.MarkedForClose) { Stop("the projector is gone"); return; }
            if (!Projector.Enabled || !Projector.IsWorking) { Stop("the projector was turned off or lost power"); return; }
            if (Projector.ProjectedGrid == null)
            {
                // Vanilla projectors drop the projection by themselves when the last block is placed. Frames
                // that are placed but not welded yet still get finished before the print reports done.
                bool wasFinishing = _lastRemaining - _placedSinceChange <= 1 && Placed + Welded > 0;
                // Frames this print placed are always finished before it stops.
                if (PruneUnfinished() > 0) { FinishFramesTick(ref actions); return; }
                Stop(wasFinishing ? "done" : "the projection was removed");
                return;
            }
            var remaining = ((IMyProjector)Projector).RemainingBlocks;
            if (remaining != _lastRemaining) { _lastRemaining = remaining; _placedSinceChange = 0; }

            _budget = Math.Min(_budget + 1.0 / 60.0, 2.0 + MaxCost());
            if (_waitMsgTicks > 0) _waitMsgTicks--;
            if (++_idleTicks > _cfg.IdleStopSeconds * 60) { Stop("nothing could be built for " + _cfg.IdleStopSeconds / 60 + " minutes" + (LastWaiting.Length > 0 ? " (still missing: " + LastWaiting + ")" : "")); return; }

            if (_cooldownTicks > 0) { _cooldownTicks--; return; }

            if (_cursor >= _list.Count)
            {
                if (_list.Count > 0) EndCycle();
                if (Finished || _cooldownTicks > 0) return;
                StartCycle();
                if (_list.Count == 0) { _cooldownTicks = 120; return; }
            }

            if (_storage == null || ++_storageAgeTicks > 300)
            {
                _storage = Storage.Collect(Projector.CubeGrid, Owner, StartedBy, _cfg.UseDockedGridStorage);
                _storageAgeTicks = 0;
            }

            int checks = 0;
            while (_cursor < _list.Count && checks < _cfg.ChecksPerTickPerJob && actions > 0)
            {
                var c = _list[_cursor];
                var cost = Cost(c.Preview);
                if (_budget < cost) break;     // wait for the timer
                _cursor++;
                checks++;
                if (c.Preview == null || c.Preview.CubeGrid == null || c.Preview.CubeGrid.Closed) continue;
                try
                {
                    double used;
                    if (Process(c, out used))
                    {
                        _budget -= used;
                        actions--;
                        _cycleProgress = true;
                        _idleTicks = 0;
                    }
                }
                catch (Exception e)
                {
                    _cycleBlocked++;
                    Log.Warn(e, "Print on '" + ProjectorName + "': error on block " + c.Preview.BlockDefinition?.Id);
                }
            }
        }

        private double MaxCost()
        {
            return Math.Max(_cfg.SecondsPerBlockLarge, _cfg.SecondsPerBlockSmall) * (_cfg.ScaleBySize ? Math.Max(1, _cfg.MaxSizeScale) : 1);
        }

        private double Cost(MySlimBlock preview)
        {
            if (preview?.BlockDefinition == null) return 0;
            var def = preview.BlockDefinition;
            double c = def.CubeSize == MyCubeSize.Large ? _cfg.SecondsPerBlockLarge : _cfg.SecondsPerBlockSmall;
            if (_cfg.ScaleBySize)
            {
                var s = def.Size;
                c *= Math.Min(Math.Max(1, s.X * s.Y * s.Z), Math.Max(1, _cfg.MaxSizeScale));
            }
            return c;
        }

        private void StartCycle()
        {
            _list.Clear();
            _cursor = 0;
            _cycleProgress = false;
            _cycleBlocked = 0;
            _cycleWaiting = 0;
            _cycleNeeds.Clear();

            UsesMgp = _cfg.UseMultigridProjector && MgpBridge.Available && MgpBridge.SubgridCount(Projector.EntityId) > 0;
            if (!UsesMgp && _cfg.UseMultigridProjector && MgpBridge.OwnsButNotReady(Projector.EntityId))
            {
                // Multigrid Projector handles this projector but hasn't scanned it yet. Building around it would
                // skip its rotor/piston handling, so leave the list empty and try again in 2 seconds.
                _storage = null;
                return;
            }
            var center = Projector.WorldMatrix.Translation;
            if (UsesMgp)
            {
                int n = MgpBridge.SubgridCount(Projector.EntityId);
                for (int i = 0; i < n; i++)
                {
                    var pg = MgpBridge.PreviewGrid(Projector.EntityId, i);
                    if (pg == null) continue;
                    foreach (var b in pg.CubeBlocks) _list.Add(new Candidate { Preview = b, Subgrid = i });
                }
            }
            else
            {
                var pg = Projector.ProjectedGrid;
                if (pg != null)
                    foreach (var b in pg.CubeBlocks) _list.Add(new Candidate { Preview = b, Subgrid = 0 });
            }
            // Build outward from the projector so blocks connect as early as possible.
            _list = _list.OrderBy(c => c.Subgrid)
                         .ThenBy(c => Vector3D.DistanceSquared(c.Preview.CubeGrid.GridIntegerToWorld(c.Preview.Position), center))
                         .ToList();
            _storage = null;
        }

        private void EndCycle()
        {
            if (_cycleWaiting == 0) LastWaiting = "";
            if (_cycleProgress) { _cooldownTicks = 0; return; }

            if (IsComplete() && PruneUnfinished() == 0) { Stop("done"); return; }

            // Nothing happened in a full pass: wait 2 seconds, then scan the projection again from the start
            // (clearing the list makes the next tick start a fresh pass); tell the player why.
            _cooldownTicks = 120;
            _list.Clear();
            _cursor = 0;
            if (_cycleWaiting > 0)
            {
                var sb = new StringBuilder();
                var storage = _storage ?? Storage.Collect(Projector.CubeGrid, Owner, StartedBy, _cfg.UseDockedGridStorage);
                foreach (var kv in _cycleNeeds.OrderByDescending(k => k.Value))
                {
                    var have = storage.Count(kv.Key);
                    if (have >= kv.Value) continue;
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(kv.Value - have).Append(' ').Append(ItemName(kv.Key));
                }
                LastWaiting = sb.ToString();
                if (_waitMsgTicks <= 0 && LastWaiting.Length > 0)
                {
                    _waitMsgTicks = _cfg.WaitingMessageSeconds * 60;
                    PrinterPlugin.Tell(this, "'" + ProjectorName + "' is waiting for components. Put these in the grid's cargo: " + LastWaiting, true);
                }
            }
            else if (_cycleBlocked > 0 && _waitMsgTicks <= 0)
            {
                _waitMsgTicks = _cfg.WaitingMessageSeconds * 60;
                PrinterPlugin.Tell(this, "'" + ProjectorName + "': " + _cycleBlocked + " blocks can't be placed yet (not connected, something in the way, or block/PCU limit).", true);
            }
        }

        public bool IsComplete()
        {
            if (UsesMgp)
            {
                int n = MgpBridge.SubgridCount(Projector.EntityId);
                if (n == 0) return false;
                for (int i = 0; i < n; i++)
                    if (!MgpBridge.IsSubgridComplete(Projector.EntityId, i)) return false;
                return true;
            }
            return ((IMyProjector)Projector).RemainingBlocks == 0;
        }

        public static string ItemName(MyDefinitionId id)
        {
            MyPhysicalItemDefinition d;
            if (MyDefinitionManager.Static.TryGetPhysicalItemDefinition(id, out d) && d != null) return d.DisplayNameText;
            return id.SubtypeName;
        }

        private void AddNeeds(Dictionary<MyDefinitionId, int> needs)
        {
            foreach (var kv in needs)
            {
                int n;
                _cycleNeeds.TryGetValue(kv.Key, out n);
                _cycleNeeds[kv.Key] = n + kv.Value;
            }
        }

        // Returns true when something was placed or welded; 'used' = build seconds spent.
        private bool Process(Candidate c, out double used)
        {
            used = 0;
            var preview = c.Preview;
            var def = preview.BlockDefinition;
            if (def == null) return false;

            MyCubeGrid builtGrid;
            MySlimBlock existing;
            bool buildable;

            if (UsesMgp)
            {
                var state = MgpBridge.BlockState(Projector.EntityId, c.Subgrid, preview.Position);
                builtGrid = MgpBridge.BuiltGrid(Projector.EntityId, c.Subgrid);
                // Look at the real grid first: MGP's state is refreshed in the background, so a block placed a
                // moment ago can still be reported as Buildable.
                existing = builtGrid?.GetCubeBlock(builtGrid.WorldToGridInteger(preview.CubeGrid.GridIntegerToWorld(preview.Position)));
                if (existing != null) buildable = false;
                else if (state == MgpBridge.StateBuildable) buildable = true;
                else return false;
            }
            else
            {
                builtGrid = Projector.CubeGrid;
                existing = builtGrid.GetCubeBlock(builtGrid.WorldToGridInteger(preview.CubeGrid.GridIntegerToWorld(preview.Position)));
                buildable = existing == null && Projector.CanBuild(preview, true) == BuildCheckResult.OK;
            }

            if (existing != null)
            {
                // Our own unfinished frames are always finished; other blocks only when FinishAndRepairBlocks is on.
                if (!_cfg.FinishAndRepairBlocks && !_unfinished.Contains(existing)) return false;
                if (existing.BlockDefinition?.Id != def.Id) return false;
                if (existing.IsFullIntegrity && existing.BuildLevelRatio >= 1f) return false;
                var before = existing.BuildLevelRatio;
                if (!WeldFromStorage(existing)) { TrackUnfinished(existing); return false; }
                TrackUnfinished(existing);
                Welded++;
                used = Cost(preview) * Math.Max(0.1, 1.0 - before);
                return true;
            }

            if (!buildable) return false;

            // All components there?
            var needs = Storage.Needs(def);
            if (!_storage.Has(needs, null))
            {
                _cycleWaiting++;
                AddNeeds(needs);
                if (_cfg.WaitForAllComponents) return false;
                // Need at least the first component to start a frame.
                if (def.Components == null || def.Components.Length == 0 || _storage.Count(def.Components[0].Definition.Id) < 1) return false;
            }

            // No frames where welding is not allowed (a safe zone may allow building but not welding).
            if (builtGrid == null || !MySessionComponentSafeZones.IsActionAllowed(builtGrid, MySafeZoneAction.Welding, 0L, MySession.Static.Players.TryGetSteamId(Owner)))
            { _cycleBlocked++; return false; }

            // World block and PCU limits, always (the game's BuildInternal does this too; CheckFullPcu only picks
            // whether the full PCU or the construction-stage PCU is counted). DLC ownership is checked by
            // MyCubeGrid.BuildBlockRequestInternal with the owner's Steam id.
            {
                string failed;
                var pcu = _cfg.CheckFullPcu ? def.PCU : MyCubeBlockDefinition.PCU_CONSTRUCTION_STAGE_COST;
                var limit = MySession.Static.IsWithinWorldLimits(out failed, Owner, def.GetLimitType(), pcu, 1, builtGrid?.BlocksCount ?? 0);
                if (limit != MySession.LimitResult.Passed) { _cycleBlocked++; return false; }
            }

            var placed = UsesMgp ? PlaceMgp(c, builtGrid) : PlaceVanilla(preview);
            if (placed == null) { _cycleBlocked++; return false; }

            // The frame is placed for free by the game: charge its share of the components so the total is exact.
            ChargeFrame(placed, needs);
            WeldFromStorage(placed);
            TrackUnfinished(placed);
            Placed++;
            _placedSinceChange++;
            used = Cost(preview);
            return true;
        }

        // The game places a new projected block as an empty frame. Whatever the frame already counts as
        // installed (normally one of the first component) is taken from storage here.
        private void ChargeFrame(MySlimBlock placed, Dictionary<MyDefinitionId, int> needs)
        {
            _tmpMissing.Clear();
            placed.GetMissingComponents(_tmpMissing);
            foreach (var kv in needs)
            {
                int missing;
                _tmpMissing.TryGetValue(kv.Key.SubtypeName, out missing);
                var installed = kv.Value - missing;
                if (installed > 0) _storage.Remove(kv.Key, installed);
            }
        }

        // Moves the missing components from storage into the block and welds it as far as they allow.
        private bool WeldFromStorage(MySlimBlock block)
        {
            // Same safe-zone rule as a welder held by the owner (checked before any component is moved).
            var ownerSteam = MySession.Static.Players.TryGetSteamId(Owner);
            if (!MySessionComponentSafeZones.IsActionAllowed(block.CubeGrid, MySafeZoneAction.Welding, 0L, ownerSteam)) { _cycleBlocked++; return false; }
            _tmpMissing.Clear();
            block.GetMissingComponents(_tmpMissing);
            if (_tmpMissing.Count > 0)
            {
                var needs = new Dictionary<MyDefinitionId, int>();
                foreach (var kv in _tmpMissing) needs[new MyDefinitionId(typeof(MyObjectBuilder_Component), kv.Key)] = kv.Value;
                if (!_storage.Has(needs, null))
                {
                    _cycleWaiting++;
                    AddNeeds(needs);
                    if (_cfg.WaitForAllComponents) return false;
                }
                foreach (var inv in _storage.Inventories)
                {
                    block.MoveItemsToConstructionStockpile(inv);
                    _tmpMissing.Clear();
                    block.GetMissingComponents(_tmpMissing);
                    if (_tmpMissing.Count == 0) break;
                }
            }
            var before = block.Integrity;
            block.IncreaseMountLevelToDesiredRatio(1f, Owner, null, 0f, false, MyOwnershipShareModeEnum.Faction);
            return block.Integrity > before || block.IsFullIntegrity;
        }

        // Multigrid Projector: let MGP place it (it knows which subgrid and handles rotor heads).
        // The projector is passed as the "builder": MGP accepts a non-welder block as builder.
        private MySlimBlock PlaceMgp(Candidate c, MyCubeGrid builtGrid)
        {
            if (builtGrid == null) return null;
            var cell = builtGrid.WorldToGridInteger(c.Preview.CubeGrid.GridIntegerToWorld(c.Preview.Position));
            if (builtGrid.GetCubeBlock(cell) != null) return null;   // something is already there: not ours to charge for
            Projector.Build(c.Preview, Owner, Projector.EntityId, false, Owner);
            var grid = MgpBridge.BuiltGrid(Projector.EntityId, c.Subgrid) ?? builtGrid;
            var slim = grid.GetCubeBlock(grid.WorldToGridInteger(c.Preview.CubeGrid.GridIntegerToWorld(c.Preview.Position)));
            return slim != null && slim.BlockDefinition?.Id == c.Preview.BlockDefinition.Id ? slim : null;
        }

        // Vanilla projector: the same steps as the game's MyProjectorBase.BuildInternal (SE 1.211), done
        // here because the game only accepts a character or a ship welder as the builder.
        private MySlimBlock PlaceVanilla(MySlimBlock preview)
        {
            var def = preview.BlockDefinition;
            var builtGrid = Projector.CubeGrid;
            var previewGrid = preview.CubeGrid;

            Quaternion blockQ, projQ;
            preview.Orientation.GetQuaternion(out blockQ);
            Projector.Orientation.GetQuaternion(out projQ);
            blockQ = Quaternion.Multiply(Projector.ProjectionRotationQuaternion, blockQ);
            blockQ = Quaternion.Multiply(projQ, blockQ);

            var pMin = preview.FatBlock != null ? preview.FatBlock.Min : preview.Position;
            var pMax = preview.FatBlock != null ? preview.FatBlock.Max : preview.Position;
            var a = builtGrid.WorldToGridInteger(previewGrid.GridIntegerToWorld(pMin));
            var b = builtGrid.WorldToGridInteger(previewGrid.GridIntegerToWorld(pMax));
            var center = builtGrid.WorldToGridInteger(previewGrid.GridIntegerToWorld(preview.Position));
            var location = new MyCubeGrid.MyBlockLocation(def.Id, Vector3I.Min(a, b), Vector3I.Max(a, b), center, blockQ, 0L, Owner);

            MyObjectBuilder_CubeBlock ob = null;
            var originals = OriginalBuildersField?.GetValue(Projector) as List<MyObjectBuilder_CubeGrid>;
            var first = originals != null && originals.Count > 0 ? originals[0] : null;
            if (first != null)
            {
                foreach (var cb in first.CubeBlocks)
                {
                    if (cb == null || (Vector3I)cb.Min != pMin || cb.GetId() != def.Id) continue;
                    ob = (MyObjectBuilder_CubeBlock)cb.Clone();
                    var bat = ob as MyObjectBuilder_BatteryBlock;
                    if (bat != null)
                    {
                        var bd = MyDefinitionManager.Static.GetCubeBlockDefinition(ob) as MyBatteryBlockDefinition;
                        if (bd != null) bat.CurrentStoredPower = bd.InitialStoredPowerRatio * bd.MaxStoredPower;
                    }
                    break;
                }
            }
            if (ob == null)
            {
                ob = preview.GetObjectBuilder();
                location.EntityId = MyEntityIdentifier.AllocateId();
            }
            else if (ob.EntityId != 0 && MyEntityIdentifier.ExistsById(ob.EntityId))
            {
                ob.EntityId = MyEntityIdentifier.AllocateId();
            }
            ob.ConstructionInventory = null;
            ob.BuiltBy = Owner;

            var steamId = MySession.Static.Players.TryGetSteamId(Owner);
            var gameInv = MySession.Static.GetComponent<MySessionComponentGameInventory>();
            var skin = gameInv != null ? gameInv.ValidateItem(preview.SkinSubtypeId, steamId) : MyStringHash.NullOrEmpty;
            ob.SkinSubtypeId = skin.String;
            var visuals = new MyCubeGrid.MyBlockVisuals(preview.ColorMaskHSV.PackHSVToUint(), skin);

            builtGrid.BuildBlockRequestInternal(visuals, location, ob, Projector.EntityId, false, Owner, steamId, true);

            var slim = builtGrid.GetCubeBlock(center);
            if (slim == null || slim.BlockDefinition?.Id != def.Id) return null;
            Projector.HideCube(preview);
            return slim;
        }

        private void TrackUnfinished(MySlimBlock b)
        {
            if (b == null) return;
            if (b.IsFullIntegrity && b.BuildLevelRatio >= 1f) _unfinished.Remove(b);
            else _unfinished.Add(b);
        }

        // Drops finished or removed blocks from the unfinished list, returns how many are left.
        private int PruneUnfinished()
        {
            _unfinished.RemoveWhere(b => b == null || b.CubeGrid == null || b.CubeGrid.Closed ||
                                         b.CubeGrid.GetCubeBlock(b.Position) != b || (b.IsFullIntegrity && b.BuildLevelRatio >= 1f));
            return _unfinished.Count;
        }

        // After a vanilla projection is gone: weld the frames this print left unfinished, from storage.
        private void FinishFramesTick(ref int actions)
        {
            _budget = Math.Min(_budget + 1.0 / 60.0, 2.0 + MaxCost());
            if (++_idleTicks > _cfg.IdleStopSeconds * 60) { Stop("the projection is gone and " + _unfinished.Count + " placed blocks still need components" + (LastWaiting.Length > 0 ? " (" + LastWaiting + ")" : "")); return; }
            if (_cooldownTicks > 0) { _cooldownTicks--; return; }
            if (_storage == null || ++_storageAgeTicks > 300) { _storage = Storage.Collect(Projector.CubeGrid, Owner, StartedBy, _cfg.UseDockedGridStorage); _storageAgeTicks = 0; }
            _cycleWaiting = 0;
            _cycleNeeds.Clear();
            bool progress = false;
            foreach (var b in _unfinished.ToList())
            {
                if (actions <= 0) break;
                var cost = _cfg.SecondsPerBlockLarge;
                if (_budget < cost) break;
                var before = b.Integrity;
                if (WeldFromStorage(b) && b.Integrity > before) { _budget -= cost; actions--; progress = true; Welded++; _idleTicks = 0; }
                TrackUnfinished(b);
            }
            if (!progress) _cooldownTicks = 120;
        }

        public string Describe()
        {
            return "'" + ProjectorName + "'" + (UsesMgp ? " (multigrid)" : "") + ": " + Placed + " placed, " + Welded + " finished/repaired" +
                   (LastWaiting.Length > 0 ? ", waiting for " + LastWaiting : "");
        }
    }
}
