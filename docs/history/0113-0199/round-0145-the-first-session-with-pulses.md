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

- The owner's two logs are copied aside. The new one is of the build from 4e51527: one warning, no error.
- Research runs: each note is held against the log and the code. Nothing is built yet, and nothing is asked yet.

What the research has so far, all of it read from that log and from the mod's code:

- The sound output opened slowly again, as the session's first scene started: 16.3 seconds, 6.9 of them on the step that lays out the library's two files and 7.9 on loading the library. Both files were left as they were, so round 144's mend did not cure it, and the cause it named was not the whole cause. The main menu had been up for twelve seconds before the campaign was continued.
- Pulses ran in 77 stretches. No beat passed for want of a voice. A look at the scene cost about a fifth of a millisecond.
- In the tavern, with all people on, 27.6 sounds a second were played, 21.9 of them the neutral people's.
- In the arena the spectators are listed as 254 neutral people, and the fighters of a practice fight count as friendly until the player joins.
- The one sweep of the session gave six of its twelve places to spectators, and played three of four enemies.
- In sound file 5 the neutral person's sound is the first of the sweep. It plays at the key press, while the last pulses die away, so it cannot be told from a pulse.
- From one spot at the arena's edge the game found no way to four fighters, six times. This is the line the backlog has waited for since round 129.
- Still being read, from the game's own code: why no way is found there, what tells a spectator from a townsperson, which side a practice fighter is on, and who follows the player in a settlement.
