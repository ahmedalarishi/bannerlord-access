using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Audio;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;

namespace BannerlordAccess.Tests.Audio
{
    /// <summary>A place given from the listener, in meters: to the right, up, and ahead.</summary>
    internal readonly struct Spot
    {
        public Spot(float right, float up, float ahead)
        {
            Right = right;
            Up = up;
            Ahead = ahead;
        }

        public float Right { get; }

        public float Up { get; }

        public float Ahead { get; }

        /// <summary>A place by its bearing: degrees clockwise from straight ahead (90 is to the right), and its distance.</summary>
        public static Spot At(double degrees, double meters, double up = 0)
        {
            double radians = degrees * Math.PI / 180.0;
            return new Spot((float)(Math.Sin(radians) * meters), (float)up, (float)(Math.Cos(radians) * meters));
        }
    }

    /// <summary>A spoken label of a scene: when it starts, and how long the scene keeps quiet for it.</summary>
    internal sealed class SceneLabel
    {
        public SceneLabel(string text, double startSeconds, double slotSeconds, bool isALine)
        {
            Text = text;
            StartSeconds = startSeconds;
            SlotSeconds = slotSeconds;
            IsALine = isALine;
        }

        public string Text { get; }

        public double StartSeconds { get; }

        public double SlotSeconds { get; }

        /// <summary>Whether the mod says it, as the screen reader would in the game, and not the voice that leads through the file.</summary>
        public bool IsALine { get; }
    }

    /// <summary>What an event of a scene can use while the scene is rendered.</summary>
    internal sealed class SceneRun
    {
        private readonly Dictionary<short[], int> _buffers = new Dictionary<short[], int>();

        public SceneRun(OpenAlDevice device)
        {
            Device = device;
        }

        public OpenAlDevice Device { get; }

        /// <summary>Voices an event started and a later event moves or stops, by a name the scene chose.</summary>
        public Dictionary<string, int> Voices { get; } = new Dictionary<string, int>();

        /// <summary>The device's stored sound for these samples, stored on first use.</summary>
        public int Buffer(short[] samples)
        {
            if (!_buffers.TryGetValue(samples, out int buffer))
            {
                buffer = Device.CreateBuffer(samples, CueSynth.SampleRate);
                if (buffer == 0)
                {
                    throw new InvalidOperationException("The device did not take a sound.");
                }

                _buffers[samples] = buffer;
            }

            return buffer;
        }
    }

    /// <summary>
    /// Sound events on a time line, rendered through the real sound library into memory
    /// (round 102). One scene serves three uses: the rendering tests assert on a small one,
    /// the audition files are one written out, and a recorded battle will be replayed as one.
    ///
    /// A scene is written from start to end with a cursor: <see cref="Say"/> keeps a quiet
    /// slot for a spoken label and moves on, <see cref="Cue"/> plays at the cursor,
    /// <see cref="Wait"/> moves on. Events land on the exact sample of their time, so a
    /// scene renders the same every time. The spoken labels are no part of the rendering:
    /// they are laid into the slots only when a file is written for a listener.
    /// </summary>
    internal sealed class SoundScene
    {
        public const int Rate = OpenAlDevice.RenderRate;

        /// <summary>The quiet stretch every rendered scene ends with.</summary>
        public const double TailSeconds = 0.25;

        private readonly List<KeyValuePair<double, Action<SceneRun>>> _events = new List<KeyValuePair<double, Action<SceneRun>>>();
        private readonly List<SceneLabel> _labels = new List<SceneLabel>();
        private readonly List<PlayedSound> _sounds = new List<PlayedSound>();
        private double _cursor;

        public SoundScene(CueCoding coding)
        {
            Coding = coding;
        }

        public CueCoding Coding { get; }

        /// <summary>Where the cursor stands: the scene's length so far.</summary>
        public double Seconds => _cursor;

        public IReadOnlyList<SceneLabel> Labels => _labels;

        /// <summary>
        /// Every cue of the scene as the device will get it, with its time from the scene's
        /// start, in the order they were written: those that the scene places itself, and what a
        /// script lays in. A voice that is held and moved, as the steady tone, is none of them.
        /// </summary>
        public IReadOnlyList<PlayedSound> Sounds => _sounds;

        /// <summary>A spoken label at the cursor. The scene stays quiet for as long as the words are expected to take.</summary>
        /// <param name="isALine">Whether the mod says it, and not the voice that leads through the file.</param>
        public void Say(string text, bool isALine = false)
        {
            // Measured on the Windows voice the labels are spoken with (round 102): about
            // 55 milliseconds a letter and half a second at each comma, colon, full stop or
            // question mark inside the text. A digit is spoken as a word of some five letters
            // (round 121). Words that still do not fit are refused when the file is written.
            int pausesInside = Math.Max(0, text.Count(letter => ",.:?".IndexOf(letter) >= 0) - 1);
            int letters = text.Length + 4 * text.Count(char.IsDigit);
            double slot = 0.65 + 0.055 * letters + 0.5 * pausesInside;
            _labels.Add(new SceneLabel(text, _cursor, slot, isALine));
            _cursor += slot;
        }

