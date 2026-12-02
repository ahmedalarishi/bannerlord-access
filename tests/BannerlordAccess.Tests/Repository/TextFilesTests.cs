using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// No text file of the project holds a control character (round 113). A document was
    /// edited by a script whose text had been through a shell first: a backslash and the
    /// letter b arrived as one backspace character, inside a folder path, and nothing showed
    /// it. A reader sees no such character and a screen reader does not speak it; the path
    /// was simply wrong. The same search found an escape character typed straight into a
    /// character literal of the setup program, which an editor may drop without a word.
    /// </summary>
    public class TextFilesTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        private static readonly string[] TextEndings =
        {
            ".md", ".cs", ".ps1", ".py", ".txt", ".xml", ".props", ".json", ".csproj", ".sln", ".editorconfig", ".gitattributes", ".gitignore",
        };

        // The libraries' texts are kept as their authors wrote them: a license text has page breaks.
        // The frozen record is under no rule but its checksums.
        private static readonly string[] LeftOut = { "libs/", DocumentRules.FrozenRecord + "/" };

        // ---- the real files ----

        [Fact]
        public void No_text_file_of_the_project_holds_a_control_character()
        {
            List<string> files = RepositoryTree.Files(Root)
                .Where(name => TextEndings.Any(ending => name.EndsWith(ending, StringComparison.OrdinalIgnoreCase)))
                .Where(name => !LeftOut.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
                .ToList();

            // A moved folder must not pass as "every file is fine".
            Assert.True(files.Count >= 400, $"Only {files.Count} text files were found.");

            Problems.AssertNone(files.SelectMany(name => DocumentRules.ProblemsOfControlCharacters(name, File.ReadAllText(RepositoryTree.FullPath(Root, name)))));
        }

        // ---- the check can fail ----

        [Theory]
        [InlineData(8)]
        [InlineData(12)]
        [InlineData(27)]
        [InlineData(0)]
        [InlineData(127)]
        public void A_control_character_is_named_with_its_line_and_its_number(int character)
        {
            string text = "first line\nModules" + (char)character + "in the second line\nthird line\n";

            string problem = Assert.Single(DocumentRules.ProblemsOfControlCharacters("a.md", text));

            Assert.Contains("a.md, line 2", problem);
            Assert.Contains("U+" + character.ToString("X4"), problem);
        }

        [Fact]
        public void Each_line_with_one_is_named_once()
        {
            string text = "one" + (char)8 + "and" + (char)8 + "again\nclean\nthree" + (char)27 + "\n";

            IReadOnlyList<string> problems = DocumentRules.ProblemsOfControlCharacters("a.cs", text);

            Assert.Equal(2, problems.Count);
            Assert.Contains("line 1", problems[0]);
            Assert.Contains("line 3", problems[1]);
        }

        [Fact]
        public void Tabs_both_kinds_of_line_end_and_letters_of_any_script_are_no_control_characters()
        {
            string text = "a\tb\r\nc\nd Ж日é e\r\n";

            Assert.Empty(DocumentRules.ProblemsOfControlCharacters("a.md", text));
        }
    }
}
