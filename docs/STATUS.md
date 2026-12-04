# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 115 is finished: step 2 of the plan, `docs/PLAN-2026-12.md`, the tooling. Its record is `docs/history/0113-0199/round-0115-tooling.md`. The next notes open round 116.
- What the mod says and does for the player has not changed since round 111. Round 115 changed what it writes to its log, how it treats a settings file it cannot read, and how the setup program checks a download.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build was made at the end of round 115 and passed the smoke start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. First in line:

1. The four sound files of the sweep: E1 to E4.
2. In a town or a tavern: the sweep on Slash (S1, S2) and the arrow turn (S3).
3. On the options screen: the sound rendering set to the mod's own head model (A2), then a walk with the path beacon through it (S4). The beacon itself is confirmed.
4. In a fight: the first bracket press (F1), and the order panel on Backspace (F2 to F6).

## Next

1. The owner's verdict on the sweep decides step 3 of the plan and the next piece of the sound engine.
2. Step 4 of the plan, tests for the screens no test runs, needs no game and starts on the owner's word.
3. The first push from a graphical git program shows whether it runs the scan before a push too.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
