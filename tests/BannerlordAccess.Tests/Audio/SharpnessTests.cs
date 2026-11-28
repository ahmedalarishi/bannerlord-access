using System;
using System.Linq;
using BannerlordAccess.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The sharpness measure, held to what is known about it before it is trusted with a
    /// cue: where a plain tone lands on its scale, that higher is sharper, that loudness
    /// leaves it alone, and that a cue with less in its high tones reads lower.
    /// </summary>
    public class SharpnessTests
    {
        private const int Rate = CueSynth.SampleRate;

        /// <summary>A plain tone, faded in and out over its whole length so that nothing but the tone is in it.</summary>
        private static double[] Tone(double hertz, double seconds = 0.5, double strength = 0.5)
        {
            var tone = new double[(int)(seconds * Rate)];
            for (int i = 0; i < tone.Length; i++)
            {
                double fade = 0.5 * (1 - Math.Cos(2 * Math.PI * i / (tone.Length - 1)));
                tone[i] = strength * fade * Math.Sin(2 * Math.PI * hertz * i / Rate);
            }

            return tone;
        }

        [Fact]
        public void The_place_of_a_tone_on_the_ears_own_scale_is_the_textbook_one()
        {
            // The critical-band scale (Zwicker and Terhardt's formula): 1 kHz lies at 8.5 Bark.
            Assert.InRange(Sharpness.Bark(1000), 8.4, 8.6);
            Assert.InRange(Sharpness.Bark(100), 0.9, 1.1);
            Assert.InRange(Sharpness.Bark(4000), 17.0, 17.6);
        }

        [Fact]
        public void A_tone_at_one_kilohertz_reads_close_to_one()
        {
            // The standard's unit is a narrow noise around 1 kHz, which it calls 1 acum.
            // This measure leaves out how a sound spreads into the neighbouring bands,
            // which puts a plain tone there at 0.11 times its place on the scale: 0.94.
            Assert.InRange(Sharpness.Acum(Tone(1000), Rate), 0.92, 0.96);
        }

        [Fact]
        public void A_higher_tone_is_sharper()
        {
            double low = Sharpness.Acum(Tone(500), Rate), middle = Sharpness.Acum(Tone(1000), Rate), high = Sharpness.Acum(Tone(4000), Rate);

            Assert.True(low < middle && middle < high, $"{low:F2}, {middle:F2}, {high:F2}");

            // Above about 3 kHz sharpness grows faster than the tone's place on the scale.
            Assert.True(high > 2.1 * middle, $"{high:F2} against {middle:F2}");
        }

        [Fact]
        public void How_loud_a_sound_is_does_not_change_how_sharp_it_is()
        {
            Assert.Equal(Sharpness.Acum(Tone(2000, strength: 0.5), Rate), Sharpness.Acum(Tone(2000, strength: 0.05), Rate), 3);
        }

        [Fact]
        public void Two_tones_read_between_the_two()
        {
            double[] low = Tone(500), high = Tone(4000);
            double[] both = low.Zip(high, (a, b) => a + b).ToArray();

            double sharpness = Sharpness.Acum(both, Rate);

            Assert.True(sharpness > Sharpness.Acum(low, Rate) && sharpness < Sharpness.Acum(high, Rate));
        }

        [Fact]
        public void What_is_too_weak_to_be_heard_beside_the_rest_does_not_count()
        {
            // A high tone seventy decibels below a low one changes nothing.
            double[] low = Tone(500), high = Tone(8000, strength: 0.5 * Math.Pow(10, -70 / 20.0));
            double[] both = low.Zip(high, (a, b) => a + b).ToArray();

            Assert.Equal(Sharpness.Acum(low, Rate), Sharpness.Acum(both, Rate), 3);
        }

        [Fact]
        public void Silence_has_no_sharpness()
        {
            Assert.Equal(0, Sharpness.Acum(new double[4800], Rate));
            Assert.Equal(0, Sharpness.Acum(new short[4800], Rate));
        }

        [Fact]
        public void A_cue_with_weaker_overtones_is_less_sharp()
        {
            CueSpec bright = CueSounds.Ping.With(spec => spec.PartialRolloff = 0.9);
            CueSpec soft = CueSounds.Ping.With(spec => spec.PartialRolloff = 0.5);

            Assert.True(Sharpness.Acum(CueSynth.Cue(soft), Rate) < Sharpness.Acum(CueSynth.Cue(bright), Rate));
        }

        [Fact]
        public void A_darkened_cue_is_less_sharp_than_the_cue_as_made()
        {
            CueSpec asMade = CueSounds.Ping;
            CueSpec darkened = asMade.With(spec => spec.DarkenDb = 10);

            Assert.True(Sharpness.Acum(CueSynth.Cue(darkened), Rate) < Sharpness.Acum(CueSynth.Cue(asMade), Rate) - 0.05);
        }
    }
}
