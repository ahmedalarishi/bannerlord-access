using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>One moment of a scripted walk: where the walker is and heads, and where the path leads from there.</summary>
    internal readonly struct BeaconMoment
    {
        public BeaconMoment(float x, float y, float headingX, float headingY, BeaconPoint? point, float z = 0f)
        {
            X = x;
            Y = y;
            Z = z;
            HeadingX = headingX;
            HeadingY = headingY;
            Point = point;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        public float HeadingX { get; }

        public float HeadingY { get; }

        /// <summary>Null: nothing to point at (the target is reached).</summary>
        public BeaconPoint? Point { get; }
    }

    /// <summary>
    /// One sound that was played over a scripted stretch: when, which cue, and where. The
    /// beacon's script writes these down, and so does the script of the sweep and the
    /// beacon together (<see cref="StageScript"/>).
    /// </summary>
    internal sealed class PlayedSound
    {
        public PlayedSound(double seconds, string cue, short[] samples, SoundPlacement where)
        {
            Seconds = seconds;
            Cue = cue;
            Samples = samples;
            Where = where;
        }

        public double Seconds { get; }

        /// <summary>The cue's name in <see cref="CueSounds"/>.</summary>
        public string Cue { get; }

        public short[] Samples { get; }

        public SoundPlacement Where { get; }
    }

    /// <summary>
    /// The real path beacon over a scripted walk (round 108): the game's frames are
    /// played to it one by one, sixty a second, and what it plays is written down with
    /// its time. The auditions lay those sounds into a scene, so a listener hears the
    /// beacon as the game would play it; the tests assert on the same list.
    /// </summary>
    internal static class BeaconScript
    {
        public const int FramesASecond = 60;

        /// <param name="seconds">How long the stretch lasts.</param>
        /// <param name="world">The walker and the path at a time into the stretch, in seconds.</param>
        public static List<PlayedSound> Run(double seconds, Func<double, BeaconMoment> world, CueBank bank)
        {
            var device = new FakeAudioDevice();
            device.Open(out _);
            var clock = new FakeClock();
            var cues = new CuePlayer(device, bank);
            var beacon = new PathBeacon(
                cues,
                new FakeScreenReader(),
                new LogService(new FakeLogSink()),
                clock,
                whenEnded => whenEnded(true),
                on: true,
                remember: null,
                runElsewhere: work => work());
            beacon.EnsureOutput();

            var sounds = new List<PlayedSound>();
            BeaconMoment moment = default;
            Func<BeaconPoint?> read = () => moment.Point;
            int frames = (int)Math.Round(seconds * FramesASecond);
            for (int frame = 0; frame < frames; frame++)
            {
                double at = (double)frame / FramesASecond;
                moment = world(at);
                int before = device.Played.Count;
                beacon.Tick("walk", moment.X, moment.Y, moment.Z, moment.HeadingX, moment.HeadingY, read);
                for (int i = before; i < device.Played.Count; i++)
                {
                    (int buffer, float right, float up, float ahead, float gain) = device.Played[i];
                    short[] samples = device.Buffers[buffer - 1];
                    sounds.Add(new PlayedSound(at, CueOf(samples, bank), samples, new SoundPlacement(right, up, ahead, gain)));
                }

                clock.Advance(TimeSpan.FromTicks(TimeSpan.TicksPerSecond / FramesASecond));
            }

            return sounds;
        }

        /// <summary>Lays a stretch of the beacon into a scene at its cursor, and moves the cursor past it.</summary>
        public static List<PlayedSound> Add(SoundScene scene, double seconds, Func<double, BeaconMoment> world, CueBank bank)
        {
            List<PlayedSound> sounds = Run(seconds, world, bank);
            double start = scene.Seconds;
            foreach (PlayedSound sound in sounds)
            {
                PlayedSound played = sound;
                scene.DoAt(start + played.Seconds, run =>
                {
                    if (run.Device.Play(run.Buffer(played.Samples), played.Where) == 0)
                    {
                        throw new InvalidOperationException($"No voice was free for the beacon's {played.Cue} at {start + played.Seconds:F2} seconds.");
                    }
                });
            }

            scene.Wait(seconds);
            return sounds;
        }

        /// <summary>Standing still, heading north, with the path leading so many degrees clockwise from there.</summary>
        public static BeaconMoment Standing(double degrees, double meters)
        {
            double radians = degrees * Math.PI / 180.0;
            return new BeaconMoment(
                0f, 0f, 0f, 1f,
                new BeaconPoint((float)(Math.Sin(radians) * meters), (float)(Math.Cos(radians) * meters), 0f, isTarget: false));
        }

        /// <summary>Which cue a sound was: the three differ in length.</summary>
        internal static string CueOf(short[] samples, CueBank bank)
        {
            foreach (string name in new[] { CueSounds.TickName, CueSounds.PingName, CueSounds.TockName })
            {
                if (bank.Cue(name).Samples(CueGlide.Level, 0).Length == samples.Length)
                {
                    return name;
                }
            }

            throw new InvalidOperationException("A sound was played that is none of the mod's cues.");
        }
    }

    /// <summary>
    /// A scripted walk for the beacon's audition (round 108): straight on to a bend, where
    /// the path goes off to the right; a moment later the walker turns onto it, as with
    /// the arrow key held, and walks on to the target. The bend counts as passed, and
    /// the target as reached, at the distances the navigator uses.
    /// </summary>
    internal sealed class BeaconWalk
    {
        /// <summary>Meters a second: a brisk walk.</summary>
        public const double Speed = 2.5;

        /// <summary>Degrees a second: the arrow key held.</summary>
        public const double TurnRate = 60;

        /// <summary>From the bend to the walker's turn: time to hear where the path went.</summary>
        public const double ReactionSeconds = 0.8;

        /// <summary>How long the walk goes on in silence once the target is reached.</summary>
        public const double AfterSeconds = 1.0;

        public static readonly (float X, float Y) Bend = (0f, 22f);
        public static readonly (float X, float Y) Target = (16f, 22f);

        private BeaconWalk(List<BeaconMoment> frames, double bendAt, double turnFrom, double reachedAt)
        {
            Frames = frames;
            BendAt = bendAt;
            TurnFrom = turnFrom;
            ReachedAt = reachedAt;
        }

        public IReadOnlyList<BeaconMoment> Frames { get; }

        public double Seconds => (double)Frames.Count / BeaconScript.FramesASecond;

        /// <summary>When the bend is passed and the path leads to the target.</summary>
        public double BendAt { get; }

        /// <summary>When the walker begins to turn.</summary>
        public double TurnFrom { get; }

        /// <summary>When the target is reached and the beacon has nothing to point at.</summary>
        public double ReachedAt { get; }

        public BeaconMoment At(double seconds)
        {
            return Frames[Math.Max(0, Math.Min(Frames.Count - 1, (int)Math.Round(seconds * BeaconScript.FramesASecond)))];
        }

        public static BeaconWalk Simulate()
        {
            const double dt = 1.0 / BeaconScript.FramesASecond;
            double x = 0, y = 0, heading = 0, time = 0, bendAt = -1, turnFrom = -1, reachedAt = -1;
            int phase = 0; // 0 to the bend, 1 past it and not turning yet, 2 turning and walking to the target, 3 there
            var frames = new List<BeaconMoment>();
            while (true)
            {
                double radians = heading * Math.PI / 180.0;
                BeaconPoint? point = phase == 0
                    ? new BeaconPoint(Bend.X, Bend.Y, 0f, isTarget: false)
                    : phase == 3 ? (BeaconPoint?)null : new BeaconPoint(Target.X, Target.Y, 0f, isTarget: true);
                frames.Add(new BeaconMoment((float)x, (float)y, (float)Math.Sin(radians), (float)Math.Cos(radians), point));

                if (phase == 3)
                {
                    if (time - reachedAt >= AfterSeconds)
                    {
                        break;
                    }
                }
                else
                {
                    if (phase == 0 && Distance(x, y, Bend) <= PathGuide.CornerReachedRadiusMeters)
                    {
                        phase = 1;
                        bendAt = time;
                    }
                    else if (phase == 1 && time - bendAt >= ReactionSeconds)
                    {
                        phase = 2;
                        turnFrom = time;
                    }

                    if (phase == 2)
                    {
                        double off = NavBearingComposer.SignedAngleDegrees(
                            (float)Math.Sin(radians), (float)Math.Cos(radians), (float)(Target.X - x), (float)(Target.Y - y));
                        if (Math.Abs(off) > 2)
                        {
                            heading += Math.Sign(off) * Math.Min(Math.Abs(off), TurnRate * dt);
                        }
                    }

                    if (phase > 0 && Distance(x, y, Target) <= BannerlordAccess.Narration.MissionNavigator.ArrivalRadiusMeters)
                    {
                        phase = 3;
                        reachedAt = time;
                    }
                    else
                    {
                        radians = heading * Math.PI / 180.0;
                        x += Math.Sin(radians) * Speed * dt;
                        y += Math.Cos(radians) * Speed * dt;
                    }
                }

                time += dt;
                if (time > 120)
                {
                    throw new InvalidOperationException("The scripted walk never reached its target.");
                }
            }

            return new BeaconWalk(frames, bendAt, turnFrom, reachedAt);
        }

        private static double Distance(double x, double y, (float X, float Y) to)
        {
            return Math.Sqrt((to.X - x) * (to.X - x) + (to.Y - y) * (to.Y - y));
        }
    }
}
