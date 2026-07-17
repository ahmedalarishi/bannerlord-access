using System.Linq;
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

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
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
