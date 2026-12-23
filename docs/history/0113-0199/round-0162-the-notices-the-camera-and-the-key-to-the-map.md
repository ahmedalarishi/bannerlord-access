# Round 162: the notices, the camera and the key to the map

Started 2026-12-23, finished 2026-12-23. State: finished.

## The owner's notes

1. The brackets name a place's kingdom: works.
2. They name what a village produces: works.
3. The list of notices behind Slash: works.
   - 3.1. A notice on a trait of the hero opens the character sheet at its top. Wish: it starts at the heading Traits.
4. Period tells more of the place in focus, and Ctrl plus Period opens its page: both work.
5. A notice on a place that is theirs now moves the camera there. Nothing says where the camera went, and it does not seem to stand on the place itself.
6. With W, A, S and D the ground is said a moment after the press, which feels slow. Wish: at once.
7. Support for another clan of the realm, paid with influence: nothing was heard but the button. Did the screen show anything?
   - 7.1. Space pressed that button. Enter closed the screen in place of pressing it.
8. Shift plus Tab turns to the map in a settlement: works. Wish: Ctrl plus M in its place, as the default. The path beacon has that key now; it stays in the settings, for the time being without a key.
9. A party's details in the brackets: work.
10. An enemy who comes into sight is said: works.

At the end: look through the log for oddities, hold it against the field tests, write down the notes and what was found, and build nothing until they say so.

After a second, short session they said so. A party's details work, and the building starts. While it ran: independent work may go to as many as five helpers.

## What the logs and the code show

Two sessions of the build from 10dea56f, which holds all of round 161. Neither log has a warning, an error or anything private. What the game does is read from its code, v1.5.7.

### Notes 1, 2, 4, 9 and 10

The logs agree with each. One thing was checked besides: a hideout three days away was read with "part of your quest", though quests are said only within view. That is right. The game shows a hideout's pictures at any distance, as long as the hideout is found.

### Note 3.1, the trait

- Six such notices were opened. Each time the sheet began at its top and said its whole hint. The traits are its last rows, up to 35 of 35.
- The notice is always about the player's own character, and the sheet opens on them. The heading Traits is there even when no trait is left.

### Note 5, the new owner

- Seven such notices were opened. Between 0.7 and 1 second after each, the mod said the ground and its way from the party, such as "No open ground, northwest, about 5 days away." It never named the place.
- The game turns the camera to the middle of the place. The mod counts to its gate. Of the 493 settlements in the game's file 120 have a gate of their own: 2.5 map units from the middle in the median, 5.9 at most. For a slow party that is "about 2 hours away", and Period said just that of the castle under the camera.
- The brackets' choice stayed where it was. After such a notice M and G meant the place that was chosen before, if there was one, and Ctrl plus Period had no page.
- So the owner's impression was right, and the camera was not at fault. The mod did not name the place, and its words sounded as if the camera had missed it.

### Note 6, the ground under the camera

- The mod waited 0.35 seconds after the camera had come to rest, by its own choice. The game's pan has no run-out: the camera stands in the very frame in which the key comes up. So the whole wait was the mod's.
- A fault slept there: rest was measured per frame and not per second. At the closest view, above about 164 frames a second, a slow pan counted as rest.

### Note 7, the support

- It was carried out both times, for 50 influence each.
- The game did answer, at the top of the screen, for about three seconds and with a sound: "Your relation is increased by 3 to 100 with Leonipardes."
- The mod gave that line to the screen reader. 9 milliseconds later, and 3 the second time, it read the button's row again, and that cut the line off. The game's event log does not keep lines of this kind, so there was nowhere to look it up.
- The cause was general. Sixteen of the mod's screens read the row again after a press, over whatever was being said. Only a row that was marked for it waited for the game's answer, and this one had no mark.
- The log of round 158 has it too: 13 times "You paid 10000 Denars." was cut off by the row of a town's reserve.

### Note 7.1, Enter

On the kingdom screen and the clan screen Enter is the game's Done: it closes, as Escape does, and does nothing else. Over one of their popups Enter is the popup's own.

### Note 8, the key to the map

- The turn was used twice in a town, with the right words for G, Space and the arrows. Both times the menu was then left with the game's own Tab.
- The game reads M neither on the map nor in a scene. The beacon has Ctrl plus M in a scene only, and the turn has it in a menu only. The two never meet.
- Two more reasons for the change. Steam has Shift plus Tab for its overlay. And where Shift came a moment after Tab, the press was the game's own Tab, which leaves the menu.

