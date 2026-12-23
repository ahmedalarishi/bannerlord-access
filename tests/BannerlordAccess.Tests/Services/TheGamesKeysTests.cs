using System;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// A key of the game's as the player hears it (round 156, stage three of
    /// docs/INPUT-SYSTEM.md): the key the game binds now, said as the game's own options say it,
    /// so that what the mod says follows a key the player moved.
    /// </summary>
    public class TheGamesKeysTests
    {
        /// <summary>A key the mod has no name for, such as the game's Backslash.</summary>
        private static readonly Key Unnamed = Enumerable.Range(1, 200).Select(code => (Key)code).First(key => !Enum.IsDefined(typeof(Key), key));

        private readonly FakeGameKeyBindings _game = new FakeGameKeyBindings();

        [Fact]
        public void AKey_IsSaidAsTheGamesOptionsSayIt()
        {
            _game.KeyTexts[Key.LeftShift] = "Left Shift";

            Assert.Equal("Left Shift", TheGamesKeys.Said(_game, Key.LeftShift));
        }

        [Fact]
        public void ASignAlone_IsSaidByTheModsWordForIt()
        {
            _game.KeyTexts[Unnamed] = "\\";

            Assert.Equal("backslash", TheGamesKeys.Said(_game, Unnamed));
        }

        /// <summary>
        /// A sign beside the game's word for the numpad is said by its name too (round 164): NVDA
        /// keeps the minus quiet at its default level, and "Numpad -" was heard as "Numpad". The
        /// word is the one of the mod's own rows. The game's languages have the sign behind the
        /// word or before it, and the German one has an empty character after its minus.
        /// </summary>
        [Theory]
        [InlineData("Numpad -", "Numpad minus")]
        [InlineData("Numpad .", "Numpad period")]
        [InlineData("Numpad *", "Numpad star")]
        [InlineData("Ziffernblock -\u200B", "Ziffernblock minus")]
        [InlineData("- (clavier num.)", "minus (clavier num.)")]
        [InlineData("数字键 /", "数字键 slash")]
        [InlineData("-", "minus")]
        [InlineData("_", "underscore")]
        [InlineData("Page Up", "Page Up")]
        [InlineData("7 (clavier num.)", "7 (clavier num.)")]
        public void ASignByItself_IsSaidByItsName_AlsoBesideAWord(string gamesText, string said)
        {
            _game.KeyTexts[Key.NumpadMinus] = gamesText;

            Assert.Equal(said, TheGamesKeys.Said(_game, Key.NumpadMinus));
        }

        [Fact]
        public void WhereTheGamesTextsHaveNone_TheModsNameStands_AndNoneWhereNeitherHasOne()
        {
            Assert.Equal("Backspace", TheGamesKeys.Said(_game, Key.BackSpace));
            Assert.Equal("Space", TheGamesKeys.Said(null, Key.Space));
            Assert.Null(TheGamesKeys.Said(_game, Unnamed));
        }

        /// <summary>Where neither the game's texts nor the mod has a word for the key bound, its number is said, as on the Controls tab.</summary>
        [Fact]
        public void AKeyBoundThatNeitherNames_IsSaidByItsNumber()
        {
            _game.Keys[GameKeyId.ViewOrders] = Unnamed;

            Assert.Equal("key " + (int)Unnamed, TheGamesKeys.SaidNow(_game, GameKeyId.ViewOrders));
            Assert.Equal("key " + (int)Unnamed, OrderPanelWords.KeyNow(_game, Unnamed, 0));
        }

        [Fact]
        public void TheKeyTheGameBindsNow_IsSaid()
        {
            _game.Keys[GameKeyId.ViewOrders] = Key.V;
            _game.KeyTexts[Key.V] = "V";

            Assert.Equal("V", TheGamesKeys.SaidNow(_game, GameKeyId.ViewOrders));
        }

        [Fact]
        public void AKeyTheGameBindsToNothing_HasNoWord()
        {
            _game.Keys[GameKeyId.ViewOrders] = null;

            Assert.Null(TheGamesKeys.SaidNow(_game, GameKeyId.ViewOrders));
        }

        [Fact]
        public void WhereTheGameCannotBeRead_TheKeyItStartsWithIsSaid()
        {
            Assert.Equal("Backspace", TheGamesKeys.SaidNow(_game, GameKeyId.ViewOrders));
            Assert.Equal(Key.BackSpace, TheGamesKeys.Bound(_game, GameKeyId.ViewOrders));
            Assert.Equal(Key.BackSpace, TheGamesKeys.Bound(null, GameKeyId.ViewOrders));
        }
    }
}
