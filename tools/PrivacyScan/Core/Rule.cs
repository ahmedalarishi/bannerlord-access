using System;
using System.Collections.Generic;
using System.Linq;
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
        private readonly bool _ignoreCase;
        private readonly string[] _hints;
        private readonly Regex[] _signs;
        private readonly ValueSelector _select;

        /// <param name="id">Stable name, used in the allow list and the report.</param>
        /// <param name="title">What the finding is, in plain words.</param>
        /// <param name="pattern">The regex; it sees one line.</param>
        /// <param name="hints">Words of which every finding holds one: the regex runs only on lines in which one of them stands.</param>
        /// <param name="signs">
        /// The same where the findings share no word: short regexes, and in every finding one of them
        /// matches. They are looked for in many lines at once, so they match no line end. Each begins
        /// with one certain character: .NET gets to it many times faster than to one of several.
        /// Without hints and signs the rule's own regex runs on every line, and that is dear.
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
            string[]? signs = null,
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
            _ignoreCase = ignoreCase;
            _hints = (hints ?? new string[0]).Select(hint => ignoreCase ? hint.ToLowerInvariant() : hint).ToArray();
            _signs = (signs ?? new string[0]).Select(sign => new Regex(sign, RegexOptions.CultureInvariant | RegexOptions.Compiled)).ToArray();
            _select = select ?? ((match, line) => match.Value);
            MinimumLength = Math.Max(Math.Max(1, minimumLength), _hints.Length == 0 || _signs.Length > 0 ? 1 : _hints.Min(hint => hint.Length));
        }

        public string Id { get; }

        public string Title { get; }

        public Severity Severity { get; }

        /// <summary>
        /// How long the shortest line is that can hold one of this rule's findings; a shorter
        /// line is not examined (round 115). A line must also hold one of the hints, so the
        /// shortest hint is a minimum too, unless a sign will do in its place.
        /// </summary>
        public int MinimumLength { get; }

        /// <summary>Whether the rule names neither a hint nor a sign, and has to be asked about every line.</summary>
        public bool LooksAtEveryLine => _hints.Length == 0 && _signs.Length == 0;

        /// <summary>
        /// Where in a text of many lines a hint or a sign of this rule stands. The rule can find
        /// something in a line with such a place, and in no other.
        /// </summary>
        /// <param name="lowered">
        /// The same text in small letters, for the hints that count whatever their case. A regex
        /// that ignores case compares small letters too.
        /// </param>
        public IEnumerable<int> Places(string text, string lowered)
        {
            string searched = _ignoreCase ? lowered : text;
            foreach (string hint in _hints)
            {
                for (int at = searched.IndexOf(hint, StringComparison.Ordinal); at >= 0; at = searched.IndexOf(hint, at + hint.Length, StringComparison.Ordinal))
                {
                    yield return at;
                }
            }

            foreach (Match match in _signs.SelectMany(sign => sign.Matches(text).Cast<Match>()))
            {
                yield return match.Index;
            }
        }

        /// <summary>
        /// Every finding of this rule in one line, by the rule's own regex. A line the regex cannot
        /// finish in time throws <see cref="RegexMatchTimeoutException"/>: the caller reports it,
        /// because a line that was not examined must never look like a clean one.
        /// </summary>
        public IEnumerable<RuleHit> Find(string line)
        {
            if (line.Length < MinimumLength)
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
    }
}
