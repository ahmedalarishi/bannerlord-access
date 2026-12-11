# Round 138: the check of the trade family's branch

Started 2026-12-11. State: in progress.

## The owner's notes

Given in the assistant's words, as always.

1. They played with the branch's build of round 137, and everything seemed fine.
2. They asked for the logs to be read for anything odd, and then for the merge.
3. They asked which steps are left, and which of them another agent could take.

## What the log showed

- The logs were copied aside before anything else. The newer one ran the branch's build, made from 550ea60: 676 lines, no warning, no error. The older one is the session that round 137 read. `tools/log-privacy.ps1` found nothing private in the newer one or in the sound library's own log. The sound output never opened: the session had no scene.
- The inventory from the map, with its discard pile: the three control rows; Left and Right on the Filter row and on the Equipment set row; both of one item moved to the pile one at a time, with moves back between, down to "you have 0"; the item then on the pile's side; Period on four of the player's items; Escape, with the game's question, which kept nothing.
- A town's market, six visits: the filters in the game's order and round again; all three equipment sets, battle, civilian and stealth; the character switch on the Equipping row; every kind of row from the Filter row to the last slot; H between the headings; Home to the screen's text; Period on seven of the merchant's items and on an equipped weapon; one item bought with Right and one sold with Left, each closed with the game's question about the carry limit, then "You paid 9." and "You received 8.". The gold that each opening line read changed by those two prices.
- The smithy once, left at its second row; the pause menu; the event log.
- Not in the log: U; Period on a trade good, so no trade rumors; a barter; the items under the Armors filter; after the last one of an item went, Left, Right and Space on its place.
- Every word the trade spoke stands in the code as it stood before the cut, and the cut did not change the stats reader. The spoken lines on these screens were also compared by their shape, with names and numbers taken out, with the two kept sessions that ran older builds there, acc7029 and cbb0e02. The 18 shapes they share with this session are alike. Each of the 31 that only this session has comes from a row, a key, a kind of item or a dialog those sessions did not reach.

## What does not fit, and what it is

- "Paused." after Space, beside a town, with the town's menu right after. The mod reads the time one tick after the key. That tick came 161 ms after the press, and the menu 28 ms after the reading; in round 136's session, at the same town, 303 and 39 ms. The party had arrived within that tick, and the game's time mode read Stop. In older sessions, where the arrival came a few ticks later, the same key said "Time flowing." before the menu. So the line is true when it is read, but it sounds as if the key had been refused.
- In the game's code, v1.5.7, the map runs no campaign tick while a menu is open. Which call sets the time mode to Stop on the way into a town was not found this round. The item goes to the backlog.
- In the inventory from the map, the discard pile is spoken with the trade's words: a row on the pile reads "Hog, cost 50, stock 2", its heading "Discard: 1 goods", and Right on the player's own row, with none on the pile, says "They have none to sell.". The same words stood in the code before the cut, and no decision covers them. "1 goods" can come in a market too, under a filter with one kind of goods. The item goes to the backlog.
- A bow's stats read "Requires. Bow: 50.": the game's tooltip has a line of its own that says "Requires", and the stats reader, which the round did not touch, reads the lines in order.
- "Inventory." and the hero's name in the middle of a list is Home, which goes to the screen's text above the first row; Down then enters the list. As built.
- The first Left on an item took 96.4 ms, where Left took 14.5 ms in round 130's session; the move back here took 9.5 ms. It was the session's first move of an item, and the mod's own part of it, the log and the speech, was under a millisecond.
- "Slow key press: Space on GauntletInventoryScreen" was the Trade row of the town's menu. The line names the screen that is on top once the key's work is done, so a key that opens a screen is named on the new one.

## What the watch list found

- No warning and no error. No log line on the game's thread over 1 ms; the slowest took 0.9 ms.
- Slow key presses: opening a trade 83.7 and 139.1 ms, and the smithy 739.5 ms, as in round 130's session with 100.1 and 744.2 ms. In the lists 8.9 to 57.0 ms, with the first move of an item above that.
- No sweep, no beacon, no way and no stuck popup: the session had no scene.

## Progress

- The record is opened. `main` moved up to the branch without a merge commit, as in round 136. The documents come next, then the three checks, the push, and the branch deleted.
