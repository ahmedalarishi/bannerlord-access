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
        private static readonly TroopNumbers Numbers = new TroopNumbers("Troops", "Prisoners");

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
            Assert.Equal(expected, Numbers.InWords("Troops", cell));
            Assert.Equal(expected, Numbers.InWords("Infantry", cell));
        }

        /// <summary>Behind "Troops", "Prisoners" and "Ships" the tooltip sets the number in parentheses.</summary>
        [Theory]
        [InlineData("Troops", "(45+3w)", "45, 3 wounded")]
        [InlineData("Prisoners", " (45+3w)", "45, 3 wounded")]
        [InlineData("Ships", "(3)", "3")]
        public void ANumberInParentheses_LosesThem(string label, string cell, string expected)
        {
            Assert.Equal(expected, Numbers.InWords(label, cell));
        }

        /// <summary>
        /// A party that is in sight and not counted has question marks for its number, one to four of
        /// them by its size, prisoners as well as troops (PartyBaseHelper.GetPartySizeText, read from
        /// the game's code, v1.5.7). A sighted player learns the size from them, and so it is said.
        /// </summary>
        [Theory]
        [InlineData("Troops", "(?)", "unknown, up to 10")]
        [InlineData("Troops", "(??)", "unknown, up to 100")]
        [InlineData("Troops", "(???)", "unknown, up to 1000")]
        [InlineData("Troops", "(????)", "unknown, more than 1000")]
        [InlineData("Prisoners", " (??)", "unknown, up to 100")]
        [InlineData("Troops", "??", "unknown, up to 100")]
        [InlineData("Troops", "(?????)", "unknown")] // no size the game has
        public void TheMarksInPlaceOfAPartysNumber_TellItsSize(string label, string cell, string expected)
        {
            Assert.Equal(expected, Numbers.InWords(label, cell));
        }

        /// <summary>
        /// One mark behind "Ships" is any number of them, and a town's "Parties: ???" says that they
        /// are withheld (TooltipRefresherCollection, read from the game's code, v1.5.7).
        /// </summary>
        [Theory]
        [InlineData("Ships", "(?)")]
        [InlineData("Ships", " (?)")]
        [InlineData("Parties", "???")]
        [InlineData("", "?")]
        [InlineData("", "(??)")]
        public void MarksBehindAnythingElse_AreNoSize(string label, string cell)
        {
            Assert.Equal("unknown", Numbers.InWords(label, cell));
        }

        /// <summary>The two words in front of a party's number are the game's, in its language. None of them is known here.</summary>
        [Fact]
        public void TheWordsInFrontOfASize_AreHandedOver()
        {
            var numbers = new TroopNumbers("Truppen", "Gefangene");

            Assert.Equal("unknown, up to 100", numbers.InWords("Truppen", "(??)"));
            Assert.Equal("unknown, up to 10", numbers.InWords("Gefangene", "(?)"));
            Assert.Equal("unknown", numbers.InWords("Troops", "(??)"));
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
            Assert.Equal(expected, Numbers.InWords(string.Empty, cell));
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
            Assert.Equal(cell, Numbers.InWords("Troops", cell));
        }
    }
}
