using System;
using System.Collections.Generic;
using BannerlordAccess.Services;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What a troop of the party screen can become: the names of its upgrade paths, the path
    /// that Left and Right preview before anything is bought (round 63, user design), what U
    /// does along it, and what each path costs. A prisoner has no path to take; there U
    /// recruits one, where the game would.
    /// </summary>
    internal static class PartyUpgrades
    {
        /// <summary>
        /// The previewed upgrade path per troop row (round 63, user design: browse the
        /// paths BEFORE committing). Keyed weakly by the row VM — a roster refresh
        /// recreates the rows and naturally resets previews; nothing leaks across
        /// screens. The boxed value is the path index; no entry means no preview.
        /// </summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, int[]>
            Previews = new System.Runtime.CompilerServices.ConditionalWeakTable<object, int[]>();

        private static int PreviewOf(object row)
        {
            return Previews.TryGetValue(row, out int[]? boxed) ? boxed[0] : -1;
        }

        /// <summary>
        /// The upgrade targets' names, joined with "or". UpgradeTargetVM exposes no name
        /// property — the name lives on its private _upgradeTarget CharacterObject
        /// (decompile-verified v1.4.8), reached through the field-fallback dotted path.
        /// </summary>
        internal static string? Targets(object row, LogService log)
        {
            var names = new List<string>();
            foreach (object target in ReflectionAccess.ReadList(row, "Upgrades", log))
            {
                string? name = ReflectionAccess.ReadPropertyAsText(target, "_upgradeTarget.Name", log);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    names.Add(name!);
                }
            }

            return names.Count == 0 ? null : string.Join(" or ", names);
        }

        /// <summary>
        /// Left/Right on a troop row cycle a PREVIEW of its upgrade paths — nothing is
        /// bought yet: "Path 1 of 2: Imperial Trained Infantryman". U then upgrades one
        /// along the previewed path, and Ctrl+Period opens the previewed troop's
        /// encyclopedia page (tier, class, full skills — the deciding factors; the
        /// sighted hover tooltip carries only costs and requirements, stats live in
        /// the encyclopedia for them too).
        /// </summary>
        internal static string? Preview(object row, int direction, LogService log)
        {
            // Prisoners carry upgrade data but can never pass the XP gate (their
            // stacks hold no troop experience — decompile-verified; field round 66's
            // eternal "not available"): the game rule is recruit first, then train.
            if (ReflectionAccess.ReadProperty<bool>(row, "IsRecruitablePrisoner", log))
            {
                return "Prisoners cannot upgrade. Recruit them into your party first.";
            }

            var targets = ReflectionAccess.ReadList(row, "Upgrades", log);
            if (targets.Count == 0)
            {
                return null;
            }

            int next = Beside(PreviewOf(row), direction, targets.Count);
            Previews.Remove(row);
            Previews.Add(row, new[] { next });

            string name = ReflectionAccess.ReadPropertyAsText(targets[next], "_upgradeTarget.Name", log)
                ?? "unknown troop";
            string availability = ReflectionAccess.ReadProperty<bool>(targets[next], "IsAvailable", log)
                ? string.Empty
                : ", not available";
            return $"Path {next + 1} of {targets.Count}: {name}{availability}";
        }

        /// <summary>
        /// The place that a press of Left or Right comes to: round again at both ends, and from
        /// no place, which is below nought, to the first one or the last. A hero's card goes the
        /// same way.
        /// </summary>
        internal static int Beside(int place, int direction, int count) => place < 0
            ? (direction > 0 ? 0 : count - 1)
            : ((place + direction) % count + count) % count;

        /// <summary>
        /// U on a party row: recruit from a prisoner stack, or upgrade along a single path;
        /// two-path troops are directed to Left/Right. The game takes one, or more while Shift
        /// or Ctrl is held, and both its buttons do nothing, in silence, where it does not let
        /// them. So what went is counted, and where nobody did the reason is said (round 147;
        /// announcing success past a silent refusal was field round 59's lie already).
        /// </summary>
        /// <param name="stillThere">How many of the troop its list holds at the moment.</param>
        internal static string UpgradeOrRecruit(object row, Func<int> stillThere, LogService log)
        {
            if (ReflectionAccess.ReadProperty<bool>(row, "IsRecruitablePrisoner", log))
            {
                int recruited = ScreenRows.Gone(
                    stillThere, () => ReflectionAccess.InvokeParameterlessMethod(row, "ExecuteRecruitTroop", log));
                return recruited > 0
                    ? MoveWords.Did("Recruited", recruited, ReflectionAccess.ReadProperty<string>(row, "Name", log) ?? "prisoner")
                    : "None recruitable yet.";
            }

            var targets = ReflectionAccess.ReadList(row, "Upgrades", log);
            if (targets.Count == 0)
            {
                return "No upgrades for this troop.";
            }

            if (targets.Count == 1)
            {
                return UpgradeAlong(targets[0], named: false, stillThere, log);
            }

            // Multi-path troops commit to the PREVIEWED path (round 63): Left/Right
            // browse the paths first, U buys one along the chosen one.
            int preview = PreviewOf(row);
            if (preview < 0 || preview >= targets.Count)
            {
                return $"This troop has {targets.Count} upgrade paths. "
                    + "Left and Right preview them, then U upgrades along the previewed path.";
            }

            return UpgradeAlong(targets[preview], named: true, stillThere, log);
        }

        /// <summary>
        /// Presses the button of one path. Nobody goes while the experience, the gold or the
        /// horse is missing (UpgradeTargetVM.ExecuteUpgrade, v1.5.7): its tooltip says which.
        /// </summary>
        /// <param name="named">Says what they became, where the troop had more than one way to go.</param>
        private static string UpgradeAlong(object target, bool named, Func<int> stillThere, LogService log)
        {
            int upgraded = ScreenRows.Gone(
                stillThere, () => ReflectionAccess.InvokeParameterlessMethod(target, "ExecuteUpgrade", log));
            if (upgraded <= 0)
            {
                object? hint = ReflectionAccess.ReadProperty<object>(target, "Hint", log);
                return TooltipReader.ReadBasicTooltip(hint, log) ?? "This upgrade is not available.";
            }

            return MoveWords.Upgraded(
                upgraded, named ? ReflectionAccess.ReadPropertyAsText(target, "_upgradeTarget.Name", log) : null);
        }

        /// <summary>
        /// Ctrl+Period opens the PREVIEWED upgrade path's troop page when Left/Right have
        /// previewed one (the deciding-factor stats — tier, class, skills), else the focused
        /// troop's own page.
        /// </summary>
        internal static string? EncyclopediaLink(object row, LogService log)
        {
            int preview = PreviewOf(row);
            if (preview >= 0)
            {
                var targets = ReflectionAccess.ReadList(row, "Upgrades", log);
                if (preview < targets.Count)
                {
                    return ReflectionAccess.ReadProperty<string>(
                        targets[preview], "_upgradeTarget.EncyclopediaLink", log);
                }
            }

            return ReflectionAccess.ReadProperty<string>(row, "Character.EncyclopediaLink", log);
        }

        /// <summary>
        /// Period: the upgrade paths' own tooltips — names, requirements, costs (the sighted
        /// hover on the upgrade arrows).
        /// </summary>
        internal static string? Costs(object row, LogService log)
        {
            var targets = ReflectionAccess.ReadList(row, "Upgrades", log);
            if (targets.Count == 0)
            {
                return null;
            }

            var parts = new List<string>();
            for (int i = 0; i < targets.Count; i++)
            {
                object? hint = ReflectionAccess.ReadProperty<object>(targets[i], "Hint", log);
                string? text = TooltipReader.ReadBasicTooltip(hint, log);
                if (text != null)
                {
                    parts.Add($"Path {i + 1}: {text}");
                }
            }

            return parts.Count == 0 ? null : Sentences.Join(parts);
        }
    }
}
