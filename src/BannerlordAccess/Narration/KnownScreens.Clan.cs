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
        /// SelectMethod: v1.5.7's clan actions act on the tab's CURRENT selection, not on
        /// the row whose button was pressed (ClanMembersVM.OnTalkWithMember reads
        /// CurrentSelectedMember; the parties tab's leader and role popups read
        /// CurrentSelectedParty; Send Members reads CurrentSelectedFief — decompile-
        /// verified), so Space first selects the row the way the sighted click on it does.
        /// Workshops and alleys act on themselves and need no selection.
        /// </summary>
        private static readonly
            (string Label, string ListPath, string HeaderPath, string[] ExtraProps,
             string? ActivateMethod, string? VisibleGate, string? EnabledGate, string? SelectMethod)[] ClanSections =
        {
            ("Family", "ClanMembers.Family", "ClanMembers.FamilyText",
                new[] { "LocationText", "CurrentActionText", "RelationToMainHeroText", "GovernorOfText" },
                "ExecuteTalk", "IsTalkVisible", "IsTalkEnabled", "OnCharacterSelect"),
            ("Companions", "ClanMembers.Companions", "ClanMembers.CompanionsText",
                new[] { "LocationText", "CurrentActionText", "RelationToMainHeroText", "GovernorOfText" },
                "ExecuteTalk", "IsTalkVisible", "IsTalkEnabled", "OnCharacterSelect"),
            ("Parties", "ClanParties.Parties", "ClanParties.PartiesText",
                new[] { "PartySizeText", "PartyLocationText", "InArmyText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled", "OnPartySelection"),
            ("Caravans", "ClanParties.Caravans", "ClanParties.CaravansText",
                new[] { "PartySizeText", "PartyLocationText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled", "OnPartySelection"),
            ("Garrisons", "ClanParties.Garrisons", "ClanParties.GarrisonsText",
                new[] { "PartySizeText", "PartyLocationText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled", "OnPartySelection"),
            ("Fiefs", "ClanFiefs.Settlements", "ClanFiefs.TownsText", new string[0],
                "ExecuteSendMembers", null, "IsSendMembersEnabled", "OnSettlementSelection"),
            ("Castles", "ClanFiefs.Castles", "ClanFiefs.CastlesText", new string[0],
                "ExecuteSendMembers", null, "IsSendMembersEnabled", "OnSettlementSelection"),
            ("Workshops", "ClanIncome.Incomes", "ClanIncome.WorkshopText",
                new[] { "Location", "IncomeValueText" },
                "ExecuteManageWorkshop", null, null, null),
            ("Supporters", "ClanIncome.SupporterGroups", "ClanIncome.SupportersText",
                new[] { "TotalInfluence" },
                null, null, null, null),
            ("Alleys", "ClanIncome.Alleys", "ClanIncome.AlleysText",
                new[] { "Location", "IncomeValueText" },
                "ExecuteManageAlley", null, null, null),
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

        /// <summary>Marks a clan party ROLE row in the flattened clan list (Space opens its candidates).</summary>
        private const int RoleSection = -2;

        /// <summary>
        /// Lines of a multi-line game text (role effects, card properties) as one comma
        /// list: blank lines dropped, each line's closing period trimmed.
        /// </summary>
        private static string JoinLines(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            var lines = new List<string>();
            foreach (string line in text!.Split('\n'))
            {
                string trimmed = line.Trim().TrimEnd('.', ' ');
                if (trimmed.Length > 0)
                {
                    lines.Add(trimmed);
                }
            }

            return string.Join(", ", lines);
        }

        internal static ListSource? CreateClanSource(object viewModel, Services.LogService log)
        {
            // v1.5.7: EffectiveOwner is the party member VM itself (its Name), and an
            // unassigned role is covered by the party leader — the sighted row shows the
            // leader's portrait dimmed under a crown whose hover says "Party leader is
            // default for unassigned roles" (ClanPartiesRightPanel prefab, verified).
            string RoleText(object role)
            {
                string name = ReflectionAccess.ReadProperty<string>(role, "Name", log) ?? "Role";
                string? owner = ReflectionAccess.ReadProperty<string>(role, "EffectiveOwner.Name", log);
                bool unassigned = ReflectionAccess.ReadProperty<bool>(role, "IsNotAssigned", log);
                string text;
                if (string.IsNullOrWhiteSpace(owner))
                {
                    text = $"{name}: not assigned";
                }
                else
                {
                    text = unassigned ? $"{name}: not assigned, {owner} by default" : $"{name}: {owner}";
                }

                string effects = JoinLines(ReflectionAccess.ReadProperty<string>(role, "AssignedMemberEffects", log));
                return effects.Length == 0 ? text : $"{text}, {effects}";
            }

            string? RoleDisabledReason(object role)
            {
                if (ReflectionAccess.ReadProperty<bool>(role, "IsEnabled", log))
                {
                    return null;
                }

                return ReflectionAccess.ReadPropertyAsText(role, "DisabledHint.HintText", log)
                    ?? "This role cannot be changed.";
            }

            void AddSummaryRows(
                List<(string?, object?, int, object?)> flat,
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
                        flat.Add((label!.Trim(), null, -1, null));
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(label))
                    {
                        label = fallback;
                    }

                    int value = ReflectionAccess.ReadProperty<int>(viewModel, valueProperty, log);
                    flat.Add((Services.LabelValue.Join(label, value.ToString()), null, -1, null));
                }
            }

            string HostLabel(string labelProperty, string fallback)
            {
                string? label = ReflectionAccess.ReadProperty<string>(viewModel, labelProperty, log);
                return string.IsNullOrWhiteSpace(label) ? fallback : label!.Trim();
            }

            List<(string? FixedText, object? Item, int Section, object? Owner)> Flatten()
            {
                var flat = new List<(string?, object?, int, object?)>();

                // The identity strip, as the sighted top bar shows it: the game excludes
                // the player from the Family list and shows them as the leader card
                // (decompile-verified: RefreshMembersList skips Hero.MainHero).
                object? leader = ReflectionAccess.ReadProperty<object>(viewModel, "Leader", log);
                string? leaderName = ReflectionAccess.ReadProperty<string>(leader, "NameText", log);
                if (!string.IsNullOrWhiteSpace(leaderName))
                {
                    flat.Add(($"Leader: {leaderName}", null, -1, null));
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
                    : $"Renown: {renown} of {nextTier} for the next tier", null, -1, null));

                // The money rows sit under the game's own Finance header (user design:
                // announce the visual grouping so browsing always says where you are).
                flat.Add((HostLabel("FinanceText", "Finances"), null, -1, null));
                AddSummaryRows(flat, ClanFinanceRows);

                foreach ((string mainLabelProperty, string mainFallback, int firstSection, int lastSection)
                    in ClanMainHeaders)
                {
                    flat.Add((HostLabel(mainLabelProperty, mainFallback), null, -1, null));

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

                        flat.Add((headerText, null, sectionIndex, null));

                        if (items == null)
                        {
                            continue;
                        }

                        foreach (object? item in items)
                        {
                            if (item != null)
                            {
                                flat.Add((null, item, sectionIndex, null));
                                if (sectionIndex == 2)
                                {
                                    // The player's own parties carry assignable ROLES
                                    // (quartermaster, scout, engineer, surgeon; user
                                    // request). Section -2 marks a role row, which
                                    // remembers its party: the role button acts on the
                                    // tab's selected party, so Space selects it first.
                                    foreach (object role in ReflectionAccess.ReadList(item, "Roles", log))
                                    {
                                        flat.Add((null, role, RoleSection, item));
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

            string TextFor((string? FixedText, object? Item, int Section, object? Owner) entry)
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
                    // v1.5.7 sets a member's LocationText to its CurrentActionText
                    // (ClanLordItemVM.RefreshValues): a detail said twice reads once.
                    string? value = ReflectionAccess.ReadProperty<string>(entry.Item, property, log);
                    if (!string.IsNullOrWhiteSpace(value)
                        && !parts.Exists(part => string.Equals(part, value!.Trim(), StringComparison.OrdinalIgnoreCase)))
                    {
                        parts.Add(value!.Trim());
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

            // Round 89, from the field log: Space on the player's own party said nothing
            // (the game shows no Change Leader button for the main party —
            // ClanPartyItemWithPartyVM, decompile-verified v1.5.7). Rows without a button
            // say so; a button the game disables speaks the game's own reason.
            string? RefusalAt(int index)
            {
                var flat = Flatten();
                if (index < 0 || index >= flat.Count)
                {
                    return null;
                }

                (string? fixedText, object? item, int sectionIndex, _) = flat[index];
                if (fixedText != null || item == null)
                {
                    return NoActionHere;
                }

                if (sectionIndex == RoleSection)
                {
                    return null; // the role button acts; a disabled role is a disabled row
                }

                var section = ClanSections[sectionIndex];
                if (section.ActivateMethod == null
                    || (section.VisibleGate != null && !ReflectionAccess.ReadProperty<bool>(item, section.VisibleGate, log)))
                {
                    return NoActionHere;
                }

                if (section.EnabledGate != null && !ReflectionAccess.ReadProperty<bool>(item, section.EnabledGate, log))
                {
                    string? reason = ReflectionAccess.ReadPropertyAsText(item, ActionHintPath(section.ActivateMethod), log);
                    return string.IsNullOrWhiteSpace(reason) ? "Not available right now." : reason!.Trim();
                }

                return null;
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

                    (string? fixedText, object? item, int sectionIndex, object? owner) = flat[index];
                    if (fixedText != null || item == null)
                    {
                        return; // summary and header rows have no action
                    }

                    if (sectionIndex == RoleSection)
                    {
                        // v1.5.7: the role button opens the game's card popup of
                        // candidates for the parties tab's SELECTED party
                        // (ClanPartiesVM.OnShowChangeRolePopup); the descriptor's
                        // activation popup then takes the keys.
                        ReflectionAccess.TryInvokeParameterlessMethod(owner, "OnPartySelection", log);
                        ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteToggleRoleSelection", log);
                        return;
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

                    if (section.SelectMethod != null)
                    {
                        ReflectionAccess.TryInvokeParameterlessMethod(item, section.SelectMethod, log);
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
                    if (sectionIndex != RoleSection || item == null)
                    {
                        return null;
                    }

                    // Left and Right used to cycle the candidates; v1.5.7 assigns roles
                    // only through the candidate popup, which Space opens.
                    return RoleDisabledReason(item) ?? "Space opens the candidates for this role.";
                },
                disabledReasonAt: index =>
                {
                    var flat = Flatten();
                    if (index < 0 || index >= flat.Count)
                    {
                        return null;
                    }

                    (_, object? item, int sectionIndex, _) = flat[index];
                    return sectionIndex == RoleSection && item != null ? RoleDisabledReason(item) : null;
                },
                activationRefusalAt: RefusalAt);
        }

        /// <summary>Space on a clan row the sighted screen offers no button for (round 89).</summary>
        private const string NoActionHere = "No action here.";

        /// <summary>The hint holding the game's reason when it disables a clan action's button.</summary>
        private static string ActionHintPath(string activateMethod)
        {
            switch (activateMethod)
            {
                case "ExecuteTalk": return "TalkHint.HintText";
                case "ExecuteChangeLeader": return "ChangeLeaderHint.HintText";
                case "ExecuteSendMembers": return "SendMembersHint.HintText";
                default: return "Hint.HintText";
            }
        }

        /// <summary>
        /// The clan screen's card popup rows (party leader, role candidates, members to
        /// send, workshop and alley choices). A card reads its title, or for a special
        /// action card (No Assignee, Disband Party, Abandon Alley) its action text, which
        /// lives in SpecialAction while Title stays empty (ClanCardSelectionItemInfo's
        /// second constructor, decompile-verified); a skill badge reads as "Medicine 62";
        /// then the selection, then the card's properties ("Effects: ...", "Perks: ...").
        /// Disabled cards speak the game's reason; Space selects through ExecuteSelect.
        /// </summary>
        internal static ListSource? CreateClanCardSource(object viewModel, Services.LogService log)
        {
            List<object> Cards() => ReflectionAccess.ReadList(viewModel, "Items", log);

            object? CardAt(int index)
            {
                List<object> cards = Cards();
                return index >= 0 && index < cards.Count ? cards[index] : null;
            }

            string TextAt(int index)
            {
                object? card = CardAt(index);
                if (card == null)
                {
                    return "Unnamed choice";
                }

                string? title = ReflectionAccess.ReadProperty<bool>(card, "IsSpecialActionItem", log)
                    ? ReflectionAccess.ReadProperty<string>(card, "SpecialAction", log)
                    : ReflectionAccess.ReadProperty<string>(card, "Title", log);
                string text = string.IsNullOrWhiteSpace(title) ? "Unnamed choice" : title!.Trim();
                if (ReflectionAccess.ReadProperty<string>(card, "SpriteType", log) == "Skill")
                {
                    string? skill = ReflectionAccess.ReadProperty<string>(card, "SpriteName", log);
                    string? value = ReflectionAccess.ReadProperty<string>(card, "SpriteLabel", log);
                    if (!string.IsNullOrWhiteSpace(skill))
                    {
                        text += string.IsNullOrWhiteSpace(value) ? $", {skill}" : $", {skill} {value}";
                    }
                }

                if (ReflectionAccess.ReadProperty<bool>(card, "IsSelected", log))
                {
                    text += ", selected";
                }

                var properties = new List<string>();
                foreach (object property in ReflectionAccess.ReadList(card, "Properties", log))
                {
                    string propertyTitle = (ReflectionAccess.ReadProperty<string>(property, "Title", log) ?? string.Empty)
                        .Trim().TrimEnd('.', ' ');
                    string propertyValue = JoinLines(ReflectionAccess.ReadProperty<string>(property, "Value", log));
                    if (propertyTitle.Length > 0 && propertyValue.Length > 0)
                    {
                        properties.Add($"{propertyTitle}: {propertyValue}");
                    }
                    else if (propertyTitle.Length > 0 || propertyValue.Length > 0)
                    {
                        properties.Add(propertyTitle.Length > 0 ? propertyTitle : propertyValue);
                    }
                }

                return properties.Count == 0 ? text : $"{text}. {string.Join(". ", properties)}";
            }

            return new ListSource(
                count: () => Cards().Count,
                textAt: TextAt,
                isDisabledAt: index => ReflectionAccess.ReadProperty<bool>(CardAt(index), "IsDisabled", log),
                isHiddenAt: _ => false,
                activateAt: index => ReflectionAccess.InvokeParameterlessMethod(CardAt(index), "ExecuteSelect", log),
                itemAt: CardAt,
                disabledReasonAt: index => ReflectionAccess.ReadPropertyAsText(CardAt(index), "DisabledHint.HintText", log));
        }

        /// <summary>
        /// The clan screen's embedded card selection (new party leader, role candidates,
        /// members to send, workshop and alley management): Space selects a card, the
        /// popup's live ActionResult describes what the selection will do, and the clan
        /// screen's own Confirm/Exit are the popup's Done and Cancel while it is visible
        /// (decompile-verified in GauntletClanScreen).
        /// </summary>
        private static readonly ScreenDescriptor ClanCardSelection = new ScreenDescriptor("Selection")
        {
            AnnounceProperties = new[] { "Title" },
            AttachHint = "Up and down browse choices, Space selects, Enter confirms, Escape cancels.",
            CustomListSource = CreateClanCardSource,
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
                        + "On a party's role rows, Space opens the game's list of candidates for the role. "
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
