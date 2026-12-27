# Bannerlord Access

Bannerlord Access is a screen reader accessibility mod for Mount and Blade II: Bannerlord on
Windows and Steam. It makes the game playable without sight: menus, the campaign map, towns,
conversations, trading, the clan and kingdom screens, and battles are spoken through NVDA, JAWS
or another screen reader, and through Windows' own voice when no screen reader is running.
Everything is driven from the keyboard.

**There is no version to download yet.** The mod is being built and played, and no date is
set for its first version. To hear when it is out, choose Watch at the top of this page on
GitHub, then Custom, then the releases. Until then the mod can be built from this repository:
[Building and running from source](docs/BUILDING.md).

Where to go from here:

- What the mod does: read on, or open [the player guide](PLAYING.md).
- Something was not spoken, or was wrong: [Reporting a problem](#reporting-a-problem).
- To look inside or to help: [For developers and contributors](#for-developers-and-contributors).

## What the mod covers today

- Menus, options, every dialog, typing with spoken echo, saving and loading.
- Character creation, including the whole appearance screen with named colors.
- The campaign map: travel to towns, villages, parties, hideouts and quest targets by
  keyboard, a spoken look at the land under the camera, and the party's status.
- Settlements: menus, a panel of the settlement's numbers and people, recruitment, trading
  with prices, item details, equipping, and bartering.
- People and scenes: walking guidance along the game's own paths, what the people around you
  are doing, talking, sitting, doors, horses, tavern board games, tournaments.
- Management: the party, clan, kingdom and character screens, the quest journal, and the
  encyclopedia with typed search.
- Battles: deployment, the order panel with a card for each formation, personal combat on
  letters or the number pad, the scoreboard.
- Sound on headphones: a path beacon that plays where your path leads, a sweep that plays
  what is around you on a key, pulses that keep saying who is near you, and a hearing quiz
  to check that directions can be told by ear.
- The mod's own options screen, on Ctrl plus F11 anywhere in the game.

## Playing

[The player guide](PLAYING.md) is the manual. It goes the way the game goes: your first
hour, the menus, creating your character, then walking, fighting, the campaign map, towns,
war and your people. Settings and help come after that, and at its end stands every key, by
where you are in the game. It is written to be read with a screen reader, by headings.
What is built and still waits for its first check in the game is a list of its own:
[what awaits a test in the game](docs/FIELD-TESTS.md).

## Starting up, once a version is out

Its download link will stand here. The installer is one small program,
`BannerlordAccess.Setup.exe`. Run it from wherever you saved it. It is a window of ordinary
buttons that a screen reader reads: Tab moves between them, Enter presses one, and
everything the program says is spoken and kept in a message box you can Tab to.

1. Press "Install or repair the mod". The program finds your Steam copy of Bannerlord,
   downloads the mod and puts it in place. It also checks Harmony, a library the mod needs:
   it installs or updates it, or tells you the one step to take in the Steam Workshop. The
   item to choose there is
   [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109).
2. Press "Make Steam's Play button start the game with the mod". Steam closes and opens again
   by itself, once, which takes about half a minute.
3. Press Play in Steam. You hear "Starting Bannerlord with Bannerlord Access.", then
   "Bannerlord Access ready." and "Main menu".

What you need:

- Mount and Blade II: Bannerlord, version 1.5.7, on Steam.
- Windows 10 or 11.
- A screen reader such as NVDA, or none: the mod then speaks with a Windows voice.

Good to know:

- Windows may ask before running a program it does not know yet ("Windows protected your
  PC"). Choose "More info", then "Run anyway".
- An antivirus program may hold the download for a short while. The installer waits and
  tries again by itself, and says so.
- "Check for updates" in the same window finds newer versions later and installs them on a
  Yes. "Use the normal launcher again" undoes the Steam change.

## Reporting a problem

Open [an issue](https://github.com/ahmedalarishi/bannerlord-access/issues). What helps most:

- where you were in the game, and which key you pressed;
- what you heard, and what you expected to hear;
- the mod's version: the line of its log that begins with "Build:".

The log holds every line the mod spoke, and often shows the fault by itself. The player guide
says under [Troubleshooting](PLAYING.md#troubleshooting) where it lies and what it holds.
Everybody can read an issue, so look through the log before you attach it.

## For developers and contributors

The documentation, and what each part is for:

- [Building and running from source](docs/BUILDING.md): what to install, how to build and
  test (the tests need no game), how to put a build into the game and start it, how a
  release is packaged, and where the log files are.
- [The code map](docs/CODE-MAP.md): the one idea behind the code, the folders in a line
  each, how to add a screen, and where to look for common problems. Start here before
  reading code.
- [The game's keys](docs/KEYS.md): what the game itself does with each key, by where the
  player is, and the keys that looked free and were not.
- [The sound engine](docs/SOUND-ENGINE.md): the plan for the sound cues as it stands.
- [Combat timing](docs/COMBAT-TIMING.md): what the game's code and files say about an
  attack's stages and speed, the game's own rule for who is attacking the player, and
  how the times that cannot be read are measured. Groundwork for sounds that warn of an
  attack.
- [The troop deployment](docs/DEPLOYMENT.md): what the game has for placing troops and engines
  before a battle, and a proposal for a mode of the mod's. Groundwork.
- [Siege engines](docs/SIEGE-ENGINES.md): what the game has for choosing them on the map,
  and how the mod's list of them works. Its part for the campaign map.
- [Where things stand](docs/STATUS.md), [what could be built](docs/BACKLOG.md), with
  [its part for the screens](docs/BACKLOG-SCREENS.md) and
  [for the languages](docs/BACKLOG-LANGUAGES.md), [the decisions](docs/DECISIONS.md):
  what has been ruled, with [its part for the game's screens](docs/DECISIONS-SCREENS.md)
  and [its part for the keys](docs/DECISIONS-KEYS.md), and
  [what was decided against](docs/DECIDED-AGAINST.md): what was measured or tried and
  dropped, one line each.
- [The project's history](docs/history/README.md): one record for each round of work, with
  what was verified against the game's own code and why each decision was made.
- [CLAUDE.md](CLAUDE.md): the standing instructions for the AI assistant the project is
  built with. They are the project's working rules: its principles, who decides what, and
  how work is checked.
- [What awaits a test in the game](docs/FIELD-TESTS.md): the parts that are built and not
  yet checked in the game, ordered by where a player is, each with what to do and the
  words to expect.
- [The speech library's notes](libs/tolk/README.md): where the bundled Tolk files come from,
  and their licenses.
- [The sound library's notes](libs/openal/README.md): where the bundled OpenAL Soft file
  comes from, what was checked before it was first loaded, and its licenses.
- [Third-party notices](THIRD-PARTY-NOTICES.md): everything in a release that was made
  by others, each with its license and where its source is.

How it works, in short: the game's screens are built on view models that announce their own
changes. Two small patches see every view model the game binds to a screen, a catalog says
how each kind of screen speaks, and one engine turns key presses into speech for all of them.
A new screen is an entry in the catalog, not new machinery. Everything is read from the game
at the moment it is spoken; nothing is cached.

How the work goes: in numbered rounds. When a round is finished, its commits arrive here
together, each with its own date, and the round's record with them.

Contributions that need no programming are welcome: testing with a screen reader and
reporting what was said, or describing what a sighted player sees where the mod says nothing.

A change to the code can be offered as a pull request. It comes with a test that failed
before the change, `dotnet test` passes, and what the player hears is what a sighted player
sees, in the game's own words. The principles in [CLAUDE.md](CLAUDE.md) hold for it too.

## Credits

- [Tolk](https://github.com/dkager/tolk) by Davy Kager carries the speech to NVDA, JAWS and
  other screen readers.
- [OpenAL Soft](https://github.com/kcat/openal-soft) by Chris Robinson and its
  contributors mixes the sound cues and places them around the listener.
- [Harmony](https://github.com/pardeike/Harmony) by Andreas Pardeike lets the mod attach to
  the game. The build to use is
  [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109) from the
  Steam Workshop, which rebuilds the module by
  [BUTR](https://github.com/BUTR/Bannerlord.Harmony) for newer versions of the game.
- [Civ V Access](https://github.com/rashadnaqeeb/Civ-V-Access) and
  [Terraria Access](https://github.com/ChipsAhoiMcCoy/TerrariaAccess) showed what a mod like
  this can be, and several of this project's rules come from them.
- [darkvision-wotr](https://github.com/bradjrenshaw/darkvision-wotr), the accessibility mod for
  Pathfinder: Wrath of the Righteous: its players tuned a head model by ear, and one of the
  ways in which this mod places a sound on headphones is built after it.
- [grimdark](https://github.com/ahicks92/grimdark), a screen reader mod for Grim Dawn: from it
  comes the idea that a sound falls silent by itself when the game stops.
- Mount and Blade II: Bannerlord is made by TaleWorlds Entertainment. This project is not
  affiliated with them.

## License

Bannerlord Access is free software under the [MIT license](LICENSE): use it, change it and
share it, for any purpose. The one condition is that the copyright line and the license
text stay with copies.

The few libraries it is distributed with keep their own licenses. They are listed, each
with its license and its source, in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
