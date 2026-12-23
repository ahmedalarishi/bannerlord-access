using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>The word each key is said with (round 146): the manual's word, and another for every key.</summary>
    public class KeyNamesTests
    {
        [Theory]
        [InlineData(Key.BackSpace, "Backspace")]
        [InlineData(Key.SemiColon, "Semicolon")]
        [InlineData(Key.EqualsSign, "Equals")]
        [InlineData(Key.OpenBraces, "left bracket")]
        [InlineData(Key.CloseBraces, "right bracket")]
        [InlineData(Key.LeftControl, "Ctrl")]
        [InlineData(Key.RightControl, "Ctrl")]
        [InlineData(Key.LeftShift, "Shift")]
        [InlineData(Key.RightShift, "Shift")]
        [InlineData(Key.LeftAlt, "Alt")]
        [InlineData(Key.RightAlt, "Alt")]
        [InlineData(Key.D0, "0")]
        [InlineData(Key.D7, "7")]
        [InlineData(Key.Numpad0, "Numpad 0")]
        [InlineData(Key.Numpad7, "Numpad 7")]
        [InlineData(Key.NumpadEnter, "Numpad Enter")]
        [InlineData(Key.D, "D")]
        [InlineData(Key.M, "M")]
        [InlineData(Key.F10, "F10")]
        [InlineData(Key.F11, "F11")]
        [InlineData(Key.NumpadPlus, "Numpad plus")]
        [InlineData(Key.NumpadMinus, "Numpad minus")]
        [InlineData(Key.NumpadMultiply, "Numpad star")]
        [InlineData(Key.NumpadSlash, "Numpad slash")]
        [InlineData(Key.NumpadPeriod, "Numpad period")]
        [InlineData(Key.Up, "Up")]
        [InlineData(Key.PageUp, "PageUp")]
        [InlineData(Key.CapsLock, "CapsLock")]
        public void A_key_is_named_by_the_manuals_word(Key key, string name)
        {
            Assert.Equal(name, KeyNames.Of(key));
        }

        /// <summary>Words name a key by its place, and get its word: with a capital where it begins a sentence.</summary>
        [Theory]
        [InlineData("Up and down browse. {Period} reads details, {U} does it.", "Up and down browse. Period reads details, U does it.")]
        [InlineData("{OpenBraces} goes back, {CloseBraces} on. {OpenBraces} again: {OpenBraces}.", "Left bracket goes back, right bracket on. Left bracket again: left bracket.")]
        [InlineData("Ready? {CloseBraces} goes on.", "Ready? Right bracket goes on.")]
        [InlineData("Ctrl and {D7}", "Ctrl and 7")]
        [InlineData("No key: {0}, {TOTAL}, {period}, {}, { U }.", "No key: {0}, {TOTAL}, {period}, {}, { U }.")]
        [InlineData("", "")]
        public void Words_name_a_key_by_its_place(string words, string said)
        {
            Assert.Equal(said, KeyNames.In(words));
        }

        [Fact]
        public void Two_keys_share_a_name_only_as_the_left_and_the_right_of_a_modifier()
        {
            string[] shared = Enum.GetValues(typeof(Key)).Cast<Key>()
                .GroupBy(KeyNames.Of)
                .Where(name => name.Count() > 1)
                .Select(name => name.Key + ": " + string.Join(", ", name.OrderBy(key => key.ToString(), StringComparer.Ordinal)))
                .OrderBy(line => line, StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(new[] { "Alt: LeftAlt, RightAlt", "Ctrl: LeftControl, RightControl", "Shift: LeftShift, RightShift" }, shared);
        }
    }
}
