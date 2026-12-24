using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The clan screen: identity and finance rows, tab headers, the rows of the four tabs,
    /// each row's right-hand panel (KnownScreens.ClanPanels.cs), and its card popup.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>Which right-hand panel a clan row opens (the sighted panel of its tab).</summary>
        private enum ClanPanel
        {
            Member,
            Party,
            Fief,
            Workshop,
            Supporters,
            Alley,
        }

        /// <summary>
        /// A town's or castle's row (ClanSettlementTuple prefab, game version 1.5.7): its
        /// governor's portrait where it has one, under the column the game heads
        /// "Governor", then its profit. Declared before the sections, which read it as
        /// they are made.
        /// </summary>
        private static readonly string[] FiefRowProps =
            { "HasGovernor?ClanFiefs.GovernorText=Governor.NameText", "TotalProfit.ValueString" };

        /// <summary>
        /// The clan screen's four tabs as one browsable list (the party-roster pattern):
        /// each section holds one of the tab lists under its own header. A row reads what
        /// the sighted LEFT list shows for it (RowProps, as ClanRowText reads them),
        /// selects itself in the game when the cursor lands on it, and
        /// opens its right-hand panel on Right (round 90, user design). Space keeps the
        /// row's main button (talk to a member, change a party's leader, send members to a
        /// fief, manage a workshop or alley), gated on the item's own visible and enabled
        /// flags.
        /// SelectMethod: v1.5.7's clan actions act on the tab's CURRENT selection, not on
        /// the row whose button was pressed (ClanMembersVM.OnTalkWithMember reads
        /// CurrentSelectedMember; the parties tab's leader and role popups read
        /// CurrentSelectedParty; Send Members reads CurrentSelectedFief — decompile-
        /// verified), so every action selects its row first, as the sighted click does.
        /// The selection calls change nothing else (decompile-verified for all five).
        /// </summary>
        private static readonly
            (string Label, string ListPath, string HeaderPath, string[] RowProps,
             string? ActivateMethod, string? VisibleGate, string? EnabledGate, string? SelectMethod,
             ClanPanel Panel)[] ClanSections =
        {
            ("Family", "ClanMembers.Family", "ClanMembers.FamilyText", new[] { "CurrentActionText" },
                "ExecuteTalk", "IsTalkVisible", "IsTalkEnabled", "OnCharacterSelect", ClanPanel.Member),
            ("Companions", "ClanMembers.Companions", "ClanMembers.CompanionsText", new[] { "CurrentActionText" },
                "ExecuteTalk", "IsTalkVisible", "IsTalkEnabled", "OnCharacterSelect", ClanPanel.Member),
            ("Parties", "ClanParties.Parties", "ClanParties.PartiesText",
                new[] { "PartySizeText", "PartyLocationText", "IsInArmy?InArmyText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled", "OnPartySelection", ClanPanel.Party),
            ("Caravans", "ClanParties.Caravans", "ClanParties.CaravansText",
                new[] { "PartySizeText", "PartyLocationText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled", "OnPartySelection", ClanPanel.Party),
            ("Garrisons", "ClanParties.Garrisons", "ClanParties.GarrisonsText",
                new[] { "PartySizeText", "PartyLocationText" },
                "ExecuteChangeLeader", "IsChangeLeaderVisible", "IsChangeLeaderEnabled", "OnPartySelection", ClanPanel.Party),
            ("Fiefs", "ClanFiefs.Settlements", "ClanFiefs.TownsText", FiefRowProps,
                "ExecuteSendMembers", null, "IsSendMembersEnabled", "OnSettlementSelection", ClanPanel.Fief),
            ("Castles", "ClanFiefs.Castles", "ClanFiefs.CastlesText", FiefRowProps,
                "ExecuteSendMembers", null, "IsSendMembersEnabled", "OnSettlementSelection", ClanPanel.Fief),
            ("Workshops", "ClanIncome.Incomes", "ClanIncome.WorkshopText", new[] { "Location", "IncomeValueText" },
                "ExecuteManageWorkshop", null, null, "OnIncomeSelection", ClanPanel.Workshop),
            ("Alleys", "ClanIncome.Alleys", "ClanIncome.AlleysText", new[] { "Location", "IncomeText" },
                "ExecuteManageAlley", null, null, "OnIncomeSelection", ClanPanel.Alley),
            ("Supporters", "ClanIncome.SupporterGroups", "ClanIncome.SupportersText", new[] { "TotalInfluence" },
                null, null, null, "ExecuteSelect", ClanPanel.Supporters),
        };

        /// <summary>
        /// What an entry of a tab's list is about, by the entry's panel: the person, the party, the
        /// place. The game makes the entries of all four tabs anew after every order that went
        /// through, and chooses the first of each (ClanManagementVM.RefreshCategoryValues, read from
        /// the game's code, v1.5.7). What an entry is about stays, and by it the mod knows the entry
        /// again (round 166). Where there are two, the first that is there counts.
        /// </summary>
        private static string[] ClanThing(ClanPanel panel) => panel switch
        {
            ClanPanel.Member => new[] { "_hero" },
            // A leader whose party is still to be made stands among the parties too, without one.
            ClanPanel.Party => new[] { "Party", "Leader" },
            ClanPanel.Fief => new[] { "Settlement" },
            ClanPanel.Workshop => new[] { "Workshop" },
            ClanPanel.Alley => new[] { "Alley" },
            // Those who bring the same influence a day are one group (ClanIncomeVM.RefreshSupporters).
            _ => new[] { "_influenceBonus" },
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

        /// <summary>
        /// Lines of a multi-line game text (a card's properties, a description) as one comma
        /// list: blank lines dropped, each line's closing full stop trimmed, the game's own in
        /// Japanese and Chinese too (round 132).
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
                string trimmed = Services.SentenceMarks.TrimFullStops(line.Trim(), ' ');
                if (trimmed.Length > 0)
                {
                    lines.Add(trimmed);
                }
            }

            return string.Join(", ", lines);
        }

        /// <summary>A clan text read live, trimmed; null when blank.</summary>
        private static string? ClanText(object? target, string path, Services.LogService log)
        {
            string? value = ReflectionAccess.ReadPropertyAsText(target, path, log);
            return string.IsNullOrWhiteSpace(value) ? null : value!.Trim();
        }

        /// <summary>
        /// The non-blank parts joined with commas, a part said twice read once (v1.5.7
        /// sets a member's LocationText to its CurrentActionText — round 89).
        /// </summary>
        private static string JoinDistinct(params string?[] parts)
        {
            var kept = new List<string>();
            foreach (string? part in parts)
            {
                if (!string.IsNullOrWhiteSpace(part)
                    && !kept.Exists(existing => string.Equals(existing, part!.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    kept.Add(part!.Trim());
                }
            }

            return string.Join(", ", kept);
        }

        /// <summary>
        /// A row's left-list text: its name, then each row property. "Gate?Property" reads
        /// only while the gate is true. "Label=Property" puts the screen's label before the
        /// value, read from the screen's own view model, as for a portrait under a column
        /// heading.
        /// </summary>
        private static string ClanRowText(object screen, object item, string[] rowProps, Services.LogService log)
        {
            var parts = new List<string?> { ClanText(item, "Name", log) ?? "Entry" };
            foreach (string property in rowProps)
            {
                string path = property;
                int gateSplit = path.IndexOf('?');
                if (gateSplit > 0)
                {
                    if (!ReflectionAccess.ReadProperty<bool>(item, path.Substring(0, gateSplit), log))
                    {
                        continue;
                    }

                    path = path.Substring(gateSplit + 1);
                }

                string? label = null;
                int labelSplit = path.IndexOf('=');
                if (labelSplit > 0)
                {
                    label = ClanText(screen, path.Substring(0, labelSplit), log);
                    path = path.Substring(labelSplit + 1);
                }

                string? value = ClanText(item, path, log);
                parts.Add(label == null || value == null ? value : Services.LabelValue.Join(label, value));
            }

            return JoinDistinct(parts.ToArray());
        }

        internal static ListSource? CreateClanSource(object viewModel, Pictures pictures, Services.LogService log)
        {
            // An entry's panel, in the list's place while it is open (round 90). It is open for
            // the entry's row, by its identity: the section, and what the entry is about.
            var panel = new ListInAListsPlace();

            // The panel's entry as the game had it when it was last chosen there.
            object? chosen = null;

            (int Section, object Thing) RowOf(object item, int sectionIndex) =>
                (sectionIndex, Array.ConvertAll(
                        ClanThing(ClanSections[sectionIndex].Panel), path => ReflectionAccess.ReadProperty<object>(item, path, log))
                    .FirstOrDefault(thing => thing != null) ?? item);

            List<object> EntriesOf(int sectionIndex) => ReflectionAccess.ReadList(viewModel, ClanSections[sectionIndex].ListPath, log);

            // The entry of a row as the game has it now; null where it is gone.
            object? EntryOf((int Section, object Thing) row) => EntriesOf(row.Section).Find(entry => Equals(RowOf(entry, row.Section), row));

            void Select(object item, int sectionIndex)
            {
                string? method = ClanSections[sectionIndex].SelectMethod;
                if (method != null)
                {
                    ReflectionAccess.TryInvokeParameterlessMethod(item, method, log);
                }
            }

            string DrillIn(object item, int sectionIndex)
            {
                // The panel shows the selected row, as a sighted click shows it.
                Select(item, sectionIndex);
                chosen = item;
                panel.Open(RowOf(item, sectionIndex));
                return $"{ClanText(item, "Name", log) ?? "Entry"}. Left goes back.";
            }

            // An order went through while the panel was open. The game's buttons act on the entry it
            // has chosen, and the one beside a governor speaks of that one alone: so the panel's own
            // is chosen again, once for each time the game makes it anew. A click on another entry
            // stands. Where the panel's is gone, as an alley given up, the list is back.
            string? WhatHappened()
            {
                if (panel.Opener is not object opener)
                {
                    return null;
                }

                var row = ((int Section, object Thing))opener;
                object? entry = EntryOf(row);
                if (entry == null)
                {
                    return panel.Close();
                }

                if (!ReferenceEquals(entry, chosen))
                {
                    Select(entry, row.Section);
                    chosen = entry;
                }

                return null;
            }

            string HostLabel(string labelProperty, string fallback) => ClanText(viewModel, labelProperty, log) ?? fallback;

            void AddSummaryRows(
                List<PanelRow> rows,
                (string LabelProperty, string Fallback, string ValueProperty, bool LabelIncludesValue)[] summary,
                Func<object?>? behind = null)
            {
                foreach ((string labelProperty, string fallback, string valueProperty, bool labelIncludesValue)
                    in summary)
                {
                    string? label = ClanText(viewModel, labelProperty, log);
                    int value = ReflectionAccess.ReadProperty<int>(viewModel, valueProperty, log);
                    string text = labelIncludesValue && label != null ? label : Services.LabelValue.Join(label ?? fallback, value.ToString());
                    rows.Add(InfoRow(() => text, behind, valueProperty));
                }
            }

            // Round 89, from the field log: Space on the player's own party said nothing
            // (the game shows no Change Leader button for the main party —
            // ClanPartyItemWithPartyVM, decompile-verified v1.5.7). Rows without a button
            // say so; a button the game disables speaks the game's own reason.
            string? PrimaryRefusal(object item, int sectionIndex)
            {
                var section = ClanSections[sectionIndex];
                if (section.ActivateMethod == null
                    || (section.VisibleGate != null && !ReflectionAccess.ReadProperty<bool>(item, section.VisibleGate, log)))
                {
                    return NoActionHere;
                }

                if (section.EnabledGate != null && !ReflectionAccess.ReadProperty<bool>(item, section.EnabledGate, log))
                {
                    return ClanText(item, ActionHintPath(section.ActivateMethod), log) ?? "Not available right now.";
                }

                return null;
            }

            void ActivatePrimary(object item, int sectionIndex)
            {
                var section = ClanSections[sectionIndex];
                if (PrimaryRefusal(item, sectionIndex) != null)
                {
                    log.Debug($"Clan action '{section.ActivateMethod}' not offered here.");
                    return;
                }

                Select(item, sectionIndex);
                ReflectionAccess.InvokeParameterlessMethod(item, section.ActivateMethod, log);
            }

            PanelRow ItemRow(object item, int sectionIndex) => new PanelRow(
                text: () => ClanRowText(viewModel, item, ClanSections[sectionIndex].RowProps, log),
                adjust: direction => direction > 0 ? DrillIn(item, sectionIndex) : null,
                activate: () => ActivatePrimary(item, sectionIndex),
                item: BehindClanEntry(item, ClanSections[sectionIndex].Panel, pictures, log),
                refusal: () => PrimaryRefusal(item, sectionIndex),
                focus: () => Select(item, sectionIndex),
                // Right opens the row's own panel: said as "submenu" (round 95).
                marks: RowMarks.Submenu,
                identity: RowOf(item, sectionIndex));

            // The parties tab's own button under its lists (ClanPartiesVM, decompile-
            // verified): its card popup of companions to lead the new party opens
            // through the descriptor's activation popup.
            PanelRow CreatePartyRow() => new PanelRow(
                text: () => HostLabel("ClanParties.CreateNewPartyText", "Create new party"),
                activate: () => ReflectionAccess.InvokeParameterlessMethod(
                    ReflectionAccess.ReadProperty<object>(viewModel, "ClanParties", log), "ExecuteCreateNewParty", log),
                disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "ClanParties.CanCreateNewParty", log),
                disabledReason: () => ClanText(viewModel, "ClanParties.CreateNewPartyActionHint.HintText", log),
                identity: "ExecuteCreateNewParty");

            List<PanelRow> TopRows()
            {
                var rows = new List<PanelRow>();

                // The identity strip, as the sighted top bar shows it: the leader card.
                string? leaderName = ClanText(viewModel, "Leader.NameText", log);
                if (leaderName != null)
                {
                    rows.Add(InfoRow(() => $"Leader: {leaderName}", pictures.At(Pictures.Person, viewModel, "Leader"), "Leader"));
                }

                // One tooltip lies over the tier, the renown and the bar under both (ClanScreen
                // prefab, v1.5.7): how far it is to the next tier, and what that brings.
                Func<object?> nextTierBrings = TooltipAt(viewModel, "RenownHint", log);
                AddSummaryRows(rows, ClanIdentityRows, nextTierBrings);

                // The sighted screen's renown PROGRESS BAR, spoken (field round 62).
                // NextTierRenown/IsRenownProgressComplete feed that bar (decompile-verified).
                int renown = ReflectionAccess.ReadProperty<int>(viewModel, "CurrentRenown", log);
                bool topTier = ReflectionAccess.ReadProperty<bool>(viewModel, "IsRenownProgressComplete", log);
                int nextTier = ReflectionAccess.ReadProperty<int>(viewModel, "NextTierRenown", log);
                string renownText = topTier || nextTier <= 0
                    ? $"Renown: {renown}, highest tier reached"
                    : $"Renown: {renown} of {nextTier} for the next tier";
                rows.Add(InfoRow(() => renownText, nextTierBrings, "CurrentRenown"));

                // The money rows sit under the game's own Finance header. A heading is a stop for
                // the heading key (round 95).
                rows.Add(PanelTitle(() => HostLabel("FinanceText", "Finances"), identity: "FinanceText"));
                AddSummaryRows(rows, ClanFinanceRows);

                foreach ((string mainLabelProperty, string mainFallback, int firstSection, int lastSection)
                    in ClanMainHeaders)
                {
                    rows.Add(PanelTitle(() => HostLabel(mainLabelProperty, mainFallback), identity: mainLabelProperty));

                    for (int sectionIndex = firstSection; sectionIndex <= lastSection; sectionIndex++)
                    {
                        var section = ClanSections[sectionIndex];
                        List<object> items = EntriesOf(sectionIndex);

                        // Every section announces its sub-header — EMPTY ONES INCLUDED —
                        // using the game's own string with its live counts and limits
                        // ("Companions 0/3"). Hiding the zeros hid what the categories
                        // even were (field round 36).
                        string headerText = ClanText(viewModel, section.HeaderPath, log) ?? section.Label;
                        bool headerCarriesCount = false;
                        foreach (char character in headerText)
                        {
                            if (char.IsDigit(character))
                            {
                                headerCarriesCount = true;
                                break;
                            }
                        }

                        if (items.Count == 0 && !headerCarriesCount)
                        {
                            headerText += ", none";
                        }

                        rows.Add(PanelTitle(() => headerText, identity: section.HeaderPath));
                        foreach (object item in items)
                        {
                            rows.Add(ItemRow(item, sectionIndex));
                        }
                    }

                    if (mainLabelProperty == "PartiesText")
                    {
                        rows.Add(CreatePartyRow());
                    }
                }

                return rows;
            }

            // The entry is looked up at every read. Where it is gone there is nothing to read, until
            // the next frame brings the list back.
            List<PanelRow> PanelOf(object opener)
            {
                var row = ((int Section, object Thing))opener;
                return EntryOf(row) is object entry
                    ? ClanPanelRows(
                        viewModel, entry, ClanSections[row.Section].Panel, pictures, panel.Close, () => Select(entry, row.Section), log)
                    : new List<PanelRow>();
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

            // A panel opens above its first row.
            return panel.ToSource(TopRows, PanelOf, landingFor: _ => -1, standsFor: row => row.Identity, whatHappened: WhatHappened);
        }

        /// <summary>Space on a clan row the sighted screen offers no button for (round 89).</summary>
        private const string NoActionHere = ListNavigator.NoActionHere;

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
        /// send, workshop and alley choices, governors, a new party's leader). A card reads
        /// its title, or for a special action card (No Assignee, Disband Party, Abandon
        /// Alley) its action text, which lives in SpecialAction while Title stays empty
        /// (ClanCardSelectionItemInfo's second constructor, decompile-verified). Its details
        /// follow: a skill badge as "Medicine 62", the selection, then the card's properties
        /// ("Effects: ...", "Perks: ..."). A disabled card speaks the game's reason between
        /// its name and its details (round 92), and Space on it repeats only the name and
        /// the reason; Space selects through ExecuteSelect.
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
                    return Services.RowWords.UnnamedChoice();
                }

                string? title = ReflectionAccess.ReadProperty<bool>(card, "IsSpecialActionItem", log)
                    ? ReflectionAccess.ReadProperty<string>(card, "SpecialAction", log)
                    : ReflectionAccess.ReadProperty<string>(card, "Title", log);
                return string.IsNullOrWhiteSpace(title) ? Services.RowWords.UnnamedChoice() : title!.Trim();
            }

            // Everything after the card's name (round 92, the user's ask: a greyed-out
            // card said "disabled" only at the end of its long line). The list reads the
            // disabled reason between the name and these details.
            string? DetailsAt(int index)
            {
                object? card = CardAt(index);
                if (card == null)
                {
                    return null;
                }

                var head = new List<string>();
                if (ReflectionAccess.ReadProperty<string>(card, "SpriteType", log) == "Skill")
                {
                    string? skill = ReflectionAccess.ReadProperty<string>(card, "SpriteName", log);
                    string? value = ReflectionAccess.ReadProperty<string>(card, "SpriteLabel", log);
                    if (!string.IsNullOrWhiteSpace(skill))
                    {
                        head.Add(string.IsNullOrWhiteSpace(value) ? skill! : $"{skill} {value}");
                    }
                }

                if (ReflectionAccess.ReadProperty<bool>(card, "IsSelected", log))
                {
                    head.Add(Services.RowWords.Selected());
                }

                var properties = new List<string>();
                foreach (object property in ReflectionAccess.ReadList(card, "Properties", log))
                {
                    string propertyTitle = Services.SentenceMarks.TrimFullStops(
                        (ReflectionAccess.ReadProperty<string>(property, "Title", log) ?? string.Empty).Trim(), ' ');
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

                string badge = string.Join(", ", head);
                string listed = string.Join(". ", properties);
                if (badge.Length == 0)
                {
                    return listed.Length == 0 ? null : listed;
                }

                return listed.Length == 0 ? badge : $"{badge}. {listed}";
            }

            return new ListSource(
                count: () => Cards().Count,
                textAt: TextAt,
                isDisabledAt: index => ReflectionAccess.ReadProperty<bool>(CardAt(index), "IsDisabled", log),
                isHiddenAt: _ => false,
                activateAt: index => ReflectionAccess.InvokeParameterlessMethod(CardAt(index), "ExecuteSelect", log),
                itemAt: CardAt,
                disabledReasonAt: index => ReflectionAccess.ReadPropertyAsText(CardAt(index), "DisabledHint.HintText", log),
                detailsAt: DetailsAt);
        }

        /// <summary>
        /// The clan screen's embedded card selection (new party leader, role candidates,
        /// members to send, workshop and alley management, governors, a new party):
        /// Space selects a card, the popup's live ActionResult describes what the
        /// selection will do, and the clan screen's own Confirm/Exit are the popup's Done
        /// and Cancel while it is visible (decompile-verified in GauntletClanScreen; both
        /// act on the key's release). Round 91, the user's ask: the close says what
        /// happened — "Canceled." after Escape; after Enter, what the row it was opened
        /// from says now (a role row: "Gudra the Shieldmaiden assigned as Scout."), else
        /// "Done.", the game's own label for the button.
        /// </summary>
        private static readonly ScreenDescriptor ClanCardSelection = new ScreenDescriptor("Selection")
        {
            AnnounceProperties = new[] { "Title" },
            AttachHint = "Up and down browse choices, Space selects, Enter confirms, Escape cancels.",
            CustomListSource = CreateClanCardSource,
            AnnounceCurrentAfterActivate = true,
            ActivateAnnounceScreenProperties = new[] { "ActionResult" },
            SuppressEnterActivation = true,
            DoneButton = new DoneButton
            {
                EnabledProperty = "IsDoneEnabled", HintProperty = "DisabledHint", TextProperty = "DoneLbl",
            },
            PopupConfirmedAnnouncement = "Done.",
            PopupCanceledAnnouncement = "Canceled.",
        };

        /// <summary>The clan screen: identity and finance rows, tab headers, the tabs' rows, their panels, and the card popup.</summary>
        private static void RegisterClan(ScreenDescriptorRegistry registry, IGameTooltips tooltips)
        {
            // The clan screen (movie 'ClanScreen', L on the map): all four tabs as one
            // list with section headers — Family, Companions, Parties, Caravans,
            // Garrisons, Fiefs, Castles, Workshops, Alleys, Supporters — read live, so the
            // game's own tab keys need no mirroring. Browsing selects a row in the game;
            // Right opens its right-hand panel and Left returns to the row (round 90, user
            // design). Space acts on a row's main button; actions that open the embedded
            // card selection push its context automatically. The game closes the screen with
            // Enter as with Escape; Enter is taken from it for the row, by the owner's word
            // (round 162), and over the popup it stays the game's Done.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.ClanManagement.ClanManagementVM",
                new ScreenDescriptor("Clan")
                {
                    // Name only: CurrentRenownText/CurrentGoldText are bare LABELS
                    // ("Clan Tier", "Current Gold" — the deceased-label lesson); the
                    // numbers read as summary rows at the top of the list instead.
                    AnnounceProperties = new[] { "Name" },
                    AttachHint = "Up and down browse the clan's members, parties, fiefs, and income. "
                        + "Right opens the focused entry's details and buttons, Left comes back. "
                        + "Space acts on the focused entry where an action exists: talk to a member, "
                        + "change a party's leader, send members to a fief, manage a workshop. "
                        + "{Period} reads more. Escape closes.",
                    CustomListSource = (viewModel, log) => CreateClanSource(viewModel, new Pictures(tooltips, log), log),
                    AdjustRebuildsList = true,
                    // An order can take the entry away whose panel is open: the list is back then.
                    ActivateRebuildsList = true,
                    SuppressEnterActivation = true,
                    TakesScreenKeys = true,
                    // Period reads what the mouse shows over what a row names (round 166), and
                    // Ctrl+Period opens the page of the person or the place. On a family member or
                    // companion the page is there on every row of their panel.
                    ItemInspect = ScreenRows.ReadDetails,
                    ItemEncyclopediaLink = ScreenRows.ReadPage,
                    ActivationPopupProperty = "CardSelectionPopup",
                    ActivationPopupDescriptor = ClanCardSelection,
                });
        }
    }
}

