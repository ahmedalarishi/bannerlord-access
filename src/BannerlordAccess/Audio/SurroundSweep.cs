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
    /// Pulses rest either way: they play the same sounds, and a sweep's order says something.
    /// For the same reason the first sound waits until the last pulse is over, and a
    /// quiet longer (<see cref="QuietBefore"/>, round 145).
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

        /// <summary>
        /// From the end of the last sound that the sweep silences to the sweep's first
        /// sound (round 145). Pulses play the sweep's own sounds, and a pulse that has
        /// begun is heard out: a first sound on top of it is one more pulse to the ear.
        /// Longer than a step, to be heard as a quiet; shorter than the pause that says
        /// "now what is behind you". With no pulse just heard, the sweep begins at once.
        /// </summary>
        public static readonly TimeSpan QuietBefore = TimeSpan.FromMilliseconds(300);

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
        private readonly OutputWait _output;
        private readonly CueSupply _supply;
        private readonly SoundDirector _director;

        // The sound of each kind. A change replaces the whole table, so a sweep that is
        // playing keeps the one it began with.
        private IReadOnlyDictionary<SweepKind, string> _sounds = SweepKind.All.ToDictionary(kind => kind, kind => kind.DefaultCue);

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

        // What the hold of the sweep that plays leaves on: guidance, or nothing.
        private SoundRank? _leavesOn;
        private readonly LogOnce _once;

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
            _once = new LogOnce(_log);
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _output = new OutputWait(ensureSoundOutput);
            _director = director ?? throw new ArgumentNullException(nameof(director));
            _supply = new CueSupply(
                cues.Bank,
                log,
                "the sweep",
                "The sweep's sounds could not be made; a sweep answers in words alone.",
                _sounds.Values.ToArray(),
                runElsewhere);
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
            string cue = _supply.Known(name, _sounds[kind], kind.Words(2));
            if (cue == _sounds[kind])
            {
                return;
            }

            _sounds = _sounds.ToDictionary(sound => sound.Key, sound => sound.Key == kind ? cue : sound.Value);
            _supply.Use(_sounds.Values.ToArray());
            _log.Info($"Sweep sound for {kind.Words(2)}: {cue}.");
            if (_output.IsReady)
            {
                _supply.Prepare();
            }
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
            _once.Forget(); // a read that fails is written once for each sweep

            // The sounds are made while the output opens: the first sweep waits for the
            // slower of the two, not for one after the other. An output that did not
            // open last time is asked for again.
            _supply.Prepare();
            if (!_output.IsReady)
            {
                _output.Ask();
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
            _supply.Prepare(); // one may have been changed meanwhile
            if (_output.IsReady && _supply.IsReady)
            {
                Begin(now);
                return;
            }

            if (_output.HasFailed || now - _askedAt >= WaitAtMost)
            {
                // No sounds this time. The key is still answered, in words.
                _log.Debug(_output.HasFailed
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

            // The stage is taken either way. Where guidance is to go on, the hold says so,
            // and silences only what is below guidance (the director's rule 6). It is
            // taken now, also where the first sound waits: nothing new begins in the quiet.
            _leavesOn = LeavesGuidanceOn ? SoundRank.Guidance : (SoundRank?)null;
            DateTime first = FirstSoundAt(now);
            if (!_director.Take(SoundRank.Asked, (first - now) + HoldFor(plan.Count), _leavesOn))
            {
                // Something more urgent has the stage. The key is still answered, in words.
                _log.Debug($"Sweep of {NameOf(scene)} without sounds: something more urgent has the stage.");
                End();
                _speech.Announce(plan.Line, AnnouncementPriority.Normal);
                return;
            }

            _stageHeld = true;
            _plan = plan;
            _order = plan.Ahead.Concat(plan.Behind).ToList();
            _firstBehind = plan.Ahead.Count;
            _next = 0;
            _played = 0;
            _playing = _sounds;
            _lastSound = now;
            _nextDue = first;
            _phase = Phase.Playing;

            // One line for a sweep, never one for each sound.
            _log.Debug($"Sweep of {NameOf(scene)}: {plan.Count} of {plan.Total} targets, {plan.Behind.Count} of them behind."
                + (scene.Category == null ? $" {plan.Counts}." : string.Empty));
            TickPlaying();
        }

        /// <summary>
        /// When a sweep that begins now has its first sound: now, or a quiet after the
        /// last sound of what it silences (<see cref="QuietBefore"/>). The director
        /// knows when that one is over (its rule 8).
        /// </summary>
        private DateTime FirstSoundAt(DateTime now)
        {
            if (!(_director.LastVoiceEndBelow(SoundRank.Asked, _leavesOn) is DateTime over))
            {
                return now;
            }

            // No sound of the mod's is as long as the time a late sound is given up
            // after. An end further ahead than that is none: the computer's clock was
            // set back, and waiting for it would leave the key unanswered for as long.
            DateTime first = over + QuietBefore;
            return first > now && over - now <= GiveUpAfter ? first : now;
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
                    _director.Take(SoundRank.Asked, HoldFor(_order.Count - _next), _leavesOn);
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
            _once.Error(message, exception);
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
