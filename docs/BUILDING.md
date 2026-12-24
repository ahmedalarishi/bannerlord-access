# Building and running from source

For developers and contributors. Players install with the setup program instead: see
"Starting up" in the [README](../README.md).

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

The tests run offline in about a minute and need no game process. What keeps a run that
short is set in `tests/BannerlordAccess.Tests/tests.runsettings`. They include two guards
over the screen catalog: every registration validates itself, and every game member a
registration names is checked against the game's reference assemblies.

The mod's translations are held once more to the game's own text engine, which no test
loads: `tools\check-translations.ps1`. It needs the game, builds the mod, and prints what a
player would hear wrongly in each language; `docs/TRANSLATION.md` says what it checks.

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
(round 96), and the privacy scan before the push (round 97, the next section).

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
  164 between 119 and 138 seconds, and the four of them 265 seconds in all. Where a commit
  does not pass, the tool names the tests that failed and keeps the run's whole output, so a
  test that fails only now and then can be found. It ends with 1 when any commit did not
  pass. The commits that are not pushed yet are named by
  `git log --reverse --format=%h origin/main..HEAD`.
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
  real source. Each line says how long that break's build and its tests took. In round 115
  a break took 7 to 11 seconds, of which the build was a fifth to a half.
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
  text literals of the mod's source. `resolve.py` checks dotted member paths against a dump.
  Round 88 used them for the update to v1.5.7.

## Looking for private things before a push or a release

```powershell
powershell -ExecutionPolicy Bypass -File tools\privacy-scan.ps1
```

The scan reads and reports; it changes nothing. It builds a small program
(`tools\PrivacyScan`) and runs it over the whole repository, in under a minute. A line too
short to hold anything any rule looks for is passed over, so a program read as text, which
falls apart into a million tiny pieces, costs seconds where it cost minutes. Round 115
measured it, and the reports before and after were the same.

The last line of a scan begins "Result:". Where the script stops with an error instead,
nothing was examined: start it again. Two scans at the same time do no harm: the second one
waits until the first has built the program.

### The scan before every push, by itself

Git runs `tools/hooks/pre-push` before a push sends anything, from a terminal and from
a graphical program alike. The hook runs the scan with `-Unpushed`: it reads only what the push
would send, the commits that no remote has yet, with their file versions, messages and
signatures. That takes seconds. A finding refuses the push, and the scan says what it found
and where. The hook is switched on once on each machine, in the repository's folder:

```powershell
git config core.hooksPath tools/hooks
```

The whole scan above stays the check before a push that a person runs: it also reads the
working folder, and the whole history again whenever the rules or the private terms change.
After the scanner is built anew, an antivirus may hold its program for a few seconds the
first time it runs.

What it looks for:

- **Credentials**, by the shapes their issuers publish: GitHub, Anthropic, OpenAI, AWS,
  Google, Slack, Stripe and NuGet keys, private key blocks, signed web tokens, a password
  inside a web address, a value assigned to a name that says password, secret, token or
  key, and files that normally hold keys.
