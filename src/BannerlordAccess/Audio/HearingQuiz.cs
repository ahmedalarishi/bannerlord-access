using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The hearing quiz (round 106, step 1c of the sound engine): a screen of the mod at
    /// the main menu that finds out, as numbers, whether the cue sounds tell a listener
    /// where something is.
    ///
    /// The numpad is a compass (the user's go-ahead: 8 ahead, 6 right, 2 behind, 4 left,
    /// the corners between; 5 plays, 0 is for a sound that cannot be placed).
    ///  - Practice: a compass key plays the sound from that direction and names it
    ///    afterwards, so speech never covers the sound.
    ///  - A scored round: every direction a fixed number of times, in an order drawn by
    ///    chance, without a word. 5 plays the sound, a compass key answers it, and the
    ///    answer brings the next sound. At the end the round is held to the plan's two
    ///    marks and said in a few sentences.
    ///  - The log gets the truth and the answer of every sound, and one line for each
    ///    direction with what it was taken for: that is how the answers of a
    ///    round are read.
    ///
    /// It opens at the main menu only: there the keyboard belongs to nobody else. On the
    /// map the arrows steer the party and Space stops time; in a scene the numpad switches
    /// weapons.
    ///
    /// What this first form leaves for later (the plan lists them): height, distance,
    /// the two headphone renderings side by side, a moving task in a scene, and speech
    /// against a crowd of sounds.
    /// </summary>
    internal sealed class HearingQuiz
    {
        public const int DefaultTrialsPerDirection = 5;

        /// <summary>One sound of the quiz is this many pings from the same place.</summary>
        public const int PingsPerSound = 3;

        /// <summary>How far away every sound of the quiz is: the distance the audition files used for directions.</summary>
        internal const float Meters = 5f;

        internal static readonly TimeSpan Apart = TimeSpan.FromMilliseconds(350);
        internal static readonly TimeSpan NextAfter = TimeSpan.FromMilliseconds(700);
        internal static readonly TimeSpan NameAfter = TimeSpan.FromMilliseconds(1200);
        internal static readonly TimeSpan AroundApart = TimeSpan.FromMilliseconds(550);

        private static readonly KeyValuePair<string, Func<CueSpec>>[] Sounds =
        {
            new KeyValuePair<string, Func<CueSpec>>("ping", () => CueSounds.Ping),
            new KeyValuePair<string, Func<CueSpec>>("knock", () => CueSounds.Tock),
            new KeyValuePair<string, Func<CueSpec>>("tick", () => CueSounds.Tick),
        };

        private readonly IAudioDevice _device;
        private readonly IScreenReaderService _speech;
        private readonly LogService _log;
        private readonly IClock _clock;
        private readonly Func<bool> _atMainMenu;
        private readonly Action<Action<bool>> _ensureSoundOutput;
        private readonly Action<HearingQuiz> _show;
        private readonly Action<HearingQuiz> _hide;
        private readonly CueCoding _coding;
        private readonly Random _seeds;
        private int _rounds;
        private readonly Dictionary<string, CueVersions> _cues = new Dictionary<string, CueVersions>();
        private readonly Dictionary<short[], int> _buffers = new Dictionary<short[], int>();
        private readonly List<(DateTime At, Action Run)> _due = new List<(DateTime, Action)>();
        private readonly List<QuizAnswer> _answers = new List<QuizAnswer>();
        private readonly List<(DateTime At, Action Run)> _unattendedSteps = new List<(DateTime, Action)>();
        private bool _unattended;

        private bool _open;
        private bool _waitingForOutput;
        private int _sound;
        private List<int>? _round;
        private int _roundIndex;
        private bool _currentPlayed;
        private DateTime _currentPlayedAt;
        private int _currentReplays;
        private string? _lastResult;

        /// <param name="atMainMenu">Whether the game shows its main menu right now.</param>
        /// <param name="ensureSoundOutput">Opens the sound output if it is not open, and calls back with whether it is.</param>
        /// <param name="show">Puts the quiz on the screen stack.</param>
        /// <param name="hide">Takes it off again.</param>
        /// <param name="seed">What the order of a round is drawn from. Left out, the clock decides.</param>
        public HearingQuiz(
            IAudioDevice device,
            IScreenReaderService speech,
            LogService log,
            IClock clock,
            Func<bool> atMainMenu,
            Action<Action<bool>> ensureSoundOutput,
            Action<HearingQuiz> show,
            Action<HearingQuiz> hide,
            int? seed = null,
            CueCoding? coding = null)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _log = log ?? throw new ArgumentNullException(nameof(log));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _atMainMenu = atMainMenu ?? throw new ArgumentNullException(nameof(atMainMenu));
            _ensureSoundOutput = ensureSoundOutput ?? throw new ArgumentNullException(nameof(ensureSoundOutput));
            _show = show ?? throw new ArgumentNullException(nameof(show));
            _hide = hide ?? throw new ArgumentNullException(nameof(hide));
            _coding = coding ?? new CueCoding();
            _seeds = new Random(seed ?? unchecked((int)clock.UtcNow.Ticks));
        }

        /// <summary>How often each direction comes in a scored round.</summary>
        public int TrialsPerDirection { get; set; } = DefaultTrialsPerDirection;

        public bool IsOpen => _open;

        public bool RoundUnderWay => _round != null;

        /// <summary>What the screen says under its name when it opens.</summary>
        public string Hint =>
            "The numpad is a compass: 8 ahead, 6 right, 2 behind, 4 left, the corners between. NumLock on. "
            + "Press a compass key to hear that direction. Down for the rows. Escape closes.";

        private string SoundName => Sounds[_sound].Key;

        private int RoundLength => QuizCompass.Directions * Math.Max(1, TrialsPerDirection);

        /// <summary>The screen's registration: a list of rows under the name "Hearing quiz".</summary>
        public static ScreenDescriptor CreateDescriptor()
        {
            return new ScreenDescriptor("Hearing quiz")
            {
                CustomListSource = (viewModel, log) => (viewModel as HearingQuiz)?.CreateSource(),
                DynamicAttachHint = (viewModel, log) => (viewModel as HearingQuiz)?.Hint,
            };
        }

        /// <summary>The quiz's key: opens it at the main menu, closes it when it is open.</summary>
        public void Toggle()
        {
            if (_open)
            {
                Close();
                return;
            }

            if (_waitingForOutput)
            {
                _speech.Announce("The sound output is still opening.", AnnouncementPriority.Interrupt);
                return;
            }

            if (!_atMainMenu())
            {
                _speech.Announce("The hearing quiz opens at the main menu.", AnnouncementPriority.Interrupt);
                return;
            }

            _waitingForOutput = true;
            _ensureSoundOutput(opened =>
            {
                _waitingForOutput = false;
                if (opened)
                {
                    Open();
                }
            });
        }

        /// <summary>
        /// The quiz without keys, for the smoke start: opens, plays a sound on the right
        /// and one on the left, says so in the log, and closes. It proves in the real game
        /// what the offline tests cannot: that the screen attaches, that the sound output
        /// is handed over, and that the cue sounds are made and played there.
        /// </summary>
        public void RunUnattended()
        {
            if (_open || _waitingForOutput)
            {
                return;
            }

            _unattended = true;
            Toggle();
            if (!_open && !_waitingForOutput)
            {
                _unattended = false; // it did not open: away from the main menu
            }
        }

        public void Close()
        {
            if (!_open)
            {
                return;
            }

            if (_round != null)
            {
                _log.Info($"Hearing quiz closed in the middle of a round, after {_answers.Count} of {_round.Count} sounds. The round is dropped.");
            }

            _round = null;
            _due.Clear();
            _unattendedSteps.Clear();
            _unattended = false;
            _speech.Announce("Hearing quiz closed.", AnnouncementPriority.Interrupt);

            // Taken off the stack while it still counts as open: a screen that is released
            // lets the one underneath say its name again; one that merely stops being
            // alive is swept away without a word.
            _hide(this);
            _open = false;
        }

        /// <summary>A numpad digit was pressed while the quiz is open.</summary>
        public void PressNumpad(int digit)
        {
            if (!_open)
            {
                return;
            }

            if (_round != null)
            {
                AnswerOrPlay(digit);
                return;
            }

            int? direction = QuizCompass.FromNumpad(digit);
            if (direction != null)
            {
                _due.Clear();
                PlaySound(direction.Value, _clock.UtcNow);
                string name = QuizCompass.Name(direction.Value);
                Later(NameAfter, () => _speech.Announce(char.ToUpperInvariant(name[0]) + name.Substring(1) + ".", AnnouncementPriority.Normal));
            }
            else if (digit == 5)
            {
                _due.Clear();
                DateTime start = _clock.UtcNow;
                for (int around = 0; around < QuizCompass.Directions; around++)
                {
                    int there = around;
                    At(start + TimeSpan.FromTicks(AroundApart.Ticks * around), () => PlayPing(there));
                }

                At(start + TimeSpan.FromTicks(AroundApart.Ticks * QuizCompass.Directions) + NextAfter,
                    () => _speech.Announce("Once around, from ahead to the right.", AnnouncementPriority.Normal));
            }
            else if (digit == 0)
            {
                _speech.Announce("Zero is for a sound you cannot place. It counts in the scored round.", AnnouncementPriority.Interrupt);
            }
        }

        /// <summary>Starts a scored round and says what to do. The first sound waits for the 5 key, so these words cannot cover it.</summary>
        public string StartRound()
        {
            _due.Clear();
            _answers.Clear();
            _round = new List<int>();
            for (int repeat = 0; repeat < Math.Max(1, TrialsPerDirection); repeat++)
            {
                _round.AddRange(Enumerable.Range(0, QuizCompass.Directions));
            }

            // Drawn by chance, and never in the compass's own order: a listener must not be
            // able to count along. Each round has a seed of its own, written to the log, so
            // that its order can be found again.
            int seed = _seeds.Next();
            var random = new Random(seed);
            _rounds++;
            do
            {
                for (int i = _round.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (_round[i], _round[j]) = (_round[j], _round[i]);
                }
            }
            while (_round.Take(QuizCompass.Directions).SequenceEqual(Enumerable.Range(0, QuizCompass.Directions)));

            _roundIndex = 0;
            _currentPlayed = false;
            _currentReplays = 0;
            _log.Info($"Hearing quiz round {_rounds} started: sound {SoundName}, {_round.Count} sounds, seed {seed}.");
            return $"Scored round: {_round.Count} sounds, no words. Press 5 for the first sound. "
                + "Answer with a compass key. 5 plays a sound again, 0 if you cannot place it.";
        }

        /// <summary>Every frame of the game: whatever is due now.</summary>
        public void Tick()
        {
            // The quiz holds the keys only where they belong to nobody else. If the main
            // menu goes away under it (a campaign started with the mouse), it goes too.
            if (_open && !_atMainMenu())
            {
                _log.Info("Hearing quiz closed: the game left the main menu.");
                Close();
                return;
            }

            DateTime now = _clock.UtcNow;
            for (int i = 0; i < _unattendedSteps.Count;)
            {
                if (_unattendedSteps[i].At <= now)
                {
                    Action step = _unattendedSteps[i].Run;
                    _unattendedSteps.RemoveAt(i);
                    step();
                }
                else
                {
                    i++;
                }
            }

            if (_due.Count == 0)
            {
                return;
            }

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

        /// <summary>The screen's rows, read afresh on every access.</summary>
        public ListSource CreateSource() => PanelRow.ToSource(BuildRows);

        private List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>
            {
                new PanelRow(
                    () => "Sound: " + SoundName,
                    adjust: ChangeSound,
                    refusal: () => "Left and Right change the sound."),
                new PanelRow(
                    () => "Practice: press a compass key on the numpad to hear that direction. 5 plays once around you.",
                    activate: () => PressNumpad(5)),
                new PanelRow(
                    () => _round != null
                        ? $"Scored round under way: sound {Math.Min(_roundIndex + 1, _round.Count)} of {_round.Count}. 5 plays it, a compass key answers, 0 if you cannot place it."
                        : $"Start the scored round: {RoundLength} sounds, no words",
                    activateForResult: () => _round != null ? "The round is under way. Press 5 for the sound." : StartRound()),
            };

            if (_lastResult != null)
            {
                string result = _lastResult;
                rows.Add(new PanelRow(() => result, refusal: () => "No action here."));
            }

            rows.Add(new PanelRow(() => "Close the quiz", activate: Close));
            return rows;
        }

        private string? ChangeSound(int direction)
        {
            if (_round != null)
            {
                return "Finish the round first, or close the quiz.";
            }

            _sound = ((_sound + Math.Sign(direction)) % Sounds.Length + Sounds.Length) % Sounds.Length;
            _due.Clear();
            PlayPing(0);
            return "Sound: " + SoundName;
        }

        private void Open()
        {
            _open = true;
            _round = null;
            _due.Clear();
            _log.Info("Hearing quiz opened.");
            _show(this);
            if (_unattended)
            {
                DateTime start = _clock.UtcNow;
                _unattendedSteps.Add((start + TimeSpan.FromSeconds(2), () => PressNumpad(6)));
                _unattendedSteps.Add((start + TimeSpan.FromSeconds(4.5), () => PressNumpad(4)));
                _unattendedSteps.Add((start + TimeSpan.FromSeconds(7), () =>
                {
                    _log.Info("Hearing quiz check played: right, then left.");
                    Close();
                }));
            }
        }

        private void AnswerOrPlay(int digit)
        {
            List<int> round = _round!;
            int truth = round[_roundIndex];
            if (digit == 5)
            {
                if (_currentPlayed)
                {
                    _currentReplays++;
                }
                else
                {
                    _currentPlayed = true;
                    _currentPlayedAt = _clock.UtcNow;
                }

                _due.Clear();
                PlaySound(truth, _clock.UtcNow);
                return;
            }

            int? direction = QuizCompass.FromNumpad(digit);
            if (direction == null && digit != 0)
            {
                return;
            }

            if (!_currentPlayed)
            {
                _speech.Announce("Press 5 for the sound first.", AnnouncementPriority.Interrupt);
                return;
            }

            int answer = direction ?? QuizCompass.CannotTell;
            double seconds = (_clock.UtcNow - _currentPlayedAt).TotalSeconds;
            _answers.Add(new QuizAnswer(truth, answer, seconds, _currentReplays));
            string replays = _currentReplays == 1 ? "1 replay" : _currentReplays + " replays";
            _log.Debug(
                $"Hearing quiz: sound {_roundIndex + 1} of {round.Count} from {QuizCompass.Name(truth)}; "
                + (answer == QuizCompass.CannotTell ? "could not tell" : "answered " + QuizCompass.Name(answer))
                + $" after {seconds:F1} s, {replays}.");

            _due.Clear();
            _roundIndex++;
            if (_roundIndex >= round.Count)
            {
                Finish();
                return;
            }

            // The answer brings the next sound, without a word.
            int next = round[_roundIndex];
            _currentReplays = 0;
            _currentPlayed = true;
            _currentPlayedAt = _clock.UtcNow + NextAfter;
            PlaySound(next, _currentPlayedAt);
        }

        private void Finish()
        {
            QuizResult result = QuizResult.From(_answers);
            string summary = result.Summary();
            _round = null;
            _lastResult = $"Last round, {SoundName}: {summary}";
            _log.Info($"Hearing quiz round {_rounds} done (sound {SoundName}): {summary} Median answer time {result.MedianSeconds:F1} s.");
            foreach (string line in result.TableLines())
            {
                _log.Info("Hearing quiz table: " + line);
            }

            _speech.Announce("Round done. " + summary, AnnouncementPriority.High);
        }

        /// <summary>One sound of the quiz: its pings from one direction, the first at <paramref name="start"/>.</summary>
        private void PlaySound(int direction, DateTime start)
        {
            for (int ping = 0; ping < PingsPerSound; ping++)
            {
                At(start + TimeSpan.FromTicks(Apart.Ticks * ping), () => PlayPing(direction));
            }
        }

        private void PlayPing(int direction)
        {
            double radians = QuizCompass.Degrees(direction) * Math.PI / 180.0;
            PlacedCue placed = Placement.Place((float)(Math.Sin(radians) * Meters), 0f, (float)(Math.Cos(radians) * Meters), _coding);
            short[] samples = Cue().Samples(placed.Glide, placed.Darkness, placed.Lowering);
            if (!_buffers.TryGetValue(samples, out int buffer))
            {
                buffer = _device.CreateBuffer(samples, CueSynth.SampleRate);
                _buffers[samples] = buffer;
            }

            _device.Play(buffer, placed.Sound);
        }

        private CueVersions Cue()
        {
            if (!_cues.TryGetValue(SoundName, out CueVersions? cue))
            {
                cue = CueVersions.Build(SoundName, Sounds[_sound].Value(), _coding);
                _cues[SoundName] = cue;
            }

            return cue;
        }

        private void Later(TimeSpan after, Action run) => At(_clock.UtcNow + after, run);

        /// <summary>Runs something at a time: at once when that is now, else on the tick that reaches it.</summary>
        private void At(DateTime when, Action run)
        {
            if (when <= _clock.UtcNow)
            {
                run();
            }
            else
            {
                _due.Add((when, run));
            }
        }
    }
}
