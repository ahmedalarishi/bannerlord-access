# Round 136: the check of the mission behavior's branch

Started 2026-12-11. State: in progress.

## The owner's notes

Given in the assistant's words, as always.

1. They played with the branch's build of round 135, and it seems to work well.
2. They asked for the logs to be read for anything that does not fit.
3. They asked what comes next, in the plan or beside it.

## What the log showed

- The logs were copied aside before anything else. The session ran the branch's build, made from 7153fda: 533 lines, one warning, no error. `tools/log-privacy.ps1` found nothing private in it or in the sound library's own log.
- A town: the key hint on arrival; both bracket lists and their categories; M, Comma and Period; tracking with Equals, and the beacon to the end; both sweeps; Semicolon and F, which started a talk and went through a door; Q, B, P, X, U, G, Z, R and the arrows; "No battle orders here." for the order keys; F11's sound check; the event log; the pause menu.
- A horse: F mounted it and got off it again. M turned it, and "Horse on course." came three times, once after the rider had steered it away.
- An arena's practice fight: the talk to its master and its number keys, the sweep of enemies, the brackets on fighters, Q, six attacks in the timing log, and the knockout's line.
- Not in the log: a battle, so Backspace, Ctrl plus O and a digit; F on a seat; Ctrl plus M. The fight's own keys write no line, so the log cannot say whether they were pressed.
- Every spoken line was compared by its shape, numbers aside, with the session before, which ran round 133's build. The 36 shapes both sessions have are alike. Each of the 91 that only this session has comes from a name, a place or a screen the session before did not reach, or from a key it did not press.

## What does not fit, and what it is

- P also opened the game's party screen, J its quests, and B, K and L drew the game's "Can't access ... right now!". This is old: round 89 found it, the manual says it, and the decision of round 90 keeps the scene's letter keys as they are. The session before has the same line for B. The encyclopedia that opened once is the game's N; the mod has no N in a scene.
- After the player mounted, the list of mounts held one horse of two, a meter away, under the same name as the ridden one. The code leaves out a horse with a rider, the game had given the player the mount when "Mounted" was said, and the list fell from two to one. So the line named the other horse.
- At the arena's door the log says "Object released" before "Object used". The game ends the scene from inside its own use of the door (read from the game's code, v1.5.7), so the release comes first. Nothing is spoken there.
- "Player dismounted: no name." The line names a horse only when one is mounted, as it did before the round.

## What the watch list found

- The one warning: the sound output took 3523 ms to open. Of that, 2602 ms went into making and writing the library's settings and ear data in the game's folder, and 761 ms into loading the library. It is the sixth slow opening. Of those whose steps the log names, it is the first where the files took the most.
- In the town a minute of the beacon's course reads averaged 2.66 to 3.84 ms a read, as round 133 saw there. The longest single read was 21.64 ms, the highest a record names, above the line of 18 but not far above it. In the arena a read averaged 0.98 ms.
- Slow key presses in the scene: a bracket press of 54.1 ms on a list of 54 people, the others from 11.7 to 26.8 ms, in the range of earlier rounds.
- No log line on the game's thread took over 1 ms. The sound device paused once, while a scene loaded. No sweep without sounds, no way that ended in "none", no stuck popup.
- By the town's gate, on the way to the horse, the character stood at one spot while M was pressed six times. The way from there and the way for the body's width differ in their first two points and meet at the third. Whether the character had stopped there is the owner's to say (S24).

## Progress

- The record is opened. The questions go to the owner next: the merge, the old branches, and the next work.
