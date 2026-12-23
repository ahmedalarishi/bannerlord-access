using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A row of the mod's own behind the rows of the game's list (round 163, the owner's choice): the
    /// menu of a siege has one that opens the siege's engines. It is a row like any other, and it is
    /// there only while it has something to lead to.
    /// </summary>
    public class NarrationCoordinatorAddedRowTests : ScreenBuilderTests
    {
        private sealed class FakeMenu
        {
            public List<FakeOption> Options { get; } = new List<FakeOption> { new FakeOption("Lead an assault"), new FakeOption("Leave") };
        }

        private sealed class FakeOption
        {
            public FakeOption(string name)
            {
                Name = name;
            }

            public string Name { get; }

            public int Runs { get; private set; }

            public void Run() => Runs++;
        }

        private readonly FakeMenu _menu = new FakeMenu();
        private string? _text = "Siege engines";
        private int _presses;

        private ScreenInPlay Open() => new ScreenInPlay(
            new ScreenDescriptor("Menu")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
                ItemActivateMethod = "Run",
                AddedRow = new AddedRow((menu, log) => ReferenceEquals(menu, _menu) ? _text : "another menu's", () => _presses++),
            },
            _menu,
            Log);

        [Fact]
        public void ItStandsBehindTheGamesRows_AndTheLastRowsKeyReachesIt()
        {
            ScreenInPlay play = Open();

            Assert.Equal(new[] { "Lead an assault, 1 of 3" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Leave, 2 of 3" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Siege engines, 3 of 3" }, play.SaidAt(Key.Down));
            play.SaidAt(Key.Home);
            Assert.Equal(new[] { "Siege engines, 3 of 3" }, play.SaidAt(Key.End));
        }

        /// <summary>What it opens speaks for itself, so the press says nothing.</summary>
        [Fact]
        public void SpaceAndEnter_PressIt_AndLeaveTheGamesRowsAlone()
        {
            ScreenInPlay play = Open();
            play.SaidAt(Key.End);

            Assert.Empty(play.SaidAt(Key.Space));
            Assert.Equal(1, _presses);
            Assert.Empty(play.SaidAtEnter());
            Assert.Equal(2, _presses);
            Assert.All(_menu.Options, option => Assert.Equal(0, option.Runs));

            play.SaidAt(Key.Up);
            play.SaidAt(Key.Space);
            Assert.Equal((1, 2), (_menu.Options[1].Runs, _presses));
        }

        [Fact]
        public void WhileItHasNothingToLeadTo_ItIsNotThere()
        {
            _text = null;
            ScreenInPlay play = Open();
            Assert.Equal(new[] { "Leave, 2 of 2" }, play.SaidAt(Key.End));

            _text = "Siege engines";
            Assert.Equal(new[] { "Siege engines, 3 of 3" }, play.SaidAt(Key.Down));

            _text = null;
            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
            Assert.Equal(0, _presses);
        }

        /// <summary>A screen whose own list is not there keeps the row: what it leads to does not hang on the game's rows.</summary>
        [Fact]
        public void WhereTheScreenHasNoList_ItStandsAlone()
        {
            var play = new ScreenInPlay(
                new ScreenDescriptor("Menu") { CustomListSource = (menu, log) => null, AddedRow = new AddedRow((menu, log) => _text, () => _presses++) },
                _menu,
                Log);

            Assert.Equal(new[] { "Siege engines, 1 of 1" }, play.SaidAt(Key.Down));
            play.SaidAt(Key.Space);
            Assert.Equal(1, _presses);
        }

        /// <summary>The game fills its menu anew while time runs. The cursor stays on the row it stands on, and is never taken from one to the other.</summary>
        [Fact]
        public void WhenTheGamesRowsChange_TheCursorKeepsItsRow()
        {
            ScreenInPlay play = Open();
            play.SaidAt(Key.End);
            _menu.Options.RemoveAt(0);
            Assert.Equal(new[] { "Siege engines, 2 of 2" }, play.Said(play.Keys.ReadCurrent));

            play.SaidAt(Key.Up);
            _menu.Options.Clear();
            Assert.Equal(new[] { "Nothing focused" }, play.SaidAt(Key.Space));
            Assert.Equal(0, _presses);
        }
    }
}
