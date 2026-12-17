using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The party screen: four rosters, transfers, upgrade previews, and prisoner recruitment.
    /// </summary>
    public static partial class KnownScreens
    {
        private static readonly (string Label, string Property)[] PartyRosters =
        {
            ("Their troops", "OtherPartyTroops"),
            ("Their prisoners", "OtherPartyPrisoners"),
            ("Your troops", "MainPartyTroops"),
            ("Your prisoners", "MainPartyPrisoners"),
        };

        /// <summary>
        /// The party screen's four rosters flattened into one browsable list, each section
        /// announced on its first entry. Space moves one member of the focused stack to
        /// the other side via the row's own ExecuteTransferSingle — the post-battle
        /// "take prisoners and rescued troops" flow — where the row shows its transfer
        /// arrow, and says "No action here." where it does not. Rows carry their upgrade targets by
        /// name and prisoners their real readiness counter (field round 59): the game's
        /// IsRecruitablePrisoner only means "is a prisoner stack" — actual readiness is
        /// IsTroopRecruitable + NumOfRecruitablePrisoners (decompile-verified v1.4.8).
        /// </summary>
        internal static ListSource? CreatePartyRosterSource(object viewModel, Services.LogService log)
        {
            List<(object Row, string Section, bool SectionFirst)> Flatten()
            {
                var flat = new List<(object, string, bool)>();
                foreach ((string label, string property) in PartyRosters)
                {
                    if (!(ReflectionAccess.ReadProperty<object>(viewModel, property, log)
                        is System.Collections.IList rows))
                    {
                        continue;
                    }

                    bool first = true;
                    foreach (object? row in rows)
                    {
                        if (row == null)
                        {
                            continue;
                        }

                        flat.Add((row, label, first));
                        first = false;
                    }
                }

                return flat;
            }

            string TextFor((object Row, string Section, bool SectionFirst) entry)
            {
                string name = ReflectionAccess.ReadProperty<string>(entry.Row, "Name", log) ?? "Troop";
                int number = ReflectionAccess.ReadProperty<int>(entry.Row, "Number", log);
                string text = number > 0 ? $"{name}, {number}" : name;
                int upgradeable = ReflectionAccess.ReadProperty<int>(
                    entry.Row, "NumOfReadyToUpgradeTroops", log);
                if (upgradeable > 0)
                {
                    text += $", {upgradeable} ready to upgrade";
                    string? targets = DescribeUpgradeTargets(entry.Row, log);
                    if (targets != null)
                    {
                        text += $" to {targets}";
                    }
                }

                if (ReflectionAccess.ReadProperty<bool>(entry.Row, "IsRecruitablePrisoner", log))
                {
                    // Mirror of the sighted "N/M" recruit counter on every prisoner
                    // stack — bare "recruitable" misled the field (a stack with zero
                    // ready still carried the word).
                    int recruitable = ReflectionAccess.ReadProperty<int>(
                        entry.Row, "NumOfRecruitablePrisoners", log);
                    text += recruitable > 0
                        ? $", {recruitable} recruitable now"
                        : ", none recruitable yet";
                }

                return entry.SectionFirst ? $"{entry.Section}: {text}" : text;
            }

            return new ListSource(
                count: () => Flatten().Count,
                textAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? TextFor(flat[index]) : Services.FallbackNames.UnnamedItem();
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                // A roster's first row names the roster ("Your troops: ..."): a stop for
                // the heading key (round 95).
                marksAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count && flat[index].SectionFirst
                        ? RowMarks.SectionStart
                        : RowMarks.None;
                },
                activateAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return;
                    }

                    object row = flat[index].Row;
                    string name = ReflectionAccess.ReadProperty<string>(row, "Name", log) ?? "troop";
                    ReflectionAccess.InvokeParameterlessMethod(row, "ExecuteTransferSingle", log);
                    log.Debug($"Party transfer: one {name} ({flat[index].Section}).");
                },
                // The list, and the game's own id of the troop in it (round 147). A troop that
                // is moved can open a row in the list above, and its last one takes its row
                // away: told by its place alone, the cursor then stood on another troop,
                // unheard, and the next Space moved one of those. The game makes every row
                // anew after a reset, so the row itself would not do.
                identities: () => Flatten().ConvertAll(entry =>
                    (object?)(entry.Section, ReflectionAccess.ReadProperty<string>(entry.Row, "StringId", log))),
                // The row's transfer arrow shows only while the game lets the stack move
                // (IsTroopTransferrable, the PartyTroopTuple prefab, v1.5.7): never on the main
                // hero's row. Where the screen has no arrow, Space has nothing to press.
                activationRefusalAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count
                        && !ReflectionAccess.ReadProperty<bool>(flat[index].Row, "IsTroopTransferrable", log)
                        ? NoActionHere
                        : null;
                },
                itemAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? flat[index].Row : null;
                },
                adjustAt: (index, direction) =>
                {
                    // Left/Right PREVIEW the troop's upgrade paths without committing
                    // (round 63, user design — the old immediate upgrade made
                    // comparing paths impossible). U commits to the previewed path.
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return null;
                    }

                    return PreviewUpgradePath(flat[index].Row, direction, log);
                });
        }

        /// <summary>Upgrades one troop along the given target path, honestly refusing with the game's reason.</summary>
        private static string? UpgradeAlong(object target, Services.LogService log)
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
        /// The upgrade targets' names, joined with "or". UpgradeTargetVM exposes no name
        /// property — the name lives on its private _upgradeTarget CharacterObject
        /// (decompile-verified v1.4.8), reached through the field-fallback dotted path.
        /// </summary>
        private static string? DescribeUpgradeTargets(object row, Services.LogService log)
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
        /// The previewed upgrade path per troop row (round 63, user design: browse the
        /// paths BEFORE committing). Keyed weakly by the row VM — a roster refresh
        /// recreates the rows and naturally resets previews; nothing leaks across
        /// screens. The boxed value is the path index; no entry means no preview.
        /// </summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, int[]>
            PartyUpgradePreviews = new System.Runtime.CompilerServices.ConditionalWeakTable<object, int[]>();

        private static int GetUpgradePreview(object row)
        {
            return PartyUpgradePreviews.TryGetValue(row, out int[]? boxed) ? boxed[0] : -1;
        }

        private static void SetUpgradePreview(object row, int pathIndex)
        {
            PartyUpgradePreviews.Remove(row);
            PartyUpgradePreviews.Add(row, new[] { pathIndex });
        }

        /// <summary>
        /// Left/Right on a troop row cycle a PREVIEW of its upgrade paths — nothing is
        /// bought yet: "Path 1 of 2: Imperial Trained Infantryman". U then upgrades one
        /// along the previewed path, and Ctrl+Period opens the previewed troop's
        /// encyclopedia page (tier, class, full skills — the deciding factors; the
        /// sighted hover tooltip carries only costs and requirements, stats live in
        /// the encyclopedia for them too).
        /// </summary>
        private static string? PreviewUpgradePath(object row, int direction, Services.LogService log)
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

            int current = GetUpgradePreview(row);
            int next = current < 0
                ? (direction > 0 ? 0 : targets.Count - 1)
                : ((current + direction) % targets.Count + targets.Count) % targets.Count;
            SetUpgradePreview(row, next);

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
        internal static string? PartyAlternateAction(object item, Services.LogService log)
        {
            if (ReflectionAccess.ReadProperty<bool>(item, "IsRecruitablePrisoner", log))
            {
                string name = ReflectionAccess.ReadProperty<string>(item, "Name", log) ?? "prisoner";
                bool ready = ReflectionAccess.ReadProperty<bool>(item, "IsTroopRecruitable", log)
                    && ReflectionAccess.ReadProperty<int>(item, "NumOfRecruitablePrisoners", log) > 0;
                if (!ready)
                {
                    log.Debug($"Recruit refused for {name}: not recruitable yet.");
                    return "None recruitable yet.";
                }

                ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteRecruitTroop", log);
                log.Debug($"Recruited one {name} via ExecuteRecruitTroop.");
                return $"Recruited one {name}.";
            }

            var targets = ReflectionAccess.ReadList(item, "Upgrades", log);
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
            int preview = GetUpgradePreview(item);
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

        /// <summary>The party screen: four rosters, transfers, upgrade previews, and prisoner recruitment.</summary>
        private static void RegisterParty(ScreenDescriptorRegistry registry)
        {
            // The party screen (movie 'PartyScreen'): troop and prisoner management,
            // including the post-battle "take prisoners and rescued troops" flow. All
            // four rosters browse as one list with section labels; Space moves one of
            // the focused stack across. U upgrades one of the focused troop (or
            // recruits a recruitable prisoner); Period reads the upgrade paths.
            // Enter (Done) and Escape (Cancel) stay native — the leave-behind
            // confirmation dialog already narrates.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Party.PartyVM",
                new ScreenDescriptor("Party")
                {
                    AttachHint = "Up and down browse all rosters. Space moves one to the other side. "
                        + "Left and Right preview a troop's upgrade paths, U upgrades along the "
                        + "previewed path, or recruits one prisoner when the row says "
                        + "recruitable now. Period reads upgrade costs, "
                        + "Ctrl and Period opens the previewed troop's encyclopedia page. "
                        + "Enter confirms, Escape cancels.",
                    CustomListSource = CreatePartyRosterSource,
                    ItemAlternateAction = PartyAlternateAction,
                    // Ctrl+Period opens the PREVIEWED upgrade path's troop page when
                    // Left/Right have previewed one (the deciding-factor stats — tier,
                    // class, skills), else the focused troop's own page.
                    ItemEncyclopediaLink = (item, log) =>
                    {
                        int preview = GetUpgradePreview(item);
                        if (preview >= 0)
                        {
                            var targets = ReflectionAccess.ReadList(item, "Upgrades", log);
                            if (preview < targets.Count)
                            {
                                return ReflectionAccess.ReadProperty<string>(
                                    targets[preview], "_upgradeTarget.EncyclopediaLink", log);
                            }
                        }

                        return ReflectionAccess.ReadProperty<string>(
                            item, "Character.EncyclopediaLink", log);
                    },
                    // Period: the upgrade paths' own tooltips — names, requirements,
                    // costs (the sighted hover on the upgrade arrows).
                    ItemInspect = (item, log) =>
                    {
                        var targets = ReflectionAccess.ReadList(item, "Upgrades", log);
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
                    },
                    SuppressEnterActivation = true,
                    DoneButton = new DoneButton
                    {
                        DisabledProperty = "IsDoneDisabled", CoveredProperty = "IsAnyPopUpOpen", TextProperty = "DoneLbl",
                    },
                });
        }
    }
}
