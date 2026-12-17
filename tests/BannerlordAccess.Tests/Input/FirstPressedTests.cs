using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// The list in which a key table declares what its actions do (round 146): of those that
    /// were pressed in one frame, the first in the list's order acts, and only that one.
    /// </summary>
    public class FirstPressedTests
    {
        private readonly FakeInputSource _input = new FakeInputSource();
        private readonly List<string> _acted = new List<string>();

        private static KeyAction An(string id, params KeyChord[] keys) =>
            new KeyAction(KeyPlace.Scene, id, "a sample", "A sample.", KeyOwner.Mod, KeyReads.WentDown, keys);

        private KeyReader Reader(params KeyAction[] actions) => new KeyReader(_input, new KeyBindings(actions));

        [Fact]
        public void The_first_of_the_list_that_was_pressed_acts_and_no_other_does()
        {
            KeyAction first = An("First", Key.M);
            KeyAction second = An("Second", Key.N);
            var list = new FirstPressed(Reader(first, second))
            {
                { first, () => _acted.Add("first") },
                { second, () => _acted.Add("second") },
            };

            _input.Press(Key.N, Key.M);
            Assert.True(list.Act());
            Assert.Equal(new[] { "first" }, _acted);

            _input.Press(Key.N);
            Assert.True(list.Act());
            Assert.Equal(new[] { "first", "second" }, _acted);
        }

        [Fact]
        public void Where_none_was_pressed_nothing_acts_and_the_list_says_so()
        {
            KeyAction action = An("One", Key.M);
            var list = new FirstPressed(Reader(action)) { { action, () => _acted.Add("one") } };

            Assert.False(list.Act());

            _input.Press(Key.N);
            Assert.False(list.Act());

            // Held from the frame before, it was not pressed in this one.
            _input.Press();
            _input.Hold(Key.M);
            Assert.False(list.Act());
            Assert.Empty(_acted);
        }

        [Fact]
        public void An_action_whose_keys_count_is_told_which_of_them_it_was()
        {
            KeyAction answer = An("Answer", Key.D1, Key.D2, Key.D3);
            var list = new FirstPressed(Reader(answer)) { { answer, key => _acted.Add("key " + key) } };

            _input.Press(Key.D3);
            Assert.True(list.Act());
            _input.Press(Key.D1);
            Assert.True(list.Act());

            Assert.Equal(new[] { "key 2", "key 0" }, _acted);
        }

        // ---- an action that goes on while its key is held (round 149) ----

        private static KeyAction AHeld(string id, params KeyChord[] keys) =>
            new KeyAction(KeyPlace.Scene, id, "a sample", "A sample.", KeyOwner.Mod, KeyReads.WentDown | KeyReads.Held, keys);

        /// <summary>A list with one action on N that goes on, so often, and one on M that does not.</summary>
        private FirstPressed AListThatGoesOn(int timesMore = int.MaxValue)
        {
            KeyAction goesOn = AHeld("GoesOn", Key.N);
            KeyAction once = AHeld("Once", Key.M);
            return new FirstPressed(Reader(goesOn, once), wentOn => _acted.Add(wentOn ? "let go after it went on" : "let go"))
            {
                {
                    goesOn,
                    () => _acted.Add("press"),
                    () =>
                    {
                        _acted.Add("on");
                        return --timesMore >= 0;
                    }
                },
                { once, () => _acted.Add("once") },
            };
        }

        /// <summary>The key is down already, for so many frames of such a length. What was done.</summary>
        private string Held(FirstPressed list, int frames, float seconds)
        {
            _acted.Clear();
            _input.Press();
            for (int frame = 0; frame < frames; frame++)
            {
                list.Act(seconds);
            }

            return string.Join(", ", _acted);
        }

        [Fact]
        public void An_action_that_goes_on_steps_again_after_half_a_second_and_then_every_tenth_of_one()
        {
            FirstPressed list = AListThatGoesOn();
            _input.Press(Key.N);
            Assert.True(list.Act(0.02f));
            Assert.Equal(new[] { "press" }, _acted);

            _input.Hold(Key.N);
            Assert.Equal("", Held(list, frames: 24, seconds: 0.02f)); // 0.48 seconds
            Assert.Equal("on", Held(list, frames: 2, seconds: 0.02f));
            Assert.Equal("on", Held(list, frames: 5, seconds: 0.02f));
            Assert.Equal("on, on", Held(list, frames: 10, seconds: 0.02f));
        }

        [Fact]
        public void A_frame_that_took_long_is_one_step_and_no_burst()
        {
            FirstPressed list = AListThatGoesOn();
            _input.Press(Key.N);
            list.Act(0.02f);
            _input.Hold(Key.N);

            Assert.Equal("on", Held(list, frames: 1, seconds: 3f));
            Assert.Equal("", Held(list, frames: 4, seconds: 0.02f));
            Assert.Equal("on", Held(list, frames: 2, seconds: 0.02f));
        }

        [Fact]
        public void Where_there_is_nothing_further_it_is_not_asked_again_until_the_next_press()
        {
            FirstPressed list = AListThatGoesOn(timesMore: 2);
            _input.Press(Key.N);
            list.Act(0.02f);
            _input.Hold(Key.N);

            Assert.Equal("on, on, on", Held(list, frames: 200, seconds: 0.02f)); // two that went on, and the one that found the end
            Assert.Equal("", Held(list, frames: 200, seconds: 0.02f));

            _input.ReleaseAll();
            Assert.Equal("let go after it went on", Held(list, frames: 3, seconds: 0.02f));
        }

        [Fact]
        public void A_key_let_go_before_it_went_on_is_told_as_that()
        {
            FirstPressed list = AListThatGoesOn(timesMore: 0);
            _input.Press(Key.N);
            list.Act(0.02f);
            Assert.Equal("let go", Held(list, frames: 3, seconds: 0.02f));

            // It was asked and there was nothing further: nothing went on either.
            _input.Press(Key.N);
            list.Act(0.02f);
            _input.Hold(Key.N);
            Assert.Equal("on", Held(list, frames: 200, seconds: 0.02f));
            _input.ReleaseAll();
            Assert.Equal("let go", Held(list, frames: 3, seconds: 0.02f));
        }

        [Fact]
        public void Another_key_of_the_list_ends_it_though_the_first_stays_down()
        {
            FirstPressed list = AListThatGoesOn();
            _input.Press(Key.N);
            list.Act(0.02f);
            _input.Hold(Key.N);
            Held(list, frames: 50, seconds: 0.02f);

            _acted.Clear();
            _input.Press(Key.M);
            Assert.True(list.Act(0.02f));
            Assert.Equal(new[] { "let go", "once" }, _acted);
            Assert.Equal("", Held(list, frames: 200, seconds: 0.02f));
        }

        [Fact]
        public void An_action_without_it_and_one_that_the_table_lets_go_of_are_one_press()
        {
            FirstPressed list = AListThatGoesOn();
            _input.Press(Key.M);
            list.Act(0.02f);
            _input.Hold(Key.M);
            Assert.Equal("", Held(list, frames: 200, seconds: 0.02f));

            _input.ReleaseAll();
            _input.Press(Key.N);
            list.Act(0.02f);
            _input.Hold(Key.N);
            list.GiveWay();
            Assert.Equal("", Held(list, frames: 200, seconds: 0.02f));
        }
    }
}
