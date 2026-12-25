using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace BannerlordAccess.PrivacyScan.Git
{
    /// <summary>One branch or tag of a push: what is sent, and what the remote has under that name.</summary>
    public sealed class PushedRef
    {
        public PushedRef(string? sent, string? there)
        {
            Sent = sent;
            There = there;
        }

        /// <summary>The commit or tag that is sent; null where the branch or tag is deleted.</summary>
        public string? Sent { get; }

        /// <summary>What the remote has there now, by its own answer; null where it has nothing of that name.</summary>
        public string? There { get; }
    }

    /// <summary>
    /// A push, as git tells it to the hook that runs before it: where it goes, and every branch
    /// and tag of it.
    /// </summary>
    public sealed class Push
    {
        private static readonly Regex Id = new Regex("^(?:[0-9a-f]{40}|[0-9a-f]{64})$", RegexOptions.CultureInvariant);

        private Push(string where, string address, IReadOnlyList<PushedRef> refs)
        {
            Where = where;
            Address = address;
            Refs = refs;
        }

        /// <summary>
        /// The remote's name, for a report. Never its address: that can hold an account's name or a
        /// password, and a report is pasted and saved.
        /// </summary>
        public string Where { get; }

        /// <summary>The address that the push goes to.</summary>
        public string Address { get; }

        public IReadOnlyList<PushedRef> Refs { get; }

        /// <summary>
        /// Reads what tools/hooks/pre-push writes: the remote's name, its address, and git's own
        /// lines, each with a name and an id here and a name and an id there. Git writes the name
        /// here as it was typed, spaces and all, so a line is read from its end. An id of zeros
        /// stands for nothing.
        /// </summary>
        public static Push Parse(string text)
        {
            string[] lines = text.Split('\n');
            if (lines.Length < 2 || lines[0].Length == 0 || lines[1].Length == 0)
            {
                throw new FormatException("the file for --push does not say where the push goes.");
            }

            var refs = new List<PushedRef>();
            for (int i = 2; i < lines.Length; i++)
            {
                if (lines[i].Length > 0)
                {
                    refs.Add(ParseRef(lines[i], i + 1));
                }
            }

            // Git hands an address over twice where the push names no remote.
            return new Push(lines[0] == lines[1] ? "an address that has no name here" : lines[0], lines[1], refs);
        }

        private static PushedRef ParseRef(string line, int number)
        {
            string[] words = line.Split(' ');
            if (words.Length < 4 || !Id.IsMatch(words[words.Length - 3]) || !Id.IsMatch(words[words.Length - 1]))
            {
                throw new FormatException("line " + number + " of the file for --push is none that git writes.");
            }

            return new PushedRef(NullForZeros(words[words.Length - 3]), NullForZeros(words[words.Length - 1]));
        }

        private static string? NullForZeros(string id) => id.Trim('0').Length == 0 ? null : id;
    }
}
