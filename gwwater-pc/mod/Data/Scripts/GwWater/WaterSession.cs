// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.Utils;
using VRageMath;

namespace GoldensWasteland.Water
{
    // A simple ocean for the GW Wasteland S4 planet (PC version of the planet mod).
    //
    // Things that dip below sea level float back up and water drag slows them down. Ships move with their
    // normal thrusters. Grids with Ballast Tank blocks (GW Ballast Tank mod) can dive, hold depth and surface.
    // The physics is in WaterEngine.cs, shared with the GwWater server plugin, so both behave the same.
    //
    // Who does what:
    //  - The server (or the single player game) floats every grid, player and dropped item near the sea.
    //  - Each player's own game also floats the ship they are flying and their own character, so the
    //    pilot sees the same motion the server works out instead of a wobble.
    //  - If the server also runs the GwWater plugin, this script stands by on the server (the plugin does the
    //    water) and players' games use the plugin's settings, so nothing gets pushed up twice.
    [MySessionComponentDescriptor(MyUpdateOrder.BeforeSimulation)]
    public class WaterSession : MySessionComponentBase
    {
        public static WaterSession Instance;

        public const ushort NetChannel = 47213;
        private const string SettingsFile = "GwWater.xml";
        private const string SurfaceModel = "Models/GW/GW_SeaSphere.mwm";
        private const int PluginTimeoutTicks = 180;

        public readonly WaterEngine Engine = new WaterEngine();

        // the world's own settings (server); the engine uses them unless the server plugin is running
        private WaterSettings _own = new WaterSettings();
        private string _pluginXml, _pluginVersion = "";
        private int _pluginSeenTick = -100000;
        private bool _isServer, _ready, _broken;
        private int _faults, _pausedUntil = -1;
        private int _tick;

        // true on the server while the GwWater plugin runs the water; on clients, what the server told us
        public bool PluginMode { get; private set; }

        public WaterSettings Settings { get { return Engine.Settings; } }
        public string SurfaceInfo { get { return Engine.SurfaceInfo; } }
        public int GridsInWater { get { return Engine.GridsInWater; } }
        public int Candidates { get { return Engine.Candidates; } }
        public string PluginVersion { get { return _pluginVersion; } }

        // ---------------------------------------------------------------- life cycle

        public override void LoadData()
        {
            Instance = this;
            _isServer = MyAPIGateway.Multiplayer == null || MyAPIGateway.Multiplayer.IsServer;
            Engine.IsServer = _isServer;
            Engine.Log = s => MyLog.Default.WriteLineAndConsole(s.StartsWith("GwWater") ? s.Replace("GwWater:", "GwWater (mod):") : s);
            MyAPIGateway.Multiplayer.RegisterSecureMessageHandler(NetChannel, OnNetMessage);
            MyAPIGateway.Utilities.RegisterMessageHandler(WaterEngine.ModMessageId, OnModMessage);
            if (!MyAPIGateway.Utilities.IsDedicated)
                MyAPIGateway.Utilities.MessageEnteredSender += OnChat;
        }

        public override void BeforeStart()
        {
            if (_isServer)
            {
                LoadSettings();
                Engine.Settings = _own;
                LoadThrusters();
            }
            else
            {
                Engine.Settings.Clamp();
                SendToServer('R', "");
            }
            LoadSurface();
            Engine.Revision++;
            Engine.Attach();
            _ready = true;
            MyLog.Default.WriteLineAndConsole("GwWater (mod) " + WaterEngine.Version + ": ready. Sea level " + Engine.Settings.SeaLevelMeters +
                " m, surface " + Engine.SurfaceInfo + (_isServer ? ", server" : ", client") + ".");
        }

        protected override void UnloadData()
        {
            _ready = false;
            try { if (_isServer) Engine.HideAllHud(); } catch (Exception) { }
            try { if (_isServer) SaveThrusters(); } catch (Exception) { }
            try { Engine.Detach(); } catch (Exception) { }
            if (MyAPIGateway.Multiplayer != null)
                MyAPIGateway.Multiplayer.UnregisterSecureMessageHandler(NetChannel, OnNetMessage);
            if (MyAPIGateway.Utilities != null)
            {
                MyAPIGateway.Utilities.UnregisterMessageHandler(WaterEngine.ModMessageId, OnModMessage);
                MyAPIGateway.Utilities.MessageEnteredSender -= OnChat;
            }
            Instance = null;
        }

