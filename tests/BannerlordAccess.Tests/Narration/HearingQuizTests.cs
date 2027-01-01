using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Audio;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The hearing quiz (round 106, step 1c of the sound engine; the user's go-ahead, with
    /// the numpad as a compass and 0 for a sound that cannot be placed). A screen of the
    /// mod at the main menu: practice by pressing a compass key and hearing that
    /// direction, then a scored round without words, answered with the same keys. The
    /// mod writes the truth and the answers into its log.
    /// </summary>
    public class HearingQuizTests
    {
        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();
        private readonly List<string> _shown = new List<string>();
        private bool _atMainMenu = true;
        private readonly FakeSoundOutput _output;

        public HearingQuizTests()
        {
            _output = new FakeSoundOutput(_device);
        }

        private HearingQuiz Create(int trialsPerDirection = 1)
        {
            var quiz = new HearingQuiz(
                _device,
                _speech,
                new LogService(_logSink),
                _clock,
                () => _atMainMenu,
                _output.EnsureOpen,
                shown => _shown.Add("shown"),
                hidden => _shown.Add("hidden"),
                seed: 7,
                cues: new CuePlayer(_device, SharedCues.Bank))
            {
                TrialsPerDirection = trialsPerDirection,
            };
            return quiz;
        }

        private string LastSpoken => _speech.Announced.Last().Text;

        /// <summary>Lets the quiz's clock run, a twentieth of a second at a time, as the game's frames would.</summary>
        private void Run(HearingQuiz quiz, double seconds)
        {
            for (double t = 0; t < seconds; t += 0.05)
            {
                _clock.Advance(TimeSpan.FromMilliseconds(50));
                quiz.Tick();
            }
        }

        /// <summary>Where the last sounds came from, as compass directions (0 ahead, clockwise), one for each ping.</summary>
        private List<int> DirectionsPlayed(int skip = 0)
        {
            return _device.Played.Skip(skip)
                .Select(played => (int)Math.Round(((Math.Atan2(played.Right, played.Ahead) * 180 / Math.PI) + 360) % 360 / 45.0) % 8)
                .ToList();
        }

        /// <summary>
        /// The player's own key, later, opens a quiz that waits for their keys: it plays
        /// nothing by itself and does not close by itself.
        /// </summary>
        private void AssertTheNextQuizIsAnOrdinaryOne(HearingQuiz quiz)
        {
            quiz.Toggle();
            Run(quiz, 10.0);

            Assert.True(quiz.IsOpen);
            Assert.Empty(_device.Played);
            Assert.DoesNotContain(_logSink.Entries, entry => entry.Message == "Hearing quiz check played: right, then left.");
        }

        [Fact]
        public void AwayFromTheMainMenuItDoesNotOpen()
        {
            _atMainMenu = false;
            HearingQuiz quiz = Create();

            quiz.Toggle();

            Assert.False(quiz.IsOpen);
            Assert.Equal("The hearing quiz opens at the main menu.", LastSpoken);
            Assert.Empty(_shown);
            Assert.Equal(0, _device.OpenCalls);
        }

        [Fact]
        public void AtTheMainMenuItOpensOnceTheSoundOutputIsThere_AndTheSameKeyClosesIt()
        {
            _output.StillOpening = true; // the output takes its time
            HearingQuiz quiz = Create();

            quiz.Toggle();
            Assert.False(quiz.IsOpen);
            Assert.Empty(_shown);

            quiz.Toggle(); // pressed again while the output is still opening
            Assert.Equal("The sound output is still opening.", LastSpoken);

            _output.Ends(opened: true);
            Assert.True(quiz.IsOpen);
            Assert.Equal(new[] { "shown" }, _shown);

            quiz.Toggle();
            Assert.False(quiz.IsOpen);
            Assert.Equal("Hearing quiz closed.", LastSpoken);
            Assert.Equal(new[] { "shown", "hidden" }, _shown);
        }

        [Fact]
        public void ASoundOutputThatDoesNotOpenLeavesTheQuizClosed()
        {
            _output.StillOpening = true;
            HearingQuiz quiz = Create();

            quiz.Toggle();
            _output.Ends(opened: false);

            Assert.False(quiz.IsOpen);
            Assert.Empty(_shown);

            // And the key works again afterwards.
            _output.StillOpening = false;
            quiz.Toggle();
            Assert.True(quiz.IsOpen);
        }

        [Fact]
        public void WhenAskingForTheSoundOutputThrows_TheQuizIsNotLeftWaiting_AndTheKeyWorksAgain()
        {
            _output.ThrowOnAsking = new InvalidOperationException("no thread for the opening");
            HearingQuiz quiz = Create();

            Assert.Throws<InvalidOperationException>(() => quiz.Toggle());
            Assert.False(quiz.IsOpen);
            Assert.Empty(_shown);

            _output.ThrowOnAsking = null;
            quiz.Toggle();

            Assert.True(quiz.IsOpen);
            Assert.DoesNotContain(_speech.Announced, line => line.Text == "The sound output is still opening.");
        }

        [Theory]
        [InlineData(8, 0f, 1f, "Ahead.")]
        [InlineData(6, 1f, 0f, "Right.")]
        [InlineData(2, 0f, -1f, "Behind.")]
        [InlineData(4, -1f, 0f, "Left.")]
        [InlineData(9, 0.7071f, 0.7071f, "Ahead and to the right.")]
        [InlineData(1, -0.7071f, -0.7071f, "Behind and to the left.")]
        public void InPracticeACompassKeyPlaysThatDirection_AndNamesItAfterwards(int digit, float right, float ahead, string name)
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();
            int spokenBefore = _speech.Announced.Count;

            quiz.PressNumpad(digit);
            Run(quiz, 2.0);

            // Three pings from the same place, on the unit circle around the listener.
            Assert.Equal(HearingQuiz.PingsPerSound, _device.Played.Count);
            foreach (var played in _device.Played)
            {
                Assert.Equal(right, played.Right, 3);
                Assert.Equal(ahead, played.Ahead, 3);
                Assert.Equal(0f, played.Up, 3);
            }

            // The name comes after the sound, so that speech does not cover it.
            Assert.Equal(spokenBefore + 1, _speech.Announced.Count);
            Assert.Equal(name, LastSpoken);
        }

        [Fact]
        public void InPracticeFivePlaysOnceAround_AndZeroSaysWhatItIsFor()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();

            quiz.PressNumpad(5);
            Run(quiz, 6.0);

            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }, DirectionsPlayed().ToArray());
            Assert.Equal("Once around, from ahead to the right.", LastSpoken);

            quiz.PressNumpad(0);
            Assert.Equal("Zero is for a sound you cannot place. It counts in the scored round.", LastSpoken);
        }

        [Fact]
        public void AScoredRoundPlaysNothingUntilFive_ThenEachAnswerBringsTheNextSound()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();

            string instruction = quiz.StartRound();
            Assert.Equal(
                "Scored round: 8 sounds, no words. Press 5 for the first sound. Answer with a compass key. 5 plays a sound again, 0 if you cannot place it.",
                instruction);
            Assert.True(quiz.RoundUnderWay);
            Run(quiz, 2.0);
            Assert.Empty(_device.Played);

            // An answer before the sound was played is no answer.
            quiz.PressNumpad(8);
            Assert.Equal("Press 5 for the sound first.", LastSpoken);

            quiz.PressNumpad(5);
            Run(quiz, 1.5);
            Assert.Equal(HearingQuiz.PingsPerSound, _device.Played.Count);

            // Every direction comes once, in an order that is not the compass's own.
            var truths = new List<int>();
            for (int sound = 0; sound < 8; sound++)
            {
                int truth = DirectionsPlayed(sound * HearingQuiz.PingsPerSound).First();
                truths.Add(truth);
                int spokenBefore = _speech.Announced.Count;
                quiz.PressNumpad(NumpadFor(truth));
                if (sound < 7)
                {
                    Assert.Equal(spokenBefore, _speech.Announced.Count); // no words in a scored round
                }

                Run(quiz, 2.0);
            }

            Assert.Equal(Enumerable.Range(0, 8), truths.OrderBy(truth => truth));
            Assert.NotEqual(Enumerable.Range(0, 8), truths);
            Assert.False(quiz.RoundUnderWay);
            Assert.Equal(8 * HearingQuiz.PingsPerSound, _device.Played.Count);
            Assert.Equal("Round done. 8 of 8 right. Ahead and behind never mixed up. Both marks met.", LastSpoken);
        }

        [Fact]
        public void ARoundCountsReplaysWrongAnswersAndSoundsThatCouldNotBePlaced_AndWritesThemToTheLog()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();
            quiz.StartRound();
            quiz.PressNumpad(5);
            Run(quiz, 1.5);

            for (int sound = 0; sound < 8; sound++)
            {
                int truth = DirectionsPlayed(_device.Played.Count - HearingQuiz.PingsPerSound).First();
                if (sound == 0)
                {
                    quiz.PressNumpad(5); // once more, please
                    Run(quiz, 1.5);
                    quiz.PressNumpad(0); // and still no idea
                }
                else if (sound == 1)
                {
                    quiz.PressNumpad(NumpadFor((truth + 1) % 8)); // a step off
                }
                else
                {
                    quiz.PressNumpad(NumpadFor(truth));
                }

                Run(quiz, 2.0);
            }

            Assert.StartsWith("Round done. 6 of 8 right, 7 within one step.", LastSpoken);
            Assert.Contains("Could not tell: 1.", LastSpoken);

            List<string> log = _logSink.Entries.Select(entry => entry.Message).ToList();
            Assert.Contains(log, line => line.StartsWith("Hearing quiz round 1 done (sound ping): 6 of 8 right, 7 within one step.", StringComparison.Ordinal));
            Assert.Contains(log, line => line.Contains("could not tell after") && line.Contains("1 replay"));
            Assert.Equal(8, log.Count(line => line.StartsWith("Hearing quiz table: ", StringComparison.Ordinal)));
        }

        [Fact]
        public void TheSoundRowChoosesAmongTheCueSounds_AndPlaysTheChoice()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();
            ListSource rows = quiz.CreateSource();

            Assert.Equal("Sound: ping", rows.TextAt(0));
            Assert.Equal("Sound: knock", rows.AdjustAt!(0, 1));
            Assert.Equal("Sound: tick", rows.AdjustAt!(0, 1));
            Assert.Equal("Sound: ping", rows.AdjustAt!(0, 1));
            Assert.Equal("Sound: tick", rows.AdjustAt!(0, -1));
            Assert.Equal("Sound: tick", quiz.CreateSource().TextAt(0));
            Assert.Equal(4, _device.Played.Count); // each choice is heard once, ahead

            // The tick's samples are not the ping's.
            Assert.True(_device.Buffers.Count >= 2);
        }

        [Fact]
        public void EveryRoundHasASeedOfItsOwnInTheLog_SoItsOrderCanBeFoundAgain()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();

            quiz.StartRound();
            quiz.Close();
            quiz.Toggle();
            quiz.StartRound();

            List<string> starts = _logSink.Entries
                .Select(entry => entry.Message)
                .Where(line => line.StartsWith("Hearing quiz round ", StringComparison.Ordinal) && line.Contains(" started: "))
                .ToList();
            Assert.Equal(2, starts.Count);
            Assert.StartsWith("Hearing quiz round 1 started: sound ping, 8 sounds, seed ", starts[0]);
            Assert.StartsWith("Hearing quiz round 2 started: sound ping, 8 sounds, seed ", starts[1]);
            Assert.NotEqual(starts[0].Substring(starts[0].IndexOf("seed ", StringComparison.Ordinal)), starts[1].Substring(starts[1].IndexOf("seed ", StringComparison.Ordinal)));
        }

        [Fact]
        public void SpaceOnTheSoundRowSaysHowToChangeIt()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();

            Assert.Equal("Left and Right change the sound.", quiz.CreateSource().ActivationRefusalAt!(0));
        }

        [Fact]
        public void TheSoundCannotBeChangedInTheMiddleOfARound()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();
            quiz.StartRound();

            Assert.Equal("Finish the round first, or close the quiz.", quiz.CreateSource().AdjustAt!(0, 1));
        }

        [Fact]
        public void TheRowsAreTheSoundThePracticeTheRoundAndClose_AndARoundLeavesItsResult()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();
            ListSource rows = quiz.CreateSource();

            Assert.Equal(4, rows.Count());
            Assert.Equal("Sound: ping", rows.TextAt(0));
            Assert.StartsWith("Practice: press a compass key", rows.TextAt(1));
            Assert.Equal("Start the scored round: 8 sounds, no words", rows.TextAt(2));
            Assert.Equal("Close the quiz", rows.TextAt(3));

            // The round row starts the round and says what to do.
            Assert.StartsWith("Scored round: 8 sounds", new ListNavigator(rows).Activate(2).Announcement);
            Assert.StartsWith("Scored round under way: sound 1 of 8.", quiz.CreateSource().TextAt(2));

            quiz.PressNumpad(5);
            Run(quiz, 1.5);
            for (int sound = 0; sound < 8; sound++)
            {
                quiz.PressNumpad(NumpadFor(DirectionsPlayed(_device.Played.Count - HearingQuiz.PingsPerSound).First()));
                Run(quiz, 2.0);
            }

            rows = quiz.CreateSource();
            Assert.Equal(5, rows.Count());
            Assert.Equal("Last round, ping: 8 of 8 right. Ahead and behind never mixed up. Both marks met.", rows.TextAt(3));
            Assert.Equal("Close the quiz", rows.TextAt(4));

            // The close row closes.
            new ListNavigator(rows).Activate(4);
            Assert.False(quiz.IsOpen);
        }

        [Fact]
        public void ClosingInTheMiddleOfARoundDropsIt_AndStopsWhatWasStillToPlay()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();
            quiz.StartRound();
            quiz.PressNumpad(5);
            Run(quiz, 0.1);
            int played = _device.Played.Count;

            quiz.Close();
            Run(quiz, 3.0);

            Assert.Equal(played, _device.Played.Count);
            Assert.False(quiz.RoundUnderWay);
            Assert.Contains(_logSink.Entries, entry => entry.Message.StartsWith("Hearing quiz closed in the middle of a round", StringComparison.Ordinal));

            // Keys do nothing on a closed quiz.
            quiz.PressNumpad(8);
            Run(quiz, 2.0);
            Assert.Equal(played, _device.Played.Count);
        }

        [Fact]
        public void LeavingTheMainMenuClosesIt_SoItNeverHoldsTheKeysOfAGame()
        {
            HearingQuiz quiz = Create();
            quiz.Toggle();
            Assert.True(quiz.IsOpen);

            _atMainMenu = false; // a campaign was started with the mouse
            quiz.Tick();

            Assert.False(quiz.IsOpen);
            Assert.Equal(new[] { "shown", "hidden" }, _shown);
        }

        [Fact]
        public void WithoutKeys_ItOpensPlaysRightThenLeftAndCloses_ForTheSmokeStart()
        {
            HearingQuiz quiz = Create();

            quiz.RunUnattended();
            Assert.True(quiz.IsOpen);
            Run(quiz, 10.0);

            Assert.False(quiz.IsOpen);
            Assert.Equal(2 * HearingQuiz.PingsPerSound, _device.Played.Count);
            Assert.All(_device.Played.Take(HearingQuiz.PingsPerSound), played => Assert.True(played.Right > 0.9f));
            Assert.All(_device.Played.Skip(HearingQuiz.PingsPerSound), played => Assert.True(played.Right < -0.9f));
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Hearing quiz check played: right, then left.");
            Assert.Equal(new[] { "shown", "hidden" }, _shown);

            // Afterwards the quiz is an ordinary quiz again.
            quiz.Toggle();
            Run(quiz, 10.0);
            Assert.True(quiz.IsOpen);
        }

        [Fact]
        public void WithoutKeys_WhileTheSoundOutputIsStillOpening_ItWaits_ThenPlaysAndCloses()
        {
            // The smoke start asks for the quiz before anything has opened the sound output.
            _output.StillOpening = true;
            HearingQuiz quiz = Create();

            quiz.RunUnattended();
            quiz.RunUnattended(); // asked for again meanwhile: nothing happens, and nothing is said
            Assert.False(quiz.IsOpen);
            Assert.Empty(_speech.Announced);
            Assert.Equal(1, _output.Asked);

            _output.Ends(opened: true);
            Assert.True(quiz.IsOpen);
            Run(quiz, 10.0);

            Assert.False(quiz.IsOpen);
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Hearing quiz check played: right, then left.");
        }

        [Fact]
        public void WithoutKeys_AskedForAgainWhileItIsOpen_ItGoesOnAsItWas()
        {
            HearingQuiz quiz = Create();
            quiz.RunUnattended();
            Run(quiz, 3.0); // the sound on the right has played

            quiz.RunUnattended();

            Assert.True(quiz.IsOpen); // its key would have closed it
            Run(quiz, 10.0);
            Assert.False(quiz.IsOpen);
            Assert.Equal(2 * HearingQuiz.PingsPerSound, _device.Played.Count);
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Hearing quiz check played: right, then left.");
        }

        [Fact]
        public void WithoutKeys_AwayFromTheMainMenu_ItDoesNotOpen_AndTheNextQuizIsAnOrdinaryOne()
        {
            _atMainMenu = false;
            HearingQuiz quiz = Create();
            quiz.RunUnattended();
            Assert.False(quiz.IsOpen);

            _atMainMenu = true;
            AssertTheNextQuizIsAnOrdinaryOne(quiz);
        }

        [Fact]
        public void WithoutKeys_WhenTheSoundOutputDoesNotOpen_TheNextQuizIsAnOrdinaryOne()
        {
            _output.StillOpening = true;
            HearingQuiz quiz = Create();
            quiz.RunUnattended();
            _output.Ends(opened: false);
            Assert.False(quiz.IsOpen);

            _output.StillOpening = false;
            AssertTheNextQuizIsAnOrdinaryOne(quiz);
        }

        [Fact]
        public void WithoutKeys_WhenAskingForTheSoundOutputThrows_TheNextQuizIsAnOrdinaryOne()
        {
            _output.ThrowOnAsking = new InvalidOperationException("no thread for the opening");
            HearingQuiz quiz = Create();
            Assert.Throws<InvalidOperationException>(() => quiz.RunUnattended());

            _output.ThrowOnAsking = null;
            AssertTheNextQuizIsAnOrdinaryOne(quiz);
        }

        [Fact]
        public void EveryDirectionComesAsOftenAsTheRoundSays()
        {
            HearingQuiz quiz = Create(trialsPerDirection: HearingQuiz.DefaultTrialsPerDirection);
            quiz.Toggle();
            Assert.StartsWith("Scored round: 40 sounds", quiz.StartRound());
            quiz.PressNumpad(5);
            Run(quiz, 1.5);

            var truths = new List<int>();
            for (int sound = 0; sound < 40; sound++)
            {
                int truth = DirectionsPlayed(_device.Played.Count - HearingQuiz.PingsPerSound).First();
                truths.Add(truth);
                quiz.PressNumpad(NumpadFor(truth));
                Run(quiz, 2.0);
            }

            foreach (int direction in Enumerable.Range(0, 8))
            {
                Assert.Equal(5, truths.Count(truth => truth == direction));
            }

            Assert.StartsWith("Round done. 40 of 40 right.", LastSpoken);
        }

        [Fact]
        public void ThroughTheRealCoordinatorTheQuizIsAScreenWithRows()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(HearingQuiz).FullName!, HearingQuiz.CreateDescriptor());
            var coordinatorSpeech = new FakeScreenReader();
            var coordinator = new NarrationCoordinator(coordinatorSpeech, registry, new LogService(_logSink));
            HearingQuiz? quiz = null;
            quiz = new HearingQuiz(
                _device, _speech, new LogService(_logSink), _clock, () => true,
                whenEnded => whenEnded(true),
                shown => coordinator.OnMovieLoaded("HearingQuiz", shown, () => true, () => shown.IsOpen),
                hidden => coordinator.OnMovieReleased(hidden),
                seed: 7,
                coding: new CueCoding { PitchSteps = 1 }); // no cues are handed in, so the quiz makes its own by this coding

            quiz.Toggle();
            Assert.Equal(
                "Hearing quiz. The numpad is a compass: 8 ahead, 6 right, 2 behind, 4 left, the corners between. NumLock on. "
                + "Press a compass key to hear that direction. Down for the rows. Escape closes.",
                coordinatorSpeech.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Sound: ping, 1 of 4", coordinatorSpeech.Announced.Last().Text);
            coordinator.AdjustCurrent(1);
            Assert.Equal("Sound: knock", coordinatorSpeech.Announced.Last().Text);

            // Closing takes the screen off the stack as a release, while it is still
            // alive: that is what lets the screen underneath say its name again.
            quiz.Close();
            Assert.False(coordinator.HasFocusedNavigation);
            Assert.DoesNotContain(_logSink.Entries, entry => entry.Message.Contains("without release"));
        }

        private static int NumpadFor(int direction)
        {
            return new[] { 8, 9, 6, 3, 2, 1, 4, 7 }[direction];
        }
    }
}
