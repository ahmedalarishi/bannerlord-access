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
    /// The path beacon (round 108, step 2 of the sound engine): a sound where the next
    /// stretch of the path leads. Since round 109 it is one sound wherever the path lies
    /// ahead or to a side, the tick, told by where it comes from (the user's design after
    /// the first field test: the ping was too different a sound), and the knock behind.
    /// The nearer the turn, the faster it repeats, the higher and the louder: the codes
    /// every cue has.
    ///
    /// Every sound is placed from a read of the course made on the very tick it plays.
    /// Between two sounds the beacon only watches the player's turning, to know when to
    /// ask again; what it kept from the last read is never sounded.
    /// </summary>
    public class PathBeaconTests
    {
        private const string Door = "door";

        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeScreenReader _speech = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();
        private readonly SoundDirector _director;
        private readonly List<bool> _remembered = new List<bool>();
        private readonly PlayedSounds _played;
        private readonly Func<BeaconPoint?> _read;
        private CuePlayer _cues;

        /// <summary>Where the beacon has its sounds made: at once here, unless a test holds them back.</summary>
        private Action<Action> _runElsewhere = work => work();

        private readonly FakeSoundOutput _output;
        private int _reads;
        private BeaconPoint? _point;

        // The player: at the origin, on the ground, heading north.
        private float _x, _y, _z;
        private float _headingX = 0f, _headingY = 1f;

        public PathBeaconTests()
        {
            // One bank for all these tests: making a cue's versions takes a tenth of a second and more.
            _cues = new CuePlayer(_device, SharedCues.Bank);
            _output = new FakeSoundOutput(_device);
            _played = new PlayedSounds(_device, _clock);
            _director = new SoundDirector(_clock);
            _read = () =>
            {
                _reads++;
                return _point;
            };
        }

        private PathBeacon Create(bool on = true, bool ready = true, KeyBindings? keys = null)
        {
            var beacon = new PathBeacon(
                _cues,
                _speech,
                new LogService(_logSink),
                _clock,
                _output.EnsureOpen,
                on,
                remembered => _remembered.Add(remembered),
                work => _runElsewhere(work),
                _director,
                keys);
            if (on && ready)
            {
                beacon.EnsureOutput();
            }

            return beacon;
        }

        /// <summary>A beacon that was off and has just been switched on by its key, with the path twenty meters straight ahead.</summary>
        private PathBeacon SwitchedOn(bool outputOpens = true)
        {
            _output.StillOpening = !outputOpens;
            PathBeacon beacon = Create(on: false);
            PathLeads(degrees: 0, meters: 20);
            beacon.Toggle(tracking: true);
            return beacon;
        }

        /// <summary>The sound output that was still opening has opened.</summary>
        private void TheOutputOpens()
        {
            _output.Ends(opened: true);
        }

        /// <summary>The path leads to a point this far away, this many degrees clockwise from where the player heads.</summary>
        private void PathLeads(double degrees, double meters, double up = 0, bool isTarget = false)
        {
            double heading = Math.Atan2(_headingX, _headingY);
            double radians = heading + degrees * Math.PI / 180.0;
            _point = new BeaconPoint(
                _x + (float)(Math.Sin(radians) * meters),
                _y + (float)(Math.Cos(radians) * meters),
                _z + (float)up,
                isTarget);
        }

        /// <summary>The player turns: so many degrees clockwise.</summary>
        private void Turn(double degrees)
        {
            double heading = Math.Atan2(_headingX, _headingY) + degrees * Math.PI / 180.0;
            _headingX = (float)Math.Sin(heading);
            _headingY = (float)Math.Cos(heading);
        }

        /// <summary>One frame of the game, a sixtieth of a second by default.</summary>
        private void Frame(PathBeacon beacon, string key = Door, double milliseconds = 1000.0 / 60)
        {
            _played.Frame(
                TimeSpan.FromTicks((long)(milliseconds * TimeSpan.TicksPerMillisecond)),
                () => beacon.Tick(key, _x, _y, _z, _headingX, _headingY, _read));
        }

        private void Run(PathBeacon beacon, double seconds, string key = Door)
        {
            int frames = (int)Math.Round(seconds * 60);
            for (int i = 0; i < frames; i++)
            {
                Frame(beacon, key);
            }
        }

        /// <summary>
        /// Every sound played, as its cue and where it came from in whole degrees
        /// clockwise from straight ahead: "Tick 40" is the tick, forty degrees to the right.
        /// </summary>
        private List<string> Heard => Enumerable.Range(0, _device.Played.Count)
            .Select(i => $"{_played.CueOf(i)} {_played.DegreesOf(i)}")
            .ToList();

        private string LastSpoken => _speech.Announced.Last().Text;

        // ---- the sounds ------------------------------------------------------------------------

        [Fact]
        public void ItHasTwoSounds_TheTickAheadAndToTheSides_TheKnockBehind()
        {
            Assert.Equal(CueSounds.TickName, PathBeacon.OnCourseCue);
            Assert.Equal(CueSounds.TickName, PathBeacon.OffCourseCue);
            Assert.Equal(CueSounds.TockName, PathBeacon.BehindCue);

            // The tests tell the mod's cues apart by their length.
            int[] lengths = new[] { CueSounds.PingName, CueSounds.TockName, CueSounds.TickName }
                .Select(name => _cues.Cue(name).Samples(CueGlide.Level, 0).Length).ToArray();
            Assert.Equal(3, lengths.Distinct().Count());
        }

        [Fact]
        public void OnCourse_ATickSoundsWhereThePathLeads_AtOnce()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 20);

            Frame(beacon);

            Assert.Equal(new[] { "Tick 0" }, Heard);
            (int _, float right, float up, float ahead, float gain) = _device.Played.Single();
            Assert.Equal(0f, right, 3);
            Assert.Equal(0f, up, 3);
            Assert.Equal(1f, ahead, 3);
            Assert.Equal(Placement.Place(0f, 0f, 20f, _cues.Coding).Sound.Gain, gain, 4);
        }

        [Theory]
        [InlineData(60)]
        [InlineData(-60)]
        public void OffCourse_TheSameTickSoundsOnTheSideThePathLiesOn(double degrees)
        {
            PathBeacon beacon = Create();
            PathLeads(degrees, meters: 20);

            Frame(beacon);

            Assert.Equal(new[] { $"Tick {degrees}" }, Heard);
            Assert.Equal(Math.Sign(degrees), Math.Sign(_device.Played.Single().Right));
            Assert.True(_device.Played.Single().Ahead > 0f);
        }

        [Fact]
        public void Behind_AKnockSounds_AndItIsTheDarkerOne()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 170, meters: 20);

            Frame(beacon);

            Assert.Equal(new[] { "Tock 170" }, Heard);
            Assert.True(_device.Played.Single().Ahead < 0f);
            PlacedCue placed = Placement.Place(
                (float)(Math.Sin(170 * Math.PI / 180) * 20), 0f, (float)(Math.Cos(170 * Math.PI / 180) * 20), _cues.Coding);
            Assert.True(placed.Darkness > 0);
            Assert.Same(
                _cues.Cue(CueSounds.TockName).Samples(placed.Glide, placed.Darkness, placed.Lowering),
                _device.Buffers[_device.Played.Single().Buffer - 1]);
        }

        [Fact]
        public void ItCountsFromTheHeadingItIsGiven_OnAHorseThatIsTheHorses()
        {
            // The horse heads east; the path leads north: that is to the left of the horse.
            PathBeacon beacon = Create();
            _headingX = 1f;
            _headingY = 0f;
            _point = new BeaconPoint(0f, 20f, 0f, isTarget: false);

            Frame(beacon);

            Assert.Equal(new[] { "Tick -90" }, Heard);
            Assert.Equal(-1f, _device.Played.Single().Right, 3);
            Assert.Equal(0f, _device.Played.Single().Ahead, 3);
        }

        [Fact]
        public void ItCountsFromWhereThePlayerStands()
        {
            // Somewhere in the world, heading south-west; the path leads thirty degrees to the right.
            PathBeacon beacon = Create();
            _x = 140f;
            _y = -75f;
            _z = 12f;
            Turn(225);
            PathLeads(degrees: 30, meters: 8);

            Frame(beacon);

            Assert.Equal(new[] { "Tick 30" }, Heard);
            Assert.Equal(0.5f, _device.Played.Single().Right, 2);
            Assert.Equal(0.866f, _device.Played.Single().Ahead, 2);
            Assert.Equal(0f, _device.Played.Single().Up, 3);
        }

        [Fact]
        public void AHeadingOfAnyLengthSaysTheSameDistance()
        {
            // A player looking steeply down: the look's part along the ground is short.
            PathBeacon beacon = Create();
            _headingX = 0f;
            _headingY = 0.3f;
            _point = new BeaconPoint(0f, 20f, 0f, isTarget: false);

            Frame(beacon);

            PlacedCue twentyMeters = Placement.Place(0f, 0f, 20f, _cues.Coding);
            Assert.Equal(twentyMeters.Sound.Gain, _device.Played.Single().Gain, 4);
            Assert.Same(
                _cues.Cue(CueSounds.TickName).Samples(twentyMeters.Glide, twentyMeters.Darkness, twentyMeters.Lowering),
                _device.Buffers[_device.Played.Single().Buffer - 1]);
        }

        [Fact]
        public void WithoutAHeadingItIsSilent()
        {
            PathBeacon beacon = Create();
            _headingX = 0f;
            _headingY = 0f; // looking straight up or down: no direction along the ground
            PathLeads(degrees: 0, meters: 20);
            _point = new BeaconPoint(0f, 20f, 0f, isTarget: false);

            Run(beacon, seconds: 1);

            Assert.Empty(_device.Played);
        }

        // ---- chosen sounds (round 110) -----------------------------------------------------------

        /// <summary>One sound with the path straight ahead, then a second and a half with it sixty degrees to the right.</summary>
        private void OnCourseThenOffCourse(PathBeacon beacon)
        {
            PathLeads(degrees: 0, meters: 20);
            Frame(beacon);
            PathLeads(degrees: 60, meters: 20);
            Run(beacon, seconds: 1.5);
        }

        [Fact]
        public void TheThreeSoundsCanBeChosen_AmongTheModsCueSounds()
        {
            PathBeacon beacon = Create();
            beacon.UseSounds(onCourse: CueSounds.PingName, offCourse: CueSounds.TockName, behind: CueSounds.TickName);

            OnCourseThenOffCourse(beacon);
            PathLeads(degrees: 170, meters: 20);
            Run(beacon, seconds: 1.5);

            Assert.Equal("Ping 0", Heard.First());
            Assert.Contains("Tock 60", Heard);
            Assert.Equal("Tick 170", Heard.Last());
            Assert.Contains(_logSink.Entries, entry => entry.Message == "Path beacon sounds: Ping on course, Tock off course, Tick behind.");
        }

        [Fact]
        public void ANameThatIsNoCueSoundIsNotTakenUp_AndTheLogSaysSo()
        {
            PathBeacon beacon = Create();

            beacon.UseSounds(onCourse: "Gong", offCourse: CueSounds.PingName, behind: "");
            OnCourseThenOffCourse(beacon);

            Assert.Equal("Tick 0", Heard.First()); // on course stays what it was
            Assert.Contains("Ping 60", Heard);     // the name that is a cue sound is taken up
            Assert.Equal(
                new[]
                {
                    "'Gong' is no cue sound of the mod's; the path beacon keeps Tick for on course.",
                    "'' is no cue sound of the mod's; the path beacon keeps Tock for behind.",
                },
                _logSink.Entries
                    .Where(entry => entry.Level == BannerlordAccess.Abstractions.LogLevel.Warning)
                    .Select(entry => entry.Message));
        }

        [Fact]
        public void ANameThatIsNoCueSound_LeavesThatPlaceItsOwnSound_WhicheverPlaceItIsFor()
        {
            // Three different sounds first: with the sounds it starts with, two places share one.
            PathBeacon beacon = Create();
            beacon.UseSounds(onCourse: CueSounds.PingName, offCourse: CueSounds.TockName, behind: CueSounds.TickName);

            beacon.UseSounds(onCourse: "Gong", offCourse: CueSounds.TockName, behind: CueSounds.TickName);
            beacon.UseSounds(onCourse: CueSounds.PingName, offCourse: "Bell", behind: CueSounds.TickName);
            beacon.UseSounds(onCourse: CueSounds.PingName, offCourse: CueSounds.TockName, behind: "Horn");

            Assert.Equal(
                new[]
                {
                    "'Gong' is no cue sound of the mod's; the path beacon keeps Ping for on course.",
                    "'Bell' is no cue sound of the mod's; the path beacon keeps Tock for off course.",
                    "'Horn' is no cue sound of the mod's; the path beacon keeps Tick for behind.",
                },
                _logSink.Entries
                    .Where(entry => entry.Level == BannerlordAccess.Abstractions.LogLevel.Warning)
                    .Select(entry => entry.Message));

            // Nothing changed after the first choice: the log names the sounds once.
            Assert.Single(_logSink.Entries, entry => entry.Message.StartsWith("Path beacon sounds:", StringComparison.Ordinal));
        }

        [Fact]
        public void ANameIsTakenWhateverItsCase()
        {
            PathBeacon beacon = Create();
            beacon.UseSounds(onCourse: "ping", offCourse: "TICK", behind: "tock");

            PathLeads(degrees: 0, meters: 20);
            Frame(beacon);

            Assert.Equal(new[] { "Ping 0" }, Heard);
        }

        [Fact]
        public void ANewlyChosenSoundIsMadeAwayFromTheGamesThread_AndUntilThenTheBeaconIsSilent()
        {
            _cues = new CuePlayer(_device, SharedCues.NothingMadeYet());
            var making = new List<Action>();
            _runElsewhere = work => making.Add(work);
            PathBeacon beacon = SwitchedOn();
            making.Single()();
            making.Clear();
            Frame(beacon);
            Assert.Single(_device.Played);

            beacon.UseSounds(onCourse: CueSounds.PingName, offCourse: CueSounds.TickName, behind: CueSounds.TockName);
            Run(beacon, seconds: 2);

            Assert.Single(_device.Played); // nothing with the old sound, nothing with one that is not made yet
            Assert.False(_cues.Bank.IsPrepared(CueSounds.PingName));

            making.Single()();
            Run(beacon, seconds: 0.2);
            Assert.Equal("Ping 0", Heard.Last());
        }

        [Fact]
        public void ChoosingTheSoundsItAlreadyHasChangesNothing()
        {
            int asked = 0;
            _runElsewhere = work =>
            {
                asked++;
                work();
            };
            PathBeacon beacon = SwitchedOn();
            Frame(beacon);
            int before = asked;

            beacon.UseSounds(PathBeacon.OnCourseCue, PathBeacon.OffCourseCue, PathBeacon.BehindCue);
            Frame(beacon);
            Run(beacon, seconds: 1.2);

            Assert.Equal(before, asked);
            Assert.True(_device.Played.Count >= 2);
            Assert.DoesNotContain(_logSink.Entries, entry => entry.Message.StartsWith("Path beacon sounds:", StringComparison.Ordinal));
        }

        [Fact]
        public void SoundsChosenWhileItIsOff_AreMadeOnlyWhenItIsSwitchedOn()
        {
            _cues = new CuePlayer(_device, SharedCues.NothingMadeYet());
            var making = new List<Action>();
            _runElsewhere = work => making.Add(work);
            PathBeacon beacon = SwitchedOn(); // the output is open, and its first sounds are handed away
            Assert.Single(making);
            beacon.Toggle(tracking: true);

            beacon.UseSounds(onCourse: CueSounds.PingName, offCourse: CueSounds.TickName, behind: CueSounds.TockName);
            Assert.Single(making); // off: nothing is made for a cue that is not on

            beacon.Toggle(tracking: true);
            Assert.Equal(2, making.Count);
        }

        [Fact]
        public void SoundsChosenWhileTheOutputIsStillOpening_AreMadeOnceItIsOpen_AndNotBefore()
        {
            _cues = new CuePlayer(_device, SharedCues.NothingMadeYet());
            var making = new List<Action>();
            _runElsewhere = work => making.Add(work);
            PathBeacon beacon = SwitchedOn(outputOpens: false);

            beacon.UseSounds(onCourse: CueSounds.PingName, offCourse: CueSounds.TickName, behind: CueSounds.TockName);
            Assert.Empty(making); // an output that may not open has nothing made for it

            TheOutputOpens();
            making.Single()();
            Frame(beacon);
            Assert.Equal(new[] { "Ping 0" }, Heard);
        }

        // ---- switched from the options screen (round 110) ------------------------------------------

        [Fact]
        public void TheOptionsSwitchItOnWithoutItsOwnWords_AndWithoutWritingTheChoiceAgain()
        {
            PathBeacon beacon = Create(on: false);
            PathLeads(degrees: 0, meters: 20);

            beacon.SetOn(true);
            Frame(beacon);

            Assert.True(beacon.IsOn);
            Assert.Empty(_speech.Announced); // the options screen says its own line
            Assert.Empty(_remembered);       // and its store has written the file already
            Assert.Equal(1, _output.Asked);
            Assert.Single(_device.Played);
        }

        [Fact]
        public void TheOptionsSwitchItOffWithoutItsOwnWords_AndItIsSilent()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 20);
            Frame(beacon);

            beacon.SetOn(false);
            Run(beacon, seconds: 2);

            Assert.False(beacon.IsOn);
            Assert.Empty(_speech.Announced);
            Assert.Empty(_remembered);
            Assert.Single(_device.Played);
        }

        [Fact]
        public void SetToWhatItIsAlready_NothingHappens()
        {
            PathBeacon beacon = Create(on: false);

            beacon.SetOn(false);

            Assert.Equal(0, _output.Asked);
            Assert.DoesNotContain(_logSink.Entries, entry => entry.Message.StartsWith("Path beacon"));
        }

        // ---- the rhythm --------------------------------------------------------------------------

        [Theory]
        [InlineData(60)]
        [InlineData(20)]
        [InlineData(4)]
        public void ItRepeatsAtThePaceTheDistanceToTheTurnAsksFor(double meters)
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: meters);

            Run(beacon, seconds: 4);

            double period = Placement.Place(0f, 0f, (float)meters, _cues.Coding).PeriodSeconds;
            Assert.True(_played.At.Count >= 3);
            for (int i = 1; i < _played.At.Count; i++)
            {
                double apart = (_played.At[i] - _played.At[i - 1]).TotalSeconds;
                Assert.InRange(apart, period, period + 0.02); // never early; late by less than a frame and a bit
            }
        }

        [Fact]
        public void TheNearerTheTurn_TheFaster()
        {
            PathBeacon far = Create();
            PathLeads(degrees: 0, meters: 60);
            Run(far, seconds: 3);
            int farCount = _device.Played.Count;

            PathLeads(degrees: 0, meters: 3);
            Run(far, seconds: 3);

            Assert.True(_device.Played.Count - farCount > farCount * 3);
        }

        [Fact]
        public void EverySoundIsPlacedFromAReadMadeOnItsOwnTick_AndNothingIsReadInBetween()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 30);

            for (int frame = 0; frame < 300; frame++)
            {
                int readsBefore = _reads;
                int playedBefore = _device.Played.Count;
                Frame(beacon);
                Assert.Equal(_device.Played.Count - playedBefore, _reads - readsBefore);
            }

            Assert.True(_device.Played.Count >= 5);
        }

        [Fact]
        public void ASoundFollowsWhereThePathLeadsNow_NotWhereItLedAtTheLastSound()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 30);
            Frame(beacon);

            // The corner is reached meanwhile; the next stretch leads off to the right.
            PathLeads(degrees: 80, meters: 12);
            Run(beacon, seconds: 1.2);

            Assert.Equal(new[] { "Tick 0", "Tick 80" }, Heard.Take(2));
        }

        // ---- turning ---------------------------------------------------------------------------

        [Fact]
        public void TurningOntoThePathIsHeardAtOnce_NotAtTheNextBeat()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 40, meters: 60); // far: one sound a second
            Frame(beacon);
            Assert.Equal(new[] { "Tick 40" }, Heard);

            Run(beacon, seconds: 0.3);
            Assert.Single(_device.Played);

            Turn(40); // the path key, or the arrows
            Frame(beacon);

            // The same sound, now from straight ahead, and on this very frame.
            Assert.Equal(new[] { "Tick 40", "Tick 0" }, Heard);
        }

        [Fact]
        public void ATurnThatChangesNothingToHear_MakesNoSoundOutOfTurn_AndAsksNothing()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 60, meters: 60);
            Frame(beacon);
            int reads = _reads;

            // Fifteen degrees toward the path, in small steps: still off course.
            for (int i = 0; i < 5; i++)
            {
                Turn(3);
                Frame(beacon);
            }

            Assert.Single(_device.Played);
            Assert.Equal(reads, _reads);
        }

        [Fact]
        public void AfterATurnTheBeatStartsAfresh()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 40, meters: 60);
            Frame(beacon);
            Run(beacon, seconds: 0.5);
            Turn(40);
            Frame(beacon);
            DateTime tick = _played.At.Last();

            Run(beacon, seconds: 1.2);

            Assert.Equal(3, _device.Played.Count);
            Assert.InRange((_played.At.Last() - tick).TotalSeconds, 1.0, 1.02);
        }

        [Fact]
        public void OnCourseHasSlack_SoItDoesNotFlickerAtItsEdge()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60);
            Frame(beacon);

            // What is on course and what is off it is heard as a sound out of its beat,
            // on the frame the edge is crossed: that is how these steps tell the two apart.
            Turn(-13); // the path is now 13 degrees to the right: still on course, having been on it
            Frame(beacon);
            Assert.Single(_device.Played);
            Run(beacon, seconds: 1.5);
            Assert.Equal(new[] { "Tick 0", "Tick 13" }, Heard);

            Turn(-4); // 17 degrees: off course
            Frame(beacon);
            Assert.Equal(new[] { "Tick 0", "Tick 13", "Tick 17" }, Heard);

            Turn(5); // 12 degrees: not back on course yet, having been off it
            Frame(beacon);
            Assert.Equal(3, _device.Played.Count);
            Run(beacon, seconds: 1.5);
            Assert.Equal(new[] { "Tick 0", "Tick 13", "Tick 17", "Tick 12" }, Heard);

            Turn(4); // 8 degrees: on course
            Frame(beacon);
            Assert.Equal(new[] { "Tick 0", "Tick 13", "Tick 17", "Tick 12", "Tick 8" }, Heard);
        }

        [Fact]
        public void BehindBeginsWhereTheSpokenDirectionsSayBehind_WithSlackOnTheWayBack()
        {
            Assert.Equal(120f, PathBeacon.BehindDegrees);
            Assert.StartsWith("right", NavBearingComposer.DescribeDirection(120));
            Assert.StartsWith("behind you", NavBearingComposer.DescribeDirection(121));

            PathBeacon beacon = Create();
            PathLeads(degrees: 119, meters: 60);
            Frame(beacon);
            Assert.Equal(new[] { "Tick 119" }, Heard);
            Run(beacon, seconds: 0.3);

            Turn(-6); // 125 degrees
            Frame(beacon);
            Assert.Equal(new[] { "Tick 119", "Tock 125" }, Heard);

            Turn(10); // 115 degrees: still behind, having been behind
            Run(beacon, seconds: 1.5);
            Assert.Equal(new[] { "Tick 119", "Tock 125", "Tock 115" }, Heard);

            Turn(10); // 105 degrees
            Frame(beacon);
            Assert.Equal(new[] { "Tick 119", "Tock 125", "Tock 115", "Tick 105" }, Heard);
        }

        [Fact]
        public void SoundsNeverComeCloserTogetherThanTheGap_HoweverThePlayerTurns()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60);

            // Whipping back and forth across the path, a new side every frame.
            for (int frame = 0; frame < 240; frame++)
            {
                Turn(frame % 2 == 0 ? 50 : -50);
                Frame(beacon);
            }

            Assert.True(_played.At.Count >= 10);
            for (int i = 1; i < _played.At.Count; i++)
            {
                Assert.True(_played.At[i] - _played.At[i - 1] >= PathBeacon.MinimumGap);
            }
        }

        // ---- height ----------------------------------------------------------------------------

        [Fact]
        public void OnTheLastStretchATargetAboveIsARisingSound_AndOneBelowAFallingOne()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 6, up: 4, isTarget: true);
            Frame(beacon);
            PathLeads(degrees: 0, meters: 6, up: -4, isTarget: true);
            Run(beacon, seconds: 0.5);

            PlacedCue above = Placement.Place(0f, 4f, 6f, _cues.Coding);
            PlacedCue below = Placement.Place(0f, -4f, 6f, _cues.Coding);
            Assert.Equal(CueGlide.Rising, above.Glide);
            Assert.Equal(CueGlide.Falling, below.Glide);
            Assert.Same(_cues.Cue(CueSounds.TickName).Samples(above.Glide, above.Darkness, above.Lowering), _device.Buffers[_device.Played[0].Buffer - 1]);
            Assert.Same(_cues.Cue(CueSounds.TickName).Samples(below.Glide, below.Darkness, below.Lowering), _device.Buffers[_device.Played[1].Buffer - 1]);
        }

        [Fact]
        public void ACornerOfThePathIsAlwaysSaidLevel()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 6, up: 4, isTarget: false);

            Frame(beacon);

            PlacedCue level = Placement.Place(0f, 0f, 6f, _cues.Coding);
            Assert.Same(_cues.Cue(CueSounds.TickName).Samples(CueGlide.Level, level.Darkness, level.Lowering), _device.Buffers[_device.Played.Single().Buffer - 1]);
            Assert.Equal(0f, _device.Played.Single().Up, 3);
        }

        // ---- silence ---------------------------------------------------------------------------

        [Fact]
        public void WithNothingToPointAtItIsSilent_AndAsksAgainOnlyNowAndThen()
        {
            PathBeacon beacon = Create();
            _point = null; // arrived, or the target left the scene

            Run(beacon, seconds: 2);

            Assert.Empty(_device.Played);
            Assert.InRange(_reads, 4, 5); // at once, then every half second
        }

        [Fact]
        public void WhenThereIsSomethingToPointAtAgain_ItSoundsWithinHalfASecond()
        {
            PathBeacon beacon = Create();
            _point = null;
            Run(beacon, seconds: 1);

            PathLeads(degrees: 0, meters: 60);
            Run(beacon, seconds: 0.55);

            Assert.Single(_device.Played);
        }

        [Fact]
        public void SilencedItPlaysNothingAndAsksNothing_AndTheNextSoundComesAtOnce()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60);
            Frame(beacon);
            int reads = _reads;

            // A screen has the keys for two seconds: the game's side calls Silence and no Tick.
            for (int i = 0; i < 120; i++)
            {
                _clock.Advance(TimeSpan.FromMilliseconds(1000.0 / 60));
                beacon.Silence();
            }

            Assert.Single(_device.Played);
            Assert.Equal(reads, _reads);

            Frame(beacon);
            Assert.Equal(2, _device.Played.Count);
        }

        [Fact]
        public void ANewTargetIsHeardAtOnce()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60);
            Frame(beacon);
            Run(beacon, seconds: 0.3);
            Assert.Single(_device.Played);

            PathLeads(degrees: 90, meters: 10);
            Frame(beacon, key: "another door");

            Assert.Equal(new[] { "Tick 0", "Tick 90" }, Heard);
        }

        [Fact]
        public void APoseThatIsNotANumberIsSilence_NotASoundSomewhere()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60);
            _x = float.NaN;

            Run(beacon, seconds: 1);

            Assert.Empty(_device.Played);
        }

        [Fact]
        public void AFrameWithNothingDueTakesNoMemory()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60);
            Frame(beacon);

            Allocations.TakesLessThan(1, "twenty frames with nothing due", () =>
            {
                for (int i = 0; i < 20; i++)
                {
                    _clock.Advance(TimeSpan.FromMilliseconds(1));
                    beacon.Tick(Door, _x, _y, _z, _headingX, _headingY, _read);
                }
            });

            Assert.Single(_device.Played);
        }

        // ---- the log ---------------------------------------------------------------------------

        [Fact]
        public void TheLogSaysWhatItSounds_WhenThatChanges_NotAtEverySound()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60);
            Run(beacon, seconds: 3.5); // four ticks

            Turn(-40);
            Frame(beacon);

            Turn(-100);
            Run(beacon, seconds: 0.3);

            List<string> lines = _logSink.Entries.Where(entry => entry.Message.StartsWith("Path beacon: ")).Select(entry => entry.Message).ToList();
            Assert.Equal(
                new[]
                {
                    "Path beacon: on course, the path straight ahead, 60 m.",
                    "Path beacon: off course, the path 40 degrees to the right, 60 m.",
                    "Path beacon: behind, the path 140 degrees to the right, 60 m.",
                },
                lines);
            Assert.All(_logSink.Entries.Where(entry => entry.Message.StartsWith("Path beacon: ")), entry => Assert.Equal(BannerlordAccess.Abstractions.LogLevel.Debug, entry.Level));
            Assert.Equal(6, _device.Played.Count);
        }

        [Fact]
        public void AfterASilenceTheLogSaysAgainWhatItSounds()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: -30, meters: 8);
            Frame(beacon);
            beacon.Silence();
            _clock.Advance(TimeSpan.FromSeconds(1));
            Frame(beacon);

            Assert.Equal(
                2,
                _logSink.Entries.Count(entry => entry.Message == "Path beacon: off course, the path 30 degrees to the left, 8 m."));
        }

        // ---- the switch ------------------------------------------------------------------------

        [Fact]
        public void OffItPlaysNothingAndAsksNothing()
        {
            PathBeacon beacon = Create(on: false);
            PathLeads(degrees: 0, meters: 20);

            Run(beacon, seconds: 2);

            Assert.False(beacon.IsOn);
            Assert.Empty(_device.Played);
            Assert.Equal(0, _reads);
            Assert.Equal(0, _output.Asked);
        }

        [Fact]
        public void SwitchedOn_ItSaysSo_OpensTheSoundOutput_IsRemembered_AndSounds()
        {
            PathBeacon beacon = SwitchedOn();

            Assert.True(beacon.IsOn);
            Assert.Equal("Path beacon on.", LastSpoken);
            Assert.Equal(AnnouncementPriority.Interrupt, _speech.Announced.Last().Priority);
            Assert.Equal(1, _output.Asked);
            Assert.Equal(new[] { true }, _remembered);

            Frame(beacon);
            Assert.Single(_device.Played);
        }

        [Fact]
        public void SwitchedOnWithNothingTracked_ItSaysHowToMakeItSound()
        {
            PathBeacon beacon = Create(on: false);

            beacon.Toggle(tracking: false);

            Assert.Equal("Path beacon on. Choose a target and press Equals to track it.", LastSpoken);
        }

        /// <summary>Round 153: the key it names is the player's.</summary>
        [Fact]
        public void SwitchedOnWithNothingTracked_ItNamesThePlayersKeyToTrack()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices.With(SceneActions.Track.Slots[0], KeyChord.Ctrl(Key.T)));
            PathBeacon beacon = Create(on: false, keys: keys);

            beacon.Toggle(tracking: false);

            Assert.Equal("Path beacon on. Choose a target and press Ctrl plus T to track it.", LastSpoken);
        }

        /// <summary>Round 153: where tracking has no key, there is no key to name.</summary>
        [Fact]
        public void SwitchedOnWithNothingTracked_AndNoKeyToTrack_ItSaysOnlyThatItIsOn()
        {
            var keys = new KeyBindings(KeyActions.All);
            keys.Choose(keys.Choices.WithNoKey(SceneActions.Track.Slots[0]));
            PathBeacon beacon = Create(on: false, keys: keys);

            beacon.Toggle(tracking: false);

            Assert.Equal("Path beacon on.", LastSpoken);
        }

        [Fact]
        public void SwitchedOff_ItSaysSo_IsRemembered_AndIsSilent()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 20);
            Frame(beacon);

            beacon.Toggle(tracking: true);
            Run(beacon, seconds: 2);

            Assert.False(beacon.IsOn);
            Assert.Equal("Path beacon off.", LastSpoken);
            Assert.Equal(new[] { false }, _remembered);
            Assert.Single(_device.Played);
        }

        [Fact]
        public void UntilTheSoundOutputIsOpenNothingIsPlayedOrAsked()
        {
            PathBeacon beacon = SwitchedOn(outputOpens: false);
            Run(beacon, seconds: 1);
            Assert.Empty(_device.Played);
            Assert.Equal(0, _reads);

            TheOutputOpens();
            Frame(beacon);
            Assert.Single(_device.Played);
        }

        /// <summary>The owner's word in round 175: a failed opening counts for that session alone.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ASoundOutputThatDoesNotOpen_SwitchesItOffForThisSession_AndTheChoiceStays(bool onFromTheSettings)
        {
            _output.StillOpening = true;
            PathBeacon beacon = onFromTheSettings ? Create(on: true) : SwitchedOn(outputOpens: false);

            _output.Ends(opened: false); // the sound check has said why

            Assert.False(beacon.IsOn);
            Assert.Equal(onFromTheSettings ? new bool[0] : new[] { true }, _remembered);
            Assert.Contains(_logSink.Entries, entry => entry.Level == BannerlordAccess.Abstractions.LogLevel.Warning
                && entry.Message == "Path beacon off for this session: the sound output did not open.");
        }

        [Fact]
        public void WhenAskingForTheSoundOutputThrows_ItIsSwitchedOffAgain_AsWhenTheOutputDoesNotOpen()
        {
            _output.ThrowOnAsking = new InvalidOperationException("no thread for the opening");
            PathBeacon beacon = Create(on: false);
            PathLeads(degrees: 0, meters: 20);

            Assert.Throws<InvalidOperationException>(() => beacon.Toggle(tracking: true));

            // Left on, it would ask again on every frame, or wait for good for an answer that never comes.
            Assert.False(beacon.IsOn);
            Assert.Equal(new[] { true }, _remembered);
            Assert.Contains(_logSink.Entries, entry => entry.Level == BannerlordAccess.Abstractions.LogLevel.Warning
                && entry.Message == "Path beacon off for this session: the sound output did not open.");

            // Switched on again, it asks again.
            _output.ThrowOnAsking = null;
            beacon.Toggle(tracking: true);
            Frame(beacon);
            Assert.Equal(2, _output.Asked);
            Assert.Single(_device.Played);
        }

        [Fact]
        public void OnFromTheSettings_TheSoundOutputIsOpenedAtItsFirstUse_AndOnlyOnce()
        {
            PathBeacon beacon = Create(on: true, ready: false);
            PathLeads(degrees: 0, meters: 20);
            Assert.Equal(0, _output.Asked); // nothing is loaded until it is needed

            beacon.EnsureOutput();
            beacon.EnsureOutput();
            Frame(beacon);

            Assert.Equal(1, _output.Asked);
            Assert.Single(_device.Played);
            Assert.Empty(_speech.Announced);
            Assert.Empty(_remembered);
        }

        [Fact]
        public void Off_AskedToOpenTheSoundOutput_ItOpensNothing()
        {
            // Nothing is loaded until the player switches a cue on.
            PathBeacon beacon = Create(on: false);

            beacon.EnsureOutput();

            Assert.Equal(0, _output.Asked);
        }

        [Fact]
        public void SwitchedOffWhileTheOutputIsStillOpening_ItStaysOff()
        {
            PathBeacon beacon = SwitchedOn(outputOpens: false);
            beacon.Toggle(tracking: true);

            TheOutputOpens();
            Run(beacon, seconds: 1);

            Assert.False(beacon.IsOn);
            Assert.Empty(_device.Played);
            Assert.Equal(new[] { true, false }, _remembered);
        }

        [Fact]
        public void SwitchedOffWhileTheOutputIsStillOpening_AnOutputThatDoesNotOpenIsNoLongerItsConcern()
        {
            PathBeacon beacon = SwitchedOn(outputOpens: false);
            beacon.Toggle(tracking: true);

            _output.Ends(opened: false);

            // It was off already: the choice is not written again, and the beacon warns of nothing.
            Assert.False(beacon.IsOn);
            Assert.Equal(new[] { true, false }, _remembered);
            Assert.DoesNotContain(_logSink.Entries, entry => entry.Level == BannerlordAccess.Abstractions.LogLevel.Warning);
        }

        [Fact]
        public void TheSoundsAreMadeWhenItIsSwitchedOn_NotAtTheFirstTurn()
        {
            _cues = new CuePlayer(_device, SharedCues.NothingMadeYet());
            PathBeacon beacon = Create(on: false);
            Assert.False(_cues.Bank.IsPrepared(PathBeacon.OffCourseCue));

            beacon.Toggle(tracking: true);

            Assert.True(_cues.Bank.IsPrepared(PathBeacon.OnCourseCue));
            Assert.True(_cues.Bank.IsPrepared(PathBeacon.OffCourseCue));
            Assert.True(_cues.Bank.IsPrepared(PathBeacon.BehindCue));
        }

        [Fact]
        public void TheSoundsAreMadeAwayFromTheGamesThread_AndUntilTheyAreThereItIsSilent()
        {
            _cues = new CuePlayer(_device, SharedCues.NothingMadeYet());
            Action? making = null;
            _runElsewhere = work => making = work;

            PathBeacon beacon = SwitchedOn();
            Run(beacon, seconds: 1);

            // Nothing was made on the thread that ticks, nothing asked, nothing played.
            Assert.NotNull(making);
            Assert.False(_cues.Bank.IsPrepared(PathBeacon.OnCourseCue));
            Assert.Empty(_device.Played);
            Assert.Equal(0, _reads);

            making!();
            Frame(beacon);

            Assert.Single(_device.Played);
        }

        [Fact]
        public void SoundsThatCannotBeMadeAreLogged_AndItStaysSilent()
        {
            var unplayable = new CueCoding { LoudnessLkfs = 20 }; // far beyond full scale: every cue is refused
            _cues = new CuePlayer(_device, new CueBank(unplayable));

            PathBeacon beacon = SwitchedOn();
            Run(beacon, seconds: 1);

            Assert.Empty(_device.Played);
            Assert.Contains(_logSink.Entries, entry => entry.Level == BannerlordAccess.Abstractions.LogLevel.Error
                && entry.Message.StartsWith("The path beacon's sounds could not be made; it stays silent." + Environment.NewLine, StringComparison.Ordinal));
        }

        [Fact]
        public void SwitchedOnAgainLater_TheSoundsAreThereToo()
        {
            // Switched off while the output was opening, so nothing was made then.
            _cues = new CuePlayer(_device, SharedCues.NothingMadeYet());
            PathBeacon beacon = SwitchedOn(outputOpens: false);
            beacon.Toggle(tracking: true);
            TheOutputOpens();
            Assert.False(_cues.Bank.IsPrepared(PathBeacon.OffCourseCue));

            beacon.Toggle(tracking: true);

            Assert.True(_cues.Bank.IsPrepared(PathBeacon.OffCourseCue));
            Frame(beacon);
            Assert.Single(_device.Played);
        }

        [Fact]
        public void SwitchedOnFromTheOptionsWithTheOutputOpen_TheSoundsAreMadeToo()
        {
            // The output opened for a beacon that had been switched off meanwhile, so nothing was made then.
            _cues = new CuePlayer(_device, SharedCues.NothingMadeYet());
            PathBeacon beacon = SwitchedOn(outputOpens: false);
            beacon.Toggle(tracking: true);
            TheOutputOpens();
            Assert.False(_cues.Bank.IsPrepared(PathBeacon.OffCourseCue));

            beacon.SetOn(true);

            Assert.True(_cues.Bank.IsPrepared(PathBeacon.OffCourseCue));
            Assert.Equal(1, _output.Asked);
            Frame(beacon);
            Assert.Single(_device.Played);
        }

        // ---- the stage (round 111) -----------------------------------------------------------------

        [Fact]
        public void WhileSomethingThePlayerAskedForHasTheStage_TheBeaconRests_AndReadsNoCourse()
        {
            // Standing guidance is the lowest rank: a sweep the player asks for goes before it.
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 20);
            Frame(beacon);
            Assert.Single(_device.Played);
            int reads = _reads;

            _director.Take(SoundRank.Asked, TimeSpan.FromSeconds(3));
            Run(beacon, seconds: 2.5);

            Assert.Single(_device.Played);
            Assert.Equal(reads, _reads);
        }

        [Fact]
        public void WhenTheStageIsFreeAgain_TheBeaconsNextSoundComesOnThatFrame_NotAtItsOldBeat()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60); // far: about a second from one sound to the next
            Frame(beacon);
            _director.Take(SoundRank.Asked, TimeSpan.FromSeconds(10));
            Run(beacon, seconds: 0.5);
            Assert.Single(_device.Played);

            _director.Release(SoundRank.Asked);
            Frame(beacon);

            Assert.Equal(2, _device.Played.Count);
        }

        [Fact]
        public void AHoldThatRunsOut_FreesTheBeaconByItself()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 60);
            Frame(beacon);

            _director.Take(SoundRank.Asked, TimeSpan.FromSeconds(0.5));
            Run(beacon, seconds: 0.4);
            Assert.Single(_device.Played);

            Run(beacon, seconds: 0.2);
            Assert.Equal(2, _device.Played.Count);
        }

        [Fact]
        public void ItsOwnRankSilencesNothing_GuidanceTakingTheStageLeavesTheBeaconSounding()
        {
            PathBeacon beacon = Create();
            PathLeads(degrees: 0, meters: 2); // near: six sounds a second
            _director.Take(SoundRank.Guidance, TimeSpan.FromSeconds(10));

            Run(beacon, seconds: 1);

            Assert.True(_device.Played.Count >= 5);
        }
    }
}
