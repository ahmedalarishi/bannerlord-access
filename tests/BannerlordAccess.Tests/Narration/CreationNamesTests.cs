using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The names in character creation (round 150, the owner's note that a name could not be
    /// typed there). The game shows a text box on the review and on the clan's stage, and only
    /// a click reaches it. By the owner's choice, Space on the name's row opens the game's own
    /// dialog for a name with the name in it: Enter keeps the new one, Escape the old. The dice
    /// beside the hero's box is the row "Randomize". Read from the game's code, v1.5.7
    /// (CharacterCreationReviewStageVM, CharacterCreationClanNamingStageVM, and their prefabs).
    /// </summary>
    public class CreationNamesTests : ScreenBuilderTests
    {
        private const string Creation = "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.";
        private const string ReviewStage = Creation + "CharacterCreationReviewStageVM";
        private const string ClanStage = Creation + "CharacterCreationClanNamingStageVM";

        /// <summary>What the review shows under its title.</summary>
        private const string Words = "You prepare to set off for a grand adventure in Calradia! Here is your character. "
            + "Continue if you are ready, or go back to make changes.";

        [StandsFor(ReviewStage)]
        private sealed class FakeReview
        {
            /// <summary>The names the dice draws, in turn.</summary>
            [OnlyInTheFake]
            private readonly Queue<string> _drawn = new Queue<string>(new[] { "Bertram", "Cyra" });

            public string? Title { get; set; } = "Review";

            /// <summary>The sandbox's words for the page (CharacterCreationCampaignBehavior, v1.5.7).</summary>
            public string? Description { get; set; } = Words;

            public string? NameTextQuestion { get; set; } = "Enter your name";

            public string? Name { get; set; } = "Rhagaea";

            public List<FakeChoice> ReviewList { get; } = new List<FakeChoice>();

            public string NextStageText => "Next";

            public bool CanAdvance { get; set; } = true;

            public FakeHint CannotAdvanceReasonHint { get; } = new FakeHint();

            /// <summary>The dice: the game draws a first name of the hero's culture.</summary>
            public void ExecuteRandomizeName() => Name = _drawn.Dequeue();
        }

        [StandsFor(Creation + "CharacterCreationReviewStageItemVM")]
        private sealed class FakeChoice
        {
            public string? Title { get; set; }

            public string? Text { get; set; }

            public string? Description { get; set; }
        }

        [StandsFor(ClanStage)]
        private sealed class FakeClanStage
        {
            public string? Title { get; set; } = "Clan Name";

            public string? Description { get; set; } = "Choose your family name: ";

            public string? ClanName { get; set; } = "Paeoniads";

            public string NextStageText => "Next";

            public bool CanAdvance { get; set; } = true;

            public string? ClanNameNotApplicableReason { get; set; }
        }

        private readonly FakeNameDialog _dialog = new FakeNameDialog();

        /// <summary>The real declaration of a stage, with the dialog of this test behind it.</summary>
        private ScreenDescriptor Declared(string stage)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, _dialog);
            return registry.Find(stage)!;
        }

        private static FakeReview Review()
        {
            var review = new FakeReview();
            review.ReviewList.Add(new FakeChoice { Title = "Culture:", Text = "Empire", Description = "The people of the Empire." });
            review.ReviewList.Add(new FakeChoice { Title = "Family", Text = "A landlord's retainers", Description = "Vigor and Control." });
            return review;
        }

        private ListSource Rows(object stage, string stageType) => Declared(stageType).CustomListSource!(stage, Log)!;

        [Fact]
        public void The_review_has_the_name_then_Randomize_then_the_choices()
        {
            ListSource source = Rows(Review(), ReviewStage);

            Assert.Equal(
                new[] { "Enter your name: Rhagaea", "Randomize", "Culture: Empire", "Family: A landlord's retainers" },
                Rows(source));
            AssertEveryRowHasAnIdentityOfItsOwn(source);
        }

        [Fact]
        public void Space_on_the_name_opens_the_games_dialog_with_the_name_in_it_and_the_new_name_is_said_once()
        {
            FakeReview review = Review();
            ListSource source = Rows(review, ReviewStage);

            new ListNavigator(source).Activate(0);

            Assert.Equal(NameKind.Hero, _dialog.AskedKind);
            Assert.Equal("Enter your name", _dialog.AskedTitle);
            Assert.Equal("Rhagaea", _dialog.AskedStart);
            Assert.Null(source.WhatHappened!());
            _dialog.Answer!("Thyra");
            Assert.Equal("Thyra", review.Name);
            Assert.Equal("Enter your name: Thyra", source.WhatHappened!());
            Assert.Null(source.WhatHappened!());
            Assert.Equal("Enter your name: Thyra", source.TextAt(0));
        }

        [Fact]
        public void Escape_in_the_dialog_keeps_the_name_and_says_nothing_of_it()
        {
            FakeReview review = Review();
            ListSource source = Rows(review, ReviewStage);

            new ListNavigator(source).Activate(0);

            Assert.Equal("Rhagaea", review.Name);
            Assert.Null(source.WhatHappened!());
        }

        [Fact]
        public void Randomize_draws_a_name_as_the_dice_does_and_says_it()
        {
            FakeReview review = Review();
            var list = new ListNavigator(Rows(review, ReviewStage));

            Assert.Equal("Bertram", list.Activate(1).Announcement);
            Assert.Equal("Cyra", list.Activate(1).Announcement);
            Assert.Equal("Cyra", review.Name);
            Assert.Null(_dialog.AskedKind);
        }

        [Fact]
        public void Space_on_a_choice_still_reads_it_with_its_details()
        {
            var play = new ScreenInPlay(Declared(ReviewStage), Review(), Log);
            play.SaidAt(Key.Down);
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Culture: Empire, 3 of 4" }, play.SaidAt(Key.Down));

            Assert.Equal(new[] { "Culture: Empire, 3 of 4. The people of the Empire." }, play.SaidAt(Key.Space));
        }

        /// <summary>
        /// Round 152, from the owner's note: the review opened with "Review. Enter your name." and
        /// the name, which its first row says again. The screen shows its title, the page's words
        /// under it, then the question over the box (the review's prefab, read from the game's
        /// code, v1.5.7).
        /// </summary>
        [Fact]
        public void The_review_opens_with_its_title_and_the_words_under_it_as_the_screen_shows_them()
        {
            var play = new ScreenInPlay(Declared(ReviewStage), Review(), Log);

            Assert.Equal($"Review. {Words} {Declared(ReviewStage).AttachHint}", Assert.Single(play.Opening));
        }

        /// <summary>Up past the first row reads the top of the screen again: the title and its words, not the name.</summary>
        [Fact]
        public void Up_past_the_name_reads_the_title_and_its_words_again()
        {
            var play = new ScreenInPlay(Declared(ReviewStage), Review(), Log);
            play.SaidAt(Key.Down);

            Assert.Equal(new[] { $"Review. {Words}" }, play.SaidAt(Key.Up));
        }

        [Fact]
        public void The_review_says_what_Space_does_on_its_rows()
        {
            Assert.Equal(
                "Up and down browse the name and your choices. Space on the name opens a dialog to type a new one, "
                + "on Randomize draws one, on a choice reads its details. Enter continues, Escape goes back.",
                Declared(ReviewStage).AttachHint);
        }

        /// <summary>Enter is the stage's own: the next stage. On the name's row it opens no dialog, on either stage.</summary>
        [Theory]
        [InlineData("review")]
        [InlineData("clan")]
        public void Enter_on_the_name_moves_on_as_the_stage_does_and_opens_no_dialog(string stage)
        {
            ScreenInPlay play = stage == "review"
                ? new ScreenInPlay(Declared(ReviewStage), Review(), Log)
                : new ScreenInPlay(Declared(ClanStage), new FakeClanStage(), Log);
            play.SaidAt(Key.Down);

            play.SaidAtEnter();

            Assert.Null(_dialog.AskedKind);
        }

        /// <summary>
        /// Round 164. With a name that the game does not take, Enter does nothing, on either stage. The
        /// review has the reason as the hint of its button, the clan's stage under the box
        /// (CannotAdvanceReasonHint and ClanNameNotApplicableReason, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void Enter_with_a_name_that_the_game_does_not_take_says_why()
        {
            var review = Review();
            review.CanAdvance = false;
            review.CannotAdvanceReasonHint.HintText = "Character name should be between 3 and 50 characters";
            Assert.Equal(
                new[] { "Character name should be between 3 and 50 characters" },
                new ScreenInPlay(Declared(ReviewStage), review, Log).SaidAtEnter());

            var clan = new FakeClanStage { CanAdvance = false, ClanNameNotApplicableReason = "Clan name cannot be empty" };
            Assert.Equal(
                new[] { "Clan name cannot be empty" }, new ScreenInPlay(Declared(ClanStage), clan, Log).SaidAtEnter());
        }

        [Fact]
        public void The_clans_stage_has_its_name_and_Space_opens_the_dialog_with_the_clans_rule()
        {
            var stage = new FakeClanStage();
            ListSource source = Rows(stage, ClanStage);
            Assert.Equal(new[] { "Clan Name: Paeoniads" }, Rows(source));

            new ListNavigator(source).Activate(0);
            Assert.Equal(NameKind.Clan, _dialog.AskedKind);
            Assert.Equal("Clan Name", _dialog.AskedTitle);
            Assert.Equal("Paeoniads", _dialog.AskedStart);
            _dialog.Answer!("Thyreans");

            Assert.Equal("Thyreans", stage.ClanName);
            Assert.Equal("Clan Name: Thyreans", source.WhatHappened!());
            Assert.Equal(
                "Space on the name opens a dialog to type a new one. Enter continues, Escape goes back.",
                Declared(ClanStage).AttachHint);
        }
    }
}
