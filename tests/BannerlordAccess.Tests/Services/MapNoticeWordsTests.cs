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

        /// <summary>None is said as a load puts it up again, so there the table's reason would explain nothing.</summary>
        [Fact]
        public void TheLogLineOfALoad_GivesNoReason()
        {
            Assert.Equal(
                "Map notice, put up again by the load [WarMapNotification]: Declaration of War. War was declared.",
                MapNoticeWords.LogLine(new MapNotice("WarMapNotification", "Declaration of War", "War was declared."), fromALoad: true));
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

        // ---- how many there are ----

        [Theory]
        [InlineData(0, "")]
        [InlineData(1, "1 notice. Slash opens it.")]
        [InlineData(2, "2 notices. Slash opens them.")]
        [InlineData(5, "5 notices. Slash opens them.")]
        public void HowManyThereAre_AndTheKeyThatOpensThem(int count, string line)
        {
            Assert.Equal(line, MapNoticeWords.HowMany(count, new KeyBindings(KeyActions.All), isInAnArmy: false));
        }

        /// <summary>In an army the key opens a short list of the two (round 160), so the line names both.</summary>
        [Theory]
        [InlineData(0, "")]
        [InlineData(1, "1 notice. Slash opens it or the army.")]
        [InlineData(3, "3 notices. Slash opens them or the army.")]
        public void HowManyThereAre_InAnArmy_NamesTheArmyToo(int count, string line)
        {
            Assert.Equal(line, MapNoticeWords.HowMany(count, new KeyBindings(KeyActions.All), isInAnArmy: true));
        }

        /// <summary>The key is the player's: another one is named, and none where they gave it away.</summary>
        [Fact]
        public void HowManyThereAre_NamesThePlayersOwnKey()
        {
            var bindings = new KeyBindings(KeyActions.All);
            bindings.Choose(KeyChoices.None.With(MapActions.Notices.Slots[0], Key.N));
            Assert.Equal("1 notice. N opens it.", MapNoticeWords.HowMany(1, bindings, isInAnArmy: false));
            Assert.Equal("3 notices. N opens them.", MapNoticeWords.HowMany(3, bindings, isInAnArmy: false));

            bindings.Choose(KeyChoices.None.WithNoKey(MapActions.Notices.Slots[0]));
            Assert.Equal("3 notices.", MapNoticeWords.HowMany(3, bindings, isInAnArmy: false));
        }

        // ---- the list ----

        [Theory]
        [InlineData(null, "Notices not available.")]
        [InlineData(0, "No notices.")]
        [InlineData(1, "1 notice.")]
        [InlineData(3, "3, the newest first.")]
        public void TheListSaysHowManyItHas(int? count, string words)
        {
            Assert.Equal(words, MapNoticeWords.InTheList(count));
        }

        [Fact]
        public void TheListsHint_NamesNoKeyForARowThatIsNotThere()
        {
            Assert.Equal("Up and Down browse. Space opens a notice, U puts it away. Escape closes.", MapNoticeWords.Hint(2));
            Assert.Equal("Up and Down browse. Space opens a notice, U puts it away. Escape closes.", MapNoticeWords.Hint(1));
            Assert.Equal("Escape closes.", MapNoticeWords.Hint(0));
        }

        /// <summary>One sentence that says what is lost, and the two keys.</summary>
        [Theory]
        [InlineData("RansomOfferMapNotification", "Putting this away declines the offer. Enter puts it away, Escape keeps it.")]
        [InlineData("ProposeCallToWarOfferMapNotification", "Putting this away gives up the call to war. Enter puts it away, Escape keeps it.")]
        public void BeforeAnOfferIsPutAway_TheQuestionSaysWhatThatDoes(string kind, string question)
        {
            Assert.Equal(question, MapNoticeWords.AskFirst(MapNoticeKinds.Of(kind).PuttingItAway!));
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
