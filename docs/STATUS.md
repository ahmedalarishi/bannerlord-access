# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 126 is done and pushed. Its record is `docs/history/0113-0199/round-0126-the-log-a-check-start-hid.md`.
- Round 125's refactor is merged. The owner checked the branch's build in the game, the log of that session holds no warning, and the branch went into `main` and was deleted. The plan's step 3 is done.
- The mod's log has moved, by the owner's word. It lies under Documents, in the game's folder there, in `BannerlordAccess\Logs`, beside the saves. The mod asks the game for that place. Where the game names none, or the folder cannot be used, the log lies in the game's folder and warns of it. The manual's Troubleshooting says how a player gets there.
- Why it moved: since round 124 the log lay in the local app data folder. The desktop app that a session's tools run in is a packaged app, and Windows gives such an app a private copy of the app data folders. Every check start wrote its log into that copy, where it hid the owner's log from the tools under the same name. Round 124's check of the place had seen only the copy. `.claude/rules/tools.md` has the rule that follows.
- A check start now writes its log into a folder of its own, which it names to the mod for that one start. A player's two logs stay as they are.
- Verified on the development machine, by five check starts. In its own folder: no warning, and the owner's log kept its bytes. As a player's session: the log lay under Documents, with no line about its place. With a fault planted in the build: the check start reported the warning and failed, and as a player's session the log fell back into the game's folder with its warning. Then the real build again, with no warning.
- The tests came first: 3465 pass. Each new rule was then broken on purpose in a scratch clone: 37 breaks, all caught.
- Measured before the choice: a folder that a cloud service keeps does not hold a line of the log. Of 504 lines the longest took 3.7 ms. `docs/DECISIONS.md` has the numbers and the places that were weighed.
- From the owner's session: the kinds of sound in a sweep could be told apart in a tavern, and twelve in a row were not too much (S20, confirmed by the owner). The beacon went on during a sweep (S22, shown by the log). The sound output opened in 969 ms, 732 of them the library's first load after a deploy. The log counted no line over 1 ms on the game's thread.
- A privacy matter, told and not yet acted on: the mod's log names the player's Windows account, through a path inside the user's profile. One line holds such a path whenever the sound output opens, and a warning's reason can hold one. It is question Q60.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build made from the commit 3e85973. The commits after that one change documents and one test file; the mod's code is as that build has it. It passed the check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The log of the owner's last session still lies in the old place, the local app data folder. Nothing writes there any more.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. After any session with this build: the log under Documents, and the manual's way to it through the Run dialog (A10).
2. In a town's smithy, with nothing in hand: Q and E between the tabs (W1), a size row held down and with Shift (W3), F1 and then Period on the Blade row (W4), the choice of a smith (W9), Period on a weapon in the smelting list (W11).
3. In a trade: Period on an item with a quality word in its name (T6).
4. With hardwood: the Refine tab makes the charcoal (W7). Then W2 first, Enter on a blade: nothing may be forged. Then the forge, the smelt, an order and the finished weapon's window (W5, W6, W8, W10). A saved game before the visit costs nothing.
5. In a tavern: seats close together with the brackets (S23). Wherever a walk stops: M once on that spot (S24).
6. On the map: PageUp and PageDown held to the two ends (M7), Shift plus G on open sea (M6).
7. At the main menu: the hearing quiz closed by its own keys (A8), and the four sounds of a sweep on the options screen (A9).
8. In a town: a lord's party on the settlement panel, with its actions (T5); a person with a quest, and Space on a number (T3). A barber (S19).
9. In a tavern: the arrow turn (S3). At the board: How to Play and its pages (B8), Period and Home (B2), B6 and B7.
10. On the options screen: the sound rendering set to the mod's own head model (A2), then a walk with the path beacon through it (S4).
11. From the map: the appearance screen's Reset and Hair (P18, P19), the character sheet (P7, P15), the clan screen (P17, P20, P23 to P26); in a barter, X13. At the main menu, a new campaign's appearance stage (A7).
12. In a fight: the first bracket press (F1), Shift plus Slash (F13), and the order panel on Backspace (F2 to F6).
13. Once in a kingdom: the kingdom screen's tabs and its election popup (X2, X17 to X20), and army management (X14), in a siege too.

## Next

1. The owner's next session writes the first log of a player's under Documents. Once it has been read there, the log in the old place is deleted, on the owner's word.
2. Question Q60, the account's name in the log: it wants an answer before the first release.
3. Charcoal decides the rest of the smithy's field tests, and with them its wording and the length of its lines.
4. A second look at the three sounds for people, when the owner wants it: they are a good start and not final.
5. The log's "Way to" lines decide whether the path keeps the body's width from walls and fences.
6. Of the plan, steps 5 to 8 are left: the two pieces of research, the mission behavior, the wiring, the screen builders. `docs/PLAN-2026-12.md` has their state.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
