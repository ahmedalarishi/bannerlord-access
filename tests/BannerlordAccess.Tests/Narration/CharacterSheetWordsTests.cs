using BannerlordAccess.Narration;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The skill details' governing attribute (round 89, from the field log: the row
    /// read just "VIG"). The skill panel shows the attribute abbreviations
    /// (SkillVM.AttributesText, decompile-verified v1.5.7); the user ruled in round 44
    /// that attributes are spoken by their full names, so the row names them in full.
    /// </summary>
    public class CharacterSheetWordsTests
    {
        [Fact]
        public void TheGoverningAttributeIsNamedInFull()
        {
            Assert.Equal("Governed by Vigor", KnownScreens.DescribeGoverningAttributes(new[] { "Vigor" }, "VIG"));
            Assert.Equal(
                "Governed by Vigor, Control",
                KnownScreens.DescribeGoverningAttributes(new[] { "Vigor", " ", "Control" }, "VIG, CTR"));
        }

        [Fact]
        public void WithoutNamesTheGamesAbbreviationStands()
        {
            Assert.Equal("Governed by VIG", KnownScreens.DescribeGoverningAttributes(new string[0], "VIG"));
            Assert.Null(KnownScreens.DescribeGoverningAttributes(new string[0], " "));
        }
    }
}
