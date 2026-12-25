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
    /// small repository into another. The hook and the scan's script are the repository's own. In
    /// place of the program that the script starts stands one that keeps what it was handed, and
    /// ends as the push under test wants it to.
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
                foreach (string own in new[] { "tools/hooks/pre-push", "tools/privacy-scan.ps1" })
                {
                    _repository.Write(own, File.ReadAllText(RepositoryTree.FullPath(Root, own)));
                }

                _repository.Write("tools/Invoke-PrivacyTool.ps1", Program);
                _repository.Commit("first", ("notes.txt", "one\n"));
                First = Id("HEAD");
                Address = Path.Combine(_scratch.Path, "remote.git");
                _repository.Git.Run("init", "-q", "--bare", "-b", "main", Address);
                _repository.Git.Run("remote", "add", "origin", Address);
                _repository.Git.Run("config", "core.hooksPath", "tools/hooks");
                _remote = new GitRepository(Address);

                New = Push(0, "origin", "main");
                _repository.Commit("second", ("notes.txt", "one\ntwo\n"));
                Second = Id("HEAD");
                WithFindings = Push(1, "origin", "main");
                NotExamined = Push(2, "origin", "main");
                RemoteHadAfterThem = _remote.Run("rev-parse", "main").Trim();
                Known = Push(0, "origin", "main");
                ByAddress = Push(0, Address, "main:side");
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

            public void Dispose() => _scratch.Dispose();

            private string Id(string name) => _repository.Git.Run("rev-parse", name).Trim();

            private Pushed Push(int scanEndsWith, params string[] words)
            {
                string startedWith = _scratch.File("started-with.txt");
                string told = _scratch.File("told.txt");
                File.Delete(startedWith);
                File.Delete(told);
                File.WriteAllText(_scratch.File("ends-with.txt"), scanEndsWith.ToString(System.Globalization.CultureInfo.InvariantCulture));

                string[] before = InTheGitFolder();
                string? sent = _repository.Git.TryRun(new[] { "push", "-q" }.Concat(words).ToArray());
                return new Pushed
                {
                    WentThrough = sent != null,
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
