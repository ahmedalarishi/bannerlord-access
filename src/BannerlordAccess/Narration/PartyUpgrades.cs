using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What a troop of the party screen can become: the names of its upgrade paths, the path
    /// that Left and Right preview before anything is bought (round 63, user design), what U
    /// does along it, and what each path costs. A prisoner has no path to take; there U
    /// recruits one, where the game would.
    /// </summary>
    internal sealed class PartyUpgrades : ScreenRows
    {
        private readonly HeardChoice _heard;
        private readonly bool _saysWhatIsNeeded;

        /// <param name="heard">Where the previewed path is kept, as its place among the troop's paths.</param>
        /// <param name="log">Where a failed read or press is told.</param>
        /// <param name="saysWhatIsNeeded">
        /// Whether a path says behind its name what it needs, or what of it is missing. The popup of
        /// all upgrades has a picture for it under each path's button (round 165), and the open card
        /// of a troop on the party screen has none.
        /// </param>
        internal PartyUpgrades(HeardChoice heard, LogService log, bool saysWhatIsNeeded = false)
            : base(log)
        {
            _heard = heard;
            _saysWhatIsNeeded = saysWhatIsNeeded;
        }

        /// <summary>
        /// The upgrade targets' names, joined with "or". UpgradeTargetVM exposes no name
        /// property — the name lives on its private _upgradeTarget CharacterObject
        /// (decompile-verified v1.4.8), reached through the field-fallback dotted path.
        /// </summary>
        internal string? Targets(object row)
        {
            string[] paths = List(row, "Upgrades")
                .Where(target => NameOf(target) != null)
                .Select(target => Listed(NameOf(target), NeedsOf(target)))
                .ToArray();
            return paths.Length == 0 ? null : string.Join(paths.Any(path => path.Contains(",")) ? ", or " : " or ", paths);
        }

        /// <summary>
        /// Left/Right on a troop row cycle a PREVIEW of its upgrade paths — nothing is
        /// bought yet: "Path 1 of 2: Imperial Trained Infantryman". U then upgrades one
        /// along the previewed path, and Ctrl+Period opens the previewed troop's
        /// encyclopedia page (tier, class, full skills — the deciding factors; the
        /// sighted hover tooltip carries only costs and requirements, stats live in
        /// the encyclopedia for them too).
        /// </summary>
        internal string? Preview(object row, int direction)
        {
            // Prisoners carry upgrade data but can never pass the XP gate (their
            // stacks hold no troop experience — decompile-verified; field round 66's
            // eternal "not available"): the game rule is recruit first, then train.
            if (Is(row, "IsRecruitablePrisoner"))
            {
                return "Prisoners cannot upgrade. Recruit them into your party first.";
            }

            List<object> targets = List(row, "Upgrades");
            if (targets.Count == 0)
            {
                return null;
            }

            int next = HeardChoice.Beside(PlaceHeard(row), direction, targets.Count);
            _heard.Keep(row, next);
            return $"Path {next + 1} of {targets.Count}: " + Listed(
                NameOf(targets[next]) ?? "unknown troop",
                NeedsOf(targets[next]) ?? GoldMissingFor(targets[next]),
                When(!Is(targets[next], "IsAvailable"), "not available"));
        }

        /// <summary>
        /// What a path needs: "needs War Horse", and "War Horse missing" while its picture is red.
        /// A horse is used up, and a perk is needed on the way from a bandit to a soldier. The names
        /// stand in private fields alone, and in the pictures' tooltips behind "Requirement:"
        /// (UpgradeRequirementsVM, read from the game's code, v1.5.7). Null where nothing is needed.
        /// </summary>
        private string? NeedsOf(object target)
        {
            if (!_saysWhatIsNeeded)
            {
                return null;
            }

            object? needs = Read(target, "Requirements");
            string all = Listed(
                Need(Is(needs, "HasItemRequirement"), Is(needs, "IsItemRequirementMet"), () => NameOfKind(Read(needs, "_category"))),
                Need(Is(needs, "HasPerkRequirement"), Is(needs, "IsPerkRequirementMet"), () => Text(needs, "_perk.Name")));
            return all.Length == 0 ? null : all;
        }

        private static string? Need(bool isThere, bool isMet, Func<string> name) =>
            !isThere ? null : isMet ? $"needs {name()}" : $"{name()} missing";

        /// <summary>A kind of item gives its name through a method alone (ItemCategory.GetName, v1.5.7).</summary>
        private string NameOfKind(object? category) =>
            (ReflectionAccess.InvokeParameterlessFunction(category, "GetName", Log)?.ToString() ?? string.Empty).Trim();

        /// <summary>
        /// Where a path's button is red and nothing that it needs is missing, it is the gold. The
        /// price on the troop's row is the first path's alone (PartyCharacterVM.InitializeUpgrades, v1.5.7).
        /// </summary>
        private string? GoldMissingFor(object target) =>
            When(_saysWhatIsNeeded && Is(target, "IsInsufficient"), $"not enough {Words.Say(PictureWords.Denars)}");

        /// <summary>
        /// U on a party row: recruit from a prisoner stack, or upgrade along a single path;
        /// two-path troops are directed to Left/Right. The game takes one, or more while Shift
        /// or Ctrl is held, and both its buttons do nothing, in silence, where it does not let
        /// them. So what went is counted, and where nobody did the reason is said (round 147;
        /// announcing success past a silent refusal was field round 59's lie already).
        /// </summary>
        /// <param name="stillThere">How many of the troop its list holds at the moment.</param>
        internal string UpgradeOrRecruit(object row, Func<int> stillThere)
        {
            if (Is(row, "IsRecruitablePrisoner"))
            {
                // The game recruits from your prisoners alone (PartyScreenLogic
                // .IsPrisonerRecruitable, read from the game's code, v1.5.7).
                if (!Is(row, "IsPrisonerOfPlayer"))
                {
                    return "Move them to your side first.";
                }

                int recruited = Gone(stillThere, () => Run(row, "ExecuteRecruitTroop"));
                string name = Text(row, "Name");
                return recruited > 0
                    ? MoveWords.Did("Recruited", recruited, name.Length > 0 ? name : "prisoner")
                    : "None recruitable yet.";
            }

            List<object> targets = List(row, "Upgrades");
            if (targets.Count == 0)
            {
                return "No upgrades for this troop.";
            }

            if (targets.Count == 1)
            {
                return UpgradeAlong(targets[0], named: false, stillThere);
            }

            // Multi-path troops commit to the PREVIEWED path (round 63): Left/Right
            // browse the paths first, U buys one along the chosen one.
            return PreviewedOf(row, targets) is object previewed
                ? UpgradeAlong(previewed, named: true, stillThere)
                : $"This troop has {targets.Count} upgrade paths. "
                    + KeyNames.In("Left and Right preview them, then {U} upgrades along the previewed path.");
        }

        /// <summary>
        /// Presses the button of one path. Nobody goes while the experience, the gold or the
        /// horse is missing (UpgradeTargetVM.ExecuteUpgrade, v1.5.7): its tooltip says which.
        /// </summary>
        /// <param name="named">Says what they became, where the troop had more than one way to go.</param>
        private string UpgradeAlong(object target, bool named, Func<int> stillThere)
        {
            int upgraded = Gone(stillThere, () => Run(target, "ExecuteUpgrade"));
            return upgraded > 0
                ? MoveWords.Upgraded(upgraded, named ? NameOf(target) : null)
                : Tooltip(target, "Hint") ?? "This upgrade is not available.";
        }

        /// <summary>
        /// How many of a troop a list of the screen's holds now. Its row would not do: when the
        /// last ones are upgraded or recruited, the game takes the row away with its old number
        /// on it (PartyVM.UpgradeTroop and RecruitTroop, v1.5.7).
        /// </summary>
        /// <param name="party">The party screen's view model.</param>
        /// <param name="list">Its property with the list.</param>
        /// <param name="id">The game's own id of the troop.</param>
        internal int HowMany(object party, string list, string id) =>
            List(party, list).Where(troop => Text(troop, "StringId") == id).Sum(troop => Number(troop, "Number"));

        /// <summary>
        /// Ctrl+Period opens the PREVIEWED upgrade path's troop page when Left/Right have
        /// previewed one (the deciding-factor stats — tier, class, skills), else the focused
        /// troop's own page.
        /// </summary>
        internal string Page(object row) => PreviewedOf(row, List(row, "Upgrades")) is object previewed
            ? Text(previewed, "_upgradeTarget.EncyclopediaLink")
            : Text(row, "Character.EncyclopediaLink");

        /// <summary>
        /// Period: the upgrade paths' own tooltips — names, requirements, costs (the sighted
        /// hover on the upgrade arrows).
        /// </summary>
        internal string? Costs(object row)
        {
            string costs = Said(List(row, "Upgrades")
                .Select((target, place) => Tooltip(target, "Hint") is string cost ? $"Path {place + 1}: {cost}" : null)
                .ToArray());
            return costs.Length == 0 ? null : costs;
        }

        private string? NameOf(object target) => Text(target, "_upgradeTarget.Name") is { Length: > 0 } name ? name : null;

        /// <summary>The place of the path heard last on this row; -1 where none was.</summary>
        private int PlaceHeard(object row) => _heard.On(row) is int place ? place : -1;

        /// <summary>The path heard last on this row, among those it has now; null where none was.</summary>
        private object? PreviewedOf(object row, List<object> targets) => targets.ElementAtOrDefault(PlaceHeard(row));
    }
}
