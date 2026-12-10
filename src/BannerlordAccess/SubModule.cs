using System;
using System.Collections.Generic;
using System.IO;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using HarmonyLib;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess
{
    /// <summary>
    /// Module entry point. Wires services on load, initializes speech right before the initial
    /// menu appears, polls navigation keys per tick. Every lifecycle override is fully guarded:
    /// a narration failure must never take the game down.
    /// </summary>
    public sealed class SubModule : MBSubModuleBase
    {
        private const string HarmonyId = "dev.bannerlordaccess";

        /// <summary>The narration of the game's screens; none until the start has made it.</summary>
        private NarrationCoordinator? _coordinator;

        /// <summary>The mod's log; one that writes nothing until the start has opened its file.</summary>
        private LogService _log = new LogService(new NullLogSink());

        /// <summary>What the log and the speech cost (round 121): both report to it, and the key press timing asks it.</summary>
        private readonly OutputCost _outputCost = new OutputCost();

        /// <summary>The one clock (round 132): everything that waits or counts time is handed it.</summary>
        private readonly IClock _clock = new SystemClock();

        /// <summary>The timing of the mod's work in a frame a key went down (round 115): one for the whole game, handed to each scene.</summary>
        private Hooks.KeyPressTiming? _keyPressTiming;

        private FileLogSink? _fileSink;
        private ISpeechProvider? _speechProvider;
        private SpeechController? _speechController;
        private ScreenReaderService? _screenReader;
        private NavigationHotkeys? _hotkeys;
        private MapStatusHotkeys? _mapStatusHotkeys;
        private MapTravelHotkeys? _mapTravelHotkeys;
        private MapLookupHotkeys? _mapLookupHotkeys;
        private Audio.SoundCheck? _soundCheck;
        private SoundCheckHotkeys? _soundCheckHotkeys;
        private Audio.HearingQuiz? _hearingQuiz;
        private HearingQuizHotkeys? _hearingQuizHotkeys;
        private Audio.PathBeacon? _pathBeacon;
        private Audio.SurroundSweep? _sweep;
        private SettingsStore? _settings;
        private Hooks.GameModalHost? _modalHost;
        private ModOptionsScreen? _modOptions;
        private ModOptionsHotkeys? _modOptionsHotkeys;
        private readonly FirstPersonStart _firstPersonStart = new FirstPersonStart();
        private readonly ArrowTurn _arrowTurn = new ArrowTurn();
        private System.Threading.Timer? _soundWatchdogTimer;
        private bool _soundCheckAtStart;
        private bool _quizAtStart;
        private bool _optionsAtStart;
        private DateTime _optionsCheckCloseAt;
        private string? _optionsCheckKeyboardBefore;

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
        /// Set to 1 by <c>tools\smoke-start.ps1 -Tour</c> for the game it starts, which then
        /// continues the latest save (round 131): nothing is spoken, the belt refuses every
        /// save, and the tour's course opens the screens reached from the map and walks their
        /// rows into the log. Read once at load; never set by the mod.
        /// </summary>
        internal const string TourAtStartVariable = TourCourse.StartVariable;

        /// <summary>The unattended tour's course, while one runs; null in every other start.</summary>
        private TourCourse? _tour;

        private bool _speechInitialized;
        private bool _screenPopPending;
        private bool _mapArrivalPending;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                string moduleBinDirectory = Path.GetDirectoryName(typeof(SubModule).Assembly.Location)!;
                string moduleRoot = Path.GetFullPath(Path.Combine(moduleBinDirectory, "..", ".."));

                // The log lies where the game keeps the player's own files, a place the game
                // is asked for, and in the game's folder only where that place cannot be used
                // (round 126). A start can name a folder for it, and a check start does.
                // LogFolder says why.
                string? playersLogFolder = Abstractions.Adapters.PlayerFiles.FolderOf(
                    LogFolder.InPlayersFiles, FileLogSink.FileName, out string? notNamed);
                IReadOnlyList<LogChoice> logFolders = LogFolder.Choices(
                    Environment.GetEnvironmentVariable(LogFolder.NamedBy), playersLogFolder, moduleRoot);
                string? refused = null;
                _fileSink = LogFolder.OpenFirst(
                    logFolders,
                    folder =>
                    {
                        FileLogSink? sink = FileLogSink.TryCreate(folder, _outputCost, out string? failure);
                        refused ??= failure;
                        return sink;
                    },
                    out LogChoice? logFolder);
                _log = new LogService((ILogSink?)_fileSink ?? new NullLogSink());
                _log.Info($"Bannerlord Access loading from {moduleBinDirectory}.");
                LogBuild();
                _keyPressTiming = new Hooks.KeyPressTiming(_outputCost, _log);

                // The mod's own words follow the language of the game's texts, asked anew for
                // every sentence (round 129). Until the game has set its language, it is English.
                Words.Use(new Translator(new Abstractions.Adapters.GameTextLanguage(), _log));
                LogNote? logPlace = LogFolder.NoteFor(logFolder, playersLogFolder);
                if (logPlace != null && logPlace.IsWarning)
                {
                    // Why a player's log has no place there: the game named none, or the
                    // folder it named took no log.
                    string? reason = playersLogFolder == null ? notNamed : refused;
                    _log.Warn(reason == null ? logPlace.Text : logPlace.Text + " The reason: " + reason);
                }
                else if (logPlace != null)
                {
                    _log.Info(logPlace.Text);
                }

                // The settings file first: it decides the behaviors a player can switch.
                // Two things are read once here and hold until the game closes: the board
                // game's wording (at registration) and the achievements switch (at
                // patching). Everything else is read through the store, which the options
                // screen changes while the game runs (round 110).
                string settingsPath = Path.Combine(moduleRoot, ModSettings.FileName);
                ModSettings settings;
                try
                {
                    settings = ModSettings.Load(settingsPath);
                }
                catch (Exception exception)
                {
                    _log.Error("settings.txt could not be read; the mod starts with its defaults, and the file is left as it is.", exception);
                    settings = new ModSettings();
                }
                var store = new SettingsStore(
                    () => ModSettings.Load(settingsPath),
                    current => current.Save(settingsPath),
                    _log);
                _settings = store;
                _speakFleetRefusalInScenes = store.IsOn(ModOptions.FleetRefusalInScenes);
                _arrowTurn.Use(store.Get(ModOptions.ArrowTurnStep), store.Get(ModOptions.ArrowTurnRate));
                if (store.IsOn(ModOptions.AttackTimingLog))
                {
                    _log.Info("Attack timing is being logged (LogAttackTiming in settings.txt).");
                }

                var registry = new ScreenDescriptorRegistry();
                KnownScreens.RegisterAll(registry, settings, DescribeOrderPanel);
                // The mod's own screens: no game view model behind them, so they are no part
                // of the catalog that is checked against the game's assemblies.
                registry.Register(typeof(Audio.HearingQuiz).FullName!, Audio.HearingQuiz.CreateDescriptor());
                registry.Register(typeof(ModOptionsScreen).FullName!, ModOptionsScreen.CreateDescriptor());

                // An unattended tour speaks nothing, by the owner's word: its lines go into the log only.
                bool tourAtStart = Environment.GetEnvironmentVariable(TourAtStartVariable) == "1";
                if (tourAtStart)
                {
                    _log.Info("Unattended tour asked for at start (" + TourAtStartVariable + "): nothing is spoken, and every line goes into the log.");
                }

                _speechProvider = tourAtStart ? new SilentSpeechProvider() : new TolkSpeechProvider(moduleBinDirectory, _log);
                _speechController = new SpeechController(_speechProvider, _log, _outputCost);
                var scheduler = new NarrationScheduler(_clock, TimeSpan.FromMilliseconds(500));
                _screenReader = new ScreenReaderService(_speechController, scheduler, _log);
                // The encyclopedia's search box: the movie patch shows the helper where it
                // lies, and a search session gives it the keyboard.
                var searchField = new Hooks.EncyclopediaSearchFieldFocus(_log);
                _coordinator = new NarrationCoordinator(
                    _screenReader, registry, _log, PlayActivationClick,
                    tryFocusSearchField: searchField.TryFocus,
                    releaseSearchField: searchField.Release,
                    // Ctrl+Period's link route: the game's own encyclopedia jump
                    // (the very call the menu overlay's Encyclopedia action makes).
                    openEncyclopediaLink: OpenEncyclopediaLink,
                    playGameSound: PlayGameSound);
                // The seams the key tables read through: keys, where the player is, and
                // the portrait-lock sentry — all faked under the offline tests.
                var input = new GameInputSource();
                var location = new Abstractions.Adapters.GameLocation();
                _hotkeys = new NavigationHotkeys(_coordinator, input, _log);
                _mapStatusHotkeys = new MapStatusHotkeys(
                    new Abstractions.Adapters.CampaignStatusAdapter(_log), _screenReader, input, location);
                var travelNavigator = new MapTravelNavigator(
                    _screenReader, new Abstractions.Adapters.MapTravelAdapter(_log), _log);
                _mapTravelHotkeys = new MapTravelHotkeys(
                    travelNavigator,
                    () => _coordinator?.HasFocusedNavigation == true,
                    input,
                    location,
                    new Hooks.PortraitLockSentry(_log));
                // Map lookup (rounds 84-86): the panned camera reads the point under it,
                // Shift+G clicks where it looks, PageUp/PageDown zoom. A showing story
                // notice owns the map (it waits for Enter), so the lookup yields to it.
                _mapLookupHotkeys = new MapLookupHotkeys(
                    _screenReader,
                    new Abstractions.Adapters.MapLookupAdapter(_log),
                    travelNavigator,
                    () => _coordinator?.HasFocusedNavigation == true || _coordinator?.IsModalOverlayShowing == true,
                    input,
                    location,
                    _log);

                // The sound check (round 100, step 1a of the sound engine). Nothing is
                // loaded or opened here: the sound library enters the process at the first
                // F11 press and not before. The timer is the watchdog's: the mixer has a
                // thread of its own, so a game that stops ticking must have its device
                // paused from outside the game's thread.
                // How it renders is the option "Sound rendering", read here once: a device
                // renders one way for as long as it is open (round 111).
                string rendering = store.Get(ModOptions.SoundRendering);
                if (rendering != ModOptions.SoundRendering.DefaultValue)
                {
                    _log.Info($"Sound rendering: {rendering} (SoundRendering in settings.txt).");
                }

                var soundDevice = new Abstractions.Adapters.OpenAlDevice(
                    moduleBinDirectory, _log, Path.Combine(moduleRoot, "Logs"), Audio.SoundRendering.Layout(rendering));

                // The director (round 111, step 3 of the sound engine): who is heard when
                // more than one of the mod's sound systems has something to say. What the
                // player asks for (a sweep, the sound check's two ticks) goes before
                // standing guidance (the path beacon).
                var soundDirector = new Audio.SoundDirector(_clock);
                _soundCheck = new Audio.SoundCheck(
                    soundDevice,
                    _screenReader,
                    _log,
                    _clock,
                    director: soundDirector);
                _soundCheckHotkeys = new SoundCheckHotkeys(input, _soundCheck.OnKey);

                // The mod's cue sounds on that device (round 108): one bank for everything
                // that plays cues. Nothing is made here; a cue is made when it is first needed.
                var cueSounds = new Audio.CuePlayer(soundDevice);

                // The hearing quiz (round 106, step 1c): a screen of the mod at the main menu,
                // on the same sound device. It is put on the screen stack like a screen of
                // the game, and taken off when it closes.
                Audio.SoundCheck soundCheck = _soundCheck;
                _hearingQuiz = new Audio.HearingQuiz(
                    soundDevice,
                    _screenReader,
                    _log,
                    _clock,
                    () => location.IsAtMainMenu,
                    soundCheck.EnsureOpen,
                    quiz => _coordinator?.OnMovieLoaded("HearingQuiz", quiz, () => true, () => quiz.IsOpen),
                    quiz => _coordinator?.OnMovieReleased(quiz),
                    cues: cueSounds);

                // The path beacon (round 108, step 2): off unless the player switched it on,
                // now or in an earlier session. Being on loads nothing here: the sound output
                // is opened in the first scene that needs it. Its switch and its three
                // sounds are settings; the store hands a change on to it (round 110).
                _pathBeacon = new Audio.PathBeacon(
                    cueSounds,
                    _screenReader,
                    _log,
                    _clock,
                    soundCheck.EnsureOpen,
                    store.IsOn(ModOptions.PathBeacon),
                    on => store.Set(ModOptions.PathBeacon, on ? "true" : "false"),
                    director: soundDirector);
                _pathBeacon.UseSounds(
                    store.Get(ModOptions.BeaconOnCourseSound),
                    store.Get(ModOptions.BeaconOffCourseSound),
                    store.Get(ModOptions.BeaconBehindSound));

                // The sweep (round 111, step 3): Slash in a scene plays what is around the
                // player, each kind of thing with its own sound (round 121). Nothing is
                // loaded or opened for it before the first press.
                _sweep = new Audio.SurroundSweep(
                    cueSounds,
                    _screenReader,
                    _log,
                    _clock,
                    soundCheck.EnsureOpen,
                    soundDirector);
                foreach (KeyValuePair<ModOption, Audio.SweepKind> sound in ModOptions.SweepSounds)
                {
                    _sweep.UseSound(sound.Value, store.Get(sound.Key));
                }

                _sweep.LeavesGuidanceOn = store.IsOn(ModOptions.BeaconDuringSweep);
                if (store.IsOn(ModOptions.PathBeacon))
                {
                    _log.Info("The path beacon is on (PathBeacon in settings.txt).");
                }

                store.Changed += OnSettingChanged;
                _hearingQuizHotkeys = new HearingQuizHotkeys(input, _hearingQuiz);

                // The mod's options screen (round 110): Ctrl plus F11, wherever the game
                // is. While it is open it has the keyboard to itself and a running game
                // is paused, the way the game's own dialogs do both (GameModalHost).
                // Nothing of it exists in the game while it is closed.
                _modalHost = new Hooks.GameModalHost(_log);
                Audio.HearingQuiz quiz = _hearingQuiz;
                _modOptions = new ModOptionsScreen(
                    store,
                    _screenReader,
                    _log,
                    _modalHost,
                    shown => _coordinator?.OnMovieLoaded("ModOptions", shown, () => true, () => shown.IsOpen),
                    hidden => _coordinator?.OnMovieReleased(hidden),
                    soundCheck.EnsureOpen,
                    // A newly chosen sound, once, five meters straight ahead.
                    cue => cueSounds.Play(cue, Audio.Placement.Place(0f, 0f, 5f, cueSounds.Coding)),
                    () => quiz.IsOpen ? "Close the hearing quiz first." : null,
                    () => _modOptions == null || _coordinator?.IsOnTop(_modOptions) != false);
                _modOptionsHotkeys = new ModOptionsHotkeys(input, _modOptions);
                _optionsAtStart = Environment.GetEnvironmentVariable(OptionsAtStartVariable) == "1";
                _soundWatchdogTimer = new System.Threading.Timer(_ => CheckSoundWatchdog(), null, 100, 100);
                _soundCheckAtStart = Environment.GetEnvironmentVariable(SoundCheckAtStartVariable) == "1";
                _quizAtStart = Environment.GetEnvironmentVariable(QuizAtStartVariable) == "1";

                // The patches' one way in (round 132), opened before the first patch is on.
                // The tour's belt is made for a tour only, and put on below.
                Hooks.HarmonyPatches.TourSaveBelt? belt = tourAtStart ? new Hooks.HarmonyPatches.TourSaveBelt(_log) : null;
                Hooks.HarmonyPatches.PatchContext.Open(_log, _coordinator, searchField, belt);
                var harmony = new Harmony(HarmonyId);
                harmony.PatchAll(typeof(SubModule).Assembly);
                // Opt-in only: the achievement patches never ride PatchAll.
                if (settings.EnableAchievements)
                {
                    Hooks.HarmonyPatches.AchievementPatches.TryApply(harmony, _log);
                }
                else
                {
                    _log.Debug("Achievement patches not requested (settings.txt EnableAchievements is off).");
                }

                // The tour: only with its belt on, which refuses every save while it runs.
                if (belt != null && belt.TryApply(harmony))
                {
                    _tour = new TourCourse(
                        TourStops.All,
                        new Abstractions.Adapters.TourGameAdapter(_log, () => belt.Refusals),
                        _coordinator,
                        _clock,
                        _log);
                }
                else if (tourAtStart)
                {
                    _log.Error(TourCourse.StoppedLine + " without its belt there is no tour. Nothing is opened.");
                }
                // Screens that close without ReleaseMovie (Options) leave a dead context;
                // the pop event triggers a purge + restore announcement one tick later,
                // after the popped screen's layers have actually been finalized.
                ScreenManager.OnPopScreen += OnScreenPopped;
                ScreenManager.OnPushScreen += OnScreenPushed;
                // The bottom-left message log (public static event, no patch needed):
                // panel-key refusals ("You cannot open the clan screen..."), relation
                // and quest updates, battle notices — feedback sighted players glance at.
                TaleWorlds.Library.InformationManager.DisplayMessageInternal += OnInformationMessage;
                _log.Info("Services wired and Harmony patches applied.");
                // Which .NET runtime the game runs the mod on (round 98). The game's folder
                // ships a Mono library beside the .NET Framework's loader and the process
                // loads both, so the files do not say; the running code does. It decides
                // what a native or COM-based library (a sound output, for one) can rely on.
                _log.Info(RuntimeLine.Describe(
                    System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                    Environment.Is64BitProcess,
                    System.Runtime.GCSettings.IsServerGC,
                    System.Runtime.GCSettings.LatencyMode.ToString()));
            }
            catch (Exception exception)
            {
                _log.Error("OnSubModuleLoad failed.", exception);
            }
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            SetPlainWindowTitle();
            if (_speechInitialized)
            {
                return; // Fires again whenever the game returns to the initial menu.
            }

            _speechInitialized = true;
            try
            {
                _speechController?.Initialize();
                _screenReader?.Announce("Bannerlord Access ready.", AnnouncementPriority.High);
                _log.Info("Speech initialized; readiness announced.");
                if (_soundCheckAtStart)
                {
                    _log.Info("Sound check asked for at start (" + SoundCheckAtStartVariable + ").");
                    _soundCheck?.RunUnattended();
                }
            }
            catch (Exception exception)
            {
                _log.Error("Speech initialization failed.", exception);
            }
        }

        /// <summary>
        /// The order panel as the mod's behavior in the running scene reads it, for the
        /// order overlay; null outside a scene (round 132: asked of the game's scene).
        /// </summary>
        private static string? DescribeOrderPanel()
            => Mission.Current?.GetMissionBehavior<Hooks.AccessMissionBehavior>()?.DescribeOrderPanel();

        /// <summary>
        /// Which build this is (round 115): a report from the game is held against the build
        /// it was made with. <see cref="BuildName"/> puts the name together.
        /// </summary>
        private void LogBuild()
        {
            try
            {
                System.Reflection.Assembly assembly = typeof(SubModule).Assembly;
                string? version = (Attribute.GetCustomAttribute(assembly, typeof(System.Reflection.AssemblyInformationalVersionAttribute))
                    as System.Reflection.AssemblyInformationalVersionAttribute)?.InformationalVersion;
                _log.Info("Build: " + BuildName.Of(version, File.GetLastWriteTime(assembly.Location)) + ".");
            }
            catch (Exception exception)
            {
                _log.Error("The build could not be named.", exception);
            }
        }

        /// <summary>
        /// The game titles its window "Mount and Blade II Bannerlord - Singleplayer" and
        /// the engine appends the process id, the build folder, the compiler and the
        /// modules path (Module.SetWindowTitle → Utilities.ProcessWindowTitle,
        /// decompile-verified; every player sees it). A screen reader announces that
        /// whole string on every Alt+Tab, so the mod sets the game's own application
        /// name instead (user request, round 82). Re-applied on every return to the
        /// main menu in case the window was recreated.
        /// </summary>
        private void SetPlainWindowTitle()
        {
            try
            {
                string name = TaleWorlds.Engine.Utilities.GetApplicationName();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    TaleWorlds.Engine.Utilities.SetWindowTitle(name);
                }
            }
            catch (Exception exception)
            {
                _log.Error("Setting the window title failed.", exception);
            }
        }

        // Must be the Before variant: Mission.AfterStart runs the OnBehaviorInitialize loop
        // between the two submodule hooks, and AddMissionBehavior itself only calls
        // OnCreated — a behavior added in OnMissionBehaviorInitialize never gets
        // OnBehaviorInitialize (verified from the decompiled v1.4.7 Mission.AfterStart).
        public override void OnBeforeMissionBehaviorInitialize(Mission mission)
        {
            base.OnBeforeMissionBehaviorInitialize(mission);
            try
            {
                if (_screenReader == null || _keyPressTiming == null)
                {
                    return;
                }

                // Both options are read as a scene begins (round 110): a change made on
                // the options screen holds from the next scene on.
                SettingsStore? settings = _settings;
                _firstPersonStart.BeginScene();
                mission.AddMissionBehavior(new Hooks.AccessMissionBehavior(
                    _screenReader, _log, _coordinator, _keyPressTiming, _clock,
                    settings != null && settings.IsOn(ModOptions.AttackTimingLog),
                    _pathBeacon,
                    _firstPersonStart,
                    () => settings != null && settings.IsOn(ModOptions.StartInFirstPerson),
                    _arrowTurn,
                    _sweep));
                _log.Info("Mission behavior attached.");
            }
            catch (Exception exception)
            {
                _log.Error("OnBeforeMissionBehaviorInitialize failed.", exception);
            }
        }

        /// <summary>
        /// Ctrl+Period's link route with the game's own gates checked first (round 87: on
        /// prisoner rows the jump was invoked and nothing followed, silently). A link is
        /// "{page identifier}-{string id}" (CharacterObject.EncyclopediaLink,
        /// decompile-verified); the page must know the identifier, the object must exist
        /// and pass the page's IsValidEncyclopediaItem (the same check the party card's
        /// own right-click makes), and the manager must hold the navigator bar's link
        /// callback. Returns the refusal to speak, or null once the game's GoToLink ran.
        /// </summary>
        private string? OpenEncyclopediaLink(string link)
        {
            TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaManager? manager =
                TaleWorlds.CampaignSystem.Campaign.Current?.EncyclopediaManager;
            if (manager == null)
            {
                return "The encyclopedia is not available here.";
            }

            int dash = link.IndexOf('-');
            if (dash <= 0 || dash == link.Length - 1)
            {
                _log.Warn($"Encyclopedia link without a page part: '{link}'.");
                return "No encyclopedia entry here.";
            }

            string pageType = link.Substring(0, dash);
            string stringId = link.Substring(dash + 1);
            TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaPage? page = null;
            foreach (TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaPage candidate in manager.GetEncyclopediaPages())
            {
                if (Array.IndexOf(candidate.GetIdentifierNames(), pageType) >= 0)
                {
                    page = candidate;
                    break;
                }
            }

            if (page == null)
            {
                _log.Warn($"Encyclopedia link names an unknown page: '{link}'.");
                return "No encyclopedia entry here.";
            }

            TaleWorlds.ObjectSystem.MBObjectBase? target = page.GetObject(pageType, stringId);
            if (target == null || !page.IsValidEncyclopediaItem(target))
            {
                _log.Debug($"Encyclopedia link refused by its page: '{link}' ({(target == null ? "no such object" : "not a valid entry")}).");
                return "No encyclopedia page for this entry.";
            }

            if (Narration.ReflectionAccess.ReadProperty<object>(manager, "_executeLink", _log) == null)
            {
                _log.Warn($"The encyclopedia's link callback is not set; '{link}' cannot open from here.");
                return "The encyclopedia cannot open from here.";
            }

            _log.Debug(
                $"Encyclopedia link '{link}' from state {TaleWorlds.Core.GameStateManager.Current?.ActiveState?.GetType().Name ?? "none"}, "
                + $"top screen {TaleWorlds.ScreenSystem.ScreenManager.TopScreen?.GetType().Name ?? "none"}.");
            manager.GoToLink(pageType, stringId);
            return null;
        }

        /// <summary>
        /// The mouse path plays button audio at the widget layer our ViewModel invocations
        /// bypass; this is the same call the game's own views make around their actions
        /// (experimental — remove or make configurable if doubles annoy in the field).
        /// </summary>
        private static void PlayActivationClick() => PlayGameSound("event:/ui/default");

        /// <summary>One of the game's interface sounds: the click above, or the sound a screen names for a button of its own (round 122).</summary>
        private static void PlayGameSound(string eventPath)
        {
            try
            {
                TaleWorlds.MountAndBlade.View.UISoundsHelper.PlayUISound(eventPath);
            }
            catch
            {
                // Sound is garnish; a missing audio backend must never break activation.
            }
        }

        private void OnScreenPopped(ScreenBase poppedScreen)
        {
            _screenPopPending = true; // handled next tick, after the screen's layers finalize
        }

        private void OnScreenPushed(ScreenBase pushedScreen)
        {
            if (pushedScreen?.GetType().FullName == Abstractions.Adapters.GameLocation.MapScreenTypeFullName)
            {
                _mapArrivalPending = true; // announced next tick, once the screen settles
            }
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            try
            {
                if (_screenPopPending)
                {
                    _screenPopPending = false;
                    _coordinator?.OnScreenPopped();
                }

                if (_mapArrivalPending)
                {
                    _mapArrivalPending = false;
                    _screenReader?.Announce(
                        "Campaign map. F1 date, F2 gold and party, F3 location, F4 character. "
                        + "Brackets choose destinations, G travels.",
                        AnnouncementPriority.High);
                }

                long keysStarted = _keyPressTiming?.Start() ?? 0;
                _hotkeys?.Tick();
                _mapStatusHotkeys?.Tick();
                _mapTravelHotkeys?.Tick();
                _mapLookupHotkeys?.Tick(dt);
                _soundCheckHotkeys?.Tick();
                _soundCheck?.Tick();
                if (_quizAtStart && _speechInitialized && _coordinator?.HasFocusedNavigation == true)
                {
                    // The main menu is up and narrated: the unattended quiz may open over it.
                    _quizAtStart = false;
                    _log.Info("Hearing quiz asked for at start (" + QuizAtStartVariable + ").");
                    _hearingQuiz?.RunUnattended();
                }

                // After the screen keys: an Escape or a numpad digit is the quiz's own.
                // The quiz does not open over the options screen, as the options screen
                // does not open over the quiz.
                if (_modOptions?.IsOpen != true)
                {
                    _hearingQuizHotkeys?.Tick();
                }

                _hearingQuiz?.Tick();

                // The options screen: its own keys, and the keyboard kept while it is open.
                if (_optionsAtStart && _speechInitialized && _coordinator?.HasFocusedNavigation == true
                    && !TaleWorlds.Engine.LoadingWindow.IsLoadingWindowActive)
                {
                    // The main menu is up and narrated, and the loading screen that was
                    // still over it for a moment is gone (the options do not open during
                    // a load): the unattended check may open over it.
                    _optionsAtStart = false;
                    RunOptionsCheck();
                }

                _modOptionsHotkeys?.Tick();
                _modOptions?.Tick();
                FinishOptionsCheck();
                _keyPressTiming?.Finish(keysStarted, "on " + (ScreenManager.TopScreen?.GetType().Name ?? "no screen"));
                TickTour();
            }
            catch (Exception exception)
            {
                // A failure on every frame would flood the file.
                _log.ErrorOnce("Navigation tick failed (further identical failures suppressed).", exception);
            }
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

        /// <summary>The setting for the fleet key's refusal in scenes: read at load, and kept up by the store.</summary>
        private bool _speakFleetRefusalInScenes;

        /// <summary>
        /// A setting changed while the game runs (the options screen, the beacon's own
        /// key, or the settings file read again): whoever holds its value takes the new
        /// one. Options that are read at a start are not here; the options screen says
        /// when they take hold.
        /// </summary>
        private void OnSettingChanged(ModOption option)
        {
            SettingsStore? store = _settings;
            if (store == null)
            {
                return;
            }

            if (option == ModOptions.PathBeacon)
            {
                _pathBeacon?.SetOn(store.IsOn(ModOptions.PathBeacon));
            }
            else if (option == ModOptions.BeaconOnCourseSound || option == ModOptions.BeaconOffCourseSound
                || option == ModOptions.BeaconBehindSound)
            {
                _pathBeacon?.UseSounds(
                    store.Get(ModOptions.BeaconOnCourseSound),
                    store.Get(ModOptions.BeaconOffCourseSound),
                    store.Get(ModOptions.BeaconBehindSound));
            }
            else if (option == ModOptions.BeaconDuringSweep && _sweep != null)
            {
                _sweep.LeavesGuidanceOn = store.IsOn(ModOptions.BeaconDuringSweep);
            }
            else if (option == ModOptions.FleetRefusalInScenes)
            {
                _speakFleetRefusalInScenes = store.IsOn(ModOptions.FleetRefusalInScenes);
            }
            else if (option == ModOptions.ArrowTurnStep || option == ModOptions.ArrowTurnRate)
            {
                _arrowTurn.Use(store.Get(ModOptions.ArrowTurnStep), store.Get(ModOptions.ArrowTurnRate));
            }

            foreach (KeyValuePair<ModOption, Audio.SweepKind> sound in ModOptions.SweepSounds)
            {
                if (option == sound.Key)
                {
                    _sweep?.UseSound(sound.Value, store.Get(option));
                }
            }
        }

        /// <summary>
        /// The unattended check of the options screen (tools\smoke-start.ps1 -Options): it
        /// opens over the main menu, and the log gets who has the keyboard before, while
        /// it is open, and after it has closed. No setting is touched.
        /// </summary>
        private void RunOptionsCheck()
        {
            _optionsCheckKeyboardBefore = ScreenManager.FocusedLayer?.Name ?? "nothing";
            _log.Info("Options screen asked for at start (" + OptionsAtStartVariable + "). The keyboard is with '"
                + _optionsCheckKeyboardBefore + "'.");
            _modOptions?.Toggle();
            bool open = _modOptions?.IsOpen == true;
            _log.Info("Options check: " + (open ? "open" : "NOT open") + "; the keyboard is with '"
                + (ScreenManager.FocusedLayer?.Name ?? "nothing") + "'; the mod's screen "
                + (_modOptions?.HasKeyboard == true ? "has the keys" : "does NOT have the keys") + "; the engine is "
                + (MBCommon.IsPaused ? "paused" : "not paused") + ".");
            _optionsCheckCloseAt = open ? _clock.UtcNow.AddSeconds(2) : DateTime.MinValue;
        }

        private void FinishOptionsCheck()
        {
            if (_optionsCheckCloseAt == DateTime.MinValue || _clock.UtcNow < _optionsCheckCloseAt)
            {
                return;
            }

            _optionsCheckCloseAt = DateTime.MinValue;
            bool stillOpen = _modOptions?.IsOpen == true;
            _modOptions?.Close();
            string after = ScreenManager.FocusedLayer?.Name ?? "nothing";
            _log.Info("Options check: " + (stillOpen ? "closed" : "it had closed by itself, NOT as expected")
                + "; the keyboard is with '" + after + "'"
                + (after == _optionsCheckKeyboardBefore ? ", as before" : ", and it was with '" + _optionsCheckKeyboardBefore + "' before: NOT the same")
                + "; the engine is " + (MBCommon.IsPaused ? "paused" : "not paused") + ".");
        }

        /// <summary>
        /// A message-log line appeared. Normal priority: news joins the queue and never
        /// interrupts navigation speech; identical rapid repeats collapse in the dedup
        /// window (mashing a refused panel key speaks the refusal once).
        /// </summary>
        private void OnInformationMessage(TaleWorlds.Library.InformationMessage message)
        {
            try
            {
                string? text = message?.Information;
                if (string.IsNullOrWhiteSpace(text))
                {
                    return;
                }

                // A screen that is up may already say this line in its own words (the
                // board game's moves, round 94): the game's line would only repeat it.
                if (_coordinator?.IsMessageMuted(text, ResolveGameText) == true)
                {
                    _log.Debug($"Message log line left unspoken (the screen says it itself): {text}");
                    return;
                }

                // In a scene U is the weapon mode key the mod answers itself, and also the
                // game's fleet panel key; its refusal after every press is left unspoken
                // there (round 98; SpeakFleetRefusalInScenes in settings.txt brings it back).
                if (SceneMessageMutes.IsMuted(
                        text, TaleWorlds.MountAndBlade.Mission.Current != null, _speakFleetRefusalInScenes, ResolveGameText))
                {
                    _log.Debug($"Message log line left unspoken (the fleet key's refusal in a scene): {text}");
                    return;
                }

                _screenReader?.Announce(text!, AnnouncementPriority.Normal);
            }
            catch (Exception exception)
            {
                _log.Error("Message log narration failed.", exception);
            }
        }

        /// <summary>The current text of a game text id, the way the game composes its own messages; null when absent.</summary>
        private static string? ResolveGameText(string id)
        {
            return TaleWorlds.Core.GameTexts.FindText(id)?.ToString();
        }

        /// <summary>The watchdog's timer, on a thread of its own. A failure is logged once and never thrown into the timer.</summary>
        private void CheckSoundWatchdog()
        {
            try
            {
                _soundCheck?.CheckWatchdog();
            }
            catch (Exception exception)
            {
                _log.ErrorOnce("The sound watchdog failed (further identical failures suppressed).", exception);
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            try
            {
                TaleWorlds.Library.InformationManager.DisplayMessageInternal -= OnInformationMessage;
                ScreenManager.OnPopScreen -= OnScreenPopped;
                ScreenManager.OnPushScreen -= OnScreenPushed;
                // A screen of the mod that is still open gives the keyboard back first.
                _modOptions?.Close();
                _modalHost?.Release();
                // The patches lose their parts first: one that runs from here on finds none.
                Hooks.HarmonyPatches.PatchContext.Close();
                _coordinator = null;
                // The sound device is closed before the process goes: an open device at
                // exit is a way to hang, and a hang brings the game's safe mode question
                // at the next start.
                _soundWatchdogTimer?.Dispose();
                _soundCheck?.Dispose();
                _speechProvider?.Dispose();
                _log.Info("Bannerlord Access unloaded.");
                _fileSink?.Dispose();
            }
            catch
            {
                // Shutting down; nothing useful left to do.
            }

            base.OnSubModuleUnloaded();
        }
    }
}
