using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The history folder stays true (round 113). The record up to round 112 is frozen:
    /// it was moved out of the old CLAUDE.md word for word, and a correction belongs in a
    /// living document, never in the archive. The rounds after it are one file each,
    /// named by number and title, and each folder's index lists them as their records
    /// name themselves. The checks are also run over folders built with a fault in them:
    /// a check that cannot fail protects nothing.
    /// </summary>
    public sealed class HistoryTests : IDisposable
    {
        private const string Archive = "0001-0112";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string History = Path.Combine(Root, "docs", "history");

        private readonly string _scratch = Path.Combine(Path.GetTempPath(), "bannerlord-access-history-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_scratch))
            {
                Directory.Delete(_scratch, recursive: true);
            }
        }

        // ---- the real folders ----

        [Fact]
        public void The_record_up_to_round_112_is_as_it_was_frozen()
        {
            Problems.AssertNone(HistoryFolder.ProblemsOfFrozenFolder(Path.Combine(History, Archive)));
        }

        [Fact]
        public void The_frozen_record_holds_a_file_for_each_round_from_88_to_112()
        {
            string[] names = Directory.GetFiles(Path.Combine(History, Archive), "round-*.md").Select(Path.GetFileName).ToArray()!;

            Assert.Equal(25, names.Length);
            for (int round = 88; round <= 112; round++)
            {
                Assert.Contains(names, name => name.StartsWith("round-" + round.ToString("0000") + "-", StringComparison.Ordinal));
            }
        }

        [Fact]
        public void Every_folder_of_rounds_has_true_names_and_a_true_index()
        {
            string[] folders = Directory.GetDirectories(History).Where(folder => Path.GetFileName(folder) != Archive).ToArray();
            Assert.NotEmpty(folders);

            foreach (string folder in folders)
            {
                IReadOnlyList<string> problems = HistoryFolder.ProblemsOfRoundsFolder(folder);
                Assert.True(problems.Count == 0, Path.GetFileName(folder) + ": " + string.Join(Environment.NewLine, problems));
            }
        }

        [Fact]
        public void The_history_folder_holds_its_index_and_folders_of_rounds_and_nothing_else()
        {
            Assert.Equal(new[] { "README.md" }, Directory.GetFiles(History).Select(Path.GetFileName).ToArray());
            Assert.All(Directory.GetDirectories(History), folder => Assert.Matches(@"^\d{4}-\d{4}$", Path.GetFileName(folder)));
        }

        [Fact]
        public void The_history_index_names_every_folder_of_rounds()
        {
            string index = File.ReadAllText(Path.Combine(History, "README.md"));

            foreach (string folder in Directory.GetDirectories(History).Select(Path.GetFileName)!)
            {
                Assert.Contains("(" + folder + "/README.md)", index);
            }
        }

        // ---- the checks can fail ----

        [Fact]
        public void A_frozen_folder_that_is_untouched_has_no_problems()
        {
            string folder = FrozenFolderWith(("a.md", "one\n"), ("b.md", "two\n"));

            Assert.Empty(HistoryFolder.ProblemsOfFrozenFolder(folder));
        }

        [Fact]
        public void A_changed_letter_in_a_frozen_file_is_found()
        {
            string folder = FrozenFolderWith(("a.md", "one\n"), ("b.md", "two\n"));
            File.WriteAllText(Path.Combine(folder, "b.md"), "Two\n");

            string problem = Assert.Single(HistoryFolder.ProblemsOfFrozenFolder(folder));
            Assert.StartsWith("b.md has changed.", problem);
        }

        [Fact]
        public void A_file_added_to_a_frozen_folder_is_found()
        {
            string folder = FrozenFolderWith(("a.md", "one\n"));
            File.WriteAllText(Path.Combine(folder, "new.md"), "later\n");

            string problem = Assert.Single(HistoryFolder.ProblemsOfFrozenFolder(folder));
            Assert.StartsWith("new.md is in the folder and has no checksum", problem);
        }

        [Fact]
        public void A_file_taken_out_of_a_frozen_folder_is_found()
        {
            string folder = FrozenFolderWith(("a.md", "one\n"), ("b.md", "two\n"));
            File.Delete(Path.Combine(folder, "a.md"));

            Assert.Equal(new[] { "a.md has a checksum and is gone." }, HistoryFolder.ProblemsOfFrozenFolder(folder));
        }

        [Fact]
        public void A_frozen_folder_without_its_checksums_is_found()
        {
            string folder = FrozenFolderWith(("a.md", "one\n"));
            File.Delete(Path.Combine(folder, HistoryFolder.ChecksumFile));

            Assert.Equal(new[] { HistoryFolder.ChecksumFile + " is missing." }, HistoryFolder.ProblemsOfFrozenFolder(folder));
        }

        [Fact]
        public void A_folder_of_rounds_in_order_has_no_problems()
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first");
            Record(folder, "round-0201-second.md", "# Round 201: the second");
            Directory.CreateDirectory(Path.Combine(folder, "round-0201-second-material"));
            Index(folder, "- [Round 201: the second](round-0201-second.md)", "- [Round 200: the first](round-0200-first.md)");

            Assert.Empty(HistoryFolder.ProblemsOfRoundsFolder(folder));
        }

        [Fact]
        public void An_index_that_misses_a_round_is_found_and_the_message_holds_the_true_list()
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first");
            Record(folder, "round-0201-second.md", "# Round 201: the second");
            Index(folder, "- [Round 200: the first](round-0200-first.md)");

            string problem = Assert.Single(HistoryFolder.ProblemsOfRoundsFolder(folder));
            Assert.Contains("- [Round 201: the second](round-0201-second.md)" + Environment.NewLine + "- [Round 200: the first](round-0200-first.md)", problem);
        }

        [Fact]
        public void An_index_with_the_oldest_round_first_is_found()
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first");
            Record(folder, "round-0201-second.md", "# Round 201: the second");
            Index(folder, "- [Round 200: the first](round-0200-first.md)", "- [Round 201: the second](round-0201-second.md)");

            Assert.Single(HistoryFolder.ProblemsOfRoundsFolder(folder));
        }

        [Fact]
        public void An_index_line_that_no_longer_matches_its_records_title_is_found()
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first, renamed");
            Index(folder, "- [Round 200: the first](round-0200-first.md)");

            Assert.Single(HistoryFolder.ProblemsOfRoundsFolder(folder));
        }

        [Theory]
        [InlineData("round-200-first.md", "# Round 200: the first", "is not named round-")]
        [InlineData("round-0200-First.md", "# Round 200: the first", "is not named round-")]
        [InlineData("notes.md", "# Notes", "is not named round-")]
        [InlineData("round-0300-late.md", "# Round 300: late", "does not belong to rounds 200 to 299")]
        [InlineData("round-0200-first.md", "# Round 201: the first", "does not open with \"# Round 200: \"")]
        [InlineData("round-0200-first.md", "Round 200: the first", "does not open with \"# Round 200: \"")]
        public void A_record_with_a_wrong_name_or_a_wrong_first_line_is_found(string name, string firstLine, string expected)
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, name, firstLine);
            Index(folder, HistoryFolder.IndexLines(folder).ToArray());

            Assert.Contains(HistoryFolder.ProblemsOfRoundsFolder(folder), problem => problem.Contains(expected));
        }

        [Fact]
        public void A_material_folder_that_belongs_to_no_record_is_found()
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first");
            Directory.CreateDirectory(Path.Combine(folder, "round-0205-other-material"));
            Index(folder, "- [Round 200: the first](round-0200-first.md)");

            string problem = Assert.Single(HistoryFolder.ProblemsOfRoundsFolder(folder));
            Assert.StartsWith("round-0205-other-material is not a round's material folder", problem);
        }

        // ---- a finished record names its last whole run of the tests ----

        [Fact]
        public void Every_finished_record_from_round_169_on_names_its_last_whole_run_of_the_tests()
        {
            string[] folders = Directory.GetDirectories(History).Where(folder => Path.GetFileName(folder) != Archive).ToArray();
            Assert.NotEmpty(folders);

            foreach (string folder in folders)
            {
                Problems.AssertNone(HistoryFolder.ProblemsOfLastRuns(folder));
            }
        }

        [Fact]
        public void A_finished_record_that_names_its_last_whole_run_has_no_problems()
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first", "- The last whole run of the tests: 8,513 passed in 61 seconds.");
            Record(folder, "round-0201-second.md", "# Round 201: the second", "The last whole run of the tests: 9001 passed in 58 seconds, by itself.");

            Assert.Empty(HistoryFolder.ProblemsOfLastRuns(folder));
        }

        [Theory]
        [InlineData("What was verified: everything.")]
        [InlineData("- Tests: 8,513 passed.")]
        [InlineData("- The last whole run of the tests: all passed in 61 seconds.")]
        [InlineData("- The last whole run of the tests: 8,513 passed.")]
        [InlineData("- The last whole run of the tests: 8,513 passed in a minute.")]
        [InlineData("- It is said: The last whole run of the tests: 8,513 passed in 61 seconds.")]
        public void A_finished_record_without_the_count_and_the_seconds_of_its_last_whole_run_is_found(string line)
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first", line);

            Assert.Equal(
                new[]
                {
                    "round-0200-first.md is finished and does not name its last whole run of the tests. "
                    + "It needs a line as: - The last whole run of the tests: 8,513 passed in 61 seconds.",
                },
                HistoryFolder.ProblemsOfLastRuns(folder));
        }

        [Fact]
        public void A_record_that_is_still_open_is_not_asked_for_its_last_whole_run()
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first", "## Progress\n\n- Now: the tests.");

            Assert.Empty(HistoryFolder.ProblemsOfLastRuns(folder));
        }

        [Fact]
        public void A_record_from_before_round_169_is_not_asked_for_its_last_whole_run()
        {
            string folder = RoundsFolder("0113-0199");
            Record(folder, "round-0168-the-last-without.md", "# Round 168: the last without");
            Record(folder, "round-0169-the-first-with.md", "# Round 169: the first with");

            string problem = Assert.Single(HistoryFolder.ProblemsOfLastRuns(folder));
            Assert.StartsWith("round-0169-the-first-with.md is finished", problem, StringComparison.Ordinal);
        }

        [Fact]
        public void A_folder_of_rounds_without_an_index_is_found()
        {
            string folder = RoundsFolder("0200-0299");
            Record(folder, "round-0200-first.md", "# Round 200: the first");

            Assert.Equal(new[] { "README.md, the folder's index, is missing." }, HistoryFolder.ProblemsOfRoundsFolder(folder));
        }

        private string FrozenFolderWith(params (string Name, string Text)[] files)
        {
            string folder = Path.Combine(_scratch, "frozen");
            Directory.CreateDirectory(folder);
            var sums = new StringBuilder();
            foreach ((string name, string text) in files.OrderBy(file => file.Name, StringComparer.Ordinal))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                File.WriteAllBytes(Path.Combine(folder, name), bytes);
                using (SHA256 hash = SHA256.Create())
                {
                    sums.Append(string.Concat(hash.ComputeHash(bytes).Select(value => value.ToString("x2")))).Append("  ").Append(name).Append('\n');
                }
            }

            File.WriteAllText(Path.Combine(folder, HistoryFolder.ChecksumFile), sums.ToString());
            return folder;
        }

        private string RoundsFolder(string name)
        {
            string folder = Path.Combine(_scratch, name);
            Directory.CreateDirectory(folder);
            return folder;
        }

        private static void Record(string folder, string name, string firstLine, string more = "What was done.")
        {
            File.WriteAllText(Path.Combine(folder, name), firstLine + "\n\n" + more + "\n");
        }

        private static void Index(string folder, params string[] lines)
        {
            File.WriteAllText(Path.Combine(folder, "README.md"), "# Rounds\n\n" + string.Join("\n", lines) + "\n");
        }
    }
}
