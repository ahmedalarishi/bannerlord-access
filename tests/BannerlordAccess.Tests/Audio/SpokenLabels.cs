using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;
using System.Threading;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>
    /// The spoken labels of the audition files ("Ahead.", "Behind."), made with a Windows
    /// voice (round 102). So the file itself tells its listener what
    /// comes next. Used only when files are written: no test's result depends on a voice.
    /// </summary>
    internal static class SpokenLabels
    {
        /// <summary>
        /// Each text as one channel of samples at the scenes' rate, on a scale where one is
        /// full scale, without silence before or after.
        /// </summary>
        public static Dictionary<string, float[]> Speak(IEnumerable<string> texts, out string voiceName)
        {
            var spoken = new Dictionary<string, float[]>();
            string name = string.Empty;
            Exception? failure = null;

            // The voice works on a thread of its own. Windows' speech objects want a thread
            // that stays theirs, and the synthesizer registers an operation with the
            // calling thread's context that it never completes: on a test's own thread the
            // test framework would wait for that operation for ever (found in round 102:
            // the files were written and the test run never ended).
            var thread = new Thread(() =>
            {
                try
                {
                    using (var voice = new SpeechSynthesizer())
                    {
                        name = ChooseVoice(voice);
                        foreach (string text in texts.Distinct())
                        {
                            spoken[text] = SpeakOne(voice, text);
                        }
                    }
                }
                catch (Exception e)
                {
                    failure = e;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            thread.Join();

            if (failure != null)
            {
                throw new InvalidOperationException("The spoken labels of the audition files could not be made: " + failure.Message, failure);
            }

            voiceName = name;
            return spoken;
        }

        private static string ChooseVoice(SpeechSynthesizer voice)
        {
            // One of the voices Windows brings, never a screen reader's own bridge: that
            // one would speak through the screen reader and not into the file.
            InstalledVoice? chosen = voice.GetInstalledVoices()
                .Where(v => v.Enabled && v.VoiceInfo.Name.StartsWith("Microsoft", StringComparison.Ordinal)
                    && v.VoiceInfo.Culture.TwoLetterISOLanguageName == "en")
                .OrderBy(v => v.VoiceInfo.Culture.Name == "en-US" ? 0 : 1)
                .ThenBy(v => v.VoiceInfo.Name, StringComparer.Ordinal)
                .FirstOrDefault();
            if (chosen == null)
            {
                throw new InvalidOperationException("Windows has no English voice of its own installed.");
            }

            voice.SelectVoice(chosen.VoiceInfo.Name);
            return chosen.VoiceInfo.Name;
        }

        private static float[] SpeakOne(SpeechSynthesizer voice, string text)
        {
            using (var stream = new MemoryStream())
            {
                voice.SetOutputToAudioStream(stream, new SpeechAudioFormatInfo(SoundScene.Rate, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
                voice.Speak(text);
                voice.SetOutputToNull();

                byte[] bytes = stream.ToArray();
                var samples = new float[bytes.Length / 2];
                for (int i = 0; i < samples.Length; i++)
                {
                    samples[i] = BitConverter.ToInt16(bytes, 2 * i) / 32768f;
                }

                const float quiet = 0.004f;
                int first = Array.FindIndex(samples, s => Math.Abs(s) > quiet);
                int last = Array.FindLastIndex(samples, s => Math.Abs(s) > quiet);
                return first < 0 ? new float[0] : samples.Skip(first).Take(last - first + 1).ToArray();
            }
        }
    }
}
