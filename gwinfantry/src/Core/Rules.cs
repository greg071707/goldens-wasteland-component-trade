// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GwInfantry.Core
{
    public class ParseResult
    {
        public Order Order;
        /// <summary>Null = all of the owner's NPCs.</summary>
        public string NpcName;
        public string Error;
    }

    public static class OrderParser
    {
        public const string Commands = "follow, hold, goto <GPS>, attack, recall, board, exit, weld, dig";

        public static ParseResult Parse(IList<string> args, Pos ownerPos)
        {
            if (args == null || args.Count == 0) return Fail();
            var verb = args[0].ToLowerInvariant();
            int nameAt = 1;
            var order = new Order { Point = ownerPos };
            switch (verb)
            {
                case "follow": order.Kind = OrderKind.Follow; break;
                case "hold": case "stay": order.Kind = OrderKind.Hold; break;
                case "recall": case "come": order.Kind = OrderKind.Recall; break;
                case "attack": order.Kind = OrderKind.Attack; break;
                case "board": order.Kind = OrderKind.Board; break;
                case "exit": order.Kind = OrderKind.Exit; break;
                case "weld": order.Kind = OrderKind.Weld; break;
                case "dig": order.Kind = OrderKind.Dig; break;
                case "goto":
                {
                    order.Kind = OrderKind.Goto;
                    // A GPS name may contain spaces, which splits it over several args: join until 4+ colon fields parse.
                    string joined = null;
                    for (int i = 1; i < args.Count; i++)
                    {
                        joined = joined == null ? args[i] : joined + " " + args[i];
                        Pos p;
                        if (TryParseGps(joined, out p)) { order.Point = p; nameAt = i + 1; joined = "ok"; break; }
                    }
                    if (joined != "ok") return new ParseResult { Error = "Paste a GPS after goto, like: !npc goto GPS:Spot:100:200:300:" };
                    break;
                }
                default: return Fail();
            }
            string name = null;
            if (args.Count > nameAt) name = string.Join(" ", Slice(args, nameAt));
            return new ParseResult { Order = order, NpcName = name };
        }

        static IEnumerable<string> Slice(IList<string> a, int from) { for (int i = from; i < a.Count; i++) yield return a[i]; }

        static ParseResult Fail() { return new ParseResult { Error = "Unknown order. Orders: " + Commands }; }

        public static bool TryParseGps(string s, out Pos p)
        {
            p = default(Pos);
            if (s == null || !s.StartsWith("GPS:", StringComparison.OrdinalIgnoreCase)) return false;
            var f = s.Split(':');
            if (f.Length < 5) return false;
            double x, y, z;
            var st = NumberStyles.Float; var ci = CultureInfo.InvariantCulture;
            if (!double.TryParse(f[2], st, ci, out x) || !double.TryParse(f[3], st, ci, out y) || !double.TryParse(f[4], st, ci, out z)) return false;
            p = new Pos(x, y, z);
            return true;
        }
    }

    public class HireRequest
    {
        public bool HasFaction;
        public long Balance;
        public int OwnedCount;
        public int ServerCount;
        public int FactionCount;
    }

    public class HireDecision
    {
        public bool Ok;
        public string Reason;
    }

    public static class HireRules
    {
        public static HireDecision Check(HireRequest r, InfantryConfig c)
        {
            if (!r.HasFaction) return No("You need to be in a faction to hire soldiers (a one-person faction works).");
            if (r.OwnedCount >= c.MaxPerPlayer) return No("You already have " + r.OwnedCount + " soldiers, the most allowed (" + c.MaxPerPlayer + ").");
            if (c.MaxPerFaction > 0 && r.FactionCount >= c.MaxPerFaction) return No("Your faction already has " + r.FactionCount + " soldiers, the most allowed (" + c.MaxPerFaction + ").");
            if (r.ServerCount >= c.MaxPerServer) return No("The server is at its soldier limit (" + c.MaxPerServer + "). Try again later.");
            if (r.Balance < c.HirePrice) return No("Hiring costs " + Credits(c.HirePrice) + " SC. You have " + Credits(r.Balance) + ".");
            return new HireDecision { Ok = true };
        }

        public static string Credits(long v) { return v.ToString("N0", CultureInfo.InvariantCulture); }

        static HireDecision No(string why) { return new HireDecision { Ok = false, Reason = why }; }
    }

    public static class UpkeepRules
    {
        /// <summary>Whole days of upkeep owed since <paramref name="lastPaidUtc"/>; 0 when upkeep is off.</summary>
        public static int DaysDue(DateTime lastPaidUtc, DateTime nowUtc, InfantryConfig c)
        {
            if (c.UpkeepPerDay <= 0) return 0;
            var days = (nowUtc - lastPaidUtc).TotalDays;
            return days < 1 ? 0 : (int)Math.Floor(days);
        }
    }

    public enum RespawnAction { Wait, RespawnNow, NeedCommand }

    public static class RespawnRules
    {
        /// <summary>
        /// Advances a dead NPC's timer by <paramref name="elapsedSeconds"/> (only while its owner is online) and says what to do.
        /// When the timer is up and no medical room is within range, the NPC switches to AwaitingRespawnCommand.
        /// </summary>
        public static RespawnAction OnTick(NpcRecord rec, bool ownerOnline, double? nearestMedRoomDistance, double elapsedSeconds, InfantryConfig c)
        {
            if (rec.State != NpcState.Dead || !ownerOnline) return RespawnAction.Wait;
            rec.RespawnSecondsLeft = Math.Max(0, rec.RespawnSecondsLeft - elapsedSeconds);
            if (rec.RespawnSecondsLeft > 0) return RespawnAction.Wait;
            if (nearestMedRoomDistance.HasValue && nearestMedRoomDistance.Value <= c.MedRoomRange) return RespawnAction.RespawnNow;
            rec.State = NpcState.AwaitingRespawnCommand;
            return RespawnAction.NeedCommand;
        }

        /// <summary>Null when !npc respawn / !npc deploy may bring this NPC back now, else the reason.</summary>
        public static string CheckCommand(NpcRecord rec, double? nearestMedRoomDistance, InfantryConfig c)
        {
            if (rec.State == NpcState.Dead) return rec.Name + " is still down for " + Math.Ceiling(rec.RespawnSecondsLeft) + " s.";
            if (rec.State != NpcState.AwaitingRespawnCommand && rec.State != NpcState.Stored) return rec.Name + " doesn't need respawning.";
            if (!nearestMedRoomDistance.HasValue || nearestMedRoomDistance.Value > c.MedRoomRange)
                return "You need to be within " + c.MedRoomRange.ToString("0", CultureInfo.InvariantCulture) + " m of your or your faction's medical room.";
            return null;
        }
    }

    public enum Relation { Owner, Faction, Ally, Neutral, Hostile }

    public static class TargetRules
    {
        public static bool MayShoot(Relation rel, bool provoked)
        {
            switch (rel)
            {
                case Relation.Hostile: return true;
                case Relation.Neutral: return provoked;
                default: return false;
            }
        }
    }

    public class ProvocationLog
    {
        readonly Dictionary<long, Dictionary<long, DateTime>> m_byOwner = new Dictionary<long, Dictionary<long, DateTime>>();

        public void Record(long ownerIdentityId, long attackerIdentityId, DateTime nowUtc)
        {
            Dictionary<long, DateTime> d;
            if (!m_byOwner.TryGetValue(ownerIdentityId, out d)) m_byOwner[ownerIdentityId] = d = new Dictionary<long, DateTime>();
            d[attackerIdentityId] = nowUtc;
        }

        public bool IsProvoked(long ownerIdentityId, long attackerIdentityId, DateTime nowUtc, InfantryConfig c)
        {
            Dictionary<long, DateTime> d;
            DateTime t;
            return m_byOwner.TryGetValue(ownerIdentityId, out d) && d.TryGetValue(attackerIdentityId, out t)
                && (nowUtc - t).TotalSeconds <= c.NeutralProvokedSeconds;
        }

        /// <summary>Attackers that provoked this owner and are still in the window.</summary>
        public List<long> ActiveFor(long ownerIdentityId, DateTime nowUtc, InfantryConfig c)
        {
            var list = new List<long>();
            Dictionary<long, DateTime> d;
            if (m_byOwner.TryGetValue(ownerIdentityId, out d))
                foreach (var kv in d) if ((nowUtc - kv.Value).TotalSeconds <= c.NeutralProvokedSeconds) list.Add(kv.Key);
            return list;
        }
    }

    public class Loadout
    {
        /// <summary>Null when the NPC keeps the rifle it has.</summary>
        public string GunId;
        public string AmmoId;
        public int Magazines;
    }

    public class GunTake
    {
        /// <summary>Null when it only tops up magazines for a gun the soldier already carries.</summary>
        public string GunId;
        public string AmmoId;
        public int Magazines;
    }

    public static class GearRules
    {
        /// <summary>
        /// !npc arm: up to <paramref name="maxGuns"/> different guns, counting the ones already carried. Carried guns are
        /// topped up first, then new guns are taken in <paramref name="rankedGuns"/> order (best first), only guns whose
        /// ammo is in the cargo, each with up to <paramref name="magsPerGun"/> magazines (shared ammo is split fairly in order).
        /// </summary>
        public static List<GunTake> PickAssortment(IReadOnlyList<ItemStack> cargo, IReadOnlyList<string> rankedGuns, Func<string, string> ammoForGun,
            IReadOnlyList<string> carried, Func<string, int> carriedMags, int maxGuns, int magsPerGun)
        {
            var avail = new Dictionary<string, int>();
            foreach (var s in cargo) { int n; avail.TryGetValue(s.ItemId, out n); avail[s.ItemId] = n + (int)Math.Floor(s.Amount + 1e-6); }
            Func<string, int> left = id => { int n; return id != null && avail.TryGetValue(id, out n) ? n : 0; };
            var plannedMags = new Dictionary<string, int>();
            Func<string, int> planned = id => { int n; return plannedMags.TryGetValue(id, out n) ? n : 0; };
            var result = new List<GunTake>();
            int guns = 0;
            foreach (var g in carried)
            {
                guns++;
                var ammo = ammoForGun(g);
                if (ammo == null) continue;
                int want = magsPerGun - carriedMags(ammo) - planned(ammo);
                int take = Math.Min(want, left(ammo));
                if (take <= 0) continue;
                avail[ammo] -= take;
                plannedMags[ammo] = planned(ammo) + take;
                result.Add(new GunTake { AmmoId = ammo, Magazines = take });
            }
            foreach (var g in rankedGuns)
            {
                if (guns >= maxGuns) break;
                if (carried.Contains(g) || left(g) <= 0) continue;
                var ammo = ammoForGun(g);
                if (ammo == null) continue;
                int want = magsPerGun - carriedMags(ammo) - planned(ammo);
                int take = Math.Min(Math.Max(0, want), left(ammo));
                // A gun whose ammo is all spoken for only comes along when it brings at least one magazine of its own.
                if (take <= 0 && carriedMags(ammo) + planned(ammo) <= 0) continue;
                avail[g] -= 1;
                if (take > 0) { avail[ammo] -= take; plannedMags[ammo] = planned(ammo) + take; }
                result.Add(new GunTake { GunId = g, AmmoId = ammo, Magazines = take });
                guns++;
            }
            return result;
        }

        /// <summary>
        /// What to take from cargo: one rifle (preferring one whose ammo is in the cargo) and up to RifleMagazines magazines.
        /// With <paramref name="heldRifle"/> set, only tops its ammo up. Null when there is nothing useful to take.
        /// </summary>
        public static Loadout PickLoadout(IReadOnlyList<ItemStack> cargo, IReadOnlyList<string> rifleIds, Func<string, string> ammoForGun,
            InfantryConfig c, string heldRifle = null, int heldMags = 0)
        {
            Func<string, int> count = id => { double n = 0; foreach (var s in cargo) if (s.ItemId == id) n += s.Amount; return (int)Math.Floor(n + 1e-6); };
            if (heldRifle != null)
            {
                var ammo = ammoForGun(heldRifle);
                int want = Math.Max(0, c.RifleMagazines - heldMags);
                int take = Math.Min(want, ammo == null ? 0 : count(ammo));
                return take <= 0 ? null : new Loadout { AmmoId = ammo, Magazines = take };
            }
            string best = null;
            foreach (var rifle in rifleIds)
            {
                if (count(rifle) <= 0) continue;
                if (best == null) best = rifle;
                var a = ammoForGun(rifle);
                if (a != null && count(a) > 0) { best = rifle; break; }
            }
            if (best == null) return null;
            var ammoId = ammoForGun(best);
            return new Loadout { GunId = best, AmmoId = ammoId, Magazines = ammoId == null ? 0 : Math.Min(c.RifleMagazines, count(ammoId)) };
        }

        /// <summary>The death backpack's contents: the inventory minus one of each free starter tool.</summary>
        public static List<ItemStack> ForBackpack(IReadOnlyList<ItemStack> inventory, IReadOnlyList<string> starterToolIds)
        {
            var left = new List<string>(starterToolIds);
            var result = new List<ItemStack>();
            foreach (var s in inventory)
            {
                double amount = s.Amount;
                if (amount >= 1 && left.Remove(s.ItemId)) amount -= 1;
                if (amount > 1e-6) result.Add(new ItemStack(s.ItemId, amount));
            }
            return result;
        }
    }

    public class FoxholeSite
    {
        public bool OnVoxel;
        public bool InForeignSafeZone;
        public double NearestForeignGridDistance;
        public bool GridBelow;
    }

    public static class FoxholeRules
    {
        public static string Check(FoxholeSite s, InfantryConfig c)
        {
            if (!s.OnVoxel) return "Can only dig in the ground.";
            if (s.InForeignSafeZone) return "Can't dig inside someone else's safe zone.";
            if (s.GridBelow) return "Can't dig under a grid.";
            if (s.NearestForeignGridDistance < c.FoxholeForeignGridClearance)
                return "Too close to someone else's grid (need " + c.FoxholeForeignGridClearance.ToString("0", CultureInfo.InvariantCulture) + " m).";
            return null;
        }
    }

    /// <summary>Where each soldier stands, so a squad spreads out instead of bunching on one spot.</summary>
    public static class FormationRules
    {
        /// <summary>
        /// Follow: two columns behind the owner. Soldier <paramref name="index"/> of <paramref name="count"/> goes in row
        /// index/2 (the first row <paramref name="gap"/> metres back, then every <paramref name="spacing"/> metres), left
        /// column for even indexes, right for odd, the columns <paramref name="spacing"/> apart. A lone soldier walks
        /// straight behind. <paramref name="back"/> and <paramref name="right"/> are unit vectors.
        /// </summary>
        public static Pos FollowSlot(Pos owner, Pos back, Pos right, int index, int count, double spacing, double gap)
        {
            if (count <= 1) return owner + back * gap;
            int row = index / 2;
            double side = (index % 2 == 0 ? -0.5 : 0.5) * spacing;
            if (index == count - 1 && count % 2 == 1) side = 0; // odd one out walks at the back, in the middle
            return owner + back * (gap + row * spacing) + right * side;
        }

        /// <summary>
        /// Hold / goto: a ring around the point, at least <paramref name="spacing"/> metres between neighbours.
        /// A lone soldier stands on the point itself.
        /// </summary>
        /// <summary>
        /// The point <paramref name="distance"/> metres back along the owner's recent path (<paramref name="trail"/>,
        /// oldest first, ending near <paramref name="owner"/>). Walking the owner's own path gets soldiers up stairs and
        /// through doors. Past the end of the trail: its oldest point; no trail: the owner.
        /// </summary>
        /// <summary>
        /// Fan out: a wide line abreast <paramref name="gap"/> metres behind the owner, soldiers <paramref name="spacing"/>
        /// apart, the first in the middle, then alternating right and left outwards.
        /// </summary>
        public static Pos FanSlot(Pos owner, Pos back, Pos right, int index, double spacing, double gap)
        {
            int k = (index + 1) / 2;
            double side = index == 0 ? 0 : (index % 2 == 1 ? 1 : -1) * k * spacing;
            return owner + back * gap + right * side;
        }

        /// <summary>
        /// Spread out in rings round <paramref name="center"/>: ring k (1, 2, ...) holds 6k soldiers at k * spacing
        /// metres, evenly round the circle, so neighbours stay about <paramref name="spacing"/> apart.
        /// <paramref name="forward"/> and <paramref name="right"/> are horizontal unit vectors.
        /// </summary>
        public static Pos RingSlot(Pos center, Pos forward, Pos right, int index, double spacing)
        {
            int ring = 1, first = 0;
            while (index >= first + 6 * ring) { first += 6 * ring; ring++; }
            int n = 6 * ring, i = index - first;
            double a = 2 * Math.PI * i / n + (ring % 2 == 0 ? Math.PI / n : 0);
            double r = ring * spacing;
            return center + forward * (Math.Cos(a) * r) + right * (Math.Sin(a) * r);
        }

        /// <summary>A line across <paramref name="right"/> centred on <paramref name="center"/>, soldiers <paramref name="spacing"/> apart.</summary>
        public static Pos LineSlot(Pos center, Pos right, int index, int count, double spacing)
        {
            return center + right * ((index - (count - 1) / 2.0) * spacing);
        }

        public static Pos TrailPoint(IList<Pos> trail, Pos owner, double distance)
        {
            var prev = owner;
            double left = distance;
            for (int i = trail.Count - 1; i >= 0; i--)
            {
                var p = trail[i];
                var d = p - prev;
                double len = Math.Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z);
                if (len >= left && len > 1e-9) return prev + d * (left / len);
                left -= len;
                prev = p;
            }
            return prev;
        }

        public static Pos SpreadSlot(Pos center, Pos axisA, Pos axisB, int index, int count, double spacing)
        {
            if (count <= 1) return center;
            double radius = Math.Max(spacing, spacing / (2 * Math.Sin(Math.PI / count))); // neighbours a full spacing apart
            double angle = 2 * Math.PI * index / count;
            return center + axisA * (Math.Cos(angle) * radius) + axisB * (Math.Sin(angle) * radius);
        }
    }
}
