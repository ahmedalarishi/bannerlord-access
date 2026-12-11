# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 135 is built and waits for the owner's check in the game: the plan's step 6, the mission behavior. Its record is `docs/history/0113-0199/round-0135-the-mission-behavior.md`. It is a refactor, so it stands on the branch `refactor/mission-behavior`, which is pushed as a backup and merged into `main` after the check.
- Nothing a player hears is meant to change. The keys of a scene are read by a key table over the tested input seam, and the fight's keys by a second one. A guard holds every read of the game's keyboard to the seam's adapter; two other files keep theirs, each with its reason.
- The scene's class was cut by job into seven parts beside it, each moved whole first: from 2,216 lines to 401. Scripts compared every moved member with the one before, and none was lost.
- The words the scene speaks come from builders under `src/BannerlordAccess/Services`, word for word, held by 47 new tests. The guard over sentences in the game-facing code went from 36 to 16.
- The tests came first: 4347 pass. Each new rule was broken on purpose in a scratch clone: 66 rules, all caught in the end. Four were caught only after the scene key table's tests got the cases they lacked.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the branch's build, made from 7153fda. The commits after it change no code of the mod, only its tests and documents. It passed a check start. Its log's second line names it.
- The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The tour of round 131 waits for a save that names the new Harmony. Its first full run, on the owner's word at that time.
- Not verified in the game yet: the branch of round 135, the trainers' words (S25), "Commanding:" (F11), the rest of the campaign options (A12, P28), the words of a tab and the game's full stop of round 132, and the tour of round 131.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. The branch's check, which decides the merge. In a town, about a quarter hour: every key of a scene once, as the manual's key reference lists them under "In a scene", F on a seat among them. On a horse: F, then M until "Horse on course." One fight: the swings and the block; in a battle, Backspace and Ctrl plus O. All of it should sound and read as it did.
2. In the tutorial's training field: the trainers in the Friendly and the Hostile lists (S25).
3. In a battle: the digits and "Commanding:" (F11); Charge, then Follow Me, by ear (F12); with archers and a captain, Backspace (F2); Ctrl plus O (F5); the transfer's keys (F6); the first bracket press on a mounted and on a fleeing enemy (F1).
4. On the map, the rest of the campaign options (P28). In a new campaign, Period on Ironman Mode, and Escape (A12).
5. With the game in another of its languages: the row words and the words of an option (X21 to X23), the words of a tab (X24), and in Japanese or Chinese the game's full stop (X25). All in the second part.
6. In a trade: the filter row (T8), and the last one of an item (T9).
7. On the map: one tap of PageDown from the closest view (M13).
8. From Sandbox, the campaign start screen: Period on a group's name, and Escape back to the starts (A4).
9. Wherever a walk stops: M once on that spot (S24). The manual's way to the logs through the Run dialog (A10).
10. In a town's smithy, with nothing in hand: W1, W3, W4. With hardwood: W7, then W2, then W5, W6, W8, W10.
11. At the main menu: A8, A9 and A7. On the options screen: A2, then a walk with the path beacon (S4).
12. In a town: T5, T3, S19. In a tavern: S3, and at the board B8, B2, B6, B7.
13. From the map: M10, P18, P19, P7, P15, P17, P20, P23 to P25; in a barter, X13. Once in a kingdom: X2, X17 to X20, and army management (X14).

## Next

1. The owner's check of the branch's build. On their word the branch is merged into `main` without a merge commit, and pushed. Then the branch is deleted, and so is the local branch that keeps its commits as they were before the rebuild.
2. The owner's check of the trainers (S25) and of "Commanding:" (F11), and the ear on the line of Charge (F12).
3. The tour's first full run, once a save names the Harmony the game loads. Then its findings.
4. The translation's next family: the short pieces glued to a row, such as ", locked", with the fallbacks "Category", "Unknown" and "Unnamed". `docs/BACKLOG.md` has it.
5. After the merge, step 8 of the plan, the last: the five screens that still call the game's reads directly, family by family. The backlog's standing test of the manual's key reference can be built now as well.
6. Charcoal decides the rest of the smithy's field tests. The log's "Way to" lines decide whether the path keeps the body's width (S24).

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
