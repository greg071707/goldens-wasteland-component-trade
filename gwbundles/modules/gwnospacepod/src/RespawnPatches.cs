// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Planet;
using Sandbox.Game.World;
using SpaceEngineers.Game.GUI;
using SpaceEngineers.Game.World;
using Torch.Managers.PatchManager;
using VRage.Network;
using VRageMath;

namespace GwNoSpacePod
{
    public static class RespawnPatches
    {
        static NLog.Logger Log { get { return NoSpacePodPlugin.Log; } }
        static SpacePodConfig C { get { return NoSpacePodPlugin.Instance.Config; } }

        public static int Redirected, Refused;
        static bool s_hideReady;
        static Type s_planetInfoType;
        static MethodInfo s_responseMethod, s_raiseGeneric;
        static FieldInfo s_fPlanetId, s_fPlanetName, s_fAabb, s_fGravity, s_fOxygen, s_fDifficulty, s_fDropPod, s_fCooldownShip;

        public static void Install(PatchManager pm)
        {
            if (pm == null) { Log.Error("GwNoSpacePod: no patch manager, plugin inactive."); return; }
            var any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

            // 1) Server check: a space pod request is turned into a planet drop pod (or refused).
            try
            {
                var handle = typeof(MySpaceRespawnComponent).GetMethod("HandleRespawnRequest", any);
                var ctx = pm.AcquireContext();
                ctx.GetPattern(handle).Prefixes.Add(typeof(RespawnPatches).GetMethod(nameof(HandleRespawnRequestPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                Log.Info("GwNoSpacePod: space pod requests are checked on the server.");
            }
            catch (Exception e) { Log.Error(e, "GwNoSpacePod: could not hook respawn requests; space pods still work."); }

            // 2) Respawn screen: the list the server sends gets one extra invisible "planet" that covers all of space,
            //    so players' games list no space pods. Every step is checked; if anything is missing the screen stays as is.
            try
            {
                var medicals = typeof(MyGuiScreenMedicals);
                s_planetInfoType = medicals.GetNestedType("MyPlanetInfo", BindingFlags.NonPublic | BindingFlags.Public);
                s_responseMethod = medicals.GetMethod("RequestRespawnPointsResponse", any);
                var request = medicals.GetMethod("RefreshRespawnPointsRequest", any);
                s_raiseGeneric = typeof(MyMultiplayer).GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "RaiseStaticEvent" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 2 && m.GetParameters().Length == 5);
                if (s_planetInfoType != null)
                {
                    var fa = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                    s_fPlanetId = s_planetInfoType.GetField("PlanetId", fa);
                    s_fPlanetName = s_planetInfoType.GetField("PlanetName", fa);
                    s_fAabb = s_planetInfoType.GetField("WorldAABB", fa);
                    s_fGravity = s_planetInfoType.GetField("Gravity", fa);
                    s_fOxygen = s_planetInfoType.GetField("OxygenLevel", fa);
                    s_fDifficulty = s_planetInfoType.GetField("Difficulty", fa);
                    s_fDropPod = s_planetInfoType.GetField("DropPodForDetail", fa);
                    s_fCooldownShip = s_planetInfoType.GetField("RespawnShipForCooldownCheck", fa);
                }
                var missing = new List<string>();
                if (s_planetInfoType == null) missing.Add("MyPlanetInfo");
                if (s_responseMethod == null) missing.Add("RequestRespawnPointsResponse");
                if (request == null) missing.Add("RefreshRespawnPointsRequest");
                if (s_raiseGeneric == null) missing.Add("MyMultiplayer.RaiseStaticEvent<T1,T2>");
                if (s_fPlanetId == null || s_fPlanetName == null || s_fAabb == null || s_fGravity == null || s_fOxygen == null || s_fDifficulty == null || s_fDropPod == null || s_fCooldownShip == null) missing.Add("MyPlanetInfo fields");
                if (missing.Count > 0)
                {
                    Log.Warn("GwNoSpacePod: game changed (" + string.Join(", ", missing) + " not found). Space pods stay on the respawn screen, but the server still blocks them.");
                    return;
                }
                var ctx = pm.AcquireContext();
                ctx.GetPattern(request).Prefixes.Add(typeof(RespawnPatches).GetMethod(nameof(RefreshRespawnPointsPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                s_hideReady = true;
                Log.Info("GwNoSpacePod: space pods are hidden from the respawn screen.");
            }
            catch (Exception e) { Log.Error(e, "GwNoSpacePod: could not hook the respawn screen list; space pods stay listed (server still blocks them)."); }
        }

        // ---------- 1) server check ----------

        // A request for a space pod: a respawn ship asked for with no planet picked, which the game would put in space.
        static bool IsSpaceRequest(long respawnEntityId, string respawnShipId, out MyRespawnShipDefinition def)
        {
            def = null;
            if (string.IsNullOrEmpty(respawnShipId)) return false;                 // medical room, suit, or planet row
            if (MyEntities.GetEntityById(respawnEntityId) is MyPlanet) return false; // planet drop pod
            def = MyDefinitionManager.Static.GetRespawnShipDefinition(respawnShipId);
            if (def == null) return false;                                          // the game ignores unknown ids anyway
            return IsSpaceShip(def);
        }

        static bool IsSpaceShip(MyRespawnShipDefinition def)
        {
            var id = def.Id.SubtypeName;
            if (C.AllowedShips != null && C.AllowedShips.Any(a => string.Equals(a, id, StringComparison.OrdinalIgnoreCase))) return false;
            if (def.PlanetTypes != null) return false;   // the game always lands these on their planet
            if (def.SpawnPosition.HasValue)
            {
                // A fixed spawn spot counts as space unless it is inside a planet's area.
                var p = def.SpawnPosition.Value;
                foreach (var planet in MyPlanets.GetPlanets())
                    if (planet != null && planet.PositionComp.WorldAABB.Contains(p) == ContainmentType.Contains) return false;
                return true;
            }
            return def.UseForSpace;
        }

        static bool HandleRespawnRequestPrefix(ref long respawnEntityId, ref string respawnShipId, MyPlayer.PlayerId playerId, bool realPlayer, ref bool __result)
        {
            try
            {
                if (NoSpacePodPlugin.Instance == null || !C.Enabled || !realPlayer) return true;
                MyRespawnShipDefinition def;
                if (!IsSpaceRequest(respawnEntityId, respawnShipId, out def)) return true;

                var who = playerId.SteamId + ":" + playerId.SerialId;
                if (C.RedirectToPlanetPod)
                {
                    string shipId; int cooldown;
                    var planet = PickPlanet(playerId, out shipId, out cooldown);
                    if (planet != null && cooldown <= 0)
                    {
                        Log.Info("GwNoSpacePod: " + who + " asked for space pod '" + def.Id.SubtypeName + "', sent to planet pod '" + shipId + "' on " + planet.Name + ".");
                        respawnEntityId = planet.EntityId;
                        respawnShipId = shipId;
                        Redirected++;
                        Tell(playerId, (C.RedirectMessage ?? "").Replace("{planet}", planet.Name ?? "a planet"));
                        return true;
                    }
                    if (planet != null)
                    {
                        Refused++;
                        Log.Info("GwNoSpacePod: " + who + " asked for space pod '" + def.Id.SubtypeName + "'; refused, planet pod on cooldown " + cooldown + " s.");
                        Tell(playerId, "Space pods are off. The planet drop pod is ready in " + cooldown + " s, or pick a medical room.");
                        __result = false;
                        return false;
                    }
                    Log.Warn("GwNoSpacePod: no planet has drop pods to send " + who + " to.");
                }
                Refused++;
                Log.Info("GwNoSpacePod: " + who + " asked for space pod '" + def.Id.SubtypeName + "'; refused.");
                Tell(playerId, C.RefusedMessage);
                __result = false;
                return false;
            }
            catch (Exception e)
            {
                Log.Error(e, "GwNoSpacePod: respawn check failed; letting the game handle this respawn.");
                return true;
            }
        }

        static MyPlanet PickPlanet(MyPlayer.PlayerId playerId, out string shipId, out int cooldown)
        {
            shipId = null; cooldown = 0;
            var options = new List<KeyValuePair<MyPlanet, List<MyRespawnShipDefinition>>>();
            foreach (var planet in MyPlanets.GetPlanets())
            {
                if (planet == null || planet.Closed) continue;
                var ships = PlanetShips(planet);
                if (ships.Count > 0) options.Add(new KeyValuePair<MyPlanet, List<MyRespawnShipDefinition>>(planet, ships));
            }
            if (options.Count == 0) return null;
            var pick = options[0];
            var want = C.RedirectPlanetName;
            var named = string.IsNullOrWhiteSpace(want) ? -1 : options.FindIndex(o => (o.Key.Name ?? "").IndexOf(want.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
            if (named >= 0) pick = options[named];
            else pick = options[new Random().Next(options.Count)];

            var rc = MySpaceRespawnComponent.Static;
            cooldown = int.MaxValue;
            foreach (var s in pick.Value)
            {
                var cd = rc != null ? rc.GetRespawnCooldownSeconds(playerId, s.Id.SubtypeName) : 0;
                if (cd < cooldown) { cooldown = cd; shipId = s.Id.SubtypeName; }
            }
            return pick.Key;
        }

        static List<MyRespawnShipDefinition> PlanetShips(MyPlanet planet)
        {
            var token = MySpaceRespawnComponent.GetRespawnShips(planet);
            try { return token.List.ToList(); }
            finally { ((IDisposable)token).Dispose(); }
        }

        static void Tell(MyPlayer.PlayerId playerId, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                var identityId = MySession.Static.Players.TryGetIdentityId(playerId.SteamId, playerId.SerialId);
                if (identityId == 0) return;   // 0 would mean "everyone"
                MyVisualScriptLogicProvider.SendChatMessage(text, "Server", identityId, "Red");
            }
            catch (Exception) { }
        }

        // ---------- 2) respawn screen ----------

        // Replaces the game's RefreshRespawnPointsRequest (server side of the respawn screen list) with the same list
        // plus one invisible planet whose area is all of space. The player's game then decides "no empty space"
        // and lists no space pods. The invisible planet itself is never shown (it is bigger than the world).
        static bool RefreshRespawnPointsPrefix()
        {
            if (!s_hideReady || NoSpacePodPlugin.Instance == null || !C.Enabled || !C.HideFromRespawnScreen) return true;
            try
            {
                var sender = MyEventContext.Current.Sender;
                var identityId = MySession.Static.Players.TryGetIdentityId(sender.Value);
                if (identityId == 0) return false;   // same as the game

                var playerId = new MyPlayer.PlayerId(sender.Value, 0);
                var infos = new List<object>();
                if (MySession.Static.Settings.EnableRespawnShips)
                {
                    foreach (var planet in MyPlanets.GetPlanets())
                    {
                        var ships = PlanetShips(planet);
                        if (ships.Count == 0) continue;
                        float oxygen = 0f;
                        if (planet.HasAtmosphere && planet.Generator.Atmosphere.Breathable) oxygen = planet.Generator.Atmosphere.OxygenDensity;
                        var best = ships[0];
                        var bestCd = int.MaxValue;
                        foreach (var s in ships)
                        {
                            var cd = MySpaceRespawnComponent.Static.GetRespawnCooldownSeconds(playerId, s.Id.SubtypeName);
                            if (cd < bestCd) { bestCd = cd; best = s; }
                        }
                        infos.Add(MakeInfo(planet.EntityId, planet.Name, planet.PositionComp.WorldAABB, planet.GetInitArguments.SurfaceGravity, oxygen,
                            planet.GetInitArguments.Generator.Difficulty.ToString(), ships.Count == 1 ? ships[0].Id.SubtypeId.String : null, best.Id.SubtypeName));
                    }
                }
                // The invisible "all of space" planet. Infinite bounds: it contains the whole world, but the world never contains it.
                var fallbackShip = infos.Count > 0 ? (string)s_fCooldownShip.GetValue(infos[0]) : (MyDefinitionManager.Static.GetFirstRespawnShip() ?? "");
                infos.Add(MakeInfo(0, "", new BoundingBoxD(new Vector3D(double.NegativeInfinity), new Vector3D(double.PositiveInfinity)), 0f, 0f, "", null, fallbackShip));

                var arr = Array.CreateInstance(s_planetInfoType, infos.Count);
                for (int i = 0; i < infos.Count; i++) arr.SetValue(infos[i], i);

                var points = MySpaceRespawnComponent.GetAvailableRespawnPoints(identityId, true, true);
                try
                {
                    var list = points.List;
                    var listType = list.GetType();
                    var actionType = typeof(Action<,>).MakeGenericType(listType, arr.GetType());
                    var target = Delegate.CreateDelegate(actionType, s_responseMethod);
                    var owner = Expression.Parameter(typeof(IMyEventOwner), "s");
                    var funcType = typeof(Func<,>).MakeGenericType(typeof(IMyEventOwner), actionType);
                    var getter = Expression.Lambda(funcType, Expression.Constant(target, actionType), owner).Compile();
                    s_raiseGeneric.MakeGenericMethod(listType, arr.GetType()).Invoke(null, new object[] { getter, list, arr, sender, null });
                }
                finally { ((IDisposable)points).Dispose(); }
                return false;
            }
            catch (Exception e)
            {
                s_hideReady = false;
                Log.Error(e, "GwNoSpacePod: respawn screen list failed; turned the hiding off until restart (server still blocks space pods).");
                return true;
            }
        }

        static object MakeInfo(long id, string name, BoundingBoxD aabb, float gravity, float oxygen, string difficulty, string dropPod, string cooldownShip)
        {
            var o = Activator.CreateInstance(s_planetInfoType, true);
            s_fPlanetId.SetValue(o, id);
            s_fPlanetName.SetValue(o, name ?? "");
            s_fAabb.SetValue(o, aabb);
            s_fGravity.SetValue(o, gravity);
            s_fOxygen.SetValue(o, oxygen);
            s_fDifficulty.SetValue(o, difficulty ?? "");
            s_fDropPod.SetValue(o, dropPod);
            s_fCooldownShip.SetValue(o, cooldownShip ?? "");
            return o;
        }

        // ---------- info ----------

        public static List<string> DescribeShips()
        {
            var lines = new List<string>();
            foreach (var def in MyDefinitionManager.Static.GetRespawnShipDefinitions().Values)
            {
                string where;
                if (def.PlanetTypes != null) where = "planet pod (" + string.Join("/", def.PlanetTypes) + ")";
                else if (def.SpawnPosition.HasValue) where = "fixed spot " + Math.Round(def.SpawnPosition.Value.X) + "," + Math.Round(def.SpawnPosition.Value.Y) + "," + Math.Round(def.SpawnPosition.Value.Z);
                else if (def.UseForPlanetsWithAtmosphere || def.UseForPlanetsWithoutAtmosphere) where = "planet pod" + (def.UseForSpace ? " + space" : "");
                else where = def.UseForSpace ? "space" : "not listed";
                lines.Add(def.Id.SubtypeName + " \"" + def.DisplayNameText + "\": " + where + (C.Enabled && IsSpaceShip(def) ? " -> space use BLOCKED" : ""));
            }
            if (lines.Count == 0) lines.Add("No respawn ships defined.");
            return lines;
        }
    }
}
