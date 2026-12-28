# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Writes the bundle projects (csproj, manifest, Bundle.cs). Edit the tables here, then run:
   python3 tools/make_bundles.py   (from gwbundles/)"""
import os
# folder: (Name, server folder in Plugins/, marker in Instance/, entry class, about)
M = {
 'altitude-gun-lock': ('AltitudeGunLock','AltitudeGunLock','AltitudeGunLock.cfg','AltitudeGunLock.AltitudeGunLockPlugin','Guns switch off above the altitude limit.'),
 'gregsfixbutton': ('GregsFixButton','GregFix',None,'GregsFixButton.FixPlugin','Players fix their stuck grids.'),
 'gwofflineprotection': ('GwOfflineProtection','GwOfflineProtection','GwOfflineProtection.json','GwOfflineProtection.OfflineProtectionPlugin','Offline raid protection (2.0.4).'),
 'gwperfmonitor': ('GwPerfMonitor','GwPerfMonitor','GwPerfMonitor','GwPerfMonitor.PerfPlugin','Logs server performance and freezes.'),
 'gwnospacepod': ('GwNoSpacePod','GwNoSpacePod','GwNoSpacePod','GwNoSpacePod.NoSpacePodPlugin','Blocks space pod respawns.'),
 'fixbadnames': ('FixBadNames','HOTFIX',None,'FixBadNames.FixBadNamesPlugin','Hotfix for bad names.'),
 'gwsetowner': ('GwSetOwner','Owner',None,'GwSetOwner.GwSetOwnerPlugin','!setowner for admins.'),
 'wastelandtools': ('WastelandTools','WastelandTools','WastelandTools.announce.txt','WastelandTools.WastelandToolsPlugin','!lagwhy, !food, starter rover/crate, help.'),
 'gweosbypass': ('GwEosBypass','Keen-Crossplay-Bypass',None,'GwEosBypass.EosBypassPlugin','EOS/crossplay player-limit bypass (1.0.4).'),
 'gwanticheat': ('GwAntiCheat','GwAntiCheat','GwAntiCheat.json','GwAntiCheat.AntiCheatPlugin','Catches flying/speed cheats (not installed yet).'),
 'gwadminblocks': ('GwAdminBlocks','GwAdminBlocks','GwAdminBlocks','GwAdminBlocks.AdminBlocksPlugin','Only staff can build admin-only blocks (Season 4).'),
 'gwcleanup': ('GwCleanup','GW Cleanup',None,'GwCleanup.CleanupPlugin','Debris cleanup and PvP lockdown (removed from server).'),
 'gwdecolimit': ('GwDecoLimit','GwDecoLimit','GwDecoLimit','GwDecoLimit.DecoLimitPlugin','Limits decorative blocks per grid (not installed).'),
 'gwconcreteconvert': ('GwConcreteConvert','GwConcreteConvert','GwConcreteConvert.json','GwConcreteConvert.Game.ConvertPlugin','Swaps old concrete blocks (not installed).'),
 'gwtrade': ('GwTrade','GwTrade','GwTrade.json','GwTrade.GwTradePlugin','Trade bills and payments.'),
 'gwconquest': ('GwConquest','GWConquest point','GwConquest.xml','GwConquest.GwConquestPlugin','Conquest zones and weekly points.'),
 'killfeed': ('KillFeed','KillFeed','KillFeed.cfg','KillFeed.KillFeedPlugin','Kill feed and leaderboard.'),
 'joinleavenotifier': ('JoinLeaveNotifier','JoinLeaveNotifier',None,'JoinLeaveNotifier.JoinLeavePlugin','Join/leave messages.'),
 'gwraidtargets': ('GwRaidTargets','GW Raidtarget','GwRaidTargets.cfg','GwRaidTargets.GwRaidTargetsPlugin','Who pirates may raid.'),
 'gwremote': ('GwRemote','GW Remote',None,'GwRemote.GwRemotePlugin','!rc remote controls from anywhere.'),
 'gwmusic': ('GwMusic','GwMusic','GwMusic.json','GwMusic.MusicPlugin','Who hears which song, with the GW Music mod (not installed).'),
 'gwstore': ('GwStore','GwStore','GwStore.json','GwStore.GwStorePlugin','Admin stores that refill (Season 4).'),
 'gwfactionicons': ('GwFactionIcons','GwFactionIcons','GwFactionIcons.json','GwFactionIcons.IconsPlugin','Paid custom faction icons (not installed).'),
 'gwlivemap': ('GwLiveMap','GwLiveMap','GwLiveMap','GwLiveMap.LiveMapPlugin','Live map feed (not installed).'),
 'gwwarheads': ('GwWarheads','GW Warheads','GwWarheads.xml','GwWarheads.GwWarheadsPlugin','Special warheads.'),
 'gwmissilespeed': ('GwMissileSpeed','GWmissilespeed','GwMissileSpeed.xml','GwMissileSpeed.GwMissileSpeedPlugin','Missile speed.'),
 'interceptorcoordinator': ('InterceptorCoordinator','GW Interceptor','InterceptorCoordinator.cfg','InterceptorCoordinator.InterceptorCoordinatorTorch','Missile coordination.'),
 'gwgore': ('GwGore','GW Gore','GwGore.xml','GwGore.GwGorePlugin','Gore effects.'),
 'gwcollision': ('GwCollision','Collison update','GwCollision.xml','GwCollision.GwCollisionPlugin','Collision rules.'),
 'gwinfantry': ('GwInfantry','GWInfantry','GwInfantry.json','GwInfantry.Game.InfantryPlugin','NPC infantry (1.11.9).'),
 'gwhacking': ('GwHacking','GwHacking','GwHacking.json','GwHacking.HackingPlugin','Hacking computer (not installed).'),
 'gwarmor': ('GwArmor','GwArmor','GwArmor.json','GwArmor.Game.ArmorPlugin','Armor conversion (not installed).'),
 'gwtracks': ('GwTracks','GW Tracks','GwTracks.json','GwTracks.Game.TracksPlugin','Tank tracks.'),
 'gwaiwheels': ('GwAiWheels','GwAiwheels','GwAiWheels.xml','GwAiWheels.GwAiWheelsPlugin','AI wheel driving.'),
 'gwcrashstop': ('GwCrashStop','GwCrashStop','GwCrashStop.json','GwCrashStop.CrashStopPlugin','Stops your grid on a crash (not installed).'),
 'gwmultigridprojector': ('GwMultigridProjector','MultigridProjectorTorch','MultigridProjector.cfg','MultigridProjectorServer.MultigridProjectorPlugin','Projectors build subgrids; !mgp copy/load.'),
 'gwinstantprojector': ('GwInstantProjector','GW Instant Projector','GwInstantProjector.cfg','GwInstantProjector.PrinterPlugin','Button panel Weld or !print builds a projection from cargo (not installed).'),
 'gwwheelstow': ('GwWheelStow','GwWheelStow','GwWheelStow','GwWheelStow.WheelStowPlugin','Stows parked vehicles (not installed).'),
 'gwsolarnight': ('GwSolarNight','GW ore','GwSolarNight.xml','GwSolarNight.GwSolarNightPlugin','Solar at night.'),
 'gwwater': ('GwWater','GwWater','GwWater.json','GwWater.WaterPlugin','Season 4 ocean and submarines.'),
 'gwcaves': ('GwCaves','GwCaves','GwCaves.json','GwCaves.CavesPlugin','Season 4 base-building caves.'),
 'gwvoxelrefill': ('GwVoxelRefill','GwVoxelRefill','GwVoxelRefill.json','GwVoxelRefill.RefillPlugin','Season 4 mining-hole refill.'),
 'gwspiders': ('GwSpiders','GwSpiders','GwSpiders.json','GwSpiders.Game.SpidersPlugin','Season 4 spider nests.'),
}
B = {
 'GwAdmin': ('Staff tools, security and server health','gwadmin','4f0a7c21-9b3e-4d6a-8e15-2c7b9d0e6a31',
   ['altitude-gun-lock','gregsfixbutton','gwofflineprotection','gwperfmonitor','gwnospacepod','fixbadnames','gwsetowner','wastelandtools','gweosbypass','gwanticheat','gwadminblocks','gwcleanup','gwdecolimit','gwconcreteconvert']),
 'GwCommunity': ('Players, economy and events','gwcommunity','7b2e9d14-5a6c-4f83-b0d7-1e4c8a2f9b52',
   ['gwtrade','gwconquest','killfeed','joinleavenotifier','gwraidtargets','gwremote','gwstore','gwfactionicons','gwlivemap','gwmusic']),
 'GwCombat': ('Weapons, missiles, NPC infantry and damage','gwcombat','a5c7e3f9-6b21-4d84-9e0a-3f8b1c6d2e57',
   ['gwwarheads','gwmissilespeed','interceptorcoordinator','gwgore','gwcollision','gwinfantry','gwhacking','gwarmor']),
 'GwVehicles': ('Tracks, AI wheels, multigrid projector and vehicle helpers','gwvehicles','e9a4b2c7-1d58-4f3e-8b6a-0c2d7f9e4a16',
   ['gwtracks','gwaiwheels','gwmultigridprojector','gwinstantprojector','gwcrashstop','gwwheelstow']),
 'GwWorld': ('Planet and world: solar night, plus the Season 4 water, caves, ore refill and spiders','gwworld','c3d81f6a-2e47-4b95-9a0c-6f1e3b7d2c84',
   ['gwsolarnight','gwwater','gwcaves','gwvoxelrefill','gwspiders']),
}
assert sorted(sum([b[3] for b in B.values()],[])) == sorted(M), set(M) ^ set(sum([b[3] for b in B.values()],[]))
# Modules whose source isn't in this checkout (kept in the private copy) are left out of this build.
missing = [m for m in M if not os.path.isdir(os.path.join('modules', m))]
if missing: print('left out (source not in this checkout):', ', '.join(missing))
B = {b: (v[0], v[1], v[2], [m for m in v[3] if m not in missing]) for b, v in B.items()}
# Extra build settings for bundles whose modules need them (GW Multigrid Projector uses Harmony and newer C#).
EXTRA = {
 'GwAdmin': ('', '''    <PackageReference Include="Lib.Harmony" Version="2.4.2" />'''),
 'GwVehicles': ('''    <LangVersion>13</LangVersion>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <DefineConstants>$(DefineConstants);TORCH;TRACE</DefineConstants>''',
  '''    <PackageReference Include="Lib.Harmony" Version="2.4.2" />'''),
}
tpl = open(os.path.join(os.path.dirname(__file__), 'bundle.csproj.tpl')).read()
for b,(about,cat,guid,mods) in B.items():
    os.makedirs(b, exist_ok=True)
    inc = '\n'.join(['    <Compile Include="..\\modules\\%s\\src\\**\\*.cs" />'%m for m in mods])
    res = ''
    for m in mods:
        rd = os.path.join('modules', m, 'res')
        if os.path.isdir(rd):
            for f in sorted(os.listdir(rd)):
                res += '    <EmbeddedResource Include="..\\modules\\%s\\res\\%s" LogicalName="%s" />\n' % (m, f, f)
    open(f'{b}/{b}.csproj','w').write(tpl.replace('@NAME@', b).replace('@MODULES@', inc).replace('@RESOURCES@', res.rstrip('\n')).replace('@PROPS@', EXTRA.get(b,('',''))[0]).replace('@PACKAGES@', EXTRA.get(b,('',''))[1]))
    open(f'{b}/manifest.xml','w').write(f'''<?xml version="1.0" encoding="utf-8"?>
<PluginManifest xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
  <Name>{b}</Name>
  <Guid>{guid}</Guid>
  <Repository>greg071707/goldens-wasteland-component-trade</Repository>
  <Version>v1.0.0</Version>
</PluginManifest>
''')
    defs=[]
    for m in mods:
        n,of,mk,cls,ab = M[m]; ab = ab.replace('"', "'")
        ns = cls.split('.')[0]
        mk_s = '"%s"' % mk if mk else 'null'
        defs.append(f'            yield return new ModuleInfo {{ Name = "{n}", OldFolder = "{of}", Marker = {mk_s}, Namespace = "{ns}", About = "{ab}", Create = () => new global::{cls}() }};')
    open(f'{b}/Bundle.cs','w').write(f'''using System.Collections.Generic;
using GwBundles.Core;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwBundles
{{
    // {b}: {about}.
    // One Torch plugin that runs these old plugins as modules sharing one world scan and one tick loop.
    public class {b}Plugin : BundleHost
    {{
        public static {b}Plugin Instance;
        public override string BundleName {{ get {{ return "{b}"; }} }}

        public {b}Plugin() {{ Instance = this; }}

        protected override IEnumerable<ModuleInfo> DefineModules()
        {{
{chr(10).join(defs)}
        }}
    }}

    [Category("{cat}")]
    public class {b}Commands : CommandModule
    {{
        [Command("status", "Shows which {b} modules run and how much tick time each one uses.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status() {{ Context.Respond({b}Plugin.Instance.StatusText()); }}

        [Command("on", "Switches a module on (after a restart). Example: !{cat} on {M[mods[0]][0]}")]
        [Permission(MyPromoteLevel.Admin)]
        public void On(string module) {{ Context.Respond({b}Plugin.Instance.SetModule(module, true)); }}

        [Command("off", "Switches a module off (after a restart). Example: !{cat} off {M[mods[0]][0]}")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off(string module) {{ Context.Respond({b}Plugin.Instance.SetModule(module, false)); }}

        [Command("resetstats", "Clears the timing numbers shown by status.")]
        [Permission(MyPromoteLevel.Admin)]
        public void ResetStats() {{ {b}Plugin.Instance.ResetPeaks(); Context.Respond("Timing numbers cleared."); }}
    }}
}}
''')
print('wrote', ', '.join(B))
