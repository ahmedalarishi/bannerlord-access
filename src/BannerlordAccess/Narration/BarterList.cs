using System;
using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Barter (movie 'BarterScreen', scene and map conversations alike — the deal
    /// table behind "I have a proposal..."): both sides' offerable things flatten
    /// into one list by owner and category, the current offer tables last. Space
    /// moves the focused thing in or out of the offer (the game's own transfer),
    /// and says what was done (round 147), and that they would accept it so (round 164);
    /// with Ctrl it offers the thing's whole group (round 165, the owner's choice);
    /// Left/Right set how many of a stack or how much gold BEFORE offering (the
    /// pending-amount spinner, clamped by the game). Enter proposes and Escape
    /// cancels, both native (both barter views, read from the game's code, v1.5.7).
    /// On gold Enter asks for the amount instead, which is typed (round 158, the owner's
    /// answer); Hooks/HarmonyPatches/BarterEnterPatch.cs holds the proposal back there.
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
        /// <summary>
        /// The pools of offerable things, each with its spoken category, the game's list on either
        /// side, and what the button over that list calls to offer the whole group. Gold has no such
        /// button. The one over the promises between realms calls something that the game does not
        /// have, so it does nothing (BarterScreen.xml against BarterVM, v1.5.7).
        /// </summary>
        private static readonly (string Category, string LeftList, string RightList, string? AllLeft, string? AllRight)[] Pools =
        {
            ("gold", "LeftGoldList", "RightGoldList", null, null),
            ("items", "LeftItemList", "RightItemList", "ExecuteTransferAllLeftItem", "ExecuteTransferAllRightItem"),
            ("prisoners", "LeftPrisonerList", "RightPrisonerList", "ExecuteTransferAllLeftPrisoner", "ExecuteTransferAllRightPrisoner"),
            ("fiefs", "LeftFiefList", "RightFiefList", "ExecuteTransferAllLeftFief", "ExecuteTransferAllRightFief"),
            ("other", "LeftOtherList", "RightOtherList", "ExecuteTransferAllLeftOther", "ExecuteTransferAllRightOther"),
            ("diplomacy", "LeftDiplomaticList", "RightDiplomaticList", null, null),
        };

        /// <summary>The game's word for the kind of a thing that is an item (ItemBarterable.StringID, read from the game's code, v1.5.7).</summary>
        private const string ItemKind = "item_barterable";

        /// <summary>The same for gold (GoldBarterable.StringID).</summary>
        private const string GoldKind = "gold_barterable";

        private readonly object _viewModel;
        private readonly INameDialog _dialog;

        /// <summary>The gold whose amount was asked for and answered, and that was not said yet.</summary>
        private object? _answered;

        internal BarterList(object viewModel, INameDialog dialog, LogService log)
            : base(log)
        {
            _viewModel = viewModel;
            _dialog = dialog;
        }

        /// <summary>The rows, made anew from the screen at each read: the offer's appeal, the button beside it, each side's pools, then the two offers.</summary>
        internal List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow> { AppealRow(), AutoOfferRow() };
            string leftName = Text(_viewModel, "LeftNameLbl");
            string rightName = Text(_viewModel, "RightNameLbl");
            foreach ((string category, string leftList, _, string? allLeft, _) in Pools)
            {
                AddPool(rows, $"{leftName}, {category}", leftList, allLeft);
            }

            foreach ((string category, _, string rightList, _, string? allRight) in Pools)
            {
                AddPool(rows, $"{rightName}, {category}", rightList, allRight);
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
            IsOf(row, ItemKind, log) ? ReflectionAccess.ReadProperty<object>(row, "Barterable", log) : null;

        /// <summary>Whether a row stands for a thing of that kind, by the game's word for the kind.</summary>
        private static bool IsOf(object row, string kind, LogService log) =>
            ReflectionAccess.ReadPropertyAsText(row, "BarterableType", log) == kind;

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
                    + $"percent, {TheirAnswer(TheyWouldAccept())}",
                identity: "appeal");
        }

        /// <summary>
        /// Whether the other side would take the offer as it lies. The screen shows it the whole
        /// time, by the colour of its bar and by the picture in the middle, and both follow this
        /// flag (BarterScreen.xml, read from the game's files, v1.5.7; round 164). The percentage is
        /// no answer to it: it is rounded, and reads 100 where a little is missing
        /// (BarterVM.RefreshResultBar and BarterManager.IsOfferAcceptable, v1.5.7).
        /// </summary>
        private bool TheyWouldAccept() => !Is(_viewModel, "IsOfferDisabled");

        /// <summary>The picture in words. "Would", since nothing is agreed before Enter.</summary>
        private static string TheirAnswer(bool accept) => accept ? "they would accept" : "they would not accept";

        /// <summary>The same as a sentence of its own.</summary>
        private static string Sentence(string answer) => KeyChoiceWords.Capitalized(answer) + ".";

        /// <summary>
        /// Their answer behind a change of the table, as the picture turns with it (round 164).
        /// Once they would accept, each change says so, and the one that spoils a good offer says
        /// that. Null while they would not yet: so every offer begins.
        /// </summary>
        /// <param name="before">Whether they would have accepted before the change.</param>
        private string? TheirAnswerNow(bool before)
        {
            bool now = TheyWouldAccept();
            return now || before ? TheirAnswer(now) : null;
        }

        /// <summary>
        /// The picture in the middle is a button too, for the mouse and a gamepad, and only its
        /// tooltip names it (BarterScreen.xml, read from the game's files, v1.5.7; round 164). The
        /// game's own search for an offer that they would accept: gold of the player's alone where
        /// there is enough of it, or else their items, prisoners and fiefs too. It takes away what
        /// is too much, and it can fall short (BarterVM.ExecuteAutoBalance and BarterHelper, v1.5.7).
        /// </summary>
        private PanelRow AutoOfferRow() => new PanelRow(
            () => Text(_viewModel, "AutoBalanceHint.HintText"),
            activateForResult: () => PressForMany("ExecuteAutoBalance", _ => TheirAnswer(TheyWouldAccept())),
            identity: "auto offer");

        /// <summary>
        /// The button over a group, from any row of it and from its heading. The game puts all of the
        /// group on the table that is not there yet, and the whole of each stack, also of one that
        /// lies there in part (BarterVM.ExecuteTransferAll, read from the game's code, v1.5.7).
        /// </summary>
        /// <param name="button">What it calls; null for a group without one.</param>
        private Func<string?>? OfferTheWholeGroup(string? button) =>
            button == null ? null : () => PressForMany(button, TheirAnswerNow);

        /// <summary>
        /// Presses a button that can move many things at once. The game says nothing of what it did,
        /// and it can put a fief on the table: so each thing is named that lies there now and did not
        /// before, or lies there no more.
        /// </summary>
        /// <param name="theirAnswer">What is said behind it of the other side, given whether they would have accepted before.</param>
        private string PressForMany(string button, Func<bool, string?> theirAnswer)
        {
            bool acceptedBefore = TheyWouldAccept();
            Dictionary<object, int> before = OnTheTable();
            Run(_viewModel, button);
            Dictionary<object, int> after = OnTheTable();
            string? offered = MoveWords.DidWith("Offered", MoreThanIn(before, after));
            string? takenBack = MoveWords.DidWith("Took back", MoreThanIn(after, before));
            string? answer = theirAnswer(acceptedBefore);
            return Said(
                offered,
                takenBack,
                When(offered == null && takenBack == null, MoveWords.NothingMoved),
                answer == null ? null : Sentence(answer));
        }

        /// <summary>What both sides have on the table, each thing with how many of it.</summary>
        private Dictionary<object, int> OnTheTable()
        {
            var amounts = new Dictionary<object, int>();
            foreach (string offer in new[] { "LeftOfferList", "RightOfferList" })
            {
                foreach (object thing in List(_viewModel, offer))
                {
                    amounts[thing] = Is(thing, "IsMultiple") ? Number(thing, "CurrentOfferedAmount") : 1;
                }
            }

            return amounts;
        }

        /// <summary>The things of one state of the table that the other has fewer of or none, each by the difference and its name.</summary>
        private List<string> MoreThanIn(Dictionary<object, int> other, Dictionary<object, int> table)
        {
            var things = new List<string>();
            foreach (KeyValuePair<object, int> thing in table)
            {
                int more = thing.Value - (other.TryGetValue(thing.Key, out int amount) ? amount : 0);
                if (more > 0)
                {
                    things.Add(MoveWords.Thing(more, NameOf(thing.Key), onlyOne: !Is(thing.Key, "IsMultiple")));
                }
            }

            return things;
        }

        /// <param name="wholeGroup">What the button over the group calls; left out for one without.</param>
        private void AddPool(List<PanelRow> rows, string label, string listProperty, string? wholeGroup = null)
        {
            var items = List(_viewModel, listProperty);
            if (items.Count == 0)
            {
                return;
            }

            rows.Add(PanelRow.Heading(() => label, identity: listProperty, alternate: OfferTheWholeGroup(wholeGroup)));
            foreach (object item in items)
            {
                rows.Add(BarterRow(item, listProperty, wholeGroup));
            }
        }

        private PanelRow BarterRow(object item, string listProperty, string? wholeGroup)
        {
            return new PanelRow(
                text: () => RowWithTheirAnswer(item),
                adjust: direction => Adjust(item, direction),
                activateForResult: () => Transfer(item),
                alternate: OfferTheWholeGroup(wholeGroup),
                // Offering some things forbids others (IsCompatible — e.g. opposed
                // diplomatic promises); the game marks them untransferable.
                disabled: () => !Is(item, "IsItemTransferrable"),
                item: () => item,
                identity: (listProperty, item),
                marks: Is(item, "IsMultiple") ? RowMarks.Scale : RowMarks.None,
                enter: IsOf(item, GoldKind, Log) ? () => AskForTheAmount(item) : null);
        }

        /// <summary>
        /// Enter on gold: the game's dialog for a text asks how much, under the row's own words,
        /// which have the amount as it stands and the most there is. Its box is empty: the game
        /// does not select what stands in one as it opens, and a number would be written behind
        /// it (EditableTextWidget, read from the game's code, v1.5.7). The dialog opens as Enter
        /// comes up, and that Enter does not confirm it: a layer that takes the keyboard forgets
        /// what was down before, and hears no release of it (ScreenLayer.HandleGainFocus and
        /// InputContext, v1.5.7).
        /// </summary>
        private string? AskForTheAmount(object gold)
        {
            _dialog.Ask(NameKind.Amount, RowText(gold), string.Empty, typed =>
            {
                if (TypedAmount.Read(typed) is int amount)
                {
                    SetAmount(gold, amount);
                }

                _answered = gold;
            });
            return null;
        }

        /// <summary>The gold's row with the amount it has now, once, after the dialog was answered (ListSource.WhatHappened).</summary>
        internal string? WhatHappened()
        {
            object? gold = _answered;
            _answered = null;
            return gold == null ? null : RowWithTheirAnswer(gold);
        }

        /// <summary>Sets how many of a stack, as the slider would: at least one, and at most as many as there are.</summary>
        private void SetAmount(object stack, int amount) =>
            Write(stack, "CurrentOfferedAmount", Math.Max(1, Math.Min(Number(stack, "TotalItemCount"), amount)));

        /// <summary>
        /// How many of a stack, both numbers in full. The screen has them so in the box that takes
        /// the amount and on the pile, and shortens them beside the slider from ten thousand on,
        /// "43.1k" (BarterOfferItemTuple and BarterItemTuple, read from the game's files, v1.5.7).
        /// After a typed amount the short form could not say which number was set (round 158).
        /// </summary>
        private string HowMany(object stack) =>
            $"{Number(stack, "CurrentOfferedAmount")} of {Number(stack, "TotalItemCount")} to offer";

        /// <summary>
        /// In or out of the offer. The game sets the amount of a stack back to one as the stack
        /// goes into the offer, since its screen shows the slider only there (BarterVM and the
        /// row's own widget, read from the game's code, v1.5.7). Here the amount is chosen
        /// first, by the keys and the manual, so it is set again, as the slider would set it.
        /// </summary>
        private string Transfer(object item)
        {
            bool acceptedBefore = TheyWouldAccept();
            bool wasOffered = Is(item, "IsOffered");
            int amount = Number(item, "CurrentOfferedAmount");
            Run(item, "ExecuteAction");
            bool offered = Is(item, "IsOffered");
            if (offered && !wasOffered && amount > 1)
            {
                Write(item, "CurrentOfferedAmount", amount);
            }

            bool moved = offered != wasOffered;
            string done = MoveWords.Did(
                offered ? "Offered" : "Took back",
                moved ? amount : 0,
                NameOf(item),
                onlyOne: !Is(item, "IsMultiple"));
            string? answer = moved ? TheirAnswerNow(acceptedBefore) : null;
            return Said(done, answer == null ? null : Sentence(answer));
        }

        /// <summary>
        /// A row, and on the amount of a thing on the table that they would accept it so. That
        /// number is what the player turns until they do, and the row is what is read when a held
        /// arrow is let go and once an amount was typed (round 164).
        /// </summary>
        private string RowWithTheirAnswer(object item) => Listed(
            RowText(item),
            When(Is(item, "IsMultiple") && Is(item, "IsOffered") && TheyWouldAccept(), TheirAnswer(true)));

        private string RowText(object item)
        {
            string text = NameOf(item);
            if (Is(item, "IsMultiple"))
            {
                text += ", " + HowMany(item);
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

            bool acceptedBefore = TheyWouldAccept();

            // Bare arrows use the game's own one-step spinner; magnified
            // steps (Shift hundreds, Ctrl thousands — round 66, the
            // 10,000-gold slider) write the clamped amount directly.
            if (direction is 1 or -1)
            {
                Run(item, direction > 0 ? "ExecuteAddOffered" : "ExecuteRemoveOffered");
            }
            else
            {
                SetAmount(item, Number(item, "CurrentOfferedAmount") + direction);
            }

            return Listed(HowMany(item), Is(item, "IsOffered") ? TheirAnswerNow(acceptedBefore) : null);
        }
    }
}
