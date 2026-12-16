# Round 146: the pace answers, and a plan for the keys

Started 2026-12-16. State: open.

## The owner's notes

Given in the assistant's words, as always. They came after the five sound files of round 145. No session in the game came with them, so there is no new log.

On the five sound files, by their numbers:

1. Way one is the one to keep, the pace that follows the distance. Still, one of its signs could go: perhaps that very pace.
2. Both paces play the people one after the other, and that is what is not wanted. What was proposed under file 1 is to be tried, and judged from there.
3. Yes. This is nearer to what was proposed, and may be exactly it.
4. Yes, all of it could be told.
5. Yes.

Two notes beside them:

- **1.** An input system. The mod's keys have become many. Later a key may have to move, or a key of the mod and a key of the game may have to change places. Some keys may have to be kept from the game for a while: a combat mode in which J, K, L and I do only the mod's work, and not the game's journal, clan and inventory. A keyboard that is not QWERTY should work too. Asked for: an outline in plan mode, clean and efficient, in the code's present style.
- **2.** The mod's options screen is to have tabs, and to be moved through as the game's options and the appearance screen are: with Tab, and with the first row that the mod made for such screens, where Left and Right change the page. The controls need those pages too.

## The owner's answers

To the questions before the plan, in the assistant's words:

- The pace: yes to one calm pace of two seconds for people who are no enemies, each by themselves. A test in the game decides whether it becomes one and a half seconds or one second.
- How far the round goes: the pace, tabs for the options, and the input system's first stage on a branch of its own.
- How a key is kept from the game: a critical reviewer was to weigh it against the code together with the assistant, and to come back with whatever is still to be asked.
- The fight mode: by itself and by a key. The key might be the one above Tab.
- Two people at one pace: first asked back whether the 40 millisecond rule does not cover it. After the answer, that the rule keeps two like sounds apart and moves no beat: both ways are to be heard, and the game gets "a little different each" for now.
- A row for the calm pace on the options screen: yes.

On the plan itself: agreed, and approved. Two things came with it.

- A question, whether the filter asks for every key and is hard on the game. It asks for none: it is asked only where the game already asks. Its cost is reasoned to be small and is not measured; its probe measures it before any key is taken.
- A word on the switch: Ctrl plus tilde, or a key near it, since the tilde alone is the game's. How the tilde itself works is looked into later, so that it can be made to speak.

## What the research found

### In the mod's own code

- Nine key tables under `src/BannerlordAccess/Input` read keys, and each names its keys in its code. Nothing gives a name to what a key does, and no binding is stored. Two files outside that folder read a key too: the smithy's patch and the order panel's reader.
- A key the game also reads acts in both. The mod keeps a key from the game in two places only: under its own options screen, which takes the whole keyboard and pauses the game, and in the smithy, where a patch answers the game's own method.
- 157 lines of the source hold a spoken text that names a key, in 42 files. That is a count by a pattern, quoted texts with a key's word in them, and no proof.
- The options screen is one list of 21 options under four sections: 15 under Sound, 4 under Scenes, 1 under Speech, 1 under Diagnostics.
- The game's own key binding tab is not read aloud: the mod says "Not narrated yet" there. So a blind player cannot move a key of the game on the game's own screen today.
- A screen's tabs have their machinery already: a descriptor names how a tab is turned and what is said after it, Tab and Shift plus Tab turn it from anywhere, and the appearance screen and the kingdom screen have a first row on which Left and Right turn it.

### In the game's code, v1.5.7

- **One reader.** Every key read of the game's managed code goes through its static input class, and that class asks one object, anew at every call. The object stands in a private field of the type `IInputManager`. The engine sets it once, at its start. The game itself puts an empty one in its place while its on-screen keyboard is up. A search of every library in the game's folder for the field's name found it in the input library alone.
- **Typed letters** do not come that way. The engine hands them to the focused text field as a list of characters of its own.
- **One layer has the keys in a frame**, the focused one. The contexts of all other layers answer "not pressed".
- **The panel keys in a scene** are read in one method, the tick of `MissionSingleplayerViewHandler`: banner, character, inventory, encyclopedia, kingdom, clan, quests, party and fleet. Nothing of the game's own switches that reading off. Whether a panel opens or the game answers "Can't access" is decided after the key was read.
- **A fight, by the game's own word.** A mission has a mode. The game sets it to Battle when a fight begins: in a battle, as an arena's practice round starts, in a town's fights, in a hideout, in a tournament's rounds. It puts the old mode back after a town's fight. In the modes Battle, Deployment, Duel and CutScene the game refuses the panels.
- **The game's bindings.** They are kept in categories, and saved in the file `BannerlordGameKeys.xml` in the game's own folder for configurations. A player can move game keys only. A game key has one keyboard key and no modifier, and it fires whatever modifier is held. A game key's key can be changed while the game runs, and marked for saving; an event follows the save.
- **The game's key binding tab** takes the first key that comes up. A clash inside one group swaps the two keys and says so. A clash across groups is only noted in a tooltip. Changes hold on Done and are taken back on Cancel.
- **Names.** The game's key codes have the values of a keyboard's positions, and to name a key the game asks its engine for the key's virtual code. So the game seems to bind by position and to name by the keyboard's layout.

### Not settled by reading

