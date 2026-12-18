using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A screen the game loads before it shows it (round 150, the owner's note 4): the battle's
    /// deployment screen is loaded for every battle and shown only where the player can deploy,
    /// under a flag that the prefab binds its root's visibility to. While the game keeps it
    /// hidden it says nothing and takes no key, and it introduces itself on the frame it is shown.
    /// </summary>
    public class NarrationCoordinatorShownTests
    {
        private sealed class FakeRow
        {
            public FakeRow(string text)
            {
                ItemText = text;
            }

            public string ItemText { get; }
        }

        private sealed class FakeDeployment
        {
            public bool IsEnabled { get; set; }

            public List<FakeRow> Rows { get; } = new List<FakeRow> { new FakeRow("Formation 1") };
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator(string shownProperty = "IsEnabled")
        {
            _registry.Register(typeof(FakeDeployment).FullName!, new ScreenDescriptor("Battle deployment")
            {
                AttachHint = "Up and down browse formations.",
                ListPropertyName = "Rows",
                ItemTextProperty = "ItemText",
                ShownProperty = shownProperty,
            });
            return new NarrationCoordinator(_reader, _registry, new LogService(_logSink));
        }

        [Fact]
        public void HiddenAtLoad_SaysNothing()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("OrderOfBattle", new FakeDeployment());
            coordinator.Tick();

            Assert.Empty(_reader.Announced);
            Assert.Contains(_logSink.Entries, entry => entry.Message.Contains("not shown yet"));
        }

        [Fact]
        public void HiddenAtLoad_TakesNoKeys()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("OrderOfBattle", new FakeDeployment());
            coordinator.Tick();

            Assert.False(coordinator.HasFocusedNavigation);
        }

        [Fact]
        public void ShownLater_IntroducesItselfOnceOnThatFrame()
        {
            var coordinator = CreateCoordinator();
            var deployment = new FakeDeployment();
            coordinator.OnMovieLoaded("OrderOfBattle", deployment);
            coordinator.Tick();

            deployment.IsEnabled = true;
            coordinator.Tick();
            int afterTheFrame = _reader.Announced.Count;
            coordinator.Tick();

            Assert.Equal(1, afterTheFrame);
            (string text, AnnouncementPriority _) = Assert.Single(_reader.Announced);
            Assert.StartsWith("Battle deployment", text);
            Assert.Contains("Up and down browse formations", text);
            Assert.True(coordinator.HasFocusedNavigation);
            Assert.Contains(_logSink.Entries, entry => entry.Message.Contains("Screen shown: 'Battle deployment'"));
        }

        [Fact]
        public void TakenAwayUnseen_SaysNothing()
        {
            var coordinator = CreateCoordinator();
            bool alive = true;
            coordinator.OnMovieLoaded("OrderOfBattle", new FakeDeployment(), () => true, () => alive);
            coordinator.Tick();

            alive = false;
            coordinator.Tick();

            Assert.Empty(_reader.Announced);
        }

        [Fact]
        public void ShownAtLoad_SpeaksAtOnce()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("OrderOfBattle", new FakeDeployment { IsEnabled = true });

            (string text, AnnouncementPriority _) = Assert.Single(_reader.Announced);
            Assert.StartsWith("Battle deployment", text);
        }

        [Fact]
        public void AFlagThatCannotBeRead_CountsAsShown()
        {
            var coordinator = CreateCoordinator(shownProperty: "NoSuchFlag");

            coordinator.OnMovieLoaded("OrderOfBattle", new FakeDeployment());

            Assert.Single(_reader.Announced);
            Assert.Contains(_logSink.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("NoSuchFlag"));
        }
    }
}
