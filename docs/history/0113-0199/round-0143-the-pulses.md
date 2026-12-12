# Round 143: the pulses

Started 2026-12-12. State: in progress. The board game's branch of round 142 still waits for the owner's check at a tavern's board. Where this round's commits stand until then is asked of the owner with the round's other questions; this opening stands on that branch, not pushed, and moves with the answer.

## The owner's notes

Given in the assistant's words, as always.

1. Through the question dialog at the end of round 142, they chose the next work: the sound plan's pulses, the rest of its step 3. Things of a kind that sound by themselves, each on its own clock.
2. While the research ran: study the Grim Dawn mod of round 99 more deeply. It holds several ideas that may serve here, among them ray casting, constant power panning, and placing sound sources by prime numbers so that they do not overlap. Whether the primes keep sounds apart in time or decide where a source is placed was not clear to them, and is to be found out.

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

## Progress

- Done: the research, above.
- Next: the round's questions, together, through the dialog. Then the building, tests first.
