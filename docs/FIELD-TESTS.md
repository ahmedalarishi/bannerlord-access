# What awaits a test in the game

Everything here is built and passes the offline tests, but has not had its first check in the game. Nothing counts as verified by silence: an item leaves this list when the owner confirms it or a log shows it, and the round's record says so. What the manual describes and this list does not name has been confirmed in the game.

The list is ordered by where you are in the game, so that one sitting in one place clears what can be cleared there. Each item has a short name you can say, such as "S4". The number in brackets is the round that built it; its record under `docs/history` has the details.

## Sound files that await your ear

In `dist\sound-auditions\listen next`, with `questions.txt` beside them. That folder is in the working folder only, never in git: a fresh clone does not have these files.

- **E1.** "1 a sweep, from left to right". [111]
- **E2.** "2 a sweep, ahead and behind". [111]
- **E3.** "3 a sweep, near and far". [111]
- **E4.** "4 a sweep of twelve". [111]

## Anywhere, and at the main menu

- **A1.** Ctrl plus F11 opens the mod's options, Shift plus F11 the hearing quiz. The two keys changed places. [111]
- **A2.** On the options screen, under Sound, set "Sound rendering" to the mod's own head model. Restart the game and press F11. Expect: "binaural with the mod's own head model". Log: a "Sound rendering:" line at startup names it. [111]
- **A3.** The hearing quiz again, with the tick or the knock chosen in its Sound row. Optional. [106]
- **A4.** Sandbox from the main menu opens the campaign start screen. Space on a start, then Enter. On the advanced options: Left and Right, Space on Fast Mode and on the seed, Period on an option and on a group's name, Escape back a stage. [88]
- **A5.** Type a name with the letter h in it: a save name, a clan name, the encyclopedia search. Expect: the letter echoed, and nothing else spoken. [95]
- **A6.** Saved Games. Expect each campaign by its heading alone, such as "Campaign 1". Right on it: each save reads its hero after its name, as in "saveauto2, Polmarc, Level: 11, Day: 38". [117]
- **A7.** A new campaign, at the appearance stage of character creation. Expect Body to start with "Gender". Change it to female: Hair then has no "Beard style". [117]

## The campaign map

- **M1.** Pan the camera with W A S D and stop. Expect one short line, such as "Plain, east, about 2 hours away." [85]
- **M2.** Period on a forest or river point. Expect the terrain's travel penalty and the nearest settlement. [85]
- **M3.** Period with the camera on your party. Expect the speed breakdown: "Party Speed. Base: ... Total: ...". [85]
- **M4.** Shift plus G on a panned point. Expect: "Traveling there, about N hours away.", the camera goes back to your party, and the party moves once time runs. [86]
- **M5.** Shift plus G with the camera on your party. Expect: "Holding position." [86]
- **M6.** Shift plus G on open sea. Expect: "Cannot travel there." [85]
- **M7.** PageUp and PageDown, tapped and held. Expect: "Camera height N percent.", "Closest view.", "Farthest view." Zoomed out, W A S D pans faster. [85]
- **M8.** F2. Expect the party line to end with a speed, such as "Speed 4.3". [85]
- **M9.** Dismiss a story notice with Enter. Expect: the event log does not open by itself afterwards. Log: no "Overlay session opened: 'Event log'" line right after the notice is dismissed. [96]
- **M10.** An encounter on the map. Expect its menu to start straight with its description, without the word "Menu". [94]
- **M11.** A tutorial hint that was spoken once. Expect: it is not repeated after you open and close another screen. Log: "Overlay 'Hint' stayed quiet" marks each repeat that was held back. [89]

## A town or village menu

- **T1.** Walk through the tavern and come back to the town menu. Expect: the menu's title is spoken. [94]
- **T2.** Enter on a town menu opens the event log; Space is what chooses there. [96]
- **T3.** A town's settlement panel, Slash from the menu. Expect the town's name first, then the numbers as the screen shows them left to right, each change in brackets, as in "Loyalty 54 (-1)". A person with a quest names it, as in "quest available: Army of Poachers". The parties come last, under "Parties", as in "Caravan of Ector, 23". Space on a number: "No action here." Ctrl plus Period on a lord's party: its leader's page. [117]
- **T4.** A village's settlement panel. Expect its name, then "Militia", then "Hearth" with its number. [117]

## Walking in a scene

