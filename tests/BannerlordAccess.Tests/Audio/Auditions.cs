using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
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

    /// <summary>
    /// One scene in two renderings, back to back in one file (round 104): a listener
    /// compares the two without being told which is which. The file says only "Way
    /// one." and "Way two."; which rendering each one is stands in a text file of its
    /// own, for after the listening.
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

        /// <summary>Which rendering each way is. Not spoken in the file and not written into the list of files.</summary>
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

        /// <summary>The two distances of the last scene: the coding's near end and its far end.</summary>
        public const double NearMeters = 2, FarMeters = 60;

        public const double TurnSeconds = 8;
        public const double ApproachSeconds = 8;

        private const double Apart = 0.35;
        private const double Pause = 0.4;

        public static IReadOnlyList<Audition> All(CueCoding coding)
        {
            CueVersions ping = CueVersions.Build("Ping", CueSounds.Ping, coding);
            CueVersions tock = CueVersions.Build("Tock", CueSounds.Tock, coding);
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
            };
        }

        /// <summary>The comparisons: one scene in two renderings each, for a listener who is not told which is which.</summary>
        public static IReadOnlyList<Comparison> Comparisons(CueCoding coding)
        {
            CueVersions ping = CueVersions.Build("Ping", CueSounds.Ping, coding);
            return new[] { DiagonalAgainstSide(coding, ping) };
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
