using System;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// One cue in every version a place can ask for (round 102, step 1b of the sound
    /// engine): three glides (falling, level, rising) times the coding's steps of darkness,
    /// and since round 103 times its steps of pitch, from as made (near) to lowest (far).
    /// <see cref="Placement"/> says which version a place gets; this holds the samples.
    ///
    /// Every step of pitch is the whole cue moved down: its overtones and its darkening
    /// corner move with it, so a far cue has as much brightness to lose behind as a near
    /// one. Each step is brought to the coding's loudness by itself, as made and level:
    /// that is how every cue ends up as loud as every other, and how a lower cue brings
    /// no hidden change of volume with it (the volume says the distance by its own rule).
    /// Within one step, all versions are made on one scale, so a darker version is quieter
    /// by what it lost, as a sound behind is.
    /// </summary>
    internal sealed class CueVersions
    {
        private readonly short[][][][] _samples; // [lowering][glide + 1][darkness]
        private readonly CueSpec[] _recipes;     // [lowering]

        private CueVersions(string name, CueSpec recipe, CueSpec[] recipes, short[][][][] samples)
        {
            Name = name;
            Recipe = recipe;
            _recipes = recipes;
            _samples = samples;
        }

        /// <summary>The cue's name, for logs and for the list of sounds.</summary>
        public string Name { get; }

        /// <summary>The recipe the versions were made from: the cue as made.</summary>
        public CueSpec Recipe { get; }

        /// <summary>How many steps of darkness there are; step 0 is the cue as made.</summary>
        public int DarknessSteps => _samples[0][0].Length;

        /// <summary>How many steps of pitch there are; step 0 is the cue as made, the last the lowest.</summary>
        public int PitchSteps => _samples.Length;

        /// <summary>The cue's recipe at one step of pitch: its pitch and its darkening corner, moved down together.</summary>
        public CueSpec RecipeAt(int lowering)
        {
            CheckLowering(lowering);
            return _recipes[lowering].Clone();
        }

        /// <summary>The samples of one version: mono, 16 bit, at <see cref="CueSynth.SampleRate"/>.</summary>
        public short[] Samples(CueGlide glide, int darkness, int lowering = 0)
        {
            if (darkness < 0 || darkness >= DarknessSteps)
            {
                throw new ArgumentOutOfRangeException(nameof(darkness), $"The cue '{Name}' has darkness steps 0 to {DarknessSteps - 1}.");
            }

            CheckLowering(lowering);
            return _samples[lowering][(int)glide + 1][darkness];
        }

        /// <summary>
        /// Makes every version of a cue. A cue that cannot reach the coding's loudness
        /// without a sample beyond full scale is refused by name: it is never clipped.
        /// </summary>
        public static CueVersions Build(string name, CueSpec recipe, CueCoding coding)
        {
            int darknessSteps = Math.Max(1, coding.DarknessSteps);
            int pitchSteps = Math.Max(1, coding.PitchSteps);

            var recipes = new CueSpec[pitchSteps];
            var samples = new short[pitchSteps][][][];
            for (int lowering = 0; lowering < pitchSteps; lowering++)
            {
                double semitones = pitchSteps > 1 ? coding.FarPitchSemitones * lowering / (pitchSteps - 1) : 0;
                double ratio = Math.Pow(2, -semitones / 12.0);
                CueSpec lowered = recipe.With(spec =>
                {
                    spec.FrequencyHz = recipe.FrequencyHz * ratio;
                    spec.DarkenCornerHz = recipe.DarkenCornerHz * ratio;
                    spec.GlideSemitones = 0;
                    spec.DarkenDb = 0;
                });
                recipes[lowering] = lowered;

                double scale = Loudness.GainToReach(Loudness.Momentary(CueSynth.Shape(lowered), CueSynth.SampleRate), coding.LoudnessLkfs);

                samples[lowering] = new short[3][][];
                foreach (CueGlide glide in new[] { CueGlide.Falling, CueGlide.Level, CueGlide.Rising })
                {
                    samples[lowering][(int)glide + 1] = new short[darknessSteps][];
                    for (int step = 0; step < darknessSteps; step++)
                    {
                        double darken = darknessSteps > 1 ? coding.DarkestDb * step / (darknessSteps - 1) : 0;
                        CueSpec version = lowered.With(spec =>
                        {
                            spec.GlideSemitones = (int)glide * coding.GlideSemitones;
                            spec.DarkenDb = darken;
                        });

                        try
                        {
                            samples[lowering][(int)glide + 1][step] = CueSynth.Quantize(CueSynth.Shape(version), scale);
                        }
                        catch (InvalidOperationException clipped)
                        {
                            throw new InvalidOperationException(
                                $"The cue '{name}' cannot be as loud as {coding.LoudnessLkfs} LKFS without clipping. Lower the loudness or change the cue's recipe.",
                                clipped);
                        }
                    }
                }
            }

            return new CueVersions(name, recipe, recipes, samples);
        }

        private void CheckLowering(int lowering)
        {
            if (lowering < 0 || lowering >= PitchSteps)
            {
                throw new ArgumentOutOfRangeException(nameof(lowering), $"The cue '{Name}' has pitch steps 0 to {PitchSteps - 1}.");
            }
        }
    }
}