- **S1.** The sweep: press Slash. Expect one ping for each thing of the first category, from left to right, then after a short pause the ones behind you, then a line such as "Points of interest: 5 targets, 2 of them behind you." Switch the category with Shift plus a bracket and sweep again. To tell me: were the sounds where the brackets then said the things are; is five a second too fast; is the pause before the ones behind you clear. [111]
- **S2.** The sweep with the path beacon on: track a door, then press Slash. Expect: the ticks stop for the sweep and come back when its line is said. Log: no "Path beacon:" line between the "Sweep of" line and the sweep's spoken line. [111]
- **S3.** On the options screen, under Scenes, set "Arrow turn, one press" to 30 degrees and "Arrow turn, held" to 120. Turn with Left and Right. [111]
- **S4.** With the head model on (A2), walk with the path beacon. To tell me: is a path a little to one side easier to tell from straight ahead than before. [111]
- **S5.** Two horses or two chairs side by side, in the Apostrophe list. Expect each to say where it is: "Rouncey, Mount, left, 79 degrees, 1 meter, 1 of 2". [98]
- **S6.** Walk to a person with M until "Reached", then press F. Expect: the talk starts at once. [98]
- **S7.** A smith at work. Expect: "smithing". Someone greeting: "greeting someone". [98]
- **S8.** Someone waiting at a spot reads "standing"; someone on the way into a seat "sitting down"; a seat that is not a chair is named, as in "sitting on a log". [95]
- **S9.** F at a busy person from behind. Expect: "Tavern Keeper is busy, cooking. Come around to face them.", with "busy" said once. [94]
- **S10.** Look at someone who sits or works and whom you are not facing. Expect ", busy" after the name. In the Apostrophe list: "Tavern Keeper, busy, come around to face them". [92]
- **S11.** Look at an item. Expect the game's own prompt, such as "Bodkin Arrows, 23 of 30, Fill" or "Hunting Bow, Equip, Hold F Select Item to Replace". F on an item the game refuses: the game's reason, or "not available". Log: a "Focus prompt for" line shows the game's raw prompt for the item. [92]
- **S12.** Escape in a conversation, then "Return to the Game". Expect: "Conversation", and the talk carries on. [94]
- **S13.** Enter on "Return to the Game" in the pause menu, also the pause menu that appears when the game window loses focus. Expect: the event log does not open by itself. [96]
- **S14.** A weapon with two uses in hand (a javelin, a throwing axe, a long sword): X. Expect: "One Handed Polearm mode.", and X again "Javelin mode.". With a one-use weapon: "No other mode." A short press of U does the same. Log: "Weapon mode changed" marks each change; an X press without that line means the game refused the switch. [96]
- **S15.** Choose a door with Apostrophe and press F. Expect: you go through it. [87]
- **S16.** Choose a chair with Apostrophe, walk away, press F. Expect: "Chair is no longer in reach." [87]
- **S17.** F beside a seat someone sits on. Expect: "The seat is taken." A seat someone is walking to reads ", reserved". [79]
- **S18.** Stand where a door and a person are both near the middle of your view. Expect: their two names are not spoken in turns over and over. [79]
- **S19.** A town's barber: talk, and pay for a haircut. Expect the appearance screen with Hair alone, and its buttons without "Randomize All" and "Reset All". [117]

## In a tavern, at the board

- **B1.** A board with two dimensions (Tablut, Seega, Bagh Chal). Expect ", edge" at the border on both axes. [78]
- **B2.** Period reads the whole board, and Home reads "Board game. Your Turn." Slash, then the first row: the turn, the game, the opponent and the bet, as in "Your Turn. Tablut against Sarkan, bet 50 denars". [78, 116]
- **B3.** A game with dice: Enter rolls. [78]
- **B4.** Konane: the opening where a pawn is removed, marked "removable". [78]
- **B5.** A capture is still spoken, though a plain move is said only once. [94]
- **B6.** Seega or Bagh Chal, while you place your pawns. Expect squares that read "place here", as before. Log: no warning that a board has no "RemovablePawns". [116]

## On a horse

- **H1.** Stop short of a horse on purpose. Expect in the Apostrophe list: "Rouncey, too far to mount, come to its side", and on F: "Rouncey is too far to mount, 1.8 meters. Come to its side." If you hear this while you stand at the horse's side, tell me where: the spot beside it may be blocked. [97]
- **H2.** Comma on a horse turns you to its body, not its feet. [97]
- **H3.** While riding and moving, Apostrophe. Expect: "stop to dismount". [95]
- **H4.** Look at a horse. Expect the game's own prompt, such as "Rouncey, Mount"; for a horse the game will not let you ride, its reason, such as "Riding Skill Not Adequate To Mount". [92]
- **H5.** In first person, on a horse, press M and wait for "Horse on course.". Log: the line "After the horse's turn the view was N degrees off the path" should for the first time show a number that is not zero. [108]

## A fight

