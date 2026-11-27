using System;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// One cue in every version a place can ask for (round 102, step 1b of the sound
    /// engine): three glides (falling, level, rising) times the coding's steps of darkness.
    /// <see cref="Placement"/> says which version a place gets; this holds the samples.
    ///
    /// All versions of a cue are made on one scale. The scale is set so that the version
    /// as made and level has the coding's loudness, which is how every cue ends up as loud
    /// as every other. A darker version is quieter by what it lost, as a sound behind is.
    /// </summary>
    internal sealed class CueVersions
    {
        private readonly short[][][] _samples; // [glide + 1][darkness]

        private CueVersions(string name, CueSpec recipe, short[][][] samples)
        {
            Name = name;
            Recipe = recipe;
            _samples = samples;
        }

        /// <summary>The cue's name, for logs and for the list of sounds.</summary>
        public string Name { get; }

        /// <summary>The recipe the versions were made from.</summary>
        public CueSpec Recipe { get; }

        /// <summary>How many steps of darkness there are; step 0 is the cue as made.</summary>
        public int DarknessSteps => _samples[0].Length;

        /// <summary>The samples of one version: mono, 16 bit, at <see cref="CueSynth.SampleRate"/>.</summary>
        public short[] Samples(CueGlide glide, int darkness)
        {
            if (darkness < 0 || darkness >= DarknessSteps)
            {
                throw new ArgumentOutOfRangeException(nameof(darkness), $"The cue '{Name}' has darkness steps 0 to {DarknessSteps - 1}.");
            }

            return _samples[(int)glide + 1][darkness];
        }

        /// <summary>
        /// Makes every version of a cue. A cue that cannot reach the coding's loudness
        /// without a sample beyond full scale is refused by name: it is never clipped.
        /// </summary>
        public static CueVersions Build(string name, CueSpec recipe, CueCoding coding)
        {
            int steps = Math.Max(1, coding.DarknessSteps);
            double[] asMade = CueSynth.Shape(recipe.With(spec =>
            {
                spec.GlideSemitones = 0;
                spec.DarkenDb = 0;
            }));
            double scale = Loudness.GainToReach(Loudness.Momentary(asMade, CueSynth.SampleRate), coding.LoudnessLkfs);

            var samples = new short[3][][];
            foreach (CueGlide glide in new[] { CueGlide.Falling, CueGlide.Level, CueGlide.Rising })
            {
                samples[(int)glide + 1] = new short[steps][];
                for (int step = 0; step < steps; step++)
                {
                    double darken = steps > 1 ? coding.DarkestDb * step / (steps - 1) : 0;
                    CueSpec version = recipe.With(spec =>
                    {
                        spec.GlideSemitones = (int)glide * coding.GlideSemitones;
                        spec.DarkenDb = darken;
                    });

                    try
                    {
                        samples[(int)glide + 1][step] = CueSynth.Quantize(CueSynth.Shape(version), scale);
                    }
                    catch (InvalidOperationException clipped)
                    {
                        throw new InvalidOperationException(
                            $"The cue '{name}' cannot be as loud as {coding.LoudnessLkfs} LKFS without clipping. Lower the loudness or change the cue's recipe.",
                            clipped);
                    }
                }
            }

            return new CueVersions(name, recipe, samples);
        }
    }
}
