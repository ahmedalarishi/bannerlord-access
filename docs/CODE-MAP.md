# Code map

Where things live, what each part is for, and where to look first. Written for a
developer or an AI agent opening this repository cold. Keep it short; keep it true.
The project's history and field verdicts are in `CLAUDE.md`; the player manual is
`PLAYING.md`.

## The one idea

Bannerlord's UI is MVVM. Two Harmony patches on `GauntletLayer.LoadMovie` and
`ReleaseMovie` see every ViewModel the game binds to a screen. A registry maps a
ViewModel type name to a `ScreenDescriptor`, a declarative description of how that
screen speaks. The coordinator keeps a stack of live screens and turns key presses
into announcements. Everything reads the game live through reflection; nothing is
cached.

## Folders

- `src/BannerlordAccess/Narration/` is the core. Start here.
  - `KnownScreens.cs` and `KnownScreens.*.cs`: the screen catalog, one partial file
    per screen family. Each file holds that family's registrations and the list
    sources they need. `KnownScreens.cs` itself only calls each family's `Register`.
  - `ScreenDescriptor.cs`: every option a registration can set, documented inline.
  - `NarrationCoordinator.cs` and `NarrationCoordinator.*.cs`: the root holds the
    context stack; `Navigation` the browsing and per-item gestures; `Activation`
    Enter, Space, digits and embedded popups; `Overlays` overlays and companions;
    `Changes` property-change routing and text echo; `Search` the encyclopedia
    search session; `Tabs` tab switching.
  - `ListNavigator.cs` and `ListSource.cs`: the cursor over a live list and the
    delegate contract a list must satisfy.
  - `GridNavigator.cs` and `GridSource.cs`: the same pair for two-dimensional
    surfaces (the board games): arrows move a cell cursor, Space and Enter act on
    the cell, Slash switches to the screen's control list and back.
  - `PanelRow.cs`: the delegate-row plumbing for hand-built lists.
  - `BoardGameNarration.cs`: the board games' grid and control list over
    `BoardGameAdapter`.
  - `ViewModelListSourceFactory.cs`: builds a list source from descriptor names alone.
  - `ReflectionAccess.cs`: every reflection read, write, and invoke, always logged.
  - `MissionNavigator.cs` and `MapTravelNavigator.cs`: target cycling in missions
    and on the campaign map.
- `src/BannerlordAccess/Hooks/`: the game-facing layer. `SubModule.cs` at the root
  wires everything; `AccessMissionBehavior.cs` is our presence inside every mission;
  `HarmonyPatches/` holds the two movie patches, the combat input patch, the
  opt-in achievement prefixes (applied by hand only when `settings.txt` says so),
  and the interaction-focus prefix that hands the F key's chosen nearby thing to
  the game's own handler; `EncyclopediaSearchFieldFocus.cs` gives the search box
  real widget focus and `PortraitLockSentry.cs` heals a leaked campaign time lock.
- `src/BannerlordAccess/Input/`: key polling for screens, map travel, the status keys,
  and the map lookup (the panned camera's point, Shift+G as the map click, zoom). All
  four tables read keys through the `IInputSource` seam (`Key` mirrors the game's key
  codes; `GameInputSource` is the game adapter) and where-am-I through `IGameLocation`;
  the travel table reaches the lock sentry through `IStuckLockSentry`, the lookup table
  the camera through `IMapLookupProvider`. Their gesture rules are tested in
  `tests/.../Input/` with a scripted keyboard and fakes; `HoldRepeatTracker` is the
  tap-or-hold timing the mission look keys and the zoom keys share.
- `src/BannerlordAccess/Abstractions/`: interfaces and the adapters that read the
  game for the navigators, paths, board games, tooltips, trade rumors, campaign
  status, the map camera and terrain, the player's location, the talk verdict, the
  nearby interactables (what F could act on), the game's own interaction prompt
  (`FocusPromptReader`), the mod's names for seats and doors (`SceneObjectIdentity`,
  shared by navigation, the ring and the focus line), and the lock sentry.
