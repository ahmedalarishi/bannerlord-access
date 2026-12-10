# Round 130: the trial's build in the game

Started 2026-12-10. Finished 2026-12-10. State: done.

## The owner's notes

Given in the assistant's words, as always. They played one session with the build of the translation's trial, acc7029.

1. In the smithy they changed which smith works, and everything there worked.
2. In a trade, Period on a piece of equipment also gave its quality.
3. The campaign start screen that Sandbox opens: everything they tried seemed to work.
4. At the arena, Tab now speaks, and Ctrl plus O reads the practice fight's counts.
5. With the game set to German the mod spoke German in general. One English word was left, "selector".
6. On the map they went to the farthest view with Page Up and Page Down.
7. Shift plus G on water said that the party cannot go there.
8. They take it that some field tests are closed now, and ask that the log be held against the list for any others.

## What the log showed

- The two logs were copied aside first and read whole. The newer one is one session with the build acc7029: 1442 lines, no warning, no error, and no line over 1 ms on the game's thread. `tools/log-privacy.ps1` finds no folder of the user's own and no sound device in it.
- Confirmed by the owner and shown by the log: M6 (note 7), M7 (note 6), T6 (note 2), W9 (note 1), and F15 (note 4, Tab and Ctrl plus O with both counts).
- Shown by the log alone: A11, T7, W11, F14, P12, and the watch item of round 129 for a comma after a full stop. No row in the log has one.
- Narrowed to what the log did not show: A4 to Period on a group's name and Escape back to the two starts; W3 to a held key; W4 to Period on the Blade row; X21 to "deaktiviert", "ausgewählt" and "Überschrift".
- Note 5: 31 rows said their place in German, the game went back to English, and no line came from the translator's guards. "selector" stayed English because the trial left the kinds of an option out, as `docs/TRANSLATION.md` says.
- The watch list. The sound output opened slowly a fifth time: 2365 ms, 2181 of them loading the library. At the arena the beacon's course reads took 2.53 ms on average over 72 reads, the longest 19.72 ms; the later minutes averaged 1.08, 0.81 and 0.72 ms. Its targets move there, so it stays watched.
- Slow key presses: 28 lines. The 13 over 100 ms each came with the game's own work: a screen opening, a change of language, a load. Of the other 15, eight came with an action of the game too, such as a buy or a change in the smithy. The last seven, from 15 to 41 ms, asked nothing of the game but reads: Down on the main menu, in the trade and in the smithy, a bracket press on the map and in the scene, M, and Period in the trade. The log does not say how much of that went into reading the game's members.
- Looked into, no fault. The yes-or-no dialog was read twice: the second is an arrow key, which reads a screen without a list again. "You are down. The battle continues." twice: once for each of two action keys. "No objectives." on Ctrl plus O in the talk after a practice fight: the game's flag hides the panel then.
- A privacy finding, told to the owner first: the options screen's "Selected Adapter" row speaks the graphics card's model name, and the log writes every spoken line. `tools/log-privacy.ps1` does not look for it.

## Found in the game's code, v1.5.7

- The filters. ProcessFilter writes the game's own number into ActiveFilterIndex, and the prefab lays out the buttons in that order: Everything, Weapons, Shields and ranged, Armors, Mounts, Miscellaneous. The mod had Armors before Shields and ranged, so the row named the other one. In the log, "Filter: Shields and ranged" stood over helmets, capes and body armor. The tests' fake set only two of the six numbers.
- The last one. ProcessBuyItem and ProcessSellItem run ExecuteRemoveZeroCounts, which takes away every row whose count is 0, on both sides, and the item comes to the other side as a new row. With Ctrl held the game moves the whole stack. After a reset the game makes every row anew.
- The game names an item row by its StringId: the item's id and its quality's, the key of its lock list.
- The map camera. A wheel notch moves the height by a tenth of the sum of the present height and 20 (MapCameraView), so near the ground a step is small. The farthest height comes from the map's scene, not from the code.

## Not settled

The moment of the last Shawl. Ctrl plus Right bought it and the row said "stock 0". Left then said "You have none to give back.", and Down read the next item as 40 of 112, where the game's code would have moved it up to 39. No path in the code leaves the row with stock 0 and nothing on the player's side, and no error was logged. With the cursor's new rule the keys no longer depend on it, and T9 will show what happens now.

## What the owner decided

1. The German trial: `main` takes it now. The kinds of an option come later, as a family of their own.
2. The trade's cursor, after the game takes a row away: it stays where the row was, as in the smithy.
3. The graphics card's name in the log. The owner first asked whether the log is ever committed. It is not: it stays on the player's computer until they send it. Asked again with that answer, they chose to keep the name, for a diagnosis.
4. What comes next: the tour.
5. The camera's height near the ends: one decimal. The assistant applied it at both ends, below 1 and above 99, with 0.1 and 99.9 as the least and the most between the ends, since a step can be smaller than one decimal shows.

## What was done

- 29b8653: `main` takes the German trial, as a merge.
- 55da5ba: the filter row in the game's order, and a fake that sets all six numbers.
- 5b48314: the trade's tests stand on the base that fails on any warning, and their three fakes name the game types, so the contract test holds them. The fakes lacked the filtered flag and the twelve slots, which the builder reads; the tests had passed on the defaults.
- 936291c: every trade row has an identity. An item is its side and the game's StringId, so a reset keeps the cursor; every other row has a fixed name. A heading can carry an identity of its own.
- a93f07c: the camera's decimal near the ends.
- f11c844, 1024fea and 2d59473: the field tests; the decisions, the translation plan, the plan and the backlog; the field-report skill, which now names the folder of the sound library's log.

## How it was verified

- Tests first, each seen failing: two for the filters, four for the cursor, two for the camera. The whole suite: 3757 pass right after the merge, 3765 at the end.
- Each new rule broken on purpose in a scratch clone: 17 breaks, all caught. Two of the filter's order, eight of the identities, four of the camera's decimal, three of the fakes and their marks.
- Verified on the development machine: the deploy of the build from 2d59473, and a check start of it. It reached the main menu and the game closed by itself; its log of 33 lines has no warning, no error and nothing private. Each commit was built and tested by itself, the commits were compared, and the privacy scan ran before the push.
- In the game: nothing built in this round yet. T8, T9, M13 and the rest of X21 wait.

## Left open

- The moment of the last Shawl, above.
- The kinds of an option in German.
