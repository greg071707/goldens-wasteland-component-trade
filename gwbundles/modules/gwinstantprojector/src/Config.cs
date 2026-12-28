// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Xml.Serialization;

namespace GwInstantProjector
{
    // Saved as Instance/GwInstantProjector.cfg (XML). Edit it with the server stopped, or use !print reload.
    [Serializable]
    public class GwInstantProjectorConfig
    {
        // Master switch. false = no new prints start (running ones stop).
        public bool Enabled { get; set; } = true;

        // Players start/stop prints with a button panel button named "Weld" / "Stop weld" / "Weld status".
        public bool AllowButtons { get; set; } = true;

        // Players can also type !print near a projector.
        public bool AllowChatCommand { get; set; } = true;

        // !print without a name picks the nearest usable projector within this many metres of the player.
        public double CommandRangeMeters { get; set; } = 50;

        // Print speed: seconds per block. A block that fills several cubes costs more when ScaleBySize is on.
        public double SecondsPerBlockLarge { get; set; } = 0.5;
        public double SecondsPerBlockSmall { get; set; } = 0.2;
        public bool ScaleBySize { get; set; } = true;
        public double MaxSizeScale { get; set; } = 8;

        // A block is only placed when ALL its components are in storage, so the print never leaves half-built frames.
        // false = place and weld what it can, finish later when components arrive.
        public bool WaitForAllComponents { get; set; } = true;

        // Take components from grids docked by connector too (true), or only from the projector's grid and its
        // rotor/piston/hinge subgrids (false).
        public bool UseDockedGridStorage { get; set; } = true;

        // Weld up blocks that already exist but are not finished or are damaged (finishes rotor heads made by
        // Multigrid Projector, and repairs damaged blocks of the blueprint).
        public bool FinishAndRepairBlocks { get; set; } = true;

        // Stop a print after this many seconds without placing or welding anything (waiting for components etc.).
        public int IdleStopSeconds { get; set; } = 600;

        // Tell the player what is missing at most this often while a print waits.
        public int WaitingMessageSeconds { get; set; } = 60;

        // Limits so a busy server never stalls.
        public int MaxJobs { get; set; } = 10;
        public int MaxJobsPerPlayer { get; set; } = 2;
        public int MaxBlockActionsPerTick { get; set; } = 6;
        public int ChecksPerTickPerJob { get; set; } = 60;

        // Count the full PCU of a block against the owner's limit before placing it (vanilla welders only count
        // the construction stage). true keeps players honest about their PCU.
        public bool CheckFullPcu { get; set; } = true;

        // Use Multigrid Projector (GW build or upstream) for multi-grid blueprints when it is installed.
        public bool UseMultigridProjector { get; set; } = true;

        [XmlIgnore]
        public static readonly string FileName = "GwInstantProjector.cfg";
    }
}
