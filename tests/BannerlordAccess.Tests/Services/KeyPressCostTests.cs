using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// When the log gets a line for a slow key press (round 115): over the limit, with a key,
    /// and for a key and a place only the first time and when it is slower than ever.
    /// <see cref="KeyPressCost"/> says why.
    /// </summary>
    public class KeyPressCostTests
    {
        [Fact]
        public void A_key_press_that_took_more_than_eight_milliseconds_is_one_line()
        {
            var cost = new KeyPressCost();

            Assert.Equal("Slow key press: Down on the inventory took 12.5 ms.", cost.Note(new[] { "Down" }, "on the inventory", 12.5));
        }

        [Fact]
        public void What_the_press_spent_on_output_stands_behind_its_total()
        {
            Assert.Equal(
                "Slow key press: M in a scene took 255.3 ms. Of that: 0.1 ms writing.",
                new KeyPressCost().Note(new[] { "M" }, "in a scene", 255.3, "Of that: 0.1 ms writing."));
        }

        [Fact]
        public void Eight_milliseconds_or_less_is_no_line()
        {
            var cost = new KeyPressCost();

            Assert.Null(cost.Note(new[] { "Down" }, "on the inventory", 8.0));
            Assert.Null(cost.Note(new[] { "Down" }, "on the inventory", 0.3));
        }

        [Fact]
        public void A_slow_frame_without_a_key_press_is_no_line()
        {
            Assert.Null(new KeyPressCost().Note(new string[0], "on the inventory", 40));
        }

        [Fact]
        public void The_same_key_in_the_same_place_is_written_again_only_when_it_is_slower_than_ever()
        {
            var cost = new KeyPressCost();
            cost.Note(new[] { "Down" }, "on the inventory", 12.5);

            Assert.Null(cost.Note(new[] { "Down" }, "on the inventory", 11));
            Assert.Null(cost.Note(new[] { "Down" }, "on the inventory", 12.5));
            Assert.Equal("Slow key press: Down on the inventory took 30.0 ms.", cost.Note(new[] { "Down" }, "on the inventory", 30));
        }

        [Fact]
        public void Another_key_or_another_place_is_its_own_line()
        {
            var cost = new KeyPressCost();
            cost.Note(new[] { "Down" }, "on the inventory", 12.5);

            Assert.NotNull(cost.Note(new[] { "Up" }, "on the inventory", 9));
            Assert.NotNull(cost.Note(new[] { "Down" }, "in a scene", 9));
        }

        [Fact]
        public void Keys_pressed_together_are_named_together()
        {
            Assert.Equal(
                "Slow key press: LeftControl plus M in a scene took 9.0 ms.",
                new KeyPressCost().Note(new[] { "LeftControl", "M" }, "in a scene", 9));
        }
    }
}
