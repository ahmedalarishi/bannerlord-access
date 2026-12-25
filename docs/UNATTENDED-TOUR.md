# An unattended tour in the game

Built in round 131, after the research of round 129. A switch of the check start continues the latest save. The mod then opens the screens reached from the map, walks their rows into its log, and closes them again. It ran once, in round 131, and stopped at the main menu on the game's question about a module's version, as its rules say.

How to read it:

- "Read from the game's code" means the game's own libraries, decompiled, Bannerlord v1.5.7. Not every library was read: the campaign, the sandbox with its views, the game's core and its main library were. Round 139 added the save system, and searched every library and program in the game's folder for what leads to the saves.
- "Measured" means verified on the development machine.

## What it is for

- It is a check for whoever changes the mod. It takes the first look at a refactor off the owner: steps 6 to 8 of `docs/PLAN-2026-12.md` each end in a check by hand.
- It is nothing a player can switch on. The check start names it through a variable of the process, as it names the log's folder. The mod's settings know nothing of it.
- It does not go against "guide, don't handhold": no player is at the keyboard, and nothing of a campaign is kept.

## How to run it

1. Ask the owner first. Every run that loads a save waits for their word at that time.
2. Deploy the build, then run `tools\smoke-start.ps1 -Tour`.
3. It prints the tour's last line, a line for each screen that opened or was skipped, and what became of the game's files.

Exit code 0: the tour went through, the log holds no warning and no error and has the mod's last words, the game closed when it was asked to, and no save and no setting changed. `-TourSeconds` sets how long it waits for the tour's end once the menu or the map is reached: 480 seconds when left out. The tour goes in a start of its own, never with another switch of the check start.

## What it does, step by step

1. `tools\game-files.ps1 -Snapshot` takes every save and every settings file of the game. Without that snapshot no tour starts.
2. The game starts with its word `/continuegame` and with the variable `BANNERLORDACCESS_TOUR`.
3. The mod speaks nothing: a silent speech provider stands in for the screen reader, and every line still goes into the log. The owner chose that. It puts on the belt.
4. It waits for the map, then for the campaign's time to stand, then three seconds more.
5. It visits nine screens in turn, each by the game's own call: the element of the map's bar, as a click does, or the map screen's own call where the bar has no element.
6. On each it waits up to 10 seconds for the mod to narrate a screen it did not narrate before.
7. It walks the rows with the Down arrow's own method, to the last row, as they stand when the screen opens. It activates no row. Tabs come in a later round, by the owner's choice.
8. It closes the screen by the call its Escape ends in, and waits up to 10 seconds for the map.
9. Its last line begins "Tour done:" or "Tour stopped:". The check start then closes the game through its window, and holds the game's files against the snapshot.

The game opens its escape menu by itself when its window loses focus. A screen of the tour's that stands open, and that the tour did not open, is closed the way Escape closes it, and the tour goes on.

## The nine screens

In this order:

1. The character screen, from the map's bar.
2. The inventory, from the bar.
3. The party screen, from the bar.
4. The quests, from the bar.
5. The clan screen, from the bar.
6. The kingdom screen, from the bar. Without a kingdom the game refuses it, with its reason, and the tour skips it.
7. The encyclopedia, by the map screen's call that its key calls.
8. The game's options, by the map screen's call that the escape menu's "Options" calls.
9. The escape menu, from the bar.

They are named by the game's types, in `src/BannerlordAccess/Services/TourStops.cs`. `tests/BannerlordAccess.Tests/Services/TourStopsContractTests.cs` holds each name to the game's reference assemblies, by the rules the mod's reflection reads them with.

Not in the first tour: the tabs of a screen; the campaign's options, a popup of the map; the mod's own options screen. Nor a settlement's menu, a conversation, a scene or a battle: they let time run, or they act.

## What stops a tour

A stop is an error in the log, "Tour stopped:" and the reason. Nothing more is done, and the run fails.

- A question of the game, before the map or after it.
- A save or the deletion of a save, which the belt refused.
- A read of the game that failed. The log names which.
- An ironman campaign.
- The campaign's time, when it is anything but stopped. Only the mode named "Stop" counts: the game's normal play mode has "Stop" in its name too.
- A popup of the map the tour does not know, such as the army's management or an incident.
- A screen that does not open within 10 seconds, that does not close within 10, or a map that does not come back.
- A screen that goes away by itself, or another one in its place, while the tour walks it.
- A close that cannot be made.

