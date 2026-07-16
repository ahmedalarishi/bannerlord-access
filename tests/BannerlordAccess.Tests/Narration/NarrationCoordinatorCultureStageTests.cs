using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Character-creation stage screens: browse with arrows, Space selects (announcing the
    /// selection's description), Enter/Escape belong to the game (advance/back).
    /// </summary>
    public class NarrationCoordinatorCultureStageTests
    {
        private readonly FakeScreenReader _screenReader = new FakeScreenReader();
        private readonly ScreenDescriptorRegistry _registry = new ScreenDescriptorRegistry();

        private NarrationCoordinator CreateCoordinator()
        {
            return new NarrationCoordinator(_screenReader, _registry, new LogService(new FakeLogSink()));
        }

        private void RegisterCultureStage()
        {
            _registry.Register(typeof(FakeCultureStage).FullName!, new ScreenDescriptor("Character creation")
            {
                AnnounceProperties = new[] { "Title", "Description" },
                AttachHint = "Space selects, Enter continues.",
                ListPropertyName = "Cultures",
                ItemTextProperty = "NameText",
                ItemSelectedProperty = "IsSelected",
                ItemActivateMethod = "ExecuteSelectCulture",
                ItemDetailProperties = new[] { "DescriptionText" },
                AnnounceCurrentAfterActivate = true,
                SuppressEnterActivation = true,
            });
        }

        private static FakeCultureStage Stage()
        {
            var stage = new FakeCultureStage();
            stage.Cultures.Add(new FakeCulture("Vlandia", "Vlandians field heavy cavalry."));
            stage.Cultures.Add(new FakeCulture("Sturgia", "Sturgians fight on foot in shield walls."));
            return stage;
        }

        [Fact]
        public void Attach_AnnouncesScreenTitleDescriptionAndHint()
        {
            RegisterCultureStage();
            var coordinator = CreateCoordinator();

            coordinator.OnMovieLoaded("CharacterCreationCultureStage", Stage());

            Assert.Equal(
                "Character creation. Culture. Choose your character's culture: Space selects, Enter continues.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void BrowsingOntoSelectedItem_ReadsItsDetails_MatchingThePersistentOnScreenText()
        {
            // User-requested consistency: a selected option keeps its description visible on
            // screen, so browsing back onto it re-reads that description too.
            RegisterCultureStage();
            var stage = Stage();
            stage.Cultures[0].IsSelected = true;
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("CharacterCreationCultureStage", stage);

            coordinator.MoveNext();

            Assert.Equal(
                "Vlandia, selected, 1 of 2. Vlandians field heavy cavalry.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void BrowsingOntoUnselectedItem_StaysConcise()
        {
            RegisterCultureStage();
            var stage = Stage();
            stage.Cultures[0].IsSelected = true;
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("CharacterCreationCultureStage", stage);
            coordinator.MoveNext();

            coordinator.MoveNext(); // Sturgia, not selected

            Assert.Equal("Sturgia, 2 of 2", _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void Space_SelectsCulture_AnnouncesLineWithDescription()
        {
            RegisterCultureStage();
            var stage = Stage();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("CharacterCreationCultureStage", stage);
            coordinator.MoveNext();

            coordinator.ActivateCurrentItem();

            Assert.True(stage.Cultures[0].IsSelected);
            Assert.Equal(
                "Vlandia, selected, 1 of 2. Vlandians field heavy cavalry.",
                _screenReader.Announced.Last().Text);
        }

        [Fact]
        public void Enter_IsSuppressed_TheGameOwnsStageAdvance()
        {
            RegisterCultureStage();
            var stage = Stage();
            var coordinator = CreateCoordinator();
            coordinator.OnMovieLoaded("CharacterCreationCultureStage", stage);
            coordinator.MoveNext();
            int before = _screenReader.Announced.Count;

            coordinator.Activate();

            Assert.False(stage.Cultures[0].IsSelected);
            Assert.Equal(before, _screenReader.Announced.Count);
        }
    }
}
