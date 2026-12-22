namespace BannerlordAccess.Services
{
    /// <summary>
    /// A value the game withholds, an unmet hero's age or how many are in a town far away. The game
    /// writes question marks there (str_missing_info_indicator, "???", read from its texts, v1.5.7),
    /// for which many screen readers say nothing. Those for a party's number tell more, its size:
    /// <see cref="TroopNumbers"/>.
    /// </summary>
    internal static class MaskedValue
    {
        /// <summary>"unknown" for a value of nothing but question marks; every other text as it is.</summary>
        internal static string InWords(string value)
        {
            string marks = value.Trim();
            return marks.Length > 0 && marks.Trim('?').Length == 0 ? "unknown" : value;
        }
    }
}
