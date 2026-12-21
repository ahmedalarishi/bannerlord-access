# What awaits a test in the game

Everything here is built and passes the offline tests, but has not had its first check in the game. Nothing counts as verified by silence: an item leaves this list when the owner confirms it or a log shows it, and the round's record says so. What the manual describes and this list does not name has been confirmed in the game.

The list is ordered by where you are in the game, so that one sitting in one place clears what can be cleared there. It has three files: this one for the menus, the map and the screens you reach from them, `docs/FIELD-TESTS-SCENES.md` for the places you walk in, and `docs/FIELD-TESTS-SPECIAL.md` for what needs something special first. Each item has a short name you can say, such as "S4". The number in brackets is the round that built it; its record under `docs/history` has the details.

## Sound files that await your ear

None at the moment. When there are some, they lie in `dist\sound-auditions\listen next`, with `questions.txt` beside them. That folder is in the working folder only, never in git.

## Anywhere, and at the main menu

- **A2.** On the options screen, on the Sound tab, set "Sound rendering" to the mod's own head model. Restart the game and press F11. Expect: "binaural with the mod's own head model". Log: a "Sound rendering:" line at startup names it. [111]
- **A3.** The hearing quiz again, with the tick or the knock chosen in its Sound row. Optional. [106]
- **A8.** At the main menu, open the hearing quiz with Ctrl plus Shift plus F11. Expect: the same keys close it. Shift plus F11 alone says nothing. [120]
- **A9.** On the options screen, on the Sound tab, the four rows from "Hostile in a sweep" to "Things in a sweep". Expect to hear each sound as you choose it. [121]
- **A16.** Ctrl plus F11, choose another tab than Sound, close the screen and open it again. Expect it to open on that tab. "No action here." on a heading is in round 149's log, the four tabs and H through the headings in round 147's. [146]
- **A17.** The keys that no log shows yet. Since round 146 each reads its name from the catalog, and each should do what it always did: the hearing quiz (A8); in a scene Slash and Shift plus Slash; in a fight the numpad; in a battle Ctrl plus O; the smithy; letters in the encyclopedia's search. The fight's letters, Backspace and the digits are in round 149's log. [146, 149]
- **A18.** The game's own options screen: E and Q, the game's keys for its tabs. Expect each new tab to be named, as on Tab, and Down to read that tab's first row. [147]
- **A19.** To tell me: while the mod's console is open, does anything of the game's own console still come up, or hold your keys? The rest of the console is confirmed, by your word and round 150's log. [149, 150]
- **A20.** A held arrow: Right held on a volume in the game's options runs on after half a second, and on letting go you hear where it came to. To tell me: is ten steps a second right. Held in a long list, in the console's list and on a stack of goods in a trade, it is in round 154's log. [149]
- **A21.** A text box, such as the console's. Type "add_gold". Home: "a", and End: "blank", at once. Shift plus Home: "add_gold unselected". Ctrl plus A: "add_gold selected". Then the same in a dialog for a name. Letters, "blank" and Shift's "selected" are in round 152's log, a word at Ctrl plus Left or Right in round 154's. [150, 151]
- **A23.** A text box, such as the console's: type a question mark, a backslash and a period, then Backspace, and Left over them. Expect each sign by the mod's name again, by your word: "question mark", "backslash", "period", at any level of punctuation of your screen reader. [152, 154]
- **A24.** A text with the game's coin beside an amount: the arena's practice, a bribe at a gate. Expect the amount, then "Denars". Where the game's sentence has the word after the coin, as in "You will pay 500 denars.", you hear it once. "Denars" after an amount in a talk and in an event's option is in round 154's log, and in a menu's option in round 156's. [152]
- **A25.** Space on a row that is a sentence and cannot be chosen, such as a talk's answer. Expect one stop before "disabled", as browsing says it: "That sounds like a great deal, disabled: You already possess this information". [154]
- **A26.** A story notice, such as the one for a new realm. Expect it read once, and not again a second later. [154]
- **A27.** Ctrl plus F11, then Tab to "Controls tab, 4 of 5". Down through the rows, H from heading to heading, Period on a row. On "Next target", under "In a scene", Enter, then F10. Expect "Next target: F10.". Then in a scene F10 chooses the next target, and the right bracket does nothing. [153]
- **A28.** On the Controls tab, a key that is taken. On "Next target", Enter, then M. Expect the question that names Turn to the path; Escape: "Cancelled.", and the row as it was. Then Enter and G. Expect the game's own name for its action: "G is the game's in a scene, for Drop Weapon." and the rest. Enter gives it; in a scene G then chooses the next target and drops nothing. [153]
- **A29.** On a row you changed, Backspace. Expect its default back: "Next target: right bracket.". Then "Put all keys back", the row before Close: Enter at its question. Expect "Every key has its default again." [153]
- **A30.** Choose a key, close the game and start it again. Expect the key kept: on the Controls tab, and in the scene or on the map where it works. keys.txt lies beside settings.txt in the mod's folder. Log: "keys.txt:" names the keys that hold. [153]
- **A32.** On the Controls tab, H past "In the combat mode" to "Action, the game's keys". Expect the game's names and keys, such as "Drop Weapon: G", and on Period the game's explanation, then "The default is G." Then the campaign map's heading and its keys. [156]
- **A33.** On "Drop Weapon", Enter, then V. Expect "Drop Weapon: V.". In a scene, V drops what you hold, and G does not. The game's own options, on their key binding tab, show V too. Log: "Key of the game's chosen on the Controls tab:". [156]
- **A34.** On "Drop Weapon", Enter, then E. Expect the question that names Kick; Enter: "Drop Weapon: E. Kick: G.". Then Enter and M. Expect the question that names Turn to the path and Path beacon; Escape: "Cancelled.", and the row as it was. Then Ctrl plus V: "cannot be chosen". [156]
- **A35.** On a row of the game's that you changed, Backspace. Expect its default back. Then move one again, and use "Put all keys back": the game's keys are back too, on this tab and in the game's own options. Close the game and start it again: a key of the game's that you moved stays moved. [156]
- **A36.** Open the game's own options, then Ctrl plus F11. If the mod's options open over them, Enter on a row of the game's. Expect "Close the game's own options first: their Done puts back every key they show." [156]
- **A37.** On the Controls tab, give the game's "Resume/Pause Time" another key. Then, in a wait that offers nothing to choose, such as a prisoner's, expect your key where it said "Space pauses or runs time.", and that key pauses. Put it back afterwards. [156]
- **A38.** On "Jump", under "Action, the game's keys", Enter, then Left Control alone. Expect "Left Control is held for the mod's keys with Ctrl in a scene, such as Ctrl plus O: Jump then acts with them, and Right Control leaves it alone." and Enter or Escape; Enter gives it. In a scene, Left Control with M jumps as the beacon switches, and Right Control with M does not jump. On "Kick", Left Shift alone: expect "Left Shift is Zoom's." first, then the same question for Shift; Escape. Left Alt alone on a row holds at once. Put Jump back with Backspace. Log: "set off by". [157]
- **A31.** With "Next destination" on F10, come to the campaign map. Expect its line to say "Next destination: F10." where it said "Brackets choose destinations". In a scene, a key of the scene's that you changed is named the same way in its hint. [153]
- **A10.** To tell me: does the one line `shell:Personal\Mount and Blade II Bannerlord\BannerlordAccess\Logs`, typed after Windows plus R, open the log's folder. [126]

