using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// Pulses (round 144, the rest of step 3 of the sound engine): each thing near the
    /// player repeats its kind's sound by itself, from where it is, for as long as pulses
    /// are switched on. The nearer a thing, the higher and the louder its sound: the
    /// codes every cue has (<see cref="CueCoding"/>). An enemy also repeats faster the
    /// nearer they are. People who are no enemies keep a calm pace since round 145, and
    /// things since round 149, the same for all of them, and since round 146 each by
    /// itself (<see cref="PulsePace"/>). A sweep answers a key once; pulses keep saying
    /// who is where while the player walks and fights.
    ///
    /// The kinds and their sounds are the sweep's (<see cref="SweepKind"/>), so a sound
    /// learned there means the same here. Each kind has a switch of its own
    /// (<see cref="SetOn(SweepKind, bool)"/>). By the owner's word of round 143 people
    /// of all three kinds sound once pulses are on, and things are silent until their
    /// kind is switched on.
    ///
    /// Three parts, each with its own tests:
    ///  - which things sound is <see cref="PulseChoice"/>'s: the nearest few within the
    ///    reach of the distance code, each kind keeping a place for its nearest;
    ///  - when each one sounds is <see cref="PulseBeat"/>'s;
    ///  - this class reads the scene for both, places every sound, and asks the director.
    ///
    /// The scene is read in two ways, and neither says a word:
    ///  - A look around, every <see cref="LookEvery"/>: everything that may sound, for
    ///    the choice. Nothing is played from a look.
    ///  - A read of the things whose sound is due in this frame, all in one read: each
    ///    sound is placed from where its thing and the listener are as it plays, and its
    ///    next beat is paced by its kind and that distance. A frame in which nothing is
    ///    due reads nothing.
    /// Between two sounds this class keeps identities, kinds, paces and times, never a
    /// place.
    ///
    /// It is the lowest rank on the mod's one stage (<see cref="SoundRank.Surroundings"/>):
    /// it rests while a sweep plays, whatever guidance does then, and under a warning,
    /// and it comes back by itself. It is the first system that plays more than one
    /// sound at a time, so each sound asks the director for a voice; with none free the
    /// beat passes. It is silent whenever it is not ticked, and told to rest by the
    /// game's side (a screen has the keys, a conversation, the player is down). After a
    /// rest, and after the game stood still for more than <see cref="StoodStillAfter"/>,
    /// every thing starts afresh after its own share of its period, so nothing sounds
    /// all at once.
    ///
    /// On from the start (the owner's word, round 174), and switched on the options screen
    /// only: no key (the owner's word, round 143). The first scene in which it is on opens
    /// the sound output, which loads the sound library; its sounds are made then, away from
    /// the game's thread, and until they are there it is silent.
    ///
    /// What it did and what its two reads of the scene cost goes into the log for each
    /// stretch in which it ran, with how long the stretch was. A stretch ends at a
    /// rest, when the game stood still, and after <see cref="SummaryEvery"/>. How dense
    /// pulses get is for the ear, and whether the reads need a limit is decided with
    /// these numbers, as for the path beacon's reads of its course.
    /// </summary>
    internal sealed class Pulses
    {
        /// <summary>How often the scene is looked at for who sounds. People walk a meter or two in this time.</summary>
        public static readonly TimeSpan LookEvery = TimeSpan.FromMilliseconds(250);

        /// <summary>
        /// A gap between two frames longer than this is a stand-still (a paused game does
        /// not tick): what was known is old, and every thing starts afresh. A frame that
        /// is only late keeps the beats, and each thing sounds once.
        /// </summary>
        public static readonly TimeSpan StoodStillAfter = TimeSpan.FromMilliseconds(250);

        /// <summary>How often the numbers for the log are written while pulses run, counted from the first look they hold.</summary>
        public static readonly TimeSpan SummaryEvery = TimeSpan.FromMinutes(1);

        private readonly CuePlayer _cues;
        private readonly LogService _log;
        private readonly LogOnce _once;
        private readonly IClock _clock;
        private readonly OutputWait _output;
        private readonly CueSupply _supply;
        private readonly SoundDirector _director;
        private readonly Action<bool>? _remember;
        private readonly PulseBeat _beat = new PulseBeat();
        private readonly Func<SweepKind, bool> _isOnFor;
        private readonly Func<string, bool> _soundsAlready;

        // Which sound each kind has, and which kinds are switched on.
        private readonly Dictionary<SweepKind, string> _sounds = new Dictionary<SweepKind, string>();
        private readonly HashSet<SweepKind> _kindsOn = new HashSet<SweepKind>();

        // Scratch for one frame, kept so that a frame takes no memory.
        private readonly List<string> _due = new List<string>();

        // For the log's lines a minute: what sounded, and what the two reads cost.
        private readonly Dictionary<SweepKind, int> _soundsOf = new Dictionary<SweepKind, int>();
        private readonly CostMeter _lookCost = new CostMeter();
        private readonly CostMeter _readCost = new CostMeter();
        private int _beatsPassed;
        private int _mostAtOnce;
        private DateTime? _countingSince;

        private DateTime _nextLook = DateTime.MinValue;
        private DateTime _lastTick;
        private bool _awake;

        /// <param name="ensureSoundOutput">Opens the sound output if it is not open, and calls back with whether it is.</param>
        /// <param name="on">Whether pulses are on from the start: the player's choice of last time.</param>
        /// <param name="remember">Told when pulses switch themselves off: keeps that for the next start.</param>
        /// <param name="runElsewhere">Where the sounds are made. Left out, on a thread of the pool; the tests pass their own.</param>
        public Pulses(
            CuePlayer cues,
            LogService log,
            IClock clock,
            Action<Action<bool>> ensureSoundOutput,
            SoundDirector director,
            bool on = false,
            Action<bool>? remember = null,
            Action<Action>? runElsewhere = null)
        {
            _cues = cues ?? throw new ArgumentNullException(nameof(cues));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _once = new LogOnce(_log);
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _output = new OutputWait(ensureSoundOutput);
            _director = director ?? throw new ArgumentNullException(nameof(director));
            _remember = remember;
            _isOnFor = IsOnFor;
            _soundsAlready = _beat.Sounds;
            foreach (SweepKind kind in SweepKind.All)
            {
                _sounds[kind] = kind.DefaultCue;
                if (StartsOnFor(kind))
                {
                    _kindsOn.Add(kind);
                }
            }

            _supply = new CueSupply(
                cues.Bank,
                log,
                "a pulse",
                "The sounds of pulses could not be made; they stay silent.",
                CuesOfTheKindsThatAreOn(),
                runElsewhere);
            IsOn = on;
        }

        public bool IsOn { get; private set; }

        /// <summary>
        /// The pace of each kind (round 145): whatever is no enemy keeps a calm pace,
        /// and an enemy goes by the distance. Asked at every look and at every
        /// sound, so another pace holds from the next beat of each thing. The options
        /// screen's row for the calm pace sets it (round 146).
        /// </summary>
        public PulsePace Pace { get; set; } = PulsePace.Calm;

        /// <summary>
        /// Whether a kind sounds until the player says otherwise: people do, things do
        /// not (the owner's word, round 143). The options screen's rows start by this.
        /// </summary>
        public static bool StartsOnFor(SweepKind kind) => kind != null && kind.IsPerson;

        /// <summary>
        /// Switches pulses as the options screen does: no words, since the screen says
        /// its row, and the choice is not handed on to be remembered, since the screen's
        /// store has written it already. Set to what it is, nothing happens.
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
                Rest();
                _log.Info("Pulses off (from the options).");
                return;
            }

            _log.Info("Pulses on (from the options).");
            if (_output.IsReady)
            {
                _supply.Prepare();
            }
            else
            {
                EnsureOutput();
            }
        }

        /// <summary>Whether things of this kind sound while pulses are on.</summary>
        public bool IsOnFor(SweepKind kind) => _kindsOn.Contains(kind);

        /// <summary>
        /// Switches one kind. A kind that goes off is silent at once: the switch is
        /// asked at every sound. A kind that comes on is heard from the next look, and
        /// has its sound made then, away from the game's thread; until it is there
        /// pulses are silent.
        /// </summary>
        public void SetOn(SweepKind kind, bool on)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            if (IsOnFor(kind) == on)
            {
                return;
            }

            if (on)
            {
                _kindsOn.Add(kind);
            }
            else
            {
                _kindsOn.Remove(kind);
            }

            _log.Info(on ? $"Pulses for {kind.Words(2)}: on." : $"Pulses for {kind.Words(2)}: off.");
            SupplyTheKindsThatAreOn();
        }

        /// <summary>
        /// Chooses which of the mod's cue sounds a kind's pulse plays: the sound the
        /// player chose for that kind in a sweep. A name that is no cue sound is not
        /// taken up, and the log says so.
        /// </summary>
        public void UseSound(SweepKind kind, string? name)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            string cue = _supply.Known(name, _sounds[kind], kind.Words(2));
            if (cue == _sounds[kind])
            {
                return;
            }

            _sounds[kind] = cue;
            _log.Info($"Pulse sound for {kind.Words(2)}: {cue}.");
            SupplyTheKindsThatAreOn();
        }

        /// <summary>
        /// Opens the sound output for pulses that are on, once. Called where pulses are
        /// first needed, in a scene, so that being on from the settings loads nothing
        /// before that.
        /// </summary>
        public void EnsureOutput()
        {
            if (!IsOn || _output.IsReady)
            {
                return;
            }

            // Asked on every frame while the output opens: the wait passes one asking on.
            _output.Ask(opened =>
            {
                if (opened)
                {
                    if (IsOn)
                    {
                        _supply.Prepare();
                    }
                }
                else if (IsOn)
                {
                    // The reason has been said by whoever opens the output.
                    IsOn = false;
                    Rest();
                    _remember?.Invoke(false);
                    _log.Warn("Pulses off: the sound output did not open.");
                }
            });
        }

        /// <summary>
        /// Nothing is to sound, for a reason this class does not need to know: a screen
        /// has the keys, a conversation, the player is down. Told on every such frame.
        /// When pulses are ticked again they look around afresh.
        /// </summary>
        public void Rest()
        {
            if (!_awake)
            {
                return;
            }

            _awake = false;
            WriteSummary(); // the stretch ends here, and its numbers are written with its own length
            _beat.Forget();
            _nextLook = DateTime.MinValue;
            _once.Forget(); // a read that fails is written once for each stretch between two rests
        }

        /// <summary>One frame of the game with the player in a scene and nothing against a sound.</summary>
        /// <param name="look">Everything around the player that may sound, with the listener, now. Null: the player cannot be read.</param>
        /// <param name="read">The things with these identities, with the listener, now: those that are still there.</param>
        public void Tick(Func<PulseScene?> look, Func<IReadOnlyList<string>, PulseScene?> read)
        {
            if (look == null)
            {
                throw new ArgumentNullException(nameof(look));
            }

            if (read == null)
            {
                throw new ArgumentNullException(nameof(read));
            }

            if (!IsOn || !_output.IsReady)
            {
                return;
            }

            // The lowest rank: while anything above has the stage, pulses rest and read
            // nothing. Rested the way a screen rests them, so they come back afresh.
            if (!_director.MaySound(SoundRank.Surroundings))
            {
                Rest();
                return;
            }

            if (!_supply.IsReady)
            {
                return;
            }

            DateTime now = _clock.UtcNow;
            if (_awake && now - _lastTick > StoodStillAfter)
            {
                // The game stood still. Every beat is behind; played by the beat's own
                // rule they would all come in this one frame. What was counted is of the
                // stretch before it, and is written as that.
                WriteSummary();
                _beat.Forget();
                _nextLook = DateTime.MinValue;
            }

            _awake = true;
            _countingSince ??= now;
            _lastTick = now;
            if (now >= _nextLook)
            {
                _nextLook = now + LookEvery;
                LookAround(now, look);
            }

            // In every frame, not only at a look: a stretch that ends before its first
            // look still had the things of the look before it.
            if (_beat.Count > _mostAtOnce)
            {
                _mostAtOnce = _beat.Count;
            }

            SoundWhatIsDue(now, read);
            if (_countingSince is DateTime since && now - since >= SummaryEvery)
            {
                WriteSummary();
            }
        }

        /// <summary>
        /// What pulses did and what their reads of the scene cost in the stretch that
        /// ends here, into the log, and the counting starts over. Each line says how long
        /// the stretch was, from its first frame to its last, so a line is true whenever
        /// it is written and the sounds of a second can be worked out from it. Pulses
        /// write it themselves: at a rest, in the first frame after the game stood still,
        /// and every <see cref="SummaryEvery"/> while they run. The scene calls it when
        /// it ends. With nothing counted, nothing is written.
        /// </summary>
        public void WriteSummary()
        {
            if (!(_countingSince is DateTime since))
            {
                return;
            }

            _countingSince = null;
            string seconds = (_lastTick - since).TotalSeconds.ToString("F1", CultureInfo.InvariantCulture);
            WriteIfAny(SummaryOfWhatSounded(seconds));
            WriteIfAny(_lookCost.TakeSummary($"Pulse looks at the scene in {seconds} seconds"));
            WriteIfAny(_readCost.TakeSummary($"Pulse reads of the things that are due in {seconds} seconds"));
        }

        private void WriteIfAny(string? line)
        {
            if (line != null)
            {
                _log.Debug(line);
            }
        }

        /// <summary>The frame's sounds: every thing whose beat has come, placed from one read of where they are now.</summary>
        private void SoundWhatIsDue(DateTime now, Func<IReadOnlyList<string>, PulseScene?> read)
        {
            _due.Clear();
            _beat.TakeDue(now, _due);
            if (_due.Count == 0)
            {
                return;
            }

            PulseScene? scene = ReadDue(read);
            foreach (string id in _due)
            {
                if (scene == null || !TryFind(scene, id, out SweepThing thing))
                {
                    _beat.Left(id, now); // it has left, or nothing could be read: out until a look has it again
                    continue;
                }

                Sound(thing, scene.Listener, now);
            }
        }

        /// <summary>
        /// What pulses did in the stretch that ends, for the log: how many sounds of each
        /// kind, how many things at once at the most, and how many beats passed because
        /// no voice was free. Null when nothing sounded and nothing passed. The counting
        /// starts over.
        /// </summary>
        /// <param name="seconds">How long the stretch was, as the line writes it.</param>
        private string? SummaryOfWhatSounded(string seconds)
        {
            int total = 0;
            foreach (KeyValuePair<SweepKind, int> sounds in _soundsOf)
            {
                total += sounds.Value;
            }

            if (total == 0 && _beatsPassed == 0)
            {
                _mostAtOnce = 0;
                return null;
            }

            var line = new StringBuilder("Pulses in ").Append(seconds).Append(" seconds: ");
            line.Append(total).Append(total == 1 ? " sound" : " sounds");
            foreach (SweepKind kind in SweepKind.All)
            {
                if (_soundsOf.TryGetValue(kind, out int sounds) && sounds > 0)
                {
                    line.Append(", ").Append(sounds).Append(' ').Append(kind.Words(sounds));
                }
            }

            line.Append("; at the most ").Append(_mostAtOnce).Append(_mostAtOnce == 1 ? " thing" : " things").Append(" at once; ");
            line.Append(_beatsPassed == 0
                ? "no beat passed for want of a voice."
                : _beatsPassed == 1 ? "1 beat passed for want of a voice." : $"{_beatsPassed} beats passed for want of a voice.");
            _soundsOf.Clear();
            _beatsPassed = 0;
            _mostAtOnce = 0;
            return line.ToString();
        }

        /// <summary>The look: who sounds from now on. Nothing is played from it. What the read costs is measured.</summary>
        private void LookAround(DateTime now, Func<PulseScene?> look)
        {
            PulseScene? scene;
            long started = Stopwatch.GetTimestamp();
            try
            {
                scene = look();
            }
            catch (Exception exception)
            {
                _once.Error("Looking around for pulses failed; nothing sounds.", exception);
                scene = null;
            }

            _lookCost.Add(Stopwatch.GetTimestamp() - started);

            if (scene == null)
            {
                // Nobody sounds. A thing that is back within a moment keeps its beat.
                _beat.See(now, Array.Empty<PulseThing>());
                return;
            }

            _beat.See(now, PulseChoice.Make(scene, _isOnFor, _soundsAlready, _cues.Coding, Pace));
        }

        /// <summary>The things whose sound is due, as they stand now. Null when nothing could be read. What the read costs is measured.</summary>
        private PulseScene? ReadDue(Func<IReadOnlyList<string>, PulseScene?> read)
        {
            long started = Stopwatch.GetTimestamp();
            try
            {
                return read(_due);
            }
            catch (Exception exception)
            {
                _once.Error("Reading things for pulses failed; nothing sounds.", exception);
                return null;
            }
            finally
            {
                _readCost.Add(Stopwatch.GetTimestamp() - started);
            }
        }

        /// <summary>One thing's beat has come: its sound, from where it is now.</summary>
        private void Sound(in SweepThing thing, in ListenerPose listener, DateTime now)
        {
            // The kind is the one the game gives now: a thing may have changed sides
            // since the look.
            if (!IsOnFor(thing.Kind)
                || !ListenerSpace.TryPlace(listener, thing.X, thing.Y, thing.Z, out float right, out float up, out float ahead))
            {
                _beat.Left(thing.Id, now);
                return;
            }

            PlacedCue placed = Placement.Place(right, up, ahead, _cues.Coding);
            if (!placed.IsValid)
            {
                _beat.Left(thing.Id, now);
                return;
            }

            if (!_beat.TakeTurn(thing.Id, thing.Kind, now))
            {
                return; // its kind sounded a moment ago: it stays due and waits its turn
            }

            // Its pace by the kind it is now, and by where it is now.
            double period = Pace.SecondsFor(thing.Kind, placed.PeriodSeconds);
            string cue = _sounds[thing.Kind];
            if (!_director.TakeVoice(SoundRank.Surroundings, TimeSpan.FromMilliseconds(_cues.Cue(cue).Recipe.Milliseconds)))
            {
                _beat.Passed(thing.Id, now, period);
                _beatsPassed++;
                return;
            }

            // A voice that the device does not have free is the device's to report (it
            // logs that once): the thing still had its turn.
            _cues.Play(cue, placed);
            _beat.Sounded(thing.Id, now, period);
            _soundsOf.TryGetValue(thing.Kind, out int sounds);
            _soundsOf[thing.Kind] = sounds + 1;
        }

        private static bool TryFind(PulseScene scene, string id, out SweepThing found)
        {
            IReadOnlyList<SweepThing> things = scene.Things;
            for (int index = 0; index < things.Count; index++)
            {
                if (string.Equals(things[index].Id, id, StringComparison.Ordinal))
                {
                    found = things[index];
                    return true;
                }
            }

            found = default;
            return false;
        }

        /// <summary>The cues of the kinds that are switched on are the ones to have made, and no others.</summary>
        private void SupplyTheKindsThatAreOn()
        {
            _supply.Use(CuesOfTheKindsThatAreOn());
            if (IsOn && _output.IsReady)
            {
                _supply.Prepare();
            }
        }

        private string[] CuesOfTheKindsThatAreOn()
        {
            var cues = new List<string>();
            foreach (SweepKind kind in SweepKind.All)
            {
                if (_kindsOn.Contains(kind) && !cues.Contains(_sounds[kind]))
                {
                    cues.Add(_sounds[kind]);
                }
            }

            return cues.ToArray();
        }
    }
}