- `src/BannerlordAccess/Services/`: the speech pipeline, logging, the settings file
  (`ModSettings`, shared with the setup program as linked source), and pure composers
  that turn numbers into sentences: among them `FocusPromptComposer` (the game's
  prompt as speech), `TalkRule` (why the game will or will not talk to someone) and
  `SpokenCount` (the game's "N / M" as "N of M"). `AttackTimingTracker` is a
  measuring instrument, not a composer: with `LogAttackTiming=true` in settings.txt it
  writes each nearby enemy attack's wind-up and swing times into the log (see
  `docs/COMBAT-TIMING.md`). `AttackThreat` is the game's own measure of whether an
  attack is meant for the player, as numbers: the rule of its block assistance,
  written beside each attack in that log, followed by whom the attacker was after
  (`AttackTarget`, asked of the game directly). Round 111 added `ArrowTurn` (how far
  and how fast Left and Right turn the player, as the options have it) and the battle
  order panel in words: `OrderPanelWords` (the formation cards, the order groups, an
  executed order's line) and `OrderPanelWatch` (when "Orders open" and "Orders closed"
  are owed).
- `src/BannerlordAccess/Audio/`: the sound engine, being built in steps (the plan is
  in the project record, round 100).
  - Cue sounds, all pure: `CueSpec` (a cue's recipe as numbers) and `CueSynth`
    (recipe to samples), `Loudness` (the measure cues are matched with),
    `CueCoding` (the plan's codes as numbers), `Placement` (a place from the
    listener to what a cue says about it), `CueVersions` (a cue in every version a
    place can ask for) and `CueSounds` (the cues by name). `HeadModel` is the mod's
    own head model as numbers, and `EarDataFile` the same as ear data in the sound
    library's format: the third rendering, beside the library's own and plain stereo.
  - Playing cues: `CueBank` (every cue in all its versions, made once; it may be
    prepared from another thread, because making a cue takes a tenth of a second and
    more) and `CuePlayer` (a bank on a device: the one thing that plays cues, shared by
    everything that does). `PathBeacon` is the first cue that plays in the game.
  - What is around the player (round 111, step 3 of the plan): `SurroundSweep` plays
    the things of one kind one at a time on a key, in the order `SweepPlan` makes
    (ahead and beside from left to right, then after a pause what is behind), and
    says one line afterwards. `ListenerSpace` turns a point of the world into meters
    to the right, up and ahead for the beacon and the sweep alike.
  - Who is heard: `SoundDirector`, one stage with three ranks (a warning, what the
    player asked for, standing guidance). The sweep and the sound check's two ticks
    take the stage; the beacon rests while they have it.
  - `SoundRendering` names the three renderings a player can choose (the library's ear
    data, the mod's head model, plain stereo); the device is made with the chosen one.
  - Around the device: `DeviceOpening` (opens it on a thread of its own),
    `SoundWatchdog` (a game that stops ticking has its sound device paused),
    `LibrarySettings` and `LibraryLog` (what the mod pins for the library, and the
    reading of the library's own log), `SoundCheck` (F11).
  - The device is a seam: `Abstractions/IAudioDevice` with `Adapters/OpenAlDevice`
    over OpenAL Soft (`Adapters/OpenAlNative` holds the calls bound by name,
    `Adapters/CRuntime` the one call into the C runtime) and `FakeAudioDevice` in
    the tests. The library file and its notes are in `libs/openal/`.
  - In the tests, `Audio/SoundScene` renders sound events on a time line through
    the real library; `Audio/Auditions` are the scenes a listener judges, written
    as sound files by `tools/render-auditions.ps1`. `Audio/BeaconScript` plays the real
    beacon over a scripted walk, and `Audio/StageScript` the real sweep and the real
    beacon under one director, frame by frame; what they play is laid into a scene
    and measured. `Audio/Sharpness` says how sharp
    a sound is to an ear, as a number: the cues are held to what a listener found
    comfortable (`CueSoundsTests`). `Audio/EarDifference` reads off a rendered sound
    what tells an ear left from right (how much louder, how much earlier); the
    auditions' `measurements.txt` lists it for each direction and each rendering.
- `src/BannerlordAccess.Setup/`: the player-facing setup program, a second small
  executable and a single file: the speech libraries ride inside it
  (`EmbeddedNatives`). `Core/` is pure and tested (`VdfScanner` reads Steam's
  key-value files with offsets, `SteamLibraries` finds the game, `SteamLocalConfig`
  edits one launch option, `LaunchCommand` composes the launcher's argument line,
  `ModuleManifest`, `ReleaseFeed` with a release's two files); `SteamClient`,
  `GameInstall` (placing the mod, Harmony and the setup program, which can replace
  itself while running), `GameLauncher`, `UpdateChecker` (the release lookup and the
  verified, retried download) and `Program` touch the machine. The `play` verb is
  what Steam's Play button runs. Building, the quiet verbs and how a release is
  made are in `docs/BUILDING.md`.
- `tests/BannerlordAccess.Tests/`: offline xunit tests, about twelve seconds (most of it the privacy tests, which build
  scratch git repositories), no game.
  `Setup/` covers the setup program's pure core.
- `tools/`: `deploy.ps1` builds and copies into the game; `run-bannerlord.ps1`
  launches the game past its inaccessible launcher; `smoke-start.ps1` starts the
  game, waits for the mod's "Main menu", reports the log's warnings and closes
  the game through its window (never by force: a game ended by force asks about
  safe mode at its next start); `package.ps1` builds a
  release's two files into `dist/` (the setup program and the mod's package);
  `compare-commits.ps1` compares a round's commits before a push (the files they
  share, and added lines repeated in more than one place); `privacy-scan.ps1`
  looks for private things (credentials, this machine's names, account folders)
  in the files, in every version in the history, in commit messages and
  signatures, and in built files. Its program is `tools/PrivacyScan/`: the rules
  in `Core/RuleCatalog.cs`, this machine's names in `Core/IdentityTerms.cs`, the
  line scanner in `Core/TextScanner.cs`, binary files in `Core/BinaryText.cs`,
  accepted findings in `Core/AllowList.cs`, the report in `Core/ScanReport.cs`,
  git in `Git/GitRepository.cs`, the whole scan in `RepositoryScan.cs`.
  `privacy-scrub-check.py` is a second check of a scrubbed copy that shares no
  code with the tool (Python 3).
  `privacy-scrub.ps1` makes a scrubbed copy of the repository in a new folder
  and proves it against the original (`Scrub/ScrubPlan.cs` what goes,
  `Scrub/HistoryRewriter.cs` the rewrite, `Scrub/ScrubVerifier.cs` the proof,
  `Git/GitObjects.cs` git's stored forms read and written directly). Its
  tests are in `tests/BannerlordAccess.Tests/PrivacyScan/`, one of them the
  standing guard that searches the working folder for credentials on every run.

## Screen families

| File | Screens |
|---|---|
| `KnownScreens.Menus.cs` | Main menu, the campaign start screen, notices, options, pause menu, campaign options, banner editor, dialogs, the game's event log, the loading screen |
| `KnownScreens.CharacterCreation.cs` | Culture, story, clan naming, review, options stages |
| `KnownScreens.Appearance.cs` | The appearance screen, both surfaces |
| `KnownScreens.Conversations.cs` | Scene and map conversations, persuasion |
| `KnownScreens.Trade.cs` | Inventory in trade, loot, stash modes; barter |
| `KnownScreens.Settlement.cs` | Settlement panel, recruitment, encounter panel, arena leaderboard |
| `KnownScreens.Journal.cs` | Quest journal, save and load |
| `KnownScreens.Clan.cs`, `KnownScreens.ClanPanels.cs` | Clan screen, each row's right-hand panel, and its card popup |
| `KnownScreens.Encyclopedia.cs` | Home, lists, pages, bookmarks, search |
| `KnownScreens.CharacterSheet.cs` | Character sheet and perk choice |
| `KnownScreens.Party.cs` | Party screen, upgrades, prisoners |
| `KnownScreens.Missions.cs` | Deployment, tournament lobby, board games, scoreboard, orders, name markers |
| `KnownScreens.Campaign.cs` | Game menus, the Manage Troops popup, map incidents, notifications, tutorial hints, training objectives |
| `KnownScreens.Kingdom.cs` | Kingdom screen, elections, gift fief, army management |

## How to add a screen

1. Find the ViewModel type and its movie name in the game log: an unregistered
   screen logs `No descriptor for <type> (movie '<name>')`.
2. Decompile the ViewModel and verify every property and method name you plan to use.
   Then open the screen's prefab (`Modules\<module>\GUI\Prefabs\<movie>.xml`) and
   check what it actually shows: a view model says what could be on screen, the prefab
   says what is. The chat view model has a text being typed; the single-player prefab
   has no text field.
3. Add a `registry.Register("<type full name>", new ScreenDescriptor("<spoken name>") { ... })`
   to the family file it belongs to. Prefer the declarative options; write a
   `Create...Source` with `PanelRow` rows only for shapes the factory cannot express,
   and a `CustomGridSource` only for a genuinely two-dimensional surface.
4. Add a test for any composition logic, then bump the count in
   `KnownScreensCatalogTests`. Two guards run on every build: the registry refuses a
   half-configured descriptor (`ScreenDescriptor.Validate` says what is wrong), and
   `KnownScreensContractTests` checks every declared name against the game's
   reference assemblies, so a typo or a renamed game member fails a test.
5. Document keys and behavior in `PLAYING.md`.

## Where to look for

- A key that does nothing or does the wrong thing: `Input/NavigationHotkeys.cs` for
  screens (write the failing gesture in `NavigationHotkeysTests` first),
  `Hooks/AccessMissionBehavior.cs` for missions, `Input/MapTravelHotkeys.cs`,
  `Input/MapStatusHotkeys.cs` and `Input/MapLookupHotkeys.cs` for the map (all have
  tests beside the navigation ones).
- A key of the mod's that also does something in the game a moment later: the game
  reads some keys when they come up (Enter opens its event log on the map and in a
  scene), and a scene notes keys that went down while another surface held the
  keyboard. The mod's Enter therefore acts at key-up, on what it went down on
  (`NarrationCoordinator.NoteEnterPressed` and `NoteEnterReleased`, driven by
  `NavigationHotkeys`). Do the same for any new key whose action closes a screen.
- Something spoken twice or cut off: `Services/NarrationScheduler.cs` (dedup) and the
  announcement priority at the call site. An overlay that repeats itself on every screen
  change (tutorial hints): `ScreenDescriptor.OverlayQuietOnRepeat`. A screen that repeats
  its own title on every change of content: `ScreenDescriptor.ScreenNameSpeech`
  (`NotOnChanges` for the board game's turns, `OnOpenOnly` for conversation lines). A
  screen that opens before the game fills its text and speaks a hint for an empty
  screen (conversations, game menus): `ScreenDescriptor.IntroductionWaitsForContent`.
- An embedded popup that closes without saying what happened: give its descriptor
  `PopupConfirmedAnnouncement` and `PopupCanceledAnnouncement` (Enter and Escape stay
  the game's; the press arms the words, the close speaks them), and let the row that
  opens it report the result from live state with `PanelRow`'s `popupOutcome`
  (`ListSource.PopupOutcomeAt`). The clan role rows are the example.
- A view model the game loads once and never puts on the screen stack, which owns the
  keyboard for a while (the event log that T, Y and Enter open): register it as an
  overlay with `ScreenDescriptor.OverlaySession`, the bool property that says it is
  open and the descriptor of the screen it then is. The coordinator puts that screen
  on the stack while the flag is up, and speaks its `SessionClosedAnnouncement` when
  the flag drops. An overlay that only needs to say something when a flag changes (the
  loading screen's "Loading.") is a plain overlay with a composer.
- What X and U say about a weapon's mode: `Services/WeaponModeNotice` (pure, tested)
  decides; `AccessMissionBehavior.AnnounceWeaponModeChange` looks at the weapon in
  hand every tick and takes the mode's name from the game's own class text.
- A heading the H key should stop at, or a row that should say "submenu": the row's
  marks (`RowMarks`). A hand-built list sets them per row: `PanelRow.Heading(...)`
  for a heading row, `marks: RowMarks.Submenu` for a row whose Right opens another
  list, `.Marked(RowMarks.SectionStart)` or `marksAt:` for a row that opens a part
  while carrying data of its own (a roster's first troop). `ListNavigator` says the
  word and does the stepping (`MoveToHeading`); the coordinator's `FocusNextHeading`
  stays silent on a screen without headings, because H is also a typed letter.
- What a character at a spot reads as ("tending the bar", "talking with Townswoman",
  "sitting on a log"): `Services/AnimationActivityWords` holds the word table and the
  rules (`DescribeAtSpot`, `WithPartners`); `Adapters/AgentStatusReader` reads the
  animation, the spot, the partners and the seat from the game. An animation without
  words is logged once: add its words to the table from that line.
- What the F key acts on, and the nearby list's entries (people, seats, doors, the
  seat you sit in with "Get Up", horses with "Mount" and "Dismount"):
  `Adapters/NearbyInteractableSource` gathers them with the game's own gates,
  `Narration/NearbyInteractableRing.TakeForInteractKey` decides (tested), and
  `Hooks/HarmonyPatches/InteractionFocusPatches` hands the choice to the game's F.
- A list with a second level (Right opens a row's details, Left comes back): set
  `AdjustRebuildsList` and build the source with `PanelRow.ToSource`; its
  `focusIndexAfterRebuild` returns the cursor to the row a panel opened from, and a
  row's `Focus` selects it in the game as the cursor lands on it. The clan screen is
  the full example.
- What the player hears when looking at something in a scene, or in the Apostrophe
  and Semicolon list: the game's own prompt, read by `FocusPromptReader` and spoken by
  `FocusPromptComposer` (write the wording test there); seats and doors are named by
  `SceneObjectIdentity`; ", busy" follows `TalkRule.ReadsBusy`, and in the ring a
  person F can talk to drops the status "busy" (`AgentActivityWords.StatusBesideAction`).
- What a person at a spot is doing ("tending the bar", "sitting, reading"): the word
  table is `Services/AnimationActivityWords` (the game's animation names and held
  items to words; add a name there with a test), `AgentActivityWords.DescribeState`
  puts it after "sitting", and `AgentStatusReader.ReadActivity` reads the animation
  from the game. An animation without words reads "busy" and is logged once as
  "has no words for what they do".
- What the F key acts on: `NearbyInteractableRing.TakeForInteractKey` decides, for
  both lists (the Apostrophe list's choice, or the bracket target once the bracket
  list was used last and the target is in reach). The mission behavior only tells
  the ring which list was used (`YieldToTarget`) and hands its answer to the game.
- A screen with no spoken name of its own (the game menu: the game's title or its
  description names it): `ScreenNameSpeech.Never`. A screen that comes back into
  charge without any event (a menu after a walk through a scene, the screen under a
  pause menu) is announced by `NarrationCoordinator.Tick`
  (`AnnounceScreenBackInCharge`).
- A message-log line a screen already says in its own words: list the game text ids
  in `ScreenDescriptor.MutedMessageTextIds` (the board game's two move messages).
- A behavior the player can switch: one entry in the options table,
  `Services/ModOptions` (key, section, label, explanation, choices, default, when a
  change takes hold). The options screen shows it, the settings file keeps it, and
  `Services/SettingsStore` hands it out (`Get`, `IsOn`) and tells of a change
  (`Changed`); `SubModule.OnSettingChanged` is where a piece of the mod takes a new
  value while the game runs. A key the table does not know still lives in
  `Services/ModSettings` alone (the achievements switch, which belongs to the setup
  program). Two values are read once at the start: the board game's wording, where
  the screens are registered (`KnownScreens.RegisterAll(registry, settings)`), and the
  achievements switch.
- The options screen (Ctrl plus F11) says or does something wrong: its rows and its
  lines are `Narration/ModOptionsScreen`, its keys `Input/ModOptionsHotkeys` (it closes
  as a key comes up, never as it goes down). The keyboard and the pause are the
  `IModalHost` seam: `Hooks/GameModalHost` in the game, a focus-taking global layer of
  the mod's own under the game's dialogs, and `FakeModalHost` in the tests. The screen
  never opens without the keyboard, closes when it loses it, and closes when the game
  brings up a screen of its own over it (`NarrationCoordinator.IsOnTop`; on the
  campaign map the game's pause menu opens by itself when the window loses focus).
  The store reads the settings file afresh before every write and at every opening
  of the screen; a change that could not be written holds until the game closes
  (`SettingsStore`, the held changes).
- Start in first person: the rule is `Services/FirstPersonStart` (once per session, at
  the start of the first scene, when the game's own view key would act); the switch
  itself is `AccessMissionBehavior.StartInFirstPersonIfAsked`.
- A long row whose disabled reason gets lost at the end: give the source a
  `detailsAt` (`ListSource.DetailsAt`); the list reads the name, the disabled reason,
  then the details, and Space on a disabled row says only the name and the reason.
  The clan's card popup is the example.
- A screen that opens and stays silent while another keeps the keys: check
  `ScreenDescriptor.YieldsToHigherPriority`. Only a screen the game loads under the
  surface that keeps the input (the game menu, under a conversation) sets it; every
  other screen takes the top.
- A key press that does nothing silently on a row: give the source an
  `activationRefusalAt` (`ListSource`) that says why — "No action here." where the
  sighted screen has no button, the game's own reason where it disables one.
- A game label joined with a value ("Culture:: Khuzait", "Total Expenses : -188"):
  `Services/LabelValue.Join`, never a hand-written `$"{label}: {value}"`.
- A screen that stays silent after it opens: the context stack rules in
  `NarrationCoordinator.OnMovieLoaded` and the family file's registration.
- A navigation target that says "Reached" while the game still refuses to act on it:
  give the target the game's own verdict (`NavTarget.InReach`), and where the place to
  stand is not the thing itself, a point to face (`NavTarget.FacePoint`). A horse is the
  example (`Adapters/MountNavTargetSource`): it is mounted within 1.75 meters of its
  middle, reachable only from its side, so it is walked to at its side and faced at
  its body. A thing that is close and still out of reach belongs in the nearby list
  with its reason as the entry's `refusal` (`Adapters/NearbyInteractableSource`), which
  F then says in full.
- Someone under the wrong heading in the bracket list (an enemy among "Neutral", a
  spectator among "Hostile"): `Adapters/CharacterNavTargetSource` reads two facts for
  each person, asked afresh on every call (a mission changes team relations as it
  goes): the engine's own enemy test, `Agent.IsEnemyOf`, and whether the person is on a
  team at all. `Services/PersonRelationRule` turns them into the game's three
  relations: hostile, friendly (on a team that is not an enemy's), neutral (on no
  team). The words a hostile entry carries ("mounted", "fleeing") are
  `AgentActivityWords.DescribeHostile`; the order of the categories is
  `MissionNavigator.CategoryRank`, where Hostile leads.
- The path key on horseback (the horse turns the wrong way, never stops turning, or
  does not turn): the decision is `Services/MountSteering` (pure: which way to hold the
  turn, when it is done, when the rider took over, when it gives up). The game-facing
  half is `Hooks/RiderSteering`: it raises the rider's turn flag and input exactly as
  the A or D key does, from the postfix in `CombatInputPatches`, after the game has
  built the rider's input for the frame. `MissionNavigator.TurnToPath` asks for the
  turn through its `steerMount` delegate; the facing key never does.
- After the horse's turn the spoken directions do not fit the horse: at the end of a
  turn that ended on course, the view is put along the path too
  (`MountSteering.TakeViewDirection`, applied in `AccessMissionBehavior.AnnounceHorseTurn`).
  In first person the game carries the view along with a turning horse (`MissionScreen`
  adds the mount's turn to the camera's bearing under the option "turn camera with
  horse in first person"). The log says how far off the view was.
- The path beacon (Ctrl plus M in a scene) is silent, sounds from the wrong place, or
  plays the wrong sound:
  - What it sounds and when is `Audio/PathBeacon` (pure, `PathBeaconTests`): its sounds
    (the tick on course and off course since round 109, the knock behind) and their
    angles, the beat, the gap, when it asks for the course. Its numbers and its cue
    names are constants at its top.
  - Where the path leads is `MissionNavigator.TryReadCourse`: the point the path key
    would turn to on that tick (`MissionNavigatorCourseTests`). Arrived, it is silent.
  - Which target it leads to is the tracked one (round 109): `MissionNavigator`'s
    `ToggleTracking` on the Equals key, `SelectTracked` on Shift plus Equals, `TrackedId`
    (`MissionNavigatorTrackingTests`). The brackets' choice alone gives no course. The
    tracked target has its own "Reached" (`CheckArrival`), kept when the selection
    leaves it (`KeepReachedForTheTrackedTarget`).
  - It counts from `NavPlayerState.HeadingX/Y`: the look on foot, the horse's own
    direction when mounted (`AccessMissionBehavior.ReadPlayerState`).
  - The game-facing frame is `AccessMissionBehavior.TickBeacon`: nothing tracked, a
    screen with the keys or a conversation call `Silence`. A paused game does not tick the
    mission at all.
  - Its switch is the option `PathBeacon`, written through the settings store by its
    own key and by the options screen (`PathBeacon.SetOn` is the screen's quiet
    switch). On from the settings, the sound output is opened in the first scene, not
    at the start of the game.
  - Which cue it plays on course, off course and behind are three options
    (`PathBeacon.UseSounds`, round 110); a newly chosen sound is made on a pool thread
    like the first ones, and the beacon is silent until it is there.
  - Its sounds are made on a pool thread when it is switched on; until they are
    there it is silent. "The path beacon's sounds could not be made" in the log is a
    cue that could not reach the common loudness.
  - What reading the course costs is in the log once a minute while it runs: "Path
    beacon course reads in the last minute or less: ...". The cost follows the route,
    not the kind of target (the first field log, round 109): under a millisecond
    indoors and on short routes, about four on a route of 150 meters across a town,
    twelve to eighteen for single reads there. So the course is read when a sound is
    due, never on every frame.
  - A read looks the target up in the one source that had it last and reads nobody's
    status: what a person is doing is handed to `NavTarget` as `readStatus` and read
    when their line is spoken (round 109). The arrival check (`MissionNavigator.Tick`)
    goes the same way.
- The sweep (Slash in a scene) plays the wrong things, in the wrong order, or nothing:
  - What it plays and when is `Audio/SurroundSweep` (pure, `SurroundSweepTests`): one
    sound a step apart, the pause before what is behind, the line afterwards, what
    ends it. Its times and its sound are constants at its top.
  - The order and the line's words are `Audio/SweepPlan` (`SweepPlanTests`): the
    nearest twelve, left to right by how far to the side a thing is, behind from where
    the spoken directions say "behind you".
  - Which things: the list the brackets step through, read by
    `MissionNavigator.TryReadSurroundings` as the sweep begins; each thing is found
    again by `TryReadThing` when its sound is due (`MissionNavigatorSurroundingsTests`).
    Nothing but the order is kept between the two.
  - The game-facing part is small: the Slash key in
    `AccessMissionBehavior.PollNavigationKeys`, and `TickSweep`, which ends a sweep
    when a screen takes the keys or a conversation begins.
  - Its sound is the option `SweepSound`. The first sweep opens the sound output; if
    that takes more than four seconds, or fails, the line is said without the sounds.
- Two of the mod's sounds at once, or the beacon ticking through something the player
  asked for: `Audio/SoundDirector` (`SoundDirectorTests`). A system asks it before it
  sounds: the sweep and the sound check take the stage for a stated time, the beacon
  asks whether it may sound and rests when it may not (`PathBeacon.Tick`). A hold ends
  by itself, so nothing is silenced for good. Its rules are written at its top.
- The battle order panel (Backspace in a battle) says something wrong, or nothing:
  the words are `Services/OrderPanelWords`, when they are owed is
  `Services/OrderPanelWatch`, and the game-facing reader is `Hooks/OrderPanelNarrator`
  (the cards are read live from the formations, as the game's own cards do it; the
  executed order's line mirrors the game's own message). The troop transfer popup is
  an overlay session of the Orders overlay in `KnownScreens.Missions.cs`
  (`CreateOrderTransferSource`, `OrderTransferSourceTests`).
- How far or how fast Left and Right turn the player in a scene: `Services/ArrowTurn`,
  fed from the two options by `SubModule.OnSettingChanged` and read at every press in
  `AccessMissionBehavior.HandleLookKeys`.
- Which rendering the mod's sounds get: the option `SoundRendering` through
  `Audio/SoundRendering.Layout`, read once where `SubModule` makes the sound device;
  a device renders one way for as long as it is open, so a change waits for the next
  start. F11 says which one is on.
- What a direction is counted from: `NavPlayerState.HeadingX/Y`, for every spoken
  direction and for the beacon (round 109). On foot it is the look; on a horse it is the
  horse's own direction, and the look (`FacingX/Y`) is only what Comma turns and what
  the aim readout is about.
- What R says: the game's two views, by name (`Services/CameraViewWords`), read from
  `Mission.CameraIsFirstPerson` a tick after the press
  (`AccessMissionBehavior.AnnouncePendingView`). The game starts in third person at
  every launch.
- What the facing key turns to, and what the "aim N degrees" of a selection line is
  measured to: `NavTarget.FacePoint` (a person's chest from
  `CharacterNavTargetSource`, a horse's body from `MountNavTargetSource`); without one,
  the target's own position.
- A screen of the mod's own, with no view model of the game behind it (the hearing
  quiz is the first): any object can be a screen. Register a descriptor under the
  object's own type name (`SubModule`, right after `KnownScreens.RegisterAll`: such a
  screen is no part of the catalog that is checked against the game's assemblies), put
  it on the stack with `Coordinator.OnMovieLoaded(name, object, available, alive)` and
  take it off with `OnMovieReleased(object)`. Its rows are a `PanelRow` list; keys that
  are not screen keys get a small key table of their own (`Input/HearingQuizHotkeys`).
  Mind where such a screen may open: the game's own keys keep working under it (arrows
  steer the party on the map, the numpad switches weapons in a scene), which is why
  the quiz opens at the main menu only. A screen that has to open everywhere takes the
  keyboard first, through `IModalHost` (the options screen, round 110): it never opens
  without it, closes when it loses it, and gives it back on every way out.
- The hearing quiz says something wrong about a round: the counting and the two marks
  are `Audio/QuizScore` (pure: `QuizCompass`, `QuizResult`); the session, its timing
  and its rows are `Audio/HearingQuiz`; the sound output it shares with the sound check
  comes through `SoundCheck.EnsureOpen`.
- Anything private in a file, a commit or a built program (a token, an account name, a
  folder that only exists on one machine): `tools\privacy-scan.ps1`, described in
  `docs/BUILDING.md`. A new kind of private thing is one rule in
  `tools/PrivacyScan/Core/RuleCatalog.cs` with a planted sample in its tests.
- A sound in the wrong place, or no sound: the log line "Sound output: ..." says what
  the device is and how it renders, and names settings on the machine that the
  library read by itself. `Logs/OpenALSoft.log` is the library's own account of its
  start. Places are given to the device from the listener (right, up, ahead) in
  `Adapters/OpenAlDevice.Play`; `OpenAlRenderingTests` and `OpenAlDirectionTests`
  render through the real library into memory and measure where a sound lands.
- A cue that says the wrong thing about a place (darker when it should not be, the
  wrong glide, the wrong pace, the wrong pitch for its distance): the rules are
  `Audio/Placement` with the numbers in
  `Audio/CueCoding`, pinned by `PlacementTests`. How a cue sounds is its recipe in
  `Audio/CueSounds`, held to its promises by `CueSoundsTests`. To hear a change,
  run `tools/render-auditions.ps1`.
- A library added to what a release carries, or taken out of it: `libs/<name>/x64`
  is what the deploy and package scripts copy, `THIRD-PARTY-NOTICES.md` has to name
  each file there with its license, and `BundledLibrariesTests` fails when the two
  disagree. The project's own license is `LICENSE` (MIT), held by `ProjectLicenseTests`.
- A call into the sound library that fails with "entry point not found": only
  functions the file offers by name may be bound by name (`NativeLibraryTests`
  checks it); newer ones are fetched through `alGetProcAddress`.
- A field report: the game log at `Modules/BannerlordAccess/Logs/` inside the game
  folder; every spoken line and every activation is logged.
- A game update: bump `GameVersion` in `Directory.Build.props` and run the tests; the
  compiler and the contract test catch changed signatures and declared names. Names
  read inside hand-built list sources (`Create...Source`) are outside both nets: follow
  the method in `CLAUDE.md`'s round 88 (the v1.5.7 update) for those, for behavior
  changes, new screens and new key bindings.
