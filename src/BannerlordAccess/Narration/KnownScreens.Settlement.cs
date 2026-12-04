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
        /// The settlement menu's people panel: notables and parties at this location. Space
        /// on a person opens their portrait context menu and invokes its first action —
        /// Conversation (decompile-verified population order) — so Space means "talk".
        /// </summary>
        internal static ListSource? CreateSettlementPeopleSource(object viewModel, Services.LogService log)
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
                            text += ChangeAmountText(ReflectionAccess.ReadProperty<int>(viewModel, changeProperty, log));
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
                    },
                    refusal: () => NoActionHere));
            }

            // The quest markers on a portrait (field round 62), each with its quest's title,
            // which a person's popup lists beside the marker's picture (round 117).
            // GameMenuPartyItemVM.Quests keeps one QuestMarkerVM for each kind of quest, with
            // the first such quest's title, on a party's portrait as on a person's (v1.5.7).
            // The popup's own list, IssueList, is filled only while a popup opens and kept
            // after it closes, so it is never read here.
            string QuestLines(object portrait)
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

            string PersonText(object person)
            {
                string name = ReflectionAccess.ReadProperty<string>(person, "NameText", log) ?? "Someone";
                string description = ReflectionAccess.ReadProperty<string>(person, "DescriptionText", log)
                    ?? string.Empty;
                string text = string.IsNullOrWhiteSpace(description) ? name : $"{name}, {description}";
                return text + QuestLines(person);
            }

            // A party's portrait (GameMenuPartyItem.xml, v1.5.7) shows its name, its healthy
            // members ("?" where the party hides them) and its ships where it has any, which
            // only the naval expansion gives. Its description, food, speed and view distance,
            // is shown in its popup only.
            string PartyText(object party)
            {
                var parts = new List<string> { ReflectionAccess.ReadProperty<string>(party, "NameText", log) ?? "Party" };
                string size = ReflectionAccess.ReadProperty<string>(party, "PartySizeLbl", log) ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(size))
                {
                    parts.Add(size.Trim());
                }

                AddShips(parts, ReflectionAccess.ReadProperty<int>(party, "ShipCount", log));

                return string.Join(", ", parts) + QuestLines(party);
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
                // panel's party tab, "Parties". Space does nothing on them here.
                List<object> parties = ReflectionAccess.ReadList(viewModel, "PartyList", log);
                if (parties.Count > 0)
                {
                    rows.Add(PanelRow.Heading(() => "Parties", () => NoActionHere));
                    foreach (object party in parties)
                    {
                        object item = party;
                        rows.Add(new PanelRow(
                            text: () => PartyText(item),
                            item: () => item,
                            refusal: () => NoActionHere));
                    }
                }

                return rows;
            }

            return PanelRow.ToSource(BuildRows);
        }

        /// <summary>
        /// Flattens the recruitment popup's nested shape (VolunteerList: one entry per
        /// notable, each with a Troops list) into a single browsable list. Everything is
        /// re-read live per call; empty slots are skipped; the first troop of each notable
        /// is prefixed with the notable's name.
        /// </summary>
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
                // A notable's first volunteer names the notable: a stop for the heading key.
                marksAt: index =>
                {
                    var flat = Flatten();
                    return index >= 0 && index < flat.Count && flat[index].OwnerFirst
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

        /// <summary>Settlement surfaces: the people panel, recruitment, the encounter panel, and the arena leaderboard.</summary>
        private static void RegisterSettlement(ScreenDescriptorRegistry registry)
        {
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
                    AttachHint = "Browse the settlement's numbers, people, and parties. "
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
                                var parties = ReflectionAccess.ReadList(viewModel, listProperty, log);
                                rows.Add(PanelRow.Heading(() => $"{header}: {parties.Count}"));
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

                        return PanelRow.ToSource(BuildRows);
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
        }
    }
}
