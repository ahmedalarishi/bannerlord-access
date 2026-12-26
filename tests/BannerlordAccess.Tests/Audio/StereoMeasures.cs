using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Audio;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// What can be read off rendered sound as both ears get it: how loud a stretch is, how
    /// bright, at which pitch, and when each sound of it begins. The codes are measured with
    /// these as they leave the library, and so are the scenes when their files are written.
    /// What tells one ear from the other has a home of its own, <see cref="EarDifference"/>.
    ///
    /// A stretch is given in frames, from its first to the one after its last.
    /// </summary>
    internal static class StereoMeasures
    {
        /// <summary>The energy of one channel over a stretch.</summary>
        public static double Energy(float[] stereo, int channel, (int From, int To) frames)
        {
            double energy = 0;
            for (int frame = frames.From; frame < frames.To; frame++)
            {
                energy += stereo[2 * frame + channel] * (double)stereo[2 * frame + channel];
            }

            return energy;
        }

        /// <summary>How loud a stretch is, both ears together, in decibels. Two stretches of one length can be compared by it.</summary>
        public static double LevelDb(float[] stereo, (int From, int To) frames)
        {
            return 10 * Math.Log10(Energy(stereo, 0, frames) + Energy(stereo, 1, frames));
        }

        /// <summary>The share of a stretch's energy that lies above a frequency, both channels together.</summary>
        public static double ShareAbove(float[] stereo, (int From, int To) frames, double cornerHz)
        {
            // A plain high-pass of the second order (the textbook one, Q 0.707).
            double w = 2 * Math.PI * cornerHz / SoundScene.Rate, alpha = Math.Sin(w) / (2 * 0.7071), cos = Math.Cos(w);
            double b0 = (1 + cos) / 2 / (1 + alpha), b1 = -(1 + cos) / (1 + alpha), b2 = b0;
            double a1 = -2 * cos / (1 + alpha), a2 = (1 - alpha) / (1 + alpha);

            double whole = 0, above = 0;
            for (int channel = 0; channel < 2; channel++)
            {
                double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
                for (int frame = frames.From; frame < frames.To; frame++)
                {
                    double x = stereo[2 * frame + channel];
                    double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                    x2 = x1;
                    x1 = x;
                    y2 = y1;
                    y1 = y;
                    whole += x * x;
                    above += y * y;
                }
            }

            return above / whole;
        }

        /// <summary>
        /// How strong a cue's tones above its corner are beside those below it, as both ears
        /// together get them, in decibels. Tone by tone: the coo's own pitch lies so close
        /// below its corner that a filter would let it through.
        /// </summary>
        public static double BrightnessDb(float[] stereo, int fromFrame, CueSpec recipe)
        {
            short[] heard = BothEars(stereo, fromFrame, (int)(recipe.Milliseconds * SoundScene.Rate / 1000));
            double Power(bool above) => recipe.Tones()
                .Select(tone => tone.Multiple * recipe.FrequencyHz)
                .Distinct()
                .Where(hertz => hertz > recipe.DarkenCornerHz == above)
                .Sum(hertz => CueShapeTests.PowerAt(heard, hertz));
            return 10 * Math.Log10(Power(above: true) / Power(above: false));
        }

        /// <summary>When each cue of a stretch begins, in seconds from the stretch's start.</summary>
        public static List<double> Onsets(float[] stereo, (int From, int To) frames)
        {
            const int hop = SoundScene.Rate / 200; // five milliseconds
            var levels = new List<double>();
            for (int start = frames.From; start + hop <= frames.To; start += hop)
            {
                levels.Add(Energy(stereo, 0, (start, start + hop)) + Energy(stereo, 1, (start, start + hop)));
            }

            double threshold = levels.Max() * 0.01;
            var onsets = new List<double>();
            int quietFor = 100;
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] > threshold)
                {
                    if (quietFor >= 4)
                    {
                        onsets.Add(i * hop / (double)SoundScene.Rate);
                    }

                    quietFor = 0;
                }
                else
                {
                    quietFor++;
                }
            }

            return onsets;
        }

        /// <summary>Each sound of a stretch by itself: from its onset, for as long as a ping and its ringing in the ears last.</summary>
        public static List<(int From, int To)> Sounds(float[] stereo, (int From, int To) frames)
        {
            int length = (int)(0.15 * SoundScene.Rate);
            return Onsets(stereo, frames)
                .Select(onset => frames.From + (int)(onset * SoundScene.Rate))
                .Select(from => (from, Math.Min(frames.To, from + length)))
                .ToList();
        }

        /// <summary>Both ears together as one channel, for the measures that take a cue as it is made.</summary>
        public static short[] BothEars(float[] stereo, int fromFrame, int frames)
        {
            var mono = new short[frames];
            for (int i = 0; i < frames; i++)
            {
                mono[i] = (short)Math.Round((stereo[2 * (fromFrame + i)] + stereo[2 * (fromFrame + i) + 1]) * 0.5 * short.MaxValue);
            }

            return mono;
        }

        /// <summary>The pitch of the strongest tone of a stretch between two frequencies, looked for in steps of a tenth of a semitone.</summary>
        public static double StrongestHz(short[] mono, double fromHz, double toHz)
        {
            double strongest = -1, at = fromHz, step = Math.Pow(2, 10 / 1200.0);
            for (double hertz = fromHz; hertz <= toHz; hertz *= step)
            {
                double power = CueShapeTests.PowerAt(mono, hertz);
                if (power > strongest)
                {
                    strongest = power;
                    at = hertz;
                }
            }

            return at;
        }

        /// <summary>How many semitones one pitch lies above another.</summary>
        public static double Semitones(double fromHz, double toHz) => 12 * Math.Log(toHz / fromHz, 2);
    }
}
