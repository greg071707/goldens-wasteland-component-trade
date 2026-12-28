// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using GwInfantry.Core;
using Xunit;

namespace GwInfantry.Tests
{
    public class PosTests
    {
        [Fact]
        public void DistanceTo_IsEuclidean()
        {
            Assert.Equal(5.0, new Pos(0, 0, 0).DistanceTo(new Pos(3, 4, 0)), 6);
        }
    }

    public class ConfigTests
    {
        [Fact]
        public void Config_Defaults()
        {
            var c = new InfantryConfig();
            Assert.Equal(2, c.MaxPerPlayer);
            Assert.Equal(20, c.MaxPerServer);
            Assert.Equal(100000, c.HirePrice);
            Assert.Equal(0, c.UpkeepPerDay);
            Assert.Equal(30, c.RespawnSeconds);
            Assert.Equal(300, c.MedRoomRange);
            Assert.Equal(30, c.RifleMagazines);
            Assert.Equal(300, c.NeutralProvokedSeconds);
            Assert.Equal(30, c.FoxholeForeignGridClearance);
            Assert.Equal("MyObjectBuilder_HumanoidBot/CombatAstronaut", c.BotDefinition);
        }

        [Fact]
        public void Config_MissingFileIsCreatedWithDefaults()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            var c = InfantryConfig.LoadOrCreate(path);
            Assert.True(File.Exists(path));
            Assert.Equal(2, c.MaxPerPlayer);
            File.Delete(path);
        }

