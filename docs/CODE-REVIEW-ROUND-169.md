# Code review, round 169: what has grown since the plan of December 2026

A research round. Nothing in the mod was changed. The state looked at is commit 80ff6b46 of 2026-12-24, the first commit of round 169. How each number was made is under "Method" at the end.

It follows `docs/CODE-REVIEW-2026-12.md`, the review of round 112, and `docs/PLAN-2026-12.md`, the plan that rounds 113 to 144 carried out. It asks two things: what became of that plan's mends, and where the code went another way in the 24 rounds since. The owner's notes and answers are in the round's record. A critical reviewer read the plan twice and corrected this review in places, and the corrections are in the text. The plan that came out of it is `docs/PLAN-ROUND-169.md`.

## The short version

- The plan's mends hold wherever a guard was built with them.
- The drift is in three hub files, and in what the plan left for later: the engine's central class, a screen's declaration, and the root that wires the parts.
- The frame has one weak point for a player: one part that fails silences every part behind it, and the log says so once.
- A whole test run takes 85 to 108 seconds for 8,473 tests. Most of that is growth. About a third is garbage collection, and two settings of the run take most of that third away, with no test skipped.
- Stale tests are not why the suite is slow. What could be deleted takes 0.4 of the 872 seconds that one run's tests sum to. It makes the suite clearer, not faster.
- The check start runs three times at a deploy, in 178 seconds. One start can do the same checks.
- Four documents and two rule files stand at their limits, and the status is trimmed by hand every round.

## 1. What became of the last plan

### What held

- The scene's behavior stayed cut: its class had 2,226 lines at the review and has 430 now.
- The sound systems share their two pieces. Each has three users, and there is no fourth copy.
- Names read by text are held to the game: 333 marked stand-ins, and 800 of 833 names covered.
- The folders' order: no violation and no exception.
- One clock, one way in for the patches, one place that builds the parts. Each guard is there, and each list of exceptions is short and gives its reasons.
- Every catch logs or hands on: 171 catches, with a list of 16 that have reasons.
- One speech pipeline, and no speech around it. No copy of the game's words is spoken as fresh.
- Sentences in game-facing code went down from 16 to 12. Of 660 new texts, 508 went into Services.
- Long methods did not multiply. Methods of 120 lines or more: 27 at the plan's end, 23 now, while the code grew by half.
- No file of the engine compares a screen's name.

The method that worked: a branch of its own, each piece moved whole, the move compared member by member, each guard seen failing first in a scratch clone, and the owner's check in the game before the merge.

### What the review of round 112 named, and no step of the plan took up

- The engine's central class cut further: the search and the popups' mechanics.
- A screen's options grouped by their role, with a rule that a new option needs two users.
- A hard line between pure code and code that faces the game.
- A rule for comments: why the code is as it is now.
- The builders of the remaining screens. The plan's step 8 says "done" after three families.

Findings 1, 2, 7, 9 and 10 below are these five, grown.

## 2. The numbers

Each line gives the review (round 112), then the plan's end (round 144), then now.

- Source files: 172, 266, 474.
- Lines of source: 35,954, then 47,914, then 71,792.
- Types: 238, 354, 613. Methods with a body: 1,340, then 2,052, then 3,483.
- Lines of comment: 6,514, then 9,710, then 16,366. That is 18, 20 and 23 percent.
- Tests now: 570 files, 128,930 lines, 8,473 tests. At the review: 2,338 tests.

By folder now, with the plan's end in brackets:

- Narration: 118 files, 30,723 lines (58 files, 20,095 lines). It is 43 percent of the source.
- Services: 169 files, 16,294 lines (82 files, 8,243 lines).
- Adapters: 46 files, 6,850 lines. Audio: 34 files, 6,332 lines. Hooks: 30 files, 5,076 lines. Input: 16 files, 2,140 lines.

The new code is in small pieces. The old long pieces are still there, and three of them took most of the growth:

- The engine's central class, `NarrationCoordinator`: 5,208 lines in 12 files, 219 methods. It had 3,356 lines at the plan's end.
- `src/BannerlordAccess/Narration/ScreenDescriptor.cs`: 1,580 lines, 123 options. It had 86 options at the plan's end.
- `src/BannerlordAccess/ModRoot.cs`: 1,042 lines, 60 fields. It had 640 lines at the plan's end.

