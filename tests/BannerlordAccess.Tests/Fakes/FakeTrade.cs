using System;
using System.Collections.Generic;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>One row of the inventory screen: an item, what it costs there and how many of it one side has.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPItemVM")]
    internal sealed class FakeTradeItem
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
    internal enum InventorySide
    {
        OtherInventory,
        PlayerInventory,
    }

    /// <summary>What the game opened the screen for (InventoryScreenHelper.InventoryMode).</summary>
    internal enum InventoryMode
    {
        Default,
        Trade,
        Loot,
        Stash,
        Warehouse,
    }

    /// <summary>The goods behind the screen: whose the other side is, where it is a party's or a market's.</summary>
    [StandsFor("TaleWorlds.CampaignSystem.Inventory.InventoryLogic")]
    internal sealed class FakeInventoryLogic
    {
        public object? OtherParty { get; set; }
    }

    [StandsFor("TaleWorlds.Core.ViewModelCollection.Selector.SelectorVM`1")]
    internal sealed class FakeCharacterSelector
    {
        public List<object> ItemList { get; } = new List<object>();

        [OnlyInTheFake]
        public int NextCalls { get; private set; }

        [OnlyInTheFake]
        public int PreviousCalls { get; private set; }

        public void ExecuteSelectNextItem() => NextCalls++;

        public void ExecuteSelectPreviousItem() => PreviousCalls++;
    }

    /// <summary>
    /// The inventory screen as the game keeps it, whatever it was opened for: the two sides and
    /// what moves between them, the filter, the set of equipment and what the chosen character
    /// wears (SPInventoryVM, read from the game's code, v1.5.7).
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPInventoryVM")]
    internal sealed class FakeTrade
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
}
