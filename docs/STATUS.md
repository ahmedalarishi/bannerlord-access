# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 129 is done and pushed. Its record is `docs/history/0113-0199/round-0129-the-first-log-under-documents.md`.
- It read the owner's first log under Documents: nothing private in it. What it showed is mended. No "You are struck down" when a practice round starts. A screen whose title is its own name says the word once. The campaign start screen keeps the keys when the game brings it back. A row that is a sentence takes no comma before its position. Where there is no way, the log says which of the game's answers it was.
- The plan's step 5 is researched: how the mod's words can be translated, in `docs/TRANSLATION.md`, and an unattended tour in the game, in `docs/UNATTENDED-TOUR.md`.
- By the owner's answers: on the campaign start screen Left and Right also stop on a choice that cannot be chosen, and Period names each such choice with the game's reason. The practice fight's panel says each change of its counts. The tour's first trial ran once on the owner's latest save, and no save changed.
- The translation's trial is built on the branch `trial/translation-german`, pushed as a backup: the words a row is built from, in German when the game is set to German. `main` takes it once the owner says so.
- The owner's answers that closed the round: the tour is to be built, and every run that loads a save waits for their word at that time. Step 7 of the plan may start before step 6, on its own branch. The practice fight's panel stays as it is. Computer use is an accepted way to look at the game where it is needed.
- The tests came first: 3660 pass on `main`, 3757 on the trial's branch. Each new rule was then broken on purpose in a scratch clone: 116 breaks. Three were not caught at once, and one only by the order of the run. Each showed a test that could not see it, and has its own test now.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build made from acc7029, the trial's commit. In English it says what `main` says: the tests hold every English line as it was. The commits after it change tests and documents only. It passed two check starts. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The log in the old place, the local app data folder, is deleted by the owner's word. The mod's logs lie under Documents.
- Not verified in the game yet: anything built in round 129.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. The translation's trial (X21, in the second part): rows in English as before, then the game's option "Language" set to Deutsch, and back through "Sprache".
2. At an arena: a practice fight and a second round (F14, F15), and the leaderboard (T7).
3. From Sandbox, the campaign start screen: the stops on closed choices and Period on the Type row (A4), and Escape back a stage (A11).
4. In a battle, not at an arena: the order panel on Backspace (F2 to F6), and the first bracket press on a mounted and on a fleeing enemy (F1).
5. Wherever a walk stops: M once on that spot (S24). The manual's way to the logs through the Run dialog (A10).
6. In a town's smithy, with nothing in hand: W1, W3, W4, W9, W11. In a trade: T6.
7. With hardwood: W7, then W2, then W5, W6, W8, W10. A saved game before the visit costs nothing.
8. On the map: M7 and M6. At the main menu: A8, A9 and A7.
9. In a town: T5, T3, S19. In a tavern: S3, and at the board B8, B2, B6, B7.
10. On the options screen: A2, then a walk with the path beacon (S4).
11. From the map: P18, P19, P7, P15, P17, P20, P23 to P25; in a barter, X13.
12. Once in a kingdom: X2, X17 to X20, and army management (X14).

## Next

1. The tour, by the owner's word: a switch of the check start that opens the screens reached from the map and walks their rows. Every run that loads a save waits for the owner's word at that time. It comes first, so that it can help check step 7's branch.
2. Step 7 of the plan, the wiring, on its own branch, checked by the owner in the game before it is merged.
3. The owner checks the trial (X21). Then `main` takes the branch, or the trial is mended on it first.
4. Step 6 waits for a battle with the order panel (F2 to F6).
5. Charcoal decides the rest of the smithy's field tests. The log's "Way to" lines decide whether the path keeps the body's width (S24). A second look at the three sounds for people, when the owner wants it.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
