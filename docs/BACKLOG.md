# What could be built

Candidates for later rounds, by area. Opened when new work is proposed. What the owner has to decide first is in `docs/OPEN-QUESTIONS.md`; what they have already decided is in `docs/DECISIONS.md`.

New work and refactors are chosen from what the owner is testing where they are in the game. Other places get offline tests only.

The number in brackets is the round whose record has the details.

## The plan in progress

`docs/PLAN-2026-12.md` has eight steps with their state: the documents; tooling; one shared piece for the sound systems; tests for the screens no test runs; research on translation and on an unattended tour in the game; the mission behavior; wiring; the screen builders.

- The input system: `docs/INPUT-SYSTEM.md` has its stages and where each stands. [146]
- The unattended tour's next parts: the tabs of a screen, by the owner's choice; then the campaign's options and the mod's own options screen. `docs/UNATTENDED-TOUR.md` has what the first tour leaves. [131]
- A guard that every catch logs or hands its failure on, with a list of the ones that hand it on and the log's own three, each with its reason. Round 132 looked over the 127 catches by a script once, and mended the two that were silent. [132]
- When the root cannot be made, the start writes why and no part of the mod runs. Before round 132 each part made before the failure went on running, speech and the screens' narration too when they were made by then. Whether speech should start on its own first is open. [132]

## Sound

The plan and its state are in `docs/SOUND-ENGINE.md`. Next pieces:

