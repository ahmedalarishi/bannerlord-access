# Building and running from source

For developers and contributors. Players install with the setup program instead: see
"Starting up" in the [README](../README.md).

## What you need

- .NET SDK 8 or newer. The mod itself targets `net472` (the game hosts Mono), and builds
  against BUTR's `Bannerlord.ReferenceAssemblies` packages, so it compiles on a machine
  without the game.
- To run it: Mount and Blade II: Bannerlord v1.5.7 on Steam, and
  [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109) from
  the Steam Workshop (the original BUTR Harmony item only supports game versions up to
  1.3.9). The mod is built against the 1.5.7 reference assemblies since November 2026; this
  build no longer runs on v1.4.8 or earlier.
- A screen reader (NVDA recommended), or none: Windows' SAPI voice is the fallback.

## Build and test

```powershell
dotnet test
```

The tests run offline in a few seconds and need no game process. They include two guards
over the screen catalog: every registration validates itself, and every game member a
registration names is checked against the game's reference assemblies.

## Commits, and comparing them before a push

A piece of work goes into one commit per concern, each one building and passing the tests,
and each message starting with the round's number ("Round 96: ..."), so a round's commits
read as one group. Before pushing, compare them with each other:

```powershell
powershell -ExecutionPolicy Bypass -File tools\compare-commits.ps1
```

With no arguments it reads the commits that are not pushed yet. `-Round 96` reads every
commit of a round instead, and `-Range "HEAD~5..HEAD"` any range. It reports two things and
changes nothing: the files that more than one of the commits change, and every run of four
or more identical added lines that appears in more than one place, in one commit or across
several. A file shared by commits is often right (the player guide gets a few lines from
each feature); a repeated run is the same code or text written twice, and usually wants to
become one. Blank lines, lines with fewer than four letters or digits, and a C# file's
`using` and `namespace` lines are not counted. `-MinLines 6` asks for longer runs.

## Put a build into the game

```powershell
powershell -ExecutionPolicy Bypass -File tools\deploy.ps1
```

Builds Release and copies the mod and the Tolk binaries into
`<game>\Modules\BannerlordAccess\`. It fails on locked files while the game is running. The
source never lives inside the game folder; the game folder is a deploy target only.

## Start the game with the mod

```powershell
powershell -ExecutionPolicy Bypass -File tools\run-bannerlord.ps1
```

Starts Bannerlord directly with the mod enabled, bypassing the game's launcher, which is not
accessible to screen readers. It passes the same `/singleplayer _MODULES_*...*_MODULES_`
argument line the official launcher would, and mirrors a newer Steam Workshop copy of
Harmony into `Modules\` first (the game itself does not look in the Workshop folder).

What you should hear at the main menu:

1. "Bannerlord Access ready.": the speech pipeline is up.
2. "Main menu": the narration engine recognized the menu.
3. Down and Up: each option speaks, for example "Campaign, 1 of 6"; disabled ones say so.
   Enter activates.

## Logs and troubleshooting

Everything logs to `<game>\Modules\BannerlordAccess\Logs\BannerlordAccess.log`, a fresh file
per session; the previous session is kept as `BannerlordAccess.prev.log`. Speech
initialization, Harmony patching, every screen attaching and detaching, every spoken line and
every failure are recorded. Silence at the menu: read the log. No log file at all: the module
did not load (check the Harmony subscription and the run script's warnings). If the game's
own settings or saves fail to write, check the antivirus first:
it can hold a file that the game wants to save.

## The setup program and a release

`src\BannerlordAccess.Setup` builds `BannerlordAccess.Setup.exe`, the player's installer: one
file with the speech libraries inside it. Opened by hand it is a window of buttons. Steam's
Play button runs it with the `play` verb, which shows nothing and starts the game with the
mod. For scripts it has quiet verbs:

```powershell
BannerlordAccess.Setup.exe status
BannerlordAccess.Setup.exe install
BannerlordAccess.Setup.exe check
BannerlordAccess.Setup.exe update
BannerlordAccess.Setup.exe achievements on
```

`install` uses an unpacked mod package beside the program when there is one; otherwise it
downloads the latest release, which is also what a repair is. With no release to fetch, a
mod that is already installed is checked in place. `--feed <address>` after a verb points the release lookup
somewhere else: another web address, or a release description file in a folder on this
computer, whose downloads may be files there too. That is how a release is checked before
it is published.

A release has two files, built into `dist\` by:

```powershell
powershell -ExecutionPolicy Bypass -File tools\package.ps1
```

- `BannerlordAccess.Setup.exe`, under the same name in every release, so the address
  `https://github.com/ahmedalarishi/bannerlord-access/releases/latest/download/BannerlordAccess.Setup.exe`
  always fetches the newest. The README's download link is that address.
- `BannerlordAccess-v<version>.zip`, the mod's package: `Modules\BannerlordAccess`, and
  `Modules\Bannerlord.Harmony` when the script could fetch BUTR's Harmony release (it needs
  7-Zip to unpack it; `-SkipHarmony` leaves it out). The setup program uses a bundled
  Harmony only when none is installed.

Publishing is then one command, with the version from `_Module\SubModule.xml` as the tag:

```powershell
gh release create v0.1.0 dist\BannerlordAccess.Setup.exe dist\BannerlordAccess-v0.1.0.zip --title "Bannerlord Access 0.1.0"
```

The setup program's update check and its install-by-download read the latest release of this
repository, which works once the repository is public.

## Layout

Start with [the code map](CODE-MAP.md): it says where things live, which file holds which
screen family, and how to add a screen. In outline:

- `src/BannerlordAccess/Services`: the speech pipeline, the sanitizer, logging, the settings
  file, and the pure composers that turn game facts into sentences.
- `src/BannerlordAccess/Narration`: the generic engine (descriptors, registry, navigators,
  the coordinator, reflection access) and the screen catalog, one `KnownScreens.*.cs` file
  per screen family.
- `src/BannerlordAccess/Hooks`: the Harmony patches, the mission behavior, and the other
  code that needs the running game.
- `src/BannerlordAccess/Abstractions`: the seams over the game (interfaces, adapters, and
  the fakes' counterparts).
- `src/BannerlordAccess/Input`: the key tables, all running under the tests.
- `src/BannerlordAccess.Setup`: the setup program; its pure core is tested.
- `tests/`: the offline tests.
- `libs/tolk`: the bundled Tolk binaries with their licenses and where they came from.
- `tools/`: the deploy, run and package scripts.
