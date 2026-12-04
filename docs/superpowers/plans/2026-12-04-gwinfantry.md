# GwInfantry (hired NPC infantry) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Torch plugin that lets players hire CombatAstronaut NPCs with space credits and command them by `!npc` chat commands (follow, hold, go to GPS, attack, board seats, weld, dig foxhole, recall), with 30 s respawn at a medical room, backpacks, and cryo/despawn while the owner is offline.

**Architecture:** Two layers. `src/Core/` is plain C# with no game references (rules, records, parsing, persistence) and is unit-tested. `src/Game/` is thin adapters that read the world, call the Core rules and drive the game (spawn via `IMyNPCSpawnerSessionComponent.SpawnBot`, movement and combat via the game's own CombatBehavior AI). A plugin tick (every 60 game ticks) runs each NPC's controller.

**Tech Stack:** C# 7.3, .NET Framework 4.8, Torch plugin API, Space Engineers Dedicated Server DLLs; xUnit 2.x test project (net48) compiling only `src/Core/**`; GitHub Actions on windows-latest.

**Spec:** project doc `claude/NPC-INFANTRY-DESIGN.md` (copy into the repo at `gwinfantry/DESIGN.md` in Task 1). Code map: `claude/NPC-AI-SOURCE-MAP.md`.

## Global Constraints

- Torch plugin in repo `greg071707/goldens-wasteland-component-trade`, folder `gwinfantry/`, workflow `.github/workflows/build-gwinfantry.yml`, artifact "GwInfantry" = `manifest.xml` + `GwInfantry.dll` at its root. Copy the csproj/workflow pattern of `gwcleanup/` exactly (net48, LangVersion 7.3, TorchDir/SEBin properties, SteamCMD cache).
- New plugin GUID (generate once, record in README). Config `Instance/GwInfantry.json`; state `Instance/GwInfantryState.json`.
- Server-side only; every player feature is reachable from chat (`!npc ...`). No client mod.
- Bot definition `MyObjectBuilder_HumanoidBot/CombatAstronaut`, spawned with the owner's faction tag.
- Owner must be in a faction to hire.
- Defaults: MaxPerPlayer **2**, MaxPerServer **20**, RespawnSeconds **30**, MedRoomRange **300** m (from the owner), RifleMagazines **30**.
- Starter kit on hire and every respawn: **welder + hand drill only**. Starter tools never go into a death backpack.
- Gear from owner/faction cargo: **1 rifle + up to 30 of its magazines**.
- Targets: hostile to owner's faction; neutrals only after they shoot the owner (that attacker only, for a configured time); never owner, faction or allies.
- No medical room within 300 m of the owner: NPC waits for `!npc respawn` (also used by `!npc deploy`).
- Owner offline: NPC into a free owner/faction cryo pod nearby, else despawn; state saved either way. Cryo NPCs stay in the world (offline-raid-protection plugin protects them).
- Every call into game internals (non-ModAPI types) goes through `src/Game/Internals.cs` wrapped in try/catch; on failure the feature is disabled with one log line, never a server crash.
- Credits use the same balance as the server's `!eco` plugin (Task 4 confirms which).

## Review Focus

1. **Server restart mid-state** (NPC dead with timer running, in cryo, seated, awaiting `!npc respawn`): after restart every paid NPC is still in the registry with a sane state; nothing lost, nothing duplicated. Test in Task 3 (registry round-trip of every `NpcState`) and Task 12 (load reconciliation).
2. **Owner leaves or changes faction**: NPCs must not keep the old faction and shoot the owner's new friends. Expected: they follow the owner's current faction; with no faction they hold position and refuse orders until the owner joins one. Test in Task 6.
3. **Spawn fails after credits are taken** (bot limit, bad position): credits refunded, record not created. Test in Task 4.
4. **Seated NPC's grid is ground down, merged or deleted / med room destroyed during the 30 s timer**: NPC is ejected or falls back to the death/`!npc respawn` path, never stuck in a vanished seat. Test in Task 9 and Task 8.
5. **Owner disconnects while an NPC is dead or carrying a looted backpack**: the 30 s timer is paused, not fired into an empty world; on return `!npc deploy` handles it. Test in Task 8 (RespawnRules with owner offline).

---

## File Structure

