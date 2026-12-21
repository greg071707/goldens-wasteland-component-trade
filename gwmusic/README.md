# GwMusic: server music without client scripts (Xbox safe)

Every song shows up in every **Sound Block** (list "GW: <song>") with no commands, as soon as the GW Music mod is in the world. Songs live in the **GW Music** data mod (a server can't send sound files to players; Xbox only plays sounds it has downloaded). Players get mod updates automatically when they join. GwMusic decides who hears what, using the game's own scenario music calls.

## Adding songs
Put files in `gw-music-mod/songs/` on the `gwmusic` branch (mp3/ogg/m4a/flac/wav). The file name is the song name in game. GitHub converts them (32 kHz stereo WAV, loudness evened out), builds the mod, and publishes it to mod.io by itself once `MODIO_TOKEN` (secret) and `MODIO_MUSIC_MOD` (variable) are set. Restart the server to load it. Only use music you may share: the mod is public.

## Commands
Players: `!music help`, `!music list`, `!music play <number|name>`, `!music radio` (shuffle all GW songs), `!music normal`
Staff: `!music all <song|radio|normal>`, `!music join <song|radio|off>` (played ~25 s after joining), `!music zone add <name> <radius m> <song|radio>` (area around you), `!music zone remove <name>`, `!music zones`, `!music reload`

Config: `Instance/GwMusic.json` (`JoinTrack`, `JoinDelaySeconds`, `Zones`, `PlayersMayChoose`).
