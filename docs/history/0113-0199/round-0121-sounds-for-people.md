# Round 121: the sweep's verdict, and sounds for people

Started 2026-12-07, finished 2026-12-08. State: finished.

The owner listened to the four sound files of the sweep, used the sweep in the game, and sent notes with the build of round 120. Two wishes came with them: an option for the path beacon, and cue sounds that tell kinds of people apart.

## The owner's notes

Given in the assistant's words, as always, under the owner's own numbers.

On the sweep, the files first:

1. The first file, left to right: each thing's place could be told. A front corner sounded a little like a back corner, though the difference was heard; its distance seemed to be the reason. In the game, things behind have a sound of their own.
2. The second file, ahead and behind: the two can be told apart, and the comparison is clearer there.
3. The third file, near and far: told apart without much trouble.
4. The fourth file, twelve things: the pace is fine.
5. The sweep with the path beacon on sounds right. An option could let the beacon go on ticking through a sweep, for those who want that.
6. The sweep works in the game too, also while following the beacon, which paused for it as designed.

Further notes:

1. The mod says "Reached" at the tracked thing. The owner asks whether that was among the field tests, and for a look into the log.
2. A few more small cue sounds are wished for, for kinds of people: enemy, allied, neutral. The neutral one is to be very soft, something like a "vu" or a "wu", since it will be heard the most.

## The owner's answers while the round ran

- Slash: everything around the player for now, and Shift plus Slash for enemies only. It may change later.
- A walk that had stopped in the log: only the research at first.
- The path beacon's ten degrees for "on course" stay. What the sound check on F11 does to the beacon, Q14, was not clear as it was put.
- At the round's end, Q14 in plain words: the beacon stays quiet for the second in which the check's two ticks play, since they are its own sound.
- And on the walk that stopped, with the research at hand: measure first. It was built at once, so that the next session in the game brings the numbers.

## What the log says

One session, with the build of round 120's end. No warning and no error.

- "Reached Arena, door." stands in it, at the tracked door. The line is the mod's own and had no field test to itself. The two that come closest, S6 and S15, ask for F right after it, and that was not in the session.
- Leave the field tests: E1 to E4 by the owner's answers, S1 and S2 by the owner and the log, P27 by the log ("No action here." on the player's own hero).
- Narrowed: A8, since the hearing quiz opened on its new keys and was closed on its Close row. S7, since "smithing" was said and a greeting was not.
- The sweep started over when Slash came again in the middle of one, as designed. The sound output opened in 888 ms.
- 22 slow key presses. The slowest: loading a save, 1432.1 ms; the first bracket press on the map, 473.6; entering a scene, 339.3; one press of M, 255.3; the saved games, 154.7; a transfer on the party screen, 92.0. All other keys in a scene stayed under 27.
- The press of M is the quarter-second gap that round 108 saw once. It is the reason for the new measurement below.
- At a town's gate with time paused, G said that Space starts the journey. The town's menu then opened by itself.
- At one spot of a town, the path key gave the way again and again while the character did not move on: "The walk that stopped", below.

## The sounds for people

Three new cue sounds, made by code like the others.

- **Neutral: the coo.** A soft "woo" that swells and opens. It is the softest of the six, because it is heard the most.
- **Friendly: the chime.** A small chord, struck once.
- **Hostile: the growl.** Short, low and rough. It says who is there. It is no alarm: the warnings of the sound plan's step 5 need a sound of their own.

Why a "wu" and not a "vu": a "v" buzzes, and roughness is now the enemy's sign. A buzz in both would blur the two kinds that matter most to tell apart.

What a sound is has to be told at any distance, and distance moves its pitch. So the three differ in more than pitch: the synthesizer learned to let a sound swell, open, be rough, or be a chord. The three old sounds came out bit for bit the same as before, in all 225 versions of each.

The first coo was wrong, and measuring found it before anyone had to listen. Its overtones came in so quietly that the opening could not be heard: 4.0 dB near and ahead. It is 12.8 now, and a test holds every version to at least 8.

## What was built

1. A cue can swell, open, be rough or be a chord (8787145), the three sounds (132e0d2), and the coo made to open (aeff63e).
2. Slash for everything, Shift plus Slash for enemies (610861f). The sweep's line counts what was played, kind by kind.
3. The option "Path beacon during a sweep", off by default (a8dd35e).
4. A slow key press says in the log what the log's writing and the speech calls took of it, and how many garbage collections fell into it (ea30dd2). Waiting for the log's lock cannot be the cause of the gap seen twice. Left as candidates are the write itself, the speech call and a garbage collection.
5. G says "Already there." where the game meets the target without waiting for time (611c133). Read from the game's code, v1.5.7: an order to move is answered in the map's next frame, paused or not.
6. Five listening files, and the scenes they come from (5088b0a). The audition tests share one set of sounds, which took the suite from 53 seconds back to 42 (1efc3d6).
7. Seats, doors, items and training targets are told apart by the game's own number, and no longer by their place in whole meters (529b5f6). Two seats side by side could share one identity: the brackets could then not step past the pair, and a sweep would have played one place twice. Found in the code while building the sweep; no report of it.
8. At each press of M the log gets the way for the player's own width beside the way as today (d281073). It runs after the spoken line. Nothing about walking changes, and it goes out once the cause is settled.