- **This machine's own names**: the Windows account name, its folder in every spelling
  (doubled backslashes, forward slashes, the shell's form), and the computer's name. They
  are read when the scan runs and are written nowhere, so the scanner gives nothing away.
  More names go, one per line, into `.git\info\privacy-terms.txt`: a full name, an e-mail
  address, a Steam name. That file sits inside `.git`, where git cannot commit it.
- **Personal data of anyone**: account names in folder paths, e-mail addresses, Steam
  account ids, Windows account identifiers, files of local settings.
- **One machine's layout**: folders on its drives, cloud-synced folders, network shares
  and addresses.

Where it looks:

- every file in the working folder that git tracks or would add;
- every version of every file that any branch, tag or remote branch can reach, so a line
  that was removed later, or a file that was deleted, is still found;
- every commit and tag message, and the names and addresses commits are signed with;
- the repository's local git settings;
- built files, when asked: `-Built` with a file or a folder reads a program, the mod's
  libraries and debug files, and a zip package from the inside. A build writes
  the folder it ran in into what it produces, as single bytes and as the two-byte
  characters of .NET strings; the scan reads both.

The report groups what it finds, one entry per private thing, and says where each one
stands: in a file now, only in the history, in a commit message, in a built file. A secret
is never printed in full, and this machine's names are masked unless `-ShowValues` is
given. `-Details` adds line numbers; `-Report <file>` writes the full list to a file, which
belongs outside the repository.

Exit code 0 means nothing is open, 1 that there are findings to decide on, and 2 that
something could not be examined, which is never to be read as clean.

**Accepting a finding.** A finding that was looked at and is fine goes into
`tools\privacy-allow.txt` with its reason: the rule and the short id the report prints in
square brackets (`value:ID`, which covers that value wherever it stands), or the rule and a
file pattern (`path:GLOB`). Without a reason an entry is refused. Two kinds of entry belong
there without the owner's word: a false alarm, and other people's published files (the
speech libraries carry their makers' build folders). Whether one of the owner's own names
or folders may stay is the owner's decision.

**The standing guard.** `dotnet test` runs the credential rules over the working folder's
files on every run (`RepositoryPrivacyTests`), so a pasted token fails a test before it can
be committed. The history, this machine's names and built files are the full scan's job.

**When something is found.** A line in a current file is edited away. A line that is only
in the history stays there until the history is rewritten, which changes every commit's
id and needs a forced push: that is the owner's call, never a routine step. A credential
that was ever pushed is treated as known to others: it is revoked at its issuer first, and
cleaned up second.

### Taking something out of the history: a scrubbed copy

```powershell
powershell -ExecutionPolicy Bypass -File tools\privacy-scrub.ps1 -Into ..\bannerlord-access-scrubbed
```

The scrub never touches this repository. It makes a copy in a new folder, rewrites the
copy's history, and then proves the copy against the original.

What goes is named in a plan: `.git\info\privacy-scrub.txt`, inside `.git` like the
private terms, because it names the private things. It holds `find:` and `with:` line
pairs (plain text, applied in order to every version of every file and to every commit
message) and `remove:` lines (files that leave every commit).

The proof is the point. After the rewrite the tool reads the original and the copy side by
side and requires, of every commit: the same author, dates and other header lines to the
byte; a message that is exactly the original message through the plan; the same files at
the same places, less the removed ones; and every file version either the identical
object or exactly the original content through the plan. Then it searches the whole copy
for each text the plan looks for, and runs the privacy scan over it. "Proven" means the
copy is the original with the plan applied, and nothing else was lost or changed.

The copy has one branch, `main`, no remote, and new ids for every commit. Making it the
real history (a forced push here, or a push to a fresh repository, which leaves no old
commits behind on the server) is the owner's decision and no step of the tool.

### Putting a scrubbed copy in place

Only on the owner's word. The order matters:

1. **A second check that shares no code with the tool.**
   `python -I tools\privacy-scrub-check.py <original> <copy>` reads the plan itself and
   compares the two histories commit by commit in its own way. It must report 0 problems.
2. **Read every line the scrub changes at the head, as it stands afterwards.** A
   replacement can be correct and still leave a false sentence: an invented folder in
   place of a real one reads as a fact in a document. Where that happens, add a more
   specific line to the plan above the general one, and make the copy again.
3. **Two backups of the unchanged repository**, beside it: the whole folder copied, and
   `git bundle create <file> --all` with `git bundle verify`.
4. **In the repository**: `git fetch <copy> main`, check that `git diff --stat HEAD
   FETCH_HEAD` names only what the plan should touch, `git reset --hard FETCH_HEAD`, run
   the tests, then `git push --force-with-lease=main:<old head id> origin main`.
5. **Remove the old objects here**: delete `.git\ORIG_HEAD` and `.git\FETCH_HEAD`,
   `git reflog expire --expire=now --expire-unreachable=now --all`, `git gc --prune=now`.
   `git fsck --unreachable --no-reflogs` must list nothing.
6. **`git ls-remote origin`**: any other branch or tag there would keep the old history.
7. **The privacy scan**, which now must find nothing at all.

What the server keeps, and for how long: GitHub's documentation says that after a forced
push the old commits can still be reached by their ids in its cached views until it
collects them, and it names no time. Weeks can pass, and the first four characters of an id
are enough to ask for a commit, which brings all the commits behind it.
GitHub's list of a repository's pushes names the head that a forced push removed, and a switch to public
opens the list to anyone, back to the first day. So commits that were only ever private are
not safe from a switch. On the day the project goes public, push the history to a new
repository instead, where the old commits never existed. Round 123's record has the sources.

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
warnings and errors the log holds, and closes the game. Exit code 0 means the main menu was
reached, the log is clean and names nothing private, the filter stood in front of the
game's keys, a key of the game's was read from the game, and the game closed by itself.
It prints what that filter costs, the key the game binds to Drop Weapon, and where the
mod's keys meet the game's beyond the catalog's own: "none" while the game's keys stand
where they start. Where the mod's settings switch the combat mode off, the filter is left
out on purpose, and the log's line for that will do. `-Show 'Runtime:'` also prints the log lines that match a
pattern.

It exists because both of its steps have gone wrong by hand:

- **Never end the game by force after a check.** A game that was ended by force asks at its
  next start "Game shut down unexpectedly on previous session. Would you like to enable safe
  mode?" and loads nothing until someone answers. The script closes the game through its
  window, as Alt+F4 does, which the game treats as a normal exit. If such a question is
  already waiting, the script answers No (a normal start) and says so. Only when the game
  has not left 45 seconds after it was asked does the script end it by force. It says so,
  and the next start then asks that question.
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

`-Quiz`, `-Options` and `-Console` go in a start each. None of the mod's screens opens
over another, so their checks cannot pass beside each other, and the script refuses two
of them before it starts the game. `-SoundCheck` goes with any of them.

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
   The build names every compile break. The contract test names every game member that a
   screen's registration declares and the game no longer has. A third test names every
   document that still gives the old version.
3. None of them sees four things: a member name that a hand-built list builder reads
   by reflection, a change in what the game's code does, a new screen, and a new key
   binding. Round 88 did the update to v1.5.7 and has the method in full:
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

Before publishing, read the two files for anything private, one run for each:

```powershell
powershell -ExecutionPolicy Bypass -File tools\privacy-scan.ps1 -NoHistory -Built dist\BannerlordAccess.Setup.exe
```

```powershell
powershell -ExecutionPolicy Bypass -File tools\privacy-scan.ps1 -NoHistory -Built dist\BannerlordAccess-v0.1.0.zip
```

Never both files in one command with a comma between them. Started this way, the shell does
not read that as a list. Until round 113 the second file's name then became the file the
report is written to, and the report would have been written over the package. The script
now stops at a word that belongs to no parameter, and a test holds that.

Under "built file" the report may name the repository's public name and nothing else. A
build maps every folder path it writes into a program or a debug file to `/_/`
(`ContinuousIntegrationBuild` in `Directory.Build.props`), so a release carries nobody's
account folder; this scan is the proof for the files about to be uploaded.

Publishing is then one command, with the version from `_Module\SubModule.xml` as the tag:

```powershell
gh release create v0.1.0 dist\BannerlordAccess.Setup.exe dist\BannerlordAccess-v0.1.0.zip --title "Bannerlord Access 0.1.0"
```

The setup program's update check and its install-by-download read the latest release of this
repository, which works once the repository is public.

### Before a first public release

Nothing is published yet, and nothing is without the owner's word. This is the list of
what has to be settled first. The number in brackets is the round whose record has the
reasons.

1. One check start with the bundled Harmony in place of the Workshop copy. The bundled
   copy has never run on game version 1.5.7 here. [103]
2. The setup program is one file. It has to carry the project's license text and the
   libraries' notices inside itself, and say where it unpacks them. [101]
3. A release offers the source of the LGPL libraries (Tolk, the NVDA client, OpenAL Soft)
   beside their built files, or at least the links the notices give. [101]
4. The privacy scan with `-Built` over each of the release's two files. The release's
   `Licenses\LICENSE.txt` carries the owner's name, as `LICENSE` does by their word:
   accept it for that built file in `tools\privacy-allow.txt`. [105]
5. The history is published by pushing it, whole, into a newly created repository, never
   by switching the present one to public: GitHub can still hand out the commits that a
   forced push removed, and its list of pushes names where they end. The new repository is
   made empty, never as a fork of the present one: forks share their commits. The present
   one stays private. Every commit keeps its own dates, so the timeline since
   July 2026 shows in the new repository. Then switch on GitHub's secret scanning with push
   protection. [106, 123]
6. TaleWorlds' own terms about mods, read in a browser: its website answers automated
   reading with a bot check. [101]
7. The owner's judgement on the wording of the old record: questions Q1 to Q3
   in `docs/OPEN-QUESTIONS.md`. [99]
8. Screen readers that Tolk does not know: decide whether the first release speaks to
   them directly. The facts are in `docs/BACKLOG.md`. [105]
9. A version number that moves. The update check compares version numbers, and the
   module's has been `v0.1.0` since the first day. Each release raises it in
   `_Module\SubModule.xml` and is tagged with it. [112]
10. A changelog for players. [113]
11. Continuous integration, under these conditions: the test suite is fast first; three
    green runs in a row before it is trusted; no secrets in it; read-only permissions;
    the .NET version pinned. [113]
12. Take `LogAttackTiming=true` out of the settings file in the game folder once the
    timing work is done. This is tidying, not a condition. [103]

## Layout

[The code map](CODE-MAP.md) has the folders in a line each, how a screen is added, and a
list that leads from a symptom to a file. Two folders it does not name:

- `libs/tolk` and `libs/openal`: the bundled speech and sound libraries, each with its
  licenses and a note on where it came from.
- `_Module`: the module's manifest, which the game reads.
