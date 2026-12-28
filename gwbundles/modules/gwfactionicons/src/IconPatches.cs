// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Reflection;
using NLog;
using Sandbox.Game.Multiplayer;
using Torch.API;
using Torch.API.Managers;
using Torch.Managers.PatchManager;
using VRage.Network;

namespace GwFactionIcons
{
    // Every player has every paid icon in their faction icon picker (the mod is the same for everyone), so the
    // server checks each faction create/edit: a paid icon that doesn't belong to that faction is swapped back to
    // the faction's previous icon and the player is told why. Staff (admin rank) are not checked.
    public static class IconPatches
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static bool Applied;

        public static void Apply(ITorchBase torch)
        {
            try
            {
                const BindingFlags st = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
                var edit = typeof(MyFactionCollection).GetMethod("EditFactionRequest", st);
                var create = typeof(MyFactionCollection).GetMethod("CreateFactionRequest", st);
                if (edit == null || create == null)
                {
                    Log.Error("GwFactionIcons: faction request methods not found (game update?). Paid icons are NOT locked.");
                    return;
                }
                var pm = torch.Managers.GetManager<PatchManager>();
                var ctx = pm.AcquireContext();
                ctx.GetPattern(edit).Prefixes.Add(typeof(IconPatches).GetMethod(nameof(EditPrefix), st));
                ctx.GetPattern(create).Prefixes.Add(typeof(IconPatches).GetMethod(nameof(CreatePrefix), st));
                pm.Commit();
                Applied = true;
                Log.Info("GwFactionIcons: faction icon lock applied.");
            }
            catch (Exception e)
            {
                Log.Error(e, "GwFactionIcons: could not patch faction requests. Paid icons are NOT locked.");
            }
        }

        // Parameter names must match the game's: EditFactionRequest(AddFactionMsg msgEdit).
        public static void EditPrefix(ref MyFactionCollection.AddFactionMsg msgEdit)
        {
            Check(ref msgEdit, msgEdit.FactionId);
        }

        // CreateFactionRequest(AddFactionMsg msg): a brand new faction owns no paid icon yet.
        public static void CreatePrefix(ref MyFactionCollection.AddFactionMsg msg)
        {
            Check(ref msg, 0);
        }

        private static void Check(ref MyFactionCollection.AddFactionMsg msg, long factionId)
        {
            try
            {
                var p = IconsPlugin.Instance;
                if (p == null || !msg.FactionIconGroupId.HasValue) return;
                var path = MyFactionCollection.GetFactionIcon(msg.FactionIconGroupId.Value, msg.FactionIconId, out var workshopId);
                var code = FactionIconApi.CodeFromPath(path, p.Config.IconFolder);
                if (code == null || p.MayUse(code, factionId)) return;

                var ctx = MyEventContext.Current;
                ulong sender = ctx.IsLocallyInvoked ? 0 : ctx.Sender.Value;
                if (ctx.IsLocallyInvoked || FactionIconApi.IsStaff(sender)) return;

                Fallback(ref msg, factionId, p);
                var who = FactionIconApi.IdentityOfSteam(sender);
                if (who != 0)
                    FactionIconApi.Tell(who, "That icon (" + code + ") belongs to another faction, so your faction kept its old icon. " +
                        "Type !icon help to get your own picture as your faction icon.");
            }
            catch (Exception e)
            {
                Log.Warn(e, "GwFactionIcons: icon check failed");
            }
        }

        private static void Fallback(ref MyFactionCollection.AddFactionMsg msg, long factionId, IconsPlugin p)
        {
            VRage.ObjectBuilders.SerializableDefinitionId? g;
            int i;
            var current = factionId == 0 ? null : FactionIconApi.CurrentIconPath(factionId);
            FactionIconApi.FallbackIcon(current, p.Config.IconFolder, c => p.MayUse(c, factionId), out g, out i);
            msg.FactionIconGroupId = g;
            msg.FactionIconId = i;
        }
    }
}