## 3. The code: eleven findings

Ranked by what matters most. Each says what it is, the evidence, the remedy, the risk if the remedy is done wrong, and the proof.

### 1. The engine's central class does too much

- The weakness that the plan's step 6 mended in the scene's behavior has come back in the engine.
- Evidence: 35 fields, of which 17 change while the game runs, and each of those belongs to one feature: Enter's protocol, Escape's, the turn to the map, a story notice's keys, the held arrow, the game's answer, the focus. The private class for a screen on the stack has 31 changing properties, many of them one feature's state parked on every screen.
- Its upkeep, `NarrationCoordinator.Tick`, runs 12 steps in a fixed order, and that order is the order of speech. Every feature added a step. Nothing pins the order.
- The class is cut into files and not by state: every file reads and writes every field.
- Remedy: cut by who owns the state, by the method of step 6. Each feature with state of its own becomes a class that holds it and is handed a narrow view of the engine. Smallest risk first: the held arrow, Escape, Enter, a story notice's buttons, the turn to the map, the search, the text field's echo.
- Risk: the order of what is said in a frame changes, or Enter or Escape acts twice or not at all. Every key of a blind player goes through this code.
- Proof: "the tests pass unchanged" is not enough. At 440 places in 74 test files a test reads the last line that was said, by a count over the text. Whether it reads nothing else there was not counted. Where it does not, two lines that change places go unseen. First come tests that pin the 12 steps pair by pair, by the whole list of lines of a frame in which both speak, and a comparison of everything the tests say before a move and after it.
  - The tests speak through two stand-ins of the screen reader: one is made in 116 test files, and the other in 4, among them the root's tests. A comparison has to read both.

### 2. Special cases wear the dress of declarations

- The engine is called generic, and nearly half of its options exist for one screen.
- Evidence: about half of the 123 options are set at one place only. The count comes out as 55 to 57, by how a place is counted, since one helper can set an option for a whole family of screens. One option is never set. Of the 39 newest, 28 have one place, by the critic's count.
- Three machines inside the engine serve one screen each: the turn to the map, the story notice and the search. Together 771 lines.
- The declaration's own check, `ScreenDescriptor.Validate`, is 554 lines with 95 rules, and it keeps its lists by hand. A part of a screen that never speaks by itself should set no option that is dead on it; by the reading of the code one that sets a newer option, `FurtherList` for one, passes the check.
- Remedy, in three parts. A count of the options with one user, by a rule that the test states, each with its reason. The check turned round, so that such a part may set only the few options that mean something on it, and every other one is refused without a list. And a way for one screen's behavior to stay with that screen, as a part that its declaration hands in: the same cut as finding 1, seen from the declaration.
- Risk: an option whose default changes makes a screen silent or changes its keys, with no error.

### 3. The root grows as the start did before it

- The plan's step 7 took "one method builds everything" out of the start. The same shape is growing in the new place.
- Evidence: a constructor of 338 lines with 37 parameters. 61 of 324 source commits touch the file, more than any other.
- A live setting is applied twice by hand, once at the start and once when it changes. Ten groups of settings are handled so, and nine write the same expression twice.
- A setting takes hold in one of three ways: at once, in the next scene, or the next time the game starts. Four options take hold later, and their rows say so. Two switches of the settings file alone, the combat mode and the sound output at the main menu, are read once as the mod starts.
- The mod has 7 screens of its own. Each is a field, a construction and a line in the chain that answers what has the keyboard. Behind the seven stands a story notice, as the chain's eighth link.
- The checks that a check start asks for live in the root: four variables of the process, four flags, and the options' check of 49 lines.
- Remedy: a setting says once how it is applied, now and at every change. The mod's own screens get one keeper. The checks of a start get a part beside the root. The game's side becomes one record that the start fills and hands in.
- Risk: a setting that does not take hold until the next start, with no word of it. Or two of the mod's screens open at once.
- Proof: the root's 144 tests, unchanged. First, a theory over every option: a change in the store reaches its part.

### 4. One failing part silences every part behind it

