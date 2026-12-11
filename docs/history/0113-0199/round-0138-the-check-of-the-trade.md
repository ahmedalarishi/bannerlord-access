# Round 138: the check of the trade family's branch

Started and finished 2026-12-11. State: finished. The branch of round 137 is merged into `main`.

## The owner's notes

Given in the assistant's words, as always.

1. They played with the branch's build of round 137, and everything seemed fine.
2. They asked for the logs to be read for anything odd, and then for the merge.
3. They asked which steps are left, and which of them another agent could take.

## What the log showed

- The logs were copied aside before anything else. The newer one ran the branch's build, made from 550ea60: 676 lines, no warning, no error. The older one is the session that round 136 read. `tools/log-privacy.ps1` found nothing private in the newer one or in the sound library's own log. The sound output never opened: the session had no scene.
- The inventory from the map, with its discard pile: the three control rows; Left and Right on the Filter row and on the Equipment set row; both of one item moved to the pile one at a time, with moves back between, down to "you have 0"; the item then on the pile's side; Period on four of the player's items; Escape, with the game's question, which kept nothing.
- A town's market, six visits: the filters in the game's order and round again; all three equipment sets, battle, civilian and stealth; the character switch on the Equipping row; every kind of row from the Filter row to the last slot; H between the headings; Home to the screen's text; Period on seven of the merchant's items and on an equipped weapon; one item bought with Right and one sold with Left, each closed with the game's question about the carry limit, then "You paid 9." and "You received 8.". The gold that each opening line read changed by those two prices.
- The smithy once, left at its second row; the pause menu; the event log.
- Not in the log: U; Period on a trade good, so no trade rumors; a barter; the items under the Armors filter; after the last one of an item went, Left, Right and Space on its place.
- Every word the trade spoke stands in the code as it stood before the cut, and the cut did not change the stats reader.
- The spoken lines on these screens were also compared by their shape, with names and numbers taken out, with the two kept sessions that ran older builds there, acc7029 and cbb0e02. 18 shapes stand in both. The 8 that only the older sessions have come from moments this session did not have, such as loot, a quest, the tutorial and the stats of armor. Each of the 31 that only this session has comes from a key, a row, a kind of item or a dialog that those sessions did not reach, or from the inventory opened from the map.

## What does not fit, and what it is

- "Paused." after Space, beside a town, with the town's menu right after. The mod reads the time one tick after the key. That tick came 161 ms after the press, and the menu 28 ms after the reading; in round 136's session, at the same town, 303 and 39 ms. So the party had arrived within that tick, and the game's time mode read Stop. In older sessions, where the arrival came a few ticks later, the same key said "Time flowing." before the menu. The line is true when it is read, but it sounds as if the key had been refused.
- In the game's code, v1.5.7, the map runs no campaign tick while a menu is open. Which call sets the time mode to Stop on the way into a town was not found this round. The item went to the backlog.
- In the inventory from the map, the discard pile is spoken with the trade's words: a row on the pile reads "Hog, cost 50, stock 2", its heading "Discard: 1 goods", and Right on the player's own row, with none on the pile, says "They have none to sell.". Loot after a fight reads the same way, as an older log shows. The same words stood in the code before the cut, and no decision covers them. "1 goods" can come in a market too, under a filter with one kind of goods. The item went to the backlog.
- A bow's stats read "Requires. Bow: 50.": the game's tooltip has a line of its own that says "Requires", and the stats reader, which the round did not touch, reads the lines in order.
- "Inventory." and the hero's name in the middle of a list is Home, which goes to the screen's text above the first row; Down then enters the list. As built.
- The first Left on an item took 96.4 ms, where Left took 14.5 ms in round 130's session; the move back here took 9.5 ms. It was the session's first move of an item, and the mod's own part of it, the log and the speech, was under a millisecond.
- "Slow key press: Space on GauntletInventoryScreen" was the Trade row of the town's menu. The line names the screen that is on top once the key's work is done, so a key that opens a screen is named on the new one. The skill `field-report` says so now.

## What the watch list found

- No warning and no error. No log line on the game's thread over 1 ms; the slowest took 0.9 ms.
- Slow key presses: opening a trade 83.7 and 139.1 ms, and the smithy 739.5 ms, as in round 130's session with 100.1 and 744.2 ms. In the lists 8.9 to 57.0 ms, with the first move of an item above that.
- No sweep, no beacon, no way and no stuck popup: the session had no scene.

## What was decided, and why

- The merge, as the owner asked: `main` moved up to the branch without a merge commit, as in round 136. The log agreed with the owner's word, and nothing a player hears had changed.
- The branch was deleted on GitHub and here once `main` was pushed, after git showed that `main` holds every commit of it, as round 137's status had planned.
- What the check did not reach stays on the field tests. T8 and T9 keep only what the log does not show; T10 and X28 are new. To make room in the first part, S25 moved to the second: it needs a new story campaign, and its German twin X27 stands there already.
- The two old things went to the backlog and not into this round. They change what a player hears, so they are put to the owner with the next steps.

## What was done

- `main` was pushed with the 12 commits of round 137's branch and the 8 of this round, and the branch was deleted.
- The field tests: S25 in the second part; T8 and T9 cut to what is left; T10 and X28 new.
- The plan: step 8 has the trade merged, and the smithy and the board game are its last work.
- The backlog: "Paused." beside a town; the trade's words on the discard pile and on loot.
- The skill `field-report`: which screen a slow key press is named on.
- The status, written anew.

## How it was verified

All of it verified on the development machine.

- The repository's guards ran after each change of a document: 485 tests. One run failed, on a line of the skill that was 7 characters over the limit. The sentence was cut and the commit mended before the push.
- The trade's spoken words were counted in the code of `main` before the merge and of the branch: each the same. Git shows no change to the stats reader between the two.
- The shapes were compared by a script in the session's scratch folder, over the lines spoken while the inventory was open.
- For "Paused.", the game's code was read in v1.5.7: the map's state, the encounter manager, the player's encounter and the map screen, decompiled into the scratch folder. The menu mode stops the campaign tick; the player's encounter sets the time to Stop when it ends; the call that does it on arrival was not among them.
- Each of the round's commits built and passed by itself: 4410 tests each. The branch's 12 were checked so in round 137, and the fast-forward kept them as they were.
- The comparison of the commits found no run of lines written twice. Three files are changed by more than one commit, each time for another concern: the two field-test files by two each, and this record by two.
- The privacy scan found nothing open.

## Left open

- Which call of the game stops the time on the way into a town.
- The rest of the trade and a barter: T8, T9, T10 and X28. The trade rumors come through the seam of round 137, which has not run them in the game yet.

## What awaits the owner

1. The next steps, put to them with this round's answer: step 8 for the smithy and then for the board game; beside it, the translation's fifth family and the test of the manual's key reference, which other agents can build; the two old things of the log.
2. In a town's market: T8, T9 and T10. A barter, when one comes: X28.
3. As before: the battle's items, S26, S25, X26 and X27.

## The commits

`git log --grep="^Round 138:"` lists them, newest first: 8 in all, this record the last.