- Pulses are built, and their first numbers come from the owner's ear: four at once, and one and a half seconds for all who are no enemies. How fast an enemy's go beside the player, and how far they reach, are named numbers that wait for the field. [143, 144, 149]
- A limit on pulses' two reads of the scene, if the log's lines ask for one. A look walks every person of the scene four times a second, also in a battle of hundreds; whether the game offers a cheaper way to ask for the people near a place has not been read. [144]
- One clock for sound that never goes back. Pulses, the beacon, the sweep, the watchdog and the director's holds read the computer's clock; when it is set back while the game runs, a hold or a next beat lies ahead of it, and the system waits out the difference. Pulses' rule of 40 milliseconds no longer waits so, since round 144. The mend at the core is one clock behind the seam they all have. Found by reading the code; no session has shown it. [144]
- The path beacon's cost line still says "in the last minute or less". Its minute is the computer's and runs on while the game is paused, so the line can count reads older than a minute. Pulses' lines give the seconds of their stretch since round 144, and the beacon's could do the same. Its averages are right either way. [144]
- Battles recorded to a file while a fight goes on, and replayed in the tests and as listening tests. [100]
- A sound of its own for each kind of thing that is no person: a door, a seat, an item, a horse. Today they share the ping. [111, 121]
- A second look at the three sounds for people: the owner calls them a good start and not yet perfect. [122]
- The hearing quiz's later forms: height and distance; the two headphone renderings scored side by side; turning to face a hidden sound; speech against a crowd of sounds. [106]
- What is in the way: a person, something solid with its distance, a person on the next stretch of the path, the test for being stuck. The research is done: "The walk that stopped" in `docs/history/0113-0199/round-0121-sounds-for-people.md`. The owner's word is to measure first: the log's "Way to" lines. [94, 121]
- The first stop with both ways in the log came in round 136, at a town's gate. The owner walked on and pressed M, and nothing changed until they turned and went around. From that spot the way without width runs through a point that the way for the body's width leaves out; the second steps aside first. In that town all 21 ways differed for the body's width, so a difference alone tells nothing; more stops decide it. [136]
- Warnings for attacks, gated by the attacker's own target. [105]
- Plain stereo evened out: the mod corrects a cue's level by direction in that rendering, held by a test through the real library. The numbers are in `docs/SOUND-ENGINE.md`. Noted for later by the owner's word. [143]
- From the Grim Dawn mod, for what is in the way: tones for where the walkable ground ends in each direction, a sound of its own for a way that is straight, bent or missing, and things in sight before things out of sight. The game's calls for each are in round 143's record. [143]
- A script that turns the attack timing log into numbers: how long a wind-up lasts, whom each attacker was after. The earlier ones were written for one session and are gone. [105]
- Switching the rendering while the game runs. [111]
- Opening the sound output before the first scene, where a cue is on from the settings. The output has taken three, four and eleven seconds to open, and the first tick or sweep of a session waits for it. The log now names each step. At one check start, of 1508 ms: 1145 ms loading the library file from the game's folder, 194 ms making and writing the library's settings and ear data there, 167 ms the device, its ear data and its context. Why the loading is slow is not known; a session with a slow opening has to show the same before anything is moved or loaded early. [124]
- The same opening, measured again on the development machine. Loading the library file took 462 to 1265 ms at four starts, and each was the first start after a deploy had written the file again. At two later starts, each with no deploy since the start before it, it took 48 and 8 ms. A deploy writes the file anew each time, and the file is always the same. Not built: the deploy could leave an unchanged library file alone. [125]
- The owner's next session was such a first load too: 732 ms, of the 969 ms the output took to open. Whether the openings of three, four and eleven seconds were such loads is still not known: none has come back since the line names the steps. [126]
- Two more such first loads, at the check starts of round 127 on the development machine: 1416 and 1572 ms, of the 1844 and 1939 ms the output took to open. They lie above the range of round 125. [127]
- The owner's session of round 136 was slow for another step: 3523 ms to open, of them 2602 ms making and writing the library's settings and ear data in the game's folder, and 761 ms loading the library. The session before it took 25 ms for that step, and one check start 194 ms. [136]
- The owner's session of round 144 was slow in that same step: 12342 ms to open, at a tavern's start, of them 10801 ms on the library's files and 1322 ms loading the library. The step wrote two files that are the same at every start. On the development machine making the ear data takes 1 to 5 ms and writing its 80159 bytes under 1 ms. That the writes took the time was a guess, and round 145's session speaks against it. [144, 145]
- Since round 144 a file that is already right is left alone, and the log says which were written. It did not cure the slow opening. The owner's session of round 145 was the slowest yet, with both files left as they were: 16310 ms to open, at a tavern's start, of them 6903 ms on the library's files, 7900 ms loading the library and 878 ms opening the device. [144, 145]
- What the two slow steps share: each reads files in the game's folder, and each ran while a scene had just started. The cause is not proven. Since round 145 the step on the files says what each of its five parts took: making the folders, composing what the two files hold, comparing or writing them, deleting the library's old log, and naming the settings to the library. The next slow opening then tells the processor's work from the wait for the drive. [145]
- On the development machine the output opened in 764 to 1939 ms at six check starts, the last of them in round 145 at the main menu: 902 ms, of them 38 ms on the library's files and 655 ms loading the library, which was its first load after a deploy. The five parts took 0, 4, 14, 18 and 1 ms there. [124, 127, 144, 145]
- Opening the sound output at the main menu is built and off, by the owner's word of round 145: why the opening is slow is to be understood first. A line in the mod's settings file switches it on by hand, and no row does. Where its switch lives once it is on for good is Q75. [145]
- The hearing quiz and the options screen's sound preview have a cue made as it is first played, on the game's thread, unless another system has made it: 0.05 to 0.3 seconds, once for each cue. Both play where the game stands still, at the main menu and under the options screen. A supply of their own, like the beacon's and the sweep's, would have the cues made beforehand. [125]
- The options screen's sound preview, in one narrow case: a sound is chosen while the sound output is still opening, and the screen is closed and opened again before the output is there. The sound then plays once into the reopened screen. Its comment says that none plays once the screen has closed. Shown by a test in a scratch clone; it is as old as the screen. Forgetting the choice as the screen closes would mend it. [125]
- Noise in a cue sound, such as a hiss or a breath: the synthesizer has none. Since round 121 a cue can swell, be rough or be a chord. [103, 121]
- The library's cheaper binaural modes for crowds, not tried yet. [102]
- More measures that stand in for hearing: which directions would be confused; how much a crowd of cues covers speech. [103]

## Options screen candidates

Each is one entry in `Narration/ModOptions.cs` and one consumer.

- The signs' names of round 150 as a setting, should the screen reader keep signs quiet in a text box (A23). [152]

