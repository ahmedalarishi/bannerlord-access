using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>One audition: a scene with its file name and what a listener is asked to judge.</summary>
    internal sealed class Audition
    {
        public Audition(string fileName, string question, SoundScene scene)
        {
            FileName = fileName;
            Question = question;
            Scene = scene;
        }

        public string FileName { get; }

        public string Question { get; }

        public SoundScene Scene { get; }
    }

    /// <summary>One person, or thing, of a scene about people: what they are, and where from the listener.</summary>
    internal readonly struct Someone
    {
        public Someone(SweepKind kind, double degrees, double meters)
        {
            Kind = kind;
            Degrees = degrees;
            Meters = meters;
        }

        public SweepKind Kind { get; }

        /// <summary>Clockwise from straight ahead.</summary>
        public double Degrees { get; }

        public double Meters { get; }
    }

    /// <summary>
    /// One scene played two ways, back to back in one file: in two renderings (round
    /// 104), or with two sounds (round 121). A listener compares the two without being
    /// told which is which. The file says only "Way one." and "Way two."; what each way
    /// is stands in a text file of its own, for after the listening.
    /// </summary>
    internal sealed class Comparison
    {
        public Comparison(string fileName, string question, string key, params KeyValuePair<RenderLayout, SoundScene>[] parts)
        {
            FileName = fileName;
            Question = question;
            Key = key;
            Parts = parts;
        }

        public string FileName { get; }

        public string Question { get; }

        /// <summary>What each way is. Not spoken in the file and not written into the list of files.</summary>
        public string Key { get; }

        public IReadOnlyList<KeyValuePair<RenderLayout, SoundScene>> Parts { get; }

        /// <summary>The whole file's length: each part is rendered with the scene's short tail.</summary>
        public double Seconds => Parts.Sum(part => part.Value.Seconds + SoundScene.TailSeconds);
    }

    /// <summary>
    /// The audition scenes (round 102, step 1b of the sound engine): each of the plan's
    /// codes once by itself, then together. The tests assert on these scenes, and
    /// <c>tools\render-auditions.ps1</c> writes the very same scenes as sound files with
    /// spoken labels, for a listener to judge before the game is started.
    ///
    /// The labels are constants because the tests find a scene's stretches by them.
    /// </summary>
    internal static class Auditions
    {
        public const string Left = "Left.";
        public const string Right = "Right.";
        public const string Ahead = "Ahead.";
        public const string Behind = "Behind.";
        public const string Level = "Level.";
        public const string Above = "Above.";
        public const string Below = "Below.";
        public const string ComingCloser = "Coming closer, from sixty meters to two.";
        public const string GoingAway = "Going away, from two meters to sixty.";
        public const string TurnRight = "A sound ahead of you. You turn to the right, once around.";
        public const string TurnLeft = "Now you turn to the left, once around.";
        public const string AheadRight = "Ahead and to the right.";
        public const string BehindRight = "Behind and to the right.";
        public const string FirstWay = "Way one.";
        public const string SecondWay = "Way two.";
        public const string DiagonalThenSide = "Ahead and to the right, then right, taking turns.";
        public const string NearAhead = "Near, ahead.";
        public const string FarAhead = "Far, ahead.";
        public const string NearBehind = "Near, behind.";
        public const string FarBehind = "Far, behind.";

        public const string AllEightAgain = "All of them again, one ping each.";
        public const string PingAround = "The ping, around you.";
        public const string PingCloser = "The ping, coming closer.";
        public const string TickAround = "The tick, around you.";
        public const string TickCloser = "The tick, coming closer.";

        public const string BeaconOnCourse = "On course.";
        public const string BeaconOffCourse = "Off course.";
        public const string BeaconLittleRight = "The path is a little to your right.";
        public const string BeaconLittleLeft = "The path is a little to your left.";
        public const string BeaconRight = "The path is on your right.";
        public const string BeaconLeft = "The path is on your left.";
        public const string BeaconBehind = "The path is behind you.";
        public const string BeaconAgain = "On course, a little right, a little left, right, left, behind.";
        public const string BeaconWalkStart = "You turn onto it, and walk on to the target.";
        public const string BeaconWalkEnd = "Reached.";

        // ---- the sweep (round 111) ----

        /// <summary>The category the sweeps of round 111's auditions are of: its name is in the line the sweep says.</summary>
        public const string SweepCategory = "Objects";

        public const string SweepThree = "Three things: left, ahead, right.";
        public const string SweepUntold = "You are told after.";
        public const string SweepTwoAndTwo = "Two ahead, then two behind.";
        public const string SweepNearFar = "Left far, ahead near, right far.";
        public const string SweepFarNear = "Left near, ahead far, right near.";
        public const string SweepTwelve = "Nine around you, then three behind you.";
        public const string SweepWithBeacon = "Then the beacon again.";

        /// <summary>The quiet between an untold sweep and the words that say what it was.</summary>
        public const double SweepAnswerPause = 1.0;

        /// <summary>In the scene with the path beacon: when the sweep key is pressed, and how long the scene goes on after the sweep's line.</summary>
        public const double SweepBeaconPressAt = 2.5, SweepBeaconAfter = 3.0;

        /// <summary>The things of each sweep, as degrees clockwise from straight ahead and meters.</summary>
        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepThreeThings = Places((-80, 6), (0, 6), (75, 6));

        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepFiveThings = Places((-90, 8), (-40, 5), (0, 12), (45, 6), (90, 9));

        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepTwoAndTwoThings = Places((-40, 6), (40, 6), (-150, 6), (150, 6));

        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepFourThings = Places((-70, 6), (0, 6), (60, 6), (150, 6));

        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepNearFarThings = Places((-60, 40), (0, 3), (60, 40));

        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepFarNearThings = Places((-60, 3), (0, 40), (60, 3));

        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepNearFarUntold = Places((-70, 3), (-20, 40), (30, 40), (80, 3));

        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepTwelveThings = Places(
            (-100, 14), (-75, 6), (-50, 22), (-30, 4), (-10, 9), (15, 30), (40, 5), (65, 12), (95, 7),
            (-160, 8), (175, 15), (140, 5));

        public static readonly IReadOnlyList<KeyValuePair<double, double>> SweepWithBeaconThings = Places((-70, 6), (-20, 10), (35, 5), (80, 15), (170, 7));

        private static IReadOnlyList<KeyValuePair<double, double>> Places(params (double Degrees, double Meters)[] places)
        {
            return places.Select(place => new KeyValuePair<double, double>(place.Degrees, place.Meters)).ToArray();
        }

        /// <summary>A listener who stands still and heads north, with these things around them, and one press of the sweep key.</summary>
        public static StageWorld Standing(IReadOnlyList<KeyValuePair<double, double>> places)
        {
            IReadOnlyList<SweepThing> things = StageScript.Things(places);
            return new StageWorld { Category = SweepCategory, Things = _ => things };
        }

        /// <summary>The same with the path beacon on, the path leading straight ahead, and the sweep key pressed a while in.</summary>
        /// <param name="goesOn">The option that lets the beacon go on during a sweep.</param>
        public static StageWorld StandingWithTheBeacon(bool goesOn = false)
        {
            StageWorld world = Standing(SweepWithBeaconThings);
            world.Presses = new[] { SweepBeaconPressAt };
            world.Path = _ => new BeaconPoint(0f, (float)BeaconMeters, 0f, isTarget: false);
            world.GuidanceGoesOn = goesOn;
            return world;
        }

        // ---- the sounds of people (round 121) ----

        public const string ToldAfterEach = "You are told after each one.";
        public const string FirstSweep = "First sweep.";
        public const string SecondSweep = "Second sweep.";
        public const string ThirdSweep = "Third sweep.";
        public const string BeaconGoesOn = "The beacon goes on meanwhile.";

        /// <summary>Said before each untold sound, so that a listener can name the one they missed.</summary>
        public static readonly IReadOnlyList<string> Numbers = new[] { "One.", "Two.", "Three.", "Four.", "Five.", "Six." };

        /// <summary>The kinds of people, the softest sound first.</summary>
        public static readonly IReadOnlyList<SweepKind> People = new[] { SweepKind.Neutral, SweepKind.Friendly, SweepKind.Hostile };

        /// <summary>How far away a person is where the distance is not the question, and the two distances where it is.</summary>
        public const double PeopleMeters = 5, NearPerson = 4, FarPerson = 30;

        /// <summary>How long a listener has for their own answer before they are told.</summary>
        public const double GuessPause = 1.5;

        public static readonly IReadOnlyList<Someone> PeopleUntold = new[]
        {
            new Someone(SweepKind.Friendly, -50, FarPerson),
            new Someone(SweepKind.Neutral, 40, NearPerson),
            new Someone(SweepKind.Hostile, 0, FarPerson),
            new Someone(SweepKind.Neutral, -30, FarPerson),
            new Someone(SweepKind.Hostile, 60, NearPerson),
            new Someone(SweepKind.Friendly, 10, NearPerson),
        };

        /// <summary>Straight ahead or straight behind, where the two ears get the same and only the sound itself can tell.</summary>
        public static readonly IReadOnlyList<Someone> PeopleBehindUntold = new[]
        {
            new Someone(SweepKind.Hostile, 180, NearPerson),
            new Someone(SweepKind.Neutral, 0, FarPerson),
            new Someone(SweepKind.Friendly, 180, FarPerson),
            new Someone(SweepKind.Neutral, 180, NearPerson),
            new Someone(SweepKind.Friendly, 0, NearPerson),
            new Someone(SweepKind.Hostile, 0, FarPerson),
        };

        // Three town squares, each written in the order a sweep plays it.

        public static readonly IReadOnlyList<Someone> SquareWithoutEnemy = new[]
        {
            new Someone(SweepKind.Neutral, -95, 9), new Someone(SweepKind.Neutral, -60, 5), new Someone(SweepKind.Thing, -45, 12),
            new Someone(SweepKind.Neutral, -25, 14), new Someone(SweepKind.Friendly, -5, 6), new Someone(SweepKind.Neutral, 20, 4),
            new Someone(SweepKind.Thing, 40, 8), new Someone(SweepKind.Neutral, 55, 18), new Someone(SweepKind.Neutral, 85, 7),
        };

        public static readonly IReadOnlyList<Someone> SquareWithEnemyRight = new[]
        {
            new Someone(SweepKind.Neutral, -90, 7), new Someone(SweepKind.Neutral, -55, 16), new Someone(SweepKind.Thing, -35, 6),
            new Someone(SweepKind.Friendly, -15, 10), new Someone(SweepKind.Neutral, 5, 5), new Someone(SweepKind.Neutral, 25, 12),
            new Someone(SweepKind.Hostile, 50, 11), new Someone(SweepKind.Thing, 70, 9), new Someone(SweepKind.Neutral, 95, 6),
        };

        public static readonly IReadOnlyList<Someone> SquareWithEnemyBehind = new[]
        {
            new Someone(SweepKind.Neutral, -80, 6), new Someone(SweepKind.Neutral, -40, 12), new Someone(SweepKind.Thing, -10, 5),
            new Someone(SweepKind.Neutral, 15, 9), new Someone(SweepKind.Friendly, 45, 14), new Someone(SweepKind.Neutral, 75, 5),
            new Someone(SweepKind.Hostile, -150, 8), new Someone(SweepKind.Neutral, 160, 7),
        };

        public static bool IsFar(Someone someone) => someone.Meters > PeopleMeters;

        public static bool IsBehind(Someone someone) => Math.Abs(someone.Degrees) > 90;

        /// <summary>A kind by the bracket list's own word for it.</summary>
        public static string NameOf(SweepKind kind) => char.ToUpperInvariant(kind.Words(1)[0]) + kind.Words(1).Substring(1) + ".";

        public static string WhereIs(Someone someone) => (IsBehind(someone) ? "Behind" : "Ahead") + (IsFar(someone) ? ", far." : ", near.");

        /// <summary>
        /// The identity the stage gives one of the people of a group: by their place in it.
        /// Pulses work a person's beat and pace out from it, so the tests ask for it here.
        /// </summary>
        public static string PersonId(int index) => "target " + index;

        /// <summary>A listener who stands still among these, and one press of the key that sweeps everything.</summary>
        public static StageWorld TownSquare(IReadOnlyList<Someone> around)
        {
            IReadOnlyList<SweepThing> things = around
                .Select((someone, index) => StageScript.Thing(PersonId(index), someone.Degrees, someone.Meters, kind: someone.Kind))
                .ToList();
            return new StageWorld { Things = _ => things };
        }

        // ---- pulses (round 144) ----

        // Each of these is the last thing said before a stretch that the real pulses play.

        public const string PulseFar = "Thirty meters away.";
        public const string PulseComing = "He walks up to you.";
        public const string PulseNear = "Now he stands two meters away.";
        public static readonly IReadOnlyList<string> PulsesCrowdLabels = new[] { "Two townspeople around you.", "Now four." };
        public const string PulsesAroundBeacon = "Three people pulse around you.";
        public const string PulsesBeforeSweep = "Then a sweep of everything.";

        /// <summary>Where the one townsman of the first scene is: degrees clockwise from straight ahead, and from how far to how near.</summary>
        public const double PulseDegrees = 40, PulseFarMeters = 30, PulseNearMeters = 2;

        /// <summary>How long he stands at each end, how long he walks, and how long each look at a group lasts.</summary>
        public const double PulseStandSeconds = 4, PulseWalkSeconds = 10, PulsesGroupSeconds = 8;

        /// <summary>
        /// With the sweep: when its key is pressed, and how long the scene goes on after
        /// its line. The key comes two frames after the townsman's third coo began, so a
        /// pulse is still sounding at the key: the case the quiet before a sweep is for.
        /// His beat is his own since round 146, and a test holds that the key still meets his coo.
        /// </summary>
        public const double PulsesSweepPressAt = 4.08, PulsesAfterSweep = 4.0;

        // ---- a pace of one's own (round 146) ----

        /// <summary>The two things said before the stretch of the comparison of round 146, the second right before it.</summary>
        public const string PulsesAroundYouLabel = "Three townspeople and a companion around you.";
        public const string PulsesBeginTogetherLabel = "Two of the townspeople begin together.";

        /// <summary>How long each way of that comparison plays: eight rounds of the calm pace.</summary>
        public const double PulsesOwnPaceSeconds = 16;

        /// <summary>
        /// The people of that comparison, each under an identity as the game gives one:
        /// a person's beat and pace are worked out from it. The first two are the pair.
        /// Their shares of a round are nearly the same, 2 milliseconds of two seconds
        /// apart, so with one pace for all they sound as a double at every round. Their
        /// own paces are 1.88 and 2.15 seconds, so with those they part again. They
        /// stand on the listener's two sides, to be told apart. The other two begin
        /// elsewhere in the round.
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<string, Someone>> PulsesBeginTogether = new[]
        {
            new KeyValuePair<string, Someone>("agent:3", new Someone(SweepKind.Neutral, -70, 6)),
            new KeyValuePair<string, Someone>("agent:84", new Someone(SweepKind.Neutral, 60, 5)),
            new KeyValuePair<string, Someone>("agent:59", new Someone(SweepKind.Neutral, 150, 8)),
            new KeyValuePair<string, Someone>("agent:110", new Someone(SweepKind.Friendly, 10, 7)),
        };

        // Three groups of four, with an enemy ahead, with none, and with one behind, in the order the scene plays them.

        public static readonly IReadOnlyList<Someone> PulsesEnemyAheadLeft = new[]
        {
            new Someone(SweepKind.Neutral, -70, 6), new Someone(SweepKind.Neutral, 20, 4),
            new Someone(SweepKind.Friendly, 60, 9), new Someone(SweepKind.Hostile, -30, 12),
        };

        public static readonly IReadOnlyList<Someone> PulsesNoEnemy = new[]
        {
            new Someone(SweepKind.Neutral, -70, 6), new Someone(SweepKind.Neutral, 20, 4),
            new Someone(SweepKind.Friendly, 60, 9), new Someone(SweepKind.Neutral, 150, 8),
        };

        public static readonly IReadOnlyList<Someone> PulsesEnemyBehindRight = new[]
        {
            new Someone(SweepKind.Neutral, -40, 5), new Someone(SweepKind.Neutral, 30, 10),
            new Someone(SweepKind.Friendly, -100, 8), new Someone(SweepKind.Hostile, 140, 7),
        };

        /// <summary>
        /// Four of one kind, five to eight meters away, as many as pulse at once. The
        /// scene plays the first two of them, then all four: so the second part is the
        /// first with two more. Until round 145 it went on to six, which was the most
        /// then; the owner's answer to it was four, and four became the most.
        /// </summary>
        public static readonly IReadOnlyList<Someone> PulsesCrowd = new[]
        {
            new Someone(SweepKind.Neutral, -60, 6), new Someone(SweepKind.Neutral, 45, 7),
            new Someone(SweepKind.Neutral, -140, 5), new Someone(SweepKind.Neutral, 120, 8),
        };

        /// <summary>How many of the crowd each part of its scene plays.</summary>
        public static readonly IReadOnlyList<int> PulsesCrowdSizes = new[] { 2, 4 };

        public static readonly IReadOnlyList<IReadOnlyList<Someone>> PulsesOfFour = new[] { PulsesEnemyAheadLeft, PulsesNoEnemy, PulsesEnemyBehindRight };

        /// <summary>
        /// What the voice says after a group has pulsed: whether an enemy was among them,
        /// and where. Made from the group itself, so the answer cannot say anything else.
        /// </summary>
        public static string EnemyAnswer(IReadOnlyList<Someone> group)
        {
            List<Someone> enemies = group.Where(one => one.Kind == SweepKind.Hostile).ToList();
            if (enemies.Count == 0)
            {
                return "There was no enemy.";
            }

            Someone enemy = enemies.Single();
            string side = enemy.Degrees < 0 ? "left" : "right";
            return IsBehind(enemy) ? $"The enemy was behind you, on the {side}." : $"The enemy was ahead and to the {side}.";
        }

        public static readonly IReadOnlyList<Someone> PulsesBesideTheBeacon = new[]
        {
            new Someone(SweepKind.Neutral, -60, 5), new Someone(SweepKind.Friendly, 70, 8), new Someone(SweepKind.Hostile, 160, 10),
        };

        /// <summary>Three people and two things, written in the order a sweep plays them.</summary>
        public static readonly IReadOnlyList<Someone> PulsesAroundASweep = new[]
        {
            new Someone(SweepKind.Neutral, -60, 5), new Someone(SweepKind.Thing, -20, 7), new Someone(SweepKind.Friendly, 30, 8),
            new Someone(SweepKind.Thing, 80, 6), new Someone(SweepKind.Hostile, 160, 10),
        };

        /// <summary>The one townsman, so far away at each moment, with pulses on and no key pressed.</summary>
        public static StageWorld OnePulsing(Func<double, double> metersAt)
        {
            return new StageWorld
            {
                PulsesOn = true,
                Presses = Array.Empty<double>(),
                Things = at => new[] { StageScript.Thing("townsman", PulseDegrees, metersAt(at), kind: SweepKind.Neutral) },
            };
        }

        /// <summary>How far the townsman is at a moment of his walk.</summary>
        public static double PulseWalkMeters(double at) => PulseFarMeters + (PulseNearMeters - PulseFarMeters) * Math.Min(1, at / PulseWalkSeconds);

        /// <summary>A listener who stands still among these, with pulses on and no key pressed.</summary>
        public static StageWorld Pulsing(IReadOnlyList<Someone> around)
        {
            StageWorld world = TownSquare(around);
            world.PulsesOn = true;
            world.Presses = Array.Empty<double>();
            return world;
        }

        /// <summary>The same with the path beacon on, the path leading straight ahead.</summary>
        public static StageWorld PulsingWithTheBeacon()
        {
            StageWorld world = Pulsing(PulsesBesideTheBeacon);
            world.Path = _ => new BeaconPoint(0f, (float)BeaconMeters, 0f, isTarget: false);
            return world;
        }

        /// <summary>Pulses, and the key that sweeps everything pressed a while in.</summary>
        public static StageWorld PulsingWithASweep()
        {
            StageWorld world = Pulsing(PulsesAroundASweep);
            world.Presses = new[] { PulsesSweepPressAt };
            return world;
        }

        /// <summary>The people of round 146's comparison around a listener who stands still, with pulses on at a pace, and no key pressed.</summary>
        public static StageWorld PulsingTogether(PulsePace pace)
        {
            IReadOnlyList<SweepThing> things = PulsesBeginTogether
                .Select(one => StageScript.Thing(one.Key, one.Value.Degrees, one.Value.Meters, kind: one.Value.Kind))
                .ToList();
            return new StageWorld { Things = _ => things, PulsesOn = true, Presses = Array.Empty<double>(), Pace = pace };
        }

        /// <summary>How far away the path's next bend is in the scene of the beacon's sounds.</summary>
        public const double BeaconMeters = 12;

        /// <summary>How long each of the beacon's sounds plays after its words, and without them.</summary>
        public const double BeaconSeconds = 3, BeaconAgainSeconds = 2;

        /// <summary>
        /// How the beacon sounds for each way of standing to the path, in the order the
        /// scene plays them: the words, and where the path leads. "A little" is twenty
        /// degrees: off course, and the closest to on course a player has to tell from it.
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<string, double>> BeaconParts = new[]
        {
            new KeyValuePair<string, double>(BeaconOnCourse, 0),
            new KeyValuePair<string, double>(BeaconLittleRight, 20),
            new KeyValuePair<string, double>(BeaconLittleLeft, -20),
            new KeyValuePair<string, double>(BeaconRight, 60),
            new KeyValuePair<string, double>(BeaconLeft, -60),
            new KeyValuePair<string, double>(BeaconBehind, 180),
        };

        /// <summary>The two distances of the scene that sets far against behind: the coding's near end and its far end.</summary>
        public const double NearMeters = 2, FarMeters = 60;

        /// <summary>How long the ping plays from each spoken distance.</summary>
        public const double SpokenDistanceSeconds = 2;

        /// <summary>
        /// The distances the voice says in the scene with the meters spoken (round 105),
        /// from the coding's far end to its near end. Round 106, by the listener's ear:
        /// every ten meters from sixty down to twenty, then the nearer ones. Each has a
        /// step of pitch to itself since the steps became half a semitone.
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<string, double>> SpokenDistances = new[]
        {
            new KeyValuePair<string, double>("Sixty.", 60),
            new KeyValuePair<string, double>("Fifty.", 50),
            new KeyValuePair<string, double>("Forty.", 40),
            new KeyValuePair<string, double>("Thirty.", 30),
            new KeyValuePair<string, double>("Twenty.", 20),
            new KeyValuePair<string, double>("Fifteen.", 15),
            new KeyValuePair<string, double>("Ten.", 10),
            new KeyValuePair<string, double>("Six.", 6),
            new KeyValuePair<string, double>("Four.", 4),
            new KeyValuePair<string, double>("Two.", 2),
        };

        /// <summary>
        /// The sound check's tick (F11) as a cue: one tone of 2,000 Hz, sixty milliseconds,
        /// no overtones. A listener asked to try it as a cue (round 105) and liked it, so
        /// it is one of the mod's cue sounds since round 106 (<see cref="CueSounds.Tick"/>).
        /// </summary>
        public static CueSpec TickSpec => CueSounds.Tick;

        public const double TurnSeconds = 8;
        public const double ApproachSeconds = 8;

        private const double Apart = 0.35;

        /// <summary>The quiet between two parts of a scene.</summary>
        public const double Pause = 0.4;

        public static IReadOnlyList<Audition> All(CueCoding coding)
        {
            CueVersions ping = CueVersions.Build("Ping", CueSounds.Ping, coding);
            CueVersions tock = CueVersions.Build("Tock", CueSounds.Tock, coding);
            var bank = new CueBank(coding);
            return new[]
            {
                LeftAndRight(coding, ping),
                EightDirections(coding, ping),
                AheadAndBehind(coding, ping),
                AboveLevelBelow(coding, ping),
                NearAndFar(coding, ping),
                ATurn(coding, ping),
                TwoKinds(coding, ping, tock),
                ACrowd(coding, ping, tock),
                ASteadyTone(coding),
                FarOrBehind(coding, ping),
                CloserWithTheMetersSpoken(coding, ping),
                PingOrTick(coding, ping, CueVersions.Build("Tick", TickSpec, coding)),
                TheBeaconsSounds(coding, bank),
                AWalkWithTheBeacon(coding, bank),
                ASweepFromLeftToRight(coding, bank),
                ASweepAheadAndBehind(coding, bank),
                ASweepNearAndFar(coding, bank),
                ASweepOfTwelve(coding, bank),
                ASweepWithTheBeacon(coding, bank),
                ThreeSoundsForPeople(coding, bank),
                PeopleAheadAndBehind(coding, bank),
                SweepsOfATownSquare(coding, bank),
                ASweepWhileTheBeaconGoesOn(coding, bank),
                APulseComesCloser(coding, bank),
                PulsesOfFourPeople(coding, bank),
                ACrowdOfPulses(coding, bank),
                PulsesWithTheBeacon(coding, bank),
                PulsesAndASweep(coding, bank),
            };
        }

        /// <summary>The comparisons: one scene played two ways each, for a listener who is not told which is which.</summary>
        public static IReadOnlyList<Comparison> Comparisons(CueCoding coding)
        {
            CueVersions ping = CueVersions.Build("Ping", CueSounds.Ping, coding);
            var bank = new CueBank(coding);
            return new[]
            {
                DiagonalAgainstSide(coding, ping),
                APaceOfOnesOwnAgainstOnePaceForAll(coding, bank),
            };
        }

        /// <summary>
        /// Round 146, after the owner's answers on the calm pace: people who are no
        /// enemies each on a beat of their own, no longer one after the other. What is
        /// left to the ear is whether each keeps a pace a little their own, or all one
        /// pace. The second is a round that comes back the same every two seconds, with
        /// its double; the first never comes back the same. Round 145's two comparisons
        /// are gone from here: both were answered, and one way of each was the bar,
        /// which the mod no longer has.
        /// </summary>
        private static Comparison APaceOfOnesOwnAgainstOnePaceForAll(CueCoding coding, CueBank bank)
        {
            SoundScene Part(string way, PulsePace pace)
            {
                var scene = new SoundScene(coding);
                scene.Say(way);
                scene.Say(PulsesAroundYouLabel);
                scene.Say(PulsesBeginTogetherLabel);
                StageScript.Add(scene, PulsingTogether(pace), bank, seconds: PulsesOwnPaceSeconds);
                scene.Wait(Pause);
                return scene;
            }

            return new Comparison(
                "two who begin together, two ways",
                "Which way would you keep for people who are no enemies: way one, way two, or neither?",
                "Way one: each person keeps a pace a little their own, between 1.8 and 2.2 seconds, as the build of round 146 plays them. "
                + "The two who begin together part again, and now and then two of the four fall together for a moment. "
                + "Way two: everyone keeps exactly 2 seconds. The two who begin together sound as a double at every round, "
                + "and every round is the same as the one before.",
                new KeyValuePair<RenderLayout, SoundScene>(RenderLayout.Binaural, Part(FirstWay, PulsePace.Calm)),
                new KeyValuePair<RenderLayout, SoundScene>(
                    RenderLayout.Binaural, Part(SecondWay, new PulsePace(PulsePace.CalmSeconds, ownPaceWithin: 0))));
        }

        /// <summary>
        /// The pair of directions that is harder than the rest (round 103): ahead
        /// and to the right against straight to the right, with behind and to the right
        /// beside them. First through the sound library's own ear data, then through the
        /// mod's own head model.
        /// </summary>
        private static Comparison DiagonalAgainstSide(CueCoding coding, CueVersions ping)
        {
            SoundScene Part(string way)
            {
                var scene = new SoundScene(coding);
                scene.Say(way);
                foreach (KeyValuePair<string, double> direction in new[]
                {
                    new KeyValuePair<string, double>(AheadRight, 45),
                    new KeyValuePair<string, double>(Right, 90),
                    new KeyValuePair<string, double>(BehindRight, 135),
                })
                {
                    scene.Say(direction.Key);
                    scene.Cues(ping, Spot.At(direction.Value, 5), 3, Apart);
                    scene.Wait(Pause);
                }

                scene.Say(DiagonalThenSide);
                for (int i = 0; i < 4; i++)
                {
                    scene.Cues(ping, Spot.At(45, 5), 1, 0.5);
                    scene.Cues(ping, Spot.At(90, 5), 1, 0.5);
                }

                scene.Wait(Pause);
                return scene;
            }

            return new Comparison(
                "ahead-right against right, two ways",
                "In which way is \"ahead and to the right\" easier to tell from \"right\": way one, way two, or neither?",
                "Way one: the sound library's own ear data, as in the \"binaural\" folder. Way two: the mod's own head model, as in the \"head model\" folder.",
                new KeyValuePair<RenderLayout, SoundScene>(RenderLayout.Binaural, Part(FirstWay)),
                new KeyValuePair<RenderLayout, SoundScene>(RenderLayout.BinauralHeadModel, Part(SecondWay)));
        }

        private static Audition LeftAndRight(CueCoding coding, CueVersions ping)
        {
            var scene = new SoundScene(coding);
            scene.Say(Left);
            scene.Cues(ping, Spot.At(-90, 5), 3, Apart);
            scene.Wait(Pause);
            scene.Say(Right);
            scene.Cues(ping, Spot.At(90, 5), 3, Apart);
            scene.Wait(Pause);
            scene.Say("Left and right, taking turns.");
            for (int i = 0; i < 3; i++)
            {
                scene.Cues(ping, Spot.At(-90, 5), 1, 0.45);
                scene.Cues(ping, Spot.At(90, 5), 1, 0.45);
            }

            return new Audition("01 left and right", "Is left on the left and right on the right?", scene);
        }

        private static Audition EightDirections(CueCoding coding, CueVersions ping)
        {
            var scene = new SoundScene(coding);
            var directions = new[]
            {
                new KeyValuePair<string, double>(Ahead, 0),
                new KeyValuePair<string, double>(AheadRight, 45),
                new KeyValuePair<string, double>(Right, 90),
                new KeyValuePair<string, double>(BehindRight, 135),
                new KeyValuePair<string, double>(Behind, 180),
                new KeyValuePair<string, double>("Behind and to the left.", 225),
                new KeyValuePair<string, double>(Left, 270),
                new KeyValuePair<string, double>("Ahead and to the left.", 315),
            };
            foreach (KeyValuePair<string, double> direction in directions)
            {
                scene.Say(direction.Key);
                scene.Cues(ping, Spot.At(direction.Value, 5), 3, Apart);
                scene.Wait(Pause);
            }

            return new Audition("02 eight directions", "Can you tell each of the eight directions? Which ones are hard to tell apart?", scene);
        }

        private static Audition AheadAndBehind(CueCoding coding, CueVersions ping)
        {
            var scene = new SoundScene(coding);
            scene.Say(Ahead);
            scene.Cues(ping, Spot.At(0, 5), 3, Apart);
            scene.Wait(Pause);
            scene.Say(Behind);
            scene.Cues(ping, Spot.At(180, 5), 3, Apart);
            scene.Wait(Pause);
            scene.Say("Ahead and behind, taking turns.");
            for (int i = 0; i < 4; i++)
            {
                scene.Cues(ping, Spot.At(0, 5), 1, 0.5);
                scene.Cues(ping, Spot.At(180, 5), 1, 0.5);
            }

            return new Audition("03 ahead and behind", "Does behind sound duller than ahead? Would that be enough to tell them apart without the words?", scene);
        }

        private static Audition AboveLevelBelow(CueCoding coding, CueVersions ping)
        {
            // All three are ten meters away, so that the pitch that says the distance is
            // the same for them and only the glide differs.
            Spot level = Spot.At(0, 10), above = Spot.At(0, 8, up: 6), below = Spot.At(0, 8, up: -6);
            var scene = new SoundScene(coding);
            scene.Say(Level);
            scene.Cues(ping, level, 3, Apart);
            scene.Wait(Pause);
            scene.Say(Above);
            scene.Cues(ping, above, 3, Apart);
            scene.Wait(Pause);
            scene.Say(Below);
            scene.Cues(ping, below, 3, Apart);
            scene.Wait(Pause);
            scene.Say("Above, level, below, taking turns.");
            for (int i = 0; i < 2; i++)
            {
                scene.Cues(ping, above, 1, 0.5);
                scene.Cues(ping, level, 1, 0.5);
                scene.Cues(ping, below, 1, 0.5);
            }

            return new Audition("04 above, level, below", "Do you hear the pitch rise for above and fall for below?", scene);
        }

        private static Audition NearAndFar(CueCoding coding, CueVersions ping)
        {
            var scene = new SoundScene(coding);
            scene.Say(ComingCloser);
            scene.Repeat(ping, ApproachSeconds, progress => Spot.At(0, 60 * Math.Pow(2.0 / 60.0, progress)));
            scene.Wait(ApproachSeconds + Pause);
            scene.Say(GoingAway);
            scene.Repeat(ping, ApproachSeconds, progress => Spot.At(0, 2 * Math.Pow(30, progress)));
            scene.Wait(ApproachSeconds + Pause);
            return new Audition(
                "05 near and far",
                "Do you hear it come closer and go away? Nearer is faster, louder and, new, higher in pitch. Can you judge the distance by the pitch? Is the far end still easy to hear?",
                scene);
        }

        private static Audition ATurn(CueCoding coding, CueVersions ping)
        {
            // Turning to the right moves everything around you to the left.
            var scene = new SoundScene(coding);
            scene.Say(TurnRight);
            scene.Repeat(ping, TurnSeconds, progress => Spot.At(-360 * progress, 5));
            scene.Wait(TurnSeconds + Pause);
            scene.Say(TurnLeft);
            scene.Repeat(ping, TurnSeconds, progress => Spot.At(360 * progress, 5));
            scene.Wait(TurnSeconds + Pause);
            return new Audition("06 a turn", "Can you follow the sound all the way around you? Does it jump or click anywhere?", scene);
        }

        private static Audition TwoKinds(CueCoding coding, CueVersions ping, CueVersions tock)
        {
            var scene = new SoundScene(coding);
            scene.Say("A ping on the left and a knock on the right, taking turns.");
            for (int i = 0; i < 4; i++)
            {
                scene.Cues(ping, Spot.At(-60, 5), 1, 0.45);
                scene.Cues(tock, Spot.At(60, 5), 1, 0.45);
            }

            scene.Wait(Pause);
            scene.Say("Both at once, each at its own pace. The ping is near, the knock is far.");
            scene.Repeat(ping, 5, _ => Spot.At(-60, 4));
            scene.Repeat(tock, 5, _ => Spot.At(60, 15), startAfter: 0.08);
            scene.Wait(5 + Pause);
            return new Audition("07 two kinds of sound", "Are the two sounds easy to tell apart? Are they about equally loud?", scene);
        }

        private static Audition ACrowd(CueCoding coding, CueVersions ping, CueVersions tock)
        {
            var knocks = new[]
            {
                new KeyValuePair<double, double>(-110, 6),
                new KeyValuePair<double, double>(-60, 15),
                new KeyValuePair<double, double>(-20, 30),
                new KeyValuePair<double, double>(30, 9),
                new KeyValuePair<double, double>(75, 22),
                new KeyValuePair<double, double>(140, 12),
            };

            const double seconds = 9;
            var scene = new SoundScene(coding);
            scene.Say("Six knocks around you, near and far. One ping moves from your left to your right, in front of you.");
            for (int i = 0; i < knocks.Length; i++)
            {
                KeyValuePair<double, double> knock = knocks[i];
                scene.Repeat(tock, seconds, _ => Spot.At(knock.Key, knock.Value), startAfter: 0.07 * i);
            }

            scene.Repeat(ping, seconds, progress => Spot.At(-60 + 120 * progress, 6), startAfter: 0.03);
            scene.Wait(seconds + Pause);
            return new Audition("08 a crowd", "Can you follow the ping among the knocks? Can you tell near knocks from far ones? A far knock is lower in pitch now.", scene);
        }

        private static Audition ASteadyTone(CueCoding coding)
        {
            // A pure tone that never stops is where a click would be heard first.
            var tone = new short[SoundScene.Rate / 10];
            for (int i = 0; i < tone.Length; i++)
            {
                tone[i] = (short)Math.Round(0.2 * short.MaxValue * Math.Sin(2 * Math.PI * 500 * i / SoundScene.Rate));
            }

            var scene = new SoundScene(coding);
            scene.Say("A steady tone ahead of you. You turn to the right, once around, slowly.");
            Circle(scene, tone, seconds: 4, turns: 1);
            scene.Wait(4 + Pause);
            scene.Say("Now three times around, quickly.");
            Circle(scene, tone, seconds: 3, turns: 3);
            scene.Wait(3 + Pause);
            return new Audition("09 a steady tone going around", "Is the tone smooth all the way around, without clicks or crackle?", scene);
        }

        private static Audition FarOrBehind(CueCoding coding, CueVersions ping)
        {
            // The two signs that could be mistaken for each other, side by side: far is
            // the lower and quieter sound, behind the duller one at its own pitch. The
            // cues come at one fixed pace here, so the pace gives nothing away.
            var places = new[]
            {
                new KeyValuePair<string, Spot>(NearAhead, Spot.At(0, NearMeters)),
                new KeyValuePair<string, Spot>(FarAhead, Spot.At(0, FarMeters)),
                new KeyValuePair<string, Spot>(NearBehind, Spot.At(180, NearMeters)),
                new KeyValuePair<string, Spot>(FarBehind, Spot.At(180, FarMeters)),
            };

            var scene = new SoundScene(coding);
            foreach (KeyValuePair<string, Spot> place in places)
            {
                scene.Say(place.Key);
                scene.Cues(ping, place.Value, 3, Apart);
                scene.Wait(Pause);
            }

            scene.Say("All four, taking turns, in the same order.");
            for (int i = 0; i < 2; i++)
            {
                foreach (KeyValuePair<string, Spot> place in places)
                {
                    scene.Cues(ping, place.Value, 1, 0.6);
                }
            }

            return new Audition(
                "10 far or behind",
                "Can you tell far from behind? Far is the lower and quieter sound; behind is the duller sound at its own pitch.",
                scene);
        }

        private static Audition CloserWithTheMetersSpoken(CueCoding coding, CueVersions ping)
        {
            // Round 105, a listener's ask: say the meters with the ping, from sixty down to
            // two, so the pitch can be judged against a number while it plays. From each
            // spoken distance the ping plays as the game would play it there: at that
            // distance's pitch, pace and volume.
            var scene = new SoundScene(coding);
            scene.Say("Coming closer. A voice says the meters, then the ping plays from there.");
            foreach (KeyValuePair<string, double> spoken in SpokenDistances)
            {
                scene.Say(spoken.Key);
                scene.Repeat(ping, SpokenDistanceSeconds, _ => Spot.At(0, spoken.Value));
                scene.Wait(SpokenDistanceSeconds + 0.3);
            }

            // Once more without the pace and the pauses: the steps of pitch as a row.
            // (The label's constant keeps its name from when there were eight.)
            scene.Say(AllEightAgain);
            foreach (KeyValuePair<string, double> spoken in SpokenDistances)
            {
                scene.Cues(ping, Spot.At(0, spoken.Value), 1, 0.5);
            }

            return new Audition(
                "11 closer, with the meters spoken",
                "Does each ping fit its number? Is the change of pitch from sixty meters to two about right, too small or too big?",
                scene);
        }

        private static Audition PingOrTick(CueCoding coding, CueVersions ping, CueVersions tick)
        {
            // Round 105, a listener's ask: try the sound check's tick as a cue. The same
            // places for each sound: around the listener, then an approach.
            const double closerSeconds = 6;
            var scene = new SoundScene(coding);
            scene.Say("First the ping, then the tick.");
            scene.Say("Each plays around you: ahead, right, behind, left, and again.");
            scene.Say("Then it comes closer, from sixty meters to two.");
            foreach (KeyValuePair<CueVersions, string[]> part in new[]
            {
                new KeyValuePair<CueVersions, string[]>(ping, new[] { PingAround, PingCloser }),
                new KeyValuePair<CueVersions, string[]>(tick, new[] { TickAround, TickCloser }),
            })
            {
                scene.Say(part.Value[0]);
                for (int round = 0; round < 2; round++)
                {
                    foreach (double degrees in new[] { 0.0, 90.0, 180.0, 270.0 })
                    {
                        scene.Cues(part.Key, Spot.At(degrees, 5), 1, 0.55);
                    }
                }

                scene.Wait(Pause);
                scene.Say(part.Value[1]);
                scene.Repeat(part.Key, closerSeconds, progress => Spot.At(0, 60 * Math.Pow(2.0 / 60.0, progress)));
                scene.Wait(closerSeconds + Pause);
            }

            scene.Say("Ping, then tick, taking turns, ahead of you.");
            for (int i = 0; i < 4; i++)
            {
                scene.Cues(ping, Spot.At(0, 5), 1, 0.5);
                scene.Cues(tick, Spot.At(0, 5), 1, 0.5);
            }

            return new Audition(
                "12 ping or tick",
                "Which would you rather hear as a cue, the ping or the tick? In which is behind easier to tell from ahead?",
                scene);
        }

        private static Audition TheBeaconsSounds(CueCoding coding, CueBank bank)
        {
            // Round 108: the path beacon's sounds, each with its meaning said first and
            // then all of them once more without the words. Every sound here is played by
            // the beacon itself, frame by frame, as the game will play it. Since round 109
            // on course and off course are one sound, the tick, told by where it comes
            // from: so the scene also plays the path a little to each side.
            var scene = new SoundScene(coding);
            scene.Say("The path beacon.");
            scene.Say("It sounds where your path leads.");
            foreach (KeyValuePair<string, double> part in BeaconParts)
            {
                double degrees = part.Value;
                if (part.Key == BeaconLittleRight || part.Key == BeaconRight)
                {
                    scene.Say(BeaconOffCourse); // a label of its own: two sentences in one label do not fit its slot
                }

                scene.Say(part.Key);
                BeaconScript.Add(scene, BeaconSeconds, _ => BeaconScript.Standing(degrees, BeaconMeters), bank);
                scene.Wait(Pause);
            }

            scene.Say("Again, without the words.");
            scene.Say(BeaconAgain);
            foreach (KeyValuePair<string, double> part in BeaconParts)
            {
                double degrees = part.Value;
                BeaconScript.Add(scene, BeaconAgainSeconds, _ => BeaconScript.Standing(degrees, BeaconMeters), bank);
                scene.Wait(Pause);
            }

            return new Audition(
                "13 the path beacon, on course and off course",
                "On course and off course are the same tick now. Can you tell them apart by where the tick comes from, also when the path is only a little to one side?",
                scene);
        }

        private static Audition AWalkWithTheBeacon(CueCoding coding, CueBank bank)
        {
            // Round 108: the beacon over a scripted walk, with no words while it lasts.
            BeaconWalk walk = BeaconWalk.Simulate();
            var scene = new SoundScene(coding);
            scene.Say("A walk with the path beacon.");
            scene.Say("Straight on to a bend, where the path turns to the right.");
            scene.Say(BeaconWalkStart);
            BeaconScript.Add(scene, walk.Seconds, walk.At, bank);
            scene.Say(BeaconWalkEnd);
            return new Audition(
                "14 a walk with the path beacon",
                "Can you follow the walk: the bend coming closer, the path going off to the right, and the moment you are on course again?",
                scene);
        }

        // Round 111, step 3 of the sound engine: the sweep. Every sound of these scenes
        // is played by the sweep itself, frame by frame, as the game will play it, and
        // the line it says afterwards is laid in where the screen reader would say it.

        private static Audition ASweepFromLeftToRight(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("A sweep of what is around you.");
            scene.Say("One sound for each thing, from left to right.");
            scene.Say(SweepThree);
            StageScript.Add(scene, Standing(SweepThreeThings), bank);
            scene.Wait(Pause);
            scene.Say("The same again.");
            StageScript.Add(scene, Standing(SweepThreeThings), bank);
            scene.Wait(Pause);
            scene.Say("Now five things.");
            scene.Say(SweepUntold);
            StageScript.Add(scene, Standing(SweepFiveThings), bank);
            scene.Wait(SweepAnswerPause);
            scene.Say("They were.");
            scene.Say("Left, ahead and to the left, ahead, ahead and to the right, right.");
            return new Audition(
                "15 a sweep, from left to right",
                "In the last sweep, before you were told: could you say where each of the five things was?",
                scene);
        }

        private static Audition ASweepAheadAndBehind(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("A sweep with things behind you.");
            scene.Say("First what is ahead of you, and beside you.");
            scene.Say("Then, after a pause, what is behind you.");
            scene.Say(SweepTwoAndTwo);
            StageScript.Add(scene, Standing(SweepTwoAndTwoThings), bank);
            scene.Wait(Pause);
            scene.Say("The same again.");
            StageScript.Add(scene, Standing(SweepTwoAndTwoThings), bank);
            scene.Wait(Pause);
            scene.Say("Now four things.");
            scene.Say(SweepUntold);
            StageScript.Add(scene, Standing(SweepFourThings), bank);
            scene.Wait(SweepAnswerPause);
            scene.Say("They were.");
            scene.Say("Left, ahead, right, and one behind you on the right.");
            return new Audition(
                "16 a sweep, ahead and behind",
                "Do the pause and the duller sound tell you which things are behind you?",
                scene);
        }

        private static Audition ASweepNearAndFar(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("A sweep with near and far things.");
            scene.Say("A near thing is higher, and louder.");
            scene.Say(SweepNearFar);
            StageScript.Add(scene, Standing(SweepNearFarThings), bank);
            scene.Wait(Pause);
            scene.Say("Now the other way around.");
            scene.Say(SweepFarNear);
            StageScript.Add(scene, Standing(SweepFarNearThings), bank);
            scene.Wait(Pause);
            scene.Say("Now four things.");
            scene.Say(SweepUntold);
            StageScript.Add(scene, Standing(SweepNearFarUntold), bank);
            scene.Wait(SweepAnswerPause);
            scene.Say("They were.");
            scene.Say("Near, far, far, near.");
            return new Audition(
                "17 a sweep, near and far",
                "In one sweep, can you tell the near things from the far ones?",
                scene);
        }

        private static Audition ASweepOfTwelve(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("A sweep of twelve things.");
            scene.Say(SweepTwelve);
            StageScript.Add(scene, Standing(SweepTwelveThings), bank);
            scene.Wait(Pause);
            scene.Say("The same again.");
            StageScript.Add(scene, Standing(SweepTwelveThings), bank);
            return new Audition(
                "18 a sweep of twelve",
                "Is the pace of the sweep right, too fast, or too slow?",
                scene);
        }

        private static Audition ASweepWithTheBeacon(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("The path beacon ticks ahead of you.");
            scene.Say("Then a sweep of five things.");
            scene.Say(SweepWithBeacon);
            StageScript.Add(scene, StandingWithTheBeacon(), bank, afterLastLine: SweepBeaconAfter);
            return new Audition(
                "19 a sweep while the path beacon ticks",
                "Is it clear that the beacon rests while the sweep plays, and comes back afterwards?",
                scene);
        }

        // Round 121: a sound for each kind of person. Where a scene tests its listener, it
        // numbers each sound, leaves time for an answer, and then gives the right one.

        private static Audition ThreeSoundsForPeople(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("Three sounds for people.");
            foreach (SweepKind kind in People)
            {
                scene.Say(NameOf(kind));
                scene.Cues(bank.Cue(kind.DefaultCue), Spot.At(0, PeopleMeters), 3, 0.5);
                scene.Wait(Pause);
            }

            scene.Say("Again, in the same order.");
            foreach (SweepKind kind in People)
            {
                scene.Cues(bank.Cue(kind.DefaultCue), Spot.At(0, PeopleMeters), 1, 0.7);
            }

            scene.Wait(Pause);
            scene.Say("Now six, near and far.");
            scene.Say("Which kind is it?");
            Untold(scene, bank, PeopleUntold, someone => NameOf(someone.Kind));
            return new Audition(
                "20 three sounds for people",
                "Six sounds come without a word, and you are told after each one. Did you know each of them before you were told?",
                scene);
        }

        private static Audition PeopleAheadAndBehind(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("People ahead of you, and behind you.");
            scene.Say("Each one twice ahead, then twice behind.");
            foreach (SweepKind kind in People)
            {
                scene.Say(NameOf(kind));
                scene.Cues(bank.Cue(kind.DefaultCue), Spot.At(0, PeopleMeters), 2, 0.5);
                scene.Wait(Pause);
                scene.Cues(bank.Cue(kind.DefaultCue), Spot.At(180, PeopleMeters), 2, 0.5);
                scene.Wait(Pause);
            }

            scene.Say("Now six, near and far.");
            scene.Say("Is it ahead, or behind?");
            Untold(scene, bank, PeopleBehindUntold, WhereIs);
            return new Audition(
                "21 people ahead and behind",
                "Six sounds come without a word, and you are told after each one. Did you know ahead from behind before you were told?",
                scene);
        }

        private static void Untold(SoundScene scene, CueBank bank, IReadOnlyList<Someone> people, Func<Someone, string> answer)
        {
            scene.Say(ToldAfterEach);
            for (int i = 0; i < people.Count; i++)
            {
                scene.Say(Numbers[i]);
                scene.Cue(bank.Cue(people[i].Kind.DefaultCue), Spot.At(people[i].Degrees, people[i].Meters));
                scene.Wait(GuessPause);
                scene.Say(answer(people[i]));
                scene.Wait(Pause);
            }
        }

        private static Audition SweepsOfATownSquare(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("Three sweeps of a town square.");
            scene.Say("Is an enemy there, and where?");
            foreach ((string sweep, IReadOnlyList<Someone> around, string answer) in new[]
            {
                (FirstSweep, SquareWithoutEnemy, "There was no enemy."),
                (SecondSweep, SquareWithEnemyRight, "The enemy was ahead and to the right."),
                (ThirdSweep, SquareWithEnemyBehind, "The enemy was behind you, on the left."),
            })
            {
                scene.Say(sweep);
                StageScript.Add(scene, TownSquare(around), bank);
                scene.Wait(SweepAnswerPause);
                scene.Say(answer);
                scene.Wait(Pause);
            }

            return new Audition(
                "22 three sweeps of a town square",
                "In each sweep, before the voice counted: did you hear whether an enemy was there, and where?",
                scene);
        }

        private static Audition ASweepWhileTheBeaconGoesOn(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("The path beacon ticks ahead of you.");
            scene.Say("Then a sweep of five things.");
            scene.Say(BeaconGoesOn);
            StageScript.Add(scene, StandingWithTheBeacon(goesOn: true), bank, afterLastLine: SweepBeaconAfter);
            return new Audition(
                "23 a sweep while the path beacon goes on",
                "This is the new option, \"Path beacon during a sweep\". Would you play with it on, or off?",
                scene);
        }

        // Round 144: pulses. Each scene plays the real system over a scripted stretch.

        private static Audition APulseComesCloser(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("Pulses.");
            scene.Say("A townsman keeps one pace.");
            scene.Say("He is ahead and to the right.");
            scene.Say(PulseFar);
            StageScript.Add(scene, OnePulsing(_ => PulseFarMeters), bank, seconds: PulseStandSeconds);
            scene.Wait(Pause);
            scene.Say(PulseComing);
            StageScript.Add(scene, OnePulsing(PulseWalkMeters), bank, seconds: PulseWalkSeconds);
            scene.Wait(Pause);
            scene.Say(PulseNear);
            StageScript.Add(scene, OnePulsing(_ => PulseNearMeters), bank, seconds: PulseStandSeconds);
            return new Audition(
                "24 a pulse comes closer",
                "His pace stays the same now. Do you still hear him come closer, by how high and how loud his sound is?",
                scene);
        }

        private static Audition PulsesOfFourPeople(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("Pulses of four people around you.");
            scene.Say("Three times.");
            scene.Say("Is an enemy there, and where?");
            for (int i = 0; i < PulsesOfFour.Count; i++)
            {
                scene.Say(Numbers[i]);
                StageScript.Add(scene, Pulsing(PulsesOfFour[i]), bank, seconds: PulsesGroupSeconds);
                scene.Wait(SweepAnswerPause);
                scene.Say(EnemyAnswer(PulsesOfFour[i]));
                scene.Wait(Pause);
            }

            return new Audition(
                "25 pulses of four people",
                "In each of the three, before the voice said it: did you hear whether an enemy was there, and where?",
                scene);
        }

        private static Audition ACrowdOfPulses(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("A crowd of pulses.");
            for (int part = 0; part < PulsesCrowdSizes.Count; part++)
            {
                scene.Say(PulsesCrowdLabels[part]);
                StageScript.Add(scene, Pulsing(PulsesCrowd.Take(PulsesCrowdSizes[part]).ToList()), bank, seconds: PulsesGroupSeconds);
                scene.Wait(Pause);
            }

            return new Audition(
                "26 a crowd of pulses",
                "With four, the most that pulse at once: do you still hear each one, and where they stand?",
                scene);
        }

        private static Audition PulsesWithTheBeacon(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("The path beacon ticks ahead of you.");
            scene.Say(PulsesAroundBeacon);
            StageScript.Add(scene, PulsingWithTheBeacon(), bank, seconds: PulsesGroupSeconds + 2);
            return new Audition(
                "27 pulses with the path beacon",
                "Can you still follow the beacon's tick among the people?",
                scene);
        }

        private static Audition PulsesAndASweep(CueCoding coding, CueBank bank)
        {
            var scene = new SoundScene(coding);
            scene.Say("Three people pulse around you.");
            scene.Say(PulsesBeforeSweep);
            StageScript.Add(scene, PulsingWithASweep(), bank, afterLastLine: PulsesAfterSweep);
            return new Audition(
                "28 pulses and a sweep",
                "After a short quiet the sweep plays five sounds. Do you hear all five, the first of them the townsman's coo on your left?",
                scene);
        }

        /// <summary>A looping tone from the cursor on, carried around the listener, moved sixty times a second as a game would.</summary>
        private static void Circle(SoundScene scene, short[] tone, double seconds, int turns)
        {
            const int updatesPerSecond = 60;
            const double fade = 0.1;
            double start = scene.Seconds;
            string voice = "tone at " + start;

            scene.Do(run => run.Voices[voice] = run.Device.Play(run.Buffer(tone), new SoundPlacement(0f, 0f, 1f, 0f), loop: true));
            for (int i = 1; i <= seconds * updatesPerSecond; i++)
            {
                double t = i / (double)updatesPerSecond;
                double angle = -2 * Math.PI * turns * t / seconds; // turning right moves everything to the left
                float gain = (float)Math.Max(0, Math.Min(1, Math.Min(t / fade, (seconds - t) / fade)));
                var place = new SoundPlacement((float)Math.Sin(angle), 0f, (float)Math.Cos(angle), gain);
                scene.DoAt(start + t, run => run.Device.Move(run.Voices[voice], place));
            }

            scene.DoAt(start + seconds + 0.02, run => run.Device.Stop(run.Voices[voice]));
        }
    }
}
