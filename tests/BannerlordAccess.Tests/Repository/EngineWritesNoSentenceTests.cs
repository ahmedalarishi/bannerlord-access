using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BannerlordAccess.PrivacyScan.Git;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// The engine serves any screen, and what it says is handed to it: by the screen's
    /// description, or by the home of its own few sentences, EngineWords (round 169). No file of
    /// the engine writes a text where it is spoken. The search is the one that counts the
    /// sentences in game-facing code, GameFacingText: a text that reads like a sentence, and a
    /// text in a call that speaks, which finds a single word too. A search of a pattern, not a
    /// proof: one word, or a sentence that begins with a small letter, is not found where it is
    /// kept first and spoken afterwards.
    /// </summary>
    public class EngineWritesNoSentenceTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>The files of the engine: the one class that reads any screen from its description.</summary>
        private const string Engine = RepositoryTree.ModSource + "Narration/NarrationCoordinator";

        /// <summary>The texts that a file writes where it speaks them, each with its line.</summary>
        internal static IEnumerable<string> WrittenIn(string name, string code)
        {
            IReadOnlyList<string> sentences = GameFacingText.SentencesIn(code);
            return GameFacingText.TextsIn(code)
                .Where(text => text.IsSpoken || sentences.Contains(text.Written))
                .Select(text => $"{name}, line {text.Line}: {text.Written}");
        }

        [Fact]
        public void No_file_of_the_engine_writes_a_text_where_it_is_spoken()
        {
            List<string> engine = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith(Engine, StringComparison.Ordinal))
                .ToList();

            // The engine's files have to be among those looked at: the test must not pass on nothing.
            Assert.Contains(Engine + ".cs", engine);
            Assert.True(engine.Count > 1, "The engine is more than one file.");

            List<string> found = engine
                .SelectMany(name => WrittenIn(name, File.ReadAllText(RepositoryTree.FullPath(Root, name))))
                .ToList();
            Assert.True(
                found.Count == 0,
                "A file of the engine writes what it says itself. A sentence of the engine's own belongs in EngineWords, "
                + "and one of a screen's in that screen's description:\n" + string.Join("\n", found));
        }

        [Theory]
        [InlineData("_screenReader.Announce(\"Board.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(\"Nothing to go back to.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(text.Length > 0 ? text : \"No objectives.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("private const string NoEncyclopediaEntry = \"No encyclopedia entry here.\";", 1)]
        [InlineData("_log, \"grid gesture\", \"The board could not be read.\", () => gesture(context.Grid!));", 1)]
        [InlineData("return isOpen ? \"The page is open.\" : \"The page is closed.\";", 2)]
        [InlineData("_screenReader.Announce(\n    \"Grid.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(\"No more headings in this dialog.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(\"No more headings for \" + nameof(NarrationCoordinator) + \".\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(EngineWords.NoObjectives, AnnouncementPriority.Interrupt);", 0)]
        [InlineData("_screenReader.Announce(context.Grid.Name, AnnouncementPriority.Interrupt);", 0)]
        [InlineData("_log.Warn($\"Back requested but companion '{name}' is not available.\");", 0)]
        [InlineData("string? outcome = ReflectionAccess.Guard<string?>(_log, \"a row's own Enter\", null, enter);", 0)]
        [InlineData("/// Speaks \"No objectives.\" when nothing composes.", 0)]
        [InlineData("string method = context.Descriptor.ItemEncyclopediaMethod ?? \"ExecuteOpenEncyclopedia\";", 0)]
        public void A_text_written_where_it_is_spoken_is_found(string code, int found)
        {
            Assert.Equal(found, WrittenIn("Sample.cs", code).Count());
        }

        [Fact]
        public void A_find_names_its_file_its_line_and_the_text()
        {
            Assert.Equal(
                new[] { "Sample.cs, line 3: \"Board.\"" },
                WrittenIn("Sample.cs", "int x = 0;\n\n_screenReader.Announce(\"Board.\", priority);\n"));
        }
    }
}
