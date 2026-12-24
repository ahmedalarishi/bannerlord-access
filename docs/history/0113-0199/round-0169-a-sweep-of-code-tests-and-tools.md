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

## Progress

- Done: this record is open.
- Done: the research, read only, in five parts. Two were read by the session itself, the check start and the scripts with the documents' limits. Three by helpers: the critical one on Fable 5.2 at its highest effort for the code, and two on Opus 5.6 at its highest effort for the tests' time and for tests that no longer protect anything. The session checked samples of each report against the code, and they held.
- The code, in brief: the plan's mends hold where a guard was built with them. The drift is in three hub files: the engine's central class (5,208 lines, 3,356 at the plan's end), a screen's declaration (123 options, 58 of them set in at most one place) and the root (1,042 lines, 640 then).
- One catch stands around the whole frame, and plain questions to the engine can end a dead screen and speak.
- The tests: one whole run takes 85 to 108 seconds for 8,473 tests, and about 35 percent of it is garbage collection. Two settings of the run bring it to 52 to 56 seconds with no test skipped.
- The session measured the two settings itself, in a scratch copy, twice each in turn: 97 and 97 seconds without them, 62 and 58 with them.
- Stale tests are not why it is slow: 47 tests hold a pace of the pulses that ended in round 145, and a few members have no caller but their tests.
- The check start: the start called Plain checks nothing that the two others do not, and one start can do both checks once the mod runs them one after another. Three starts took 178 seconds.
- The documents: `CLAUDE.md` with the status stands at 19,996 of 20,000 characters, `docs/BUILDING.md` at 99 percent of its limit, and two rule files are full.
- A fault of the session's own: this commit's first form held the research in one line of 1,073 characters, over the limit of 600, and failed one test when built by itself. By the owner's word it was folded with its mend into this one commit before anything was pushed.
- Now: the plan is drafted in the form of the last one, and a critical reviewer on Fable 5.2 at its highest effort reads it, with the question of the status's lists. Then it goes to the owner.
- The refactor itself goes through its own branch, `refactor/<topic>`, by the standing rule: deployed and checked in the game by the owner, merged after that.