- The frame runs all its parts inside one guard. A part that throws ends the frame for every part after it, and the log says so once.
- Evidence: 52 statements and 20 parts stand behind one catch in the root's frame method. It was 24 and 10 at the plan's end. The engine's 12 steps have the same shape.
- The map's time keys run first. If they threw in every frame, no arrow key would read a row on any screen, and the log would hold one line.
- The adapters catch their own failures, which lowers the chance. It does not bound the damage.
- Remedy: the root runs its parts through one small runner that guards each by its name and logs once for each part. The order stays. Parts that depend on each other stay in one guard.
- Risk: little. A part that goes on after another failed could speak from a state that is half made.
- Proof: red first. With a seam of the map's time keys that throws, Down still reads the next row in the same frame. By the reading of the code that test fails today.

### 5. Questions that act

- Properties that are read like facts purge dead screens from the stack, and a purge speaks.
- Evidence: the purge is called at 58 places, and at least 10 property getters call it. It can say why a screen went, a popup's close, a session's close, and what Escape came to.
- One of these properties also ends the turn to the map and moves the cursor. The upkeep calls it for that effect alone.
- When a closed popup is noticed depends today on the short cut of an unrelated condition in the root.
- Six places in the patches ask such questions from inside the game's own code, between the mod's frames. Each decides whether a key of the game's own acts.
- Remedy: a question looks past closed screens without removing them, and changes and says nothing. One place removes them and speaks. All 58 calls are sorted into question or command first.
- Risk: a key acts on a popup that died in this frame. Or "closed" is said late, or twice.
- Proof: red first, two tests for each of the 10. With a popup that has just died, the question says nothing and leaves the stack as it is. And it answers as it does today after the purge.

### 6. Whose key it is now is decided in five places

- The catalog of keys and the filter are declarations, and sound. The order among the modes is spread.
- Evidence: the engine answers at least 16 questions of mode. One method of 105 lines in `src/BannerlordAccess/Input/NavigationHotkeys.cs` holds the order. The root works the modes out again for the filter, and once more among the mod's own screens.
- The engine's upkeep runs from inside that chain and nowhere else. So it does not run in every frame: where the objectives' key goes down, or Enter comes up and the engine takes it, the 12 steps wait a frame. No harm was seen in that one frame. Nobody decided it.
- Remedy: one pure decision of who has the keys, asked afresh at each use, in the code's present order: a text field's keys, the objectives' key, a screen with its own keys, Enter, the upkeep, a story notice, the search, the turn to the map, the map, the next panel. It first runs beside today's logic and only warns where the two disagree. Then the key table and the filter switch over to it.
- Risk: the highest of the eleven. A key that reaches the game and the mod, or neither.
- Proof: the sweeps over every key, unchanged, and a sweep that joins both sides: for each state and each key, the mod acted or the game got the key, never both and never neither. No test holds that today. It cannot be proven offline alone: each mode is checked in the game.

### 7. Step 8 stopped at three families

- The plan cut the builders of three families into classes with sections. The largest builders stayed methods, and two grew.
- Evidence: the kingdom's builder in `src/BannerlordAccess/Narration/KnownScreens.Kingdom.cs` is one method of 648 lines with 23 functions inside it. It had 433 lines at the review. The character sheet's has 453 lines, the order of battle's 372, the face generator's 344, the clan's 238.
- Two generations of helpers live side by side. 16 classes build on `src/BannerlordAccess/Narration/ScreenRows.cs`, the base that step 8 made. The old builders write their own.
- A row for a button has 5 makers. A row of plain information has 3.
- Remedy: the shared row makers leave the catalog's class first, since screen classes reach back into it at 8 places today. They are moved, not merged: some differ for a reason, and some of their words are settled by the owner. Then the step is finished by its own method, one screen a move: kingdom, character sheet, order of battle, face generator, clan.
- Risk: a row is lost or changes its place, and the player lands on another button.
- Proof: each screen's own tests, unchanged, and one row dropped on purpose in a scratch clone must fail them.

### 8. Nothing holds "mirror the screen" against a change of the game

