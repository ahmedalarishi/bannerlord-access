# Round 129: the first log under Documents, and the plan's fifth step

Started 2026-12-09. State: open.

## The owner's notes

Given in the assistant's words, as always.

1. The three things named after round 128 were tested: a session with the build, a walk in a tavern with the seats and with M, and a fight with the sweep of enemies and the order panel.
2. The campaign start screen that Sandbox opens was tried as well. The owner takes it that it had not been tested before.
3. The word to go on with the plan's next steps, once the logs are read.

## How the round is cut

It is too big to check in one go, and that is said first. Three parts, each pushed when it is whole:

1. The report from the game: the log held against each note, and what the log shows to be wrong, mended.
2. The plan's step 5, first half: how the mod's words can be translated. Research.
3. The plan's step 5, second half: an unattended tour in the game. Research.

## Progress

The session ended while part 1 was being worked on. No code has changed yet. Nothing of this round is pushed.

What the log showed, read whole. It is one session with the build of commit 15e65bc, and the first log written under Documents:

- The file lay where round 126 put it. `tools/log-privacy.ps1` found no folder of the user's own and no sound device in it. Its last line counts no log line over 1 ms on the game's thread.
- One warning: the sound output took four seconds to open, 3689 ms of 4071 in the step that opens the device.
- Shown by the log: the place of the file (A10); twelve bracket presses that went twelve steps through a tavern's seats (S23); sixteen sweeps of "Hostile", each with its line (F13); the first bracket press of a fight under "Hostile", with an arena's spectators under "Neutral" (the first half of F1).
- The campaign start screen (A4) is shown for the most part: both starts, Space, Enter, Left and Right on the selectors, Fast Mode, the seed, the toggles. Not seen: Period there, and Escape back a stage.
- Not shown: the order panel (F2 to F6). The fight was an arena practice fight, and no order panel was opened. Step 6 of the plan keeps waiting for it.
- S24: 72 "Way to" lines, 13 of them with another way for the body's width. None came from a spot where a walk stopped.

Wrong, with the cause found and nothing built yet:

- "You are struck down." was spoken at each start of a practice round. The game fades the player's character out there and puts a new one in: `ArenaPracticeFightMissionController.StartPractice`, read from the game's code, v1.5.7. The removal arrives with the state Routed, and the mod says "struck down" for every state but Unconscious. The mending: a pure builder under `src/BannerlordAccess/Services` that speaks for Killed and Unconscious only, tests first. The count in `tests/BannerlordAccess.Tests/Repository/GameFacingTextTests.cs` then goes down by two.

Seen in the log and not looked into yet:

- The leaderboard's name is spoken twice when it opens.
- On the campaign start screen a start's row ends in its description, a period, a comma and the position. The culture rows say the position first.
- The advanced options' Type row goes from 1 of 7 to 5 of 7 on one press. Whether the game holds three choices back is to be read from its code.
- Escape on the culture stage: "Pause menu" is spoken on the way back to the main menu, and once the campaign start screen's opening line as well.
- A hint of the game comes up when the scenario "2 Faction War" is chosen. What it says was not read.
- The practice fight's own panel has no reading in the mod.
- "No walkable path" one meter from a fighter at the arena's edge.
- In the arena a read of the beacon's course took 1.96 ms on average over 105 reads, 9.78 ms the longest.

Still to do in part 1: the mending above, the items of the list, the field tests and the status. The log in the old place is still there: its removal has the owner's word and is not done.

Parts 2 and 3 have not begun.
