using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The one walk through the repository's folders that every guard uses (round 113). A
    /// folder that the walk passes over is hidden from all of them at once, so the list of
    /// such folders is held against what git ignores here. The walk is tried over small
    /// folders made for the purpose, and the real folder is looked at once.
    /// </summary>
    public sealed class RepositoryTreeTests : IDisposable
    {
        private static readonly string Root = RepositoryTree.Root;

        private readonly string _scratch = Path.Combine(Path.GetTempPath(), "bannerlord-access-tree-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_scratch))
            {
                Directory.Delete(_scratch, recursive: true);
            }
        }

        private void Make(params string[] names)
        {
            foreach (string name in names)
            {
                // Not through the code under test: a wrong path there must not also misplace the samples.
                string path = Path.Combine(_scratch, name.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, "x");
            }
        }

        // ---- the root ----

        /// <summary>
        /// Some sixty classes want the root. Where each of them asked git for it, the run would start as
        /// many programs for one and the same answer. Beside the one place that asks, two classes try
        /// out the question itself, on folders of their own.
        /// </summary>
        [Fact]
        public void Git_is_asked_for_the_root_in_one_place()
        {
            string question = nameof(GitRepository.FindRoot) + "(";

            Assert.Equal(
                new[]
                {
                    "tests/BannerlordAccess.Tests/PrivacyScan/GitRepositoryTests.cs",
                    "tests/BannerlordAccess.Tests/PrivacyScan/ManyScriptsFolderScanTests.cs",
                    "tests/BannerlordAccess.Tests/Repository/RepositoryTree.cs",
                },
                RepositoryTree.Files(Root, ".cs")
                    .Where(name => name.StartsWith("tests/", StringComparison.Ordinal))
                    .Where(name => RepositoryTree.Text(name).Contains(question))
                    .OrderBy(name => name, StringComparer.Ordinal));
        }

        // ---- the walk ----

        [Fact]
        public void Files_are_named_from_the_root_with_forward_slashes_and_in_order()
        {
            Make("b.md", "a/z.cs", "a/b/c.txt");

            Assert.Equal(new[] { "a/b/c.txt", "a/z.cs", "b.md" }, RepositoryTree.Files(_scratch));
        }

        [Theory]
        [InlineData("bin")]
        [InlineData("obj")]
        [InlineData(".git")]
        [InlineData(".vs")]
        [InlineData(".vscode")]
        [InlineData(".idea")]
        [InlineData("dist")]
        [InlineData("TestResults")]
        [InlineData("artifacts")]
        [InlineData("packages")]
        public void A_folder_that_holds_nothing_of_the_project_is_passed_over_at_any_depth(string folder)
        {
            Make("kept.md", folder + "/lost.md", "src/project/" + folder + "/lost.cs", "src/project/kept.cs");

            Assert.Equal(new[] { "kept.md", "src/project/kept.cs" }, RepositoryTree.Files(_scratch));
        }

        /// <summary>
        /// Round 152: an agent's worktree inside the folder held a second copy of every document,
        /// and the guards read it as the repository's own. A worktree's ".git" is a file that
        /// points back to the repository, and git does not look into such a folder.
        /// </summary>
        [Fact]
        public void A_worktree_inside_the_folder_is_passed_over()
        {
            Make("kept.md", ".claude/worktrees/agent/.git", ".claude/worktrees/agent/PLAYING.md", ".claude/settings.json");

            Assert.Equal(new[] { ".claude/settings.json", "kept.md" }, RepositoryTree.Files(_scratch));
        }

        [Fact]
        public void A_name_that_only_begins_like_such_a_folder_is_kept()
        {
            Make("binary/a.md", "docs/bin.md", "objects/b.cs", "dist.md", "docs/packages.md");

            Assert.Equal(new[] { "binary/a.md", "dist.md", "docs/bin.md", "docs/packages.md", "objects/b.cs" }, RepositoryTree.Files(_scratch));
        }

        [Fact]
        public void A_root_that_ends_with_a_separator_names_the_same_files()
        {
            Make("a/b.md");

            Assert.Equal(new[] { "a/b.md" }, RepositoryTree.Files(_scratch + Path.DirectorySeparatorChar));
        }

        [Fact]
        public void Files_are_picked_by_their_ending_whatever_the_case_of_its_letters()
        {
            Make("a.md", "b.MD", "c.mdx", "docs/d.md", "docs/e.cs", "md");

            Assert.Equal(new[] { "a.md", "b.MD", "docs/d.md" }, RepositoryTree.Files(_scratch, ".md"));
        }

        [Fact]
        public void A_name_from_the_root_becomes_a_path_of_this_system()
        {
            Assert.Equal(Path.Combine(_scratch, "docs", "history", "README.md"), RepositoryTree.FullPath(_scratch, "docs/history/README.md"));
        }

        // ---- the folders that are passed over ----

        [Fact]
        public void Every_folder_that_is_passed_over_is_one_that_git_ignores_here()
        {
            // A folder that git tracks and the walk passes over would be hidden from every guard.
            Assert.Empty(RepositoryTree.PassedOverButNotIgnored(File.ReadAllText(Path.Combine(Root, ".gitignore"))));
        }

        [Fact]
        public void A_passed_over_folder_that_git_does_not_ignore_is_named()
        {
            const string ignores = "# Build output\nbin/\nobj/\nartifacts/\n\n.vs/\n.vscode/\n.idea/\nTestResults/\npackages/\ndistribution/\n*.user\n";

            Assert.Equal(new[] { "dist" }, RepositoryTree.PassedOverButNotIgnored(ignores));
        }

        [Fact]
        public void Windows_line_ends_in_the_ignore_file_change_nothing()
        {
            const string ignores = "bin/\r\nobj/\r\nartifacts/\r\ndist/\r\n.vs/\r\n.vscode/\r\n.idea/\r\nTestResults/\r\npackages/\r\n";

            Assert.Empty(RepositoryTree.PassedOverButNotIgnored(ignores));
        }

        // ---- the code that needs the running game ----

        [Theory]
        [InlineData("src/BannerlordAccess/Abstractions/Adapters/GameScreens.cs", true)]
        [InlineData("src/BannerlordAccess/Hooks/AccessMissionBehavior.cs", true)]
        [InlineData("src/BannerlordAccess/Hooks/HarmonyPatches/PatchContext.cs", true)]
        [InlineData("src/BannerlordAccess/SubModule.cs", true)]
        [InlineData("src/BannerlordAccess/ModRoot.cs", false)]
        [InlineData("src/BannerlordAccess/Abstractions/Key.cs", false)]
        [InlineData("src/BannerlordAccess/Abstractions/AdaptersInWords.cs", false)]
        [InlineData("src/BannerlordAccess/Services/Hooks/Words.cs", false)]
        [InlineData("src/BannerlordAccess/Audio/SoundDirector.cs", false)]
        [InlineData("src/BannerlordAccess/Input/NavigationHotkeys.cs", false)]
        [InlineData("src/BannerlordAccess/Narration/NarrationCoordinator.cs", false)]
        [InlineData("tests/BannerlordAccess.Tests/Hooks/ClickRecordTests.cs", false)]
        public void The_adapters_the_hooks_and_the_start_need_the_running_game_and_nothing_else_does(string name, bool needsIt)
        {
            Assert.Equal(needsIt, RepositoryTree.NeedsTheGame(name));
        }

        // ---- the real folder ----

        [Fact]
        public void The_real_folder_gives_the_projects_files_and_none_of_the_build_output()
        {
            IReadOnlyList<string> files = RepositoryTree.Files(Root);

            Assert.Contains("CLAUDE.md", files);
            Assert.Contains("src/BannerlordAccess/SubModule.cs", files);
            Assert.Contains("tests/BannerlordAccess.Tests/Repository/RepositoryTree.cs", files);
            Assert.DoesNotContain(files, name => ("/" + name).Contains("/bin/") || ("/" + name).Contains("/obj/") || ("/" + name).Contains("/.git/"));
        }

        /// <summary>Many guards look at the repository's files, and a good part of them at the mod's whole source.</summary>
        [Fact]
        public void The_repository_is_walked_once_in_a_run_and_a_file_of_it_is_read_once()
        {
            const string own = "tests/BannerlordAccess.Tests/Repository/RepositoryTreeTests.cs";

            Assert.Equal(File.ReadAllText(Path.Combine(Root, own)), RepositoryTree.Text(own));
            Assert.Same(RepositoryTree.Text(own), RepositoryTree.Text(own));
            Assert.Same(RepositoryTree.Files(Root), RepositoryTree.Files(Root));
        }
    }
}