        [Fact]
        public void Config_OldDeepFoxholeBecomesChestDeep()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            File.WriteAllText(path, "{\"ConfigVersion\": 2, \"FoxholeDepth\": 2.0, \"FoxholeRadius\": 1.5}");
            var c = InfantryConfig.LoadOrCreate(path);
            Assert.Equal(1.2, c.FoxholeDepth);
            Assert.Equal(1.0, c.FoxholeRadius);
            File.Delete(path);
        }

        [Fact]
        public void FanOut_WideLineCentredBehindOwner()
        {
            var owner = new Pos(0, 0, 0); var back = new Pos(0, -1, 0); var right = new Pos(1, 0, 0);
            var a = FormationRules.FanSlot(owner, back, right, 0, 8, 4);
            var b = FormationRules.FanSlot(owner, back, right, 1, 8, 4);
            var c = FormationRules.FanSlot(owner, back, right, 2, 8, 4);
            var d = FormationRules.FanSlot(owner, back, right, 3, 8, 4);
            Assert.Equal(0, a.X, 3); Assert.Equal(-4, a.Y, 3);
            Assert.Equal(8, b.X, 3); Assert.Equal(-8, c.X, 3); Assert.Equal(16, d.X, 3);
            Assert.Equal(-4, d.Y, 3);
        }

        [Fact]
        public void Trail_PointFoundAlongOwnerPath()
        {
            // Owner walked east 10 m, then north 10 m (up some stairs); trail is oldest first.
            var trail = new List<Pos>();
            for (int i = 0; i <= 10; i++) trail.Add(new Pos(i, 0, 0));
            for (int i = 1; i <= 10; i++) trail.Add(new Pos(10, i, 0));
            var owner = new Pos(10, 10, 0);
            var p = FormationRules.TrailPoint(trail, owner, 4);
            Assert.Equal(10, p.X, 3); Assert.Equal(6, p.Y, 3);
            p = FormationRules.TrailPoint(trail, owner, 13);
            Assert.Equal(7, p.X, 3); Assert.Equal(0, p.Y, 3);
            // Longer than the trail: its oldest point.
            p = FormationRules.TrailPoint(trail, owner, 100);
            Assert.Equal(0, p.X, 3);
            // No trail: the owner's spot.
            p = FormationRules.TrailPoint(new List<Pos>(), owner, 5);
            Assert.Equal(10, p.Y, 3);
        }

        [Fact]
        public void Config_OldFileGetsWiderCargoRange_NewSettingKept()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            File.WriteAllText(path, "{\"HirePrice\": 5000, \"CargoRange\": 50}");
            var c = InfantryConfig.LoadOrCreate(path);
            Assert.Equal(150, c.CargoRange);
            Assert.Equal(8, c.ConfigVersion);
            Assert.Equal(5000, c.HirePrice);
            // Once updated, an admin's own choice (even below 150) stays.
            c.CargoRange = 80;
            File.WriteAllText(path, Newtonsoft.Json.JsonConvert.SerializeObject(c));
            Assert.Equal(80, InfantryConfig.LoadOrCreate(path).CargoRange);
            File.Delete(path);
        }

        [Fact]
        public void Config_SavedValuesAreRead()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            File.WriteAllText(path, "{\"HirePrice\": 5000, \"UpkeepPerDay\": 250}");
            var c = InfantryConfig.LoadOrCreate(path);
            Assert.Equal(5000, c.HirePrice);
            Assert.Equal(250, c.UpkeepPerDay);
            Assert.Equal(2, c.MaxPerPlayer);
            File.Delete(path);
        }
    }

    public class RegistryTests
    {
        static NpcRecord Rec(ulong owner, string name, NpcState st)
        {
            return new NpcRecord
            {
                Id = Guid.NewGuid(), OwnerSteamId = owner, OwnerIdentityId = 77, Name = name, State = st,
                CharacterEntityId = 123, CryoBlockEntityId = 456, DiedAtUtc = new DateTime(2026, 12, 4, 1, 2, 3, DateTimeKind.Utc),
                RespawnSecondsLeft = 12.5, BackpackEntityId = 9, BackpackPos = new Pos(1, 2, 3),
                LastUpkeepUtc = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc),
                Order = new Order { Kind = OrderKind.Goto, Point = new Pos(4, 5, 6), TargetEntityId = 8 },
                StoredItems = new List<ItemStack> { new ItemStack("PhysicalGunObject/AutomaticRifleItem", 1) }
            };
        }

        [Fact]
        public void Registry_RoundTripsEveryState()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            var reg = new NpcRegistry();
            foreach (NpcState st in Enum.GetValues(typeof(NpcState))) reg.Add(Rec(1, st.ToString(), st));
            reg.Save(path);
            var back = NpcRegistry.Load(path);
            Assert.Equal(reg.All.Count, back.All.Count);
            foreach (var r in reg.All)
            {
                var b = back.FindByName(1, r.Name);
                Assert.NotNull(b);
                Assert.Equal(r.Id, b.Id);
                Assert.Equal(r.State, b.State);
                Assert.Equal(r.OwnerIdentityId, b.OwnerIdentityId);
                Assert.Equal(r.CharacterEntityId, b.CharacterEntityId);
                Assert.Equal(r.CryoBlockEntityId, b.CryoBlockEntityId);
                Assert.Equal(r.DiedAtUtc, b.DiedAtUtc);
                Assert.Equal(r.RespawnSecondsLeft, b.RespawnSecondsLeft);
                Assert.Equal(r.BackpackEntityId, b.BackpackEntityId);
                Assert.Equal(3, b.BackpackPos.Value.Z);
                Assert.Equal(r.LastUpkeepUtc, b.LastUpkeepUtc);
                Assert.Equal(OrderKind.Goto, b.Order.Kind);
                Assert.Equal(6, b.Order.Point.Z);
                Assert.Equal("PhysicalGunObject/AutomaticRifleItem", b.StoredItems[0].ItemId);
            }
            File.Delete(path);
        }

        [Fact]
        public void Registry_FindByName_IsCaseInsensitive_AndPerOwner()
        {
            var reg = new NpcRegistry();
            reg.Add(Rec(1, "Bob", NpcState.Active));
            reg.Add(Rec(2, "Bob", NpcState.Active));
            Assert.Equal(1UL, reg.FindByName(1, "bob").OwnerSteamId);
            Assert.Equal(2UL, reg.FindByName(2, "BOB").OwnerSteamId);
            Assert.Null(reg.FindByName(3, "Bob"));
            Assert.Single(reg.ForOwner(1));
        }

        [Fact]
        public void Registry_SaveOverExisting_ReplacesAndClearsFailFlag()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            var reg = new NpcRegistry();
            reg.Add(Rec(1, "A", NpcState.Active));
            reg.Save(path);
            reg.Add(Rec(1, "B", NpcState.Active));
            reg.Save(path);
            Assert.Equal(2, NpcRegistry.Load(path).All.Count);
            Assert.False(NpcRegistry.LastLoadFailed);
            Assert.False(File.Exists(path + ".tmp"));
            File.Delete(path);
        }

        [Fact]
        public void Registry_LoadMissingFile_IsEmpty()
        {
            Assert.Empty(NpcRegistry.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json")).All);
        }

        [Fact]
        public void Registry_LoadCorruptFile_KeepsBackupAndIsEmpty()
        {
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
            File.WriteAllText(path, "{not json");
            var reg = NpcRegistry.Load(path);
            Assert.Empty(reg.All);
            Assert.True(NpcRegistry.LastLoadFailed);
            Assert.True(File.Exists(path + ".bad"));
            File.Delete(path + ".bad");
        }

        [Fact]
        public void Reconcile_MissingEntities_BecomeStored_DeadKeepsTimer()
        {
            var reg = new NpcRegistry();
            var a = Rec(1, "A", NpcState.Active); a.CharacterEntityId = 10;
            var c = Rec(1, "C", NpcState.InCryo); c.CharacterEntityId = 11; c.CryoBlockEntityId = 20;
            var d = Rec(1, "D", NpcState.Dead); d.RespawnSecondsLeft = 17;
            var ok = Rec(1, "OK", NpcState.Active); ok.CharacterEntityId = 12;
            reg.Add(a); reg.Add(c); reg.Add(d); reg.Add(ok);
            reg.Reconcile(id => id == 12);
            Assert.Equal(NpcState.Stored, a.State);
            Assert.Equal(NpcState.Stored, c.State);
            Assert.Equal(NpcState.Dead, d.State);
            Assert.Equal(17, d.RespawnSecondsLeft);
            Assert.Equal(NpcState.Active, ok.State);
        }

        [Fact]
        public void NextName_SkipsUsedNames()
        {
            var reg = new NpcRegistry();
            reg.Add(Rec(1, "Soldier 1", NpcState.Active));
            Assert.Equal("Soldier 2", reg.NextFreeName(1));
        }
    }

    public class OrderParserTests
    {
        static readonly Pos Owner = new Pos(10, 20, 30);

        [Fact]
        public void Parse_Follow_AllNpcs()
        {
            var r = OrderParser.Parse(new[] { "follow" }, Owner);
            Assert.Null(r.Error);
            Assert.Equal(OrderKind.Follow, r.Order.Kind);
            Assert.Null(r.NpcName);
        }

        [Fact]
        public void Parse_Hold_Named()
        {
            var r = OrderParser.Parse(new[] { "hold", "Bob" }, Owner);
            Assert.Equal(OrderKind.Hold, r.Order.Kind);
            Assert.Equal(30, r.Order.Point.Z);
            Assert.Equal("Bob", r.NpcName);
        }

        [Fact]
        public void Parse_Goto_ParsesXboxGpsString()
        {
            var r = OrderParser.Parse(new[] { "goto", "GPS:Base:100.5:-20:3000:" }, Owner);
            Assert.Null(r.Error);
            Assert.Equal(OrderKind.Goto, r.Order.Kind);
            Assert.Equal(100.5, r.Order.Point.X);
            Assert.Equal(-20, r.Order.Point.Y);
            Assert.Equal(3000, r.Order.Point.Z);
        }

        [Fact]
        public void Parse_Goto_GpsNameWithSpaces_SplitAcrossArgs()
        {
            var r = OrderParser.Parse(new[] { "goto", "GPS:My", "Base:1:2:3:#FF75C9F1:", "Bob" }, Owner);
            Assert.Null(r.Error);
            Assert.Equal(3, r.Order.Point.Z);
            Assert.Equal("Bob", r.NpcName);
        }

        [Fact]
        public void Parse_Goto_BadGps_Error()
        {
            Assert.NotNull(OrderParser.Parse(new[] { "goto", "nowhere" }, Owner).Error);
            Assert.NotNull(OrderParser.Parse(new[] { "goto" }, Owner).Error);
        }

        [Fact]
        public void Parse_Recall_IsRecall()
        {
            Assert.Equal(OrderKind.Recall, OrderParser.Parse(new[] { "recall" }, Owner).Order.Kind);
        }

        [Fact]
        public void Parse_Unknown_ErrorListsCommands()
        {
            var r = OrderParser.Parse(new[] { "dance" }, Owner);
            Assert.Contains("follow", r.Error);
        }
    }

    public class HireRulesTests
    {
        static HireRequest Good() { return new HireRequest { HasFaction = true, Balance = 1000000, OwnedCount = 0, ServerCount = 0 }; }

        [Fact] public void Hire_NoFaction_Refused() { var r = Good(); r.HasFaction = false; var d = HireRules.Check(r, new InfantryConfig()); Assert.False(d.Ok); Assert.Contains("faction", d.Reason); }
        [Fact] public void Hire_AtPlayerCap_Refused() { var r = Good(); r.OwnedCount = 2; Assert.False(HireRules.Check(r, new InfantryConfig()).Ok); }
        [Fact] public void Hire_AtServerCap_Refused() { var r = Good(); r.ServerCount = 20; Assert.False(HireRules.Check(r, new InfantryConfig()).Ok); }
        [Fact] public void Hire_NotEnoughCredits_Refused() { var r = Good(); r.Balance = 99999; var d = HireRules.Check(r, new InfantryConfig()); Assert.False(d.Ok); Assert.Contains("100,000", d.Reason); }
        [Fact] public void Hire_AllGood_Ok() { Assert.True(HireRules.Check(Good(), new InfantryConfig()).Ok); }
    }

    public class UpkeepRulesTests
    {
        static readonly DateTime T0 = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

        [Fact] public void Upkeep_Off_NeverDue() { Assert.Equal(0, UpkeepRules.DaysDue(T0, T0.AddDays(10), new InfantryConfig())); }
        [Fact] public void Upkeep_FullDaysOnly() { var c = new InfantryConfig { UpkeepPerDay = 100 }; Assert.Equal(0, UpkeepRules.DaysDue(T0, T0.AddHours(23.9), c)); Assert.Equal(1, UpkeepRules.DaysDue(T0, T0.AddHours(24), c)); Assert.Equal(3, UpkeepRules.DaysDue(T0, T0.AddHours(73), c)); }
    }

    public class RespawnRulesTests
    {
        static NpcRecord Dead() { return new NpcRecord { State = NpcState.Dead, RespawnSecondsLeft = 30 }; }

        [Fact]
        public void Timer_RunsOnlyWhileOwnerOnline()
        {
            var r = Dead();
            Assert.Equal(RespawnAction.Wait, RespawnRules.OnTick(r, false, 10, 60, new InfantryConfig()));
            Assert.Equal(30, r.RespawnSecondsLeft);
        }

        [Fact]
        public void Before30s_Waits()
        {
            var r = Dead();
            Assert.Equal(RespawnAction.Wait, RespawnRules.OnTick(r, true, 10, 29, new InfantryConfig()));
            Assert.Equal(1, r.RespawnSecondsLeft, 6);
        }

        [Fact] public void At30s_MedRoomIn300m_RespawnNow() { Assert.Equal(RespawnAction.RespawnNow, RespawnRules.OnTick(Dead(), true, 300, 30, new InfantryConfig())); }

        [Fact]
        public void At30s_NoMedRoom_NeedCommand()
        {
            var r = Dead();
            Assert.Equal(RespawnAction.NeedCommand, RespawnRules.OnTick(r, true, null, 30, new InfantryConfig()));
            Assert.Equal(NpcState.AwaitingRespawnCommand, r.State);
        }

        [Fact] public void At30s_MedRoomAt301m_NeedCommand() { Assert.Equal(RespawnAction.NeedCommand, RespawnRules.OnTick(Dead(), true, 301, 30, new InfantryConfig())); }

        [Fact] public void Command_NotDead_Refused() { Assert.NotNull(RespawnRules.CheckCommand(new NpcRecord { State = NpcState.Active }, 10, new InfantryConfig())); }

        [Fact] public void Command_NoMedRoomInRange_ReasonMentions300m() { Assert.Contains("300", RespawnRules.CheckCommand(new NpcRecord { State = NpcState.AwaitingRespawnCommand }, 500, new InfantryConfig())); }

        [Fact] public void Command_StillCountingDown_Refused() { Assert.NotNull(RespawnRules.CheckCommand(Dead(), 10, new InfantryConfig())); }

        [Fact]
        public void Command_InRange_Ok()
        {
            Assert.Null(RespawnRules.CheckCommand(new NpcRecord { State = NpcState.AwaitingRespawnCommand }, 299, new InfantryConfig()));
            Assert.Null(RespawnRules.CheckCommand(new NpcRecord { State = NpcState.Stored }, 299, new InfantryConfig()));
        }
    }

    public class TargetRulesTests
    {
        static readonly DateTime T0 = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

        [Fact] public void Hostile_Yes() { Assert.True(TargetRules.MayShoot(Relation.Hostile, false)); }
        [Fact] public void Neutral_NotProvoked_No() { Assert.False(TargetRules.MayShoot(Relation.Neutral, false)); }
        [Fact] public void Neutral_Provoked_Yes() { Assert.True(TargetRules.MayShoot(Relation.Neutral, true)); }

        [Fact]
        public void Owner_Faction_Ally_NeverEvenIfProvoked()
        {
            Assert.False(TargetRules.MayShoot(Relation.Owner, true));
            Assert.False(TargetRules.MayShoot(Relation.Faction, true));
            Assert.False(TargetRules.MayShoot(Relation.Ally, true));
        }

        [Fact]
        public void Provocation_ExpiresAfterConfiguredSeconds()
        {
            var log = new ProvocationLog();
            var c = new InfantryConfig();
            log.Record(1, 2, T0);
            Assert.True(log.IsProvoked(1, 2, T0.AddSeconds(299), c));
            Assert.False(log.IsProvoked(1, 2, T0.AddSeconds(301), c));
        }

        [Fact]
        public void Provocation_IsPerAttackerAndPerOwner()
        {
            var log = new ProvocationLog();
            var c = new InfantryConfig();
            log.Record(1, 2, T0);
            Assert.False(log.IsProvoked(1, 3, T0, c));
            Assert.False(log.IsProvoked(5, 2, T0, c));
        }
    }

    public class StarterRifleConfigTests
    {
        [Fact]
        public void Version4Config_TurnsStarterRifleOff()
        {
            var path = System.IO.Path.GetTempFileName();
            System.IO.File.WriteAllText(path, "{\"ConfigVersion\":4,\"GiveStarterRifle\":true}");
            var c = InfantryConfig.LoadOrCreate(path);
            Assert.False(c.GiveStarterRifle);
            Assert.Equal(8, c.ConfigVersion);
            System.IO.File.WriteAllText(path, "{\"ConfigVersion\":5,\"GiveStarterRifle\":true}");
            Assert.True(InfantryConfig.LoadOrCreate(path).GiveStarterRifle);
        }
    }

    public class GearRulesTests
    {
        static readonly string[] Rifles = { "PhysicalGunObject/AutomaticRifleItem", "PhysicalGunObject/ModRifle" };
        static string Ammo(string gun) { return gun.EndsWith("ModRifle") ? "AmmoMagazine/ModMag" : gun.EndsWith("ModPistol") ? "AmmoMagazine/PistolMag" : "AmmoMagazine/NATO_5p56x45mm"; }
        static int None(string ammo) { return 0; }

        [Fact]
        public void Assortment_TakesRankedGunsWithAmmo_UpToMax()
        {
            var cargo = new List<ItemStack> {
                new ItemStack("PhysicalGunObject/ModRifle", 3), new ItemStack("AmmoMagazine/ModMag", 50),
                new ItemStack("PhysicalGunObject/ModPistol", 1), new ItemStack("AmmoMagazine/PistolMag", 4),
                new ItemStack("PhysicalGunObject/UltimateAutomaticRifleItem", 1), new ItemStack("AmmoMagazine/NATO_5p56x45mm", 20),
                new ItemStack("PhysicalGunObject/NoAmmoGun", 1) };
            var ranked = new[] { "PhysicalGunObject/NoAmmoGun", "PhysicalGunObject/ModRifle", "PhysicalGunObject/ModPistol", "PhysicalGunObject/UltimateAutomaticRifleItem" };
            Func<string, string> ammo = g => g.EndsWith("NoAmmoGun") ? "AmmoMagazine/Missing" : Ammo(g);
            var l = GearRules.PickAssortment(cargo, ranked, ammo, new string[0], None, 2, 10);
            Assert.Equal(2, l.Count);
            Assert.Equal("PhysicalGunObject/ModRifle", l[0].GunId);
            Assert.Equal(10, l[0].Magazines);
            Assert.Equal("PhysicalGunObject/ModPistol", l[1].GunId);
            Assert.Equal(4, l[1].Magazines);
        }

        [Fact]
        public void Assortment_CarriedGunsCountAndGetToppedUp()
        {
            var cargo = new List<ItemStack> { new ItemStack("AmmoMagazine/ModMag", 50), new ItemStack("PhysicalGunObject/ModPistol", 1), new ItemStack("AmmoMagazine/PistolMag", 9) };
            var l = GearRules.PickAssortment(cargo, new[] { "PhysicalGunObject/ModPistol" }, Ammo, new[] { "PhysicalGunObject/ModRifle" },
                a => a == "AmmoMagazine/ModMag" ? 4 : 0, 2, 10);
            Assert.Equal(2, l.Count);
            Assert.Null(l[0].GunId);
            Assert.Equal(6, l[0].Magazines);
            Assert.Equal("PhysicalGunObject/ModPistol", l[1].GunId);
            Assert.Equal(9, l[1].Magazines);
            Assert.Empty(GearRules.PickAssortment(cargo, new[] { "PhysicalGunObject/ModPistol" }, Ammo, new[] { "PhysicalGunObject/ModRifle" }, a => 10, 1, 10));
        }

        [Fact]
        public void Assortment_SharedAmmoIsSplit()
        {
            var cargo = new List<ItemStack> { new ItemStack("PhysicalGunObject/AutomaticRifleItem", 1), new ItemStack("PhysicalGunObject/UltimateAutomaticRifleItem", 1), new ItemStack("AmmoMagazine/NATO_5p56x45mm", 15) };
            var l = GearRules.PickAssortment(cargo, new[] { "PhysicalGunObject/UltimateAutomaticRifleItem", "PhysicalGunObject/AutomaticRifleItem" }, Ammo, new string[0], None, 3, 10);
            Assert.Equal(2, l.Count);
            Assert.Equal(10, l[0].Magazines);
            Assert.Equal(0, l[1].Magazines); // same ammo: the 10 already planned count for it
        }

        [Fact]
        public void Pick_TakesOneRifleAndUpTo30Mags()
        {
            var cargo = new List<ItemStack> { new ItemStack(Rifles[0], 2), new ItemStack("AmmoMagazine/NATO_5p56x45mm", 50) };
            var l = GearRules.PickLoadout(cargo, Rifles, Ammo, new InfantryConfig());
            Assert.Equal(Rifles[0], l.GunId);
            Assert.Equal(30, l.Magazines);
        }

        [Fact]
        public void Pick_FewerMags_TakesAll()
        {
            var cargo = new List<ItemStack> { new ItemStack(Rifles[0], 1), new ItemStack("AmmoMagazine/NATO_5p56x45mm", 12) };
            Assert.Equal(12, GearRules.PickLoadout(cargo, Rifles, Ammo, new InfantryConfig()).Magazines);
        }

        [Fact]
        public void Pick_PrefersRifleThatHasAmmo()
        {
            var cargo = new List<ItemStack> { new ItemStack(Rifles[0], 1), new ItemStack(Rifles[1], 1), new ItemStack("AmmoMagazine/ModMag", 5) };
            var l = GearRules.PickLoadout(cargo, Rifles, Ammo, new InfantryConfig());
            Assert.Equal(Rifles[1], l.GunId);
            Assert.Equal("AmmoMagazine/ModMag", l.AmmoId);
        }

        [Fact]
        public void Pick_NoRifle_Null()
        {
            Assert.Null(GearRules.PickLoadout(new List<ItemStack> { new ItemStack("Ore/Iron", 5) }, Rifles, Ammo, new InfantryConfig()));
        }

        [Fact]
        public void Pick_HasRifleAlready_OnlyTopsUpAmmo()
        {
            var cargo = new List<ItemStack> { new ItemStack(Rifles[0], 1), new ItemStack("AmmoMagazine/NATO_5p56x45mm", 50) };
            var l = GearRules.PickLoadout(cargo, Rifles, Ammo, new InfantryConfig(), Rifles[0], 25);
            Assert.Null(l.GunId);
            Assert.Equal(5, l.Magazines);
        }

        [Fact]
        public void ForBackpack_RemovesOneWelderOneDrill_KeepsExtras()
        {
            var tools = new[] { "PhysicalGunObject/WelderItem", "PhysicalGunObject/HandDrillItem" };
            var inv = new List<ItemStack> { new ItemStack(tools[0], 2), new ItemStack(tools[1], 1), new ItemStack(Rifles[0], 1) };
            var bp = GearRules.ForBackpack(inv, tools);
            Assert.Equal(2, bp.Count);
            Assert.Equal(1.0, bp.Find(s => s.ItemId == tools[0]).Amount, 6);
            Assert.Null(bp.Find(s => s.ItemId == tools[1]));
        }

        [Fact]
        public void ForBackpack_KeepsFractionalOreAndIngots()
        {
            var tools = new[] { "PhysicalGunObject/WelderItem", "PhysicalGunObject/HandDrillItem" };
            var inv = new List<ItemStack> { new ItemStack(tools[0], 1), new ItemStack("Ore/Iron", 12.75), new ItemStack("Ingot/Gold", 0.4) };
            var bp = GearRules.ForBackpack(inv, tools);
            Assert.Equal(12.75, bp.Find(s => s.ItemId == "Ore/Iron").Amount, 6);
            Assert.Equal(0.4, bp.Find(s => s.ItemId == "Ingot/Gold").Amount, 6);
            Assert.Null(bp.Find(s => s.ItemId == tools[0]));
        }

        [Fact]
        public void Pick_CountsMagazinesAsWholeNumbers()
        {
            var cargo = new List<ItemStack> { new ItemStack(Rifles[0], 1), new ItemStack("AmmoMagazine/NATO_5p56x45mm", 6), new ItemStack("AmmoMagazine/NATO_5p56x45mm", 6) };
            var l = GearRules.PickLoadout(cargo, Rifles, Ammo, new InfantryConfig());
            Assert.Equal(12, l.Magazines);
        }
    }

    public class FoxholeRulesTests
    {
        static FoxholeSite Open() { return new FoxholeSite { OnVoxel = true, InForeignSafeZone = false, NearestForeignGridDistance = 1000, GridBelow = false }; }

        [Fact] public void Allowed_OpenGround() { Assert.Null(FoxholeRules.Check(Open(), new InfantryConfig())); }
        [Fact] public void Refused_NotOnVoxel() { var s = Open(); s.OnVoxel = false; Assert.NotNull(FoxholeRules.Check(s, new InfantryConfig())); }
        [Fact] public void Refused_ForeignSafeZone() { var s = Open(); s.InForeignSafeZone = true; Assert.NotNull(FoxholeRules.Check(s, new InfantryConfig())); }

        [Fact]
        public void Refused_ForeignGridWithin30m()
        {
            var s = Open(); s.NearestForeignGridDistance = 29.9;
            Assert.NotNull(FoxholeRules.Check(s, new InfantryConfig()));
            s.NearestForeignGridDistance = 30.1;
            Assert.Null(FoxholeRules.Check(s, new InfantryConfig()));
        }

        [Fact] public void Refused_GridBelow() { var s = Open(); s.GridBelow = true; Assert.NotNull(FoxholeRules.Check(s, new InfantryConfig())); }
    }

    public class FactionLimitTests
    {
        [Fact]
        public void Hire_AtFactionCap_Refused()
        {
            var r = new HireRequest { HasFaction = true, Balance = 1000000, OwnedCount = 1, ServerCount = 5, FactionCount = 10 };
            var d = HireRules.Check(r, new InfantryConfig());
            Assert.False(d.Ok);
            Assert.Contains("faction", d.Reason);
        }

        [Fact]
        public void Hire_BelowFactionCap_Ok()
        {
            var r = new HireRequest { HasFaction = true, Balance = 1000000, OwnedCount = 1, ServerCount = 5, FactionCount = 9 };
            Assert.True(HireRules.Check(r, new InfantryConfig()).Ok);
        }

        [Fact]
        public void Default_TenPerFaction() { Assert.Equal(10, new InfantryConfig().MaxPerFaction); }
    }

    public class FormationRulesTests
    {
        static readonly Pos O = new Pos(0, 0, 0), Back = new Pos(0, 0, 1), Right = new Pos(1, 0, 0), Fwd = new Pos(0, 0, -1);

        [Fact]
        public void Follow_Lone_StraightBehind()
        {
            var p = FormationRules.FollowSlot(O, Back, Right, 0, 1, 3, 4);
            Assert.Equal(0, p.X, 6); Assert.Equal(4, p.Z, 6);
        }

        [Fact]
        public void Follow_FourSoldiers_TwoColumnsTwoRows()
        {
            var a = FormationRules.FollowSlot(O, Back, Right, 0, 4, 3, 4);
            var b = FormationRules.FollowSlot(O, Back, Right, 1, 4, 3, 4);
            var c = FormationRules.FollowSlot(O, Back, Right, 2, 4, 3, 4);
            var d = FormationRules.FollowSlot(O, Back, Right, 3, 4, 3, 4);
            Assert.Equal(-1.5, a.X, 6); Assert.Equal(4, a.Z, 6);
            Assert.Equal(1.5, b.X, 6); Assert.Equal(4, b.Z, 6);
            Assert.Equal(-1.5, c.X, 6); Assert.Equal(7, c.Z, 6);
            Assert.Equal(1.5, d.X, 6); Assert.Equal(7, d.Z, 6);
        }

        [Fact]
        public void Follow_OddCount_LastInMiddle()
        {
            var p = FormationRules.FollowSlot(O, Back, Right, 2, 3, 3, 4);
            Assert.Equal(0, p.X, 6); Assert.Equal(7, p.Z, 6);
        }

        [Fact]
        public void Spread_NeighboursAtLeastSpacingApart()
        {
            for (int n = 2; n <= 12; n++)
            {
                var a = FormationRules.SpreadSlot(O, Right, Fwd, 0, n, 3);
                var b = FormationRules.SpreadSlot(O, Right, Fwd, 1, n, 3);
                Assert.True(a.DistanceTo(b) >= 2.99, "n=" + n + " gap " + a.DistanceTo(b));
            }
        }

        [Fact]
        public void Spread_Lone_OnThePoint()
        {
            Assert.Equal(0, FormationRules.SpreadSlot(new Pos(5, 0, 5), Right, Fwd, 0, 1, 3).DistanceTo(new Pos(5, 0, 5)), 6);
        }
    }
}

