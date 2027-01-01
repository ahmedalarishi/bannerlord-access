using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The mod's few settings, kept as a plain key=value text file in the module folder
    /// (Modules\BannerlordAccess\settings.txt) so the setup program can write it and a
    /// player can read or edit it by hand. Unknown keys are kept and rewritten. No file means
    /// the defaults; one that is there and cannot be read is a failure (<see cref="Load"/>).
    /// No game references, shared with the setup program as source.
    /// </summary>
    internal sealed class ModSettings
    {
        public const string FileName = "settings.txt";

        public const string EnableAchievementsKey = "EnableAchievements";

        public const string StartWithWarSailsKey = "StartWithWarSails";

        public const string BoardGameRepeatsMovesKey = "BoardGameRepeatsMoves";

        /// <summary>
        /// "true" speaks the game's "Can't access fleet menu right now!" after every U press in a
        /// scene, where U is also the weapon mode key the mod answers itself. Left out, the line
        /// is left unspoken (round 98, the user's word). See <see cref="SceneMessageMutes"/>, also
        /// for what War Sails will ask of it.
        /// </summary>
        public const string SpeakFleetRefusalInScenesKey = "SpeakFleetRefusalInScenes";

        /// <summary>
        /// "true" switches on the measuring instrument of the combat study (round 102): the log
        /// gets one line for each attack of an enemy near the player, with how long its wind-up
        /// and its swing took (<see cref="AttackTimingTracker"/>). Nothing is spoken and nothing
        /// in the game changes. Left out, it is off.
        /// </summary>
        public const string LogAttackTimingKey = "LogAttackTiming";

        /// <summary>
        /// "false" starts with the path beacon off (round 108): a sound where the next stretch of
        /// the path to the tracked target leads. Left out, it is on: the owner's word (round 174).
        /// Its key in a scene (Ctrl plus M) switches it, and the mod writes the choice here so
        /// that it holds at the next start.
        /// </summary>
        public const string PathBeaconKey = "PathBeacon";

        /// <summary>
        /// "false" leaves the first scene of a session in third person, as the game starts every
        /// launch; it has no option for it. Left out, the mod switches to first person there
        /// (round 110): the owner's word (round 174).
        /// </summary>
        public const string StartInFirstPersonKey = "StartInFirstPerson";

        /// <summary>
        /// "false" has the mod keep no key from the game: the combat mode's keys then act for
        /// both at once in every scene. Left out, the mode is there and goes with the fight
        /// (round 148): the owner's word. The line is its only switch: the options screen has
        /// no row for it (round 153).
        /// </summary>
        public const string CombatModeKey = "CombatMode";

        /// <summary>
        /// "false" leaves Alt plus Tilde to the engine and its silent window. Left out, the
        /// mod's console comes up in its place (round 149): the owner's word.
        /// </summary>
        public const string SpeakingConsoleKey = "SpeakingConsole";

        /// <summary>
        /// Which types of parties the mod names by itself as they come into sight on the campaign
        /// map, a switch for each (round 158). Left out, enemies are named and the others are not:
        /// the owner's word.
        /// </summary>
        public const string EnemiesInSightKey = "EnemiesInSight";

        public const string LordsInSightKey = "LordsInSight";

        public const string CaravansInSightKey = "CaravansInSight";

        public const string VillagersInSightKey = "VillagersInSight";

        public const string OtherPartiesInSightKey = "OtherPartiesInSight";

        /// <summary>
        /// Which of the mod's cue sounds the path beacon plays on course, off course and
        /// behind (round 110), by its name (<see cref="CueSoundNames"/>). Left out, the
        /// beacon's own.
        /// </summary>
        public const string BeaconOnCourseSoundKey = "PathBeaconOnCourseSound";

        public const string BeaconOffCourseSoundKey = "PathBeaconOffCourseSound";

        public const string BeaconBehindSoundKey = "PathBeaconBehindSound";

        /// <summary>
        /// Which of the mod's cue sounds a sweep (Slash in a scene) plays: one for a thing
        /// (round 111), and one for a person by the side they are on (round 121). Left out,
        /// the sweep's own.
        /// </summary>
        public const string SweepSoundKey = "SweepSound";

        public const string SweepHostileSoundKey = "SweepHostileSound";

        public const string SweepFriendlySoundKey = "SweepFriendlySound";

        public const string SweepNeutralSoundKey = "SweepNeutralSound";

        /// <summary>"true" lets the path beacon go on sounding while a sweep plays (round 121). Off, it rests.</summary>
        public const string BeaconDuringSweepKey = "PathBeaconDuringSweep";

        /// <summary>
        /// "false" switches pulses off (round 144): everyone near the player repeats their
        /// kind's sound by themselves in a scene. Left out, they are on: the owner's word (round
        /// 174). The options screen has their one switch, and no key.
        /// </summary>
        public const string PulsesKey = "Pulses";

        /// <summary>
        /// Which kinds sound while pulses are on, a switch for each (round 144). Left out,
        /// the three kinds of people do and things do not: the owner's word of round 143.
        /// </summary>
        public const string PulsesHostileKey = "PulsesHostile";

        public const string PulsesFriendlyKey = "PulsesFriendly";

        public const string PulsesNeutralKey = "PulsesNeutral";

        public const string PulsesThingsKey = "PulsesThings";

        /// <summary>
        /// From one sound to the next for whatever is no enemy while pulses are on, in
        /// seconds (round 146, the owner's word): 1, 1.5 or 2. Left out, 1.5 (round 149).
        /// The same for all of them.
        /// </summary>
        public const string PulsesCalmSecondsKey = "PulsesCalmSeconds";

        /// <summary>
        /// The cue sounds' names, for the file's own explanations. The setup program shares
        /// this class and knows no sounds, so they are written out here; a test holds them
        /// to the mod's list.
        /// </summary>
        private const string CueSoundNames = "Ping, Tock, Tick, Coo, Chime or Growl";

        /// <summary>Which rendering the mod's sounds get: Library, HeadModel or Stereo (round 111; read when the game starts).</summary>
        public const string SoundRenderingKey = "SoundRendering";

        /// <summary>How far one press of Left or Right turns the player in a scene, in whole degrees (round 111).</summary>
        public const string ArrowTurnStepKey = "ArrowTurnStepDegrees";

        /// <summary>How fast the player turns while Left or Right is held in a scene, in whole degrees a second (round 111).</summary>
        public const string ArrowTurnRateKey = "ArrowTurnDegreesPerSecond";

        /// <summary>
        /// Opens the sound output at the main menu and not in the first scene, for a
        /// sound cue that is on (round 145). The mechanism is built and left inactive, on
        /// the owner's word: an opening in the first scene took 12 and 16 seconds in two
        /// sessions and under two seconds at the main menu, and why is not understood
        /// yet. So this key is not on the options screen and has no line among the file's
        /// comments: only a hand edit switches it on.
        /// </summary>
        public const string SoundOutputAtMainMenuKey = "SoundOutputAtMainMenu";

        /// <summary>
        /// U on an animal in the inventory slaughters it, at the second press (round 165). Built and
        /// switched off, on the owner's word (round 166): the game makes everything final that was
        /// moved on the screen before a slaughter. How it is to go instead is decided (round 168) and
        /// not built. So this key too is not on the options screen and has no line among the file's
        /// comments: only a hand edit switches it on.
        /// </summary>
        public const string AnimalSlaughterKey = "AnimalSlaughter";

        private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Skip the game's unofficial-modules achievement check (and nothing else).
        /// Off by default: it is the player's own decision.
        /// </summary>
        public bool EnableAchievements
        {
            get => ReadBool(EnableAchievementsKey, false);
            set => _values[EnableAchievementsKey] = value ? "true" : "false";
        }

        /// <summary>
        /// The setup program starts the game with the paid expansion War Sails, where it is
        /// installed. Off by default: the mod was never tried with it, and a campaign loads only
        /// with the choice it was started with.
        /// </summary>
        public bool StartWithWarSails
        {
            get => ReadBool(StartWithWarSailsKey, false);
            set => _values[StartWithWarSailsKey] = value ? "true" : "false";
        }

        /// <summary>
        /// The filter that keeps the combat mode's keys from the game (round 148): on unless
        /// the line switches it off, for a game update that breaks it. Read when the game
        /// starts.
        /// </summary>
        public bool CombatMode => ReadBool(CombatModeKey, true);

        /// <summary>
        /// The board game says each move twice over (round 94): the game's own "You move a
        /// pawn." and "Your opponent moves a pawn." are read out, and the turn line says the
        /// player's own move again. Off by default: the quieter form is the one the user
        /// approved.
        /// </summary>
        public bool BoardGameRepeatsMoves => ReadBool(BoardGameRepeatsMovesKey, false);

        /// <summary>See <see cref="SoundOutputAtMainMenuKey"/>. Off unless the file says otherwise.</summary>
        public bool SoundOutputAtMainMenu => ReadBool(SoundOutputAtMainMenuKey, false);

        /// <summary>See <see cref="AnimalSlaughterKey"/>. Off unless the file says otherwise.</summary>
        public bool AnimalSlaughter => ReadBool(AnimalSlaughterKey, false);

        /// <summary>A setting's text as the file has it, by its key; null when the file does not have it.</summary>
        public string? Get(string key)
        {
            return _values.TryGetValue(key, out string value) ? value : null;
        }

        /// <summary>Sets a setting's text by its key.</summary>
        public void Set(string key, string value)
        {
            _values[key] = value;
        }

        /// <summary>
        /// A switch's text as on or off, read as tolerantly as the file is: true, 1, yes
        /// and on; false, 0, no and off. False as the answer for anything else.
        /// </summary>
        public static bool TryParseSwitch(string? text, out bool on)
        {
            switch ((text ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "yes":
                case "on":
                    on = true;
                    return true;
                case "false":
                case "0":
                case "no":
                case "off":
                    on = false;
                    return true;
                default:
                    on = false;
                    return false;
            }
        }

        public static ModSettings Parse(string? text)
        {
            var settings = new ModSettings();
            if (text == null)
            {
                return settings;
            }

            foreach (string rawLine in text.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal) || line.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                int split = line.IndexOf('=');
                if (split <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, split).Trim();
                string value = line.Substring(split + 1).Trim();
                if (key.Length > 0)
                {
                    settings._values[key] = value;
                }
            }

            return settings;
        }

        public string Serialize()
        {
            var builder = new StringBuilder();
            builder.AppendLine("# Bannerlord Access settings. One setting per line, key=value.");
            builder.AppendLine("# EnableAchievements: true skips the game's unofficial-modules achievement check; cheats still disable achievements.");
            builder.AppendLine("# StartWithWarSails: true starts the game with the paid expansion War Sails where it is installed, when Steam's Play button starts it with the mod.");
            builder.AppendLine("# BoardGameRepeatsMoves: true reads the game's own move messages and repeats your move in the turn line, as before.");
            builder.AppendLine("# SpeakFleetRefusalInScenes: true speaks the game's fleet menu refusal after every U press in a scene again.");
            builder.AppendLine("# LogAttackTiming: true writes a line into the log for each attack of an enemy near you, with its wind-up and swing times.");
            builder.AppendLine("# PathBeacon: false starts with the path beacon off. Otherwise it is on. Ctrl plus M in a scene switches it and writes this line.");
            builder.AppendLine("# PathBeaconOnCourseSound, PathBeaconOffCourseSound, PathBeaconBehindSound: " + CueSoundNames + ", the sound the path beacon plays.");
            builder.AppendLine("# SweepHostileSound, SweepFriendlySound, SweepNeutralSound, SweepSound: " + CueSoundNames
                + ", the sound a sweep plays for an enemy, someone on your side, someone on no side, and a thing (Slash in a scene).");
            builder.AppendLine("# PathBeaconDuringSweep: false has the path beacon rest while a sweep plays. Otherwise it goes on sounding.");
            builder.AppendLine("# Pulses: false switches pulses off. Otherwise everyone near you makes their sound again and again in a scene. "
                + "An enemy repeats faster the nearer they are; everyone and everything else keeps a calm pace.");
            builder.AppendLine("# PulsesHostile, PulsesFriendly, PulsesNeutral, PulsesThings: which kinds sound while pulses are on. "
                + "Left out, enemies, people on your side and people on no side do, and things do not.");
            builder.AppendLine("# PulsesCalmSeconds: 1, 1.5 or 2, the seconds from one sound to the next for whatever is no enemy. "
                + "Left out, 1.5.");
            builder.AppendLine("# SoundRendering: Library (headphones, the sound library's ear data), HeadModel (headphones, the mod's own) or Stereo (speakers). Read when the game starts.");
            builder.AppendLine("# CombatMode: false switches the combat mode off, for a game update that breaks it: its keys then act for the mod and for the game at once in every scene. "
                + "Read when the game starts. The options screen has no row for it.");
            builder.AppendLine("# SpeakingConsole: false leaves Alt plus Tilde to the game's own console window, which no screen reader can read. "
                + "Otherwise the mod's console comes up in its place.");
            builder.AppendLine("# EnemiesInSight, LordsInSight, CaravansInSight, VillagersInSight, OtherPartiesInSight: "
                + "which parties the mod names as they come into sight on the campaign map. Left out, enemies are said and the others are not.");
            builder.AppendLine("# StartInFirstPerson: false leaves the first scene of a session in third person, as the game starts. "
                + "Otherwise the mod switches to first person there.");
            builder.AppendLine("# ArrowTurnStepDegrees, ArrowTurnDegreesPerSecond: how far one press of Left or Right turns you in a scene, and how fast it turns you while held.");
            builder.AppendLine("# The mod's options screen (Ctrl plus F11 in the game) changes these lines; a hand edit works too.");
            foreach (KeyValuePair<string, string> entry in _values)
            {
                builder.Append(entry.Key).Append('=').AppendLine(entry.Value);
            }

            return builder.ToString();
        }

        /// <summary>
        /// The settings in a file, or the defaults when there is no file. A file that is there
        /// and cannot be read throws (round 115): a caller that writes the settings back must
        /// not write the defaults over the player's own, and the caller says what failed.
        /// </summary>
        public static ModSettings Load(string path)
        {
            return File.Exists(path) ? Parse(File.ReadAllText(path)) : new ModSettings();
        }

        public void Save(string path)
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, Serialize(), new UTF8Encoding(false));
        }

        private bool ReadBool(string key, bool fallback)
        {
            return _values.TryGetValue(key, out string value) && TryParseSwitch(value, out bool on) ? on : fallback;
        }
    }
}
