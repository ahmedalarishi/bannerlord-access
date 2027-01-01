# Bannerlord Access

Bannerlord Access is a screen reader mod for Mount and Blade II: Bannerlord on Windows and Steam.
It makes the game playable without sight: it reads you what is on the screen, and you play from
the keyboard. It speaks through a screen reader, tested with NVDA, and with a Windows voice when
none is running.

**There is no version to download yet**, and no date is set for the first one. To hear when it is
out, choose Watch at the top of this page, then Custom, then Releases. Until then the mod can be
built from this repository: [Building and running from source](docs/BUILDING.md).

## What it does

- Menus, options, dialogs, typing, saving and loading.
- Your character: creating it, your looks row by row, and later its skills and perks.
- Walking: the way to whatever you choose, along paths that can really be walked, and what the
  people around you are doing.
- The campaign map: travel to towns, castles, villages, parties, hideouts and quest targets, look
  at the land, and hear who comes into sight.
- Towns and people: recruiting, trade with prices, bartering, the smithy, talking, board games,
  tournaments.
- Battles and sieges: your formations, orders, your own fighting, the scoreboard.
- Your party, your clan, your kingdom, your quests, and the encyclopedia with a search.
- Sounds on headphones: where your path leads, what is around you, and who is near.
- The mod's own options: the sounds, what is announced, and your own keys.

What does not work yet is in the guide, under
[What is not done yet](PLAYING.md#what-is-not-done-yet). What is built and still waits for its
first check in the game is a list of its own:
[what awaits a test in the game](docs/FIELD-TESTS.md).

## The player guide

[The player guide](PLAYING.md) goes the way the game goes, from your first hour to your own
kingdom. At its end stands every key, by where you are.

## Starting up

The first version's download link will stand here. The download is one small program that installs
the mod. The guide has the steps, under [Setup](PLAYING.md#setup). What you need:

- Mount and Blade II: Bannerlord, version 1.5.7, on Steam, with Windows 10 or 11.
- [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109) from the
  Steam Workshop, a library that the mod needs.
- A screen reader. The mod is tested with NVDA, and it should also reach JAWS and ZoomText. With
  Narrator, or with none, it speaks with a Windows voice.

## Reporting a problem

Open [an issue](https://github.com/ahmedalarishi/bannerlord-access/issues) and say:

- where you were in the game, and which key you pressed;
- what you heard, and what you expected to hear;
- the mod's version: the line of its log that has "Build:" in it.

The log holds every line the mod spoke, and often shows the fault by itself. The guide says where
it lies, under [Troubleshooting](PLAYING.md#troubleshooting). Everybody can read an issue, so look
through the log before you attach it.

## Helping, and the code

You can help without programming: play with a screen reader and report what was said, or describe
what a sighted player sees where the mod says nothing.

For the code, begin with the build guide and the code map:

- [Building and running from source](docs/BUILDING.md). The tests need no game.
- [The code map](docs/CODE-MAP.md): the one idea behind the code, and how to add a screen.
- [The working rules](CLAUDE.md), written for the AI assistant that the project is built with: its
  principles, who decides what, and how work is checked.
- [Where things stand](docs/STATUS.md), [what could be built](docs/BACKLOG.md) and
  [what was decided](docs/DECISIONS.md).
- [The history](docs/history/README.md): a record of each round of work. When a round is finished,
  its commits arrive in this repository together.

A change to the code can be offered as a pull request. It brings a test that failed before the
change, `dotnet test` passes, and the player hears what a sighted player sees, in the game's own
words. The working rules hold for it too. It goes in as a commit of a round that names you as
co-author, and not by GitHub's merge button. The pull request is then closed with a line that
names the commit.

## Credits

- [Civ V Access](https://github.com/rashadnaqeeb/Civ-V-Access), for Civilization V, showed what a
  mod like this can be. Several of this project's rules come from it, and rows, values and tabs
  move as they do there.
- [Civilization VI Accessibility Integration](https://github.com/flat-arther/Civ-VI-Accessibility-Integration),
  for Civilization VI: a screen reader mod for another large strategy game.
- [darkvision-wotr](https://github.com/bradjrenshaw/darkvision-wotr), for Pathfinder: Wrath of the
  Righteous: its players tuned a head model by ear, and one of the ways in which this mod places a
  sound on headphones is built after it.
- [grimdark](https://github.com/ahicks92/grimdark), for Grim Dawn: from it comes the idea that a
  sound falls silent by itself when the game stops.
- [Tolk](https://github.com/dkager/tolk) by Davy Kager carries the speech to the screen reader.
- [OpenAL Soft](https://github.com/kcat/openal-soft) by Chris Robinson and its contributors mixes
  the sounds and places them around you.
- [Harmony](https://github.com/pardeike/Harmony) by Andreas Pardeike lets the mod attach to the
  game. [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109)
  rebuilds the module by [BUTR](https://github.com/BUTR/Bannerlord.Harmony) for newer versions of
  the game.
- [Terraria Access](https://github.com/ChipsAhoiMcCoy/TerrariaAccess), for Terraria: the code of
  this mod is laid out after it, in layers that can be tested without the game.

## License

Bannerlord Access is free software under the [MIT license](LICENSE): use it, change it and share
it, as long as the copyright line and the license text stay with it. The libraries that come with
it keep their own licenses: [Third-party notices](THIRD-PARTY-NOTICES.md).

Mount and Blade II: Bannerlord is made by TaleWorlds Entertainment. This project is not affiliated
with them.
