## Round 110: the mod's own options screen on Shift plus F11, settings that change while the game runs, the beacon's sounds as options, an option to start in first person, and three answers (Backspace in battles, Shift plus Backspace, the "ten minute test") (2026-11-28, 2,150 tests, deployed; the options screen on the map and in a scene, the sound options and the first-person start await the user in the game)

The user's notes on round 109: answers on the two sound files, and ten numbered items: five confirmations, three questions, and two go-aheads. The go-aheads: the options screen, done with care and with an assessment of whether it harms anything; and an option to start in first person, if the game has none, left off. Their session on the round-109 build was read from the log.

Six commits: the options table with the settings store, the beacon's chosen sounds, the first-person rule, the options screen, its game side, this record.

### 1. Round 109 in the field

The session (on the round-109 build), log-read: zero errors, one warning.

- **Confirmed by the user**: Equals tracks; choosing a target no longer moves the beacon; a tracked target stays tracked while the brackets browse other lists and categories; R says the view; the tick in place of the ping for off course works, and may take some getting used to. The two sound files: on course against off course can be told.
- **Confirmed by the log**: nine trackings and four stops; Shift plus Equals with nothing tracked ("Nothing is tracked."); R six times, each press naming the view; on a horse the spoken line and the beacon agree (both 169 degrees, behind).
- **The one warning**: the sound output took 11 seconds to open at the first scene, where the beacon was on from the settings. "The sound output is still opening." was spoken, nothing was held, and the beacon sounded once the output was there. Earlier openings in the logs took 0.4 to 0.9 seconds. An antivirus can hold a file, so that is the first thing to look at. A watch item.
- **A course read after round 109's lazy status**: 0.13 to 0.27 ms in the tavern, where it was 0.37 to 0.69. Reading nobody's status saves about a quarter of a millisecond a read. On the route across the town it is 3.0 to 3.7 ms as before, the longest single read 14.9 ms: the route is what costs.

### 2. The options screen: what it is

- **Shift plus F11**, anywhere: "Bannerlord Access options", then its keys. The same keys, Escape, or its last row close it: "Options closed."
- Rows under four section headings, which H steps between:
  - Sound: the path beacon's switch; its on course, off course and behind sound.
  - Scenes: start in first person; the fleet key message in scenes.
  - Speech: board game repeats moves.
  - Diagnostics: the attack timing log.
- Space switches. Left and Right choose: on a switch Right is on and Left is off; a sound choice goes around and is heard. Period explains the row, with its default and with when a change takes hold.
- A change holds at once, is spoken ("Off course sound: ping."), and is saved at once. One that takes hold later says so ("It takes effect in the next scene."), and one that could not be saved says so too.
- Not on it: the Steam achievements switch. The setup program asks about it with its warning.

### 3. What could go wrong, and what stands against it

The assessment the user asked for. Each entry is a risk, its guard, and how the guard is proven.

