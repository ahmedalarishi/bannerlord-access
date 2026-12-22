using System;
using System.IO;
using BannerlordAccess.Audio;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The player's manual is one long page that is searched by its headings and never read
    /// whole, so its size is no measure (round 113). What a reader meets is the stretch
    /// between two headings and the length of a line: a tester's checklist once ran for
    /// 12,000 characters under one heading, and the opening paragraph was one line of 1,800.
    /// </summary>
    public class ManualTests
    {
        /// <summary>The most characters between two headings of the manual.</summary>
        private const int SectionLimit = 10000;

        /// <summary>
        /// The manual's lines that are longer than the limit of every other document. They are
        /// dense paragraphs from the first months. The number may only go down: when a line is
        /// broken up, lower it here.
        /// </summary>
        private const int LongLinesLeft = 13;

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static string Manual() => File.ReadAllText(Path.Combine(Root, "PLAYING.md"));

        // ---- the real manual ----

        [Fact]
        public void No_stretch_between_two_headings_is_too_long()
        {
            Problems.AssertNone(DocumentRules.ProblemsOfSections("PLAYING.md", Manual(), SectionLimit));
        }

        [Fact]
        public void The_long_lines_only_go_down()
        {
            int count = DocumentRules.LongLines(Manual());

            Assert.True(
                count <= LongLinesLeft,
                $"PLAYING.md has {count} lines over {DocumentRules.LineLimit} characters, and it had {LongLinesLeft}. "
                + "A screen reader says such a line in one breath, and a search returns all of it. Give each sentence or item a line of its own.");
            Assert.True(
                count == LongLinesLeft,
                $"PLAYING.md has {count} lines over {DocumentRules.LineLimit} characters, fewer than the {LongLinesLeft} this test allows. "
                + "Lower the number in this test, so that the count cannot climb back.");
        }

        /// <summary>
        /// What Troubleshooting tells a player about the logs, it says by the names the code
        /// gives them: the two files of the mod's log, the short names that the log writes
        /// the user's own folders by (round 127), and the sound library's own log, which the
        /// manual names as a file that is not meant to be sent (round 128, the owner's word).
        /// A name that changes in the code and a sentence that is dropped from the manual
        /// both fail here.
        /// </summary>
        [Theory]
        [InlineData(FileLogSink.FileName)]
        [InlineData(FileLogSink.PreviousFileName)]
        [InlineData(PrivateFolders.UsersFolder)]
        [InlineData(PrivateFolders.RoamingAppData)]
        [InlineData(PrivateFolders.Documents)]
        [InlineData(LibrarySettings.LogFileName)]
        public void Troubleshooting_names_the_logs_and_the_short_names_as_the_code_does(string name)
        {
            Problems.AssertNone(DocumentRules.ProblemsOfNamesUnder("PLAYING.md", Manual(), "Troubleshooting", new[] { name }));
        }

        // ---- the checks can fail ----

        [Fact]
        public void A_stretch_one_character_too_long_is_found_and_named()
        {
            // The heading's own line is 13 characters with its line end; 99 lines of 100 and one of 87 make 10,000.
            string body = new string('a', 99) + "\n";
            string fits = "# Title\n\nShort.\n\n## Long part\n" + Repeat(body, 99) + new string('a', 86) + "\n## Next\n\nShort.\n";
            Assert.Empty(DocumentRules.ProblemsOfSections("PLAYING.md", fits, SectionLimit));

            string tooLong = fits.Replace("\n## Next", "a\n## Next");
            string problem = Assert.Single(DocumentRules.ProblemsOfSections("PLAYING.md", tooLong, SectionLimit));
            Assert.StartsWith("PLAYING.md: \"Long part\" runs for 10001 characters before the next heading, more than 10000.", problem);
        }

        [Fact]
        public void A_smaller_heading_ends_a_stretch_too()
        {
            string half = Repeat(new string('a', 99) + "\n", 60);

            Assert.Single(DocumentRules.ProblemsOfSections("PLAYING.md", "## One\n" + half + half, SectionLimit));
            Assert.Empty(DocumentRules.ProblemsOfSections("PLAYING.md", "## One\n" + half + "### A part of it\n" + half, SectionLimit));
        }

        [Fact]
        public void The_last_stretch_of_a_document_is_measured_too()
        {
            string text = "## Last\n" + Repeat(new string('a', 99) + "\n", 120);

            string problem = Assert.Single(DocumentRules.ProblemsOfSections("PLAYING.md", text, SectionLimit));
            Assert.Contains("\"Last\"", problem);
        }

        [Fact]
        public void A_line_in_a_block_of_code_that_starts_with_a_hash_is_no_heading()
        {
            string half = Repeat(new string('a', 99) + "\n", 60);

            Assert.Single(DocumentRules.ProblemsOfSections("PLAYING.md", "## One\n" + half + "```\n# a comment in a script\n```\n" + half, SectionLimit));
        }

        [Fact]
        public void What_stands_under_a_heading_ends_at_the_next_heading_of_any_size()
        {
            string text = "# Title\n\nOpening.\n\n## One\n\nFirst.\n\n### A part of it\n\nInside.\n\n## Two\n\nSecond.\n";

            string? one = DocumentRules.StretchUnder(text, "One");
            Assert.NotNull(one);
            Assert.StartsWith("## One\n", one);
            Assert.Contains("First.", one);
            Assert.DoesNotContain("Opening.", one);
            Assert.DoesNotContain("Inside.", one);
            Assert.DoesNotContain("Second.", one);

            Assert.Contains("Inside.", DocumentRules.StretchUnder(text, "A part of it"));
            Assert.Contains("Second.", DocumentRules.StretchUnder(text, "Two"));
        }

        [Fact]
        public void A_heading_that_a_document_does_not_have_has_nothing_under_it()
        {
            Assert.Null(DocumentRules.StretchUnder("# Title\n\n## One\n\nFirst.\n", "Two"));

            // A heading's words in a paragraph are no heading, and what stands before the
            // first heading stands under none.
            Assert.Null(DocumentRules.StretchUnder("Opening.\n\nSee Troubleshooting.\n\n## One\n", "Troubleshooting"));
            Assert.Null(DocumentRules.StretchUnder("Opening.\n\n## One\n", "the opening"));
        }

        [Fact]
        public void A_hash_line_in_a_block_of_code_neither_begins_nor_ends_what_stands_under_a_heading()
        {
            string text = "## One\n\nBefore.\n\n```\n# Two\n```\n\nAfter.\n";

            Assert.Contains("After.", DocumentRules.StretchUnder(text, "One"));
            Assert.Null(DocumentRules.StretchUnder(text, "Two"));
        }

        [Fact]
        public void A_heading_that_only_begins_with_the_words_is_another_heading()
        {
            string text = "## Logs of the game\n\nTheirs.\n\n## Logs\n\nOurs.\n";

            string? logs = DocumentRules.StretchUnder(text, "Logs");
            Assert.NotNull(logs);
            Assert.Contains("Ours.", logs);
            Assert.DoesNotContain("Theirs.", logs);
        }

        [Fact]
        public void A_name_that_stands_only_under_another_heading_is_missed_under_this_one()
        {
            string text = "## Logs\n\nThe file `a.log` is the log.\n\n## Keys\n\nThe file `b.log` is another.\n";

            Assert.Empty(DocumentRules.ProblemsOfNamesUnder("PLAYING.md", text, "Logs", new[] { "a.log" }));

            string problem = Assert.Single(DocumentRules.ProblemsOfNamesUnder("PLAYING.md", text, "Logs", new[] { "a.log", "b.log" }));
            Assert.StartsWith("PLAYING.md does not name `b.log` under \"Logs\".", problem);
        }

        [Fact]
        public void A_longer_name_that_holds_the_name_is_another_name()
        {
            string text = "## Logs\n\nThe file `the.a.log` is the log, and a.log without its marks names nothing.\n";

            string problem = Assert.Single(DocumentRules.ProblemsOfNamesUnder("PLAYING.md", text, "Logs", new[] { "a.log", "the.a.log" }));
            Assert.Contains("`a.log`", problem);
        }

        [Fact]
        public void A_document_without_the_heading_is_told_so_once()
        {
            string problem = Assert.Single(
                DocumentRules.ProblemsOfNamesUnder("PLAYING.md", "## Keys\n\nThe file `a.log`.\n", "Logs", new[] { "a.log", "b.log" }));

            Assert.Equal("PLAYING.md has no heading \"Logs\".", problem);
        }

        [Fact]
        public void Long_lines_are_counted_outside_blocks_of_code()
        {
            string longLine = new string('a', DocumentRules.LineLimit + 1);
            string text = "Short.\n" + longLine + "\n```\n" + longLine + "\n```\n" + longLine + "\n" + new string('a', DocumentRules.LineLimit) + "\n";

            Assert.Equal(2, DocumentRules.LongLines(text));
        }

        private static string Repeat(string text, int times)
        {
            return string.Concat(System.Linq.Enumerable.Repeat(text, times));
        }
    }
}
