# Bannerlord Access

Screen-reader accessibility mod for Mount & Blade II: Bannerlord (Windows/Steam), aiming for
full playability for blind and low-vision players. Speech output goes through
[Tolk](https://github.com/dkager/tolk) (NVDA, JAWS, and other screen readers, with SAPI fallback).

Project ground truth — architecture, verified game APIs, decisions, working agreements — lives
in [CLAUDE.md](CLAUDE.md). Read that first.

## Status

Field-verified across the whole early game: menus, Options, every dialog type (including text
input with typed echo), full character creation with complete appearance customization (named
palette colors), campaign map travel by category (towns, villages, parties, hideouts, quest
targets), conversations, settlement menus with a stats-and-people panel, trade with buying,
selling, filters, equipping and spoken item stats, recruitment, party management with troop
upgrades and prisoner recruitment, save screens, the quest journal, the clan screen with
management actions and party roles, the character sheet with perk choices, the encyclopedia as
a fully linked browsable graph with typed search, random map events, bartering, persuasion
odds, path-aware mission 3D navigation with quest markers and tavern seats as targets,
personal combat (letters or numpad), battle orders, the deployment screen's basics, the
scoreboard, and the opt-in Steam achievements switch. The tutorial storyline is completable
blind end to end.

Built and awaiting in-game verification: the map lookup in its latest shape (terrain under
a panned camera, Shift+G as the map click, zoom, the status keys on F1 to F4), the Manage
Troops popup before a hideout assault, the price cues, the F key's nearby-things chooser and the
stand-up fix, Mu Torere as a three-by-three and the other board games, the troop pages' upgrade
rows, encyclopedia bookmarks, the deployment screen's finer controls,
tournaments, and the kingdom screen with elections. The exact list, what to test, and the next
priorities are kept in the "CURRENT STATE" section of [CLAUDE.md](CLAUDE.md).

## Playing

**The complete player guide — every key, the combat system, the training field walkthrough,
and known limitations — lives in [PLAYING.md](PLAYING.md).** That file is the canonical
keymap reference, written to be read with a screen reader.

## Installing as a player (experimental)

A release download unpacks to `BannerlordAccess.Setup.exe` with a `Modules` folder beside
it. The setup program is a small window of buttons (standard Windows controls, so screen
readers read them), and everything it says is also spoken through Tolk and kept in a message
log in the window:

1. **Install or repair the mod**: finds your Steam copy of Bannerlord, copies the mod into
   `Modules\`, keeps Harmony current (a newer Steam Workshop copy wins; a copy bundled with
   the download is used only when none is installed), and places a copy of itself inside the
   module folder.
2. **Make Steam's Play button start the game with the mod**: points Steam's per-game launch
   options for Bannerlord at that copy. Steam reads that setting only when it starts, so the
   program asks, closes Steam gracefully, writes the setting, and starts Steam again, about
   half a minute in all, once. From then on **the Play button in Steam starts the game with
   the mod**: Steam runs the setup program's `play` verb invisibly, which starts
   `Bannerlord.exe` with the same argument line the official launcher would pass, and waits
   for the game so playtime, the overlay and achievements attach as usual. **Use the normal
   launcher again** undoes it. Players who would rather keep Steam open can press **Copy the
   Steam setting to the clipboard** and paste it into Steam's own Launch Options field
   (Library, right-click the game, Properties, General), which applies without a restart.
3. **Check for updates**: asks GitHub for the latest release and, when one is newer than what
   is installed, says so and offers to download and install it on a yes.
4. **Enable Steam achievements** (a checkbox, off by default): the game disables Steam
   achievements whenever any unofficial module is loaded. Checked, the mod skips that one
   check and nothing else; cheat detection stays the game's own. Unofficial, and the player's
   decision. It is written to `Modules\BannerlordAccess\settings.txt` (`EnableAchievements=true`)
   and read when the game starts.

Quiet verbs for scripts: `BannerlordAccess.Setup.exe install`, `check`, `status`.
`tools\package.ps1` builds the download into `dist\` (it fetches BUTR's Harmony release and
needs 7-Zip to bundle it). The update check needs a public release to look at; until the
repository or a releases repository is public it reports that honestly.

## Requirements

- Mount & Blade II: Bannerlord v1.4.8 (Steam). The mod is built against the 1.4.8 reference
  assemblies; v1.4.7 was the development target until August 2026 and has not been retested
  since.
- [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109) from the
  Steam Workshop (the original BUTR Harmony only supports up to game v1.3.9)
- A screen reader (NVDA recommended) — or none: Windows SAPI voice is the fallback
- .NET SDK 8+ to build (the mod itself targets net472; the game hosts Mono)

## Build and test (no game needed)

```powershell
dotnet test          # offline unit tests, no game process required
```

## Deploy to the game

```powershell
powershell -ExecutionPolicy Bypass -File tools\deploy.ps1
```

Builds Release and copies the mod + Tolk binaries into
`<game>\Modules\BannerlordAccess\`. This script is the only thing that ever writes into the
game folder; the canonical source lives in this repo.

## Run

```powershell
powershell -ExecutionPolicy Bypass -File tools\run-bannerlord.ps1
```

Starts Bannerlord with the mod enabled directly — no interaction with the (inaccessible)
launcher UI. Uses the same `/singleplayer _MODULES_*...*_MODULES_` argument format the official
launcher passes to `Bannerlord.exe` (verified against the decompiled v1.4.7 launcher).

### What you should hear at the main menu

1. "Bannerlord Access ready." — the speech pipeline is up.
2. "Main menu" — the narration engine recognized the menu's ViewModel.
3. Press Down/Up: each option speaks, e.g. "Campaign, 1 of 6", "Options, 4 of 6, disabled"
   items say "disabled". Enter activates the focused option.

## Troubleshooting

Everything logs to `<game>\Modules\BannerlordAccess\Logs\BannerlordAccess.log` (fresh file per
session; the previous session is kept as `BannerlordAccess.prev.log`). Silence at the menu →
check the log: speech initialization, Harmony patching, screen attach/detach, every spoken line,
and every travel or engage command are all recorded, and every failure is logged with context.
No log file at all means the module did not load (check the Harmony subscription and the run
script's warnings). If config or save writes fail silently, check the antivirus first: an antivirus
can hold a file that the game wants to save.

## Layout

Start with `docs/CODE-MAP.md`: it says where things live, which file holds which screen family, and how to add a screen.

| Path | What |
|---|---|
| `src/BannerlordAccess/Services` | Speech pipeline, sanitizer, logging, the settings file, pure composers (travel, map lookup, appearance, colors, echo, path guidance, board games, quest wording, trade words) |
| `src/BannerlordAccess/Narration` | Generic engine: descriptors, registry, navigators, coordinator, reflection access, tooltip reader, and the screen catalog as one `KnownScreens.*.cs` file per screen family |
| `src/BannerlordAccess/Hooks` | Harmony patches (movie bind/release, combat input, the opt-in achievement prefixes), the mission behavior, search-field focus, the portrait-lock sentry |
| `src/BannerlordAccess/Abstractions` | Game-data seams and adapters (campaign status, map travel and the map lookup, mission targets, item stats, trade rumors, board games, quest markers, the talk verdict) |
| `src/BannerlordAccess/Input` | Keyboard polling through the input seam (screens, map travel, status keys, the map lookup) |
| `src/BannerlordAccess.Setup` | The player setup program (install, updates, Steam's Play button, the achievements switch); its pure core is tested |
| `tests/` | Offline unit tests — no game process required |
| `libs/tolk` | Vendored Tolk binaries + licenses + provenance |
| `tools/` | deploy / run / package scripts |
