using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The checks that keep the history folder true (round 113): a frozen folder against
    /// its checksums, a folder of rounds against its file names and its index, and a
    /// finished record against the line that names its last whole run of the tests. Each
    /// check hands back what is wrong in words, so the tests can run it over the real
    /// folders and over folders built with a fault in them.
    /// </summary>
    internal static class HistoryFolder
    {
        public const string ChecksumFile = "SHA256SUMS.txt";

        private static readonly Regex RecordName = new Regex(@"^round-(\d{4})-[a-z0-9]+(?:-[a-z0-9]+)*\.md$", RegexOptions.CultureInvariant);
        private static readonly Regex MaterialName = new Regex(@"^round-(\d{4})-[a-z0-9]+(?:-[a-z0-9]+)*-material$", RegexOptions.CultureInvariant);
        private static readonly Regex FolderName = new Regex(@"^(\d{4})-(\d{4})$", RegexOptions.CultureInvariant);

        private const int FirstRoundThatNamesItsLastRun = 169;

        private static readonly Regex ProgressHeading = new Regex(@"^## Progress[ \t]*$", RegexOptions.Multiline | RegexOptions.CultureInvariant);

        private static readonly Regex LastRun = new Regex(
            @"^(?:- )?The last whole run of the tests: \d[\d,]* passed in \d+ seconds\b", RegexOptions.Multiline | RegexOptions.CultureInvariant);

        /// <summary>What differs between a frozen folder and the checksums kept in it.</summary>
        public static IReadOnlyList<string> ProblemsOfFrozenFolder(string folder)
        {
            var problems = new List<string>();
            string sums = Path.Combine(folder, ChecksumFile);
            if (!File.Exists(sums))
            {
                problems.Add(ChecksumFile + " is missing.");
                return problems;
            }

            var expected = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string line in File.ReadAllLines(sums))
            {
                if (line.Length == 0)
                {
                    continue;
                }

                int gap = line.IndexOf("  ", StringComparison.Ordinal);
                if (gap != 64)
                {
                    problems.Add("A line of " + ChecksumFile + " is not a checksum, two spaces and a name.");
                    continue;
                }

                expected[line.Substring(gap + 2)] = line.Substring(0, gap);
            }

            var present = Directory.GetFiles(folder).Select(Path.GetFileName).Where(name => name != ChecksumFile).ToList();
            foreach (string name in present.Where(name => !expected.ContainsKey(name!)))
            {
                problems.Add(name + " is in the folder and has no checksum: a frozen folder gets no new files.");
            }

            foreach (KeyValuePair<string, string> entry in expected.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                string path = Path.Combine(folder, entry.Key);
                if (!File.Exists(path))
                {
                    problems.Add(entry.Key + " has a checksum and is gone.");
                }
                else if (!string.Equals(Sha256(path), entry.Value, StringComparison.OrdinalIgnoreCase))
                {
                    problems.Add(entry.Key + " has changed. The archive is frozen: write the correction into a living document or the present round's record.");
                }
            }

            if (Directory.GetDirectories(folder).Length > 0)
            {
                problems.Add("A frozen folder holds no folders.");
            }

            return problems;
        }

        /// <summary>The index lines a folder of rounds must show: one for each record, newest first.</summary>
        public static IReadOnlyList<string> IndexLines(string folder)
        {
            return Directory.GetFiles(folder, "round-*.md")
                .Select(path => new { Path = path, Name = System.IO.Path.GetFileName(path)! })
                .OrderByDescending(file => file.Name, StringComparer.Ordinal)
                .Select(file => "- [" + FirstLine(file.Path).TrimStart('#', ' ') + "](" + file.Name + ")")
                .ToList();
        }

        /// <summary>What is wrong in a folder of rounds: its name, its files' names, its records' first lines, its index.</summary>
        public static IReadOnlyList<string> ProblemsOfRoundsFolder(string folder)
        {
            var problems = new List<string>();
            Match range = FolderName.Match(Path.GetFileName(folder.TrimEnd('\\', '/')) ?? string.Empty);
            if (!range.Success)
            {
                problems.Add("The folder is not named by its first and last round in four digits each.");
                return problems;
            }

            int first = int.Parse(range.Groups[1].Value);
            int last = int.Parse(range.Groups[2].Value);

            foreach (string path in Directory.GetFiles(folder))
            {
                string name = Path.GetFileName(path)!;
                if (name == "README.md")
                {
                    continue;
                }

                Match record = RecordName.Match(name);
                if (!record.Success)
                {
                    problems.Add(name + " is not named round-, four digits, a short title in small letters, .md.");
                    continue;
                }

                int number = int.Parse(record.Groups[1].Value);
                if (number < first || number > last)
                {
                    problems.Add(name + " does not belong to rounds " + first + " to " + last + ".");
                }

                string opening = FirstLine(path);
                if (!opening.StartsWith("# Round " + number + ": ", StringComparison.Ordinal))
                {
                    problems.Add(name + " does not open with \"# Round " + number + ": \" and its title.");
                }
            }

            foreach (string path in Directory.GetDirectories(folder))
            {
                string name = Path.GetFileName(path)!;
                Match material = MaterialName.Match(name);
                string record = name.Length > "-material".Length ? name.Substring(0, name.Length - "-material".Length) + ".md" : string.Empty;
                if (!material.Success || !File.Exists(Path.Combine(folder, record)))
                {
                    problems.Add(name + " is not a round's material folder: it is named after no record here.");
                }
            }

            string index = Path.Combine(folder, "README.md");
            if (!File.Exists(index))
            {
                problems.Add("README.md, the folder's index, is missing.");
                return problems;
            }

            List<string> shown = File.ReadAllLines(index).Where(line => line.StartsWith("- [", StringComparison.Ordinal)).ToList();
            IReadOnlyList<string> wanted = IndexLines(folder);
            if (!shown.SequenceEqual(wanted, StringComparer.Ordinal))
            {
                problems.Add(
                    "README.md does not list the rounds as their records name them, newest first. Its list should be:"
                    + Environment.NewLine + string.Join(Environment.NewLine, wanted));
            }

            return problems;
        }

        /// <summary>
        /// A finished record says how many tests its last whole run passed and how many seconds it
        /// took, so that the trend can be read from the records. Asked from round 169 on. A record
        /// is finished when it has no "Progress" section any more.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfLastRuns(string folder)
        {
            var problems = new List<string>();
            foreach (string path in Directory.GetFiles(folder, "round-*.md").OrderBy(path => path, StringComparer.Ordinal))
            {
                string name = Path.GetFileName(path);
                Match record = RecordName.Match(name);
                if (!record.Success || int.Parse(record.Groups[1].Value) < FirstRoundThatNamesItsLastRun)
                {
                    continue;
                }

                string text = File.ReadAllText(path);
                if (!ProgressHeading.IsMatch(text) && !LastRun.IsMatch(text))
                {
                    problems.Add(name + " is finished and does not name its last whole run of the tests. "
                        + "It needs a line as: - The last whole run of the tests: 8,513 passed in 61 seconds.");
                }
            }

            return problems;
        }

        private static string FirstLine(string path)
        {
            using (var reader = new StreamReader(path, Encoding.UTF8))
            {
                return reader.ReadLine() ?? string.Empty;
            }
        }

        private static string Sha256(string path)
        {
            using (SHA256 hash = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                return string.Concat(hash.ComputeHash(stream).Select(value => value.ToString("x2")));
            }
        }
    }
}
