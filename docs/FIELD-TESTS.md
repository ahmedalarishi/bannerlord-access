# What awaits a test in the game

Everything here is built and passes the offline tests, but has not had its first check in the game. Nothing counts as verified by silence: an item leaves this list when the owner confirms it or a log shows it, and the round's record says so. What the manual describes and this list does not name has been confirmed in the game.

The list is ordered by where you are in the game, so that one sitting in one place clears what can be cleared there. It has five files: this one for the menus and the screens you reach from the map, `docs/FIELD-TESTS-MAP.md` for the map itself, `docs/FIELD-TESTS-SCENES.md` for the places you walk in, `docs/FIELD-TESTS-KINGDOM.md` for what needs a kingdom or a siege, and `docs/FIELD-TESTS-SPECIAL.md` for what needs something else first. Each item has a short name you can say, such as "S4". The number in brackets is the round that built it; its record under `docs/history` has the details.

## Sound files that await your ear

None at the moment. When there are some, they lie in `dist\sound-auditions\listen next`, with `questions.txt` beside them. That folder is in the working folder only, never in git.

## Anywhere, and at the main menu

- **A2.** On the options screen, on the Sound tab, set "Sound rendering" to the mod's own head model. Restart the game and press F11. Expect: "binaural with the mod's own head model". Log: a "Sound rendering:" line at startup names it. [111]
- **A3.** The hearing quiz again, with the tick or the knock chosen in its Sound row. Optional. [106]
- **A8.** At the main menu, open the hearing quiz with Ctrl plus Shift plus F11. Expect: the same keys close it. Shift plus F11 alone says nothing. [120]
- **A9.** On the options screen, on the Sound tab, the four rows from "Hostile in a sweep" to "Things in a sweep". Expect to hear each sound as you choose it. [121]
- **A17.** The keys that no log shows yet. Since round 146 each reads its name from the catalog, and each should do what it always did: the hearing quiz (A8); in a scene Slash and Shift plus Slash; in a fight the numpad; in a battle Ctrl plus O; the smithy; letters in the encyclopedia's search. The fight's letters, Backspace and the digits are in round 149's log. [146, 149]
- **A18.** The game's own options screen: E and Q, the game's keys for its tabs. Expect each new tab to be named, as on Tab, and Down to read that tab's first row. [147]
- **A19.** To tell me: while the mod's console is open, does anything of the game's own console still come up, or hold your keys? The rest of the console is confirmed, by your word and round 150's log. [149, 150]
- **A20.** A held arrow: Right held on a volume in the game's options runs on after half a second, and on letting go you hear where it came to. To tell me: is ten steps a second right. Held in a long list, in the console's list and on a stack of goods in a trade, it is in round 154's log. [149]
- **A21.** A text box, such as the console's. Type "add_gold". Home: "a", and End: "blank", at once. Shift plus Home: "add_gold unselected". Ctrl plus A: "add_gold selected". Then the same in a dialog for a name. Letters, "blank" and Shift's "selected" are in round 152's log, a word at Ctrl plus Left or Right in round 154's. [150, 151]
- **A23.** A text box, such as the console's: type a question mark and a backslash, then Backspace, and Left over them. Expect each sign by the mod's name again, by your word: "question mark", "backslash", at any level of punctuation of your screen reader. "Period", "bar", "underscore", "slash" and the brackets, typed and deleted, are in round 158's log. [152, 154]
- **A24.** A text with the game's coin beside an amount: the arena's practice, a bribe at a gate. Expect the amount, then "Denars". Where the game's sentence has the word after the coin, as in "You will pay 500 denars.", you hear it once. "Denars" after an amount in a talk and in an event's option is in round 154's log, and in a menu's option in round 156's. [152]
- **A25.** Space on a row that is a sentence and cannot be chosen, such as a talk's answer. Expect one stop before "disabled", as browsing says it: "That sounds like a great deal, disabled: You already possess this information". An answer that ends in a question mark is in round 158's log. [154]
- **A27.** On the Controls tab, Period on a row. On "Next target", under "In a scene", Enter, then F10. Expect "Next target: F10.". Then in a scene F10 chooses the next target, and the right bracket does nothing. The tab, its rows and H are in round 158's log, with Objectives moved to G and answering there on the map. [153]
- **A28.** On the Controls tab, a key that is taken. On "Next target", Enter, then M. Expect the question that names Turn to the path; Escape: "Cancelled.", and the row as it was. Then give it G: in a scene G then chooses the next target and drops nothing. The question that names Travel and the game's Drop Weapon, Enter to it, and both ways back to the default are confirmed. [153, 158]
- **A30.** Choose a key, close the game and start it again. Expect the key kept: on the Controls tab, and in the scene or on the map where it works. keys.txt lies beside settings.txt in the mod's folder. Log: "keys.txt:" names the keys that hold. [153]
- **A32.** On the Controls tab, under "Action, the game's keys", Period on a row, such as "Drop Weapon: G". Expect the game's explanation, then "The default is G." Then the campaign map's heading and its keys. The headings Action and Order Menu, with the game's names and keys, are in round 158's log. [156]
- **A33.** On "Drop Weapon", Enter, then V. Expect "Drop Weapon: V.". In a scene, V drops what you hold, and G does not. The game's own options, on their key binding tab, show V too. Log: "Key of the game's chosen on the Controls tab:". [156]
- **A34.** On "Drop Weapon", Enter, then E. Expect the question that names Kick; Enter: "Drop Weapon: E. Kick: G.". Then Enter and M. Expect the question that names Turn to the path and Path beacon; Escape: "Cancelled.", and the row as it was. Then Ctrl plus V: "cannot be chosen". [156]
- **A35.** On a row of the game's that you changed, Backspace. Expect its default back. Then move one again, and use "Put all keys back": the game's keys are back too, on this tab and in the game's own options. Close the game and start it again: a key of the game's that you moved stays moved. [156]
- **A36.** Open the game's own options, then Ctrl plus F11. If the mod's options open over them, Enter on a row of the game's. Expect "Close the game's own options first: their Done puts back every key they show." [156]
- **A37.** On the Controls tab, give the game's "Resume/Pause Time" another key. Then, in a wait that offers nothing to choose, such as a prisoner's, expect your key where it said "Space pauses or runs time.", and that key pauses. Put it back afterwards. [156]
- **A38.** On "Jump", under "Action, the game's keys", Enter, then Left Control alone. Expect "Left Control is held for the mod's keys with Ctrl in a scene, such as Ctrl plus O: Jump then acts with them, and Right Control leaves it alone." and Enter or Escape; Enter gives it. In a scene, Left Control with M jumps as the beacon switches, and Right Control with M does not jump. On "Kick", Left Shift alone: expect "Left Shift is Zoom's." first, then the same question for Shift; Escape. Left Alt alone on a row holds at once. Put Jump back with Backspace. Log: "set off by". [157]
- **A31.** With "Next destination" on F10, come to the campaign map. Expect its line to say "Next destination: F10." where it said "Brackets choose destinations". In a scene, a key of the scene's that you changed is named the same way in its hint. [153]
- **A39.** The mod's options, the Speech tab. Expect "Enemies in sight: on" and four rows below it, off, from "Lords and armies in sight" to "Other parties in sight"; Period explains each. With enemies switched off, nothing more is said of them on the map. [158]
- **A10.** To tell me: does the one line `shell:Personal\Mount and Blade II Bannerlord\BannerlordAccess\Logs`, typed after Windows plus R, open the log's folder. [126]

