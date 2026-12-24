# Round 169: a sweep of the code, the tests and the tools

Started 2026-12-24. State: open.

## The owner's notes

1. A round for refactoring and sweeping. Much was added since the last refactor plan was finished, so the code base is researched and assessed anew, for anything that has gone in another direction since.
2. The tests: whether they have become slower, and whether old tests still stand for behavior that has since changed or gone.
3. The check start of a build runs the game three times. There should be a way to do it with one start.
4. The code as a whole: an assessment, and improvements.
5. A critical helper on Fable 5.2 at its highest effort may work alongside. Questions may come before a plan is drafted. The plan goes to such a critical reviewer first, and to the owner after that.
6. All the principles hold. How the last refactor plan was carried out, and which weaknesses it mended, is looked at first.
7. While the research ran: helpers that are not needed may be ended, and the session does their parts itself.
8. The critical helper stays as it is. The two others run on Opus 5.6 at its highest effort.

## What the owner answered before the plan

- The unattended tour as the first look at a cut: decided when the first cut is due. The plan's first steps need no check in the game.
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

## Progress

- Done: this record is open.
- Done: the research, read only, in five parts. Two were read by the session itself, the check start and the scripts with the documents' limits. Three by helpers: the critical one on Fable 5.2 at its highest effort for the code, and two on Opus 5.6 at its highest effort for the tests' time and for tests that no longer protect anything. The session checked samples of each report against the code, and they held.
- The code, in brief: the plan's mends hold where a guard was built with them. The drift is in three hub files: the engine's central class (5,208 lines, 3,356 at the plan's end), a screen's declaration (123 options, about half of them set at one place only) and the root (1,042 lines, 640 then).
- One catch stands around the whole frame, and plain questions to the engine can end a dead screen and speak.
- The tests: one whole run takes 85 to 108 seconds for 8,473 tests, and about 35 percent of it is garbage collection. Two settings of the run bring it to 52 to 56 seconds with no test skipped.
- The session measured the two settings itself, in a scratch copy, twice each in turn: 97 and 97 seconds without them, 62 and 58 with them.
- Stale tests are not why it is slow: 47 tests hold a pace of the pulses that ended in round 145, and a few members have no caller but their tests.
- The check start: the start called Plain checks nothing that the two others do not, and one start can do both checks once the mod runs them one after another. Three starts took 178 seconds.
- The documents: `CLAUDE.md` with the status stands at 19,996 of 20,000 characters, `docs/BUILDING.md` at 99 percent of its limit, and two rule files are full.
- A fault of the session's own: this commit's first form held the research in one line of 1,073 characters, over the limit of 600, and failed one test when built by itself. By the owner's word it was folded with its mend into this one commit before anything was pushed.
- Done: the plan's draft was read by a critical reviewer on Fable 5.2 at its highest effort. It found fourteen things that had to change. The session checked a sample of its claims against the code and the documents, and they held.
- The review, in brief. Most tests read only the last line that was said, so "the tests pass unchanged" proves no order of speech: the order is pinned by tests of its own before anything touches the frame or the engine.
- The status has to shrink first, since the new plan could not even be named beside it. Cuts must not go through behavior that has not been heard in the game. The new decision of who has the keys first runs beside the old one and only warns.
- Two numbers of the research did not hold as written. The count of options with one user comes out as 55 to 57 of 123, by how a place is counted. And of 19 tests that can hardly fail, seven are to stay, by the report's own word.
- A fault that the review found in the status: it still names W4 as not verified, which the owner confirmed in round 167. It is mended with the status.
- Done: the reviewer read the revised plan a second time. Eight of its fourteen points had landed in whole and six in part, and it named eight new faults, most of them small. Two of them: the root's tests speak through a second stand-in, so a comparison of speech has to read both; and settings take hold in three ways, not two. All of it went into the plan.
- Done: the owner approved the plan in the plan dialog. It has two parts: five steps that need no check in the game, and seven larger ones that each wait for the owner's word.
- Done: step 1 of part one. The status counts what awaits a test in one line, 297 items, and holds no list by round. A script lists them by round whenever that is asked: `tools/dev/field-tests-by-round.py`. The status has a limit of its own, 5,000 characters and 45 lines, and stands at 4,644 and 42.
- Five tests hold the status, and each rule was broken once on purpose in a scratch copy: 34 breaks of the rules, the script and the real documents, and 34 were caught.
- What the new test found on its first run: the status named W1 to W6, with W4 closed since round 167. Nothing else in it was stale.
- The review and the approved plan are documents of the repository, `docs/CODE-REVIEW-ROUND-169.md` and `docs/PLAN-ROUND-169.md`, and the plan has a line of state for each step. `CLAUDE.md` names the plan where it says what to open before proposing work. The smaller findings are in the backlog, 18 items. The round's rulings are in the decisions. Q134 asks about eight field-test items that are named as a key is.
- Step 2, the two settings of the test run: adopted. Five whole runs each way, in turn: 68.5, 83.6, 77.8, 82.6 and 71.1 seconds without them, and 54.0, 61.1, 60.3, 52.9 and 51.4 with them. The median fell from 77.8 to 54.0 seconds. The run's own programs held 2.40 to 2.92 gigabytes at most without them and 2.49 to 2.89 with them.
- Ten tests hold the two settings. A run that did not take the settings file up fails, which is stricter than the plan's words: there the test was to hold only where the switch had arrived.
- With two at once, the check of each commit by itself took a lot of memory. The plan's trial of three and four at once ends by its own limit before it begins, and was not made.
- Step 2, dead code: gone with its tests, each piece after a search by name. "Say the last line again", the board game's pawn line with the short form of its changes, the option for a row's second text, and four switches of the settings class that only tests read. Three tests were added first that hold the settings file for every setting.
- Step 2, the tests' memory check says how it measured when it fails, and eight tests hold that. Of 42 breaks planted in a scratch copy across the session's parts, 41 were caught. The one that passed swapped which of two measurings the refusal begins with. Three asserts hold that now, seen failing first.
- Step 2, by a helper and taken over by the session: six tests that could hardly fail now fail when what they hold is broken. Two tests and one assert that only repeat others are gone. The guard against secrets and the scan script's test fail where they find nothing to look at. The root's line about the sound output goes through the log's one memory. A test holds that the game's search field has the keyboard while a search is open. One class of tests holds the check start's script. Two of the tests that could hardly fail are the pulses' and go with the pulses' tests.
- The helper's breaks in two of its groups: the tests as they were caught 1 of 5 and 1 of 13, and the mended ones catch 5 of 5 and 13 of 13. The runs of its other groups after the change are not through yet.
- A finished record names the tests and the seconds of its last whole run, from this round on. The rule file says so and a test holds it.
- Step 3 has begun: eleven tests pin the order of the engine's twelve upkeep steps, by a helper. Ten hold one pair of neighbours each. Swapped in a scratch copy, 1 of the 11 pairs was caught by the tests as they were, and 10 are caught now. The eleventh pair, the step that forgets Escape and the look at the turn, changes nothing in either order, and the class says why. The eleventh test holds the purge before the look at the turn.
- One step moved to every other place gives 121 orders, and 111 of them fail a pin. The ten that pass all have the step that forgets Escape further back.
- Step 5, its last item: the build guide is three pages by purpose, `docs/BUILDING.md`, `docs/BUILDING-PRIVACY.md` and `docs/BUILDING-RELEASE.md`, moved word for word, and it says how long the tests take now. The two rule files that were full keep the rule. The story of the deploy that was cut short stands in the build guide, and where a scene's and the fight's tables hand their actions on stands in `docs/CODE-MAP-KEYS.md`.
- Now: helpers on Opus at its highest effort work in scratch copies on the pulses' tests, the tests of single keys with the selector's stand-ins, the pins among the frame's parts and the comparison of speech. The session builds the single check start in a scratch copy.
- The refactor itself goes through its own branch, `refactor/<topic>`, by the standing rule: deployed and checked in the game by the owner, merged after that.
