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
        [InlineData(null, null, "Map notice [TraitChangedMapNotification]: no text.")]
        [InlineData("", " ", "Map notice [TraitChangedMapNotification]: no text.")]
        [InlineData("Trait Gained", null, "Map notice [TraitChangedMapNotification]: Trait Gained.")]
        [InlineData(null, "You have changed", "Map notice [TraitChangedMapNotification]: You have changed.")]
        public void TheLogLine_IsWrittenForANoticeWithoutWordsToo(string? title, string? text, string line)
        {
            Assert.Equal(line, MapNoticeWords.LogLine(new MapNotice("TraitChangedMapNotification", title, text), fromALoad: false));
        }

        // ---- the spoken line ----

        [Fact]
        public void TheLine_IsTheTitleAndTheText()
        {
            Assert.Equal(
                "Peace Offer. A courier bearing a peace offer from the Southern Empire has arrived at the court of your realm.",
                MapNoticeWords.Line(PeaceOffer));
        }

        /// <summary>
        /// The title of a decision is its subject, and its text says the subject too, often in
        /// other words. The game's own word for these dialogs stands in the title's place.
        /// </summary>
        [Theory]
        [InlineData("Owner of Vostrum", "Owner of Vostrum", "Decision: Owner of Vostrum.")]
        [InlineData("Owner of Vostrum", "Vote for the new owner of Vostrum", "Decision: Vote for the new owner of Vostrum.")]
        [InlineData("Declare war on the Vlandia", "Declaring War on the Vlandia", "Decision: Declaring War on the Vlandia.")]
        [InlineData("Owner of Vostrum", "Should the owner of Vostrum change?", "Decision: Should the owner of Vostrum change?")]
        public void ADecision_SaysTheGamesWordAndItsText(string title, string text, string line)
        {
            Assert.Equal(line, MapNoticeWords.Line(new MapNotice(MapNoticeKinds.Decision, title, text)));
        }

        /// <summary>A decision that is made is news: its title says of what, and its text the outcome.</summary>
        [Fact]
        public void ADecisionThatIsMade_KeepsItsTitle()
        {
            Assert.Equal(
                "Owner of Vostrum. The council has decided.",
                MapNoticeWords.Line(new MapNotice(MapNoticeKinds.DecisionMade, "Owner of Vostrum", "The council has decided.")));
        }

        [Theory]
        [InlineData(null, "Something came", "Something came.")]
        [InlineData("Something", null, "Something.")]
        [InlineData(null, null, "")]
        public void TheLine_LeavesOutWhatIsNotThere(string? title, string? text, string line)
        {
            Assert.Equal(line, MapNoticeWords.Line(new MapNotice("SomethingNewMapNotification", title, text)));
        }
    }
}
