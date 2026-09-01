using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Barter (round 61): both sides' offerable things flatten by owner and category;
    /// Space moves a thing in or out of the offer via the game's own ExecuteAction,
    /// and Left/Right drive the pending-amount spinner on stacks and gold.
    /// </summary>
    public class BarterSourceTests
    {
        private sealed class FakeBarterItem
        {
            public FakeBarterItem(string label)
            {
                ItemLbl = label;
            }

            public string ItemLbl { get; }

            public bool IsMultiple { get; set; }

            public string CurrentOfferedAmountText { get; set; } = "1";

            public string TotalItemCountText { get; set; } = "1";

            public bool IsOffered { get; set; }

            public bool IsItemTransferrable { get; set; } = true;

            public int Transfers { get; private set; }

            public int Added { get; private set; }

            public int Removed { get; private set; }

            public void ExecuteAction() => Transfers++;

            public void ExecuteAddOffered() => Added++;

            public void ExecuteRemoveOffered() => Removed++;
        }

        private sealed class FakeBarter
        {
            public string LeftNameLbl { get; set; } = "Minarvina";

            public string RightNameLbl { get; set; } = "Polmarc";

            public int ResultBarOffererPercentage { get; set; } = 40;

            public List<FakeBarterItem> LeftGoldList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightGoldList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftItemList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightItemList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftPrisonerList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightPrisonerList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftFiefList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightFiefList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftOtherList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightOtherList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftDiplomaticList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightDiplomaticList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> LeftOfferList { get; } = new List<FakeBarterItem>();

            public List<FakeBarterItem> RightOfferList { get; } = new List<FakeBarterItem>();
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        private static FakeBarter SimpleDeal()
        {
            var barter = new FakeBarter();
            barter.LeftGoldList.Add(new FakeBarterItem("Denars")
            {
                IsMultiple = true,
                CurrentOfferedAmountText = "1",
                TotalItemCountText = "1500",
            });
            barter.RightItemList.Add(new FakeBarterItem("Sumpter Horse"));
            return barter;
        }

        [Fact]
        public void SidesFlattenByOwnerAndCategory_EmptyPoolsSkipped()
        {
            var source = KnownScreens.CreateBarterSource(SimpleDeal(), _log)!;

            Assert.Equal(5, source.Count());
            Assert.Equal("Offer balance: 40 percent", source.TextAt(0));
            Assert.Equal("Minarvina, gold:", source.TextAt(1));
            Assert.Equal("Denars, 1 of 1500 to offer", source.TextAt(2));
            Assert.Equal("Polmarc, items:", source.TextAt(3));
            Assert.Equal("Sumpter Horse", source.TextAt(4));
        }

        [Fact]
        public void SpaceTransfers_AndLeftRightDriveThePendingAmount()
        {
            var barter = SimpleDeal();
            var source = KnownScreens.CreateBarterSource(barter, _log)!;

            source.ActivateAt(4); // Space on the horse: into the offer
            Assert.Equal(1, barter.RightItemList[0].Transfers);

            Assert.Equal("1 of 1500 to offer", source.AdjustAt!(2, +1));
            Assert.Equal(1, barter.LeftGoldList[0].Added);
            Assert.Null(source.AdjustAt!(4, +1)); // singles have no amount spinner
        }

        [Fact]
        public void OfferedAndUntransferableStatesRead()
        {
            var barter = SimpleDeal();
            barter.RightItemList[0].IsOffered = true;
            barter.RightItemList[0].IsItemTransferrable = false;
            var source = KnownScreens.CreateBarterSource(barter, _log)!;

            Assert.Equal("Sumpter Horse, offered", source.TextAt(4));
            Assert.True(source.IsDisabledAt(4));
        }
    }
}
