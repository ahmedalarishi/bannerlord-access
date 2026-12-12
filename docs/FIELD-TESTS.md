# What awaits a test in the game

Everything here is built and passes the offline tests, but has not had its first check in the game. Nothing counts as verified by silence: an item leaves this list when the owner confirms it or a log shows it, and the round's record says so. What the manual describes and this list does not name has been confirmed in the game.

The list is ordered by where you are in the game, so that one sitting in one place clears what can be cleared there. Each item has a short name you can say, such as "S4". The number in brackets is the round that built it; its record under `docs/history` has the details.

## Sound files that await your ear

In `dist\sound-auditions\listen next`, with `questions.txt` beside them. They are pulses, played by the mod's own code without the game. That folder is in the working folder only, never in git.

- **E10.** "1 a pulse comes closer". To tell me: is the pace beside you right for someone who stays next to you, or too fast? [144]
- **E11.** "2 pulses of four people". To tell me: in each of the three, before the voice said it, did you hear whether an enemy was there, and where? [144]
- **E12.** "3 a crowd of pulses". To tell me: up to how many people do you still hear each one, and where they stand: two, four, six, or not even two? [144]
- **E13.** "4 pulses with the path beacon". To tell me: can you still follow the beacon's tick among the people? [144]
- **E14.** "5 pulses and a sweep". To tell me: is it clear that the pulses rest while the sweep plays, and come back afterwards? [144]

## Anywhere, and at the main menu

- **A2.** On the options screen, under Sound, set "Sound rendering" to the mod's own head model. Restart the game and press F11. Expect: "binaural with the mod's own head model". Log: a "Sound rendering:" line at startup names it. [111]
- **A3.** The hearing quiz again, with the tick or the knock chosen in its Sound row. Optional. [106]
- **A8.** At the main menu, open the hearing quiz with Ctrl plus Shift plus F11. Expect: the same keys close it. Shift plus F11 alone says nothing. [120]
- **A9.** On the options screen, under Sound, the four rows from "Hostile in a sweep" to "Things in a sweep". Expect to hear each sound as you choose it. [121]
- **A13.** On the options screen, under Sound: "Pulses" and the four rows below it. Expect "Pulses: off" at first, the three kinds of people "on" and "Things in pulses: off"; Period explains each. Switch "Pulses" on, leave it on, and start the game again: expect pulses in the first scene without touching the options. Log: "Option changed on the options screen: Pulses=true." and "Pulses on (from the options)."; at the next start "Pulses are on (Pulses in settings.txt)." [144]
- **A10.** To tell me: does the one line `shell:Personal\Mount and Blade II Bannerlord\BannerlordAccess\Logs`, typed after Windows plus R, open the log's folder. [126]

## The campaign map

- **M13.** At the closest view, one tap of PageDown. Expect the height with one decimal, such as "Camera height 0.2 percent.", and never "0 percent". [130]
- **M10.** An encounter on the map. Expect its menu to start straight with its description, without the word "Menu". [94]

## A town or village menu

- **T3.** A town's settlement panel, Slash from the menu. A person with a quest names it, as in "quest available: Army of Poachers". Space on a number: "No action here." [117]
- **T4.** A village's settlement panel. Expect its name, then "Militia", then "Hearth" with its number. [117]
- **T5.** On the panel, Space on a lord's party. Expect its name and lines, then its first action, as in "Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7". Up reads the lines again; a greyed-out Talk to Party Leader says the game's reason. Leave the popup once by an action, once by Slash and once by Escape. Log: each ends in "Portrait popup closed, open balance 0.", never in "Clearing a stuck portrait time lock". [118]
- **T8.** A trade: the Armors filter. Expect under it the helmets, capes and body armor, as the screen shows them. Left and Right on the Filter row, in the game's order, are in round 138's log. [130, 138]
- **T9.** A trade: take the last one of an item with Right, or give your last one with Left, then press Left, Right and Space on its place, and Down. Expect Left and Right to do nothing, Space to say "Nothing focused", and Down to read the row that took its place. Its line with "you have 0", and the item on the other side, are in round 138's log, from the inventory with its discard pile. [130, 138]
- **T10.** A trade, since round 137 moved Period's reading behind a seam: Period on a trade good, such as grain, once you have seen other markets; and U on an item of yours with the Equipment set row on civilian. Expect after the stats "Trade rumors:" and the game's lines, where it has any; and "Equipped" with the item's name, or that it "cannot go in the civilian set". [137, 138]

## In the smithy

The first visit heard what reading alone can show: the three tabs, the pieces, an order, the smiths. What is left needs materials. Charcoal comes first: it is refined from hardwood, two for one, and smelting and forging both take it. The manual's section "The smithy" describes it all.

