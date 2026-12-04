using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The settlement panel beside a town's or a village's menu (round 116, step 4 of the plan):
    /// its name and its numbers with their change, the breakdown Right reads, the people with
    /// their quests, and what Space does on a row. The fakes stand for the game's
    /// own view models of v1.5.7, with the game's own kinds of text in them, and the contract test
    /// holds them to the game. The panel has been in the field since the early rounds. Where a
    /// pinned line differs from what the screen shows, the line names the open question that
    /// holds it.
    /// </summary>
    public class SettlementPanelSourceTests : ScreenBuilderTests
    {
        private const string Overlay = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.";

        [StandsFor(Overlay + "SettlementMenuOverlayVM")]
        private sealed class FakePanel
        {
            public bool IsFortification { get; set; } = true;

            public string SettlementNameLbl { get; set; } = string.Empty;

            public string ProsperityLbl { get; set; } = "-";

            public int ProsperityChangeAmount { get; set; }

            public FakeBasicTooltip? ProsperityHint { get; set; }

            public string MilitasLbl { get; set; } = "-";

            public int MilitiaChangeAmount { get; set; }

            public FakeBasicTooltip? MilitasHint { get; set; }

            public string GarrisonLbl { get; set; } = "-";

            public int GarrisonChangeAmount { get; set; }

            public FakeBasicTooltip? GarrisonHint { get; set; }

            public string WallsLbl { get; set; } = "-";

            public FakeBasicTooltip? WallsHint { get; set; }

            public string LoyaltyLbl { get; set; } = "-";

            public int LoyaltyChangeAmount { get; set; }

            public FakeBasicTooltip? LoyaltyHint { get; set; }

            public string SecurityLbl { get; set; } = "-";

            public int SecurityChangeAmount { get; set; }

            public FakeBasicTooltip? SecurityHint { get; set; }

            public string RemainingFoodText { get; set; } = "-";

            public int FoodChangeAmount { get; set; }

            public FakeBasicTooltip? RemainingFoodHint { get; set; }

            public bool IsCrimeEnabled { get; set; }

            public string CrimeLbl { get; set; } = "0";

            public int CrimeChangeAmount { get; set; }

            public FakeBasicTooltip? CrimeHint { get; set; }

            public bool IsShipyardEnabled { get; set; }

            public string ShipyardLbl { get; set; } = string.Empty;

            public FakeBasicTooltip? ShipyardHint { get; set; }

            public List<object> IssueList { get; } = new List<object>();

            public List<object> CharacterList { get; } = new List<object>();

            public List<object> PartyList { get; } = new List<object>();

            public List<object> ContextList { get; } = new List<object>();

            [OnlyInTheFake]
            public int Openings { get; private set; }

            [OnlyInTheFake]
            public int Closings { get; private set; }

            public void ExecuteOnOverlayOpened() => Openings++;

            public void ExecuteOnOverlayClosed() => Closings++;

            /// <summary>
            /// The game's own protected step when a portrait is chosen (v1.5.7): it empties both
            /// lists, then fills them with that person's actions and quests. Only the person's
            /// popup shows them, and closing the popup leaves the quests in their list.
            /// </summary>
            internal void ExecuteOnSetAsActiveContextMenuItem(FakePerson person)
            {
                ContextList.Clear();
                IssueList.Clear();
                ContextList.AddRange(person.Actions);
                IssueList.AddRange(person.Issues);
            }
        }

        [StandsFor(Overlay + "GameMenuPartyItemVM")]
        private sealed class FakePerson
        {
            private readonly Action<FakePerson> _onSetAsContextMenuActiveItem;

            public FakePerson(FakePanel panel, string name, string description, params (int Flag, string Title)[] markers)
            {
                _onSetAsContextMenuActiveItem = panel.ExecuteOnSetAsActiveContextMenuItem;
                NameText = name;
                DescriptionText = description;
                Quests.AddRange(markers.Select(marker => new FakeMarker(marker.Flag, marker.Title)));
            }

            public string NameText { get; }

            public string DescriptionText { get; }

            /// <summary>A party's healthy members as its portrait shows them, "?" where the party hides them; empty for a person.</summary>
            public string PartySizeLbl { get; set; } = string.Empty;

            /// <summary>A party's ships; the portrait shows the count only above 0, and only the naval expansion gives a party any.</summary>
            public int ShipCount { get; set; }

            public List<object> Quests { get; } = new List<object>();

            [OnlyInTheFake]
            public List<object> Actions { get; } = new List<object>();

            [OnlyInTheFake]
            public List<object> Issues { get; } = new List<object>();

            public void ExecuteSetAsContextMenuItem() => _onSetAsContextMenuActiveItem(this);
        }

        /// <summary>One marker on a portrait: the game keeps one for each kind of quest, with the first such quest's title.</summary>
        [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.Quests.QuestMarkerVM")]
        private sealed class FakeMarker
        {
            public FakeMarker(int flag, string title)
            {
                QuestMarkerType = flag;
                QuestTitle = new FakeTextObject(title);
            }

            public int QuestMarkerType { get; }

            public FakeTextObject QuestTitle { get; }
        }

        [StandsFor(Overlay + "GameMenuOverlayActionVM")]
        private sealed class FakeAction
        {
            public FakeAction(string text, bool enabled = true)
            {
                ActionText = text;
                IsEnabled = enabled;
            }

            public string ActionText { get; }

            public bool IsEnabled { get; }

            [OnlyInTheFake]
            public int Runs { get; private set; }

            public void ExecuteAction() => Runs++;
        }

        /// <summary>What a person's popup lists for a quest they hold: the game puts its marker's picture before the title.</summary>
        private static string Issue(string icon, string title) => $"<img src=\"General\\Icons\\{icon}\" extend=\"4\">{title}";

        /// <summary>
        /// What the game writes as a party's description when it stays in a settlement, shown only in its popup:
        /// an empty line for what it is doing, then its food, speed and view distance.
        /// </summary>
        private const string PartyDescription = "\nFood: 12\nSpeed: 4.50\nView Distance: 9";

        /// <summary>A town with its numbers, three people of whom one offers a quest, and a party.</summary>
        private static (FakePanel Panel, FakePerson Merchant) Town()
        {
            var panel = new FakePanel
            {
                SettlementNameLbl = "Pravend",
                ProsperityLbl = "5400",
                ProsperityChangeAmount = 3,
                ProsperityHint = new FakeBasicTooltip(() => new List<object>
                {
                    new FakeTooltipRow("Prosperity", "5400"),
                    new FakeTooltipRow(string.Empty, string.Empty),
                    new FakeTooltipRow("Granary", "+2"),
                    new FakeTooltipRow("Governor", "+1"),
                    new FakeTooltipRow("Expected Change", "+3"),
                }),
                MilitasLbl = "120",
                MilitiaChangeAmount = -1,
                MilitasHint = new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow("Militia", "120") }),
                GarrisonLbl = "210",
                GarrisonChangeAmount = 2,
                GarrisonHint = new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow("Garrison", "210") }),
                WallsLbl = "2",
                WallsHint = new FakeBasicTooltip(() => "Walls\nLevel 2"),
                LoyaltyLbl = "64",
                LoyaltyChangeAmount = 1,
                LoyaltyHint = new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow("Loyalty", "64") }),
                SecurityLbl = "45",
                SecurityChangeAmount = -2,
                SecurityHint = new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow("Security", "45") }),
                RemainingFoodText = "87",
                FoodChangeAmount = -4,
                RemainingFoodHint = new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow("Food", "87") }),
                CrimeLbl = "12",
                CrimeChangeAmount = -1,
                CrimeHint = new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow("Criminal Rating", "12") }),
            };

            var merchant = new FakePerson(panel, "Ector", "Merchant in Pravend", (1, "Army of Poachers"));
            merchant.Actions.Add(new FakeAction("Conversation"));
            merchant.Actions.Add(new FakeAction("Quick Conversation"));
            merchant.Issues.Add(new FakeStringItemWithHint(Issue("icon_issue_available_square", "Army of Poachers")));
            panel.CharacterList.Add(merchant);

            var gangLeader = new FakePerson(
                panel, "Gunter", "Gang Leader in Pravend", (2, "Rival Gang Moving In"), (8, "Escort the Caravan"));
            gangLeader.Actions.Add(new FakeAction("Conversation"));
            gangLeader.Issues.Add(new FakeStringItemWithHint(Issue("icon_issue_active_square", "Rival Gang Moving In")));
            gangLeader.Issues.Add(new FakeStringItemWithHint(Issue("issue_target_icon", "Escort the Caravan")));
            panel.CharacterList.Add(gangLeader);

            // The game leaves a special hero's description empty.
            panel.CharacterList.Add(new FakePerson(panel, "Bryna", string.Empty));

            panel.PartyList.Add(new FakePerson(panel, "Caravan of Ector", PartyDescription) { PartySizeLbl = "23" });
            return (panel, merchant);
        }

        // ---- what the panel reads ----

        [Fact]
        public void A_town_reads_its_numbers_then_its_people()
        {
            ListSource source = KnownScreens.CreateSettlementPeopleSource(Town().Panel, Log)!;

            Assert.Equal(
                new[]
                {
                    // The name, then the numbers as the screen shows them, left to right,
                    // each with its change in brackets as the screen shows it.
                    "Pravend",
                    "Walls level 2",
                    "Garrison 210 (+2)",
                    "Militia 120 (-1)",
                    "Food 87 (-4)",
                    "Prosperity 5400 (+3)",
                    "Loyalty 64 (+1)",
                    "Security 45 (-2)",

                    "Ector, Merchant in Pravend, quest available: Army of Poachers",
                    "Gunter, Gang Leader in Pravend, your quest giver: Rival Gang Moving In, part of your quest: Escort the Caravan",
                    "Bryna",

                    // The parties, one click away on the screen, under the game's word for them.
                    "Parties",
                    "Caravan of Ector, 23",
                },
                Spoken(source));
            Assert.Equal(
                new[]
                {
                    RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None,
                    RowMarks.SectionStart, RowMarks.None, RowMarks.None,
                    RowMarks.Heading, RowMarks.None,
                },
                Marks(source));
        }

        [Fact]
        public void A_party_reads_its_members_its_ships_and_its_quests_as_its_portrait_shows_them()
        {
            (FakePanel panel, _) = Town();
            panel.PartyList.Add(
                new FakePerson(panel, "Polmarc's Party", PartyDescription, (8, "Escort the Caravan")) { PartySizeLbl = "?", ShipCount = 2 });
            panel.PartyList.Add(new FakePerson(panel, "Sea Raiders", PartyDescription) { PartySizeLbl = "12", ShipCount = 1 });
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            // A party that hides its numbers shows "?". Its description, its food, speed and view
            // distance, is in its popup only, and is not read.
            Assert.Equal(
                new[]
                {
                    "Parties",
                    "Caravan of Ector, 23",
                    "Polmarc's Party, ?, 2 ships, part of your quest: Escort the Caravan",
                    "Sea Raiders, 12, 1 ship",
                },
                Spoken(source).Skip(11).ToArray());
        }

        [Fact]
        public void A_place_without_parties_has_no_parties_heading()
        {
            (FakePanel panel, _) = Town();
            panel.PartyList.Clear();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Assert.Equal("Bryna", Spoken(source).Last());
        }

        [Fact]
        public void Space_on_a_party_or_its_heading_says_there_is_no_action_and_the_party_is_the_item()
        {
            (FakePanel panel, _) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Assert.Equal("No action here.", source.ActivationRefusalAt!(11));
            Assert.Equal("No action here.", source.ActivationRefusalAt!(12));
            Assert.Null(source.ItemAt!(11));
            Assert.Same(panel.PartyList[0], source.ItemAt!(12));
            Assert.Null(source.AdjustAt!(12, 1));
        }

        [Fact]
        public void A_village_names_its_state_beside_its_name_in_words()
        {
            // The game joins the name and the village's state with no space, and writes the
            // state as one word: "Ulbas(BeingRaided)".
            var village = new FakePanel { IsFortification = false, SettlementNameLbl = "Ulbas(BeingRaided)" };
            ListSource source = KnownScreens.CreateSettlementPeopleSource(village, Log)!;
            Assert.Equal("Ulbas (Being Raided)", source.TextAt(0));

            village.SettlementNameLbl = "Ulbas(ForcedForSupplies)";
            Assert.Equal("Ulbas (Forced For Supplies)", source.TextAt(0));

            village.SettlementNameLbl = "Ulbas(Looted)";
            Assert.Equal("Ulbas (Looted)", source.TextAt(0));

            // A normal village shows its name alone; a name the game has not filled in is no row.
            village.SettlementNameLbl = "Ulbas";
            Assert.Equal("Ulbas", source.TextAt(0));
            village.SettlementNameLbl = string.Empty;
            Assert.Equal(0, source.Count());
        }

        [Fact]
        public void Space_on_the_name_says_there_is_no_action_and_Right_reads_nothing()
        {
            (FakePanel panel, _) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Assert.Equal("No action here.", source.ActivationRefusalAt!(0));
            Assert.Null(source.AdjustAt!(0, 1));
        }

        [Fact]
        public void Space_on_a_number_says_there_is_no_action()
        {
            (FakePanel panel, _) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            // Right reads a number's breakdown; Space does nothing there, and says so.
            Assert.All(Enumerable.Range(1, 7), index => Assert.Equal("No action here.", source.ActivationRefusalAt!(index)));
            Assert.Null(source.ActivationRefusalAt!(8));
        }

        [Fact]
        public void A_village_reads_its_hearths_and_militia_and_leaves_out_what_it_lacks()
        {
            var village = new FakePanel
            {
                IsFortification = false,
                SettlementNameLbl = "Ulbas",
                ProsperityLbl = "312",
                ProsperityChangeAmount = 1,
                MilitasLbl = "25",
            };
            village.CharacterList.Add(new FakePerson(village, "Rhodos", "Headman in Ulbas"));
            ListSource source = KnownScreens.CreateSettlementPeopleSource(village, Log)!;

            // A village's prosperity is its hearths: the game's word is "Hearth".
            Assert.Equal(new[] { "Ulbas", "Militia 25", "Hearth 312 (+1)", "Rhodos, Headman in Ulbas" }, Spoken(source));
        }

        [Fact]
        public void Crime_and_a_shipyard_are_read_only_where_the_screen_shows_them()
        {
            (FakePanel panel, _) = Town();
            panel.ShipyardLbl = "3";
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;
            Assert.DoesNotContain(Spoken(source), line => line.Contains("Criminal Rating") || line.Contains("Shipyard"));

            panel.IsCrimeEnabled = true;
            panel.IsShipyardEnabled = true;

            // The screen shows the shipyard after the walls, and crime last, under the
            // game's words "Criminal Rating".
            Assert.Equal(
                new[]
                {
                    "Pravend", "Walls level 2", "Shipyard 3", "Garrison 210 (+2)", "Militia 120 (-1)",
                    "Food 87 (-4)", "Prosperity 5400 (+3)", "Loyalty 64 (+1)", "Security 45 (-2)",
                    "Criminal Rating 12 (-1)", "Ector, Merchant in Pravend, quest available: Army of Poachers",
                },
                Spoken(source).Take(11).ToArray());
        }

        [Fact]
        public void The_numbers_are_read_again_on_every_call()
        {
            (FakePanel panel, _) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            panel.SettlementNameLbl = "Epicrotea";
            panel.ProsperityLbl = "5403";
            panel.ProsperityChangeAmount = 0;
            panel.MilitasLbl = "-";
            panel.GarrisonLbl = string.Empty;

            // A number that no longer changes says nothing more; one the game shows as "-",
            // or has not filled in, leaves.
            Assert.Equal("Epicrotea", source.TextAt(0));
            Assert.Equal("Walls level 2", source.TextAt(1));
            Assert.Equal("Food 87 (-4)", source.TextAt(2));
            Assert.Equal("Prosperity 5403", source.TextAt(3));
            Assert.Equal(11, source.Count());
        }

        // ---- Right and Left ----

        [Fact]
        public void Right_on_a_number_reads_the_breakdown_its_icon_shows_and_Left_reads_nothing()
        {
            (FakePanel panel, _) = Town();
            panel.IsShipyardEnabled = true;
            panel.ShipyardLbl = "3";
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Assert.Equal("Prosperity 5400 (+3)", source.TextAt(6));
            Assert.Equal("Prosperity: 5400. Granary: +2. Governor: +1. Expected Change: +3", source.AdjustAt!(6, 1));
            Assert.Equal("Walls Level 2", TextSanitizer.Sanitize(source.AdjustAt!(1, 1)));
            Assert.Null(source.AdjustAt!(6, -1));

            // The game gives the shipyard no tooltip.
            Assert.Equal("Shipyard 3", source.TextAt(2));
            Assert.Equal("No details.", source.AdjustAt!(2, 1));

            Assert.Null(source.AdjustAt!(9, 1));
        }

        // ---- the people ----

        [Fact]
        public void Every_person_is_the_item_behind_their_row()
        {
            (FakePanel panel, FakePerson merchant) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Assert.Same(merchant, source.ItemAt!(8));
            Assert.Same(panel.CharacterList[2], source.ItemAt!(10));
            Assert.Null(source.ItemAt!(0));
            Assert.Null(source.ItemAt!(1));
        }

        [Fact]
        public void Space_on_a_person_opens_their_popup_and_takes_its_first_action()
        {
            (FakePanel panel, FakePerson merchant) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            source.ActivateAt(8);

            Assert.Equal(1, panel.Openings);
            Assert.Equal(1, ((FakeAction)merchant.Actions[0]).Runs);
            Assert.Equal(0, ((FakeAction)merchant.Actions[1]).Runs);
            Assert.Equal(0, panel.Closings);
        }

        [Fact]
        public void Space_closes_the_popup_again_where_the_talk_is_refused_or_there_is_no_action()
        {
            (FakePanel panel, _) = Town();
            var refused = new FakePerson(panel, "Erwyna", "Artisan in Pravend");
            refused.Actions.Add(new FakeAction("Conversation", enabled: false));
            panel.CharacterList.Add(refused);

            // The game offers a prisoner no action.
            panel.CharacterList.Add(new FakePerson(panel, "Derthert", "Prisoner"));
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            source.ActivateAt(11);
            Assert.Equal(0, ((FakeAction)refused.Actions[0]).Runs);
            Assert.Equal((1, 1), (panel.Openings, panel.Closings));

            source.ActivateAt(12);
            Assert.Equal((2, 2), (panel.Openings, panel.Closings));
        }

        // ---- each person's quests ----

        [Fact]
        public void Each_person_names_their_quests_and_the_popups_list_is_never_read()
        {
            (FakePanel panel, FakePerson merchant) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;
            string[] before = Spoken(source);
            Assert.Equal("Ector, Merchant in Pravend, quest available: Army of Poachers", before[8]);

            // The game fills the popup's list with the quests of the last person whose portrait
            // was chosen, and keeps it after the popup closes; only that popup shows it. The
            // panel reads each person's own markers, so Space changes no row.
            source.ActivateAt(9);
            Assert.NotEmpty(panel.IssueList);
            Assert.Equal(before, Spoken(source));

            source.ActivateAt(8);
            Assert.Equal(1, ((FakeAction)merchant.Actions[0]).Runs);
            Assert.Equal(before, Spoken(source));
        }

        [Fact]
        public void The_hint_names_the_panels_keys()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);

            Assert.Equal(
                "Browse the settlement's numbers, people, and parties. Right reads a number's breakdown. "
                    + "Space talks to the focused person. Slash returns to the menu.",
                registry.Find(Overlay + "SettlementMenuOverlayVM")!.AttachHint);
        }
    }
}
