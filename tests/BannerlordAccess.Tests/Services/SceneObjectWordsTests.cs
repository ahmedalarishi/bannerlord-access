using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// How sittable objects are named as navigation targets (round 77): the game's own
    /// word for the seat, the board game's player seat called out by what it is for,
    /// and occupancy the sighted player would see.
    /// </summary>
    public class SceneObjectWordsTests
    {
        [Fact]
        public void TheBoardGameSeatIsNamedForWhatItIsFor()
        {
            Assert.Equal("Board game seat", SceneObjectWords.DescribeChair("Chair", boardGameSeat: true, occupied: false));
        }

        [Fact]
        public void OtherSeatsKeepTheGamesWord_WithChairAsTheFallback()
        {
            Assert.Equal("Sofa", SceneObjectWords.DescribeChair("Sofa", boardGameSeat: false, occupied: false));
            Assert.Equal("Chair", SceneObjectWords.DescribeChair(null, boardGameSeat: false, occupied: false));
            Assert.Equal("Chair", SceneObjectWords.DescribeChair("  ", boardGameSeat: false, occupied: false));
        }

        [Fact]
        public void AnOccupiedSeatSaysSo()
        {
            Assert.Equal("Chair, occupied", SceneObjectWords.DescribeChair("Chair", boardGameSeat: false, occupied: true));
            Assert.Equal("Board game seat, occupied", SceneObjectWords.DescribeChair("Chair", boardGameSeat: true, occupied: true));
        }
    }
}
