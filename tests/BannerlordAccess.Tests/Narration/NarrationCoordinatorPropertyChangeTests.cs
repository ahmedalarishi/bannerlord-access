using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Screens that swap their content in place (the narrative stage hosts every story step
    /// on one ViewModel via RefreshMenu) re-announce when a declared property changes.
    /// The game-facing patch routes typed PropertyChangedWithValue events into
    /// OnViewModelPropertyChanged; these tests drive that entry point directly.
    /// </summary>
    public class NarrationCoordinatorPropertyChangeTests
    {
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();
        private readonly FakeLogSink _logSink = new FakeLogSink();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(_logSink));
        }

        private void RegisterNarrativeLikeStage()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Character creation")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Title", "Description" },
            });
        }

        [Fact]
        public void DeclaredPropertyChange_ReannouncesTheScreen_WithLiveContent()
        {
            RegisterNarrativeLikeStage();
            var stage = new FakeCultureStage { Title = "Early Childhood", Description = "Your early years were..." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("NarrativeStage", stage);

            stage.Title = "Adolescence";
            stage.Description = "As a youth you...";
            coordinator.OnViewModelPropertyChanged(stage, "Title");

            Assert.Equal(
                "Character creation. Adolescence. As a youth you...",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void PropertyChangeReannounce_OmitsTheAttachHint()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Conversation")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "Space selects, Enter continues.",
                ReannounceOnPropertyChange = new[] { "Description" },
            });
            var stage = new FakeCultureStage { Title = "Nogand", Description = "First line." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", stage);
            Assert.EndsWith("Space selects, Enter continues.", _screenReader.Announced.Last().Text);

            stage.Description = "Second line.";
            coordinator.OnViewModelPropertyChanged(stage, "Description");

            Assert.Equal("Conversation. Nogand. Second line.", _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 90, the user's report from the board game: every turn switch re-announced
        /// the screen's title ("Board game. Opponent's Turn. You moved from C2 to B2.", 65
        /// times in one session). The title belongs to the attach announcement and to the
        /// header the player asks for, not to every change of content.
        /// </summary>
        [Fact]
        public void AScreenThatOmitsItsNameOnChanges_SpeaksOnlyTheNewContent_AndTheHeaderKeepsTheName()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Board game")
            {
                AnnounceProperties = new[] { "Title" },
                AttachHint = "Arrows move over the board.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Title" },
                ScreenNameSpeech = ScreenNameSpeech.NotOnChanges,
            });
            var stage = new FakeCultureStage { Title = "Your Turn" };
            stage.Cultures.Add(new FakeCulture("Dice", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("BoardGame", stage);
            Assert.Equal("Board game. Your Turn. Arrows move over the board.", _screenReader.Announced.Last().Text);

            stage.Title = "Opponent's Turn";
            coordinator.OnViewModelPropertyChanged(stage, "Title");
            Assert.Equal("Opponent's Turn", _screenReader.Announced.Last().Text);

            coordinator.FocusHeader();
            Assert.Equal("Board game. Opponent's Turn", _screenReader.Announced.Last().Text);
        }

        private void RegisterConversationLike(bool introductionWaits)
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Conversation")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "Press Enter to continue.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Description" },
                ScreenNameSpeech = ScreenNameSpeech.OnOpenOnly,
                IntroductionWaitsForContent = introductionWaits,
            });
        }

        /// <summary>
        /// Round 91, the user's ask for conversations: the speaker's name and the line,
        /// not "Conversation" before every line — the screen's name once, when it opens.
        /// Unlike the board game, re-reads drop it too (the arrows on a line without
        /// answers, and the line above the first answer).
        /// </summary>
        [Fact]
        public void AScreenThatSpeaksItsNameOnlyWhenOpened_DropsItFromChangesAndRereads()
        {
            RegisterConversationLike(introductionWaits: false);
            var line = new FakeCultureStage { Title = "Nogand", Description = "First line." };
            line.Cultures.Add(new FakeCulture("Let us ride.", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", line);
            Assert.Equal("Conversation. Nogand. First line. Press Enter to continue.", _screenReader.Announced.Last().Text);

            line.Description = "Second line.";
            coordinator.OnViewModelPropertyChanged(line, "Description");
            Assert.Equal("Nogand. Second line.", _screenReader.Announced.Last().Text);

            coordinator.FocusHeader();
            Assert.Equal("Nogand. Second line.", _screenReader.Announced.Last().Text);

            line.Cultures.Clear(); // a line without answers: the arrows re-read it
            coordinator.MoveNext();
            Assert.Equal("Nogand. Second line. Press Enter to continue.", _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 91, from the field log: a conversation's movie loads before the game
        /// fills its first line, so the opening read "Conversation. Press Enter to
        /// continue." — a hint composed for an answer list the game had not built yet —
        /// and the line followed separately. The opening now speaks the name alone and
        /// the first change that brings the line completes it, hint included.
        /// </summary>
        [Fact]
        public void AnIntroductionThatWaitsForContent_SpeaksTheNameFirst_ThenTheContentWithTheHint()
        {
            RegisterConversationLike(introductionWaits: true);
            var line = new FakeCultureStage { Title = string.Empty, Description = string.Empty };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", line);
            Assert.Equal("Conversation", _screenReader.Announced.Last().Text);

            line.Title = "Game Host";
            line.Description = "Greetings, traveler.";
            coordinator.OnViewModelPropertyChanged(line, "Description");
            Assert.Equal("Game Host. Greetings, traveler. Press Enter to continue.", _screenReader.Announced.Last().Text);

            line.Description = "Very well.";
            coordinator.OnViewModelPropertyChanged(line, "Description");
            Assert.Equal("Game Host. Very well.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void AWaitingIntroduction_StaysQuietUntilContentArrives()
        {
            RegisterConversationLike(introductionWaits: true);
            var line = new FakeCultureStage { Title = string.Empty, Description = string.Empty };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", line);
            int spoken = _screenReader.Announced.Count;

            coordinator.OnViewModelPropertyChanged(line, "Description"); // still nothing to say
            Assert.Equal(spoken, _screenReader.Announced.Count);

            line.Title = "Game Host";
            line.Description = "Greetings, traveler.";
            coordinator.OnViewModelPropertyChanged(line, "Description");
            Assert.Equal("Game Host. Greetings, traveler. Press Enter to continue.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void AMenuWhoseIntroductionWaits_KeepsItsNameOnLaterChanges()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Menu")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "Up and down browse options.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Description" },
                IntroductionWaitsForContent = true,
            });
            var menu = new FakeCultureStage { Title = string.Empty, Description = string.Empty };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", menu);
            Assert.Equal("Menu", _screenReader.Announced.Last().Text);

            menu.Title = "Town Center";
            menu.Description = "Galend is governed by Derthert.";
            coordinator.OnViewModelPropertyChanged(menu, "Description");
            Assert.Equal(
                "Town Center. Galend is governed by Derthert. Up and down browse options.",
                _screenReader.Announced.Last().Text);

            menu.Title = "Backstreet";
            menu.Description = "You are in the backstreets.";
            coordinator.OnViewModelPropertyChanged(menu, "Description");
            Assert.Equal("Menu. Backstreet. You are in the backstreets.", _screenReader.Announced.Last().Text);
        }

        /// <summary>
        /// Round 150, from the owner's log: an encounter's menu came back from its talk with a
        /// part that held no word, and the introduction took that for its text. Its keys were
        /// said first, and the text a moment after. A part without a letter or a digit is no
        /// content: the introduction waits on, and the log says what the part held.
        /// </summary>
        [Theory]
        [InlineData(" ")]
        [InlineData(".")]
        public void AnIntroduction_WaitsPastAPartThatSaysNothing(string blank)
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Menu")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "Up and down browse options.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Description" },
                IntroductionWaitsForContent = true,
                ScreenNameSpeech = ScreenNameSpeech.Never,
            });
            var menu = new FakeCultureStage { Title = string.Empty, Description = blank };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("GameMenu", menu);
            menu.Description = blank + blank;
            coordinator.OnViewModelPropertyChanged(menu, "Description");
            Assert.Empty(_screenReader.Announced);

            menu.Description = "You have encountered Deserters.";
            coordinator.OnViewModelPropertyChanged(menu, "Description");

            Assert.Equal("You have encountered Deserters. Up and down browse options.", _screenReader.Announced.Single().Text);
            Assert.Contains(_logSink.Entries, entry => entry.Message.Contains($"says nothing yet: U+{(int)blank[0]:X4}"));
        }

        [Fact]
        public void AScreenThatArrivesWithItsContent_IntroducesItselfWhole()
        {
            RegisterConversationLike(introductionWaits: true);
            var line = new FakeCultureStage { Title = "Game Host", Description = "Greetings, traveler." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", line);

            Assert.Equal(
                "Conversation. Game Host. Greetings, traveler. Press Enter to continue.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void ARestartingScreen_SpeaksItsHintAgain_AndBrowsingStartsOverAtTheTop()
        {
            // The campaign start screen (v1.5.7) swaps its whole list in place when it
            // moves from choosing a start to the advanced options: the cursor must not
            // land mid-list on an unrelated row, and the new stage needs its usage hint.
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Campaign start")
            {
                AnnounceProperties = new[] { "Title" },
                AttachHint = "Space chooses.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Title" },
                ReannounceRestartsScreen = true,
            });
            var stage = new FakeCultureStage { Title = "Choose a start" };
            stage.Cultures.Add(new FakeCulture("Default", string.Empty));
            stage.Cultures.Add(new FakeCulture("Advanced", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("CampaignStartingOptionsScreen", stage);
            coordinator.MoveNext();
            coordinator.MoveNext(); // on "Advanced", the second row

            stage.Title = "Advanced Starting Options";
            stage.Cultures.Clear();
            stage.Cultures.Add(new FakeCulture("General", string.Empty));
            stage.Cultures.Add(new FakeCulture("Fast Mode", string.Empty));
            stage.Cultures.Add(new FakeCulture("Seed", string.Empty));
            coordinator.OnViewModelPropertyChanged(stage, "Title");

            Assert.Equal(
                "Campaign start. Advanced Starting Options. Space chooses.",
                _screenReader.Announced.Last().Text);

            coordinator.MoveNext();
            Assert.Equal("General, 1 of 3", _screenReader.Announced.Last().Text);
        }

        /// <summary>A screen whose parts the game sets one after another, and whose list is another one after that.</summary>
        private (FakeCultureStage Stage, NarrationCoordinator Coordinator) AStepThatSpeaksOncePerFrame(System.Func<bool>? isInPlay = null)
        {
            var (stage, coordinator) = AStepThatJustOpened(isInPlay);
            coordinator.Tick();
            _screenReader.Announced.Clear();
            return (stage, coordinator);
        }

        /// <summary>The same in the frame it opens in: it has said itself, and no upkeep has been.</summary>
        private (FakeCultureStage Stage, NarrationCoordinator Coordinator) AStepThatJustOpened(System.Func<bool>? isInPlay = null)
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Story")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "Space chooses.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Title", "Description" },
                ReannounceRestartsList = true,
                SpeaksOncePerFrame = true,
            });
            var stage = new FakeCultureStage { Title = "Family", Description = "You were born to..." };
            stage.Cultures.Add(new FakeCulture("Merchants", string.Empty));
            stage.Cultures.Add(new FakeCulture("Farmers", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Story", stage, isInPlay);
            return (stage, coordinator);
        }

        /// <summary>The game sets the title, and tells of it.</summary>
        private static void Sets(NarrationCoordinator coordinator, FakeCultureStage stage, string title)
        {
            stage.Title = title;
            coordinator.OnViewModelPropertyChanged(stage, "Title");
        }

        [Fact]
        public void AScreenThatSpeaksOncePerFrame_SaysItsChangesTogetherAtTheUpkeep_WithoutTheHint()
        {
            var (stage, coordinator) = AStepThatSpeaksOncePerFrame();

            stage.Title = "Childhood";
            coordinator.OnViewModelPropertyChanged(stage, "Title");
            stage.Description = "You were noted for...";
            coordinator.OnViewModelPropertyChanged(stage, "Description");
            Assert.Empty(_screenReader.Announced);

            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(
                ("Story. Childhood. You were noted for...", AnnouncementPriority.High), _screenReader.Announced.Single());
        }

        [Fact]
        public void AChangeThatBringsAnotherList_PutsTheCursorBeforeItsFirstRow()
        {
            var (stage, coordinator) = AStepThatSpeaksOncePerFrame();
            coordinator.MoveNext();
            coordinator.MoveNext();

            stage.Title = "Childhood";
            coordinator.OnViewModelPropertyChanged(stage, "Title");
            coordinator.Tick();
            coordinator.MoveNext();

            Assert.Equal("Merchants, 1 of 2", _screenReader.Announced.Last().Text);
        }

        /// <summary>What lies over a screen owns the speech: a change is said once the screen is in front again, and not under a popup.</summary>
        [Fact]
        public void AChangeUnderAPopupThatCameInTheSameFrame_WaitsForTheWayBack()
        {
            var (stage, coordinator) = AStepThatSpeaksOncePerFrame();
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Dialog"));
            var dialog = new FakeMenuViewModel();

            stage.Title = "Childhood";
            coordinator.OnViewModelPropertyChanged(stage, "Title");
            coordinator.OnMovieLoaded("Dialog", dialog);
            coordinator.Tick();
            Assert.DoesNotContain(_screenReader.Announced, line => line.Text.Contains("Childhood"));

            coordinator.OnMovieReleased(dialog);
            coordinator.Tick();
            coordinator.Tick();
            Assert.Single(_screenReader.Announced, line => line.Text.Contains("Childhood"));
        }

        /// <summary>The same where the mod knows nothing of what lies over it: the game has then only taken the screen's layer out of play.</summary>
        [Fact]
        public void AChangeOfAScreenWhoseLayerWentOutOfPlayInTheSameFrame_WaitsUntilItIsBack()
        {
            bool isInPlay = true;
            var (stage, coordinator) = AStepThatSpeaksOncePerFrame(() => isInPlay);

            stage.Title = "Childhood";
            coordinator.OnViewModelPropertyChanged(stage, "Title");
            isInPlay = false;
            coordinator.Tick();
            Assert.Empty(_screenReader.Announced);

            isInPlay = true;
            coordinator.Tick();
            coordinator.Tick();
            Assert.Single(_screenReader.Announced, line => line.Text.Contains("Childhood"));
        }

        /// <summary>
        /// Round 164. The game draws a screen once a frame. What it sets and takes back before that
        /// is never seen, so it is no change: nothing is said, and the cursor stays on its row. The
        /// character sheet does it after each perk chosen for a companion.
        /// </summary>
        [Fact]
        public void AChangeTakenBackWithinTheFrame_IsNone()
        {
            var (stage, coordinator) = AStepThatSpeaksOncePerFrame();
            coordinator.MoveNext();
            coordinator.MoveNext();
            _screenReader.Announced.Clear();

            Sets(coordinator, stage, "Childhood");
            Sets(coordinator, stage, "Family");
            coordinator.Tick();
            coordinator.Tick();
            Assert.Empty(_screenReader.Announced);

            coordinator.ReadCurrent();
            Assert.Equal("Farmers, 2 of 2", _screenReader.Announced.Single().Text);
        }

        /// <summary>It is over with that frame: what changes later under another screen is not said at the way back, as ever.</summary>
        [Fact]
        public void AChangeTakenBack_LeavesNothingToSayAtALaterWayBack()
        {
            var (stage, coordinator) = AStepThatSpeaksOncePerFrame();
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Dialog"));
            var dialog = new FakeMenuViewModel();
            Sets(coordinator, stage, "Childhood");
            Sets(coordinator, stage, "Family");
            coordinator.Tick();

            coordinator.OnMovieLoaded("Dialog", dialog);
            coordinator.Tick();
            Sets(coordinator, stage, "Youth");
            coordinator.OnMovieReleased(dialog);
            coordinator.Tick();
            coordinator.Tick();

            Assert.Equal(new[] { "Dialog", "Story" }, _screenReader.Announced.Select(line => line.Text));
        }

        /// <summary>The frame a screen opens in counts as well: it has said itself by then.</summary>
        [Fact]
        public void AChangeTakenBackInTheFrameTheScreenOpensIn_IsNone()
        {
            var (stage, coordinator) = AStepThatJustOpened();

            Sets(coordinator, stage, "Childhood");
            Sets(coordinator, stage, "Family");
            coordinator.Tick();

            Assert.Equal("Story. Family. You were born to... Space chooses.", _screenReader.Announced.Single().Text);
        }

        /// <summary>What was said last is what counts: an earlier text that comes back is news once another one was said.</summary>
        [Fact]
        public void AChangeThatStays_IsSaid_AlsoBackToAnEarlierText()
        {
            var (stage, coordinator) = AStepThatSpeaksOncePerFrame();

            foreach (string title in new[] { "Childhood", "Family", "Childhood" })
            {
                Sets(coordinator, stage, title);
                coordinator.Tick();
            }

            Assert.Equal(
                new[]
                {
                    "Story. Childhood. You were born to...",
                    "Story. Family. You were born to...",
                    "Story. Childhood. You were born to...",
                },
                _screenReader.Announced.Select(line => line.Text));
        }

        /// <summary>
        /// A change under another screen is not said, and from the way back on it is what the
        /// player has before them. So the text that was said last of all is news when it comes back.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void AfterAChangeUnderAnotherScreen_TheEarlierTextIsNews(bool theOtherScreenIsKnown)
        {
            bool isInPlay = true;
            var (stage, coordinator) = AStepThatSpeaksOncePerFrame(() => isInPlay);
            _registry.Register(typeof(FakeMenuViewModel).FullName!, new ScreenDescriptor("Dialog"));
            var dialog = new FakeMenuViewModel();
            if (theOtherScreenIsKnown)
            {
                coordinator.OnMovieLoaded("Dialog", dialog);
            }
            else
            {
                isInPlay = false; // the mod knows nothing of it: the game took this screen's layer out of play
            }

            coordinator.Tick();
            Sets(coordinator, stage, "Childhood");
            coordinator.Tick();
            isInPlay = true;
            coordinator.OnMovieReleased(dialog);
            coordinator.Tick();
            Assert.DoesNotContain(_screenReader.Announced, line => line.Text.Contains("Childhood"));
            _screenReader.Announced.Clear();

            Sets(coordinator, stage, "Family");
            coordinator.Tick();

            Assert.Equal("Story. Family. You were born to...", _screenReader.Announced.Single().Text);
        }

        [Fact]
        public void WithoutRestart_ADeclaredChangeKeepsTheCursor()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Hero")
            {
                AnnounceProperties = new[] { "Title" },
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ReannounceOnPropertyChange = new[] { "Title" },
            });
            var stage = new FakeCultureStage { Title = "Polmarc" };
            stage.Cultures.Add(new FakeCulture("Vigor", string.Empty));
            stage.Cultures.Add(new FakeCulture("Control", string.Empty));
            stage.Cultures.Add(new FakeCulture("Endurance", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("CharacterDeveloper", stage);
            coordinator.MoveNext();
            coordinator.MoveNext();

            stage.Title = "Gudra";
            coordinator.OnViewModelPropertyChanged(stage, "Title");
            coordinator.MoveNext();

            Assert.Equal("Endurance, 3 of 3", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void EmptyAnswerList_ArrowsRereadTheDialog()
        {
            // First tutorial line has no choices: arrows must re-read the dialog, not say
            // "Menu is empty".
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Conversation")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
            });
            var stage = new FakeCultureStage { Title = "Nogand", Description = "We must ride." };
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", stage);

            coordinator.MoveNext();

            Assert.Equal("Conversation. Nogand. We must ride.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void MovePrevious_AtFirstItem_RereadsScreenContext()
        {
            // User suggestion: pressing Up past the top re-reads the question/dialog text.
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Conversation")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "Hint that must not repeat.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
            });
            var stage = new FakeCultureStage { Title = "Nogand", Description = "Choose wisely." };
            stage.Cultures.Add(new FakeCulture("Yes", string.Empty));
            stage.Cultures.Add(new FakeCulture("No", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", stage);
            coordinator.MoveNext(); // on "Yes", the first item

            coordinator.MovePrevious();

            Assert.Equal("Conversation. Nogand. Choose wisely.", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void DigitActivation_ChoosesTheNthVisibleAnswer()
        {
            // Conversations: Space/Enter are the game's continue keys (they would skip the
            // NPC's voiced reply), so answers are chosen by number.
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Conversation")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ItemActivateMethod = "ExecuteSelectCulture",
                DigitItemActivation = true,
                SuppressBareSpaceActivation = true,
            });
            var stage = new FakeCultureStage();
            stage.Cultures.Add(new FakeCulture("First answer", string.Empty));
            stage.Cultures.Add(new FakeCulture("Second answer", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", stage);

            coordinator.ActivateItemAtPosition(2);

            Assert.True(stage.Cultures[1].IsSelected);
            Assert.False(stage.Cultures[0].IsSelected);
        }

        [Fact]
        public void DigitActivation_OutOfRange_DoesNothing()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Conversation")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ItemActivateMethod = "ExecuteSelectCulture",
                DigitItemActivation = true,
            });
            var stage = new FakeCultureStage();
            stage.Cultures.Add(new FakeCulture("Only answer", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("SPConversation", stage);
            int before = _screenReader.Announced.Count;

            coordinator.ActivateItemAtPosition(5);

            Assert.False(stage.Cultures[0].IsSelected);
            Assert.Equal(before, _screenReader.Announced.Count);
        }

        [Fact]
        public void DigitActivation_IgnoredWhenDescriptorDoesNotOptIn()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Plain menu")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ItemActivateMethod = "ExecuteSelectCulture",
            });
            var stage = new FakeCultureStage();
            stage.Cultures.Add(new FakeCulture("Item", string.Empty));
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("Menu", stage);

            coordinator.ActivateItemAtPosition(1);

            Assert.False(stage.Cultures[0].IsSelected);
        }

        [Fact]
        public void UndeclaredPropertyChange_AnnouncesNothing()
        {
            RegisterNarrativeLikeStage();
            var stage = new FakeCultureStage();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("NarrativeStage", stage);
            int before = _screenReader.Announced.Count;

            coordinator.OnViewModelPropertyChanged(stage, "SomethingElse");

            Assert.Equal(before, _screenReader.Announced.Count);
        }

        [Fact]
        public void PropertyChange_OnUnknownViewModel_AnnouncesNothing()
        {
            RegisterNarrativeLikeStage();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("NarrativeStage", new FakeCultureStage());
            int before = _screenReader.Announced.Count;

            coordinator.OnViewModelPropertyChanged(new object(), "Title");

            Assert.Equal(before, _screenReader.Announced.Count);
        }

        [Fact]
        public void PropertyChange_OnBuriedContext_AnnouncesNothing_TopOwnsSpeech()
        {
            RegisterNarrativeLikeStage();
            _registry.Register(typeof(FakeNoticeViewModel).FullName!, new ScreenDescriptor("Notice")
            {
                AnnounceProperties = new[] { "NoticeContentText" },
            });
            var stage = new FakeCultureStage();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("NarrativeStage", stage);
            coordinator.OnMovieLoaded("Popup", new FakeNoticeViewModel());
            int before = _screenReader.Announced.Count;

            coordinator.OnViewModelPropertyChanged(stage, "Title");

            Assert.Equal(before, _screenReader.Announced.Count);
        }

        [Fact]
        public void SelectionAnnouncement_ReadsAllConfiguredProperties()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Character creation")
            {
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ItemSelectedProperty = "IsSelected",
                ItemActivateMethod = "ExecuteSelectCulture",
                ItemDetailProperties = new[] { "DescriptionText", "EffectText" },
                AnnounceCurrentAfterActivate = true,
            });
            var stage = new FakeCultureStage();
            stage.Cultures.Add(new FakeCulture("Merchant childhood", "You grew up among traders.")
            {
                EffectText = "Trade plus 10. Charm plus 5.",
            });
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("NarrativeStage", stage);
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.Equal(
                "Merchant childhood, selected, 1 of 1. You grew up among traders. Trade plus 10. Charm plus 5.",
                _screenReader.Announced.Last().Text);
        }
    }
}
