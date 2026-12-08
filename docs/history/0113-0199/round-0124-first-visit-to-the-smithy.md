# Round 124: the first visit to the smithy, and the sound plan's next step

Started and finished 2026-12-08. State: finished.

The owner played with the build of round 122 and went into a smithy for the first time.

## The owner's notes

Given in the assistant's words, as always.

1. The session's log is to be read and held against the field-test list: what it shows as done.
2. The smithy: everything seems to work and to read well. Nothing could be forged, smelted or refined yet, for want of charcoal.
3. Is the project ready for the next step of the sound plan?

## What the log shows

One session with the build of round 122's end: 1140 lines, 905 of them spoken, one warning and no error.

Done, and out of the field tests, each by the log:

- M11: at a town's gate with time paused, G gave the order to travel and said "Already there.". The town's menu came 9 ms later, and nothing was said about Space.
- T1: from the tavern district's menu into the tavern and back. The menu's title was spoken on the return.
- S21: Shift plus Slash where no enemy is said "Hostile: no targets.", twice.

The smithy:

- Heard: the opening line with the reason why the Forge row was disabled; the tabs by Tab and by Right on the top row; the pieces on the Blade and Handle rows, each with its differences; "No more pieces." at the ends; the window of the smiths; an order taken from "Orders", with its weapon; "Free Build"; the window of the weapon types; the sort row; a weapon chosen for smelting, and the disabled Smelt row's reason.
- Not in the log: Enter on a blade or on a number, F1, a size that changed, the game's Q and E, a smith chosen, and everything that takes materials.
- So W1, W2, W3, W6, W8 and W9 are cut down to what is left, and the smithy's part of the field tests says that charcoal comes first.

Found on the way:

- Period on an item with a quality word began with the plain name, as in "Leather Scale Armor" for "Legendary Leather Scale Armor". Mended, below.
- A sweep of everything played with a sound for each kind, and its line counted them. Sixteen sweeps started within five seconds.
- The sound output took 4342 ms to open at the first scene's start. The warning came after three seconds, the mod said that the output was still opening, and the sweep waited and then played.
- 16 slow key presses. The slowest were keys that open something: into the smithy 781.1 ms, into the scene 282.2, the saved games 142.3, into the inventory 95.9. Every other key stayed under 33.
- Two notes about a slow write of the log: 19.3 ms at the scene's start, and 214.4 ms half a minute later. "The log's slow line", below.
- The sound device was paused once, when the game stood still for about six seconds after the tavern was left. That is what the watchdog is for.
- The settlement panel read the player's own party, the militia, the garrison and four notables. No lord's party and no person with a quest were there, so T3 and T5 stay.
- None of the other lines that are watched for.

## The owner's answers

Asked with the question dialog, after the log was read:

- The plan's step 3 begins now, on a branch of its own. The owner checks it in the game before it is merged.
- The sweep that started over: each Slash starts the sweep over, as the manual says. Nothing to mend.
- Period on a weapon in the smelting list begins with the full name too, as its row does.
- The slow write of the log goes to a critical helper first. The owner's thought on it: the game may still have been loading things when the tavern began.

Asked again after the helper's answer and the probe:

- The owner first asked what three other accessibility mods do about their logs. That was read from their public code.
- Then the choice: the log moves to the user's local app data folder, into a folder named BannerlordAccess, and stays written in line. The stopwatch is mended and counts. A thread of the log's own is decided by that count.

## What was mended

- Period on an item begins with the name its row has (57f3630). The game titles an inventory item's tooltip with the plain item's name, while the tooltip's numbers have the quality counted in. The mod now puts the row's name in the title's place, on the trade screen and in the smelting list.
- The title row is known by the game's own mark. A test holds that mark, and the one in the test fakes, to the game's files (254b9c5).
- The manual no longer promises a price under Period (6a34224). The game's tooltip has none in this version, and the price is on the row itself.
- The field tests after the visit (fcdcc99), with two new items: T6, Period on an item with a quality word in a trade, and W11, the same in the smelting list.
- The sound plan says what the log showed of the sweep (286d845), and its step 3 carries the owner's word (ada8bde).

## The log's slow line

What the helper found. One critical helper, asked for by the owner, read the code and the log:

- The 214.4 ms were real. The game's thread stood inside the log's write, after the line's time stamp was read. By where the stamps fall that was most likely Windows' own write call; it is not proven.
- The 19.3 ms were no write, and not on the game's thread. The thread that opens the sound output stood still before the line's text was made, with one garbage collection in that stretch. The note counted everything after the lock as "writing it". By being noted, it also raised the bar for the next note.
- "Garbage collections meanwhile: 0" does not rule out a wait for a collection in the background that was counted earlier.
- Its proposal: a probe on the drive, then the instrument mended, then a thread of the log's own with a setting.

The probe, verified on the development machine with the game closed. A small program wrote lines with the log's own statements, one every 350 ms:

