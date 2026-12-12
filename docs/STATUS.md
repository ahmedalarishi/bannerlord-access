# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 145 was the first session with pulses: the owner's notes, that session's log, and four answers. Its record is `docs/history/0113-0199/round-0145-the-first-session-with-pulses.md`.
- Pulses worked in a tavern and through an arena's fights, and the log shows no fault of theirs. Built from the notes and the log: four pulse at once at the most; people who are no enemies keep one calm pace of two seconds, one after the other; a sweep's first sound waits for a short quiet after the last pulse.
- By the owner's word: Friendly is the player's own side only, so an arena's fighters are Neutral until a round is joined. An arena's spectators are in no list, no sweep and no pulse.
- The sound output took sixteen seconds to open in that session, with the two files of round 144's mend left as they were. That mend was not the cure, and the cause is not known. The log now times each part of the step. Opening at the main menu is built and switched off, by the owner's word, until the cause is understood.
- From one spot at an arena's edge the game found no way to any enemy. The arena's files show a platform's edge above that spot. The log's line now measures it, and nothing is mended yet.
- Four breaks on purpose were caught by no test. Two showed faults, now mended: someone who turned into an enemy waited for the calm beat, up to two seconds, and a newcomer could wait a whole bar for nothing.
- Found in the game's code in round 142: every Puluc pawn waits beside the track and enters after a roll, and Space may have no way to bring one on. B10 asks it at the board; a fix waits for the owner's word.
- The translation: six families are on `main`, in all 12 languages; `docs/TRANSLATION-FAMILIES.md` tells them. A native speaker reads their words before a release carries them.
- The sound plan, `docs/SOUND-ENGINE.md`: the beacon and the sweep are confirmed in the field, and pulses had their first session. After them: what is in the way (step 4) once more walks have stopped, and warnings in a fight (step 5). Q17 is asked before step 5 is built.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build made from b333de5. Two check starts on the development machine reached the main menu without a warning. The second had the opening at the main menu switched on for that one start, and the sound output opened there in 902 ms.
- The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The tour of round 131 waits, by the owner's word of round 140. Q71 is asked again when it is taken up.
- 4870 tests pass.
- Not verified yet, from this round: the five new sound files (E15 to E19); in the game the calm pace, the quiet before a sweep, the arena's lists, a round's beginning and four at once (S27, S28, S31 to S33); pulses kept over a restart (A13).
- Not verified in the game yet, from earlier rounds: the beacon among pulses, things in pulses and a battle with pulses (S29, S30, F13); Puluc's waiting pawns (B10) and Period at a board (B2); the level row (P29); in the smithy W1 to W8 and W10; the rest of the trade (T8, T9, T10) and a barter (X28); the translation's fourth to sixth families (X26, X27, X29 to X32); a battle's keys and S26; the trainers' words (S25); "Commanding:" (F11); the rest of the campaign options (A12, P28); the words of a tab and the game's full stop of round 132; and the tour.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. Without the game: the five sound files in `dist\sound-auditions\listen next`, with `questions.txt` beside them (E15 to E19).
2. With pulses on, in a town or a tavern: the calm pace (S27), a sweep's first sound (S28), the beacon among them (S29), things (S30), a crowd (S33).
3. In an arena: the lists before and after you join a round (S31), and the moment a round begins (S32).
4. After a restart with pulses left on: A13. In a battle with your own troops: F13.
5. At a tavern's board: Period, for the whole board (B2). Then Puluc, after a roll, with a pawn still beside the track (B10).
6. On the character sheet: the row below the hero (P29).
7. In a town's smithy: W4, then with the materials W10, W1 and W3, and with hardwood W7, W2, W5, W6 and W8.
8. In a battle: F11, F12, F2, F5, F6 and F1. In a scene: S26. In a market: T8, T9 and T10, and a barter (X28).
9. With the game in another of its languages: X21 to X27 and X29 to X32, in the second part.
10. Elsewhere: M13 on the map; S24 wherever a walk stops; A8, A9, A2 and S4 from the main menu and the options; T5, T3, S19, S3, B6 and B7 in a town; M10, P15, P18, P19, P8 and X13 from the map.

## Next

1. The owner's answers on the five files decide how long the calm pace is, and whether the townspeople's sound itself is changed (Q76).
2. The next log with a slow opening says which part of the step took the time. After that the opening at the main menu is decided (Q75).
3. The next "Way to" line that ends in "none" says where its faces lie. The mend follows it.
4. Puluc's waiting pawns, on the owner's word. B10 first says what the mod does there now.
5. The small things of the logs, when the owner wants them: the two hero names on a companion's perk pick; "Paused." beside a town; the words of the discard pile and of loot.
6. The tour's first full run, when the owner takes it up, with Q71 answered first.
7. The translation's next family, from the words still English that the backlog keeps.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
