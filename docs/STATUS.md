# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 118 is finished: the owner's answers to what round 117 chose while building, Q45 to Q55. Its record is `docs/history/0113-0199/round-0118-choices-answered.md`. The next notes open round 119.
- Most of round 117's choices stay. Four answers changed what the mod does: Space on a party in the settlement panel opens its popup; Change Clothing says "selected" while the figure is dressed; the rules' last page says there is no next page; and in a siege, army management leaves out a party's cost.
- The tests came first. Every new rule was then broken on purpose in a scratch clone, and each break was caught.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build was made at the end of round 118 and passed the check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. The four sound files of the sweep: E1 to E4.
2. At the main menu: Saved Games (A6), and a new campaign's appearance stage (A7).
3. In a town or a village: the settlement panel (T3, T4), a party's popup there (T5), and a barber (S19). In a tavern: the sweep on Slash (S1, S2) and the arrow turn (S3); at the board, B2, B6, B7 and B8.
4. On the options screen: the sound rendering set to the mod's own head model (A2), then a walk with the path beacon through it (S4). The beacon itself is confirmed.
5. From the map: the journal (P16), the appearance screen (P14, P18, P19), the clan screen (P17, P20 to P26) and the character sheet's keys (P15); in a barter, X13.
6. In a fight: the first bracket press (F1), and the order panel on Backspace (F2 to F6).
7. Once in a kingdom: the kingdom screen's tabs and its election popup (X2, X17 to X20), and army management (X14), in a siege too.

## Next

1. The owner's verdict on Right and Left on How to Play, once tried at the board (B8), settles them.
2. The owner's verdict on the sweep decides step 3 of the plan and the next piece of the sound engine.
3. The first push from a graphical git program shows whether it runs the scan before a push too.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
