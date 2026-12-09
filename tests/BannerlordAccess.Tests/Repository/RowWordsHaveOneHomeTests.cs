using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The words a row is built from have one home, RowWords (round 129): a screen that
    /// glued one of them itself would stay English when the game's texts are in another
    /// language. A line of code outside that file that writes one of them is named. A search
    /// of a pattern, not a proof: the place of a row is written in too many ways to search
    /// for, and its tests are the ones in German.
    /// </summary>
    public class RowWordsHaveOneHomeTests
    {
        private const string Home = "src/BannerlordAccess/Narration/RowWords.cs";

        private static readonly string[] Glued =
        {
            "\", disabled",
            "\", heading\"",
            "\", submenu\"",
            "\", selected\"",
            "\"Unnamed choice\"",
            "\"Menu is empty\"",
            "\"Nothing focused\"",
        };

        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>The lines of code, outside the home and outside comments, that write a row word themselves.</summary>
        internal static IEnumerable<string> GluedElsewhere(IEnumerable<(string Name, string Text)> files)
        {
            foreach ((string name, string text) in files.Where(file => file.Name != Home))
            {
                string[] lines = text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith("*", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    string? word = Glued.FirstOrDefault(glued => line.Contains(glued));
                    if (word != null)
                    {
                        yield return $"{name}, line {i + 1}: {word}";
                    }
                }
            }
        }

        [Fact]
        public void No_screen_glues_a_row_word_itself()
        {
            List<(string Name, string Text)> sources = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith("src/BannerlordAccess/", StringComparison.Ordinal))
                .Select(name => (name, File.ReadAllText(RepositoryTree.FullPath(Root, name))))
                .ToList();

            // The home itself has to be among the files looked at.
            Assert.Contains(sources, source => source.Name == Home);

            Assert.Empty(GluedElsewhere(sources));
        }

        [Theory]
        [InlineData("text += \", selected\";", true)]
        [InlineData("return text + \", disabled\";", true)]
        [InlineData("private const string DisabledSuffix = \", disabled\";", true)]
        [InlineData("return name.Length > 0 ? name : \"Unnamed choice\";", true)]
        [InlineData("return \"Menu is empty\";", true)]
        [InlineData("text += \", \" + RowWords.Selected();", false)]
        [InlineData("/// spoken as \", selected\".", false)]
        [InlineData("// a row \", heading\" in the log", false)]
        public void A_row_word_written_outside_its_home_is_named(string line, bool named)
        {
            Assert.Equal(named, GluedElsewhere(new[] { ("src/BannerlordAccess/Narration/Sample.cs", line) }).Any());
        }
    }
}
