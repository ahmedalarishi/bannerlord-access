# Round 145: the first session with pulses

Started 2026-12-12, finished 2026-12-13. State: finished.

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

## The four answers

Four things were asked in the question dialog, once the log was read. The answers, in the assistant's words:

- The sound output: build the opening at the main menu and leave it switched off, since the cause of the slow opening is not understood yet.
- An arena's spectators: left out of the bracket lists, of a sweep and of pulses.
- Friendly: the player's own side only.
- The companion who follows: friendly and neutral people need no pace that speeds up as they come near. They should pulse, and not as fast, in a balanced rhythm.

One sentence of the last answer was read as: an enemy keeps the pace that says its distance. The first two of the new sound files put that reading to the ear.

## What the log showed

All of it is read from a copy of the session's log, and counted.

- One warning, no error, nothing private. The log ends with its last line, so it was not cut off. On the game's thread one log line took over 8 ms, and none over 50 ms.
- The warning: the sound output took 16310 ms to open, as the first scene started. 6903 ms went on the library's files, with both left as they were, and 7900 ms into loading the library. Round 144 had named the writing of those files as the cause. It was not: nothing was written this time.
- Pulses ran for 2808 seconds in 77 stretches and played 23328 sounds, 22249 of them an enemy's. Six things pulsed at once at the most, which was the limit then, and no beat passed for want of a voice. A look at the scene cost 0.178 ms on average, and a read of the things that were due 0.056 ms.
- In a tavern 27.6 sounds a second were played, 21.9 of them the neutral people's. Their sound lasts 160 milliseconds, so three to four of them sounded at the same moment. The overlap of note 2 was no impression. One companion who followed made 283 sounds in 50.3 seconds.
- In the arena 254 neutral people were listed, the spectators among them, and the fighters counted as friendly until the player joined a round. The one sweep there gave six of its twelve places to neutral people and played three of four enemies.
- From one spot at the arena's edge the game found no way to any of the four enemies in the bracket list. Six presses of M there, for three of them, each wrote: "none, the game says no, between two faces". In the same fight ways were found from a spot 6.2 m away, 42 seconds before; in an earlier fight in that arena, one from 1.2 m beside the spot.
- Fourteen "Slow key press" lines. The three over 100 ms were the game's own work inside a key press: loading the tavern, the first bracket press while the sound output was opening, and the start of a practice round.
- The sound device paused eleven times, each at a loading screen.

## What was decided, and why

- **Note 1.1.** It makes no difference: a switch on the options screen holds at once. The restart in the field test only shows that the choice is kept, and that part is still open (A13).
- **Four at once.** The owner's answer on the crowd file. It was six.
- **One calm pace for people who are no enemies.** Each of them sounds once in two seconds, wherever they stand. How near they are stays in the sound: the nearer, the higher and the louder. They share a bar of two seconds, and a new one takes the middle of the widest gap, so they sound one after the other. An enemy goes by the distance as before, and so does a thing, since nobody asked otherwise (Q74). The two seconds are a number for the ear.
- **Friendly is the player's own side only.** Read from the game's code, v1.5.7: an arena's fighters are on attackers' teams and the player on the defenders', and until the player joins a round the game makes those teams no enemies. The old rule took anyone on a team who was no enemy for a friend.
- **An arena's spectators are in no list.** Read from the game's code, v1.5.7: a spectator is on no team, is controlled by nobody, and is in an action nothing else uses. All three have to hold, so that nobody a player could walk to is hidden.
- **The sound output at the main menu: built, and off.** A line in the settings file switches it on, and no row does. Where its switch lives once it is on for good is Q75.
- **A quiet before a sweep.** In file 5 of round 144 the neutral person's sound was played, as the sweep's first, on top of the last pulse. Pulses play the sweep's own sounds, so to the ear it was one more pulse. A sweep's first sound now comes 300 milliseconds after the last pulse has ended.
- **The neutral people's sound stays as it is, for now.** What the log shows is how often it sounded, and that is changed. Whether the sound itself is still too wide is asked after the new files (Q76).

Three things were built without being asked for. Each is easy to take out, and each is named in the reply:

- The log's line for a way that was not found measures more. It changes nothing a player hears.
- Someone whose pace changes from the calm one to the distance's, or back, starts afresh.
- A place in the bar that falls on the very moment of a look is taken in the next frame.

## What was done

- A sweep waits for its quiet, and the sound director says when the last voice below a rank is over, its rule 8 (1e113b7). A test holds the sweep's hold on the stage to a late frame (45e004c).
- Four pulse at once at the most (3cd63d3).
- The step on the library's files names its five parts in the log, and the comment that blamed the writes is corrected (04f1f5c).
- Friendly is the own side only (21fac29), and spectators are not listed (a2d2b1f).
- The opening at the main menu, behind its switch (24fb037).
- The calm pace and the bar, with two files that compare paces (daf92cf).
- The beat's two mends: a place that is this very moment (45cf033), and a fresh start for a pace of the other sort (080e1c2), with sharper tests for a change of kind that is no such change (d9b96b1).
- The line for a way that was not found says on which island of the mesh each face lies, how far its middle is above or below the body, and what the game answers when asked from the body's own place, which is how the game asks for its own people (f05823a, d893850).
- The manual (16cdeaf, 3545ad1); the sound plan, the page on the listening scenes and the four rulings (f546326); the field tests, the watch list, the backlog, three open questions, the field-report skill's lines and the code map (b333de5, d0b851b); the status (827c9d0).
- The record's numbers were held against the log once more before it was finished. That found two statements that said more than the log does, and the backlog's line is corrected (7c94f79). Two commit messages keep them and are not rewritten: f05823a has ways found "from a meter beside it seconds before", which runs two spots together, and a2d2b1f calls all 254 listed neutral people spectators, where the log only counts neutral people. This record has both as the log has them.
- The five answered sound files moved to `dist\sound-auditions\listened\round 144`. Five new ones lie in `dist\sound-auditions\listen next`, with their questions.

