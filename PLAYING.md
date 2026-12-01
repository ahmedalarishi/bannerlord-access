# Bannerlord Access: Player Guide

A screen-reader accessibility mod for Mount and Blade II: Bannerlord on Windows (Steam). It speaks through NVDA, JAWS, and other screen readers via Tolk, with a Windows SAPI voice as the fallback when no screen reader is running.

This guide covers everything the mod can do today and how to play with it. The project is in active development, and the playable surface is already wide: menus and options, full character creation including complete appearance customization with named colors, the campaign map with keyboard travel (towns, villages, parties, hideouts, and your quests' own targets), direct party steering, and a lookup that speaks the terrain as you pan the camera, with zoom and a keyboard map click, random travel events, conversations everywhere including party encounters and persuasion with its odds, settlement menus with a stats-and-people panel, full trading with buying, selling, filters, equipping, spoken item stats, price cues and trade rumors, bartering, recruitment, troop upgrades and prisoner recruitment on the party screen, the crew choice before a hideout assault, the save screens, the quest journal, the clan screen with management actions and party roles, the character sheet with perk choices, the kingdom screen with elections, the full encyclopedia with typed search and bookmarks, typing with echo in every text dialog, walking through towns and dungeons with turn-by-turn path guidance along the game's own walkable routes and quest markers as navigation targets, a chooser for what the F key acts on among the people, seats and doors around you, tavern board games, tournaments, the full training field, field battles with troop orders and a pre-battle deployment screen, personal melee and ranged combat on letters or the numpad, the battle scoreboard, automatic reading of the game's news banners and message log, the event log to read those messages back, a spoken mode when a weapon switches between its two uses, and a spoken "Loading." while the game loads. Which of these are still waiting for their first in-game check, and the remaining gaps, are listed at the end of this guide.

## Setup

Requirements:

- Mount and Blade II: Bannerlord v1.5.7 on Steam (the version the mod is built against since November 2026; this build no longer runs on v1.4.8 or earlier)
- The "Harmony Updated" mod from the Steam Workshop (item 3740878109). The original Harmony item only supports game versions up to 1.3.9, so use the updated one.
- NVDA running, or nothing: the mod falls back to a SAPI voice automatically.
- Other screen readers: only NVDA has been tested. The speech library the mod uses (Tolk) also reaches JAWS and ZoomText, by its own documentation. A screen reader it has no line to, such as ZDSR, System Access or Narrator, is not spoken through: with one of those running, the mod speaks with a Windows voice instead.

Installing with the setup program (experimental):

1. Download BannerlordAccess.Setup.exe and run it. It is a single file; the link is under "Starting up" on the project's front page. It is a small window of buttons: Tab moves between them, Enter presses one, and everything it says is spoken and kept in a message box you can Tab to and read. Windows may ask before running a program it does not know yet: choose "More info", then "Run anyway".
2. Press "Install or repair the mod". It finds your Steam copy of Bannerlord, downloads the mod, installs it, and keeps Harmony current. If the download is interrupted (an antivirus program may hold a new file for a moment), the program says "The download was interrupted. Trying again." and carries on by itself.
3. Press "Make Steam's Play button start the game with the mod". Steam reads that setting only when it starts, so the program asks, closes Steam by itself, makes the change, and starts Steam again, about half a minute, once. If you would rather keep Steam open, press "Copy the Steam setting to the clipboard" instead and paste it into Steam yourself: in your Library, right-click the game, Properties, General, Launch Options.
4. From then on, just press Play in Steam. You hear "Starting Bannerlord with Bannerlord Access." and the game starts. Nothing else to click. "Use the normal launcher again" in the setup program puts things back.
5. Press "Check for updates" any time. When a newer version exists, it says so and asks whether to install it, with Yes and No buttons. An update also brings the setup program itself up to date; the new one takes effect the next time it starts.
6. The "Enable Steam achievements" checkbox, off by default. The game turns Steam achievements off whenever an unofficial module is loaded, and this mod is one. Checking the box makes the mod skip that single check, so achievements work as in an unmodified game; cheat detection stays exactly as the game has it, so using cheats still disables them. This is not an official TaleWorlds feature, and turning it on is your own decision. The setting takes effect the next time the game starts; uncheck it and the game's normal rule returns. Since game version 1.5.7 the game also turns achievements off for a campaign started with the advanced starting options; the switch leaves that rule to the game.

Without an internet connection: the same release has the mod's package as a zip file. Unpack it, put BannerlordAccess.Setup.exe beside the unpacked Modules folder, and run it; "Install or repair the mod" then installs from there.

Installing from this repository instead:

1. Build and deploy: `powershell -ExecutionPolicy Bypass -File tools\deploy.ps1`
2. Launch: `powershell -ExecutionPolicy Bypass -File tools\run-bannerlord.ps1`

Both ways start the game directly with the mod enabled, completely bypassing the game's own launcher, which is not screen reader accessible.

At startup you should hear "Bannerlord Access ready." followed by "Main menu" once the menu appears. If you hear nothing, see Troubleshooting at the end. The game window is titled plainly "Mount and Blade II Bannerlord" while the mod runs; the game's own title adds a process number and file paths, which every player sees but which is a mouthful on every Alt plus Tab.

## Recommended game setting for combat

Set the game's block assist before fighting anything:

1. From the main menu or the pause menu, open Options.
2. Press Tab until you hear "Gameplay tab".
3. Press Down until you hear "Control Block Direction".
4. Press Right until you hear "Auto (Only in SP), 3 of 3".
5. Press Enter to save and close.

With this set, holding the block key automatically blocks in the direction of the incoming attack. It is an official single player assist and the mod's block key is built around it.

## Menus and screens

- Up and Down arrows: move through any list or menu. Each item speaks its name, position, and "disabled" when it cannot be used. When the game knows why an option is disabled, the reason is spoken too, for example "Attack, disabled: You are not strong enough to attack".
- The screen's own text (its title, question, or article) sits as a static line above the first item: pressing Up from the first item moves onto it and reads it, and Down returns to the items, starting at "1 of X". The text line itself is never counted or numbered.
- Home: jump straight to that text line from anywhere in the list and hear it again. End: jump to the last item.
- H: jump to the next heading. Shift plus H: the previous heading. Long screens are divided by headings, and a heading says so after its name: "Finances, heading", "Parties (2/3), heading". H moves from one to the next without walking through the rows between them, and Up and Down carry on from where it lands. At the last heading (or the first, going back) it says "No more headings." and stays put. The screens with headings are the clan screen and its panels (Finances, Members, Parties, Fiefs, Income and the parts under them; Traits, Skills and Roles inside a panel), the character sheet (Attributes, Skills, Character, Traits, and Perks inside a skill), the inventory (their goods, your items, Equipped), barter (each pool), the kingdom screen's lists, army management, the encounter panel (Attackers, Defenders), the deployment screen's hero pool, and the advanced options of the campaign start screen. On screens that name a part on its first entry instead of a separate heading, H stops on that first entry, which reads as it always did: each roster of the party screen ("Your troops: ..."), each team of a tournament, each formation of the deployment screen, each notable in the recruitment list, each part of an encyclopedia page ("Family: ..."), the active and the old quests in the journal, each group of the game's options, and in a settlement panel the first issue and the first person. On a screen with no headings H does nothing at all, so it never gets in the way of typing a name.
- "submenu" after an entry means the Right arrow opens another list from it, and Left comes back: "Polmarc's Party, 27 / 28, Near Galend, submenu". You hear it on the clan screen's members, parties, fiefs, workshops, alleys and supporter groups, on each quest in the journal (its log), on each campaign in the saved games list (its saves), and on each skill of the character sheet (its details and perks).
- Enter: activate the focused item. It acts as you let the key go, which is when the game itself reads Enter, so one press never does two things.
- Space: secondary activation, used where Enter belongs to the game (for example selecting a culture during character creation, or toggling a choice in a dialog with checkboxes).
- Escape: the game's own back or cancel.
- Ctrl plus Period: open the encyclopedia page of the focused person or troop,
  where one exists. It works on the arena leaderboard's champions, your clan's
  family and companions, troops and prisoners on the party screen, and the people
  listed in settlement panels; anywhere else it says "No encyclopedia entry here".
  This is the sighted "click the name" affordance made into a key.
- Ctrl plus Space, or U: the screen's alternate action on the focused item, where
  one exists. It equips or unequips on the inventory, upgrades or recruits on the
  party screen, and adds hero troops or removes a captain on the deployment
  screen. Use Ctrl plus Space on the deployment screen: inside missions U is the
  game's fleet key, and the game answers it with "Can't access fleet menu right
  now!".

Starting a Sandbox campaign: since game version 1.5.7, Sandbox on the main menu first opens the campaign start screen. See "Starting a Sandbox campaign" below.

Options screen: Tab and Shift plus Tab switch category tabs (Video, Audio, Gameplay and so on). Left and Right adjust the focused setting and speak the new value. Space toggles or presses the focused item. Enter saves and closes, Escape discards and closes.

Dialogs and popups read themselves out loud, including their buttons. A hint tells you which keys work, for example "Press Enter for Ok."

Conversations: "Conversation" is said once, when the conversation opens. Every line after that is read automatically as the dialog advances, starting with the speaker's name, for example "Game Host. Greetings, traveler." The first line also ends with the keys that apply to it. Browse answers with Up and Down, then press the answer's number (1 through 9) to choose it. Enter or Space is the game's own "continue" when there is nothing to choose; Up and Down on such a line read it again. Escape opens the game's pause menu over the conversation, which speaks and takes the keys like anywhere else; closing it returns you to the conversation where you left it.

Settlement and encounter menus open with the game's own title where the menu has one, then its description, then the keys, for example "Town Center. Galend is governed by Derthert. Up and down browse options, Space selects." The titled menus are Town Center, Keep, Dungeon, Backstreet (the tavern district), Arena, Village, Castle, a settlement's name outside its walls, and an army you are waiting in. Every other menu (an encounter, a siege, waiting, prisoners) has no title and starts straight with its description, for example "You have encountered a band of looters." The mod no longer says "Menu" in front. Moving to another menu reads the new one the same way; Home reads the title and description again. When you come back to a menu after something else was in charge (a screen you closed, or a walk through the tavern), it says its title, or its description when it has no title.

Persuasion: when you try to persuade someone, each argument reads with the same four numbers sighted players see next to it, for example "I can pay you well, success 45%, critical success 5%, failure 40%, critical failure 10%". The hint line says "Persuasion in progress" while an attempt is running, and after an argument it adds the game's verdict on it ("Ineffective!" and the like). Ordinary answers carry no numbers, so nothing changes outside persuasion.

## Typing text

Text dialogs (your family name after the hideout, save names) echo your typing: each character speaks as you type it, and Backspace speaks what you deleted. Space is announced as "space"; letters, digits, and punctuation speak by name. If the game rejects the current text, the reason is spoken once, for example "Name is too short". Up arrow re-reads the dialog including the full text so far. Enter confirms (the game only accepts it while the text is valid), Escape cancels.

## Starting a Sandbox campaign

Since game version 1.5.7, choosing Sandbox from the main menu opens the campaign start
screen before character creation. It reads "Campaign start" and offers two ways to
start: Default Start, the game's handcrafted starting state, and Advanced Starting
Options, which lets you tailor the start (the game warns that balance may be affected).

Neither start is chosen when the screen opens, so Enter does nothing at first. Browse
with Up and Down, press Space on the start you want, then press Enter: the default
start begins the game right away, the advanced one opens its option list. Escape
returns to the main menu.

The advanced options come in the game's own groups (General Options, Campaign
Scenario, Player Start, Modifiers), each group's name first, then its options. Each
option reads its name, its kind and its value, the way the Options screen does: "Fast
Mode, toggle, off", "Scenario, selector, None, 1 of 6", "Seed, number, 1234567".

- Left and Right: change the focused option. A selector also reads the chosen item's
  description, for example what a campaign scenario does.
- Space: switch a toggle, or pick a random world seed.
- Period: the option's description. On a group's name it reads the game's summary of
  what that group currently changes.
- Enter: start the game with your options. Escape: back to choosing a start.

Options that do not apply to your current choices are hidden or read as disabled,
exactly as the game shows them; picking a scenario, for example, reveals its faction
choices. The world seed can be randomized but not typed in yet.

## Campaign map

On the map, these status keys are always available:

