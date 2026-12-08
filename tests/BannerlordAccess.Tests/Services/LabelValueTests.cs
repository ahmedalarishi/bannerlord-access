using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// A game label joined with its value (round 89). The game's own labels arrive in
    /// every shape: "Culture:" already ending in a colon (the encyclopedia doubled it
    /// as "Culture:: Khuzait", in 1.4.8 too), "Total Expenses " with a trailing space,
    /// "Level : 2" with a space before the colon, and since 1.5.7 whole sentences in
    /// the label with an empty value ("Surgeon" on the character sheet).
    /// </summary>
    public class LabelValueTests
    {
        [Theory]
        [InlineData("Culture:", "Khuzait", "Culture: Khuzait")]
        [InlineData("Culture", "Khuzait", "Culture: Khuzait")]
        [InlineData("Total Expenses ", "-188", "Total Expenses: -188")]
        [InlineData("Level :", "2", "Level: 2")]
        [InlineData("  Age: ", " 21 ", "Age: 21")]
        [InlineData("\u6587\u5316\uFF1A", "\u5E93\u585E\u7279", "\u6587\u5316: \u5E93\u585E\u7279")] // Culture: Khuzait, in Chinese
        public void JoinsALabelAndAValueWithOneColon(string label, string value, string expected)
        {
            Assert.Equal(expected, LabelValue.Join(label, value));
        }

        [Theory]
        [InlineData("Surgeon", "", "Surgeon")]
        [InlineData("Governor of Furbec:", "  ", "Governor of Furbec")]
        [InlineData("", "Khuzait", "Khuzait")]
        [InlineData(null, null, "")]
        public void AMissingHalfLeavesTheOtherAlone(string? label, string? value, string expected)
        {
            Assert.Equal(expected, LabelValue.Join(label, value));
        }

        [Theory]
        [InlineData("Level : 2", "Level: 2")]
        [InlineData("Day : 1", "Day: 1")]
        [InlineData("Day: 1", "Day: 1")]
        [InlineData("  Total Expenses :  -188 ", "Total Expenses: -188")]
        public void TidyRemovesTheSpaceBeforeAColon(string text, string expected)
        {
            Assert.Equal(expected, LabelValue.Tidy(text));
        }
    }
}
