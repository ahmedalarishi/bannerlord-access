using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Pieces of text as one spoken line, a sentence each: "Loyalty: 54. Governor: +1.5".
    /// Every piece but the last loses its own period, and a piece that ends in another
    /// mark (the game's texts often end in a colon or a question mark) keeps that mark and
    /// gets no period after it.
    /// </summary>
    public static class Sentences
    {
        public static string Join(IReadOnlyList<string> pieces)
        {
            var line = new StringBuilder();
            for (int i = 0; i < pieces.Count; i++)
            {
                string piece = i < pieces.Count - 1 ? pieces[i].TrimEnd('.', ' ') : pieces[i];
                if (line.Length > 0)
                {
                    char last = line[line.Length - 1];
                    bool alreadyTerminated = last == ':' || last == ';' || last == ',' || last == '!' || last == '?';
                    line.Append(alreadyTerminated ? " " : ". ");
                }

                line.Append(piece);
            }

            return line.ToString();
        }
    }
}
