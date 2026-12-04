using System;
using System.Collections.Generic;
using System.Linq;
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
    /// </summary>
    public sealed class TextScanner
    {
        private readonly IReadOnlyList<Rule> _rules;
        private readonly List<string> _problems = new List<string>();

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

        /// <summary>
        /// Every finding in a text, with its line. A program read as text is a million short
        /// fragments, so the lines are cut with a plain loop, a line too short for every rule
        /// is never copied out, and a line's name for a problem report is put together only
        /// when a rule gives up on it (round 115).
        /// </summary>
        public IEnumerable<TextHit> ScanText(string text, string sourceForProblems)
        {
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
                    foreach (RuleHit hit in Scan(text.Substring(start, end - start), sourceForProblems, lineNumber))
                    {
                        yield return new TextHit(hit, lineNumber);
                    }
                }

                // "\r\n" is one line break.
                start = end < text.Length - 1 && text[end] == '\r' && text[end + 1] == '\n' ? end + 2 : end + 1;
            }
        }

        public IReadOnlyList<RuleHit> ScanLine(string line, string sourceForProblems = "a line")
        {
            return line.Length < _shortest ? new RuleHit[0] : Scan(line, sourceForProblems, lineNumber: 0);
        }

        private IReadOnlyList<RuleHit> Scan(string line, string source, int lineNumber)
        {
            var hits = new List<RuleHit>();
            foreach (Rule rule in _rules)
            {
                try
                {
                    hits.AddRange(rule.Find(line));
                }
                catch (RegexMatchTimeoutException)
                {
                    string where = lineNumber > 0 ? source + ", line " + lineNumber : source;
                    _problems.Add("Rule '" + rule.Id + "' gave up on " + where
                        + " (" + line.Length + " characters); that line was not examined for it.");
                }
            }

            return hits.Count < 2 ? hits : SettleOverlaps(hits);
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
