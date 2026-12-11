using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions.Adapters;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The smithy's Forge tab: the work on the anvil, its pieces with their sizes, and what
    /// comes of them. Whatever changes the weapon runs through Change, which reads the weapon
    /// before and after and says what became different. The game's own change events carry
    /// numbers from in between, so nothing here speaks from them.
    /// </summary>
    internal sealed partial class SmithyScreen
    {
        /// <summary>Where the screen's slider ends, both ways. The game's own setter takes any number.</summary>
        private const int LargestSize = 10;

        private const string PieceName = "CraftingPiece.CraftingPiece.Name";

        private object? Design => Read(_smithy, "WeaponDesign");

        private bool HasOrder => Is(_smithy, "WeaponDesign.IsInOrderMode");

        /// <summary>The kinds of piece that this weapon type has.</summary>
        private IEnumerable<object> PieceLists => List(_smithy, "WeaponDesign.PieceLists").Where(list => Is(list, "IsEnabled"));

        private string[] Flags => HintTexts(_smithy, "WeaponDesign.WeaponFlagIconsList");

        private List<object> Usages => List(_smithy, "WeaponDesign.SecondaryUsageSelector.ItemList");

        /// <summary>
        /// The use whose numbers are shown. The selector's index says which it is: the game
        /// marks the first use without telling the selector, and that mark can stay on.
        /// </summary>
        private object? ChosenUsage => Usages.ElementAtOrDefault(Number(_smithy, "WeaponDesign.SecondaryUsageSelector.SelectedIndex"));

        private IEnumerable<object> Properties =>
            List(_smithy, "WeaponDesign.PrimaryPropertyList").Where(property => Is(property, "IsValidForUsage"));

        /// <summary>All numbers in one line, for F1; the other two tabs have none.</summary>
        public string? Summary() => ShownTab == ForgeTab ? WeaponDesignLine.AllNumbers(ReadDesign()) : null;

        private void AddForgeRows(List<PanelRow> rows)
        {
            AddWork(rows);
            AddFilters(rows);

            int pieces = rows.Count;
            foreach (object list in PieceLists)
            {
                AddPiece(rows, list);
            }

            StartSection(rows, pieces);
            int weapon = rows.Count;
            AddWeapon(rows);
            StartSection(rows, weapon);
            int difficulty = rows.Count;
            AddDifficulty(rows);
            StartSection(rows, difficulty);
            int tools = rows.Count;
            AddTools(rows);
            StartSection(rows, tools);
        }

        /// <summary>The two kinds of work, and the one on the anvil.</summary>
        private void AddWork(List<PanelRow> rows)
        {
            bool hasOrder = HasOrder;
            string OrdersText() => Listed(
                Text(Design, "ChooseOrderText"),
                When(HasOrder, RowWords.Selected()),
                When(Number(Design, "CraftingOrderPopup.QuestType") != 0, QuestMarkerWords.PartOfQuest));
            string FreeBuildText() => Listed(Text(Design, "ChooseWeaponTypeText"), When(!HasOrder, RowWords.Selected()));

            // A press on the one that is lit does nothing on the screen either.
            rows.Add(new PanelRow(
                OrdersText,
                activateForResult: () => hasOrder
                    ? Said(OrdersText(), "Space on the order opens the list")
                    : Change(() => Run(Design, "ExecuteOpenOrdersTab")),
                disabled: () => !Is(Design, "IsOrderButtonActive"),
                disabledReason: () => Tooltip(Design, "OrderDisabledReasonHint"),
                identity: "orders"));
            rows.Add(new PanelRow(
                FreeBuildText,
                activateForResult: () => hasOrder ? Change(() => Run(Design, "ExecuteOpenFreeBuildTab")) : FreeBuildText(),
                identity: "free build"));
            rows.Add(new PanelRow(
                () => hasOrder ? WorkText() : Listed(WorkText(), Text(Design, "WeaponClassSelectionPopup.PopupHeader")),
                activate: () => Run(Design, hasOrder ? "ExecuteOpenOrderPopup" : "ExecuteOpenWeaponClassSelectionPopup"),
                identity: WorkRow));
        }

        /// <summary>What is on the anvil: "One Handed Sword", or "Dagger, for Ector, price 310".</summary>
        private string WorkText()
        {
            object? order = Read(Design, "ActiveCraftingOrder");
            return order == null
                ? Text(Design, "CurrentCraftedWeaponTypeText")
                : Listed(OrderText(order), $"price {Text(order, "OrderPrice")}");
        }

        private string OrderText(object order) => Listed(
            Text(order, "OrderWeaponType"),
            $"for {Text(order, "OrderOwnerData.NameText")}",
            When(Is(order, "IsQuestOrder"), QuestMarkerWords.PartOfQuest));

        private void AddFilters(List<PanelRow> rows)
        {
            string OnlyUnlocked() =>
                $"{Text(Design, "ShowOnlyUnlockedPiecesHint.HintText")}: {OptionWords.OnOrOff(Is(Design, "ShowOnlyUnlockedPieces"))}";
            rows.Add(new PanelRow(
                OnlyUnlocked,
                activateForResult: () =>
                {
                    Run(Design, "ExecuteToggleShowOnlyUnlockedPieces");
                    return OnlyUnlocked();
                },
                identity: "only unlocked"));
            rows.Add(new PanelRow(
                TierText, adjust: StepTier, refusal: () => "Left and Right choose the tier.", identity: "tier"));
        }

        /// <summary>With All chosen, the game marks all six filters as chosen: the first one counts.</summary>
        private int ChosenTier => List(Design, "TierFilters").FindIndex(filter => Is(filter, "IsSelected"));

        /// <summary>The screen writes I to V, which a voice reads as letters.</summary>
        private string TierText()
        {
            int tier = ChosenTier;
            return $"Tier: {(tier > 0 ? tier.ToString() : Text(List(Design, "TierFilters").FirstOrDefault(), "TierName"))}";
        }

        private string StepTier(int direction)
        {
            List<object> filters = List(Design, "TierFilters");
            int next = ChosenTier + Math.Sign(direction);
            if (next >= 0 && next < filters.Count)
            {
                Run(filters[next], "ExecuteSelectTier");
            }

            return TierText();
        }

        private void AddPiece(List<PanelRow> rows, object list)
        {
            string kind = Text(list, "PieceType");
            object? card = Read(list, "SelectedPiece");
            rows.Add(new PanelRow(
                () => Listed($"{kind}: {PieceText(list, card)}", When(Is(list, "HasNewlyUnlockedPieces"), "new pieces")),
                adjust: direction => StepPiece(list, kind, direction),
                refusal: () => "Left and Right change the piece.",
                item: Details(() => ItemStatsAdapter.ReadPieceStats(card, Log)),
                identity: kind));
            if (!Is(card, "IsEmpty"))
            {
                rows.Add(new PanelRow(
                    () => $"{kind} size: {SizeText(Size(kind))}",
                    adjust: direction => ChangeSize(kind, direction),
                    refusal: () => "Left and Right change the size.",
                    identity: kind + " size"));
            }
        }

        /// <summary>
        /// A card in words. Its name stands in its hint only. Two cards of one list can share
        /// name and tier; the length, from the same hint, tells them apart.
        /// </summary>
        private string PieceText(object list, object? card)
        {
            string name = Text(card, PieceName);
            if (Is(card, "IsEmpty"))
            {
                return name;
            }

            int tier = Number(card, "Tier");
            bool hasTwin = List(list, "Pieces").Exists(other =>
                !ReferenceEquals(other, card) && Number(other, "Tier") == tier && Text(other, PieceName) == name);
            return Listed(
                name,
                When(hasTwin, $"length {Math.Round(Decimal(card, "CraftingPiece.CraftingPiece.Length") * 100f, 2)}"),
                $"tier {tier}",
                When(!Is(card, "PlayerHasPiece"), ShortWords.Locked()));
        }

        /// <summary>Puts on the next card that the filters leave, at once: the owner's choice.</summary>
        private string StepPiece(object list, string kind, int direction)
        {
            List<object> cards = List(list, "Pieces");
            int step = Math.Sign(direction);
            int next = cards.IndexOf(Read(list, "SelectedPiece")!) + step;
            while (next >= 0 && next < cards.Count && Is(cards[next], "IsFilteredOut"))
            {
                next += step;
            }

            return next >= 0 && next < cards.Count
                ? Change(() => Run(cards[next], "ExecuteSelect"), kind)
                : "No more pieces.";
        }

        private int Size(string kind) => Number(Design, kind + "Size");

        /// <summary>The slider has no number on the screen; this is the one the game works with.</summary>
        private static string SizeText(int size) => $"{100 + size} percent";

        private string ChangeSize(string kind, int direction)
        {
            int size = Math.Max(-LargestSize, Math.Min(LargestSize, Size(kind) + direction));
            return size == Size(kind) ? SizeText(size) + "." : Change(() => Write(Design, kind + "Size", size), kind);
        }

        /// <summary>What the pieces make together: the small pictures' words, the uses, and the numbers of the chosen use.</summary>
        private void AddWeapon(List<PanelRow> rows)
        {
            if (Flags.Length > 0)
            {
                rows.Add(Line("flags", () => Listed(Flags)));
            }

            foreach (object usage in Usages)
            {
                string UsageText() => Listed(Text(usage, "StringItem"), When(usage == ChosenUsage, RowWords.Selected()));
                rows.Add(new PanelRow(
                    UsageText,
                    activateForResult: () => usage == ChosenUsage ? UsageText() : Change(() => ChooseUsage(usage)),
                    identity: "usage:" + Text(usage, "StringItem")));
            }

            foreach (object property in Properties)
            {
                rows.Add(Line("number:" + Text(property, "PropertyLbl"), () =>
                {
                    DesignNumber number = NumberOf(property);
                    return $"{number.Label}: {WeaponDesignLine.ValueText(number)}";
                }));
            }
        }

        /// <summary>As a click does: the button that is clicked takes the light from the others.</summary>
        private void ChooseUsage(object usage)
        {
            Run(usage, "ExecuteSelect");
            Usages.FindAll(other => other != usage).ForEach(other => Write(other, "IsSelected", false));
        }

        /// <summary>With an order the client's number stands behind the weapon's, in green or in red.</summary>
        private DesignNumber NumberOf(object property)
        {
            float value = Decimal(property, "PropertyValue");
            float target = Decimal(property, "TargetValue");
            return new DesignNumber(
                Text(property, "PropertyLbl"),
                Text(property, "PropertyValueText"),
                Is(property, "HasValidTarget") ? Text(property, "TargetValueText") : null,
                Is(property, "IsExceedingBeneficial") ? value >= target : value <= target);
        }

        private void AddDifficulty(List<PanelRow> rows)
        {
            Func<object?> explanation = Details(() => Tooltip(Design, "DifficultyExplanationHint"));
            rows.Add(Line("difficulty", () => Text(Design, "CurrentDifficultyText"), explanation));
            if (HasOrder)
            {
                rows.Add(Line("order difficulty", () => Text(Design, "CurrentOrderDifficultyText"), explanation));
            }

            rows.Add(Line("smithing", () => Text(Design, "CurrentCraftingSkillValueText"), explanation));
        }

        /// <summary>
        /// The small buttons beside the pieces, and the red line over the big button. The two
        /// buttons that turn the picture of the weapon have no row.
        /// </summary>
        private void AddTools(List<PanelRow> rows)
        {
            rows.Add(Tool("RandomizeHint", "ExecuteRandomize"));
            rows.Add(new PanelRow(
                () => Text(Design, "CraftingHistory.TitleText"),
                activate: () => Run(Read(Design, "CraftingHistory"), "ExecuteOpen"),
                disabled: () => !Is(Design, "CraftingHistory.HasItemsInHistory"),
                disabledReason: () => Text(Design, "CraftingHistory.HistoryDisabledHint.HintText"),
                identity: "history"));
            rows.Add(Tool("UndoHint", "ExecuteUndo"));
            rows.Add(Tool("RedoHint", "ExecuteRedo"));
            if (Text(Design, "MissingPropertyWarningText").Length > 0)
            {
                rows.Add(Line("warning", () => Text(Design, "MissingPropertyWarningText")));
            }
        }

        private PanelRow Tool(string hint, string method) => new PanelRow(
            () => Text(Design, hint + ".HintText"), activateForResult: () => Change(() => Run(Design, method)), identity: method);

        /// <summary>Does something to the weapon, and says what became different.</summary>
        /// <param name="kind">The piece whose own row was pressed, which needs no name in the answer.</param>
        private string Change(Action act, string? kind = null)
        {
            // The game takes the mark off a newly unlocked card as it is put on.
            List<object> unlocked = PieceLists
                .Where(list => Is(list, "HasNewlyUnlockedPieces"))
                .SelectMany(list => List(list, "Pieces").Where(card => Is(card, "IsNewlyUnlocked")))
                .ToList();
            WeaponDesignState before = ReadDesign();
            act();
            return WeaponDesignLine.Change(before, ReadDesign(unlocked), kind);
        }

        private WeaponDesignState ReadDesign(List<object>? unlocked = null)
        {
            var state = new WeaponDesignState
            {
                WeaponType = WorkText(),
                Usage = Text(ChosenUsage, "StringItem"),
                Difficulty = DesignNumber.Parse(Text(Design, "CurrentDifficultyText")),
                OrderDifficulty = HasOrder ? DesignNumber.Parse(Text(Design, "CurrentOrderDifficultyText")) : null,
                Smithing = DesignNumber.Parse(Text(Design, "CurrentCraftingSkillValueText")),
                Warning = Text(Design, "MissingPropertyWarningText"),
                ForgeLabel = MainLabel,
                ForgeOff = MainOff(),
            };
            foreach (object list in PieceLists)
            {
                string kind = Text(list, "PieceType");
                object? card = Read(list, "SelectedPiece");
                bool isNew = card != null && unlocked?.Contains(card) == true;
                state.Pieces.Add(new DesignPiece(
                    kind,
                    Text(card, "CraftingPiece.CraftingPiece.StringId"),
                    Listed(PieceText(list, card), When(isNew, "new")),
                    Is(card, "IsEmpty") ? null : 100 + Size(kind)));
            }

            state.Materials.AddRange(List(_smithy, "PlayerCurrentMaterials")
                .Where(material => Number(material, "ResourceChangeAmount") != 0)
                .Select(material => $"{Text(material, "ResourceName")} {AmountAndChange(material)}"));
            state.Numbers.AddRange(Properties.Select(NumberOf));
            state.Flags.AddRange(Flags);
            return state;
        }

        /// <summary>The window with the finished weapon speaks for this press.</summary>
        private string? Forge()
        {
            Run(_smithy, "ExecuteMainAction");
            return null;
        }
    }
}