```
gwinfantry/
  GwInfantry.csproj          plugin (net48), Compile src/**
  manifest.xml
  README.md                  install, commands, tested modded guns, GUID
  DESIGN.md                  copy of the spec
  src/Core/                  NO game references
    Pos.cs                   struct Pos { double X, Y, Z; DistanceTo }
    InfantryConfig.cs        all config values + defaults
    NpcRecord.cs             NpcRecord, NpcState, Order, OrderKind
    NpcRegistry.cs           in-memory set + JSON Save/Load
    OrderParser.cs           chat args -> ParseResult
    HireRules.cs             hire checks
    RespawnRules.cs          timer / med room / command decisions
    TargetRules.cs           relation filter + ProvocationLog
    GearRules.cs             loadout pick, backpack stripping
    FoxholeRules.cs          dig permission checks
  src/Game/
    InfantryPlugin.cs        TorchPluginBase: load/save, tick, session hooks
    InfantryCommands.cs      Torch CommandModule "npc"
    Internals.cs             all non-ModAPI calls, guarded
    BotDriver.cs             spawn/despawn, apply Order each tick
    EconomyService.cs        balance read/charge/refund
    GearService.cs           cargo scan, move items into bot
    LifecycleService.cs      death, respawn, backpack, offline/deploy
    SeatService.cs           board/exit
    WeldService.cs           weld unfinished blocks
    FoxholeService.cs        voxel cut
  tests/GwInfantry.Tests/
    GwInfantry.Tests.csproj  net48 xUnit, Compile Include="../../src/Core/**/*.cs"
    *Tests.cs                one file per Core file
.github/workflows/build-gwinfantry.yml   build + dotnet test + package
```

---

### Task 1: Scaffold, build and test pipeline

**Files:**
- Create: `gwinfantry/GwInfantry.csproj`, `gwinfantry/manifest.xml`, `gwinfantry/DESIGN.md`, `gwinfantry/src/Core/Pos.cs`, `gwinfantry/src/Game/InfantryPlugin.cs`, `gwinfantry/tests/GwInfantry.Tests/GwInfantry.Tests.csproj`, `gwinfantry/tests/GwInfantry.Tests/PosTests.cs`, `.github/workflows/build-gwinfantry.yml`

**Interfaces:**
- Produces: `struct Pos(double x, double y, double z)` with `double DistanceTo(Pos other)`; `InfantryPlugin : TorchPluginBase` with `public static InfantryPlugin Instance`.

- [ ] **Step 1: Write the failing test** `PosTests.DistanceTo_IsEuclidean`: `Assert.Equal(5.0, new Pos(0,0,0).DistanceTo(new Pos(3,4,0)), 6)`.
- [ ] **Step 2: Add workflow** copying `build-gwcleanup.yml`, paths `gwinfantry/**`, plus a step `dotnet test gwinfantry/tests/GwInfantry.Tests -c Release` before Build (test project needs no game DLLs). Push; expected: test step FAILS (Pos missing).
- [ ] **Step 3: Implement `Pos`**, empty `InfantryPlugin` that logs "GwInfantry loaded" in `Init`, csproj (copy GwCleanup.csproj, AssemblyName GwInfantry, exclude `tests/**` from Compile), manifest with a new GUID.
- [ ] **Step 4: Run workflow.** Expected: tests pass, artifact "GwInfantry" contains `manifest.xml` + `GwInfantry.dll`.
- [ ] **Step 5: Commit** `feat(gwinfantry): scaffold plugin, tests and build`.

### Task 2: Spike: driving a hired bot (throwaway, needs owner in game)

The one big unknown: can the plugin steer a CombatAstronaut while its CombatBehavior tree runs, without the tree fighting the plugin? Candidates found in the decompiled source: (a) move the bot's guard/leash spot (`TakeGuardPosition`, `StandGuard`, `IsWithinLeash` in `MyCombatAstronautActions`) to the order point each tick; (b) `MyBotNavigation.Goto(Vector3D, float, MyEntity)` / `Follow(MyEntity, float)` / `Stop()` directly; (c) a squad anchored to a grid (`SpawnBot(..., squadGridEntityId)`). Seating: `MyCockpit.AttachPilot(character, ...)` as `MyGridBotPopulator` does.

