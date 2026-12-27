# Bannerlord Access: Player Guide

Welcome. Mount and Blade II: Bannerlord sets you down in Calradia, a land of kingdoms at war, and leaves the rest to you: fight, trade, forge, marry, serve a king or become one. This mod lets you play it by ear and from the keyboard. It says what a sighted player sees on the screen, in the game's own words, and where others look around, it tells you what is there and which way it lies. What you do about it is up to you.

The guide is long because the game is. You need not read it from end to end. Read "Your first hour", start playing, and come back when you meet something new. Every section stands by itself, so go by the headings, and the last one lists every key by where you are.

The mod is for Windows, with the game from Steam. It speaks through your screen reader, and with a Windows voice when none is running.

## Your first hour

Nine steps, and you are playing. You need not keep them all in your head: each is told in full further down.

1. **Install and start.** The Setup section has the steps. When the game starts you hear "Bannerlord Access ready.", then "Main menu".
2. **Menus.** Down and Up move, Enter activates, Escape goes back. Home reads the screen's own text, End jumps to the last row. Every screen in the game works this way; "Menus and screens" has the details.
3. **One setting first.** Set the game's block assist, as "Recommended game setting for combat" says. Fighting by ear is built around it.
4. **Start a game.** Campaign starts the story, which begins on a training field. Sandbox starts without the story. While you create your character, Space chooses an option and reads what it gives you, Enter continues, and Escape goes back a step.
5. **Your first scene.** The left and right bracket step through the things you can walk to, nearest first. M turns you onto the path to the chosen one; walk with W. Period repeats the directions. F acts on what is in front of you. "The training field" walks you through that first scene.
6. **The sounds around you.** Put on headphones. As soon as you can walk about you hear "First person view.": from now on you hear the scene from where your character stands. Everyone near you makes a small sound of their own, again and again:
   - A soft coo is somebody on no side, such as the people of a town.
   - A chime is somebody on your side.
   - A low growl is an enemy. The nearer they are, the faster it comes.
   - One more sound waits until you ask for it. Choose a target and press Equals: a quiet tick then plays where your path leads, and you walk toward it.
   - If you hear "The sound output is still opening.", there is nothing to do. The sounds join in once it is open.
7. **The campaign map.** The brackets step through destinations, G travels to the chosen one, and Space starts and stops time. F1 to F4 read the date, your party, where you are, and your character.
8. **A town.** Its menu is a list like any other. Slash moves to the panel with the town's numbers and its people. Inside a town you walk as on the training field.
9. **When you are lost.** Ctrl plus O reads the objective or hint that is showing. T opens the game's event log, where every message can be read again. "Troubleshooting" says what to do when the mod is silent.

The sounds are an extra: speech tells you everything without them. If they are too much, Ctrl plus M in a scene switches the tick off, and the row "Pulses" in the mod's options, Ctrl plus F11, the others. The sections on sound say what else each of them tells you.

## Setup

Requirements:

- Mount and Blade II: Bannerlord v1.5.7 on Steam. The mod does not run on an older version of the game.
- The [Harmony Updated](https://steamcommunity.com/sharedfiles/filedetails/?id=3740878109) mod from the Steam Workshop. The original Harmony item only supports game versions up to 1.3.9, so use the updated one.
- A screen reader. NVDA is the only one the mod has been tested with. Tolk, the library that it speaks through, says that it also reaches JAWS and ZoomText.
- ZDSR, System Access and Narrator are out of its reach. With one of those running, or with no screen reader at all, the mod speaks with a Windows voice by itself.

Installing with the setup program (experimental):

1. Download BannerlordAccess.Setup.exe and run it. It is a single file; the link is under "Starting up" on the project's front page. It is a small window of buttons: Tab moves between them, Enter presses one, and everything it says is spoken and kept in a message box you can Tab to and read. Windows may ask before running a program it does not know yet: choose "More info", then "Run anyway".
2. Press "Install or repair the mod". It finds your Steam copy of Bannerlord, downloads the mod, installs it, and keeps Harmony current. If the download is interrupted (an antivirus program may hold a new file for a moment), the program says "The download was interrupted. Trying again." and carries on by itself. Each download is checked against the checksum GitHub publishes for it: one that does not match is not installed, and the program says so.
3. Press "Make Steam's Play button start the game with the mod". Steam reads that setting only when it starts, so the program asks, closes Steam by itself, makes the change, and starts Steam again, about half a minute, once. If you would rather keep Steam open, press "Copy the Steam setting to the clipboard" instead and paste it into Steam yourself: in your Library, right-click the game, Properties, General, Launch Options.
4. From then on, just press Play in Steam. You hear "Starting Bannerlord with Bannerlord Access." and the game starts. Nothing else to click. "Use the normal launcher again" in the setup program puts things back.
5. Press "Check for updates" any time. When a newer version exists, it says so and asks whether to install it, with Yes and No buttons. An update also brings the setup program itself up to date; the new one takes effect the next time it starts.
6. The "Enable Steam achievements" checkbox, off by default. The game turns Steam achievements off whenever an unofficial module is loaded, and this mod is one. Checking the box makes the mod skip that single check, so achievements work as in an unmodified game; cheat detection stays exactly as the game has it, so using cheats still disables them. This is not an official TaleWorlds feature, and turning it on is your own decision. The setting takes effect the next time the game starts; uncheck it and the game's normal rule returns. Since game version 1.5.7 the game also turns achievements off for a campaign started with the advanced starting options; the switch leaves that rule to the game.

Without an internet connection: the same release has the mod's package as a zip file. Unpack it, put BannerlordAccess.Setup.exe beside the unpacked Modules folder, and run it; "Install or repair the mod" then installs from there.

Installing from this repository instead:

1. Build and deploy: `powershell -ExecutionPolicy Bypass -File tools\deploy.ps1`
2. Launch: `powershell -ExecutionPolicy Bypass -File tools\run-bannerlord.ps1`

Both ways start the game with the mod switched on, straight past the game's own launcher, which a screen reader cannot read.

At startup you should hear "Bannerlord Access ready." followed by "Main menu" once the menu appears. If you hear nothing, see Troubleshooting at the end. The game window is titled plainly "Mount and Blade II Bannerlord" while the mod runs; the game's own title adds a process number and file paths, which every player sees but which is a mouthful on every Alt plus Tab.

## Recommended game setting for combat

Do yourself a favor and set the game's block assist before you fight anything:

1. From the main menu or the pause menu, open Options.
2. Press Tab until you hear "Gameplay tab".
3. Press Down until you hear "Control Block Direction".
4. Press Right until you hear "Auto (Only in SP), 3 of 3".
5. Press Enter to save and close.

From then on, holding the block key blocks whichever way the attack comes from. The assist is the game's own, made for single player, and the mod's block key is built around it.

## The mod's options

Which sounds you hear, how fast you turn, what is said without your asking: much of that is
a matter of taste. So the mod has an options screen of its own, and it opens wherever you
are in the game: at the main menu, on the campaign map, in a scene.

- **Ctrl plus F11** opens it: "Bannerlord Access options. Sound tab, 1 of 5", then its
  keys. The same keys, or Escape, close it: "Options closed."
- **While it is open the game stands still and gets no keys.** The mod takes the
  keyboard the way the game's own dialogs do, pauses a running game the way they do,
  and gives both back when the screen closes. Nothing you press on the screen can
  reach the game.
- **It has five tabs**: Sound, Scenes, Speech, Controls and Diagnostics. The first row
  says which one you are on: "Sound tab, 1 of 5". Left and Right on that row switch the tab. **Tab**
  and Shift plus Tab switch it from any row, and you then stand on the tab row, so Down
  reads the new tab from its top. After the last tab comes the first again.
- The screen opens on the tab you were on last, until you close the game. The first time
  it opens on Sound.
- **Down and Up** move through the options of the tab. The Sound tab has four headings:
  Path beacon, Sweep, Pulses and Output. The Controls tab has one for each place where
  its keys work. **H** jumps to the next heading, Shift plus H to the one before. The
  other tabs are short and have none.
- **Space** switches an option on or off. **Left and Right** choose: on a switch Right
  is on and Left is off; on a sound they step through the sounds, and you hear the one
  you land on.
- **Period** explains the option under the cursor, with its default and with when a
  change takes hold.
- **A change holds at once and is saved at once.** There is no save step and nothing
  to confirm. Where a change takes hold only later, the screen says so: "It takes
  effect in the next scene."
- The last row of every tab is "Close".

The options, tab by tab:

- **Sound, under Path beacon**
  - Path beacon: on at first. The same switch as Ctrl plus M in a scene. It sounds only
    once you track a target.
  - On course sound, Off course sound, Behind sound: which of the mod's six cue
    sounds the path beacon plays for each: the ping, the knock, the tick, the coo, the
    chime or the growl. They start as tick, tick and knock.
- **Sound, under Sweep**
  - Hostile in a sweep, Friendly in a sweep, Neutral in a sweep, Things in a sweep:
    which of the six a sweep (Slash in a scene) plays for an enemy, for someone on your
    side, for someone on no side, and for whatever is no person. They start as growl,
    chime, coo and ping.
  - Path beacon during a sweep: on at first, and the beacon goes on sounding while a
    sweep plays. Off, it rests meanwhile.
- **Sound, under Pulses**
  - Pulses: on at first. Everyone near you in a scene makes their sound again and
    again, each from where they stand. Pulses have no key: this row is their switch.
    "Sound cues: pulses" says what you hear.
  - Hostile in pulses, Friendly in pulses, Neutral in pulses, Things in pulses: which
    kinds sound while pulses are on. The three kinds of people are on at first, and
    things are off.
  - Calm pace in pulses: how long someone on your side or on no side, or a thing, waits
    from one sound to the next: 1 second, 1.5 seconds or 2 seconds. It starts at 1.5
    seconds. Left and Right step through the three, and a change holds at once.
- **Sound, under Output**
  - Sound rendering: how the mod's sounds are placed around you. "Headphones, the
    sound library's ear data" is the most lifelike, and the one that is set at first.
    "Headphones, the mod's own head model" is simpler: left and right differ more when
    a sound is only a little to one side. "Speakers, plain stereo" is for speakers. A
    change takes hold the next time the game starts. F11 then says which one is on:
    "binaural", "binaural with the mod's own head model" or "stereo".
- **Scenes**
  - Start in first person: on at first. The game starts every session in third
    person and has no option of its own for it. With this on, the mod switches to
    first person once, as the first scene of a session begins, and says "First person
    view." R still switches at any time. A scene that is there for one talk only, as
    when you talk to somebody from the clan screen, does not count as the first.
  - Arrow turn, one press: how far one press of Left or Right turns you in a scene,
    from 5 to 45 degrees. It starts at 15.
  - Arrow turn, held: how fast you turn while Left or Right is held, from 30 to 180
    degrees a second. It starts at 180, half a turn in a second. With Shift held, both
    are a third of what you chose.
  - Fleet key message in scenes: off at first. On, the game's line about the fleet
    menu is spoken again when U is pressed in a scene.
- **Speech**
  - Speaking console: on at first. Alt plus Tilde opens a console of the mod's own, for
    the game's commands, and the mod reads their answers. Off, the same keys open the
    game's own window, which no screen reader can read. A change holds at once. "The
    game's console" says more.
  - Board game repeats moves: off at first. A change takes hold the next time the game
    starts.
  - Enemies in sight: on at first. The mod says when an enemy comes into sight, on the
    campaign map and in a menu that waits there. "Parties in sight" says more.
  - Lords and armies in sight, Caravans in sight, Villagers in sight, Other parties in
    sight: off at first. The same for parties that are not hostile to you.
- **Controls**: a row for each key of the mod's that you can change. "Choosing your
  own keys" says how.
- **Diagnostics**
  - Attack timing log: off at first. On, the times of enemy attacks near you are
    written into the mod's log, for the work on warning sounds. Nothing is spoken.

Good to know:

- While a dialog of the game is open, the options do not open: "A dialog of the game
  has the keyboard. Close it first." They do not open during a loading screen either, nor
  while the hearing quiz or the console is open, and each time the mod says why.
- If the screen ever seems stuck, Ctrl plus F11 or Escape closes it, and the game has
  its keys back.
- The Steam achievements switch is not on this screen. It stays in the setup program,
  which explains it and asks first.
- The options are kept in the file settings.txt in the mod's folder (Modules, then
  BannerlordAccess, in the game's folder). The screen reads that file again each time
  it opens, so an edit made by hand shows there too.
- The keys you choose are kept in keys.txt, beside settings.txt.

## Choosing your own keys

If a key lies badly under your hand, move it. The Controls tab of the mod's options (Ctrl
plus F11) has a row for each key of the mod's that you can change. This guide names every
key as it is at first, and as a US keyboard has it: "Another keyboard" below.

- **The rows** stand under the place where their key works: Anywhere, In the smithy, On
  the campaign map, In a scene, and In the combat mode. H jumps from one to the next.
- **A row** says the action and its key now: "Next target: right bracket". An action
  you left without a key says "no key". **Period** says what the action does, and its
  default: "The default is right bracket."
- **Some keys have no row**, and stay as they are: the keys of menus and screens, of a
  text box, of the console and of the hearing quiz; the arrows of a scene, also with
  Shift or Ctrl; and Ctrl plus F11 itself, the way back to this tab.
- **The game's own keys** follow the mod's: "The game's own keys" below.

### A new key

- **Enter or Space** on a row: "Press the new key for Next target. Escape cancels." The
  key counts once you let go of every key, with Shift or Ctrl if you held them. While the mod
  waits, none of its keys act.
- **A key nobody has** holds at once: "Next target: F10."
- **A key that stays as it is** is refused, and you hear whose it is: "Down stays the
  key of Tilt down, in a scene." Shift, Ctrl and Alt by themselves are refused too, and
  so is F11, also with Shift or Ctrl: "F11 cannot be chosen: the mod never keeps it from
  the game."
- **A key another action of the mod's has** is asked about first: "M is Turn to the
  path's. Enter gives it to Next target, and Turn to the path then has no key. Escape
  cancels."
- **A key the game reads there** is asked about first, with the game's own name for its
  action, as the game's options screen says it: "G is the game's in a scene, for Drop
  Weapon. Enter gives it to Next target, and the game's Drop Weapon then has no key
  there, until you give it another below. Escape cancels."
- At a question, **Enter** gives the key, and **Escape** leaves everything as it was:
  "Cancelled. Next target: right bracket." Any other key says the question again.
  Escape while the mod waits for the key cancels as well. The screen stays open.
- **A key you choose is the mod's alone** where its action works: the game does not hear
  it there. Everywhere else it stays the game's.

### Your keys back

- **Backspace** on a row gives it its default again: "Next target: right bracket."
  Where another action has that key now, you are asked first, as for a new key. A row
  that has its default says so: "Next target has its default already."
- **"Put all keys back"**, the row before Close, asks first: "Enter puts every key back
  to its default. Escape cancels." Enter: "Every key has its default again." The game's
  keys on this tab go back to theirs as well.

### The game's own keys

- **After the mod's rows** come the game's own keys, as its own options list them for the
  keyboard, under its headings: "Action, the game's keys", then the campaign map's and
  the others. A row says the game's name for the action and its key, as the game's
  options say them: "Drop Weapon: G", and a sign by its name: "Character Zoom Out: Numpad
  minus". Every answer about a row says a key the same way.
  **Period** reads the game's explanation, and the default: "The default is G."
- **Enter or Space** waits for the new key, as on a row of the mod's. **A key nobody has**
  holds at once: "Drop Weapon: V."
- **The game keeps it** in its own key file, as its own options do. They show it too, and
  it stays when the mod is not there.
- **A key by itself only.** The game's keys take no notice of Shift or Ctrl: "Ctrl plus V
  cannot be chosen: the game's keys take no notice of Shift or Ctrl." Shift, Ctrl or Alt
  alone can be chosen, as in the game's own options.
- **Shift or Ctrl alone** is asked first. The game's action then acts each time you hold
  that key, also for the mod's keys held with it, and the one of the other side leaves
  it alone: "Left Shift is held for the mod's keys with Shift in a scene, such as Shift
  plus right bracket: Drop Weapon then acts with them, and Right Shift leaves it alone.
  Enter gives Left Shift to Drop Weapon. Escape cancels." The mod's keys take either
  side. Alt alone holds at once: no key of the mod's uses Alt.
- **A key that another of the same heading has** is swapped, as the game's own options
  swap it, after a question: "E is Kick's. Enter gives E to Drop Weapon, and Kick then
  has G. Escape cancels."
- **A key of the mod's that would meet it** is named first. As the game takes no notice
  of Ctrl, a key of the mod's with Ctrl on the same key is named too: "M is Turn to the
  path's in a scene. Ctrl plus M is Path beacon's in a scene. Enter gives M to Drop
  Weapon, and Turn to the path and Path beacon then have no key. Escape cancels."
- **A key that stays the mod's** refuses it: "Up Arrow stays the key of Tilt up, in a scene."
  F11 too: "F11 cannot be chosen: Ctrl plus F11 stays the key of The mod's options,
  anywhere."
- **Backspace** gives a row of the game's its keyboard default again, with the same
  question where another key of its heading has that key now. A controller's keys are
  never touched.
- **While the game's own options are open**, behind the mod's, a key of the game's
  cannot change: "Close the game's own options first: their Done puts back every key
  they show." "Put all keys back" then puts back the mod's alone, and says so.
- Where the game does not take a key, you hear "The game did not take the key.", then
  the row as it is.
- **What the mod says follows them.** Where the mod names a key of the game's, it names
  the one the game has now, as its options say it: the order panel's keys in a battle,
  and the time keys in a menu that waits. With View Orders on V, a battle's overview
  ends "V opens and closes the order panel." Words about an action with no key are left
  out.

### Another keyboard

- **A key is a place on the keyboard**, for the mod as for the game. It does not move with
  the layout. This guide names each place as a US keyboard has it.
- **The mod says each key as your keyboard has it**, by the layout that Windows has in
  use. On a German keyboard the left and the right bracket are "Ü" and "plus": "Next
  target: plus". On a French one M is "comma", and Comma is "semicolon".
- **A letter** is said by its capital, and a sign by its name. **The digits** stay digits on
  a keyboard that writes them with Shift.
- **The key above Tab** is Tilde in this guide. It is "circumflex" on a German keyboard,
  "squared" on a French one, and "grave" on a British one.
- **Where this guide's signs are:** right of 0 come Minus and Equals; right of P the left
  and the right bracket; right of L Semicolon and Apostrophe; and in the lowest row after
  N come M, Comma, Period and Slash.
- **A hint that names keys which your keyboard has elsewhere** says each one: "Next target:
  plus. Previous target: Ü.", and not "Brackets cycle targets." A key that you cannot change
  is named so too: "minus searches" in the encyclopedia, and not "Slash searches".
- **On a keyboard of another script**, such as a Russian or a Greek one, the keys keep this
  guide's names. The Latin letters are printed there as well.
- **When you change the layout** in Windows while the game runs, the names follow at once.
- **The game's own keys** are said as the game's options say them. For a sign that is often
  not the one on your key: a German "Ü" is a semicolon there.

### Where your keys are kept

- **Every change is kept at once** in keys.txt, beside settings.txt in the mod's folder.
  It holds only the keys that differ from their defaults, one a line, such as
  "Scene.NextTarget=F10", or "none" for no key. It names a key by its place, with the same
  name on every keyboard. The setup program and a new version of the mod leave it as it is.
- If the file cannot be written, the answer ends with "keys.txt could not be saved; this
  holds until the game closes."
- **When the game starts**, the mod reads the file. A line it cannot use is passed over,
  and that key keeps its default. After "Bannerlord Access ready." you then hear
  "keys.txt has a line the mod cannot use; the log names it."
- **Where the mod names a key you changed**, in a hint or on the campaign map, it names
  yours, such as "Next destination: F10."

## Menus and screens

All menus and screens of the game work in much the same way, so what you learn on one helps you on every other. The arrows, Enter, Space and Escape take you through any of them. The other keys save you time.

