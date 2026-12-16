using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Input
{
    /// <summary>
    /// What the mod takes for typing in the encyclopedia's search, where the game's own box
    /// cannot take it (round 146): which key is which character, and Backspace.
    /// </summary>
    public class SearchTypingTests
    {
        [Fact]
        public void The_letters_the_digits_and_three_signs_are_typed_and_no_other_key_is()
        {
            var expected = new Dictionary<Key, char> { [Key.Space] = ' ', [Key.Apostrophe] = '\'', [Key.Minus] = '-' };
            for (char letter = 'a'; letter <= 'z'; letter++)
            {
                expected[(Key)Enum.Parse(typeof(Key), letter.ToString().ToUpperInvariant())] = letter;
            }

            for (char digit = '0'; digit <= '9'; digit++)
            {
                expected[(Key)Enum.Parse(typeof(Key), "D" + digit)] = digit;
            }

            foreach (Key key in Enum.GetValues(typeof(Key)).Cast<Key>())
            {
                var input = new FakeInputSource();
                input.Press(key);
                bool typed = new SearchTyping(input).TryGetCharacter(out char character);

                Assert.Equal(expected.ContainsKey(key), typed);
                Assert.Equal(expected.TryGetValue(key, out char right) ? right : default, character);
            }
        }

        [Fact]
        public void Nothing_is_typed_while_no_key_goes_down()
        {
            var input = new FakeInputSource();
            input.Hold(Key.A);

            Assert.False(new SearchTyping(input).TryGetCharacter(out _));
        }

        [Fact]
        public void Backspace_is_told_as_it_goes_down()
        {
            var input = new FakeInputSource();
            var typing = new SearchTyping(input);
            Assert.False(typing.BackspaceWentDown);

            input.Press(Key.BackSpace);
            Assert.True(typing.BackspaceWentDown);

            input.Press(Key.B);
            Assert.False(typing.BackspaceWentDown);
        }
    }
}
