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
    /// walls, and a castle alone has a keep. An order of the fiefs is picked in a selector, which
    /// the library has for items of any kind.
    /// </summary>
    public sealed class GameApiResolveScriptTests : IClassFixture<PythonDriver>, IDisposable
    {
        private const string Script = "tools/dev/game-api-diff/resolve.py";

        /// <summary>What .NET writes behind a name that stands between the brackets of a generic type.</summary>
        private const string FromPanels = ", Game.Panels, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";

        private const string Panels =
            "F Game.Panels.ClanVM::MostFiefs : System.Int32 static = 9 private\n"
            + "F Game.Panels.ClanVM::_heirs : Game.Panels.HeroVM[] private\n"
            + "F Game.Panels.ClanVM::_leader : Game.Panels.HeroVM private\n"
            + "M Game.Panels.ClanVM::ExecuteClose() : System.Void public\n"
            + "P Game.Panels.CastleVM::Keep : System.String {public get; public set;}\n"
            + "P Game.Panels.ClanVM::Boxed : Game.Library.BoxVM`1[[Game.Panels.OrderVM" + FromPanels + "]] {public get; public set;}\n"
            + "P Game.Panels.ClanVM::Fiefs : Game.Panels.FiefsVM {public get; public set;}\n"
            + "P Game.Panels.ClanVM::Held : Game.Library.HolderVM`1[[Game.Panels.OrderVM" + FromPanels + "]] {public get; public set;}\n"
            + "P Game.Panels.ClanVM::Order : Game.Library.SelectorVM`1[[Game.Panels.OrderVM" + FromPanels + "]] {public get; public set;}\n"
            + "P Game.Panels.ClanVM::Shares : Game.Library.PairVM`2[[Game.Panels.HeroVM" + FromPanels + "],[Game.Panels.OrderVM" + FromPanels + "]] {public get; public set;}\n"
            + "P Game.Panels.FiefVM::Name : System.String {public get; public set;}\n"
            + "P Game.Panels.FiefsVM::Items : Game.Library.BindingList`1[[Game.Panels.FiefVM" + FromPanels + "]] {public get; public set;}\n"
            + "P Game.Panels.FiefsVM::Title : System.String {public get; private set;}\n"
            + "P Game.Panels.HeroVM::Name : System.String {public get; public set;}\n"
            + "P Game.Panels.OrderVM::Hint : System.String {public get; public set;}\n"
            + "P Game.Panels.TownVM::Walls : System.Int32 {public get; public set;}\n"
            + "T Game.Panels.CastleVM [class] : Game.Panels.FiefVM\n"
            + "T Game.Panels.ClanVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.FiefVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.FiefsVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.HeroVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.OrderPickerVM [class] : Game.Library.PickerVM`1[[Game.Panels.OrderVM" + FromPanels + "]]\n"
            + "T Game.Panels.OrderVM [class] : Game.Library.ViewModel\n"
            + "T Game.Panels.TownVM [class] : Game.Panels.FiefVM\n";

        /// <summary>
        /// The base of them all stands in a library of its own, and so in a file of its own. Of a
        /// generic type it has one line for each member, and none says what T is. Two types that the
        /// holder names are of a library that the dump does not have, and have no namespace.
        /// </summary>
        private const string Library =
            "M Game.Library.ViewModel::RefreshValues() : System.Void public\n"
            + "P Game.Library.BoxVM`1::Inside : T1 {public get; public set;}\n"
            + "P Game.Library.HolderVM`1::Look : Theme {public get; public set;}\n"
            + "P Game.Library.HolderVM`1::Thing : THeld {public get; public set;}\n"
            + "P Game.Library.PairVM`2::First : TFirst {public get; public set;}\n"
            + "P Game.Library.SelectorVM`1::ItemList : Game.Library.BindingList`1[T] {public get; public set;}\n"
            + "P Game.Library.SelectorVM`1::SelectedIndex : System.Int32 {public get; public set;}\n"
            + "P Game.Library.SelectorVM`1::SelectedItem : T {public get; private set;}\n"
            + "T Game.Library.BoxVM`1 [class] : Game.Library.ViewModel\n"
            + "T Game.Library.HolderVM`1 [class] : OutsideBase\n"
            + "T Game.Library.PairVM`2 [class] : Game.Library.ViewModel\n"
            + "T Game.Library.PickerVM`1 [class] : Game.Library.SelectorVM`1[T]\n"
            + "T Game.Library.SelectorVM`1 [class] : Game.Library.ViewModel\n"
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

        /// <summary>
        /// The dump has a generic type once, under its bare name, and calls what it is made of T. A
        /// path goes on at what stands for T where the path comes from: in the brackets of the
        /// member before, or of a base.
        /// </summary>
        [Fact]
        public void A_path_leads_through_a_generic_type_to_what_it_is_made_of()
        {
            Assert.Equal(
                new[]
                {
                    "   ClanVM.Order.SelectedIndex: ok -> System.Int32",
                    "   ClanVM.Order.SelectedItem.Hint: ok -> System.String",
                    "   ClanVM.Order.ItemList: ok -> Game.Library.BindingList`1[Game.Panels.OrderVM]",
                    "!! ClanVM.Order.Gone: MISSING 'Gone' on ['Game.Library.SelectorVM`1[Game.Panels.OrderVM]']",
                    "!! ClanVM.Order.SelectedItem.Gone: MISSING 'Gone' on ['Game.Panels.OrderVM']",
                    "   OrderPickerVM.SelectedItem.Hint: ok -> System.String",
                    "   OrderVM.Hint: ok -> System.String",
                },
                Ask(
                    "Game.Panels.ClanVM Order.SelectedIndex Order.SelectedItem.Hint Order.ItemList Order.Gone Order.SelectedItem.Gone",
                    "Game.Panels.OrderPickerVM SelectedItem.Hint",
                    "@Game.Panels.OrderPickerVM::ItemList Hint"));
        }

        /// <summary>Which of two things a parameter stands for is not in the dump, and an array has no member of what it holds.</summary>
        [Fact]
        public void A_path_ends_where_the_dump_does_not_say_what_follows()
        {
            Assert.Equal(
                new[]
                {
                    "   ClanVM.Shares.First: ok -> TFirst",
                    "!! ClanVM.Shares.First.Name: MISSING 'Name' on ['TFirst']",
                    "!! ClanVM._heirs.Name: MISSING 'Name' on ['Game.Panels.HeroVM[]']",
                },
                Ask("Game.Panels.ClanVM Shares.First Shares.First.Name _heirs.Name"));
        }

        /// <summary>
        /// What a type is made of is called T there, or a T with more behind it. A type that the dump
        /// does not have is no such word, neither behind a member nor as a base. What it has nobody
        /// knows here, and so a path through it is marked.
        /// </summary>
        [Fact]
        public void A_type_that_the_dump_does_not_have_is_not_taken_for_what_a_generic_type_is_made_of()
        {
            Assert.Equal(
                new[]
                {
                    "   ClanVM.Held.Thing.Hint: ok -> System.String",
                    "   ClanVM.Boxed.Inside.Hint: ok -> System.String",
                    "!! ClanVM.Held.Look.Hint: MISSING 'Hint' on ['Theme']",
                    "!! ClanVM.Held.Hint: MISSING 'Hint' on ['Game.Library.HolderVM`1[Game.Panels.OrderVM]']",
                },
                Ask("Game.Panels.ClanVM Held.Thing.Hint Boxed.Inside.Hint Held.Look.Hint Held.Hint"));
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
