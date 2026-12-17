using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pieces of text as one spoken line, a sentence each: "Loyalty: 54. Governor: +1.5".
    /// Every piece but the last loses its own period, and a piece that ends in another
    /// mark (the game's texts often end in a colon or a question mark) keeps that mark and
    /// gets no period after it. The game's own marks in Japanese and Chinese, its full stop and
    /// its wide ones, are what the plain marks are (round 132).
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
            for (int i = 0; i < pieces.Count; i++)
            {
                string piece = i < pieces.Count - 1 ? SentenceMarks.TrimFullStops(pieces[i], ' ') : pieces[i];
                if (line.Length > 0)
                {
                    char last = line[line.Length - 1];
                    bool alreadyTerminated = SentenceMarks.IsColon(last) || last == ';' || last == ','
                        || SentenceMarks.IsExclamationMark(last) || SentenceMarks.IsQuestionMark(last);
                    line.Append(alreadyTerminated ? " " : ". ");
                }

                line.Append(piece);
            }

            return line.ToString();
        }
    }
}
