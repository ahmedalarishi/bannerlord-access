using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The mod's cue sounds on a sound device (round 108): a <see cref="CueBank"/>, and the
    /// device's stored copy of every version that has been played. There is one for the
    /// whole mod, so that every system that plays cues (the hearing quiz, the path
    /// beacon) plays the very same sounds, by the same coding, and none is made twice.
    ///
    /// A cue is asked for by its name in <see cref="CueSounds"/>. The device gets a
    /// version when it is first played. Playing is for the game's thread only; the bank
    /// underneath may be prepared from another.
    /// </summary>
    internal sealed class CuePlayer
    {
        private readonly IAudioDevice _device;
        private readonly Dictionary<short[], int> _buffers = new Dictionary<short[], int>();

        /// <param name="bank">The cues to play from. Left out, the player has its own.</param>
        public CuePlayer(IAudioDevice device, CueBank? bank = null)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
            Bank = bank ?? new CueBank();
        }

        public CueBank Bank { get; }

        /// <summary>The codes every cue here is made and placed by.</summary>
        public CueCoding Coding => Bank.Coding;

        /// <summary>A cue in all its versions. An unknown name is refused.</summary>
        public CueVersions Cue(string name) => Bank.Cue(name);

        /// <summary>
        /// Plays one cue the way a place asks for it. The voice's number comes back, or 0
        /// when nothing was played: a place that is no place, or no voice free. A cue that
        /// has not been made yet is made first, on this thread.
        /// </summary>
        public int Play(string name, in PlacedCue placed)
        {
            if (!placed.IsValid)
            {
                return 0;
            }

            short[] samples = Bank.Cue(name).Samples(placed.Glide, placed.Darkness, placed.Lowering);
            if (!_buffers.TryGetValue(samples, out int buffer))
            {
                buffer = _device.CreateBuffer(samples, CueSynth.SampleRate);
                _buffers[samples] = buffer;
            }

            return _device.Play(buffer, placed.Sound);
        }
    }
}
