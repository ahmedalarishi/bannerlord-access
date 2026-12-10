using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The texts in a piece of code that read like a sentence (round 115): a string, plain or
    /// with holes for values, that begins with a capital letter and has two words
    /// at least, with a space between them: a dotted name of a type is none. Log calls, also
    /// those that check the log for null first and those through a class's own memory of the
    /// lines it wrote once,
    /// exceptions and comments are left out: they are not what a player hears. A count of a
    /// pattern, not a proof: the rest of a log call that goes on to the next line is counted too.
    /// </summary>
    internal static class GameFacingText
    {
        private static readonly Regex Literal = new Regex(@"\$?""((?:[^""\\]|\\.)*)""");
        private static readonly Regex Hole = new Regex(@"\{[^{}]*\}");
        private static readonly Regex Sentence = new Regex(@"^\s*[A-Z][A-Za-z']*(?:[,.;:!?]*\s+[A-Za-z][A-Za-z']*)+");

        private static readonly string[] NotSpoken =
        {
            "Log.", "_log.", "log.", "Log?.", "log?.", "_once.", "LogOnce(", "WarnOnce(", "throw new", "nameof(", "Exception(",
        };

        public static IReadOnlyList<string> SentencesIn(string code)
        {
            var found = new List<string>();
            foreach (string line in code.Replace("\r\n", "\n").Split('\n'))
            {
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith("[", StringComparison.Ordinal)
                    || NotSpoken.Any(mark => line.IndexOf(mark, StringComparison.Ordinal) >= 0))
                {
                    continue;
                }

                foreach (Match match in Literal.Matches(line))
                {
                    string text = Hole.Replace(match.Groups[1].Value, string.Empty);
                    if (Sentence.IsMatch(text))
                    {
                        found.Add(match.Value);
                    }
                }
            }

            return found;
        }
    }
}
