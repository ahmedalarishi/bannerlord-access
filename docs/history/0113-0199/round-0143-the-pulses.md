# Round 143: the pulses, researched and decided

Started and finished 2026-12-12. State: finished. No code of the mod changed. Pulses are researched and decided here and not built: by the owner's word they are built after the board game's branch of round 142 is checked at a tavern's board and merged. This round's commits stand on that branch, `refactor/board-game`, which is pushed as a backup; they reach `main` with the merge.

## The owner's notes

Given in the assistant's words, as always.

1. Through the question dialog at the end of round 142, they chose the next work: the sound plan's pulses, the rest of its step 3. Things of a kind that sound by themselves, each on its own clock.
2. While the research ran: study the Grim Dawn mod of round 99 more deeply. It holds several ideas that may serve here, among them ray casting, constant power panning, and placing sound sources by prime numbers so that they do not overlap. Whether the primes keep sounds apart in time or decide where a source is placed was not clear to them, and is to be found out.
3. Through the dialog after the research, four answers. Nothing is built until the board game is checked and its branch merged. Pulses are switched on the options screen only. Once on, all people sound at first. Plain stereo's uneven loudness is noted for later.

## The research

### The Grim Dawn mod, read again

Read from its own code and its development log, file by file on the site that hosts it. Nothing of it was downloaded or kept. Its license is the zlib one, read there.

**The primes.** No idea of that name stands in its code, its documents, its issues or its commit messages, nor in the other mod of round 99 or that mod's sound engine. What it has: every sounding thing gets a start time inside its own period, and that start is a fraction made from the thing's number by a small hash. The hash's two multipliers are prime numbers, the only ones in its sound code; both were tested prime on the development machine.

So the primes place a source in time, not in space, and they are a means. The idea is that neighbours start far apart. An earlier version took the start from where a thing stood, and a whole flank began together.

**What keeps its pulses apart, in full.**

- Each thing near the player repeats its own sound, the nearer the faster: 0.14 seconds from pulse to pulse at 2 units, 0.80 at 25.
- A new thing starts at its hashed fraction of a period, and never in its first frame.
- Two pulses of one kind that would come within 40 milliseconds of each other: the later one is pushed past the earlier. Different kinds are left alone. That caps one kind at 25 pulses a second.
- A late pulse moves on by whole periods, so a frame that hung brings no burst.
- A thing that drops out for less than a second and a half keeps its beat.
- Where a sound comes from is worked out again as it plays.
- Tried there and dropped: evening out the levels of a crowd, which cost near things up to 7 decibels, and a small shift of pitch for each thing, which made a pack sound hollow. Both stand in the decisions since round 99.
- Its makers' note on loudness: under five to ten pulses a second the ear hears each pulse's level; above that it hears their sum.

**Constant power panning.** In its stereo the two ears' gains are the cosine and the sine of one angle. Their squares add to one, so a sound is as loud wherever it is. Behind is said by a filter that takes up to 10 decibels off the high tones.

**Ray casting.** Three uses. A ray over the walkable ground, with the distance to where it ends, drove four wall tones fixed to the compass; a simulated walk replaced it later, because a straight ray took a bridge for a wall. A check of the way to a target gives three sounds: no way, a straight way, a way around a corner. And a line of sight lets enemies in sight go first.

### Held against this mod

**Constant power, measured.** One cue, the same samples, from 24 directions around the listener, a meter away and level, through the real library. Measured: the strength of both ears together, against straight ahead. All six cues, in a scratch clone.

- The mod's own head model: within 0.43 decibels everywhere. It was written to keep that, in round 102.
- The library's ear data, which the mod starts with: the ping between 1.35 under and 1.09 over. The tick, the brightest cue, falls to 4.24 under at 120 degrees. This is a measured head, and a head colours by direction.
- Plain stereo, for speakers: 1.50 over at the sides and 3.37 under straight behind, the same for every cue. In the distance code, 3.37 decibels are what a thing 3.5 times further away loses.

So the two headphone renderings have it, and plain stereo has not.

**Ray casting, in this game.** Read from the game's code, v1.5.7. Each use has a call of the game's own:

- a straight walkable line for a body of a given width: `Scene.IsLineToPointClear`, which the game's followers ask with their own body's radius;
- where the walkable ground ends on a line: `Scene.GetLastPointOnNavigationMeshFromWorldPositionToDestination`;
- whether a way exists, and how long it is for a body: `Scene.DoesPathExistBetweenPositions` and `Scene.GetPathDistanceBetweenPositions`;
- a line of sight between two points: `Scene.CheckPointCanSeePoint`, which the game asks to know whether the camera sees a formation's marker;
- what a ray meets, with its distance: `Scene.RayCastForClosestEntityOrTerrain` for things and `Mission.RayCastForClosestAgent` for people.

What each does past its name lies in the engine's native code and cannot be read; the game's own callers say what it is used for. The mod calls none of them yet, so what each costs is not measured. They serve the plan's step 4, which waits for more walks that stopped.

