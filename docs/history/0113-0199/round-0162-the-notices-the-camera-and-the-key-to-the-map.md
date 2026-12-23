# Round 162: the notices, the camera and the key to the map

Started 2026-12-23. State: open. The notes and the findings are written down, and nothing is built: the owner says when it goes on.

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

## What the log and the code show

The log is of the build from 10dea56f, which holds all of round 161. It has no warning, no error and nothing private. What the game does is read from its code, v1.5.7.

### Notes 1, 2, 4, 9 and 10

The log agrees with each. One thing was checked besides: a hideout three days away was read with "part of your quest", though quests are said only within view. That is right. The game shows a hideout's pictures at any distance, as long as the hideout is found.

### Note 3.1, the trait

- Six such notices were opened. Each time the sheet began at its top and said its whole hint. The traits are its last rows, up to 35 of 35.
- The notice is always about the player's own character, and the sheet opens on them. The heading Traits is there even when no trait is left.
- No screen of the mod can be told yet to open at a heading. To build: the notice's kind names the heading, and the screen opens there.

### Note 5, the new owner

- Seven such notices were opened. Between 0.7 and 1 second after each, the mod said the ground and its way from the party, such as "No open ground, northwest, about 5 days away." It never named the place.
- The game turns the camera to the middle of the place. The mod counts to its gate. Of the 493 settlements in the game's file 120 have a gate of their own: 2.5 map units from the middle in the median, 5.9 at most. For a slow party that is "about 2 hours away", and Period said just that of the castle under the camera.
- At a village, gate and middle are one point. There Period still said "Sagora, northwest, less than an hour away." The camera stood on it, and the direction was what was left of its flight. The sentence knows "here" only for the party.
- The brackets' choice stays where it was. After such a notice M and G mean the place that was chosen before, if there was one, and Ctrl plus Period has no page.
- So the owner's impression is right, and the camera is not at fault. The mod does not name the place, and its words sound as if the camera had missed it.

### Note 6, the ground under the camera

- The mod waits 0.35 seconds after the camera has come to rest, by its own choice, in `src/BannerlordAccess/Services/CameraPan.cs`. The game's pan has no run-out: the camera stands in the very frame in which the key comes up. So the whole wait is the mod's.
- While the key is held, nothing is said.
- A fault sleeps there: rest is measured per frame and not per second. At the closest view, above about 164 frames a second, a slow pan counts as rest. A shorter wait would wake it, so both are changed together.

### Note 7, the support

- It was carried out both times, for 50 influence each.
- The game did answer, at the top of the screen, for about three seconds and with a sound: "Your relation is increased by 3 to 100 with Leonipardes."
- The mod gave that line to the screen reader. 9 milliseconds later, and 3 the second time, it read the button's row again, and that cut the line off. The game's event log does not keep lines of this kind, so there was nowhere to look it up.
- The cause is general. Sixteen of the mod's screens read the row again after a press, over whatever is being said. Only a row that is marked for it waits for the game's answer, and this one has no mark.
- The log of round 158 has it too: 13 times "You paid 10000 Denars." was cut off by the row of a town's reserve. In the new log "Decision: Decide on Marshals." went the same way, 35 milliseconds after it began, at the press that proposed it.
- To build: old speech stops at the press. Where the game says something during the press, the row waits behind it. That holds on every screen, and no row needs a mark.

### Note 7.1, Enter

On the kingdom screen and the clan screen Enter is the game's Done: it closes, as Escape does, and does nothing else. Over one of their popups Enter is the popup's own. On the character sheet Enter commits the points. So on the first two Enter could press the row, as Space does, and nothing would be lost.

### Note 8, the key to the map

- The turn was used twice in a town, with the right words for G, Space and the arrows. Both times the menu was then left with the game's own Tab. The way back with the key is not in the log.
- The game reads M neither on the map nor in a scene. The beacon has Ctrl plus M in a scene only, and the turn would have it in a menu only. The two never meet, so both could have it.
- An action without any default key is not possible yet: its row on the Controls tab comes from its defaults. That is a small addition.
- Two more reasons for the change. Steam has Shift plus Tab for its overlay. And where Shift comes a moment after Tab, the press is the game's own Tab, which leaves the menu.

## What else was found

- With one notice the list opens with a bare "1." It will say "1 notice."
- G at the gate says "Already there.", and a blink later the town's menu opens. The words sound like a refusal. They will say that the party goes in.
- The notice that a member of the clan was captured is down in the mod's table as one that opens something. The game's click marks the place and turns the camera to it. This was found by reading; no such notice was in the log.
- The list of notices was opened once while the game wrote a save. The keyboard went back as it should.
- The slowest keys: 171 milliseconds for a page by Ctrl plus Period, 140 for Space on the saved games, 126 for Space from the keep to the town's center. In an inventory of 1340 rows a step took about 20, and 54 at most. Loading a campaign, 1361, was the game's own.
- The closing count says that Tab was kept from the game four times, and the log shows two such presses. It does no harm, and why is left open.
- No sound output was opened, since no scene was visited. Q75 waits for another log.

## What is asked before the building

In one dialog, once the owner says that it goes on:

1. The ground under the camera. The proposal: said in the moment the key comes up, and while it is held again whenever the ground changes or a place comes under the camera.
2. After a notice on a place. The proposal: the place's own row, as the brackets say it, and the brackets' choice put on it. M, G, Period and Ctrl plus Period then mean that place.
3. Enter on the kingdom screen and the clan screen. The proposal: it presses the row, as Space does, and Escape closes.
4. The beacon. The proposal: it keeps Ctrl plus M in a scene, since the two never meet. The owner's first word was: no key.
5. Shift plus Tab in a menu, once Ctrl plus M has the turn. The proposal: it goes back to the game, for which it is Tab and leaves the menu.

## What the field tests gained

- By the owner's word, and the log agrees: a place's kingdom and a village's product (M21), a party's row (M22), a place's details (M23) and its page (M24), an enemy in sight on the open map (M25), the list of notices (M30), the turn to the map in a town (M34).
- By the log alone, these leave the list: M15, no open ground and what Period adds; M29, the count of the notices after a load, twice; X49, the lists of clans and fiefs. The list of armies, which was the rest of X49, stands in X18.
- By the log alone, parts of these: M20, M21, M28, M30, M31, M43, P33, T22, T24, X50 and X52. Each item now names what is still unheard.
- What was not used stays as it was.

## Progress

- Done: the log was read and held against the notes and the field tests, and each cause was read in the mod's code or in the game's.
- Nothing of the mod was changed. No build was made or deployed, and the game was not started. Its folder holds the build from 10dea56f.
- Next, on the owner's word: the five questions, then the building, tests first.
