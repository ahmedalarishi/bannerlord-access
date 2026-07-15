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
        // Screen readers announce em/en dashes as the word "dash", breaking speech flow;
        // a comma yields the intended pause instead.
        private static readonly Regex Dash = new Regex(@"\s*[–—]\s*", RegexOptions.Compiled);
        private static readonly Regex WhitespaceRun = new Regex(@"\s+", RegexOptions.Compiled);

        public static string Sanitize(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string result = LocalizationToken.Replace(text, string.Empty);
            result = RichTextTag.Replace(result, string.Empty);
            result = Dash.Replace(result, ", ");
            result = WhitespaceRun.Replace(result, " ");
            return result.Trim();
        }
    }
}
