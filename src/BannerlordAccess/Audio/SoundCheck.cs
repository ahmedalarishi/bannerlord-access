using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The sound check of step 1a (round 100): the smallest thing that answers "does the
    /// sound library run inside the game on this machine at all".
    ///
    /// One key, pressed twice. The first press opens the sound device and says how it
    /// renders. The second plays a tick on the left and then one on the right, with no
    /// words in between, so speech cannot cover them; afterwards it says what was played.
    /// A device that cannot open is said aloud with its reason, and logged.
    ///
    /// The library is not loaded until the first press: a player who never asks for sound
    /// never has it in the game's process.
    ///
    /// The watchdog belongs here from the first sound on. The mixer has a thread of its
    /// own, so the game's tick is its heartbeat (<see cref="Tick"/>), and a timer asks
    /// through <see cref="CheckWatchdog"/> whether the game still ticks. A game that
    /// stopped has its device paused until it ticks again.
    ///
    /// This is a check, not the engine: the placement, the cue vocabulary and the quiz of
    /// the plan are steps 1b and 1c.
    /// </summary>
    internal sealed class SoundCheck : IDisposable
    {
        /// <summary>From the left tick to the right one.</summary>
        internal static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(700);

        /// <summary>From the right tick to the words that say what was played.</summary>
        internal static readonly TimeSpan WordsDelay = TimeSpan.FromMilliseconds(800);

        /// <summary>Unattended: from the announcement to the left tick, room for the words to end.</summary>
        internal static readonly TimeSpan UnattendedLead = TimeSpan.FromSeconds(3);

        /// <summary>A game that has not ticked for this long has its device paused.</summary>
        internal static readonly TimeSpan StaleAfter = TimeSpan.FromMilliseconds(250);

        /// <summary>One meter to the side: the place of the two ticks.</summary>
        private const float Side = 1f;

        private const float TickGain = 1f;

        private readonly IAudioDevice _device;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly IClock _clock;
        private readonly SoundWatchdog _watchdog;
        private readonly object _gate = new object();
        private readonly List<(DateTime At, Action Run)> _due = new List<(DateTime, Action)>();
        private int _tick;
        private bool _disposed;

        public SoundCheck(IAudioDevice device, IScreenReaderService speech, LogService log, IClock clock)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _watchdog = new SoundWatchdog(clock, StaleAfter);
        }

        /// <summary>The sound check's key was pressed.</summary>
        public void OnKey()
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                if (!_device.IsOpen)
                {
                    AudioDeviceReport? report = OpenDevice();
                    if (report != null)
                    {
                        _speech.Announce(
                            $"Sound check ready, {report.Rendering}. Press F11 again for a tick on the left, then one on the right.",
                            AnnouncementPriority.High);
                    }

                    return;
                }

                _due.Clear();
                PlayPair(_clock.UtcNow, sayAfterwards: true);
            }
        }

        /// <summary>
        /// The check without a key, for the smoke start: opens the device, says what comes,
        /// and plays the two ticks once the words have had time to end.
        /// </summary>
        public void RunUnattended()
        {
            lock (_gate)
            {
                if (_disposed || (!_device.IsOpen && OpenDevice() == null))
                {
                    return;
                }

                _speech.Announce("Sound check: a tick on the left, then one on the right.", AnnouncementPriority.High);
                _due.Clear();
                PlayPair(_clock.UtcNow + UnattendedLead, sayAfterwards: false);
            }
        }

        /// <summary>Every frame of the game: the heartbeat, and whatever is due now.</summary>
        public void Tick()
        {
            _watchdog.Beat();
            lock (_gate)
            {
                if (_disposed || _due.Count == 0)
                {
                    return;
                }

                DateTime now = _clock.UtcNow;
                for (int i = 0; i < _due.Count;)
                {
                    if (_due[i].At <= now)
                    {
                        Action run = _due[i].Run;
                        _due.RemoveAt(i);
                        run();
                    }
                    else
                    {
                        i++;
                    }
                }
            }
        }

        /// <summary>From a timer, on its own thread: pause the device of a game that stopped ticking, resume it when it ticks again.</summary>
        public void CheckWatchdog()
        {
            lock (_gate)
            {
                if (_disposed || !_device.IsOpen)
                {
                    return;
                }

                switch (_watchdog.Check())
                {
                    case WatchdogAction.Pause:
                        _device.Pause();
                        _log.Debug("Sound device paused: the game stopped ticking.");
                        break;
                    case WatchdogAction.Resume:
                        _device.Resume();
                        _log.Debug("Sound device resumed: the game ticks again.");
                        break;
                }
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _due.Clear();
                if (_device.IsOpen)
                {
                    _device.Close();
                    _log.Info("Sound device closed.");
                }
            }
        }

        /// <summary>Opens the device and stores the tick. Null, spoken and logged, when it cannot. The lock is held.</summary>
        private AudioDeviceReport? OpenDevice()
        {
            AudioDeviceReport? report = _device.Open(out string? failure);
            if (report == null)
            {
                string reason = failure ?? "no reason was given";
                _log.Error("Sound cues are not available: " + reason + ".");
                _speech.Announce("Sound cues are not available: " + reason + ".", AnnouncementPriority.High);
                return null;
            }

            _log.Info("Sound output: " + report.Describe());
            _tick = _device.CreateBuffer(CueSynth.Tick(), CueSynth.SampleRate);
            return report;
        }

        /// <summary>The left tick at <paramref name="start"/> (at once when that is now), the right one a gap later. The lock is held.</summary>
        private void PlayPair(DateTime start, bool sayAfterwards)
        {
            Action left = () => _device.Play(_tick, new SoundPlacement(-Side, 0f, 0f, TickGain));
            if (start <= _clock.UtcNow)
            {
                left();
            }
            else
            {
                _due.Add((start, left));
            }

            _due.Add((start + Gap, () =>
            {
                _device.Play(_tick, new SoundPlacement(Side, 0f, 0f, TickGain));
                _log.Info("Sound check played: left, then right.");
            }));
            if (sayAfterwards)
            {
                _due.Add((start + Gap + WordsDelay, () => _speech.Announce("Left, then right.", AnnouncementPriority.Normal)));
            }
        }
    }
}
