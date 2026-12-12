# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 144 had two steps: the board game's check with its merge, and pulses. Both are built and pushed. Its record is `docs/history/0113-0199/round-0144-the-board-check-and-the-pulses.md`.
- The board game family is merged into `main`, after the owner's check at a board, which the session's log bears out. With it the plan of December 2026 is done.
- That log's one warning: the sound output took twelve seconds to open, nearly eleven of them writing two files that never change. Such a file is now left alone, and a check start opened the output in under a second. By the owner's word it still opens as the first scene starts, and the next logs are watched.
- Pulses are built, the rest of the sound plan's step 3: everyone near the player repeats their kind's sound by themselves, the nearer the faster. They start off, are switched on the options screen and have no key. Once on, all people sound, and each kind has its switch. An independent read of their code led to four small mends.
- Found in the game's code in round 142: every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- On `main` since round 142: the translation's sixth family, "Selected:" and "you have", in all 12 languages. The families are told in `docs/TRANSLATION-FAMILIES.md`; `docs/TRANSLATION.md` keeps how the mod's words are translated. A native speaker reads the words of all six families before a release carries them.
- The sound plan, `docs/SOUND-ENGINE.md`: the beacon and the sweep are confirmed in the field, and pulses await the ear and the field. After them: what is in the way (step 4) once more walks have stopped, and warnings in a fight (step 5), whose measurements are done. Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build made from 4e51527, with pulses and with the change to the sound library's files. A check start on the development machine reached the main menu without a warning.
- The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The tour of round 131 can run. On the owner's word in round 140 it waits, with no full run, until it is taken up. Whether it may walk an Ironman save, Q71, is asked again then.
- 4775 tests pass.
- Not verified yet, from this round: pulses in the game (A13, S27 to S30, F13) and their five sound files (E10 to E14).
- Not verified in the game yet, from earlier rounds: Puluc's waiting pawns (B10) and Period at a board (B2); the level row (P29); in the smithy, Period (W4), the forged weapon's window and the rest that needs materials (W1 to W3, W5 to W8, W10); the rest of the trade (T8, T9, T10) and a barter (X28); the fourth to sixth families of the translation (X26, X27, X29 to X32); a battle's keys and S26 since round 135; the trainers' words (S25); "Commanding:" (F11); the rest of the campaign options (A12, P28); the words of a tab and the game's full stop of round 132; and the tour of round 131.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. Without the game: the five sound files of pulses in `dist\sound-auditions\listen next`, with `questions.txt` beside them (E10 to E14).
2. On the options screen: "Pulses" and the four rows below it (A13). Then a town or a tavern with pulses on (S27 to S30), and a fight (F13).
3. At a tavern's board: Period, for the whole board (B2). Then Puluc, after a roll, with a pawn still beside the track (B10).
4. On the character sheet: the row below the hero, for you and for a companion (P29).
5. In a town's smithy: Period on a piece of the Forge tab and on a weapon of the Smelt tab (W4). With the materials, a forged weapon's window: every row, H, Space on "Name:" (W10), Q and E while it is open (W1), and Done. Then W3, and with hardwood W7, W2, W5, W6 and W8.
6. In a battle: a digit and "Commanding:" (F11); Charge, then Follow Me, by ear (F12); with archers and a captain, Backspace (F2); Ctrl plus O (F5); the transfer's keys (F6); the first bracket press on a mounted and on a fleeing enemy (F1). These also check round 135's keys in a battle.
7. In a scene: the keys that the log of round 135's check does not show, F on a seat among them (S26).
8. In a town's market: the Armors filter (T8); Left, Right and Space where the last one of an item was (T9); Period on a trade good, and U in the civilian set (T10). A barter, when one comes (X28, in the second part).
9. In the tutorial's training field: the trainers in the Friendly and the Hostile lists (S25, in the second part).
10. On the map, the rest of the campaign options (P28). In a new campaign, Period on Ironman Mode, and Escape (A12, in the second part).
11. With the game in another of its languages: the row words and the words of an option (X21 to X23), the words of a tab (X24), the short words and the trainers (X26, X27), the fifth family in German (X29, X30), the sixth in a smithy, a market and a battle (X31, X32), and in Japanese or Chinese the game's full stop (X25). All in the second part.
12. On the map: one tap of PageDown from the closest view (M13).
13. Wherever a walk stops: M once on that spot, then go around (S24). One stop is in a log now; more decide it. The manual's way to the logs through the Run dialog (A10).
14. At the main menu: A8 and A9. In a new campaign: A7, and from Sandbox A4, both in the second part. On the options screen: A2, then a walk with the path beacon (S4).
15. In a town: T5, T3, S19. In a tavern: S3, and at the board B2, B6, B7.
16. From the map: M10, P15, P18, P19, and on the party screen H (P8); in a barter, X13. Once your clan has a fief or a workshop: P2, P4, P17, P20, P23 to P25, in the second part. Once in a kingdom: X2, X17 to X20, and army management (X14).

## Next

1. The owner's answers on the five sound files, and a first session with pulses on, decide their numbers: how many people sound at once, how fast beside the player, how far they reach.
2. The next sessions' line "Sound output:" says whether the slow opening is gone on the owner's machine.
3. Puluc's waiting pawns, on the owner's word. B10 first says what the mod does there now.
4. The small things of the logs, when the owner wants them: the two hero names on a companion's perk pick, from round 141; "Paused." beside a town, and the words of the discard pile and of loot, from round 138.
5. The tour's first full run, when the owner takes it up, with Q71 answered first.
6. More stops of a walk decide whether the path keeps the body's width (S24). Charcoal and hardwood decide the rest of the smithy's field tests.
7. The translation's next family, from the words still English that the backlog keeps.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