- Up and Down arrows: move through any list or menu. Each item speaks its name, position, and "disabled" when it cannot be used. When the game knows why an option is disabled, the reason is spoken too, for example "Attack, disabled: You are not strong enough to attack".
- Hold an arrow, and it goes on: after half a second, ten steps a second, until you let go or come to the end. Up and Down go through the rows. Left and Right go on where a row holds an amount, a slider, one of many looks or a list: the goods of a trade, the gold of a barter, a bet, a volume, a hair style, a kingdom's clans. When you let go, the row you came to is read once more, because NVDA breaks off what it says each time a held key repeats. A switch, a tab, a choice of a few, and whatever opens something take one step a press.
- The screen's own text (its title, question, or article) sits as a static line above the first item: pressing Up from the first item moves onto it and reads it, and Down returns to the items, starting at "1 of X". The text line itself is never counted or numbered. Up that is held stops at the first item.
- Home: jump straight to that text line from anywhere in the list and hear it again. End: jump to the last item.
- H: jump to the next heading. Shift plus H: the previous heading. Long screens are divided by headings, and a heading says so after its name: "Members, heading", "Parties (2/3), heading". H moves from one to the next without walking through the rows between them, and Up and Down carry on from where it lands. At the last heading (or the first, going back) it says "No more headings." and stays put. The screens with headings are the clan screen and its panels (Finances, Members, Parties, Fiefs, Income and the parts under them; inside a panel Traits, Skills, Roles and the titles over names), the character sheet (Attributes, Skills, Party Role, Traits, and Perks inside a skill), the inventory (the other side's goods, your items, Equipped), barter (each pool), the recruiting screen (Chosen), the town management screen (from part to part), the kingdom screen's panels, a vote of your kingdom (its panel, then the options), army management, the encounter panel (Attackers, Defenders), the settlement panel (Parties), the deployment screen's hero pool, the advanced options of the campaign start screen, and the Sound tab of the mod's own options. On screens that name a part on its first entry instead of a separate heading, H stops on that first entry: each roster of the party screen ("Your troops, 47 of 60: ..."), each team of a tournament, each formation of the deployment screen, each part of the smithy's tabs, each notable and the numbers on the recruiting screen, each part of an encyclopedia page ("Family: ..."), the active and the old quests in the journal, each group of the game's options, each list of the kingdom screen, and in a settlement panel the first person. On a screen with no headings H does nothing at all, so it never gets in the way of typing a name.
- "submenu" after an entry means the Right arrow opens another list from it, and Left comes back: "Polmarc's Party, 27 / 28, Near Galend, submenu". You hear it on the clan screen's members, parties, fiefs, workshops, alleys and supporter groups, on each quest in the journal (its log), on each campaign in the saved games list (its saves), and on each skill of the character sheet (its details and perks).
- Enter: activate the focused item. It acts as you let the key go, which is when the game itself reads Enter, so one press never does two things.
- Where Enter is the game's own Done, the game can have that button greyed out. Enter then does nothing, and the mod says the game's reason, such as "You don't have enough money." You meet it when you recruit, on the party screen, when you manage an army, in the Manage Troops popup, in a vote of your kingdom, at a random event and on the clan screen's cards.
  Where the game gives no reason, you hear the button and that it is disabled, such as "Confirm, disabled" in a barter.
- Space: does what the row is there for, wherever Enter belongs to the game (for example choosing a culture during character creation, or switching a choice in a dialog with checkboxes). Nothing is behind a heading, nor behind a row that is only there to be heard, and Space says so there: "No action here."
- Where Space moves a thing to another list, it says what it did: "Moved one Imperial Archer." on the party screen, "Moved one Grain." in a trade, "Offered Sumpter Horse." at the barter table, "Chose one Imperial Recruit." when you recruit. How many are left you hear with the arrow keys. When the last one goes, its row leaves with it, as it does in an army. You stay where it stood: Space there says "Nothing focused" and moves nothing more, and Up or Down go on from that place.
- Escape: the game's own back or cancel.
- Period: what more there is to a row, on the screens that show more of their rows. Mostly
  it is what the mouse shows over the thing: an item's stats, a number's breakdown, what an
  option of a menu brings. On a row with nothing more, such as a heading, it says "No
  details." On the other screens, and on the screen's own text, the key does nothing.
- Ctrl plus Period: open the encyclopedia page of the focused person or troop,
  where one exists. It works on the arena leaderboard's champions, the people and the
  places of the clan screen, of the kingdom screen and of an election, troops and
  prisoners on the party screen, the people listed in settlement panels, and the
  prisoners and fiefs of a barter; on any other row it says "No encyclopedia entry here."
  On a party in a settlement panel it does what a right click on the portrait
  does, and in the encounter panel what a click does: a lord's party opens its
  leader's page, and a caravan, a garrison, militia or villagers have none.
  Sighted players click on the name for it.
  On the campaign map it opens the page of the destination you chose.
- Ctrl plus Space, or U: the screen's alternate action on the focused item, where
  one exists. It locks a weapon on the smithy's Smelt tab, and adds hero troops or
  removes a captain on the deployment
  screen. Use Ctrl plus Space on the deployment screen: inside missions U is the
  game's fleet key, and the game answers it with "Can't access fleet menu right
  now!". At the barter table too it is Ctrl plus Space alone, which offers the row's
  whole group. On a row without one Ctrl plus Space says "No second action here.", and U
  says nothing.
- On the party screen, in the inventory and in a trade the alternate action is on U
  alone: it upgrades, recruits, or does what a hero's card offers, and it equips or
  unequips. Space moves things there, and the game's own modifiers count for it: Shift
  plus Space moves five, and Ctrl plus Space the whole stack. In the Manage Troops popup
  they count the same way.

Sandbox on the main menu opens a screen of its own first: "Starting a Sandbox campaign" below has it.

### The game's options

Options screen: Tab and Shift plus Tab switch category tabs (Video, Audio, Gameplay and so on), and so do the game's own E and Q. Left and Right adjust the focused setting and speak the new value. Space toggles or presses the focused item; on a slider or a selector it says "Left and Right change it." Enter saves and closes, Escape discards and closes.

Campaign options: on the map, Escape opens the pause menu, and its Campaign Options entry opens the game's difficulty and campaign settings. Each row reads its name, its kind and its value: "Difficulty Presets, selector, Bannerlord, 3 of 4", "Auto Allocate Clan Member Perks, toggle, on", "Reset Tutorial, button".

- Left and Right: change the focused option. The change takes effect at once, as on the game's screen.
- A change can move other options, and you hear it after the new value. One option that moved is named with its new value: a difficulty row that no longer fits the preset says "Difficulty Presets: Custom". More are counted: a new preset says, for example, "8 other options changed".
- Space: switch a toggle, or press a button. On a selector or a slider it says "Left and Right change it."
- Period: the option's description, with the game's reason or warning after it.
- An option the game has closed, such as Ironman Mode, says "disabled" with the game's reason. Left and Right leave it as it is.
- Escape closes.

The last stage of character creation shows the same options, with the same keys. There Ironman Mode can still be switched, and Period adds the game's warning that it cannot be changed later. Enter goes on, and Escape goes back to the stage before.

### Dialogs, conversations and menus

Dialogs and popups read themselves out loud, including their buttons. A hint tells you which keys work, for example "Press Enter for Ok." A popup that the game closes by itself before you have pressed a key says so, such as "Governor closed."

Conversations: "Conversation" is said once, when the conversation opens. Every line after that is read automatically as the dialog advances, starting with the speaker's name, for example "Game Host. Greetings, traveler." The first line also ends with the keys that apply to it. Browse answers with Up and Down, then press the answer's number (1 through 9) to choose it. Enter or Space is the game's own "continue" when there is nothing to choose; Up and Down on such a line read it again. Escape opens the game's pause menu over the conversation, which speaks and takes the keys like anywhere else; closing it returns you to the conversation where you left it.

Settlement and encounter menus open with the game's own title where the menu has one, then its description, then the keys, for example "Town Center. Galend is governed by Derthert. Up and down browse options, Space selects." The titled menus are Town Center, Keep, Dungeon, Backstreet (the tavern district), Arena, Village, Castle, a settlement's name outside its walls, and an army you are waiting in. Every other menu (an encounter, a siege, waiting, prisoners) has no title and starts straight with its description, for example "You have encountered a band of looters." Moving to another menu reads the new one the same way; Home reads the title and description again. When you come back to a menu after something else was in charge (a screen you closed, or a walk through the tavern), it says its title, or its description when it has no title.

- Period on an option of such a menu reads what the mouse shows over it. On "Send troops." that is which troops fare better or worse in the fight at hand: "Forest Battle. Infantry gain minor bonus. Archers suffer medium penalty." After a siege it is what becomes of the town with each choice, before you make it. Where an option cannot be chosen, it is the game's reason, which the option says by itself too. With nothing to show you hear "No details."
- Where the screen draws the picture of a quest beside an option, you hear it behind the option: "quest available" where somebody has work for you, "your quest here" where the way leads to the giver of a quest you have, or the option is a part of the quest, and "part of your quest" where it leads to someone or something your quest points at. So a smithy where an order for a quest waits says "Enter smithy, your quest here".

Persuasion: when you try to persuade someone, each argument reads with the same four numbers sighted players see next to it, for example "I can pay you well, success 45%, critical success 5%, failure 40%, critical failure 10%". The hint line says "Persuasion in progress" while an attempt is running, and after an argument it adds the game's verdict on it ("Ineffective!" and the like). Ordinary answers carry no numbers.

### The mod's words in the game's other languages

- In a game set to another of its languages, the words the mod adds to a row are in that language: its place, "disabled" with the game's reason, "heading", "submenu" and "selected". So are the words of an option: what kind it is, such as "toggle" or "selector", and a switch's "on" or "off". In German, for one: "3 von 7", "deaktiviert", "Überschrift", "Untermenü", "ausgewählt", "Umschalter", "Auswahl", "ein" and "aus".
- So are the word "tab" after a tab's name; "locked", "unlocked" and "you" after a row's own words; a name the mod gives where the game gives none, such as "Unknown" or "Unnamed item"; the names of the tutorial's trainers; a perk's state on the character sheet; what Space did on a share of the order of battle; and why a locked row of Manage Troops cannot be changed. In German, for one: "Tab", "gesperrt", "freigegeben", "Ihr", "Unbekannt", "Unbenannter Eintrag", "Nahkampfausbilder", "verfügbar", "aktiv" and "Freigegeben.".
- In a scene, "you" is that language's word too, inside a line that is otherwise still English: in German, "Stuhl, occupied by Ihr" and "following Ihr".
- So are "Selected:" before what the game holds as chosen, in a smithy and on a battle's order panel, and "you have" before your own count, in a smithy and in a trade. In German, for one: "Ausgewählt:" and "Ihr habt".
- The words above are there in every language the game offers: French, German, Italian, Spanish, Portuguese, Polish, Russian, Turkish, Chinese in both scripts, Japanese and Korean. No native speaker has checked these words yet. Everything else the mod says is still English, the mod's own options screen too.

### Pictures inside the game's texts

- Where the game shows its coin beside an amount, the mod says the game's own word for its money, in the game's language: "Earned: 5 Denars", in German "Denar".
- Where the game's sentence already says the word after the coin, as in "You will pay 500 denars.", you hear it once.
- Where a text shows the picture of a key, you hear the key: "Forwards with W".
- Beside influence the game shows a picture of its own. The mod says the game's word for it: "This action costs 500 Denars and 100 Influence." Where the game's sentence has named influence already, you hear the word once: "You don't have enough influence for this solution. (30)".
- Other pictures inside a text, such as morale, are not said yet.

## Typing text

Text dialogs echo your typing: your name and your clan's name in character creation, your family name after the hideout, save names, the gold of a barter.

Each character speaks as you type it, and Backspace speaks what you deleted. Space is announced as "space"; letters and digits speak as themselves, and every sign by its name, such as "period", "slash" or "backslash", also the signs a screen reader keeps quiet.

If the game rejects the current text, you hear why right behind the letter, once, for example "Name is too short". Up arrow re-reads the dialog including the full text so far. Enter confirms (the game only accepts it while the text is valid), Escape cancels.

The arrows move the cursor, as in any text box: Left and Right are the game's own keys there, and the mod says where the cursor went. Left and Right say the letter the cursor lands on, and "blank" past the last letter. With Ctrl they move by a word, and say the word from there. Home puts the cursor at the start and says the first letter; End puts it past the last letter and says "blank". The game's own Home and End move one letter first, so in a text box the mod has them for itself. A key that cannot move any further says where the cursor stands again.

With Shift the cursor selects as it moves, and you hear what came into the selection, such as "h selected", or went out of it, "h unselected". Shift plus Home selects from the cursor to the start, and Shift plus End to the end. Ctrl plus A selects the whole text and says it. This holds in every text box of the game's: its dialogs, the console, and the encyclopedia's search.

## Saved games

The save and load screen (Saved Games in the main menu; Save, Save As, and Load in the
pause menu) groups saves by campaign. Up and Down browse the campaigns, each read by its
heading on the screen, such as "Campaign 1"; press Right on a campaign to open its saves,
and Left to come back up. Space on a campaign says so: "Right opens its saves." Each save reads its name, its hero, level, in-game date, and
when it was really saved. Browsing a save selects it, so the
game's own keys work directly: Enter loads it (or overwrites it when saving), Delete
removes it, Escape closes the screen. Both load and delete ask their own spoken
confirmation first.

You will meet this again on other screens: in a list with groups, Right goes deeper and
Left comes back up.

## The message log

The game also writes small feedback lines to a log in the corner of the screen:
why a panel key refused ("You cannot open the clan screen right now"), relation
changes, quest progress notes, and battle notices. These lines are read
automatically as they appear, without interrupting what you are doing. Pressing
a refused key repeatedly speaks the refusal once, not once per press.

What the game says about a row you pressed comes first, and the mod's words about
the row follow it. Supporting a clan on the kingdom screen, for example, gives "Your
relation is increased by 3 to 100 with Leonipardes.", and then the row again.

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
choose: Space chooses. On the panel beside such a menu Enter does what Space does, and
the log stays shut. Enter on one of the mod's own screens does not reach the log either.

Nothing can be typed there in a campaign. T and Y are the multiplayer chat keys, T
for everyone and Y for your team; in single player both simply open the log, as Enter
does. If you would rather the three keys did nothing, switch off "Enable Event Log"
in Options, on the Gameplay tab under User Interface. New messages are still read as
they arrive, but the game then keeps no history to read back.

## Event news banners

The game shows quick news banners in the center of the screen: "You have met" a
new character, quest outcomes, towns falling to factions, and similar campaign
events. The mod reads them as they appear, and they never interrupt what you are
doing. When a banner shows a character's portrait, their name
leads: "Ellea: Let us ride to Pravend." Where the banner's text names them itself, the
name is said once, as the text has it: "Your relation is increased by 3 to 6 with
Ellea." Nothing needs pressing; the banners fade on their own.

## Loading screens

When the game puts up its loading screen (continuing or loading a save, entering or
leaving a scene, starting a battle) you hear "Loading." The screen itself is only a
picture and the game's logo, with no text and no progress bar, so there is nothing
more to read and no way to tell how far along a load is. The end of a load is not
announced as such, because what comes next says its own name: a menu its title, the
map "Campaign map", a scene its navigation line.

## Feedback sounds

When you activate something through the mod, you hear the game's own button click, even
before speech tells you what came of it. What the game does itself, such as completing a
trade with Enter or deleting a save, has its own sound already, and so have coins and
putting on gear.

## Starting a Sandbox campaign

Sandbox is the campaign without the story. Before you create your character, the game asks
how the campaign shall begin. You hear "Campaign start", and there are two ways: Default
Start, as the game's makers have set it up, and Advanced Starting Options, where you shape
the start yourself (the game warns that balance may be affected). For a first campaign the
default is all you need.

Neither start is chosen when the screen opens, so Enter does nothing at first. Browse
with Up and Down, press Space on the start you want, then press Enter: the default
start begins the game right away, the advanced one opens its option list. Escape
returns to the main menu.

The advanced options come in the game's own groups (General Options, Campaign
Scenario, Player Start, Modifiers), each group's name first, then its options. Each
option reads its name, its kind and its value, the way the Options screen does: "Fast
Mode, toggle, off", "Scenario, selector, None, 1 of 6", "Seed, number, 1234567".

- Left and Right: change the focused option. A selector also reads the chosen item's
  description, for example what a campaign scenario does. They go one choice at a time,
  and they also stop on a choice that cannot be chosen, which the game's own arrows
  step over. After "Type, selector, Default, 1 of 7", Right says "King, disabled:
  Become the ruler of a kingdom in another playthrough to unlock this start, 2 of 7".
  Nothing is changed by such a stop: the game keeps the choice it had until Left or
  Right reaches one that can be chosen, as in "Trader, 5 of 7". The row itself always
  reads the choice the game has.
- Space: switch a toggle, or pick a random world seed. On a selector or a slider it says
  "Left and Right change it."
- Period: the option's description. On a group's name it reads the game's summary of
  what that group currently changes.
- Enter: start the game with your options. Escape: back to choosing a start.

Options that do not apply to your current choices are hidden or read as disabled,
exactly as the game shows them; picking a scenario, for example, reveals its faction
choices. The world seed can be randomized but not typed in yet.

The game keeps changed advanced options when you turn back. Escape on the first stage
of character creation leads to the main menu, and after an advanced start with changed
options the game puts the campaign start screen up again, in front of the menu. You
hear "Campaign start" and its keys once more. Choose a start again, or press Escape to
close it: the main menu then speaks.

## Character creation: your culture

Character creation begins with your culture, the people you come from. Up and Down browse
the cultures by their names. Space chooses one and reads what the screen then shows of it: what it is, what it is
good at, and last what it is bad at, such as "20% less garrison troop wage. Being in army
brings 25% more influence. Village hearths increase 20% less." You hear it all again when
you come back to the chosen one. Enter goes on to your appearance. Before you have chosen,
it says what the page asks for.

## The appearance screen

Here you decide how your character looks. You come to this screen as a stage of character creation, and with V on the campaign map, and the keys are the same both times. It opens with its title, "Character Customization". If looks do not matter to you, press Enter and keep the ones you have.

The first row is the category row: it reads where you are, for example "Body, 1 of 7", and Left and Right on it switch between Body, Face, Eyes, Nose, Mouth, Hair, and Markings. Tab and Shift plus Tab switch categories from anywhere, and so do the game's own Q and E. The new category is said, and you stand on the category row: Down reads the category from its top.

Below it come the category's rows, in the order the screen shows them:

- Body: Gender, then Race where the game lets you choose one, Skin Color, Voice, and the sliders. Gender is there in character creation only: on the map the game does not let it change, and the screen hides it.
- Face: Skin Type, then the sliders.
- Eyes: Eyebrow Type, then the sliders.
- Nose: the sliders.
- Mouth: Teeth Type, then the sliders.
- Hair: Hair color, Hair style, and Beard style, which the screen shows for a male figure only.
- Markings: Tattoo color, then Tattoo style.

How the rows work:

- Gender: Left or Right toggles male and female.
- Colors (skin, hair, tattoo): Left and Right move through the palette, and every color is named from its actual value: "Hair color: auburn, 5 of 20", black, brown, blonde, gray, red, and so on. Works with any culture's palette. Palettes contain many near-identical shades, so repeats are told apart as "black, shade 2 of 4".
- Sliders: each reads its own name and value both ways, "Nose Width: 40 percent, medium". Left and Right adjust; changes apply immediately. Eye color is the one exception: the game has no single colors for it, only a smooth run from one to the next without any names. So you hear how far along it you are, in percent.
- Pickers (Voice, Skin Type, Eyebrow Type, Teeth Type): "option 2 of 5" with Left and Right. On the Voice row, Space plays the current voice sample. The separate Voice Pitch slider is a true percentage.
- Styles (hair, beard, tattoo): the game gives them no names, so all the mod can tell you is which one you are on, "Hair style: 3 of 12". Left and Right try the previous or next style.
- Space does nothing on these rows, except on the Voice row, and says so: "Left and Right change it."

At the end of every category come the screen's buttons, in its order: Randomize, Randomize All, Reset, Reset All, Undo, Redo, and Change Clothing. Space presses them. Randomize and Reset act on the category you are in, Randomize All and Reset All on every category, and the two resets ask first, with Yes and No. The screen shows Randomize All and Reset All only where every category is open: a barber opens Hair alone. Change Clothing dresses the figure, and takes the clothes off again. While the figure is dressed, it reads "Change Clothing, selected", as the button's look shows.

Enter confirms and closes (or continues to the next stage during character creation); Escape cancels (or goes back a stage).

## Character creation: the steps of your story

After the appearance you tell who you were before the campaign, in steps such as Family,
Early Childhood and Adolescence. Each one says its name and its question, such as "Early Childhood. As a child
you were noted for...". Up and Down browse the answers, from the first one on. Space
chooses an answer and reads what became of you, with the skills and attributes it raises.
Enter goes on to the next step, and Escape goes back to the one before. Before you have
chosen, Enter says what the step asks for, such as "Choose your Family".

Beside the answers the screen shows a panel that adds up your choices so far. F1 or F4 reads it: the six attributes, then each skill with focus points, for example "Vigor: 2, Control: 3, Endurance: 2, Cunning: 2, Social: 6, Intelligence: 2. Focus points: Bow 1, Charm 2, Leadership 1." A skill without focus points is left out. The game keeps your hero at 2 in every attribute until the campaign starts, and only then adds your choices, so the panel is where the sums are. F2 and F3 do nothing in character creation.

What your choice on the step has raised says "increased", where the screen shows an arrow:
"Social: 6 increased", and then "Focus points: Charm 2 increased, Leadership 1." A step on
which you have not chosen yet still has the arrows of the step before, and the review has
those of the last step. On the steps the line ends with the traits that your answers have
given so far, "Traits: Valor 1", as the screen shows a picture for each.

In a sandbox campaign the banner editor follows the steps, and then your clan's name:
"Clan naming", with the name as it stands. Its one row is the name, such as "Clan Name:
Paeoniads". Space on it opens a text dialog with the name in it: type a new one, then
Enter keeps it and Escape keeps the old one. Enter on the stage continues, and Escape goes
back.

Then comes the review. It opens with its title, "Review", and the words under it, as the
screen shows them. Its first row is your name, such as "Enter your name: Rhagaea", and
Space on it opens the same dialog. The next row, Randomize, draws a name of your culture
and says it, as the dice beside the name does. Then your choices: Up and Down browse them,
and Space reads the details of one. Enter continues to the campaign options, the last
stage, and Enter there starts the campaign. Escape goes back. With a name that the game
does not take, Enter says why, here and on your clan's stage.

## A child's education

At the ages of 2, 5, 8, 11, 14 and 16 the game asks you to guide a child of your clan. The
notice on the map is "Child Education". Slash opens the list of the notices, and Space on
this one opens the education.

Each age has three pages and a summary, much like the steps of your own story. A page says
the time of life, its text, and what it asks for, such as "Early Childhood. Ira is now old
enough to play independently with the other children... Choose a Talent". Up and Down browse
the options. Space chooses one and reads its text and what it gives: "Leadership gains 1
Focus Point and 15 Skill Points. Social is increased by 1." You can choose another one as
long as you are on the page.

Enter goes on to the next page. Before you have chosen it says what the page asks for. The
third page has only one option, and the game has chosen it already: you hear its text and
what it gives, and Enter goes on. The summary has a row for each page with what it gave.
Enter is "Done" there, and only then does the child get it all.

Escape goes back a page, where your answer is still chosen. On the first page it leaves the
education for later: the child gets nothing yet, and the notice stays in the list. Do not
leave it too long. When the child reaches the next age, the game makes the choices that are
still open by chance.

F1 reads the panel beside the page: the child's attributes, then the skills with points,
then the focus points. What the choice on the page has raised says "increased", where the
screen shows an arrow: "Social: 3 increased. Skill points: Leadership 15 increased. Focus
points: Leadership 1 increased." On the summary that is everything the pages gave.

## Missions: moving through the 3D world

Missions are the parts of the game where you walk, ride and fight yourself: the training field, the streets of a town, a battlefield. This guide calls them scenes as well. You choose where to go from a list, and the mod gives you directions along a way that can really be walked: around walls, buildings and whatever else is in the way, on the same routes that the game's own characters use. The walking is yours.

When a mission offers navigation targets you hear "Navigation available" with a key summary. A scene that is there for one talk only, as when you talk to somebody from the clan screen, goes straight to the talk. Where a walk through a scene begins with a talk, you hear the line when the talk is over. The keys:

