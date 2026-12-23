using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Input;
using BannerlordAccess.Narration;
using BannerlordAccess.Tests.Fakes;
using BannerlordAccess.Tests.Input;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// Trade v2 (user design): both sides browse in one list — the other side's goods, then
    /// your items. Space transfers one in the row's own direction; Right always moves one
    /// TOWARD you, Left always gives one back — the game's own SellItem/BuyItem
    /// redirect across sides by item element (decompile-verified), and rows the other
    /// side has none of refuse honestly instead of issuing a doomed transfer. The fakes stand
    /// for the game's own types, so every name the builder reads is one the game has (round 130).
    /// </summary>
    [Collection(SpokenLanguageCollection.Name)]
    public class TradeSourceTests : ScreenBuilderTests
    {
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPItemVM")]
        private sealed class FakeTradeItem
        {
            public FakeTradeItem(string description, int cost, int count)
            {
                ItemDescription = description;
                ItemCost = cost;
                ItemCount = count;
                StringId = description.ToLowerInvariant().Replace(' ', '_');
            }

            public string ItemDescription { get; }

            /// <summary>The game's own id of the item and its quality, the key of its lock list (ItemVM.StringId).</summary>
            public string StringId { get; }

            public int ItemCost { get; }

            public int ItemCount { get; set; }

            public bool IsTransferable { get; set; } = true;

            /// <summary>The hint of the arrow that gives the item away. On one that cannot be moved the game puts its reason there (SPItemVM.UpdateHintTexts).</summary>
            public FakeBasicTooltip SellHint => new FakeBasicTooltip(() => IsTransferable ? "Sell" : "This item cannot be traded or discarded");

            /// <summary>Whose the row is (ItemVM.InventorySide): by it U tells what is worn from what can be put on.</summary>
            public InventorySide InventorySide { get; set; }

            /// <summary>The lock the player has put on the item, here or in the smithy: the keys that move everything leave it where it is.</summary>
            public bool IsLocked { get; set; }

            /// <summary>Set by the game's filters: the row is not shown (ItemVM.IsFiltered).</summary>
            public bool IsFiltered { get; set; }

            public bool IsCivilianItem { get; set; }

            public bool IsStealthItem { get; set; }

            /// <summary>The game's price colour (SPItemVM.ProfitType); zero without the Trade perks.</summary>
            public int ProfitType { get; set; }

            [OnlyInTheFake]
            public int Bought { get; private set; }

            [OnlyInTheFake]
            public int Sold { get; private set; }

            /// <summary>The screen between whose sides the item moves; without it a press is only counted.</summary>
            [OnlyInTheFake]
            public FakeTrade? Screen { get; set; }

            public void ExecuteBuySingle()
            {
                Bought++;
                Screen?.Move(StringId, Screen.LeftItemListVM, Screen.RightItemListVM);
            }

            public void ExecuteSellSingle()
            {
                Sold++;
                Screen?.Move(StringId, Screen.RightItemListVM, Screen.LeftItemListVM);
            }
        }

        /// <summary>The sides of the screen that a row can stand on, two of the game's (InventoryLogic.InventorySide).</summary>
        private enum InventorySide
        {
            OtherInventory,
            PlayerInventory,
        }

        /// <summary>What the game opened the screen for (InventoryScreenHelper.InventoryMode).</summary>
        private enum InventoryMode
        {
            Default,
            Trade,
            Loot,
            Stash,
            Warehouse,
        }

        /// <summary>The goods behind the screen: whose the other side is, where it is a party's or a market's.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.Inventory.InventoryLogic")]
        private sealed class FakeInventoryLogic
        {
            public object? OtherParty { get; set; }
        }

        [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
        private sealed class FakeCharacterSelector
        {
            public List<object> ItemList { get; } = new List<object>();

            [OnlyInTheFake]
            public int NextCalls { get; private set; }

            [OnlyInTheFake]
            public int PreviousCalls { get; private set; }

            public void ExecuteSelectNextItem() => NextCalls++;

            public void ExecuteSelectPreviousItem() => PreviousCalls++;
        }

        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPInventoryVM")]
        private sealed class FakeTrade
        {
#pragma warning disable IDE0052 // read by name, like the game's private fields
            private readonly InventoryMode _usageType;
            private readonly FakeInventoryLogic _inventoryLogic;
#pragma warning restore IDE0052

            public FakeTrade(InventoryMode usage = InventoryMode.Trade, bool withAnotherParty = true)
            {
                _usageType = usage;
                _inventoryLogic = new FakeInventoryLogic { OtherParty = withAnotherParty ? new object() : null };
                IsTrading = usage == InventoryMode.Trade;
            }

            /// <summary>Money changes hands here.</summary>
            public bool IsTrading { get; }

            /// <summary>What the screen writes over the column with the numbers, on both sides and whatever it was opened for.</summary>
            public string CostText { get; set; } = "Value";

            /// <summary>How many go at one press: the game takes five while Shift is held, and all of them while Ctrl is.</summary>
            [OnlyInTheFake]
            public int AtOnce { get; set; } = 1;

            /// <summary>
            /// As the game moves some of an item: both rows have their new numbers at once, or a
            /// new row opens at the end of the list, and a row left with none goes
            /// (SPInventoryVM.AfterTransfer and ExecuteRemoveZeroCounts, v1.5.7).
            /// </summary>
            [OnlyInTheFake]
            public void Move(string item, List<FakeTradeItem> from, List<FakeTradeItem> to) => Move(item, from, to, AtOnce);

            /// <summary>How many the keys that move everything find room or gold for.</summary>
            [OnlyInTheFake]
            public int Fits { get; set; } = int.MaxValue;

            public void ExecuteBuyAllItems() => MoveAll(LeftItemListVM, RightItemListVM);

            public void ExecuteSellAllItems() => MoveAll(RightItemListVM, LeftItemListVM);

            /// <summary>
            /// As the game moves everything: what the filter shows, what may go and is not
            /// locked, as much of it as there is room or gold for (SPInventoryVM.TransferAll,
            /// read from the game's code, v1.5.7).
            /// </summary>
            private void MoveAll(List<FakeTradeItem> from, List<FakeTradeItem> to)
            {
                int room = Fits;
                foreach (FakeTradeItem row in from.FindAll(row => !row.IsFiltered && !row.IsLocked && row.IsTransferable))
                {
                    int going = Math.Min(room, row.ItemCount);
                    Move(row.StringId, from, to, going);
                    room -= going;
                }
            }

            private void Move(string item, List<FakeTradeItem> from, List<FakeTradeItem> to, int most)
            {
                FakeTradeItem? here = from.Find(row => row.StringId == item);
                if (here == null)
                {
                    return;
                }

                FakeTradeItem? there = to.Find(row => row.StringId == item);
                if (there == null)
                {
                    there = new FakeTradeItem(here.ItemDescription, here.ItemCost, 0) { Screen = this };
                    to.Add(there);
                }

                int going = Math.Min(most, here.ItemCount);
                here.ItemCount -= going;
                there.ItemCount += going;
                from.RemoveAll(row => row.ItemCount == 0);
            }

            public string LeftInventoryOwnerName { get; set; } = "Parasemnos";

            public string DoneLbl { get; set; } = "Done";

            public bool IsDoneDisabled { get; set; }

            /// <summary>What the screen writes while the other side holds more than it has room for; none where it has no limit.</summary>
            public string? OtherSideCapacityExceededText { get; set; }

            public int RightInventoryOwnerGold { get; set; } = 1000;

            public string CurrentCharacterName { get; set; } = "Polmarc";

            /// <summary>Over a small picture beside the character, their skills (CampaignUIHelper.GetInventoryCharacterTooltip, v1.5.7).</summary>
            public FakeBasicTooltip? CurrentCharacterSkillsTooltip { get; set; }

            public FakeCharacterSelector CharacterList { get; } = new FakeCharacterSelector();

            public List<FakeTradeItem> LeftItemListVM { get; } = new List<FakeTradeItem>();

            public List<FakeTradeItem> RightItemListVM { get; } = new List<FakeTradeItem>();

            public bool IsCivilianMode { get; set; }

            public bool IsStealthMode { get; set; }

            // The twelve slots of the Equipped section: the game makes each one an empty
            // item row at its start, and fills it with what the character wears.
            public FakeTradeItem CharacterHelmSlot { get; set; } = NothingWorn();

            public FakeTradeItem CharacterCloakSlot { get; } = NothingWorn();

            public FakeTradeItem CharacterTorsoSlot { get; } = NothingWorn();

            public FakeTradeItem CharacterGloveSlot { get; } = NothingWorn();

            public FakeTradeItem CharacterBootSlot { get; } = NothingWorn();

            public FakeTradeItem CharacterWeapon1Slot { get; } = NothingWorn();

            public FakeTradeItem CharacterWeapon2Slot { get; } = NothingWorn();

            public FakeTradeItem CharacterWeapon3Slot { get; } = NothingWorn();

            public FakeTradeItem CharacterWeapon4Slot { get; } = NothingWorn();

            public FakeTradeItem CharacterBannerSlot { get; } = NothingWorn();

            public FakeTradeItem CharacterMountSlot { get; } = NothingWorn();

            public FakeTradeItem CharacterMountArmorSlot { get; } = NothingWorn();

            [OnlyInTheFake]
            public int FilterNoneCalls { get; private set; }

            [OnlyInTheFake]
            public int FilterWeaponsCalls { get; private set; }

            /// <summary>The filter method called last, by its name.</summary>
            [OnlyInTheFake]
            public string LastFilter { get; private set; } = string.Empty;

            // The game's ProcessFilter records the active filter as its own number, the
            // Filters enum: All 0, Weapons 1, ShieldsAndRanged 2, Armors 3, Mounts 4,
            // Miscellaneous 5 (read from the game's code, v1.5.7). Our row reads it back live.
            public int ActiveFilterIndex { get; set; }

            public void ExecuteFilterNone()
            {
                FilterNoneCalls++;
                Filter(0, nameof(ExecuteFilterNone));
            }

            public void ExecuteFilterWeapons()
            {
                FilterWeaponsCalls++;
                Filter(1, nameof(ExecuteFilterWeapons));
            }

            public void ExecuteFilterShieldsAndRanged() => Filter(2, nameof(ExecuteFilterShieldsAndRanged));

            public void ExecuteFilterArmors() => Filter(3, nameof(ExecuteFilterArmors));

            public void ExecuteFilterMounts() => Filter(4, nameof(ExecuteFilterMounts));

            public void ExecuteFilterMisc() => Filter(5, nameof(ExecuteFilterMisc));

            // The game's three sets: each method sets EquipmentMode, civilian 0, battle 1 and
            // stealth 2, and OnEquipmentModeChanged sets the flags from it (read from the
            // game's code, v1.5.7).
            public void ExecuteSelectCivilianOutfit() => Wear(civilian: true, stealth: false);

            public void ExecuteSelectBattleOutfit() => Wear(civilian: false, stealth: false);

            public void ExecuteSelectStealthOutfit() => Wear(civilian: false, stealth: true);

            private void Wear(bool civilian, bool stealth)
            {
                IsCivilianMode = civilian;
                IsStealthMode = stealth;
            }

            private void Filter(int index, string method)
            {
                ActiveFilterIndex = index;
                LastFilter = method;
            }

            private static FakeTradeItem NothingWorn() => new FakeTradeItem(string.Empty, 0, 0);
        }

        /// <summary>
        /// Rounds 147 and 149, the owner's choice: Space says what was done, and that is that a
        /// thing moved. Nothing is bought, taken or thrown away before Enter. One screen of the
        /// game's serves them all; the other side of the plain inventory is a pile that is
        /// destroyed at the end, and it is named. Opened with another party of yours, the same
        /// kind of screen has no such pile (InventoryScreenHelper, read from the game's code,
        /// v1.5.7).
        /// </summary>
        [Theory]
        [InlineData("Trade", true, "Moved one Grain.")]
        [InlineData("Loot", false, "Moved one Grain.")]
        [InlineData("Stash", false, "Moved one Grain.")]
        [InlineData("Warehouse", false, "Moved one Grain.")]
        [InlineData("Default", false, "Moved one Grain to the discard pile.")]
        [InlineData("Default", true, "Moved one Grain.")]
        public void SpaceSaysWhatItDid(string usage, bool withAnotherParty, string fromYou)
        {
            FakeTrade trade = GrainOnBothSides((InventoryMode)Enum.Parse(typeof(InventoryMode), usage), withAnotherParty);
            ListSource source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal("Moved one Grain.", Space(source, 4));
            Assert.Equal(fromYou, Space(source, 6));
        }

        /// <summary>
        /// Round 154, from the owner's log: Right took the last Masterwork Spatha of the loot, and
        /// the answer read the row that had gone, with the price the game writes into a row as it
        /// takes it away: "Masterwork Spatha, cost 4339, stock 0" (SPInventoryVM.AfterTransfer,
        /// read from the game's code, v1.5.7). An arrow that takes a row's last ones says what
        /// moved, as Space does; where some are left, it reads the row again.
        /// </summary>
        [Theory]
        [InlineData("Loot", "Moved 2 Grain.")]
        [InlineData("Default", "Moved 2 Grain to the discard pile.")]
        public void AnArrowThatTakesARowsLastOnes_SaysWhatMoved_AsSpaceDoes(string usage, string fromYou)
        {
            FakeTrade trade = GrainOnBothSides((InventoryMode)Enum.Parse(typeof(InventoryMode), usage), withAnotherParty: false);
            ScreenInPlay yours = OnTheRow(trade, 6);

            Assert.Equal(new[] { "Grain, Value: 12, you have 2" }, yours.SaidAt(Key.Left));
            trade.AtOnce = 2;
            Assert.Equal(new[] { fromYou }, yours.SaidAt(Key.Left));
            Assert.DoesNotContain(trade.RightItemListVM, row => row.ItemDescription == "Grain");

            trade.LeftItemListVM[0].ItemCount = 1;
            trade.AtOnce = 1;
            Assert.Equal(new[] { "Moved one Grain." }, OnTheRow(trade, 4).SaidAt(Key.Right));
            Assert.Empty(trade.LeftItemListVM);
        }

        /// <summary>
        /// Round 155, the owner's answer: a held arrow that empties a row says all that went since
        /// it was pressed, on each screen of this kind. It said its last step alone until then,
        /// "Moved one Grain.", however many had gone. The line comes once more as the key is let
        /// go, since a held key breaks off what is said (round 149).
        /// </summary>
        [Theory]
        [InlineData("Trade", true, "Moved 3 Grain.")]
        [InlineData("Loot", false, "Moved 3 Grain.")]
        [InlineData("Stash", false, "Moved 3 Grain.")]
        [InlineData("Warehouse", false, "Moved 3 Grain.")]
        [InlineData("Default", false, "Moved 3 Grain to the discard pile.")]
        [InlineData("Default", true, "Moved 3 Grain.")]
        public void AHeldArrowThatEmptiesARow_SaysAllThatWent(string usage, bool withAnotherParty, string all)
        {
            FakeTrade trade = GrainOnBothSides((InventoryMode)Enum.Parse(typeof(InventoryMode), usage), withAnotherParty);
            string grain = trade.IsTrading ? "Grain, price 12" : "Grain, Value: 12";

            Assert.Equal(
                new[] { $"{grain}, you have 2", $"{grain}, you have 1", all, all },
                SaidWhileHeld(OnTheRow(trade, 6), Key.Left));

            Assert.Empty(trade.RightItemListVM);
        }

        /// <summary>The game moves five at a press while Shift is held, and the whole stack with Ctrl. What really went is counted, and not the presses.</summary>
        [Theory]
        [InlineData(Key.LeftShift, 5, new[] { "Grain, cost 12, stock 7", "Grain, cost 12, stock 2", "Moved 12 Grain.", "Moved 12 Grain." })]
        [InlineData(Key.LeftControl, int.MaxValue, new[] { "Moved 12 Grain." })]
        public void WithShiftOrCtrl_AllThatWentIsCountedToo(Key with, int atOnce, string[] said)
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Trade, withAnotherParty: true);
            trade.LeftItemListVM[0].ItemCount = 12;
            trade.AtOnce = atOnce;

            Assert.Equal(said, SaidWhileHeld(OnTheRow(trade, 4), Key.Right, with));

            Assert.Empty(trade.LeftItemListVM);
        }

        /// <summary>The number is what the row lost, whatever the key asked for, and its last ones are counted too.</summary>
        [Fact]
        public void SpaceSaysHowManyWent()
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Trade, withAnotherParty: true);
            ListSource source = KnownScreens.CreateTradeSource(trade, Log)!;

            trade.AtOnce = 5;
            Assert.Equal("Moved 5 Grain.", Space(source, 4));
            trade.AtOnce = 100;
            Assert.Equal("Moved 35 Grain.", Space(source, 4));
            Assert.Empty(trade.LeftItemListVM);

            trade.AtOnce = 0;
            Assert.Equal("Nothing moved.", Space(source, 5));
        }

        /// <summary>
        /// Round 147, the owner's choice: with Ctrl held Space moves the whole stack, as the
        /// game's own click does. Ctrl plus Space was the second key for U until then, and put
        /// the thing on.
        /// </summary>
        [Fact]
        public void CtrlSpaceMovesTheWholeStack()
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Trade, withAnotherParty: true);
            var play = new ScreenInPlay(Descriptor(), trade, Log);
            foreach (string row in new[] { "Filter", "Equipment set", "Equipping", "Parasemnos", "Grain" })
            {
                Assert.StartsWith(row, Assert.Single(play.SaidAt(Key.Down)));
            }

            trade.AtOnce = int.MaxValue;
            Assert.Equal(new[] { "Moved 40 Grain." }, play.SaidAt(Key.Space, Key.LeftControl));

            Assert.Empty(trade.LeftItemListVM);
        }

        /// <summary>
        /// Round 164: a warehouse of yours has a limit, and the game's Done is grey while more lies
        /// in it. Its Enter does nothing then. The button has no reason of its own, but the screen
        /// writes one (InventoryLogic.CanPlayerCompleteTransaction, WorkshopsCampaignBehavior and
        /// Inventory.xml, read from the game's code, v1.5.7).
        /// </summary>
        [Fact]
        public void WhileAWarehouseIsTooFull_EnterSaysWhatTheScreenWrites()
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Warehouse, withAnotherParty: false);
            trade.OtherSideCapacityExceededText = "Warehouse Capacity Exceeded";
            var play = new ScreenInPlay(Descriptor(), trade, Log);
            Assert.Empty(play.SaidAtEnter());

            trade.IsDoneDisabled = true;
            Assert.Equal(new[] { "Warehouse Capacity Exceeded" }, play.SaidAtEnter());

            trade.OtherSideCapacityExceededText = null;
            Assert.Equal(new[] { "Done, disabled" }, play.SaidAtEnter());
        }

        /// <summary>A thing is put on from your own side. Moving it there buys nothing yet, and on most of these screens nothing is ever bought.</summary>
        [Fact]
        public void EquippingFromTheirSide_SaysToMoveItFirst()
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Trade, withAnotherParty: true);
            var play = new ScreenInPlay(Descriptor(), trade, Log);
            foreach (string row in new[] { "Filter", "Equipment set", "Equipping", "Parasemnos", "Grain" })
            {
                Assert.StartsWith(row, Assert.Single(play.SaidAt(Key.Down)));
            }

            Assert.Equal(new[] { "Move it to your side first, then equip it from your items." }, play.SaidAt(Key.U));
        }

        private static ScreenDescriptor Descriptor()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find("TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPInventoryVM")!;
        }

        /// <summary>The words that open the screen claim no purchase at Space either, and say the same whatever it was opened for.</summary>
        [Theory]
        [InlineData("Trade", true)]
        [InlineData("Loot", false)]
        [InlineData("Default", false)]
        public void TheOpeningWords_SaySpaceMovesOne(string usage, bool withAnotherParty)
        {
            var screen = new FakeTrade((InventoryMode)Enum.Parse(typeof(InventoryMode), usage), withAnotherParty);

            string opening = Descriptor().DynamicAttachHint!(screen, Log)!;

            Assert.Contains("Space moves one to the other side. Right takes one, Left gives one back. ", opening);
        }

        /// <summary>Round 158: one of the sides can be a stash or a warehouse of your own, and its goods are not "theirs".</summary>
        [Fact]
        public void TheOpeningOfATrade_SpeaksOfBothSides()
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Trade, withAnotherParty: true);

            string opening = Descriptor().DynamicAttachHint!(trade, Log)!;

            Assert.Contains("Up and down browse both sides. Space moves one to the other side. ", opening);
        }

        /// <summary>The game names the other side always. Where the name is missing, the mod says which side it is, and no more.</summary>
        [Fact]
        public void AnotherSideWithoutAName_IsTheOtherSide()
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Trade, withAnotherParty: true);
            trade.LeftInventoryOwnerName = string.Empty;

            Assert.Contains("The other side: 1 item", Rows(KnownScreens.CreateTradeSource(trade, Log)!));
        }

        private const string PileWarning =
            "Careful: the other side here is the discard pile; what you leave on it is destroyed when you confirm. ";

        /// <summary>
        /// Round 147: the pile was known by the English word in its name. With the game in German
        /// the opening words began with "Ablegen." and warned of nothing.
        /// </summary>
        [Theory]
        [InlineData("Discard")]
        [InlineData("Ablegen")]
        public void ThePileThatIsDestroyed_IsWarnedOf_InEveryLanguage(string name)
        {
            var screen = new FakeTrade(InventoryMode.Default, withAnotherParty: false) { LeftInventoryOwnerName = name };

            string opening = Descriptor().DynamicAttachHint!(screen, Log)!;

            Assert.StartsWith("Up and down browse. ", opening);
            Assert.Contains(PileWarning, opening);
        }

        /// <summary>Goods that were given to you lie on the same pile: the game names them, and what you leave there is gone as well.</summary>
        [Fact]
        public void GoodsGivenToYou_AreNamed_AndWarnedOfToo()
        {
            var screen = new FakeTrade(InventoryMode.Default, withAnotherParty: false) { LeftInventoryOwnerName = "Salvaged Goods" };
            screen.LeftItemListVM.Add(new FakeTradeItem("Grain", 12, 4));

            string opening = Descriptor().DynamicAttachHint!(screen, Log)!;

            Assert.StartsWith("Salvaged Goods. Up and down browse. ", opening);
            Assert.Contains(PileWarning, opening);
        }

        [Theory]
        [InlineData("Loot", false)]
        [InlineData("Stash", false)]
        [InlineData("Default", true)]
        [InlineData("Trade", true)]
        public void WhereTheOtherSideIsNoPile_ItIsNamed_AndNothingIsWarnedOf(string usage, bool withAnotherParty)
        {
            var screen = new FakeTrade((InventoryMode)Enum.Parse(typeof(InventoryMode), usage), withAnotherParty);

            string opening = Descriptor().DynamicAttachHint!(screen, Log)!;

            Assert.StartsWith("Parasemnos. ", opening);
            Assert.DoesNotContain("Careful", opening);
        }

        /// <summary>
        /// Round 147, the owner's choice: A takes everything from the other side and D gives
        /// everything, and the game says nothing at it. The words are those of the party screen,
        /// and they claim no purchase (round 149).
        /// </summary>
        [Theory]
        [InlineData("Trade", true, "All items given.")]
        [InlineData("Loot", false, "All items given.")]
        [InlineData("Default", false, "All items moved to the discard pile.")]
        [InlineData("Default", true, "All items given.")]
        public void TheGamesKeysThatMoveEverything_SayWhatTheyMoved(string usage, bool withAnotherParty, string fromYou)
        {
            FakeTrade trade = GrainOnBothSides((InventoryMode)Enum.Parse(typeof(InventoryMode), usage), withAnotherParty);
            var play = new ScreenInPlay(Descriptor(), trade, Log);

            Assert.Equal(new[] { "All items taken." }, play.SaidAtTheGames("ExecuteBuyAllItems"));
            Assert.Equal(new[] { "Nothing moved." }, play.SaidAtTheGames("ExecuteBuyAllItems"));
            Assert.Equal(new[] { fromYou }, play.SaidAtTheGames("ExecuteSellAllItems"));
        }

        /// <summary>Items are counted one by one, as the rows count them. What stays and could go by hand is counted too, and what cannot go at all is not.</summary>
        [Fact]
        public void WhereSomeItemsStayThatCouldGo_BothNumbersAreSaid()
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Trade, withAnotherParty: true);
            trade.RightItemListVM.Add(new FakeTradeItem("Hunting Bow", 190, 1) { Screen = trade, IsLocked = true });
            trade.RightItemListVM.Add(new FakeTradeItem("Family Banner", 0, 1) { Screen = trade, IsTransferable = false });
            var play = new ScreenInPlay(Descriptor(), trade, Log);

            Assert.Equal(new[] { "3 items given, 1 left." }, play.SaidAtTheGames("ExecuteSellAllItems"));

            trade.Fits = 12;
            Assert.Equal(new[] { "12 items taken, 31 left." }, play.SaidAtTheGames("ExecuteBuyAllItems"));
        }

        /// <summary>The game moves what its filter shows, and leaves the rest without a word: "all" is then all of that.</summary>
        [Fact]
        public void UnderAFilter_TheFilterIsNamed()
        {
            FakeTrade trade = GrainOnBothSides(InventoryMode.Loot, withAnotherParty: false);
            trade.LeftItemListVM[0].IsFiltered = true;
            trade.LeftItemListVM.Add(new FakeTradeItem("Hunting Bow", 190, 1) { Screen = trade });
            trade.ExecuteFilterShieldsAndRanged();
            var play = new ScreenInPlay(Descriptor(), trade, Log);

            Assert.Equal(new[] { "All items taken. Filter: Shields and ranged." }, play.SaidAtTheGames("ExecuteBuyAllItems"));
            Assert.Equal(40, Assert.Single(trade.LeftItemListVM).ItemCount);
        }

        /// <summary>40 on the other side and 3 of yours, which the game can move.</summary>
        private static FakeTrade GrainOnBothSides(InventoryMode usage, bool withAnotherParty)
        {
            var trade = new FakeTrade(usage, withAnotherParty);
            trade.LeftItemListVM.Add(new FakeTradeItem("Grain", 12, 40) { Screen = trade });
            trade.RightItemListVM.Add(new FakeTradeItem("Grain", 12, 3) { Screen = trade });
            return trade;
        }

        /// <summary>The screen as a player has it, with the cursor on a row.</summary>
        private ScreenInPlay OnTheRow(FakeTrade trade, int row)
        {
            var play = new ScreenInPlay(Descriptor(), trade, Log);
            for (int index = 0; index <= row; index++)
            {
                Assert.Single(play.SaidAt(Key.Down));
            }

            return play;
        }

        /// <summary>Everything said while an arrow is held for three seconds, through the mod's own key table, and as it is let go.</summary>
        private static string[] SaidWhileHeld(ScreenInPlay play, Key arrow, params Key[] with) => play.Said(() =>
        {
            const float Tenth = 0.1f;
            var keyboard = new FakeInputSource();
            NavigationHotkeys keys = KeyTables.Navigation(play.Keys, keyboard);
            keyboard.Hold(with);
            keyboard.Press(arrow);
            keys.Tick(Tenth);
            keyboard.Hold(arrow);
            for (int tenth = 0; tenth < 30; tenth++)
            {
                keyboard.Press();
                keys.Tick(Tenth);
            }

            keyboard.ReleaseAll();
            keys.Tick(Tenth);
        });

        /// <summary>What a press of Space on a row says.</summary>
        private static string Space(ListSource source, int row)
        {
            ActivationResult result = new ListNavigator(source).Activate(row);
            Assert.True(result.Speak);
            return result.Announcement;
        }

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
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal("Grain, cost 12, stock 40, very cheap here", source.TextAt(4));
            Assert.Equal("Grain, price 12, you have 3", source.TextAt(6));
            Assert.Equal("Hunting Bow, price 190, you have 1, sells at a big loss", source.TextAt(7));
        }

        /// <summary>
        /// The translation's sixth family (round 142): with the game's texts in German, the
        /// count on your side is German, from the mod's own file. The trader's side and the
        /// price keep their English words, which no family has taken on yet.
        /// </summary>
        [Fact]
        public void InGerman_YourItemsSayHowManyYouHave_InGerman()
        {
            var source = KnownScreens.CreateTradeSource(TradeWithGrainBothSides(), Log)!;

            using (SpokenLanguage.German())
            {
                Assert.Equal("Grain, cost 12, stock 40", source.TextAt(4));
                Assert.Equal("Grain, price 12, Ihr habt 3", source.TextAt(6));
                Assert.Equal("Hunting Bow, price 190, Ihr habt 1", source.TextAt(7));
            }
        }

        // The list layout: [0] filter row, [1] equipment set row, [2] equipping row,
        // [3] the other side's header, [4..] its items, your header, your items,
        // "Equipped: <name>" and twelve slots.
        [Fact]
        public void BothSidesBrowse_WithControlRowsHeadersAndTheirOwnWording()
        {
            var source = KnownScreens.CreateTradeSource(TradeWithGrainBothSides(), Log)!;

            Assert.Equal(21, source.Count());
            Assert.Equal("Filter: Everything, 1 of 6", source.TextAt(0));
            Assert.Equal("Equipment set: battle", source.TextAt(1));
            Assert.Equal("Equipping: Polmarc", source.TextAt(2));
            Assert.Equal("Parasemnos: 1 item", source.TextAt(3));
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
            Assert.Equal(RowMarks.Scale, source.MarksAt!(4)); // their grain, and no heading
        }

        /// <summary>
        /// Round 164: where no money changes hands nothing has a cost, and a pile has no stock. The
        /// other side was read in a market's words all the same: "Hog, cost 50, stock 2". The screen
        /// heads the number "Value" there, on both sides, and it is what the thing would fetch
        /// (InventoryList.xml, SPInventoryVM.CostText and InventoryLogic.GetCostOfItemRosterElement,
        /// read from the game's code, v1.5.7). An arrow's answer is the same row.
        /// </summary>
        [Theory]
        [InlineData("Default", false)]
        [InlineData("Default", true)]
        [InlineData("Loot", false)]
        [InlineData("Stash", false)]
        [InlineData("Warehouse", false)]
        public void WhereNothingIsTraded_ARowSaysTheValueByTheScreensWord(string usage, bool withAnotherParty)
        {
            FakeTrade screen = GrainOnBothSides((InventoryMode)Enum.Parse(typeof(InventoryMode), usage), withAnotherParty);
            ListSource source = KnownScreens.CreateTradeSource(screen, Log)!;

            Assert.Equal("Grain, Value: 12, count 40", source.TextAt(4));
            Assert.Equal("Grain, Value: 12, you have 3", source.TextAt(6));
            Assert.Equal("Grain, Value: 12, count 39", source.AdjustAt!(4, +1));
        }

        /// <summary>The pile and the loot sell nothing, so the heading counts items, and one is one (a log of round 149 had "Loot: 1 goods").</summary>
        [Theory]
        [InlineData(0, "Loot: 0 items")]
        [InlineData(1, "Loot: 1 item")]
        [InlineData(2, "Loot: 2 items")]
        public void TheOtherSidesHeading_CountsItems(int kinds, string expected)
        {
            var trade = new FakeTrade(InventoryMode.Loot, withAnotherParty: false) { LeftInventoryOwnerName = "Loot" };
            for (int kind = 0; kind < kinds; kind++)
            {
                trade.LeftItemListVM.Add(new FakeTradeItem("Grain " + kind, 12, 4));
            }

            Assert.Equal(expected, KnownScreens.CreateTradeSource(trade, Log)!.TextAt(3));
        }

        [Fact]
        public void TheEquippingRow_SwitchesCharactersThroughTheGameSelector()
        {
            var trade = TradeWithGrainBothSides();
            trade.CharacterList.ItemList.Add(new object()); // a companion
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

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
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal("No one else to equip.", source.AdjustAt!(2, +1));
            Assert.Equal(0, trade.CharacterList.NextCalls);
        }

        [Fact]
        public void RightOnTheirRow_BuysOne_AndLeftGivesOneBack()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.NotNull(source.AdjustAt!(4, +1));
            Assert.Equal(1, trade.LeftItemListVM[0].Bought);

            Assert.NotNull(source.AdjustAt!(4, -1));
            Assert.Equal(1, trade.LeftItemListVM[0].Sold);
        }

        /// <summary>Held, they go on (round 149, the owner's wish). The filter, the set and who is equipped are a press each.</summary>
        [Fact]
        public void TheGoodsOfBothSidesGoOnWhileHeld_AndNoOtherRow()
        {
            ListSource source = KnownScreens.CreateTradeSource(TradeWithGrainBothSides(), Log)!;

            Assert.Equal(
                new[] { 4, 6, 7 }.Select(row => Spoken(source)[row]),
                RowsThatGoOn(source));
        }

        [Fact]
        public void LeftOnTheirRow_WithNoneOfYourOwn_RefusesHonestly()
        {
            var trade = TradeWithGrainBothSides();
            trade.RightItemListVM.Clear();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal("You have none to give back.", source.AdjustAt!(4, -1));
            Assert.Equal(0, trade.LeftItemListVM[0].Sold);
        }

        [Fact]
        public void YourRow_SellsOnSpaceAndLeft_AndBuysBackOnRightOnlyWhenTheyStockIt()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            new ListNavigator(source).Activate(6); // Space on your grain: sell one
            Assert.Equal(1, trade.RightItemListVM[0].Sold);
            Assert.NotNull(source.AdjustAt!(6, -1)); // Left: sell one more
            Assert.Equal(2, trade.RightItemListVM[0].Sold);
            Assert.NotNull(source.AdjustAt!(6, +1)); // Right: buy one back (they stock grain)
            Assert.Equal(1, trade.RightItemListVM[0].Bought);

            // The bow is yours alone: nothing to buy back.
            Assert.Equal("None on the other side.", source.AdjustAt!(7, +1));
            Assert.Equal(0, trade.RightItemListVM[1].Bought);
        }

        [Fact]
        public void EquippingANonCivilianItemInTheCivilianSet_RefusesBeforeTheGameSilentlyWould()
        {
            // The game's own equip gate (IsItemEquipmentPossible) no-ops on set
            // mismatches — round 66: "Equipped Hunting Bow." spoke over a refusal.
            var trade = TradeWithGrainBothSides();
            trade.IsCivilianMode = true;
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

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
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal("Filter: Weapons", source.AdjustAt!(0, +1));
            Assert.Equal(1, trade.FilterWeaponsCalls);
            Assert.Equal("Filter: Everything", source.AdjustAt!(0, -1));
            Assert.Equal(1, trade.FilterNoneCalls);
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn() =>
            AssertEveryRowHasAnIdentityOfItsOwn(KnownScreens.CreateTradeSource(TradeWithGrainBothSides(), Log)!);

        // Round 130, by the owner's word: the cursor stays where its row was. The game
        // takes a row away at once when its last one is taken or given (ProcessBuyItem
        // and ProcessSellItem run ExecuteRemoveZeroCounts, read from the game's code,
        // v1.5.7). Found by its place, the cursor then stood on the row that moved up,
        // and Left, Right and Space acted on it unheard.
        [Fact]
        public void WhenTheLastOneIsTaken_TheCursorStaysWhereTheRowWas()
        {
            var trade = new FakeTrade();
            trade.CharacterList.ItemList.Add(new object());
            trade.LeftItemListVM.Add(new FakeTradeItem("Grain", 12, 40));
            var shawl = new FakeTradeItem("Shawl", 182, 1);
            trade.LeftItemListVM.Add(shawl);
            trade.LeftItemListVM.Add(new FakeTradeItem("Scarf", 306, 3));
            var source = KnownScreens.CreateTradeSource(trade, Log)!;
            var navigator = new ListNavigator(source);
            Assert.True(navigator.TryFocusIndex(5));
            Assert.Equal("Shawl, cost 182, stock 1, 6 of 21", navigator.ReadCurrent());

            Assert.NotNull(source.AdjustAt!(navigator.CurrentIndex, +1));
            Assert.Equal(1, shawl.Bought);
            // What the game does with the last one: its row goes, and the item comes to your side.
            trade.LeftItemListVM.Remove(shawl);
            trade.RightItemListVM.Add(new FakeTradeItem("Shawl", 150, 1));

            Assert.Equal(-1, navigator.CurrentIndex);
            Assert.Equal("Scarf, cost 306, stock 3, 6 of 21", navigator.MoveNext());
        }

        // Round 147: the other side's goods stand above yours. The last one of a kind that it
        // did not have opens a row there, so everything below the gap moves down by one.
        [Fact]
        public void WhenYourLastOneGoesToThem_DownReadsYourNextItem()
        {
            foreach (bool down in new[] { true, false })
            {
                var trade = TradeWithGrainBothSides();
                FakeTradeItem bow = trade.RightItemListVM[1];
                trade.RightItemListVM.Insert(2, new FakeTradeItem("Saddle", 90, 2));
                var navigator = new ListNavigator(KnownScreens.CreateTradeSource(trade, Log)!);
                Assert.True(navigator.TryFocusIndex(7));
                Assert.Equal("Hunting Bow, price 190, you have 1, 8 of 22", navigator.ReadCurrent());

                trade.RightItemListVM.Remove(bow);
                trade.LeftItemListVM.Add(new FakeTradeItem("Hunting Bow", 210, 1));

                Assert.Equal(-1, navigator.CurrentIndex);
                Assert.Equal(
                    down ? "Saddle, price 90, you have 2, 9 of 22" : "Grain, price 12, you have 3, 8 of 22",
                    down ? navigator.MoveNext() : navigator.MovePrevious());
            }
        }

        [Fact]
        public void WhenARowAboveLeaves_TheCursorStaysOnItsOwnRow()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;
            var navigator = new ListNavigator(source);
            Assert.True(navigator.TryFocusIndex(6));
            Assert.Equal("Grain, price 12, you have 3, 7 of 21", navigator.ReadCurrent());

            trade.LeftItemListVM.Clear();

            Assert.Equal("Grain, price 12, you have 3, 6 of 20", navigator.ReadCurrent());
        }

        // The game makes every row anew after a reset (AfterReset runs InitializeInventory,
        // read from the game's code, v1.5.7). The cursor knows its row by the game's own id
        // of the item and its quality, not by the row the game made.
        [Fact]
        public void WhenTheGameMakesTheRowsAnew_TheCursorKeepsItsItem()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;
            var navigator = new ListNavigator(source);
            Assert.True(navigator.TryFocusIndex(7));
            Assert.Equal("Hunting Bow, price 190, you have 1, 8 of 21", navigator.ReadCurrent());

            trade.RightItemListVM.Clear();
            trade.RightItemListVM.Add(new FakeTradeItem("Hunting Bow", 190, 1));
            trade.RightItemListVM.Add(new FakeTradeItem("Grain", 12, 3));

            Assert.Equal("Hunting Bow, price 190, you have 1, 7 of 21", navigator.ReadCurrent());
        }

        [Fact]
        public void TheRowsThatAreNoItem_KeepTheirPlaceByName()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;
            var navigator = new ListNavigator(source);
            Assert.True(navigator.TryFocusIndex(9));
            Assert.Equal("Head: empty, 10 of 21", navigator.ReadCurrent());

            trade.LeftItemListVM.Clear();

            Assert.Equal("Head: empty, 9 of 20", navigator.ReadCurrent());
            Assert.True(navigator.TryFocusIndex(4));
            Assert.Equal("Your items: 2, heading, 5 of 20", navigator.ReadCurrent());
            trade.LeftItemListVM.Add(new FakeTradeItem("Grain", 12, 40));
            trade.RightItemListVM.Add(new FakeTradeItem("Shawl", 150, 1));
            Assert.Equal("Your items: 3, heading, 6 of 22", navigator.ReadCurrent());
            Assert.True(navigator.TryFocusIndex(2));
            trade.CurrentCharacterName = "Someone";
            Assert.Equal("Equipping: Someone, 3 of 22", navigator.ReadCurrent());
        }

        // Round 130: the row named Armors where the game showed Shields and ranged, and
        // the other way round. The game numbers its filters in the order of its buttons
        // (Inventory.xml, read from the game, v1.5.7).
        [Fact]
        public void TheFilterRow_NamesTheFilterTheGameShows()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            trade.ExecuteFilterShieldsAndRanged();
            Assert.Equal("Filter: Shields and ranged, 3 of 6", source.TextAt(0));
            trade.ExecuteFilterArmors();
            Assert.Equal("Filter: Armors, 4 of 6", source.TextAt(0));
        }

        [Fact]
        public void TheFilterRow_StepsInTheOrderOfTheGameButtons()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal("Filter: Weapons", source.AdjustAt!(0, +1));
            Assert.Equal("Filter: Shields and ranged", source.AdjustAt!(0, +1));
            Assert.Equal("ExecuteFilterShieldsAndRanged", trade.LastFilter);
            Assert.Equal("Filter: Armors", source.AdjustAt!(0, +1));
            Assert.Equal("ExecuteFilterArmors", trade.LastFilter);
            Assert.Equal("Filter: Mounts", source.AdjustAt!(0, +1));
            Assert.Equal("Filter: Miscellaneous", source.AdjustAt!(0, +1));
            Assert.Equal("Filter: Everything", source.AdjustAt!(0, +1));
            Assert.Equal("ExecuteFilterNone", trade.LastFilter);
        }

        // Round 137: the cases that breaking the moved code on purpose found untested.
        [Fact]
        public void AFilterNumberTheGameDoesNotHave_StillReadsAsTheFilterRow()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            trade.ActiveFilterIndex = 6;
            Assert.StartsWith("Filter: ", source.TextAt(0));
            trade.ActiveFilterIndex = -1;
            Assert.StartsWith("Filter: ", source.TextAt(0));
        }

        [Fact]
        public void TheEquipmentSetRow_StepsThroughTheGamesThreeSets()
        {
            var trade = TradeWithGrainBothSides();
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal("Equipment set: civilian", source.AdjustAt!(1, +1));
            Assert.Equal("Equipment set: civilian", source.TextAt(1));
            Assert.Equal("Equipment set: stealth", source.AdjustAt!(1, +1));
            Assert.Equal("Equipment set: stealth", source.TextAt(1));
            Assert.Equal("Equipment set: battle", source.AdjustAt!(1, +1));
            Assert.Equal("Equipment set: stealth", source.AdjustAt!(1, -1));
        }

        [Fact]
        public void AnEmptySlot_HasNoItemForPeriodOrU_AndAWornOneHasItsOwn()
        {
            var trade = TradeWithGrainBothSides();
            var cap = new FakeTradeItem("Leather Cap", 30, 1);
            trade.CharacterHelmSlot = cap;
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal("Head: Leather Cap", source.TextAt(9));
            Assert.Same(cap, source.ItemAt!(9));
            Assert.Equal("Cape: empty", source.TextAt(10));
            Assert.Null(source.ItemAt!(10));
        }

        /// <summary>
        /// Round 164: the screen has the character's skills over a small picture beside them
        /// (Inventory.xml, v1.5.7), and Period on the row that names the character said "No
        /// details." U puts nothing on there: it is no item.
        /// </summary>
        [Fact]
        public void PeriodOnWhomYouEquip_ReadsTheirSkills_AndUDoesNothingThere()
        {
            var trade = TradeWithGrainBothSides();
            trade.CurrentCharacterSkillsTooltip = new FakeBasicTooltip(() => new List<object>
            {
                new FakeTooltipRow($"{trade.CurrentCharacterName}'s Skills", string.Empty, title: true),
                new FakeTooltipRow(string.Empty, string.Empty),
                new FakeTooltipRow("One Handed", "45"),
                new FakeTooltipRow("Two Handed", "0"),
            });
            var play = new ScreenInPlay(Descriptor(), trade, Log);

            play.SaidAt(Key.Down);
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { "Equipping: Polmarc, 3 of 21" }, play.SaidAt(Key.Down));
            Assert.Equal(new[] { "Polmarc's Skills. One Handed: 45. Two Handed: 0" }, play.SaidAt(Key.Period));
            Assert.Empty(play.SaidAt(Key.U));

            trade.CurrentCharacterSkillsTooltip = null;
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
        }

        /// <summary>
        /// Round 147: a row that Space moves nothing of says so. Ctrl plus Space took a worn
        /// thing off until then, so a slot that holds one names the key that still does.
        /// </summary>
        [Fact]
        public void WhereSpaceMovesNothing_TheRowSaysSo()
        {
            var trade = TradeWithGrainBothSides();
            trade.CharacterHelmSlot = new FakeTradeItem("Leather Cap", 30, 1);
            var navigator = new ListNavigator(KnownScreens.CreateTradeSource(trade, Log)!);

            Assert.All(
                new[] { 0, 1, 2, 3, 5, 8, 10 },
                row => Assert.Equal("No action here.", navigator.Activate(row).Announcement));
            Assert.Equal("U unequips it.", navigator.Activate(9).Announcement);
        }

        /// <summary>
        /// Round 155, the owner's answers: such a row is the item's name, for its screen shows
        /// neither the count nor the price there (InventoryItemTuple.xml, read from the game's
        /// files, v1.5.7), and the reason is the game's own, from the hint of the item's arrow.
        /// </summary>
        [Fact]
        public void ARowTheGameCannotMove_IsTheItemsName_AndTheGamesReason()
        {
            var trade = TradeWithGrainBothSides();
            trade.RightItemListVM[1].IsTransferable = false;
            trade.RightItemListVM[1].ProfitType = 2;
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.True(source.IsDisabledAt(7));
            Assert.Equal("Hunting Bow", source.TextAt(7));
            Assert.Equal("This item cannot be traded or discarded", source.DisabledReasonAt!(7));
            Assert.False(source.IsDisabledAt(6));
            Assert.Equal("Grain, price 12, you have 3", source.TextAt(6));
        }

        /// <summary>
        /// Round 154, from the owner's log: in a warehouse, which takes trade goods alone, Left on
        /// a pair of shoes read the row again without its "disabled", and nothing had moved. The
        /// game moves nothing that cannot be traded either way (SPInventoryVM.ProcessSellItem and
        /// ProcessBuyItem, read from the game's code, v1.5.7). Both arrows answer as Space does,
        /// and nothing is pressed.
        /// </summary>
        [Fact]
        public void ARowTheGameCannotMove_AnswersBothArrowsAsSpaceDoes()
        {
            var trade = TradeWithGrainBothSides();
            trade.LeftItemListVM[0].IsTransferable = false;
            trade.RightItemListVM[1].IsTransferable = false;
            var source = KnownScreens.CreateTradeSource(trade, Log)!;
            var navigator = new ListNavigator(source);

            Assert.Equal("Hunting Bow, disabled: This item cannot be traded or discarded", navigator.Activate(7).Announcement);
            Assert.Equal("Hunting Bow, disabled: This item cannot be traded or discarded", source.AdjustAt!(7, -1));
            Assert.Equal("Hunting Bow, disabled: This item cannot be traded or discarded", source.AdjustAt!(7, +1));
            Assert.Equal("Grain, disabled: This item cannot be traded or discarded", navigator.Activate(4).Announcement);
            Assert.Equal("Grain, disabled: This item cannot be traded or discarded", source.AdjustAt!(4, +1));
            Assert.Equal("Grain, disabled: This item cannot be traded or discarded", source.AdjustAt!(4, -1));
            Assert.Equal(0, trade.RightItemListVM[1].Sold + trade.RightItemListVM[1].Bought);
            Assert.Equal(0, trade.LeftItemListVM[0].Sold + trade.LeftItemListVM[0].Bought);
        }

        [Fact]
        public void EquippingANonStealthItemInTheStealthSet_Refuses()
        {
            var trade = TradeWithGrainBothSides();
            trade.IsStealthMode = true;
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            string? refusal = source.AlternateAt!(7); // your Hunting Bow
            Assert.NotNull(refusal);
            Assert.StartsWith("Hunting Bow cannot go in the stealth set", refusal);

            trade.RightItemListVM[1].IsStealthItem = true;
            Assert.Null(source.AlternateAt!(7));
        }

        [Fact]
        public void ARowTheGamesFilterHides_IsNotRead_AndItsHeadingCountsWhatShows()
        {
            var trade = TradeWithGrainBothSides();
            trade.RightItemListVM[1].IsFiltered = true;
            var source = KnownScreens.CreateTradeSource(trade, Log)!;

            Assert.Equal(20, source.Count());
            Assert.Equal("Your items: 1", source.TextAt(5));
            Assert.Equal("Grain, price 12, you have 3", source.TextAt(6));
            Assert.Equal("Equipped: Polmarc", source.TextAt(7));
        }
    }
}
