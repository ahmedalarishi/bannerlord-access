using System;
using System.Globalization;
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
        // The coin's picture inside a text of the game's, its GOLD_ICON (round 152, the owner's
        // answer): sighted players see a coin beside an amount, and the mod says the game's own
        // word for its money there, in the game's language.
        private static readonly Regex CoinIconTag = new Regex(
            "<img[^>]*src=\"[^\"]*[\\\\/]Coin@2x\"[^>]*/?>", RegexOptions.Compiled);

        /// <summary>The game's word for its money, its str_gold, read from the game's code, v1.5.7.</summary>
        private static readonly GameText CoinWord = new GameText("hYgmzZJX", "Denars");

        private static readonly Regex CamelBoundary = new Regex("(?<=[a-z0-9])(?=[A-Z])", RegexOptions.Compiled);
        // Screen readers announce em/en dashes as the word "dash", breaking speech flow;
        // a comma yields the intended pause instead.
        private static readonly Regex Dash = new Regex(@"\s*[–—]\s*", RegexOptions.Compiled);
        private static readonly Regex LineBreak = new Regex(@"\s*\n\s*", RegexOptions.Compiled);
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
            result = WithTheCoinsWord(result);
            result = RichTextTag.Replace(result, string.Empty);
            result = Dash.Replace(result, ", ");
            result = WithPeriodsAtLineBreaks(result);
            result = WhitespaceRun.Replace(result, " ");
            return result.Trim();
        }

        /// <summary>
        /// Each coin's picture as the game's word for its money, where it stands, asked of the
        /// game anew each time. Where the game's sentence says that word right after the picture,
        /// as "{AMOUNT}{GOLD_ICON} denars" does in 51 places of its code (v1.5.7), the picture
        /// adds nothing, and the word is not said twice.
        /// </summary>
        private static string WithTheCoinsWord(string text)
        {
            if (text.IndexOf("Coin@2x", StringComparison.Ordinal) < 0)
            {
                return text;
            }

            string word = Words.Say(CoinWord);
            return CoinIconTag.Replace(text, picture =>
            {
                int after = picture.Index + picture.Length;
                if (word.Length == 0 || SaysTheWord(text, after, word))
                {
                    return string.Empty;
                }

                bool spaceBefore = picture.Index > 0 && !char.IsWhiteSpace(text[picture.Index - 1]) && !IsOpening(text[picture.Index - 1]);
                bool spaceAfter = after < text.Length && (char.IsLetterOrDigit(text[after]) || IsOpening(text[after]));
                return (spaceBefore ? " " : string.Empty) + word + (spaceAfter ? " " : string.Empty);
            });
        }

        /// <summary>
        /// Whether the next word from a place, past white space and markup, is the word: the same
        /// letters but for an ending of up to two, as "denar" and "Denars", or German "Denare"
        /// and "Denar"; at least three letters, or the whole of a shorter word.
        /// </summary>
        private static bool SaysTheWord(string text, int from, string word)
        {
            int at = from;
            while (at < text.Length)
            {
                if (char.IsWhiteSpace(text[at]))
                {
                    at++;
                }
                else if (text[at] == '<' && text.IndexOf('>', at) is int close && close > at)
                {
                    at = close + 1;
                }
                else
                {
                    break;
                }
            }

            int end = at;
            while (end < text.Length && char.IsLetter(text[end]))
            {
                end++;
            }

            int stem = Math.Max(Math.Min(3, word.Length), word.Length - 2);
            return end - at >= stem && string.Compare(text, at, word, 0, stem, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private static bool IsOpening(char character) => char.GetUnicodeCategory(character) == UnicodeCategory.OpenPunctuation;

        /// <summary>
        /// Many a sentence of the game's ends where a new line begins, with no period: without
        /// one the two run together in speech (round 149, "by holding tab You can return").
        /// </summary>
        private static string WithPeriodsAtLineBreaks(string text) =>
            LineBreak.Replace(text, lineBreak =>
            {
                int next = lineBreak.Index + lineBreak.Length;
                bool isBetweenTwoLines = lineBreak.Index > 0 && next < text.Length;
                return isBetweenTwoLines && EndsASentence(text[lineBreak.Index - 1], text[next]) ? ". " : " ";
            });

        /// <summary>
        /// Whether a sentence ends between these two, the last of a line and the first of the
        /// next, with no mark of its own. A small letter goes on with the sentence. A script
        /// without capitals does not tell, and Japanese breaks lines inside sentences. Counted in
        /// the game's texts in every language, v1.5.7.
        /// </summary>
        private static bool EndsASentence(char last, char next)
        {
            bool hasNoMark = !char.IsPunctuation(last) || last == '%' || last == ')';
            return hasNoMark && !char.IsLower(next) && !HasNoCapitals(last) && !HasNoCapitals(next);
        }

        private static bool HasNoCapitals(char letter) => char.GetUnicodeCategory(letter) == UnicodeCategory.OtherLetter;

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