- Whether the engine follows the keyboard's layout when it reads and names a key. The managed code hands that to the engine. A run has to show it.
- In which order the engine calls the game's four steps of a frame.

## The review of how a key is kept from the game

A helper with a critical brief read the game's code and the mod's, and weighed eight ways. The assistant weighed them apart from it. Both came to the same one.

- **The way**: one filter in front of the object that the game asks for every key, with what the mod owns declared in the catalog of actions. Where moving a key is simpler, the key is moved.
- **Rejected**: patches on the engine's key methods or on the layers' input contexts, which reach no further and cost more; one patch for each case, which cannot serve a key the game reads in many places or a key a player has moved; changing the game's bindings for a while, which the game's options screen would save; a focused layer of the mod's own, which cannot hand on a part of the keys.
- **What the review added**: a press keeps one owner until the key is up, and a claim on a key lapses by itself when the part of the mod that acts on it stops. Without them a filter makes the two worst faults: half a key with the game, and a dead key.
- **Checked by the assistant in the game's code**: the cheer's view keeps an edge of its own on a held key; the static input class's start method resets more than the manager; the options screen marks the bindings for saving; the tilde's game key is read in five places; a clash on the key binding tab swaps and says so.
- **Not checked**: the review's reading that the order of a frame's steps is set beneath the managed code. The design does not rest on it: nothing may depend on that order.

## What was decided

- The plan, with its stages and what each asks: `docs/INPUT-SYSTEM.md`. The rulings: `docs/DECISIONS.md`, under "Keys".
- The facts about the game's keys that will last: `docs/KEYS.md`.
- This round builds three steps: the pace of pulses and the options' tabs on `main`, and the input system's first stage on a branch of its own, which the owner checks in the game before it is merged.

## Progress

Steps 1 and 2 are built and committed on `main`, and so is the first part of step 3, the gesture tests. The rest of step 3 goes on the branch `refactor/input-actions`.

### Step 1, the pace of pulses

Its commits:

- a7d7478: people who are no enemies pulse each by themselves, at a pace a little their own. The shared bar of round 145 is gone.
- 3ea0f1f: the row "Calm pace in pulses" on the options screen, with 1 second, 1.5 seconds and 2 seconds, starting at 2.
- 7132885: the log's line for the mode the game has a scene in, at a scene's start and at each change.
- 48e4850: the sound plan, the listening scene's page, the field tests and the rulings.

How it was checked:

- Each new rule was seen failing first.
- 60 breaks on purpose in a scratch clone, each caught: 45 for the pace, the row and the listening scenes, 15 for the mode's line and the start's line for the calm pace.
- The whole suite passed: 4925 tests.

### Step 2, tabs for the options screen

Its commits:

- 076ee4a: a screen can declare that its list begins with its tab row. After a turn the cursor stands on that row.
- 1e158ff: Space on a heading says "No action here." in every list. Until then a screen had to think of it by itself, and most had not.
- 3971f5c: the options screen has the tabs Sound, Scenes, Speech and Diagnostics, with headings inside Sound, and opens on the tab used last in the session. The manual came with it.
- 2fd93ba: the field tests are split by purpose. What every log is read for has a page of its own, `docs/LOG-WATCH.md`; the smithy's items that need materials stand in the second part. A test holds that a short name is one item's, after one name had been given twice.
- 3c91430: the test that failed once says what the sound device logged.
- fe0a622: the code map, the rulings and the translation's page.

How it was checked:

- Each new rule was seen failing first.
- 45 breaks on purpose in a scratch clone, each caught: 28 for the engine, the screen and the table of options, 17 for the headings, the short names and the sound test.
- The whole suite passed: 4953 tests.

### Step 3, its first part: the gesture tests

They were written on `main` before any key table changes, so that the branch can show that no key moved: they have to pass there as they are.

- e320509: the tests make every key table in one place. That place alone changes when the tables read their keys through something else.
- 8d19863: every key the mod can read is pressed at every key table, alone, with Shift, with Ctrl and with both, left and right, and what each press does is held to a list. So is the order in which a table looks at its keys. No key did anything that its table does not say.
- 56c7ab1: a fault found by those tests, and mended. The tilt of the view is said once more when a held Up or Down comes up. With Ctrl down by then it was not said, and the next tap of the arrow said its tilt twice.
- 4ccf85d: two runs of lines that stood twice in the sweeps stand once.

How it was checked:

- The mend was seen failing first. The sweeps describe what is there, so they were green at once but for a few spoken words.
- 48 breaks on purpose in a scratch clone, over all nine tables, each caught.
- The whole suite passed: 4984 tests.

### What stands open from steps 1 and 2

- The listening file was sent to the owner: E20 in the field tests. Its answer decides whether a person's own pace stays.
- Chosen while building, and to be said to the owner at the round's end: the pace row's label, and its choices from short to long, so that Right means more; what Space says on the tab row; that the screen's opening words name H only on a tab that has headings.
- Added while building: at the start the log says which calm pace the file asks for, when it is not the mod's own.
- A test of the sound device failed once, in the check before step 1's push, and passed when it ran again. Two causes were ruled out by measuring. The cause is not known, and the backlog keeps it.
- No deploy and no check start yet. They come at the round's end, with the build that holds all three steps.