- F1: date, time, and whether time is paused.
- F2: gold, influence, party size and wounded, party morale, and your party's speed (the number the map bar shows).
- F3: current location.
- F4: your character's level, attributes, and top skills. Also works during character creation.
- F5: the game's own quicksave, an instant save with no menu. It appears in
  Saved Games like any other save.
- Ctrl plus O: re-read current objectives and tutorial hints anywhere. The game hides
  a tutorial hint on every screen change and shows it again when you return; the mod
  speaks a hint once and stays quiet while the same hint comes back, until a different
  hint has been spoken. Ctrl plus O always reads the current one.

The game binds nothing to F1 through F4 on the map or in character creation; inside missions they are battle-order keys, and these status keys stay silent there.

A discovery worth knowing: on the campaign map, the arrow keys are the game's own
direct party steering. Holding an arrow drives your party in that direction (relative to
the camera) and time runs while you steer. It is a genuine way to move around, and it
pairs well with the bracket keys' compass bearings. Steering and destination travel
override each other: pressing G hands control back to a destination, and touching an
arrow takes it back to manual driving.

Travel by keyboard:

- Right and left brackets: cycle destinations, nearest first. Each announcement gives the name, compass direction, and travel time at your current speed, for example "Poros, southeast, about 2 hours away, 3 of 12." A settlement whose notables have work for you adds "quest available" (or "2 quests available"), the same information sighted players get from the question mark over its name. Once you accept a quest given there, it changes to "your quest here", and a settlement one of your quests merely points at adds "part of your quest". Villages carry these markers too; available work is simply rarer on a village than in a town, which gathers many notables.
- Shift plus a bracket: switch destination category. Categories are Towns, Castles, Villages, Parties, Hideouts, and Quest targets.
  - Parties are the mobile groups your party can currently see on the map (raiders, lords, caravans); traveling to one chases and engages it, which is how you hunt the tutorial's raider bands.
  - Hideouts are bandit hideouts the game has revealed to you. On screen a hideout is an unmarked cluster of rocks near a floating label that even sighted players struggle to find by hovering; here it is just a destination.
  - Quest targets are every objective your active quests are pointing at (settlements, people, parties), each read with its quest's name, for example "Radagos' Hideout, northeast, about 2 hours away, for Find the Hideout of Radagos' Gang". Toggling a quest's tracking with Space in the quest journal adds or removes its targets here. Tip: from Towns, Shift plus Left bracket reaches Quest targets in one press. A quest person who is nowhere on the map right now (not in any settlement or traveling party) is not listed, the same way the sighted map shows no marker for them; check the quest journal with J for what the quest wants instead.
- M: repeat the selected destination from your current position.
- G: travel to the selected destination. The game's own travel rules apply, and the announcement reminds you if time is paused (press Space to let time flow; 1, 2, 3 set the time speed). After some battles the game briefly force-marches your party away; G then says "Your party is not under your control right now" until the escape ends, usually after an in-game hour or two.
- Shift plus G: the map click, described under looking around the map below. On your own party it holds position ("Holding position."), on a spot you panned to it travels there.

Looking around the map:

Sighted players pan the map camera away from their party to study the land, and so can you, with the game's own keys. W, A, S and D pan the camera (hold Shift to pan faster), Q and E rotate it. Each time the camera comes to rest after a pan, the point under it is read in one short line, the way a destination is read: the terrain there, its direction from your party, and the travel time at your current speed, for example "Plain, east, about 2 hours away." Terrain words are the game's own: Plain, Steppe, Forest, Desert, Snow, Mountain, Swamp, Dune, Lake, River, Fording, Bridge, Beach, Cliff, Canyon, Water, Coastal Sea, Open Sea. Beyond the map's edge you hear "Off the map." While the camera follows your party, nothing is read, since it moves with every step.

- Period: the point's details. After the short line come the terrain's effect on travel (see below) and the nearest settlement from that point with its direction and travel time, for example "Forest, east, about 1 hour away. Slows travel by up to 30 percent. Nearest settlement: Poros, north, about 2 hours away." On your party ("Plain, your party is here") it reads your party's own speed breakdown instead, the same hover tooltip sighted players get on the map bar's speed number: the base speed, then every bonus and penalty by name (cavalry, cargo, wounded, forest, night, and so on), then the total.
- Shift plus G: the map click, on whatever the camera looks at. On a spot you panned to it travels there: "Traveling there, about 2 hours away." follows the same rules as G, the pause reminder and the game's own refusals ("Cannot travel there." for open sea without a ship or ground no party can cross, "Your party is in an encounter." during one), and afterwards the camera goes back to following your party, as it does after a sighted click. On your own party it is the click on your party, which the game treats as an order to stop: "Holding position." The game itself has no keyboard key for the click, so this one is the mod's.
- PageUp and PageDown: zoom in and out. A tap is one notch of the mouse wheel; holding the key keeps zooming. The result is read as a height between the closest and the farthest view the game allows ("Camera height 40 percent.", "Closest view.", "Farthest view."). Zoomed out, W A S D cover more ground per second; zoomed in, fine positioning is easier.
- Home: bring the camera back to your party, with the game's own camera move ("Camera back on your party.").

Terrain and travel speed: the game's speed rule (as of v1.5.7) slows a party in forest by 20 percent, crossing rivers, fords and bridges by 30 percent, and in desert or dunes by 10 percent; scouting perks and a matching culture reduce these, which is why the lookup says "up to". The lookup reads these numbers from the game itself, so they stay right when an update changes them. Snow on the ground costs nothing by itself, but snowy weather slows everyone by 12.5 percent, and night on land by 25 percent. Sighted players do not see a number for a distant spot either; they see their current speed on the map bar, which F2 reads, and its breakdown on hover, which Period reads on your party.

Settlement and encounter menus that open on the map are fully readable and navigable. When you arrive somewhere, the settlement menu opens and reads itself.

## Random events while traveling

Now and then the game interrupts travel with a small event popup: a sick traveler
begging for help, food spoiling in your stores, strange dreams, and similar moments.
Each plays its own short sound, announces itself ("Event", then its story), and
pauses time until you answer; there is no way to dismiss one without choosing.

Browse the choices with Up and Down; every choice reads its consequences with it,
in the order the event's outcome panel lists them, for example "Give them 100 denars.
Lose 100 denars. Gain 1 Mercy." Chances read the way the panel shows them: "Refuse.
One of the following happens: 70%: Nothing happens, 30%: Lose 5 health." The choice
you have selected says "selected" right after its name. Press Space to choose, then
Enter to confirm. The outcome lines ("You paid 100")
read automatically afterwards. An event keeps the keyboard even when it fires just
as you arrive somewhere and the settlement menu opens underneath — answer the
event first, and the menu takes over when it closes.

## Missions: moving through the 3D world

Missions are real-time 3D scenes: the training field, battles, towns. The mod gives you target-based navigation, and it is path-aware: the directions follow the same walkable routes the game's own characters use, around walls, buildings, and terrain, not just the straight line.

When a mission offers navigation targets you hear "Navigation available" with a key summary. The keys:

