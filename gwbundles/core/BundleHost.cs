// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using NLog;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Commands;

namespace GwBundles.Core
{
    public sealed class ModuleInfo
    {
        public string Name;            // old plugin name, e.g. "GwStore"
        public string OldFolder;       // old folder in Plugins/, removed when the bundle is installed
        public string OldGuid;         // old manifest GUID
        public string Marker;          // config file/folder in Instance/ that the old plugin made; if present, the server used it
        public string Namespace;       // root namespace of the module's code (used to hide a switched-off module's chat commands)
        public Func<GwModule> Create;
        public string About;
    }

    public sealed class RunningModule
    {
        public ModuleInfo Info;
        public GwModule Module;
        public int StartDelay;         // ticks before its first Update, so jobs don't pile onto one tick
        public bool Failed;
        public string Error;
        public long Ticks;
        public double TotalMs, PeakMs, WindowMs;
        public int Errors;
        public DateTime LastErrorLog = DateTime.MinValue;
    }

    public class BundleConfig
    {
        // Module name -> on/off. Turn a module off here and restart; its old config file is kept.
        public Dictionary<string, bool> Modules = new Dictionary<string, bool>();
        // A module whose Update takes longer than this (ms) is logged as slow.
        public double SlowModuleMs = 8;
    }

    // The single Torch plugin for a bundle. Torch calls Update once per tick; the host
    // calls each module in turn, keeps one module's crash from taking down the others,
    // and times every module so slow ones show up in "!<bundle> status".
    public abstract class BundleHost : TorchPluginBase
    {
        protected static readonly Logger Log = LogManager.GetLogger("GwBundles");

        public abstract string BundleName { get; }
        protected abstract IEnumerable<ModuleInfo> DefineModules();

        public BundleConfig Config = new BundleConfig();
        public readonly List<RunningModule> Modules = new List<RunningModule>();
        public readonly List<ModuleInfo> Known = new List<ModuleInfo>();
        private string _cfgPath;
        private long _tick;
        private bool _lateCommandsPending;
        private readonly Stopwatch _sw = new Stopwatch();

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Known.AddRange(DefineModules());
            _cfgPath = Path.Combine(StoragePath, BundleName + ".json");
            LoadConfig();

            foreach (var info in Known)
            {
                bool oldCopy = OldCopyInstalled(info);
                bool on;
                if (!Config.Modules.TryGetValue(info.Name, out on))
                {
                    // First run with this module: switch it on only if the server already ran the old plugin
                    // (its folder is still in Plugins/, or it left its config in Instance/).
                    on = oldCopy || MarkerExists(info);
                    Config.Modules[info.Name] = on;
                    Log.Info(BundleName + ": first run, " + info.Name + " set " + (on ? "ON (the server already used it)" : "OFF (the server never used it)") + ".");
                }
                if (!on) { Log.Info(BundleName + ": " + info.Name + " is switched off in " + BundleName + ".json."); continue; }
                if (oldCopy)
                {
                    Log.Warn(BundleName + ": the old " + info.Name + " plugin is still in Plugins/" + info.OldFolder +
                             ". The bundle leaves " + info.Name + " to the old copy this run so it doesn't run twice. " +
                             "Delete Plugins/" + info.OldFolder + " and restart; the bundle then runs it with the same config.");
                    continue;
                }
                var rm = new RunningModule { Info = info, StartDelay = (GwShared.TakeSlot() * 7) % 60 };
                try
                {
                    ApplyPatchShims(torch, info);
                    rm.Module = info.Create();
                    rm.Module.StoragePath = StoragePath;
                    rm.Module.Torch = torch;
                    rm.Module.Host = this;
                    rm.Module.Init(torch);
                    Log.Info(BundleName + ": started " + info.Name + ".");
                }
                catch (Exception e)
                {
                    rm.Failed = true; rm.Error = e.Message;
                    Log.Error(e, BundleName + ": " + info.Name + " failed to start. The other modules keep running.");
                }
                Modules.Add(rm);
            }
            SaveConfig();
            Log.Info(BundleName + ": " + Modules.Count(m => !m.Failed) + " of " + Known.Count + " modules running.");
            var sessions = torch.Managers.GetManager<ITorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += (session, state) => { if (state == TorchSessionState.Loaded) { _lateCommandsPending = true; HideOffModuleCommands(session); } };
        }

        private string InstanceDir { get { return StoragePath; } }
        private string PluginsDir { get { return Path.Combine(Path.GetDirectoryName(StoragePath.TrimEnd('\\', '/')) ?? "", "Plugins"); } }

