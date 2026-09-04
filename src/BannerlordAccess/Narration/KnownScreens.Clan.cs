using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The clan screen: identity and finance rows, tab headers, member details, party roles, actions, and its card popup.
    /// </summary>
    public static partial class KnownScreens
    {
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

                var candidates = ReflectionAccess.ReadList(role, "Members", log);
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
                                    foreach (object role in ReflectionAccess.ReadList(item, "Roles", log))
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
                            skillParts.Add($"{Services.CamelCase.Split(id!)} {level}");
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
                            traitParts.Add($"{Services.CamelCase.Split(id!)} {value}");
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

        /// <summary>The clan screen: identity and finance rows, tab headers, member details, party roles, actions, and its card popup.</summary>
        private static void RegisterClan(ScreenDescriptorRegistry registry)
        {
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
        }
    }
}
