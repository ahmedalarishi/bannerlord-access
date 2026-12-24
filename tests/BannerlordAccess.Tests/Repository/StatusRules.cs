using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// What the status and the field-test files have to keep to against each other
    /// (round 169), as functions that take texts and hand back what is wrong. Every session
    /// loads the status and the owner reads it, so it counts what awaits a test in the
    /// game and lists nothing by round: a list kept by hand goes stale without a sign. The
    /// field-test files are the one home of what is open. Each item's line ends with the
    /// rounds that built or changed it, so that a list by round can be made from the files
    /// themselves (tools/dev/field-tests-by-round.py).
    /// </summary>
    internal static class StatusRules
    {
        private const string CountedForm = "\"Not verified in the game yet: 297 items of the field tests, the oldest from round 61.\"";

        private const string NameRemedy = "An item that was confirmed, or a question that was answered, leaves the status in the same round. "
            + "F1 to F12 are read as keys there, so the status cannot name an item by one of those names.";

        private static readonly Regex ItemLine = new Regex(@"^- \*\*([A-Z]+\d+)\.\*\*.*$", RegexOptions.Multiline);
        private static readonly Regex RoundsAtTheEnd = new Regex(@"\[(\d+(?:, \d+)*)\][ \t]*$");
        private static readonly Regex Counted = new Regex(@"Not verified in the game yet: (\d+) items of the field tests, the oldest from round (\d+)\.");
        private static readonly Regex Range = new Regex(@"\b([A-Z]+)(\d+) to \1(\d+)\b");
        private static readonly Regex ShortName = new Regex(@"\b[A-Z]+\d+\b");
        private static readonly Regex FunctionKey = new Regex(@"^F(?:[1-9]|1[0-2])$");
        private static readonly Regex ListByRound = new Regex(
            @"^[ \t]*(?:[-*][ \t]+|\d+\.[ \t]+)?Rounds?[ \t]+\d+(?:(?:,[ \t]*|[ \t]+to[ \t]+|[ \t]+and[ \t]+)\d+)*[ \t]*:");

        /// <summary>The items of the field-test files, in the files' order. A file is a name with its text.</summary>
        public static IReadOnlyList<FieldTestItem> Items(IEnumerable<KeyValuePair<string, string>> fieldTests)
        {
            var items = new List<FieldTestItem>();
            foreach (KeyValuePair<string, string> file in fieldTests)
            {
                foreach (Match line in ItemLine.Matches(file.Value.Replace("\r\n", "\n")))
                {
                    Match rounds = RoundsAtTheEnd.Match(line.Value);
                    int[] numbers = rounds.Success
                        ? rounds.Groups[1].Value.Split(new[] { ", " }, StringSplitOptions.None).Select(Number).ToArray()
                        : Array.Empty<int>();
                    items.Add(new FieldTestItem(line.Groups[1].Value, file.Key, numbers));
                }
            }

            return items;
        }

        /// <summary>The short names of the questions that await the owner's word.</summary>
        public static IReadOnlyList<string> Questions(string openQuestions)
        {
            return ItemLine.Matches(openQuestions.Replace("\r\n", "\n")).Cast<Match>().Select(line => line.Groups[1].Value).ToList();
        }

        /// <summary>The items whose line does not end with its rounds. Without them an item cannot be counted by round.</summary>
        public static IReadOnlyList<string> ProblemsOfRounds(IEnumerable<FieldTestItem> items)
        {
            return items
                .Where(item => item.Rounds.Count == 0)
                .Select(item => $"{item.File}: the line of {item.Name} does not end with the rounds that built or changed it, in square brackets, "
                    + "as in \"[165]\" or \"[118, 154]\". What awaits a test is counted by round from there.")
                .ToList();
        }

        /// <summary>
        /// What is wrong with the status's one line that counts what awaits a test: it is not
        /// there, it is there twice, or it does not say what the field-test files hold.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfTheCount(string status, IReadOnlyCollection<FieldTestItem> items)
        {
            MatchCollection counted = Counted.Matches(status);
            if (counted.Count != 1)
            {
                return new[] { $"The status says {counted.Count} times how many items await a test in the game. It says so once, in the form {CountedForm}" };
            }

            int oldest = items.Where(item => item.Rounds.Count > 0).Select(item => item.LastRound).DefaultIfEmpty(0).Min();
            string said = $"{counted[0].Groups[1].Value} items of the field tests, the oldest from round {counted[0].Groups[2].Value}";
            string held = $"{items.Count} items of the field tests, the oldest from round {oldest}";
            return said == held
                ? Array.Empty<string>()
                : new[] { $"The status counts {said}. The field-test files hold {held}. An item that comes or goes changes the count in the same commit: tools/dev/field-tests-by-round.py counts them." };
        }

        /// <summary>
        /// The short names in the status that stand for nothing open. A name there is an item
        /// of the field tests or a question that awaits the owner's word, and "P73 to P76" is
        /// each name from the first to the last. F1 to F12 are keys: an item and a key of one
        /// name cannot be told apart by ear, so the status gives those names to the keys.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfNames(string status, ICollection<string> open)
        {
            var problems = new List<string>();
            string rest = Range.Replace(status, range =>
            {
                int first = Number(range.Groups[2].Value);
                int last = Number(range.Groups[3].Value);
                if (last <= first)
                {
                    problems.Add($"The status names \"{range.Value}\", which does not run from a smaller number to a larger one.");
                    return string.Empty;
                }

                List<string> closed = Enumerable.Range(first, last - first + 1)
                    .Select(number => range.Groups[1].Value + number.ToString(CultureInfo.InvariantCulture))
                    .Where(name => !Stands(name, open))
                    .ToList();
                if (closed.Count > 0)
                {
                    problems.Add($"The status names \"{range.Value}\", and of these {string.Join(", ", closed)} "
                        + $"{(closed.Count == 1 ? "is" : "are")} no open item of the field tests and no open question. {NameRemedy}");
                }

                return string.Empty;
            });

            problems.AddRange(ShortName.Matches(rest).Cast<Match>()
                .Select(name => name.Value)
                .Distinct()
                .Where(name => !Stands(name, open))
                .Select(name => $"The status names {name}, which is no open item of the field tests and no open question. {NameRemedy}"));
            return problems;
        }

        /// <summary>
        /// The lines of the status that begin as a list by round does: "Round" or "Rounds",
        /// numbers, and a colon. Such a list is what the count took the place of.
        /// </summary>
        public static IReadOnlyList<string> ProblemsOfListsByRound(string status)
        {
            return status.Replace("\r\n", "\n").Split('\n')
                .Select((line, index) => new { Line = line, Number = index + 1 })
                .Where(line => ListByRound.IsMatch(line.Line))
                .Select(line => $"The status's line {line.Number} begins with a round's number and a colon, as a list by round does. "
                    + "The status counts what is open, and tools/dev/field-tests-by-round.py lists it by round.")
                .ToList();
        }

        /// <summary>What to do about a status with more lines than it may have, or null.</summary>
        public static string? ProblemOfLines(string status)
        {
            int lines = status.Replace("\r\n", "\n").TrimEnd('\n').Split('\n').Length;
            return lines <= DocumentRules.StatusLines
                ? null
                : $"The status has {lines} lines, more than {DocumentRules.StatusLines}. {DocumentRules.StatusRemedy}";
        }

        private static bool Stands(string name, ICollection<string> open)
        {
            return FunctionKey.IsMatch(name) || open.Contains(name);
        }

        private static int Number(string digits)
        {
            return int.Parse(digits, CultureInfo.InvariantCulture);
        }
    }

    /// <summary>One item of the field tests: its short name, its file, and the rounds its line ends with.</summary>
    internal sealed class FieldTestItem
    {
        public FieldTestItem(string name, string file, IReadOnlyList<int> rounds)
        {
            Name = name;
            File = file;
            Rounds = rounds;
        }

        /// <summary>The short name, such as "S4".</summary>
        public string Name { get; }

        /// <summary>The field-test file that holds the item.</summary>
        public string File { get; }

        /// <summary>The rounds the item's line ends with; none where it ends with none.</summary>
        public IReadOnlyList<int> Rounds { get; }

        /// <summary>The round that last touched the item.</summary>
        public int LastRound => Rounds.Max();
    }
}