namespace GwInfantry.Tests
{
    using GwInfantry.Core;
    using Xunit;

    public class SpawnDefaultsTests
    {
        [Fact] public void NothingSpawnsByItself() { var c = new InfantryConfig(); Assert.False(c.AutoRespawn); Assert.False(c.PurgeAllOnStart); }
        [Fact] public void SpawnsAreStaggered() { Assert.True(new InfantryConfig().SpawnIntervalSeconds >= 1); }
        [Fact] public void ManualRespawnStillAllowedAfterTimer()
        {
            var r = new NpcRecord { Name = "A", State = NpcState.Dead, RespawnSecondsLeft = 30 };
            Assert.Equal(RespawnAction.NeedCommand, RespawnRules.OnTick(r, true, null, 30, new InfantryConfig()));
            Assert.Null(RespawnRules.CheckCommand(r, 10, new InfantryConfig()));
        }
    
        [Fact]
        public void Version3Config_GetsOneTimePurge()
        {
            var path = System.IO.Path.GetTempFileName();
            System.IO.File.WriteAllText(path, "{\"ConfigVersion\":3,\"HirePrice\":1000000}");
            var c = InfantryConfig.LoadOrCreate(path);
            Assert.True(c.PurgeAllOnStart);
            Assert.Equal(8, c.ConfigVersion);
            Assert.Equal(1000000, c.HirePrice);
            c.PurgeAllOnStart = false;
            System.IO.File.WriteAllText(path, Newtonsoft.Json.JsonConvert.SerializeObject(c));
            Assert.False(InfantryConfig.LoadOrCreate(path).PurgeAllOnStart); // only once
            System.IO.File.Delete(path);
        }
    
