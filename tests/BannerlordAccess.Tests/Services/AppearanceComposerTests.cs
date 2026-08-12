using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// Appearance slider values speak as "percent, band" (user choice: both formats) —
    /// precise enough to re-create a face, quick enough to browse. Discrete pickers
    /// (teeth, eyebrows, voice) speak as "option N of M".
    /// </summary>
    public class AppearanceComposerTests
    {
        [Theory]
        [InlineData(0f, 0f, 1f, "0 percent, low")]
        [InlineData(0.25f, 0f, 1f, "25 percent, low")]
        [InlineData(0.4f, 0f, 1f, "40 percent, medium")]
        [InlineData(0.66f, 0f, 1f, "66 percent, high")]
        [InlineData(1f, 0f, 1f, "100 percent, high")]
        public void ContinuousSliders_SpeakPercentAndBand(float value, float min, float max, string expected)
        {
            Assert.Equal(expected, AppearanceComposer.DescribeSliderValue(value, min, max, isDiscrete: false));
        }

        [Fact]
        public void RangesThatDoNotStartAtZero_StillMapToPercent()
        {
            Assert.Equal("50 percent, medium",
                AppearanceComposer.DescribeSliderValue(0f, -1f, 1f, isDiscrete: false));
        }

        [Theory]
        [InlineData(0f, 0f, 4f, "option 1 of 5")]
        [InlineData(2f, 0f, 4f, "option 3 of 5")]
        [InlineData(4f, 0f, 4f, "option 5 of 5")]
        public void DiscretePickers_SpeakOptionPositions(float value, float min, float max, string expected)
        {
            Assert.Equal(expected, AppearanceComposer.DescribeSliderValue(value, min, max, isDiscrete: true));
        }

        [Fact]
        public void DegenerateRange_IsSafe()
        {
            Assert.Equal("0 percent, low",
                AppearanceComposer.DescribeSliderValue(0.5f, 0.5f, 0.5f, isDiscrete: false));
        }

        [Fact]
        public void BandCanBeOmitted_ForGradientColorSliders()
        {
            // Eye color is a nameless engine gradient; "medium" on a color reads like
            // a size (field round 38) — the percent alone is the honest readout.
            Assert.Equal("40 percent",
                AppearanceComposer.DescribeSliderValue(0.4f, 0f, 1f, isDiscrete: false, includeBand: false));
        }
    }
}
