using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Audio;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The audition files as they are written. What makes a file fit to be heard is held by
    /// the writing itself, <see cref="AuditionFiles"/>, and here that writing is held to it,
    /// on small scenes made up for it. So no run of the tests renders the real scenes.
    ///
    /// They are written by the last test, when a folder is named:
    /// <c>tools\render-auditions.ps1</c> names one and runs this class.
    /// </summary>
    public sealed class AuditionFilesTests : IDisposable
    {
        /// <summary>The environment variable that names the folder the audition files are written into.</summary>
        public const string FolderVariable = "BANNERLORDACCESS_AUDITIONS";

        private const string Made = "made up", MadeTwoWays = "made up, two ways";

        private readonly string _folder = Path.Combine(Path.GetTempPath(), "bannerlord-access-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
        }

        /// <summary>A scene that says these words and then plays a ping.</summary>
        private static SoundScene Scene(params string[] words)
        {
            var scene = new SoundScene(SharedCues.Bank.Coding);
            foreach (string word in words)
            {
                scene.Say(word);
            }

            scene.Cue(SharedCues.Bank.Cue(CueSounds.PingName), Spot.At(-60, 3));
            scene.Wait(0.2);
            return scene;
        }

        /// <summary>A voice that says every text as the same stretch of samples, so many seconds long.</summary>
        private static LabelVoice Voice(double seconds) => (IEnumerable<string> texts, out string voiceName) =>
        {
            voiceName = "of nobody";
            float[] words = Enumerable.Repeat(-0.8f, (int)(seconds * SoundScene.Rate)).ToArray();
            return texts.Distinct().ToDictionary(text => text, text => words);
        };

        /// <summary>
        /// Writes one scene, and one comparison of two others. Without a renderer they are
        /// rendered by the real library.
        /// </summary>
        private void Write(Func<SoundScene, RenderLayout, float[]>? render = null, double secondsOfWords = 0.1)
        {
            new AuditionFiles(_folder, Voice(secondsOfWords), render).Write(
                new[] { new Audition(Made, "Is it there?", Scene("One.")) },
                new[]
                {
                    new Comparison(
                        MadeTwoWays,
                        "Which one is nearer?",
                        "Way one: the near one. Way two: the far one.",
                        new KeyValuePair<RenderLayout, SoundScene>(RenderLayout.Stereo, Scene(Auditions.FirstWay)),
                        new KeyValuePair<RenderLayout, SoundScene>(RenderLayout.Binaural, Scene(Auditions.SecondWay))),
                });
        }

        /// <summary>What a renderer would give for a scene: silence, but for one sample. It lies under zero, because a loud sample may.</summary>
        private static float[] Rendered(SoundScene scene, float loudest)
        {
            var samples = new float[(int)Math.Round((scene.Seconds + SoundScene.TailSeconds) * SoundScene.Rate) * 2];
            samples[samples.Length / 2] = -loudest;
            return samples;
        }

        private string[] FilesWritten() => Directory.GetFiles(_folder, "*.wav", SearchOption.AllDirectories)
            .Select(file => file.Substring(_folder.Length + 1)).OrderBy(file => file, StringComparer.Ordinal).ToArray();

        [Theory]
        [InlineData(0, "stereo", 0.05f, "is all but silent")]
        [InlineData(1, "binaural", 0.05f, "is all but silent")]
        [InlineData(3, "head model", 0.05f, "is all but silent")]
        [InlineData(0, "stereo", 0.98f, "reaches full scale")]
        [InlineData(1, "binaural", 0.98f, "reaches full scale")]
        [InlineData(3, "head model", 0.98f, "reaches full scale")]
        public void A_scene_that_is_not_fit_to_be_heard_in_one_rendering_is_refused_by_its_name(int layout, string folder, float loudest, string why)
        {
            InvalidOperationException refused = Assert.Throws<InvalidOperationException>(
                () => Write((scene, chosen) => Rendered(scene, chosen == (RenderLayout)layout ? loudest : 0.5f)));

            Assert.Contains("'" + Made + "' in the rendering '" + folder + "' " + why, refused.Message);
            Assert.DoesNotContain(Path.Combine(folder, Made + ".wav"), FilesWritten());
        }

        [Theory]
        [InlineData(Auditions.FirstWay, 0.05f, "part 1 is all but silent")]
        [InlineData(Auditions.SecondWay, 0.05f, "part 2 is all but silent")]
        [InlineData(Auditions.FirstWay, 0.98f, "part 1 reaches full scale")]
        [InlineData(Auditions.SecondWay, 0.98f, "part 2 reaches full scale")]
        public void Both_ways_of_a_comparison_are_held_to_the_same(string way, float loudest, string why)
        {
            InvalidOperationException refused = Assert.Throws<InvalidOperationException>(
                () => Write((scene, _) => Rendered(scene, scene.Labels[0].Text == way ? loudest : 0.5f)));

            Assert.Contains("'" + MadeTwoWays + "', " + why, refused.Message);
            Assert.DoesNotContain(Path.Combine("compare", MadeTwoWays + ".wav"), FilesWritten());
        }

        [Theory]
        [InlineData(0.051f)]
        [InlineData(0.979f)]
        public void A_scene_just_within_the_bounds_is_written_in_every_rendering(float loudest)
        {
            Write((scene, _) => Rendered(scene, loudest));

            Assert.Equal(
                new[] { @"binaural\made up.wav", @"compare\made up, two ways.wav", @"head model\made up.wav", @"stereo\made up.wav" },
                FilesWritten());
        }

        [Fact]
        public void A_file_is_the_scene_as_the_library_renders_it_with_the_words_in_their_quiet_slot()
        {
            Write(secondsOfWords: 0.1);

            foreach (KeyValuePair<string, RenderLayout> rendering in AuditionFiles.Renderings)
            {
                SoundScene made = Scene("One.");
                float[] scene = made.Render(rendering.Value);
                byte[] file = File.ReadAllBytes(Path.Combine(_folder, rendering.Key, Made + ".wav"));
                Assert.Equal(2 * (int)Math.Round((made.Seconds + 0.25) * SoundScene.Rate), scene.Length); // a quarter of a second of quiet at the end
                Assert.Equal(44 + 2 * scene.Length, file.Length);

                // A label begins 0.15 seconds into its slot, in both ears alike, and its
                // loudest sample is brought to 0.4 of full scale.
                int from = 2 * (int)(0.15 * SoundScene.Rate), to = from + 2 * (int)(0.1 * SoundScene.Rate);
                var expected = scene.Select((sample, i) => (short)Math.Round((i >= from && i < to ? sample - 0.4f : sample) * (double)short.MaxValue));
                Assert.True(expected.SequenceEqual(Enumerable.Range(0, scene.Length).Select(i => BitConverter.ToInt16(file, 44 + 2 * i))), rendering.Key);
                Assert.True(scene.Take(to).All(sample => sample == 0f), rendering.Key + ": the slot is not quiet");
            }
        }

        [Fact]
        public void Words_that_do_not_fit_their_quiet_slot_are_refused()
        {
            InvalidOperationException refused = Assert.Throws<InvalidOperationException>(() => Write((scene, _) => Rendered(scene, 0.5f), secondsOfWords: 0.6));

            Assert.StartsWith("The label 'One.' takes ", refused.Message);
        }

        [Fact]
        public void The_list_says_what_each_file_holds_and_not_which_way_is_which()
        {
            Write((scene, _) => Rendered(scene, 0.5f));

            string list = File.ReadAllText(Path.Combine(_folder, "index.txt"));
            Assert.Contains("made up.wav (1 seconds)", list);
            Assert.Contains("  To judge: Is it there?", list);
            Assert.Contains("  At 0:00: One.", list);
            Assert.Contains(@"compare\made up, two ways.wav (3 seconds)", list);
            Assert.Contains("  To judge: Which one is nearer?", list);
            Assert.Contains("  At 0:01: " + Auditions.SecondWay, list);
            Assert.DoesNotContain("the far one", list);
            Assert.Contains("The labels are spoken by the Windows voice \"of nobody\".", list);
            Assert.Contains("  Way one: the near one. Way two: the far one.", File.ReadAllText(Path.Combine(_folder, "compare", "which is which.txt")));
        }

        [Fact]
        public void A_written_file_is_one_any_player_opens()
        {
            string path = Path.Combine(Directory.CreateDirectory(_folder).FullName, "file.wav");
            WaveFile.Write(path, new[] { 0f, 0.5f, -0.5f, 1f, -1f, 0.25f }, channels: 2, sampleRate: 48000);
            byte[] bytes = File.ReadAllBytes(path);

            Assert.Equal(44 + 12, bytes.Length);
            Assert.Equal("RIFF", Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.Equal(36 + 12, BitConverter.ToInt32(bytes, 4));
            Assert.Equal("WAVEfmt ", Encoding.ASCII.GetString(bytes, 8, 8));
            Assert.Equal(1, BitConverter.ToInt16(bytes, 20));       // plain samples
            Assert.Equal(2, BitConverter.ToInt16(bytes, 22));       // channels
            Assert.Equal(48000, BitConverter.ToInt32(bytes, 24));
            Assert.Equal(192000, BitConverter.ToInt32(bytes, 28));  // bytes a second
            Assert.Equal(4, BitConverter.ToInt16(bytes, 32));       // bytes a frame
            Assert.Equal(16, BitConverter.ToInt16(bytes, 34));
            Assert.Equal("data", Encoding.ASCII.GetString(bytes, 36, 4));
            Assert.Equal(12, BitConverter.ToInt32(bytes, 40));
            Assert.Equal(
                new short[] { 0, 16384, -16384, 32767, -32767, 8192 },
                Enumerable.Range(0, 6).Select(i => BitConverter.ToInt16(bytes, 44 + 2 * i)).ToArray());
        }

        [Fact]
        public void A_file_is_never_written_with_clipping()
        {
            string path = Path.Combine(Directory.CreateDirectory(_folder).FullName, "file.wav");

            Assert.Throws<InvalidOperationException>(() => WaveFile.Write(path, new[] { 0f, 1.2f }, channels: 2, sampleRate: 48000));
        }

        /// <summary>
        /// A run of tests whose filter names no test ends well and writes nothing. So the
        /// script is held to the names of what it runs, and to the variable.
        /// </summary>
        [Fact]
        public void The_script_that_writes_the_files_runs_this_class_and_names_its_variable()
        {
            string script = File.ReadAllText(Path.Combine(RepositoryTree.Root, "tools", "render-auditions.ps1"));

            Assert.Contains("$env:" + FolderVariable + " = $Into", script);
            foreach (Type tests in new[] { typeof(AuditionFilesTests), typeof(AuditionTests), typeof(RenderedCodesTests) })
            {
                Assert.Contains("FullyQualifiedName~" + tests.Name, script);
            }
        }

        /// <summary>
        /// Writes the audition files, when <see cref="FolderVariable"/> names a folder:
        /// each scene in each rendering, a list of what each file holds, and the scenes'
        /// numbers. Without the variable there is nothing to write, and the test says so
        /// by passing.
        /// </summary>
        [Fact]
        public void The_audition_files_are_written_when_a_folder_is_named()
        {
            string? folder = Environment.GetEnvironmentVariable(FolderVariable);
            if (string.IsNullOrWhiteSpace(folder))
            {
                return;
            }

            IReadOnlyList<Audition> auditions = Auditions.All(SharedCues.Bank);
            IReadOnlyDictionary<(string Rendering, string File), float> loudest =
                new AuditionFiles(folder!, SpokenLabels.Speak).Write(auditions, Auditions.Comparisons(SharedCues.Bank));
            File.WriteAllText(Path.Combine(folder!, "measurements.txt"), AuditionMeasurements.Text(auditions, loudest), new UTF8Encoding(false));
        }
    }
}
