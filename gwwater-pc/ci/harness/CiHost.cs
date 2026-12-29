// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using GoldensWasteland.Water;
using GwWater;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Utils;

namespace DsHarness
{
    // CI ONLY. Plays the part of the GwWater Torch plugin inside the test server: the same ServerWater +
    // WaterEngine code the plugin ships, driven by a patch on MySession.Update instead of Torch.
    // The self-test script switches it on and off with in-game mod messages:
    //   "GwWater.Ci|on"      start (the PC script must then stand by)
    //   "GwWater.Ci|off"     stop  (the PC script takes over again)
    //   "GwWater.Ci|status"  write the plugin's status line to the log
    public static class CiHost
    {
        private static ServerWater _water;
        private static bool _active;

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWHOST " + s); }

        // Postfix of MySession.Update: runs once per game tick on the game thread.
        public static void Tick()
        {
            try
            {
                var session = MySession.Static;
                if (session == null || !session.Ready || MyAPIGateway.Utilities == null)
                {
                    if (_water != null) { _water.SessionUnloading(); _water = null; _active = false; Log("session closed"); }
                    return;
                }
                if (_water == null)
                {
                    _water = new ServerWater
                    {
                        ConfigPath = Path.Combine(Path.GetTempPath(), "GwWater-ci.xml"),
                        Serialize = s => MyAPIGateway.Utilities.SerializeToXML(s),
                        Deserialize = t => MyAPIGateway.Utilities.SerializeFromXML<WaterSettings>(t),
                        Info = s => Log(s),
                        Warn = s => Log("WARN " + s)
                    };
                    if (File.Exists(_water.ConfigPath)) File.Delete(_water.ConfigPath);
                    _water.LoadConfig();
                    _water.SessionLoaded();
                    MyAPIGateway.Utilities.RegisterMessageHandler(WaterEngine.ModMessageId, OnMessage);
                    Log("ready (inactive until the self-test switches it on), surface " + _water.Engine.SurfaceInfo);
                }
                if (_active) _water.Update();
                DeepTests.Tick();
                WaveTests.Tick();
                FloatTests.Tick();
                PropTests.Tick();
                HazeTests.Tick();
                ControlTests.Tick();
            }
            catch (Exception e)
            {
                Log("ERROR " + e);
                _active = false;
            }
        }

        private static void OnMessage(object payload)
        {
            var s = payload as string;
            if (s == null || !s.StartsWith("GwWater.Ci|", StringComparison.Ordinal) || _water == null) return;
            var cmd = s.Substring("GwWater.Ci|".Length);
            if (cmd == "on") { _active = true; Log("plugin host ON"); }
            else if (cmd == "off") { _active = false; _water.Stop(); Log("plugin host OFF"); }
            else if (cmd == "status") Log("status: " + _water.StatusText() + " | zones: " + _water.Engine.ZonesText().Replace('\n', ' '));
            else if (cmd == "smooth") HostTests.Smooth();
            else if (cmd == "deep") DeepTests.Start(_water);
            else if (cmd == "waves") WaveTests.Start(_water);
            else if (cmd == "float") FloatTests.Start(_water);
            else if (cmd == "props") PropTests.Start(_water);
            else if (cmd == "haze") HazeTests.Start(_water);
            else if (cmd == "controls") ControlTests.Start(_water);
            else if (cmd == "only?")
            {
                // GWTEST_ONLY="float props": just those parts of the test (the workflow gives every part a server of its own)
                var only = Environment.GetEnvironmentVariable("GWTEST_ONLY");
                if (!string.IsNullOrEmpty(only)) MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Only|" + only);
            }
            else if (cmd.StartsWith("set ", StringComparison.Ordinal))
            {
                // "set <name> <value>": the test changes a plugin setting (1.3: test-size tank lift)
                var parts = cmd.Substring(4).Split(new[] { ' ' }, 2);
                var err = parts.Length == 2 ? _water.Engine.SetValue(parts[0], parts[1]) : "bad set";
                if (err == null) _water.SettingsChanged(false);
                Log("plugin host set " + cmd.Substring(4) + ": " + (err ?? "ok"));
            }
        }
    }
}
