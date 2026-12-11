# What awaits a test in the game

Everything here is built and passes the offline tests, but has not had its first check in the game. Nothing counts as verified by silence: an item leaves this list when the owner confirms it or a log shows it, and the round's record says so. What the manual describes and this list does not name has been confirmed in the game.

The list is ordered by where you are in the game, so that one sitting in one place clears what can be cleared there. Each item has a short name you can say, such as "S4". The number in brackets is the round that built it; its record under `docs/history` has the details.

## Sound files that await your ear

None at the moment. New ones go into `dist\sound-auditions\listen next`, with `questions.txt` beside them. That folder is in the working folder only, never in git.

## Anywhere, and at the main menu

- **A2.** On the options screen, under Sound, set "Sound rendering" to the mod's own head model. Restart the game and press F11. Expect: "binaural with the mod's own head model". Log: a "Sound rendering:" line at startup names it. [111]
- **A3.** The hearing quiz again, with the tick or the knock chosen in its Sound row. Optional. [106]
- **A4.** On the campaign start screen's advanced options, Period on a group's name, such as Modifiers. Expect the game's summary of what that group changes now. Then Escape: back to choosing a start. [88, 129]
- **A7.** A new campaign, at the appearance stage of character creation. Expect Body to start with "Gender". Change it to female: Hair then has no "Beard style". [117]
- **A8.** At the main menu, open the hearing quiz with Ctrl plus Shift plus F11. Expect: the same keys close it. Shift plus F11 alone says nothing. [120]
- **A9.** On the options screen, under Sound, the four rows from "Hostile in a sweep" to "Things in a sweep". Expect to hear each sound as you choose it. [121]
- **A10.** To tell me: does the one line `shell:Personal\Mount and Blade II Bannerlord\BannerlordAccess\Logs`, typed after Windows plus R, open the log's folder. [126]
- **A12.** A new campaign, at the last stage of character creation, the campaign options. Period on Ironman Mode: its description ends "This option cannot be changed later". Escape goes back to the stage before. [133]

## The campaign map

- **M13.** At the closest view, one tap of PageDown. Expect the height with one decimal, such as "Camera height 0.2 percent.", and never "0 percent". [130]
- **M10.** An encounter on the map. Expect its menu to start straight with its description, without the word "Menu". [94]

## A town or village menu

- **T3.** A town's settlement panel, Slash from the menu. A person with a quest names it, as in "quest available: Army of Poachers". Space on a number: "No action here." [117]
- **T4.** A village's settlement panel. Expect its name, then "Militia", then "Hearth" with its number. [117]
- **T5.** On the panel, Space on a lord's party. Expect its name and lines, then its first action, as in "Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7". Up reads the lines again; a greyed-out Talk to Party Leader says the game's reason. Leave the popup once by an action, once by Slash and once by Escape. Log: each ends in "Portrait popup closed, open balance 0.", never in "Clearing a stuck portrait time lock". [118]
- **T8.** A trade: Left and Right on the Filter row. Expect the game's order, "Everything, Weapons, Shields and ranged, Armors, Mounts, Miscellaneous", and under Armors the helmets, capes and body armor, as the screen shows them. [130]
- **T9.** A trade: take the last one of an item with Right, or give your last one with Left. Expect its line with "stock 0" or "you have 0". Then Left and Right do nothing, Space says "Nothing focused", and Down reads the row that took its place. The item now stands on the other side. [130]

## In the smithy

The first visit heard what reading alone can show: the three tabs, the pieces, an order, the smiths. What is left needs materials. Charcoal comes first: it is refined from hardwood, two for one, and smelting and forging both take it. The manual's section "The smithy" describes it all.

- **W1.** Switch tabs with the game's own Q and E, also while a window is open. Expect each tab once, as in "Smelt tab, 1 of 3. Select an item to smelt"; under a window, once the window is closed. [122]
- **W2.** With the materials for the weapon, so that the Forge row is not disabled: Enter on a blade and on a number. Expect "Left and Right change the piece." and "No action here.", and that nothing is forged. [122]
- **W3.** Hold Left or Right on a size row, such as "Blade size: 100 percent". To tell me: does a held key lag. [122]
- **W4.** On the Blade row, Period. Expect the blade's own numbers, as the mouse would show them. [122]
- **W5.** Forge once with Space on the last row and once with Shift plus Enter. Expect the hammer, then "Weapon Crafted!" with the weapon and what its quality changed. Enter: "Now: One Handed Sword, stamina 78%". Where it was forged from the last row, a second Enter opens the weapon types and forges nothing. [122]
- **W10.** In the window with the finished weapon: H, Space on the "Name:" row, two letters, then the rest of a name, Enter. Expect an empty field, the game's reason after the first letter, then "Name: " and the new name, with the window still open. Log: "The key that opened the text field typed into it; that is taken out." [122]
- **W6.** Smelt tab, with charcoal: Space on a weapon, End, Space. Expect "Smelt: Rusty Falchion, you have 2", then "Rusty Falchion smelted, 1 left. Charcoal 8, stamina 60%". After the last one of a kind the row says "No item selected". U locks a weapon, and the game then asks before it smelts it. [122]
- **W7.** Refine tab: Space on "1 Charcoal from 2 Hardwood", then Shift plus Enter. Expect "Refined." with what you have now. [122]
- **W8.** With an order taken, Space on the order's own row lists them all. Forge the order and hand it over. Expect the client's verdict and the price, then "Now:" with the next work. [122]

