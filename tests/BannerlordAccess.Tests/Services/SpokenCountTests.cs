using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The game's "N / M" counts read as "N of M": a screen reader says the slash.
    /// One helper for every place the game writes them — the deployment screen's
    /// troop counts (str_LEFT_over_RIGHT, round 70) and an item's amount in the
    /// interaction prompt (str_LEFT_over_RIGHT_in_paranthesis, round 92).
    /// </summary>
    public class SpokenCountTests
    {
        [Theory]
        [InlineData("17 / 17", "17 of 17")]
        [InlineData("Infantry, 12/40 troops", "Infantry, 12 of 40 troops")]
        [InlineData("Bodkin Arrows (23 / 30)", "Bodkin Arrows, 23 of 30")]
        [InlineData("Heater Shield (180 / 200)", "Heater Shield, 180 of 200")]
        [InlineData("(3 / 5)", "3 of 5")]
        public void CountsReadAsNOfM(string text, string expected)
        {
            Assert.Equal(expected, SpokenCount.Speak(text));
        }

        [Theory]
        [InlineData("Chair")]
        [InlineData("Day 3, spring")]
        [InlineData("")]
        public void TextWithoutACountIsUntouched(string text)
        {
            Assert.Equal(text, SpokenCount.Speak(text));
        }

        /// <summary>Round 158: a kind of troop that nobody in the battle is reads "0 / 0" on the deployment screen.</summary>
        [Theory]
        [InlineData("0 / 0", true)]
        [InlineData("0/0", true)]
        [InlineData("0 / 239", false)]
        [InlineData("120 / 239", false)]
        [InlineData("10 / 10", false)]
        [InlineData("Infantry", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void ACountOutOfNoneIsKnown(string? text, bool expected)
        {
            Assert.Equal(expected, SpokenCount.IsOutOfNone(text));
        }
    }
}
