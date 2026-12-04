using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Audio;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// A test that times something by the clock runs alone, after the others (round 116): the
    /// collection it belongs to is kept out of the parallel run, and every test file that starts
    /// a stopwatch names that collection. Beside the other classes, the clock also counts the
    /// time a test waits for the processor.
    /// </summary>
    public class TimedAloneTests
    {
        private const string Membership = "[Collection(TimedAloneCollection.Name)]";

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>The files that start a stopwatch and do not name the collection that runs alone.</summary>
        internal static IEnumerable<string> TimedAmongTheOthers(IEnumerable<(string Name, string Text)> files)
        {
            return files
                .Where(file => (file.Text.Contains("Stopwatch.StartNew(") || file.Text.Contains("new Stopwatch("))
                    && !file.Text.Contains(Membership))
                .Select(file => file.Name);
        }

        [Fact]
        public void The_collection_that_runs_alone_is_kept_out_of_the_parallel_run()
        {
            CollectionDefinitionAttribute definition = typeof(TimedAloneCollection).GetCustomAttribute<CollectionDefinitionAttribute>()!;

            Assert.True(definition.DisableParallelization);
        }

        [Fact]
        public void Every_test_that_times_by_the_clock_runs_alone()
        {
            List<(string Name, string Text)> tests = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("tests/", StringComparison.Ordinal))
                .Select(name => (name, File.ReadAllText(RepositoryTree.FullPath(Root, name))))
                .ToList();

            // A renamed stopwatch call must not pass as "nothing is timed".
            Assert.Contains(tests, test => test.Text.Contains("Stopwatch.StartNew(") && test.Text.Contains(Membership));

            Assert.Empty(TimedAmongTheOthers(tests));
        }

        [Theory]
        [InlineData("var clock = Stopwatch.StartNew();", true)]
        [InlineData("var clock = new Stopwatch(); clock.Start();", true)]
        [InlineData("[Collection(TimedAloneCollection.Name)] var clock = Stopwatch.StartNew();", false)]
        [InlineData("long ticks = 5 * Stopwatch.Frequency;", false)]
        public void A_stopwatch_outside_the_collection_is_named(string text, bool named)
        {
            Assert.Equal(named, TimedAmongTheOthers(new[] { ("tests/Sample.cs", text) }).Any());
        }
    }
}
