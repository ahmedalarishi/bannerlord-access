# What awaits a test in the game

Everything here is built and passes the offline tests, but has not had its first check in the game. Nothing counts as verified by silence: an item leaves this list when the owner confirms it or a log shows it, and the round's record says so. What the manual describes and this list does not name has been confirmed in the game.

The list is ordered by where you are in the game, so that one sitting in one place clears what can be cleared there. Each item has a short name you can say, such as "S4". The number in brackets is the round that built it; its record under `docs/history` has the details.

It has seven files:

- This one: anywhere, the main menu, and the menu of a town or a village.
- `docs/FIELD-TESTS-MAP.md`: the campaign map.
- `docs/FIELD-TESTS-SCREENS.md`: the screens you open, from a trade to the encyclopedia.
- `docs/FIELD-TESTS-SCENES.md`: the places you walk in, with a board, a horse and a fight.
- `docs/FIELD-TESTS-KINGDOM.md`: what needs a kingdom or a siege.
- `docs/FIELD-TESTS-LANGUAGES.md`: the game in another language, and another keyboard.
- `docs/FIELD-TESTS-SPECIAL.md`: what needs something else first: a new campaign, a fief or a workshop of your clan's, a tournament, a release, the materials for a smithy.

What every log is read for needs no test: it stands in `docs/LOG-WATCH.md`.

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
- **A40.** On the Controls tab, the rows of the mod's keys. On a US keyboard they are as before, "Next target: right bracket"; on another one each key is said as that keyboard has it. To tell me: is a name wrong. Log, at the main menu: "The keys are said as the player's keyboard has them. Other than on a US one:", then "none" or the keys. [164]
- **A41.** On the Controls tab, the game's keys: "Character Zoom Out: Numpad minus", where the minus was not heard. Enter on "Drop Weapon", then Up: "Up Arrow stays the key of Tilt up, in a scene.", with one word for the key. [164]
- **A10.** To tell me: does the one line `shell:Personal\Mount and Blade II Bannerlord\BannerlordAccess\Logs`, typed after Windows plus R, open the log's folder. [126]

## A town or village menu

- **T5.** On the settlement panel, Space on a lord's party. Expect its name and lines, then its first action, as in "Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7"; a greyed-out Talk to Party Leader says the game's reason. Leave the popup once by Slash and once by Escape. Log: each ends in "Portrait popup closed, open balance 0.", never in "Clearing a stuck portrait time lock". A militia's popup, Up through its lines, and leaving by its Close or by a person's Visit are in round 154's log. [118]

- **T16.** A menu's hint, heard as the menu comes up. Where bandits block your way: the encounter panel, and no word of Tab. Up past the first option and Home read the menu's text without its hint. The town's, "Slash opens the settlement panel. Tab chooses Leave.", is in round 154's log. [150]
- **T22.** From a town into its keep, or its backstreet. Expect behind the keep's text only the key that changed, "Tab chooses Back to town center." From the keep into the dungeon: no word of Tab. The way back to the town, "Tab chooses Leave." alone, is in round 162's log. [155]
- **T23.** A town's settlement panel, with Slash: Enter on a party of yours, such as the militia. Expect its popup, as with Space, and no event log. Left closes it. T there opens the log. Slash back to the menu, then Enter: the event log, as before. The encounter panel, where a party blocks your way: Enter on a row says "No action here.", and no event log. [158]
- **T25.** A town's settlement panel, with Slash, then Tab: the menu's way out is taken, and no word comes of the menu that goes. If you like: on the Controls tab, give the game's "Leave" another key. A menu's hint then names that one, such as "F10 chooses Leave." [158]
- **T17.** "Manage town" in a town of yours, or "Manage castle" in a castle. Expect "Manage", then one list from the shops down to Done, and H from part to part. A project and a daily default end with what they are for: "Siege Workshop, level 1, Builds and maintains siege engines for defense of the settlement." Period on a number reads its breakdown. Done or Escape closes the screen, and the town's menu speaks again. Space on a number, "No action here.", is in round 154's log; a project's row with what it is for, and the menu again after the screen closed, in round 156's. [152, 154]
- **T18.** The town's projects: Space again on a project in the queue takes it out, and says its row without what it is for, such as "Barracks, level 0 (30%)". Ctrl plus Space or U makes it the active one, with "Completion:" and its days; at level 3 both say "Already at Max", and so does Space on its row in the queue. In the queue Left and Right move a project one place, and the cursor goes with it; Space there: "Walls removed from queue." Space into the queue is in round 154's log, and "Already at Max" in round 156's. [152, 154]
- **T19.** The town's reserve, with the game's line on a boost: "Reserve: 0. Boosting a project adds +50 construction and costs 500 denars / day." On "Add gold to the reserve" Shift plus Right steps a thousand, and Ctrl plus Left goes to nothing. Space pays it, and says the reserve and the construction now: "Reserve: 10000. Construction: 82." A hundred a step, Ctrl's all and the payment are in round 154's log; a castle's line and the answer after a payment in round 156's; the game's own "You paid 10000 Denars." with each payment in round 158's. [152, 154]
- **T20.** The town's governor: in the game's list, Period on a hero. Expect what they would do there as governor. The list staying open, the game's question after a choice, and "Canceled." on Escape are confirmed. [152, 154, 156]
- **T21.** A town's warehouse, "Enter the warehouse" on its menu: a row that is no trade good, such as a pair of shoes. Expect its name and the game's reason, "disabled: This item cannot be traded or discarded", without a count or a price. Space, Left and Right say the same, and nothing moves. [154, 155]
- **T30.** The settlement panel, with Slash. Period on a person: their clan, what they own, how they stand to you, their home. Period on a party: its clan and its kingdom, its speed, and its troops, such as "Troops: 97. Infantry: 86. Ranged: 8. Cavalry: 3." On the panel's first row, its name: "No details." To tell me: is it too long anywhere. [164]
- **T31.** The same panel, Ctrl plus Period on a caravan, a garrison or villagers. Expect "No encyclopedia entry here.", where the key only clicked before. On a lord's party: its leader's page, as before. [164]
- **T32.** The panel of a town or a castle that holds a lord prisoner. Expect it right behind the name: "Calatild, Prisoner, Noble in Pravend". Space there: "No action here." If a clan has a blood feud with yours: "Has Blood Feud" behind the name of its people and its parties, here and in the encounter panel. [164]
- **T33.** "Manage town" in a town of yours: Period on a shop. Expect whose it is, and what it makes of what. On the game's "Empty": "No details." On a village: its owner, its hearths and the town it belongs to. [164]
- **T37.** The settlement panel, with Slash: Space on a person. Expect their popup, standing on "Visit": "Ector. Merchant in Pravend. Power: Influential. Location: Town Center. Visit, 5 of 7", and with a quest its line before the button. Space again: the place loads, and the talk with that person begins. Once "Talk" in place of it: the talk over the menu, with no scene. Left closes the popup and says the person again. Log: "Portrait popup closed, open balance 0." [165]
- **T38.** Beside a menu, somebody at war with you: a party on the road that is hostile to you, or a town of a realm at war with yours. Expect "hostile" right behind the name, as in "Looters, hostile, 12". No friend has it. [165]

## In the smithy

- **W4.** Period on the Blade row, and on a weapon of the Smelt tab. Expect the blade's own numbers, and the weapon's, as the mouse would show them. Since round 139 both come through a seam that has not run in the game yet. [122, 139]

The smithy's other items need materials. They stand in `docs/FIELD-TESTS-SPECIAL.md`.