        private void LoadSurface()
        {
            Engine.Surface = null;
            Engine.WaterScale = 1;
            if (!Engine.Settings.MatchVisibleSurface) { Engine.SurfaceInfo = "perfect sphere"; return; }
            try
            {
                if (ModContext == null || ModContext.ModItem.Name == null || !MyAPIGateway.Utilities.FileExistsInModLocation(SurfaceModel, ModContext.ModItem))
                {
                    Engine.SurfaceInfo = "perfect sphere (" + SurfaceModel + " not found)";
                    return;
                }
                byte[] data;
                using (var reader = MyAPIGateway.Utilities.ReadBinaryFileInModLocation(SurfaceModel, ModContext.ModItem))
                {
                    var chunks = new List<byte[]>();
                    int total = 0;
                    while (true)
                    {
                        var chunk = reader.ReadBytes(65536);
                        if (chunk.Length == 0) break;
                        chunks.Add(chunk); total += chunk.Length;
                        if (total > 64 * 1024 * 1024) throw new Exception("model file too big");
                    }
                    data = new byte[total];
                    int at = 0;
                    foreach (var c in chunks) { Array.Copy(c, 0, data, at, c.Length); at += c.Length; }
                }
                double size, top;
                if (SeaSurface.IsRound(data, out size, out top))
                {
                    Engine.WaterScale = size;
                    Engine.SurfaceInfo = "smooth sphere (" + SurfaceModel + ")";
                    return;
                }
                Engine.Surface = SeaSurface.FromMwm(data);
                Engine.SurfaceInfo = SurfaceModel + " (" + Engine.Surface.TriangleCount + " triangles)";
            }
            catch (Exception e)
            {
                Engine.Surface = null;
                Engine.SurfaceInfo = "perfect sphere (could not read " + SurfaceModel + ")";
                MyLog.Default.WriteLineAndConsole("GwWater (mod): could not read the water surface model: " + e.Message);
            }
        }

        // ---------------------------------------------------------------- settings (server)

        private void LoadSettings()
        {
            try
            {
                if (MyAPIGateway.Utilities.FileExistsInWorldStorage(SettingsFile, typeof(WaterSession)))
                {
                    string xml;
                    using (var r = MyAPIGateway.Utilities.ReadFileInWorldStorage(SettingsFile, typeof(WaterSession)))
                        xml = r.ReadToEnd();
                    _own = MyAPIGateway.Utilities.SerializeFromXML<WaterSettings>(xml) ?? new WaterSettings();
                }
            }
            catch (Exception e)
            {
                MyLog.Default.WriteLineAndConsole("GwWater (mod): settings file unreadable, using defaults: " + e.Message);
                _own = new WaterSettings();
            }
            _own.Clamp();
            SaveSettings();
        }

        // 1.3: the thrusters the water switched off, so they come back on after a reload when out of the water
        private const string ThrustersFile = "GwWater-thrusters.txt";

        private void LoadThrusters()
        {
            try
            {
                if (!MyAPIGateway.Utilities.FileExistsInWorldStorage(ThrustersFile, typeof(WaterSession))) return;
                using (var r = MyAPIGateway.Utilities.ReadFileInWorldStorage(ThrustersFile, typeof(WaterSession)))
                    Engine.LoadThrustersOff(r.ReadToEnd());
            }
            catch (Exception e) { MyLog.Default.WriteLineAndConsole("GwWater (mod): could not read the thruster list: " + e.Message); }
        }

        private void SaveThrusters()
        {
            try
            {
                using (var w = MyAPIGateway.Utilities.WriteFileInWorldStorage(ThrustersFile, typeof(WaterSession)))
                    w.Write(Engine.SaveThrustersOff());
            }
            catch (Exception e) { MyLog.Default.WriteLineAndConsole("GwWater (mod): could not save the thruster list: " + e.Message); }
        }

        private void SaveSettings()
        {
            try
            {
                using (var w = MyAPIGateway.Utilities.WriteFileInWorldStorage(SettingsFile, typeof(WaterSession)))
                    w.Write(MyAPIGateway.Utilities.SerializeToXML(_own));
            }
            catch (Exception e)
            {
                MyLog.Default.WriteLineAndConsole("GwWater (mod): could not save settings: " + e.Message);
            }
        }

