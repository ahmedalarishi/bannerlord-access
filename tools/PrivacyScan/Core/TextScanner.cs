using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace BannerlordAccess.PrivacyScan.Core
{
    /// <summary>A finding with the line it stands on (1 is the first line).</summary>
    public sealed class TextHit
    {
        public TextHit(RuleHit hit, int line)
        {
            Hit = hit;
            Line = line;
        }

        public RuleHit Hit { get; }

        public int Line { get; }
    }

    /// <summary>
    /// Runs a set of rules over text, line by line, and settles overlaps so that one piece
    /// of text is reported once, under its most serious name.
    ///
    /// A rule sees one line and nothing around it, so what it finds in a line it finds wherever
    /// the line stands. Each line is examined once, and what was found in it is kept: in a history
    /// nearly every line of a file's version stood in the version before it (round 178).
    /// </summary>
    public sealed class TextScanner
    {
        private static readonly RuleHit[] NoHits = new RuleHit[0];

        private readonly IReadOnlyList<Rule> _rules;
        private readonly List<string> _problems = new List<string>();

        // Every line that was examined. Of these, what was found in one, and which rules gave up on one.
        private readonly HashSet<string> _examined = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, IReadOnlyList<RuleHit>> _found = new Dictionary<string, IReadOnlyList<RuleHit>>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<Rule>> _unfinished = new Dictionary<string, List<Rule>>(StringComparer.Ordinal);

        // A line shorter than this holds no finding of any rule and is passed over unread.
        private readonly int _shortest;

        public TextScanner(IEnumerable<Rule> rules)
        {
            _rules = rules.ToList();
            _shortest = _rules.Count == 0 ? int.MaxValue : _rules.Min(rule => rule.MinimumLength);
        }

        /// <summary>
        /// Lines a rule could not finish in time. They were NOT examined by that rule, so a
        /// scan with problems is never a clean scan.
        /// </summary>
        public IReadOnlyList<string> Problems => _problems;

        /// <summary>Every finding in a text, with its line.</summary>
        public IEnumerable<TextHit> ScanText(string text, string sourceForProblems)
        {
            List<(int Number, string Text)> lines = LongEnough(text);
            Examine(lines.Select(line => line.Text));
            foreach ((int number, string line) in lines)
            {
                foreach (RuleHit hit in Known(line, sourceForProblems, number))
                {
                    yield return new TextHit(hit, number);
                }
            }
        }

        public IReadOnlyList<RuleHit> ScanLine(string line, string sourceForProblems = "a line")
        {
            if (line.Length < _shortest)
            {
                return NoHits;
            }

            Examine(new[] { line });
            return Known(line, sourceForProblems, lineNumber: 0);
        }

        /// <summary>
        /// The lines of a text that are long enough for a rule, each with its number. A program read
        /// as text is a million short fragments, so the lines are cut with a plain loop, and a line
        /// too short for every rule is never copied out (round 115).
        /// </summary>
        private List<(int Number, string Text)> LongEnough(string text)
        {
            var lines = new List<(int, string)>();
            int lineNumber = 0;
            int start = 0;
            while (start <= text.Length)
            {
                int end = start;
                while (end < text.Length && text[end] != '\n' && text[end] != '\r')
                {
                    end++;
                }

                lineNumber++;
                if (end - start >= _shortest)
                {
                    lines.Add((lineNumber, text.Substring(start, end - start)));
                }

                // "\r\n" is one line break.
                start = end < text.Length - 1 && text[end] == '\r' && text[end + 1] == '\n' ? end + 2 : end + 1;
            }

            return lines;
        }

        /// <summary>
        /// Runs the rules over those of these lines that were not examined before. A rule's hints are
        /// looked for in all of them together: one that stands nowhere costs one look through the
        /// whole, and not one for each line.
        /// </summary>
        private void Examine(IEnumerable<string> lines)
        {
            List<string> fresh = lines.Where(_examined.Add).ToList();
            var starts = new List<int>(fresh.Count);
            var together = new StringBuilder();
            foreach (string line in fresh)
            {
                starts.Add(together.Length);
                together.Append(line).Append('\n');
            }

            string text = together.ToString();
            string lowered = text.ToLowerInvariant();
            var found = new Dictionary<int, List<RuleHit>>();
            foreach (Rule rule in _rules)
            {
                IEnumerable<int> asked = rule.LooksAtEveryLine
                    ? Enumerable.Range(0, fresh.Count)
                    : rule.Places(text, lowered).Select(place => LineAt(starts, place)).Distinct();
                foreach (int at in asked)
                {
                    try
                    {
                        ListAt(found, at).AddRange(rule.Find(fresh[at]));
                    }
                    catch (RegexMatchTimeoutException)
                    {
                        ListAt(_unfinished, fresh[at]).Add(rule);
                    }
                }
            }

            foreach (KeyValuePair<int, List<RuleHit>> one in found.Where(one => one.Value.Count > 0))
            {
                _found.Add(fresh[one.Key], SettleOverlaps(one.Value));
            }
        }

        /// <summary>The line that a place of the text belongs to: the last one that begins there or before.</summary>
        private static int LineAt(List<int> starts, int place)
        {
            int at = starts.BinarySearch(place);
            return at >= 0 ? at : ~at - 1;
        }

        private static List<TValue> ListAt<TKey, TValue>(Dictionary<TKey, List<TValue>> lists, TKey key)
        {
            if (!lists.TryGetValue(key, out List<TValue>? list))
            {
                list = new List<TValue>();
                lists.Add(key, list);
            }

            return list;
        }

        /// <summary>
        /// What was found in a line that was examined. Where a rule gave up on it, each of its places
        /// is a problem, and only then a place's name is put together (round 115).
        /// </summary>
        private IReadOnlyList<RuleHit> Known(string line, string source, int lineNumber)
        {
            if (_unfinished.TryGetValue(line, out List<Rule>? rules))
            {
                string where = lineNumber > 0 ? source + ", line " + lineNumber : source;
                _problems.AddRange(rules.Select(rule => "Rule '" + rule.Id + "' gave up on " + where
                    + " (" + line.Length + " characters); that line was not examined for it."));
            }

            return _found.TryGetValue(line, out IReadOnlyList<RuleHit>? hits) ? hits : NoHits;
        }

        /// <summary>
        /// Public names keep their place and swallow what lies inside them.
        /// Among the
        /// rest, where two findings overlap, the more serious stays; on a tie, the one whose
        /// rule is listed first, which is the more specific: a GitHub token is reported as
        /// one, not as "a value assigned to a name that says token".
        /// </summary>
        private static IReadOnlyList<RuleHit> SettleOverlaps(List<RuleHit> hits)
        {
            List<RuleHit> publicHits = hits.Where(h => h.Rule.Severity == Severity.Public).ToList();
            var kept = new List<RuleHit>();

            // The hits arrive rule by rule, in the order the rules were given, and this sort
            // keeps that order among equals.
            IEnumerable<RuleHit> ordered = hits
                .Where(h => h.Rule.Severity != Severity.Public)
                .OrderBy(h => (int)h.Rule.Severity);

            foreach (RuleHit hit in ordered)
            {
                if (publicHits.Any(p => p.Index <= hit.Index && hit.End <= p.End))
                {
                    continue;
                }

                if (kept.Any(k => hit.Index < k.End && k.Index < hit.End))
                {
                    continue;
                }

                kept.Add(hit);
            }

            // The same public name twice in a line is still two places.
            kept.AddRange(publicHits);
            return kept.OrderBy(h => h.Index).ToList();
        }
    }
}
