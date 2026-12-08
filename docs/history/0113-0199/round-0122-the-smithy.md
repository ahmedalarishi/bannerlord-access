# Round 122: the verdict on the sounds for people, and the smithy

Started and finished 2026-12-08. State: finished.

The owner listened to the five sound files of round 121 and answered each question. One new wish came with the answers: the smithy.

## The owner's notes

Given in the assistant's words, as always, under the owner's own numbers.

On the sound files:

1. Three sounds for people: easy to tell apart.
2. People ahead and behind: told apart. In the game the angle will make it easier.
3. Three sweeps of a town square: yes, an enemy and its place were heard before the voice counted.
4. The neutral sound: way two. Neutral people do not need so prominent a sound.
5. A sweep while the path beacon goes on: the owner would play with it on. It may help in a battle, when a sweep is needed while something else is the target.

The new sounds are a good start and not final. They are looked at again later.

Further notes:

1. Smithing is to become accessible. A few helpers look into it first, with the project's principles and documents. Design choices come to the owner as questions.

## The owner's answers on the design

Given in the question dialog, after the research and before the building:

- Enter does what Space does, on the focused row only. In the window with the finished weapon it stays Done. Shift plus Enter forges at once from any row: the owner's own addition.
- With it came a word on the rule of Q56: the mod is stable enough now to take over one of the game's own keys more freely, where that fits. Q56 itself, Enter on the two panels, stays as it is for now.
- A piece is changed with Left and Right on its row, and each press puts the next one on at once.
- After a change, each number is said with its difference.
- On the Smelt tab, Space only chooses a weapon. A Smelt row smelts it.
- The weapon's numbers come in one line on F1, and they are rows of the list as well.
- The smelting list says the quality word, as in "Rusty Falchion".
- The option that lets the path beacon go on during a sweep starts switched on.

## How the work went

1. The game's two logs held only check starts, so there was no session to read.
2. The sounds: the plainer neutral sound is in (0224ef0), the answers are in the documents (d395d5b), and the beacon goes on during a sweep from the start (c00bff4).
3. Three helpers read the game's code, each a part: the screen with its smith and orders; the weapon design; smelting, refining and the rules behind them. Then came the questions, then the building, tests first.
4. A fourth helper, who had built none of it, reviewed the finished smithy. What it found was mended in this round.

## The smithy, as it was built

How it is played is in the manual, under "The smithy". Where its code lies is in `docs/CODE-MAP.md`.

- Three tabs: Smelt, Forge, Refine. On each, its own rows, the smith, the nine materials, and the big button as the last row (24702eb, b1d343f).
- Four windows in which something is chosen: the smith, an order, the weapon type, an earlier design (f41a1e9). And the window with the finished weapon (323ecd4).
- Forging, smelting and refining cannot be taken back, and the game asks only before it smelts a locked weapon. So everything turns on the big button. Only its own row and Shift plus Enter press it.
- The game's own Enter pressed that button from anywhere. A patch on the smithy's confirm method now answers "nothing confirmed" when the keyboard's Enter came up. A controller's button stays the game's (3dffaf4).

## What the engine learned

Each piece is general, with tests of its own, and can serve other screens.

1. The cursor can follow its row and not its place (f0c0b15). The last copy of a weapon goes, another one takes its place, and a press must not destroy that one.
2. Shift plus Enter presses a screen's main row (0af3609). What the game says about such a press is heard before its outcome.
3. F1 reads a screen's numbers in one line (4812b6d).
4. A tab is said once, whichever key turned it, when the game is done switching (6a5ff97).
5. A popup can open with its content and not with its flag, say what its close left (de76637), and have a list built with the screen under it (0c118ff).
6. What came of a question of the game's is told after it (38d3b86).

## Two old faults, found and mended on the way

- Left and Right did nothing in any popup that is part of a screen. The election's strength of support could not be changed with them. Every kind of screen now gets its list the same way (c756852).
- A tooltip label that brings its own colon was read with two, as in "Difficulty:: 50", and a list in a tooltip with its dashes (cefeba1).

## The review

The reviewer drove the finished smithy with the real narration engine and the stand-ins of the tests. Ten faults came out of it. All ten are mended, each with a test. Where one lay in the engine, the repair holds on every screen.

