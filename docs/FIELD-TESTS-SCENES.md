# What awaits a test in a scene

The part of `docs/FIELD-TESTS.md` for the places you walk in: a town, a tavern and the board there, a horse, a fight. The same rules hold: an item leaves when the owner confirms it or a log shows it, and the number in brackets is the round that built it.

## Walking in a scene

- **S4.** With the head model on (A2), walk with the path beacon. To tell me: is a path a little to one side easier to tell from straight ahead than before. [111]
- **S7.** Someone greeting. Expect: "greeting someone". [98]
- **S8.** Someone waiting at a spot reads "standing"; someone on the way into a seat "sitting down"; a seat that is not a chair is named, as in "sitting on a log". [95]
- **S10.** Someone who sits or works and whom you are not facing, in the Apostrophe list. Expect: "Tavern Keeper, busy, come around to face them". The look at such a person, "Ransom Broker, busy", and F from behind them are in round 158's log. [92]
- **S11.** Look at an item. Expect the game's own prompt, such as "Bodkin Arrows, 23 of 30, Fill" or "Hunting Bow, Equip, Hold F Select Item to Replace". F on an item the game refuses: the game's reason, or "not available". Log: a "Focus prompt for" line shows the game's raw prompt for the item. [92]
- **S12.** Escape in a conversation, then "Return to the Game". Expect: "Conversation", and the talk carries on. [94]
- **S13.** Enter on "Return to the Game" in the pause menu, also the pause menu that appears when the game window loses focus. Expect: the event log does not open by itself. [96]
- **S14.** A weapon with two uses in hand (a javelin, a throwing axe, a long sword): X. Expect: "One Handed Polearm mode.", and X again "Javelin mode.". A short press of U does the same. Log: "Weapon mode changed" marks each change; an X press without that line means the game refused the switch. "No other mode.", with a one-use weapon, is in round 149's log. [96]
- **S16.** Choose a chair with Apostrophe, walk away, press F. Expect: "Chair is no longer in reach." [87]
- **S17.** A seat someone is walking to. Expect ", reserved" after its name. "The seat is taken.", on F beside a seat someone sits on, is in round 158's log. [79]
- **S18.** Stand where a door and a person are both near the middle of your view. Expect: their two names are not spoken in turns over and over. [79]
- **S19.** A town's barber: talk, and pay for a haircut. Expect the appearance screen with Hair alone, and its buttons without "Randomize All" and "Reset All". [117]
- **S24.** Whenever your character stops on the way to something: press M once on that spot before you go around. Expect nothing new to hear. Log: a "Way to" line from there, with the way as today and the way for your body's width. The first stop, at a town's gate, is in the log of round 136, a second, on the way to a person, in round 154's; more decide it. [121, 136]
- **S28.** With pulses on, press Slash. Expect the pulses to rest, and to come back afterwards one after another and not all at once. Since round 145 a sweep's first sound waits for a short quiet after the last pulse. To tell me: is the sweep's first sound clear? That pulses rest in a conversation and come back is in round 147's log. [144, 145]
- **S29.** With pulses on, track a target with the path beacon on. To tell me: can the tick still be followed among the people? Round 145's log shows a target tracked among pulses in a tavern; how it was to the ear is still to tell. [144, 145]
- **S35.** With pulses on, switch "Things in pulses" on, in a town or a tavern. Expect doors, seats, items and horses to ping once in a second and a half each, as the people do, however near they are; nearer is higher and louder. Period on the row explains it. To tell me: is that calm enough to leave on. [149]
- **S36.** In any scene, take a shield after your weapon. Expect the weapon not named again, and "Hands empty." only when the hand stays empty. Log: one "Spoke" line for each. A weapon named once as it comes into your hand, and the line about the keys only once a talk that the scene begins with is over, are in round 154's log. [149]
- **S37.** Over the edge of the area, stay out once: the last five seconds are counted, and the game takes you out. To tell me: does the way back lead in, and does the count get in the way of an answer you asked for? The warning, "You are leaving the area! 10 seconds. Back: behind you to the right, 1 meter", and "Back inside." are confirmed, in a siege. Log: "Outside the area at", once a second. [149, 156]
- **S39.** A town's center: Right bracket through the people, from anywhere. Expect the notables and the smith among them by name. A dungeon's prisoners, named from its door, are confirmed. Log: the names in the "Spoke" lines of the bracket presses. [156]
- **S40.** In a scene, Ctrl plus O. Expect the objectives and hints as before; the game's taunt wheel no longer opens with it, and a plain O still opens it. Log: the line with "Kept from it:" names O. [155]
- **S41.** In a scene, a barter with someone, such as a lord in a town's keep: Escape. Expect the barter called off and the talk back, and no pause menu. Escape once more, in the talk itself, opens the pause menu as before. Then the same with the mod's options opened over the barter: Escape closes only them. Log: no "Screen narration attached: 'Pause menu'" while the barter is open. [155]
- **P46.** A barter with things to give, in a scene or on the map. Expect an item with its quality, as the inventory has it: "Masterwork Spatha". Period on it: its stats; on gold "No details." Ctrl plus Period on a prisoner or a fief: its page, and Escape back to the same row. [158]
- **P47.** A barter: Enter on the gold. Expect "Dialog. Denars, 1 of 43125 to offer." Type 500, Enter: "Barter", "Denars, 500 of 43125 to offer", and no offer made. Space offers it. Enter there again, then Escape: the amount and the barter stay, and no pause menu comes. A letter: "Digits only." Once in a scene, once on the map. Log: "Enter on 'Barter' row:". [158]
- **P57.** A barter in which you want something: the first row. Expect "Offer appeal: 94 percent, they would not accept", and nothing after it. Put gold on the table, then on its row Right with Ctrl or Shift held: as soon as they would, "5000 of 9000 to offer, they would accept". Left the same way until they no longer do: "they would not accept". Space on a thing that settles it: "Offered Sumpter Horse. They would accept." [164, 165]
- **P58.** A barter: "Auto Offer", the second row. Put on the table what you want from them, then Space there. Expect what the game added of yours, by name, and how it stands: "Offered 5001 Denars. They would accept." It can add prisoners and fiefs too. To tell me: is every thing named. Escape calls it all off. [164]
- **P59.** A barter that they would not accept: Enter on any row but gold. Expect "Confirm, disabled", and nothing agreed. [164]
- **P67.** A barter with several things of yours: Ctrl plus Space on the heading of your items, or on one of them. Expect all of them on the table, with the whole of each stack: "Offered 3 Sumpter Horse, 12 Grain." and how it stands. Pressed again, nothing comes back. On gold: "No second action here." Escape calls it all off. [165]
- **P48.** In a scene, G with a weapon in hand whose name has a quality in the inventory, such as "Masterwork Spatha". Expect "Dropped Masterwork Spatha.", the same name among the items of the bracket list, and with F "Picked up Masterwork Spatha." [158]
- **S38.** A weapon rack, such as the training field's: F to take a weapon. Expect no "Hands empty." while you use the rack; a weapon you drop still says it. [150]
- **S31.** In an arena, before you join a practice round: the bracket lists, and Slash. Expect the fighters under Neutral, with the coo; under Friendly only your own people; and no spectator anywhere: not in a list, not in a sweep, not in pulses. Then join a round: the fighters are under Hostile, with the growl. Log: a sweep's line counts its targets, "N of M targets"; in round 145's log M was 263 in an arena, and it should be far fewer now. [145]
- **S32.** With pulses on, at the moment a practice round begins. Expect each fighter near you to growl right away, the nearer the faster, and not only a second or two later. [145]
- **S33.** With pulses on, in a crowd of more than four; in a town "Neutral in pulses" has to be on for it. Four sound at the most: the nearest of each kind first, then the nearest of all. To tell me: is four right in the game, as it was in the sound file? In round 149's log it was never more. [145]
- **S26.** The keys of a scene that the logs of rounds 135 and 147 do not show. Beside a chair, with nothing in focus: F, a movement key, F again; expect to sit, "You are sitting. F stands you up.", and to stand. Ctrl plus M twice: the beacon off, then on. CapsLock twice: walking, then running. Shift plus Equals after a bracket press: the tracked target again. Log: "Sitting via F on" with the seat. [135]
- **S34.** With "Start in first person" on, right after the game's start: load a game and begin a talk from the clan screen. Expect nothing about the brackets there. Then go into a tavern. Expect "First person view.", as in any session's first scene. Log: "Mission behavior attached. The scene is there for one talk." [147]

