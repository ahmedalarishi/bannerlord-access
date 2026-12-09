# An unattended tour in the game

Research for step 5 of `docs/PLAN-2026-12.md`, second half, done in round 129. Nothing here is built, and no tour has run. It says what a tour would be, what the game does around saves, the rules a tour would have to keep, and what only a run can settle.

How to read it:

- "Read from the game's code" means the game's own libraries, decompiled, Bannerlord v1.5.7. Not every library was read: the campaign, the sandbox with its views, the game's core and its main library were.
- "Measured" means verified on the development machine, in one check start.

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

## Measured

One check start: the game started, reached the main menu, and closed through its window.

- In the game's folder under Documents two files changed, the game's two settings files, and only in their time. Their size and their checksum stayed.
- Every save kept its size, its time and its checksum.
- Steam's own local list for the game names saves in that folder, and nothing else. So Steam's cloud keeps the saves alone: where no save is written, it has nothing new.

## The rules a tour would have to keep

1. It asks for no save. It presses none of the game's keys, activates no row of the escape menu and none of the save screen: a save's "Delete" stands there too.
2. Time stands. The tour never lets the campaign's time run, and it leaves the map only into screens. The autosave by time then cannot come.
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

## What only a run can settle

- That a close through the window, with a campaign loaded, ends in order, and that the game's next start asks nothing about safe mode.
- That a load by itself changes no file. Read, it does not; measured, it is not.
- How long a load takes on a slow drive, and so how long the check start has to wait.
- Whether Steam's cloud takes any notice of a game that was started this way.

## What is the owner's to decide

It stands in `docs/OPEN-QUESTIONS.md`: whether a tour may load a save of theirs at all, and whether its first trial may run, with every save copied aside before it and compared after it.
