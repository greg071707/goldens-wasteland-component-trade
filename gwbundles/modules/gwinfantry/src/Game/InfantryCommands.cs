// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GwInfantry.Core;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.ModAPI;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwInfantry.Game
{
    [Category("npc")]
    [GwBundles.Core.GwLateCommands]
    internal class InfantryCommands : CommandModule
    {
        InfantryPlugin P { get { return InfantryPlugin.Instance; } }
        InfantryConfig C { get { return P.Config; } }

        bool Player(out IMyPlayer p)
        {
            p = Context.Player;
            if (p == null) { Context.Respond("Use this in game."); return false; }
            if (!C.Enabled) { Context.Respond("Hired soldiers are switched off right now."); return false; }
            return true;
        }

        string Arg(int i) { return Context.Args.Count > i ? Context.Args[i] : null; }
        string Rest(int from) { return Context.Args.Count > from ? string.Join(" ", Context.Args.Skip(from)) : null; }

        List<NpcRecord> Pick(IMyPlayer p, string name, bool activeOnly = true)
        {
            // Your own soldiers, plus those a faction mate lent you (!npc lend).
            var mine = P.Registry.All.Where(r => (r.OwnerSteamId == p.SteamUserId || r.LeaderIdentityId == p.IdentityId) && (!activeOnly || r.State == NpcState.Active)).ToList();
            if (name == null) return mine;
            return mine.Where(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        [Command("help", "How to use hired soldiers.")]
        [Permission(MyPromoteLevel.None)]
        public void Help()
        {
            Context.Respond(
                "Soldiers (cost " + HireRules.Credits(C.HirePrice) + " SC" + (C.UpkeepPerDay > 0 ? ", upkeep " + HireRules.Credits(C.UpkeepPerDay) + " SC/day" : "") + ", max " + C.MaxPerPlayer + "):\n" +
                "!npc hire [name] - hire one at your medical room (needs a faction, within " + C.MedRoomRange.ToString("0") + " m); !npc hire <count> - hire several\n" +
                "!npc list - your soldiers\n" +
                "!npc follow [name] - follow in single file on your path; !npc ffollow - follow in formation\n" +
                "!npc fanout - spread wide and follow; !npc hold|recall [name]\n" +
                "!npc spread [line] [metres] - spread out round you (or in a line) and hold\n" +
                "!npc lend <player> <count|name|all> - a faction mate leads them; !npc reclaim [count|all]\n" +
                "!npc goto <paste GPS> [name]\n" +
                "!npc attack [name] - attack the player you're aiming at\n" +
                "!npc board / !npc exit - get in/out of your vehicle's seats; !npc dismount - get out and spread round the outside of the vehicle\n" +
                "!npc weld [name] - weld your unfinished blocks here\n" +
                "!npc dig [name] - each digs its own foxhole and holds it\n" +
                "!npc arm [name] - take up to " + C.ArmGuns + " guns (modded first) + " + C.ArmMagazinesPerGun + " mags each, and a launcher + rockets, from your containers\n" +
                "!npc hostile [name] - hunt enemy players, soldiers and grids nearby; !npc defensive to stop\n" +
                "!npc copysuit [live] [name] - copy your suit colour and armor skins (e.g. Scavenger); kept until you run it again\n" +
                "!npc inv [name] - what they carry; !npc stash [name] - drop extras in your container\n" +
                "!npc respawn / !npc deploy - they come out of a medical room within " + C.MedRoomRange.ToString("0") + " m, one at a time\n" +
                "Log off and they pack up with their gear; nothing spawns until you !npc deploy.\n" +
                "!npc rename <old> <new>; !npc fire <name>|<count>|all (or !npc unhire) - let them go, no refund\n" +
                "!npc link - control your squad from the 3D command map website (RTS style); !npc unlink signs browsers out\n" +
                "!npc embark [name] - walk to the vehicle you're aiming at and take its seats\n" +
                "Leave out [name] to order all of them.");
        }

        [Command("hire", "Hire soldiers with space credits: !npc hire [name] or !npc hire <count>.")]
        [Permission(MyPromoteLevel.None)]
        public void Hire()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var ch = p.Character as MyCharacter;
            if (ch == null || ch.IsDead) { Context.Respond("You need to be alive to hire."); return; }
            int count;
            var arg = Rest(0);
            if (arg != null && int.TryParse(arg.Trim(), out count))
            {
                if (count < 1 || count > 50) { Context.Respond("Hire 1 to 50 at a time."); return; }
                int hired = 0;
                string stop = null;
                for (int i = 0; i < count && stop == null; i++)
                {
                    stop = HireOne(p, ch, null, i);
                    if (stop == null) hired++;
                }
                P.Save();
                var msg = "Hired " + hired + " soldier(s) for " + HireRules.Credits(C.HirePrice * hired) + " SC.";
                if (stop != null) msg += " Stopped: " + stop;
                if (hired > 1) msg += " They arrive one every " + C.SpawnIntervalSeconds.ToString("0.#") + " s.";
                if (hired > 0) msg += " Put rifles and magazines in a container nearby, or type !npc arm.";
                Context.Respond(msg);
                return;
            }
            var name = arg;
            if (!string.IsNullOrWhiteSpace(name) && name.Length > 24) name = name.Substring(0, 24);
            var why = HireOne(p, ch, name, 0);
            if (why != null) { Context.Respond(why); return; }
            P.Save();
            Context.Respond("Hired a soldier for " + HireRules.Credits(C.HirePrice) + " SC. They have a welder and drill; put a rifle and magazines in a cargo container near them, or type !npc arm.");
        }

        /// <summary>Hires one soldier. Null on success, else why not (nothing charged).</summary>
        string HireOne(IMyPlayer p, MyCharacter ch, string name, int index)
        {
            var req = new HireRequest
            {
                HasFaction = World.FactionOf(p.IdentityId) != null,
                Balance = World.Balance(p.IdentityId),
                OwnedCount = P.Registry.ForOwner(p.SteamUserId).Count,
                ServerCount = P.Registry.All.Count,
                FactionCount = FactionSoldiers(p.IdentityId),
            };
            var d = HireRules.Check(req, C);
            if (!d.Ok) return d.Reason;
            if (string.IsNullOrWhiteSpace(name)) name = P.Registry.NextFreeName(p.SteamUserId);
            if (P.Registry.FindByName(p.SteamUserId, name) != null) return "You already have a soldier called " + name + ".";
            var room = Internals.BotRoom();
            if (room.HasValue && room.Value.Value >= room.Value.Key)
                return "The world's bot limit is full (" + room.Value.Value + "/" + room.Value.Key + " bots, counting station NPCs and wildlife). An admin can raise it with !npc admin set botlimit <number>.";
            double medDist;
            var med = World.NearestMedRoom(p.IdentityId, ch.WorldMatrix.Translation, C.MedRoomRange, out medDist);
            if (med == null) return "Soldiers come out of a medical room: get within " + C.MedRoomRange.ToString("0") + " m of your or your faction's working medical room.";
            if (!World.TryCharge(p.IdentityId, C.HirePrice)) return "Payment failed. Nothing was charged.";
            var rec = new NpcRecord
            {
                Id = Guid.NewGuid(), OwnerSteamId = p.SteamUserId, OwnerIdentityId = p.IdentityId, Name = name,
                LastUpkeepUtc = DateTime.UtcNow, Order = new Order { Kind = OrderKind.Follow },
                // On the books now, body comes through the spawn queue (one soldier every SpawnIntervalSeconds).
                State = NpcState.Stored, Parked = true,
            };
            P.Registry.Add(rec);
            P.Controller.QueueHire(rec, med, C.HirePrice);
            return null;
        }

        const string NoCryo = "Cryo pods aren't used any more. Soldiers pack up with their gear when you log off; type !npc deploy within 300 m of a medical room to bring them out.";

        [Command("cryo", "Removed: soldiers pack up when you log off and come back with !npc deploy at a medical room.")]
        [Permission(MyPromoteLevel.None)]
        public void Cryo() { Context.Respond(NoCryo); }

        [Command("uncryo", "Removed: use !npc deploy at a medical room.")]
        [Permission(MyPromoteLevel.None)]
        public void Uncryo() { Context.Respond(NoCryo); }

        [Command("lend", "Lend soldiers to a faction mate: !npc lend <player> <count|name|all>. They follow and obey that player.")]
        [Permission(MyPromoteLevel.None)]
        public void Lend()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            if (Context.Args.Count < 2) { Context.Respond("!npc lend <player> <count|soldier name|all>. !npc reclaim [count|name|all] takes them back."); return; }
            var f = World.FactionOf(p.IdentityId);
            if (f == null) { Context.Respond("Join a faction first."); return; }
            var who = Arg(0);
            var mate = World.OnlinePlayers().Values.FirstOrDefault(x => x.IdentityId != p.IdentityId && f.IsMember(x.IdentityId)
                && (string.Equals(x.DisplayName, who, StringComparison.OrdinalIgnoreCase) || x.DisplayName.StartsWith(who, StringComparison.OrdinalIgnoreCase)));
            if (mate == null) { Context.Respond("No online faction mate called " + who + "."); return; }
            var what = Rest(1).Trim();
            var free = P.Registry.ForOwner(p.SteamUserId).Where(r => r.State == NpcState.Active && r.LeaderIdentityId == 0).ToList();
            List<NpcRecord> go;
            int count;
            if (string.Equals(what, "all", StringComparison.OrdinalIgnoreCase)) go = free;
            else if (int.TryParse(what, out count)) go = free.Take(Math.Max(0, count)).ToList();
            else go = free.Where(r => string.Equals(r.Name, what, StringComparison.OrdinalIgnoreCase)).ToList();
            if (go.Count == 0) { Context.Respond("No soldiers of yours on duty to lend (lent ones must be reclaimed first)."); return; }
            foreach (var r in go) { r.LeaderIdentityId = mate.IdentityId; r.Order = new Order { Kind = OrderKind.Follow }; }
            P.Save();
            World.Tell(mate.IdentityId, "Soldiers", p.DisplayName + " lent you " + go.Count + " soldier(s): " + string.Join(", ", go.Select(r => r.Name)) + ". Command them with !npc as usual.");
            Context.Respond(go.Count + " soldier(s) now follow " + mate.DisplayName + ". !npc reclaim takes them back. You still pay their upkeep.");
        }

        [Command("reclaim", "Take back soldiers you lent: !npc reclaim [count|name|all].")]
        [Permission(MyPromoteLevel.None)]
        public void Reclaim()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var lent = P.Registry.ForOwner(p.SteamUserId).Where(r => r.LeaderIdentityId != 0).ToList();
            var what = Rest(0);
            List<NpcRecord> go;
            int count;
            if (what == null || string.Equals(what.Trim(), "all", StringComparison.OrdinalIgnoreCase)) go = lent;
            else if (int.TryParse(what.Trim(), out count)) go = lent.Take(Math.Max(0, count)).ToList();
            else go = lent.Where(r => string.Equals(r.Name, what.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            if (go.Count == 0) { Context.Respond("None of your soldiers are lent out."); return; }
            foreach (var r in go)
            {
                World.Tell(r.LeaderIdentityId, r.Name, "Going back to " + p.DisplayName + ".");
                r.LeaderIdentityId = 0;
                r.Order = new Order { Kind = OrderKind.Follow };
            }
            P.Save();
            Context.Respond(go.Count + " soldier(s) coming back to you.");
        }

        [Command("fire", "Let soldiers go for good (no refund): !npc fire <name>, !npc fire <count> or !npc fire all.")]
        [Permission(MyPromoteLevel.None)]
        public void Fire() { Unhire(); }

        [Command("unhire", "Same as !npc fire.")]
        [Permission(MyPromoteLevel.None)]
        public void Unhire()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var arg = Rest(0);
            var mine = P.Registry.ForOwner(p.SteamUserId).ToList();
            if (arg == null) { Context.Respond("!npc fire <name>, !npc fire <count> or !npc fire all (no refund; their gear goes with them). You have " + mine.Count + "."); return; }
            List<NpcRecord> go;
            int count;
            if (string.Equals(arg.Trim(), "all", StringComparison.OrdinalIgnoreCase)) go = mine;
            else if (int.TryParse(arg.Trim(), out count) && P.Registry.FindByName(p.SteamUserId, arg.Trim()) == null)
            {
                if (count < 1) { Context.Respond("Fire at least 1."); return; }
                // Downed and stored soldiers go first, then the most recently hired.
                go = mine.Select((r, i) => new { r, i })
                    .OrderBy(x => x.r.State == NpcState.Active || x.r.State == NpcState.InCryo ? 1 : 0)
                    .ThenByDescending(x => x.i)
                    .Take(count).Select(x => x.r).ToList();
            }
            else
            {
                var r = P.Registry.FindByName(p.SteamUserId, arg.Trim());
                if (r == null) { Context.Respond("No soldier called " + arg.Trim() + "."); return; }
                go = new List<NpcRecord> { r };
            }
            if (go.Count == 0) { Context.Respond("You have no soldiers."); return; }
            foreach (var r in go)
            {
                P.Controller.Despawn(r, keepGear: false);
                P.Registry.Remove(r.Id);
            }
            P.Save();
            Context.Respond(go.Count == 1 ? go[0].Name + " let go." : go.Count + " soldiers let go: " + string.Join(", ", go.Select(r => r.Name)) + ".");
        }

        /// <summary>
        /// Where a new hire appears: 3 m in front of the owner, else behind, left or right, picking the first spot the
        /// owner can see from chest height (so a soldier is never placed on the other side of a wall). Faces the owner.
        /// </summary>
        internal static MatrixD HireSpot(MyCharacter owner, int index = 0)
        {
            var wm = owner.WorldMatrix;
            var chest = wm.Translation + wm.Up * 1.2;
            // Several hires at once: rotate the starting direction and step outwards so they don't stack up.
            var dirs = new[] { wm.Forward, wm.Right, wm.Left, wm.Backward };
            double dist = 3 + (index / 4) * 1.5;
            for (int k = 0; k < 4; k++)
            {
                var dir = dirs[(index + k) % 4];
                var target = chest + dir * dist;
                IHitInfo hit;
                if (MyAPIGateway.Physics.CastRay(chest, target + dir * 0.6, out hit) && hit != null && hit.HitEntity != owner) continue;
                var m = wm;
                m.Translation = wm.Translation + dir * dist + wm.Up * 0.2;
                m.Forward = -dir;
                m.Up = wm.Up;
                return m;
            }
            var fallback = wm;
            fallback.Translation += wm.Forward * 3 + wm.Up * 0.2;
            fallback.Forward = -wm.Forward;
            return fallback;
        }

        /// <summary>Soldiers owned by anyone in this player's faction (the player included).</summary>
        int FactionSoldiers(long identityId)
        {
            var f = World.FactionOf(identityId);
            if (f == null) return 0;
            return P.Registry.All.Count(r => r.OwnerIdentityId == identityId || f.IsMember(r.OwnerIdentityId));
        }

        [Command("list", "List your soldiers.")]
        [Permission(MyPromoteLevel.None)]
        public void List()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var mine = P.Registry.ForOwner(p.SteamUserId);
            if (mine.Count == 0) { Context.Respond("You have no soldiers. Type !npc hire."); return; }
            var sb = new StringBuilder();
            var me = p.Character != null ? p.Character.WorldMatrix.Translation : Vector3D.Zero;
            foreach (var r in mine)
            {
                var ch = World.Character(r.CharacterEntityId);
                sb.Append(r.Name).Append(": ");
                switch (r.State)
                {
                    case NpcState.Active:
                        sb.Append(r.Order.Kind.ToString().ToLowerInvariant());
                        if (ch != null)
                        {
                            sb.Append(", ").Append((int)Vector3D.Distance(ch.PositionComp.GetPosition(), me)).Append(" m away");
                            sb.Append(", health ").Append((int)(ch.StatComp?.Health?.Value ?? 0));
                            sb.Append(P.Controller.HasRifle(ch) ? ", armed" : ", unarmed");
                        }
                        break;
                    case NpcState.Dead: sb.Append("down, back in ").Append((int)Math.Ceiling(r.RespawnSecondsLeft)).Append(" s"); break;
                    case NpcState.AwaitingRespawnCommand: sb.Append("waiting for !npc respawn near a medical room"); break;
                    case NpcState.InCryo: sb.Append("in cryo (!npc deploy)"); break;
                    case NpcState.Stored: sb.Append(r.UpkeepUnpaid ? "sent home, upkeep unpaid (!npc deploy)" : "off duty (!npc deploy)"); break;
                }
                sb.Append('\n');
            }
            Context.Respond(sb.ToString().TrimEnd());
        }

        void OrderCmd(string verb, bool? formation = null, bool fanOut = false)
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            if (World.FactionOf(p.IdentityId) == null) { Context.Respond("Join a faction to command your soldiers."); return; }
            var ownerPos = p.Character != null ? World.ToPos(p.Character.WorldMatrix.Translation) : default(Pos);
            var args = new List<string> { verb };
            args.AddRange(Context.Args);
            var r = OrderParser.Parse(args, ownerPos);
            if (r.Error != null) { Context.Respond(r.Error); return; }
            var npcs = Pick(p, r.NpcName);
            if (npcs.Count == 0) { Context.Respond(r.NpcName == null ? "No soldiers on duty. !npc list" : "No soldier on duty called " + r.NpcName + "."); return; }

            switch (r.Order.Kind)
            {
                case OrderKind.Board: Context.Respond(P.Seats.Board(npcs, p)); return;
                case OrderKind.Exit: Context.Respond(P.Seats.Exit(npcs)); return;
                case OrderKind.Goto:
                    if (World.ToV(r.Order.Point).Equals(Vector3D.Zero) || Vector3D.Distance(World.ToV(r.Order.Point), World.ToV(ownerPos)) > 3000)
                    { Context.Respond("That GPS is more than 3 km from you. Pick a closer point."); return; }
                    break;
                case OrderKind.Attack:
                {
                    var target = AimedCharacter(p);
                    if (target == null)
                    {
                        // Aimed at a grid instead: shoot that block, if the grid belongs to an enemy.
                        Vector3D blockPos;
                        var grid = AimedGrid(p, out blockPos);
                        if (grid == null) { Context.Respond("Aim at a player, creature or enemy grid within " + C.AttackRange + " m, then type !npc attack."); return; }
                        var owner = grid.BigOwners.Count > 0 ? grid.BigOwners[0] : 0;
                        if (owner == 0 || World.RelationTo(p.IdentityId, owner) != Relation.Hostile) { Context.Respond("They only shoot grids owned by enemies."); return; }
                        r.Order.TargetEntityId = grid.EntityId;
                        r.Order.Point = World.ToPos(blockPos);
                        break;
                    }
                    var tid = (target as MyCharacter)?.GetPlayerIdentityId() ?? 0;
                    var rel = tid == 0 ? Relation.Hostile : World.RelationTo(p.IdentityId, tid);
                    bool provoked = tid != 0 && P.Controller.Provoked.IsProvoked(p.IdentityId, tid, DateTime.UtcNow, C);
                    if (!TargetRules.MayShoot(rel, provoked))
                    {
                        Context.Respond(rel == Relation.Neutral ? "They only attack neutrals who shot you in the last " + (C.NeutralProvokedSeconds / 60) + " min." : "They won't attack friends.");
                        return;
                    }
                    r.Order.TargetEntityId = target.EntityId;
                    break;
                }
            }
            var digSpots = r.Order.Kind == OrderKind.Dig ? DigSpots(p, npcs) : null;
            for (int i = 0; i < npcs.Count; i++)
            {
                var n = npcs[i];
                n.Order = new Order { Kind = r.Order.Kind, Point = digSpots != null ? digSpots[i] : r.Order.Point, TargetEntityId = r.Order.TargetEntityId };
                if (digSpots != null) P.Controller.ResetDig(n.Id);
                if (formation.HasValue) { n.Formation = formation.Value; n.FanOut = fanOut; }
                var ch = World.Character(n.CharacterEntityId);
                if (ch != null && ch.Parent is MyCockpit && r.Order.Kind != OrderKind.Board) Internals.Unseat(ch);
            }
            var what = r.Order.Kind == OrderKind.Follow && formation.HasValue ? (fanOut ? "fan out and follow" : formation.Value ? "follow in formation" : "follow in single file") : r.Order.Kind.ToString().ToLowerInvariant();
            Context.Respond(npcs.Count + " soldier(s): " + what + (r.Order.Kind == OrderKind.Goto ? " " + r.Order.Point : "") + ".");
        }

        /// <summary>
        /// Where each soldier digs: where it stands when the squad is already spread out, else spots FoxholeSpacing
        /// apart round the squad's middle (one in the middle, the rest in rings), so every soldier gets its own pit.
        /// </summary>
        List<Pos> DigSpots(IMyPlayer p, List<NpcRecord> npcs)
        {
            var at = npcs.Select(n => World.Character(n.CharacterEntityId)).Select(c => c == null ? (Vector3D?)null : c.PositionComp.GetPosition()).ToList();
            bool crowded = false;
            for (int i = 0; i < at.Count && !crowded; i++)
                for (int j = i + 1; j < at.Count && !crowded; j++)
                    if (at[i].HasValue && at[j].HasValue && Vector3D.Distance(at[i].Value, at[j].Value) < C.FoxholeSpacing) crowded = true;
            var spots = at.Select(v => v.HasValue ? World.ToPos(v.Value) : default(Pos)).ToList();
            var known = at.Where(v => v.HasValue).Select(v => v.Value).ToList();
            if (!crowded || known.Count < 2 || p.Character == null) return spots;
            var mid = known.Aggregate(Vector3D.Zero, (acc, v) => acc + v) / known.Count;
            var wm = p.Character.WorldMatrix;
            var slots = new List<Pos> { World.ToPos(mid) };
            for (int k = 0; slots.Count < npcs.Count; k++)
                slots.Add(FormationRules.RingSlot(World.ToPos(mid), World.ToPos(wm.Forward), World.ToPos(wm.Right), k, C.FoxholeSpacing));
            return AssignNearest(at, slots);
        }

        /// <summary>Gives each soldier a slot, nearest first, so they don't cross paths. Soldiers without a body get their slot anyway.</summary>
        static List<Pos> AssignNearest(List<Vector3D?> at, List<Pos> slots)
        {
            var result = new Pos[at.Count];
            var free = Enumerable.Range(0, at.Count).ToList();
            foreach (var slot in slots)
            {
                if (free.Count == 0) break;
                var sv = World.ToV(slot);
                int best = free.OrderBy(i => at[i].HasValue ? Vector3D.DistanceSquared(at[i].Value, sv) : double.MaxValue).First();
                result[best] = slot;
                free.Remove(best);
            }
            return result.ToList();
        }

        [Command("spread", "Soldiers spread out round you and hold, ready for an attack: !npc spread [line] [metres] [name].")]
        [Permission(MyPromoteLevel.None)]
        public void Spread()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var ch = p.Character as MyCharacter;
            if (ch == null || ch.IsDead) { Context.Respond("You need to be alive."); return; }
            if (World.FactionOf(p.IdentityId) == null) { Context.Respond("Join a faction to command your soldiers."); return; }
            bool line = false;
            double spacing = C.SpreadSpacing;
            string name = null;
            foreach (var a in Context.Args)
            {
                double m;
                if (string.Equals(a, "line", StringComparison.OrdinalIgnoreCase)) line = true;
                else if (double.TryParse(a, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out m)) spacing = Math.Max(2, Math.Min(30, m));
                else name = a;
            }
            var npcs = Pick(p, name);
            if (npcs.Count == 0) { Context.Respond(name == null ? "No soldiers on duty. !npc list" : "No soldier on duty called " + name + "."); return; }
            var wm = ch.WorldMatrix;
            var me = World.ToPos(wm.Translation);
            var slots = new List<Pos>();
            for (int i = 0; i < npcs.Count; i++)
                slots.Add(line ? FormationRules.LineSlot(me + World.ToPos(wm.Forward) * 4, World.ToPos(wm.Right), i, npcs.Count, spacing)
                               : FormationRules.RingSlot(me, World.ToPos(wm.Forward), World.ToPos(wm.Right), i, spacing));
            var at = npcs.Select(n => World.Character(n.CharacterEntityId)).Select(c => c == null ? (Vector3D?)null : c.PositionComp.GetPosition()).ToList();
            var spots = AssignNearest(at, slots);
            for (int i = 0; i < npcs.Count; i++)
            {
                var c = World.Character(npcs[i].CharacterEntityId);
                if (c != null && c.Parent is MyCockpit) continue; // seated soldiers stay put
                npcs[i].Order = new Order { Kind = OrderKind.Hold, Point = spots[i] };
            }
            Context.Respond(npcs.Count + " soldier(s) spreading out " + (line ? "in a line across where you face" : "round you") + ", " + spacing.ToString("0") + " m apart, and holding. !npc dig to dig in there, !npc follow to move on.");
        }

        /// <summary>The grid the player is aiming at within AttackRange (and the point hit), or null.</summary>
        Sandbox.Game.Entities.MyCubeGrid AimedGrid(IMyPlayer p, out Vector3D point)
        {
            point = Vector3D.Zero;
            var ch = p.Character;
            if (ch == null) return null;
            var head = ch.GetHeadMatrix(true);
            var hits = new List<IHitInfo>();
            MyAPIGateway.Physics.CastRay(head.Translation + head.Forward * 0.5, head.Translation + head.Forward * C.AttackRange, hits);
            foreach (var h in hits)
            {
                if (h.HitEntity == null || h.HitEntity == ch) continue;
                var g = (h.HitEntity.GetTopMostParent() ?? h.HitEntity) as Sandbox.Game.Entities.MyCubeGrid ?? h.HitEntity as Sandbox.Game.Entities.MyCubeGrid;
                if (g == null) return null;
                point = h.Position + head.Forward * 0.2; // just inside the block that was hit
                return g;
            }
            return null;
        }

        IMyCharacter AimedCharacter(IMyPlayer p)
        {
            var ch = p.Character;
            if (ch == null) return null;
            var head = ch.GetHeadMatrix(true);
            var from = head.Translation;
            var to = from + head.Forward * C.AttackRange;
            var hits = new List<IHitInfo>();
            MyAPIGateway.Physics.CastRay(from + head.Forward * 0.5, to, hits);
            foreach (var h in hits)
            {
                var hc = h.HitEntity as IMyCharacter;
                if (hc != null && hc != ch && !hc.IsDead) return hc;
                if (h.HitEntity != null && !(h.HitEntity is IMyCharacter)) break; // wall in the way
            }
            return null;
        }

        [Command("follow", "Soldiers follow you in single file, along your own path (best for stairs and corridors).")] [Permission(MyPromoteLevel.None)] public void Follow() { OrderCmd("follow", formation: false); }
        [Command("ffollow", "Soldiers follow you in formation (two columns); single file where the formation doesn't fit.")] [Permission(MyPromoteLevel.None)] public void FormationFollow() { OrderCmd("follow", formation: true); }
        [Command("fanout", "Soldiers spread into a wide line and follow you like that (or spread wide where they hold).")] [Permission(MyPromoteLevel.None)] public void FanOut() { OrderCmd("follow", formation: true, fanOut: true); }
        [Command("hold", "Soldiers hold your current spot.")] [Permission(MyPromoteLevel.None)] public void Hold() { OrderCmd("hold"); }
        [Command("recall", "Soldiers drop everything and come to you.")] [Permission(MyPromoteLevel.None)] public void Recall() { OrderCmd("recall"); }
        [Command("goto", "Soldiers go to a GPS point.")] [Permission(MyPromoteLevel.None)] public void Goto() { OrderCmd("goto"); }
        [Command("attack", "Soldiers attack who you aim at.")] [Permission(MyPromoteLevel.None)] public void Attack() { OrderCmd("attack"); }
        [Command("board", "Soldiers get in your vehicle's free seats.")] [Permission(MyPromoteLevel.None)] public void Board() { OrderCmd("board"); }
        [Command("exit", "Soldiers get out of seats.")] [Permission(MyPromoteLevel.None)] public void Exit() { OrderCmd("exit"); }

        [Command("dismount", "Seated soldiers get out and spread round the outside of the vehicle, then hold: !npc dismount [name].")]
        [Permission(MyPromoteLevel.None)]
        public void Dismount()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            string name = Context.Args.Count > 0 ? Context.Args[0] : null;
            var npcs = Pick(p, name);
            if (npcs.Count == 0) { Context.Respond(name == null ? "No soldiers on duty. !npc list" : "No soldier on duty called " + name + "."); return; }
            Context.Respond(P.Seats.Dismount(npcs));
        }
        [Command("embark", "Soldiers walk to the vehicle you're aiming at and take its free seats: !npc embark [name].")]
        [Permission(MyPromoteLevel.None)]
        public void Embark()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            if (World.FactionOf(p.IdentityId) == null) { Context.Respond("Join a faction to command your soldiers."); return; }
            Vector3D hit;
            var grid = AimedGrid(p, out hit);
            if (grid == null) { Context.Respond("Aim at your vehicle (within " + C.AttackRange.ToString("0") + " m), then type !npc embark."); return; }
            var owner = grid.BigOwners.Count > 0 ? grid.BigOwners[0] : 0;
            if (owner == 0 || !World.IsOwnerSide(p.IdentityId, owner)) { Context.Respond("Soldiers only get into your own or your faction's vehicles."); return; }
            var npcs = Pick(p, Arg(0));
            if (npcs.Count == 0) { Context.Respond("No soldiers on duty. !npc list"); return; }
            int n = 0;
            foreach (var r in npcs)
            {
                var ch = World.Character(r.CharacterEntityId);
                if (ch == null) continue;
                var seat = ch.Parent as MyCockpit;
                if (seat != null && seat.CubeGrid == grid) continue;
                if (seat != null) Internals.Unseat(ch);
                P.Seats.Forget(r.Id);
                r.Order = new Order { Kind = OrderKind.Embark, TargetEntityId = grid.EntityId };
                n++;
            }
            Context.Respond(n + " soldier(s) heading for " + grid.DisplayName + " to take seats. !npc dismount to get them out.");
        }

        [Command("link", "Get a code to control your soldiers from the 3D command map website.")]
        [Permission(MyPromoteLevel.None)]
        public void Link()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            if (!P.Web.On) { Context.Respond("The command map isn't switched on on this server yet."); return; }
            var code = P.Web.NewLink(p);
            Context.Respond("Command map code: " + code + " (works once, for 10 minutes). Open " + C.CommandMapUrl + " and type it in. Only you see this.");
        }

        [Command("unlink", "Sign every browser out of your command map.")]
        [Permission(MyPromoteLevel.None)]
        public void Unlink()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            P.Web.Unlink(p.SteamUserId);
            Context.Respond("Every browser linked to your soldiers is signed out. !npc link for a new code.");
        }

        [Command("weld", "Soldiers weld your unfinished blocks near you.")] [Permission(MyPromoteLevel.None)] public void Weld() { OrderCmd("weld"); }
        [Command("dig", "Soldiers dig a foxhole where they stand.")] [Permission(MyPromoteLevel.None)] public void Dig() { OrderCmd("dig"); }

        [Command("hostile", "Soldiers hunt enemy players, soldiers, NPCs and grids nearby (while still following your orders).")]
        [Permission(MyPromoteLevel.None)]
        public void Hostile() { SetHostile(true); }

        [Command("defensive", "Soldiers stop hunting and only shoot what they see or what you order.")]
        [Permission(MyPromoteLevel.None)]
        public void Defensive() { SetHostile(false); }

        void SetHostile(bool on)
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            if (World.FactionOf(p.IdentityId) == null) { Context.Respond("Join a faction to command your soldiers."); return; }
            var npcs = Pick(p, Rest(0), activeOnly: false);
            if (npcs.Count == 0) { Context.Respond("No soldiers found. !npc list"); return; }
            foreach (var n in npcs) n.Hostile = on;
            P.Save();
            Context.Respond(npcs.Count + " soldier(s): " + (on
                ? "hostile. They'll go after enemy players, soldiers, NPCs and grids within " + C.HostileRange.ToString("0") + " m, and keep following or holding as ordered."
                : "defensive. They only shoot enemies they see, attackers, or what you order."));
        }

        [Command("copysuit", "Soldiers copy the suit, colour and armor skins you're wearing now, kept until you run it again (!npc copysuit live: skins follow what you wear).")]
        [Permission(MyPromoteLevel.None)]
        public void CopySuit()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var me = p.Character as MyCharacter;
            if (me == null || me.IsDead) { Context.Respond("You need to be alive."); return; }
            var arg = Rest(0);
            bool live = false;
            if (arg != null && arg.Trim().StartsWith("live", StringComparison.OrdinalIgnoreCase)) { live = true; arg = arg.Trim().Substring(4).Trim(); if (arg.Length == 0) arg = null; }
            var npcs = Pick(p, arg, activeOnly: false);
            if (npcs.Count == 0) { Context.Respond("No soldiers found. !npc list"); return; }
            var model = me.ModelName;
            var color = me.ColorMask;
            foreach (var n in npcs)
            {
                n.SuitModel = model;
                n.SuitH = color.X; n.SuitS = color.Y; n.SuitV = color.Z;
                n.CopySkins = true;
                n.SkinsLive = live;
                n.SkinProof = null; // the next proof from your game is saved as theirs
                P.Controller.ApplySuit(n, World.Character(n.CharacterEntityId));
            }
            P.Save();
            var ownerCh = me;
            Skins.AskOwner(ownerCh, 0);
            Context.Respond(npcs.Count + " soldier(s) now wear your suit colour" + (Skins.Installed ? " and your armor skins (other players see them in a few seconds)" : "") + ". " +
                (live ? "The colour stays; the armor skins follow whatever you wear." : "They keep this look when you change yours; run !npc copysuit again to update it."));
        }

        [Command("inv", "List what your soldiers carry.")]
        [Permission(MyPromoteLevel.None)]
        public void Inv()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var npcs = Pick(p, Rest(0));
            if (npcs.Count == 0) { Context.Respond("No soldiers on duty."); return; }
            var sb = new StringBuilder();
            foreach (var n in npcs)
            {
                var ch = World.Character(n.CharacterEntityId);
                if (ch == null) continue;
                var items = World.Items(ch.GetInventory());
                sb.Append(n.Name).Append(": ").Append(items.Count == 0 ? "nothing" : string.Join(", ", items.Select(i => FormatAmount(i.Amount) + " " + i.ItemId.Split('/').Last()))).Append('\n');
            }
            Context.Respond(sb.ToString().TrimEnd());
        }

        static string FormatAmount(double a) { return Math.Abs(a - Math.Round(a)) < 0.01 ? ((long)Math.Round(a)).ToString() : a.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }

        [Command("stash", "Soldiers put everything except their gun, its magazines, welder and drill into your nearest container.")]
        [Permission(MyPromoteLevel.None)]
        public void Stash()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var npcs = Pick(p, Rest(0));
            if (npcs.Count == 0) { Context.Respond("No soldiers on duty."); return; }
            var sb = new StringBuilder();
            foreach (var n in npcs)
            {
                var ch = World.Character(n.CharacterEntityId);
                if (ch != null) sb.Append(n.Name).Append(": ").Append(P.Gear.Stash(n, ch, p.Character as MyCharacter)).Append('\n');
            }
            Context.Respond(sb.ToString().TrimEnd());
        }

        [Command("arm", "Soldiers take a rifle and up to 30 magazines from your cargo.")]
        [Permission(MyPromoteLevel.None)]
        public void Arm()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var npcs = Pick(p, Rest(0));
            if (npcs.Count == 0) { Context.Respond("No soldiers on duty."); return; }
            var sb = new StringBuilder();
            foreach (var n in npcs)
            {
                var ch = World.Character(n.CharacterEntityId);
                if (ch != null) sb.Append(n.Name).Append(": ").Append(P.Gear.TryArm(n, ch)).Append('\n');
            }
            Context.Respond(sb.ToString().TrimEnd());
        }

        [Command("respawn", "Respawn downed soldiers at a medical room within 300 m of you.")]
        [Permission(MyPromoteLevel.None)]
        public void Respawn()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            Context.Respond(P.Controller.Deploy(p, Rest(0)));
        }

        [Command("deploy", "Bring your soldiers back after you were offline.")]
        [Permission(MyPromoteLevel.None)]
        public void Deploy()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            Context.Respond(P.Controller.Deploy(p, Rest(0)));
        }

        [Command("rename", "Rename a soldier: !npc rename <old> <new>")]
        [Permission(MyPromoteLevel.None)]
        public void Rename()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            if (Context.Args.Count < 2) { Context.Respond("!npc rename <old name> <new name> (one word each)"); return; }
            var r = P.Registry.FindByName(p.SteamUserId, Arg(0));
            if (r == null) { Context.Respond("No soldier called " + Arg(0) + "."); return; }
            var nn = Rest(1);
            if (P.Registry.FindByName(p.SteamUserId, nn) != null) { Context.Respond("Name taken."); return; }
            r.Name = nn.Length > 24 ? nn.Substring(0, 24) : nn;
            P.Save();
            Context.Respond("Renamed to " + r.Name + ". (Takes effect on their next respawn.)");
        }

        [Command("dismiss", "Let a soldier go for good (no refund).")]
        [Permission(MyPromoteLevel.None)]
        public void Dismiss()
        {
            IMyPlayer p;
            if (!Player(out p)) return;
            var name = Rest(0);
            if (name == null) { Context.Respond("!npc dismiss <name> (no refund; their gear goes with them)."); return; }
            var r = P.Registry.FindByName(p.SteamUserId, name);
            if (r == null) { Context.Respond("No soldier called " + name + "."); return; }
            P.Controller.Despawn(r, keepGear: false);
            P.Registry.Remove(r.Id);
            P.Save();
            Context.Respond(name + " dismissed.");
        }

        // ------------------------------------------------------------ admin

        /// <summary>
        /// Runs on the game thread. Chat commands already do; commands sent from outside the game (remote console,
        /// web panels, other plugins) may not, and touching the world off the game thread can crash the server.
        /// </summary>
        void OnGame(Action a)
        {
            var game = Sandbox.MySandboxGame.Static;
            if (game == null || game.UpdateThread == null || System.Threading.Thread.CurrentThread.ManagedThreadId == game.UpdateThread.ManagedThreadId) { a(); return; }
            Context.Torch.InvokeBlocking(a);
        }

        [Command("admin list", "All hired soldiers on the server.")]
        [Permission(MyPromoteLevel.Admin)]
        public void AdminList()
        {
            OnGame(() =>
            {
                var room = Internals.BotRoom();
                var sb = new StringBuilder("Soldiers: " + P.Registry.All.Count + "/" + C.MaxPerServer + ". World bots: " + (room.HasValue ? room.Value.Value + "/" + room.Value.Key : "?") + ". Internals switched off: " + Internals.FailedList() + "\n");
                foreach (var r in P.Registry.All)
                {
                    sb.Append(r.Name).Append(" (owner ").Append(r.OwnerSteamId).Append("): ").Append(r.State).Append(", ").Append(r.Order.Kind);
                    var ch = World.Character(r.CharacterEntityId);
                    if (ch != null) sb.Append(", AI ").Append(Internals.TreeOf(ch));
                    sb.Append('\n');
                }
                Context.Respond(sb.ToString().TrimEnd());
            });
        }

        [Command("admin remove", "Remove one soldier: !npc admin remove <owner steam id> <name>")]
        [Permission(MyPromoteLevel.Admin)]
        public void AdminRemove()
        {
            OnGame(() =>
            {
                ulong sid;
                if (Context.Args.Count < 2 || !ulong.TryParse(Arg(0), out sid)) { Context.Respond("!npc admin remove <owner steam id> <name>"); return; }
                var r = P.Registry.FindByName(sid, Rest(1));
                if (r == null) { Context.Respond("Not found."); return; }
                P.Controller.Despawn(r, keepGear: false);
                P.Registry.Remove(r.Id);
                P.Save();
                Context.Respond("Removed.");
            });
        }

        [Command("admin removeall", "Remove every hired soldier. Type !npc admin removeall confirm")]
        [Permission(MyPromoteLevel.Admin)]
        public void AdminRemoveAll()
        {
            OnGame(() =>
            {
                if (Arg(0) != "confirm") { Context.Respond("This deletes all " + P.Registry.All.Count + " hired soldiers (no refunds). Type !npc admin removeall confirm"); return; }
                foreach (var r in P.Registry.All.ToList()) { P.Controller.Despawn(r, keepGear: false); P.Registry.Remove(r.Id); }
                P.Save();
                Context.Respond("All hired soldiers removed.");
            });
        }

        [Command("admin web", "Command map link status.")]
        [Permission(MyPromoteLevel.Admin)]
        public void AdminWeb()
        {
            Context.Respond("Command map: " + (P.Web.On ? "on (" + C.CommandUrl + ")" : "off (set CommandUrl and CommandKey in GwInfantry.json, then !npc admin reload)") +
                ". Last send: " + P.Web.LastResult + ". Players watching: " + P.Web.Watchers + ". Orders carried out since start: " + P.Web.OrdersDone + ".");
        }

        [Command("admin reload", "Reload GwInfantry.json.")]
        [Permission(MyPromoteLevel.Admin)]
        public void AdminReload()
        {
            OnGame(() =>
            {
                P.ReloadConfig();
                Context.Respond("Reloaded. Price " + C.HirePrice + ", upkeep/day " + C.UpkeepPerDay + ", limits " + C.MaxPerPlayer + "/" + C.MaxPerServer + ".");
            });
        }

        [Command("admin set", "Change a setting: !npc admin set <price|upkeep|perplayer|perfaction|perserver|health|botlimit> <number>")]
        [Permission(MyPromoteLevel.Admin)]
        public void AdminSet()
        {
            OnGame(() =>
            {
                long v;
                if (Context.Args.Count < 2 || !long.TryParse(Arg(1), out v) || v < 0) { Context.Respond("!npc admin set <price|upkeep|perplayer|perfaction|perserver|health|botlimit> <number>"); return; }
                switch (Arg(0).ToLowerInvariant())
                {
                    case "price": C.HirePrice = v; break;
                    case "upkeep": C.UpkeepPerDay = v; break;
                    case "perplayer": C.MaxPerPlayer = (int)v; break;
                    case "perserver": C.MaxPerServer = (int)v; break;
                    case "perfaction": C.MaxPerFaction = (int)v; break;
                    case "health": if (v < 1) { Context.Respond("Health must be at least 1."); return; } C.Health = v; break;
                    case "botlimit":
                        if (v < 1 || v > 2000) { Context.Respond("Bot limit must be 1 to 2000."); return; }
                        C.WorldBotLimit = (int)v;
                        Internals.SetWorldBotLimit((int)v);
                        break;
                    default: Context.Respond("Unknown setting."); return;
                }
                P.SaveConfig();
                var r2 = Internals.BotRoom();
                Context.Respond("Saved. Price " + C.HirePrice + ", upkeep/day " + C.UpkeepPerDay + ", limits " + C.MaxPerPlayer + " per player/" + C.MaxPerFaction + " per faction/" + C.MaxPerServer + " server, health " + C.Health + ", world bots " + (r2.HasValue ? r2.Value.Value + "/" + r2.Value.Key : "?") + ".");
            });
        }
    }

    /// <summary>!uncryo without the npc prefix (cryo was removed in 1.10.0; points players at !npc deploy).</summary>
    [GwBundles.Core.GwLateCommands]
    internal class UncryoCommand : CommandModule
    {
        [Command("uncryo", "Removed: use !npc deploy at a medical room.")]
        [Permission(MyPromoteLevel.None)]
        public void Uncryo()
        {
            Context.Respond("Cryo pods aren't used any more. Type !npc deploy within 300 m of a medical room to bring your soldiers out.");
        }
    }
}
