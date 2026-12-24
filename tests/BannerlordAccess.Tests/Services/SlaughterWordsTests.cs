using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>What U says before an animal is slaughtered: the game's own words, how many would go, and the key (round 165).</summary>
    public class SlaughterWordsTests
    {
        /// <summary>The first sentence is the owner's, word for word. Behind the game's two lines stands what a mouse does while a key is held, which is no help here.</summary>
        [Theory]
        [InlineData("Slaughter\nYou will not be able to undo this action.")]
        [InlineData("Slaughter\nYou will not be able to undo this action.\nHold [Ctrl] to discard all")]
        [InlineData("Slaughter\nYou will not be able to undo this action.\nHold [Ctrl] to discard all\nHold [Shift] to discard x5")]
        public void TheGamesTwoLines_AndTheKey(string hint)
        {
            Assert.Equal("Slaughter. You will not be able to undo this action. U again does it.", SlaughterWords.Ask(hint, 1, "{U}"));
        }

        [Fact]
        public void MoreThanOne_AreCounted()
        {
            Assert.Equal(
                "Slaughter 5. You will not be able to undo this action. Shift plus U again does it.",
                SlaughterWords.Ask("Slaughter\nYou will not be able to undo this action.", 5, "Shift plus {U}"));
        }

        [Fact]
        public void TheGamesWords_AreSaidInItsLanguage()
        {
            Assert.Equal(
                "Töten 5. Diese Aktion kann nicht rückgängig gemacht werden. Shift plus U again does it.",
                SlaughterWords.Ask("Töten\nDiese Aktion kann nicht rückgängig gemacht werden.", 5, "Shift plus {U}"));
        }

        /// <summary>What cannot be undone is never asked about without saying so, also where the game's hint could not be read.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Slaughter\n")]
        public void WithoutTheGamesWords_TheModHasItsOwn(string? hint)
        {
            Assert.Equal("Slaughter. This cannot be undone. U again does it.", SlaughterWords.Ask(hint, 1, "{U}"));
            Assert.Equal("Slaughter 3. This cannot be undone. Shift plus U again does it.", SlaughterWords.Ask(hint, 3, "Shift plus {U}"));
        }
    }
}
