using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Tests.Fakes
{
    /// <summary>
    /// The panel of the player's army on the campaign map: its cohesion, its food and its men with
    /// what the mouse shows over each, and its parties, the leader's first. As it starts, the
    /// player follows the king's army, and has a companion's party on its way to it.
    /// </summary>
    [StandsFor("TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay.ArmyMenuOverlayVM")]
    internal sealed class FakeArmyOverlay : FakeMenuOverlay
    {
        /// <summary>What the game writes as the description of a party on the march: what it does, then three lines with the colon behind a space (v1.5.7).</summary>
        public const string OnTheMarch = "Following Derthert's Army.\nFood : 12\nSpeed : 4.50\nView Distance : 9";

        public FakeArmyOverlay()
        {
            Leader = new FakePortrait(this, "Derthert's Party", OnTheMarch) { PartySizeLbl = "95", IsLeader = true };
            Player = new FakePortrait(this, "Ira's Party", OnTheMarch) { PartySizeLbl = "120" };
            Late = new FakePortrait(this, "Aldric's Party", OnTheMarch, (8, "Escort the Caravan"))
            {
                PartySizeLbl = "64",
                ShipCount = 2,
                IsMergedWithArmy = false,
                LocationText = "Distance to Army Leader: 5 hours",
            };
            foreach (FakePortrait party in new[] { Leader, Player, Late })
            {
                party.Actions.Add(new FakePopupAction("Show in encyclopedia", identifier: "Encyclopedia"));
                PartyList.Add(party);
            }

            Leader.Actions.InsertRange(0, new[]
            {
                new FakePopupAction("Donate Troops", identifier: "DonateTroops"),
                new FakePopupAction("Talk to Party Leader", identifier: "ConverseWithLeader"),
            });
        }

        [OnlyInTheFake]
        public FakePortrait Leader { get; }

        [OnlyInTheFake]
        public FakePortrait Player { get; }

        [OnlyInTheFake]
        public FakePortrait Late { get; }

        public int Cohesion { get; set; } = 64;

        /// <summary>The game's: at 30 and below the bar changes its color.</summary>
        public bool IsCohesionWarningEnabled { get; set; }

        public FakeBasicTooltip? CohesionHint { get; set; } = new FakeBasicTooltip(() => new List<object>
        {
            new FakeTooltipRow("Cohesion", "64.37", title: true),
            new FakeTooltipRow("Number of Parties", "-1.5"),
            new FakeTooltipRow("Expected Change", "-3.5"),
        });

        public int Food { get; set; } = 1250;

        public FakeBasicTooltip? FoodHint { get; set; } = new FakeBasicTooltip(() => new List<object>
        {
            new FakeTooltipRow("Army's Food", "1250.4", title: true),
            new FakeTooltipRow("Expected Change", "-32.5"),
            new FakeTooltipRow(string.Empty, string.Empty),
            new FakeTooltipRow("Derthert's Party", "12"),
            new FakeTooltipRow("Average Days Until Food Runs Out", "9"),
        });

        /// <summary>The game's list for a person's quests. This panel has it too, and never fills it (v1.5.7).</summary>
        public List<object> IssueList { get; } = new List<object>();

        /// <summary>The fit men, and the wounded with their letter.</summary>
        public string ManCountText { get; set; } = "812 + 34w";

        /// <summary>This one's title row has its name where the others have their number (CampaignUIHelper.GetArmyManCountTooltip, v1.5.7).</summary>
        public FakeBasicTooltip? ManCountHint { get; set; } = new FakeBasicTooltip(() => new List<object>
        {
            FakeTooltipRow.Title("Troops in Army"),
            new FakeTooltipRow("Infantry", " 400 + 20w"),
            new FakeTooltipRow("Ranged", " 412"),
            new FakeTooltipRow("Total", "846"),
        });

        /// <summary>Whether the player leads the army: the button to its management shows then.</summary>
        public bool IsPlayerArmyLeader { get; set; }

        public bool CanManageArmy { get; set; }

        public FakeHint ManageArmyHint { get; } = new FakeHint();

        public List<object> PartyList { get; } = new List<object>();

        /// <summary>The player leads the army instead, and may dismiss the others from it.</summary>
        [OnlyInTheFake]
        public FakeArmyOverlay LedByThePlayer()
        {
            IsPlayerArmyLeader = true;
            CanManageArmy = true;
            Leader.IsLeader = false;
            Player.IsLeader = true;
            PartyList.Remove(Player);
            PartyList.Insert(0, Player);
            foreach (FakePortrait party in new[] { Leader, Late })
            {
                party.Actions.Insert(0, new FakePopupAction("Dismiss from Army", identifier: "ArmyDismiss"));
            }

            return this;
        }

        /// <summary>The game's (v1.5.7): it opens the management for the army's leader alone.</summary>
        public void ExecuteOpenArmyManagement()
        {
            if (IsPlayerArmyLeader)
            {
                Taken.Add("The army's management");
                AsItIsTaken?.Invoke("ExecuteOpenArmyManagement");
            }
        }
    }

    /// <summary>The campaign map's panel of the army, put up and taken away by the test.</summary>
    internal sealed class FakeArmyPanel : IArmyPanel
    {
        /// <summary>The panel's view model; null while the player is in no army.</summary>
        public object? OnTheMap { get; set; }

        public object? Shown() => OnTheMap;
    }
}
