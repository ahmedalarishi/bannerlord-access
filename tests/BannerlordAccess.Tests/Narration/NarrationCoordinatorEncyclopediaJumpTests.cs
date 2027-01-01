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
    /// Ctrl+Period (round 63, user design): open the focused person or troop's
    /// encyclopedia page — the sighted click-the-name affordance. A declared method
    /// or the tolerant ExecuteOpenEncyclopedia default invokes on the item; a
    /// declared link property opens through the game's GoToLink; any other row
    /// refuses audibly, in one place for every screen (round 164).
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

            /// <summary>What the game does at the click: it loads the page, and for a caravan nothing.</summary>
            public Action? AsItsPageOpens { get; set; }

            public void ExecuteOpenEncyclopedia()
            {
                Opened++;
                AsItsPageOpens?.Invoke();
            }
        }

        /// <summary>A page as the game loads it, or any screen where only its rows count.</summary>
        private sealed class FakePage
        {
            public string Title { get; } = "Hophtalamos of the Leonipardes";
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

        private int _clicks;

        /// <summary>A screen with one person, who has the game's method for a click on them. The cursor stands on them.</summary>
        private NarrationCoordinator OnAPerson(out FakePerson person)
        {
            _registry.Register(typeof(FakePeopleScreen).FullName!, new ScreenDescriptor("People")
            {
                ListPropertyName = "ItemList",
                ItemTextProperty = "ItemText",
            });
            _registry.Register(typeof(FakePage).FullName!, new ScreenDescriptor("Page") { AnnounceProperties = new[] { "Title" } });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()), () => _clicks++);
            person = new FakePerson("Hophtalamos");
            var screen = new FakePeopleScreen();
            screen.ItemList.Add(person);
            coordinator.OnMovieLoaded("SettlementOverlay", screen);
            coordinator.MoveNext();
            return coordinator;
        }

        private IEnumerable<string> SaidAtTheKey(NarrationCoordinator coordinator)
        {
            _reader.Announced.Clear();
            coordinator.OpenEncyclopediaForCurrentItem();
            return _reader.Announced.Select(said => said.Text);
        }

        [Fact]
        public void TheDefaultFallback_InvokesExecuteOpenEncyclopedia()
        {
            NarrationCoordinator coordinator = OnAPerson(out FakePerson person);
            person.AsItsPageOpens = () => coordinator.OnMovieLoaded("EncyclopediaHeroPage", new FakePage());

            Assert.Equal(new[] { "Page. Hophtalamos of the Leonipardes" }, SaidAtTheKey(coordinator));
            Assert.Equal(1, person.Opened);
            Assert.Equal(1, _clicks);
        }

        /// <summary>
        /// Round 164: a caravan's portrait has the method as a lord's party has it, and there it does
        /// nothing (GameMenuPartyItemVM.ExecuteOpenEncyclopedia, read from the game's code, v1.5.7).
        /// The key clicked, and said nothing.
        /// </summary>
        [Fact]
        public void AMethodThatOpensNoPage_HasNoEntry_AndDoesNotClick()
        {
            NarrationCoordinator coordinator = OnAPerson(out FakePerson person);

            Assert.Equal(new[] { "No encyclopedia entry here." }, SaidAtTheKey(coordinator));
            Assert.Equal(1, person.Opened);
            Assert.Equal(0, _clicks);
        }

        private NarrationCoordinator OnTheFirstRowOf(ListSource rows)
        {
            _registry.Register(typeof(FakePage).FullName!, new ScreenDescriptor("Kingdom") { CustomListSource = (_, _) => rows });
            var coordinator = new NarrationCoordinator(_reader, _registry, new LogService(new FakeLogSink()), () => _clicks++);
            coordinator.OnMovieLoaded("KingdomManagement", new FakePage());
            coordinator.MoveNext();
            return coordinator;
        }

        /// <summary>Round 164: a row with nothing behind it was silent, as every row of the kingdom screen was.</summary>
        [Fact]
        public void ARowWithNothingBehindIt_HasNoEntry()
        {
            NarrationCoordinator coordinator = OnTheFirstRowOf(
                PanelRow.ToSource(() => new List<PanelRow> { new PanelRow(() => "Policies: 3") }));

            Assert.Equal(new[] { "No encyclopedia entry here." }, SaidAtTheKey(coordinator));
            Assert.Equal(0, _clicks);
        }

        /// <summary>And so was each row of a list that hands over nothing for any of them.</summary>
        [Fact]
        public void AListOfWordsAlone_HasNoEntry()
        {
            NarrationCoordinator coordinator = OnTheFirstRowOf(new ListSource(
                count: () => 1, textAt: _ => "A line", isDisabledAt: _ => false, isHiddenAt: _ => false, activateAt: _ => { }));

            Assert.Equal(new[] { "No encyclopedia entry here." }, SaidAtTheKey(coordinator));
        }

        /// <summary>The place above the first row is the screen's text and no row. The key does nothing there, as Period does.</summary>
        [Fact]
        public void ThePlaceAboveTheFirstRow_StaysSilent()
        {
            NarrationCoordinator coordinator = OnAPerson(out FakePerson person);
            coordinator.FocusHeader();

            Assert.Empty(SaidAtTheKey(coordinator));
            Assert.Equal(0, person.Opened);
        }

        /// <summary>A page that can only come once the mod's own panel has gone: the key asks what is behind the row, and not the game (round 164).</summary>
        private sealed class APageThatWaits : IPageThatWaits
        {
            private readonly bool _hasOne;

            public APageThatWaits(bool hasOne)
            {
                _hasOne = hasOne;
            }

            public int Asked { get; private set; }

            public bool OpenLater()
            {
                Asked++;
                return _hasOne;
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false, "No encyclopedia entry here.")]
        public void APageThatWaits_IsAskedWhetherItComes(bool hasOne, params string[] expected)
        {
            var page = new APageThatWaits(hasOne);
            NarrationCoordinator coordinator = OnTheFirstRowOf(
                PanelRow.ToSource(() => new List<PanelRow> { new PanelRow(() => "Derthert's Party", item: () => page) }));

            Assert.Equal(expected, SaidAtTheKey(coordinator));
            Assert.Equal(1, page.Asked);
            Assert.Equal(0, _clicks);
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

        private NarrationCoordinator LeaderboardWithLink(Func<string, string?> openLink)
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

        /// <summary>
        /// A screen is up at a row, and it is still up where no page came. On the map none is, before and
        /// after. So the same words there do not show that they are said here.
        /// </summary>
        [Fact]
        public void ALinkTheGameTookWithoutAPageFollowing_IsReportedNotSwallowed()
        {
            NarrationCoordinator coordinator = LeaderboardWithLink(_ => null);

            coordinator.OpenEncyclopediaForCurrentItem();

            Assert.Equal("The encyclopedia did not open.", _reader.Announced.Last().Text);
        }
    }
}
