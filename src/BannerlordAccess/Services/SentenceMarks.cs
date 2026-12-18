using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The marks that end a sentence, as the game writes them in each of its scripts (round
    /// 132). Its Japanese and Chinese end a sentence in a full stop of their own (U+3002), and
    /// write the exclamation mark, the question mark and the colon wide (U+FF01, U+FF1F, U+FF1A).
    /// Counted in the game's language files, v1.5.7: no text of the game ends in a wide full
    /// stop or a wide semicolon, so those are not marks here. A place that takes the period
    /// off the end of a text before it goes on, or asks whether a text ends a sentence, asks
    /// here, and so treats the game's own marks as it treats the plain ones.
    /// </summary>
    public static class SentenceMarks
    {
        private const char IdeographicFullStop = '\u3002';

        private const char WideExclamationMark = '\uFF01';

        private const char WideQuestionMark = '\uFF1F';

        private const char WideColon = '\uFF1A';

        private const char HorizontalEllipsis = '\u2026';

        /// <summary>A period, or the game's own full stop in Japanese and Chinese.</summary>
        public static bool IsFullStop(char mark) => mark == '.' || mark == IdeographicFullStop;

        /// <summary>"!", plain or wide.</summary>
        public static bool IsExclamationMark(char mark) => mark == '!' || mark == WideExclamationMark;

        /// <summary>"?", plain or wide.</summary>
        public static bool IsQuestionMark(char mark) => mark == '?' || mark == WideQuestionMark;

        /// <summary>":", plain or wide.</summary>
        public static bool IsColon(char mark) => mark == ':' || mark == WideColon;

        /// <summary>A full stop, an exclamation mark or a question mark: the sentence is over.</summary>
        public static bool EndsASentence(char mark) => IsFullStop(mark) || IsExclamationMark(mark) || IsQuestionMark(mark);

        /// <summary>
        /// The text ends in an ellipsis: three periods, as the game writes "You decide to...", or the
        /// sign of its own. It leaves a sentence open and is no full stop (round 150).
        /// </summary>
        public static bool EndsInEllipsis(string text) => EllipsisEndsAt(text, text.Length);

        private static bool EllipsisEndsAt(string text, int end) =>
            (end >= 1 && text[end - 1] == HorizontalEllipsis)
            || (end >= 3 && text[end - 1] == '.' && text[end - 2] == '.' && text[end - 3] == '.');

        /// <summary>
        /// The text without the full stops at its end, nor the other marks given where they stand
        /// among them: with a space given, "No save yet. " loses its period and its space, and a
        /// Japanese sentence its own full stop. A full stop inside the text stays, and so does an
        /// ellipsis at its end (round 150).
        /// </summary>
        public static string TrimFullStops(string text, params char[] alsoTrimmed)
        {
            int end = text.Length;
            while (end > 0 && (IsFullStop(text[end - 1]) || Array.IndexOf(alsoTrimmed, text[end - 1]) >= 0))
            {
                if (EllipsisEndsAt(text, end))
                {
                    break;
                }

                end--;
            }

            return text.Substring(0, end);
        }
    }
}
