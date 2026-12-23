using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using HarmonyLib;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace BannerlordAccess
{
    /// <summary>
    /// The module's entry point, the start. On load it opens the log, makes the game's side of
    /// the mod, each part behind a seam, and hands it to <see cref="ModRoot"/>, which builds the
    /// mod's own parts (round 132); then it puts on the patches. Afterwards it hands the game's
    /// events to the root: the first screen, every frame, the screens that come and go, the
    /// message log, the campaign map's notices. Every lifecycle override is fully guarded: a
    /// narration failure must never take the game down.
    /// </summary>
    public sealed class SubModule : MBSubModuleBase
    {
        private const string HarmonyId = "dev.bannerlordaccess";

        /// <summary>The mod's parts, which the root builds from the game's side (round 132); none until the start has made it.</summary>
        private ModRoot? _root;

        /// <summary>The mod's log; one that writes nothing until the start has opened its file.</summary>
        private LogService _log = new LogService(new NullLogSink());

        /// <summary>What the log and the speech cost (round 121): both report to it, and the key press timing asks it.</summary>
        private readonly OutputCost _outputCost = new OutputCost();

        /// <summary>The one clock (round 132): everything that waits or counts time is handed it.</summary>
        private readonly IClock _clock = new SystemClock();

        /// <summary>The game's keyboard behind its seam: everything that reads a key is handed it, and the filter in front of the game's keyboard tells it where to read.</summary>
        private readonly Abstractions.Adapters.GameInputSource _keyboard = new Abstractions.Adapters.GameInputSource();

        /// <summary>The timing of the mod's work in a frame a key went down (round 115): one for the whole game, handed to the root and to each scene.</summary>
        private Hooks.KeyPressTiming? _keyPressTiming;

        /// <summary>The campaign map's notices, as the game keeps them.</summary>
        private Abstractions.Adapters.MapNoticesAdapter? _mapNotices;

        private FileLogSink? _fileSink;
        private ISpeechProvider? _speechProvider;

        /// <summary>The sound watchdog's timer: the mixer has a thread of its own, so a game that stops ticking must have its device paused from outside the game's thread.</summary>
        private System.Threading.Timer? _soundWatchdogTimer;

        /// <summary>
        /// Set to 1 by <c>tools\smoke-start.ps1 -Tour</c> for the game it starts, which then
        /// continues the latest save (round 131): nothing is spoken, the belt refuses every
        /// save, and the tour's course opens the screens reached from the map and walks their
        /// rows into the log. Read once at load; never set by the mod.
        /// </summary>
        internal const string TourAtStartVariable = TourCourse.StartVariable;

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
                var keyPressTiming = new Hooks.KeyPressTiming(_outputCost, _keyboard, _log);
                _keyPressTiming = keyPressTiming;

                // The mod's own words follow the language of the game's texts, asked anew for
                // every sentence (round 129). Until the game has set its language, it is English.
                Words.Use(new Translator(new Abstractions.Adapters.GameTextLanguage(), _log));

                // A key is said as the player's own keyboard has it, asked of Windows for every name (round 164).
                KeyNames.Use(new Abstractions.Adapters.WindowsKeyboardLayout(_log));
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

                // An unattended tour speaks nothing, by the owner's word: its lines go into the log only.
                bool tourAtStart = Environment.GetEnvironmentVariable(TourAtStartVariable) == "1";
                if (tourAtStart)
                {
                    _log.Info("Unattended tour asked for at start (" + TourAtStartVariable + "): nothing is spoken, and every line goes into the log.");
                }

                _speechProvider = tourAtStart ? new SilentSpeechProvider() : new TolkSpeechProvider(moduleBinDirectory, _log);
                // The encyclopedia's search box: the movie patch shows the helper where it
                // lies, and a search session gives it the keyboard.
                var searchField = new Hooks.EncyclopediaSearchFieldFocus(_log);

                // The game's side, each part behind a seam, handed to the root, which builds
                // the mod's own parts from it (round 132). The settings file lies in the
                // module's folder; the sound library writes its files into the module's Logs.
                string settingsPath = Path.Combine(moduleRoot, ModSettings.FileName);
                string keysPath = Path.Combine(moduleRoot, KeyFile.FileName);
                var gameKeys = new Abstractions.Adapters.GameKeyBindings(_log);
                var mapNotices = new Abstractions.Adapters.MapNoticesAdapter(_log);
                var root = new ModRoot(
                    _log,
                    _clock,
                    _outputCost,
                    _speechProvider,
                    () => ModSettings.Load(settingsPath),
                    current => current.Save(settingsPath),
                    () => KeyFile.ReadFile(keysPath),
                    text => KeyFile.WriteFile(keysPath, text),
                    _keyboard,
                    new Abstractions.Adapters.GameKeyboardFilter(_keyboard),
                    gameKeys,
                    gameKeys,
                    new Abstractions.Adapters.GameLocation(),
                    new Abstractions.Adapters.CampaignStatusAdapter(_log),
                    new Abstractions.Adapters.MapTravelAdapter(_log),
                    new Abstractions.Adapters.MapLookupAdapter(_log),
                    mapNotices,
                    new Abstractions.Adapters.ArmyPanelAdapter(_log),
                    new Hooks.PortraitLockSentry(_log),
                    new Abstractions.Adapters.WaitMenuAdapter(_log),
                    new Abstractions.Adapters.PlayerSiegeAdapter(_log),
                    rendering => new Abstractions.Adapters.OpenAlDevice(
                        moduleBinDirectory, _log, Path.Combine(moduleRoot, "Logs"), Audio.SoundRendering.Layout(rendering)),
                    new Hooks.GameModalHost(_log),
                    new Abstractions.Adapters.GameScreens(),
                    keyPressTiming,
                    new Hooks.GameActions(_log, searchField),
                    new Abstractions.Adapters.ItemPopupAdapter(_log),
                    new Abstractions.Adapters.TroopPopupAdapter(_log),
                    new Abstractions.Adapters.GameTooltips(_log),
                    new Abstractions.Adapters.SmithyGameAdapter(_log),
                    new Abstractions.Adapters.BoardGameAdapter(_log),
                    new Abstractions.Adapters.NameDialogAdapter(_log),
                    new Abstractions.Adapters.TextCaretAdapter(_log),
                    new Abstractions.Adapters.EngineConsoleAdapter(),
                    new Abstractions.Adapters.ConsoleGameAdapter(_log),
                    Environment.GetEnvironmentVariable);
                _root = root;
                _soundWatchdogTimer = new System.Threading.Timer(_ => root.CheckSoundWatchdog(), null, 100, 100);

                // The patches' one way in (round 132), opened before the first patch is on.
                // The tour's belt is made for a tour only, and put on below.
                Hooks.HarmonyPatches.TourSaveBelt? belt = tourAtStart ? new Hooks.HarmonyPatches.TourSaveBelt(_log) : null;
                Hooks.HarmonyPatches.PatchContext.Open(_log, root.Coordinator, searchField, belt, root.Keys);
                var harmony = new Harmony(HarmonyId);
                harmony.PatchAll(typeof(SubModule).Assembly);
                Hooks.HarmonyPatches.BulkMovePatch.Apply(harmony, root.Catalog.BulkMoves, _log);
                Hooks.HarmonyPatches.OwnKeysPatch.Apply(harmony, root.Catalog.OwnEscapes, _log);
                // Opt-in only: the achievement patches never ride PatchAll.
                if (root.SettingsAtStart.EnableAchievements)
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
                    root.StartTour(new Abstractions.Adapters.TourGameAdapter(_log, () => belt.Refusals));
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
                // The campaign map's notices: a picture at the screen's edge and a short sound,
                // with no line in the message log. A public static event too. The game empties it
                // only as it closes (Module.FinalizeModule, read from the game's code, v1.5.7).
                _mapNotices = mapNotices;
                TaleWorlds.Core.MBInformationManager.OnAddMapNotice += OnMapNotice;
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
            _root?.BeforeInitialScreen();
        }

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
                ModRoot? root = _root;
                if (root == null || _keyPressTiming == null)
                {
                    return;
                }

                // Both options are read as a scene begins (round 110): a change made on
                // the options screen holds from the next scene on.
                SettingsStore settings = root.Settings;

                // The game's own behaviors are in the scene by now (MissionState.OpenNew puts
                // them in before Mission.AfterStart calls this; read from the game's code, v1.5.7).
                string?[] behaviors = mission.MissionBehaviors.Select(behavior => behavior.GetType().FullName).ToArray();
                bool forOneTalk = SceneKind.OneTalk.Is(behaviors);
                root.FirstPersonStart.BeginScene(forOneTalk);
                root.CombatMode.BeginScene(SceneKind.UnmarkedFight.Is(behaviors));
                mission.AddMissionBehavior(new Hooks.AccessMissionBehavior(
                    root.ScreenReader, _log, root.Coordinator, _keyPressTiming, _clock,
                    _keyboard, root.Keys, root.GameKeys, root.CombatMode,
                    settings.IsOn(ModOptions.AttackTimingLog),
                    root.PathBeacon,
                    root.FirstPersonStart,
                    () => settings.IsOn(ModOptions.StartInFirstPerson),
                    root.ArrowTurn,
                    root.Sweep,
                    root.Pulses,
                    forOneTalk));
                _log.Info(forOneTalk ? "Mission behavior attached. The scene is there for one talk." : "Mission behavior attached.");
            }
            catch (Exception exception)
            {
                _log.Error("OnBeforeMissionBehaviorInitialize failed.", exception);
            }
        }

        private void OnScreenPopped(ScreenBase poppedScreen)
        {
            _root?.ScreenPopped(); // handled next tick, after the screen's layers finalize
        }

        private void OnScreenPushed(ScreenBase pushedScreen)
        {
            if (pushedScreen?.GetType().FullName == GameScreenTypes.Map)
            {
                _root?.MapScreenPushed(); // announced next tick, once the screen settles
            }
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            _root?.Tick(dt);
        }

        /// <summary>A line of the game's message log, handed to the root.</summary>
        private void OnInformationMessage(TaleWorlds.Library.InformationMessage message)
        {
            _root?.OnMessage(message?.Information);
        }

        /// <summary>
        /// A notice of the campaign map, handed to the root. The map makes its picture on the
        /// same event, after the mod: what fails here is logged, and the event goes on.
        /// </summary>
        private void OnMapNotice(TaleWorlds.Core.InformationData data)
        {
            try
            {
                if (_mapNotices != null)
                {
                    _root?.OnMapNotice(_mapNotices.Read(data), Abstractions.Adapters.MapNoticesAdapter.ALoadIsRunning);
                }
            }
            catch (Exception exception)
            {
                _log.Error("A notice of the campaign map could not be read.", exception);
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            try
            {
                TaleWorlds.Library.InformationManager.DisplayMessageInternal -= OnInformationMessage;
                TaleWorlds.Core.MBInformationManager.OnAddMapNotice -= OnMapNotice;
                ScreenManager.OnPopScreen -= OnScreenPopped;
                ScreenManager.OnPushScreen -= OnScreenPushed;
                // A screen of the mod that is still open gives the keyboard back first.
                _root?.CloseScreens();
                // The patches lose their parts first: one that runs from here on finds none.
                Hooks.HarmonyPatches.PatchContext.Close();
                // The sound device is closed before the process goes: an open device at
                // exit is a way to hang, and a hang brings the game's safe mode question
                // at the next start.
                _soundWatchdogTimer?.Dispose();
                _root?.Dispose();
                _root = null;
                _speechProvider?.Dispose();
                _log.Info("Bannerlord Access unloaded.");
                _fileSink?.Dispose();
            }
            catch (Exception exception)
            {
                // Shutting down: what failed is written while the log is still open, and nothing
                // more is done. The log never throws, so the game's own unload still follows.
                _log.Error("Unloading the mod failed.", exception);
            }

            base.OnSubModuleUnloaded();
        }
    }
}
