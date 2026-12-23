# Decisions on keys

The part of `docs/DECISIONS.md` for keys: the owner's rulings and the proposals they refused, one line each, with the round that holds the reasons. Open this before proposing a key, or a change of one. What the game itself does with a key is in `docs/KEYS.md`, and the plan for the keys in `docs/INPUT-SYSTEM.md`.

## In general

- Actions pressed all the time get free keys without a modifier. Rare status keys may use combinations. [2026-07-17]
- The mod is stable enough now to take over one of the game's own keys where that fits. Each case is still put to the owner. [122]
- An input system is built in stages: every key of the mod's gets a name in one catalog; then keys a player can change, the game's own keys, keeping a key from the game, modes, and other keyboards. `docs/INPUT-SYSTEM.md` is the plan. Each later stage starts on the owner's word. [146]
- A key is kept from the game by one filter in front of the object that the game asks for every key. A critical review weighed eight ways and came to it. A patch for each case stays for the smithy only, and each key that is taken is still put to the owner. [146]
- A key's spoken name follows the player's keyboard, and the key stays where it is. The owner's word of round 146. The assistant's, and easily undone: the digits stay digits on a French keyboard, which writes them with Shift; the key with the hyphen is "minus", as on the mod's rows before, and never "dash"; a keyboard of another script keeps the words of a US one; hints follow too, "minus searches" for "Slash searches" on a German keyboard. [164]

## Anywhere

- The options screen is on Ctrl plus F11, the sound check on F11. [111]
- The hearing quiz is on Ctrl plus Shift plus F11, the owner's choice; Shift plus F11, its key since round 111, does nothing. [120]
- Alt plus Tilde opens a console of the mod's own, which speaks, in the place of the engine's silent window. The keys are that window's: Enter runs, Tab completes, Up and Down bring back earlier commands; PageUp and PageDown read the answers. A row of the options screen gives the engine's window back. The owner's choice. The assistant's within it, and easily undone: a group of commands is said as one and Enter goes into it, five lines of a long answer, and the game paused meanwhile. [149]
- The mod's options screen has tabs: a first row where Left and Right switch the tab, and Tab and Shift plus Tab from anywhere. They are Sound, Scenes, Speech and Diagnostics. The screen opens on the tab used last in the session, the first time on Sound. [146]

## On any menu or screen

- Option categories switch on Tab and Shift plus Tab. [2026-07-16]
- Conversation answers are chosen by number. Space and Enter stay the game's "continue". [2026-07-17]
- Ctrl plus Space is the alternate action, and so is U. U stays the game's on screens inside a mission. [70] On the party screen, in the inventory, in a trade and in the Manage Troops popup Ctrl plus Space moves the whole stack, as the game's Ctrl does with the mouse, and the alternate action is on U alone. [147, 164]
- On a row without a second action Ctrl plus Space says "No second action here.", and U says nothing, since it is typed into text fields too. In a talk, where Space is the game's, and while a search is typed, Ctrl plus Space is silent as well. The assistant's, and easily undone. [164]
- On the party screen Left, Right and U on a hero's row are the buttons of their card, "Talk" and on a captured lord "Execute Prisoner", as on a troop's row they are its upgrade paths. U does the one heard last, and one alone at once. What was heard counts only while the cursor stays on the row, on a hero's and on a troop's: the owner's word, as is that no key is new. The assistant's within it, and easily undone: a grey button reads "disabled" with the game's reason, and Period reads the tooltips of all the card's buttons. [159, 160]
- On an offer of marriage "Decline" and "Accept" are the last two rows, and Enter is the mod's alone, for the row the player is on. Escape opens the pause menu there, as on the open map, where the game declines at once. The owner's word, their second on Escape: a question before it declined was built first. The assistant's within it, and easily undone: each answer is said, "Offer accepted." or "Offer declined.", since the game says nothing. [160]
- In the choice of an heir Enter stays the game's, on every row: it asks "You will play on as Ira. Are you sure?" Escape does nothing there, as in the game. [160]
- On a child's education Escape goes back a page, as in character creation. On the first page it leaves without a choice, and the notice stays in the list: the owner's answer. The game's menu, in which saving, loading and the options are grey there, no longer opens. The mod says "Left for later. Its notice stays on the map." [160]
- Right arrow means "open a submenu". It is never used to step through things inside a text. [98]
- An arrow that is held goes on: through the rows, and along an amount or a slider, also in a trade. The owner's wish. The assistant's, and easily undone: the pace, which rows take one step a press, Up that stops at the first row, and the row read again on letting go. [149]
- While a battle's deployment screen is shown, Enter is the mod's alone, kept from the game by the filter: the Enter that began the battle also opened the game's event log. T and Y still open it. [150]
- On the settlement panel and the encounter panel Enter is the mod's alone, and acts on the row as Space does. The game's event log no longer opens with it there; T and Y still open it: the owner's answer to Q56. [119, 158]
- Ctrl plus Period on a party of the encounter panel opens its leader's page, as the game's click there does, and Space there has no action. The assistant's, and easily undone. [164]
- On the kingdom screen, the clan screen, the quests screen and the town management screen Enter acts on the row as Space does, and Escape closes. The game closes all four with either key. The owner's answers. The assistant's within them: over the popups of the first two Enter stays the game's Done, in the town's list of governors it chooses, since the game's would close the whole screen, and where no key can be kept from the game it stays the game's on these screens. [162, 163]
- Escape in a barter calls it off in a scene too, as on the map: the owner's word. [155]
- Enter on a barter's gold asks for the amount, which is typed; the steps stay 1, 100 and 1000, without one of 10,000. The owner's word. The assistant's within it: the game's own text dialog, an empty box, the row's words as its title, and both numbers in full, "43125 of 9550000", where the row had the screen's short ones. [158]