- The contract tests hold names against the game's types. Nothing holds what the mod reads against what a screen draws.
- Evidence: round 168. The clan screen's five money rows were built on v1.4.8, the game took the part out in v1.5.0, and the mod read on, since the names still exist. Every test passed. The owner's doubt found it.
- A simple check does not find it either: the layout file with those names still lies in the game's folder, and nothing includes it. So the check has to follow what a screen's own layout includes.
- 39 lines in 30 files state a fact of the game with v1.4.7 or v1.4.8.
- 33 names that the mod reads by text have no stand-in that is held to the game's type, and 14 of them are private fields of the game. Only a broad net holds them: the name exists in some type of the game. These are the names that a game update breaks first.
- Remedy: a tool for the skill `game-update`, since it needs the game's files. For each registered screen it starts at that screen's layout, follows what it includes, and lists what the mod reads there that nothing reachable binds. And the 39 stamps are read again against the present version.
- Proof: the test case exists, and the tool does not yet. On the commit before round 168 it must name the five money rows, and on the present code it must not. It finds what is read and not shown, so its result is a lower bound.

### 9. Comments tell history

- A comment is read as the code's present. One in five says when the code came.
- Evidence: 1,176 of 6,285 comment blocks name a round. A pattern finds 121 blocks that may tell what was there before; in a sample, most of those that match on a weak word say what the code does now. Two comments in the root state a count that is no longer true.
- The review of round 112 asked for a rule. None was written.
- Remedy: the rule in a rule file. A comment says what the code is and why it is so now, and a fact of the game keeps its version. The 121 are read once, and those that tell history are listed by file; that list may only get shorter. No sweep in one go.
- For the owner to decide: whether a bare pointer to a round stays allowed in a comment.

### 10. Two boundaries have no guard

- The folders' order is guarded. Two lines that matter as much are kept by habit.
- Evidence: the pure folders use no type of the game today, and no test says so. Narration holds files of at least five kinds, the engine, the catalog, screen classes, the mod's own screens and things that are no screen. The engine names no screen class today, and nothing would fail if it did.
- Remedy: one test for the game's namespaces, and the order test learns places inside Narration by file name, with no file moved.
- Proof: each guard seen failing on a planted hit in a scratch clone.

### 11. The engine speaks one screen's words

- Sentences of the mod's own are written into the engine, two of them for the board game: "Board." and "Controls. Down browses them."
- Evidence: texts that read like words in the engine's files went from 40 at the plan's end to 59.
- Remedy: the board's declaration carries the names of its two surfaces, and the engine's own sentences move into one home under Services. Not one word changes.

## 4. The tests

### How long a run takes

- A whole run takes 85 to 108 seconds for 8,473 tests, by the clock. Round 115 recorded 20.7 and 22.0 seconds for 2,629 tests.
- Most of it is growth: 3.2 times the tests. The time for each test also rose, by 1.2 to 1.6 times, calculated from those numbers.
- Only rounds 115, 116, 121 and 164 wrote a time into their record. So the slowdown could build up without showing.

### Where the time goes

- 34 to 36 percent of a run is garbage collection, in 3,751 collections of the youngest generation. Each one stops every test thread.
- The test host uses a quarter of the logical processors on average.
- Tests inside one class never run side by side. Two classes are busy for nearly a minute each: the one that runs the development scripts, and the privacy scan over every tracked file.
- Ten of 450 classes hold 56 percent of the real work.
- One run starts about 870 processes, about 384 of them git.

### What would make it faster, with no test skipped

1. The garbage collector made for many threads, set in one settings file of the test run. Measured in whole runs taken in turn: 88.3 against 57.8 seconds, and 98.5 against 60.9. All tests passed in 29 runs with it. Memory at the peak: 2 to 3.5 GB, against 2.2 today. The switch is an old one that current documents of Microsoft's do not name. If it ever stops working, the tests still pass and only the time comes back.
2. Theories that are not listed case by case before the run: 3 to 12 seconds more. The same 8,473 results. Both settings together: 52 to 56 seconds.
3. No application domain of the tests' own: about 10 seconds more. Not ready. In one of 12 runs without a domain, `PlacementTests.Placing_takes_no_memory` failed with 1,048 bytes where 1,024 are allowed. In 40 runs with a domain it passed every time. The cause is not known, and the limit must not be raised: the test guards that the sound engine takes no memory in a tick.
   - The same memory check failed once before under today's settings, at a push of round 146. So that one failure says little against this setting.
   - The stronger reason against it: alone it fails 930 tests, which look for their files through the tests' own domain, and the prototype changes 64 test files for it.
4. Shared preparations and two long classes split: 2 to 6 seconds. A prototype with all four took 40 to 41 seconds.
5. Hints for three rules of the privacy scan: about 2 seconds of one test.

