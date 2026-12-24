using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The Forge tab's weapon. What a press changes is said by the test that presses it; the
    /// game's own rule that a newly chosen piece stands at its normal size is kept here (read
    /// from the game's code, v1.5.7).
    /// </summary>
    [StandsFor(SmithyTypes.Design + "WeaponDesignVM")]
    internal sealed class FakeWeaponDesign
    {
        [OnlyInTheFake]
        private readonly FakeSmithy _smithy;

        public FakeWeaponDesign(FakeSmithy smithy)
        {
            _smithy = smithy;
            CraftingHistory = new FakeCraftingHistory(this);
        }

        public string ChooseOrderText { get; set; } = "Orders (6)";

        public string ChooseWeaponTypeText { get; set; } = "Free Build";

        public string CurrentCraftedWeaponTypeText { get; set; } = "One Handed Sword";

        public string CurrentCraftedWeaponTemplateId { get; set; } = "OneHandedSword";

        public bool IsInOrderMode => ActiveCraftingOrder != null;

        public bool IsInFreeMode => ActiveCraftingOrder == null;

        public bool IsOrderButtonActive { get; set; } = true;

        public FakeBasicTooltip OrderDisabledReasonHint { get; set; } = new FakeBasicTooltip(() => "Cannot complete any orders.");

        public FakeOrder? ActiveCraftingOrder { get; set; }

        public bool ShowOnlyUnlockedPieces { get; set; }

        public FakeHint ShowOnlyUnlockedPiecesHint { get; } = new FakeHint("Show only unlocked pieces");

        public List<FakeTierFilter> TierFilters { get; } = new List<FakeTierFilter>();

        public List<FakePieceList> PieceLists { get; } = new List<FakePieceList>();

        public int BladeSize { get; set; }

        public int GuardSize { get; set; }

        public int HandleSize { get; set; }

        public int PommelSize { get; set; }

        public List<FakeItemFlag> WeaponFlagIconsList { get; } = new List<FakeItemFlag>();

        /// <summary>
        /// The uses of the weapon. The game sets the index to the first one while the list is empty,
        /// so the selector has no choice yet, and then marks the first use itself
        /// (RefreshAlternativeUsageList and TrySetSecondaryUsageIndex, read from the game's code,
        /// v1.5.7). The selector leaves that mark on when another use is chosen. A click takes it off.
        /// </summary>
        public FakeSelector<FakeUsage> SecondaryUsageSelector { get; } = new FakeSelector<FakeUsage> { SelectedIndex = 0 };

        public List<FakeDesignProperty> PrimaryPropertyList { get; } = new List<FakeDesignProperty>();

        public string CurrentDifficultyText { get; set; } = "Difficulty: 50";

        public string CurrentOrderDifficultyText { get; set; } = "Order Difficulty: 80";

        public string CurrentCraftingSkillValueText { get; set; } = "Smithing: 35";

        public FakeBasicTooltip DifficultyExplanationHint { get; } = new FakeBasicTooltip(() => "Smithing Difficulty");

        public string MissingPropertyWarningText { get; set; } = string.Empty;

        public FakeHint RandomizeHint { get; } = new FakeHint("Randomize");

        public FakeHint UndoHint { get; } = new FakeHint("Undo");

        public FakeHint RedoHint { get; } = new FakeHint("Redo");

        public FakeOrderPopup CraftingOrderPopup { get; } = new FakeOrderPopup();

        public FakeTypePopup WeaponClassSelectionPopup { get; } = new FakeTypePopup();

        public FakeCraftingHistory CraftingHistory { get; }

        public bool IsInFinalCraftingStage { get; set; }

        public FakeCraftingResult? CraftingResultPopup { get; set; }

        [OnlyInTheFake]
        public int Refreshed { get; private set; }

        [OnlyInTheFake]
        public Action OrdersTabOpened { get; set; } = () => { };

        [OnlyInTheFake]
        public Action FreeBuildOpened { get; set; } = () => { };

        [OnlyInTheFake]
        public Action Randomized { get; set; } = () => { };

        [OnlyInTheFake]
        public FakePieceList AddPieces(string kind, params string[] names)
        {
            var list = new FakePieceList(kind);
            foreach (string name in names)
            {
                list.Add(name);
            }

            list.Pieces[0].ExecuteSelect();
            PieceLists.Add(list);
            return list;
        }

        [OnlyInTheFake]
        public void SetNumber(string label, string value)
        {
            FakeDesignProperty? property = PrimaryPropertyList.Find(candidate => candidate.PropertyLbl == label);
            if (property == null)
            {
                PrimaryPropertyList.Add(property = new FakeDesignProperty(label));
            }

            property.PropertyValueText = value;
        }

        public void ExecuteToggleShowOnlyUnlockedPieces() => ShowOnlyUnlockedPieces = !ShowOnlyUnlockedPieces;

        public void ExecuteOpenOrdersTab() => OrdersTabOpened();

        public void ExecuteOpenFreeBuildTab() => FreeBuildOpened();

        public void ExecuteOpenOrderPopup() => CraftingOrderPopup.IsVisible = true;

        public void ExecuteOpenWeaponClassSelectionPopup() => WeaponClassSelectionPopup.IsVisible = true;

        public void ExecuteRandomize() => Randomized();

        public void ExecuteUndo()
        {
        }

        public void ExecuteRedo()
        {
        }

        public void RefreshItem() => Refreshed++;
    }

    [StandsFor(SmithyTypes.Design + "TierFilterTypeVM")]
    internal sealed class FakeTierFilter
    {
        [OnlyInTheFake]
        private readonly List<FakeTierFilter> _all;

        public FakeTierFilter(string name, List<FakeTierFilter> all)
        {
            TierName = name;
            _all = all;
        }

        public string TierName { get; }

        public bool IsSelected { get; set; }

        /// <summary>With "All", the game marks all six as chosen.</summary>
        public void ExecuteSelectTier() => _all.ForEach(filter => filter.IsSelected = filter == this || this == _all[0]);
    }

    /// <summary>One kind of piece with its cards.</summary>
    [StandsFor(SmithyTypes.Design + "CraftingPieceListVM")]
    internal sealed class FakePieceList
    {
        public FakePieceList(string kind)
        {
            PieceType = kind;
        }

        public string PieceType { get; }

        public bool IsEnabled { get; set; } = true;

        public bool HasNewlyUnlockedPieces { get; set; }

        public List<FakePiece> Pieces { get; } = new List<FakePiece>();

        public FakePiece? SelectedPiece { get; set; }

        [OnlyInTheFake]
        public FakePiece Add(string name, int tier = 1, float length = 0f)
        {
            var piece = new FakePiece($"{PieceType}{Pieces.Count}", name, tier, length, chosen => SelectedPiece = chosen);
            Pieces.Add(piece);
            return piece;
        }
    }

    [StandsFor(SmithyTypes.Design + "CraftingPieceVM")]
    internal sealed class FakePiece
    {
        [OnlyInTheFake]
        private readonly Action<FakePiece> _choose;

        public FakePiece(string id, string name, int tier, float length, Action<FakePiece> choose)
        {
            CraftingPiece = new FakeDesignElement(id, name, length);
            Tier = tier;
            _choose = choose;
        }

        public FakeDesignElement CraftingPiece { get; }

        public int Tier { get; }

        public bool PlayerHasPiece { get; set; } = true;

        public bool IsNewlyUnlocked { get; set; }

        public bool IsEmpty { get; set; }

        public bool IsFilteredOut { get; set; }

        /// <summary>What the game changes when this card is chosen.</summary>
        [OnlyInTheFake]
        public Action Taken { get; set; } = () => { };

        public void ExecuteSelect()
        {
            IsNewlyUnlocked = false;
            _choose(this);
            Taken();
        }
    }

    [StandsFor("TaleWorlds.Core.WeaponDesignElement")]
    internal sealed class FakeDesignElement
    {
        public FakeDesignElement(string id, string name, float length)
        {
            CraftingPiece = new FakeCraftingPiece(id, name, length);
        }

        public FakeCraftingPiece CraftingPiece { get; }
    }

    [StandsFor("TaleWorlds.Core.CraftingPiece")]
    internal sealed class FakeCraftingPiece
    {
        public FakeCraftingPiece(string id, string name, float length)
        {
            StringId = id;
            Name = new FakeTextObject(name);
            Length = length;
        }

        public string StringId { get; }

        public FakeTextObject Name { get; }

        public float Length { get; }
    }

    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.ItemFlagVM")]
    internal sealed class FakeItemFlag
    {
        public FakeItemFlag(string words)
        {
            Hint = new FakeHint(words);
        }

        public FakeHint Hint { get; }
    }

    /// <summary>One use of a weapon: a choice that a click gives to its selector.</summary>
    [StandsFor(SmithyTypes.Root + "CraftingSecondaryUsageItemVM")]
    internal sealed class FakeUsage : FakeSelectorItem
    {
        private readonly FakeSelector<FakeUsage> _parentSelector;

        public FakeUsage(string name, int index, FakeSelector<FakeUsage> parentSelector)
            : base(name)
        {
            SelectorIndex = index;
            _parentSelector = parentSelector;
        }

        public int SelectorIndex { get; }

        [OnlyInTheFake]
        public Action Taken { get; set; } = () => { };

        public void ExecuteSelect()
        {
            _parentSelector.SelectedIndex = SelectorIndex;
            Taken();
        }
    }

    /// <summary>How a test fills the list of a weapon's uses, and what it does when the game chooses one.</summary>
    internal static class WeaponUses
    {
        /// <summary>One more use at the end. It comes marked where the selector's index waits for it, as on the Forge tab.</summary>
        public static FakeUsage Add(this FakeSelector<FakeUsage> uses, string name)
        {
            int index = uses.ItemList.Count;
            var use = new FakeUsage(name, index, uses) { IsSelected = index == uses.SelectedIndex };
            uses.ItemList.Add(use);
            return use;
        }

        public static void Choose(this FakeSelector<FakeUsage> uses, FakeUsage use) => uses.SelectedIndex = use.SelectorIndex;
    }

    [StandsFor(SmithyTypes.Root + "CraftingListPropertyItem")]
    internal sealed class FakeDesignProperty
    {
        public FakeDesignProperty(string label)
        {
            PropertyLbl = label;
        }

        public string PropertyLbl { get; }

        public string PropertyValueText { get; set; } = string.Empty;

        public string TargetValueText { get; set; } = string.Empty;

        public float PropertyValue { get; set; }

        public float TargetValue { get; set; }

        public bool HasValidTarget => TargetValue > 0f;

        public bool IsExceedingBeneficial { get; set; } = true;

        public bool IsValidForUsage { get; set; } = true;
    }

    [StandsFor(SmithyTypes.Order + "CraftingOrderPopupVM")]
    internal sealed class FakeOrderPopup
    {
        public bool IsVisible { get; set; }

        public int QuestType { get; set; }

        public string OrderCountText { get; set; } = "Orders (6)";

        public List<FakeOrder> CraftingOrders { get; } = new List<FakeOrder>();

        public void ExecuteCloseWithoutSelection() => IsVisible = false;
    }

    [StandsFor(SmithyTypes.Order + "CraftingOrderItemVM")]
    internal sealed class FakeOrder
    {
        public FakeOrder(string type, string owner, int price)
        {
            OrderWeaponType = type;
            OrderOwnerData = new FakeHeroVM(owner);
            OrderPrice = price;
        }

        public object CraftingOrder { get; set; } = new object();

        public string OrderWeaponType { get; }

        public FakeHeroVM OrderOwnerData { get; }

        public List<FakeWeaponAttribute> WeaponAttributes { get; } = new List<FakeWeaponAttribute>();

        public string OrderDifficultyLabelText { get; } = "Difficulty:";

        public string OrderDifficultyValueText { get; set; } = "50";

        public bool IsDifficultySuitableForHero { get; set; } = true;

        public int OrderPrice { get; }

        public bool IsQuestOrder { get; set; }

        public bool IsEnabled { get; set; } = true;

        public FakeBasicTooltip DisabledReasonHint { get; set; } = new FakeBasicTooltip(() => "Can not be crafted.");

        [OnlyInTheFake]
        public Action Taken { get; set; } = () => { };

        public void ExecuteSelectOrder() => Taken();
    }

    [StandsFor(SmithyTypes.Design + "WeaponAttributeVM")]
    internal sealed class FakeWeaponAttribute
    {
        public FakeWeaponAttribute(string text)
        {
            AttributeFieldText = text;
        }

        public string AttributeFieldText { get; }
    }

    [StandsFor(SmithyTypes.Design + "WeaponClassSelectionPopupVM")]
    internal sealed class FakeTypePopup
    {
        public bool IsVisible { get; set; }

        public string PopupHeader { get; set; } = "Choose What to Craft";

        public List<FakeWeaponClass> WeaponClasses { get; } = new List<FakeWeaponClass>();
    }

    [StandsFor(SmithyTypes.Design + "WeaponClassVM")]
    internal sealed class FakeWeaponClass
    {
        public FakeWeaponClass(string name, string id, int unlocked)
        {
            TemplateName = name;
            WeaponType = id;
            UnlockedPiecesCount = unlocked;
        }

        public string TemplateName { get; }

        public string WeaponType { get; }

        public string UnlockedPiecesLabelText { get; } = "Unlocked Parts:";

        public int UnlockedPiecesCount { get; }

        public bool HasNewlyUnlockedPieces { get; set; }

        public bool IsSelected { get; set; }

        [OnlyInTheFake]
        public Action Taken { get; set; } = () => { };

        public void ExecuteSelect() => Taken();
    }

    /// <summary>The designs forged before: a click chooses one, and Done puts it on the anvil.</summary>
    [StandsFor(SmithyTypes.Design + "CraftingHistoryVM")]
    internal sealed class FakeCraftingHistory
    {
        [OnlyInTheFake]
        private readonly FakeWeaponDesign _design;

        public FakeCraftingHistory(FakeWeaponDesign design)
        {
            _design = design;
        }

        public bool IsVisible { get; set; }

        public string TitleText { get; } = "Crafting History";

        public bool HasItemsInHistory => CraftingHistory.Count > 0;

        public FakeHint HistoryDisabledHint { get; } = new FakeHint("There are no available items in history");

        public List<FakeOldDesign> CraftingHistory { get; } = new List<FakeOldDesign>();

        public FakeOldDesign? SelectedDesign { get; set; }

        [OnlyInTheFake]
        public FakeOldDesign Add(string name, string type, Action taken)
        {
            var design = new FakeOldDesign(name, type, taken, chosen => SelectedDesign = chosen);
            CraftingHistory.Add(design);
            return design;
        }

        public void ExecuteOpen() => IsVisible = true;

        public void ExecuteDone()
        {
            SelectedDesign!.Taken();
            IsVisible = false;
        }
    }

    [StandsFor(SmithyTypes.Design + "WeaponDesignSelectorVM")]
    internal sealed class FakeOldDesign
    {
        [OnlyInTheFake]
        private readonly Action<FakeOldDesign> _choose;

        public FakeOldDesign(string name, string type, Action taken, Action<FakeOldDesign> choose)
        {
            Name = name;
            WeaponTypeCode = type;
            Taken = taken;
            _choose = choose;
        }

        public string Name { get; }

        public string WeaponTypeCode { get; }

        public FakeBasicTooltip Hint { get; } = new FakeBasicTooltip(() => "Swing Speed: 94");

        [OnlyInTheFake]
        public Action Taken { get; }

        public void ExecuteSelect() => _choose(this);
    }

    /// <summary>The window with the finished weapon.</summary>
    [StandsFor(SmithyTypes.Design + "WeaponDesignResultPopupVM")]
    internal sealed class FakeCraftingResult
    {
        public string WeaponCraftedText { get; } = "Weapon Crafted!";

        public string ItemName { get; set; } = "Balanced Crafted One Handed Sword";

        public bool IsInOrderMode { get; set; }

        public string OrderResultText { get; set; } = string.Empty;

        public string OrderOwnerRemarkText { get; set; } = string.Empty;

        public int CraftedWeaponFinalWorth { get; set; }

        public FakeSelector<FakeUsage> SecondaryUsageSelector { get; } = new FakeSelector<FakeUsage>();

        public List<FakeItemFlag> WeaponFlagIconsList { get; } = new List<FakeItemFlag>();

        public List<FakeResultProperty> DesignResultPropertyList { get; } = new List<FakeResultProperty>();

        public string DoneLbl { get; } = "Done";

        public bool CanConfirm { get; set; } = true;

        public FakeHint ConfirmDisabledReasonHint { get; } = new FakeHint("Item name should be between 3 and 50 characters.");

        [OnlyInTheFake]
        public int Finished { get; private set; }

        /// <summary>What the game does at Done: the window closes, and the next work is on the anvil.</summary>
        [OnlyInTheFake]
        public Action WindowLeft { get; set; } = () => { };

        public void ExecuteFinalizeCrafting()
        {
            Finished++;
            WindowLeft();
        }
    }

    [StandsFor(SmithyTypes.Design + "WeaponDesignResultPropertyItemVM")]
    internal sealed class FakeResultProperty
    {
        public FakeResultProperty(string label, float value, float change = 0f)
        {
            PropertyLbl = label;
            InitialValue = value;
            ChangeAmount = change;
        }

        public string PropertyLbl { get; }

        public float InitialValue { get; }

        public float ChangeAmount { get; }

        /// <summary>What the client of an order wants; 0 without one.</summary>
        public float TargetValue { get; set; }

        public FakeHint OrderRequirementTooltip { get; } = new FakeHint();

        public bool HasBenefit { get; set; }

        public bool ShowFloatingPoint { get; set; }
    }
}