- The path beacon's own volume; how wide "on course" is.
- The sweep's pace, its pause before what is behind, how many things it plays.
- How many people pulse at once, how fast beside the player, and how far pulses reach. [144]
- How much the pitch drops with distance.
- What F acts on: the latest choice from either list, or the nearby list only. [94]
- Screen type words such as "Dialog" and "Selection" before a screen's own text, or not. [94]
- The loading line: off, the start of a load, or its start and its end. [96]
- How a direction is worded: the word with exact degrees as today, or another style. [2026-07-17]
- What Space says after it moved something: what was done, as today, or nothing, as before round 147. [147]
- How long an arrow is held before it goes on, and how many steps a second it then takes: half a second and ten today. [149]
- Whether an objective, a hint and the like are said again after a held key cut them off. With NVDA's "Speech interrupt for typed characters" switched off nothing is cut off under a letter, and the second time is one too many. [149]
- Home and End in a text field: the mod's jump to an end, as since round 151, or the game's own move, one letter first. [151]

## The campaign map

- A "Your parties" travel category from the game's tracker list: the clan's parties, caravans and the kingdom's armies anywhere on the map. The owner ranked it above the rest of this list. [90, 91]
- Battle sites and wreckages as a travel category. [88]
- A menu that turns into captivity in place, as at a surrender, is read before the game starts its wait, so its hint may lack Space and the map (M18). [152]
- A wait with options, such as waiting in a town: Space chooses the option, and the game's time key flips time too (read from the game's code, v1.5.7). [152]
- Typing the world seed on the campaign start screen. [88]
- Ferry and mooring menus: generic menu narration should cover them; confirm when met. [88]
- A quest's party that the player's party does not see is offered under Quest targets, and the game drops the order to engage it. G should say so, or the row should. Read from the game's code, v1.5.7. [121]
- At a town's own gate the bracket line still gives a direction and "less than an hour away". It could say that you are there. [121]
- Each bracket press on the map reads the quest notes of every settlement again. The first press of one session took 474 milliseconds; what share of it those reads have is not measured. [121]
- What a village produces. The game's tooltip over a village on the map has a line for its primary production, beside the town it is bound to (read from the game's code, v1.5.7). The mod reads none of that tooltip, so the map cannot tell a player where hardwood or iron ore is sold. A key for it is the owner's to decide. [124]
- Space beside a destination while time is paused: where the party arrives within the tick after the key, the mod reads the time once the game's time mode is Stop again, says "Paused.", and the town's menu follows. True when read, it sounds like a refusal. Seen at one town in the logs of rounds 136 and 138; older logs, with the arrival a few ticks later, said "Time flowing.". Which call of the game stops the time on the way into a town is not read yet. One cure is to say nothing once a menu has begun. [138]
- The time keys say "Time flowing." for play and for fast forward alike, while F1 says "Playing" and "Fast forward". Found in round 147's log. [147]
- Period right after the camera came to rest: the short line of the resting camera comes a moment later and cuts the longer answer off. Seen in a test over the key table: the short line came 0.26 seconds after the answer began, and it interrupts. The mend: once a key has asked for the spot, the short line is not said any more. Left alone in round 146, since a refactor changes nothing. [146]

## Scenes

