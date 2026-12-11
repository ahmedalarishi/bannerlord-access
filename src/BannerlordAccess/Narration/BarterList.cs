using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Barter (movie 'BarterScreen', scene and map conversations alike — the deal
    /// table behind "I have a proposal..."): both sides' offerable things flatten
    /// into one list by owner and category, the current offer tables last. Space
    /// moves the focused thing in or out of the offer (the game's own transfer);
    /// Left/Right set how many of a stack or how much gold BEFORE offering (the
    /// pending-amount spinner, clamped by the game). Enter proposes and Escape
    /// cancels, both native (both barter views, read from the game's code, v1.5.7).
    /// One small function a section since round 137 (step 8 of docs/PLAN-2026-12.md), each
    /// moved whole out of the one method that built the list before.
    /// </summary>
    internal sealed class BarterList
    {
        /// <summary>The pools of offerable things, each with its spoken category and the game's list on either side.</summary>
        private static readonly (string Category, string LeftList, string RightList)[] Pools =
        {
            ("gold", "LeftGoldList", "RightGoldList"),
            ("items", "LeftItemList", "RightItemList"),
            ("prisoners", "LeftPrisonerList", "RightPrisonerList"),
            ("fiefs", "LeftFiefList", "RightFiefList"),
            ("other", "LeftOtherList", "RightOtherList"),
            ("diplomacy", "LeftDiplomaticList", "RightDiplomaticList"),
        };

        private readonly object _viewModel;
        private readonly LogService _log;

        internal BarterList(object viewModel, LogService log)
        {
            _viewModel = viewModel;
            _log = log;
        }

        /// <summary>The rows, made anew from the screen at each read: the offer's appeal, each side's pools, then the two offers.</summary>
        internal List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow> { AppealRow() };
            string leftName = Text(_viewModel, "LeftNameLbl");
            string rightName = Text(_viewModel, "RightNameLbl");
            foreach ((string category, string leftList, _) in Pools)
            {
                AddPool(rows, $"{leftName}, {category}", leftList);
            }

            foreach ((string category, _, string rightList) in Pools)
            {
                AddPool(rows, $"{rightName}, {category}", rightList);
            }

            AddPool(rows, $"Offered by {leftName}", "LeftOfferList");
            AddPool(rows, $"Offered by {rightName}", "RightOfferList");
            return rows;
        }

        // ResultBarOtherPercentage is the LIVE meter (recomputed on every
        // transfer via SendOffer/RefreshResultBar; the Offerer twin is
        // never written — field round 66's frozen number): how the OTHER
        // side values what they get against what they give.
        private PanelRow AppealRow()
        {
            return new PanelRow(text: () => "Offer appeal: "
                + $"{ReflectionAccess.ReadProperty<int>(_viewModel, "ResultBarOtherPercentage", _log)} "
                + "percent, higher pleases them");
        }

        private void AddPool(List<PanelRow> rows, string label, string listProperty)
        {
            var items = ReflectionAccess.ReadList(_viewModel, listProperty, _log);
            if (items.Count == 0)
            {
                return;
            }

            rows.Add(PanelRow.Heading(() => label));
            foreach (object item in items)
            {
                rows.Add(BarterRow(item));
            }
        }

        private PanelRow BarterRow(object item)
        {
            return new PanelRow(
                text: () => RowText(item),
                adjust: direction => Adjust(item, direction),
                activate: () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAction", _log),
                // Offering some things forbids others (IsCompatible — e.g. opposed
                // diplomatic promises); the game marks them untransferable.
                disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsItemTransferrable", _log),
                item: () => item);
        }

        private string RowText(object item)
        {
            string text = Text(item, "ItemLbl");
            if (ReflectionAccess.ReadProperty<bool>(item, "IsMultiple", _log))
            {
                text += $", {Text(item, "CurrentOfferedAmountText")} of "
                    + $"{Text(item, "TotalItemCountText")} to offer";
            }

            if (ReflectionAccess.ReadProperty<bool>(item, "IsOffered", _log))
            {
                text += ", offered";
            }

            return text;
        }

        private string? Adjust(object item, int direction)
        {
            if (!ReflectionAccess.ReadProperty<bool>(item, "IsMultiple", _log))
            {
                return null;
            }

            // Bare arrows use the game's own one-step spinner; magnified
            // steps (Shift hundreds, Ctrl thousands — round 66, the
            // 10,000-gold slider) write the clamped amount directly.
            if (direction is 1 or -1)
            {
                ReflectionAccess.InvokeParameterlessMethod(
                    item, direction > 0 ? "ExecuteAddOffered" : "ExecuteRemoveOffered", _log);
            }
            else
            {
                int total = ReflectionAccess.ReadProperty<int>(item, "TotalItemCount", _log);
                int current = ReflectionAccess.ReadProperty<int>(item, "CurrentOfferedAmount", _log);
                int target = Math.Max(1, Math.Min(total, current + direction));
                ReflectionAccess.WriteProperty(item, "CurrentOfferedAmount", target, _log);
            }

            return $"{Text(item, "CurrentOfferedAmountText")} of "
                + $"{Text(item, "TotalItemCountText")} to offer";
        }

        private string Text(object? target, string property) =>
            ReflectionAccess.ReadPropertyAsText(target, property, _log) ?? string.Empty;
    }
}
