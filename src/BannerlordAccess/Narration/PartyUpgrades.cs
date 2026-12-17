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

            int current = PreviewOf(row);
            int next = current < 0
                ? (direction > 0 ? 0 : targets.Count - 1)
                : ((current + direction) % targets.Count + targets.Count) % targets.Count;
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
        /// U on a party row: recruit one from a prisoner stack when the game's own
        /// readiness gate allows it (ExecuteRecruitTroop self-guards on
        /// IsTroopRecruitable — announcing success past a silent refusal was field
        /// round 59's lie), or upgrade one along a single path; two-path troops are
        /// directed to Left/Right.
        /// </summary>
        internal static string? UpgradeOrRecruit(object row, LogService log)
        {
            if (ReflectionAccess.ReadProperty<bool>(row, "IsRecruitablePrisoner", log))
            {
                string name = ReflectionAccess.ReadProperty<string>(row, "Name", log) ?? "prisoner";
                bool ready = ReflectionAccess.ReadProperty<bool>(row, "IsTroopRecruitable", log)
                    && ReflectionAccess.ReadProperty<int>(row, "NumOfRecruitablePrisoners", log) > 0;
                if (!ready)
                {
                    log.Debug($"Recruit refused for {name}: not recruitable yet.");
                    return "None recruitable yet.";
                }

                ReflectionAccess.InvokeParameterlessMethod(row, "ExecuteRecruitTroop", log);
                log.Debug($"Recruited one {name} via ExecuteRecruitTroop.");
                return $"Recruited one {name}.";
            }

            var targets = ReflectionAccess.ReadList(row, "Upgrades", log);
            if (targets.Count == 0)
            {
                return "No upgrades for this troop.";
            }

            if (targets.Count == 1)
            {
                return UpgradeAlong(targets[0], log);
            }

            // Multi-path troops commit to the PREVIEWED path (round 63): Left/Right
            // browse the paths first, U buys one along the chosen one.
            int preview = PreviewOf(row);
            if (preview < 0 || preview >= targets.Count)
            {
                return $"This troop has {targets.Count} upgrade paths. "
                    + "Left and Right preview them, then U upgrades along the previewed path.";
            }

            string? result = UpgradeAlong(targets[preview], log);
            if (result == "Upgraded one.")
            {
                string? name = ReflectionAccess.ReadPropertyAsText(
                    targets[preview], "_upgradeTarget.Name", log);
                if (name != null)
                {
                    return $"Upgraded one to {name}.";
                }
            }

            return result;
        }

        /// <summary>Upgrades one troop along the given target path, honestly refusing with the game's reason.</summary>
        private static string? UpgradeAlong(object target, LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(target, "IsAvailable", log))
            {
                object? hint = ReflectionAccess.ReadProperty<object>(target, "Hint", log);
                return TooltipReader.ReadBasicTooltip(hint, log) ?? "This upgrade is not available.";
            }

            ReflectionAccess.InvokeParameterlessMethod(target, "ExecuteUpgrade", log);
            return "Upgraded one.";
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

            return parts.Count == 0 ? null : string.Join(". ", parts);
        }
    }
}
