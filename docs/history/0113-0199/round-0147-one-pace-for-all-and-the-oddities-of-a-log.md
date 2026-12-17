# Round 147: one pace for all, and the oddities of a log

Started 2026-12-16, finished 2026-12-17. State: finished.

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
- The game has keys that move everything at once, in a trade, on the party screen and in recruiting, and the mod said nothing at them.
- The volunteers chosen in recruiting go into a column of their own on the screen, which the mod did not read.
- The party screen shows the wounded of each troop, and each list's size with its limit. The mod said neither.

The last three were put to the owner, and are built: the next headings have them.

## The four answers

Four questions came out of the log and of what the game's code showed beside it. They were put in one dialog, and each answer is built as chosen.

1. **After Space moves something.** The mod says what was done: "Moved one Imperial Archer." How many are left is read with the arrow keys. The row as it then stands was proposed and not chosen.
2. **Recruiting.** Those you chose are read, under a heading of the mod's own, "Chosen", since the screen's column has no title. Then the screen's numbers and its button for everybody.
3. **The game's keys that move everything.** What was moved is said, for the key and for the button alike: "All troops given. Yours: 1." The manual has the keys.
4. **Two things more that the screens show.** Both were chosen: the party screen's numbers, and why Enter does nothing.

## What was built on them

- **Why Enter does nothing** (c4aad73). A screen names the game's Done button in its declaration, and while that button is grey Enter says the reason of its tooltip. Seven screens have it: recruiting, the party, an army, Manage Troops, an election, the clan's popups of cards, a random event.
- **The party screen's numbers** (0ad8db1, 72a890b). Each list's first row says its size, its limit and its wounded; a troop's row says its wounded, and a hero's row "wounded". A list that the screen hides is not read any more: the game fills all four in every mode. The list was first moved into a class of its own, with no change of a word or a key; in its tests only a method's name differs. That is a small refactor, and it went to `main` with the feature it was for, since one sitting checks both.
- **What Space moved** (5501f8f). The number is what the screen lost, counted before and after the press: the game takes five with Shift held and the whole stack with Ctrl, and it may take none without a word. Then the mod says "Nothing moved." In a trade the word follows what the screen was opened for: bought and sold, took and gave, or discarded.
- **Everything at once** (8fc9210). Three screens name seven methods of the game's, and one patch goes over each by its name. The game runs the same method for its key and for its button.
- **Recruiting** (cda94b0), as a class of its own.
- **The pile that is destroyed** (33057a0), found on the way. The opening words of the map's inventory warn of it, and they knew it by the game's English word. In every other language of the game the warning was never said. They ask now what the screen was opened for.
- **The documents.** The field tests have a third file, for scenes (7bd9801): the first was almost at its limit. The rulings, the code map, the keys page, the backlog and the new field tests are 5f27a52.

### Chosen by the assistant, and easily undone

- In a trade's words: in a warehouse and with another party of the player's own "Gave", though the game's own button there says "Sell" or "Discard", because the things change hands.
- "Filter: Armors." behind what a key for everything moved, since the game leaves what its filter hides. And two numbers where somebody stays who could have gone: "15 troops given, 3 left."
- In recruiting: "Your gold" among the numbers; "Wages" in place of the game's hover text "Weekly Wage", because the number is the day's; no price on one you chose, since the screen shows none there.
- An empty list of the party screen gets a heading only while it has room in it.

## Two questions more, at the end

They were put once the four answers were in the game's folder.

1. **Ctrl plus Space.** On the party screen it did what U does, for everybody who was ready, though the manual said that it moves a whole stack: by the ruling of round 70 it was the mod's second action on every screen, so the press never reached the move. The answer: it moves the whole stack, on the party screen and in a trade. A screen now declares it, and its second action is on U alone (46ee9f8). In a trade the key then lands on rows that Space moves nothing of. They said nothing at all, and say so now: "No action here.", and on a thing that is worn "U unequips it."
2. **The input system's next stage.** Keys that can be changed were chosen first. The owner then changed that to the combat mode. So the filter that keeps a key from the game comes next, as a probe that takes nothing, and the mode after it (3584af2).

Not built, and in the backlog: 23 rows of hand-built screens had no answer to Space, four of them in the trade. The engine could say "No action here." for all. It was tried on a copy, and every test passed. The kingdom screen would then say it too, where Space reads a row of its lists again today, so that is weighed first.

## Read in the game's code on the way, v1.5.7

- With too little gold in recruiting, Enter also opens the game's own question about the party's limit where that is passed too, and its Yes then does nothing.
- What the game's keys for everything leave, and where they stop, stands in `docs/KEYS.md`. The two warnings for a player stand in the manual: E on the party screen from the map, and D in the inventory from the map.

## How it was verified

On the development machine:

- Each rule was seen failing first, by its own tests.
- 166 breaks on purpose in a scratch clone. Eight were not caught at first: tests were missing, were added, and the eight were tried again. All were caught in the end.
- Each commit was built and tested by itself. The whole suite: 5204 tests pass.
- The commits were compared with each other, and the privacy scan found nothing open.
- Two check starts with the finished code reached the main menu without a warning. The patch found all seven methods that move everything: "7 of 7 are watched."

By the owner: the sound file, and the key tour. By the session's log: the pulses' pace and their number at once.

## What is open

- Nothing that was built in this round has been heard in the game yet. The items: M14 to M16, T11 to T14, S27, S34, P9, P30 to P37, A18, X33 to X37.
- A17: the keys that the tour did not reach.
- Seen and not mended, in the backlog: oddity 7; the two popups of the party screen and its other numbers; the padlock on an item or a troop; the game's reset, which has no key; grey Done buttons that the game gives no reason for; the rows' words on the inventory's other side.
- The new sentences are English in every language. The backlog lists them for the translation.
