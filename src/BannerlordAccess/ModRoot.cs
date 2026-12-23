using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess
{
    /// <summary>
    /// The one place that builds the mod's parts (round 132, step 7 of docs/PLAN-2026-12.md),
    /// and runs them frame by frame. It needs no game: the start, <see cref="SubModule"/>, makes
    /// the game's side, each part of it behind a seam, and hands it in; the tests hand in
    /// fakes. Before, one method of the start, 216 lines long, built everything.
    /// </summary>
    internal sealed class ModRoot : IDisposable
    {
        /// <summary>
        /// Set to 1 by <c>tools\smoke-start.ps1 -SoundCheck</c> for the game it starts: the
        /// sound check then runs by itself once the main menu is near, so a deployed build
        /// can be checked for "the library loads, the device opens and closes cleanly"
        /// without a key press. Read once at load; never set by the mod.
        /// </summary>
        internal const string SoundCheckAtStartVariable = "BANNERLORDACCESS_SOUNDCHECK";

        /// <summary>
        /// Set to 1 by <c>tools\smoke-start.ps1 -Quiz</c> for the game it starts: the hearing
        /// quiz then opens by itself once the main menu is there, plays a sound on the
        /// right and one on the left, and closes (round 106).
        /// </summary>
        internal const string QuizAtStartVariable = "BANNERLORDACCESS_QUIZ";

        /// <summary>
        /// Set to 1 by <c>tools\smoke-start.ps1 -Options</c> for the game it starts: the
        /// options screen then opens by itself at the main menu, the log gets who has the
        /// keyboard before, while it is open and after it has closed two seconds later.
        /// No setting is changed. Read once at load.
        /// </summary>
        internal const string OptionsAtStartVariable = "BANNERLORDACCESS_OPTIONS";

        /// <summary>
        /// Set to 1 by <c>tools\smoke-start.ps1 -Console</c> for the game it starts: the mod's
        /// console then opens by itself at the main menu, completes and runs a few commands
        /// that change nothing, and closes (round 149). Read once at load.
        /// </summary>
        internal const string ConsoleAtStartVariable = "BANNERLORDACCESS_CONSOLE";

        /// <summary>The log's line of a start without the combat mode, where no filter comes by intent. The check start looks for it.</summary>
        internal const string CombatModeOffLine = "The combat mode is switched off (" + ModSettings.CombatModeKey + " in settings.txt).";

        private readonly LogService _log;
        private readonly IClock _clock;
        private readonly IModalHost _modalHost;
        private readonly IGameScreens _screens;
        private readonly IKeyPressTiming _keyPressTiming;
        private readonly IGameActions _game;
        private readonly IGameLocation _location;
        private readonly KeyFilterKeeper _keyFilter;

        /// <summary>Which modes are on: the combat mode switches its own, and each frame the screen in front switches the screen mode.</summary>
        private readonly KeyModes _keyModes;


        /// <summary>The game's text field that has the keyboard: while there is one, a key a player chose without Ctrl is typed.</summary>
        private readonly ITextCaret _caret;
        private readonly SpeechController _speechController;
        private readonly ScreenReaderService _screenReader;
        private readonly RepeatingKey _repeatingKey;
        private readonly NavigationHotkeys _hotkeys;
        private readonly MapStatusHotkeys _mapStatusHotkeys;
        private readonly MapNoticeAnnouncer _mapNotices;
        private readonly IMapNotices _noticesOnTheMap;
        private readonly IArmyPanel _army;
        private readonly MapNoticesScreen _noticesList;
        private readonly ArmyPanelScreen _armyPanel;
        private readonly NoticesOrArmyScreen _noticesOrArmy;
        private readonly SiegeEnginesScreen _siegeEngines;

        /// <summary>The screens of the mod's own on the campaign map, each with its keys: those that Slash leads to, and the one that a siege's menu does.</summary>
        private readonly (OwnScreen Screen, OwnScreenHotkeys Keys)[] _onTheMap;
        private readonly MapTravelNavigator _travelNavigator;
        private readonly MapTimeHotkeys _mapTimeHotkeys;
        private readonly SiegeWatch _siegeWatch;
        private readonly MapTravelHotkeys _mapTravelHotkeys;
        private readonly MapLookupHotkeys _mapLookupHotkeys;
        private readonly PartiesInSight _partiesInSight;
        private readonly Audio.SoundCheck _soundCheck;
        private readonly SoundCheckHotkeys _soundCheckHotkeys;
        private readonly HearingQuiz _hearingQuiz;
        private readonly HearingQuizHotkeys _hearingQuizHotkeys;
        private readonly ModOptionsScreen _modOptions;

        /// <summary>The options screen's Controls tab: the options check start reads it.</summary>
        private readonly ControlsTab _controls;
        private readonly OwnScreenHotkeys _modOptionsHotkeys;
        private readonly EngineConsoleWatch _engineConsoleWatch;
        private readonly ConsoleWindow _console;
        private readonly ConsoleHotkeys _consoleHotkeys;
        private readonly ConsoleCheck _consoleCheck;
        private readonly bool _soundCheckAtStart;

        /// <summary>
        /// The settings file asks for the sound output at the main menu (round 145). Read
        /// once at load. Off unless a hand edit says otherwise: ModSettings says why.
        /// </summary>
        private readonly bool _soundOutputAtMainMenu;
        private bool _soundOutputAtMainMenuSaid;
        private bool _quizAtStart;
        private bool _optionsAtStart;

        /// <summary>Whether the main menu was up in the frame before: its check runs as it comes up.</summary>
        private bool _atTheMainMenu;
        private bool _consoleAtStart;
        private DateTime _optionsCheckCloseAt;
        private string? _optionsCheckKeyboardBefore;

        /// <summary>The unattended tour's course, while one runs; null in every other start.</summary>
        private TourCourse? _tour;

        /// <summary>The setting for the fleet key's refusal in scenes: read at load, and kept up by the store.</summary>
        private bool _speakFleetRefusalInScenes;

        /// <summary>What is said of keys.txt after the readiness: lines passed over, or a file that could not be read; null for nothing.</summary>
        private readonly string? _keysNotice;

        private bool _speechInitialized;
        private bool _screenPopPending;
        private bool _mapArrivalPending;

        /// <param name="speech">The machine's speech: the screen reader's library, or silence.</param>
        /// <param name="loadSettings">Reads the settings file as it is now. It may throw.</param>
        /// <param name="saveSettings">Writes the settings file. It may throw.</param>
        /// <param name="readKeys">Reads keys.txt as it is now: null where there is none. It may throw.</param>
        /// <param name="writeKeys">Writes keys.txt. It may throw.</param>
        /// <param name="input">The keyboard, as the mod reads it.</param>
        /// <param name="keyboardFilter">The place in front of the game's keyboard, where the mod's filter is put in the first frame.</param>
        /// <param name="gameKeys">The keys the game binds to its own actions now: a player can move them in the game's options.</param>
        /// <param name="gameKeyOptions">The game's own key tab, whose keys the Controls tab shows and changes (round 156).</param>
        /// <param name="makeSoundDevice">Makes the sound device, which opens nothing yet, for the rendering the settings name.</param>
        /// <param name="readVariable">Reads a variable of the process's environment: the checks a start asks for.</param>
        /// <param name="runElsewhere">Where the sound device is opened. Left out, on a thread of its own; the tests pass their own.</param>
        internal ModRoot(
            LogService log,
            IClock clock,
            OutputCost outputCost,
            ISpeechProvider speech,
            Func<ModSettings> loadSettings,
            Action<ModSettings> saveSettings,
            Func<string?> readKeys,
            Action<string> writeKeys,
            IInputSource input,
            IKeyboardFilter keyboardFilter,
            IGameKeyBindings gameKeys,
            IGameKeyOptions gameKeyOptions,
            IGameLocation location,
            ICampaignStatusProvider campaignStatus,
            IMapTravelProvider mapTravel,
            IMapLookupProvider mapLookup,
            IMapNotices mapNotices,
            IArmyPanel army,
            IStuckLockSentry stuckLockSentry,
            IWaitMenu waitMenu,
            IPlayerSiege playerSiege,
            Func<string, IAudioDevice> makeSoundDevice,
            IModalHost modalHost,
            IGameScreens screens,
            IKeyPressTiming keyPressTiming,
            IGameActions game,
            IItemPopup itemPopup,
            ITroopPopup troopPopup,
            IGameTooltips tooltips,
            ISmithyGame smithy,
            IBoardGame boardGame,
            INameDialog names,
            ITextCaret caret,
            IEngineConsole engineConsole,
            IConsoleGame consoleGame,
            Func<string, string?> readVariable,
            Action<Action>? runElsewhere = null)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _modalHost = modalHost ?? throw new ArgumentNullException(nameof(modalHost));
            _screens = screens ?? throw new ArgumentNullException(nameof(screens));
            _keyPressTiming = keyPressTiming ?? throw new ArgumentNullException(nameof(keyPressTiming));
            _game = game ?? throw new ArgumentNullException(nameof(game));
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _noticesOnTheMap = mapNotices ?? throw new ArgumentNullException(nameof(mapNotices));
            _army = army ?? throw new ArgumentNullException(nameof(army));

            // The keys (rounds 146 and 148): one reader for all the key tables, the modes in
            // which a key is the mod's alone, and the filter that keeps such a key from the
            // game. The catalog says which keys those are, and the keys a player chose stand in
            // their place (round 153): the filter's claims follow each choice. The game's own
            // keys are on the keys the game binds now.
            GameKeys = gameKeys ?? throw new ArgumentNullException(nameof(gameKeys));
            var bindings = new KeyBindings(KeyActions.All, gameKeys);
            Bindings = bindings;
            var modes = new KeyModes();
            _keyModes = modes;
            _caret = caret;
            var claims = new KeyClaims(input, bindings.OfAMode, _log);
            bindings.Changed += () => claims.Reset(bindings.OfAMode);
            Keys = new KeyReader(input, bindings, modes, claims);
            _keyFilter = new KeyFilterKeeper(keyboardFilter, claims, modes, _log);
            _repeatingKey = new RepeatingKey(input);
            _keysNotice = LoadKeys(bindings, readKeys ?? throw new ArgumentNullException(nameof(readKeys)));
            _ = writeKeys ?? throw new ArgumentNullException(nameof(writeKeys));

            // The settings file first: it decides the behaviors a player can switch.
            // Two things are read once here and hold until the game closes: the board
            // game's wording (at registration) and the achievements switch (at
            // patching). Everything else is read through the store, which the options
            // screen changes while the game runs (round 110).
            ModSettings settings;
            try
            {
                settings = loadSettings();
            }
            catch (Exception exception)
            {
                _log.Error("settings.txt could not be read; the mod starts with its defaults, and the file is left as it is.", exception);
                settings = new ModSettings();
            }

            SettingsAtStart = settings;
            _soundOutputAtMainMenu = settings.SoundOutputAtMainMenu;
            var store = new SettingsStore(ModOptions.All, loadSettings, saveSettings, _log);
            Settings = store;
            _speakFleetRefusalInScenes = store.IsOn(ModOptions.FleetRefusalInScenes);
            ArrowTurn.Use(store.Get(ModOptions.ArrowTurnStep), store.Get(ModOptions.ArrowTurnRate));
            _keyFilter.IsWanted = settings.CombatMode;
            if (!_keyFilter.IsWanted)
            {
                _log.Info(CombatModeOffLine);
            }

            if (store.IsOn(ModOptions.AttackTimingLog))
            {
                _log.Info("Attack timing is being logged (LogAttackTiming in settings.txt).");
            }

            var registry = new ScreenDescriptorRegistry();
            var notices = new FurtherList(
                () => NoticesOrArmyWords.InAHint(mapNotices.Standing()?.Count ?? 0, IsInAnArmy), () => WhatSlashOpens.Toggle());
            var siegeEngines = new FurtherList(() => _siegeEngines!.NameNow(), () => _siegeEngines!.Toggle());
            KnownScreens.RegisterAll(
                registry, settings, itemPopup, smithy, boardGame, names, game.ReadOrderPanel, game.ReadAreaEdge, bindings,
                playerSiege.Read, notices, mapTurnActsAlone: () => Keys.ActsAlone(MapActions.TurnToTheMap), siegeEngines, troopPopup, tooltips);
            // The mod's own screens: no game view model behind them, so they are no part
            // of the catalog that is checked against the game's assemblies.
            registry.Register(typeof(HearingQuiz).FullName!, HearingQuiz.CreateDescriptor());
            registry.Register(typeof(ModOptionsScreen).FullName!, ModOptionsScreen.CreateDescriptor());
            registry.Register(typeof(MapNoticesScreen).FullName!, MapNoticesScreen.CreateDescriptor());
            registry.Register(typeof(ArmyPanelScreen).FullName!, ArmyPanelScreen.CreateDescriptor(tooltips));
            registry.Register(typeof(NoticesOrArmyScreen).FullName!, NoticesOrArmyScreen.CreateDescriptor());
            registry.Register(typeof(SiegeEnginesScreen).FullName!, SiegeEnginesScreen.CreateDescriptor());
            Catalog = registry;

            _speechController = new SpeechController(speech, _clock, _log, outputCost);
            var scheduler = new NarrationScheduler(_clock, TimeSpan.FromMilliseconds(500));
            _screenReader = new ScreenReaderService(_speechController, scheduler, _log);
            CombatMode = new CombatMode(modes, _screenReader);
            var coordinator = new NarrationCoordinator(
                _screenReader, registry, _log, game.PlayClick,
                // The encyclopedia's search box: the movie patch shows the game's side where
                // it lies, and a search session gives it the keyboard.
                tryFocusSearchField: game.FocusSearchField,
                releaseSearchField: game.ReleaseSearchField,
                // Ctrl+Period's link route: the game's own encyclopedia jump
                // (the very call the menu overlay's Encyclopedia action makes).
                openEncyclopediaLink: game.OpenEncyclopediaLink,
                playGameSound: game.PlaySound,
                openTheGamesMenu: game.OpenTheMapsMenu,
                keepsKeysFromTheGame: () => modes.Use == KeyModeUse.InUse);
            Coordinator = coordinator;
            // The key tables ask one reader for their keys, and the seams for where the player
            // is and for the portrait-lock sentry. All of it is faked under the offline tests.
            _hotkeys = new NavigationHotkeys(coordinator, Keys, new SearchTyping(input), new CaretWatch(caret, _screenReader), _log);
            _mapStatusHotkeys = new MapStatusHotkeys(campaignStatus, _screenReader, Keys, location, coordinator.ReadSummary);
            _mapNotices = new MapNoticeAnnouncer(_screenReader, coordinator.SayNotice, _log);
            _travelNavigator = new MapTravelNavigator(_screenReader, mapTravel, _log);
            _mapTimeHotkeys = new MapTimeHotkeys(
                _travelNavigator, () => coordinator.TimeKeysReach, Keys, location, stuckLockSentry, waitMenu, _screens, _log);
            _siegeWatch = new SiegeWatch(playerSiege, location, _screenReader, _log);
            _mapTravelHotkeys = new MapTravelHotkeys(_travelNavigator, () => coordinator.MapKeysReach, Keys, location);
            // Map lookup (rounds 84-86): the panned camera reads the point under it,
            // Shift+G clicks where it looks, PageUp/PageDown zoom.
            _mapLookupHotkeys = new MapLookupHotkeys(
                _screenReader,
                mapLookup,
                _travelNavigator,
                () => coordinator.MapKeysReach,
                Keys,
                location,
                _log,
                coordinator.OpenEncyclopediaPage);
            _partiesInSight = new PartiesInSight(
                _screenReader, mapTravel, () => coordinator.TimeKeysReach, () => coordinator.MapKeysReach, location,
                type => store.IsOn(ModOptions.InSight(type)), () => _travelNavigator.Choice, _log);

            // The sound check (round 100, step 1a of the sound engine). Nothing is
            // loaded or opened here: the sound library enters the process at the first
            // F11 press and not before. The start's timer is the watchdog's: the mixer
            // has a thread of its own, so a game that stops ticking must have its device
            // paused from outside the game's thread.
            // How it renders is the option "Sound rendering", read here once: a device
            // renders one way for as long as it is open (round 111).
            string rendering = store.Get(ModOptions.SoundRendering);
            if (rendering != ModOptions.SoundRendering.DefaultValue)
            {
                _log.Info($"Sound rendering: {rendering} (SoundRendering in settings.txt).");
            }

            IAudioDevice soundDevice = makeSoundDevice(rendering);

            // The director (round 111, step 3 of the sound engine): who is heard when
            // more than one of the mod's sound systems has something to say. What the
            // player asks for (a sweep, the sound check's two ticks) goes before
            // standing guidance (the path beacon).
            var soundDirector = new Audio.SoundDirector(_clock);
            _soundCheck = new Audio.SoundCheck(soundDevice, _screenReader, _log, _clock, runElsewhere, soundDirector, bindings);
            _soundCheckHotkeys = new SoundCheckHotkeys(Keys, _soundCheck.OnKey);

            // The mod's cue sounds on that device (round 108): one bank for everything
            // that plays cues. Nothing is made here; a cue is made when it is first needed.
            var cueSounds = new Audio.CuePlayer(soundDevice);

            // The hearing quiz (round 106, step 1c): a screen of the mod at the main menu,
            // on the same sound device. It is put on the screen stack like a screen of
            // the game, and taken off when it closes.
            _hearingQuiz = new HearingQuiz(
                soundDevice,
                _screenReader,
                _log,
                _clock,
                () => location.IsAtMainMenu,
                _soundCheck.EnsureOpen,
                quiz => coordinator.OnMovieLoaded("HearingQuiz", quiz, () => true, () => quiz.IsOpen),
                quiz => coordinator.OnMovieReleased(quiz),
                cues: cueSounds);

            // The path beacon (round 108, step 2): off unless the player switched it on,
            // now or in an earlier session. Being on loads nothing here: the sound output
            // is opened in the first scene that needs it. Its switch and its three
            // sounds are settings; the store hands a change on to it (round 110).
            PathBeacon = new Audio.PathBeacon(
                cueSounds,
                _screenReader,
                _log,
                _clock,
                _soundCheck.EnsureOpen,
                store.IsOn(ModOptions.PathBeacon),
                on => store.Set(ModOptions.PathBeacon, on ? "true" : "false"),
                director: soundDirector,
                keys: bindings);
            UseBeaconSounds();

            // The sweep (round 111, step 3): Slash in a scene plays what is around the
            // player, each kind of thing with its own sound (round 121). Nothing is
            // loaded or opened for it before the first press.
            Sweep = new Audio.SurroundSweep(
                cueSounds,
                _screenReader,
                _log,
                _clock,
                _soundCheck.EnsureOpen,
                soundDirector);

            // Pulses (round 144, the rest of step 3): everyone near the player repeats
            // their kind's sound by themselves. Off unless the player switched them on,
            // on the options screen; being on loads nothing here. Which kinds sound is
            // a switch for each, and a kind's sound is the one it has in a sweep.
            Pulses = new Audio.Pulses(
                cueSounds,
                _log,
                _clock,
                _soundCheck.EnsureOpen,
                soundDirector,
                store.IsOn(ModOptions.Pulses),
                on => store.Set(ModOptions.Pulses, on ? "true" : "false"));
            foreach (KeyValuePair<ModOption, Audio.SweepKind> kind in ModOptions.PulseKinds)
            {
                Pulses.SetOn(kind.Value, store.IsOn(kind.Key));
            }

            Pulses.Pace = Audio.PulsePace.FromSetting(store.Get(ModOptions.PulsesCalmPace));
            foreach (KeyValuePair<ModOption, Audio.SweepKind> sound in ModOptions.SweepSounds)
            {
                UseSoundOfKind(sound.Value, store.Get(sound.Key));
            }

            Sweep.LeavesGuidanceOn = store.IsOn(ModOptions.BeaconDuringSweep);
            if (store.IsOn(ModOptions.PathBeacon))
            {
                _log.Info("The path beacon is on (PathBeacon in settings.txt).");
            }

            if (store.IsOn(ModOptions.Pulses))
            {
                _log.Info("Pulses are on (Pulses in settings.txt).");
            }

            // The pace is judged by ear, so a session's log says at which one it was heard
            // (round 146). A change on the options screen has that screen's own line.
            string calmPace = store.Get(ModOptions.PulsesCalmPace);
            if (calmPace != ModOptions.PulsesCalmPace.DefaultValue)
            {
                _log.Info($"Pulses keep a calm pace of {ModOptions.PulsesCalmPace.WordsFor(calmPace)} ({ModSettings.PulsesCalmSecondsKey} in settings.txt).");
            }

            store.Changed += OnSettingChanged;
            _hearingQuizHotkeys = new HearingQuizHotkeys(Keys, _hearingQuiz);

            // The mod's options screen (round 110): Ctrl plus F11, wherever the game
            // is. While it is open it has the keyboard to itself and a running game
            // is paused, the way the game's own dialogs do both (the modal host).
            // Nothing of it exists in the game while it is closed.
            var gameKeyNames = new GameKeyNames(GameKeys, _log);
            _controls = new ControlsTab(
                bindings, modes, input, _screenReader, _log, choices => writeKeys(KeyFile.Write(choices, bindings.Actions)),
                gameKeyNames.Of, gameKeyOptions ?? throw new ArgumentNullException(nameof(gameKeyOptions)), gameKeyNames.Of);
            Action<OwnScreen> OntoTheStackAs(string movie) => shown => coordinator.OnMovieLoaded(movie, shown, () => true, () => shown.IsOpen);
            _modOptions = new ModOptionsScreen(
                store,
                _controls,
                _screenReader,
                _log,
                _modalHost,
                OntoTheStackAs("ModOptions"),
                coordinator.OnMovieReleased,
                _soundCheck.EnsureOpen,
                // A newly chosen sound, once, five meters straight ahead.
                cue => cueSounds.Play(cue, Audio.Placement.Place(0f, 0f, 5f, cueSounds.Coding)),
                WhatHasTheKeyboard,
                () => _modOptions == null || coordinator.IsOnTop(_modOptions));
            _modOptionsHotkeys = new OwnScreenHotkeys(Keys, _modOptions, AnywhereActions.Options);

            // Slash on the open map, and from a menu behind its panel: the list of the map's notices
            // (round 158), and in an army a short list of these and the army's panel (round 160).
            // Each has the keyboard and stops the time as the options do, one at a time.
            _noticesList = new MapNoticesScreen(
                mapNotices, new KeyQuestion(input, modes), _mapLookupHotkeys.TheGameTurnsTheCameraTo, Coordinator.BeginAtTheHeading,
                _screenReader, _log, _modalHost,
                OntoTheStackAs("MapNotices"), coordinator.OnMovieReleased, WhatHasTheKeyboard, () => coordinator.IsOnTop(_noticesList!));
            _armyPanel = new ArmyPanelScreen(
                army, _screenReader, _log, _modalHost,
                OntoTheStackAs("ArmyPanel"), coordinator.OnMovieReleased, WhatHasTheKeyboard, () => coordinator.IsOnTop(_armyPanel!));
            _noticesOrArmy = new NoticesOrArmyScreen(
                mapNotices, _noticesList.Toggle, _armyPanel.Toggle, _screenReader, _log, _modalHost,
                OntoTheStackAs("NoticesOrArmy"), coordinator.OnMovieReleased, WhatHasTheKeyboard, () => coordinator.IsOnTop(_noticesOrArmy!));
            Func<bool> onTheOpenMap = OwnScreenHotkeys.OnTheOpenMap(location, () => coordinator.MapKeysReach);
            IEnumerable<(OwnScreen, OwnScreenHotkeys)> bySlash = new OwnScreen[] { _noticesOrArmy, _noticesList, _armyPanel }.Select(
                screen => (screen, new OwnScreenHotkeys(
                    Keys, screen, MapActions.Notices, () => onTheOpenMap() && WhatSlashOpens == screen, ScreenActions.NextPanel)));

            // The engines of the player's siege (round 163), from a row of the siege's menu, over the
            // view that the map draws of them.
            _siegeEngines = new SiegeEnginesScreen(
                playerSiege, () => coordinator.TryGetCompanionViewModel(KnownScreens.SiegeViewCompanion), SiegeTooltips.HelperBeside,
                new KeyQuestion(input, modes), _screenReader, _log, _modalHost,
                OntoTheStackAs("SiegeEngines"), coordinator.OnMovieReleased, WhatHasTheKeyboard, () => coordinator.IsOnTop(_siegeEngines!));
            _onTheMap = bySlash.Append((_siegeEngines, new OwnScreenHotkeys(Keys, _siegeEngines))).ToArray();

            // The console (round 149): Alt plus Tilde, the game's own key for it. The engine
            // opens its silent window for that key and hides the keys from the game. The watch
            // notices both, shuts that window, and the mod's console comes up instead.
            _engineConsoleWatch = new EngineConsoleWatch(engineConsole, input, _log)
            {
                IsWanted = store.IsOn(ModOptions.SpeakingConsole),
            };
            _console = new ConsoleWindow(consoleGame, coordinator, _screenReader, _log, InTheConsolesWay);
            _consoleHotkeys = new ConsoleHotkeys(Keys, _console, () => _engineConsoleWatch.IsAltHeld);
            _consoleCheck = new ConsoleCheck(_console, coordinator, screens, clock, caret, _log);
            _optionsAtStart = readVariable(OptionsAtStartVariable) == "1";
            _consoleAtStart = readVariable(ConsoleAtStartVariable) == "1";
            _soundCheckAtStart = readVariable(SoundCheckAtStartVariable) == "1";
            _quizAtStart = readVariable(QuizAtStartVariable) == "1";
        }

        /// <summary>
        /// The settings file as it was read at the start. Two things hold from it until the
        /// game closes: the board game's wording and the achievements switch.
        /// </summary>
        internal ModSettings SettingsAtStart { get; }

        /// <summary>The settings as they are now: the options screen changes them while the game runs.</summary>
        internal SettingsStore Settings { get; }

        /// <summary>The one speech pipeline.</summary>
        internal IScreenReaderService ScreenReader => _screenReader;

        /// <summary>The narration of the game's screens.</summary>
        internal NarrationCoordinator Coordinator { get; }

        /// <summary>The screens the mod narrates, each with its declaration.</summary>
        internal ScreenDescriptorRegistry Catalog { get; }

        /// <summary>The path beacon, for the scenes.</summary>
        internal Audio.PathBeacon PathBeacon { get; }

        /// <summary>The sweep of what is around the player, for the scenes.</summary>
        internal Audio.SurroundSweep Sweep { get; }

        /// <summary>Pulses, for the scenes.</summary>
        internal Audio.Pulses Pulses { get; }

        /// <summary>The turn of the arrow keys in a scene, kept up by its two settings.</summary>
        internal ArrowTurn ArrowTurn { get; } = new ArrowTurn();

        /// <summary>The keyboard, asked by the catalog's actions: the key tables' one way to it, also in the scenes and in the patches.</summary>
        internal KeyReader Keys { get; }

        /// <summary>The keys of the mod's as they are now, and the game's read live: a player's choices are made through them, and the main menu's check reads them.</summary>
        internal KeyBindings Bindings { get; }

        /// <summary>The keys the game binds to its own actions now, for the scenes: the order panel's key is one.</summary>
        internal IGameKeyBindings GameKeys { get; }

        /// <summary>The switch to first person at the start of the session's first scene.</summary>
        internal FirstPersonStart FirstPersonStart { get; } = new FirstPersonStart();

        /// <summary>The combat mode, for the scenes: in it the fight's keys are the mod's alone.</summary>
        internal CombatMode CombatMode { get; }

        /// <summary>
        /// The keys a player chose on the Controls tab (round 153), from keys.txt beside
        /// settings.txt. A line that cannot be used keeps its key's default and is logged; a file
        /// that cannot be read leaves every key its default, and is left as it is. What the
        /// player is to hear of it, after the readiness; null for nothing.
        /// </summary>
        private string? LoadKeys(KeyBindings bindings, Func<string?> readKeys)
        {
            string? text;
            try
            {
                text = readKeys();
            }
            catch (Exception exception)
            {
                _log.Error("keys.txt could not be read; every key has its default, and the file is left as it is.", exception);
                return KeyFile.Unreadable;
            }

            if (text == null)
            {
                return null;
            }

            IReadOnlyList<string> passedOver = KeyFile.Load(text, bindings);
            foreach (string line in passedOver)
            {
                _log.Warn(line);
            }

            if (bindings.Choices.Count > 0)
            {
                _log.Info("keys.txt: " + string.Join(", ", bindings.Choices.All
                    .OrderBy(choice => choice.Key, StringComparer.Ordinal)
                    .Select(choice => choice.Key + "=" + (choice.Value?.ToString() ?? KeyFile.NoKey))) + ".");
            }

            return passedOver.Count == 0 ? null : KeyFile.LinesPassedOver(passedOver.Count);
        }

        /// <summary>
        /// The game is about to show its first screen, and again at every return to the main
        /// menu: speech is made ready the first time, and the readiness said.
        /// </summary>
        internal void BeforeInitialScreen()
        {
            if (_speechInitialized)
            {
                return; // Called again whenever the game returns to the initial menu.
            }

            _speechInitialized = true;
            try
            {
                _speechController.Initialize();
                _screenReader.Announce("Bannerlord Access ready.", AnnouncementPriority.High);
                _log.Info("Speech initialized; readiness announced.");
                if (_keysNotice != null)
                {
                    _screenReader.Announce(_keysNotice, AnnouncementPriority.High);
                }
                if (_soundCheckAtStart)
                {
                    _log.Info("Sound check asked for at start (" + SoundCheckAtStartVariable + ").");
                    _soundCheck.RunUnattended();
                }
            }
            catch (Exception exception)
            {
                _log.Error("Speech initialization failed.", exception);
            }
        }

        /// <summary>
        /// A screen of the game was taken off. Screens that close without releasing their
        /// movie (Options) leave a dead context: it is cleared, and the screen below
        /// announced, in the next frame, after the screen's layers are gone.
        /// </summary>
        internal void ScreenPopped() => _screenPopPending = true;

        /// <summary>
        /// The campaign map came, at a load or with a new campaign and not after a scene: it is
        /// announced in the next frame, once the screen settles.
        /// </summary>
        internal void MapScreenPushed() => _mapArrivalPending = true;

        /// <summary>The unattended tour (round 131), over the game the start hands in with the tour's belt on.</summary>
        internal void StartTour(ITourGame game) => _tour = new TourCourse(TourStops.All, game, Coordinator, _clock, _log);

        /// <summary>One frame of the game: the filter in its place, the keys of the mod's parts, timed, then the tour.</summary>
        internal void Tick(float dt)
        {
            try
            {
                _keyFilter.Tick(_location.IsInScene);
                if (_screenPopPending)
                {
                    _screenPopPending = false;
                    Coordinator.OnScreenPopped();
                }

                // Before any key is read: the screen in front says whether it takes the keys
                // of every screen from the game (Enter, on the deployment screen and on the panel
                // beside a menu), and a row of a menu that waits takes Space (round 158).
                // While a player types, a key they chose without Ctrl is typed (round 153).
                _keyModes.Set(KeyMode.Screen, Coordinator.TakesScreenKeys);
                _keyModes.Set(KeyMode.WaitRow, Coordinator.TimeKeysReach == TimeKeysReach.BesideARow);
                _keyModes.IsTyping = _console.IsUp || Coordinator.IsSearchOpen || _caret.Read() != null;

                if (_mapArrivalPending)
                {
                    _mapArrivalPending = false;
                    _travelNavigator.Forget();
                    _partiesInSight.Forget();
                    _screenReader.Announce(MapHint.Arrival(Bindings), AnnouncementPriority.High);
                    _mapNotices.SayHowMany(_noticesOnTheMap, Bindings, IsInAnArmy);
                }

                long keysStarted = _keyPressTiming.Start();
                // The game's time keys first (round 158): a key is for the screen and the row
                // that were in front as it went down, and the next line acts on them.
                _mapTimeHotkeys.Tick();
                _hotkeys.Tick(dt);
                _mapStatusHotkeys.Tick();
                _mapTravelHotkeys.Tick();
                _mapLookupHotkeys.Tick(dt);
                _repeatingKey.Tick(dt);
                Coordinator.SayAgainWhatAKeyCutOff(_repeatingKey.HeldFor);

                // After the keys: what a key asks for goes before what comes by itself, and an
                // enemy's line waits behind the answer to a key of the same frame (round 158).
                _partiesInSight.Tick(dt);
                _siegeWatch.Tick(dt);
                _soundCheckHotkeys.Tick();
                _soundCheck.Tick();
                OpenSoundOutputAtTheMainMenu();
                if (_quizAtStart && _speechInitialized && Coordinator.HasFocusedNavigation)
                {
                    // The main menu is up and narrated: the unattended quiz may open over it.
                    _quizAtStart = false;
                    _log.Info("Hearing quiz asked for at start (" + QuizAtStartVariable + ").");
                    _hearingQuiz.RunUnattended();
                }

                // After the screen keys: an Escape or a numpad digit is the quiz's own.
                // The quiz does not open over the options screen or the console, as neither
                // of them opens over the quiz.
                if (!_modOptions.IsOpen && !_console.IsUp)
                {
                    _hearingQuizHotkeys.Tick();
                }

                _hearingQuiz.Tick();

                // The game's keys, read as the main menu comes up and no load is under way
                // (round 153): one of them, for the check start, and where the mod's keys meet
                // the game's beyond the catalog's own. And which keys the player's keyboard names
                // otherwise than a US one (round 164). Each line comes again only where it changed.
                bool atTheMainMenu = _location.IsAtMainMenu && !_screens.IsLoading;
                if (atTheMainMenu && !_atTheMainMenu)
                {
                    bool read = GameKeys.TryRead(GameKeyCheck.Sample, out Key? bound);
                    string? name = GameKeys.TryReadName(GameKeyCheck.Sample, out string named) ? named : null;
                    _log.DebugOnce(GameKeyCheck.Line(GameKeyCheck.Sample, read, bound, name));
                    _log.DebugOnce(GameKeyClashes.Line(Bindings));
                    _log.DebugOnce(KeyNames.Line());
                }

                _atTheMainMenu = atTheMainMenu;

                // The options screen: its own keys, and the keyboard kept while it is open.
                if (_optionsAtStart && IsTheMainMenuReady)
                {
                    _optionsAtStart = false;
                    RunOptionsCheck();
                }

                _modOptionsHotkeys.Tick();
                _modOptions.Tick();
                FinishOptionsCheck();
                foreach ((OwnScreen screen, OwnScreenHotkeys keys) in _onTheMap)
                {
                    keys.Tick();
                    screen.Tick();
                }

                // The console: the key that the engine hides, then its own keys while it is up.
                if (_engineConsoleWatch.Tick(_console.IsUp))
                {
                    _console.Toggle();
                }

                _consoleHotkeys.Tick(dt);
                if (_consoleAtStart && IsTheMainMenuReady)
                {
                    _consoleAtStart = false;
                    _log.Info("The console asked for at start (" + ConsoleAtStartVariable + ").");
                    _consoleCheck.Start();
                }

                _consoleCheck.Tick();
                _keyPressTiming.Finish(keysStarted, "on " + _screens.TopScreenName);
                TickTour();
            }
            catch (Exception exception)
            {
                // A failure on every frame would flood the file.
                _log.ErrorOnce("Navigation tick failed (further identical failures suppressed).", exception);
            }
        }

        /// <summary>
        /// The sound output at the main menu (round 145), for a start whose settings file
        /// asks for it. A cue that is on has the output opened in its first scene, where
        /// it is first needed. That took 12 and 16 seconds in two sessions, with the
        /// first sounds missing meanwhile; at the main menu it took under two seconds in
        /// every check start. Here the same asking is made at the main menu: once the
        /// menu's own load is over, and with speech ready, because a device that does not
        /// open is said aloud.
        ///
        /// Nothing is opened while no cue is on: nothing is loaded until the player
        /// switches a cue on. A cue asks once at a time, and one whose output did not
        /// open is switched off, so this may ask on every frame.
        /// </summary>
        private void OpenSoundOutputAtTheMainMenu()
        {
            if (!_soundOutputAtMainMenu || !_speechInitialized || !(PathBeacon.IsOn || Pulses.IsOn)
                || !_location.IsAtMainMenu || _screens.IsLoading)
            {
                return;
            }

            if (!_soundOutputAtMainMenuSaid)
            {
                _soundOutputAtMainMenuSaid = true;
                _log.Info("The sound output is opened at the main menu, for the sound cues that are on ("
                    + ModSettings.SoundOutputAtMainMenuKey + " in settings.txt).");
            }

            PathBeacon.EnsureOutput();
            Pulses.EnsureOutput();
        }

        /// <summary>
        /// A line of the game's message log. Normal priority: news joins the queue and never
        /// interrupts navigation speech; identical rapid repeats collapse in the dedup window
        /// (mashing a refused panel key speaks the refusal once).
        /// </summary>
        internal void OnMessage(string? text)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    return;
                }

                // A screen that is up may already say this line in its own words (the
                // board game's moves, round 94): the game's line would only repeat it.
                if (Coordinator.IsMessageMuted(text, _game.FindText))
                {
                    _log.Debug($"Message log line left unspoken (the screen says it itself): {text}");
                    return;
                }

                // In a scene U is the weapon mode key the mod answers itself, and also the
                // game's fleet panel key; its refusal after every press is left unspoken
                // there (round 98; SpeakFleetRefusalInScenes in settings.txt brings it back).
                if (SceneMessageMutes.IsMuted(text, _location.IsInScene, _speakFleetRefusalInScenes, _game.FindText))
                {
                    _log.Debug($"Message log line left unspoken (the fleet key's refusal in a scene): {text}");
                    return;
                }

                Coordinator.SayMessage(text!);
            }
            catch (Exception exception)
            {
                _log.Error("Message log narration failed.", exception);
            }
        }

        /// <summary>
        /// A notice of the campaign map, as the game puts it up. The game's own map hears of it
        /// after the mod, on the same event, so nothing that fails here may leave.
        /// </summary>
        internal void OnMapNotice(MapNotice notice, bool fromALoad)
        {
            try
            {
                _mapNotices.Came(notice, fromALoad);
            }
            catch (Exception exception)
            {
                _log.Error("The narration of a map notice failed.", exception);
            }
        }

        /// <summary>The sound watchdog, from the start's timer on a thread of its own. A failure is logged once and never thrown into the timer.</summary>
        internal void CheckSoundWatchdog()
        {
            try
            {
                _soundCheck.CheckWatchdog();
            }
            catch (Exception exception)
            {
                _log.ErrorOnce("The sound watchdog failed (further identical failures suppressed).", exception);
            }
        }

        /// <summary>A screen of the mod that is still open gives the keyboard back: the first thing at the end.</summary>
        internal void CloseScreens()
        {
            _modOptions.Close();
            foreach ((OwnScreen screen, _) in _onTheMap)
            {
                screen.Close();
            }

            _modalHost.Release();
        }

        /// <summary>
        /// The filter leaves the game's keyboard, and the sound device is closed before the
        /// process goes: an open device at exit is a way to hang, and a hang brings the
        /// game's safe mode question at the next start.
        /// </summary>
        public void Dispose()
        {
            _keyFilter.Close();
            _soundCheck.Dispose();
        }

        /// <summary>
        /// One frame of the unattended tour, when the check start asked for one (round 131).
        /// A failure of its course ends the tour at once: it is named, and nothing more is done.
        /// </summary>
        private void TickTour()
        {
            if (_tour == null || _tour.IsOver)
            {
                return;
            }

            try
            {
                _tour.Tick();
            }
            catch (Exception exception)
            {
                _tour = null;
                _log.Error(TourCourse.StoppedLine + " its course failed. Nothing more is done; the check start closes the game through its window.", exception);
            }
        }

        /// <summary>
        /// The main menu is up and narrated, and the loading screen that was still over it for a
        /// moment is gone, during which no screen of the mod's opens: a check that a start asks
        /// for may open its screen.
        /// </summary>
        private bool IsTheMainMenuReady => _speechInitialized && Coordinator.HasFocusedNavigation && !_screens.IsLoading;

        /// <summary>Why the console cannot open now, as a sentence, or null. A dialog of the game's it asks about itself.</summary>
        private string? InTheConsolesWay() =>
            _screens.IsLoading ? ScreenRefusals.TheGameIsLoading("The console") : WhatHasTheKeyboard();

        /// <summary>Whether the player's party is in an army: the map has the army's panel then (round 160).</summary>
        private bool IsInAnArmy => _army.Shown() != null;

        /// <summary>
        /// What Slash opens on the campaign map, and from a menu behind its panel. The owner's choice
        /// (round 160): the notices, and in an army a short list of the notices and the army's panel.
        /// </summary>
        private OwnScreen WhatSlashOpens => IsInAnArmy ? _noticesOrArmy : _noticesList;

        /// <summary>
        /// Why no screen of the mod's own opens now, as the sentence that asks to close something
        /// first, or null: another one of them is open, and one at a time has the keyboard, or a
        /// story notice is up, behind which its rows would rest (round 158). A screen that asks is
        /// not open itself.
        /// </summary>
        private string? WhatHasTheKeyboard() =>
            _hearingQuiz.IsOpen ? ScreenRefusals.TheQuizIsOpen
            : _modOptions.IsOpen ? ScreenRefusals.TheOptionsAreOpen
            : _noticesList.IsOpen ? ScreenRefusals.TheNoticesAreOpen
            : _armyPanel.IsOpen ? ScreenRefusals.TheArmyPanelIsOpen
            : _noticesOrArmy.IsOpen ? ScreenRefusals.TheShortListIsOpen
            : _siegeEngines.IsOpen ? ScreenRefusals.TheSiegeEnginesAreOpen
            : _console.IsUp ? ScreenRefusals.TheConsoleIsOpen
            : Coordinator.StoryNoticeRefusal;

        /// <summary>The path beacon's three sounds, as the settings have them now: at the start, and at a change of one.</summary>
        private void UseBeaconSounds() => PathBeacon.UseSounds(
            Settings.Get(ModOptions.BeaconOnCourseSound),
            Settings.Get(ModOptions.BeaconOffCourseSound),
            Settings.Get(ModOptions.BeaconBehindSound));

        /// <summary>
        /// A setting changed while the game runs (the options screen, the beacon's own
        /// key, or the settings file read again): whoever holds its value takes the new
        /// one. Options that are read at a start are not here; the options screen says
        /// when they take hold.
        /// </summary>
        private void OnSettingChanged(ModOption option)
        {
            SettingsStore store = Settings;
            if (option == ModOptions.PathBeacon)
            {
                PathBeacon.SetOn(store.IsOn(ModOptions.PathBeacon));
            }
            else if (option == ModOptions.BeaconOnCourseSound || option == ModOptions.BeaconOffCourseSound
                || option == ModOptions.BeaconBehindSound)
            {
                UseBeaconSounds();
            }
            else if (option == ModOptions.BeaconDuringSweep)
            {
                Sweep.LeavesGuidanceOn = store.IsOn(ModOptions.BeaconDuringSweep);
            }
            else if (option == ModOptions.Pulses)
            {
                Pulses.SetOn(store.IsOn(ModOptions.Pulses));
            }
            else if (option == ModOptions.PulsesCalmPace)
            {
                Pulses.Pace = Audio.PulsePace.FromSetting(store.Get(ModOptions.PulsesCalmPace));
            }
            else if (option == ModOptions.SpeakingConsole)
            {
                _engineConsoleWatch.IsWanted = store.IsOn(ModOptions.SpeakingConsole);
            }
            else if (option == ModOptions.FleetRefusalInScenes)
            {
                _speakFleetRefusalInScenes = store.IsOn(ModOptions.FleetRefusalInScenes);
            }
            else if (option == ModOptions.ArrowTurnStep || option == ModOptions.ArrowTurnRate)
            {
                ArrowTurn.Use(store.Get(ModOptions.ArrowTurnStep), store.Get(ModOptions.ArrowTurnRate));
            }

            foreach (KeyValuePair<ModOption, Audio.SweepKind> sound in ModOptions.SweepSounds)
            {
                if (option == sound.Key)
                {
                    UseSoundOfKind(sound.Value, store.Get(option));
                }
            }

            foreach (KeyValuePair<ModOption, Audio.SweepKind> kind in ModOptions.PulseKinds)
            {
                if (option == kind.Key)
                {
                    Pulses.SetOn(kind.Value, store.IsOn(option));
                }
            }
        }

        /// <summary>A kind's sound, in a sweep and as its pulse: one sound for a kind, wherever it is heard.</summary>
        private void UseSoundOfKind(Audio.SweepKind kind, string? cue)
        {
            Sweep.UseSound(kind, cue);
            Pulses.UseSound(kind, cue);
        }

        /// <summary>
        /// The unattended check of the options screen (tools\smoke-start.ps1 -Options): it
        /// opens over the main menu, and the log gets who has the keyboard before, while
        /// it is open, and after it has closed. No setting is touched.
        /// </summary>
        private void RunOptionsCheck()
        {
            _optionsCheckKeyboardBefore = _screens.KeyboardOwner;
            _log.Info("Options screen asked for at start (" + OptionsAtStartVariable + "). The keyboard is with '"
                + _optionsCheckKeyboardBefore + "'.");
            _modOptions.Toggle();
            bool open = _modOptions.IsOpen;
            _log.Info("Options check: " + (open ? "open" : "NOT open") + "; the keyboard is with '"
                + _screens.KeyboardOwner + "'; the mod's screen "
                + (_modOptions.HasKeyboard ? "has the keys" : "does NOT have the keys") + "; the engine is "
                + (_screens.IsPaused ? "paused" : "not paused") + ".");
            _optionsCheckCloseAt = open ? _clock.UtcNow.AddSeconds(2) : DateTime.MinValue;

            // Round 153: the Controls tab's keys, as its rows read them in the game.
            PanelRow[] keys = _controls.Rows().Where(row => row.Item?.Invoke() is KeySlot).ToArray();
            _log.Info($"Options check: the Controls tab has {keys.Length} keys; the first reads \"{(keys.Length == 0 ? string.Empty : keys[0].Text())}\".");

            // Round 156: the game's own keys, as the tab reads them from the game's own list,
            // with its four texts: a group's name, a key's, a key of the keyboard's, and an explanation.
            List<PanelRow> rows = _controls.Rows().ToList();
            int first = rows.FindIndex(row => row.Item?.Invoke() is ControlsTab.TheGamesKey);
            int count = rows.Count(row => row.Item?.Invoke() is ControlsTab.TheGamesKey);
            _log.Info(first < 1
                ? "Options check: the Controls tab has 0 keys of the game's: its own list could NOT be read."
                : $"Options check: the Controls tab has {count} keys of the game's; the first reads \"{rows[first].Text()}\" under \"{rows[first - 1].Text()}\", "
                    + $"and Period on it \"{((ControlsTab.TheGamesKey)rows[first].Item!()!).Explain()}\"");
        }

        private void FinishOptionsCheck()
        {
            if (_optionsCheckCloseAt == DateTime.MinValue || _clock.UtcNow < _optionsCheckCloseAt)
            {
                return;
            }

            _optionsCheckCloseAt = DateTime.MinValue;
            bool stillOpen = _modOptions.IsOpen;
            _modOptions.Close();
            string after = _screens.KeyboardOwner;
            _log.Info("Options check: " + (stillOpen ? "closed" : "it had closed by itself, NOT as expected")
                + "; the keyboard is with '" + after + "'"
                + (after == _optionsCheckKeyboardBefore ? ", as before" : ", and it was with '" + _optionsCheckKeyboardBefore + "' before: NOT the same")
                + "; the engine is " + (_screens.IsPaused ? "paused" : "not paused") + ".");
        }
    }
}
