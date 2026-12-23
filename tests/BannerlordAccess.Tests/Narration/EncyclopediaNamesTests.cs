using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 149, the owner's ask: the encyclopedia says its own name as it opens, also when a
    /// link from outside opens one of its pages. From page to page inside it, and when a page is
    /// read again, only the page's kind is said: "Hero. Adram." The registered screens are played
    /// here, over fakes of the game's bar and pages.
    /// </summary>
    public class EncyclopediaNamesTests : ScreenBuilderTests
    {
        private const string Encyclopedia = "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.";
        private const string ListHint =
            "Up and down browse entries, Enter or Right opens one. Left goes back a page, Slash searches, Escape closes.";
        private const string PageHint =
            "Up and down browse this page, Enter or Right opens an entry, Left goes back, Slash searches, "
            + "Home reads the article text. Escape closes.";

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _catalog = new ScreenDescriptorRegistry();
        private readonly NarrationCoordinator _keys;

        public EncyclopediaNamesTests()
        {
            KnownScreens.RegisterAll(_catalog);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeBar).FullName!, Screen("EncyclopediaNavigatorVM"));
            registry.Register(typeof(FakeHome).FullName!, Screen("EncyclopediaHomeVM"));
            registry.Register(typeof(FakeList).FullName!, Screen("List.EncyclopediaListVM"));
            registry.Register(typeof(FakeHeroPage).FullName!, Screen("Pages.EncyclopediaHeroPageVM"));
            registry.Register(typeof(FakeSettlementPage).FullName!, Screen("Pages.EncyclopediaSettlementPageVM"));
            registry.Register(typeof(FakeDialog).FullName!, new ScreenDescriptor("Dialog"));
            _keys = new NarrationCoordinator(_screenReader, registry, Log);
        }

        [StandsFor(Encyclopedia + "EncyclopediaNavigatorVM")]
        private sealed class FakeBar
        {
            public bool IsBackEnabled => true;

            public bool IsForwardEnabled => false;

            public string SearchText { get; set; } = string.Empty;

            public List<object> SearchResults { get; } = new List<object>();

            public void ExecuteBack()
            {
            }

            public void ExecuteForward()
            {
            }

            /// <summary>How often the game was told that its search was used (round 150).</summary>
            [OnlyInTheFake]
            public int SearchActivations { get; private set; }

            public void ExecuteOnSearchActivated() => SearchActivations++;
        }

        [StandsFor(Encyclopedia + "EncyclopediaHomeVM")]
        private sealed class FakeHome
        {
            public List<FakeListType> Lists { get; } = new List<FakeListType> { new FakeListType() };
        }

        [StandsFor(Encyclopedia + "List.ListTypeVM")]
        private sealed class FakeListType
        {
            public string Name => "Settlements";

            public void Execute()
            {
            }
        }

        [StandsFor(Encyclopedia + "List.EncyclopediaListVM")]
        private sealed class FakeList
        {
            public List<FakeListItem> Items { get; } = new List<FakeListItem> { new FakeListItem() };

            [OnlyInTheFake]
            public string? Title { get; set; } = "Settlements";

            public string? GetName() => Title;
        }

        [StandsFor(Encyclopedia + "List.EncyclopediaListItemVM")]
        private sealed class FakeListItem
        {
            public string Name => "Abu Khih";

            public string ComparedValue => string.Empty;

            public bool IsBookmarked => false;

            public void Execute()
            {
            }
        }

        /// <summary>A hero nobody has met, as the owner's session had one: the page shows no more than this.</summary>
        [StandsFor(Encyclopedia + "Pages.EncyclopediaHeroPageVM")]
        private sealed class FakeHeroPage
        {
            public string NameText => "Adram";

            /// <summary>Nothing for someone without a kingdom, and for a notable or a wanderer.</summary>
            public string? KingdomRankText { get; set; }

            public bool IsPregnant { get; set; }

            public FakeTextHint PregnantHint { get; } = new FakeTextHint();

            public string InfoHiddenReasonText => "You haven't met this hero yet";

            public bool IsDead => false;

            public string InformationText => "Adram is an emir of the Aserai.";

            public string LastSeenText => "Never seen before";

            public bool IsBookmarked => false;

            public FakeHint BookmarkHint { get; } = new FakeHint("Add To Bookmarks");

            public List<object> Stats { get; } = new List<object>();

            public List<object> Traits { get; } = new List<object>();

            public List<object> Skills { get; } = new List<object>();

            public object? Faction => null;

            public object? Master => null;

            public List<object> Family { get; } = new List<object>();

            public List<object> Companions { get; } = new List<object>();

            public List<object> Allies { get; } = new List<object>();

            public List<object> AdditionalAllies { get; } = new List<object>();

            public List<object> Enemies { get; } = new List<object>();

            public List<object> AdditionalEnemies { get; } = new List<object>();

            public List<object> Settlements { get; } = new List<object>();

            public List<object> History { get; } = new List<object>();
        }

        /// <summary>A hint as the game keeps it: its words are the game's own kind of text, and no string.</summary>
        [StandsFor("TaleWorlds.Core.ViewModelCollection.Information.HintViewModel")]
        private sealed class FakeTextHint
        {
            public FakeTextObject HintText { get; } = new FakeTextObject("Pregnant");
        }

        [StandsFor(Encyclopedia + "Pages.EncyclopediaSettlementPageVM")]
        private sealed class FakeSettlementPage
        {
            public string NameText => "Abu Khih";

            public string CultureText => "Culture: Aserai";

            /// <summary>The heading over the owner's picture, and never who the owner is.</summary>
            public string OwnerText => "Owner";

            public string InformationText => "Abu Khih sits along a river.";

            public bool IsBookmarked => false;

            public FakeHint BookmarkHint { get; } = new FakeHint("Add To Bookmarks");

            public FakeLink Owner { get; } = new FakeLink();

            public object? BoundSettlement => null;

            public List<object> LeftSideProperties { get; } = new List<object>();

            public List<object> RightSideProperties { get; } = new List<object>();

            public List<object> NotableCharacters { get; } = new List<object>();

            public List<object> Settlements { get; } = new List<object>();

            public List<object> History { get; } = new List<object>();
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.HeroVM")]
        private sealed class FakeLink
        {
            public string NameText => "Adram";

            public void ExecuteLink()
            {
            }
        }

        private sealed class FakeDialog
        {
        }

        private ScreenDescriptor Screen(string typeName) => _catalog.Find(Encyclopedia + typeName)!;

        private string Last => _screenReader.Announced.Last().Text;

        /// <summary>The game opens the encyclopedia: its bar first, and then the page it opens at.</summary>
        private FakeBar Open(object page)
        {
            var bar = new FakeBar();
            _keys.OnMovieLoaded("EncyclopediaBar", bar);
            _keys.OnMovieLoaded("the page", page);
            return bar;
        }

        /// <summary>From one page to another, as the game does it: the old one goes, the new one comes.</summary>
        private void Turn(object from, object to)
        {
            _keys.OnMovieReleased(from);
            _keys.OnMovieLoaded("the page", to);
            _keys.Tick();
        }

        private const string Adram =
            "Adram. You haven't met this hero yet. Adram is an emir of the Aserai. Never seen before";

        [Fact]
        public void APageOpenedByALinkFromOutside_SaysWhereItIs()
        {
            Open(new FakeHeroPage());

            Assert.Equal($"Encyclopedia, hero. {Adram}. {PageHint}", Last);
        }

        [Fact]
        public void FromPageToPage_OnlyThePagesKindIsSaid()
        {
            var settlement = new FakeSettlementPage();
            Open(settlement);

            Turn(settlement, new FakeHeroPage());

            Assert.Equal($"Hero. {Adram}. {PageHint}", Last);
        }

        /// <summary>Home, and Up past the first row: the page's first line, also on the page the encyclopedia opened at.</summary>
        [Fact]
        public void ThePagesFirstLine_NeverBeginsWithTheEncyclopedia()
        {
            Open(new FakeHeroPage());

            _keys.FocusHeader();
            Assert.Equal($"Hero. {Adram}", Last);

            _keys.MoveNext();
            _keys.MovePrevious();
            Assert.Equal($"Hero. {Adram}", Last);
        }

        [Fact]
        public void OpenedAnew_TheEncyclopediaSaysItsNameAgain()
        {
            var first = new FakeSettlementPage();
            FakeBar bar = Open(first);
            var second = new FakeHeroPage();
            Turn(first, second);
            _keys.OnMovieReleased(second);
            _keys.OnMovieReleased(bar);

            Open(new FakeHeroPage());

            Assert.StartsWith("Encyclopedia, hero. Adram.", Last);
        }

        /// <summary>The path at the top of the page names the list: "Home, Settlements".</summary>
        [Fact]
        public void AListIsCalledByTheGamesNameForIt()
        {
            var home = new FakeHome();
            Open(home);
            var list = new FakeList();

            Turn(home, list);
            Assert.Equal($"Settlements. {ListHint}", Last);

            _keys.FocusHeader();
            Assert.Equal("Settlements", Last);
        }

        /// <summary>N opens the page that was open last, and that can be a list.</summary>
        [Fact]
        public void AListTheEncyclopediaOpensAt_ComesAfterItsName()
        {
            Open(new FakeList());

            Assert.Equal($"Encyclopedia list. Settlements. {ListHint}", Last);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void AListWithoutAName_IsStillCalledAList(string? title)
        {
            var home = new FakeHome();
            Open(home);

            Turn(home, new FakeList { Title = title });

            Assert.Equal($"List. {ListHint}", Last);
        }

        /// <summary>The first page has the encyclopedia's own title, and no kind of its own.</summary>
        [Fact]
        public void TheFirstPageIsTheEncyclopedia_AlsoOnTheWayBackToIt()
        {
            var home = new FakeHome();
            Open(home);
            Assert.StartsWith("Encyclopedia. Up and down browse categories", Last);
            var list = new FakeList();
            Turn(home, list);

            Turn(list, home);

            Assert.StartsWith("Encyclopedia. Up and down browse categories", Last);
        }

        [Fact]
        public void ASearchThatIsLeft_LeadsBackToThePageByItsKind()
        {
            Open(new FakeHeroPage());
            Assert.True(_keys.TryOpenCompanionSearch("EncyclopediaBar", KnownScreens.EncyclopediaSearch));
            Assert.StartsWith("Search. Type to search", Last);

            _keys.CloseSearch();

            Assert.Equal("Hero", Last);
        }

        [Fact]
        public void ASearchThatIsLeft_LeadsBackToAListByItsName()
        {
            Open(new FakeList());
            _keys.TryOpenCompanionSearch("EncyclopediaBar", KnownScreens.EncyclopediaSearch);

            _keys.CloseSearch();

            Assert.Equal("Settlements", Last);
        }

        /// <summary>The way back from something that came up over it is a way in from outside.</summary>
        [Fact]
        public void WhenSomethingOverItCloses_ThePageSaysWhereItIs()
        {
            Open(new FakeHeroPage());
            var dialog = new FakeDialog();
            _keys.OnMovieLoaded("Query", dialog);

            _keys.OnMovieReleased(dialog);
            _keys.Tick();

            Assert.Equal("Encyclopedia, hero", Last);
        }

        /// <summary>
        /// The settlement's page said "Owner" and no name after it: the text is the heading over
        /// the owner's picture. Who the owner is stands among the rows.
        /// </summary>
        [Fact]
        public void ASettlementsFirstLine_HasNoHeadingWithoutItsValue()
        {
            Open(new FakeSettlementPage());

            Assert.Equal(
                $"Encyclopedia, settlement. Abu Khih. Culture: Aserai. Abu Khih sits along a river. {PageHint}", Last);
            _keys.FocusLast();
            Assert.StartsWith("Owner: Adram,", Last);
        }

        /// <summary>
        /// Round 164. Under a hero's name the page writes what they are in their kingdom, and draws a
        /// sign while they are pregnant, whose word the mouse shows over it (KingdomRankText, IsPregnant
        /// and PregnantHint, EncyclopediaHeroPage.xml, read from the game's code, v1.5.7). The mod said
        /// neither.
        /// </summary>
        [Fact]
        public void AHerosFirstLine_HasTheirRankAndTheSignUnderTheirName()
        {
            const string Rest = "You haven't met this hero yet. Adram is an emir of the Aserai. Never seen before. " + PageHint;
            var first = new FakeHeroPage { KingdomRankText = "Vassal of the Aserai", IsPregnant = true };
            Open(first);
            Assert.Equal($"Encyclopedia, hero. Adram. Vassal of the Aserai. Pregnant. {Rest}", Last);

            Turn(first, new FakeHeroPage());
            Assert.Equal($"Hero. Adram. {Rest}", Last);
        }

        [Theory]
        [InlineData("Pages.EncyclopediaHeroPageVM", "Encyclopedia, hero", "Hero")]
        [InlineData("Pages.EncyclopediaClanPageVM", "Encyclopedia, clan", "Clan")]
        [InlineData("Pages.EncyclopediaFactionPageVM", "Encyclopedia, kingdom", "Kingdom")]
        [InlineData("Pages.EncyclopediaSettlementPageVM", "Encyclopedia, settlement", "Settlement")]
        [InlineData("Pages.EncyclopediaUnitPageVM", "Encyclopedia, troop", "Troop")]
        [InlineData("Pages.EncyclopediaConceptPageVM", "Encyclopedia article", "Article")]
        public void EveryKindOfPage_HasANameForEachOfTheTwo(string typeName, string fromOutside, string inside)
        {
            ScreenDescriptor page = Screen(typeName);

            Assert.Equal(fromOutside, page.ScreenName);
            Assert.Equal(inside, page.ScreenNameInside);
        }
    }
}