        // Server: after a change to the world's settings, save them and tell every client.
        private void SettingsChanged(bool surfaceToo)
        {
            _own.Clamp();
            SaveSettings();
            if (PluginMode) return;
            Engine.Settings = _own;
            if (surfaceToo) LoadSurface();
            Engine.Revision++;
            SendSettingsToAll();
        }

        private string EffectiveSettingsXml()
        {
            return PluginMode && _pluginXml != null ? _pluginXml : MyAPIGateway.Utilities.SerializeToXML(_own);
        }

        private void SendSettingsToAll()
        {
            if (!MyAPIGateway.Multiplayer.MultiplayerActive) return;
            MyAPIGateway.Multiplayer.SendMessageToOthers(NetChannel, Pack('S', EffectiveSettingsXml()));
            MyAPIGateway.Multiplayer.SendMessageToOthers(NetChannel, Pack('P', PluginMode ? "1" : "0"));
        }

        // ---------------------------------------------------------------- update (game thread, 60 per second)

        public override void UpdateBeforeSimulation()
        {
            if (!_ready || _broken || MyAPIGateway.Session == null) return;
            _tick++;
            if (_tick < _pausedUntil) return;
            try
            {
                if (_isServer)
                {
                    bool plugin = _tick - _pluginSeenTick < PluginTimeoutTicks;
                    if (plugin != PluginMode) SetPluginMode(plugin);
                    if (_tick % 60 == 0)
                        MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, WaterEngine.ScriptTag + "|" + WaterEngine.Version + "|" + (PluginMode ? "standing-by" : "active"));
                }
                Engine.Update();
                if (_isServer && _tick % 600 == 300 && Engine.ThrustersDirty) SaveThrusters();
            }
            catch (Exception e)
            {
                // 1.2: pause 10 s and try again; only after 5 errors stay off (until "/water on" or a reload)
                if (++_faults >= 5)
                {
                    _broken = true;
                    MyLog.Default.WriteLineAndConsole("GwWater (mod): update failed 5 times, water switched off: " + e);
                    if (!MyAPIGateway.Utilities.IsDedicated)
                        MyAPIGateway.Utilities.ShowMessage("GwWater", "Water script error, water is off until /water on or a world reload. Details are in the game log.");
                }
                else
                {
                    _pausedUntil = _tick + 600;
                    MyLog.Default.WriteLineAndConsole("GwWater (mod): update failed (" + _faults + " of 5), pausing 10 s: " + e);
                }
            }
        }

        // Server: the GwWater plugin started or stopped.
        private void SetPluginMode(bool on)
        {
            PluginMode = on;
            if (on)
            {
                Engine.Suspended = true;
                Engine.SuspendedWhy = "the GwWater server plugin " + _pluginVersion + " runs the water";
                MyLog.Default.WriteLineAndConsole("GwWater (mod): the GwWater server plugin is running, so this script stands by (no double lift).");
            }
            else
            {
                Engine.Suspended = false;
                Engine.SuspendedWhy = "";
                Engine.Settings = _own;
                Engine.Revision++;
                MyLog.Default.WriteLineAndConsole("GwWater (mod): the GwWater server plugin stopped, this script runs the water again.");
            }
            SendSettingsToAll();
        }

        // Messages from other code in this game (the GwWater plugin, or the CI test).
        private void OnModMessage(object payload)
        {
            var s = payload as string;
            if (s == null || !_isServer || !s.StartsWith(WaterEngine.PluginTag + "|")) return;
            // "GwWater.Plugin|<version>|<settings xml>"
            _pluginSeenTick = _tick;
            int a = s.IndexOf('|');
            int b = s.IndexOf('|', a + 1);
            _pluginVersion = b > a ? s.Substring(a + 1, b - a - 1) : "";
            string xml = b > 0 && b + 1 < s.Length ? s.Substring(b + 1) : null;
            if (xml != null && xml != _pluginXml)
            {
                _pluginXml = xml;
                if (PluginMode && MyAPIGateway.Multiplayer.MultiplayerActive)
                    MyAPIGateway.Multiplayer.SendMessageToOthers(NetChannel, Pack('S', _pluginXml));
            }
        }

        // Height of a point above (+) or below (-) sea level, or NaN when no ocean planet is near.
        public double HeightAboveSea(Vector3D pos, out string planet)
        {
            return Engine.HeightAboveSea(pos, out planet);
        }

        // ---------------------------------------------------------------- chat commands

