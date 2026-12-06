# Round 120: the owner's report on round 119's build

Started and finished 2026-12-06. State: finished.

The owner played with the build of round 119's end and sent notes on what worked. This round holds each note against the log of that session and against the field-test list, and makes the one change the notes ask for.

## The owner's notes

Given in the assistant's words, as always, under the owner's own numbers.

1. The mod's options screen opens as it should, so its test can leave the list.
2. The owner asks for the mod's sounds screen to move to Ctrl plus Shift plus F11.
3. The letter h types as a letter in text fields.
4. W, A, S and D pan the camera on the campaign map.
5. Period on a spot of the map says its travel penalty and the nearest settlement.
6. Shift plus G travels to such a spot.
7. Period with the camera on the party also says its details and its speed.
8. Shift plus G with the camera on the party says that it holds its position.
9. PageUp and PageDown change the camera's height on the map.
10. A tutorial hint seemed to repeat less while the party was overburdened. The owner asks for a check in the log.
11. G and Space on the map follow round 119's change to time.
12. Going to the tavern district and back to the town's menu speaks the menu's title at once.
13. The popup of a party on the settlement panel was tried. The owner asks for its lines to be checked for a space before the colon.

The owner asks that every note be held against the log and the field tests.

## Progress

1. The record: opened. The owner's two logs were set aside before anything started the game.
2. The log of the owner's session, held against each note: the build of round 119's end, one session, with no warning or error.
   Note 1: the options screen opened on Ctrl plus F11 three times, and each time it closed and gave the keyboard back. A1 leaves the list, confirmed by the owner; its other half named the hearing quiz's key, which note 2 moved.
   Note 3: the encyclopedia's search echoed each letter typed, h first, and said nothing else. A5 leaves, confirmed by the owner.
   Notes 4 to 9: the log shows M1, a short line each time the camera stopped; M2, a forest's penalty and the nearest settlement; M3, the party's speed breakdown; M4, "Traveling there"; M5, "Holding position."; and of M7 only "Camera height N percent." at each press. M1 to M5 leave. M7 keeps the two ends of the zoom and the faster pan.
   Note 10: the Overburdened hint was spoken once, and its two repeats were held back, each with a "stayed quiet" line. M11 leaves. The encyclopedia's search hint was spoken at both openings of the encyclopedia, because the Overburdened hint came in between: as round 89 built it, a hint is held back only when it is the one last spoken.
   Note 11: Space said "Time flowing." and "Paused." in turn, and G travelled while time flowed. M12 leaves.
   Note 12: from the tavern district's menu, "Back to town center" spoke the town menu's title. T1 is about the tavern itself, the scene, which this session did not enter. T1 stays, worded more clearly.
   Note 13: the militia's popup read "Food: 0", "Speed: 1.00" and "View Distance: 6", and the player's own party's "Food: 147.13", with no space before a colon. T6 leaves.
   Also shown: Ctrl plus Period on the player's own party on the panel opened its leader's page. That part leaves T3.
   Seen and left alone: after Close in a party's popup, the log's "Activated" line names no row, since that line holds what the action said, and Close says nothing itself. The 11 slow key presses: loading a save, 1369.5 ms; opening the saved games, 129.3 ms; Ctrl plus Period to the encyclopedia, 64.4 ms; Period on the map, 45.8 ms; the other seven between 8.0 and 14.1 ms.
3. The question, put with the question dialog. Note 2's sounds screen is the hearing quiz: it moves from Shift plus F11 to Ctrl plus Shift plus F11, still at the main menu only, and Shift plus F11 does nothing.
4. The change, the tests first: the hearing quiz on Ctrl plus Shift plus F11 (fc85874), with the manual, the decisions, and A8 for the game.
5. The field tests follow the report: A5, M1 to M5, M11, M12 and T6 leave; M7 and T3 are narrowed; T1 is worded more clearly.
6. The round's end: 5 of 5 breaks in a scratch clone were caught, each by the tests named for it. The whole suite of 2837 tests passed, and each commit was built and tested by itself. The build was deployed, and its check start reached the main menu with no warning in the log.
   Nothing chosen while building waits for the owner. What the round changed waits for the game: A8.
