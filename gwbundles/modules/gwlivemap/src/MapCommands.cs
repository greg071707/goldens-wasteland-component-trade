// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwLiveMap
{
    [Category("map")]
    [GwBundles.Core.GwLateCommands]
    internal class MapCommands : CommandModule
    {
        private static LiveMapPlugin P { get { return LiveMapPlugin.Instance; } }

        [Command("info", "Shows the live map link and whether you are on it.")]
        [Permission(MyPromoteLevel.None)]
        public void Info()
        {
            var mode = (P.Config.Mode ?? "optin").ToLowerInvariant();
            string you;
            if (mode == "none") you = "Players are not shown on the map right now.";
            else if (mode == "all") you = "Everyone online is shown.";
            else if (Context.Player == null) you = "Players choose with !map show / !map hide.";
            else you = P.IsOptedIn(Context.Player.SteamUserId) ? "You are ON the map. !map hide takes you off." : "You are NOT on the map. !map show puts you on.";
            Context.Respond("Live map: " + P.Config.MapUrl + " . " + you);
        }

        [Command("show", "Puts you on the public live map.")]
        [Permission(MyPromoteLevel.None)]
        public void Show()
        {
            if (Context.Player == null) { Context.Respond("Only players can use this."); return; }
            P.SetOptIn(Context.Player.SteamUserId, true);
            var mode = (P.Config.Mode ?? "optin").ToLowerInvariant();
            Context.Respond(mode == "optin" ? "You are now on the live map: " + P.Config.MapUrl : "Saved. (The map's player setting is '" + mode + "' right now.)");
        }

        [Command("hide", "Takes you off the public live map.")]
        [Permission(MyPromoteLevel.None)]
        public void Hide()
        {
            if (Context.Player == null) { Context.Respond("Only players can use this."); return; }
            P.SetOptIn(Context.Player.SteamUserId, false);
            var mode = (P.Config.Mode ?? "optin").ToLowerInvariant();
            Context.Respond(mode == "all" ? "Saved, but the map shows everyone right now (admin setting)." : "You are off the live map.");
        }

        [Command("status", "Admin: live map feed status.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            Context.Respond("Mode " + P.Config.Mode + ", delay " + P.Config.DelaySeconds + " s, every " + P.Config.SendSeconds + " s. Last send: " + P.LastResult);
        }

        [Command("reload", "Admin: reload GwLiveMap.json.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload()
        {
            P.LoadConfig();
            Context.Respond("GwLiveMap config reloaded. Mode " + P.Config.Mode + ".");
        }
    }
}