**Files:**
- Create: `gwinfantry/src/Game/Internals.cs` (guarded wrappers used by the spike), `gwinfantry/src/Game/DevCommands.cs` (admin-only `!npcdev spawn|goto|follow|stop|seat|guard`), `gwinfantry/SPIKE-NOTES.md`

**Interfaces:**
- Produces (decided by the spike, recorded in SPIKE-NOTES.md and used by Task 5): which of (a)/(b)/(c) moves a bot reliably; how to find the `MyAgentBot` for a character id; whether seating via `AttachPilot` keeps the bot seated.

- [ ] **Step 1: Implement dev commands** with each candidate method; all calls through `Internals` with try/catch logging.
- [ ] **Step 2: Build; owner installs and runs the in-game checklist** in SPIKE-NOTES.md: spawn 1 bot; `goto` a GPS 50 m away (arrives?); `follow` while walking (keeps up? stops at ~3 m?); shoot a hostile spider near it (does it fight, then resume the order?); `seat` in a cockpit (stays seated after 2 min?); `stop`.
- [ ] **Step 3: Record results and the chosen method** in SPIKE-NOTES.md. If none works, stop and report to the owner before Task 5.
- [ ] **Step 4: Commit** `spike(gwinfantry): bot control findings`. DevCommands stays admin-only and is removed in Task 13.

### Task 3: Config, records, registry and persistence

**Files:**
- Create: `src/Core/InfantryConfig.cs`, `src/Core/NpcRecord.cs`, `src/Core/NpcRegistry.cs`, tests `InfantryConfigTests.cs`, `NpcRegistryTests.cs`

**Interfaces:**
- Produces:
  - `class InfantryConfig { int MaxPerPlayer=2; int MaxPerServer=20; long HirePrice=100000; int RespawnSeconds=30; double MedRoomRange=300; int RifleMagazines=30; double CargoRange=50; double BackpackFetchRange=150; double WeldRange=20; double FoxholeRadius=1.5; double FoxholeDepth=2.0; double FoxholeForeignGridClearance=30; int NeutralProvokedSeconds=300; double CryoSearchRange=300; string BotDefinition="MyObjectBuilder_HumanoidBot/CombatAstronaut"; List<string> RifleItemIds; static InfantryConfig LoadOrCreate(string path) }` (HirePrice default is a placeholder; owner sets it.)
  - `enum NpcState { Active, Dead, AwaitingRespawnCommand, InCryo, Stored }`
  - `enum OrderKind { Follow, Hold, Goto, Attack, Board, Exit, Weld, Dig, Recall }`
  - `class Order { OrderKind Kind; Pos Point; long TargetEntityId; }`
  - `class NpcRecord { Guid Id; ulong OwnerSteamId; long OwnerIdentityId; string Name; NpcState State; long CharacterEntityId; long CryoBlockEntityId; DateTime? DiedAtUtc; double RespawnSecondsLeft; long BackpackEntityId; Pos? BackpackPos; Order Order; }`
  - `class NpcRegistry { void Add(NpcRecord); bool Remove(Guid); IReadOnlyList<NpcRecord> All; IReadOnlyList<NpcRecord> ForOwner(ulong steamId); NpcRecord FindByName(ulong steamId, string name); NpcRecord FindByCharacter(long entityId); void Save(string path); static NpcRegistry Load(string path) }` (Newtonsoft.Json; Save writes to `path + ".tmp"` then replaces.)

- [ ] **Step 1: Write failing tests:** `Config_Defaults` (asserts every default above); `Config_MissingFileIsCreatedWithDefaults`; `Registry_RoundTripsEveryState` (one record per `NpcState`, save, load, all fields equal); `Registry_FindByName_IsCaseInsensitive_AndPerOwner`; `Registry_LoadMissingFile_IsEmpty`; `Registry_LoadCorruptFile_KeepsBackupAndIsEmpty` (corrupt file renamed to `.bad`).
- [ ] **Step 2: Run** `dotnet test gwinfantry/tests/GwInfantry.Tests`; expected FAIL.
- [ ] **Step 3: Implement** the types above.
- [ ] **Step 4: Run tests;** expected PASS.
- [ ] **Step 5: Commit** `feat(gwinfantry): config and NPC registry`.

### Task 4: Hiring, limits and credits

