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
    /// A screen with a grid (round 78, the board games): arrows move the grid cursor,
    /// Space activates the cell, Enter runs the grid's Enter action, Period inspects
    /// the whole screen, Home reads the status, and Slash switches between the board
    /// and the screen's control list and back.
    /// </summary>
    public class NarrationCoordinatorGridTests
    {
        private sealed class FakeBoardScreen
        {
            public string TurnOwnerText { get; set; } = "Your turn";
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly List<(int X, int Y)> _activated = new List<(int X, int Y)>();
        private int _enters;
        private Action _theGame = () => { };
        private bool _boardBreaks;

        private string Last => _screenReader.Announced.Last().Text;

        private NarrationCoordinator OpenBoard(string name = "Board.", string listName = "Controls. Down browses them.")
        {
            _registry.Register(typeof(FakeBoardScreen).FullName!, new ScreenDescriptor("Board game")
            {
                AnnounceProperties = new[] { "TurnOwnerText" },
                AttachHint = "Arrows move over the board.",
                CustomGridSource = (vm, log) => new GridSource(
                    name: name,
                    listName: listName,
                    width: () => 2,
                    height: () => 2,
                    cellText: (x, y) => _boardBreaks ? throw new InvalidOperationException("The board is gone.") : $"{(char)('A' + x)}{y + 1}, empty",
                    activateCell: (x, y) =>
                    {
                        _activated.Add((x, y));
                        return $"Selected {(char)('A' + x)}{y + 1}";
                    },
                    enter: () =>
                    {
                        _enters++;
                        _theGame();
                        return "Rolling.";
                    }),
                CustomListSource = (vm, log) => new ListSource(
                    count: () => 2,
                    textAt: index => $"Control {index + 1}",
                    isDisabledAt: _ => false,
                    isHiddenAt: _ => false,
                    activateAt: _ => { }),
                ItemInspect = (item, log) => "Row 1: A1 empty, B1 empty. Row 2: empty.",
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            coordinator.OnMovieLoaded("BoardGame", new FakeBoardScreen());
            return coordinator;
        }

        [Fact]
        public void TheBoardAnnouncesItself_AndArrowsMoveTheCursor()
        {
            NarrationCoordinator coordinator = OpenBoard();
            Assert.StartsWith("Board game. Your turn", Last);

            coordinator.AdjustCurrent(+1); // Right: enters at A1
            Assert.Equal("A1, empty", Last);
            coordinator.AdjustCurrent(+1);
            Assert.Equal("B1, empty", Last);
            coordinator.MovePrevious(); // Up
            Assert.Equal("B2, empty", Last);
            coordinator.MoveNext(); // Down
            Assert.Equal("B1, empty", Last);
            coordinator.AdjustCurrent(-1);
            Assert.Equal("A1, empty", Last);
        }

        /// <summary>A roll in Puluc: the game says "You roll a 3." in its message log while the key still runs, and the mod's word about the key does not cut that off (round 162).</summary>
        [Fact]
        public void WhatTheGameSaysOfAMove_IsHeardBeforeTheMods()
        {
            NarrationCoordinator coordinator = OpenBoard();
            coordinator.AdjustCurrent(+1);
            _theGame = () => coordinator.SayMessage("You roll a 3.");
            _screenReader.Announced.Clear();

            coordinator.NoteEnterPressed();
            coordinator.NoteEnterReleased();
            _theGame = () => { };
            coordinator.NoteEnterPressed();
            coordinator.NoteEnterReleased();

            Assert.Equal(
                new[]
                {
                    ("You roll a 3.", AnnouncementPriority.Normal),
                    ("Rolling.", AnnouncementPriority.High),
                    ("Rolling.", AnnouncementPriority.Interrupt),
                },
                _screenReader.Announced);
        }

        [Fact]
        public void SpaceActivatesTheCell_EnterRunsTheGridsAction_PeriodInspectsTheWholeBoard()
        {
            NarrationCoordinator coordinator = OpenBoard();
            coordinator.AdjustCurrent(+1);
            coordinator.AdjustCurrent(+1);

            coordinator.ActivateCurrentItem();
            Assert.Equal("Selected B1", Last);
            Assert.Equal(new[] { (1, 0) }, _activated);

            coordinator.Activate();
            Assert.Equal("Rolling.", Last);
            Assert.Equal(1, _enters);

            coordinator.InspectCurrentItem();
            Assert.StartsWith("Row 1: A1 empty", Last);
        }

        [Fact]
        public void HomeReadsTheStatus_AndSlashSwitchesToTheControlsAndBack()
        {
            NarrationCoordinator coordinator = OpenBoard();
            coordinator.AdjustCurrent(+1);

            coordinator.FocusHeader();
            Assert.StartsWith("Board game. Your turn", Last);

            coordinator.CyclePanelFocus(+1);
            Assert.Equal("Controls. Down browses them.", Last);
            coordinator.MoveNext();
            Assert.EndsWith("Control 1, 1 of 2", Last);

            coordinator.CyclePanelFocus(+1);
            Assert.Equal("Board.", Last);
            coordinator.AdjustCurrent(+1);
            Assert.Equal("B1, empty", Last);
        }

        /// <summary>
        /// What the panel key says on either side is the declaration's own (round 169): the
        /// engine has no word for a surface. The names here are not the board game's, on purpose.
        /// </summary>
        [Fact]
        public void SlashSaysTheNamesThatTheGridsDeclarationGives()
        {
            NarrationCoordinator coordinator = OpenBoard(name: "Field.", listName: "Orders. Down browses them.");

            coordinator.CyclePanelFocus(+1);
            Assert.Equal("Orders. Down browses them.", Last);

            coordinator.CyclePanelFocus(+1);
            Assert.Equal("Field.", Last);
        }

        /// <summary>A board that cannot be read says so: the key gets an answer, and the log gets the reason.</summary>
        [Fact]
        public void ABoardThatCannotBeRead_SaysSo()
        {
            NarrationCoordinator coordinator = OpenBoard();
            _boardBreaks = true;

            coordinator.AdjustCurrent(+1);

            Assert.Equal("The board could not be read.", Last);
        }
    }
}