- Right bracket: select the next target, nearest first. When the route to it bends, the announcement gives the turn first and then the walking total, for example "Ranged Training, path: right, 40 degrees, 8 meters to the turn, 62 meters to go, 2 of 4." When the route is a straight shot, it sounds the classic way: "Ranged Training, slightly right, 12 degrees, 40 meters, 2 of 4." If no walkable route exists, it says "No walkable path found" after the straight-line reading.
- Left bracket: previous target.
- "Reached" means you can act: for a person it is said where the game would talk to them on F (within its two meters, or with only the facing missing), and for a horse where the game would let you mount. For a place or an item it is said within two meters.
- Shift plus right or left bracket: switch target category. Categories are Hostile (the people the game counts as your enemies right now, by name and nearest first: "Looter, slightly left, 12 degrees, 9 meters, 1 of 6", with "mounted" for a rider and "fleeing" for someone running away. It is the first category whenever anyone hostile is near, so the first bracket press of a fight lands on the nearest enemy. In an arena's practice round it holds the fighters. Before you join a round they are no enemies yet, and stand in Neutral. The test is the game's own, asked afresh each time: a townsman is hostile only once a fight has started), Quest markers (people and doors in this scene carrying a quest icon, see below), Trainers (in the tutorial's training field, see "The training field"), Points of interest (training areas, racks, practice targets, town doors by destination, such as "Tavern, door"), Objects (chairs, benches and other seats you can use; the tavern board game's seat reads "Board game seat", a seat someone is sitting on names them, "Chair, occupied by Townsman", your own seat says "occupied by you", and one someone is walking to says "reserved"), Items (weapons lying in the world, by name), Friendly (people on your side and nobody else: companions and clan members who came into a town with you, and in a battle your own troops and your allies'), and Neutral (everyone who is neither an enemy nor on your side: townsfolk, guards, merchants, and an arena's fighters while you only watch them. An arena's spectators are in no category, and neither in a sweep nor in pulses: they are a crowd in the stands, and the lists are for the people around you). Friendly and Neutral people are read by name, with what they are doing when the game knows: "Game Host, playing a board game", "Townsman, walking" only while they are actually moving, "Guard, patrolling", "Gudra the Shieldmaiden, following you" (a follower names whom they follow, and a guide reads "leading you to Headman"), "Sarkan, sitting", and for someone doing something at a spot what they are doing: "Ransom Broker, drinking", "Tavern Keeper, tending the bar" or "cooking", "Tavern Maid, serving", "Musician, playing the oud", "Townsman, applauding", "leaning on a wall", "sweeping", "talking with Townswoman" or "arguing with Townsman and Townswoman" for people doing something together (the others are named; you are "you"), "standing" for someone waiting at a spot (also while they shift from foot to foot), "sitting down" for someone taking a seat, and for seated people "sitting, reading", "sitting, drinking", "sitting on the floor", and the kind of seat when it is not a plain chair: "sitting on a log", "sitting on a sofa", "sitting on the ground". The words come from the animation the game itself is playing for that person and the things it puts in their hands. "busy" is left only for an activity the mod has no word for yet; someone just standing about in the open has no status. The last category is Mounts (horses and other mounts without a rider, by the game's name for the animal, such as "Sumpter Horse", so you can walk to one and mount it; the directions lead to the horse's side, the one place the game lets you mount from, see below). The status is spoken while you cycle and choose; the walking guidance from M, the next-turn announcements and "Reached" use the bare name.
- Quest markers: in towns, villages and castles, the game floats quest icons over the people and places a quest involves, the same icons sighted players see when they hold Alt. Those become the Quest markers category, the first after Hostile, each read with its meaning: "Headman Ruvis, your quest giver", "Gate, part of your quest", "Tavern keeper, quest available", or "main story quest". The category is empty (and skipped) when nothing in the scene has a quest marker.
- How far the lists reach: the people the game names when you hold Alt are in them wherever they are in the scene. They are lords, prisoners, companions and notables, the smith, the merchant, the barber, the tavern keeper, the ransom broker and the game host, and people a quest points out. Everyone else is listed within 75 meters. So the prisoners of a dungeon are in the list from its door, and the nearest come first.

### Finding the way

- M: turn onto the walking path. You turn toward the next bend of the route, level, and hear "On path to Ranged Training: 8 meters to the turn, 62 meters to go." Then just walk forward. When you reach that bend, the next leg announces on its own, for example "Next: left, 30 degrees, 12 meters to the turn, 50 meters to go", and on the last stretch "Next: Ranged Training, straight ahead, 9 meters." You are always free to stop following: walk your own way and the guidance stays quiet until you ask again. **On horseback** M also turns your horse onto the path, the way a rider turns it: the mod holds the turn for you, as if you held A or D, until the horse faces where the path leads, and then says "Horse on course." At that moment your view is put along the path as well: in first person the game carries the view along with a turning horse, so it would otherwise end up somewhere else. The line you hear at the press ends with "Turning your horse.", unless the horse heads there already. The horse turns at its own pace, faster at a walk than at a gallop, and nothing is done to it that you could not do with the keys. Steering with A or D yourself ends the turn at once, without a word. A turn that cannot be finished within eight seconds (a wall, a crowd) is given up: "The horse has not finished the turn." Speed stays yours: W and S as always. Comma never turns the horse.
- Ctrl plus M: switches the path beacon off and on. It is a sound that plays where the path to the tracked target leads, it is on at first, and it has its own section: "Sound cues: the path beacon".
- Equals, the key just left of Backspace: track the chosen target. The tracked target is your destination: the path beacon leads to it and to nothing else, so you can go on browsing the list with the brackets without the beacon jumping about. You hear "Tracking Tavern, door." Equals on another target moves the tracking there; Equals on the tracked target stops it: "Tracking stopped." "Reached" is said for the tracked target also while the brackets are on something else. With nothing chosen it says "Choose a target with the brackets first."
- Shift plus Equals: choose the tracked target again and read its line, as if the brackets had landed on it. M, Comma, Period and F act on the chosen target, so this is the way back to your destination after browsing. With nothing tracked it says "Nothing is tracked."; if the tracked person or thing has moved out of the range the lists cover, "The tracked target is out of range."
- Slash: a sweep of what is around you, as sound. It plays one sound for each person and thing around you, from where it is, and then says what they were. Shift plus Slash: the same for enemies only. It has its own section: "Sound cues: the sweep".
- Comma: turn to face the selected target directly, in a straight line, both direction and elevation. This is the aiming turn: use it for archery and for looking at things. M is for walking; Comma is for aiming. A person is faced at the chest, not at the ground under their feet, and the "aim N degrees up" or "down" of the line you hear while choosing is the aim to that same point. For talking this changes nothing: F acts on the person you chose wherever you look. Against an enemy it means that Comma puts your view on their body.
- Period: repeat the current directions from where you stand now, without turning. If your aim is off the target's line vertically, it also says how far to tilt, for example "aim 3 degrees up".
- On horseback every direction you hear counts from where your horse is heading, not from where you look: "Tavern, door, left, 40 degrees" means steer left. The path beacon counts from the horse too, so the words and the sound agree. Looking is a thing of its own on a horse: Comma turns your view to the target and leaves the horse as it heads, and "aim 3 degrees up" is about your view.
- When you reach a target, you hear it without asking.
- N belongs to the game: it opens the encyclopedia in settlement scenes.

Directions are relative to where you face: "straight ahead", "slightly left, 10 degrees", "right, 90 degrees", "behind you". Distances are in meters, and when a route bends they are true walking distances, not straight-line ones. Targets above or below you are called out.

### The edge of an area

A battle, a town and a village each have an edge, and you can walk across it. The game then gives you ten seconds to come back. After that it takes you out of the scene, and out of a battle.

- One step outside you hear at once: "You are leaving the area! 10 seconds. Back: behind you to the left, 3 meters." That is the game's warning with its countdown, and the way to the nearest point of the edge. The game draws the edge as a wall; the way back tells you what a sighted player sees there.
- Then the last seconds are counted: "5", "4", "3", "2", "1". The count waits until what is being said is over, so it does not cut off an answer you asked for.
- "Back inside." tells you that you made it.
- Ctrl plus O reads the warning again, with the seconds that are left and the way back from where you stand now.

Let go of W to hear it: NVDA stops speaking at every repeat of a key you hold. The warning is said again when the key is up, as it stands by then. "Troubleshooting" has the setting of NVDA's that helps.

## Missions: looking around

- Arrow keys: turn the view in steps, 15 degrees horizontally and 5 vertically. Hold an arrow to keep turning smoothly, 180 degrees a second to the sides.
- Shift plus arrows: fine steps, 5 degrees horizontally and 1 vertically, for precise aiming.
- How far one press of Left or Right turns you, and how fast you turn while one is held, are yours to choose on the mod's options screen (Ctrl plus F11): "Arrow turn, one press" from 5 to 45 degrees, and "Arrow turn, held" from 30 to 180 degrees a second. With Shift it is always a third of what you chose.
- Ctrl plus any arrow: level the view and announce "View leveled."
- Vertical changes announce your pitch, for example "Up 10 degrees." That number is how you aim ranged shots at distance.

Your character moves with W A S D relative to where the camera faces, so turning the view is turning yourself.

## Missions: items and equipment

- When you look straight at an item, an interactable object, or a person, you hear the game's own prompt for it: what it is, then what F does, the two lines a sighted player sees over it. For example "Game Host, Talk", "Chair, Sit" (or "Get Up" while you sit in it), "Center, door" (a door's action is where it leads), "Bodkin Arrows, 23 of 30, Fill", "Hunting Bow, Equip, Hold F Select Item to Replace", "Horse, Mount" or "Horse, Riding Skill Not Adequate To Mount". F is the game's own interact key, so it is not repeated before each action; a held F still says "Hold F". A seat someone is in names them: "Chair, occupied by Townsman". While a screen is open (a conversation, the pause menu) the scene's prompts stay quiet.
- The game talks to a person only within two meters, and while they sit or work at something only when you face them rather than stand behind them. A person you could talk to but not from where you stand reads "Sarkan, busy" instead of "Talk"; an enemy or someone in battle gets no "busy". A thing the game offers no action on right now reads "not available", for example "Center, door, not available" while you sit. F on a refused person says why: "Tavern Keeper is too far to talk to, 2.4 meters." (the limit is two meters, so the tenth is spoken while it matters), "Sarkan is busy, sitting. Come around to face them." or "Tavern Keeper is busy, tending the bar. Come around to face them.", or "cannot be talked to right now" for the rare cases the game forbids outright. F on anything else that does nothing repeats its name with the game's own reason ("Bodkin Arrows, 23 of 30, Quiver is empty"), or "not available". When F is about to act, nothing extra is said.
- F with nothing in focus sits you on the nearest seat within reach, the seat you navigated to first, without having to look down at it. "The seat is taken." and "The seat is out of reach. Step closer." are the refusals; with no seat near at all F says "Nothing to interact." Standing up is F again, as the game has it, and that press only stands you up.
- Two things in that list that would read the same, such as two horses of one kind standing side by side, each say where they are, in the words of the bracket list: "Rouncey, Mount, left, 79 degrees, 1 meter, 1 of 2" and "Rouncey, Mount, right, 72 degrees, 2 meters, 2 of 2". F acts on the one you stopped on.
- Apostrophe and Semicolon: choose what F acts on. They cycle through everything within reach right now, nearest first: people close enough to talk to (with what they are doing), seats, and doors, each with what F does to it, from the game's own prompt: "Chair, Sit, 1 of 3", "Game Host, sitting, Talk, 2 of 3", "Center, door, 3 of 3". A door says where it leads first, then that it is a door. Someone sitting or working whom you are not facing is listed with what they do and the reason: "Tavern Keeper, tending the bar, busy, come around to face them"; once you face her she reads "Tavern Keeper, tending the bar, Talk", since "busy" in this list only ever means not now. F then acts on the chosen one through the game's own interaction: you sit on that seat, talk to that person, or walk through that door, whatever the camera happens to look at. With nothing chosen, F is the game's normal key as above. While you sit, your own seat leads the list with the game's own "Get Up" ("Board game seat, Get Up, 1 of 3"), followed by the people around you: F with the seat chosen stands you up whatever the camera looks at, F with a person chosen talks to them from the seat (the game allows that from chairs, and the tavern board game needs it), and with nothing chosen F stands you up too. If the chosen thing is out of reach by the time you press F, it says "Chair is no longer in reach."; when nothing is near, "Nothing to interact with nearby." Items are not in this list: P picks them up.
- Horses are in the same list. On foot, a horse without a rider that stands within the game's reach reads "Sumpter Horse, Mount", and F mounts it; "Mounted Sumpter Horse." confirms. That reach is short and has a catch: the game mounts only within 1.75 meters of the horse's middle, and a horse's head and chest stop you a little further away than that when you walk straight at it. So a horse is mounted from its side. The Mounts category leads you there: its directions, M's path and the next-turn lines end beside the horse (on its left when you come straight along it), and "Reached Sumpter Horse." is said only once the game would let you mount, so F right after it mounts. Comma turns you to the horse's body. A horse that is close and still out of reach is in the list with the reason, "Sumpter Horse, too far to mount, come to its side", and F says it in full with the distance: "Sumpter Horse is too far to mount, 1.8 meters. Come to its side." Step to its side and press F again; the same choice mounts. When your riding skill is too low for that horse, it reads the game's own reason instead, "Riding Skill Not Adequate To Mount", and F repeats it. To find a horse further away, use the Mounts category of the bracket list and walk to it. While you ride, the list offers your own horse: "Sumpter Horse, Dismount" once it stands still, and F gets you off; "Dismounted." confirms (you hear the same if you are thrown off). The game only lets a rider dismount from a horse that has stopped, so while it still moves the entry reads "stop to dismount" and F says "Stop to dismount." Sighted players also have to look down at the horse to get that prompt; choosing it in the list replaces the look.
- F acts on your latest choice from either list. If you chose something with Apostrophe or Semicolon and then use the bracket list (a bracket key, M, Comma or Period), the bracket target takes over: the older choice is dropped, and once you stand within reach of the bracket target, F sits on it, talks to them, or goes through that door, whatever the camera looks at. While the target is still out of reach, F stays the game's normal key, so you can open a door on the way. A step in the Apostrophe list takes F back. Either way the choice is used once: after F has acted on it, F is the game's normal key again until you choose again.
- A movement key pressed while you sit says "You are sitting. F stands you up." The game holds a seated character in place and gives no sign of it otherwise.
- P: pick up the nearest item within reach, about 3 meters. No aiming needed.
- B: wield the next weapon you are carrying. Use this after picking things up, because picked weapons go to your back or belt, not your hands.
- The game has P and B too, as its keys for the party and the banner. In the combat mode it does not hear them; outside it a press does both. See The combat mode, below.
- Q: read your hands and inventory, for example "Wielding Practice Sword. Offhand: Board Shield. Carrying: Wooden Sword."
- Picking up, dropping, and every weapon switch announce themselves. What you pick up or drop is named as in the game's prompt, with its quality: "Picked up Rusty Falchion." The bracket list names what lies about in the same way. Hands that stay empty say "Hands empty."; while you use something of the scene, such as a weapon rack, that waits until you let go of it.
- G drops the wielded weapon.
- X switches the weapon in hand to its other mode, when it has one: a javelin or a throwing axe between throwing and striking, a long sword between one hand and two. The new mode is spoken with the game's own name for it, for example "Two Handed Sword mode." or "One Handed Polearm mode." A weapon with a single use answers "No other mode.", and empty hands "No weapon in hand."
- A short press of U does the same as X. Held longer, U opens the game's weapon wheel, which is worked with the mouse and slows time while it is open, and it is one more thing in a campaign scene: the game's fleet panel key, which the game answers with "Can't access fleet menu right now!" on every press, because that panel belongs to the map. The mod leaves that one line unspoken in scenes, so U sounds like X there. To hear it again, switch on "Fleet key message in scenes" on the mod's options screen (Ctrl plus F11). On the campaign map the line is always spoken.
- Z toggles crouch and CapsLock toggles walking; both announce your stance.
- R switches between the game's two views and says which one you are in now: "First person view." or "Third person view." The game starts in third person every time you launch it, and a switch holds until you close the game. It matters for your ears: the game's own sounds are heard from the camera, which in third person floats a few steps behind your character, and in first person sits at your character's head, where the mod's sounds are placed from. In first person the game's sounds and the mod's are heard from the same place. So the mod switches to it for you as the first scene of each session begins. If you would rather start as the game does, switch off "Start in first person" on the mod's options screen (Ctrl plus F11).

## Missions: combat

Melee attacks in Bannerlord have four directions, and each has a key of its own. You have them all twice, under the letters and on the numpad, so use whichever lies better under your hand:

- Swing left: J, or Numpad 7.
- Swing right: L, or Numpad 9.
- Overhead strike: I, or Numpad 8.
- Thrust: K, or Numpad 5.
- Block: H, or Numpad 0 (hold).

The numpad always fights. The letters fight in the combat mode, which comes on by itself where you fight. More on it below, under The combat mode.

On the numpad the shape matches the directions: 7 and 9 swing to the sides of the overhead 8, the thrust 5 sits below center, and the block 0 is under your thumb. The numpad needs NumLock ON; with NumLock off, NVDA takes those keys for its own review commands and the game never sees them.

Two numpad keys belong to the game and are useful as they are: Numpad 1 to 4 switch directly to weapon slots 1 to 4 (each switch announces the weapon), and NumpadPlus and NumpadMinus zoom the camera.

Tap an attack key for an immediate swing. Holding a key winds the attack up and releasing it strikes, which lets you time hits.

Ranged weapons use the same keys: hold any attack key to draw or aim, release to fire. Your aim is wherever the camera points, so the flow is: select a target with the brackets, press Comma to face it directly, adjust with Shift plus Up for distance arc, hold an attack key, release. The Period key's "aim N degrees up or down" readout tells you where your aim sits relative to the target. Expect to aim a degree or two above the line at longer distances; arrows fly in an arc.

Blocking: hold H or Numpad 0. With the recommended Auto block setting, the direction matches the incoming attack automatically. The block only goes up against a real attack, so the key can feel dead while nothing is coming at you. That is how the game does it.

### The combat mode

J, K, L and I are keys of the game's as well: its quests, kingdom, clan and inventory. The combat mode keeps the two apart, so that a swing opens no panel and a panel key swings no sword.

- While it is on, J, K, L, I and H are the fight's alone. So are P, which picks up, and B, which takes the next weapon. The game does not hear any of the seven.
- While it is off, J, K, L, I and H are the game's alone. P and B then act for the mod and for the game at once: P picks up, and it also opens the party screen where the scene allows that.
- The numpad fights in both.

It goes by itself, and you hear "Combat mode on." and "Combat mode off." It is on in battles and sieges, in the rounds of an arena or a tournament, in duels and in brawls. It is also on in a raid on a hideout, while you sneak, in a prison break, and on the training field. While you deploy your troops before a battle, it is still off. In a town that you entered in disguise it stays off, since you are not meant to fight there.

After a round in an arena the arena's master talks to you at once, and you hear "Combat mode off." when that talk is over. If you go from that talk straight into another round, nothing is said: the mode is on, as you heard it last.

Ctrl plus Tilde switches it by hand, in any scene. Tilde is the key above Tab. What you set stays until a fight begins or ends, or until you leave the scene. After that it goes by itself again. So you can look into your quests in the middle of a raid: Ctrl plus Tilde, then J. Press Ctrl plus Tilde again before you fight on. In a battle and in an arena's round the game opens none of its panels, whatever the mode: there it only says that you can't access it.

After a fall the keys of the fight say "You are down. The battle continues.", as the other keys of your body do. Ctrl plus Tilde still works then.

You can do without the mode, for example where an update of the game breaks it: the line CombatMode=false in settings.txt, in the mod's folder, switches it off from the next start of the game. Then the letters fight in every scene, and the game hears all seven keys as well. Ctrl plus Tilde then only says "Combat mode is switched off in settings.txt." The mod's options screen has no row for it.

Where the mod cannot keep a key from the game, for example after an update of the game, it says so once: "Combat mode is not available: the game hears the fight's keys as well." All your keys still work. They then act for the mod and for the game at once.

## Keys to avoid in missions

- T, Y and Enter open the game's event log, which holds the whole keyboard until Enter or Escape closes it. You hear that it is open ("Event log", and "Event log closed." afterwards), and you can read it meanwhile: see The message log.
- O, held, opens the game's wheel of taunts, which only the mouse can choose from. Ctrl plus O is the mod's alone: it reads the objectives and opens no wheel.
- Backspace is the game's own "view orders" key: in a battle it opens and closes the order panel. That is why tracking sits on Equals, the key beside it.
- In campaign missions the game keeps its panel keys live (B banner, C character,
  I inventory, J quests, K kingdom, L clan, N encyclopedia, P party, U fleet). Where
  a panel cannot open, each press is answered with a "Can't access ... right now!"
  message, which the mod reads. In the combat mode the game does not hear I, J, K, L,
  P and B, so a fight is free of those messages. C, N and U still draw them.
- With NumLock off, NVDA uses the numeric keypad for its review commands and none of the numpad keys reach the game: not the mod's Numpad 7/8/9/5 attacks and Numpad 0 block, and not the game's Numpad 1 to 4 weapon keys. Turn NumLock on to fight from the numpad; B cycles weapons either way.
- F1 through F9 are the game's battle order keys, fully narrated in battles (see Battles: commanding your troops). In missions without an order interface the mod answers "No battle orders here."

## The training field (tutorial)

The story begins here, and it is a good place to get used to walking, aiming and blocking by ear. Take your time. Nobody can die on this field, you included, and a training fight that you lose can be started again.

One rule of the field can surprise you: while no training is running, it takes away every weapon you hold, at once. So leave the weapons that are on display where they are. Every training goes the same way:

1. Cycle targets to the training you want, for example "Melee Training", and walk to it (or press M to face the path, then hold W).
2. Inside the area, cycle targets again: the individual rack stations appear.
3. Stand at a rack and press F when you hear its name. That starts the session and the game hands you the right weapons.
4. Press B if you need to draw the weapon, then follow the objectives (Ctrl plus O re-reads them).

Stay inside the area you train in: leaving it ends the training, and the game takes the weapons back.

The trainers: the game calls all five of them Training Master, so the lists read each by its training: "Melee trainer", "Ranged trainer", "Mounted trainer", and in advanced melee the "Rookie trainer" and the "Veteran trainer", as the game's objectives call them. "Reached" and the walking guidance use the same words.

They have a category of their own, Trainers, just before Points of interest, and stand in no other. The game counts some of them as your enemies, the Melee trainer all the time and the Rookie and the Veteran trainer as their training goes. A sweep plays those as enemies all the same, and Shift plus Slash counts them under Hostile. So a growl on this field is a trainer. The Melee trainer growls whenever you are near, and does nothing to you until you train with them.

For archery: after selecting the bow training, navigate to "Shooting position". Standing there activates the targets, which appear as "Target" entries in your target list. Cycle to one, press Comma to face it, arc your aim up a degree or two with Shift plus Up, hold an attack key to draw, release to shoot. Hits and broken targets are audible in game.

For melee defense objectives like "defend from the left": make sure the Auto block setting is on, then hold H while the trainer attacks. The next objective comes as you parry, with H still down, and your screen reader may cut it off. Let go of H, and the mod says it once more.

## Campaign map

The map is where you spend most of a campaign: you travel, trade, gather soldiers, and look for trouble or keep out of its way. Space stops time whenever you want to think, so there is no hurry.

These keys tell you how things stand, whenever you ask:

- F1: date, time, and whether time runs, as the map bar shows it: "Paused", "Playing" or "Fast forward". Time also stands still, and F1 says "Paused", when your party has come to the spot you sent it to or has lost the party it chased. Your next order starts it again.
- F2: gold, influence, party size and wounded, party morale, and your party's speed (the number the map bar shows).
- F3: current location. While you are held prisoner, where you are held, in the game's words.
- F4: your character's level, attributes, and top skills. In character creation F4 reads the panel of your choices, as F1 does there; see "Character creation: the steps of your story".
- F5: the game's own quicksave, an instant save with no menu. It appears in
  Saved Games like any other save.
- Ctrl plus O: re-read current objectives and tutorial hints anywhere, all in one line,
  the one that came last first. The game hides
  a tutorial hint on every screen change and shows it again when you return; the mod
  speaks a hint once and stays quiet while the same hint comes back, until a different
  hint has been spoken. Ctrl plus O always reads the current one.

The game itself has nothing on F1 to F4 on the map or in character creation. In missions they are its keys for battle orders, and these status keys stay silent there. In character creation F1 and F4 read the panel of your choices, and F2 and F3 rest.

You can also steer your party yourself: on the campaign map the arrow keys do that, and
they are the game's own. Hold an arrow and your party goes that way (as the camera looks),
with time running while you steer. It goes well with the compass directions that the
brackets give you. The two take over from each other: G sends your party to the chosen
destination again, and an arrow gives you the reins back.

When you arrive somewhere, the menu of that place opens and reads itself. It is a list like any other, and so is the menu of an encounter.

### Travel by keyboard

- Right and left brackets: cycle destinations, nearest first. Each announcement gives the name, compass direction, and travel time at your current speed, then what the screen shows beside the name, and the place in the list: "Poros, hostile, southeast, about 9 hours away, Southern Empire, 2 of 53."
  - Where your party stands there is no way to go, and you hear that in place of the direction and the time: "Poros, yours, your party is here, Southern Empire, 1 of 53." It is so in a place you are in, at its gate after you left it, and in your siege camp before it. A quest's person who is in that place has the same words.
- Shift plus a bracket: switch destination category. Categories are Towns, Castles, Villages, Parties, Hideouts, and Quest targets.
  - After the name of a town, a castle or a village you hear whose side it is on, which the screen shows by the name's color. "hostile" is at war with you, "yours" is your own kingdom's, and "allied" is an ally's. A neutral place has no word.
  - Towns, castles and villages end with the kingdom they belong to, which a sighted player knows by the banner beside the name. Where a clan without a kingdom holds the place, you hear the clan.
  - A village says what it produces, before its kingdom: "Sagora, west, about 14 hours away, Sheep, Southern Empire, 5 of 53."
  - "Under Siege" and "Rebellion" are the pictures above a town or a castle. "tournament" is the one beside a town's name; the game shows it only while your party can see the town, so farther away it is not said.
  - "quest available" (or "2 quests available") means that notables there have work for you: the question mark beside the name. Once you accept a quest given there, it changes to "your quest here". A place that one of your quests points at, or that has someone the quest points at, adds "part of your quest". Like the tournament's, these pictures are on the screen only while your party can see the place, so farther away they are not said. Villages carry them too, only more rarely than a town with its many notables.
  - Where you have switched off a quest's tracking in the quest journal, the game takes the pictures for its people off the map, and "your quest here" goes with them. A place that the quest points at itself keeps "part of your quest".
  - Parties are the mobile groups your party can currently see on the map (raiders, lords, caravans); traveling to one chases and engages it, which is how you hunt the tutorial's raider bands. After the name you hear "hostile" for an enemy, and the number of troops fit to fight: "Looters, hostile, 12 troops, west, about 2 hours away, 1 of 5." The number is left out where the game shows a question mark instead.
  - An army goes by the name and the number of the party that leads it: "Derthert's Army, 420 troops". The parties that joined it are listed too, without a number, since the screen shows none for them.
  - Hideouts are bandit hideouts the game has revealed to you. On screen a hideout is an unmarked cluster of rocks near a floating label that even sighted players struggle to find by hovering; here it is just a destination. Its name's color says "hostile" too. It ends with the bandits its banner stands for, for example "Sea Raiders". The game shows a hideout's pictures from any distance once it is found, so one that a quest points at says "part of your quest" from anywhere.
  - Quest targets are every objective your active quests are pointing at, near or far (settlements, people, parties), each read with its quest's name, for example "Radagos' Hideout, hostile, northeast, about 2 hours away, for Find the Hideout of Radagos' Gang". What the screen shows beside the name follows, as in the other categories. Toggling a quest's tracking with Space in the quest journal adds or removes its targets here. Tip: from Towns, Shift plus Left bracket reaches Quest targets in one press.
  - A quest person who is nowhere on the map right now (not in any settlement or traveling party) is not listed under Quest targets, the same way the sighted map shows no marker for them; check the quest journal with J for what the quest wants instead.
  - A quest's party is listed also where your party does not see it. The game chases no one it cannot see, so G says "Radagos's Party out of sight." there. Travel to a place near it first.
