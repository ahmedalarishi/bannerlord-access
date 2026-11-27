using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace BannerlordAccess.PrivacyScan.Core
{
    /// <summary>
    /// A finding's short name: the first twelve hex digits of the SHA-256 of its rule and
    /// value. The allow list and the report refer to findings by it, so neither has to
    /// spell a private value out.
    /// </summary>
    public static class Fingerprint
    {
        public static string Of(string ruleId, string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ruleId + "\n" + value));
                var text = new StringBuilder(12);
                for (int i = 0; i < 6; i++)
                {
                    text.Append(hash[i].ToString("x2"));
                }

                return text.ToString();
            }
        }
    }

    /// <summary>
    /// The findings someone looked at and accepted, each with the reason. A line reads
    ///
    ///     rule-id   value:FINGERPRINT   why this is fine
    ///     rule-id   path:GLOB           why this is fine
    ///
    /// "*" as the rule covers every rule. A value entry accepts that one value wherever it
    /// stands, in the files and in the history. A path entry accepts the rule's findings in
    /// the files the glob names ("**" crosses folders, "*" stays inside one). The reason is
    /// required: an entry nobody can explain is not an acceptance.
    /// </summary>
    public sealed class AllowList
    {
        private readonly List<Entry> _entries;

        private AllowList(List<Entry> entries)
        {
            _entries = entries;
        }

        public static AllowList Empty { get; } = new AllowList(new List<Entry>());

        public int Count => _entries.Count;

        /// <exception cref="FormatException">A line that is not an entry and not a comment.</exception>
        public static AllowList Parse(string text)
        {
            var entries = new List<Entry>();
            int number = 0;
            foreach (string raw in text.Split('\n'))
            {
                number++;
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                string[] parts = line.Split(new[] { ' ', '\t' }, 3, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 3 || parts[2].Trim().Length == 0)
                {
                    throw new FormatException("Allow list line " + number + " needs a rule, a target and a reason: " + line);
                }

                string target = parts[1];
                if (target.StartsWith("value:", StringComparison.Ordinal) && target.Length > 6)
                {
                    entries.Add(new Entry(number, parts[0], target.Substring(6).ToLowerInvariant(), null, parts[2].Trim()));
                }
                else if (target.StartsWith("path:", StringComparison.Ordinal) && target.Length > 5)
                {
                    entries.Add(new Entry(number, parts[0], null, GlobToRegex(target.Substring(5)), parts[2].Trim()));
                }
                else
                {
                    throw new FormatException("Allow list line " + number + ": the target must be value:FINGERPRINT or path:GLOB, not " + target);
                }
            }

            return new AllowList(entries);
        }

        /// <summary>The reason this finding at this place was accepted, or null when it was not.</summary>
        public string? ReasonFor(string ruleId, string fingerprint, string path)
        {
            string normalized = path.Replace('\\', '/');
            foreach (Entry entry in _entries)
            {
                if (entry.Rule != "*" && !string.Equals(entry.Rule, ruleId, StringComparison.Ordinal))
                {
                    continue;
                }

                bool matches = entry.Fingerprint != null
                    ? entry.Fingerprint == fingerprint
                    : entry.Path!.IsMatch(normalized);
                if (matches)
                {
                    entry.Used = true;
                    return entry.Reason;
                }
            }

            return null;
        }

        /// <summary>Entries that accepted nothing in the last scan: candidates for removal.</summary>
        public IReadOnlyList<string> UnusedEntries()
        {
            return _entries.Where(e => !e.Used).Select(e => "line " + e.Line + " (" + e.Rule + ")").ToList();
        }

        private static Regex GlobToRegex(string glob)
        {
            var pattern = new StringBuilder("^");
            string normalized = glob.Replace('\\', '/');
            for (int i = 0; i < normalized.Length; i++)
            {
                char c = normalized[i];
                if (c == '*')
                {
                    bool twice = i + 1 < normalized.Length && normalized[i + 1] == '*';
                    if (twice)
                    {
                        i++;
                        // "**/" also matches no folder at all, so "a/**/b" covers "a/b".
                        if (i + 1 < normalized.Length && normalized[i + 1] == '/')
                        {
                            i++;
                            pattern.Append("(?:.*/)?");
                        }
                        else
                        {
                            pattern.Append(".*");
                        }
                    }
                    else
                    {
                        pattern.Append("[^/]*");
                    }
                }
                else if (c == '?')
                {
                    pattern.Append("[^/]");
                }
                else
                {
                    pattern.Append(Regex.Escape(c.ToString()));
                }
            }

            pattern.Append('$');
            return new Regex(pattern.ToString(), RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        }

        private sealed class Entry
        {
            public Entry(int line, string rule, string? fingerprint, Regex? path, string reason)
            {
                Line = line;
                Rule = rule;
                Fingerprint = fingerprint;
                Path = path;
                Reason = reason;
            }

            public int Line { get; }

            public string Rule { get; }

            public string? Fingerprint { get; }

            public Regex? Path { get; }

            public string Reason { get; }

            public bool Used { get; set; }
        }
    }
}