        private bool OldCopyInstalled(ModuleInfo info)
        {
            try
            {
                if (string.IsNullOrEmpty(info.OldFolder)) return false;
                var dir = Path.Combine(PluginsDir, info.OldFolder);
                if (File.Exists(dir + ".zip")) return true;
                // Torch only loads a folder that has a manifest.xml and a dll; an empty leftover folder doesn't count.
                return Directory.Exists(dir) && File.Exists(Path.Combine(dir, "manifest.xml")) && Directory.GetFiles(dir, "*.dll").Length > 0;
            }
            catch { return false; }
        }

        private bool MarkerExists(ModuleInfo info)
        {
            try
            {
                if (string.IsNullOrEmpty(info.Marker)) return false;
                var p = Path.Combine(InstanceDir, info.Marker);
                return File.Exists(p) || Directory.Exists(p);
            }
            catch { return false; }
        }

        public override void Update()
        {
            GwShared.MarkGameThread();
            _tick++;
            if (_lateCommandsPending) { _lateCommandsPending = false; RegisterLateCommands(); }
            for (int i = 0; i < Modules.Count; i++)
            {
                var m = Modules[i];
                if (m.Failed || m.Module == null) continue;
                if (_tick <= m.StartDelay) continue;
                _sw.Restart();
                try { m.Module.Update(); }
                catch (Exception e)
                {
                    m.Errors++;
                    if (DateTime.UtcNow - m.LastErrorLog > TimeSpan.FromMinutes(1))
                    {
                        m.LastErrorLog = DateTime.UtcNow;
                        Log.Error(e, BundleName + ": " + m.Info.Name + " threw in Update (" + m.Errors + " so far). Other modules are not affected.");
                    }
                }
                _sw.Stop();
                double ms = _sw.Elapsed.TotalMilliseconds;
                m.Ticks++; m.TotalMs += ms; m.WindowMs += ms;
                if (ms > m.PeakMs) m.PeakMs = ms;
                if (ms > Config.SlowModuleMs && DateTime.UtcNow - m.LastErrorLog > TimeSpan.FromMinutes(5))
                {
                    m.LastErrorLog = DateTime.UtcNow;
                    Log.Warn(BundleName + ": " + m.Info.Name + " took " + ms.ToString("0.0") + " ms in one tick.");
                }
            }
        }

