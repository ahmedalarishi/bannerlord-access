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
    /// The game's own keys and buttons that move many things at once (round 147, the owner's
    /// choice). The game runs a method of the screen's view model for them, and a patch over it
    /// asks the coordinator before the move, and has it speak after.
    /// </summary>
    public class NarrationCoordinatorBulkMoveTests
    {
        private sealed class FakeScreen
        {
            public int Things { get; set; } = 5;
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly FakeLogSink _sink = new FakeLogSink();
        private readonly FakeScreen _screen = new FakeScreen();

        private NarrationCoordinator Open(Func<object, LogService, Func<string>> watch)
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register(
                typeof(FakeScreen).FullName!,
                new ScreenDescriptor("Trade") { BulkMoves = new[] { new BulkMove("ExecuteGiveAll", watch) } });
            var coordinator = new NarrationCoordinator(_screenReader, registry, new LogService(_sink));
            coordinator.OnMovieLoaded("the screen", _screen);
            _screenReader.Announced.Clear();
            return coordinator;
        }

        private static Func<string> Count(object viewModel, LogService log)
        {
            var screen = (FakeScreen)viewModel;
            int before = screen.Things;
            return () => $"{before - screen.Things} things given.";
        }

        /// <summary>The screen is looked at before the move, and the words are made of what it shows after. They cut off what was being read, as every answer to a key does.</summary>
        [Fact]
        public void WhatTheGameMoved_IsSaidOnceItIsDone()
        {
            Action? sayWhatMoved = Open(Count).WatchBulkMove(_screen, "ExecuteGiveAll");
            Assert.NotNull(sayWhatMoved);
            Assert.Empty(_screenReader.Announced);

            _screen.Things = 2;
            sayWhatMoved!();

            Assert.Equal(("3 things given.", AnnouncementPriority.Interrupt), Assert.Single(_screenReader.Announced));
            Assert.DoesNotContain(_sink.Entries, entry => entry.Level >= LogLevel.Warning);
        }

        /// <summary>Round 162: a line of the game's about the move is heard first, and one from before it holds nothing up.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WhatTheGameMoved_WaitsBehindWhatTheGameSaysOfIt(bool duringTheMove)
        {
            NarrationCoordinator coordinator = Open(Count);
            coordinator.SayMessage("Something from before.");

            Action? sayWhatMoved = coordinator.WatchBulkMove(_screen, "ExecuteGiveAll");
            if (duringTheMove)
            {
                coordinator.SayMessage("Your party is over its limit.");
            }

            _screen.Things = 2;
            sayWhatMoved!();

            Assert.Equal(
                ("3 things given.", duringTheMove ? AnnouncementPriority.High : AnnouncementPriority.Interrupt),
                _screenReader.Announced.Last());
        }

        [Fact]
        public void AnotherMethod_AndAScreenThatIsNotNarrated_AreLeftAlone()
        {
            NarrationCoordinator coordinator = Open(Count);

            Assert.Null(coordinator.WatchBulkMove(_screen, "ExecuteTakeAll"));
            Assert.Null(coordinator.WatchBulkMove(new FakeScreen(), "ExecuteGiveAll"));
            Assert.Empty(_screenReader.Announced);
        }

        /// <summary>The game's move goes on whatever the mod runs into: it stands in the log, and nothing is claimed.</summary>
        [Fact]
        public void AWatchThatFails_IsLogged_AndSaysNothing()
        {
            Action? before = Open((viewModel, log) => throw new InvalidOperationException("no list")).WatchBulkMove(_screen, "ExecuteGiveAll");
            Assert.Null(before);
            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("ExecuteGiveAll"));

            _sink.Entries.Clear();
            Open((viewModel, log) => () => throw new InvalidOperationException("no list")).WatchBulkMove(_screen, "ExecuteGiveAll")!();
            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("ExecuteGiveAll"));
            Assert.Empty(_screenReader.Announced);
        }

        /// <summary>The patch is put over each of them by the name of its view model.</summary>
        [Fact]
        public void TheCatalog_NamesEveryMethodThatIsWatched()
        {
            var registry = new ScreenDescriptorRegistry();
            registry.Register("A.TradeVM", new ScreenDescriptor("Trade") { BulkMoves = new[] { new BulkMove("BuyAll", Count), new BulkMove("SellAll", Count) } });
            registry.Register("A.MenuVM", new ScreenDescriptor("Menu"));
            registry.Register("A.PartyVM", new ScreenDescriptor("Party") { BulkMoves = new[] { new BulkMove("GiveAll", Count) } });

            Assert.Equal(
                new[] { ("A.TradeVM", "BuyAll"), ("A.TradeVM", "SellAll"), ("A.PartyVM", "GiveAll") },
                registry.BulkMoves.OrderBy(move => move.ViewModel == "A.TradeVM" ? 0 : 1).ToArray());
        }
    }
}