        static readonly Pos F = new Pos(1, 0, 0), R = new Pos(0, 0, 1), O = new Pos(0, 0, 0);

        [Fact]
        public void RingSlots_AreAllAtLeastSpacingApart()
        {
            var slots = new List<Pos>();
            for (int i = 0; i < 30; i++) slots.Add(FormationRules.RingSlot(O, F, R, i, 6));
            for (int i = 0; i < slots.Count; i++)
            {
                Assert.True(slots[i].DistanceTo(O) >= 5.99);
                for (int j = i + 1; j < slots.Count; j++) Assert.True(slots[i].DistanceTo(slots[j]) > 5.0, i + "-" + j);
            }
        }

        [Fact]
        public void RingSlot_FirstSixOnInnerRing_NextOnSecond()
        {
            Assert.Equal(6, FormationRules.RingSlot(O, F, R, 5, 6).DistanceTo(O), 3);
            Assert.Equal(12, FormationRules.RingSlot(O, F, R, 6, 6).DistanceTo(O), 3);
        }

        [Fact]
        public void LineSlots_CentredAndEvenlySpaced()
        {
            var a = FormationRules.LineSlot(O, R, 0, 3, 6); var b = FormationRules.LineSlot(O, R, 1, 3, 6); var c = FormationRules.LineSlot(O, R, 2, 3, 6);
            Assert.Equal(-6, a.Z, 6); Assert.Equal(0, b.Z, 6); Assert.Equal(6, c.Z, 6);
        }
    }
}

