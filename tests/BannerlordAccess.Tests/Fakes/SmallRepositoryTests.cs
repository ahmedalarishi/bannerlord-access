using System;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using BannerlordAccess.Tests.Repository;
using Xunit;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The small repository that the tests of scripts and scans stand on. It is written by hand up
    /// to its first commit, and it reads a commit's name out of git's answer. So both are held
    /// against what git itself says (round 171).
    /// </summary>
    public sealed class SmallRepositoryTests : IDisposable
    {
        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("small-repository");

        public void Dispose() => _scratch.Dispose();

        [Fact]
        public void Git_takes_it_for_a_new_repository_and_reads_its_settings()
        {
            GitRepository git = new SmallRepository(_scratch.Path, "somebody@users.noreply.github.com").Git;

            Assert.Equal("## No commits yet on main", git.Run("status", "--porcelain", "--branch").Trim());
            Assert.Equal(
                new[]
                {
                    "commit.gpgsign=false", "core.autocrlf=false", "core.bare=false", "core.filemode=false", "core.ignorecase=true",
                    "core.logallrefupdates=true", "core.repositoryformatversion=0", "core.symlinks=false", "maintenance.auto=false",
                    "tag.gpgsign=false", "user.email=somebody@users.noreply.github.com", "user.name=Scratch Dev",
                },
                Settings(git));
        }

        /// <summary>A repository's own settings as git reads them, sorted.</summary>
        private static string[] Settings(GitRepository git) =>
            git.Run("config", "--local", "--list").Trim().Split('\n').OrderBy(setting => setting, StringComparer.Ordinal).ToArray();

        /// <summary>The first commit of all, one whose subject looks like git's own words, and one on no branch.</summary>
        [Fact]
        public void A_commit_goes_by_the_short_name_that_git_gives_it()
        {
            var repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
            void HasGitsName(string commit) => Assert.Equal(repository.Git.Run("rev-parse", "--short", "HEAD").Trim(), commit);

            HasGitsName(repository.Commit("the first", ("notes.txt", "one\n")));
            HasGitsName(repository.Commit("[main 1234567] is no name", ("notes.txt", "two\n")));
            repository.Git.Run("checkout", "-q", "--detach");
            HasGitsName(repository.Commit("on no branch", ("notes.txt", "three\n")));
        }

        [Fact]
        public void A_remote_has_no_working_folder_and_takes_a_push_to_its_branch()
        {
            var repository = new SmallRepository(Path.Combine(_scratch.Path, "repository"));
            string commit = repository.Commit("the first", ("notes.txt", "one\n"));
            var remote = new GitRepository(SmallRepository.Remote(Path.Combine(_scratch.Path, "remote.git")));

            repository.Git.Run("push", "-q", remote.Root, "main");

            Assert.Equal(commit, remote.Run("rev-parse", "--short", "HEAD").Trim());
            Assert.Equal(
                new[]
                {
                    "core.bare=true", "core.filemode=false", "core.ignorecase=true", "core.repositoryformatversion=0", "core.symlinks=false",
                    "maintenance.auto=false",
                },
                Settings(remote));
        }

        /// <summary>Each would be one more program, and many tests want one.</summary>
        [Fact]
        public void No_test_has_git_make_a_repository()
        {
            const string word = "\"in" + "it\"";
            string root = GitRepository.FindRoot(AppContext.BaseDirectory)!;

            Assert.DoesNotContain(
                RepositoryTree.Files(root, ".cs").Where(name => name.StartsWith("tests/", StringComparison.Ordinal)),
                name => File.ReadAllText(RepositoryTree.FullPath(root, name)).Contains(word));
        }
    }
}
