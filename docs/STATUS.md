# Status

Where things stand. This page is replaced at the end of every round and never added to. The details are in the round's record.

## Now

- Round 131 is done and pushed. Its record is `docs/history/0113-0199/round-0131-the-tour.md`.
- The tour is built: `tools\smoke-start.ps1 -Tour`. It continues the latest save, opens the screens reached from the map, walks their rows into its own log, and speaks nothing. A belt refuses any save while it runs, and the check start holds the saves and settings to a snapshot.
- Its first run stopped at the main menu, on the game's question "Module Mismatch". Steam had updated the Harmony module in the Workshop after the last save. The tour answers no question, so it stopped, and nothing changed. By the owner's word it waits for a save that names the new Harmony.
- So the owner's next load asks that question once. A save made after it lets the tour run, on the owner's word at that time.
- The words a row is built from, and the words of an option, are now in every language the game has: 11 new languages beside German, each in a commit of its own. Their words are a first try; a native speaker checks them before a release carries them.
- In German the kinds of an option are German too since this round: "Umschalter", "Auswahl", "ein" and the others.
- The sound library's log is read right where two of the library's threads wrote at once. A damaged line is counted and noted, and no warning is spoken for a line the damage may have taken.
- The tests of the remaining screens now hold their fakes to the game's types.
- The tests came first: 3886 pass. Each new rule was then broken on purpose in a scratch clone: 62 breaks for the tour, all caught in the end, six of them after their tests were mended; and 18 for the log, all caught.
- The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802. The mod is built against that version and does not run on an older one.
- In the game's folder that the owner tests with: the build made from d658073. The commits after it change documents only. It passed a check start. Its log's second line names it. The settings file there has the attack timing log switched on, since round 103. It comes out when the timing work is done.
- Not verified in the game yet: anything built in round 131.

## What can be tested now

The whole list is `docs/FIELD-TESTS.md`, ordered by where you are in the game, with its second part, `docs/FIELD-TESTS-SPECIAL.md`. First in line:

1. With the game in another of its languages: the row words and the words of an option (X21 to X23, in the second part).
2. In a trade: the filter row (T8), and the last one of an item (T9).
3. On the map: one tap of PageDown from the closest view (M13).
4. From Sandbox, the campaign start screen: Period on a group's name, and Escape back to the starts (A4).
5. In a battle, not at an arena: the order panel on Backspace (F2 to F6), and the first bracket press on a mounted and on a fleeing enemy (F1).
6. Wherever a walk stops: M once on that spot (S24). The manual's way to the logs through the Run dialog (A10).
7. In a town's smithy, with nothing in hand: W1, W3, W4. With hardwood: W7, then W2, then W5, W6, W8, W10.
8. At the main menu: A8, A9 and A7. On the options screen: A2, then a walk with the path beacon (S4).
9. In a town: T5, T3, S19. In a tavern: S3, and at the board B8, B2, B6, B7.
10. From the map: M10, P18, P19, P7, P15, P17, P20, P23 to P25; in a barter, X13.
11. Once in a kingdom: X2, X17 to X20, and army management (X14).

## Next

1. The tour's first full run, once a save names the Harmony the game loads, on the owner's word at that time. Then its findings.
2. Step 7 of the plan, the wiring, on its own branch, checked by the owner in the game before it is merged.
3. The translation: the words of a tab, the next family. Beside it, from this round: the game's own full stop in Japanese and Chinese, and the mod's signs that NVDA's Japanese would speak.
4. Step 6 waits for a battle with the order panel (F2 to F6).
5. Charcoal decides the rest of the smithy's field tests. The log's "Way to" lines decide whether the path keeps the body's width (S24).

## What awaits the owner's word

`docs/OPEN-QUESTIONS.md`. None of it blocks the present work.
