using System;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The small repository that the tests of scripts and scans stand on. It is written by hand, its
    /// commits and its remotes too. So each kind of file that it writes is held against what git
    /// itself says of it (round 171).
    /// </summary>
    public sealed class SmallRepositoryTests : IDisposable
    {
        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("small-repository");

        public void Dispose() => _scratch.Dispose();

        [Fact]
        public void Git_takes_it_for_a_new_repository_and_reads_its_settings()
        {
            var repository = new SmallRepository(_scratch.Path, "somebody@users.noreply.github.com");
            repository.Set("[color]\n\tui = always\n");

            Assert.Null(repository.Id("HEAD"));
            Assert.Equal("## No commits yet on main", repository.Git.Run("-c", "color.ui=never", "status", "--porcelain", "--branch").Trim());
            Assert.Equal(
                new[]
                {
                    "color.ui=always", "commit.gpgsign=false", "core.autocrlf=false", "core.bare=false", "core.filemode=false", "core.ignorecase=true",
                    "core.logallrefupdates=false", "core.repositoryformatversion=0", "core.symlinks=false", "maintenance.auto=false",
                    "tag.gpgsign=false", "user.email=somebody@users.noreply.github.com", "user.name=Scratch Dev",
                },
                Settings(repository.Git));
        }

        /// <summary>An empty folder can be cleared out of the temp folder while a test still needs it.</summary>
        [Fact]
        public void No_folder_of_it_is_empty_before_the_first_commit()
        {
            string repository = new SmallRepository(Path.Combine(_scratch.Path, "repository")).Folder;
            string remote = SmallRepository.Remote(Path.Combine(_scratch.Path, "remote.git"));

            foreach (string folder in new[] { repository, remote })
            {
                Assert.DoesNotContain(Directory.EnumerateDirectories(folder, "*", SearchOption.AllDirectories), inside => !Directory.EnumerateFileSystemEntries(inside).Any());
            }
        }

        /// <summary>A repository's own settings as git reads them, sorted.</summary>
        private static string[] Settings(GitRepository git) =>
            git.Run("config", "--local", "--list").Trim().Split('\n').OrderBy(setting => setting, StringComparer.Ordinal).ToArray();

        /// <summary>
        /// The names stand in git's own order, in which a slash ends a folder's name: here it comes
        /// between two files that begin like the folder. One name is in letters of many scripts, and
        /// one file goes again. Git finds the folder as the last commit has it, and nothing wrong
        /// with any object. One commit stands on no branch, and is the only one that git calls so.
        /// </summary>
        [Fact]
        public void Git_reads_its_commits_like_its_own()
        {
            var repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
            string first = repository.Commit(
                "the first\n\nand why",
                ("a.txt", "one\n"), ("a/b/c.txt", "two\n"), ("a/b.txt", "two\n"), ("a0.txt", "three\n"), (ManyScriptsFolder.Letters + ".txt", "four\n"), ("gone.txt", "five\n"));
            string firstId = repository.Id("HEAD")!;
            string second = repository.Commit("the second", ("a.txt", "another one\n"), ("gone.txt", null));
            string aside = repository.Aside("both come together", new[] { firstId, repository.Id("refs/heads/main")! }, new[] { "encoding UTF-8" }, ("a/b.txt", "six\n"));

            Assert.Equal("dangling commit " + aside, repository.Git.Run("fsck", "--strict").Trim());
            Assert.Equal("## main", repository.Git.Run("status", "--porcelain", "--branch").Trim());
            Assert.Equal(
                new[]
                {
                    GitRepository.Short(aside) + "|" + first + " " + second + "|both come together|",
                    second + "|" + first + "|the second|",
                    first + "||the first|and why",
                },
                repository.Git.Run("log", "--format=%h|%p|%s|%-b", aside).Trim().Split('\n').Where(line => line.Length > 0));
        }

        /// <summary>Where a commit is checked out and no branch, the next one stands on no branch either.</summary>
        [Fact]
        public void A_commit_lands_where_git_would_put_it()
        {
            var repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
            repository.Commit("on the branch", ("notes.txt", "one\n"));
            string branch = repository.Id("refs/heads/main")!;
            repository.Stand("HEAD", branch);

            string detached = repository.Commit("on no branch", ("notes.txt", "two\n"));

            Assert.Equal(branch, repository.Id("refs/heads/main"));
            Assert.Equal(detached + " HEAD", repository.Git.Run("log", "-1", "--format=%h %D").Trim());
        }

        /// <summary>
        /// What is brought there by hand is there as after a push: git takes it for what the remote
        /// has, and pushes the rest to it. What is remembered of it here stands where git writes it.
        /// </summary>
        [Fact]
        public void A_remote_has_no_working_folder_and_takes_a_push_to_its_branch()
        {
            var repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
            string first = repository.Commit("the first", ("notes.txt", "one\n"));
            var remote = new GitRepository(SmallRepository.Remote(Path.Combine(_scratch.Path, "remote.git")));
            repository.Set("[remote \"origin\"]\n\turl = " + remote.Root.Replace('\\', '/') + "\n\tfetch = +refs/heads/*:refs/remotes/origin/*\n");
            repository.Bring(remote.Root, "origin", ("refs/heads/main", repository.Id("HEAD")!));
            const string remembered = "refs/remotes/origin/main";
            string? rememberedByHand = repository.Id(remembered);
            string second = repository.Commit("the second", ("notes.txt", "two\n"));

            Assert.Contains("\t" + first + ".." + second, repository.Git.Run("push", "--porcelain", "origin", "main"));

            Assert.Equal((first, second), (GitRepository.Short(rememberedByHand!), GitRepository.Short(repository.Id(remembered)!)));
            Assert.Equal(second + "\n" + first, remote.Run("log", "--format=%h").Trim());
            Assert.Equal(
                new[]
                {
                    "core.bare=true", "core.filemode=false", "core.ignorecase=true", "core.repositoryformatversion=0", "core.symlinks=false",
                    "maintenance.auto=false",
                },
                Settings(remote));
        }

        /// <summary>Each would be one more program, or two, and many tests want one.</summary>
        [Fact]
        public void No_test_has_git_make_a_repository_or_a_commit()
        {
            string[] words = { "\"in" + "it\"", "Run(\"com" + "mit\"" };
            string root = RepositoryTree.Root;

            Assert.DoesNotContain(
                RepositoryTree.Files(root, ".cs").Where(name => name.StartsWith("tests/", StringComparison.Ordinal)),
                name => words.Any(File.ReadAllText(RepositoryTree.FullPath(root, name)).Contains));
        }
    }
}
