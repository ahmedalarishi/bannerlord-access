# Round 169: a sweep of the code, the tests and the tools

Started 2026-12-24, finished 2026-12-25. State: finished. It built part one of its plan. Part two stays open in the plan itself, `docs/PLAN-ROUND-169.md`.

## The owner's notes

1. A round for refactoring and sweeping. Much was added since the last refactor plan was finished, so the code base is researched and assessed anew, for anything that has gone in another direction since.
2. The tests: whether they have become slower, and whether old tests still stand for behavior that has since changed or gone.
3. The check start of a build runs the game three times. There should be a way to do it with one start.
4. The code as a whole: an assessment, and improvements.
5. A critical helper on Fable 5.2 at its highest effort may work alongside. Questions may come before a plan is drafted. The plan goes to such a critical reviewer first, and to the owner after that.
6. All the principles hold. How the last refactor plan was carried out, and which weaknesses it mended, is looked at first.
7. While the research ran: helpers that are not needed may be ended, and the session does their parts itself.
8. The critical helper stays as it is. The two others run on Opus 5.6 at its highest effort.
9. While part one was built: more helpers on Opus at its highest effort may take parts, to speed the work up.
10. The session works at its usual pace, helpers included.
11. While part one's last checks ran: the work goes on to its checkpoint and stops there. Checks on GitHub and the move to a new repository may come next, and they are researched first, as a round of their own.

## What the owner answered

Before the plan:

- The unattended tour as the first look at a cut: decided when the first cut is due.
- Whether the status's two growing lists leave it: to be discussed with the critical reviewer first.
- The speech service's "say the last line again", which nothing calls: deleted. It would repeat a line that may no longer be true.

After the critical review of the plan's draft:

- The status's two growing lists both leave it. One counted line takes their place, and the status gets a limit of its own.
- When one part of the mod fails while the rest goes on, the mod says so once in a session for each such part. The words are the owner's to change.
- The record's faulty commit is folded with its mend before the push.

With the plan's approval:

- A cut waits until the behavior it touches has been heard in the game, unless the owner says otherwise at that cut. One cut at a time, each one merge.
- A new kind of option for a screen's description is added only when two screens need it. What one screen alone needs becomes that screen's own code.
- A comment says what the code is and why it is so now. A pointer to a round stays allowed in it.
- The check start called Plain is dropped at once.

All of it stands in `docs/DECISIONS.md`.

## The research and the plan

- The research ran read only, in five parts: two by the session, three by helpers, the critical one on Fable 5.2 at its highest effort for the code. The session held samples of each report against the code. The review is `docs/CODE-REVIEW-ROUND-169.md`.
- The last plan's mends hold where a guard was built with them. Three files took the growth: the engine's central class with 5,208 lines, where it had 3,356, a screen's declaration with 123 options, and the root with 1,042 lines, where it had 640. One catch stands around the whole frame.
- A whole run of the tests took 85 to 108 seconds for 8,473 tests, about a third of it the cleanup of memory. Three check starts took 178 seconds.
- The critical reviewer read the plan's draft and found fourteen things that had to change, then read the revision and found eight more, most of them small. Its main point: most tests read only the last line that was said, so the order of speech is pinned by tests of its own before anything touches the frame or the engine.
- The owner approved the plan in the plan dialog. Part one is five steps that need no check in the game. Part two is seven cuts, each on the owner's word.

## What was done

Part one, all five steps. None of it is meant to change what a player hears. The commits are those whose message begins "Round 169:", 127 in all.

- Step 1. The status counts what awaits a test in one line, 297 items, and holds no list by round. `tools/dev/field-tests-by-round.py` lists them. Five tests hold the status; the first run found W4 still named there, which the owner had confirmed in round 167.
- Step 2, the tests' time. Two settings of the test run are adopted. Five whole runs each way, in turn: the median fell from 77.8 to 54.0 seconds. Ten tests hold the settings. The check of each commit was tried with two at once, and the trial of three and four at once was not made.
- Step 2, what protected nothing. Dead code went with its tests: "say the last line again", the board game's pawn line, an option for a row's second text, and four switches of the settings class. Six tests that could hardly fail now fail when what they hold is broken. 35 of the 38 tests of one key each went, after each key was broken once and the sweeps caught it. The pulses' tests run on today's pace, and the pace that ended in round 145 is gone from the code. The tests have one stand-in for the game's selector, where they had seven.
- Step 3. The order of speech is pinned: eleven tests for the engine's twelve upkeep steps, 28 tests for the frame's parts, of which step 4 left 29, and four tests that name what an idle frame takes in memory. `tools/dev/compare-speech.py` compares everything that the tests said in two runs.
- Step 4. One check start. A small class beside the root runs the checks that a start asks for, one after another, and writes one closing line. The options' check left the root. `tools/smoke-start.ps1` takes both checks in one start and reads each result from that check's own lines. `tools/deploy-and-start.ps1` deploys, makes the one start, and keeps what was said in one folder.
- Step 5, the guards of the code's shape. The code that works without the game names nothing of it: 401 of 478 source files. All 33 names that the mod reads as text are held against the exact type of the game. The 121 files of `Narration` stand on nine lists in an order, with nine uses listed as not yet in order. A screen's silent helper may set its name alone.
- Step 5, the other guards. A test lists the options that one declaration alone writes, 52, and a new one needs its reason. The engine's sentences have one home, `src/BannerlordAccess/Services/EngineWords.cs`. The rule for comments has a file, and a test lists the files under `src` whose comments tell history: 191 comments in 126 files.
- Step 5, scripts and documents. Four scripts got their first tests, 42 of them, and five small mends came of that. `tools/dev/checks-before-push.py` runs the three checks before a push. `tools/dev/break-on-purpose.py` runs breaks side by side in fresh copies: 22 breaks took 419 seconds three at once, where they took 638 one after another. The build guide is three pages by purpose.

