using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>What a press moved, in one short sentence (round 147, the owner's choice).</summary>
    public class MoveWordsTests
    {
        [Theory]
        [InlineData(1, "Moved one Imperial Archer.")]
        [InlineData(5, "Moved 5 Imperial Archer.")]
        public void WhatWasDone_HowMany_AndOfWhat(int count, string expected)
        {
            Assert.Equal(expected, MoveWords.Did("Moved", count, "Imperial Archer"));
        }

        /// <summary>A hero, or a thing there is only one of, has no number.</summary>
        [Fact]
        public void WhatThereIsOnlyOneOf_GoesByItsName()
        {
            Assert.Equal("Moved Gudra.", MoveWords.Did("Moved", 1, "Gudra", onlyOne: true));
        }

        [Fact]
        public void WhereNothingWent_NothingIsClaimed()
        {
            Assert.Equal("Nothing moved.", MoveWords.Did("Moved", 0, "Imperial Archer"));
            Assert.Equal("Nothing moved.", MoveWords.Did("Offered", 0, "Sumpter Horse", onlyOne: true));
        }

        [Theory]
        [InlineData(1, "Imperial Archer", "Upgraded one to Imperial Archer.")]
        [InlineData(5, "Imperial Archer", "Upgraded 5 to Imperial Archer.")]
        [InlineData(1, null, "Upgraded one.")]
        [InlineData(5, null, "Upgraded 5.")]
        public void AnUpgrade_SaysHowMany_AndToWhatWhereThatWasChosen(int count, string? to, string expected)
        {
            Assert.Equal(expected, MoveWords.Upgraded(count, to));
        }
    }
}
