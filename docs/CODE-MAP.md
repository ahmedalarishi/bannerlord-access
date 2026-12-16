# Code map

Where to look first, for a developer or an AI agent opening this repository cold: the one idea, the folders in a line each, how a screen is added, and a list that leads from a symptom to a file.

It holds no list of files. Every source file says what it is, in the comment above the type it is named after, and `python tools/dev/list-files.py <folder>` prints a folder's files with those comments. That list is always true, because it is made from the files. The screen families are found the same way: each `KnownScreens.<Family>.cs` names its screens in that comment.

Types that are named below without a folder: `ScreenDescriptor`, `NarrationCoordinator`, `ListNavigator`, `ListSource`, `PanelRow` and `MissionNavigator` are in `Narration`, each in the file of its name. `NavTarget` and `NavPlayerState` are in `Abstractions/IMissionNavTargetSource.cs`.

The player manual is `PLAYING.md`. How the sound engine is put together is `docs/SOUND-ENGINE.md`. What the game itself does with each key is `docs/KEYS.md`. Building, testing, deploying and releasing are in `docs/BUILDING.md`. The project's history is under `docs/history`.

## The one idea

Bannerlord's UI is MVVM. Two Harmony patches on `GauntletLayer.LoadMovie` and `ReleaseMovie` see every view model the game binds to a screen. A registry maps a view model's type name to a `ScreenDescriptor`, a declarative description of how that screen speaks. The coordinator keeps a stack of live screens and turns key presses into announcements. Everything reads the game live through reflection; nothing is cached.

## The folders, in a line each

All under `src/BannerlordAccess` unless the line says otherwise.

- `Narration`: the engine (descriptors, the registry, the navigators, the coordinator, reflection) and the screen catalog, one `KnownScreens.<Family>.cs` for each family of screens. Start here.
- `Services`: the speech pipeline, the settings, the catalog of the mod's keys, and the pure builders that turn game facts into sentences.
- `Input`: the key tables, which say what each action of the catalog does. All of them run under the tests.
- `Audio`: the sound engine.
- `Abstractions`, with `Abstractions/Adapters`: the seams over the game. A seam is an interface, its adapter over the game, and a fake in the tests.
- `Hooks`: what needs the running game: the Harmony patches and the mission behavior, `Hooks/AccessMissionBehavior.cs`. The behavior hands each job of a scene to a part of its own beside it, each in a file whose name begins with "Scene"; the words those parts speak come from builders under `Services`. [135]
- `src/BannerlordAccess.Setup`: the player's setup program. Its pure core is tested.
- `tools`: the scripts; `tools/PrivacyScan` is the privacy scan's program, `tools/dev` holds developer scripts.
- `tests/BannerlordAccess.Tests`: the offline tests, in folders that mirror the source. Its `Fakes` folder holds the shared fakes.

The folders stand in one order, and a folder uses only the folders before it: `Abstractions`, `Services`, `Audio`, `Narration`, then `Abstractions/Adapters` beside `Input`, then `Hooks`, and the start last. So no two folders use each other, and nothing pure reaches the code that needs the running game. `tests/BannerlordAccess.Tests/Repository/FoldersInOrderTests.cs` holds every use to it. Its list of the uses that wait for a seam, each with its reason, is empty since round 142. [132, 142]

The start is two files beside the folders. `ModRoot.cs` builds every part of the mod from seams and runs under the tests: the frame, the settings and what follows a change of one, the screens of the mod's own. `SubModule.cs` makes the game's side, hands it in, and opens the patches' one way in, `Hooks/HarmonyPatches/PatchContext.cs`. A patch reads its parts there and nowhere else. [132]

## How to add a screen

