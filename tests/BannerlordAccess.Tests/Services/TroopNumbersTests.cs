using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Round 158: how many troops a party has, as the game's tooltips on the map write it, in
    /// words. The forms are the game's own (PartyBaseHelper.GetPartySizeText,
    /// CampaignUIHelper.GetPartyNameplateText and TooltipRefresherCollection, read from its code,
    /// v1.5.7), and the letters for the wounded are those of its English, Polish, Russian and
    /// Japanese.
    /// </summary>
    public class TroopNumbersTests
    {
        [Theory]
        [InlineData("45", "45")]
        [InlineData("45+3w", "45, 3 wounded")]
        [InlineData("320 + 12w", "320, 12 wounded")]
        [InlineData("10.2k + 12w", "10.2k, 12 wounded")]
        [InlineData("45+3 r.", "45, 3 wounded")]
        [InlineData("45+3 \u0440\u0430\u043D\u0435\u043D\u044B\u0445", "45, 3 wounded")]
        [InlineData("45+3\u8CA0\u50B7", "45, 3 wounded")]
        [InlineData("0+3w", "0, 3 wounded")]
        public void TheWounded_AreSaidAsWhatTheyAre(string cell, string expected)
        {
            Assert.Equal(expected, TroopNumbers.InWords(cell));
        }

        /// <summary>Behind "Troops", "Prisoners" and "Ships" the tooltip sets the number in parentheses.</summary>
        [Theory]
        [InlineData("(45+3w)", "45, 3 wounded")]
        [InlineData(" (45+3w)", "45, 3 wounded")]
        [InlineData("(3)", "3")]
        [InlineData("(?)", "unknown")]
        [InlineData("(???)", "unknown")]
        public void ANumberInParentheses_LosesThem(string cell, string expected)
        {
            Assert.Equal(expected, TroopNumbers.InWords(cell));
        }

        /// <summary>A side of a battle: the word and the number are one text, and a party whose number the game withholds adds a question mark.</summary>
        [Theory]
        [InlineData("Troops (420+12w)", "Troops 420, 12 wounded")]
        [InlineData("Troops (420)", "Troops 420")]
        [InlineData("Troops (?)", "Troops unknown")]
        [InlineData("Troops (420) + ?", "Troops 420, plus unknown")]
        [InlineData("Troops (420+12w) + ?", "Troops 420, 12 wounded, plus unknown")]
        public void ANumberBehindItsWord_IsSaidWithIt(string cell, string expected)
        {
            Assert.Equal(expected, TroopNumbers.InWords(cell));
        }

        /// <summary>A town's stocks with their change a day, a party's name and a sentence are no number of troops.</summary>
        [Theory]
        [InlineData("3500 (+1.25)")]
        [InlineData("120 (-3)")]
        [InlineData("120 (0)")]
        [InlineData("54.5 (0)")]
        [InlineData("Derthert's Party")]
        [InlineData("Level 3 (2)")]
        [InlineData("Is anyone there?")]
        [InlineData("4.3")]
        [InlineData("+3")]
        [InlineData("(+3)")]
        [InlineData("Loyalty (-1.5)")]
        [InlineData("")]
        public void AnythingElse_StaysAsItIs(string cell)
        {
            Assert.Equal(cell, TroopNumbers.InWords(cell));
        }
    }
}
