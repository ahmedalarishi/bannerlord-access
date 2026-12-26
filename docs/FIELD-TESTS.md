# What awaits a test in the game

Everything here is built and passes the offline tests, but has not had its first check in the game. Nothing counts as verified by silence: an item leaves this list when the owner confirms it or a log shows it, and the round's record says so. What the manual describes and this list does not name has been confirmed in the game.

The list is ordered by where you are in the game, so that one sitting in one place clears what can be cleared there. Each item has a short name you can say, such as "S4". The number in brackets is the round that built it; its record under `docs/history` has the details. What stands behind "Log:" is for whoever reads the log afterwards, and nothing for you to do.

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
- **A17.** Three keys, each to be pressed once, to hear that it still does what it always did. Since round 146 every key of the mod stands in one list, from which you can change it. No log since then shows the first two, and a log does not name the third. In a scene, Slash: the sounds of what is around you, and then what they were. Shift plus Slash: the same for enemies alone. In a fight, with NumLock on, 7, 9, 8 and 5 on the numpad: the four strikes. The mod's other keys have been shown since, but for Ctrl plus O in a battle, which is F5. [146, 167]
- **A25.** Space on a row that is a sentence and cannot be chosen, such as a talk's answer. Expect one stop before "disabled", as browsing says it: "That sounds like a great deal, disabled: You already possess this information". An answer that ends in a question mark is in round 158's log. [154]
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
- **A44.** The keys, once the build of the branch `refactor/key-table` is in the game's folder, with a faster table behind them: play a session as usual. Every key does what it did. On the Controls tab give one of the mod's actions another key, press that key where the action belongs, and set it back. To tell me: a key that did nothing, or that did two things. [171]

## A town or village menu

- **T5.** Beside a menu, where a lord's party is too: Slash, then Space on that party. Its popup says its name, its lines and its first action, as in "Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7"; a greyed-out Talk to Party Leader says why. Then leave it in two ways. Slash while it is open: the menu speaks again. Open it once more, then Escape: the pause menu comes. On the map afterwards Space runs time as always. Log: "Portrait popup closed, open balance 0." both times, never "Clearing a stuck portrait time lock". [118, 167]
- **T16.** A menu's hint, heard as the menu comes up. Where bandits block your way: the encounter panel, and no word of Tab. Up past the first option and Home read the menu's text without its hint. The town's, "Slash opens the settlement panel. Tab chooses Leave.", is in round 154's log. [150]
- **T25.** A town's settlement panel, with Slash, then Tab: the menu's way out is taken, and no word comes of the menu that goes. If you like: on the Controls tab, give the game's "Leave" another key. A menu's hint then names that one, such as "F10 chooses Leave." [158]
- **T18.** The town's projects: Space again on a project in the queue takes it out, and says its row without what it is for, such as "Barracks, level 0 (30%)". Ctrl plus Space or U makes it the active one, with "Completion:" and its days; at level 3 both say "Already at Max", and so does Space on its row in the queue. In the queue Left and Right move a project one place, and the cursor goes with it; Space there: "Walls removed from queue." Space into the queue is in round 154's log, and "Already at Max" in round 156's. [152, 154]
- **T20.** The town's governor: in the game's list, Period on a hero. Expect what they would do there as governor. The list staying open, the game's question after a choice, and "Canceled." on Escape are confirmed. [152, 154, 156]
- **T32.** The panel of a town or a castle that holds a lord prisoner. Expect it right behind the name: "Calatild, Prisoner, Noble in Pravend". Space there: "No action here." If a clan has a blood feud with yours: "Has Blood Feud" behind the name of its people and its parties, here and in the encounter panel. [164]
- **T38.** Beside a menu, somebody at war with you: a party on the road that is hostile to you, or a town of a realm at war with yours. Expect "hostile" right behind the name, as in "Looters, hostile, 12". No friend has it. The word behind a party in the brackets on the map is an older one, and is confirmed. [165]

## In the smithy

The smithy's items need materials. They stand in `docs/FIELD-TESTS-SPECIAL.md`.
