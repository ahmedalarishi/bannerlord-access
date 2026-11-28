using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The mod's few settings, kept as a plain key=value text file in the module folder
    /// (Modules\BannerlordAccess\settings.txt) so the setup program can write it and a
    /// player can read or edit it by hand. Unknown keys are kept and rewritten; a
    /// missing or unreadable file means the defaults. No game references, shared with
    /// the setup program as source.
    /// </summary>
    internal sealed class ModSettings
    {
        public const string FileName = "settings.txt";

        public const string EnableAchievementsKey = "EnableAchievements";

        public const string BoardGameRepeatsMovesKey = "BoardGameRepeatsMoves";

        public const string SpeakFleetRefusalInScenesKey = "SpeakFleetRefusalInScenes";

        public const string LogAttackTimingKey = "LogAttackTiming";

        public const string PathBeaconKey = "PathBeacon";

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
        /// The board game as it spoke before round 94: the game's own "You move a pawn."
        /// and "Your opponent moves a pawn." messages are read out, and the turn line
        /// says the player's own move again. Off by default (the quieter form the user
        /// approved); a line in settings.txt brings the old form back.
        /// </summary>
        public bool BoardGameRepeatsMoves
        {
            get => ReadBool(BoardGameRepeatsMovesKey, false);
            set => _values[BoardGameRepeatsMovesKey] = value ? "true" : "false";
        }

        /// <summary>
        /// The game's "Can't access fleet menu right now!" after every U press in a scene,
        /// where U is also the weapon mode key the mod answers itself. Off by default
        /// (round 98, the user's word); a line in settings.txt speaks it again. See
        /// <see cref="SceneMessageMutes"/>, also for what War Sails will ask of it.
        /// </summary>
        public bool SpeakFleetRefusalInScenes
        {
            get => ReadBool(SpeakFleetRefusalInScenesKey, false);
            set => _values[SpeakFleetRefusalInScenesKey] = value ? "true" : "false";
        }

        /// <summary>
        /// The path beacon (round 108): a sound where the next stretch of the path to the
        /// chosen target leads. Off by default, as every sound cue is. Its key in a scene
        /// (Ctrl plus M) switches it, and the mod writes the choice here so that it holds
        /// at the next start.
        /// </summary>
        public bool PathBeacon
        {
            get => ReadBool(PathBeaconKey, false);
            set => _values[PathBeaconKey] = value ? "true" : "false";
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

        /// <summary>
        /// The measuring instrument of the combat study (round 102): while this is on,
        /// the log gets one line for each attack of an enemy near the player, with how
        /// long its wind-up and its swing took (<see cref="AttackTimingTracker"/>).
        /// Nothing is spoken and nothing in the game changes. Off by default.
        /// </summary>
        public bool LogAttackTiming
        {
            get => ReadBool(LogAttackTimingKey, false);
            set => _values[LogAttackTimingKey] = value ? "true" : "false";
        }

        public string Serialize()
        {
            var builder = new StringBuilder();
            builder.AppendLine("# Bannerlord Access settings. One setting per line, key=value.");
            builder.AppendLine("# EnableAchievements: true skips the game's unofficial-modules achievement check; cheats still disable achievements.");
            builder.AppendLine("# BoardGameRepeatsMoves: true reads the game's own move messages and repeats your move in the turn line, as before.");
            builder.AppendLine("# SpeakFleetRefusalInScenes: true speaks the game's fleet menu refusal after every U press in a scene again.");
            builder.AppendLine("# LogAttackTiming: true writes a line into the log for each attack of an enemy near you, with its wind-up and swing times.");
            builder.AppendLine("# PathBeacon: true starts with the path beacon on. Ctrl plus M in a scene switches it and writes this line.");
            foreach (KeyValuePair<string, string> entry in _values)
            {
                builder.Append(entry.Key).Append('=').AppendLine(entry.Value);
            }

            return builder.ToString();
        }

        /// <summary>The settings in a file, or the defaults when it is missing or unreadable.</summary>
        public static ModSettings Load(string path)
        {
            try
            {
                return File.Exists(path) ? Parse(File.ReadAllText(path)) : new ModSettings();
            }
            catch (Exception)
            {
                return new ModSettings();
            }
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
            if (!_values.TryGetValue(key, out string value))
            {
                return fallback;
            }

            switch (value.Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "yes":
                case "on":
                    return true;
                case "false":
                case "0":
                case "no":
                case "off":
                    return false;
                default:
                    return fallback;
            }
        }
    }
}