## In a tavern, at the board

- **B1.** A board with two dimensions (Tablut, Seega, Bagh Chal). Expect ", edge" at the border on both axes. [78]
- **B2.** Period reads the whole board. Home's line, "Board game. Your Turn", is in round 144's log. [78, 116, 144]
- **B11.** Space on a row that is only there to be heard. Expect "No action here.": on the turn at a board game, on the prize and on a fighter in a tournament's lobby, on a champion of the arena's leaderboard, on an entry of a quest's log, on a fact in the encyclopedia. On a slider or a selector of the game's options: "Left and Right change it." On a campaign of the saved games: "Right opens its saves." [162]
- **B3.** A game with dice: Enter rolls. [78]
- **B4.** Konane: the opening where a pawn is removed, marked "removable". [78]
- **B5.** A capture is still spoken, though a plain move is said only once. [94]
- **B6.** Seega or Bagh Chal, while you place your pawns. Expect squares that read "place here", as before. Log: no warning that a board has no "RemovablePawns". [116]
- **B7.** Puluc, the game with dice, then Slash. Expect after the turn "Dice, not rolled", then "Roll Dice". Space on it rolls; the rows then read the number, as in "Dice 4", and "Roll Dice, disabled". [117]
- **B10.** Puluc, after a roll, with a pawn of yours still beside the track. Read from the game's code, the mod offers it no square: "place here" stands only in a placing stage, and Puluc has none. To tell me: can such a pawn be brought onto the track, and what does Space say on the square the game would let it go to. [142]

