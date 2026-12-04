# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 116 is finished: step 4 of the plan, `docs/PLAN-2026-12.md`, tests for the seven screens no test ran. Its record is `docs/history/0113-0199/round-0116-screen-tests.md`. The next notes open round 117.
- Every line of the character sheet, the journal, the settlement panel, the appearance screen, the clan panels, the board game and the kingdom screens is now pinned by a test.
- What the mod says changed only where a line broke a rule already set, each in its own commit, each named in the record. The field tests say what to listen for.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build was made at the end of round 116 and passed the check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. First in line:

1. The four sound files of the sweep: E1 to E4.
2. In a town or a tavern: the sweep on Slash (S1, S2) and the arrow turn (S3); at the board, B2 and B6.
3. On the options screen: the sound rendering set to the mod's own head model (A2), then a walk with the path beacon through it (S4). The beacon itself is confirmed.
4. From the map: the appearance screen's sliders (P14) and the character sheet's keys (P15); in a barter, X13.
5. In a fight: the first bracket press (F1), and the order panel on Backspace (F2 to F6).
6. Once in a kingdom: the kingdom screen and its election popup (X2), and army management (X14).

## Next

1. The owner's answers to this round's questions, Q24 to Q44, and to Q4, Q5, Q9 and Q22 in the areas it touched, decide round 117.
2. The owner's verdict on the sweep decides step 3 of the plan and the next piece of the sound engine.
3. The first push from a graphical git program shows whether it runs the scan before a push too.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
