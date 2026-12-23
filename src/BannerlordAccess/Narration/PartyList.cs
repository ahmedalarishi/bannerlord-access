using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The party screen's four rosters as one browsable list, each named on its first row with
    /// its size, which is a stop for the heading key (round 95). Those of the other side go by
    /// the name that the screen writes over it (round 158). Space moves one member of the focused
    /// stack to the other side via the row's own ExecuteTransferSingle — the post-battle
    /// "take prisoners and rescued troops" flow — where the row shows its transfer arrow, and
    /// says "No action here." where it does not. It says what was moved (round 147). Left, Right
    /// and U are a troop's upgrade paths (<see cref="PartyUpgrades"/>), and on a hero's row what
    /// the card offers there (<see cref="PartyHeroCard"/>, round 159). Rows carry
    /// their upgrade targets by name and prisoners their real readiness counter (field round 59):
    /// the game's IsRecruitablePrisoner only means "is a prisoner stack" — actual readiness is
    /// IsTroopRecruitable + NumOfRecruitablePrisoners (decompile-verified v1.4.8).
    /// Every row has an identity (round 147), the list and the game's own id of the troop in
    /// it. A troop that is moved can open a row in the list above, and its last one takes its
    /// row away: told by its place alone, the cursor then stood on another troop, unheard, and
    /// the next Space moved one of those. The game makes every row anew after a reset, so the
    /// row itself would not do.
    /// </summary>
    internal sealed class PartyList : ScreenRows
    {
        private const string MembersShown = "AreMembersRelevantOnCurrentMode";
        private const string PrisonersShown = "ArePrisonersRelevantOnCurrentMode";

        /// <summary>
        /// The rosters in the order they are read: the mod's name for each; on the other side,
        /// whose own name goes first (<see cref="NameOf"/>), the screen's word for its kind; the
        /// game's list, the flag that the screen shows its kind now, how many it has room for,
        /// zero where the game sets no limit, and the tooltip over the heading that tells what the
        /// limit is made of; and of the troops, how many are of which kind.
        /// The game fills all four in every mode. Where
        /// only troops are handled, as when a garrison gets some, the screen hides the prisoners
        /// with their headings, and where only prisoners are, the troops
        /// (PartyVM.InitializeTroopLists and the PartyScreen prefab, v1.5.7).
        /// </summary>
        private static readonly (string Name, string? Kind, string Property, string Shown, string Limit, string LimitHint, string? Composition)[] Rosters =
        {
            ("Their troops", "TroopsLabel", "OtherPartyTroops", MembersShown,
                "PartyScreenLogic.LeftPartyMembersSizeLimit", "OtherPartyTroopSizeLimitHint", "OtherPartyComposition"),
            ("Their prisoners", "PrisonersLabel", "OtherPartyPrisoners", PrisonersShown,
                "PartyScreenLogic.LeftPartyPrisonersSizeLimit", "OtherPartyPrisonerSizeLimitHint", null),
            ("Your troops", null, "MainPartyTroops", MembersShown,
                "PartyScreenLogic.RightPartyMembersSizeLimit", "MainPartyTroopSizeLimitHint", "MainPartyComposition"),
            ("Your prisoners", null, "MainPartyPrisoners", PrisonersShown,
                "PartyScreenLogic.RightPartyPrisonersSizeLimit", "MainPartyPrisonerSizeLimitHint", null),
        };

        /// <summary>The four pictures under a side's name: the number beside each, and the tooltip that names it (PartyComposition.xml, v1.5.7).</summary>
        private static readonly (string Count, string Name)[] KindsOfTroops =
        {
            ("InfantryCount", "InfantryHint.HintText"),
            ("RangedCount", "RangedHint.HintText"),
            ("CavalryCount", "CavalryHint.HintText"),
            ("HorseArcherCount", "HorseArcherHint.HintText"),
        };

        /// <summary>The screen's four buttons that move everybody, which Q, E, A and D press too.</summary>
        internal static readonly BulkMove[] BulkMoves =
        {
            MoveOfAll("ExecuteTransferAllOtherTroops", "troop", "taken", "OtherPartyTroops", yours: "MainPartyTroops"),
            MoveOfAll("ExecuteTransferAllMainTroops", "troop", "given", "MainPartyTroops", yours: "MainPartyTroops"),
            MoveOfAll("ExecuteTransferAllOtherPrisoners", "prisoner", "taken", "OtherPartyPrisoners", yours: "MainPartyPrisoners"),
            MoveOfAll("ExecuteTransferAllMainPrisoners", "prisoner", "given", "MainPartyPrisoners", yours: "MainPartyPrisoners"),
        };

        private readonly object _viewModel;

        // What Left and Right said last, for U: one memory for a troop's paths and a hero's card.
        private readonly HeardChoice _heard = new HeardChoice();

        private readonly PartyUpgrades _upgrades;

        private readonly PartyHeroCard _card;

        /// <param name="viewModel">The party screen's.</param>
        /// <param name="log">Where a failed read or press is told.</param>
        /// <param name="left">Where the row is kept that a talk begins on (round 164); left out where the list is made for one answer.</param>
        internal PartyList(object viewModel, LogService log, RowToComeBackTo? left = null)
            : base(log)
        {
            _viewModel = viewModel;
            _upgrades = new PartyUpgrades(_heard, log);
            _card = new PartyHeroCard(viewModel, _heard, left, log);
        }

        /// <summary>The rows, made anew from the screen at each read: the rosters that it shows now.</summary>
        internal List<PanelRow> BuildRows()
        {
            var rows = new List<PanelRow>();
            foreach ((string name, string? kind, string property, string shown, string limit, string limitHint, _) in Rosters)
            {
                if (Is(_viewModel, shown))
                {
                    AddRoster(rows, () => NameOf(name, kind), property, limit, limitHint);
                }
            }

            return rows;
        }

        /// <summary>
        /// Whose the other side is, for the screen's opening: a garrison, a dungeon, a party.
        /// Null where it is nobody's. The screen writes "Dismiss" over it then, for want of a
        /// name: after a battle, on the screen opened from the map, and for an alley of yours,
        /// whose name the game does not hand on (PartyVM.InitializeStaticInformation and
        /// PartyScreenHelper, read from the game's code, v1.5.7).
        /// </summary>
        internal string? OtherSide()
        {
            bool isNobodys = Read(_viewModel, "PartyScreenLogic.LeftOwnerParty") == null
                && Text(_viewModel, "PartyScreenLogic.LeftPartyName").Length == 0;
            return isNobodys ? null : NameOverTheOtherSide();
        }

        private string NameOverTheOtherSide() => Text(_viewModel, "OtherPartyNameLbl");

        /// <summary>
        /// F1 (round 164): what the screen shows beside its lists. First what the changes do once
        /// they are confirmed, by the game's own sentences in the screen's order, each of them there
        /// only while it has something to say, and with the tooltip that names the horses. Then the
        /// bar of a mission that wants troops, which an alley of yours has too: it counts the healthy
        /// ones, and has no words. Then how many of each kind a side has, a kind with none left out
        /// (PartyVM and PartyScreen.xml, read from the game's code, v1.5.7).
        /// </summary>
        internal string Summary()
        {
            string horses = Text(_viewModel, "HorseChangeText");
            var parts = new List<string?>
            {
                Text(_viewModel, "MoraleChangeText"),
                Text(_viewModel, "GoldChangeText"),
                horses,
                horses.Length > 0 ? Tooltip(_viewModel, "UsedHorsesHint") : null,
                Text(_viewModel, "InfluenceChangeText"),
                Is(_viewModel, "ShowQuestProgress")
                    ? $"Progress bar: {Number(_viewModel, "QuestProgressCurrentCount")} of {Number(_viewModel, "QuestProgressRequiredCount")}"
                    : null,
            };
            parts.AddRange(Rosters.Where(roster => roster.Composition != null)
                .Select(roster => Kinds(NameOf(roster.Name, roster.Kind), Read(_viewModel, roster.Composition!))));
            return Said(parts.ToArray());
        }

        /// <summary>"Your troops: Infantry 20, Archers 12"; null for a side without troops.</summary>
        private string? Kinds(string side, object? composition)
        {
            string kinds = Listed(KindsOfTroops
                .Select(kind => Number(composition, kind.Count) is int count && count > 0 ? $"{Text(composition, kind.Name)} {count}" : null)
                .ToArray());
            return kinds.Length > 0 ? LabelValue.Join(side, kinds) : null;
        }

        /// <summary>
        /// What a roster is called. The other side's go by the name that the screen writes over
        /// that side, and by their kind behind it where both kinds are shown: "Phasos,
        /// prisoners". Where one kind is, the name tells it alone: "Prisoners of Poros". With one
        /// kind and nobody's side, which is an alley, the kind is the name: "Dismiss" would be
        /// wrong for those who stay there. The mod's own name stands in where one of these words
        /// is missing.
        /// </summary>
        private string NameOf(string name, string? kind)
        {
            if (kind == null)
            {
                return name;
            }

            string itsKind = Text(_viewModel, kind);
            string[] words = Is(_viewModel, MembersShown) && Is(_viewModel, PrisonersShown)
                ? new[] { NameOverTheOtherSide(), itsKind.ToLowerInvariant() }
                : new[] { OtherSide() ?? itsKind };
            return words.All(word => word.Length > 0) ? Listed(words) : name;
        }

        private static BulkMove MoveOfAll(string method, string whom, string done, string from, string yours) =>
            new BulkMove(method, (viewModel, log) => new PartyList(viewModel, log).WatchAll(whom, done, from, yours));

        /// <summary>
        /// The game moves everybody of one list, as many as the other side has room for
        /// (PartyScreenLogic.TransferAllTroops, v1.5.7). How many are yours then is said with
        /// it: on the screen opened from the map, E sends your whole party away, and Enter lets
        /// it go without asking.
        /// </summary>
        private Func<string> WatchAll(string whom, string done, string from, string yours)
        {
            int before = Movable(from);
            return () =>
            {
                int left = Movable(from);
                return MoveWords.Many(
                    whom, done, before - left, left, $"Yours: {List(_viewModel, yours).Sum(troop => Number(troop, "Number"))}.");
            };
        }

        /// <summary>How many of a list may go. The player never may; whoever is locked may, by hand.</summary>
        private int Movable(string property) =>
            List(_viewModel, property).Where(troop => Is(troop, "IsTroopTransferrable")).Sum(troop => Number(troop, "Number"));

        private void AddRoster(List<PanelRow> rows, Func<string> name, string property, string limit, string limitHint)
        {
            List<object> troops = List(_viewModel, property);
            string Named() => $"{name()}, {Size(troops, Number(_viewModel, limit))}";
            string? MadeOf() => Tooltip(_viewModel, limitHint);

            // The screen keeps the heading over an empty roster. It is worth a row while it
            // says how much room there is, and a bare zero is not.
            if (troops.Count == 0 && Number(_viewModel, limit) > 0)
            {
                rows.Add(PanelRow.Heading(Named, identity: property, item: Details(MadeOf)));
            }

            int first = rows.Count;
            foreach (object troop in troops)
            {
                bool opens = rows.Count == first;
                rows.Add(TroopRow(troop, property, opens ? Named : null, opens ? MadeOf : null));
            }

            StartSection(rows, first);
        }

        /// <summary>
        /// A roster's size as the screen's heading has it, "47/60 (45 + 2w)": everybody in it,
        /// of as many as there is room for, and how many of them are wounded, prisoners too
        /// (PartyVM.PopulatePartyListLabel, v1.5.7).
        /// </summary>
        private string Size(List<object> troops, int limit)
        {
            int all = troops.Sum(troop => Number(troop, "Number"));
            int wounded = troops.Sum(troop => Number(troop, "WoundedCount"));
            return Listed(limit > 0 ? $"{all} of {limit}" : $"{all}", When(wounded > 0, $"{wounded} wounded"));
        }

        /// <param name="opening">On a list's first row the list's heading, which goes first; else none.</param>
        /// <param name="openingDetails">What the mouse shows over that heading, for Period, behind what the troop itself has (round 164).</param>
        private PanelRow TroopRow(object troop, string property, Func<string>? opening, Func<string?>? openingDetails)
        {
            string id = Text(troop, "StringId");
            object row = (property, id);
            int StillThere() => HowMany(property, id);
            return new PanelRow(
                text: () => opening == null ? TroopText(troop) : $"{opening()}: {TroopText(troop)}",
                // Left/Right PREVIEW the troop's upgrade paths without committing
                // (round 63, user design — the old immediate upgrade made
                // comparing paths impossible). U commits to the previewed path.
                // A hero has no such paths: there it is what the card offers (round 159).
                adjust: direction => _card.HasButtons(troop) ? _card.Step(troop, direction) : _upgrades.Preview(troop, direction),
                activateForResult: () =>
                {
                    int moved = Gone(StillThere, () => Run(troop, "ExecuteTransferSingle"));
                    return MoveWords.Did("Moved", moved, Text(troop, "Name"), onlyOne: Is(troop, "IsHero"));
                },
                alternate: () => _card.HasButtons(troop) ? _card.Press(troop, row) : _upgrades.UpgradeOrRecruit(troop, StillThere),
                focus: _heard.Forget,
                item: Details(
                    () => TooltipReader.Together(new[] { _card.Hints(troop) ?? _upgrades.Costs(troop), openingDetails?.Invoke() }),
                    page: () => _upgrades.Page(troop)),
                // The row's transfer arrow shows only while the game lets the stack move
                // (IsTroopTransferrable, the PartyTroopTuple prefab, v1.5.7): never on the main
                // hero's row. Where the screen has no arrow, Space has nothing to press.
                refusal: () => Is(troop, "IsTroopTransferrable") ? null : NoActionHere,
                identity: row);
        }

        /// <summary>
        /// How many of a troop a list of the game's holds now. Its row would not do: when the
        /// last ones are upgraded or recruited, the game takes the row away with its old number
        /// on it (PartyVM.UpgradeTroop and RecruitTroop, v1.5.7).
        /// </summary>
        private int HowMany(string property, string id) =>
            List(_viewModel, property).Where(troop => Text(troop, "StringId") == id).Sum(troop => Number(troop, "Number"));

        private string TroopText(object troop)
        {
            string name = ReflectionAccess.ReadProperty<string>(troop, "Name", Log) ?? "Troop";
            int number = Number(troop, "Number");
            string text = number > 0 ? $"{name}, {number}" : name;
            if (Wounds(troop) is string wounds)
            {
                text += $", {wounds}";
            }

            int upgradeable = Number(troop, "NumOfReadyToUpgradeTroops");
            if (upgradeable > 0)
            {
                text += $", {upgradeable} ready to upgrade";
                string? targets = _upgrades.Targets(troop);
                if (targets != null)
                {
                    text += $" to {targets}";
                }
            }

            // Only on your side: the other side's rows have no such mark, and nobody recruits
            // there (PartyTroopTupleLeft.xml and PartyScreenLogic.IsPrisonerRecruitable, read from
            // the game's code, v1.5.7; round 164).
            if (Is(troop, "IsRecruitablePrisoner") && Is(troop, "IsPrisonerOfPlayer"))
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

        /// <summary>
        /// What the row shows of its wounded (round 147, the owner's choice): their number, which
        /// the screen writes behind the healthy ones, "3+2w", and never for prisoners; on a
        /// hero's row the state of the health bar, which stands there in place of a number
        /// (PartyCharacterVM.TroopNum and the PartyTroopTuple prefab, v1.5.7).
        /// </summary>
        private string? Wounds(object troop)
        {
            if (Is(troop, "IsHero"))
            {
                return When(Is(troop, "IsHeroWounded"), "wounded");
            }

            int wounded = Number(troop, "WoundedCount");
            return When(wounded > 0 && !Is(troop, "IsPrisoner"), $"{wounded} wounded");
        }
    }
}