## Walking in a scene

- **S3.** On the options screen, under Scenes, set "Arrow turn, one press" to 30 degrees and "Arrow turn, held" to 120. Turn with Left and Right. [111]
- **S4.** With the head model on (A2), walk with the path beacon. To tell me: is a path a little to one side easier to tell from straight ahead than before. [111]
- **S5.** Two horses or two chairs side by side, in the Apostrophe list. Expect each to say where it is: "Rouncey, Mount, left, 79 degrees, 1 meter, 1 of 2". [98]
- **S6.** Walk to a person with M until "Reached", then press F. Expect: the talk starts at once. [98]
- **S7.** Someone greeting. Expect: "greeting someone". [98]
- **S8.** Someone waiting at a spot reads "standing"; someone on the way into a seat "sitting down"; a seat that is not a chair is named, as in "sitting on a log". [95]
- **S9.** F at a busy person from behind. Expect: "Tavern Keeper is busy, cooking. Come around to face them.", with "busy" said once. [94]
- **S10.** Look at someone who sits or works and whom you are not facing. Expect ", busy" after the name. In the Apostrophe list: "Tavern Keeper, busy, come around to face them". [92]
- **S11.** Look at an item. Expect the game's own prompt, such as "Bodkin Arrows, 23 of 30, Fill" or "Hunting Bow, Equip, Hold F Select Item to Replace". F on an item the game refuses: the game's reason, or "not available". Log: a "Focus prompt for" line shows the game's raw prompt for the item. [92]
- **S12.** Escape in a conversation, then "Return to the Game". Expect: "Conversation", and the talk carries on. [94]
- **S13.** Enter on "Return to the Game" in the pause menu, also the pause menu that appears when the game window loses focus. Expect: the event log does not open by itself. [96]
- **S14.** A weapon with two uses in hand (a javelin, a throwing axe, a long sword): X. Expect: "One Handed Polearm mode.", and X again "Javelin mode.". With a one-use weapon: "No other mode." A short press of U does the same. Log: "Weapon mode changed" marks each change; an X press without that line means the game refused the switch. [96]
- **S16.** Choose a chair with Apostrophe, walk away, press F. Expect: "Chair is no longer in reach." [87]
- **S17.** F beside a seat someone sits on. Expect: "The seat is taken." A seat someone is walking to reads ", reserved". [79]
- **S18.** Stand where a door and a person are both near the middle of your view. Expect: their two names are not spoken in turns over and over. [79]
- **S19.** A town's barber: talk, and pay for a haircut. Expect the appearance screen with Hair alone, and its buttons without "Randomize All" and "Reset All". [117]
- **S24.** Whenever your character stops on the way to something: press M once on that spot before you go around. Expect nothing new to hear. Log: a "Way to" line from there, with the way as today and the way for your body's width. The first stop, at a town's gate, is in the log of round 136; more decide it. [121, 136]
- **S25.** The tutorial's training field, the Friendly and the Hostile lists. Expect each trainer by its training: "Melee trainer", "Ranged trainer", "Mounted trainer", "Rookie trainer" and "Veteran trainer". The Melee trainer is under Hostile, the Ranged and the Mounted trainer under Friendly; the Rookie and the Veteran trainer move between the two as their training goes. "Reached" and M name them the same way. [134]

## In a tavern, at the board