- From the window with the finished weapon, Tab and Slash reached the smithy underneath, where the next Shift plus Enter forged a second weapon unheard. The two keys now move between a menu and its side panel and nowhere else (9c14122).
- Enter acted on the row the cursor was on when the key came up. It acts on the row it went down on (f84cc62).
- A tab turned with Q or E under a window was said over that window, or lost. It is said once the window is closed (ac6c234).
- Back from a dialog over it, a popup read its whole introduction again. It says its name (3d72686).
- With two qualities of one weapon in the bag, the game itself chose the other one when the Smelt tab came up again. Nothing is chosen then, and the outcome of a smelt names the weapon (0bd427e).
- The wrong use of a weapon was named, "not met" was said where a client wants nothing, and the history began with the oldest design (4c00196).
- A text dialog opened with Space began with a space, which the game refuses in a name, and the game's reason came one letter late (2733f11). The dialog for a weapon's name now begins empty, as the game's own do (93aac4f).

The smaller points, mended as well:

- After Done the cursor stood on Forge again, so one Enter too many forged once more. It goes to the row with the work (10a354a).
- A big button that is off is said with the tab, with a whole design and on F1, and right behind the piece that did it (663e34d). An empty place says no size (92de352).
- Chinese and Japanese labels have a wide colon of their own. Every screen put a second one behind it (ce4f975).
- H and F1 work in the finished weapon's window, and F1 says the materials (0f18b28). The hint at the opening has 29 words, not 49 (ef9cd59).
- H on a long Smelt list: 150.4 ms with 300 weapons, now 4.7; with 50, 6.6 and now 0.7. Measured in the tests, on the development machine (8939062).

One thing is left for later and stands in the backlog: a game menu that loads while a dialog is up.

## Chosen while building

All of it can be undone. The owner hears of it in the round's reply.

- A piece's size is said in percent, 90 to 110: the screen's slider has no number. Shift goes to its end.
- The mod's short words where the screen has a picture, a color or a frame: "tier 1", "locked", "new", "new pieces", "gone", "met", "not met", "hard for this smith". Two pieces of one name and tier also say their length.
- Refining works like smelting: choose, then the last row. After the last copy of a weapon nothing is chosen, where the game would choose another one by itself.
- A design from the history is taken with one press, where the screen wants a click and then Done.
- A press on what is chosen already says so and changes nothing. For the order in hand the game would put the pieces back to where the order began.
- The finished weapon's window opens with what its quality changed; with an order, with the verdict, the remark and the price. After it comes "Now:" with the work and the stamina.
- A new name is typed in the game's usual text dialog. The window's own field would hear the mod's keys as letters.
- No price and no stamina cost in smelting, since the screen shows neither. No rows for the two buttons that only turn the picture of the weapon.
- In a conversation over a settlement's menu, Slash no longer reaches the panel of that menu. The manual never promised it.

## What was read from the game's code, v1.5.7

The findings that will be needed again:

- The smithy opens on Forge, Free Build, One Handed Sword, every time. "Orders" takes the first order the smith can do, and "Free Build" lands on Dagger.
- After a delivery the game takes the next order by itself. A failed order pays half at the most, and it is gone either way.
- The flags of the three tabs change one by one. `MainActionText` is the last thing a switch changes.
- The finished weapon's flag goes up before its window has content; the second time it still holds the weapon before.
- A press of Done on an earlier design leaves the last piece's size out of the numbers until the next change. The mod asks the game to work them out once more.
- A piece that is put on starts at its normal size.
- A keyboard's Enter counts for the game when it comes up, and only if it went down on the same layer.
- A text dialog has its text before it has the keyboard. So what stands in it at first is the game's own, and what comes next may be the letter of the key that opened it.

## What was verified, and how

- Each rule of the round was broken on purpose in a scratch clone: 115 rules. Two of them were not caught at first. Each got a better test: an old reason on a big button that is on, and the size of an empty place. At the round's end every one is caught.
- The whole suite of 3345 tests passes. Each commit was built and tested by itself.
- The build was deployed, and its check start reached the main menu with no warning.
- None of it has been played yet: W1 to W10 await the owner. W10 also answers a question that no test can: whether the letter of the key that opened a text dialog always arrives within one frame.