## The campaign map

- **M13.** At the closest view, one tap of PageDown. Expect the height with one decimal, such as "Camera height 0.2 percent.", and never "0 percent". [130]
- **M14.** Choose a destination with a bracket, load a game from the pause menu, then press G on the map. Expect "No destination selected." [147]
- **M15.** Let the camera come to rest on a town's walls, with W, A, S and D. Expect "No open ground", then its direction and its way, where it said "Off the map." before. Period adds the nearest settlement. [147]
- **M18.** Taken prisoner. Expect the menu to say who holds you, then "Space pauses or runs time. The brackets, M and Period read the map around you.", and no word of browsing options. Space pauses and runs time, 1 to 3 its speeds; the brackets, M, Period and the zoom read the map, the camera following your captor. G, Shift plus G and Home: "You cannot perform this action while you are imprisoned." An offer, such as a ransom: its text ends with the keys for its options. F3: "Prisoner of" your captor. [152]
- **M19.** To tell me: a surrender at an encounter, where the menu turns into captivity in place. Is the hint about Space and the map there, as in M18? [152]

## A town or village menu

- **T5.** On the settlement panel, Space on a lord's party. Expect its name and lines, then its first action, as in "Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7"; a greyed-out Talk to Party Leader says the game's reason. Leave the popup once by Slash and once by Escape. Log: each ends in "Portrait popup closed, open balance 0.", never in "Clearing a stuck portrait time lock". A militia's popup, Up through its lines, and leaving by its Close or by a person's Visit are in round 154's log. [118]
- **T8.** A trade: the Armors filter. Expect under it the helmets, capes and body armor, as the screen shows them. Left and Right on the Filter row, in the game's order, are in round 138's log. [130, 138]
- **T9.** A trade: take the last one of an item with Right, or give your last one with Left. Expect what moved, as Space says it: "Moved one Grain.", where the row that had gone was read before, with "stock 0" and a new price. Then Left and Right on its place do nothing. Space there saying "Nothing focused", and Down reading the row that took its place, are in round 154's log. [130, 138, 154]
- **T10.** A trade, since round 137 moved Period's reading behind a seam: Period on a trade good, such as grain, once you have seen other markets; and U on an item of yours with the Equipment set row on civilian. Expect after the stats "Trade rumors:" and the game's lines, where it has any; and "Equipped" with the item's name, or that it "cannot go in the civilian set". [137, 138]

