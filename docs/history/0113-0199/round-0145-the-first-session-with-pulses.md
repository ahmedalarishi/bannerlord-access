# Round 145: the first session with pulses

Started 2026-12-12. State: open.

## The owner's notes

Given in the assistant's words, as always. They came after a session with the build made from 4e51527, and after the five sound files of round 144.

First of all: the log is to be read for anything odd.

From the game, under the owner's own numbers:

- **1.** On the options screen pulses were switched on, and the neutral people's pulses off.
- **1.1.** The game was not closed in between: pulses worked at once. Asked: does that make a difference?
- **2.** Pulses worked very well. Some sounds seemed to overlap, though among so many that may have been an impression. The session's long stretch of arena fights may be looked at.

On the five sound files, by their numbers:

1. The pace beside the listener is fine for now. It might be slowed a little later, above all for neutral people, who matter less.
2. Clear, both times.
3. Four.
4. Yes.
5. Yes, all was well. The neutral person's sound seemed to be missing during the sweep.

And last: the neutral people's sound seems wide, so it easily overlaps with the other sounds. Neutral people need not stand out.

## Progress

The round is not finished. The session that worked on it stopped here.

The owner's four answers in the question dialog, in the assistant's words:

- The sound output: build the opening at the main menu and leave it switched off, since the cause of the slow opening is not understood yet.
- An arena's spectators: left out of the bracket lists, of a sweep and of pulses.
- Friendly: the player's own side only.
- The companion who follows: friendly and neutral people need no pace that speeds up as they come near. They should pulse, and not as fast, in a balanced rhythm. The assistant read this as: an enemy keeps the pace that says its distance.

Built and committed, none of it pushed:

- A sweep's first sound waits until the last pulse is over, and 300 milliseconds longer.
- Four pulse at once at the most.
- The step on the library's files says what each of its parts took.
- Friendly is the player's own side only, and an arena's spectators are not listed. Both are read from the game's code, v1.5.7, and neither has run in the game yet.
- The sound output can open at the main menu, behind `SoundOutputAtMainMenu` in the settings file, which is off.
- People who are no enemies pulse at one calm pace of two seconds, in a bar they share.
- The manual, the sound plan, the page on the listening scenes and the decisions.
- Five new sound files lie in `dist\sound-auditions\listen next`, with their questions. The five answered ones moved to `listened\round 144`.

Checked on the development machine: the whole suite passed with 4853 tests after the calm pace was built. The two commits after it were run with the guards over the documents and the two test classes they touch.

Still to do:

- Break each new rule on purpose in a scratch clone.
- The backlog: the slow opening with this session's numbers and the corrected cause, and the ways that were not found. The field tests, the watch list, the open questions, the field-report skill's lines, and the status.
- The three checks, the push, a deploy and a check start. The game's folder still holds the build from 4e51527.
- Finish this record.

What the log showed beside the notes, all of it read from the copy of the log:

- The sound output took 16310 ms to open, as the session's first scene started: 6903 ms on the library's files, with both left as they were, and 7900 ms loading the library. Round 144's mend did not cure it, and the cause it named was not the whole cause.
- Pulses ran for 2808 seconds in 77 stretches and played 23328 sounds, 22249 of them an enemy's. No beat passed for want of a voice. A look at the scene cost 0.18 ms on average.
- In a tavern 27.6 sounds a second were played, 21.9 of them the neutral people's. One companion who followed made 283 sounds in 50.3 seconds.
- In the arena 254 neutral people were listed, the spectators among them, and the fighters counted as friendly until the player joined. The one sweep gave six of its twelve places to neutral people and played three of four enemies.
- From one spot at the arena's edge the game found no way to any of the four enemies listed, six presses of M in all: "none, the game says no, between two faces". A read of the arena's mesh outside the game puts the spot over no face of the floor, 0.04 m beside a platform's face 7 m up and 0.46 m from the nearest floor face. Whether the game then takes the platform's face is not proven.
- For that finding the game offers a search with a height limit, `Scene.GetNearestNavigationMeshForPosition`, and a face's island and middle, `Scene.GetPathFaceRecordFromNavMeshFacePointer` and `Scene.GetNavMeshCenterPosition`; a line with those two numbers would settle it. Not built.
- Fourteen "Slow key press" lines. The three over 100 ms were the game's own work inside a key press: loading the tavern, the first bracket press while the sound output was opening, and the start of a practice round.
- One warning, no error, nothing private. The sound device paused eleven times, each at a loading screen.