        private void OnChat(ulong sender, string text, ref bool sendToOthers)
        {
            if (text == null) return;
            var t = text.Trim();
            if (!(t.Equals("/water", StringComparison.OrdinalIgnoreCase) || t.StartsWith("/water ", StringComparison.OrdinalIgnoreCase))) return;
            sendToOthers = false;
            var args = t.Length > 6 ? t.Substring(6).Trim() : "";
            string first = args.Split(' ')[0].ToLowerInvariant();

            if (first == "" || first == "here") { Reply(HereText()); return; }
            if (first == "help") { Reply(HelpText()); return; }
            if (first == "sub") { Reply(SubTextHere() + "\n" + WaterEngine.SliderHelp()); return; }

            if (_isServer)
            {
                var me = MyAPIGateway.Session.Player;
                Reply(RunCommand(args, me != null ? me.SteamUserId : 0, me != null ? me.IdentityId : 0, true));
            }
            else SendToServer('C', args);
        }

        // the grid you sit in, else (1.3.1) the nearest grid with Ballast Tanks: a lone tank has no seat
        private string SubTextHere()
        {
            var g = MyGrid();
            if (g != null) return Engine.SubText(g);
            var me = MyAPIGateway.Session.Player != null ? MyAPIGateway.Session.Player.Character : null;
            var near = me != null ? Engine.NearestTankGrid(me.WorldAABB.Center, WaterEngine.NearbyTankMeters) : null;
            return near != null ? "Nearest grid with Ballast Tanks: " + Engine.SubText(near) : Engine.SubText(null);
        }

        private static IMyCubeGrid MyGrid()
        {
            var ctrl = MyAPIGateway.Session.ControlledObject;
            var block = ctrl != null ? ctrl.Entity as IMyCubeBlock : null;
            return block != null ? block.CubeGrid : null;
        }

        private string HereText()
        {
            var me = MyAPIGateway.Session.Player != null ? MyAPIGateway.Session.Player.Character : null;
            if (me == null) return "Spawn in first.";
            return Engine.HereText(me.WorldAABB.Center);
        }

        private static string HelpText()
        {
            return "/water - how high above (or deep under) the sea you are\n" +
                   "/water sub - ballast tanks of the grid you are sitting in (or the nearest one with tanks)\n" +
                   "/water hud on|off - the Submarine panel while you pilot a grid with ballast tanks\n" +
                   "/water status - what is floating\n" +
                   "Admins: /water on|off, /water sealevel <m>, /water set <name> <value>, /water set (list), /water reload, " +
                   "/water dryzones, /water dryhere <radius m> [name], /water dryremove <number>";
        }

