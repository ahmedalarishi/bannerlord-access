# Round 149: the first session with the combat mode

Started 2026-12-17, finished 2026-12-18. State: finished.

## The owner's notes

Given in the assistant's words, as always. They came after one session with round 148's build (158b669), with a new campaign's tutorial in it.

1. **The turning test.** A field test still asks for a change of the turn step. That is done.
2. **A question on the field tests.** Is an item taken out once it was tested, or kept? It should be easy to keep track.
3. **The party screen** has been tested.
4. **The combat mode** works. Only the switch by hand did not.
5. **The game's console** should speak. Alt plus Tilde brought it up, nothing in it could be heard, and only a click closed it.
6. **Moving things in a trade** works and is announced. But it says "Bought", and nothing is bought before Enter. It should say "Moved".
7. **A held arrow** should go on by itself, up, down, left and right, in menus and on the sliders of a trade.
8. **The encyclopedia.** A page begins with the word "Encyclopedia" each time. It should be said when the encyclopedia opens, and not again from page to page inside it.
9. **The calm pace** is good at 1.5 seconds. Things should go at it as well.
10. **A question on the tilde alone.** What does it do, and is it of any use here?
11. **The tutorial's fight lessons.** The call to attack from the left or the right was heard. The call to defend from a side was sometimes cut off while H was held.

And the log was to be looked through for anything odd.

## What the owner decided

Asked after the research and before the building, in one dialog:

- **The console** speaks: Alt plus Tilde opens a text window of the mod's in place of the engine's silent one. Enter runs a command and reads the answer, Tab completes, Up and Down bring back earlier commands, PageUp and PageDown read the answers line by line, Escape or Alt plus Tilde closes. A row on the options screen gives the engine's window back.
- **Things in pulses** stay off until they are switched on.
- **Keeping track of the field tests**: the list stays as it is, and each reply names what left it and why. No page of its own.

Asked once the notes were built, in a second dialog:

- **The number of the formation the player stands in** is the one on its card, with the player among the troops.
- **The edge of a scene's area** is said: the game's warning with its seconds and the way back, then the last five seconds, then "Back inside.".

## What became of each note

1. **S3** left the list.
2. An item leaves the list once the owner's word or a log shows it, and the round's record names it with which of the two. From this round on the reply names them as well, and the skill `finish-round` says so.
3. Four items of the party screen left the list.
4. The switch by hand works with the left Ctrl too. f27960b. The cause stands below.
5. Alt plus Tilde opens a console that speaks. 71b0792, 4bbd198. What was found on the way stands below.
6. "Moved one Grain." on every screen that the game makes of its inventory, and "to the discard pile" where what lies there is destroyed in the end. 7a43350.
7. A held arrow goes on in every list, and along every amount and slider. 08dc8e8, 0d32c08, and in the console.
8. "Encyclopedia" is said as it opens, and not from page to page. A list says its own name, "Settlements". 4ffaabb.
9. Things keep the calm pace, and it starts at 1.5 seconds. They stay switched off at the start. 7bab6f8.
10. The tilde alone lets the camera come nearer and turn around one's own character while it is held. It only moves the camera, and while it is held nothing can be chosen for F. Read from the game's code, v1.5.7; it stands in `docs/KEYS.md`.
11. What a held key cut off is said again once the key is up, and the objectives' key says all in one line, what was said last first. dd503a5, 1ed1a96. The cause stands below.

## What the log showed

Read from a copy of the session's log, and counted.

- One warning, the mod's own line about a slow opening of the sound output, and no error. It took 3.1 seconds, 2.9 of them for loading the library: the ninth slow one in all logs, see `docs/LOG-WATCH.md`.
- The filter stood in its place from start to end. The game asked 404 to 586 questions in a frame in a scene, 682 at the most, and 77 to 334 outside one. No key was kept that should not have been.
- The combat mode came on as an arena's round, each battle and a raid began, and on the training field after its first talk. It said nothing during a deployment.
- Pulses ran in 63 stretches, with four things at once at the most. No way that was asked for ended in "none". The slowest line of the log held the game for 1.5 milliseconds.
- The log names 27 screens and parts of screens that the mod has no words for. Older logs had named all of them. Two of them, the objective of a raid and the window at the edge of an area, speak since this round.

### The oddities, each with what became of it

Each was a fault of the mod and is mended in this round.