- **B1.** A board with two dimensions (Tablut, Seega, Bagh Chal). Expect ", edge" at the border on both axes. [78]
- **B2.** Period reads the whole board, and Home reads "Board game. Your Turn." [78, 116]
- **B3.** A game with dice: Enter rolls. [78]
- **B4.** Konane: the opening where a pawn is removed, marked "removable". [78]
- **B5.** A capture is still spoken, though a plain move is said only once. [94]
- **B6.** Seega or Bagh Chal, while you place your pawns. Expect squares that read "place here", as before. Log: no warning that a board has no "RemovablePawns". [116]
- **B7.** Puluc, the game with dice, then Slash. Expect after the turn "Dice, not rolled", then "Roll Dice". Space on it rolls; the rows then read the number, as in "Dice 4", and "Roll Dice, disabled". [117]
- **B8.** Slash, then Down from "How to Play". Expect each page of the rules as a row of its own, its title and number first, as in "Movement, 1 of 2", then its text; then "Forfeit". Space on How to Play: the game's name. [119]

## On a horse

- **H1.** Stop short of a horse on purpose. Expect in the Apostrophe list: "Rouncey, too far to mount, come to its side", and on F: "Rouncey is too far to mount, 1.8 meters. Come to its side." If you hear this while you stand at the horse's side, tell me where: the spot beside it may be blocked. [97]
- **H2.** Comma on a horse turns you to its body, not its feet. [97]
- **H3.** While riding and moving, Apostrophe. Expect: "stop to dismount". [95]
- **H4.** Look at a horse. Expect the game's own prompt, such as "Rouncey, Mount"; for a horse the game will not let you ride, its reason, such as "Riding Skill Not Adequate To Mount". [92]

## A fight

- **F1.** A bracket press on an enemy on a horse, and on one that runs away. Expect "mounted" in the first line and "fleeing" in the second. [105]
- **F2.** In a battle with archers and a captain, Backspace. Expect a card for each formation, with "ammunition" on the archers' card and "captain" with a name. [111]
- **F5.** In a battle, Ctrl plus O without opening the panel. Expect "Battle orders.", the cards and the order groups. [111]
- **F6.** The troop transfer from the Toggle group: Left and Right on the amount, Space on a formation, then the two buttons. [111]
- **F11.** In a battle where you stand in a formation of your troops, select it with its digit. Expect "Commanding:" with the same number as its card, which leaves you out. A formation that holds only you is not named. [134]
- **F12.** Give Charge, then Follow Me. To tell me: is the line of Charge heard once, as the one of Follow Me is? Log: for Charge the game's line is spoken a few milliseconds before the mod's. [134]
- **F7.** With the "Combat Log" row of the event log on: expect every hit you deal or take spoken with its damage. [96]
- **F8.** Enter on Ready on the deployment screen. Expect: the event log does not open by itself. [96]
- **F9.** On the deployment screen: the hint at the end of each row; Ctrl plus Space adds hero troops or removes a captain; Period on a row; Ctrl plus Period on a hero opens their page. [70]
- **F10.** On the deployment screen, give a second formation the same troop type, then Left and Right on the share rows. Expect steps of five, and Space saying "Locked." or "Unlocked.". A locked share keeps its value while the other one moves. [70]

## Screens you reach from the map

- **P1.** Clan screen, Right on a family member. Expect a panel with Talk, Recall, Show on map, Change name, traits and skills. [90]
- **P2.** Clan screen, Right on a fief, a workshop, an alley, a supporter group. Expect each one's panel. [90]
- **P3.** Clan screen, a party's panel: Space on a switch, such as "Allow raiding villages: on"; Left, Right and Space on the wage limit. [90]
- **P4.** Clan screen, a fief's governor button. Expect its candidates. [90]
- **P6.** Clan screen, Space on a family member who is not selected. Expect: the talk goes to that person. [88]
- **P7.** Character sheet. Expect a skill's details to say "Governed by Vigor". [89]
- **P8.** H on the character sheet steps between its headings. On the party screen H lands on the first entry of each roster. [95]
- **P9.** Party screen, Ctrl plus Space on a troop. Expect: the whole stack moves. Log: a "Space pressed: ctrl=" line says whether the game saw the Control key. [86]
- **P10.** Party screen, Ctrl plus Period on a prisoner. Expect the troop's page, or a spoken reason why not. Log: an "Encyclopedia link" line names the cause when no page opens. [87]
- **P11.** A troop's encyclopedia page. Expect rows "Upgrades to" and "Upgrades from"; Enter opens them. [87]
- **P13.** An encyclopedia page's bookmark row; a list entry that reads ", bookmarked". [68]
- **P15.** Character sheet: spend a point, then press R. Expect: the point stays spent, as R is not the game's reset. [116]
- **P16.** The quest journal, J on the map. Expect no time on a quest whose screen row shows none. [117]
- **P17.** Clan screen, a town's or a castle's panel. Expect each stat's change in brackets, as in "Loyalty: 54 (-1)". [117]
- **P18.** The appearance screen, V on the map: Space on Reset. Expect it to ask first, with Yes and No. [117]
- **P19.** The appearance screen, V on the map, the Hair category. Expect its color first, then the styles, and no "Flip Hair". [117]
- **P20.** Clan screen, L on the map. A town or castle with a governor names the governor on its row, as in "Galend, Governor: Ira, +310". [117]
- **P23.** Clan screen, Right on a town or castle. Expect: its stats, its profit, the notables, the members and Send members, the villages, then "Governor:" with a name or "No Governor", and the governor button last. [117]
- **P24.** Clan screen, Right on a workshop. Expect "Manage Workshop" right after its name. After the warehouse rows: "Inputs: Grain, warehouse 12", and the outputs the same way. [117]
- **P25.** Clan screen, Right on a supporter group. Expect its title first, as in "Influential Supporters (2)". [117]
- **P28.** On the map, Escape, then Campaign Options. Right on a difficulty row: its new value, then "Difficulty Presets: Custom" where the rows no longer fit a preset. Space switches Auto Allocate Clan Member Perks. Period reads a row's description. Space on Reset Tutorial: the game's question, with Yes and No. Close and open again: the changes stay. [133]

