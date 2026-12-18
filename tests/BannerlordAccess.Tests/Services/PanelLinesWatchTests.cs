using System.Linq;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// What is said of a panel whose lines the game changes one by one (round 129). The
    /// lines here are the game's own for the arena's practice fight.
    /// </summary>
    public class PanelLinesWatchTests
    {
        private readonly PanelLinesWatch _watch = new PanelLinesWatch(saysWhatItShowsAtFirst: false);

        private static PanelLine[] Lines(params string?[] texts) => texts.Select(text => new PanelLine(text)).ToArray();

        private static PanelLine[] Counts(int beaten, int remaining) =>
            Lines($"Beaten opponent: {beaten}", $"Remaining opponent: {remaining}");

        [Fact]
        public void TheFirstLookAtAPanelThatCameUp_SaysNothing()
        {
            Assert.Null(_watch.Look(Counts(0, 30)));
        }

        [Fact]
        public void APanelThatSaysWhatItShowsAtFirst_IsSaidWhole_EachTimeItComesUp()
        {
            var watch = new PanelLinesWatch(saysWhatItShowsAtFirst: true);

            Assert.Equal("Objective. Locate the Main Camp. Sneak.", watch.Look(Lines("Objective. Locate the Main Camp", "Sneak.")));
            Assert.Null(watch.Look(Lines("Objective. Locate the Main Camp", "Sneak.")));

            Assert.Null(watch.Look(null));
            Assert.Equal("Objective. Locate the Main Camp. Sneak.", watch.Look(Lines("Objective. Locate the Main Camp", "Sneak.")));
        }

        [Fact]
        public void ALineThatChanged_IsSaid_AndTheOtherIsNot()
        {
            _watch.Look(Counts(0, 30));

            Assert.Equal("Remaining opponent: 29", _watch.Look(Counts(0, 29)));
        }

        [Fact]
        public void TwoLinesThatChangedSinceTheLastLook_AreOneLine_InThePanelsOrder()
        {
            _watch.Look(Counts(0, 29));

            Assert.Equal("Beaten opponent: 1. Remaining opponent: 28", _watch.Look(Counts(1, 28)));
        }

        [Fact]
        public void NothingChanged_SaysNothing_AndAChangeAfterThatIsStillSaid()
        {
            _watch.Look(Counts(2, 20));

            Assert.Null(_watch.Look(Counts(2, 20)));
            Assert.Equal("Remaining opponent: 19", _watch.Look(Counts(2, 19)));
        }

        [Fact]
        public void AChangeIsSaidOnce()
        {
            _watch.Look(Counts(2, 20));
            _watch.Look(Counts(3, 19));

            Assert.Null(_watch.Look(Counts(3, 19)));
        }

        [Fact]
        public void ALineThatOnlyTheWholePanelReads_IsNotSaidWhenItChanges()
        {
            static PanelLine[] WithPrize(int beaten, int earned) => new[]
            {
                new PanelLine($"Beaten opponent: {beaten}"),
                new PanelLine($"Earned: {earned}", onlyWithTheWhole: true),
            };

            _watch.Look(WithPrize(2, 0));

            Assert.Equal("Beaten opponent: 3", _watch.Look(WithPrize(3, 5)));
            Assert.Null(_watch.Look(WithPrize(3, 10)));
            Assert.Equal("Beaten opponent: 3. Earned: 10", PanelLinesWatch.Whole(WithPrize(3, 10)));
        }

        /// <summary>A countdown, round 149: "5 seconds" in the whole, and "5" as it counts down.</summary>
        [Fact]
        public void ALineWithAShorterWordForItsChange_SaysThatAsItChanges_AndItselfInTheWhole()
        {
            static PanelLine[] Left(int seconds) => new[]
            {
                new PanelLine("Leaving!"),
                new PanelLine(seconds > 0 ? $"{seconds} seconds" : null, asAChange: $"{seconds}<b>"),
            };

            var watch = new PanelLinesWatch(saysWhatItShowsAtFirst: true);
            Assert.Equal("Leaving! 5 seconds", watch.Look(Left(5)));
            Assert.Equal("4", watch.Look(Left(4), lastWordsMayBeUnheard: true));
            Assert.Null(watch.Look(Left(4), lastWordsMayBeUnheard: true));
            Assert.Equal("Leaving! 4 seconds", watch.Unheard(Left(4)));
            Assert.Equal("Leaving! 4 seconds", PanelLinesWatch.Whole(Left(4)));
            Assert.Null(watch.Look(Left(0)));
        }

        [Fact]
        public void AHiddenPanel_SaysNothing()
        {
            _watch.Look(Counts(4, 11));

            Assert.Null(_watch.Look(null));
            Assert.Null(_watch.Look(null));
        }

        [Fact]
        public void APanelThatComesUpAgain_StartsFromWhatItShowsThen()
        {
            _watch.Look(Counts(4, 11));
            _watch.Look(null);

            Assert.Null(_watch.Look(Counts(0, 30)));
            Assert.Equal("Remaining opponent: 29", _watch.Look(Counts(0, 29)));
        }

        [Fact]
        public void ALineTheGameEmptied_IsNotSaid_AndIsSaidWhenItIsBack()
        {
            _watch.Look(Counts(1, 28));

            Assert.Null(_watch.Look(Lines("Beaten opponent: 1", null)));
            Assert.Equal("Remaining opponent: 27", _watch.Look(Counts(1, 27)));
        }

        [Fact]
        public void ALineThePanelDidNotHaveBefore_IsSaid()
        {
            _watch.Look(Lines("Beaten opponent: 1"));

            Assert.Equal("Remaining opponent: 27", _watch.Look(Counts(1, 27)));
        }

        [Fact]
        public void TheGamesMarkupIsNoPartOfALine_AndAChangeOfMarkupAloneIsNoChange()
        {
            _watch.Look(Lines("Earned: 5<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">"));

            Assert.Null(_watch.Look(Lines("Earned: 5<img src=\"General\\Icons\\Coin@2x\" extend=\"8\">")));
            Assert.Equal("Earned: 10 Denars", _watch.Look(Lines("Earned: 10<img src=\"General\\Icons\\Coin@2x\" extend=\"8\">")));
        }

        [Fact]
        public void TheWholePanel_IsEveryLineItShows_ASentenceEach()
        {
            Assert.Equal(
                "Beaten opponent: 3. Remaining opponent: 20. Earned: 5 Denars",
                PanelLinesWatch.Whole(Lines(
                    "Beaten opponent: 3",
                    "Remaining opponent: 20",
                    "Earned: 5<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">")));
        }

        [Fact]
        public void TheWholePanel_LeavesOutALineThatIsEmpty_AndIsNothingWhenAllAreOrItIsHidden()
        {
            Assert.Equal("Beaten opponent: 3. Earned: 5", PanelLinesWatch.Whole(Lines("Beaten opponent: 3", "  ", "Earned: 5")));
            Assert.Null(PanelLinesWatch.Whole(Lines(null, string.Empty)));
            Assert.Null(PanelLinesWatch.Whole(Lines()));
            Assert.Null(PanelLinesWatch.Whole(null));
        }

        [Fact]
        public void ReadingTheWholePanel_DoesNotCountAsALook()
        {
            // The review on Ctrl plus O may come between two looks: a change is still said after it.
            _watch.Look(Counts(1, 28));
            PanelLinesWatch.Whole(Counts(1, 27));

            Assert.Equal("Remaining opponent: 27", _watch.Look(Counts(1, 27)));
        }

        /// <summary>
        /// Round 149: what was said while a key was held was cut off by the screen reader. The
        /// lines that were named since are said together, as they stand by then.
        /// </summary>
        [Fact]
        public void WhatWasNotHeard_IsEveryLineNamedSince_AsItStandsNow()
        {
            _watch.Look(Counts(0, 30));
            _watch.Look(Counts(1, 29));
            _watch.Look(Counts(1, 28), lastWordsMayBeUnheard: true);

            Assert.Equal("Beaten opponent: 1. Remaining opponent: 27", _watch.Unheard(Counts(1, 27)));
        }

        [Fact]
        public void WhatWasHeard_IsNotSaidAgainWithTheNext()
        {
            _watch.Look(Counts(0, 30));
            _watch.Look(Counts(1, 29));
            _watch.Look(Counts(1, 28), lastWordsMayBeUnheard: false);

            Assert.Equal("Remaining opponent: 28", _watch.Unheard(Counts(1, 28)));
        }

        [Fact]
        public void OfAPanelThatIsGoneByThen_NothingIsSaid()
        {
            _watch.Look(Counts(0, 30));
            _watch.Look(Counts(1, 29));

            Assert.Null(_watch.Unheard(null));
        }
    }
}