## What is a finding

A finding is a warning in the log, "Tour:" and what was found. The tour goes on, and the run fails.

- A screen that opened, on which the mod narrates nothing.
- A screen without rows.
- A row without text.
- A cursor that does not move.
- A screen with more than 1000 rows. The first 1000 are walked.
- An element of the map's bar that no stop names, or a stop whose element the bar does not have.

## Reading its log

The log lies in the check start's own folder; `docs/BUILDING.md` says where.

- "Unattended tour asked for at start": the mod saw the variable.
- "Tour: the belt is on.": the belt.
- "Tour: the map is up and its time stands; 9 screens to visit."
- "Tour: <the stop> opened, '<the mod's name for the screen>', <n> rows." Every row it walked follows as a "Spoke" line, as a player would hear it.
- "Tour: <the stop> skipped: the game does not open it now.", then the game's own reason.
- "Tour: <the stop> closed."
- "Tour done: <n> screens walked, <m> rows; none skipped. Findings: <f>." Where a stop was skipped, "skipped:" names it.

## The rules it keeps

The eight rules of the research, as built:

1. It asks for no save. It presses none of the game's keys, and activates no row.
2. Time stands. From the map on, it reads the campaign's time at every frame, and stops on anything but stopped.
3. The belt: two Harmony prefixes, put on in a tour only, in `src/BannerlordAccess/Hooks/HarmonyPatches/TourSaveBelt.cs`. One refuses the game's only Save method, one the deletion of a save. Each refusal is an error in the log, and the tour stops on it.
4. The braces: `tools/game-files.ps1`. A save that changed in its size, its time or its checksum fails the run, and so does a save that is new or gone, and a settings file that is new, gone, or changed in its content. A settings file whose time alone changed passes. It prints kinds and counts, and the names of the game's settings files, never the name of a save. In its snapshot a save stands under a mask.
5. It walks rows and activates none. A screen is closed the way Escape closes it, never the way "Done" does.
6. It stops at whatever it does not know, as listed above.
7. It ends through the game's window, never by force.
8. Its log goes into the check start's own folder. The owner's two logs stay as they are.

## What the game does

Read from the game's code, v1.5.7.

### Continuing a save from the command line

- The game knows the word `/continuegame`. With it, the sandbox loads the latest save as soon as the main menu is reached, by the same way as the menu's "Continue Campaign".
- Which save is the latest stands in the game's settings file. That name is written when a save is over, and when a save is deleted on the save screen. A load does not write it.
- A load can write the settings file all the same, read in round 139. The game keeps three marks there of a campaign that reached a kingdom, as its ruler, as a vassal or as a mercenary. When the loaded campaign's clan stands so and its mark is not set yet, the load sets it and writes the file. The braces then count a change of content, and the run fails.
- Read again in round 131: the belt refuses both of those, so a tour cannot change which save is the latest.
- Before it loads, the game holds the save's modules against the running ones. Where one that is not the game's own differs, it asks first whether to load with different modules. A save it refuses gets an error with one button.

### Who writes a save

Every save of a campaign passes one queue, in the campaign's save handler, and from there one method of the game's save class. What puts a save into the queue:

- The quick save: the map's own key, and the rows "Save" and "Save And Exit" of the escape menu.
- The save screen's "Save As".
- The autosave by time. It is asked for only while the campaign's time runs, on the map, outside a conversation, once the interval of the game's settings has passed since the last one. Here too only the mode named "Stop" counts as standing. A campaign whose time stands is never saved by it.
- Three of the campaign's behaviors ask for an autosave earlier, after three quarters of the interval: the town visit, the encounter menu and the hostile action in a village. This early one does not look at the time at all.
- The encounter menu asks for it whenever its init runs, and the game runs a menu's init again each time the map comes back on top, as after each of a tour's screens. So a save that stands in that menu can ask with no click, once three quarters of the interval have passed. The interval counts from the load, in real minutes.
- One more call forces an autosave whatever the time. No library or program in the game's folder calls it: searched in round 139.
- In ironman mode every save goes to that campaign's one slot, named "Ironman" with the campaign's id. The campaign also asks for a save when the game is over, and the game is over only when the player's own hero dies with no heir.