- **A screen of the mod over a game that still listens.** Every key would act twice; it is why the hearing quiz opens at the main menu only. Guard: the screen takes the keyboard first and does not open without it. Proven: offline through a seam, and in the game at the main menu by an unattended check.
- **The game left without its keyboard.** Guard: the keyboard goes back on every way out: the screen's keys, its Close row, a screen that failed to show, a keyboard lost for good, a screen of the game's coming up, the mod unloading. Proven: a test for each, and the game check shows the game's layer with the keyboard again.
- **A key that closes the screen landing in the game.** The game reads Escape as the key comes up (round 96's release leak, found there for Enter). Guard: Shift plus F11, Escape and the Close row all close as the key comes up, and only a press that went down on the open screen counts. Proven: tests through the real key tables.
- **Two screens at once, one of them the game's, with the mod holding the keys.** On the campaign map the game opens its pause menu by itself when its window loses focus (`MapScreen.OnFocusChangeOnGameWindow`). In a scene it does not while the mod's pause holds: `MissionGauntletSingleplayerEscapeMenu` asks `ActiveStateDisabledByUser` first. Guard: when a screen of the game's comes up over it, the options screen closes, leaves the keys to that screen, and says so without cutting it off. Proven: offline.
- **A dialog of the game.** Its layer is above the mod's (order 19300 against 19000), so a dialog can always come up and take the keys. While one is up the options do not open; under one, neither closing key acts.
- **The pause.** A running game is paused the way the game's pausing dialogs do it (`RegisterActiveStateDisableRequest` and `MBCommon.PauseGameEngine`), unless it is paused already, and only the mod's own pause is undone. The engine's pause is not counted, so a dialog that closes over the open screen unpauses for everyone; the mod then puts its pause back. Not reachable offline or at the main menu: the user's to test.
- **A load.** The pause would make the loading state idle. Guard: no opening while the game's loading screen is up. The first game check found it working: it asked a moment too early and was refused.
- **The settings file shared with the setup program.** Guard: the file is read afresh before every write, keys the mod does not know are kept, and a file that cannot be read is not written.
- **A slow sound output and several choices.** Guard: only the latest chosen sound is played once the output is there, and none after the screen has closed.
- **Cost while closed**: one key check a frame. No layer, no pause, nothing ticking.
- **Untouched**: saves, the campaign, achievements, other mods' layers. The mod's layer draws nothing and exists only while the screen is open.

### 4. The settings store

- `Services/ModOptions` is the table: key, section, label, explanation, choices, default, when a change takes hold, whether it is a sound to hear. The screen and the store both read it.
- `Services/SettingsStore` hands values out, writes a change at once, and tells listeners (`Changed`). A value is always one of its option's choices; anything else in the file reads as the default, logged once.
- **The file is the truth.** It is read afresh before every write and at every opening of the screen. What an edit by hand changed is taken up, and each changed option is announced, so the screen and the mod cannot disagree.
- **A change that could not be written** holds until the game closes. No later read takes it back, and it is written with the next change that can be.
- `SubModule.OnSettingChanged` is where a piece of the mod takes a new value while the game runs: the beacon's switch and sounds, the fleet line. The attack timing log and the first-person start are read as each scene begins. The board game's wording is still read where the screens are registered; the screen says "the next time the game starts".

### 5. The game side

- **How a layer gets the keys** (decompiled v1.5.7, `TaleWorlds.ScreenSystem`): one layer a frame has the keyboard, `ScreenManager.FocusedLayer`. The top screen's layers and the global layers take part. `TrySetFocus` lets a layer take the focus from one of a lower or equal order.
- `Hooks/GameModalHost`: a global layer of the mod's own, a bare `ScreenLayer` that answers the hit test and the focus test and draws nothing, at order 19000. It is added, marked a focus layer, given input restrictions and focused: the calls the game's `GauntletQueryManager` makes. It is removed on release.
- **Verified in the game** with `tools\smoke-start.ps1 -Options`: the keyboard went from the game's layer 'MainMenu' to the mod's layer and back; the screen attached and spoke; "Main menu" was said again after it closed; nothing was paused, since no game runs at the main menu; zero warnings; the game closed through its window.

### 6. The beacon's sounds as options (the user's item 10)

- `PathBeacon.UseSounds`: the cue for on course, off course and behind, each one of tick, ping and knock. They start as tick, tick and knock. A newly chosen sound is made off the game's thread, and the beacon is silent until it is there.
- `PathBeacon.SetOn`: the screen's switch, without the beacon's own words.
- Still to come on the screen, from the catalog: the beacon's volume, how wide "on course" is, a balance.

### 7. Starting in first person (the user's item 8)

- **The game has no such option.** Its whole list (`ManagedOptions.ManagedOptionsType`) was read; the nearest are the first person field of view and turning the camera with the horse. The view is a static flag that starts false at every launch.
- `Services/FirstPersonStart` (pure): one switch per session, at the start of the first scene, at a moment the game's own key would act: not in a battle's deployment, a cut scene or a conversation, and not while the camera is locked. After that the view is the player's.
- Off by default, as the user said. Switched on in the options, it takes hold as the next scene begins and says "First person view." there.

### 8. Backspace in battles (the user's item 1)

Their question: how is it used in battle orders, can the mod use it, does it already, and what difference does it make. Research; nothing built.

- **What it does** (`MissionOrderVM.ViewOrders`): it opens the order panel at its top level, and closes it on the second press without giving an order. Opening selects every formation if none is selected, refreshes the formation cards, and marks the order menu open. While it is open, jump, kick and the weapon keys are off, and with the game's "Slow Down on Order" option, which is on by default, time runs at a quarter speed.
- **Does the mod already use it**: in effect yes. F1 to F8 open the very same panel one level in, and the mod narrates from there. The formation readout ("Commanding: ...") also speaks when Backspace selects everyone.
- **What it would add**: the panel's formation cards, which the mod reads nowhere. Each card carries the formation's name, its number of troops, its morale, its ammunition, whether it has a captain, and its current order (`OrderTroopItemVM`). And a way to close the panel without an order.
- **Proposed, not built**: Backspace says "Orders open." and reads the cards, and "Orders closed." on the second press.

### 9. Shift plus Backspace (the user's item 7)

- The game's keys take no notice of Shift, Ctrl or Alt: `InputContext.IsGameKeyPressed` asks for the key alone. In a battle, Shift plus Backspace opens the order panel exactly as Backspace does, so a mod key there would act twice.
- Outside battles the game does nothing with it. It could be a tracking key in towns and taverns and nowhere else, which is worse than one key everywhere. Equals stays; the user called it fine.

### 10. The "ten minute test" (the user's item 3)

- It was the break-on-purpose run. After the tests pass, each new rule in the code is changed to something wrong, once, and its tests are run: they have to fail. A test that still passes was not testing that rule. It takes about ten minutes in the background because every change is a rebuild.
- This round: 44 rules broken. 42 were caught at once. Two were not, and both showed real gaps in the tests, which are closed (section 11).
- The other "ten minutes" in this record is the hearing quiz's sitting limit from the sound plan.

### 11. Verified, and not

- **Verified on this machine**: 2,150 tests; 44 rules broken on purpose, all caught once two test gaps were closed; each of the five code commits built and tested by itself (2,101, 2,109, 2,115, 2,150 and 2,150 tests); the unattended options check in the game (section 5).
- **The two gaps**: under a dialog, one test pressed both closing keys in a row, and they cancelled each other out: Escape closed the screen and Shift plus F11 opened it again. And a screen that failed to show had no test.
- **Not verified, the user's in the game**: the options screen on the campaign map and in a scene (the pause, no key reaching the game, everything carrying on after it closes); the sound choices by ear; the first-person start.

**Mod words this round (raised)**: "Bannerlord Access options", "Options closed.", the row labels and their explanations, "It takes effect in the next scene." and "the next time the game starts", "It could not be saved and holds until the game closes.", "Left and Right change it.", "The options cannot open while the game is loading.", "A dialog of the game has the keyboard. Close it first.", "Close the hearing quiz first."

**Defaults raised with the user**: every change saved at once, with no confirm step; the screen closing when the game brings up a screen of its own; the pause on the map and in scenes; the first-person switch saying "First person view."; the options and the hearing quiz not opening over each other.

**Tool lessons**:
- A test with two keys that undo each other proves nothing. Assert after each key, and count what the fake was asked to do.
- A check in the real game finds what no offline test can: the loading screen is still up when the main menu is first read.
- A break-on-purpose change must compile, and here a field left unread or unassigned is an error. Break the value, not the assignment.
- After a break-on-purpose run the last build is a broken one. Rebuild before believing any test run: round 107's lesson, met again.
- The engine's pause is not counted; the game's pause requests are. Before mirroring a pause, read who else pauses and how each undoes it. A first design here, leaving the pause "to whoever still holds the game", would have left the campaign map paused for good.

