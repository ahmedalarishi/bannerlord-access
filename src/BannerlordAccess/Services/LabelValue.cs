using System.Text.RegularExpressions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// A game label joined with its value, with exactly one colon between them (round
    /// 89). The game's labels arrive in every shape: "Culture:" already ending in a colon
    /// (the encyclopedia read "Culture:: Khuzait", in 1.4.8 as well), "Total Expenses "
    /// with a trailing space, "Level : 2" with a space before the colon, and since 1.5.7
    /// whole texts in the label with an empty value ("Surgeon" in the character sheet's
    /// character section). The game's Chinese, and much of its Japanese, writes the colon
    /// as a wide sign of its own. Every join of a game label with a value goes through here.
    /// </summary>
    public static class LabelValue
    {
        private const char WideColon = '\uFF1A';

        private static readonly Regex SpaceBeforeColon = new Regex(@"\s+:", RegexOptions.Compiled);

        private static readonly Regex SpacesAfterColon = new Regex(@":\s+", RegexOptions.Compiled);

        /// <summary>"Culture:" + "Khuzait" → "Culture: Khuzait"; an empty value leaves the label alone, without its colon.</summary>
        public static string Join(string? label, string? value)
        {
            string cleanLabel = Tidy(label).TrimEnd(':').TrimEnd();
            string cleanValue = Tidy(value);
            if (cleanLabel.Length == 0)
            {
                return cleanValue;
            }

            return cleanValue.Length == 0 ? cleanLabel : $"{cleanLabel}: {cleanValue}";
        }

        /// <summary>"Level : 2" → "Level: 2": no space before a colon, one after it, ends trimmed. A wide colon becomes a plain one.</summary>
        public static string Tidy(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string tidy = SpaceBeforeColon.Replace(text!.Trim().Replace(WideColon, ':'), ":");
            return SpacesAfterColon.Replace(tidy, ": ").Trim();
        }
    }
}
