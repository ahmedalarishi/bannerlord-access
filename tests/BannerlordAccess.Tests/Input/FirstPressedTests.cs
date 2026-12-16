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
    }
}
