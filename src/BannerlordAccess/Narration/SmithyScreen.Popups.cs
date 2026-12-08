using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The smithy's four windows in which something is chosen: the smith, an order, the
    /// weapon type, an earlier design. A press chooses and closes, as a click does, and says
    /// what came of it. What is chosen already stays as it is. None of it spends anything.
    /// </summary>
    internal sealed partial class SmithyScreen
    {
        public ListSource CreateSmithList() => Choices("CraftingHeroPopup.CraftingHeroes", SmithRow);

        public ListSource CreateOrderList() => Choices("WeaponDesign.CraftingOrderPopup.CraftingOrders", OrderRow);

        public ListSource CreateTypeList() => Choices("WeaponDesign.WeaponClassSelectionPopup.WeaponClasses", TypeRow);

        /// <summary>The newest first: the game keeps it last, and stacks this one list from the bottom up.</summary>
        public ListSource CreateHistoryList() => PanelRow.ToSource(() =>
        {
            List<PanelRow> rows = List(_smithy, "WeaponDesign.CraftingHistory.CraftingHistory").ConvertAll(HistoryRow);
            rows.Reverse();
            return rows;
        });

        /// <summary>
        /// Said once the window with the finished weapon is closed: what is on the anvil now.
        /// After an order the game takes the next one by itself, or goes back to free build.
        /// Nothing when the game's keys have turned the tab under the window: that tab is said.
        /// </summary>
        public string? AfterResult() => ShownTab != ForgeTab
            ? null
            : Said($"Now: {Listed(WorkText(), Stamina)}", When(!Is(_smithy, "IsMainActionEnabled"), MainText()));

        private ListSource Choices(string list, Converter<object, PanelRow> row) =>
            PanelRow.ToSource(() => List(_smithy, list).ConvertAll(row));

        private PanelRow SmithRow(object smith) => new PanelRow(
            () => Choice(smith, "HeroData.NameText"),
            activateForResult: () => ChooseSmith(smith),
            disabled: () => Is(smith, "IsDisabled"),
            disabledReason: () => Tooltip(smith, "Hint"),
            details: () => Listed(
                SmithState(smith),
                LabelValue.Join(
                    Text(smith, "PerksText"),
                    Listed(List(smith, "CraftingPerks").Select(perk => Text(perk, "Name")).ToArray()))));

        private string ChooseSmith(object smith)
        {
            string before = MainText();
            Run(smith, "ExecuteSelection");
            return Said(
                SmithText(),
                ShownTab == RefineTab ? ChosenRecipe() : null,
                WeaponDesignLine.ButtonChange(before, MainText()));
        }

        /// <summary>
        /// An order's card. The game makes these cards anew whenever an order, a type or a
        /// smith changes, so the one in hand is told by the order behind it.
        /// </summary>
        private PanelRow OrderRow(object order)
        {
            bool IsInHand() => Read(order, "CraftingOrder") == Read(Design, "ActiveCraftingOrder.CraftingOrder");
            return new PanelRow(
                () => Listed(OrderText(order), When(IsInHand(), "selected")),
                activateForResult: () =>
                {
                    if (!IsInHand())
                    {
                        return Change(() => Run(order, "ExecuteSelectOrder"));
                    }

                    // The game would put the pieces back to where this order began.
                    Run(Read(Design, "CraftingOrderPopup"), "ExecuteCloseWithoutSelection");
                    return Listed(OrderText(order), "selected");
                },
                disabled: () => !Is(order, "IsEnabled"),
                disabledReason: () => Tooltip(order, "DisabledReasonHint"),
                details: () => Listed(List(order, "WeaponAttributes").Select(WantedText)
                    .Append(LabelValue.Join(Text(order, "OrderDifficultyLabelText"), Text(order, "OrderDifficultyValueText")))
                    .Append(When(!Is(order, "IsDifficultySuitableForHero"), "hard for this smith"))
                    .Append($"price {Text(order, "OrderPrice")}")
                    .ToArray()));
        }

        /// <summary>A number the client wants. They are whole; up to 100 the game writes "42.0" all the same.</summary>
        private string WantedText(object attribute)
        {
            string text = TextSanitizer.Sanitize(Text(attribute, "AttributeFieldText"));
            return text.EndsWith(".0", StringComparison.Ordinal) || text.EndsWith(",0", StringComparison.Ordinal)
                ? text.Substring(0, text.Length - 2)
                : text;
        }

        private PanelRow TypeRow(object type) => new PanelRow(
            () => Listed(
                Choice(type, "TemplateName"),
                When(Is(type, "HasNewlyUnlockedPieces"), "new pieces"),
                LabelValue.Join(Text(type, "UnlockedPiecesLabelText"), Text(type, "UnlockedPiecesCount"))),
            activateForResult: () =>
            {
                // On the type in hand the game's own press only closes the window.
                string? inHand = When(Is(type, "IsSelected"), Choice(type, "TemplateName"));
                string change = Change(() => Run(type, "ExecuteSelect"));
                return inHand ?? change;
            });

        /// <summary>A design forged before. The small picture of its type has no word; the name often holds it.</summary>
        private PanelRow HistoryRow(object old) => new PanelRow(
            () =>
            {
                string name = Text(old, "Name");
                string type = Text(
                    List(Design, "WeaponClassSelectionPopup.WeaponClasses")
                        .Find(candidate => Text(candidate, "WeaponType") == Text(old, "WeaponTypeCode")),
                    "TemplateName");
                return Listed(name, When(name.IndexOf(type, StringComparison.OrdinalIgnoreCase) < 0, type));
            },
            activateForResult: () => Change(() =>
            {
                Run(old, "ExecuteSelect");
                Run(Read(Design, "CraftingHistory"), "ExecuteDone");

                // The game leaves the last piece's size out of the numbers until the next change.
                Run(Design, "RefreshItem");
            }),
            item: Details(() => Tooltip(old, "Hint")));
    }
}
