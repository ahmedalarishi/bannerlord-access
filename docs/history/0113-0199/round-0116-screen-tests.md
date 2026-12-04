# Round 116: tests for the screens no test runs

Started 2026-12-04. State: in progress.

Step 4 of the plan, `docs/PLAN-2026-12.md`: a test for every line of the seven screens no test runs yet, with no game and no change to what the mod does. The step is too big to check in one go, so it goes one screen at a time in the plan's order, and each screen is a checkpoint: tested, committed and pushed.

## The owner's notes

Given in the assistant's words, as always.

1. Step 2's numbers pleased the owner, who gave the word for the next steps. The next step that needs no game is step 4.

## How the names are checked

The plan has each builder state which view model types it reads, so that the contract test checks its names exactly. Listing the names a second time beside each builder would drift from the code, as two hand-kept lists in the contract test show. So each fake of a view model names the game type it stands for, and one contract test holds every member of every such fake to that exact type. The screen's tests prove that the builder reads the fake's names; together the two check the builder's names against the game.

## Progress

By the plan's order:

1. The mechanism: the marks on the fakes and the contract check, with planted samples. Done, with the character sheet.
2. Character sheet: done. Nine tests pin every row of the sheet and of a skill's details, and what Space, Left and Right do. Thirteen fakes stand for game types. Twelve breaks were tried in a scratch clone, and each was caught. Two pinned lines wait for an ear: P7.
3. Journal: not started.
4. Settlement panel: not started.
5. Appearance: not started.
6. Clan panels: not started.
7. Board game: not started.
8. Kingdom: not started.

## Pointers

- The plan: `docs/PLAN-2026-12.md`, under "Step 4".
