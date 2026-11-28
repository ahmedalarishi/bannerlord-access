using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The mod's cue sounds in all their versions (round 108): each cue of
    /// <see cref="CueSounds"/>, made once by one coding. It knows no sound device; a
    /// <see cref="CuePlayer"/> plays from it.
    ///
    /// Making a cue's versions is real work, about a tenth of a second and more: too long
    /// for a frame of the game. So a bank may be asked from any thread.
    /// <see cref="Prepare"/> makes cues away from the game's thread, and
    /// <see cref="IsPrepared"/> answers without waiting for a cue that is being made, so
    /// that whoever plays on the game's thread can stay silent until its sounds are there.
    /// </summary>
    internal sealed class CueBank
    {
        private readonly ConcurrentDictionary<string, CueVersions> _cues =
            new ConcurrentDictionary<string, CueVersions>(StringComparer.Ordinal);
        private readonly object _making = new object();

        public CueBank(CueCoding? coding = null)
        {
            Coding = coding ?? new CueCoding();
        }

        /// <summary>The codes every cue here is made by, and has to be placed by.</summary>
        public CueCoding Coding { get; }

        /// <summary>Whether a cue's versions have been made. Never waits.</summary>
        public bool IsPrepared(string name) => _cues.ContainsKey(name);

        /// <summary>Makes these cues' versions now, on the calling thread, unless they are there.</summary>
        public void Prepare(params string[] names)
        {
            foreach (string name in names)
            {
                Cue(name);
            }
        }

        /// <summary>
        /// A cue in all its versions, made on the calling thread when it is not there yet.
        /// Two askers never make the same cue twice: the second waits for the first. An
        /// unknown name is refused.
        /// </summary>
        public CueVersions Cue(string name)
        {
            if (_cues.TryGetValue(name, out CueVersions? cue))
            {
                return cue;
            }

            lock (_making)
            {
                if (_cues.TryGetValue(name, out cue))
                {
                    return cue;
                }

                foreach (KeyValuePair<string, CueSpec> known in CueSounds.All)
                {
                    if (string.Equals(known.Key, name, StringComparison.Ordinal))
                    {
                        cue = CueVersions.Build(known.Key, known.Value, Coding);
                        _cues[known.Key] = cue;
                        return cue;
                    }
                }
            }

            throw new ArgumentException($"The mod has no cue sound named '{name}'.", nameof(name));
        }
    }
}
