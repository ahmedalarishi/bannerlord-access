# An unattended tour in the game

Research for step 5 of `docs/PLAN-2026-12.md`, second half, done in round 129. Nothing here is built, and no tour has run. One trial has: the game continued a save and was closed again, by the owner's word. The page says what a tour would be, what the game does around saves, what was measured, the rules a tour would have to keep, and what is still open.

How to read it:

- "Read from the game's code" means the game's own libraries, decompiled, Bannerlord v1.5.7. Not every library was read: the campaign, the sandbox with its views, the game's core and its main library were.
- "Measured" means verified on the development machine: in one check start, and in the one trial.

## What a tour would be

- A switch of `tools/smoke-start.ps1`. The game starts with its own word for continuing the latest save, and the mod waits for the map.
- The mod then opens each screen through the game's own calls, walks its rows as the arrow keys would, and closes it again.
- The run fails on a warning or an error in the log, on a row that is empty, and on a screen that did not open or did not close.
- It is a check for whoever changes the mod. It would take the first look at a refactor off the owner: steps 6 to 8 of the plan each end in a check by hand.
- It is nothing a player can switch on. The check start names it through a variable of the process, as it names the log's folder today. The mod's settings know nothing of it.

It does not go against "guide, don't handhold": no player is at the keyboard, and nothing of a campaign is kept.

## What the game does

Read from the game's code, v1.5.7.

### Continuing a save from the command line

- The game knows the word `/continuegame`. With it, the sandbox loads the latest save as soon as the main menu is reached, by the same way as the menu's "Continue Campaign".
- Which save is the latest stands in the game's settings file. That name is written when a save is over, and when a save is deleted on the save screen. A load does not write it.
- Before it loads, the game holds the save's modules against the running ones. Where one that is not the game's own differs, it asks first whether to load with different modules. A save it refuses gets an error with one button.

### Who writes a save

Every save of a campaign passes one queue, in the campaign's save handler, and from there one method of the game's save class. What puts a save into the queue:

- The quick save: the map's own key, and the rows "Save" and "Save And Exit" of the escape menu.
- The save screen's "Save As".
- The autosave by time. It is asked for only while the campaign's time runs, on the map, outside a conversation, once the interval of the game's settings has passed since the last one. A campaign whose time stands is never saved by it.
- Three of the campaign's behaviors ask for an autosave earlier, after three quarters of the interval: the town visit, the encounter menu and the hostile action in a village.
- One more call forces an autosave whatever the time. No caller of it stands in the libraries that were read.
- In ironman mode the campaign asks for a save when the game is over, and every save goes to that campaign's one slot.

### How the game ends

- At its orderly end the game finalizes. A campaign that is loaded is taken down there, with no save.
- The same method then writes the game's settings file, at every end.
- Among the calls the engine makes into the game's main class, none is for a window that is asked to close. So a close cannot put a save into the queue. And a save that only stands in the queue is never written: the queue is worked off while the map's state ticks.

### Time after a load

- The campaign's time control is not kept in a save: its field carries no save mark, and the first of its values is the stopped one. So a campaign that was just loaded stands still until something sets its time going.
- Not read: whether any code sets it going by itself after a load. The trial did not show it either way.

## Measured

### One check start

The game started, reached the main menu, and closed through its window.

- In the game's folder under Documents two files changed, the game's two settings files, and only in their time. Their size and their checksum stayed.
- Every save kept its size, its time and its checksum.
- Steam's own local list for the game names saves in that folder, and nothing else. So Steam's cloud keeps the saves alone: where no save is written, it has nothing new.

### The first trial

The owner allowed it in round 129: once, on their latest save. Every save and the game's settings were copied aside first, and each copy was held against its original. A scratch script ran it; nothing of it is in the mod or in the tools.

- The game was started with `/continuegame`. It showed the main menu, went on by itself, and stood on the map of the latest save. The mod spoke the map's opening line.
- No question came on the way: none about safe mode, none about modules.
- Asked through its window with the campaign loaded, the game closed by itself, two seconds later, and in order: the mod's log ends in its own last lines. That log has no warning and no error.
- No save changed. Each kept its size, its time and its checksum, and each still equals its copy. No save was added, and none is gone.
- The settings changed in their time only, as after a check start. They name the same latest save as before.
- A plain check start right after the trial met no safe mode question, and ended clean.
- One measure of the wait, taken in steps of two seconds: 59 seconds from the start to the main menu, and 20 seconds more to the map.

### Steam

- Around one check start, Steam wrote its local list for the game anew: the list's time changed, and its content stayed the same to the byte.
- So Steam takes notice of a game that is started from its executable, and with no save changed it has nothing new. When in the run Steam writes was not measured.

## The rules a tour would have to keep

1. It asks for no save. It presses none of the game's keys, activates no row of the escape menu and none of the save screen: a save's "Delete" stands there too.
2. Time stands. The tour never lets the campaign's time run, and it leaves the map only into screens. The autosave by time then cannot come. It reads the game's time control at every step, and ends the run when that is anything but stopped.
3. A belt. While a tour runs, the one method every save passes refuses, and writes an error to the log: the check start fails on it. That is a patch, the last resort, and it is put on in a tour only.
4. Braces. The check start takes the size and the checksum of every save and of the settings before the game starts and after it has closed. A save that differs, a save that is new or gone, or a settings file whose content differs fails the run. It prints kinds and counts, never a save's name.
5. It walks rows and activates none. A screen is closed the way Escape closes it, never the way "Done" does.
6. It stops at whatever it does not know. A question of the game before or after the load is read into the log and not answered, and the run fails. It does not start on an ironman campaign.
7. It ends as the check start ends: through the game's window, never by force.
8. Its log goes into the check start's own folder. The owner's two logs stay as they are.

## What it could open

- From the map: the character, the inventory, the party, the quests, the clan, the kingdom where there is one, the encyclopedia, the escape menu, and both options screens.
- Not at first: a settlement's menu, a conversation, a scene, a battle. They let time run, or they act.
- What a tour finds depends on the save: a campaign without a kingdom shows no kingdom screen.

## What the trial settled, and what is still open

Settled, each by that one run:

- A close through the window, with a campaign loaded, ends in order, and the game's next start asks nothing about safe mode.
- A load by itself changes no save and no setting.
- The wait: a tour has to allow for the main menu and then for the load. One measure stands above.
- Steam takes notice, and with no save changed it has nothing new.

Still open:

- One run on one save is one run. The braces of rule 4 stay in every tour, however often it went well.
- Nothing was opened from the map: the tour itself is not built. What opening and closing a screen does to a campaign is read, and not measured.
- A save made with other modules than the running ones was not tried. The game asks a question then, and rule 6 ends the run there.
- An ironman campaign was not tried, and a tour does not start on one.
- Whether time stands by itself after every load. Rule 2 does not rely on it: the tour reads the time control.

## What the owner decided

- Decided in round 129, and in `docs/DECISIONS.md`: the first trial was allowed, once, on the latest save, with a copy of every save made first. Nothing was to be built into the mod by that word.
- Decided at the end of round 129, and in `docs/DECISIONS.md`: the tour is to be built, as a switch of the check start. Every run that loads a save waits for the owner's word at that time.
