using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The words for the campaign map's notices (round 158): the pictures at the screen's edge,
    /// each with a text that a sighted player reads with the mouse over it.
    /// </summary>
    public class MapNoticeWordsTests
    {
        private const string TheEmpire = "<a style=\"Link.Kingdom\" href=\"event:Kingdom-empire_s\"><b>Southern Empire</b></a>";

        private static readonly MapNotice PeaceOffer = new MapNotice(
            "PeaceOfferMapNotification",
            "Peace Offer",
            "A courier bearing a peace offer from the " + TheEmpire + " has arrived at the court of your realm.");

        // ---- the log ----

        [Fact]
        public void TheLogLine_HasTheKindTheTitleAndTheText()
        {
            Assert.Equal(
                "Map notice [PeaceOfferMapNotification]: Peace Offer. A courier bearing a peace offer from the Southern Empire "
                + "has arrived at the court of your realm.",
                MapNoticeWords.LogLine(PeaceOffer, fromALoad: false));
        }

        [Fact]
        public void TheLogLine_TellsANoticeThatALoadPutsUpAgain()
        {
            Assert.Equal(
                "Map notice, put up again by the load [PeaceOfferMapNotification]: Peace Offer. A courier bearing a peace offer from "
                + "the Southern Empire has arrived at the court of your realm.",
                MapNoticeWords.LogLine(PeaceOffer, fromALoad: true));
        }

        /// <summary>A notice that came without a word is in the log all the same: the log is the witness of what came.</summary>
        [Theory]
        [InlineData(null, null, "Map notice [WarMapNotification]: no text.")]
        [InlineData("", " ", "Map notice [WarMapNotification]: no text.")]
        [InlineData("Declaration of War", null, "Map notice [WarMapNotification]: Declaration of War.")]
        [InlineData(null, "War was declared", "Map notice [WarMapNotification]: War was declared.")]
        public void TheLogLine_IsWrittenForANoticeWithoutWordsToo(string? title, string? text, string line)
        {
            Assert.Equal(line, MapNoticeWords.LogLine(new MapNotice("WarMapNotification", title, text), fromALoad: false));
        }
    }
}