        private void ApplyPatchShims(ITorchBase torch, ModuleInfo info)
        {
            if (string.IsNullOrEmpty(info.Namespace)) return;
            var shims = GetType().Assembly.GetTypes().Where(t => t.IsClass && t.IsDefined(typeof(GwPatchShimAttribute), false)
                && (t.Namespace ?? "").Split('.')[0] == info.Namespace).ToList();
            if (shims.Count == 0) return;
            var pm = torch.Managers.GetManager<Torch.Managers.PatchManager.PatchManager>();
            if (pm == null) { Log.Error(BundleName + ": no PatchManager; " + info.Name + "'s game patches were not applied."); return; }
            foreach (var t in shims)
            {
                try
                {
                    var m = t.GetMethod("Patch", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                    if (m == null) continue;
                    var ctx = pm.AcquireContext();
                    m.Invoke(null, new object[] { ctx });
                    pm.Commit();
                }
                catch (Exception e) { Log.Error(e, BundleName + ": " + info.Name + " patch " + t.Name + " failed to apply."); }
            }
        }

        // Registers [GwLateCommands] classes (see GwPatchShim.cs) of modules that run. Runs once, on the first tick
        // after the world loaded, so Torch's own command registration is finished.
        private void RegisterLateCommands()
        {
            try
            {
                var cm = Torch.CurrentSession?.Managers.GetManager<CommandManager>();
                if (cm == null || cm.Commands == null) return;
                var running = new HashSet<string>(Modules.Where(m => !m.Failed && m.Module != null).Select(m => m.Info.Namespace));
                foreach (var type in GetType().Assembly.GetTypes())
                {
                    if (!type.IsSubclassOf(typeof(CommandModule)) || type.GetCustomAttributes(typeof(GwLateCommandsAttribute), false).Length == 0) continue;
                    if (!running.Contains((type.Namespace ?? "").Split('.')[0])) continue;
                    foreach (var method in type.GetMethods())
                    {
                        if (method.GetCustomAttributes(typeof(CommandAttribute), false).Length == 0) continue;
                        var command = new Command(this, method);
                        var name = "!" + string.Join(" ", command.Path);
                        if (cm.Commands.AddCommand(command)) { Log.Info(BundleName + ": registered " + name + "."); continue; }
                        CommandTree.CommandNode node;
                        cm.Commands.GetNode(command.Path.ToList(), out node);
                        if (node != null && node.Command == null && node.Name == command.Path.Last())
                        {
                            node.Command = command;
                            Log.Info(BundleName + ": registered " + name + " next to its sub-commands.");
                        }
                        else Log.Warn(BundleName + ": " + name + " is taken by another plugin, left as it is.");
                    }
                }
            }
            catch (Exception e) { Log.Warn(e, BundleName + ": could not register late commands."); }
        }

        // Torch registers the chat commands of every class in the bundle DLL, including modules that are
        // switched off. Take those back out so players don't see commands that do nothing.
        private void HideOffModuleCommands(ITorchSession session)
        {
            try
            {
                var running = new HashSet<string>(Modules.Where(m => !m.Failed && m.Module != null).Select(m => m.Info.Namespace));
                var off = new HashSet<string>(Known.Where(k => !string.IsNullOrEmpty(k.Namespace) && !running.Contains(k.Namespace)).Select(k => k.Namespace));
                if (off.Count == 0) return;
                var cm = session.Managers.GetManager<CommandManager>();
                if (cm == null || cm.Commands == null) return;
                var remove = cm.Commands.WalkTree().Where(n => n.Command != null && n.Command.Module != null && ReferenceEquals(n.Command.Plugin, this)
                    && off.Contains((n.Command.Module.Namespace ?? "").Split('.')[0])).ToList();
                foreach (var n in remove) cm.Commands.DeleteNode(n);
                if (remove.Count > 0) Log.Info(BundleName + ": hid " + remove.Count + " chat commands of switched-off modules.");
            }
            catch (Exception e) { Log.Warn(e, BundleName + ": could not hide commands of switched-off modules (harmless)."); }
        }

        public override void Dispose()
        {
            foreach (var m in Modules)
            {
                if (m.Module == null) continue;
                try { m.Module.Dispose(); }
                catch (Exception e) { Log.Warn(e, BundleName + ": " + m.Info.Name + " failed to shut down cleanly."); }
            }
            base.Dispose();
        }

        public void LoadConfig()
        {
            try
            {
                if (File.Exists(_cfgPath)) Config = JsonConvert.DeserializeObject<BundleConfig>(File.ReadAllText(_cfgPath)) ?? new BundleConfig();
            }
            catch (Exception e) { Log.Error(e, BundleName + ".json could not be read; using defaults this run."); Config = new BundleConfig(); }
            if (Config.Modules == null) Config.Modules = new Dictionary<string, bool>();
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "Could not save " + BundleName + ".json."); }
        }

        public string StatusText()
        {
            var sb = new StringBuilder();
            sb.AppendLine(BundleName + ": " + Modules.Count(m => !m.Failed) + " running, " + Known.Count + " in bundle.");
            foreach (var info in Known)
            {
                var m = Modules.FirstOrDefault(x => x.Info == info);
                if (m == null) { sb.AppendLine("  " + info.Name + ": off"); continue; }
                if (m.Failed) { sb.AppendLine("  " + info.Name + ": FAILED to start (" + m.Error + ")"); continue; }
                double avg = m.Ticks == 0 ? 0 : m.TotalMs / m.Ticks;
                sb.AppendLine("  " + info.Name + ": on, avg " + avg.ToString("0.000") + " ms/tick, peak " + m.PeakMs.ToString("0.0") + " ms" + (m.Errors > 0 ? ", errors " + m.Errors : ""));
            }
            sb.Append("Shared entity scans so far (all GW bundles): " + GwShared.EntityScans);
            return sb.ToString();
        }

        public string SetModule(string name, bool on)
        {
            var info = Known.FirstOrDefault(k => string.Equals(k.Name, name, StringComparison.OrdinalIgnoreCase));
            if (info == null) return "No module called '" + name + "'. Modules: " + string.Join(", ", Known.Select(k => k.Name));
            Config.Modules[info.Name] = on;
            SaveConfig();
            return info.Name + " will be " + (on ? "on" : "off") + " after the next restart.";
        }

        public void ResetPeaks() { foreach (var m in Modules) { m.PeakMs = 0; m.TotalMs = 0; m.Ticks = 0; } }
    }
}
