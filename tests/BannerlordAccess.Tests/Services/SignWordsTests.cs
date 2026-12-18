using System.Linq;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// A sign said alone goes to the screen reader as itself, for the screen reader's own word
    /// for it (round 152, the owner's answer to note 4). Round 150 had given every sign a name
    /// of the mod's. Only the space keeps its word: a lone space is blank to a screen reader,
    /// and the speech pipeline takes white space off a line's ends.
    /// </summary>
    public class SignWordsTests
    {
        [Fact]
        public void EverySignOfTheKeyboardButTheSpace_GoesAsItself()
        {
            char[] signs = Enumerable.Range(33, 94).Select(code => (char)code).Where(c => !char.IsLetterOrDigit(c)).ToArray();

            Assert.Equal(32, signs.Length);
            Assert.All(signs, sign => Assert.Null(SignWords.Of(sign)));
        }

        [Fact]
        public void TheSpace_IsSaidAsAWord()
        {
            Assert.Equal("space", SignWords.Of(' '));
        }

        [Theory]
        [InlineData('a')]
        [InlineData('Z')]
        [InlineData('7')]
        [InlineData('\u00e9')]
        public void ALetterOrADigit_SpeaksAsItself(char character)
        {
            Assert.Null(SignWords.Of(character));
        }

    }
}
