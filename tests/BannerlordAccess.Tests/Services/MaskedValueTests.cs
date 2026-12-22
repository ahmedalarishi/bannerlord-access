using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>The question marks that the game writes where it withholds a value, in a word: the encyclopedia's rule, and since round 158 every tooltip's.</summary>
    public class MaskedValueTests
    {
        [Theory]
        [InlineData("???", "unknown")]
        [InlineData("?", "unknown")]
        [InlineData(" ??? ", "unknown")]
        [InlineData("27", "27")]
        [InlineData("Who is there?", "Who is there?")]
        [InlineData(" 27 ", " 27 ")]
        [InlineData("", "")]
        [InlineData("  ", "  ")]
        public void OnlyQuestionMarksAreUnknown_AndEverythingElsePasses(string value, string expected)
        {
            Assert.Equal(expected, MaskedValue.InWords(value));
        }
    }
}
