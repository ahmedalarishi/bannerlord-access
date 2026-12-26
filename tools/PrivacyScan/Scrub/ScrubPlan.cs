using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    ///     sums: path/of/a/file/of/checksums
    ///
    /// The last names a file that has to fit the files beside it once they are rewritten
    /// (<see cref="ChecksumFile"/>).
    ///
    /// Everything after the first space of a line is taken as it is, to the end of the
    /// line. Replacements are plain text, never patterns: what is replaced is exactly what
    /// is written, which is what makes the result checkable. They are applied to bytes
    /// (the text as UTF-8), so a file is changed where it matches and nowhere else: no
    /// line ending, mark or stray byte is touched.
    /// </summary>
    public sealed class ScrubPlan
    {
        private static readonly string[] SignedLines = { "author ", "committer ", "tagger " };

        private readonly List<Replacement> _replacements;
        private readonly List<string> _removedPaths;
        private readonly List<string> _checksumFiles;

        /// <summary>The places in the plan of the finds that begin with a byte, for each byte.</summary>
        private readonly int[][] _byFirstByte;

        private ScrubPlan(List<Replacement> replacements, List<string> removedPaths, List<string> checksumFiles)
        {
            _replacements = replacements;
            _removedPaths = removedPaths;
            _checksumFiles = checksumFiles;
            ILookup<byte, int> places = Enumerable.Range(0, replacements.Count).ToLookup(place => replacements[place].Find[0]);
            _byFirstByte = Enumerable.Range(0, 256).Select(first => places[(byte)first].ToArray()).ToArray();
        }

        public int ReplacementCount => _replacements.Count;

        /// <summary>Repository paths, with forward slashes, that every commit loses.</summary>
        public IReadOnlyList<string> RemovedPaths => _removedPaths;

        /// <summary>Repository paths of the files that hold the checksums of the files beside them.</summary>
        public IReadOnlyList<string> ChecksumFiles => _checksumFiles;

        /// <exception cref="FormatException">A line that is none of the four kinds, or a "with" without its "find".</exception>
        public static ScrubPlan Parse(string text)
        {
            var replacements = new List<Replacement>();
            var removed = new List<string>();
            var checksums = new List<string>();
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
                    removed.Add(PathIn(line));
                }
                else if (line.StartsWith("sums: ", StringComparison.Ordinal))
                {
                    checksums.Add(PathIn(line));
                }
                else
                {
                    throw new FormatException("Scrub plan line " + number + " is not a find, a with, a remove, a sums or a comment.");
                }
            }

            if (pendingFind != null)
            {
                throw new FormatException("The scrub plan's last find has no with.");
            }

            return new ScrubPlan(replacements, removed, checksums);
        }

        private static string PathIn(string line) => line.Substring(line.IndexOf(' ')).Trim().Replace('\\', '/');

        public bool Removes(string path) => _removedPaths.Contains(path);

        public bool HoldsChecksums(string path) => _checksumFiles.Contains(path);

        /// <summary>
        /// The content with every replacement applied, each over the whole result of the
        /// one before it. Returns the very same array when nothing matched, so "unchanged"
        /// can be told without comparing.
        ///
        /// No text of a plan holds a line break. So each line comes out as it would by itself,
        /// and a line that holds no find stays as it is: only the others go through the pairs.
        /// </summary>
        public byte[] Apply(byte[] content)
        {
            int at = FirstFind(content, 0, out _);
            if (at < 0)
            {
                return content;
            }

            using (var result = new MemoryStream(content.Length + 256))
            {
                int written = 0;
                while (at >= 0)
                {
                    int start = Array.LastIndexOf(content, (byte)'\n', at) + 1;
                    int end = Array.IndexOf(content, (byte)'\n', at);
                    end = end < 0 ? content.Length : end;
                    result.Write(content, written, start - written);
                    var line = new byte[end - start];
                    Array.Copy(content, start, line, 0, line.Length);
                    foreach (Replacement replacement in _replacements)
                    {
                        line = ReplaceAll(line, replacement.Find, replacement.With);
                    }

                    result.Write(line, 0, line.Length);
                    written = end;
                    at = FirstFind(content, end, out _);
                }

                result.Write(content, written, content.Length - written);
                return result.ToArray();
            }
        }

        /// <summary>
        /// A line of a commit's or a tag's head through the plan. Where it is a signature, its name
        /// and its address are; the time stays to the letter, and so does every other line.
        /// </summary>
        public string ApplyToHead(string line)
        {
            string? kind = SignedLines.FirstOrDefault(signed => line.StartsWith(signed, StringComparison.Ordinal));
            int time = line.LastIndexOf('>') + 1;
            if (kind == null || time == 0)
            {
                return line;
            }

            string who = line.Substring(kind.Length, time - kind.Length);
            return kind + Encoding.UTF8.GetString(Apply(Encoding.UTF8.GetBytes(who))) + line.Substring(time);
        }

        /// <summary>
        /// The first place at or after <paramref name="from"/> where a text begins that the plan
        /// looks for, and that find's number in the plan, counted from 1; -1 and 0 where none is left.
        /// </summary>
        public int FirstFind(byte[] content, int from, out int number)
        {
            for (int i = from; i < content.Length; i++)
            {
                foreach (int place in _byFirstByte[content[i]])
                {
                    if (StandsAt(content, _replacements[place].Find, i))
                    {
                        number = place + 1;
                        return i;
                    }
                }
            }

            number = 0;
            return -1;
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
        private static int IndexOf(byte[] content, byte[] find, int from)
        {
            int at = from;
            while (at + find.Length <= content.Length && !StandsAt(content, find, at))
            {
                at++;
            }

            return at + find.Length <= content.Length ? at : -1;
        }

        private static bool StandsAt(byte[] content, byte[] find, int at)
        {
            if (at + find.Length > content.Length)
            {
                return false;
            }

            int j = 0;
            while (j < find.Length && content[at + j] == find[j])
            {
                j++;
            }

            return j == find.Length;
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
