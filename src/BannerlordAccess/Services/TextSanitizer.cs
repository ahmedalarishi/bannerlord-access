using System;
using System.Globalization;
using System.Linq;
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
        // The pictures inside a text of the game's that stand for a word. Sighted players see a
        // coin beside an amount, its GOLD_ICON (round 152), and beside influence its own picture,
        // INFLUENCE_ICON (round 158), both the owner's answers. The mod says the game's own word
        // there, in the game's language: its str_gold, and its name for influence on the map bar,
        // read from the game's code, v1.5.7. Morale has a picture on the party screen alone, its
        // MORALE_ICON, and the word is str_morale (round 164).
        private static readonly PictureOfAWord[] PicturesOfAWord =
        {
            new PictureOfAWord("Coin@2x", new GameText("hYgmzZJX", "Denars"), IsSaidRightAfter),
            new PictureOfAWord(
                "Influence@2x", new GameText("RVPidk5a", "Influence"),
                (text, picture, word) => IsSaidRightAfter(text, picture, word) || NamesItsNumberBefore(text, picture, word)),
            new PictureOfAWord("Morale@2x", new GameText("UjL7jVYF", "Morale"), IsSaidRightAfter),
        };

        private static readonly Regex CamelBoundary = new Regex("(?<=[a-z0-9])(?=[A-Z])", RegexOptions.Compiled);
        // Screen readers announce em/en dashes as the word "dash", breaking speech flow;
        // a comma yields the intended pause instead.
        private static readonly Regex Dash = new Regex(@"\s*[–—]\s*", RegexOptions.Compiled);
        private static readonly Regex LineBreak = new Regex(@"\s*\n\s*", RegexOptions.Compiled);
        private static readonly Regex WhitespaceRun = new Regex(@"\s+", RegexOptions.Compiled);
        // Some of the game's names end in a space ("Mighty Blow ", "Simple Saber "), and the mod
        // goes on behind a name with a comma, a wide one in Chinese and Japanese. Counted in the
        // game's texts in every language, v1.5.7: no language sets a space before a comma, four
        // slips in 268,352 texts. Before the other signs a space can be meant, as before a French
        // question mark or in "Numpad .", the name of a key: there it stays.
        private static readonly Regex SpaceBeforeAComma = new Regex(@"\s+(?=[,\uFF0C\u3001])", RegexOptions.Compiled);
        // A number that stands behind its sentence, in brackets or after a colon, up to the end.
        private static readonly Regex NumberBehindASentence = new Regex(@"[:\uFF1A(\uFF08]\s*[+-]?\s*\d+(?:[.,]\d+)*\s*$", RegexOptions.Compiled);
        private static readonly Regex UpToTheLastNumber = new Regex(@"^.*\d", RegexOptions.Compiled | RegexOptions.Singleline);
        private static readonly Regex Letters = new Regex(@"\p{L}+", RegexOptions.Compiled);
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
            foreach (PictureOfAWord picture in PicturesOfAWord)
            {
                result = WithTheWordOf(picture, result);
            }

            result = RichTextTag.Replace(result, string.Empty);
            result = Dash.Replace(result, ", ");
            result = WithPeriodsAtLineBreaks(result);
            result = WhitespaceRun.Replace(result, " ");
            result = SpaceBeforeAComma.Replace(result, string.Empty);
            return result.Trim();
        }

        /// <summary>
        /// Each such picture as the game's word for it, where it stands, asked of the game anew
        /// each time. Where the game's sentence says that word itself, the picture adds nothing,
        /// and the word is not said twice.
        /// </summary>
        private static string WithTheWordOf(PictureOfAWord picture, string text)
        {
            if (text.IndexOf(picture.File, StringComparison.Ordinal) < 0)
            {
                return text;
            }

            string word = Words.Say(picture.Word);
            return picture.Tag.Replace(text, found =>
            {
                if (word.Length == 0 || picture.IsSaid(text, found, word))
                {
                    return string.Empty;
                }

                int after = found.Index + found.Length;
                bool spaceBefore = found.Index > 0 && !char.IsWhiteSpace(text[found.Index - 1]) && !IsOpening(text[found.Index - 1]);
                bool spaceAfter = after < text.Length && (char.IsLetterOrDigit(text[after]) || IsOpening(text[after]));
                return (spaceBefore ? " " : string.Empty) + word + (spaceAfter ? " " : string.Empty);
            });
        }

        /// <summary>
        /// Whether the next word from a picture, past white space and markup, is the word, as
        /// "{AMOUNT}{GOLD_ICON} denars" has it in 51 places of the game's code (v1.5.7).
        /// </summary>
        private static bool IsSaidRightAfter(string text, Match picture, string word)
        {
            int at = picture.Index + picture.Length;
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

            Match next = Letters.Match(text, at);
            return next.Success && next.Index == at && IsTheWord(next.Value, word);
        }

        /// <summary>
        /// Whether the text has named the number beside a picture already, as two of the game's
        /// sentences do (v1.5.7): "Influence Gained: + 5" and "You don't have enough influence for
        /// this solution. (30)". There the number stands behind the sentence, after a colon or in
        /// brackets. Inside a sentence it needs its word, whatever came before: "Each Influential
        /// supporter provides 0.10 Influence per day", where many a language says "influential" with
        /// the whole word in it. A line is often put together from several texts of a screen: a word
        /// that another number follows names that one.
        /// </summary>
        private static bool NamesItsNumberBefore(string text, Match picture, string word)
        {
            string before = RichTextTag.Replace(text.Substring(0, picture.Index), string.Empty);
            Match number = NumberBehindASentence.Match(before);
            if (!number.Success)
            {
                return false;
            }

            // The whole word anywhere, for a script without spaces and a word made of two; or the
            // word in another ending.
            string sentence = UpToTheLastNumber.Replace(before.Substring(0, number.Index), string.Empty);
            return sentence.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0
                || Letters.Matches(sentence).Cast<Match>().Any(said => IsTheWord(said.Value, word));
        }

        /// <summary>
        /// Whether these letters are the word: the same but for an ending of up to two, as "denar"
        /// and "Denars", or German "Denare" and "Denar"; at least three letters, or the whole of a
        /// shorter word.
        /// </summary>
        private static bool IsTheWord(string letters, string word)
        {
            int stem = Math.Max(Math.Min(3, word.Length), word.Length - 2);
            return letters.Length >= stem && string.Compare(letters, 0, word, 0, stem, StringComparison.OrdinalIgnoreCase) == 0;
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

        /// <summary>A picture that the game draws inside its texts in place of a word.</summary>
        private sealed class PictureOfAWord
        {
            /// <param name="file">The end of the picture's path in the game.</param>
            /// <param name="word">The game's own word for it.</param>
            /// <param name="isSaid">Whether the text around a picture says the word itself: the text, the picture in it, the word.</param>
            internal PictureOfAWord(string file, GameText word, Func<string, Match, string, bool> isSaid)
            {
                File = file;
                Word = word;
                IsSaid = isSaid;
                Tag = new Regex("<img[^>]*src=\"[^\"]*[\\\\/]" + Regex.Escape(file) + "\"[^>]*/?>", RegexOptions.Compiled);
            }

            internal string File { get; }

            internal GameText Word { get; }

            internal Func<string, Match, string, bool> IsSaid { get; }

            internal Regex Tag { get; }
        }
    }
}