## How it was verified

Everything here is verified on the development machine. Nothing of this round has run in the owner's game yet.

- Each new rule had a failing test first. A test that came after its code was seen failing with the rule broken on purpose.
- The rules were broken on purpose in a scratch clone, in three sets: 50, 24 and 4 breaks. 47, 23 and 4 were caught.
- The four that were not caught, and what came of each:
  - A sweep's hold counted from the key and not from its first sound. The code was right, and no test showed why. A test does now.
  - A place in the bar that is this very moment. The code made a newcomer wait a whole bar there, for nothing. It is changed.
  - The line that kept the pace mark of someone known. Looking at why it mattered showed the fault behind it: someone who turned into an enemy first sounded on the calm beat, up to two seconds later, and an enemy who was none any more kept an odd place in the bar. Both start afresh now.
  - Any change of kind taken for a fresh start. With two in the bar a fresh start lands on the kept place, so the test could not tell. It has three now.
- The whole suite: 4870 tests pass. At the end of round 144 there were 4775.
- The listening scenes are held to numbers by their tests before a file is written. In nine seconds of four people in a tavern: 121 sounds at the pace of the distance, 18 at the calm pace. The loudest sample of the five files is 0.40 to 0.42 of full scale. After the beat's two mends a fresh render gave the same five files, byte for byte.
- The build made from b333de5 is in the game's folder. A check start reached the main menu with 36 log lines, no warning and nothing private, and opened no sound output, as the switch is off.
- A second check start had the switch on for that one start. The log says that the output is opened at the main menu, and then that it opened in 902 ms: 38 ms on the library's files, 655 ms loading the library, 75 ms opening the device. The step's five parts took 0, 4, 14, 18 and 1 ms. No warning. The owner's settings file was put back afterwards, and its checksum is the one it had.
- Before the push, the three checks. Each of the 22 commits before this record's was built and tested by itself, and each passed; this record's commit was checked the same way after it was made. The commits were compared with each other: the lines written twice are the first lines of tests that each say what they set up, and they stay. The privacy scan found nothing open.

## Left open

- Why the sound output opens slowly in the owner's first scene. Both slow steps read files in the game's folder while a scene has just started; that is all that is known. The next such log names the part.
- The way that was not found. A read of the arena's files outside the game puts the spot over no face of the floor, 0.04 m beside a platform's face 7 m up and 0.46 m from the nearest floor face. That read was a helper's and is not checked against the running game. The new line settles it, and the mend follows: `docs/BACKLOG.md` has both ways to mend it.
- The relation rule and the spectator rule are read from the game's code and have not run in the game (S31).
- Not mentioned in the notes, so not verified: the path beacon among pulses, which the log shows in a tavern (S29); whether pulses get in the way of speech in a fight (F13); a conversation or a menu with pulses on (S28).
- Three questions await the owner's word: Q74 to Q76 in `docs/OPEN-QUESTIONS.md`.

## What awaits the owner

- Without the game: the five sound files, E15 to E19.
- In the game, with pulses on: the calm pace in a town or a tavern (S27), a sweep's first sound (S28), an arena's lists and the moment a round begins (S31, S32), a crowd (S33), a battle with their own troops (F13), and a restart with pulses left on (A13).
- The lasting facts stand in `docs/DECISIONS.md` (the four rulings), `docs/SOUND-ENGINE.md` (step 3), `docs/BACKLOG.md` (the slow opening, the way that was not found), `docs/FIELD-TESTS.md` with its second part, and `PLAYING.md`.

## The commits

In their order, each beginning "Round 145:".

- 8bd129d the record, opened
- 1e113b7 a sweep's first sound waits for a quiet after the last pulse
- 3cd63d3 four pulse at once at the most
- 04f1f5c the step on the library's files says what each part took
- 21fac29 friendly is the player's own side only
- a2d2b1f an arena's spectators are not listed
- 24fb037 the sound output can open at the main menu, and does not yet
- daf92cf people who are no enemies pulse at one calm pace
- 16cdeaf the manual says who is friendly, and that spectators are left out
- f546326 the sound plan, the listening scenes and the rulings
- cd8b719 the record says where the work stands
- f05823a a way that was not found says where its faces lie
- 45e004c a sweep's hold through its wait is held to a late frame
- 45cf033 a place in the bar that is this very moment is taken at once
- 080e1c2 someone whose pace is of the other sort now starts afresh
- d893850 a way's answer keeps its additions in either order
- d9b96b1 a change of kind within one sort of pace keeps its beat
- 3545ad1 the manual says that someone who becomes an enemy is heard at once
- b333de5 the field tests, the watch list, the backlog and the questions
- d0b851b the documents name all five parts of the step on the library's files
- 827c9d0 the status
- 7c94f79 the backlog says exactly where ways were found beside that spot
- The last one finishes this record.