The first two were built in round 169, and the third in round 171, in a simpler way: `docs/history/0113-0199/round-0171-the-hook-learns-where-a-push-goes.md`. The cause of the memory check's failures was found there too.

Of the fourth the shared preparations were built in rounds 171 and 178. No long class was split: the scripts' tests start dotnet itself in one test alone since round 171, the classes that play sounds begin first since round 178, and a split that was tried there brought nothing (`docs/DECIDED-AGAINST.md`). The fifth was built in a way that brings more: the scan examines each line once.

The session measured the first two itself, in a scratch copy, twice each in turn: 97 and 97 seconds without them, 62 and 58 with them. All 8,473 tests ran each time. One failed in all four runs, a line of the round's own record that was too long, mended since. A probe showed that a test can tell which collector its run has: it read the workstation's collector without the setting and the server's with it.

Not proposed, because it would check less: running only the repository's tests for a commit that changes documents alone. The evidence says it would be safe, and it is ruled out in `docs/DECIDED-AGAINST.md`. It is the owner's to reopen.

### Tests that protect nothing

The suite is in good order. No test is skipped, and no test asserts a word or a key that was taken back.

- 47 tests hold a pace of the pulses that ended in round 145 for everybody but an enemy. 44 of them put people who are no enemies on it, and 3 hold nothing else. Only tests use `PulsePace.ByDistance`.
- 19 tests cannot fail, or hardly can. By the report's own word 8 are to be mended, 1 loses an empty line, 3 go, and 7 stay: six of those hold a spoken word that no other test holds. One of the 8 is the standing guard against secrets, which passes in silence where it finds no git folder. A twentieth passes when the script it tests is missing.
- 38 tests of single keys, 100 cases, are held whole by the key sweeps. To be proven by breaking each key once before any of them goes.
- 22 types of the game have more than one stand-in in the tests. The game's selector has seven. One acts unlike the game at both ends of its list, and the shared one does not step over a closed choice as the game does.
- Four classes assert the same line of the check start's script.
- Two holes: the guard for "one way to log once" misses a hand-made memory in the root, and the search field's wiring may have no test.
- 20 tests hold the two presses of a slaughter, which round 168's ruling replaces. They stay until the new way is built.
- Of 251 tests that read the repository's own files, 4 are weak.

### Code that only tests keep alive

- Four typed settings and one setter that nothing has read since round 110, with five tests.
- The pawn line of the board game, the speech service's "say the last line again", and a second text for a row that no declaration sets.
- On the sound seam: a sound that moves, stops or loops, called by nobody. Whether the sound plan's step 5 needs one is not settled, so these stay for now.
- Of 72 members that the game never reaches, at least 35 are there for tests, and rightly so.

## 5. The check start

- At a deploy the sessions run three starts: one plain, one with the console's check, one with the options' check. On round 168's deploy they took 73.5, 57.3 and 46.9 seconds, 177.6 in all.
- Every start runs the same base checks. So the plain start checks nothing that the two others do not check as well.
- No document asks for three. The skill `finish-round` asks for one.
- Two checks cannot share a start today: each fires in the frame in which the main menu is ready, and `tools/smoke-start.ps1` refuses them together, since none of the mod's screens opens over another.
- The checks themselves are short: the console's spans 8.0 seconds, the options' 2.0.
- The options' check is decided inside the root, the wiring class. The console's has a class of its own, `src/BannerlordAccess/Narration/ConsoleCheck.cs`.
- Remedy: a small pure part that runs the asked checks one after another, with one closing line; the options' check in a class of its own; the script takes both switches and names each result. Proof by planted logs for each case, one real start, and each check broken once on purpose.

## 6. Scripts and documents

