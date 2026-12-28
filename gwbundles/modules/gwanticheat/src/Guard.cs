// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Torch.API.Managers;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.Utils;
using VRageMath;

namespace GwAntiCheat
{
    // Runs on the game thread from AntiCheatPlugin.Update(), every CheckEveryTicks.
    public class Guard
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        private const double SettleSeconds = 5; // ignore motion this long after spawning or leaving a seat

        private class PlayerState
        {
            public long CharacterId;
            public Vector3D? LastPos;
            public DateTime LastTime;
            public DateTime SettleUntil;
            public DateTime? FlyingSince;
            public DateTime? HoverSince;
            public int Strikes;
            public MyPromoteLevel? LastRank;
            public string LastTools = "";
            public bool ReportedUnknownStaff;
            public string Name = "";
            public readonly Dictionary<string, DateTime> LastReport = new Dictionary<string, DateTime>();
        }

        private readonly AntiCheatPlugin _plugin;
        private readonly Dictionary<ulong, PlayerState> _players = new Dictionary<ulong, PlayerState>();
        private readonly List<IMyPlayer> _online = new List<IMyPlayer>();
        private readonly List<IHitInfo> _hits = new List<IHitInfo>();
        private readonly List<string> _recent = new List<string>();
        private bool _warnedReflection;

        public Guard(AntiCheatPlugin plugin) { _plugin = plugin; }
        private AntiCheatConfig Cfg { get { return _plugin.Config; } }

        public void Reset() { _players.Clear(); }