**Files:**
- Create: `src/Core/HireRules.cs`, `tests/.../HireRulesTests.cs`, `src/Game/EconomyService.cs`, `src/Game/BotDriver.cs` (spawn/despawn part), `src/Game/InfantryCommands.cs` (`hire`, `list`, `dismiss`, `help`)
- Modify: `src/Game/InfantryPlugin.cs` (load config/registry, save on world save and every 5 min)

**Interfaces:**
- Consumes: `InfantryConfig`, `NpcRegistry`, `NpcRecord`.
- Produces:
  - `class HireRequest { bool HasFaction; long Balance; int OwnedCount; int ServerCount; }`; `static HireDecision HireRules.Check(HireRequest r, InfantryConfig c)`; `class HireDecision { bool Ok; string Reason; }`
  - `EconomyService: bool TryGetBalance(IMyPlayer p, out long bal); bool TryCharge(IMyPlayer p, long amount); void Refund(IMyPlayer p, long amount)`
  - `BotDriver: long Spawn(NpcRecord rec, Vector3D pos, string factionTag)` (returns character entity id or 0; gives starter welder + hand drill); `void Despawn(NpcRecord rec)`
- Commands: `!npc hire [name]`, `!npc list`, `!npc dismiss <name>` (no refund), `!npc help`.

- [ ] **Step 1: Write failing tests:** `Hire_NoFaction_Refused` (Reason contains "faction"); `Hire_AtPlayerCap_Refused` (OwnedCount 2); `Hire_AtServerCap_Refused` (ServerCount 20); `Hire_NotEnoughCredits_Refused`; `Hire_AllGood_Ok`.
- [ ] **Step 2: Run;** FAIL. **Step 3: Implement `HireRules.Check`.** **Step 4: Run;** PASS.
- [ ] **Step 5: Find the credit balance `!eco` uses.** Check the server's plugin list/config: if `!eco` uses the vanilla player balance, `EconomyService` uses `IMyPlayer.TryGetBalanceInfo` / `RequestChangeBalance`; if it keeps its own, stop and report to the owner. Record the answer in README.
- [ ] **Step 6: Implement hire flow:** check → charge → spawn 3 m in front of the owner → on spawn failure (0) refund and reply "Couldn't place your soldier here, credits refunded." → add record (State Active, Order Follow owner) → save.
- [ ] **Step 7: Build; in-game check:** hire with no faction (refused), hire twice (ok), third (refused), `!npc list` shows both, `!npc dismiss` removes one; spawn in a spot that fails (e.g. inside a wall) refunds.
- [ ] **Step 8: Commit** `feat(gwinfantry): hire, list, dismiss`.

### Task 5: Orders (follow, hold, goto, attack, recall)

**Files:**
- Create: `src/Core/OrderParser.cs`, `tests/.../OrderParserTests.cs`
- Modify: `src/Game/BotDriver.cs` (`Apply`), `src/Game/InfantryCommands.cs`, `src/Game/InfantryPlugin.cs` (tick calls `BotDriver.Apply` for every Active record whose owner is online)

**Interfaces:**
- Consumes: SPIKE-NOTES.md method; `NpcRegistry`.
- Produces: `static ParseResult OrderParser.Parse(IList<string> args, Pos ownerPos)`; `class ParseResult { Order Order; string NpcName /* null = all of the owner's */; string Error; }`; `BotDriver.Apply(NpcRecord rec, IMyCharacter owner)`.
- Commands: `!npc follow|hold|recall [name]`, `!npc goto <GPS string> [name]`, `!npc attack [name]` (engage what the owner is aiming at within 300 m, else "nothing to attack").

- [ ] **Step 1: Write failing tests:** `Parse_Follow_AllNpcs` (Kind Follow, NpcName null); `Parse_Hold_Named` ("hold","Bob" → Hold at ownerPos, NpcName "Bob"); `Parse_Goto_ParsesXboxGpsString` ("GPS:Base:100.5:-20:3000:" → Point (100.5,-20,3000)); `Parse_Goto_BadGps_Error`; `Parse_Recall_IsFollow`; `Parse_Unknown_ErrorListsCommands`.
- [ ] **Step 2: Run;** FAIL. **Step 3: Implement.** **Step 4: Run;** PASS.
- [ ] **Step 5: Implement `BotDriver.Apply`** with the spike's method: Follow → keep within 3–6 m of owner; Hold/Goto → point; Recall → Follow with run speed; Attack → set target, then return to previous order when target dead/lost. Combat AI keeps priority when a valid target (Task 6) is near.
- [ ] **Step 6: In-game check** each order from an Xbox account if possible (chat only).
- [ ] **Step 7: Commit** `feat(gwinfantry): movement and attack orders`.

