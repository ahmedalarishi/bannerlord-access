using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;
using Xunit.Abstractions;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// How long a run of the tests takes is another number each time, and so no test can hold it. How
    /// many programs the tests and their scripts start was the same number in every run of one state
    /// on the development machine, from Git Bash and from PowerShell, and each start costs time
    /// (round 171). So these are counted, each by its name.
    ///
    /// Counted is what four of them start: the test program, a Python, a PowerShell, and the
    /// project's own privacy program, which asks git much. What a program brings along by itself is
    /// not counted: the console that Windows gives it, and what git, a shell or .NET starts for its
    /// own work. That is another number with another version of them. Nor is a Python that a Python
    /// starts: where Python has a launcher in front of it, each start would be two.
    ///
    /// A program that was gone before anybody could look at it is left out. So a busy computer can
    /// make the number smaller and never larger.
    /// </summary>
    [Collection(CountedLastCollection.Name)]
    public sealed class ProgramsOfARunTests
    {
        private const string AnyOther = "any other";

        private const string Python = "python";

        private static readonly string PrivacyProgram = typeof(GitRepository).Assembly.GetName().Name.ToLowerInvariant();

        private static readonly string[] Askers = { ProgramsOfARun.TheTests, Python, "powershell", PrivacyProgram };

        /// <summary>
        /// A whole run, as it was counted in round 172. A number goes up only with a reason, and the
        /// reason stands here beside it.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, int> Counted = new Dictionary<string, int>
        {
            // 59 of git and 4 of Python are the scrub's: its tests write a small history twice, before
            // and after, and hold both checks of a copy to it. Those checks read each history by git,
            // and they stand before the one step that nobody can take back.
            ["git"] = 364,
            [Python] = 16,
            ["powershell"] = 16,
            [AnyOther] = 10,
        };

        private readonly ITestOutputHelper _output;

        public ProgramsOfARunTests(ITestOutputHelper output)
        {
            _output = output;
        }

        /// <summary>The name without a version, which some have in the name of Python's file.</summary>
        private static string Plain(string name) => name.StartsWith(Python, StringComparison.Ordinal) ? Python : name;

        private static IEnumerable<ProgramsOfARun.StartedProgram> AskedFor(IEnumerable<ProgramsOfARun.StartedProgram> started) =>
            started.Select(one => new ProgramsOfARun.StartedProgram(Plain(one.Name), Plain(one.By)))
                .Where(one => Askers.Contains(one.By) && one.Name != ProgramsOfARun.Unknown && one.Name != "conhost" && !(one.Name == Python && one.By == Python));

        /// <summary>A line for each name that was started more often than it was counted, with a tenth and three more as the room for a few new tests.</summary>
        private static IEnumerable<string> Grown(IReadOnlyDictionary<string, int> counted, IEnumerable<string> started)
        {
            ILookup<string, string> byName = started.ToLookup(name => counted.ContainsKey(name) ? name : AnyOther);
            return counted
                .Where(one => byName[one.Key].Count() > one.Value + one.Value / 10 + 3)
                .Select(one => one.Key + ": started " + byName[one.Key].Count() + " times, and " + one.Value + " times when it was last counted.");
        }

        /// <summary>A run of a few classes alone starts fewer. The whole list can be read with the logger "console;verbosity=detailed".</summary>
        [Fact]
        public void The_tests_and_their_scripts_start_no_more_programs_than_there_is_a_reason_for()
        {
            IReadOnlyList<ProgramsOfARun.StartedProgram> started = ProgramsOfARun.UntilNow();
            ProgramsOfARun.StartedProgram[] asked = AskedFor(started).ToArray();
            string list = "The tests of this run and their scripts started: "
                + string.Join(", ", asked.GroupBy(one => one.ToString()).OrderByDescending(same => same.Count()).Select(same => same.Count() + " " + same.Key))
                + ". Of all " + started.Count + " programs " + started.Count(one => one.Name == ProgramsOfARun.Unknown) + " were gone before anybody could look at them.";
            _output.WriteLine(list);

            string[] grown = Grown(Counted, asked.Select(one => one.Name)).ToArray();

            Assert.True(
                grown.Length == 0,
                string.Join(Environment.NewLine, grown) + Environment.NewLine
                + "Run the commit before this one. If it fails there too, the computer has changed, and the numbers are counted anew. If it passes there, the tests"
                + " have grown. Each start costs every run, here and before every push. Let the cases of a class share one repository, and one program that answers"
                + " them all; .claude/rules/tests.md says how. A number goes up in ProgramsOfARunTests, only with a reason beside it." + Environment.NewLine + list);
        }

        [Fact]
        public void What_grew_is_named_with_both_numbers_and_a_name_that_nobody_counted_is_any_other()
        {
            var counted = new Dictionary<string, int> { ["git"] = 100, ["python"] = 2, [AnyOther] = 0 };
            IEnumerable<string> Started(int git, int python, int xcopy) =>
                Enumerable.Repeat("git", git).Concat(Enumerable.Repeat("python", python)).Concat(Enumerable.Repeat("xcopy", xcopy));

            Assert.Empty(Grown(counted, Started(113, 5, 3)));
            Assert.Equal(
                new[]
                {
                    "git: started 114 times, and 100 times when it was last counted.",
                    "python: started 6 times, and 2 times when it was last counted.",
                    "any other: started 4 times, and 0 times when it was last counted.",
                },
                Grown(counted, Started(114, 6, 4)));
        }

        [Fact]
        public void Counted_is_what_the_tests_and_their_scripts_ask_for_and_not_what_that_brings_along()
        {
            ProgramsOfARun.StartedProgram Told(string name, string by) => new ProgramsOfARun.StartedProgram(name, by);

            Assert.Equal(
                new[] { "git by the tests", "python by the tests", "git by python", "powershell by powershell", "git by " + PrivacyProgram },
                AskedFor(new[]
                {
                    Told("git", ProgramsOfARun.TheTests),
                    Told("conhost", ProgramsOfARun.TheTests),
                    Told("git", "git"),
                    Told("sh", "git"),
                    Told("python", ProgramsOfARun.TheTests),
                    Told("python3.13", "python"),
                    Told("git", "python3.13"),
                    Told("powershell", "powershell"),
                    Told("git", PrivacyProgram),
                    Told("git", ProgramsOfARun.Unknown),
                    Told(ProgramsOfARun.Unknown, ProgramsOfARun.TheTests),
                }).Select(one => one.ToString()));
        }

        /// <summary>
        /// A count that misses what a script starts would let the time creep back in through the
        /// scripts. And a short program can have ended before anybody looks at it: here one is looked
        /// at once more after its end.
        /// </summary>
        [Fact]
        public void A_program_that_another_one_starts_is_told_and_one_that_has_ended_still_has_its_name()
        {
            int before = ProgramsOfARun.UntilNow().Count;

            // Git starts a shell for such a name, and the shell starts git once more.
            var question = new ProcessStartInfo("git", "-c \"alias.one-more=!git --version\" one-more")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            };
            using (Process git = Process.Start(question)!)
            using (Process tests = Process.GetCurrentProcess())
            {
                Assert.True(git.WaitForExit(60000), "Git did not finish within 60 seconds.");
                Assert.StartsWith("git version", git.StandardOutput.ReadToEnd());
                Assert.Equal("git by the tests", ProgramsOfARun.LookAt(git.Id, new Dictionary<int, string> { [tests.Id] = ProgramsOfARun.TheTests }).ToString());
            }

            ProgramsOfARun.StartedProgram[] started = ProgramsOfARun.UntilNow().Skip(before).ToArray();
            Assert.Contains(started, one => one.Name == "git" && one.By == ProgramsOfARun.TheTests);
            Assert.Contains(started, one => one.By == "git");
        }
    }
}
