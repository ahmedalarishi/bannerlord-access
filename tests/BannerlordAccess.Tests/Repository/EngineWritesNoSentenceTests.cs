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
    /// description, or by the home of its own few sentences, EngineWords (round 169). So no file of
    /// the engine writes a text that a player could hear. The search is the one that counts the
    /// sentences in game-facing code, GameFacingText. Here each text with a letter is a find, a
    /// single word too, and one that is kept and spoken on another line. The few that nobody hears,
    /// though they stand in no call of the log, are listed with where they go.
    ///
    /// What is not found: a text without a letter; one that the search takes for the log's, or that
    /// the list names, once the code speaks it as well; and a word that is no text of the engine's,
    /// such as the name of a type, or what another class of the mod hands back.
    /// </summary>
    public class EngineWritesNoSentenceTests
    {
        private static readonly string Root = GitRepository.FindRoot(AppContext.BaseDirectory)
            ?? throw new InvalidOperationException("The tests are not running inside the repository.");

        /// <summary>The files of the engine: the one class that reads any screen from its description.</summary>
        private const string Engine = RepositoryTree.ModSource + "Narration/NarrationCoordinator";

        private const string EndOfATurn = "into the log's line on the end of a turn to the map";

        /// <summary>
        /// The texts that nobody hears, though no call of the log holds them: the file, the text as it
        /// is written, and where it goes. An entry stands for one place, and for none where the text
        /// stands in a call that speaks.
        /// </summary>
        private static readonly (string File, string Text, string Where)[] HeardByNobody =
        {
            (Engine + ".cs", @"$""U+{(int)sign:X4}""", "into the log's line on a content that says nothing yet"),
            (Engine + ".Changes.cs", @"$""bulk move '{method}'""", "the label of a line for the log, kept for two reads"),
            (Engine + ".MapTurn.cs", @"""the player turned back""", EndOfATurn),
            (Engine + ".MapTurn.cs", @"$""'{name}' closed""", EndOfATurn),
            (Engine + ".MapTurn.cs", @"$""'{name}' is not in front any more""", EndOfATurn),
            (Engine + ".MapTurn.cs", @"$""'{name}' shows {shows} now""", EndOfATurn),
            (Engine + ".MapTurn.cs", @"""it cannot be read""", EndOfATurn),
            (Engine + ".Navigation.cs", @"""ExecuteOpenEncyclopedia""", "the name of the game's method that opens a page"),
            (Engine + ".Navigation.cs", @"""the campaign map""", "into the log's line on a page that opened: where its link came from"),
            (Engine + ".Overlays.cs", @"""attach""", "held against the names of the game's properties, and into the log's lines on an overlay that stays quiet"),
        };

        /// <summary>
        /// The texts that the files write for a player, each with its file and its line; and each
        /// listed one that does not stand there any more, or that a call speaks by now.
        /// </summary>
        internal static List<string> WrittenIn(IEnumerable<(string Name, string Code)> files, params (string File, string Text, string Where)[] heardByNobody)
        {
            var problems = new List<string>();
            var listed = heardByNobody.ToList();
            foreach ((string name, string code) in files)
            {
                foreach ((int line, string written, _, bool isSpoken) in GameFacingText.TextsIn(code))
                {
                    int entry = isSpoken ? -1 : listed.FindIndex(one => one.File == name && one.Text == written);
                    if (entry < 0)
                    {
                        problems.Add($"{name}, line {line}: {written}");
                    }
                    else
                    {
                        listed.RemoveAt(entry);
                    }
                }
            }

            problems.AddRange(listed.Select(one => $"{one.File}: listed as heard by nobody, and not found as that any more: {one.Text} ({one.Where})"));
            return problems;
        }

        [Fact]
        public void No_file_of_the_engine_writes_a_text_that_a_player_could_hear()
        {
            List<string> engine = RepositoryTree.Files(Root, ".cs")
                .Where(name => name.StartsWith(Engine, StringComparison.Ordinal))
                .ToList();

            // The engine's files have to be among those looked at: the test must not pass on nothing.
            Assert.Contains(Engine + ".cs", engine);
            Assert.True(engine.Count > 1, "The engine is more than one file.");

            List<string> found = WrittenIn(engine.Select(name => (name, File.ReadAllText(RepositoryTree.FullPath(Root, name)))), HeardByNobody);
            Assert.True(
                found.Count == 0,
                "A file of the engine writes a text that a player could hear. A sentence of the engine's own belongs in EngineWords, "
                + "and one of a screen's in that screen's description. A text that nobody hears is listed in HeardByNobody, with where it goes:\n"
                + string.Join("\n", found));
        }

        [Theory]
        [InlineData("_screenReader.Announce(\"Board.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(\"Nothing to go back to.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(text.Length > 0 ? text : \"No objectives.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("private const string NoEncyclopediaEntry = \"No encyclopedia entry here.\";", 1)]
        [InlineData("_log, \"grid gesture\", \"The board could not be read.\", () => gesture(context.Grid!));", 1)]
        [InlineData("return isOpen ? \"The page is open.\" : \"The page is closed.\";", 2)]
        [InlineData("_screenReader.Announce(\n    \"Grid.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("string controls = \"controls now, and Down browses them.\";\n_screenReader.Announce(controls, AnnouncementPriority.Interrupt);", 1)]
        [InlineData("string grid = \"Grid\";\n_screenReader.Announce(grid, AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(\"No more headings in this dialog.\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("_screenReader.Announce(\"No more headings for \" + nameof(NarrationCoordinator) + \".\", AnnouncementPriority.Interrupt);", 1)]
        [InlineData("string method = context.Descriptor.ItemEncyclopediaMethod ?? \"ExecuteOpenEncyclopedia\";", 1)]
        [InlineData("_screenReader.Announce(EngineWords.NoObjectives, AnnouncementPriority.Interrupt);", 0)]
        [InlineData("_screenReader.Announce(context.Grid.Name, AnnouncementPriority.Interrupt);", 0)]
        [InlineData("_log.Warn($\"Back requested but companion '{name}' is not available.\");", 0)]
        [InlineData("_log.Warn(\"Search field focus unavailable; using key-capture typing \"\n    + \"(the game's own panel keys stay live).\");", 0)]
        [InlineData("string? outcome = ReflectionAccess.Guard<string?>(_log, \"a row's own Enter\", null, enter);", 0)]
        [InlineData("/// Speaks \"No objectives.\" when nothing composes.", 0)]
        public void A_text_that_a_player_could_hear_is_found(string code, int found)
        {
            Assert.Equal(found, WrittenIn(new[] { ("Sample.cs", code) }).Count);
        }

        [Fact]
        public void A_find_names_its_file_its_line_and_the_text()
        {
            Assert.Equal(
                new[] { "Sample.cs, line 3: \"Board.\"" },
                WrittenIn(new[] { ("Sample.cs", "int x = 0;\n\n_screenReader.Announce(\"Board.\", priority);\n") }));
        }

        /// <summary>An entry of the list excuses its text once, in its own file, and only as long as no call speaks it. One that excuses nothing has to go.</summary>
        [Theory]
        [InlineData("Sample.cs", "EndTheTurn(\"closed\");", 0)]
        [InlineData("Sample.cs", "EndTheTurn(\"closed\");\nstring said = \"closed\";", 1)]
        [InlineData("Another.cs", "EndTheTurn(\"closed\");", 2)]
        [InlineData("Sample.cs", "_screenReader.Announce(\"closed\", priority);", 2)]
        [InlineData("Sample.cs", "EndTheTurn(why);", 1)]
        public void A_listed_text_is_excused_once_and_only_where_no_call_speaks_it(string file, string code, int problems)
        {
            Assert.Equal(problems, WrittenIn(new[] { (file, code) }, ("Sample.cs", "\"closed\"", "into the log")).Count);
        }
    }
}
