using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The hint of a game menu, from what the menu has (round 150). Slash reaches the panel the
    /// game shows beside the menu, and Tab runs the option the game marks as leaving, which
    /// carries the key's sign: "Leave" in a town, "Back to town center" in its keep, and none
    /// where bandits block the way (MapScreen.OnFrameTick and GameMenuVM.Refresh, read from the
    /// game's code, v1.5.7). Every menu said the settlement panel and leaving the settlement
    /// before.
    /// </summary>
    public static class MenuHint
    {
        /// <summary>The keys of a menu with options.</summary>
        public const string Browse = "Up and down browse options, Space selects.";

        /// <summary>
        /// A menu with nothing to choose where the game runs time, such as captivity's wait (round
        /// 152): the game's own Space pauses and runs time there (MapScreen.BeforeTick, read from
        /// the game's code, v1.5.7), and the map's keys that only read reach under the menu.
        /// </summary>
        public const string TimeRuns = "Space pauses or runs time. The brackets, M and Period read the map around you.";

        /// <param name="panel">The panel beside the menu, by the mod's name for it, or null for none.</param>
        /// <param name="leaveOption">The option the game marks as leaving, by its text, or null for none.</param>
        /// <param name="hasOptions">Whether the menu has options to browse: captivity's wait has none.</param>
        /// <param name="timeRuns">Whether the game runs time in the menu and reads its own time keys there.</param>
        public static string Compose(string? panel, string? leaveOption, bool hasOptions, bool timeRuns)
        {
            var pieces = new List<string>();
            if (hasOptions)
            {
                pieces.Add(Browse);
            }
            else if (timeRuns)
            {
                pieces.Add(TimeRuns);
            }

            if (panel != null)
            {
                pieces.Add($"Slash opens the {panel}");
            }

            if (!string.IsNullOrWhiteSpace(leaveOption))
            {
                pieces.Add($"Tab chooses {leaveOption}");
            }

            return Sentences.Finish(Sentences.Join(pieces));
        }

        /// <summary>The panel the game shows beside a menu of this overlay type (GameMenu.MenuOverlayType, v1.5.7), by the mod's name for it; null for none.</summary>
        public static string? PanelOf(string? overlayType) => overlayType switch
        {
            "SettlementWithParties" or "SettlementWithCharacters" or "SettlementWithBoth" => "settlement panel",
            "Encounter" => "encounter panel",
            _ => null,
        };
    }
}
