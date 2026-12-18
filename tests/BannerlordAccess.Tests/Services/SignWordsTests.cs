using System.Linq;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Every sign a keyboard types has a name (round 150). NVDA keeps many signs quiet at its
    /// default level, and a typed backslash was heard as nothing.
    /// </summary>
    public class SignWordsTests
    {
        [Fact]
        public void EverySignOfTheKeyboard_HasAName()
        {
            char[] signs = Enumerable.Range(32, 95).Select(code => (char)code).Where(c => !char.IsLetterOrDigit(c)).ToArray();

            Assert.Equal(33, signs.Length);
            Assert.All(signs, sign => Assert.False(string.IsNullOrEmpty(SignWords.Of(sign)), $"'{sign}' has no name."));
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

        [Theory]
        [InlineData(' ', "space")]
        [InlineData('.', "period")]
        [InlineData('\\', "backslash")]
        [InlineData('/', "slash")]
        [InlineData('_', "underscore")]
        [InlineData('~', "tilde")]
        public void SomeNames(char sign, string name)
        {
            Assert.Equal(name, SignWords.Of(sign));
        }

        [Fact]
        public void NoTwoSignsShareAName()
        {
            var names = Enumerable.Range(32, 95).Select(code => SignWords.Of((char)code)).Where(name => name != null).ToList();

            Assert.Equal(names.Count, names.Distinct().Count());
        }
    }
}
