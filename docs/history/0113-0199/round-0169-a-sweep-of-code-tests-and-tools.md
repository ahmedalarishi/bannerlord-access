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

## Progress

- Done: this record is open.
- Done by the session itself, after the owner's seventh note: how the check starts work, and the scripts with the documents' limits. In brief: the start called Plain checks nothing that the two others do not check as well, and one start can do both checks once the mod runs them one after another; three starts took 178 seconds on round 168's deploy. `CLAUDE.md` with the status stands at 19,996 of 20,000 characters, `docs/BUILDING.md` at 99 percent of its limit, and two rule files are full. Of 25 scripts 6 have no test, `tools/compare-commits.ps1` among them.
- Now: three helpers, read only. The critical one, on Fable 5.2 at its highest effort, holds the code against the principles and against `docs/PLAN-2026-12.md`. Two on Opus 5.6 at its highest effort: one measures where the tests' time goes, one looks for tests that no longer protect anything. Each writes its findings into the session's scratch folder, never into the repository.
- Next: what has to be asked is put to the owner. Then the plan is drafted, goes to the critical reviewer, and then to the owner.
- The refactor itself goes through its own branch, `refactor/<topic>`, by the standing rule: deployed and checked in the game by the owner, merged after that.
