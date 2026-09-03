using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Every screen the mod narrates, as data. Adding a screen means adding a registration
    /// here — no new hook code. Type names are strings so nothing here loads game assemblies.
    /// All names below are verified against decompiled v1.4.7 binaries.
    /// </summary>
    public static class KnownScreens
    {
        private static readonly string[] TutorialSlotProperties =
        {
            "CenterItem", "LeftItem", "RightItem", "TopItem", "BottomItem",
            "LeftBottomItem", "LeftTopItem", "RightBottomItem", "RightTopItem",
        };

        /// <summary>Reads the first enabled tutorial slot's title, description, and step count.</summary>
        /// <summary>
        /// Flattens the recruitment popup's nested shape (VolunteerList: one entry per
        /// notable, each with a Troops list) into a single browsable list. Everything is
        /// re-read live per call; empty slots are skipped; the first troop of each notable
        /// is prefixed with the notable's name.
        /// </summary>
        /// <summary>
        /// The quest journal's two levels: quests (active, then old, with section labels)
        /// and a quest's log entries (stages). Right drills into the log, Left returns;
        /// browsing selects the quest in the game; Space toggles tracking.
        /// </summary>
        private static ListSource? CreateQuestsSource(object viewModel, Services.LogService log)
        {
            object? currentQuest = null;

            List<object> ListOf(object host, string property)
            {
                var items = new List<object>();
                if (ReflectionAccess.ReadProperty<object>(host, property, log)
                    is System.Collections.IList list)
                {
                    foreach (object? item in list)
                    {
                        if (item != null)
                        {
                            items.Add(item);
                        }
                    }
                }

                return items;
            }

            List<(object Quest, string Section, bool First)> QuestsFlat()
            {
                var flat = new List<(object, string, bool)>();
                bool first = true;
                foreach (object quest in ListOf(viewModel, "ActiveQuestsList"))
                {
                    flat.Add((quest, "Active quests", first));
                    first = false;
                }

                first = true;
                foreach (object quest in ListOf(viewModel, "OldQuestsList"))
                {
                    flat.Add((quest, "Old quests", first));
                    first = false;
                }

                return flat;
            }

            string QuestText((object Quest, string Section, bool First) entry)
            {
                var parts = new List<string>();
                parts.Add(ReflectionAccess.ReadProperty<string>(entry.Quest, "Name", log) ?? "Quest");
                string? remaining =
                    ReflectionAccess.ReadProperty<string>(entry.Quest, "RemainingDaysTextCombined", log);
                if (!string.IsNullOrWhiteSpace(remaining))
                {
                    parts.Add(remaining!);
                }

                if (ReflectionAccess.ReadProperty<bool>(entry.Quest, "IsMainQuest", log))
                {
                    parts.Add("main quest");
                }

                if (ReflectionAccess.ReadProperty<bool>(entry.Quest, "IsTracked", log))
                {
                    parts.Add("tracked");
                }

                if (ReflectionAccess.ReadProperty<bool>(entry.Quest, "IsCompleted", log))
                {
                    parts.Add("completed");
                }

                string text = string.Join(", ", parts);
                return entry.First ? $"{entry.Section}: {text}" : text;
            }

            string StageText(object stage)
            {
                string? date = ReflectionAccess.ReadProperty<string>(stage, "DateText", log);
                string? description = ReflectionAccess.ReadProperty<string>(stage, "DescriptionText", log);
                string text = string.IsNullOrWhiteSpace(description) ? "Log entry" : description!;
                return string.IsNullOrWhiteSpace(date) ? text : $"{date}. {text}";
            }

            return new ListSource(
                count: () => currentQuest == null ? QuestsFlat().Count : ListOf(currentQuest, "Stages").Count,
                textAt: index =>
                {
                    if (currentQuest == null)
                    {
                        var quests = QuestsFlat();
                        return index >= 0 && index < quests.Count ? QuestText(quests[index]) : "Unnamed item";
                    }

                    var stages = ListOf(currentQuest, "Stages");
                    return index >= 0 && index < stages.Count ? StageText(stages[index]) : "Unnamed item";
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    if (currentQuest != null)
                    {
                        return; // log entries have no action
                    }

                    var quests = QuestsFlat();
                    if (index >= 0 && index < quests.Count)
                    {
                        ReflectionAccess.InvokeParameterlessMethod(
                            quests[index].Quest, "ExecuteToggleQuestTrack", log);
                    }
                },
                itemAt: index =>
                {
                    if (currentQuest == null)
                    {
                        var quests = QuestsFlat();
                        return index >= 0 && index < quests.Count ? quests[index].Quest : null;
                    }

                    var stages = ListOf(currentQuest, "Stages");
                    return index >= 0 && index < stages.Count ? stages[index] : null;
                },
                adjustAt: (index, direction) =>
                {
                    if (direction > 0 && currentQuest == null)
                    {
                        var quests = QuestsFlat();
                        if (index >= 0 && index < quests.Count)
                        {
                            currentQuest = quests[index].Quest;
                            int entries = ListOf(currentQuest, "Stages").Count;
                            string name = ReflectionAccess.ReadProperty<string>(currentQuest, "Name", log)
                                ?? "Quest";
                            string noun = entries == 1 ? "log entry" : "log entries";
                            return $"{name}. {entries} {noun}. Left goes back.";
                        }
                    }
                    else if (direction < 0 && currentQuest != null)
                    {
                        currentQuest = null;
                        return $"Quests. {QuestsFlat().Count} total.";
                    }

                    return null;
                });
        }

        /// <summary>
        /// The save/load screen's two levels: campaigns (save groups) and their saves.
        /// The pilot of the Left/Right drill design: Right opens the focused campaign,
        /// Left returns to the campaign list. Browsing a save invokes its
        /// ExecuteSelection (via ItemFocusMethod), so the game's own Enter (load or
        /// overwrite) and Delete keys act on the focused save.
        /// </summary>
        private static ListSource? CreateSaveLoadSource(object viewModel, Services.LogService log)
        {
            object? currentGroup = null;

            List<object> SavesOf(object group)
            {
                var saves = new List<object>();
                if (ReflectionAccess.ReadProperty<object>(group, "SavedGamesList", log)
                    is System.Collections.IList list)
                {
                    foreach (object? save in list)
                    {
                        if (save != null)
                        {
                            saves.Add(save);
                        }
                    }
                }

                return saves;
            }

            List<object> Groups()
            {
                var groups = new List<object>();
                if (ReflectionAccess.ReadProperty<object>(viewModel, "SaveGroups", log)
                    is System.Collections.IList list)
                {
                    foreach (object? group in list)
                    {
                        if (group != null && SavesOf(group).Count > 0)
                        {
                            groups.Add(group);
                        }
                    }
                }

                return groups;
            }

            List<object> Items() => currentGroup == null ? Groups() : SavesOf(currentGroup);

            string GroupText(object group)
            {
                List<object> saves = SavesOf(group);
                string? name = saves.Count > 0
                    ? ReflectionAccess.ReadProperty<string>(saves[0], "CharacterNameText", log)
                    : null;
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = ReflectionAccess.ReadProperty<string>(group, "IdentifierID", log) ?? "Campaign";
                }

                string noun = saves.Count == 1 ? "save" : "saves";
                return $"{name}, {saves.Count} {noun}";
            }

            string SaveText(object save)
            {
                var parts = new List<string>();
                string? name = ReflectionAccess.ReadProperty<string>(save, "NameText", log);
                parts.Add(string.IsNullOrWhiteSpace(name) ? "Save" : name!);
                string? level = ReflectionAccess.ReadProperty<string>(save, "LevelText", log);
                if (!string.IsNullOrWhiteSpace(level))
                {
                    parts.Add($"level {level}");
                }

                string? gameTime = ReflectionAccess.ReadProperty<string>(save, "GameTimeText", log);
                if (!string.IsNullOrWhiteSpace(gameTime))
                {
                    parts.Add(gameTime!);
                }

                string real = $"{ReflectionAccess.ReadProperty<string>(save, "RealTimeText1", log)} "
                    + $"{ReflectionAccess.ReadProperty<string>(save, "RealTimeText2", log)}";
                if (!string.IsNullOrWhiteSpace(real.Trim()))
                {
                    parts.Add($"saved {real.Trim()}");
                }

                if (ReflectionAccess.ReadProperty<bool>(save, "IsCorrupted", log))
                {
                    parts.Add("corrupted");
                }

                return string.Join(", ", parts);
            }

            return new ListSource(
                count: () => Items().Count,
                textAt: index =>
                {
                    var items = Items();
                    if (index < 0 || index >= items.Count)
                    {
                        return "Unnamed item";
                    }

                    return currentGroup == null ? GroupText(items[index]) : SaveText(items[index]);
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    // Space: at save level, the row's own load/overwrite flow (it shows the
                    // game's confirmation inquiries itself). At group level, a no-op —
                    // Right is the drill key.
                    if (currentGroup == null)
                    {
                        return;
                    }

                    var items = Items();
                    if (index >= 0 && index < items.Count)
                    {
                        ReflectionAccess.InvokeParameterlessMethod(items[index], "ExecuteSaveLoad", log);
                    }
                },
                itemAt: index =>
                {
                    var items = Items();
                    return index >= 0 && index < items.Count ? items[index] : null;
                },
                adjustAt: (index, direction) =>
                {
                    if (direction > 0 && currentGroup == null)
                    {
                        var groups = Groups();
                        if (index >= 0 && index < groups.Count)
                        {
                            currentGroup = groups[index];
                            return $"{GroupText(currentGroup)}. Up and down browse saves, Left goes back.";
                        }
                    }
                    else if (direction < 0 && currentGroup != null)
                    {
                        currentGroup = null;
                        int count = Groups().Count;
                        string noun = count == 1 ? "campaign" : "campaigns";
                        return $"Campaigns. {count} {noun}.";
                    }

                    return null;
                });
        }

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
        /// "take prisoners and rescued troops" flow. Rows carry their upgrade targets by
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
                    return index >= 0 && index < flat.Count ? TextFor(flat[index]) : "Unnamed item";
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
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
            foreach (object target in KingdomItems(row, "Upgrades", log))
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

            var targets = KingdomItems(row, "Upgrades", log);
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

            var targets = KingdomItems(item, "Upgrades", log);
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

        /// <summary>
        /// The battle scoreboard: silent until the player holds Tab (live snapshot) or the
        /// battle ends (result plus both sides' numbers). Sides are labeled by
        /// IsPlayerSide, and the numbers come from each side's Score stats VM
        /// (Remaining/Dead/Wounded, decompile-verified).
        /// </summary>
        private static string? ComposeScoreboard(object viewModel, Services.LogService log)
        {
            bool isOver = ReflectionAccess.ReadProperty<bool>(viewModel, "IsOver", log);
            bool shown = ReflectionAccess.ReadProperty<bool>(viewModel, "ShowScoreboard", log);
            if (!isOver && !shown)
            {
                return null;
            }

            var parts = new List<string>();
            if (isOver)
            {
                string? result = ReflectionAccess.ReadProperty<string>(viewModel, "BattleResult", log);
                if (!string.IsNullOrWhiteSpace(result))
                {
                    parts.Add($"Battle over. {result}");
                }
            }

            AppendScoreboardSide(parts, viewModel, "Defenders", log);
            AppendScoreboardSide(parts, viewModel, "Attackers", log);
            if (isOver && parts.Count > 0)
            {
                // Both scoreboard views map Confirm to ExecuteQuitAction once the battle
                // is over (decompile-verified), and without this line
                // nothing says so.
                parts.Add("Press Enter to continue");
            }

            return parts.Count == 0 ? null : string.Join(". ", parts) + ".";
        }

        private static void AppendScoreboardSide(
            List<string> parts, object viewModel, string sideProperty, Services.LogService log)
        {
            object? side = ReflectionAccess.ReadProperty<object>(viewModel, sideProperty, log);
            if (side == null)
            {
                return;
            }

            object? score = ReflectionAccess.ReadProperty<object>(side, "Score", log);
            if (score == null)
            {
                return;
            }

            string label = ReflectionAccess.ReadProperty<bool>(side, "IsPlayerSide", log)
                ? "Your side"
                : "Enemy side";
            int remaining = ReflectionAccess.ReadProperty<int>(score, "Remaining", log);
            int dead = ReflectionAccess.ReadProperty<int>(score, "Dead", log);
            int wounded = ReflectionAccess.ReadProperty<int>(score, "Wounded", log);
            parts.Add($"{label}: {remaining} remaining, {dead} dead, {wounded} wounded");
        }

        /// <summary>
        /// The battle order bar's set list with their function keys, read live: "Battle
        /// orders. F1 Movement, F2 Facing, ... F9 goes back." Spoken once when the order
        /// UI arrives and again on Ctrl+O review; opening a set and executing orders
        /// announce through the order system's own static events (see the mission
        /// behavior), not through this composer.
        /// </summary>
        private static string? ComposeOrderSets(object viewModel, Services.LogService log)
        {
            if (!(ReflectionAccess.ReadProperty<object>(viewModel, "OrderSets", log)
                is System.Collections.IList sets) || sets.Count == 0)
            {
                return null;
            }

            var parts = new List<string>();
            for (int i = 0; i < sets.Count; i++)
            {
                object? set = sets[i];
                if (set == null)
                {
                    continue;
                }

                string? name = ReflectionAccess.ReadProperty<string>(set, "Name", log);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    parts.Add($"F{i + 1} {name}");
                }
            }

            return parts.Count == 0
                ? null
                : $"Battle orders. {string.Join(", ", parts)}. F9 goes back. Digits select formations.";
        }

        /// <summary>
        /// The settlement menu's people panel: notables and parties at this location. Space
        /// on a person opens their portrait context menu and invokes its first action —
        /// Conversation (decompile-verified population order) — so Space means "talk".
        /// </summary>
        private static ListSource? CreateSettlementPeopleSource(object viewModel, Services.LogService log)
        {
            string Val(string property) =>
                ReflectionAccess.ReadProperty<string>(viewModel, property, log) ?? string.Empty;

            // The overlay's *Lbl properties carry the NUMBERS as strings (the inverse of
            // the usual label trap — decompile-verified: ProsperityLbl = prosperity int,
            // Hearth for villages; non-fortifications read "-"). Skipped when absent.
            // Right on a stat row reads its hover tooltip — the same breakdown sighted
            // players get on the icon (parity rule: they see it, the mod reads it).
            void AddStat(
                List<PanelRow> rows, string label, string valueProperty, string? changeProperty,
                string? hintProperty = null)
            {
                string initial = Val(valueProperty);
                if (initial.Length == 0 || initial == "-")
                {
                    return;
                }

                rows.Add(new PanelRow(
                    text: () =>
                    {
                        string text = $"{label} {Val(valueProperty)}";
                        if (changeProperty != null)
                        {
                            int change = ReflectionAccess.ReadProperty<int>(viewModel, changeProperty, log);
                            if (change > 0)
                            {
                                text += $", up {change} daily";
                            }
                            else if (change < 0)
                            {
                                text += $", down {-change} daily";
                            }
                        }

                        return text;
                    },
                    adjust: direction =>
                    {
                        if (direction <= 0 || hintProperty == null)
                        {
                            return null;
                        }

                        object? hint = ReflectionAccess.ReadProperty<object>(viewModel, hintProperty, log);
                        return TooltipReader.ReadBasicTooltip(hint, log) ?? "No details.";
                    }));
            }

            string PersonText(object person)
            {
                string name = ReflectionAccess.ReadProperty<string>(person, "NameText", log) ?? "Someone";
                string description = ReflectionAccess.ReadProperty<string>(person, "DescriptionText", log)
                    ?? string.Empty;
                string text = string.IsNullOrWhiteSpace(description) ? name : $"{name}, {description}";

                // The sighted quest markers on portraits (the color/icon the player
                // cannot see — field round 62): GameMenuPartyItemVM.Quests carries
                // one QuestMarkerVM per state. Flags decompile-verified v1.4.8:
                // 1 available issue, 2/4 gave you an active quest, 8/16 involved in one.
                if (ReflectionAccess.ReadProperty<object>(person, "Quests", log)
                    is System.Collections.IList markers)
                {
                    var flags = new List<int>();
                    foreach (object? marker in markers)
                    {
                        if (marker != null)
                        {
                            flags.Add(ReflectionAccess.ReadProperty<int>(marker, "QuestMarkerType", log));
                        }
                    }

                    List<string> wordings = Services.QuestMarkerWords.DescribeAll(flags);

                    foreach (string wording in wordings)
                    {
                        text += $", {wording}";
                    }
                }

                return text;
            }

            void TalkTo(object person)
            {
                // Setting the context item fires OnCharacterPortraitPopUpOpened, which
                // PAUSES AND LOCKS campaign time (decompile-verified — the field rounds'
                // leaked "Time is locked by the game"). Every close path in
                // GameMenuOverlay — the action tail, ExecuteOnOverlayClosed, OnFinalize —
                // is gated on _closedHandled, and ONLY ExecuteOnOverlayOpened clears that
                // gate; in the sighted flow the widget popup calls it on open. Round 55
                // added the bail-path closes without it, so they were no-ops and every
                // successful talk still leaked one lock (round 59's climbing balance).
                // Driving the game's own open call makes all three closes real.
                ReflectionAccess.InvokeParameterlessMethod(person, "ExecuteSetAsContextMenuItem", log);
                ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteOnOverlayOpened", log);
                if (!(ReflectionAccess.ReadProperty<object>(viewModel, "ContextList", log)
                    is System.Collections.IList actions) || actions.Count == 0 || actions[0] == null)
                {
                    log.Info("People panel: no context actions for the focused person.");
                    ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteOnOverlayClosed", log);
                    return;
                }

                object talk = actions[0]!;
                string actionText = ReflectionAccess.ReadProperty<string>(talk, "ActionText", log) ?? "action";
                if (!ReflectionAccess.ReadProperty<bool>(talk, "IsEnabled", log))
                {
                    log.Info($"People panel: '{actionText}' is disabled for this person.");
                    ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteOnOverlayClosed", log);
                    return;
                }

                ReflectionAccess.InvokeParameterlessMethod(talk, "ExecuteAction", log);
                log.Debug($"People panel: invoked '{actionText}'.");
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();
                bool fortification = ReflectionAccess.ReadProperty<bool>(viewModel, "IsFortification", log);
                AddStat(rows, fortification ? "Prosperity" : "Hearths", "ProsperityLbl",
                    "ProsperityChangeAmount", "ProsperityHint");
                AddStat(rows, "Militia", "MilitasLbl", "MilitiaChangeAmount", "MilitasHint");
                AddStat(rows, "Garrison", "GarrisonLbl", "GarrisonChangeAmount", "GarrisonHint");
                AddStat(rows, "Walls level", "WallsLbl", null, "WallsHint");
                AddStat(rows, "Loyalty", "LoyaltyLbl", "LoyaltyChangeAmount", "LoyaltyHint");
                AddStat(rows, "Security", "SecurityLbl", "SecurityChangeAmount", "SecurityHint");
                AddStat(rows, "Food", "RemainingFoodText", "FoodChangeAmount", "RemainingFoodHint");
                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsCrimeEnabled", log))
                {
                    AddStat(rows, "Your crime rating", "CrimeLbl", "CrimeChangeAmount", "CrimeHint");
                }

                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsShipyardEnabled", log))
                {
                    AddStat(rows, "Shipyard", "ShipyardLbl", null, "ShipyardHint");
                }

                foreach (object issue in KingdomItems(viewModel, "IssueList", log))
                {
                    object item = issue;
                    string text = ReflectionAccess.ReadProperty<string>(item, "Text", log) ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        rows.Add(new PanelRow(text: () => $"Issue: {text}"));
                    }
                }

                foreach (object person in KingdomItems(viewModel, "CharacterList", log))
                {
                    object item = person;
                    rows.Add(new PanelRow(
                        text: () => PersonText(item),
                        activate: () => TalkTo(item),
                        item: () => item));
                }

                return rows;
            }

            return RowsToSource(BuildRows);
        }

        private static ListSource? CreateRecruitmentSource(object viewModel, Services.LogService log)
        {
            List<(object Troop, string OwnerTitle, bool OwnerFirst)> Flatten()
            {
                var flat = new List<(object, string, bool)>();
                var owners = ReflectionAccess.ReadProperty<object>(viewModel, "VolunteerList", log)
                    as System.Collections.IList;
                if (owners == null)
                {
                    return flat;
                }

                foreach (object? owner in owners)
                {
                    if (owner == null)
                    {
                        continue;
                    }

                    string ownerTitle =
                        ReflectionAccess.ReadProperty<object>(owner, "Owner", log) is object ownerVm
                            ? ReflectionAccess.ReadProperty<string>(ownerVm, "TitleText", log) ?? string.Empty
                            : string.Empty;
                    var troops = ReflectionAccess.ReadProperty<object>(owner, "Troops", log)
                        as System.Collections.IList;
                    if (troops == null)
                    {
                        continue;
                    }

                    bool first = true;
                    foreach (object? troop in troops)
                    {
                        if (troop == null
                            || ReflectionAccess.ReadProperty<bool>(troop, "IsTroopEmpty", log))
                        {
                            continue;
                        }

                        flat.Add((troop, ownerTitle, first));
                        first = false;
                    }
                }

                return flat;
            }

            string TextFor((object Troop, string OwnerTitle, bool OwnerFirst) entry)
            {
                string name = ReflectionAccess.ReadProperty<string>(entry.Troop, "NameText", log) ?? "Volunteer";
                string level = ReflectionAccess.ReadProperty<string>(entry.Troop, "Level", log) ?? string.Empty;
                int cost = ReflectionAccess.ReadProperty<int>(entry.Troop, "Cost", log);
                bool inCart = ReflectionAccess.ReadProperty<bool>(entry.Troop, "IsInCart", log);
                bool enoughRelation =
                    ReflectionAccess.ReadProperty<bool>(entry.Troop, "PlayerHasEnoughRelation", log);

                string text = name;
                if (!string.IsNullOrEmpty(level))
                {
                    // The game's Level string is already formatted ("Level: 21").
                    text += $", {level}";
                }

                text += $", cost {cost}";
                if (inCart)
                {
                    text += ", in cart";
                }

                if (!enoughRelation)
                {
                    text += ", needs more relation";
                }

                if (entry.OwnerFirst && !string.IsNullOrEmpty(entry.OwnerTitle))
                {
                    text = $"From {entry.OwnerTitle}: {text}";
                }

                return text;
            }

            return new ListSource(
                count: () => Flatten().Count,
                textAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? TextFor(flat[index]) : "Unnamed item";
                },
                isDisabledAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return false;
                    }

                    // A troop already in the cart stays actionable (Space removes it).
                    return !ReflectionAccess.ReadProperty<bool>(flat[index].Troop, "CanBeRecruited", log)
                        && !ReflectionAccess.ReadProperty<bool>(flat[index].Troop, "IsInCart", log);
                },
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return;
                    }

                    object troop = flat[index].Troop;
                    string method = ReflectionAccess.ReadProperty<bool>(troop, "IsInCart", log)
                        ? "ExecuteRemoveFromCart"
                        : "ExecuteRecruit";
                    ReflectionAccess.InvokeParameterlessMethod(troop, method, log);
                    // Field diagnostic (a report: nothing says whether a recruit is selected):
                    // record whether the cart flag actually flipped.
                    bool inCartNow = ReflectionAccess.ReadProperty<bool>(troop, "IsInCart", log);
                    string troopName = ReflectionAccess.ReadProperty<string>(troop, "NameText", log) ?? "troop";
                    log.Debug($"Recruit toggle: {method} on {troopName}; IsInCart now {inCartNow}.");
                },
                itemAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? flat[index].Troop : null;
                });
        }

        /// <summary>
        /// The hint reflects the dialog's actual buttons: confirm-only dialogs (e.g.
        /// "requires restart") must not promise an Escape that does nothing. Shared by the
        /// inquiry base registration and the text-input registration.
        /// </summary>
        private static string? BuildPopUpButtonsHint(object viewModel, Services.LogService log)
        {
            bool okShown = ReflectionAccess.ReadProperty<bool>(viewModel, "IsButtonOkShown", log);
            bool cancelShown = ReflectionAccess.ReadProperty<bool>(viewModel, "IsButtonCancelShown", log);
            string? okLabel = ReflectionAccess.ReadProperty<string>(viewModel, "ButtonOkLabel", log);
            string? cancelLabel = ReflectionAccess.ReadProperty<string>(viewModel, "ButtonCancelLabel", log);
            string ok = string.IsNullOrEmpty(okLabel) ? "confirm" : okLabel!;
            string cancel = string.IsNullOrEmpty(cancelLabel) ? "cancel" : cancelLabel!;
            if (okShown && cancelShown)
            {
                return $"Press Enter for {ok}, or Escape for {cancel}.";
            }

            if (okShown)
            {
                return $"Press Enter for {ok}.";
            }

            return cancelShown ? $"Press Escape for {cancel}." : null;
        }

        /// <summary>
        /// The clan screen's four tabs flattened into one browsable list (the party-roster
        /// pattern): each section holds one of the tab lists, labeled on its first entry,
        /// with per-section detail properties appended when non-empty and a per-section
        /// Space action (gated on the item's own visible/enabled flags; a failing gate is
        /// a quiet no-op). Actions that open the embedded card popup are handled by the
        /// descriptor's ActivationPopup mechanics. Read live per call.
        /// </summary>
        private static readonly
            (string Label, string ListPath, string HeaderPath, string[] ExtraProps,
             string? ActivateMethod, string? VisibleGate, string? EnabledGate)[] ClanSections =
        {
            ("Family", "ClanMembers.Family", "ClanMembers.FamilyText",
                new[] { "LocationText", "CurrentActionText", "RelationToMainHeroText", "GovernorOfText" },
                "ExecuteTalk", "IsTalkVisible", "IsTalkEnabled"),
            ("Companions", "ClanMembers.Companions", "ClanMembers.CompanionsText",
                new[] { "LocationText", "CurrentActionText", "RelationToMainHeroText", "GovernorOfText" },
                "ExecuteTalk", "IsTalkVisible", "IsTalkEnabled"),
            ("Parties", "ClanParties.Parties", "ClanParties.PartiesText",
                new[] { "PartySizeText", "PartyLocationText", "InArmyText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled"),
            ("Caravans", "ClanParties.Caravans", "ClanParties.CaravansText",
                new[] { "PartySizeText", "PartyLocationText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled"),
            ("Garrisons", "ClanParties.Garrisons", "ClanParties.GarrisonsText",
                new[] { "PartySizeText", "PartyLocationText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled"),
            ("Fiefs", "ClanFiefs.Settlements", "ClanFiefs.TownsText", new string[0],
                "ExecuteSendMembers", null, "IsSendMembersEnabled"),
            ("Castles", "ClanFiefs.Castles", "ClanFiefs.CastlesText", new string[0],
                "ExecuteSendMembers", null, "IsSendMembersEnabled"),
            ("Workshops", "ClanIncome.Incomes", "ClanIncome.WorkshopText",
                new[] { "Location", "IncomeValueText" },
                "ExecuteManageWorkshop", null, null),
            ("Supporters", "ClanIncome.SupporterGroups", "ClanIncome.SupportersText",
                new[] { "TotalInfluence" },
                null, null, null),
            ("Alleys", "ClanIncome.Alleys", "ClanIncome.AlleysText",
                new[] { "Location", "IncomeValueText" },
                "ExecuteManageAlley", null, null),
        };

        /// <summary>
        /// Summary rows read from the host VM, mirroring the sighted screen's top strip:
        /// the identity rows (leader, tier, renown) stand alone; the money rows sit
        /// under the game's own Finance header. Most *Text properties are LOCALIZED
        /// LABELS ("Total Income" — verified v1.4.8) paired with int values;
        /// str_clan_tier is the exception, a SELF-CONTAINED "Clan Tier: {TIER} " string
        /// (field round: pairing it doubled the number as "Clan Tier: 0 : 0").
        /// </summary>
        private static readonly
            (string LabelProperty, string Fallback, string ValueProperty, bool LabelIncludesValue)[]
            ClanIdentityRows =
        {
            ("CurrentRenownText", "Clan tier", "CurrentTier", true),
        };

        private static readonly
            (string LabelProperty, string Fallback, string ValueProperty, bool LabelIncludesValue)[]
            ClanFinanceRows =
        {
            ("CurrentGoldText", "Gold", "CurrentGold", false),
            ("TotalIncomeText", "Income", "TotalIncome", false),
            ("TotalExpensesText", "Expenses", "TotalExpenses", false),
            ("DailyChangeText", "Daily change", "DailyChange", false),
            ("ExpectedGoldText", "Expected gold", "ExpectedGold", false),
        };

        /// <summary>
        /// The four MAIN headers — the game's own tab labels (user design: announce the
        /// visual grouping so the player always knows which part of the screen they are
        /// in). Each groups the section indices beneath it in ClanSections order.
        /// </summary>
        private static readonly (string LabelProperty, string Fallback, int First, int Last)[] ClanMainHeaders =
        {
            ("MembersText", "Members", 0, 1),
            ("PartiesText", "Parties", 2, 4),
            ("FiefsText", "Fiefs", 5, 6),
            ("IncomeText", "Income", 7, 9),
        };

        /// <summary>"OneHanded" → "One Handed" for skill/trait ids spoken as words.</summary>
        private static string SplitCamelCase(string identifier)
        {
            var builder = new System.Text.StringBuilder(identifier.Length + 4);
            for (int i = 0; i < identifier.Length; i++)
            {
                if (i > 0 && char.IsUpper(identifier[i]) && !char.IsUpper(identifier[i - 1]))
                {
                    builder.Append(' ');
                }

                builder.Append(identifier[i]);
            }

            return builder.ToString();
        }

        /// <summary>Marks a clan party ROLE row in the flattened clan list (Left/Right assign).</summary>
        private const int RoleSection = -2;

        private static ListSource? CreateClanSource(object viewModel, Services.LogService log)
        {
            string RoleText(object role)
            {
                string name = ReflectionAccess.ReadProperty<string>(role, "Name", log) ?? "Role";
                string? owner = ReflectionAccess.ReadProperty<string>(role, "EffectiveOwner.Member.Name", log);
                string text = $"{name}: {(string.IsNullOrWhiteSpace(owner) ? "not assigned" : owner)}";
                string? effects = ReflectionAccess.ReadProperty<string>(role, "AssignedMemberEffects", log);
                if (!string.IsNullOrWhiteSpace(effects))
                {
                    text += $", {effects}";
                }

                return text;
            }

            // Left/Right on a role row walks the game's own candidate list and assigns
            // through ExecuteAssignHeroToRole — exactly what the sighted dropdown does.
            // The "remove assignee" candidate reads as "not assigned".
            string? AdjustRole(object role, int direction)
            {
                if (!ReflectionAccess.ReadProperty<bool>(role, "IsEnabled", log))
                {
                    string? reason = ReflectionAccess.ReadPropertyAsText(role, "DisabledHint.HintText", log);
                    return reason ?? "This role cannot be changed.";
                }

                var candidates = KingdomItems(role, "Members", log);
                if (candidates.Count == 0)
                {
                    return "No one is available for this role.";
                }

                object? currentOwner = ReflectionAccess.ReadProperty<object>(role, "EffectiveOwner.Member", log);
                int currentIndex = -1;
                for (int i = 0; i < candidates.Count; i++)
                {
                    object? member = ReflectionAccess.ReadProperty<object>(candidates[i], "Member", log);
                    if (member != null && ReferenceEquals(member, currentOwner))
                    {
                        currentIndex = i;
                        break;
                    }
                }

                int target = ((currentIndex + direction) % candidates.Count + candidates.Count)
                    % candidates.Count;
                object chosen = candidates[target];
                ReflectionAccess.InvokeParameterlessMethod(chosen, "ExecuteAssignHeroToRole", log);
                // The game's OnRoleAssigned refreshes EffectiveOwner but NOT the
                // effects text — only RefreshValues recomputes AssignedMemberEffects
                // (decompile-verified; field round 62: fresh holder, stale healing
                // rates). Run the game's own recompute before speaking.
                ReflectionAccess.InvokeParameterlessMethod(role, "RefreshValues", log);
                string announcement = RoleText(role);
                string? skillName = ReflectionAccess.ReadPropertyAsText(chosen, "RelevantSkill.Name", log);
                if (skillName != null)
                {
                    int skillValue = ReflectionAccess.ReadProperty<int>(chosen, "RelevantSkillValue", log);
                    announcement += $", {skillName} {skillValue}";
                }

                return announcement;
            }

            void AddSummaryRows(
                List<(string?, object?, int, bool)> flat,
                (string LabelProperty, string Fallback, string ValueProperty, bool LabelIncludesValue)[] rows)
            {
                foreach ((string labelProperty, string fallback, string valueProperty, bool labelIncludesValue)
                    in rows)
                {
                    string? label = labelProperty.Length == 0
                        ? null
                        : ReflectionAccess.ReadProperty<string>(viewModel, labelProperty, log);
                    if (labelIncludesValue && !string.IsNullOrWhiteSpace(label))
                    {
                        flat.Add((label!.Trim(), null, -1, false));
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(label))
                    {
                        label = fallback;
                    }

                    int value = ReflectionAccess.ReadProperty<int>(viewModel, valueProperty, log);
                    flat.Add(($"{label}: {value}", null, -1, false));
                }
            }

            string HostLabel(string labelProperty, string fallback)
            {
                string? label = ReflectionAccess.ReadProperty<string>(viewModel, labelProperty, log);
                return string.IsNullOrWhiteSpace(label) ? fallback : label!.Trim();
            }

            List<(string? FixedText, object? Item, int Section, bool First)> Flatten()
            {
                var flat = new List<(string?, object?, int, bool)>();

                // The identity strip, as the sighted top bar shows it: the game excludes
                // the player from the Family list and shows them as the leader card
                // (decompile-verified: RefreshMembersList skips Hero.MainHero).
                object? leader = ReflectionAccess.ReadProperty<object>(viewModel, "Leader", log);
                string? leaderName = ReflectionAccess.ReadProperty<string>(leader, "NameText", log);
                if (!string.IsNullOrWhiteSpace(leaderName))
                {
                    flat.Add(($"Leader: {leaderName}", null, -1, false));
                }

                AddSummaryRows(flat, ClanIdentityRows);

                // The sighted screen's renown PROGRESS BAR, spoken (field round 62:
                // how much renown the next tier takes). NextTierRenown/
                // IsRenownProgressComplete feed that bar (decompile-verified v1.4.8).
                int renown = ReflectionAccess.ReadProperty<int>(viewModel, "CurrentRenown", log);
                bool topTier = ReflectionAccess.ReadProperty<bool>(viewModel, "IsRenownProgressComplete", log);
                int nextTier = ReflectionAccess.ReadProperty<int>(viewModel, "NextTierRenown", log);
                flat.Add((topTier || nextTier <= 0
                    ? $"Renown: {renown}, highest tier reached"
                    : $"Renown: {renown} of {nextTier} for the next tier", null, -1, false));

                // The money rows sit under the game's own Finance header (user design:
                // announce the visual grouping so browsing always says where you are).
                flat.Add((HostLabel("FinanceText", "Finances"), null, -1, false));
                AddSummaryRows(flat, ClanFinanceRows);

                foreach ((string mainLabelProperty, string mainFallback, int firstSection, int lastSection)
                    in ClanMainHeaders)
                {
                    flat.Add((HostLabel(mainLabelProperty, mainFallback), null, -1, false));

                    for (int sectionIndex = firstSection; sectionIndex <= lastSection; sectionIndex++)
                    {
                        var section = ClanSections[sectionIndex];
                        var items = ReflectionAccess.ReadProperty<object>(viewModel, section.ListPath, log)
                            as System.Collections.IList;

                        // Every section announces its sub-header — EMPTY ONES INCLUDED —
                        // using the game's own string with its live counts and limits
                        // ("Companions 0/3"). Hiding the zeros hid what the categories
                        // even were (field round 36).
                        string? header = ReflectionAccess.ReadProperty<string>(viewModel, section.HeaderPath, log);
                        string headerText = string.IsNullOrWhiteSpace(header) ? section.Label : header!.Trim();
                        bool headerCarriesCount = false;
                        foreach (char character in headerText)
                        {
                            if (char.IsDigit(character))
                            {
                                headerCarriesCount = true;
                                break;
                            }
                        }

                        if ((items == null || items.Count == 0) && !headerCarriesCount)
                        {
                            headerText += ", none";
                        }

                        flat.Add((headerText, null, sectionIndex, false));

                        if (items == null)
                        {
                            continue;
                        }

                        foreach (object? item in items)
                        {
                            if (item != null)
                            {
                                flat.Add((null, item, sectionIndex, false));
                                if (sectionIndex == 2)
                                {
                                    // The player's own parties carry assignable ROLES
                                    // (quartermaster, scout, engineer, surgeon — the
                                    // sighted dropdowns; user request). Section -2 marks
                                    // a role row; Left/Right cycle the candidates.
                                    foreach (object role in KingdomItems(item, "Roles", log))
                                    {
                                        flat.Add((null, role, RoleSection, false));
                                    }
                                }
                            }
                        }
                    }
                }

                return flat;
            }

            // Member rows carry the selected-member detail panel's traits and skills
            // inline (user choice over the drill design): "skills: One Handed 25, Bow
            // 40" and "traits: Mercy 1" from the same item VMs the encyclopedia uses.
            string ComposeMemberDetail(object member)
            {
                var parts = new List<string>();
                if (ReflectionAccess.ReadProperty<object>(member, "Skills", log)
                    is System.Collections.IList skills && skills.Count > 0)
                {
                    var skillParts = new List<string>();
                    foreach (object? skill in skills)
                    {
                        string? id = ReflectionAccess.ReadProperty<string>(skill, "SkillId", log);
                        if (!string.IsNullOrWhiteSpace(id))
                        {
                            int level = ReflectionAccess.ReadProperty<int>(skill, "SkillValue", log);
                            skillParts.Add($"{SplitCamelCase(id!)} {level}");
                        }
                    }

                    if (skillParts.Count > 0)
                    {
                        parts.Add("skills: " + string.Join(", ", skillParts));
                    }
                }

                if (ReflectionAccess.ReadProperty<object>(member, "Traits", log)
                    is System.Collections.IList traits && traits.Count > 0)
                {
                    var traitParts = new List<string>();
                    foreach (object? trait in traits)
                    {
                        string? id = ReflectionAccess.ReadProperty<string>(trait, "TraitId", log);
                        if (!string.IsNullOrWhiteSpace(id))
                        {
                            int value = ReflectionAccess.ReadProperty<int>(trait, "Value", log);
                            traitParts.Add($"{SplitCamelCase(id!)} {value}");
                        }
                    }

                    if (traitParts.Count > 0)
                    {
                        parts.Add("traits: " + string.Join(", ", traitParts));
                    }
                }

                return parts.Count == 0 ? string.Empty : ", " + string.Join(", ", parts);
            }

            string TextFor((string? FixedText, object? Item, int Section, bool First) entry)
            {
                if (entry.FixedText != null || entry.Item == null)
                {
                    return entry.FixedText ?? "Entry";
                }

                if (entry.Section == RoleSection)
                {
                    return RoleText(entry.Item);
                }

                var section = ClanSections[entry.Section];
                string name = ReflectionAccess.ReadProperty<string>(entry.Item, "Name", log) ?? "Entry";
                var parts = new List<string> { name };
                foreach (string property in section.ExtraProps)
                {
                    string? value = ReflectionAccess.ReadProperty<string>(entry.Item, property, log);
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        parts.Add(value!);
                    }
                }

                string text = string.Join(", ", parts);
                if (entry.Section <= 1)
                {
                    text += ComposeMemberDetail(entry.Item); // Family and Companions rows
                }

                return text;
            }

            // One-time diagnostic per screen-open: the raw count of every clan list, so a
            // missing entry (the main party after the 1.4.8 update) is attributable to
            // game state versus our reads from the session log alone.
            var counts = new List<string>();
            foreach (var section in ClanSections)
            {
                int count = ReflectionAccess.ReadProperty<object>(viewModel, section.ListPath, log)
                    is System.Collections.IList list ? list.Count : -1;
                counts.Add($"{section.Label}={count}");
            }

            log.Debug($"Clan lists at open: {string.Join(", ", counts)}.");

            return new ListSource(
                count: () => Flatten().Count,
                textAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? TextFor(flat[index]) : "Unnamed item";
                },
                isDisabledAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return false;
                    }

                    (_, object? item, int sectionIndex, _) = flat[index];
                    return sectionIndex == RoleSection && item != null
                        && !ReflectionAccess.ReadProperty<bool>(item, "IsEnabled", log);
                },
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return;
                    }

                    (string? fixedText, object? item, int sectionIndex, _) = flat[index];
                    if (fixedText != null || item == null || sectionIndex == RoleSection)
                    {
                        return; // summary and role rows act on Left/Right, not Space
                    }

                    var section = ClanSections[sectionIndex];
                    if (section.ActivateMethod == null)
                    {
                        return;
                    }

                    if (section.VisibleGate != null
                        && !ReflectionAccess.ReadProperty<bool>(item, section.VisibleGate, log))
                    {
                        log.Debug($"Clan action '{section.ActivateMethod}' not offered here.");
                        return;
                    }

                    if (section.EnabledGate != null
                        && !ReflectionAccess.ReadProperty<bool>(item, section.EnabledGate, log))
                    {
                        log.Debug($"Clan action '{section.ActivateMethod}' currently disabled.");
                        return;
                    }

                    ReflectionAccess.InvokeParameterlessMethod(item, section.ActivateMethod, log);
                },
                itemAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? flat[index].Item : null;
                },
                adjustAt: (index, direction) =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return null;
                    }

                    (_, object? item, int sectionIndex, _) = flat[index];
                    return sectionIndex == RoleSection && item != null
                        ? AdjustRole(item, direction)
                        : null;
                });
        }

        /// <summary>
        /// The clan screen's embedded card selection (new party leader, members to send,
        /// workshop and alley management): Space selects a card, the popup's live
        /// ActionResult describes what the selection will do, and the clan screen's own
        /// Confirm/Exit are the popup's Done and Cancel while it is visible
        /// (decompile-verified in GauntletClanScreen).
        /// </summary>
        private static readonly ScreenDescriptor ClanCardSelection = new ScreenDescriptor("Selection")
        {
            AnnounceProperties = new[] { "Title" },
            AttachHint = "Up and down browse choices, Space selects, Enter confirms, Escape cancels.",
            ListPropertyName = "Items",
            ItemTextProperty = "Title",
            ItemDisabledProperty = "IsDisabled",
            ItemSelectedProperty = "IsSelected",
            ItemActivateMethod = "ExecuteSelect",
            AnnounceCurrentAfterActivate = true,
            ActivateAnnounceScreenProperties = new[] { "ActionResult" },
            SuppressEnterActivation = true,
        };

        /// <summary>
        /// Flattens an encyclopedia article's sections into one browsable list. Shapes:
        /// "link" (NameText, opens via ExecuteLink), "familylink" (link plus Role),
        /// "pair" (Definition: Value), "history" (time: event), "stat" (TypeString:
        /// StatText), "skill" (SkillId camel-split + SkillValue), "trait" (TraitId +
        /// Value), "text" (a plain Text row). Scalar sections hold one nested VM (a
        /// hero's faction, a settlement's owner) and read as "Label: text". Everything
        /// re-reads live.
        /// </summary>
        internal static ListSource CreateEncyclopediaPageSource(
            object viewModel,
            Services.LogService log,
            (string Label, string Path, string Shape, bool Scalar)[] sections)
        {
            List<(object Item, string Label, string Shape, bool First)> Flatten()
            {
                var flat = new List<(object, string, string, bool)>
                {
                    // The bar's bookmark toggle as a page row (round 68): every page VM
                    // carries IsBookmarked/BookmarkHint/ExecuteSwitchBookmarkedState
                    // (EncyclopediaPageVM, decompile-verified; the game persists it).
                    (viewModel, "Bookmark", "bookmark", false),
                };
                foreach ((string label, string path, string shape, bool scalar) in sections)
                {
                    object? value = ReflectionAccess.ReadProperty<object>(viewModel, path, log);
                    if (value == null)
                    {
                        continue;
                    }

                    if (scalar)
                    {
                        flat.Add((value, label, shape, true));
                        continue;
                    }

                    if (!(value is System.Collections.IList items))
                    {
                        continue;
                    }

                    bool first = true;
                    foreach (object? item in items)
                    {
                        if (item == null)
                        {
                            continue;
                        }

                        flat.Add((item, label, shape, first));
                        first = false;
                    }
                }

                return flat;
            }

            string TextFor((object Item, string Label, string Shape, bool First) entry)
            {
                string text;
                switch (entry.Shape)
                {
                    case "bookmark":
                    {
                        // The game's own live label ("Add To Bookmarks" / "Remove From
                        // Bookmarks"); the flag is the fallback wording.
                        string? hint = ReflectionAccess.ReadPropertyAsText(entry.Item, "BookmarkHint.HintText", log);
                        text = !string.IsNullOrWhiteSpace(hint)
                            ? hint!
                            : ReflectionAccess.ReadProperty<bool>(entry.Item, "IsBookmarked", log)
                                ? "Remove from bookmarks"
                                : "Add to bookmarks";
                        break;
                    }

                    case "familylink":
                    {
                        string name = ReflectionAccess.ReadProperty<string>(entry.Item, "NameText", log) ?? "Entry";
                        string? role = ReflectionAccess.ReadProperty<string>(entry.Item, "Role", log);
                        text = string.IsNullOrWhiteSpace(role) ? name : $"{name}, {role}";
                        break;
                    }

                    case "pair":
                    {
                        string definition =
                            ReflectionAccess.ReadProperty<string>(entry.Item, "Definition", log) ?? string.Empty;
                        string value = DescribeMaskedValue(
                            ReflectionAccess.ReadProperty<string>(entry.Item, "Value", log) ?? string.Empty);
                        text = string.IsNullOrWhiteSpace(definition) ? value : $"{definition}: {value}";
                        break;
                    }

                    case "history":
                    {
                        string time = ReflectionAccess.ReadProperty<string>(
                            entry.Item, "HistoryEventTimeText", log) ?? string.Empty;
                        string body = ReflectionAccess.ReadProperty<string>(
                            entry.Item, "HistoryEventText", log) ?? string.Empty;
                        text = string.IsNullOrWhiteSpace(time) ? body : $"{time}: {body}";
                        break;
                    }

                    case "stat":
                    {
                        string type = ReflectionAccess.ReadProperty<string>(
                            entry.Item, "TypeString", log) ?? string.Empty;
                        string stat = DescribeMaskedValue(ReflectionAccess.ReadProperty<string>(
                            entry.Item, "StatText", log) ?? string.Empty);
                        text = string.IsNullOrWhiteSpace(type) ? stat : $"{type}: {stat}";
                        break;
                    }

                    case "skill":
                    {
                        string id = ReflectionAccess.ReadProperty<string>(
                            entry.Item, "SkillId", log) ?? string.Empty;
                        int level = ReflectionAccess.ReadProperty<int>(entry.Item, "SkillValue", log);
                        text = string.IsNullOrWhiteSpace(id)
                            ? level.ToString()
                            : $"{SplitCamelCase(id)} {level}";
                        break;
                    }

                    case "trait":
                    {
                        string id = ReflectionAccess.ReadProperty<string>(
                            entry.Item, "TraitId", log) ?? string.Empty;
                        int level = ReflectionAccess.ReadProperty<int>(entry.Item, "Value", log);
                        text = string.IsNullOrWhiteSpace(id)
                            ? level.ToString()
                            : $"{SplitCamelCase(id)} {level}";
                        break;
                    }

                    case "text":
                    {
                        text = DescribeMaskedValue(ReflectionAccess.ReadProperty<string>(
                            entry.Item, "Text", log) ?? string.Empty);
                        break;
                    }

                    default:
                        text = ReflectionAccess.ReadProperty<string>(entry.Item, "NameText", log) ?? "Entry";
                        break;
                }

                return entry.First ? $"{entry.Label}: {text}" : text;
            }

            return new ListSource(
                count: () => Flatten().Count,
                textAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? TextFor(flat[index]) : "Unnamed item";
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return;
                    }

                    var entry = flat[index];
                    if (entry.Shape == "link" || entry.Shape == "familylink")
                    {
                        // Opens that entity's page; the movie swap announces it.
                        ReflectionAccess.InvokeParameterlessMethod(entry.Item, "ExecuteLink", log);
                    }
                },
                itemAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? flat[index].Item : null;
                },
                activateForResultAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count || flat[index].Shape != "bookmark")
                    {
                        return null; // links keep the plain path: the new page announces itself
                    }

                    if (!ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteSwitchBookmarkedState", log))
                    {
                        return "Bookmarks are unavailable here.";
                    }

                    return ReflectionAccess.ReadProperty<bool>(viewModel, "IsBookmarked", log)
                        ? "Bookmarked."
                        : "Bookmark removed.";
                });
        }

        /// <summary>
        /// The game masks stats it withholds (an unmet hero's age, an unvisited town's
        /// numbers) with its "???" indicator (str_missing_info_indicator, verified) —
        /// which many screen reader verbosity settings render as silence. Speak the
        /// word instead; everything else passes through.
        /// </summary>
        private static string DescribeMaskedValue(string value)
        {
            string trimmed = value.Trim();
            if (trimmed.Length == 0)
            {
                return value;
            }

            foreach (char character in trimmed)
            {
                if (character != '?')
                {
                    return value;
                }
            }

            return "unknown";
        }

        /// <summary>Companion name of the mission name-marker host (quest markers in scenes).</summary>
        public const string NameMarkerCompanion = "NameMarker";

        private static string ConversationHint(System.Collections.IList? answers, string? persuasion)
        {
            string hint = answers == null || answers.Count == 0
                ? "Press Enter to continue."
                : "Up and down browse answers, press the answer's number to choose it.";
            return persuasion == null ? hint : $"{persuasion} {hint}";
        }

        /// <summary>
        /// The persuasion panel's state while an attempt is active (PersuasionVM,
        /// decompile-verified): IsPersuasionActive gates it; ProgressText is the last
        /// argument's verdict ("Ineffective!" and its kin, marked up — the sanitizer
        /// strips the markup). Null outside persuasion.
        /// </summary>
        private static string? DescribePersuasion(object viewModel, string persuasionPath, Services.LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, persuasionPath + ".IsPersuasionActive", log))
            {
                return null;
            }

            string? verdict = ReflectionAccess.ReadProperty<string>(viewModel, persuasionPath + ".ProgressText", log);
            return string.IsNullOrWhiteSpace(verdict)
                ? "Persuasion in progress."
                : $"Persuasion in progress, last argument: {verdict!.Trim()}";
        }

        private static readonly (string, string, string, string?)[] EncyclopediaForwardEntry =
        {
            ("Forward", "EncyclopediaBar", "ExecuteForward", "IsForwardEnabled"),
        };

        /// <summary>
        /// The encyclopedia search session (Slash on any encyclopedia page): a synthetic
        /// context over the navigator companion. Typed characters write the game's own
        /// SearchText — whose SETTER performs the search (decompile-verified), so the
        /// mouse-only search widget is never needed. Results carry their page type and
        /// open via their own Execute (GoToLink), which ends the session.
        /// </summary>
        public static readonly ScreenDescriptor EncyclopediaSearch = new ScreenDescriptor("Search")
        {
            AnnounceProperties = new[] { "SearchText" },
            AttachHint = "Type to search; results appear from three letters. "
                + "Up and down browse results, Enter opens one. Escape cancels.",
            ListPropertyName = "SearchResults",
            ItemTextProperty = "OrgNameText",
            ItemTextExtraParts = new[] { (string.Empty, "PageType", false) },
            ItemActivateMethod = "Execute",
            RightActivatesItem = true,
            TextEchoProperty = "SearchText",
            SuppressBareSpaceActivation = true, // Space is a typed character here
        };

        private static readonly (string, string, string, bool)[] EncyclopediaHeroSections =
        {
            ("Stats", "Stats", "pair", false),
            // Both lists exist on the page VM (verified v1.4.8) and stay empty for
            // unmet heroes — the game itself withholds them (round 31).
            ("Traits", "Traits", "trait", false),
            ("Skills", "Skills", "skill", false),
            ("Faction", "Faction", "link", true),
            ("Mentor", "Master", "link", true),
            ("Family", "Family", "familylink", false),
            ("Companions", "Companions", "link", false),
            ("Allies", "Allies", "link", false),
            ("More allies", "AdditionalAllies", "link", false),
            ("Enemies", "Enemies", "link", false),
            ("More enemies", "AdditionalEnemies", "link", false),
            ("Settlements", "Settlements", "link", false),
            ("History", "History", "history", false),
        };

        private static readonly (string, string, string, bool)[] EncyclopediaClanSections =
        {
            ("Clan facts", "ClanInfo", "pair", false),
            ("Leader", "Leader", "link", true),
            ("Kingdom", "ParentKingdom", "link", true),
            ("Members", "Members", "link", false),
            ("Fiefs", "Settlements", "link", false),
            ("At war with", "Enemies", "link", false),
            ("History", "History", "history", false),
        };

        private static readonly (string, string, string, bool)[] EncyclopediaKingdomSections =
        {
            ("Leader", "Leader", "link", true),
            ("Clans", "Clans", "link", false),
            ("At war with", "Enemies", "link", false),
            ("Alliances", "Alliances", "link", false),
            ("Trade agreements", "TradeAgreements", "link", false),
            ("Settlements", "Settlements", "link", false),
            ("History", "History", "history", false),
        };

        private static readonly (string, string, string, bool)[] EncyclopediaUnitSections =
        {
            // PropertiesList rows arrive pre-formatted (tier, formation class...);
            // Skills is the troop's skill grid (both verified v1.4.8). The upgrade
            // tree and equipment-set selector remain future work.
            ("Facts", "PropertiesList", "text", false),
            ("Skills", "Skills", "skill", false),
        };

        private static readonly (string, string, string, bool)[] EncyclopediaSettlementSections =
        {
            ("Owner", "Owner", "link", true),
            ("Bound to", "BoundSettlement", "link", true),
            ("Facts", "LeftSideProperties", "stat", false),
            ("More facts", "RightSideProperties", "stat", false),
            ("Notables", "NotableCharacters", "link", false),
            ("Villages", "Settlements", "link", false),
            ("History", "History", "history", false),
        };

        private static readonly string[] FaceGenTabNames =
        {
            "Body", "Face", "Eyes", "Nose", "Mouth", "Hair", "Tattoo",
        };

        private static readonly string[] FaceGenTabListProperties =
        {
            "BodyProperties", "FaceProperties", "EyesProperties", "NoseProperties",
            "MouthProperties", "HairProperties", "TaintProperties",
        };

        /// <summary>The live "which appearance tab am I on" line ("Hair, 6 of 7").</summary>
        internal static string? ComposeFaceGenTab(object viewModel, Services.LogService log)
        {
            int tab = ReflectionAccess.ReadProperty<int>(viewModel, "Tab", log);
            if (tab < 0 || tab >= FaceGenTabNames.Length)
            {
                return null;
            }

            return $"{FaceGenTabNames[tab]}, {tab + 1} of {FaceGenTabNames.Length}";
        }

        private sealed class FaceGenRow
        {
            public FaceGenRow(
                Func<string> text,
                Func<int, string?>? adjust = null,
                Action? activate = null,
                Func<bool>? disabled = null)
            {
                Text = text;
                Adjust = adjust;
                Activate = activate;
                Disabled = disabled;
            }

            public Func<string> Text { get; }

            public Func<int, string?>? Adjust { get; }

            public Action? Activate { get; }

            public Func<bool>? Disabled { get; }
        }

        /// <summary>
        /// The appearance screen (movie 'FaceGen'; the character-creation stage and the
        /// map's V screen share this ViewModel through the same BodyGeneratorView).
        /// Row one is the CATEGORY ROW (user design): it reads "Hair, 6 of 7" and
        /// Left/Right ON IT switch tabs — the same switch Tab/Shift+Tab perform. Below
        /// it come the active tab's rows, all read and written live: gender, race, the
        /// color selectors (named via the ARGB palette classifier), the tab's named
        /// sliders ("Nose width: 40 percent, medium"), style grids as honest positions
        /// ("Hair style: 3 of 12" — the game gives styles no names), the voice preset
        /// (Space plays the sample), and the undo/redo/randomize/reset buttons.
        /// Slider Value setters apply changes themselves (decompile-verified, the
        /// Options auto-commit pattern); grids select via the item's own ExecuteAction.
        /// </summary>
        private static ListSource? CreateFaceGenSource(object viewModel, Services.LogService log)
        {
            // The engine's eye color is a nameless 0..1 gradient offset (no palette
            // exists anywhere — MBBodyProperties has hair/skin/tattoo gradients only):
            // speak the percent alone, since a "medium" band on a color reads like a
            // size. Identified by its deform key (-12, verified v1.4.8).
            const int EyeColorKeyNo = -12;

            string DescribeProperty(object item, bool forceDiscrete)
            {
                float value = ReflectionAccess.ReadProperty<float>(item, "Value", log);
                float min = ReflectionAccess.ReadProperty<float>(item, "Min", log);
                float max = ReflectionAccess.ReadProperty<float>(item, "Max", log);
                bool discrete = forceDiscrete
                    || ReflectionAccess.ReadProperty<bool>(item, "IsDiscrete", log);
                bool includeBand = ReflectionAccess.ReadProperty<int>(item, "KeyNo", log) != EyeColorKeyNo;
                return Services.AppearanceComposer.DescribeSliderValue(value, min, max, discrete, includeBand);
            }

            string? AdjustProperty(object item, int direction, bool forceDiscrete)
            {
                float min = ReflectionAccess.ReadProperty<float>(item, "Min", log);
                float max = ReflectionAccess.ReadProperty<float>(item, "Max", log);
                bool discrete = forceDiscrete
                    || ReflectionAccess.ReadProperty<bool>(item, "IsDiscrete", log);
                float value = ReflectionAccess.ReadProperty<float>(item, "Value", log);
                float step = discrete ? 1f : (max - min) / 20f;
                float target = Math.Max(min, Math.Min(max, value + direction * step));
                if (discrete)
                {
                    target = (float)Math.Round(target);
                }

                ReflectionAccess.WriteProperty(item, "Value", target, log);
                return DescribeProperty(item, forceDiscrete);
            }

            FaceGenRow SliderRow(object item, Action? activate = null, bool forceDiscrete = false)
            {
                return new FaceGenRow(
                    text: () => $"{ReflectionAccess.ReadProperty<string>(item, "Name", log) ?? "Slider"}: "
                        + DescribeProperty(item, forceDiscrete),
                    adjust: direction => AdjustProperty(item, direction, forceDiscrete),
                    activate: activate,
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsEnabled", log));
            }

            uint[] ReadPalette(string paletteField)
            {
                if (!(ReflectionAccess.ReadProperty<object>(viewModel, paletteField, log)
                    is System.Collections.IList raw))
                {
                    return new uint[0];
                }

                var palette = new List<uint>(raw.Count);
                foreach (object? entry in raw)
                {
                    try
                    {
                        palette.Add(Convert.ToUInt32(entry));
                    }
                    catch (Exception exception)
                    {
                        log.Error("Palette color read failed.", exception);
                    }
                }

                return palette.ToArray();
            }

            string SelectorText(string label, string selectorProperty, string? paletteField)
            {
                object? selector = ReflectionAccess.ReadProperty<object>(viewModel, selectorProperty, log);
                int index = ReflectionAccess.ReadProperty<int>(selector, "SelectedIndex", log);
                int count = ReflectionAccess.ReadProperty<object>(selector, "ItemList", log)
                    is System.Collections.IList items ? items.Count : 0;
                string descriptor = string.Empty;
                if (paletteField != null)
                {
                    // Palette-aware naming: gradient palettes hold many near-identical
                    // shades, so duplicates read as "black, shade 2 of 4".
                    descriptor = Services.ColorNameClassifier.DescribeWithinPalette(
                        ReadPalette(paletteField), index);
                }
                else if (selector != null
                    && ReflectionAccess.ReadProperty<object>(selector, "SelectedItem", log) is object selected)
                {
                    descriptor = ReflectionAccess.ReadProperty<string>(selected, "StringItem", log) ?? string.Empty;
                }

                string valuePart = string.IsNullOrWhiteSpace(descriptor) ? string.Empty : $"{descriptor}, ";
                return $"{label}: {valuePart}{index + 1} of {count}";
            }

            FaceGenRow SelectorRow(string label, string selectorProperty, string? paletteField)
            {
                return new FaceGenRow(
                    text: () => SelectorText(label, selectorProperty, paletteField),
                    adjust: direction =>
                    {
                        object? selector = ReflectionAccess.ReadProperty<object>(viewModel, selectorProperty, log);
                        ReflectionAccess.InvokeParameterlessMethod(
                            selector, direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem", log);
                        return SelectorText(label, selectorProperty, paletteField);
                    });
            }

            string GridText(string label, string listProperty)
            {
                if (!(ReflectionAccess.ReadProperty<object>(viewModel, listProperty, log)
                    is System.Collections.IList items) || items.Count == 0)
                {
                    return $"{label}: none";
                }

                int selected = -1;
                for (int i = 0; i < items.Count; i++)
                {
                    if (ReflectionAccess.ReadProperty<bool>(items[i], "IsSelected", log))
                    {
                        selected = i;
                        break;
                    }
                }

                return $"{label}: {(selected < 0 ? "none" : (selected + 1).ToString())} of {items.Count}";
            }

            FaceGenRow GridRow(string label, string listProperty)
            {
                return new FaceGenRow(
                    text: () => GridText(label, listProperty),
                    adjust: direction =>
                    {
                        if (!(ReflectionAccess.ReadProperty<object>(viewModel, listProperty, log)
                            is System.Collections.IList items) || items.Count == 0)
                        {
                            return null;
                        }

                        int selected = -1;
                        for (int i = 0; i < items.Count; i++)
                        {
                            if (ReflectionAccess.ReadProperty<bool>(items[i], "IsSelected", log))
                            {
                                selected = i;
                                break;
                            }
                        }

                        int target = Math.Max(0, Math.Min(items.Count - 1, selected < 0 ? 0 : selected + direction));
                        ReflectionAccess.InvokeParameterlessMethod(items[target], "ExecuteAction", log);
                        return GridText(label, listProperty);
                    });
            }

            FaceGenRow ButtonRow(string label, string method, string? enabledProperty = null)
            {
                return new FaceGenRow(
                    text: () => label,
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, method, log),
                    disabled: enabledProperty == null
                        ? null
                        : () => !ReflectionAccess.ReadProperty<bool>(viewModel, enabledProperty, log));
            }

            List<FaceGenRow> BuildRows()
            {
                var rows = new List<FaceGenRow>();
                int tab = ReflectionAccess.ReadProperty<int>(viewModel, "Tab", log);

                // The category row (user design): the tab selector lives ON the list,
                // right under the header — Left/Right here switch categories.
                rows.Add(new FaceGenRow(
                    text: () => ComposeFaceGenTab(viewModel, log) ?? "Category",
                    adjust: direction =>
                    {
                        ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, direction > 0 ? "SelectNextTab" : "SelectPreviousTab", log);
                        return ComposeFaceGenTab(viewModel, log);
                    }));

                if (tab == 0)
                {
                    rows.Add(new FaceGenRow(
                        text: () => $"{ReflectionAccess.ReadProperty<string>(viewModel, "GenderLbl", log) ?? "Gender"}: "
                            + (ReflectionAccess.ReadProperty<int>(viewModel, "SelectedGender", log) != 0
                                ? "female" : "male"),
                        adjust: _ =>
                        {
                            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "CanChangeGender", log))
                            {
                                return "Gender cannot be changed here.";
                            }

                            int current = ReflectionAccess.ReadProperty<int>(viewModel, "SelectedGender", log);
                            ReflectionAccess.WriteProperty(viewModel, "SelectedGender", current == 0 ? 1 : 0, log);
                            return ReflectionAccess.ReadProperty<int>(viewModel, "SelectedGender", log) != 0
                                ? "female" : "male";
                        }));
                    if (ReflectionAccess.ReadProperty<bool>(viewModel, "CanChangeRace", log))
                    {
                        rows.Add(SelectorRow(
                            ReflectionAccess.ReadProperty<string>(viewModel, "RaceLbl", log) ?? "Race",
                            "RaceSelector", null));
                    }

                    rows.Add(SelectorRow(
                        ReflectionAccess.ReadProperty<string>(viewModel, "SkinColorLbl", log) ?? "Skin color",
                        "SkinColorSelector", "_skinColors"));
                }

                if (tab >= 0 && tab < FaceGenTabListProperties.Length
                    && ReflectionAccess.ReadProperty<object>(viewModel, FaceGenTabListProperties[tab], log)
                        is System.Collections.IList sliders)
                {
                    foreach (object? slider in sliders)
                    {
                        if (slider != null)
                        {
                            rows.Add(SliderRow(slider));
                        }
                    }
                }

                // Standalone pickers place themselves by their own TabID (voice, teeth,
                // eyebrows); the voice row's Space plays the current sample.
                // Index pickers built with the short constructor whose IsDiscrete
                // DEFAULTS TO FALSE (verified v1.4.8 — field round 38 heard the voice
                // preset as percentages): forced to option-style here.
                foreach ((string property, string method) in new[]
                {
                    ("SoundPreset", "ExecuteHearCurrentVoiceSample"), ("EyebrowTypes", ""), ("TeethTypes", ""),
                })
                {
                    object? special = ReflectionAccess.ReadProperty<object>(viewModel, property, log);
                    if (special != null
                        && ReflectionAccess.ReadProperty<int>(special, "TabID", log) == tab)
                    {
                        rows.Add(SliderRow(
                            special,
                            method.Length == 0
                                ? null
                                : () => ReflectionAccess.InvokeParameterlessMethod(viewModel, method, log),
                            forceDiscrete: true));
                    }
                }

                if (tab == 5)
                {
                    rows.Add(GridRow("Hair style", "HairTypes"));
                    if (ReflectionAccess.ReadProperty<object>(viewModel, "BeardTypes", log)
                        is System.Collections.IList beards && beards.Count > 0)
                    {
                        rows.Add(GridRow("Beard style", "BeardTypes"));
                    }

                    rows.Add(new FaceGenRow(
                        text: () => $"{ReflectionAccess.ReadProperty<string>(viewModel, "FlipHairLbl", log) ?? "Flip hair"}: "
                            + (ReflectionAccess.ReadProperty<bool>(viewModel, "FlipHairCb", log) ? "on" : "off"),
                        adjust: _ =>
                        {
                            bool current = ReflectionAccess.ReadProperty<bool>(viewModel, "FlipHairCb", log);
                            ReflectionAccess.WriteProperty(viewModel, "FlipHairCb", !current, log);
                            return ReflectionAccess.ReadProperty<bool>(viewModel, "FlipHairCb", log) ? "on" : "off";
                        }));
                    rows.Add(SelectorRow("Hair color", "HairColorSelector", "_hairColors"));
                }

                if (tab == 6)
                {
                    rows.Add(GridRow("Tattoo style", "TaintTypes"));
                    rows.Add(SelectorRow("Tattoo color", "TattooColorSelector", "_tattooColors"));
                }

                rows.Add(ButtonRow("Undo", "ExecuteUndo", "IsUndoEnabled"));
                rows.Add(ButtonRow("Redo", "ExecuteRedo", "IsRedoEnabled"));
                rows.Add(ButtonRow("Randomize this category", "ExecuteRandomize"));
                rows.Add(ButtonRow("Randomize everything", "ExecuteRandomizeAll"));
                rows.Add(ButtonRow("Reset this category", "ExecuteReset"));
                rows.Add(ButtonRow("Reset everything", "ExecuteResetAll"));
                return rows;
            }

            return new ListSource(
                count: () => BuildRows().Count,
                textAt: index =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Text() : "Unnamed item";
                },
                isDisabledAt: index =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count && rows[index].Disabled?.Invoke() == true;
                },
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var rows = BuildRows();
                    if (index >= 0 && index < rows.Count)
                    {
                        rows[index].Activate?.Invoke();
                    }
                },
                itemAt: _ => null,
                adjustAt: (index, direction) =>
                {
                    var rows = BuildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Adjust?.Invoke(direction) : null;
                });
        }

        /// <summary>Perk state words, from the game's PerkStates enum (verified v1.4.8).</summary>
        private static string DescribePerkState(int state)
        {
            switch (state)
            {
                case 0: return "locked";
                case 1: return "ready to choose";
                case 2: return "active";
                case 3: return "not chosen";
                case 4: return "choose the earlier perk first";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// The character sheet (movie 'CharacterDeveloper', C on the map). One list per
        /// hero (user design): the hero selector row first (Left/Right switch, and the
        /// game's own Q/E keys do the same), unspent-point rows, then Attributes,
        /// Skills, Character stats, and Traits sections. Right on a skill drills into
        /// its description, learning rate, effect lines, and perk rows; Left returns.
        /// Space spends: a focus point on a skill, an attribute point on an attribute
        /// (both through the VMs' own gated Execute methods; pending until the native
        /// Enter commits, R resets, Escape cancels) — and on a "ready to choose" perk
        /// it opens the game's own chooser (the ActivationPopup mechanic, IsActive
        /// probe). All reads live per call.
        /// </summary>
        private static ListSource? CreateCharacterSheetSource(object viewModel, Services.LogService log)
        {
            object? drilledSkill = null;

            object? Hero() => ReflectionAccess.ReadProperty<object>(viewModel, "CurrentCharacter", log);

            List<object> ItemsOf(object? host, string property)
            {
                var items = new List<object>();
                if (ReflectionAccess.ReadProperty<object>(host, property, log)
                    is System.Collections.IList list)
                {
                    foreach (object? item in list)
                    {
                        if (item != null)
                        {
                            items.Add(item);
                        }
                    }
                }

                return items;
            }

            string HeroRowText()
            {
                string name = ReflectionAccess.ReadProperty<string>(viewModel, "CurrentCharacterNameText", log)
                    ?? "Hero";
                object? selector = ReflectionAccess.ReadProperty<object>(viewModel, "CharacterList", log);
                int index = ReflectionAccess.ReadProperty<int>(selector, "SelectedIndex", log);
                int count = ReflectionAccess.ReadProperty<object>(selector, "ItemList", log)
                    is System.Collections.IList heroes ? heroes.Count : 0;
                return count > 1 ? $"Hero: {name}, {index + 1} of {count}" : $"Hero: {name}";
            }

            string SkillRowText(object skill)
            {
                string name = ReflectionAccess.ReadProperty<string>(skill, "NameText", log) ?? "Skill";
                int level = ReflectionAccess.ReadProperty<int>(skill, "Level", log);
                int focus = ReflectionAccess.ReadProperty<int>(skill, "CurrentFocusLevel", log);
                var parts = new List<string> { $"{name} {level}", $"focus {focus}" };
                int unopened = ReflectionAccess.ReadProperty<int>(skill, "NumOfUnopenedPerks", log);
                if (unopened > 0)
                {
                    parts.Add(unopened == 1 ? "1 perk to choose" : $"{unopened} perks to choose");
                }

                if (ReflectionAccess.ReadProperty<bool>(skill, "CanAddFocus", log))
                {
                    parts.Add("can add focus");
                }

                return string.Join(", ", parts);
            }

            string PerkRowText(object perk)
            {
                // The real localized name lives on the underlying PerkObject
                // (PropertyObject.Name, verified); the VM's PerkId is an internal
                // path-prefixed id ("SPPerks\..." — field round 43 heard the prefix),
                // kept only as the fallback with its path stripped.
                string? name = ReflectionAccess.ReadPropertyAsText(perk, "Perk.Name", log);
                if (string.IsNullOrWhiteSpace(name))
                {
                    string id = ReflectionAccess.ReadProperty<string>(perk, "PerkId", log) ?? "Perk";
                    int cut = id.LastIndexOfAny(new[] { '\\', '/' });
                    name = SplitCamelCase(cut >= 0 ? id.Substring(cut + 1) : id);
                }

                int level = ReflectionAccess.ReadProperty<int>(perk, "Level", log);
                string state = DescribePerkState(ReflectionAccess.ReadProperty<int>(perk, "PerkState", log));
                string text = $"{name}, at {level}";
                if (state.Length > 0)
                {
                    text = $"{text}, {state}";
                }

                // Sighted players read the description on hover — it rides the row here.
                string? description = ReflectionAccess.ReadPropertyAsText(perk, "Perk.Description", log);
                return string.IsNullOrWhiteSpace(description) ? text : $"{text}. {description}";
            }

            List<(string? FixedText, object? Item, string Kind)> Flatten()
            {
                var flat = new List<(string?, object?, string)>();
                object? hero = Hero();

                if (drilledSkill != null)
                {
                    flat.Add((null, drilledSkill, "skill"));
                    string? description = ReflectionAccess.ReadProperty<string>(
                        drilledSkill, "DescriptionText", log);
                    if (!string.IsNullOrWhiteSpace(description))
                    {
                        flat.Add((description, null, "info"));
                    }

                    string? governedBy = ReflectionAccess.ReadProperty<string>(
                        drilledSkill, "AttributesText", log);
                    if (!string.IsNullOrWhiteSpace(governedBy))
                    {
                        flat.Add((governedBy, null, "info"));
                    }

                    string? rate = ReflectionAccess.ReadProperty<string>(
                        drilledSkill, "CurrentLearningRateText", log);
                    if (!string.IsNullOrWhiteSpace(rate))
                    {
                        flat.Add((rate, null, "info"));
                    }

                    // How the skill is actually raised — hover text sighted players get.
                    string? howToLearn = ReflectionAccess.ReadProperty<string>(
                        drilledSkill, "HowToLearnText", log);
                    if (!string.IsNullOrWhiteSpace(howToLearn))
                    {
                        string title = ReflectionAccess.ReadProperty<string>(
                            drilledSkill, "HowToLearnTitle", log) ?? "How to learn";
                        flat.Add((string.IsNullOrWhiteSpace(title)
                            ? howToLearn!
                            : $"{title}: {howToLearn}", null, "info"));
                    }

                    foreach (object effect in ItemsOf(drilledSkill, "SkillEffects"))
                    {
                        string? line = ReflectionAccess.ReadProperty<string>(effect, "Item", log);
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            flat.Add((line, null, "info"));
                        }
                    }

                    var perks = ItemsOf(drilledSkill, "Perks");
                    flat.Add((perks.Count == 0 ? "Perks, none" : "Perks", null, "info"));
                    foreach (object perk in perks)
                    {
                        flat.Add((null, perk, "perk"));
                    }

                    return flat;
                }

                flat.Add((null, null, "heroRow"));

                // The level bar, from the game's own self-formatted strings.
                string? levelText = ReflectionAccess.ReadProperty<string>(hero, "HeroNextLevelText", log);
                string? progress = ReflectionAccess.ReadProperty<string>(hero, "LevelProgressText", log);
                if (!string.IsNullOrWhiteSpace(levelText))
                {
                    flat.Add((string.IsNullOrWhiteSpace(progress)
                        ? levelText!.Trim()
                        : $"{levelText!.Trim()}, {progress!.Trim()}", null, "info"));
                }

                string focusLabel = ReflectionAccess.ReadProperty<string>(hero, "FocusPointsText", log)
                    ?? string.Empty;
                if (string.IsNullOrWhiteSpace(focusLabel))
                {
                    focusLabel = "Focus points";
                }

                flat.Add((
                    $"{focusLabel}: {ReflectionAccess.ReadProperty<int>(hero, "UnspentCharacterPoints", log)}",
                    null, "info"));
                flat.Add((
                    $"Attribute points: {ReflectionAccess.ReadProperty<int>(hero, "UnspentAttributePoints", log)}",
                    null, "info"));

                flat.Add(("Attributes", null, "info"));
                foreach (object attribute in ItemsOf(hero, "Attributes"))
                {
                    flat.Add((null, attribute, "attribute"));
                }

                string skillsHeader = ReflectionAccess.ReadProperty<string>(viewModel, "SkillsText", log)
                    ?? "Skills";
                flat.Add((string.IsNullOrWhiteSpace(skillsHeader) ? "Skills" : skillsHeader, null, "info"));
                foreach (object skill in ItemsOf(hero, "Skills"))
                {
                    flat.Add((null, skill, "skillRow"));
                }

                flat.Add(("Character", null, "info"));
                foreach (object stat in ItemsOf(hero, "CharacterStats"))
                {
                    string definition = ReflectionAccess.ReadProperty<string>(stat, "Definition", log)
                        ?? string.Empty;
                    string value = ReflectionAccess.ReadProperty<string>(stat, "Value", log) ?? string.Empty;
                    flat.Add((string.IsNullOrWhiteSpace(definition) ? value : $"{definition}: {value}",
                        null, "info"));
                }

                var traits = ItemsOf(hero, "Traits");
                flat.Add((traits.Count == 0 ? "Traits, none" : "Traits", null, "info"));
                foreach (object trait in traits)
                {
                    string? id = ReflectionAccess.ReadProperty<string>(trait, "TraitId", log);
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        int value = ReflectionAccess.ReadProperty<int>(trait, "Value", log);
                        string row = $"{SplitCamelCase(id!)} {value}";
                        // The trait tooltip is a real readable hint (unlike the
                        // delegate-based stat hints) — sighted players hover for it.
                        string? tooltip = ReflectionAccess.ReadPropertyAsText(trait, "Hint.HintText", log);
                        flat.Add((string.IsNullOrWhiteSpace(tooltip) ? row : $"{row}. {tooltip}",
                            null, "info"));
                    }
                }

                return flat;
            }

            string TextFor((string? FixedText, object? Item, string Kind) entry)
            {
                if (entry.FixedText != null)
                {
                    return entry.FixedText;
                }

                switch (entry.Kind)
                {
                    case "heroRow":
                        return HeroRowText();
                    case "attribute":
                    {
                        // The VM's Name is the ABBREVIATION ("VIG") and its Description a
                        // composite ending in the sighted panel's bound-skills intro line
                        // (both verified, field round 44) — the underlying AttributeType
                        // (a PropertyObject) carries the pure full name and description.
                        string? name = ReflectionAccess.ReadPropertyAsText(entry.Item, "AttributeType.Name", log);
                        if (string.IsNullOrWhiteSpace(name))
                        {
                            name = ReflectionAccess.ReadProperty<string>(entry.Item, "Name", log) ?? "Attribute";
                        }

                        int value = ReflectionAccess.ReadProperty<int>(entry.Item, "AttributeValue", log);
                        string text = ReflectionAccess.ReadProperty<bool>(entry.Item, "CanAddPoint", log)
                            ? $"{name}: {value}, can increase"
                            : $"{name}: {value}";

                        // The governed skills, as the sighted inspect panel shows them.
                        var governed = new List<string>();
                        foreach (object bound in ItemsOf(entry.Item, "BoundSkills"))
                        {
                            string? skillName = ReflectionAccess.ReadProperty<string>(bound, "Name", log);
                            if (!string.IsNullOrWhiteSpace(skillName))
                            {
                                governed.Add(skillName!);
                            }
                        }

                        if (governed.Count > 0)
                        {
                            text += $", governs {string.Join(", ", governed)}";
                        }

                        // The inspect panel's attribute description, for parity — read
                        // pure from the AttributeType, not the VM's composite.
                        string? description = ReflectionAccess.ReadPropertyAsText(
                            entry.Item, "AttributeType.Description", log);
                        return string.IsNullOrWhiteSpace(description) ? text : $"{text}. {description}";
                    }

                    case "skillRow":
                    case "skill":
                        return entry.Item == null ? "Skill" : SkillRowText(entry.Item);
                    case "perk":
                        return entry.Item == null ? "Perk" : PerkRowText(entry.Item);
                    default:
                        return "Entry";
                }
            }

            return new ListSource(
                count: () => Flatten().Count,
                textAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? TextFor(flat[index]) : "Unnamed item";
                },
                isDisabledAt: _ => false,
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return;
                    }

                    (_, object? item, string kind) = flat[index];
                    switch (kind)
                    {
                        case "attribute":
                            if (ReflectionAccess.ReadProperty<bool>(item, "CanAddPoint", log))
                            {
                                ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAddAttributePoint", log);
                            }
                            else
                            {
                                log.Debug("Attribute point not addable here.");
                            }

                            break;
                        case "skillRow":
                        case "skill":
                            if (ReflectionAccess.ReadProperty<bool>(item, "CanAddFocus", log))
                            {
                                ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAddFocus", log);
                            }
                            else
                            {
                                log.Debug("Focus point not addable here.");
                            }

                            break;
                        case "perk":
                            // Only "ready to choose" perks open the game's chooser.
                            if (ReflectionAccess.ReadProperty<int>(item, "PerkState", log) == 1)
                            {
                                ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteStartSelection", log);
                            }
                            else
                            {
                                log.Debug("Perk is not in a selectable state.");
                            }

                            break;
                    }
                },
                itemAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count ? flat[index].Item : null;
                },
                adjustAt: (index, direction) =>
                {
                    var flat = Flatten();

                    if (drilledSkill != null)
                    {
                        if (direction < 0)
                        {
                            drilledSkill = null;
                            return "Skills.";
                        }

                        return null;
                    }

                    if (index < 0 || index >= flat.Count)
                    {
                        return null;
                    }

                    (_, object? item, string kind) = flat[index];
                    if (kind == "heroRow")
                    {
                        object? selector = ReflectionAccess.ReadProperty<object>(viewModel, "CharacterList", log);
                        ReflectionAccess.InvokeParameterlessMethod(
                            selector,
                            direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem",
                            log);
                        return HeroRowText();
                    }

                    if (direction > 0 && kind == "skillRow" && item != null)
                    {
                        drilledSkill = item;
                        int perkCount = ItemsOf(item, "Perks").Count;
                        string name = ReflectionAccess.ReadProperty<string>(item, "NameText", log) ?? "Skill";
                        string noun = perkCount == 1 ? "perk" : "perks";
                        return $"{name}. {perkCount} {noun}. Left goes back.";
                    }

                    return null;
                });
        }

        /// <summary>
        /// The perk chooser (PerkSelectionVM, embedded — signals with IsActive): the
        /// candidates carry full name, role, and description; Space picks one and the
        /// game closes the chooser itself.
        /// </summary>
        private static readonly ScreenDescriptor CharacterPerkSelection = new ScreenDescriptor("Perk choice")
        {
            AttachHint = "Up and down browse the perks, Space picks one.",
            ListPropertyName = "AvailablePerks",
            ItemTextProperty = "PerkName",
            ItemTextExtraParts = new[]
            {
                (string.Empty, "PerkRole", false),
                (string.Empty, "PerkDescription", false),
            },
            ItemActivateMethod = "ExecuteSelection",
            SuppressEnterActivation = true,
        };

        /// <summary>
        /// A shown scene notification must NEVER stay silent: it freezes the map until
        /// dismissed, and not every type fills TitleText (the met-a-notable one doesn't —
        /// from the field: an invisible modal froze the map until a mouse click).
        /// Whatever texts the active type carries are read; with none, the generic line
        /// still tells the player a notice is up and Enter clears it.
        /// </summary>
        internal static string? ComposeSceneNotification(object viewModel, Services.LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "IsShown", log))
            {
                return null;
            }

            var parts = new List<string> { "Notice" };
            foreach (string property in new[] { "TitleText", "AffirmativeDescription", "CancelDescription" })
            {
                string? value = ReflectionAccess.ReadProperty<string>(viewModel, property, log);
                if (!string.IsNullOrWhiteSpace(value))
                {
                    parts.Add(value!.TrimEnd('.', ' '));
                }
            }

            if (parts.Count == 1)
            {
                log.Debug("Scene notification shown with no readable text; announcing generically.");
            }

            parts.Add("Press Enter to continue.");
            return string.Join(". ", parts);
        }

        /// <summary>
        /// The campaign's quick-information banners (movie 'GameNotificationUI'): met
        /// characters, quest outcomes, towns falling. The host seeds a literal "NULL"
        /// placeholder item at construction (decompile-verified) — filtered here.
        /// Announcer-voiced banners lead with the speaker's name.
        /// </summary>
        internal static string? ComposeGameNotification(object viewModel, Services.LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "GotNotification", log))
            {
                return null;
            }

            string? text = ReflectionAccess.ReadProperty<string>(
                viewModel, "CurrentNotification.GameNotificationText", log);
            if (string.IsNullOrWhiteSpace(text) || string.Equals(text, "NULL", StringComparison.Ordinal))
            {
                return null;
            }

            string? speaker = ReflectionAccess.ReadProperty<string>(
                viewModel, "CurrentNotification.CharacterNameText", log);
            return string.IsNullOrWhiteSpace(speaker) ? text : $"{speaker}: {text}";
        }

        private static string? ComposeTutorialHint(object viewModel, Services.LogService log)
        {
            if (!ReflectionAccess.ReadProperty<bool>(viewModel, "IsVisible", log))
            {
                return null;
            }

            foreach (string slot in TutorialSlotProperties)
            {
                object? item = ReflectionAccess.ReadProperty<object>(viewModel, slot, log);
                if (item == null || !ReflectionAccess.ReadProperty<bool>(item, "IsEnabled", log))
                {
                    continue;
                }

                string? title = ReflectionAccess.ReadProperty<string>(item, "TitleText", log);
                string? description = ReflectionAccess.ReadProperty<string>(item, "DescriptionText", log);
                string? step = ReflectionAccess.ReadProperty<string>(item, "StepCountText", log);
                if (string.Equals(step, "DISABLED", StringComparison.Ordinal))
                {
                    step = null; // The game's own placeholder for single-step hints (never rendered).
                }
                var parts = new System.Collections.Generic.List<string> { "Hint" };
                if (!string.IsNullOrEmpty(title))
                {
                    parts.Add(title!);
                }

                if (!string.IsNullOrEmpty(description))
                {
                    parts.Add(description!);
                }

                if (!string.IsNullOrEmpty(step))
                {
                    parts.Add(step!);
                }

                return parts.Count > 1 ? string.Join(". ", parts) : null;
            }

            return null;
        }

        /// <summary>
        /// A live delegate row for hand-built panel lists (kingdom screen, army
        /// management): every accessor re-reads game state at call time.
        /// </summary>
        private sealed class PanelRow
        {
            public PanelRow(
                Func<string> text,
                Func<int, string?>? adjust = null,
                Action? activate = null,
                Func<bool>? disabled = null,
                Func<string?>? disabledReason = null,
                Func<object?>? item = null,
                Func<string?>? alternate = null,
                Func<string?>? activateForResult = null)
            {
                Text = text;
                Adjust = adjust;
                Activate = activate;
                Disabled = disabled;
                DisabledReason = disabledReason;
                Item = item;
                Alternate = alternate;
                ActivateForResult = activateForResult;
            }

            public Func<string> Text { get; }

            public Func<int, string?>? Adjust { get; }

            public Action? Activate { get; }

            public Func<bool>? Disabled { get; }

            public Func<string?>? DisabledReason { get; }

            /// <summary>The live game item behind a data row (ItemFocusMethod target); null for control rows.</summary>
            public Func<object?>? Item { get; }

            public Func<string?>? Alternate { get; }

            /// <summary>
            /// Space with a spoken outcome (the deployment lock toggle): the result is
            /// spoken instead of the row; null falls through to Activate.
            /// </summary>
            public Func<string?>? ActivateForResult { get; }
        }

        /// <summary>Wraps a live row builder as a ListSource; rows are rebuilt on every access.</summary>
        private static ListSource RowsToSource(Func<List<PanelRow>> buildRows)
        {
            return new ListSource(
                count: () => buildRows().Count,
                textAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Text() : "Unnamed item";
                },
                isDisabledAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count && rows[index].Disabled?.Invoke() == true;
                },
                isHiddenAt: _ => false,
                activateAt: index =>
                {
                    var rows = buildRows();
                    if (index >= 0 && index < rows.Count)
                    {
                        rows[index].Activate?.Invoke();
                    }
                },
                itemAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Item?.Invoke() : null;
                },
                adjustAt: (index, direction) =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Adjust?.Invoke(direction) : null;
                },
                disabledReasonAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].DisabledReason?.Invoke() : null;
                },
                alternateAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].Alternate?.Invoke() : null;
                },
                activateForResultAt: index =>
                {
                    var rows = buildRows();
                    return index >= 0 && index < rows.Count ? rows[index].ActivateForResult?.Invoke() : null;
                });
        }

        /// <summary>
        /// The kingdom screen's five categories in the game's own index order
        /// (KingdomManagementVM.SetSelectedCategory, verified v1.4.8): label property on
        /// the host, the tab child VM's Show path, and a fallback label.
        /// </summary>
        private static readonly (string LabelProperty, string ShowPath, string Fallback)[] KingdomTabs =
        {
            ("ClansText", "Clan.Show", "Clans"),
            ("FiefsText", "Settlement.Show", "Fiefs"),
            ("PoliciesText", "Policy.Show", "Policies"),
            ("ArmiesText", "Army.Show", "Armies"),
            ("DiplomacyText", "Diplomacy.Show", "Diplomacy"),
        };

        private static int ActiveKingdomTab(object viewModel, Services.LogService log)
        {
            for (int i = 0; i < KingdomTabs.Length; i++)
            {
                if (ReflectionAccess.ReadProperty<bool>(viewModel, KingdomTabs[i].ShowPath, log))
                {
                    return i;
                }
            }

            return 1; // the game's initial category (Fiefs)
        }

        private static string? ComposeKingdomTab(object viewModel, Services.LogService log)
        {
            int active = ActiveKingdomTab(viewModel, log);
            string? label = ReflectionAccess.ReadProperty<string>(viewModel, KingdomTabs[active].LabelProperty, log);
            if (string.IsNullOrEmpty(label))
            {
                label = KingdomTabs[active].Fallback;
            }

            return $"{label} tab, {active + 1} of {KingdomTabs.Length}";
        }

        private static List<object> KingdomItems(object host, string listPath, Services.LogService log)
        {
            var items = new List<object>();
            if (ReflectionAccess.ReadProperty<object>(host, listPath, log) is System.Collections.IList list)
            {
                foreach (object? item in list)
                {
                    if (item != null)
                    {
                        items.Add(item);
                    }
                }
            }

            return items;
        }

        /// <summary>
        /// The kingdom screen (movie 'KingdomManagement', K on the map). Row one is the
        /// category row (the facegen pattern): Left/Right on it — or Tab anywhere —
        /// switch the game's own five categories, and the rows below re-read the active
        /// tab live. Data rows drive the game's real selection through OnSelect
        /// (ItemFocusMethod), so the tab's action rows always act on the focused entry,
        /// with the game's own gates and hover reasons. All member names verified against
        /// decompiled v1.4.8.
        /// </summary>
        private static ListSource? CreateKingdomSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            int Int(object? target, string property) =>
                ReflectionAccess.ReadProperty<int>(target, property, log);

            void AddPart(List<string> parts, string value)
            {
                if (!string.IsNullOrEmpty(value))
                {
                    parts.Add(value);
                }
            }

            string Join(List<string> parts) => string.Join(", ", parts);

            PanelRow ActionRow(
                object target, string label, string method, string enabledProperty, string reasonPath)
            {
                return new PanelRow(
                    text: () => label,
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(target, method, log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(target, enabledProperty, log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(target, reasonPath, log));
            }

            void AddClanRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Clan", log);
                if (tab == null)
                {
                    return;
                }

                foreach (object clan in KingdomItems(tab, "Clans", log))
                {
                    object item = clan;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            var parts = new List<string> { Text(item, "Name") };
                            // ClanType (KingdomClanItemVM.Refresh, verified): 1 ruling, 2 mercenary.
                            int clanType = Int(item, "ClanType");
                            if (clanType == 1)
                            {
                                parts.Add("ruling clan");
                            }
                            else if (clanType == 2)
                            {
                                parts.Add("mercenary");
                            }

                            AddPart(parts, Text(item, "TierText"));
                            parts.Add($"{Int(item, "NumOfMembers")} members");
                            parts.Add($"{Int(item, "NumOfFiefs")} fiefs");
                            parts.Add($"influence {Int(item, "Influence")}");
                            if (ReflectionAccess.ReadProperty<bool>(item, "IsSelected", log))
                            {
                                parts.Add("selected");
                            }

                            return Join(parts);
                        },
                        item: () => item));
                }

                rows.Add(new PanelRow(
                    text: () => $"{Text(tab, "SupportText")} {Text(tab, "CurrentSelectedClan.Name")}: "
                        + $"costs {Int(tab, "SupportCost")} influence. {Text(tab, "SupportActionExplanationText")}",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteSupport", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanSupportCurrentClan", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "SupportHint.HintText", log)));
                rows.Add(new PanelRow(
                    text: () => $"{Text(tab, "ExpelActionText")}: expel {Text(tab, "CurrentSelectedClan.Name")}, "
                        + $"costs {Int(tab, "ExpelCost")} influence. {Text(tab, "ExpelActionExplanationText")}",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteExpelCurrentClan", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanExpelCurrentClan", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "ExpelHint.HintText", log)));
            }

            void AddFiefRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Settlement", log);
                if (tab == null)
                {
                    return;
                }

                foreach (object settlement in KingdomItems(tab, "Settlements", log))
                {
                    object item = settlement;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            var parts = new List<string> { Text(item, "Name") };
                            string owner = Text(item, "Owner.NameText");
                            if (owner.Length > 0)
                            {
                                parts.Add($"owner {owner}");
                            }

                            string governor = Text(item, "GovernorName");
                            if (governor.Length > 0)
                            {
                                parts.Add($"governor {governor}");
                            }

                            parts.Add($"prosperity {Int(item, "Prosperity")}");
                            parts.Add($"garrison {Int(item, "Garrison")}");
                            parts.Add($"militia {Int(item, "Militia")}");
                            int villages = KingdomItems(item, "Villages", log).Count;
                            if (villages > 0)
                            {
                                parts.Add($"{villages} villages");
                            }

                            if (ReflectionAccess.ReadProperty<bool>(item, "IsSelected", log))
                            {
                                parts.Add("selected");
                            }

                            return Join(parts);
                        },
                        item: () => item));
                }

                rows.Add(new PanelRow(
                    text: () =>
                    {
                        string cost = ReflectionAccess.ReadProperty<bool>(tab, "HasCost", log)
                            ? $", costs {Int(tab, "AnnexCost")} influence"
                            : string.Empty;
                        return $"{Text(tab, "AnnexText")}: {Text(tab, "CurrentSelectedSettlement.Name")}{cost}. "
                            + Text(tab, "AnnexActionExplanationText");
                    },
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteAnnex", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanAnnexCurrentSettlement", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "AnnexHint.HintText", log)));
            }

            void AddPolicyRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Policy", log);
                if (tab == null)
                {
                    return;
                }

                // The sighted panel shows ONE list at a time: active policies normally,
                // proposable ones in propose mode (ExecuteSwitchMode toggles).
                bool proposeMode = ReflectionAccess.ReadProperty<bool>(tab, "IsInProposeMode", log);
                string countText = Text(tab, proposeMode ? "NumOfOtherPoliciesText" : "NumOfActivePoliciesText");
                rows.Add(new PanelRow(text: () => $"{Text(tab, "CurrentActiveModeText")} {countText}".Trim()));
                foreach (object policy in KingdomItems(tab, proposeMode ? "OtherPolicies" : "ActivePolicies", log))
                {
                    object item = policy;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            var parts = new List<string> { Text(item, "Name") };
                            AddPart(parts, Text(item, "Explanation"));
                            foreach (object effect in KingdomItems(item, "PolicyEffectList", log))
                            {
                                AddPart(parts, Text(effect, "Text"));
                            }

                            if (ReflectionAccess.ReadProperty<bool>(item, "IsSelected", log))
                            {
                                parts.Add("selected");
                            }

                            return Join(parts);
                        },
                        item: () => item));
                }

                rows.Add(new PanelRow(
                    text: () => $"{Text(tab, "ProposeOrDisavowText")}: {Text(tab, "CurrentSelectedPolicy.Name")}, "
                        + $"costs {Int(tab, "ProposalAndDisavowalCost")} influence. "
                        + $"{Text(tab, "PolicyLikelihoodText")} likelihood. {Text(tab, "ProposeActionExplanationText")}",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteProposeOrDisavow", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanProposeOrDisavowPolicy", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "DoneHint.HintText", log)));
                rows.Add(new PanelRow(
                    text: () => Text(tab, "CurrentActionText"),
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteSwitchMode", log)));
            }

            void AddArmyRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Army", log);
                if (tab == null)
                {
                    return;
                }

                foreach (object army in KingdomItems(tab, "Armies", log))
                {
                    object item = army;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            var parts = new List<string> { Text(item, "ArmyName") };
                            string leader = Text(item, "Leader.NameText");
                            if (leader.Length > 0)
                            {
                                parts.Add($"leader {leader}");
                            }

                            parts.Add($"{KingdomItems(item, "Parties", log).Count} parties");
                            parts.Add($"{Int(item, "Strength")} men");
                            parts.Add($"cohesion {Int(item, "Cohesion")}");
                            AddPart(parts, Text(item, "Location"));
                            AddPart(parts, Text(item, "Behavior"));
                            if (ReflectionAccess.ReadProperty<bool>(item, "IsMainArmy", log))
                            {
                                parts.Add("your army");
                            }

                            if (ReflectionAccess.ReadProperty<bool>(item, "IsSelected", log))
                            {
                                parts.Add("selected");
                            }

                            return Join(parts);
                        },
                        item: () => item));
                }

                // Create and Manage both open the army management screen (the game's
                // OpenArmyManagement flow serves both; verified GauntletKingdomScreen).
                rows.Add(ActionRow(tab, Text(tab, "CreateArmyText"), "ExecuteManageArmy",
                    "CanCreateArmy", "CreateArmyHint.HintText"));
                rows.Add(new PanelRow(
                    text: () => $"{Text(tab, "ManageText")} {Text(tab, "CurrentSelectedArmy.ArmyName")}",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteManageArmy", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanManageCurrentArmy", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "ManageArmyHint.HintText", log)));
                rows.Add(new PanelRow(
                    text: () => $"{Text(tab, "DisbandText")} {Text(tab, "CurrentSelectedArmy.ArmyName")}: "
                        + $"costs {Int(tab, "DisbandCost")} influence",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteDisbandCurrentArmy", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanDisbandCurrentArmy", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "DisbandHint.HintText", log)));
                rows.Add(new PanelRow(
                    text: () => $"{Text(tab, "ShowOnMapText")}: closes this screen",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteShowOnMap", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanShowLocationOfCurrentArmy", log)));
            }

            void AddDiplomacyRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Diplomacy", log);
                if (tab == null)
                {
                    return;
                }

                rows.Add(new PanelRow(
                    text: () => $"{Text(tab, "PlayerWarsText")} {Text(tab, "NumOfPlayerWarsText")}".Trim()));
                foreach (object war in KingdomItems(tab, "PlayerWars", log))
                {
                    object item = war;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            string name = Text(item, "WarName");
                            var parts = new List<string>
                            {
                                name.Length > 0 ? name : $"War with {Text(item, "Faction2Name")}",
                            };
                            AddPart(parts, Text(item, "NumberOfDaysSinceWarBegan"));
                            parts.Add($"war score {Int(item, "Score")}");
                            parts.Add($"casualties: yours {Int(item, "CasualtiesOfFaction1")}, "
                                + $"theirs {Int(item, "CasualtiesOfFaction2")}");
                            AddPart(parts, Text(item, "Faction1TributeText"));
                            AddPart(parts, Text(item, "Faction2TributeText"));
                            if (ReflectionAccess.ReadProperty<bool>(item, "IsSelected", log))
                            {
                                parts.Add("selected");
                            }

                            return Join(parts);
                        },
                        item: () => item));
                }

                rows.Add(new PanelRow(
                    text: () => $"{Text(tab, "PlayerTrucesText")} {Text(tab, "NumOfPlayerTrucesText")}".Trim()));
                foreach (object truce in KingdomItems(tab, "PlayerTruces", log))
                {
                    object item = truce;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            var parts = new List<string> { Text(item, "Faction2Name") };
                            AddPart(parts, Text(item, "Faction1TributeText"));
                            AddPart(parts, Text(item, "Faction2TributeText"));
                            if (ReflectionAccess.ReadProperty<bool>(item, "HasAlliance", log))
                            {
                                parts.Add($"alliance until {Text(item, "AllianceEndTimeStr")}");
                            }

                            if (ReflectionAccess.ReadProperty<bool>(item, "HasTradeAgreement", log))
                            {
                                parts.Add($"trade agreement until {Text(item, "TradeAgreementEndTimeStr")}");
                            }

                            if (ReflectionAccess.ReadProperty<bool>(item, "IsSelected", log))
                            {
                                parts.Add("selected");
                            }

                            return Join(parts);
                        },
                        item: () => item));
                }

                // War strategy (ruler-only writes; the game gates internally): a selector
                // row shown while the selected diplomacy item is a war.
                if (ReflectionAccess.ReadProperty<bool>(tab, "IsWar", log))
                {
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            object? selector = ReflectionAccess.ReadProperty<object>(tab, "BehaviorSelection", log);
                            int index = Int(selector, "SelectedIndex");
                            int count = ReflectionAccess.ReadProperty<object>(selector, "ItemList", log)
                                is System.Collections.IList list ? list.Count : 0;
                            return $"{Text(tab, "BehaviorSelectionTitle")}: "
                                + $"{Text(selector, "SelectedItem.StringItem")}, {index + 1} of {count}";
                        },
                        adjust: direction =>
                        {
                            object? selector = ReflectionAccess.ReadProperty<object>(tab, "BehaviorSelection", log);
                            ReflectionAccess.InvokeParameterlessMethod(
                                selector, direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem", log);
                            return $"{Text(selector, "SelectedItem.StringItem")}";
                        },
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(
                            tab, "CurrentSelectedDiplomacyItem.IsBehaviorSelectionEnabled", log)));
                }

                foreach (object action in KingdomItems(tab, "Actions", log))
                {
                    object item = action;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            var parts = new List<string> { Text(item, "Name") };
                            AddPart(parts, Text(item, "Explanation"));
                            int cost = Int(item, "InfluenceCost");
                            if (cost > 0)
                            {
                                parts.Add($"costs {cost} influence");
                            }

                            return Join(parts);
                        },
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAction", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsEnabled", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(item, "Hint.HintText", log)));
                }
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();

                // The category row (facegen pattern): Left/Right here switch the game's
                // own categories; the rows below re-read the active tab live.
                rows.Add(new PanelRow(
                    text: () => ComposeKingdomTab(viewModel, log) ?? "Category",
                    adjust: direction =>
                    {
                        ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, direction > 0 ? "SelectNextCategory" : "SelectPreviousCategory", log);
                        return ComposeKingdomTab(viewModel, log);
                    }));
                rows.Add(new PanelRow(
                    text: () => $"{Text(viewModel, "LeaderText")}: {Text(viewModel, "Leader.NameText")}"));

                switch (ActiveKingdomTab(viewModel, log))
                {
                    case 0:
                        AddClanRows(rows, viewModel);
                        break;
                    case 1:
                        AddFiefRows(rows, viewModel);
                        break;
                    case 2:
                        AddPolicyRows(rows, viewModel);
                        break;
                    case 3:
                        AddArmyRows(rows, viewModel);
                        break;
                    default:
                        AddDiplomacyRows(rows, viewModel);
                        break;
                }

                // Leave kingdom / abdicate (the game's own flows end in narrated
                // inquiries). Its disabled tooltip is a delegate-only
                // BasicTooltipViewModel — nothing readable exists, so the row goes
                // plain ", disabled" (same class as character-stat hints, round 44).
                string kingdomAction = Text(viewModel, "KingdomActionText");
                if (kingdomAction.Length > 0)
                {
                    rows.Add(new PanelRow(
                        text: () => Text(viewModel, "KingdomActionText"),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, "ExecuteKingdomAction", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(
                            viewModel, "IsKingdomActionEnabled", log)));
                }

                // Wording matches the game's own str_change_kingdom_name inquiry title;
                // the sighted button is icon-only.
                rows.Add(new PanelRow(
                    text: () => "Change kingdom name",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(
                        viewModel, "ExecuteChangeKingdomName", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(
                        viewModel, "PlayerCanChangeKingdomName", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(
                        viewModel, "ChangeKingdomNameHint.HintText", log)));
                return rows;
            }

            return RowsToSource(BuildRows);
        }

        /// <summary>Support strengths in the game's button order (SupportWeights 2..4, verified v1.4.8).</summary>
        private static readonly string[] DecisionStrengthNames = { "Slightly favor", "Strongly favor", "Fully push" };

        /// <summary>
        /// The kingdom decision (election) popup: options with win chances and influence
        /// costs; Space votes for the focused option through the game's own
        /// ExecuteSelection; for supporters, Left/Right then set the support strength via
        /// the same OnSupportStrengthChange(index) the sighted strength buttons bind.
        /// Enter finalizes natively (the screen maps Confirm -> ExecuteFinalSelection,
        /// gated on CanEndDecision).
        /// </summary>
        private static ListSource? CreateKingdomDecisionSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            string? AdjustStrength(object option, int direction)
            {
                if (!ReflectionAccess.ReadProperty<bool>(viewModel, "CurrentDecision.IsPlayerSupporter", log))
                {
                    return null; // the ruler chooses outright; strengths are a supporter concept
                }

                if (ReflectionAccess.ReadProperty<bool>(option, "IsOptionForAbstain", log))
                {
                    return "Abstain has no support strength.";
                }

                if (!ReflectionAccess.ReadProperty<bool>(option, "IsSelected", log))
                {
                    return "Vote for this option first, with Space.";
                }

                // CurrentSupportWeight: SlightlyFavor=2 .. FullyPush=4 (verified enum).
                object? weight = ReflectionAccess.ReadProperty<object>(option, "CurrentSupportWeight", log);
                int current = -1;
                try
                {
                    current = Convert.ToInt32(weight) - 2;
                }
                catch (Exception exception)
                {
                    log.Error("Support weight read failed.", exception);
                }

                int target = current < 0
                    ? (direction > 0 ? 0 : -1)
                    : current + direction;
                target = Math.Max(0, Math.Min(DecisionStrengthNames.Length - 1, target));
                string cost = Text(option, $"SupportOption{target + 1}Text");
                if (!ReflectionAccess.ReadProperty<bool>(option, $"IsSupportOption{target + 1}Enabled", log))
                {
                    return $"Not enough influence to {DecisionStrengthNames[target].ToLowerInvariant()}.";
                }

                ReflectionAccess.InvokeMethodWithArgs(option, "OnSupportStrengthChange", new object[] { target }, log);
                return $"{DecisionStrengthNames[target]}, costs {cost} influence.";
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();
                foreach (object option in KingdomItems(viewModel, "CurrentDecision.DecisionOptionsList", log))
                {
                    object item = option;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            var parts = new List<string> { Text(item, "Name") };
                            string description = Text(item, "Description");
                            if (description.Length > 0)
                            {
                                parts.Add(description);
                            }

                            string win = Text(item, "WinPercentageStr");
                            if (win.Length > 0)
                            {
                                parts.Add($"win chance {win}");
                            }

                            string sponsor = Text(item, "Sponsor.NameText");
                            if (sponsor.Length > 0)
                            {
                                parts.Add($"sponsor {sponsor}");
                            }

                            if (ReflectionAccess.ReadProperty<bool>(item, "IsSelected", log))
                            {
                                parts.Add("selected");
                            }

                            return string.Join(", ", parts);
                        },
                        adjust: direction => AdjustStrength(item, direction),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteSelection", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "CanBeChosen", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(item, "OptionHint.HintText", log),
                        item: () => item));
                }

                return rows;
            }

            return RowsToSource(BuildRows);
        }

        /// <summary>
        /// Army management (movie 'ArmyManagement'; opened from the kingdom Armies tab
        /// for both creating and managing an army). Parties in the army first, then the
        /// available ones; Space toggles a party via its own ExecuteAction. Enter
        /// confirms and Escape cancels natively; the game's R resets. Verified v1.4.8.
        /// </summary>
        private static ListSource? CreateArmyManagementSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            int Int(object? target, string property) =>
                ReflectionAccess.ReadProperty<int>(target, property, log);

            void AddPartyRows(List<PanelRow> rows, string listProperty, string header)
            {
                var parties = KingdomItems(viewModel, listProperty, log);
                rows.Add(new PanelRow(text: () => $"{header}: {parties.Count}"));
                foreach (object party in parties)
                {
                    object item = party;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            var parts = new List<string> { Text(item, "NameText") };
                            parts.Add($"{Int(item, "Strength")} men");
                            if (ReflectionAccess.ReadProperty<bool>(item, "IsCostRelevant", log))
                            {
                                parts.Add($"cost {Int(item, "Cost")} influence");
                            }

                            string distance = Text(item, "DistanceText");
                            if (distance.Length > 0)
                            {
                                parts.Add(distance);
                            }

                            if (ReflectionAccess.ReadProperty<bool>(item, "IsMainHero", log))
                            {
                                parts.Add("your party");
                            }
                            else if (ReflectionAccess.ReadProperty<bool>(item, "IsInCart", log))
                            {
                                parts.Add("in the army");
                            }

                            return string.Join(", ", parts);
                        },
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAction", log),
                        disabled: () =>
                        {
                            if (ReflectionAccess.ReadProperty<bool>(item, "IsMainHero", log))
                            {
                                return true; // the leader's own party cannot leave the army
                            }

                            if (ReflectionAccess.ReadProperty<bool>(item, "IsTransferDisabled", log))
                            {
                                return true;
                            }

                            return !ReflectionAccess.ReadProperty<bool>(item, "IsInCart", log)
                                && !ReflectionAccess.ReadProperty<bool>(item, "IsEligible", log);
                        },
                        item: () => item));
                }
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>
                {
                    new PanelRow(text: () =>
                        $"Army strength {Int(viewModel, "TotalStrength")}, "
                        + $"total cost {Int(viewModel, "TotalCost")} influence"),
                };
                AddPartyRows(rows, "PartiesInCart", "In the army");
                AddPartyRows(rows, "PartyList", "Available parties");
                if (ReflectionAccess.ReadProperty<bool>(viewModel, "PlayerHasArmy", log))
                {
                    rows.Add(new PanelRow(
                        text: () => $"{Text(viewModel, "BoostTitleText")}: cohesion {Int(viewModel, "Cohesion")} "
                            + $"to {Int(viewModel, "NewCohesion")}, costs {Int(viewModel, "CohesionBoostCost")} influence",
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, "ExecuteBoostCohesionManual", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanBoostCohesion", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(
                            viewModel, "BoostCohesionHint.HintText", log)));
                    rows.Add(new PanelRow(
                        text: () => Text(viewModel, "DisbandArmyText"),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, "ExecuteDisbandArmy", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanDisbandArmy", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(
                            viewModel, "DisbandArmyHint.HintText", log)));
                }

                return rows;
            }

            return RowsToSource(BuildRows);
        }

        /// <summary>
        /// Trade v2 (user design): both sides in one list — their goods, then your
        /// items. Space transfers one in the row's own direction (buy theirs, sell
        /// yours); Right always moves one TOWARD you, Left always gives one back.
        /// The game's own SellItem/BuyItem redirect across sides by item element
        /// (decompile-verified: a sell invoked on a merchant row sells from the
        /// player's stock, clamped to what is owned) — rows the other side has none
        /// of refuse honestly instead of issuing a doomed transfer.
        /// </summary>
        internal static ListSource? CreateTradeSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            bool SideHas(string listProperty, string description)
            {
                foreach (object candidate in KingdomItems(viewModel, listProperty, log))
                {
                    if (string.Equals(Text(candidate, "ItemDescription"), description, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }

                return false;
            }

            PanelRow ItemRow(object item, bool theirSide)
            {
                string RowText()
                {
                    return theirSide
                        ? $"{Text(item, "ItemDescription")}, cost {Text(item, "ItemCost")}, "
                            + $"stock {Text(item, "ItemCount")}"
                        : $"{Text(item, "ItemDescription")}, price {Text(item, "ItemCost")}, "
                            + $"you have {Text(item, "ItemCount")}";
                }

                string? TransferTowardYou()
                {
                    if (!theirSide && !SideHas("LeftItemListVM", Text(item, "ItemDescription")))
                    {
                        return "They have none to sell.";
                    }

                    ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteBuySingle", log);
                    return RowText();
                }

                string? TransferAway()
                {
                    if (theirSide && !SideHas("RightItemListVM", Text(item, "ItemDescription")))
                    {
                        return "You have none to give back.";
                    }

                    ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteSellSingle", log);
                    return RowText();
                }

                return new PanelRow(
                    text: RowText,
                    adjust: direction => direction > 0 ? TransferTowardYou() : TransferAway(),
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(
                        item, theirSide ? "ExecuteBuySingle" : "ExecuteSellSingle", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsTransferable", log),
                    item: () => item,
                    // U pre-check with HOST context (round 66): the game's own equip
                    // gate refuses non-set items silently (IsItemEquipmentPossible
                    // no-ops), so claiming "Equipped" was a lie. A null result falls
                    // through to the descriptor's equip handling.
                    alternate: theirSide ? null : () =>
                    {
                        if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsCivilianMode", log)
                            && !ReflectionAccess.ReadProperty<bool>(item, "IsCivilianItem", log))
                        {
                            return $"{Text(item, "ItemDescription")} cannot go in the civilian set. "
                                + "Switch the Equipment set row to battle first.";
                        }

                        if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsStealthMode", log)
                            && !ReflectionAccess.ReadProperty<bool>(item, "IsStealthItem", log))
                        {
                            return $"{Text(item, "ItemDescription")} cannot go in the stealth set. "
                                + "Switch the Equipment set row first.";
                        }

                        return null;
                    });
            }

            // The game's filter state is READABLE (ActiveFilterIndex) and filtering
            // marks items with IsFiltered rather than removing them from the lists
            // (decompile-verified ProcessFilter — the field round where changing the
            // category changed nothing audible). CORRECTION (round 60): the inventory
            // has NO keyboard filter keys — Q/E are the game's CHARACTER switch here
            // (GauntletInventoryScreen tick, decompile-verified) — so this row is the
            // only keyboard path to the filters.
            (string Label, string Method)[] filters =
            {
                ("Everything", "ExecuteFilterNone"),
                ("Weapons", "ExecuteFilterWeapons"),
                ("Armors", "ExecuteFilterArmors"),
                ("Shields and ranged", "ExecuteFilterShieldsAndRanged"),
                ("Mounts", "ExecuteFilterMounts"),
                ("Miscellaneous", "ExecuteFilterMisc"),
            };

            int FilterIndex()
            {
                int index = ReflectionAccess.ReadProperty<int>(viewModel, "ActiveFilterIndex", log);
                return index >= 0 && index < filters.Length ? index : 0;
            }

            List<object> VisibleItems(string listProperty)
            {
                var visible = new List<object>();
                foreach (object item in KingdomItems(viewModel, listProperty, log))
                {
                    if (!ReflectionAccess.ReadProperty<bool>(item, "IsFiltered", log))
                    {
                        visible.Add(item);
                    }
                }

                return visible;
            }

            string EquipmentSetName()
            {
                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsCivilianMode", log))
                {
                    return "civilian";
                }

                return ReflectionAccess.ReadProperty<bool>(viewModel, "IsStealthMode", log)
                    ? "stealth"
                    : "battle";
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>
                {
                    new PanelRow(
                        text: () => $"Filter: {filters[FilterIndex()].Label}, {FilterIndex() + 1} of {filters.Length}",
                        adjust: direction =>
                        {
                            int target = ((FilterIndex() + direction) % filters.Length + filters.Length)
                                % filters.Length;
                            ReflectionAccess.InvokeParameterlessMethod(
                                viewModel, filters[target].Method, log);
                            return $"Filter: {filters[FilterIndex()].Label}";
                        }),
                    new PanelRow(
                        text: () => $"Equipment set: {EquipmentSetName()}",
                        adjust: direction =>
                        {
                            // battle -> civilian -> stealth, the game's own three sets
                            // (War Sails; ExecuteSelect*Outfit decompile-verified).
                            string[] order = { "battle", "civilian", "stealth" };
                            int current = Array.IndexOf(order, EquipmentSetName());
                            int target = ((current + direction) % order.Length + order.Length) % order.Length;
                            string method = target switch
                            {
                                1 => "ExecuteSelectCivilianOutfit",
                                2 => "ExecuteSelectStealthOutfit",
                                _ => "ExecuteSelectBattleOutfit",
                            };
                            ReflectionAccess.InvokeParameterlessMethod(viewModel, method, log);
                            return $"Equipment set: {EquipmentSetName()}";
                        }),
                    // Whose equipment the Equipped section and U act on — the game's own
                    // character selector (the sighted top-center dropdown; equipping a
                    // companion means selecting them here first). The game's Q and E
                    // drive the same selector natively, so the switch announcement rides
                    // the CurrentCharacterName change event for both paths — the row's
                    // own adjust stays silent (null) to avoid speaking twice.
                    new PanelRow(
                        text: () => $"Equipping: {Text(viewModel, "CurrentCharacterName")}",
                        adjust: direction =>
                        {
                            if (KingdomItems(viewModel, "CharacterList.ItemList", log).Count <= 1)
                            {
                                return "No one else to equip.";
                            }

                            object? selector = ReflectionAccess.ReadProperty<object>(
                                viewModel, "CharacterList", log);
                            ReflectionAccess.InvokeParameterlessMethod(
                                selector,
                                direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem",
                                log);
                            return null;
                        }),
                };

                var theirs = VisibleItems("LeftItemListVM");
                string owner = Text(viewModel, "LeftInventoryOwnerName");
                rows.Add(new PanelRow(text: () =>
                    $"{(owner.Length > 0 ? owner : "Their goods")}: {theirs.Count} goods"));
                foreach (object item in theirs)
                {
                    rows.Add(ItemRow(item, theirSide: true));
                }

                var yours = VisibleItems("RightItemListVM");
                rows.Add(new PanelRow(text: () => $"Your items: {yours.Count}"));
                foreach (object item in yours)
                {
                    rows.Add(ItemRow(item, theirSide: false));
                }

                rows.Add(new PanelRow(text: () => $"Equipped: {Text(viewModel, "CurrentCharacterName")}"));
                foreach ((string slotProperty, string label) in new[]
                {
                    ("CharacterHelmSlot", "Head"), ("CharacterCloakSlot", "Cape"),
                    ("CharacterTorsoSlot", "Body"), ("CharacterGloveSlot", "Gloves"),
                    ("CharacterBootSlot", "Boots"), ("CharacterWeapon1Slot", "Weapon 1"),
                    ("CharacterWeapon2Slot", "Weapon 2"), ("CharacterWeapon3Slot", "Weapon 3"),
                    ("CharacterWeapon4Slot", "Weapon 4"), ("CharacterBannerSlot", "Banner"),
                    ("CharacterMountSlot", "Mount"), ("CharacterMountArmorSlot", "Mount armor"),
                })
                {
                    string slot = slotProperty;
                    string slotLabel = label;
                    rows.Add(new PanelRow(
                        text: () =>
                        {
                            string item = Text(viewModel, $"{slot}.ItemDescription");
                            return $"{slotLabel}: {(item.Length > 0 ? item : "empty")}";
                        },
                        // U unequips and Period reads stats through the slot's own item VM.
                        item: () =>
                        {
                            object? slotItem = ReflectionAccess.ReadProperty<object>(viewModel, slot, log);
                            return string.IsNullOrEmpty(
                                ReflectionAccess.ReadProperty<string>(slotItem, "ItemDescription", log))
                                ? null
                                : slotItem;
                        }));
                }

                return rows;
            }

            return RowsToSource(BuildRows);
        }

        /// <summary>
        /// Barter (movie 'BarterScreen', scene and map conversations alike — the deal
        /// table behind "I have a proposal..."): both sides' offerable things flatten
        /// into one list by owner and category, the current offer tables last. Space
        /// moves the focused thing in or out of the offer (the game's own transfer);
        /// Left/Right set how many of a stack or how much gold BEFORE offering (the
        /// pending-amount spinner, clamped by the game). Enter proposes, Escape
        /// cancels, R resets — all native (decompile-verified in both barter views).
        /// </summary>
        internal static ListSource? CreateBarterSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            PanelRow BarterRow(object item)
            {
                string RowText()
                {
                    string text = Text(item, "ItemLbl");
                    if (ReflectionAccess.ReadProperty<bool>(item, "IsMultiple", log))
                    {
                        text += $", {Text(item, "CurrentOfferedAmountText")} of "
                            + $"{Text(item, "TotalItemCountText")} to offer";
                    }

                    if (ReflectionAccess.ReadProperty<bool>(item, "IsOffered", log))
                    {
                        text += ", offered";
                    }

                    return text;
                }

                return new PanelRow(
                    text: RowText,
                    adjust: direction =>
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(item, "IsMultiple", log))
                        {
                            return null;
                        }

                        // Bare arrows use the game's own one-step spinner; magnified
                        // steps (Shift hundreds, Ctrl thousands — round 66, the
                        // 10,000-gold slider) write the clamped amount directly.
                        if (direction is 1 or -1)
                        {
                            ReflectionAccess.InvokeParameterlessMethod(
                                item, direction > 0 ? "ExecuteAddOffered" : "ExecuteRemoveOffered", log);
                        }
                        else
                        {
                            int total = ReflectionAccess.ReadProperty<int>(item, "TotalItemCount", log);
                            int current = ReflectionAccess.ReadProperty<int>(item, "CurrentOfferedAmount", log);
                            int target = Math.Max(1, Math.Min(total, current + direction));
                            ReflectionAccess.WriteProperty(item, "CurrentOfferedAmount", target, log);
                        }

                        return $"{Text(item, "CurrentOfferedAmountText")} of "
                            + $"{Text(item, "TotalItemCountText")} to offer";
                    },
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAction", log),
                    // Offering some things forbids others (IsCompatible — e.g. opposed
                    // diplomatic promises); the game marks them untransferable.
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(item, "IsItemTransferrable", log),
                    item: () => item);
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>
                {
                    // ResultBarOtherPercentage is the LIVE meter (recomputed on every
                    // transfer via SendOffer/RefreshResultBar; the Offerer twin is
                    // never written — field round 66's frozen number): how the OTHER
                    // side values what they get against what they give.
                    new PanelRow(text: () => "Offer appeal: "
                        + $"{ReflectionAccess.ReadProperty<int>(viewModel, "ResultBarOtherPercentage", log)} "
                        + "percent, higher pleases them"),
                };

                void AddPool(string label, string listProperty)
                {
                    var items = KingdomItems(viewModel, listProperty, log);
                    if (items.Count == 0)
                    {
                        return;
                    }

                    rows.Add(new PanelRow(text: () => $"{label}:"));
                    foreach (object item in items)
                    {
                        rows.Add(BarterRow(item));
                    }
                }

                (string Category, string LeftList, string RightList)[] pools =
                {
                    ("gold", "LeftGoldList", "RightGoldList"),
                    ("items", "LeftItemList", "RightItemList"),
                    ("prisoners", "LeftPrisonerList", "RightPrisonerList"),
                    ("fiefs", "LeftFiefList", "RightFiefList"),
                    ("other", "LeftOtherList", "RightOtherList"),
                    ("diplomacy", "LeftDiplomaticList", "RightDiplomaticList"),
                };

                string leftName = Text(viewModel, "LeftNameLbl");
                string rightName = Text(viewModel, "RightNameLbl");
                foreach ((string category, string leftList, _) in pools)
                {
                    AddPool($"{leftName}, {category}", leftList);
                }

                foreach ((string category, _, string rightList) in pools)
                {
                    AddPool($"{rightName}, {category}", rightList);
                }

                AddPool($"Offered by {leftName}", "LeftOfferList");
                AddPool($"Offered by {rightName}", "RightOfferList");
                return rows;
            }

            return RowsToSource(BuildRows);
        }

        /// <summary>
        /// The tournament lobby (movie 'Tournament', a layer on the arena mission):
        /// prize, current round, the fighters by team, the bet row, and the game's own
        /// action buttons. While a match runs the game hides this layer — the context
        /// goes unavailable and the normal combat keys take over; it returns when the
        /// round ends. All members verified v1.4.8.
        /// </summary>
        internal static ListSource? CreateTournamentSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();
                if (Text(viewModel, "PrizeItemName").Length > 0)
                {
                    rows.Add(new PanelRow(text: () => $"Prize: {Text(viewModel, "PrizeItemName")}"));
                }

                rows.Add(new PanelRow(text: () =>
                    $"Round {ReflectionAccess.ReadProperty<int>(viewModel, "ActiveRoundIndex", log) + 1} of 4"));

                object? match = ReflectionAccess.ReadProperty<object>(viewModel, "CurrentMatch", log);
                for (int team = 1; team <= 4 && match != null; team++)
                {
                    if (!(ReflectionAccess.ReadProperty<object>(match, $"Team{team}", log) is object teamVm)
                        || !ReflectionAccess.ReadProperty<bool>(teamVm, "IsValid", log))
                    {
                        continue;
                    }

                    bool first = true;
                    foreach (object fighter in KingdomItems(teamVm, "Participants", log))
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(fighter, "IsValid", log))
                        {
                            continue;
                        }

                        string prefix = first ? $"Team {team}: " : string.Empty;
                        first = false;
                        rows.Add(new PanelRow(text: () =>
                        {
                            string line = prefix + Text(fighter, "Name");
                            if (ReflectionAccess.ReadProperty<bool>(fighter, "IsMainHero", log))
                            {
                                line += ", you";
                            }

                            string score = Text(fighter, "Score");
                            if (score.Length > 0)
                            {
                                line += $", score {score}";
                            }

                            return line;
                        }));
                    }
                }

                int maxBet = ReflectionAccess.ReadProperty<int>(viewModel, "MaximumBetValue", log);
                if (maxBet > 0)
                {
                    rows.Add(new PanelRow(
                        text: () => "Bet: "
                            + $"{ReflectionAccess.ReadProperty<int>(viewModel, "WageredDenars", log)} of "
                            + $"{ReflectionAccess.ReadProperty<int>(viewModel, "MaximumBetValue", log)} denars, "
                            + $"odds {Text(viewModel, "BetOddsText")}, possible winnings "
                            + $"{ReflectionAccess.ReadProperty<int>(viewModel, "ExpectedBetDenars", log)}",
                        adjust: direction =>
                        {
                            int max = ReflectionAccess.ReadProperty<int>(viewModel, "MaximumBetValue", log);
                            int current = ReflectionAccess.ReadProperty<int>(viewModel, "WageredDenars", log);
                            int target = Math.Max(0, Math.Min(max, current + direction * 10));
                            ReflectionAccess.WriteProperty(viewModel, "WageredDenars", target, log);
                            return $"{target} denars.";
                        },
                        activate: () =>
                        {
                            if (ReflectionAccess.ReadProperty<int>(viewModel, "WageredDenars", log) > 0)
                            {
                                ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteBet", log);
                            }
                        },
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "IsBetButtonEnabled", log)));
                }

                void ActionRow(string labelProperty, string method, Func<bool>? disabled = null)
                {
                    rows.Add(new PanelRow(
                        text: () => Text(viewModel, labelProperty),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, method, log),
                        disabled: disabled));
                }

                ActionRow("JoinTournamentText", "ExecuteJoinTournament",
                    () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanPlayerJoin", log));
                ActionRow("WatchRoundText", "ExecuteWatchRound",
                    () => ReflectionAccess.ReadProperty<bool>(viewModel, "CanPlayerJoin", log));
                ActionRow("SkipRoundText", "ExecuteSkipRound",
                    () => !ReflectionAccess.ReadProperty<bool>(viewModel, "IsTournamentIncomplete", log));
                rows.Add(new PanelRow(
                    text: () => "Skip until you fight",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(
                        viewModel, "ExecuteSkipAllRounds", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "IsTournamentIncomplete", log)));
                ActionRow("LeaveText", "ExecuteLeave");
                return rows;
            }

            return RowsToSource(BuildRows);
        }

        /// <summary>
        /// The Order of Battle (pre-battle deployment, movie 'OrderOfBattle'): every
        /// formation slot with its troop class, count, captain, and hero troops, class
        /// percentage sub-rows, the pool of heroes to assign, and the two actions.
        /// Space on a hero toggles its selection (the item's own ExecuteSelection);
        /// Space on a formation makes the single selected hero its captain through the
        /// game's ExecuteAcceptCaptain (exactly one selected, decompile-verified — this
        /// is also how a non-general player picks their own formation); U adds the
        /// selected heroes as hero troops, or removes a captain. Left/Right on a
        /// formation cycle its class through the game's selector; on a class sub-row
        /// they move the percentage (the Weight setter runs the game's redistribution).
        /// Begin/auto-deploy are rows because the view's Confirm and AutoDeploy hotkeys
        /// are gamepad-only (AreHotkeysEnabled requires Input.IsGamepadActive).
        /// All members verified v1.4.8.
        /// </summary>
        internal static ListSource? CreateOrderOfBattleSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            string HeroName(object? hero) =>
                ReflectionAccess.ReadPropertyAsText(hero, "Agent.Name", log) ?? "unknown hero";

            int SelectedCount() => ReflectionAccess.ReadProperty<int>(viewModel, "SelectedHeroCount", log);

            string ClassName(object formation)
            {
                string? localized = ReflectionAccess.ReadPropertyAsText(
                    formation, "FormationClassSelector.SelectedItem.Hint.HintText", log);
                if (!string.IsNullOrWhiteSpace(localized))
                {
                    return localized!;
                }

                string? raw = ReflectionAccess.ReadProperty<string>(
                    formation, "FormationClassSelector.SelectedItem.StringItem", log);
                return string.IsNullOrWhiteSpace(raw) ? "no troop type" : SplitCamelCase(raw!);
            }

            string FormationText(object formation)
            {
                string title = Text(formation, "TitleText");
                if (!ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log))
                {
                    return $"Formation {title}: not in use";
                }

                int troops = ReflectionAccess.ReadProperty<int>(formation, "TroopCount", log);
                string captain = ReflectionAccess.ReadProperty<bool>(formation, "HasCaptain", log)
                    ? HeroName(ReflectionAccess.ReadProperty<object>(formation, "Captain", log))
                    : "none";
                string text = $"Formation {title}: {ClassName(formation)}, {troops} troops, captain {captain}";
                int heroTroops = KingdomItems(formation, "HeroTroops", log).Count;
                if (heroTroops > 0)
                {
                    text += heroTroops == 1 ? ", 1 hero troop" : $", {heroTroops} hero troops";
                }

                return text;
            }

            string? FormationAlternate(object formation)
            {
                if (!ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log))
                {
                    return "This formation is not in use.";
                }

                int selected = SelectedCount();
                if (selected >= 1)
                {
                    ReflectionAccess.InvokeParameterlessMethod(formation, "ExecuteAcceptHeroTroops", log);
                    return selected == 1 ? "Added one hero troop." : $"Added {selected} hero troops.";
                }

                if (ReflectionAccess.ReadProperty<bool>(formation, "HasCaptain", log))
                {
                    // Select the captain (the item's own selection; for a general the
                    // game clears others and selects the leader) then return the
                    // selection to the pool — the game's own unassignment path.
                    object? captain = ReflectionAccess.ReadProperty<object>(formation, "Captain", log);
                    string name = HeroName(captain);
                    ReflectionAccess.InvokeParameterlessMethod(captain, "ExecuteSelection", log);
                    ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteAcceptHeroes", log);
                    return $"{name} no longer leads formation {Text(formation, "TitleText")}.";
                }

                return "Select heroes below first: Ctrl plus Space adds them as hero troops, Space makes one the captain.";
            }

            bool General() => ReflectionAccess.ReadProperty<bool>(viewModel, "IsPlayerGeneral", log);

            // Speech-friendly troop count: the game's str_LEFT_over_RIGHT reads "17 / 17".
            string CountPhrase(string count) =>
                System.Text.RegularExpressions.Regex.Replace(count, @"(\d+)\s*/\s*(\d+)", "$1 of $2");

            // Round 70 (user design): every control carries a short live hint saying
            // what it does, computed from the current selection — read on focus, never
            // cached.
            string FormationHint(object formation)
            {
                int selected = SelectedCount();
                if (!General())
                {
                    return selected == 1
                        ? "Space places you in this formation"
                        : "Select yourself below, then Space here places you in this formation";
                }

                if (selected == 1)
                {
                    string hero = HeroName(ReflectionAccess.ReadProperty<object>(viewModel, "LastSelectedHeroItem", log));
                    return $"Space makes {hero} its captain; Ctrl plus Space adds them as a hero troop";
                }

                if (selected > 1)
                {
                    return $"Ctrl plus Space adds the {selected} selected heroes as hero troops";
                }

                return ReflectionAccess.ReadProperty<bool>(formation, "HasCaptain", log)
                    ? "Left and Right pick its troop types. Ctrl plus Space removes its captain"
                    : "Left and Right pick its troop types. Select a hero below, then Space here makes them its captain";
            }

            PanelRow FormationRow(object formation)
            {
                return new PanelRow(
                    text: () =>
                    {
                        string text = FormationText(formation);
                        return ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log)
                            ? $"{text}. {FormationHint(formation)}"
                            : text;
                    },
                    activate: () =>
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log))
                        {
                            return;
                        }

                        // ExecuteAcceptCaptain silently clears the selection unless
                        // exactly one hero is selected — say why beforehand.
                        int selected = SelectedCount();
                        if (selected != 1)
                        {
                            log.Debug($"Captain assignment skipped: {selected} heroes selected.");
                            return;
                        }

                        ReflectionAccess.InvokeParameterlessMethod(formation, "ExecuteAcceptCaptain", log);
                    },
                    adjust: direction =>
                    {
                        if (!ReflectionAccess.ReadProperty<bool>(formation, "IsAdjustable", log))
                        {
                            return ReflectionAccess.ReadPropertyAsText(formation, "CantAdjustHint.HintText", log)
                                ?? "This formation's type cannot be changed.";
                        }

                        object? selector = ReflectionAccess.ReadProperty<object>(
                            formation, "FormationClassSelector", log);
                        ReflectionAccess.InvokeParameterlessMethod(
                            selector, direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem", log);
                        return $"Formation {Text(formation, "TitleText")}: {ClassName(formation)}";
                    },
                    alternate: () => FormationAlternate(formation),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log),
                    item: () => formation);
            }

            // A class-share row mirrors the game's model (OrderOfBattleVM, v1.4.8): a
            // share is adjustable only while ANOTHER formation also holds the same
            // troop type (CanAdjustWeight = matching classes > 1, and only for the
            // general); the lock (its hover hint: "Lock troop percentage from relative
            // changes.") merely shields a share from the rebalancing that follows a
            // change elsewhere. Field round 70: blaming the lock first sent the player
            // unlocking a share that could never move.
            PanelRow ClassRow(object classVm)
            {
                string Name() => SplitCamelCase(ReflectionAccess.ReadProperty<object>(classVm, "Class", log)
                    ?.ToString() ?? "Troops");

                bool Locked() => ReflectionAccess.ReadProperty<bool>(classVm, "IsLocked", log);

                bool Adjustable() => ReflectionAccess.ReadProperty<bool>(classVm, "IsAdjustable", log);

                string State()
                {
                    int weight = ReflectionAccess.ReadProperty<int>(classVm, "Weight", log);
                    string count = Text(classVm, "TroopCountText");
                    string text = $"{Name()}: {weight} percent";
                    if (count.Length > 0)
                    {
                        text += $", {CountPhrase(count)} troops";
                    }

                    if (Locked())
                    {
                        text += ", locked";
                    }

                    return text;
                }

                string Hint()
                {
                    string type = Name().ToLowerInvariant();
                    if (!General())
                    {
                        return "Only the general can change shares";
                    }

                    if (!Adjustable())
                    {
                        return $"All your {type} are here. Give another formation {type} with Left and Right on its row to split them";
                    }

                    return Locked()
                        ? "It keeps its value while other shares move. Space unlocks it"
                        : $"Left and Right move this share of your {type} by five. Space locks it";
                }

                return new PanelRow(
                    text: () => $"{State()}. {Hint()}",
                    adjust: direction =>
                    {
                        string type = Name().ToLowerInvariant();
                        if (!General())
                        {
                            return "Only the general can change shares.";
                        }

                        // The root reason first: unlocking a single-holder share changes nothing.
                        if (!Adjustable())
                        {
                            return $"Only this formation holds {type}, so its share is all of them. "
                                + $"Give another formation {type} with Left and Right on its row, and the shares become adjustable.";
                        }

                        if (Locked())
                        {
                            return "This share is locked. Space unlocks it.";
                        }

                        int weight = ReflectionAccess.ReadProperty<int>(classVm, "Weight", log);
                        int target = Math.Max(0, Math.Min(100, weight + direction * 5));
                        ReflectionAccess.WriteProperty(classVm, "Weight", target, log);
                        return State();
                    },
                    activateForResult: () =>
                    {
                        bool locked = !Locked();
                        ReflectionAccess.WriteProperty(classVm, "IsLocked", locked, log);
                        return locked ? "Locked. It keeps its value while other shares move." : "Unlocked.";
                    },
                    item: () => classVm);
            }

            PanelRow HeroRow(object hero)
            {
                return new PanelRow(
                    text: () =>
                    {
                        string text = HeroName(hero);
                        if (ReflectionAccess.ReadProperty<bool>(hero, "IsMainHero", log))
                        {
                            text += ", you";
                        }

                        bool selected = ReflectionAccess.ReadProperty<bool>(hero, "IsSelected", log);
                        if (selected)
                        {
                            text += ", selected";
                        }

                        // Disabled rows carry the game's reason instead of a hint.
                        if (!ReflectionAccess.ReadProperty<bool>(hero, "IsDisabled", log))
                        {
                            text += selected ? ". Space deselects" : ". Space selects";
                        }

                        return text;
                    },
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(hero, "ExecuteSelection", log),
                    disabled: () => ReflectionAccess.ReadProperty<bool>(hero, "IsDisabled", log),
                    disabledReason: () => "Only the general can assign other heroes.",
                    item: () => hero);
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();
                bool general = ReflectionAccess.ReadProperty<bool>(viewModel, "IsPlayerGeneral", log);
                rows.Add(new PanelRow(text: () => general
                    ? "You command this battle."
                    : "You are not the general: select yourself and choose the formation you will fight in."));
                rows.Add(new PanelRow(
                    text: () =>
                    {
                        int selected = SelectedCount();
                        if (selected == 0)
                        {
                            return "Selected heroes: none";
                        }

                        string last = HeroName(ReflectionAccess.ReadProperty<object>(
                            viewModel, "LastSelectedHeroItem", log));
                        return (selected == 1
                            ? $"Selected heroes: 1, {last}"
                            : $"Selected heroes: {selected}, last {last}") + ". Space clears the selection";
                    },
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(
                        viewModel, "ExecuteClearHeroSelection", log)));

                foreach (string half in new[] { "FormationsFirstHalf", "FormationsSecondHalf" })
                {
                    foreach (object formation in KingdomItems(viewModel, half, log))
                    {
                        rows.Add(FormationRow(formation));
                        if (!ReflectionAccess.ReadProperty<bool>(formation, "HasFormation", log))
                        {
                            continue;
                        }

                        foreach (object classVm in KingdomItems(formation, "Classes", log))
                        {
                            // The second slot of a single-type formation is unset: the
                            // sighted slider is hidden (prefab IsHidden="@IsUnset"), and
                            // the 1.4.8 enum spells the value "Unset" (aliasing
                            // NumberOfAllFormations) — the game's own flag decides.
                            string? className = ReflectionAccess.ReadProperty<object>(classVm, "Class", log)?.ToString();
                            if (ReflectionAccess.ReadProperty<bool>(classVm, "IsUnset", log)
                                || className == null || className == "NumberOfAllFormations" || className == "Unset")
                            {
                                continue;
                            }

                            rows.Add(ClassRow(classVm));
                        }
                    }
                }

                var heroes = KingdomItems(viewModel, "UnassignedHeroes", log);
                rows.Add(new PanelRow(text: () => $"Heroes to assign: {heroes.Count}"));
                foreach (object hero in heroes)
                {
                    if (ReflectionAccess.ReadProperty<bool>(hero, "IsShown", log))
                    {
                        rows.Add(HeroRow(hero));
                    }
                }

                rows.Add(new PanelRow(
                    text: () => $"{Text(viewModel, "AutoDeployText")}. Resets every formation to the game's automatic arrangement",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteAutoDeploy", log)));
                rows.Add(new PanelRow(
                    text: () => $"{Text(viewModel, "BeginMissionText")}. Begins the battle",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteBeginMission", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanStartMission", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(
                        viewModel, "MissingFormationsHint.HintText", log)));
                return rows;
            }

            return RowsToSource(BuildRows);
        }

        /// <summary>
        /// The election popup's descriptor (an auto popup on the kingdom screen — it
        /// opens from the game's decision queue, not from our activation).
        /// </summary>
        private static ScreenDescriptor KingdomDecisionDescriptor()
        {
            return new ScreenDescriptor("Decision")
            {
                AnnounceProperties = new[]
                {
                    "CurrentDecision.TitleText",
                    "CurrentDecision.DescriptionText",
                    "CurrentDecision.TotalInfluenceText",
                },
                ReannounceOnPropertyChange = new[] { "CurrentDecision" },
                CustomListSource = CreateKingdomDecisionSource,
                SuppressEnterActivation = true,
                AnnounceCurrentAfterActivate = true,
                ActivateAnnounceScreenProperties = new[]
                {
                    "CurrentDecision.InfluenceCostText",
                    "CurrentDecision.RelationChangeText",
                },
                DynamicAttachHint = (viewModel, log) =>
                {
                    string hint = "Up and down browse the options. Space votes for the focused option. "
                        + "Left and Right set support strength. Enter confirms when done.";
                    if (!ReflectionAccess.ReadProperty<bool>(viewModel, "CurrentDecision.CanEndDecision", log))
                    {
                        string? reason = ReflectionAccess.ReadPropertyAsText(
                            viewModel, "CurrentDecision.EndDecisionHint.HintText", log);
                        if (reason != null)
                        {
                            hint += $" {reason}";
                        }
                    }

                    return hint;
                },
            };
        }

        /// <summary>
        /// The gift-fief popup (the ruler giving a settlement away): browsing selects
        /// the receiving clan through the game's own selection; the screen's native
        /// Enter gifts, Escape cancels (verified GauntletKingdomScreen).
        /// </summary>
        private static ScreenDescriptor KingdomGiftFiefDescriptor()
        {
            return new ScreenDescriptor("Give settlement")
            {
                AnnounceProperties = new[] { "TitleText" },
                AttachHint = "Up and down browse clans; browsing selects the receiver. "
                    + "Enter gives the settlement, Escape cancels.",
                ListPropertyName = "Clans",
                ItemTextProperty = "Name",
                ItemSelectedProperty = "IsSelected",
                ItemTextExtraParts = new[]
                {
                    ("fiefs", "NumOfFiefs", false),
                    ("members", "NumOfMembers", false),
                    ("influence", "Influence", false),
                },
                ItemFocusMethod = "OnSelect",
                SuppressEnterActivation = true,
            };
        }

        public static void RegisterAll(ScreenDescriptorRegistry registry)
        {
            // GauntletInitialScreen.OnInitialize: LoadMovie("InitialScreen", new InitialMenuVM(...))
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.InitialMenu.InitialMenuVM",
                new ScreenDescriptor("Main menu")
                {
                    ListPropertyName = "MenuOptions",
                    ItemTextProperty = "NameText",
                    ItemDisabledProperty = "IsDisabled",
                    ItemHiddenProperty = "IsHidden",
                    ItemActivateMethod = "ExecuteAction",
                });

            // GauntletFullScreenNoticeView (a GlobalLayer over the main menu): the one-time
            // War Sails / in-game-purchases notice, shown until confirmed once
            // (BannerlordConfig.IAPNoticeConfirmed). Its layer tears down without ReleaseMovie,
            // hence PopContextOnActivate. ExecuteCloseNotice persists the confirmation.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.FullScreenNoticeVM",
                new ScreenDescriptor("Notice")
                {
                    AnnounceProperties = new[] { "NoticeContentText" },
                    AttachHint = "Press Enter to confirm.",
                    ActivateMethod = "ExecuteCloseNotice",
                    PopContextOnActivate = true,
                });

            // First-run display calibration chain at the main menu, shown while
            // engine_config brightness_calibrated < 4: brightness popup, then exposure popup
            // (GauntletInitialScreen.OnCloseBrightness -> OpenExposureControl). Announce-only:
            // the initial screen's own tick already maps Enter->ExecuteConfirm and
            // Escape->ExecuteCancel for these, and both close paths call ReleaseMovie, which
            // pops our context. Accepting persists brightness_calibrated = 4.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.GameOptions.BrightnessOptionVM",
                new ScreenDescriptor("Brightness calibration")
                {
                    AnnounceProperties = new[] { "ExplanationText" },
                    AttachHint = "Press Enter to accept, or Escape to cancel.",
                });
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.GameOptions.ExposureOptionVM",
                new ScreenDescriptor("Exposure adjustment")
                {
                    AnnounceProperties = new[] { "ExplanationText" },
                    AttachHint = "Press Enter to accept, or Escape to cancel.",
                });

            // In-game pause menu (ESC in campaign/mission). Same list shape as the main menu;
            // items have no hidden concept. Title is often empty and skipped automatically.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.EscapeMenu.EscapeMenuVM",
                new ScreenDescriptor("Pause menu")
                {
                    AnnounceProperties = new[] { "Title" },
                    ListPropertyName = "MenuItems",
                    ItemTextProperty = "ActionText",
                    ItemDisabledProperty = "IsDisabled",
                    ItemActivateMethod = "ExecuteAction",
                });

            // Options screen (movie 'Options'). Tabbed host: Tab/Shift+Tab drive the game's
            // own SelectNext/PreviousCategory (availability + wrap handled by the game);
            // grouped categories (Gameplay/Audio/Video/Performance) narrate as adjustable
            // option lists; GameKeys/Gamepad tabs announce as not narrated yet. Enter and
            // Escape stay native — the screen's tick maps them to save-and-close and
            // discard-and-close (verified) — so item activation lives on Space.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.GameOptions.OptionsVM",
                new ScreenDescriptor("Options")
                {
                    AttachHint = "Tab switches categories. Up and down move, left and right adjust, "
                        + "Space presses buttons. Enter saves and closes, Escape discards changes.",
                    AnnounceCurrentAfterActivate = true,
                    TabbedOptions = new TabbedOptionsDescriptor(),
                });

            // Campaign character creation, culture stage (movie 'CharacterCreationCultureStage').
            // The stage view's own tick maps Enter->OnNextStage (gated on CanAdvance) and
            // Escape->OnPreviousStage (verified) — so Enter/Escape stay native and selection
            // lives on Space, consistent with the Options keymap. Selecting announces the
            // culture's description.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationCultureStageVM",
                new ScreenDescriptor("Character creation")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        int index = ReflectionAccess.ReadProperty<int>(viewModel, "CurrentStageIndex", log);
                        int total = ReflectionAccess.ReadProperty<int>(viewModel, "TotalStageCount", log);
                        string position = total > 0 && index >= 0 && index < total
                            ? $"Stage {index + 1} of {total}. "
                            : string.Empty;
                        return position + "Up and down browse, Space selects, Enter continues, Escape goes back.";
                    },
                    ListPropertyName = "Cultures",
                    ItemTextProperty = "NameText",
                    ItemSelectedProperty = "IsSelected",
                    ItemActivateMethod = "ExecuteSelectCulture",
                    ItemDetailProperties = new[] { "DescriptionText" },
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                });

            // Narrative/background stages of character creation — same interaction pattern
            // as the culture stage (verified: SelectionList/ActionText/IsSelected/
            // DescriptionText/ExecuteSelect; the stage views map Enter/Escape natively).
            // ONE ViewModel hosts every story step, swapping Title/Description/SelectionList
            // in place via RefreshMenu — the property-change subscription re-announces each
            // step ("Early Childhood...", "Adolescence...") as it swaps in. Selecting a
            // choice reads its story text and its skill effects.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationNarrativeStageVM",
                new ScreenDescriptor("Character creation")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    AttachHint = "Up and down browse, Space selects, Enter continues, Escape goes back.",
                    ReannounceOnPropertyChange = new[] { "Title", "Description" },
                    ListPropertyName = "SelectionList",
                    ItemTextProperty = "ActionText",
                    ItemSelectedProperty = "IsSelected",
                    ItemActivateMethod = "ExecuteSelect",
                    ItemDetailProperties = new[] { "DescriptionText", "PositiveEffectText", "NegativeEffectText" },
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                });

            // The appearance screen (movie 'FaceGen'): the character-creation stage and
            // the map's V key share this ViewModel through the same BodyGeneratorView,
            // so this one registration serves both. The first list row is the CATEGORY
            // ROW (user design): "Body, 1 of 7" — Left/Right on it switch categories,
            // and Tab/Shift+Tab do the same from anywhere (the game's own tab keys also
            // still work). Enter/Escape stay native (Done/Cancel on the map screen,
            // stage advance/back in character creation — both decompile-verified).
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.FaceGenerator.FaceGenVM",
                new ScreenDescriptor("Appearance")
                {
                    AttachHint = "The first row is the category; Left and Right on it, or Tab, "
                        + "switch categories. Up and down browse, Left and Right adjust values, "
                        + "styles, and colors, Space presses buttons and plays the voice. "
                        + "Enter confirms, Escape cancels.",
                    CustomListSource = CreateFaceGenSource,
                    SuppressEnterActivation = true,
                    TabNextMethod = "SelectNextTab",
                    TabPreviousMethod = "SelectPreviousTab",
                    TabAnnounce = ComposeFaceGenTab,
                });

            // Clan naming stage: the game's text field receives typing natively. ClanName is
            // read live, so pressing Up or Down re-reads the stage including the typed name.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationClanNamingStageVM",
                new ScreenDescriptor("Clan naming")
                {
                    AnnounceProperties = new[] { "Title", "Description", "ClanName" },
                    AttachHint = "Type the clan name. Press Up or Down to hear the current name. "
                        + "Enter continues, Escape goes back.",
                });

            // Review stage: browse everything chosen so far as "label: value" rows; Space
            // reads a row's full description. Name is announced live (randomize button and
            // typing both change it).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.CharacterCreationReviewStageVM",
                new ScreenDescriptor("Review")
                {
                    AnnounceProperties = new[] { "NameTextQuestion", "Name" },
                    AttachHint = "Up and down browse your choices, Space reads details. "
                        + "Enter starts the campaign, Escape goes back.",
                    ListPropertyName = "ReviewList",
                    ItemTextProperty = "Title",
                    ItemTextSecondaryProperty = "Text",
                    ItemActivateAnnounceProperties = new[] { "Description" },
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                });

            // Campaign options stage: carries no narratable list data on the VM itself yet.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterCreation.OptionsStage.CharacterCreationOptionsStageVM",
                new ScreenDescriptor("Campaign options")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    AttachHint = "Not narrated yet; defaults are used. Enter continues, Escape goes back.",
                });

            // NPC conversations (movie 'SPConversation', in missions and on the map).
            // DialogText/CurrentCharacterNameLbl swap in place as the dialog advances —
            // the property-change subscription re-reads each line. Answers are browsable;
            // persuasion-locked answers carry IsEnabled=false. Enter stays native (the
            // game's own continue/select), Space selects a focused answer.
            // Conversations ON THE CAMPAIGN MAP (movie 'MapConversation'): rescued
            // prisoners, emissaries, on-map encounters. The host wraps the very same
            // MissionConversationVM as scene conversations (DialogController), so this
            // mirrors that registration through dotted paths; DialogText changes fire on
            // the inner VM and route via the child subscription. Registering it also
            // gates the map travel keys while the dialog is up.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapConversation.MapConversationVM",
                new ScreenDescriptor("Conversation")
                {
                    AnnounceProperties = new[]
                    {
                        "DialogController.CurrentCharacterNameLbl", "DialogController.DialogText",
                    },
                    ChildViewModelProperties = new[] { "DialogController" },
                    ReannounceOnPropertyChange = new[] { "DialogText" },
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        var answers = ReflectionAccess.ReadProperty<object>(
                                viewModel, "DialogController.AnswerList", log)
                            as System.Collections.IList;
                        return ConversationHint(
                            answers, DescribePersuasion(viewModel, "DialogController.Persuasion", log));
                    },
                    ListPropertyName = "DialogController.AnswerList",
                    ItemTextProperty = "ItemText",
                    ItemEnabledProperty = "IsEnabled",
                    // The sighted hover hint: WHY an option is locked ("You don't have
                    // 200 denars" on bribes, persuasion locks). Verified: the answer row
                    // renders only ItemText plus this hint — gold costs are in the texts.
                    ItemDisabledDetailProperty = "OptionHint.HintText",
                    // Persuasion attempts (round 68): the four chance numbers the sighted
                    // panel shows per argument — PersuasionOptionVM's *ChanceText read
                    // "N%" while an attempt is active and empty otherwise (decompile-
                    // verified), so ordinary answers stay untouched.
                    ItemTextExtraParts = new[]
                    {
                        ("success", "PersuasionItem.SuccessChanceText", false),
                        ("critical success", "PersuasionItem.CritSuccessChanceText", false),
                        ("failure", "PersuasionItem.FailChanceText", false),
                        ("critical failure", "PersuasionItem.CritFailChanceText", false),
                    },
                    ItemActivateMethod = "ExecuteAction",
                    SuppressEnterActivation = true,
                    SuppressBareSpaceActivation = true,
                    DigitItemActivation = true,
                    // Map encounters load the conversation FIRST and the encounter menu
                    // OVER it while the conversation stays the interactive surface —
                    // priority keeps the conversation on top of our stack until it ends.
                    StackPriority = 10,
                });

            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Conversation.MissionConversationVM",
                new ScreenDescriptor("Conversation")
                {
                    AnnounceProperties = new[] { "CurrentCharacterNameLbl", "DialogText" },
                    ReannounceOnPropertyChange = new[] { "DialogText" },
                    // Lines without choices just continue; Space AND Enter are both the
                    // game's continue keys (verified: ConversationHotKeyCategory), so answers
                    // are chosen by number — activating on Space would skip the voiced reply.
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        var answers = ReflectionAccess.ReadProperty<object>(viewModel, "AnswerList", log)
                            as System.Collections.IList;
                        return ConversationHint(answers, DescribePersuasion(viewModel, "Persuasion", log));
                    },
                    ListPropertyName = "AnswerList",
                    ItemTextProperty = "ItemText",
                    ItemEnabledProperty = "IsEnabled",
                    // The sighted hover hint on locked options (see the map conversation
                    // registration above).
                    ItemDisabledDetailProperty = "OptionHint.HintText",
                    // Persuasion attempts (round 68): the four chance numbers the sighted
                    // panel shows per argument — PersuasionOptionVM's *ChanceText read
                    // "N%" while an attempt is active and empty otherwise (decompile-
                    // verified), so ordinary answers stay untouched.
                    ItemTextExtraParts = new[]
                    {
                        ("success", "PersuasionItem.SuccessChanceText", false),
                        ("critical success", "PersuasionItem.CritSuccessChanceText", false),
                        ("failure", "PersuasionItem.FailChanceText", false),
                        ("critical failure", "PersuasionItem.CritFailChanceText", false),
                    },
                    ItemActivateMethod = "ExecuteAction",
                    SuppressEnterActivation = true,
                    SuppressBareSpaceActivation = true,
                    DigitItemActivation = true,
                    // Map encounters load the conversation FIRST and the encounter menu
                    // OVER it while the conversation stays the interactive surface —
                    // priority keeps the conversation on top of our stack until it ends.
                    StackPriority = 10,
                });

            // Barter (movie 'BarterScreen', scene and map conversations alike): the
            // deal table behind "I have a proposal that will benefit us both" — the
            // conversation stays alive underneath showing a literal "Barter line -
            // player should not see this" placeholder (field round 61: that line was
            // ALL a blind player heard). Priority 20 puts the barter above the
            // conversation while it is up; native Enter proposes the deal (gated on
            // the game's own IsOfferDisabled), Escape calls it off, R resets.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Barter.BarterVM",
                new ScreenDescriptor("Barter")
                {
                    AnnounceProperties = new[] { "LeftNameLbl" },
                    AttachHint = "Up and down browse both sides' offerings and the current offer. "
                        + "Space moves the focused thing in or out of the offer. "
                        + "Left and Right choose how many first, "
                        + "Shift steps by hundreds and Ctrl by thousands. "
                        + "Enter proposes the deal, Escape calls it off, R resets.",
                    CustomListSource = CreateBarterSource,
                    StackPriority = 20,
                    SuppressEnterActivation = true,
                    AdjustMagnitudes = true,
                });

            // Inventory / trade (movie 'Inventory'), v2: BOTH sides in one list — their
            // goods first, then your items (selling, the user's ask). Space transfers one
            // in the row's own direction; Right moves one toward you, Left gives one back
            // (per-item undo). Transfers are immediate; the counts on the re-read are the
            // receipt. Category filters remain future work.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Inventory.SPInventoryVM",
                new ScreenDescriptor("Inventory")
                {
                    // The character only; the LEFT side's name moved into the dynamic
                    // hint so the map inventory stops opening with "Inventory. Discard."
                    // (field round 63) while trade and loot still name their side.
                    AnnounceProperties = new[] { "CurrentCharacterName" },
                    // The game's own Q/E switch the equipping character (SwitchTab keys →
                    // CharacterList.ExecuteSelectNext/PreviousItem, decompile-verified) —
                    // they were switching SILENTLY before this. One announcement path
                    // serves them and our Equipping row alike.
                    ReannounceOnPropertyChange = new[] { "CurrentCharacterName" },
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        // Enter and Escape are NOT equivalent (decompile-verified):
                        // Confirm runs ExecuteCompleteTranstactions (keeps purchases),
                        // Exit runs ExecuteResetAndCompleteTranstactions (reverts them).
                        // Loot and stash use the same screen without money changing
                        // hands (IsTrading false) — the verbs adapt; the plain map
                        // inventory's left side is the DISCARD pile, which destroys
                        // what lands there (field round 58).
                        bool trading = ReflectionAccess.ReadProperty<bool>(viewModel, "IsTrading", log);
                        string leftName = ReflectionAccess.ReadProperty<string>(
                            viewModel, "LeftInventoryOwnerName", log) ?? string.Empty;
                        bool discardPile = leftName.IndexOf(
                            "discard", StringComparison.OrdinalIgnoreCase) >= 0;
                        // The place or partner leads the hint; the discard pile is not
                        // worth naming as a location (field round 63) — its warning says
                        // everything.
                        string place = !discardPile && leftName.Length > 0 ? $"{leftName}. " : string.Empty;
                        if (!trading)
                        {
                            string warning = discardPile
                                ? "Careful: their side here is the discard pile; what you leave "
                                    + "on it is destroyed when you confirm. "
                                : string.Empty;
                            return $"{place}Up and down browse. Space takes one from their side or "
                                + $"moves one there from yours. Right takes one, Left gives one back. "
                                + $"{warning}Period reads an item's stats. U equips or unequips "
                                + "on the character in the Equipping row. "
                                + "Enter confirms, Escape cancels.";
                        }

                        int gold = ReflectionAccess.ReadProperty<int>(viewModel, "RightInventoryOwnerGold", log);
                        return $"{place}Your gold: {gold}. Up and down browse their goods and your items. "
                            + "Space buys or sells one. Right takes one, Left gives one back. "
                            + "Period reads an item's stats. U equips or unequips "
                            + "on the character in the Equipping row. "
                            + "Enter completes the trade, Escape cancels it.";
                    },
                    CustomListSource = CreateTradeSource,
                    // Period: the sighted hover tooltip — the game's own stat generator
                    // (armor, damage, speed, reach, requirements) via the boxed
                    // EquipmentElement.
                    ItemInspect = Abstractions.Adapters.ItemStatsAdapter.ReadItemStats,
                    // U: equip from your items, unequip from the equipped slots —
                    // ItemVM.ExecuteEquipItem/ExecuteUnequipItem, the double-click
                    // paths SPInventoryVM wires while the screen is open
                    // (decompile-verified).
                    ItemAlternateAction = (item, log) =>
                    {
                        string side = ReflectionAccess.ReadProperty<object>(item, "InventorySide", log)
                            ?.ToString() ?? string.Empty;
                        string name = ReflectionAccess.ReadPropertyAsText(item, "ItemDescription", log)
                            ?? "item";
                        // The equipped sides are BattleEquipment / CivilianEquipment /
                        // StealthEquipment — there is NO plain "Equipment" value
                        // (decompile-verified GetEquipmentToInventorySide; field round
                        // 61: U on an equipped slot said "buy it first").
                        if (side.EndsWith("Equipment", StringComparison.Ordinal))
                        {
                            ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteUnequipItem", log);
                            return $"Unequipped {name}.";
                        }

                        if (string.Equals(side, "PlayerInventory", StringComparison.Ordinal))
                        {
                            // The game refreshes this flag for the SELECTED character
                            // (skill and gender requirements) and its own equip path
                            // no-ops silently on it — refuse audibly instead.
                            if (!ReflectionAccess.ReadProperty<bool>(item, "CanCharacterUseItem", log))
                            {
                                return "This character cannot use it.";
                            }

                            ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteEquipItem", log);
                            return $"Equipped {name}.";
                        }

                        return "Buy it first, then equip it from your items.";
                    },
                    SuppressEnterActivation = true, // the game's own Confirm completes the trade
                });

            // Recruitment popup (movie 'RecruitmentPopup'): notables each offer volunteer
            // slots — flattened into one browsable list via a custom source ("From <notable>:
            // Imperial Recruit, level 6, cost 50"). Space toggles a troop in and out of the
            // cart (the troop VM's own ExecuteRecruit/ExecuteRemoveFromCart); Enter and
            // Escape are native (the view maps Confirm->ExecuteDone, Exit->ForceQuit —
            // decompile-verified).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitmentVM",
                new ScreenDescriptor("Recruitment")
                {
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        int wealth = ReflectionAccess.ReadProperty<int>(viewModel, "TotalWealth", log);
                        return $"Your gold: {wealth}. Up and down browse volunteers. "
                            + "Space recruits or removes one. Enter confirms, Escape cancels.";
                    },
                    SuppressEnterActivation = true,
                    CustomListSource = CreateRecruitmentSource,
                });

            // Campaign options (escape menu -> Campaign options; movie 'CampaignOptions').
            // The list lives on a nested controller — dotted path. Values are read-only for
            // now (difficulty selectors etc. announce as "Name: value"); adjustment later.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CampaignOptionsVM",
                new ScreenDescriptor("Campaign options")
                {
                    AttachHint = "Up and down browse. Values are read-only for now. Escape closes.",
                    ListPropertyName = "OptionsController.Options",
                    ItemTextProperty = "Name",
                    ItemTextSecondaryProperty = "ValueAsString",
                    ItemDisabledProperty = "IsDisabled",
                    SuppressEnterActivation = true,
                });

            // The quest journal (movie 'QuestsScreen', J on the map): active and old
            // quests with time remaining and tracking state; Right opens a quest's log
            // entries, Left returns. Space toggles tracking on the focused quest;
            // browsing selects it in the game's own detail panel.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Quests.QuestsVM",
                new ScreenDescriptor("Quests")
                {
                    AttachHint = "Up and down browse quests. Right opens a quest's log, Left goes back. "
                        + "Space toggles tracking. Escape closes.",
                    CustomListSource = CreateQuestsSource,
                    AdjustRebuildsList = true,
                    ItemFocusMethod = "ExecuteSelection",
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                });

            // The clan screen (movie 'ClanScreen', L on the map): all four tabs flattened
            // into one list with section labels — Family, Companions, Parties, Caravans,
            // Garrisons, Fiefs, Castles, Workshops, Supporters, Alleys — read live, so the
            // game's own tab keys need no mirroring. Space acts on the focused entry
            // (talk to a member, change a party's leader, send members to a fief, manage
            // a workshop or alley); actions that open the embedded card selection push
            // its context automatically. Enter stays native (Confirm closes the screen —
            // or confirms the popup while it is up), Escape closes too.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.ClanManagement.ClanManagementVM",
                new ScreenDescriptor("Clan")
                {
                    // Name only: CurrentRenownText/CurrentGoldText are bare LABELS
                    // ("Clan Tier", "Current Gold" — the deceased-label lesson); the
                    // numbers read as summary rows at the top of the list instead.
                    AnnounceProperties = new[] { "Name" },
                    AttachHint = "Up and down browse the clan's members, parties, fiefs, and income. "
                        + "Space acts on the focused entry where an action exists: talk to a member, "
                        + "change a party's leader, send members to a fief, manage a workshop. "
                        + "On a party's role rows, Left and Right change who holds the role. "
                        + "Enter or Escape closes.",
                    CustomListSource = CreateClanSource,
                    SuppressEnterActivation = true,
                    // Ctrl+Period on a family member or companion opens their hero
                    // page (ClanLordItemVM's private _hero; other row types read
                    // nothing and refuse honestly).
                    ItemEncyclopediaLinkProperty = "_hero.EncyclopediaLink",
                    ActivationPopupProperty = "CardSelectionPopup",
                    ActivationPopupDescriptor = ClanCardSelection,
                });

            // The encyclopedia (N on the map and in settlement scenes). Every page swap is
            // a real LoadMovie/ReleaseMovie pair on its own ViewModel (decompile-verified:
            // EncyclopediaData), so each page is an ordinary context swap. No native
            // Confirm mapping exists here, so Enter activates links directly. Page
            // history lives in the navigator bar (movie 'EncyclopediaBar'), registered as
            // a silent companion: LEFT goes back a page through its ExecuteBack — the
            // field-found gap where a blind player could enter pages but never leave them.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.EncyclopediaNavigatorVM",
                new ScreenDescriptor("Encyclopedia bar")
                {
                    CompanionName = "EncyclopediaBar",
                });

            // The mission name markers (movie 'NameMarker': the Alt-hold labels over
            // people, doors, workshops and alleys, quest icons included — decompile-
            // verified MissionNameMarkerVM). A silent companion: the quest-marker
            // navigation source reads its targets and quest flags; never navigated.
            // Targets populate on the marker system's first tick regardless of Alt.
            registry.Register(
                "SandBox.ViewModelCollection.Missions.NameMarker.MissionNameMarkerVM",
                new ScreenDescriptor("Name markers")
                {
                    CompanionName = NameMarkerCompanion,
                });

            ScreenDescriptor WithEncyclopediaBack(ScreenDescriptor descriptor)
            {
                descriptor.BackCompanionName = "EncyclopediaBar";
                descriptor.BackMethod = "ExecuteBack";
                descriptor.BackEnabledProperty = "IsBackEnabled";
                descriptor.RightActivatesItem = true; // Right opens like Enter, mirroring Left = back
                return descriptor;
            }

            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.EncyclopediaHomeVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia")
                {
                    // No announce properties: HomeTitleText is literally "Encyclopedia"
                    // and doubled our screen name (field round 63).
                    AttachHint = "Up and down browse categories, Enter or Right opens one. "
                        + "Left goes back a page, Slash searches, Escape closes.",
                    ListPropertyName = "Lists",
                    ItemTextProperty = "Name",
                    ItemActivateMethod = "Execute",
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.List.EncyclopediaListVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia list")
                {
                    AttachHint = "Up and down browse entries, Enter or Right opens one. "
                        + "Left goes back a page, Slash searches, Escape closes.",
                    ListPropertyName = "Items",
                    ItemTextProperty = "Name",
                    // The sort column's value for this entry (relation, age, strength...).
                    ItemTextExtraParts = new[] { (string.Empty, "ComparedValue", false) },
                    // Bookmarked entries sort first in the game's list; say why.
                    ItemFlagSuffixes = new[] { ("IsBookmarked", "bookmarked") },
                    ItemActivateMethod = "Execute",
                }));

            // Encyclopedia detail pages: the article text reads on arrival and on Up past
            // the top; Up and Down browse the page as a list — the Forward control first
            // (the user's design: bar buttons live on top of the article, the foundation
            // for page links), then the page's own linked entities and info rows with
            // section labels. Enter or Right opens the focused entity's page.
            const string PageHint = "Up and down browse this page, Enter or Right opens an entry, "
                + "Left goes back, Slash searches, Home reads the article text. Escape closes.";
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaConceptPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia article")
                {
                    AnnounceProperties = new[] { "TitleText", "DescriptionText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaHeroPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, hero")
                {
                    // InfoHiddenReasonText carries "you haven't met this hero" (verified:
                    // IsHeroInformationHidden) and reads empty otherwise. DeceasedText is a
                    // PERMANENT label ("Deceased") whose visibility is the separate IsDead
                    // bool — hence the gate (field round 32: every hero sounded dead). For
                    // unmet heroes the game masks stat values with "???" (spoken "unknown").
                    AnnounceProperties = new[]
                    {
                        "NameText", "InfoHiddenReasonText", "IsDead?DeceasedText", "InformationText", "LastSeenText",
                    },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) => CreateEncyclopediaPageSource(vm, log, EncyclopediaHeroSections),
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaClanPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, clan")
                {
                    AnnounceProperties = new[] { "NameText", "DescriptorText", "InformationText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) => CreateEncyclopediaPageSource(vm, log, EncyclopediaClanSections),
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaFactionPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, kingdom")
                {
                    AnnounceProperties = new[] { "NameText", "DescriptorText", "InformationText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) => CreateEncyclopediaPageSource(vm, log, EncyclopediaKingdomSections),
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaSettlementPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, settlement")
                {
                    AnnounceProperties = new[] { "NameText", "CultureText", "OwnerText", "InformationText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) =>
                        CreateEncyclopediaPageSource(vm, log, EncyclopediaSettlementSections),
                }));
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages.EncyclopediaUnitPageVM",
                WithEncyclopediaBack(new ScreenDescriptor("Encyclopedia, troop")
                {
                    AnnounceProperties = new[] { "NameText", "DescriptionText" },
                    AttachHint = PageHint,
                    CompanionListEntries = EncyclopediaForwardEntry,
                    CustomListSource = (vm, log) =>
                        CreateEncyclopediaPageSource(vm, log, EncyclopediaUnitSections),
                }));

            // The character sheet (movie 'CharacterDeveloper', C on the map): hero
            // selector row + points + Attributes/Skills/Character/Traits sections;
            // Right drills into a skill (description, learning rate, effects, perks),
            // Space spends points and opens perk choices. Native keys (decompile-
            // verified): Enter = Done (commits pending points), R = Reset, Escape =
            // cancel, Q/E = the game's own hero switching (re-announced via the
            // CurrentCharacter change event).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper.CharacterDeveloperVM",
                new ScreenDescriptor("Character sheet")
                {
                    AnnounceProperties = new[] { "CurrentCharacterNameText" },
                    ReannounceOnPropertyChange = new[] { "CurrentCharacter" },
                    AttachHint = "Up and down browse. Space spends a point on the focused skill or "
                        + "attribute, and picks a perk that is ready to choose. Right opens a "
                        + "skill's details and perks, Left goes back. Left and Right on the hero "
                        + "row switch heroes; Q and E do too. Enter saves and closes, R resets "
                        + "pending points, Escape cancels.",
                    CustomListSource = CreateCharacterSheetSource,
                    AdjustRebuildsList = true,
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    ActivationPopupProperty = "CurrentCharacter.PerkSelection",
                    ActivationPopupVisibleProperty = "IsActive",
                    ActivationPopupDescriptor = CharacterPerkSelection,
                });

            // The save/load screen (movie 'SaveLoadScreen'; main menu Saved Games, and
            // in-game Save/Save As/Load). Campaigns drill open with Right (the tree
            // design's pilot); browsing a save selects it in the game, so the native
            // Enter (load, or overwrite when saving) and Delete keys act on it — both
            // flows confirm through already-narrated inquiries.
            registry.Register(
                "SandBox.ViewModelCollection.SaveLoad.SaveLoadVM",
                new ScreenDescriptor("Saved games")
                {
                    AnnounceProperties = new[] { "TitleText" },
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        bool saving = ReflectionAccess.ReadProperty<bool>(viewModel, "IsSaving", log);
                        string enterAction = saving
                            ? "Enter overwrites the selected save"
                            : "Enter loads the selected save";
                        return "Right arrow opens a campaign's saves. "
                            + $"{enterAction}. Delete removes it. Escape closes.";
                    },
                    CustomListSource = CreateSaveLoadSource,
                    AdjustRebuildsList = true,
                    ItemFocusMethod = "ExecuteSelection",
                    SuppressEnterActivation = true, // the game's own Confirm acts on the selection
                });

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
                            var targets = KingdomItems(item, "Upgrades", log);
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
                        var targets = KingdomItems(item, "Upgrades", log);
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
                });

            // Pre-battle deployment / Order of Battle (movie 'OrderOfBattle', appears
            // once the party has 20+ troops), the full pass (round 67): formations with
            // class, count, captain and hero troops; class percentage sub-rows; the
            // hero pool; auto-deploy and begin as the last rows. CORRECTION to round 58:
            // the view's Confirm/AutoDeploy hotkeys only fire with a gamepad
            // (AreHotkeysEnabled requires Input.IsGamepadActive, decompile-verified),
            // so Enter is OURS here — it activates the focused row, and End then Enter
            // begins the battle. Escape is the game's: it clears the hero selection.
            registry.Register(
                "SandBox.ViewModelCollection.SPOrderOfBattleVM",
                new ScreenDescriptor("Battle deployment")
                {
                    AttachHint = "Up and down browse formations and heroes; each row says what its keys do. "
                        + "Space on a hero selects it; Space on a formation makes the selected hero "
                        + "its captain. Ctrl plus Space adds selected heroes as hero troops, or removes a captain. "
                        + "Left and Right change a formation's troop type, or a type's percentage. "
                        + "Period reads details. End then Enter begins the battle.",
                    CustomListSource = CreateOrderOfBattleSource,
                    AnnounceCurrentAfterActivate = true,
                    // U is the campaign fleet key inside missions (round 70): the game
                    // answers every press with its refusal, so this screen leaves it alone.
                    SuppressBareAlternateAction = true,
                    // Period: the sighted hover — a hero's captaincy skills, a formation's
                    // composition (BasicTooltipViewModel delegates); a share row's only
                    // hover text is the lock button's hint.
                    ItemInspect = (item, log) =>
                    {
                        if (item.GetType().Name == "OrderOfBattleFormationClassVM")
                        {
                            return ReflectionAccess.ReadPropertyAsText(item, "LockWeightHint.HintText", log);
                        }

                        object? tooltip = ReflectionAccess.ReadProperty<object>(item, "Tooltip", log);
                        return TooltipReader.ReadBasicTooltip(tooltip, log);
                    },
                    ItemEncyclopediaLink = (item, log) =>
                        item.GetType().Name == "OrderOfBattleHeroItemVM"
                            ? ReflectionAccess.ReadProperty<string>(item, "Agent.Character.EncyclopediaLink", log)
                            : null,
                });

            // Tavern board games (movie 'BoardGame', SandBox.ViewModelCollection.BoardGame
            // .BoardGameVM — the game hosts' Tablut, Seega, Puluc, Konane, MuTorere and
            // BaghChal; the "In and Out" quest's match included). The VM carries only the
            // turn, dice and rules; the board itself is read live from the mission's
            // MissionBoardGameLogic, and a move commits through the game's own
            // SelectedUnit + MovePawnToTile sequence — exactly what the mouse handler
            // and the AI run (decompile-verified). The turn text re-announces on every
            // switch with the board changes since the last announcement (the opponent's
            // move made audible); Escape is the game's forfeit, with its confirm inquiry.
            registry.Register(
                "SandBox.ViewModelCollection.BoardGame.BoardGameVM",
                new ScreenDescriptor("Board game")
                {
                    AnnounceProperties = new[] { "TurnOwnerText" },
                    AnnounceBody = BoardGameNarration.AnnounceBody,
                    ReannounceOnPropertyChange = new[] { "TurnOwnerText", "DiceResult" },
                    AttachHint = BoardGameNarration.Hint,
                    CustomListSource = BoardGameNarration.CreateSource,
                    AdjustRebuildsList = true,
                    ItemInspect = BoardGameNarration.Inspect,
                });

            // The battle scoreboard (movie 'SPScoreboard'): loads at battle start, shows
            // on Tab hold and at battle end. Overlay — announces the live snapshot when
            // shown and the result with both sides' numbers when the battle is over
            // (also on Ctrl+O review while visible).
            registry.Register(
                "SandBox.ViewModelCollection.SPScoreboardVM",
                new ScreenDescriptor("Scoreboard")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[] { "IsOver", "ShowScoreboard", "BattleResult" },
                    OverlayComposer = ComposeScoreboard,
                });

            // The battle order UI (movies 'OrderBar'/'OrderRadial', both binding
            // MissionOrderVM): an overlay — battles must keep WASD and the game's own
            // F-keys untouched. The attach announcement lists the order sets with their
            // keys; set openings and order executions narrate via the order system's
            // static events (subscribed in AccessMissionBehavior).
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Order.MissionOrderVM",
                new ScreenDescriptor("Orders")
                {
                    IsOverlay = true,
                    OverlayComposer = ComposeOrderSets,
                });

            // The settlement menu's people panel (movie 'SettlementOverlay'): the
            // notables and parties at this location — the tutorial's "click the
            // headman's portrait" surface, and the only talk path while scene entry is
            // locked. Auxiliary: the menu keeps the arrows; Tab switches focus to the
            // panel; Space talks to the focused person.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.SettlementMenuOverlayVM",
                new ScreenDescriptor("Settlement panel")
                {
                    IsAuxiliary = true,
                    AttachHint = "Browse the settlement's numbers, issues, and people. "
                        + "Right reads a number's breakdown. Space talks to the focused person. "
                        + "Slash returns to the menu.",
                    CustomListSource = CreateSettlementPeopleSource,
                });

            // The encounter side panel (movie 'EncounterOverlay', field-found): who is
            // fighting whom when parties meet — attackers and defenders as browsable
            // rows. Auxiliary like the settlement panel: Slash reaches it.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.EncounterMenuOverlayVM",
                new ScreenDescriptor("Encounter panel")
                {
                    IsAuxiliary = true,
                    AttachHint = "Browse the sides of this encounter. Slash returns to the menu.",
                    CustomListSource = (viewModel, log) =>
                    {
                        List<PanelRow> BuildRows()
                        {
                            var rows = new List<PanelRow>();
                            foreach ((string listProperty, string header) in new[]
                            {
                                ("AttackerPartyList", "Attackers"), ("DefenderPartyList", "Defenders"),
                            })
                            {
                                var parties = KingdomItems(viewModel, listProperty, log);
                                rows.Add(new PanelRow(text: () => $"{header}: {parties.Count}"));
                                foreach (object party in parties)
                                {
                                    object item = party;
                                    rows.Add(new PanelRow(text: () =>
                                    {
                                        string name = ReflectionAccess.ReadProperty<string>(
                                            item, "NameText", log) ?? "Party";
                                        string? detail = ReflectionAccess.ReadProperty<string>(
                                            item, "DescriptionText", log);
                                        return string.IsNullOrWhiteSpace(detail)
                                            ? name
                                            : $"{name}, {detail}";
                                    }));
                                }
                            }

                            return rows;
                        }

                        return RowsToSource(BuildRows);
                    },
                });

            // Settlement/encounter text menus (movie 'GameMenu') — the campaign's main
            // interaction surface (villages, towns, encounters, waiting). One VM swaps
            // TitleText/ContextText/ItemList in place as menus change; the display text
            // property on items is literally named "Item" (verified). Enter stays native,
            // Space activates the focused option.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.GameMenuVM",
                new ScreenDescriptor("Menu")
                {
                    AnnounceProperties = new[] { "TitleText", "ContextText" },
                    ReannounceOnPropertyChange = new[] { "ContextText" },
                    AttachHint = "Up and down browse options, Space selects. "
                        + "Slash opens the settlement panel. Tab leaves the settlement.",
                    // Tab is the game's universal Leave key on menu screens (Generic game
                    // key 4 — field round: our Tab focus-cycle double-acted and the town
                    // closed). The game keeps Tab; the panel lives on Slash.
                    SuppressTabFocusCycle = true,
                    ListPropertyName = "ItemList",
                    ItemTextProperty = "Item",
                    ItemEnabledProperty = "IsEnabled",
                    // The game refreshes ItemHint.HintText with the live tooltip — the
                    // WHY behind a disabled option ("You are not strong enough to
                    // attack..."), which a blind player cannot hover for.
                    ItemDisabledDetailProperty = "ItemHint.HintText",
                    ItemActivateMethod = "ExecuteAction",
                    SuppressEnterActivation = true,
                });

            // Training field objectives (StoryMode tutorial): overlay — each new instruction
            // announces itself as CurrentObjectiveExplanationText swaps.
            registry.Register(
                "StoryMode.ViewModelCollection.Missions.TrainingFieldObjectivesVM",
                new ScreenDescriptor("Objective")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[] { "CurrentObjectiveExplanationText" },
                    // Attach: the panel's static context (the hold-Tab-to-leave instruction)
                    // plus the first objective. Changes: just the new objective.
                    OverlayAttachComposer = (viewModel, log) =>
                    {
                        string? leave = ReflectionAccess.ReadProperty<string>(viewModel, "LeaveAnyTimeText", log);
                        string? objective = ReflectionAccess.ReadProperty<string>(
                            viewModel, "CurrentObjectiveExplanationText", log);
                        var parts = new System.Collections.Generic.List<string> { "Training field" };
                        if (!string.IsNullOrEmpty(leave))
                        {
                            parts.Add(leave!);
                        }

                        if (!string.IsNullOrEmpty(objective))
                        {
                            parts.Add($"Objective. {objective}");
                        }

                        return parts.Count > 1 ? string.Join(". ", parts) : null;
                    },
                    OverlayComposer = (viewModel, log) =>
                    {
                        string? text = ReflectionAccess.ReadProperty<string>(
                            viewModel, "CurrentObjectiveExplanationText", log);
                        return string.IsNullOrEmpty(text) ? null : $"Objective. {text}";
                    },
                });

            // Tutorial hint panels (SandBox): a host VM with nine positional TutorialItemVM
            // slots; the active hint announces when a slot or visibility changes. Hints are
            // read verbatim (including mouse-phrased ones) so the player knows what the game
            // expects; keyboard translations get documented as discovered.
            registry.Register(
                "SandBox.ViewModelCollection.Tutorial.TutorialVM",
                new ScreenDescriptor("Hint")
                {
                    IsOverlay = true,
                    // The nine slot items are created once and mutated in place, so their own
                    // change events are subscribed too (routed as the host's).
                    ChildViewModelProperties = TutorialSlotProperties,
                    ReannounceOnPropertyChange = new[]
                    {
                        "IsVisible", "CenterItem", "LeftItem", "RightItem", "TopItem", "BottomItem",
                        "LeftBottomItem", "LeftTopItem", "RightBottomItem", "RightTopItem",
                        "IsEnabled", "TitleText", "DescriptionText", "StepCountText",
                    },
                    OverlayComposer = ComposeTutorialHint,
                });

            // Full-screen story notifications ("You found the artifact... Click to
            // continue"): the host loads once at boot and swaps content in place;
            // IsShown gates visibility, and the game wants a mouse click to proceed —
            // the modal-overlay mechanic routes Enter to the VM's own affirmative
            // process instead. Movie 'SceneNotification'.
            registry.Register(
                "TaleWorlds.Core.ViewModelCollection.Information.SceneNotificationVM",
                new ScreenDescriptor("Notice")
                {
                    IsOverlay = true,
                    ReannounceOnPropertyChange = new[] { "IsShown", "TitleText", "IsReady" },
                    OverlayModalProperty = "IsShown",
                    // ExecuteClose is the method that actually closes (decompile: it calls
                    // _closeNotification; ExecuteAffirmativeProcess only fires the positive
                    // callback and leaves the screen up — field-proven by three Enter
                    // presses doing nothing visible).
                    OverlayActivateMethod = "ExecuteClose",
                    OverlayComposer = ComposeSceneNotification,
                });

            // Random map incidents (movie 'MapIncident', one LoadMovie per event): the
            // traveling-event popups — a sick traveler, spoiling food, strange dreams —
            // with a choice list that MUST be answered (no cancel path; the view locks
            // campaign time and blocks the escape menu while up, decompile-verified in
            // GauntletMapIncidentView). Field round 59: one sat invisible over the map
            // (the game got stuck after 100 gold were paid). Options carry their effects in
            // Hint; Space selects (ExecuteSelect), and the view's own tick maps Enter to
            // ExecuteConfirm once a choice is selected, so Enter stays native. Outcome
            // texts arrive through the already-narrated banner and message channels.
            registry.Register(
                "SandBox.ViewModelCollection.Map.Incidents.MapIncidentVM",
                new ScreenDescriptor("Event")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    AttachHint = "Up and down browse the choices. "
                        + "Space chooses one, then Enter confirms.",
                    ListPropertyName = "Options",
                    ItemTextProperty = "Description",
                    // The option's effects ("Lose 100 denars...") — the sighted hover.
                    ItemTextExtraParts = new[] { (string.Empty, "Hint", false) },
                    ItemSelectedProperty = "IsSelected",
                    ItemActivateMethod = "ExecuteSelect",
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                    // An incident's layer takes real input focus and must be answered;
                    // the settlement menu that opens on arrival must not out-stack it
                    // (field round 66: the user had to close the menu to reach the
                    // event). Above conversations (10) and barter (20).
                    StackPriority = 30,
                });

            // Multi-selection dialogs ("Save and Exit / Exit to Main Menu" and friends):
            // registered at the derived type, so it wins over the PopUpBaseVM base
            // registration. Elements toggle via the IsSelected setter (no execute method —
            // the setter fires the game's own selection callback); Enter confirms natively.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.MultiSelectionQueryPopUpVM",
                new ScreenDescriptor("Dialog")
                {
                    AnnounceProperties = new[] { "TitleText", "PopUpLabel" },
                    AttachHint = "Up and down browse choices, Space toggles selection, "
                        + "Enter confirms, Escape cancels.",
                    ListPropertyName = "InquiryElements",
                    ItemTextProperty = "Text",
                    ItemSelectedProperty = "IsSelected",
                    ItemEnabledProperty = "IsEnabled",
                    ItemHiddenProperty = "IsFilteredOut",
                    ItemActivateToggleProperty = "IsSelected",
                    AnnounceCurrentAfterActivate = true,
                    SuppressEnterActivation = true,
                });

            // Text-input inquiries (family name after the hideout, save names): registered
            // at the derived type, so it wins over the PopUpBaseVM base registration.
            // The game's field receives typing natively and rewrites InputText per
            // keystroke (verified: the setter fires the string-typed change event and
            // runs the validator) — the echo mechanics speak each keystroke, deletions,
            // and the validator's reason when the name is not allowed. Enter/Escape stay
            // native (the query manager maps Confirm/Exit; Confirm only while the input
            // is valid). Obfuscated fields are never echoed.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.TextQueryPopUpVM",
                new ScreenDescriptor("Dialog")
                {
                    AnnounceProperties = new[] { "TitleText", "PopUpLabel", "InputText" },
                    TextEchoProperty = "InputText",
                    TextEchoObfuscatedProperty = "IsInputObfuscated",
                    TextEchoValidationProperty = "DoneButtonDisabledReasonHint.HintText",
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        const string typing = "Type to edit; typing is echoed. Up arrow re-reads the text.";
                        string? buttons = BuildPopUpButtonsHint(viewModel, log);
                        return buttons == null ? typing : $"{typing} {buttons}";
                    },
                });

            // The banner editor (movie 'BannerEditor'): pushed after naming the clan in
            // the tutorial's post-hideout flow, and openable from clan management later.
            // Announce-only: the view maps Confirm->ExecuteDone and Exit->ExecuteCancel
            // (decompile-verified), so Enter accepts the default banner and moves on.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.BannerEditorVM",
                new ScreenDescriptor("Banner editor")
                {
                    AnnounceProperties = new[] { "Title", "Description" },
                    AttachHint = "Visual banner design, not narrated yet. "
                        + "Press Enter to accept the banner and continue, Escape to cancel.",
                });

            // The quick-information banner queue (movie 'GameNotificationUI', reloaded
            // per game state): "you have met X", quest outcomes, towns falling to
            // factions — transient center-screen news that field rounds proved carries
            // real information. An overlay: CurrentNotification swaps fire the typed
            // change events (decompile-verified), each banner speaks once at Normal
            // priority (the dedup window absorbs the multi-event storm per swap), and
            // navigation is never disturbed.
            registry.Register(
                "TaleWorlds.Core.ViewModelCollection.Information.GameNotificationVM",
                new ScreenDescriptor("News")
                {
                    IsOverlay = true,
                    OverlayComposer = ComposeGameNotification,
                    ReannounceOnPropertyChange = new[]
                    {
                        "CurrentNotification", "GotNotification", "NotificationId",
                    },
                });

            // Standard inquiry dialogs (InformationManager.ShowInquiry et al.), movie
            // 'SingleQueryPopup' and friends via GauntletQueryManager. Registered at the BASE
            // type so Single/Text/MultiSelection queries all resolve through the base-type
            // walk. Announce-only: the query manager's own tick maps Confirm->OK and
            // Exit->Cancel on its focused layer, and CloseQuery calls ReleaseMovie (verified),
            // which pops our context.
            registry.Register(
                "TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries.PopUpBaseVM",
                new ScreenDescriptor("Dialog")
                {
                    AnnounceProperties = new[] { "TitleText", "PopUpLabel" },
                    DynamicAttachHint = BuildPopUpButtonsHint,
                });

            // The kingdom screen (movie 'KingdomManagement', K on the map). Native keys
            // (GauntletKingdomScreen, verified v1.4.8): Enter AND Escape both close the
            // screen, the game's own Q/E switch tabs, and while the election popup is
            // active Enter finalizes the decision instead. Row one is the category row
            // (Left/Right or Tab switch the five categories); data rows drive the game's
            // real selection via OnSelect so each tab's action rows — support/expel,
            // annex, propose policy, create/manage/disband army, declare war/peace —
            // act on the focused entry with the game's own gates and hover reasons.
            // The election and gift-fief popups are embedded (never LoadMovie'd) and
            // open on the game's schedule -> auto popups. Their change events fire on
            // the child VMs, hence the child subscriptions.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.KingdomManagementVM",
                new ScreenDescriptor("Kingdom")
                {
                    AnnounceProperties = new[] { "Name" },
                    AttachHint = "The top row switches tabs with Left and Right; Tab works anywhere. "
                        + "Up and down browse; browsing selects. Space acts on the focused row. "
                        + "Enter or Escape closes the screen.",
                    CustomListSource = CreateKingdomSource,
                    ItemFocusMethod = "OnSelect",
                    SuppressEnterActivation = true,
                    AnnounceCurrentAfterActivate = true,
                    TabNextMethod = "SelectNextCategory",
                    TabPreviousMethod = "SelectPreviousCategory",
                    TabAnnounce = ComposeKingdomTab,
                    ChildViewModelProperties = new[] { "Decision", "GiftFief" },
                    AutoPopups = new[]
                    {
                        ("Decision", "IsActive", KingdomDecisionDescriptor()),
                        ("GiftFief", "IsOpen", KingdomGiftFiefDescriptor()),
                    },
                });

            // The arena's tournament leaderboard (movie 'GameMenuTournamentLeaderboard',
            // opened from the town arena menu): champions with their rank and victory
            // counts. The view maps both Confirm and Exit to close (decompile-verified),
            // so Enter or Escape leaves it.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TournamentLeaderboard.TournamentLeaderboardVM",
                new ScreenDescriptor("Leaderboard")
                {
                    AnnounceProperties = new[] { "TitleText" },
                    AttachHint = "Up and down browse champions. Enter or Escape closes.",
                    ListPropertyName = "Entries",
                    ItemTextProperty = "Name",
                    ItemTextExtraParts = new[]
                    {
                        ("rank", "RankText", false),
                        ("victories", "Victories", false),
                    },
                    // Ctrl+Period opens the champion's hero page (the entry VM's
                    // private _heroObj carries the hero — decompile-verified v1.4.8).
                    ItemEncyclopediaLinkProperty = "_heroObj.EncyclopediaLink",
                    SuppressEnterActivation = true,
                });

            // The tournament lobby (movie 'Tournament', a layer on the arena mission;
            // field round 61: joining a tournament led to a silent screen of betting
            // and fighters). Prize, round, fighters by team, the bet row (Left/Right
            // set the wager, Space places it — the game's own ExecuteBet; the sighted
            // bet window is skipped, its Confirm mapping never engages), and the
            // game's own action buttons. While a match runs the game hides this layer:
            // the context goes unavailable, combat keys take over, and the lobby
            // returns when the round ends (ActiveRoundIndex re-announces it).
            registry.Register(
                "SandBox.ViewModelCollection.Tournament.TournamentVM",
                new ScreenDescriptor("Tournament")
                {
                    AnnounceProperties = new[] { "TournamentTitle", "IsOver?WinnerIntro" },
                    ReannounceOnPropertyChange = new[] { "ActiveRoundIndex", "IsOver" },
                    AttachHint = "Up and down browse the prize, fighters, bet, and actions. "
                        + "Space activates a row. Left and Right adjust the bet. "
                        + "Fights use the normal combat keys.",
                    CustomListSource = CreateTournamentSource,
                    AnnounceCurrentAfterActivate = true,
                });

            // Army management (movie 'ArmyManagement'): its own layer over the kingdom
            // screen, serving both army creation and managing the player's army. Native
            // Enter confirms (costs the influence), Escape cancels, R resets. The layer
            // tears down via ScreenBase.RemoveLayer -> HandleFinalize (verified), so the
            // liveness probe purges our context on the next keypress after it closes.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.ArmyManagement.ArmyManagementVM",
                new ScreenDescriptor("Army management")
                {
                    AnnounceProperties = new[] { "TitleText" },
                    AttachHint = "Up and down browse parties. Space adds or removes the focused party. "
                        + "Enter confirms the army, Escape cancels.",
                    CustomListSource = CreateArmyManagementSource,
                    SuppressEnterActivation = true,
                    AnnounceCurrentAfterActivate = true,
                });
        }
    }
}
