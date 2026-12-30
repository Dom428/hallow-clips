# Hallow Clips roadmap

## Done

| Version | What it added |
|---|---|
| **1.0** | Instant replay: Ctrl+Alt+S saves the last 30 s (or your length) as an MP4; records only while a game runs; encoded on the graphics card (NVIDIA, AMD, Intel or Windows); game sound and your mic on separate tracks; clip list with thumbnails; FFmpeg set up with one click and checked |
| **1.1** | Sound locked to the clock over long sessions, FFmpeg stops with the app, Ctrl+Alt+S taken warning, recorder.log; Hallow family link (pipe, --cmd, status.json, Clip saved in Overlay) |
| **1.2** | Trim without re-encoding (keyframe cut), Copy for Discord (under 10 MB, on the clipboard), rename, favourites |
| **1.3** | Record a whole session (Ctrl+Alt+R), HEVC / AV1 when the card can (one-frame test encode), space limit with oldest non-favourites to the Recycle Bin (off by default) |
| **1.4** | Hallow family: save a clip from Hallow Remote, Clip saved in Hallow Overlay, this game's clips on its Hallow Hub page, opt-in Discord post through Hallow Toolkit (status.json with real game names and install folders) |
| **1.5** | One Hallow icon: open / menu / invoke / quit for Hallow Hub's tray menu, Use the Hallow icon (own icon hidden while Hub hosts), balloons through Hub |
| **1.6** | Use the Hallow accent (theme.json, live), crash reports kept on this PC with a notice next start and lastCrash in status; FFmpeg never left running |
| **1.7** | Highlight reel (copy or one GPU re-encode, crossfades, title card), clip titles and thumbnail picker, GIF and 9:16 phone exports |
| **1.8** | Updates itself from GitHub (asks first, SHA-256, never FFmpeg), Ctrl+Alt+P screenshots, Ctrl+Alt+B markers as chapters |
| **1.9** | Game, Discord and other picked apps on their own sound tracks (per-process loopback, Windows 10 2004+), sound tracks chosen for exports |
| **1.10** | Webcam overlay (corner, size), replay buffer in memory (spares the SSD), settings behind a Settings button |
| **1.11** | Steps aside for Discord Clips (discord_clips.exe running and its GPU video encoder busy): pauses the replay buffer and resumes by itself; setting pause / keep both, Record anyway this session (menu, `anyway`), `pausedFor` in status |
| **1.12** | Clip library: search (title, name, game), filters for game, date and favourites, Show more; Select several clips and move them to the Recycle Bin after an in-app question; storage per game with free space; Copy for Discord under 10 / 25 / 50 MB; pipe `storage` and `find` |
| **1.13** | Editor: picture strip on the timeline, frame-exact trim (re-encoded) next to the lossless keyframe trim, cut out a middle part, slow motion (0.5x / 0.25x) or 2x for a part, blur a box (names, chat) - one re-encode on the graphics card, the original stays |
| **1.14** | Light and dark mode: follows Hallow Toolkit's Light / Dark / Same as Windows (theme.json `mode`, live), Settings > Look (Follow Hallow / Light / Dark) for Clips alone; title bar, menus, tooltips and every window; accent text darkened for contrast; pipe `ping` reports `look` |
| **1.15** | Light mode readability fixes: white slider knobs with an accent ring and an accent track, the Hallow family accent fill / text rule (same as Toolkit 5.16), text amber for warnings, open windows re-theme live; dark unchanged |
| **1.16** | Auto highlights from the game's own sound (never the game itself): a kill sound taught once from a clip (Teach the kill sound: strip, click, Listen, where else it's heard), Loud moments as a guess; a marker (named chapter) or a clip saved by itself (close hits share one, at most 20 an hour), Sensitivity. Keep clips 30 / 90 / 365 days to the Recycle Bin (never favourites). status.json lastSave / replaySaved / highlights, pipe mark and highlights, Auto highlights in the Hallow icon menu |
| **1.17** | A cleaner, calmer look matching Hallow Hub 2.28: top bar with Clips / Settings text tabs, one accent button, grouped settings with quiet pills, card-less clip rows with buttons on hover, ghost buttons, slim scroll bars and status bar; light and dark |
| **1.18** | Library: sort (newest, oldest, biggest, longest, name - remembered) with Today / Yesterday / weekday headers; keys in the clip list (arrows, Enter, F, E, D, F2, Del, Ctrl+F; Space / Ctrl+A / Esc in Select); Select can favourite the picked clips or make a highlight reel of them; low disk space warning (status card, after a save, status.json `library.space`); clips whose save was cut short marked Damaged (MP4 box check, never in reels); status.json `library` and `clips[].damaged`; tests\ClipsTests.exe (`build.ps1 -Tests`) |
| **1.19** | Accessibility: `Switches.cs` - `SwitchBox`, `SwitchToggle` and `SwitchRadio` raise Click when a UI Automation client flips them (WPF's own only change `IsChecked`), used wherever Click saves or opens something |
| **1.20** | The Graphite look: neutral black or clean white and rounder corners, a plain header with the open page's name; Clips and Settings are icons at the top right (two pages, so no page bar). No feature change |

## Next
### Gaps vs ShadowPlay / Medal
What NVIDIA ShadowPlay (NVIDIA app), Medal.tv, Outplayed and OBS's replay buffer do that Clips didn't (as of 1.7):
- Updates itself (NVIDIA app, Medal, Outplayed, OBS) - **buildable**: GitHub releases with checksums, like Hallow Hub (1.8)
- Screenshot hotkey (ShadowPlay Alt+F1, Medal, OBS) - **buildable** (1.8)
- Bookmarks / markers while recording (Outplayed, Medal, OBS chapter markers) - **buildable**: MP4 chapters (1.8)
- Separate audio per app, e.g. game and Discord on their own tracks (Medal, OBS application audio capture, ShadowPlay "separate both tracks") - **buildable**: Windows 10 2004+ per-process loopback (1.9)
- Pick the sound tracks when exporting (Medal editor) - **buildable** (1.9)
- Webcam overlay (Medal, OBS, ShadowPlay camera) - **buildable**: FFmpeg DirectShow input (1.10)
- Replay buffer in memory (OBS) - **buildable**: segments handed over pipes instead of files (1.10)
- Search and filter the clip library, delete several clips at once, storage per game (NVIDIA app gallery, Medal library) - **buildable** (1.12)
- Bigger share sizes for Discord (Nitro / boosted servers allow more than 10 MB) - **buildable**: Copy for Discord under 10, 25 or 50 MB (1.12)
- An editor: frame-exact cuts, cut out a middle part, slow motion, blur a name (Medal editor, Outplayed, NVIDIA app) - **buildable**: one FFmpeg graph, re-encoded once (1.13)
- Window-only / game capture instead of the whole screen (OBS game capture) - **not now**: OBS hooks into the game (anti-cheat risk); Windows' own window capture needs a newer FFmpeg filter that isn't tested here
- HDR capture with tone mapping (ShadowPlay, OBS) - **not now**: needs an HDR screen to test; there isn't one here
- Hosted share links, cloud library, social feed (Medal, Outplayed) - **not buildable**: needs a server, accounts and storage
- Upload to YouTube / TikTok (Medal, ShadowPlay) - **not buildable here**: needs a registered app with OAuth secrets; Clips makes the files (Discord copy, phone version) and Hallow Toolkit posts to Discord
- Automatic clips from game events / AI highlights (Outplayed, Medal, ShadowPlay Highlights) - **partly buildable** (1.16): game events need the game to expose them (only CS2, Dota 2) and reading memory or hooking the game is out (anti-cheat), but the game's own **sound** is fair game - a **kill sound you teach once** from a clip is found in the game's sound (band-energy correlation, volume-independent; tested with it under gunfire), with *Loud moments* as an optional guess (left out in 1.12 as the only signal: gunfire and music are loud too). Off by default; a marker or a clip by itself
- Old clips cleaned up by age (NVIDIA app gallery, Medal storage settings) - **buildable**: Keep clips 30 / 90 / 365 days, to the Recycle Bin, never favourites (1.16)
- Live streaming (OBS, ShadowPlay) - **not planned**: a different kind of app
- In-game overlay with performance stats (ShadowPlay Alt+Z) - **covered** by Hallow Overlay
- Light mode (NVIDIA app, Medal and Outplayed follow Windows) - **buildable**: the Hallow family switch in Hallow Toolkit, or Look in Settings (1.14); readability fixes (1.15)
- Sort the library and group it by day (NVIDIA app gallery, Medal library) - **buildable** (1.18)
- Keyboard use of the library (Medal, OBS has none) - **buildable** (1.18)
- Bulk actions on picked clips beyond delete: favourite, make a montage (Medal) - **buildable** (1.18)
- Warn before the disk fills (ShadowPlay stops silently; OBS warns) - **buildable** (1.18); damaged clips after a crash shown as such (1.18). Repairing them isn't possible without the missing index
- Undo for the bin button inside Clips - **not now**: Windows' Recycle Bin restore needs the shell's own verbs, which the tests can't stand in for; Restore from the Recycle Bin works
## Later
- Favourites copied to a NAS / Jellyfin folder by themselves - behind a setting, private (home network) addresses only, Windows' own SMB credentials, never a permanent delete: the same rules as Hallow Torrents' NAS copy
- Auto clips from game events - only a few games (CS2, Dota 2) expose them, and none of the games played here do
