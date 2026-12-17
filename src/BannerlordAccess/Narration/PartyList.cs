using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The party screen's four rosters as one browsable list, each named on its first row,
    /// which is a stop for the heading key (round 95). Space moves one member of the focused
    /// stack to the other side via the row's own ExecuteTransferSingle — the post-battle
    /// "take prisoners and rescued troops" flow — where the row shows its transfer arrow, and
    /// says "No action here." where it does not. Rows carry their upgrade targets by name and
    /// prisoners their real readiness counter (field round 59): the game's
    /// IsRecruitablePrisoner only means "is a prisoner stack" — actual readiness is
    /// IsTroopRecruitable + NumOfRecruitablePrisoners (decompile-verified v1.4.8).
    /// Every row has an identity (round 147), the list and the game's own id of the troop in
    /// it. A troop that is moved can open a row in the list above, and its last one takes its
    /// row away: told by its place alone, the cursor then stood on another troop, unheard, and
    /// the next Space moved one of those. The game makes every row anew after a reset, so the
    /// row itself would not do.
    /// </summary>
    internal sealed class PartyList : ScreenRows
    {
        private static readonly (string Label, string Property)[] Rosters =
        {
            ("Their troops", "OtherPartyTroops"),
            ("Their prisoners", "OtherPartyPrisoners"),
            ("Your troops", "MainPartyTroops"),
            ("Your prisoners", "MainPartyPrisoners"),
        };

        private readonly object _viewModel;

        internal PartyList(object viewModel, LogService log)
            : base(log)
        {
            _viewModel = viewModel;
        }

        /// <summary>The rows, made anew from the screen at each read.</summary>
        internal List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>();
            foreach ((string label, string property) in Rosters)
            {
                int first = rows.Count;
                foreach (object troop in List(_viewModel, property))
                {
                    rows.Add(TroopRow(troop, label, opensTheRoster: rows.Count == first));
                }

                StartSection(rows, first);
            }

            return rows;
        }

        private PanelRow TroopRow(object troop, string roster, bool opensTheRoster)
        {
            return new PanelRow(
                text: () => opensTheRoster ? $"{roster}: {TroopText(troop)}" : TroopText(troop),
                // Left/Right PREVIEW the troop's upgrade paths without committing
                // (round 63, user design — the old immediate upgrade made
                // comparing paths impossible). U commits to the previewed path.
                adjust: direction => PartyUpgrades.Preview(troop, direction, Log),
                activate: () =>
                {
                    string name = Text(troop, "Name");
                    Run(troop, "ExecuteTransferSingle");
                    Log.Debug($"Party transfer: one {name} ({roster}).");
                },
                item: () => troop,
                // The row's transfer arrow shows only while the game lets the stack move
                // (IsTroopTransferrable, the PartyTroopTuple prefab, v1.5.7): never on the main
                // hero's row. Where the screen has no arrow, Space has nothing to press.
                refusal: () => Is(troop, "IsTroopTransferrable") ? null : NoActionHere,
                identity: (roster, Text(troop, "StringId")));
        }

        private string TroopText(object troop)
        {
            string name = ReflectionAccess.ReadProperty<string>(troop, "Name", Log) ?? "Troop";
            int number = Number(troop, "Number");
            string text = number > 0 ? $"{name}, {number}" : name;
            int upgradeable = Number(troop, "NumOfReadyToUpgradeTroops");
            if (upgradeable > 0)
            {
                text += $", {upgradeable} ready to upgrade";
                string? targets = PartyUpgrades.Targets(troop, Log);
                if (targets != null)
                {
                    text += $" to {targets}";
                }
            }

            if (Is(troop, "IsRecruitablePrisoner"))
            {
                // Mirror of the sighted "N/M" recruit counter on every prisoner
                // stack — bare "recruitable" misled the field (a stack with zero
                // ready still carried the word).
                int recruitable = Number(troop, "NumOfRecruitablePrisoners");
                text += recruitable > 0
                    ? $", {recruitable} recruitable now"
                    : ", none recruitable yet";
            }

            return text;
        }
    }
}
