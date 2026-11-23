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
            Assert.Equal("Board game seat", SceneObjectWords.DescribeChair("Chair", boardGameSeat: true, occupied: false, reserved: false));
        }

        [Fact]
        public void OtherSeatsKeepTheGamesWord_WithChairAsTheFallback()
        {
            Assert.Equal("Sofa", SceneObjectWords.DescribeChair("Sofa", boardGameSeat: false, occupied: false, reserved: false));
            Assert.Equal("Chair", SceneObjectWords.DescribeChair(null, boardGameSeat: false, occupied: false, reserved: false));
            Assert.Equal("Chair", SceneObjectWords.DescribeChair("  ", boardGameSeat: false, occupied: false, reserved: false));
        }

        [Fact]
        public void AnOccupiedSeatSaysSo_AndOccupiedOutranksReserved()
        {
            Assert.Equal("Chair, occupied", SceneObjectWords.DescribeChair("Chair", boardGameSeat: false, occupied: true, reserved: false));
            Assert.Equal("Board game seat, occupied", SceneObjectWords.DescribeChair("Chair", boardGameSeat: true, occupied: true, reserved: true));
        }

        [Fact]
        public void ASeatSomeoneIsWalkingToIsReserved()
        {
            Assert.Equal("Chair, reserved", SceneObjectWords.DescribeChair("Chair", boardGameSeat: false, occupied: false, reserved: true));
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
    }
}
