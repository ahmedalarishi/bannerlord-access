using System;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Audio
{
    /// <summary>What the watchdog asks for when it is checked.</summary>
    internal enum WatchdogAction
    {
        None,
        Pause,
        Resume,
    }

    /// <summary>
    /// Keeps a sound from playing on when the game has stopped (round 100). The mixer runs
    /// on its own thread, so a pause, a loading screen or a frozen game would not stop it.
    /// The game's tick is the heartbeat: <see cref="Beat"/> on every tick, and a timer
    /// calls <see cref="Check"/>. A beat older than the limit asks for the device to be
    /// paused, once; the next beat asks for it to be resumed, once.
    ///
    /// The idea is grimdark's (its loops fall silent unless driven every quarter of a
    /// second). Pure and thread-safe: the beat comes from the game's thread, the check
    /// from a timer's.
    /// </summary>
    internal sealed class SoundWatchdog
    {
        private readonly IClock _clock;
        private readonly TimeSpan _staleAfter;
        private readonly object _gate = new object();
        private DateTime _lastBeat;
        private bool _paused;

        public SoundWatchdog(IClock clock, TimeSpan staleAfter)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _staleAfter = staleAfter;
            _lastBeat = clock.UtcNow;
        }

        /// <summary>True while the watchdog has asked for a pause and not yet for the resume.</summary>
        public bool Paused
        {
            get
            {
                lock (_gate)
                {
                    return _paused;
                }
            }
        }

        /// <summary>The game ticked.</summary>
        public void Beat()
        {
            lock (_gate)
            {
                _lastBeat = _clock.UtcNow;
            }
        }

        /// <summary>What to do with the device now. Each change is asked for once.</summary>
        public WatchdogAction Check()
        {
            lock (_gate)
            {
                bool stale = _clock.UtcNow - _lastBeat > _staleAfter;
                if (stale && !_paused)
                {
                    _paused = true;
                    return WatchdogAction.Pause;
                }

                if (!stale && _paused)
                {
                    _paused = false;
                    return WatchdogAction.Resume;
                }

                return WatchdogAction.None;
            }
        }
    }
}
