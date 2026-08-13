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
        public void Sanitize_KeyIconTags_SpeakTheKeyName()
        {
            // Tutorial hints and menus embed keycap icons; sighted players see a "W" picture.
            Assert.Equal(
                "Forwards with W",
                TextSanitizer.Sanitize("Forwards with <img src=\"General\\Keys\\W\" extend=\"2\">"));
        }

        [Fact]
        public void Sanitize_DropsMissingTextErrorPlaceholders()
        {
            // Troops without hand-written descriptions make GameTexts return its error
            // placeholder (field round 41: militia and conspiracy units); speaking a
            // developer error string is never information.
            Assert.Equal(
                string.Empty,
                TextSanitizer.Sanitize(
                    "ERROR: Text with id str_encyclopedia_unit_description doesn't exist! "
                    + "Variation: conspiracy_mounted_master_archer"));
        }

        [Fact]
        public void Sanitize_DropsErrorPlaceholders_EmbeddedInLongerText()
        {
            Assert.Equal(
                "Imperial Militia Veteran Archer. Up and down browse this page.",
                TextSanitizer.Sanitize(
                    "Imperial Militia Veteran Archer. ERROR: Text with id "
                    + "str_encyclopedia_unit_description doesn't exist! "
                    + "Variation: imperial_militia_veteran_archer. Up and down browse this page."));
        }

        [Fact]
        public void Sanitize_DropsErrorPlaceholders_WithoutAVariationSuffix()
        {
            Assert.Equal(
                string.Empty,
                TextSanitizer.Sanitize("ERROR: Text with id str_whatever doesn't exist!"));
        }

        [Fact]
        public void Sanitize_KeyIconTags_SplitCamelCaseNames()
        {
            Assert.Equal(
                "pan with Left Mouse Button",
                TextSanitizer.Sanitize("pan with <img src=\"General\\Keys\\LeftMouseButton\"/>"));
        }

        [Fact]
        public void Sanitize_KeyIconTags_UppercaseSingleLetters()
        {
            Assert.Equal(
                "Left with A",
                TextSanitizer.Sanitize("Left with <img src=\"General/Keys/a\">"));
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
