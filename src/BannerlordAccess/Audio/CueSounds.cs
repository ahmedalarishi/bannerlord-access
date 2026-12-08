using System;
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
    ///
    /// Round 121, the sounds of people, asked for by the owner: the coo, the chime and the
    /// growl. They are heard side by side in one sweep, at any distance, and the distance
    /// moves the pitch. So each has a character of its own that no pitch can take away:
    /// the coo swells, the chime is a chord, the growl is rough. Their numbers come from a
    /// search for the recipes that stay farthest from each other and from the three older
    /// cues; the cue tests hold every pair as far apart as the ping and the knock. The
    /// coo's are the owner's choice between two since round 122: the plainer one.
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

        /// <summary>
        /// A soft "woo": a plain tone that swells, with one weak overtone. The least sharp of
        /// all the cues, because it is heard the most: for people who are neither friend nor
        /// enemy, and they need no high profile. Its corner lies just above its pitch, so
        /// behind it is quieter more than duller: so plain a sound has hardly any
        /// brightness to lose.
        /// </summary>
        public static CueSpec Coo => new CueSpec
        {
            FrequencyHz = 440,
            Milliseconds = 160,
            Partials = 2,
            PartialRolloff = 0.3,
            DecayDb = 12,
            DarkenCornerHz = 480,
            RiseMilliseconds = 40,
            FallMilliseconds = 45,
        };

        /// <summary>A small chime: a note, its major third and its octave, struck together.</summary>
        public static CueSpec Chime => new CueSpec
        {
            FrequencyHz = 790,
            Milliseconds = 150,
            Partials = 2,
            PartialRolloff = 0.35,
            DecayDb = 16,
            DarkenCornerHz = 990,
            RiseMilliseconds = 4,
            Chord = new[] { new ChordNote(1.25, 1.0), new ChordNote(2, 0.5) },
        };

        /// <summary>
        /// A short, low growl: sixty-six beats a second make it rough, at every distance
        /// alike. It names an enemy when the player asks what is around them. It is no
        /// alarm: a warning of an attack (step 5 of the plan) needs a sound of its own.
        /// </summary>
        public static CueSpec Growl => new CueSpec
        {
            FrequencyHz = 330,
            Milliseconds = 130,
            Partials = 14,
            PartialRolloff = 0.92,
            DecayDb = 8,
            DarkenCornerHz = 860,
            BeatHz = 66,
            BeatDepth = 1,
        };

        /// <summary>The cues' names, for whoever asks a <see cref="CuePlayer"/> for one.</summary>
        public const string PingName = "Ping";

        public const string TockName = "Tock";

        public const string TickName = "Tick";

        public const string CooName = "Coo";

        public const string ChimeName = "Chime";

        public const string GrowlName = "Growl";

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
                case CooName: return "coo";
                case ChimeName: return "chime";
                case GrowlName: return "growl";
                default: return name;
            }
        }

        /// <summary>
        /// A cue sound's name as the mod has it, whatever case it was given in: a settings
        /// file may spell it as its writer likes. Null when it is no cue sound.
        /// </summary>
        public static string? NameOf(string? name)
        {
            foreach (KeyValuePair<string, CueSpec> cue in All)
            {
                if (string.Equals(cue.Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    return cue.Key;
                }
            }

            return null;
        }

        /// <summary>Every cue, with its name.</summary>
        public static IReadOnlyList<KeyValuePair<string, CueSpec>> All => new[]
        {
            new KeyValuePair<string, CueSpec>(PingName, Ping),
            new KeyValuePair<string, CueSpec>(TockName, Tock),
            new KeyValuePair<string, CueSpec>(TickName, Tick),
            new KeyValuePair<string, CueSpec>(CooName, Coo),
            new KeyValuePair<string, CueSpec>(ChimeName, Chime),
            new KeyValuePair<string, CueSpec>(GrowlName, Growl),
        };
    }
}
