// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
namespace GwConcreteConvert.Game
{
    public class ConvertConfig
    {
        /// Master switch. Off = the plugin changes nothing.
        public bool Enabled = true;
        /// Convert blueprints players load into projectors (the main Xbox path).
        public bool ConvertProjections = true;
        /// Convert grids as they are created on the server: pastes, spawns, hangar/garage restores, world load.
        public bool ConvertNewGrids = true;
        /// After converting a projector blueprint, send the converted copy to every player so their projection
        /// shows the new blocks too (the game otherwise passes the player's original, old-ID copy along).
        public bool ResendProjection = true;
        /// Tell the player in chat when their blueprint was converted.
        public bool TellPlayer = true;
        /// Chat text. {0} = number of blocks.
        public string PlayerMessage = "Your blueprint had {0} old concrete blocks. They were switched to Golden's Building Blocks so you can weld them.";
        /// Write one log line per converted grid.
        public bool LogEachGrid = true;
    }
}
