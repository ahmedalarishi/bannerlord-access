# Bannerlord Access

Screen-reader accessibility mod for Mount & Blade II: Bannerlord (Windows/Steam), aiming for
full playability for blind and low-vision players. Speech output goes through
[Tolk](https://github.com/dkager/tolk) (NVDA, JAWS, and other screen readers, with SAPI fallback).

Project ground truth — architecture, verified game APIs, decisions, working agreements — lives
in [CLAUDE.md](CLAUDE.md). Read that first.

## Status

Field-verified: main menu, Options (tabbed, typed values), all standard dialogs, full campaign
character creation, campaign map status keys, conversations, settlement/encounter menus, pause
menu, tutorial/objective overlays. Newly deployed: mission 3D navigation (training field) with
degree-based bearings, arrival detection, focused-interactable narration, and an experimental
turn-assist.

## Keymap

| Context | Keys |
|---|---|
| Menus and lists | Up/Down browse (Up past the top re-reads the screen), Enter activate, Space secondary activate |
| Options | Tab/Shift+Tab categories, Left/Right adjust, Space toggle/press, Enter save, Escape discard |
| Conversations | Up/Down browse answers, digits 1-9 choose, Enter/Space continue (game's own) |
| Campaign map & character creation | F6 date/time, F7 gold/party, F8 location, F9 character stats |
| Missions (3D navigation) | `]`/`[` cycle targets, Shift+`]`/`[` switch categories, M repeat bearing (with "aim N degrees up/down"), N face target, arrows turn the view (hold to keep turning, Shift = fine, Ctrl+arrow levels it) |
| Missions (items) | P pick up the nearest item in reach, B wield next carried weapon, Q read wielded weapon and offhand (avoid T and Y — they open the game's chat box; Escape closes it) |
| Missions (combat) | J left swing, L right swing, I overhead, K thrust — tap to swing, hold winds up and release strikes; ranged: hold draws, release fires. H hold to block |
| Overlays | Ctrl+O re-read objectives and hints (note: in missions the bare O also triggers the game's Cheer) |

## Requirements

- Mount & Blade II: Bannerlord v1.4.7 (Steam)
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
session). Silence at the menu → check the log: speech initialization, Harmony patching, and
screen attach/detach are all recorded, and every failure is logged with context. No log file at
all means the module did not load (check Harmony subscription and the run script's warnings).

## Layout

| Path | What |
|---|---|
| `src/BannerlordAccess/Services` | Speech pipeline: Tolk provider, controller, sanitizer, logging |
| `src/BannerlordAccess/Narration` | Generic engine: descriptors, registry, list navigator, coordinator |
| `src/BannerlordAccess/Hooks` | The only Harmony patches (GauntletLayer movie bind/release) |
| `src/BannerlordAccess/Input` | Keyboard navigation polling |
| `tests/` | Offline unit tests — no game process required |
| `libs/tolk` | Vendored Tolk binaries + licenses + provenance |
| `tools/` | deploy / run scripts |
