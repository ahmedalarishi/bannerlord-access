# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 157 is finished: the answers of round 156. Its record is `docs/history/0113-0199/round-0157-the-answers-of-round-156.md`.
- Round 155 holds the owner's answers to Q82 to Q96. They are built in a round of their own, and its record, `docs/history/0113-0199/round-0155-the-answers-of-rounds-153-and-154.md`, stays open until then.
- New for the player in rounds 156 and 157, not heard in the game yet:
  - The Controls tab lists the game's own keys after the mod's, under the game's headings and in its words. A new key is kept in the game's own key file, a key of the same heading is swapped after a question, and Backspace and "Put all keys back" put back keyboard keys only.
  - Round 157: a Shift or a Ctrl alone for a key of the game's is asked first. The question names the mod's keys held with it, and the other side's as the way around.
  - Where the mod names a key of the game's, it names the one bound now: the order panel's keys in a battle, and Space in a wait.
  - The brackets list everyone the game's name markers name, at any distance: prisoner lords in a dungeon among them.
  - A menu that comes back after a talk on the map is named again, where a lone "." was said.
- From rounds 153 and 154, not heard yet: your own keys on the Controls tab and in keys.txt; the combat mode's off switch in settings.txt; the election popup's left panel; the town screen's descriptions, its reserve and its governor's list; a popup the game shuts; a sign typed alone; a battle's opening orders; a refusal on a talk row; a story notice said once; a skill's focus; an arrow that takes a row's last ones.
- From rounds 150 to 152, not heard yet: the prisoner's map keys; "Denars" in the game's texts; the kingdom's policies and proposals; the review's title; the arrows, Home and End in a text box; F1 and F4 in character creation; the encyclopedia's row Search.
- Verified on the development machine, in check starts on the build of a67f714: the three passed, with the main menu, no warning, and the game closed by itself each time; the console's check passed. The options check read the Controls tab in the game: 47 keys of the mod's and 91 of the game's, the first of the game's "Move Forward: W".
- The sound output opened slowly a twelfth time, in round 156's log: 7093 ms, 4504 of them loading the library and 2447 opening the device. The cause is not known. Opening at the main menu is built and switched off, by the owner's word, until it is understood.
- Every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages; `docs/TRANSLATION-FAMILIES.md` tells them. A native speaker reads their words before a release carries them. The words still English are in the backlog.
- The sound plan, `docs/SOUND-ENGINE.md`: the beacon and the sweep are confirmed in the field. After pulses: what is in the way (step 4) once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build of `main` made from a67f714, with rounds 153, 154, 156 and 157. The settings file there has the attack timing log switched on, since round 103, until the timing work is done.
- The tour of round 131 waits, by the owner's word of round 140. Q71 is asked again when it is taken up.
- 6393 tests pass.
- Not verified in the game yet, from rounds 156 and 157: A32 to A38, F28, S39.
- Not verified in the game yet, from rounds 153 and 154: A23, A25 to A31, T9, T17 to T21, P41, F20, F27, X20, X44.
- Not verified in the game yet, from rounds 150 to 152: A21, A24, M18, M19, F26, T16, F24, F25, S38, X14, X19, X42, X43.
- Not verified in the game yet, from round 149: A19's question, A20, P38 in part, P39, S35 to S37, F23, H6, X39, X40.
- Not verified in the game yet, from rounds 144 to 148: A16 to A18, M14, M15, P30, P32, P33, P37, T11, T12, T14, S28, S29, S31 to S34, F13, F17, X33, X34, X36 to X38.
- Not verified in the game yet, from earlier rounds: B2, B10; in the smithy W1 to W8 and W10; T8, T10, X28; the translation's X21 to X27 and X29 to X32; S25, S26; the campaign options (A12, P28); and the tour.

## What can be tested now

The build in the game's folder carries rounds 153, 154, 156 and 157. The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. Scenes and fights are in `docs/FIELD-TESTS-SCENES.md`, and what needs something special first in `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. The keys, at the main menu: the game's own on the Controls tab (A32 to A36), a Shift or a Ctrl alone for one of them (A38), then your own of the mod's (A27 to A31).
2. After a key of the game's has moved: the order panel's words in a battle (F28), and a wait's Space (A37).
3. A dungeon with prisoners, from a town's menu (S39).
4. A town of your own: "Manage town" and its governor (T17 to T20); a warehouse row that cannot move (T21); a trade's last one with an arrow (T9).
5. At the main menu: the console's text box, a sign typed and deleted (A23), Home and End (A21), and A19's question.
6. Talks and notices: a refusal on a talk row (A25), a story notice (A26), "Denars" in an amount (A24); the character sheet's focus (P41).
7. A battle you deploy for: Ready, and the orders heard whole (F27); the cursor after Auto-Deploy (F26); the order panel's first set (F25); your formation's number (F23).
8. A kingdom: an election (X20), the proposals (X19), army management (X14). A new campaign: the review (X43), F1 and F4 (X42), the tutorial's battles (F24), the weapon rack (S38), the training field (X40).

## Next

1. Round 155's answers, built in a round of their own: Ctrl plus O the mod's alone in a scene (stage four of `docs/INPUT-SYSTEM.md`), Escape in a barter, a changed menu's keys, the warehouse's reason, a perk's state; then Q83, Q90 and Q91 one by one, and Q92's slider.
2. How Prism speaks a sign alone, when the move to Prism is taken up: the backlog.
3. The next log with a slow opening (Q75).
4. Puluc's waiting pawns, on the owner's word. B10 first says what the mod does there now.
5. The tour's first full run, when the owner takes it up, with Q71 answered first.
6. The translation's next family, from the words still English that the backlog keeps.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