- **T11.** Recruiting, in a village: Space on a volunteer, then Space again. Expect the second press to say "Nothing focused" and to choose nobody; Down goes on to the next one. [147]
- **T12.** Recruiting: Space on a volunteer, then Down past the volunteers. Expect the heading "Chosen" with the same one under it. Space there: "Gave back one Imperial Recruit." The numbers below follow each press, as in "Total Cost: 40", "Party size: 49 of 60" and "Wages: 120 (+4)". Then A, the game's key for everybody: "5 volunteers chosen. Total Cost: 140." Escape leaves without them, after the game's question. "Chose one" and the button for everybody are in round 149's log. [147]
- **T14.** A trade: Space on a row of the merchant's, then on one of yours. Expect "Moved one Grain." both times; with Shift held "Moved 5 Grain.", with Ctrl held the whole stack. Space on a thing you wear: "U unequips it." Then A with a filter on: "All items taken. Filter: Mounts.", or both numbers where some are left, as in "12 items taken, 3 left." D with yours: "given". Escape puts everything back. The numbers with Shift and Ctrl are in round 149's log, with the old word "Bought". [147, 149]
- **T16.** A menu's hint, heard as the menu comes up. Where bandits block your way: the encounter panel, and no word of Tab. Up past the first option and Home read the menu's text without its hint. The town's, "Slash opens the settlement panel. Tab chooses Leave.", is in round 154's log. [150]
- **T17.** "Manage town" in a town of yours, or "Manage castle" in a castle. Expect "Manage", then one list from the shops down to Done, and H from part to part. A project and a daily default end with what they are for: "Siege Workshop, level 1, Builds and maintains siege engines for defense of the settlement." Period on a number reads its breakdown. Done, Enter or Escape close the screen, and the town's menu speaks again. Space on a number, "No action here.", is in round 154's log; a project's row with what it is for, and the menu again after the screen closed, in round 156's. [152, 154]
- **T18.** The town's projects: Space again on a project in the queue takes it out, and says its row without what it is for, such as "Barracks, level 0 (30%)". Ctrl plus Space or U makes it the active one, with "Completion:" and its days; at level 3 both say "Already at Max", and so does Space on its row in the queue. In the queue Left and Right move a project one place, and the cursor goes with it; Space there: "Walls removed from queue." Space into the queue is in round 154's log, and "Already at Max" in round 156's. [152, 154]
- **T19.** The town's reserve, with the game's line on a boost: "Reserve: 0. Boosting a project adds +50 construction and costs 500 denars / day." On "Add gold to the reserve" Shift plus Right steps a thousand, and Ctrl plus Left goes to nothing. Space pays it, and says the reserve and the construction now: "Reserve: 10000. Construction: 82." To tell me: whether your gold went down by as much. A hundred a step, Ctrl's all and the payment are in round 154's log; a castle's line and the answer after a payment, "Reserve: 70000. Construction: 32.", in round 156's. [152, 154]
- **T20.** The town's governor: in the game's list, Period on a hero. Expect what they would do there as governor. The list staying open, the game's question after a choice, and "Canceled." on Escape are confirmed. [152, 154, 156]
- **T21.** A town's warehouse, "Enter the warehouse" on its menu: Left and Right on a row that reads "disabled", anything but trade goods. Expect the row again with "disabled", as Space says it, and nothing moved. Before, Left read it without that word, and Right said "They have none." [154]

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
- **P41.** Character sheet: Space on a skill that can take no focus, with no points left or at its most. Expect the game's reason, "You don't have enough points" or "You cannot give anymore focus points to this skill", where the row was read again before. [154]
- **P30.** The encyclopedia, opened over another screen: Enter on a person's clan, then Left. Expect each page at once, and nothing of the screen beneath between two pages. Escape then names the screen you come back to. [147]
- **P38.** The encyclopedia, opened on a person from another screen with Ctrl plus Period. Expect that person's page: "Encyclopedia, hero." and the name. A list says its own name, as in "Settlements". The pages inside it, without "Encyclopedia", are confirmed in round 150; "Encyclopedia, hero." with a name, as it came up over a scene another way, in round 154's log. [149, 150]
- **P33.** The inventory, I on the map: Space on a thing of yours. Expect "Moved one Grain to the discard pile."; Space on it on the other side, "Moved one Grain." Leave with Escape, which puts everything back. [147, 149]
- **P37.** Party screen: upgrade for more gold than you have, then Enter. Expect the game's reason, "Insufficient funds!" Escape drops it all. [147]
- **P18.** The appearance screen, V on the map: Space on Reset. Expect it to ask first, with Yes and No. [117]
- **P19.** The appearance screen, V on the map, the Hair category. Expect its color first, then the styles, and no "Flip Hair". [117]
- **P32.** The appearance screen, V on the map: E and Q, the game's keys for its categories. Expect the new category, said once, and Down to read it from its top. [147]
- **P39.** The appearance screen, V on the map: Space on a slider, such as Height. Expect "Left and Right change it." On the first row: "Left and Right switch the category." Space on Change Clothing: "Change Clothing, selected", and again without "selected". [149]
- **P28.** On the map, Escape, then Campaign Options. Right on a difficulty row: its new value, then "Difficulty Presets: Custom" where the rows no longer fit a preset. Space switches Auto Allocate Clan Member Perks. Period reads a row's description. Space on Reset Tutorial: the game's question, with Yes and No. Close and open again: the changes stay. [133]

## In a scene, at a board, on a horse, in a fight

Those items have a file of their own, `docs/FIELD-TESTS-SCENES.md`.

## What needs something special first

Those items have a file of their own, `docs/FIELD-TESTS-SPECIAL.md`: a new campaign, a kingdom, a fief or a workshop of your clan's, a tournament, a siege, a release, the materials for a smithy and the like. What every log is read for needs no test: it stands in `docs/LOG-WATCH.md`.
