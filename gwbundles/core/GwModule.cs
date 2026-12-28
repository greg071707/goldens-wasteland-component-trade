// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using Torch.API;

namespace GwBundles.Core
{
    // What each old plugin class now inherits instead of TorchPluginBase.
    // It offers the same members the old plugins used (Torch, StoragePath, Init, Update, Dispose),
    // so each plugin's code runs unchanged inside a bundle.
    public abstract class GwModule : IDisposable
    {
        public ITorchBase Torch { get; internal set; }

        // The bundle plugin this module runs inside (for code that registers commands or patches under "its" plugin).
        public global::Torch.API.Plugins.ITorchPlugin Host { get; internal set; }

        // Same folder TorchPluginBase.StoragePath pointed at (the server's Instance folder),
        // so every module keeps reading and writing its old config and state files.
        public string StoragePath { get; internal set; }

        public virtual void Init(ITorchBase torch) { Torch = torch; }
        public virtual void Update() { }
        public virtual void Dispose() { }
    }
}
