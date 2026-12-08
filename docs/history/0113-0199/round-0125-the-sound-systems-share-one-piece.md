# Round 125: the sound systems share one piece

Started 2026-12-08. State: open. It is a refactor, so it runs on the branch `refactor/sound-supply` and is merged only after the owner's check in the game.

## The owner's word

Given in the assistant's words, as always.

1. In round 124 the owner was asked whether the plan's step 3 should begin, and said: begin it now, on a branch of its own, after that round's other work.

## What the step is

It is step 3 of `docs/PLAN-2026-12.md`, from the finding under "Repetition" in `docs/CODE-REVIEW-2026-12.md`.

- The path beacon, the sweep, the hearing quiz and the options screen's sound preview each carry their own copy of three things: the sound output is open, the sound is made, the cue is known.
- One shared piece replaces the four copies.
- Nothing a player hears may change, and no line of the log either.
- The review's second point belongs to the same step where it fits: one shared harness in the tests for frames, clocks and naming a played cue.

## What was read before the first line of code

- The beacon keeps whether the output was asked for and whether it is ready. It has its three cues made away from the game's thread, and takes a cue by name without regard to capitals. An output that does not open switches the beacon off and says so in the log.
- The sweep keeps the same, and a third state besides: the output failed. It waits for the output and the sounds for a limited time, and then answers in words alone.
- The quiz keeps only that it waits for the output, and says so when its key is pressed again. Its sounds are made when they are played.
- The options screen's preview keeps the sound that was asked for last. It plays only that one, once the output is open and the screen is still up.
- All four ask the sound check for the output, and all four share one cue player.

## The design that is meant

Not built yet, and so not settled.

- One class under `src/BannerlordAccess/Audio`, used once by each system, with that system's own state.
- It asks for the output once at a time and knows three states: not asked, ready, failed.
- It has cues made away from the game's thread. A failure is logged in the system's own words.
- It answers whether a set of cues is ready.
- It takes a cue by name without regard to capitals, or keeps the one before and warns.
- Each system moves onto it in a commit of its own, with that system's tests unchanged and passing.

## Progress

- Done: the branch, and this record.
- Next: read the four systems' tests. Then the shared piece's tests, the piece itself, and the four moves, one commit each.
- Then: the whole suite; every new rule broken once in a scratch clone; each commit built and tested by itself; the documents; a deploy of the branch's build and a check start; this record finished as the branch's last commit.
- The branch is local. Whether it is pushed as a backup is the owner's to say.
- Owed from round 124 and not yet asked: whether the two logs from before the move, which still lie in the game's folder, are taken away. Nothing there is touched until the owner says so.

## What awaits the owner

Nothing yet. Once the branch's build is in the game: the hearing quiz at the main menu; then in one town the sound check, the beacon, a sweep, and a sound preview on the options screen.
