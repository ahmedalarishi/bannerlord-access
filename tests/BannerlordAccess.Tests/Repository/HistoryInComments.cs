using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The comments that tell history, found by the words it is told in (round 169). A comment
    /// says what the code is and why it is so now. What was there before, when it changed and how
    /// it was found stand in the round's record. A pointer to a round is no history, as
    /// "(round 145)", and neither is one to a ruling or a measurement, as "the owner's word in
    /// round 145".
    ///
    /// A pattern, not a proof. It does not see a story in other words, such as "said aloud, the
    /// name came twice", nor one more in a comment that tells one already. And the same words can
    /// say what is so now: "a row that is no longer there". Such a find is excused by a piece of
    /// its comment, the found words among them. So the excuse goes with the comment wherever it
    /// moves, covers nothing else in it, and ends when those words change.
    /// </summary>
    internal static class HistoryInComments
    {
        private const string Round = @"(?:field )?rounds? \d+";

        /// <summary>What was there before.</summary>
        private const string WasBefore =
            @"used to|formerly|originally|no longer an?|cut from|moved (?:it |them )?here|(?-i:Before)(?=,)|as before(?! (?:a|the)\b)"
            + @"|(?:was|were) [^.;:()]*\bbefore(?=(?: this)?[.;)]|$)"
            + $@"|until then(?:(?<=\b(?:was|were|{Round})\b(?:[^.]|\.\S)*)|(?= [^.;:]*\b(?:was|were|had)\b))";

        /// <summary>When it changed: a round as a time, as what did something, and behind a word of change.</summary>
        private const string Changed =
            $@"(?:since|until|before|after|from|with|by) {Round}|(?:since|until|before|for|in) this round|{Round}'s session"
            + $@"|(?<!in ){Round} (?:had|gave|moved|saw|read|took|found|heard|made|brought|put|left)"
            + $@"|(?:moved|became|changed|mended|reworked|reshaped|renamed|dropped|removed|added|split|cut|turned|replaced)\b[^.;:()]* in {Round}";

        /// <summary>How it was found: the field, a session's log, a report, and a pointer to a round that goes on to tell.</summary>
        private const string WasFound =
            @"field[ -](?:logs?|bugs?|found|proven)|(?:from|after) the field|in the field(?= \(round)|sessions in the field"
            + @"|(?:session|owner|user)(?:'s)? (?:logs?|reports?)|log-proven|turned out"
            + @"|(?:before|was|were|had|said|repeated|left|led|lost|buried|heard|came|sounded|froze|spoke|followed|made)\b"
            + $@"(?<=\([^()]*\b{Round}[^()]*)";

        private static readonly Regex History = new Regex($@"\b(?:{WasBefore}|{Changed}|{WasFound})\b", RegexOptions.IgnoreCase);

        private static readonly Regex MarksAndLineEnds = new Regex(@"^/{2,3}|\s*\n\s*/{2,3}|/\*|\*/|\s+");

        /// <summary>One find: words of history in a comment.</summary>
        internal sealed class Find
        {
            private readonly string _comment;
            private readonly int _at;
            private readonly int _length;

            internal Find(int line, string comment, int at, int length)
            {
                Line = line;
                _comment = comment;
                _at = at;
                _length = length;
            }

            /// <summary>The line on which its comment begins.</summary>
            public int Line { get; }

            /// <summary>The found words with some of those around them.</summary>
            public string Words
            {
                get
                {
                    int begin = Math.Max(0, _at - 40);
                    return _comment.Substring(begin, Math.Min(_comment.Length, _at + _length + 40) - begin);
                }
            }

            /// <summary>Whether a piece of the comment holds the found words, whole.</summary>
            public bool IsIn(string piece)
            {
                for (int begin = _comment.IndexOf(piece, StringComparison.Ordinal); begin >= 0; begin = _comment.IndexOf(piece, begin + 1, StringComparison.Ordinal))
                {
                    if (begin <= _at && _at + _length <= begin + piece.Length)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>The words of history in the comments of a piece of code, in order.</summary>
        public static IReadOnlyList<Find> FindsIn(string code)
        {
            var finds = new List<Find>();
            foreach ((int begin, int end) in CommentsIn(code))
            {
                // In one line, so that words are found also where a line ends between them.
                string comment = MarksAndLineEnds.Replace(code.Substring(begin, end - begin), " ");
                comment = Regex.Replace(comment, " {2,}", " ").Trim();
                foreach (Match found in History.Matches(comment))
                {
                    int line = code.Substring(0, begin).Count(letter => letter == '\n') + 1;
                    finds.Add(new Find(line, comment, found.Index, found.Length));
                }
            }

            return finds;
        }

        /// <summary>Where each comment begins and ends. Comments with a line's end between them and nothing else are one.</summary>
        private static List<(int Begin, int End)> CommentsIn(string text)
        {
            var comments = new List<(int Begin, int End)>();
            foreach (Match match in EveryCatchLogsTests.CommentOrText.Matches(text))
            {
                if (!match.Groups["comment"].Success)
                {
                    continue;
                }

                int last = comments.Count - 1;
                string between = last < 0 ? string.Empty : text.Substring(comments[last].End, match.Index - comments[last].End);
                if (between.Count(letter => letter == '\n') == 1 && string.IsNullOrWhiteSpace(between))
                {
                    comments[last] = (comments[last].Begin, match.Index + match.Length);
                }
                else
                {
                    comments.Add((match.Index, match.Index + match.Length));
                }
            }

            return comments;
        }

        /// <summary>
        /// The files with more comments that tell history than the list has for them, none where
        /// it does not name them. Each problem has the lines and the words that were found.
        /// </summary>
        /// <param name="finds">What was found in each file.</param>
        /// <param name="listed">How many comments of a file tell history.</param>
        /// <param name="excuses">The pieces of a file's comments whose words of history say what is so now.</param>
        public static IEnumerable<string> MoreThanListed(
            IReadOnlyDictionary<string, IReadOnlyList<Find>> finds, IReadOnlyDictionary<string, int> listed, IReadOnlyDictionary<string, string[]> excuses)
        {
            foreach (string name in finds.Keys)
            {
                List<IGrouping<int, Find>> telling = Telling(finds, name, excuses);
                listed.TryGetValue(name, out int allowed);
                if (telling.Count > allowed)
                {
                    yield return $"{name}: {telling.Count} comments tell history, and the list has {allowed}. "
                        + string.Join(" ", telling.Select(comment => $"Line {comment.Key}: {string.Join(", ", comment.Select(find => $"\"{find.Words}\""))}."))
                        + " A comment says what the code is and why it is so now; the rest stands in the round's record. "
                        + "Where the found words say what is so now, excuse them by a piece of the comment.";
                }
            }
        }

        /// <summary>
        /// What the lists hold and the comments do not: a number that is higher than the count, and
        /// an excuse whose words stand in no comment, or in more than one place.
        /// </summary>
        /// <param name="finds">What was found in each file.</param>
        /// <param name="listed">How many comments of a file tell history.</param>
        /// <param name="excuses">The pieces of a file's comments whose words of history say what is so now.</param>
        public static IEnumerable<string> ListedInVain(
            IReadOnlyDictionary<string, IReadOnlyList<Find>> finds, IReadOnlyDictionary<string, int> listed, IReadOnlyDictionary<string, string[]> excuses)
        {
            foreach (KeyValuePair<string, int> file in listed)
            {
                int count = Telling(finds, file.Key, excuses).Count;
                if (count < file.Value)
                {
                    yield return $"{file.Key}: {count} comments tell history, and the list has {file.Value}. "
                        + (count == 0 ? "Take the file out of the list." : "Lower its number, so that the count cannot climb back.");
                }
            }

            foreach (KeyValuePair<string, string[]> file in excuses)
            {
                foreach (string piece in file.Value)
                {
                    int covered = Of(finds, file.Key).Count(find => find.IsIn(piece));
                    if (covered != 1)
                    {
                        yield return $"{file.Key}: the excuse \"{piece}\" covers {covered} finds. "
                            + (covered == 0 ? "Take it out of the list." : "One excuse is for one find: give it more of the comment's words.");
                    }
                }
            }
        }

        /// <summary>The comments of a file that tell history, by the line they begin on, each with its finds that no piece excuses.</summary>
        private static List<IGrouping<int, Find>> Telling(
            IReadOnlyDictionary<string, IReadOnlyList<Find>> finds, string name, IReadOnlyDictionary<string, string[]> excuses)
        {
            string[] pieces = excuses.TryGetValue(name, out string[]? excused) ? excused : Array.Empty<string>();
            return Of(finds, name).Where(find => !pieces.Any(find.IsIn)).GroupBy(find => find.Line).ToList();
        }

        private static IReadOnlyList<Find> Of(IReadOnlyDictionary<string, IReadOnlyList<Find>> finds, string name) =>
            finds.TryGetValue(name, out IReadOnlyList<Find>? found) ? found : Array.Empty<Find>();
    }
}
