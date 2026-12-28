// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;

namespace GwFactionIcons
{
    public static class OrderStatus
    {
        public const string Paid = "Paid";           // paid, waiting for the picture / staff check
        public const string Approved = "Approved";   // staff said OK, waiting for the picture to be in the GW Faction Icons mod
        public const string Live = "Live";           // in the mod, set as the faction's icon
        public const string Rejected = "Rejected";
        public const string Cancelled = "Cancelled";
        public const string Replaced = "Replaced";   // the faction bought a newer icon that went live
        public const string Revoked = "Revoked";     // staff took it away
    }

    public class IconOrder
    {
        public string Code = "";
        public long FactionId;
        public string FactionTag = "";
        public long BuyerId;
        public string BuyerName = "";
        public long Paid;
        public string Status = OrderStatus.Paid;
        public DateTime Created = DateTime.UtcNow;
        public DateTime? Decided;
        public string DecidedBy = "";
        public string Note = "";
    }

    public class IconsConfig
    {
        // Price in Space Credits, taken from the buyer's own balance.
        public long Price = 1000000;

        // Only the faction's founder or a leader can buy, cancel or switch the icon.
        public bool LeadersOnly = true;

        // Give the credits back when staff reject a picture.
        public bool RefundOnReject = true;

        // Told to the buyer after paying. {code} becomes the order code, {discord} the Discord link.
        public string SubmitInstructions =
            "Post your picture in our Discord ({discord}) in the faction icon channel and write your code {code} with it. " +
            "Square PNG, at least 256x256, transparent background looks best. Staff check every picture before it goes in the game.";

        public string DiscordLink = "https://discord.gg/MSppsFeYhG";

        // Optional: a Discord webhook URL for a STAFF channel. Each new order, cancel and approval is posted there.
        public string StaffWebhook = "";

        // Textures in this folder of the GW Faction Icons mod are paid icons. The file name (without .dds) is the order code.
        public string IconFolder = "Textures\\FactionLogo\\GW\\";

        // File names in that folder that every faction may use for free (for example the server logo "GW").
        public List<string> FreeIcons = new List<string> { "GW" };

        // Paid pictures are full colour: set the faction's icon colour to white so the game doesn't tint them.
        public bool ForceWhiteIconColor = true;

        // Say in server chat when a faction's new icon goes live.
        public bool AnnounceLive = true;

        // Send the paid icons again to each player 30 s after they join (works around old game builds that saved
        // modded faction icons with the server's own folder path, which made them blank on clients).
        public bool ResendOnJoin = true;

        // Hands-off mod updates: with a GitHub token here, "!icon approve <code> <picture link>" saves the picture to
        // the repo, and GitHub builds and publishes the GW Faction Icons mod by itself. Token: fine-grained, only this
        // repo, "Contents: read and write". Leave empty to add pictures by hand.
        public string GitHubToken = "";
        public string GitHubRepo = "greg071707/goldens-wasteland-component-trade";
        public string GitHubBranch = "gwfactionicons";
        public string GitHubFolder = "gw-faction-icons-mod/icons";
        public int MaxPictureMB = 8;
    }

    public class OrderBook
    {
        public List<IconOrder> Orders = new List<IconOrder>();
    }
}
