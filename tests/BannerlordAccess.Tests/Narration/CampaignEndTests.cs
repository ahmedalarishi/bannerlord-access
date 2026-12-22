using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The end of a campaign (round 160), which said nothing before: what ended it, and its
    /// statistics. The screen runs over the fake that carries the names of the game's view models.
    /// </summary>
    public class CampaignEndTests : ScreenBuilderTests
    {
        private readonly FakeCampaignEnd _end = new FakeCampaignEnd();

        private static ScreenDescriptor Declared()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(CampaignEndTypes.GameOver + "GameOverVM")!;
        }

        private ScreenInPlay Play() => new ScreenInPlay(Declared(), _end, Log);

        /// <summary>
        /// The screen opens with what ended the campaign, in the game's words, and the title of
        /// what it shows. Then its keys. Where Escape leads is the text of the screen's button, and
        /// the last row is that button: the game takes the player on to the map only after a victory.
        /// </summary>
        [Theory]
        [InlineData("You have retired.", "Main Menu", "You have retired. Statistics. ")]
        [InlineData("Your clan is no more!", "Main Menu", "Your clan is no more! Statistics. ")]
        [InlineData("You have conquered Calradia!", "Return To The Map", "You have conquered Calradia! Statistics. ")]
        public void ItOpensWithWhatEndedTheCampaign_AndSaysWhereEscapeAndTheButtonLead(string title, string close, string begins)
        {
            _end.TitleText = title;
            _end.CloseText = close;
            ScreenInPlay play = Play();

            Assert.Equal(
                new[] { $"{begins}Up and down browse; Left and Right on the first row change the category. Escape leaves: {close}." },
                play.Opening);
            Assert.Equal(new[] { $"{close}, 4 of 4" }, play.SaidAt(Key.End));
        }

        /// <summary>The categories are one row, then the numbers of the chosen one, then the button.</summary>
        [Fact]
        public void TheCategoriesAreOneRow_ThenComeTheNumbersOfTheChosenOne_AndTheButton()
        {
            ListSource source = Declared().CustomListSource!(_end, Log)!;

            Assert.Equal(
                new[]
                {
                    "Statistics, selector, General, 1 of 5",
                    "Campaign play time (Campaign Time): 2 years 1 season 5 days",
                    "Influence Earned: 1650",
                    "Main Menu",
                },
                Rows(source));
        }

        /// <summary>
        /// Right chooses the next category, as a click on its picture does, and says it. The rows
        /// below are its numbers then. Where the game sets several beside each other with a slash,
        /// they are said as a list.
        /// </summary>
        [Fact]
        public void RightChoosesTheNextCategory_AndItsNumbersFollow()
        {
            ScreenInPlay play = Play();

            Assert.Equal(new[] { "Statistics, selector, General, 1 of 5, 1 of 4" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Battles, 2 of 5" }, play.SaidAt(Key.Right));
            Assert.Equal(new[] { "Battles(W, L, ALL): 12, 3, 15, 2 of 4" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Biggest Battle Won as the Leader: 240, 3 of 4" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { false, true, false, false, false }, _end.Categories.Select(category => category.IsSelected));
        }

        /// <summary>The other categories, each by its own numbers.</summary>
        [Theory]
        [InlineData(2, "Total Denars Earned: 125000", "Tribute Collected: 3000")]
        [InlineData(3, "Weapons Crafted: 4", "Most Expensive Weapon Crafted (Name, Value): Tribesman Sword, 12000")]
        [InlineData(4, "Number of Hired Companions: 3", "Companion with the Most Kills: Alympia, 7")]
        public void EveryCategoryHasItsOwnNumbers(int category, string first, string second)
        {
            _end.Categories[category].ExecuteSelectCategory();

            Assert.Equal(new[] { first, second }, Rows(Declared().CustomListSource!(_end, Log)!).Skip(1).Take(2));
        }

        /// <summary>A number is to be heard: Space and Enter say that there is nothing to do.</summary>
        [Fact]
        public void ANumberHasNoAction()
        {
            ScreenInPlay play = Play();
            play.SaidAt(Key.Down);
            play.SaidAt(Key.Down);

            Assert.Equal(new[] { "No action here." }, play.SaidAt(Key.Space));
            Assert.Equal(new[] { "No action here." }, play.SaidAtEnter());
            Assert.Equal(0, _end.Closed);
        }

        /// <summary>The last row is the screen's one button, by its own text, and both Space and Enter press it. The game reads no Enter here.</summary>
        [Fact]
        public void TheLastRowIsTheButton_AndSpaceAndEnterPressIt()
        {
            ScreenInPlay play = Play();

            Assert.Equal(new[] { "Main Menu, 4 of 4" }, play.SaidAt(Key.End));
            Assert.Empty(play.SaidAt(Key.Space));
            Assert.Equal(1, _end.Closed);
            Assert.Empty(play.SaidAtEnter());
            Assert.Equal(2, _end.Closed);
        }
    }
}
