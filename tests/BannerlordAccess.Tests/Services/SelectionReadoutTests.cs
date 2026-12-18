using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;
using Xunit;

namespace BannerlordAccess.Tests.Services
{
    /// <summary>
    /// The line about the formations one commands, against the order panel's own lines (round
    /// 150, from the owner's log): the first F1 of four fights opened the panel's first set, the
    /// game chose every formation as it does when none is chosen, and "Commanding: Cavalry 8."
    /// cut the set's list off 1 to 6 ms after it began.
    /// </summary>
    public class SelectionReadoutTests
    {
        [Fact]
        public void WithNoLineOfThePanel_ItIsTheAnswerToAKey()
        {
            Assert.Equal(AnnouncementPriority.Interrupt, SelectionReadout.PriorityAfter(OrderPanelLine.None));
        }

        [Fact]
        public void AfterALineOfThePanelInTheSameFrame_ItWaitsBehindIt()
        {
            Assert.Equal(AnnouncementPriority.High, SelectionReadout.PriorityAfter(OrderPanelLine.Other));
        }

        [Fact]
        public void AfterTheLineThatAlreadySaysTheSelection_ItIsLeftOut()
        {
            Assert.Null(SelectionReadout.PriorityAfter(OrderPanelLine.WithTheSelection));
        }
    }
}
