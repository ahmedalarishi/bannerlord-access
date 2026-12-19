using System;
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

        /// <summary>A change of the selection is said once, at the first frame after it.</summary>
        [Fact]
        public void AChange_IsSaidOnce()
        {
            var readout = new SelectionReadout();
            Assert.Null(readout.Take(OrderPanelLine.None));

            readout.Changed();

            Assert.Equal(AnnouncementPriority.Interrupt, readout.Take(OrderPanelLine.None));
            Assert.Null(readout.Take(OrderPanelLine.None));
        }

        [Fact]
        public void AChange_WaitsBehindThePanelsOtherLine_AndIsLeftOutAfterTheLineThatSaysIt()
        {
            var readout = new SelectionReadout();

            readout.Changed();
            Assert.Equal(AnnouncementPriority.High, readout.Take(OrderPanelLine.Other));

            readout.Changed();
            Assert.Null(readout.Take(OrderPanelLine.WithTheSelection));
            Assert.Null(readout.Take(OrderPanelLine.None));
        }

        /// <summary>
        /// Round 154, from the owner's log: a battle the player deployed for began, the game
        /// cleared the selection (MissionOrderTroopControllerVM.OnDeploymentFinished, read from
        /// the game's code, v1.5.7), and the order bar came back with the battle's opening line,
        /// "Battle orders.", the cards and "None selected.". At the next frame "No formation
        /// selected." cut it off after a tenth of a second. The line that names the cards names
        /// the selection, and the readout is left out.
        /// </summary>
        [Fact]
        public void ALineOfTheWholePanel_NamesTheSelection_AndTheReadoutIsLeftOut()
        {
            var readout = new SelectionReadout();

            readout.Changed();
            readout.Heard(Panel(Card("1", selected: false)));

            Assert.Null(readout.Take(OrderPanelLine.None));
        }

        [Fact]
        public void AChangeAfterTheLineOfTheWholePanel_IsSaid()
        {
            var readout = new SelectionReadout();

            readout.Heard(Panel(Card("1", selected: false)));
            readout.Changed();

            Assert.Equal(AnnouncementPriority.Interrupt, readout.Take(OrderPanelLine.None));
        }

        /// <summary>A panel without cards names nothing, and nothing read leaves the readout owed.</summary>
        [Fact]
        public void APanelWithoutCards_OrNoneRead_LeavesTheReadoutOwed()
        {
            var readout = new SelectionReadout();

            readout.Changed();
            readout.Heard(Panel());
            readout.Heard(null);

            Assert.Equal(AnnouncementPriority.Interrupt, readout.Take(OrderPanelLine.None));
        }

        private static OrderPanel Panel(params FormationCard[] cards) =>
            new OrderPanel(cards, Array.Empty<(string, string)>());

        private static FormationCard Card(string key, bool selected) =>
            new FormationCard(key, new[] { ("Infantry", 24) }, 24, 62, null, null, selected);
    }
}
