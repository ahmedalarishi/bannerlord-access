using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BannerlordAccess.Audio;
using static BannerlordAccess.Tests.Audio.StereoMeasures;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The scenes' numbers, as text, written beside the audition files: what tells left
    /// from right in each rendering, how much duller and quieter behind is than ahead, and
    /// how loud each scene gets. They say what reaches each ear. What a listener makes of
    /// it is the question that the files themselves ask.
    /// </summary>
    internal static class AuditionMeasurements
    {
        private static readonly CueBank Bank = SharedCues.Bank;

        /// <param name="auditions">The scenes. The eight directions, ahead and behind, and the people ahead and behind are measured closely.</param>
        /// <param name="loudest">The loudest sample of each scene in each rendering, as the writing of the files found it.</param>
        public static string Text(IReadOnlyList<Audition> auditions, IReadOnlyDictionary<(string Rendering, string File), float> loudest)
        {
            var text = new StringBuilder();
            text.AppendLine("The cue sounds as made, before any rendering.");
            foreach (CueVersions cue in CueSounds.All.Select(cue => Bank.Cue(cue.Key)))
            {
                int lowest = cue.PitchSteps - 1, darkest = cue.DarknessSteps - 1;
                double Sharp(int darkness, int lowering) => Sharpness.Acum(cue.Samples(CueGlide.Level, darkness, lowering), CueSynth.SampleRate);
                double Peak(int lowering) => cue.Samples(CueGlide.Level, 0, lowering).Max(sample => Math.Abs((int)sample)) / (double)short.MaxValue;
                text.AppendLine(
                    $"  {cue.Name}: {cue.Recipe.FrequencyHz:F0} Hz near, {cue.RecipeAt(lowest).FrequencyHz:F0} Hz at the far end. " +
                    $"Sharpness {Sharp(0, 0):F2} acum near and ahead, {Sharp(darkest, 0):F2} near and behind, {Sharp(0, lowest):F2} far and ahead. " +
                    $"Strongest sample at the common loudness: {Peak(0):F2} of full scale near, {Peak(lowest):F2} far.");
            }

            text.AppendLine($"  For comparison, the plain tick of the sound check: {Sharpness.Acum(CueSynth.Tick(), CueSynth.SampleRate):F2} acum.");
            text.AppendLine();
            TheTickBesideThePing(text);
            text.AppendLine();
            text.AppendLine("Measured on the scenes as rendered, without the spoken labels.");
            foreach (KeyValuePair<string, RenderLayout> rendering in AuditionFiles.Renderings)
            {
                text.AppendLine();
                text.AppendLine(rendering.Key);
                TheEightDirections(text, Named(auditions, "02").Scene, rendering.Value);
                foreach (Audition audition in auditions)
                {
                    text.AppendLine($"  {audition.FileName}: loudest sample {loudest[(rendering.Key, audition.FileName)]:F3} of full scale");
                }

                AheadAndBehind(text, Named(auditions, "03").Scene, rendering.Value);
                ThePeopleBehind(text, Named(auditions, "21").Scene, rendering.Value);
            }

            return text.ToString();
        }

        private static Audition Named(IReadOnlyList<Audition> auditions, string start)
        {
            return auditions.Single(audition => audition.FileName.StartsWith(start, StringComparison.Ordinal));
        }

        private static void TheTickBesideThePing(StringBuilder text)
        {
            CueVersions tick = Bank.Cue(CueSounds.TickName), ping = Bank.Cue(CueSounds.PingName);
            double LostBehind(CueVersions cue) => Loudness.Momentary(cue.Samples(CueGlide.Level, 0), CueSynth.SampleRate)
                - Loudness.Momentary(cue.Samples(CueGlide.Level, cue.DarknessSteps - 1), CueSynth.SampleRate);

            text.AppendLine("The sound check's tick as a cue (the scene \"12 ping or tick\"): one tone, no overtones.");
            text.AppendLine(
                $"  {tick.Recipe.FrequencyHz:F0} Hz near, {tick.RecipeAt(tick.PitchSteps - 1).FrequencyHz:F0} Hz at the far end. " +
                $"Behind, it keeps its sound and is {LostBehind(tick):F1} dB quieter; " +
                $"the ping behind is {LostBehind(ping):F1} dB quieter and duller.");
            foreach (KeyValuePair<string, RenderLayout> rendering in AuditionFiles.Renderings)
            {
                var places = new SoundScene(Bank.Coding);
                var labels = new[] { Auditions.AheadRight, Auditions.Right, Auditions.BehindRight };
                var degrees = new[] { 45.0, 90.0, 135.0 };
                for (int i = 0; i < labels.Length; i++)
                {
                    places.Say(labels[i]);
                    places.Cue(tick, Spot.At(degrees[i], 5));
                    places.Wait(0.4);
                }

                float[] heard = places.Render(rendering.Value);
                int tickFrames = (int)((CueSounds.Tick.Milliseconds + 3) * SoundScene.Rate / 1000);
                foreach (string label in labels)
                {
                    int from = places.Segment(label).From;
                    text.AppendLine($"  {rendering.Key}, the tick: {label} {DescribeEars(heard, from, from + tickFrames)}");
                }
            }
        }

        /// <summary>
        /// What tells an ear left from right, for each of the eight directions: how much
        /// louder and how much earlier the sound is in the nearer ear.
        /// </summary>
        private static void TheEightDirections(StringBuilder text, SoundScene scene, RenderLayout layout)
        {
            float[] around = scene.Render(layout);
            int cueFrames = (int)((CueSounds.Ping.Milliseconds + 3) * SoundScene.Rate / 1000);
            foreach (SceneLabel label in scene.Labels)
            {
                int from = scene.Segment(label.Text).From;
                text.AppendLine($"  {label.Text} {DescribeEars(around, from, from + cueFrames)}");
            }
        }

        private static void AheadAndBehind(StringBuilder text, SoundScene scene, RenderLayout layout)
        {
            float[] rendered = scene.Render(layout);
            double corner = SharedCues.RecipeAt(CueSounds.PingName, 5).DarkenCornerHz; // the scene plays five meters away
            foreach (string label in new[] { Auditions.Ahead, Auditions.Behind })
            {
                (int From, int To) frames = scene.Segment(label);
                double level = LevelDb(rendered, frames) - 10 * Math.Log10(2.0 * (frames.To - frames.From));
                text.AppendLine($"  {label} {ShareAbove(rendered, frames, corner):P0} of the energy above {corner:F0} Hz, level {level:F1} dB");
            }
        }

        /// <summary>For each kind of person: how much quieter and how much duller they are behind than ahead. Two sounds ahead, then two behind.</summary>
        private static void ThePeopleBehind(StringBuilder text, SoundScene scene, RenderLayout layout)
        {
            float[] rendered = scene.Render(layout);
            foreach (SweepKind kind in Auditions.People)
            {
                CueSpec recipe = SharedCues.RecipeAt(kind.DefaultCue, Auditions.PeopleMeters);
                List<(int From, int To)> sounds = Sounds(rendered, scene.Segment(Auditions.NameOf(kind)));
                double Quieter(int ahead, int behind) => LevelDb(rendered, sounds[ahead]) - LevelDb(rendered, sounds[behind]);
                double Duller(int ahead, int behind) => BrightnessDb(rendered, sounds[ahead].From, recipe) - BrightnessDb(rendered, sounds[behind].From, recipe);
                text.AppendLine(
                    $"  {Auditions.NameOf(kind)} Behind, the {CueSounds.SpokenWord(kind.DefaultCue)} is {Math.Min(Quieter(0, 2), Quieter(1, 3)):F1} dB quieter " +
                    $"and {Math.Min(Duller(0, 2), Duller(1, 3)):F1} dB duller than ahead.");
            }
        }

        /// <summary>What tells left from right in a stretch, in words: which ear gets the sound louder, and which earlier.</summary>
        private static string DescribeEars(float[] stereo, int fromFrame, int toFrame)
        {
            string Ear(double towardTheRight) => towardTheRight > 0 ? "right" : "left";

            double louder = EarDifference.LevelDb(stereo, fromFrame, toFrame);
            if (Math.Abs(louder) > 60)
            {
                return $"Only the {Ear(louder)} ear gets the sound.";
            }

            double earlier = EarDifference.LeadMicroseconds(stereo, fromFrame, toFrame, SoundScene.Rate);
            string level = Math.Abs(louder) < 0.05 ? "As loud in both ears" : $"Louder in the {Ear(louder)} ear by {Math.Abs(louder):F1} dB";
            string time = Math.Abs(earlier) < 5 ? "at the same time in both" : $"earlier in the {Ear(earlier)} ear by {Math.Abs(earlier):F0} millionths of a second";
            return level + ", " + time + ".";
        }
    }
}
