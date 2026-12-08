using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The sweep (round 111, step 3 of the sound engine: "what is around you"). On a key,
    /// things are played one at a time, each from where it is: first what is ahead of the
    /// listener and beside them from left to right, then after a pause what is behind
    /// them (the order is <see cref="SweepPlan"/>'s). One sound for each thing, placed and
    /// shaped by the codes every cue has (<see cref="CueCoding"/>): the nearer the higher
    /// and louder, behind darker, above or below a glide. Which sound it is says what the
    /// thing is: each <see cref="SweepKind"/> has its own since round 121. One spoken line
    /// follows the sounds: what was played, and how many of them are behind.
    ///
    /// It is the second of the mod's sound systems, and what the player asked for goes
    /// before standing guidance: while a sweep plays, the stage is its own
    /// (<see cref="SoundDirector"/>) and the path beacon rests, unless both are to be
    /// heard (<see cref="LeavesGuidanceOn"/>, which the mod starts with since round 122).
    /// A warning would take the stage from it; then it is dropped, and its line is not owed.
    ///
    /// The order is planned once, as the sweep begins. Nothing else of the game is kept:
    /// where a thing is and what it is, is read again at the moment its sound plays, with
    /// the listener as they stand then. A thing that has left by then is passed over.
    ///
    /// Nothing is loaded before the first sweep is asked for: that key press opens the
    /// sound output, and has the sounds made meanwhile, away from the game's thread. The
    /// sweep begins once all are there, with a look at the scene as it is at that moment.
    /// If they are not there in time, the line is said without the sounds.
    /// </summary>
    internal sealed class SurroundSweep
    {
        /// <summary>From one sound to the next. The two mods' players settled between a tenth and a fifth of a second.</summary>
        public static readonly TimeSpan Step = TimeSpan.FromMilliseconds(200);

        /// <summary>From the last sound ahead to the first sound behind: long enough to be heard as a pause.</summary>
        public static readonly TimeSpan BehindPause = TimeSpan.FromMilliseconds(600);

        /// <summary>From the last sound to the spoken line: the sound is heard out first.</summary>
        public static readonly TimeSpan LineAfter = TimeSpan.FromMilliseconds(350);

        /// <summary>A sound later than this is not played any more: the game stood still, and the look is old.</summary>
        public static readonly TimeSpan GiveUpAfter = TimeSpan.FromSeconds(1);

        /// <summary>How long a sweep waits for the sound output and its sounds before it answers in words alone.</summary>
        public static readonly TimeSpan WaitAtMost = TimeSpan.FromSeconds(4);

        private enum Phase
        {
            Idle,
            Waiting,
            Playing,
        }

        private readonly CuePlayer _cues;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly IClock _clock;
        private readonly Action<Action<bool>> _ensureSoundOutput;
        private readonly SoundDirector _director;
        private readonly Action<Action> _runElsewhere;

        // The sound of each kind. A change replaces the whole table, so a sweep that is
        // playing keeps the one it began with.
        private IReadOnlyDictionary<SweepKind, string> _sounds = SweepKind.All.ToDictionary(kind => kind, kind => kind.DefaultCue);
        private IReadOnlyDictionary<SweepKind, string>? _soundsAsked;
        private bool _outputReady;
        private bool _outputAsked;
        private bool _outputFailed;

        private Phase _phase;
        private Func<SweepScene?>? _readScene;
        private Func<string, SweepSighting?>? _readThing;
        private DateTime _askedAt;

        private SweepPlan? _plan;
        private List<string> _order = new List<string>();
        private int _firstBehind;
        private int _next;
        private int _played;
        private IReadOnlyDictionary<SweepKind, string>? _playing;
        private DateTime _lastSound;
        private DateTime _nextDue;
        private bool _stageHeld;
        private bool _readFailureLogged;

        /// <param name="ensureSoundOutput">Opens the sound output if it is not open, and calls back with whether it is.</param>
        /// <param name="runElsewhere">Where the sounds are made. Left out, on a thread of the pool; the tests pass their own.</param>
        public SurroundSweep(
            CuePlayer cues,
            IScreenReaderService speech,
            LogService log,
            IClock clock,
            Action<Action<bool>> ensureSoundOutput,
            SoundDirector director,
            Action<Action>? runElsewhere = null)
        {
            _cues = cues ?? throw new ArgumentNullException(nameof(cues));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _ensureSoundOutput = ensureSoundOutput ?? throw new ArgumentNullException(nameof(ensureSoundOutput));
            _director = director ?? throw new ArgumentNullException(nameof(director));
            _runElsewhere = runElsewhere ?? (work => System.Threading.ThreadPool.QueueUserWorkItem(_ => work()));
        }

        /// <summary>True from the key until the line is said, or until the sweep is stopped or dropped.</summary>
        public bool IsRunning => _phase != Phase.Idle;

        /// <summary>
        /// Whether standing guidance goes on sounding while a sweep plays (round 121, an
        /// option). A sweep that is playing stays as it began.
        /// </summary>
        public bool LeavesGuidanceOn { get; set; }

        /// <summary>
        /// Chooses which of the mod's cue sounds a sweep plays for a kind of thing. A name
        /// that is no cue sound is not taken up, and the log says so. A sweep that is
        /// playing keeps the sounds it began with.
        /// </summary>
        public void UseSound(SweepKind kind, string? name)
        {
            foreach (KeyValuePair<string, CueSpec> cue in CueSounds.All)
            {
                if (string.Equals(cue.Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    if (cue.Key != _sounds[kind])
                    {
                        _sounds = _sounds.ToDictionary(sound => sound.Key, sound => sound.Key == kind ? cue.Key : sound.Value);
                        _log.Info($"Sweep sound for {kind.Words(2)}: {cue.Key}.");
                        if (_outputReady)
                        {
                            PrepareSounds();
                        }
                    }

                    return;
                }
            }

            _log.Warn($"'{name}' is no cue sound of the mod's; the sweep keeps {_sounds[kind]} for {kind.Words(2)}.");
        }

        /// <summary>
        /// The key: a sweep is asked for. One that is playing starts over. The scene is
        /// read when the sweep begins, on the next tick that finds the sound output and
        /// the sounds ready.
        /// </summary>
        /// <param name="readScene">The things to play, with the listener, now. Null: there is nothing, and the reader has said why.</param>
        /// <param name="readThing">One thing by its identity, with the listener, now. Null: it has left.</param>
        public void Start(Func<SweepScene?> readScene, Func<string, SweepSighting?> readThing)
        {
            End();
            _readScene = readScene ?? throw new ArgumentNullException(nameof(readScene));
            _readThing = readThing ?? throw new ArgumentNullException(nameof(readThing));
            _phase = Phase.Waiting;
            _askedAt = _clock.UtcNow;
            _outputFailed = false;
            _readFailureLogged = false;
            PrepareSounds();
            if (!_outputReady)
            {
                EnsureOutput();
            }
        }

        /// <summary>Ends a sweep without a word: a screen took the keys, a conversation began, the scene is over.</summary>
        public void Stop()
        {
            End();
        }

        /// <summary>One frame of the game with the keys in the scene's hands.</summary>
        public void Tick()
        {
            switch (_phase)
            {
                case Phase.Waiting:
                    TickWaiting();
                    break;
                case Phase.Playing:
                    TickPlaying();
                    break;
            }
        }

        private void TickWaiting()
        {
            DateTime now = _clock.UtcNow;
            PrepareSounds(); // one may have been changed meanwhile
            if (_outputReady && _sounds.Values.All(_cues.Bank.IsPrepared))
            {
                Begin(now);
                return;
            }

            if (_outputFailed || now - _askedAt >= WaitAtMost)
            {
                // No sounds this time. The key is still answered, in words.
                _log.Debug(_outputFailed
                    ? "Sweep without sounds: the sound output did not open."
                    : "Sweep without sounds: the sound output or the sweep's sounds were not ready in time.");
                SweepScene? scene = ReadScene();
                End();
                if (scene != null)
                {
                    _speech.Announce(SweepPlan.Make(scene).Line, AnnouncementPriority.Normal);
                }
            }
        }

        private void Begin(DateTime now)
        {
            SweepScene? scene = ReadScene();
            if (scene == null)
            {
                End(); // nothing to look at: the reader has said why
                return;
            }

            SweepPlan plan = SweepPlan.Make(scene);
            if (plan.Count == 0)
            {
                End();
                _speech.Announce(plan.Line, AnnouncementPriority.Normal);
                return;
            }

            bool takesTheStage = !LeavesGuidanceOn;
            if (takesTheStage ? !_director.Take(SoundRank.Asked, HoldFor(plan.Count)) : !_director.MaySound(SoundRank.Asked))
            {
                // Something more urgent has the stage. The key is still answered, in words.
                _log.Debug($"Sweep of {NameOf(scene)} without sounds: something more urgent has the stage.");
                End();
                _speech.Announce(plan.Line, AnnouncementPriority.Normal);
                return;
            }

            _stageHeld = takesTheStage;
            _plan = plan;
            _order = plan.Ahead.Concat(plan.Behind).ToList();
            _firstBehind = plan.Ahead.Count;
            _next = 0;
            _played = 0;
            _playing = _sounds;
            _lastSound = now;
            _nextDue = now;
            _phase = Phase.Playing;

            // One line for a sweep, never one for each sound.
            _log.Debug($"Sweep of {NameOf(scene)}: {plan.Count} of {plan.Total} targets, {plan.Behind.Count} of them behind."
                + (scene.Category == null ? $" {plan.Counts}." : string.Empty));
            TickPlaying();
        }

        /// <summary>What a sweep is of, for the log.</summary>
        private static string NameOf(SweepScene scene) => scene.Category == null ? "everything" : $"'{scene.Category}'";

        private void TickPlaying()
        {
            DateTime now = _clock.UtcNow;
            if (!_director.MaySound(SoundRank.Asked))
            {
                _log.Debug("Sweep cut short: something more urgent has the stage.");
                End();
                return;
            }

            if (now - _nextDue > GiveUpAfter)
            {
                // A paused game does not tick. When it comes back, the look is old.
                _log.Debug("Sweep dropped: the game stood still in the middle of it.");
                End();
                return;
            }

            // One sound a frame at the most, so that a late frame brings no burst.
            while (_next < _order.Count)
            {
                DateTime due = _played == 0 ? _nextDue : _lastSound + GapBefore(_next);
                if (now < due)
                {
                    _nextDue = due;
                    return;
                }

                string id = _order[_next++];
                if (!TryPlay(id))
                {
                    continue; // it has left: the next one takes its place
                }

                // The beat is kept from when a sound was due, not from the frame that
                // played it: a sound waits for its frame, and twelve sounds would run a
                // fifth of a second late between them. After a hitch the beat starts
                // afresh from now, so nothing is caught up in a burst.
                _lastSound = now - due < Step ? due : now;
                _played++;
                _nextDue = _next < _order.Count ? _lastSound + GapBefore(_next) : _lastSound + LineAfter;
                if (_stageHeld)
                {
                    _director.Take(SoundRank.Asked, HoldFor(_order.Count - _next));
                }

                return;
            }

            if (_played > 0 && now < _lastSound + LineAfter)
            {
                return; // the last sound is heard out first
            }

            string line = _plan!.Line;
            End();
            _speech.Announce(line, AnnouncementPriority.Normal);
        }

        /// <summary>The time before a sound: a step, or the pause that says "now what is behind you".</summary>
        private TimeSpan GapBefore(int index)
        {
            return index == _firstBehind && _played > 0 ? BehindPause : Step;
        }

        /// <summary>
        /// How long the stage is asked for with so many sounds still to come. Generous,
        /// since the hold is given back at the end: it covers the pause, the wait for the
        /// line, and a frame as late as a sweep survives. A sweep that is never ticked
        /// again (a paused game) loses the stage by itself after this.
        /// </summary>
        private static TimeSpan HoldFor(int soundsToCome)
        {
            return TimeSpan.FromTicks(Step.Ticks * Math.Max(0, soundsToCome)) + BehindPause + LineAfter + GiveUpAfter;
        }

        /// <summary>Plays one thing from where it is now. False when it has left, or is no place.</summary>
        private bool TryPlay(string id)
        {
            SweepSighting? seen;
            try
            {
                seen = _readThing!(id);
            }
            catch (Exception exception)
            {
                LogReadFailure("Reading a thing for the sweep failed; it is passed over.", exception);
                return false;
            }

            if (seen == null)
            {
                return false;
            }

            SweepThing thing = seen.Value.Thing;
            if (!ListenerSpace.TryPlace(seen.Value.Listener, thing.X, thing.Y, thing.Z, out float right, out float up, out float ahead))
            {
                return false;
            }

            PlacedCue placed = Placement.Place(right, up, ahead, _cues.Coding);
            if (!placed.IsValid)
            {
                return false;
            }

            // A voice that is not free is the device's to report (it logs that once): the
            // thing still had its turn.
            _cues.Play(_playing![thing.Kind], placed);
            return true;
        }

        private SweepScene? ReadScene()
        {
            try
            {
                return _readScene!();
            }
            catch (Exception exception)
            {
                LogReadFailure("Reading the scene for a sweep failed; nothing is played.", exception);
                return null;
            }
        }

        private void LogReadFailure(string message, Exception exception)
        {
            if (!_readFailureLogged)
            {
                _readFailureLogged = true; // once for a sweep
                _log.Error(message, exception);
            }
        }

        /// <summary>Opens the sound output for a sweep that waits for it, once at a time.</summary>
        private void EnsureOutput()
        {
            if (_outputAsked)
            {
                return;
            }

            _outputAsked = true;
            _ensureSoundOutput(opened =>
            {
                _outputAsked = false;
                if (opened)
                {
                    _outputReady = true;
                }
                else
                {
                    // The reason has been said by whoever opens the output.
                    _outputFailed = true;
                }
            });
        }

        /// <summary>
        /// Has the sounds made, once, away from the game's thread: making one cue's versions
        /// is a tenth of a second of work and more.
        /// </summary>
        private void PrepareSounds()
        {
            if (_soundsAsked == _sounds)
            {
                return;
            }

            _soundsAsked = _sounds;
            CueBank bank = _cues.Bank;
            LogService log = _log;
            string[] cues = _sounds.Values.ToArray();
            _runElsewhere(() =>
            {
                try
                {
                    bank.Prepare(cues);
                }
                catch (Exception exception)
                {
                    log.Error("The sweep's sounds could not be made; a sweep answers in words alone.", exception);
                }
            });
        }

        private void End()
        {
            if (_stageHeld)
            {
                _stageHeld = false;
                _director.Release(SoundRank.Asked);
            }

            _phase = Phase.Idle;
            _plan = null;
            _readScene = null;
            _readThing = null;
            _order = new List<string>();
            _next = 0;
            _played = 0;
        }
    }
}