- Riding guidance beyond the beacon; a door needs a dismount first. [98]
- A key that sets the game's "Lock Target" on the chosen enemy. [107]
- The weapon in an enemy's hand as a status; enemies beyond 75 meters; enemy formations as targets; the player's own troops apart from allies. [105]
- The weapon wheel that a held U opens. [96]
- "Nothing to interact with nearby." while the character is on the way into a seat. It is true for that moment: the game offers the seat's own action once the character sits. The line could wait for that. [147]
- F names a trainer of the tutorial by the game's name, "Training Master cannot be talked to right now.", after the lists and "Reached" said "Melee trainer". The look at them says the game's name too, as the screen does. The words of `Services/PersonNames.cs` could serve F's answers as well. [149]
- A "ground lookup" in a scene: slope, water, surface. [84]
- "No walkable path" one to two meters from a fighter at an arena's edge: three lines in one log, and the beacon said "Reached" right after. Round 145's log has six more from one spot at an arena's edge, in a practice round: "none, the game says no, between two faces", for three of the four enemies there. The bracket list said "No walkable path found" for all four. The body's width changed nothing. In the same fight ways were found from a spot 6.2 m away, 42 seconds before; in an earlier fight in that arena, one from 1.2 m beside the spot. [129, 145]
- That spot, read from the arena's files outside the game and not checked against the running game: it lies over no face of the floor, in a notch of the mesh at the foot of the platform's wall. The platform's nearest face is 0.04 m away on the flat and 7.03 m up; the floor's nearest is 0.46 m away. Five arenas have two such parts that no way joins, and one has seven. So the game very likely names the platform's face for the start. [145]
- Since round 145 the line says on which island each face lies and how high, and what the game answers from the body's own place, which is how the game asks for its own people. The mend follows the first such line: ask from the body's own place, or look for the nearest face within a height. The game has a call for the second, and its own code never uses it. [145]
- The training field's panel shows more than the mod says: the steps of the training, each with what is done, and a timer. Read from the game's code, v1.5.7: `ObjectiveItems` with `ObjectiveText`, `IsActive`, `IsCompleted` and steps of their own, and `TimerText`. Each step could be a line of the panel's declaration (`ScreenDescriptor.OverlayLines`). [149]
- Real words for the animations the log still names as unworded. [94]
- Whether the game gives a person's number in a scene to someone new once that person is gone. The mod finds a person again by that number alone: for tracking, for the brackets and for pulses. If a number comes back within one scene, a tracked person who left could become someone else without a word. Not read from the game's code yet. For pulses the harm would be a quarter of a second at the most. [144]

## Battles

- Siege deployment in the order of battle. [88]
- The screens that pass unspoken: the health and ammunition readout, the kill feed, the leave prompt, the spectator controls after falling. [69]
- The hint, the story's notice and the news still speak at each change event, and leave a burst of changes to the scheduler's window for repeats. Whether they should wait for the frame, as the objectives, the scoreboard and the battle orders do, is not looked into. "Loading." must not wait: a load can hold the frame. [129, 149]
- The scoreboard is read in totals: for each side who remains, who died and who is wounded. The board also counts who fled and who can be upgraded, and has the same numbers for every party and every troop. [149]
- Formation filters on the deployment screen; formations as navigation targets. [67]
- If F12 shows the line of Charge heard twice: leave the game's own line of an order unspoken where the mod says it, for Move, Charge and Engage. [134]

## Screens

