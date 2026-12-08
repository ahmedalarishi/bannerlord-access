using BannerlordAccess.Services;
using Xunit;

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

        [Fact]
        public void NoPieces_AreNoLine()
        {
            Assert.Equal(string.Empty, Sentences.Join(new string[0]));
        }
    }
}