- M: repeat the selected destination from your current position. After you load a game or begin a new one, nothing is selected yet.
  - A party you chose may have got out of sight since. M and the brackets say so first and go on with the nearest one: "Temion's Party out of sight. Looters, hostile, 12 troops, west, about 2 hours away, 1 of 5." Period, Ctrl plus Period and G say only that it is out of sight. It stays chosen, in case it comes back.
- Period: the details of the destination you chose last, with a bracket, a category key or M: all that the game shows while the mouse is over it. For a town far away that is "Poros. Owner. Clan: Leonipardes. Faction: Southern Empire. Culture: Empire. Bound village(s): Canoros, Tevea, Zestea. Parties: unknown." In a town you know more about, its walls, food, prosperity, loyalty and defenders follow.
  - A party's details are what it does, its clan and kingdom, its speed, and its troops with their kinds: "Troops: 45, 3 wounded". What the game hides, you hear as "unknown".
  - The game counts whoever is in sight, so a hidden number of troops is rare. Where there is one, the game shows question marks, and how many there are tells the size. You hear that too: "Troops: unknown, up to 100". The sizes are up to 10, up to 100, up to 1000 and more than 1000.
  - At a battle, a raid or a siege the game shows the two sides, and so you hear them one after the other: "Field Battle. Attackers: Temion's Party, Southern Empire, Troops 60, 4 wounded. Defenders: Looters, Looters, Troops 21."
  - Once you have moved the camera, Period reads the ground under it instead, as told below. The next bracket, category key or M turns it back to your destination.
- Ctrl plus Period: the encyclopedia page of the same destination: a town's, a castle's or a village's own, and for a lord's party or an army the page of the lord who leads it. Escape in the page brings you back to the map, with the same destination chosen. For a hideout, a caravan, bandits or the ground you hear "No encyclopedia entry here."
- G: travel to the selected destination. The game's own travel rules apply, and the announcement reminds you if time is paused, so that Space has to start it. When you are already there, at a town's gate for example, G says "Arriving." and the game opens the place at once, even while time is paused.
- Space, 1, 2 and 3: the game's own time keys. Space pauses and starts time, 1 pauses it, 2 plays and 3 is fast forward. The mod says what time does then, in the words of F1: "Paused.", "Playing." or "Fast forward."
- Shift plus G: the map click, described under looking around the map below. On your own party it holds position ("Holding position."), on a spot you panned to it travels there.

### Parties in sight

On the campaign map, and in every menu that waits there, the mod says by itself when an enemy comes into your party's sight: "Hostile Looters in sight." Several at the same moment are counted: "3 hostile parties in sight." The line has no more than that. How many they are and where, you hear in the brackets' category Parties.

- An enemy's line comes at once. It cuts off a line of the game's message log, but never the answer to a key: then it waits until the answer is over.
- Each party is said once. When it has been out of sight for six hours of the campaign's time, it counts as new.
- The other types of parties are silent until you switch them on. Their rows are on the Speech tab of the mod's options screen (Ctrl plus F11), and so is the one for enemies: "Enemies in sight", "Lords and armies in sight", "Caravans in sight", "Villagers in sight" and "Other parties in sight", such as a town's patrol. You hear "Caravan of Zimena the Freedwoman in sight.", and where many pass, "4 parties in sight."
- An enemy's caravan counts as an enemy, and so do an enemy's villagers.
- When you lose the party you travel to, or the one you chose last with the brackets, you hear that once: "Temion's Party out of sight." If you were traveling to it, the game gives the chase up and your party stands still. No other party is said to leave. You hear this on the map only, or after you turned to it from a menu.
- A menu that waits is, for example, your siege camp, or waiting in a town or a village. "Menus that wait" says more of them. There you hear who comes as on the map, also as a prisoner.
- In any other menu, such as a town's first one, in a talk and on another screen nothing is said. The same holds after you turned to the map from such a menu, where time stands still. Once you travel on, or wait, you hear who has come meanwhile and is still there.
- Who is in sight when you load a game is not said, since nobody has come. The parties that joined an army and hideouts are not said either.
- From 10 in the evening to 2 at night your party sees only half as far, so whoever comes then is close.

### Looking around the map

Sighted players pan the map camera away from their party to study the land, and so can you, with the game's own keys.

- W, A, S and D: pan the camera. With Shift held it pans faster. While you hold one of them, nothing is said.
- As you let go, the point under the camera is read in one short line, the way a destination is read: the terrain there, its direction from your party, and the travel time at your current speed. For example "Plain, east, about 2 hours away."
- When you press another key just before you let go, you hear its answer whole. After Period, Home, M, G or a bracket the line is left out. After any other, such as F1 or PageUp, it follows.
- Q and E: turn the camera around its point. The point stays the same, so nothing is read.

Terrain words are the game's own: Plain, Steppe, Forest, Desert, Snow, Mountain, Swamp, Dune, Lake, River, Fording, Bridge, Beach, Cliff, Canyon, Water, Coastal Sea, Open Sea. Where the game has no ground to travel on, as under a town's walls, "No open ground" stands in the terrain's place. Beyond the map's edge you hear "Off the map." While the camera follows your party, nothing is read, since it moves with every step.

- Period, after you moved the camera: the point's details. After the short line come the terrain's effect on travel (see below) and the nearest settlement from that point with its direction and travel time, for example "Forest, east, about 1 hour away. Slows travel by up to 30 percent. Nearest settlement: Poros, north, about 2 hours away."
- Home, then Period: your party's own speed breakdown. The point is "Plain, your party is here", and what follows is the hover tooltip sighted players get on the map bar's speed number: the base speed, then every bonus and penalty by name (cavalry, cargo, wounded, forest, night, and so on), then the total. Last comes the nearest settlement. Where your party is at it, as at a town's gate, you hear that in place of the way there, in the words of the brackets: "Nearest settlement: Poros, your party is here."
- Shift plus G: the map click, on whatever the camera looks at. The game itself has no keyboard key for the click, so this one is the mod's.
  - On a spot you panned to it travels there: "Traveling there, about 2 hours away." It follows the same rules as G: the pause reminder, and the game's own refusals. Those are "Cannot travel there." for open sea without a ship or ground no party can cross, and "Your party is in an encounter." during one. Afterwards the camera goes back to following your party, as it does after a sighted click.
  - On your own party it is the click on your party, which the game treats as an order to stop: "Holding position."
- PageUp and PageDown: zoom in and out. A tap is one notch of the mouse wheel; holding the key keeps zooming.
  - The result is read as a height between the closest and the farthest view the game allows: "Camera height 40 percent.", "Closest view.", "Farthest view."
  - Near the ground a step is small, so below 1 percent and above 99 the height has one decimal: one tap of PageDown from the closest view says "Camera height 0.2 percent." or so.
  - The game zooms around the mouse pointer. That can move the camera's point a little once the camera has left your party. You then hear the point after the height, as the camera comes to rest.
  - Zoomed out, W, A, S and D cover more ground per second. Zoomed in, fine positioning is easier.
- Home: bring the camera back to your party, with the game's own camera move ("Camera back on your party."). Period then reads the point your party stands on.

Terrain and travel speed: the game's speed rule (as of v1.5.7) slows a party in forest by 20 percent, crossing rivers, fords and bridges by 30 percent, and in desert or dunes by 10 percent; scouting perks and a matching culture reduce these, which is why the lookup says "up to". The lookup reads these numbers from the game itself, so they stay right when an update changes them.
Snow on the ground costs nothing by itself, but snowy weather slows everyone by 12.5 percent, and night on land by 25 percent. Sighted players do not see a number for a distant spot either; they see their current speed on the map bar, which F2 reads, and its breakdown on hover, which Home and then Period read.

### Menus that wait

Some menus let time run while they are open: your siege camp, waiting in a town or a village, an army you march with, a raid on a village. The game's time keys work there, and the mod says what time does then, as on the map: "Paused.", "Playing." or "Fast forward."

- 1 pauses time, 2 plays and 3 is fast forward. The menu names them after its text, for example "You are besieging Vostrum. You are commanding the besiegers. Up and down browse options, Space selects. 1 pauses time, 2 and 3 run it. Ctrl plus M turns to the map."
- Space on an option only chooses it, or says why it cannot be chosen. Time stays as it is, for the game does not see that press. The same holds on a row of the panel beside the menu.
- Space on the menu's own text is the game's time key, as on the map. Home takes you to that text.
- Time can stop there by itself, for example after an event, or when another party leaves a siege you are in. The mod does not say so by itself: F1 tells you whether time runs, and 2 or 3 starts it again.
- Where the mod cannot keep a key from the game, or the combat mode is switched off in settings.txt, Space on an option does both: it chooses, and it pauses time or runs it. You then hear what time does after the option's own words.

### From a menu to the map, and back

In every menu over the map, such as a town's, your siege camp's or an encounter's, Ctrl plus M takes you to the map's keys. The menu stays open, nothing in it is chosen, and it keeps your place. It works from the panel beside the menu as well.

In a menu that waits you hear "Map. The brackets, M and Period read the map around you. Space pauses or runs time. Ctrl plus M returns to the menu." In any other menu, such as a town's first one, time stands still, and the words say so: "Map. The brackets, M and Period read the map around you. Time stands still. Ctrl plus M returns to the menu." So you can hear who is near before you leave a town.

- The brackets, M, Period and Ctrl plus Period, PageUp and PageDown, and F1 to F4 do what they do on the map. Slash opens the list of the map's notices, and in an army the short list with the army's panel.
- Space, 1, 2 and 3 are the game's time keys there, if the menu waits. In any other menu the game takes none of them, and you hear "Time stands still in this menu."
- In a menu that waits you hear who comes into sight, as in the menu itself. To hear where they are, use the brackets here.
- G, Shift plus G and Home would move your party or the camera, which the game does not do while a menu is open. They say the game's reason, for example "You cannot perform this action while you are in a siege." Where the game gives none, as in a town, they say "Not while a menu is open."
- The arrows, End, H and U belong to the menu and do nothing meanwhile. They say "On the map. Ctrl plus M returns to the menu."
- Ctrl plus M again brings you back to the option or the panel's row that you were on, and reads it. If you were on the menu's own text, you hear the menu's title, or its text where it has no title.
- The turn ends by itself when the menu closes or becomes another one, and when a screen, a talk, a question or the event log comes up. You then hear what is in front of you, and in the menu you stand on its text.
- The game can put another menu in place by itself, for example when a raid is over, or when the army you march with reaches a town. If Ctrl plus M is the first key you press after that, it reads you the new menu. Press it again to turn to the map.
- While you are held prisoner the key says "The map's keys work here already." In a scene Ctrl plus M is the path beacon's key.
- Shift plus Tab is the same as Tab to the game: it leaves the menu, also while you are on the map that you turned to. In a siege that you lead, the game then asks whether to leave it, and a second press answers with "Go on." and gives up the siege. In a siege that another lord leads, one press takes you out of it at once, and out of their army if you are in it.
- You can give the turn another key: on the Controls tab of the mod's options its row is "Turn to the map". If the game has that key too, as it has F5 for its quick save, the mod keeps your press from the game.
- Where the mod cannot keep a key from the game, or the combat mode is switched off in settings.txt, there is no turn on such a key: the menu does not name it, and the press is the game's. Ctrl plus M works there all the same, since the game does nothing with M.

### Besieging a town or a castle

While you besiege a town or a castle, you wait in the siege's menu, and time runs there as in any menu that waits.

- Your side builds its siege camp first. The map draws that as a bar, and the menu's text ends with it, for example "You are besieging Vostrum. You are commanding the besiegers. Building Siege Camp: 40%." Home reads the text again, with the number as it is then. A new number is never said by itself. Once the camp is ready, that part is gone.
- What becomes ready is said by itself, once: "Siege camp ready.", and then each siege engine of your side by the game's name, such as "Battering Ram ready." While you are inside a town or a castle that is besieged, you hear of the engines on its walls the same way. What was ready before you loaded the game, or before you joined the siege, is not said.
- In a siege that you began, the game builds no engine by itself: you choose them. An assault without any goes over ladders, with no ram and no towers. If the camp is ready and you have chosen none, you hear it that one time: "Siege camp ready. No siege engine chosen."
- When another lord commands, the game chooses. If you take the command over from them, the game goes on with their plan until you put an engine on a place yourself. Until then it can also fill a place that you have just cleared.
- The menu's last row, "Siege engines", opens the list where you choose them. The next section describes it.
- The panel beside the menu, one press of Slash away, reads both sides as the screen shows them, for example "Defenders: 812, heading", "Power 16%", "Morale 48.5", "Food 12 days", "Walls 20000", and then the parties. The section "Meeting a party, and the panel of a settlement" says more of it.
- An enemy who comes into sight is said there too, for example an army that comes to relieve the town: "Hostile Derthert's Army in sight." Ctrl plus M and the brackets then tell you where it is.

### The siege engines

During a siege the map shows, over the town, each place where an engine can stand, an empty one as a circle, and each wall with a bar for how much of it still stands. A sighted player clicks on the places. The mod reads all of it as a list. Space on "Siege engines", the last row of the siege's menu, opens it, and time stands still while it is open.

The list has three parts, and H goes from one to the next: "Your siege engines", "Walls" and "Enemy siege engines".

- Outside the walls there is one place for a ram, two for towers and four for engines that shoot: "Ram's place", "Tower's place 1", "Ranged place 1". The besieged have four places on their walls: "Place 1" to "Place 4".
- A place says what stands there, and how it stands, in the game's words: "Ram's place: Empty", "Ram's place: Battering Ram, In Progress: 40%, Currently Building", "Tower's place 1: Siege Tower, In Progress: 0%, In Queue: 1", "Ranged place 1: Trebuchet, Hit Points: 100% (3200 / 3200)".
- A wall says "Wall 1, Hit Points: 85% (425 / 500)", or "Wall 2, Breached".
- Period reads the rest that the mouse shows: what the engine is for, what it costs to build, and for one that shoots its rate of fire and its damage.

To choose an engine:

- Space on an empty place of yours opens what can be built there: "Battering Ram" on the ram's place, or "Ballista", "Onager, 1 in reserve" and "Trebuchet" on a ranged one. Period reads each before you choose.
- Space on one of them chooses it. You are back on the place, and it reads itself: "Ram's place: Battering Ram, In Progress: 0%, Currently Building". Left goes back without a choice.
- You can choose before the camp is ready. The camp is built first, and then one engine at a time, in the order in which you chose them. One from the reserve is finished already, and only needs two hours of the game to stand.

To take one away, press Space on it. The game has one button for it, and Space presses that:

- "Cancel", while the engine is being built. It throws the engine away with all the work in it. The game does not ask, so the mod does: "This throws away the Battering Ram, 40% built. Enter does it, Escape keeps it."
- "Move to Reserve", once it stands. The engine is kept, and you can put it on a place again.

Left on the list itself, or Escape anywhere in it, closes it: "Siege engines closed." You are back in the menu.

- When another lord commands the siege, you can read the list but not choose. Space on a place of your side says the game's "You are not in command of this siege."
- Once the walls are taken and the fight goes on in the lord's hall, the row is gone from the menu, since the game takes no new engine then.

### Held prisoner

While you are held prisoner, the game's menu has nothing to choose. It opens with its text and then the keys that work there, for example "You are taken captive by Deserters. Space pauses or runs time. The brackets, M and Period read the map around you."
Space there is the game's own time key, as on the map, and the mod says what it did: "Paused.", "Playing." or "Fast forward." So do 1, 2 and 3.
The brackets and M choose and read the places around you, and PageUp and PageDown zoom. The camera follows your captor. Period reads the details of the place or party you chose last, and Ctrl plus Period opens its encyclopedia page. Until you choose one, Period reads the ground where the camera looks.
G, Shift plus G and Home would move you or the camera, which the game does not allow a prisoner. They say the game's reason: "You cannot perform this action while you are imprisoned." Up reads the menu's text again.
When the menu turns into one with options, such as an offer to free you, its text ends with the keys for browsing them.
F3 then says where you are held, in the game's words, for example "Prisoner of Deserters."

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
Enter to confirm. Before you have chosen, Enter says: "You must select an option". The
outcome lines ("You paid 100")
read automatically afterwards. An event keeps the keyboard even when it fires just
as you arrive somewhere and the settlement menu opens underneath. Answer the
event first, and the menu takes over when it closes.

## Story notices

At some turns the game covers the whole screen with a scene and a few words: a wedding, a
birth or a death in your clan, the day you join a kingdom, a step of the main story. The mod
says "Notice", then the words, and then "Press Enter to continue."

- Enter closes it. The game itself takes only a click of the mouse there, so this key is the
  mod's. You then hear the name of the screen that you are back on. Over the open map nothing
  more is said.
- Until then nothing behind it can be done, as for a sighted player. The keys of the map, of a
  menu and of a screen rest, and so do the time keys. Each says "A story notice is up. Enter
  closes it.", and nothing else happens.
- Ctrl plus O reads the notice again. F1 to F4 still read what they always read.
- The mod's options and its console do not open meanwhile, and say the same line.

### A notice with buttons

Before you execute a lord, the game asks once more, on such a notice. You hear the question,
what the deed costs you, and the keys: "Notice. Do you want to execute dey Tervagne? Hurts your
reputation. Starts a blood feud. Down goes to Forget It, then to Execute Him. Enter or Space
presses the one you are on. Escape is Forget It."

- Down and Up go through the buttons, and End to the last one. Up from the first button, or
  Home, reads the question again.
- Enter or Space presses the button you are on. Before you go to one, they press none and say
  so. An Enter out of habit executes nobody.
- Escape is "Forget It", wherever you are on the notice.
- Period reads all that the mouse shows over the button. On "Execute Him" that is what each
  clan will think of you.
- After "Execute Him" the notice stays up and says what was done. Enter closes it.
- "Forget It" closes the notice at once.

You come to this question from two places: from the button Execute Prisoner on the party
screen, and from the talk with a lord you have just defeated. After that talk, "Forget It" takes
the lord prisoner.

A few notices of the story have only one button, such as "Proceed". They end in "Enter presses
Proceed." Enter then presses it from anywhere, and a second Enter closes the notice.

## The panel of an army

While your party is in an army, your own or another lord's, the map shows a panel with the
army's numbers and its parties. The game made it for the mouse alone. The mod reads it to
you as a list. Time stands still while the list is open, and goes on as before when it
closes.

In an army Slash opens a short list of two rows, on the map and from a menu: "Notices, 3"
and "Army". Space or Enter opens the one you are on, the notices (see "Notices on the map")
or the army's panel. Slash or Escape closes the short list. Both rows are there for as long
as you are in the army. With no notice on the map the first one reads "Notices, none".

The panel reads as the screen has it, from left to right:

- "Cohesion: 64". When the screen colors it as low, at 30 and below, "warning" follows.
- "Army's Food: 1250", then "Troops in Army: 812, 34 wounded".
- The parties, the leader's first: "Derthert's Party, leader, 95". The number is that of its
  healthy members. "On the way" marks a party that has not reached the army yet. Its ships
  and your quests follow, where it has any.
- Army Management, while you lead the army. Space opens it (see "Managing an army"). When
  it is greyed out, you hear the game's reason.

Press Right or Period on a number to hear what the mouse shows over its picture: what changes
the cohesion, for how many days the food of each party lasts, and what kinds of troops the
army has. Period on a party reads what the mouse shows over its portrait: its clan and its
kingdom, its speed, and its troops with their kinds.

Space on a party opens its popup, as a click on its portrait does. It works as on a
settlement's panel: the party's name, its lines, its actions in the game's order, and
Close. A line can say how far away the party still is: "Distance to Army Leader: 5 hours".
Left on any row closes the popup. These are the game's actions:

- Donate Troops: opens the screen on which you give the party some of your troops.
- Talk to Party Leader: opens the talk.
- Show in encyclopedia: opens the page of the party's leader.
- Dismiss from Army, while you lead the army: sends the party away. You hear the game's own
  line, that it has left the army. The panel stays open, and you are on the party that took
  its place. Where the action is greyed out, you hear the game's reason, for example that
  you are in an encounter.

Donating and talking are there while the party is close to yours, talking only outside a
settlement. Ctrl plus Period on a party opens the page of its leader without the popup.

What opens something of the game's closes the panel first: you hear "Army panel closed.",
and then what has opened.

Slash or Escape closes the panel and brings you back to the map, or to the menu that you
came from. When the army ends, the panel closes by itself.

## Notices on the map

Some news comes as a small picture at the edge of the map, with a short sound: a decision
of your kingdom that waits for you, a courier with an offer, a party of yours without a
leader. The mod says such a notice as it comes, by its title and its text, for example
"Peace Offer. A courier bearing a peace offer from the Southern Empire has arrived at the
court of your realm." A decision says what it is about: "Decision: Owner of Vostrum."

A notice waits its turn and cuts nothing off, and only a key of yours cuts it off. The game
tells some news twice, in a notice and in the message log or a banner: a declaration of war,
a peace, a siege of your town, a death, a birth, a marriage. Those you hear once, from the
log or the banner.

Slash on the map opens the list of the notices that stand there, those too that the screen
hides for want of room. The newest is first, each with its title and its text. Time stands
still while the list is open, and goes on as before when it closes. With nothing there you
hear "No notices." After you load a game, the mod says how many there are, behind the map's
first line: "3 notices. Slash opens them."

- Up and Down: browse.
- Space: opens the notice, as a click on its picture does. The list closes first. For a
  decision, a war or a peace the kingdom screen opens, for an offer the game's question, for a
  birth or a death its scene. For a trait you have gained or lost the character sheet opens, and
  you begin at its heading "Traits". Where nothing is behind a notice, as behind a war while you
  belong to no kingdom, you hear "No action here."
- For a siege, a rebellion or a fief that is yours now, the game turns its camera to the
  place. As the list closes you hear the place, and then the ground the camera goes to:
  "Sestadaim Castle. No open ground, northwest, about 5 days away." The place is what you have
  chosen in the brackets then: Period tells more of it, G travels there, and Ctrl plus Period
  opens its encyclopedia page. For a new army the camera goes to its leader, and you hear the
  ground there, as after a pan. "Show on map" on the clan screen and on the kingdom screen
  does the same, unless a menu is open over the map: then the game leaves the camera alone.
- U: puts the notice away, as a right click does. "Put away." is said, and the notice you are
  on then. Where that refuses an offer, the mod asks first: "Putting this away declines the
  offer. Enter puts it away, Escape keeps it." Two kinds stay until they are opened, a
  child's education and an execution in a blood feud: "This one has to be opened."
- Slash or Escape: closes the list.

A notice can also end by itself, when a siege is over or a decision is made. It then leaves
the list, and the one in its place is read.

While you are in an army, Slash first opens a short list of two, the notices and the army
(see "The panel of an army"). The line after a load says so then: "3 notices. Slash opens
them or the army."

From a menu, as in a town, Slash goes on to the notices too, behind the panel beside the
menu, as long as there are any. The menu's hint says so: "Slash opens the settlement panel,
then the notices." In an army it goes on to the short list, with notices or without: "then
the notices or the army." When you close the list there, you hear the menu's title again.
Under a menu the game's camera stays where it is, so a notice that would only move it says
"No action here."

## An offer of marriage

Another clan can offer a marriage for someone of your clan. It comes as a notice on the map,
and Space on it in the list of notices opens it. Its notice is gone then, and the offer stays
up until you answer it. An offer that you leave unopened lapses after two days.

The game shows two people side by side: the one of your clan, and the one who is offered. The
mod reads one after the other. It opens with the game's title and the keys: "Marriage offer
from dey Meroc. Up and down read, H goes to the next person. The last two rows decline and
accept."

- Each of the two: the name, then the clan, the age, the occupation and the relation with you.
  Then the traits, and each attribute with its skills: "Vigor (3)", "One Handed 40".
- "Consequences" says what the marriage brings: who joins which clan, and what you gain.
- The last two rows are the game's buttons, "Decline" and "Accept". Enter or Space on one of
  them answers at once, and you hear "Offer declined." or "Offer accepted." On any other row
  they say "No action here."
- Escape opens the pause menu, as on the map. The offer stays open beneath it. A game saved
  from there does not keep the offer: answer it first.
