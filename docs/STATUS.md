# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 113 is in progress: the documents are being rebuilt after the code review of round 112. Its record is `docs/history/0113-0199/round-0113-the-documents.md`, and its "Progress" section says where the work stands. The plan it follows is `docs/PLAN-2026-12.md`, step 1.
- The mod itself has not changed since round 111.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- The build in the game's folder was made in this round from the unchanged mod code, and passed the smoke start.
- The settings file in the game's folder has the attack timing log switched on, since round 103. It comes out when the timing work is done.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. First in line:

1. The four sound files of the sweep: E1 to E4.
2. In a town or a tavern: the sweep on Slash (S1, S2) and the arrow turn (S3).
3. On the options screen: the sound rendering set to the mod's own head model (A2), then a walk with the path beacon through it (S4). The beacon itself is confirmed.
4. In a fight: the first bracket press (F1), and the order panel on Backspace (F2 to F6).

## Next

1. Finish round 113: the owner approves the new `CLAUDE.md`, then it replaces the old one, and a fresh session checks that it can start from it. Then the owner moves the repository's folder to another place.
2. Step 2 of the plan, on the owner's word: tooling. A faster privacy scan that runs by itself before a push, faster tests, small repairs.
3. The owner's verdict on the sweep decides step 3 of the plan and the next piece of the sound engine.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