1. Find the view model's type and its movie name in the game log: an unregistered screen logs `No descriptor for <type> (movie '<name>')`.
2. Decompile the view model and verify every property and method name you plan to use. Then open the screen's prefab (`Modules\<module>\GUI\Prefabs\<movie>.xml`) and check what it really shows: a view model says what could be on screen, the prefab says what is. The chat view model has a text being typed; the single-player prefab has no text field.
3. Add a `registry.Register("<type full name>", new ScreenDescriptor("<spoken name>") { ... })` to the family file it belongs to. Prefer the declarative options; `ScreenDescriptor.cs` documents each one where it is declared. Write a `Create...Source` with `PanelRow` rows only for a shape the factory cannot express, and a `CustomGridSource` only for a surface that really has two dimensions.
4. Add a test for any composition logic, then raise the count in `KnownScreensCatalogTests`. Two guards run on every build: the registry refuses a half-configured descriptor (`ScreenDescriptor.Validate` says what is wrong), and `KnownScreensContractTests` checks every declared name against the game's reference assemblies. A name read inside a hand-built source is checked through its tests, which run it over fakes that `FakeContractTests` holds to the game's types.
5. Say in the comment above the family file's class that the screen is there, and describe its keys and behavior in `PLAYING.md`.

## Where to look for

### Keys

- Which key does what: the catalog, `Services/KeyActions.cs`, with a class for each place: `Services/AnywhereActions.cs`, `Services/ScreenActions.cs`, `Services/SmithyActions.cs`, `Services/MapActions.cs`, `Services/SceneActions.cs`, `Services/QuizActions.cs`. Why a key is what it is stands above its entry. The manual's key reference is held to it by `tests/BannerlordAccess.Tests/Repository/KeyReferenceTests.cs`. [146]
- Two actions on one key, told apart by Shift or Ctrl: `Services/KeyBindings.cs` works out which one a press is for, and `Services/KeyReader.cs` asks the keyboard. The word a key is said with: `Services/KeyNames.cs`. [146]
- What G says on the map: `Narration/MapTravelNavigator.cs`. Whether the game meets the target at once, also while time is paused, is `Services/EncounterRule.cs`, asked by `Abstractions/Adapters/MapTravelAdapter.cs`.
- A key that does nothing or the wrong thing: its entry in the catalog first, then its table. `Input/NavigationHotkeys.cs` for screens (write the failing gesture in `NavigationHotkeysTests` first); `Input/SceneHotkeys.cs` for scenes (the failing gesture first in `SceneHotkeysTests`) and `Input/CombatHotkeys.cs` for the fight's keys; `Input/MapTravelHotkeys.cs`, `Input/MapStatusHotkeys.cs` and `Input/MapLookupHotkeys.cs` for the map.
- A key of the mod's that also does something in the game a moment later: the game reads some keys when they come up. The mod's Enter therefore acts at key-up, on what it went down on (`NarrationCoordinator.NoteEnterPressed` and `NoteEnterReleased`). Do the same for any new key whose action closes a screen.
- A button that is pressed from any row, with Shift plus Enter: mark its row with `RowMarks.MainAction`. Where plain Enter presses it too: `ScreenDescriptor.EnterPressesMainRow`. The numbers F1 reads on a screen: `ScreenDescriptor.ScreenSummary`.
- A key press that does nothing on a row, silently: give the source an `activationRefusalAt` that says why: "No action here." where the sighted screen has no button, the game's own reason where it disables one. A row marked as a heading says the first by itself.

### What a screen says