**What pulses can stand on here.** The sweep already reads each thing again by its identity as its sound plays, and has a sound for each kind. The beacon's pace by distance is the same idea as the Grim Dawn mod's, over 2 to 60 meters. The director's comment names a budget of voices as its next rule. A look around collects every source whole, and so does finding one thing again; pulses need that kept to one look in a while and one read in a frame.

## What was decided, and why

- **The building waits.** The owner chose the board game's check first. One build in the game's folder then holds one change at a time, and what sounds different at the board can only be the refactor.
- **No key.** Pulses are switched on the options screen. Ctrl plus Slash was offered, beside Slash for the sweep and Ctrl plus M for the beacon, and not taken.
- **All people.** Once pulses are on, enemies, friends and neutral people sound. Each kind has its own switch. Things have one too and start silent. Pulses themselves start switched off, as every cue does.
- **Plain stereo stays as it is.** Its loudness by direction is not evened out now. The backlog has it.
- **Ray casting stays with step 4.** The assistant's call, within the plan as it stands: pulses need no ray, and step 4 waits for more walks that stopped. What the game offers is written down for it.
- **The round ends here.** The assistant's choice. A round left open until a check in the game would leave the status untrue for as long as it waits. The building is the next round's, opened by the owner's report from the board.

## What pulses will be

For whoever builds them. The owner's rulings stand above. The rest is the assistant's design, and each number in it is one the ear may change.

- A third sound system beside the beacon and the sweep, under `Audio`, fed by the scene's sounds in every frame. It is standing guidance, and asks the director before every sound.
- Each thing near the player repeats its kind's sound: the sweep's kinds, with their sounds. The pace follows the distance by the code the beacon has, 0.16 seconds at 2 meters to one second at 60.
- A new thing starts at a fraction of its period that a hash makes from its identity, and never in its first frame. The hash is the mod's own and the same on every machine, so a test can name the start.
- Two pulses of one kind closer than 40 milliseconds: the later is pushed past the earlier, in a bounded number of passes. Different kinds are left alone.
- A late pulse moves on by whole periods. After a stand-still, such as a paused game, every thing starts afresh, so nothing sounds all at once.
- A thing that drops out for less than a second and a half keeps its beat. The set of things that sound must not flicker at its edge.
- Between two sounds a thing's identity and its due time are kept, never its place. Each sound is placed from a read made as it plays. Today a look around collects every source whole, and so does finding one thing again. So a look is made once in a while, and the things due in one frame share one read.
- To start with: the nearest six within 60 meters, each kind keeping places for its nearest, as a sweep does.
- The director gets its budget of voices at the same instant, the rule its comment names. A pulse that finds no voice free lets its beat pass.
- Pulses rest while a sweep plays, whatever the beacon does then. They rest in a conversation, on a screen, and while the player is down.
- The options screen gets one switch for pulses, off, and one for each kind: the three kinds of people on, things off. The manual and the field tests get them with the build.
- What the reads cost goes into the log once a minute, as the beacon's course reads do.
- How dense pulses may get is for the ear, so listening files come with the build, one question each. By the pace above, six enemies at 2 meters make 37.5 pulses a second, before the 40 millisecond rule caps a kind at 25.

## What was done

- The Grim Dawn mod's sound code was read again, with its development log and its documents on hazards, on telegraphs and on the other mod's design. Its issues and commit messages were searched for the primes.
- A measurement in a scratch clone: each of the six cues from 24 directions in each of the three renderings, through the real library.
- The game's calls for rays, ways and sight were read from its code, with who in the game calls them.
- The sound plan has the loudness by direction, step 4's pointer to the game's calls, and where pulses stand. The decisions have the three rulings. The backlog has plain stereo, the Grim Dawn mod's ideas for step 4, and where pulses stand.
- The status is written anew.

## How it was verified

- The loudness by direction is counted from the rendered samples, verified on the development machine. The scratch clone is no part of the repository.
- The hash's two multipliers were tested prime by trial division on the development machine.
- What is said of the game is read from the game's code, v1.5.7. The libraries in the game's folder are older than the decompiled copies that were read.
- The whole suite of 4546 tests passes. Each commit was built and tested by itself. The comparison of the commits and the privacy scan were run before the push.
- No code of the mod changed, so nothing was deployed. The game's folder holds the build made from 13c9120 as before.

## Left open

- The building of pulses, with their listening files.
- What each of the game's calls for step 4 costs, and what each does where the engine's own code decides.
- Plain stereo's loudness by direction, on the backlog.

## What awaits the owner

- At a tavern's board, with the build that is in the game's folder: one whole game (B9). Its result decides the merge, and after the merge pulses are built. Then Puluc, after a roll, with a pawn still beside the track (B10).
- Everything else on `docs/FIELD-TESTS.md` stands as it stood.

## The commits

`git log --grep="^Round 143:"` lists them, newest first: on the branch `refactor/board-game` until the merge, and on `main` after it. Five in all, this record the last: its opening, the research, the rulings, the status, and this.