## Chosen while building

All of it can be undone. The owner hears of it in the round's reply.

- "Everything" is every list of the brackets together, doors and seats included.
- A sweep still plays twelve at the most. Each of the four kinds keeps three places for its nearest, so that a room full of seats does not hide the one enemy in it.
- A seat someone sits on, and the quest marker over someone, are not played beside the person.
- Whatever is no person keeps the ping. The four sounds are four rows of the options screen.
- The identity of an item also holds its name, since the game gives a number again once it is free.

## What was measured

All on the development machine, through the sound library.

- Sharpness, in acum: coo 0.74, knock 1.05, chime 1.10, growl 1.17, tick 1.42, ping 1.86. The tick is the one a listener found not too sharp.
- How far apart two sounds are, as a picture of their spectrum and shape: the coo's nearest neighbor is the chime, at 1.03. The ping and the knock, which a listener tells apart, set the least that is asked for.
- A person behind, as it reaches the ears, against the same person ahead, quieter and duller in dB. The library's ear data: neutral 5.2 and 3.5, friendly 4.3 and 4.4, hostile 6.0 and 6.9. The mod's head model: 4.4 and 5.4, 4.9 and 4.7, 4.8 and 7.5. Plain stereo: 7.8 and 5.4, 8.3 and 4.7, 8.2 and 7.4.
- Making all versions of one cue, the middle of seven runs: tick 50 ms, knock 86, ping 98, growl 182, coo 196, chime 316. They are made while the sound output opens, so the first sweep waits for one of the two only.
- One look for doors cost 3.6 to 3.9 ms on average in the owner's log. So each sound of a sweep asks only the list its thing came from.
- The fourth file sets the coo against a plainer one that does not open: 0.60 acum, 1.20 from its nearest neighbor, the knock.

## The walk that stopped

Everything here is read from the game's code and files, v1.5.7, and from the log. Of it, only the first part of the test below was built: the path asked both ways.

**The spot.** The scene is `vlandia_town_c`. The walk stopped at the east end of a wooden fence, with a cart and a loose wheel behind it. Nobody stood ahead. A goose cannot be fully ruled out.

**The likely cause, not proven.** The mod asks the game for a path for a body that has no width. `ScenePathSource` calls `GetPathBetweenAIFaces` with a radius of zero. The spot lies 5 centimeters inside the border of the walkable ground, and the line to the next turn never gets further than 12 centimeters from it. Where the game asks for a real body, it passes that body's radius: 0.37 meters for a person, 0.4 for a horse. Zero goes with its estimates.

**What is open.** What the engine does with the radius lies in its native code. The walkable ground already keeps about 0.4 meters from the fence's middle line. So what exactly held the body is not known.

**What would settle it: a test in the log.**

- At each press of M, the path asked both ways, with the width and without: how many corners, where the first one is, how long the whole way is. In the open, at the corner of a house, in a doorway, against a wall.
- At each stop: what a ray meets at half a meter, one meter and one and a half, and where the walkable ground ends.

**If the test confirms it.** The path is asked for with the body's width first, the horse's when riding, and without it where there is no such path. This may prevent such a stop. It does not lead out of one.

**Saying what is in the way.** A design, for the owner to weigh:

- When the player wants to move for a second and gets less than a quarter of a meter, one line is said, once for each key press. It comes again after a new press, a meter of movement, or a turn of more than 45 degrees.
- The lines: "Townswoman is in the way.", "Gate is in the way.", "Something is in the way.", "Walkable ground ends here.", "Blocked."
- The owner's to decide: whether the line also names the free side, as in "free to the right".

**What the game can be asked.** `Mission.RayCastForClosestAgent` for people. `Scene.RayCastForClosestEntityOrTerrain` and `Scene.BoxCast` for things. `Scene.GetLastPointOnNavigationMeshFromWorldPositionToDestination` for where the walkable ground ends. The wish to walk is `Agent.MovementInputVector`; on a horse it is only forward and back.

**Seen in the mod's path code, and left alone.** A first point of the path within half a meter is dropped, and it may be a real corner. A corner counts as passed within two meters, which can skip one that the path still needs.

## Seen and left alone

Three findings about travel on the map are in `docs/BACKLOG.md`: a quest's party that cannot be seen, the bracket line at a town's own gate, and the quest notes read at each bracket press.

## What was verified, and how

- The owner's two logs were set aside before anything started the game.
- Each rule of the round was broken on purpose in a scratch clone: 105 breaks. Five of them were not caught at first, and each got its test: a long rise, a pitch that lags with its overtones, a rise of no time, an overtone after the cue's end, a thing with the number zero. All 105 are caught now.
- The whole suite of 3160 tests passes. Each commit was built and tested by itself.
- The five listening files were rendered again at the end and are, bit for bit, what the code makes.
- The build was deployed, and its check start reached the main menu with no warning. A first try had copied nothing, because the script's output was cut short while it ran. The log's "Build:" line showed it.
- None of it has been heard or played yet: E5 to E9, A9, M11, S20 to S24 and F13 await the owner.