### How the game ends

- At its orderly end the game finalizes. A campaign that is loaded is taken down there, with no save.
- The same method then writes the game's settings file, at every end.
- Among the calls the engine makes into the game's main class, none is for a window that is asked to close. So a close cannot put a save into the queue. And a save that only stands in the queue is never written: the queue is worked off while the map's state ticks.

### Time after a load

- The campaign's time control is not kept in a save: its field carries no save mark, and the first of its values is the stopped one. So a campaign that was just loaded stands still until something sets its time going.
- Read in round 139: a load ends by setting the time to Stop, as the map's last step of it.
- Not read: whether a wait menu that the save stood in sets the time going again on its tick. The trial did not show it either way.

### An ironman campaign

Read in round 139, along the tour's way.

- The load is the same in both modes: no step of it reads the mode, and none writes a save. The mode arrives with the save.
- The map's escape menu closes "Save As", "Load" and "Exit to Main Menu" with the game's ironman reason. "Save" and "Save And Exit" stay open.
- Nothing on the way out reads the mode. A close through the window takes the campaign down with no save, as in the other mode.
- The belt stands on the one way a save is written and the one way it is deleted, in both modes. A save it refuses never ends: it stays in the queue, and while one stands there the map does nothing but that save's step. The game shows nothing, and writes nothing.
- A write past the belt would replace the campaign's only save. The braces keep no copy: they hold each save's size, time and checksum.
- As built, a tour on an ironman save loads it, reaches the map, and stops there, before its first screen. By the code, that run changes no save.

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

### The first tour

Round 131, with the build from d658073, on the owner's word at that time. Every save and the game's settings were copied aside first, and each copy was held against its original.

- The game showed the main menu, went on toward the latest save, and asked "Module Mismatch": the version of Bannerlord.Harmony differed. The saves name v2.4.2.227. The Workshop had updated Harmony after the last save, and the check start had copied v2.4.3.249 from there into the game's Modules folder, as it keeps the game's copy current.
- The tour answered nothing. It wrote its error line and stopped, and the check start closed the game through its window; the game closed by itself.
- No save changed, and no settings file in its content. The log has 37 lines: the stop is its one error, and nothing private.
- The check start's report prints the stop line twice: once among the errors, once among the tour's lines.

### Steam

- Around one check start, Steam wrote its local list for the game anew: the list's time changed, and its content stayed the same to the byte.
- So Steam takes notice of a game that is started from its executable, and with no save changed it has nothing new. When in the run Steam writes was not measured.

## What the owner decided

- Decided in round 129, and in `docs/DECISIONS.md`: the first trial was allowed, once, on the latest save, with a copy of every save made first. Nothing was to be built into the mod by that word.
- Decided at the end of round 129: the tour is to be built, as a switch of the check start. Every run that loads a save waits for the owner's word at that time.
- Decided in round 131: a tour speaks nothing, and every line goes into its log. The first tour walks each screen's rows as they stand when it opens; tabs come in a later round.
- Decided in round 131, after the first tour stopped: the tour answers no question, the game's question about a module's version included. It waits for a save that names the versions the game loads.
- Decided in round 140: the tour waits for now, with no full run. Whether it may walk an Ironman save, Q71, waits with it.

## What is open

- No tour has walked a screen yet: the first stopped before the map.
- One run on one save is one run. The braces stay in every tour, however often it went well.
- A save made with another version of a module than the running one: tried in round 131. The game asks "Module Mismatch", and the tour stops there. Each update of Harmony in the Workshop does this, until a save names the new version.
- An ironman campaign was read in round 139, not tried, and a tour stops on one at the map. Whether a tour may walk one waits for the owner's word, Q71 in `docs/OPEN-QUESTIONS.md`: there a write past the belt would replace the campaign's only save.
- Not read in round 139: the order of the native engine's calls on a close, of which only its texts were searched; whether the owner's save stands in the encounter menu, or would set a mark of the settings file, which only reading the save or the file would tell; and the Workshop's folder of modules.
- Not checked in the running game: that nothing passes the belt's patch on a save. A method with a try and a finally, as that one is, is not inlined by the .NET Framework's compiler.
- Whether time stands by itself after every load. The tour does not rely on it: it reads the time.
- The tabs of a screen, and the places a tour does not reach yet.
