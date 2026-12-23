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
    /// The row that stands for a screen's one big button (round 122, the smithy's Forge,
    /// Smelt and Refine). Shift plus Enter presses it from any row, the owner's wish, and
    /// the cursor stays where it is. What such a press costs cannot be taken back, so all
    /// that the game says about it is heard before the mod's own line.
    /// </summary>
    public class NarrationCoordinatorMainRowTests
    {
        private const string Reason = "You don't have all required materials!";

        private sealed class FakeSmithy
        {
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly List<string> _sounds = new List<string>();
        private readonly List<string> _pressed = new List<string>();
        private bool _canForge = true;
        private bool _hasForge = true;
        private NarrationCoordinator _coordinator = null!;

        private NarrationCoordinator Open(Action<ScreenDescriptor>? configure = null)
        {
            var descriptor = new ScreenDescriptor("Smithy") { CustomListSource = (_, __) => PanelRow.ToSource(Rows) };
            configure?.Invoke(descriptor);
            _registry.Register(typeof(FakeSmithy).FullName!, descriptor);
            var coordinator = new NarrationCoordinator(
                _screenReader, _registry, new LogService(new FakeLogSink()),
                playActivationSound: () => _sounds.Add("click"),
                playGameSound: _sounds.Add);
            _coordinator = coordinator;
            coordinator.OnMovieLoaded("Crafting", new FakeSmithy());
            coordinator.MoveNext();
            return coordinator;
        }

        private List<PanelRow> Rows()
        {
            var rows = new List<PanelRow>
            {
                PlainRow("Blade"),
                PlainRow("Guard"),
            };
            if (_hasForge)
            {
                rows.Add(new PanelRow(
                    () => "Forge",
                    activateForResult: () =>
                    {
                        _pressed.Add("Forge");
                        _coordinator.SayMessage("New Smithing Part Unlocked");
                        return "Forged.";
                    },
                    disabled: () => !_canForge,
                    disabledReason: () => Reason,
                    marks: RowMarks.MainAction,
                    sound: "event:/ui/crafting/craft_success"));
            }

            return rows;
        }

        private PanelRow PlainRow(string name) => new PanelRow(() => name, activateForResult: () =>
        {
            _pressed.Add(name);
            return name + " pressed.";
        });

        private static void Enter(NarrationCoordinator coordinator, bool shift = false)
        {
            coordinator.NoteEnterPressed(shift);
            coordinator.NoteEnterReleased();
        }

        private List<(string Text, AnnouncementPriority Priority)> SaidDuring(Action action)
        {
            int before = _screenReader.Announced.Count;
            action();
            return _screenReader.Announced.Skip(before).ToList();
        }

        [Fact]
        public void ShiftEnter_PressesTheMainRowFromAnyRow_AndTheCursorStays()
        {
            NarrationCoordinator coordinator = Open();

            Enter(coordinator, shift: true);
            Assert.Equal(new[] { "Forge" }, _pressed);

            Assert.Equal("Guard, 2 of 3", SaidDuring(coordinator.MoveNext).Single().Text);
        }

        [Fact]
        public void PlainEnter_PressesTheRowUnderTheCursor()
        {
            NarrationCoordinator coordinator = Open();

            Enter(coordinator);

            Assert.Equal(new[] { "Blade" }, _pressed);
            Assert.Equal(new[] { "click" }, _sounds);
        }

        /// <summary>
        /// What was still being read is cut off before the press; what the game says because
        /// of it is not, so the outcome joins the queue behind it.
        /// </summary>
        [Fact]
        public void WhatTheGameSaysAboutThePress_IsHeardBeforeTheOutcome()
        {
            NarrationCoordinator coordinator = Open();

            var said = SaidDuring(() => Enter(coordinator, shift: true));

            Assert.Equal(1, _screenReader.StopCalls);
            Assert.Equal(
                new[] { ("New Smithing Part Unlocked", AnnouncementPriority.Normal), ("Forged.", AnnouncementPriority.High) }, said);
            Assert.Equal(new[] { "event:/ui/crafting/craft_success" }, _sounds);
        }

        [Fact]
        public void SpaceOnTheMainRow_IsTheSamePress()
        {
            NarrationCoordinator coordinator = Open();
            Assert.Equal("Forge, 3 of 3", SaidDuring(coordinator.FocusLast).Single().Text);

            var said = SaidDuring(coordinator.ActivateCurrentItem);

            Assert.Equal(("Forged.", AnnouncementPriority.High), said.Last());
            Assert.Equal(new[] { "event:/ui/crafting/craft_success" }, _sounds);
        }

        [Fact]
        public void ASwitchedOffMainRow_SaysWhyAndDoesNothing()
        {
            NarrationCoordinator coordinator = Open();
            _canForge = false;

            var said = SaidDuring(() => Enter(coordinator, shift: true));

            Assert.Equal(new[] { ("Forge, disabled: " + Reason, AnnouncementPriority.Interrupt) }, said);
            Assert.Empty(_pressed);
            Assert.Empty(_sounds);
        }

        [Fact]
        public void WithoutAMainRow_ShiftEnterIsEnter()
        {
            _hasForge = false;
            NarrationCoordinator coordinator = Open();

            Enter(coordinator, shift: true);

            Assert.Equal(new[] { "Blade" }, _pressed);
        }

        /// <summary>The window with the finished weapon: Enter is its Done wherever the cursor is, Space is the row's.</summary>
        [Fact]
        public void AWindowCanGiveEnterToItsMainRow()
        {
            NarrationCoordinator coordinator = Open(descriptor => descriptor.EnterPressesMainRow = true);

            Enter(coordinator);
            coordinator.ActivateCurrentItem();

            Assert.Equal(new[] { "Forge", "Blade" }, _pressed);
        }

        [Fact]
        public void WhereEnterIsTheGames_ShiftEnterIsToo()
        {
            NarrationCoordinator coordinator = Open(descriptor => descriptor.SuppressEnterActivation = true);

            Enter(coordinator, shift: true);

            Assert.Empty(_pressed);
        }
    }
}
