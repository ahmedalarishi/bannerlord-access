using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// How sittable objects are named as navigation targets (rounds 77 and 78): the
    /// game's own word for the seat, the board game's player seat called out by what
    /// it is for, occupancy the sighted player would see, and a seat someone is walking
    /// to as "reserved".
    /// </summary>
    public class SceneObjectWordsTests
    {
        [Fact]
        public void TheBoardGameSeatIsNamedForWhatItIsFor()
        {
            Assert.Equal("Board game seat", SceneObjectWords.DescribeChair("Chair", boardGameSeat: true, occupiedBy: null, reserved: false));
        }

        [Fact]
        public void OtherSeatsKeepTheGamesWord_WithChairAsTheFallback()
        {
            Assert.Equal("Sofa", SceneObjectWords.DescribeChair("Sofa", boardGameSeat: false, occupiedBy: null, reserved: false));
            Assert.Equal("Chair", SceneObjectWords.DescribeChair(null, boardGameSeat: false, occupiedBy: null, reserved: false));
            Assert.Equal("Chair", SceneObjectWords.DescribeChair("  ", boardGameSeat: false, occupiedBy: null, reserved: false));
        }

        /// <summary>
        /// Round 91, the user's ask: an occupied seat names who sits there, the way the
        /// sighted player sees the occupant — and the player's own seat says "you", so
        /// among many chairs the player knows which one is theirs (round 90 had dropped
        /// the player's own seat from "occupied"; the user asked for it back).
        /// </summary>
        [Fact]
        public void AnOccupiedSeatNamesWhoSitsThere_AndYourOwnSeatSaysYou()
        {
            Assert.Equal("Chair, occupied by Townsman", SceneObjectWords.DescribeChair("Chair", boardGameSeat: false, occupiedBy: "Townsman", reserved: false));
            Assert.Equal("Board game seat, occupied by you", SceneObjectWords.DescribeChair("Chair", boardGameSeat: true, occupiedBy: SceneObjectWords.You(), reserved: false));
        }

        [Fact]
        public void AnOccupantWithoutANameStillReadsOccupied_AndOccupiedOutranksReserved()
        {
            Assert.Equal("Chair, occupied", SceneObjectWords.DescribeChair("Chair", boardGameSeat: false, occupiedBy: " ", reserved: false));
            Assert.Equal("Board game seat, occupied by Game Host", SceneObjectWords.DescribeChair("Chair", boardGameSeat: true, occupiedBy: "Game Host", reserved: true));
        }

        [Fact]
        public void ASeatSomeoneIsWalkingToIsReserved()
        {
            Assert.Equal("Chair, reserved", SceneObjectWords.DescribeChair("Chair", boardGameSeat: false, occupiedBy: null, reserved: true));
        }

        /// <summary>
        /// Round 89, from the field log: a door read just "Center". The game's door name
        /// is the location's own name (location_complex_templates.xml; Location's door
        /// name defaults to its name), shown under the prompt's "Door" line, so both
        /// halves are on screen: destination first, then what it is.
        /// </summary>
        [Theory]
        [InlineData("Center", "Door", "Center, door")]
        [InlineData("Tavern", "Door", "Tavern, door")]
        [InlineData(null, "Exit", "Exit")]
        [InlineData("Lords Hall", null, "Lords Hall")]
        [InlineData(" ", " ", null)]
        public void ADoorSaysWhereItLeads_ThenThatItIsADoor(string? destination, string? kind, string? expected)
        {
            Assert.Equal(expected, SceneObjectWords.DescribeDoor(destination, kind));
        }

        [Fact]
        public void SittingDownAndStandingUpAreSaid()
        {
            Assert.Equal("Sitting.", SceneObjectWords.Sitting);
            Assert.Equal("Standing up.", SceneObjectWords.StandingUp);
        }

        [Fact]
        public void ASeatFCannotTake_SaysWhy()
        {
            Assert.Equal("The seat is taken.", SceneObjectWords.SeatTaken);
            Assert.Equal("The seat is out of reach. Step closer.", SceneObjectWords.SeatOutOfReach);
        }
    }
}
