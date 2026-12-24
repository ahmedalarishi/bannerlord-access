using System.Collections.Generic;
using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The two-dimensional cursor behind board screens (round 78, user design): arrows
    /// move over cells, the first press reads the starting cell without moving, edges
    /// re-read the cell with ", edge", Space activates the cell, Enter runs the grid's
    /// own Enter action when it has one and activates otherwise.
    /// </summary>
    public class GridNavigatorTests
    {
        private readonly List<(int X, int Y)> _activated = new List<(int X, int Y)>();

        private GridSource ThreeByTwo(string? enterOutcome = null) => new GridSource(
            name: "Board.",
            listName: "Controls. Down browses them.",
            width: () => 3,
            height: () => 2,
            cellText: (x, y) => $"{(char)('A' + x)}{y + 1}",
            activateCell: (x, y) =>
            {
                _activated.Add((x, y));
                return $"Activated {(char)('A' + x)}{y + 1}";
            },
            enter: enterOutcome == null ? null : () => enterOutcome);

        [Fact]
        public void TheFirstPressReadsTheStartingCellWithoutMoving()
        {
            var navigator = new GridNavigator(ThreeByTwo());

            Assert.Equal("A1", navigator.MoveRight());
            Assert.Equal("B1", navigator.MoveRight());
        }

        [Fact]
        public void ArrowsMoveAcrossColumnsAndRows()
        {
            var navigator = new GridNavigator(ThreeByTwo());
            navigator.MoveRight(); // enters at A1

            Assert.Equal("B1", navigator.MoveRight());
            Assert.Equal("B2", navigator.MoveUp());
            Assert.Equal("A2", navigator.MoveLeft());
            Assert.Equal("A1", navigator.MoveDown());
        }

        [Fact]
        public void EdgesRereadTheCellAndSayEdge()
        {
            var navigator = new GridNavigator(ThreeByTwo());
            navigator.MoveLeft(); // enters at A1

            Assert.Equal("A1, edge", navigator.MoveLeft());
            Assert.Equal("A1, edge", navigator.MoveDown());
            navigator.MoveRight();
            navigator.MoveRight();
            Assert.Equal("C1, edge", navigator.MoveRight());
        }

        [Fact]
        public void SpaceActivatesTheCell_AndEnterFallsBackToItWithoutAnEnterAction()
        {
            var navigator = new GridNavigator(ThreeByTwo());
            navigator.MoveRight();
            navigator.MoveRight();

            Assert.Equal("Activated B1", navigator.Activate());
            Assert.Equal("Activated B1", navigator.RememberEnter()());
            Assert.Equal(new[] { (1, 0), (1, 0) }, _activated);
        }

        [Fact]
        public void EnterRunsTheGridsOwnActionWhenItHasOne()
        {
            var navigator = new GridNavigator(ThreeByTwo(enterOutcome: "Rolling."));

            Assert.Equal("Rolling.", navigator.RememberEnter()());
            Assert.Empty(_activated);
        }

        [Fact]
        public void ASingleRowTrackTreatsUpAndDownAsEdges()
        {
            var navigator = new GridNavigator(new GridSource(
                name: "Board.",
                listName: "Controls. Down browses them.",
                width: () => 4, height: () => 1,
                cellText: (x, y) => $"space {x + 1}",
                activateCell: (x, y) => null));
            navigator.MoveRight();

            Assert.Equal("space 1, edge", navigator.MoveUp());
            Assert.Equal("space 2", navigator.MoveRight());
            Assert.Equal("Nothing to do here.", navigator.Activate());
        }
    }
}
