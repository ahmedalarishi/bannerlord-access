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
    /// The check loads the library with its first press, where no cue has done so before: a
    /// player who has every cue switched off and never presses the key never has it in the
    /// game's process.
    ///
    /// Opening the device takes most of a second, so it runs away from the game's thread
    /// (<see cref="DeviceOpening"/>, round 102): the press returns at once, and the tick
    /// that finds the device open says so. Until then nothing here touches the device.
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

        /// <summary>How long after the right tick the stage stays the check's: the tick is heard out.</summary>
        internal static readonly TimeSpan AfterRight = TimeSpan.FromMilliseconds(300);

        /// <summary>Unattended: from the announcement to the left tick, room for the words to end.</summary>
        internal static readonly TimeSpan UnattendedLead = TimeSpan.FromSeconds(3);

        /// <summary>
        /// A game that has not ticked for this long has its device paused. A second since
        /// round 107 (it was a quarter): the first quiz session's log showed the game's
        /// tick halting for about a third of a second every half minute at the main menu,
        /// and each halt paused the device, once in the middle of a quiz sound. The cues
        /// are single short sounds; a hitch cannot make them sing on. A game that really
        /// stopped is still silenced within the second.
        /// </summary>
        internal static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(1);

        /// <summary>An opening that has taken this long is said aloud, once: a key press must not end in silence.</summary>
        internal static readonly TimeSpan SlowOpening = TimeSpan.FromSeconds(3);

        /// <summary>One meter to the side: the place of the two ticks.</summary>
        private const float Side = 1f;

        private const float TickGain = 1f;

        private readonly IAudioDevice _device;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly IClock _clock;
        private readonly SoundWatchdog _watchdog;
        private readonly DeviceOpening _opening;
        private readonly SoundDirector? _director;
        private readonly object _gate = new object();

        /// <summary>The invitation to listen, by the player's key for the check (round 153).</summary>
        private static readonly KeySentence ListenAgain =
            KeySentence.Of(AnywhereActions.SoundCheck, "Press {0} again for a tick on the left, then one on the right.");

        private readonly KeyBindings _keys;
        private readonly List<(DateTime At, Action Run)> _due = new List<(DateTime, Action)>();
        private int _tick;
        private bool _ready;
        private bool _unattended;
        private DateTime _openingSince;
        private bool _slowOpeningSaid;
        private bool _disposed;
        private bool _quietOpening;
        private readonly List<Action<bool>> _waiting = new List<Action<bool>>();

        /// <param name="runElsewhere">Where the device is opened. Left out, on a thread of its own; the tests pass their own.</param>
        /// <param name="director">Who may sound when more than one system has something to say. Left out, the check asks nobody.</param>
        /// <param name="keys">The keys the player has, which its words name. Left out, the keys as they come.</param>
        internal SoundCheck(
            IAudioDevice device, IScreenReaderService speech, LogService log, IClock clock, Action<Action>? runElsewhere = null,
            SoundDirector? director = null, KeyBindings? keys = null)
        {
            _keys = keys ?? new KeyBindings(KeyActions.All);
            _director = director;
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _watchdog = new SoundWatchdog(clock, StaleAfter);
            _opening = new DeviceOpening(device, log, runElsewhere);
        }

        /// <summary>When the mod unloads while the device is still opening: how long to wait for it, to close it.</summary>
        internal TimeSpan OpeningPatience { get; set; } = TimeSpan.FromSeconds(3);

        /// <summary>The sound check's key was pressed.</summary>
        public void OnKey()
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                if (!_ready)
                {
                    StartOpening(unattended: false);
                    return;
                }

                _due.Clear();
                PlayPair(_clock.UtcNow, sayAfterwards: true);
            }
        }

        /// <summary>
        /// For another user of the same sound output (the hearing quiz, round 106): opens
        /// the device if it is not open, without the sound check's own words, and tells
        /// the caller whether it is there. Told at once when it is open already; otherwise
        /// on the tick of the game that finds the opening ended. A device that does not
        /// open is said aloud with its reason, as for the sound check.
        /// </summary>
        public void EnsureOpen(Action<bool> whenEnded)
        {
            if (whenEnded == null)
            {
                throw new ArgumentNullException(nameof(whenEnded));
            }

            bool ready;
            lock (_gate)
            {
                if (!_disposed && !_ready)
                {
                    _waiting.Add(whenEnded);
                    if (!_opening.UnderWay && !_opening.HasOutcome)
                    {
                        _quietOpening = true;
                        StartOpening(unattended: false);
                    }

                    return;
                }

                ready = _ready && !_disposed;
            }

            whenEnded(ready);
        }

        /// <summary>
        /// The check without a key, for the smoke start: opens the device, says what comes,
        /// and plays the two ticks once the words have had time to end.
        /// </summary>
        public void RunUnattended()
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                if (!_ready)
                {
                    StartOpening(unattended: true);
                    return;
                }

                AnnounceAndPlayUnattended();
            }
        }

        /// <summary>Every frame of the game: the heartbeat, a device that has opened meanwhile, and whatever is due now.</summary>
        public void Tick()
        {
            _watchdog.Beat();
            List<Action<bool>>? toTell;
            bool opened;
            lock (_gate)
            {
                TickLocked(out toTell, out opened);
            }

            // Whoever waited for the output is told after the lock: what they do next
            // (showing a screen, playing a sound) is theirs and not this check's.
            if (toTell != null)
            {
                foreach (Action<bool> whenEnded in toTell)
                {
                    whenEnded(opened);
                }
            }
        }

        /// <summary>The tick's work, with the lock held.</summary>
        private void TickLocked(out List<Action<bool>>? toTell, out bool opened)
        {
            toTell = null;
            opened = false;
            if (_disposed)
            {
                return;
            }

            if (_opening.TryTake(out AudioDeviceReport? report, out string? failure))
            {
                OnOpeningEnded(report, failure);
                if (_waiting.Count > 0)
                {
                    toTell = new List<Action<bool>>(_waiting);
                    _waiting.Clear();
                    opened = report != null;
                }
            }
            else if (_opening.UnderWay && !_slowOpeningSaid && _clock.UtcNow - _openingSince >= SlowOpening)
            {
                _slowOpeningSaid = true;
                _log.Warn($"The sound device has been opening for {SlowOpening.TotalSeconds:F0} seconds.");
                _speech.Announce("The sound output is still opening.", AnnouncementPriority.Normal);
            }

            if (_due.Count == 0)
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

        /// <summary>From a timer, on its own thread: pause the device of a game that stopped ticking, resume it when it ticks again.</summary>
        public void CheckWatchdog()
        {
            lock (_gate)
            {
                // Only a device this check has seen open: while one is still opening,
                // asking it anything would wait for the opening, with the lock held.
                if (_disposed || !_ready)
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

                // A device left open, or still opening, when the mod unloads could hold the
                // game's exit; an exit that hangs brings the safe-mode question at the next
                // start. So an opening under way is waited for, within reason, and closed.
                if (!_opening.WaitUntilEnded(OpeningPatience))
                {
                    _log.Warn("The sound device was still opening when the mod unloaded; it could not be closed.");
                    return;
                }

                if (_device.IsOpen)
                {
                    _device.Close();
                    _log.Info("Sound device closed.");
                }
            }
        }

        /// <summary>Starts opening the device, unless that is under way already. The lock is held.</summary>
        private void StartOpening(bool unattended)
        {
            if (_opening.UnderWay || _opening.HasOutcome)
            {
                _log.Debug("Sound check asked for while the sound device is still opening.");
                return;
            }

            _unattended = unattended;
            _openingSince = _clock.UtcNow;
            _slowOpeningSaid = false;
            _opening.Start();
        }

        /// <summary>On the game's thread, on the first tick after the device opened or failed to. The lock is held.</summary>
        private void OnOpeningEnded(AudioDeviceReport? report, string? failure)
        {
            if (report == null)
            {
                _quietOpening = false;
                string reason = failure ?? "no reason was given";
                _log.Error("Sound cues are not available: " + reason + ".");
                _speech.Announce("Sound cues are not available: " + reason + ".", AnnouncementPriority.High);
                return;
            }

            _log.Info("Sound output: " + report.Describe());
            foreach (string warning in report.Warnings)
            {
                _log.Warn("Sound output: " + warning + ".");
            }

            _tick = _device.CreateBuffer(CueSynth.Tick(), CueSynth.SampleRate);
            _ready = true;
            if (_quietOpening)
            {
                // Opened for another user of the output: it says its own words.
                _quietOpening = false;
            }
            else if (_unattended)
            {
                AnnounceAndPlayUnattended();
            }
            else
            {
                // A device that did not read back as asked says so, before the invitation to listen.
                string warnings = string.Concat(System.Linq.Enumerable.Select(report.Warnings, warning => "Warning: " + warning + ". "));
                _speech.Announce(
                    $"Sound check ready, {report.Rendering}. {warnings}{ListenAgain.In(_keys)}".TrimEnd(),
                    AnnouncementPriority.High);
            }
        }

        /// <summary>The lock is held, and the device is ready.</summary>
        private void AnnounceAndPlayUnattended()
        {
            _speech.Announce("Sound check: a tick on the left, then one on the right.", AnnouncementPriority.High);
            _due.Clear();
            PlayPair(_clock.UtcNow + UnattendedLead, sayAfterwards: false);
        }

        /// <summary>The left tick at <paramref name="start"/> (at once when that is now), the right one a gap later. The lock is held.</summary>
        private void PlayPair(DateTime start, bool sayAfterwards)
        {
            // The two ticks are something the player asked for (round 111): standing
            // guidance rests from the left tick until the right one is heard out. The
            // path beacon's own sound is this tick; one heard meanwhile is the check's.
            Action left = () =>
            {
                _director?.Take(SoundRank.Asked, Gap + AfterRight);
                _device.Play(_tick, new SoundPlacement(-Side, 0f, 0f, TickGain));
            };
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
