using System;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The version of the game that the mod is built for says the same in every document
    /// that names it (round 113). The build is pinned to it in Directory.Build.props. A
    /// player reads it in the manual and on the front page, a developer in the build guide,
    /// a session in the status. After a game update the pin moves, and this test names each
    /// document that did not follow.
    /// </summary>
    public class GameVersionTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string[] Documents = { "README.md", "PLAYING.md", "docs/STATUS.md", "docs/BUILDING.md" };

        private const string Pinned = "1.5.7.125802";

        // ---- the real documents ----

        [Fact]
        public void Every_document_that_names_the_games_version_names_the_one_the_build_is_pinned_to()
        {
            string pinned = DocumentRules.PinnedGameVersion(File.ReadAllText(RepositoryTree.FullPath(Root, "Directory.Build.props")))
                ?? throw new InvalidOperationException("Directory.Build.props pins no game version.");

            Problems.AssertNone(Documents.SelectMany(name =>
                DocumentRules.ProblemsOfGameVersion(name, File.ReadAllText(RepositoryTree.FullPath(Root, name)), pinned)));
        }

        // ---- the check can fail ----

        [Theory]
        [InlineData("You need Mount and Blade II: Bannerlord v1.5.7 on Steam.")]
        [InlineData("- Mount and Blade II: Bannerlord, version 1.5.7, on Steam.")]
        [InlineData("The game is Mount and Blade II: Bannerlord v1.5.7, changeset 125802.")]
        public void The_pinned_version_passes_in_each_way_the_documents_write_it(string text)
        {
            Assert.Empty(DocumentRules.ProblemsOfGameVersion("a.md", text, Pinned));
        }

        [Fact]
        public void A_document_that_stayed_on_the_older_version_is_named()
        {
            string problem = Assert.Single(DocumentRules.ProblemsOfGameVersion(
                "PLAYING.md", "You need Mount and Blade II: Bannerlord v1.4.8 on Steam.", Pinned));

            Assert.Contains("PLAYING.md", problem);
            Assert.Contains("1.4.8", problem);
            Assert.Contains("1.5.7", problem);
        }

        [Fact]
        public void A_document_that_names_no_version_at_all_is_named()
        {
            string problem = Assert.Single(DocumentRules.ProblemsOfGameVersion("README.md", "You need the game, on Steam.", Pinned));

            Assert.Contains("README.md", problem);
            Assert.Contains("1.5.7", problem);
        }

        [Fact]
        public void A_version_that_only_stands_in_a_sentence_about_the_past_does_not_count_as_naming_it()
        {
            // "Since game version 1.5.7 ..." says when something changed, not what the mod needs.
            Assert.Single(DocumentRules.ProblemsOfGameVersion("PLAYING.md", "Since game version 1.5.7 the menu opens a new screen.", Pinned));
        }

        [Fact]
        public void A_changeset_that_is_not_the_pinned_one_is_named()
        {
            string problem = Assert.Single(DocumentRules.ProblemsOfGameVersion(
                "docs/STATUS.md", "The game is Mount and Blade II: Bannerlord v1.5.7, changeset 119303.", Pinned));

            Assert.Contains("119303", problem);
            Assert.Contains("125802", problem);
        }

        [Fact]
        public void The_pin_is_read_from_the_build_settings()
        {
            Assert.Equal("1.5.7.125802", DocumentRules.PinnedGameVersion("<Project>\n  <PropertyGroup>\n    <GameVersion>1.5.7.125802</GameVersion>\n  </PropertyGroup>\n</Project>"));
            Assert.Null(DocumentRules.PinnedGameVersion("<Project>\n  <PropertyGroup>\n    <LangVersion>10.0</LangVersion>\n  </PropertyGroup>\n</Project>"));
        }
    }
}
