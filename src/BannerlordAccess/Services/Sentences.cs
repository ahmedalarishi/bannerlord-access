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
            var line = new StringBuilder();
            string before = string.Empty;
            for (int i = 0; i < pieces.Count; i++)
            {
                string piece = i < pieces.Count - 1 ? SentenceMarks.TrimFullStops(pieces[i], ' ') : pieces[i];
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
        /// A text that ends a line, as one sentence: its own full stops give way to one period,
        /// and a text that ends in another mark or an ellipsis keeps it ("Who are you?." was
        /// possible until round 150).
        /// </summary>
        public static string Finish(string text)
        {
            string trimmed = SentenceMarks.TrimFullStops(text, ' ');
            return trimmed.Length == 0 || EndsInAMark(trimmed) ? trimmed : trimmed + ".";
        }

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