## In the smithy, the encyclopedia, character creation and a text box

- In the smithy, Enter does what Space does, on the focused row only, and the game's own Enter no longer forges. Shift plus Enter is the instant forge, the owner's own addition. In the window with the finished weapon Enter stays Done. [122]
- In the encyclopedia's search, Slash still types into the game's own box, and every page has the row Search at the top of its list, which opens it as well: the owner's ask. Down goes to the results and Enter opens one; Right opens no result, by the owner's word. Without a match, Up and Down say what was typed, without the hint, the assistant's choice. [150]
- In character creation a name is a row: Space on it opens the game's own dialog for a name, with the name in it. Enter keeps the new name, Escape the old. The dice beside the hero's name is the row "Randomize". The same for the clan's name. [150]
- In a text field of the game's the arrows are the game's own keys, and the mod says where the cursor went, as NVDA does: the letter it lands on, and "blank" past the last; with Ctrl the word from there; with Shift what came into the selection or went out of it; with Ctrl plus A the whole text. A key that moves nothing says where the cursor stands again, the assistant's choice. Up still reads the box again. The rows behind give way to these keys, so in the encyclopedia's search Right no longer opens a result. This is the game's cursor, not the mod stepping through a text. [150]
- In a text field Home and End are the mod's, by the owner's answer to Q79: Home puts the cursor at the start and End past the last letter, at once, at any frame rate, and Shift with them, the left or the right one, selects from the cursor to there. The game's own Home and End move one letter first, and jump only right after an arrow or at more than about 66 frames a second. The filter keeps them from the game while a field has the keyboard; with the filter switched off, the mod's jump still overrides the game's move. A candidate for the options screen. [151]

## On the campaign map