namespace GwInfantry.Tests
{
    public class CommandRulesTests
    {
        static MapOrder Move() { return new MapOrder { Steam = "76561198000000001", Kind = "move", Ids = new List<string> { Guid.NewGuid().ToString("N") }, X = 1, Y = 2, Z = 3 }; }

        [Fact]
        public void Check_AcceptsWellFormedMove() { Assert.Null(CommandRules.Check(Move())); }

        [Fact]
        public void Check_RejectsUnknownKind() { var o = Move(); o.Kind = "nuke"; Assert.NotNull(CommandRules.Check(o)); }

        [Fact]
        public void Check_RejectsMissingPointAndBadIds()
        {
            var o = Move(); o.X = null; Assert.NotNull(CommandRules.Check(o));
            o = Move(); o.Ids = new List<string> { "not-a-guid" }; Assert.NotNull(CommandRules.Check(o));
            o = Move(); o.Ids.Clear(); Assert.NotNull(CommandRules.Check(o));
            o = Move(); o.X = double.NaN; Assert.NotNull(CommandRules.Check(o));
            o = Move(); o.Steam = "abc"; Assert.NotNull(CommandRules.Check(o));
        }

        [Fact]
        public void Check_EmbarkNeedsGrid_AttackNeedsTarget()
        {
            var o = Move(); o.Kind = "embark"; o.X = o.Y = o.Z = null; Assert.NotNull(CommandRules.Check(o));
            o.Grid = "123456"; Assert.Null(CommandRules.Check(o));
            o = Move(); o.Kind = "attack"; o.X = null; Assert.NotNull(CommandRules.Check(o));
            o.Target = "99"; Assert.Null(CommandRules.Check(o));
            o = Move(); o.Kind = "attack"; o.Grid = "77"; Assert.Null(CommandRules.Check(o)); // block on a grid, with a point
        }