- On a fast drive, 60 seconds: 169 lines, the longest 2.8 ms.
- On a slow drive, 180 seconds with nothing else going on: 504 lines. One took 176.8 ms. Lines of 1.1 to 1.6 ms came about every 22 to 30 seconds.
- The same while two threads read the game's largest file: the longest 11.0 ms, three lines at 8 ms or more. Reading did not make it worse.
- With a write-out forced every 200 ms, for 20 seconds: a write-out took 25.8 ms at the median and 3690 ms at the longest. Lines that met one were held as long: 58, 77 and 123 ms, and the longest 3679 ms.
- The probe wrote into a folder of its own beside the mod's log and took it away again.

What three other accessibility mods do, read from their public code on 2026-12-08:

- None has a thread for its log. All write in line.
- Two keep the log in the user's profile, one of them through its game's own log.
- The third logs through its game's own log, which that game writes only when its logging is switched on. Its library writes a small file of its own beside itself, at its start and for device events.

What was built:

- The stopwatch (355a4eb). A line has three parts: waiting for the log, making the line, writing it. Each has its own slowest time. A note names the thread. The session's last line counts the lines on the game's thread over 1, 8, 50 and 200 ms, and the slowest.
- The place (c0fc186). `src/BannerlordAccess/Services/LogFolder.cs` is the rule: the user's local app data folder first, the game's folder where that one cannot be used, with a warning that says why. The check start looks in both, in that order, and a test holds the script to it. What the mod writes for the sound library stays in the game's folder: only the log was the owner's word.
- The runtime line names the kind of garbage collector and its latency mode (4b9f7ea).
- The sound output's line says what each step of its opening took (adfeaba). The owner did not ask for it. It is the instrument for the watch item on the slow opening: by the log's stamps, the files the mod writes for the library were done about 50 ms after that opening began, and one number could not say where the rest went.
- What the breaks found (b9e536b): a flag in the log's close that nothing needed is gone, and the reason a folder gives for refusing the log is held to its form.
- The documents (8bd571e, 67c8d7d): the manual says where the log is and how to get there; the decisions hold the place and why no thread was built; the watch list and the backlog follow.

The design of a thread for the log, kept for the day the count asks for one:

- The call only hands the line over, under a short lock, with the time stamp read there.
- One named background thread makes and writes the lines. Its own failures are caught there.
- Warnings and errors are still written before the call returns, within a time limit.
- Closing waits for the thread for about two seconds.
- The queue has a limit of about ten thousand lines, and the lines left out are counted.
- One setting writes in line, as today.

## What was read from the game's code, v1.5.7

- An inventory item's tooltip is titled with the plain item's name. The trade screen's own panel shows the name with the quality word.
- A dagger's first use in its crafting template is "Backstab". So "Dagger, Backstab" under "Free Build" is the game's own.
- Refining gives 1 charcoal from 2 hardwood, and 3 from 2 when the smith has the perk "Efficient Charcoal Maker".
- Hardwood is what a village of the type "Forester" produces.
- A village's tooltip on the map has a line for what it mainly produces. The mod reads none of that tooltip yet: `docs/BACKLOG.md`.
- Whether a held key counts as pressed again cannot be read from the game's managed code: the question goes into the engine's native part.

## What was verified, and how

- The whole suite: 3379 tests pass.
- Red first. For Period's name, the new tests failed before the code. For the log, 25 of 36 new tests failed against empty stubs, and the two of the runtime line; for the steps of the opening, 4 of 6.
- Broken on purpose in a scratch clone: the 8 breaks of the title rule, all caught. Then 53 breaks of the log's rules: 51 caught. One did not compile. One was not caught: it broke a flag that kept a log from counting twice when it is closed twice, and a closed file takes no line anyway. The flag is gone. Six breaks after that, all caught.
- Each commit before this record was built and tested by itself: all pass.
- Verified on the development machine, by two check starts with the sound check: the main menu was reached, the two ticks played, and the game closed by itself, with no warning or error.
- There too: the log lay in the user's local app data folder, the second start kept the first one's log beside it, and the old folder got no new log. The variable the manual names is that folder.
- There too: the log's last line was the count, both times 44 lines, none over 1 ms on the game's thread, the slowest 0.1 ms. The runtime line named the workstation collector and the latency mode Interactive.
- There too: the sound output opened in 1508 and in 1626 ms. Loading the library file took 1145 and 1265 ms of that, the library's files 194 and 207, opening the device 61 and 51, finding the ear data 9 and 10, making the context 97 and 92.
- Not verified: anything in a scene with the new build, and so whether a line of the log still holds the game's thread there. The next session's last line says it.

## Left open

- The count that closes the next session's log decides whether the log gets a thread of its own. `docs/BACKLOG.md` has the condition.
- Which step holds the sound output's opening when it takes seconds. At both check starts the loading of the library file took the most. Why it is slow is not known.
- The owner's thought, that the game was still loading as the tavern began, fits the slow opening: it fell at the scene's start. It does not explain the held line half a minute later; the probe showed that the drive can hold a line with nothing else going on.
- The smithy's field tests wait for charcoal. Where hardwood is sold cannot be asked of the map yet: `docs/BACKLOG.md`.
- The logs from before the move still lie in the game's folder. Whether they are taken away is the owner's to say.
- What a changed piece costs in materials, said in its line or not: `docs/OPEN-QUESTIONS.md`.

## After this round

Round 125: the plan's step 3, one shared piece for the sound systems, on the branch `refactor/sound-supply`.