The critical reviewer then read the 34 commits of steps 2 to 5 that were pushed first. In the mod's own code, and in the tests that went, it found nothing. Elsewhere it had twelve points, and 20 of its 53 planted breaks were not caught. Four helpers on Opus mended them, in 22 commits:

- The check start fails where its game was gone before it was asked to close, where the log lacks the mod's last words, where the Controls tab read no key or an empty text, and where the console never said that it opened. Two of these are older than the round. `tools/Close-Bannerlord.ps1` decides how the game left, so that tests can hold it with stand-ins.
- `tools/smoke-start.ps1` ends with 2 where a check failed, and only then does the one command make its two starts for a diagnosis. Its folder keeps nothing of an older run. A first check that is held up for ten seconds at the main menu is written into the log.
- The tests of the script hold a log by hand for each of the sixteen lines that a start with both checks is judged by. Six ways a start can fail are still held by no test, and stand in the backlog.
- The search for texts that a player could hear reads each text with the calls it stands in, over any number of lines. The count of options goes by what a declaration writes. The tests of an idle frame name the bytes, and fail at one object more in every frame, and also where a frame takes less.
- The selector's stand-in throws where the game's own walk never ends. None of the seven places that call the arrows can bring the game there, as read from the game's code, v1.5.7.

A second critical reading, of the 31 commits that built the last items of step 5, found fifteen points and three smaller ones. Thirteen of the fifteen were seen in a run on the development machine, and two come from reading alone. Nothing in them stands against a push, and none is a private value. Eight are faults of scripts, and seven are things that a guard does not see. None is mended, since by the owner's word the round stopped at its checkpoint: `docs/CODE-REVIEW-ROUND-169.md`, section 7.

## What was verified, and how

Verified on the development machine:

- The whole suite: 9,164 tests, none failed. Round 168 ended with 8,473. Each commit was built and tested by itself, and passed.
- The last whole run of the tests: 9,164 passed in 64 seconds.
- Each new rule was seen failing first and then broken on purpose in a scratch copy. Counted by part: 34 breaks for the status, 118 for the keys, 114 for the pulses, 41 swaps of the frame's parts and 11 of the engine's steps, 62 for pure code, 58 for the stand-ins' check, 38 for the folder's order, 128 for the four scripts, 42 for the two new ones, and 22, 8, 11 and 35 for the other four guards. Where one was not caught, the test was mended until it was.
- The mends came with 175 breaks, 28, 67, 51 and 29 by helper, the reviewer's own among them. 172 were caught. The three others are ones that a guard is not meant to see, and its comment says so.
- The session ran 20 of the helpers' breaks again on the joined branch, and all 20 were caught. Of the mends' breaks it ran 16 again there, four of each helper, and all 16 were caught.
- The comparison of speech: two runs of the same code were equal, 154 classes and 191,983 lines. Across the round's changes no line of a test that stayed has changed. A record holds what is spoken and no sound.
- Step 4 in the real game: ten check starts in a row passed. A build with the options' check broken failed its start, which named that check, and so did one with the console's check broken. The good build's start passed after them.
- The build made from 75c17f74 is in the game's folder. A first check start, made while Steam did not run, stood still before the game loaded a module: the mod never ran. With Steam running, the same build's start passed, with no warning.
- The commits were compared with each other, and the privacy scan found nothing in what is pushed.

Not verified: nothing of this round was heard in the game, and nothing in it is meant to be heard there. The checks of a start run in a check start alone. The 22 commits of the mends were read by the session, and not by the critical reviewer. Why the game stands still without Steam was not read from the game's code.

## Faults of the session's own

- The first form of the record's first commit held one line over the limit and failed a test when built by itself. By the owner's word it was folded with its mend before anything was pushed.
- In step 4's proof, a first break of the console's check did not compile, so that build never reached the game, and the exit code looked right for the wrong reason. Reading the lines showed it, and the proof was run again.
- A privacy finding at a push: the scan named two folders that the session had made up in tests, against the tests' own rule. The owner was told first. The tests use the rule's names now, and the two entries stay as false alarms, since the history holds the older names.
- A search through a helper's folder ran that helper's scratch scripts, and they ran in the real working folder. By git every file was afterwards as the last commit has it. Nothing of it was committed, deployed or pushed.
- The script for the three checks and the breaks side by side are the session's own work. The second reading found four faults that came with them, and a fifth that is older. The first: a result that says "nothing open" where the scan named a thing worth a look. Until they are mended, the scan's own last line is read at every push.
- The session made the last build's check start without looking whether Steam ran. The game stood still, and after its wait the script ended it by force, which the project's rules forbid. The owner was told at once. The build guide says now that Steam has to run, and the backlog has the refusal that the script lacks.

## What is left open

- Part two of the plan, seven cuts. Each waits for the owner's word, and is then a round of its own, on a branch of its own.
- The second reading's fifteen points, none mended: `docs/CODE-REVIEW-ROUND-169.md`, section 7. Whether they are mended before other work is asked of the owner at the round's end.
- What the first review and the helpers found and nobody mended: `docs/BACKLOG.md`, under the review of round 169.
- For the owner to judge, in `docs/OPEN-QUESTIONS.md`: Q134, the field-test items that are named as a key is; Q135, U on a worn thing that the game leaves on; and Q136, whether a thing worth a look refuses a push.
- What the pins found about the mod, in the backlog: F11 gets no answer while the sound output opens for another part, and a line is cut off by another of the same frame in six places.
- Round 168's four answers wait for the owner's next notes, as before.
