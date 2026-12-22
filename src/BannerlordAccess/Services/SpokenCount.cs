using System.Text.RegularExpressions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The game's "N / M" counts as speech: a screen reader reads the slash aloud. The
    /// deployment screen writes troop counts with str_LEFT_over_RIGHT ("17 / 17", round
    /// 70); the interaction prompt writes an item's amount or a shield's hit points after
    /// its name with str_LEFT_over_RIGHT_in_paranthesis ("Bodkin Arrows (23 / 30)", round
    /// 92). Both read "N of M"; a count in parentheses after a name becomes its own part. Where
    /// the same slash stands between things that are no such count, they read as a list.
    /// </summary>
    public static class SpokenCount
    {
        private static readonly Regex ParenthesizedCount = new Regex(
            @"\s*\(\s*(\d+)\s*/\s*(\d+)\s*\)", RegexOptions.Compiled);

        private static readonly Regex BareCount = new Regex(@"(\d+)\s*/\s*(\d+)", RegexOptions.Compiled);

        private static readonly Regex Slash = new Regex(@"\s*/\s*", RegexOptions.Compiled);

        public static string Speak(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text ?? string.Empty;
            }

            string result = ParenthesizedCount.Replace(
                text!,
                match => (match.Index == 0 ? string.Empty : ", ") + $"{match.Groups[1].Value} of {match.Groups[2].Value}");
            return BareCount.Replace(result, "$1 of $2");
        }

        /// <summary>
        /// Things that the game sets beside each other with a slash, where none is a count out of
        /// another: "12/3/15" are the battles won, lost and in all, and "Alympia / 7" is a
        /// companion with their kills (round 160, the end of a campaign: str_battles_won_lost and
        /// str_LEFT_over_RIGHT, read from the game's files, v1.5.7). They read "12, 3, 15".
        /// </summary>
        public static string AsList(string? text) => Slash.Replace(text ?? string.Empty, ", ");

        /// <summary>Whether a count is out of none at all, "0 / 0": the deployment screen writes it for a kind of troop that nobody is.</summary>
        public static bool IsOutOfNone(string? text)
        {
            Match count = BareCount.Match(text ?? string.Empty);
            return count.Success && int.TryParse(count.Groups[2].Value, out int whole) && whole == 0;
        }
    }
}
