using System.Text.RegularExpressions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Normalizes game text into clean speech input. All narration passes through here
    /// before reaching the speech provider.
    /// </summary>
    public static class TextSanitizer
    {
        private static readonly Regex RichTextTag = new Regex("<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex LocalizationToken = new Regex(@"\{=[^}]*\}", RegexOptions.Compiled);
        // Keycap icons (<img src="General\Keys\W" ...>) become the spoken key name — sighted
        // players see a "W" picture; stripping them would silence which key a hint means.
        private static readonly Regex KeyIconTag = new Regex(
            "<img[^>]*src=\"[^\"]*Keys[\\\\/]([^\"\\\\/]+)\"[^>]*/?>", RegexOptions.Compiled);
        private static readonly Regex CamelBoundary = new Regex("(?<=[a-z0-9])(?=[A-Z])", RegexOptions.Compiled);
        // Screen readers announce em/en dashes as the word "dash", breaking speech flow;
        // a comma yields the intended pause instead.
        private static readonly Regex Dash = new Regex(@"\s*[–—]\s*", RegexOptions.Compiled);
        private static readonly Regex WhitespaceRun = new Regex(@"\s+", RegexOptions.Compiled);
        // GameTexts.FindText's placeholder for strings TaleWorlds never wrote (many
        // troops have no encyclopedia description): a developer error message is never
        // information — drop it wherever it appears.
        private static readonly Regex MissingTextError = new Regex(
            @"\s*ERROR: Text with id \S+ doesn't exist!(\s*Variation:\s*\w+\.?)?",
            RegexOptions.Compiled);

        public static string Sanitize(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string result = MissingTextError.Replace(text, string.Empty);
            result = LocalizationToken.Replace(result, string.Empty);
            result = KeyIconTag.Replace(result, match => SpeakKeyName(match.Groups[1].Value));
            result = RichTextTag.Replace(result, string.Empty);
            result = Dash.Replace(result, ", ");
            result = WhitespaceRun.Replace(result, " ");
            return result.Trim();
        }

        private static string SpeakKeyName(string iconName)
        {
            if (iconName.Length == 1)
            {
                return iconName.ToUpperInvariant();
            }

            return CamelBoundary.Replace(iconName, " ");
        }
    }
}
