# Round 163: siege engines on the map

Started 2026-12-23, finished 2026-12-24. State: finished.

## The owner's notes

No notes from the game open this round. It comes from two dialogs: the one that closed round 162, and one before the building.

1. Next: the siege engines on the campaign map. While the player commands a siege, they choose what the camp builds.
   - 1.1. The list opens from a row of its own in the siege's menu, "Siege engines", and Left closes it. Slash stays as it is.
   - 1.2. As the camp is ready and no engine is chosen, that is said once.
   - 1.3. "Cancel" on an engine that is being built asks first. "Move to Reserve" does not.
2. Enter presses the row on the quests screen and on the town management screen too, as it does on the kingdom's and the clan's since round 162. Escape closes them.

While it ran, the owner asked for independent work to go to helpers, and what is left of the input plan. That work is round 164.

## What the logs and the code show

The two logs at hand are the ones that round 162 read. The build from dc5eaeb1, which holds all of round 162, was not played with when this round began. What the game does is read from its code, v1.5.7, and lasting facts stand in `docs/SIEGE-ENGINES.md`. New since round 162:

- The game has one choice for all places. A click of the mouse turns it to another place, and its buttons then act on that one.
- A button that takes an engine away fails where the engine is gone by then.
- The game says in words that an engine was hit or destroyed and that a wall is cracked. It says nothing as the camp or an engine is ready, and nothing over the places.

## What was decided

The owner's answers stand in `docs/DECISIONS.md` and `docs/DECISIONS-KEYS.md` with [163]. The assistant's choices within them, all easy to undo:

- The names of the places are the mod's: "Ram's place", "Tower's place 1", "Ranged place 1", and "Place 1" for the besieged. The screen has a circle for each, and no word.
- The player's side stands first, then the walls, then the enemy's. The game's own order follows the camera.
- Time stands still while the list is open, as on the mod's other screens, and goes on as before when it closes. With the mouse one can choose while time runs.
- Who does not command can read the list. Space then says the game's "You are not in command of this siege."
- The row is not in the menu while the fight goes on in the lord's hall, since the game takes no new engine there.
- Space alone opens the row. Enter is the game's in a menu, for its event log.

## What was done

- Enter presses the row on the two screens: 021d4473.
- A list that opens in another list's place is a class of its own: 1450a7eb, and 58d367ea for what the siege needed of it. A party's popup and the siege's engines share it.
- A screen can have a row of the mod's own behind the game's list: 0b8d2a81. A screen of the mod's own can open from a row: 54ba62cf.
- What the mouse shows over an engine or a wall can be read, whole and line by line: 4766dbec.
- "No siege engine chosen.", once, to who commands: 9574356b.
- The list itself, with the game's choice for each place: 3837fc89. The row that opens it, and the manual: 9243e4b4.
- The rules that no test held have one, and what did nothing is gone: dc75b201, ee3a7a3e.
- `tools/dev/game-texts.py` looks up the texts of the game's that the mod names by id, for the next update of the game: 59097eed.
- The documents: fa7e5c4e.

Two faults of the mod's own were found on the way, both in a party's popup, by reading and not in a log:

- The first action of the popup was not said where it had the same place there as the party had on the panel. That is so for the third party of an army. It is said now: 80b53fc0.
- Where the party had gone by the time its popup closed, the cursor came to the top of the panel. It comes to the row in its place now: 58d367ea.

A helper who had not built any of it read the round's commits up to 9243e4b4 against the game's code. What came of that:

- One fault, older than the round, and dangerous since it. In a menu the cursor was a place and no option. Where the game turns one menu into another in place, a Space meant for "Siege engines", the fourth option, would have pressed the fourth of the new one. For a garrison that comes out against the camp that is "Surrender.", and the game does not ask. A row belongs to the list it was chosen in now, so in the new menu nothing is chosen: f70191ef. The logs of round 162 show the harmless half of it: from the keep back to the town, and Down went on in the middle of the town's options.
- Five statements in the manual and in comments that were not true, such as that the game never builds by itself for who commands. The list was right in each case: 997fa6df.
- Seven rules that no test held in what the helper read. Each had one by then, or was gone with its line: dc75b201, ee3a7a3e.

## What was verified, and how

Verified on the development machine:

- The whole suite, 7891 tests, none failed. The round began with 7736. Each of the round's commits was built and tested by itself, and passed.
- Each change was seen failing first. Then the rules were broken on purpose, in 149 ways. No test caught 21 of them at first. Eleven are caught now, by new tests. Six stood in lines that changed nothing: five of those are gone, and one stays, since it says plainly what the lines after it come to. Of the last four, one is where the parts are wired together, and three are ids of the game's texts: no test can hold those, since the texts are in the game's folder alone. A script holds all 19 of the mod's against the game's files now, and found each of them there.
- The three check starts of the build from 997fa6df passed: the main menu, no warning, and the game closed by itself each time.
- The commits compared with each other: 30 files were changed by more than one of them, as the work grew. 3 runs of lines stand twice, all of them in the set-ups of tests.
- The privacy scan found nothing in what is pushed.

Not verified: none of it has been heard in the game. X47, X59 to X65 and M49 to M51 ask for it. No check can press a row in a real siege here: the tests run over a stand-in for the game's view, which is held to the game's type by name.

## What the field tests gained

- New: X59 to X65 for the siege, M49 for Enter on the two screens, M50 for the party's popup, M51 for a menu that turns into another. X47 asks for an engine of the player's own as well.
- None left the list: the owner did not play in between.

## What is left open

- The rest of the troop deployment mode. Its next step is the engines' places as an assault begins; before a formation is moved, Q113 to Q115 are asked.
