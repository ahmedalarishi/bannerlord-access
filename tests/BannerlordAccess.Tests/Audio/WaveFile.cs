using System;
using System.IO;
using System.Text;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// Writes rendered sound as a sound file any player opens: a WAV file, 16 bit (round
    /// 102). The audition files are written with it, so that a listener can judge the
    /// cues without starting the game.
    /// </summary>
    internal static class WaveFile
    {
        /// <summary>
        /// Writes samples of all channels in turn, frame after frame, on a scale where one
        /// is full scale. A sample beyond full scale is refused, never clipped: a file
        /// that crackles would be judged as the cue's fault.
        /// </summary>
        public static void Write(string path, float[] samples, int channels, int sampleRate)
        {
            if (channels < 1 || samples.Length % channels != 0)
            {
                throw new ArgumentException("The samples do not divide into whole frames.", nameof(samples));
            }

            int dataBytes = samples.Length * 2;
            using (var writer = new BinaryWriter(File.Create(path), Encoding.ASCII))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);                           // the length of the format block
                writer.Write((short)1);                     // plain samples (PCM)
                writer.Write((short)channels);
                writer.Write(sampleRate);
                writer.Write(sampleRate * channels * 2);    // bytes a second
                writer.Write((short)(channels * 2));        // bytes a frame
                writer.Write((short)16);                    // bits a sample
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++)
                {
                    double value = Math.Round(samples[i] * (double)short.MaxValue);
                    if (double.IsNaN(value) || Math.Abs(value) > short.MaxValue)
                    {
                        throw new InvalidOperationException($"Sample {i} lies beyond full scale ({samples[i]}); the file is not written with clipping.");
                    }

                    writer.Write((short)value);
                }
            }
        }
    }
}
