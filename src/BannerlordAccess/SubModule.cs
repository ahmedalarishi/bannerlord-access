using System;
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

        internal static NarrationCoordinator? Coordinator { get; private set; }

        internal static LogService Log { get; private set; } = new LogService(new NullLogSink());

        private FileLogSink? _fileSink;
        private TolkSpeechProvider? _speechProvider;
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
        private System.Threading.Timer? _soundWatchdogTimer;
        private bool _soundCheckAtStart;
        private bool _quizAtStart;
        private int _soundWatchdogFailureLogged;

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

        private bool _speechInitialized;
        private bool _tickFailureLogged;
        private bool _screenPopPending;
        private bool _mapArrivalPending;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                string moduleBinDirectory = Path.GetDirectoryName(typeof(SubModule).Assembly.Location)!;
                string moduleRoot = Path.GetFullPath(Path.Combine(moduleBinDirectory, "..", ".."));
                _fileSink = FileLogSink.TryCreate(Path.Combine(moduleRoot, "Logs"));
                Log = new LogService((ILogSink?)_fileSink ?? new NullLogSink());
                Log.Info($"Bannerlord Access loading from {moduleBinDirectory}.");

                // The settings file first: it decides the few behaviors a player can switch.
                ModSettings settings = ModSettings.Load(Path.Combine(moduleRoot, ModSettings.FileName));
                _speakFleetRefusalInScenes = settings.SpeakFleetRefusalInScenes;
                _logAttackTiming = settings.LogAttackTiming;
                if (_logAttackTiming)
                {
                    Log.Info("Attack timing is being logged (LogAttackTiming in settings.txt).");
                }

                var registry = new ScreenDescriptorRegistry();
                KnownScreens.RegisterAll(registry, settings);
                // The mod's own screens: no game view model behind them, so they are no part
                // of the catalog that is checked against the game's assemblies.
                registry.Register(typeof(Audio.HearingQuiz).FullName!, Audio.HearingQuiz.CreateDescriptor());

                _speechProvider = new TolkSpeechProvider(moduleBinDirectory, Log);
                _speechController = new SpeechController(_speechProvider, Log);
                var scheduler = new NarrationScheduler(new SystemClock(), TimeSpan.FromMilliseconds(500));
                _screenReader = new ScreenReaderService(_speechController, scheduler, Log);
                Coordinator = new NarrationCoordinator(
                    _screenReader, registry, Log, PlayActivationClick,
                    tryFocusSearchField: Hooks.EncyclopediaSearchFieldFocus.TryFocus,
                    releaseSearchField: Hooks.EncyclopediaSearchFieldFocus.Release,
                    // Ctrl+Period's link route: the game's own encyclopedia jump
                    // (the very call the menu overlay's Encyclopedia action makes).
                    openEncyclopediaLink: OpenEncyclopediaLink);
                // The seams the key tables read through: keys, where the player is, and
                // the portrait-lock sentry — all faked under the offline tests.
                var input = new GameInputSource();
                var location = new Abstractions.Adapters.GameLocation();
                _hotkeys = new NavigationHotkeys(Coordinator, input, Log);
                _mapStatusHotkeys = new MapStatusHotkeys(
                    new Abstractions.Adapters.CampaignStatusAdapter(Log), _screenReader, input, location);
                var travelNavigator = new MapTravelNavigator(
                    _screenReader, new Abstractions.Adapters.MapTravelAdapter(Log), Log);
                _mapTravelHotkeys = new MapTravelHotkeys(
                    travelNavigator,
                    () => Coordinator?.HasFocusedNavigation == true,
                    input,
                    location,
                    new Hooks.PortraitLockSentryGate(Log));
                // Map lookup (rounds 84-86): the panned camera reads the point under it,
                // Shift+G clicks where it looks, PageUp/PageDown zoom. A showing story
                // notice owns the map (it waits for Enter), so the lookup yields to it.
                _mapLookupHotkeys = new MapLookupHotkeys(
                    _screenReader,
                    new Abstractions.Adapters.MapLookupAdapter(Log),
                    travelNavigator,
                    () => Coordinator?.HasFocusedNavigation == true || Coordinator?.IsModalOverlayShowing == true,
                    input,
                    location,
                    Log);

                // The sound check (round 100, step 1a of the sound engine). Nothing is
                // loaded or opened here: the sound library enters the process at the first
                // F11 press and not before. The timer is the watchdog's: the mixer has a
                // thread of its own, so a game that stops ticking must have its device
                // paused from outside the game's thread.
                var soundDevice = new Abstractions.Adapters.OpenAlDevice(moduleBinDirectory, Log, Path.Combine(moduleRoot, "Logs"));
                _soundCheck = new Audio.SoundCheck(
                    soundDevice,
                    _screenReader,
                    Log,
                    new SystemClock());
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
                    Log,
                    new SystemClock(),
                    () => location.IsAtMainMenu,
                    soundCheck.EnsureOpen,
                    quiz => Coordinator?.OnMovieLoaded("HearingQuiz", quiz, () => true, () => quiz.IsOpen),
                    quiz => Coordinator?.OnMovieReleased(quiz),
                    cues: cueSounds);

                // The path beacon (round 108, step 2): off unless the player switched it on,
                // now or in an earlier session. Being on loads nothing here: the sound output
                // is opened in the first scene that needs it.
                string settingsPath = Path.Combine(moduleRoot, ModSettings.FileName);
                _pathBeacon = new Audio.PathBeacon(
                    cueSounds,
                    _screenReader,
                    Log,
                    new SystemClock(),
                    soundCheck.EnsureOpen,
                    settings.PathBeacon,
                    on => RememberPathBeacon(settingsPath, on));
                if (settings.PathBeacon)
                {
                    Log.Info("The path beacon is on (PathBeacon in settings.txt).");
                }
                _hearingQuizHotkeys = new HearingQuizHotkeys(input, _hearingQuiz);
                _soundWatchdogTimer = new System.Threading.Timer(_ => CheckSoundWatchdog(), null, 100, 100);
                _soundCheckAtStart = Environment.GetEnvironmentVariable(SoundCheckAtStartVariable) == "1";
                _quizAtStart = Environment.GetEnvironmentVariable(QuizAtStartVariable) == "1";

                var harmony = new Harmony(HarmonyId);
                harmony.PatchAll(typeof(SubModule).Assembly);
                // Opt-in only: the achievement patches never ride PatchAll.
                if (settings.EnableAchievements)
                {
                    Hooks.HarmonyPatches.AchievementPatches.TryApply(harmony, Log);
                }
                else
                {
                    Log.Debug("Achievement patches not requested (settings.txt EnableAchievements is off).");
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
                Log.Info("Services wired and Harmony patches applied.");
                // Which .NET runtime the game runs the mod on (round 98). The game's folder
                // ships a Mono library beside the .NET Framework's loader and the process
                // loads both, so the files do not say; the running code does. It decides
                // what a native or COM-based library (a sound output, for one) can rely on.
                Log.Info("Runtime: " + System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription
                    + ", " + (Environment.Is64BitProcess ? "64" : "32") + "-bit process.");
            }
            catch (Exception exception)
            {
                Log.Error("OnSubModuleLoad failed.", exception);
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
                Log.Info("Speech initialized; readiness announced.");
                if (_soundCheckAtStart)
                {
                    Log.Info("Sound check asked for at start (" + SoundCheckAtStartVariable + ").");
                    _soundCheck?.RunUnattended();
                }
            }
            catch (Exception exception)
            {
                Log.Error("Speech initialization failed.", exception);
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
        private static void SetPlainWindowTitle()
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
                Log.Error("Setting the window title failed.", exception);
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
                if (_screenReader == null)
                {
                    return;
                }

                mission.AddMissionBehavior(new Hooks.AccessMissionBehavior(
                    _screenReader, Log, () => Coordinator?.HasFocusedNavigation == true, _logAttackTiming, _pathBeacon));
                Log.Info("Mission behavior attached.");
            }
            catch (Exception exception)
            {
                Log.Error("OnBeforeMissionBehaviorInitialize failed.", exception);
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
        private static string? OpenEncyclopediaLink(string link)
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
                Log.Warn($"Encyclopedia link without a page part: '{link}'.");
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
                Log.Warn($"Encyclopedia link names an unknown page: '{link}'.");
                return "No encyclopedia entry here.";
            }

            TaleWorlds.ObjectSystem.MBObjectBase? target = page.GetObject(pageType, stringId);
            if (target == null || !page.IsValidEncyclopediaItem(target))
            {
                Log.Debug($"Encyclopedia link refused by its page: '{link}' ({(target == null ? "no such object" : "not a valid entry")}).");
                return "No encyclopedia page for this entry.";
            }

            if (Narration.ReflectionAccess.ReadProperty<object>(manager, "_executeLink", Log) == null)
            {
                Log.Warn($"The encyclopedia's link callback is not set; '{link}' cannot open from here.");
                return "The encyclopedia cannot open from here.";
            }

            Log.Debug(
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
        private static void PlayActivationClick()
        {
            try
            {
                TaleWorlds.MountAndBlade.View.UISoundsHelper.PlayUISound("event:/ui/default");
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
                    Coordinator?.OnScreenPopped();
                }

                if (_mapArrivalPending)
                {
                    _mapArrivalPending = false;
                    _screenReader?.Announce(
                        "Campaign map. F1 date, F2 gold and party, F3 location, F4 character. "
                        + "Brackets choose destinations, G travels.",
                        AnnouncementPriority.High);
                }

                _hotkeys?.Tick();
                _mapStatusHotkeys?.Tick();
                _mapTravelHotkeys?.Tick();
                _mapLookupHotkeys?.Tick(dt);
                _soundCheckHotkeys?.Tick();
                _soundCheck?.Tick();
                if (_quizAtStart && _speechInitialized && Coordinator?.HasFocusedNavigation == true)
                {
                    // The main menu is up and narrated: the unattended quiz may open over it.
                    _quizAtStart = false;
                    Log.Info("Hearing quiz asked for at start (" + QuizAtStartVariable + ").");
                    _hearingQuiz?.RunUnattended();
                }

                // After the screen keys: an Escape or a numpad digit is the quiz's own.
                _hearingQuizHotkeys?.Tick();
                _hearingQuiz?.Tick();
            }
            catch (Exception exception)
            {
                if (!_tickFailureLogged)
                {
                    _tickFailureLogged = true; // Log once; a per-frame failure would flood the file.
                    Log.Error("Navigation tick failed (further identical failures suppressed).", exception);
                }
            }
        }

        /// <summary>
        /// A message-log line appeared. Normal priority: news joins the queue and never
        /// interrupts navigation speech; identical rapid repeats collapse in the dedup
        /// window (mashing a refused panel key speaks the refusal once).
        /// </summary>
        /// <summary>The settings file's switch for the fleet key's refusal in scenes; read once at load.</summary>
        private bool _speakFleetRefusalInScenes;
        private bool _logAttackTiming;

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
                if (Coordinator?.IsMessageMuted(text, ResolveGameText) == true)
                {
                    Log.Debug($"Message log line left unspoken (the screen says it itself): {text}");
                    return;
                }

                // In a scene U is the weapon mode key the mod answers itself, and also the
                // game's fleet panel key; its refusal after every press is left unspoken
                // there (round 98; SpeakFleetRefusalInScenes in settings.txt brings it back).
                if (SceneMessageMutes.IsMuted(
                        text, TaleWorlds.MountAndBlade.Mission.Current != null, _speakFleetRefusalInScenes, ResolveGameText))
                {
                    Log.Debug($"Message log line left unspoken (the fleet key's refusal in a scene): {text}");
                    return;
                }

                _screenReader?.Announce(text!, AnnouncementPriority.Normal);
            }
            catch (Exception exception)
            {
                Log.Error("Message log narration failed.", exception);
            }
        }

        /// <summary>The current text of a game text id, the way the game composes its own messages; null when absent.</summary>
        private static string? ResolveGameText(string id)
        {
            return TaleWorlds.Core.GameTexts.FindText(id)?.ToString();
        }

        /// <summary>
        /// Keeps the path beacon's switch for the next start. The file is read afresh
        /// first, so that a setting the setup program wrote while the game runs is not
        /// written over with what the mod read at its own start.
        /// </summary>
        private static void RememberPathBeacon(string settingsPath, bool on)
        {
            try
            {
                ModSettings current = ModSettings.Load(settingsPath);
                current.PathBeacon = on;
                current.Save(settingsPath);
            }
            catch (Exception exception)
            {
                Log.Error("The path beacon's switch could not be written to settings.txt; it holds for this session only.", exception);
            }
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
                if (System.Threading.Interlocked.Exchange(ref _soundWatchdogFailureLogged, 1) == 0)
                {
                    Log.Error("The sound watchdog failed (further identical failures suppressed).", exception);
                }
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            try
            {
                TaleWorlds.Library.InformationManager.DisplayMessageInternal -= OnInformationMessage;
                ScreenManager.OnPopScreen -= OnScreenPopped;
                ScreenManager.OnPushScreen -= OnScreenPushed;
                Coordinator = null;
                // The sound device is closed before the process goes: an open device at
                // exit is a way to hang, and a hang brings the game's safe mode question
                // at the next start.
                _soundWatchdogTimer?.Dispose();
                _soundCheck?.Dispose();
                _speechProvider?.Dispose();
                Log.Info("Bannerlord Access unloaded.");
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
