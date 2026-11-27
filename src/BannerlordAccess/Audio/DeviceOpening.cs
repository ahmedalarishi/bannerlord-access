using System;
using System.Threading;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// Opens a sound device away from the game's thread (round 102, step 1b of the sound
    /// engine). Opening loads the library and starts the sound card's stream: it took
    /// three quarters of a second in the game in round 100, which on the game's own thread
    /// is a frozen picture and a frozen game.
    ///
    /// The game's thread asks with <see cref="Start"/> and looks with <see cref="TryTake"/>
    /// on its ticks; the outcome is handed over exactly once. Nothing here speaks or
    /// touches the game: what the outcome means is the caller's business, on the game's
    /// thread. While an opening is under way the caller leaves the device alone.
    /// </summary>
    internal sealed class DeviceOpening
    {
        private readonly IAudioDevice _device;
        private readonly LogService _log;
        private readonly Action<Action> _runElsewhere;
        private readonly object _gate = new object();
        private readonly ManualResetEventSlim _ended = new ManualResetEventSlim(true);
        private bool _underWay;
        private bool _hasOutcome;
        private AudioDeviceReport? _report;
        private string? _failure;

        /// <param name="runElsewhere">
        /// Where the opening runs. Left out, it gets a thread of its own. The tests pass
        /// their own, to hold an opening back or to let it end at once.
        /// </param>
        public DeviceOpening(IAudioDevice device, LogService log, Action<Action>? runElsewhere = null)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _runElsewhere = runElsewhere ?? OnAThreadOfItsOwn;
        }

        /// <summary>True from <see cref="Start"/> until the device has opened or failed to.</summary>
        public bool UnderWay
        {
            get
            {
                lock (_gate)
                {
                    return _underWay;
                }
            }
        }

        /// <summary>True while an outcome waits to be taken.</summary>
        public bool HasOutcome
        {
            get
            {
                lock (_gate)
                {
                    return _hasOutcome;
                }
            }
        }

        /// <summary>Starts an opening. False, and nothing started, while one is under way or its outcome has not been taken.</summary>
        public bool Start()
        {
            lock (_gate)
            {
                if (_underWay || _hasOutcome)
                {
                    return false;
                }

                _underWay = true;
                _ended.Reset();
            }

            _runElsewhere(Open);
            return true;
        }

        /// <summary>
        /// The outcome of an opening that has ended, once: the device's report, or null
        /// with the reason it could not open. False while there is nothing to take.
        /// </summary>
        public bool TryTake(out AudioDeviceReport? report, out string? failure)
        {
            lock (_gate)
            {
                if (!_hasOutcome)
                {
                    report = null;
                    failure = null;
                    return false;
                }

                _hasOutcome = false;
                report = _report;
                failure = _failure;
                return true;
            }
        }

        /// <summary>Waits for an opening under way to end. False when it had not ended by then.</summary>
        public bool WaitUntilEnded(TimeSpan patience) => _ended.Wait(patience);

        private void Open()
        {
            AudioDeviceReport? report = null;
            string? failure;
            try
            {
                report = _device.Open(out failure);
            }
            catch (Exception exception)
            {
                _log.Error("Opening the sound device threw.", exception);
                failure = "the sound library could not be used";
            }

            lock (_gate)
            {
                _report = report;
                _failure = report == null ? failure ?? "no reason was given" : null;
                _underWay = false;
                _hasOutcome = true;
            }

            _ended.Set();
        }

        private static void OnAThreadOfItsOwn(Action work)
        {
            new Thread(() => work())
            {
                IsBackground = true,
                Name = "Bannerlord Access: sound device opening",
            }.Start();
        }
    }
}
