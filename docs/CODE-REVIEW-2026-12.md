# Code review, December 2026 (round 112): findings and a plan

A research and planning round. Nothing in the mod was changed. Every number below was
measured on the repository as it stood after round 111 (2026-12-01); how each was
measured is in "Method" at the end. The earlier review (September 2026) led to the
refactor rounds 71 to 76; this one looks at what has grown since.

What became of it: round 113 measured what this review had left unverified, and corrected
it in places. The corrections, and the plan that followed, are in `docs/PLAN-2026-12.md`.
Since that round `CLAUDE.md` holds the instructions only, and the record this review
describes is kept whole under `docs/history/0001-0112`. The text below is as it was written,
but for one thing: a file that has moved since stands by its old name, without backticks.
Round 132 moved the types that stood in the wrong folders, as step 7 of the plan asked.

## The short version

1. **The project record is the largest problem, and it is not a code problem.**
   `CLAUDE.md` is 741 KB and 3,309 lines. It is loaded whole into every working
   session, about 180,000 tokens before any work starts. It grows about 20 KB a round.
2. **One class does too much.** `AccessMissionBehavior` is 2,227 lines with 55 fields
   and 75 methods, and it reads its keys around the tested input seam (54 raw polls).
3. **Most screens are hand-built, and their member names are outside the safety net.**
   28 list screens are built by hand against 16 declared by names. The hand-built ones
   hold 661 reflection calls with a member name as text; the contract test covers two
   of those builders.
4. **Building is far ahead of field testing.** 112 commits in nine days, 62 on one day;
   17 groups of features wait for a first field test.
5. **Work habits live outside the repository.** 258 one-off scripts in a session's
   temporary folder, among them the ones the record says to "rewrite if gone".
6. **Three test classes take two thirds of the test time.** One single test takes a fifth.
7. **Two rules adopted on the first day were never applied** and were never retired:
   spoken text through one central lookup, and a reflection cache.

What is in good shape and should be left alone is listed near the end.

## 1. Documentation and context

### The record (`CLAUDE.md`)

- 741,321 bytes, 3,309 lines, 153 sections. After round 100 it was 516,648 bytes.
- It is the project's instruction file, so every session loads all of it. The tool's
  own guidance is under 200 lines for such a file.
- Three quarters of it is history: 84 round sections and the earlier dated ones.
- The live status is 119,031 characters in 150 lines. 26 of those lines are longer than
  1,000 characters and 7 longer than 3,000. The "watch items" paragraph is one line of
  16,208 characters that names 20 rounds. Nobody can read that, by eye or by ear.
- The list called "field-verified since the last snapshot" has not been cleared since
  round 69 (8,836 characters).
- The live status still lists 8 struck-through items.
- Standing rules are scattered through the history: the commit rule in round 95, the
  privacy rules in rounds 97 to 99, "never end the game by force" in round 98, the
  per-commit check in round 108. A new session finds them only by reading everything.
- The file inventory exists twice: "Current layout" in the record (30,504 characters)
  and `docs/CODE-MAP.md` (35,562 bytes). Both are updated by hand every round.
- The file has a byte order mark and Windows line ends, which every edit has to respect.

### What a round costs in documents

Rounds 108 to 111 added 5,478 lines of source and 7,489 lines of tests, and 1,256 lines
of documents: 733 in the record, 523 elsewhere. One round touches up to seven places:
its own section, five lists of the live status, the layout, the code map, the manual,
the front page, the build guide.

### The player manual (`PLAYING.md`)

- 1,452 lines, 41 sections, in the order the features were built, not the order a
  player meets them. "Troubleshooting" is the fifteenth section. "Battle deployment"
  is sixteen sections after "Battles: commanding your troops". "Saved games" follows
  "Board games in taverns".
- 168 lines are a tester's checklist ("Testing status"). That is working material, not
  a manual.
- There is no single list of all keys by place (menus, map, scenes, battles).
- 6 lines are longer than 1,000 characters; the longest is 3,234.

### Comments in the code

- 6,514 comment lines, 18 percent of the source.
- 436 of them name a round (247 more in the tests). Many tell what the code used to do
  ("Round 108 had a third sound..."). A comment should say why the code is as it is
  now. History belongs to the commit messages, which already carry it.

