using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The documents keep their shape (round 113): no tables, no line too long to search or
    /// to edit, no document grown past what its use allows, and no file named that is not
    /// there. The old project record failed all four: 740,000 characters, loaded whole into
    /// every session, with single lines of 16,000 and a list of files that had gone wrong.
    /// No long dash either, since round 137. Each check is also run over a sample with the
    /// fault planted in it.
    /// </summary>
    public sealed class DocumentsTests : IDisposable
    {
        private static readonly string Root = RepositoryTree.Root;

        // The manual is searched by its headings, and a test of its own holds what stands between two of them.
        private const string Manual = "PLAYING.md";

        private readonly string _scratch = Path.Combine(Path.GetTempPath(), "bannerlord-access-documents-" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_scratch))
            {
                Directory.Delete(_scratch, recursive: true);
            }
        }

        private static IReadOnlyList<string> Documents()
        {
            return DocumentRules.Documents(Root);
        }

        // ---- the real documents ----

        [Fact]
        public void The_documents_are_found_and_the_frozen_record_is_not_among_them()
        {
            IReadOnlyList<string> documents = DocumentRules.Documents(Root);

            // A moved folder must not pass as "every document is fine".
            Assert.True(documents.Count >= 18, "Fewer documents than the repository is known to have were found.");
            Assert.Contains("docs/FIELD-TESTS.md", documents);
            Assert.Contains("docs/history/README.md", documents);
            Assert.DoesNotContain(documents, name => name.StartsWith(DocumentRules.FrozenRecord + "/", StringComparison.Ordinal));
        }

        [Fact]
        public void No_document_has_a_table_a_long_dash_or_a_line_too_long()
        {
            Problems.AssertNone(Documents().SelectMany(name => DocumentRules.ProblemsOfForm(name, RepositoryTree.Text(name))));
        }

        [Fact]
        public void No_document_has_outgrown_its_use()
        {
            Problems.AssertNone(Documents().Select(name => DocumentRules.ProblemOfSize(name, RepositoryTree.Text(name).Length)));
        }

        [Fact]
        public void Every_file_a_document_names_is_there()
        {
            Problems.AssertNone(Documents().SelectMany(name => DocumentRules.ProblemsOfLinks(Root, name, RepositoryTree.Text(name))));
        }

        /// <summary>
        /// Round 146: two items that await a test in the game had the same short name, one in
        /// each of the two files. The owner answers by these names.
        /// </summary>
        [Fact]
        public void An_items_short_name_stands_for_one_item_in_all_the_documents()
        {
            Problems.AssertNone(DocumentRules.ProblemsOfShortNames(Documents().Select(name => new KeyValuePair<string, string>(name, RepositoryTree.Text(name)))));
        }

        // ---- the checks can fail: form ----

        [Fact]
        public void A_plain_document_has_no_problems_of_form()
        {
            string text = "# A title\n\nA sentence.\n\n- An item.\n- Another, with a | in it.\n";

            Assert.Empty(DocumentRules.ProblemsOfForm("docs/A.md", text));
        }

        [Fact]
        public void A_table_is_found_with_its_line()
        {
            string text = "# A title\n\n| File | What |\n|---|---|\n| a | b |\n";

            IReadOnlyList<string> problems = DocumentRules.ProblemsOfForm("docs/A.md", text);

            Assert.Equal(3, problems.Count);
            Assert.StartsWith("docs/A.md, line 3: a table.", problems[0]);
        }

        /// <summary>
        /// The rule for documents has no long dash (round 137): the manual held nine, and no
        /// check looked for one. A hyphen and a range of numbers are no long dash.
        /// </summary>
        [Fact]
        public void A_long_dash_is_found_with_its_line()
        {
            string text = "# A title\n\nOne thing — and another.\n\nA range of 2-3, and a well-known word.\n";

            string problem = Assert.Single(DocumentRules.ProblemsOfForm("docs/A.md", text));
            Assert.StartsWith("docs/A.md, line 3: a long dash.", problem);
        }

        [Fact]
        public void A_line_that_starts_with_a_bar_inside_a_block_of_code_is_no_table()
        {
            string text = "Run this:\n\n```powershell\nGet-Thing `\n  | Sort-Object\n```\n";

            Assert.Empty(DocumentRules.ProblemsOfForm("docs/A.md", text));
        }

        [Fact]
        public void A_line_one_character_too_long_is_found_and_one_at_the_limit_is_not()
        {
            string atLimit = new string('a', DocumentRules.LineLimit);

            Assert.Empty(DocumentRules.ProblemsOfForm("docs/A.md", atLimit + "\n"));
            string problem = Assert.Single(DocumentRules.ProblemsOfForm("docs/A.md", "short\n" + atLimit + "a\n"));
            Assert.StartsWith("docs/A.md, line 2: 601 characters", problem);
        }

        [Fact]
        public void A_long_line_in_a_block_of_code_is_left_alone_and_one_after_it_is_found()
        {
            string longLine = new string('a', DocumentRules.LineLimit + 1);

            string problem = Assert.Single(DocumentRules.ProblemsOfForm("docs/A.md", "```\n" + longLine + "\n```\n" + longLine + "\n"));
            Assert.StartsWith("docs/A.md, line 4: 601 characters", problem);
        }

        // ---- the checks can fail: size ----

        [Theory]
        [InlineData("docs/FIELD-TESTS.md", DocumentRules.OwnerReadLimit)]
        [InlineData("docs/FIELD-TESTS-SCENES.md", DocumentRules.OwnerReadLimit)]
        [InlineData("docs/FIELD-TESTS-SPECIAL.md", DocumentRules.OwnerReadLimit)]
        [InlineData("docs/FIELD-TESTS-MAP.md", DocumentRules.OwnerReadLimit)]
        [InlineData("docs/FIELD-TESTS-KINGDOM.md", DocumentRules.OwnerReadLimit)]
        [InlineData("docs/FIELD-TESTS-SCREENS.md", DocumentRules.OwnerReadLimit)]
        [InlineData("docs/FIELD-TESTS-LANGUAGES.md", DocumentRules.OwnerReadLimit)]
        [InlineData("docs/OPEN-QUESTIONS.md", DocumentRules.OwnerReadLimit)]
        [InlineData("docs/STATUS.md", DocumentRules.StatusLimit)]
        [InlineData("docs/BACKLOG.md", DocumentRules.OpenedWholeLimit)]
        [InlineData("README.md", DocumentRules.OpenedWholeLimit)]
        [InlineData("docs/history/0113-0199/round-0113-the-documents.md", DocumentRules.RecordLimit)]
        [InlineData("docs/history/README.md", DocumentRules.OpenedWholeLimit)]
        [InlineData(".claude/rules/sound.md", DocumentRules.RuleFileLimit)]
        [InlineData(".claude/skills/finish-round/SKILL.md", DocumentRules.OpenedWholeLimit)]
        public void A_document_one_character_past_its_limit_is_found_and_one_at_the_limit_is_not(string name, int limit)
        {
            Assert.Equal(limit, DocumentRules.LimitFor(name));
            Assert.Null(DocumentRules.ProblemOfSize(name, limit));

            string? problem = DocumentRules.ProblemOfSize(name, limit + 1);
            Assert.NotNull(problem);
            Assert.StartsWith($"{name} has {limit + 1} characters, more than {limit}.", problem);
        }

        [Fact]
        public void The_message_for_a_document_names_the_remedy_and_never_trimming()
        {
            string problem = DocumentRules.ProblemOfSize("docs/FIELD-TESTS.md", DocumentRules.OwnerReadLimit + 1)!;

            Assert.Contains("Split it by purpose, or move what is far off into a second file.", problem);
            Assert.Contains("Never trim a tracked item", problem);
        }

        [Fact]
        public void The_message_for_a_rounds_record_says_what_a_record_holds()
        {
            string problem = DocumentRules.ProblemOfSize("docs/history/0200-0299/round-0200-first.md", DocumentRules.RecordLimit + 1)!;

            Assert.Contains("belongs in its own document", problem);
        }

        [Fact]
        public void The_manual_has_no_limit_on_its_size()
        {
            Assert.Null(DocumentRules.LimitFor(Manual));
            Assert.Null(DocumentRules.ProblemOfSize(Manual, 500000));
        }

        // ---- the checks can fail: an item's short name ----

        [Fact]
        public void A_short_name_that_two_items_have_is_found_in_one_document_and_over_two()
        {
            var documents = new Dictionary<string, string>
            {
                ["docs/A.md"] = "# A\n\n- **S4.** Walk.\n- **S5.** Run.\n- **S5.** Run again.\n",
                ["docs/B.md"] = "# B\r\n\r\n- **S14.** Ride.\r\n- **S4.** Swim.\r\n",
            };

            Assert.Equal(
                new[]
                {
                    "S4 begins 2 items, in docs/A.md and docs/B.md. The newer one takes the next free number.",
                    "S5 begins 2 items, in docs/A.md. The newer one takes the next free number.",
                },
                DocumentRules.ProblemsOfShortNames(documents));
        }

        /// <summary>An item is told of in other places: inside another item's line, and at a line's start in a round's record.</summary>
        [Fact]
        public void An_item_that_is_only_told_of_is_no_second_item()
        {
            var documents = new Dictionary<string, string>
            {
                ["docs/A.md"] = "- **S4.** Walk, as in **S5.** and S6.\n- **S5.** Run.\n- **6. A sounds screen.** Later.\n- **6. A sounds screen.** Once more.\n",
                ["docs/history/0113-0199/round-0146-first.md"] = "- **S4.** Confirmed by the owner.\n",
            };

            Assert.Empty(DocumentRules.ProblemsOfShortNames(documents));
        }

        // ---- the checks can fail: files that are named ----

        [Fact]
        public void A_named_file_that_is_there_is_no_problem()
        {
            string root = ScratchRepository();
            string text = "See `docs/Other.md`, `src/BannerlordAccess/Services/Thing.cs`, `Services/Thing.cs`, `Services/Thing`, "
                + "the folder `Services/` and `tools\\run.ps1 -Quiet`. Also [the other one](Other.md), [its top](Other.md#other), "
                + "[the front page](../README.md#start-and-a-first-step) and [below](#a-heading-of-its-own).\n\n## A heading of its own\n";

            Assert.Empty(DocumentRules.ProblemsOfLinks(root, "docs/A.md", text));
        }

        [Theory]
        [InlineData("`docs/Gone.md`")]
        [InlineData("`src/BannerlordAccess/Services/Gone.cs`")]
        [InlineData("`Services/Gone.cs`")]
        [InlineData("`Services/Gone`")]
        [InlineData("`tools\\gone.ps1 -Quiet`")]
        [InlineData("`Audio/`")]
        public void A_named_file_that_is_not_there_is_found(string named)
        {
            string root = ScratchRepository();

            string problem = Assert.Single(DocumentRules.ProblemsOfLinks(root, "docs/A.md", "See " + named + "."));
            Assert.Equal($"docs/A.md names {named}, which is not in the repository.", problem);
        }

        [Fact]
        public void A_link_to_a_file_that_is_not_there_is_found()
        {
            string root = ScratchRepository();

            string problem = Assert.Single(DocumentRules.ProblemsOfLinks(root, "docs/A.md", "See [it](Gone.md)."));
            Assert.Equal("docs/A.md links to Gone.md, which is not there.", problem);
        }

        [Theory]
        [InlineData("../README.md#start")]
        [InlineData("Other.md#Other")]
        [InlineData("#the-end")]
        [InlineData("#the-opening")]
        [InlineData("../docs#start")]
        public void A_link_to_a_heading_that_is_not_there_is_found(string link)
        {
            string root = ScratchRepository();

            string problem = Assert.Single(DocumentRules.ProblemsOfLinks(root, "docs/A.md", "See [it](" + link + ").\n\n```\n# The end\n```\n"));
            Assert.Equal($"docs/A.md links to {link}, and no heading there has that name.", problem);
        }

        [Theory]
        [InlineData("`Modules\\BannerlordAccess\\Logs`")]
        [InlineData("`dist\\sound-auditions`")]
        [InlineData("`.git\\info\\privacy-terms.txt`")]
        [InlineData("`docs/history/<range>/round-NNNN-<title>.md`")]
        [InlineData("`KnownScreens.<Family>.cs`")]
        [InlineData("`tools/*.ps1`")]
        [InlineData("`ScreenDescriptor.Validate`")]
        [InlineData("`Input.IsKeyDown`")]
        [InlineData("`dotnet test`")]
        [InlineData("[the game's site](https://example.com/page)")]
        public void What_names_no_file_of_the_repository_is_left_alone(string text)
        {
            string root = ScratchRepository();

            Assert.Empty(DocumentRules.ProblemsOfLinks(root, "docs/A.md", "See " + text + "."));
        }

        // ---- the checks can fail: how a source file says what it is ----

        [Fact]
        public void A_source_file_that_says_what_it_is_has_no_problem()
        {
            string text = "using System;\n\nnamespace A\n{\n    /// <summary>\n    /// What it is.\n    /// </summary>\n    public sealed class Thing\n    {\n    }\n}\n";

            Assert.Null(DocumentRules.ProblemOfOpening("src/A/Thing.cs", text));
        }

        [Theory]
        [InlineData("    public sealed class Thing", "Thing")]
        [InlineData("    internal static partial class Thing", "Thing")]
        [InlineData("    public interface IThing", "IThing")]
        [InlineData("    public enum Thing", "Thing")]
        [InlineData("    internal readonly struct Thing", "Thing")]
        public void A_source_file_whose_type_has_no_comment_is_found(string declaration, string type)
        {
            string text = "using System;\n\nnamespace A\n{\n" + declaration + "\n    {\n        /// <summary>A member's comment does not count.</summary>\n        public int Value;\n    }\n}\n";

            Assert.Equal($"src/A/Thing.cs does not say what it is. Put a /// <summary> right above the type {type}.", DocumentRules.ProblemOfOpening("src/A/Thing.cs", text));
        }

        [Fact]
        public void A_small_type_that_comes_first_does_not_stand_for_its_file()
        {
            const string Helper = "    /// <summary>One part of a thing.</summary>\n    public enum ThingPart\n    {\n        One,\n    }\n\n";
            const string Own = "    public sealed class Thing\n    {\n    }\n";

            Assert.Equal(
                "src/A/Thing.cs does not say what it is. Put a /// <summary> right above the type Thing.",
                DocumentRules.ProblemOfOpening("src/A/Thing.cs", "namespace A\n{\n" + Helper + Own + "}\n"));
            Assert.Null(DocumentRules.ProblemOfOpening(
                "src/A/Thing.cs",
                "namespace A\n{\n    public enum ThingPart\n    {\n        One,\n    }\n\n    /// <summary>What the file is.</summary>\n" + Own + "}\n"));
        }

        [Fact]
        public void A_file_of_a_class_in_parts_is_named_after_the_class()
        {
            string text = "namespace A\n{\n    /// <summary>The menus of the catalog.</summary>\n    public static partial class Catalog\n    {\n    }\n}\n";

            Assert.Null(DocumentRules.ProblemOfOpening("src/A/Catalog.Menus.cs", text));
        }

        [Fact]
        public void The_comment_has_to_stand_right_above_the_type_with_only_attributes_between()
        {
            const string Comment = "    /// <summary>What it is.</summary>\n";
            const string Type = "    public sealed class Thing\n    {\n    }\n}\n";

            Assert.Null(DocumentRules.ProblemOfOpening("src/A/Thing.cs", "namespace A\n{\n" + Comment + "    [Serializable]\n" + Type));
            Assert.NotNull(DocumentRules.ProblemOfOpening("src/A/Thing.cs", "namespace A\n{\n" + Comment + "    public delegate void Told();\n" + Type));
        }

        [Fact]
        public void A_source_file_that_declares_no_type_has_no_problem()
        {
            string text = "using System.Runtime.CompilerServices;\n\n[assembly: InternalsVisibleTo(\"Tests\")]\n";

            Assert.Null(DocumentRules.ProblemOfOpening("src/A/AssemblyInfo.cs", text));
        }

        private string ScratchRepository()
        {
            Directory.CreateDirectory(Path.Combine(_scratch, "docs"));
            Directory.CreateDirectory(Path.Combine(_scratch, "tools"));
            Directory.CreateDirectory(Path.Combine(_scratch, "src", "BannerlordAccess", "Services"));
            File.WriteAllText(Path.Combine(_scratch, "README.md"), "# Front page\n\n## Start, and a \"`first`\" step\n");
            File.WriteAllText(Path.Combine(_scratch, "docs", "Other.md"), "# Other\n");
            File.WriteAllText(Path.Combine(_scratch, "tools", "run.ps1"), "exit 0\n");
            File.WriteAllText(Path.Combine(_scratch, "src", "BannerlordAccess", "Services", "Thing.cs"), "// a thing\n");
            return _scratch;
        }
    }
}
