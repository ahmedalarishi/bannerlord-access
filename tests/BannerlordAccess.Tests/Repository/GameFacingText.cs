using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The texts that a piece of code writes and that a player could hear (round 115). Each is
    /// looked at with the calls it stands in, on however many lines. Left out is what nobody hears:
    /// a comment; a text in a call of the log or in an exception; the label right behind the log,
    /// where the log is handed on; and what stands between square brackets, an attribute's text or
    /// a key. A call of the log is one in the code: "in this dialog." is a text, and _dialog.Ask is
    /// another call.
    ///
    /// Two guards search with it. One counts the sentences in the code that needs the running game,
    /// the other holds that the engine writes no text of its own (round 169). A search of a pattern,
    /// not a proof: where a text goes that is kept or handed on, it does not know.
    /// </summary>
    internal static class GameFacingText
    {
        /// <summary>A capital letter at the beginning and two words at least, with a space between them: a dotted name of a type is none.</summary>
        private static readonly Regex Sentence = new Regex(@"^\s*[A-Z][A-Za-z']*(?:[,.;:!?]*\s+[A-Za-z][A-Za-z']*)+");

        /// <summary>A place for a value in a text that is filled later, and the game's own mark in front of a text.</summary>
        private static readonly Regex Hole = new Regex(@"\{[^{}]*\}");

        // How the code in front of a parenthesis, or of a text, ends.
        private static readonly Regex Speaks = EndsWith(@"\b(?:Announce|Say|Speak)[A-Za-z]*");
        private static readonly Regex Logs = EndsWith(@"\b(?:_log|log|Log|_once)\??\.(?:Error|Warn|Info|Debug)(?:Once)?");
        private static readonly Regex MakesAnException = EndsWith(@"\bnew\s+[\w.]*Exception");
        private static readonly Regex HandsOnTheLog = EndsWith(@"\b_?log\s*,");

        private static Regex EndsWith(string code) => new Regex("(?:" + code + @")\s*\z", RegexOptions.RightToLeft);

        /// <summary>The texts that read like a sentence, each as it is written.</summary>
        public static IReadOnlyList<string> SentencesIn(string code) =>
            TextsIn(code).Where(text => Sentence.IsMatch(text.Words)).Select(text => text.Written).ToList();

        /// <summary>
        /// Every text with a letter outside its holes: the line it begins on, how it is written, its
        /// words without the holes, and whether it stands in a call that speaks.
        /// </summary>
        public static IReadOnlyList<(int Line, string Written, string Words, bool IsSpoken)> TextsIn(string code)
        {
            var reader = new Reader(code);
            var found = new List<(int Line, string Written, string Words, bool IsSpoken)>();
            foreach ((int place, string written, string all) in reader.Texts.OrderBy(text => text.Place))
            {
                string words = Hole.Replace(all, string.Empty);
                if (words.Any(char.IsLetter) && IsSpoken(reader.Code, place) is bool isSpoken)
                {
                    found.Add((code.Substring(0, place).Count(sign => sign == '\n') + 1, written, words, isSpoken));
                }
            }

            return found;
        }

        /// <summary>
        /// Whether as many brackets close in a piece of code as open in it, with its texts and its
        /// comments taken out. Where the search lost its way in a file, they do not.
        /// </summary>
        public static bool EveryBracketCloses(string code)
        {
            string bare = new Reader(code).Code;
            return new[] { "()", "[]", "{}" }.All(pair => bare.Count(sign => sign == pair[0]) == bare.Count(sign => sign == pair[1]));
        }

        /// <summary>
        /// What the brackets around a text say of it, from the innermost outward: whether a call
        /// speaks it, and null where nobody hears it.
        /// </summary>
        private static bool? IsSpoken(string code, int place)
        {
            bool isALabel = HandsOnTheLog.Match(code, 0, place).Success;
            foreach (int bracket in OpenAround(code, place))
            {
                if (code[bracket] == '[')
                {
                    return null;
                }

                if (Speaks.Match(code, 0, bracket).Success)
                {
                    return true;
                }

                if (isALabel || Logs.Match(code, 0, bracket).Success || MakesAnException.Match(code, 0, bracket).Success)
                {
                    return null;
                }
            }

            return isALabel ? (bool?)null : false;
        }

        /// <summary>The brackets that are open at a place, round and square, the innermost first.</summary>
        private static IEnumerable<int> OpenAround(string code, int place)
        {
            int closed = 0;
            for (int at = place - 1; at >= 0; at--)
            {
                if (code[at] == ')' || code[at] == ']')
                {
                    closed++;
                }
                else if (code[at] == '(' || code[at] == '[')
                {
                    if (closed == 0)
                    {
                        yield return at;
                    }
                    else
                    {
                        closed--;
                    }
                }
            }
        }

        /// <summary>
        /// Reads a piece of code for its texts. What is code keeps its place in Code. A comment, a letter
        /// between quotes and the words of a text leave blanks there. In a text with a dollar sign, what
        /// stands in a hole is code again, and a text in it is one of its own.
        /// </summary>
        private sealed class Reader
        {
            // The words of a text with holes, up to its end or to the next hole. With an @ in front of
            // the text a backslash is a sign like any other, and a quote is written twice.
            private static readonly Regex Words = new Regex(@"\G(?:\\.|\{\{|\}\}|[^""\\{}\n])*");
            private static readonly Regex WordsBehindAnAt = new Regex(@"\G(?:""""|\{\{|\}\}|[^""{}])*");

            // One sign that is written with more: the letter in \n is none of the text's, and \u00e9 is one.
            private static readonly Regex Escape = new Regex(@"\\(?:[ux](?<number>[0-9A-Fa-f]{1,4})|U[0-9A-Fa-f]{8}|.)|\{\{|\}\}");
            private static readonly Regex EscapeBehindAnAt = new Regex(@"""""|\{\{|\}\}");

            private readonly string _all;
            private readonly char[] _code;
            private int _at;

            public Reader(string all)
            {
                _all = all;
                _code = new string(' ', all.Length).ToCharArray();
                ReadCode(isInAHole: false);
                Code = new string(_code);
            }

            public string Code { get; }

            /// <summary>
            /// Where each text begins, how it is written, and its words. In the words a letter that is
            /// written by its number is one, and a doubled backslash is one backslash, so that a path does
            /// not read like a sentence. Any other escape is a blank, and a hole that code fills is nothing.
            /// </summary>
            public List<(int Place, string Written, string Words)> Texts { get; } = new List<(int Place, string Written, string Words)>();

            /// <summary>Up to the end, or in a hole up to the brace that closes it.</summary>
            private void ReadCode(bool isInAHole)
            {
                int open = 0;
                while (_at < _all.Length)
                {
                    Match next = EveryCatchLogsTests.CommentOrText.Match(_all, _at);
                    for (int end = next.Success ? next.Index : _all.Length; _at < end; _at++)
                    {
                        open += _all[_at] == '{' ? 1 : _all[_at] == '}' ? -1 : 0;
                        if (isInAHole && open < 0)
                        {
                            return;
                        }

                        _code[_at] = _all[_at];
                    }

                    if (next.Success)
                    {
                        ReadOver(next);
                    }
                }
            }

            /// <summary>Over a comment, a letter between quotes, or a text.</summary>
            private void ReadOver(Match next)
            {
                string opening = next.Value.Substring(0, next.Value.IndexOf('"') + 1);
                if (next.Groups["comment"].Success || next.Value[0] == '\'')
                {
                    _at += next.Length;
                }
                else if (opening.Contains("$"))
                {
                    ReadTextWithHoles(next.Index, opening);
                }
                else
                {
                    _at += next.Length;
                    string words = next.Value.Substring(opening.Length, next.Length - opening.Length - 1);
                    Texts.Add((next.Index, next.Value, WithoutEscapes(words, opening)));
                }
            }

            private void ReadTextWithHoles(int begin, string opening)
            {
                Regex piece = opening.Contains("@") ? WordsBehindAnAt : Words;
                var words = new StringBuilder();
                _at = begin + opening.Length;
                for (bool goesOn = true; goesOn && _at < _all.Length;)
                {
                    Match read = piece.Match(_all, _at);
                    words.Append(WithoutEscapes(read.Value, opening));
                    _at += read.Length;
                    goesOn = _at < _all.Length && _all[_at] == '{';
                    _at++; // the quote that ends the text, or the brace that opens a hole
                    if (goesOn)
                    {
                        ReadCode(isInAHole: true);
                        _at++;
                    }
                }

                Texts.Add((begin, _all.Substring(begin, Math.Min(_at, _all.Length) - begin), words.ToString()));
            }

            private static string WithoutEscapes(string words, string opening) => (opening.Contains("@") ? EscapeBehindAnAt : Escape).Replace(
                words,
                escape => escape.Groups["number"].Success ? ((char)Convert.ToInt32(escape.Groups["number"].Value, 16)).ToString()
                    : escape.Value == @"\\" ? @"\"
                    : " ");
        }
    }
}