- Town management: Period on a shop or a village reads the game's tooltip, where it says "No details." now; the list of governors opens with the game's own word for "Governor". [152]
- The election popup reads two texts its screen never shows, the decision's description and total influence, and leaves out the panel on the left: one of ten by the decision's kind, such as a policy's name, description and effects (KingdomDecision.xml, read from the game's files, v1.5.7). It belongs with the policies of round 152's notes. [152]
- Left and Right stop on a closed choice on the campaign start screen only (`Narration/SelectorWalk.cs`). Every other selector of the mod steps through the game's own arrows, which pass over a closed choice. The game closes choices in one more place, the custom battle screen (its library calls the same setter, v1.5.7), and the mod has no custom battle screen yet. [129]
- Clan screen: the clan's rename and banner buttons, the troop lists behind the troop-kind icons, sorting. [90]
- Encyclopedia: filters and sorting, inline links in concept texts, equipment sets on troop pages. [59]
- Trade: the search fields; the second mode of a weapon in the item popup. [96]
- Board games: Seega's stage of removing a blocked pawn, Puluc's stacked pawns, names for special pawns. [78]
- Puluc's two home bases: the game keeps them as two tiles after the eleven of the track, the player's first (read from the game's code, v1.5.7). The grid reads them as spaces 12 and 13. Name them, once it is known from the game what stands on them during play. [116]
- Puluc's waiting pawns: every pawn starts beside the track and enters after a roll, and Puluc has no placing stage (read from the game's code, v1.5.7). The mod marks "place here" and takes a pawn from off the board only in a placing stage, so Space may have no way to enter one. B10 asks it in the game. The rule's two places are the square's words and Space on an empty square, in `Narration/BoardGameNarration.cs`. [142]
- The game's reset of pending changes on the character sheet, a barter, army management, the inventory, the party screen and in recruiting: in game version 1.5.7 it is a button for the mouse or a gamepad only, so a keyboard player has none. A key or a row of the mod's own would give it back; a new key is the owner's to decide. [116, 147]
- The party screen shows more than the mod says: what the changes do to your gold, morale, influence and horses; a companion's health bar beyond the word "wounded"; and two popups, one for everybody who can be upgraded and one for the prisoners who can be recruited, which only the mouse or a gamepad opens. U does the popups' work row by row. Read from the game's code, v1.5.7. [147]
- A lock on an item or on a troop: the game's keys that move everything leave what is locked. The screens show a padlock and the mouse sets it. On the party screen and in a trade the mod neither says it nor sets it; in the smithy it does both, and for weapons that is the same list. A key for it is the owner's to decide. [147]
- Ctrl plus Space moves the whole stack on the party screen and in a trade, by the owner's word. In the Manage Troops popup it does nothing, though the game's Ctrl counts there as well; Ctrl with Left or Right does it. One line in that screen's declaration would bring it. [147]
- Rows that answer Space with nothing, though the mod's rule wants "No action here.": the offer's appeal in a barter, the turn and the dice at a board game, the prize, the round and the fighters of a tournament, the parties of the encounter panel, the arena's leaderboard, the clans of the gift popup, an army's leader and strength, and "You command this battle." on the deployment screen. Two more are changed by Left and Right and could say that: the kingdom screen's category and what an army does. [147, 149]
- The engine could say "No action here." for every such row by itself: tried on a copy, every test passed. The kingdom screen would then say it too, where Space reads a row of its lists again today; that is to be weighed first. [147]
- The appearance screen: Randomize, Randomize All, Undo and Redo answer with their click alone. What they changed is heard only by walking over the rows. [149]
- The console: a word such as "gold" finds nothing by itself, since the engine looks for it only behind a group's name. The mod could look through every group. And several commands in one line, with a semicolon between them, which the engine's own window takes. [149]
- In a text field the game heeds only the left Shift and the left Ctrl. With the right ones the arrows move by a letter and select nothing, and for the right Ctrl the mod says a word where the cursor moved a letter. Home and End select with either Shift since round 151 (read from the game's code, v1.5.7). [151]
- Alt plus Tab, which leaves the game for another window, may also turn a tab of the screen in front: the mod's keys take no notice of Alt (read from the mod's code). Not seen in a log, and whether the engine shows that Tab to the mod is not known. The console's keys rest while Alt is held. [149]
- Recruiting: Period on a volunteer says nothing more; how much relation is missing is not said; the party speed's breakdown, a tooltip on the screen, is not read. [147]
- The barter's buttons that move a whole group at once: for the mouse only, and the mod has no key for them. [147]
- The character sheet, a perk chosen for a companion: the mod sends "Character sheet." with the sheet's first hero, then with the companion, though the screen stays on the companion. After each pick the game builds its hero selector again, which sets the hero twice in one frame (`CharacterDeveloperVM.OnPerkSelection`, read from the game's code, v1.5.7), and the screen speaks each change. The perk's own line follows within milliseconds, at the priority that cuts speech off. Speaking the hero once the frame is done, and only a hero that differs, would mend it. [141]
- A name of the game's that ends in a space is spoken with that space before the mod's comma: "Mighty Blow , at 275" on the character sheet, since the game's own name for that perk is "Mighty Blow " (read from the game's code, v1.5.7). The text cleaner trims only a whole line; trimming each part, or taking away a space before a comma, would mend it. [141]
- Enter where the game's Done is grey and the game names no reason: the inventory, a barter, the troop transfer of a battle's order panel, the gift popup with no clan chosen. The game does nothing, and the mod says nothing. `Narration/DoneButton.cs` would say the button's name and "disabled" there. The seven screens whose button has a reason say it since round 147. [116, 147]
- The encyclopedia key on an item whose game method opens no page, such as a caravan in the settlement panel, only clicks: the game's method finds no page and does nothing. The key could check that a page opened, as it already does where it follows a link, and say "No encyclopedia entry here." otherwise. [117]
- Space on a person in the settlement panel whose conversation the game refuses: the popup shows the button disabled, with the game's reason on it, and the mod closes the popup again and says nothing. It could say that reason. [117]
- The inventory: an item that cannot be traded, such as a quest's banner piece, reads "disabled" with no reason. A disabled row says the game's own reason; find what the game shows for it. [119]
- The inventory's other side is spoken in the trade's words where nothing is traded: on the map its discard pile, and the loot after a fight. A row there reads "Hog, cost 50, stock 2". Old: the words stood the same before round 137's cut, and no decision covers them. `Narration/InventoryPurpose.cs` tells the discard pile from the rest, and the rows could ask it. The heading and the line for a side that has none are mended. [138, 149]
- The quest marker beside a town menu's option, such as "Enter smithy" while an order of a quest waits there. The screen shows it, and the mod says none. [122]
- The smithy: Ctrl plus V puts a copied design on, and the mod says nothing about it. [122]
- A game menu that loads while a dialog of the game is up would take the keys from that dialog: on the mod's stack a dialog has no place of its own above a menu. Read in the code, not seen in the game. [122]
- A screen that lives for one frame still says its name. Escape on the culture stage of character creation opens the game's escape menu and leaves the stage on the same key press (read from the game's code, v1.5.7), and the mod says "Pause menu" on the way to the main menu. Saying a screen's opening line one frame later, and only if the screen still stands, would cure every such case; it touches when every screen speaks. Round 152's log has it three times, on Escape in character creation. [129, 152]
- Pictures inside the game's texts other than the coin and the keys say nothing, such as influence and morale; nor does a coin drawn beside a number. Three quest texts say "gold" after the coin: "500 Denars gold". [152]
- Blood feud notifications. [88]
- Lists that change while they are open, spoken as they change. [2026-07-15]
- Selectors for a captain and for a party's behavior on screens that show them, as an old note has it. Check first what game version 1.5.7 still shows. [39]
- A hand-written table of names for hair and beard styles, which the game does not name. [38]
- The contract test holds the members a screen reads to the game, but not the private methods it calls by name. A renamed private method, such as the order of battle's ExecuteSelection, is caught only by the tests that use it. Holding those too changes the contract for every fake. [131]

