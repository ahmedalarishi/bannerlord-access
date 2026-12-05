# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 119 is finished: the owner's report on round 118's build. Its record is `docs/history/0113-0199/round-0119-field-report.md`. The next notes open round 120.
- Four changes came from the report. A party's popup reads "Food: 0". Space on a party row without a transfer arrow says "No action here." The map no longer says that time cannot be paused, nor refuses to travel while time flows. How to Play lists its pages as rows, read with Up and Down.
- Enter on the settlement panel acts on the row and opens the game's event log. The owner deferred that choice: Q56.
- The tests came first. Every new rule was then broken on purpose in a scratch clone, and each break was caught.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build was made at the end of round 119 and passed the check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. On the map: Space to pause, then Space again (M12).
2. In a town: any party's popup on the settlement panel (T6), and a lord's party with its actions when one is there (T5). A barber (S19).
3. In a tavern: the sweep on Slash (S1, S2) and the arrow turn (S3). At the board: How to Play and its pages (B8), Period and Home (B2), B6 and B7.
4. On the party screen: Space on your own hero (P27).
5. The four sound files of the sweep: E1 to E4.
6. On the options screen: the sound rendering set to the mod's own head model (A2), then a walk with the path beacon through it (S4).
7. From the map: the appearance screen's Reset and Hair (P18, P19), the character sheet (P7, P15), the clan screen (P17, P20, P23 to P26); in a barter, X13. At the main menu, a new campaign's appearance stage (A7).
8. In a fight: the first bracket press (F1), and the order panel on Backspace (F2 to F6).
9. Once in a kingdom: the kingdom screen's tabs and its election popup (X2, X17 to X20), and army management (X14), in a siege too.

## Next

1. The owner's verdict on the sweep decides step 3 of the plan and the next piece of the sound engine.
2. The first push from a graphical git program shows whether it runs the scan before a push too.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
