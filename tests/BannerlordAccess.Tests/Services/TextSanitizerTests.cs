using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    public class TextSanitizerTests
    {
        [Fact]
        public void Sanitize_NullInput_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, TextSanitizer.Sanitize(null));
        }

        [Fact]
        public void Sanitize_PlainText_IsUnchanged()
        {
            Assert.Equal("Campaign", TextSanitizer.Sanitize("Campaign"));
        }

        [Fact]
        public void Sanitize_StripsRichTextTags()
        {
            // Bannerlord rich text uses HTML-like tags in some VM strings.
            Assert.Equal("Gold: 120", TextSanitizer.Sanitize("<span style=\"Gold\">Gold: 120</span>"));
        }

        [Fact]
        public void Sanitize_StripsImgTags_WithoutEatingSurroundingText()
        {
            Assert.Equal("120 denars", TextSanitizer.Sanitize("120 <img src=\"icon_gold\"/> denars"));
        }

        [Fact]
        public void Sanitize_StripsUnresolvedLocalizationTokens()
        {
            // A TextObject that failed to resolve leaves its localization id in the raw string.
            Assert.Equal("Select Profile", TextSanitizer.Sanitize("{=wubDWOlh}Select Profile"));
        }

        [Fact]
        public void Sanitize_ReplacesEmDashWithComma_ScreenReadersAnnounceDash()
        {
            Assert.Equal("Sturgia, north", TextSanitizer.Sanitize("Sturgia — north"));
        }

        [Fact]
        public void Sanitize_ReplacesEnDashBetweenWordsWithComma()
        {
            Assert.Equal("Battania, west", TextSanitizer.Sanitize("Battania – west"));
        }

        [Fact]
        public void Sanitize_CollapsesWhitespaceRunsAndTrims()
        {
            Assert.Equal("New Campaign", TextSanitizer.Sanitize("  New \t\n Campaign  "));
        }

        [Fact]
        public void Sanitize_TagOnlyInput_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, TextSanitizer.Sanitize("<img src=\"divider\"/>"));
        }
    }
}
