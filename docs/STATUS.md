# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 133 is done. Its record is `docs/history/0113-0199/round-0133-the-campaign-options-screen.md`.
- The owner went through every point of the wiring's check in the game, and the wiring is on `main` and pushed: one place builds the mod's parts; one clock; one way to write a line once; one way in for the patches; the folders in one order.
- The campaign options can be changed now, from the map's pause menu and at the last stage of character creation. Each row says its kind and value. Left and Right change it through the game's own setters, and the options a change moves are named or counted after it. Space switches a toggle or presses a button; Period reads the description.
- The tests came first: 4147 pass. Each new rule was broken on purpose in a scratch clone: 26 breaks, all caught.
- The owner's log showed two field tests: a door chosen from the list (S15), and the view put on the path after the horse's turn (H5). Both left the list.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build of round 133, made from cbb0e02. The commits after it change documents only. It passed a check start. Its log's second line names it.
- The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- The tour of round 131 waits for a save that names the new Harmony. Its first full run, on the owner's word at that time.
- Not verified in the game yet: the campaign options of round 133, the words of a tab and the game's full stop of round 132, and the tour of round 131.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. On the map, the campaign options from the pause menu (P28). In a new campaign, the last stage of character creation (A12).
2. In a battle, not at an arena: the order panel on Backspace (F2 to F6), and the first bracket press on a mounted and on a fleeing enemy (F1).
3. With the game in another of its languages: the row words and the words of an option (X21 to X23), the words of a tab (X24), and in Japanese or Chinese the game's full stop (X25). All in the second part.
4. In a trade: the filter row (T8), and the last one of an item (T9).
5. On the map: one tap of PageDown from the closest view (M13).
6. From Sandbox, the campaign start screen: Period on a group's name, and Escape back to the starts (A4).
7. Wherever a walk stops: M once on that spot (S24). The manual's way to the logs through the Run dialog (A10).
8. In a town's smithy, with nothing in hand: W1, W3, W4. With hardwood: W7, then W2, then W5, W6, W8, W10.
9. At the main menu: A8, A9 and A7. On the options screen: A2, then a walk with the path beacon (S4).
10. In a town: T5, T3, S19. In a tavern: S3, and at the board B8, B2, B6, B7.
11. From the map: M10, P18, P19, P7, P15, P17, P20, P23 to P25; in a barter, X13. Once in a kingdom: X2, X17 to X20, and army management (X14).

## Next

1. The owner's check of the campaign options in the game: P28 and A12.
2. The tour's first full run, once a save names the Harmony the game loads. Then its findings.
3. The translation's next family: the short pieces glued to a row, such as ", locked", with the fallbacks "Category", "Unknown" and "Unnamed". `docs/BACKLOG.md` has it.
4. Step 6 waits for a battle with the order panel (F2 to F6). Step 8 takes the five screens that still call the game's reads directly, family by family.
5. Charcoal decides the rest of the smithy's field tests. The log's "Way to" lines decide whether the path keeps the body's width (S24).

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