## Screen readers and languages

- What the mod says by itself under a held key is cut off at the key's next repeat (read from NVDA's source). Only the overlays' lines are said again: the arrival at a target while W is held, what the player's body does and the game's message log are not. One rule for all of them would be to say again, as the key comes up, what came in the last two seconds or so. The manual names NVDA's setting that helps. [149]
- Screen readers that Tolk does not know (ZDSR, BoyPCReader, PC-Talker): a speech provider of the mod's own behind `ISpeechProvider`, or a move to a library that knows them. Needs someone who runs one. [104]
- Translation of the mod's words. `docs/TRANSLATION.md` has the research, the proposal and the size of the work. In every language of the game's: the words a row is built from, and the words of an option, such as "selector" and "on", since round 131, German since round 130; the words of a tab, such as "Audio tab", since round 132; the short words after a row's own, such as ", locked" and ", you", the names in place of one the game does not give, and the tutorial's trainers, since round 137. [129, 130, 131, 132, 137]
- The translation's fifth family, in every language of the game's since round 139: a perk's states, a share's lock, a locked troop's reason, more names in place of the game's, and the scene's "you". [139]
- The translation's sixth family, in every language of the game's since round 142: "Selected:" and "you have", in `src/BannerlordAccess/Services/LabelWords.cs`. Its account is in `docs/TRANSLATION-FAMILIES.md`. [142]
- Still English, from round 147: the words of a move and the sentences around them in `src/BannerlordAccess/Services/MoveWords.cs`, such as "Moved", "to the discard pile", "Offered", "Upgraded", "Recruited", "one" and "Nothing moved."; "U unequips it." on a thing you wear; "wounded" and the "of" of a list's size on the party screen; the heading "Chosen" in recruiting. [147]
- Still English, from round 148: the combat mode's five sentences in `src/BannerlordAccess/Services/CombatMode.cs`, such as "Combat mode on.". [148]
- Still English, from round 149: the console's words in `src/BannerlordAccess/Services/ConsoleWords.cs`; the encyclopedia's kinds inside it, such as "Hero" and "Settlement"; the battle's end, "Press Tab for the results, then Enter to continue." and "You are down. The battle is over."; on the appearance screen "Left and Right change it." and "Left and Right switch the category."; in a trade "They have none." and "Move it to your side first, then equip it from your items."; the "of" of a raid's count. [149]
- Still English, from round 149 as well: at the edge of an area the seconds, the way back and "Back inside.", in `src/BannerlordAccess/Services/AreaEdgeWords.cs`. The warning itself is the game's, in its language. [149]
- Still English, from round 150: in a text field "space", in `src/BannerlordAccess/Services/SignWords.cs`, and "blank" and "unselected", in `src/BannerlordAccess/Services/CaretWords.cs`. Its "selected" is the rows' word, which is translated. The other signs go to the screen reader as themselves since round 152. [150]
- Still English, found with the sixth family: in the same lines as its words, "not enough", a recipe's "from", the order panel's "and", "None selected." and "All selected.", and the trade's "price", "cost" and "stock"; in the smithy, "Refined", "Not enough ... and ...", "smelted, N left" with its "none", "Smith:", "stamina", "skill", and "Sort:" with "Sort: none". [142]
- The fifth family's two homes, `src/BannerlordAccess/Services/FallbackNames.cs` and `src/BannerlordAccess/Services/StateWords.cs`, stand apart so that each language could come in a commit of its own. Its names in place of the game's belong with those of `src/BannerlordAccess/Services/ShortWords.cs`: one commit folds them together, with the ids unchanged. [139]
- Three words for a row the mod cannot name: "Unnamed choice", "Unnamed item" and "Unnamed option". One word would change English, so it waits for the owner's word. [139]
- Still English, found with the fifth family: "Skill", "Perk", "Entry", "Troop", "Volunteer", "Clear Selection" and a scene's "someone" where the game gives no name; the character sheet's heading "Character", and "at" before a perk's level; in Manage Troops a row's count and health, and "{NAME} cannot be changed."; "This role cannot be changed." and "This formation's type cannot be changed."; a share's hint; the kingdom screen's "Clans" before its list of clans; the order panel's "active". [139]
- A line break after a word ends a sentence where a script has capitals to tell it by. Japanese, Chinese and Korean have none, and there two lines of the game's still run together. Japanese breaks a line inside a sentence as well, so the mark would have to be told from the text, not from the break. [149]
- The smithy's line adds a period after a question mark, in `src/BannerlordAccess/Services/WeaponDesignLine.cs`. [132]
- The join of a label and its value turns the game's wide colon into a plain one with no space after it: "食物：12" becomes "食物:12". [132]
- The wide comma "，" ends 4 texts of the game's Simplified Chinese and 8 of its Traditional, v1.5.7. Nothing of the mod's knows it yet. [132]
- The mod's own signs in Japanese: the period the code puts between two sentences, as between a tab's name and "Not narrated yet", is spoken "ピリオド" by NVDA's Japanese at its default level, and "。" would be spoken "マル". The signs inside a text of the language file were mended in round 132: `docs/TRANSLATION-FAMILIES.md`, under the signs. [131, 132]
- The offline tests could hold each translation to the values its English text names. A first row of a group without {ROW} would lose the row; today only the check against the game's engine finds that. [132]
- `tools/dev/break-on-purpose.py` stops when the console cannot print a test's name, such as a Japanese one on a console of another code page. Started with `python -X utf8` it runs through. [132]
- The names of keys on a keyboard that is not an English one: a hint names the brackets, Slash and Period, and other signs stand on those keys there. [129]
- The setup program in the language of Windows: it runs without the game and cannot use the game's translation files. [129]

