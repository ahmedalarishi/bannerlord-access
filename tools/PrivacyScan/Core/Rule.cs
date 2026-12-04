using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BannerlordAccess.PrivacyScan.Core
{
    /// <summary>How much a finding matters, most serious first.</summary>
    public enum Severity
    {
        /// <summary>A credential: a token, a key, a password.</summary>
        Secret = 0,

        /// <summary>One of this machine's own names: the account, the computer, a private term.</summary>
        Identity = 1,

        /// <summary>Personal data of anyone: an account folder, an e-mail address, an account number.</summary>
        Personal = 2,

        /// <summary>Worth a look: a folder that only exists on one machine, an address.</summary>
        Review = 3,

        /// <summary>Public by design (the repository's own address); counted, never a failure.</summary>
        Public = 4,
    }

    /// <summary>One match of a rule in a line: what was found and where in the line.</summary>
    public sealed class RuleHit
    {
        public RuleHit(Rule rule, string value, int index, int length)
        {
            Rule = rule;
            Value = value;
            Index = index;
            Length = length;
        }

        public Rule Rule { get; }

        /// <summary>The finding in its canonical form: what gets counted, fingerprinted and shown.</summary>
        public string Value { get; }

        public int Index { get; }

        public int Length { get; }

        public int End => Index + Length;
    }

    /// <summary>
    /// Turns a regex match into the finding's canonical value, or null when the match is a
    /// known harmless shape (a placeholder, a generic account name, a version number).
    /// </summary>
    public delegate string? ValueSelector(Match match, string line);

    /// <summary>
    /// One kind of private thing: a pattern, the words that name it, and how much it matters.
    /// Rules look at one line at a time, so a line that was scanned once never needs its
    /// neighbours.
    /// </summary>
    public sealed class Rule
    {
        /// <summary>A single line is never allowed to hold a rule longer than this.</summary>
        private static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(3);

        private readonly Regex _regex;
        private readonly string[] _hints;
        private readonly StringComparison _hintComparison;
        private readonly ValueSelector _select;

        /// <param name="id">Stable name, used in the allow list and the report.</param>
        /// <param name="title">What the finding is, in plain words.</param>
        /// <param name="pattern">The regex; it sees one line.</param>
        /// <param name="hints">
        /// Cheap pre-check: the regex runs only on lines holding at least one of these.
        /// Null runs it on every line.
        /// </param>
        /// <param name="select">Canonical value or null to drop the match; default is the whole match.</param>
        /// <param name="matchTimeout">How long one line may hold this rule; the default suits every real rule.</param>
        /// <param name="minimumLength">How long the shortest line is that can hold one of this rule's findings.</param>
        public Rule(
            string id,
            string title,
            Severity severity,
            string pattern,
            bool ignoreCase = false,
            string[]? hints = null,
            ValueSelector? select = null,
            TimeSpan? matchTimeout = null,
            int minimumLength = 1)
        {
            Id = id;
            Title = title;
            Severity = severity;
            RegexOptions options = RegexOptions.CultureInvariant | RegexOptions.Compiled;
            if (ignoreCase)
            {
                options |= RegexOptions.IgnoreCase;
            }

            _regex = new Regex(pattern, options, matchTimeout ?? MatchTimeout);
            _hints = hints ?? new string[0];
            _hintComparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            _select = select ?? ((match, line) => match.Value);

            int shortestHint = int.MaxValue;
            foreach (string hint in _hints)
            {
                shortestHint = Math.Min(shortestHint, hint.Length);
            }

            MinimumLength = Math.Max(Math.Max(1, minimumLength), _hints.Length == 0 ? 1 : shortestHint);
        }

        public string Id { get; }

        public string Title { get; }

        public Severity Severity { get; }

        /// <summary>
        /// How long the shortest line is that can hold one of this rule's findings; a shorter
        /// line is not examined (round 115). A line must also hold one of the hints, so the
        /// shortest hint is a minimum too.
        /// </summary>
        public int MinimumLength { get; }

        /// <summary>
        /// Every finding of this rule in one line. A line the regex cannot finish in time
        /// throws <see cref="RegexMatchTimeoutException"/>: the caller reports it, because a
        /// line that was not examined must never look like a clean one.
        /// </summary>
        public IEnumerable<RuleHit> Find(string line)
        {
            if (line.Length < MinimumLength || !MayMatch(line))
            {
                yield break;
            }

            foreach (Match match in _regex.Matches(line))
            {
                string? value = _select(match, line);
                if (!string.IsNullOrEmpty(value))
                {
                    yield return new RuleHit(this, value!, match.Index, match.Length);
                }
            }
        }

        private bool MayMatch(string line)
        {
            if (_hints.Length == 0)
            {
                return true;
            }

            foreach (string hint in _hints)
            {
                if (line.IndexOf(hint, _hintComparison) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
