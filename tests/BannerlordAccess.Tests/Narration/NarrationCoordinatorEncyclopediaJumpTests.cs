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
            _registry.Register(typeof(FakePeopleScreen).FullName!, new ScreenDescriptor("Page")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "ItemText",
            });
            var openedLinks = new List<string>();
            NarrationCoordinator coordinator = null!;
            coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()),
                openEncyclopediaLink: link =>
                {
                    openedLinks.Add(link);
                    coordinator.OnMovieLoaded("EncyclopediaHeroPage", new FakePeopleScreen()); // the page the game loads
                    return null;
                });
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

        private NarrationCoordinator LeaderboardWithLink(System.Func<string, string?> openLink)
        {
            _registry.Register(typeof(FakeLeaderboard).FullName!, new ScreenDescriptor("Leaderboard")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "ItemText",
                ItemEncyclopediaLinkProperty = "EncyclopediaLink",
            });
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()), openEncyclopediaLink: openLink);
            var screen = new FakeLeaderboard();
            screen.ItemList.Add(new FakeChampion("Sea Raider Chief", "Unit-sea_raiders_chief"));
            coordinator.OnMovieLoaded("GameMenuTournamentLeaderboard", screen);
            coordinator.MoveNext();
            return coordinator;
        }

        /// <summary>
        /// Round 158: the campaign map opens a page by its link alone, where no screen is up and no
        /// row is behind it. What can go wrong is said there as it is over a row.
        /// </summary>
        [Fact]
        public void APageOpensByItsLinkAlone_WithNoScreenUp()
        {
            _registry.Register(typeof(FakePeopleScreen).FullName!, new ScreenDescriptor("Page")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "ItemText",
            });
            var openedLinks = new List<string>();
            int clicks = 0;
            NarrationCoordinator coordinator = null!;
            coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()), () => clicks++,
                openEncyclopediaLink: link =>
                {
                    openedLinks.Add(link);
                    coordinator.OnMovieLoaded("EncyclopediaSettlementPage", new FakePeopleScreen());
                    return null;
                });

            coordinator.OpenEncyclopediaPage("Settlement-poros");

            Assert.Equal(new[] { "Settlement-poros" }, openedLinks);
            Assert.Equal(1, clicks);
            Assert.DoesNotContain(_reader.Announced, line => line.Text.Contains("ncyclopedia"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void WithoutALink_ThereIsNoEntry_AndTheGameIsNotAsked(string? link)
        {
            bool asked = false;
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()), openEncyclopediaLink: _ =>
                {
                    asked = true;
                    return null;
                });

            coordinator.OpenEncyclopediaPage(link);

            Assert.False(asked);
            Assert.Equal("No encyclopedia entry here.", Assert.Single(_reader.Announced).Text);
        }

        [Theory]
        [InlineData("No encyclopedia page for this entry.", "No encyclopedia page for this entry.")]
        [InlineData(null, "The encyclopedia did not open.")]
        public void APageThatDoesNotOpen_SaysWhy(string? refusal, string expected)
        {
            var coordinator = new NarrationCoordinator(
                _reader, _registry, new LogService(new FakeLogSink()), openEncyclopediaLink: _ => refusal);

            coordinator.OpenEncyclopediaPage("Settlement-poros");

            Assert.Equal(expected, Assert.Single(_reader.Announced).Text);
        }

        [Fact]
        public void ALinkTheGameRefuses_SpeaksTheReason()
        {
            // Round 87: the party screen's prisoner rows — the jump ran and nothing
            // followed. The game-facing gates now return a reason to speak.
            NarrationCoordinator coordinator = LeaderboardWithLink(_ => "No encyclopedia page for this entry.");

            coordinator.OpenEncyclopediaForCurrentItem();

            Assert.Equal("No encyclopedia page for this entry.", _reader.Announced.Last().Text);
        }

        [Fact]
        public void ALinkTheGameTookWithoutAPageFollowing_IsReportedNotSwallowed()
        {
            NarrationCoordinator coordinator = LeaderboardWithLink(_ => null);

            coordinator.OpenEncyclopediaForCurrentItem();

            Assert.Equal("The encyclopedia did not open.", _reader.Announced.Last().Text);
        }
    }
}