## 2. Code structure

### `AccessMissionBehavior` (Hooks)

- 2,227 lines, 55 fields, 75 methods, 19 try blocks, 8 "logged once" flags, 31 places
  that speak.
- At least ten separate jobs: target and tracking keys, look keys, items and
  equipment, the interact key with sitting and the nearby list, mounts, orders and
  formations, death, the attack timing probe, the frames of the beacon and the sweep,
  the first-person start, and several one-line announcements.
- It polls the keyboard directly 54 times. Every other key table goes through
  `IInputSource` and is tested; round 74 left this one out "deliberately", and it has
  tripled since.
- Because the mod has a namespace called `Input`, each of those polls is written out as
  `TaleWorlds.InputSystem.Input.IsKeyPressed`.

### The hand-built screens

- 28 registrations hand a list builder; 16 name a list property. The screen family
  files are 7,554 lines; the generic engine is 5,532.
- So the founding picture, "a new screen is a small registration", holds for simple
  screens only. Complex screens are per-screen code on shared plumbing. That is a
  sound design, but the record still describes the first one.
- The builders are single methods: `CreateKingdomSource` 433 lines,
  `CreateCharacterSheetSource` 402, `CreateOrderOfBattleSource` 350,
  `CreateFaceGenSource` 313, and three more over 230. 31 methods in the mod are 100
  lines or longer.

### `ScreenDescriptor`

- More than 70 options; `Validate` alone is 237 lines.
- 4 options are never set by any screen. 26 are set at exactly one place in the source
  and 19 at two. (A place can be a helper that several screens share, so this counts
  sites, not screens.)
- Many "generic mechanics" are therefore special cases with one user. Each is tested,
  so this is not a defect. It is weight: every new option has to be checked against
  seventy others.

### Wiring and global state

- `SubModule.OnSubModuleLoad` is one method of 216 lines that builds everything.
  `new SystemClock()` appears in it six times.
- `SubModule.Coordinator` and `SubModule.Log` are public statics read from six
  game-facing files. Harmony patches need one static way in; the mission behavior and
  `RiderSteering` do not, and use it anyway.
- `KnownScreens.DescribeOrderPanel` is a static delegate that a mission behavior sets
  and clears (round 111). `InteractionFocusPatches.ChoiceProvider` is the same pattern.
- The clock seam is bypassed in 9 places (`DateTime.UtcNow` in the mission behavior,
  `RiderSteering` and `SubModule`).
- 16 "logged once" boolean flags do by hand what one small helper would do.

### Layers

- The folders suggest layers; the references do not follow them. Five files cause all
  the cycles: Services/ModOptions (uses Audio), `Services/ScreenReaderService` (uses
  Narration for the scheduler), `Abstractions/IScreenReaderService` and
  `NearbyInteractable` (use Services for one enum), `Audio/HearingQuiz` (uses
  Narration), `Audio/SoundRendering` (uses the Adapters namespace for one enum).
- The pure and game-facing split is nearly clean already: outside Hooks and Adapters
  only three files touch a game type (`SubModule.cs`, `GameInputSource.cs`, `Key.cs`).
  About 139 of 172 files could live in an assembly that does not reference the game
  at all. Today that boundary is kept by care, not by the compiler.

### Repetition

- Four pieces each wait for the sound output in code of their own: the path beacon, the
  sweep, the hearing quiz, and the options screen's preview. The beacon and the sweep
  also each carry "have the sound made off the game's thread" and "accept a cue by
  name"; the sweep's copies were written in round 111 from the beacon's.
- `NavigationHotkeys.Tick` is one method of 220 lines.
- The coordinator is 2,933 lines in seven files. The two extractions named in round 75
  (the search session, the popup mechanics) were never made, and four more mechanics
  have been added since.

## 3. Robustness against the next game update

- 661 calls hand a member name to `ReflectionAccess` as text, 457 distinct names. A
  renamed member there shows as a warning in a player's log, after release.
- The contract test checks every declared name, and two hand-built builders.
- Round 88 found such breaks with scripts that "lived only in the session scratchpad".
  They are gone.
