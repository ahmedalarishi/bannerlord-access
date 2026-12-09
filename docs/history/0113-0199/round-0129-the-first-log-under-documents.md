# Round 129: the first log under Documents, and the plan's fifth step

Started and finished 2026-12-09. State: finished. Its fifth part lies on the branch `trial/translation-german`, pushed as a backup: `main` takes it once the owner says so.

## The owner's notes

Given in the assistant's words, as always.

1. The three things named after round 128 were tested: a session with the build, a walk in a tavern with the seats and with M, and a fight with the sweep of enemies and the order panel.
2. The campaign start screen that Sandbox opens was tried as well. The owner takes it that it had not been tested before.
3. The word to go on with the plan's next steps, once the logs are read.
4. Their answers to four questions of part 1. The practice fight's panel is spoken at each change, in the game's words, with what was earned at the round's end; and whether it can also go on Tab, as in a battle, is to be looked into. On the campaign start screen Left and Right stop on a choice that cannot be chosen. The translation's trial is in German. The tour's first trial may run on their latest save, once.
5. A question of their own: would a look at the game's screen through the computer-use tool help the work, used sparingly.
6. Their answers to the four questions that closed the round, below.

## How the round was cut

It was too big to check in one go, and that was said first. Five parts, each pushed when it was whole:

1. The report from the game: the log held against each note, and what the log shows to be wrong, mended.
2. The plan's step 5, first half: how the mod's words can be translated. Research.
3. The plan's step 5, second half: an unattended tour in the game. Research.
4. What the owner's answers call for on `main`: the campaign start screen, the tour's first trial, the practice fight's panel.
5. The translation's trial in German, on a branch of its own: `main` does not carry it until the owner's word.

## Part 1: the report from the game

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
- The practice fight's own panel shows three lines of the game: the opponents beaten, the opponents remaining, and what was earned (view model and prefab read). The mod did not read it. That was an addition, and the owner's to decide: asked, and built in part 4.
- In the arena a read of the beacon's course took 1.96 ms on average over 105 reads, 9.78 ms the longest. The targets there move. It stays on the watch list.

Then:

- Its new rules were broken on purpose in a scratch clone: 34 breaks, all caught.
- The build made from the commit 52bc39e is in the game's folder. It passed the check start: the main menu reached, no warning, nothing private in its log.
- The field tests and the backlog are brought up to date (52bc39e).
- The log in the old place is deleted, by the owner's word from round 127. It was held against the copy set aside first, and afterwards that folder showed no file. The look was taken from inside the desktop app; none was taken from outside it.

## Part 2: how the mod's words can be translated

Commit 6f3abe9. `docs/TRANSLATION.md` has it whole. In short:

- The game finds a module's language files by a folder's name. English comes from the code and from nowhere else. A language without a file falls back to English, so a translation can come piece by piece.
- The tests cannot run the game's engine, so the sentences need one seam.
- The game's two text libraries were asked directly, outside the game, with trial files: every point marked "tried" there comes from that.
- A trap, found and tried: a module loaded after the game's own that names a language again takes that language's grammar processor away.
- Counted by pattern: 658 texts that read like a sentence, and 59 glued pieces.

## Part 3: an unattended tour in the game

`docs/UNATTENDED-TOUR.md` has it whole. In short:

- The game continues the latest save on its own word of the command line. Every save passes one queue and one method. The autosave by time comes only while the campaign's time runs. The game's end takes a campaign down without a save.
- Measured in one check start: only the game's two settings files changed, and only in their time. Steam's own list for the game names saves alone.
- No tour has run, and no save of the owner's was loaded: that is theirs to allow.

## Part 4: what the owner's answers called for

- The campaign start screen (49ebb98, 60d9a77, 54076a8). Left and Right go one choice at a time and also stop on a choice that cannot be chosen: "King, disabled: Become the ruler of a kingdom in another playthrough to unlock this start, 2 of 7". Nothing is chosen by such a stop. Period reads the description alone again. The fakes of the screen's five types now stand for the game's types, checked member by member. That the game's own arrows step over a closed choice differs from the stops, and the manual says so.
- The tour's first trial (a6c95cf). It ran once, on the owner's latest save, with every save and the settings copied aside first. No save changed. `docs/UNATTENDED-TOUR.md` has what it showed. Whether the tour is built was Q68.
- The practice fight's panel (84673b7, a8a0028). Read from the game's code: the panel shows while a round runs, and its update sets the flag and its three lines one after another. A count is said when it changes, as one line: "Beaten opponent: 1. Remaining opponent: 28", or "Remaining opponent: 27" when another fighter beats one. For that, an overlay may now speak once a frame, when the game's update is whole. Nothing is said when a round starts, and nothing of a hidden panel: the game goes on counting the show fights there.
- What was earned is not said at its changes. Ctrl plus O reads the whole panel with it, during a round, and the arena master tells the prize when the round is over. The panel gives the mod no clean moment for a line of its own at the round's end. Whether the arena master's line is enough was Q69.
- Tab, looked into as the owner asked. Read from the game's code: Tab is a scene's leave key wherever no battle scoreboard switches it off. In the arena the practice round answers it at once with the question "Practice Fight. Give up the fight?", and pauses the game. So the panel cannot go on Tab as the scoreboard does in a battle; Ctrl plus O reads it. Whether that question should also read the panel was Q70.
- The field list was at its size limit: three items that wait for something special moved to the second file, P21, P26 and M9.
- Its new rules were broken on purpose in a scratch clone: 31 breaks. 30 were caught at once. The one that was not called the game's arrow the other way round, and showed that every list in the tests had only two open choices, where both arrows lead to the same one. A test with three open choices (b08effd) catches it.
- The comparison of the commits found three repeats in the new tests. Each became one (f6632f4).
- The build made from b08effd is in the game's folder. It passed the check start: the main menu came up, the game closed by itself, and its log has no warning and nothing private.

