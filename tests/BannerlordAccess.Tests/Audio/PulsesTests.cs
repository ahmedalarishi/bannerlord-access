using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// Pulses (round 144, the rest of step 3 of the sound engine): each thing near the
    /// player repeats its kind's sound by itself, for as long as pulses are switched on.
    /// The third of the mod's sound systems, and the lowest rank on its one stage.
    ///
    /// When a thing sounds is <see cref="PulseBeat"/>'s, and which things sound is
    /// <see cref="PulseChoice"/>'s; each has its own tests. Here: what is played and from
    /// where, how often the scene is read, when pulses rest, and the director's voices.
    ///
    /// The tests run on the pace that pulses start with (<see cref="PulsePace"/>), unless
    /// one chooses another calm pace: an enemy repeats the faster the nearer they are, and
    /// whoever and whatever is no enemy keeps the calm pace, all of them the very same and
    /// each on a beat of their own (rounds 145 to 149). So somebody who is put without a
    /// side is an enemy: they sound often, and their pace says how near they are. Where
    /// anybody else is put, a test lasts as long as the calm pace needs (<see cref="ACalmRound"/>).
    /// </summary>
    public class PulsesTests
    {
        private const double FrameSeconds = 1.0 / 60;

        private readonly FakeAudioDevice _device = new FakeAudioDevice();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly FakeClock _clock = new FakeClock();
        private readonly SoundDirector _director;
        private readonly PlayedSounds _played;
        private readonly FakeSoundOutput _output;
        private readonly List<string> _order = new List<string>();
        private readonly Dictionary<string, SweepThing> _things = new Dictionary<string, SweepThing>();
        private readonly List<string[]> _reads = new List<string[]>();
        private readonly List<bool> _remembered = new List<bool>();
        private readonly DateTime _began;
        private CuePlayer _cues;

        /// <summary>Where pulses have their sounds made: at once here, unless a test holds it back.</summary>
        private Action<Action> _runElsewhere = work => work();
        private int _looks;
        private bool _playerCannotBeRead;
        private bool _lookCannotReadThePlayer;
        private Exception? _lookThrows;
        private Exception? _readThrows;

        // The listener: at the origin, on the ground, heading north.
        private ListenerPose _listener = new ListenerPose(0f, 0f, 0f, 0f, 1f);

        public PulsesTests()
        {
            _director = new SoundDirector(_clock);
            _cues = new CuePlayer(_device, SharedCues.Bank);
            _output = new FakeSoundOutput(_device);
            _played = new PlayedSounds(_device, _clock);
            _began = _clock.UtcNow;
        }

        private Pulses Create(bool on = true)
        {
            return new Pulses(
                _cues,
                new LogService(_logSink),
                _clock,
                _output.EnsureOpen,
                _director,
                on,
                _remembered.Add,
                work => _runElsewhere(work));
        }

        /// <summary>Pulses that are on, with the sound output open and their sounds made.</summary>
        private Pulses Sounding()
        {
            Pulses pulses = Create();
            pulses.EnsureOutput();
            return pulses;
        }

        /// <summary>
        /// A thing so many meters away, so many degrees clockwise from where the listener
        /// heads now. Without a kind it is an enemy: theirs is the pace that goes by the distance.
        /// </summary>
        private void Put(string id, double meters, SweepKind? kind = null, double degrees = 0)
        {
            double heading = Math.Atan2(_listener.HeadingX, _listener.HeadingY);
            double radians = heading + degrees * Math.PI / 180.0;
            if (!_things.ContainsKey(id))
            {
                _order.Add(id);
            }

            _things[id] = new SweepThing(
                id,
                kind ?? SweepKind.Hostile,
                _listener.X + (float)(Math.Sin(radians) * meters),
                _listener.Y + (float)(Math.Cos(radians) * meters),
                _listener.Z);
        }

        private void Remove(string id)
        {
            _things.Remove(id);
            _order.Remove(id);
        }

        private PulseScene? Look()
        {
            _looks++;
            if (_lookThrows != null)
            {
                throw _lookThrows;
            }

            return _playerCannotBeRead || _lookCannotReadThePlayer
                ? null
                : new PulseScene(_listener, _order.Select(id => _things[id]).ToList());
        }

        private PulseScene? Read(IReadOnlyList<string> ids)
        {
            _reads.Add(ids.ToArray());
            if (_readThrows != null)
            {
                throw _readThrows;
            }

            return _playerCannotBeRead
                ? null
                : new PulseScene(_listener, ids.Where(_things.ContainsKey).Select(id => _things[id]).ToList());
        }

        /// <summary>One frame of the game, a sixtieth of a second by default.</summary>
        private void Frame(Pulses pulses, double seconds = FrameSeconds)
        {
            _played.Frame(TimeSpan.FromTicks((long)Math.Round(seconds * TimeSpan.TicksPerSecond)), () => pulses.Tick(Look, Read));
        }

        private void Run(Pulses pulses, double seconds)
        {
            int frames = (int)Math.Round(seconds / FrameSeconds);
            for (int i = 0; i < frames; i++)
            {
                Frame(pulses);
            }
        }

        /// <summary>Frames up to and with the next look at the scene: the one after it is a quarter of a second away.</summary>
        private void RunToTheNextLook(Pulses pulses)
        {
            int looks = _looks;
            for (int frame = 0; _looks == looks; frame++)
            {
                Assert.True(frame < 60, "no look at the scene in a second");
                Frame(pulses);
            }
        }

        /// <summary>When each sound was played, in seconds after the test began.</summary>
        private List<double> Times => _played.At.Select(at => (at - _began).TotalSeconds).ToList();

        /// <summary>Which cue each sound was.</summary>
        private List<string> Cues => Enumerable.Range(0, _device.Played.Count).Select(_played.CueOf).ToList();

        /// <summary>Where each sound came from, in whole degrees clockwise from straight ahead.</summary>
        private List<int> Heard => Enumerable.Range(0, _device.Played.Count).Select(_played.DegreesOf).ToList();

        private IEnumerable<string> Logged(LogLevel level) => _logSink.Entries.Where(entry => entry.Level == level).Select(entry => entry.Message);

        /// <summary>The distance at which an enemy repeats every 0.4 seconds: halfway from near to far, each doubling counting the same.</summary>
        private static readonly double Halfway = Math.Sqrt(2.0 * 60.0);

        /// <summary>Long enough for a look and then one sound of everybody who keeps the calm pace, whatever their share of it.</summary>
        private static readonly double ACalmRound = Pulses.LookEvery.TotalSeconds + PulsePace.CalmSeconds + 3 * FrameSeconds;

        // ---- the pace of people who are no enemies (rounds 145 to 147) -----------------------------

        /// <summary>A gap between two sounds is the time between their beats, give or take the frame each was played in.</summary>
        private static void AssertGap(double expected, double gap)
        {
            Assert.InRange(gap, expected - FrameSeconds - 1e-3, expected + FrameSeconds + 1e-3);
        }

        /// <summary>How long after the look that first saw them someone's first sound is due: their share of the calm pace.</summary>
        private static double FirstBeat(string id) => IdentityShare.Of(id) * PulsePace.CalmSeconds;

        /// <summary>When the sounds from one direction were played, in seconds after the test began.</summary>
        private List<double> TimesFrom(int degrees)
        {
            List<double> times = Times;
            List<int> heard = Heard;
            return Enumerable.Range(0, times.Count).Where(index => heard[index] == degrees).Select(index => times[index]).ToList();
        }

        /// <summary>
        /// Someone's sounds came when their beat says: the first after their share of
        /// the calm pace, counted from the look that first saw them, and then one every
        /// such pace, each in the first frame after it was due. One that fell on another
        /// sound of its kind came forty milliseconds after that one, and its beat stayed where it was.
        /// </summary>
        private void AssertOnTheirOwnBeat(string id, List<double> theirs, double seenAt, int atLeast)
        {
            Assert.True(theirs.Count >= atLeast, $"{id} sounded {theirs.Count} times");
            double held = PulseBeat.Apart.TotalSeconds + FrameSeconds;
            for (int sound = 0; sound < theirs.Count; sound++)
            {
                double due = seenAt + FirstBeat(id) + sound * PulsePace.CalmSeconds;
                Assert.InRange(theirs[sound], due - 1e-6, due + FrameSeconds + held + 1e-6);
            }
        }

        [Fact]
        public void Pulses_start_with_the_calm_pace()
        {
            var pulses = new Pulses(_cues, new LogService(_logSink), _clock, _output.EnsureOpen, _director);

            Assert.Same(PulsePace.Calm, pulses.Pace);
        }

        [Theory]
        [InlineData(NavTargetCategories.Neutral)]
        [InlineData(NavTargetCategories.Friendly)]
        public void Someone_who_is_no_enemy_sounds_at_the_calm_pace_however_near_they_stand(string category)
        {
            Put("one", 2, SweepKind.Of(category)); // as near as the distance code goes: an enemy there sounds six times a second
            Pulses pulses = Sounding();

            Run(pulses, 4 * PulsePace.CalmSeconds);

            // The first look is in the first frame. The first sound comes after this
            // person's share of the pace, and not at once as until round 146; then one
            // every one and a half seconds. Worked out apart from the mod's code: the first after 1.006.
            Assert.InRange(FirstBeat("one"), 1.005, 1.007);
            Assert.Equal(4, Times.Count);
            for (int sound = 0; sound < Times.Count; sound++)
            {
                double due = FrameSeconds + FirstBeat("one") + sound * PulsePace.CalmSeconds;
                Assert.InRange(Times[sound], due - 1e-6, due + FrameSeconds + 1e-6);
            }
        }

        [Fact]
        public void An_enemy_beside_a_townsman_still_goes_by_how_near_they_are()
        {
            Put("townsman", 2, SweepKind.Neutral, degrees: -90);
            Put("enemy", 2, SweepKind.Hostile, degrees: 90);
            Pulses pulses = Sounding();

            Run(pulses, 2 * PulsePace.CalmSeconds - 0.5);

            Assert.Equal(2, Cues.Count(cue => cue == CueSounds.CooName));
            Assert.InRange(Cues.Count(cue => cue == CueSounds.GrowlName), 13, 16); // every 0.16 seconds, for two and a half
        }

        /// <summary>Round 149: a seat or a door right beside the player said itself six times a second, and a town is full of them.</summary>
        [Fact]
        public void A_thing_sounds_at_the_calm_pace_however_near_it_is()
        {
            Put("one", 2, SweepKind.Thing);
            Pulses pulses = Sounding();
            pulses.SetOn(SweepKind.Thing, true);

            Run(pulses, 4 * PulsePace.CalmSeconds);

            Assert.Equal(4, Times.Count);
            Assert.All(Cues, cue => Assert.Equal(CueSounds.PingName, cue));
            for (int sound = 1; sound < Times.Count; sound++)
            {
                AssertGap(PulsePace.CalmSeconds, Times[sound] - Times[sound - 1]);
            }
        }

        [Fact]
        public void Four_who_are_no_enemies_each_sound_on_a_beat_of_their_own_and_take_no_turns()
        {
            Put("left", 3, SweepKind.Neutral, degrees: -90);
            Put("ahead", 4, SweepKind.Friendly, degrees: 0);
            Put("right", 5, SweepKind.Neutral, degrees: 90);
            Put("behind", 6, SweepKind.Neutral, degrees: 180);
            Pulses pulses = Sounding();

            Run(pulses, 3 * PulsePace.CalmSeconds);

            // Everyone three times in four and a half seconds, each by their own beat.
            Assert.Equal(12, Times.Count);
            foreach ((string id, int degrees) in new[] { ("left", -90), ("ahead", 0), ("right", 90), ("behind", 180) })
            {
                List<double> theirs = TimesFrom(degrees);
                Assert.Equal(3, theirs.Count);
                AssertOnTheirOwnBeat(id, theirs, seenAt: FrameSeconds, atLeast: 3);
            }

            // Not nearest first and a quarter of a bar apart, as round 145 played them: in
            // the order their own beats fall, at 0.379, 0.805, 1.032 and 1.105 seconds. And
            // since everybody keeps the same pace, in that order at every round.
            Assert.Equal(new[] { 0, 90, -90, 180, 0, 90, -90, 180, 0, 90, -90, 180 }, Heard);
        }

        /// <summary>Two townspeople whose shares are nearly the same: less than 2 milliseconds of a round apart.</summary>
        private void PutTwoWhoBeginTogether()
        {
            Put("agent:3", 3, SweepKind.Neutral, degrees: -90);
            Put("agent:84", 6, SweepKind.Neutral, degrees: 180);
            Assert.InRange((IdentityShare.Of("agent:84") - IdentityShare.Of("agent:3")) * PulsePace.CalmSeconds, 0.001, 0.003);
        }

        [Fact]
        public void Two_who_begin_together_sound_as_a_double_at_every_round()
        {
            // The owner's choice by ear, round 147. A pace of each person's own took such
            // two apart, and the round that comes back the same sounded more natural.
            PutTwoWhoBeginTogether();
            Pulses pulses = Sounding();

            Run(pulses, 4 * PulsePace.CalmSeconds);

            List<double> one = TimesFrom(-90), other = TimesFrom(180);
            Assert.Equal(4, one.Count);
            Assert.Equal(4, other.Count);
            for (int round = 0; round < 4; round++)
            {
                // The second waits the forty milliseconds that lie between two sounds of one kind, round after round.
                Assert.InRange(other[round] - one[round], PulseBeat.Apart.TotalSeconds - 1e-6, PulseBeat.Apart.TotalSeconds + FrameSeconds + 1e-6);
            }
        }

        [Fact]
        public void After_a_rest_everyone_who_is_no_enemy_starts_afresh_by_their_own_share()
        {
            Put("near", 3, SweepKind.Neutral, degrees: -90);
            Put("far", 9, SweepKind.Neutral, degrees: 90);
            Pulses pulses = Sounding();
            Run(pulses, 0.7);
            pulses.Rest();
            int before = Times.Count;
            double rested = (_clock.UtcNow - _began).TotalSeconds;

            Run(pulses, 2.5);

            // Nobody at once, and nobody on the beat they had: each after their own share,
            // counted from the first look after the rest. The far one's share is the smaller.
            Assert.Equal(0, before); // neither had sounded yet: their first beats were still ahead
            Assert.Equal(new[] { 90, -90 }, Heard);
            AssertOnTheirOwnBeat("far", TimesFrom(90), seenAt: rested + FrameSeconds, atLeast: 1);
            AssertOnTheirOwnBeat("near", TimesFrom(-90), seenAt: rested + FrameSeconds, atLeast: 1);
        }

        [Fact]
        public void Another_calm_pace_holds_from_each_persons_next_beat()
        {
            // The options screen's row for the calm pace. He is of the same sort of pace
            // as before, so nothing starts afresh: the beat that was laid comes when it
            // was due, and from it on he keeps the new pace.
            Put("townsman", 2, SweepKind.Neutral);
            Pulses pulses = Sounding();
            Run(pulses, 1.0);
            Assert.Single(Times);

            pulses.Pace = new PulsePace(1.0);
            Run(pulses, 5.0);

            Assert.InRange(Times.Count, 5, 6);
            AssertGap(PulsePace.CalmSeconds, Times[1] - Times[0]);
            for (int sound = 2; sound < Times.Count; sound++)
            {
                AssertGap(1.0, Times[sound] - Times[sound - 1]);
            }
        }

        [Fact]
        public void Whoever_comes_after_another_calm_pace_was_chosen_starts_by_their_share_of_that_one()
        {
            Pulses pulses = Sounding();
            Run(pulses, 0.5);
            pulses.Pace = new PulsePace(1.0);
            Put("townsman", 2, SweepKind.Neutral);
            RunToTheNextLook(pulses);
            double seen = (_clock.UtcNow - _began).TotalSeconds;

            Run(pulses, 1);

            double due = seen + IdentityShare.Of("townsman") * 1.0;
            Assert.InRange(Assert.Single(Times), due - 1e-6, due + FrameSeconds + 1e-6);
        }

        [Fact]
        public void Someone_who_turns_into_an_enemy_goes_by_the_distance_from_the_next_look_and_not_from_their_next_calm_beat()
        {
            // An arena's fighters are neutral until the player joins a round.
            Put("fighter", 2, SweepKind.Neutral);
            Pulses pulses = Sounding();
            Run(pulses, FirstBeat("fighter") + 0.1);
            Assert.Single(Times);

            Put("fighter", 2, SweepKind.Hostile);
            RunToTheNextLook(pulses);
            double seen = (_clock.UtcNow - _began).TotalSeconds;
            Run(pulses, 1);

            // Afresh, by their share of the 0.16 seconds of an enemy so near. The calm beat
            // would have come more than a second after that look.
            double due = seen + IdentityShare.Of("fighter") * 0.16;
            Assert.InRange(Times[1], due - 1e-6, due + FrameSeconds + 1e-6);
            Assert.Equal(1 + 6, Times.Count);
            Assert.All(Gaps(Times.Skip(1).ToList()), gap => AssertGap(0.16, gap));
            Assert.All(Cues.Skip(1), cue => Assert.Equal(CueSounds.GrowlName, cue));
        }

        [Fact]
        public void An_enemy_who_is_none_any_more_starts_on_a_calm_beat_of_their_own_at_the_next_look()
        {
            // The same fighter as the round ends.
            Put("fighter", 2, SweepKind.Hostile);
            Pulses pulses = Sounding();
            Run(pulses, 1);

            Put("fighter", 2, SweepKind.Neutral);
            RunToTheNextLook(pulses);
            double seen = (_clock.UtcNow - _began).TotalSeconds;
            int before = _device.Played.Count;
            Run(pulses, 2 * PulsePace.CalmSeconds);

            // Not on the beat of the distance, which would have come within 0.16 seconds.
            AssertOnTheirOwnBeat("fighter", Times.Skip(before).ToList(), seenAt: seen, atLeast: 2);
            Assert.All(Cues.Skip(before), cue => Assert.Equal(CueSounds.CooName, cue));
        }

        // ---- what is played ------------------------------------------------------------------------

        [Fact]
        public void An_enemy_near_the_player_repeats_their_sound_at_the_pace_of_the_distance()
        {
            Put("enemy", Halfway, degrees: 40);
            Pulses pulses = Sounding();

            Run(pulses, 4);

            // The first look is in the first frame; the first sound comes after the
            // enemy's own share of their period, and then one every 0.4 seconds, each in
            // the first frame after it is due.
            double first = FrameSeconds + IdentityShare.Of("enemy") * 0.4;
            List<double> times = Times;
            Assert.InRange(times.Count, 9, 10);
            for (int index = 0; index < times.Count; index++)
            {
                double due = first + index * 0.4;
                Assert.InRange(times[index], due - 1e-6, due + FrameSeconds + 1e-6);
            }

            Assert.All(Cues, cue => Assert.Equal(CueSounds.GrowlName, cue));
            Assert.All(Heard, degrees => Assert.Equal(40, degrees));
        }

        [Fact]
        public void Each_kind_of_person_has_its_own_sound_and_things_are_silent_at_first()
        {
            Put("enemy", 10, SweepKind.Hostile, degrees: -90);
            Put("friend", 10, SweepKind.Friendly, degrees: 0);
            Put("townsman", 10, SweepKind.Neutral, degrees: 90);
            Put("door", 3, SweepKind.Thing, degrees: 180);
            Pulses pulses = Sounding();

            Run(pulses, 2);

            var cueFrom = Enumerable.Range(0, _device.Played.Count)
                .Select(index => (Degrees: _played.DegreesOf(index), Cue: _played.CueOf(index)))
                .Distinct()
                .OrderBy(pair => pair.Degrees)
                .ToList();
            Assert.Equal(
                new[] { (-90, CueSounds.GrowlName), (0, CueSounds.ChimeName), (90, CueSounds.CooName) },
                cueFrom);
        }

        [Fact]
        public void Things_pulse_once_their_kind_is_switched_on()
        {
            Put("door", 3, SweepKind.Thing, degrees: 180);
            Pulses pulses = Sounding();
            Assert.False(pulses.IsOnFor(SweepKind.Thing));
            Run(pulses, ACalmRound);
            Assert.Empty(_device.Played);

            pulses.SetOn(SweepKind.Thing, true);
            Run(pulses, ACalmRound);

            Assert.True(pulses.IsOnFor(SweepKind.Thing));
            Assert.NotEmpty(_device.Played);
            Assert.All(Cues, cue => Assert.Equal(CueSounds.PingName, cue));
        }

        [Fact]
        public void A_kind_that_is_switched_off_falls_silent_and_the_others_go_on()
        {
            Put("enemy", 5, SweepKind.Hostile, degrees: -90);
            Put("townsman", 5, SweepKind.Neutral, degrees: 90);
            Pulses pulses = Sounding();
            Run(pulses, ACalmRound);
            Assert.Contains(CueSounds.CooName, Cues);

            pulses.SetOn(SweepKind.Neutral, false);
            int before = _device.Played.Count;
            Run(pulses, ACalmRound);

            Assert.False(pulses.IsOnFor(SweepKind.Neutral));
            List<string> after = Cues.Skip(before).ToList();
            Assert.NotEmpty(after);
            Assert.All(after, cue => Assert.Equal(CueSounds.GrowlName, cue));
        }

        [Fact]
        public void A_sound_comes_from_where_its_thing_is_as_it_plays_and_as_the_listener_stands_then()
        {
            Put("enemy", 2, degrees: 90); // a beat every 0.16 seconds, more often than a look
            Pulses pulses = Sounding();
            Run(pulses, 0.5);
            Assert.Equal(new[] { 90 }, Heard.Distinct());

            // They walk around the listener between two sounds, and no look comes before the next one.
            RunToTheNextLook(pulses);
            int looks = _looks;
            int before = _device.Played.Count;
            Put("enemy", 2, degrees: -30);
            Run(pulses, 0.2);
            Assert.Equal(looks, _looks);
            Assert.Equal(new[] { -30 }, Heard.Skip(before).Distinct());

            // Then the listener turns to the right by a quarter, and again no look has seen it.
            RunToTheNextLook(pulses);
            looks = _looks;
            before = _device.Played.Count;
            _listener = new ListenerPose(0f, 0f, 0f, 1f, 0f);
            Run(pulses, 0.2);
            Assert.Equal(looks, _looks);
            Assert.Equal(new[] { -120 }, Heard.Skip(before).Distinct());
        }

        [Fact]
        public void The_nearer_a_thing_comes_the_faster_and_the_louder_it_repeats()
        {
            Put("enemy", 60, SweepKind.Hostile);
            Pulses pulses = Sounding();
            Run(pulses, 3.5);
            List<double> far = Times;
            float farGain = _device.Played.Last().Gain;

            Put("enemy", 2, SweepKind.Hostile);
            Run(pulses, 1); // the beat it had runs out; from then on it is the new pace
            int before = _device.Played.Count;
            Run(pulses, 2);
            List<double> near = Times.Skip(before).ToList();

            Assert.All(Gaps(far), gap => Assert.InRange(gap, 1.0 - FrameSeconds - 1e-6, 1.0 + FrameSeconds + 1e-6));
            Assert.All(Gaps(near), gap => Assert.InRange(gap, 0.16 - FrameSeconds - 1e-6, 0.16 + FrameSeconds + 1e-6));
            Assert.True(_device.Played.Last().Gain > farGain);
        }

        [Fact]
        public void A_thing_beyond_the_reach_of_the_distance_code_does_not_pulse()
        {
            Put("far away", 70);
            Pulses pulses = Sounding();

            Run(pulses, 3);

            Assert.Empty(_device.Played);
            Assert.Empty(_reads);

            // And it does as soon as it is within the reach.
            Put("far away", 59);
            Run(pulses, 3);
            Assert.NotEmpty(_device.Played);
        }

        [Fact]
        public void Only_the_nearest_four_pulse()
        {
            for (int index = 0; index < 10; index++)
            {
                Put("enemy " + index, 4 + index, degrees: -90 + 20 * index);
            }

            Pulses pulses = Sounding();
            Run(pulses, 3);

            Assert.Equal(new[] { -90, -70, -50, -30 }, Heard.Distinct().OrderBy(degrees => degrees));
        }

        [Fact]
        public void A_sound_that_was_chosen_for_a_kind_is_what_its_pulse_plays()
        {
            Put("townsman", 5, SweepKind.Neutral);
            Pulses pulses = Sounding();

            pulses.UseSound(SweepKind.Neutral, "tick");
            Run(pulses, ACalmRound);

            Assert.NotEmpty(_device.Played);
            Assert.All(Cues, cue => Assert.Equal(CueSounds.TickName, cue));
            Assert.Contains("Pulse sound for neutral: Tick.", Logged(LogLevel.Info));
        }

        [Fact]
        public void A_name_that_is_no_cue_sound_is_not_taken_up()
        {
            Put("townsman", 5, SweepKind.Neutral);
            Pulses pulses = Sounding();

            pulses.UseSound(SweepKind.Neutral, "whistle");
            Run(pulses, ACalmRound);

            Assert.NotEmpty(_device.Played);
            Assert.All(Cues, cue => Assert.Equal(CueSounds.CooName, cue));
            Assert.Contains("'whistle' is no cue sound of the mod's; a pulse keeps Coo for neutral.", Logged(LogLevel.Warning));
        }

        // ---- how often the scene is read -----------------------------------------------------------

        [Fact]
        public void The_scene_is_looked_at_once_in_a_while_and_not_in_every_frame()
        {
            Put("enemy", 30);
            Pulses pulses = Sounding();

            Run(pulses, 2);

            // In the first frame, and then every quarter of a second.
            Assert.Equal(8, _looks);
            Assert.Equal(TimeSpan.FromMilliseconds(250), Pulses.LookEvery);
        }

        [Fact]
        public void A_frame_in_which_nothing_is_due_reads_nothing()
        {
            Put("enemy", 60); // one sound a second
            Pulses pulses = Sounding();

            Run(pulses, 3);

            Assert.Equal(_device.Played.Count, _reads.Count);
            Assert.InRange(_reads.Count, 2, 3);
        }

        [Fact]
        public void The_things_that_are_due_in_one_frame_share_one_read()
        {
            Put("enemy", 2, SweepKind.Hostile);
            Put("companion", 2, SweepKind.Friendly);
            Put("townsman", 2, SweepKind.Neutral);
            Pulses pulses = Sounding();
            Frame(pulses); // the look; nothing is due in the frame that saw them
            Assert.Empty(_reads);

            // The two who keep the calm pace have their first beats close together, 0.557 and
            // 0.625 seconds after the look. Until then the enemy alone is due, and is read alone.
            Run(pulses, 0.55);
            Assert.NotEmpty(_reads);
            Assert.All(_reads, ids => Assert.Equal(new[] { "enemy" }, ids));
            int reads = _reads.Count;
            int before = _device.Played.Count;

            Frame(pulses, 0.2); // a long frame: all three have a beat behind them

            string[] read = Assert.Single(_reads.Skip(reads));
            Assert.Equal(new[] { "companion", "enemy", "townsman" }, read.OrderBy(id => id, StringComparer.Ordinal));
            Assert.Equal(before + 3, _device.Played.Count);
        }

        [Fact]
        public void A_thing_that_has_left_when_its_beat_comes_is_passed_over()
        {
            Put("enemy", Halfway, SweepKind.Hostile);
            Put("townsman", Halfway, SweepKind.Neutral, degrees: 90);
            Pulses pulses = Sounding();
            Frame(pulses);

            Remove("enemy"); // their first beat comes before the next look
            Run(pulses, ACalmRound);

            Assert.NotEmpty(_device.Played); // the one who stayed is heard
            Assert.All(Cues, cue => Assert.Equal(CueSounds.CooName, cue));
            Assert.Equal(1, _reads.Count(read => read.Contains("enemy"))); // asked for once, and out from then
            Assert.Empty(Logged(LogLevel.Error));
        }

        [Fact]
        public void Whoever_sounds_already_goes_on_a_little_beyond_the_reach_where_nobody_new_comes_in()
        {
            Put("enemy", 59, degrees: -90);
            Pulses pulses = Sounding();
            Run(pulses, 1.5);
            Assert.NotEmpty(_device.Played);

            Put("enemy", 70, degrees: -90); // counts as 56 meters for one who sounds already
            Put("newcomer", 61, degrees: 90);
            RunToTheNextLook(pulses);
            int before = _device.Played.Count;
            Run(pulses, 3);

            Assert.InRange(_device.Played.Count - before, 2, 4); // one sound a second
            Assert.All(Heard.Skip(before), degrees => Assert.Equal(-90, degrees));
        }

        [Fact]
        public void Someone_who_changed_sides_since_the_look_waits_for_the_turn_of_their_new_kind()
        {
            // As a round begins in an arena. The look still had the fighter on no side, and
            // the beats of the two fall into one frame, 1.188 seconds in.
            Put("enemy", 2, SweepKind.Hostile, degrees: -90);
            Put("fighter", 2, SweepKind.Neutral, degrees: 90);
            Pulses pulses = Sounding();
            Run(pulses, 1);
            RunToTheNextLook(pulses);
            int looks = _looks;

            Put("fighter", 2, SweepKind.Hostile, degrees: 90);
            Run(pulses, Pulses.LookEvery.TotalSeconds - FrameSeconds);

            Assert.Equal(looks, _looks);
            Assert.Contains(_reads, ids => ids.Length == 2); // both were due at once
            double fighter = Assert.Single(TimesFrom(90)), enemy = TimesFrom(-90).Last();
            Assert.InRange(fighter - enemy, PulseBeat.Apart.TotalSeconds - 1e-6, PulseBeat.Apart.TotalSeconds + FrameSeconds + 1e-6);
            Assert.All(Cues, cue => Assert.Equal(CueSounds.GrowlName, cue));
        }

        [Fact]
        public void A_thing_that_changed_to_a_kind_that_is_off_falls_silent_at_its_very_next_beat()
        {
            // An arena's fighter as the round ends, for a player who has people on no side switched off.
            Put("fighter", 2, SweepKind.Hostile); // as near as the code goes: a beat every 0.16 seconds, more often than a look
            Pulses pulses = Sounding();
            pulses.SetOn(SweepKind.Neutral, false);
            Run(pulses, 1);
            RunToTheNextLook(pulses);
            int played = _device.Played.Count;
            int looks = _looks;
            Assert.True(played > 3);

            // No look comes before its next beat: the read for the sound is what says it.
            Put("fighter", 2, SweepKind.Neutral);
            Run(pulses, 0.2);
            Assert.Equal(looks, _looks);
            Assert.Equal(played, _device.Played.Count);

            // And the looks after that leave it out.
            Run(pulses, 2);
            Assert.Equal(played, _device.Played.Count);
        }

        // ---- the stage -----------------------------------------------------------------------------

        [Fact]
        public void Off_nothing_is_read_nothing_sounds_and_the_output_is_not_asked_for()
        {
            Put("enemy", 5);
            Pulses pulses = Create(on: false);

            pulses.EnsureOutput();
            Run(pulses, 2);

            Assert.False(pulses.IsOn);
            Assert.Equal(0, _looks);
            Assert.Empty(_reads);
            Assert.Empty(_device.Played);
            Assert.Equal(0, _output.Asked);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void While_a_sweep_has_the_stage_pulses_rest_whatever_guidance_does_and_read_nothing(bool guidanceLeftOn)
        {
            Put("enemy", 5);
            Pulses pulses = Sounding();
            Run(pulses, 1);
            int sounds = _device.Played.Count;
            int looks = _looks;
            int reads = _reads.Count;
            Assert.True(sounds > 0);

            _director.Take(SoundRank.Asked, TimeSpan.FromSeconds(2), guidanceLeftOn ? SoundRank.Guidance : (SoundRank?)null);
            Run(pulses, 1.9);

            Assert.Equal(sounds, _device.Played.Count);
            Assert.Equal(looks, _looks);
            Assert.Equal(reads, _reads.Count);
        }

        [Fact]
        public void When_the_stage_is_free_again_pulses_come_back_by_themselves_each_thing_afresh()
        {
            Put("enemy", Halfway);
            Pulses pulses = Sounding();
            Run(pulses, 1);
            _director.Take(SoundRank.Asked, TimeSpan.FromSeconds(1));
            Run(pulses, 0.9);
            int before = _device.Played.Count;

            // The first frame with the stage free looks around again.
            RunToTheNextLook(pulses);

            double back = (_clock.UtcNow - _began).TotalSeconds;
            Assert.InRange(back, 2.0, 2.0 + FrameSeconds);
            Run(pulses, 1);

            // Afresh: after their share of their period, counted from the look that found them again.
            double first = back + IdentityShare.Of("enemy") * 0.4;
            Assert.InRange(Times[before], first - 1e-6, first + FrameSeconds + 1e-6);
        }

        [Fact]
        public void After_a_hold_of_a_moment_too_every_thing_starts_afresh()
        {
            Put("enemy", Halfway);
            Pulses pulses = Sounding();
            Run(pulses, 1);

            // Shorter than a stand-still: only the rest itself makes the fresh start.
            _director.Take(SoundRank.Warning, TimeSpan.FromMilliseconds(100));
            Assert.True(TimeSpan.FromMilliseconds(100) < Pulses.StoodStillAfter);
            int before = _device.Played.Count;
            RunToTheNextLook(pulses);

            double back = (_clock.UtcNow - _began).TotalSeconds;
            Assert.InRange(back, 1.1, 1.1 + FrameSeconds);
            Run(pulses, 1);

            double first = back + IdentityShare.Of("enemy") * 0.4;
            Assert.InRange(Times[before], first - 1e-6, first + FrameSeconds + 1e-6);
        }

        [Fact]
        public void Told_to_rest_pulses_are_silent_and_the_next_frame_looks_afresh()
        {
            Put("enemy", 5);
            Pulses pulses = Sounding();
            Run(pulses, 0.1);
            int looks = _looks;

            pulses.Rest();
            pulses.Rest(); // every frame of a conversation says it again
            Frame(pulses);

            Assert.Equal(looks + 1, _looks);
        }

        [Fact]
        public void After_a_stand_still_every_thing_starts_afresh_and_nothing_sounds_all_at_once()
        {
            Put("enemy", 3, SweepKind.Hostile, degrees: -60);
            Put("friend", 3, SweepKind.Friendly, degrees: 0);
            Put("townsman", 3, SweepKind.Neutral, degrees: 60);
            Pulses pulses = Sounding();
            Run(pulses, 1);
            int before = _device.Played.Count;

            Frame(pulses, 5); // the game stood still: a paused game does not tick

            Assert.Equal(before, _device.Played.Count); // nothing in the frame that comes back
            double back = (_clock.UtcNow - _began).TotalSeconds;
            Run(pulses, ACalmRound);
            double near = Placement.PeriodAt(3f, _cues.Coding);
            foreach ((string id, int degrees, double period) in new[]
            {
                ("enemy", -60, near), ("friend", 0, PulsePace.CalmSeconds), ("townsman", 60, PulsePace.CalmSeconds),
            })
            {
                int index = Enumerable.Range(before, _device.Played.Count - before).First(played => _played.DegreesOf(played) == degrees);
                double first = back + IdentityShare.Of(id) * period;
                Assert.InRange(Times[index], first - 1e-6, first + FrameSeconds + 1e-6);
            }
        }

        [Fact]
        public void A_frame_that_is_only_late_brings_one_sound_of_a_thing_and_catches_nothing_up()
        {
            Put("enemy", 2); // six sounds a second
            Pulses pulses = Sounding();
            Run(pulses, 1);
            int before = _device.Played.Count;

            Frame(pulses, 0.24); // late, and not yet a stand-still

            Assert.Equal(before + 1, _device.Played.Count);

            // Two beats were behind, those of 1.028 and 1.188 seconds. The next sound is due at 1.348.
            Run(pulses, 0.1);
            Assert.Equal(before + 1, _device.Played.Count);
        }

        [Fact]
        public void When_the_player_cannot_be_read_nothing_sounds_and_pulses_come_back_when_they_can()
        {
            Put("enemy", 5);
            Pulses pulses = Sounding();
            _playerCannotBeRead = true;
            Run(pulses, 1);
            Assert.Empty(_device.Played);
            Assert.Empty(_reads);

            _playerCannotBeRead = false;
            Run(pulses, 1);

            Assert.NotEmpty(_device.Played);
        }

        [Fact]
        public void A_look_that_cannot_read_the_player_silences_what_sounded_also_where_the_things_are_still_found()
        {
            Put("enemy", 2); // a beat every 0.16 seconds, more often than a look
            Pulses pulses = Sounding();
            Run(pulses, 1);
            Assert.True(_device.Played.Count > 3);

            _lookCannotReadThePlayer = true;
            RunToTheNextLook(pulses);
            int before = _device.Played.Count;
            Run(pulses, 1);
            Assert.Equal(before, _device.Played.Count);

            _lookCannotReadThePlayer = false;
            Run(pulses, 1);
            Assert.True(_device.Played.Count > before);
        }

        [Fact]
        public void A_look_that_fails_is_written_to_the_log_once_and_nothing_sounds()
        {
            Put("enemy", 5);
            Pulses pulses = Sounding();
            _lookThrows = new InvalidOperationException("the scene is gone");

            Run(pulses, 2);

            Assert.Empty(_device.Played);
            Assert.Single(Logged(LogLevel.Error), message => message.StartsWith("Looking around for pulses failed; nothing sounds.", StringComparison.Ordinal));
        }

        [Fact]
        public void A_read_that_fails_is_written_to_the_log_once_and_nothing_sounds()
        {
            Put("enemy", 5);
            Pulses pulses = Sounding();
            _readThrows = new InvalidOperationException("the scene is gone");

            Run(pulses, 2);

            Assert.Empty(_device.Played);
            Assert.Single(Logged(LogLevel.Error), message => message.StartsWith("Reading things for pulses failed; nothing sounds.", StringComparison.Ordinal));
        }

        [Fact]
        public void A_read_that_still_fails_after_a_rest_is_written_to_the_log_once_more()
        {
            Put("enemy", 5);
            Pulses pulses = Sounding();
            _readThrows = new InvalidOperationException("the scene is gone");
            Run(pulses, 1);

            pulses.Rest();
            Run(pulses, 1);

            Assert.Equal(2, Logged(LogLevel.Error).Count(message => message.StartsWith("Reading things for pulses failed; nothing sounds.", StringComparison.Ordinal)));
        }

        // ---- many at once --------------------------------------------------------------------------

        [Fact]
        public void As_many_of_one_kind_as_pulse_at_once_as_near_as_can_be_make_no_two_sounds_within_forty_milliseconds()
        {
            for (int index = 0; index < PulseChoice.MostThings; index++)
            {
                Put("enemy " + index, 2, SweepKind.Hostile, degrees: 60 * index);
            }

            Pulses pulses = Sounding();
            Run(pulses, 3);

            List<double> times = Times;
            Assert.All(Gaps(times), gap => Assert.True(gap >= 0.04 - 1e-6, $"two growls {gap * 1000:F1} ms apart"));
            Assert.InRange(times.Count, 50, 75);
            Assert.Equal(PulseChoice.MostThings, Heard.Distinct().Count()); // every one of them has its turn
        }

        [Fact]
        public void A_voice_is_asked_of_the_director_for_as_long_as_the_cue_lasts()
        {
            Put("townsman", 60, SweepKind.Neutral); // a coo is 160 milliseconds long
            Pulses pulses = Sounding();
            for (int frame = 0; _device.Played.Count == 0; frame++)
            {
                Assert.True(frame < 120, "nothing sounded in two seconds");
                Frame(pulses);
            }

            Assert.Equal(1, _director.VoicesSounding);
            _clock.Advance(TimeSpan.FromMilliseconds(159));
            Assert.Equal(1, _director.VoicesSounding);
            _clock.Advance(TimeSpan.FromMilliseconds(1));
            Assert.Equal(0, _director.VoicesSounding);
        }

        [Fact]
        public void With_no_voice_free_a_beat_passes_and_the_next_one_is_on_time()
        {
            Put("enemy", Halfway);
            Pulses pulses = Sounding();
            Run(pulses, 1);
            int before = _device.Played.Count;
            List<double> earlier = Times;

            // Something of a higher rank fills the budget for a second.
            for (int voice = 0; voice < SoundDirector.MostVoices; voice++)
            {
                _director.TakeVoice(SoundRank.Warning, TimeSpan.FromSeconds(1));
            }

            Run(pulses, 0.95);
            Assert.Equal(before, _device.Played.Count);

            Run(pulses, 1);
            List<double> later = Times.Skip(before).ToList();
            Assert.NotEmpty(later);

            // On the old beat: a whole number of periods after the last sound before.
            double periods = (later[0] - earlier.Last()) / 0.4;
            Assert.InRange(Math.Abs(periods - Math.Round(periods)) * 0.4, 0, FrameSeconds + 1e-6);
            Assert.True(Math.Round(periods) >= 2);
        }

        [Fact]
        public void With_no_voice_free_the_next_beat_of_whoever_keeps_the_calm_pace_is_a_calm_round_later()
        {
            Put("townsman", 2, SweepKind.Neutral);
            Pulses pulses = Sounding();
            Frame(pulses); // the look

            // Every voice is taken as their first beat comes, and free again right after it.
            for (int voice = 0; voice < SoundDirector.MostVoices; voice++)
            {
                _director.TakeVoice(SoundRank.Warning, TimeSpan.FromSeconds(FirstBeat("townsman") + 0.1));
            }

            Run(pulses, 2 * PulsePace.CalmSeconds);

            // By the distance the next one would have come 0.16 seconds after the one that passed.
            double due = FrameSeconds + FirstBeat("townsman") + PulsePace.CalmSeconds;
            Assert.InRange(Assert.Single(Times), due - 1e-6, due + FrameSeconds + 1e-6);
        }

        // ---- switching, and the sound output -------------------------------------------------------

        [Fact]
        public void On_from_the_settings_nothing_is_opened_until_a_scene_asks_for_it()
        {
            Pulses pulses = Create(on: true);

            Assert.True(pulses.IsOn);
            Assert.Equal(0, _output.Asked);

            pulses.EnsureOutput();
            pulses.EnsureOutput();

            Assert.Equal(1, _output.Asked);
        }

        [Fact]
        public void While_the_output_opens_and_while_the_sounds_are_made_pulses_are_silent_and_read_nothing()
        {
            Put("enemy", 2);
            _output.StillOpening = true;
            var bank = new CueBank();
            _cues = new CuePlayer(_device, bank);
            var held = new List<Action>();
            _runElsewhere = work => held.Add(work);
            Pulses pulses = Create();

            pulses.EnsureOutput();
            Run(pulses, 0.5);
            Assert.Equal(0, _looks);
            Assert.Empty(held); // nothing is made before the output is open

            _output.Ends(true);
            Run(pulses, 0.5);
            Assert.Equal(0, _looks);
            Assert.Single(held);
            Assert.False(bank.IsPrepared(CueSounds.CooName));

            held[0]();
            Run(pulses, 0.5);

            // The three kinds of people have their sounds; the sound of things is not made.
            Assert.True(bank.IsPrepared(CueSounds.CooName));
            Assert.True(bank.IsPrepared(CueSounds.GrowlName));
            Assert.True(bank.IsPrepared(CueSounds.ChimeName));
            Assert.False(bank.IsPrepared(CueSounds.PingName));
            Assert.NotEmpty(_device.Played);
        }

        [Fact]
        public void While_the_output_opens_pulses_are_silent_also_where_their_sounds_are_made_already()
        {
            // The mod has one bank of sounds, and another sound system may have had them made.
            SharedCues.Bank.Prepare(CueSounds.GrowlName, CueSounds.ChimeName, CueSounds.CooName);
            Put("enemy", 2);
            _output.StillOpening = true;
            Pulses pulses = Create();

            pulses.EnsureOutput();
            Run(pulses, 0.5);
            Assert.Equal(0, _looks);
            Assert.Empty(_device.Played);

            _output.Ends(true);
            Run(pulses, 0.5);
            Assert.NotEmpty(_device.Played);
        }

        [Fact]
        public void If_the_output_does_not_open_pulses_switch_themselves_off_and_the_log_says_so()
        {
            _output.Opens = false;
            Pulses pulses = Create();

            pulses.EnsureOutput();

            Assert.False(pulses.IsOn);
            Assert.Equal(new[] { false }, _remembered);
            Assert.Contains("Pulses off: the sound output did not open.", Logged(LogLevel.Warning));
        }

        [Fact]
        public void Switched_on_from_the_options_the_output_is_asked_for_at_once_and_nothing_is_handed_on_to_be_remembered()
        {
            Put("enemy", 5);
            Pulses pulses = Create(on: false);

            pulses.SetOn(true);
            pulses.SetOn(true);

            Assert.True(pulses.IsOn);
            Assert.Equal(1, _output.Asked);
            Assert.Empty(_remembered); // the options screen's store has written it already
            Assert.Single(Logged(LogLevel.Info), message => message == "Pulses on (from the options).");

            Run(pulses, 1);
            Assert.NotEmpty(_device.Played);
        }

        [Fact]
        public void Switched_off_from_the_options_they_fall_silent_at_once()
        {
            Put("enemy", 5);
            Pulses pulses = Sounding();
            Run(pulses, 1);
            int before = _device.Played.Count;
            int looks = _looks;

            pulses.SetOn(false);
            Run(pulses, 2);

            Assert.False(pulses.IsOn);
            Assert.Equal(before, _device.Played.Count);
            Assert.Equal(looks, _looks);
            Assert.Contains("Pulses off (from the options).", Logged(LogLevel.Info));
        }

        [Fact]
        public void A_kind_that_is_switched_on_later_has_its_sound_made_then_away_from_the_game_and_until_it_is_there_nothing_sounds()
        {
            Put("door", 3, SweepKind.Thing);
            Put("enemy", 5);
            var bank = new CueBank();
            _cues = new CuePlayer(_device, bank);
            Pulses pulses = Sounding();
            Run(pulses, 0.5);
            Assert.False(bank.IsPrepared(CueSounds.PingName));

            var held = new List<Action>();
            _runElsewhere = work => held.Add(work);
            pulses.SetOn(SweepKind.Thing, true);

            // The making is handed away at once. The game's thread makes no sound, and plays none meanwhile.
            Assert.Single(held);
            int before = _device.Played.Count;
            Run(pulses, 1);
            Assert.False(bank.IsPrepared(CueSounds.PingName));
            Assert.Equal(before, _device.Played.Count);

            held[0]();
            Run(pulses, ACalmRound);

            Assert.True(bank.IsPrepared(CueSounds.PingName));
            Assert.Contains(CueSounds.PingName, Cues);
            Assert.Contains(CueSounds.GrowlName, Cues.Skip(before));
            Assert.Contains("Pulses for things: on.", Logged(LogLevel.Info));
        }

        [Fact]
        public void A_sound_that_is_chosen_later_is_made_then_away_from_the_game_and_until_it_is_there_nothing_sounds()
        {
            Put("enemy", 5);
            var bank = new CueBank();
            _cues = new CuePlayer(_device, bank);
            Pulses pulses = Sounding();
            Run(pulses, 0.5);
            Assert.False(bank.IsPrepared(CueSounds.TickName));

            var held = new List<Action>();
            _runElsewhere = work => held.Add(work);
            pulses.UseSound(SweepKind.Hostile, CueSounds.TickName);

            Assert.Single(held);
            int before = _device.Played.Count;
            Run(pulses, 1);
            Assert.False(bank.IsPrepared(CueSounds.TickName));
            Assert.Equal(before, _device.Played.Count);

            held[0]();
            Run(pulses, 1);

            Assert.True(bank.IsPrepared(CueSounds.TickName));
            Assert.NotEmpty(Cues.Skip(before));
            Assert.All(Cues.Skip(before), cue => Assert.Equal(CueSounds.TickName, cue));
        }

        // ---- for the log ---------------------------------------------------------------------------

        // How each of the three lines begins. Then comes how long its stretch was, which For gives.
        private const string WhatSounded = "Pulses in ";
        private const string WhatLooksCost = "Pulse looks at the scene in ";
        private const string WhatReadsCost = "Pulse reads of the things that are due in ";

        /// <summary>How a line gives the length of its stretch, before its numbers.</summary>
        private static string For(double seconds) => seconds.ToString("F1", CultureInfo.InvariantCulture) + " seconds: ";

        /// <summary>The lines of the log that begin so, in the order they were written.</summary>
        private List<string> Lines(string beginning) =>
            Logged(LogLevel.Debug).Where(line => line.StartsWith(beginning, StringComparison.Ordinal)).ToList();

        /// <summary>Frames until one more line that begins so is in the log; a test fails if none comes in time.</summary>
        private void RunUntilALine(Pulses pulses, string beginning, double atMostSeconds)
        {
            int before = Lines(beginning).Count;
            int frames = (int)Math.Round(atMostSeconds / FrameSeconds);
            for (int frame = 0; Lines(beginning).Count == before; frame++)
            {
                Assert.True(frame < frames, $"no line that begins '{beginning}' in {atMostSeconds} seconds");
                Frame(pulses);
            }
        }

        /// <summary>Pulses that have run for a minute, in the frame that wrote that minute's lines.</summary>
        private Pulses RightAfterAMinutesLines()
        {
            Pulses pulses = Sounding();
            RunUntilALine(pulses, WhatSounded, atMostSeconds: 61);
            return pulses;
        }

        [Fact]
        public void What_pulses_did_goes_into_the_log_once_a_minute_kind_by_kind_and_the_counting_starts_over()
        {
            Put("enemy", 60, SweepKind.Hostile, degrees: -90);
            Put("townsman", Halfway, SweepKind.Neutral, degrees: 90);
            Pulses pulses = Sounding();

            // The enemy goes a second before the minute is over, so the last look of the minute no longer has it.
            Run(pulses, 58);
            Remove("enemy");
            Run(pulses, 1);
            Assert.Empty(Lines(WhatSounded));

            RunUntilALine(pulses, WhatSounded, atMostSeconds: 2);
            int growls = Cues.Count(cue => cue == CueSounds.GrowlName);
            int coos = Cues.Count(cue => cue == CueSounds.CooName);
            Assert.True(growls > 50 && coos > 35, $"{growls} growls and {coos} coos in a minute");
            Assert.Equal(
                new[] { $"{WhatSounded}{For(60)}{growls + coos} sounds, {growls} hostile, {coos} neutral; at the most 2 things at once; no beat passed for want of a voice." },
                Lines(WhatSounded));
            Assert.Equal(TimeSpan.FromMinutes(1), Pulses.SummaryEvery);

            // The next minute's line counts that minute alone: of the enemy it has nothing.
            int before = _device.Played.Count;
            Run(pulses, 59);
            Assert.Single(Lines(WhatSounded));
            RunUntilALine(pulses, WhatSounded, atMostSeconds: 2);
            List<string> later = Cues.Skip(before).ToList();
            Assert.True(later.Count > 35, $"{later.Count} sounds in the second minute");
            Assert.All(later, cue => Assert.Equal(CueSounds.CooName, cue));
            Assert.Equal(
                $"{WhatSounded}{For(60)}{later.Count} sounds, {later.Count} neutral; at the most 1 thing at once; no beat passed for want of a voice.",
                Lines(WhatSounded).Last());
        }

        [Fact]
        public void What_the_two_reads_of_the_scene_cost_goes_into_the_log_with_it()
        {
            Put("enemy", Halfway);
            Pulses pulses = Sounding();

            Run(pulses, 59);
            Assert.Empty(Lines(WhatLooksCost));
            Assert.Empty(Lines(WhatReadsCost));

            RunUntilALine(pulses, WhatLooksCost, atMostSeconds: 2);

            // How many of each, then what they took: the numbers are the cost meter's own.
            Assert.True(_looks > 230 && _reads.Count > 140, $"{_looks} looks and {_reads.Count} reads in a minute");
            string looks = Assert.Single(Lines(WhatLooksCost));
            string reads = Assert.Single(Lines(WhatReadsCost));
            Assert.StartsWith($"{WhatLooksCost}{For(60)}{_looks}, ", looks, StringComparison.Ordinal);
            Assert.StartsWith($"{WhatReadsCost}{For(60)}{_reads.Count}, ", reads, StringComparison.Ordinal);
            Assert.EndsWith(" ms in all.", looks, StringComparison.Ordinal);
            Assert.EndsWith(" ms in all.", reads, StringComparison.Ordinal);

            // And the counting starts over.
            int looksBefore = _looks;
            int readsBefore = _reads.Count;
            Run(pulses, 2);
            pulses.WriteSummary();
            Assert.Equal(2, Lines(WhatLooksCost).Count);
            Assert.Equal(8, _looks - looksBefore);
            Assert.StartsWith($"{WhatLooksCost}{For(2)}8, ", Lines(WhatLooksCost).Last(), StringComparison.Ordinal);
            Assert.StartsWith($"{WhatReadsCost}{For(2)}{_reads.Count - readsBefore}, ", Lines(WhatReadsCost).Last(), StringComparison.Ordinal);
        }

        [Fact]
        public void The_minute_begins_with_the_first_look_that_is_counted()
        {
            Put("enemy", Halfway);
            Pulses pulses = Sounding();

            // A long while on the map and in menus, where pulses are not ticked.
            _clock.Advance(TimeSpan.FromMinutes(10));
            Run(pulses, 30);
            Assert.Empty(Lines(WhatSounded));
            Assert.Empty(Lines(WhatLooksCost));

            Run(pulses, 31);
            Assert.Single(Lines(WhatSounded));
            Assert.Single(Lines(WhatLooksCost));
        }

        [Fact]
        public void When_a_scene_ends_what_is_left_is_written_once()
        {
            Put("enemy", 60, SweepKind.Hostile, degrees: -90);
            Put("townsman", Halfway, SweepKind.Neutral, degrees: 90);
            Pulses pulses = Sounding();
            Run(pulses, 3);
            Assert.Empty(Logged(LogLevel.Debug));

            pulses.WriteSummary();

            int growls = Cues.Count(cue => cue == CueSounds.GrowlName);
            int coos = Cues.Count(cue => cue == CueSounds.CooName);
            Assert.Equal(
                new[] { $"{WhatSounded}{For(3)}{growls + coos} sounds, {growls} hostile, {coos} neutral; at the most 2 things at once; no beat passed for want of a voice." },
                Lines(WhatSounded));
            Assert.StartsWith($"{WhatLooksCost}{For(3)}{_looks}, ", Assert.Single(Lines(WhatLooksCost)), StringComparison.Ordinal);
            Assert.StartsWith($"{WhatReadsCost}{For(3)}{_reads.Count}, ", Assert.Single(Lines(WhatReadsCost)), StringComparison.Ordinal);

            pulses.WriteSummary();
            Assert.Equal(3, Logged(LogLevel.Debug).Count());

            // The next minute begins with the next look, not with the one before.
            Run(pulses, 58);
            Assert.Single(Lines(WhatSounded));
            RunUntilALine(pulses, WhatSounded, atMostSeconds: 3);
        }

        [Fact]
        public void The_line_says_how_many_beats_passed_for_want_of_a_voice()
        {
            Put("enemy", 2);
            Pulses pulses = Sounding();
            for (int voice = 0; voice < SoundDirector.MostVoices; voice++)
            {
                _director.TakeVoice(SoundRank.Warning, TimeSpan.FromSeconds(1));
            }

            Run(pulses, 0.5);
            pulses.WriteSummary();

            Assert.Equal(
                new[] { $"{WhatSounded}{For(0.5)}0 sounds; at the most 1 thing at once; 3 beats passed for want of a voice." },
                Lines(WhatSounded));

            // The voices come free in the next stretch. The one after it counts itself alone: no beat passed.
            Run(pulses, 0.6);
            pulses.WriteSummary();
            int before = _device.Played.Count;
            Run(pulses, 1);
            pulses.WriteSummary();

            Assert.Equal(3, Lines(WhatSounded).Count);
            Assert.Equal(
                $"{WhatSounded}{For(1)}{_device.Played.Count - before} sounds, {_device.Played.Count - before} hostile; at the most 1 thing at once; no beat passed for want of a voice.",
                Lines(WhatSounded).Last());
        }

        [Fact]
        public void A_stretch_in_which_nothing_sounded_leaves_nothing_for_the_next_line()
        {
            Put("enemy", 60, SweepKind.Hostile, degrees: -90);
            Put("townsman", 60, SweepKind.Neutral, degrees: 90);
            Pulses pulses = Sounding();

            // The look has both of them. Nothing sounds in the frame that first saw them, and then pulses rest.
            Frame(pulses);
            pulses.Rest();
            pulses.WriteSummary();
            Assert.Empty(_device.Played);
            Assert.Empty(Lines(WhatSounded));

            Remove("enemy");
            Run(pulses, 3);
            pulses.WriteSummary();

            Assert.EndsWith(
                " neutral; at the most 1 thing at once; no beat passed for want of a voice.",
                Assert.Single(Lines(WhatSounded)),
                StringComparison.Ordinal);
        }

        [Fact]
        public void With_nobody_near_only_the_looks_are_written()
        {
            Pulses pulses = Sounding();

            Run(pulses, 3);
            pulses.WriteSummary();

            Assert.Empty(Lines(WhatSounded));
            Assert.Empty(Lines(WhatReadsCost));
            Assert.StartsWith($"{WhatLooksCost}{For(3)}{_looks}, ", Assert.Single(Lines(WhatLooksCost)), StringComparison.Ordinal);
            Assert.Equal(12, _looks);
        }

        [Fact]
        public void A_rest_ends_the_stretch_and_its_numbers_are_written_then_with_how_long_it_was()
        {
            Put("enemy", Halfway);
            Pulses pulses = Sounding();
            Run(pulses, 30);
            Assert.Empty(Logged(LogLevel.Debug));
            int sounds = _device.Played.Count;
            int looks = _looks;
            int reads = _reads.Count;

            // A screen opens. What sounded is written now, with the half minute it took.
            pulses.Rest();

            Assert.True(sounds > 70, $"{sounds} sounds in half a minute");
            Assert.Equal(
                new[] { $"{WhatSounded}{For(30)}{sounds} sounds, {sounds} hostile; at the most 1 thing at once; no beat passed for want of a voice." },
                Lines(WhatSounded));
            Assert.StartsWith($"{WhatLooksCost}{For(30)}{looks}, ", Assert.Single(Lines(WhatLooksCost)), StringComparison.Ordinal);
            Assert.StartsWith($"{WhatReadsCost}{For(30)}{reads}, ", Assert.Single(Lines(WhatReadsCost)), StringComparison.Ordinal);

            // Five minutes on the screen, told on every frame. Nothing more is written, then or when pulses come back.
            for (int second = 0; second < 300; second++)
            {
                _clock.Advance(TimeSpan.FromSeconds(1));
                pulses.Rest();
            }

            int before = _device.Played.Count;
            Run(pulses, 2);
            Assert.Equal(3, Logged(LogLevel.Debug).Count());

            // The next line is of the two seconds after the screen, and of nothing before it.
            pulses.Rest();
            int later = _device.Played.Count - before;
            Assert.True(later > 0);
            Assert.Equal(
                $"{WhatSounded}{For(2)}{later} sounds, {later} hostile; at the most 1 thing at once; no beat passed for want of a voice.",
                Lines(WhatSounded).Last());
        }

        [Fact]
        public void After_the_game_stood_still_the_stretch_before_it_is_written_with_its_own_length()
        {
            Put("enemy", Halfway);
            Pulses pulses = Sounding();
            Run(pulses, 30);
            int sounds = _device.Played.Count;

            // The game is paused for five minutes. No frame comes, and nobody is told.
            _clock.Advance(TimeSpan.FromMinutes(5));
            Frame(pulses);

            // The first frame after it writes what was counted before: half a minute, not five minutes and a half.
            Assert.Equal(sounds, _device.Played.Count);
            Assert.Equal(
                new[] { $"{WhatSounded}{For(30)}{sounds} sounds, {sounds} hostile; at the most 1 thing at once; no beat passed for want of a voice." },
                Lines(WhatSounded));

            // The next stretch begins with that frame, and has its own minute.
            Run(pulses, 59.9);
            Assert.Single(Lines(WhatSounded));
            RunUntilALine(pulses, WhatSounded, atMostSeconds: 1);
            Assert.StartsWith($"{WhatSounded}{For(60)}", Lines(WhatSounded).Last(), StringComparison.Ordinal);
        }

        [Fact]
        public void What_sounds_right_after_a_line_is_in_the_next_line_also_when_no_look_falls_into_that_stretch()
        {
            Put("enemy", 2);
            Pulses pulses = RightAfterAMinutesLines();
            int looks = _looks;
            int before = _device.Played.Count;

            // One more sound, before the next look at the scene. The next stretch began with its first frame.
            DateTime? began = null;
            for (int frame = 0; _device.Played.Count == before; frame++)
            {
                Assert.True(frame < 14, "no sound in the frames before the next look");
                Frame(pulses);
                began ??= _clock.UtcNow;
            }

            Assert.Equal(looks, _looks);
            double seconds = (_clock.UtcNow - began!.Value).TotalSeconds;

            pulses.Rest();

            // That sound is not lost and not left for a later line, and the one thing that sounded is counted.
            Assert.Equal(2, Lines(WhatSounded).Count);
            Assert.Equal(
                $"{WhatSounded}{For(seconds)}1 sound, 1 hostile; at the most 1 thing at once; no beat passed for want of a voice.",
                Lines(WhatSounded).Last());
            Assert.Single(Lines(WhatLooksCost));
            Assert.Equal(2, Lines(WhatReadsCost).Count);
            Assert.StartsWith($"{WhatReadsCost}{For(seconds)}1, ", Lines(WhatReadsCost).Last(), StringComparison.Ordinal);
        }

        [Fact]
        public void A_thing_of_the_look_before_a_line_counts_in_the_next_stretch_until_a_look_finds_it_gone()
        {
            Put("guard", 2, SweepKind.Neutral, degrees: -90);
            Put("looter", 2, SweepKind.Hostile, degrees: 90);
            Pulses pulses = RightAfterAMinutesLines();
            int looks = _looks;
            int before = _device.Played.Count;

            // The looter sounds once more after the line, and is gone before the next look.
            for (int frame = 0; !Cues.Skip(before).Contains(CueSounds.GrowlName); frame++)
            {
                Assert.True(frame < 14, "no growl in the frames before the next look");
                Frame(pulses);
            }

            Assert.Equal(looks, _looks);
            Remove("looter");
            Run(pulses, ACalmRound);
            pulses.Rest();

            // Two things sounded in this stretch, so it had two at once, though each of its own looks found one.
            string line = Lines(WhatSounded).Last();
            Assert.Equal(1, Cues.Skip(before).Count(cue => cue == CueSounds.GrowlName));
            Assert.Contains(", 1 hostile, ", line, StringComparison.Ordinal);
            Assert.Contains("; at the most 2 things at once; ", line, StringComparison.Ordinal);
        }

        [Fact]
        public void Switched_off_on_the_options_screen_the_stretch_is_written_before_the_line_that_says_so()
        {
            Put("enemy", Halfway);
            Pulses pulses = Sounding();
            Run(pulses, 5);
            int sounds = _device.Played.Count;

            pulses.SetOn(false);

            Assert.Equal(
                new[] { $"{WhatSounded}{For(5)}{sounds} sounds, {sounds} hostile; at the most 1 thing at once; no beat passed for want of a voice." },
                Lines(WhatSounded));
            List<string> log = _logSink.Entries.Select(entry => entry.Message).ToList();
            Assert.True(
                log.IndexOf(Lines(WhatSounded).Single()) < log.IndexOf("Pulses off (from the options)."),
                "the stretch's line comes after the line that says pulses went off");
        }

        [Fact]
        public void A_stretch_of_one_frame_is_written_as_no_time_at_all()
        {
            Pulses pulses = Sounding();

            Frame(pulses);
            pulses.Rest();

            Assert.StartsWith($"{WhatLooksCost}{For(0)}1, ", Assert.Single(Lines(WhatLooksCost)), StringComparison.Ordinal);
        }

        [Fact]
        public void Pulses_that_never_ran_write_nothing()
        {
            Put("enemy", 5);
            Pulses pulses = Create(on: false);

            Run(pulses, 2);
            pulses.WriteSummary();

            Assert.Empty(Logged(LogLevel.Debug));
        }

        private static List<double> Gaps(List<double> times)
        {
            return Enumerable.Range(1, Math.Max(0, times.Count - 1)).Select(index => times[index] - times[index - 1]).ToList();
        }
    }
}
