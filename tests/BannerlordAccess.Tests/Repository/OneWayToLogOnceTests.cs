using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// A line that is written once goes through the one memory for it, <c>LogOnce</c> (round
    /// 132). Before it, 18 flags and 5 sets in 14 files did the same by hand, each with its own
    /// limit or none. A pattern, not a proof: it finds a field whose name says that it
    /// remembers a line already written. "Said" is said of speech as well as of the log, so a
    /// field of such a name counts by what is done where it is set (round 169).
    /// </summary>
    public class OneWayToLogOnceTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly Regex OwnMemory = new Regex(
            @"^\s*(?:private|internal|protected|public)\b[^=;(]*\b(?:bool|int|HashSet<string>)\s+_?\w*(?:[Ll]ogged|[Ww]arned)\w*\s*[;=]");

        /// <summary>A field whose name says that something was said, into the log or aloud.</summary>
        private static readonly Regex MemoryOfWhatWasSaid = new Regex(
            @"^\s*(?:private|internal|protected|public)\b[^=;(]*\b(?:bool|int|HashSet<string>)\s+(?<name>\w*[Ss]aid\w*)\s*[;=]");

        private static readonly Regex WritesIntoTheLog = new Regex(@"\b_?[Ll]og\??\.(?:Debug|Info|Warn|Error)\(");

        /// <summary>The speech itself, and the names the mod's own ways to it begin with.</summary>
        private static readonly Regex SaysAloud = new Regex(@"\b(?:Announce|Say)\w*\(");

        /// <summary>The fields in a piece of code that remember a line already written, each as its line.</summary>
        internal static IEnumerable<string> OwnMemoriesIn(string code)
        {
            string[] lines = code.Replace("\r\n", "\n").Split('\n');
            return lines
                .Where(line => OwnMemory.IsMatch(line)
                    || (MemoryOfWhatWasSaid.Match(line) is { Success: true } field && IsForTheLog(field.Groups["name"].Value, lines)))
                .Select(line => line.Trim());
        }

        /// <summary>Whether a field is set in a block that writes into the log and says nothing aloud.</summary>
        private static bool IsForTheLog(string field, string[] lines)
        {
            var isSet = new Regex(@"\b" + field + @"(?:\s*=\s*true\b|\+\+|\.Add\()");
            return Enumerable.Range(0, lines.Length)
                .Where(at => isSet.IsMatch(lines[at]))
                .Select(at => BlockAround(lines, at))
                .Any(block => block.Any(line => WritesIntoTheLog.IsMatch(line)) && !block.Any(line => SaysAloud.IsMatch(line)));
        }

        /// <summary>The innermost block a line stands in, with the blocks inside it: the lines around it that are set in as far, or farther.</summary>
        private static List<string> BlockAround(string[] lines, int at)
        {
            int SetIn(string line) => line.Length - line.TrimStart().Length;
            bool IsInside(string line) => line.Trim().Length == 0 || SetIn(line) >= SetIn(lines[at]);
            return lines.Take(at).Reverse().TakeWhile(IsInside).Concat(lines.Skip(at).TakeWhile(IsInside)).ToList();
        }

        [Fact]
        public void No_class_keeps_a_memory_of_its_own_of_the_lines_it_wrote()
        {
            List<string> files = RepositoryTree.ModSourceFiles(Root);

            Problems.AssertNone(files.SelectMany(name => OwnMemoriesIn(File.ReadAllText(RepositoryTree.FullPath(Root, name)))
                .Select(field => $"{name}: {field} keeps a memory of its own. Write the line through LogOnce: the log's DebugOnce, InfoOnce, WarnOnce or ErrorOnce for the session, or a LogOnce of the class's own for a shorter time.")));
        }

        // ---- the pattern finds one ----

        [Theory]
        [InlineData("        private bool _tickFailureLogged;")]
        [InlineData("        private static bool _failureLogged;")]
        [InlineData("        private int _soundWatchdogFailureLogged;")]
        [InlineData("        private bool _lossLogged;")]
        [InlineData("        private readonly HashSet<string> _warnedOf = new HashSet<string>(StringComparer.OrdinalIgnoreCase);")]
        [InlineData("        private readonly HashSet<string> _positionlessLogged = new HashSet<string>();")]
        [InlineData("        private static readonly HashSet<string> LoggedPrompts = new HashSet<string>(StringComparer.Ordinal);")]
        public void A_field_that_remembers_a_line_written_is_found(string line)
        {
            Assert.Single(OwnMemoriesIn(line));
        }

        /// <summary>A class with this field that does these things the first time, and in any case writes a line and speaks one afterwards.</summary>
        private static string AClass(string field, params string[] theFirstTime) => string.Join("\n", new[]
        {
            "        " + field,
            string.Empty,
            "        internal void Tick(string name)",
            "        {",
            "            if (IsTheFirst(name))",
            "            {",
        }
        .Concat(theFirstTime.Select(line => "                " + line))
        .Concat(new[]
        {
            "            }",
            string.Empty,
            "            _log.Debug(name);",
            "            _speech.Announce(name);",
            "        }",
        }));

        [Theory]
        [InlineData("private bool _openingSaid;", "_openingSaid = true;", "_log.Info(\"It is opened.\");")]
        [InlineData("private static int _failuresSaid;", "Log?.Warn(\"It failed.\");", "_failuresSaid++;")]
        [InlineData("private readonly HashSet<string> _saidOf = new HashSet<string>();", "if (_saidOf.Add(name))", "{", "    log.Error(name);", "}")]
        public void A_field_that_remembers_what_was_said_is_found_where_it_was_said_into_the_log(string field, params string[] theFirstTime)
        {
            Assert.Equal(new[] { field }, OwnMemoriesIn(AClass(field, theFirstTime)));
        }

        [Theory]
        [InlineData("private bool _slowOpeningSaid;", "_slowOpeningSaid = true;", "_log.Warn(\"It is slow.\");", "_speech.Announce(\"It is slow.\");")]
        [InlineData("private bool _openingSaid;", "_openingSaid = true;", "_log.Info(\"It is opened.\");", "SayWhatIsOpen(name);")]
        [InlineData("private bool _saidThatItIsNotReady;", "_saidThatItIsNotReady = true;", "refusal = NotReadyYet;")]
        [InlineData("private bool _openingSaid;", "_openingSaid = false;", "_log.Info(\"It is opened.\");")]
        [InlineData("private const int LinesSaidAtOnce = 5;", "_log.Info(\"It is opened.\");")]
        public void One_that_remembers_what_was_said_aloud_is_not(string field, params string[] theFirstTime)
        {
            Assert.Empty(OwnMemoriesIn(AClass(field, theFirstTime)));
        }

        [Theory]
        [InlineData("        private readonly LogOnce _once;")]
        [InlineData("            bool logged = true;")]
        [InlineData("        private bool _speechInitialized;")]
        [InlineData("        // private bool _tickFailureLogged; was the old way")]
        public void Anything_else_is_not(string line)
        {
            Assert.Empty(OwnMemoriesIn(line));
        }
    }
}
