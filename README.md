# Bannerlord Access

Screen-reader accessibility mod for Mount & Blade II: Bannerlord (Windows/Steam), aiming for
full playability for blind and low-vision players. Speech output goes through
[Tolk](https://github.com/dkager/tolk) (NVDA, JAWS, and other screen readers, with SAPI fallback).

Project ground truth — architecture, verified game APIs, decisions, working agreements — lives
in [CLAUDE.md](CLAUDE.md). Read that first.

## Status

Walking skeleton deployed: the initial main menu announces itself and is fully navigable by
keyboard (Up/Down to move, Enter to activate). Awaiting first in-game verification.

## Requirements

- Mount & Blade II: Bannerlord v1.4.7 (Steam)
- [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109) from the
  Steam Workshop (the original BUTR Harmony only supports up to game v1.3.9)
- A screen reader (NVDA recommended) — or none: Windows SAPI voice is the fallback
- .NET SDK 8+ to build (the mod itself targets net472; the game hosts Mono)

## Build and test (no game needed)

```powershell
dotnet test          # 64 offline unit tests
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