- `CLAUDE.md` with the status: 19,996 of 20,000 characters, and 199 lines where fewer than 200 are allowed. Rounds 166 to 168 each spent several passes trimming words to fit.
- The status carries two lists that grow every round and that the field-test files hold already. They take 2,919 of its 6,971 characters. The copy is partial, 234 of the 297 open items, and stale in one place: it names W4, which the owner confirmed in round 167.
- 297 field-test items await a first check in the game, the oldest from round 61. Many lie on the code that a cut would go through. The last review's lesson holds: a fault after a cut cannot be placed if the behavior was never heard before it.
- `docs/BUILDING.md`: 39,608 of 40,000 characters. `docs/CODE-MAP.md`: 36,493.
- Two rule files are full: `.claude/rules/input.md` at 3,994 of 4,000 characters, `.claude/rules/tools.md` at 3,981.
- Of 25 scripts under `tools`, six have no test that names them. Among them `tools/compare-commits.ps1`, one of the three checks before a push.
- The sessions rebuild the same helpers outside the repository round after round: deploy with the check starts, the three checks before a push side by side, planted breaks across several copies, and a script that fits the status into its limit.
- `docs/BUILDING.md` still says that the tests run in well under a minute.

## 7. After part one: what its second reading left open

The state looked at is commit ff136929 of 2026-12-25. A critical reviewer on Fable 5.2 at its highest effort read the 31 commits that built the last items of the plan's step 5: three guards, the first tests of four scripts, the script for the three checks, and the breaks side by side. Those commits change nothing under `src`.

By the owner's word round 169 stopped at its checkpoint, and nothing of what follows was mended in it. Where a point was mended later, it says so. "Run" means that the reviewer saw it happen on the development machine, "read" that it comes from reading alone. Line numbers are those of that commit.

### The scripts

1. `tools/dev/checks-before-push.py` says "nothing open" and ends with 0 where the scan's result line names a thing worth a look. Run. It goes by how the scan ends (lines 123 to 136), and the scan leaves that class out of its end: a folder on a machine's drive, a cloud folder, a network share, a network address, a network card's address, an editor's state file. It can cost a push that the script called ready. The hook before a push starts the scan the same way, which is older. Mended in round 171: the scan ends with 0 only when nothing is open, in any class.
2. Ctrl+C no longer stops `tools/dev/break-on-purpose.py`. Run: six breaks, an interrupt after three seconds, and all six still ran without a line. Where the window is closed then, the planted break stays in the clone's file, and the next run says "caught" for a break that no test reads. A mend: at an interrupt begin no break that waits; and refuse, or say so, where the clone's files are not as its last commit has them, which one test holds otherwise on purpose today. Mended in round 178, both halves: an interrupt ends the run and the script says so, and such a clone is refused.
3. The same script removes a folder that lay beside the clone under a copy's name before the run, as `<clone>.copy2`, also where the run is refused before it made anything (`tools/dev/fresh_clone.py`, line 22). Run. A mend: refuse where such a folder is there, and remove only what this run made. Mended so in round 178, and in the check of each commit as well.
4. A break whose path leads out of the clone, by two dots or as a whole path, is planted in the file outside (line 74). Run. It is older than these commits. A whole path into the real working folder would get past the script's refusal of that folder. A mend: refuse a path whose real place is not in the clone. Mended so in round 178.
5. `checks-before-push.py --round 71` over commits of round 7 compares nothing, and the script says of the comparison "it ran". Run. With the right number, a commit of another round that no remote has is left out of the comparison without a word: read. A mend: count "No commits to compare" against the push, and say how many commits carry another round. Mended so in round 178.
6. Two lines of that script have no test: the refusal where git cannot name the commits that no remote has (lines 87 and 88), and the line that lets it write a letter outside the console's code page (line 81). Run, as two breaks that no test caught. Both have their tests since round 171.
7. `tools/dev/check-each-commit.py` takes a commit for passed by its last result line alone, and does not read how the test run ended (lines 68 to 72). Read. With one test project that is right. Since round 178 a commit passes only where the run ended with 0 as well.
8. `tools/dev/game-api-diff/resolve.py` tells a path through a type like the game's selector of something as missing, and ends with 1 for it since these commits. Run. `analyze.py` can take a piece of code between two texts on a line for a name, which its comment denies (lines 57 to 82). Run on a made-up line; today's source has no such piece. Both mended in round 178.

### The guards

