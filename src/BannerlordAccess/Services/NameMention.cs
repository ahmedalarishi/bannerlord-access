using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Whether a text names someone: the name as a whole word, never inside a longer one
    /// (round 150). A banner of the game shows a person's portrait with their name, and its
    /// text often names them too; said aloud, the name came twice.
    /// </summary>
    public static class NameMention
    {
        public static bool IsIn(string text, string name)
        {
            if (name.Length == 0)
            {
                return false;
            }

            for (int at = text.IndexOf(name, StringComparison.Ordinal); at >= 0; at = text.IndexOf(name, at + 1, StringComparison.Ordinal))
            {
                int end = at + name.Length;
                bool startsAWord = at == 0 || !char.IsLetterOrDigit(text[at - 1]);
                bool endsAWord = end == text.Length || !char.IsLetterOrDigit(text[end]);
                if (startsAWord && endsAWord)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
