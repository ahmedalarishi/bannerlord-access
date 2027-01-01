using System;
using System.Collections.Generic;
using System.Linq;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Narration;
using BannerlordAccess.Services;
using BannerlordAccess.Tests.Fakes;
using Xunit;

namespace BannerlordAccess.Tests.Narration
{
    /// <summary>
    /// The encounter panel beside a menu (round 158): the two sides of an encounter or a siege,
    /// each with the numbers the screen draws for it and then its parties as their portraits show
    /// them (EncounterOverlay.xml and GameMenuPartyItem.xml, v1.5.7). It had counted the parties,
    /// and read what only a party's popup shows. Period reads what the mouse shows (round 164).
    /// </summary>
    public class EncounterPanelTests : ScreenBuilderTests
    {
        private const string Overlay = "TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.";

        [StandsFor(Overlay + "EncounterMenuOverlayVM")]
        private sealed class FakeEncounter
        {
            /// <summary>The game draws morale, food and walls only while this holds.</summary>
            public bool IsSiege { get; set; }

            /// <summary>The game draws the ships only while this holds.</summary>
            public bool IsNaval { get; set; }

            /// <summary>The healthy men of the side, "?" where one of its parties hides them.</summary>
            public string AttackerPartyCountLbl { get; set; } = string.Empty;

            public string DefenderPartyCountLbl { get; set; } = string.Empty;

            public FakePowerLevels? PowerComparer { get; set; }

            public int AttackerShipCount { get; set; }

            public int DefenderShipCount { get; set; }

            public string? AttackerPartyMorale { get; set; }

            public string? DefenderPartyMorale { get; set; }

            public string? AttackerPartyFood { get; set; }

            public string? DefenderPartyFood { get; set; }

            public string? DefenderWallHitPoints { get; set; }

            public FakeBasicTooltip? AttackerTroopNumHint { get; set; }

            public FakeBasicTooltip? DefenderTroopNumHint { get; set; }

            public FakeBasicTooltip? AttackerShipNumHint { get; set; }

            public FakeBasicTooltip? DefenderShipNumHint { get; set; }

            public FakeBasicTooltip? AttackerMoraleHint { get; set; }

            public FakeBasicTooltip? DefenderMoraleHint { get; set; }

            public FakeBasicTooltip? AttackerFoodHint { get; set; }

            public FakeBasicTooltip? DefenderFoodHint { get; set; }

            public FakeBasicTooltip? DefenderWallHint { get; set; }

            public List<object> AttackerPartyList { get; } = new List<object>();

            public List<object> DefenderPartyList { get; } = new List<object>();
        }

        /// <summary>The bar under the two counts: each side's part of both sides' strength, from 0 to 1.</summary>
        [StandsFor("TaleWorlds.Core.ViewModelCollection.PowerLevelComparer")]
        private sealed class FakePowerLevels
        {
            public FakePowerLevels(double attackers, double defenders)
            {
                AttackerBattlePower = attackers / (attackers + defenders);
                DefenderBattlePower = defenders / (attackers + defenders);
            }

            public double AttackerBattlePower { get; }

            public double DefenderBattlePower { get; }
        }

        /// <summary>What the party is doing, its food, its speed and how far it sees. The portrait shows none of it.</summary>
        private const string BeforeTheWalls = "Besieging Vostrum\nFood : 412\nSpeed : 2.10\nView Distance : 9";

        /// <summary>A party's portrait on the panel, with the party behind it that the game asks for its tooltip.</summary>
        private static FakePortrait Party(string name, string size, int ships = 0) =>
            new FakePortrait(null, name, BeforeTheWalls)
            {
                PartySizeLbl = size,
                ShipCount = ships,
                Party = new FakePartyBase("The men of " + name),
            };

        private static FakeBasicTooltip Hover(string label, string value) =>
            new FakeBasicTooltip(() => new List<object> { new FakeTooltipRow(label, value) });

