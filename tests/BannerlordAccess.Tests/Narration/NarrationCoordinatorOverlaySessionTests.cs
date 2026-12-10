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
    /// Round 96 (the user's ask: make the game's T and Y keys accessible). In single
    /// player those keys, and a plain Enter, open the game's event log in full: a view
    /// model the game loads once at start and never puts on the screen stack, so it is an
    /// overlay; but while it is open it owns the keyboard and has things to read. An
    /// overlay session is that: while the overlay's flag is true, a screen of its own
    /// stands on the stack over the same view model. It introduces itself, offers its
    /// list to the arrows, silences the mission and map keys by being the screen in
    /// charge, and says so when the flag drops.
    /// </summary>
    public class NarrationCoordinatorOverlaySessionTests
    {
        private sealed class FakeEventLog
        {
            public bool IsInspectingMessages { get; set; }

            public string Filter { get; set; } = string.Empty;

            public string WrittenText { get; set; } = string.Empty;

            public List<string> Lines { get; } = new List<string>();
        }

        private sealed class FakeMenu
        {
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeEventLog _eventLog = new FakeEventLog();

        private string Last => _reader.Announced.Last().Text;

        private NarrationCoordinator Create()
        {
            _registry.Register(typeof(FakeEventLog).FullName!, new ScreenDescriptor("Chat log")
            {
                IsOverlay = true,
                OverlaySession = ("IsInspectingMessages", new ScreenDescriptor("Event log")
                {
                    AnnounceProperties = new[] { "Filter" },
                    ReannounceOnPropertyChange = new[] { "Filter" },
                    AttachHint = "Down reads the messages.",
                    CustomListSource = (vm, log) =>
                    {
                        var eventLog = (FakeEventLog)vm;
                        return new ListSource(
                            count: () => eventLog.Lines.Count,
                            textAt: index => eventLog.Lines[eventLog.Lines.Count - 1 - index],
                            isDisabledAt: _ => false,
                            isHiddenAt: _ => false,
                            activateAt: _ => { });
                    },
                    TextEchoProperty = "WrittenText",
                    SuppressEnterActivation = true,
                    SessionClosedAnnouncement = "Event log closed.",
                }),
            });
            return new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()));
        }

        private NarrationCoordinator Open()
        {
            NarrationCoordinator coordinator = Create();
            coordinator.OnMovieLoaded("SPChatLog", _eventLog);
            _eventLog.IsInspectingMessages = true;
            coordinator.OnViewModelPropertyChanged(_eventLog, "IsInspectingMessages");
            return coordinator;
        }

        [Fact]
        public void TheOverlayItselfAttachesInSilence_AndOwnsNoKeys()
        {
            NarrationCoordinator coordinator = Create();

            coordinator.OnMovieLoaded("SPChatLog", _eventLog);

            Assert.Empty(_reader.Announced);
            Assert.False(coordinator.HasActiveNavigation);
            Assert.False(coordinator.HasFocusedNavigation);
        }

        [Fact]
        public void WhenItsFlagComesUp_TheSessionOpensAndIntroducesItself()
        {
            NarrationCoordinator coordinator = Open();

            Assert.Equal(
                ("Event log. Down reads the messages.", AnnouncementPriority.High),
                _reader.Announced.Last());
            Assert.True(coordinator.HasFocusedNavigation); // the mission and map keys go quiet
        }

        [Fact]
        public void UpAndDownReadTheSessionsList()
        {
            _eventLog.Lines.Add("You paid 100.");
            _eventLog.Lines.Add("Your relation increased with Derthert.");
            NarrationCoordinator coordinator = Open();

            coordinator.MoveNext();
            Assert.Equal("Your relation increased with Derthert. 1 of 2", Last);
            coordinator.MoveNext();
            Assert.Equal("You paid 100. 2 of 2", Last);
        }

        [Fact]
        public void WhenTheFlagDrops_TheSessionClosesAndSaysSo()
        {
            NarrationCoordinator coordinator = Open();

            _eventLog.IsInspectingMessages = false;
            coordinator.Tick();

            Assert.Equal(("Event log closed.", AnnouncementPriority.Interrupt), _reader.Announced.Last());
            Assert.False(coordinator.HasActiveNavigation);
        }

        /// <summary>The close is noticed on the change event too, not only by the per-frame upkeep.</summary>
        [Fact]
        public void TheFlagsOwnChangeEventClosesTheSessionToo()
        {
            NarrationCoordinator coordinator = Open();

            _eventLog.IsInspectingMessages = false;
            coordinator.OnViewModelPropertyChanged(_eventLog, "IsInspectingMessages");

            Assert.Equal("Event log closed.", Last);
            Assert.False(coordinator.HasActiveNavigation);
        }

        [Fact]
        public void TheSessionOpensOnce_HoweverManyChangesArrive()
        {
            NarrationCoordinator coordinator = Open();
            int spoken = _reader.Announced.Count;

            coordinator.OnViewModelPropertyChanged(_eventLog, "IsInspectingMessages");
            coordinator.OnViewModelPropertyChanged(_eventLog, "IsTypingText");

            Assert.Equal(spoken, _reader.Announced.Count);
        }

        [Fact]
        public void AnOverlayThatLoadsWithItsFlagUp_StartsItsSessionAtOnce()
        {
            NarrationCoordinator coordinator = Create();
            _eventLog.IsInspectingMessages = true;

            coordinator.OnMovieLoaded("SPChatLog", _eventLog);

            Assert.Equal("Event log. Down reads the messages.", Last);
            Assert.True(coordinator.HasFocusedNavigation);
        }

        /// <summary>
        /// A session is a screen: what its descriptor declares about the view model works
        /// as on any screen, although the view model's changes arrive through the overlay.
        /// </summary>
        [Fact]
        public void TheSessionsDeclaredContentIsReadWhenItOpens_AndAgainWhenItChanges()
        {
            NarrationCoordinator coordinator = Create();
            coordinator.OnMovieLoaded("SPChatLog", _eventLog);
            _eventLog.Filter = "Combat log shown";
            _eventLog.IsInspectingMessages = true;
            coordinator.OnViewModelPropertyChanged(_eventLog, "IsInspectingMessages");
            Assert.Equal("Event log. Combat log shown. Down reads the messages.", Last);

            _eventLog.Filter = "Combat log hidden";
            coordinator.OnViewModelPropertyChanged(_eventLog, "Filter");

            Assert.Equal("Event log. Combat log hidden", Last);
        }

        [Fact]
        public void TextTypedIntoTheSessionsViewModelIsEchoed()
        {
            NarrationCoordinator coordinator = Open();
            coordinator.Tick();

            _eventLog.WrittenText = "h";
            coordinator.OnViewModelPropertyChanged(_eventLog, "WrittenText");
            Assert.Equal(("h", AnnouncementPriority.Interrupt), _reader.Announced.Last());

            _eventLog.WrittenText = "hi";
            coordinator.OnViewModelPropertyChanged(_eventLog, "WrittenText");
            Assert.Equal("i", Last);
        }

        /// <summary>
        /// A menu was up when the log opened (a town menu on the campaign map): once the
        /// log closes the menu is in charge again and says its name.
        /// </summary>
        [Fact]
        public void TheScreenUnderneathIsBackInChargeAfterTheSessionCloses()
        {
            _registry.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Town menu"));
            NarrationCoordinator coordinator = Create();
            coordinator.OnMovieLoaded("GameMenu", new FakeMenu());
            coordinator.OnMovieLoaded("SPChatLog", _eventLog);
            _eventLog.IsInspectingMessages = true;
            coordinator.OnViewModelPropertyChanged(_eventLog, "IsInspectingMessages");
            Assert.StartsWith("Event log.", Last);
            coordinator.Tick(); // frames pass while the log is open: the menu is covered

            _eventLog.IsInspectingMessages = false;
            coordinator.Tick();

            string[] tail = _reader.Announced.Skip(_reader.Announced.Count - 2).Select(a => a.Text).ToArray();
            Assert.Equal(new[] { "Event log closed.", "Town menu" }, tail);
        }

        /// <summary>The session speaks once: the per-frame upkeep must not introduce it a second time.</summary>
        [Fact]
        public void TheUpkeepDoesNotAnnounceAnOpenSessionAgain()
        {
            NarrationCoordinator coordinator = Open();
            int spoken = _reader.Announced.Count;

            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(spoken, _reader.Announced.Count);
        }
    }
}
