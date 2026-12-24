using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A row with an Enter of its own (round 158): a barter's gold, whose amount is typed. The
    /// screen leaves Enter to the game, which proposes the deal with it, so on that row alone
    /// the press is the mod's, and a patch holds the game's answer to it back
    /// (NarrationCoordinator.TakesEnterFrom). Whose a press is, the row says that it went down
    /// on: the game and the mod both act as the key comes up, and by then the cursor may stand
    /// elsewhere.
    /// </summary>
    public class NarrationCoordinatorRowsOwnEnterTests
    {
        private sealed class FakeTable
        {
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakeTable _table = new FakeTable();
        private readonly List<string> _pressed = new List<string>();
        private readonly List<string> _entered = new List<string>();
        private readonly List<string> _sounds = new List<string>();
        private Func<string?> _outcome = () => "How many?";

        /// <summary>Whether the gold has an Enter of its own just now.</summary>
        private bool _goldHasItsOwn = true;

        /// <summary>The screen's main row, below the others; none as a rule.</summary>
        private PanelRow? _mainRow;

        private string Last => _screenReader.Announced.Last().Text;

        /// <summary>The table, with the cursor on a row.</summary>
        private NarrationCoordinator OpenAt(string row, bool enterIsTheGames = true, GridSource? board = null)
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeTable).FullName!, new ScreenDescriptor("Table")
            {
                CustomListSource = (_, __) => PanelRow.ToSource(Rows),
                CustomGridSource = board == null ? null : (_, __) => board,
                SuppressEnterActivation = enterIsTheGames,
            });
            var coordinator = new NarrationCoordinator(
                _screenReader, registry, new LogService(_sink), playActivationSound: () => _sounds.Add("click"), playGameSound: _sounds.Add);
            coordinator.OnMovieLoaded("Table", _table);
            if (board != null)
            {
                coordinator.CyclePanelFocus(+1);
            }

            for (int below = Rows().FindIndex(each => each.Text() == row); below >= 0; below--)
            {
                coordinator.MoveNext();
            }

            Assert.StartsWith(row, Last);
            return coordinator;
        }

        private List<PanelRow> Rows()
        {
            var rows = new List<PanelRow> { Row("Horse"), Row("Gold", _goldHasItsOwn ? Enters("Gold") : null), Row("Grain") };
            if (_mainRow != null)
            {
                rows.Add(_mainRow.Marked(RowMarks.MainAction));
            }

            return rows;
        }

        /// <summary>An Enter of a row's own.</summary>
        private Func<string?> Enters(string row) => () =>
        {
            _entered.Add(row);
            return _outcome();
        };

        private PanelRow Row(string name, Func<string?>? enter = null, string? sound = null) => new PanelRow(
            () => name,
            sound: sound,
            activateForResult: () =>
            {
                _pressed.Add(name);
                return $"{name} pressed.";
            },
            identity: name,
            enter: enter);

        [Fact]
        public void OnTheRow_EnterIsTheRows_AndActsAsTheKeyComesUp()
        {
            NarrationCoordinator coordinator = OpenAt("Gold");

            coordinator.NoteEnterPressed();
            Assert.Empty(_entered);
            Assert.True(coordinator.TakesEnterFrom(_table));

            Assert.True(coordinator.NoteEnterReleased());
            Assert.Equal(new[] { "Gold" }, _entered);
            Assert.Empty(_pressed);
            Assert.Equal("How many?", Last);

            // The game may look at the key after the mod did, in the same frame.
            Assert.True(coordinator.TakesEnterFrom(_table));
        }

        [Fact]
        public void OnAnyOtherRow_EnterStaysTheGames()
        {
            NarrationCoordinator coordinator = OpenAt("Horse");

            coordinator.NoteEnterPressed();
            Assert.False(coordinator.TakesEnterFrom(_table));
            Assert.False(coordinator.NoteEnterReleased());

            Assert.Empty(_entered);
            Assert.Empty(_pressed);
            Assert.False(coordinator.TakesEnterFrom(_table));
        }

        [Fact]
        public void ARowLeftWhileEnterIsHeld_StillHasThePress()
        {
            NarrationCoordinator coordinator = OpenAt("Gold");

            coordinator.NoteEnterPressed();
            coordinator.MoveNext();
            Assert.StartsWith("Grain", Last);

            Assert.True(coordinator.TakesEnterFrom(_table));
            Assert.True(coordinator.NoteEnterReleased());
            Assert.True(coordinator.TakesEnterFrom(_table));
            Assert.Equal(new[] { "Gold" }, _entered);
        }

        /// <summary>The press was for what the row had then. It does not become what Space does there.</summary>
        [Fact]
        public void ARowThatHasNoneAnyMoreAsTheKeyComesUp_IsLeftAlone()
        {
            NarrationCoordinator coordinator = OpenAt("Gold");

            coordinator.NoteEnterPressed();
            _goldHasItsOwn = false;

            Assert.False(coordinator.NoteEnterReleased());
            Assert.Empty(_entered);
            Assert.Empty(_pressed);
        }

        /// <summary>It sounds as any press does: the click, or the sound the game has for that row.</summary>
        [Theory]
        [InlineData(null, "click")]
        [InlineData("event:/ui/a_sound", "event:/ui/a_sound")]
        public void ItSoundsAsAPressDoes(string? sound, string heard)
        {
            _mainRow = Row("Offer", Enters("Offer"), sound);
            NarrationCoordinator coordinator = OpenAt("Horse");

            coordinator.NoteEnterPressed(shift: true);
            Assert.Empty(_sounds);
            coordinator.NoteEnterReleased();

            Assert.Equal(new[] { heard }, _sounds);
        }

        [Fact]
        public void ARowComeToWhileEnterIsHeld_HasNoPartInThePress()
        {
            NarrationCoordinator coordinator = OpenAt("Horse");

            coordinator.NoteEnterPressed();
            coordinator.MoveNext();
            Assert.StartsWith("Gold", Last);

            Assert.False(coordinator.TakesEnterFrom(_table));
            Assert.False(coordinator.NoteEnterReleased());
            Assert.Empty(_entered);
        }

        [Fact]
        public void EachPressIsJudgedAnew()
        {
            NarrationCoordinator coordinator = OpenAt("Gold");
            coordinator.NoteEnterPressed();
            coordinator.NoteEnterReleased();
            coordinator.MoveNext();

            coordinator.NoteEnterPressed();

            Assert.False(coordinator.TakesEnterFrom(_table));
        }

        /// <summary>A press that nobody noted, or that was given up, is judged by the row in focus.</summary>
        [Fact]
        public void WithoutAPressToGoBy_TheRowInFocusSays()
        {
            NarrationCoordinator coordinator = OpenAt("Gold");
            Assert.True(coordinator.TakesEnterFrom(_table));

            coordinator.NoteEnterPressed();
            coordinator.ForgetEnter();
            coordinator.MoveNext();

            Assert.False(coordinator.TakesEnterFrom(_table));
        }

        /// <summary>Shift plus Enter is for the screen's main row, wherever the cursor stands, and that row says whose the press is.</summary>
        [Theory]
        [InlineData("Horse", true)]
        [InlineData("Gold", false)]
        public void WithShift_TheMainRowSays(string row, bool theMainRowHasItsOwn)
        {
            _mainRow = Row("Offer", theMainRowHasItsOwn ? Enters("Offer") : null);
            NarrationCoordinator coordinator = OpenAt(row);

            coordinator.NoteEnterPressed(shift: true);
            Assert.Equal(theMainRowHasItsOwn, coordinator.TakesEnterFrom(_table));
            Assert.Equal(theMainRowHasItsOwn, coordinator.NoteEnterReleased());

            Assert.Equal(theMainRowHasItsOwn ? new[] { "Offer" } : new string[0], _entered);
            Assert.Empty(_pressed);
        }

        /// <summary>On a board, the list of its controls has no say, whatever row its cursor was left on.</summary>
        [Fact]
        public void OnABoard_EnterStaysTheGames()
        {
            NarrationCoordinator coordinator = OpenAt("Gold", board: new GridSource(
                name: "Board.",
                listName: "Controls. Down browses them.",
                width: () => 1, height: () => 1, cellText: (_, __) => "A1", activateCell: (_, __) => "Moved."));
            Assert.True(coordinator.TakesEnterFrom(_table));

            coordinator.CyclePanelFocus(+1);

            Assert.False(coordinator.TakesEnterFrom(_table));
        }

        [Fact]
        public void SpaceOnTheRow_DoesWhatItAlwaysDid()
        {
            NarrationCoordinator coordinator = OpenAt("Gold");

            coordinator.ActivateCurrentItem();

            Assert.Equal(new[] { "Gold" }, _pressed);
            Assert.Empty(_entered);
        }

        [Theory]
        [InlineData("Gold", "How many?")]
        [InlineData("Horse", "Horse pressed.")]
        public void WhereEnterIsTheMods_ARowsOwnGoesBeforeWhatSpaceDoes(string row, string said)
        {
            NarrationCoordinator coordinator = OpenAt(row, enterIsTheGames: false);

            coordinator.NoteEnterPressed();
            coordinator.NoteEnterReleased();

            Assert.Equal(said, Last);
            Assert.Equal(row == "Gold", _pressed.Count == 0);
        }

        /// <summary>What the row opened says its own words.</summary>
        [Fact]
        public void ARowThatHasNothingToSay_IsSilent()
        {
            NarrationCoordinator coordinator = OpenAt("Gold");
            _outcome = () => null;
            int before = _screenReader.Announced.Count;

            coordinator.NoteEnterPressed();
            coordinator.NoteEnterReleased();

            Assert.Single(_entered);
            Assert.Equal(before, _screenReader.Announced.Count);
        }

        [Fact]
        public void OneThatFails_IsInTheLog()
        {
            NarrationCoordinator coordinator = OpenAt("Gold");
            _outcome = () => throw new InvalidOperationException("The game's own fault.");

            coordinator.NoteEnterPressed();
            Assert.True(coordinator.NoteEnterReleased());

            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Error);
        }
    }
}
