using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Audio;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>The voice of the spoken labels: each text as one channel of samples. In earnest it is <see cref="SpokenLabels.Speak"/>.</summary>
    internal delegate Dictionary<string, float[]> LabelVoice(IEnumerable<string> texts, out string voiceName);

    /// <summary>
    /// Writes the audition files (round 102): each scene in each rendering, with the spoken
    /// labels laid into their quiet slots, and a list of what each file holds.
    ///
    /// Whether a scene is fit to be heard is judged here, on the very samples that are
    /// written: in every rendering it sounds, and it stays below full scale. A scene that
    /// does not is refused by its name. The scenes are many minutes of sound, so no run of
    /// the tests renders them. They are rendered where somebody is going to hear them.
    /// </summary>
    internal sealed class AuditionFiles
    {
        /// <summary>A scene whose loudest sample is no more than this share of full scale is all but silent.</summary>
        public const float AllButSilent = 0.05f;

        /// <summary>A scene whose loudest sample comes to this share of full scale reaches it.</summary>
        public const float FullScale = 0.98f;

        /// <summary>
        /// The renderings a listener compares, with the folder each is written into: the
        /// library's own ear data, the mod's own head model, and plain left and right.
        /// </summary>
        public static readonly IReadOnlyList<KeyValuePair<string, RenderLayout>> Renderings = new[]
        {
            new KeyValuePair<string, RenderLayout>("binaural", RenderLayout.Binaural),
            new KeyValuePair<string, RenderLayout>("head model", RenderLayout.BinauralHeadModel),
            new KeyValuePair<string, RenderLayout>("stereo", RenderLayout.Stereo),
        };

        private readonly string _folder;
        private readonly LabelVoice _voice;
        private readonly Func<SoundScene, RenderLayout, float[]> _render;

        /// <param name="folder">Where the files go. It is made when it is not there.</param>
        /// <param name="voice">Who says the labels.</param>
        /// <param name="render">What renders a scene. Left out: the real library.</param>
        public AuditionFiles(string folder, LabelVoice voice, Func<SoundScene, RenderLayout, float[]>? render = null)
        {
            _folder = folder;
            _voice = voice;
            _render = render ?? ((scene, layout) => scene.Render(layout));
        }

        /// <summary>
        /// Writes everything, one file after the other. What comes back is the loudest sample
        /// of each audition in each rendering, before the words were laid in.
        /// </summary>
        public IReadOnlyDictionary<(string Rendering, string File), float> Write(IReadOnlyList<Audition> auditions, IReadOnlyList<Comparison> comparisons)
        {
            Dictionary<string, float[]> spoken = _voice(
                auditions.Select(audition => audition.Scene)
                    .Concat(comparisons.SelectMany(comparison => comparison.Parts).Select(part => part.Value))
                    .SelectMany(scene => scene.Labels)
                    .Select(label => label.Text),
                out string voiceName);

            var loudest = new Dictionary<(string Rendering, string File), float>();
            foreach (KeyValuePair<string, RenderLayout> rendering in Renderings)
            {
                string into = Directory.CreateDirectory(Path.Combine(_folder, rendering.Key)).FullName;
                foreach (Audition audition in auditions)
                {
                    float[] samples = _render(audition.Scene, rendering.Value);
                    loudest[(rendering.Key, audition.FileName)] = LoudestOfOneFitToBeHeard(samples, $"'{audition.FileName}' in the rendering '{rendering.Key}'");
                    LayIn(samples, audition.Scene, spoken);
                    WaveFile.Write(Path.Combine(into, audition.FileName + ".wav"), samples, channels: 2, sampleRate: SoundScene.Rate);
                }
            }

            StringBuilder index = StartOfTheList();
            foreach (Audition audition in auditions)
            {
                index.AppendLine($"{audition.FileName}.wav ({audition.Scene.Seconds:F0} seconds)");
                index.AppendLine("  To judge: " + audition.Question);
                ListLabels(index, audition.Scene, startsAt: 0);
                index.AppendLine();
            }

            WriteComparisons(comparisons, spoken, index);
            index.AppendLine($"The labels are spoken by the Windows voice \"{voiceName}\". The cue sounds are made by the mod's own code.");
            WriteText("index.txt", index);
            return loudest;
        }

        /// <summary>The comparisons: each scene played two ways, back to back in one file.</summary>
        private void WriteComparisons(IReadOnlyList<Comparison> comparisons, Dictionary<string, float[]> spoken, StringBuilder index)
        {
            const string folder = "compare";
            Directory.CreateDirectory(Path.Combine(_folder, folder));
            var keys = new StringBuilder();
            keys.AppendLine("Which way is which in the comparison files. Read this after listening.");
            keys.AppendLine();
            index.AppendLine("The folder \"compare\" holds one scene played two ways, back to back in one file.");
            index.AppendLine("The file says only \"Way one.\" and \"Way two.\"; which is which stands in \"which is which.txt\" beside it.");
            index.AppendLine();
            foreach (Comparison comparison in comparisons)
            {
                var whole = new List<float>();
                index.AppendLine($"compare\\{comparison.FileName}.wav ({comparison.Seconds:F0} seconds)");
                index.AppendLine("  To judge: " + comparison.Question);
                for (int part = 0; part < comparison.Parts.Count; part++)
                {
                    SoundScene scene = comparison.Parts[part].Value;
                    float[] samples = _render(scene, comparison.Parts[part].Key);
                    LoudestOfOneFitToBeHeard(samples, $"'{comparison.FileName}', part {part + 1}");
                    LayIn(samples, scene, spoken);
                    ListLabels(index, scene, startsAt: whole.Count / 2.0 / SoundScene.Rate);
                    whole.AddRange(samples);
                }

                WaveFile.Write(Path.Combine(_folder, folder, comparison.FileName + ".wav"), whole.ToArray(), channels: 2, sampleRate: SoundScene.Rate);
                keys.AppendLine($"{comparison.FileName}.wav");
                keys.AppendLine("  " + comparison.Key);
                index.AppendLine();
            }

            WriteText(Path.Combine(folder, "which is which.txt"), keys);
        }

        /// <summary>The loudest sample of a rendered scene. One that is all but silent, or that reaches full scale, is refused.</summary>
        private static float LoudestOfOneFitToBeHeard(float[] samples, string scene)
        {
            float loudest = samples.Max(sample => Math.Abs(sample));
            if (!(loudest > AllButSilent))
            {
                throw new InvalidOperationException($"The scene {scene} is all but silent: its loudest sample is {loudest:F3} of full scale. No file is written of it.");
            }

            if (loudest >= FullScale)
            {
                throw new InvalidOperationException($"The scene {scene} reaches full scale: its loudest sample is {loudest:F3} of it. No file is written of it.");
            }

            return loudest;
        }

        /// <summary>Lays a scene's spoken labels into their quiet slots, the same in both ears, and refuses words longer than their slot.</summary>
        private static void LayIn(float[] stereo, SoundScene scene, Dictionary<string, float[]> spoken)
        {
            const double lead = 0.15, room = 0.2;
            foreach (SceneLabel label in scene.Labels)
            {
                float[] words = spoken[label.Text];
                double seconds = words.Length / (double)SoundScene.Rate;
                if (seconds + lead + room > label.SlotSeconds)
                {
                    throw new InvalidOperationException(
                        $"The label '{label.Text}' takes {seconds:F2} seconds to say and its slot is {label.SlotSeconds:F2}. Give labels more room in SoundScene.Say.");
                }

                float loudest = words.Length == 0 ? 1f : words.Max(sample => Math.Abs(sample));
                float gain = loudest > 0 ? 0.4f / loudest : 0f;
                int from = (int)Math.Round((label.StartSeconds + lead) * SoundScene.Rate);
                for (int i = 0; i < words.Length; i++)
                {
                    stereo[2 * (from + i)] += words[i] * gain;
                    stereo[2 * (from + i) + 1] += words[i] * gain;
                }
            }
        }

        private static StringBuilder StartOfTheList()
        {
            var index = new StringBuilder();
            index.AppendLine("Bannerlord Access: sound auditions");
            index.AppendLine();
            index.AppendLine("Listen with headphones. Each file says in words what comes next, then plays it.");
            index.AppendLine("Three folders hold the same scenes in three renderings, to compare:");
            index.AppendLine("  \"binaural\": for headphones, with the sound library's own ear data, measured on a model of a head.");
            index.AppendLine("  \"head model\": for headphones, with the mod's own simpler model: one ear louder and earlier, the other a little duller.");
            index.AppendLine("  \"stereo\": plain left and right.");
            index.AppendLine("In all three, behind is the duller sound, height is the pitch gliding up or down inside one sound,");
            index.AppendLine("and a nearer sound is faster, louder and higher in pitch: those are made in the cue itself.");
            index.AppendLine();
            return index;
        }

        /// <summary>When each label of a scene is said in its file, which the scene begins so many seconds into.</summary>
        private static void ListLabels(StringBuilder index, SoundScene scene, double startsAt)
        {
            foreach (SceneLabel label in scene.Labels)
            {
                int at = (int)(startsAt + label.StartSeconds);
                index.AppendLine($"  At {at / 60}:{at % 60:D2}: {label.Text}");
            }
        }

        private void WriteText(string name, StringBuilder text)
        {
            File.WriteAllText(Path.Combine(_folder, name), text.ToString(), new UTF8Encoding(false));
        }
    }
}
