using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using static BannerlordAccess.Abstractions.Adapters.OpenAlNative;

namespace BannerlordAccess.Abstractions.Adapters
{
    /// <summary>How a device that renders into memory lays the sound out.</summary>
    internal enum RenderLayout
    {
        /// <summary>Two channels, plain panning.</summary>
        Stereo,

        /// <summary>Two channels, rendered for headphones with the library's ear data.</summary>
        Binaural,

        /// <summary>
        /// Four channels that keep every direction apart (first-order ambisonics): the
        /// whole sound, then its share to the left, upward, and ahead. Not for listening:
        /// the tests read the direction of a sound from it on all three axes.
        /// </summary>
        AllDirections,

        /// <summary>
        /// Two channels, rendered for headphones with the mod's own ear data
        /// (<c>Audio/HeadModel</c>, written as a file by <c>Audio/EarDataFile</c>): the
        /// plan's third rendering, to be compared with the library's by ear.
        /// </summary>
        BinauralHeadModel,
    }

    /// <summary>
    /// The sound device through OpenAL Soft (round 100, step 1a of the sound engine; voices
    /// that loop, move and stop since round 101, step 1b).
    ///
    /// What it takes care of:
    ///  - The library is loaded by its full path from the mod's own folder, the first time
    ///    a device is opened and not before. A missing file, a load Windows refuses (an
    ///    antivirus holding the file is the usual reason) and a device that will not open
    ///    each come back as words, and are logged.
    ///  - The rendering is asked for by the library's own interface and then read back:
    ///    what the report says is what the device does, not what was requested.
    ///  - Sounds are placed in the listener's own space (right, up, ahead) with the
    ///    listener left at the origin, and the library's distance model is off: where a
    ///    sound is and how loud it is are the mod's decisions.
    ///  - The library's own filter is not used for "behind is darker": it acts only above
    ///    a fixed 5 kHz, which leaves most cues unchanged. The darker sound is made when
    ///    the cue is made (<c>Audio/CueSynth</c>).
    ///  - Every call sets the calling thread's context and clears it again, under one
    ///    lock. The process-wide current context is never used.
    ///  - A second kind of device renders into memory instead of a sound card
    ///    (<see cref="CreateForRenderingIntoMemory(string, LogService, RenderLayout, int)"/>):
    ///    the tests and the audition files measure and keep what the same code produces.
    /// </summary>
    internal sealed class OpenAlDevice : IAudioDevice
    {
        /// <summary>How many voices can sound at once unless a device is made with another number.</summary>
        public const int DefaultVoices = 64;

        public const int RenderRate = 48000;

        // One library in one process: it reads its settings once, at its first use, and
        // writes one log. These belong to the process, not to a device.
        private static readonly object LibraryGate = new object();
        private static bool _libraryPrepared;
        private static string? _libraryLogPath;
        private static long _libraryLogRead;

        private readonly string _nativeDirectory;
        private readonly string _stateDirectory;
        private readonly LogService _log;
        private readonly bool _intoMemory;
        private readonly RenderLayout _layout;
        private readonly int _maxVoices;
        private readonly object _gate = new object();
        private readonly List<uint> _buffers = new List<uint>();
        private readonly List<uint> _voices = new List<uint>();
        private IntPtr _device;
        private IntPtr _context;
        private volatile bool _open;
        private AudioDeviceReport? _report;
        private bool _voicesBusyLogged;

        /// <summary>The default sound output. Binaural with the library's ear data unless another layout is asked for.</summary>
        /// <param name="nativeDirectory">Where the library file lies.</param>
        /// <param name="log">The mod's log.</param>
        /// <param name="stateDirectory">
        /// A folder the mod may write into: the settings file for the library and the
        /// library's own log go there. Left out, they go beside the library file.
        /// </param>
        /// <param name="layout">
        /// How it renders (round 111, the option "Sound rendering"): for headphones with
        /// the library's ear data or with the mod's own, or plain stereo for speakers.
        /// </param>
        public OpenAlDevice(string nativeDirectory, LogService log, string? stateDirectory = null, RenderLayout layout = RenderLayout.Binaural)
            : this(nativeDirectory, stateDirectory, log, intoMemory: false, ForListening(layout), DefaultVoices)
        {
        }

