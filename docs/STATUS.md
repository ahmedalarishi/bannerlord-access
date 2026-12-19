# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 153 is finished: keys you can change, the input system's stage two, and the election popup's left panel. Its record is `docs/history/0113-0199/round-0153-keys-you-can-change-and-the-election.md`.
- Round 154 answered the owner's notes on the town management screen and the signs. Its record is `docs/history/0113-0199/round-0154-the-town-screen-again-and-the-signs-back.md`.
- New for the player, not heard in the game yet:
  - The mod's options have a fifth tab, Controls: a row for each key of the mod's that can change. Enter or Space waits for the new key. A key that is taken is asked about first, in the game's own words where it is the game's. Backspace puts a key back, and a last row puts every key back. Your keys are kept in keys.txt beside settings.txt, and the hints name them.
  - The combat mode has no row on the options screen any more. Its filter's off switch is the line CombatMode=false in settings.txt.
  - The election popup reads the panel on its left before the options.
  - On the town management screen a project's row and a daily default's say what they are for, in the game's words. The reserve's row says what a boost does, and Space on the gold says the construction after it. The governor's list comes forward and stays.
  - A popup that the game shuts before any key says so, as "Governor closed." A sign typed alone is said by the mod's name for it again, such as "backslash".
  - A battle's opening orders are heard whole. A refusal on a talk row keeps one stop. A story notice is said once. Space on a skill whose focus cannot rise says the game's reason. An arrow that takes a row's last ones says what moved.
- From rounds 150 to 152, not heard yet: the prisoner's map keys; "Denars" in the game's texts; the kingdom's policies and proposals; the review's title; the arrows, Home and End in a text box; F1 and F4 in character creation; the encyclopedia's row Search.
- Verified on the development machine, in check starts on the build of 8c98d8a: the three check starts passed: the main menu, no warning, and the game closed by itself each time. The console's check passed, and the options check read the Controls tab in the game: 47 keys, the first "Objectives and hints: Ctrl plus O". Each start read the game's own name for its key, "Drop Weapon".
- The sound output opened slowly an eleventh time, in round 154's log: 4403 ms, 2825 of them loading the library and 1228 opening the device. The cause is not known. Opening at the main menu is built and switched off, by the owner's word, until it is understood.
- Every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages; `docs/TRANSLATION-FAMILIES.md` tells them. A native speaker reads their words before a release carries them. The words still English are in the backlog.
- The sound plan, `docs/SOUND-ENGINE.md`: the beacon and the sweep are confirmed in the field. After pulses: what is in the way (step 4) once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build of `main` made from 8c98d8a, with rounds 153 and 154. The settings file there has the attack timing log switched on, since round 103, until the timing work is done.
- The tour of round 131 waits, by the owner's word of round 140. Q71 is asked again when it is taken up.
- 6297 tests pass.
- Not verified in the game yet, from rounds 153 and 154: A23, A25 to A31, T9, T17 to T21, P41, F20, F27, X20, X44.
- Not verified in the game yet, from rounds 150 to 152: A21, A24, M18, M19, F26, T16, F24, F25, S38, X14, X19, X42, X43.
- Not verified in the game yet, from round 149: A19's question, A20, P38 in part, P39, S35 to S37, F23, H6, X39, X40.
- Not verified in the game yet, from rounds 144 to 148: A16 to A18, M14, M15, P30, P32, P33, P37, T11, T12, T14, S28, S29, S31 to S34, F13, F17, X33, X34, X36 to X38.
- Not verified in the game yet, from earlier rounds: B2, B10; in the smithy W1 to W8 and W10; T8, T10, X28; the translation's X21 to X27 and X29 to X32; S25, S26; the campaign options (A12, P28); and the tour.

## What can be tested now

The build in the game's folder carries rounds 153 and 154. The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. Scenes and fights are in `docs/FIELD-TESTS-SCENES.md`, and what needs something special first in `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. Your own keys, at the main menu: the Controls tab, a key chosen and used (A27), a key that is taken, the mod's and the game's (A28), Backspace and putting all back (A29), a restart (A30), the hints with your keys (A31).
2. A town of your own: "Manage town", its descriptions, the reserve, the governor's list and the queue (T17 to T20); a warehouse row that cannot move (T21); a trade's last one with an arrow (T9).
3. At the main menu: the console's text box, a sign typed and deleted (A23), Home and End (A21), and A19's question.
4. Talks and notices: a refusal on a talk row (A25), a story notice (A26), "Denars" in an amount (A24); the character sheet's focus (P41).
5. A battle you deploy for: Ready, and the orders heard whole (F27); the cursor after Auto-Deploy (F26); the order panel's first set (F25); your formation's number (F23).
6. A kingdom: an election (X20), the proposals (X19), army management (X14).
7. A new campaign: the review (X43), F1 and F4 (X42); the tutorial's battles (F24); the weapon rack (S38); the training field (X40).
8. Elsewhere: what the three files have by place.

## Next

1. The answers to Q82 to Q96, asked at the end of round 153.
2. The game's own keys on the Controls tab, by `docs/INPUT-SYSTEM.md`, stage three.
3. How Prism speaks a sign alone, when the move to Prism is taken up: the backlog.
4. The next log with a slow opening (Q75).
5. Puluc's waiting pawns, on the owner's word. B10 first says what the mod does there now.
6. The tour's first full run, when the owner takes it up, with Q71 answered first.
7. The translation's next family, from the words still English that the backlog keeps.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