- The status keys are F1 to F4, on the map. They are not taken over in scenes. In character creation F1 and F4 read the panel that adds up the choices, and F2 and F3 rest: the game keeps the hero at 2 in every attribute until creation ends, read from its code, v1.5.7. [86, 91, 150]
- Shift plus G is the map click. [86]
- While you are held prisoner and the menu has nothing to choose, Space and the map's keys that read or look are the game's and the map's: Space pauses or runs time, 1 to 3 its speeds, and the brackets, M, Period and the zoom read the map. G, Shift plus G and Home say the game's reason. The owner's word: what a sighted captive can do works for the mod's players too. [152]
- On the campaign map Period reads the details of what the player turned to last: a destination after a bracket, a category key or M, the ground after the camera moved. Ctrl plus Period opens the destination's page. The owner's word; Shift plus Period stays free. [158]
- Slash on the campaign map opens the list of the map's notices. While the player is in an army it opens a short list of the two, the notices and the army's panel, and both rows stand there always. From a menu it goes on to the same, behind the menu's panel: to the notices while there are any, in an army always. The owner's choices. Space is the game's click on a notice, U its right click. Where the right click refuses an offer or gives up a call to war, U asks first: the owner's word. [158, 160]
- That a menu's Slash opens the short list too, and not first the notices and then the army's panel, is the assistant's choice within it, and easily undone: a member of an army is in a menu nearly all the time, and so Slash means the same everywhere. [160]
- In a menu that waits, Space on an option belongs to the mod alone: it chooses the option or says why it cannot be chosen, and time stays as it is. The owner's word. On the menu's text, and where a menu has no options, Space stays the game's time key and is answered. 1, 2 and 3 stay the game's there and are answered. [158]
- In every menu over the map Ctrl plus M turns to the map: the mod says "Map.", and every key of the map that reads answers. Ctrl plus M again leads back to the option the player was on, and says it. The turn is the owner's idea. Built for the menus that wait, and by the owner's answer to Q101 for the others too: in a town's first menu the player hears who is near before they leave. [158, 159, 162]
- Its key is the owner's word of round 162. Until then it was Shift plus Tab, their choice over Tab, which chooses the way out: twice Tab would end a siege. In a scene Ctrl plus M stays the path beacon's, by their word too: a menu and a scene never have the keys at once. [158, 162]
- On the map that the player turned to, Space, 1, 2 and 3 run and pause time where the menu waits. In any other menu the game takes none of them and time stands: the turn says "Time stands still.", and each of these keys "Time stands still in this menu." [158, 159]
- By the same rule, and the assistant's choice within it: on that map the menu's own keys rest and say so; G, Shift plus G and Home say the game's reason, or "Not while a menu is open." where it gives none. Enter still opens the game's event log there, and the log ends the turn. The turn also ends by itself with the menu, or as something else comes over it, and the cursor is then on the menu's text, where Space chooses nothing. [158, 159]
- Where the game puts another menu in place by itself, as when a raid is over, and Ctrl plus M is the player's first key after that, the key reads the new menu, and the next press turns: they meant the way back, or have just cut off its words. In a menu that they chose, and in one that came up from the open map, the first press turns. The assistant's choice. [159, 162]
- The turn never acts together with the game, whatever key a player gives it. Where the game reads that key too, as F5, the mod keeps the press from it. Where it cannot, the turn is neither offered nor named, and the press is the game's. On Ctrl plus M it is there in any case: the game reads M nowhere in a menu. How it is judged is the assistant's choice. [158, 162]
- Shift plus Tab in a menu of the map is left to the game, for which it is Tab: it chooses the way out, and on the question behind a siege's "Leave" the one that ends the siege. The owner's word. From round 158 to 162 the mod kept it from the game. [158, 162]
- Captivity's wait has no turn, since the map's keys reach there as it is, and the turn's key says that. [158, 159]
- While a story notice is up, every key of the screens and of the map rests and says so, as nothing behind it can be done with the mouse either. Enter closes it, Ctrl plus O and F1 to F4 read. The mod's options do not open over it, as the console and the notices did not. The assistant's choice. [158]
- A story notice that asks, such as before a lord is executed, is answered with the arrows and Enter: Down goes to "Forget It", then to "Execute Him", and Enter or Space presses the one the player is on. Before one is chosen they press none and say so, so an Enter out of habit executes nobody. Escape is always "Forget It". The owner's word, over an Enter that executes at once. [159]
- Within that word, the assistant's choice: a notice with one button has it on Enter from anywhere and on Space only on its own row, and a second Enter closes the notice. These keys act as they come up. When a notice with buttons is answered, the mod says the name of the screen that is back. [159]

## In a scene

- M snaps onto the path, Comma faces the target, Period repeats the directions. [47]
- Equals tracks the chosen target. Shift plus Backspace was refused: Backspace is the game's order key in battles. [109, 110]
- In a scene, Slash sweeps everything around the player and Shift plus Slash only the enemies. The owner's choice for now; it may change later. [121]
- Pulses have no key of their own: they are switched on the options screen. Ctrl plus Slash was offered and not taken. [143]
- The manual's key reference names W, A, S and D in a scene: the game's keys to walk, and what a press says while you sit. [140]
- Ctrl plus O is the mod's alone in a scene, so the game's taunt wheel does not open with it; a plain O stays the game's. The owner's word, once told what each does. [155]

## In a fight