        public void Wait(double seconds) => _cursor += seconds;

        /// <summary>One cue at the cursor, said by the placement rules for its place.</summary>
        public void Cue(CueVersions cue, Spot spot, float gain = 1f) => CueAt(_cursor, cue, spot, gain);

        /// <summary>The same cue a few times, a fixed time apart, moving the cursor past them.</summary>
        public void Cues(CueVersions cue, Spot spot, int count, double apartSeconds)
        {
            for (int i = 0; i < count; i++)
            {
                Cue(cue, spot);
                Wait(apartSeconds);
            }
        }

        /// <summary>
        /// A cue that repeats for a stretch from the cursor on, each repeat placed afresh
        /// where the thing is by then (<paramref name="where"/> gets the stretch's progress,
        /// 0 to 1) and followed by the next after the time its distance asks for. The
        /// cursor stays: several things can repeat over the same stretch.
        /// </summary>
        public void Repeat(CueVersions cue, double seconds, Func<double, Spot> where, double startAfter = 0, float gain = 1f)
        {
            for (double t = startAfter; t < seconds;)
            {
                Spot spot = where(t / seconds);
                CueAt(_cursor + t, cue, spot, gain);
                t += Placement.Place(spot.Right, spot.Up, spot.Ahead, Coding).PeriodSeconds;
            }
        }

        /// <summary>What one of the mod's systems played over a stretch, each sound at its time from the cursor on. The cursor stays.</summary>
        public void Lay(IEnumerable<PlayedSound> stretch)
        {
            double start = _cursor;
            foreach (PlayedSound sound in stretch)
            {
                Play(new PlayedSound(start + sound.Seconds, sound.Cue, sound.Samples, sound.Where));
            }
        }

        /// <summary>Anything else at the cursor: a voice that loops, a move, a stop.</summary>
        public void Do(Action<SceneRun> action) => DoAt(_cursor, action);

        public void DoAt(double seconds, Action<SceneRun> action)
        {
            _events.Add(new KeyValuePair<double, Action<SceneRun>>(seconds, action));
        }

        /// <summary>The stretch after a label, up to the next label or the scene's end, in frames.</summary>
        public (int From, int To) Segment(string label)
        {
            int index = _labels.FindIndex(l => l.Text == label);
            if (index < 0)
            {
                throw new ArgumentException($"The scene has no label '{label}'.", nameof(label));
            }

            double from = _labels[index].StartSeconds + _labels[index].SlotSeconds;
            double to = index + 1 < _labels.Count ? _labels[index + 1].StartSeconds : _cursor + TailSeconds;
            return ((int)Math.Round(from * Rate), (int)Math.Round(to * Rate));
        }

        /// <summary>The whole scene as the device renders it: samples of all channels in turn, frame after frame.</summary>
        public float[] Render(RenderLayout layout, int maxVoices = OpenAlDevice.DefaultVoices)
        {
            using (OpenAlDevice device = OpenAlDevice.CreateForRenderingIntoMemory(
                AppContext.BaseDirectory, new LogService(new FakeLogSink()), layout, maxVoices))
            {
                if (device.Open(out string? failure) == null)
                {
                    throw new InvalidOperationException("The library could not open a device that renders into memory: " + failure);
                }

                var run = new SceneRun(device);
                int frames = (int)Math.Round((_cursor + TailSeconds) * Rate);
                var rendered = new float[frames * device.Channels];
                int done = 0;

                foreach (KeyValuePair<double, Action<SceneRun>> scheduled in _events.OrderBy(e => e.Key))
                {
                    int at = Math.Min(frames, (int)Math.Round(scheduled.Key * Rate));
                    done = RenderUpTo(device, rendered, done, at);
                    scheduled.Value(run);
                }

                RenderUpTo(device, rendered, done, frames);
                return rendered;
            }
        }

        private void CueAt(double seconds, CueVersions cue, Spot spot, float gain)
        {
            PlacedCue placed = Placement.Place(spot.Right, spot.Up, spot.Ahead, Coding, gain);
            if (!placed.IsValid)
            {
                throw new InvalidOperationException("A scene placed a cue at a place that is not a number.");
            }

            Play(new PlayedSound(seconds, cue.Name, cue.Samples(placed.Glide, placed.Darkness, placed.Lowering), placed.Sound));
        }

        private void Play(PlayedSound sound)
        {
            _sounds.Add(sound);
            DoAt(sound.Seconds, run =>
            {
                if (run.Device.Play(run.Buffer(sound.Samples), sound.Where) == 0)
                {
                    throw new InvalidOperationException($"No voice was free for the cue '{sound.Cue}' at {sound.Seconds:F2} seconds.");
                }
            });
        }

        private static int RenderUpTo(OpenAlDevice device, float[] rendered, int done, int upTo)
        {
            if (upTo > done)
            {
                float[] part = device.Render(upTo - done);
                Array.Copy(part, 0, rendered, done * device.Channels, part.Length);
            }

            return Math.Max(done, upTo);
        }
    }
}