## On a horse

- **H2.** Comma on a horse turns you to its body, not its feet. [97]
- **H4.** Look at a horse the game will not let you ride. Expect its reason, such as "Riding Skill Not Adequate To Mount". The prompt "Rouncey, Mount" is in round 149's log. [92]

## A fight

- **F17.** The combat mode by hand. In a tavern or a town, Ctrl plus Tilde, the key above Tab, with the left Ctrl and with the right one. Expect "Combat mode on.", and J opens nothing; the same keys again, "Combat mode off.", and J opens your quests. In an arena's round the same keys switch it off; the next round switches it on by itself. In round 148's build the left Ctrl did nothing: the engine hides that press, and the mod now reads it another way. [148, 149]
- **F23.** In a battle, the formation you stand in yourself: Ctrl plus O, or the digit that selects it. Expect the number on its card, with you in it. With four soldiers beside you that is "Commanding: Infantry 5." [149]
- **F24.** The tutorial's battles, in a new campaign. Expect no word of a deployment screen at their start. On a deployment screen, a formation of one soldier: "1 troop". "Battle deployment." as that screen comes up is in round 154's log. [150]
- **F25.** In a battle, F1 with no formation chosen: the order panel's first set. Expect its list whole, and "Commanding" with the formations after it, not over it. [150]
- **F26.** On the deployment screen, Space on a captain's row, or on Auto-Deploy, so that a hero comes back among those to assign. Expect the cursor to stay on the row you were on, where it stood on the hero before. [152]
- **F27.** A battle you deploy for: Ready. Expect "Battle orders.", the cards and "None selected." heard whole, then "Combat mode on.", and no "No formation selected." over them. Before, that line cut them off. The lines in that order, without it, are in round 156's log; whether they are heard whole is for the ear. [154]
- **F28.** On the Controls tab, give the game's "View Orders" another key, and "Select Group 1" another. In a battle, Ctrl plus O. Expect your View Orders key where it said Backspace, "Each formation's key selects it." where it said "Digits select formations.", and your Select Group 1 key at the head of your first formation's card. Your View Orders key opens the panel. Put both back afterwards. [156]
- **F20.** With the game closed, add the line CombatMode=false to settings.txt in the mod's folder, then start a fight. Expect J to swing and the game's "Can't access" line with it, as before round 148. Ctrl plus Tilde: "Combat mode is switched off in settings.txt." The Scenes tab of the mod's options has no "Combat mode" row. Take the line out again afterwards. Log: "The combat mode is switched off (CombatMode in settings.txt)." near the start. [148, 153]
- **F1.** A bracket press on an enemy on a horse, and on one that runs away. Expect "mounted" in the first line and "fleeing" in the second. [105]
- **F2.** In a battle with archers and a captain, Backspace. Expect a card for each formation, with "ammunition" on the archers' card and "captain" with a name. [111]
- **F5.** In a battle, Ctrl plus O without opening the panel. Expect "Battle orders.", the cards and the order groups. [111]
- **F6.** The troop transfer from the Toggle group: Left and Right on the amount, Space on a formation, then the two buttons. [111]
- **F29.** The troop transfer from the Toggle group, with no formation chosen yet: Enter. Expect "Accept, disabled: Choose a formation to send them to first". [164]
- **F12.** Give Charge, then Follow Me. To tell me: is the line of Charge heard once, as the one of Follow Me is? Log: for Charge the game's line is spoken a few milliseconds before the mod's. [134]
- **F13.** A battle with your own troops, with pulses on. Expect the growl from each enemy near you, the nearer the faster, and the chime from your own people at the calm pace. To tell me: does it get in the way of speech? The growl in an arena's practice was confirmed in round 145; both kinds counted in a battle, in round 154's log. [144, 145]
- **F7.** With the "Combat Log" row of the event log on: expect every hit you deal or take spoken with its damage. [96]
- **F9.** On the deployment screen: Ctrl plus Space adds hero troops or removes a captain; Period on a row; Ctrl plus Period on a hero opens their page. The hint at the end of each row is in round 154's log. [70]
- **F10.** On the deployment screen, give a second formation the same troop type, then Left and Right on the share rows. Expect steps of five, and Space saying "Locked." or "Unlocked.". A locked share keeps its value while the other one moves. [70]