- Combat on the numpad (7, 9, 8, 5, and 0 to block), with the letters J, L, I, K and H kept beside it. [26]
- The mission's letter keys stayed as they were until the combat mode, which reshaped them in round 148. [90, 148] Keys that can be changed wait until after it. [147]
- The combat mode: while it is on, J, K, L, I and H are the fight's alone; while it is off they are the game's alone; the numpad fights in both. It switches by itself with the game's own mark of a fight, and by a key: Ctrl plus tilde, or one near it. The tilde alone stays the game's. [146]
- While the combat mode is on, P and B are the mod's alone as well, to pick up and to take the next weapon. While it is off they do what they did before, and the game may act on them too. [148]
- The combat mode comes on by itself wherever the player fights: in battles, an arena's rounds, tournaments and brawls, and also where the game's mark is stealth, in a raid on a hideout, while sneaking and in a prison break, and in the fights that have no mark, on the training field and in a quest's duel in an arena. [148]
- A switch of the combat mode by hand holds until a fight begins or ends, or until the scene ends, and the key can be pressed again at any time. [148]
- By the same rules, and the assistant's choice within them: a talk, a barter and a scene that is only watched leave the combat mode as it was; the deployment before a battle is no fight yet; an ambush that is discovered is a fight that begins; after a fall the fight's keys say that you are down while the mode is on, and Ctrl plus Tilde still works. Not asked one by one. [148]
- The combat mode starts switched on. The filter came in one build with it, and measures itself there. [148]
- The combat mode loses its row on the options screen, by the owner's word of round 153, as the Controls tab comes. A scene has modes: regular play, the combat mode, and later the troop deployment, and the Controls tab changes each mode's keys under its own heading. The combat mode comes on where you fight, and Ctrl plus Tilde switches it by hand. The filter's own off switch, for a game update that breaks it, is a line of the settings file. [148, 153]

## Keys a player can change

- A player can change the keys of the mod's actions that work anywhere, in the smithy, on the campaign map and in a scene. The keys of every menu and screen stay as they are, and so do those of the hearing quiz, the console and a text box. [153]
- The keys are changed on the mod's options screen, on a tab of their own, Controls, the fifth, after Speech. One key a row; an action with keys of its own in a mode has a row for that mode too. [153]
- A key chosen that another action of the mod's has: a warning says so and asks. Enter gives the key, and the other action then has no key; Escape keeps both as they were. Backspace puts a row's key back, and a row "Put all keys back" asks first. [153]
- A key chosen that the game reads where its action works holds, after a warning in the game's own words. It is then the mod's alone there and never acts twice; the game's action has no key there until the game's options give it one. [153]
- The game's own keys come onto the Controls tab as well, after it, so that a player can give the game's Drop Weapon another key than G. [153]
- A new key for one of the game's actions is changed and kept as the game's own Keybindings tab does it, in the game's own key file: the game's tab shows it too, and it stays without the mod. The two ways were weighed against each other first. This replaces round 146's rule that the mod never changes the game's keys. [156]
- A key that another action of the same group of the game's has is swapped, as the game's own tab does, after a question that names both. [156]
- Backspace on a row of the game's puts its keyboard default back, and "Put all keys back" puts back the game's keyboard keys with the mod's. A controller's keys are never touched. [156]
- A new key of the game's that a key of the mod's would meet names the mod's key in its question, and on Enter the mod's key has no key, as when another action of the mod's takes it. The owner's word, on Q98. [157]
- Shift or Ctrl alone may be the key of one of the game's, as in the game's own options, after a question. It names the mod's keys held with it where the game reads that key, which then set the game's action off too, and the other side's, which leaves it alone. Alt alone holds at once: no key of the mod's uses Alt. The owner's word, on Q97, after a deeper look; round 157's record has the ways weighed. [157]
- A player may choose F10 and the numpad's plus, minus, star, slash and period, which NVDA leaves alone while NumLock is on. Insert, F12, Delete and Backslash stay out; Backslash is the game's Sheath Weapon in a scene. Alt stays out for now: Left Alt is the game's Show Indicators in a scene, and on many keyboards Right Alt comes with Ctrl. [153]
- The keys a player chose are named in a hint as the Controls tab says them, once one of the hint's keys was changed; an action with no key is left out. The seven small choices of the Controls tab stay as built. The owner's word. [153, 155]
