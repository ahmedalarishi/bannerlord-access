using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The sweep (round 111, step 3 of the sound engine: "what is around you"): on a key,
    /// the things of one kind are played one at a time, each from where it is, first
    /// what is ahead and beside the listener from left to right, then after a pause what
    /// is behind. One spoken line follows the sounds. While it plays, the stage is its
    /// own: standing guidance (the path beacon) rests.
    ///
    /// The order is planned once, as the sweep begins. Where a thing is, is read again at
    /// the moment its sound plays, with the listener as they stand then.
    /// </summary>
    public class SurroundSweepTests
    {
        private const double FrameSeconds = 1.0 / 60;

        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();
        private readonly SoundDirector _director;
        private readonly List<DateTime> _playedAt = new List<DateTime>();
        private readonly List<string> _order = new List<string>();
        private readonly Dictionary<string, SweepThing> _things = new Dictionary<string, SweepThing>();
        private readonly List<string> _thingReads = new List<string>();
        private CuePlayer _cues;

        /// <summary>Where the sweep has its sound made: at once here, unless a test holds it back.</summary>
        private Action<Action> _runElsewhere = work => work();

        private bool _outputOpens = true;
        private Action<bool>? _pendingOutput;
        private int _outputAsked;
        private int _sceneReads;
        private bool _nothingAround;
        private DateTime _startedAt;

        // The listener: at the origin, on the ground, heading north.
        private ListenerPose _listener = new ListenerPose(0f, 0f, 0f, 0f, 1f);

        public SurroundSweepTests()
        {
            _director = new SoundDirector(_clock);
            _cues = new CuePlayer(_device, SharedCues.Bank);
        }

        private SurroundSweep Create()
        {
            return new SurroundSweep(
                _cues,
                _speech,
                new LogService(_logSink),
                _clock,
                whenEnded =>
                {
                    _outputAsked++;
                    if (_outputOpens)
                    {
                        _device.Open(out _);
                        whenEnded(true);
                    }
                    else
                    {
                        _pendingOutput = whenEnded;
                    }
                },
                _director,
                work => _runElsewhere(work));
        }

        /// <summary>A thing so many degrees clockwise from where the listener heads now, so far away.</summary>
        private void Put(string id, double degrees, double meters, double up = 0)
        {
            double heading = Math.Atan2(_listener.HeadingX, _listener.HeadingY);
            double radians = heading + degrees * Math.PI / 180.0;
            if (!_things.ContainsKey(id))
            {
                _order.Add(id);
            }

            _things[id] = new SweepThing(
                id,
                _listener.X + (float)(Math.Sin(radians) * meters),
                _listener.Y + (float)(Math.Cos(radians) * meters),
                _listener.Z + (float)up);
        }

        private void Remove(string id)
        {
            _things.Remove(id);
            _order.Remove(id);
        }

        /// <summary>The listener turns: so many degrees clockwise.</summary>
        private void Turn(double degrees)
        {
            double heading = Math.Atan2(_listener.HeadingX, _listener.HeadingY) + degrees * Math.PI / 180.0;
            _listener = new ListenerPose(_listener.X, _listener.Y, _listener.Z, (float)Math.Sin(heading), (float)Math.Cos(heading));
        }

        /// <summary>Three things at six meters: on the left, ahead, on the right.</summary>
        private void PutThreeThings()
        {
            Put("right", 75, 6);
            Put("ahead", 0, 6);
            Put("left", -80, 6);
        }

        private SweepScene? ReadScene()
        {
            _sceneReads++;
            return _nothingAround ? null : new SweepScene("Neutral", _listener, _order.Select(id => _things[id]).ToList());
        }

        private SweepSighting? ReadThing(string id)
        {
            _thingReads.Add(id);
            return _things.TryGetValue(id, out SweepThing thing) ? new SweepSighting(_listener, thing) : (SweepSighting?)null;
        }

        /// <summary>The key: a sweep is asked for now.</summary>
        private void Press(SurroundSweep sweep)
        {
            _startedAt = _clock.UtcNow;
            sweep.Start(ReadScene, ReadThing);
        }

        /// <summary>One frame of the game, a sixtieth of a second by default.</summary>
        private void Frame(SurroundSweep sweep, double seconds = FrameSeconds)
        {
            _clock.Advance(TimeSpan.FromTicks((long)(seconds * TimeSpan.TicksPerSecond)));
            int before = _device.Played.Count;
            sweep.Tick();
            for (int i = before; i < _device.Played.Count; i++)
            {
                _playedAt.Add(_clock.UtcNow);
            }
        }

        private void Run(SurroundSweep sweep, double seconds)
        {
            int frames = (int)Math.Round(seconds / FrameSeconds);
            for (int i = 0; i < frames; i++)
            {
                Frame(sweep);
            }
        }

        /// <summary>A sweep asked for by its key, with no frame of the game since.</summary>
        private SurroundSweep Asked()
        {
            SurroundSweep sweep = Create();
            Press(sweep);
            return sweep;
        }

        /// <summary>A sweep of the three things, asked for and one frame in.</summary>
        private SurroundSweep Playing()
        {
            PutThreeThings();
            SurroundSweep sweep = Asked();
            Frame(sweep);
            return sweep;
        }

        /// <summary>A sweep of the three things, asked for while the sound output is not open yet.</summary>
        private SurroundSweep AskedBeforeTheOutputIsOpen()
        {
            _outputOpens = false;
            PutThreeThings();
            return Asked();
        }

        /// <summary>The sweep of the three things ended after its first sound: nothing more was played, no line was said, and the stage is free.</summary>
        private void AssertEndedAfterItsFirstSound(SurroundSweep sweep)
        {
            Assert.Equal(new[] { -80 }, Heard);
            Assert.Empty(_speech.Announced);
            Assert.False(sweep.IsRunning);
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        /// <summary>The sound output that was still opening has opened, or has failed to.</summary>
        private void TheOutputEnds(bool opened)
        {
            if (opened)
            {
                _device.Open(out _);
            }

            _pendingOutput!(opened);
        }

        /// <summary>Where each sound came from, in whole degrees clockwise from straight ahead.</summary>
        private List<int> Heard => _device.Played
            .Select(played => (int)Math.Round(Math.Atan2(played.Right, played.Ahead) * 180.0 / Math.PI, MidpointRounding.AwayFromZero))
            .ToList();

        /// <summary>When each sound was played, in seconds after the key.</summary>
        private List<double> Times => _playedAt.Select(at => (at - _startedAt).TotalSeconds).ToList();

        /// <summary>Which cue a played sound was: the three differ in length.</summary>
        private string CueOf(int played)
        {
            int length = _device.Buffers[_device.Played[played].Buffer - 1].Length;
            foreach (string name in new[] { CueSounds.PingName, CueSounds.TockName, CueSounds.TickName })
            {
                if (_cues.Cue(name).Samples(CueGlide.Level, 0).Length == length)
                {
                    return name;
                }
            }

            throw new InvalidOperationException("A sound was played that is none of the mod's cues.");
        }

        private static double Seconds(TimeSpan time) => time.TotalSeconds;

        /// <summary>
        /// A gap between two sounds is the step asked for, give or take a frame: each
        /// sound waits for the frame it is due in, and the beat is kept from when it was
        /// due.
        /// </summary>
        private static void AssertGap(TimeSpan expected, double actual)
        {
            Assert.InRange(actual, Seconds(expected) - FrameSeconds - 1e-6, Seconds(expected) + FrameSeconds + 1e-6);
        }

        // ---- the sounds ----------------------------------------------------------------------------

        [Fact]
        public void ItsSoundIsThePing_WhichThePathBeaconDoesNotUse()
        {
            Assert.Equal(CueSounds.PingName, SurroundSweep.DefaultCue);
            Assert.NotEqual(SurroundSweep.DefaultCue, PathBeacon.OnCourseCue);
            Assert.NotEqual(SurroundSweep.DefaultCue, PathBeacon.OffCourseCue);
            Assert.NotEqual(SurroundSweep.DefaultCue, PathBeacon.BehindCue);
        }

        [Fact]
        public void TheFirstSoundComesOnTheFirstFrame_FromTheLeftmostThing()
        {
            SurroundSweep sweep = Playing();

            Assert.Equal(new[] { -80 }, Heard);
            Assert.Equal(CueSounds.PingName, CueOf(0));
            Assert.True(sweep.IsRunning);

            // Placed by the codes every cue has: the direction, and the volume of its distance.
            PlacedCue expected = Placement.Place(
                (float)(Math.Sin(-80 * Math.PI / 180) * 6), 0f, (float)(Math.Cos(-80 * Math.PI / 180) * 6), _cues.Coding);
            (int _, float right, float up, float ahead, float gain) = _device.Played.Single();
            Assert.Equal(expected.Sound.Right, right, 3);
            Assert.Equal(expected.Sound.Up, up, 3);
            Assert.Equal(expected.Sound.Ahead, ahead, 3);
            Assert.Equal(expected.Sound.Gain, gain, 3);
        }

        [Fact]
        public void TheOthersFollowOneAtATime_AStepApart_FromLeftToRight()
        {
            SurroundSweep sweep = Playing();

            Run(sweep, 1.5);

            Assert.Equal(new[] { -80, 0, 75 }, Heard);
            List<double> times = Times;
            AssertGap(SurroundSweep.Step, times[1] - times[0]);
            AssertGap(SurroundSweep.Step, times[2] - times[1]);
        }

        [Fact]
        public void WhatIsBehindFollowsAfterALongerPause_FromLeftToRightAgain()
        {
            Put("behind right", 150, 6);
            Put("ahead right", 40, 6);
            Put("behind left", -150, 6);
            Put("ahead left", -40, 6);
            SurroundSweep sweep = Asked();

            Run(sweep, 3);

            Assert.Equal(new[] { -40, 40, -150, 150 }, Heard);
            List<double> times = Times;
            AssertGap(SurroundSweep.Step, times[1] - times[0]);
            AssertGap(SurroundSweep.BehindPause, times[2] - times[1]);
            AssertGap(SurroundSweep.Step, times[3] - times[2]);
            Assert.True(SurroundSweep.BehindPause >= SurroundSweep.Step + SurroundSweep.Step, "the pause has to be heard as one");
        }

        [Fact]
        public void TheBeatIsKeptFromWhenEachSoundWasDue_SoALongSweepDoesNotRunLateByAFrameForEverySound()
        {
            for (int i = 0; i < 10; i++)
            {
                Put("t" + i, -90 + 20 * i, 6);
            }

            SurroundSweep sweep = Asked();

            Run(sweep, 3);

            Assert.Equal(10, _device.Played.Count);
            double whole = Times[9] - Times[0];
            Assert.InRange(whole, 9 * Seconds(SurroundSweep.Step) - 1e-6, 9 * Seconds(SurroundSweep.Step) + FrameSeconds + 1e-6);
        }

        [Fact]
        public void WithNothingAhead_WhatIsBehindPlaysAtOnce()
        {
            Put("behind right", 150, 6);
            Put("behind left", -150, 6);
            SurroundSweep sweep = Asked();

            Frame(sweep);

            Assert.Equal(new[] { -150 }, Heard);
        }

        [Fact]
        public void ANearThingAndAFarThing_AreDifferentVersionsOfTheSound_TheFarOneQuieter()
        {
            Put("near", -30, 3);
            Put("far", 30, 40);
            SurroundSweep sweep = Asked();

            Run(sweep, 1);

            Assert.Equal(2, _device.Played.Count);
            Assert.NotEqual(_device.Played[0].Buffer, _device.Played[1].Buffer); // the far one is the lower in pitch
            Assert.True(_device.Played[1].Gain < _device.Played[0].Gain);
        }

        [Fact]
        public void AThingBehindIsTheDarkerVersion()
        {
            Put("ahead", 10, 6);
            Put("behind", 170, 6);
            SurroundSweep sweep = Asked();

            Run(sweep, 2);

            short[] ahead = _device.Buffers[_device.Played[0].Buffer - 1];
            short[] behind = _device.Buffers[_device.Played[1].Buffer - 1];
            PlacedCue placedBehind = Placement.Place(
                (float)(Math.Sin(170 * Math.PI / 180) * 6), 0f, (float)(Math.Cos(170 * Math.PI / 180) * 6), _cues.Coding);
            Assert.True(placedBehind.Darkness > 0);
            Assert.Same(_cues.Cue(CueSounds.PingName).Samples(CueGlide.Level, 0, placedBehind.Lowering), ahead);
            Assert.Same(_cues.Cue(CueSounds.PingName).Samples(CueGlide.Level, placedBehind.Darkness, placedBehind.Lowering), behind);
        }

        // ---- live reads ----------------------------------------------------------------------------

        [Fact]
        public void TheSceneIsReadOnce_AsTheSweepBegins()
        {
            SurroundSweep sweep = Playing();

            Run(sweep, 1.5);

            Assert.Equal(1, _sceneReads);
        }

        [Fact]
        public void EverySoundComesFromWhereItsThingIsAtThatMoment()
        {
            SurroundSweep sweep = Playing();

            Put("ahead", 30, 6); // it walked on while the first sound played
            Run(sweep, 1.5);

            Assert.Equal(new[] { -80, 30, 75 }, Heard);
            Assert.Equal(new[] { "left", "ahead", "right" }, _thingReads);
        }

        [Fact]
        public void AndFromWhereItIsForTheListenerAsTheyStandThen()
        {
            SurroundSweep sweep = Playing();

            Turn(90); // the listener turns to the right while the first sound plays
            Run(sweep, 1.5);

            Assert.Equal(new[] { -80, -90, -15 }, Heard);
        }

        [Fact]
        public void AThingThatHasLeft_IsSkipped_AndTheNextOnePlaysInItsPlace()
        {
            SurroundSweep sweep = Playing();

            Remove("ahead");
            Run(sweep, 1.5);

            Assert.Equal(new[] { -80, 75 }, Heard);
            AssertGap(SurroundSweep.Step, Times[1] - Times[0]);
        }

        [Fact]
        public void WhenTheLastThingAheadHasLeft_TheOnesBehindStillWaitForTheirPause()
        {
            Put("left", -60, 6);
            Put("ahead", 0, 6);
            Put("behind", 180, 6);
            SurroundSweep sweep = Asked();
            Frame(sweep);

            Remove("ahead");
            Run(sweep, 2);

            Assert.Equal(new[] { -60, 180 }, Heard);
            AssertGap(SurroundSweep.BehindPause, Times[1] - Times[0]);
        }

        // ---- the line ------------------------------------------------------------------------------

        [Fact]
        public void AfterTheLastSound_OneLineIsSaid_WithoutCuttingAnythingOff()
        {
            SurroundSweep sweep = Playing();

            Run(sweep, 0.5);
            Assert.Equal(3, _device.Played.Count);
            Assert.Empty(_speech.Announced); // not while the last sound is still being heard

            Run(sweep, 0.5);

            (string text, AnnouncementPriority priority) = _speech.Announced.Single();
            Assert.Equal("Neutral: 3 targets.", text);
            Assert.Equal(AnnouncementPriority.Normal, priority);
            Assert.False(sweep.IsRunning);

            Run(sweep, 2);
            Assert.Single(_speech.Announced);
            Assert.Equal(3, _device.Played.Count);
        }

        [Fact]
        public void TheLineSaysHowManyAreBehind()
        {
            Put("ahead", 0, 6);
            Put("behind left", -150, 6);
            Put("behind right", 150, 6);
            SurroundSweep sweep = Asked();

            Run(sweep, 3);

            Assert.Equal("Neutral: 3 targets, 2 of them behind you.", _speech.Announced.Single().Text);
        }

        [Fact]
        public void TheLineCountsWhatWasThereWhenTheSweepBegan_AlsoWhenAThingLeftMeanwhile()
        {
            SurroundSweep sweep = Playing();

            Remove("ahead");
            Remove("right");
            Run(sweep, 2);

            Assert.Equal(new[] { -80 }, Heard);
            Assert.Equal("Neutral: 3 targets.", _speech.Announced.Single().Text);
        }

        // ---- the stage -----------------------------------------------------------------------------

        [Fact]
        public void WhileItPlays_StandingGuidanceRests_AndComesBackWhenTheLineIsSaid()
        {
            Assert.True(_director.MaySound(SoundRank.Guidance));

            SurroundSweep sweep = Playing();
            Assert.False(_director.MaySound(SoundRank.Guidance));

            Run(sweep, 0.5);
            Assert.False(_director.MaySound(SoundRank.Guidance)); // the last sound is still being heard

            Run(sweep, 0.5);
            Assert.Single(_speech.Announced);
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void TheStageIsHeldThroughALongSweep_ToItsLastSound()
        {
            for (int i = 0; i < 12; i++)
            {
                Put("t" + i, -110 + 20 * i, 5 + i);
            }

            Put("behind", 180, 4);
            Remove("t0");
            SurroundSweep sweep = Asked();

            while (_speech.Announced.Count == 0)
            {
                Frame(sweep);
                if (_speech.Announced.Count == 0)
                {
                    Assert.False(_director.MaySound(SoundRank.Guidance), $"the stage was free {(_clock.UtcNow - _startedAt).TotalSeconds:F2} seconds in");
                }

                Assert.True(_clock.UtcNow - _startedAt < TimeSpan.FromSeconds(10), "the sweep never ended");
            }

            Assert.Equal(12, _device.Played.Count);
        }

        [Fact]
        public void TheStageIsKeptThroughASweepThatRunsLate()
        {
            // Frames that come most of a second apart: every sound is late, none is late
            // enough to drop the sweep, and the whole takes far longer than was planned
            // when it began. The stage is asked for again with every sound.
            for (int i = 0; i < 6; i++)
            {
                Put("t" + i, -75 + 30 * i, 6);
            }

            SurroundSweep sweep = Asked();

            while (_speech.Announced.Count == 0)
            {
                Frame(sweep, seconds: 0.9);
                if (_speech.Announced.Count == 0)
                {
                    Assert.False(_director.MaySound(SoundRank.Guidance), $"the stage was free {(_clock.UtcNow - _startedAt).TotalSeconds:F1} seconds in");
                }

                Assert.True(_clock.UtcNow - _startedAt < TimeSpan.FromSeconds(30), "the sweep never ended");
            }

            Assert.Equal(6, _device.Played.Count);
        }

        [Fact]
        public void WhileAWarningHasTheStage_NothingIsPlayed_AndTheLineAnswersTheKey()
        {
            PutThreeThings();
            _director.Take(SoundRank.Warning, TimeSpan.FromSeconds(5));
            SurroundSweep sweep = Asked();

            Run(sweep, 1);

            Assert.Empty(_device.Played);
            Assert.Equal("Neutral: 3 targets.", _speech.Announced.Single().Text);
            Assert.False(sweep.IsRunning);
        }

        [Fact]
        public void AWarningCutsItShort_AndNoLineIsOwed()
        {
            SurroundSweep sweep = Playing();

            _director.Take(SoundRank.Warning, TimeSpan.FromSeconds(1));
            Run(sweep, 3);

            // No line, and nothing of it left on the stage.
            AssertEndedAfterItsFirstSound(sweep);
        }

        // ---- asked again, stopped, stalled ---------------------------------------------------------

        [Fact]
        public void AskedForAgainWhileItPlays_ItStartsOver_FromAFreshLook()
        {
            SurroundSweep sweep = Playing();
            Run(sweep, 0.25); // two sounds in

            Put("new", -95, 6);
            Press(sweep);
            Run(sweep, 2);

            Assert.Equal(new[] { -80, 0, -95, -80, 0, 75 }, Heard);
            Assert.Equal(2, _sceneReads);
            Assert.Equal("Neutral: 4 targets.", _speech.Announced.Single().Text);
        }

        [Fact]
        public void Stopped_NothingMoreIsPlayedOrSaid_AndTheStageIsFree()
        {
            SurroundSweep sweep = Playing();

            sweep.Stop();
            Run(sweep, 2);

            AssertEndedAfterItsFirstSound(sweep);
        }

        [Fact]
        public void StoppingWhenNothingPlays_ChangesNothing()
        {
            SurroundSweep sweep = Create();

            sweep.Stop();
            Frame(sweep);

            Assert.False(sweep.IsRunning);
            Assert.Empty(_device.Played);
            Assert.Equal(0, _outputAsked);
        }

        [Fact]
        public void ALateFrameBringsOneSound_NotABurst()
        {
            SurroundSweep sweep = Playing();

            Frame(sweep, seconds: 0.7); // a hitch: three sounds' worth of time in one frame
            Assert.Equal(2, _device.Played.Count);

            Frame(sweep);
            Assert.Equal(2, _device.Played.Count);

            Run(sweep, 0.25);
            Assert.Equal(new[] { -80, 0, 75 }, Heard);
            AssertGap(SurroundSweep.Step, Times[2] - Times[1]);
        }

        [Fact]
        public void AfterTheGameStoodStill_TheRestIsDropped_WithoutALine()
        {
            SurroundSweep sweep = Playing();

            // A paused game does not tick; when it comes back, the look is old.
            Frame(sweep, seconds: Seconds(SurroundSweep.GiveUpAfter) + Seconds(SurroundSweep.Step) + 0.1);
            Run(sweep, 2);

            AssertEndedAfterItsFirstSound(sweep);
        }

        // ---- nothing to play -----------------------------------------------------------------------

        [Fact]
        public void WithNothingToLookAt_NothingIsPlayedOrSaid_AndTheStageIsNotTaken()
        {
            // The reader of the scene has said why (no targets, or no player to hear for).
            _nothingAround = true;
            SurroundSweep sweep = Asked();

            Run(sweep, 1);

            Assert.Empty(_device.Played);
            Assert.Empty(_speech.Announced);
            Assert.False(sweep.IsRunning);
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void AnEmptyScene_IsAnsweredInWords()
        {
            SurroundSweep sweep = Asked();

            Run(sweep, 1);

            Assert.Empty(_device.Played);
            Assert.Equal("Neutral: no targets.", _speech.Announced.Single().Text);
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Fact]
        public void AReadThatFails_IsLogged_AndCountsAsNothing()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();

            sweep.Start(() => throw new InvalidOperationException("the scene is gone"), ReadThing);
            Run(sweep, 1);

            Assert.Empty(_device.Played);
            Assert.False(sweep.IsRunning);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("sweep"));
        }

        [Fact]
        public void ThingsWhoseReadFails_AreSkippedLikeOnesThatLeft_AndTheLogSaysSoOnceForTheSweep()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();
            _startedAt = _clock.UtcNow;
            sweep.Start(ReadScene, id => id == "left" ? ReadThing(id) : throw new InvalidOperationException("gone"));

            Run(sweep, 1.5);

            Assert.Equal(new[] { -80 }, Heard);
            Assert.Single(_logSink.Entries, entry => entry.Level == LogLevel.Error);
        }

        // ---- the sound output and the sound itself ---------------------------------------------------

        [Fact]
        public void TheSoundOutputIsOpenedByTheFirstSweep_AndTheSceneIsLookedAtOnceItIsOpen()
        {
            _outputOpens = false;
            PutThreeThings();
            SurroundSweep sweep = Create();
            Assert.Equal(0, _outputAsked); // nothing is opened before a sweep is asked for

            Press(sweep);
            Run(sweep, 0.5);
            Assert.Equal(1, _outputAsked);
            Assert.Empty(_device.Played);
            Assert.Equal(0, _sceneReads);
            Assert.True(sweep.IsRunning);

            Put("left", -50, 6); // the scene moved on while the output opened
            TheOutputEnds(opened: true);
            Frame(sweep);

            Assert.Equal(new[] { -50 }, Heard);
            Assert.Equal(1, _sceneReads);
        }

        [Fact]
        public void TheSoundOutputIsAskedForOnce_HoweverOftenTheKeyIsPressedMeanwhile()
        {
            SurroundSweep sweep = AskedBeforeTheOutputIsOpen();

            Frame(sweep);
            Press(sweep);
            Frame(sweep);

            Assert.Equal(1, _outputAsked);
        }

        [Fact]
        public void WhenTheSoundOutputDoesNotOpen_TheLineIsSaidAllTheSame()
        {
            // Why it did not open has been said by whoever opens it.
            SurroundSweep sweep = AskedBeforeTheOutputIsOpen();
            Frame(sweep);

            TheOutputEnds(opened: false);
            Frame(sweep);

            Assert.Empty(_device.Played);
            Assert.Equal("Neutral: 3 targets.", _speech.Announced.Single().Text);
            Assert.False(sweep.IsRunning);

            // The next press asks again: the output may open this time.
            _outputOpens = true;
            Press(sweep);
            Frame(sweep);
            Assert.Equal(2, _outputAsked);
            Assert.Equal(new[] { -80 }, Heard);
        }

        [Fact]
        public void WhenTheSoundOutputTakesTooLong_TheLineIsSaidWithoutTheSounds()
        {
            SurroundSweep sweep = AskedBeforeTheOutputIsOpen();

            Run(sweep, Seconds(SurroundSweep.WaitAtMost) - 0.1);
            Assert.Empty(_speech.Announced);

            Run(sweep, 0.2);
            Assert.Equal("Neutral: 3 targets.", _speech.Announced.Single().Text);
            Assert.False(sweep.IsRunning);

            // The output opening afterwards starts nothing: that key press was answered.
            TheOutputEnds(opened: true);
            Run(sweep, 1);
            Assert.Empty(_device.Played);
        }

        [Fact]
        public void ItsSoundIsMadeAwayFromTheGamesThread_AndTheSweepWaitsForIt()
        {
            var bank = new CueBank();
            _cues = new CuePlayer(_device, bank);
            var held = new List<Action>();
            _runElsewhere = work => held.Add(work);
            PutThreeThings();
            SurroundSweep sweep = Create();

            Press(sweep);
            Run(sweep, 0.5);
            Assert.Empty(_device.Played);
            Assert.False(bank.IsPrepared(CueSounds.PingName));
            Assert.Single(held);

            held.Single()();
            Frame(sweep);

            Assert.Equal(new[] { -80 }, Heard);
        }

        [Fact]
        public void ItPlaysTheSoundItIsToldToUse()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();

            sweep.UseSound("tock"); // as a settings file may spell it
            Press(sweep);
            Frame(sweep);

            Assert.Equal(CueSounds.TockName, CueOf(0));
        }

        [Fact]
        public void ANameThatIsNoCueSound_IsNotTakenUp_AndTheLogSaysSo()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();

            sweep.UseSound("Bell");
            Press(sweep);
            Frame(sweep);

            Assert.Equal(CueSounds.PingName, CueOf(0));
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("Bell"));
        }

        [Fact]
        public void ASoundChosenWhileASweepPlays_IsUsedFromTheNextSweepOn()
        {
            SurroundSweep sweep = Playing();

            sweep.UseSound(CueSounds.TickName);
            Run(sweep, 1.5);
            Assert.All(Enumerable.Range(0, 3), played => Assert.Equal(CueSounds.PingName, CueOf(played)));

            Press(sweep);
            Frame(sweep);
            Assert.Equal(CueSounds.TickName, CueOf(3));
        }

        // ---- the log -------------------------------------------------------------------------------

        [Fact]
        public void TheLogGetsOneLineForASweep_NotOneForEachSound()
        {
            Put("ahead", 0, 6);
            Put("behind", 180, 6);
            SurroundSweep sweep = Asked();

            Run(sweep, 3);

            (LogLevel level, string message) = _logSink.Entries.Single(entry => entry.Message.Contains("Sweep"));
            Assert.Equal(LogLevel.Debug, level);
            Assert.Contains("Neutral", message);
            Assert.Contains("2", message);
        }
    }
}
