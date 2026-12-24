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
    /// The engine's files are searched with it as well, and there none may be found (round 169).
    /// </summary>
    internal static class GameFacingText
    {
        private static readonly Regex Literal = new Regex(@"\$?""((?:[^""\\]|\\.)*)""");
        private static readonly Regex Hole = new Regex(@"\{[^{}]*\}");
        private static readonly Regex Sentence = new Regex(@"^\s*[A-Z][A-Za-z']*(?:[,.;:!?]*\s+[A-Za-z][A-Za-z']*)+");

        private static readonly Regex Speaks = new Regex(@"\b(?:Announce|Say|Speak)[A-Za-z]*\s*\(");
        private static readonly Regex BehindTheLog = new Regex(@"\b_?log\s*,\s*$");

        private static readonly string[] NotSpoken =
        {
            "Log.", "_log.", "log.", "Log?.", "log?.", "_once.", "LogOnce(", "WarnOnce(", "throw new", "nameof(", "Exception(",
        };

        public static IReadOnlyList<string> SentencesIn(string code) =>
            TextsIn(code, (line, text) => Sentence.IsMatch(WithoutHoles(text)));

        /// <summary>
        /// The texts on a line with a call that speaks, a single word too (round 169): each that
        /// has a letter outside its holes. The text right behind the log, where the log is handed
        /// on, is the label of a line for the log, and is left out.
        /// </summary>
        public static IReadOnlyList<string> HandedToSpeech(string code) =>
            TextsIn(code, (line, text) => Speaks.IsMatch(line)
                && WithoutHoles(text).Any(char.IsLetter)
                && !BehindTheLog.IsMatch(line.Substring(0, text.Index)));

        private static string WithoutHoles(Match text) => Hole.Replace(text.Groups[1].Value, string.Empty);

        /// <summary>The texts on the lines that are neither the log's nor a comment, each that the rule takes.</summary>
        private static IReadOnlyList<string> TextsIn(string code, Func<string, Match, bool> takes)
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

                found.AddRange(Literal.Matches(line).Cast<Match>().Where(text => takes(line, text)).Select(text => text.Value));
            }

            return found;
        }
    }
}