### What else was found

- With one notice the list opened with a bare "1."
- G at the gate said "Already there.", and a blink later the town's menu opened. The words sounded like a refusal.
- On the kingdom screen the category row, where the cursor begins, and the leader's row had no answer to Space. They read themselves again, as if they had been pressed. With Enter pressing rows there, it would have been met more often.
- The slowest keys: 232 and 171 milliseconds for a page by Ctrl plus Period, 142 for Space on the saved games. In an inventory of 1340 rows a step took about 20.
- No sound output was opened, since no scene was visited. Q75 waits for another log.

## What was decided

The owner's answers, asked in one dialog before the building. They stand in `docs/DECISIONS.md` and `docs/DECISIONS-KEYS.md` with [162].

1. The ground under the camera: at once, on letting go, and nothing while the key is held.
2. After a notice on a place: its name with the ground there, and the place is what the brackets have chosen.
3. Enter on the two screens presses the row, as Space does.
4. The beacon keeps Ctrl plus M in a scene.
5. Shift plus Tab in a menu goes back to the game.

The assistant's choices within them, all easy to undo:

- Every notice whose click turns the camera to a place names and chooses it: also a siege, a rebellion, an attack on an alley and the capture of one of the clan. It is said at the click, and not at the end of the camera's way. A new army is no place, so there the ground comes alone, and so it does after "Show on map".
- What moves the camera without the pan's keys, as a zoom does, is read once the camera has stood still for 0.35 seconds, as before.
- F1 or another key pressed less than a quarter second before the camera's key comes up is heard first, and the ground follows. After Period, Home, M, G or a bracket the ground is left out, as before.
- What the game says of a press is heard first on every screen, and no row needs a mark for it. Its notices on the map count as its words. A key that presses nothing cuts nothing off.
- Where no key can be kept from the game, Enter stays the game's on the two screens: one press would press the row and close the screen as well.
- "1 notice." in place of "1.", and "Arriving." in place of "Already there."
- On the kingdom screen's category row Enter and Space say "Left and Right change it.", as on every selector, and on the leader's row "No action here."
- Nine kinds of rows on other screens were silent at Space in the same way; the backlog had them since round 147. A row with nothing to press now says "No action here." by itself. As a clan is chosen for a fief, Space says "selected", since browsing has chosen it.
- That rule did not reach five lists that are built by hand: a quest's log, the saved games, the encyclopedia's pages, the game's options and the campaign start. They answer now as well. A slider and a selector say "Left and Right change it.", and a campaign of the saved games says "Right opens its saves."
- The turn to the map is offered wherever its key would act for the mod alone. The game reads M nowhere in a menu, so Ctrl plus M works even where no key can be kept from the game. A key that the player chose and the game reads too, as F5, turns only where it can be kept from it. On the open map Ctrl plus M does nothing.
- Shift plus Tab cannot be chosen for the turn on the Controls tab: it is the fixed key of the tab before. A way back needs the owner's word.

## What was done

- What the game says of a press comes before the mod's words: 7569c0cb.
- The ground is said as the camera's key comes up: c98aa2a2.
- A notice that turns the camera to a place names it and chooses it: 202c76c4.
- The notice of a trait opens the sheet at its traits: 46db03d8.
- Enter presses the row on the kingdom screen and the clan screen: 0e994454.
- The two small words: 182eeefb.
- The kingdom screen's first two rows answer Enter and Space: ab20653f. Then the rule for every screen, that a row with nothing to press says so: 3a7f4825, and for the five lists built by hand: 842ec7e9.
- Ctrl plus M turns between the menu and the map: e4373f37.
- After the fresh review: its tests, c5d78b8e; a key that presses nothing cuts nothing off, 5ce2f448; a notice of the map is heard before the mod's answer too, e70194e0; the ground goes by the pan's keys, and a place is said at the click, 77ee91d3; the manual says where Enter still closes the two screens, 6e823000.
- After its second reading: a point that the camera is sent to again is said again, aa5fb3fa; the ground waits for another key's answer that has just begun, dc5eaeb1.
- The documents: d2c831e6.
- Beside the round, a helper read what the game has for the troop deployment mode. `docs/DEPLOYMENT.md` is new, and `docs/SIEGE-ENGINES.md` was held against the code once more: 0c358315. Nothing of it is built.
- That reading found the manual wrong. It said that no deployment screen comes in a battle that someone else leads; in an army it comes. It did not say where the order "Move to Position" sends the troops, nor that an assault which the player leads has no siege engines, since the mod has no way yet to choose them. All three are put right: 249d4831.