- **F1.** The first bracket press in a fight. Expect: it lands on the nearest enemy, under "Hostile". In an arena the spectators are "Neutral" and the fighters "Hostile". An enemy on a horse reads "mounted", one running away "fleeing". [105]
- **F2.** In a battle, Backspace. Expect: "Orders open", a card for each formation (its number, troops by kind, morale, ammunition, captain), then the order groups with their keys. [111]
- **F3.** Open an order group. Expect marks for what the selected formations are doing, such as "Charge, active". [111]
- **F4.** Give an order. Expect it in the game's own line, such as "Infantry, Archers: Charge". [111]
- **F5.** Backspace again without an order. Expect: "Orders closed." Ctrl plus O reads the cards at any time. [111]
- **F6.** The troop transfer from the Toggle group. Expect a screen "Transfer troops": the amount on Left and Right, each formation on Space, the two buttons. [111]
- **F7.** With the "Combat Log" row of the event log on: expect every hit you deal or take spoken with its damage. [96]
- **F8.** Enter on Ready on the deployment screen. Expect: the event log does not open by itself. [96]
- **F9.** On the deployment screen: the hint at the end of each row; Ctrl plus Space adds hero troops or removes a captain; Period on a row; Ctrl plus Period on a hero opens their page. [70]
- **F10.** On the deployment screen, give a second formation the same troop type, then Left and Right on the share rows. Expect steps of five, and Space saying "Locked." or "Unlocked.". A locked share keeps its value while the other one moves. [70]

## Screens you reach from the map

- **P1.** Clan screen, Right on a family member. Expect a panel with Talk, Recall, Show on map, Change name, traits and skills. [90]
- **P2.** Clan screen, Right on a fief, a workshop, an alley, a supporter group. Expect each one's panel. [90]
- **P3.** Clan screen, a party's panel: Space on a switch, such as "Allow raiding villages: on"; Left, Right and Space on the wage limit. [90]
- **P4.** Clan screen, a fief's governor button. Expect its candidates. [90]
- **P5.** Clan screen, Space on your own party or your own name. Expect: "No action here." [89]
- **P6.** Clan screen, Space on a family member who is not selected. Expect: the talk goes to that person. [88]
- **P7.** Character sheet. Expect the role row to read "Surgeon" with no colon after it, and a skill's details to say "Governed by Vigor". [89]
- **P8.** H on the character sheet steps between its headings. On the party screen H lands on the first entry of each roster. [95]
- **P9.** Party screen, Ctrl plus Space on a troop. Expect: the whole stack moves. Log: a "Space pressed: ctrl=" line says whether the game saw the Control key. [86]
- **P10.** Party screen, Ctrl plus Period on a prisoner. Expect the troop's page, or a spoken reason why not. Log: an "Encyclopedia link" line names the cause when no page opens. [87]
- **P11.** A troop's encyclopedia page. Expect rows "Upgrades to" and "Upgrades from"; Enter opens them. [87]
- **P12.** Encyclopedia facts. Expect one colon, as in "Culture: Khuzait". [89]
- **P13.** An encyclopedia page's bookmark row; a list entry that reads ", bookmarked". [68]
- **P14.** The appearance screen, V on the map: any slider. Expect one colon after its name, as in "Nose Width: 40 percent, medium". Log: the slider's line has one colon. [116]
- **P15.** Character sheet: the keys end "Enter saves and closes, Escape cancels." Spend a point, then press R. Expect: the point stays spent, as R is not the game's reset. [116]
- **P16.** The quest journal, J on the map. Expect an old quest to end "succeeded" or "failed", and no time on a quest whose screen row shows none. Right on a quest with a task: its entry ends with the task and its progress, as in "Poachers defeated 2/5". [117]
- **P17.** Clan screen, a town's or a castle's panel. Expect each stat's change in brackets, as in "Loyalty: 54 (-1)". [117]
- **P18.** The appearance screen, V on the map. Expect it to open with "Character Customization". At the end of a category: "Randomize", "Randomize All", "Reset", "Reset All", "Undo", "Redo", "Change Clothing". Space on Reset asks first, with Yes and No. [117]
- **P19.** The appearance screen, V on the map, each category. Expect: Body starts with "Skin Color", without Gender, and its Voice comes before the sliders; Face starts with "Skin Type"; Eyes with "Eyebrow Type"; Mouth with "Teeth Type"; Hair with its color, then the styles; the last category reads "Markings, 7 of 7", then its color and its styles. No "Flip Hair" anywhere. [117]

## What needs something special first

