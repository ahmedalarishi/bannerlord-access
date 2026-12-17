using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// A tutorial's hint, read from the one of nine slots that is on: its title, its text and its
    /// step, a sentence each. The real registration runs here, over fakes of the game's types.
    /// </summary>
    public class TutorialHintTests : ScreenBuilderTests
    {
        private const string PanelType = "SandBox.ViewModelCollection.Tutorial.TutorialVM";

        [StandsFor(PanelType)]
        private sealed class FakeTutorial
        {
            public bool IsVisible { get; set; } = true;

            public FakeHint CenterItem { get; } = new FakeHint();

            public FakeHint LeftItem { get; } = new FakeHint();

            public FakeHint RightItem { get; } = new FakeHint();

            public FakeHint TopItem { get; } = new FakeHint();

            public FakeHint BottomItem { get; } = new FakeHint();

            public FakeHint LeftBottomItem { get; } = new FakeHint();

            public FakeHint LeftTopItem { get; } = new FakeHint();

            public FakeHint RightBottomItem { get; } = new FakeHint();

            public FakeHint RightTopItem { get; } = new FakeHint();
        }

        [StandsFor("SandBox.ViewModelCollection.Tutorial.TutorialItemVM")]
        private sealed class FakeHint
        {
            public bool IsEnabled { get; set; }

            public string? TitleText { get; set; }

            public string? DescriptionText { get; set; }

            public string? StepCountText { get; set; }
        }

        private readonly FakeTutorial _tutorial = new FakeTutorial();

        private string? Hint()
        {
            var screens = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(screens);
            return screens.Find(PanelType)!.OverlayComposer!(_tutorial, Log);
        }

        [Fact]
        public void The_slot_that_is_on_is_read_a_sentence_each()
        {
            _tutorial.TopItem.IsEnabled = true;
            _tutorial.TopItem.TitleText = "Movement";
            _tutorial.TopItem.DescriptionText = "Move with your keys.";
            _tutorial.TopItem.StepCountText = "1/3";

            Assert.Equal("Hint. Movement. Move with your keys. 1/3", Hint());
        }

        /// <summary>The game's own marks stay, and no period comes behind one.</summary>
        [Fact]
        public void A_text_with_a_mark_of_its_own_gets_no_second_one()
        {
            _tutorial.LeftItem.IsEnabled = true;
            _tutorial.LeftItem.TitleText = "Ready to fight?";
            _tutorial.LeftItem.DescriptionText = "Draw your weapon.";
            _tutorial.LeftItem.StepCountText = "DISABLED";

            Assert.Equal("Hint. Ready to fight? Draw your weapon.", Hint());
        }

        [Fact]
        public void Nothing_is_read_where_no_slot_is_on_or_the_panel_is_hidden()
        {
            Assert.Null(Hint());

            _tutorial.CenterItem.IsEnabled = true;
            _tutorial.CenterItem.TitleText = "Movement";
            _tutorial.IsVisible = false;
            Assert.Null(Hint());
        }
    }
}
