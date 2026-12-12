using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// A scripted stretch for the mod's sound systems together: the listener and the
    /// things around them at each moment, when the sweep key is pressed, where the
    /// path beacon is on, where the path leads, and whether pulses are on.
    /// </summary>
    internal sealed class StageWorld
    {
        /// <summary>The one category the sweep is of, as its line says it. Null: everything around the listener.</summary>
        public string? Category { get; set; }

        /// <summary>The listener at a time into the stretch. Left as it is: at the origin, heading north.</summary>
        public Func<double, ListenerPose> Listener { get; set; } = _ => new ListenerPose(0f, 0f, 0f, 0f, 1f);

        /// <summary>The things around the listener at a time into the stretch.</summary>
        public Func<double, IReadOnlyList<SweepThing>> Things { get; set; } = _ => Array.Empty<SweepThing>();

        /// <summary>When the sweep key is pressed, in seconds into the stretch.</summary>
        public IReadOnlyList<double> Presses { get; set; } = new[] { 0.0 };

        /// <summary>Where the path leads at a time, for a beacon that is on. Null: there is no beacon.</summary>
        public Func<double, BeaconPoint?>? Path { get; set; }

        /// <summary>The option that lets the beacon go on during a sweep.</summary>
        public bool GuidanceGoesOn { get; set; }

        /// <summary>Whether pulses are on (round 144): everyone around the listener sounds by themselves, for the whole stretch.</summary>
        public bool PulsesOn { get; set; }

        /// <summary>Which kinds pulse. Left as it is: the people and not the things, as pulses start.</summary>
        public Func<SweepKind, bool> PulseKinds { get; set; } = Pulses.StartsOnFor;

        /// <summary>The pace of pulses (round 145). Left as it is: the mod's own, with the calm pace for people who are no enemies.</summary>
        public PulsePace Pace { get; set; } = PulsePace.Calm;
    }

    /// <summary>What a scripted stretch played and said, each with its time into the stretch.</summary>
    internal sealed class StageResult
    {
        public List<PlayedSound> Sounds { get; } = new List<PlayedSound>();

        public List<KeyValuePair<double, string>> Lines { get; } = new List<KeyValuePair<double, string>>();

        /// <summary>How long the stretch ran.</summary>
        public double Seconds { get; set; }
    }

    /// <summary>
    /// The real sweep, the real path beacon and the real pulses under one director, over
    /// a scripted stretch (round 111; pulses since round 144): the game's frames are
    /// played to them one by one, sixty a second, in the order the game ticks them (the
    /// sweep's key, the sweep, the beacon, pulses). What they play and say is written
    /// down with its time. The auditions lay that into a scene, so a listener hears them
    /// as the game would play them; the tests assert on the same list.
    /// </summary>
    internal static class StageScript
    {
        public const int FramesASecond = BeaconScript.FramesASecond;

        private const double Longest = 120;

        /// <summary>A thing by its bearing from a listener at the origin who heads north: degrees clockwise, and meters.</summary>
        public static SweepThing Thing(string id, double degrees, double meters, double up = 0, SweepKind? kind = null)
        {
            double radians = degrees * Math.PI / 180.0;
            return new SweepThing(id, kind ?? SweepKind.Thing, (float)(Math.Sin(radians) * meters), (float)(Math.Cos(radians) * meters), (float)up);
        }

        /// <summary>Things that stand still, named by their place in the list.</summary>
        public static IReadOnlyList<SweepThing> Things(IEnumerable<KeyValuePair<double, double>> degreesAndMeters)
        {
            return degreesAndMeters.Select((place, index) => Thing("thing " + index, place.Key, place.Value)).ToList();
        }

        /// <param name="seconds">How long the stretch lasts. Left out: until the last sweep's line is said, and <paramref name="afterLastLine"/> more.</param>
        public static StageResult Run(StageWorld world, CueBank bank, double? seconds = null, double afterLastLine = 0)
        {
            var device = new FakeAudioDevice();
            device.Open(out _);
            var clock = new FakeClock();
            var speech = new FakeScreenReader();
            var log = new LogService(new FakeLogSink());
            var cues = new CuePlayer(device, bank);
            var director = new SoundDirector(clock);
            var sweep = new SurroundSweep(cues, speech, log, clock, whenEnded => whenEnded(true), director, work => work())
            {
                LeavesGuidanceOn = world.GuidanceGoesOn,
            };
            PathBeacon? beacon = null;
            if (world.Path != null)
            {
                beacon = new PathBeacon(
                    cues, speech, log, clock, whenEnded => whenEnded(true), on: true, remember: null, runElsewhere: work => work(), director: director);
                beacon.EnsureOutput();
            }

            Pulses? pulses = null;
            if (world.PulsesOn)
            {
                pulses = new Pulses(cues, log, clock, whenEnded => whenEnded(true), director, on: true, remember: null, runElsewhere: work => work())
                {
                    Pace = world.Pace,
                };
                foreach (SweepKind kind in SweepKind.All)
                {
                    pulses.SetOn(kind, world.PulseKinds(kind));
                }

                pulses.EnsureOutput();
            }

            var result = new StageResult();
            double at = 0;
            Func<SweepScene?> readScene = () => new SweepScene(world.Category, world.Listener(at), world.Things(at));
            Func<string, SweepSighting?> readThing = id =>
            {
                foreach (SweepThing thing in world.Things(at))
                {
                    if (thing.Id == id)
                    {
                        return new SweepSighting(world.Listener(at), thing);
                    }
                }

                return null;
            };
            Func<BeaconPoint?> readPath = () => world.Path!(at);
            Func<PulseScene?> lookForPulses = () => new PulseScene(world.Listener(at), world.Things(at));
            Func<IReadOnlyList<string>, PulseScene?> readForPulses = ids =>
                new PulseScene(world.Listener(at), world.Things(at).Where(thing => ids.Contains(thing.Id)).ToList());

            int pressed = 0;
            double lastLineAt = double.NaN;
            for (int frame = 0; ; frame++)
            {
                at = (double)frame / FramesASecond;
                if (seconds.HasValue ? at >= seconds.Value - 1e-9 : Ended(world, pressed, sweep, lastLineAt, at, afterLastLine))
                {
                    break;
                }

                if (at > Longest)
                {
                    throw new InvalidOperationException("The scripted stretch never ended.");
                }

                int soundsBefore = device.Played.Count;
                int linesBefore = speech.Announced.Count;

                while (pressed < world.Presses.Count && world.Presses[pressed] <= at + 1e-9)
                {
                    pressed++;
                    sweep.Start(readScene, readThing);
                }

                if (sweep.IsRunning)
                {
                    sweep.Tick();
                }

                if (beacon != null)
                {
                    ListenerPose pose = world.Listener(at);
                    beacon.Tick("path", pose.X, pose.Y, pose.Z, pose.HeadingX, pose.HeadingY, readPath);
                }

                pulses?.Tick(lookForPulses, readForPulses);

                for (int i = soundsBefore; i < device.Played.Count; i++)
                {
                    (int buffer, float right, float up, float ahead, float gain) = device.Played[i];
                    short[] samples = device.Buffers[buffer - 1];
                    result.Sounds.Add(new PlayedSound(at, PlayedSounds.CueOf(samples), samples, new SoundPlacement(right, up, ahead, gain)));
                }

                for (int i = linesBefore; i < speech.Announced.Count; i++)
                {
                    result.Lines.Add(new KeyValuePair<double, string>(at, speech.Announced[i].Text));
                    lastLineAt = at;
                }

                clock.Advance(TimeSpan.FromTicks(TimeSpan.TicksPerSecond / FramesASecond));
            }

            result.Seconds = at;
            return result;
        }

        private static bool Ended(StageWorld world, int pressed, SurroundSweep sweep, double lastLineAt, double at, double afterLastLine)
        {
            return pressed >= world.Presses.Count
                && !sweep.IsRunning
                && !double.IsNaN(lastLineAt)
                && at >= lastLineAt + afterLastLine - 1e-9;
        }

        /// <summary>
        /// Lays a stretch into a scene at its cursor: every sound at its time, and each
        /// spoken line as a label at the moment it was said, as the screen reader would
        /// say it in the game. The cursor ends after the stretch, or after the last
        /// line's words when they take longer.
        /// </summary>
        public static StageResult Add(SoundScene scene, StageWorld world, CueBank bank, double? seconds = null, double afterLastLine = 0)
        {
            StageResult result = Run(world, bank, seconds, afterLastLine);
            double start = scene.Seconds;
            foreach (PlayedSound sound in result.Sounds)
            {
                PlayedSound played = sound;
                scene.DoAt(start + played.Seconds, run =>
                {
                    if (run.Device.Play(run.Buffer(played.Samples), played.Where) == 0)
                    {
                        throw new InvalidOperationException($"No voice was free for the {played.Cue} at {start + played.Seconds:F2} seconds.");
                    }
                });
            }

            foreach (KeyValuePair<double, string> line in result.Lines)
            {
                scene.Wait(Math.Max(0, start + line.Key - scene.Seconds));
                scene.Say(line.Value);
            }

            scene.Wait(Math.Max(0, start + result.Seconds - scene.Seconds));
            return result;
        }
    }
}