- `ReflectionAccess` caches nothing. No cost has been measured, so nothing should be
  changed on a guess; the point is that the cost is unknown.
- The mod's version is `v0.1.0` and has never changed. There are no tags. The update
  check compares version numbers, so this has to be settled before a first release.

## 4. Tests and tooling

- 2,338 tests in 40 seconds, which is good. The summed test time is 112 seconds.
  `AuditionTests` takes 39.5 seconds, `RepositoryPrivacyTests` 21.4 seconds in a single
  test, `OpenAlMotionTests` 10.5 seconds, which is a benchmark and not a test. Those 77
  tests are 64 percent of the time; the other 2,261 would run in a few seconds.
- 164 fakes are defined inside test classes, 135 distinct names; 23 names exist in two
  to five files (`FakeHint` in five, `FakeTargetSource` in three). Three copies each of
  the helpers that name a played cue and step a frame.
- Two naming styles for tests: 171 in sentence case with underscores, 1,470 in
  Pascal case.
- No `.editorconfig`, no `.gitattributes`, no continuous integration, no code analysis
  level set. Warnings are errors and nullable is on.
- Line ends: the repository stores LF; the working tree has 59 C# files with CRLF and
  339 with LF. This is the root of the edit scripts: 258 Python scripts in the
  temporary folder, 20 to 30 a round, each written to make one change safely.
- The break-on-purpose run is valuable and done by hand: lists written per round, lost
  with the session. A tool exists for this (Stryker.NET supports .NET Framework
  projects on Windows); it has not been tried here.
- No measure of which lines the tests execute.
- The setup program checks a download's length only. GitHub publishes a SHA-256 digest
  for every release file since June 2025.
- One silent failure: `ModSettings.Load` returns the defaults when the file cannot be
  read. The mod itself reads the file another way, with a guard. The setup program
  uses `Load`, then writes: a file that was locked for a moment would lose its other
  settings.

## 5. Rules adopted and not applied

- **Spoken text through one central lookup, never inline** (adopted from Civ V Access
  on the first day). The source has 148 places that speak, 63 of them with the text
  written in place, and about 742 sentences of mod wording as literals. The mod's
  words are English; the game's own words follow the game's language. This was never
  decided; it happened.
- **A reflection cache** (in the first structure). Not built; see above.
- **Never cache game state, no silent failures, seams with fakes, red-green tests**:
  applied, with the one silent catch above.
- **DRY**: broken as recently as round 111, in the sweep's readiness code (section 2,
  "Repetition"), and standing in the two file inventories and in the tests' fakes.

## 6. Process

- 255 commits; 112 of them from 2026-11-23 to 2026-12-01, 62 on 2026-11-28.
  Rounds 88 to 111 fall in those nine days.
- 17 numbered groups wait for a first field test. The kingdom screen (round 45), the
  tournament (round 61), the order panel and the sweep (round 111) have never run in
  the game. Refactoring code that has never run in the field makes a later failure
  hard to place (the lesson of round 76).
- A round is "one set of notes", which lately means seven to ten unrelated items and
  ten commits. Round 111 was cut by a context summary.
- Decisions pile up as "raised" and stay open: the lists of mod words and defaults in
  the live status are never closed.
- One listener decides every sound question.
- The repository sits in a folder whose path has spaces.
  It has caught real faults (round 102), and it costs tool trouble every
  session.
