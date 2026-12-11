# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 137 is done: the plan's step 8 for the trade family, on its own branch, `refactor/trade`, pushed as a backup. Its record is `docs/history/0113-0199/round-0137-the-trade-family.md`. The owner's check on a trade screen decides the merge.
- On the branch, Period on a trade item reads the item popup through a seam, and the trade's and the barter's lists are cut into one small function a section. Nothing a player hears changes. Only spaces around the game's texts are trimmed now, as in the smithy.
- Breaking the moved code on purpose found 13 cases no test held. The tests have them now.
- Four screens still call one of the game's reads past a seam: the board game and three of the smithy's. Each comes with its family, on a branch of its own.
- On `main` since this round: the translation's fourth family, in all 12 languages. "locked", "unlocked" and "you" after a row's own words, the names in place of one the game does not give, and the tutorial's trainers. The branch holds it too.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build made from 550ea60, the branch's last code. The commits after it change no code of the mod. It passed a check start. Its log's second line names it.
- The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The tour of round 131 can run: the newest saves name the Harmony the game loads, v2.4.3.249, read in round 136. Its first full run waits for the owner's word at that time.
- 4410 tests pass.
- Not verified in the game yet: the branch's trade; the fourth family of the translation (X26, X27); a battle's keys and S26 since round 135; the trainers' words (S25); "Commanding:" (F11); the rest of the campaign options (A12, P28); the words of a tab and the game's full stop of round 132; and the tour of round 131.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. The branch, in a town's market. A trade: every row once, from the Filter row to the last slot; Left and Right on the Filter row (T8) and on the Equipment set row; Period on an item of theirs and on one of yours, its stats and then its trade rumors where there are any; Right to buy one, Left to give one back, and the last one of an item (T9); U on an item of yours, once in the civilian set. A barter, if one comes. Afterwards the log has no warning. This check decides the merge.
2. In a battle: a digit and "Commanding:" (F11); Charge, then Follow Me, by ear (F12); with archers and a captain, Backspace (F2); Ctrl plus O (F5); the transfer's keys (F6); the first bracket press on a mounted and on a fleeing enemy (F1). These also check round 135's keys in a battle.
3. In a scene: the keys that the log of round 135's check does not show, F on a seat among them (S26).
4. In the tutorial's training field: the trainers in the Friendly and the Hostile lists (S25).
5. On the map, the rest of the campaign options (P28). In a new campaign, Period on Ironman Mode, and Escape (A12, in the second part).
6. With the game in another of its languages: the row words and the words of an option (X21 to X23), the words of a tab (X24), the short words and the trainers (X26, X27), and in Japanese or Chinese the game's full stop (X25). All in the second part.
7. On the map: one tap of PageDown from the closest view (M13).
8. Wherever a walk stops: M once on that spot, then go around (S24). One stop is in a log now; more decide it. The manual's way to the logs through the Run dialog (A10).
9. In a town's smithy, with nothing in hand: W1, W3, W4. With hardwood: W7, then W2, then W5, W6, W8, W10.
10. At the main menu: A8 and A9. In a new campaign: A7, and from Sandbox A4, both in the second part. On the options screen: A2, then a walk with the path beacon (S4).
11. In a town: T5, T3, S19. In a tavern: S3, and at the board B8, B2, B6, B7.
12. From the map: M10, P18, P19, P7, P15, P17, P20, P23 to P25; in a barter, X13. Once in a kingdom: X2, X17 to X20, and army management (X14).

## Next

1. The owner's check of the branch on a trade screen; on their word, the merge into `main`, and the branch deleted.
2. Then step 8 for the smithy, then for the board game, each on its own branch with the owner's check on its screen.
3. The owner's check of a battle's keys and S26 since round 135, of the trainers (S25) and of "Commanding:" (F11), and the ear on the line of Charge (F12).
4. The translation's next family, as `docs/BACKLOG.md` lists it, by a subagent beside other work. A native speaker reads the words of all four families before a release carries them.
5. The tour's first full run, on the owner's word. A save can be an Ironman one: what the game does with such a save on the way out is read first.
6. The backlog's standing test of the manual's key reference can be built now. Charcoal decides the rest of the smithy's field tests. More stops of a walk decide whether the path keeps the body's width (S24).

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