## The campaign map

Those items have a file of their own, `docs/FIELD-TESTS-MAP.md`.

## A town or village menu

- **T5.** On the settlement panel, Space on a lord's party. Expect its name and lines, then its first action, as in "Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7"; a greyed-out Talk to Party Leader says the game's reason. Leave the popup once by Slash and once by Escape. Log: each ends in "Portrait popup closed, open balance 0.", never in "Clearing a stuck portrait time lock". A militia's popup, Up through its lines, and leaving by its Close or by a person's Visit are in round 154's log. [118]
- **T8.** A trade: the Armors filter. Expect under it the helmets, capes and body armor, as the screen shows them. Left and Right on the Filter row, in the game's order, are in round 138's log. [130, 138]
- **T9.** A trade: hold Right on an item until its last one has gone, or Left on one of yours. Expect the row with each new number, then all that went since you pressed the key, and that once more as you let go: "Moved 12 Grain." With Shift held, the same. One press that takes the last one says "Moved one Grain." After it Left and Right do nothing there. [130, 138, 154, 155]
- **T10.** A trade, since round 137 moved Period's reading behind a seam: Period on a trade good, such as grain, once you have seen other markets; and U on an item of yours with the Equipment set row on civilian. Expect after the stats "Trade rumors:" and the game's lines, where it has any; and "Equipped" with the item's name, or that it "cannot go in the civilian set". [137, 138]