- Something spoken twice or cut off: `Services/NarrationScheduler.cs` and the priority at the call site. A hint that repeats on every screen change: `ScreenDescriptor.OverlayQuietOnRepeat`. A title repeated on every change of content: `ScreenDescriptor.ScreenNameSpeech`. A hint spoken for a screen the game has not filled yet: `ScreenDescriptor.IntroductionWaitsForContent`.
- The name of the screen beneath, once the one in front has closed: it is owed from the release and said at the next frame, unless something has introduced itself since (`SayTheWayBack` in `Narration/NarrationCoordinator.cs`). The game replaces an encyclopedia page in one go, and said at once the name would be heard between two pages. [147]
- A screen that stays silent after it opens: the stack rules in `NarrationCoordinator.OnMovieLoaded`, then the family file's registration. Silent while another screen keeps the keys: `ScreenDescriptor.YieldsToHigherPriority`, which only the game menu sets.
- A screen with no spoken name of its own: `ScreenNameSpeech.Never`. A screen that comes back into charge without any event is announced by `NarrationCoordinator.Tick` (`AnnounceScreenBackInCharge`).
- An embedded popup that closes without saying what happened: `PopupConfirmedAnnouncement` and `PopupCanceledAnnouncement` on its descriptor, and `popupOutcome` on the `PanelRow` that opens it. The clan's role rows are the example.
- A view model the game loads once and that owns the keyboard for a while (the event log): an overlay with `ScreenDescriptor.OverlaySession`. One that only says something when a flag changes (the loading screen): a plain overlay with a composer. One whose lines the game sets one after another inside one frame (the practice fight's panel): `ScreenDescriptor.OverlaySpeaksOncePerFrame`, and `Services/PanelLinesWatch.cs` tells which lines changed.
- A message-log line that a screen already says in its own words: `ScreenDescriptor.MutedMessageTextIds`.
- The smithy says or does something wrong: `Narration/SmithyScreen.cs` has the tabs, the smith, the materials and the big button, and its other parts the Forge tab, the Smelt and Refine tabs and the four windows; the finished weapon is `Narration/SmithyResult.cs`, and `Narration/KnownScreens.Smithy.cs` registers them. What a change says is `Services/WeaponDesignLine.cs`. The patch that keeps the game's Enter from forging is `Hooks/HarmonyPatches/SmithyEnterPatch.cs`.
- What the smithy's Period says on a piece or a weapon, and its dialog for a weapon's name, come through the seam `Abstractions/ISmithyGame.cs`, read by `Abstractions/Adapters/SmithyGameAdapter.cs`.
- The trade or the barter says something wrong: their lists are `Narration/TradeList.cs` and `Narration/BarterList.cs`, a small function for each section, registered in `Narration/KnownScreens.Trade.cs`. What Period says on a trade item comes through the seam `Abstractions/IItemPopup.cs`, read by `Abstractions/Adapters/ItemPopupAdapter.cs` and joined by `Services/TradeWords.cs`.
- The board game says something wrong: `Narration/BoardGameNarration.cs` has the squares, Space on a square, Period and the controls behind Slash, a small function for each section, and `Narration/KnownScreens.Missions.cs` registers it. Its words are `Services/BoardGameComposer.cs`. The board and its moves come through the seam `Abstractions/IBoardGame.cs`, read by `Abstractions/Adapters/BoardGameAdapter.cs`; its tests run that adapter over a board of plain objects.
- A hand-built screen that has grown into a class of its own: derive it from `Narration/ScreenRows.cs`, as the smithy and the trade do.
- A popup whose flag goes up before its content is there: `PopupOpensOnChangeOf`. What to say as a popup closes: `PopupClosedText`, and the row the cursor leaves the main row for: `PopupClosedRow`. A popup's list that needs the screen under it: `PopupListSource`. What came of a question of the game's, told after it: `whatHappened` on `PanelRow.ToSource`.
- A game label joined with a value ("Culture:: Khuzait"): `Services/LabelValue.cs`, never a join written by hand.
- A word of the mod's own in the game's language: a text of the mod's, its id and its English, in a catalog such as `Services/RowWords.cs`, said through `Services/Words.cs`. The rules are `Services/Translator.cs`, the game's engine is behind `Abstractions/ITextLanguage.cs`, and the files lie under `_Module/ModuleData/Languages`. `docs/TRANSLATION.md` has the design and the check against the game's engine.
- A screen of the mod's own, with no view model of the game behind it: any object can be a screen. Register a descriptor under the object's own type name in `ModRoot.cs`, right after `KnownScreens.RegisterAll`; put it on the stack with the coordinator's `OnMovieLoaded` and take it off with `OnMovieReleased`. The game's own keys keep working under such a screen. So one that opens everywhere takes the keyboard first, through `Abstractions/IModalHost.cs` (the options screen), and the hearing quiz opens at the main menu only.

### Lists and rows

- The words a row adds after its own, its place, "disabled" with the game's reason, "heading", "submenu", "selected": `Services/RowWords.cs`, never glued by hand. A guard holds that.
- The short words a row says beside the game's, "locked", "unlocked" and "you", and the names in place of one the game does not give, "Category", "Unknown" and "Unnamed": `Services/ShortWords.cs`, never glued by hand. A person the game names alike, such as a trainer of the tutorial: `Services/PersonNames.cs`. The same guard holds both.
- More names where the game gives none, "Unnamed item", "Unnamed option", "Character" and the kingdom screen's five tabs: `Services/FallbackNames.cs`. A state a screen shows by its look alone, a perk's, a share's lock and a locked troop's: `Services/StateWords.cs`. The same guard holds these, and the scene's "you" comes from `Services/ShortWords.cs`.
- The words that say what a value of the game's is, "Selected:" before what the game holds as chosen and "you have" before the player's own count: `Services/LabelWords.cs`. The same guard holds it.
- A heading the H key should stop at, or a row that should say "submenu": the row's marks (`Narration/RowMarks.cs`), set with `PanelRow.Heading`, `marks:` or `.Marked(...)`. `ListNavigator` says the word and does the stepping. H stays silent on a screen without headings, because it is also a typed letter.
- A screen with tabs: how Tab and Shift plus Tab turn them is `TabNextMethod` with `TabPreviousMethod`, or `TabSwitch`; what a turn says is `TabAnnounce`, in the words of `Narration/TabWords.cs`. The list begins with the tab row, and the cursor stands there after a turn. `Narration/NarrationCoordinator.Tabs.cs` does it.
- A screen whose tabs the game's own keys turn too, Q and E: `TabChangeProperty` names the property whose change tells it, also one of a part of the screen that `ChildViewModelProperties` names. The new tab is then said, whatever turned it. The game's options screen has its own such property, named in `TabbedOptionsDescriptor`.
- A cursor that stands on another row after Space: give every row of that list its identity, with `identity:` on `PanelRow` or `identities` beside a source's other parts. The cursor then follows its row, and where the row is gone it stays in the gap between its neighbours. `Narration/ListNavigator.cs` does it. [147]
- A list with a second level, where Right opens a row's details and Left comes back: `AdjustRebuildsList`, and `PanelRow.ToSource` with `focusIndexAfterRebuild`. A row's `Focus` selects it in the game as the cursor lands on it. The clan screen is the full example.
- A second level that Space opens, such as a popup in the list's place: `ActivateRebuildsList` beside `AdjustRebuildsList`. Something of the game's held open while it shows, let go once the focus leaves the list: `leave` on `PanelRow.ToSource`. The settlement panel's party popup is the example.
- A long row whose disabled reason gets lost at its end: `detailsAt` (`ListSource.DetailsAt`). The clan's card popup is the example.

### Scenes: people, things and the F key

- What the player hears when looking at something, and in the Apostrophe and Semicolon list: the game's own prompt, read by `Abstractions/Adapters/FocusPromptReader.cs` and worded by `Services/FocusPromptComposer.cs`. Seats and doors are named by `Abstractions/Adapters/SceneObjectIdentity.cs`; ", busy" follows `Services/TalkRule.cs`.
- What the F key acts on: `Narration/NearbyInteractableRing.cs` decides for both lists (`TakeForInteractKey`); `Abstractions/Adapters/NearbyInteractableSource.cs` gathers the nearby list with the game's own gates; `Hooks/HarmonyPatches/InteractionFocusPatches.cs` hands the choice to the game's F.
- What a person at a spot is doing ("tending the bar", "talking with Townswoman", "sitting on a log"): the word table and its rules are `Services/AnimationActivityWords.cs`; `Services/AgentActivityWords.cs` puts the status together; `Abstractions/Adapters/AgentStatusReader.cs` reads the animation, the spot, the partners and the seat. An animation without words reads "busy" and is logged once: add its words from that line, with a test.
- Someone under the wrong heading in the bracket list, or someone listed who should not be: `Abstractions/Adapters/CharacterNavTargetSource.cs` reads the engine's enemy test, the person's team and its side and the player's, afresh on every call; `PersonRelationRule` in `Services/PersonRelation.cs` turns them into hostile, friendly or neutral. Who is left out, an arena's spectators, is `Services/ListedPeople.cs`. The order of the categories is `MissionNavigator.CategoryRank`.
- "Reached" said while the game still refuses to act: give the target the game's own verdict (`NavTarget.InReach`), and where the place to stand is not the thing itself, a point to face (`NavTarget.FacePoint`). `Abstractions/Adapters/MountNavTargetSource.cs` is the example.
- Two seats, doors or items taken for one another, or a bracket press that goes nowhere: a thing's identity is the game's own number for it, made by `Services/SceneObjectId.cs`. A person's or an animal's is written, and read back, by `Services/AgentId.cs`.
- The way M shows runs too close to something, or no way is found: the path is `Abstractions/Adapters/ScenePathSource.cs`, asked for as if a body had no width. The log's "Way to" lines set it against the way for the player's own width, and say for a way that was not found which of the game's answers left none and where its two faces lie; `Services/PathWidthNote.cs` writes them, from the answer in `Abstractions/IMissionPathSource.cs`.
- What a direction is counted from: the heading in `NavPlayerState` (`HeadingX`, `HeadingY`). On foot it is the look; on a horse it is the horse's own direction. The look (`FacingX`, `FacingY`) is what Comma turns and what the aim readout is about.
- What X and U say about a weapon's mode: `Services/WeaponModeNotice.cs`. What R says: `Services/CameraViewWords.cs`. How far and how fast Left and Right turn the player: `Services/ArrowTurn.cs`. Starting in first person: `Services/FirstPersonStart.cs`.
- A scene that is there for one talk only, as from the clan screen: `Services/TalkScene.cs` tells it by the game's own behavior that runs such a talk. The hint of a scene's keys and the start in first person pass it over. [147]
- The path key on horseback: the decision is `Services/MountSteering.cs`; the game-facing half is `Hooks/RiderSteering.cs`, which holds the rider's turn key from the input postfix in `Hooks/HarmonyPatches/CombatInputPatches.cs`.
- The battle order panel on Backspace: the words are `Services/OrderPanelWords.cs`, when they are owed `Services/OrderPanelWatch.cs`, the game-facing reader `Hooks/OrderPanelNarrator.cs`. The troop transfer popup is an overlay session in `Narration/KnownScreens.Missions.cs`.
- The log's "Scene mode:" lines, the game's own mark of a scene: what a line says is `Services/SceneModeLine.cs`; the read of the mode, at a scene's start and whenever the game says it changed, is `Hooks/SceneMode.cs`. Nothing follows the mode yet: `docs/INPUT-SYSTEM.md`, stage five.

### Sound

- No sound, or a sound in the wrong place: the log line "Sound output:" says how the device renders and what its opening took, and `OpenALSoft.log` is the library's own account. That file lies in the game's folder, under `Modules\BannerlordAccess\Logs`, and not beside the mod's log. Places go to the device as meters to the right, up and ahead of the listener, in `Abstractions/Adapters/OpenAlDevice.cs`; `OpenAlRenderingTests` and `OpenAlDirectionTests` measure where a sound lands.
- A cue that says the wrong thing about a place: the rules are `Audio/Placement.cs`, the numbers `Audio/CueCoding.cs`. How a cue sounds is its recipe in `Audio/CueSounds.cs`. To hear a change, run `tools/render-auditions.ps1`.
- The path beacon on Ctrl plus M is silent or wrong: what it sounds and when is `Audio/PathBeacon.cs`; where the path leads is `MissionNavigator.TryReadCourse`; which target it leads to is the tracked one (`ToggleTracking`); the game-facing frame is `TickBeacon` in `Hooks/SceneSounds.cs`.
- The sweep on Slash plays the wrong things, or nothing: what and when is `Audio/SurroundSweep.cs`; the order and the line are `Audio/SweepPlan.cs`; the kinds it tells apart, with their words and default sounds, are `Audio/SweepKind.cs`; which things is `MissionNavigator.TryReadSurroundings` and `TryReadThing`; the game-facing frame is `TickSweep` in `Hooks/SceneSounds.cs`.
- Pulses sound for the wrong people, or not at all: the system, its switches and its lines for the log are `Audio/Pulses.cs`; who sounds is `Audio/PulseChoice.cs`; when each one sounds is `Audio/PulseBeat.cs`. The two rules of choice it shares with the sweep are `Audio/ThingChoice.cs`.
- Pulses at the wrong pace: who keeps the calm pace, and how long it is, is `Audio/PulsePace.cs`. The number that is worked out from who someone is, for their first beat, is `Audio/IdentityShare.cs`. The row for the calm pace is `ModOptions.PulsesCalmPace`.
- Pulses that read the scene wrongly: it is read as bare places by `MissionNavigator.TryReadSpots` and `TryFindSpots`, through the seams in `Abstractions/IMissionNavTargetSource.cs`; the game-facing frame is `TickPulses` in `Hooks/SceneSounds.cs`. The rows are `ModOptions.Pulses` and `ModOptions.PulseKinds`.
- A sound system that stays silent, or that waits for good: how it waits for the sound output is `Audio/OutputWait.cs`. Which cues are its own, their making away from the game's thread, and whether they are there, is `Audio/CueSupply.cs`. The beacon, the sweep and pulses have both; the hearing quiz has the wait. The options screen's sound preview asks for the output itself, in `Narration/ModOptionsScreen.cs`.
- Two of the mod's sounds at once, or one silenced for too long: `Audio/SoundDirector.cs`. Its rules are written at its top.
- Which rendering the sounds get: the option `SoundRendering`, through `Audio/SoundRendering.cs`, read once where `ModRoot.cs` asks for the sound device, which the start makes.
- The hearing quiz says something wrong about a round: the counting is `Audio/QuizScore.cs`, the session `Narration/HearingQuiz.cs`.
- "Entry point not found" from the sound library: only a function that the library file offers by name may be bound by name (`NativeLibraryTests` checks it); newer ones are fetched through `alGetProcAddress`.

### Options and settings

- A behavior the player can switch: one entry in the table `Narration/ModOptions.cs`, which names its tab and, on a tab that has headings, its heading. The options screen shows it, `Services/SettingsStore.cs` hands it out and tells of a change, and `ModRoot.OnSettingChanged` is where a piece of the mod takes a new value while the game runs. The achievements switch is not in the table: it belongs to the setup program and lives in `Services/ModSettings.cs` alone.
- The options screen on Ctrl plus F11 says or does something wrong: its tabs, rows and lines are `Narration/ModOptionsScreen.cs`, its keys `Input/ModOptionsHotkeys.cs`. The keyboard and the pause are the modal host seam: `Hooks/GameModalHost.cs` in the game, `FakeModalHost` in the tests.

### Tools, releases, updates

- Anything private in a file, a commit or a built program: `tools/privacy-scan.ps1`, described in `docs/BUILDING.md`. A new kind of private thing is one rule in `tools/PrivacyScan/Core/RuleCatalog.cs`, with a planted sample in its tests and its shortest finding in `RuleLengthTests`.
- A push refused before it was sent: `tools/hooks/pre-push` ran the scan over what the push would send, and the scan said what it found.
- A library added to what a release carries, or taken out of it: `libs/<name>/x64` is what the deploy and package scripts copy; `THIRD-PARTY-NOTICES.md` names each file there with its license; `BundledLibrariesTests` fails when the two disagree.
- A field report: the mod's log under Documents, in the game's folder there, under `BannerlordAccess\Logs`. `Services/LogFolder.cs` is the rule for its place, `Abstractions/Adapters/PlayerFiles.cs` asks the game where the player's files are, and `Services/FileLogSink.cs` writes it. Every spoken line and every activation is in it. Its line "Build:" is made by `Services/BuildName.cs`, "Runtime:" by `Services/RuntimeLine.cs`.
- What a log must not name: `Services/PrivateFolders.cs` writes a folder of the user's own by a short name, for every line of the log's file and of the setup program's log. A sound device's name is taken out of the sound library's words in `Audio/LibraryLog.cs`. The check from outside is `tools/log-privacy.ps1`, and the check start runs it.
- How fast the mod was: a "Slow key press:" line is `Services/KeyPressCost.cs`, measured in `Hooks/KeyPressTiming.cs`. What the log and the speech took of it, a "Slow log line:" and the count that closes a session's log are `Services/OutputCost.cs`. What each step of the sound output's opening took is `Services/StepTimes.cs`, read in `Abstractions/Adapters/OpenAlDevice.cs`.
- The setup program refuses or doubts a download: `src/BannerlordAccess.Setup/Core/DownloadCheck.cs`, with the checksums the release feed carries.
- A game update: `docs/BUILDING.md`, "After a game update".
- The unattended tour: `Services/TourCourse.cs` is its course, pure and tested, and `Services/TourStops.cs` names the screens it visits. `Abstractions/Adapters/TourGameAdapter.cs` reads the game for it, `Hooks/HarmonyPatches/TourSaveBelt.cs` refuses a save while it runs, and `Services/SilentSpeechProvider.cs` stands in for the screen reader. `tools/game-files.ps1` holds the game's files against a snapshot. `docs/UNATTENDED-TOUR.md` says what it does.
