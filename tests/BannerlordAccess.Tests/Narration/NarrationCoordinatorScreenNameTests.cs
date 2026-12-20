using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Round 94, the user's decision on game menus: the word "Menu" was the mod's own
    /// name for the screen type; the sighted panel shows the menu's title ("Town
    /// Center") or, on untitled menus, only its description. A screen may now have no
    /// spoken name at all (ScreenNameSpeech.Never): its own text names it. And a screen
    /// that comes back into charge without any event of its own (walking out of the
    /// tavern back to the Backstreet menu said nothing in the field log) announces
    /// itself on the next frame.
    /// </summary>
    public class NarrationCoordinatorScreenNameTests
    {
        private sealed class FakePauseMenu
        {
            public List<FakeCulture> MenuItems { get; } = new List<FakeCulture> { new FakeCulture("Return to the Game", string.Empty) };
        }

        private sealed class FakeTitledList
        {
            public string TitleText { get; set; } = string.Empty;

            public List<FakeCulture> Entries { get; } = new List<FakeCulture> { new FakeCulture("A champion", string.Empty) };
        }

        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Game menu")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "Up and down browse options.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Description" },
                ScreenNameSpeech = ScreenNameSpeech.Never,
                IntroductionWaitsForContent = true,
            });
            _registry.Register(typeof(FakePauseMenu).FullName!, new ScreenDescriptor("Pause menu")
            {
                ListPropertyName = "MenuItems",
                ItemTextProperty = "NameText",
            });
            _registry.Register(typeof(FakeTitledList).FullName!, new ScreenDescriptor("Leaderboard")
            {
                AnnounceProperties = new[] { "TitleText" },
                AttachHint = "Up and down browse champions.",
                ListPropertyName = "Entries",
                ItemTextProperty = "NameText",
            });
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private static FakeCultureStage Menu(string title, string description)
        {
            var menu = new FakeCultureStage { Title = title, Description = description };
            menu.Cultures.Add(new FakeCulture("Go to the tavern district", string.Empty));
            return menu;
        }

        [Fact]
        public void AScreenWithoutASpokenName_OpensWithItsOwnText()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."));

            Assert.Equal(
                "Town Center. Galend is governed by Derthert. Up and down browse options.",
                _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 129: the mod names the arena's leaderboard "Leaderboard", and the game's
        /// own title on it is the same word. A session's log showed it twice in a row.
        /// </summary>
        [Fact]
        public void AScreenWhoseOwnTitleIsItsName_SaysTheWordOnce()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("GameMenuTournamentLeaderboard", new FakeTitledList { TitleText = "Leaderboard" });

            Assert.Equal("Leaderboard. Up and down browse champions.", _screenReader.Announced.Last().Text);
        }

        /// <summary>The word that stays is the game's own, as the screen shows it.</summary>
        [Fact]
        public void ATitleThatIsTheNameInOtherLetters_StaysAsTheGameWritesIt()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("GameMenuTournamentLeaderboard", new FakeTitledList { TitleText = "LEADERBOARD" });

            Assert.Equal("LEADERBOARD. Up and down browse champions.", _screenReader.Announced.Last().Text);
        }

        /// <summary>The game's texts come as they are, sometimes with a space at an end.</summary>
        [Fact]
        public void ATitleWithASpaceAfterIt_IsStillTheName()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("GameMenuTournamentLeaderboard", new FakeTitledList { TitleText = "Leaderboard " });

            Assert.Equal("Leaderboard. Up and down browse champions.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ATitleThatIsAnotherWord_ComesAfterTheName()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("GameMenuTournamentLeaderboard", new FakeTitledList { TitleText = "Champions of the arena" });

            Assert.Equal(
                "Leaderboard. Champions of the arena. Up and down browse champions.",
                _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// The game fills a menu's text a moment after its movie loads: nothing is spoken
        /// until it arrives (the mod's "Menu" used to fill that gap), then the title, the
        /// description and the keys.
        /// </summary>
        [Fact]
        public void WhileItsTextIsStillComing_NothingIsSpoken()
        {
            var coordinator = CreateCoordinator();
            FakeCultureStage menu = Menu(string.Empty, string.Empty);

            coordinator.OnMovieLoaded("GameMenu", menu);
            Assert.Empty(_screenReader.Announced);

            menu.Title = "Town Center";
            menu.Description = "Galend is governed by Derthert.";
            coordinator.OnViewModelPropertyChanged(menu, "Description");
            Assert.Equal(
                "Town Center. Galend is governed by Derthert. Up and down browse options.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ChangesAndRereadsNeverAddAName()
        {
            var coordinator = CreateCoordinator();
            FakeCultureStage menu = Menu("Town Center", "Galend is governed by Derthert.");
            coordinator.OnMovieLoaded("GameMenu", menu);

            menu.Title = "Backstreet";
            menu.Description = "You are in the backstreets.";
            coordinator.OnViewModelPropertyChanged(menu, "Description");
            Assert.Equal("Backstreet. You are in the backstreets.", _screenReader.Announced.Last().Text);

            coordinator.FocusHeader();
            Assert.Equal("Backstreet. You are in the backstreets.", _screenReader.Announced.Last().Text);
        }

        /// <summary>An untitled menu (an encounter, a siege camp) starts straight with its description.</summary>
        [Fact]
        public void AnUntitledMenuStartsWithItsDescription()
        {
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("GameMenu", Menu(string.Empty, "You have encountered a band of looters."));

            Assert.Equal(
                "You have encountered a band of looters. Up and down browse options.",
                _screenReader.Announced.Last().Text);
        }

        /// <summary>Coming back to it after a screen closed over it says its title; untitled, its description.</summary>
        [Theory]
        [InlineData("Town Center", "Galend is governed by Derthert.", "Town Center")]
        [InlineData("", "You have encountered a band of looters.", "You have encountered a band of looters.")]
        public void ComingBackSaysItsTitle_OrItsDescriptionWhenUntitled(string title, string description, string expected)
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", Menu(title, description));
            var pause = new FakePauseMenu();
            coordinator.OnMovieLoaded("EscapeMenu", pause);
            Assert.Equal("Pause menu", _screenReader.Announced.Last().Text);

            coordinator.OnMovieReleased(pause);
            coordinator.Tick();

            Assert.Equal(expected, _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 156, from the field: a talk on the map ended, and the menu beneath came back
        /// while the game still held its menu for the talk, whose whole text is "."
        /// ("encounter_meeting", read from the game's code, v1.5.7). A lone "." was spoken.
        /// A part of signs alone names nothing, as round 150 ruled for a menu's opening: the
        /// first part that says something names the screen, and with none it says nothing.
        /// </summary>
        [Theory]
        [InlineData("", ".", null)]
        [InlineData("", " ... ", null)]
        [InlineData(".", "You have encountered a band of looters.", "You have encountered a band of looters.")]
        public void ComingBackToATextOfSignsAlone_SaysNoSign(string title, string description, string? expected)
        {
            var coordinator = CreateCoordinator();
            var menu = Menu("Town Center", "Galend is governed by Derthert.");
            coordinator.OnMovieLoaded("GameMenu", menu);
            var pause = new FakePauseMenu();
            coordinator.OnMovieLoaded("EscapeMenu", pause);
            menu.Title = title;
            menu.Description = description;
            int spoken = _screenReader.Announced.Count;

            coordinator.OnMovieReleased(pause);
            coordinator.Tick();

            if (expected == null)
            {
                Assert.Equal(spoken, _screenReader.Announced.Count);
            }
            else
            {
                Assert.Equal(expected, _screenReader.Announced.Last().Text);
            }
        }

        /// <summary>
        /// The field case: the town menu stays in the stack while the player walks the
        /// tavern (its layer inactive), and nothing announced it when the walk ended.
        /// </summary>
        [Fact]
        public void AScreenBuriedUnderAMission_AnnouncesItselfWhenItIsBackInCharge()
        {
            var coordinator = CreateCoordinator();
            bool menuLayerActive = true;
            coordinator.OnMovieLoaded("GameMenu", Menu("Backstreet", "You are in the backstreets."), () => menuLayerActive);
            coordinator.Tick();
            int spoken = _screenReader.Announced.Count;

            menuLayerActive = false; // the tavern mission covers the map
            coordinator.Tick();
            coordinator.Tick();
            Assert.Equal(spoken, _screenReader.Announced.Count);

            menuLayerActive = true; // back on the map, the menu in charge again
            coordinator.Tick();
            Assert.Equal("Backstreet", _screenReader.Announced.Last().Text);

            coordinator.Tick();
            Assert.Equal(spoken + 1, _screenReader.Announced.Count);
        }

        /// <summary>
        /// A map encounter loads its menu silently beneath the conversation that keeps the
        /// keys. When the conversation ends, the menu takes charge for the first time:
        /// that is its opening, text and keys included (it used to say only "Menu").
        /// </summary>
        [Fact]
        public void AScreenThatLoadedSilentlyBeneathAnother_IntroducesItselfWholeWhenThatOneCloses()
        {
            _registry.Register(typeof(FakeConversation).FullName!, new ScreenDescriptor("Conversation")
            {
                ListPropertyName = "AnswerList",
                ItemTextProperty = "NameText",
                StackPriority = 10,
            });
            _registry.Register(typeof(FakeEncounterMenu).FullName!, new ScreenDescriptor("Game menu")
            {
                AnnounceProperties = new[] { "Description" },
                AttachHint = "Up and down browse options.",
                ListPropertyName = "ItemList",
                ItemTextProperty = "NameText",
                ScreenNameSpeech = ScreenNameSpeech.Never,
                YieldsToHigherPriority = true,
            });
            var coordinator = new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
            var conversation = new FakeConversation();
            coordinator.OnMovieLoaded("MapConversation", conversation);
            coordinator.OnMovieLoaded("GameMenu", new FakeEncounterMenu());
            coordinator.Tick();
            int spoken = _screenReader.Announced.Count;

            coordinator.OnMovieReleased(conversation);
            coordinator.Tick();

            Assert.Equal(
                "You have encountered a band of looters. Up and down browse options.",
                _screenReader.Announced.Last().Text);
            coordinator.Tick();
            Assert.Equal(spoken + 1, _screenReader.Announced.Count);
        }

        private sealed class FakeConversation
        {
            public List<FakeCulture> AnswerList { get; } = new List<FakeCulture> { new FakeCulture("Hand over your goods.", string.Empty) };
        }

        private sealed class FakeEncounterMenu
        {
            public string Description { get; } = "You have encountered a band of looters.";

            public List<FakeCulture> ItemList { get; } = new List<FakeCulture> { new FakeCulture("Attack!", string.Empty) };
        }

        /// <summary>A named screen says its name when it is back in charge.</summary>
        [Fact]
        public void ANamedScreenComingBackSaysItsName()
        {
            var coordinator = CreateCoordinator();
            bool active = true;
            coordinator.OnMovieLoaded("EscapeMenu", new FakePauseMenu(), () => active);
            coordinator.Tick();

            active = false;
            coordinator.Tick();
            active = true;
            coordinator.Tick();

            Assert.Equal("Pause menu", _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// A screen whose layer closes without any release event (the pause menu over a
        /// conversation, round 92's open offer): the screen beneath announces itself.
        /// </summary>
        [Fact]
        public void WhenTheScreenAboveDiesWithoutARelease_TheOneBeneathAnnouncesItself()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."));
            bool pauseAlive = true;
            coordinator.OnMovieLoaded("EscapeMenu", new FakePauseMenu(), null, () => pauseAlive);
            coordinator.Tick();
            Assert.Equal("Pause menu", _screenReader.Announced.Last().Text);

            pauseAlive = false;
            coordinator.Tick();

            Assert.Equal("Town Center", _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// A screen of the game's screen stack that closes is told twice, by the release of its
        /// layer and by the pop: whichever comes first says the way back, and the other nothing.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AReturnAlreadyAnnouncedIsNotSaidTwice(bool released)
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."));
            bool pauseAlive = true;
            var pause = new FakePauseMenu();
            coordinator.OnMovieLoaded("EscapeMenu", pause, null, () => pauseAlive);
            coordinator.Tick();
            int spoken = _screenReader.Announced.Count;

            if (released)
            {
                coordinator.OnMovieReleased(pause);
            }
            else
            {
                pauseAlive = false;
            }

            coordinator.OnScreenPopped();
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(OfTheMenu, SpokenSince(spoken));
        }

        private static readonly string[] OfTheMenu = { "Town Center" };

        /// <summary>What was spoken after so many lines.</summary>
        private string[] SpokenSince(int lines) => _screenReader.Announced.Skip(lines).Select(line => line.Text).ToArray();

        /// <summary>
        /// Round 147, from a session's log: a link from one page of the encyclopedia to the
        /// next. The game lets go of the old page and builds the new one in one go, and in
        /// between nobody is back anywhere: "Town Center" was heard between the two pages.
        /// </summary>
        [Fact]
        public void APageThatTheNextOneReplacesInOneGo_SaysNothingOfTheScreenBeneath()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."));
            var page = new FakeTitledList { TitleText = "Heroes" };
            coordinator.OnMovieLoaded("EncyclopediaPage", page);
            coordinator.Tick();
            int spoken = _screenReader.Announced.Count;

            coordinator.OnMovieReleased(page);
            coordinator.OnMovieLoaded("EncyclopediaPage", new FakeTitledList { TitleText = "Settlements" });
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(new[] { "Leaderboard. Settlements. Up and down browse champions." }, SpokenSince(spoken));
        }

        /// <summary>And the last page that closes: the screen beneath is said once, when the frame's upkeep finds nothing new in front.</summary>
        [Fact]
        public void WhenTheLastPageCloses_TheScreenBeneathIsSaidAtTheNextUpkeep()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."));
            var page = new FakeTitledList { TitleText = "Heroes" };
            coordinator.OnMovieLoaded("EncyclopediaPage", page);
            coordinator.Tick();
            int spoken = _screenReader.Announced.Count;

            coordinator.OnMovieReleased(page);
            Assert.Equal(spoken, _screenReader.Announced.Count);

            coordinator.Tick();
            coordinator.Tick();
            Assert.Equal(OfTheMenu, SpokenSince(spoken));
        }

        /// <summary>A page that opened and closed before any upkeep was heard all the same, so the way back is said too.</summary>
        [Fact]
        public void APageThatClosesBeforeTheFirstUpkeep_StillSaysTheScreenBeneath()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."));
            coordinator.Tick();
            var page = new FakeTitledList { TitleText = "Heroes" };
            coordinator.OnMovieLoaded("EncyclopediaPage", page);
            int spoken = _screenReader.Announced.Count;

            coordinator.OnMovieReleased(page);
            coordinator.Tick();

            Assert.Equal(OfTheMenu, SpokenSince(spoken));
        }

        /// <summary>Two screens that close in one go: only the one that is left says itself.</summary>
        [Fact]
        public void TwoScreensThatCloseInOneGo_SayOnlyWhatIsLeft()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."));
            var pause = new FakePauseMenu();
            coordinator.OnMovieLoaded("EscapeMenu", pause);
            var page = new FakeTitledList { TitleText = "Heroes" };
            coordinator.OnMovieLoaded("EncyclopediaPage", page);
            coordinator.Tick();
            int spoken = _screenReader.Announced.Count;

            coordinator.OnMovieReleased(page);
            coordinator.OnMovieReleased(pause);
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(OfTheMenu, SpokenSince(spoken));
        }

        /// <summary>A screen that closes while its neighbour beneath is still covered is told when that one is there.</summary>
        [Fact]
        public void AScreenBeneathThatIsNotThereYet_IsSaidTheFrameItIs()
        {
            var coordinator = CreateCoordinator();
            bool active = true;
            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."), () => active);
            var page = new FakeTitledList { TitleText = "Heroes" };
            coordinator.OnMovieLoaded("EncyclopediaPage", page);
            coordinator.Tick();
            int spoken = _screenReader.Announced.Count;

            active = false;
            coordinator.OnMovieReleased(page);
            coordinator.Tick();
            Assert.Empty(SpokenSince(spoken));

            active = true;
            coordinator.Tick();
            coordinator.Tick();
            Assert.Equal(OfTheMenu, SpokenSince(spoken));
        }

        /// <summary>A screen that is not active yet on the frame it loads is not announced a second time once it is.</summary>
        [Fact]
        public void AScreenThatBecomesActiveAFrameAfterLoading_IsNotAnnouncedTwice()
        {
            var coordinator = CreateCoordinator();
            bool active = false;
            coordinator.OnMovieLoaded("EscapeMenu", new FakePauseMenu(), () => active);
            int spoken = _screenReader.Announced.Count;

            coordinator.Tick();
            active = true;
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(spoken, _screenReader.Announced.Count);
        }

        /// <summary>Browsing a screen is not a return: ticks between gestures say nothing.</summary>
        [Fact]
        public void OrdinaryUseSaysNothingExtra()
        {
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", Menu("Town Center", "Galend is governed by Derthert."));
            coordinator.Tick();
            coordinator.MoveNext();
            int spoken = _screenReader.Announced.Count;

            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(spoken, _screenReader.Announced.Count);
        }
    }
}
