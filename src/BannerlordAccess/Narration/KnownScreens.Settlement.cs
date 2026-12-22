using System;
using System.Collections.Generic;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// Settlement surfaces: the people panel with stats and issues, recruitment, the encounter panel, and the arena leaderboard.
    /// </summary>
    public static partial class KnownScreens
    {
        /// <summary>
        /// A number's change as the screen shows it beside the number, on the settlement panel
        /// and the clan's fief panel: the game's ChangeAmountTextWidget with UseParentheses
        /// (v1.5.7) writes " (+2)" or " (-1)", and nothing when the change is 0.
        /// </summary>
        internal static string ChangeAmountText(int change)
        {
            if (change == 0)
            {
                return string.Empty;
            }

            return change > 0 ? $" (+{change})" : $" ({change})";
        }

        /// <summary>
        /// ", warning" after a value the game draws in its warning colour (an IsWarning of the
        /// game's, v1.5.7). The screen has no word for a colour.
        /// </summary>
        internal static string WarningWord(bool warning) => warning ? ", warning" : string.Empty;

        /// <summary>
        /// A fief's number as the game's stat templates show it, on the clan screen, the kingdom
        /// screen and the town management screen (read from their prefabs, v1.5.7): its name,
        /// its value, its daily change, and the warning colour, as in "Loyalty: 22 (-1), warning".
        /// </summary>
        internal static string StatText(string label, string value, int change, bool warning) =>
            Services.LabelValue.Join(label, value) + ChangeAmountText(change) + WarningWord(warning);

        /// <summary>
        /// A party's ships, where it has any, as the screen shows their count beside the party,
        /// on the settlement panel and on army management's cards: "1 ship", "3 ships". Only the
        /// naval expansion gives a party ships (read from the game's code, v1.5.7).
        /// </summary>
        internal static void AddShips(List<string> parts, int ships)
        {
            if (ships > 0)
            {
                parts.Add(ships == 1 ? "1 ship" : $"{ships} ships");
            }
        }

        /// <summary>
        /// The settlement panel's title as the screen shows it, a village's state said in words.
        /// The game joins the name and a state that is not normal with no space, and writes the
        /// state as one word (v1.5.7): "Ulbas(BeingRaided)" is said "Ulbas (Being Raided)".
        /// </summary>
        internal static string SettlementName(string label)
        {
            string text = label.Trim();
            int open = text.LastIndexOf('(');
            if (open <= 0 || !text.EndsWith(")", StringComparison.Ordinal))
            {
                return text;
            }

            string state = text.Substring(open + 1, text.Length - open - 2);
            return $"{text.Substring(0, open).TrimEnd()} ({Services.CamelCase.Split(state)})";
        }

        /// <summary>
        /// One number of a panel beside a menu. Right reads its hover tooltip, the same breakdown
        /// sighted players get on the picture (parity rule: they see it, the mod reads it).
        /// </summary>
        private static PanelRow NumberRow(
            object viewModel, string? hintProperty, Services.LogService log, Func<string> text, RowMarks marks = RowMarks.None) =>
            new PanelRow(
                text: text,
                adjust: direction =>
                {
                    if (direction <= 0)
                    {
                        return null;
                    }

                    object? hint = hintProperty == null ? null : ReflectionAccess.ReadProperty<object>(viewModel, hintProperty, log);
                    return TooltipReader.ReadBasicTooltip(hint, log) ?? ListNavigator.NoDetails;
                },
                refusal: () => NoActionHere,
                marks: marks);

        /// <summary>
        /// The quest markers on a portrait (field round 62), each with its quest's title,
        /// which a person's popup lists beside the marker's picture (round 117).
        /// GameMenuPartyItemVM.Quests keeps one QuestMarkerVM for each kind of quest, with
        /// the first such quest's title, on a party's portrait as on a person's (v1.5.7).
        /// The popup's own list, IssueList, is filled only while a popup opens and kept
        /// after it closes, so it is never read here.
        /// </summary>
        private static string QuestLines(object portrait, Services.LogService log)
        {
            string lines = string.Empty;
            if (ReflectionAccess.ReadProperty<object>(portrait, "Quests", log)
                is System.Collections.IList markers)
            {
                var quests = new List<(int, string?)>();
                foreach (object? marker in markers)
                {
                    if (marker != null)
                    {
                        quests.Add((
                            ReflectionAccess.ReadProperty<int>(marker, "QuestMarkerType", log),
                            ReflectionAccess.ReadPropertyAsText(marker, "QuestTitle", log)));
                    }
                }

                foreach (string line in Services.QuestMarkerWords.DescribeWithTitles(quests))
                {
                    lines += $", {line}";
                }
            }

            return lines;
        }

        /// <summary>
        /// A party's portrait (GameMenuPartyItem.xml, v1.5.7), in the settlement panel and in the
        /// encounter panel: its name, its healthy members ("?" where the party hides them) and its
        /// ships where it has any, which only the naval expansion gives. Its description, food,
        /// speed and view distance, is shown in its popup only.
        /// </summary>
        private static string PartyText(object party, Services.LogService log)
        {
            var parts = new List<string> { ReflectionAccess.ReadProperty<string>(party, "NameText", log) ?? "Party" };
            string size = ReflectionAccess.ReadProperty<string>(party, "PartySizeLbl", log) ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(size))
            {
                parts.Add(size.Trim());
            }

            AddShips(parts, ReflectionAccess.ReadProperty<int>(party, "ShipCount", log));

            return string.Join(", ", parts) + QuestLines(party, log);
        }

        /// <summary>
        /// The encounter panel (movie 'EncounterOverlay', field-found): who stands against whom as
        /// parties meet, and in a siege. Each side has the numbers the screen draws for it, then
        /// its parties. The screen draws morale, food and walls in a siege only, and ships at sea
        /// (EncounterOverlay.xml, v1.5.7).
        /// </summary>
        private static ListSource CreateEncounterSource(object viewModel, Services.LogService log)
        {
            const string Hidden = "?";

            string Val(string property) =>
                ReflectionAccess.ReadProperty<string>(viewModel, property, log) ?? string.Empty;

            bool Shows(string property) => ReflectionAccess.ReadProperty<bool>(viewModel, property, log);

            // The bar under the two counts has no number: it is each side's part of both sides'
            // strength, and the mouse shows only its name over it. Where a party hides its men, the
            // game draws a bar that means nothing, all of it the defenders' (UpdateLists).
            string? Power(string side)
            {
                double? part = Val("AttackerPartyCountLbl") == Hidden || Val("DefenderPartyCountLbl") == Hidden
                    ? null
                    : ReflectionAccess.ReadProperty<double?>(viewModel, $"PowerComparer.{side}BattlePower", log);
                return part is double share && !double.IsNaN(share)
                    ? $"Power {Math.Round(share * 100, MidpointRounding.AwayFromZero)}%"
                    : null;
            }

            string Ships(string side)
            {
                var parts = new List<string>();
                AddShips(parts, ReflectionAccess.ReadProperty<int>(viewModel, side + "ShipCount", log));
                return string.Join(string.Empty, parts);
            }

            void AddSide(List<PanelRow> rows, string side, string name)
            {
                void Add(string? hintProperty, Func<string> text, RowMarks marks = RowMarks.None) =>
                    rows.Add(NumberRow(viewModel, hintProperty, log, text, marks));

                Add(side + "TroopNumHint", () => Services.LabelValue.Join(name, Val(side + "PartyCountLbl")), RowMarks.Heading);
                if (Power(side) != null)
                {
                    Add(null, () => Power(side) ?? string.Empty);
                }

                if (Shows("IsNaval") && Ships(side).Length > 0)
                {
                    Add(side + "ShipNumHint", () => Ships(side));
                }

                if (Shows("IsSiege"))
                {
                    Add(side + "MoraleHint", () => $"Morale {Val(side + "PartyMorale")}");
                    Add(side + "FoodHint", () => $"Food {Val(side + "PartyFood")}");
                    if (side == "Defender")
                    {
                        Add("DefenderWallHint", () => $"Walls {Val("DefenderWallHitPoints")}");
                    }
                }

                foreach (object party in ReflectionAccess.ReadList(viewModel, side + "PartyList", log))
                {
                    object item = party;
                    rows.Add(new PanelRow(text: () => PartyText(item, log), refusal: () => NoActionHere));
                }
            }

            List<PanelRow> BuildRows()
            {
                var rows = new List<PanelRow>();
                AddSide(rows, "Attacker", "Attackers");
                AddSide(rows, "Defender", "Defenders");
                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>
        /// The settlement menu's people panel: notables and parties at this location. Space
        /// on a person opens their portrait context menu and invokes its first action —
        /// Conversation (decompile-verified population order) — so Space means "talk".
        /// Space on a party opens its popup in the panel's place (round 118).
        /// </summary>
        internal static ListSource? CreateSettlementPeopleSource(object viewModel, Services.LogService log)
        {
            string Val(string property) =>
                ReflectionAccess.ReadProperty<string>(viewModel, property, log) ?? string.Empty;

            // The overlay's *Lbl properties carry the NUMBERS as strings (the inverse of
            // the usual label trap — decompile-verified: ProsperityLbl = prosperity int,
            // Hearth for villages; non-fortifications read "-"). Skipped when absent.
            void AddStat(
                List<PanelRow> rows, string label, string valueProperty, string? changeProperty,
                string? hintProperty = null)
            {
                string initial = Val(valueProperty);
                if (initial.Length == 0 || initial == "-")
                {
                    return;
                }

                rows.Add(NumberRow(viewModel, hintProperty, log, () =>
                {
                    string text = $"{label} {Val(valueProperty)}";
                    return changeProperty == null
                        ? text
                        : text + ChangeAmountText(ReflectionAccess.ReadProperty<int>(viewModel, changeProperty, log));
                }));
            }

            string PersonText(object person)
            {
                string name = ReflectionAccess.ReadProperty<string>(person, "NameText", log) ?? "Someone";
                string description = ReflectionAccess.ReadProperty<string>(person, "DescriptionText", log)
                    ?? string.Empty;
                string text = string.IsNullOrWhiteSpace(description) ? name : $"{name}, {description}";
                return text + QuestLines(person, log);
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

            // A party's popup stands in the panel's place while it is open (round 118, the
            // owner's design: Q45, Q54 and Q55). Space on a party opens the game's own popup,
            // reads its name and its lines, and stands on its first action. Left, its Close
            // row, one of its actions, or the focus leaving the panel closes it again: the
            // game holds its time still while a portrait's popup is open.
            object? openParty = null;

            // Where the next rebuild stands: on the popup's first action once it opened, on
            // the party's row once it closed, also where the focus left the panel.
            bool landOnAction = false;
            object? returnTo = null;

            // The popup's lines, top to bottom (GameMenuOverlay's popup, v1.5.7): the name, then
            // the description's lines. A party's description starts with what it is doing,
            // blank while it stays in a settlement; its power and location are blank there.
            // The game joins each label to its value as "Food : 0", tidied to "Food: 0".
            List<string> PopupLines(object party)
            {
                var lines = new List<string> { ReflectionAccess.ReadProperty<string>(party, "NameText", log) ?? "Party" };
                string description = ReflectionAccess.ReadProperty<string>(party, "DescriptionText", log) ?? string.Empty;
                foreach (string line in description.Split('\n'))
                {
                    if (line.Trim().Length > 0)
                    {
                        lines.Add(Services.LabelValue.Tidy(line));
                    }
                }

                return lines;
            }

            // Space stands on the first action, or on the last line where there is none (Q55).
            int LandingRow(object party)
            {
                int lines = PopupLines(party).Count;
                return ReflectionAccess.ReadList(viewModel, "ContextList", log).Count > 0 ? lines : lines - 1;
            }

            string OpenPopup(object party)
            {
                // As in TalkTo: choosing the portrait holds the game's time, and only the
                // game's own open call makes every close let it go again.
                ReflectionAccess.InvokeParameterlessMethod(party, "ExecuteSetAsContextMenuItem", log);
                ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteOnOverlayOpened", log);
                openParty = party;
                landOnAction = true;

                // The lines above the row Space stands on, read as sentences; that row then
                // reads itself.
                List<string> lines = PopupLines(party);
                int landing = LandingRow(party);
                var above = new List<string>();
                for (int line = 0; line < landing; line++)
                {
                    above.Add(Services.SentenceMarks.TrimFullStops(lines[line], ' '));
                }

                return above.Count == 0 ? string.Empty : string.Join(". ", above) + ".";
            }

            string ClosePopup()
            {
                returnTo = openParty;
                openParty = null;
                ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteOnOverlayClosed", log);
                return string.Empty; // the party's row reads itself
            }

            string? CloseOnLeft(int direction) => direction < 0 ? ClosePopup() : null;

            void TakeAction(object action)
            {
                // The game's own action closes the popup and lets its time go
                // (GameMenuOverlay.ExecuteTroopAction's last step, v1.5.7).
                returnTo = openParty;
                openParty = null;
                string actionText = ReflectionAccess.ReadProperty<string>(action, "ActionText", log) ?? "action";
                ReflectionAccess.InvokeParameterlessMethod(action, "ExecuteAction", log);
                log.Debug($"People panel: took the party's '{actionText}'.");
            }

            void LetGo()
            {
                landOnAction = false;
                returnTo = openParty;
                if (openParty != null)
                {
                    openParty = null;
                    ReflectionAccess.InvokeParameterlessMethod(viewModel, "ExecuteOnOverlayClosed", log);
                }
            }

            List<PanelRow> PopupRows(object party)
            {
                var rows = new List<PanelRow>();
                bool name = true;
                foreach (string line in PopupLines(party))
                {
                    string text = line;
                    rows.Add(new PanelRow(
                        text: () => text,
                        adjust: CloseOnLeft,
                        refusal: () => NoActionHere,
                        marks: name ? RowMarks.Heading : RowMarks.None));
                    name = false;
                }

                // The actions in the game's order; a greyed-out one says the game's reason.
                foreach (object action in ReflectionAccess.ReadList(viewModel, "ContextList", log))
                {
                    object entry = action;
                    rows.Add(new PanelRow(
                        text: () => ReflectionAccess.ReadProperty<string>(entry, "ActionText", log) ?? "Action",
                        adjust: CloseOnLeft,
                        activate: () => TakeAction(entry),
                        disabled: () => !ReflectionAccess.ReadProperty<bool>(entry, "IsEnabled", log),
                        disabledReason: () => ReflectionAccess.ReadPropertyAsText(entry, "Hint.HintText", log)));
                }

                // The popup's X button (Q54).
                rows.Add(new PanelRow(text: () => "Close", adjust: CloseOnLeft, activateForResult: ClosePopup));
                return rows;
            }

            int FocusAfterRebuild(int previous)
            {
                bool opened = landOnAction;
                object? party = returnTo;
                landOnAction = false;
                returnTo = null;
                if (opened && openParty != null)
                {
                    return LandingRow(openParty);
                }

                return party == null
                    ? previous
                    : BuildRows().FindIndex(row => ReferenceEquals(row.Item?.Invoke(), party));
            }

            List<PanelRow> BuildRows()
            {
                if (openParty != null)
                {
                    return PopupRows(openParty);
                }

                var rows = new List<PanelRow>();

                // The screen's top bar, left to right (SettlementOverlay.xml, v1.5.7): the
                // name, then walls, shipyard, garrison, militia, food, prosperity, loyalty,
                // security and crime. What the bar hides, the game leaves as "-" or blank.
                if (Val("SettlementNameLbl").Trim().Length > 0)
                {
                    rows.Add(new PanelRow(
                        text: () => SettlementName(Val("SettlementNameLbl")),
                        refusal: () => NoActionHere));
                }

                AddStat(rows, "Walls level", "WallsLbl", null, "WallsHint");
                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsShipyardEnabled", log))
                {
                    AddStat(rows, "Shipyard", "ShipyardLbl", null, "ShipyardHint");
                }

                AddStat(rows, "Garrison", "GarrisonLbl", "GarrisonChangeAmount", "GarrisonHint");
                AddStat(rows, "Militia", "MilitasLbl", "MilitiaChangeAmount", "MilitasHint");
                AddStat(rows, "Food", "RemainingFoodText", "FoodChangeAmount", "RemainingFoodHint");
                bool fortification = ReflectionAccess.ReadProperty<bool>(viewModel, "IsFortification", log);
                AddStat(rows, fortification ? "Prosperity" : "Hearth", "ProsperityLbl",
                    "ProsperityChangeAmount", "ProsperityHint");
                AddStat(rows, "Loyalty", "LoyaltyLbl", "LoyaltyChangeAmount", "LoyaltyHint");
                AddStat(rows, "Security", "SecurityLbl", "SecurityChangeAmount", "SecurityHint");
                if (ReflectionAccess.ReadProperty<bool>(viewModel, "IsCrimeEnabled", log))
                {
                    AddStat(rows, "Criminal Rating", "CrimeLbl", "CrimeChangeAmount", "CrimeHint");
                }

                // The panel has no headings of its own; the first person is where the
                // people begin, and a stop for the heading key.
                bool firstPerson = true;
                foreach (object person in ReflectionAccess.ReadList(viewModel, "CharacterList", log))
                {
                    object item = person;
                    rows.Add(new PanelRow(
                        text: () => PersonText(item),
                        activate: () => TalkTo(item),
                        item: () => item,
                        marks: firstPerson ? RowMarks.SectionStart : RowMarks.None));
                    firstPerson = false;
                }

                // The parties at the location: on the screen, the toggle above the portraits
                // swaps the people for them. The game's word for them is the hint of the
                // panel's party tab, "Parties". Space opens a party's popup.
                List<object> parties = ReflectionAccess.ReadList(viewModel, "PartyList", log);
                if (parties.Count > 0)
                {
                    rows.Add(PanelRow.Heading(() => "Parties", () => NoActionHere));
                    foreach (object party in parties)
                    {
                        object item = party;
                        rows.Add(new PanelRow(
                            text: () => PartyText(item, log),
                            item: () => item,
                            activateForResult: () => OpenPopup(item)));
                    }
                }

                return rows;
            }

            return PanelRow.ToSource(
                BuildRows,
                FocusAfterRebuild,
                headerAdjust: direction => openParty == null ? null : CloseOnLeft(direction),
                leave: LetGo);
        }

        /// <summary>
        /// The town management screen (movie 'TownManagement', round 152), from "Manage town"
        /// and "Manage castle": its parts as one list (TownManagementList). The frame's title,
        /// the game's "Manage", names it. Enter and Escape are the game's: its view maps both to
        /// Done, and Escape first closes the governor list (GauntletMenuTownManagementView,
        /// v1.5.7). Every change holds at once.
        /// </summary>
        private static readonly ScreenDescriptor TownManagement = new ScreenDescriptor("Town management")
        {
            ScreenNameSpeech = ScreenNameSpeech.Never,
            AnnounceProperties = new[] { "ManageText" },
            AttachHint = "Up and down browse, Space chooses. On a project Space adds it to the queue or takes it out, "
                + "U makes it the active one, and in the queue Left and Right move it. "
                + "On the gold for the reserve, Left and Right set the amount, and Space adds it. "
                + "Period reads more. Every change holds at once; Enter or Escape closes.",
            CustomListSource = (town, log) => PanelRow.ToSource(new TownManagementList(town, log).BuildRows),
            SuppressEnterActivation = true,
            ItemInspect = ScreenRows.ReadDetails,
            AdjustMagnitudes = true,
            AutoPopups = new[] { ("GovernorSelection", "IsSelectingGovernor", GovernorList) },
        };

        /// <summary>
        /// The town's list of governors, a popup over the town management screen while the
        /// screen's IsSelectingGovernor is up (GovernorSelectionPopup, v1.5.7). It has no title
        /// on the screen. The game's Enter closes the whole screen from here, its Escape the list.
        /// The list shuts itself in its first frame unless the last click was on the governor's
        /// button, its PopupParentWidget, or inside the list (AutoClosePopupWidget.OnLateUpdate,
        /// read from the game's code, v1.5.7); the button's Id is the prefab's (TownManagement.xml).
        /// </summary>
        private static ScreenDescriptor GovernorList => new ScreenDescriptor("Governor")
        {
            PopupFlagOnHost = true,
            PopupButton = "GovernorSelectionButton",
            AttachHint = "Up and down browse, Space chooses. Escape closes the list, Enter the whole screen.",
            PopupListSource = (_, town, log) => PanelRow.ToSource(new TownManagementList(town, log).GovernorRows),
            SuppressEnterActivation = true,
            ItemInspect = ScreenRows.ReadDetails,
            PopupCanceledAnnouncement = "Canceled.",
        };

        /// <summary>Settlement surfaces: the people panel, recruitment, the encounter panel, and the arena leaderboard.</summary>
        private static void RegisterSettlement(ScreenDescriptorRegistry registry, FurtherList? notices)
        {
            // Recruitment popup (movie 'RecruitmentPopup'): the volunteers, those chosen, the
            // numbers and the button for everybody, as one list. Enter and Escape are native
            // (the view maps Confirm->ExecuteDone, Exit->ForceQuit, decompile-verified).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment.RecruitmentVM",
                new ScreenDescriptor("Recruitment")
                {
                    DynamicAttachHint = (viewModel, log) =>
                    {
                        int wealth = ReflectionAccess.ReadProperty<int>(viewModel, "TotalWealth", log);
                        return $"Your gold: {wealth}. Up and down browse volunteers. "
                            + "Space chooses one, or gives a chosen one back. Enter confirms, Escape cancels.";
                    },
                    SuppressEnterActivation = true,
                    DoneButton = new DoneButton { EnabledProperty = "IsDoneEnabled" },
                    BulkMoves = RecruitmentList.BulkMoves,
                    CustomListSource = (viewModel, log) => PanelRow.ToSource(new RecruitmentList(viewModel, log).BuildRows),
                });

            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.TownManagement.TownManagementVM",
                TownManagement);

            // The settlement menu's people panel (movie 'SettlementOverlay'): the
            // notables and parties at this location — the tutorial's "click the
            // headman's portrait" surface, and the only talk path while scene entry is
            // locked. Auxiliary: the menu keeps the arrows; Slash switches focus to the
            // panel; Space talks to the focused person, or opens a party's popup in the
            // panel's place, which Left closes (round 118).
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.SettlementMenuOverlayVM",
                new ScreenDescriptor("Settlement panel")
                {
                    SidePanelOf = "Menu",
                    DynamicAttachHint = (viewModel, log) => "Browse the settlement's numbers, people, and parties. "
                        + "Right reads a number's breakdown. Space talks to the focused person, "
                        + "or opens a party's popup, which Left closes. " + Services.MenuHint.FromThePanel(notices?.NameNow),
                    CustomListSource = CreateSettlementPeopleSource,
                    AdjustRebuildsList = true,
                    ActivateRebuildsList = true,
                    // Round 158, the owner's answer to Q56: Enter acts on the row here, and the
                    // game opened its event log with the same press.
                    TakesScreenKeys = true,
                });

            // The encounter side panel, beside the menu like the settlement panel: Slash
            // reaches it.
            registry.Register(
                "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.EncounterMenuOverlayVM",
                new ScreenDescriptor("Encounter panel")
                {
                    SidePanelOf = "Menu",
                    DynamicAttachHint = (viewModel, log) => "Browse the sides of this encounter. Right reads a number's breakdown. "
                        + Services.MenuHint.FromThePanel(notices?.NameNow),
                    CustomListSource = CreateEncounterSource,
                    TakesScreenKeys = true, // as on the settlement panel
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
        }
    }
}
