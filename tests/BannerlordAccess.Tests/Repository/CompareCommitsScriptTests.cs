using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// <c>tools/compare-commits.ps1</c> reads a round's commits before a push, and names the files
    /// that several of them change and the runs of added lines that stand in more than one place
    /// (round 169). It has no pass or fail, so what it leaves out nobody looks for. Here it reads
    /// a small repository whose rounds were made for these tests. One PowerShell process asks in
    /// every case, once for the class.
    /// </summary>
    public sealed class CompareCommitsScriptTests : IClassFixture<CompareCommitsScriptTests.Comparisons>
    {
        private const string NoFile = "No file is changed by more than one commit.";
        private const string NoRun = "No repeated added lines (runs of 4 or more).";

        private readonly Comparisons _made;

        public CompareCommitsScriptTests(Comparisons made) => _made = made;

        /// <summary>The small repository's rounds, and what the script said of each.</summary>
        public sealed class Comparisons
        {
            /// <summary>Four lines in a row: as many as make a repeat.</summary>
            private const string Wall = "The wall is high.\nThe wall is long.\nThe wall is old.\nThe wall is grey.\n";

            /// <summary>Three lines that count. Before and between them stands one of each kind that does not.</summary>
            private const string Gate =
                "using System;\nusing static System.Math;\nThe gate is open.\nusing Stone = System.String;\n\nThe gate is wide.\nnamespace Castles;\n    {\n    try\nThe gate is new.\n";

            private const string Yard = "The yard is wide.\nThe yard is dry.\nThe yard is old.\nThe yard is full.\n";

            private const string Mark = "== case: ";

            /// <summary>Says what a run of the script says, a letter outside ASCII by its number: no code page has all of them.</summary>
            private const string Driver = @"$ErrorActionPreference = 'Stop'
foreach ($line in [System.IO.File]::ReadAllLines($env:BLA_CASES)) {
    $name, $script, $words = $line -split '\|'
    $given = @{}
    foreach ($word in @($words | Where-Object { $_ })) {
        $key, $value = $word -split '=', 2
        $given[$key] = $value
    }
    try {
        & $script @given | ForEach-Object { [regex]::Replace($_, '[^ -~]', { '<' + [int][char]$args[0].Value + '>' }) }
    }
    catch { 'THROWN: ' + $_ }
    '== case: ' + $name
}
exit 0
";

            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private readonly Dictionary<string, string> _commits = new Dictionary<string, string>();
            private readonly Dictionary<string, string[]> _said = new Dictionary<string, string[]>();

            public Comparisons()
            {
                using var scratch = new ManyScriptsFolder("compare-commits");
                var castle = new SmallRepository(scratch.File("castle"));
                void Commit(string subject, params (string File, string? Text)[] files) => _commits.Add(subject, castle.Commit(subject, files));

                // A machine may have told its git to color all that it writes.
                castle.Git.Run("config", "color.ui", "always");
                Commit("Round 6: the start", ("towers.txt", "The tower is round.\n"), ("ground.txt", "The ground is flat.\n" + Yard), ("apart.txt", "The well is deep.\n"));

                Commit("Round 7: the walls", ("walls.txt", Wall), ("moat.txt", "The moat is deep.\n"));
                Commit("Round 7: the towers", ("towers.txt", "The tower is round.\n    " + Wall.Replace("\n", "\n    ")), ("moat.txt", "The moat is wide.\n"));

                Commit("Round 8: the gate", ("gate.cs", Gate));
                Commit("Round 8: the door", ("door.cs", Gate));

                // Four lines move from one file to another, five in a row are the same, and four that
                // stand together in one file stand in two places in another.
                Commit(
                    "Round 9: the yard",
                    ("ground.txt", "The ground is flat.\n"),
                    ("yard.txt", Yard),
                    ("rain.txt", string.Concat(Enumerable.Repeat("It rains on the yard.\n", 5))),
                    ("well.txt", "The well is old.\nThe well is cold.\nThe well is round.\nThe well is small.\n"),
                    ("apart.txt", "The well is old.\nThe well is cold.\nThe well is deep.\nThe well is round.\nThe well is small.\n"));

                string hall = LongLine + "\nThe hall is dark.\nThe hall is cold.\nThe hall is loud.\n";
                Commit("Round 10: the hall", ("hall.txt", hall + "The hall is full.\n" + hall));

                Commit(
                    "Round 11: the cellar",
                    ("barrels.txt", "The cellar is dark.\nThe cellar is deep.\nThe cellar is cold.\nThe cellar is damp.\nThe cellar is full.\n"),
                    ("cheese.txt", "The cellar is dark.\nThe cellar is deep.\nThe cellar is cold.\nThe cellar is damp.\n"),
                    ("wine.txt", "The cellar is deep.\nThe cellar is cold.\nThe cellar is damp.\nThe cellar is full.\n"));

                // The lines of "changes.txt" become heads of files that are none: each of the last two
                // commits takes one of the first kind out, and puts one of the second kind in.
                string plan = string.Concat(Enumerable.Range(1, 10).Select(line => "Line " + line + " of the plan.\n"));
                Commit(
                    "Round 70: a first look",
                    ("plan.txt", plan),
                    ("tent.txt", "The tent is small.\n"),
                    (ManyScripts, "The flag is red.\n"),
                    ("changes.txt", "-- a/neither.txt\n-- a/neither.txt\n"));
                Commit(
                    AfterRound7,
                    ("plan.txt", null),
                    ("new-plan.txt", plan + "Line 11 of the plan.\n"),
                    ("tent.txt", null),
                    ("changes.txt", "-- a/neither.txt\n++ b/nor.txt\n"));
                Commit("Round 70: a third look", ("new-plan.txt", null), (ManyScripts, "The flag is blue.\n"), ("changes.txt", "++ b/nor.txt\n++ b/nor.txt\n"));

                castle.Git.Run("branch", "pushed", "HEAD~1");
                castle.Git.Run("branch", "--set-upstream-to=pushed", "main");
                castle.Git.Run("update-ref", "refs/original/refs/heads/pushed", "HEAD~3"); // git keeps such a name where a history was rewritten
                string script = Path.Combine(Root, "tools", "compare-commits.ps1");
                string itsOwn = scratch.File("castle", "tools", "compare-commits.ps1");
                File.Copy(script, itsOwn);

                // A second working folder of the repository, on a branch that nobody pushed.
                string beside = scratch.File("beside");
                castle.Git.Run("worktree", "add", "-q", "--no-track", "-b", "beside", beside);

                // More of them, each on a branch that follows "main" at a remote. The repository
                // remembers that this "main" has every commit, and at no remote it does.
                string Following(string remote, string address)
                {
                    castle.Git.Run("remote", "add", remote, address);
                    castle.Git.Run("update-ref", "refs/remotes/" + remote + "/main", "main");
                    castle.Git.Run("worktree", "add", "-q", "--no-track", "-b", remote, scratch.File(remote));
                    castle.Git.Run("config", "branch." + remote + ".remote", remote);
                    castle.Git.Run("config", "branch." + remote + ".merge", "refs/heads/main");
                    return scratch.File(remote);
                }

                string Bare(string repository)
                {
                    castle.Git.Run("init", "-q", "--bare", "-b", "main", scratch.File(repository));
                    return scratch.File(repository);
                }

                string older = Bare("older.git");
                castle.Git.Run("push", "-q", older, "main~2:refs/heads/main");
                castle.Git.Run("push", "-q", older, "main:refs/heads/side");
                var another = new SmallRepository(scratch.File("another"));
                another.Commit("Round 7: somebody else's", ("tent.txt", "The tent is far away.\n"));

                // name | script | its parameters
                string Ask(string name, params string[] words) => name + "|" + script + "|RepositoryPath=" + castle.Folder + "|" + string.Join("|", words);
                string[] cases =
                {
                    Ask("round 7", "Round=7"),
                    Ask("round 8", "Round=8"),
                    Ask("round 8, runs of three lines", "Round=8", "MinLines=3"),
                    Ask("round 9", "Round=9"),
                    Ask("round 10", "Round=10"),
                    Ask("round 11", "Round=11"),
                    Ask("a range", "Range=HEAD~3..HEAD"),
                    "nothing asked|" + itsOwn,
                    Ask("a round without commits", "Round=99"),
                    Ask("a range without commits", "Range=HEAD..HEAD"),
                    Ask("runs of one line", "Round=7", "MinLines=1"),
                    "no upstream|" + script + "|RepositoryPath=" + beside,
                    "a remote's branch|" + script + "|RepositoryPath=" + Following("behind", older),
                    "a remote without the branch|" + script + "|RepositoryPath=" + Following("fresh", Bare("fresh.git")),
                    "a remote with more|" + script + "|RepositoryPath=" + Following("ahead", another.Folder),
                    "a remote without an answer|" + script + "|RepositoryPath=" + Following("closed", "ext::nothing"), // git refuses this kind by itself
                    "no repository|" + script + "|Round=7|RepositoryPath=" + scratch.File("nowhere"),
                };

                // Git's own word on an error comes over the other output, and so at no certain place
                // among the script's. It is asked for in English, to be known and left out.
                var environment = new Dictionary<string, string> { ["LC_ALL"] = "C" };
                foreach (ScriptDriver.Ended one in ScriptDriver.Run(
                    scratch, "ask-all.ps1", Driver, cases, Mark, environment, 180000, "The script that compares commits, over a small repository"))
                {
                    _said.Add(one.Marked, one.Said.Where(line => !line.StartsWith("fatal: ", StringComparison.Ordinal)).ToArray());
                }
            }

            /// <summary>A subject that holds the beginning of another round's, though not at its own beginning.</summary>
            internal const string AfterRound7 = "Round 70: a second look, after Round 7: the walls";

            /// <summary>A name in letters of many scripts, and how the driver writes it.</summary>
            private const string ManyScripts = "flag-" + ManyScriptsFolder.Letters + ".txt";

            internal static string ManyScriptsAsSaid { get; } = string.Concat(ManyScripts.Select(letter => letter < 128 ? letter.ToString() : "<" + (int)letter + ">"));

            /// <summary>A line of more than the hundred letters that the report shows of one.</summary>
            internal static string LongLine { get; } = "The hall is " + string.Concat(Enumerable.Repeat("very ", 20)) + "long.";

            /// <summary>All that the script said in a case.</summary>
            internal string[] this[string name] => _said[name];

            /// <summary>What it said below the list of the commits, from the files on.</summary>
            internal string[] Found(string name) => _said[name].SkipWhile(line => line.Length > 0).Skip(1).ToArray();

            /// <summary>The line by which it names a commit.</summary>
            internal string Named(int number, string subject) => "  " + number + ". " + _commits[subject] + " " + subject;
        }

        [Fact]
        public void A_file_that_two_commits_change_and_a_run_of_lines_that_both_add_are_named()
        {
            Assert.Equal(
                new[]
                {
                    "Comparing 2 commits (the commits of round 7):",
                    _made.Named(1, "Round 7: the walls"),
                    _made.Named(2, "Round 7: the towers"),
                    string.Empty,
                    "Files changed by more than one commit: 1",
                    "  moat.txt: commits 1, 2",
                    string.Empty,
                    "Repeated added lines (runs of 4 or more): 1",
                    "  Repeat 1: 4 lines, in 2 places",
                    "    commit 1, walls.txt, lines 1 to 4",
                    "    commit 2, towers.txt, lines 2 to 5",
                    "    starts: The wall is high.",
                },
                _made["round 7"]);
        }

        /// <summary>Both commits of this round add the same three lines, which is one too few. The lines between the three do not make a run longer: they stand in every file of their kind.</summary>
        [Fact]
        public void A_round_with_nothing_repeated_or_too_little_is_said_to_have_nothing()
        {
            Assert.Equal(
                new[]
                {
                    "Comparing 2 commits (the commits of round 8):",
                    _made.Named(1, "Round 8: the gate"),
                    _made.Named(2, "Round 8: the door"),
                    string.Empty,
                    NoFile,
                    string.Empty,
                    NoRun,
                },
                _made["round 8"]);
        }

        [Fact]
        public void A_shorter_run_can_be_asked_for_and_its_place_is_told_by_the_lines_of_the_file()
        {
            Assert.Equal(
                new[]
                {
                    "Repeated added lines (runs of 3 or more): 1",
                    "  Repeat 1: 3 lines, in 2 places",
                    "    commit 1, gate.cs, lines 3 to 10",
                    "    commit 2, door.cs, lines 3 to 10",
                    "    starts: The gate is open.",
                },
                _made.Found("round 8, runs of three lines").Skip(2));
        }

        [Fact]
        public void Lines_that_moved_lines_that_are_all_the_same_and_lines_that_stand_apart_are_no_repeat()
        {
            Assert.Equal(new[] { "Comparing 1 commit (the commits of round 9):", _made.Named(1, "Round 9: the yard") }, _made["round 9"].Take(2));
            Assert.Equal(new[] { NoFile, string.Empty, NoRun }, _made.Found("round 9"));
        }

        [Fact]
        public void A_run_that_stands_twice_in_one_file_is_named()
        {
            Assert.Equal(
                new[]
                {
                    NoFile,
                    string.Empty,
                    "Repeated added lines (runs of 4 or more): 1",
                    "  Repeat 1: 4 lines, in 2 places",
                    "    commit 1, hall.txt, lines 1 to 4",
                    "    commit 1, hall.txt, lines 6 to 9",
                    "    starts: " + Comparisons.LongLine.Substring(0, 100) + "...",
                },
                _made.Found("round 10"));
        }

        /// <summary>The first file has five lines. The second has the first four of them, and the third the last four.</summary>
        [Fact]
        public void A_run_that_is_longer_or_shorter_elsewhere_names_the_places_it_shares_lines_with()
        {
            Assert.Equal(
                new[]
                {
                    "Repeated added lines (runs of 4 or more): 3",
                    "  Repeat 1: 5 lines",
                    "    commit 1, barrels.txt, lines 1 to 5",
                    "    shares lines with: commit 1, cheese.txt, lines 1 to 4",
                    "    shares lines with: commit 1, wine.txt, lines 1 to 4",
                    "    starts: The cellar is dark.",
                    "  Repeat 2: 4 lines",
                    "    commit 1, cheese.txt, lines 1 to 4",
                    "    shares lines with: commit 1, barrels.txt, lines 1 to 5",
                    "    starts: The cellar is dark.",
                    "  Repeat 3: 4 lines",
                    "    commit 1, wine.txt, lines 1 to 4",
                    "    shares lines with: commit 1, barrels.txt, lines 1 to 5",
                    "    starts: The cellar is deep.",
                },
                _made.Found("round 11").Skip(2));
        }

        /// <summary>
        /// A file that was deleted counts, and so does one under the name it had before. A line of
        /// a file that reads like the head of a change is no file, and a file that got a new name
        /// has not added its lines again.
        /// </summary>
        [Fact]
        public void Every_file_that_more_than_one_commit_touches_is_named_whatever_was_done_to_it()
        {
            Assert.Equal(
                new[]
                {
                    "Files changed by more than one commit: 5",
                    "  changes.txt: commits 1, 2, 3",
                    "  " + Comparisons.ManyScriptsAsSaid + ": commits 1, 3",
                    "  new-plan.txt: commits 2, 3",
                    "  plan.txt: commits 1, 2",
                    "  tent.txt: commits 1, 2",
                    string.Empty,
                    NoRun,
                },
                _made.Found("a range"));
        }

        /// <summary>
        /// With nothing asked, the commits are those that the branch lacks which this one follows, by
        /// that repository's own answer. What this folder remembers of a remote does not count: here
        /// it remembers that every remote has everything. Nor does a side branch of the same remote.
        /// </summary>
        [Fact]
        public void A_range_can_be_asked_for_and_with_nothing_asked_it_is_what_the_followed_branch_does_not_have()
        {
            Assert.Equal(
                new[]
                {
                    "Comparing 3 commits (the commits in HEAD~3..HEAD):",
                    _made.Named(1, "Round 70: a first look"),
                    _made.Named(2, Comparisons.AfterRound7),
                    _made.Named(3, "Round 70: a third look"),
                },
                _made["a range"].Take(4));
            Assert.Equal(
                new[] { "Comparing 1 commit (the commits that pushed does not have):", _made.Named(1, "Round 70: a third look"), string.Empty },
                _made["nothing asked"].Take(3));
            Assert.Equal(
                new[]
                {
                    "Comparing 2 commits (the commits that main at behind does not have):",
                    _made.Named(1, Comparisons.AfterRound7),
                    _made.Named(2, "Round 70: a third look"),
                    string.Empty,
                },
                _made["a remote's branch"].Take(4));
        }

        [Fact]
        public void Where_there_is_no_commit_to_compare_the_script_says_so()
        {
            Assert.Equal(new[] { "No commits to compare (the commits of round 99)." }, _made["a round without commits"]);
            Assert.Equal(new[] { "No commits to compare (the commits in HEAD..HEAD)." }, _made["a range without commits"]);
        }

        /// <summary>A question that cannot be answered must not read like a round with nothing repeated.</summary>
        [Theory]
        [InlineData("runs of one line", "MinLines must be 2 or more.")]
        [InlineData("no upstream", "This branch has no upstream to compare against. Pass -Range or -Round.")]
        [InlineData("a remote without the branch", "fresh has no branch main yet. Pass -Range or -Round.")]
        [InlineData("a remote with more", "main at ahead has a commit that is not here. Fetch it first, or pass -Range or -Round.")]
        [InlineData("a remote without an answer", "closed did not say what it has. Pass -Range or -Round.")]
        [InlineData("no repository", "git log --reverse --format=%H --extended-regexp --grep=^Round 7: failed with exit code 128.")]
        public void What_cannot_be_compared_stops_the_script_with_the_reason(string name, string reason)
        {
            Assert.Equal(new[] { "THROWN: " + reason }, _made[name]);
        }
    }
}
