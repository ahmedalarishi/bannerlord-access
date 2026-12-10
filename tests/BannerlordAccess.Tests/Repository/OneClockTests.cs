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
    /// The mod has one clock (round 132): the start makes one system clock and hands it to
    /// everything that waits or counts time, so each of them runs under the tests with a
    /// clock the test sets. Before, the start made seven, and the scene's behavior, the horse's
    /// turn and the options check read the time of day themselves. A measurement of how long
    /// something took is no reading of the time, and stays with its stopwatch. A pattern over
    /// the source, not a proof.
    /// </summary>
    public class OneClockTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>The files that read the time of day themselves, with the reason.</summary>
        private static readonly IReadOnlyDictionary<string, string> Readers = new Dictionary<string, string>
        {
            ["src/BannerlordAccess/Services/SystemClock.cs"] = "the one clock itself",
            ["src/BannerlordAccess/Services/FileLogSink.cs"] = "a log line's stamp is the local time of day, for a person who reads the log beside their own clock",
        };

        private static readonly Regex TimeOfDay = new Regex(@"\bDateTime(?:Offset)?\.(?:UtcNow|Now|Today)\b");
        private static readonly Regex ClockMade = new Regex(@"\bnew\s+(?:[\w.]+\.)?SystemClock\s*\(");

        /// <summary>The lines of a piece of code that read the time of day themselves.</summary>
        internal static IEnumerable<string> TimeReadsIn(string code) => CodeLines(code).Where(line => TimeOfDay.IsMatch(line));

        /// <summary>How many system clocks a piece of code makes.</summary>
        internal static int ClocksMadeIn(string code) => CodeLines(code).Sum(line => ClockMade.Matches(line).Count);

        private static IEnumerable<string> CodeLines(string code) => code.Replace("\r\n", "\n").Split('\n')
            .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            .Select(line => line.Trim());

        private static List<string> SourceFiles()
        {
            List<string> files = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("src/BannerlordAccess/", StringComparison.Ordinal))
                .ToList();
            Assert.True(files.Count >= 200, $"Only {files.Count} source files of the mod were found.");
            return files;
        }

        [Fact]
        public void Only_the_clock_reads_the_time_of_day_and_the_places_listed_with_a_reason()
        {
            List<string> files = SourceFiles();
            var reads = files.ToDictionary(name => name, name => TimeReadsIn(File.ReadAllText(RepositoryTree.FullPath(Root, name))).ToList());

            Problems.AssertNone(reads.Where(file => file.Value.Count > 0 && !Readers.ContainsKey(file.Key))
                .SelectMany(file => file.Value.Select(line => $"{file.Key}: {line} reads the time of day. Take the clock that is handed over, so a test can set it."))
                .Concat(Readers.Keys.Where(name => !reads.TryGetValue(name, out List<string>? lines) || lines.Count == 0)
                    .Select(name => $"{name} is listed as reading the time of day, and no longer does: take it off the list.")));
        }

        [Fact]
        public void The_mod_makes_one_system_clock()
        {
            List<string> makers = SourceFiles()
                .SelectMany(name => Enumerable.Repeat(name, ClocksMadeIn(File.ReadAllText(RepositoryTree.FullPath(Root, name)))))
                .ToList();

            Assert.True(makers.Count == 1, $"The mod makes {makers.Count} system clocks, in: {string.Join(", ", makers)}. The start makes one and hands it over.");
        }

        // ---- the patterns find one ----

        [Theory]
        [InlineData("            _session.Begin(towardX, towardY, DateTime.UtcNow);")]
        [InlineData("        private DateTime _courseCostLoggedAt = DateTime.UtcNow;")]
        [InlineData("            string stamp = DateTime.Now.ToString(\"HH:mm\");")]
        [InlineData("            DateTime day = System.DateTime.Today;")]
        [InlineData("            var at = DateTimeOffset.UtcNow;")]
        public void A_read_of_the_time_of_day_is_found(string line)
        {
            Assert.Single(TimeReadsIn(line));
        }

        [Theory]
        [InlineData("            DateTime now = _clock.UtcNow;")]
        [InlineData("            if (_optionsCheckCloseAt == DateTime.MinValue)")]
        [InlineData("            // DateTime.UtcNow was read here before round 132.")]
        [InlineData("        DateTime UtcNow { get; }")]
        [InlineData("            long started = Stopwatch.GetTimestamp();")]
        public void Anything_else_is_no_read_of_the_time(string line)
        {
            Assert.Empty(TimeReadsIn(line));
        }

        [Theory]
        [InlineData("        private readonly IClock _clock = new SystemClock();", 1)]
        [InlineData("                var scheduler = new NarrationScheduler(new SystemClock(), TimeSpan.FromMilliseconds(500));", 1)]
        [InlineData("            var clock = new Services.SystemClock ();", 1)]
        [InlineData("            Use(new SystemClock(), new SystemClock());", 2)]
        [InlineData("            // new SystemClock() was made seven times before round 132.", 0)]
        [InlineData("    public sealed class SystemClock : IClock", 0)]
        public void A_clock_made_is_counted(string line, int count)
        {
            Assert.Equal(count, ClocksMadeIn(line));
        }
    }
}