## Part 5: the translation's trial, on its branch

The trial in German, on the branch `trial/translation-german`. `main` does not carry it until the owner's word. The branch's own copy of `docs/TRANSLATION.md` says what was built.

- The seam (5774ce0). A text of the mod's own is an id and its English. English stays the mod's own: the mod puts its values in, and every English line is as it was. Every other language is the game engine's, asked anew for every sentence. A text value is kept from the engine by a stand-in, since the engine cuts a value at a brace. A line the engine cannot give gives the English, with one log line.
- The words a row is built from (b154e17): nine texts in one home, and every screen takes them from there. A guard holds that no screen glues one of them itself; it found two places in the clan screen that a search had missed.
- German (171d277): one language file, declared by the language's id alone. The deploy and the package carry it. Tests hear rows in German, and English again after it; they set the one language of the whole mod, so they run alone, after the others.
- A check against the game's own engine (6e3ba51), the script tools/check-translations.ps1 on the branch. Verified on the development machine: the repository's files give no finding; in German a row's place came out "100 von 137", and a value with a brace came out whole. A copy of the German file with planted faults gave a finding for each one a player would hear.
- Read from the game's code, v1.5.7: the game reads the language files of every module it loads at its start, before any module's code. A fault in a translation stops nothing: the engine's parser only marks a failed assertion and goes on.
- Found by the check: the engine can put its own English error inside a line, "ERROR: X variable has not been set before.", and it leaves a stray brace in a line. The translator now refuses both and gives the English, with a log line. The test came first and was seen failing.
- Its rules were broken on purpose in a scratch clone: 51 breaks. 49 were caught at once. The two that were not showed tests that could not see them: twelve values named after their places, so that a stand-in cut short came out right by chance, and no test of an empty reason. Both are asked now (beacd4f). One more break was caught only by the order of the run, and has a test of its own (0a794ed). The adapter to the game's engine and the start's hand-over to it have no break: no test loads the game. The check and the owner's session stand for them.
- The documents followed (acc7029), and a repeat in the new tests became one (75a59ca).
- The build made from acc7029 is in the game's folder. It passed the check start, and a second one with the mod's options screen open: no warning, nothing private. No row was spoken in either, so the trial's lines have not yet passed through the game itself. The owner's next session shows the English; X21 asks for the German.

## The owner's answers that close the round

- Step 7 of the plan, the wiring, may start before step 6, on its own branch, which the owner checks in the game before it is merged.
- The tour is to be built, as a switch of the check start. Every run that loads a save waits for the owner's word at that time.
- The practice fight's panel stays as it is: the arena master's line at the round's end, and Ctrl plus O during a round. That answers Q69 and Q70.
- Computer use goes on record as an accepted way to look at the game where it is needed, not by habit. The owner's example: screenshots of a fight while the combat design is improved, to see what goes on and find ideas. The skill `game-research` says how.
- They stand in `docs/DECISIONS.md`, and the plan's state lines follow them. The decision on the practice fight's panel was corrected there: it had said that what was earned is told at the round's end.

## What was not verified

- Nothing built in this round has been heard in the game yet.
- The trial's lines have not passed through the game itself: no row was spoken in either check start.
- The order panel, F2 to F6: not in the log. Step 6 keeps waiting for a battle with it.

## What awaits the owner

- X21, the translation's trial: rows in English as before, then in German with the game's option "Language" set to Deutsch.
- At an arena: F14 and F15 in a practice fight, T7 at the leaderboard.
- On the campaign start screen: A4's rest, Period and Escape back a stage, and A11.
- In a battle: the order panel, F2 to F6.

## The tests

3579 when the round began, 3614 after part 1, 3660 after part 4, and 3757 on the trial's branch. Seven of part 1's came with 51277da, written while its breaks were prepared: each asks of a rule what no test asked yet. One of them found a fault: a row that ends in a space kept the space before its position, and is trimmed now.
