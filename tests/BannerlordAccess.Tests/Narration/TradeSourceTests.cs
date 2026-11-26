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

            public bool IsCivilianItem { get; set; }

            public bool IsStealthItem { get; set; }

            /// <summary>The game's price colour (SPItemVM.ProfitType); zero without the Trade perks.</summary>
            public int ProfitType { get; set; }

            public int Bought { get; private set; }

            public int Sold { get; private set; }

            public void ExecuteBuySingle() => Bought++;

            public void ExecuteSellSingle() => Sold++;
        }

        private sealed class FakeCharacterSelector
        {
            public List<object> ItemList { get; } = new List<object>();

            public int NextCalls { get; private set; }

            public int PreviousCalls { get; private set; }

            public void ExecuteSelectNextItem() => NextCalls++;

            public void ExecuteSelectPreviousItem() => PreviousCalls++;
        }

        private sealed class FakeTrade
        {
            public string LeftInventoryOwnerName { get; set; } = "Parasemnos";

            public string CurrentCharacterName { get; set; } = "Polmarc";

            public FakeCharacterSelector CharacterList { get; } = new FakeCharacterSelector();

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
            trade.CharacterList.ItemList.Add(new object());
            trade.LeftItemListVM.Add(new FakeTradeItem("Grain", 12, 40));
            trade.RightItemListVM.Add(new FakeTradeItem("Grain", 12, 3));
            trade.RightItemListVM.Add(new FakeTradeItem("Hunting Bow", 190, 1));
            return trade;
        }

        [Fact]
        public void PriceColoursSpeakAsWords_OnEachSide()
        {
            // Round 86: the green/red price cue the Trade perks paint, in words.
            var trade = TradeWithGrainBothSides();
            trade.LeftItemListVM[0].ProfitType = 2;
            trade.RightItemListVM[1].ProfitType = -2;
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            Assert.Equal("Grain, cost 12, stock 40, very cheap here", source.TextAt(4));
            Assert.Equal("Grain, price 12, you have 3", source.TextAt(6));
            Assert.Equal("Hunting Bow, price 190, you have 1, sells at a big loss", source.TextAt(7));
        }

        // The list layout: [0] filter row, [1] equipment set row, [2] equipping row,
        // [3] their header, [4..] their items, your header, your items,
        // "Equipped: <name>" and twelve slots.
        [Fact]
        public void BothSidesBrowse_WithControlRowsHeadersAndTheirOwnWording()
        {
            var source = KnownScreens.CreateTradeSource(TradeWithGrainBothSides(), _log)!;

            Assert.Equal(21, source.Count());
            Assert.Equal("Filter: Everything, 1 of 6", source.TextAt(0));
            Assert.Equal("Equipment set: battle", source.TextAt(1));
            Assert.Equal("Equipping: Polmarc", source.TextAt(2));
            Assert.Equal("Parasemnos: 1 goods", source.TextAt(3));
            Assert.Equal("Grain, cost 12, stock 40", source.TextAt(4));
            Assert.Equal("Your items: 2", source.TextAt(5));
            Assert.Equal("Grain, price 12, you have 3", source.TextAt(6));
            Assert.Equal("Hunting Bow, price 190, you have 1", source.TextAt(7));
            Assert.Equal("Equipped: Polmarc", source.TextAt(8));
            Assert.Equal("Head: empty", source.TextAt(9));

            // Round 95: the three part rows are headings, the rest plain rows.
            Assert.Equal(RowMarks.Heading, source.MarksAt!(3));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(5));
            Assert.Equal(RowMarks.Heading, source.MarksAt!(8));
            Assert.Equal(RowMarks.None, source.MarksAt!(0));
            Assert.Equal(RowMarks.None, source.MarksAt!(4));
        }

        [Fact]
        public void TheEquippingRow_SwitchesCharactersThroughTheGameSelector()
        {
            var trade = TradeWithGrainBothSides();
            trade.CharacterList.ItemList.Add(new object()); // a companion
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            // Null return: the CurrentCharacterName change event announces the switch
            // (one voice line shared with the game's own Q and E character hotkeys).
            Assert.Null(source.AdjustAt!(2, +1));
            Assert.Equal(1, trade.CharacterList.NextCalls);
            Assert.Null(source.AdjustAt!(2, -1));
            Assert.Equal(1, trade.CharacterList.PreviousCalls);
        }

        [Fact]
        public void TheEquippingRow_RefusesWhenThereIsNoOneElse()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            Assert.Equal("No one else to equip.", source.AdjustAt!(2, +1));
            Assert.Equal(0, trade.CharacterList.NextCalls);
        }

        [Fact]
        public void RightOnTheirRow_BuysOne_AndLeftGivesOneBack()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            Assert.NotNull(source.AdjustAt!(4, +1));
            Assert.Equal(1, trade.LeftItemListVM[0].Bought);

            Assert.NotNull(source.AdjustAt!(4, -1));
            Assert.Equal(1, trade.LeftItemListVM[0].Sold);
        }

        [Fact]
        public void LeftOnTheirRow_WithNoneOfYourOwn_RefusesHonestly()
        {
            var trade = TradeWithGrainBothSides();
            trade.RightItemListVM.Clear();
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            Assert.Equal("You have none to give back.", source.AdjustAt!(4, -1));
            Assert.Equal(0, trade.LeftItemListVM[0].Sold);
        }

        [Fact]
        public void YourRow_SellsOnSpaceAndLeft_AndBuysBackOnRightOnlyWhenTheyStockIt()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            source.ActivateAt(6); // Space on your grain: sell one
            Assert.Equal(1, trade.RightItemListVM[0].Sold);
            Assert.NotNull(source.AdjustAt!(6, -1)); // Left: sell one more
            Assert.Equal(2, trade.RightItemListVM[0].Sold);
            Assert.NotNull(source.AdjustAt!(6, +1)); // Right: buy one back (they stock grain)
            Assert.Equal(1, trade.RightItemListVM[0].Bought);

            // The bow is yours alone: nothing to buy back.
            Assert.Equal("They have none to sell.", source.AdjustAt!(7, +1));
            Assert.Equal(0, trade.RightItemListVM[1].Bought);
        }

        [Fact]
        public void EquippingANonCivilianItemInTheCivilianSet_RefusesBeforeTheGameSilentlyWould()
        {
            // The game's own equip gate (IsItemEquipmentPossible) no-ops on set
            // mismatches — round 66: "Equipped Hunting Bow." spoke over a refusal.
            var trade = TradeWithGrainBothSides();
            trade.IsCivilianMode = true;
            var source = KnownScreens.CreateTradeSource(trade, _log)!;

            string? refusal = source.AlternateAt!(7); // your Hunting Bow
            Assert.NotNull(refusal);
            Assert.StartsWith("Hunting Bow cannot go in the civilian set", refusal);

            trade.IsCivilianMode = false;
            Assert.Null(source.AlternateAt!(7)); // battle set: falls through to equip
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