- H goes from the one to the other, then to the consequences and to the buttons.
- F1 says in one line who the two are, how old they are, and what the marriage brings.
- Period on a trait or a skill reads what the mouse shows over it. Ctrl plus Period on a name
  opens that person's page in the encyclopedia, and on a clan the clan's. Escape there comes
  back to the offer.

After you accept, the game shows the wedding as a story notice. If the two cannot marry yet,
it says that the ceremony is being prepared.

## Choosing an heir

When your character dies, the campaign goes on with someone of your clan who is of age, and you
choose who. Companions cannot be chosen. A window opens with the game's title and the keys:
"Assign As Clan & Faction Leader. Up and down browse; Left and Right on the first row change the
heir. Enter confirms, and the game asks first."

- The first row is the heirs: "Heir, selector, Ira, Daughter of Derthert, 1 of 3". Left and
  Right go from one to the next.
- The rows below tell of the heir you chose there: the age, the culture, the occupation, the
  traits, and each attribute with its skills. Period on a trait or a skill reads what the mouse
  shows over it.
- Enter has the game ask, wherever you are: "You will play on as Ira. Are you sure?" The last
  row, "Select As Main Character", does the same with Space.
- Escape does nothing here: the game waits for your choice.

Often a story notice about the death then comes over the window. Enter closes the notice. The
window then says its title again, and has the keys.

If nobody else of your clan is of age, the campaign ends. "The end of a campaign", further down,
tells of that.

## The quest journal

Lost track of what you were doing? Press J on the campaign map to open your quests.
Active quests read first, then old ones, each with its name, the time remaining where the screen shows one, and whether it
is the main quest or tracked. An old quest says whether it succeeded or failed. Right
opens the focused quest's log entries (the story so far, with dates), Left comes back.
An entry with a task reads the task last, with its progress, as in "Poachers defeated
2/5". Space or Enter toggles tracking on a quest. Escape closes. Where the mod cannot keep
a key from the game, or the combat mode is switched off in settings.txt, Enter closes too.

## Finishing the tutorial: Radagos' hideout

After defeating the raider parties and rescuing the traveller, the story reveals Radagos' hideout on the map. Switch the travel category to Hideouts (or Quest targets) with Shift plus a bracket, select "Radagos' Hideout" with the brackets, and press G.

Before attacking, make sure your party has at least four members; F2 reads your party size. With fewer, the Attack option is disabled and says why. Recruit in the village if needed.

In a raid on a hideout the game shows at the top left what to do next. The mod says it as it comes: "Objective. Locate the Main Camp. Sneak your way through the sentries." Where a camp has to be cleared, it says how many have fallen each time one does: "3 of 12". Ctrl plus O reads the whole of it. The same goes for a prison break.

At the hideout, the arrival menu offers Attack and Leave. Attack starts a normal mission: use the mission navigation and combat keys, with your brother and troops fighting beside you. The assault ends in a conversation with Radagos himself. Choose by number: duel him one on one, or send your men in together. Do not be afraid to lose here: the story rescues you, heals everyone, and lets you attack again once you are ready.

After the victory conversations, a chest menu continues the story, your brother asks you to choose a family name (a text dialog with typing echoed), and then the banner editor opens. It is all about looks, so just press Enter to accept the default banner and continue. From there on the campaign is yours.

## Choosing who comes along: the Manage Troops popup

Some missions take only part of your party. Attacking a hideout, for instance, lets a handful of troops in, and the game opens a "Manage Troops" popup before the assault. It announces the crew so far against the limit, for example "Chosen crew 15 of 15", and lists your troop stacks as "Imperial Archer, 6 of 6" (chosen of available). The game has picked your strongest troops already. You can go with them and press Enter straight away, or change the choice first.

- Right or Space adds one of the focused troop, Left removes one, and every change re-reads the row and the crew total. Hold Shift with them for five at a time, or Ctrl for the whole stack, or as many of it as the crew has room for: the game's own modifiers.
- Wounded troops cannot come, and a stack that cannot be changed (you yourself, for one) reads as locked.
- The first row, "Clear Selection", takes out every troop that can be changed, so you can build the crew from scratch. A locked stack, such as you yourself, stays.
- Ctrl plus Period opens the focused troop's encyclopedia page.
- Enter confirms; the game only accepts it while the crew is within the limits. When it is not, the opening announcement carries the game's reason, and Enter says it again ("You must select at least 5 troops"). If room is left, a yes-or-no dialog asks whether to proceed anyway. Escape cancels.

## Trading: buying and selling

In a trade screen (town marketplace, loot, stash) both sides read as one list: first
the other side's goods under a header with its name, then "Your items". A
merchant row reads "Grain, cost 12, stock 40"; your rows read "Grain, price 12, you
have 3".
Where nothing is bought or sold, as with loot, a stash or the inventory on the map, the
number is what the thing is worth, and both sides say it by the screen's word: "Hog, Value:
50, count 2", and "Hog, Value: 50, you have 3".

Sighted players see some prices in green or red, and the same cue reads here as words
at the end of the row. You have to earn it, since it comes with perks of the Trade skill:
with the Caravan Master or Market Dealer perk, a merchant's row adds "cheap here",
"very cheap here", "expensive here" or "very expensive here" (this market against the
average you have seen); with the Appraiser or Whole Seller perk, your own rows add
"sells at a profit", "sells at a big profit", "sells at a loss" or "sells at a big
loss" (the price here against what you paid). Without those perks the game shows no
colour and nothing extra is spoken.

- Space moves one to the other side, whichever side the row is on. It says what it did:
  "Moved one Grain." Nothing is bought or sold yet. Enter does that, for all you moved.
  In the inventory that you open on the map the words are "Moved one Grain to the discard
  pile.": its other side is a pile, and what lies there when you confirm is destroyed.
- Right always moves one item toward you, from a row of the other side, or from your own
  row when the other side has that item too. It reads the row again, with the new number.
- Left always gives one back, from your own row, or from a row of the other side when you
  have that item too. If the other side is out, Right says "None on the other side." If
  you have none to give, Left says "You have none to give back."
- A row that reads "disabled" is one the game moves neither way, such as anything but
  trade goods in a warehouse: "Hunting Bow, disabled: This item cannot be traded or
  discarded". The screen shows no count and no price on it. Space, Left and Right say the
  row like that, and nothing moves.
- Hold Left or Right, and one item after the other goes, ten a second, until you let go or
  there are no more. Then the row is read again. Where none are left, you hear all that went
  since you pressed the key: "Moved 12 Grain."
- With Shift held, Space, Left and Right move five, or as many as there are. With Ctrl
  held they move the whole stack: "Moved 40 Grain." These are the game's own modifiers.
- A and D are the game's own keys for everything at once. A takes all of the other side's
  goods, until your party can carry no more. D gives all of yours, until the town has no
  gold left. Where there was no room or no gold to begin with, the game moves everything
  all the same. You hear what went: "All items taken.", or "12 items given, 3 left." What
  you wear stays, and so does a weapon that you locked in the smithy. Only what the filter
  shows is moved, and with a filter on you hear its name: "All items taken. Filter:
  Armors." Nothing is final before Enter.
- Careful with D in the inventory that you open on the map: it puts all you own on the
  pile that is destroyed. Enter asks once more: "You are discarding items. Are you sure?"
  It does not ask when a perk of yours turns weapons or armor on that pile into experience.
- When the last one goes, its row leaves the list, as it leaves the screen, and the
  item now stands on the other side. An arrow that took it says what moved, as Space
  does: "Moved one Grain." You stay where the row was: Left and Right do
  nothing there, Space says "Nothing focused", and Up or Down go on from that place.

Important: Enter completes the trade and keeps everything; Escape cancels and reverts
it all. The opening announcement tells you the merchant's name and your gold. Looting
and your town stash use the same screen without money, and Enter simply confirms.
A warehouse of yours has a limit. While more lies in it, Enter does nothing, and says what
the screen shows: "Warehouse Capacity Exceeded".

Three control rows sit at the very top of the list:

- "Filter": Left and Right cycle the game's item categories in the order of its
  buttons, everything, weapons, shields and ranged, armors, mounts, and miscellaneous,
  narrowing both lists. This row is the only keyboard path to the filters; the game
  binds no keys for them.
- "Equipment set": Left and Right switch the selected character between the battle,
  civilian, and stealth outfits. Each set only accepts fitting gear: pressing U on
  a war bow while the civilian set is active says "cannot go in the civilian set"
  instead of pretending to equip it. Switch the set to battle first.
- "Equipping": whose equipment you are managing. Left and Right move through your
  party's heroes, you and your companions, and the switch announces the new name
  ("Inventory. Gudra the Shieldmaiden"). The game's own Q and E keys switch the
  same selector and announce the same way. With no companions it says "No one else
  to equip". Period reads their skills: "Polmarc's Skills. One Handed: 45. Two
  Handed: 20."

After your items, an "Equipped" section reads what the selected character is wearing,
slot by slot: head, cape, body, gloves, boots, four weapon slots, banner, mount, and
mount armor, each naming the item or saying "empty".

Two more keys work on any focused item in this screen:

- Period reads the item's full stats, the same popup sighted players hover for:
  armor values, weapon damage and speed and reach, requirements and weight. It begins
  with the item's name as the row has it, quality word and all: "Legendary Leather
  Scale Armor. Type: Body Armor." The numbers have the quality counted in. The price
  is on the row itself.
  Then come the small pictures on the item's card, in the words that the mouse brings
  up over each. A longbow has "Not Usable With One Hand, Can't be used with Mounts,
  Can't be used with Shields". "Civillian", as the game spells it, is on all that the
  civilian set takes, and on goods and animals too. "Stealth" is on what the stealth
  set takes. What the numbers have said in the same words is not said again. The
  character you are equipping counts: with the right perk, a crossbow is without its
  "Can't Reload on Horseback".
  On trade goods it ends with the popup's trade rumors, when there are any: "Trade
  rumors: Can buy at Poros for: 9. Can sell at Ortysia for: 30." A rumor is a price
  you saw yourself; every market you enter records its prices for ten days (the
  Traveling Rumors perk adds what your caravans see), and a rumor is only read when
  buying there is at least a tenth cheaper, or selling there pays at least a tenth
  more, than here. Rumors are old news by the time you arrive, so treat them as
  leads, not promises.
- U equips the focused item from your items list, and unequips it from an equipped
  slot, always on the character shown in the Equipping row. The game routes it to
  the right slot on its own, exactly like a double click. Space on a slot moves
  nothing, and says so: "U unequips it." On a merchant's item U
  reminds you to buy it first, and if the selected character lacks the skill for an
  item (a horse needing more Riding, a war bow needing more Bow), it says "This
  character cannot use it" instead of failing silently. On goods it says "Grain cannot be
  equipped.", and the same on an animal such as a hog. Where the game does nothing, as
  with a saddle for somebody without a mount, you hear "Saddle was not equipped."
- Slaughtering an animal has no key for now.

To give a companion better gear: open the inventory with I, arrow to the Equipping
row and press Right until their name announces, then browse to any item you own and
press U. Party inventory is shared, so there is no separate "give" step; equipping
it on them is the whole action. Check the result under "Equipped" below your items.

You can also trade by talking: merchants meeting you in town scenes (the weaponsmith,
a caravan leader) offer "Let me see what you have for sale", which opens the same
trading screen, read the same way.

## Meeting a party, and the panel of a settlement

When you meet a party on the map, you talk first: browse the answers with the arrows and
choose with the number keys, as in any other conversation. The encounter's side panel, who is attacking and who is defending, is
one press of Slash away. After sending your troops to fight without you, the battle
results read out, with what you earned, and end with "Press Enter to continue"; Enter
dismisses them.

The encounter's panel reads the attackers and then the defenders. A side begins with its
men who can fight, "Attackers: 40, heading", so H goes from one side to the other. Then
comes its power, "Power 67%": its part of both sides' strength, which the screen draws as
a bar. Its parties follow, each with its men, for example "Looters, 30". At sea you hear
the ships as well. In a siege each side also has its morale and its days of food, and the
defenders have what is left of their walls. Where a party hides its numbers, the screen
shows a question mark for them, and you hear no power. Press Right or Period on a number
for what the mouse shows over it, such as the men by their kinds.

Period on a party reads what the mouse shows over its portrait: its clan and its kingdom,
its speed, and its troops with their kinds. Ctrl plus Period opens the page of its leader,
as a click on the portrait does. "Has Blood Feud" behind a party's name stands for the
picture of a blood feud between its clan and yours.

