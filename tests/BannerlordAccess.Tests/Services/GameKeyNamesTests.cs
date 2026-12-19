using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The game's own name for what one of its reads does (round 153): the Controls tab says it
    /// where a chosen key is one the game reads. Where the game's texts have none, the name in
    /// the game's code stands, and the log says so once.
    /// </summary>
    public class GameKeyNamesTests
    {
        private readonly FakeGameKeyBindings _game = new FakeGameKeyBindings();
        private readonly FakeLogSink _sink = new FakeLogSink();

        private GameKeyNames Names() => new GameKeyNames(_game, new LogService(_sink));

        private static GameKeyRead Read(GameKeyId gameKey) => GameKeyRead.Of(KeyPlace.Scene, gameKey);

        private int Warnings => _sink.Entries.Count(entry => entry.Level == LogLevel.Warning);

        [Fact]
        public void AKeyTheGamesTextsName_IsSaidByTheirName()
        {
            _game.Names[GameKeyId.Interact] = "Interact";

            Assert.Equal("Interact", Names().Of(Read(GameKeyId.Interact)));
            Assert.Equal(0, Warnings);
        }

        [Fact]
        public void TheNameIsReadAgainAtEveryCall()
        {
            GameKeyNames names = Names();
            _game.Names[GameKeyId.DropWeapon] = "Drop Weapon";
            Assert.Equal("Drop Weapon", names.Of(Read(GameKeyId.DropWeapon)));

            _game.Names[GameKeyId.DropWeapon] = "Waffe fallen lassen"; // the game's language changed
            Assert.Equal("Waffe fallen lassen", names.Of(Read(GameKeyId.DropWeapon)));
        }

        [Fact]
        public void AKeyTheGamesTextsDoNotName_IsSaidByItsNameInTheCode_AndTheLogSaysSoOnce()
        {
            GameKeyNames names = Names();

            Assert.Equal("Action", names.Of(Read(GameKeyId.Interact)));
            Assert.Equal("Action", names.Of(Read(GameKeyId.Interact)));

            Assert.Single(_sink.Entries, entry => entry.Level == LogLevel.Warning
                && entry.Message == $"The game's texts have no name for its key {GameKeyId.Interact}: the mod names it as the game's code does, \"Action\".");
        }

        [Fact]
        public void AHotKey_WhichTheGamesOptionsNeverShow_HasItsNameInTheCode_AndTheGameIsNotAsked()
        {
            GameKeyRead hotKey = GameKeyReads.Where(KeyPlace.Anywhere).First(read => read.HotKey != null);

            Assert.Equal(KeyChoiceWords.NameInTheCode(hotKey), Names().Of(hotKey));
            Assert.Equal(0, _game.NameReads);
            Assert.Equal(0, Warnings);
        }
    }
}