## What the fresh review found

A helper that had not seen the work read the first five commits, held them against the game's code and both logs, and broke their rules on purpose. All of it was held against the code again before it was mended.

- **The ground at the map's edge.** The camera trembles there while the key is held, and the mod went by the camera. "Off the map." could come over and over with the key down, and as it came up only by chance. Both were against the owner's word. The mod goes by the game's own keys for the pan now, on whatever key they are.
- **The wrong name.** After a notice on a place, the next way of the camera was said with that place's name: a new army's notice, or "Show on map". Gone.
- **The place came late.** It was said at the end of the camera's way, for a far place 1.4 seconds after the click and longer on a slow computer, and cut off what was being said by then. It is said at the click now.
- **A key that pressed nothing silenced the reader.** Space with nothing in focus cut off a screen that had just begun to read itself, a fault that round 89 had mended once. U did so on every row without a second action.
- **A notice was cut off by the mod's answer.** The second log has it: "Decision: ..." was cut off after 35 milliseconds. A notice had its own way to the screen reader, past the new rule. So had the word of a popup that closes, and the answer to a move of many.
- **A line that was due came late.** It came as a menu or a list over the map closed, or in the middle of a pan while the game saved.
- **A false reason.** The commit on the pan says that the game moves the camera in a call of its own. It moves it in the same frame, before the mod looks. The comment is gone; the commit's message stays as it is.
- **The manual** said that the ground is read after Q and E too, and did not say where Enter still closes the two screens.

Of its 96 breaks 72 were caught by a test. 17 of the others have a test now. Of the seven that are left four sit in the reads of the game, which no test here can run, two changed nothing that could be heard, and one broke nothing.

The same helper then read the mends. Each of them holds, the pan at the map's edge also in 57,600 pans that it reckoned with the game's own arithmetic. Three small faults were left, and are mended:

- "Show on map" for somebody in the town that the last one was in, or for an army that had not moved, closed the screen without a word.
- Space a second time on a new army's notice left out the ground.
- The ground, said as the camera's key came up, cut off what F1 to F4, a key of the time or the zoom had begun to say a moment before.

## What was verified, and how

Verified on the development machine:

- The whole suite, 7736 tests, none failed. The round began with 7587. Each of the round's commits was built and tested by itself, and passed.
- Each change was seen failing first. Then the new rules were broken on purpose: 17 times on the words, the silent rows and the lists built by hand, 25 on the turn to the map, 96 in the fresh review, 42 on what was mended after it, and 16 on what its second reading found. A test catches each of them now, but for the seven named above.
- The three check starts of the build from dc5eaeb1 passed: the main menu, no warning, and the game closed by itself each time.
- The commits compared with each other: 43 files were changed by more than one of them, as the work grew. 9 runs of lines stand twice, all of them in the set-ups of tests.
- The privacy scan found nothing in what is pushed.

Not verified: none of it has been heard in the game. M33 to M35, M44 to M48, X53, X57, X58 and B11 ask for it.

## What the field tests gained

- New: M44 to M48, X57, X58 and B11, for the changes of this round. Ctrl plus M is asked in the items that asked for Shift plus Tab.
- By the owner's word, and the logs agree: a place's kingdom and a village's product (M21), a party's row (M22), a place's and a party's details (M23), their pages (M24), an enemy in sight on the open map (M25), the list of notices (M30), the turn to the map in a town (M34).
- By the first log alone, these left the list: M15, no open ground and what Period adds; M29, the count of the notices after a load, twice; X49, the lists of clans and fiefs. The list of armies, which was the rest of X49, stands in X18.
- By the first log alone, parts of these: M20, M21, M28, M30, M31, M43, P33, T22, T24, X50 and X52. Each item names what is still unheard.
- What was not used stays as it was.

## What is left open

- The owner plays, and their notes open round 163.
- What rounds 158 to 161 brought is still mostly unheard; the status names it.
- The troop deployment mode and the siege engines wait for the owner's word: Q109 to Q115.
- Enter on the quests screen and on the town's management screen only closes them, as it did on the two screens of this round: Q108.
- One small gap is known. Where a player gave a key of the pan to the mod while no key can be kept from the game, the ground is read as the camera rests.