        /// <summary>An army before the walls of a town, as the panel shows it beside the siege's menu.</summary>
        private static FakeEncounter Siege()
        {
            var siege = new FakeEncounter
            {
                IsSiege = true,
                AttackerPartyCountLbl = "4434",
                DefenderPartyCountLbl = "812",
                PowerComparer = new FakePowerLevels(attackers: 5210.4, defenders: 990.2),
                AttackerPartyMorale = "100.0",
                DefenderPartyMorale = "48.5",
                AttackerPartyFood = "35 days",
                DefenderPartyFood = "12 days",
                DefenderWallHitPoints = "20000",
                AttackerTroopNumHint = Hover("Infantry", "2900"),
                DefenderTroopNumHint = Hover("Infantry", "500"),
                AttackerMoraleHint = Hover("Average Morale", "100.0"),
                DefenderMoraleHint = Hover("Average Morale", "48.5"),
                AttackerFoodHint = Hover("Average Days Until Food Runs Out", "35"),
                DefenderFoodHint = Hover("Settlement Food Stocks", "210"),
                DefenderWallHint = Hover("Wall Level", "2"),
            };
            siege.AttackerPartyList.Add(Party("The avenger's Party", "120"));
            siege.AttackerPartyList.Add(Party("Derthert's Party", "4314"));
            siege.DefenderPartyList.Add(Party("Garrison of Vostrum", "512"));
            siege.DefenderPartyList.Add(Party("Militia of Vostrum", "300"));
            return siege;
        }

        /// <summary>Two parties met on the map.</summary>
        private static FakeEncounter Meeting()
        {
            var meeting = new FakeEncounter
            {
                AttackerPartyCountLbl = "40",
                DefenderPartyCountLbl = "30",
                PowerComparer = new FakePowerLevels(attackers: 50, defenders: 25),
            };
            meeting.AttackerPartyList.Add(Party("The avenger's Party", "40"));
            meeting.DefenderPartyList.Add(Party("Looters", "30"));
            return meeting;
        }

