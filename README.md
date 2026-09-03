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
a fully linked browsable graph with typed search, random map events, path-aware mission 3D
navigation, personal combat (letters or numpad), battle orders, and the scoreboard. The
tutorial storyline is completable blind end to end.

Built and awaiting in-game verification: the kingdom screen with elections, tournaments,
bartering, the battle deployment screen, tavern board games, in-scene quest markers,
encyclopedia bookmarks, and persuasion odds. The exact list, what to test, and the next
priorities are kept in the "CURRENT STATE" section of [CLAUDE.md](CLAUDE.md).

## Playing

**The complete player guide — every key, the combat system, the training field walkthrough,
and known limitations — lives in [PLAYING.md](PLAYING.md).** That file is the canonical
keymap reference, written to be read with a screen reader.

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
| `src/BannerlordAccess/Services` | Speech pipeline, sanitizer, logging, pure composers (travel, appearance, colors, echo, path guidance, board games, quest wording) |
| `src/BannerlordAccess/Narration` | Generic engine: descriptors, registry, navigators, coordinator, reflection access, tooltip reader, and the screen catalog as one `KnownScreens.*.cs` file per screen family |
| `src/BannerlordAccess/Hooks` | Harmony patches (movie bind/release, combat input), the mission behavior, search-field focus, the portrait-lock sentry |
| `src/BannerlordAccess/Abstractions` | Game-data seams and adapters (campaign status, map travel, mission targets, item stats, board games, quest markers) |
| `src/BannerlordAccess/Input` | Keyboard navigation polling (menus, map travel, status keys) |
| `tests/` | Offline unit tests — no game process required |
| `libs/tolk` | Vendored Tolk binaries + licenses + provenance |
| `tools/` | deploy / run scripts |
