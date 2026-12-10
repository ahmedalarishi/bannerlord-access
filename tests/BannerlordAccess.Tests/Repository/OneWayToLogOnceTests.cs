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
    /// remembers a line already written.
    /// </summary>
    public class OneWayToLogOnceTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly Regex OwnMemory = new Regex(
            @"^\s*(?:private|internal|protected|public)\b[^=;(]*\b(?:bool|int|HashSet<string>)\s+_?\w*(?:[Ll]ogged|[Ww]arned)\w*\s*[;=]");

        /// <summary>The fields in a piece of code that remember a line already written, each as its line.</summary>
        internal static IEnumerable<string> OwnMemoriesIn(string code)
        {
            return code.Replace("\r\n", "\n").Split('\n')
                .Where(line => OwnMemory.IsMatch(line))
                .Select(line => line.Trim());
        }

        [Fact]
        public void No_class_keeps_a_memory_of_its_own_of_the_lines_it_wrote()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("src/BannerlordAccess/", StringComparison.Ordinal))
                .ToList();
            Assert.True(files.Count >= 200, $"Only {files.Count} source files of the mod were found.");

            Problems.AssertNone(files.SelectMany(name => OwnMemoriesIn(File.ReadAllText(RepositoryTree.FullPath(Root, name)))
                .Select(field => $"{name}: {field} keeps a memory of its own. Write the line through LogOnce: the log's DebugOnce, WarnOnce or ErrorOnce for the session, or a LogOnce of the class's own for a shorter time.")));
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
