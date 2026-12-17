using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The recruiting screen as one browsable list (round 147, the owner's choice): the
    /// volunteers notable by notable, those you chose, the numbers under them, and the button
    /// that chooses everybody (RecruitmentVM and the RecruitmentPopup prefab, v1.5.7). Space
    /// chooses a volunteer, or gives a chosen one back, and says so.
    /// The game has one card for each volunteer. Chosen, it goes over into the other column
    /// and leaves an empty one in its place, and given back it stands there again. Its row has
    /// an identity for each of the two columns: so the cursor stays in the gap that the card
    /// leaves, and neither follows it across nor stands, unheard, on the next one.
    /// </summary>
    internal sealed class RecruitmentList : ScreenRows
    {
        /// <summary>The game's button for everybody, which its key A presses too.</summary>
        internal static readonly BulkMove[] BulkMoves =
        {
            new BulkMove("ExecuteRecruitAll", (viewModel, log) => new RecruitmentList(viewModel, log).WatchAll()),
        };

        private readonly object _viewModel;

        internal RecruitmentList(object viewModel, LogService log)
            : base(log)
        {
            _viewModel = viewModel;
        }

        private List<object> Notables => List(_viewModel, "VolunteerList");

        private List<object> Chosen => List(_viewModel, "TroopsInCart");

        private string TotalCost => LabelValue.Join(Text(_viewModel, "TotalCostHint.HintText"), Text(_viewModel, "TotalCostText"));

        private string RecruitAll => Text(_viewModel, "RecruitAllText");

        /// <summary>The rows, made anew from the screen at each read.</summary>
        internal List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>();
            foreach (object notable in Notables)
            {
                int first = rows.Count;
                rows.AddRange(Volunteers(notable).Select((volunteer, place) => VolunteerRow(volunteer, place == 0 ? notable : null)));
                StartSection(rows, first);
            }

            // The column of the chosen ones has no title on the screen: the word is the mod's.
            List<object> chosen = Chosen;
            if (chosen.Count > 0)
            {
                rows.Add(PanelRow.Heading(() => "Chosen", identity: "chosen"));
                rows.AddRange(chosen.Select(ChosenRow));
            }

            int numbers = rows.Count;
            rows.AddRange(NumberRows());
            StartSection(rows, numbers);
            rows.Add(new PanelRow(
                () => RecruitAll,
                activate: () => Run(_viewModel, "ExecuteRecruitAll"),
                disabled: () => !Is(_viewModel, "CanRecruitAll"),
                identity: "everybody"));
            return rows;
        }

        /// <summary>
        /// What the line under the two columns shows. The wages' own tooltip says "Weekly Wage",
        /// but the number is the day's: the game's tooltip with the same number elsewhere is
        /// titled "Daily Party Wage" (CampaignUIHelper.GetPartyWageTooltip, v1.5.7).
        /// </summary>
        private IEnumerable<PanelRow> NumberRows() => new[]
        {
            Line("cost", () => TotalCost),
            Line("gold", () => $"Your gold: {Number(_viewModel, "TotalWealth")}"),
            Line("size", () => $"Party size: {SpokenCount.Speak(Text(_viewModel, "PartyCapacityText"))}"),
            Line("wages", () => $"Wages: {Text(_viewModel, "PartyWageText")}"),
            Line("speed", () => $"Speed: {Text(_viewModel, "PartySpeedText")}"),
        };

        /// <param name="volunteer">The volunteer's card.</param>
        /// <param name="first">The notable whose first volunteer this is; null on every other row. The row names them, and is a stop for the heading key.</param>
        private PanelRow VolunteerRow(object volunteer, object? first) => new PanelRow(
            () => first == null ? VolunteerText(volunteer) : $"From {Text(first, "Owner.TitleText")}: {VolunteerText(volunteer)}",
            disabled: () => !Is(volunteer, "CanBeRecruited"),
            item: () => volunteer,
            activateForResult: () => MoveWords.Did(
                "Chose", Gone(() => Notables.SelectMany(Volunteers).Count(), () => Run(volunteer, "ExecuteRecruit")), Text(volunteer, "NameText")),
            identity: volunteer);

        private PanelRow ChosenRow(object volunteer) => new PanelRow(
            () => NameAndLevel(volunteer),
            item: () => volunteer,
            activateForResult: () => MoveWords.Did(
                "Gave back", Gone(() => Chosen.Count, () => Run(volunteer, "ExecuteRemoveFromCart")), Text(volunteer, "NameText")),
            identity: ("chosen", volunteer));

        /// <summary>The places where somebody stands: the game keeps an empty card where a chosen one stood.</summary>
        private IEnumerable<object> Volunteers(object notable) =>
            List(notable, "Troops").Where(volunteer => !Is(volunteer, "IsTroopEmpty"));

        private string VolunteerText(object volunteer) => Listed(
            NameAndLevel(volunteer),
            $"cost {Number(volunteer, "Cost")}",
            When(!Is(volunteer, "PlayerHasEnoughRelation"), "needs more relation"));

        /// <summary>The screen shows no price on a chosen one's card any more. The level is the game's whole text, "Level: 6".</summary>
        private string NameAndLevel(object volunteer) => Listed(Text(volunteer, "NameText"), Text(volunteer, "Level"));

        /// <summary>
        /// Those who need more relation stay, so the number is said and never "all". The game's
        /// key runs the method also while the button is grey: then the button is said as it stands.
        /// </summary>
        private Func<string> WatchAll()
        {
            int before = Chosen.Count;
            return () =>
            {
                int came = Chosen.Count - before;
                return came > 0
                    ? MoveWords.Many("volunteer", "chosen", came, left: null, $"{TotalCost}.")
                    : Listed(RecruitAll, When(!Is(_viewModel, "CanRecruitAll"), RowWords.Disabled(null)));
            };
        }
    }
}
