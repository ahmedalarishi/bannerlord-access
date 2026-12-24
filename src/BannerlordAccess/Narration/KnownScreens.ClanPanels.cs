using System;
using System.Collections.Generic;
using System.Linq;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The clan screen's right-hand panels (round 90, user design): Right on a clan row
    /// opens what the sighted panel shows for the selected row — its details and every
    /// button it has — and Left returns to the row. Built from the game's own prefabs
    /// (SandBox/GUI/Prefabs/Clan: ClanMembers, ClanPartiesRightPanel, ClanFiefs,
    /// ClanIncome) and view models (v1.5.7, decompile-verified). Icon-only buttons get a
    /// short name ("Talk", "Show on map"), which the owner kept over the game's hover
    /// texts (docs/DECISIONS.md, round 117); their hover text is the disabled reason, and
    /// what Period reads while they can be used (round 166).
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The rows of the panel <paramref name="panel"/> shows for <paramref name="item"/>. What a
        /// row's own arrows do not answer the panel does: Left goes back. Only an amount answers
        /// Left itself.
        /// </summary>
        private static List<PanelRow> ClanPanelRows(
            object host, object item, ClanPanel panel, Pictures pictures, Func<string> back, Action select, Services.LogService log)
        {
            List<PanelRow> rows = panel switch
            {
                ClanPanel.Member => ClanMemberPanel(host, item, pictures, select, log),
                ClanPanel.Party => ClanPartyPanel(item, pictures, select, log),
                ClanPanel.Fief => ClanFiefPanel(host, item, pictures, select, log),
                ClanPanel.Workshop => ClanWorkshopPanel(item, pictures, select, log),
                ClanPanel.Alley => ClanAlleyPanel(item, pictures, select, log),
                _ => ClanSupportersPanel(item, pictures, log),
            };
            return rows.ConvertAll(row => row.Adjusted(
                direction => row.Adjust?.Invoke(direction) ?? (direction < 0 ? back() : null)));
        }

        /// <summary>
        /// What Period and Ctrl plus Period find behind an entry of the list and behind the first row
        /// of its panel, which names it again (round 166): the tooltip over its picture, and the page
        /// that a click there opens. Read from the screen's prefabs and the game's code, v1.5.7. A
        /// place has both on its panel alone; in the list its governor's portrait has them, which the
        /// panel's row of the governor reads.
        /// </summary>
        private static Func<object?>? BehindClanEntry(object item, ClanPanel panel, Pictures pictures, Services.LogService log)
        {
            switch (panel)
            {
                // A child has another picture in the list, with nothing over it. The page is the mod's.
                case ClanPanel.Member:
                    return ReflectionAccess.ReadProperty<bool>(item, "IsChild", log)
                        ? ScreenRows.Details(() => null, () => pictures.PageOf(Pictures.ClansMember, item))
                        : pictures.Of(Pictures.ClansMember, item);

                // Over a leader's picture there is nothing: the layout asks a party for a tooltip and
                // a page that it does not have. The small picture of an army says whose it is.
                case ClanPanel.Party:
                    return ScreenRows.Details(() => ReflectionAccess.ReadProperty<bool>(item, "IsInArmy", log)
                        ? HintOf(item, "InArmyHint", log)()
                        : null);
                case ClanPanel.Fief:
                    return pictures.Of(Pictures.ClansPlace, item);
                case ClanPanel.Workshop:
                    return pictures.Of(Pictures.ClansWorkshop, item);
                case ClanPanel.Alley:
                    return pictures.Of(Pictures.ClansAlley, item);
                default:
                    return null;
            }
        }

        /// <summary>The text of a hint of the game's (HintViewModel), under its name on the view model.</summary>
        private static Func<string?> HintOf(object target, string hint, Services.LogService log) =>
            () => TooltipReader.ReadHint(target, hint + ".HintText", log);

        /// <summary>
        /// What Period finds behind a button or a checkbox of a panel: the game's hint over it, while
        /// it can be used. While it cannot, the hint is the reason, which the row says by itself. And
        /// a hint that only repeats the row's own label says nothing more.
        /// </summary>
        private static Func<object?> ClanHint(
            Func<string> label, Func<bool>? enabled, Func<string?>? hint, Func<string?>? page = null) =>
            ScreenRows.Details(
                () => enabled?.Invoke() != false && hint?.Invoke() is string text
                    && !string.Equals(text, label(), StringComparison.OrdinalIgnoreCase) ? text : null,
                page);

        /// <summary>A panel button: Space acts (after selecting the panel's row).</summary>
        /// <param name="hint">What the mouse shows over it: on a disabled one the game's reason, which the row says.</param>
        /// <param name="page">The page of whoever the panel is about, where every row of it has one.</param>
        private static PanelRow ClanButtonRow(
            string identity, Func<string> label, Action act, Func<bool>? enabled, Func<string?>? hint, Func<string?>? page = null) =>
            new PanelRow(
                label,
                activate: act,
                disabled: enabled == null ? null : () => !enabled(),
                disabledReason: hint,
                item: ClanHint(label, enabled, hint, page),
                identity: identity);

        /// <summary>
        /// A checkbox of the panel, read "label: on" or "label: off"; Space flips it through
        /// the game's own setter or toggle method and speaks the new state.
        /// </summary>
        /// <param name="hint">What the mouse shows over it while it can be used.</param>
        private static PanelRow ClanSwitchRow(
            string identity, Func<string> label, Func<bool> isOn, Action flip, Func<bool>? enabled, Func<string?>? reason,
            Func<string?>? hint = null)
        {
            string Text() => $"{label()}: {OptionWords.OnOrOff(isOn())}";
            return new PanelRow(
                Text,
                activateForResult: () =>
                {
                    flip();
                    return Text();
                },
                disabled: enabled == null ? null : () => !enabled(),
                disabledReason: reason,
                item: ClanHint(label, enabled, hint),
                identity: identity);
        }

        /// <summary>The names of a list of heroes or members, joined ("Polmarc, Ellea").</summary>
        private static string ClanNames(object? owner, string listPath, string nameProperty, Services.LogService log)
        {
            var names = new List<string>();
            foreach (object entry in ReflectionAccess.ReadList(owner, listPath, log))
            {
                string? name = ClanText(entry, nameProperty, log);
                if (name != null)
                {
                    names.Add(name);
                }
            }

            return string.Join(", ", names);
        }

        /// <summary>
        /// The members tab's right panel for one family member or companion (ClanLordItemVM,
        /// ClanMembers prefab): name with the relation and pregnancy marks, the fief they
        /// govern, the location, the buttons the game shows for them — Talk (in your party),
        /// Recall (elsewhere), Show on map (a position the map can show), Change name (family
        /// members) — then the traits and the skills.
        /// </summary>
        private static List<PanelRow> ClanMemberPanel(
            object host, object member, Pictures pictures, Action select, Services.LogService log)
        {
            string? Text(string path) => ClanText(member, path, log);
            bool Flag(string path) => ReflectionAccess.ReadProperty<bool>(member, path, log);
            // Ctrl+Period opens their hero page from any row.
            string? Page() => pictures.PageOf(Pictures.ClansMember, member);
            Func<object?> theirPage = ScreenRows.Details(() => null, Page);
            void Act(string method)
            {
                select();
                ReflectionAccess.InvokeParameterlessMethod(member, method, log);
            }

            var rows = new List<PanelRow>
            {
                InfoRow(
                    () => JoinDistinct(
                        Text("Name") ?? "Member",
                        Text("RelationToMainHeroText"),
                        Flag("IsPregnant") ? Text("PregnantHint.HintText") ?? "pregnant" : null),
                    BehindClanEntry(member, ClanPanel.Member, pictures, log),
                    "Name"),
            };

            // A line of its own on the screen, in which the fief's name is a link: a click there
            // opens the fief's page, and the mouse shows nothing over it.
            if (Text("GovernorOfText") != null)
            {
                rows.Add(InfoRow(
                    () => Text("GovernorOfText") ?? string.Empty,
                    ScreenRows.Details(
                        () => null, () => Services.TextLinks.In(Text("GovernorOfText")).Select(link => link.Page).FirstOrDefault()),
                    "GovernorOfText"));
            }

            if (Text("LocationText") != null)
            {
                rows.Add(InfoRow(() => Text("LocationText") ?? string.Empty, theirPage, "LocationText"));
            }

            if (Flag("IsTalkVisible"))
            {
                rows.Add(ClanButtonRow("ExecuteTalk", () => "Talk", () => Act("ExecuteTalk"),
                    () => Flag("IsTalkEnabled"), HintOf(member, "TalkHint", log), Page));
            }

            if (Flag("IsRecallVisible"))
            {
                rows.Add(ClanButtonRow("ExecuteRecall", () => "Recall to your party", () => Act("ExecuteRecall"),
                    () => Flag("IsRecallEnabled"), HintOf(member, "RecallHint", log), Page));
            }

            if (Flag("CanShowLocationOfHero"))
            {
                rows.Add(ClanButtonRow("ExecuteShowOnMap", () => "Show on map", () => Act("ExecuteShowOnMap"),
                    null, HintOf(member, "ShowOnMapHint", log), Page));
            }

            if (Flag("IsFamilyMember"))
            {
                rows.Add(ClanButtonRow("ExecuteRename", () => "Change name", () => Act("ExecuteRename"), null, null, Page));
            }

            List<PanelRow> traits = Placed(member, "Traits", log)
                .Select(trait => InfoRow(() => SkillsAndTraits.TraitInFull(trait.Entry, log), theirPage, trait.Identity)).ToList();
            string traitsLabel = ClanText(host, "ClanMembers.TraitsText", log) ?? "Traits";
            rows.Add(PanelTitle(() => traits.Count == 0 ? $"{traitsLabel}, none" : traitsLabel, theirPage, "TraitsText"));
            rows.AddRange(traits);

            // A trait's row says what the mouse shows over it. A skill's is short, and Period reads the rest.
            rows.Add(PanelTitle(() => ClanText(host, "ClanMembers.SkillsText", log) ?? "Skills", theirPage, "SkillsText"));
            rows.AddRange(Placed(member, "Skills", log).Select(skill => InfoRow(
                () => SkillsAndTraits.Skill(skill.Entry, log),
                ScreenRows.Details(() => SkillsAndTraits.Hint(skill.Entry, log), Page),
                skill.Identity)));

            return rows;
        }

        /// <summary>
        /// The parties tab's right panel for one party (ClanPartyItemVM,
        /// ClanPartiesRightPanel prefab), in the screen's order (game version 1.5.7): name,
        /// size and army or disbanding state, the troop types, the roles while a companion
        /// is in the party (Space opens the game's candidates), the switches (garrison auto
        /// recruitment; for your other parties joining armies, raiding, donating troops, and
        /// the fleet with War Sails), the wage and its limit, and Change leader.
        /// </summary>
        private static List<PanelRow> ClanPartyPanel(object party, Pictures pictures, Action select, Services.LogService log)
        {
            string? Text(string path) => ClanText(party, path, log);
            bool Flag(string path) => ReflectionAccess.ReadProperty<bool>(party, path, log);
            int Count(string path) => ReflectionAccess.ReadProperty<int>(party, path, log);

            // Over each number of the panel lie the troops of that kind by name. For a kind that the
            // party has none of the word stands alone there, and it is left out, as on the party
            // screen. A leader whose party is still to be made has none of these
            // (ClanPartyItemWithHeroVM, read from the game's code, v1.5.7).
            string? TroopsByName() => TooltipReader.Together(new[]
                {
                    (Count: "InfantryCount", Names: "InfantryHint"),
                    (Count: "RangedCount", Names: "RangedHint"),
                    (Count: "CavalryCount", Names: "CavalryHint"),
                    (Count: "HorseArcherCount", Names: "HorseArcherHint"),
                }
                .Where(kind => Count(kind.Count) > 0)
                .Select(kind => TooltipReader.ReadBasicTooltip(ReflectionAccess.ReadProperty<object>(party, kind.Names, log), log)));

            var rows = new List<PanelRow>
            {
                InfoRow(
                    () => JoinDistinct(
                        Text("Name") ?? "Party",
                        Text("PartySizeText"),
                        Flag("IsInArmy") ? Text("InArmyText") : null,
                        Flag("IsDisbanding") ? Text("DisbandingText") : null),
                    BehindClanEntry(party, ClanPanel.Party, pictures, log),
                    "Name"),
                InfoRow(
                    () => $"Infantry {Count("InfantryCount")}, Ranged {Count("RangedCount")}, "
                        + $"Cavalry {Count("CavalryCount")}, Horse archers {Count("HorseArcherCount")}",
                    ScreenRows.Details(TroopsByName),
                    "InfantryCount"),
            };

            // The screen shows no list of the party's heroes, and its roles only while a
            // companion is in the party (ClanPartiesRightPanel prefab, game version 1.5.7).
            if (Flag("IsMembersAndRolesVisible") && Flag("HasCompanion"))
            {
                List<PanelRow> roles = Placed(party, "Roles", log).Select(role => ClanRoleRow(role.Entry, role.Identity, select, log)).ToList();
                if (roles.Count > 0)
                {
                    rows.Add(PanelTitle(() => Text("RolesText") ?? "Roles", identity: "RolesText"));
                    rows.AddRange(roles);
                }
            }

            // While the map's actions are locked (a prisoner, a siege, an encounter), the game
            // greys out every control of this panel that changes the party, and says why on
            // the Unlimited box's hover: the party's ActionsDisabledHint (v1.5.7).
            Func<bool> actionsEnabled = () => Flag("CanUseActions");
            Func<string?> actionsReason = () => Text("ActionsDisabledHint.HintText") ?? "Not available right now.";

            // Every switch binds its IsEnabled to CanUseActions (ClanPartiesRightPanel prefab).
            void AddSwitch(string labelProperty, string fallback, string valueProperty, Func<string?>? hint = null)
            {
                rows.Add(ClanSwitchRow(
                    valueProperty,
                    () => Text(labelProperty) ?? fallback,
                    () => Flag(valueProperty),
                    () => ReflectionAccess.WriteProperty(party, valueProperty, !Flag(valueProperty), log),
                    actionsEnabled,
                    actionsReason,
                    hint));
            }

            if (Flag("IsAutoRecruitmentVisible"))
            {
                AddSwitch("AutoRecruitmentText", "Auto recruitment", "AutoRecruitmentValue", HintOf(party, "AutoRecruitmentHint", log));
            }

            if (Flag("AreCommandControlsVisible"))
            {
                AddSwitch("MayJoinOtherArmiesText", "Allow joining other armies", "MayJoinOtherArmies");
                AddSwitch("AllowRaidingText", "Allow raiding villages", "AllowRaiding");
                AddSwitch("DonateTroopsToGarrisonsText", "Allow donating troops to garrisons", "DonateTroopsToGarrisons");
                if (Flag("AreNavalControlsVisible"))
                {
                    AddSwitch("HasFleetText", "Allow naval fleet", "HasFleet");
                }
            }

            // The wage and its limit close the column, under the switches.
            object? expense = ReflectionAccess.ReadProperty<object>(party, "ExpenseItem", log);
            if (Flag("ShouldPartyHaveExpense") && expense != null)
            {
                rows.Add(InfoRow(
                    () => Services.LabelValue.Join(
                        ClanText(expense, "TitleText", log) ?? "Party wage",
                        ClanText(expense, "CurrentWageOverLimitText", log) ?? string.Empty),
                    TooltipAt(expense, "CurrentWageTooltip", log),
                    "CurrentWageOverLimitText"));
                rows.Add(ClanWageLimitRow(expense, actionsReason, log));
            }

            // Change leader stands at the foot of the leader's figure, low on the panel's
            // left beside the column, so it comes last.
            if (Flag("IsChangeLeaderVisible"))
            {
                rows.Add(ClanButtonRow(
                    "ExecuteChangeLeader",
                    () => "Change leader",
                    () =>
                    {
                        select();
                        ReflectionAccess.InvokeParameterlessMethod(party, "ExecuteChangeLeader", log);
                    },
                    () => Flag("IsChangeLeaderEnabled"),
                    HintOf(party, "ChangeLeaderHint", log)));
            }

            return rows;
        }

        /// <summary>
        /// A party role row (ClanRoleItemVM). v1.5.7: EffectiveOwner is the party member
        /// VM itself (its Name), and an unassigned role is covered by the party leader —
        /// the sighted row shows the leader's portrait dimmed under a crown whose hover
        /// says "Party leader is default for unassigned roles" (prefab-verified). The row
        /// says it in words, "not assigned, Polmarc by default", which the owner kept
        /// (docs/DECISIONS.md, round 117). Space opens the game's card popup of candidates
        /// for the tab's SELECTED party (ClanPartiesVM.OnShowChangeRolePopup), so the party
        /// is selected first.
        /// </summary>
        private static PanelRow ClanRoleRow(object role, object identity, Action select, Services.LogService log)
        {
            // The row says its holder. The game fills the holder's effects on the role too,
            // but the screen shows them only on the candidate cards (no clan layout binds
            // AssignedMemberEffects, game version 1.5.7): the owner's ruling on Q4.
            string Text()
            {
                string name = ClanText(role, "Name", log) ?? "Role";
                string? holder = ClanText(role, "EffectiveOwner.Name", log);
                return holder == null
                    ? $"{name}: not assigned"
                    : ReflectionAccess.ReadProperty<bool>(role, "IsNotAssigned", log)
                        ? $"{name}: not assigned, {holder} by default"
                        : $"{name}: {holder}";
            }

            string? DisabledReason() => ReflectionAccess.ReadProperty<bool>(role, "IsEnabled", log)
                ? null
                : ClanText(role, "DisabledHint.HintText", log) ?? "This role cannot be changed.";

            // Round 91, the user's ask: Enter in the candidate popup says who now holds
            // the role — read after the close, when the game has assigned and refreshed it
            // (ClanPartiesVM.AssignHeroToRole refreshes every role before closing).
            string Outcome()
            {
                string name = ClanText(role, "Name", log) ?? "Role";
                string? holder = ClanText(role, "EffectiveOwner.Name", log);
                if (holder == null)
                {
                    return $"{name}: not assigned.";
                }

                return ReflectionAccess.ReadProperty<bool>(role, "IsNotAssigned", log)
                    ? $"{name}: not assigned, {holder} by default."
                    : $"{holder} assigned as {name}.";
            }

            return new PanelRow(
                Text,
                adjust: direction => direction < 0 ? null : DisabledReason() ?? "Space opens the candidates for this role.",
                activate: () =>
                {
                    select();
                    ReflectionAccess.InvokeParameterlessMethod(role, "ExecuteToggleRoleSelection", log);
                },
                disabled: () => !ReflectionAccess.ReadProperty<bool>(role, "IsEnabled", log),
                disabledReason: DisabledReason,
                popupOutcome: Outcome,
                item: ScreenRows.Details(() => ReflectionAccess.ReadProperty<bool>(role, "IsNotAssigned", log)
                    ? HintOf(role, "NotAssignedHint", log)()
                    : null),
                identity: identity);
        }

        /// <summary>
        /// The party wage limit (ClanFinanceExpenseItemVM): the sighted slider runs from
        /// MinWage to MaxWage (100 to 2,000) and applies as it moves (the CurrentWageLimit
        /// setter calls SetWagePaymentLimit — decompile-verified); the Unlimited checkbox
        /// lifts it. Left and Right move it by 50 — on this row Left changes the value
        /// rather than going back — and Space flips Unlimited. While the game locks the
        /// party's actions, the slider and the box are greyed out (both bind IsEnabled to
        /// the wage item's IsEnabled, v1.5.7): the row is disabled, and both arrows say why.
        /// </summary>
        private static PanelRow ClanWageLimitRow(object expense, Func<string?> lockedReason, Services.LogService log)
        {
            string Text() => Services.LabelValue.Join(
                ClanText(expense, "CurrentWageLimitText", log) ?? "Wage limit",
                ClanText(expense, "CurrentWageLimitValueText", log) ?? string.Empty);

            bool Locked() => !ReflectionAccess.ReadProperty<bool>(expense, "IsEnabled", log);

            return new PanelRow(
                Text,
                adjust: direction =>
                {
                    if (Locked())
                    {
                        return lockedReason();
                    }

                    if (ReflectionAccess.ReadProperty<bool>(expense, "IsUnlimitedWage", log))
                    {
                        return $"{Text()}. Space sets a limit.";
                    }

                    int current = ReflectionAccess.ReadProperty<int>(expense, "CurrentWageLimit", log);
                    int next = Math.Max(
                        ReflectionAccess.ReadProperty<int>(expense, "MinWage", log),
                        Math.Min(ReflectionAccess.ReadProperty<int>(expense, "MaxWage", log), current + (50 * Math.Sign(direction))));
                    if (next != current)
                    {
                        ReflectionAccess.WriteProperty(expense, "CurrentWageLimit", next, log);
                    }

                    return Text();
                },
                activateForResult: () =>
                {
                    bool unlimited = ReflectionAccess.ReadProperty<bool>(expense, "IsUnlimitedWage", log);
                    ReflectionAccess.WriteProperty(expense, "IsUnlimitedWage", !unlimited, log);
                    return Text();
                },
                disabled: Locked,
                disabledReason: lockedReason,
                item: ClanHint(Text, () => !Locked(), HintOf(expense, "WageLimitHint", log)),
                marks: RowMarks.Scale,
                identity: "CurrentWageLimit");
        }

        /// <summary>
        /// The fiefs tab's right panel for one town or castle (ClanSettlementItemVM,
        /// ClanFiefs prefab), in the screen's order (game version 1.5.7): the stats with
        /// their daily trends, the profit lines, the notables, the clan members there with
        /// Send members, the villages, then the governor and its button
        /// (ClanFiefsVM.ExecuteAssignGovernor acts on the CURRENT fief and opens the card
        /// popup of candidates; its label reads "Assign" or "Change"). Its names stand as on the
        /// kingdom screen, a heading and a row for each (round 166, the owner's word).
        /// </summary>
        private static List<PanelRow> ClanFiefPanel(
            object host, object fief, Pictures pictures, Action select, Services.LogService log)
        {
            string? Text(string path) => ClanText(fief, path, log);
            string? HostText(string path) => ClanText(host, path, log);

            var rows = new List<PanelRow>
            {
                InfoRow(() => Text("Name") ?? "Fief", BehindClanEntry(fief, ClanPanel.Fief, pictures, log), "Name"),
            };
            AddFiefStats(rows, fief, "ItemProperties", log);

            // The layout has a tooltip over each profit too, and the game leaves it empty
            // (ProfitStatItem prefab and ProfitItemPropertyVM, v1.5.7).
            List<PanelRow> profits = Placed(fief, "ProfitItemProperties", log)
                .Select(profit => InfoRow(
                    () => Services.LabelValue.Join(PanelText(profit.Entry, "Name", log), PanelText(profit.Entry, "ValueString", log)),
                    TooltipAt(profit.Entry, "Hint", log),
                    profit.Identity))
                .ToList();
            if (profits.Count > 0)
            {
                rows.Add(PanelTitle(() => HostText("ClanFiefs.ProfitText") ?? "Profit", identity: "ProfitText"));
                rows.AddRange(profits);
            }

            if (Text("TotalProfit.ValueString") != null)
            {
                rows.Add(InfoRow(
                    () => Services.LabelValue.Join(Text("TotalProfit.Name") ?? "Total", Text("TotalProfit.ValueString") ?? string.Empty),
                    TooltipAt(fief, "TotalProfit.Hint", log),
                    "TotalProfit"));
            }

            AddNames(rows, fief, "NotablesText", "Notables", Pictures.Person, pictures, log);
            AddNames(rows, fief, "MembersText", "Members", Pictures.Person, pictures, log);

            // Send members sits in the members' heading on the screen, which is drawn also where
            // nobody is there (ClanFiefs prefab, v1.5.7). It begins a part, and so does the
            // governor: the heading key comes to both from the names before them.
            rows.Add(ClanButtonRow(
                "ExecuteSendMembers",
                () => "Send members",
                () =>
                {
                    select();
                    ReflectionAccess.InvokeParameterlessMethod(fief, "ExecuteSendMembers", log);
                },
                () => ReflectionAccess.ReadProperty<bool>(fief, "IsSendMembersEnabled", log),
                HintOf(fief, "SendMembersHint", log)).Marked(RowMarks.SectionStart));
            AddNames(rows, fief, "VillagesText", "VillagesOwned", Pictures.ClansPlace, pictures, log);

            rows.Add(InfoRow(
                () => Services.LabelValue.Join(
                    HostText("ClanFiefs.GovernorText") ?? "Governor",
                    ReflectionAccess.ReadProperty<bool>(fief, "HasGovernor", log)
                        ? Text("Governor.NameText") ?? string.Empty
                        : HostText("ClanFiefs.NoGovernorText") ?? "none"),
                pictures.At(Pictures.Person, fief, "Governor"),
                "Governor").Marked(RowMarks.SectionStart));
            rows.Add(ClanButtonRow(
                "ExecuteAssignGovernor",
                () => HostText("ClanFiefs.GovernorActionText") ?? "Assign governor",
                () =>
                {
                    select();
                    ReflectionAccess.InvokeParameterlessMethod(
                        ReflectionAccess.ReadProperty<object>(host, "ClanFiefs", log), "ExecuteAssignGovernor", log);
                },
                () => ReflectionAccess.ReadProperty<bool>(host, "ClanFiefs.CanChangeGovernorOfCurrentFief", log),
                HintOf(host, "ClanFiefs.GovernorActionHint", log)));
            return rows;
        }

        /// <summary>
        /// The income tab's right panel for one workshop (ClanFinanceWorkshopItemVM,
        /// ClanIncomeWorkshop prefab), in the screen's order (game version 1.5.7): Manage
        /// beside the name, its stats, the warehouse checkbox and the share of output it
        /// stores (the game's own selector; on this row Left and Right change the share),
        /// the warehouse capacity, then the inputs and outputs, each with how many of them
        /// the warehouse holds.
        /// </summary>
        private static List<PanelRow> ClanWorkshopPanel(object workshop, Pictures pictures, Action select, Services.LogService log)
        {
            string? Text(string path) => ClanText(workshop, path, log);

            var rows = new List<PanelRow>
            {
                InfoRow(
                    () => JoinDistinct(Text("Name") ?? "Workshop", Text("Location"), Text("IncomeValueText")),
                    BehindClanEntry(workshop, ClanPanel.Workshop, pictures, log),
                    "Name"),
                ClanButtonRow(
                    "ExecuteManageWorkshop",
                    () => Text("ManageWorkshopHint.HintText") ?? "Manage workshop",
                    () =>
                    {
                        select();
                        ReflectionAccess.InvokeParameterlessMethod(workshop, "ExecuteManageWorkshop", log);
                    },
                    null,
                    HintOf(workshop, "ManageWorkshopHint", log)),
            };
            AddClanPropertyRows(rows, workshop, log);

            if (Text("UseWarehouseAsInputText") != null)
            {
                rows.Add(ClanSwitchRow(
                    "ReceiveInputFromWarehouse",
                    () => Text("UseWarehouseAsInputText") ?? "Use the warehouse for inputs",
                    () => ReflectionAccess.ReadProperty<bool>(workshop, "ReceiveInputFromWarehouse", log),
                    () => ReflectionAccess.InvokeParameterlessMethod(workshop, "ExecuteToggleWarehouseUsage", log),
                    null,
                    null,
                    HintOf(workshop, "UseWarehouseAsInputHint", log)));
            }

            object? selector = ReflectionAccess.ReadProperty<object>(workshop, "WarehousePercentageSelector", log);
            if (selector != null)
            {
                string ShareText() => Services.LabelValue.Join(
                    Text("StoreOutputPercentageText") ?? "Output stored",
                    ClanText(selector, "SelectedItem.StringItem", log) ?? string.Empty);
                rows.Add(new PanelRow(
                    ShareText,
                    adjust: direction =>
                    {
                        ReflectionAccess.InvokeParameterlessMethod(
                            selector, direction > 0 ? "ExecuteSelectNextItem" : "ExecuteSelectPreviousItem", log);
                        return ShareText();
                    },
                    refusal: () => "Left and Right change the share.",
                    item: ClanHint(ShareText, null, HintOf(workshop, "StoreOutputPercentageHint", log)),
                    identity: "WarehousePercentageSelector"));
            }

            if (Text("WarehouseCapacityValue") != null)
            {
                rows.Add(InfoRow(
                    () => Services.LabelValue.Join(Text("WarehouseCapacityText") ?? "Warehouse capacity", Text("WarehouseCapacityValue") ?? string.Empty),
                    identity: "WarehouseCapacityValue"));
            }

            // Each line of goods ends with a warehouse icon and how many of them the warehouse
            // holds; over the number stands what comes and goes a day (ClanIncomeWorkshop prefab,
            // game version 1.5.7).
            void AddGoods(string labelProperty, string fallback, string productsProperty, string amountProperty, string tooltipProperty)
            {
                if (Text(productsProperty) != null)
                {
                    rows.Add(InfoRow(
                        () => Services.LabelValue.Join(Text(labelProperty) ?? fallback, Text(productsProperty) ?? string.Empty)
                            + $", warehouse {ReflectionAccess.ReadProperty<int>(workshop, amountProperty, log)}",
                        TooltipAt(workshop, tooltipProperty, log),
                        productsProperty));
                }
            }

            AddGoods("InputsText", "Inputs", "InputProducts", "WarehouseInputAmount", "InputWarehouseCountsTooltip");
            AddGoods("OutputsText", "Outputs", "OutputProducts", "WarehouseOutputAmount", "OutputWarehouseCountsTooltip");
            return rows;
        }

        /// <summary>The income tab's right panel for one alley (ClanFinanceAlleyItemVM): its stats, then Manage.</summary>
        private static List<PanelRow> ClanAlleyPanel(object alley, Pictures pictures, Action select, Services.LogService log)
        {
            var rows = new List<PanelRow>
            {
                InfoRow(
                    () => JoinDistinct(ClanText(alley, "Name", log) ?? "Alley", ClanText(alley, "Location", log), ClanText(alley, "IncomeText", log)),
                    BehindClanEntry(alley, ClanPanel.Alley, pictures, log),
                    "Name"),
            };
            AddClanPropertyRows(rows, alley, log);
            rows.Add(ClanButtonRow(
                "ExecuteManageAlley",
                () => "Manage alley",
                () =>
                {
                    select();
                    ReflectionAccess.InvokeParameterlessMethod(alley, "ExecuteManageAlley", log);
                },
                null,
                HintOf(alley, "ManageAlleyHint", log)));
            return rows;
        }

        /// <summary>
        /// The income tab's right panel for one supporter group (ClanSupporterGroupVM,
        /// ClanSupporters prefab): its title ("Influential Supporters (2)"; the total stands
        /// on the list's row), its influence bonus and its members.
        /// </summary>
        private static List<PanelRow> ClanSupportersPanel(object group, Pictures pictures, Services.LogService log)
        {
            var rows = new List<PanelRow>
            {
                InfoRow(() => ClanText(group, "TitleText", log) ?? ClanText(group, "Name", log) ?? "Supporters", identity: "TitleText"),
            };
            AddLine(rows, group, "InfluenceBonusDescription", log);
            rows.AddRange(Placed(group, "Supporters", log).Select(supporter => InfoRow(
                () => ClanText(supporter.Entry, Pictures.ClansSupporter.Name, log) ?? "Supporter",
                pictures.Of(Pictures.ClansSupporter, supporter.Entry),
                supporter.Identity)));
            return rows;
        }

        /// <summary>An income item's stat lines (SelectableItemPropertyVM: Name and Value), with what the mouse shows over one.</summary>
        private static void AddClanPropertyRows(List<PanelRow> rows, object item, Services.LogService log)
        {
            rows.AddRange(Placed(item, "ItemProperties", log).Select(property => InfoRow(
                () => Services.LabelValue.Join(PanelText(property.Entry, "Name", log), PanelText(property.Entry, "Value", log))
                    + ClanWarning(property.Entry, log),
                TooltipAt(property.Entry, "Hint", log),
                property.Identity)));
        }

        /// <summary>
        /// ", warning" after a value the game draws in its warning colour
        /// (SelectableItemPropertyVM.IsWarning): a town's loyalty below the line where
        /// rebellion starts, a halted workshop, a workshop's capital below its low limit
        /// (game version 1.5.7).
        /// </summary>
        private static string ClanWarning(object property, Services.LogService log) =>
            WarningWord(ReflectionAccess.ReadProperty<bool>(property, "IsWarning", log));

        /// <summary>
        /// A fief's stats as one template shows them on the clan screen and the kingdom screen
        /// (StatItem, read from the screens' prefabs, v1.5.7), as StatText words them. Period reads
        /// what a number is made of, which the mouse shows over it.
        /// </summary>
        private static void AddFiefStats(List<PanelRow> rows, object target, string listPath, Services.LogService log) =>
            rows.AddRange(Placed(target, listPath, log).Select(property => InfoRow(
                () => StatText(
                    ClanText(property.Entry, "Name", log) ?? string.Empty,
                    ClanText(property.Entry, "Value", log) ?? string.Empty,
                    ReflectionAccess.ReadProperty<int>(property.Entry, "ChangeAmount", log),
                    ReflectionAccess.ReadProperty<bool>(property.Entry, "IsWarning", log)),
                TooltipAt(property.Entry, "Hint", log),
                property.Identity)));
    }
}