1. **Each step of the story in character creation** was said twice, and the cursor stayed in the answers of the step before. 5bad92e.
2. **Marks and breaks of lines**: "Culture:: Vlandia", a period twice, two sentences of the game's run together where a new line begins. 01276d8.
3. **The line about a scene's keys** was said into the talk that opens some scenes. c00bec4.
4. **Recruiting** said "From : Headman's Troop". The row named the notable's trade, which some have not and the screen does not show. It names the notable now. ef3e29c.
5. **The objectives' key** answered twice, and the second answer cut off the first. 1ed1a96.
6. **The encyclopedia's page of a settlement** said "Owner" and nobody after it. 4ffaabb.
7. **A battle's end** was said two to four times, with an Enter that leaves only while the scoreboard is up. Without it the event log opened. 780eb2a.
8. **Every battle** began with "No troops to command." a973d1b.
9. **M on a horse that heads there already** said "Turning your horse." and one frame later "Horse on course." 311f483.
10. **The weapon** was named again with a shield, and the hands were called empty between two weapons. 232dca6.
11. **The appearance screen** answered Space with a click alone. 961fb81.
12. **The objective of a raid on a hideout** was silent. d3bb883.
13. **"Loot: 1 goods"** in a trade. 7a43350.

### No faults

- "Nothing to interact with nearby." six times in half a second: six quick presses.
- The orders in a hideout: the game's own order bar. It names a switch after what it is now, and the next order takes back what was handed to the sergeants.
- "Can't access" for the clan and the banner window in a tavern, with the mode off. "Nothing focused" after the last of a row went, by round 134's ruling. "No action here." on a companion after a battle: the game offers no move.

### One that rested on a wrong claim

The popup for a transfer of troops said 5 where the mod's order line said 4. The popup was right, and so is the card on the screen: **both count the player where they stand in the formation**. The mod's number, which left the player out, is shown nowhere. Round 134 had asked the owner about it with a wrong claim of the assistant's, that the card leaves the player out. Asked anew, the owner chose the card's number. 308c1a2, df76e4f.

## Three causes

### Why the switch by hand did nothing

Read from the engine's native code, the library beneath the game's managed code, v1.5.7.

- The engine has two hotkeys of its own on the tilde: left Alt plus Tilde opens and closes the console, and left Ctrl plus Tilde is the second. For the second no effect was found.
- In the frame one of the two goes down, the engine hides the whole keyboard from the game. In the next frame the tilde already counts as held. So nobody sees it go down, and the mod asked only for that. The log shows it: the tilde was kept from the game, and no word of the mode came.
- By the same code the right Ctrl is no hotkey of the engine's. That was not tried in the game.

### Why the console was silent, and why only a click closed it

Read from the engine's native code, v1.5.7, and measured at the main menu.

- The window is the engine's own and has no text that a screen reader could ask for. While its field has the keyboard, the engine hides every key from the game, and so from the mod. Nothing tells whether it is open.
- So the mod compares the keys that are down for Windows with those that the game is let see, shuts the window with the engine's own command and opens its own in its place: the game's dialog for a text, with keys of its own.
- The engine has no guard around a command of the game's. An error in one would end the game. The mod calls it itself, with a guard.
- As soon as cheat mode is on in a campaign, the game notes it in the save, and the achievements are off in that campaign for good. The manual says so before anything else on cheats.

### Why a held key cut off an objective

Read from the source of NVDA, its main branch; not run.

- Windows repeats a held key, and NVDA takes every repeat for a press and stops what it is saying. Shift and the volume keys are left out. With its setting "Speech interrupt for typed characters" off, letters, digits and Space no longer do it; the arrows and Ctrl always do.
- So what the mod said in that moment was lost, and the call to defend came in the instant of the parry, with H still down.

## Beside the notes

- **The edge of a scene's area** speaks. e134235. Whoever steps over it is taken out of the scene after ten seconds, and the mod said nothing of the game's warning. Read from the game's code, v1.5.7: the window also goes when the player falls outside, so "Back inside." is said only where the scene says that the player is inside. The nearest point of the edge is the engine's answer. That it is the nearest is taken from what the game uses it for; the log writes both places, so a session shows it.
- Two test classes used the patches' one way into the mod at the same time, and once a test failed for that. They run one after the other now, and one guard holds the rule for everything that there is one of. 4228589.
- A screen can declare its keys, another declaration for what a dialog is for, a name for inside, its changes once a frame, and the lines of a panel. The raid's objective needed a declaration and no code of its own in the engine.

## What left the field tests

Nineteen items, d9413c8. Fifteen more were worded anew, most of them cut down to what is still unseen, and fifteen are new.

- **By the owner's word:** S3, the turn step. S27, the calm pace. P9, P34, P35 and P36, the party screen: the whole stack, the numbers, Space and U, the keys for everything. The log shows P9 and P34 and the Space of P35 as well.
- **By the word and the log:** A15, the row of the calm pace. F16, the combat mode by itself.
- **By the log:** A13, pulses that are still on after a restart. P29, the level on the character sheet. P31, Space after the last of a kind. S5, two like things each with its place. S6, F after "Reached". S30, things in pulses, with S35 in its place. H1, a horse too far to mount. H3, "stop to dismount". F18, the mode in a battle of one's own. F19, a key of the fight after a fall. F11, the number after "Commanding:", with F23 in its place.

