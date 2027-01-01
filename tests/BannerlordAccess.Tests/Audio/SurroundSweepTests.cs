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
    /// things are played one at a time, each from where it is, first what is ahead and
    /// beside the listener from left to right, then after a pause what is behind. One
    /// spoken line follows the sounds. While it plays, the stage is its own: standing
    /// guidance (the path beacon) rests. Each kind of thing has its own sound since
    /// round 121.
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
        private readonly PlayedSounds _played;
        private readonly List<string> _order = new List<string>();
        private readonly Dictionary<string, SweepThing> _things = new Dictionary<string, SweepThing>();
        private readonly List<string> _thingReads = new List<string>();
        private CuePlayer _cues;

        /// <summary>Where the sweep has its sound made: at once here, unless a test holds it back.</summary>
        private Action<Action> _runElsewhere = work => work();

        private readonly FakeSoundOutput _output;
        private int _sceneReads;
        private bool _nothingAround;

        /// <summary>The one category a sweep is of, or none for everything.</summary>
        private string? _sweepOf = "Objects";
        private DateTime _startedAt;

        // The listener: at the origin, on the ground, heading north.
        private ListenerPose _listener = new ListenerPose(0f, 0f, 0f, 0f, 1f);

        public SurroundSweepTests()
        {
            _director = new SoundDirector(_clock);
            _cues = new CuePlayer(_device, SharedCues.Bank);
            _output = new FakeSoundOutput(_device);
            _played = new PlayedSounds(_device, _clock);
        }

        private SurroundSweep Create()
        {
            return new SurroundSweep(
                _cues,
                _speech,
                new LogService(_logSink),
                _clock,
                _output.EnsureOpen,
                _director,
                work => _runElsewhere(work));
        }

        /// <summary>A thing so many degrees clockwise from where the listener heads now, so far away.</summary>
        private void Put(string id, double degrees, double meters, double up = 0, SweepKind? kind = null)
        {
            double heading = Math.Atan2(_listener.HeadingX, _listener.HeadingY);
            double radians = heading + degrees * Math.PI / 180.0;
            if (!_things.ContainsKey(id))
            {
                _order.Add(id);
            }

            _things[id] = new SweepThing(
                id,
                kind ?? SweepKind.Thing,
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
            return _nothingAround ? null : new SweepScene(_sweepOf, _listener, _order.Select(id => _things[id]).ToList());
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
            _played.Frame(TimeSpan.FromTicks((long)(seconds * TimeSpan.TicksPerSecond)), sweep.Tick);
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
            _output.StillOpening = true;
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
            _output.Ends(opened);
        }

        /// <summary>A bank of the test's own, with nothing made in it yet.</summary>
        private CueBank ABankOfItsOwn()
        {
            CueBank bank = SharedCues.NothingMadeYet();
            _cues = new CuePlayer(_device, bank);
            return bank;
        }

        /// <summary>The making of the sounds is held back: what the sweep hands away is kept here until the test runs it.</summary>
        private List<Action> TheMakingHeldBack()
        {
            var held = new List<Action>();
            _runElsewhere = work => held.Add(work);
            return held;
        }

        /// <summary>Where each sound came from, in whole degrees clockwise from straight ahead.</summary>
        private List<int> Heard => Enumerable.Range(0, _device.Played.Count).Select(_played.DegreesOf).ToList();

        /// <summary>When each sound was played, in seconds after the key.</summary>
        private List<double> Times => _played.At.Select(at => (at - _startedAt).TotalSeconds).ToList();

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
        public void EveryKindHasASoundOfItsOwn_AndNoneIsThePathBeacons()
        {
            Assert.Equal(
                new[] { CueSounds.GrowlName, CueSounds.ChimeName, CueSounds.CooName, CueSounds.PingName },
                new[] { SweepKind.Hostile, SweepKind.Friendly, SweepKind.Neutral, SweepKind.Thing }.Select(kind => kind.DefaultCue));
            Assert.Equal(SweepKind.All.Count, SweepKind.All.Select(kind => kind.DefaultCue).Distinct().Count());
            foreach (string beacons in new[] { PathBeacon.OnCourseCue, PathBeacon.OffCourseCue, PathBeacon.BehindCue })
            {
                Assert.DoesNotContain(beacons, SweepKind.All.Select(kind => kind.DefaultCue));
            }
        }

        [Fact]
        public void EachThingIsPlayedWithTheSoundOfItsKind()
        {
            Put("looter", -60, 6, kind: SweepKind.Hostile);
            Put("companion", -20, 6, kind: SweepKind.Friendly);
            Put("townsman", 20, 6, kind: SweepKind.Neutral);
            Put("door", 60, 6, kind: SweepKind.Thing);
            SurroundSweep sweep = Asked();

            Run(sweep, 1.5);

            Assert.Equal(new[] { -60, -20, 20, 60 }, Heard);
            Assert.Equal(
                new[] { CueSounds.GrowlName, CueSounds.ChimeName, CueSounds.CooName, CueSounds.PingName },
                Enumerable.Range(0, 4).Select(_played.CueOf));
        }

        [Fact]
        public void SomeoneWhoTurnsHostileWhileItPlays_GrowlsWhenTheirTurnComes()
        {
            Put("door", -60, 6);
            Put("townsman", 20, 6, kind: SweepKind.Neutral);
            SurroundSweep sweep = Asked();
            Frame(sweep);

            Put("townsman", 20, 6, kind: SweepKind.Hostile);
            Run(sweep, 1);

            Assert.Equal(CueSounds.GrowlName, _played.CueOf(1));
        }

        [Theory]
        [InlineData("Hostile", "hostile")]
        [InlineData("Friendly", "friendly")]
        [InlineData("Neutral", "neutral")]
        [InlineData("Points of interest", "thing")]
        [InlineData("Objects", "thing")]
        [InlineData("Items", "thing")]
        [InlineData("Mounts", "thing")]
        [InlineData("Quest markers", "thing")]
        [InlineData("Something new", "thing")]
        [InlineData("Hostiles", "thing")] // a category is a person's by its whole name, letter for letter
        [InlineData("hostile", "thing")]
        [InlineData("Nobody", "thing")]
        [InlineData("", "thing")]
        public void TheKindOfAThingIsItsCategoryInTheBracketLists(string category, string kind)
        {
            Assert.Equal(kind, SweepKind.Of(category).Words(1));
        }

        [Fact]
        public void OnlyThePeopleAreCountedAsPeople()
        {
            Assert.Equal(new[] { "hostile", "friendly", "neutral" }, SweepKind.All.Where(kind => kind.IsPerson).Select(kind => kind.Words(1)));
            Assert.Equal("things", SweepKind.Thing.Words(2));
            Assert.Equal("hostile", SweepKind.Hostile.Words(2));
        }

        [Fact]
        public void TheFirstSoundComesOnTheFirstFrame_FromTheLeftmostThing()
        {
            SurroundSweep sweep = Playing();

            Assert.Equal(new[] { -80 }, Heard);
            Assert.Equal(CueSounds.PingName, _played.CueOf(0));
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
            Assert.Equal("Objects: 3 targets.", text);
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

            Assert.Equal("Objects: 3 targets, 2 of them behind you.", _speech.Announced.Single().Text);
        }

        [Fact]
        public void TheLineCountsWhatWasThereWhenTheSweepBegan_AlsoWhenAThingLeftMeanwhile()
        {
            SurroundSweep sweep = Playing();

            Remove("ahead");
            Remove("right");
            Run(sweep, 2);

            Assert.Equal(new[] { -80 }, Heard);
            Assert.Equal("Objects: 3 targets.", _speech.Announced.Single().Text);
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
            Assert.Equal("Objects: 3 targets.", _speech.Announced.Single().Text);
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

        [Fact]
        public void WithGuidanceLeftOn_TheBeaconMaySoundThroughTheWholeSweep()
        {
            // An option since round 121. The sweep is the same; only the stage is shared.
            PutThreeThings();
            SurroundSweep sweep = Create();
            sweep.LeavesGuidanceOn = true;
            Press(sweep);

            while (_speech.Announced.Count == 0)
            {
                Frame(sweep);
                Assert.True(_director.MaySound(SoundRank.Guidance), $"guidance was silenced {(_clock.UtcNow - _startedAt).TotalSeconds:F2} seconds in");
                Assert.True(_clock.UtcNow - _startedAt < TimeSpan.FromSeconds(10), "the sweep never ended");
            }

            Assert.Equal(new[] { -80, 0, 75 }, Heard);
            Assert.Equal("Objects: 3 targets.", _speech.Announced.Single().Text);
        }

        [Fact]
        public void WithGuidanceLeftOn_AWarningStillGoesBeforeTheSweep()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();
            sweep.LeavesGuidanceOn = true;
            Press(sweep);
            Frame(sweep);

            _director.Take(SoundRank.Warning, TimeSpan.FromSeconds(1));
            Run(sweep, 2);
            AssertEndedAfterItsFirstSound(sweep);

            _director.Take(SoundRank.Warning, TimeSpan.FromSeconds(5));
            Press(sweep);
            Run(sweep, 1);
            Assert.Single(_device.Played); // nothing more: the key was answered in words
            Assert.Equal("Objects: 3 targets.", _speech.Announced.Single().Text);
        }

        [Fact]
        public void LeavingGuidanceOn_CountsFromTheNextSweepOn()
        {
            SurroundSweep sweep = Playing();

            sweep.LeavesGuidanceOn = true;
            Run(sweep, 0.5);
            Assert.False(_director.MaySound(SoundRank.Guidance));
            Run(sweep, 0.5);
            Assert.True(_director.MaySound(SoundRank.Guidance));

            Press(sweep);
            Frame(sweep);
            Assert.True(_director.MaySound(SoundRank.Guidance));

            sweep.LeavesGuidanceOn = false; // and back, in the middle of it
            Run(sweep, 0.3);
            Assert.True(_director.MaySound(SoundRank.Guidance));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WhatSoundsByItselfRestsThroughTheWholeSweep_WhateverGuidanceDoes(bool guidanceLeftOn)
        {
            // Round 144: pulses rest while a sweep plays, also where the path beacon goes on.
            PutThreeThings();
            SurroundSweep sweep = Create();
            sweep.LeavesGuidanceOn = guidanceLeftOn;
            Assert.True(_director.MaySound(SoundRank.Surroundings));
            Press(sweep);

            while (_speech.Announced.Count == 0)
            {
                Frame(sweep);
                if (_speech.Announced.Count == 0)
                {
                    Assert.False(
                        _director.MaySound(SoundRank.Surroundings),
                        $"the stage was free {(_clock.UtcNow - _startedAt).TotalSeconds:F2} seconds in");
                }

                Assert.True(_clock.UtcNow - _startedAt < TimeSpan.FromSeconds(10), "the sweep never ended");
            }

            Assert.Equal(3, _device.Played.Count);
            Assert.True(_director.MaySound(SoundRank.Surroundings)); // back when the line is said
        }

        // ---- after pulses (round 145) --------------------------------------------------------------

        /// <summary>A pulse begins now: a voice of the lowest rank, for as long as its sound lasts.</summary>
        private void APulseBegins(double seconds)
        {
            Assert.True(_director.TakeVoice(SoundRank.Surroundings, TimeSpan.FromSeconds(seconds)));
        }

        [Fact]
        public void AfterAPulse_TheFirstSoundWaitsUntilItIsOver_AndAQuietLonger()
        {
            // Pulses play the sweep's own sounds, so a first sound on top of the last pulse
            // is one more pulse to the ear. In sound file 5 of round 144 the sweep's first
            // sound, the neutral person's, seemed to be missing.
            PutThreeThings();
            SurroundSweep sweep = Create();
            APulseBegins(0.16);
            Press(sweep);

            double first = 0.16 + Seconds(SurroundSweep.QuietBefore);
            Run(sweep, first - 2 * FrameSeconds);
            Assert.Empty(_device.Played);
            Assert.True(sweep.IsRunning);

            Run(sweep, 4 * FrameSeconds);
            Assert.Equal(new[] { -80 }, Heard);
            Assert.InRange(Times[0], first - 1e-6, first + FrameSeconds + 1e-6);
            Assert.True(SurroundSweep.QuietBefore > SurroundSweep.Step, "the quiet has to be longer than a step, to be heard as one");
            Assert.True(SurroundSweep.QuietBefore < SurroundSweep.BehindPause, "and shorter than the pause that says what is behind");
        }

        [Fact]
        public void AfterThatQuiet_TheSweepGoesOnAsEver_AndTheStageIsItsOwnFromTheKeyToTheLine()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();
            APulseBegins(0.16);
            Press(sweep);

            while (_speech.Announced.Count == 0)
            {
                Frame(sweep);
                if (_speech.Announced.Count == 0)
                {
                    // Also through the quiet before the first sound: a pulse in it would undo it.
                    Assert.False(
                        _director.MaySound(SoundRank.Surroundings),
                        $"the stage was free {(_clock.UtcNow - _startedAt).TotalSeconds:F2} seconds in");
                }

                Assert.True(_clock.UtcNow - _startedAt < TimeSpan.FromSeconds(10), "the sweep never ended");
            }

            Assert.Equal(new[] { -80, 0, 75 }, Heard);
            List<double> times = Times;
            Assert.True(times[0] >= 0.16 + Seconds(SurroundSweep.QuietBefore) - 1e-6, $"the first sound came {times[0]:F3} seconds in");
            AssertGap(SurroundSweep.Step, times[1] - times[0]);
            AssertGap(SurroundSweep.Step, times[2] - times[1]);
            AssertGap(SurroundSweep.LineAfter, (_clock.UtcNow - _startedAt).TotalSeconds - times[2]);
        }

        [Fact]
        public void APulseThatEndedAMomentAgo_StillHasItsQuiet_CountedFromItsEnd()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();
            APulseBegins(0.1);
            _clock.Advance(TimeSpan.FromSeconds(0.2)); // it has been over for a tenth of a second
            Press(sweep);

            Run(sweep, 1);

            double first = Seconds(SurroundSweep.QuietBefore) - 0.1;
            Assert.InRange(Times[0], first - 1e-6, first + FrameSeconds + 1e-6);
        }

        [Fact]
        public void APulseThatEndedLongerAgoThanTheQuiet_HoldsNothingBack()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();
            APulseBegins(0.16);
            _clock.Advance(TimeSpan.FromSeconds(0.16) + SurroundSweep.QuietBefore);
            Press(sweep);

            Frame(sweep);

            Assert.Equal(new[] { -80 }, Heard);
        }

        [Fact]
        public void WhatTheSweepLeavesOn_IsNotWaitedFor()
        {
            // Guidance that goes on under the sweep is not silenced by it, so there is no end to wait for.
            PutThreeThings();
            SurroundSweep sweep = Create();
            sweep.LeavesGuidanceOn = true;
            Assert.True(_director.TakeVoice(SoundRank.Guidance, TimeSpan.FromSeconds(2)));
            Press(sweep);

            Frame(sweep);

            Assert.Equal(new[] { -80 }, Heard);
        }

        [Fact]
        public void AnEndThatLiesFarAheadOfTheClock_HoldsNothingBack()
        {
            // The computer's clock was set back an hour since the last pulse. Waited for by
            // the plain rule, the sweep would say nothing for an hour.
            PutThreeThings();
            SurroundSweep sweep = Create();
            APulseBegins(0.16);
            _clock.Advance(TimeSpan.FromHours(-1));
            Press(sweep);

            Frame(sweep);

            Assert.Equal(new[] { -80 }, Heard);
        }

        [Fact]
        public void TheStageIsHeldFromTheFirstSound_SoThatAFrameAsLateAsASweepSurvivesFindsItTaken()
        {
            // The hold is counted from the first sound and not from the key. Counted from
            // the key, a long wait would use up the time that a late frame is given, and
            // a pulse could begin in the very frame that plays the sweep's one sound.
            Put("ahead", 0, 6);
            SurroundSweep sweep = Create();
            const double sound = 0.95; // a long sound of the lowest rank, still heard at the key
            APulseBegins(sound);
            Press(sweep);
            Frame(sweep);
            Assert.Empty(_device.Played);

            // One frame more, and it comes as late as a sweep still survives.
            double due = sound + Seconds(SurroundSweep.QuietBefore);
            double late = due + Seconds(SurroundSweep.GiveUpAfter) - FrameSeconds;
            double sinceTheKey = (_clock.UtcNow - _startedAt).TotalSeconds;
            _played.Frame(
                TimeSpan.FromSeconds(late - sinceTheKey),
                () =>
                {
                    Assert.False(_director.MaySound(SoundRank.Surroundings), $"the stage was free {late:F2} seconds in, before the sweep's sound");
                    sweep.Tick();
                });

            Assert.Equal(new[] { 0 }, Heard);
        }

        [Fact]
        public void WithGuidanceLeftOn_ASweepThatIsStopped_GivesTheStageBack()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();
            sweep.LeavesGuidanceOn = true;
            Press(sweep);
            Frame(sweep);
            Assert.False(_director.MaySound(SoundRank.Surroundings));

            sweep.Stop();

            Assert.True(_director.MaySound(SoundRank.Surroundings));
        }

        [Fact]
        public void WithGuidanceLeftOn_ASweepAnsweredInWordsAlone_TakesNoStage()
        {
            PutThreeThings();
            _director.Take(SoundRank.Warning, TimeSpan.FromSeconds(5));
            SurroundSweep sweep = Create();
            sweep.LeavesGuidanceOn = true;
            Press(sweep);
            Run(sweep, 1);
            Assert.Empty(_device.Played);

            _director.Release(SoundRank.Warning);

            Assert.True(_director.MaySound(SoundRank.Surroundings));
            Assert.Null(_director.Holder);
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
            Assert.Equal("Objects: 4 targets.", _speech.Announced.Single().Text);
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
            Assert.Equal(0, _output.Asked);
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
            Assert.Equal("Objects: no targets.", _speech.Announced.Single().Text);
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
            _output.StillOpening = true;
            PutThreeThings();
            SurroundSweep sweep = Create();
            Assert.Equal(0, _output.Asked); // nothing is opened before a sweep is asked for

            Press(sweep);
            Run(sweep, 0.5);
            Assert.Equal(1, _output.Asked);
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

            Assert.Equal(1, _output.Asked);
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
            Assert.Equal("Objects: 3 targets.", _speech.Announced.Single().Text);
            Assert.False(sweep.IsRunning);
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Sweep without sounds: the sound output did not open.");

            // The next press asks again: the output may open this time.
            _output.StillOpening = false;
            Press(sweep);
            Frame(sweep);
            Assert.Equal(2, _output.Asked);
            Assert.Equal(new[] { -80 }, Heard);
        }

        [Fact]
        public void WhenAskingForTheSoundOutputThrows_TheKeyIsAnsweredInWordsOnTheNextFrame_AndTheNextKeyAsksAgain()
        {
            _output.ThrowOnAsking = new InvalidOperationException("no thread for the opening");
            PutThreeThings();
            SurroundSweep sweep = Create();

            Assert.Throws<InvalidOperationException>(() => Press(sweep));
            Frame(sweep);

            Assert.Empty(_device.Played);
            Assert.Equal("Objects: 3 targets.", _speech.Announced.Single().Text);
            Assert.False(sweep.IsRunning);

            _output.ThrowOnAsking = null;
            Press(sweep);
            Frame(sweep);
            Assert.Equal(2, _output.Asked);
            Assert.Equal(new[] { -80 }, Heard);
        }

        [Fact]
        public void WhenTheSoundOutputTakesTooLong_TheLineIsSaidWithoutTheSounds()
        {
            SurroundSweep sweep = AskedBeforeTheOutputIsOpen();

            Run(sweep, Seconds(SurroundSweep.WaitAtMost) - 0.1);
            Assert.Empty(_speech.Announced);

            Run(sweep, 0.2);
            Assert.Equal("Objects: 3 targets.", _speech.Announced.Single().Text);
            Assert.False(sweep.IsRunning);
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Sweep without sounds: the sound output or the sweep's sounds were not ready in time.");

            // The output opening afterwards starts nothing: that key press was answered.
            TheOutputEnds(opened: true);
            Run(sweep, 1);
            Assert.Empty(_device.Played);
        }

        [Fact]
        public void ItsSoundsAreMadeAwayFromTheGamesThread_AndTheSweepWaitsForAllOfThem()
        {
            CueBank bank = ABankOfItsOwn();
            List<Action> held = TheMakingHeldBack();
            PutThreeThings();
            SurroundSweep sweep = Create();

            Press(sweep);
            Run(sweep, 0.5);
            Assert.Empty(_device.Played);
            Assert.DoesNotContain(CueSounds.All, cue => bank.IsPrepared(cue.Key));
            Assert.Single(held);

            bank.Prepare(CueSounds.PingName); // the sound of the things around, and not yet the others
            Run(sweep, 0.5);
            Assert.Empty(_device.Played);

            held.Single()();
            Frame(sweep);

            Assert.All(SweepKind.All, kind => Assert.True(bank.IsPrepared(kind.DefaultCue)));
            Assert.Equal(new[] { -80 }, Heard);
        }

        [Fact]
        public void TheSoundsAreMadeWhileTheOutputOpens_SoThatTheFirstSweepWaitsForOneOfTheTwoOnly()
        {
            CueBank bank = ABankOfItsOwn();
            SurroundSweep sweep = Create();
            Assert.False(bank.IsPrepared(CueSounds.PingName)); // nothing is made before a sweep is asked for

            _output.StillOpening = true;
            PutThreeThings();
            Press(sweep);

            Assert.All(SweepKind.All, kind => Assert.True(bank.IsPrepared(kind.DefaultCue)));
        }

        [Fact]
        public void ASoundThatCannotBeMade_IsLogged_AndTheSweepAnswersInWords()
        {
            var bank = new CueBank(new CueCoding { LoudnessLkfs = 10 }); // louder than any cue can be without clipping
            _cues = new CuePlayer(_device, bank);
            PutThreeThings();
            SurroundSweep sweep = Asked();

            Run(sweep, Seconds(SurroundSweep.WaitAtMost) + 0.2);

            Assert.Empty(_device.Played);
            Assert.Equal("Objects: 3 targets.", _speech.Announced.Single().Text);
            Assert.StartsWith(
                "The sweep's sounds could not be made; a sweep answers in words alone." + Environment.NewLine,
                _logSink.Entries.Single(entry => entry.Level == LogLevel.Error).Message);
        }

        [Fact]
        public void AKindIsPlayedWithTheSoundItIsToldToUse_AndTheOtherKindsKeepTheirs()
        {
            Put("door", -60, 6);
            Put("townsman", 0, 6, kind: SweepKind.Neutral);
            Put("looter", 60, 6, kind: SweepKind.Hostile);
            SurroundSweep sweep = Create();

            sweep.UseSound(SweepKind.Neutral, "tock"); // as a settings file may spell it
            Press(sweep);
            Run(sweep, 1);

            Assert.Equal(new[] { CueSounds.PingName, CueSounds.TockName, CueSounds.GrowlName }, Enumerable.Range(0, 3).Select(_played.CueOf));
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Sweep sound for neutral: Tock.");
        }

        [Fact]
        public void ANameThatIsNoCueSound_IsNotTakenUp_AndTheLogSaysSo()
        {
            PutThreeThings();
            SurroundSweep sweep = Create();

            sweep.UseSound(SweepKind.Thing, "Bell");
            Press(sweep);
            Frame(sweep);

            Assert.Equal(CueSounds.PingName, _played.CueOf(0));
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Warning
                && entry.Message == "'Bell' is no cue sound of the mod's; the sweep keeps Ping for things.");
        }

        [Fact]
        public void ASoundChosenWhileASweepPlays_IsUsedFromTheNextSweepOn()
        {
            SurroundSweep sweep = Playing();

            sweep.UseSound(SweepKind.Thing, CueSounds.TickName);
            Run(sweep, 1.5);
            Assert.All(Enumerable.Range(0, 3), played => Assert.Equal(CueSounds.PingName, _played.CueOf(played)));

            Press(sweep);
            Frame(sweep);
            Assert.Equal(CueSounds.TickName, _played.CueOf(3));
        }

        [Fact]
        public void ANewlyChosenSoundIsMadeAwayFromTheGamesThread_AndTheNextSweepWaitsForIt()
        {
            CueBank bank = ABankOfItsOwn();
            List<Action> held = TheMakingHeldBack();
            PutThreeThings();
            SurroundSweep sweep = Create();
            Press(sweep);
            held.Single()();
            Run(sweep, 2);
            held.Clear();
            Assert.Equal(3, _device.Played.Count);

            sweep.UseSound(SweepKind.Thing, CueSounds.TickName);
            Assert.Single(held); // handed away as it is chosen: the output is open, and the next sweep may be near
            Press(sweep);
            Run(sweep, 0.5);

            Assert.Equal(3, _device.Played.Count); // nothing with a sound that is not made yet
            Assert.False(bank.IsPrepared(CueSounds.TickName));
            Assert.Single(held); // and not handed away again by the key or by a frame

            held.Single()();
            Frame(sweep);
            Assert.Equal(CueSounds.TickName, _played.CueOf(3));
        }

        [Fact]
        public void ChoosingASoundBeforeAnySweepIsAskedFor_MakesNothingAndOpensNothing()
        {
            // As the settings do when the game starts. Nothing is loaded until the player asks for sound.
            ABankOfItsOwn();
            List<Action> held = TheMakingHeldBack();
            SurroundSweep sweep = Create();

            sweep.UseSound(SweepKind.Thing, CueSounds.TickName);

            Assert.Empty(held);
            Assert.Equal(0, _output.Asked);
        }

        [Fact]
        public void ASoundChosenWhileASweepWaitsForTheOutput_IsMadeBeforeTheSweepBegins()
        {
            CueBank bank = ABankOfItsOwn();
            SurroundSweep sweep = AskedBeforeTheOutputIsOpen();
            Frame(sweep);

            sweep.UseSound(SweepKind.Thing, CueSounds.TickName);
            Assert.False(bank.IsPrepared(CueSounds.TickName));
            Frame(sweep);

            Assert.True(bank.IsPrepared(CueSounds.TickName));
            TheOutputEnds(opened: true);
            Frame(sweep);
            Assert.Equal(CueSounds.TickName, _played.CueOf(0));
        }

        [Fact]
        public void OnceTheOutputIsOpen_ALaterSweepDoesNotAskForItAgain()
        {
            SurroundSweep sweep = Playing();
            Run(sweep, 2);

            Press(sweep);
            Frame(sweep);

            Assert.Equal(1, _output.Asked);
        }

        [Fact]
        public void ChoosingTheSoundAKindAlreadyHas_OrANameThatIsNone_MakesNothingAgain_AndTheLogNamesNoNewSound()
        {
            int makings = 0;
            _runElsewhere = work =>
            {
                makings++;
                work();
            };
            SurroundSweep sweep = Playing();
            Run(sweep, 2);
            Assert.Equal(1, makings);

            sweep.UseSound(SweepKind.Thing, SweepKind.Thing.DefaultCue); // as the settings do at every start
            sweep.UseSound(SweepKind.Thing, "Bell");

            Assert.Equal(1, makings);
            Assert.DoesNotContain(_logSink.Entries, entry => entry.Message.StartsWith("Sweep sound for", StringComparison.Ordinal));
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
            Assert.Equal("Sweep of 'Objects': 2 of 2 targets, 1 of them behind.", message);
        }

        [Fact]
        public void ASweepOfEverything_SaysInTheLogWhatItPlayed()
        {
            _sweepOf = null;
            Put("looter", 10, 6, kind: SweepKind.Hostile);
            Put("door", 60, 6);
            SurroundSweep sweep = Asked();

            Run(sweep, 2);

            Assert.Equal("1 hostile, 1 thing.", _speech.Announced.Single().Text);
            Assert.Equal(
                "Sweep of everything: 2 of 2 targets, 0 of them behind. 1 hostile, 1 thing.",
                _logSink.Entries.Single(entry => entry.Message.Contains("Sweep")).Message);
        }
    }
}