- **W1.** While a window is open, such as the finished weapon's, switch tabs with the game's own Q and E. Expect the new tab once, after the window is closed, as in "Smelt tab, 1 of 3. Select an item to smelt". Outside a window, every switch in round 141's log said one tab once. [122, 141]
- **W2.** With the materials for the weapon, so that the Forge row is not disabled: Enter on a blade and on a number. Expect "Left and Right change the piece." and "No action here.", and that nothing is forged. [122]
- **W3.** Hold Left or Right on a size row, such as "Blade size: 100 percent". To tell me: does a held key lag. [122]
- **W4.** Period on the Blade row, and on a weapon of the Smelt tab. Expect the blade's own numbers, and the weapon's, as the mouse would show them. Since round 139 both come through a seam that has not run in the game yet. [122, 139]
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
- **S27.** With "Pulses" on (A13), walk among people in a town or a tavern. Expect: each person near you repeats their sound from where they stand, and nearer is faster, higher and louder. To tell me: can you tell where people are, and is it too much to listen to? Log: a line that begins "Pulses in" and then gives the seconds it counts, with the sounds kind by kind, and two lines with what the reads of the scene cost. One such set for each stretch in which they ran, a minute at the most. [144]
- **S28.** With pulses on: start a conversation, open a menu, press Slash. Expect no pulse each time, and the sounds back by themselves afterwards, one after another and not all at once. [144]
- **S29.** With pulses on, track a target with the path beacon on. To tell me: can the tick still be followed among the people? [144]
- **S30.** With pulses on, switch "Neutral in pulses" off, then "Things in pulses" on. Expect: townsfolk fall silent; doors, seats, items and horses ping. Log: "Pulses for neutral: off." and "Pulses for things: on." [144]
- **S26.** The keys of a scene that the log of round 135's check does not show. Beside a chair, with nothing in focus: F, a movement key, F again; expect to sit, "You are sitting. F stands you up.", and to stand. Ctrl plus M twice: the beacon off, then on. CapsLock twice: walking, then running. Ctrl plus an arrow: "View leveled." Apostrophe: the next thing within reach. Shift plus Equals after a bracket press: the tracked target again. Log: "Sitting via F on" with the seat. [135]

## In a tavern, at the board

- **B1.** A board with two dimensions (Tablut, Seega, Bagh Chal). Expect ", edge" at the border on both axes. [78]
- **B2.** Period reads the whole board. Home's line, "Board game. Your Turn", is in round 144's log. [78, 116, 144]
- **B3.** A game with dice: Enter rolls. [78]
- **B4.** Konane: the opening where a pawn is removed, marked "removable". [78]
- **B5.** A capture is still spoken, though a plain move is said only once. [94]
- **B6.** Seega or Bagh Chal, while you place your pawns. Expect squares that read "place here", as before. Log: no warning that a board has no "RemovablePawns". [116]
- **B7.** Puluc, the game with dice, then Slash. Expect after the turn "Dice, not rolled", then "Roll Dice". Space on it rolls; the rows then read the number, as in "Dice 4", and "Roll Dice, disabled". [117]
- **B10.** Puluc, after a roll, with a pawn of yours still beside the track. Read from the game's code, the mod offers it no square: "place here" stands only in a placing stage, and Puluc has none. To tell me: can such a pawn be brought onto the track, and what does Space say on the square the game would let it go to. [142]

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
- **F13.** A fight with pulses on. Expect the growl from each enemy near you and the chime from your own people. To tell me: does it help to know where the enemies are, and does it get in the way of speech? Log: the line that begins "Pulses in" counts the sounds kind by kind, "hostile" and "friendly" among them. [144]
- **F7.** With the "Combat Log" row of the event log on: expect every hit you deal or take spoken with its damage. [96]
- **F8.** Enter on Ready on the deployment screen. Expect: the event log does not open by itself. [96]
- **F9.** On the deployment screen: the hint at the end of each row; Ctrl plus Space adds hero troops or removes a captain; Period on a row; Ctrl plus Period on a hero opens their page. [70]
- **F10.** On the deployment screen, give a second formation the same troop type, then Left and Right on the share rows. Expect steps of five, and Space saying "Locked." or "Unlocked.". A locked share keeps its value while the other one moves. [70]

## Screens you reach from the map

- **P1.** Clan screen, Right on a family member. Expect a panel with Talk, Recall, Show on map, Change name, traits and skills. [90]
- **P3.** Clan screen, a party's panel: Space on a switch, such as "Allow raiding villages: on"; Left, Right and Space on the wage limit. [90]
- **P6.** Clan screen, Space on a family member who is not selected. Expect: the talk goes to that person. [88]
- **P8.** On the party screen, H lands on the first entry of each roster. On the character sheet, H between its headings is in round 141's log. [95, 141]
- **P9.** Party screen, Ctrl plus Space on a troop. Expect: the whole stack moves. Log: a "Space pressed: ctrl=" line says whether the game saw the Control key. [86]
- **P10.** Party screen, Ctrl plus Period on a prisoner. Expect the troop's page, or a spoken reason why not. Log: an "Encyclopedia link" line names the cause when no page opens. [87]
- **P11.** A troop's encyclopedia page. Expect rows "Upgrades to" and "Upgrades from"; Enter opens them. [87]
- **P13.** An encyclopedia page's bookmark row; a list entry that reads ", bookmarked". [68]
- **P15.** Character sheet: spend a point, then press R. Expect: the point stays spent, as R is not the game's reset. [116]
- **P29.** Character sheet, the row below the hero. Expect the level beside the hero's name, the one F4 and the saved game name, then the bar's numbers, as in "Level: 5, XP 18592/19650". Before round 141 it said the next level. [141]
- **P16.** The quest journal, J on the map. Expect no time on a quest whose screen row shows none. [117]
- **P18.** The appearance screen, V on the map: Space on Reset. Expect it to ask first, with Yes and No. [117]
- **P19.** The appearance screen, V on the map, the Hair category. Expect its color first, then the styles, and no "Flip Hair". [117]
- **P28.** On the map, Escape, then Campaign Options. Right on a difficulty row: its new value, then "Difficulty Presets: Custom" where the rows no longer fit a preset. Space switches Auto Allocate Clan Member Perks. Period reads a row's description. Space on Reset Tutorial: the game's question, with Yes and No. Close and open again: the changes stay. [133]

## What needs something special first

Those items have a file of their own, `docs/FIELD-TESTS-SPECIAL.md`: a new campaign, a kingdom, a fief or a workshop of your clan's, a tournament, a siege, a release and the like. Its last heading is what every log is read for.
