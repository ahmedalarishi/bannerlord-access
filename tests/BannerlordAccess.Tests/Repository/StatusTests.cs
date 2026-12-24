using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The status counts what awaits a test in the game, and names nothing that is closed
    /// (round 169). The field-test files are the one home of what is open: each item ends
    /// with its rounds, the status says how many items there are, and every short name the
    /// status uses stands for something open. A list by round kept beside those files goes
    /// stale without a sign, so the status holds none. Each check is also run over a text
    /// with the fault planted in it.
    /// </summary>
    public sealed class StatusTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static string Text(string name)
        {
            return File.ReadAllText(RepositoryTree.FullPath(Root, name));
        }

        private static IReadOnlyList<KeyValuePair<string, string>> FieldTestFiles()
        {
            return DocumentRules.Documents(Root)
                .Where(name => name.StartsWith(DocumentRules.FieldTests, StringComparison.Ordinal))
                .Select(name => new KeyValuePair<string, string>(name, Text(name)))
                .ToList();
        }

        private static KeyValuePair<string, string> Named(string name, string text)
        {
            return new KeyValuePair<string, string>(name, text);
        }

        private static IReadOnlyList<FieldTestItem> Planted(params string[] lines)
        {
            return StatusRules.Items(new[] { Named("docs/FIELD-TESTS.md", string.Join("\n", lines) + "\n") });
        }

        // ---- the real documents ----

        [Fact]
        public void Every_item_of_the_field_tests_ends_with_its_rounds()
        {
            Problems.AssertNone(StatusRules.ProblemsOfRounds(StatusRules.Items(FieldTestFiles())));
        }

        [Fact]
        public void The_status_counts_what_the_field_test_files_hold()
        {
            // A moved folder cannot pass as "nothing is open": the status's number would be wrong then.
            Problems.AssertNone(StatusRules.ProblemsOfTheCount(Text(DocumentRules.Status), StatusRules.Items(FieldTestFiles())));
        }

        [Fact]
        public void Every_short_name_in_the_status_is_an_open_item_or_an_open_question()
        {
            List<string> open = StatusRules.Items(FieldTestFiles()).Select(item => item.Name)
                .Concat(StatusRules.Questions(Text(DocumentRules.OpenQuestions)))
                .ToList();

            Problems.AssertNone(StatusRules.ProblemsOfNames(Text(DocumentRules.Status), open));
        }

        [Fact]
        public void The_status_holds_no_list_by_round()
        {
            Problems.AssertNone(StatusRules.ProblemsOfListsByRound(Text(DocumentRules.Status)));
        }

        [Fact]
        public void The_status_stays_within_its_lines()
        {
            Problems.AssertNone(new[] { StatusRules.ProblemOfLines(Text(DocumentRules.Status)) });
        }

        // ---- the checks can fail: an item and its rounds ----

        [Fact]
        public void An_item_is_read_with_its_name_its_file_and_the_rounds_its_line_ends_with()
        {
            IReadOnlyList<FieldTestItem> items = StatusRules.Items(new[]
            {
                Named("docs/FIELD-TESTS.md", "# What awaits\r\n\r\n- This one: anywhere.\r\n- **A1.** One thing. [61]\r\n- **A2.** Changed twice since. [118, 154, 160]\r\n"),
                Named("docs/FIELD-TESTS-MAP.md", "- **M7.** With parts. [154]\n  - A part of it, built later. [200]\n"),
            });

            Assert.Equal(new[] { "A1", "A2", "M7" }, items.Select(item => item.Name));
            Assert.Equal(new[] { "docs/FIELD-TESTS.md", "docs/FIELD-TESTS.md", "docs/FIELD-TESTS-MAP.md" }, items.Select(item => item.File));
            Assert.Equal(new[] { 118, 154, 160 }, items[1].Rounds);
            Assert.Equal(new[] { 61, 160, 154 }, items.Select(item => item.LastRound));
            Assert.Empty(StatusRules.ProblemsOfRounds(items));
        }

        [Theory]
        [InlineData("- **A2.** No round at all.")]
        [InlineData("- **A2.** The round stands in the middle [154] and words follow.")]
        [InlineData("- **A2.** A round in words. [round 154]")]
        [InlineData("- **A2.** Two rounds without the space. [118,154]")]
        [InlineData("- **A2.** An empty pair of brackets. []")]
        public void An_item_whose_line_does_not_end_with_its_rounds_is_found(string line)
        {
            IReadOnlyList<string> problems = StatusRules.ProblemsOfRounds(Planted("- **A1.** One thing. [61]", line));

            Assert.StartsWith("docs/FIELD-TESTS.md: the line of A2 does not end with the rounds", Assert.Single(problems));
        }

        [Fact]
        public void The_questions_are_read_by_their_short_names()
        {
            Assert.Equal(
                new[] { "Q17", "Q71" },
                StatusRules.Questions("# What awaits the owner's word\n\n## Sound\n\n- **Q17.** A question. [120]\n- **Q71.** Another. [150]\n- A line that is no question.\n"));
        }

        // ---- the checks can fail: the count ----

        private const string CountOfTwo = "- Not verified in the game yet: 2 items of the field tests, the oldest from round 61. The script lists them.\n";

        [Fact]
        public void A_status_that_counts_what_the_files_hold_has_no_problem()
        {
            Assert.Empty(StatusRules.ProblemsOfTheCount("# Status\n\n" + CountOfTwo, Planted("- **A1.** One. [61]", "- **A2.** Two. [118, 154]")));
        }

        [Fact]
        public void A_count_that_is_one_off_is_found_with_both_numbers()
        {
            string problem = Assert.Single(StatusRules.ProblemsOfTheCount(
                "# Status\n\n" + CountOfTwo,
                Planted("- **A1.** One. [61]", "- **A2.** Two. [118, 154]", "- **A3.** Three, new. [169]")));

            Assert.StartsWith(
                "The status counts 2 items of the field tests, the oldest from round 61. The field-test files hold 3 items of the field tests, the oldest from round 61.",
                problem);
        }

        [Fact]
        public void An_oldest_round_that_is_no_longer_open_is_found()
        {
            string problem = Assert.Single(StatusRules.ProblemsOfTheCount(
                "# Status\n\n" + CountOfTwo,
                Planted("- **A2.** Two. [118, 154]", "- **A3.** Three. [169]")));

            Assert.Contains("The field-test files hold 2 items of the field tests, the oldest from round 154.", problem);
        }

        [Fact]
        public void The_oldest_round_is_the_one_that_last_touched_an_item_and_not_the_one_that_built_it()
        {
            Assert.Empty(StatusRules.ProblemsOfTheCount(
                "- Not verified in the game yet: 2 items of the field tests, the oldest from round 154.\n",
                Planted("- **A2.** Two. [118, 154]", "- **A3.** Three. [169]")));
        }

        [Theory]
        [InlineData("# Status\n\n- Many things await a test.\n", 0)]
        [InlineData("- Not verified in the game yet: 2 items of the field tests, the oldest from round 61.\n- Not verified in the game yet: 2 items of the field tests, the oldest from round 61.\n", 2)]
        public void A_status_that_does_not_count_or_counts_twice_is_found(string status, int times)
        {
            string problem = Assert.Single(StatusRules.ProblemsOfTheCount(status, Planted("- **A1.** One. [61]", "- **A2.** Two. [118, 154]")));

            Assert.StartsWith($"The status says {times} times how many items await a test in the game.", problem);
        }

        [Fact]
        public void A_status_that_counts_items_where_no_file_was_found_is_found()
        {
            string problem = Assert.Single(StatusRules.ProblemsOfTheCount("# Status\n\n" + CountOfTwo, Array.Empty<FieldTestItem>()));

            Assert.Contains("The field-test files hold 0 items of the field tests", problem);
        }

        // ---- the checks can fail: the short names ----

        private static readonly string[] Open = { "A1", "M7", "P73", "P74", "P75", "P76", "Q17", "F13" };

        [Theory]
        [InlineData("- The clan screen: its names (A1, M7), and a question, Q17, before step 5.")]
        [InlineData("- The party screen: the two rows and their lists (P73 to P76), and F13 in the smithy.")]
        [InlineData("- The map: W, A, S and D, then F1 (M7) and F12, at v1.5.7 from d82fb1af, with 8473 tests.")]
        [InlineData("- Keys from F1 to F4 in character creation.")]
        public void Names_that_are_open_and_the_names_of_keys_are_no_problem(string line)
        {
            Assert.Empty(StatusRules.ProblemsOfNames("# Status\n\n" + line + "\n", Open));
        }

        [Theory]
        [InlineData("- The smithy: W4 and A1.", "W4")]
        [InlineData("- A question, Q18, awaits a word.", "Q18")]
        [InlineData("- F14 in the smithy.", "F14")]
        public void A_name_that_stands_for_nothing_open_is_found(string line, string name)
        {
            string problem = Assert.Single(StatusRules.ProblemsOfNames("# Status\n\n" + line + "\n", Open));

            Assert.StartsWith($"The status names {name}, which is no open item of the field tests and no open question.", problem);
        }

        [Fact]
        public void A_name_that_is_used_twice_is_found_once()
        {
            Assert.Single(StatusRules.ProblemsOfNames("- W4 here.\n- W4 there.\n", Open));
        }

        [Fact]
        public void A_run_of_names_is_each_name_from_the_first_to_the_last()
        {
            string problem = Assert.Single(StatusRules.ProblemsOfNames("- The lists (P72 to P77).\n", Open));

            Assert.StartsWith("The status names \"P72 to P77\", and of these P72, P77 are no open item of the field tests and no open question.", problem);
        }

        [Fact]
        public void A_run_with_one_closed_name_in_its_middle_is_found_with_that_name()
        {
            string[] open = { "P73", "P74", "P76" };

            string problem = Assert.Single(StatusRules.ProblemsOfNames("- The lists (P73 to P76).\n", open));

            Assert.StartsWith("The status names \"P73 to P76\", and of these P75 is no open item", problem);
        }

        [Fact]
        public void A_run_that_does_not_go_up_is_found()
        {
            string problem = Assert.Single(StatusRules.ProblemsOfNames("- The lists (P76 to P73).\n", Open));

            Assert.Equal("The status names \"P76 to P73\", which does not run from a smaller number to a larger one.", problem);
        }

        [Fact]
        public void Two_names_of_different_letters_with_to_between_them_are_two_names()
        {
            Assert.Empty(StatusRules.ProblemsOfNames("- From A1 to M7.\n", Open));
            Assert.Single(StatusRules.ProblemsOfNames("- From A1 to M8.\n", Open));
        }

        // ---- the checks can fail: a list by round ----

        [Theory]
        [InlineData("  - Round 168: P94. Round 167: A17.")]
        [InlineData("- Rounds 166, 168: on the clan screen a row for each name.")]
        [InlineData("  - Rounds 158 to 161: an offer of marriage.")]
        [InlineData("Rounds 153 and 154 : keys you can change.")]
        [InlineData("1. Round 165: the lists behind two buttons.")]
        public void A_line_that_begins_as_a_list_by_round_is_found_with_its_number(string line)
        {
            string problem = Assert.Single(StatusRules.ProblemsOfListsByRound("# Status\n\n- A line.\n" + line + "\n"));

            Assert.StartsWith("The status's line 4 begins with a round's number and a colon", problem);
        }

        [Theory]
        [InlineData("- Rounds 166 to 168 are finished. The newest record is named here.")]
        [InlineData("- Round 169 is open: a sweep of the code.")]
        [InlineData("- The sound output opened slowly in round 158's log: in 8.5 seconds.")]
        [InlineData("1. What the owner's notes bring, with round 168's four answers to build.")]
        public void A_line_that_tells_of_a_round_is_no_list(string line)
        {
            Assert.Empty(StatusRules.ProblemsOfListsByRound("# Status\n\n" + line + "\n"));
        }

        // ---- the checks can fail: the lines ----

        [Fact]
        public void A_status_one_line_past_its_limit_is_found_and_one_at_the_limit_is_not()
        {
            string atTheLimit = string.Concat(Enumerable.Repeat("- A line.\n", DocumentRules.StatusLines));

            Assert.Null(StatusRules.ProblemOfLines(atTheLimit));
            Assert.Null(StatusRules.ProblemOfLines(atTheLimit.Replace("\n", "\r\n")));

            string? problem = StatusRules.ProblemOfLines(atTheLimit + "- One more.\n");
            Assert.NotNull(problem);
            Assert.StartsWith($"The status has {DocumentRules.StatusLines + 1} lines, more than {DocumentRules.StatusLines}.", problem);
        }

        [Fact]
        public void The_message_for_a_status_that_is_too_large_says_where_its_content_belongs()
        {
            string? problem = DocumentRules.ProblemOfSize(DocumentRules.Status, DocumentRules.StatusLimit + 1);

            Assert.NotNull(problem);
            Assert.Contains("What is open by name stands in the field-test files", problem);
            Assert.DoesNotContain("Split it by purpose", problem);
        }
    }
}