- Right bracket: select the next target, nearest first. When the route to it bends, the announcement gives the turn first and then the walking total, for example "Ranged Training, path: right, 40 degrees, 8 meters to the turn, 62 meters to go, 2 of 4." When the route is a straight shot, it sounds the classic way: "Ranged Training, slightly right, 12 degrees, 40 meters, 2 of 4." If no walkable route exists, it says "No walkable path found" after the straight-line reading.
- Left bracket: previous target.
- "Reached" means you can act: for a person it is said where the game would talk to them on F (within its two meters, or with only the facing missing), and for a horse where the game would let you mount. For a place or an item it is said within two meters.
- Shift plus right or left bracket: switch target category. Categories are Hostile (the people the game counts as your enemies right now, by name and nearest first: "Looter, slightly left, 12 degrees, 9 meters, 1 of 6", with "mounted" for a rider and "fleeing" for someone running away. It is the first category whenever anyone hostile is near, so the first bracket press of a fight lands on the nearest enemy. In an arena it holds the fighters and leaves the spectators to Neutral. The test is the game's own, asked afresh each time: a trainer is hostile only while you spar, a townsman only once a fight has started), Quest markers (people and doors in this scene carrying a quest icon, see below), Points of interest (training areas, racks, practice targets, town doors by destination, such as "Tavern, door"), Objects (chairs, benches and other seats you can use; the tavern board game's seat reads "Board game seat", a seat someone is sitting on names them, "Chair, occupied by Townsman", your own seat says "occupied by you", and one someone is walking to says "reserved"), Items (weapons lying in the world, by name), Friendly (people on your side: companions and clan members who came into a town with you, and in a battle your own troops and your allies'), and Neutral (everyone on no side at all: townsfolk, guards, merchants, an arena's spectators. Until November 2026 these two were one category, "Characters"; the game itself keeps three kinds of people apart, friendly, neutral and enemy, and the list now does too). Friendly and Neutral people are read by name, with what they are doing when the game knows: "Game Host, playing a board game", "Townsman, walking" only while they are actually moving, "Guard, patrolling", "Gudra the Shieldmaiden, following you" (a follower names whom they follow, and a guide reads "leading you to Headman"), "Sarkan, sitting", and for someone doing something at a spot what they are doing: "Ransom Broker, drinking", "Tavern Keeper, tending the bar" or "cooking", "Tavern Maid, serving", "Musician, playing the oud", "Townsman, applauding", "leaning on a wall", "sweeping", "talking with Townswoman" or "arguing with Townsman and Townswoman" for people doing something together (the others are named; you are "you"), "standing" for someone waiting at a spot (also while they shift from foot to foot), "sitting down" for someone taking a seat, and for seated people "sitting, reading", "sitting, drinking", "sitting on the floor", and the kind of seat when it is not a plain chair: "sitting on a log", "sitting on a sofa", "sitting on the ground". The words come from the animation the game itself is playing for that person and the things it puts in their hands. "busy" is left only for an activity the mod has no word for yet; someone just standing about in the open has no status. The last category is Mounts (horses and other mounts without a rider, by the game's name for the animal, such as "Sumpter Horse", so you can walk to one and mount it; the directions lead to the horse's side, the one place the game lets you mount from, see below). The status is spoken while you cycle and choose; the walking guidance from M, the next-turn announcements and "Reached" use the bare name.
- Quest markers: in towns, villages and castles, the game floats quest icons over the people and places a quest involves, the same icons sighted players see when they hold Alt. Those become the Quest markers category, first in the list, each read with its meaning: "Headman Ruvis, your quest giver", "Gate, part of your quest", "Tavern keeper, quest available", or "main story quest". The category is empty (and skipped) when nothing in the scene has a quest marker.
- M: snap your facing onto the walking path. You turn toward the next bend of the route, level, and hear "On path to Ranged Training: 8 meters to the turn, 62 meters to go." Then just walk forward. When you reach that bend, the next leg announces on its own, for example "Next: left, 30 degrees, 12 meters to the turn, 50 meters to go", and on the last stretch "Next: Ranged Training, straight ahead, 9 meters." You are always free to stop following: walk your own way and the guidance stays quiet until you ask again. **On horseback** M also turns your horse onto the path, the way a rider turns it: the mod holds the turn for you, as if you held A or D, until the horse faces where the path leads, and then says "Horse on course." At that moment your view is put along the path as well: in first person the game carries the view along with a turning horse, so it would otherwise end up somewhere else. The line you hear at the press ends with "Turning your horse." The horse turns at its own pace, faster at a walk than at a gallop, and nothing is done to it that you could not do with the keys. Steering with A or D yourself ends the turn at once, without a word. A turn that cannot be finished within eight seconds (a wall, a crowd) is given up: "The horse has not finished the turn." Speed stays yours: W and S as always. Comma never turns the horse.
- Ctrl plus M: the path beacon, a sound that plays where the path leads. It is off until you switch it on, and it has its own section: "Sound cues: the path beacon".
- Equals, the key just left of Backspace: track the chosen target. The tracked target is your destination: the path beacon leads to it and to nothing else, so you can go on browsing the list with the brackets without the beacon jumping about. You hear "Tracking Tavern, door." Equals on another target moves the tracking there; Equals on the tracked target stops it: "Tracking stopped." "Reached" is said for the tracked target also while the brackets are on something else. With nothing chosen it says "Choose a target with the brackets first."
- Shift plus Equals: choose the tracked target again and read its line, as if the brackets had landed on it. M, Comma, Period and F act on the chosen target, so this is the way back to your destination after browsing. With nothing tracked it says "Nothing is tracked."; if the tracked person or thing has moved out of the range the lists cover, "The tracked target is out of range."
- Slash: a sweep of what is around you, as sound. It plays one sound for each thing of the list the brackets step through, from where that thing is, and then says how many there are. It has its own section: "Sound cues: the sweep".
- Comma: turn to face the selected target directly, in a straight line, both direction and elevation. This is the aiming turn: use it for archery and for looking at things. M is for walking; Comma is for aiming. A person is faced at the chest, not at the ground under their feet, and the "aim N degrees up" or "down" of the line you hear while choosing is the aim to that same point. For talking this changes nothing: F acts on the person you chose wherever you look. Against an enemy it means that Comma puts your view on their body.
- Period: repeat the current directions from where you stand now, without turning. If your aim is off the target's line vertically, it also says how far to tilt, for example "aim 3 degrees up".
- On horseback every direction you hear counts from where your horse is heading, not from where you look: "Tavern, door, left, 40 degrees" means steer left. The path beacon counts from the horse too, so the words and the sound agree. Looking is a thing of its own on a horse: Comma turns your view to the target and leaves the horse as it heads, and "aim 3 degrees up" is about your view. (Until the end of November 2026 a rider's directions counted from the view, which could point anywhere after mounting.)
- Arrival is announced automatically when you reach a target.
- N belongs to the game: it opens the encyclopedia in settlement scenes.

Directions are relative to where you face: "straight ahead", "slightly left, 10 degrees", "right, 90 degrees", "behind you". Distances are in meters, and when a route bends they are true walking distances, not straight-line ones. Targets above or below you are called out.

## Missions: looking around

- Arrow keys: turn the view in steps, 15 degrees horizontally and 5 vertically. Hold an arrow to keep turning smoothly, 60 degrees a second to the sides.
- Shift plus arrows: fine steps, 5 degrees horizontally and 1 vertically, for precise aiming.
- How far one press of Left or Right turns you, and how fast you turn while one is held, are yours to choose on the mod's options screen (Ctrl plus F11): "Arrow turn, one press" from 5 to 45 degrees, and "Arrow turn, held" from 30 to 180 degrees a second. With Shift it is always a third of what you chose.
- Ctrl plus any arrow: level the view and announce "View leveled."
- Vertical changes announce your pitch, for example "Up 10 degrees." That number is how you aim ranged shots at distance.

Your character moves with W A S D relative to where the camera faces, so turning the view is turning yourself.

## Missions: items and equipment

- When you look straight at an item, an interactable object, or a person, you hear the game's own prompt for it: what it is, then what F does, the two lines a sighted player sees over it. For example "Game Host, Talk", "Chair, Sit" (or "Get Up" while you sit in it), "Center, door" (a door's action is where it leads), "Bodkin Arrows, 23 of 30, Fill", "Hunting Bow, Equip, Hold F Select Item to Replace", "Horse, Mount" or "Horse, Riding Skill Not Adequate To Mount". F is the game's own interact key, so it is not repeated before each action; a held F still says "Hold F". A seat someone is in names them: "Chair, occupied by Townsman". While a screen is open (a conversation, the pause menu) the scene's prompts stay quiet.
- The game talks to a person only within two meters, and while they sit or work at something only when you face them rather than stand behind them. A person you could talk to but not from where you stand reads "Sarkan, busy" instead of "Talk"; an enemy or someone in battle gets no "busy". A thing the game offers no action on right now reads "not available", for example "Center, door, not available" while you sit. F on a refused person says why: "Tavern Keeper is too far to talk to, 2.4 meters." (the limit is two meters, so the tenth is spoken while it matters), "Sarkan is busy, sitting. Come around to face them." or "Tavern Keeper is busy, tending the bar. Come around to face them.", or "cannot be talked to right now" for the rare cases the game forbids outright. F on anything else that does nothing repeats its name with the game's own reason ("Bodkin Arrows, 23 of 30, Quiver is empty"), or "not available". When F is about to act, nothing extra is said.
- F with nothing in focus sits you on the nearest seat within reach, the seat you navigated to first, without having to look down at it. "The seat is taken." and "The seat is out of reach. Step closer." are the refusals; with no seat near at all F says "Nothing to interact." Standing up is F again, as the game has it, and that press only stands you up: it no longer sits you straight back down.
- Two things in that list that would read the same, such as two horses of one kind standing side by side, each say where they are, in the words of the bracket list: "Rouncey, Mount, left, 79 degrees, 1 meter, 1 of 2" and "Rouncey, Mount, right, 72 degrees, 2 meters, 2 of 2". F acts on the one you stopped on.
- Apostrophe and Semicolon: choose what F acts on. They cycle through everything within reach right now, nearest first: people close enough to talk to (with what they are doing), seats, and doors, each with what F does to it, from the game's own prompt: "Chair, Sit, 1 of 3", "Game Host, sitting, Talk, 2 of 3", "Center, door, 3 of 3". A door says where it leads first, then that it is a door. Someone sitting or working whom you are not facing is listed with what they do and the reason: "Tavern Keeper, tending the bar, busy, come around to face them"; once you face her she reads "Tavern Keeper, tending the bar, Talk", since "busy" in this list only ever means not now. F then acts on the chosen one through the game's own interaction: you sit on that seat, talk to that person, or walk through that door, whatever the camera happens to look at. With nothing chosen, F is the game's normal key as above. While you sit, your own seat leads the list with the game's own "Get Up" ("Board game seat, Get Up, 1 of 3"), followed by the people around you: F with the seat chosen stands you up whatever the camera looks at, F with a person chosen talks to them from the seat (the game allows that from chairs, and the tavern board game needs it), and with nothing chosen F stands you up as before. If the chosen thing is out of reach by the time you press F, it says "Chair is no longer in reach."; when nothing is near, "Nothing to interact with nearby." Items are not in this list: P picks them up.
- Horses are in the same list. On foot, a horse without a rider that stands within the game's reach reads "Sumpter Horse, Mount", and F mounts it; "Mounted Sumpter Horse." confirms. That reach is short and has a catch: the game mounts only within 1.75 meters of the horse's middle, and a horse's head and chest stop you a little further away than that when you walk straight at it. So a horse is mounted from its side. The Mounts category leads you there: its directions, M's path and the next-turn lines end beside the horse (on its left when you come straight along it), and "Reached Sumpter Horse." is said only once the game would let you mount, so F right after it mounts. Comma turns you to the horse's body. A horse that is close and still out of reach is in the list with the reason, "Sumpter Horse, too far to mount, come to its side", and F says it in full with the distance: "Sumpter Horse is too far to mount, 1.8 meters. Come to its side." Step to its side and press F again; the same choice mounts. When your riding skill is too low for that horse, it reads the game's own reason instead, "Riding Skill Not Adequate To Mount", and F repeats it. To find a horse further away, use the Mounts category of the bracket list and walk to it. While you ride, the list offers your own horse: "Sumpter Horse, Dismount" once it stands still, and F gets you off; "Dismounted." confirms (you hear the same if you are thrown off). The game only lets a rider dismount from a horse that has stopped, so while it still moves the entry reads "stop to dismount" and F says "Stop to dismount." Sighted players also have to look down at the horse to get that prompt; choosing it in the list replaces the look.
- F acts on your latest choice from either list. If you chose something with Apostrophe or Semicolon and then use the bracket list (a bracket key, M, Comma or Period), the bracket target takes over: the older choice is dropped, and once you stand within reach of the bracket target, F sits on it, talks to them, or goes through that door, whatever the camera looks at. While the target is still out of reach, F stays the game's normal key, so you can open a door on the way. A step in the Apostrophe list takes F back. Either way the choice is used once: after F has acted on it, F is the game's normal key again until you choose again.
- A movement key pressed while you sit says "You are sitting. F stands you up." The game holds a seated character in place and gives no sign of it otherwise.
- P: pick up the nearest item within reach, about 3 meters. No aiming needed.
- B: wield the next weapon you are carrying. Use this after picking things up, because picked weapons go to your back or belt, not your hands.
- Q: read your hands and inventory, for example "Wielding Practice Sword. Offhand: Board Shield. Carrying: Wooden Sword."
- Picking up, dropping, and every weapon switch announce themselves.
- G drops the wielded weapon.
- X switches the weapon in hand to its other mode, when it has one: a javelin or a throwing axe between throwing and striking, a long sword between one hand and two. The new mode is spoken with the game's own name for it, for example "Two Handed Sword mode." or "One Handed Polearm mode." A weapon with a single use answers "No other mode.", and empty hands "No weapon in hand."
- A short press of U does the same as X. Held longer, U opens the game's weapon wheel, which is worked with the mouse and slows time while it is open, and it is one more thing in a campaign scene: the game's fleet panel key, which the game answers with "Can't access fleet menu right now!" on every press, because that panel belongs to the map. The mod leaves that one line unspoken in scenes, so U sounds like X there. To hear it again, switch on "Fleet key message in scenes" on the mod's options screen (Ctrl plus F11). On the campaign map the line is always spoken.
- Z toggles crouch and CapsLock toggles walking; both announce your stance.
- R switches between the game's two views and says which one you are in now: "First person view." or "Third person view." The game starts in third person every time you launch it, and a switch holds until you close the game. It matters for your ears: the game's own sounds are heard from the camera, which in third person floats a few steps behind your character, and in first person sits at your character's head, where the mod's sounds are placed from. In first person the game's sounds and the mod's are heard from the same place; press R once after starting the game if you want that, or switch on "Start in first person" on the mod's options screen (Ctrl plus F11), and the mod does it for you as the first scene of each session begins.

## Missions: combat

Melee attacks in Bannerlord have four directions. The mod maps them to two equivalent key sets, use whichever hand position you prefer:

- Swing left: J, or Numpad 7.
- Swing right: L, or Numpad 9.
- Overhead strike: I, or Numpad 8.
- Thrust: K, or Numpad 5.
- Block: H, or Numpad 0 (hold).

On the numpad the shape matches the directions: 7 and 9 swing to the sides of the overhead 8, the thrust 5 sits below center, and the block 0 is under your thumb. The numpad needs NumLock ON; with NumLock off, NVDA takes those keys for its own review commands and the game never sees them.

Two numpad keys belong to the game and are useful as they are: Numpad 1 to 4 switch directly to weapon slots 1 to 4 (each switch announces the weapon), and NumpadPlus and NumpadMinus zoom the camera.

Tap an attack key for an immediate swing. Holding a key winds the attack up and releasing it strikes, which lets you time hits.

Ranged weapons use the same keys: hold any attack key to draw or aim, release to fire. Your aim is wherever the camera points, so the flow is: select a target with the brackets, press Comma to face it directly, adjust with Shift plus Up for distance arc, hold an attack key, release. The Period key's "aim N degrees up or down" readout tells you where your aim sits relative to the target. Expect to aim a degree or two above the line at longer distances; arrows fly in an arc.

Blocking: hold H or Numpad 0. With the recommended Auto block setting, the direction matches the incoming attack automatically. The block only raises against a real attack, so the key can feel idle when nothing is incoming; that is the game's behavior.

## The training field (tutorial)

The tutorial's training field has one important rule built into the game: while no training session is active, the field confiscates every weapon you hold, instantly. Do not try to arm yourself by picking up the display weapons.

The correct flow for any training:

1. Cycle targets to the training you want, for example "Melee Training", and walk to it (or press M to face the path, then hold W).
2. Inside the area, cycle targets again: the individual rack stations appear.
3. Stand at a rack and press F when you hear its name. That starts the session and the game hands you the right weapons.
4. Press B if you need to draw the weapon, then follow the objectives (Ctrl plus O re-reads them).

For archery: after selecting the bow training, navigate to "Shooting position". Standing there activates the targets, which appear as "Target" entries in your target list. Cycle to one, press Comma to face it, arc your aim up a degree or two with Shift plus Up, hold an attack key to draw, release to shoot. Hits and broken targets are audible in game.

For melee defense objectives like "defend from the left": make sure the Auto block setting is on, then hold H while the trainer attacks.

## Battles: commanding your troops

When a battle starts with troops under your command, the order system announces itself:
"Battle orders", a line for each of your formations, then each order group with its key.
Everything runs on the game's own keys; the mod says what a sighted player sees on the
order panel.

- **Backspace opens the order panel**, and a second press closes it: "Orders open",
  then the formations, then the order groups, and "Orders closed." While the panel is
  open the game runs at a quarter of its speed (its own option "Slow Down on Order"),
  which gives you time to listen and to decide.
