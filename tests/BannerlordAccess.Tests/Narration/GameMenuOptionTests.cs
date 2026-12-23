using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// What an option of the game's menu shows beside its words (round 164). The mouse shows a
    /// tooltip over it, also where it can be chosen, and the pictures of the quests stand at its
    /// end (GameMenuItem.xml). The game gives an option its quests by their flag alone, without a
    /// title (GameMenuItemVM.InitializeWith, read from the game's code, v1.5.7).
    /// </summary>
    public class GameMenuOptionTests : ScreenBuilderTests
    {
        private const string Screen = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM";

        /// <summary>What the game writes over "Send troops" in a forest (str_simulation_tooltip.ForestBattle, v1.5.7).</summary>
        private const string ForestBattle =
            "Forest Battle\n\n• Infantry gain minor bonus.\n• Archers suffer medium penalty.\n• Cavalry suffer large penalty.";

        /// <summary>What it writes over "Devastate" in a town of the player's own culture (SiegeAftermathCampaignBehavior, v1.5.7).</summary>
        private const string OfYourCulture =
            "You cannot devastate a settlement that has your faction culture.\n • Prosperity Lost: 850\n • Loyalty in Vostrum : -30";

        private readonly FakeGameMenuVM _menu = new FakeGameMenuVM { ContextText = "You have encountered a band of looters." };

        private FakeGameMenuItemVM Add(string text, string? hint = null, bool enabled = true, params int[] quests)
        {
            var option = new FakeGameMenuItemVM(text) { IsEnabled = enabled };
            option.ItemHint.HintText = hint;
            foreach (int flag in quests)
            {
                option.Quests.Add(new FakeQuestMarker(flag, string.Empty));
            }

            _menu.ItemList.Add(option);
            return option;
        }

        private ScreenInPlay Open()
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame);
            return new ScreenInPlay(registry.Find(Screen)!, _menu, Log);
        }

        // ---- what the mouse shows over an option ----

        [Fact]
        public void Period_OnAnOptionThatCanBeChosen_ReadsWhatTheMouseShows_ASentenceForEachLine()
        {
            Add("Send troops.", ForestBattle);
            ScreenInPlay play = Open();
            play.SaidAt(Key.Down);

            Assert.Equal(
                new[] { "Forest Battle. Infantry gain minor bonus. Archers suffer medium penalty. Cavalry suffer large penalty." },
                play.SaidAt(Key.Period));
        }

        /// <summary>The game writes an option's tooltip anew in every frame.</summary>
        [Fact]
        public void Period_ReadsTheTooltipAsItIsNow()
        {
            FakeGameMenuItemVM option = Add("Abandon the army.", "You will lose 12 influence if you abandon the army.");
            ScreenInPlay play = Open();
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "You will lose 12 influence if you abandon the army." }, play.SaidAt(Key.Period));

            option.ItemHint.HintText = "You will lose 15 influence if you abandon the army.";
            Assert.Equal(new[] { "You will lose 15 influence if you abandon the army." }, play.SaidAt(Key.Period));
        }

        [Fact]
        public void Period_OnAnOptionWithoutATooltip_SaysThatThereIsNothing()
        {
            Add("Leave");
            ScreenInPlay play = Open();
            play.SaidAt(Key.Down);

            Assert.Equal(new[] { ListNavigator.NoDetails }, play.SaidAt(Key.Period));
        }

        /// <summary>The reason on the row is the same tooltip: the game's list in it has its signs for the eye alone.</summary>
        [Fact]
        public void AnOptionThatCannotBeChosen_SaysTheGamesReason_AndPeriodReadsItAgain()
        {
            Add("Devastate", OfYourCulture, enabled: false);
            ScreenInPlay play = Open();

            const string Reason =
                "You cannot devastate a settlement that has your faction culture. Prosperity Lost: 850. Loyalty in Vostrum: -30";
            Assert.Equal(new[] { $"Devastate, disabled: {Reason}, 1 of 1" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { Reason }, play.SaidAt(Key.Period));
        }

        /// <summary>On the menu's own text no option is chosen, and captivity's wait has none: the key is the map's there (round 152).</summary>
        [Fact]
        public void Period_OnTheMenusText_IsNoKeyOfTheMenus()
        {
            Add("Send troops.", ForestBattle);

            Assert.Empty(Open().SaidAt(Key.Period));
        }

        /// <summary>Such an option has one thing to do, which Space does. Ctrl plus Space said nothing in any menu.</summary>
        [Fact]
        public void CtrlSpace_OnAnOption_SaysThatThereIsNoSecondAction()
        {
            Add("Send troops.", ForestBattle);
            ScreenInPlay play = Open();
            play.SaidAt(Key.Down);

            Assert.Equal(new[] { ListNavigator.NoSecondAction }, play.SaidAt(Key.Space, Key.LeftControl));
        }

        // ---- the pictures of the quests at its end ----

        [Theory]
        [InlineData("Enter smithy, your quest here, 1 of 1", 2)]
        [InlineData("Enter smithy, your quest here, 1 of 1", 4)]
        [InlineData("Enter smithy, quest available, 1 of 1", 1)]
        [InlineData("Enter smithy, part of your quest, 1 of 1", 8)]
        [InlineData("Enter smithy, part of your quest, 1 of 1", 16)]
        [InlineData("Enter smithy, quest available, your quest here, part of your quest, 1 of 1", 1, 2, 4, 8, 16)]
        [InlineData("Enter smithy, 1 of 1")]
        public void AnOption_SaysThePicturesOfItsQuests(string line, params int[] quests)
        {
            Add("Enter smithy", quests: quests);

            Assert.Equal(new[] { line }, Open().SaidAt(Key.Down));
        }

        [Fact]
        public void ThePictures_StandBeforeTheReasonOfAnOptionThatCannotBeChosen()
        {
            Add("Talk to the garrison commander", "There is no one in the garrison.", enabled: false, 2);

            Assert.Equal(
                new[] { "Talk to the garrison commander, your quest here, disabled: There is no one in the garrison, 1 of 1" },
                Open().SaidAt(Key.Down));
        }
    }
}