### Task 6: Who NPCs shoot

**Files:**
- Create: `src/Core/TargetRules.cs`, `tests/.../TargetRulesTests.cs`
- Modify: `src/Game/BotDriver.cs` (faction sync each tick), `src/Game/InfantryPlugin.cs` (damage hook records provocations)

**Interfaces:**
- Produces: `enum Relation { Owner, Faction, Ally, Neutral, Hostile }`; `class ProvocationLog { void Record(long ownerIdentityId, long attackerIdentityId, DateTime nowUtc); bool IsProvoked(long ownerIdentityId, long attackerIdentityId, DateTime nowUtc, InfantryConfig c); }`; `static bool TargetRules.MayShoot(Relation rel, bool provoked)`.

- [ ] **Step 1: Write failing tests:** `Hostile_Yes`; `Neutral_NotProvoked_No`; `Neutral_Provoked_Yes`; `Owner_Faction_Ally_NeverEvenIfProvoked`; `Provocation_ExpiresAfterConfiguredSeconds` (300 s → true at 299, false at 301); `Provocation_IsPerAttacker` (attacker B not provoked by A's shot).
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5: Game side:** on damage to the owner's character from a neutral identity, `Record`; NPC faction follows owner's current faction each tick; owner with no faction → NPCs Hold and every order replies "Join a faction to command your soldiers." (Review Focus 2). Hook the chosen targeting point from the spike so `MayShoot` filters targets.
- [ ] **Step 6: In-game check:** neutral player nearby not shot; after the neutral shoots the owner, NPCs engage only that player; leaving the faction stops NPCs.
- [ ] **Step 7: Commit** `feat(gwinfantry): target rules`.

### Task 7: Gear from cargo

**Files:**
- Create: `src/Core/GearRules.cs`, `tests/.../GearRulesTests.cs`, `src/Game/GearService.cs`
- Modify: `src/Game/BotDriver.cs` (arm when unarmed and idle near owner cargo), `InfantryCommands.cs` (`!npc arm [name]`)

**Interfaces:**
- Produces: `class ItemStack { string ItemId; int Amount; }`; `class Loadout { string GunId; string AmmoId; int Magazines; }`; `static Loadout GearRules.PickLoadout(IReadOnlyList<ItemStack> cargo, IReadOnlyList<string> rifleIds, Func<string,string> ammoForGun, InfantryConfig c)` (null if no rifle); `static List<ItemStack> GearRules.ForBackpack(IReadOnlyList<ItemStack> inventory, IReadOnlyList<string> starterToolIds)` (removes exactly one of each starter tool).
- `GearService.TryArm(NpcRecord rec, IMyCharacter npc, IMyCharacter owner) -> string reply` moves 1 rifle + up to 30 mags from owner/faction cargo within `CargoRange` of the NPC.

- [ ] **Step 1: Write failing tests:** `Pick_TakesOneRifleAndUpTo30Mags` (cargo: 2 rifles, 50 mags → 1 rifle, 30); `Pick_FewerMags_TakesAll` (12 → 12); `Pick_ModdedRifleInList_Picked`; `Pick_NoRifle_Null`; `ForBackpack_RemovesOneWelderOneDrill_KeepsPickedUpExtras` (inv: 2 welders, 1 drill, rifle → backpack: 1 welder, rifle).
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5: Implement GearService** (rifle list = vanilla rifles + `Config.RifleItemIds`; ammo from the gun's weapon definition). NPC with no gun says "No rifle in cargo, I'm unarmed." once per arm attempt.
- [ ] **Step 6: In-game check** with a vanilla rifle and one modded rifle; list tested guns in README.
- [ ] **Step 7: Commit** `feat(gwinfantry): arm from cargo`.

### Task 8: Death, respawn and backpacks

**Files:**
- Create: `src/Core/RespawnRules.cs`, `tests/.../RespawnRulesTests.cs`, `src/Game/LifecycleService.cs`
- Modify: `InfantryPlugin.cs` (character death hook), `InfantryCommands.cs` (`!npc respawn [name]`)

**Interfaces:**
- Produces: `enum RespawnAction { Wait, RespawnNow, NeedCommand }`; `static RespawnAction RespawnRules.OnTick(NpcRecord rec, bool ownerOnline, double? nearestMedRoomDistance, double elapsedSeconds, InfantryConfig c)` (decrements `rec.RespawnSecondsLeft` only while owner online); `static string RespawnRules.CheckCommand(NpcRecord rec, double? nearestMedRoomDistance, InfantryConfig c)` (null = ok, else reason); `LifecycleService.OnDeath(NpcRecord rec, IMyCharacter body)`, `LifecycleService.Respawn(NpcRecord rec, IMyMedicalRoom room)`.

- [ ] **Step 1: Write failing tests:** `Timer_RunsOnlyWhileOwnerOnline` (owner offline 60 s → still 30 left; Review Focus 5); `At30s_MedRoomIn300m_RespawnNow`; `At30s_NoMedRoom_NeedCommand` (state → AwaitingRespawnCommand); `At30s_MedRoomAt301m_NeedCommand`; `Command_NotDead_Refused`; `Command_NoMedRoomInRange_ReasonMentions300m`; `Command_InRange_Ok`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5: Implement LifecycleService:** on death, record `DiedAtUtc`, backpack entity id/pos, and remove starter tools from the backpack (`GearRules.ForBackpack`); owner told "<name> is down, back in 30 s." Respawn at the nearest working owner/faction medical room within 300 m of the owner with starter kit only; if the chosen room is gone at respawn time, re-pick or fall to NeedCommand (Review Focus 4). After respawn, if backpack entity still exists, is within `BackpackFetchRange` and no valid target within 50 m of it, go loot it, then resume Follow; else `GearService.TryArm`.
- [ ] **Step 6: In-game check:** kill an NPC near a med room (back in 30 s, backpack has rifle/ammo but no welder/drill, NPC fetches it); kill one far from any med room (owner told to use `!npc respawn`; works once within 300 m); another player can loot the backpack.
- [ ] **Step 7: Commit** `feat(gwinfantry): death, respawn, backpacks`.

### Task 9: Seats

**Files:** Create `src/Game/SeatService.cs`; modify `InfantryCommands.cs` (`!npc board [name]`, `!npc exit [name]`), `BotDriver.cs`.

**Interfaces:** `string SeatService.Board(IReadOnlyList<NpcRecord> npcs, IMyCharacter owner)` (grid = the one the owner is seated in, else standing on, else aiming at within 50 m; must be owner/faction-owned; fills free cockpits, passenger seats and turret controller seats, skipping the owner's); `void SeatService.Exit(NpcRecord rec)`; tick check `SeatService.Validate(NpcRecord rec)`.

- [ ] **Step 1: Implement** using the spike's seating method; NPCs walk to the seat when within 30 m, else are placed directly.
- [ ] **Step 2: Validate each tick:** seat block gone/unowned/grid closed → NPC exits and returns to Follow (Review Focus 4).
- [ ] **Step 3: In-game check:** board a rover from inside it; grind the NPC's seat while seated (NPC ends up standing, not lost); `!npc exit`.
- [ ] **Step 4: Commit** `feat(gwinfantry): board and exit seats`.

### Task 10: Welding

**Files:** Create `src/Game/WeldService.cs`; modify `InfantryCommands.cs` (`!npc weld [name]`), `BotDriver.cs`.

**Interfaces:** `WeldService.Step(NpcRecord rec, IMyCharacter npc, double seconds)` called by `BotDriver.Apply` while Order is Weld.

- [ ] **Step 1: Implement:** find owner/faction blocks with build ratio < 1 or damage within `WeldRange` of the point where the order was given; walk to the nearest; hold welder; add integrity at the hand-welder rate using components from NPC inventory, then owner/faction cargo within `CargoRange`; nothing to weld → reply "Done welding." and switch to Hold. Never touches blocks of other owners.
- [ ] **Step 2: In-game check:** grind a few blocks partly and order weld (repaired, components taken); stand near a neutral's damaged grid (untouched); no components → "Out of <component>."
- [ ] **Step 3: Commit** `feat(gwinfantry): weld order`.

### Task 11: Foxhole

**Files:** Create `src/Core/FoxholeRules.cs`, `tests/.../FoxholeRulesTests.cs`, `src/Game/FoxholeService.cs`; modify `InfantryCommands.cs` (`!npc dig [name]`).

**Interfaces:** `class FoxholeSite { bool OnVoxel; bool InForeignSafeZone; double NearestForeignGridDistance; bool GridBelow; }`; `static string FoxholeRules.Check(FoxholeSite s, InfantryConfig c)` (null = allowed, else reason); `FoxholeService.Dig(NpcRecord rec, IMyCharacter npc)`.

- [ ] **Step 1: Write failing tests:** `Allowed_OpenGround`; `Refused_NotOnVoxel`; `Refused_ForeignSafeZone`; `Refused_ForeignGridWithin30m` (29.9 refused, 30.1 allowed); `Refused_GridBelow`.
- [ ] **Step 2–4:** FAIL → implement → PASS.
- [ ] **Step 5: Implement FoxholeService:** NPC equips drill and plays the drill action ~5 s, then the plugin cuts a capsule `FoxholeRadius` × `FoxholeDepth` at its feet via `MyAPIGateway.Session.VoxelMaps` shape cut-out (server-side cut syncs to clients); no ore is produced; NPC crouches in the hole and Holds.
- [ ] **Step 6: In-game check:** on open ground (hole appears for Xbox client too), next to a neutral base (refused with reason).
- [ ] **Step 7: Commit** `feat(gwinfantry): dig foxhole`.

### Task 12: Owner offline, deploy, restart safety

**Files:** Modify `LifecycleService.cs` (`OnOwnerLeft`, `Deploy`, `ReconcileAfterLoad`), `InfantryPlugin.cs` (player join/leave hooks, load), `InfantryCommands.cs` (`!npc deploy`); tests extend `NpcRegistryTests`.

**Interfaces:** `LifecycleService.OnOwnerLeft(ulong steamId)`; `string LifecycleService.Deploy(IMyPlayer owner)`; `void LifecycleService.ReconcileAfterLoad(NpcRegistry reg)`.

- [ ] **Step 1: Write failing test** `Reconcile_RecordsWhoseCharacterIsMissing_BecomeStored` using a fake `Func<long,bool> characterExists` overload `NpcRegistry.Reconcile(Func<long,bool>)` (Active with missing character → Stored; InCryo with missing cryo block → Stored; Dead keeps its seconds left). Run FAIL → implement → PASS.
- [ ] **Step 2: Implement OnOwnerLeft:** each Active NPC walks/teleports into a free owner/faction cryo chamber within `CryoSearchRange` → InCryo; else despawn → Stored (gear saved in record). Dead NPCs keep their paused timer.
- [ ] **Step 3: Implement Deploy:** InCryo → leave pod, Follow; Stored → respawn at a medical room within 300 m of owner (same rule/reply as `!npc respawn`), with saved gear. On join, owner is told "You have N soldiers waiting. Type !npc deploy."
- [ ] **Step 4: In-game check:** log off with one NPC near a cryo pod and one not; restart server; log on; `!npc deploy` far from a med room (refused with reason), then near one (both back, gear intact, nothing duplicated).
- [ ] **Step 5: Commit** `feat(gwinfantry): offline cryo/despawn and deploy`.

### Task 13: Admin tools, docs, performance check

**Files:** Modify `InfantryCommands.cs`; delete `DevCommands.cs`; write `README.md`; project doc `claude/SERVER-COMMANDS.md` gets a GwInfantry section.

- [ ] **Step 1: Admin commands:** `!npc admin list`, `!npc admin remove <owner> <name>`, `!npc admin removeall confirm`, `!npc admin reload`, `!npc admin limits <perPlayer> <perServer>`.
- [ ] **Step 2: Performance check on the live server:** 20 NPCs active (several owners or admin-spawned), note sim speed from `!lagwhy`/Torch before and after for 10 min; record in README. Owner decides whether to raise caps.
- [ ] **Step 3: README:** install steps (same as other plugins), every command, config keys, tested modded rifles, GUID.
- [ ] **Step 4: Commit** `docs(gwinfantry): admin commands, README`.
