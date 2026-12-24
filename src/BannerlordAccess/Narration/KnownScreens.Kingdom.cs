using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// The kingdom screen with its category row, per-tab actions, election and gift-fief popups, and army management.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// The kingdom screen's five categories in the game's own index order
        /// (KingdomManagementVM.SetSelectedCategory, read from the game's code, v1.5.7):
        /// label property on the host, the tab child VM's Show path, and the mod's name for
        /// the tab where its label is not read. The game sets each label from its own word
        /// for the tab (KingdomManagementVM.RefreshValues, v1.5.7), and the mod's names are
        /// those words.
        /// </summary>
        private static readonly (string LabelProperty, string ShowPath, Func<string> Fallback)[] KingdomTabs =
        {
            ("ClansText", "Clan.Show", Services.FallbackNames.Clans),
            ("FiefsText", "Settlement.Show", Services.FallbackNames.Fiefs),
            ("PoliciesText", "Policy.Show", Services.FallbackNames.Policies),
            ("ArmiesText", "Army.Show", Services.FallbackNames.Armies),
            ("DiplomacyText", "Diplomacy.Show", Services.FallbackNames.Diplomacy),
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

            // The game always shows one tab, and opens on the one shown last; for a tab it
            // cannot open it falls back to the first (KingdomManagementVM, read from the
            // game's code, v1.5.7). So does the mod, should no tab read as shown.
            return 0;
        }

        /// <summary>A tab's name: the game's label, or the mod's word where the game leaves it empty.</summary>
        private static string KingdomTabName(object viewModel, int tab, Services.LogService log)
        {
            string? label = ReflectionAccess.ReadProperty<string>(viewModel, KingdomTabs[tab].LabelProperty, log);
            return string.IsNullOrEmpty(label) ? KingdomTabs[tab].Fallback() : label!;
        }

        private static string ComposeKingdomTab(object viewModel, Services.LogService log)
        {
            int active = ActiveKingdomTab(viewModel, log);
            return TabWords.Tab(KingdomTabName(viewModel, active, log), active + 1, KingdomTabs.Length);
        }

        // ---- The rows of a panel, shared by the kingdom screen's panels and the election popup's ----
        //
        // Every row of these two lists says which one it is (PanelRow.Identity), by what it reads or
        // runs in the game. The game makes the panels anew, at Support and after every vote
        // (KingdomClanVM and KingdomManagementVM.OnRefresh, read from the game's code, v1.5.7): the
        // cursor then stays on its row, whatever has come in above it.

        /// <summary>A line of a panel to hear, with nothing to press: Space says so.</summary>
        /// <param name="behind">What Period and Ctrl plus Period find behind it; left out, there is nothing.</param>
        /// <param name="identity">Which row it is, in a list whose rows say so.</param>
        private static PanelRow InfoRow(Func<string> text, Func<object?>? behind = null, object? identity = null) =>
            new PanelRow(text, refusal: () => NoActionHere, item: behind, identity: identity);

        /// <summary>The title of a panel: a stop for the heading key. The parameters are those of <see cref="InfoRow"/>.</summary>
        private static PanelRow PanelTitle(Func<string> text, Func<object?>? behind = null, object? identity = null) =>
            InfoRow(text, behind, identity).Marked(RowMarks.Heading);

        /// <summary>
        /// The entries of a list of the game's, each with its place there. The place says which row
        /// it is where the game makes the entries anew and nothing in one lasts, as with a panel's
        /// numbers and bars, whose order is fixed.
        /// </summary>
        private static IEnumerable<(object Entry, object Identity)> Placed(object target, string listPath, Services.LogService log) =>
            ReflectionAccess.ReadList(target, listPath, log).Select((entry, place) => (entry, (object)(listPath, place)));

        /// <summary>A text of the game's on a panel, trimmed: empty where the game gives none.</summary>
        private static string PanelText(object? target, string path, Services.LogService log) =>
            ClanText(target, path, log) ?? string.Empty;

        /// <summary>A line of the game's text on a panel, where the game gives one.</summary>
        /// <param name="identity">Which row it is; left out, the one that reads this text.</param>
        private static void AddLine(List<PanelRow> rows, object? target, string path, Services.LogService log, object? identity = null)
        {
            if (PanelText(target, path, log).Length > 0)
            {
                rows.Add(InfoRow(() => PanelText(target, path, log), identity: identity ?? path));
            }
        }

        /// <summary>The names of a list of the game's under a title on its panel, as a clan's members (AddPictures).</summary>
        private static void AddNames(
            List<PanelRow> rows, object target, string labelPath, string listPath, Pictures.Kind kind, Pictures pictures,
            Services.LogService log) =>
            AddPictures(rows, target, labelPath, ReflectionAccess.ReadList(target, listPath, log), kind, pictures, log);

        /// <summary>
        /// Several pictures under one title of the game's, each with its name (round 165, the
        /// owner's answer to Q126): the title is a heading, and each name under it a row of its own,
        /// in the screen's order, with the tooltip and the page of its picture behind it. It is so
        /// for one name as well, so that a panel has the same shape whatever stands in it. Without a
        /// name there is no title. What stands behind a list of names begins a part
        /// (RowMarks.SectionStart), so that the heading key passes over them all.
        /// </summary>
        private static void AddPictures(
            List<PanelRow> rows, object target, string labelPath, IEnumerable<object?> shown, Pictures.Kind kind, Pictures pictures,
            Services.LogService log)
        {
            // A row is told by who or what is in its picture: the game makes the pictures anew.
            List<PanelRow> names = shown.OfType<object>()
                .Where(picture => PanelText(picture, kind.Name, log).Length > 0)
                .Select(picture => InfoRow(
                    () => PanelText(picture, kind.Name, log),
                    pictures.Of(kind, picture),
                    ReflectionAccess.ReadProperty<object>(picture, kind.Thing, log)))
                .ToList();
            if (names.Count > 0)
            {
                rows.Add(NamesTitle(target, labelPath, log));
                rows.AddRange(names);
            }
        }

        /// <summary>The title over names that have a row each: a heading, without the colon that a label can end in.</summary>
        private static PanelRow NamesTitle(object target, string labelPath, Services.LogService log) =>
            PanelTitle(() => Services.LabelValue.Join(PanelText(target, labelPath, log), null), identity: labelPath);

        /// <summary>
        /// A policy's panel, as the kingdom screen's Policies tab and the election popup both
        /// show it: the policy's name as the panel's title, its description, then its effects,
        /// one to a line (PoliciesPanel and PolicyDecisionPanel, read from the game's files,
        /// v1.5.7). The two view models keep the same texts under names of their own. A line the
        /// game leaves empty is left out: a row that says nothing tells the player nothing.
        /// </summary>
        private static void AddPolicyPanel(
            List<PanelRow> rows, object target, string namePath, string descriptionPath, string effectsPath,
            Services.LogService log)
        {
            rows.Add(PanelTitle(() => PanelText(target, namePath, log), identity: namePath));
            AddLine(rows, target, descriptionPath, log);
            foreach ((object effect, object identity) in Placed(target, effectsPath, log))
            {
                AddLine(rows, effect, "Text", log, identity);
            }
        }

        /// <summary>
        /// A bar that compares two kingdoms: its title, then the number at either end of it, each
        /// by the kingdom on its side, as in "Strength: Vlandia 5200, Battania 4100". The owner kept
        /// the kingdoms' names on the bars (round 118). Some bars have a tooltip over either end,
        /// which Period reads one after the other (round 164): the towns and the castles of a
        /// kingdom at peace by name, and what makes up the progress of a war
        /// (KingdomTruceItemVM, KingdomWarItemVM and MakePeaceDecisionItemVM, read from the game's code, v1.5.7).
        /// </summary>
        private static PanelRow ComparedStatRow(object stat, object identity, Func<string> side1, Func<string> side2, Services.LogService log)
        {
            string? Over(string end) => TooltipReader.ReadBasicTooltip(ReflectionAccess.ReadProperty<object>(stat, end, log), log);

            return InfoRow(
                () => Services.LabelValue.Join(
                    PanelText(stat, "Name", log),
                    $"{side1()} {ReflectionAccess.ReadProperty<int>(stat, "Faction1Value", log)}, "
                        + $"{side2()} {ReflectionAccess.ReadProperty<int>(stat, "Faction2Value", log)}"),
                ScreenRows.Details(() => TooltipReader.Together(new[] { Over("Faction1Hint"), Over("Faction2Hint") })),
                identity);
        }

        /// <summary>
        /// A kingdom's other wars, trade agreements or alliances, each a banner named on hover,
        /// under the icon that tells which, as in "Battania, At War: Sturgia" (round 118).
        /// </summary>
        private static string OtherFactionsText(
            string kingdom, string relation, object owner, string listPath, Services.LogService log) =>
            $"{kingdom}, " + Services.LabelValue.Join(relation, ClanNames(owner, listPath, "Hint.HintText", log));

        /// <summary>
        /// The kingdom screen (movie 'KingdomManagement', K on the map). Row one is the
        /// category row (the facegen pattern): Left/Right on it, or Tab anywhere,
        /// switch the game's own five categories, and the rows below re-read the active
        /// tab live. The tab's list is one selector (round 158, the owner's wish), whose choice
        /// is the game's, so the panel and the action rows under it always belong to the entry
        /// it names, with the game's own gates and hover reasons. Its tests hold the names it
        /// reads to the game's types, v1.5.7, through fakes that the contract test checks.
        /// What the mouse shows over its pictures, its numbers and its bars stands behind the rows
        /// that name them (round 164). The hovers of its banners and its icons are names, which
        /// the rows say, and those of its buttons are reasons, which they say too.
        /// </summary>
        private static ListSource? CreateKingdomSource(object viewModel, Pictures pictures, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            int Int(object? target, string property) =>
                ReflectionAccess.ReadProperty<int>(target, property, log);

            // Trimmed: some of the game's texts end with a space, such as the clan
            // tier's "Clan Tier: {TIER} " (read from the game's strings, v1.5.7),
            // which would stand before the comma that follows.
            void AddPart(List<string> parts, string value)
            {
                string part = value.Trim();
                if (part.Length > 0)
                {
                    parts.Add(part);
                }
            }

            string Join(List<string> parts) => string.Join(", ", parts);

            // The list of the tab shown as one selector, named by the tab, with the screen's
            // words while the game has chosen no entry.
            void AddSelector(List<PanelRow> rows, object tab, params ListSelector.Part[] parts) =>
                new ListSelector(
                    () => KingdomTabName(viewModel, ActiveKingdomTab(viewModel, log), log),
                    () => Text(tab, "NoItemSelectedText"),
                    log,
                    parts).AddTo(rows, identity: "list");

            // A list's heading with its count, as the game writes it: "Active Policies (1)".
            Func<string> CountedHeading(object tab, string labelProperty, string countProperty) =>
                () => $"{Text(tab, labelProperty)} {Text(tab, countProperty)}".Trim();

            // The selected entry's panel and its buttons, shown while the game holds an
            // entry as selected; in their place the screen's words, as "No Clan Selected"
            // (KingdomCategoryVM and the tabs' prefabs, read from the game's code and the
            // screen's prefabs, v1.5.7): the owner's answer to Q44.
            void AddSelectedPanel(List<PanelRow> rows, object tab, Action addPanel)
            {
                if (ReflectionAccess.ReadProperty<bool>(tab, "IsAcceptableItemSelected", log))
                {
                    addPanel();
                }
                else
                {
                    rows.Add(InfoRow(() => Text(tab, "NoItemSelectedText"), identity: "NoItemSelectedText"));
                }
            }

            PanelRow ActionRow(
                string identity, object target, string label, string method, string enabledProperty, string reasonPath)
            {
                return new PanelRow(
                    identity: identity,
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

                AddSelector(rows, tab, new ListSelector.Part(() => ReflectionAccess.ReadList(tab, "Clans", log), ClanWords));
                AddSelectedPanel(rows, tab, () =>
                {
                    // The selected clan's panel, in the screen's order (ClansPanel, read from
                    // the screen's prefab, v1.5.7): its name with its tier, its members and
                    // its fiefs, then Support and Expel. The owner's answer to Q42.
                    rows.Add(PanelTitle(() =>
                    {
                        var parts = new List<string> { Text(tab, "CurrentSelectedClan.Name") };
                        AddPart(parts, Text(tab, "CurrentSelectedClan.TierText"));
                        return Join(parts);
                    }, identity: "CurrentSelectedClan.Name"));
                    AddNames(rows, tab, "MembersText", "CurrentSelectedClan.Members", Pictures.Person, pictures, log);
                    AddNames(rows, tab, "FiefsText", "CurrentSelectedClan.Fiefs", Pictures.ClansFief, pictures, log);
                    rows.Add(new PanelRow(
                        identity: "ExecuteSupport",
                        marks: RowMarks.SectionStart,
                        text: () => $"{Text(tab, "SupportText")} {Text(tab, "CurrentSelectedClan.Name")}: "
                            + $"costs {Int(tab, "SupportCost")} influence. {Text(tab, "SupportActionExplanationText")}",
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteSupport", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanSupportCurrentClan", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "SupportHint.HintText", log)));
                    rows.Add(new PanelRow(
                        identity: "ExecuteExpelCurrentClan",
                        text: () => $"{Text(tab, "ExpelActionText")}: expel {Text(tab, "CurrentSelectedClan.Name")}, "
                            + $"costs {Int(tab, "ExpelCost")} influence. {Text(tab, "ExpelActionExplanationText")}",
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteExpelCurrentClan", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanExpelCurrentClan", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "ExpelHint.HintText", log)));
                });
            }

            string ClanWords(object clan)
            {
                var parts = new List<string> { Text(clan, "Name") };

                // ClanType (KingdomClanItemVM.Refresh, read from the game's code, v1.5.7):
                // 1 ruling, 2 mercenary.
                int clanType = Int(clan, "ClanType");
                if (clanType == 1)
                {
                    parts.Add("ruling clan");
                }
                else if (clanType == 2)
                {
                    parts.Add("mercenary");
                }

                // The screen's columns, in their order: Influence, Members, Fiefs (ClanTuple,
                // read from the screen's prefabs, v1.5.7). The gift popup shows the same row and
                // reads it alike. The tier is the panel's (Q42).
                parts.Add($"influence {Int(clan, "Influence")}");
                parts.Add($"members {Int(clan, "NumOfMembers")}");
                parts.Add($"fiefs {Int(clan, "NumOfFiefs")}");
                return Join(parts);
            }

            void AddFiefRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Settlement", log);
                if (tab == null)
                {
                    return;
                }

                // The row's picture is the fief's; the owner's portrait on it is the panel's too.
                AddSelector(rows, tab, new ListSelector.Part(
                    () => ReflectionAccess.ReadList(tab, "Settlements", log),
                    FiefWords,
                    behind: fief => pictures.Of(Pictures.KingdomsFief, fief)()));
                AddSelectedPanel(rows, tab, () =>
                {
                    // The selected fief's panel, in the screen's order (FiefsPanel, read from
                    // the screen's prefab, v1.5.7): its name, its owner by the list's column
                    // word, its stats as the clan screen reads them, its villages, then the
                    // action. The owner's answer to Q42.
                    rows.Add(PanelTitle(
                        () => Text(tab, "CurrentSelectedSettlement.Name"),
                        pictures.At(Pictures.KingdomsFief, tab, "CurrentSelectedSettlement"),
                        "CurrentSelectedSettlement"));
                    rows.Add(InfoRow(
                        () => Services.LabelValue.Join(Text(tab, "OwnerText"), Text(tab, "CurrentSelectedSettlement.Owner.NameText")),
                        pictures.At(Pictures.Person, tab, "CurrentSelectedSettlement.Owner"),
                        "CurrentSelectedSettlement.Owner"));
                    foreach ((object property, object identity) in Placed(tab, "CurrentSelectedSettlement.ItemProperties", log))
                    {
                        rows.Add(InfoRow(
                            () => FiefStatText(property, log),
                            ScreenRows.Details(() => TooltipReader.ReadBasicTooltip(
                                ReflectionAccess.ReadProperty<object>(property, "Hint", log), log)),
                            identity));
                    }

                    AddNames(rows, tab, "VillagesText", "CurrentSelectedSettlement.Villages", Pictures.FiefsVillage, pictures, log);
                    rows.Add(new PanelRow(
                        identity: "ExecuteAnnex",
                        marks: RowMarks.SectionStart,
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
                });
            }

            string FiefWords(object fief)
            {
                var parts = new List<string> { Text(fief, "Name") };
                string owner = Text(fief, "Owner.NameText");
                if (owner.Length > 0)
                {
                    parts.Add($"owner {owner}");
                }

                // The row's two numbers, as the screen's row shows them. The view model's
                // Garrison, Militia and GovernorName are never filled (KingdomSettlementItemVM,
                // read from the game's code, v1.5.7): Defenders holds the garrison's men, or a
                // village's militia. The row's box for villages is bound to a number the view
                // model does not have, so it shows none (FiefTuple, read from the screen's
                // prefab, v1.5.7): the panel names them.
                parts.Add($"prosperity {Int(fief, "Prosperity")}");
                parts.Add($"defenders {Int(fief, "Defenders")}");
                return Join(parts);
            }

            void AddPolicyRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Policy", log);
                if (tab == null)
                {
                    return;
                }

                // Both lists in one walk, each named by its heading with its count, in the
                // screen's order, one under the other (PoliciesPanel, read from the screen's
                // prefab, v1.5.7): the owner's answer to Q39. A row of the screen's shows the
                // policy's name alone; the rest is the panel's (Q42). The selector also says what
                // the policy is, by the owner's ruling of round 152: a policy could not explain
                // itself on the way through the list.
                ListSelector.Part Policies(string label, string count, Func<List<object>> policies) => new ListSelector.Part(
                    policies,
                    policy => Text(policy, "Name"),
                    CountedHeading(tab, label, count),
                    policy => Text(policy, "Explanation"));

                AddSelector(
                    rows,
                    tab,
                    Policies("ActivePoliciesText", "NumOfActivePoliciesText", () => ReflectionAccess.ReadList(tab, "ActivePolicies", log)),
                    Policies("OtherPoliciesText", "NumOfOtherPoliciesText", () => ReflectionAccess.ReadList(tab, "OtherPolicies", log)));

                // The selected policy's panel, in the screen's order: its name, its
                // description, its effects, the support bar's title with the percentage the
                // bar carries, then the button (PoliciesPanel, read from the screen's prefab,
                // v1.5.7): the owner's answer to Q42. Q43 kept the word "likelihood".
                AddSelectedPanel(rows, tab, () =>
                {
                    AddPolicyPanel(
                        rows, tab, "CurrentSelectedPolicy.Name", "CurrentSelectedPolicy.Explanation",
                        "CurrentSelectedPolicy.PolicyEffectList", log);
                    rows.Add(InfoRow(
                        () => Services.LabelValue.Join(
                            Text(tab, "CurrentSelectedPolicy.PolicyAcceptanceText"),
                            $"{Text(tab, "PolicyLikelihoodText")} likelihood"),
                        identity: "PolicyLikelihoodText"));
                    rows.Add(new PanelRow(
                        identity: "ExecuteProposeOrDisavow",
                        text: () => $"{Text(tab, "ProposeOrDisavowText")}: {Text(tab, "CurrentSelectedPolicy.Name")}, "
                            + $"costs {Int(tab, "ProposalAndDisavowalCost")} influence. {Text(tab, "ProposeActionExplanationText")}",
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteProposeOrDisavow", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanProposeOrDisavowPolicy", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "DoneHint.HintText", log)));
                });
            }

            void AddArmyRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Army", log);
                if (tab == null)
                {
                    return;
                }

                AddSelector(rows, tab, new ListSelector.Part(
                    () => ReflectionAccess.ReadList(tab, "Armies", log),
                    ArmyWords,
                    behind: army => pictures.At(Pictures.Person, army, "Leader")()));

                // Create and Manage both open the army management screen: one
                // ExecuteManageArmy opens GauntletKingdomScreen.OpenArmyManagement for
                // both (read from the game's code, v1.5.7).
                rows.Add(ActionRow("CreateArmyText", tab, Text(tab, "CreateArmyText"), "ExecuteManageArmy",
                    "CanCreateArmy", "CreateArmyHint.HintText"));
                AddSelectedPanel(rows, tab, () =>
                {
                    // The selected army's panel, in the screen's order (ArmiesPanel, read from
                    // the screen's prefab, v1.5.7): its name; its men, its cohesion, and its
                    // ships while it has any; what it does with the map button beside it, both
                    // only while the game can show the army on the map; its parties; then the
                    // buttons. The owner's answer to Q42.
                    rows.Add(PanelTitle(() => Text(tab, "CurrentSelectedArmy.ArmyName"), identity: "CurrentSelectedArmy.ArmyName"));
                    AddLine(rows, tab, "CurrentSelectedArmy.StrengthLabel", log);
                    AddLine(rows, tab, "CurrentSelectedArmy.CohesionLabel", log);
                    if (Int(tab, "CurrentSelectedArmy.ShipCount") > 0)
                    {
                        AddLine(rows, tab, "CurrentSelectedArmy.ShipCountLabel", log);
                    }

                    if (ReflectionAccess.ReadProperty<bool>(tab, "CanShowLocationOfCurrentArmy", log))
                    {
                        AddLine(rows, tab, "CurrentSelectedArmy.Behavior", log);

                        // The map button is an icon: its hover names it (Q40).
                        rows.Add(new PanelRow(
                            identity: "ExecuteShowOnMap",
                            text: () => Text(tab, "ShowOnMapHint.HintText"),
                            activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteShowOnMap", log)));
                    }

                    AddNames(rows, tab, "PartiesText", "CurrentSelectedArmy.Parties", Pictures.ArmysParty, pictures, log);

                    // One button by whose army it is, as the screen shows one at a time: Manage
                    // for your own, Disband for another's, each with the game's line over it
                    // (ArmiesPanel, read from the screen's prefab, v1.5.7). The owner's answer
                    // to Q40.
                    if (ReflectionAccess.ReadProperty<bool>(tab, "CurrentSelectedArmy.IsMainArmy", log))
                    {
                        rows.Add(new PanelRow(
                            identity: "ExecuteManageArmy",
                            marks: RowMarks.SectionStart,
                            text: () => $"{Text(tab, "ManageText")}: {Text(tab, "CurrentSelectedArmy.ArmyName")}. "
                                + Text(tab, "ManageActionExplanationText"),
                            activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteManageArmy", log),
                            disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanManageCurrentArmy", log),
                            disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "ManageArmyHint.HintText", log)));
                    }
                    else
                    {
                        rows.Add(new PanelRow(
                            identity: "ExecuteDisbandCurrentArmy",
                            marks: RowMarks.SectionStart,
                            text: () => $"{Text(tab, "DisbandText")}: {Text(tab, "CurrentSelectedArmy.ArmyName")}, "
                                + $"costs {Int(tab, "DisbandCost")} influence. {Text(tab, "DisbandActionExplanationText")}",
                            activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, "ExecuteDisbandCurrentArmy", log),
                            disabled: () => !ReflectionAccess.ReadProperty<bool>(tab, "CanDisbandCurrentArmy", log),
                            disabledReason: () => ReflectionAccess.ReadPropertyAsText(tab, "DisbandHint.HintText", log)));
                    }
                });
            }

            string ArmyWords(object army)
            {
                var parts = new List<string> { Text(army, "ArmyName") };
                string leader = Text(army, "Leader.NameText");
                if (leader.Length > 0)
                {
                    parts.Add($"leader {leader}");
                }

                // The screen's columns, in their order: Army Name, Leader, Strength, Parties,
                // Location (ArmyTuple, read from the screen's prefab, v1.5.7). The cohesion and
                // what the army does are the panel's (Q42).
                parts.Add($"{Int(army, "Strength")} men");
                parts.Add($"{Int(army, "LordCount")} parties");
                AddPart(parts, Text(army, "Location"));
                if (ReflectionAccess.ReadProperty<bool>(army, "IsMainArmy", log))
                {
                    parts.Add("your army");
                }

                return Join(parts);
            }

            void AddDiplomacyRows(List<PanelRow> rows, object host)
            {
                object? tab = ReflectionAccess.ReadProperty<object>(host, "Diplomacy", log);
                if (tab == null)
                {
                    return;
                }

                // Both lists in one walk, each named by its heading with its count, and their
                // rows as the screen shows them (WarTuple and TruceTuple, read from the screen's
                // prefabs, v1.5.7): a war its enemy's name; a kingdom at peace its name, then its
                // icons by the names their hovers give: the tribute by who pays it, the trade
                // agreement, the alliance. The war and peace icons on every row say what the
                // list's heading says. The owner's answer to Q42; the war score, which the screen
                // does not show, is gone (Q41).
                AddSelector(
                    rows,
                    tab,
                    new ListSelector.Part(
                        () => ReflectionAccess.ReadList(tab, "PlayerWars", log),
                        war => Text(war, "Faction2Name"),
                        CountedHeading(tab, "PlayerWarsText", "NumOfPlayerWarsText")),
                    new ListSelector.Part(
                        () => ReflectionAccess.ReadList(tab, "PlayerTruces", log),
                        truce => TruceWords(tab, truce),
                        CountedHeading(tab, "PlayerTrucesText", "NumOfPlayerTrucesText")));
                AddSelectedPanel(rows, tab, () => AddDiplomacyPanel(rows, tab));
            }

            string TruceWords(object tab, object truce)
            {
                var parts = new List<string> { Text(truce, "Faction2Name") };
                int tribute = Int(truce, "TributePaid");
                if (tribute != 0)
                {
                    AddPart(parts, Text(tab, tribute > 0 ? "ReceivingTributeHint.HintText" : "PayingTributeHint.HintText"));
                }

                if (ReflectionAccess.ReadProperty<bool>(truce, "HasTradeAgreement", log))
                {
                    AddPart(parts, Text(tab, "TradeAgreementHint.HintText"));
                }

                if (ReflectionAccess.ReadProperty<bool>(truce, "HasAlliance", log))
                {
                    AddPart(parts, Text(tab, "AllianceHint.HintText"));
                }

                return Join(parts);
            }

            // The selected kingdom's panel, in the screen's order (DiplomacyPanel, read from
            // the screen's prefab, v1.5.7): the title; your kingdom and the other on either
            // side of it, the war's days between them; under it the war strategy on the left,
            // the agreements in the middle, the other kingdom's other wars and agreements on the
            // right; the bars or the war's recent events, with the two toggles beside them;
            // then the proposals. The owner's answers to Q42 and Q41.
            void AddDiplomacyPanel(List<PanelRow> rows, object tab)
            {
                const string Item = "CurrentSelectedDiplomacyItem.";
                bool isWar = ReflectionAccess.ReadProperty<bool>(tab, "IsWar", log);

                // The title: the two kingdoms on either side of the war or the peace icon,
                // named by its hover.
                rows.Add(PanelTitle(
                    () => Join(new List<string>
                    {
                        Text(tab, Item + "Faction1Name"),
                        Text(tab, isWar ? "WarHint.HintText" : "PeaceHint.HintText"),
                        Text(tab, Item + "Faction2Name"),
                    }),
                    identity: "title"));
                AddDiplomacySide(
                    rows, tab, "Faction1Name", "Faction1Leader", "Faction1TributeText", "Faction1TributeHint.HintText", "Faction1OwnedClans");
                if (isWar)
                {
                    AddLine(rows, tab, Item + "NumberOfDaysSinceWarBegan", log);
                }

                AddDiplomacySide(
                    rows, tab, "Faction2Name", "Faction2Leader", "Faction2TributeText", "Faction2TributeHint.HintText", "Faction2OwnedClans");

                // War strategy (ruler-only writes): the screen shows the selector only where the
                // game lets you set it, on a war.
                if (isWar && ReflectionAccess.ReadProperty<bool>(tab, Item + "IsBehaviorSelectionEnabled", log))
                {
                    object? Strategy() => ReflectionAccess.ReadProperty<object>(tab, "BehaviorSelection", log);
                    rows.Add(new PanelRow(
                        identity: "BehaviorSelection",
                        text: () => $"{Services.LabelValue.Join(Text(tab, "BehaviorSelectionTitle"), null)}, "
                            + $"{OptionWords.Selector()}, {OptionItemReader.DescribeSelector(Strategy(), log)}",
                        adjust: direction => OptionItemReader.StepSelector(Strategy(), direction, log),
                        refusal: () => ListNavigator.ArrowsChangeIt,

                        // What the strategy does, which the screen shows over each choice.
                        item: ScreenRows.Details(() => TooltipReader.ReadHint(Strategy(), "SelectedItem.Hint.HintText", log))));
                }

                // The agreements, each icon named by its hover with the game's "Expires in 12
                // days." beside it; a war has none.
                if (!isWar)
                {
                    foreach ((string flag, string hint, string endTime) in new[]
                    {
                        ("HasTradeAgreement", "TradeAgreementHint.HintText", "TradeAgreementEndTimeStr"),
                        ("HasAlliance", "AllianceHint.HintText", "AllianceEndTimeStr"),
                    })
                    {
                        if (ReflectionAccess.ReadProperty<bool>(tab, Item + flag, log))
                        {
                            rows.Add(InfoRow(() => Services.LabelValue.Join(Text(tab, hint), Text(tab, Item + endTime)), identity: flag));
                        }
                    }
                }

                // The other kingdom's other trade agreements, wars and alliances, each list
                // under its icon and shown while it has any, each kingdom a banner named on hover.
                foreach ((string flag, string hint, string list) in new[]
                {
                    ("IsFaction2OtherTradeAgreementsVisible", "TradeAgreementHint.HintText", "Faction2OtherTradeAgreements"),
                    ("IsFaction2OtherWarsVisible", "WarHint.HintText", "Faction2OtherWars"),
                    ("IsFaction2OtherAlliancesVisible", "AllianceHint.HintText", "Faction2OtherAlliances"),
                })
                {
                    if (ReflectionAccess.ReadProperty<bool>(tab, Item + flag, log))
                    {
                        rows.Add(InfoRow(
                            () => OtherFactionsText(Text(tab, Item + "Faction2Name"), Text(tab, hint), tab, Item + list, log),
                            identity: list));
                    }
                }

                // The bars, each with the number at either end, by the side it stands on; or,
                // once chosen, the war's recent events in their place. A kingdom at peace has no
                // war log, so while it is chosen the screen shows neither there.
                if (!ReflectionAccess.ReadProperty<bool>(tab, "IsDisplayingWarLogs", log))
                {
                    foreach ((object stat, object identity) in Placed(tab, Item + "Stats", log))
                    {
                        rows.Add(ComparedStatRow(
                            stat, identity, () => Text(tab, Item + "Faction1Name"), () => Text(tab, Item + "Faction2Name"), log));
                    }
                }
                else if (isWar)
                {
                    foreach ((object entry, object identity) in Placed(tab, Item + "WarLog", log))
                    {
                        rows.Add(InfoRow(
                            () =>
                            {
                                var parts = new List<string>();
                                AddPart(parts, Services.SentenceMarks.TrimFullStops(Text(entry, "WarLogText").Trim()));
                                AddPart(parts, Text(entry, "WarLogTimeText"));
                                return Join(parts);
                            },
                            identity: identity));
                    }
                }

                // The two toggles beside the bars, icons named by their hovers, shown on a war.
                if (isWar)
                {
                    rows.Add(DiplomacyToggle(tab, "ShowStatBarsHint.HintText", "IsDisplayingStatComparisons", "ExecuteShowStatComparisons"));
                    rows.Add(DiplomacyToggle(tab, "ShowWarLogsHint.HintText", "IsDisplayingWarLogs", "ExecuteShowWarLogs"));
                }

                // A proposal in the screen's order (round 152): the line above the button, which
                // tells one proposal from the next, the button, then the cost under it
                // (DiplomacyPanel.xml, read from the game's files, v1.5.7).
                foreach ((object item, object identity) in Placed(tab, "Actions", log))
                {
                    rows.Add(new PanelRow(
                        identity: identity,
                        text: () =>
                        {
                            var parts = new List<string>();
                            AddPart(parts, Text(item, "Explanation"));
                            AddPart(parts, Text(item, "Name"));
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

            // One side of the diplomacy panel's title: the kingdom's name with its leader, whose
            // portrait the screen shows, and the tribute it pays, which the screen shows under
            // the kingdom that pays (Q41), with who pays whom over it; then its clans, banners
            // named on hover. Each member comes by its whole name, so that a search for the game's
            // name finds this read.
            void AddDiplomacySide(
                List<PanelRow> rows, object tab, string name, string leader, string tribute, string tributeHint, string clans)
            {
                const string Item = "CurrentSelectedDiplomacyItem.";
                rows.Add(InfoRow(
                    () =>
                    {
                        var parts = new List<string> { Text(tab, Item + name) };
                        string leaderName = Text(tab, Item + leader + ".NameText");
                        if (leaderName.Length > 0)
                        {
                            parts.Add($"leader {leaderName}");
                        }

                        AddPart(parts, Text(tab, Item + tribute));
                        return Join(parts);
                    },
                    pictures.At(
                        Pictures.Person, tab, Item + leader, further: () => TooltipReader.ReadHint(tab, Item + tributeHint, log)),
                    name));
                if (ReflectionAccess.ReadList(tab, Item + clans, log).Count > 0)
                {
                    rows.Add(InfoRow(
                        () => Services.LabelValue.Join("Clans", ClanNames(tab, Item + clans, "Hint.HintText", log)),
                        identity: clans));
                }
            }

            // A toggle beside the bars: Space chooses it, and the row says whether it is chosen.
            PanelRow DiplomacyToggle(object tab, string hint, string flag, string method) => new PanelRow(
                identity: method,
                text: () => ReflectionAccess.ReadProperty<bool>(tab, flag, log) ? $"{Text(tab, hint)}, {Services.RowWords.Selected()}" : Text(tab, hint),
                activate: () => ReflectionAccess.InvokeParameterlessMethod(tab, method, log));

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();

                // The category row (facegen pattern): Left/Right here switch the game's
                // own categories; the rows below re-read the active tab live. The engine
                // says the tab, as after the game's own keys (TabChangeProperty).
                rows.Add(new PanelRow(
                    identity: "tab",
                    text: () => ComposeKingdomTab(viewModel, log),
                    adjust: direction =>
                    {
                        ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, direction > 0 ? "SelectNextCategory" : "SelectPreviousCategory", log);
                        return null;
                    },
                    refusal: () => ListNavigator.ArrowsChangeIt));
                rows.Add(InfoRow(
                    () => Services.LabelValue.Join(Text(viewModel, "LeaderText"), Text(viewModel, "Leader.NameText")),
                    pictures.At(Pictures.Person, viewModel, "Leader"),
                    "Leader"));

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
                // inquiries). When disabled, the button's hover shows the game's
                // reasons: KingdomActionHint is a tooltip built from a text delegate,
                // which the tooltip reader calls as the hover does (read from the
                // game's code and the screen's prefab, v1.5.7).
                string kingdomAction = Text(viewModel, "KingdomActionText");
                if (kingdomAction.Length > 0)
                {
                    rows.Add(new PanelRow(
                        identity: "ExecuteKingdomAction",
                        text: () => Text(viewModel, "KingdomActionText"),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, "ExecuteKingdomAction", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(
                            viewModel, "IsKingdomActionEnabled", log),
                        disabledReason: () => TooltipReader.ReadBasicTooltip(
                            ReflectionAccess.ReadProperty<object>(viewModel, "KingdomActionHint", log), log)));
                }

                // Wording matches the game's own str_change_kingdom_name inquiry title;
                // the sighted button is icon-only.
                rows.Add(new PanelRow(
                    identity: "ExecuteChangeKingdomName",
                    text: () => "Change kingdom name",
                    activate: () => ReflectionAccess.InvokeParameterlessMethod(
                        viewModel, "ExecuteChangeKingdomName", log),
                    disabled: () => !ReflectionAccess.ReadProperty<bool>(
                        viewModel, "PlayerCanChangeKingdomName", log),
                    disabledReason: () => ReflectionAccess.ReadPropertyAsText(
                        viewModel, "ChangeKingdomNameHint.HintText", log)));
                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>
        /// Support strengths in the game's button order (Supporter.SupportWeights 2 to 4, read
        /// from the game's code, v1.5.7).
        /// </summary>
        private static readonly string[] DecisionStrengthNames = { "Slightly favor", "Strongly favor", "Fully push" };

        // The same three strengths, said of someone who backs an election's option: the pictures
        // voter_strength1 to 3 beside a portrait on the option's card (DecisionSupporterVM, read
        // from the game's code, v1.5.7).
        private static readonly string[] SupporterWeightWords = { "slightly favors", "strongly favors", "fully pushes" };

        /// <summary>
        /// The kingdom decision (election) popup: options with win chances and influence
        /// costs; Space votes for the focused option through the game's own
        /// ExecuteSelection; for supporters, Left/Right then set the support strength via
        /// the same OnSupportStrengthChange(index) the sighted strength buttons bind.
        /// Enter finalizes natively (the screen maps Confirm -> ExecuteFinalSelection,
        /// gated on CanEndDecision).
        /// </summary>
        private static ListSource? CreateKingdomDecisionSource(object viewModel, Pictures pictures, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            // Someone who backs an option, with the weight the picture beside the portrait shows,
            // in the words of the three strengths. A picture the mod does not know, as after a
            // game update, leaves the name alone, and the log says so once.
            string Supporting(string who, string weightPicture)
            {
                if (weightPicture.Length == 0)
                {
                    return who;
                }

                for (int weight = 0; weight < SupporterWeightWords.Length; weight++)
                {
                    if (weightPicture.EndsWith($"voter_strength{weight + 1}", StringComparison.Ordinal))
                    {
                        return $"{who} {SupporterWeightWords[weight]}";
                    }
                }

                log.WarnOnce($"An election supporter's weight has a picture the mod does not know: {weightPicture}.");
                return who;
            }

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

                // CurrentSupportWeight: SlightlyFavor=2 to FullyPush=4 (Supporter.SupportWeights,
                // read from the game's code, v1.5.7).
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

            string OptionText(object option)
            {
                var parts = new List<string> { Text(option, "Name") };
                string description = Text(option, "Description");
                if (description.Length > 0)
                {
                    parts.Add(description);
                }

                string win = Text(option, "WinPercentageStr");
                if (win.Length > 0)
                {
                    parts.Add($"win chance {win}");
                }

                // The sponsor, then the other clans' leaders who back the option, each with the
                // weight they put behind it, as the option's card shows them
                // (KingdomDecisionOptionItem and DecisionOptionVM, read from the screen's prefab
                // and the game's code, v1.5.7). The owner's answer to Q42.
                string sponsor = Text(option, "Sponsor.NameText");
                if (sponsor.Length > 0)
                {
                    parts.Add(Supporting($"sponsor {sponsor}", Text(option, "SponsorWeightImagePath")));
                }

                foreach (object supporter in ReflectionAccess.ReadList(option, "SupportersOfThisOption", log))
                {
                    parts.Add(Supporting(Text(supporter, "Name"), Text(supporter, "SupportWeightImagePath")));
                }

                if (ReflectionAccess.ReadProperty<bool>(option, "IsSelected", log))
                {
                    parts.Add(Services.RowWords.Selected());
                }

                return string.Join(", ", parts);
            }

            bool IsGrey(object option) => !ReflectionAccess.ReadProperty<bool>(option, "CanBeChosen", log);

            string? WhyGrey(object option) => ReflectionAccess.ReadPropertyAsText(option, "OptionHint.HintText", log);

            // The panel on the popup's left, then the options on its right (KingdomDecision.xml,
            // read from the game's files, v1.5.7): the options begin a part of their own, so the
            // heading key goes from the panel's title to them. A decision without a panel reads
            // its options alone, as before.
            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();
                AddDecisionPanel(rows, ReflectionAccess.ReadProperty<object>(viewModel, "CurrentDecision", log), pictures, log);
                RowMarks firstOption = rows.Count > 0 ? RowMarks.SectionStart : RowMarks.None;
                foreach (object option in ReflectionAccess.ReadList(viewModel, "CurrentDecision.DecisionOptionsList", log))
                {
                    object item = option;
                    RowMarks marks = firstOption;
                    firstOption = RowMarks.None;
                    rows.Add(new PanelRow(
                        identity: item,
                        text: () => OptionText(item),
                        adjust: direction => AdjustStrength(item, direction),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteSelection", log),
                        disabled: () => IsGrey(item),
                        disabledReason: () => WhyGrey(item),
                        // Period reads the option again: the owner's answer to Q83 (round 158).
                        item: ScreenRows.Details(() => IsGrey(item)
                            ? ListNavigator.DisabledRow(OptionText(item), WhyGrey(item))
                            : OptionText(item)),
                        marks: marks));
                }

                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>
        /// Army management (movie 'ArmyManagement'; opened from the kingdom Armies tab
        /// for both creating and managing an army). Parties in the army first, then the
        /// available ones; Space toggles a party via its own ExecuteAction. Enter
        /// confirms and Escape cancels natively; the game's Reset is a gamepad button
        /// only (GauntletKingdomScreen, read from the game's code, v1.5.7).
        /// </summary>
        private static ListSource? CreateArmyManagementSource(object viewModel, Services.LogService log)
        {
            string Text(object? target, string property) =>
                ReflectionAccess.ReadPropertyAsText(target, property, log) ?? string.Empty;

            int Int(object? target, string property) =>
                ReflectionAccess.ReadProperty<int>(target, property, log);

            string PartyText(object item, bool armyCard)
            {
                // The army's own cards read the party's leader, its men, and its
                // ships while it has any (ArmyCartItem). The cards of the parties
                // that could join read the list's columns, in their order: Name,
                // Strength, Distance, Cost; the Clan column is a banner
                // (GatherArmyTuple). Read from the screen's prefabs, v1.5.7.
                var parts = new List<string> { Text(item, armyCard ? "LeaderNameText" : "NameText") };
                parts.Add($"{Int(item, "Strength")} men");
                if (armyCard)
                {
                    AddShips(parts, Int(item, "ShipCount"));
                }

                string distance = Text(item, "DistanceText");
                if (distance.Length > 0)
                {
                    parts.Add(distance);
                }

                // While the game fixes a card of the army, as your own and every
                // party's in your siege, the card hides the cost and "In Army"
                // (ArmyCartItem and ArmyManagementItemVM, read from the game's code
                // and the screen's prefab, v1.5.7). The owner's ruling on Q53.
                bool costHidden = armyCard && ReflectionAccess.ReadProperty<bool>(item, "IsTransferDisabled", log);
                if (!costHidden && ReflectionAccess.ReadProperty<bool>(item, "IsCostRelevant", log))
                {
                    parts.Add($"cost {Int(item, "Cost")} influence");
                }

                if (ReflectionAccess.ReadProperty<bool>(item, "IsMainHero", log))
                {
                    parts.Add("your party");
                }
                else if (!costHidden && ReflectionAccess.ReadProperty<bool>(item, "IsInCart", log))
                {
                    parts.Add("in the army");
                }

                return string.Join(", ", parts);
            }

            // The card goes with the party, and the cursor is then in the gap: what is said is
            // the party as it stands in the list of parties below (round 147).
            string TakeOutOfTheArmy(object item)
            {
                ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAction", log);
                return PartyText(item, armyCard: ReflectionAccess.ReadProperty<bool>(item, "IsInCart", log));
            }

            // Each row is told by its list and by the game's own object, which a party of the
            // army has in both lists (round 147). A party that joins or leaves moves the rows
            // below the army by one: told by its place alone, the cursor then stood on another
            // party, and that one was read after Space.
            void AddPartyRows(List<PanelRow> rows, string listProperty, string header, bool armyCards)
            {
                var parties = ReflectionAccess.ReadList(viewModel, listProperty, log);
                rows.Add(PanelRow.Heading(() => $"{header}: {parties.Count}", identity: listProperty));
                foreach (object party in parties)
                {
                    object item = party;
                    rows.Add(new PanelRow(
                        identity: (listProperty, item),
                        text: () => PartyText(item, armyCards),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(item, "ExecuteAction", log),
                        activateForResult: armyCards ? () => TakeOutOfTheArmy(item) : null,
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
                        // What the party's hover shows while the game finds it not
                        // eligible, such as "Already in another army."; empty while it
                        // is (ArmyManagementItemVM, read from the game's code, v1.5.7).
                        // Your own party's card takes no hover and shows no reason,
                        // though the game's check still holds one (ArmyCartItem).
                        disabledReason: () => ReflectionAccess.ReadProperty<bool>(item, "IsMainHero", log)
                            ? null
                            : ReflectionAccess.ReadPropertyAsText(item, "_eligibilityReason", log),
                        item: () => item));
                }
            }

            List<PanelRow> BuildRows()
            {
                // The totals as the screen shows them, in the game's words: "Strength: 304,
                // Total Cost: 36 / 250", the cost over your influence (ArmyManagementVM,
                // read from the game's code and the screen's prefab, v1.5.7).
                var rows = new List<PanelRow>
                {
                    new PanelRow(
                        text: () =>
                            Services.LabelValue.Join(Text(viewModel, "TotalStrengthText"), $"{Int(viewModel, "TotalStrength")}")
                            + ", " + Services.LabelValue.Join(Text(viewModel, "TotalCostText"), Text(viewModel, "TotalCostNumbersText")),
                        identity: "totals"),
                };
                AddPartyRows(rows, "PartiesInCart", "In the army", armyCards: true);
                AddPartyRows(rows, "PartyList", "Available parties", armyCards: false);
                if (ReflectionAccess.ReadProperty<bool>(viewModel, "PlayerHasArmy", log))
                {
                    // The cohesion as the screen shows it, with the boosts chosen here,
                    // then its "+10" button and the boost's cost: "Cohesion: 70, +10,
                    // costs 30 influence" (ArmyManagementVM, read from the game's code
                    // and the screen's prefab, v1.5.7).
                    rows.Add(new PanelRow(
                        text: () => Services.LabelValue.Join(Text(viewModel, "CohesionText"), $"{Int(viewModel, "NewCohesion")}")
                            + $", {Text(viewModel, "CohesionBoostAmountText")}"
                            + $", costs {Int(viewModel, "CohesionBoostCost")} influence",
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, "ExecuteBoostCohesionManual", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanBoostCohesion", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(
                            viewModel, "BoostCohesionHint.HintText", log),
                        identity: "boost"));
                    rows.Add(new PanelRow(
                        text: () => Text(viewModel, "DisbandArmyText"),
                        activate: () => ReflectionAccess.InvokeParameterlessMethod(
                            viewModel, "ExecuteDisbandArmy", log),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(viewModel, "CanDisbandArmy", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(
                            viewModel, "DisbandArmyHint.HintText", log),
                        identity: "disband"));
                }

                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>The election popup's button that ends the vote.</summary>
        private static readonly DoneButton DecisionDone = new DoneButton
        {
            EnabledProperty = "CurrentDecision.CanEndDecision",
            HintProperty = "CurrentDecision.EndDecisionHint",
            TextProperty = "CurrentDecision.DoneText",
        };

        private const string SupportersKeys = "Up and down browse the options. Space votes for the focused option. "
            + "Left and Right set support strength. Enter confirms when done.";

        // A ruler decides alone, and the screen gives them no strengths to set
        // (KingdomDecisionOptionWidget, read from the game's code, v1.5.7; round 158).
        private const string RulersKeys = "Up and down browse the options. Space chooses the focused option. Enter confirms when done.";

        /// <summary>
        /// The army screen's Done. The game's Enter does nothing while it is grey, and its hover
        /// says why (ArmyManagementVM.ExecuteDone and UpdateCanConfirm, read from the game's
        /// code, v1.5.7).
        /// </summary>
        private static readonly DoneButton ArmyDone = new DoneButton { EnabledProperty = "CanConfirm" };

        /// <summary>
        /// The election popup's descriptor (an auto popup on the kingdom screen: it
        /// opens from the game's decision queue, not from our activation). It opens with
        /// the decision's title, which the popup shows above the options, and with your
        /// influence. The game keeps a text of your influence, and a description of the
        /// decision, for the popup, and shows neither on it (KingdomDecision.xml, read from
        /// the game's files, v1.5.7): the influence is said by the owner's word (round 158),
        /// and the description stays out (round 153).
        /// </summary>
        private static ScreenDescriptor KingdomDecisionDescriptor(IGameTooltips tooltips)
        {
            return new ScreenDescriptor("Decision")
            {
                AnnounceProperties = new[] { "CurrentDecision.TitleText", "CurrentDecision.TotalInfluenceText" },
                ReannounceOnPropertyChange = new[] { "CurrentDecision" },
                CustomListSource = (viewModel, log) => CreateKingdomDecisionSource(viewModel, new Pictures(tooltips, log), log),

                // Period on a line of the panel reads the tooltips over its pictures, and on an
                // option the option again.
                ItemInspect = ScreenRows.ReadDetails,
                ItemEncyclopediaLink = ScreenRows.ReadPage,
                SuppressEnterActivation = true,
                DoneButton = DecisionDone,
                AnnounceCurrentAfterActivate = true,
                ActivateAnnounceScreenProperties = new[]
                {
                    "CurrentDecision.InfluenceCostText",
                    "CurrentDecision.RelationChangeText",
                },
                DynamicAttachHint = (viewModel, log) => DecisionDone.HintWithReason(
                    ReflectionAccess.ReadProperty<bool>(viewModel, "CurrentDecision.IsPlayerSupporter", log)
                        ? SupportersKeys
                        : RulersKeys,
                    viewModel, log),
            };
        }

        /// <summary>
        /// The gift-fief popup (the ruler giving a settlement away): browsing selects
        /// the receiving clan through the game's own selection; the screen's native
        /// Enter gifts once a clan is chosen, Escape cancels (GauntletKingdomScreen, read
        /// from the game's code, v1.5.7). So the row under the cursor is always the chosen
        /// one, and no row says "selected" (round 158).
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
                // The Clans tab's row, in the screen's column order.
                ItemTextExtraParts = new[]
                {
                    ("influence", "Influence", false),
                    ("members", "NumOfMembers", false),
                    ("fiefs", "NumOfFiefs", false),
                },
                ItemFocusMethod = "OnSelect",
                SuppressEnterActivation = true,
                // Grey in a kingdom that has nobody to give a fief to, and without a tooltip
                // (KingdomGiftFiefPopup.xml, read from the game's files, v1.5.7; round 164).
                DoneButton = new DoneButton { EnabledProperty = "IsAnyClanSelected", TextProperty = "GiftText", HintProperty = null },
            };
        }

        /// <summary>The kingdom screen with its category row, per-tab actions, election and gift-fief popups, and army management.</summary>
        private static void RegisterKingdom(ScreenDescriptorRegistry registry, IGameTooltips tooltips)
        {
            // The kingdom screen (movie 'KingdomManagement', K on the map). Native keys
            // (GauntletKingdomScreen, read from the game's code, v1.5.7): Enter AND
            // Escape both close the screen, the game's own Q/E switch tabs, and while
            // the election popup is active Enter finalizes the decision instead. Enter is
            // taken from the game for the row, by the owner's word (round 162); over the
            // two popups it stays the game's. Row
            // one is the category row (Left/Right or Tab switch the five categories);
            // each tab's list is a selector over the game's own choice (ListSelector), so
            // the action rows (support/expel, annex, propose policy, create/manage/disband
            // army, declare war/peace) act on the entry it names with the game's own
            // gates and hover reasons.
            // The election and gift-fief popups are embedded (never LoadMovie'd) and
            // open on the game's schedule -> auto popups. Their change events fire on
            // the child VMs, hence the child subscriptions. So does a turned tab's: the
            // game hides one of its five tabs and shows another, and only those two tell
            // of it (KingdomManagementVM.SetSelectedCategory, read from the game's code,
            // v1.5.7; round 147).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.KingdomManagementVM",
                new ScreenDescriptor("Kingdom")
                {
                    AnnounceProperties = new[] { "Name" },
                    AttachHint = "The top row switches tabs with Left and Right; Tab works anywhere. "
                        + "Up and down browse; Left and Right on a selector choose another entry. "
                        + "Space acts on the focused row. {Period} reads more. Escape closes the screen.",
                    CustomListSource = (viewModel, log) => CreateKingdomSource(viewModel, new Pictures(tooltips, log), log),
                    ItemInspect = ScreenRows.ReadDetails,
                    ItemEncyclopediaLink = ScreenRows.ReadPage,
                    SuppressEnterActivation = true,
                    TakesScreenKeys = true,
                    AnnounceCurrentAfterActivate = true,
                    TabNextMethod = "SelectNextCategory",
                    TabPreviousMethod = "SelectPreviousCategory",
                    TabAnnounce = ComposeKingdomTab,
                    TabChangeProperty = "Show",
                    ChildViewModelProperties = new[]
                    {
                        "Clan", "Settlement", "Policy", "Army", "Diplomacy", "Decision", "GiftFief",
                    },
                    AutoPopups = new[]
                    {
                        ("Decision", "IsActive", KingdomDecisionDescriptor(tooltips)),
                        ("GiftFief", "IsOpen", KingdomGiftFiefDescriptor()),
                    },
                });

            // Army management (movie 'ArmyManagement'): its own layer over the kingdom
            // screen, serving both army creation and managing the player's army. Native
            // Enter confirms (costs the influence), Escape cancels; the game's Reset is a
            // gamepad button only, so the keys leave it out. The layer
            // tears down via ScreenBase.RemoveLayer -> HandleFinalize (read from the
            // game's code, v1.5.7), so the
            // liveness probe purges our context on the next keypress after it closes.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.ArmyManagement.ArmyManagementVM",
                new ScreenDescriptor("Army management")
                {
                    AnnounceProperties = new[] { "TitleText" },
                    DynamicAttachHint = (viewModel, log) => ArmyDone.HintWithReason(
                        "Up and down browse parties. Space adds or removes the focused party. "
                        + "Enter confirms the army, Escape cancels.",
                        viewModel, log),
                    CustomListSource = CreateArmyManagementSource,
                    SuppressEnterActivation = true,
                    DoneButton = ArmyDone,
                    AnnounceCurrentAfterActivate = true,
                });
        }
    }
}
