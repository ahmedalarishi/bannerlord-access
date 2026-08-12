using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The appearance screen's hair/skin/tattoo palettes are raw ARGB values with no
    /// names anywhere in game data — the classifier turns them into spoken color words
    /// ("auburn, 5 of 20"), tuned for the words that matter in character appearance.
    /// </summary>
    public class ColorNameClassifierTests
    {
        [Theory]
        [InlineData(0xFF101010u, "black")]
        [InlineData(0xFFF5F5F5u, "white")]
        [InlineData(0xFF7F7F7Fu, "gray")]
        [InlineData(0xFF2E1B10u, "dark brown")]
        [InlineData(0xFF6B4423u, "brown")]
        [InlineData(0xFFA97B50u, "light brown")]
        [InlineData(0xFFD2B48Cu, "tan")]
        [InlineData(0xFFE6C878u, "blonde")]
        [InlineData(0xFF7C3A2Du, "auburn")]
        [InlineData(0xFFC81E1Eu, "red")]
        [InlineData(0xFFE07818u, "orange")]
        [InlineData(0xFF3A8F3Au, "green")]
        [InlineData(0xFF2E5FBFu, "blue")]
        [InlineData(0xFF7E3FBFu, "purple")]
        [InlineData(0xFFEFA0C0u, "pink")]
        public void RepresentativeColors_GetTheExpectedNames(uint argb, string expected)
        {
            Assert.Equal(expected, ColorNameClassifier.Describe(argb));
        }

        [Fact]
        public void AlphaIsIgnored()
        {
            Assert.Equal(
                ColorNameClassifier.Describe(0xFF6B4423u),
                ColorNameClassifier.Describe(0x006B4423u));
        }

        [Fact]
        public void PaletteNaming_DisambiguatesDuplicateNamesWithShadeOrdinals()
        {
            // Hair palettes are gradient sample points (field round 38): several
            // near-identical darks all classify as "black". Within a palette,
            // duplicates get shade ordinals so every entry is distinguishable.
            uint[] palette = { 0xFF0A0A0Au, 0xFF101010u, 0xFF151515u, 0xFFE6C878u };

            Assert.Equal("black, shade 1 of 3", ColorNameClassifier.DescribeWithinPalette(palette, 0));
            Assert.Equal("black, shade 2 of 3", ColorNameClassifier.DescribeWithinPalette(palette, 1));
            Assert.Equal("black, shade 3 of 3", ColorNameClassifier.DescribeWithinPalette(palette, 2));
            Assert.Equal("blonde", ColorNameClassifier.DescribeWithinPalette(palette, 3));
        }

        [Fact]
        public void PaletteNaming_OutOfRangeIndex_IsEmpty()
        {
            Assert.Equal(string.Empty, ColorNameClassifier.DescribeWithinPalette(new uint[] { 0xFF101010u }, 5));
        }
    }
}