- **T11.** Recruiting, in a village: Space on a volunteer, then Space again. Expect the second press to say "Nothing focused" and to choose nobody; Down goes on to the next one. [147]
- **T12.** Recruiting: Space on a volunteer, then Down past the volunteers. Expect the heading "Chosen" with the same one under it. Space there: "Gave back one Imperial Recruit." Then A, the game's key for everybody: "5 volunteers chosen. Total Cost: 140." The button for everybody, the numbers below it and Escape with the game's question are in round 158's log. [147]
- **T14.** A trade: Space on a row with Ctrl held. Expect the whole stack, as in "Moved 20 Grain."; one and, with Shift, five are in round 158's log, from a town's stash. Space on a thing you wear: "U unequips it." Then A with a filter on: "All items taken. Filter: Mounts.", or both numbers where some are left, as in "12 items taken, 3 left." D with yours: "given". Escape puts everything back. [147, 149]
- **T16.** A menu's hint, heard as the menu comes up. Where bandits block your way: the encounter panel, and no word of Tab. Up past the first option and Home read the menu's text without its hint. The town's, "Slash opens the settlement panel. Tab chooses Leave.", is in round 154's log. [150]
- **T22.** From a town into its keep, or its backstreet. Expect behind the keep's text only the key that changed, "Tab chooses Back to town center." From the keep into the dungeon: no word of Tab. The way back to the town, "Tab chooses Leave." alone, is in round 162's log. [155]
- **T23.** A town's settlement panel, with Slash: Enter on a party of yours, such as the militia. Expect its popup, as with Space, and no event log. Left closes it. T there opens the log. Slash back to the menu, then Enter: the event log, as before. The encounter panel, where a party blocks your way: Enter on a row says "No action here.", and no event log. [158]
- **T25.** A town's settlement panel, with Slash, then Tab: the menu's way out is taken, and no word comes of the menu that goes. If you like: on the Controls tab, give the game's "Leave" another key. A menu's hint then names that one, such as "F10 chooses Leave." [158]
- **T17.** "Manage town" in a town of yours, or "Manage castle" in a castle. Expect "Manage", then one list from the shops down to Done, and H from part to part. A project and a daily default end with what they are for: "Siege Workshop, level 1, Builds and maintains siege engines for defense of the settlement." Period on a number reads its breakdown. Done, Enter or Escape close the screen, and the town's menu speaks again. Space on a number, "No action here.", is in round 154's log; a project's row with what it is for, and the menu again after the screen closed, in round 156's. [152, 154]
- **T18.** The town's projects: Space again on a project in the queue takes it out, and says its row without what it is for, such as "Barracks, level 0 (30%)". Ctrl plus Space or U makes it the active one, with "Completion:" and its days; at level 3 both say "Already at Max", and so does Space on its row in the queue. In the queue Left and Right move a project one place, and the cursor goes with it; Space there: "Walls removed from queue." Space into the queue is in round 154's log, and "Already at Max" in round 156's. [152, 154]
- **T19.** The town's reserve, with the game's line on a boost: "Reserve: 0. Boosting a project adds +50 construction and costs 500 denars / day." On "Add gold to the reserve" Shift plus Right steps a thousand, and Ctrl plus Left goes to nothing. Space pays it, and says the reserve and the construction now: "Reserve: 10000. Construction: 82." A hundred a step, Ctrl's all and the payment are in round 154's log; a castle's line and the answer after a payment in round 156's; the game's own "You paid 10000 Denars." with each payment in round 158's. [152, 154]
- **T20.** The town's governor: in the game's list, Period on a hero. Expect what they would do there as governor. The list staying open, the game's question after a choice, and "Canceled." on Escape are confirmed. [152, 154, 156]
- **T21.** A town's warehouse, "Enter the warehouse" on its menu: a row that is no trade good, such as a pair of shoes. Expect its name and the game's reason, "disabled: This item cannot be traded or discarded", without a count or a price. Space, Left and Right say the same, and nothing moves. [154, 155]

## In the smithy

- **W4.** Period on the Blade row, and on a weapon of the Smelt tab. Expect the blade's own numbers, and the weapon's, as the mouse would show them. Since round 139 both come through a seam that has not run in the game yet. [122, 139]

The smithy's other items need materials. They stand in `docs/FIELD-TESTS-SPECIAL.md`.

## Screens you reach from the map