## Before a release

- A beta choice in the setup program: the newest build of the main branch in place of the last release. Weighed in round 115: worth doing once the repository is public, since a private repository's files need a sign-in, and once there are testers. [115]
  - First form: pre-releases published on the owner's word, and a checkbox that takes them.
  - Builds of every commit, published by themselves, only after continuous integration exists and runs the privacy scan of built files on each.
  - Against it: a broken build can silence speech until the player switches back, so the way back to the last release has to be one spoken step.

- The time before each line of the log is written by the culture of the thread that logs. Tried outside the game: under another culture the same call writes it another way. The line "Build:" writes its time one way everywhere, so the two would not match in such a log. The setup program's log writes its times the same way. Not read: whether the game sets a culture of its own. Writing every time one way changes what a log shows, so it waits for the owner's word. [127]

- The sound library's lines without its log file. Asked of the bundled library itself, v1.25.2, on the development machine: its lookup for its own functions, `alcGetProcAddress` with no device, gives one named `alsoft_set_log_callback`. The library's file does not export that name. By its name it hands the library's log lines to the program that asks.
  - Not read: what it does, whether the lines that the library writes at its start arrive that way, and whether the file is still needed then.
  - If it holds, the library's own log need not be written, and no file would name a sound device. The owner's word in round 128 was a sentence in the manual, so this stays here as what could be built before a release. [127, 128]

