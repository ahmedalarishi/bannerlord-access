using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The smithy's window with the finished weapon (round 122). A weapon of the player's own
    /// is in the bag by then and can get another name; with an order, Done hands it to the
    /// client for good. Enter presses Done from any row, as the game's own Enter does, and
    /// Escape does the same. Read from the game's code and the window's prefab, v1.5.7.
    /// </summary>
    internal sealed class SmithyResult : ScreenRows
    {
        /// <summary>The game's own title for such a dialog, from the clan screen. The id finds it in every language.</summary>
        private const string DialogTitle = "{=2lFwF07j}Change Name";

        private readonly object _design;

        /// <summary>What the window asks of the game beyond its view model: the dialog for a name.</summary>
        private readonly INameDialog _names;

        /// <summary>The weapon got another name, and that was not said yet.</summary>
        private bool _isRenamed;

        /// <param name="design">The Forge tab's view model, which holds the window's.</param>
        /// <param name="names">The game's dialog for a name.</param>
        public SmithyResult(object design, LogService log, INameDialog names)
            : base(log)
        {
            _design = design;
            _names = names;
        }

        /// <summary>The game makes a new one for each weapon.</summary>
        private object? Window => Read(_design, "CraftingResultPopup");

        private bool HasOrder => Is(Window, "IsInOrderMode");

        /// <summary>What the window is there to tell: the client's verdict, or what the quality changed.</summary>
        public string Story() => HasOrder
            ? Said(
                Text(Window, "ItemName"),
                Text(Window, "OrderResultText"),
                Text(Window, "OrderOwnerRemarkText"),
                $"Price {Text(Window, "CraftedWeaponFinalWorth")}")
            : Said(Text(Window, "ItemName"), WhatQualityChanged());

        public string Hint() => KeyNames.In(HasOrder
            ? "Up and down browse, {H} jumps to the verdict. Enter or Escape hands the weapon over."
            : "Up and down browse, {H} jumps to the name. Space there changes it. Enter or Escape finishes.");

        /// <summary>All numbers, for F1.</summary>
        public string Summary() => NumbersText(_ => true);

        public ListSource CreateList() => PanelRow.ToSource(BuildRows, whatHappened: WhatHappened);

        private List<PanelRow> BuildRows()
        {
            object? window = Window;
            List<PanelRow> rows = List(window, "SecondaryUsageSelector.ItemList").ConvertAll(UsageRow);
            AddNumbers(rows, window);
            int behindTheNumbers = rows.Count;
            AddVerdictAndName(rows, window);
            StartSection(rows, behindTheNumbers);
            rows.Add(DoneRow(window));
            return rows;
        }

        /// <summary>The words of the small pictures in one row, then each of the finished weapon's numbers in a row of its own.</summary>
        private void AddNumbers(List<PanelRow> rows, object? window)
        {
            AddLine(rows, "flags", () => Listed(HintTexts(window, "WeaponFlagIconsList")));
            foreach (object property in List(window, "DesignResultPropertyList"))
            {
                string label = LabelValue.Join(Text(property, "PropertyLbl"), null);
                rows.Add(Line("number:" + label, () => $"{label}: {NumberText(property)}"));
            }
        }

        /// <summary>Behind the numbers: with an order, the client's verdict, their remark and the price; then the name, which only a weapon of the player's own can change.</summary>
        private void AddVerdictAndName(List<PanelRow> rows, object? window)
        {
            string NameText() => $"Name: {Text(window, "ItemName")}";
            if (HasOrder)
            {
                AddLine(rows, "verdict", () => Text(window, "OrderResultText"));
                AddLine(rows, "remark", () => Text(window, "OrderOwnerRemarkText"));
                rows.Add(Line("price", () => $"Price: {Text(window, "CraftedWeaponFinalWorth")}"));
                rows.Add(Line("name", NameText));
            }
            else
            {
                rows.Add(new PanelRow(NameText, activate: AskName, identity: "name"));
            }
        }

        /// <summary>Done, the row that Enter presses: it finishes the weapon, and says the game's reason while it cannot.</summary>
        private PanelRow DoneRow(object? window) => new PanelRow(
            () => Text(window, "DoneLbl"),
            activate: () => Run(window, "ExecuteFinalizeCrafting"),
            disabled: () => !Is(window, "CanConfirm"),
            disabledReason: () => Text(window, "ConfirmDisabledReasonHint.HintText"),
            marks: RowMarks.MainAction,
            identity: "done");

        private static void AddLine(List<PanelRow> rows, string identity, Func<string> text)
        {
            if (text().Length > 0)
            {
                rows.Add(Line(identity, text));
            }
        }

        private PanelRow UsageRow(object usage) => new PanelRow(
            () => Choice(usage, "StringItem"),
            activateForResult: () =>
            {
                Run(usage, "ExecuteSelect");
                return Said(Choice(usage, "StringItem"), WhatQualityChanged());
            },
            identity: "usage:" + Text(usage, "StringItem"));

        private string WhatQualityChanged() => NumbersText(property => Decimal(property, "ChangeAmount") != 0f);

        /// <summary>The finished weapon's numbers, or some of them, a sentence each.</summary>
        private string NumbersText(Func<object, bool> which) => Said(List(Window, "DesignResultPropertyList")
            .Where(which)
            .Select(property => $"{LabelValue.Join(Text(property, "PropertyLbl"), null)} {NumberText(property)}")
            .ToArray());

        /// <summary>
        /// A number as it stands once the window has counted it up: the quality's part is in
        /// it, and stands beside it once more. The client's number is in parentheses there,
        /// in green or in red. The price has one too, without the hint of a wanted number;
        /// and where the client wants nothing there is none to see, whatever the color says.
        /// </summary>
        private string NumberText(object property)
        {
            bool hasDecimals = Is(property, "ShowFloatingPoint");
            string Shown(float number) => hasDecimals ? number.ToString("F2") : Math.Floor(number).ToString();
            float change = Decimal(property, "ChangeAmount");
            float target = Decimal(property, "TargetValue");
            string value = Shown(Decimal(property, "InitialValue") + change);
            return Listed(
                target == 0f ? value : $"{value} of {Shown(target)}",
                When(
                    target != 0f && Text(property, "OrderRequirementTooltip.HintText").Length > 0,
                    Is(property, "HasBenefit") ? "met" : "not met"),
                When(change != 0f, $"{(change > 0f ? "plus" : "minus")} {Shown(Math.Abs(change))}"));
        }

        private void AskName()
        {
            object? window = Window;
            _names.Ask(NameKind.Item, DialogTitle, string.Empty, name =>
            {
                Write(window, "ItemName", name);
                _isRenamed = true;
            });
        }

        private string? WhatHappened()
        {
            bool isRenamed = _isRenamed;
            _isRenamed = false;
            return When(isRenamed, $"Name: {Text(Window, "ItemName")}");
        }
    }
}
