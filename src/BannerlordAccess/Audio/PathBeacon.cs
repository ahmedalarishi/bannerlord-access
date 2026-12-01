using System;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// Where the next stretch of the path leads, as the beacon is told it: a point in the
    /// world, and whether it is the end of the way.
    /// </summary>
    internal readonly struct BeaconPoint
    {
        public BeaconPoint(float x, float y, float z, bool isTarget)
        {
            X = x;
            Y = y;
            Z = z;
            IsTarget = isTarget;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        /// <summary>True for the end of the way: only then does the point's height mean anything.</summary>
        public bool IsTarget { get; }
    }

    /// <summary>
    /// The path beacon (round 108, step 2 of the sound engine): a sound where the next
    /// stretch of the path to the tracked target leads, so that walking there does not
    /// take a key press and a spoken line every few steps. (The tracked target since
    /// round 109: the one the player pressed the tracking key on. Until then it was
    /// whatever the brackets were on, and browsing the list moved the beacon about.)
    ///
    /// Two sounds say how the player stands to the path:
    ///  - the tick, quiet and small, wherever the path lies ahead or to a side: from
    ///    straight ahead when the player is on course, from the side the path lies on
    ///    when they are off it;
    ///  - behind, the knock: low and dull, and darker still by the coding.
    /// Round 108 had a third, the ping, for off course. The user's verdict after the
    /// first field test (round 109): too different a sound for one beacon, better used
    /// elsewhere; the tick itself, taking the direction, is the trial. So on course and
    /// off course differ by where the tick comes from, and by one more thing: crossing
    /// the edge between them is answered by a tick out of its beat, on that frame.
    /// Each sound is placed and shaped by the codes every cue has (<see cref="CueCoding"/>): the
    /// nearer the turn, the faster it repeats, the higher and the louder; on the last
    /// stretch a target above or below glides up or down.
    ///
    /// On course is within <see cref="OnCourseDegrees"/> of the heading. Behind begins
    /// where the spoken directions say "behind you". Both have slack on the way back, so
    /// that a sound does not flicker at an edge.
    ///
    /// Nothing of the game is remembered into a sound: every sound is placed from a read
    /// of the course made on the very tick it plays. A read is asked for when a sound is
    /// due, and when the player's turning seems to have changed which sound it would be.
    /// For that guess alone the beacon keeps the last point it was told; a sound is never
    /// made from it. So turning onto the path is heard at once, and the course is read a
    /// few times a second and not on every frame.
    ///
    /// It counts from the heading it is given: on foot where the player looks, on a horse
    /// where the horse heads. It is silent whenever it is not ticked: the game's side
    /// decides when (a screen has the keys, a conversation, no target), and a paused game
    /// does not tick at all.
    ///
    /// Off by default. Switching it on opens the sound output, which loads the sound
    /// library: a player who never asks for sound never has it in the game's process.
    /// Its sounds are made then too, away from the game's thread (it is half a
    /// second of work); until they are there it is silent.
    ///
    /// It is standing guidance, the lowest rank on the mod's one stage (round 111): it
    /// rests while a sweep of what is around the player plays, and comes back by itself
    /// (<see cref="SoundDirector"/>).
    /// </summary>
    internal sealed class PathBeacon
    {
        /// <summary>The beacon's sounds until a player chooses others (<see cref="UseSounds"/>, round 110).</summary>
        public const string OnCourseCue = CueSounds.TickName;

        /// <summary>The same sound as on course since round 109 (the ping until then): where it comes from says the rest.</summary>
        public const string OffCourseCue = CueSounds.TickName;

        public const string BehindCue = CueSounds.TockName;

        /// <summary>A path within this of the heading is on course.</summary>
        public const float OnCourseDegrees = 10f;

        /// <summary>Once on course, it stays so up to this.</summary>
        public const float OnCourseLeaveDegrees = 15f;

        /// <summary>A path beyond this is behind: where the spoken directions begin to say "behind you".</summary>
        public const float BehindDegrees = NavBearingComposer.SideMaxDegrees;

        /// <summary>Once behind, it stays so down to this.</summary>
        public const float BehindLeaveDegrees = 110f;

        /// <summary>A turn of this much since the last look is worth another look at which sound it would be.</summary>
        public const float TurnedDegrees = 3f;

        /// <summary>Two sounds are never closer together than this, however the player turns.</summary>
        public static readonly TimeSpan MinimumGap = TimeSpan.FromMilliseconds(120);

        /// <summary>With nothing to point at (arrived, the target gone), the course is asked for again this often.</summary>
        public static readonly TimeSpan AskAgainAfter = TimeSpan.FromMilliseconds(500);

        private enum Course
        {
            None,
            OnCourse,
            OffCourse,
            Behind,
        }

        private readonly CuePlayer _cues;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly IClock _clock;
        private readonly Action<Action<bool>> _ensureSoundOutput;
        private readonly Action<bool>? _remember;
        private readonly Action<Action> _runElsewhere;
        private readonly SoundDirector? _director;

        private string _onCourseCue = OnCourseCue;
        private string _offCourseCue = OffCourseCue;
        private string _behindCue = BehindCue;

        private bool _outputReady;
        private bool _outputAsked;
        private bool _soundsAsked;
        private bool _soundsReady;

        private string? _key;
        private Course _sounding;
        private bool _hasPoint;
        private BeaconPoint _point;
        private DateTime _nextDue;
        private DateTime _lastSound;
        private float _lookedHeadingX;
        private float _lookedHeadingY;

        /// <param name="ensureSoundOutput">Opens the sound output if it is not open, and calls back with whether it is.</param>
        /// <param name="on">Whether it is on from the start: the player's choice of last time.</param>
        /// <param name="remember">Told whenever it is switched: keeps the choice for the next start.</param>
        /// <param name="runElsewhere">Where the sounds are made. Left out, on a thread of the pool; the tests pass their own.</param>
        /// <param name="director">Who may sound when more than one system has something to say. Left out, the beacon sounds whenever it is ticked.</param>
        public PathBeacon(
            CuePlayer cues,
            IScreenReaderService speech,
            LogService log,
            IClock clock,
            Action<Action<bool>> ensureSoundOutput,
            bool on = false,
            Action<bool>? remember = null,
            Action<Action>? runElsewhere = null,
            SoundDirector? director = null)
        {
            _director = director;
            _runElsewhere = runElsewhere ?? (work => System.Threading.ThreadPool.QueueUserWorkItem(_ => work()));
            _cues = cues ?? throw new ArgumentNullException(nameof(cues));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _ensureSoundOutput = ensureSoundOutput ?? throw new ArgumentNullException(nameof(ensureSoundOutput));
            _remember = remember;
            IsOn = on;
        }

        public bool IsOn { get; private set; }

        /// <summary>The beacon's key. The words say what a player needs to know when nothing will sound yet.</summary>
        /// <param name="tracking">Whether a target is tracked: the beacon leads to the tracked target and to nothing else.</param>
        public void Toggle(bool tracking)
        {
            if (IsOn)
            {
                IsOn = false;
                Silence();
                _remember?.Invoke(false);
                _log.Info("Path beacon off.");
                _speech.Announce("Path beacon off.", AnnouncementPriority.Interrupt);
                return;
            }

            IsOn = true;
            _remember?.Invoke(true);
            _log.Info("Path beacon on.");
            _speech.Announce(
                tracking ? "Path beacon on." : "Path beacon on. Choose a target and press Equals to track it.",
                AnnouncementPriority.Interrupt);
            if (_outputReady)
            {
                PrepareCues();
            }
            else
            {
                EnsureOutput();
            }
        }

        /// <summary>
        /// Switches it as the options screen does (round 110): no words of its own, since
        /// the screen says its row, and the choice is not handed on to be remembered,
        /// since the screen's store has written it already. Set to what it is, nothing
        /// happens.
        /// </summary>
        public void SetOn(bool on)
        {
            if (IsOn == on)
            {
                return;
            }

            IsOn = on;
            if (!on)
            {
                Silence();
                _log.Info("Path beacon off (from the options).");
                return;
            }

            _log.Info("Path beacon on (from the options).");
            if (_outputReady)
            {
                PrepareCues();
            }
            else
            {
                EnsureOutput();
            }
        }

        /// <summary>
        /// Chooses which of the mod's cue sounds it plays on course, off course and behind
        /// (round 110; the user: the mod decides which sound plays where, and a player may
        /// change it). A name that is no cue sound is not taken up: that sound stays what
        /// it was, and the log says so. A newly chosen sound is made away from the game's
        /// thread like the first ones; until it is there the beacon is silent.
        /// </summary>
        public void UseSounds(string onCourse, string offCourse, string behind)
        {
            string on = Known(onCourse, _onCourseCue, "on course");
            string off = Known(offCourse, _offCourseCue, "off course");
            string back = Known(behind, _behindCue, "behind");
            if (on == _onCourseCue && off == _offCourseCue && back == _behindCue)
            {
                return;
            }

            _onCourseCue = on;
            _offCourseCue = off;
            _behindCue = back;
            _soundsAsked = false;
            _soundsReady = false;
            _log.Info($"Path beacon sounds: {on} on course, {off} off course, {back} behind.");
            if (IsOn && _outputReady)
            {
                PrepareCues();
            }
        }

        /// <summary>A cue sound's name as the mod has it, whatever case it was given in; what it was before when it is none.</summary>
        private string Known(string? name, string before, string where)
        {
            foreach (System.Collections.Generic.KeyValuePair<string, CueSpec> cue in CueSounds.All)
            {
                if (string.Equals(cue.Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    return cue.Key;
                }
            }

            _log.Warn($"'{name}' is no cue sound of the mod's; the path beacon keeps {before} for {where}.");
            return before;
        }

        /// <summary>
        /// Has the sounds made, once, away from the game's thread: making them is
        /// half a second of work, and no turn off the path may wait for its sound.
        /// </summary>
        private void PrepareCues()
        {
            if (_soundsAsked)
            {
                return;
            }

            _soundsAsked = true;
            CueBank bank = _cues.Bank;
            LogService log = _log;
            string onCourse = _onCourseCue;
            string offCourse = _offCourseCue;
            string behind = _behindCue;
            _runElsewhere(() =>
            {
                try
                {
                    bank.Prepare(onCourse, offCourse, behind);
                }
                catch (Exception exception)
                {
                    log.Error("The path beacon's sounds could not be made; it stays silent.", exception);
                }
            });
        }

        /// <summary>
        /// Opens the sound output for a beacon that is on, once. Called where the beacon
        /// is first needed, so that being on from the settings loads nothing before that.
        /// </summary>
        public void EnsureOutput()
        {
            if (!IsOn || _outputReady || _outputAsked)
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
                    if (IsOn)
                    {
                        PrepareCues();
                    }
                }
                else if (IsOn)
                {
                    // The reason has been said by whoever opens the output.
                    IsOn = false;
                    Silence();
                    _remember?.Invoke(false);
                    _log.Warn("Path beacon off: the sound output did not open.");
                }
            });
        }

        /// <summary>
        /// Nothing is to sound on this tick, for a reason the beacon does not need to
        /// know. When it is ticked again, the first sound comes at once.
        /// </summary>
        public void Silence()
        {
            _key = null;
            _sounding = Course.None;
            _hasPoint = false;
            _nextDue = DateTime.MinValue;
        }

        /// <summary>
        /// One frame of the game with a target chosen and nothing against a sound.
        /// </summary>
        /// <param name="key">What the course is to: another key is another target, heard at once.</param>
        /// <param name="x">The player's place in the world.</param>
        /// <param name="headingX">Where the player's movement goes: east part.</param>
        /// <param name="readCourse">Reads where the next stretch of the path leads, now. Null: there is nothing to point at.</param>
        public void Tick(string key, float x, float y, float z, float headingX, float headingY, Func<BeaconPoint?> readCourse)
        {
            if (!IsOn || !_outputReady)
            {
                return;
            }

            // Standing guidance is the lowest rank (round 111): while something the
            // player asked for has the stage, a sweep of what is around them, the beacon
            // rests and reads no course. Silenced the way a screen silences it, so its
            // first sound comes at once when the stage is free again.
            if (_director != null && !_director.MaySound(SoundRank.Guidance))
            {
                Silence();
                return;
            }

            if (!_soundsReady)
            {
                CueBank bank = _cues.Bank;
                if (!bank.IsPrepared(_onCourseCue) || !bank.IsPrepared(_offCourseCue) || !bank.IsPrepared(_behindCue))
                {
                    return;
                }

                _soundsReady = true;
            }

            DateTime now = _clock.UtcNow;
            if (!string.Equals(key, _key, StringComparison.Ordinal))
            {
                Silence();
                _key = key;
            }

            if (now - _lastSound < MinimumGap)
            {
                return;
            }

            bool due = now >= _nextDue;
            if (!due)
            {
                // Between two sounds only the player's turning is watched, against the
                // point of the last read: a guess at whether another sound is owed.
                if (!_hasPoint
                    || Math.Abs(NavBearingComposer.SignedAngleDegrees(_lookedHeadingX, _lookedHeadingY, headingX, headingY)) < TurnedDegrees)
                {
                    return;
                }

                _lookedHeadingX = headingX;
                _lookedHeadingY = headingY;
                if (Classify(x, y, headingX, headingY, _point) == _sounding)
                {
                    return;
                }
            }

            BeaconPoint? read = readCourse();
            if (read == null)
            {
                Rest(now);
                return;
            }

            // The point as the player has it: to the right, up, ahead. A heading that is
            // no direction places nothing.
            BeaconPoint point = read.Value;
            if (!ListenerSpace.TryPlace(
                new ListenerPose(x, y, z, headingX, headingY), point.X, point.Y, point.Z,
                out float right, out float up, out float ahead))
            {
                Rest(now);
                return;
            }

            if (!point.IsTarget)
            {
                up = 0f; // a bend of the path has no height of its own
            }

            float dx = point.X - x;
            float dy = point.Y - y;
            PlacedCue placed = Placement.Place(right, up, ahead, _cues.Coding);
            if (!placed.IsValid)
            {
                Rest(now);
                return;
            }

            _point = point;
            _hasPoint = true;
            _lookedHeadingX = headingX;
            _lookedHeadingY = headingY;
            Course course = Classify(x, y, headingX, headingY, point);
            if (!due && course == _sounding)
            {
                return; // the fresh read says nothing changed after all
            }

            if (course != _sounding)
            {
                // What it sounds goes into the log when it changes, never at every sound:
                // a report of "the wrong sound" can then be held against what it knew.
                _log.Debug(Describe(course, NavBearingComposer.SignedAngleDegrees(headingX, headingY, dx, dy), placed.Meters));
            }

            _cues.Play(CueFor(course), placed);
            _sounding = course;
            _lastSound = now;
            _nextDue = now + TimeSpan.FromSeconds(placed.PeriodSeconds);
        }

        /// <summary>Nothing to point at: silent, and the course is asked for again in a while.</summary>
        private void Rest(DateTime now)
        {
            _sounding = Course.None;
            _hasPoint = false;
            _nextDue = now + AskAgainAfter;
        }

        /// <summary>Which sound a heading gets against a point, with slack on the way back from the sound playing now.</summary>
        private Course Classify(float x, float y, float headingX, float headingY, in BeaconPoint point)
        {
            float dx = point.X - x;
            float dy = point.Y - y;
            if (dx * dx + dy * dy < 1e-6f)
            {
                return Course.OnCourse; // standing on the point: there is no way to be off it
            }

            double off = Math.Abs(NavBearingComposer.SignedAngleDegrees(headingX, headingY, dx, dy));
            if (off <= (_sounding == Course.OnCourse ? OnCourseLeaveDegrees : OnCourseDegrees))
            {
                return Course.OnCourse;
            }

            return off > (_sounding == Course.Behind ? BehindLeaveDegrees : BehindDegrees) ? Course.Behind : Course.OffCourse;
        }

        private static string Describe(Course course, double signedDegrees, float meters)
        {
            string word = course == Course.OnCourse ? "on course" : course == Course.Behind ? "behind" : "off course";
            int degrees = (int)Math.Round(Math.Abs(signedDegrees), MidpointRounding.AwayFromZero);
            string where = degrees == 0
                ? "straight ahead"
                : $"{degrees} degrees to the {(signedDegrees > 0 ? "right" : "left")}";
            return $"Path beacon: {word}, the path {where}, {Math.Round(meters, MidpointRounding.AwayFromZero):F0} m.";
        }

        private string CueFor(Course course)
        {
            switch (course)
            {
                case Course.OnCourse: return _onCourseCue;
                case Course.Behind: return _behindCue;
                default: return _offCourseCue;
            }
        }
    }
}
