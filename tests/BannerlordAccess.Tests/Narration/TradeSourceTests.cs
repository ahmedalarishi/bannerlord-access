using System.Collections.Generic;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Trade v2 (user design): both sides browse in one list — their goods, then your
    /// items. Space transfers one in the row's own direction; Right always moves one
    /// TOWARD you, Left always gives one back — the game's own SellItem/BuyItem
    /// redirect across sides by item element (decompile-verified), and rows the other
    /// side has none of refuse honestly instead of issuing a doomed transfer.
    /// </summary>
    public class TradeSourceTests
    {
        private sealed class FakeTradeItem
        {
            public FakeTradeItem(string description, int cost, int count)
            {
                ItemDescription = description;
                ItemCost = cost;
                ItemCount = count;
            }

            public string ItemDescription { get; }

            public int ItemCost { get; }

            public int ItemCount { get; set; }

            public bool IsTransferable { get; set; } = true;

            public int Bought { get; private set; }

            public int Sold { get; private set; }

            public void ExecuteBuySingle() => Bought++;

            public void ExecuteSellSingle() => Sold++;
        }

        private sealed class FakeTrade
        {
            public string LeftInventoryOwnerName { get; set; } = "Parasemnos";

            public List<FakeTradeItem> LeftItemListVM { get; } = new List<FakeTradeItem>();

            public List<FakeTradeItem> RightItemListVM { get; } = new List<FakeTradeItem>();

            public bool IsCivilianMode { get; set; }

            public bool IsStealthMode { get; set; }

            public int FilterNoneCalls { get; private set; }

            public int FilterWeaponsCalls { get; private set; }

            // The real ProcessFilter records the active filter (decompile-verified);
            // our row reads it back live.
            public int ActiveFilterIndex { get; private set; }

            public void ExecuteFilterNone()
            {
                FilterNoneCalls++;
                ActiveFilterIndex = 0;
            }

            public void ExecuteFilterWeapons()
            {
                FilterWeaponsCalls++;
                ActiveFilterIndex = 1;
            }

            public void ExecuteFilterArmors()
            {
            }

            public void ExecuteFilterShieldsAndRanged()
            {
            }

            public void ExecuteFilterMounts()
            {
            }

            public void ExecuteFilterMisc()
            {
            }
        }

        private readonly LogService _log = new LogService(new FakeLogSink());

        private static FakeTrade TradeWithGrainBothSides()
        {
            var trade = new FakeTrade();
            trade.LeftItemListVM.Add(new FakeTradeItem("Grain", 12, 40));
            trade.RightItemListVM.Add(new FakeTradeItem("Grain", 12, 3));
            trade.RightItemListVM.Add(new FakeTradeItem("Hunting Bow", 190, 1));
            return trade;
        }

        // The list layout: [0] filter row, [1] equipment set row, [2] their header,
        // [3..] their items, your header, your items, "Equipped:" and twelve slots.
        [Fact]
        public void BothSidesBrowse_WithControlRowsHeadersAndTheirOwnWording()
        {
            var source = KnownScreens.CreateTradeSource(TradeWithGrainBothSides(), _log)!;

            Assert.Equal(20, source.Count());
            Assert.Equal("Filter: Everything, 1 of 6", source.TextAt(0));
            Assert.Equal("Equipment set: battle", source.TextAt(1));
            Assert.Equal("Parasemnos: 1 goods", source.TextAt(2));
            Assert.Equal("Grain, cost 12, stock 40", source.TextAt(3));
            Assert.Equal("Your items: 2", source.TextAt(4));
            Assert.Equal("Grain, price 12, you have 3", source.TextAt(5));
            Assert.Equal("Hunting Bow, price 190, you have 1", source.TextAt(6));
            Assert.Equal("Equipped:", source.TextAt(7));
            Assert.Equal("Head: empty", source.TextAt(8));
        }

        [Fact]
        public void RightOnTheirRow_BuysOne_AndLeftGivesOneBack()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            Assert.NotNull(source.AdjustAt!(3, +1));
            Assert.Equal(1, trade.LeftItemListVM[0].Bought);

            Assert.NotNull(source.AdjustAt!(3, -1));
            Assert.Equal(1, trade.LeftItemListVM[0].Sold);
        }

        [Fact]
        public void LeftOnTheirRow_WithNoneOfYourOwn_RefusesHonestly()
        {
            var trade = TradeWithGrainBothSides();
            trade.RightItemListVM.Clear();
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            Assert.Equal("You have none to give back.", source.AdjustAt!(3, -1));
            Assert.Equal(0, trade.LeftItemListVM[0].Sold);
        }

        [Fact]
        public void YourRow_SellsOnSpaceAndLeft_AndBuysBackOnRightOnlyWhenTheyStockIt()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            source.ActivateAt(5); // Space on your grain: sell one
            Assert.Equal(1, trade.RightItemListVM[0].Sold);
            Assert.NotNull(source.AdjustAt!(5, -1)); // Left: sell one more
            Assert.Equal(2, trade.RightItemListVM[0].Sold);
            Assert.NotNull(source.AdjustAt!(5, +1)); // Right: buy one back (they stock grain)
            Assert.Equal(1, trade.RightItemListVM[0].Bought);

            // The bow is yours alone: nothing to buy back.
            Assert.Equal("They have none to sell.", source.AdjustAt!(6, +1));
            Assert.Equal(0, trade.RightItemListVM[1].Bought);
        }

        [Fact]
        public void TheFilterRow_CyclesTheGameFilters()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            Assert.Equal("Filter: Weapons", source.AdjustAt!(0, +1));
            Assert.Equal(1, trade.FilterWeaponsCalls);
            Assert.Equal("Filter: Everything", source.AdjustAt!(0, -1));
            Assert.Equal(1, trade.FilterNoneCalls);
        }
    }
}
