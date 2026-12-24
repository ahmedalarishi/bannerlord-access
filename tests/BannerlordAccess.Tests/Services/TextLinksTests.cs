using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The links in a text of the game's (round 165), as it writes the towns of a realm in a
    /// ruler's election: the name in each, and the page that a click on it opens (HyperlinkTexts
    /// and RichTextWidget, read from the game's code, v1.5.7).
    /// </summary>
    public class TextLinksTests
    {
        private const string Pravend = "<a style=\"Link.Settlement\" href=\"event:Settlement-town_V1\"><b>Pravend</b></a>";

        private const string Derthert = "<a style=\"Link.Hero\" href=\"event:Hero-lord_4_1\"><b>Derthert</b></a>";

        [Theory]
        [InlineData(Pravend + ", " + Derthert)]
        [InlineData("The army besieges " + Pravend + ".\nIts leader is <b>the king</b>, " + Derthert + ", since spring.")]
        public void EachLinkGivesItsName_AndThePageThatAClickOpens_InTheirOrder(string text)
        {
            Assert.Equal(new[] { ("Pravend", "Settlement-town_V1"), ("Derthert", "Hero-lord_4_1") }, TextLinks.In(text));
        }

        /// <summary>The game's click hands on what stands behind the colon of an address that has one, and else the whole address.</summary>
        [Fact]
        public void AnAddressWithoutThatColon_IsThePageAsItStands()
        {
            Assert.Equal(new[] { ("Pravend", "Settlement-town_V1") }, TextLinks.In("<a href=\"Settlement-town_V1\">Pravend</a>"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Pravend, <b>Sargot</b>")]
        public void ATextWithoutLinksGivesNone(string? text)
        {
            Assert.Empty(TextLinks.In(text));
        }
    }
}
