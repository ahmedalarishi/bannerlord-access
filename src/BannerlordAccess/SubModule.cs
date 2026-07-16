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
        private bool _speechInitialized;
        private bool _tickFailureLogged;
        private bool _screenPopPending;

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

                var registry = new ScreenDescriptorRegistry();
                KnownScreens.RegisterAll(registry);

                _speechProvider = new TolkSpeechProvider(moduleBinDirectory, Log);
                _speechController = new SpeechController(_speechProvider, Log);
                var scheduler = new NarrationScheduler(new SystemClock(), TimeSpan.FromMilliseconds(500));
                _screenReader = new ScreenReaderService(_speechController, scheduler, Log);
                Coordinator = new NarrationCoordinator(_screenReader, registry, Log);
                _hotkeys = new NavigationHotkeys(Coordinator);

                new Harmony(HarmonyId).PatchAll(typeof(SubModule).Assembly);
                // Screens that close without ReleaseMovie (Options) leave a dead context;
                // the pop event triggers a purge + restore announcement one tick later,
                // after the popped screen's layers have actually been finalized.
                ScreenManager.OnPopScreen += OnScreenPopped;
                Log.Info("Services wired and Harmony patches applied.");
            }
            catch (Exception exception)
            {
                Log.Error("OnSubModuleLoad failed.", exception);
            }
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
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
            }
            catch (Exception exception)
            {
                Log.Error("Speech initialization failed.", exception);
            }
        }

        private void OnScreenPopped(ScreenBase poppedScreen)
        {
            _screenPopPending = true; // handled next tick, after the screen's layers finalize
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

                _hotkeys?.Tick();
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

        protected override void OnSubModuleUnloaded()
        {
            try
            {
                ScreenManager.OnPopScreen -= OnScreenPopped;
                Coordinator = null;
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
