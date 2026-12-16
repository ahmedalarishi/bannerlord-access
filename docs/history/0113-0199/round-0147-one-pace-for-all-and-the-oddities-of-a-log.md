# Round 147: one pace for all, and the oddities of a log

Started 2026-12-16. State: open.

## The owner's notes

Given in the assistant's words, as always. They came after a session with the branch's build, made from 784a0d3, and after the sound file of round 146.

- **The sound file.** Way two sounds more natural and is the one to keep: everybody at exactly the same pace.
- **The key tour.** Most of the keys were gone through, and everything did what it should. A few may have been missed.
- **The log** is to be read for anything odd.

## What was decided

- The branch `refactor/input-actions` was checked in the game by the owner. It was merged into `main` without a merge commit, pushed, and deleted on GitHub and here once `main` held all its commits.
- Way two is the pace: everybody who is no enemy keeps exactly the calm pace of the options' row. A person's own share in the pace goes. Where each one begins within a period stays their own, so people do not all sound at once, and two like sounds still keep 40 milliseconds apart. b1f57ce.
- The appearance and the kingdom screen turn their category on the game's Q and E as the options screen does, and said nothing. They follow the rule of the smithy and the options screen, without a question of their own: the new category is said once, whatever turned it, and the cursor stands on its row. One declaration for each screen, so it is easily undone.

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

### The oddities, each with its cause and what became of it

Each is a fault of the mod and mended in this round, where its line does not say otherwise.

1. **The party screen after Space.** Space moved a prisoner and said nothing. The cursor was a bare place in the list: when the last one of a kind left, the next row moved up under the cursor, and the next Space moved somebody else. An older log shows that this has happened. Recruiting, the army screen and the barter table had the same fault. Every row now says who it is, the cursor follows it, and where the row is gone it stays in the gap between its neighbours. 4583e8f, 89e95b1, 03b9592.
2. **The encyclopedia between two pages.** The game lets go of the old page and builds the new one inside one key press. The mod spoke at the letting go, so the name of the screen below was heard for a moment at each change of page. It is said at the next frame now, if nothing else has come up by then. d19df37.
3. **The key hint in a talk's own scene.** The game plays a talk from the clan screen in a scene of its own. The mod took it for a place to walk in and named the brackets. c77f06d.
4. **"Start in first person" used up by such a scene.** The game shows a talk's own scene in first person by itself. The mod noted "in first person already", which used up the session's one switch, and the game put the old view back afterwards. The tavern that followed stayed as it was. The start passes such a scene over now. c77f06d.
5. **A tab turned by the game's own Q and E said nothing** on the game's options, on the appearance screen and on the kingdom screen. On the options screen the mod then also went on reading the rows of the tab before. The log shows two spots that fit; it names no keys, so the code is the proof and not the log. 5861ce1, 3251f09. No screen used the engine's older way any more, so it went: be87490.
6. **"Off the map." beside a town.** The point the camera looks at has no ground that the game knows, as under a town's walls. It now says "No open ground", with its direction and its way. 11ba2c8.
7. **"Nothing to interact with nearby." while sitting down.** Not mended. True for that moment: the game lists the seat only once the character sits. It stands in the backlog.
8. **Time runs after "Paused."** No fault. The arrow keys steer the party, and time runs while one is held. Once it is let go the party waits, and the game lets time stand again by itself (read from the game's code, v1.5.7).
9. **The destination cursor after loading again** stood where it stood in the game before. A campaign's map now comes up with nothing chosen. 46fd932.

No faults either: "Reached" right after a bracket press, when the target is within reach already; Left on a screen's title, which has nothing to change; a stretch of pulses that ends when the game stood still for a moment; the game's own lines that a panel cannot be opened.

### Found beside them, while reading the game's code

- The barter table offered one, whatever amount had been chosen: the game sets the amount back to one as a stack goes into the offer. The mod now sets it again. eae683a. The manual had the way to change an amount wrong: 3eb9855.
- The game has keys that move everything at once, in a trade, on the party screen and in recruiting, and the mod says nothing at them. They stand on the keys page now.
- The volunteers chosen in recruiting go into a column of their own on the screen, which the mod does not read.
- The party screen shows the wounded of each troop, and each list's size with its limit. The mod says neither.

## Progress

- Done: the logs, the branch, the pace, and the faults 1 to 6 and 9, tests first, one commit each.
- Next: the three checks and a push. Then four questions to the owner: what Space says after it moved a thing, the chosen volunteers, the keys that move everything, and the party screen's numbers. They are built by the answers.