## What needs something special first

Those items have a file of their own, `docs/FIELD-TESTS-SPECIAL.md`: a kingdom, a tournament, a siege, a release and the like.

## Still being watched for in the logs

These need no test of their own. They are looked for whenever a log is read.

- Any warning or error line. A clean session has none, and each one names what failed.
- A folder of the user's own or a sound device named in a line: run `tools/log-privacy.ps1` over each log. [127]
- A sweep that was answered in words alone, or dropped ("Sweep dropped: the game stood still in the middle of it."). For the first, search for "without sounds": it stands in three lines, "Sweep without sounds: ..." twice and "Sweep of ... without sounds: ..." once. [111]
- An order's line spoken twice. For Move, Charge and Engage the game's line comes first, a few milliseconds before the mod's (F12). For any other order the two would differ by a letter. [111, 134]
- A "Path beacon:" line right after a bracket press with no tracking line before it. [109]
- The sound output taking seconds to open ("opened in N ms" in the thousands). It did six times: eleven seconds, three, four, four, two, and three and a half. The line names what each step took. The fourth time 3689 of 4071 ms were the step that opens the device, which has also opened in under a second; the fifth time 2181 of 2365 ms went into loading the library; the sixth time 2602 of 3523 ms went into making and writing the library's settings and ear data in the game's folder. [110, 119, 124, 126, 129, 130, 136]
- A minute of beacon course reads above a millisecond each on a short route, or a single read far above 18 ms. [109]
- On a horse, a spoken direction and a "Path beacon:" line that disagree by more than a few degrees. [109]
- A "Way to" line that ends in "none": it names which of the game's answers left no way. Seen three times one to two meters from a fighter at an arena's edge, before the line could say. [129]
- A "Slow key press:" line: the mod's work in the frame that key went down took more than 8 milliseconds, there. Each such line is a fact for the open question of a cache of the game's members. [115]
- A gap of a quarter second on the game's thread. The log's last line, "Log lines this session:", counts the lines that kept the game's thread over 1, 8, 50 and 200 ms: any over 50 speaks for a thread of the log's own. The first two sessions with a scene had none over 1 ms. "Slow log line:" names the part and the thread. [108, 121, 124, 126]
- "Horse turn ended" always as "not finished": the engine would not be taking the held turn. [107]
- "Sound device paused" more than rarely while the game runs smoothly: the watchdog's limit would be too tight. [107]
- A spoken "Warning:" in the sound check's ready line, or "The sound library says" in the log: the sound output did not read back as asked. [102]
- "damaged line" in the sound output's line: the sound library wrote its own log from two threads at once. How often in the game, and whether its rendering was then left unconfirmed. [131]
- A companion read under "Neutral", or a townsman under "Friendly". [106]
- "Reached" for a person followed by "too far to talk to", or for a horse followed by "Nothing to interact." [97, 98]
- A screen announced twice in a row when it comes back ("Screen back in charge" right after a restore). [94]
- In the attack timing log: an attack by a rider. Field battles, a hideout and a thrown stone have been seen. [105, 134]
- "has no property or field": a name the game no longer has. [88]
- "Cleared a stuck game popup." more than rarely: a new writer of the time lock. [59]

Expected, and no fault: the game's layers that hold no rows are logged as unregistered, "No descriptor for". In a scene, the parts of the battle display, such as the crosshair, the kill feed and the walk-mode control; on the map its bar, nameplates and trackers; anywhere the tooltips and hints; at the start the game's version and its video. One session of round 134 had 27 such kinds in 164 lines. [96, 134]
