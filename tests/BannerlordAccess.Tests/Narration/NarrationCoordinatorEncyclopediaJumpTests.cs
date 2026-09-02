using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Ctrl+Period (round 63, user design): open the focused person or troop's
    /// encyclopedia page — the sighted click-the-name affordance. A declared method
    /// or the tolerant ExecuteOpenEncyclopedia default invokes on the item; a
    /// declared link property opens through the game's GoToLink; anything else
    /// refuses audibly.
    /// </summary>
    public class NarrationCoordinatorEncyclopediaJumpTests
    {
        private sealed class FakePerson
        {
            public FakePerson(string text)
            {
                ItemText = text;
            }

            public string ItemText { get; }

            public int Opened { get; private set; }

            public void ExecuteOpenEncyclopedia() => Opened++;
        }

        private sealed class FakePeopleScreen
        {
            public List<FakePerson> ItemList { get; } = new List<FakePerson>();
        }

        private sealed class FakeChampion
        {
            public FakeChampion(string text, string link)
            {
                ItemText = text;
                EncyclopediaLink = link;
            }

            public string ItemText { get; }

            public string EncyclopediaLink { get; }
        }

        private sealed class FakeLeaderboard
        {
            public List<FakeChampion> ItemList { get; } = new List<FakeChampion>();
        }

        private readonly FakeScreenReader _reader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        [Fact]
        public void TheDefaultFallback_InvokesExecuteOpenEncyclopedia()
        {
            _registry.Register(typeof(FakePeopleScreen).FullName!, new ScreenDescriptor("People")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "ItemText",
            });
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()));
            var screen = new FakePeopleScreen();
            screen.ItemList.Add(new FakePerson("Hophtalamos"));
            coordinator.OnMovieLoaded("SettlementOverlay", screen);
            coordinator.MoveNext();

            coordinator.OpenEncyclopediaForCurrentItem();

            Assert.Equal(1, screen.ItemList[0].Opened);
            Assert.DoesNotContain(_reader.Announced, a => a.Text.StartsWith("No encyclopedia"));
        }

        [Fact]
        public void ADeclaredLinkProperty_OpensThroughTheGameJump()
        {
            _registry.Register(typeof(FakeLeaderboard).FullName!, new ScreenDescriptor("Leaderboard")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "ItemText",
                ItemEncyclopediaLinkProperty = "EncyclopediaLink",
            });
            var openedLinks = new List<string>();
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()),
                openEncyclopediaLink: openedLinks.Add);
            var screen = new FakeLeaderboard();
            screen.ItemList.Add(new FakeChampion("Bakhtos", "event:hero:bakhtos"));
            coordinator.OnMovieLoaded("GameMenuTournamentLeaderboard", screen);
            coordinator.MoveNext();

            coordinator.OpenEncyclopediaForCurrentItem();

            Assert.Equal(new[] { "event:hero:bakhtos" }, openedLinks);
        }

        [Fact]
        public void AnItemWithNoEntry_RefusesAudibly()
        {
            _registry.Register(typeof(FakeLeaderboard).FullName!, new ScreenDescriptor("Leaderboard")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "ItemText",
            });
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()));
            var screen = new FakeLeaderboard();
            screen.ItemList.Add(new FakeChampion("Bakhtos", "unused"));
            coordinator.OnMovieLoaded("GameMenuTournamentLeaderboard", screen);
            coordinator.MoveNext();

            coordinator.OpenEncyclopediaForCurrentItem();

            Assert.Equal("No encyclopedia entry here.", _reader.Announced.Last().Text);
        }
    }
}
