# The game's keys

What the game itself binds, by where the player is, and what it leaves free. Open this before giving the mod a new key: a key the game also reads acts twice, and that has cost more than one round.

This list is the game's side only. "Free" here means free of the game. Whether the mod already uses a key is answered by the catalog of its own keys, `src/BannerlordAccess/Services/KeyActions.cs` with a class for each place beside it, and for players by the manual.

Each fact names the game version it was read on, from the decompiled code. After a game update, search every hotkey category again for the mod's keys before trusting this list.

What the game reads in each place is also a table in the code, `src/BannerlordAccess/Services/GameKeyReads.cs`: a key a player chooses for the mod is judged against it. `docs/BUILDING.md` says how it is renewed after a game update.

## Rules that hold everywhere

- **The game's hotkeys ignore modifiers, with five exceptions.** A game key fires on its base key whether Shift, Ctrl or Alt is held or not. So "Shift plus a game key" is not a free key. The exceptions: on the map the panel keys open nothing while Shift or Ctrl is down; in a scene P opens no party while Ctrl is down; on the party screen P closes nothing while Ctrl is down, though from every other panel Ctrl plus P opens the party; in the smithy Copy and Paste act only with Ctrl; in the order panel Ctrl adds a group to the selection. [1.5.7]
- **A game key on Shift, Ctrl or Alt alone acts as that key goes down.** The zoom in a scene and the map camera's Fast Move start on Left Shift, Show Indicators on Left Alt. Each acts while its key is held, also when another key joins it, and only on its own side: Right Shift leaves an action on Left Shift alone. The mod never takes these keys from the game. [1.5.7]
- **The game reads some keys when they come up, not when they go down.** Enter is one: the confirm key of panels and the event log's key. Escape is another, for the way out of most screens, and Space, for the next line of a talk. A mod action at key-down that closes a screen hands the key's release to whatever has the keyboard next. A mod key that gives the keyboard back to the game acts at key-up. [1.5.7]
- **One layer has the keyboard in a frame.** The mod reads keys raw, whoever has the keyboard. It keeps from the game the keys whose chord names a mode, while that mode is on (`docs/INPUT-SYSTEM.md`, stages four and five), the smithy's Enter, and Enter on a barter's gold. Silence after a key means the game refused it. [1.5.7]
- **A story notice has the keyboard while it is up**, the scene over the whole screen with a few words, and the game reads no key for it. Only the mouse closes it, from two seconds after it came. The map or the scene behind it stands still meanwhile and reads no key, the time keys among them. The one for a new kingdom lets what is behind it run on, and has the keyboard all the same. [1.5.7]
- **One object answers every key read of the game's managed code.** Its static input class asks that object anew at every call, for a game key, a hotkey and a raw key alike. Typed letters do not come that way: the engine hands them to the focused text field as a list of its own. [1.5.7]
- **The game asks for its keys in every frame, whether one is down or not.** Before the frame it asks for each key of the layer that has the keyboard whether it went down, and after it whether it came up. A key counts as released only where its press was seen: a press that is kept from the game keeps its release from it too. The same holds for each layer: one that takes the keyboard forgets what was down before. So a dialog that opens as Enter comes up is not confirmed by that Enter. [1.5.7]
- **The game's key codes are positions on the keyboard**, on every layout: the engine's window takes the place from the key's own message. Read from the engine's library. The game names a key by the code that Windows has for that place, so its letters and digits are right on every layout, and many of its signs are not: for the key Ü of a German keyboard its options show ";", for Ö "~", for the plus "=". [1.5.7]
- **A player can move the game's keys** on its options screen, on the key binding tab, which takes the first key that comes up. A game key has one keyboard key. A clash inside one group swaps the two keys and says so. The bindings are saved with the options, into the file `BannerlordGameKeys.xml` in the game's own folder for configurations. Only the game keys move: its hot keys, such as Escape, Enter, and Q, E, A and D on panels, keep the keys its code gives them. U, the fleet's key, cannot be moved while the game's naval module is not there. [1.5.7]
- **The game's key binding tab writes back every key it shows** when Done is pressed, changed or not. A key moved elsewhere while the tab is open goes back to what the tab shows. For the keyboard, the tab lists only a key that has a keyboard key to start with. The game writes its key file in its next frame, once any code asks for it. [1.5.7]
- **The engine has two hotkeys of its own on the tilde**, beneath the game's managed code. Left Alt plus Tilde opens and closes its console. Left Ctrl plus Tilde is the second, and no effect of it was found. In the frame in which one of the two goes down, the engine hides the whole keyboard from everybody. So nobody sees the tilde go down, and in the next frame it is held. The right Ctrl and the right Alt are no part of them. [1.5.7]
- **The engine's console takes the whole keyboard.** While its text field has the focus, the engine hides every key from the game, and from the mod where it reads through the game. Nothing of the game tells that it is open. Its keys are its own: Enter runs a line, Up and Down choose in a list of earlier commands or of what fits the typed text, Tab takes what is chosen, and the command `close` does what the key does. Only what Windows says of a key is not hidden, `IsKeyDownImmediate`. The mod opens a console of its own in its place. [1.5.7]
- **The game's dialog for a text** reads Left, Right, Home, End, Backspace, Delete, and left Ctrl with A, C, X and V, all in its field. Enter confirms where the dialog has that button, and Escape closes it, both as the key comes up. Tab, Up, Down, PageUp and PageDown do nothing there. [1.5.7]
- **A text field moves its cursor itself.** Left and Right move it by a letter, and go on after half a second; with the left Ctrl by a word, to where the next run of letters, digits and underscores begins; with the left Shift they select as they move. The right Ctrl and the right Shift do neither. The same field serves the dialogs, the console and the encyclopedia's search. [1.5.7]
- **Home and End move one letter first.** In the frame it goes down, Home moves the cursor one letter toward the start, a word with the left Ctrl. In the next frame the field lets go of it, as no arrow is down, and in the frame after takes it up again. End the same toward the end. [1.5.7]
- **Home and End jump only while a clock runs.** Home jumps to the start only while the field's clock for a held key runs: within half a second of an arrow's press, or within 30 milliseconds of its own last move. So, at more than about 66 frames a second, it moves one letter and then jumps; at 60 or fewer it moves one letter at every second frame for as long as it is down, and even a tap lasts a few frames. End the same toward the end. Read from the game's code, not seen in the game. [1.5.7]
- **A focused text field silences only the keys of a screen that asks for it.** The game has no rule for every screen: each asks for itself whether a text field has the focus. The inventory, the smithy, the save screen, the switch between panels and the event log ask; the encyclopedia's Escape does not. Whether the engine hides keys from the game while such a field has the focus is not readable in the managed code. Real focus on the field is how typing survives there. [1.5.7]
- **The numpad belongs to NVDA while NumLock is off.** [observed]
- **Steam's overlay has a key of its own in every game**, Shift plus Tab, unless the player chose another one or switched the overlay off in Steam's settings (Valve's documentation, partner.steamgames.com/doc/features/overlay). What the game and the mod see of that press is not known. The mod has the same chord for the tab before. [158]

## The campaign map

- W, A, S, D pan the camera; Shift pans faster; Q and E rotate it. Zoom is the mouse wheel only. [1.4.8]
- The pan stops in the frame in which its last key comes up, with no easing: the point is final then. At the map's edge the camera trembles for as long as the key is down, since the game sets it back and moves it again in each frame. A zoom goes around the mouse pointer once the camera has left the party, so it moves the point. [1.5.7]
- The kingdom screen and the clan screen close with Enter as with Escape, and so do the quests screen and the town management screen, this one from its list of governors too. Over a popup of the first two Enter is Done. [1.5.7]
- The arrow keys steer the party directly. Time runs while one is held. Once it is let go the party waits, and in that time mode the world then stands by itself, without a press of Space. [1.5.7]
- Space pauses; 1, 2 and 3 set the speed. [1.4.7]
- The same four are read under a menu that waits, such as a siege's, with options or without: only a lock on the time mode stops them there, or a wait that has not begun (`MapScreen.BeforeTick`). In any other menu none of them is read, and time stands. The game also stops time in a wait by itself: as an event comes up, and when another party leaves a siege the player is in. [1.5.7]
- F5 saves. [1.4.7]
- The map click is the mouse button only. [1.5.7]
- The notices at the screen's edge have no key of the game's. A click on the picture opens one; a right click, its X or a button of the gamepad puts it away, but for the two kinds that have to be opened. While the mouse is over one, their layer has the keyboard. [1.5.7]
- The army's panel takes no focus and has no key of the game's. It is on the screen whenever the player's party is in an army, beside the open map and under every menu of it. A click on a portrait opens a popup, and time stands still until that closes. A click on the bar of the cohesion opens the army's management, as the panel's button does, for the army's leader alone. [1.5.7]
- Tab is the way out of a menu that is open: as the key goes down, the map's screen runs the option that the menu marks as leaving, "Leave" in a town. It takes no notice of Shift, so Shift plus Tab does the same, and since round 162 the mod leaves both to the game. [1.5.7]
- While a menu is open the game moves neither the party nor the camera: the arrows and W, A, S and D do nothing, and a click on the ground travels nowhere. The camera still turns with Q and E, the zoom works, and the mouse reads whatever it is over. In a wait the time keys work too. [1.5.7]
- The panel keys: B banner, C character, I inventory, N encyclopedia, K kingdom, L clan, J quests, P party, V face. They open nothing while Shift or Ctrl is down. U, the fleet's key, is not read on the map. [1.5.7]
- T, Y and Enter open the event log, on the key's release. [1.5.7]
- Free of the game on the map, read from its code: the brackets, M, G, F1 to F4, Period, PageUp, PageDown, Home, Equals, Slash. M is free in a menu over the map too, with Ctrl or without: the mod turns to the map with Ctrl plus M there. [1.5.7]

## A scene or a battle

- W, A, S, D move; Space jumps; E kicks; Z crouches; CapsLock walks. [1.4.7]
- F is the action key: talk, sit, pick up, mount, use. [1.4.7]
- X changes the weapon's mode. U does the same on a short press; held, it opens the weapon wheel. In a campaign scene U is also the fleet panel's key, and the game answers it with a refusal. [1.5.7]
- G drops; BackSlash sheathes; Numpad 1 to 4 choose a weapon slot; NumpadPlus and NumpadMinus zoom. [1.4.8]
- R switches between first and third person. [1.5.7]
- O is the game's Taunt. Held into a second frame, whatever is held with it, it opens the taunt wheel, which closes as the key comes up. Something happens only where the mouse chose an item of the wheel meanwhile. The taunt's view keeps an edge of its own on the held key. The mod keeps Ctrl plus O from the game since round 155, so the wheel opens with a plain O only. [1.5.7]
- Tab shows the scoreboard as long as it is held, while the battle runs and the player stands. After a fall, and once the battle is over, a press opens it and the next press closes it. Enter leaves a battle that is over only while the board is open; with the board closed it opens the event log. [1.5.7]
- Tilde is the look at one's own character. Held, in third person and with no order menu open, it brings the camera nearer and lets it turn around the character, who does not turn with it. Meanwhile the crosshair is gone, nothing can be focused for F, and a locked target is let go. It is something to look at, and of no use without sight. The game's managed code binds the tilde to nothing else, and reads that game key in five places. [1.5.7]
- Tab is also a scene's leave key, "Leave", unless the scene turns that off: the battle scoreboard's view does, so in a battle Tab is the scoreboard's alone. While Tab is down, the game asks the scene in every frame whether the player may leave; if nothing objects, a hold of 0.6 seconds ends the scene. A scene may answer at once with a question: an arena's practice round asks "Practice Fight. Give up the fight?" and pauses the game, and its Ok ends the scene. [1.5.7]
- The middle mouse button is "Lock target", when that option is on. [1.5.7]
- F1 to F8 are orders, F9 goes back, 0 selects everyone, 1 to 8 select formations. Backspace opens and closes the order panel. [1.5.7]
- T, Y and Enter open the event log, on the key's release. [1.5.7]
- In a campaign scene the panel keys are read too: B, C, I, N, K, L, J, P and U each open their panel or draw "Can't access ... right now!", and P opens nothing while Ctrl is down. One method of the scene's view reads them, one after the other, as a key goes down, and not in photo mode. L and U open nothing in any scene. V is read on the map only. [1.5.7]
- A scene has a mode. In the modes Battle, Deployment, Duel and CutScene the panel keys open nothing and draw the refusal. In every other mode, Stealth too, they open what the scene allows: in most scenes the quests, the character, the party, the kingdom and the encyclopedia, and the inventory in towns, houses and villages. The tutorial's training field refuses them all. [1.5.7]
- The game marks a fight in two ways. Battle: battles and sieges, an arena's practice round, a tournament's rounds, a town's fights, and a hideout's ambush once it is discovered. Stealth: a raid on a hideout with your troops, from start to end with its fights; an ambush before it is discovered; a prison break; sabotage; sneaking into the villa; a stealth zone in a town. So in a raid J opens the quests and K the kingdom in the middle of the fight. The training field has no mark: its mode stays StartUp, as in a tavern or a town. [1.5.7]
- A talk and a barter have modes of their own, and the mode before comes back after them. Nothing sets a tournament's mode back between its rounds. [1.5.7]
- A mode can change twice inside one frame. At the end of an arena's round the game sets StartUp and begins the talk with the arena's master in one go, and the next round can begin out of that talk. So whoever looks at the mode once a frame misses that a fight ended; the game's word at each change, `OnMissionModeChange`, does not. [1.5.7]
- Not marked though it is a fight: the duel in an arena that a quest asks for, such as the one with the suspect of the spy quest. Its mode stays StartUp, as on the training field. All 34 scenes that the game's code opens were gone through for this. [1.5.7]
- A town that the player enters in disguise has no mark either, and is no fight: its guards cannot be killed, and one that catches the player begins a talk. [1.5.7]
- J, K, L, I, P and B are read in a scene by that one method. Beside it, in photo mode H hides the interface and B the people, and with the game's cheats on Ctrl plus H heals you, Ctrl plus Shift plus H your horse, and Ctrl plus K frees the camera. In single player nothing else reads the seven but the game's debug keys. The combat mode rests in photo mode; it keeps the seven from the game whatever is held, so those cheat keys rest while it is on. [1.5.7]
- Free of the game in a scene, read from its code: the arrow keys, the brackets, M, Comma, Period, SemiColon, Apostrophe, Slash, Minus, Equals, Home, End, Insert, Delete, PageUp, PageDown, F10, F11, Numpad 5 to 9, Numpad 0, NumpadPeriod. [1.5.7]

## A conversation

- Space, Enter and NumpadEnter all mean "continue". [1.4.7]
- The digits are free. [1.4.7]

## Panels and screens

- Enter and NumpadEnter confirm; Escape leaves. On some screens both close the screen: the clan screen, the kingdom screen, the quests screen, the town management screen, the arena leaderboard. The mod keeps Enter from the first four for the row in focus. [1.4.8, 1.5.7]
- The options screen: Enter saves and closes, Escape discards and closes. [1.4.7]
- Q and E are the tab keys of panels. They switch the tabs of the options screen, the clan screen, the kingdom screen, the appearance screen and the smithy, and the hero on the inventory and the character sheet. [1.5.7]
- The inventory has no keyboard keys for its filters. [1.4.8]
- The inventory and a trade: A takes everything from the other side and D gives everything of yours, at once. Both move only what the filter shows, and never an item that is locked. A stops at what your party can carry, D at the gold of a town or at what another party can carry. Where not even the lightest fits or the cheapest can be paid, everything goes. In the inventory from the map the other side is the discard pile. [1.5.7]
- The party screen, the inventory, a trade and the Manage Troops popup: Ctrl held moves a whole stack, Shift five. On the party screen and in its two popups both count for upgrading and recruiting a troop too, and in the inventory and in a trade for slaughtering an animal, whose button has no key of the game's. [1.5.7]
- The party screen: Q takes all troops from the other side and E gives all of yours, at once, as far as there is room, and never a troop that is locked. A and D do the same with the prisoners. On the party screen from the map the other side is the dismissed ones, and Enter then lets them go without a question. Escape asks whether to drop the changes. [1.5.7]
- The party screen: F1 is free of the game there. The keys that open its popups for upgrading and recruiting are a gamepad's alone. [1.5.7]
- The party screen's two popups: Enter is their Done and Escape their Cancel, each as the key comes up, and P let go is Cancel too. Where something was changed, Cancel asks first, and then everything is as it was when the popup opened. Q, E, A and D rest there. [1.5.7]
- Recruiting: A chooses every volunteer who can be recruited, as the screen's button for it does. [1.5.7]
- The encyclopedia: Q and E go back and forward, and Backspace goes back; the three are silent while its search field has the focus. [1.4.8] Escape, or N outside the search field, first clears the search's results where they show, and closes only after that. Escape does so in the search field too. [1.5.7]
- The save screen: Enter loads or overwrites the selected save; Delete deletes it. [1.4.8]
- The trade screen: Enter keeps what was traded, Escape reverts it. [1.4.8]
- The deployment screen: its confirm and auto-deploy hotkeys work with a gamepad only. [1.4.8] F1 to F9, the digits 0 to 8 and Backspace give orders there as in a battle, but not while a hero is selected or a type choice is open: the screen has the keyboard then. W, A, S and D move the camera, Space lifts it, Z lowers it. T, Y and Enter open the event log. Escape closes the order panel, then an open choice or the selected heroes, and then opens the pause menu. [1.5.7]
- The smithy: Enter presses the tab's big button whatever the player reads, on the key's release. It forges, smelts or refines at once; in a popup it confirms. The mod's patch keeps that Enter from the game. Q and E switch the tab, also under an open popup. Escape closes the popup in front, then leaves; in the finished weapon's window it means Done. Ctrl plus C and Ctrl plus V copy a design and paste one. F1 is free there. [1.5.7]
- A board game: Escape forfeits. [1.4.8]
- The campaign options, from the map's pause menu: Escape closes, through its Done. The screen reads no other key. [1.5.7]
- An offer of marriage: Enter accepts and Escape declines, at once and whatever the player reads, each as the key comes up. The mod keeps both from the game there: Enter acts on the row, and Escape opens the pause menu. The map's own keys rest under it, and time is locked. [1.5.7]
- The choice of an heir: Enter asks about the one chosen, as the key comes up. Escape does nothing, and opens no pause menu. The event log does not hear that Enter. [1.5.7]
- The end of a campaign: Escape leaves, as the key comes up. It goes to the main menu, and after the main story's victory back to the map. The screen reads no other key, and the event log does not hear Enter there: the mod's Enter presses the row. [1.5.7]
- The last stage of character creation, the campaign options: Enter goes on to the next stage while the game allows it, Escape goes back to the one before. Its one other key is the mouse button held to turn the figure. [1.5.7]
- A child's education: Enter goes on to the next page once an option is chosen, and is Done on the summary. Escape opens the game's menu there, in which saving, loading and the options are grey. The way back a page is a button for the mouse and the gamepad. The mod's patch gives Escape to that button. Both keys act on their release, and only once the scene behind the page is drawn. [1.5.7]
- A barter: Enter proposes, whatever row the player reads, and only once the other side would accept. Escape calls it off. Both act on the key's release. On gold, where Enter asks for the amount, the mod's patch holds the proposal back. In a scene the game's talk under it, though switched off, still hears Escape first and opens the pause menu, and the barter's own Escape then does nothing; the mod's patch keeps that press from the scene. On the map Escape works as it is. [1.5.7]
- A barter: Ctrl and Shift count on the plus and the minus beside an amount, not on what puts a thing on the table. The button over a group, which puts all of it there, has no key. [1.5.7]
- The game's Reset, which drops pending changes on the character sheet, barter and army management, is a gamepad button only. R is bound to the game's Randomize, which those screens do not read. [1.5.7]
- Free of the game on panels, read from its code: Home, End, Slash, Period, U (outside missions), H. [1.5.7]

## Keys that looked free and were not

Each of these cost a round. They are why this list exists.

- Space in conversations: it chose an answer and continued past the reply in one press. [2026-07-17]
- T and Y: they open the event log, which then holds the keyboard. [2026-07-18, 96]
- The arrow keys on the map: they steer the party and leave a flag that undoes every travel order until it is cleared. [23]
- Tab on settlement menus: it leaves the settlement. [53]
- Shift plus Tab there: the same, by the game. The turn to the map had it until round 162. [158]
- U on screens inside a mission: it is the fleet panel's key. [70]
- Enter after a screen closes: its release opens the event log. [96]
- Backspace in battles: it is the order panel's key. [109]
- The letter keys in campaign scenes: they are the panel keys. [89]