        /// <summary>The panel's list as the catalog's screen makes it.</summary>
        private ListSource Panel(FakeEncounter encounter)
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);
            return registry.Find(Overlay + "EncounterMenuOverlayVM")!.CustomListSource!(encounter, Log)!;
        }

        [Fact]
        public void InASiege_EachSideReadsItsMenItsNumbersAndItsParties()
        {
            ListSource panel = Panel(Siege());

            Assert.Equal(
                new[]
                {
                    "Attackers: 4434",
                    "Power 84%",
                    "Morale 100.0",
                    "Food 35 days",
                    "The avenger's Party, 120",
                    "Derthert's Party, 4314",
                    "Defenders: 812",
                    "Power 16%",
                    "Morale 48.5",
                    "Food 12 days",
                    "Walls 20000",
                    "Garrison of Vostrum, 512",
                    "Militia of Vostrum, 300",
                },
                Spoken(panel));
            Assert.Equal(new[] { 0, 6 }, Enumerable.Range(0, panel.Count()).Where(row => Marks(panel)[row] == RowMarks.Heading));
        }

        /// <summary>The game keeps morale, food and walls from a siege, and draws them in none but one. Ships at anchor stand in no fight on land.</summary>
        [Fact]
        public void InAnEncounterOnTheMap_ThereAreTheMenAndThePower()
        {
            FakeEncounter meeting = Meeting();
            meeting.AttackerPartyMorale = "100.0";
            meeting.DefenderWallHitPoints = "20000";
            meeting.AttackerShipCount = 3;

            Assert.Equal(
                new[] { "Attackers: 40", "Power 67%", "The avenger's Party, 40", "Defenders: 30", "Power 33%", "Looters, 30" },
                Spoken(Panel(meeting)));
        }

        /// <summary>At sea the screen counts the ships under the men, for a side that has any.</summary>
        [Fact]
        public void AtSea_ASidesShipsFollowItsPower()
        {
            FakeEncounter meeting = Meeting();
            meeting.IsNaval = true;
            meeting.AttackerShipCount = 3;
            meeting.AttackerShipNumHint = Hover("Light Ship", "3");
            meeting.AttackerPartyList[0] = Party("The avenger's Party", "40", ships: 3);
            ListSource panel = Panel(meeting);

            Assert.Equal(
                new[]
                {
                    "Attackers: 40", "Power 67%", "3 ships", "The avenger's Party, 40, 3 ships",
                    "Defenders: 30", "Power 33%", "Looters, 30",
                },
                Spoken(panel));
            Assert.Equal("Light Ship: 3", panel.AdjustAt!(2, 1));
        }

        /// <summary>
        /// Where a party hides its numbers the screen shows "?" for them, and the game draws a bar
        /// that says nothing: all of it the defenders' (EncounterMenuOverlayVM.UpdateLists).
        /// </summary>
        [Theory]
        [InlineData("40", "?")]
        [InlineData("?", "30")]
        public void WhereAPartyHidesItsNumbers_NoPowerIsSaid(string attackers, string defenders)
        {
            FakeEncounter meeting = Meeting();
            meeting.AttackerPartyCountLbl = attackers;
            meeting.DefenderPartyCountLbl = defenders;
            meeting.PowerComparer = new FakePowerLevels(attackers: 0, defenders: 1);

            Assert.Equal(
                new[] { $"Attackers: {attackers}", "The avenger's Party, 40", $"Defenders: {defenders}", "Looters, 30" },
                Spoken(Panel(meeting)));
        }

        /// <summary>No bar, or one of no strength at all, is no number to say.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WithoutABar_NoPowerIsSaid(bool ofNothing)
        {
            FakeEncounter meeting = Meeting();
            meeting.PowerComparer = ofNothing ? new FakePowerLevels(0, 0) : null;

            Assert.DoesNotContain(Spoken(Panel(meeting)), row => row.StartsWith("Power", StringComparison.Ordinal));
        }

        /// <summary>What the mouse shows over a number, as on the settlement panel.</summary>
        [Fact]
        public void Right_ReadsWhatTheMouseShowsOverANumber()
        {
            ListSource panel = Panel(Siege());

            Assert.Equal(
                new[]
                {
                    "Infantry: 2900", "Average Morale: 100.0", "Average Days Until Food Runs Out: 35",
                    "Infantry: 500", "Average Morale: 48.5", "Settlement Food Stocks: 210", "Wall Level: 2",
                },
                new[] { 0, 2, 3, 6, 8, 9, 10 }.Select(row => panel.AdjustAt!(row, 1)));
            Assert.Null(panel.AdjustAt!(0, -1));
        }

        /// <summary>The mouse shows over the bar only what it is called, and the row has said that.</summary>
        [Fact]
        public void Right_OnThePower_SaysThatThereIsNoMore()
        {
            ListSource panel = Panel(Siege());

            Assert.Equal("No details.", panel.AdjustAt!(1, 1));
            Assert.Null(panel.AdjustAt!(1, -1));
        }

        /// <summary>
        /// Round 164: the portraits are the settlement panel's own (GameMenuPartyItem.xml, v1.5.7),
        /// with the picture of a feud and an enemy's red name, and the mouse shows the party's tooltip over each. A
        /// besieged place stands among the parties, and has its own.
        /// </summary>
        [Fact]
        public void Period_ReadsWhatTheMouseShowsOverAPortraitAndANumber()
        {
            FakeEncounter siege = Siege();
            ((FakePortrait)siege.AttackerPartyList[1]).HasBloodFeud = true;
            ((FakePortrait)siege.AttackerPartyList[1]).IsEnemy = true;
            siege.DefenderPartyList.Insert(0, new FakePortrait(null, "Vostrum", string.Empty) { Settlement = "The town Vostrum" });
            ScreenInPlay play = Play(siege);

            Assert.Equal(new[] { "Derthert's Party, hostile, Has Blood Feud, 4314, 6 of 14" }, StandOn(play, 5));
            Assert.Equal(new[] { "The men of Derthert's Party (True, False)" }, play.SaidAt(Key.Period));
            Assert.Equal(new[] { "Vostrum, 12 of 14" }, StandOn(play, 11));
            Assert.Equal(new[] { "The town Vostrum ()" }, play.SaidAt(Key.Period));
            StandOn(play, 2);
            Assert.Equal(new[] { "Average Morale: 100.0" }, play.SaidAt(Key.Period));
        }

        /// <summary>
        /// A click on a portrait of this panel opens the page of the party's leader
        /// (EncounterOverlay.xml, v1.5.7), as a right click does on the settlement's. The mod has
        /// one key for pages.
        /// </summary>
        [Fact]
        public void CtrlPeriod_OpensThePageThatAClickOnThePortraitOpens()
        {
            FakeEncounter meeting = Meeting();
            int opened = 0;
            ((FakePortrait)meeting.AttackerPartyList[0]).AsItsPageOpens = () => opened++;
            ScreenInPlay play = Play(meeting);
            StandOn(play, 2);

            play.SaidAt(Key.Period, Key.LeftControl);

            Assert.Equal(1, opened);
        }

        private ScreenInPlay Play(FakeEncounter encounter)
        {
            var registry = new ScreenDescriptorRegistry();
            var noGame = new KnownScreens.NoGame();
            KnownScreens.RegisterAll(registry, new ModSettings(), noGame, noGame, noGame, noGame, tooltips: new FakeGameTooltips());
            return new ScreenInPlay(registry.Find(Overlay + "EncounterMenuOverlayVM")!, encounter, Log);
        }

        /// <summary>The cursor goes to the n-th row, and what is said as it lands there.</summary>
        private static string[] StandOn(ScreenInPlay play, int row)
        {
            play.Said(play.Keys.FocusHeader);
            for (int step = 0; step < row; step++)
            {
                play.Said(play.Keys.MoveNext);
            }

            return play.Said(play.Keys.MoveNext);
        }

        /// <summary>The game counts anew while the panel is up.</summary>
        [Fact]
        public void TheNumbers_AreReadAsTheyAreThen()
        {
            FakeEncounter siege = Siege();
            ListSource panel = Panel(siege);
            siege.DefenderPartyCountLbl = "790";
            siege.DefenderWallHitPoints = "18250";

            Assert.Equal("Defenders: 790", panel.TextAt(6));
            Assert.Equal("Walls 18250", panel.TextAt(10));
        }

        /// <summary>A key that nobody is told of is no key.</summary>
        /// <summary>
        /// A party that joins one side during a siege makes that side's list longer, and the other side
        /// stands below it (EncounterMenuOverlayVM.UpdateLists, read from the game's code, v1.5.7). The
        /// cursor stays on its party (round 179).
        /// </summary>
        [Fact]
        public void APartyThatJoinsWhileThePanelIsRead_LeavesTheCursorOnItsRow()
        {
            FakeEncounter siege = Siege();
            ListNavigator navigator = CursorOn(Panel(siege), "Garrison of Vostrum");

            siege.AttackerPartyList.Add(Party("Ira's Party", "95"));

            Assert.Equal("Militia of Vostrum, 300, 14 of 14", navigator.MoveNext());
        }

        [Fact]
        public void EveryRow_HasAnIdentityOfItsOwn()
        {
            FakeEncounter siege = Siege();
            siege.IsNaval = true;
            siege.AttackerShipCount = 3;
            siege.DefenderShipCount = 1;

            AssertEveryRowHasAnIdentityOfItsOwn(Panel(siege));
        }

        [Fact]
        public void TheHint_NamesRightAndTheWayBack()
        {
            var registry = new ScreenDescriptorRegistry();
            KnownScreens.RegisterAll(registry);

            Assert.Equal(
                "Browse the sides of this encounter. Right reads a number's breakdown. Period reads more. Slash returns to the menu.",
                registry.Find(Overlay + "EncounterMenuOverlayVM")!.DynamicAttachHint!(new object(), Log));
        }

        /// <summary>Space has nothing to do in the panel, and says so on every row.</summary>
        [Fact]
        public void Space_SaysThatThereIsNoAction()
        {
            ListSource panel = Panel(Siege());
            var rows = new ListNavigator(panel);
            Assert.NotEmpty(Rows(panel));

            foreach (int row in Enumerable.Range(0, panel.Count()))
            {
                Assert.Equal("No action here.", rows.Activate(row).Announcement);
            }
        }
    }
}
