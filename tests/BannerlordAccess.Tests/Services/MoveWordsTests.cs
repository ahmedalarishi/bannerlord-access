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
            Assert.Equal("Nothing moved.", MoveWords.Did("Moved", 0, "Grain", to: "the discard pile"));
        }

        /// <summary>Where a thing goes is said only where that matters.</summary>
        [Fact]
        public void WhereItWent_IsNamedBehindIt()
        {
            Assert.Equal("Moved 5 Grain to the discard pile.", MoveWords.Did("Moved", 5, "Grain", to: "the discard pile"));
        }

        /// <summary>
        /// A key that moves everything: where nothing is left that could go, no number is needed,
        /// and where something is, both are said.
        /// </summary>
        [Theory]
        [InlineData(15, 0, "All troops given.")]
        [InlineData(1, 0, "All troops given.")]
        [InlineData(15, 3, "15 troops given, 3 left.")]
        [InlineData(1, 1, "One troop given, 1 left.")]
        public void EverythingMoved_OrHowMuchOfIt(int count, int left, string expected)
        {
            Assert.Equal(expected, MoveWords.Many("troop", "given", count, left));
        }

        /// <summary>Volunteers who need more relation stay without being able to come: neither "all" nor "left" would be right.</summary>
        [Theory]
        [InlineData(5, "5 volunteers chosen.")]
        [InlineData(1, "One volunteer chosen.")]
        public void WhereWhatStaysTellsNothing_TheNumberIsSaidAlone(int count, string expected)
        {
            Assert.Equal(expected, MoveWords.Many("volunteer", "chosen", count, left: null));
        }

        [Fact]
        public void WhatIsWorthKnowingNext_ComesBehind_ButNotWhereNothingWent()
        {
            Assert.Equal("All troops given. Yours: 1.", MoveWords.Many("troop", "given", 15, 0, "Yours: 1."));
            Assert.Equal("Nothing moved.", MoveWords.Many("troop", "given", 0, 3, "Yours: 4."));
            Assert.Equal("Nothing moved.", MoveWords.Many("troop", "given", 0, 0, "Yours: 1."));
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
