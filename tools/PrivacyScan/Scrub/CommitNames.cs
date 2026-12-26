using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;

namespace BannerlordAccess.PrivacyScan.Scrub
{
    /// <summary>
    /// The names of commits in texts, carried over from the old history to the rewritten one. A
    /// rewrite gives every commit a new id, and a record that names a commit by its old one would
    /// name nothing. A name is a word of 7 to 40 small hex digits that stands by itself and begins
    /// the id of exactly one commit. As many digits of that commit's new id take its place.
    /// </summary>
    public sealed class CommitNames
    {
        private const int Shortest = 7;
        private const int Longest = 40;

        private readonly List<string> _oldIds;
        private readonly Dictionary<string, string> _newIds = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _newNames = new HashSet<string>(StringComparer.Ordinal);

        /// <param name="oldIds">Every commit of the old history: a word that begins two ids names neither.</param>
        public CommitNames(IEnumerable<string> oldIds)
        {
            _oldIds = oldIds.ToList();
            _oldIds.Sort(StringComparer.Ordinal);
        }

        /// <summary>How many names were carried over so far, each time that one was met.</summary>
        public int Carried { get; private set; }

        public void Add(string oldId, string newId) => _newIds.Add(oldId, newId);

        /// <summary>The commit's new id; null as long as it has none.</summary>
        public string? NewIdOf(string oldId) => _newIds.TryGetValue(oldId, out string? newId) ? newId : null;

        /// <summary>The names now in the texts that fit more than one of the new ids, for a reader to stumble over.</summary>
        public IEnumerable<string> OfSeveral()
        {
            return _newNames.Where(name => _newIds.Values.Count(id => id.StartsWith(name, StringComparison.Ordinal)) > 1);
        }

        /// <summary>The text with every name of a commit carried over; the very same array where it names none.</summary>
        /// <exception cref="GitException">It names a commit that has no new id yet.</exception>
        public byte[] Carry(byte[] content)
        {
            byte[] result = content;
            int start = 0;
            while (start < content.Length)
            {
                int end = start;
                bool hex = true;
                while (end < content.Length && IsLetterOrDigit(content[end]))
                {
                    hex &= IsHexDigit(content[end]);
                    end++;
                }

                int length = end - start;
                if (hex && length >= Shortest && length <= Longest)
                {
                    string word = Encoding.ASCII.GetString(content, start, length);
                    string name = NewName(word);
                    if (name != word)
                    {
                        result = ReferenceEquals(result, content) ? (byte[])content.Clone() : result;
                        Encoding.ASCII.GetBytes(name, 0, length, result, start);
                        Carried++;
                    }
                }

                start = end + 1;
            }

            return result;
        }

        private string NewName(string word)
        {
            int at = _oldIds.BinarySearch(word, StringComparer.Ordinal);
            at = at < 0 ? ~at : at;
            if (!Begins(word, at) || Begins(word, at + 1))
            {
                return word;
            }

            string newId = NewIdOf(_oldIds[at])
                ?? throw new GitException("A text names commit " + word + ", and that commit comes after it. Its new id is not known when the text is"
                    + " written. A pair of the plan can take the name out of the text.");
            string name = newId.Substring(0, word.Length);
            _newNames.Add(name);
            return name;
        }

        /// <summary>The ids are sorted, so that those which a word begins stand side by side.</summary>
        private bool Begins(string word, int at) => at < _oldIds.Count && _oldIds[at].StartsWith(word, StringComparison.Ordinal);

        private static bool IsHexDigit(byte b) => (b >= '0' && b <= '9') || (b >= 'a' && b <= 'f');

        private static bool IsLetterOrDigit(byte b) => (b >= '0' && b <= '9') || (b >= 'a' && b <= 'z') || (b >= 'A' && b <= 'Z');
    }
}
