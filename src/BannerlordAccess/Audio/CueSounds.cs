using System.Collections.Generic;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The mod's cue sounds, by name (round 102, step 1b of the sound engine). Each is a
    /// recipe; none is a file. A sound here is named for how it sounds, not for what uses
    /// it: the systems that play cues (the beacon first) choose from this list.
    ///
    /// Every cue has brightness above its corner, because "behind is darker" needs
    /// something to take away: the cue tests check that for each entry. Two cues that could
    /// be confused get different sounds, not only different rhythms.
    /// </summary>
    internal static class CueSounds
    {
        /// <summary>A bright, short, bell-like tone. Its pitch has room to glide either way.</summary>
        public static CueSpec Ping => new CueSpec
        {
            FrequencyHz = 1200,
            Milliseconds = 100,
            Partials = 6,
            PartialRolloff = 0.85,
            DecayDb = 18,
            DarkenCornerHz = 3000,
        };

        /// <summary>A low, dry knock: much shorter to the ear than the ping, and an octave and more below it.</summary>
        public static CueSpec Tock => new CueSpec
        {
            FrequencyHz = 500,
            Milliseconds = 90,
            Partials = 7,
            PartialRolloff = 0.85,
            DecayDb = 30,
            DarkenCornerHz = 1500,
        };

        /// <summary>Every cue, with its name.</summary>
        public static IReadOnlyList<KeyValuePair<string, CueSpec>> All => new[]
        {
            new KeyValuePair<string, CueSpec>("Ping", Ping),
            new KeyValuePair<string, CueSpec>("Tock", Tock),
        };
    }
}
