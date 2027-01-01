using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;
using static BannerlordAccess.Tests.Services.GameSentences;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The settlement panel beside a town's or a village's menu (round 116, step 4 of the plan):
    /// its name and its numbers with their change, the breakdown Right reads, the people with
    /// their quests, and what Space does on a row. The fakes stand for the game's
    /// own view models of v1.5.7, with the game's own kinds of text in them, and the contract test
    /// holds them to the game. Where a pinned line differs from what the screen shows, the line
    /// names the open question that holds it.
    /// </summary>
    public class SettlementPanelSourceTests : ScreenBuilderTests
    {
        private const string Overlay = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.";

        [StandsFor(Overlay + "SettlementMenuOverlayVM")]
        private sealed class FakePanel : FakeMenuOverlay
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

            public List<object> CharacterList { get; } = new List<object>();

            public List<object> PartyList { get; } = new List<object>();

            /// <summary>The quests of the person whose portrait was chosen last. Only the popup shows them, and its close leaves them there (v1.5.7).</summary>
            public List<object> IssueList { get; } = new List<object>();

            /// <summary>Who has left the settlement, with the player's party or without it: still in the list until the game makes it anew.</summary>
            [OnlyInTheFake]
            public List<object> HaveLeft { get; } = new List<object>();

            internal override void ExecuteOnSetAsActiveContextMenuItem(FakePortrait portrait)
            {
                base.ExecuteOnSetAsActiveContextMenuItem(portrait);
                IssueList.Clear();
                IssueList.AddRange(portrait.Issues);
            }

            /// <summary>The settlement panel's own close (v1.5.7) makes its lists anew, and empties the actions as well.</summary>
            public override void ExecuteOnOverlayClosed()
            {
                base.ExecuteOnOverlayClosed();
                CharacterList.RemoveAll(HaveLeft.Contains);
                ContextList.Clear();
            }
        }

        /// <summary>What a person's popup lists for a quest they hold: the game puts its marker's picture before the title.</summary>
        private static string Issue(string icon, string title) => $"<img src=\"General\\Icons\\{icon}\" extend=\"4\">{title}";

        /// <summary>
        /// What the game writes as a party's description when it stays in a settlement, shown only in its popup:
        /// an empty line for what it is doing, then its food, speed and view distance, each label joined to its
        /// value with a space before the colon (GameMenuPartyItemVM through "str_LEFT_colon_RIGHT", read from the
        /// game's code, v1.5.7; the field log of round 119 read "Food : 0").
        /// </summary>
        private const string PartyDescription = "\nFood : 12\nSpeed : 4.50\nView Distance : 9";

        /// <summary>A town with its numbers, three people of whom one offers a quest, and a party.</summary>
        private static (FakePanel Panel, FakePortrait Merchant) Town()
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

            var merchant = new FakePortrait(panel, "Ector", "Merchant in Pravend", (1, "Army of Poachers"))
            {
                Character = new FakeCharacterOfAHero("The hero Ector"),
                PowerText = "Power: Influential",
                LocationText = "Location: Town Center",
            };
            merchant.Actions.AddRange(new[] { Visit(), Talk() });
            merchant.Issues.Add(new FakeStringItemWithHint(Issue("icon_issue_available_square", "Army of Poachers")));
            panel.CharacterList.Add(merchant);

            var gangLeader = new FakePortrait(
                panel, "Gunter", "Gang Leader in Pravend", (2, "Rival Gang Moving In"), (8, "Escort the Caravan"))
            {
                Character = new FakeCharacterOfAHero("The hero Gunter"),
                PowerText = "Power: Powerful",
                LocationText = "Location: Town Center",
            };
            gangLeader.Actions.AddRange(new[] { Visit(), Talk() });
            gangLeader.Issues.Add(new FakeStringItemWithHint(Issue("icon_issue_active_square", "Rival Gang Moving In")));
            gangLeader.Issues.Add(new FakeStringItemWithHint(Issue("issue_target_icon", "Escort the Caravan")));
            panel.CharacterList.Add(gangLeader);

            // The game leaves a special hero's description empty.
            panel.CharacterList.Add(new FakePortrait(panel, "Bryna", string.Empty) { Character = new FakeCharacterOfAHero("The hero Bryna") });

            panel.PartyList.Add(new FakePortrait(panel, "Caravan of Ector", PartyDescription) { PartySizeLbl = "23" });
            return (panel, merchant);
        }

        /// <summary>The two buttons that a person's popup has for everybody who is not held prisoner (v1.5.7).</summary>
        private static FakePopupAction Visit(string? refusedFor = null) =>
            new FakePopupAction("Visit", enabled: refusedFor == null, hint: refusedFor, identifier: "Conversation");

        private static FakePopupAction Talk(string? refusedFor = null) =>
            new FakePopupAction("Talk", enabled: refusedFor == null, hint: refusedFor, identifier: "QuickConversation");

        /// <summary>The game's reason for a greyed-out Talk to Party Leader (v1.5.7).</summary>
        private const string LeaderNotHere = "You need to be in the same location as the character in order to talk to them";

        /// <summary>
        /// The town with a lord's party of the player's kingdom after its caravan, and the panel's
        /// list. The game's popup offers the party (v1.5.7) Donate Troops, then Talk to Party
        /// Leader, greyed out while the leader is not among the people here.
        /// </summary>
        private (FakePanel Panel, FakePortrait Party, ListSource Source) TownWithALordsParty(bool leaderHere = true)
        {
            (FakePanel panel, _) = Town();
            var party = new FakePortrait(panel, "Derthert's Party", PartyDescription) { PartySizeLbl = "84" };
            party.Actions.Add(new FakePopupAction("Donate Troops", identifier: "DonateTroops"));
            party.Actions.Add(leaderHere
                ? new FakePopupAction("Talk to Party Leader", identifier: "ConverseWithLeader")
                : new FakePopupAction("Talk to Party Leader", enabled: false, hint: LeaderNotHere, identifier: "ConverseWithLeader"));
            panel.PartyList.Add(party);
            return (panel, party, KnownScreens.CreateSettlementPeopleSource(panel, Log)!);
        }

        /// <summary>
        /// Space on a row as the navigator presses it, and where the cursor stands after it, as
        /// the coordinator asks the source once a press went through.
        /// </summary>
        private static (string Said, int LandsOn) Space(ListSource source, int index)
        {
            var navigator = new ListNavigator(source);
            Assert.True(navigator.TryFocusIndex(index));
            ActivationResult result = navigator.Activate();
            return (result.Announcement, result.Activated ? source.FocusIndexAfterRebuild!(index) : index);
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
                new FakePortrait(panel, "Polmarc's Party", PartyDescription, (8, "Escort the Caravan")) { PartySizeLbl = "?", ShipCount = 2 });
            panel.PartyList.Add(new FakePortrait(panel, "Sea Raiders", PartyDescription) { PartySizeLbl = "12", ShipCount = 1 });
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
        public void Space_on_the_parties_heading_says_there_is_no_action_and_the_party_is_the_item()
        {
            (FakePanel panel, _) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Assert.Equal("No action here.", source.ActivationRefusalAt!(11));
            Assert.Null(source.ActivationRefusalAt!(12));
            Assert.Null(source.ItemAt!(11));
            Assert.Same(panel.PartyList[0], source.ItemAt!(12));
            Assert.Null(source.AdjustAt!(12, 1));
            Assert.Null(source.AdjustAt!(12, -1));
        }

        // ---- a party's popup (round 118: Q45, Q54 and Q55) ----

        [Fact]
        public void Space_on_a_party_opens_its_popup_reads_it_down_to_its_first_action_and_stands_there()
        {
            (FakePanel panel, _, ListSource source) = TownWithALordsParty();

            (string said, int landsOn) = Space(source, 13);

            Assert.Equal("Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9.", said);
            Assert.Equal(
                new[]
                {
                    // The popup, top to bottom: the name, the description's lines, the actions
                    // in the game's order, and its X button.
                    "Derthert's Party",
                    "Food: 12",
                    "Speed: 4.50",
                    "View Distance: 9",
                    "Donate Troops",
                    "Talk to Party Leader",
                    "Close",
                },
                Spoken(source));
            Assert.Equal(
                new[] { RowMarks.Heading, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None, RowMarks.None },
                Marks(source));
            Assert.Equal(4, landsOn);
            Assert.Equal(1, panel.Openings);
            Assert.True(panel.TimeHeld);
        }

        [Fact]
        public void A_party_without_actions_stops_on_its_last_line()
        {
            (FakePanel panel, _) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            (string said, int landsOn) = Space(source, 12);

            Assert.Equal("Caravan of Ector. Food: 12. Speed: 4.50.", said);
            Assert.Equal(new[] { "Caravan of Ector", "Food: 12", "Speed: 4.50", "View Distance: 9", "Close" }, Spoken(source));
            Assert.Equal(3, landsOn);
        }

        /// <summary>
        /// Round 132: the game's Chinese ends what a party is doing in its own full stop, which
        /// goes as a period does. The game writes that on the description's first line where the
        /// party is not simply staying in the settlement, and joins each label to its value with a
        /// wide colon and no space (GameMenuPartyItemVM through "str_LEFT_colon_RIGHT", read from
        /// the game's code and its files, v1.5.7). The colon is read as a plain one, and no space
        /// comes after it: LabelValue.Tidy only evens out the spaces a text has.
        /// </summary>
        [Fact]
        public void A_partys_popup_in_Chinese_reads_its_lines_without_the_games_own_full_stop()
        {
            (FakePanel panel, _) = Town();
            string description = DefendingSargot + FullStop + "\n" + Food + Colon + "12\n" + Speed + Colon + "4.50\n"
                + ViewDistance + Colon + "9";
            var party = new FakePortrait(panel, CaladogsParty, description) { PartySizeLbl = "84" };
            party.Actions.Add(new FakePopupAction("Donate Troops"));
            panel.PartyList.Add(party);
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            (string said, _) = Space(source, 13);

            Assert.Equal(
                CaladogsParty + ". " + DefendingSargot + ". " + Food + ":12. " + Speed + ":4.50. " + ViewDistance + ":9.",
                said);
        }

        [Fact]
        public void The_popups_lines_have_no_action_and_a_greyed_out_action_says_the_games_reason()
        {
            (FakePanel panel, FakePortrait party, ListSource source) = TownWithALordsParty(leaderHere: false);
            Space(source, 13);

            Assert.All(Enumerable.Range(0, 4), index => Assert.Equal("No action here.", source.ActivationRefusalAt!(index)));
            Assert.False(source.IsDisabledAt(4));
            Assert.True(source.IsDisabledAt(5));

            (string said, int landsOn) = Space(source, 5);

            Assert.Equal($"Talk to Party Leader, disabled: {LeaderNotHere}", said);
            Assert.Equal(5, landsOn);
            Assert.Equal(0, ((FakePopupAction)party.Actions[1]).Runs);
            Assert.True(panel.TimeHeld);
        }

        /// <summary>
        /// What the action opens speaks for itself. The party's row was said in front of it, as
        /// "Garrison of Poros, 477, 15 of 21" before the party screen in a log of round 158. The
        /// list goes once the focus has left the panel, and the cursor is back on the party then.
        /// </summary>
        [Fact]
        public void Space_on_an_action_takes_it_says_nothing_and_leaves_the_cursor_on_the_partys_row()
        {
            (FakePanel panel, FakePortrait party, ListSource source) = TownWithALordsParty();
            ScreenInPlay play = Play(panel);
            StandOn(play, 13);
            play.SaidAt(Key.Space);
            play.SaidAt(Key.Down);

            Assert.Empty(play.SaidAt(Key.Space));

            Assert.Equal(1, ((FakePopupAction)party.Actions[1]).Runs);
            Assert.Equal(0, ((FakePopupAction)party.Actions[0]).Runs);
            Assert.False(panel.TimeHeld);

            Space(source, 13);
            new ListNavigator(source).Activate(5);
            source.Leave!();
            Assert.Equal(14, source.Count());
            Assert.Equal(13, source.FocusIndexAfterRebuild!(-1));
        }

        [Fact]
        public void Left_on_any_row_of_the_popup_or_on_its_header_closes_it_back_on_the_partys_row()
        {
            (FakePanel panel, _, ListSource source) = TownWithALordsParty();
            Assert.Null(source.AdjustAt!(-1, -1));

            int closings = 0;
            foreach (int row in new[] { 0, 3, 4, 6, -1 })
            {
                Space(source, 13);
                Assert.Null(source.AdjustAt!(row, 1));
                Assert.Equal(string.Empty, source.AdjustAt!(row, -1));
                Assert.Equal(13, source.FocusIndexAfterRebuild!(row));
                Assert.Equal(++closings, panel.Closings);
                Assert.False(panel.TimeHeld);
                Assert.Equal("Derthert's Party, 84", Spoken(source)[13]);
            }
        }

        [Fact]
        public void Close_closes_the_popup_back_on_the_partys_row()
        {
            (FakePanel panel, _, ListSource source) = TownWithALordsParty();
            Space(source, 13);

            (string said, int landsOn) = Space(source, 6);

            Assert.Equal(string.Empty, said);
            Assert.Equal(13, landsOn);
            Assert.Equal(1, panel.Closings);
            Assert.False(panel.TimeHeld);
            Assert.Equal(14, source.Count());
        }

        [Fact]
        public void Leaving_the_panel_closes_an_open_popup_and_nothing_else()
        {
            (FakePanel panel, _, ListSource source) = TownWithALordsParty();

            source.Leave!();
            Assert.Equal(0, panel.Closings);

            Space(source, 13);
            source.Leave!();
            Assert.Equal(1, panel.Closings);
            Assert.False(panel.TimeHeld);
            Assert.Equal(14, source.Count());

            // The cursor's place in the popup is no row of the panel's: it goes to the party's
            // row, once, and then the panel keeps the row it is on.
            Assert.Equal(13, source.FocusIndexAfterRebuild!(6));
            Assert.Equal(6, source.FocusIndexAfterRebuild!(6));
        }

        [Fact]
        public void An_action_that_opens_another_screen_leaves_no_landing_behind()
        {
            // The coordinator asks nothing when the action opened a screen above the panel,
            // and the focus leaving the panel lets the popup's last landing go: a breakdown
            // read later keeps its row.
            (FakePanel panel, _, ListSource source) = TownWithALordsParty();
            Space(source, 13);
            new ListNavigator(source).Activate(4);
            source.Leave!();

            Assert.Equal(13, source.FocusIndexAfterRebuild!(-1));
            Assert.NotNull(source.AdjustAt!(6, 1));
            Assert.Equal(6, source.FocusIndexAfterRebuild!(6));
            Assert.False(panel.TimeHeld);
        }

        [Fact]
        public void A_breakdown_read_keeps_the_cursor_on_its_number()
        {
            (FakePanel panel, _) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Assert.NotNull(source.AdjustAt!(6, 1));
            Assert.Equal(6, source.FocusIndexAfterRebuild!(6));
        }

        [Fact]
        public void The_player_hears_the_popup_and_Left_brings_them_back_to_the_party()
        {
            (FakePanel panel, _, _) = TownWithALordsParty();
            var catalog = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(catalog);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Menu")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
            });
            registry.Register(typeof(FakePanel).FullName!, catalog.Find(Overlay + "SettlementMenuOverlayVM")!);
            var reader = new FakeScreenReader();
            var coordinator = new NarrationCoordinator(reader, registry, Log);
            coordinator.OnMovieLoaded("GameMenu", new FakeMenu());
            coordinator.OnMovieLoaded("SettlementOverlay", panel);
            coordinator.CyclePanelFocus(+1);
            coordinator.FocusLast();
            Assert.Equal("Derthert's Party, 84, 14 of 14", reader.Announced.Last().Text);

            coordinator.ActivateCurrentItem();
            Assert.Equal(
                "Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7",
                reader.Announced.Last().Text);
            coordinator.MovePrevious();
            Assert.Equal("View Distance: 9, 4 of 7", reader.Announced.Last().Text);

            coordinator.AdjustCurrent(-1);
            Assert.Equal("Derthert's Party, 84, 14 of 14", reader.Announced.Last().Text);
            Assert.False(panel.TimeHeld);
        }

        /// <summary>
        /// Round 158: from the panel the player can turn to the map's keys, and time runs there.
        /// An open popup holds the game's time still, so it closes, and the way back goes to the
        /// party it was of. With nothing open the way back goes to the row they were on.
        /// </summary>
        [Theory]
        [InlineData(true, "Derthert's Party, 84, 14 of 14")]
        [InlineData(false, "Militia 120 (-1), 4 of 14")]
        public void Turning_to_the_map_closes_an_open_popup_and_the_way_back_goes_to_its_party(bool isOpen, string wayBack)
        {
            (FakePanel panel, _, _) = TownWithALordsParty();
            var catalog = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(catalog);
            var registry = new ScreenDescriptorRegistry();
            registry.Register(typeof(FakeMenu).FullName!, new ScreenDescriptor("Menu")
            {
                ListPropertyName = "Options",
                ItemTextProperty = "Name",
                SuppressTabFocusCycle = true,
                GameTimeKeys = (viewModel, _) => true,
                Shows = (viewModel, _) => "town_wait_menus",
                MapTurn = new MapTurn((viewModel, _) => null, _ => "Map.", () => "On the map.", (viewModel, _) => null),
            });
            registry.Register(typeof(FakePanel).FullName!, catalog.Find(Overlay + "SettlementMenuOverlayVM")!);
            var reader = new FakeScreenReader();
            var coordinator = new NarrationCoordinator(reader, registry, Log);
            coordinator.OnMovieLoaded("GameMenu", new FakeMenu());
            coordinator.OnMovieLoaded("SettlementOverlay", panel);
            coordinator.CyclePanelFocus(+1);
            coordinator.Tick();
            if (isOpen)
            {
                coordinator.FocusLast();
                coordinator.ActivateCurrentItem();
                Assert.True(panel.TimeHeld);
            }
            else
            {
                for (int row = 0; row < 4; row++)
                {
                    coordinator.MoveNext();
                }
            }

            coordinator.Tick();
            coordinator.TurnToTheMapOrBack();
            Assert.Equal("Map.", reader.Announced.Last().Text);
            coordinator.Tick();
            Assert.False(panel.TimeHeld);

            coordinator.TurnToTheMapOrBack();
            Assert.Equal(wayBack, reader.Announced.Last().Text);
        }

        /// <summary>The menu the panel stands beside; its own rows do not matter here.</summary>
        private sealed class FakeMenu
        {
            public List<FakeMenuOption> Options { get; } = new List<FakeMenuOption> { new FakeMenuOption() };
        }

        private sealed class FakeMenuOption
        {
            public string Name { get; } = "Leave";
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
            village.CharacterList.Add(new FakePortrait(village, "Rhodos", "Headman in Ulbas"));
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

        /// <summary>
        /// The game goes through both lists when somebody enters or leaves, also while the player waits
        /// and time runs: it keeps the portrait of everybody who is still there and sorts them
        /// (SettlementMenuOverlayVM.InitLists, read from the game's code, v1.5.7). The cursor stays on
        /// whoever it was on, so that no row is said twice and none is passed by (round 179).
        /// </summary>
        [Theory]
        [InlineData("Gunter", "Bryna, 12 of 15")]
        [InlineData("Caravan of Ector", "Derthert's Party, 84, 15 of 15")]
        public void Who_comes_while_the_panel_is_read_leaves_the_cursor_on_its_row(string on, string next)
        {
            (FakePanel panel, _, ListSource source) = TownWithALordsParty();
            ListNavigator navigator = CursorOn(source, on);

            panel.CharacterList.Insert(0, new FakePortrait(panel, "Aldric", string.Empty) { Character = new FakeCharacterOfAHero("The hero Aldric") });

            Assert.Equal(next, navigator.MoveNext());
        }

        [Fact]
        public void Every_row_of_the_panel_has_an_identity_of_its_own()
        {
            (FakePanel panel, _, ListSource source) = TownWithALordsParty();
            panel.ShipyardLbl = "3";
            panel.IsShipyardEnabled = true;
            panel.IsCrimeEnabled = true;

            AssertEveryRowHasAnIdentityOfItsOwn(source);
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
            // Two lines on the screen, so two sentences (round 149).
            Assert.Equal("Walls. Level 2", TextSanitizer.Sanitize(source.AdjustAt!(1, 1)));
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
            (FakePanel panel, FakePortrait merchant) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Assert.Same(merchant, source.ItemAt!(8));
            Assert.Same(panel.CharacterList[2], source.ItemAt!(10));
            Assert.Null(source.ItemAt!(0));
        }

        // ---- a person's popup (round 165, the owner's answer to Q125: the popup first) ----

        /// <summary>
        /// Top to bottom as the popup draws it (OverlayPopup.xml, v1.5.7): the name, who they are, a
        /// notable's power, where they are, their quests, and the buttons. The picture before a quest
        /// is said as on the portrait.
        /// </summary>
        [Fact]
        public void Space_on_a_person_opens_their_popup_and_stands_on_its_first_button()
        {
            (FakePanel panel, FakePortrait merchant) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            (string said, int landsOn) = Space(source, 8);

            Assert.Equal(
                "Ector. Merchant in Pravend. Power: Influential. Location: Town Center. quest available: Army of Poachers.", said);
            Assert.Equal(
                new[]
                {
                    "Ector",
                    "Merchant in Pravend",
                    "Power: Influential",
                    "Location: Town Center",
                    "quest available: Army of Poachers",
                    "Visit",
                    "Talk",
                    "Close",
                },
                Spoken(source));
            Assert.Equal(RowMarks.Heading, Marks(source)[0]);
            Assert.Equal(5, landsOn);
            Assert.All(merchant.Actions.Cast<FakePopupAction>(), action => Assert.Equal(0, action.Runs));
            Assert.Equal(1, panel.Openings);
            Assert.True(panel.TimeHeld);
        }

        /// <summary>
        /// Space twice visits, as one press did before. Nothing is said of the panel over the way
        /// there: the game says that it loads, and the talk begins in the scene.
        /// </summary>
        [Theory]
        [InlineData(false, 0)]
        [InlineData(true, 1)]
        public void Space_on_a_button_of_the_popup_presses_it_and_what_comes_speaks_for_itself(bool goesDown, int button)
        {
            (FakePanel panel, FakePortrait merchant) = Town();
            ScreenInPlay play = Play(panel);
            StandOn(play, 8);
            Assert.EndsWith("Visit, 6 of 8", Assert.Single(play.SaidAt(Key.Space)), StringComparison.Ordinal);
            if (goesDown)
            {
                Assert.Equal(new[] { "Talk, 7 of 8" }, play.SaidAt(Key.Down));
            }

            Assert.Empty(play.SaidAt(Key.Space));

            Assert.Equal(new[] { button == 0 ? 1 : 0, button }, merchant.Actions.Cast<FakePopupAction>().Select(action => action.Runs));
            Assert.False(panel.TimeHeld);
        }

        /// <summary>
        /// At the start of the story both buttons are greyed out, with the game's reason on them
        /// (StoryModePermissionsSystem, read from the game's code, v1.5.7). The popup stays open.
        /// </summary>
        [Fact]
        public void A_button_that_the_game_refuses_says_why_and_the_popup_stays()
        {
            (FakePanel panel, FakePortrait merchant) = Town();
            merchant.Actions.Clear();
            merchant.Actions.AddRange(new[] { Visit("This feature is disabled."), Talk("This feature is disabled.") });
            ScreenInPlay play = Play(panel);
            StandOn(play, 8);

            Assert.EndsWith(
                "Visit, disabled: This feature is disabled, 6 of 8", Assert.Single(play.SaidAt(Key.Space)), StringComparison.Ordinal);
            Assert.Equal(new[] { "Visit, disabled: This feature is disabled" }, play.SaidAt(Key.Space));

            Assert.All(merchant.Actions.Cast<FakePopupAction>(), action => Assert.Equal(0, action.Runs));
            Assert.Equal((1, 0), (panel.Openings, panel.Closings));
            Assert.Equal(new[] { "Ector, Merchant in Pravend, quest available: Army of Poachers, 9 of 13" }, play.SaidAt(Key.Left));
            Assert.False(panel.TimeHeld);
        }

        /// <summary>
        /// The popup of somebody held prisoner has no button, and it lists no quest, whatever the
        /// portrait shows (SettlementMenuOverlayVM, read from the game's code, v1.5.7). It is read as
        /// a caravan's is, down to its last line. Space said "No action here." of them before.
        /// </summary>
        [Fact]
        public void A_prisoners_popup_has_no_button_and_stops_on_its_last_line()
        {
            (FakePanel panel, _) = Town();
            panel.CharacterList.Add(new FakePortrait(panel, "Derthert", "King of the Vlandians", (8, "Ransom for a King"))
            {
                Character = new FakeCharacterOfAHero("The hero Derthert"),
                IsCharacterInPrison = true,
                LocationText = "Location: Dungeon",
            });
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            (string said, int landsOn) = Space(source, 11);

            Assert.Equal("Derthert. King of the Vlandians.", said);
            Assert.Equal(new[] { "Derthert", "King of the Vlandians", "Location: Dungeon", "Close" }, Spoken(source));
            Assert.Equal(2, landsOn);
        }

        /// <summary>A label that nothing follows says nothing: the game writes "Location: " where it knows no place for somebody.</summary>
        [Fact]
        public void A_line_with_a_label_alone_is_left_out()
        {
            (FakePanel panel, FakePortrait merchant) = Town();
            merchant.PowerText = null;
            merchant.LocationText = "Location: ";
            merchant.Issues.Clear();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;

            Space(source, 8);

            Assert.Equal(new[] { "Ector", "Merchant in Pravend", "Visit", "Talk", "Close" }, Spoken(source));
        }

        /// <summary>The mouse shows over a quest's line what the quest is about (OverlayPopup.xml, v1.5.7), and nothing over the lines above it.</summary>
        [Fact]
        public void Period_on_a_quests_line_reads_what_the_mouse_shows_over_it()
        {
            (FakePanel panel, FakePortrait merchant) = Town();
            ((FakeQuestMarker)merchant.Quests[0]).QuestHint = new FakeHint("Ector wants the poachers gone.");
            ScreenInPlay play = Play(panel);
            StandOn(play, 8);
            play.SaidAt(Key.Space);

            Assert.Equal(new[] { "quest available: Army of Poachers, 5 of 8" }, play.SaidAt(Key.Up));
            Assert.Equal(new[] { "Ector wants the poachers gone." }, play.SaidAt(Key.Period));
            play.SaidAt(Key.Up);
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
        }

        /// <summary>A visit that the game could not begin leaves its popup open, and the time held with it.</summary>
        [Fact]
        public void Where_the_visit_failed_the_player_hears_it_and_the_time_goes_on()
        {
            (FakePanel panel, _) = Town();
            panel.AsItIsTaken = _ => throw new InvalidOperationException("no location");
            ScreenInPlay play = Play(panel);
            StandOn(play, 8);
            play.SaidAt(Key.Space);

            Assert.Equal(
                new[] { "That did not work. Ector, Merchant in Pravend, quest available: Army of Poachers, 9 of 13" }, play.SaidAt(Key.Space));
            Assert.False(panel.TimeHeld);
            Assert.Contains("ExecuteAction", Assert.Single(TakeErrors()));
        }

        /// <summary>
        /// Two buttons open nothing (GameMenuOverlay.ExecuteTroopAction, read from the game's code,
        /// v1.5.7). One takes a companion along: they leave the panel's list only as the popup closes,
        /// and whoever stands in their place is read. The other joins the army of the person, who stays.
        /// </summary>
        [Theory]
        [InlineData("Take Hero To Party", "TakeToParty", true, "Gunter, Gang Leader in Pravend, your quest giver: Rival Gang Moving In, "
            + "part of your quest: Escort the Caravan, 10 of 13")]
        [InlineData("Join Army", "JoinArmy", false, "Aldric, 10 of 14")]
        public void A_button_that_opens_nothing_reads_the_row_that_stands_there_now(string text, string identifier, bool theyLeave, string now)
        {
            (FakePanel panel, _) = Town();
            var aldric = new FakePortrait(panel, "Aldric", string.Empty) { Character = new FakeCharacterOfAHero("The hero Aldric") };
            aldric.Actions.AddRange(new[] { Visit(), Talk(), new FakePopupAction(text, identifier: identifier) });
            panel.CharacterList.Insert(1, aldric);
            panel.AsItIsTaken = _ => panel.HaveLeft.AddRange(theyLeave ? new object[] { aldric } : Array.Empty<object>());
            ScreenInPlay play = Play(panel);
            StandOn(play, 9);
            play.SaidAt(Key.Space);
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { text + ", 4 of 5" }, play.SaidAt(Key.Down));

            Assert.Equal(new[] { now }, play.SaidAt(Key.Space));
            Assert.False(panel.TimeHeld);
        }

        /// <summary>
        /// Every button that the game's popup can have is known here, by what it opens: the row
        /// beneath is read only behind those that open nothing. A button that an update adds has to be
        /// sorted before it is met.
        /// </summary>
        [Fact]
        public void Every_action_of_the_games_popup_is_known()
        {
            using var game = new GameMetadata();
            Type? actions = game.Find(Overlay + "GameMenuOverlay").GetNestedType(
                "MenuOverlayContextList", BindingFlags.Public | BindingFlags.NonPublic);

            Assert.NotNull(actions);
            Assert.Equal(
                new[]
                {
                    "ArmyDismiss", "Conversation", "ConverseWithLeader", "DonateTroops", "Encyclopedia", "JoinArmy", "ManageGarrison",
                    "ManageTroops", "QuickConversation", "TakeToParty",
                },
                actions!.GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => field.Name).OrderBy(name => name, StringComparer.Ordinal));
        }

        // ---- each person's quests ----

        [Fact]
        public void Each_person_names_their_quests_and_the_popups_list_is_never_read()
        {
            (FakePanel panel, _) = Town();
            ListSource source = KnownScreens.CreateSettlementPeopleSource(panel, Log)!;
            string[] before = Spoken(source);
            Assert.Equal("Ector, Merchant in Pravend, quest available: Army of Poachers", before[8]);

            // The game fills the popup's list with the quests of the last person whose portrait
            // was chosen, and keeps it after the popup closes; only that popup shows it. The
            // panel reads each person's own markers, so Space changes no row.
            Space(source, 9);
            Assert.Equal(string.Empty, source.AdjustAt!(0, -1));
            Assert.NotEmpty(panel.IssueList);
            Assert.Equal(before, Spoken(source));
        }

        // ---- a portrait's pictures, and what the mouse shows over it (round 164) ----

        /// <summary>
        /// The bars of the dungeon and a feud are pictures on a portrait, without a word beside them
        /// (GameMenuPartyItem.xml, v1.5.7). What is said is what the game calls them elsewhere.
        /// </summary>
        [Fact]
        public void The_bars_and_a_feud_on_a_portrait_are_said_behind_the_name()
        {
            (FakePanel panel, FakePortrait merchant) = Town();
            merchant.HasBloodFeud = true;
            panel.CharacterList.Add(new FakePortrait(panel, "Calatild", "Noble in Pravend") { IsCharacterInPrison = true });
            panel.CharacterList.Add(new FakePortrait(panel, "Ergeon", string.Empty) { IsCharacterInPrison = true, HasBloodFeud = true });
            panel.PartyList.Add(new FakePortrait(panel, "Furnhard's Party", PartyDescription) { PartySizeLbl = "84", HasBloodFeud = true });
            string[] rows = Spoken(KnownScreens.CreateSettlementPeopleSource(panel, Log)!);

            Assert.Equal(
                new[]
                {
                    "Ector, Has Blood Feud, Merchant in Pravend, quest available: Army of Poachers",
                    "Calatild, Prisoner, Noble in Pravend",
                    "Ergeon, Prisoner, Has Blood Feud",
                    "Furnhard's Party, Has Blood Feud, 84",
                },
                new[] { rows[8], rows[11], rows[12], rows[15] });
        }

        /// <summary>
        /// Round 165, the owner's answer to Q119. The color of a name tells who is at war with the
        /// player (GameMenuPartyItem.xml, v1.5.7), and nothing else on the portrait does. The word is the
        /// map's, right behind the name. The green of the player's own faction is not said.
        /// </summary>
        [Fact]
        public void An_enemy_is_hostile_right_behind_the_name()
        {
            (FakePanel panel, _) = Town();
            panel.CharacterList.Add(new FakePortrait(panel, "Caladog", "King of the Battanians") { IsEnemy = true });
            panel.CharacterList.Add(new FakePortrait(panel, "Ergeon", "Noble in Pravend") { IsEnemy = true, IsCharacterInPrison = true, HasBloodFeud = true });
            panel.CharacterList.Add(new FakePortrait(panel, "Calatild", "Noble in Pravend") { IsAlly = true });
            panel.PartyList.Add(new FakePortrait(panel, "Caladog's Party", PartyDescription) { PartySizeLbl = "120", IsEnemy = true });
            panel.PartyList.Add(new FakePortrait(panel, "Derthert's Party", PartyDescription) { PartySizeLbl = "84", IsAlly = true });
            string[] rows = Spoken(KnownScreens.CreateSettlementPeopleSource(panel, Log)!);

            Assert.Equal(
                new[]
                {
                    "Caladog, hostile, King of the Battanians",
                    "Ergeon, hostile, Prisoner, Has Blood Feud, Noble in Pravend",
                    "Calatild, Noble in Pravend",
                },
                rows.Skip(11).Take(3));
            Assert.Equal(new[] { "Caladog's Party, hostile, 120", "Derthert's Party, 84" }, rows.Skip(16));
        }

        /// <summary>
        /// The mouse over a portrait shows the person's tooltip or the party's, with the switches the
        /// game hands over there (GameMenuPartyItemVM.ExecuteOpenTooltip, read from the game's
        /// code, v1.5.7): a person's quests with them, and a party's numbers also where the map
        /// would hide them.
        /// </summary>
        [Fact]
        public void Period_on_a_portrait_reads_what_the_mouse_shows_over_it()
        {
            (FakePanel panel, FakePortrait merchant) = Town();
            merchant.Character = new FakeCharacterOfAHero("The hero Ector");
            var caravan = (FakePortrait)panel.PartyList[0];
            caravan.Party = new FakePartyBase("The party of the caravan");
            ScreenInPlay play = Play(panel);

            StandOn(play, 8);
            Assert.Equal(new[] { "The hero Ector (True)" }, play.SaidAt(Key.Period));

            play.Said(play.Keys.FocusLast);
            Assert.Equal(new[] { "The party of the caravan (True, False)" }, play.SaidAt(Key.Period));

            _mouse.ShowsNothing.Add("The party of the caravan");
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
        }

        /// <summary>Such a row was silent, and on a caravan the key only clicked (round 164). The game opens a page for a lord's party alone.</summary>
        [Fact]
        public void Ctrl_and_Period_on_what_has_no_page_says_so()
        {
            (FakePanel panel, _) = Town();
            ScreenInPlay play = Play(panel);

            foreach (int row in new[] { 0, 5, 11, 12 })
            {
                StandOn(play, row);
                Assert.Equal(new[] { "No encyclopedia entry here." }, play.SaidAt(Key.Period, Key.LeftControl));
            }
        }

        /// <summary>
        /// The mouse shows nothing over the settlement's name, nor over the lines of a party's
        /// popup: the lines that have a hint there are the quests of a person (SettlementOverlay.xml,
        /// OverlayPopup.xml and SettlementMenuOverlayVM, read from the game's files, v1.5.7). Over
        /// the button of the parties it shows the word that the heading says.
        /// </summary>
        [Fact]
        public void Period_on_the_name_a_heading_and_a_popups_line_says_that_there_is_no_more()
        {
            (FakePanel panel, _) = Town();
            ScreenInPlay play = Play(panel);

            StandOn(play, 0);
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
            StandOn(play, 11);
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));

            StandOn(play, 12);
            play.SaidAt(Key.Space);
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
        }

        /// <summary>In a party's popup the mouse has something to show over a button only while the button is greyed out: the game's reason (OverlayPopup.xml, v1.5.7).</summary>
        [Fact]
        public void Period_on_an_action_of_the_popup_reads_what_the_mouse_shows_over_the_button()
        {
            (FakePanel panel, _, _) = TownWithALordsParty(leaderHere: false);
            ScreenInPlay play = Play(panel);
            StandOn(play, 13);
            play.SaidAt(Key.Space);

            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
            play.SaidAt(Key.Down);
            Assert.Equal(new[] { LeaderNotHere }, play.SaidAt(Key.Period));
        }

        /// <summary>A number's breakdown stood behind Right alone, and Period, which reads more of a row on every other screen, was silent on it.</summary>
        [Fact]
        public void Period_on_a_number_reads_its_breakdown_as_Right_does()
        {
            (FakePanel panel, _) = Town();
            panel.WallsHint = null;
            ScreenInPlay play = Play(panel);

            StandOn(play, 5);
            Assert.Equal(new[] { "Prosperity: 5400. Granary: +2. Governor: +1. Expected Change: +3" }, play.SaidAt(Key.Period));
            Assert.Equal(new[] { "Prosperity: 5400. Granary: +2. Governor: +1. Expected Change: +3" }, play.SaidAt(Key.Right));

            StandOn(play, 1);
            Assert.Equal(new[] { "No details." }, play.SaidAt(Key.Period));
        }

        private readonly FakeGameTooltips _mouse = new FakeGameTooltips();

        /// <summary>The panel as the player browses it, with the tooltips of the test's game behind it.</summary>
        private ScreenInPlay Play(FakePanel panel)
        {
            var catalog = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(catalog, new ModSettings(), noGame, noGame, noGame, noGame, tooltips: _mouse);
            return new ScreenInPlay(catalog.Find(Overlay + "SettlementMenuOverlayVM")!, panel, Log);
        }

        /// <summary>The cursor goes to the n-th row, counted from the panel's name.</summary>
        private static void StandOn(ScreenInPlay play, int row) => play.Said(() =>
        {
            play.Keys.FocusHeader();
            for (int step = 0; step <= row; step++)
            {
                play.Keys.MoveNext();
            }
        });

        /// <summary>Both panels beside a menu end their hint with where Slash goes from there (round 158).</summary>
        [Theory]
        [InlineData(false, "Slash returns to the menu.")]
        [InlineData(true, "Slash opens the notices.")]
        public void The_hint_names_the_panels_keys(bool thereAreNotices, string slash)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(
                registry, new ModSettings(), noGame, noGame, noGame, noGame, notices: new FurtherList(() => thereAreNotices ? "notices" : null, () => { }));
            string Hint(string panel) => registry.Find(Overlay + panel)!.DynamicAttachHint!(new object(), Log)!;

            Assert.Equal(
                "Browse the settlement's numbers, people, and parties. Right reads a number's breakdown. "
                    + "Space opens the popup of a person or a party, which Left closes. Period reads more. " + slash,
                Hint("SettlementMenuOverlayVM"));
            Assert.Equal(
                "Browse the sides of this encounter. Right reads a number's breakdown. Period reads more. " + slash,
                Hint("EncounterMenuOverlayVM"));
        }
    }
}
