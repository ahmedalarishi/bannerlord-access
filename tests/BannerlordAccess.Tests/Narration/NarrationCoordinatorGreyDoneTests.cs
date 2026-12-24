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
    /// Enter on a screen where the game's own Enter presses a Done button that is grey (round
    /// 147, the owner's choice). The key did nothing there, and nobody said why.
    /// </summary>
    public class NarrationCoordinatorGreyDoneTests
    {
        private sealed class FakeScreen
        {
            public bool IsDoneEnabled { get; set; }

            public string DoneText => "Done";

            public FakeHint DoneHint { get; } = new FakeHint("You don't have enough money.");

            public List<FakeRow> Rows { get; } = new List<FakeRow> { new FakeRow() };

            public FakePopup Popup { get; } = new FakePopup();
        }

        private sealed class FakeRow
        {
            public string Name => "Assign";
        }

        private sealed class FakePopup
        {
            public bool IsVisible { get; set; } = true;

            public bool IsDoneEnabled { get; set; }

            public string DoneText => "Done";

            public FakeHint DoneHint { get; } = new FakeHint("You must choose an item");
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakeScreen _screen = new FakeScreen();

        private NarrationCoordinator Open(Action<ScreenDescriptor>? configure = null)
        {
            var descriptor = new ScreenDescriptor("Recruitment")
            {
                ListPropertyName = "Rows",
                ItemTextProperty = "Name",
                SuppressEnterActivation = true,
                DoneButton = new DoneButton { EnabledProperty = "IsDoneEnabled" },
            };
            configure?.Invoke(descriptor);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeScreen).FullName!, descriptor);
            var coordinator = new NarrationCoordinator(_screenReader, registry, new LogService(_sink));
            coordinator.OnMovieLoaded("the screen", _screen);
            _screenReader.Announced.Clear();
            return coordinator;
        }

        private static void PressEnter(NarrationCoordinator coordinator)
        {
            coordinator.NoteEnterPressed();
            coordinator.NoteEnterReleased();
        }

        /// <summary>At once, over what is being read, as every answer to a key is, and once: the key's coming up adds nothing.</summary>
        [Fact]
        public void EnterSaysWhyItDoesNothing()
        {
            PressEnter(Open());

            (string text, AnnouncementPriority priority) = Assert.Single(_screenReader.Announced);
            Assert.Equal("You don't have enough money.", text);
            Assert.Equal(AnnouncementPriority.Interrupt, priority);
        }

        [Fact]
        public void WhileDoneCanBePressed_EnterIsTheGamesAlone()
        {
            _screen.IsDoneEnabled = true;

            PressEnter(Open());

            Assert.Empty(_screenReader.Announced);
        }

        /// <summary>
        /// A popup that says "Done." once Enter has closed it: an Enter that did nothing closed
        /// nothing, and the pointer that closes the popup afterwards is not taken for it.
        /// </summary>
        [Fact]
        public void AnEnterThatDidNothing_IsNotWhatClosesThePopupLater()
        {
            NarrationCoordinator coordinator = OpenWithAPopup();

            PressEnter(coordinator);
            _screen.Popup.IsVisible = false;
            coordinator.Tick();

            Assert.Equal(new[] { "You must choose an item" }, _screenReader.Announced.Select(line => line.Text));
        }

        [Fact]
        public void AnEnterThatPressesThePopupsDone_IsHeardAsItCloses()
        {
            NarrationCoordinator coordinator = OpenWithAPopup();
            _screen.Popup.IsDoneEnabled = true;

            PressEnter(coordinator);
            _screen.Popup.IsVisible = false;
            coordinator.Tick();

            Assert.Equal(new[] { "Done." }, _screenReader.Announced.Select(line => line.Text));
        }

        /// <summary>A screen whose popup is up when it opens.</summary>
        private NarrationCoordinator OpenWithAPopup()
        {
            var popup = new ScreenDescriptor("Selection")
            {
                AttachHint = "Space selects.",
                SuppressEnterActivation = true,
                DoneButton = new DoneButton { EnabledProperty = "IsDoneEnabled" },
                PopupConfirmedAnnouncement = "Done.",
            };
            return Open(screen =>
            {
                screen.ChildViewModelProperties = new[] { "Popup" };
                screen.AutoPopups = new[] { ("Popup", "IsVisible", popup) };
            });
        }
    }
}
