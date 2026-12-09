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

All three parts are done and pushed. What is left is the owner's word on five questions, Q63 to Q67 in `docs/OPEN-QUESTIONS.md`, and what their answers call for.

Part 1, the report from the game:

- Its new rules were broken on purpose in a scratch clone: 34 breaks, all caught.
- The build made from the commit 52bc39e is in the game's folder. It passed the check start: the main menu reached, no warning, nothing private in its log.
- The field tests and the backlog are brought up to date (52bc39e).
- The log in the old place is deleted, by the owner's word from round 127. It was held against the copy set aside first, and afterwards that folder showed no file. The look was taken from inside the desktop app; none was taken from outside it.

Part 2, the translation (6f3abe9). `docs/TRANSLATION.md` has it whole. In short:

- The game finds a module's language files by a folder's name. English comes from the code and from nowhere else. A language without a file falls back to English, so a translation can come piece by piece.
- The tests cannot run the game's engine, so the sentences need one seam.
- The game's two text libraries were asked directly, outside the game, with trial files: every point marked "tried" there comes from that.
- A trap, found and tried: a module loaded after the game's own that names a language again takes that language's grammar processor away.
- Counted by pattern: 658 texts that read like a sentence, and 59 glued pieces.

Part 3, the unattended tour. `docs/UNATTENDED-TOUR.md` has it whole. In short:

- The game continues the latest save on its own word of the command line. Every save passes one queue and one method. The autosave by time comes only while the campaign's time runs. The game's end takes a campaign down without a save.
- Measured in one check start: only the game's two settings files changed, and only in their time. Steam's own list for the game names saves alone.
- No tour has run, and no save of the owner's was loaded: that is theirs to allow.

What the log showed, read whole. It is one session with the build of commit 15e65bc, and the first log written under Documents:

- The file lay where round 126 put it. `tools/log-privacy.ps1` found no folder of the user's own and no sound device in it. Its last line counts no log line over 1 ms on the game's thread.
- One warning: the sound output took four seconds to open, 3689 ms of 4071 in the step that opens the device.
- Shown by the log: the place of the file (A10); twelve bracket presses that went twelve steps through a tavern's seats (S23); sixteen sweeps of "Hostile", each with its line (F13); the first bracket press of a fight under "Hostile", with an arena's spectators under "Neutral" (the first half of F1).
- The campaign start screen (A4) is shown for the most part: both starts, Space, Enter, Left and Right on the selectors, Fast Mode, the seed, the toggles. Not seen: Period there, and Escape back a stage.
- Not shown: the order panel (F2 to F6). The fight was an arena practice fight, and no order panel was opened. Step 6 of the plan keeps waiting for it.
- S24: 72 "Way to" lines, 13 of them with another way for the body's width. None came from a spot where a walk stopped.

Mended, tests first, each with its cause read before anything changed:

- 098e30a. "You are struck down." was spoken at each start of a practice round. The game fades the player's character out there and puts a new one in (`ArenaPracticeFightMissionController.StartPractice`, read from the game's code, v1.5.7). That removal arrives with the state Routed, and the mod spoke for every state but Unconscious. A pure builder now speaks for Killed and Unconscious only.
- b044dba. The leaderboard said its name twice: the mod's name for the screen and the game's title on it are the same word. The coordinator leaves its own name out when a screen's text begins with it. The army management screen had the same doubling.
- 07a1e73. After an advanced start with changed options, Escape on the first stage of character creation leads to the main menu, and the game puts the campaign start screen up again before the menu, in front of it and with the keyboard (`SandBoxViewSubModule.OnBeforeInitialModuleScreenSetAsRoot`, read from the game's code). The mod filed the menu on top because it loaded later, and its keys acted on a menu that lay behind. The menu now yields, by the engine's own rule: two declarations.
- a891bb4. The Type row's jump from 1 of 7 to 5 of 7: three start types are closed until a campaign of that kind has been played. The game's dropdown lists them greyed, with the reason under the pointer, and its arrows step over them (code and prefab read). Period on a selector now names each choice that cannot be chosen, with the game's reason. 312a04f puts the screen's coming back into the manual.
- d30a7ef. A row that is a sentence was followed by a comma and its position: "maintained., 1 of 2". The list navigator leaves the comma out after a full stop, an exclamation mark or a question mark. Every answer of a conversation and every line of the event log had the same.
- cae4413. "No walkable path" one to two meters from a fighter at the arena's edge: the mod has three ways to end without a path, and the log could not tell them apart. No cause is named. The line of the path key now says which of the game's answers it was, so the next log decides.

Looked into and left as it is:

- "Pause menu" on Escape at the culture stage. Read from the game's code: that view opens the game's escape menu and runs the step back on the same key press, in the same frame. The mod says the menu's name for a screen that lives one frame. On the backlog.
- The hint at "2 Faction War". It is the game's plain tooltip, the one a widget asks for when the pointer comes to rest on it. That scenario adds two rows, so another row comes to lie under the pointer. Which one it was, the log does not say. What such a hint holds, Period reads on that row.
- A start's line spoken twice right after Space. Four times out of four the line after a Space was the row that Down leads to, and on the last row that is the same row again. The log does not record the arrow keys: this is read from the pattern, not seen.
- A start's row says its description before its position, and a culture's row the other way round. Left.
- The practice fight's own panel shows three lines of the game: the opponents beaten, the opponents remaining, and what was earned (view model and prefab read). The mod does not read it. That is an addition, and the owner's to decide: on the backlog, and asked.
- In the arena a read of the beacon's course took 1.96 ms on average over 105 reads, 9.78 ms the longest. The targets there move. It stays on the watch list.

The tests: 3579 when the round began, 3614 now. The last seven came with 51277da, written while the breaks were prepared: each asks of a rule what no test asked yet. One of them found a fault: a row that ends in a space kept the space before its position, and is trimmed now.
