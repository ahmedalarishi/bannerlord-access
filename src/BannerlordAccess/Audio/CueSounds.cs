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
    ///
    /// Round 103, by a listener's ear: both were a little too sharp, the ping more. Each
    /// lost its top overtone (the ping 13 percent of its sharpness, the knock 5), and each
    /// corner came down a little, so that behind differs from ahead by more than before.
    /// The cue tests hold both to the sharpness they have since then.
    /// </summary>
    internal static class CueSounds
    {
        /// <summary>A bright, short, bell-like tone. Its pitch has room to glide either way.</summary>
        public static CueSpec Ping => new CueSpec
        {
            FrequencyHz = 1200,
            Milliseconds = 100,
            Partials = 5,
            PartialRolloff = 0.85,
            DecayDb = 18,
            DarkenCornerHz = 2600,
        };

        /// <summary>A low, dry knock: much shorter to the ear than the ping, and an octave and more below it.</summary>
        public static CueSpec Tock => new CueSpec
        {
            FrequencyHz = 500,
            Milliseconds = 90,
            Partials = 6,
            PartialRolloff = 0.85,
            DecayDb = 30,
            DarkenCornerHz = 1300,
        };

        /// <summary>
        /// The sound check's tick: one tone, short, quiet and small. A cue since round 106,
        /// by a listener's ear ("very good ... for movement": a candidate for the beacon).
        /// It is the softest of the three. What it cannot do: a single tone has no
        /// brightness to lose, so its corner lies below its pitch and behind it is only
        /// quieter, not duller; and a single tone is the hardest sound to place at the
        /// side. Whoever plays it has to say "behind" by another means.
        /// </summary>
        public static CueSpec Tick => new CueSpec
        {
            FrequencyHz = 2000,
            Milliseconds = 60,
            Partials = 1,
            DecayDb = 60,
            DarkenCornerHz = 1000,
        };

        /// <summary>The cues' names, for whoever asks a <see cref="CuePlayer"/> for one.</summary>
        public const string PingName = "Ping";

        public const string TockName = "Tock";

        public const string TickName = "Tick";

        /// <summary>Every cue, with its name.</summary>
        /// <summary>
        /// The word a player hears for a cue sound, wherever one is named: the hearing
        /// quiz's Sound row, the options screen. The names above are the mod's own, for
        /// code, settings and logs.
        /// </summary>
        public static string SpokenWord(string name)
        {
            switch (name)
            {
                case PingName: return "ping";
                case TockName: return "knock";
                case TickName: return "tick";
                default: return name;
            }
        }

        public static IReadOnlyList<KeyValuePair<string, CueSpec>> All => new[]
        {
            new KeyValuePair<string, CueSpec>(PingName, Ping),
            new KeyValuePair<string, CueSpec>(TockName, Tock),
            new KeyValuePair<string, CueSpec>(TickName, Tick),
        };
    }
}
