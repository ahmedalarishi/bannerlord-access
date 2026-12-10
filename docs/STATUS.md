# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 132 is done. Its record is `docs/history/0113-0199/round-0132-the-next-tasks-weighed.md`.
- Two subagents took two tasks, and both are on `main` and pushed. The words of a tab are in all 12 languages, with the period after a group's name. The game's own full stop, "。", is taken off a game's text wherever the mod takes off a period.
- The wiring, step 7 of the plan, is built on its own branch, refactor/wiring, pushed as a backup. One place builds the mod's parts; one clock; one way to write a line once; one way in for the patches; the folders in one order. A guard holds each.
- The branch is merged into `main` only after the owner's check in the game. Until then this page, the round's record and the wiring's documents stand on the branch only.
- The tests came first: 4136 pass on the branch, 3992 on `main`. Each new rule was broken on purpose in a scratch clone, and every break was caught: 24 for the wiring, 35 for the full stop, and 37 for the words of a tab, run by its subagent.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the branch's build, made from e199322, which holds all of `main` as well. The commits after it change documents only. It passed two check starts. Its log's second line names it.
- The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The tour of round 131 waits for a save that names the new Harmony. Its first full run, on the owner's word at that time.
- Not verified in the game yet: anything built in rounds 131 and 132.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. The branch's build, wherever you play: the short check in the round's record, under "What awaits the owner". It decides the merge.
2. With the game in another of its languages: the row words and the words of an option (X21 to X23), the words of a tab (X24), and in Japanese or Chinese the game's full stop (X25). All in the second part.
3. In a trade: the filter row (T8), and the last one of an item (T9).
4. On the map: one tap of PageDown from the closest view (M13).
5. From Sandbox, the campaign start screen: Period on a group's name, and Escape back to the starts (A4).
6. In a battle, not at an arena: the order panel on Backspace (F2 to F6), and the first bracket press on a mounted and on a fleeing enemy (F1).
7. Wherever a walk stops: M once on that spot (S24). The manual's way to the logs through the Run dialog (A10).
8. In a town's smithy, with nothing in hand: W1, W3, W4. With hardwood: W7, then W2, then W5, W6, W8, W10.
9. At the main menu: A8, A9 and A7. On the options screen: A2, then a walk with the path beacon (S4).
10. In a town: T5, T3, S19. In a tavern: S3, and at the board B8, B2, B6, B7.
11. From the map: M10, P18, P19, P7, P15, P17, P20, P23 to P25; in a barter, X13. Once in a kingdom: X2, X17 to X20, and army management (X14).

## Next

1. The owner's check of the branch in the game, then the merge into `main` on their word.
2. The tour's first full run, once a save names the Harmony the game loads. Then its findings.
3. The translation's next family: the short pieces glued to a row, such as ", locked", with the fallbacks "Category", "Unknown" and "Unnamed". `docs/BACKLOG.md` has it.
4. Step 6 waits for a battle with the order panel (F2 to F6). Step 8 takes the five screens that still call the game's reads directly, family by family.
5. Charcoal decides the rest of the smithy's field tests. The log's "Way to" lines decide whether the path keeps the body's width (S24).

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