In settlement menus, a side panel holds the settlement's name, its numbers, its people
and the parties there: press Slash to move between the menu and the settlement panel,
then browse with the arrows. Space or Enter does what a row is there for. While this
panel or the encounter's has the keys, Enter is the mod's alone: the game does not see
it, so its event log does not open. T and Y still open the log, and so does Enter on the
menu itself. Where the mod cannot keep a key from the game, or the combat mode is switched
off in settings.txt, Enter acts for both.
A note on Tab there: Tab is the game's own shortcut for the option it marks as the way
out, and the game shows the key beside that option. In a town it is Leave; in its keep,
its backstreet and its arena it is Back to town center. The menu's hint names it, for
example "Tab chooses Leave." If you gave the game's Leave another key, it names that one.
Where a menu has no such option, as when bandits block your way, Tab does nothing, and
the hint leaves it out. Shift plus Tab is the same key to the game. Ctrl plus M turns to
the map: "From a menu to the map, and back" says more. While the panel has the keys, Tab
chooses the menu's way out just the same; Slash is the key back to the menu. The hint names
Slash only where a panel stands beside the menu, the settlement panel or in an encounter
the encounter panel, and where the map has notices or you are in an army (see "Notices on
the map").
When one menu turns into another, as when you go from the town into its keep, you
hear the new text and then only the keys that changed: "Tab chooses Back to town center."
You stand on that text, wherever you were in the menu before: the arrows begin at the first
option, and until one of them has named an option Space chooses none. So a Space that comes a
moment too late, as when a garrison attacks your siege camp, does nothing in the new menu.
The panel starts with the settlement's name, as the top of the screen shows it. A
village that is being raided or has been looted says so beside its name: "Ulbas
(Being Raided)". The numbers sighted players see as icons follow, left to right as
on the screen: walls level, shipyard, garrison, militia, food, prosperity (Hearth for
a village), loyalty, security, and your Criminal Rating when you have one. Each is
read with its live value and its change as the screen writes it beside the number,
for example "Loyalty 54 (-1)". Press Right or Period on a number to hear its full
breakdown, the same explanation sighted players get by hovering the icon: what is
raising it, what is lowering it, and by how much. Space on the name or a number says
"No action here."

The people at the location come next (the headman, merchants, notables). The parties at
the place come last, under the heading "Parties". Each reads as its portrait shows it: its
name, the number of its healthy members, or a question mark where it hides them, its
ships where it has any, and its quests.

Press Space on a person or a party to open its popup, as a click on the portrait does. The
popup takes the panel's place: the name, a few lines, the buttons in the game's order, and
Close for the popup's X button. Space reads the name and the lines, then stands on the first
button. Where there is no button, it stops on the last line. Up reads the name and the lines
again; Space on them says "No action here." A greyed-out button says the game's reason. Left
on any row of the popup, or Space on Close, closes it and brings you back to the portrait.

A person's popup says who they are, the power of a notable, where in the settlement they
are, and their quests: "Ector. Merchant in Pravend. Power: Influential. Location: Town
Center. quest available: Army of Poachers. Visit, 6 of 8". Period on a quest reads what it
is about. Their buttons:

- Visit: the scene of that place loads, you stand there, and the talk begins. So Space
  twice on a person is the whole way to them.
- Talk: the talk alone, over the menu. No scene loads, and there is none to leave.
- Join Army: on the leader of an army of your kingdom, while you are in no army.
- Take Hero To Party: on a grown member of your clan who has no party of their own.

This is how you reach the headman during the tutorial, since entering the village on foot
is locked at that point. At the very start of the story the game greys these buttons out:
"Visit, disabled: This feature is disabled". Somebody held prisoner has no button at all.

A party's popup says what it is doing, its food, its speed and how far it sees: "Derthert's
Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7". Its buttons are
Manage Garrison, Manage Troops, Donate Troops and Talk to Party Leader, each where the game
offers it. The last one is greyed out while the leader is not in the same place as you.
The game holds its time still while the popup is open. So the popup also closes when
you press Slash, open the pause menu, or anything else takes you away from the panel.

A person with something for you says so, with the title of each quest, as their popup
lists them: "quest available" marks a notable with work to offer (the colored marker
sighted players see on their portrait), "your quest giver" someone whose quest you
are already on, and "part of your quest" someone one of your quests points at. For
example: "Ector, Merchant in Pravend, quest available: Army of Poachers".

Three more things that a portrait shows without a word are said right behind the name.
"Hostile" is the red of a name: the person or the party is at war with you, as in "Caladog's
Party, hostile, 120". Beside a menu you hear it in a settlement and as parties meet. "Prisoner"
is on somebody who is held prisoner there. "Has Blood Feud" is on a person or a party whose
clan has a blood feud with yours.

Period on a portrait reads what the mouse shows over it. Of a person that is their clan,
what they own, how they stand to you, their home, where they are, and their quests with
you. Of a party it is its clan and its kingdom, its speed, and its troops with their
kinds, for example "Troops: 97. Infantry: 86. Ranged: 8. Cavalry: 3."

The game's own panel keys on the campaign map: I inventory, C character, P party,
L clan, K kingdom, J quests, N encyclopedia, B banner. Escape closes any panel.

## Recruiting volunteers

"Recruit troops" in the menu of a village or a town opens the volunteers that its notables
have for you. One list holds everything, and H jumps from part to part:

- The volunteers, notable by notable, each by the name under their portrait: "From Bryn the
  Smith: Imperial Recruit, Level: 6, cost 20". One who "needs more relation" does not come
  with you before their notable likes you better. Space there says how much it takes, in the
  game's words: "Imperial Archer. You don't have a high enough relation to acquire this
  troop. You have 5. You need 20."
- Those you chose, under the heading "Chosen". It is there once you have chosen somebody.
  The screen shows them in a column of their own that has no title, so the word is the
  mod's.
- The numbers: "Total Cost: 40", "Your gold: 1000", "Party size: 49 of 60", "Wages: 120
  (+4)" and "Speed: 4.9". A number in brackets is the change that the chosen ones bring.
  The wages are what your party costs in a day.
- The button for everybody: "Recruit All (5)".

Space chooses the volunteer you are on: "Chose one Imperial Recruit." On one you chose it
gives them back: "Gave back one Imperial Recruit." Either way the row leaves its list, and
you stay where it stood.

Period on a volunteer, chosen or not, reads what the screen shows of them: the kind of
troop, and then the popup of the mouse with the tier, what the next rank takes, the wage and
the skills. For example: "Infantry. Tier 1. Required XP to Upgrade: 300. Daily Wage: 2
Denars. Skills. Athletics: 20." On one who needs more relation it says how much, as Space
does. Period on the speed reads what it is made of. Ctrl plus Period opens the troop's page
in the encyclopedia.

A is the game's own key for everybody who would come, and the button does the same: "5
volunteers chosen. Total Cost: 140."

Enter recruits those you chose. When they cost more than you have, it does nothing and says
so. When your party would get too big, the game asks first. Escape leaves without them, and
the game asks first when you have chosen somebody.

## Managing a town or a castle

"Manage town" in the menu of a town of yours opens its management screen, and "Manage castle"
in a castle's menu. It opens with the game's title, "Manage". One list holds everything, top
to bottom as the screen shows it, and H jumps from part to part:

- A town's shops, under "Shops in Settlement", each by its name. Period reads whose it is and
  what it makes of what. A place where no shop stands is the game's "Empty". Then the town's
  consumption, where Period reads what the town uses up. A castle has neither.
- The villages, under "Bound village(s)", each by its name. Period reads what the mouse shows
  over it, as on the map: its owner, its hearths, the town it belongs to.
- The governor: "Governor: Aldric", or "Governor: None". Period reads what the governor does
  for the town. Space opens the game's list of governors. While a new governor is on the way,
  the row is greyed out and says so.
- The town's eight numbers, the same way as a fief's in the clan screen: "Loyalty: 22 (-1),
  warning". Period reads a number's breakdown.
- The reserve, with the game's line under it on what a boost does: "Reserve: 0. Boosting a
  project adds +50 construction and costs 500 denars / day." Then the gold to add: "Add gold
  to the reserve: 0 of 10000". Left and Right change the amount by a hundred, Shift by a
  thousand, and Ctrl goes to all or nothing. Space adds it to the reserve and says the
  reserve and the town's construction now: "Reserve: 10000. Construction: 82." The game
  shows a slider for this in a popup; here the row does the same.
- The projects, under "Projects", each with what it is for last, in the game's words:
  "Siege Workshop, level 1, Builds and maintains siege engines for defense of the
  settlement." A project in the queue says its place before that, or its days at the head:
  "Granary, level 1, Completion: 3 Days (45%)". The level is a picture on the card, and how
  far the work has come is a bar; where the game's words do not say it, the percentage
  follows. Space puts a project into the queue or takes it out, and says its row without
  what it is for. Ctrl plus Space, or U, makes it the active one, at the head of the queue.
  At level 3 both say the game's "Already at Max". Period reads the details panel: what the
  project does now and at its next level, and what the next level costs.
- The daily defaults, under "Daily Defaults", each with what it does last, the chosen one
  "selected", and the line that explains them. Space chooses one.
- The queue, under "Queue", in its order: "Walls, In Queue: 1". Left and Right move a
  project one place, and you go with it. Space takes it out of the queue: "Walls removed
  from queue." At level 3 Space says the game's "Already at Max" here too. U makes it the
  active one. Under the queue stands the daily default, which works while the queue is
  empty: "Daily Defaults: Training".
- Done.

Enter does the same as Space on a row. Every change holds at once, as in the game. Done and
Escape close the screen. Where the mod cannot keep a key from the game, or the combat mode
is switched off in settings.txt, Enter closes it too.

The list of governors holds "None" first, then the heroes of your clan who may govern.
Period reads what a hero would do for the town. Space chooses: the list closes, and when
the choice changes the governor, the game asks you to confirm. Escape closes the list and
says "Canceled."

## Bartering: proposals and deals

The conversation option "I have a proposal that will benefit us both" opens the
barter table: a deal built from what each side can offer, gold, items, prisoners,
and sometimes fiefs or promises. The screen announces itself as "Barter" with the
other person's name.

The list starts with the offer appeal: how favorably the other side values what
they would get against what they would give, recalculated on every change. The row also
says whether they would accept: "Offer appeal: 94 percent, they would not accept". They do
from about 100 percent on; the number is rounded, so go by the words. The game's button
"Auto Offer" comes next, and then both sides' offerable things, grouped by owner and
category, and finally what each side has already put on the table ("Offered by...").

Space on "Auto Offer" lets the game look for an offer that they would accept. You first put
on the table what you want from them. The game then adds of yours what it takes: gold alone
where you have enough, or else your items, your prisoners and even your fiefs too. What is
too much it takes back. You hear all that it changed, by name, and how it stands: "Offered
5001 Denars. They would accept." It can fall short: "They would not accept." Nothing is
agreed before Enter, so listen to what it offers first.

Press Space on anything to move it in or out of the offer. It says what it did: "Offered
Sumpter Horse.", "Took back 500 Denars."
As soon as they would accept, you hear it behind that: "Offered Sumpter Horse. They would
accept." When a press spoils a good offer, you hear "They would not accept."
Ctrl plus Space offers a whole group at once: all the items of one side, their prisoners,
their fiefs or their other things, with the whole of each stack. Press it on the group's
heading or on anything in it: "Offered 3 Sumpter Horse, 12 Grain. They would accept." It
never takes anything back. Gold and the promises between realms have no such button in the
game, and you hear "No second action here."
An item goes by its name with its quality, as in a trade: "Masterwork Spatha". Period
reads its stats. Ctrl plus Period on a prisoner, a fief or a kingdom opens its page in
the encyclopedia.
For gold and stacks, press Left and Right first to choose how much or how many:
bare arrows step by one, Shift steps by hundreds, and Ctrl by thousands. Then press
Space to offer that amount. An amount that is already offered is changed the same
way, with Left and Right where the thing stands, and the appeal follows at once: "5000 of
9000 to offer, they would accept". So you can turn the number up or down until they do,
and need not go to the first row for it. Some things become unavailable while an
incompatible thing is offered; those read as disabled.

For gold, yours or theirs, you can type the amount too. Enter on the gold opens a text
dialog named after the row: "Denars, 1 of 43125 to offer". Its box is empty. Type the
number, and Enter sets it: you hear the row with the amount that was set. More than there
is sets all there is. Escape leaves the amount as it was, and so does Enter on an empty
box. Space then offers the amount. Where the gold is on the table already, the offer
changes at once.

On every other row Enter proposes the deal. The game lets you do that only once the other
side would accept. Until then its button is grey, and Enter says that and does nothing:
"Confirm, disabled". Escape calls the whole thing off, on the map and in a scene. The
game's own reset of the table has no key on the keyboard: Space takes each thing back off
the table.

## The smithy

Every town has one: choose "Enter smithy" on the town menu. Where a blacksmith stands in
the town center by day, you can also tell them "I want to use your forge." Going in is
free, and time stands still inside. You can forge weapons of your own design, forge what
people have ordered, smelt weapons down for their metal, and refine materials.

It opens on the Forge tab: "Smithy. Forge tab, 2 of 3. One Handed Sword", then the keys.

- Tab and Shift plus Tab switch between the three tabs, Smelt, Forge and Refine. Left
  and Right on the top row do the same, and so do the game's own Q and E. Those two also
  turn the tab under an open window; you hear the new tab once the window is closed.
- Up and Down browse, and H jumps from one part of the tab to the next.
- Space or Enter acts on the row you are on, and on nothing else.
- Shift plus Enter presses the tab's big button from any row: it forges, smelts or
  refines at once.
- The big button is also the last row of each tab, so End goes to it.
- F1 on the Forge tab reads all the weapon's numbers in one line, and what it takes of
  your materials: "Crude Iron 12 (-2)". Your place in the list stays where it was.
- Period reads what the mouse would show over a row: a piece's own numbers, the weapon
  you would smelt under the name its row has, the smith's stamina in figures.
- Escape closes a window, and after that it leaves the smithy.

**Forging, smelting and refining cannot be taken back, and the game does not ask first.**
Only the big button does them. Everything else on these tabs only chooses, and costs
nothing. For a sighted player plain Enter is that button; in the smithy the mod keeps it
from the game, so that Enter on a row cannot forge by accident.

### The smith, stamina and materials

On every tab, after the tab's own rows, come the smith and the nine materials.

- "Smith: Ira, stamina 100%, skill 120". Space opens the list of the heroes in your
  party, you among them, each with their stamina, skill and smithing perks. Space on
  one puts them to work.
- "Crude Iron: 12 (-2)" is what you have, and in brackets what the big button would do
  to it.

Each smith has stamina of their own. Forging, smelting and refining each cost some, and
none of them works with 10 points or less; Period on the Smith row reads the points.
Stamina comes back hour by hour, and only while the smith is in a settlement: wait
there, or choose another smith.

To begin with, buy hardwood and refine it into charcoal, which smelting needs. Then
smelt the weapons you looted: that gives you metal, and now and then it unlocks a new
piece: "New Smithing Part Unlocked: Sickle Blade for One Handed Axe." Forging does too.

### Forging a weapon of your own

The rows of the Forge tab, from top to bottom:

- "Orders (6)" and "Free Build, selected": whose weapon you make. See "Orders" below.
- "One Handed Sword, Choose What to Craft": the weapon type. Space opens the list of
  types, each with the number of parts you have unlocked for it.
- "Show only unlocked pieces: off" and "Tier: All": two filters for the pieces. Space
  switches the first, Left and Right the second.
- The pieces, such as "Blade: Simple Warsword Blade, tier 1". Left and Right put the next
  piece on at once, and you hear what that did to the weapon: "Tournament Flat Blade,
  tier 1. Weight 1.15, minus 0.10. Weapon Reach 91, minus 10. Swing Speed 100, plus 6."
- Under each piece its size, as in "Blade size: 100 percent". Left and Right change it by
  one percent, between 90 and 110. With Shift they go straight to the end.
- What the pieces make together: its marks, such as "One Handed"; the ways it can be
  used, where Space on one reads the numbers of that use; then each number on a row.
- "Difficulty: 50" and "Smithing: 35", your smith's skill. A weapon that is harder than
  the skill may come out worse. Period reads the game's own words on it.
- Randomize, Crafting History, Undo and Redo. The history lists what you forged before,
  the newest first; Space on a design puts its pieces back on.

"locked" after a piece means you have not unlocked it. You can still try it on and hear
its numbers, but the weapon cannot be forged with it. "new" marks a piece that was just
unlocked, and "new pieces" a row or a weapon type that has some. Two pieces of the same
name and tier are told apart by their length.

Then go to the last row and press Space, or press Shift plus Enter anywhere. While the
button is off, its row says why: "Forge, disabled: You don't have all required
materials!" You hear the same when the tab comes up, when you take another weapon type or
an order, and right behind a piece that switches the button off or on.

### The finished weapon

A window shows what came out: "Weapon Crafted! Balanced Crafted One Handed Sword. Thrust
Speed 94, plus 1. Swing Cut Damage 53, plus 3." The numbers you hear are the ones that
the weapon's quality changed, up or down. All of them are rows there, and F1 reads them
in one go. H jumps over them to the name, or with an order to the client's verdict.

Space on the "Name:" row lets you type another name, in the game's usual text dialog,
which begins empty. Enter or Escape finishes, from any row. The weapon is in your
inventory by then. Back on the tab you hear what is on the anvil now, and how much stamina
is left: "Now: One Handed Sword, stamina 78%". If you forged from the last row, you now
stand on that weapon type's row, so that one Enter too many does not forge again.

### Orders

Space on "Orders (6)" takes the first order that your smith can do, as the button does on
the screen, and reads its whole weapon. The row below "Free Build" is then the order:
"Dagger, for Ector, price 310". Space on it opens the list of all orders.

In that list an order reads what the client wants of the weapon, its difficulty and its
price: "Dagger, for Ector, Weapon Reach: 42, Swing Speed: 121, Difficulty: 50, price 310".
"hard for this smith" means that the difficulty is above the smith's skill. "part of your
quest" marks an order that a quest of yours is about.

While you work on an order, each number that the client cares about says what is wanted:
"Swing Speed: 94 of 100, not met". Space on "Free Build" leaves the order, which stays in
the town, and goes back to a weapon of your own. That one always begins as a dagger.

When it is forged, the window opens with the client's verdict and the price they pay.
Enter or Escape then hands the weapon over; it is not yours to keep. A client who is
displeased pays half at the most, and the order is gone either way. The game then puts the
next order on the anvil by itself, and you hear which: "Now: Javelin, for Ector, price
890, stamina 78%".

### Smelting

Each row is a weapon from your inventory with what you get for it: "Rusty Falchion, you
have 2, Yield: 1 Crude Iron, 5 Wrought Iron".

- Space only chooses a weapon: "Rusty Falchion, selected". The last row then reads
  "Smelt: Rusty Falchion, you have 2", and smelts one of them: "Rusty Falchion smelted, 1
  left. Charcoal 8, stamina 60%".
- The choice stays on that weapon until the last one is gone. After that nothing is
  chosen, so another press cannot destroy a weapon you did not pick. Nor is anything
  chosen when you come back to the tab and it has that weapon in two qualities.
- Ctrl plus Space, or U, locks a weapon or unlocks it, the same lock as in your
  inventory. The game asks before it smelts a locked one.
- "Sort" at the top: Left and Right sort by type, name or yield, and Space turns the
  order round.

### Refining

Each row is a recipe, what it makes before what it takes: "1 Charcoal from 2 Hardwood".
Space chooses it, and the last row refines: "Refined. Charcoal 1, Hardwood 3, stamina
94%". A recipe you cannot pay for says what is missing: "disabled: not enough Wrought
Iron, you have 1". A smith with the right perks has more recipes.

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
  empty." Home reads the screen's name and whose turn it is ("Board game. Your
  Turn."), with the dice once they are rolled.
- Slash switches to the controls list: the screen's column, top to bottom, in the
  game's words. First whose turn it is ("Your Turn"), once the first turn has begun.
  In a game with dice, the roll comes next ("Dice 4", or "Dice, not rolled" before
  the dice land), then "Roll Dice", which reads "disabled" while no roll is allowed;
  Space on it rolls. Then "How to Play", with each page of the rules below it as a
  row of its own, read with Up and Down: the page's title and its number, then its
  text, for example "Movement, 1 of 2" and how the pawns move. Space on How to Play
  reads the game's name, and Space on a page reads it again.
  Last, "Forfeit": Space, with the game's confirmation; Escape does the same from
  anywhere.
  Slash again returns to the board, where your square is remembered.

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

## Practice fights at an arena

An arena is a good place to learn to fight by ear. A town's arena menu has "Practice fight", and a round starts at once. The game sends 30 opponents in all, up to 6 at a time, and they fight each other too.

While a round runs, the game keeps a panel of three lines on the screen. The mod says a count whenever it changes, in the game's words, without cutting off other speech:

- When you beat an opponent: "Beaten opponent: 3. Remaining opponent: 24"
- When another fighter beats one: "Remaining opponent: 23"

Nothing is said when a round starts: the counts stand at 0 and 30 then. After you go down, the panel stays for five seconds and the others fight on, so the remaining count can still fall.

During a round, Ctrl plus O reads the whole panel, with its third line: "Beaten opponent: 3. Remaining opponent: 23. Earned: 5". What you have earned is not said when it changes. When the round is over, the arena master tells you how it went and any prize, and asks whether you want another go.

Tab reads no scoreboard here: an arena has none. During a round, Tab is the game's own key to give up the fight. The game asks at once, and pauses: "Practice Fight. Give up the fight?" Escape answers Cancel and goes back to the fight. Enter answers Ok: you leave the arena, and the round earns nothing, as the prize comes only from the arena master after a round that ran to its end.

## Tournaments

In a town with a tournament running, the arena menu's "Join the tournament" opens
the tournament lobby. It announces the tournament and reads as a list: the prize,
the current round, the fighters of each team ("Team 1: Polmarc, you"), the bet row,
and the action buttons (join, watch, skip, leave).

A fighter's score follows the name, as the screen shows it. Before a match the screen
shows a dash there, so the row ends in ", score -" until the match starts.

On the bet row, Left and Right set your wager in steps of ten, and Space places it;
the row reads the odds and your possible winnings. Betting on yourself pays out if
you win the whole tournament.

Space on "Join" starts your match: the lobby goes quiet and you are in a normal
arena fight with the usual combat keys, brackets to find opponents, and the blunt
weapons the game hands you. When the round ends the lobby returns and announces the
new round. Skip watches rounds you are not in resolve instantly; Leave exits the
tournament (with a warning dialog if you still have matches to fight). Win it all,
and you hear who won and what the prize is.

## Battle deployment

Once you lead twenty or more healthy troops, a battle opens with a deployment
screen: the order of battle. It announces itself as the game shows it and reads as
one list, and every row ends with a short hint that says what its keys do at that
moment. With fewer troops the game skips it and the
battle begins at once; you hear nothing of it. The same holds when you help in the
battle of a lord whose army you are not in, and when you sally out of a besieged
place. In an army that someone else leads, the screen comes.

- A status line first: whether you command this battle. When you are not the
  general (fighting in someone else's army), you can only place yourself.
- "Selected heroes" shows how many heroes you have picked and the last one;
  Space on it clears the selection.
- Each formation reads its number, troop type, size, and captain: "Formation 1:
  Infantry, 24 troops, captain none", plus its hero troops when it has any.
  Under a formation, one row per troop type it is set to gives that type's
  share, "Infantry: 60 percent, 12 of 30 troops". The game may put troops of
  another type into it: the row then counts only those of its own. Formations
  the battle does not use read "not in use".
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
  While a single formation is set to infantry, its share cannot move; the row
  says so, and Left and Right explain the way out: give another
  formation infantry too, with Left and Right on that formation's row. Once two
  formations hold the same type, Left and Right move a share in steps of five
  percent and the other formations of that type rebalance automatically. Where
  you have no troops of that type at all, the row says that instead.
- Space on a share row locks or unlocks it, and says so. A locked share keeps
  its value while the others rebalance. Locking never makes a share adjustable;
  it only protects one. Period on a share row reads the game's own hint for the
  lock.
- Period elsewhere reads the hover details: a hero's skills that matter for
  captaincy (Leadership, Tactics, and the weapon skills), or a formation's
  composition. Ctrl plus Period opens a hero's encyclopedia page.
- The auto-deploy button lets the game arrange everything again, and the cursor
  stays on it while rows come and go above. The Ready row
  begins the battle and refuses with the game's reason while a formation still
  lacks a troop type; End then Enter is the quick way to it. Escape clears your
  hero selection.
- While this screen is shown, Enter is the mod's alone: the game does not see it. So
  the Enter that begins the battle does not open the game's event log as well. T and
  Y still open it. Where the mod cannot keep a key from the game, or the combat mode is
  switched off in settings.txt, Enter acts for both.
- While this screen is open, you do not hear which formations you command
  ("Commanding..." and "No formation selected"), because that changes every time you pick a
  hero. You hear it again as soon as the battle begins.

Where the troops stand is not read yet, and the mod cannot move them. The game places
them itself, for example the infantry in front, the archers behind it and the riders at
the sides. In an assault it also puts your siege engines on their places. The game's order
keys work on this screen too, as long as no hero is selected. Take care with "Move to
Position": before a battle it sends the troops to where the mouse points, and nothing tells
you where that is. "Reset Deployment" puts them back.

## Battles: commanding your troops

Your soldiers wait for your word, and you give it with a few keys. When a battle starts with
troops under your command, you hear "Battle orders", a line for each of your formations,
then each order group with its key.
Everything runs on the game's own keys; the mod says what a sighted player sees on the
order panel. The keys below are the game's defaults: a key you moved, in the game's own
options or on the mod's Controls tab, is named as you set it.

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
  Infantry 24, Ranged 12." The numbers are the cards' own: you are counted where you stand
  in a formation yourself, and a formation that holds only you is not named.
- **F1 to F8 open an order group** or give a single order. An opened group reads its
  orders with their keys, and marks what the selected formations are doing: "Charge.
  F1 Move to Position, F2 Follow Me, F3 Charge, active, F4 Engage, F5 Fallback, F6 Stop,
  F7 Retreat, F9 Return." When no formation was selected, the game selects them all as the group
  opens, and "Commanding" follows the group's orders without cutting them off.
- **Pressing an order's key gives the order**, and the mod says the game's own line
  for it, which names the formations: "Infantry, Archers: Charge". "Move to Position"
  sends them to the ground that you look at.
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
  Where no formation is chosen, Enter says so: "Accept, disabled: Choose a formation to
  send them to first".

In missions without an order interface (the training field, town visits), the function
keys announce "No battle orders here."

Holding Tab reads the scoreboard: your side and the enemy side with remaining, dead,
and wounded counts. When the battle ends, the result announces itself the same way, and
the line ends with the two keys that take you on: Tab opens the board and reads it again,
with what the battle earned you, such as "You gained 2 renown." Then Enter leaves. Enter
without the board opens the game's event log instead.

If you fall in battle, the mod announces it, including who struck you down. Your
formation orders keep working while your troops fight on; personal action keys answer
"You are down. The battle continues.", and "You are down. The battle is over." after its
end.

## The party screen

The party screen (P on the map, and automatically after battles for prisoners and
rescued troops) reads all four rosters as one list: the other side's troops and
prisoners, then your troops and your prisoners, each section announced as you reach it.
In front of yours stand two buttons, which "Everybody who is ready" below tells of.
A section's first row says how many are in it, of how many it has room for, and how many
of them are wounded: "Your troops, 47 of 60, 2 wounded: Polmarc, 1". Where the game sets
no limit, you hear the number alone. An empty roster that has room in it is a heading:
"Your prisoners, 0 of 10". Period on that heading, or on a roster's first row, also says
what the limit is made of, after what the row's own troop has to tell: "Party Troop Size
Limit. Base size: +20. Clan Tier Bonus: +30. Total: +50." A roster that the screen does
not show is not read either: there are no prisoners where you give troops to a garrison,
and no troops where you only sell prisoners.

The other side has the name that the screen writes over it, and the opening says it:
"Party. Garrison of Poros." Its list begins with that name: "Garrison of Poros, 511 of
695, 34 wounded: Imperial Archer, 40". Where the screen shows troops and prisoners, you
hear which: "Phasos, prisoners, 12". After a battle, and on the screen that you open with
P, the other side is nobody's. The screen calls it "Dismiss", because you let go whoever
stays there: "Dismiss, prisoners, 694, 694 wounded". The people you leave in an alley of
yours are just "Troops, 5 of 11".

Space moves one member of the focused stack to the other side and says who went: "Moved
one Imperial Archer." A hero goes by name: "Moved Gudra." With Shift held it moves five,
or as many as there are: "Moved 5 Imperial Archer." With Ctrl held it moves the whole
stack. These are the game's own modifiers. How many are
left you hear with the arrow keys. A row the game will not move, such as your own hero,
shows no transfer arrow, and Space there says "No action here." Enter confirms and closes,
Escape cancels. When the game will not let you finish, as when your upgrades cost more
gold than you have, Enter says its reason. The "leave them behind?" confirmation reads
itself.

Four keys of the game's move everybody at once, and the mod says who went. Q takes all
troops from the other side, and E gives all of yours. A and D do the same with the
prisoners. They move as many as there is room for: "All troops taken. Yours: 47.", or
"15 troops taken, 3 left. Yours: 60." You yourself always stay.

Careful with E on the screen that you open with P. The other side there, "Dismiss", is the
troops you let go. E sends your whole party away: "All troops given. Yours: 1." Enter then
lets them go for good, without asking. Q takes them back, and Escape cancels everything.

F1 says what the screen shows beside the lists. First what your changes will do, as soon as
they do something: "You will pay 120 Denars. You will use 2 horses for upgrades. Sumpter
Horse: 1. Steppe Horse: 1. Total: 2." Morale and influence are told the same way. Then how
many of each kind of troop both sides have: "Your troops: Infantry 20, Archers 12, Cavalry
5." When you choose troops for a mission, or for an alley of yours, a bar counts the healthy
ones: "Progress bar: 3 of 11."

U upgrades or recruits, as described below. The game's modifiers count for it too: U
takes one, Shift plus U up to five, and Ctrl plus U all that are ready.

Troop rows tell you everything without extra key presses. Wounded troops are counted
after the number, as in "Imperial Archer, 5, 2 wounded", and a wounded hero's row says
"wounded". On a prisoners' row the game does not show it. Troops ready to advance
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
  directly, no preview needed: "Upgraded one." With Shift or Ctrl it says how many
  went: "Upgraded 5 to Imperial Archer." Where the experience, the gold or the horse is
  missing, nobody is upgraded, and you hear what the path costs, as with Period.
- The path you previewed counts while you stay on the troop's row, for as many presses of
  U as you like. When you come back to the troop later, preview again: U asks you to.

Prisoners are different by game rule: they can never be upgraded while captive,
which is why their paths always read unavailable. Recruit them into your party
first (U when the row says "recruitable now"), let them earn experience, and
upgrade them then.

Prisoner stacks read their real readiness: "3 recruitable now" means U will recruit
one into your party right away, while "none recruitable yet" means they need more
time in your keeping first. Prisoners become recruitable gradually as days pass and
battles are won, a game rule called conformity; check back after traveling. On the other
side's prisoners nothing is said of it: U there says "Move them to your side first." Note:
the loot screen after battles is the same screen as trading and reads the same way.

Heroes have no upgrade paths. On the row of a companion of yours, or of a lord you hold
captive, Left, Right and U are the buttons of their card instead:

- Left and Right go through the buttons and press nothing: "Talk, 1 of 2", "Execute
  Prisoner, 2 of 2". A companion has only Talk. A button that is greyed out says the
  game's reason: "Talk, disabled: You can't talk to your companions while managing the
  garrison, 1 of 1".
- U does the one you heard last. On a companion it talks at once. On a captured lord you
  choose first, and the choice holds while you stay on the row. When you come back to it
  later, choose again.
- Talk begins the talk. If you have changed something on the screen, the game first asks
  whether to apply your changes. When it cannot apply them, as when your upgrades cost
  more gold than you have, it asks whether to reset them. Yes does only that, so go to
  Talk once more. After the talk the party screen opens anew, and the cursor is on the
  hero's row again. Where the talk took them out of your party, you start at its top.
- Execute Prisoner executes nobody yet. The game asks once more, in a story notice, and
  Escape there is its "Forget It". The button works on the screen that you open with P
  while you travel. In a town, a castle or a village, and right after a battle, it is
  greyed out.
- Period reads the hero's hit points and what their most is made of, then what the mouse
  shows over each button of the card: "Hit Points: 85/105. Max. Hit Points: 105. Base: +100.
  Well Built: +5. Talk". On a captured lord there is one more button: "Cannot recruit
  prisoner heroes". On your own row it reads your hit points, and then what the size of
  your party is made of, since that row is the first. Ctrl plus Period opens the hero's
  page.

### Everybody who is ready

The screen has two buttons over your side, and the game has no key for them. They are two
rows in front of your troops: "Upgrade Troops, 5" and "Recruit Prisoners, 3". The number is
how many could go now, and H stops at the first one. When nobody is ready the button is grey,
and its row says why: "Upgrade Troops, 0, disabled: You don't have any upgradable troops."

Space opens the button's list. It holds everybody of yours who is ready, so that you need not
look for them among all your troops:

- Upgrade Troops: "Imperial Recruit, 3 of 14 ready, 25 Denars, to Imperial Infantryman or
  Imperial Archer". The price is what one of them costs along the first path. If you cannot
  pay it, you hear "25 Denars, not enough". A path that uses up a horse, or needs a perk, says
  so after its name: "to Imperial Cataphract, needs War Horse", or "War Horse missing". Left
  and Right go through the paths, and Period reads what each one costs, as on your troops' own
  rows. Those who can go now come first.
- Recruit Prisoners: "Looter, 3 of 8 ready, -1 Morale". That is what one of them costs your
  party's morale. The last row takes everybody: "Recruit All", then "Recruited 3 Looter, 2 Sea
  Raider."

Space and U do the same in these lists. They upgrade or recruit one, with Shift up to five,
and with Ctrl all of that troop who are ready. When nobody of a troop is ready any more, its
row leaves the list. You stay where it stood: the next Space says "Nothing focused", and Up or
Down go on.

F1 says what you have changed since the list opened: "-150 Denars. -2 Mount. War Horse: 2.
Total: 2." Enter keeps the changes and closes the list. Escape takes them back and closes it.
If there is something to take back, the game first asks whether you are sure. Then you hear the
button's row as it is now: "Upgrade Troops, 2".

## The character sheet

Press C on the campaign map to hear what you and your companions can do, and to spend the
points you have earned. The screen announces the hero it is showing, then browses as one
list:

- The hero row first: "Hero: your name, 1 of N". Left and Right on it switch between
  your heroes (you, your companions, your family); the game's own Q and E keys switch
  too, and the screen re-announces either way.
- Your level, the one the screen shows beside your name, with the experience its
  level bar shows, as in "Level: 5, XP 18592/19650". Then your unspent focus points
  and attribute points.
- The Attributes section: each attribute with its value, "can increase" when a point
  can go into it, the skills it governs, and its description. Attributes are spoken
  by their full names ("Vigor"), while the screen itself shows abbreviations like
  "VIG". Space spends an attribute point on the focused attribute. With no point to
  give, Space says its name and value alone, "Vigor: 4."
- The Skills section: all skills as "name, level, focus, perks to choose, can add
  focus". Space spends a focus point on the focused skill. Where none can go, Space
  says the skill and the game's reason, as the hint of its grey button has it: "Riding. You
  don't have enough points.", or "Riding. You cannot give anymore focus points to this
  skill." Right opens the skill's details: its description, governing attribute, learning
  rate, how the skill is actually learned (the same hover text sighted players get), its
  effect lines, and every perk with its unlock level, state (locked, ready to choose,
  active, not chosen, or choose the earlier perk first), and description. Left goes back
  to the main list.
- The Party Role section: the settlement that the hero governs and their role in your
  party, such as "Surgeon", if they have one.
- Your Traits, each trait read with the hover text sighted players get: its level name,
  its explanation, and its effects.

When a perk reads "ready to choose", press Space on it. The game takes it at once, and
you hear the perk again with its new state: "Arrow Catcher, at 125, active." The other
perk of its pair reads "not chosen" from then on. On any other perk Space says its name
and state alone: "Warrior's Diet, not chosen."

Spent points stay pending until you leave: Enter saves and closes the screen,
Escape cancels. The game's own reset of pending points has no key on the keyboard.

## The clan screen

Press L on the campaign map for your own people and what is yours: family, companions,
parties, fiefs and workshops. The screen announces your clan's name, and then everything is
one list, in the groups that the screen shows, so you always know which part of it you are
in:

- First the identity rows: your leader, the clan tier, and your renown progress
  toward the next tier ("Renown: 85 of 150 for the next tier"), the same progress
  sighted players see as a bar under the clan banner.
- The screen shows no money, so you hear none here. F2 on the map reads your gold.
- Then the four main headers, using the game's own labels: Members, Parties, Fiefs,
  and Income. Under each main header come its sections, each announcing its own
  sub-header with the game's live counts and limits, for example "Companions 0 / 3"
  or "Parties (1/2)". Empty sections are included, so you always know what exists and
  your capacity. Members holds Family and Companions; Parties holds Parties,
  Caravans, and Garrisons; Fiefs holds Fiefs and Castles; Income holds Workshops,
  Alleys, and Supporters.

Each entry reads what the game's list shows for it: a family member or companion
their name and what they are doing ("Gudra, In your party"), a party its size and
whereabouts, a fief its governor where it has one and its profit
("Galend, Governor: Ira, +310"), a workshop or alley its location and income, a
supporter group its influence. You are listed in the Family section yourself. At the end of the Parties part, a "Create New Party" row opens the
game's list of companions who could lead a new party.

The screen works like the sighted one: the entry you are on is selected in the game,
and its details and buttons sit in a panel of their own. Press Right to open the
panel of the entry you are on, and Left to come back to the same entry. In a panel:

- A family member or companion: their name with how they are related to you, the fief
  they govern ("Governor of Galend"), where they are, the buttons the game shows for
  them (Talk when they are in your party, Recall to your party when they are
  elsewhere, Show on map when the map can show them, Change name for family members),
  then their traits with what each does and all their skills.
- A party, caravan, or garrison: its name and size, its troop types ("Infantry 8,
  Ranged 3, Cavalry 1, Horse archers 0"), the role rows, the switches, the wage with
  its limit, and Change leader. The screen shows the roles only while the party has
  a hero besides its leader, and so does the panel.
- A town or castle: its stats with their change as the screen writes it
  ("Loyalty: 54 (-1)") and its profit lines. Then its notables under "From Notables",
  the clan members there under "Members", and Send members. Then its villages under
  "Villages", its governor ("Governor: Ira", or "Governor: No Governor") and Assign or
  Change governor. Names stand as on the kingdom screen: the title is a heading, and
  each name has a row of its own, "Members, heading", then "Ira". H goes from title to
  title, and from the names to Send members and to the governor.
- A workshop: Manage Workshop right after its name, then its stats, the warehouse
  switch, the share of its output it stores, the warehouse's capacity, and last its
  inputs and its outputs, each with how many the warehouse holds
  ("Inputs: Grain, warehouse 12").
- An alley: its stats and Manage alley. A supporter group: its title as the screen
  heads it ("Influential Supporters (2)"), its influence bonus and its members.

A value the screen draws in its warning colour says so after it:
"Loyalty: 22 (-1), warning". The game marks a town's loyalty low enough for
rebellion, a workshop that has halted, and a workshop whose capital has fallen so
low that your treasury pays its expenses.

Switches read "on" or "off"; Space flips them and says the new state. A party's
switches are the game's: allow joining other armies, allow raiding villages, allow
donating troops to garrisons, and for garrisons auto recruitment. On the wage limit
row, Left and Right move the limit by 50 and Space switches it between a limit and
unlimited; on the workshop's stored-output row, Left and Right change the share. On
those two rows Left changes the value, so move to another row first to go back.

While the game locks a party's actions, as while you are a prisoner or in a siege,
it greys out that party's switches and its wage limit. They then read as disabled,
with the game's reason. Space changes nothing, and on the wage limit Left and Right
say the reason.

Role rows (quartermaster, scout, engineer, and surgeon) read their holder, as in
"Scout: Ellea". As on the screen, a role's effects are read on the candidates' cards.
A role no one holds is covered by the party leader, and reads that way:
"Surgeon: not assigned, Polmarc by default". Press Space on a role row to open the
game's list of candidates for it. Each candidate reads their relevant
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
caravans, get one), you cannot talk to yourself, and headers and the
details in a panel have no action. Where the game shows a button but disables it,
Space speaks the game's reason.

Actions that need a choice open the game's selection popup, which reads its question
and browses as a list of candidates, each with what the game shows on its card.
Space selects a candidate and reads what the selection will do; Enter confirms it,
Escape cancels; this is the game's own Done and Cancel. With nothing chosen yet, Enter
says the game's reason: "You must choose an item". When the popup closes you
hear what happened: "Done." after Enter (a role says who now holds it) and
"Canceled." after Escape. A disabled candidate says why right after its name.

You are then back in the panel you came from, and it reads what your order changed:
"Governor: Ellea". Where the entry itself is gone, such as an alley you gave up, you
are back in the list.

Period reads what the mouse shows on this screen over the picture, the number or the
button that a row names:

- Of a person, such as your leader, a member, a governor or a notable: their rank and
  their clan, what they own, how they stand to you, and their home. The picture of an
  alley is that of the person who leads it for you, and Period on the alley reads them.
- Of a town, a castle or a village: its clan and its kingdom, and how it is doing. Of one
  of a fief's numbers: what makes it up.
- Of the clan tier and the renown: what the next tier asks for, and what it brings.
- Of a party's troop types: the troops of each type by name. Of its wage: what makes it
  up. Of a party in an army: whose army that is.
- Of a workshop: whose it is, what it uses and what it makes. Of its status, when it has
  halted: why. Of its capital: what becomes of its profit. Of its inputs and its outputs:
  how many come into the warehouse and leave it in a day.
- Of a skill: what it is good for. Of a button, a switch or a limit: what it does, such as
  "Recall this member to your party." One that is greyed out has said its reason already.

Ctrl plus Period opens the page of the person or the place, as a click on the picture
does. In a member's panel every row opens their page; only "Governor of Galend" opens the
fief's. A party, a workshop, an alley and a supporter have none, and the key says "No
encyclopedia entry here."

Enter does the same as Space on a row. In the selection popup it stays the game's Done.
Escape closes the clan screen itself. Where the mod cannot keep a key from the game, or the
combat mode is switched off in settings.txt, Enter is the game's and closes the screen too.

## The kingdom screen

Press K on the campaign map once you belong to a kingdom. The screen announces the
kingdom's name, then browses as one list:

- The top row is the category row, for example "Fiefs tab, 2 of 5". Left and Right
  on it switch between the five categories: Clans, Fiefs, Policies, Armies, and
  Diplomacy. Tab and Shift plus Tab also switch categories from anywhere, and so do
  the game's own Q and E. The new category is said, and you stand on the category
  row. The rows below always show the active category. The screen opens on the
  category you had open last.
- Then a leader row naming the kingdom's ruler, such as "Leader: Derthert".
- Then the active category's list, all of it in one row: "Clans, selector, dey
  Tervagne, influence 610, members 7, fiefs 2, 3 of 10". Left and Right choose the
  entry beside it, in the game too, and say it. They stop at both ends of the list,
  and go on while you hold them.
- Policies and Diplomacy have two lists, and the selector goes through both. It names
  a list as you come into it, with its count: "Other Policies (12): Land Tax, 2 of 13".
  A list with nothing in it stays a heading of its own, such as "At War (0)".
- The rows after the selector belong to the entry you chose, as the screen's panel
  shows it, and its buttons act on that entry. With nothing chosen, the screen's own
  words stand there instead, such as "No Clan Selected".
- Where the panel shows names under a title, such as the members of a clan, the title
  is a heading and each name has a row of its own: "Members, heading", then
  "Derthert", then "Aldric". One name alone stands so too. H passes over the names:
  it goes to the next heading, and from the last list to the button behind it.
- At the end come the kingdom actions: leave the kingdom (or abdicate, if you rule)
  and change the kingdom's name (rulers only). Each says the game's reason when it
  is unavailable.

What each category holds:

- Clans: every clan with its influence, members, and fiefs, in the order of the
  screen's columns: "dey Tervagne, influence 610, members 7, fiefs 2". The ruling
  clan and mercenaries say so. The chosen clan's panel starts with its name and
  tier as a heading, "dey Meroc, Clan Tier: 6". Then come its members under
  "Members", and its fiefs under "Fiefs". Two action rows follow: support the clan
  (spends your influence to raise the clan's) and propose expelling it, each
  reading its influence cost, the game's explanation, and the reason when it is
  unavailable.
- Fiefs: every town and castle with its owner, prosperity, and defenders, as the
  screen's row shows them: "Pravend, owner Derthert, prosperity 5200, defenders
  220". The chosen fief's panel starts with its name as a heading, then its
  owner, its stats with their daily change as the clan screen reads them
  ("Loyalty: 22 (-1), warning"), and its villages under "Villages". The action
  row proposes annexing the fief, or offers to give a fief
  away when you own it and rule the kingdom, with the game's reason when it is
  unavailable. Giving a fief opens a popup listing your clans; browsing selects
  the receiver, Enter gives it, Escape cancels. Where the kingdom has nobody to give
  one to, the popup is empty, and Enter says "Gift, disabled".
- Policies: the active policies, then the others. Each is read by its name and its
  place, then what it is, for example "Serfdom, 5 of 13. Tenants are forbidden from
  leaving the lands of their lords without notice." The screen's row shows the name
  alone; the mod reads the policy's own description with it, so you need not go to
  each panel to learn what a policy does. The tab starts on the first active policy,
  as the game's does. While no policy is active the game chooses none, and Right
  takes the first of the others. The chosen policy's panel starts with its name as a
  heading, then its description, its effects one to a line, and the support for it:
  "Support for abolishing: 45% likelihood". The proposal row follows, with its
  cost and the game's line: "Consider abolishing this policy" on an active
  policy, "Consider enacting this policy" on another.
- Armies: every army with its leader, men, parties, and where it is, in the order
  of the screen's columns: "Derthert's Army, leader Derthert, 450 men, 2 parties,
  Near Pravend". Your own army says so. Create Army follows the selector. The chosen
  army's panel starts with its name as a heading, then its men and its cohesion in
  the game's words, "Men Count: 450" and "Cohesion: 80", and its ships while it has
  any. Then what the army is doing, such as "Besieging Sargot", and Show on map,
  which closes the kingdom screen and moves the map's view to the army. The screen
  shows those two only while the army's aim is a settlement or a party. Then its
  parties under "Parties", such as "Derthert's Party". The last row manages your
  own army, or disbands another army, with the game's line: "Disband: Derthert's Army,
  costs 100 influence. Force this army to disband". Each button says the game's
  reason when it is unavailable.
- Diplomacy: the wars first, then the kingdoms at peace.
  - A war reads its enemy's name. A kingdom at peace reads its name, then its
    icons by the game's names for them: the tribute, such as "Receiving Tribute
    from Vlandia" when your kingdom pays it, then "Trade Agreement" and "Alliance".
  - The chosen kingdom's panel starts with a heading, "Vlandia, At War,
    Battania". Then each kingdom with its leader and any tribute it pays, and its
    clans: "Vlandia, leader Derthert", then "Clans: dey Meroc, dey Tervagne". A
    war's days stand between the two kingdoms.
  - On a war, when you rule the kingdom, the war strategy follows, a selector: "War
    Strategy, selector, Balanced, 1 of 3". Left and Right pick balanced, defensive,
    or offensive. A kingdom at peace reads its agreements with the game's end times:
    "Trade Agreement: Expires in 12 days.".
  - Then the other kingdom's own wars and agreements: "Battania, At War:
    Sturgia". Then the screen's bars, each with the numbers at both its ends:
    "Casualties Inflicted: Vlandia 380, Battania 420".
  - On a war, two toggles follow the bars: "Show kingdom comparison bars" and
    "Show recent events in this war". The one that is on says "selected". Space on
    the second reads the war's recent events in place of the bars, each with its
    date.
  - Last come the proposal rows: propose peace (with the tribute spelled out),
    declare war, propose an alliance, or a trade agreement, each with its influence
    cost and the reason when it is unavailable. Each reads as the screen shows it:
    the line above the button first, then the button, then the cost, such as
    "Consider making peace (Low support), Propose, costs 150 influence".

Period reads what the mouse shows on this screen over the pictures, the numbers and
the bars that a row names:

- Of a person, such as the ruler, a fief's owner, an army's leader or one of a clan's
  members: their rank and their clan, what they own, how they stand to you, and their
  home.
- Of a fief: its clan and its kingdom, and how it is doing. Of a village the same, with
  its town and what it makes. Of one of a fief's numbers: what makes it up.
- Of one of an army's parties: its speed and the kinds of its troops.
- In Diplomacy each kingdom reads its leader, then the tribute it pays in full: "Vlandia
  is paying 50 Denars as tribute to Sturgia, 20 days remaining." The war strategy reads
  what the chosen one does, such as "There is no effect on decision making." Some bars
  read both their ends: the towns and the castles of a kingdom at peace by name, and
  what makes up the progress of a war.

Ctrl plus Period opens the page of the person or the place, as a click on the picture
does. On the selector of the fiefs that is the chosen fief. On the one of the armies it
is the army's leader, and on one of an army's parties the leader of that party. A row
without a page says "No encyclopedia entry here."

Space or Enter acts on the focused row. A line of a panel has nothing to press, and
the key says "No action here." there. On the category row and on a selector it says
"Left and Right change it." Escape closes the kingdom screen. Where the mod cannot keep a
key from the game, or the combat mode is switched off in settings.txt, Enter closes it too.

### Kingdom decisions and elections

When your kingdom votes on something, a dialog first announces that a decision
needs you. Confirming it opens the decision itself, which announces its title and
your influence: "Owner of Pravend. Total Influence: 993.". Then it browses as one
list, in the screen's order: first the panel on the left, which tells what the vote
is about, then the options.

The dialog comes as you open the kingdom screen with K, and says how many hours are
left. Escape there, its Cancel, leaves the decision for later: the dialog comes again
the next time you open the screen. The decision itself has no way back. Escape does
nothing in it, and it ends with your choice and Enter. When the hours are over, the
kingdom decides without you. If you rule it, the game opens the screen by itself then,
once you are on the open map, and the dialog has no Cancel.

A town or castle that your kingdom takes goes to a vote too, once the kingdom has more
than one clan:

- The vote does not begin as the place falls, although the game says "Pravend is
  taken. Election is started." It comes within a day, once campaign time runs. Until
  it is over the ruler holds the place.
- After several conquests the votes come one after another.
- The options are at most three lords, those with the best claims. Your own name is
  among them when your claim is one of the three, and you choose it like any other.

The panel's title is a heading. Names under a title of the panel read as on the kingdom
screen: the title is a heading, with a row for each name. H goes from one heading to the
next, and then to the first option. What the panel reads depends on the decision:

- A policy: its name, what it does, and each of its effects, as on the kingdom
  screen's Policies tab.
- A town or castle to give: its name, then under the heading "Details" its owner and
  its numbers, each named for its picture, such as "Loyalty: 60". Then its notables
  under "Notable Characters", and its villages under "Villages".
- A clan to expel: what the encyclopedia says of it, its leader, its prosperity
  and strength. Then its members under "Members", and its fiefs under "Fiefs".
- A ruler's election: the kingdom's towns under a heading with their count, such as
  "Settlements(2)", and its castles under one such as "Castles(1)", a row for each.
  Then its total strength, where H stops too, and its active policies.
- War, peace, an alliance, a call to war, or a trade agreement: what is proposed,
  then the leaders of the two kingdoms under "Leader", a row for each. Then each bar
  with the number at either end by its kingdom, such as "Strength: Vlandia 5200,
  Battania 4100". When the other kingdom is at war with others, a line says so:
  "Battania, At War: Sturgia".

A line of the panel has nothing to press, and Space there says "No action here."
Period and Ctrl plus Period do on it what they do on the kingdom screen: they read what
the mouse shows over its picture, its number or its bar, and open the page of the person
or the place. Over the towns and the castles of a ruler's election the mouse shows
nothing, so Period says "No details." there. Ctrl plus Period opens their pages.

Each option reads its name, description, win chance, and sponsor, then who backs
it, each with the weight they put behind it, as the option's card shows them:
"sponsor Derthert fully pushes, Aldric slightly favors". Last comes whether you
already chose it. Period on an option reads it again.

- Space votes for the focused option.
- After voting, Left and Right raise or lower how strongly you support it:
  slightly favor, strongly favor, or fully push. Each strength reads its influence
  cost before you commit to a stronger push.
- The abstain option is always last, and costs nothing.
- Enter confirms your final choice when the game allows it. When it does not, for
  example while you have not picked an option yet, the screen says why as it opens,
  and Enter says it again.

If you rule the kingdom, you decide alone, and the keys that the screen says as it
opens are a ruler's:

- Space chooses the focused option. There is no strength to set, so Left and Right
  do nothing.
- Going against the option with the most support can cost you influence. The game
  says how much as you choose: "You're going to spend 250 Influence to overrule the
  decision".
- The abstain option says "We accept the popular decision".

About five seconds after Enter the outcome reads as a normal dialog.

### Managing an army

Creating or managing an army opens the army management screen over the kingdom
screen. Its first row reads the totals as the screen shows them, the cost over
your influence: "Strength: 304, Total Cost: 36 / 250". Then come the parties
already in the army, each by its leader's name, as the army's cards show it, with
its men, its ships while it has any, and its distance: "Aldric, 64 men, Nearby, in
the army". While you are in a siege, the army's cards hide a party's cost and "In
Army", and its row leaves them out too: "Aldric, 64 men, Nearby". Then every party of your kingdom that could be called, each by its
name, with its men, distance, and cost, in the order of the screen's columns. A party
that cannot join is unavailable and says the game's reason, such as "Already in
another army." Space adds or removes the focused party, and you hear how it stands
then. One you take out is read as it stands in the list of parties below.

When you lead an army, a cohesion row follows, as the screen shows it beside its
boost button: "Cohesion: 70, +10, costs 30 influence". Space boosts. Then comes
Disband Army. Each says the game's reason when it is unavailable.

Enter confirms and pays the influence, and Escape cancels. When the game will not
confirm, as when a new army holds only your party, the keys read on opening end
with the game's reason: "You need more than 1 party to create an army". Enter then
says it again. The game's own reset has no key on the keyboard.

## The encyclopedia

Who is this lord, and where is that village? Press N on the campaign map (it also opens in
settlement scenes). The encyclopedia works like pages:

- Every page has the row Search at the top of its list, where the game shows its
  search box in the bar at the top of the screen. Space or Enter on it opens the search,
  as Slash does.
- The home page lists the categories (Heroes, Clans, Kingdoms, Settlements, Troops,
  Concepts), after the row Search. Up and Down browse, Enter or Right opens one.
- A category page lists its entries, each with the value of the current sort column,
  for example a hero's relation to you. Entries you bookmarked sort first and read
  "bookmarked" after their name. Enter or Right opens the entry's page.
- It says its own name when it opens, also when a key such as Ctrl plus Period opens
  one of its pages from another screen: "Encyclopedia, hero. Adram." From page to page
  inside it, only what the page is: "Hero. Adram.", or a list by its name,
  "Settlements".
- An entry's page reads its article first: name, description, and key facts. Then Up
  and Down browse the page itself as a list. The first entry is the Forward button
  (returns to the page you came back from), the second is Search, the third is the bookmark toggle, read
  with the game's own label ("Add To Bookmarks" or "Remove From Bookmarks"): Space
  or Enter toggles it and says "Bookmarked" or "Bookmark removed". Bookmarks are
  the game's own, saved with your settings, and put the entry at the top of its
  category page. After those come the page's own contents. The first row of each part
  begins with the title that the screen writes over it: "Info: Culture: Empire", "Clan:
  Vetranis", "Friends: Adram". A hero has their traits, skills, clan, family, companions,
  friends, enemies and history; a clan its leader, the kingdom it is part of, its members,
  settlements, wars and blood feuds; a kingdom its clans, wars, alliances, trade agreements
  and fiefs; a settlement its owner, its numbers, its notable characters and its villages.
  A village names the town or castle it belongs to: "Bound settlement: Poros".
- Anything that is a person, clan, kingdom, or settlement opens with Enter or Right:
  the encyclopedia is fully connected, so you can walk from a hero to their clan to
  its fiefs and onward.
- Left goes back one page, like a browser's back button. The article text is the
  page's top line: press Home, or Up from the first entry, to hear it again.
- Slash, or the row Search, opens search from any encyclopedia page. Your typing goes into the game's own
  search box (it takes keyboard focus, exactly as it does for sighted players), so
  every character works, even q and e, which are otherwise the encyclopedia's
  page keys. Typing is echoed, with Backspace deleting. Results appear from
  three letters; Up and Down browse the matches, each read with what it is, in the
  words the pages are named by: hero, clan, kingdom, settlement, troop, article or
  ship ("Caladog, hero"). Enter opens the match's page. Left and Right, Home and End
  move the cursor in the search box, as in any text box (see Typing text). Without a
  match, Up and Down say what you typed: "Search. urth". Escape clears the
  search and returns to the page you were on, as the game does while it shows results,
  from three letters; pressing Escape again closes the encyclopedia itself. With fewer
  letters the game shows no results, and its Escape closes the encyclopedia at once.
- Escape closes the encyclopedia.

A hero's page says after the name what they are in their kingdom, "Vassal of the
Southern Empire", and "Pregnant" where the game draws its sign for it. Among its rows are
their traits ("Traits: Mercy 1") and their skills of 50 and more ("Skills: One Handed
86", "Bow 60"): the page shows no lower ones. A troop's page has its tier and its kind,
"Facts: Tier 3" and "Infantry", and its skills the same way, then "Upgrades to" rows
naming the troops it grows into (with the perk needed for an alternative upgrade) and an
"Upgrades from" row for the troop it came from; Enter or Right opens them.

The encyclopedia only tells you what your character actually knows. A hero you have
not met announces the reason ("You haven't met this hero yet") after their name, and
their hidden stats (age, occupation, your relation) read as "unknown" until you meet
them; the game withholds their skills and traits entirely. The same applies to
settlements you know little about: their numbers read as "unknown" until you learn
them. A dead hero's page announces their death notice.

Not narrated yet inside the encyclopedia: filters and sorting, the full troop tree
beyond a troop's direct neighbours, and troop equipment sets.

## The end of a campaign

A campaign ends when your character retires, or dies without an heir. The game then shows a
screen of its own, and it shows the same one after the victory of the main story. You hear what
happened, and the keys: "You have retired. Statistics. Up and down browse; Left and Right on
the first row change the category. Escape leaves: Main Menu."

The screen looks back on the whole campaign in numbers:

- The first row is the category: "Statistics, selector, General, 1 of 5". Left and Right go
  through the five: General, Battles, Finances, Crafting, and Companions.
- Then come the numbers of that category, a row each, such as "Influence Earned: 1650". Some
  rows hold more than one, and their name says in which order: "Battles(W, L, ALL): 12, 3, 15"
  is 12 won, 3 lost, and 15 in all.
- The last row is the screen's one button, "Main Menu". Enter or Space presses it.
- Escape does the same from every row. It is the game's own key.

After the victory the button is "Return To The Map", and you play on.

To retire, your character has to go to a place named The Retreat. The bracket keys do not list
it yet. The encyclopedia says more under Concepts, on the page Retirement.

## Sound cues: the sound check

Sound cues are short sounds placed around you. They say where things are faster than
speech can. Two of them are on from the start: the path beacon, which leads you to the
target you track, and pulses, a small sound from everyone near you. The sections after
this one have them. This one comes first because it tells you whether the sounds work on
your computer at all.

- **F11**, anywhere in the game: the mod opens your sound output and, about a second
  later, says "Sound check ready", with the way it renders: "binaural" is the form made
  for headphones. If something about the sound is not as the mod asked for, a sentence
  starting with "Warning" follows; the log has the details.
- **F11 again**: a tick on the left, then one on the right, with no speech in between
  so nothing covers them. Afterwards it says "Left, then right." Each further press
  plays the pair again.
- If it says "Sound cues are not available", the reason follows. An antivirus that
  holds the new sound library is the most likely one; the rest of the mod is not
  affected. In a scene the path beacon and pulses then switch themselves off, and they
  stay off until you switch them on again.

Good to know:

- The sound output opens in the background, so the game keeps running meanwhile. If it
  takes longer than three seconds, the mod says "The sound output is still opening."
  The sounds begin as soon as it is open.
- The mod's sounds have their own mixer. They do not depend on the game's volume
  sliders, and they fall silent when the game stops for a moment (a pause, a loading
  screen) and carry on when it runs again.
- Use wired headphones. Bluetooth headphones add a delay, and in a fight it is too long: you
  would hear where somebody was a moment ago.
- The sound library is OpenAL Soft. It is loaded when a sound is first needed: in the
  first scene with the path beacon or pulses on, or when you press F11, open the hearing
  quiz, start a sweep or choose a sound on the options screen. Switch the path beacon and
  pulses off and use none of the others, and it is never loaded.
- While the two ticks of the check play, the path beacon and pulses rest, so a tick
  you hear then is the check's.

## Sound cues: the path beacon

The path beacon is a sound that plays where your path leads, so that walking to a
target does not take a key press and a spoken line every few steps. It is on from the
start, and silent until you track a target. Wear headphones.

- **Ctrl plus M** in a scene switches it: "Path beacon off." or "Path beacon on." The
  mod remembers the choice for the next time you play, and the options screen (Ctrl
  plus F11) has the same switch. The first scene in which it is on opens the sound
  output, which takes about a second. Switched on with nothing tracked it says "Path
  beacon on. Choose a target and press Equals to track it."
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
  - Which sound plays where is yours to change: "On course sound", "Off course sound"
    and "Behind sound" on the options screen.
- **How fast it repeats says how far the next bend is**: about once a second when it
  is sixty meters away, six times a second when you are almost there. A nearer sound
  is also higher and louder. When you pass a bend, the sound jumps to the next one,
  and you hear "Next: ..." as well.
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
- Speech does not change: every spoken line is there with the beacon on.
- On course means within about ten degrees. Behind begins where the spoken directions
  begin to say "behind you".
- The beacon does not depend on the game's volume sliders. It has no volume of its own
  yet.

## Sound cues: the sweep

The sweep lets you hear what is around you in a few seconds. Wear headphones.

- **Slash** in a scene plays everything around you: people, doors, seats, items,
  horses. It does not matter which category the brackets are on.
- **Shift plus Slash** plays enemies only.
- **What a sound is, says who or what is there.**
  - A soft, plain tone that swells, the **coo**: someone on no side, such as townsfolk
    and guards.
  - A small **chime**: someone on your side.
  - A short, low, rough **growl**: an enemy.
  - A bright **ping**: whatever is no person, such as a door, a seat, an item or a
    horse.
- **One sound for each, one after another**, each from where that person or thing is,
  five a second.
  - First what is ahead of you and beside you, **from left to right**.
  - Then, after a short pause, what is **behind you**, from left to right again.
    Behind is what the spoken directions call "behind you".
- **What else each sound says.** Where it comes from is where the thing is. A nearer
  thing is higher and louder. A thing behind you is the duller version of its sound. A
  thing well above you glides upward, one below you downward. These are the signs every
  sound of the mod has.
- **Then one line is spoken**: what you heard, kind by kind, and how many of them are
  behind you. "1 hostile, 3 neutral, 2 things. 2 of them behind you." After Shift plus
  Slash: "Hostile: 2 targets, both behind you." or "Hostile: no targets."
- **At most twelve are played.** Each of the four kinds keeps three places for its
  nearest, and the other places go to whatever is nearest. So a room full of seats does
  not hide the one enemy in it. With more around, the line says so: "1 hostile, 4
  neutral, 7 things. 12 of 79 targets, 4 of them behind you."
- The seat someone sits on and the quest marker over someone are not played beside the
  person, where they are on the very same spot.
- An arena's spectators are not played and not counted in the line, as the brackets
  do not list them.
- **For names and distances, use the brackets.** They step through one category at a
  time, nearest first.
- **Slash again** starts the sweep over, from a fresh look.
- **Each sound is placed at the moment it plays.** If you turn while the sweep runs,
  or a person walks on, each sound still comes from where its thing is then.
- **The path beacon goes on while a sweep plays.** If you would rather hear the sweep
  alone, switch "Path beacon during a sweep" off at the options screen. The beacon then
  rests, and ticks again when the line is said.
- **The first sweep of a session opens the sound output**, which takes about a second;
  the sweep starts when it is there. If the output is not there within four seconds,
  or cannot open, you get the line without the sounds.
- The four sounds are yours to change: "Hostile in a sweep" and the three rows below it
  on the options screen (Ctrl plus F11). You hear each sound as you choose it.
- It ends without a word when a menu, a dialog or a conversation opens.
- On a horse, left and right count from where the horse heads, as every direction
  does.
- With nothing at all in the scene, Slash says "No navigation targets.", as the
  brackets do.

## Sound cues: pulses

With pulses on, you hear who is around you all the time, without pressing a key:
everyone near you makes their sound again and again, each from where they stand. A
sweep answers a key once; pulses go on while you walk and fight. They are on from the
start. Wear headphones.

- **You switch them on the options screen** (Ctrl plus F11), on the Sound tab: the row
  "Pulses". They have no key. The mod remembers the choice for the next time you play.
  The first scene in which they are on opens the sound output, which takes about a
  second.
- **The sounds are the sweep's.** The **coo** is someone on no side, the **chime**
  someone on your side, the **growl** an enemy. If you chose other sounds for a sweep,
  pulses play those too.
- **How high and how loud a sound is says how near that person is**: the nearer, the
  higher and the louder.
- **An enemy also repeats faster the nearer they are**: about once a second at sixty
  meters, six times a second at two meters. So an enemy who comes closer is heard
  coming.
- **People on your side and people on no side keep a calm pace**: each of them once in
  one and a half seconds, however near they stand. So a companion who walks behind you,
  and the people of a tavern, stay in the background.
- **That pace is the same for all of them**, and each begins at a moment of their own.
  They take no turns with each other. Where you stand still among the same few people,
  you hear a round that comes back the same. Two who happen to sound close together do
  so each time.
- **How long the calm pace is, you choose** on the options screen, with the row "Calm
  pace in pulses": 1 second, 1.5 seconds or 2 seconds. It starts at 1.5 seconds, and a
  change holds at once. An enemy's pace is not changed by it.
- **Someone who becomes an enemy is heard as one at once.** When you join a round in an
  arena, each fighter near you growls right away, and from then on by the distance.
- **Where a sound comes from is where that person is** at the moment it plays, also
  while you turn and while they walk. Behind you it is the duller version of its
  sound. Someone well above you glides upward, someone below you downward.
- **The nearest four sound**, and nobody farther than sixty meters. Each kind keeps one
  place for its nearest, so a crowd of townsfolk does not hide the one enemy in it. An
  arena's spectators do not pulse.
- **Each kind has its own switch** on the options screen: "Hostile in pulses",
  "Friendly in pulses", "Neutral in pulses" and "Things in pulses". The three kinds of
  people are on at first. Things are off: doors, seats, items and horses, and a town
  has many of them. In a busy town you can switch neutral people off and keep the rest.
  A thing, once switched on, keeps the calm pace as well, however near it is.
- **Among several enemies, their sounds never run into each other**: two sounds of one
  kind are at least a twenty-fifth of a second apart. With several enemies close to
  you, each one's sound then repeats more slowly than its distance alone would have
  it. How high and how loud it is still says how near.
- **Pulses rest** while a sweep plays, in a conversation, while a menu or a dialog is
  open, while the game is paused and while you are down. They come back by themselves,
  each on a beat of their own.
- **A sweep begins after a short quiet** when pulses were sounding: about a third of a
  second after the last pulse. Its first sound is then the sweep's, and not one more
  pulse.
- **The path beacon goes on beside them.** Its tick is another sound than the three
  for people.
- Speech does not change: every spoken line is there with pulses on.
- On a horse, left and right count from where the horse heads, as every direction
  does.
- If the sound output cannot open, pulses switch themselves off again, and the row on
  the options screen says "off".

## Sound cues: the hearing quiz

The quiz finds out whether the cue sounds tell you where something is. It is a screen
of the mod at the main menu, the one place where no key belongs to the game. Wear
headphones, and switch NumLock on.

- **Ctrl plus Shift plus F11** at the main menu opens it: "Hearing quiz", then how it
  works. The same keys, or Escape, close it. Away from the main menu it says "The
  hearing quiz opens at the main menu." Shift plus F11 alone does nothing.
- **The numpad is a compass.** The key that lies in a direction on the pad stands for
  that direction: 8 ahead, 9 ahead and to the right, 6 right, 3 behind and to the
  right, 2 behind, 1 behind and to the left, 4 left, 7 ahead and to the left.
- **Practice**: press a compass key. The sound plays from that direction, three times,
  and its name is said afterwards, so that speech never covers the sound. 5 plays once
  around you, starting ahead and going to the right. 0 says what it is for.
- **The rows**, with Down and Up: "Sound" (Left and Right choose one of the six
  cue sounds, and you hear the choice), the practice row, "Start the scored round",
  the result of the last round once there is one, and "Close the quiz".
- **A scored round**: Enter or Space on "Start the scored round". Forty sounds, five
  from each direction, in an order drawn by chance, and no words. Press 5 for the first
  sound. Answer with a compass key, and the next sound comes by itself. 5 plays a sound
  again. **0 is for a sound you cannot place**: it is counted by itself and is never a
  wrong direction.
- **At the end** the quiz says how it went: how many were right, how many within one
  step of the truth, how often ahead and behind were mixed up, which direction was the
  hardest and what it was mostly taken for. Good sounds have two marks to meet: nine in
  ten within one step, and ahead mixed up with behind at most one time in ten. The quiz
  says whether they were met.
- Every answer is written into the mod's log with where the sound really was. That is
  how the sounds get tuned: nobody has to remember or report numbers.
- Sounds in the quiz are five meters away and level with you. It does not ask for height
  and distance yet, and it does not compare the two ways of rendering for headphones.

## The game's console

The game has a console: a window for typed commands. Many of them are cheats, such as gold
for your character. **Alt plus Tilde** opens it. Use the left Alt; Tilde is the key above
Tab. No screen reader can read the game's own window, and while it is open the game hears
no key. So the mod opens a console of its own in its place. The commands are the same, and
so are the keys.

- You hear "Console", and then how it works. Type a command. Your typing is spoken, as in
  every text dialog.
- **Enter** runs the command, and the mod reads the answer. The field is then empty for the
  next command.
- **Tab** completes what you typed, and says the place among all that fit:
  "config.cheat_mode, 1 of 1". Tab again goes on to the next, and Shift plus Tab goes
  back. What you typed may stand anywhere in the name.
- The commands stand in groups, such as "campaign" and "mission". A command begins with
  its group and a period. So Tab brings the groups first: "campaign, group, 1 of 1".
  **Enter** on a group goes into it, to the first of its commands. Tab does that too where
  no other group fits. Or type on: `campaign.gold`, then Tab, finds the command for gold.
- With nothing typed, Tab goes through all the groups, and the few commands outside one. The
  command `help` lists every command there is, a line each.
- **Up** brings back the commands you ran before, the latest first. **Down** goes the other
  way, and in the end back to what you were typing. Pressed once more there, it reads that
  line.
- **PageUp and PageDown** read the answers line by line, with each command above its
  answer. Of a long answer you hear the first five lines, and then how much is left: "2
  more lines. PageDown reads on."
- All of these but Enter go on while you hold them. When you let go, you hear where you
  have arrived.
- **Escape**, or Alt plus Tilde again, closes it: "Console closed." Your commands and their
  answers are still there the next time, until you close the game.
- The game stands still while the console is open.
- It does not open during a loading screen, nor while a dialog of the game, a story notice,
  the mod's options or the hearing quiz is open. The mod says which it is.

Good to know:

- Most campaign commands want a campaign that is running, and the game's cheat mode. Without
  these they answer "Campaign was not started." or "Cheat mode is disabled!" The command
  `config.cheat_mode 1` switches the cheat mode on, and `config.cheat_mode 0` off.
- **Cheat mode ends a campaign's achievements for good.** As soon as it is on in a campaign,
  the game notes that and saves it with the campaign. No achievement can be earned there any
  more, not even after you have switched it off again. The achievements switch in the mod's
  setup program changes nothing about that. So try commands in a campaign that you can do
  without.
- What a command needs goes behind it after a space: `campaign.add_gold_to_hero 5000` adds
  5000 denars to your character, and `campaign.add_renown_to_clan 50` adds 50 renown to your
  clan. Without a number the game adds its own amount, 1000 denars or 100 renown. A command
  begins with its group's name, no sign before it.
- With the cheat mode on, many campaign commands say how they are written when you type help
  behind them, for example `campaign.add_gold_to_hero help`.
- You want the game's own window back? Switch off "Speaking console" on the Speech tab of
  the mod's options.

## Troubleshooting

When something goes wrong, the mod has written down what happened. All that it does goes into the file `BannerlordAccess.log`, a fresh one for each session. The session before it is kept beside it as `BannerlordAccess.prev.log`.

Both are in your Documents folder, beside the game's saves and settings: in the folder `Mount and Blade II Bannerlord`, then `BannerlordAccess`, then `Logs`. To open Documents wherever it lies on your computer, press Windows plus R, type `shell:Personal`, and press Enter. Where the mod cannot use that folder, the log is inside the game folder instead, under `Modules\BannerlordAccess\Logs`.

The log is written so that you can send it to someone who helps you. Where a line holds a path into one of your own folders, the folder is written by a short name: `%USERPROFILE%` for your user folder, `%APPDATA%` for the settings folder that travels with your account, and `<Documents>` for Documents. So such a path does not spell out the name of your Windows account. The log does not name your sound devices either.

It does hold every line the mod spoke, and with them the names in your game. It also names the folder the game is installed in. If any of that matters to you, read the log through before you send it.

A second file is not meant to be sent: `OpenALSoft.log`, the sound library's own log, inside the game folder under `Modules\BannerlordAccess\Logs`. It names your sound devices, and it holds a path that spells out the name of your Windows account.

If you hear nothing at all at the main menu, the mod was most likely not loaded. Check that Harmony is installed, and that you started the game as Setup says: with Steam's Play button once the setup program has set it up, or with the run script. If speech worked and then stopped in a specific screen, the log records exactly which screen appeared and what the mod decided about it.

Speech that breaks off while you hold a key: Windows repeats a key that is held, and NVDA takes every repeat for a new press and stops speaking. So what the mod says by itself while you walk with W or block with H may end after its first sound. An objective, a hint, a piece of event news, a battle's result, an arena's count or the warning at the edge of an area is said once more when you let go of the key, if it still stands. Everything else that comes in such a moment, such as "Reached", "Loading." or a hit you take, is not.

NVDA has a setting that helps with all of it: the checkbox "Speech interrupt for typed characters" in its Keyboard settings, which NVDA plus Ctrl plus K opens. It is on when NVDA is new. Switched off, letters, digits and Space no longer stop speech. Ctrl still does, and so do the arrows. To switch it off for the game alone, make a configuration profile first: with the game in front press NVDA plus Ctrl plus P, choose New, and have the new profile used for the current application. What you change in NVDA's settings right after you were in the game then goes into that profile.

If the game seems to hang at its start, before any speech: after it was closed by force or shut down unexpectedly, the game first asks "Game shut down unexpectedly on previous session. Would you like to enable safe mode?" and loads nothing until it has an answer. The question is a standard Windows dialog named "Safe Mode", with the buttons Yes and No. Bring it to the front with Alt plus Tab if it is not there. For a normal start, choose No: the arrow keys move between the two buttons, and Enter presses the one you are on.

## What is not done yet

The mod is not finished. If you look for one of these and do not find it, it is not you:

- The places of your siege engines as an assault begins. Choosing the engines, on the
  campaign map, can be done.
- On the deployment screen, where each formation stands and moving it, and the
  per-formation troop filters (shield users, spearmen, thrown weapons, heavy armor).
- The encyclopedia's filters and sorting, and the full troop tree beyond a troop's
  direct neighbours.
- In board games: Seega's blocked-pawn removal stage and Puluc's stacked pawns.
- Persuasion's progress pips (how many arguments have landed) are not counted yet;
  the per-argument chances and the last verdict are.
- The clan screen's remaining extras: renaming the clan, the banner button, and sorting
  the lists.
- On the party screen: sorting the lists.
- On the party screen and in a trade: the padlock that keeps a troop or an item back
  from the game's keys for everything. In the smithy you can lock a weapon.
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
- Sound cues beyond the path beacon, the sweep and pulses: what is in the way, and
  warnings for attacks. They are the next steps of the sound work.
- More rows for the mod's options screen: the path beacon's own volume, how wide "on
  course" is, and a balance between the two ears.
- On the campaign start screen, typing a world seed (it can be randomized with Space).
- In the smithy, the two buttons that only turn the picture of the weapon.

## Every key, by where you are

A short reference. Each key is described in full in the section that deals with it.

The game's own keys stand here as the game sets them at first. Where you gave one of them another key in the game's options, the mod follows your key.

The mod's keys stand here as they are at first too. Where you chose another on the Controls tab of the mod's options, yours acts in its place: "Choosing your own keys" says how.

Every key has its name on a US keyboard here. On another one the mod says it as that keyboard has it: "Another keyboard", in the same chapter, says where each key is.

### Anywhere

- F11: the sound check.
- Ctrl plus F11: the mod's options.
- Ctrl plus Shift plus F11, at the main menu: the hearing quiz.
- Alt plus Tilde: the game's own keys for its console. The mod's console comes up in its place.
- Ctrl plus O: reads the objectives and hints that are showing, in a battle the formation cards, in an arena's practice round its panel, and outside the edge of an area the way back.

### On any menu or screen

- Down and Up: the next and the previous row, and on while held. Up from the first row reads the screen's own text.
- Home: the screen's own text. End: the last row.
- F1: the numbers the screen shows all the time, in one line: in the smithy the weapon's, in character creation the panel of your choices, in a child's education what the child has, on an offer of marriage the two people and what it brings, on the party screen what your changes do and how many of each kind of troop there are, and in its two lists of those who are ready what has changed since they opened.
- Enter: activates the row, and closes a story notice or presses its button. Where a section says so, it is the game's own confirm.
- Space: activates or switches the row. Ctrl plus Space, or U: the row's second action. On the party screen, in the inventory, in a trade and in the Manage Troops popup Ctrl plus Space moves the whole stack, and the second action is on U alone. At the barter table Ctrl plus Space offers the whole group of the row.
- U, in the inventory and in a trade: puts the thing on, or takes it off.
- Left and Right: change a value, step through choices, open and close a group or a row's panel. With Shift: a bigger step where a row holds an amount, such as the gold of a barter. With Ctrl: the biggest step there. An amount or a slider goes on while the key is held.
- Tab and Shift plus Tab: the next and the previous tab or category. On a menu over the map, such as a town's, both are the game's own "leave".
- H and Shift plus H: the next and the previous heading.
- Period: details of the row. Ctrl plus Period: the encyclopedia page of the person or troop on the row.
- Slash: moves between a screen's panels, and from a menu on to the map's notices, in an army also to the army's panel. In the encyclopedia it opens the search. At a board game it switches between the board and its controls.
- 1 to 9: choose that answer in a conversation.
- Backspace: on the Controls tab of the mod's options, puts the key on the row back to its default.
- Escape: the game's own "back" or "cancel". On a story notice that asks, its "Forget It". In a child's education it goes back a page, and on an offer of marriage it opens the pause menu.
- A and D in a trade, Q, E, A and D on the party screen, and A when you recruit: the game's own keys for everything at once. The mod says what they moved.

### In the smithy

- Tab and Shift plus Tab, or the game's Q and E: the Smelt, Forge and Refine tabs.
- Space or Enter: the row you are on. In the window with the finished weapon, Enter or Escape is Done.
- Shift plus Enter: forges, smelts or refines at once, from any row.
- Left and Right: the next piece, or its size by one percent. With Shift: the size to its end.
- Period: what the mouse would show over the row.

### On the campaign map

- Right and left bracket: the next and the previous destination. With Shift: the next and the previous category.
- M: repeats the chosen destination. G: travel to it.
- Shift plus G: the map's click where the camera looks. It travels to that spot, or holds position when the camera is on your party.
- W, A, S and D: the game's keys to move the camera. When you let go, the mod says what is under it.
- Period: details of the destination you chose last, or of the spot under the camera after you moved the camera. Ctrl plus Period: the destination's encyclopedia page.
- PageUp and PageDown: zoom. Home: the camera back to your party.
- Slash: the list of the map's notices. In an army a short list of two, the notices and the army's panel. The same key closes each.
- Ctrl plus M, in a menu: to the map's keys, and back to the menu.
- The arrow keys: the game's own direct steering of your party.
- Space and 1, 2, 3: the game's time keys. The mod says the result. In a menu that waits, Space on an option only chooses it.
- F1: date and time. F2: gold, party and speed. F3: where you are. F4: your character, and in character creation the panel of your choices.
- T, Y or Enter: the game's event log.

### In a scene

- Right and left bracket: the next and the previous thing to walk to. With Shift: the next and the previous category.
- M: turns you onto the path to it; on horseback it also turns the horse. Comma: faces it directly. Period: repeats the directions.
- Equals: tracks the chosen target for the path beacon. Shift plus Equals: chooses the tracked target again.
- Ctrl plus M: the path beacon on and off. Slash: the sweep of what is around you. Shift plus Slash: the sweep of enemies only.
- Apostrophe and Semicolon: the next and the previous thing nearby that F can act on. F: the game's action key, on your latest choice.
- The arrow keys: turn and tilt your view. With Shift: in finer steps. Ctrl plus an arrow: levels the view.
- W, A, S and D: the game's keys to walk. While you sit, a press says "You are sitting. F stands you up."
- P: picks up the nearest item in reach. B: the next weapon. Q: what you hold and what you carry.
- X, or a short press of U: the game's keys for the weapon's other mode. The mod says which one it is.
- R: the game's key for first or third person. The mod says which one it is.
- G, Z and CapsLock: the game's own keys to drop, to crouch and to walk. The mod says what happened.
- J, L, I and K: swing left, swing right, overhead, thrust. H: block. They fight in the combat mode, which goes on and off by itself with a fight. On the numpad, with NumLock on: 7, 9, 8, 5, and 0 to block, in the mode and outside it.
- Ctrl plus Tilde: the combat mode on and off, by hand.
- In a battle, Backspace: the game's order panel, read aloud. F1 to F9 and the digits are the game's order keys.
- In an arena's practice round, Tab: the game's own question whether to give up the fight.
- T, Y or Enter: the game's event log.

### In the hearing quiz

- Numpad 8, 9, 6, 3, 2, 1, 4 and 7: where the sound came from, as on a compass with 8 ahead.
- Numpad 5: plays the sound. Numpad 0: a sound you cannot place.
- Escape, or Ctrl plus Shift plus F11: closes the quiz.

### In the console

- Enter: runs the command that is typed, and on a group goes into it.
- Tab and Shift plus Tab: the next and the previous group or command that fits what is typed.
- Up and Down: the commands from before, and back to the line you are typing.
- PageUp and PageDown: the answers, line by line.
- Escape, or Alt plus Tilde: the game's own keys, and the console closes.

### In a text box

- Left and Right: the game's own, by a letter. The letter the cursor lands on is said, or "blank" past the last.
- Ctrl plus Left and Ctrl plus Right: the game's own, by a word. The word from there is said.
- Home and End: to the start, or past the last letter. The first letter is said, or "blank". The game does not hear them while a text box has the keyboard.
- Shift plus Left and Shift plus Right: the game's own, to select as the cursor moves. What comes into the selection or goes out of it is said.
- Shift plus Home and Shift plus End: select from the cursor to the start, or to the end. What comes into the selection or goes out of it is said.
- Ctrl plus Shift plus Left and Ctrl plus Shift plus Right: the game's own, to select by a word.
- Ctrl plus A: the game's own, to select the whole text, which is said.
