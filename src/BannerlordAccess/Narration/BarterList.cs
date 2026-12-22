using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Barter (movie 'BarterScreen', scene and map conversations alike — the deal
    /// table behind "I have a proposal..."): both sides' offerable things flatten
    /// into one list by owner and category, the current offer tables last. Space
    /// moves the focused thing in or out of the offer (the game's own transfer),
    /// and says what was done (round 147);
    /// Left/Right set how many of a stack or how much gold BEFORE offering (the
    /// pending-amount spinner, clamped by the game). Enter proposes and Escape
    /// cancels, both native (both barter views, read from the game's code, v1.5.7).
    /// Every row has an identity (round 147), its list and the game's own object, which an
    /// offered thing has in both of its lists: taking one back shortens the offers, and the
    /// cursor there then stood on another thing, which the next Space took back too.
    /// An item's name has its quality in it (round 158), which the screen leaves out.
    /// One small function a section since round 137 (step 8 of docs/PLAN-2026-12.md), each
    /// moved whole out of the one method that built the list before; it reads the game
    /// through the short names of <see cref="ScreenRows"/>, as the smithy does.
    /// </summary>
    internal sealed class BarterList : ScreenRows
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

        /// <summary>The game's word for the kind of a thing that is an item (ItemBarterable.StringID, read from the game's code, v1.5.7).</summary>
        private const string ItemKind = "item_barterable";

        private readonly object _viewModel;

        internal BarterList(object viewModel, LogService log)
            : base(log)
        {
            _viewModel = viewModel;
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

        /// <summary>
        /// The item that a row stands for, as the game keeps it behind the row, with its quality;
        /// null for gold, a prisoner, a fief and a promise.
        /// </summary>
        internal static object? ItemBehind(object row, LogService log) =>
            ReflectionAccess.ReadPropertyAsText(row, "BarterableType", log) == ItemKind
                ? ReflectionAccess.ReadProperty<object>(row, "Barterable", log)
                : null;

        /// <summary>
        /// What a thing is called. An item goes by its name with its quality, "Masterwork Spatha",
        /// as on the trade screen, by the owner's choice (round 158): the table writes "Spatha"
        /// (ItemBarterable.Name, read from the game's code, v1.5.7). All else goes by the
        /// screen's own name for it.
        /// </summary>
        private string NameOf(object row)
        {
            string withItsQuality = NameWithQuality(Read(ItemBehind(row, Log), "ItemRosterElement.EquipmentElement"));
            return withItsQuality.Length > 0 ? withItsQuality : Text(row, "ItemLbl");
        }

        // ResultBarOtherPercentage is the LIVE meter (recomputed on every
        // transfer via SendOffer/RefreshResultBar; the Offerer twin is
        // never written — field round 66's frozen number): how the OTHER
        // side values what they get against what they give.
        private PanelRow AppealRow()
        {
            return new PanelRow(
                text: () => "Offer appeal: "
                    + $"{Number(_viewModel, "ResultBarOtherPercentage")} "
                    + "percent, higher pleases them",
                identity: "appeal");
        }

        private void AddPool(List<PanelRow> rows, string label, string listProperty)
        {
            var items = List(_viewModel, listProperty);
            if (items.Count == 0)
            {
                return;
            }

            rows.Add(PanelRow.Heading(() => label, identity: listProperty));
            foreach (object item in items)
            {
                rows.Add(BarterRow(item, listProperty));
            }
        }

        private PanelRow BarterRow(object item, string listProperty)
        {
            return new PanelRow(
                text: () => RowText(item),
                adjust: direction => Adjust(item, direction),
                activateForResult: () => Transfer(item),
                // Offering some things forbids others (IsCompatible — e.g. opposed
                // diplomatic promises); the game marks them untransferable.
                disabled: () => !Is(item, "IsItemTransferrable"),
                item: () => item,
                identity: (listProperty, item),
                marks: Is(item, "IsMultiple") ? RowMarks.Scale : RowMarks.None);
        }

        /// <summary>
        /// In or out of the offer. The game sets the amount of a stack back to one as the stack
        /// goes into the offer, since its screen shows the slider only there (BarterVM and the
        /// row's own widget, read from the game's code, v1.5.7). Here the amount is chosen
        /// first, by the keys and the manual, so it is set again, as the slider would set it.
        /// </summary>
        private string Transfer(object item)
        {
            bool wasOffered = Is(item, "IsOffered");
            int amount = Number(item, "CurrentOfferedAmount");
            Run(item, "ExecuteAction");
            bool offered = Is(item, "IsOffered");
            if (offered && !wasOffered && amount > 1)
            {
                Write(item, "CurrentOfferedAmount", amount);
            }

            return MoveWords.Did(
                offered ? "Offered" : "Took back",
                offered == wasOffered ? 0 : amount,
                NameOf(item),
                onlyOne: !Is(item, "IsMultiple"));
        }

        private string RowText(object item)
        {
            string text = NameOf(item);
            if (Is(item, "IsMultiple"))
            {
                text += $", {Text(item, "CurrentOfferedAmountText")} of "
                    + $"{Text(item, "TotalItemCountText")} to offer";
            }

            if (Is(item, "IsOffered"))
            {
                text += ", offered";
            }

            return text;
        }

        private string? Adjust(object item, int direction)
        {
            if (!Is(item, "IsMultiple"))
            {
                return null;
            }

            // Bare arrows use the game's own one-step spinner; magnified
            // steps (Shift hundreds, Ctrl thousands — round 66, the
            // 10,000-gold slider) write the clamped amount directly.
            if (direction is 1 or -1)
            {
                Run(item, direction > 0 ? "ExecuteAddOffered" : "ExecuteRemoveOffered");
            }
            else
            {
                int total = Number(item, "TotalItemCount");
                int current = Number(item, "CurrentOfferedAmount");
                int target = Math.Max(1, Math.Min(total, current + direction));
                Write(item, "CurrentOfferedAmount", target);
            }

            return $"{Text(item, "CurrentOfferedAmountText")} of "
                + $"{Text(item, "TotalItemCountText")} to offer";
        }
    }
}