- **The formations** are read the way the panel's cards show them: the digit that
  selects the formation, its troops by kind, its morale, its ammunition if it shoots,
  and its captain. For example: "1: Infantry 24, morale 62. 2: Archers 12, morale 55,
  ammunition 80 percent. All selected."
- **The order groups** follow with their keys: "F1 Charge, F2 Line, F3 Toggle, F4
  Firing at will". A group is named after what the selected formations are doing right
  now, as on the panel.
- **Digits select formations**: 1 to 8 a single formation, 0 all of them. Every
  selection change announces who you are commanding, for example "Commanding:
  Infantry 24, Ranged 12."
- **F1 to F8 open an order group** or give a single order. An opened group reads its
  orders with their keys, and marks what the selected formations are doing: "Movement.
  F1 Move, F2 Follow Me, F3 Charge, active, F4 Fall Back, F5 Stop, F6 Retreat, F9
  Return."
- **Pressing an order's key gives the order**, and the mod says the game's own line
  for it, which names the formations: "Infantry, Archers: Charge".
- **F9 goes back a level** inside a group, and the groups are read again. Escape
  closes the panel.
- **Ctrl plus O reads the formations and the order groups at any time**, without
  opening the panel and without slowing the battle. It is the quick way to check
  morale and ammunition in the middle of a fight.
- **Transferring troops** between formations (the order "Transfer" in the Toggle
  group): a small screen opens, "Transfer troops". Left and Right change how many
  troops go: one at a time, ten with Shift, all or one with Ctrl. Down to a formation
  and Space chooses where they go; a formation the troops come from cannot be chosen.
  Enter confirms, Escape cancels, and the last two rows are the same two buttons.

In missions without an order interface (the training field, town visits), the function
keys announce "No battle orders here."

Holding Tab reads the scoreboard: your side and the enemy side with remaining, dead,
and wounded counts. When the battle ends, the result announces itself the same way.

If you fall in battle, the mod announces it, including who struck you down. Your
formation orders keep working while your troops fight on; personal action keys answer
"You are down. The battle continues."

## Keys to avoid in missions

- T, Y and Enter open the game's event log, which holds the whole keyboard until Enter or Escape closes it. It is announced now ("Event log", and "Event log closed." afterwards) and can be read while it is open: see The message log.
- O makes your character cheer. Ctrl plus O still reads objectives, but in missions the cheer fires too.
- Backspace is the game's own "view orders" key: in a battle it opens and closes the order panel. That is why tracking sits on Equals, the key beside it.
- In campaign missions the game keeps its panel keys live (B banner, C character,
  I inventory, J quests, K kingdom, L clan, N encyclopedia, P party, U fleet). Where
  a panel cannot open, each press is answered with a "Can't access ... right now!"
  message, which the mod reads. The letter combat keys J, L, I and K, and B and P,
  trigger those messages in battle; the numpad attack cluster and H do not.
- With NumLock off, NVDA uses the numeric keypad for its review commands and none of the numpad keys reach the game: not the mod's Numpad 7/8/9/5 attacks and Numpad 0 block, and not the game's Numpad 1 to 4 weapon keys. Turn NumLock on to fight from the numpad; B cycles weapons either way.
- F1 through F9 are the game's battle order keys, fully narrated in battles (see Battles: commanding your troops). In missions without an order interface the mod answers "No battle orders here."

## Troubleshooting

Everything the mod does is logged to `Modules\BannerlordAccess\Logs\BannerlordAccess.log` inside the game folder, one fresh file per session. Total silence at the main menu usually means the module did not load; check that Harmony is installed and that you launched through the run script. If speech worked and then stopped in a specific screen, the log records exactly which screen appeared and what the mod decided about it.

## Trading: buying and selling

In a trade screen (town marketplace, loot, stash) both sides read as one list: first
the other side's goods under a header with the merchant's name, then "Your items". A
merchant row reads "Grain, cost 12, stock 40"; your rows read "Grain, price 12, you
have 3".

Sighted players see some prices in green or red, and the same cue reads here as words
at the end of the row. It is a game mechanic tied to Trade perks, not a free feature:
with the Caravan Master or Market Dealer perk, a merchant's row adds "cheap here",
"very cheap here", "expensive here" or "very expensive here" (this market against the
average you have seen); with the Appraiser or Whole Seller perk, your own rows add
"sells at a profit", "sells at a big profit", "sells at a loss" or "sells at a big
loss" (the price here against what you paid). Without those perks the game shows no
colour and nothing extra is spoken.

- Space transfers one in the row's own direction: it buys one from a merchant row and
  sells one from your row.
- Right always moves one item toward you: buy one on their row, or buy back on your
  row when they stock that item.
- Left always gives one back: sell one from your row, or return one you just bought
  when you press it on their row. If the other side is out, or you have none to give,
  the row says so instead.

The counts on the re-read are your receipt. Important: Enter completes the trade and
keeps everything; Escape cancels and reverts it all. The opening announcement tells
you the merchant's name and your gold. Looting and your town stash use the same
screen without money: there the verbs become take and store, and Enter simply
confirms.

Three control rows sit at the very top of the list:

- "Filter": Left and Right cycle the game's item categories, everything, weapons,
  armors, shields and ranged, mounts, and miscellaneous, narrowing both lists. This
  row is the only keyboard path to the filters; the game binds no keys for them.
- "Equipment set": Left and Right switch the selected character between the battle,
  civilian, and stealth outfits. Each set only accepts fitting gear: pressing U on
  a war bow while the civilian set is active says "cannot go in the civilian set"
  instead of pretending to equip it — switch the set to battle first.
- "Equipping": whose equipment you are managing. Left and Right move through your
  party's heroes, you and your companions, and the switch announces the new name
  ("Inventory. Gudra the Shieldmaiden"). The game's own Q and E keys switch the
  same selector and announce the same way. With no companions it says "No one else
  to equip".

After your items, an "Equipped" section reads what the selected character is wearing,
slot by slot: head, cape, body, gloves, boots, four weapon slots, banner, mount, and
mount armor, each naming the item or saying "empty".

Two more keys work on any focused item in this screen:

- Period reads the item's full stats, the same popup sighted players hover for:
  armor values, weapon damage and speed and reach, requirements, weight, and price.
  On trade goods it ends with the popup's trade rumors, when there are any: "Trade
  rumors: Can buy at Poros for: 9. Can sell at Ortysia for: 30." A rumor is a price
  you saw yourself; every market you enter records its prices for ten days (the
  Traveling Rumors perk adds what your caravans see), and a rumor is only read when
  buying there is at least a tenth cheaper, or selling there pays at least a tenth
  more, than here. Rumors are old news by the time you arrive, so treat them as
  leads, not promises.
- U equips the focused item from your items list, and unequips it from an equipped
  slot, always on the character shown in the Equipping row. The game routes it to
  the right slot on its own, exactly like a double click. On a merchant's item it
  reminds you to buy it first, and if the selected character lacks the skill for an
  item (a horse needing more Riding, a war bow needing more Bow), it says "This
  character cannot use it" instead of failing silently.

To give a companion better gear: open the inventory with I, arrow to the Equipping
row and press Right until their name announces, then browse to any item you own and
press U. Party inventory is shared, so there is no separate "give" step; equipping
it on them is the whole action. Check the result under "Equipped" below your items.

When you meet a party on the map, the conversation is the live surface: browse its
answers with the arrows and choose with the number keys, exactly like any other
conversation. The encounter's side panel, who is attacking and who is defending, is
one press of Slash away. After sending your troops to fight without you, the battle
results read out and end with "Press Enter to continue"; Enter dismisses them.

In settlement menus, a side panel holds the settlement's numbers and its people: press
Slash to move between the menu and the settlement panel, then browse with the arrows.
A note on Tab there: Tab is the game's own "leave" shortcut in settlement menus, and
pressing it departs the settlement, the same as choosing the Leave option. That is a
game feature you can use on purpose.
The panel starts with the stats sighted players see as icons, read with their live
values and daily trend: prosperity (hearths for villages), militia, garrison, walls
level, loyalty, security, food, and your crime rating when you have one, for example
"Loyalty 54, down 1 daily". Press Right on a number to hear its full breakdown, the
same explanation sighted players get by hovering the icon: what is raising it, what
is lowering it, and by how much. Any active issues in the settlement follow, then the
people at the location (the headman, merchants, notables): press Space on a person to
talk to them. This is how you reach the headman during the tutorial, since entering
the village on foot is locked at that point.

A person with something for you says so: "quest available" marks a notable with work
to offer (the colored marker sighted players see on their portrait), "your quest
giver" someone whose quest you are already on, and "part of your quest" someone one
of your quests points at.

The game's own panel keys on the campaign map: I inventory, C character, P party,
L clan, K kingdom, J quests, N encyclopedia, B banner. Escape closes any panel.

You can also trade by talking: merchants meeting you in town scenes (the weaponsmith,
a caravan leader) offer "Let me see what you have for sale", which opens the same
trading screen, read the same way.

## Bartering: proposals and deals

The conversation option "I have a proposal that will benefit us both" opens the
barter table: a deal built from what each side can offer, gold, items, prisoners,
and sometimes fiefs or promises. The screen announces itself as "Barter" with the
other person's name.

The list starts with the offer appeal — how favorably the other side values what
they would get against what they would give, recalculated on every change; higher
means they are more likely to accept. Then come both sides' offerable things
grouped by owner and category, and finally what each side has already put on the
table ("Offered by..."). Press Space on anything to move it in or out of the offer.
For gold and stacks, press Left and Right first to choose how much or how many —
bare arrows step by one, Shift steps by hundreds, and Ctrl by thousands — then
Space to offer that amount. To change an amount already offered, Space it back
out, adjust, and Space again. Some things become unavailable while an incompatible
thing is offered; those read as disabled.

Enter proposes the deal (the other side accepts or refuses, and the outcome is
read), Escape calls the whole thing off, and R clears the table.

## Tournaments

In a town with a tournament running, the arena menu's "Join the tournament" opens
the tournament lobby. It announces the tournament and reads as a list: the prize,
the current round, the fighters of each team ("Team 1: Polmarc, you"), the bet row,
and the action buttons (join, watch, skip, leave).

On the bet row, Left and Right set your wager in steps of ten, and Space places it;
the row reads the odds and your possible winnings. Betting on yourself pays out if
you win the whole tournament.

Space on "Join" starts your match: the lobby goes quiet and you are in a normal
arena fight with the usual combat keys, brackets to find opponents, and the blunt
weapons the game hands you. When the round ends the lobby returns and announces the
new round. Skip watches rounds you are not in resolve instantly; Leave exits the
tournament (with a warning dialog if you still have matches to fight). Win it all
and the winner announcement plus the prize are read.

## Board games in taverns

