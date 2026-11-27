using System;
using System.Collections.Generic;
using System.Text;

namespace BannerlordAccess.PrivacyScan.Scrub
{
    /// <summary>
    /// What a scrub takes out: texts to replace, in order, and files to drop altogether.
    /// The plan is a text file that names private things, so it lives where git cannot
    /// commit it (.git\info\privacy-scrub.txt), like the private terms. It reads
    ///
    ///     # a comment
    ///     find: the text as it stands
    ///     with: the text to put there
    ///     remove: path/of/a/file
    ///
    /// Everything after the first space of a line is taken as it is, to the end of the
    /// line. Replacements are plain text, never patterns: what is replaced is exactly what
    /// is written, which is what makes the result checkable. They are applied to bytes
    /// (the text as UTF-8), so a file is changed where it matches and nowhere else: no
    /// line ending, mark or stray byte is touched.
    /// </summary>
    public sealed class ScrubPlan
    {
        private readonly List<Replacement> _replacements;
        private readonly List<string> _removedPaths;

        private ScrubPlan(List<Replacement> replacements, List<string> removedPaths)
        {
            _replacements = replacements;
            _removedPaths = removedPaths;
        }

        public int ReplacementCount => _replacements.Count;

        /// <summary>Repository paths, with forward slashes, that every commit loses.</summary>
        public IReadOnlyList<string> RemovedPaths => _removedPaths;

        /// <summary>The texts the plan looks for, for the final "none of them is left" check.</summary>
        public IEnumerable<byte[]> Finds
        {
            get
            {
                foreach (Replacement replacement in _replacements)
                {
                    yield return replacement.Find;
                }
            }
        }

        /// <exception cref="FormatException">A line that is none of the three kinds, or a "with" without its "find".</exception>
        public static ScrubPlan Parse(string text)
        {
            var replacements = new List<Replacement>();
            var removed = new List<string>();
            string? pendingFind = null;
            int number = 0;
            foreach (string raw in text.Split('\n'))
            {
                number++;
                string line = raw.TrimEnd('\r');
                if (line.Trim().Length == 0 || line.TrimStart()[0] == '#')
                {
                    continue;
                }

                if (line.StartsWith("find: ", StringComparison.Ordinal))
                {
                    if (pendingFind != null)
                    {
                        throw new FormatException("Scrub plan line " + number + ": the find before it has no with.");
                    }

                    pendingFind = line.Substring(6);
                    if (pendingFind.Length == 0)
                    {
                        throw new FormatException("Scrub plan line " + number + ": an empty find would match everywhere.");
                    }
                }
                else if (line == "with:" || line.StartsWith("with: ", StringComparison.Ordinal))
                {
                    if (pendingFind == null)
                    {
                        throw new FormatException("Scrub plan line " + number + ": a with needs a find on the line before it.");
                    }

                    string with = line.Length > 6 ? line.Substring(6) : "";
                    replacements.Add(new Replacement(Encoding.UTF8.GetBytes(pendingFind), Encoding.UTF8.GetBytes(with)));
                    pendingFind = null;
                }
                else if (line.StartsWith("remove: ", StringComparison.Ordinal))
                {
                    removed.Add(line.Substring(8).Trim().Replace('\\', '/'));
                }
                else
                {
                    throw new FormatException("Scrub plan line " + number + " is not a find, a with, a remove or a comment.");
                }
            }

            if (pendingFind != null)
            {
                throw new FormatException("The scrub plan's last find has no with.");
            }

            return new ScrubPlan(replacements, removed);
        }

        public bool Removes(string path) => _removedPaths.Contains(path);

        /// <summary>
        /// The content with every replacement applied, each over the whole result of the
        /// one before it. Returns the very same array when nothing matched, so "unchanged"
        /// can be told without comparing.
        /// </summary>
        public byte[] Apply(byte[] content)
        {
            byte[] current = content;
            foreach (Replacement replacement in _replacements)
            {
                current = ReplaceAll(current, replacement.Find, replacement.With);
            }

            return current;
        }

        private static byte[] ReplaceAll(byte[] content, byte[] find, byte[] with)
        {
            int at = IndexOf(content, find, 0);
            if (at < 0)
            {
                return content;
            }

            var result = new List<byte>(content.Length);
            int copiedTo = 0;
            while (at >= 0)
            {
                for (int i = copiedTo; i < at; i++)
                {
                    result.Add(content[i]);
                }

                result.AddRange(with);
                copiedTo = at + find.Length;
                at = IndexOf(content, find, copiedTo);
            }

            for (int i = copiedTo; i < content.Length; i++)
            {
                result.Add(content[i]);
            }

            return result.ToArray();
        }

        /// <summary>The first place at or after <paramref name="from"/> where the bytes occur; -1 when nowhere.</summary>
        public static int IndexOf(byte[] content, byte[] find, int from)
        {
            int last = content.Length - find.Length;
            for (int i = from; i <= last; i++)
            {
                if (content[i] != find[0])
                {
                    continue;
                }

                int j = 1;
                while (j < find.Length && content[i + j] == find[j])
                {
                    j++;
                }

                if (j == find.Length)
                {
                    return i;
                }
            }

            return -1;
        }

        private sealed class Replacement
        {
            public Replacement(byte[] find, byte[] with)
            {
                Find = find;
                With = with;
            }

            public byte[] Find { get; }

            public byte[] With { get; }
        }
    }
}
