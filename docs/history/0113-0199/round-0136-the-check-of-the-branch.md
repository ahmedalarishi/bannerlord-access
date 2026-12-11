# Round 136: the check of the mission behavior's branch

Started and finished 2026-12-11. State: finished. The branch of round 135 is merged into `main`.

## The owner's notes

Given in the assistant's words, as always.

1. They played with the branch's build of round 135, and it seems to work well.
2. They asked for the logs to be read for anything that does not fit.
3. They asked what comes next, in the plan or beside it.
4. Asked in the question dialog, they chose to merge now, to delete both older branches, and step 8 of the plan next, with a subagent on the translation beside it. They said the character had stopped at the town's gate: walking on with M changed nothing, and turning to go around did.

## What the log showed

- The logs were copied aside before anything else. The session ran the branch's build, made from 7153fda: 533 lines, one warning, no error. `tools/log-privacy.ps1` found nothing private in it or in the sound library's own log.
- A town: the key hint on arrival; both bracket lists and their categories; M, Comma and Period; tracking with Equals, and the beacon to the end; both sweeps; Semicolon and F, which started a talk and went through a door; Q, B, P, X, U, G, Z, R and the arrows; "No battle orders here." for the order keys; F11's sound check; the event log; the pause menu.
- A horse: F mounted it and got off it again. M turned it, and "Horse on course." came three times, once after the rider had steered it away.
- An arena's practice fight: the talk to its master and its number keys, the sweep of enemies, the brackets on fighters, Q, six attacks in the timing log, and the knockout's line.
- Not in the log: a battle, so Backspace, Ctrl plus O and a digit; F on a seat; Ctrl plus M, since the beacon was on from the settings; CapsLock, since both of Z's lines say "running"; Ctrl plus an arrow, whose "View leveled." is missing. Apostrophe answers as Semicolon does, and Shift plus Equals as a bracket press, and the fight's own keys write no line, so the log cannot say whether those were pressed.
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
- By the town's gate, on the way to the horse, the character stood at one spot while M was pressed six times. The owner confirmed that it had stopped there. The way from there and the way for the body's width differ in their first two points and meet at the third: the second steps aside first. All 21 ways the log has from that town differ for the body's width, and so did 195 of the 271 in the session before. A difference alone therefore says little; it is the first stop measured, and more stops decide it.

## What was decided, and why

- The merge, as proposed: `main` moved up to the branch without a merge commit. The check covered a town, a horse and a fight, and the log agreed. What it did not cover stays on the field tests, and a fault found there is mended on `main`.
- The older branches, as proposed: `refactor/wiring` and `trial/translation-german` were deleted on GitHub and here, after git showed that `main` holds every commit of both. After the merge the branch of round 135 went too, and so did the local branch that kept its commits from before the rebuild.
- The next work, round 137, as the owner chose: the plan's step 8, one family at a time, each on a branch of its own with the owner's check on its screen, the trade first, then the smithy and the board game. Nothing a player hears is meant to change. Beside it a subagent builds the translation's fourth family in a scratch copy, in all 12 languages: the short pieces glued to a row, the fallbacks and the trainers' words.
- The stop at the gate is one measurement. The item in the backlog and S24 stay until more stops are in a log.

## What was done

- `main` was pushed with the 35 commits of rounds 135 and 136, and the branches were deleted, on GitHub and here. Every branch but `main` is gone.
- The plan: step 6 done, step 8 next.
- The field tests: the sixth slow opening in the watch list; the first stop in S24; S26, new, for the keys of a scene that the log does not show, the seat among them. With S26 the file passed its 20,000 characters, so A4, A7 and A12, which each need a new campaign first, moved to the second part.
- The backlog: the slow opening's numbers, and the first stop with both ways.
- The status, written anew.
- The translation's subagent was started for round 137. It works in a clone of its own and pushes nothing.

## How it was verified

All of it verified on the development machine.

- The repository's guards passed after the documents changed: 453 tests.
- `git merge-base --is-ancestor` showed both older branches inside `main` before they were deleted.
- The three newest saves name the version of Harmony the game loads, v2.4.3.249. So the tour of round 131 can run; its first full run waits for the owner's word at that time.
- Each of the round's commits built and passed by itself before the push: 4347 tests each.
- The comparison of the commits found no run of lines written twice. Two files are changed by more than one commit, each time for another concern: the field tests by three, this record by two.
- The privacy scan found nothing open.

## Left open

- Why the library's files took 2.6 seconds this time, where the session before took 25 ms for the same step. The watch list keeps counting.
- The stop at the gate: more stops decide whether the path keeps the body's width.
- `docs/TRANSLATION.md` still speaks of step 6 as to come. The subagent rewrites that paragraph with its family, so that two writers do not meet in one file.

## What awaits the owner

1. In a scene: S26, the keys that the log of this check does not show, F on a seat among them.
2. In a battle: F11, F12, F2, F5, F6 and F1, which also check round 135's keys there.
3. Wherever a walk stops: M once on that spot, then go around (S24).
4. Round 137's branch for the trade, when it is ready: one visit to a trade screen.

## The commits

`git log --grep="^Round 136:"` lists them, newest first: 7 in all, this record the last.
