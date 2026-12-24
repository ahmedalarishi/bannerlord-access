# Round 169: a sweep of the code, the tests and the tools

Started 2026-12-24. State: open.

## The owner's notes

1. A round for refactoring and sweeping. Much was added since the last refactor plan was finished, so the code base is researched and assessed anew, for anything that has gone in another direction since.
2. The tests: whether they have become slower, and whether old tests still stand for behavior that has since changed or gone.
3. The check start of a build runs the game three times. There should be a way to do it with one start.
4. The code as a whole: an assessment, and improvements.
5. A critical helper on Fable 5.2 at its highest effort may work alongside. Questions may come before a plan is drafted. The plan goes to such a critical reviewer first, and to the owner after that.
6. All the principles hold. How the last refactor plan was carried out, and which weaknesses it mended, is looked at first.

## Progress

- Done: this record is open.
- Now: research, read only, by helpers side by side. One measures where the tests' time goes. One looks for tests that no longer protect anything. One reads how the check starts work and whether one start can do all three. A critical one, on Fable 5.2 at its highest effort, holds the code against the principles and against `docs/PLAN-2026-12.md`. One goes through the scripts, the skills and the documents' limits. Each writes its findings into the session's scratch folder, never into the repository.
- Next: what has to be asked is put to the owner. Then the plan is drafted, goes to the critical reviewer, and then to the owner.
- The refactor itself goes through its own branch, `refactor/<topic>`, by the standing rule: deployed and checked in the game by the owner, merged after that.