## Chosen by the assistant, and easily undone

**Moving things**

- D and A say "taken" and "given" on every inventory screen, and the other side's heading counts "items". U on their side says to move the thing first.

**The encyclopedia**

- Inside, a page begins with its kind: "Hero. Adram." A page read again says the kind alone. The home page is still "Encyclopedia". Once something of the game's closed over it, it says the whole name again.

**Held arrows**

- Half a second, then ten steps a second, to the end of the list or the scale. A switch, a tab, a choice of a few and whatever opens something stay at one step a press, and so does a board's grid. Colors go round while held. Up stops at the first row. On letting go the row is read again.

**What a held key cut off**

- Every line of an objective, a hint, a notice, the news, a battle's result and an arena's count is said again when the held key is up. Whose screen reader cuts nothing off hears it twice. That is a candidate for the options screen.
- On the training field the objective comes before the way out, and the words "Training field." are gone. A raid's objective is said as it comes, and then its count alone, "3 of 12".

**A scene and a battle**

- The line about a scene's keys comes half a second after the scene stands or its first talk ends.
- A battle's end names Tab and then Enter. What the battle earned is read with the scoreboard, as the screen has it. The board's closing says nothing. After a fall: "You are down. The battle is over."
- The order line is silent until there are troops, and is said at the deployment's end with the radial menu too.
- At the edge of an area the way back has no degrees. The warning and "Back inside." cut off what is being said; the count waits its turn. As with every such line, the warning comes again when a held W is let go.
- No word about turning where the horse is within five degrees. A weapon is named once as it comes into the hand, "Hands empty." comes after 0.3 seconds, and a weapon without a name is "weapon".

**Screens**

- A line break in the game's text ends a sentence where capitals tell it.
- At each step of character creation the cursor stands before the first answer.
- In recruiting the notable's name stands in place of the trade.
- On the appearance screen Space says "Left and Right change it.", or on the category row "Left and Right switch the category.", and Change Clothing says what it is now.

**The console**

- Tab brings groups of commands first, "campaign, group, 1 of 1", and Enter goes into one. Where a group is the only thing that fits, Tab goes into it by itself. Shift plus Tab goes back.
- A command run twice is kept once. Down comes back to the line that was being typed. An answer of more than five lines is read in part, "PageDown reads on".
- The dialog's own signs for less and greater are shown as brackets, since the game takes them for marks of its own. The game stands still while the console is open. The command "close" closes it.
- The row "Speaking console" stands first on the Speech tab. Where the console cannot open, it says why.

**The calm pace** is 1.5 seconds at the start for everyone who never chose one.

## How it was verified

On the development machine:

- Each rule was seen failing first, by its own tests.
- Each rule was broken on purpose once, in scratch clones: 317 breaks. Twenty-five got through. Twenty-one of them showed a rule that no test held: tests were added, two fakes were mended, and all are caught now. bf9d4ef, e134235. One showed a check the mod does not need, and it is gone. df76e4f.
- Three more are no gaps. The watch on the engine's console would do with three, four or six frames too: five is a margin, and no test holds it.
- 78 presses in the tests had gone to a row's own action and past its refusal. They go through the list now, as Space does, and a guard holds it. 17a1863.
- Each commit was built and tested by itself. The whole suite: 5723 tests pass.
- The commits were compared with each other, and the privacy scan found nothing open.
- The build of df76e4f stands in the game's folder. Three check starts reached the main menu with it, without a warning and with the filter in its place: a plain one, one that opened the console, one that opened the options. The console ran a command of the game's and one that does not exist, read both answers, and gave the keyboard back.
- Each commit's claims about the game were read from its code, v1.5.7, with the prefab of the screen beside it.

By the owner: nothing yet of what this round built.

## What is open

- All of it in the game: the fifteen new items and the fifteen worded anew. Alt plus Tilde itself can be pressed by the owner only: no check start presses a key.
- Whether the words that are said twice for some should have a row on the options screen.
- `docs/BACKLOG.md` has what was seen on the way and not built: what else a held key cuts off, the console's search through all groups, the buttons of the appearance screen, and the round's sentences that are English in every language.

Lasting facts now stand in `docs/KEYS.md` (the engine's two hotkeys, the tilde alone, the scoreboard's keys), `docs/INPUT-SYSTEM.md` (what the filter measured), `docs/DECISIONS.md`, `docs/SOUND-ENGINE.md` and the manual, under "The game's console" and "The edge of an area".
