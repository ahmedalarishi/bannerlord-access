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
        private readonly PanelLinesWatch _watch = new PanelLinesWatch();

        private static string[] Counts(int beaten, int remaining) =>
            new[] { $"Beaten opponent: {beaten}", $"Remaining opponent: {remaining}" };

        [Fact]
        public void TheFirstLookAtAPanelThatCameUp_SaysNothing()
        {
            Assert.Null(_watch.Look(shown: true, Counts(0, 30)));
        }

        [Fact]
        public void ALineThatChanged_IsSaid_AndTheOtherIsNot()
        {
            _watch.Look(shown: true, Counts(0, 30));

            Assert.Equal("Remaining opponent: 29", _watch.Look(shown: true, Counts(0, 29)));
        }

        [Fact]
        public void TwoLinesThatChangedSinceTheLastLook_AreOneLine_InThePanelsOrder()
        {
            _watch.Look(shown: true, Counts(0, 29));

            Assert.Equal(
                "Beaten opponent: 1. Remaining opponent: 28",
                _watch.Look(shown: true, Counts(1, 28)));
        }

        [Fact]
        public void NothingChanged_SaysNothing_AndAChangeAfterThatIsStillSaid()
        {
            _watch.Look(shown: true, Counts(2, 20));

            Assert.Null(_watch.Look(shown: true, Counts(2, 20)));
            Assert.Equal("Remaining opponent: 19", _watch.Look(shown: true, Counts(2, 19)));
        }

        [Fact]
        public void AChangeIsSaidOnce()
        {
            _watch.Look(shown: true, Counts(2, 20));
            _watch.Look(shown: true, Counts(3, 19));

            Assert.Null(_watch.Look(shown: true, Counts(3, 19)));
        }

        [Fact]
        public void AHiddenPanel_SaysNothing_WhateverTheGameDoesToItsLines()
        {
            _watch.Look(shown: true, Counts(4, 11));

            Assert.Null(_watch.Look(shown: false, Counts(4, 11)));
            Assert.Null(_watch.Look(shown: false, Counts(0, 30)));
            Assert.Null(_watch.Look(shown: false, Counts(0, 24)));
        }

        [Fact]
        public void APanelThatComesUpAgain_StartsFromWhatItShowsThen()
        {
            // The round before ended on 4 and 11. The game changed the hidden lines since;
            // none of that is a change of the new round.
            _watch.Look(shown: true, Counts(4, 11));
            _watch.Look(shown: false, Counts(0, 24));

            Assert.Null(_watch.Look(shown: true, Counts(0, 30)));
            Assert.Equal("Remaining opponent: 29", _watch.Look(shown: true, Counts(0, 29)));
        }

        [Fact]
        public void ALineTheGameEmptied_IsNotSaid_AndIsSaidWhenItIsBack()
        {
            _watch.Look(shown: true, Counts(1, 28));

            Assert.Null(_watch.Look(shown: true, new[] { "Beaten opponent: 1", null }));
            Assert.Equal(
                "Remaining opponent: 27",
                _watch.Look(shown: true, new[] { "Beaten opponent: 1", "Remaining opponent: 27" }));
        }

        [Fact]
        public void ALineThePanelDidNotHaveBefore_IsSaid()
        {
            _watch.Look(shown: true, new[] { "Beaten opponent: 1" });

            Assert.Equal("Remaining opponent: 27", _watch.Look(shown: true, Counts(1, 27)));
        }

        [Fact]
        public void TheGamesMarkupIsNoPartOfALine_AndAChangeOfMarkupAloneIsNoChange()
        {
            _watch.Look(shown: true, new[] { "Earned: 5<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">" });

            Assert.Null(_watch.Look(shown: true, new[] { "Earned: 5<img src=\"General\\Icons\\Coin@2x\" extend=\"8\">" }));
            Assert.Equal(
                "Earned: 10",
                _watch.Look(shown: true, new[] { "Earned: 10<img src=\"General\\Icons\\Coin@2x\" extend=\"8\">" }));
        }

        [Fact]
        public void TheWholePanel_IsEveryLineItShows_ASentenceEach()
        {
            Assert.Equal(
                "Beaten opponent: 3. Remaining opponent: 20. Earned: 5",
                PanelLinesWatch.Whole(new[]
                {
                    "Beaten opponent: 3",
                    "Remaining opponent: 20",
                    "Earned: 5<img src=\"General\\Icons\\Coin@2x\" extend=\"6\">",
                }));
        }

        [Fact]
        public void TheWholePanel_LeavesOutALineThatIsEmpty_AndIsNothingWhenAllAre()
        {
            Assert.Equal(
                "Beaten opponent: 3. Earned: 5",
                PanelLinesWatch.Whole(new[] { "Beaten opponent: 3", "  ", "Earned: 5" }));
            Assert.Null(PanelLinesWatch.Whole(new string?[] { null, string.Empty }));
            Assert.Null(PanelLinesWatch.Whole(new string?[0]));
        }

        [Fact]
        public void ReadingTheWholePanel_DoesNotCountAsALook()
        {
            // The review on Ctrl plus O may come between two looks: a change is still said after it.
            _watch.Look(shown: true, Counts(1, 28));
            PanelLinesWatch.Whole(Counts(1, 27));

            Assert.Equal("Remaining opponent: 27", _watch.Look(shown: true, Counts(1, 27)));
        }
    }
}