9. The check of the stand-ins holds no method and no property that is not public (`tests/BannerlordAccess.Tests/Narration/FakeContract.cs`, lines 61 to 64). Run. The mod calls four private methods of the game's by a text, and no exact test holds them: `ExecuteShowWarLogs` and `ExecuteShowStatComparisons` on the kingdom's diplomacy, `ExecuteAction` on an option, and `ExecuteSelection` on a hero before a battle. After a game update such a key could do nothing while every test passes. Mended in round 178: a hidden member is held where the mod writes its name as text.
10. The same check lets a public member on a part of a stand-in pass where the game keeps that name private on a base type (line 75). Run. The mod reads no such name today. Mended in round 178.
11. A second file in the root's folder would be read by none of three rules. It would count as code that works without the game, the folders' order would let it use the adapters and the hooks, and the rule for the root is handed `ModRoot.cs` alone (`tests/BannerlordAccess.Tests/Repository/FoldersInOrderTests.cs`, line 145). Run, through the rules' own functions. The folder has its two files today. Since round 178 the rule for the root holds every file there but the start.
12. An apostrophe in a line that begins with #, as in a region's name, blinds the reader of all three guards to what follows (the same file, lines 330 to 340). Run. The source has no line that begins with # today. Mended in round 178.
13. The order inside `Narration` does not see a type that is named behind an alias of the folder's namespace, by its full name with the dot on the next line, or through an alias opened with `global using` (`tests/BannerlordAccess.Tests/Repository/NarrationInOrderTests.cs`, lines 183 and 184). Run for the first two. Mended in round 178: the second is followed, and the other two are refused.
14. The guard for pure code passes over a field of a class of the game's in one of its four kept files. And where such a file gets a member without a body, it stops with an error that says nothing of the rule (`tests/BannerlordAccess.Tests/Repository/PureCodeNamesNothingOfTheGameTests.cs`, lines 112 to 128). Run. Mended in round 178.
15. Three new tests of the break script read an empty folder in the temp folder a while after they made it, and a sweep of that folder could take it in between (`tests/BannerlordAccess.Tests/Repository/BreakOnPurposeScriptTests.cs`). Read. Since round 171 no folder of theirs is empty.

### Smaller, and where nothing was found

- Read, not run: where every commit is on a remote, the script for the three checks ends with 0 and no check ran, the scan neither, which its help does not name. It does since round 171. Three names of the game's are kept by hand in `tests/BannerlordAccess.Tests/Repository/NamesOfTheGame.cs`, and nothing tells when a game update makes that list too short. A machine-wide git setting for hooks would still reach the small repositories that tests make.
- Nothing found: the script that finds the game's folder, tried beside a stand-in registry and made-up Steam folders; whether the script for the three checks can push or change the repository; a result for the wrong break side by side; private things in the 3,518 added lines and the 31 messages. Each guard can fail: its control break was caught.
- The whole suite at that commit: 9,040 passed. The helpers' counts of new test cases add up to the 204 that came with these commits.

## Method, and what was not verified

- Five reports were made on 2026-12-24, all read only. The code against the principles and the last plan: a critical helper on Fable 5.2 at its highest effort. The tests' time, and tests that protect nothing: two helpers on Opus 5.6 at its highest effort. The check start, the scripts and the documents: the session itself.
- Sizes, types, methods and catches come from the compiler's own syntax tree, over three states of the code: the review, the plan's end, and now. Other counts are patterns over the text, and a count by a pattern is a bound and never a proof. "Set at one place" counts places in the code, and one place in a helper can serve several screens.
- Times are by the clock on the development machine. The machine's speed differed by up to 1.4 times between runs of the same thing, so settings were compared in runs that took turns.
- The session checked samples of each report against the code. These held: the sizes of the source, of Narration, of the engine's class and of the root; the root's constructor with 37 parameters and 338 lines; the kingdom's builder with 648 lines; the 123 options; the order in the key table; the 8 places that reach back into the catalog; the 6 places in the patches; the options' check of 49 lines. The count of options with one user did not hold as first written, and is corrected above.
- The plan was read twice by a critical reviewer on Fable 5.2 at its highest effort, which checked further claims by reading and counting. What it corrected is in the text. The reports themselves are not in the repository.
- "By the reading of the code that test fails today" means what it says: no such test was written or run.
- Nothing here is verified in the game. The game was not started.
- Not looked at: the setup program, the sound code's insides, the largest navigators beyond their size, the 44 hand-built builders line by line, the translation's files, and whether the order of the engine's 12 steps is right.
- Not measured: the trend of the tests' time on one machine across old commits; the check of each commit by itself with the two settings; the cause of the one failure without an application domain.
