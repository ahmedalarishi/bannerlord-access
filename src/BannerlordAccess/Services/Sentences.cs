using System;
using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pieces of text as one spoken line, a sentence each: "Loyalty: 54. Governor: +1.5".
    /// Every piece but the last loses its own period, and a piece that ends in another
    /// mark (the game's texts often end in a colon or a question mark) keeps that mark and
    /// gets no period after it. The game's own marks in Japanese and Chinese, its full stop and
    /// its wide ones, are what the plain marks are (round 132). An ellipsis stays, and no
    /// period follows it (round 150).
    /// </summary>
    public static class Sentences
    {
        /// <summary>
        /// A text and what goes on behind it after a comma, such as ", selected". The text's own
        /// period goes then: "your way with people., selected" was heard (round 149).
        /// </summary>
        public static string GoOn(string text, string rest) =>
            rest.Length == 0 ? text : SentenceMarks.TrimFullStops(text, ' ') + rest;

        public static string Join(IReadOnlyList<string> pieces)
        {
            int last = pieces.Count - 1;
            while (last >= 0 && IsBlank(pieces[last]))
            {
                last--;
            }

            var line = new StringBuilder();
            string before = string.Empty;
            for (int i = 0; i <= last; i++)
            {
                if (IsBlank(pieces[i]))
                {
                    continue;
                }

                string piece = i < last ? SentenceMarks.TrimFullStops(pieces[i], ' ') : pieces[i];
                if (line.Length > 0)
                {
                    line.Append(EndsInAMark(before) ? " " : ". ");
                }

                line.Append(piece);
                before = piece;
            }

            return line.ToString();
        }

        /// <summary>
        /// What the game writes in lines, as one line with a sentence for each (round 159). An empty
        /// line says nothing, and the sign before a list's entry goes.
        /// </summary>
        public static string OfLines(string? text)
        {
            var lines = new List<string>();
            foreach (string line in (text ?? string.Empty).Split('\n'))
            {
                lines.Add(WithoutTheListsSign(line.Trim()));
            }

            return Join(lines);
        }

        /// <summary>
        /// An entry of a list without the sign that the game sets before it for the eye: a dash
        /// ("- Ira"), or a bullet, which a screen reader says as a word (round 164). "-3" keeps
        /// its sign.
        /// </summary>
        internal static string WithoutTheListsSign(string entry) =>
            entry.StartsWith("- ", StringComparison.Ordinal) || entry.StartsWith(Bullet, StringComparison.Ordinal)
                ? entry.Substring(1).TrimStart()
                : entry;

        private const string Bullet = "\u2022";

        /// <summary>
        /// A text that ends a line, as one sentence: its own full stops give way to one period,
        /// and a text that ends in another mark or an ellipsis keeps it ("Who are you?." was
        /// possible until round 150).
        /// </summary>
        public static string Finish(string text)
        {
            string trimmed = SentenceMarks.TrimFullStops(text, ' ');
            return trimmed.Length == 0 || EndsInAMark(trimmed) ? trimmed : trimmed + ".";
        }

        /// <summary>
        /// Whether a text has a word or a number in it. A part without a letter or a digit, such
        /// as a lone space or a period, says nothing: an introduction that waits for a screen's
        /// text does not take it for that text (round 150).
        /// </summary>
        public static bool SaysSomething(string text)
        {
            foreach (char sign in text)
            {
                if (char.IsLetterOrDigit(sign))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A piece of spaces and full stops only: it adds nothing to a line, not even a mark between two pieces (round 150).</summary>
        private static bool IsBlank(string piece) => SentenceMarks.TrimFullStops(piece.Trim(), ' ').Length == 0;

        /// <summary>The piece ends in a mark of its own that a period must not follow.</summary>
        private static bool EndsInAMark(string piece)
        {
            if (piece.Length == 0)
            {
                return false;
            }

            char last = piece[piece.Length - 1];
            return SentenceMarks.IsColon(last) || last == ';' || last == ','
                || SentenceMarks.IsExclamationMark(last) || SentenceMarks.IsQuestionMark(last)
                || SentenceMarks.EndsInEllipsis(piece);
        }
    }
}
