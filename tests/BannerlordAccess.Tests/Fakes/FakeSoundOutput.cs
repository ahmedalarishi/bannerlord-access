using System;
using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The sound output as a sound system asks for it (round 125): in the mod that is the
    /// sound check, which opens the device if it is not open and tells the asker whether
    /// it is there. This one answers during the asking, as an output does that is open
    /// already or cannot be had, or it keeps the asker waiting until a test ends the
    /// opening. Until this round each sound system's tests had a stand-in of their own.
    /// </summary>
    public sealed class FakeSoundOutput
    {
        private readonly FakeAudioDevice? _device;

        /// <summary>The output is still opening: whoever asks waits until <see cref="Ends"/>.</summary>
        public bool StillOpening;

        /// <summary>What an asker is told at once when it is not still opening: it is open, or it did not open.</summary>
        public bool Opens = true;

        /// <summary>When set, asking for the output throws this.</summary>
        public Exception? ThrowOnAsking;

        /// <summary>How often the output was asked for.</summary>
        public int Asked;

        /// <summary>Whoever waits for the opening to end, in the order they asked.</summary>
        public readonly List<Action<bool>> Waiting = new List<Action<bool>>();

        /// <param name="device">The device that is open once the output is. Left out, there is none to open.</param>
        public FakeSoundOutput(FakeAudioDevice? device = null)
        {
            _device = device;
        }

        /// <summary>What a sound system is given as its way to the output.</summary>
        public void EnsureOpen(Action<bool> whenEnded)
        {
            Asked++;
            if (ThrowOnAsking != null)
            {
                throw ThrowOnAsking;
            }

            if (StillOpening)
            {
                Waiting.Add(whenEnded);
                return;
            }

            Tell(whenEnded, Opens);
        }

        /// <summary>
        /// The opening has ended: everyone who waited is told, in the order they asked, as
        /// the sound check tells them on its next tick. With nobody waiting it throws: a
        /// test that ends an opening means that one was asked for.
        /// </summary>
        public void Ends(bool opened)
        {
            if (Waiting.Count == 0)
            {
                throw new InvalidOperationException("Nobody waits for the sound output.");
            }

            Action<bool>[] waited = Waiting.ToArray();
            Waiting.Clear();
            foreach (Action<bool> whenEnded in waited)
            {
                Tell(whenEnded, opened);
            }
        }

        private void Tell(Action<bool> whenEnded, bool opened)
        {
            if (opened)
            {
                _device?.Open(out _);
            }

            whenEnded(opened);
        }
    }
}
