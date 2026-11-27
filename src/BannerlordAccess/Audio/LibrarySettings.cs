using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.Audio
{
    /// <summary>
    /// The settings the mod gives the sound library (round 102, step 1b of the sound
    /// engine). Pure: this only composes the text; <c>Adapters/OpenAlDevice</c> writes the
    /// file and names it to the library.
    ///
    /// Why a file at all: OpenAL Soft reads settings files the mod did not write. A file
    /// in the user's roaming folder applies to every program that uses the library, and a
    /// setting there beats what a program asks for through the library's own interface
    /// (seen in round 102: such a file's "sources" replaced the number of voices the
    /// mod had asked for). The library reads the file named by ALSOFT_CONF last, and a
    /// later file wins, key by key. So everything the mod's sound depends on, and that
    /// such a file could change, is set here, whatever its default is.
    /// </summary>
    internal static class LibrarySettings
    {
        /// <summary>The settings file's name. It is written anew at each start.</summary>
        public const string FileName = "BannerlordAccess.OpenALSoft.ini";

        /// <summary>The name of the file the library writes its own account of its start into.</summary>
        public const string LogFileName = "OpenALSoft.log";

        /// <summary>The ear data every test and the quiz are measured with: the one inside the library.</summary>
        public const string BuiltInEarData = "Built-In HRTF";

        /// <summary>More than any device of the mod asks for: this number is only a ceiling.</summary>
        public const int SourceCeiling = 1024;

        /// <summary>What the mod pins, in the order it is written, as the library names it.</summary>
        public static IReadOnlyList<KeyValuePair<string, string>> Pinned => new[]
        {
            // Each sound gets the ear filters of its own direction. The other modes mix all
            // sounds into a few channels first: cheaper, and blurred.
            new KeyValuePair<string, string>("hrtf-mode", "full"),

            // The ear data inside the library, not a file some other program left as the default.
            new KeyValuePair<string, string>("default-hrtf", BuiltInEarData),

            // How many sounds may exist. A file elsewhere must not lower it under the mod's voices.
            new KeyValuePair<string, string>("sources", SourceCeiling.ToString(System.Globalization.CultureInfo.InvariantCulture)),

            // No blending of left and right in the plain stereo rendering: it would blur the side a sound is on.
            new KeyValuePair<string, string>("cf_level", "0"),
        };

        /// <summary>The setting that names the folders the library looks for ear data in.</summary>
        public const string EarDataFoldersKey = "hrtf-paths";

        /// <summary>
        /// The file's text. Without a folder it is plain letters only. With one, the
        /// folder for the mod's own ear data is named to the library. The file is written
        /// as UTF-8, which is how the library reads a folder's name in any
        /// script (tried in round 102).
        ///
        /// The folder's entry ends with a comma, and the comma matters: without it the
        /// library lists only the files in that folder and drops its own built-in ear
        /// data from the list (found in round 102, from the library's log). With it, the
        /// library's usual places are listed too, the built-in data among them. Which ear
        /// data a device renders with is then chosen by name when the device is opened.
        /// </summary>
        public static string Compose(string? earDataFolder = null)
        {
            var text = new StringBuilder();
            text.Append("# Written by Bannerlord Access at each start. Changes made here are lost.\n");
            text.Append("# The sound library reads this file last, so what it sets holds whatever\n");
            text.Append("# another OpenAL settings file on this machine says.\n");
            text.Append("[general]\n");
            foreach (KeyValuePair<string, string> setting in Pinned)
            {
                text.Append(setting.Key).Append(" = ").Append(setting.Value).Append('\n');
            }

            if (!string.IsNullOrEmpty(earDataFolder))
            {
                text.Append(EarDataFoldersKey).Append(" = ").Append(earDataFolder).Append(",\n");
            }

            return text.ToString();
        }
    }
}
