using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The script that compares everything the tests said before a change with everything they said
    /// after it (round 169). A cut through the code rests on its "Equal", so each kind of
    /// difference is planted here and has to be found, and what differs from one run to the next
    /// anyway, the order of the tests, is no difference. What it does not see is planted too, beside
    /// the words with which it says so. It is run as a person runs it.
    /// </summary>
    public sealed class CompareSpeechScriptTests : IDisposable
    {
        private const string Script = "tools/dev/compare-speech.py";
        private const string Menu = "BannerlordAccess.Tests.Narration.MenuTests";
        private const string Map = "BannerlordAccess.Tests.Narration.MapTests";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("compare-speech");

        public void Dispose()
        {
            _scratch.Dispose();
        }

        /// <summary>The calls of made-up records, by one letter each, so that a sequence of them is a word.</summary>
        private static readonly IReadOnlyDictionary<char, string> Calls = new Dictionary<char, string>
        {
            ['m'] = "\"announce, High\",\"Town menu.\"",
            ['M'] = "\"announce, Normal\",\"Town menu.\"",
            ['a'] = "\"announce, Normal\",\"Row 1.\"",
            ['b'] = "\"announce, Normal\",\"Row 2.\"",
            ['s'] = "\"stop\"",
            ['l'] = "\"the test looks\"",
        };

        /// <summary>One stand-in's page: the class that made it, the test, and its calls.</summary>
        private static string[] Page(int number, string testClass, string calls, string test = "A_test") =>
            new[] { $"[{number},\"made\",\"{testClass}\"]", $"[{number},\"test\",\"{test}\"]" }
                .Concat(calls.Select(call => $"[{number},{Calls[call]}]"))
                .ToArray();

        /// <summary>One process's file in a folder.</summary>
        private void Write(string folder, string process, params string[][] pages) =>
            WriteText(folder, process, string.Concat(pages.SelectMany(page => page).Select(line => line + "\n")));

        private void WriteText(string folder, string process, string text) =>
            File.WriteAllText(_scratch.File(folder, "speech-" + process + ".jsonl"), text, new UTF8Encoding(false));

        private (int ExitCode, string Output) Compare(string before = "before", string after = "after")
        {
            (int exitCode, string output) = DevToolsTests.Python(
                Root, Script, Path.Combine(_scratch.Path, before), Path.Combine(_scratch.Path, after));
            return (exitCode, output.Replace("\r\n", "\n"));
        }

        [Fact]
        public void The_same_sequences_are_equal_from_other_numbers_in_another_order_and_from_other_processes()
        {
            Write("before", "one", Page(1, Menu, "mab"), Page(2, Menu, "ms"), Page(3, Map, "mab"), Page(4, Menu, "mab"), Page(5, Map, string.Empty));

            // Two tests at once: the lines of the two stand-ins stand among each other.
            string[] map = Page(1, Map, "mab");
            string[] menu = Page(2, Menu, "mab", "Another_test");
            Write("after", "one", map.Zip(menu, (line, other) => new[] { line, other }).SelectMany(lines => lines).ToArray());
            Write("after", "two", Page(1, Map, string.Empty), Page(2, Menu, "ms"), Page(3, Menu, "mab"));

            (int exitCode, string output) = Compare();

            Assert.Equal("Equal: 2 classes, 5 stand-ins, 11 lines.\n", output);
            Assert.Equal(0, exitCode);
        }

        /// <summary>Other files may lie in the folder, such as what the test run itself printed.</summary>
        [Fact]
        public void Only_the_files_of_a_record_are_read()
        {
            Write("before", "one", Page(1, Menu, "ma"));
            Write("after", "one", Page(1, Menu, "ma"));
            File.WriteAllText(_scratch.File("after", "run.txt"), "Passed!");

            Assert.Equal((0, "Equal: 1 class, 1 stand-in, 2 lines.\n"), Compare());
        }

        [Fact]
        public void Two_lines_that_changed_places_are_shown_from_where_the_two_sequences_part()
        {
            Write("before", "one", Page(1, Menu, "mabsm", "Slash_leads_back"), Page(2, Map, "ma"));
            Write("after", "one", Page(1, Menu, "mbasm", "Slash_leads_back"), Page(2, Map, "ma"));

            (int exitCode, string output) = Compare();

            Assert.Equal(1, exitCode);
            Assert.Equal(
                string.Join(
                    "\n",
                    Menu,
                    "  1 time only before, in Slash_leads_back, 5 lines.",
                    "  1 time only after, in Slash_leads_back, 5 lines. The two part at line 2.",
                    "      1 both    announce, High: 'Town menu.'",
                    "      2 before  announce, Normal: 'Row 1.'",
                    "      3 before  announce, Normal: 'Row 2.'",
                    "      4 before  stop",
                    "      2 after   announce, Normal: 'Row 2.'",
                    "      3 after   announce, Normal: 'Row 1.'",
                    "      4 after   stop",
                    "Different: 1 of 2 classes. Before: 2 classes, 2 stand-ins, 7 lines. After: 2 classes, 2 stand-ins, 7 lines.",
                    string.Empty),
                output);
        }

        [Theory]
        [InlineData("a line more at the end", "ma", "mab", 3)]
        [InlineData("a line less at the end", "mab", "ma", 3)]
        [InlineData("a line more in between", "mb", "mab", 2)]
        [InlineData("a priority that changed", "ma", "Ma", 1)]
        [InlineData("a text that changed", "ma", "mb", 2)]
        [InlineData("a stop that moved", "msa", "mas", 2)]
        [InlineData("a stop that went", "msa", "ma", 2)]
        [InlineData("a line said twice", "ma", "maa", 3)]
        [InlineData("a line said before the test looked, and not after it", "mlal", "mall", 2)]
        public void Each_other_difference_inside_a_sequence_is_found_at_its_line(string what, string before, string after, int line)
        {
            Write("before", "one", Page(1, Menu, before), Page(2, Menu, "mab"), Page(3, Menu, "s"));
            Write("after", "one", Page(1, Menu, after), Page(2, Menu, "mab"), Page(3, Menu, "s"));

            (int exitCode, string output) = Compare();

            Assert.True(exitCode == 1, what + ": " + output);
            Assert.Contains($"The two part at line {line}.\n", output);
            Assert.Contains("Different: 1 of 1 classes.", output);
        }

        [Fact]
        public void Where_one_of_the_two_has_no_more_lines_that_is_said()
        {
            Write("before", "one", Page(1, Menu, "mab"));
            Write("after", "one", Page(1, Menu, "ma"));

            Assert.Contains(
                "      2 both    announce, Normal: 'Row 1.'\n      3 before  announce, Normal: 'Row 2.'\n      3 after   no more lines\nDifferent: ",
                Compare().Output);
        }

        /// <summary>Every sequence stands on both sides here, and one of them more often on one side than on the other.</summary>
        [Theory]
        [InlineData("ma", "  1 time only before, in A_test, 2 lines.\n      1 before  announce, High: 'Town menu.'\n      2 before  announce, Normal: 'Row 1.'\n")]
        [InlineData("", "  1 time only before, a stand-in that nothing was said to.\n")]
        public void A_sequence_counts_as_often_as_it_occurs(string twice, string shown)
        {
            Write("before", "one", Page(1, Menu, twice), Page(2, Menu, twice), Page(3, Menu, "s"));
            Write("after", "one", Page(1, Menu, twice), Page(2, Menu, "s"));

            (int exitCode, string output) = Compare();

            Assert.Equal(1, exitCode);
            Assert.StartsWith(Menu + "\n" + shown + "Different: 1 of 1 classes.", output);
        }

        /// <summary>The same words said by another class are another test's. A class that one side alone has was not run there, and its lines are counted.</summary>
        [Fact]
        public void The_sequences_are_compared_class_by_class_and_a_class_that_only_one_side_has_is_named()
        {
            Write("before", "one", Page(1, Menu, "ma"), Page(2, Menu, "s"), Page(3, Map, "s"));
            Write("after", "one", Page(1, Map, "ma"), Page(2, Map, "s"));

            (int exitCode, string output) = Compare();

            Assert.Equal(1, exitCode);
            Assert.Equal(
                string.Join(
                    "\n",
                    Map,
                    "  1 time only after, in A_test, 2 lines.",
                    "      1 after   announce, High: 'Town menu.'",
                    "      2 after   announce, Normal: 'Row 1.'",
                    Menu,
                    "  The class stands only before: 2 stand-ins, 3 lines.",
                    "Different: 2 of 2 classes. Before: 2 classes, 3 stand-ins, 4 lines. After: 1 class, 2 stand-ins, 3 lines.",
                    string.Empty),
                output);
        }

        /// <summary>
        /// Of several sequences that changed, those of one test are shown beside each other, also where
        /// not a line is the same, and of one test's cases those that are most alike. Their order says nothing.
        /// </summary>
        [Fact]
        public void A_sequence_is_shown_beside_the_one_that_belongs_to_it()
        {
            Write(
                "before", "one",
                Page(1, Menu, "mabab", "Cases"), Page(2, Menu, "ssss", "Cases"), Page(3, Menu, "ssss", "More_cases"),
                Page(4, Map, "a", "First"), Page(5, Map, "b", "Second"));
            Write(
                "after", "one",
                Page(1, Menu, "msss", "Cases"), Page(2, Menu, "sabab", "Cases"),
                Page(3, Map, "M", "Second"), Page(4, Map, "s", "First"));

            (int exitCode, string output) = Compare();

            Assert.Equal(1, exitCode);
            Assert.Contains("  1 time only before, in Cases, 5 lines.\n  1 time only after, in Cases, 5 lines. The two part at line 1.\n", output);
            Assert.Contains("  2 times only before, in Cases, More_cases, 4 lines.\n  1 time only after, in Cases, 4 lines. The two part at line 1.\n", output);
            Assert.Contains("      1 before  announce, Normal: 'Row 1.'\n      1 after   stop\n", output);
            Assert.Contains("      1 before  announce, Normal: 'Row 2.'\n      1 after   announce, Normal: 'Town menu.'\n", output);
        }

        /// <summary>Several tests can say the same. A difference leads to those that say it no longer, and not to those that still do.</summary>
        [Fact]
        public void Of_the_tests_that_said_the_same_only_those_that_changed_are_named()
        {
            Write("before", "one", Page(1, Menu, "ma", "Changed"), Page(2, Menu, "ma", "Stayed"), Page(3, Menu, "ma", "Stayed"));
            Write("after", "one", Page(1, Menu, "ma", "Stayed"), Page(2, Menu, "mb", "Changed"), Page(3, Menu, "ma", "Stayed"));

            Assert.StartsWith(
                Menu + "\n  1 time only before, in Changed, 2 lines.\n  1 time only after, in Changed, 2 lines. The two part at line 2.\n",
                Compare().Output);
        }

        /// <summary>What cannot be compared is neither equal nor different, and its end tells it from both.</summary>
        [Theory]
        [InlineData("no record", "Nothing was recorded")]
        [InlineData("a record without a stand-in", "Nothing was recorded")]
        [InlineData("a line that was cut off", "speech-one.jsonl, line 3")]
        [InlineData("a last line without its end", "speech-one.jsonl, line 4")]
        [InlineData("a call of a stand-in that nobody made", "speech-one.jsonl, line 5")]
        [InlineData("a number that was given twice", "speech-one.jsonl, line 5")]
        public void A_record_that_is_not_whole_is_refused(string what, string said)
        {
            string whole = string.Concat(Page(1, Menu, "ma").Select(line => line + "\n"));
            Write("before", "one", Page(1, Menu, "ma"));
            switch (what)
            {
                case "no record":
                    File.WriteAllText(_scratch.File("after", "run.txt"), "Passed!");
                    break;
                case "a record without a stand-in":
                    WriteText("after", "one", string.Empty);
                    break;
                case "a line that was cut off":
                    WriteText("after", "one", whole.Replace("\"Town menu.\"]\n", "\"Town\n"));
                    break;
                case "a last line without its end":
                    WriteText("after", "one", whole.TrimEnd('\n'));
                    break;
                case "a call of a stand-in that nobody made":
                    WriteText("after", "one", whole + "[2,\"stop\"]\n");
                    break;
                case "a number that was given twice":
                    WriteText("after", "one", whole + "[1,\"made\",\"" + Menu + "\"]\n");
                    break;
            }

            (int exitCode, string output) = Compare();

            Assert.True(exitCode == 2, output);
            Assert.Contains(said, output);
            Assert.DoesNotContain("Equal", output);
        }

        /// <summary>
        /// Each stand-in is compared by itself. Which of two spoke first is not seen, and the script's
        /// own text has to say so for as long as that holds.
        /// </summary>
        [Fact]
        public void The_order_between_two_stand_ins_of_one_test_is_not_seen_and_the_script_says_so()
        {
            Write("before", "one", Page(1, Menu, "ma"), Page(2, Menu, "b"));
            Write("after", "one", Page(2, Menu, "b"), Page(1, Menu, "ma"));

            Assert.Equal((0, "Equal: 1 class, 2 stand-ins, 3 lines.\n"), Compare());
            Assert.Contains("the order between two stand-ins of one test", WhatTheScriptSaysOfItself());
        }

        /// <summary>
        /// Two runs that both ended early at the same place are equal, and only their count is lower
        /// than that of a whole run. The script's own text has to say that as well.
        /// </summary>
        [Fact]
        public void Two_runs_that_both_ended_early_at_the_same_place_are_equal_and_the_script_says_so()
        {
            string[][] whole = { Page(1, Menu, "ma"), Page(2, Map, "mab") };
            Write("before", "one", whole);
            Write("after", "one", whole);
            Assert.Equal((0, "Equal: 2 classes, 2 stand-ins, 5 lines.\n"), Compare());

            Write("before", "one", whole[0]);
            Write("after", "one", whole[0]);
            Assert.Equal((0, "Equal: 1 class, 1 stand-in, 2 lines.\n"), Compare());
            Assert.Contains("two runs that both ended early at the same place", WhatTheScriptSaysOfItself());
        }

        /// <summary>The script's text as it is shown where it is called without folders, in one line.</summary>
        private static string WhatTheScriptSaysOfItself()
        {
            (int exitCode, string output) = DevToolsTests.Python(Root, Script);
            Assert.Equal(2, exitCode);
            return string.Join(" ", output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>A slip of the hand must not read as a proof.</summary>
        [Fact]
        public void A_record_is_not_compared_with_itself()
        {
            Write("before", "one", Page(1, Menu, "ma"));

            (int exitCode, string output) = Compare("before", Path.Combine("before", ".", string.Empty));

            Assert.Equal(2, exitCode);
            Assert.Contains("the same folder", output);
            Assert.DoesNotContain("Equal", output);
        }

        /// <summary>
        /// From the stand-in through the record into the comparison, a text stays what it was: two that
        /// look alike, or that a text file or a console would make one of, are told apart.
        /// </summary>
        [Fact]
        public void Two_texts_that_a_careless_record_would_take_for_one_are_told_apart()
        {
            (string Before, string After)[] pairs =
            {
                ("one\ntwo", "one two"),
                ("one\r\ntwo", "one\ntwo"),
                ("one\\ntwo", "one\ntwo"),
                ("a row", "a\u00a0row"),
                ("half \ud83d", "half \ud83c"),
                ("half \ud83d", "half \ufffd"),
                ("caf\u00e9", "cafe\u0301"),
                ("\u65e5", "?"),
                ("the end ", "the end"),
                (string.Empty, " "),
            };
            void Say(string folder, Func<(string Before, string After), string> text)
            {
                using (SpeechRecord record = SpeechRecord.In(Path.Combine(_scratch.Path, folder))!)
                {
                    for (int pair = 0; pair < pairs.Length; pair++)
                    {
                        new FakeScreenReader(record).Announce(pair + ": " + text(pairs[pair]));
                    }
                }
            }

            Say("before", pair => pair.Before);
            Say("again", pair => pair.Before);
            Say("after", pair => pair.After);

            Assert.Equal((0, $"Equal: 1 class, {pairs.Length} stand-ins, {pairs.Length} lines.\n"), Compare("before", "again"));

            (int exitCode, string output) = Compare();
            Assert.Equal(1, exitCode);
            Assert.All(
                Enumerable.Range(0, pairs.Length),
                pair => Assert.Equal(2, output.Split('\n').Count(line => line.Contains($"announce, Normal: '{pair}: "))));

            // What no eye would tell apart on a screen is shown by its number.
            Assert.Contains("1 before  announce, Normal: '3: a row'\n", output);
            Assert.Contains("1 after   announce, Normal: '3: a\\xa0row'\n", output);
        }
    }
}
