using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The key that Windows repeats (round 149): the last one that went down, for as long as it
    /// is held. At each repeat a screen reader breaks off what it says.
    /// </summary>
    public class RepeatingKeyTests
    {
        private const float Frame = 0.1f;

        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly RepeatingKey _key;

        public RepeatingKeyTests()
        {
            _key = new RepeatingKey(_input);
        }

        /// <summary>One frame: these go down in it, and those that are named stay down.</summary>
        private void NextFrame(Key[] pressed, params Key[] held)
        {
            _input.ReleaseAll();
            _input.Hold(held);
            _input.Press(pressed);
            _key.Tick(Frame);
        }

        private static Key[] None => new Key[0];

        [Fact]
        public void No_key_repeats_while_none_is_down()
        {
            NextFrame(None);

            Assert.Null(_key.HeldFor);
        }

        [Fact]
        public void The_time_runs_from_the_press_until_the_key_is_up()
        {
            NextFrame(new[] { Key.H });
            Assert.Equal(0f, _key.HeldFor);

            NextFrame(None, Key.H);
            NextFrame(None, Key.H);
            Assert.Equal(2 * Frame, _key.HeldFor!.Value, 3);

            NextFrame(None);
            Assert.Null(_key.HeldFor);
        }

        [Fact]
        public void A_newer_key_takes_its_place_and_does_not_give_it_back()
        {
            NextFrame(new[] { Key.W });
            NextFrame(None, Key.W);
            NextFrame(new[] { Key.H }, Key.W);
            Assert.Equal(0f, _key.HeldFor);

            // The older one is let go: the newer one still repeats.
            NextFrame(None, Key.H);
            Assert.Equal(Frame, _key.HeldFor!.Value, 3);

            // And the other way round: the newer one is up, and the older one repeats no more.
            NextFrame(new[] { Key.D }, Key.H);
            NextFrame(None, Key.H);
            Assert.Null(_key.HeldFor);
        }

        [Fact]
        public void A_key_that_was_down_before_anybody_looked_is_no_repeat_that_is_known_of()
        {
            NextFrame(None, Key.H);

            Assert.Null(_key.HeldFor);
        }
    }
}
