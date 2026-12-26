using System;
using System.IO;
using System.Linq;
using System.Text;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Repository
{
    /// <summary>
    /// <c>tools/dev/game-api-diff/resolve.py</c> follows the paths by which a hand-built list reads
    /// the game, member by member, through a dump of one version of the game (round 169). The
    /// contract test does that for the names a screen declares, and sees no others. The dump
    /// here is made up, in the words that the dump program beside the script writes
    /// (Program.cs). In it a clan has fiefs, a fief is a town or a castle, a town alone has
    /// walls, and a castle alone has a keep.
    /// </summary>
    public sealed class GameApiResolveScriptTests : IClassFixture<PythonDriver>, IDisposable
    {
        private const string Script = "tools/dev/game-api-diff/resolve.py";

        private const string Panels =
            "F Game.Panels.ClanVM::MostFiefs : System.Int32 static = 9 private\n"
            + "F Game.Panels.ClanVM::_leader : Game.Panels.HeroVM private\n"
            + "M Game.Panels.ClanVM::ExecuteClose() : System.Void public\n"
            + "P Game.Panels.CastleVM::Keep : System.String {public get; public set;}\n"
            + "P Game.Panels.ClanVM::Fiefs : Game.Panels.FiefsVM {public get; public set;}\n"
            + "P Game.Panels.FiefVM::Name : System.String {public get; public set;}\n"
            + "P Game.Panels.FiefsVM::Items : Game.Library.BindingList`1[[Game.Panels.FiefVM, Game.Panels, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null]] {public get; public set;}\n"
            + "P Game.Panels.FiefsVM::Title : System.String {public get; private set;}\n"
            + "P Game.Panels.HeroVM::Name : System.String {public get; public set;}\n"
            + "P Game.Panels.TownVM::Walls : System.Int32 {public get; public set;}\n"
            + "T Game.Panels.CastleVM [class] : Game.Panels.FiefVM\n"
            + "T Game.Panels.ClanVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.FiefVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.FiefsVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.HeroVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.TownVM [class] : Game.Panels.FiefVM\n";

        /// <summary>The base of them all stands in a library of its own, and so in a file of its own.</summary>
        private const string Library =
            "M Game.Library.ViewModel::RefreshValues() : System.Void public\n"
            + "T Game.Library.ViewModel [class] : System.Object\n";

        private static readonly string Root = RepositoryTree.Root;

        private readonly PythonDriver _python;

        private readonly ManyScriptsFolder _scratch = new ManyScriptsFolder("game-api-resolve");

        public GameApiResolveScriptTests(PythonDriver python)
        {
            _python = python;
            Write(Panels, "dump", "Game.Panels.txt");
            Write(Library, "dump", "Game.Library.txt");
        }

        public void Dispose() => _scratch.Dispose();

        private void Write(string text, params string[] file) => File.WriteAllText(_scratch.File(file), text, new UTF8Encoding(false));

        /// <summary>
        /// Asks for the paths behind each type, a line for each, and gives what the script said. It
        /// ends with 1 as soon as one line has the mark of what is missing, and else with 0.
        /// </summary>
        private string[] Ask(params string[] checks)
        {
            Write(string.Join("\n", checks) + "\n", "checks.txt");
            (int exitCode, string output) = _python.Run(Root, Script, Path.Combine(_scratch.Path, "dump"), _scratch.File("checks.txt"));
            string[] said = output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.True(exitCode == (said.Any(line => line.StartsWith("!! ", StringComparison.Ordinal)) ? 1 : 0), "It ended with " + exitCode + ":\n" + output);
            return said;
        }

        [Fact]
        public void A_path_leads_from_member_to_member_through_properties_and_fields()
        {
            Assert.Equal(
                new[]
                {
                    "   ClanVM.Fiefs.Title: ok -> System.String",
                    "   ClanVM._leader.Name: ok -> System.String",
                    "   ClanVM.MostFiefs: ok -> System.Int32",
                },
                Ask("Game.Panels.ClanVM Fiefs.Title _leader.Name MostFiefs"));
        }

        [Fact]
        public void A_method_counts_as_a_member()
        {
            Assert.StartsWith("   ClanVM.ExecuteClose: ok", Assert.Single(Ask("Game.Panels.ClanVM ExecuteClose")));
        }

        [Fact]
        public void A_member_that_is_not_there_is_marked_and_named_with_the_type_that_lacks_it()
        {
            Assert.Equal(
                new[]
                {
                    "!! ClanVM.Fiefs.Gone: MISSING 'Gone' on ['Game.Panels.FiefsVM']",
                    "!! ClanVM.Gone.Title: MISSING 'Gone' on ['Game.Panels.ClanVM']",
                },
                Ask("Game.Panels.ClanVM Fiefs.Gone Gone.Title"));
        }

        /// <summary>
        /// The object behind a property may be of any type that derives from the one the property is
        /// declared with, also by way of another. What only a sibling of its type has is not there.
        /// </summary>
        [Fact]
        public void A_member_of_a_base_or_of_a_derived_type_counts_and_a_siblings_does_not()
        {
            Assert.Equal(
                new[]
                {
                    "   TownVM.Name: ok -> System.String",
                    "!! TownVM.Keep: MISSING 'Keep' on ['Game.Panels.TownVM']",
                    "   FiefVM.Walls: ok -> System.Int32",
                },
                Ask("Game.Panels.TownVM Name Keep", "Game.Panels.FiefVM Walls"));
            Assert.Equal(
                new[] { "   TownVM.RefreshValues: ok -> Game.Panels.TownVM", "   ViewModel.Walls: ok -> System.Int32" },
                Ask("Game.Panels.TownVM RefreshValues", "Game.Library.ViewModel Walls"));
        }

        [Fact]
        public void With_an_at_sign_the_paths_are_followed_from_what_a_list_holds()
        {
            Assert.Equal(
                new[] { "   FiefVM.Name: ok -> System.String", "!! FiefVM.Gone: MISSING 'Gone' on ['Game.Panels.FiefVM']" },
                Ask("@Game.Panels.FiefsVM::Items Name Gone"));

            // One is no list, and the other is not there.
            Assert.Equal(
                new[] { "!! @Game.Panels.FiefsVM::Title: list element type unknown", "!! @Game.Panels.FiefsVM::Gone: list element type unknown" },
                Ask("@Game.Panels.FiefsVM::Title Name", "@Game.Panels.FiefsVM::Gone Name"));
        }

        [Fact]
        public void A_type_that_is_not_there_is_marked_and_a_note_asks_for_nothing()
        {
            Assert.Equal(
                new[] { "!! Game.Panels.GoneVM: TYPE MISSING" },
                Ask("# Game.Panels.NoteVM Name", string.Empty, "Game.Panels.GoneVM Name"));
        }
    }
}
