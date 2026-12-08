# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 124 is finished: the first visit to the smithy, read from its log. Its record is `docs/history/0113-0199/round-0124-first-visit-to-the-smithy.md`. Round 125 is next, by the owner's word: the plan's step 3, one shared piece for the sound systems, on the branch `refactor/sound-supply`.
- The smithy spoke on its first visit: the tabs, the pieces with their differences, the orders, the choice of the smith, the smelting list. Nothing could be forged, smelted or refined yet. Forging and smelting take charcoal, and charcoal is refined from hardwood.
- Mended: Period on an item begins with the name its row has, quality word included. That holds on the trade screen and in the smelting list. The game's own tooltip there names the plain item.
- The log showed three field tests as done: G at a town's gate with time paused, the tavern and back to the town's menu, and Shift plus Slash where no enemy is.
- Each Slash starts the sweep over, as the manual says.
- The mod's log moved. It lies in the user's local app data folder, under `BannerlordAccess\Logs`, and no longer in the game's folder. One line of the log had held the game for 214 ms. A probe showed that this can happen where the game lies on a slow drive. The manual says how to get to the log.
- The log's last line counts the lines that kept the game waiting. The next session's count says whether the log needs a thread of its own.
- The sound output took four seconds to open at the first scene's start. The mod said so, and the sweep waited for it. It is the third sighting, and the cause is not known. Its line in the log now says what each step of the opening took. At two check starts, loading the library file took most of it: 1145 of 1508 ms, then 1265 of 1626.
- The tests came first. Every new rule was then broken on purpose in a scratch clone.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build was made at the end of round 124 and passed the check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done. The logs from before the move still lie in the game's folder, and nothing writes to them.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. In a town's smithy, with nothing in hand: Q and E between the tabs (W1), a size row held down and with Shift (W3), F1 and then Period on the Blade row (W4), the choice of a smith (W9), Period on a weapon in the smelting list (W11).
2. In a trade: Period on an item with a quality word in its name (T6).
3. With hardwood: the Refine tab makes the charcoal (W7). Then W2 first, Enter on a blade: nothing may be forged. Then the forge, the smelt, an order and the finished weapon's window (W5, W6, W8, W10). A saved game before the visit costs nothing.
4. In a town: what the kinds of sound tell you in a sweep (S20), and the beacon during a sweep (S22). In a tavern: seats close together with the brackets (S23). Wherever a walk stops: M once on that spot (S24).
5. On the map: PageUp and PageDown held to the two ends (M7), Shift plus G on open sea (M6).
6. At the main menu: the hearing quiz closed by its own keys (A8), and the four sounds of a sweep on the options screen (A9).
7. In a town: a lord's party on the settlement panel, with its actions (T5); a person with a quest, and Space on a number (T3). A barber (S19).
8. In a tavern: the arrow turn (S3). At the board: How to Play and its pages (B8), Period and Home (B2), B6 and B7.
9. On the options screen: the sound rendering set to the mod's own head model (A2), then a walk with the path beacon through it (S4).
10. From the map: the appearance screen's Reset and Hair (P18, P19), the character sheet (P7, P15), the clan screen (P17, P20, P23 to P26); in a barter, X13. At the main menu, a new campaign's appearance stage (A7).
11. In a fight: the first bracket press (F1), Shift plus Slash (F13), and the order panel on Backspace (F2 to F6).
12. Once in a kingdom: the kingdom screen's tabs and its election popup (X2, X17 to X20), and army management (X14), in a siege too.

## Next

1. Round 125: the sound systems share one piece. It changes nothing a player hears. The owner checks the branch's build in the game before it is merged.
2. Charcoal decides the rest of the smithy's field tests, and with them its wording and the length of its lines.
3. A second look at the three sounds for people, when the owner wants it: they are a good start and not final.
4. The log's "Way to" lines decide whether the path keeps the body's width from walls and fences.
5. The next session's log decides two more things: its last line, whether the log needs a thread; the sound output's line, which step holds its opening.

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
