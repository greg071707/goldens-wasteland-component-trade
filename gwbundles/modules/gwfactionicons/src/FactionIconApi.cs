// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using System.Reflection;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.Definitions;
using VRage.Game;
using VRage.Game.Factions.Definitions;
using VRage.Network;
using VRage.ObjectBuilders;
using VRageMath;

namespace GwFactionIcons
{
    // Everything that touches the game: finding icons in the loaded mods, setting a faction's icon, credits, chat.
    //
    // How the game handles faction icons (checked against the decompiled game):
    // - Icons come from FactionIconsDefinition entries (vanilla + mods). Every client loads the same mods,
    //   so every client has the same list.
    // - Picking an icon sends (icon group id, index in that group) to the server, the server broadcasts it and
    //   each client looks up the texture in ITS OWN copy of the definitions (EditFactionSuccess).
    // So a picture only shows on Xbox if it is inside a mod every player loads (the GW Faction Icons mod). The
    // plugin can't send pictures; it decides who may use which picture and sets it for them.
    public static class FactionIconApi
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private static Action<MyFactionCollection.AddFactionMsg> _editSuccess;
        public static bool Ready;

        public static void Init()
        {
            try
            {
                var mi = typeof(MyFactionCollection).GetMethod("EditFactionSuccess", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                if (mi == null) { Log.Error("GwFactionIcons: EditFactionSuccess not found (game update?). Icons can't be set by the plugin."); return; }
                _editSuccess = (Action<MyFactionCollection.AddFactionMsg>)Delegate.CreateDelegate(typeof(Action<MyFactionCollection.AddFactionMsg>), mi);
                Ready = true;
            }
            catch (Exception e)
            {
                Log.Error(e, "GwFactionIcons: could not hook faction edits.");
            }
        }

        // "Textures\FactionLogo\GW\K7Q2.dds" (or a full path ending like that) -> "K7Q2". Anything else -> null.
        public static string CodeFromPath(string path, string folder)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var p = path.Replace('/', '\\').ToLowerInvariant();
            var f = (folder ?? "").Replace('/', '\\').ToLowerInvariant().Trim('\\');
            if (f.Length == 0) return null;
            if (!p.Contains("\\" + f + "\\") && !p.StartsWith(f + "\\")) return null;
            return Path.GetFileNameWithoutExtension(p).ToUpperInvariant();
        }

        // Finds the icon for a code in the loaded icon definitions.
        public static bool TryFindIcon(string code, string folder, out SerializableDefinitionId group, out int index)
        {
            group = default(SerializableDefinitionId);
            index = 0;
            foreach (var def in MyDefinitionManager.Static.GetAllDefinitions<MyFactionIconsDefinition>())
            {
                if (def == null || def.Icons == null) continue;
                for (int i = 0; i < def.Icons.Length; i++)
                {
                    if (string.Equals(CodeFromPath(def.Icons[i], folder), code, StringComparison.OrdinalIgnoreCase))
                    {
                        group = (SerializableDefinitionId)def.Id;
                        index = i;
                        return true;
                    }
                }
            }
            return false;
        }

        public static int CountModIcons(string folder)
        {
            int n = 0;
            foreach (var def in MyDefinitionManager.Static.GetAllDefinitions<MyFactionIconsDefinition>())
            {
                if (def == null || def.Icons == null) continue;
                foreach (var icon in def.Icons) if (CodeFromPath(icon, folder) != null) n++;
            }
            return n;
        }

        public static string CurrentIconPath(long factionId)
        {
            var f = MySession.Static.Factions.TryGetFactionById(factionId) as MyFaction;
            return f != null && f.FactionIcon.HasValue ? f.FactionIcon.Value.String : null;
        }

        // Sets the faction's icon on the server and on every client (or on one client when target is given).
        public static bool SetIcon(long factionId, SerializableDefinitionId? group, int index, bool forceWhite, ulong target = 0)
        {
            if (!Ready) return false;
            var f = MySession.Static.Factions.TryGetFactionById(factionId) as MyFaction;
            if (f == null) return false;
            var msg = new MyFactionCollection.AddFactionMsg
            {
                FactionId = f.FactionId,
                FactionTag = f.Tag,
                FactionName = f.Name,
                FactionDescription = f.Description ?? "",
                FactionPrivateInfo = f.PrivateInfo ?? "",
                FactionColor = f.CustomColor,
                FactionIconColor = forceWhite ? MyColorPickerConstants.HSVToHSVOffset(new Vector3(0f, 0f, 1f)) : f.IconColor,
                FactionIconGroupId = group,
                FactionIconId = index,
                FactionScore = f.Score,
                FactionObjectivePercentageCompleted = f.ObjectivePercentageCompleted
            };
            var act = _editSuccess;
            if (target == 0)
                MyMultiplayer.RaiseStaticEvent<MyFactionCollection.AddFactionMsg>(s => act, msg);
            else
                MyMultiplayer.RaiseStaticEvent<MyFactionCollection.AddFactionMsg>(s => act, msg, new EndpointId(target));
            return true;
        }

        // Puts a faction back on a vanilla (or free) icon: the one it had before, if that one is allowed.
        public static void FallbackIcon(string currentPath, string folder, Func<string, bool> allowed,
            out SerializableDefinitionId? group, out int index)
        {
            group = null;
            index = 0;
            if (string.IsNullOrEmpty(currentPath)) return;
            var code = CodeFromPath(currentPath, folder);
            if (code != null && !allowed(code)) return;
            SerializableDefinitionId? g;
            int i;
            if (MyFactionCollection.GetDefinitionIdsByIconName(currentPath, out g, out i)) { group = g; index = i; }
        }

        public static long Balance(long identityId)
        {
            return MyBankingSystem.GetBalance(identityId);
        }

        public static bool ChangeBalance(long identityId, long amount)
        {
            return MyBankingSystem.ChangeBalance(identityId, amount);
        }

        public static void Tell(long identityId, string text)
        {
            try { MyVisualScriptLogicProvider.SendChatMessage(text, "Faction Icons", identityId, "Blue"); }
            catch (Exception e) { Log.Warn(e, "GwFactionIcons: chat message failed"); }
        }

        public static void TellAll(string text)
        {
            try { MyVisualScriptLogicProvider.SendChatMessage(text, "Faction Icons", 0, "Blue"); }
            catch (Exception e) { Log.Warn(e, "GwFactionIcons: chat message failed"); }
        }

        public static long IdentityOfSteam(ulong steamId)
        {
            return MySession.Static.Players.TryGetIdentityId(steamId, 0);
        }

        public static bool IsStaff(ulong steamId)
        {
            return steamId != 0 && MySession.Static.IsUserAdmin(steamId);
        }
    }
}
