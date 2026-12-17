using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The edge of a scene's area in words (round 149): the seconds the game still gives the
    /// player outside, and the way back. East is the first number of a way, north the second,
    /// as on the game's ground.
    /// </summary>
    public class AreaEdgeWordsTests
    {
        private static string? FacingNorth(float east, float north) =>
            AreaEdgeWords.WayBack(AreaEdge.Outside(east, north, headingX: 0f, headingY: 1f));

        [Theory]
        [InlineData(0f, -3f, "Back: behind you, 3 meters")]
        [InlineData(-2f, -2.2f, "Back: behind you to the left, 3 meters")]
        [InlineData(2f, -2.2f, "Back: behind you to the right, 3 meters")]
        [InlineData(4f, 0f, "Back: right, 4 meters")]
        [InlineData(-4f, 0f, "Back: left, 4 meters")]
        [InlineData(1f, 5f, "Back: slightly right, 5 meters")]
        [InlineData(0f, 12f, "Back: straight ahead, 12 meters")]
        public void The_way_back_is_a_direction_in_words_and_how_far(float east, float north, string expected)
        {
            Assert.Equal(expected, FacingNorth(east, north));
        }

        [Fact]
        public void It_counts_from_where_the_player_heads()
        {
            Assert.Equal("Back: left, 5 meters", AreaEdgeWords.WayBack(AreaEdge.Outside(0f, 5f, headingX: 1f, headingY: 0f)));
        }

        /// <summary>One step over it the edge is a hand's breadth away.</summary>
        [Fact]
        public void Right_at_the_edge_it_is_one_meter()
        {
            Assert.Equal("Back: behind you, 1 meter", FacingNorth(0f, -0.04f));
        }

        [Fact]
        public void There_is_no_way_back_from_inside_nor_for_nobody_nor_from_the_very_edge()
        {
            Assert.Null(AreaEdgeWords.WayBack(AreaEdge.Inside));
            Assert.Null(AreaEdgeWords.WayBack(null));
            Assert.Null(FacingNorth(0f, 0f));
        }

        [Theory]
        [InlineData(10, "10 seconds")]
        [InlineData(1, "1 second")]
        public void The_seconds_are_read_with_their_word(int left, string expected)
        {
            Assert.Equal(expected, AreaEdgeWords.Countdown(left).Text);
        }

        [Theory]
        [InlineData(10, true)]
        [InlineData(6, true)]
        [InlineData(5, false)]
        [InlineData(1, false)]
        public void Of_their_changes_the_last_five_are_said(int left, bool onlyWithTheWhole)
        {
            Assert.Equal(onlyWithTheWhole, AreaEdgeWords.Countdown(left).OnlyWithTheWhole);
        }

        [Fact]
        public void A_change_is_said_by_the_number_alone()
        {
            Assert.Equal("5", AreaEdgeWords.Countdown(5).AsAChange);
        }

        /// <summary>At none the game takes the player out of the scene.</summary>
        [Fact]
        public void No_seconds_are_no_line()
        {
            Assert.Null(AreaEdgeWords.Countdown(0).Text);
        }
    }
}