Every tavern has a game host who plays the local board game for a bet (the "In and
Out" quest asks you to play one). The host sits at the board, and the game only
starts when you talk to them from the seat across the board. Talking to the host
while you stand only gets "take a seat and we'll start".

1. Take the board's seat: press Shift plus right bracket until you hear "Objects",
   right bracket to "Board game seat", M to face the path, walk up to it until
   "Reached Board game seat", and press F. You do not need to look down at the seat:
   F takes the seat you navigated to when it is within reach, and Apostrophe offers
   it too once you stand beside it. "Sitting." confirms it.
2. Talk to the host from the seat: press Apostrophe until you hear the host's name,
   then F. From a chair, F with a person chosen talks to them instead of standing
   you up; with nothing chosen (or a seat or door chosen), F stands you up as usual.
   If the game will not talk ("busy", "too far"), the reason is spoken.
3. In the conversation, choose "That looks good, let's play!" (the other answers
   change the difficulty or the bet first), then your side, then "Great, let's
   begin!". The board screen opens when the conversation ends.

A lord who agreed to a game in conversation starts it once you both sit. The board
itself is under the arrow keys:

- The board is a grid named like chess: columns are letters from A on the left,
  rows are numbers from 1 at the bottom, so C4 is the third column, fourth row.
  Right and Left move along a row, Up and Down move between rows, and every square
  you land on says what is there: "C4, your pawn, 3 moves", "D4, empty", "E5,
  opponent's pawn". The first arrow press reads the square you start on, A1. At an
  edge the square repeats with "edge", so the board's size is easy to feel out. The
  one-line track game (Puluc) uses Right and Left only, with squares named "space
  1", "space 2" and so on. Mu Torere, the star board with eight points around a
  center, is read as a three by three: the eight points run around the outside (A1,
  B1, C1, C2, C3, B3, A3, A2, so neighbours on the star are neighbours on the grid)
  and the center is "B2, center".
- Space on one of your pawns selects it and names its moves: "Selected C4, 2 moves:
  C5, D4." Walk to one of those squares (it now reads "move here") and press Space
  again to make the move ("Moved to C5"). Space on the selected pawn again clears
  the selection; Space on another of your pawns selects that one instead. A wrong
  square says "Not a move for the selected pawn."
- In games that start by placing pawns (Seega, BaghChal), empty squares you may use
  read "place here" and Space places a pawn there. In Konane's opening, where a pawn
  comes off the board before any move, the removable pawns read "removable" and
  Space removes one.
- Enter rolls the dice in games with dice; the result is announced when it lands
  ("Dice 3"). Your pawns show no moves until you have rolled.
- Period reads the whole board, row by row: "Row 1: A1 yours, E1 theirs. Row 2:
  empty." Home reads the state: whose turn it is and which game ("Your turn. Tablut
  against Sarkan, bet 50 denars").
- Slash switches to the controls list: the state line, the dice line, "How to play"
  (Space reads the game's own rules pages) and "Forfeit the game" (Space, with the
  game's confirmation; Escape does the same from anywhere). Slash again returns to
  the board, where your square is remembered.

After each turn the new turn is announced with what changed on the board, so the
opponent's move is never silent. What happened comes first and whose turn it is
second: "Opponent moved from B2 to B3. Your Turn." Captures are announced the same
way ("Your pawn at C3 was captured"), and in a dice game the dice follow the turn
("Your Turn. Dice 3."). The screen's title,
"Board game", is said when the board opens, on Home, and at the top of the controls
list, not on every turn.

Each move is said once. Your own move is confirmed when you make it ("Moved to B2"),
so the turn line that follows is just "Opponent's Turn" (plus a capture, if your move
made one). The game's own two message lines, "You move a pawn." and "Your opponent
moves a pawn.", are not read out while the board is open, because the lines above
say the same with the squares. The game's dice messages and Seega's instruction
when you cannot move are still read. If you prefer the fuller form (the game's
move messages read out, and your move repeated in the turn line as "You moved from
A1 to B2"), switch on "Board game repeats moves" on the mod's options screen
(Ctrl plus F11) and restart the game.

Not covered yet: Seega's blocked-pawn stage (when you have no legal move the game
lets you remove a pawn of the opponent's by clicking it), and stacked pawns in
Puluc read as off the board until they are on top.

## Saved games

The save and load screen (Saved Games in the main menu; Save, Save As, and Load in the
pause menu) groups saves by campaign. Up and Down browse the campaigns; press Right on
a campaign to open its saves, and Left to come back up. Each save reads its name,
level, in-game date, and when it was really saved. Browsing a save selects it, so the
game's own keys work directly: Enter loads it (or overwrites it when saving), Delete
removes it, Escape closes the screen. Both load and delete ask their own spoken
confirmation first.

This screen debuts a general pattern: in grouped lists, Right goes deeper and Left
comes back up.

## The quest journal

Press J on the campaign map to open your quests. Active quests read first, then old
ones, each with its name, time remaining, and whether it is the main quest, tracked, or
completed. Right opens the focused quest's log entries (the story so far, with dates),
Left comes back. Space toggles tracking on a quest. Escape closes.

## Finishing the tutorial: Radagos' hideout

After defeating the raider parties and rescuing the traveller, the story reveals Radagos' hideout on the map. Switch the travel category to Hideouts (or Quest targets) with Shift plus a bracket, select "Radagos' Hideout" with the brackets, and press G.

Before attacking, make sure your party has at least four members; F2 reads your party size. With fewer, the Attack option is disabled and says why. Recruit in the village if needed.

At the hideout, the arrival menu offers Attack and Leave. Attack starts a normal mission: use the mission navigation and combat keys, with your brother and troops fighting beside you. The assault ends in a conversation with Radagos himself. Choose by number: duel him one on one, or send your men in together. Losing here is safe by design; the story rescues you, heals everyone, and lets you attack again once you are ready.

After the victory conversations, a chest menu continues the story, your brother asks you to choose a family name (a text dialog with typing echoed), and then the banner editor opens. It is a visual design screen, so just press Enter to accept the default banner and continue. The campaign proper begins there.

## Choosing who comes along: the Manage Troops popup

Some missions take only part of your party. Attacking a hideout, for instance, lets a handful of troops in, and the game opens a "Manage Troops" popup before the assault. It announces the crew so far against the limit, for example "Chosen crew 15 of 15", and lists your troop stacks as "Imperial Archer, 6 of 6" (chosen of available). The game pre-selects your strongest troops, which is why pressing Enter straight away has always worked; now you can hear that choice and change it.

- Right or Space adds one of the focused troop, Left removes one, and every change re-reads the row and the crew total. Hold Shift for five at a time, or Ctrl for the whole stack, the game's own modifiers.
- Wounded troops cannot come, and a stack that cannot be changed (you yourself, for one) reads as locked.
- The first row, "Clear Selection", empties the crew so you can build it from scratch.
- Ctrl plus Period opens the focused troop's encyclopedia page.
- Enter confirms; the game only accepts it while the crew is within the limits, and the opening announcement carries its reason when it is not ("You must select at least 5 troops"). If room is left, a yes-or-no dialog asks whether to proceed anyway. Escape cancels.

## The appearance screen

Press V on the campaign map, or reach the appearance stage of character creation —
both are the same screen with the same keys.

The first row is the category row: it reads where you are, for example "Body, 1 of 7",
and Left and Right on it switch between Body, Face, Eyes, Nose, Mouth, Hair, and
Tattoo. Tab and Shift plus Tab switch categories from anywhere.

Below it, the active category's rows:

- Gender (on Body): Left or Right toggles male and female where the game allows it.
- Colors (skin, hair, tattoo): Left and Right move through the palette, and every
  color is named from its actual value: "Hair color: auburn, 5 of 20", black, brown,
  blonde, gray, red, and so on. Works with any culture's palette. Palettes contain
  many near-identical shades, so repeats are told apart as "black, shade 2 of 4".
- Sliders: each reads its own name and value both ways, "Nose width: 40 percent,
  medium". Left and Right adjust; changes apply immediately. Eye color is the one
  exception: the game implements it as a nameless color gradient with no swatches
  anywhere in its data, so it honestly reads as a percent position along that
  gradient.
- Pickers (voice type, teeth, eyebrows): "option 2 of 5" with Left and Right; on the
  voice row, Space plays the current voice sample. The separate Voice pitch slider is
  a true percentage.
- Styles (hair, beard, tattoo): the game gives them no names, so they read as honest
  positions, "Hair style: 3 of 12"; Left and Right try the previous or next style.
- Flip hair: a toggle.

At the end of every category: Undo, Redo, Randomize this category, Randomize
everything, Reset this category, Reset everything — Space presses them.

Enter confirms and closes (or continues to the next stage during character creation);
Escape cancels (or goes back a stage).

## The clan screen

Press L on the campaign map. The screen announces your clan's name, then everything
browses as one list that mirrors the sighted layout's grouping, so you always know
which part of the screen you are in:

- First the identity rows: your leader, the clan tier, and your renown progress
  toward the next tier ("Renown: 85 of 150 for the next tier") — the same progress
  sighted players see as a bar under the clan banner.
- Then the "Finances" header with the money rows under it: gold, income, expenses,
  daily change, and expected gold.
- Then the four main headers, using the game's own labels: Members, Parties, Fiefs,
  and Income. Under each main header come its sections, each announcing its own
  sub-header with the game's live counts and limits, for example "Companions 0 / 3"
  or "Parties (1/2)" — empty sections included, so you always know what exists and
  your capacity. Members holds Family and Companions; Parties holds Parties,
  Caravans, and Garrisons; Fiefs holds Fiefs and Castles; Income holds Workshops,
  Supporters, and Alleys.

Each entry reads what the game's list shows for it: a family member or companion
their name and what they are doing ("Gudra, In your party"), a party its size and
whereabouts, a fief its profit, a workshop or alley its location and income, a
supporter group its influence. Since version 1.5.7 you are listed in the Family
section yourself. At the end of the Parties part, a "Create New Party" row opens the
game's list of companions who could lead a new party.

The screen works like the sighted one: the entry you are on is selected in the game,
and its details and buttons sit in a panel of their own. Press Right to open the
panel of the entry you are on, and Left to come back to the same entry. In a panel:

- A family member or companion: their name with how they are related to you, any
  fief they govern, where they are, the buttons the game shows for them (Talk when
  they are in your party, Recall to your party when they are elsewhere, Show on map
  when the map can show them, Change name for family members), then their traits
  with what each does and all their skills.
- A party, caravan, or garrison: its name and size, its troop types ("Infantry 8,
  Ranged 3, Cavalry 1, Horse archers 0"), its heroes, the role rows, the wage, the
  switches, and Change leader.
- A town or castle: its governor, its stats with their daily trend ("Loyalty: 54,
  down 1 daily"), its profit lines, its villages, notables and the clan members
  there, then Send members and Assign or Change governor.
- A workshop: its stats, inputs and outputs, the warehouse switch, the share of its
  output it stores, the warehouse's capacity, and Manage workshop.
- An alley: its stats and Manage alley. A supporter group: its influence bonus and
  its members.

Switches read "on" or "off"; Space flips them and says the new state. A party's
switches are the game's: allow joining other armies, allow raiding villages, allow
donating troops to garrisons, and for garrisons auto recruitment. On the wage limit
row, Left and Right move the limit by 50 and Space switches it between a limit and
unlimited; on the workshop's stored-output row, Left and Right change the share. On
those two rows Left changes the value, so move to another row first to go back.

Role rows (quartermaster, scout, engineer, and surgeon) read as "Scout: Ellea" with
the role's current effects. A role no one holds is covered by the party leader, and
reads that way: "Surgeon: not assigned, Polmarc by default". Press Space on a role
row to open the game's list of candidates for it. Each candidate reads their relevant
skill and what they would do in the role, for example "Gudra, Medicine 62. Effects:
+6% healing rate. Perks: No perks"; "No Assignee" clears the role. Space selects,
Enter assigns and says so, for example "Gudra the Shieldmaiden assigned as Scout.",
and Escape says "Canceled."; the role row then reads its new holder.

The game lets one hero hold at most two roles in a party. A candidate who already
holds two reads as disabled, with the game's own reason right after the name, then
the rest of the card: "Polmarc, disabled: This hero is already assigned to the
maximum amount of roles allowed, Medicine 4. No relevant perks/effects". Space on
such a card repeats only the name and the reason. Free one of their roles first
(open that role and choose someone else or "No Assignee").

Space also works on the entries themselves, for the main button of each:

- On a family member or companion: talk to them (when they are with you or nearby).
- On a party, caravan, or garrison: change its leader.
- On a fief: send clan members there.
- On a workshop or alley: manage it.

Where the game shows no button, Space says "No action here.": your own party has no
Change Leader button (you always lead it; only parties led by companions, and
caravans, get one), you cannot talk to yourself, and headers, money rows and the
details in a panel have no action. Where the game shows a button but disables it,
Space speaks the game's reason.

Actions that need a choice open the game's selection popup, which reads its question
and browses as a list of candidates, each with what the game shows on its card.
Space selects a candidate and reads what the selection will do; Enter confirms it,
Escape cancels; this is the game's own Done and Cancel. When the popup closes you
hear what happened: "Done." after Enter (a role says who now holds it) and
"Canceled." after Escape. A disabled candidate says why right after its name.

Enter or Escape closes the clan screen itself.

## The kingdom screen

Press K on the campaign map once you belong to a kingdom. The screen announces the
kingdom's name, then browses as one list:

- The top row is the category row, for example "Fiefs tab, 2 of 5". Left and Right
  on it switch between the five categories: Clans, Fiefs, Policies, Armies, and
  Diplomacy. Tab and Shift plus Tab also switch categories from anywhere. The rows
  below always show the active category.
- Then a leader row naming the kingdom's ruler.
- Then the active category's entries. Browsing an entry selects it in the game, so
  the action rows that follow always act on the entry you last focused.
- At the end come the kingdom actions: leave the kingdom (or abdicate, if you rule)
  and change the kingdom's name (rulers only).

What each category holds:

- Clans: every clan with its tier, members, fiefs, and influence. After the list,
  two action rows: support the selected clan (spends influence to raise relations)
  and propose expelling it, each reading its influence cost, its chance of passing,
  and the reason when it is unavailable.
- Fiefs: every town and castle with its owner, governor, prosperity, garrison,
  militia, and villages. The action row proposes annexing the selected fief, or
  offers to give a fief away when you own it and rule the kingdom. Giving a fief
  opens a popup listing your clans; browsing selects the receiver, Enter gives it,
  Escape cancels.
- Policies: the active policies normally, each read with its description and
  effects. The action rows propose or disavow the selected policy with its cost and
  likelihood, and switch between the active list and the list of policies you could
  propose.
- Armies: every army with its leader, parties, men, cohesion, location, and
  behavior. Action rows: create an army, manage your own army, disband the selected
  army, and show it on the map (that last one closes the screen).
- Diplomacy: the wars first, each with its war score, casualties, and any tribute,
  then the kingdoms at peace. When a war is selected, a war strategy row lets the
  ruler pick balanced, defensive, or offensive with Left and Right. After the
  lists come the proposal rows for the selected kingdom: propose peace (with the
  tribute spelled out), declare war, propose an alliance, or a trade agreement,
  each with its influence cost and the reason when it is unavailable.

Space acts on the focused row. Enter or Escape closes the kingdom screen.

### Kingdom decisions and elections

When your kingdom votes on something, a dialog first announces that a decision
needs you. Confirming it opens the decision itself, which announces its title, its
description, and your current influence, then browses as a list of options. Each
option reads its name, description, win chance, sponsor, and whether you already
chose it.

- Space votes for the focused option.
- After voting, Left and Right raise or lower how strongly you support it:
  slightly favor, strongly favor, or fully push. Each strength reads its influence
  cost before you commit to a stronger push.
- The abstain option is always last, and costs nothing.
- Enter confirms your final choice when the game allows it; the screen tells you
  when it does not, for example when you have not picked an option yet.

The outcome then reads as a normal dialog. If you rule the kingdom, your vote
simply decides the matter.

### Managing an army

Creating or managing an army opens the army management screen over the kingdom
screen. It reads your army's strength and total influence cost, then the parties
already in the army, then the available parties, each with its men, influence
cost, and distance. Space adds or removes the focused party. When you lead an
army, rows for boosting cohesion and disbanding the army follow. Enter confirms
and pays the influence, Escape cancels, and the game's R key resets your changes.

## The character sheet

Press C on the campaign map. The screen announces the hero it is showing, then
browses as one list:

- The hero row first: "Hero: your name, 1 of N". Left and Right on it switch between
  your heroes (you, your companions, your family); the game's own Q and E keys switch
  too, and the screen re-announces either way.
- Your level with its experience progress, then your unspent focus points and
  attribute points.
- The Attributes section: each attribute with its value, "can increase" when a point
  can go into it, the skills it governs, and its description. Attributes are spoken
  by their full names ("Vigor"), while the screen itself shows abbreviations like
  "VIG". Space spends an attribute point on the focused attribute.
- The Skills section: all skills as "name, level, focus, perks to choose, can add
  focus". Space spends a focus point on the focused skill. Right opens the skill's
  details: its description, governing attribute, learning rate, how the skill is
  actually learned (the same hover text sighted players get), its effect lines, and
  every perk with its unlock level, state (locked, ready to choose, active, or not
  chosen), and description. Left goes back to the main list.
- The Character section (age and other facts) and your Traits, each trait read with
  the hover text sighted players get: its level name, its explanation, and its effects.

When a perk reads "ready to choose", press Space on it: the game's own chooser opens
and reads each candidate with its full name, role, and description. Space picks one,
and the chooser closes.

Spent points stay pending until you leave: Enter saves and closes the screen, R
resets your pending points, Escape cancels.

## The encyclopedia

Press N on the campaign map (it also opens in settlement scenes). The encyclopedia
works like pages:

- The home page lists the categories (Heroes, Clans, Kingdoms, Settlements, Troops,
  Concepts). Up and Down browse, Enter or Right opens one.
- A category page lists its entries, each with the value of the current sort column,
  for example a hero's relation to you. Entries you bookmarked sort first and read
  "bookmarked" after their name. Enter or Right opens the entry's page.
- An entry's page reads its article first: name, description, and key facts. Then Up
  and Down browse the page itself as a list. The first entry is the Forward button
  (returns to the page you came back from), the second is the bookmark toggle, read
  with the game's own label ("Add To Bookmarks" or "Remove From Bookmarks"): Space
  or Enter toggles it and says "Bookmarked" or "Bookmark removed". Bookmarks are
  the game's own, saved with your settings, and put the entry at the top of its
  category page. After those come the page's own contents with section labels: a
  hero's stats, faction, family, companions, allies, enemies, and history; a clan's
  leader, members, fiefs, and wars; a kingdom's clans and wars; a settlement's
  owner, facts, notables, and villages.
- Anything that is a person, clan, kingdom, or settlement opens with Enter or Right:
  the encyclopedia is fully connected, so you can walk from a hero to their clan to
  its fiefs and onward.
- Left goes back one page, like a browser's back button. The article text is the
  page's top line: press Home, or Up from the first entry, to hear it again.
- Slash opens search from any encyclopedia page. Your typing goes into the game's own
  search box (it takes keyboard focus, exactly as it does for sighted players), so
  every character works — including q and e, which are otherwise the encyclopedia's
  page keys — and typing is echoed, with Backspace deleting. Results appear from
  three letters; Up and Down browse the matches, each read with what it is
  ("Caladog, Hero"), and Enter or Right opens the match's page. Escape cancels the
  search and returns to the page you were on; pressing Escape again closes the
  encyclopedia itself.
- Escape closes the encyclopedia.

A hero's page lists their traits ("Traits: Mercy 1") and all their skills ("Skills:
One Handed 25, Bow 40...") among its rows. A troop's page lists its facts (tier,
class) and its skills the same way, then "Upgrades to" rows naming the troops it
grows into (with the perk needed for an alternative upgrade) and an "Upgrades
from" row for the troop it came from; Enter or Right opens them.

The encyclopedia only tells you what your character actually knows. A hero you have
not met announces the reason ("You haven't met this hero yet") after their name, and
their hidden stats (age, occupation, your relation) read as "unknown" until you meet
them; the game withholds their skills and traits entirely. The same applies to
settlements you know little about: their numbers read as "unknown" until you learn
them. A dead hero's page announces their death notice.

Not narrated yet inside the encyclopedia: filters and sorting, the full troop tree
beyond a troop's direct neighbours, and troop equipment sets.

## Battle deployment

Once your party has twenty or more troops, every battle opens with a deployment
screen: the order of battle. It announces itself and reads as one list, and every
row ends with a short hint saying what its keys do right now, computed from the
current selection.

- A status line first: whether you command this battle. When you are not the
  general (fighting in someone else's army), you can only place yourself.
- "Selected heroes" shows how many heroes you have picked and the last one;
  Space on it clears the selection.
- Each formation reads its number, troop type, size, and captain: "Formation 1:
  Infantry, 24 troops, captain none", plus its hero troops when it has any.
  Under a formation, one row per troop type it holds gives that type's share,
  "Infantry: 60 percent, 12 of 30 troops". Formations the battle does not use
  read "not in use".
- Then the heroes to assign, marked ", you" for yourself and ", selected" once
  picked. Then the two buttons: the auto-deploy button (it reads "Reset
  Deployment") and Ready.

Building your army:

- Space on a hero selects it. Select exactly one, then Space on a formation
  makes that hero its captain, yourself included. This is also how you join a
  formation when you are not the general.
- Ctrl plus Space on a formation adds every selected hero to it as hero troops
  (heroes who fight in it without leading it). Ctrl plus Space on a formation
  that already has a captain removes the captain back to the pool. U does not
  work here: inside missions U is the game's fleet key, and the game answers it
  with "Can't access fleet menu right now!".
- Left and Right on a formation cycle its troop type through the game's own
  choices (infantry, ranged, cavalry, horse archers, and mixes); the game
  redistributes the troops as you do.

How shares work, in the game's own model:

- A troop-type row is that formation's share of all your troops of that type.
  While a single formation holds infantry, its share is all of it and cannot
  move; the row says so, and Left and Right explain the way out: give another
  formation infantry too, with Left and Right on that formation's row. Once two
  formations hold the same type, Left and Right move a share in steps of five
  percent and the other formations of that type rebalance automatically.
- Space on a share row locks or unlocks it, and says so. A locked share keeps
  its value while the others rebalance. Locking never makes a share adjustable;
  it only protects one. Period on a share row reads the game's own hint for the
  lock.
- Period elsewhere reads the hover details: a hero's skills that matter for
  captaincy (Leadership, Tactics, and the weapon skills), or a formation's
  composition. Ctrl plus Period opens a hero's encyclopedia page.
- The auto-deploy button lets the game arrange everything again. The Ready row
  begins the battle and refuses with the game's reason while a formation still
  lacks a troop type; End then Enter is the quick way to it. Escape clears your
  hero selection.
- While this screen is open, the battle-orders readout ("Commanding..." and "No
  formation selected") stays quiet, because the screen rewrites the game's formation
  selection every time you pick a hero. It resumes as soon as the battle begins.

## The party screen

The party screen (P on the map, and automatically after battles for prisoners and
rescued troops) reads all four rosters as one list: their troops, their prisoners, your
troops, your prisoners, each section announced as you reach it. Space moves one member
of the focused stack to the other side; the game's own modifiers apply, so Shift plus
Space moves five and Ctrl plus Space moves the whole stack. Enter confirms and closes,
Escape cancels. The "leave them behind?" confirmation reads itself.

Because Ctrl and Shift change what a transfer does on this screen, use U here for the
upgrade and recruit actions described below rather than Ctrl plus Space; U is free on
the party screen, which is not inside a mission.

Troop rows tell you everything without extra key presses. Troops ready to advance
name their next rank, for example "Imperial Recruit, 12, 5 ready to upgrade to
Imperial Infantryman"; a troop with two possible paths names both ("to Imperial
Trained Infantryman or Imperial Archer").

Upgrading is a browse-then-commit flow, so you can compare paths before spending:

- Left and Right preview the troop's upgrade paths without buying anything:
  "Path 1 of 2: Imperial Trained Infantryman", "Path 2 of 2: Imperial Archer".
- Ctrl plus Period, while a path is previewed, opens that troop's encyclopedia
  page, its tier, class, and full skills, the real deciding factors. (Sighted
  players get these from the encyclopedia too; the hover tooltip only shows
  costs.) Left arrow walks back out of the encyclopedia as usual.
- Prisoner rows: Left and Right say "Prisoners cannot upgrade. Recruit them into
  your party first.", the game's rule (their stacks hold no experience). To see what
  a prisoner troop grows into, press Ctrl plus Period on the row for its
  encyclopedia page, where the "Upgrades to" rows list the paths; sighted players
  get there the same way, by a right-click on the card. If the page does not open,
  the mod now says why.
- Period reads the paths' cost tooltips: experience, gold, and any required
  items or perks.
- U upgrades one troop along the previewed path and confirms it by name:
  "Upgraded one to Imperial Archer." On a troop with a single path, U upgrades
  directly, no preview needed.

Prisoners are different by game rule: they can never be upgraded while captive,
which is why their paths always read unavailable. Recruit them into your party
first (U when the row says "recruitable now"), let them earn experience, and
upgrade them then.

Prisoner stacks read their real readiness: "3 recruitable now" means U will recruit
one into your party right away, while "none recruitable yet" means they need more
time in your keeping first. Prisoners become recruitable gradually as days pass and
battles are won, a game rule called conformity; check back after traveling. Note:
the loot screen after battles is the same screen as trading and reads the same way.

## The message log

The game also writes small feedback lines to a log in the corner of the screen:
why a panel key refused ("You cannot open the clan screen right now"), relation
changes, quest progress notes, and battle notices. These lines are read
automatically as they appear, without interrupting what you are doing. Pressing
a refused key repeatedly speaks the refusal once, not once per press.

### Reading the log back: the event log

T, Y or either Enter key opens that log in full: on the campaign map, also while a
settlement's or an encounter's menu is up there, and while you walk in a scene. The
game calls it the event log. You hear "Event log", and then:

- Down and Up read the messages, newest first. End jumps to the oldest, Home back to
  the top.
- The first row is the panel's one checkbox, "Combat Log: on" or "off", and Space
  flips it. It is the same switch as the game's Report Damage option. While it is on,
  the game writes every hit you deal or take in a fight into the log: the damage and
  its kind, a head shot, a blow to your horse, a fall, and details such as the body
  part hit and what the armor absorbed. Those lines are read as they come, like every
  other line, which in a large fight is a lot of speech. While it is off, the game
  writes none of them.
- Enter or Escape closes it. "Event log closed." tells you the keyboard is yours
  again: while the log is open the game ignores every other key, so your character
  does not move and the map does not respond.

On a settlement menu, then, Enter is the game's key for this log and not a way to
choose: Space chooses. Enter on one of the mod's own screens does not reach the log.

Nothing can be typed there in a campaign. T and Y are the multiplayer chat keys, T
for everyone and Y for your team; in single player both simply open the log, as Enter
does. If you would rather the three keys did nothing, switch off "Enable Event Log"
in Options, on the Gameplay tab under User Interface. New messages are still read as
they arrive, but the game then keeps no history to read back.

## Loading screens

When the game puts up its loading screen (continuing or loading a save, entering or
leaving a scene, starting a battle) you hear "Loading." The screen itself is only a
picture and the game's logo, with no text and no progress bar, so there is nothing
more to read and no way to tell how far along a load is. The end of a load is not
announced as such, because what comes next says its own name: a menu its title, the
map "Campaign map", a scene its navigation line.

## Event news banners

The game shows quick news banners in the center of the screen: "You have met" a
new character, quest outcomes, towns falling to factions, and similar campaign
events. These are read automatically as they appear, at a priority that never
interrupts what you are doing. When a character announces one, their name leads:
"Ellea: You have met Ellea the Wanderer." Nothing needs pressing; the banners
fade on their own.

## Feedback sounds

Successful activations through the mod play the game's own button click, so a press is
always audible even before speech confirms it. Actions the game handles natively (Enter
to complete a trade, Delete on a save) already carry their own sounds, as do world
effects like coins and equipping.

## The mod's options

The mod has an options screen of its own. It opens wherever you are in the game: at the
main menu, on the campaign map, in a scene.

- **Ctrl plus F11** opens it: "Bannerlord Access options", then its keys. The same
  keys, or Escape, close it: "Options closed."
- **While it is open the game stands still and gets no keys.** The mod takes the
  keyboard the way the game's own dialogs do, pauses a running game the way they do,
  and gives both back when the screen closes. Nothing you press on the screen can
  reach the game.
- **Down and Up** move through the options. **H** jumps to the next section, Shift
  plus H to the one before.
- **Space** switches an option on or off. **Left and Right** choose: on a switch Right
  is on and Left is off; on a sound they step through the sounds, and you hear the one
  you land on.
- **Period** explains the option under the cursor, with its default and with when a
  change takes hold.
- **A change holds at once and is saved at once.** There is no save step and nothing
  to confirm. Where a change takes hold only later, the screen says so: "It takes
  effect in the next scene."
- The last row is "Close".

The options, section by section:

- **Sound**
  - Path beacon: on or off. The same switch as Ctrl plus M in a scene.
  - On course sound, Off course sound, Behind sound: which of the mod's three cue
    sounds the path beacon plays for each: the tick, the ping or the knock. They start
    as tick, tick and knock.
  - Sweep sound: which of the three a sweep plays for each thing around you (Slash in
    a scene). It starts as the ping.
  - Sound rendering: how the mod's sounds are placed around you. "Headphones, the
    sound library's ear data" is the most lifelike, and what the mod started with.
    "Headphones, the mod's own head model" is simpler: left and right differ more when
    a sound is only a little to one side. "Speakers, plain stereo" is for speakers. A
    change takes hold the next time the game starts. F11 then says which one is on:
    "binaural", "binaural with the mod's own head model" or "stereo".
- **Scenes**
  - Start in first person: off at first. The game starts every session in third
    person and has no option of its own for it. With this on, the mod switches to
    first person once, as the first scene of a session begins, and says "First person
    view." R still switches at any time.
  - Arrow turn, one press: how far one press of Left or Right turns you in a scene,
    from 5 to 45 degrees. It starts at 15.
  - Arrow turn, held: how fast you turn while Left or Right is held, from 30 to 180
    degrees a second. It starts at 60. With Shift held, both are a third of what you
    chose.
  - Fleet key message in scenes: off at first. On, the game's line about the fleet
    menu is spoken again when U is pressed in a scene.
- **Speech**
  - Board game repeats moves: off at first. A change takes hold the next time the game
    starts.
- **Diagnostics**
  - Attack timing log: off at first. On, the times of enemy attacks near you are
    written into the mod's log, for the work on warning sounds. Nothing is spoken.

Good to know:

- While a dialog of the game is open, the options do not open: "A dialog of the game
  has the keyboard. Close it first." They do not open during a loading screen or while
  the hearing quiz is open either, and each time the mod says why.
- If the screen ever seems stuck, Ctrl plus F11 or Escape closes it, and the game has
  its keys back.
- The Steam achievements switch is not on this screen. It stays in the setup program,
  which explains it and asks first.
- The options are kept in the file settings.txt in the mod's folder (Modules, then
  BannerlordAccess, in the game's folder). The screen reads that file again each time
  it opens, so an edit made by hand shows there too.

## Sound cues: the sound check

Sound cues are being built: short sounds placed around you that say where things are
faster than speech can. The first one that plays in the game is the path beacon, in
the next section; it is off until you switch it on. This section is the check that
the sound part works on your machine at all.

- **F11**, anywhere in the game: the mod opens your sound output and, about a second
  later, says "Sound check ready", with the way it renders: "binaural" is the form made
  for headphones. If something about the sound is not as the mod asked for, a sentence
  starting with "Warning" follows; the log has the details.
- **F11 again**: a tick on the left, then one on the right, with no speech in between
  so nothing covers them. Afterwards it says "Left, then right." Each further press
  plays the pair again.
- If it says "Sound cues are not available", the reason follows. An antivirus that
  holds the new sound library is the most likely one; the rest of the mod is not
  affected.

Good to know:

- The sound output opens in the background, so the game keeps running meanwhile. If it
  takes longer than three seconds, the mod says "The sound output is still opening."
- The mod's sounds have their own mixer. They do not depend on the game's volume
  sliders, and they fall silent when the game stops for a moment (a pause, a loading
  screen) and carry on when it runs again.
- Use wired headphones. Bluetooth headphones add a delay that is too long for what the
  cues will be used for.
- The sound library is OpenAL Soft. It is loaded only when you press F11, open the
  hearing quiz, switch the path beacon on, start a sweep or choose a sound on the
  options screen; a player who never asks for sound never has it in the game.
- While the two ticks of the check play, the path beacon rests, so a tick you hear
  then is the check's.

## Sound cues: the path beacon

The path beacon is a sound that plays where your path leads, so that walking to a
target does not take a key press and a spoken line every few steps. It is off until
you switch it on. Wear headphones.

- **Ctrl plus M** in a scene switches it: "Path beacon on." or "Path beacon off." The
  mod remembers the choice for the next time you play, and the options screen (Ctrl
  plus F11) has the same switch. The first time, the sound
  output opens, which takes about a second. With nothing tracked it says "Path beacon
  on. Choose a target and press Equals to track it."
- **It leads to the target you track.** Choose a target with the brackets and press
  Equals, the key just left of Backspace: "Tracking Tavern, door." The beacon then
  sounds from the next bend of the walking path to it, the very point M would turn you
  to. On the last stretch it sounds from where the path ends, at the target. It stays
  with that target while you browse other things with the brackets; choosing alone
  moves nothing. Equals on another target moves the beacon there, Equals on the
  tracked target stops it, and Shift plus Equals puts the brackets back on it.
- **Where the tick comes from says how you stand to the path.** The tick is the
  beacon's sound, quiet and small.
  - From straight ahead: you are on course. Walk on.
  - From your left or your right: the path leads off to that side, a little or a lot.
    Turn toward the tick until it comes from straight ahead. M does that turn for you.
  - The low knock is another sound: the path is behind you.
  - In its first days the beacon had a third sound, a ping, for off course. It was too
    different a sound for one beacon, and the tick itself now says it by its direction.
  - Which sound plays where is yours to change: on the options screen, "On course
    sound", "Off course sound" and "Behind sound" are each one of the tick, the ping
    and the knock.
- **How fast it repeats says how far the next bend is**: about once a second when it
  is sixty meters away, six times a second when you are almost there. A nearer sound
  is also higher and louder. When you pass a bend, the sound jumps to the next one,
  and "Next: ..." is spoken as before.
- **Turning is heard at once.** When you turn onto the path, a tick answers right
  away from straight ahead, out of its beat, and the same when you leave the path again.
  With the arrow keys: tap until the tick comes from straight ahead.
- **On the last stretch** a target that is above you makes each sound glide upward,
  and one below you makes it glide downward.
- **On a horse** the beacon counts from where the horse is heading, not from where you
  look: a tick on the right means steer right. Press M and you hear the tick come
  around to the front as the horse turns.
- **It is silent** once you have reached the target, while a menu or a dialog is open,
  in conversations, while the game is paused, and while nothing is tracked.
- Speech does not change: every spoken line is there with the beacon on, as before.
- On course means within about ten degrees. Behind begins where the spoken directions
  begin to say "behind you".
- The beacon does not depend on the game's volume sliders. A volume of its own will
  come to the mod's options screen.

## Sound cues: the sweep

The sweep lets you hear what is around you in a few seconds. Wear headphones.

- **Slash** in a scene starts it. It plays the things of the list the brackets step
  through: the category you chose with Shift plus the brackets (enemies, people,
  seats, doors, items, horses), or the first category when you have not chosen yet.
- **One sound for each thing, one after another**, each from where that thing is, five
  a second.
  - First what is ahead of you and beside you, **from left to right**.
  - Then, after a short pause, what is **behind you**, from left to right again.
    Behind is what the spoken directions call "behind you".
- **What each sound says.** Where it comes from is where the thing is. A nearer thing
  is higher and louder. A thing behind you is the duller sound. A thing well above you
  glides upward, one below you downward. These are the signs every sound of the mod
  has.
- **Then one line is spoken**: the category, how many there are, and how many of them
  are behind you. "Neutral: 7 targets, 3 of them behind you." "Hostile: 2 targets,
  both behind you." "Items: 4 targets."
- **Only the nearest twelve are played.** With more around, the line says so:
  "Neutral: the nearest 12 of 23 targets, 4 of them behind you."
- **For names and distances, use the brackets afterwards.** They step through the very
  list you just heard, nearest first.
- **Slash again** starts the sweep over, from a fresh look.
- **Each sound is placed at the moment it plays.** If you turn while the sweep runs,
  or a person walks on, each sound still comes from where its thing is then.
- **The path beacon rests while a sweep plays**, and ticks again when the line is
  said.
- **The first sweep of a session opens the sound output**, which takes about a second;
  the sweep starts when it is there. If the output is not there within four seconds,
  or cannot open, you get the line without the sounds.
- The sweep's sound is the ping. "Sweep sound" on the options screen (Ctrl plus F11)
  changes it.
- It ends without a word when a menu, a dialog or a conversation opens.
- On a horse, left and right count from where the horse heads, as every direction
  does.
- With nothing in the scene it says "No navigation targets.", as the brackets do.

## Sound cues: the hearing quiz

The quiz finds out whether the cue sounds tell you where something is. It is a screen
of the mod at the main menu, the one place where no key belongs to the game. Wear
headphones, and switch NumLock on.

- **Shift plus F11** at the main menu opens it: "Hearing quiz", then how it works. The
  same keys, or Escape, close it. Away from the main menu it says "The hearing quiz
  opens at the main menu."
- **The numpad is a compass.** The key that lies in a direction on the pad stands for
  that direction: 8 ahead, 9 ahead and to the right, 6 right, 3 behind and to the
  right, 2 behind, 1 behind and to the left, 4 left, 7 ahead and to the left.
- **Practice**: press a compass key. The sound plays from that direction, three times,
  and its name is said afterwards, so that speech never covers the sound. 5 plays once
  around you, starting ahead and going to the right. 0 says what it is for.
- **The rows**, with Down and Up: "Sound" (Left and Right choose the ping, the knock
  or the tick, and you hear the choice), the practice row, "Start the scored round",
  the result of the last round once there is one, and "Close the quiz".
- **A scored round**: Enter or Space on "Start the scored round". Forty sounds, five
  from each direction, in an order drawn by chance, and no words. Press 5 for the first
  sound. Answer with a compass key, and the next sound comes by itself. 5 plays a sound
  again. **0 is for a sound you cannot place**: it is counted by itself and is never a
  wrong direction.
- **At the end** the quiz says how it went: how many were right, how many within one
  step of the truth, how often ahead and behind were mixed up, which direction was the
  hardest and what it was mostly taken for. Two marks were fixed before any round was
  played: nine in ten within one step, and ahead mixed up with behind at most one time
  in ten. The quiz says whether they were met.
- Every answer is written into the mod's log with where the sound really was. That is
  how the sounds get tuned: nobody has to remember or report numbers.
- Sounds in the quiz are five meters away and level with you. Height, distance, and the
  two ways of rendering for headphones come in later forms of the quiz.

## Testing status

Everything in this guide is built and passes the mod's offline tests, but some of it has
not yet had its first in-game check with a screen reader. If you are testing, these are
the parts to try first, newest first:

- The sweep: in a town or a tavern, press Slash. You should hear one ping for each
  thing of the first category, from left to right, then after a short pause the ones
  behind you, and then a line such as "Points of interest: 5 targets, 2 of them behind
  you." Switch the category with Shift plus a bracket (to "Neutral", the people) and
  press Slash again. Then check a few of them with the brackets. Things to tell me:
  whether the sounds were where the brackets then said the things are, whether five a
  second is too fast, and whether the pause before the ones behind you is clear.
- The sweep with the path beacon on: track a door, and press Slash while the beacon
  ticks. The ticks should stop for the sweep and come back when its line is said.
- In a battle: Backspace opens the game's order panel, and the mod now reads it:
  "Orders open", a card for each formation with its number, its troops, morale,
  ammunition and captain, then the order groups with their keys. An opened group marks
  what the selected formations are doing ("Charge, active"). An order you give is said
  in the game's own words ("Infantry, Archers: Charge"). Backspace again: "Orders
  closed." Ctrl plus O reads the cards at any time. None of this has been in a battle
  yet.
- Arrow turn: on the options screen (Ctrl plus F11), under Scenes, set "Arrow turn,
  one press" to 30 degrees and "Arrow turn, held" to 120, close, and turn with Left
  and Right in a scene.
- Sound rendering: on the options screen, under Sound, set "Sound rendering" to the
  mod's own head model, restart the game, and press F11: it should say "binaural with
  the mod's own head model". Then walk with the path beacon: tell me whether a path a
  little to one side is easier to tell from straight ahead than before.
- The keys that changed places: Ctrl plus F11 is the options screen now, and Shift
  plus F11 the hearing quiz.
- The mod's options screen: press Ctrl plus F11 at the main menu ("Bannerlord Access
  options", then its keys). Go Down through the rows, press H from section to section,
  Space on a switch, Left and Right on a sound (you should hear each one), Period on a
  row, then Escape ("Options closed.", then "Main menu"). Then the same on the
  campaign map and in a scene: the game should stand still while the screen is open,
  no key should reach the game, and after Escape everything should carry on as it was.
  If anything seems stuck, press Ctrl plus F11 again. Things to tell me: whether the
  game ever reacted to a key while the screen was open, and whether anything was
  different after it closed.
- The beacon's sounds: on the options screen set "Off course sound" to the ping,
  close, and walk with the beacon. Off course should be the ping again; set it back to
  the tick the same way.
- Start in first person: on the campaign map, switch it on on the options screen ("It
  takes effect in the next scene."), close, and walk into a town or a tavern. "First
  person view." should be spoken as the scene begins. Later scenes of the same session
  leave the view alone, and so does R.
- Tracking: in a town, choose a door with the brackets. Nothing should sound yet.
  Press Equals ("Tracking Tavern, door."): the beacon starts. Browse other targets with
  the brackets: the beacon should stay with the door. Shift plus Equals should put the
  brackets back on the door, and Equals on the door should say "Tracking stopped."
- The path beacon with one sound: the tick should come from straight ahead when you
  are on course and from a side when the path leads off, a little or a lot; behind is
  still the knock. Things to tell me: whether you can tell on course from a little off
  course by the direction alone, and whether the extra tick at the moment you cross
  onto the path helps or confuses.
- R: it should say "First person view." or "Third person view."
- On a horse: the spoken directions and the beacon should agree ("left, 40 degrees"
  and the tick on your left). After a horse's turn with M ("Horse on course."), press
  Period: it should read straight ahead.
- In a fight, the first bracket press should land on the nearest enemy, under
  "Hostile"; in an arena the spectators are "Neutral" and the fighters "Hostile".
- The hearing quiz again, if you like, with the tick or the knock in its Sound row.
- The sound check: press F11 at the main menu ("Sound check ready, binaural..."),
  then F11 again and listen: one tick on the left, one on the right, then "Left,
  then right." Tell me whether left was left, whether anything crackled, and how
  loud the ticks are beside NVDA. Then the same inside a town.
- Horses, corrected after the first try in a town: choose one in the Mounts
  category of the bracket list and walk to it with M. The directions now end at
  the horse's side, and "Reached Rouncey." comes only where the game lets you
  mount, so F right after it should say "Mounted Rouncey." Also try stopping short
  on purpose: Apostrophe should read "Rouncey, too far to mount, come to its
  side", and F "Rouncey is too far to mount, 1.8 meters. Come to its side." While
  riding, Apostrophe on a moving horse ("stop to dismount"), then on a standing
  one ("Dismount") and F; "Dismounted."
- The event log must not open by itself after you dismiss a story notice with
  Enter, leave the pause menu with Enter on "Return to the Game" (the pause menu
  that appears whenever the game window loses focus counts), or start a battle
  with Enter on Ready. Enter on a town menu does open it; Space is what chooses
  there. With the "Combat Log" row on, a fight: every hit you deal or take is
  spoken with its damage. (Reading the log with T, Y and Enter, flipping that row,
  "Loading." and a companion reading "following you" were confirmed in the field.)
- A weapon's mode: with a javelin, a throwing axe or a long sword in hand, press X
  ("One Handed Polearm mode.", and X again "Javelin mode."); X on a weapon with
  one use ("No other mode."). U does the same, and in a campaign scene the game
  also answers every U with its fleet message.
- The heading key beyond the clan screen: on the character sheet, the inventory and
  the party screen (where H lands on the first entry of each roster), and typing a
  name with an h in it (a clan name, a save name, the encyclopedia search), which
  must not speak anything extra. (The key on the clan screen, "submenu" after
  entries that open another list, people naming whom they do something with, your
  own seat with "Get Up" in the nearby list, and the board game saying the
  opponent's move before "Your Turn" were confirmed in the field.)
- A person waiting at a spot reading "standing" (the Tavern Maid read "busy"
  before), someone on the way into a seat reading "sitting down", and a seat that is
  not a chair being named ("sitting on a log").
- The setup program as a single file: download it by itself, run it, and press
  "Install or repair the mod" (it should say it is downloading, and if an
  antivirus holds the file, that the download was interrupted and that it is
  trying again), then "Check for updates". Making Steam's Play button start the
  game with the mod has not had its first try on a player's own Steam either.
- From the round before: F at a busy person from behind ("Tavern Keeper is busy,
  cooking. Come around to face them."); closing the pause menu over a conversation,
  which should say "Conversation"; coming back to a town menu after a walk through
  the tavern, which should say its title; an encounter's menu starting straight
  with its description. (What people are doing in place of "busy", F following your
  latest choice from either list, the board game saying a move once, menus without
  the word "Menu", and the notice when you press a movement key while seated were
  confirmed in the field.)
- The game's own prompt on what you have not looked at yet: an item's actions and
  amount ("Bodkin Arrows, 23 of 30, Fill"), a horse, ", busy" on someone sitting
  or working whom you are not facing; F on an item or a horse the game refuses
  saying the game's reason. (People, seats and doors,
  and the Apostrophe list saying what F does with each choice, were confirmed in
  the field.)
- The Apostrophe reason for someone busy from behind ("Tavern Keeper, busy, come
  around to face them"), and F at her from behind saying "Tavern Keeper is busy.
  Come around to face them." once, not "busy, busy".
- Closing the pause menu over a conversation with "Return to the Game". (Escape
  opening it, and a greyed-out candidate's reason right after its name, were
  confirmed in the field.)
- From the round before: the selection popups other than roles saying "Done." or
  "Canceled." (Seats naming who sits on them, conversations saying "Conversation"
  once, and the role popup's Enter and Escape words, were confirmed in the field.)
- Two rounds back: the clan screen's member, fief, workshop, alley and supporter
  panels, the wage limit, and the governor button. (The party panel with its roles,
  Left back to the same entry, "Create New Party" with its reason, and the board
  game's turns without the title were confirmed in the field.)
- Three rounds back: on the clan screen, Space on your own party or your own
  name says "No action here."; encyclopedia facts read "Culture: Khuzait"; the
  character sheet's role row reads "Surgeon" and a skill's details say "Governed by
  Vigor". (The board game from the seat, the statuses while cycling, "Center, door"
  and the new save line were confirmed in the field.)

- After the game's update to version 1.5.7: the campaign start screen (Sandbox from
  the main menu: Space on a start, Enter, the advanced options with Left, Right,
  Space and Period), and talking to a clan member who is not selected with Space.
  (Party roles through the candidate list, a travel event's outcomes with their
  chances, and traits with their effects were confirmed in the field.)

- In taverns: F on a chosen door; "The seat is taken." beside an occupied seat and
  ", reserved" on a seat someone is walking to; a two dimensional board with edges on
  both axes; a dice game; and Konane's removal opening. (The list itself, F sitting
  on a chosen seat and talking to a chosen person, standing up with F and staying up,
  and Mu Torere as a three by three with "B2, center" were confirmed in the field.)
- A troop's encyclopedia page: the "Upgrades to" and "Upgrades from" rows, and
  Ctrl plus Period on a prisoner row (the page opens, or the mod says why not).
- The map lookup's newest shape: the one-line readout after a pan, Period's details
  (the terrain's travel penalty, the nearest settlement, your party's speed
  breakdown), Shift plus G on a spot and on your party, and PageUp and PageDown
  zoom.
- The Manage Troops popup before a hideout assault.
- The price cue words once a Trade perk colours prices.
- The encyclopedia's bookmark row and the "bookmarked" flag on category pages.
- The battle deployment screen's finer controls: the per-row hints, Ctrl plus Space
  for hero troops and captain removal, troop shares when two formations hold the
  same type, and Period on rows. Its basics (selecting, captaining, Ready) are
  confirmed.
- A travel event arriving together with a settlement menu, the "prisoners cannot
  upgrade" explanation on Left or Right, and the barter table's Shift gold steps.
- The tournament lobby.
- The setup program's Steam button on your own Steam, and its update check once a
  release is published.
- The kingdom screen, elections, and army management, once your character joins a
  kingdom.

Everything else in this guide has been played through and confirmed.

## What is not done yet

- The deployment screen's per-formation troop filters (shield users, spearmen,
  thrown weapons, heavy armor); everything else on that screen is narrated.
- The encyclopedia's filters and sorting, and the full troop tree beyond a troop's
  direct neighbours.
- In board games: Seega's blocked-pawn removal stage and Puluc's stacked pawns.
- Persuasion's progress pips (how many arguments have landed) are not counted yet;
  the per-argument chances and the last verdict are.
- The clan screen's remaining extras: renaming the clan and the banner button, the
  party troop lists behind each troop type, and sorting the lists.
- Spectator controls after falling in battle.
- Riding: mounting and dismounting are spoken and can be done from the nearby list,
  and the game's own keys steer the horse, but nothing else about being on
  horseback is narrated yet (the horse's speed and health, couching a lance).
- Terrain inside missions (slopes, water, footing) is not read yet; the map lookup
  covers the campaign map only.
- Board games with special pieces name none of them yet (Tablut's king reads as a
  pawn).
- The banner editor announces itself but its design controls are not narrated; Enter
  accepts the default banner.
- Sound cues beyond the path beacon and the sweep: things around you that sound by
  themselves as you move, what is in the way, and warnings for attacks. They are the
  next steps of the sound work.
- More rows for the mod's options screen: the path beacon's own volume, how wide "on
  course" is, and a balance between the two ears.
- On the campaign start screen, typing a world seed (it can be randomized with Space).
