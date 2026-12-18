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
    /// Encyclopedia search without the mouse-only search widget: the navigator VM's
    /// SearchText SETTER runs the whole search (decompile-verified), so a search
    /// session is a synthetic context over the companion — typed characters append to
    /// the property (echoed like a text field), results browse as a normal list, a
    /// chosen result opens its page (which ends the session), and toggling closes it.
    /// </summary>
    public class NarrationCoordinatorSearchTests
    {
        private sealed class FakeResult
        {
            public FakeResult(string name, string pageType)
            {
                OrgNameText = name;
                PageType = pageType;
            }

            public string OrgNameText { get; }

            // A public FIELD, like the game's EncyclopediaSearchResultVM.PageType.
            public string PageType;

            public int Opened { get; private set; }

            public void Execute() => Opened++;
        }

        private sealed class FakeSearchBar
        {
            private string _searchText = string.Empty;

            public List<string> Catalog { get; } = new List<string> { "Sea Raider", "Seonon", "Caladog" };

            /// <summary>The kind of each name, where it is not a hero: the game's own type names.</summary>
            public Dictionary<string, string> Kinds { get; } = new Dictionary<string, string>();

            /// <summary>The game's flag: its results are shown, and its Escape clears them instead of closing the encyclopedia.</summary>
            public bool IsSearchResultsShown { get; set; }

            public List<FakeResult> SearchResults { get; } = new List<FakeResult>();

            public string SearchText
            {
                get => _searchText;
                set
                {
                    // The game's setter lowercases and refreshes the results itself.
                    _searchText = (value ?? string.Empty).ToLowerInvariant();
                    SearchResults.Clear();
                    if (_searchText.Length < 3)
                    {
                        return;
                    }

                    foreach (string name in Catalog)
                    {
                        if (name.ToLowerInvariant().Contains(_searchText))
                        {
                            SearchResults.Add(new FakeResult(name, Kinds.TryGetValue(name, out string? kind) ? kind : "Hero"));
                        }
                    }
                }
            }
        }

        private sealed class FakeArticlePage
        {
            public string TitleText { get; set; } = "Battania";
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly FakeLogSink _logSink = new FakeLogSink();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private static ScreenDescriptor SearchDescriptor()
        {
            return new ScreenDescriptor("Search")
            {
                AnnounceProperties = new[] { "SearchText" },
                AttachHint = "Type to search.",
                ListPropertyName = "SearchResults",
                ItemTextProperty = "OrgNameText",
                ItemTextExtraParts = new[] { (string.Empty, "PageType", false) },
                ItemActivateMethod = "Execute",
                TextEchoProperty = "SearchText",
            };
        }

        private NarrationCoordinator CreateCoordinator()
        {
            _registry.Register(typeof(FakeSearchBar).FullName!, new ScreenDescriptor("Encyclopedia bar")
            {
                CompanionName = "EncyclopediaBar",
            });
            _registry.Register(typeof(FakeArticlePage).FullName!, new ScreenDescriptor("Encyclopedia article")
            {
                AnnounceProperties = new[] { "TitleText" },
                BackCompanionName = "EncyclopediaBar",
                BackMethod = "ExecuteBack",
            });
            return new NarrationCoordinator(_screenReader, _registry, new LogService(_logSink));
        }

        private (NarrationCoordinator Coordinator, FakeSearchBar Bar) OpenEncyclopedia()
        {
            var coordinator = CreateCoordinator();
            var bar = new FakeSearchBar();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", new FakeArticlePage());
            return (coordinator, bar);
        }

        [Fact]
        public void Search_OpensOnlyOverAnEncyclopediaPage()
        {
            var (coordinator, _) = OpenEncyclopedia();

            Assert.True(coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor()));
            Assert.True(coordinator.IsSearchOpen);
            Assert.StartsWith("Search.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void Search_RefusesWhenTheTopScreenIsNotAnEncyclopediaPage()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Plain menu")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
            });
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("EncyclopediaBar", new FakeSearchBar());
            coordinator.OnMovieLoaded("Menu", new FakeCultureStage());

            Assert.False(coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor()));
            Assert.False(coordinator.IsSearchOpen);
        }

        [Fact]
        public void Typing_WritesTheGameProperty_AndEchoesTheCharacter()
        {
            var (coordinator, bar) = OpenEncyclopedia();
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());

            coordinator.AppendSearchCharacter('s');
            coordinator.AppendSearchCharacter('e');
            coordinator.AppendSearchCharacter('a');

            Assert.Equal("sea", bar.SearchText);
            Assert.Single(bar.SearchResults); // the fake's own setter ran the search
            var lastEcho = _screenReader.Announced.Last();
            Assert.Equal("a", lastEcho.Text);
            Assert.Equal(AnnouncementPriority.Interrupt, lastEcho.Priority);
        }

        [Fact]
        public void OpeningSearch_ClearsAStaleQueryFromLastTime()
        {
            var (coordinator, bar) = OpenEncyclopedia();
            bar.SearchText = "old query";

            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());

            Assert.Equal(string.Empty, bar.SearchText);
        }

        [Fact]
        public void Backspace_RemovesTheLastCharacter_AndAnnouncesTheDeletion()
        {
            var (coordinator, bar) = OpenEncyclopedia();
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());
            coordinator.AppendSearchCharacter('s');
            coordinator.AppendSearchCharacter('e');
            coordinator.AppendSearchCharacter('a');

            coordinator.RemoveLastSearchCharacter();

            Assert.Equal("se", bar.SearchText);
            Assert.Equal("a deleted.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void Results_BrowseAsAList_WithTheirPageType()
        {
            var (coordinator, _) = OpenEncyclopedia();
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());
            coordinator.AppendSearchCharacter('s');
            coordinator.AppendSearchCharacter('e');
            coordinator.AppendSearchCharacter('o');

            coordinator.MoveNext();

            Assert.Equal("Seonon, Hero, 1 of 1", _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 150, from the owner's log: a troop's result said the game's type name, "NPCCharacter".
        /// The real declaration says what each result is as the encyclopedia's pages are named.
        /// </summary>
        [Fact]
        public void Results_SayWhatTheyAre_AsThePagesAreNamed()
        {
            var (coordinator, bar) = OpenEncyclopedia();
            bar.Catalog.Add("Seawatch Keep");
            bar.Kinds["Sea Raider"] = "NPCCharacter";
            bar.Kinds["Seawatch Keep"] = "Galleon";
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", KnownScreens.EncyclopediaSearch);
            coordinator.AppendSearchCharacter('s');
            coordinator.AppendSearchCharacter('e');
            coordinator.AppendSearchCharacter('a');

            coordinator.MoveNext();
            Assert.Equal("Sea Raider, troop, 1 of 2", _screenReader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("Seawatch Keep, 2 of 2", _screenReader.Announced.Last().Text);
            coordinator.MovePrevious();
            coordinator.MoveNext();
            Assert.Single(_logSink.Entries, entry => entry.Message.Contains("'Galleon'"));
        }

        private (NarrationCoordinator Coordinator, FakeSearchBar Bar, int Said) SearchingWithTheGamesEscape(string flag)
        {
            var (coordinator, bar) = OpenEncyclopedia();
            ScreenDescriptor search = SearchDescriptor();
            search.EscapeClearsWhileProperty = flag;
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", search);
            return (coordinator, bar, _screenReader.Announced.Count);
        }

        /// <summary>
        /// Round 150, from the owner's log: Escape in the search closed the whole encyclopedia. The
        /// game's Escape clears its shown results first and closes the encyclopedia only when none are
        /// shown (EncyclopediaData.OnTick, v1.5.7). With results shown, the page is said again.
        /// </summary>
        [Fact]
        public void TheGamesEscape_WithItsResultsShown_LeadsBackToThePage()
        {
            var (coordinator, bar, said) = SearchingWithTheGamesEscape("IsSearchResultsShown");
            bar.IsSearchResultsShown = true;

            coordinator.CloseSearch(theGamesEscapeFollows: true);

            Assert.False(coordinator.IsSearchOpen);
            Assert.Equal(said + 1, _screenReader.Announced.Count);
        }

        /// <summary>With no results shown, the game closes the encyclopedia: the page is not said, and what comes next says itself.</summary>
        [Fact]
        public void TheGamesEscape_WithNoResultsShown_EndsTheSearchWithoutAWord()
        {
            var (coordinator, _, said) = SearchingWithTheGamesEscape("IsSearchResultsShown");

            coordinator.CloseSearch(theGamesEscapeFollows: true);

            Assert.False(coordinator.IsSearchOpen);
            Assert.Equal(said, _screenReader.Announced.Count);
            Assert.Contains(_logSink.Entries, entry => entry.Message.Contains("the game's Escape closes the screen"));
        }

        [Fact]
        public void TheGamesEscape_UnderAFlagThatCannotBeRead_LeadsBackToThePage()
        {
            var (coordinator, _, said) = SearchingWithTheGamesEscape("NoSuchFlag");

            coordinator.CloseSearch(theGamesEscapeFollows: true);

            Assert.Equal(said + 1, _screenReader.Announced.Count);
        }

        /// <summary>The mod's own key to cancel, where the game's Escape does not follow: the page is said, whatever the flag.</summary>
        [Fact]
        public void TheModsOwnCancel_LeadsBackToThePage_WhateverTheGamesFlag()
        {
            var (coordinator, _, said) = SearchingWithTheGamesEscape("IsSearchResultsShown");

            coordinator.CloseSearch();

            Assert.Equal(said + 1, _screenReader.Announced.Count);
        }

        [Fact]
        public void ChoosingAResult_OpensIt_AndThePageSwapEndsTheSearch()
        {
            var (coordinator, bar) = OpenEncyclopedia();
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());
            coordinator.AppendSearchCharacter('s');
            coordinator.AppendSearchCharacter('e');
            coordinator.AppendSearchCharacter('o');
            coordinator.MoveNext();

            coordinator.Activate();
            Assert.Equal(1, bar.SearchResults[0].Opened);

            // The chosen page loads; the search session is over and the page owns the keys.
            coordinator.OnMovieLoaded("EncyclopediaHeroPage", new FakeArticlePage { TitleText = "Seonon" });
            Assert.False(coordinator.IsSearchOpen);
            Assert.StartsWith("Encyclopedia article. Seonon", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ClosingSearch_RestoresTheUnderlyingPage()
        {
            var (coordinator, _) = OpenEncyclopedia();
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());

            coordinator.CloseSearch();

            Assert.False(coordinator.IsSearchOpen);
            Assert.Equal("Encyclopedia article", _screenReader.Announced.Last().Text);
        }

        private (NarrationCoordinator Coordinator, FakeSearchBar Bar,
            System.Func<int> ReleaseCount, System.Func<int> FocusCount)
            OpenEncyclopediaWithFocus(bool focusSucceeds)
        {
            _registry.Register(typeof(FakeSearchBar).FullName!, new ScreenDescriptor("Encyclopedia bar")
            {
                CompanionName = "EncyclopediaBar",
            });
            _registry.Register(typeof(FakeArticlePage).FullName!, new ScreenDescriptor("Encyclopedia article")
            {
                AnnounceProperties = new[] { "TitleText" },
                BackCompanionName = "EncyclopediaBar",
                BackMethod = "ExecuteBack",
            });
            int releases = 0;
            int focuses = 0;
            var coordinator = new NarrationCoordinator(
                _screenReader, _registry, new LogService(new FakeLogSink()),
                playActivationSound: null,
                tryFocusSearchField: () => { focuses++; return focusSucceeds; },
                releaseSearchField: () => releases++);
            var bar = new FakeSearchBar();
            coordinator.OnMovieLoaded("EncyclopediaBar", bar);
            coordinator.OnMovieLoaded("EncyclopediaFactionPage", new FakeArticlePage());
            return (coordinator, bar, () => releases, () => focuses);
        }

        [Fact]
        public void OpeningSearch_DefersTheWidgetFocus()
        {
            // Focusing on the opening keypress itself would let that press's character
            // event type a stray "/" into the field (field round 41).
            var (coordinator, _, _, focuses) = OpenEncyclopediaWithFocus(focusSucceeds: true);

            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());
            Assert.Equal(0, focuses());
            Assert.False(coordinator.IsSearchNativeTyping);

            coordinator.TryEnableNativeSearchTyping(); // the next tick
            Assert.Equal(1, focuses());
            Assert.True(coordinator.IsSearchNativeTyping);
        }

        [Fact]
        public void FailedWidgetFocus_FallsBackToKeyCapture()
        {
            var (coordinator, bar, _, _) = OpenEncyclopediaWithFocus(focusSucceeds: false);
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());
            coordinator.TryEnableNativeSearchTyping();

            Assert.False(coordinator.IsSearchNativeTyping);
            coordinator.AppendSearchCharacter('s'); // the capture path still works
            Assert.Equal("s", bar.SearchText);
        }

        [Fact]
        public void PollSearchEcho_AnnouncesWidgetDrivenTyping()
        {
            // In native mode the game's widget writes the query; the poll diffs it.
            var (coordinator, bar, _, _) = OpenEncyclopediaWithFocus(focusSucceeds: true);
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());
            coordinator.TryEnableNativeSearchTyping();

            bar.SearchText = "s";
            coordinator.PollSearchEcho();
            Assert.Equal("s", _screenReader.Announced.Last().Text);

            int before = _screenReader.Announced.Count;
            coordinator.PollSearchEcho(); // unchanged query stays silent
            Assert.Equal(before, _screenReader.Announced.Count);

            bar.SearchText = "se";
            coordinator.PollSearchEcho();
            Assert.Equal("e", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ClosingSearch_ReleasesTheWidgetFocus()
        {
            var (coordinator, _, releases, _) = OpenEncyclopediaWithFocus(focusSucceeds: true);
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());
            coordinator.TryEnableNativeSearchTyping();

            coordinator.CloseSearch();

            Assert.Equal(1, releases());
        }

        [Fact]
        public void PageSwapEndingTheSearch_ReleasesTheWidgetFocus()
        {
            var (coordinator, _, releases, _) = OpenEncyclopediaWithFocus(focusSucceeds: true);
            coordinator.TryOpenCompanionSearch("EncyclopediaBar", SearchDescriptor());
            coordinator.TryEnableNativeSearchTyping();

            coordinator.OnMovieLoaded("EncyclopediaHeroPage", new FakeArticlePage());

            Assert.False(coordinator.IsSearchOpen);
            Assert.Equal(1, releases());
        }
    }
}
