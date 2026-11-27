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

        public TextScanner(IEnumerable<Rule> rules)
        {
            _rules = rules.ToList();
        }

        /// <summary>
        /// Lines a rule could not finish in time. They were NOT examined by that rule, so a
        /// scan with problems is never a clean scan.
        /// </summary>
        public IReadOnlyList<string> Problems => _problems;

        public IEnumerable<TextHit> ScanText(string text, string sourceForProblems)
        {
            int lineNumber = 0;
            int start = 0;
            while (start <= text.Length)
            {
                int end = text.IndexOfAny(new[] { '\n', '\r' }, start);
                if (end < 0)
                {
                    end = text.Length;
                }

                lineNumber++;
                if (end > start)
                {
                    string line = text.Substring(start, end - start);
                    foreach (RuleHit hit in ScanLine(line, sourceForProblems + ", line " + lineNumber))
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
            var hits = new List<RuleHit>();
            foreach (Rule rule in _rules)
            {
                try
                {
                    hits.AddRange(rule.Find(line));
                }
                catch (RegexMatchTimeoutException)
                {
                    _problems.Add("Rule '" + rule.Id + "' gave up on " + sourceForProblems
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
