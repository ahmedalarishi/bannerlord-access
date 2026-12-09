# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 127 is done and pushed. Its record is `docs/history/0113-0199/round-0127-no-account-and-no-device-in-the-log.md`.
- The mod's log names no Windows account and no sound device, by the owner's word. That answers question Q60.
- A path into one of the user's own folders is written by a short name, in every line: `%USERPROFILE%` for the user's folder, `%APPDATA%` for the roaming app data folder, `<Documents>` for Documents. The last two are the assistant's choice within the owner's word: a Documents folder that a cloud service keeps can carry an employer's or a school's name.
- The line on the sound output names no device. Where the sound library's words named one, `<sound device>` stands.
- New: the log's first line says when the session before could not be kept.
- The setup program's own log follows the same rule. That was not asked for. It is the choice that is easiest to undo, and it is put to the owner.
- A check start now fails on a log that names a folder of the user's own or a sound device. `tools/log-privacy.ps1` looks, from outside the mod, and prints line numbers and kinds only.
- Verified on the development machine, by four check starts. The real build with the sound check: no warning, the settings file in the roaming folder written with `%APPDATA%`, nothing private found. With a fault planted, every line going into the file as it came: the check start named the one line, printed none of the log, and failed. Then the real build twice more, with no warning and nothing private.
- The tests came first: 3566 pass. Each new rule was then broken on purpose in a scratch clone. Of 82 breaks 76 were caught at once. Five were not: each got a test, and a second pass of seven breaks was caught whole.
- Measured: the shortening costs a short line 0.05 microseconds, and an exception's text of 2,076 characters 3.7, on the Release build.
- What the rule does not reach, and the manual says so: the folder the game is installed in, where a player chose one with a name in it, and the names in the player's game, which the mod speaks.
- A privacy matter, told and not yet acted on: the sound library keeps a log of its own in the game's folder. It names every sound device, and it holds a full path into the roaming app data folder. Nothing sends it anywhere. It is question Q61.
- The privacy scan before the push named eight made-up values in the round's tests. They are false alarms and stand in the list of accepted findings, each with its reason.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build made from the commit 15e65bc. The commits after that one change documents, one test file and the list of accepted findings; the mod's code is as that build has it. It passed the check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The log of the owner's last session still lies in the old place, the local app data folder. Nothing writes there any more.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. After any session with this build: the log under Documents, and the manual's way to it through the Run dialog (A10). That log is also the first of a player's that is looked through for a folder of theirs and for a sound device.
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

1. The owner's next session writes the first log of a player's under Documents. It is read there and looked through by the script. Then the log in the old place is deleted: the owner's word for that is given.
2. Question Q61, the sound library's own log, and the owner's word on the setup program's log.
3. Charcoal decides the rest of the smithy's field tests, and with them its wording and the length of its lines.
4. A second look at the three sounds for people, when the owner wants it: they are a good start and not final.
5. The log's "Way to" lines decide whether the path keeps the body's width from walls and fences.
6. Of the plan, steps 5 to 8 are left: the two pieces of research, the mission behavior, the wiring, the screen builders. `docs/PLAN-2026-12.md` has their state.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
