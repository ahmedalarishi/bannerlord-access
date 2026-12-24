using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The mod's Enter acts when the key comes up (round 96), and on what it went down on. That
    /// is a row or a board's square, and not only a screen (round 122, found by a review):
    /// Enter down on one weapon, End, Enter up, and the weapon chosen before was smelted.
    /// </summary>
    public class NarrationCoordinatorEnterTests
    {
        private sealed class FakeScreen
        {
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly List<string> _names = new List<string> { "Falchion", "Mace", "Spear" };
        private readonly List<string> _activated = new List<string>();
        private string _mainRow = "Forge";

        private string Last => _screenReader.Announced.Last().Text;

        private NarrationCoordinator Open(Action<ScreenDescriptor>? configure = null)
        {
            var descriptor = new ScreenDescriptor("List") { CustomListSource = (_, __) => PanelRow.ToSource(Rows) };
            configure?.Invoke(descriptor);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeScreen).FullName!, descriptor);
            var coordinator = new NarrationCoordinator(_screenReader, registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("List", new FakeScreen());
            return coordinator;
        }

        private List<PanelRow> Rows()
        {
            List<PanelRow> rows = _names.ConvertAll(name => Row(name));
            rows.Add(Row(_mainRow, RowMarks.MainAction));
            return rows;
        }

        private PanelRow Row(string name, RowMarks marks = RowMarks.None) => new PanelRow(
            () => name,
            activateForResult: () =>
            {
                _activated.Add(name);
                return name + " pressed.";
            },
            marks: marks,
            identity: name);

        /// <summary>Enter goes down, something happens while it is held, and it comes up.</summary>
        private static void EnterDuring(NarrationCoordinator coordinator, Action meanwhile, bool shift = false)
        {
            coordinator.NoteEnterPressed(shift);
            meanwhile();
            coordinator.NoteEnterReleased();
        }

        [Fact]
        public void TheRowItWentDownOn_IsPressed_AndTheCursorStaysWhereItWent()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.MoveNext();

            EnterDuring(coordinator, coordinator.FocusLast);

            Assert.Equal(new[] { "Falchion" }, _activated);
            Assert.Equal("Falchion pressed.", Last);
            coordinator.MovePrevious();
            Assert.Equal("Spear, 3 of 4", Last);
        }

        [Fact]
        public void ARowThatMovedMeanwhile_IsFollowed()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.MoveNext();

            EnterDuring(coordinator, () =>
            {
                coordinator.MoveNext();
                _names.Reverse();
            });

            Assert.Equal(new[] { "Falchion" }, _activated);
        }

        [Fact]
        public void ARowThatIsGoneMeanwhile_HasNoOneInItsPlace()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.MoveNext();
            int said = _screenReader.Announced.Count;

            EnterDuring(coordinator, () => _names.Remove("Falchion"));

            Assert.Empty(_activated);
            Assert.Equal(said, _screenReader.Announced.Count);
        }

        [Fact]
        public void AboveTheFirstRow_ItPressesNothing_WhereverTheCursorWent()
        {
            NarrationCoordinator coordinator = Open();

            EnterDuring(coordinator, coordinator.MoveNext);

            Assert.Empty(_activated);
            Assert.Equal("Nothing focused", Last);
        }

        /// <summary>The big button of the tab it went down on, and not that of the tab that is shown by now.</summary>
        [Fact]
        public void ShiftEnter_PressesNoOtherMainRow()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.MoveNext();

            EnterDuring(coordinator, () => _mainRow = "Smelt", shift: true);
            Assert.Empty(_activated);

            EnterDuring(coordinator, coordinator.MoveNext, shift: true);
            Assert.Equal(new[] { "Smelt" }, _activated);
        }

        /// <summary>A drill shows another list in the same place: nobody pressed anything there.</summary>
        [Fact]
        public void AListThatCameInItsPlace_IsLeftAlone()
        {
            NarrationCoordinator coordinator = Open(descriptor =>
            {
                descriptor.AdjustRebuildsList = true;
                descriptor.CustomListSource = (_, __) => new ListSource(
                    count: () => _names.Count,
                    textAt: index => _names[index],
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: index => _activated.Add(_names[index]),
                    adjustAt: (_, direction) =>
                    {
                        _names.Insert(0, "Details");
                        return "Opened.";
                    });
            });
            coordinator.MoveNext();

            EnterDuring(coordinator, () => coordinator.AdjustCurrent(+1));

            Assert.Equal("Opened.", Last);
            Assert.Empty(_activated);
        }

        /// <summary>A screen that reads the row's new state after a press reads the row that was pressed.</summary>
        [Fact]
        public void TheStateReadAfterIt_IsThatOfTheRowItPressed()
        {
            var on = new HashSet<int>();
            NarrationCoordinator coordinator = Open(descriptor =>
            {
                descriptor.AnnounceCurrentAfterActivate = true;
                descriptor.CustomListSource = (_, __) => new ListSource(
                    count: () => _names.Count,
                    textAt: index => _names[index] + (on.Contains(index) ? ", on" : ", off"),
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: index => on.Add(index));
            });
            coordinator.MoveNext();

            EnterDuring(coordinator, coordinator.MoveNext);
            Assert.Equal("Falchion, on, 1 of 3", Last);

            coordinator.MoveNext();
            Assert.Equal("Spear, off, 3 of 3", Last);
        }

        [Fact]
        public void OnABoard_TheSquareItWentDownOn_IsPlayed()
        {
            NarrationCoordinator coordinator = Open(descriptor =>
            {
                descriptor.CustomListSource = null;
                descriptor.CustomGridSource = (_, __) => new GridSource(
                    name: "Board.",
                    listName: "Controls. Down browses them.",
                    width: () => 3,
                    height: () => 1,
                    cellText: (x, y) => $"{(char)('A' + x)}{y + 1}",
                    activateCell: (x, y) =>
                    {
                        _activated.Add($"{(char)('A' + x)}{y + 1}");
                        return "Moved.";
                    });
            });
            coordinator.AdjustCurrent(+1);
            Assert.Equal("A1", Last);

            EnterDuring(coordinator, () => coordinator.AdjustCurrent(+1));

            Assert.Equal(new[] { "A1" }, _activated);
            coordinator.AdjustCurrent(+1);
            Assert.Equal("C1", Last);
        }

        /// <summary>Slash, between the press and the release, goes from the board to the list of its controls.</summary>
        [Fact]
        public void FromABoardToItsControls_ItDoesNothing()
        {
            NarrationCoordinator coordinator = Open(descriptor => descriptor.CustomGridSource = (_, __) => new GridSource(
                name: "Board.",
                listName: "Controls. Down browses them.",
                width: () => 1,
                height: () => 1,
                cellText: (_, __) => "A1",
                activateCell: (_, __) =>
                {
                    _activated.Add("A1");
                    return "Moved.";
                }));

            EnterDuring(coordinator, () =>
            {
                coordinator.CyclePanelFocus(+1);
                coordinator.MoveNext();
            });

            Assert.Equal("Falchion, 1 of 4", Last);
            Assert.Empty(_activated);
        }
    }
}