        private static RenderLayout ForListening(RenderLayout layout)
        {
            if (layout == RenderLayout.AllDirections)
            {
                throw new ArgumentException("The layout that keeps every direction apart is for rendering into memory, not for a sound output.", nameof(layout));
            }

            return layout;
        }

        private OpenAlDevice(string nativeDirectory, string? stateDirectory, LogService log, bool intoMemory, RenderLayout layout, int maxVoices)
        {
            _nativeDirectory = nativeDirectory ?? throw new ArgumentNullException(nameof(nativeDirectory));
            _stateDirectory = stateDirectory ?? nativeDirectory;
            _log = log ?? throw new ArgumentNullException(nameof(log));
            if (maxVoices < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxVoices));
            }

            _intoMemory = intoMemory;
            _layout = layout;
            _maxVoices = maxVoices;
        }

        /// <summary>A device with no sound card behind it: <see cref="Render"/> hands back what it would have played.</summary>
        public static OpenAlDevice CreateForRenderingIntoMemory(string nativeDirectory, LogService log, bool binaural)
        {
            return CreateForRenderingIntoMemory(nativeDirectory, log, binaural ? RenderLayout.Binaural : RenderLayout.Stereo);
        }

        public static OpenAlDevice CreateForRenderingIntoMemory(
            string nativeDirectory, LogService log, RenderLayout layout, int maxVoices = DefaultVoices)
        {
            return new OpenAlDevice(nativeDirectory, null, log, intoMemory: true, layout, maxVoices);
        }

        /// <summary>Channels in what <see cref="Render"/> hands back: two, or four for <see cref="RenderLayout.AllDirections"/>.</summary>
        public int Channels => _layout == RenderLayout.AllDirections ? 4 : 2;

        private bool AsksBinaural => _layout == RenderLayout.Binaural || _layout == RenderLayout.BinauralHeadModel;

        /// <summary>The name of the ear data this device asks for, as the library lists it.</summary>
        private string WantedEarData => _layout == RenderLayout.BinauralHeadModel ? EarDataFile.Name : LibrarySettings.BuiltInEarData;

        /// <summary>
        /// Answered without waiting for anything: the game asks this on its own thread, and
        /// an opening under way on another thread holds the lock for most of a second.
        /// </summary>
        public bool IsOpen => _open;

        public AudioDeviceReport? Open(out string? failure)
        {
            lock (_gate)
            {
                // What each step took goes into the report: the whole time names no cause.
                var watch = Stopwatch.StartNew();
                var steps = new StepTimes();
                if (_context != IntPtr.Zero && _report != null)
                {
                    failure = null;
                    return _report;
                }

                string path = Path.Combine(_nativeDirectory, Library);
                if (!File.Exists(path))
                {
                    _log.Error($"Sound library missing: {path}");
                    failure = "the sound library file is missing";
                    return null;
                }

                steps.Done("finding the library", watch.ElapsedMilliseconds);

                // One opening at a time in the whole process, from here to the report: the
                // stretch of the library's log written meanwhile is then this device's.
                lock (LibraryGate)
                {
                    steps.Done("waiting for another opening", watch.ElapsedMilliseconds);

                    // Before the library is in the process at all: it reads its settings
                    // at its first use and never again.
                    PrepareLibraryOnce();
                    steps.Done("on the library's files", watch.ElapsedMilliseconds);

                    if (TolkNative.LoadLibraryW(path) == IntPtr.Zero)
                    {
                        int error = Marshal.GetLastWin32Error();
                        _log.Error($"LoadLibrary failed for {path} (Win32 error {error}).");
                        failure = $"Windows could not load the sound library, error {error}. An antivirus may be holding the file";
                        return null;
                    }

                    steps.Done("loading the library", watch.ElapsedMilliseconds);

                    try
                    {
                        _device = _intoMemory ? alcLoopbackOpenDeviceSOFT(IntPtr.Zero) : alcOpenDevice(IntPtr.Zero);
                        if (_device == IntPtr.Zero)
                        {
                            _log.Error("The sound library opened no device.");
                            failure = "no sound device could be opened";
                            return null;
                        }

                        steps.Done("opening the device", watch.ElapsedMilliseconds);

                        // A step of its own, apart from the context: the library's log shows
                        // it looking through its folders for ear data between the two.
                        int earData = AsksBinaural ? FindEarData(WantedEarData) : -1;
                        steps.Done("finding the ear data", watch.ElapsedMilliseconds);

                        _context = alcCreateContext(_device, ContextAttributes(earData));
                        steps.Done("making the context", watch.ElapsedMilliseconds);
                        if (_context == IntPtr.Zero)
                        {
                            int error = alcGetError(_device);
                            _log.Error($"The sound device gave no context (code 0x{error:X}).");
                            alcCloseDevice(_device);
                            _device = IntPtr.Zero;
                            failure = "the sound device refused the rendering that was asked for";
                            return null;
                        }

                        alcSetThreadContext(_context);
                        try
                        {
                            alDistanceModel(AL_NONE);
                            LogError("setting up");
                        }
                        finally
                        {
                            alcSetThreadContext(IntPtr.Zero);
                        }

                        failure = null;
                        _report = ReadReport((int)watch.ElapsedMilliseconds, steps.Describe());
                        _open = true;
                        return _report;
                    }
                    catch (Exception exception) when (exception is DllNotFoundException
                        || exception is EntryPointNotFoundException
                        || exception is BadImageFormatException)
                    {
                        _log.Error("The sound library could not be used.", exception);
                        _device = IntPtr.Zero;
                        _context = IntPtr.Zero;
                        failure = "the sound library could not be used";
                        return null;
                    }
                }
            }
        }

        public void Close()
        {
            lock (_gate)
            {
                if (_context == IntPtr.Zero)
                {
                    return;
                }

                _open = false;
                _report = null;
                alcSetThreadContext(_context);
                try
                {
                    if (_voices.Count > 0)
                    {
                        uint[] sources = _voices.ToArray();
                        foreach (uint source in sources)
                        {
                            alSourceStop(source);
                        }

                        alDeleteSources(sources.Length, sources);
                        _voices.Clear();
                    }

                    if (_buffers.Count > 0)
                    {
                        uint[] buffers = _buffers.ToArray();
                        alDeleteBuffers(buffers.Length, buffers);
                        _buffers.Clear();
                    }
                }
                finally
                {
                    alcSetThreadContext(IntPtr.Zero);
                }

                alcDestroyContext(_context);
                _context = IntPtr.Zero;
                alcCloseDevice(_device);
                _device = IntPtr.Zero;
            }
        }

        public void Pause()
        {
            lock (_gate)
            {
                if (_context != IntPtr.Zero && !_intoMemory)
                {
                    alcDevicePauseSOFT(_device);
                }
            }
        }

        public void Resume()
        {
            lock (_gate)
            {
                if (_context != IntPtr.Zero && !_intoMemory)
                {
                    alcDeviceResumeSOFT(_device);
                }
            }
        }

        public int CreateBuffer(short[] monoSamples, int sampleRate)
        {
            if (monoSamples == null)
            {
                throw new ArgumentNullException(nameof(monoSamples));
            }

            lock (_gate)
            {
                if (_context == IntPtr.Zero)
                {
                    return 0;
                }

                alcSetThreadContext(_context);
                try
                {
                    var name = new uint[1];
                    alGenBuffers(1, name);
                    alBufferData(name[0], AL_FORMAT_MONO16, monoSamples, monoSamples.Length * sizeof(short), sampleRate);
                    if (LogError("storing a sound"))
                    {
                        return 0;
                    }

                    _buffers.Add(name[0]);
                    return _buffers.Count;
                }
                finally
                {
                    alcSetThreadContext(IntPtr.Zero);
                }
            }
        }

        public int Play(int buffer, in SoundPlacement placement, bool loop = false)
        {
            lock (_gate)
            {
                if (_context == IntPtr.Zero || buffer < 1 || buffer > _buffers.Count)
                {
                    return 0;
                }

                alcSetThreadContext(_context);
                try
                {
                    int voice = FreeVoice();
                    if (voice == 0)
                    {
                        if (!_voicesBusyLogged)
                        {
                            _voicesBusyLogged = true;
                            _log.Warn($"All {_maxVoices} sound voices are busy; a sound was not played (logged once).");
                        }

                        return 0;
                    }

                    uint source = _voices[voice - 1];
                    alSourcei(source, AL_BUFFER, (int)_buffers[buffer - 1]);
                    alSourcei(source, AL_SOURCE_RELATIVE, AL_TRUE);
                    alSourcei(source, AL_LOOPING, loop ? AL_TRUE : 0);
                    Apply(source, placement);
                    alSourcePlay(source);
                    return LogError("playing a sound") ? 0 : voice;
                }
                finally
                {
                    alcSetThreadContext(IntPtr.Zero);
                }
            }
        }

        public void Move(int voice, in SoundPlacement placement)
        {
            lock (_gate)
            {
                if (_context == IntPtr.Zero || voice < 1 || voice > _voices.Count)
                {
                    return;
                }

                alcSetThreadContext(_context);
                try
                {
                    Apply(_voices[voice - 1], placement);
                    LogError("moving a sound");
                }
                finally
                {
                    alcSetThreadContext(IntPtr.Zero);
                }
            }
        }

        public void Stop(int voice)
        {
            lock (_gate)
            {
                if (_context == IntPtr.Zero || voice < 1 || voice > _voices.Count)
                {
                    return;
                }

                alcSetThreadContext(_context);
                try
                {
                    alSourceStop(_voices[voice - 1]);
                    LogError("stopping a sound");
                }
                finally
                {
                    alcSetThreadContext(IntPtr.Zero);
                }
            }
        }

        /// <summary>
        /// The next frames of a device that renders into memory, the channels of each
        /// frame in turn (<see cref="Channels"/> of them). Empty for a device that plays to
        /// a sound card, and for a closed one.
        /// </summary>
        public float[] Render(int frames)
        {
            lock (_gate)
            {
                if (_context == IntPtr.Zero || !_intoMemory || frames <= 0)
                {
                    return new float[0];
                }

                var samples = new float[frames * Channels];
                alcRenderSamplesSOFT(_device, samples, frames);
                return samples;
            }
        }

        public void Dispose() => Close();

        /// <summary>
        /// Where in the device's list of ear data the one with this name stands, or -1.
        /// The device is open and has no context yet.
        /// </summary>
        private int FindEarData(string name)
        {
            int count = Integer(ALC_NUM_HRTF_SPECIFIERS_SOFT);
            for (int i = 0; i < count; i++)
            {
                if (string.Equals(Text(alcGetStringiSOFT(_device, ALC_HRTF_SPECIFIER_SOFT, i)), name, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <param name="earData">Where the ear data to render with stands in the device's list, or -1 to leave the choice to the library.</param>
        private int[] ContextAttributes(int earData)
        {
            int[] attributes = BaseAttributes();
            if (earData < 0)
            {
                return attributes;
            }

            // The list ends with a zero: the choice of ear data goes in before it.
            var chosen = new int[attributes.Length + 2];
            Array.Copy(attributes, chosen, attributes.Length - 1);
            chosen[attributes.Length - 1] = ALC_HRTF_ID_SOFT;
            chosen[attributes.Length] = earData;
            return chosen;
        }

        private int[] BaseAttributes()
        {
            int binaural = AsksBinaural ? 1 : 0;
            if (!_intoMemory)
            {
                // The output mode is forced, not left to what the device says of itself: a
                // device that reports 7.1 would otherwise get 7.1 panning and no binaural sound.
                return new[]
                {
                    ALC_OUTPUT_MODE_SOFT, binaural == 1 ? ALC_STEREO_HRTF_SOFT : ALC_STEREO_BASIC_SOFT,
                    ALC_HRTF_SOFT, binaural,
                    ALC_OUTPUT_LIMITER_SOFT, 1,
                    ALC_MONO_SOURCES, _maxVoices,
                    0,
                };
            }

            if (_layout == RenderLayout.AllDirections)
            {
                return new[]
                {
                    ALC_FORMAT_CHANNELS_SOFT, ALC_BFORMAT3D_SOFT,
                    ALC_FORMAT_TYPE_SOFT, ALC_FLOAT_SOFT,
                    ALC_FREQUENCY, RenderRate,
                    ALC_AMBISONIC_LAYOUT_SOFT, ALC_ACN_SOFT,
                    ALC_AMBISONIC_SCALING_SOFT, ALC_SN3D_SOFT,
                    ALC_AMBISONIC_ORDER_SOFT, 1,
                    ALC_MONO_SOURCES, _maxVoices,
                    0,
                };
            }

            return new[]
            {
                ALC_FORMAT_CHANNELS_SOFT, ALC_STEREO_SOFT,
                ALC_FORMAT_TYPE_SOFT, ALC_FLOAT_SOFT,
                ALC_FREQUENCY, RenderRate,
                ALC_HRTF_SOFT, binaural,
                ALC_OUTPUT_LIMITER_SOFT, 1,
                ALC_MONO_SOURCES, _maxVoices,
                0,
            };
        }

        /// <summary>Place and strength of one voice. The thread's context is set.</summary>
        private static void Apply(uint source, in SoundPlacement placement)
        {
            // The library's space: x to the right, y up, z toward the listener's back.
            alSource3f(source, AL_POSITION, placement.Right, placement.Up, -placement.Ahead);
            alSourcef(source, AL_GAIN, Math.Max(0f, placement.Gain));
        }

        /// <summary>The number of a voice that is not playing, a new one while there is room, else zero. The thread's context is set.</summary>
        private int FreeVoice()
        {
            for (int i = 0; i < _voices.Count; i++)
            {
                alGetSourcei(_voices[i], AL_SOURCE_STATE, out int state);
                if (state != AL_PLAYING)
                {
                    return i + 1;
                }
            }

            if (_voices.Count >= _maxVoices)
            {
                return 0;
            }

            var source = new uint[1];
            alGenSources(1, source);
            if (LogError("making a voice") || source[0] == 0)
            {
                return 0;
            }

            _voices.Add(source[0]);
            return _voices.Count;
        }

        /// <summary>What the open device says about itself. The lock is held; sets and clears the thread's context itself.</summary>
        private AudioDeviceReport ReadReport(int openMilliseconds, string openSteps)
        {
            alcSetThreadContext(_context);
            try
            {
                string version = Text(alGetString(AL_VERSION)) ?? "unknown";
                int rate = Integer(ALC_FREQUENCY);

                // A device that renders into memory has no blocks of its own: asking it is an error to the library.
                int refresh = _intoMemory ? 0 : Integer(ALC_REFRESH);
                int binauralStatus = Integer(ALC_HRTF_STATUS_SOFT);
                int mode = Integer(ALC_OUTPUT_MODE_SOFT);

                var notes = new List<string>();
                var warnings = new List<string>();
                bool binaural = binauralStatus == ALC_HRTF_ENABLED_SOFT
                    || binauralStatus == ALC_HRTF_REQUIRED_SOFT
                    || binauralStatus == ALC_HRTF_HEADPHONES_DETECTED_SOFT;
                if (binaural)
                {
                    string earData = Text(alcGetString(_device, ALC_HRTF_SPECIFIER_SOFT)) ?? "unknown";
                    notes.Add("ear data '" + earData + "'");
                    if (AsksBinaural && !string.Equals(earData, WantedEarData, StringComparison.Ordinal))
                    {
                        warnings.Add($"the ear data in use is '{earData}', not '{WantedEarData}' as asked");
                    }
                }
                else if (AsksBinaural)
                {
                    notes.Add("binaural sound was asked for and not given (status " + binauralStatus + ")");
                }

                notes.AddRange(VariablesFoundOnThisMachine());
                ReadBackFromTheLibrarysLog(notes, warnings);
                bool ownEarData = binaural && string.Equals(
                    Text(alcGetString(_device, ALC_HRTF_SPECIFIER_SOFT)), EarDataFile.Name, StringComparison.Ordinal);
                string rendering = binaural
                    ? (ownEarData ? "binaural with the mod's own head model" : "binaural")
                    : _intoMemory && _layout == RenderLayout.AllDirections ? "all directions" : RenderingWord(mode);
                return new AudioDeviceReport(version, rendering, rate, refresh, openMilliseconds, notes, warnings, openSteps);
            }
            finally
            {
                alcSetThreadContext(IntPtr.Zero);
            }
        }

        private static string RenderingWord(int mode)
        {
            switch (mode)
            {
                case ALC_STEREO_HRTF_SOFT:
                    return "binaural";
                case ALC_STEREO_SOFT:
                case ALC_STEREO_BASIC_SOFT:
                    return "stereo";
                case ALC_STEREO_UHJ_SOFT:
                    return "stereo with surround encoding";
                case ALC_MONO_SOFT:
                    return "mono";
                case ALC_QUAD_SOFT:
                    return "four channels";
                case ALC_SURROUND_5_1_SOFT:
                    return "5.1";
                case ALC_SURROUND_6_1_SOFT:
                    return "6.1";
                case ALC_SURROUND_7_1_SOFT:
                    return "7.1";
                default:
                    return "output mode 0x" + mode.ToString("X");
            }
        }

        /// <summary>
        /// Once in the process, before the library's first use: writes the mod's settings
        /// file and names it, and a log file, to the library. Both locks are held.
        ///
        /// The names go through the C runtime the library itself reads them with
        /// (<see cref="CRuntime"/>, where the reason stands).
        /// </summary>
        private void PrepareLibraryOnce()
        {
            if (_libraryPrepared)
            {
                return;
            }

            _libraryPrepared = true;
            try
            {
                Directory.CreateDirectory(_stateDirectory);
                string settings = Path.Combine(_stateDirectory, LibrarySettings.FileName);
                string libraryLog = Path.Combine(_stateDirectory, LibrarySettings.LogFileName);

                // The mod's own ear data, in a folder of its own: the settings name that
                // folder as the only place the library looks for ear data files.
                string earDataFolder = Path.Combine(_stateDirectory, EarDataFile.FolderName);
                Directory.CreateDirectory(earDataFolder);
                File.WriteAllBytes(Path.Combine(earDataFolder, EarDataFile.FileName), EarDataFile.Compose(new HeadModel()));

                // No byte-order mark: the library would read it as part of the first line.
                File.WriteAllText(settings, LibrarySettings.Compose(earDataFolder), new UTF8Encoding(false));
                File.Delete(libraryLog);

                // Level 3 makes the library say which settings files it reads and which
                // rendering it ends up with: the mod reads that back. It writes a few
                // dozen lines when a device opens or changes, none while sound plays.
                int refused = CRuntime._wputenv_s("ALSOFT_CONF", settings)
                    | CRuntime._wputenv_s("ALSOFT_LOGFILE", libraryLog)
                    | CRuntime._wputenv_s("ALSOFT_LOGLEVEL", "3");
                if (refused != 0)
                {
                    _log.Warn("The C runtime refused the sound library's settings; a settings file elsewhere on this machine may change the sound.");
                    return;
                }

                _libraryLogPath = libraryLog;
                _log.Info($"Sound library prepared: settings in {settings}, its own log in {libraryLog}.");
            }
            catch (Exception exception) when (exception is IOException
                || exception is UnauthorizedAccessException
                || exception is DllNotFoundException
                || exception is EntryPointNotFoundException)
            {
                _log.Warn("The sound library's settings could not be prepared: " + exception.Message);
            }
        }

        /// <summary>
        /// What the library wrote into its own log: which settings files it read and what
        /// they set, which rendering this device ended up with, and the library's warnings
        /// since the last device opened. The mod does not assume its settings held; it reads
        /// what the library did. No word that it takes from there names a sound device
        /// (round 127): <see cref="LibraryLog"/> says why and how. Both locks are held.
        /// </summary>
        private void ReadBackFromTheLibrarysLog(List<string> notes, List<string> warnings)
        {
            string earlier;
            string latest;
            try
            {
                if (_libraryLogPath == null)
                {
                    warnings.Add("the sound library's settings could not be prepared, so a settings file elsewhere on this machine may change the sound");
                    return;
                }

                // The library keeps the file open and writes on. The file is read whole at
                // each opening, in two parts: what the openings before this one have read,
                // and what the library wrote since. LibraryLog.ReadAtOpening says why.
                byte[] all;
                using (var stream = new FileStream(_libraryLogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var whole = new MemoryStream())
                {
                    stream.CopyTo(whole);
                    all = whole.ToArray();
                }

                int before = (int)Math.Min(_libraryLogRead, all.Length);
                earlier = Encoding.UTF8.GetString(all, 0, before);
                latest = Encoding.UTF8.GetString(all, before, all.Length - before);
                _libraryLogRead = all.Length;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                _log.Warn("The sound library's own log could not be read: " + exception.Message);
                warnings.Add("the sound library's own log could not be read, so its settings are not confirmed");
                return;
            }

            LibraryLog.ReadAtOpening(earlier, latest, out LibraryLog? start, out LibraryLog opening);
            if (start != null)
            {
                foreach (LibrarySettingsFile file in start.SettingsFiles)
                {
                    _log.Info("Sound library settings: " + file.Path + (file.Settings.Count == 0
                        ? " (not there, or it sets nothing)"
                        : " sets " + string.Join(", ", file.Settings.ConvertAll(made => made.Key + " = " + made.Value))));
                }
            }

            foreach (string problem in opening.Problems)
            {
                _log.Warn("The sound library says: " + problem);
            }

            LibraryVerdict verdict = LibraryLog.Judge(start, opening, fullBinauralAsked: AsksBinaural);
            notes.AddRange(verdict.Notes);
            warnings.AddRange(verdict.Warnings);
        }

        /// <summary>
        /// The library also takes orders from environment variables. Any that the mod did
        /// not set itself is named in the report, so that a surprise in the sound has a
        /// line in the log.
        /// </summary>
        private static IEnumerable<string> VariablesFoundOnThisMachine()
        {
            var found = new List<string>();
            try
            {
                foreach (object key in Environment.GetEnvironmentVariables().Keys)
                {
                    if (key is string name
                        && name.StartsWith("ALSOFT_", StringComparison.OrdinalIgnoreCase)
                        && !name.Equals("ALSOFT_CONF", StringComparison.OrdinalIgnoreCase)
                        && !name.Equals("ALSOFT_LOGFILE", StringComparison.OrdinalIgnoreCase)
                        && !name.Equals("ALSOFT_LOGLEVEL", StringComparison.OrdinalIgnoreCase))
                    {
                        found.Add("environment variable " + name + " is set");
                    }
                }
            }
            catch (System.Security.SecurityException)
            {
                found.Add("the environment variables could not be looked up");
            }

            return found;
        }

        private int Integer(int parameter)
        {
            var value = new int[1];
            alcGetIntegerv(_device, parameter, 1, value);
            return value[0];
        }

        /// <summary>True, and a log line, when the library reports an error for the thread's context.</summary>
        private bool LogError(string doing)
        {
            int error = alGetError();
            if (error == AL_NO_ERROR)
            {
                return false;
            }

            _log.Warn($"The sound library reported error 0x{error:X} while {doing}.");
            return true;
        }

        /// <summary>A text the library owns, read as UTF-8. Null for no text.</summary>
        private static string? Text(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero)
            {
                return null;
            }

            int length = 0;
            while (Marshal.ReadByte(pointer, length) != 0)
            {
                length++;
            }

            var bytes = new byte[length];
            Marshal.Copy(pointer, bytes, 0, length);
            return Encoding.UTF8.GetString(bytes);
        }
    }
}