The checklist is in `docs/BUILDING.md`, under "Before a first public release".

## Code, deferred from the review of round 112

- Two extractions from the coordinator: the search session and the popup mechanics.
- Fakes that are written again in many test files.
- Four descriptor options that nothing sets.
- A second assembly, so that the compiler keeps pure code and game-facing code apart.
- Grouping the descriptor's options.
- Interfaces and fakes for the adapters that have none.
- A pass through the history for explanations a player would want and that only the record holds.

## Things to check when their time comes

- When the check start is next touched: its report of a tour prints the stop line twice, once among the errors and once among the tour's lines. [131]
- When the activation of a row is next touched: its log line, "Activated '<screen>' row:", writes the row's text before it is cleaned, so a perk's two effects with the game's blank line between them take three lines of the log (`src/BannerlordAccess/Narration/NarrationCoordinator.Activation.cs`). What is spoken is cleaned; only the log is touched. A reader that goes line by line takes the last two for lines of their own. A page of a board game's rules took three lines the same way. [141, 144]
- When the fleet panel is narrated: what U does in naval scenes, and whether the muted fleet message still tells the truth. [98] And the edge of a naval scene's area: the game measures it from the ship, the mod from the player. [149]
- After a game update: the method in `docs/BUILDING.md`.
- When the mod's start is next touched: it names the sound library's folder by the word `Logs` itself, and the mod's log names its second place by a constant that holds the same word. The two are one folder today, and the manual and the check start rely on that. One name in the code would keep them one. Read in round 128, and left: that round changed no code of the mod. [128]
- A thread of its own for the log: when a session's last line counts lines over 50 ms on the game's thread although the log has left the game's folder. The first session with a scene counted none over 1 ms, with the log in the local app data folder; from round 126 on it lies under Documents. The design that was weighed is in round 124's record. [124, 126]
- A count of long frames in a scene, in the log. Without it nobody can say how often the game itself stands still for a quarter second, and so what a held line of the log adds to that. [124]
- The settings file is read and written on the game's thread at each change: Ctrl plus M took 223 ms once as the beacon went off, and 23 ms in the session before. It lies in the game's folder. When such a line comes again, a write off the game's thread, one at a time and the newest last, would take it away. [134]
- A test that failed once. One commit of round 113 failed one test when it was built and tested by itself. It passed in 17 more runs of that commit and in 9 of the next. The tool had kept no output, so the test is not known. `tools/dev/check-each-commit.py` now names the tests that fail and keeps each run's output: when it happens again, read the name there before anything else. [113]
- It happened again, once, in the check before a push of round 146: `Moving_a_voice_and_playing_on_a_free_one_take_no_memory`, in `tests/BannerlordAccess.Tests/Audio/OpenAlMotionTests.cs`, at a commit that changed a document only. 4528 bytes for a thousand moves, where the test allows fewer than 256. The same commit passed when it ran again. Ruled out by measuring: that the runtime counts a thread's memory wrongly while other threads collect, and that other sound devices opened beside it take part. The cause is not known. [146]
- Not checked: an error of the sound library at some of the moves would take memory, since its line for the log is made at each one, also where it is written once. Since round 146 the test's failure says what the device logged. [146]