        [Fact]
        public void Check_FocusNeedsNoSoldiers()
        {
            var o = new MapOrder { Steam = "5", Kind = "focus", X = 0, Y = 0, Z = 0 };
            Assert.Null(CommandRules.Check(o));
        }

        [Fact]
        public void LinkCodes_AreSixUnambiguousChars()
        {
            var rng = new Random(1);
            for (int i = 0; i < 200; i++)
            {
                var c = CommandRules.NewLinkCode(rng);
                Assert.True(CommandRules.LooksLikeCode(c), c);
                Assert.DoesNotContain('O', c); Assert.DoesNotContain('0', c); Assert.DoesNotContain('I', c); Assert.DoesNotContain('1', c);
            }
            Assert.False(CommandRules.LooksLikeCode("ABC12"));
        }

        [Fact]
        public void Pack_RoundTrips()
        {
            var blocks = new List<CommandRules.BlockCell>();
            for (int i = -300; i < 300; i++)
                blocks.Add(new CommandRules.BlockCell { MinX = (short)i, MinY = (short)(-i * 3), MinZ = 7, SizeX = 1, SizeY = 2, SizeZ = 3, Kind = CommandRules.BlockKind.Door });
            var back = CommandRules.Unpack(CommandRules.Pack(blocks));
            Assert.Equal(blocks.Count, back.Count);
            for (int i = 0; i < blocks.Count; i++)
            {
                Assert.Equal(blocks[i].MinX, back[i].MinX); Assert.Equal(blocks[i].MinY, back[i].MinY); Assert.Equal(blocks[i].MinZ, back[i].MinZ);
                Assert.Equal(blocks[i].SizeY, back[i].SizeY); Assert.Equal(blocks[i].Kind, back[i].Kind);
            }
        }

        [Fact]
        public void PackHeights_IsDecimetresInt16()
        {
            var b = Convert.FromBase64String(CommandRules.PackHeights(new List<double> { 1.26, -3.0, 99999 }));
            Assert.Equal(6, b.Length);
            Assert.Equal(13, (short)(b[0] | b[1] << 8));
            Assert.Equal(-30, (short)(b[2] | b[3] << 8));
            Assert.Equal(short.MaxValue, (short)(b[4] | b[5] << 8));
        }

        [Fact]
        public void NewOrderKind_IsAppended()
        {
            Assert.Equal(8, (int)OrderKind.Recall);
            Assert.Equal(9, (int)OrderKind.Embark);
        }
    }
}
