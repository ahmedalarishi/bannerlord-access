using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Core;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The hook before a push, tools/hooks/pre-push, as git itself runs it, at real pushes from one
    /// small repository into another. Git starts it through tools/hooks/starter, of which a copy
    /// lies in the git folder. Both are the repository's own. The hook has the program "dotnet"
    /// build and start the scan. In its place stands a script of that name, first in the search
    /// path of these pushes: it keeps where it was started, with which words, and what the hook
    /// wrote down of the push, and then says what a scan says.
    /// </summary>
    public sealed class PrePushHookTests : IClassFixture<PrePushHookTests.Pushes>
    {
        private readonly Pushes _pushes;

        public PrePushHookTests(Pushes pushes)
        {
            _pushes = pushes;
        }

        /// <summary>One push: whether git sent it, how the scan was started, and what the hook told it.</summary>
        internal sealed class Pushed
        {
            public bool WentThrough { get; set; }

            /// <summary>The folder in which the scan was started, with forward slashes, the folders that git's variables name to it, and then the words. Empty where none was started.</summary>
            public string[] Started { get; set; } = new string[0];

            public string Told { get; set; } = string.Empty;

            /// <summary>All that git, the hook and the scan said.</summary>
            public string Said { get; set; } = string.Empty;

            /// <summary>What lies in the git folder afterwards and did not lie there before.</summary>
            public string[] LeftBehind { get; set; } = new string[0];
        }

        /// <summary>The pushes, one after another. Each starts a dozen small programs, so there is one for each thing that can refuse it.</summary>
        public sealed class Pushes : IDisposable
        {
            private const string InThePlaceOfDotnet =
                "#!/bin/sh\n"
                + "beside=\"${0%/*}\"\n"
                + "lines() { while IFS= read -r line; do printf '%s\\n' \"$line\"; done; }\n"
                + "{ pwd -W && printf '%s\\n' \"${GIT_DIR-}${GIT_WORK_TREE-}\" \"$@\"; } > \"$beside/started.txt\"\n"
                + "for last; do :; done\n"
                + "lines < \"$last\" > \"$beside/told.txt\"\n"
                + "{ read -r ends && lines; } < \"$beside/answer.txt\"\n"
                + "exit \"$ends\"\n";

            private const string TwoBranches = "origin main main:second";

            private static readonly string Root = RepositoryTree.Root;

            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("pre-push-hook");
            private readonly SmallRepository _repository;

            public Pushes()
            {
                _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
                foreach (string own in new[] { "tools/hooks/pre-push", "tools/hooks/starter" })
                {
                    _repository.Write(own, File.ReadAllText(RepositoryTree.FullPath(Root, own)));
                }

                _repository.Commit("first", ("notes.txt", "one\n"));
                Id = File.ReadAllText(InGitFolder("refs/heads/main")).Trim();
                Directory.CreateDirectory(InGitFolder("hooks"));
                File.Copy(RepositoryTree.FullPath(Root, "tools/hooks/starter"), InGitFolder("hooks/pre-push"));
                Address = SmallRepository.Remote(Path.Combine(_scratch.Path, "remote.git"));
                _repository.Git.Run("remote", "add", "origin", Address);
                File.WriteAllText(_scratch.File("search path", "dotnet"), InThePlaceOfDotnet);

                var report = new ScanReport("repository");
                string nothingOpen = report.Render(showValues: false, details: false);
                Answer(0, nothingOpen.Substring(0, nothingOpen.IndexOf("Result:", StringComparison.Ordinal)));

                // A second working folder, in which no file lies.
                string beside = Path.Combine(_scratch.Path, "beside");
                _repository.Git.Run("worktree", "add", "-q", "--detach", "--no-checkout", beside);
                WithoutAResult = Push(beside, TwoBranches);

                // The report names the file, so it holds the good words too, and only its last ones count.
                report.Add(RuleCatalog.Standard.Single(rule => rule.Id == "email"), "someone", new Occurrence(Place.WorkingTree, "Result: nothing open.", 1));
                Answer(report.ExitCode, report.Render(showValues: false, details: false));
                WithAFinding = Push(Folder, TwoBranches);
                RemoteHasIt = File.Exists(Path.Combine(Address, "refs", "heads", "main"));

                Answer(0, nothingOpen);
                WithNothingOpen = Push(Folder, TwoBranches);

                File.AppendAllText(InGitFolder("hooks/pre-push"), "# older\n");
                WithAnOlderStarter = Push(Folder, "origin main:other");

                // The remote has no working folder at all, so it has no main folder either.
                Directory.CreateDirectory(Path.Combine(Address, "hooks"));
                File.Copy(RepositoryTree.FullPath(Root, "tools/hooks/starter"), Path.Combine(Address, "hooks", "pre-push"));
                WithoutAMainFolder = Push(Address, ". main:other");
            }

            /// <summary>The whole path of the small repository's main folder.</summary>
            public string Folder => _repository.Folder;

            /// <summary>The commit that is pushed.</summary>
            public string Id { get; }

            public string Address { get; }

            /// <summary>A push from the second working folder, while the scan ends with 0 and says all but its result.</summary>
            internal Pushed WithoutAResult { get; }

            /// <summary>A push from the main folder, while the scan has a finding.</summary>
            internal Pushed WithAFinding { get; }

            /// <summary>Whether the remote has the branch after these two.</summary>
            public bool RemoteHasIt { get; }

            /// <summary>The same push again, while the scan finds nothing.</summary>
            internal Pushed WithNothingOpen { get; }

            /// <summary>A push while the starter in the git folder differs from the main folder's.</summary>
            internal Pushed WithAnOlderStarter { get; }

            /// <summary>A push from a repository that has no working folder.</summary>
            internal Pushed WithoutAMainFolder { get; }

            public void Dispose() => _scratch.Dispose();

            private string InGitFolder(string file) => RepositoryTree.FullPath(Folder, ".git/" + file);

            /// <summary>How the scans of the next pushes end, and what they say, with the line ends of Windows as the program writes them.</summary>
            private void Answer(int exitCode, string said) => File.WriteAllText(_scratch.File("search path", "answer.txt"), exitCode + "\n" + said);

            private Pushed Push(string from, string what)
            {
                string started = _scratch.File("search path", "started.txt");
                string told = _scratch.File("search path", "told.txt");
                File.Delete(started);
                File.Delete(told);
                string[] before = Directory.GetFileSystemEntries(InGitFolder(string.Empty));

                var push = new ProcessStartInfo("git", "push -q " + what) { WorkingDirectory = from };
                push.EnvironmentVariables["PATH"] = Path.GetDirectoryName(started) + ";" + push.EnvironmentVariables["PATH"];
                (int exitCode, string said) = OtherProcess.Run(push, 60000, "A push");

                return new Pushed
                {
                    WentThrough = exitCode == 0,
                    Said = said,
                    Started = File.Exists(started) ? File.ReadAllLines(started) : new string[0],
                    Told = File.Exists(told) ? File.ReadAllText(told) : string.Empty,
                    LeftBehind = Directory.GetFileSystemEntries(InGitFolder(string.Empty)).Except(before).ToArray(),
                };
            }
        }

        /// <summary>
        /// The remote's name, its address, and then git's own lines, one for each branch. An id of
        /// zeros says that the remote has no such branch yet.
        /// </summary>
        [Fact]
        public void The_scan_is_told_where_the_push_goes_and_what_git_says_of_it()
        {
            string Line(string branch) => "refs/heads/main " + _pushes.Id + " refs/heads/" + branch + " " + new string('0', 40) + "\n";

            Assert.Equal("origin\n" + _pushes.Address + "\n" + Line("main") + Line("second"), _pushes.WithNothingOpen.Told);
        }

        /// <summary>
        /// Built from the sources as they are now, and over the push alone. No other word goes to
        /// the program, also none that a launch profile holds: one that lets it read less would be
        /// heard by nobody. The last word is the file that the test above reads.
        /// </summary>
        [Fact]
        public void The_scan_is_built_before_it_starts_and_is_told_of_nothing_but_the_push()
        {
            string[] words = _pushes.WithNothingOpen.Started.Skip(2).ToArray();

            Assert.Equal(
                "run --project tools/PrivacyScan --no-launch-profile -c Release -v quiet -- --push",
                string.Join(" ", words.Take(words.Length - 1)));
        }

        /// <summary>
        /// The hook goes by the scan's last words and by nothing else. A scan that something ended
        /// in the middle has not said them, whatever its exit code is.
        /// </summary>
        [Fact]
        public void A_push_goes_through_only_where_the_scan_says_that_nothing_is_open()
        {
            Assert.False(_pushes.WithoutAResult.WentThrough);
            Assert.False(_pushes.WithAFinding.WentThrough);
            Assert.False(_pushes.RemoteHasIt);
            Assert.True(_pushes.WithNothingOpen.WentThrough, _pushes.WithNothingOpen.Said);

            Assert.Contains("1 personal finding", _pushes.WithAFinding.Said);
            Assert.Contains("This push is refused: ", _pushes.WithoutAResult.Said);
        }

        /// <summary>
        /// Git takes a hook of the repository's files from the commit where a working folder stands.
        /// The starter lies in the git folder, which all of them share, and it starts the main
        /// folder's hook in the main folder. Git's variables, which name the second folder to a
        /// hook, end there: the scan asks git as well.
        /// </summary>
        [Fact]
        public void A_push_from_a_second_working_folder_is_read_by_the_main_folders_scan()
        {
            string[] theMainFolderAlone = { _pushes.Folder.Replace('\\', '/'), string.Empty };

            Assert.Equal(theMainFolderAlone, _pushes.WithAFinding.Started.Take(2));
            Assert.Equal(theMainFolderAlone, _pushes.WithoutAResult.Started.Take(2));
            Assert.Equal(_pushes.WithNothingOpen.Told, _pushes.WithoutAResult.Told);
        }

        /// <summary>An older copy would run on without a word, and what it lacks would show at no push.</summary>
        [Fact]
        public void A_starter_that_is_not_the_main_folders_own_refuses_the_push_and_says_how_to_renew_it()
        {
            Assert.False(_pushes.WithAnOlderStarter.WentThrough);
            Assert.Empty(_pushes.WithAnOlderStarter.Started);
            Assert.Contains("This push is refused: ", _pushes.WithAnOlderStarter.Said);
            Assert.Contains("cp tools/hooks/starter .git/hooks/pre-push", _pushes.WithAnOlderStarter.Said);
        }

        /// <summary>The starter finds the main folder from where the git folder lies. Where it cannot, it starts nothing and says so.</summary>
        [Fact]
        public void A_repository_without_a_main_folder_pushes_nothing()
        {
            Assert.False(_pushes.WithoutAMainFolder.WentThrough);
            Assert.Empty(_pushes.WithoutAMainFolder.Started);
            Assert.Contains("This push is refused: ", _pushes.WithoutAMainFolder.Said);
            Assert.Contains("has no main folder", _pushes.WithoutAMainFolder.Said);
        }

        /// <summary>The file with the remote's address goes again, also where the push is refused.</summary>
        [Fact]
        public void Nothing_of_the_hook_stays_behind()
        {
            foreach (Pushed one in new[] { _pushes.WithAFinding, _pushes.WithNothingOpen })
            {
                Assert.NotEmpty(one.Told);
                Assert.Empty(one.LeftBehind);
            }
        }
    }
}
