# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 130 is done and pushed. Its record is `docs/history/0113-0199/round-0130-the-trial-build-in-the-game.md`.
- It held the owner's log of the trial's build against their notes and the field tests. Ten items are off the list, five of them also confirmed by the owner. The log had no warning and no error.
- `main` carries the German trial, by the owner's word: in a German game the words a row is built from are German. "selector" and the other kinds of an option stay English: they are the next family.
- Mended from the log: the trade's filter row named Armors and "Shields and ranged" the wrong way round. The game numbers its filters in the order of its buttons.
- By the owner's choices: in a trade, when the last one of an item goes, the cursor stays where its row was, as in the smithy. The map camera's height has one decimal near the ends. The log keeps the graphics card's model name.
- The trade's tests now stand on the base that fails on any warning, and their fakes are held to the game's types. That showed names the fakes had lacked: the filtered flag and the twelve slots.
- Not settled: one moment of the log in a trade, where the last one was bought. The record has it; T9 will show what happens now.
- The tests came first: 3765 pass. Each new rule was then broken on purpose in a scratch clone: 17 breaks, all caught.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build made from 2d59473. The commits after it change documents only. It passed a check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- Not verified in the game yet: anything built in round 130.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. In a trade: the filter row (T8), and the last one of an item (T9).
2. On the map: one tap of PageDown from the closest view (M13).
3. With the game in Deutsch: "deaktiviert", "ausgewählt" and "Überschrift" (X21, in the second part).
4. From Sandbox, the campaign start screen: Period on a group's name, and Escape back to the starts (A4).
5. In a battle, not at an arena: the order panel on Backspace (F2 to F6), and the first bracket press on a mounted and on a fleeing enemy (F1).
6. Wherever a walk stops: M once on that spot (S24). The manual's way to the logs through the Run dialog (A10).
7. In a town's smithy, with nothing in hand: W1, W3, W4. With hardwood: W7, then W2, then W5, W6, W8, W10.
8. At the main menu: A8, A9 and A7. On the options screen: A2, then a walk with the path beacon (S4).
9. In a town: T5, T3, S19. In a tavern: S3, and at the board B8, B2, B6, B7.
10. From the map: M10, P18, P19, P7, P15, P17, P20, P23 to P25; in a barter, X13.
11. Once in a kingdom: X2, X17 to X20, and army management (X14).

## Next

1. The tour, by the owner's word: a switch of the check start that opens the screens reached from the map and walks their rows. Every run that loads a save waits for the owner's word at that time.
2. Step 7 of the plan, the wiring, on its own branch, checked by the owner in the game before it is merged.
3. The kinds of an option in German, the translation's next family.
4. Step 6 waits for a battle with the order panel (F2 to F6).
5. Charcoal decides the rest of the smithy's field tests. The log's "Way to" lines decide whether the path keeps the body's width (S24).

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
