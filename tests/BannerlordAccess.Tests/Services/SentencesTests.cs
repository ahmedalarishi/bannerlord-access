using BannerlordAccess.Services;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>Pieces of text joined into one spoken line (Sentences): one mark between two pieces, never two.</summary>
    public class SentencesTests
    {
        [Theory]
        [InlineData("Kingdom. Clan of the Wolf", "Kingdom", "Clan of the Wolf")]
        [InlineData("It is late. Rest.", "It is late.", "Rest.")]
        [InlineData("These can craft it: Ira. Gudra", "These can craft it:", "Ira", "Gudra")]
        [InlineData("Are you sure? Press Enter for Yes.", "Are you sure?", "Press Enter for Yes.")]
        [InlineData("Weapon Crafted! Falchion", "Weapon Crafted!", "Falchion")]
        [InlineData("Alone.", "Alone.")]
        public void OneMarkStandsBetweenTwoPieces(string line, params string[] pieces)
        {
            Assert.Equal(line, Sentences.Join(pieces));
        }

        /// <summary>
        /// Round 132: the game's Japanese and Chinese end a sentence in a full stop of their own and write "!", "?"
        /// and ":" wide. A piece loses that full stop as it loses a period, and a piece that ends in a
        /// wide mark keeps it and gets no period after it.
        /// </summary>
        [Theory]
        [InlineData(HandOverTheMoney + ". " + NotStrongEnough + FullStop, HandOverTheMoney + FullStop, NotStrongEnough + FullStop)]
        [InlineData(WeaponCrafted + ExclamationMark + " Falchion", WeaponCrafted + ExclamationMark, "Falchion")]
        [InlineData(WhoAreYou + QuestionMark + " " + HandOverTheMoney + FullStop, WhoAreYou + QuestionMark, HandOverTheMoney + FullStop)]
        [InlineData(TheseHeroesCanCraftIt + Colon + " Ira. Gudra", TheseHeroesCanCraftIt + Colon, "Ira", "Gudra")]
        public void TheGamesOwnMarks_AreWhatThePlainOnesAre(string line, params string[] pieces)
        {
            Assert.Equal(line, Sentences.Join(pieces));
        }

        [Fact]
        public void NoPieces_AreNoLine()
        {
            Assert.Equal(string.Empty, Sentences.Join(new string[0]));
        }
    }
}
