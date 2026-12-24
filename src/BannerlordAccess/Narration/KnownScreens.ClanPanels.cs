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
    /// texts (docs/DECISIONS.md, round 117); their hover text is the disabled reason.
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
                ClanPanel.Member => ClanMemberPanel(host, item, select, log),
                ClanPanel.Party => ClanPartyPanel(item, select, log),
                ClanPanel.Fief => ClanFiefPanel(host, item, pictures, select, log),
                ClanPanel.Workshop => ClanWorkshopPanel(item, select, log),
                ClanPanel.Alley => ClanAlleyPanel(item, select, log),
                _ => ClanSupportersPanel(item, log),
            };
            return rows.ConvertAll(row => row.Adjusted(
                direction => row.Adjust?.Invoke(direction) ?? (direction < 0 ? back() : null)));
        }

        /// <summary>A panel button: Space acts (after selecting the panel's row); a disabled one speaks the game's reason.</summary>
        private static PanelRow ClanButtonRow(
            string identity, Func<string> label, Action act, Func<bool>? enabled, Func<string?>? reason, Func<object?>? item = null) =>
            new PanelRow(
                label,
                activate: act,
                disabled: enabled == null ? null : () => !enabled(),
                disabledReason: reason,
                item: item,
                identity: identity);

        /// <summary>
        /// A checkbox of the panel, read "label: on" or "label: off"; Space flips it through
        /// the game's own setter or toggle method and speaks the new state.
        /// </summary>
        private static PanelRow ClanSwitchRow(
            string identity, Func<string> label, Func<bool> isOn, Action flip, Func<bool>? enabled, Func<string?>? reason)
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
        /// ClanMembers prefab): name with the relation, governorship and pregnancy marks,
        /// the location, the buttons the game shows for them — Talk (in your party), Recall
        /// (elsewhere), Show on map (a position the map can show), Change name (family
        /// members) — then the traits and the skills.
        /// </summary>
        private static List<PanelRow> ClanMemberPanel(
            object host, object member, Action select, Services.LogService log)
        {
            string? Text(string path) => ClanText(member, path, log);
            bool Flag(string path) => ReflectionAccess.ReadProperty<bool>(member, path, log);
            // Ctrl+Period opens their hero page from any row.
            Func<object?> owner = ScreenRows.Details(
                () => null, () => ReflectionAccess.ReadProperty<string>(member, Pictures.ClansMember.Page, log));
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
                        Text("GovernorOfText"),
                        Flag("IsPregnant") ? Text("PregnantHint.HintText") ?? "pregnant" : null),
                    owner,
                    "Name"),
            };

            if (Text("LocationText") != null)
            {
                rows.Add(InfoRow(() => Text("LocationText") ?? string.Empty, owner, "LocationText"));
            }

            if (Flag("IsTalkVisible"))
            {
                rows.Add(ClanButtonRow("ExecuteTalk", () => "Talk", () => Act("ExecuteTalk"),
                    () => Flag("IsTalkEnabled"), () => Text("TalkHint.HintText"), owner));
            }

            if (Flag("IsRecallVisible"))
            {
                rows.Add(ClanButtonRow("ExecuteRecall", () => "Recall to your party", () => Act("ExecuteRecall"),
                    () => Flag("IsRecallEnabled"), () => Text("RecallHint.HintText"), owner));
            }

            if (Flag("CanShowLocationOfHero"))
            {
                rows.Add(ClanButtonRow("ExecuteShowOnMap", () => "Show on map", () => Act("ExecuteShowOnMap"), null, null, owner));
            }

            if (Flag("IsFamilyMember"))
            {
                rows.Add(ClanButtonRow("ExecuteRename", () => "Change name", () => Act("ExecuteRename"), null, null, owner));
            }

            List<PanelRow> traits = Placed(member, "Traits", log)
                .Select(trait => InfoRow(() => SkillsAndTraits.TraitInFull(trait.Entry, log), owner, trait.Identity)).ToList();
            string traitsLabel = ClanText(host, "ClanMembers.TraitsText", log) ?? "Traits";
            rows.Add(PanelTitle(() => traits.Count == 0 ? $"{traitsLabel}, none" : traitsLabel, owner, "TraitsText"));
            rows.AddRange(traits);

            rows.Add(PanelTitle(() => ClanText(host, "ClanMembers.SkillsText", log) ?? "Skills", owner, "SkillsText"));
            rows.AddRange(Placed(member, "Skills", log)
                .Select(skill => InfoRow(() => SkillsAndTraits.Skill(skill.Entry, log), owner, skill.Identity)));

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
        private static List<PanelRow> ClanPartyPanel(object party, Action select, Services.LogService log)
        {
            string? Text(string path) => ClanText(party, path, log);
            bool Flag(string path) => ReflectionAccess.ReadProperty<bool>(party, path, log);
            int Count(string path) => ReflectionAccess.ReadProperty<int>(party, path, log);

            var rows = new List<PanelRow>
            {
                InfoRow(
                    () => JoinDistinct(
                        Text("Name") ?? "Party",
                        Text("PartySizeText"),
                        Flag("IsInArmy") ? Text("InArmyText") : null,
                        Flag("IsDisbanding") ? Text("DisbandingText") : null),
                    identity: "Name"),
                InfoRow(
                    () => $"Infantry {Count("InfantryCount")}, Ranged {Count("RangedCount")}, "
                        + $"Cavalry {Count("CavalryCount")}, Horse archers {Count("HorseArcherCount")}",
                    identity: "InfantryCount"),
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
            void AddSwitch(string labelProperty, string fallback, string valueProperty)
            {
                rows.Add(ClanSwitchRow(
                    valueProperty,
                    () => Text(labelProperty) ?? fallback,
                    () => Flag(valueProperty),
                    () => ReflectionAccess.WriteProperty(party, valueProperty, !Flag(valueProperty), log),
                    actionsEnabled,
                    actionsReason));
            }

            if (Flag("IsAutoRecruitmentVisible"))
            {
                AddSwitch("AutoRecruitmentText", "Auto recruitment", "AutoRecruitmentValue");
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
                    identity: "CurrentWageOverLimitText"));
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
                    () => Text("ChangeLeaderHint.HintText")));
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
                InfoRow(() => Text("Name") ?? "Fief", identity: "Name"),
            };
            rows.AddRange(Placed(fief, "ItemProperties", log)
                .Select(property => InfoRow(() => FiefStatText(property.Entry, log), identity: property.Identity)));

            List<PanelRow> profits = Placed(fief, "ProfitItemProperties", log)
                .Select(profit => InfoRow(
                    () => Services.LabelValue.Join(PanelText(profit.Entry, "Name", log), PanelText(profit.Entry, "ValueString", log)),
                    identity: profit.Identity))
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
                    identity: "TotalProfit"));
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
                () => Text("SendMembersHint.HintText")).Marked(RowMarks.SectionStart));
            AddNames(rows, fief, "VillagesText", "VillagesOwned", Pictures.ClansPlace, pictures, log);

            rows.Add(InfoRow(
                () => Services.LabelValue.Join(
                    HostText("ClanFiefs.GovernorText") ?? "Governor",
                    ReflectionAccess.ReadProperty<bool>(fief, "HasGovernor", log)
                        ? Text("Governor.NameText") ?? string.Empty
                        : HostText("ClanFiefs.NoGovernorText") ?? "none"),
                identity: "Governor").Marked(RowMarks.SectionStart));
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
                () => HostText("ClanFiefs.GovernorActionHint.HintText")));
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
        private static List<PanelRow> ClanWorkshopPanel(object workshop, Action select, Services.LogService log)
        {
            string? Text(string path) => ClanText(workshop, path, log);

            var rows = new List<PanelRow>
            {
                InfoRow(() => JoinDistinct(Text("Name") ?? "Workshop", Text("Location"), Text("IncomeValueText")), identity: "Name"),
                ClanButtonRow(
                    "ExecuteManageWorkshop",
                    () => Text("ManageWorkshopHint.HintText") ?? "Manage workshop",
                    () =>
                    {
                        select();
                        ReflectionAccess.InvokeParameterlessMethod(workshop, "ExecuteManageWorkshop", log);
                    },
                    null,
                    null),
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
                    null));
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
                    identity: "WarehousePercentageSelector"));
            }

            if (Text("WarehouseCapacityValue") != null)
            {
                rows.Add(InfoRow(
                    () => Services.LabelValue.Join(Text("WarehouseCapacityText") ?? "Warehouse capacity", Text("WarehouseCapacityValue") ?? string.Empty),
                    identity: "WarehouseCapacityValue"));
            }

            // Each line of goods ends with a warehouse icon and how many of them the
            // warehouse holds (ClanIncomeWorkshop prefab, game version 1.5.7).
            void AddGoods(string labelProperty, string fallback, string productsProperty, string amountProperty)
            {
                if (Text(productsProperty) != null)
                {
                    rows.Add(InfoRow(
                        () => Services.LabelValue.Join(Text(labelProperty) ?? fallback, Text(productsProperty) ?? string.Empty)
                            + $", warehouse {ReflectionAccess.ReadProperty<int>(workshop, amountProperty, log)}",
                        identity: productsProperty));
                }
            }

            AddGoods("InputsText", "Inputs", "InputProducts", "WarehouseInputAmount");
            AddGoods("OutputsText", "Outputs", "OutputProducts", "WarehouseOutputAmount");
            return rows;
        }

        /// <summary>The income tab's right panel for one alley (ClanFinanceAlleyItemVM): its stats, then Manage.</summary>
        private static List<PanelRow> ClanAlleyPanel(object alley, Action select, Services.LogService log)
        {
            var rows = new List<PanelRow>
            {
                InfoRow(
                    () => JoinDistinct(ClanText(alley, "Name", log) ?? "Alley", ClanText(alley, "Location", log), ClanText(alley, "IncomeText", log)),
                    identity: "Name"),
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
                null));
            return rows;
        }

        /// <summary>
        /// The income tab's right panel for one supporter group (ClanSupporterGroupVM,
        /// ClanSupporters prefab): its title ("Influential Supporters (2)"; the total stands
        /// on the list's row), its influence bonus and its members.
        /// </summary>
        private static List<PanelRow> ClanSupportersPanel(object group, Services.LogService log)
        {
            var rows = new List<PanelRow>
            {
                InfoRow(() => ClanText(group, "TitleText", log) ?? ClanText(group, "Name", log) ?? "Supporters", identity: "TitleText"),
            };
            AddLine(rows, group, "InfluenceBonusDescription", log);
            rows.AddRange(Placed(group, "Supporters", log)
                .Select(supporter => InfoRow(() => ClanText(supporter.Entry, "Hero.NameText", log) ?? "Supporter", identity: supporter.Identity)));
            return rows;
        }

        /// <summary>An income item's stat lines (SelectableItemPropertyVM: Name and Value).</summary>
        private static void AddClanPropertyRows(List<PanelRow> rows, object item, Services.LogService log)
        {
            rows.AddRange(Placed(item, "ItemProperties", log).Select(property => InfoRow(
                () => Services.LabelValue.Join(PanelText(property.Entry, "Name", log), PanelText(property.Entry, "Value", log))
                    + ClanWarning(property.Entry, log),
                identity: property.Identity)));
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
        /// A fief's stat as one template shows it on the clan screen and the kingdom screen
        /// (StatItem, read from the screen's prefabs, v1.5.7), as StatText words it.
        /// </summary>
        private static string FiefStatText(object property, Services.LogService log) =>
            StatText(
                ClanText(property, "Name", log) ?? string.Empty,
                ClanText(property, "Value", log) ?? string.Empty,
                ReflectionAccess.ReadProperty<int>(property, "ChangeAmount", log),
                ReflectionAccess.ReadProperty<bool>(property, "IsWarning", log));
    }
}
