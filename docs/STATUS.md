# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 125 is built and waits for the owner's check in the game: the plan's step 3, the sound systems share their wait for the sound output and the making of their sounds. Its record is `docs/history/0113-0199/round-0125-the-sound-systems-share-one-piece.md`. It is a refactor, so it stands on the branch `refactor/sound-supply`, and that branch is merged into `main` after the check. The branch is pushed as a backup, by the owner's word, as every later refactor branch will be.
- Nothing a player hears has changed, and no line of the log. The proof: the tests now hold the three systems' log lines word for word, and the whole suite was run with the three systems as they were before the round. 3448 of 3453 tests passed. The five that failed test the two things that were changed on purpose, named below.
- What is shared: the path beacon, the sweep and the hearing quiz each waited for the sound output in code of their own. The beacon and the sweep also each had their sounds made away from the game's thread, and each took a cue by its name. Two small parts do that now.
- The options screen's sound preview stays as it is. It keeps nothing about the output, so nothing of it was a copy. The owner asked for the cleaner of the two ways, so the other way was built once in a scratch clone: it takes one statement out of the screen, and it makes the screen engine and the sound code name each other. `docs/DECISIONS.md` has it.
- The one new rule: an asking for the sound output that throws has ended. The beacon switches off as when the output does not open, the sweep answers in words on the next frame, the quiz's key works again. Before, each was left waiting for good. In the game it can happen only where the sound check cannot start its opening.
- Mended on the way: a hearing quiz that a check start opens without keys kept that mark when its output did not open. And the check start script now refuses the quiz and the options screen in one start, which could never pass.
- The tests came first. Every new rule was then broken on purpose in a scratch clone: 104 breaks, all caught. A first run had found 11 rules that no test held; each has a test now.
- Measured on the way: the sound library loads slowly only at the first start after a deploy has written its file again, 462 to 1265 ms at four such starts, and 48 and 8 ms at two later starts with no deploy in between. A deploy writes that file anew each time, though the file is always the same. Whether the four seconds that the output once took at a first scene's start were such a first load is not known: that log is from before the line that names each step.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the branch's build, made at the end of round 125 from the commit 1081bb0. The commits after that one change documents only. It passed the check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done. The two logs from before round 124's move still lie in the game's folder, and nothing writes to them. They are deleted after the owner's next session: "Next" has it.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. The branch's check, which decides the merge. At the main menu: the hearing quiz on Ctrl plus Shift plus F11, a few directions, Escape. Then in one town: F11 twice for the sound check, a target tracked with Equals and the beacon on Ctrl plus M, and a sweep on Slash. All of it should sound and read as it did.
2. In a town's smithy, with nothing in hand: Q and E between the tabs (W1), a size row held down and with Shift (W3), F1 and then Period on the Blade row (W4), the choice of a smith (W9), Period on a weapon in the smelting list (W11).
3. In a trade: Period on an item with a quality word in its name (T6).
4. With hardwood: the Refine tab makes the charcoal (W7). Then W2 first, Enter on a blade: nothing may be forged. Then the forge, the smelt, an order and the finished weapon's window (W5, W6, W8, W10). A saved game before the visit costs nothing.
5. In a town: what the kinds of sound tell you in a sweep (S20), and the beacon during a sweep (S22). In a tavern: seats close together with the brackets (S23). Wherever a walk stops: M once on that spot (S24).
6. On the map: PageUp and PageDown held to the two ends (M7), Shift plus G on open sea (M6).
7. At the main menu: the hearing quiz closed by its own keys (A8), and the four sounds of a sweep on the options screen (A9).
8. In a town: a lord's party on the settlement panel, with its actions (T5); a person with a quest, and Space on a number (T3). A barber (S19).
9. In a tavern: the arrow turn (S3). At the board: How to Play and its pages (B8), Period and Home (B2), B6 and B7.
10. On the options screen: the sound rendering set to the mod's own head model (A2), then a walk with the path beacon through it (S4).
11. From the map: the appearance screen's Reset and Hair (P18, P19), the character sheet (P7, P15), the clan screen (P17, P20, P23 to P26); in a barter, X13. At the main menu, a new campaign's appearance stage (A7).
12. In a fight: the first bracket press (F1), Shift plus Slash (F13), and the order panel on Backspace (F2 to F6).
13. Once in a kingdom: the kingdom screen's tabs and its election popup (X2, X17 to X20), and army management (X14), in a siege too.

## Next

1. The owner's check of the branch's build. On their word the branch is merged into `main`, without a merge commit, and pushed.
2. The first sound of the owner's next session opens the sound output. Its line in the log names each step, and so says whether a first load of the library after a deploy is what held the opening for seconds. The log's last line says whether the log needs a thread of its own. Once that log has been read from its new place, the two old logs in the game's folder are deleted, by the owner's word. The sound library's own log stays there.
3. Charcoal decides the rest of the smithy's field tests, and with them its wording and the length of its lines.
4. A second look at the three sounds for people, when the owner wants it: they are a good start and not final.
5. The log's "Way to" lines decide whether the path keeps the body's width from walls and fences.
6. Of the plan, steps 5 to 8 are left: the two pieces of research, the mission behavior, the wiring, the screen builders. `docs/PLAN-2026-12.md` has their state.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
