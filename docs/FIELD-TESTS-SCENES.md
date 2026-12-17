# What awaits a test in a scene

The part of `docs/FIELD-TESTS.md` for the places you walk in: a town, a tavern and the board there, a horse, a fight. The same rules hold: an item leaves when the owner confirms it or a log shows it, and the number in brackets is the round that built it.

## Walking in a scene

- **S3.** On the options screen, on the Scenes tab, set "Arrow turn, one press" to 30 degrees and "Arrow turn, held" to 120. Turn with Left and Right. [111]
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
- **S27.** In a town or a tavern, with "Pulses", "Friendly in pulses" and "Neutral in pulses" on. Expect each person there once in 2 seconds, all at exactly the same pace, each beginning at a moment of their own; nearer is higher and louder, and not faster. To tell me: does 2 seconds suit, or should it be 1.5 or 1, which the row of A15 lets you try; and can you still tell who is near? In round 147's log, with the pace of round 146, four people sounded about every 2.06 seconds each. [144, 145, 146, 147]
- **S28.** With pulses on, press Slash. Expect the pulses to rest, and to come back afterwards one after another and not all at once. Since round 145 a sweep's first sound waits for a short quiet after the last pulse. To tell me: is the sweep's first sound clear? That pulses rest in a conversation and come back is in round 147's log. [144, 145]
- **S29.** With pulses on, track a target with the path beacon on. To tell me: can the tick still be followed among the people? Round 145's log shows a target tracked among pulses in a tavern; how it was to the ear is still to tell. [144, 145]
- **S30.** With pulses on, switch "Things in pulses" on. Expect: doors, seats, items and horses ping, the nearer the faster. Log: "Pulses for things: on." Switching "Neutral in pulses" off was confirmed in round 145. [144, 145]
- **S31.** In an arena, before you join a practice round: the bracket lists, and Slash. Expect the fighters under Neutral, with the coo; under Friendly only your own people; and no spectator anywhere: not in a list, not in a sweep, not in pulses. Then join a round: the fighters are under Hostile, with the growl. Log: a sweep's line counts its targets, "N of M targets"; in round 145's log M was 263 in an arena, and it should be far fewer now. [145]
- **S32.** With pulses on, at the moment a practice round begins. Expect each fighter near you to growl right away, the nearer the faster, and not up to two seconds later. [145]
- **S33.** With pulses on, in a crowd of more than four; in a town "Neutral in pulses" has to be on for it. Expect four to sound at the most: the nearest of each kind first, then the nearest of all. To tell me: is four right in the game, as it was in the sound file? Log: "at the most 4 things at once" in the line that begins "Pulses in", and never more. [145]
- **S26.** The keys of a scene that the logs of rounds 135 and 147 do not show. Beside a chair, with nothing in focus: F, a movement key, F again; expect to sit, "You are sitting. F stands you up.", and to stand. Ctrl plus M twice: the beacon off, then on. CapsLock twice: walking, then running. Shift plus Equals after a bracket press: the tracked target again. Log: "Sitting via F on" with the seat. [135]
- **S34.** With "Start in first person" on, right after the game's start: load a game and begin a talk from the clan screen. Expect nothing about the brackets there. Then go into a tavern. Expect "First person view.", as in any session's first scene. Log: "Mission behavior attached. The scene is there for one talk." [147]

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

- **F16.** The combat mode by itself, quickest in an arena's practice round. Expect "Combat mode on." as the round begins, and "Combat mode off." once the talk with the arena's master after it is over. A round begun out of that talk brings no new word. In the round J, L, I, K and H fight, P picks up, B takes the next weapon, and no "Can't access ... right now!" comes. Before the round and after the talk J opens your quests and swings nothing. Log: at the scene's end "What the game asked of its keys, in a scene:", with the keys that were kept from the game. [148]
- **F17.** The combat mode by hand. In a tavern or a town, Ctrl plus Tilde, the key above Tab. Expect "Combat mode on.", and J opens nothing; the same keys again, "Combat mode off.", and J opens your quests. To tell me: does anything else answer to Ctrl plus Tilde, such as a window or a line you did not expect? In an arena's round the same keys switch it off; the next round switches it on by itself, also when you begin it out of the talk with the arena's master. [148]
- **F18.** A battle with your own troops. Expect no word about the combat mode while you deploy, and "Combat mode on." as the battle begins. [148]
- **F19.** After a fall in a battle: J, or another key of the fight. Expect "You are down. The battle continues." [148]
- **F20.** In a fight, Ctrl plus F11, Scenes tab, "Combat mode" to off, then close the screen. Expect J to swing and the game's "Can't access" line with it, as before this round. Ctrl plus Tilde: "Combat mode is switched off in the mod's options." Switch it on again: "Combat mode on." once the screen is closed. [148]
- **F1.** A bracket press on an enemy on a horse, and on one that runs away. Expect "mounted" in the first line and "fleeing" in the second. [105]
- **F2.** In a battle with archers and a captain, Backspace. Expect a card for each formation, with "ammunition" on the archers' card and "captain" with a name. [111]
- **F5.** In a battle, Ctrl plus O without opening the panel. Expect "Battle orders.", the cards and the order groups. [111]
- **F6.** The troop transfer from the Toggle group: Left and Right on the amount, Space on a formation, then the two buttons. [111]
- **F11.** In a battle where you stand in a formation of your troops, select it with its digit. Expect "Commanding:" with the same number as its card, which leaves you out. A formation that holds only you is not named. [134]
- **F12.** Give Charge, then Follow Me. To tell me: is the line of Charge heard once, as the one of Follow Me is? Log: for Charge the game's line is spoken a few milliseconds before the mod's. [134]
- **F13.** A battle with your own troops, with pulses on. Expect the growl from each enemy near you, the nearer the faster, and the chime from your own people at the calm pace. To tell me: does it get in the way of speech? The growl in an arena's practice was confirmed in round 145. Log: the line that begins "Pulses in" counts "hostile" and "friendly". [144, 145]
- **F7.** With the "Combat Log" row of the event log on: expect every hit you deal or take spoken with its damage. [96]
- **F8.** Enter on Ready on the deployment screen. Expect: the event log does not open by itself. [96]
- **F9.** On the deployment screen: the hint at the end of each row; Ctrl plus Space adds hero troops or removes a captain; Period on a row; Ctrl plus Period on a hero opens their page. [70]
- **F10.** On the deployment screen, give a second formation the same troop type, then Left and Right on the share rows. Expect steps of five, and Space saying "Locked." or "Unlocked.". A locked share keeps its value while the other one moves. [70]
