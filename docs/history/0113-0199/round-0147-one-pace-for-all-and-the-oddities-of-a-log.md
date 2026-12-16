# Round 147: one pace for all, and the oddities of a log

Started 2026-12-16. State: open.

## The owner's notes

Given in the assistant's words, as always. They came after a session with the branch's build, made from 784a0d3, and after the sound file of round 146.

- **The sound file.** Way two sounds more natural and is the one to keep: everybody at exactly the same pace.
- **The key tour.** Most of the keys were gone through, and everything did what it should. A few may have been missed.
- **The log** is to be read for anything odd.

## What was decided at once

- The branch `refactor/input-actions` was checked in the game by the owner. It was merged into `main` without a merge commit, pushed, and deleted on GitHub and here once `main` held all its commits.
- Way two is the pace: everybody who is no enemy keeps exactly the calm pace of the options' row. A person's own share in the pace goes. Where each one begins within a period stays their own, so people do not all sound at once, and two like sounds still keep 40 milliseconds apart.

## What the log showed

All of it is read from a copy of the session's log, and counted.

- No warning and no error, and nothing private. The sound output opened in under a second. The log ends with its last line, and no log line held up the game for more than a millisecond.
- No screen that the mod does not know, beyond those that older logs have named. 34 lines for a slow key press; the long ones are the game building a screen of its own.
- Pulses ran in a tavern in ten stretches. In the longest, 29 seconds, four people at the most sounded at once, and each about every 2.06 seconds. No beat was passed over.

### What the key tour did not reach

Held against the catalog of the mod's keys. Nothing here is a fault; these keys have not been pressed in the game since they read their names from the catalog:

- the hearing quiz;
- in a scene: the two sweeps;
- in a fight: J, L, I, K, H and the numpad;
- in a battle: Backspace, Ctrl plus O and the digits;
- the smithy;
- the encyclopedia's search with letters.

### The oddities, each with its cause

Faults of the mod, to be mended in this round:

1. **The party screen after Space.** Space moved a prisoner and said nothing. The cursor is a bare place in the list: when the last one of a kind leaves, the next row moves up under the cursor, and the next Space moves somebody else. An older log shows that this has happened. The barter table has the same fault, and Space in a trade is silent too.
2. **The encyclopedia between two pages.** The game lets go of the old page and builds the new one inside one key press. The mod spoke at the letting go, so the name of the screen below was heard for a moment at each change of page.
3. **The key hint in a talk's own scene.** The game plays a talk from the clan screen in a scene of its own. The mod took it for a place to walk in and named the brackets.
4. **"Start in first person" used up by such a scene.** The game shows a talk's own scene in first person by itself. The mod noted "in first person already", which used up the session's one switch, and the game put the old view back afterwards. The tavern that followed stayed as it was.
5. **A tab turned by the game's own Q and E says nothing** on the game's options, on the appearance screen and on the kingdom screen. On the options screen the mod then also keeps reading the rows of the tab before. The log shows two spots that fit; it names no keys, so the code is the proof and not the log.

Small, and weighed further below or in the backlog:

6. **"Off the map." beside a town.** The point the camera looks at has no ground that the game knows, as under a town's walls. The words are wrong there.
7. **"Nothing to interact with nearby." while sitting down.** True for that moment: the game lists the seat only once the character sits.
8. **Time runs after "Paused."** The game's arrow keys steer the party and let time run. The mod names the time only after a time key.
9. **The destination cursor after loading again** stands where it stood in the game before: the mod never clears it at a load.

No faults: "Reached" right after a bracket press, when the target is within reach already; Left on a screen's title, which has nothing to change; a stretch of pulses that ends when the game stood still for a moment; the game's own lines that a panel cannot be opened.

## Progress

- Done: the logs copied aside and read, the branch merged.
- Next: the pace, then the faults 1 to 5, tests first, one commit each.