- **P1.** Clan screen, Right on a family member. Expect a panel with Talk, Recall, Show on map, Change name, traits and skills. [90]
- **P3.** Clan screen, a party's panel: Space on a switch, such as "Allow raiding villages: on"; Left, Right and Space on the wage limit. [90]
- **P6.** Clan screen, Space on a family member who is not selected. Expect: the talk goes to that person. [88]
- **P10.** Party screen, Ctrl plus Period on a prisoner. Expect the troop's page, or a spoken reason why not. Log: an "Encyclopedia link" line names the cause when no page opens. [87]
- **P11.** A troop's encyclopedia page. Expect rows "Upgrades to" and "Upgrades from"; Enter opens them. [87]
- **P13.** An encyclopedia page's bookmark row; a list entry that reads ", bookmarked". [68]
- **P15.** Character sheet: spend a point, then press R. Expect: the point stays spent, as R is not the game's reset. [116]
- **P41.** Character sheet: Space on a skill that can take no focus, with no points left or at its most. Expect the skill and the game's reason: "Riding. You don't have enough points.", or "Riding. You cannot give anymore focus points to this skill." The same on the first row of its details, behind Right. [154, 155]
- **P42.** Character sheet, in a skill's details: Space on a perk that reads "locked", "active" or "not chosen". Expect its name and that word alone, "Warrior's Diet, not chosen.", where the whole row was read again before. The same on an attribute with no point to give: "Vigor: 4." [155]
- **P38.** The encyclopedia, opened on a person from another screen with Ctrl plus Period. Expect that person's page: "Encyclopedia, hero." and the name. A list says its own name, as in "Settlements". The pages inside it, without "Encyclopedia", are confirmed in round 150; "Encyclopedia, hero." with a name, as it came up over a scene another way, in round 154's log. [149, 150]
- **P33.** The inventory, I on the map: Space on a thing of yours. Expect "Moved one Grain to the discard pile." Leave with Escape, which puts everything back. The other way, "Moved one War Horse.", is in round 162's log. [147, 149]
- **P37.** Party screen: upgrade for more gold than you have, then Enter. Expect the game's reason, "Insufficient funds!" Escape drops it all. [147]
- **P43.** A town or castle of your own: "Manage garrison", and "Manage prisoners" in its dungeon. Expect "Party. Garrison of Poros." as the screen opens, then its first row, "Garrison of Poros, 511 of 695, 34 wounded: Imperial Archer, 40"; in the dungeon "Prisoners of Poros, 0 of 150, heading". Your own stay "Your troops". [158]
- **P44.** The party screen after a battle, and with P on the map. Expect "Party." and no name, then that side as the screen calls it: "Dismiss, prisoners, 12, 5 wounded: Looter, 12". With P, after Space on a troop of yours: "Dismiss, troops, 1: Imperial Archer, 1". A companion's party has its name: "Minarvina's Party, troops, 20 of 84". [158]
- **P49.** The party screen, P on the map, a companion's row. Expect Right "Talk, 1 of 1", Period "Talk", and U: the talk with them, then "Party." and its first row again. After Space on a troop, U first brings the game's question "Apply Changes?". On a captured lord Right says "Talk, 1 of 2", and U talks to the lord you stand on. [159]
- **P51.** The party screen, a troop with two paths, such as Imperial Recruit. Right: "Path 1 of 2" and the name. Down, Up, then U. Expect "This troop has 2 upgrade paths. Left and Right preview them, then U upgrades along the previewed path.", and nobody upgraded. After Right again two presses of U both go that way. [160]
- **P45.** The encyclopedia: each part begins with the page's own title. Expect on a person "Info: Culture: Empire", "Friends:" and "Enemies:", on a clan "Part of:" and "Wars:", on a village "Bound settlement: Poros". On the character sheet H stops at "Party Role", which was "Character". [158]
- **P18.** The appearance screen, V on the map: Space on Reset. Expect it to ask first, with Yes and No. [117]
- **P19.** The appearance screen, V on the map, the Hair category. Expect its color first, then the styles, and no "Flip Hair". [117]
- **P32.** The appearance screen, V on the map: E and Q, the game's keys for its categories. Expect the new category, said once, and Down to read it from its top. [147]
- **P39.** The appearance screen, V on the map: Space on a slider, such as Height. Expect "Left and Right change it." On the first row: "Left and Right switch the category." Space on Change Clothing: "Change Clothing, selected", and again without "selected". [149]
- **P28.** On the map, Escape, then Campaign Options. Right on a difficulty row: its new value, then "Difficulty Presets: Custom" where the rows no longer fit a preset. Space switches Auto Allocate Clan Member Perks. Period reads a row's description. Space on Reset Tutorial: the game's question, with Yes and No. Close and open again: the changes stay. [133]

## In a scene, at a board, on a horse, in a fight

Those items have a file of their own, `docs/FIELD-TESTS-SCENES.md`.

## What needs something special first

Those items have a file of their own, `docs/FIELD-TESTS-SPECIAL.md`: a new campaign, a fief or a workshop of your clan's, a tournament, a release, the materials for a smithy and the like. What needs a kingdom or a siege is in `docs/FIELD-TESTS-KINGDOM.md`. What every log is read for needs no test: it stands in `docs/LOG-WATCH.md`.
