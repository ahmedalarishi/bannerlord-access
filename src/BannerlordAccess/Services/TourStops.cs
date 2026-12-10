using System.Collections.Generic;
using BannerlordAccess.Abstractions;
using BannerlordAccess.Abstractions.Adapters;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The unattended tour's screens, in the order it visits them, and the names of the map
    /// screen that it reads (round 131). Every name was read from the game's code, v1.5.7:
    /// the map's bar opens a screen through its element, as a click on the bar does, and the
    /// call a screen's Escape ends in is the one its own key handling makes when nothing else
    /// is open on it. The bar's elements are named by their types, which a contract test can
    /// hold to the game, as it holds every other name here.
    /// </summary>
    public static class TourStops
    {
        /// <summary>The campaign map's screen, which stays the top one under a view of its own.</summary>
        public const string MapScreen = GameLocation.MapScreenTypeFullName;

        /// <summary>The map screen's flag that says it is ready to draw.</summary>
        public const string MapReady = "IsReady";

        /// <summary>The map screen's handler of its bar, the game's INavigationHandler.</summary>
        public const string MapBar = "NavigationHandler";

        /// <summary>Where the types of the bar's elements stand: one type for each element.</summary>
        private const string Bar = "SandBox.View.Map.Navigation.NavigationElements.";

        /// <summary>
        /// The map screen's flags for a popup or a mode of its own. While one is up, the map's
        /// own keys open nothing, and the tour does not know it: it stops.
        /// </summary>
        public static readonly IReadOnlyList<string> MapPopups = new[]
        {
            "IsInBattleSimulation",
            "IsInTownManagement",
            "IsInHideoutTroopManage",
            "IsInArmyManagement",
            "IsInRecruitment",
            "IsInCampaignOptions",
            "IsMarriageOfferPopupActive",
            "IsMapCheatsActive",
            "IsMapIncidentActive",
            "IsHeirSelectionPopupActive",
            "IsOverlayContextMenuEnabled",
        };

        /// <summary>The screens, in the order of a tour.</summary>
        public static readonly IReadOnlyList<TourStop> All = new[]
        {
            new TourStop("the character screen", "SandBox.GauntletUI.GauntletCharacterDeveloperScreen", "CloseCharacterDeveloperScreen")
            {
                BarElement = Bar + "CharacterDeveloperNavigationElement",
            },
            new TourStop("the inventory", "SandBox.GauntletUI.GauntletInventoryScreen", "ExecuteCancel")
            {
                BarElement = Bar + "InventoryNavigationElement",
            },
            new TourStop("the party screen", "SandBox.GauntletUI.GauntletPartyScreen", "HandleCancelInput")
            {
                BarElement = Bar + "PartyNavigationElement",
            },
            new TourStop("the quests", "SandBox.GauntletUI.GauntletQuestsScreen", "_dataSource.ExecuteClose")
            {
                BarElement = Bar + "QuestsNavigationElement",
            },
            new TourStop("the clan screen", "SandBox.GauntletUI.GauntletClanScreen", "CloseClanScreen")
            {
                BarElement = Bar + "ClanNavigationElement",
            },
            new TourStop("the kingdom screen", "SandBox.GauntletUI.GauntletKingdomScreen", "CloseKingdomScreen")
            {
                BarElement = Bar + "KingdomNavigationElement",
            },
            new TourStop("the encyclopedia", MapScreen, "EncyclopediaScreenManager.CloseEncyclopedia")
            {
                OpenCall = "OpenEncyclopedia",
                OpenFlag = "EncyclopediaScreenManager.IsEncyclopediaOpen",
            },
            new TourStop("the game's options", "TaleWorlds.MountAndBlade.GauntletUI.GauntletOptionsScreen", "_dataSource.ExecuteCancel")
            {
                OpenCall = "OpenOptions",
            },
            new TourStop("the escape menu", MapScreen, "CloseEscapeMenu")
            {
                BarElement = Bar + "EscapeMenuNavigationElement",
                OpenFlag = "IsEscapeMenuOpened",
            },
        };
    }
}
