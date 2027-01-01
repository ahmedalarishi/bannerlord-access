# Building and running from source

For developers and contributors. Players install with the setup program instead: the player
guide has the steps, under [Setup](../PLAYING.md#setup).

Two parts of this guide have a page of their own:

- `docs/BUILDING-PRIVACY.md`: looking for private things before a push or a release. A new
  clone has no scan before a push until one file is copied; that page says which.
- `docs/BUILDING-RELEASE.md`: the setup program and a release.

## What you need

- .NET SDK 8 or newer. The mod itself targets `net472` (the game runs it on the .NET
  Framework's runtime), and builds
  against BUTR's `Bannerlord.ReferenceAssemblies` packages, so it compiles on a machine
  without the game.
- To run it: Mount and Blade II: Bannerlord v1.5.7 on Steam, and
  [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109) from
  the Steam Workshop (the original BUTR Harmony item only supports game versions up to
  1.3.9). The mod is built against the 1.5.7 reference assemblies since November 2026; this
  build no longer runs on v1.4.8 or earlier.
- A screen reader (NVDA recommended), or none: Windows' SAPI voice is the fallback.
- Python 3, for the developer tools in `tools/dev`, which the tests also run, and for the second check of a
  scrubbed copy. Building and deploying do not need it.
- To read the game's own code: `ilspycmd` 9.1.0.7988 as a .NET tool. Where only a newer
  .NET runtime is installed, start it with `DOTNET_ROLL_FORWARD=LatestMajor`. The 10.x
  packages of the tool did not install when they were tried in July 2026.
- To publish a release: GitHub's command line tool `gh`, signed in.

## Build and test

```powershell
dotnet test
```

The tests run offline in under a minute and need no game process. What keeps a run that
short is set in `tests/BannerlordAccess.Tests/tests.runsettings`. A guard,
`ProgramsOfARunTests`, holds how many programs the tests and their scripts start, because each
start costs time, and names what grew. Two more guard the screen catalog: every registration
validates itself, and every game member a registration names is checked against the game's
reference assemblies.

The mod's translations are held once more to the game's own text engine, which no test
loads: `tools\check-translations.ps1`. It needs the game, builds the mod, and prints what a
player would hear wrongly in each language; `docs/TRANSLATION.md` says what it checks.

## Commits, and comparing them before a push

A piece of work goes into one commit per concern, each one building and passing the tests,
and each message starting with the round's number ("Round 96: ..."), so a round's commits
read as one group. Before pushing, compare them with each other:

```powershell
powershell -ExecutionPolicy Bypass -File tools\compare-commits.ps1 -Round 96
```

`-Round 96` reads every commit of a round, by its subject. `-Range "HEAD~5..HEAD"` reads a
range, and `-Commits` the ones that are named one by one. The script for all three checks,
below, hands it those that a push would send. It reports two things and changes nothing: the
files that more than one of the commits change, and every run of four
or more identical added lines that appears in more than one place, in one commit or across
several. A file shared by commits is often right (the player guide gets a few lines from
each feature); a repeated run is the same code or text written twice, and usually wants to
become one. Blank lines, lines with fewer than four letters or digits, and a C# file's
`using` and `namespace` lines are not counted. `-MinLines 6` asks for longer runs.

### How the history reads, and when the practice changed

The history has three periods. Commits are named here by their subject line and date, not
by their id, because an id changes if the history is ever rewritten and a subject does not.

- **July and August 2026**: one commit per piece of work, with a plain subject ("Tooltips
  fall: BasicTooltipViewModel is readable after all"). The first commit is "Scaffold
  solution: net472 mod + offline test project" (2026-07-15).
- **One commit per round, from "Round 59: ..." (2026-09-01)**: a subject that begins
  "Round N:" and lists everything the round did. A handful of commits in between carry no
  number: documentation sweeps and research notes, named as such. The last commit of this
  kind is "Round 94: activity words in place of
  "busy", F on the latest choice, one line per board move, menus without "Menu""
  (2026-11-26). To read such a commit, read its round's section in the record under
  `docs/history/0001-0112`: the section is the commit's table of contents.
- **One commit per concern, since round 95** (2026-11-26): the change of practice. The
  first commit of this kind is "Round 95: people at a plain spot read "standing",
  partners and seat kinds are named". Every commit still begins "Round N:", so
  `git log --grep="^Round 95:"` lists a round as one group, and the round's last commit
  is always the round's record. Up to round 112 that record was a section of `CLAUDE.md`,
  which is kept under `docs/history/0001-0112`; since round 113 it is a file of its own
  under `docs/history`.

What was added to the routine afterwards: comparing a round's commits before the push
(round 96), and the privacy scan before the push (round 97, `docs/BUILDING-PRIVACY.md`).

Two more things explain what the history shows:

- The six refactor rounds (71 to 76, September 2026) were each made on a branch named
  `refactor/<topic>`, checked in the game, and then merged without a merge commit. They
  appear as ordinary commits in a row; the branches were deleted afterwards. Structural
  refactors still go that way. Since round 125 such a branch is also pushed as a backup,
  once it has passed the three checks; `main` is not touched until the check in the game.
- Nearly every commit carries a co-author line for Claude: the project is written in
  sessions with Claude Code, and the line says which model wrote with the author.

## Developer tools in `tools/dev`

Small tools that earned their place over many rounds. They need Python 3 and nothing but
its standard library, and each prints its usage when it is started without arguments.
The tests run each of them the way a person does (`DevToolsTests`), so a script that
stopped working is found by `dotnet test`, and the tests need Python 3 too.

- `check-each-commit.py <scratch folder> <commit> ...` builds and tests each commit by
  itself, in a clone of its own that shares the repository's objects. A commit that only
  works together with the next one is found here, before the push. Two commits are checked
  side by side; `--at-once 3` in front of the folder makes it three, and `--at-once 1` takes
  one after another. Each line says how long that commit's build and tests took: in round
  178 about a minute, one after another, and a minute and a half for two side by side. A
  commit passes only where its tests have a result, no result says "Failed!", and the run
  ends with 0. Where a commit does not pass, the tool names the tests that failed and keeps
  the run's whole output, so a test that fails only now and then can be found. The clones are
  called `c1`, `c2` and so on, and one that cannot be removed is named. Where something in
  the scratch folder has such a name already, it stays, and nothing is checked. The tool ends
  with 1 when any commit did not pass.
- `checks-before-push.py <scratch folder>` runs the three checks before a push, one after
  another: each commit that the push sends is built and tested by itself with the tool
  above, those commits are compared by `tools/compare-commits.ps1`, and
  `tools/privacy-scan.ps1` looks for private things. The push is the one that `git push`
  makes from here, or with `--to origin main` the one of `git push origin main`. Git itself
  says where it goes and what the remote's branch has, at a push that only pretends: a side
  branch at the same remote can hold the commits already, and another remote none of them.
  What each check printed stands under
  its heading, and a closing list says how each ended. It ends with 0 only when every commit
  passed, the comparison had something to compare, and the scan ended with nothing open, in
  any of its classes.
  It refuses to begin where the push itself would not be scanned.
  The comparison has no pass or fail and is still to be read.
  Nothing is pushed. `--at-once 1` is handed on to the first check, and `--round 169` makes
  the comparison take all commits of that round, also those that the remote has. It looks for
  them in the history of what is checked out. A commit of another round is then left out, and
  the closing list says how many of the push's are. Where all of them are, no check runs.
- `list-files.py <folder>` lists the source files of a folder, each with what it says it
  is: the opening of the comment above the type the file is named after. No list of
  files is kept by hand anywhere.
- `field-tests-by-round.py <folder>` lists the short names of what awaits a test in the
  game, by the round that last touched each, the newest round first, and counts them. The
  folder is `docs`. The status counts those items and keeps no list of them.
- `stage-by-hunk.py <plan file> plan` or `commit` makes one commit per concern out of a
  working folder, also where one file carries two concerns: that file's changes are staged
  piece by piece. Check the result with the tool above.
- `break-on-purpose.py <clone> <breaks file>` breaks each new rule once and requires its
  tests to fail. It works only in a scratch clone, and it refuses
  the repository it lives in: a run that is cut off must not leave a broken rule in the
  real source. It refuses a clone whose files are not as its last commit has them, since
  such a run can have left its break there, and a break whose file does not lie in the clone
  or is not known to git. The tests of all breaks run first with nothing broken, and where
  they fail then, no break is run: each would look caught. Ctrl+C ends the run: no further
  break is begun, and those that run put their files back first. Each line says how long that
  break's build and its tests took. In round 115
  a break took 7 to 11 seconds, of which the build was a fifth to a half. A line says
  "caught by" with the tests that failed, NOT CAUGHT where they all passed, NO TEST RAN
  where the filter named none, NOT CLEAR where the tests' result and the end of the run do not
  agree, DID NOT BUILD with the build's error, and NOT APPLIED where
  the text to change does not stand in its file exactly once. With `--at-once 3` in front of
  the clone, three breaks run side by side: one in the clone, and each other in a fresh copy
  that the tool makes beside the clone from its last commit, builds once and removes again.
  Where something has a copy's name already, as `<clone>.copy2`, it stays, and no break is run.
  In round 169, 22 breaks took 638 seconds one after another and 419 seconds three side by side, the making of the copies included, while other work ran on the machine. Each break by itself took longer side by side, and the machine held up to 3.6 GB more than before the run.
- `fresh_clone.py` is a part of the two tools that make clones, the check of each commit and
  the breaks, and is not started by itself: how a clone of one commit is made and removed
  stands there once.
- `compare-speech.py <folder before> <folder after>` compares all that the tests said in two
  runs. A run writes its record into the new folder that the variable
  `BANNERLORDACCESS_SPEECH_RECORD` names with its whole path. It stands before and after a
  change that must not alter what is said: passing tests do not prove that, since many read
  only the last line. Two runs of the same code have to be equal before a difference counts.
  It does not see the order between two stand-ins of one test, and it takes two runs that
  ended early at the same place for equal: hold the number of tests that passed against the
  number you expect.
- `test-times.py <file.trx>` says where a test run's time goes, by class and by test.
- `coverage-summary.py <file.cobertura.xml>` says which lines the tests ran, by folder and
  by file. It is a map of where tests have never been, not a target.
- `game-key-reads.py <decompiled folder> <list file>` lists every read of a game key or a
  hot key in the game's decompiled libraries, one line each with its file and line. The
  list holds lines of the game's code, so it goes into the scratch folder, never into the
  repository. It is the start of the table of what the game reads in each place.
- `unknown-screens.py <decompiled folder> <the mod's source folder> <list file>` lists every
  screen that the game's decompiled libraries load, first the ones that the mod's source
  does not name. Those are gone through by hand: many are marks that no player misses. Round
  159 found four silent screens of the campaign with it.
- `game-texts.py <the mod's source folder> <the game's Modules folder> <language>` looks up
  every text of the game's that the mod names by its id, in the files of one language of the
  game's, such as DE. Those that are not there come first. No test can do it: the texts are
  in the game's folder alone.
- `game-api-diff/` is for a game update. A small C# program writes every type and member
  of a set of the game's reference assemblies into text files, one line a member.
  `analyze.py` compares two such dumps and looks every removed or changed name up among the
  text literals of the mod's source. Its report names the first places and says how many
  more there are. `resolve.py` checks dotted member paths against a dump: what is missing
  has `!!` in front, and it then ends with 1. Round 88 used them for the update to v1.5.7.

## Put a build into the game

```powershell
powershell -ExecutionPolicy Bypass -File tools\deploy.ps1
```

Builds Release and copies the mod and the Tolk binaries into
`<game>\Modules\BannerlordAccess\`. No folder is written into the scripts: this one and
`run-bannerlord.ps1` find the game through Steam's own records (`tools\Find-Bannerlord.ps1`),
and `-GameDir <folder>` names it where Steam cannot. It fails on locked files while the game is running. The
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

### The smoke start: checking a deployed build without playing

```powershell
powershell -ExecutionPolicy Bypass -File tools\smoke-start.ps1
```

Starts the game with the mod, waits until the mod's log says "Main menu", prints how many
warnings and errors the log holds, and closes the game. Exit code 0 means that the main
menu was reached, that the log is clean, names nothing private and holds the mod's last
words, that the filter stood in front of the game's keys, that a key of the game's was
read from the game, and that the game closed when the script asked it to. Exit code 2
means that the main menu was reached and a check that was asked for did not pass, did not
begin or did not end. Everything else ends with 1.
It prints what that filter costs, the key the game binds to Drop Weapon, and where the
mod's keys meet the game's beyond the catalog's own: "none" while the game's keys stand
where they start. Where the mod's settings switch the combat mode off, the filter is left
out on purpose, and the log's line for that will do. Below the results it prints every
line of the log that they rest on, each once. `-Show 'Runtime:'` also prints the lines
that match a pattern.

Steam has to run before a check start. Without it the game stood still before it loaded
a module: the mod never ran, the script waited out its time and then ended the game by
force. The script does not look for Steam yet; `docs/BACKLOG.md` has that.

It exists because both of its steps have gone wrong by hand:

- **Never end the game by force after a check.** A game that was ended by force asks at its
  next start "Game shut down unexpectedly on previous session. Would you like to enable safe
  mode?" and loads nothing until someone answers. The script closes the game through its
  window, as Alt+F4 does, which the game treats as a normal exit. If such a question is
  already waiting, the script answers No (a normal start) and says so. Only when the game
  has not left 45 seconds after it was asked does the script end it by force. It says so,
  and the next start then asks that question.
- **A game that is gone did not close.** Where the script comes to close the game and
  finds none, the game had ended by itself, and the start fails. So does a start whose log
  lacks the mod's last words, "Bannerlord Access unloaded.": that game did not come to
  unload the mod. `tools\Close-Bannerlord.ps1` decides how the game left, so that a test
  can hold it without a game.
- **The log of the session before also holds "Main menu".** The script waits for a new
  first line in the log before it looks for the main menu.
- **A check start is a session, and the mod keeps the logs of two.** So the script names
  a folder of its own for the mod's log, for that one start, and reads the log there:
  `BannerlordAccess\CheckStart` in the local app data folder, as the program that runs
  the script sees that folder. A player's two logs stay as they are. The mod takes the
  folder from the variable `BANNERLORDACCESS_LOGS`, says so in its log, and warns there
  when the game named no place for a player's log.
- **A log must not name the person at the computer.** The script runs
  `tools\log-privacy.ps1` over the session's log. That script asks Windows for the
  user's own folders, takes the sound devices from the lines in which the sound library
  lists them in its own log, and looks for each of them in the mod's log. It shares no
  code with the mod. It prints the number of a line and the kind of thing, never the
  thing and never the line. A finding fails the check start, which then prints no line
  of the log.

The same check over any log, by itself:

```powershell
powershell -ExecutionPolicy Bypass -File tools\log-privacy.ps1 -Log <a log> -LibraryLog <the sound library's log>
```

`tools\smoke-start.ps1 -SoundCheck` also runs the mod's sound check without a key press:
the sound library is loaded inside the game, the sound device opens, a tick plays on the
left and one on the right, and the log line "Sound output: ..." says what the device is
and how it renders. Two ticks are heard on the machine's sound output. It is the check
that a build with the sound library still closes cleanly.

`tools\smoke-start.ps1 -Quiz` runs the hearing quiz without a key press: it opens over
the main menu, plays a sound on the right and one on the left, closes, and the main menu
says its name again. It is the check of what the offline tests cannot reach: that a
screen of the mod's own attaches in the real game, that it gets the sound output from
the sound check, and that the cue sounds are made and played there.

`tools\smoke-start.ps1 -Options` opens the mod's options screen without a key press:
over the main menu it takes the keyboard from the game, closes after two seconds, and
the log says which layer had the keyboard before, while it was open, and afterwards. It
also reads the Controls tab, and the start fails where that tab has no key of the mod's
or none of the game's, or where the first of either lacks a text. It
is the check that the mod's own keyboard layer works in the real game and that the game
has its keys back when the screen closes. It changes no setting. What it cannot reach
is the pause on the campaign map and in a scene: that part is checked by playing.

`tools\smoke-start.ps1 -Console` opens the mod's console without a key press: over the
main menu it comes up in the game's dialog, goes into a group of commands, completes
another command, runs one that names the runtime and one that nobody knows, and closes.
The log has the answers. It is the check that the dialog speaks as the console, that the
engine still hands out its commands group by group, and that commands are answered, which
a game update could change. It runs nothing that changes the game. What it cannot reach is the key, Alt plus Tilde, and the engine's own
window: that part is checked by playing.

`-Options` and `-Console` go in one start. None of the mod's screens opens over another,
so the mod runs the asked checks one after another: the next begins when the main menu
is ready again, none of the mod's own screens is open, and the keyboard is back with
whoever had it before the first check. Then the mod writes one closing line, "The checks
of this start are over: Options, Console." The script waits for that line, reads each
check's result from that check's own lines of the log, and names each. Where a check, or
the closing line, has to wait for ten seconds, the log says once what for, and the start
fails. For the first check the ten seconds count from where the main menu is ready: until
then the game loads for as long as it does, and nothing is written. `-Quiz` goes in a
start of its own: the script refuses it beside either of the two before it starts the
game. `-SoundCheck` goes with any of them.

`tools\smoke-start.ps1 -ReadLog <a log>` starts nothing. It reads a log that lies there
already as the log of a check start, with the switches of the start that wrote it, and
says of it what it would have said of that start. The tests hold the script that way
against logs written by hand: a good one of a start with both checks, one without each
line that such a start is judged by, and some in which such a line says something else.
They hold it against what the mod's root writes in a test as well. How the game left is
in no log: for that the tests hand `tools\Close-Bannerlord.ps1` stand-ins.
`-CopyLogTo <a file>` leaves a copy of the log that the script read.

`tools\smoke-start.ps1 -PlayersLogFolder <folder>` names no folder to the mod, so the
log goes where a player's does, and reads the log in the folder that is named. It is the
check that the log lands in the game's folder under Documents, or in the game's folder
where that place fails. Such a start is a session like a player's: copy the two logs
that lie there aside first.

`tools\smoke-start.ps1 -Tour` runs the unattended tour: the game continues the latest
save, and the mod opens the screens reached from the map, walks their rows into the log,
and closes them. Ask the owner first: every run that loads a save waits for their word
at that time. `tools\game-files.ps1` takes the game's saves and settings before the start
and holds them against the same after it. `docs/UNATTENDED-TOUR.md` says what a tour
does, what stops it, and how to read its log.

A lesson for whoever scripts these: never cut a script's output with
`Select-Object -First`. It stops the script as soon as it has its lines, and a deploy
stopped that way leaves the old program in the game without saying so. Collect the
output first (`Out-String`), then pick the lines.

### Deploy and check in one command

```powershell
powershell -ExecutionPolicy Bypass -File tools\deploy-and-start.ps1 -Out <a folder outside the repository>
```

The check after a change of the mod's code. First it takes away what an older run left
in the folder, by the names of the files that it writes itself; a file of any other name
stays. Then it runs `tools\deploy.ps1` and one check start with `-Options -Console`. What
each of the two said goes into a file of the folder, and the start's log lies beside it,
where the start left one. The result line names the folder, and a name that is no whole
path counts from the folder you stand in. Exit code 0 means that the deploy went through
and the start passed.

Where a check of the start did not pass or did not begin, each of the two gets a start
of its own afterwards, so that the folder shows which of them fails by itself. That is a
diagnosis and never a second try: the result stays "not passed" whatever those two starts
bring. Where the start failed for something else, as a warning in the log or a game that
did not close, no further start is made: it could say nothing of that.
The folder has to lie outside the repository, since a log is never committed.

### The sound library

The sound cues are mixed by OpenAL Soft, vendored as one file under a name of the mod's
own: `libs\openal\x64\BannerlordAccess.OpenALSoft.dll`. Where it came from, what was
checked before it was first loaded, its licenses and how to update it are in
`libs\openal\README.md`.

- The tests render sound through this library into memory, with no sound card, and
  measure the result (`OpenAlRenderingTests`). `NativeLibraryTests` keeps watch over the
  file itself: its checksum, what it needs from Windows, and that it offers by name
  every call the mod binds by name.
- A check that a test can fail, done by changing the code on purpose, needs a real
  rebuild afterwards. A file put back by moving the saved copy keeps its old time, and
  the build then leaves the changed program in place. Touch the file, or build without
  the incremental check.

### Sound auditions: judging the cues without the game

```powershell
tools\render-auditions.ps1
```

This writes the audition scenes as sound files into `dist\sound-auditions`, in three
renderings to compare. What the script writes, what the scenes are and how they are made
stands in `docs/SOUND-AUDITIONS.md`.

## Logs and troubleshooting

Everything logs to `BannerlordAccess.log`: a fresh file per session; the previous session
is kept beside it as `BannerlordAccess.prev.log`. Both lie where the game keeps the
player's own files: under Documents, in the game's folder there, in
`BannerlordAccess\Logs`. The mod asks the game for that place and names no folder itself.
Where the game names none, or the folder cannot be used, the log lies in
`<game>\Modules\BannerlordAccess\Logs` and warns of it, with the reason. The log is
written line by line on the thread that logs, which is why it left the game's folder;
`docs/DECIDED-AGAINST.md` has the measurements and the places that were weighed. What the mod
writes for the sound library stays in the game's folder, in that `Logs` folder.
Every line passes one place on its way into the file, which writes a path into a folder
of the user's own by a short name: `%USERPROFILE%`, `%APPDATA%`, `<Documents>`. No line
names a sound device. The setup program's own log, `BannerlordAccess.Setup.log` beside
that program, follows the same rule. The log's first lines name
the build ("Build:", with the version, the commit and when the library was built) and the
runtime the game runs the mod on ("Runtime:"). Speech
initialization, Harmony patching, every screen attaching and detaching, every spoken line and
every failure are recorded. A session that ended in the usual way closes its log with a count
of the lines that kept the game's thread waiting. Silence at the menu: read the log. No log file at all: the module
did not load (check the Harmony subscription and the run script's warnings). If the game's
own settings or saves fail to write, check the antivirus first: it can block
the game's own programs, `Bannerlord.exe` and `Watchdog.exe`.

With `LogAttackTiming=true` in `Modules\BannerlordAccess\settings.txt`, the log also gets a
line for each attack of an enemy near the player, starting with "Attack timing:": how
long the wind-up and the swing took, what the blow met, and the game's own measure of
whether the attack was meant for the player. It is a measuring instrument
for the sounds that will warn of attacks, off by default; `docs\COMBAT-TIMING.md` says
what it is for and how to read its lines.

Once the sound output has been opened (the sound check on F11), the same folder holds two
more files, written anew in each session:

- `OpenALSoft.log`: the sound library's own account of its start. It names each settings
  file it read and each setting the file made, the sound devices it found, the ear data it
  loaded and the rendering it ended up with. The mod reads this file back after opening
  the device and writes what it found into its own log ("Sound library settings: ...",
  "Sound output: ..."). The library's warnings appear in the mod's log as "The sound
  library says: ...".
- `BannerlordAccess.OpenALSoft.ini`: the settings the mod gives the library. Changes made
  to it are lost at the next start. What it pins and why is in
  `src\BannerlordAccess\Audio\LibrarySettings.cs` and in `libs\openal\README.md`.
- `EarData\BannerlordAccess-HeadModel.mhr`: the mod's own head model as ear data in the
  library's format, written anew at each start (`Audio\HeadModel.cs`,
  `Audio\EarDataFile.cs`). The game's sound uses the library's own ear data so far; this
  file is there so that a device can be opened with the mod's.

## After a game update

The game updates itself through Steam. What to do then, in this order:

1. Find out what is installed. In the game's folder, `bin\Win64_Shipping_Client\Version.xml`
   names the version and `package_info.txt` names the changeset. An update can keep the
   version and change only the changeset.
2. Wait for BUTR's `Bannerlord.ReferenceAssemblies` packages of the new version, set
   `GameVersion` in `Directory.Build.props` to it, restore, and run `dotnet test`. The
   restore fetches the new packages: that is a download, so the owner is asked first, with
   the packages' name, their source and their size.
   The build names every compile break. The tests name the other members that are gone:
   one that a screen's registration declares, one that a stand-in of the tests carries, one
   that an adapter or a hook writes as text, a parameter that a patch takes by its name, and
   any name read by reflection that the game has nowhere. Another test names every document
   that still gives the old version.
3. None of them sees four things: a name that a hand-built list reads, that no stand-in
   carries and that only moved to another type; a change in what the game's code does; a new
   screen; and a new key binding. Round 88 did the update to v1.5.7 and has the method in
   full:
   - Write every type and member of the old and the new reference assemblies into text
     files with `tools/dev/game-api-diff` and compare them. `analyze.py` looks every
     removed or changed name up among the text literals of the mod's source, because a
     reflection read is invisible to the compiler. `resolve.py` checks the dotted member
     paths the hand-built builders read.
   - Read the new SandBox, StoryMode, CampaignSystem and MountAndBlade assemblies with
     `ilspycmd` for what changed in behavior, and the prefab files for what a screen
     shows.
   - Run `tools/dev/unknown-screens.py` over the old and the new decompiled libraries and
     compare the two lists. What is new among the unknown ones is a screen that the mod
     does not know.
   - Run `tools/dev/game-texts.py` over the new files. Where the game has an id no longer, it
     gives back the mod's English in every language and says nothing of it.
   - Search every hotkey category of the new version for the mod's keys, and bring
     `docs/KEYS.md` up to date. To find who reads a newly bound key, search the game's
     libraries as two-byte text: compiled text literals are UTF-16, and a plain search
     finds only declarations.
   - Renew the table of what the game reads in each place,
     `src/BannerlordAccess/Services/GameKeyReads.cs`. Run `tools/dev/game-key-reads.py` over
     the old and the new decompiled libraries and compare the two lists. Follow each new or
     moved reader to the layer it reads on. The game's keys and their default keys stand
     in `src/BannerlordAccess/Abstractions/GameKeyId.cs` and
     `src/BannerlordAccess/Abstractions/GameHotKey.cs`, by the game's own constants: the
     build names one that was renamed, and the game's registrations give a default that
     moved.
   - Go through the scenes the new version opens, each `MissionState.OpenNew`, and the
     marks it gives them, each `SetMissionMode`. A fight without the mark of one goes into
     `src/BannerlordAccess/Services/SceneKind.cs`, or the combat mode stays off in it.
   - Hold the game's official modules against the load order in
     `src/BannerlordAccess.Setup/Core/LaunchCommand.cs` and `tools/run-bannerlord.ps1`.
4. Prove that a checker finds a planted hit before trusting its clean result.
5. Deploy, run the smoke start, and read the first session's log: the line "Runtime:"
   names the runtime the game runs the mod on, and a line with "has no property or
   field" names a member the checks missed.

## Layout

[The code map](CODE-MAP.md) has the folders in a line each, how a screen is added, and a
list that leads from a symptom to a file. Two folders it does not name:

- `libs/tolk` and `libs/openal`: the bundled speech and sound libraries, each with its
  licenses and a note on where it came from.
- `_Module`: the module's manifest, which the game reads.
