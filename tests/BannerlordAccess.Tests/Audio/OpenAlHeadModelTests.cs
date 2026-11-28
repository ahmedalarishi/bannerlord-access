using System;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The proof the plan asked for before the third rendering (round 102): the sound
    /// library takes ear data the mod made itself, and what comes out of it is the head
    /// model's own numbers. Measured on what the real library renders into memory.
    /// </summary>
    public class OpenAlHeadModelTests
    {
        private const int Frames = 9600;

        private static readonly HeadModel Model = new HeadModel();

        private static OpenAlDevice Open(RenderLayout layout, FakeLogSink sink, out AudioDeviceReport report)
        {
            OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(AppContext.BaseDirectory, new LogService(sink), layout);
            AudioDeviceReport? opened = device.Open(out string? failure);
            Assert.True(opened != null, "The library could not open a device that renders into memory: " + failure);
            report = opened!;
            return device;
        }

        /// <summary>A low, short tick from one direction, as the two ears get it through the mod's own ear data.</summary>
        private static (double[] Left, double[] Right) Hear(float right, float ahead)
        {
            using (OpenAlDevice device = Open(RenderLayout.BinauralHeadModel, new FakeLogSink(), out _))
            {
                // Low enough that one wave is longer than any delay between the ears: the
                // delay can then be read off without doubt.
                int tick = device.CreateBuffer(CueSynth.Tick(frequencyHz: 400, milliseconds: 40), CueSynth.SampleRate);
                Assert.NotEqual(0, device.Play(tick, new SoundPlacement(right, 0f, ahead)));
                float[] samples = device.Render(Frames);
                var left = new double[Frames];
                var rightEar = new double[Frames];
                for (int i = 0; i < Frames; i++)
                {
                    left[i] = samples[2 * i];
                    rightEar[i] = samples[2 * i + 1];
                }

                return (left, rightEar);
            }
        }

        private static double LevelDb(double[] ear) => 10 * Math.Log10(ear.Sum(sample => sample * sample));

        /// <summary>
        /// How much later, in samples, a low tone reaches the far ear hard to one side.
        /// It is the model's time difference and a little more: the far ear's shadow is
        /// a filter, and such a filter holds low tones back by itself. For a shelf of the
        /// first order that is (1/r - r) / (2 pi corner), with r the root of the shelf's
        /// gain: a tenth of a millisecond here. A real head does the same.
        /// </summary>
        private static double FarEarDelayInSamples()
        {
            double root = Math.Pow(10, -Model.ShadowMaxDb / 40.0);
            double shadow = (1 / root - root) / (2 * Math.PI * Model.ShadowCornerHz);
            return (Model.MaxItdMilliseconds / 1000.0 + shadow) * CueSynth.SampleRate;
        }

        /// <summary>By how many samples the first ear's sound comes after the second ear's: the shift at which the two agree best.</summary>
        private static int LagOfFirstBehindSecond(double[] first, double[] second)
        {
            int best = 0;
            double bestAgreement = double.NegativeInfinity;
            for (int lag = -50; lag <= 50; lag++)
            {
                double agreement = 0;
                for (int i = 60; i < first.Length - 60; i++)
                {
                    agreement += first[i + lag] * second[i];
                }

                if (agreement > bestAgreement)
                {
                    bestAgreement = agreement;
                    best = lag;
                }
            }

            return best;
        }

        [Fact]
        public void The_library_lists_the_mods_own_ear_data_and_renders_with_it()
        {
            var sink = new FakeLogSink();
            using (Open(RenderLayout.BinauralHeadModel, sink, out AudioDeviceReport report))
            {
                // The report names the mod's own ear data, so that the sound check's line says which rendering is on.
                Assert.Equal("binaural with the mod's own head model", report.Rendering);
                Assert.Contains("ear data '" + EarDataFile.Name + "'", report.Notes);
                Assert.Empty(report.Warnings);
                Assert.DoesNotContain(sink.Entries, entry => entry.Level == LogLevel.Warning || entry.Level == LogLevel.Error);
            }
        }

        [Fact]
        public void The_plain_binaural_device_keeps_the_librarys_own_ear_data()
        {
            using (Open(RenderLayout.Binaural, new FakeLogSink(), out AudioDeviceReport report))
            {
                Assert.Contains("ear data '" + LibrarySettings.BuiltInEarData + "'", report.Notes);
                Assert.Empty(report.Warnings);
            }
        }

        [Fact]
        public void The_ear_data_file_lies_in_its_folder_and_is_the_composed_one()
        {
            using (Open(RenderLayout.BinauralHeadModel, new FakeLogSink(), out _))
            {
                string path = Path.Combine(AppContext.BaseDirectory, EarDataFile.FolderName, EarDataFile.FileName);

                Assert.Equal(EarDataFile.Compose(new HeadModel()), File.ReadAllBytes(path));
            }
        }

        [Fact]
        public void A_sound_at_the_right_is_quieter_and_later_in_the_left_ear_by_the_models_numbers()
        {
            (double[] left, double[] right) = Hear(right: 1f, ahead: 0f);

            // At 400 Hz the shadow has barely begun: the difference is the capped level difference.
            Assert.InRange(LevelDb(right) - LevelDb(left), Model.MaxIldDb - 1.0, Model.MaxIldDb + 2.0);
            Assert.InRange(LagOfFirstBehindSecond(left, right), FarEarDelayInSamples() - 2, FarEarDelayInSamples() + 2);
        }

        [Fact]
        public void A_sound_at_the_left_is_the_mirror_of_it()
        {
            (double[] left, double[] right) = Hear(right: -1f, ahead: 0f);

            Assert.InRange(LevelDb(left) - LevelDb(right), Model.MaxIldDb - 1.0, Model.MaxIldDb + 2.0);
            Assert.InRange(LagOfFirstBehindSecond(right, left), FarEarDelayInSamples() - 2, FarEarDelayInSamples() + 2);
        }

        [Fact]
        public void A_sound_ahead_reaches_both_ears_alike_and_at_once()
        {
            (double[] left, double[] right) = Hear(right: 0f, ahead: 1f);

            Assert.InRange(LevelDb(right) - LevelDb(left), -0.3, 0.3);
            Assert.Equal(0, LagOfFirstBehindSecond(left, right));
        }

        [Fact]
        public void Halfway_to_the_side_the_difference_is_between_none_and_the_cap()
        {
            (double[] left, double[] right) = Hear(right: 1f, ahead: 1f); // 45 degrees to the right

            double difference = LevelDb(right) - LevelDb(left);
            Assert.InRange(difference, 0.45 * Model.MaxIldDb, 0.95 * Model.MaxIldDb);
            Assert.InRange(LagOfFirstBehindSecond(left, right), 10, 30);
        }

        [Fact]
        public void The_library_says_itself_that_it_loaded_the_mods_ear_data()
        {
            using (Open(RenderLayout.BinauralHeadModel, new FakeLogSink(), out _))
            {
                string path = Path.Combine(AppContext.BaseDirectory, LibrarySettings.LogFileName);
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string log = reader.ReadToEnd();
                    Assert.Contains("Loaded HRTF " + EarDataFile.Name, log);
                    Assert.Contains("Full HRTF rendering enabled, using \"" + EarDataFile.Name + "\"", log);
                }
            }
        }
    }
}