- **X1.** A tournament: the lobby. Join, bet, skip, leave; it speaks again each round. [61]
- **X2.** A kingdom: the kingdom screen and its election popup, never heard yet. Expect a clan to read "Clan Tier: 4, influence 610, members 7, fiefs 2", in that order; a fief its prosperity and defenders; the Policies tab to start on "Active Policies"; an army "450 men, 4 parties, Near Pravend, cohesion 80"; a kingdom at peace its agreements, such as "Trade Agreement: Expires in 12 days."; and a greyed-out button, Leave Kingdom among them, the game's reason. [116]
- **X14.** A kingdom: army management, never heard yet. Expect the first row "Strength: ..., Total Cost: ... / ...", with your influence after the slash; a party that cannot join to say why. While you lead an army: "Cohesion: N, +10, costs N influence", and Space raises it by 10. With only your party in a new army, the keys end "You need more than 1 party to create an army". Your own party reads unavailable, with no reason. [116]
- **X3.** A second party, or a free party slot: the "Change leader" and "Create New Party" popups saying "Done." or "Canceled." Log: "closed after Confirmed" or "closed after Canceled" says which key closed the popup. [91]
- **X4.** A companion who leads a party: Space on that party changes that party's leader. [88]
- **X5.** A hideout assault: the Manage Troops popup. The crew count, Right, Left and Space on a stack, the locked row, Clear Selection, and Enter, with the reason when it is refused. [86]
- **X6.** A Trade perk that colours prices: the words "cheap here", "sells at a profit" and their like on trade rows. [86]
- **X7.** A barter: Shift with Left and Right moves gold by a hundred. [66]
- **X15.** A village being raided or looted: its settlement panel's first row says the state beside the name, as in "Ulbas (Looted)". [117]
- **X16.** A crime rating with a town's faction: its settlement panel's last number reads "Criminal Rating" with its change. [117]
- **X13.** A barter: the keys end "Enter proposes the deal, Escape calls it off." Put something on the table, then press R. Expect: it stays on the table. [116]
- **X8.** A published release: the setup program downloaded alone, "Install or repair the mod", "Check for updates". If an antivirus holds a file, it says "The download was interrupted. Trying again." [95]
- **X9.** Your own Steam: the setup program's button that makes Steam's Play start the game with the mod. [80]
- **X10.** A travel event on the map: while it is up, press N. Expect: if the encyclopedia opens over it, the encyclopedia has the keys, and the event has them again when it closes. [88]
- **X11.** If the game ever shuts down unexpectedly: at its next start it asks about safe mode, in a Windows dialog named "Safe Mode". To tell me: is the dialog read to you, and does N answer it. The manual's troubleshooting section says so without that having been tried with a screen reader. [113]
- **X12.** A garrison of your own, while the game locks your actions, as while you are a prisoner: the clan screen, the garrison's panel. Expect the "Auto Recruitment" row to say "disabled" with the game's reason. On "Current Limit", Left and Right say the reason and the limit stays. [116]

## Still being watched for in the logs

These need no test of their own. They are looked for whenever a log is read.

- Any warning or error line. A clean session has none, and each one names what failed.
- A sweep that was answered in words alone, or dropped ("Sweep dropped: the game stood still in the middle of it."). For the first, search for "without sounds": it stands in three lines, "Sweep without sounds: ..." twice and "Sweep of '...' without sounds: ..." once. [111]
- "Order executed" spoken twice in a row for one order: the mod's line and the game's would then differ by a letter. [111]
- A "Path beacon:" line right after a bracket press with no tracking line before it. [109]
- The sound output taking seconds to open ("opened in N ms" in the thousands). It did once. [110]
- A minute of beacon course reads above a millisecond each on a short route, or a single read far above 18 ms. [109]
- On a horse, a spoken direction and a "Path beacon:" line that disagree by more than a few degrees. [109]
- A "Slow key press:" line: the mod's work in the frame that key went down took more than 8 milliseconds, there. Each such line is a fact for the open question of a cache of the game's members. [115]
- A gap of a quarter second between two log lines of one key press. Seen once; if it comes again, the log's own write is timed. [108]
- "Horse turn ended" always as "not finished": the engine would not be taking the held turn. [107]
- "Sound device paused" more than rarely while the game runs smoothly: the watchdog's limit would be too tight. [107]
- A spoken "Warning:" in the sound check's ready line, or "The sound library says" in the log: the sound output did not read back as asked. [102]
- A companion read under "Neutral", or a townsman under "Friendly". [106]
- "Reached" for a person followed by "too far to talk to", or for a horse followed by "Nothing to interact." [97, 98]
- A screen announced twice in a row when it comes back ("Screen back in charge" right after a restore). [94]
- In the attack timing log: a rider, a battle with formations, a ranged attack. The attacker's target has only been seen in arena fights. [105]
- "has no property or field": a name the game no longer has. [88]
- "Cleared a stuck game popup." more than rarely: a new writer of the time lock. [59]

Expected, and no fault: in every scene two of the game's screens are logged as unregistered, the weapon wheel and the walk-mode control. [96]
