using System;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// <c>tools/dev/game-api-diff/analyze.py</c> compares two versions of the game and names every
    /// type and member that went or changed and that the mod's source names in a text (round
    /// 169). It is the first look after a game update: the compiler does not see what the mod
    /// reads by name. The versions here are made up, in the words that the dump program beside
    /// the script writes (Program.cs), and so is the mod's source.
    /// </summary>
    public sealed class GameApiAnalyzeScriptTests : IClassFixture<PythonDriver>, IDisposable
    {
        private const string Script = "tools/dev/game-api-diff/analyze.py";

        /// <summary>What begins the line of a property in a dump.</summary>
        private const string Fief = "P Game.Panels.FiefVM::";
        private const string Map = "P Game.Panels.MapVM::";

        private const string Went = "== MEMBERS REMOVED whose name appears in our strings: ";
        private const string Changed = "== MEMBERS CHANGED whose name appears in our strings: ";
        private const string TypesNamed = "== OUR TYPE-NAME STRINGS that resolve to a removed/moved type";

        private static readonly string Root = RepositoryTree.Root;

        private readonly PythonDriver _python;

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("game-api-analyze");

        public GameApiAnalyzeScriptTests(PythonDriver python)
        {
            _python = python;
        }

        public void Dispose() => _scratch.Dispose();

        private void Write(string file, params string[] lines) =>
            File.WriteAllText(_scratch.File(file.Split('/')), string.Concat(lines.Select(line => line + "\n")), new UTF8Encoding(false));

        /// <summary>The line of a dump that names a type.</summary>
        private static string Type(string name) => "T " + name + " [class] : Game.Library.ViewModel";

        /// <summary>Compares the two versions, and gives the report's lines, with what the script said as the last.</summary>
        private string[] Compare(string before = "old", string after = "new")
        {
            (int exitCode, string output) = _python.Run(
                Root,
                Script,
                Path.Combine(_scratch.Path, before),
                Path.Combine(_scratch.Path, after),
                Path.Combine(_scratch.Path, "mod"),
                Path.Combine(_scratch.Path, "report"));
            Assert.True(exitCode == 0, output);
            return Read("report.txt").Concat(new[] { output.Trim() }).ToArray();
        }

        /// <summary>The lines of a file that the script wrote.</summary>
        private string[] Read(string file) => File.ReadAllLines(_scratch.File("report", file));

        /// <summary>The lines of a report below a heading, up to the next one or to the script's last word.</summary>
        private static string[] Under(string heading, string[] report) =>
            report.SkipWhile(line => line != heading).Skip(1).TakeWhile(line => line.StartsWith("   ", StringComparison.Ordinal)).ToArray();

        [Fact]
        public void A_member_that_went_is_named_with_what_it_was_and_where_the_mod_names_it()
        {
            Write(
                "old/Game.Panels.txt",
                "C Game.Panels.FiefVM::.ctor() public",
                "M Game.Panels.FiefVM::get_GovernorText() : System.String public",
                Fief + "GovernorText : System.String {public get;}",
                Fief + "Name : System.String {public get; public set;}",
                Type("Game.Panels.FiefVM"));
            Write(
                "new/Game.Panels.txt",
                "C Game.Panels.FiefVM::.ctor() public",
                Fief + "Name : System.String {public get; public set;}",
                Type("Game.Panels.FiefVM"));
            Write("mod/Narration/Fiefs.cs", "Text(clan, \"Name\");", "Text(clan, \"Fiefs.GovernorText\");");

            Assert.Equal(
                new[]
                {
                    "   Game.Panels.FiefVM::GovernorText",
                    "      was: " + Fief + "GovernorText : System.String {public get;}",
                    @"      ours: Narration\Fiefs.cs:2",
                },
                Under(Went + "1", Compare()));
        }

        [Fact]
        public void A_member_that_changed_is_named_with_what_it_was_and_what_it_is()
        {
            Write(
                "old/Game.Panels.txt",
                "M Game.Panels.FiefVM::ExecuteOpen() : System.Void public",
                Fief + "Income : System.Int32 {public get; public set;}",
                Type("Game.Panels.FiefVM"));
            Write(
                "new/Game.Panels.txt",
                "M Game.Panels.FiefVM::ExecuteOpen(System.Boolean) : System.Void public",
                Fief + "Income : System.Single {public get; public set;}",
                Type("Game.Panels.FiefVM"));
            Write("mod/Fiefs.cs", "Press(fief, \"ExecuteOpen\");", "Text(fief, \"HasIncome?Income\");");

            Assert.Equal(
                new[]
                {
                    "   Game.Panels.FiefVM::ExecuteOpen",
                    "      - M Game.Panels.FiefVM::ExecuteOpen() : System.Void public",
                    "      + M Game.Panels.FiefVM::ExecuteOpen(System.Boolean) : System.Void public",
                    "      ours: Fiefs.cs:1",
                    "   Game.Panels.FiefVM::Income",
                    "      - " + Fief + "Income : System.Int32 {public get; public set;}",
                    "      + " + Fief + "Income : System.Single {public get; public set;}",
                    "      ours: Fiefs.cs:2",
                },
                Under(Changed + "2", Compare()));
        }

        /// <summary>
        /// Every kind in which a name can stand on one line: behind a composed or a verbatim text,
        /// in a path that is composed itself, inside a composed text, and in a path with its label.
        /// </summary>
        [Theory]
        [InlineData("Say($\"{count} fiefs\", Text(fief, \"Walls\"));")]
        [InlineData("Say(@\"\\s+\", Text(fief, \"Walls\"));")]
        [InlineData("Text(clan, $\"{side}.Walls\");")]
        [InlineData("Say($\"{(open ? Text(fief, \"Name\") : Text(fief, \"Walls\"))}\");")]
        [InlineData("Row(\"HasWalls?Fiefs.Walls=Fief.Name\");")]
        [InlineData("Row(condition + \"?Fiefs.Walls.\" + member);")]
        [InlineData("Row(label + \"=Walls?\" + path);")]
        [InlineData("Row(owner + \".Walls.Name\");")]
        [InlineData("Row(\"Walls=\" + label);")]
        public void A_name_counts_in_every_kind_of_text(string source)
        {
            Write("old/Game.Panels.txt", Fief + "Walls : System.Int32 {public get;}", Type("Game.Panels.FiefVM"));
            Write("new/Game.Panels.txt", Type("Game.Panels.FiefVM"));
            Write("mod/Fiefs.cs", source);

            Assert.EndsWith(" removed_hits=1 changed_hits=0", Compare().Last());
        }

        /// <summary>The report shows a few places of each and has to say what it left out: whoever mends from it goes by its lists.</summary>
        [Fact]
        public void Where_the_mod_names_something_in_many_places_the_report_says_how_many_it_left_out()
        {
            Write("old/Game.Panels.txt", Fief + "Income : System.Int32 {public get;}", Fief + "Walls : System.Int32 {public get;}", Type("Game.Panels.FiefVM"), Type("Game.Panels.OfferVM"));
            Write("new/Game.Panels.txt", Fief + "Income : System.Single {public get;}", Type("Game.Panels.FiefVM"));
            Write("mod/Fiefs.cs", Enumerable.Repeat("Row(\"OfferVM\", \"Walls\", \"Income\");", 8).ToArray());

            string[] report = Compare();

            Assert.Equal(
                new[] { "used at Fiefs.cs:1", "used at Fiefs.cs:2", "used at Fiefs.cs:3", "used at Fiefs.cs:4", "used at Fiefs.cs:5", "used at Fiefs.cs:6", "used at 2 more" },
                Under(TypesNamed, report).Skip(1).Select(line => line.Trim()));
            Assert.Equal(
                new[] { "ours: Fiefs.cs:1", "ours: Fiefs.cs:2", "ours: Fiefs.cs:3", "ours: Fiefs.cs:4", "ours: 4 more" },
                Under(Went + "1", report).Skip(2).Select(line => line.Trim()));
            Assert.Equal(
                new[] { "ours: Fiefs.cs:1", "ours: Fiefs.cs:2", "ours: Fiefs.cs:3", "ours: 5 more" },
                Under(Changed + "1", report).Skip(3).Select(line => line.Trim()));
        }

        /// <summary>
        /// A name in a comment or in a sentence is not one that the mod reads by name. Neither is one
        /// in the code between two texts, which the compiler sees, or in what a build left behind.
        /// </summary>
        [Fact]
        public void A_member_that_the_source_does_not_name_is_passed_over()
        {
            Write("old/Game.Panels.txt", Fief + "Moat : System.Int32 {public get;}", Fief + "Walls : System.Int32 {public get;}", Type("Game.Panels.FiefVM"));
            Write("new/Game.Panels.txt", Fief + "Moat : System.Single {public get;}", Type("Game.Panels.FiefVM"));
            Write(
                "mod/Fiefs.cs",
                "    // \"Walls\" and \"Moat\" are not read.",
                "Log(\"Cannot read Fief.Walls or Fief.Moat\");",
                "Log(\"walls\".PadRight(Fief.Walls.Width,\"-\"[0]));",
                "Log(\"moat\"+Fief.Moat.Depth==\"moat0\");");
            Write("mod/obj/Fiefs.cs", "Text(fief, \"Walls\");");
            Write("mod/bin/Fiefs.cs", "Text(fief, \"Walls\");");
            Write("mod/notes.txt", "\"Walls\"");

            Assert.EndsWith(" removed_hits=0 changed_hits=0", Compare().Last());
        }

        /// <summary>
        /// A type counts by its whole name and by the last part of it, also where it stands inside
        /// another. A last part of three letters or fewer does not count: such a word stands in
        /// many texts that name no type.
        /// </summary>
        [Fact]
        public void A_type_that_went_or_moved_is_named_with_where_it_is_now_and_where_the_mod_names_it()
        {
            Write("old/Game.Panels.txt", Type("Game.Panels.Bar"), Type("Game.Panels.BarterVM"), Type("Game.Panels.PopupsVM+OfferVM"));
            Write("old/Game.Relics.txt", Type("Game.Relics.RelicVM"));
            Write("new/Game.Map.txt", Type("Game.Map.MapVM"));
            Write("new/Game.Panels.txt", Type("Game.Trade.BarterVM"));
            Write("mod/Screens.cs", "Say(\"Bar\");", "Register(\"Game.Panels.Bar\");", "Register(\"Game.Panels.BarterVM\");", "Register(\"Popups.OfferVM\");");

            string[] report = Compare();

            Assert.Equal(
                new[]
                {
                    "   Game.Panels.Bar (Game.Panels) now: GONE",
                    "      used at Screens.cs:2",
                    "   Game.Panels.BarterVM (Game.Panels) now: ['Game.Trade.BarterVM']",
                    "      used at Screens.cs:3",
                    "   Game.Panels.PopupsVM+OfferVM (Game.Panels) now: GONE",
                    "      used at Screens.cs:4",
                },
                Under(TypesNamed, report));

            // What went is counted and listed whether the mod names it or not, for whoever reads on by hand.
            Assert.Equal(
                new[]
                {
                    "== ASSEMBLIES removed: Game.Relics",
                    "== ASSEMBLIES added: Game.Map",
                    "== TYPES removed or moved: 4",
                    "   of which a same-named type exists elsewhere: 1",
                },
                report.Take(4));
            Assert.Equal(new[] { "   Game.Panels: Game.Panels.BarterVM -> now Game.Trade.BarterVM" }, Read("moved_types.txt"));
            Assert.Equal(
                new[] { "Game.Panels: Game.Panels.Bar", "Game.Panels: Game.Panels.BarterVM", "Game.Panels: Game.Panels.PopupsVM+OfferVM", "Game.Relics: Game.Relics.RelicVM" },
                Read("removed_types.txt"));
        }

        [Fact]
        public void A_type_that_stands_in_another_library_under_its_old_name_is_still_there_and_its_members_are_compared()
        {
            Write("old/Game.Panels.txt", Map + "Speed : System.Int32 {public get;}", Map + "Weather : System.String {public get;}", Type("Game.Panels.MapVM"));
            Write("new/Game.Map.txt", Map + "Speed : System.Int32 {public get;}", Type("Game.Panels.MapVM"));
            Write("mod/Screens.cs", "Register(\"Game.Panels.MapVM\");", "Text(map, \"Speed\");", "Text(map, \"Weather\");");

            string[] report = Compare();

            Assert.Empty(Under(TypesNamed, report));
            Assert.Equal(
                new[] { "   Game.Panels.MapVM::Weather", "      was: " + Map + "Weather : System.String {public get;}", "      ours: Screens.cs:3" },
                Under(Went + "1", report));
            Assert.EndsWith(" removed_types=0 removed_hits=1 changed_hits=0", report.Last());
        }

        /// <summary>The dump program leaves a line that begins with "!" where it could not read a type's members. Such a line stops nothing.</summary>
        [Fact]
        public void A_version_compared_with_itself_gives_a_report_that_counts_nothing()
        {
            Write("old/Game.Panels.txt", "! Game.Panels.OddVM fields: FileNotFoundException", Fief + "Name : System.String {public get;}", Type("Game.Panels.FiefVM"), Type("Game.Panels.OddVM"));
            Write("mod/Fiefs.cs", "Register(\"Game.Panels.FiefVM\");", "Text(fief, \"Name\");");

            Assert.Equal(
                new[]
                {
                    "== ASSEMBLIES removed: ",
                    "== ASSEMBLIES added: ",
                    "== TYPES removed or moved: 0",
                    "   of which a same-named type exists elsewhere: 0",
                    TypesNamed,
                    Went + "0",
                    Changed + "0",
                    "segments=4 fulls=2 removed_types=0 removed_hits=0 changed_hits=0",
                },
                Compare("old", "old"));
        }
    }
}
