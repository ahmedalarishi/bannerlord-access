# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 150 answered the session with a new character and the console. Its record is `docs/history/0113-0199/round-0150-text-fields-and-a-new-character.md`.
- New for the player: in a text box the arrows say where the cursor went, as NVDA does: Ctrl gives the word, Shift what is selected, and Home and End are the box's. In character creation a name is a row that opens the game's dialog, and F1 and F4 read the panel of the choices. The encyclopedia's search is a row at the top of every page, and Right opens no result. On the deployment screen Enter is the mod's alone.
- Mended from that session's log: the deployment screen in the tutorial's battles, "Loading." said again, the formation line over the order panel's list, "1 troops", the game's three dots, a search result's kind, Escape in the search, a backslash that was not heard, the watch on the engine's console, the encounter's menu after a talk, a menu's hint, a banner's name said twice, the review's Enter, "Hands empty." at a weapon rack, and the game's tip about its search bar, which came back because the mod never told the game its search was used. None of it has been heard in the game yet.
- The console is confirmed by the owner's word and the log: its key, Up and Down, PageUp and PageDown, Tab, and the commands' answers. A typed backslash makes a command unknown, and so does an amount joined to the name. The game's form is the command, a space, then the amount, and campaign commands need its cheat mode.
- In character creation the game keeps the hero at 2 in every attribute until creation ends, read again from its code, v1.5.7. The panel adds the choices up, and F1 and F4 read it now.
- The game's Home and End in a text box move one letter first, read from its code. Q79 asks whether the mod should make them jump; A21 shows what the game does.
- The sound output opened slowly again in this session's log. The cause is not known. Opening at the main menu is built and switched off, by the owner's word, until it is understood.
- Every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages; `docs/TRANSLATION-FAMILIES.md` tells them. A native speaker reads their words before a release carries them. The words still English are in the backlog, this round's among them.
- The sound plan, `docs/SOUND-ENGINE.md`: the beacon and the sweep are confirmed in the field. After pulses: what is in the way (step 4) once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build of `main` made from d37e2a3. Three check starts on the development machine reached the main menu without a warning: a plain one, one that opened the console, and one that opened the options. The console's check read the game's own field in it, the completed command with its cursor at the end.
- The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The tour of round 131 waits, by the owner's word of round 140. Q71 is asked again when it is taken up.
- 5886 tests pass.
- Not verified in the game yet, from this round: A21, A22, M17, T16, P40, F24, F25, S38, X42, X43, and F8 and M10 again.
- Not verified in the game yet, from round 149: A19's question, A20, P38 in part, P39, S35 to S37, F23, H6, X39, X40.
- Not verified in the game yet, from rounds 144 to 148: A16 to A18, M14 to M16, P30, P32, P33, P37, T11 to T14, S28, S29, S31 to S34, F13, F17, F20, X33 to X38.
- Not verified in the game yet, from earlier rounds: B2, B10; in the smithy W1 to W8 and W10; T8 to T10, X28; the translation's X21 to X27 and X29 to X32; S25, S26; the campaign options (A12, P28); and the tour.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game. Scenes and fights are in `docs/FIELD-TESTS-SCENES.md`, and what needs something special first in `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. At the main menu: the console's text box, the letters, words and selection (A21), and A19's question.
2. A new campaign: character creation, F1 and F4 and the names (X42, X43); the tutorial's battles (F24); the weapon rack (S38); the training field (X40).
3. The encyclopedia: the row Search and the search's keys (P40), then P38.
4. In a battle where you deploy: Enter on Ready (F8), the order panel's first set (F25), your formation's number (F23), pulses (F13).
5. On the map: a banner that names the person (M17), an encounter after a talk (M10), then M14 to M16.
6. In a town: the menu's hint (T16), recruiting (T11 to T13), a trade (T14). Leaving a scene: "Loading." once (A22).
7. Elsewhere: what the three files have by place.

## Next

1. Round 151: the input system's next stage, keys you can change, stage two of `docs/INPUT-SYSTEM.md`. It goes into the plan dialog first, with two questions: which keys stay fixed, and whether an action may have two keys.
2. Home and End in a text box, on the owner's answer to Q79.
3. The next log with a slow opening. The last ones took their time in loading the library; what holds that up is not known (Q75).
4. Puluc's waiting pawns, on the owner's word. B10 first says what the mod does there now.
5. The tour's first full run, when the owner takes it up, with Q71 answered first.
6. The translation's next family, from the words still English that the backlog keeps.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