        // Server side. local = typed on this machine (single player or the host).
        private string RunCommand(string args, ulong sender, long identityId, bool local)
        {
            var parts = args.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string cmd = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";
            if (cmd == "status") return Engine.StatusText() + (PluginMode ? " The GwWater server plugin " + _pluginVersion + " runs the water here." : "");
            if (cmd == "hud")
            {
                if (PluginMode) return "The GwWater server plugin runs the water here: use !water hud on|off.";
                bool on;
                if (parts.Length < 2 || !WaterEngine.ParseBool(parts[1], out on))
                    return "Submarine panel is " + (_own.HudOff.Contains(sender) ? "OFF" : "ON") + " for you. Use /water hud on|off.";
                if (on) _own.HudOff.Remove(sender); else if (!_own.HudOff.Contains(sender)) _own.HudOff.Add(sender);
                if (identityId != 0) Engine.ResetHud(identityId);
                SettingsChanged(false);
                return "Submarine panel " + (on ? "ON" : "OFF") + ".";
            }

            bool admin = (local && !MyAPIGateway.Multiplayer.MultiplayerActive) ||
                         (sender != 0 && MyAPIGateway.Session.GetUserPromoteLevel(sender) >= MyPromoteLevel.Admin) ||
                         (local && MyAPIGateway.Session.OnlineMode == MyOnlineModeEnum.OFFLINE);
            if (!admin) return "Only admins can change the water.";
            if (PluginMode) return "The GwWater server plugin runs the water on this server. Use !water commands in chat.";

            switch (cmd)
            {
                case "on": _own.Enabled = true; _broken = false; _faults = 0; _pausedUntil = -1; SettingsChanged(false); return "Water is ON.";
                case "off": _own.Enabled = false; SettingsChanged(false); return "Water is OFF.";
                case "reload": LoadSettings(); SettingsChanged(true); _broken = false; _faults = 0; _pausedUntil = -1; return "Settings reloaded. " + Engine.StatusText();
                case "sealevel":
                    double m;
                    if (parts.Length < 2 || !double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out m))
                        return "Sea level is " + _own.SeaLevelMeters + " m. Use /water sealevel <metres>.";
                    _own.SeaLevelMeters = m; SettingsChanged(false);
                    return "Sea level set to " + m + " m. The visible water layer does not move with it.";
                case "set":
                    if (parts.Length < 3) return Engine.ListSettings();
                    string err = Engine.SetValue(parts[1], parts[2]);
                    if (err != null) return err;
                    SettingsChanged(parts[1].Equals("MatchVisibleSurface", StringComparison.OrdinalIgnoreCase));
                    return parts[1] + " = " + parts[2];
                case "dryzones":
                    return Engine.ZonesText();
                case "dryhere":
                {
                    double r;
                    var player = PlayerBySteamId(sender);
                    if (player == null || player.Character == null) return "Spawn in first.";
                    if (parts.Length < 2 || !double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r))
                        return "Use /water dryhere <radius in m> [name].";
                    string msg = Engine.AddDryZoneHere(player.Character.GetPosition(), r, parts.Length > 2 ? string.Join(" ", parts, 2, parts.Length - 2) : "");
                    SettingsChanged(false);
                    return msg;
                }
                case "dryremove":
                {
                    int n;
                    if (parts.Length < 2 || !int.TryParse(parts[1], out n)) return "Use /water dryremove <number> (see /water dryzones).";
                    string msg = Engine.RemoveDryZone(n);
                    SettingsChanged(false);
                    return msg;
                }
                default:
                    return HelpText();
            }
        }

        private static IMyPlayer PlayerBySteamId(ulong steamId)
        {
            if (steamId == 0) return MyAPIGateway.Session.Player;
            var list = new List<IMyPlayer>();
            MyAPIGateway.Players.GetPlayers(list, p => p.SteamUserId == steamId);
            return list.Count > 0 ? list[0] : null;
        }

        private static void Reply(string text)
        {
            MyAPIGateway.Utilities.ShowMessage("GwWater", text);
        }

        // ---------------------------------------------------------------- network
        // Messages: one type letter + UTF-8 text.
        //   R  client -> server  "send me the settings"
        //   S  server -> client  settings XML (the world's, or the server plugin's while it runs)
        //   P  server -> client  "1" while the GwWater server plugin runs the water, else "0"
        //   C  client -> server  command text
        //   T  server -> client  reply text to show in chat

        private static byte[] Pack(char type, string text)
        {
            return Encoding.UTF8.GetBytes(type + text);
        }

        private void SendToServer(char type, string text)
        {
            MyAPIGateway.Multiplayer.SendMessageToServer(NetChannel, Pack(type, text));
        }

        private void OnNetMessage(ushort channel, byte[] data, ulong sender, bool fromServer)
        {
            try
            {
                if (data == null || data.Length == 0) return;
                var msg = Encoding.UTF8.GetString(data);
                char type = msg[0];
                var text = msg.Substring(1);
                if (_isServer)
                {
                    if (type == 'R')
                    {
                        MyAPIGateway.Multiplayer.SendMessageTo(NetChannel, Pack('S', EffectiveSettingsXml()), sender);
                        MyAPIGateway.Multiplayer.SendMessageTo(NetChannel, Pack('P', PluginMode ? "1" : "0"), sender);
                    }
                    else if (type == 'C')
                    {
                        long identity = MyAPIGateway.Players.TryGetIdentityId(sender);
                        MyAPIGateway.Multiplayer.SendMessageTo(NetChannel, Pack('T', RunCommand(text, sender, identity, false)), sender);
                    }
                }
                else if (fromServer)
                {
                    if (type == 'S')
                    {
                        bool surfaceBefore = Engine.Settings.MatchVisibleSurface;
                        var s = MyAPIGateway.Utilities.SerializeFromXML<WaterSettings>(text) ?? new WaterSettings();
                        s.Clamp();
                        Engine.Settings = s;
                        if (_ready && surfaceBefore != s.MatchVisibleSurface) LoadSurface();
                        Engine.Revision++;
                    }
                    else if (type == 'P') PluginMode = text == "1";
                    else if (type == 'T') Reply(text);
                }
            }
            catch (Exception e)
            {
                MyLog.Default.WriteLineAndConsole("GwWater (mod): bad network message: " + e.Message);
            }
        }
    }
}
