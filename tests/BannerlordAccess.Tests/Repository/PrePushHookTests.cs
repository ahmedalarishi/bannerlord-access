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
    /// The hook before a push, tools/hooks/pre-push, as git itself runs it, at real pushes from one
    /// small repository into another. Git starts it through tools/hooks/starter, of which a copy
    /// lies in the git folder. Both, and the scan's script, are the repository's own. In place of
    /// the program that the script starts stands one that keeps what it was handed, and ends as
    /// the push under test wants it to.
    /// </summary>
    public sealed class PrePushHookTests : IClassFixture<PrePushHookTests.Pushes>
    {
        private static readonly string None = new string('0', 40);

        private readonly Pushes _pushes;

        public PrePushHookTests(Pushes pushes)
        {
            _pushes = pushes;
        }

        /// <summary>One push: whether git sent it, what the scan's program was started with, and what the hook told it.</summary>
        internal sealed class Pushed
        {
            public bool WentThrough { get; set; }

            public string[] StartedWith { get; set; } = new string[0];

            public string Told { get; set; } = string.Empty;

            /// <summary>What git said where the push did not go through.</summary>
            public string Said { get; set; } = string.Empty;

            /// <summary>What lies in the git folder afterwards and did not lie there before.</summary>
            public string[] LeftBehind { get; set; } = new string[0];
        }

        /// <summary>The pushes, one after another: each starts Windows PowerShell, which is the slow part.</summary>
        public sealed class Pushes : IDisposable
        {
            private const string Program =
                "function Invoke-PrivacyTool {\n"
                + "    param([string[]]$Arguments)\n"
                + "    $beside = Join-Path $PSScriptRoot '..\\..'\n"
                + "    [System.IO.File]::WriteAllLines((Join-Path $beside 'started-with.txt'), $Arguments)\n"
                + "    $at = [Array]::IndexOf($Arguments, '--push')\n"
                + "    if ($at -ge 0) { [System.IO.File]::Copy($Arguments[$at + 1], (Join-Path $beside 'told.txt'), $true) }\n"
                + "    cmd /c (\"exit \" + [System.IO.File]::ReadAllText((Join-Path $beside 'ends-with.txt')))\n"
                + "}\n";

            private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
                ?? throw new InvalidOperationException("The tests are not running inside the repository.");

            private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("pre-push-hook");
            private readonly SmallRepository _repository;
            private readonly GitRepository _remote;

            public Pushes()
            {
                _repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));

                // The oldest commit has a hook of its own, and it lets everything through.
                _repository.Commit("before all", ("tools/hooks/pre-push", "#!/bin/sh\nexit 0\n"));
                foreach (string own in new[] { "tools/hooks/pre-push", "tools/hooks/starter", "tools/privacy-scan.ps1" })
                {
                    _repository.Write(own, File.ReadAllText(RepositoryTree.FullPath(Root, own)));
                }

                _repository.Write("tools/Invoke-PrivacyTool.ps1", Program);
                _repository.Commit("first", ("notes.txt", "one\n"));
                Directory.CreateDirectory(InGitFolder("hooks"));
                File.Copy(RepositoryTree.FullPath(Folder, "tools/hooks/starter"), InGitFolder("hooks/pre-push"));
                First = Id("HEAD");
                Address = Path.Combine(_scratch.Path, "remote.git");
                _repository.Git.Run("init", "-q", "--bare", "-b", "main", Address);
                _repository.Git.Run("remote", "add", "origin", Address);
                _remote = new GitRepository(Address);

                New = Push(0, "origin", "main");
                _repository.Commit("second", ("notes.txt", "one\ntwo\n"));
                Second = Id("HEAD");
                WithFindings = Push(1, "origin", "main");
                NotExamined = Push(2, "origin", "main");
                RemoteHadAfterThem = _remote.Run("rev-parse", "main").Trim();
                Known = Push(0, "origin", "main");
                ByAddress = Push(0, Address, "main:side");

                // A second working folder on the oldest commit, and git started outside of both with that one named to it.
                string beside = Path.Combine(_scratch.Path, "beside");
                _repository.Git.Run("worktree", "add", "-q", "-b", "beside", beside, "main~2");
                FromBeside = Push(new GitRepository(beside), 1, "push", "-q", "origin", "main:topic");
                FromOutside = Push(new GitRepository(_scratch.Path), 1, "--git-dir=" + InGitFolder(string.Empty), "--work-tree=" + beside, "push", "-q", "origin", "main:topic");
                RemoteHasTopic = _remote.TryRun("rev-parse", "--verify", "--quiet", "topic") != null;
                FromBesideWithNothingFound = Push(new GitRepository(beside), 0, "push", "-q", "origin", "main:topic");

                // The copy in the git folder is not the main folder's own, or the main folder has none.
                File.AppendAllText(InGitFolder("hooks/pre-push"), "# older\n");
                WithAnOlderStarter = Push(0, "origin", "main:other");
                File.Delete(RepositoryTree.FullPath(Folder, "tools/hooks/starter"));
                WithoutAStarter = Push(0, "origin", "main:other");

                // The remote has no working folder at all, so it has no main folder either.
                Directory.CreateDirectory(Path.Combine(Address, "hooks"));
                File.Copy(RepositoryTree.FullPath(Root, "tools/hooks/starter"), Path.Combine(Address, "hooks", "pre-push"));
                WithoutAMainFolder = Push(_remote, 0, "push", "-q", ".", "main:other");
            }

            /// <summary>The whole path of the small repository.</summary>
            public string Folder => _repository.Folder;

            public string Address { get; }

            public string First { get; }

            public string Second { get; }

            /// <summary>The first push, of a branch that the remote does not have yet.</summary>
            internal Pushed New { get; }

            /// <summary>The second commit, pushed while the scan ends with 1, and with 2.</summary>
            internal Pushed WithFindings { get; }

            internal Pushed NotExamined { get; }

            /// <summary>Where the remote's branch stood after those two.</summary>
            public string RemoteHadAfterThem { get; }

            /// <summary>The second commit, pushed while the scan ends with 0.</summary>
            internal Pushed Known { get; }

            /// <summary>A push to an address, without the name of a remote, and to a branch of another name.</summary>
            internal Pushed ByAddress { get; }

            /// <summary>
            /// Pushes from a second working folder, whose commit has a hook that finds nothing, and from
            /// outside of any with that folder named to git, while the scan ends with 1. Then one from
            /// the second folder at 0.
            /// </summary>
            internal Pushed FromBeside { get; }

            internal Pushed FromOutside { get; }

            internal Pushed FromBesideWithNothingFound { get; }

            /// <summary>Whether the first two of these brought their branch to the remote.</summary>
            public bool RemoteHasTopic { get; }

            /// <summary>Pushes while the starter in the git folder differs from the main folder's, and while that one is gone.</summary>
            internal Pushed WithAnOlderStarter { get; }

            internal Pushed WithoutAStarter { get; }

            /// <summary>A push from a repository that has no working folder.</summary>
            internal Pushed WithoutAMainFolder { get; }

            public void Dispose() => _scratch.Dispose();

            private string Id(string name) => _repository.Git.Run("rev-parse", name).Trim();

            private string InGitFolder(string file) => RepositoryTree.FullPath(Folder, ".git/" + file);

            private Pushed Push(int scanEndsWith, params string[] words) => Push(_repository.Git, scanEndsWith, new[] { "push", "-q" }.Concat(words).ToArray());

            private Pushed Push(GitRepository from, int scanEndsWith, params string[] command)
            {
                string startedWith = _scratch.File("started-with.txt");
                string told = _scratch.File("told.txt");
                File.Delete(startedWith);
                File.Delete(told);
                File.WriteAllText(_scratch.File("ends-with.txt"), scanEndsWith.ToString(System.Globalization.CultureInfo.InvariantCulture));

                string[] before = InTheGitFolder();
                string said = string.Empty;
                try
                {
                    from.Run(command);
                }
                catch (GitException refused)
                {
                    said = refused.Message;
                }

                return new Pushed
                {
                    WentThrough = said.Length == 0,
                    Said = said,
                    StartedWith = File.Exists(startedWith) ? File.ReadAllLines(startedWith) : new string[0],
                    Told = File.Exists(told) ? File.ReadAllText(told) : string.Empty,
                    LeftBehind = InTheGitFolder().Except(before).ToArray(),
                };
            }

            private string[] InTheGitFolder()
            {
                return Directory.GetFileSystemEntries(Path.Combine(_repository.Folder, ".git")).Select(entry => Path.GetFileName(entry)!).ToArray();
            }
        }

        /// <summary>
        /// The remote's name, its address, and then git's own line. An id of zeros says that the
        /// remote has no such branch yet.
        /// </summary>
        [Fact]
        public void The_scan_is_told_where_the_push_goes_and_what_git_says_of_it()
        {
            Assert.Equal(
                "origin\n" + _pushes.Address + "\nrefs/heads/main " + _pushes.First + " refs/heads/main " + None + "\n", _pushes.New.Told);
            Assert.Equal(
                "origin\n" + _pushes.Address + "\nrefs/heads/main " + _pushes.Second + " refs/heads/main " + _pushes.First + "\n", _pushes.Known.Told);
            Assert.Equal(
                _pushes.Address + "\n" + _pushes.Address + "\nrefs/heads/main " + _pushes.Second + " refs/heads/side " + None + "\n", _pushes.ByAddress.Told);
        }

        /// <summary>No other word goes to the program: one that lets it read less would be heard by nobody.</summary>
        [Fact]
        public void The_scan_is_started_over_the_push_and_with_nothing_else()
        {
            string[] with = _pushes.New.StartedWith;

            Assert.Equal(4, with.Length);
            Assert.Equal(new[] { "--repo", _pushes.Folder, "--push" }, with.Take(3));
        }

        [Fact]
        public void A_push_goes_through_only_where_the_scan_ends_with_0()
        {
            Assert.True(_pushes.New.WentThrough);
            Assert.False(_pushes.WithFindings.WentThrough);
            Assert.False(_pushes.NotExamined.WentThrough);
            Assert.Equal(_pushes.First, _pushes.RemoteHadAfterThem);
            Assert.True(_pushes.Known.WentThrough);
            Assert.True(_pushes.ByAddress.WentThrough);
        }

        /// <summary>
        /// Git takes a hook of the repository's files from the commit where a working folder stands,
        /// and from none where it is started outside of one. The starter lies in the git folder,
        /// which all of them share, and it starts the main folder's hook over the main folder.
        /// </summary>
        [Fact]
        public void A_push_from_any_working_folder_is_read_by_the_main_folders_scan()
        {
            foreach (Pushed one in new[] { _pushes.FromBeside, _pushes.FromOutside, _pushes.FromBesideWithNothingFound })
            {
                Assert.Equal(new[] { "--repo", _pushes.Folder, "--push" }, one.StartedWith.Take(3));
                Assert.Equal(
                    "origin\n" + _pushes.Address + "\nrefs/heads/main " + _pushes.Second + " refs/heads/topic " + None + "\n", one.Told);
            }

            Assert.False(_pushes.FromBeside.WentThrough);
            Assert.False(_pushes.FromOutside.WentThrough);
            Assert.False(_pushes.RemoteHasTopic);
            Assert.True(_pushes.FromBesideWithNothingFound.WentThrough, _pushes.FromBesideWithNothingFound.Said);
        }

        /// <summary>An older copy would run on without a word, and what it lacks would show at no push.</summary>
        [Fact]
        public void A_starter_that_is_not_the_main_folders_own_refuses_the_push_and_says_how_to_renew_it()
        {
            foreach (Pushed one in new[] { _pushes.WithAnOlderStarter, _pushes.WithoutAStarter })
            {
                Assert.False(one.WentThrough);
                Assert.Empty(one.StartedWith);
                Assert.Contains("This push is refused: ", one.Said);
                Assert.Contains("cp tools/hooks/starter .git/hooks/pre-push", one.Said);
            }
        }

        /// <summary>The starter finds the main folder from where the git folder lies. Where it cannot, it starts nothing and says so.</summary>
        [Fact]
        public void A_repository_without_a_main_folder_pushes_nothing()
        {
            Assert.False(_pushes.WithoutAMainFolder.WentThrough);
            Assert.Empty(_pushes.WithoutAMainFolder.StartedWith);
            Assert.Contains("This push is refused: ", _pushes.WithoutAMainFolder.Said);
            Assert.Contains("has no main folder", _pushes.WithoutAMainFolder.Said);
        }

        /// <summary>The file with the remote's address goes again, also where the push is refused.</summary>
        [Fact]
        public void Nothing_of_the_hook_stays_behind()
        {
            foreach (Pushed one in new[] { _pushes.New, _pushes.WithFindings, _pushes.NotExamined, _pushes.Known, _pushes.ByAddress })
            {
                Assert.NotEmpty(one.Told);
                Assert.Empty(one.LeftBehind);
            }
        }
    }
}