- The game can be started straight into the latest save (`/continuegame`, read in the
  game's code). Today's unattended checks stop at the main menu.

## What is in good shape

- The seams with their fakes, and the key tables under test.
- The ratio of test code to source, about one to one, and the suite's speed.
- No TODO or HACK markers. 124 try blocks, all but one log.
- The contract test against the game's reference assemblies.
- One commit per concern, each built and tested by itself before the push. That check
  found two commits that did not build in round 111.
- The privacy scan, and the smoke start that closes the game cleanly.
- Warnings as errors, nullable on, builds that carry no folder names.
- The sound engine's pure pieces and their measured tests.

## The plan

Ordered by what it saves against what it risks. A and B change no behavior and need no
game. C to F are refactors: each on its own branch, deployed, checked in the game, then
merged, as in rounds 71 to 76. **C to F should wait until round 111 has been tested in
the game**, so that a fault can be placed.

### A. The documents (no code)

1. `CLAUDE.md` becomes the instructions and the live status only: principles, the
   architecture in a page, one "Rules" section gathered from the history, the status.
   Aim: under 400 lines.
2. The history moves, word for word, into `docs/history/`, one file per stretch of
   rounds, with an index of one line a round. Nothing is deleted. It is read when a
   screen's past is needed, not at every start.
3. One file inventory: the layout section merges into `docs/CODE-MAP.md`.
4. The live status gets rules: field-test items go to a tester's checklist of their
   own; a watch item is dropped two rounds after a clean log; the "field-verified"
   list is cleared at each refresh; a closed item is removed, not struck through; no
   line longer than a sentence or two.
5. `PLAYING.md` is reordered by the player's way through the game, gets one key
   reference, and loses the tester's checklist to its own file.
6. A rule for comments: why the code is as it is now. Applied when a file is touched,
   not as a sweep.

### B. Tooling (no behavior change)

1. `.gitattributes` and one commit that normalizes line ends; `.editorconfig`; the
   byte order mark removed. To verify first: that the PowerShell tools run unchanged.
2. The scripts that earned their place move into `tools/`: the per-commit check, the
   hunk-by-hunk staging, the break-on-purpose runner, the comparison of two game
   versions.
3. Tests in two groups, quick and slow; the slow ones run before a commit, not at
   every step. The 21-second test is looked into.
4. A test that every member name handed to `ReflectionAccess` exists somewhere in the
   game's reference assemblies. Broad and cheap. Exactness comes with step F.
5. Continuous integration: build and test on every push. To verify first: the cost for
   a private repository, and that the sound library renders on a hosted machine.
6. Small repairs: the silent catch, the download digest, a version number that moves.

### C. The mission behavior (refactor branch)

1. A key table for scenes over `IInputSource`, with the actions behind an interface:
   the last untested key table.
2. The class split by job into collaborators, moved byte for byte first, as the
   coordinator was in round 75.

### D. Wiring (refactor branch)

1. A composition root in place of the 216-line method; one clock; one "log once".
2. One static way in for the Harmony patches; the two static delegates replaced.
3. The five misplaced types moved, which removes the cycles between folders.

### E. The sound systems (refactor branch)

1. One collaborator for "output open, sound made, cue known", used by the beacon, the
   sweep, the quiz and the options screen's preview.
2. One shared harness in the tests for frames, clocks and naming a played cue; shared
   fakes move to `Fakes/`.

### F. The hand-built screens (refactor branch, one family at a time)

1. Each builder split into one small function a section.
2. Each builder says which view model types it reads, so the contract test can check
   its names exactly.

### Later, on a decision

- Two assemblies, pure and game-facing, so the compiler keeps the boundary.
- An unattended tour in the real game: start into a save, open each screen through the
  game's own calls, walk its rows, and fail on a warning or an empty line.
- Grouping the descriptor's options, and a rule that a new option needs two users.

## Decisions for the owner

1. **Mod wording**: retire the central-lookup rule (the mod stays English), or build
   the lookup now while it is 742 sentences and not 1,500.
2. **Field testing against building**: whether a ceiling on untested groups should
   hold back new features.
3. **Round size**: whether a set of notes may be split into several rounds.
4. **Open "raised" items**: whether silence for two rounds counts as accepted.
5. **Where the repository lives**: a short plain path outside the synced folder, with
   GitHub as the backup, or as it is.

## Method, and what was not verified

- Sizes and counts: `wc`, `git ls-files`, and text searches over the tracked files.
  Counts of methods, fields and options come from patterns, not from a compiler; they
  can be off by a few.
- "Set at one place" counts assignments in the source, not screens.
- Test times: one full run with a result file, summed per class.
- Token count of the record: characters divided by four. Not measured exactly.
- Not verified: what reflection costs per frame; why one test takes 21 seconds; whether
  the PowerShell tools run with LF line ends; what continuous integration would cost;
  whether Stryker.NET handles this project; which lines the tests execute.