        public void Check()
        {
            if (MyAPIGateway.Players == null || MySession.Static == null) return;
            var now = DateTime.UtcNow;
            _online.Clear();
            GwBundles.Core.GwShared.GetPlayers(_online);
            var seen = new HashSet<ulong>();

            foreach (var p in _online)
            {
                if (p == null || p.IsBot || p.SteamUserId == 0) continue;
                var steam = p.SteamUserId;
                seen.Add(steam);
                PlayerState st;
                if (!_players.TryGetValue(steam, out st)) { st = new PlayerState { SettleUntil = now.AddSeconds(SettleSeconds) }; _players[steam] = st; }
                st.Name = p.DisplayName ?? "?";

                var rank = p.PromoteLevel;
                bool exempt = rank >= ParseRank(Cfg.ExemptRank) || Cfg.ExemptSteamIds.Contains(steam);
                AuditRank(p, st, rank);
                if (Cfg.CheckAdminTools) AuditTools(p, st, exempt);

                var ch = p.Character;
                if (ch == null || ch.IsDead || ch.Closed || ch.MarkedForClose) { ResetMotion(st, now); continue; }

                var controlled = p.Controller == null || p.Controller.ControlledEntity == null ? null : p.Controller.ControlledEntity.Entity;
                if (controlled != null && !(controlled is IMyCharacter)) { ResetMotion(st, now); continue; } // seated

                var pos = ch.GetPosition();
                if (ch.EntityId != st.CharacterId)
                {
                    st.CharacterId = ch.EntityId;
                    ResetMotion(st, now);
                    st.LastPos = pos; st.LastTime = now;
                    continue;
                }
                if (exempt) { st.LastPos = pos; st.LastTime = now; st.FlyingSince = null; st.HoverSince = null; continue; }

                bool settling = now < st.SettleUntil;
                Vector3 vel = ch.Physics != null ? ch.Physics.LinearVelocity : Vector3.Zero;
                string move = SafeState(ch);

                // 1. Jetpack (admin-only on this server)
                bool flying = SafeThrusts(ch) || move == "Flying";
                if (Cfg.CheckJetpack && flying)
                {
                    if (st.FlyingSince == null) st.FlyingSince = now;
                    var action = Norm(Cfg.JetpackAction);
                    var held = (now - st.FlyingSince.Value).TotalSeconds;
                    if (action == "alert")
                        Report(p, st, "jetpack", "is flying with a jetpack (staff only)", pos, false);
                    else
                    {
                        JetpackOff(ch);
                        if ((action == "kill" || action == "kick") && held >= Cfg.GraceSeconds)
                        {
                            Punish(p, st, ch, action, "jetpack", "kept flying with a jetpack after it was switched off", pos);
                            st.FlyingSince = null;
                        }
                        else Report(p, st, "jetpack", "switched on a jetpack (staff only). Switched it off" + (action == "stop" ? "." : "; killed if they keep flying."), pos, false);
                    }
                }
                else st.FlyingSince = null;

                // 2. Hovering in gravity with nothing underneath (fly / noclip hacks that fake walking)
                bool hovering = false;
                if (Cfg.CheckHover && !flying && !settling && move.IndexOf("Ladder", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    float interference;
                    var g = MyAPIGateway.Physics.CalculateNaturalGravityAt(pos, out interference);
                    if (g.Length() / 9.81 >= Cfg.MinGravityG)
                    {
                        var up = -Vector3D.Normalize(g);
                        double vUp = Vector3D.Dot(vel, up);
                        if (vUp > -1.0 && !GroundBelow(ch, pos, up)) hovering = true;
                    }
                }
                if (hovering)
                {
                    if (st.HoverSince == null) st.HoverSince = now;
                    if ((now - st.HoverSince.Value).TotalSeconds >= Cfg.HoverSeconds)
                    {
                        Violation(p, st, ch, Cfg.HoverAction, "hover", "is hanging in the air with nothing under them and no jetpack (fly hack?)", pos);
                        st.HoverSince = null;
                    }
                }
                else st.HoverSince = null;

                // 3. Speed and teleports on foot
                if (Cfg.CheckSpeed && !settling)
                {
                    double speed = vel.Length();
                    if (speed > Cfg.MaxCharacterSpeed)
                        Violation(p, st, ch, Cfg.SpeedAction, "speed", "is moving at " + Math.Round(speed) + " m/s on foot (max " + Cfg.MaxCharacterSpeed + ")", pos);
                    else if (st.LastPos.HasValue)
                    {
                        double dist = Vector3D.Distance(pos, st.LastPos.Value);
                        double dt = Math.Max(0.1, (now - st.LastTime).TotalSeconds);
                        if (dist > Cfg.TeleportMeters && dist > Cfg.MaxCharacterSpeed * dt * 1.5)
                            Violation(p, st, ch, Cfg.SpeedAction, "teleport", "jumped " + Math.Round(dist) + " m in " + dt.ToString("0.0") + " s on foot (teleport hack?)", pos);
                    }
                }
                st.LastPos = pos; st.LastTime = now;
            }

            // forget players who left (strikes reset on rejoin by design: a kick already happened)
            foreach (var k in _players.Keys.Where(k => !seen.Contains(k)).ToList()) _players.Remove(k);
        }

        private static void ResetMotion(PlayerState st, DateTime now)
        {
            st.LastPos = null; st.FlyingSince = null; st.HoverSince = null;
            st.SettleUntil = now.AddSeconds(SettleSeconds); st.LastTime = now;
        }

        // ---- actions ----

        private void Violation(IMyPlayer p, PlayerState st, IMyCharacter ch, string actionText, string kind, string what, Vector3D pos)
        {
            var action = Norm(actionText);
            if (action == "alert") { Report(p, st, kind, what, pos, false); return; }
            // For hover/speed there is nothing to "switch off", so Stop means the same as Kill.
            Punish(p, st, ch, action == "kick" ? "kick" : "kill", kind, what, pos);
        }

        private void Punish(IMyPlayer p, PlayerState st, IMyCharacter ch, string action, string kind, string what, Vector3D pos)
        {
            JetpackOff(ch);
            Kill(ch);
            st.Strikes++;
            bool kick = action == "kick" || (Cfg.KickAfterStrikes > 0 && st.Strikes >= Cfg.KickAfterStrikes);
            if (Cfg.TellPlayer) Tell(p, "Anti-cheat: you were stopped for " + Plain(kind) + "." + (kick ? " You are being kicked." : " Staff have been told."));
            Report(p, st, kind, what + ". Killed (strike " + st.Strikes + ")" + (kick ? " and KICKED." : "."), pos, true);
            if (kick) Kick(p.SteamUserId);
        }

        private static void JetpackOff(IMyCharacter ch)
        {
            try
            {
                var c = ch as VRage.Game.ModAPI.Interfaces.IMyControllableEntity;
                if (c != null && c.EnabledThrusts) c.SwitchThrusts();
            }
            catch (Exception e) { Log.Warn(e, "GwAntiCheat could not switch a jetpack off."); }
        }

        private static void Kill(IMyCharacter ch)
        {
            try
            {
                var d = ch as VRage.Game.ModAPI.Interfaces.IMyDestroyableObject;
                if (d != null) d.DoDamage(100000f, MyStringHash.GetOrCompute("Suicide"), true);
            }
            catch (Exception e) { Log.Warn(e, "GwAntiCheat could not kill a character."); }
        }

        private void Kick(ulong steam)
        {
            try
            {
                var mp = _plugin.TorchBase.CurrentSession == null ? null : _plugin.TorchBase.CurrentSession.Managers.GetManager<IMultiplayerManagerServer>();
                if (mp != null) mp.KickPlayer(steam);
            }
            catch (Exception e) { Log.Warn(e, "GwAntiCheat could not kick " + steam + "."); }
        }

        // ---- staff audit ----

        private void AuditRank(IMyPlayer p, PlayerState st, MyPromoteLevel rank)
        {
            if (st.LastRank.HasValue && st.LastRank.Value != rank && Cfg.ReportRankChanges)
                Report(p, st, "rank", "rank changed from " + st.LastRank.Value + " to " + rank, null, true, force: true);
            st.LastRank = rank;
            if (rank > MyPromoteLevel.None && Cfg.KnownStaffSteamIds.Count > 0 && !Cfg.KnownStaffSteamIds.Contains(p.SteamUserId) && !st.ReportedUnknownStaff)
            {
                st.ReportedUnknownStaff = true;
                Report(p, st, "unknownstaff", "has rank " + rank + " but is NOT on the staff list (KnownStaffSteamIds). Check who promoted them.", null, true, force: true);
            }
        }

        private void AuditTools(IMyPlayer p, PlayerState st, bool exempt)
        {
            var tools = ToolsOn(p.SteamUserId);
            var text = string.Join(", ", tools);
            if (text == st.LastTools) return;
            var before = st.LastTools;
            st.LastTools = text;
            if (tools.Count == 0) { if (before != "" && Cfg.ReportStaffAdminTools) Report(p, st, "tools", "switched off staff tools", null, false, force: true); return; }

            bool staff = p.PromoteLevel >= MyPromoteLevel.Moderator;
            if (!staff && !exempt)
            {
                bool clear = Norm(Cfg.AdminToolsAction) != "alert";
                if (clear) { ClearTools(p.SteamUserId); st.LastTools = ""; }
                Report(p, st, "tools", "has staff tools ON without a staff rank: " + text + (clear ? ". Switched them off." : ""), null, true, force: true);
            }
            else if (Cfg.ReportStaffAdminTools)
                Report(p, st, "tools", "(" + p.PromoteLevel + ") switched on: " + text, null, false, force: true);
        }

        private List<string> ToolsOn(ulong steam)
        {
            var list = new List<string>();
            try
            {
                var s = MySession.Static;
                var creative = typeof(MySession).GetMethod("CreativeToolsEnabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(ulong) }, null);
                if (creative != null && (bool)creative.Invoke(s, new object[] { steam })) list.Add("CreativeTools");
                var dict = AdminSettings();
                if (dict != null && dict.Contains(steam))
                {
                    var v = dict[steam];
                    if (v != null && Convert.ToInt64(v) != 0)
                        list.AddRange(v.ToString().Split(',').Select(x => x.Trim()).Where(x => x != "" && x != "None"));
                }
            }
            catch (Exception e) { WarnReflection(e); }
            return list;
        }

        private void ClearTools(ulong steam)
        {
            try
            {
                var s = MySession.Static;
                var en = typeof(MySession).GetMethod("EnableCreativeTools", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(ulong), typeof(bool) }, null);
                if (en != null) en.Invoke(s, new object[] { steam, false });
                var dict = AdminSettings();
                if (dict != null && dict.Contains(steam))
                {
                    var v = dict[steam];
                    if (v != null) dict[steam] = Enum.ToObject(v.GetType(), 0);
                }
            }
            catch (Exception e) { WarnReflection(e); }
        }

        private static IDictionary AdminSettings()
        {
            var s = MySession.Static;
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var prop = typeof(MySession).GetProperty("RemoteAdminSettings", f);
            if (prop != null) return prop.GetValue(s) as IDictionary;
            var field = typeof(MySession).GetField("RemoteAdminSettings", f);
            return field == null ? null : field.GetValue(s) as IDictionary;
        }

        private void WarnReflection(Exception e)
        {
            if (_warnedReflection) return;
            _warnedReflection = true;
            Log.Warn(e, "GwAntiCheat: staff tools check could not read the game's settings (game update?). The other checks still run.");
        }

        // ---- helpers ----

        private bool GroundBelow(IMyCharacter ch, Vector3D pos, Vector3D up)
        {
            _hits.Clear();
            var from = pos + up * 1.0;
            var to = pos - up * Cfg.GroundCheckMeters;
            MyAPIGateway.Physics.CastRay(from, to, _hits);
            foreach (var h in _hits)
                if (h != null && h.HitEntity != null && h.HitEntity.EntityId != ch.EntityId) return true;
            // also try slightly to each side, so standing on an edge or thin beam counts
            var side = Vector3D.CalculatePerpendicularVector(up);
            for (int i = 0; i < 2; i++)
            {
                var off = (i == 0 ? side : Vector3D.Cross(up, side)) * 0.6;
                _hits.Clear();
                MyAPIGateway.Physics.CastRay(from + off, to + off, _hits);
                foreach (var h in _hits)
                    if (h != null && h.HitEntity != null && h.HitEntity.EntityId != ch.EntityId) return true;
            }
            return false;
        }

        private static bool SafeThrusts(IMyCharacter ch)
        {
            try { var c = ch as VRage.Game.ModAPI.Interfaces.IMyControllableEntity; return c != null && c.EnabledThrusts; }
            catch { return false; }
        }

        private static string SafeState(IMyCharacter ch)
        {
            try { return ch.CurrentMovementState.ToString(); } catch { return ""; }
        }

        private static string Norm(string s) { return (s ?? "alert").Trim().ToLowerInvariant(); }

        private static string Plain(string kind)
        {
            switch (kind)
            {
                case "jetpack": return "using a jetpack (staff only)";
                case "hover": return "flying without a jetpack";
                case "speed": return "moving too fast";
                case "teleport": return "teleporting";
                default: return kind;
            }
        }

        public static MyPromoteLevel ParseRank(string s)
        {
            MyPromoteLevel r;
            return Enum.TryParse(s ?? "", true, out r) ? r : MyPromoteLevel.Moderator;
        }

        private void Report(IMyPlayer p, PlayerState st, string kind, string what, Vector3D? pos, bool important, bool force = false)
        {
            var now = DateTime.UtcNow;
            DateTime last;
            if (!force && st.LastReport.TryGetValue(kind, out last) && (now - last).TotalSeconds < Cfg.ReportCooldownSeconds) return;
            st.LastReport[kind] = now;

            var where = pos.HasValue ? " GPS:" + Clean(st.Name) + ":" + Math.Round(pos.Value.X) + ":" + Math.Round(pos.Value.Y) + ":" + Math.Round(pos.Value.Z) + ":" : "";
            var line = Clean(st.Name) + " (" + p.SteamUserId + ") " + what + where;
            Log.Warn("GwAntiCheat: " + line);
            lock (_recent) { _recent.Add(DateTime.Now.ToString("MM-dd HH:mm") + " " + line); if (_recent.Count > 30) _recent.RemoveAt(0); }

            if (Cfg.TellAdminsInChat)
                foreach (var a in _online)
                    if (a != null && !a.IsBot && a.PromoteLevel >= MyPromoteLevel.Moderator)
                        Tell(a, "[AC] " + line);
            Post((important ? "🚨 " : "ℹ️ ") + "**Anti-cheat:** " + line);
        }

        private static string Clean(string s) { return (s ?? "?").Replace(":", " ").Replace("@", "@​").Replace("`", "'"); }

        private static void Tell(IMyPlayer p, string text)
        {
            try { MyVisualScriptLogicProvider.SendChatMessage(text, "AntiCheat", p.IdentityId, "Red"); }
            catch (Exception e) { Log.Warn(e, "GwAntiCheat could not send a chat message."); }
        }

        private void Post(string text)
        {
            var url = Cfg.WebhookUrl;
            if (string.IsNullOrWhiteSpace(url)) return;
            Task.Run(async () =>
            {
                try
                {
                    var body = JsonConvert.SerializeObject(new
                    {
                        username = "Anti-cheat",
                        content = text.Length > 1900 ? text.Substring(0, 1900) : text,
                        allowed_mentions = new { parse = new string[0] }
                    });
                    await Http.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));
                }
                catch { }
            });
        }

        // ---- for !anticheat ----

        public string Status()
        {
            var sb = new StringBuilder();
            sb.Append("GwAntiCheat ").Append(Cfg.Enabled ? "ON" : "OFF")
              .Append(". Jetpack=").Append(Cfg.CheckJetpack ? Cfg.JetpackAction : "off")
              .Append(", Hover=").Append(Cfg.CheckHover ? Cfg.HoverAction : "off")
              .Append(", Speed=").Append(Cfg.CheckSpeed ? Cfg.SpeedAction : "off")
              .Append(", StaffTools=").Append(Cfg.CheckAdminTools ? Cfg.AdminToolsAction : "off")
              .Append(", exempt rank ").Append(Cfg.ExemptRank).Append("+.");
            var strikes = _players.Where(kv => kv.Value.Strikes > 0).Select(kv => kv.Value.Name + " " + kv.Value.Strikes).ToList();
            sb.Append("\nStrikes now: ").Append(strikes.Count == 0 ? "none" : string.Join(", ", strikes));
            lock (_recent)
            {
                sb.Append("\nLast reports:");
                if (_recent.Count == 0) sb.Append(" none");
                foreach (var r in _recent.Skip(Math.Max(0, _recent.Count - 8))) sb.Append("\n").Append(r);
            }
            return sb.ToString();
        }
    }
}
