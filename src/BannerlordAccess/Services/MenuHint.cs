using System.Collections.Generic;
using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The hint of a game menu, from what the menu has (round 150). Slash reaches the panel the
    /// game shows beside the menu, and Tab runs the option the game marks as leaving, which
    /// carries the key's sign: "Leave" in a town, "Back to town center" in its keep, and none
    /// where bandits block the way (MapScreen.OnFrameTick and GameMenuVM.Refresh, read from the
    /// game's code, v1.5.7). Every menu said the settlement panel and leaving the settlement
    /// before. Each key's words are a part of their own (round 155): where the game changes the
    /// menu in place, only the parts that changed are said behind its text.
    /// </summary>
    public static class MenuHint
    {
        /// <summary>The keys of a menu with options.</summary>
        public const string Browse = "Up and down browse options, Space selects.";

        /// <summary>
        /// Under a menu with nothing to choose where the game runs time, such as captivity's wait
        /// (round 152), and on the map that a player turned to from one with options (round 158):
        /// the game's own Space pauses and runs time there (MapScreen.BeforeTick, read from the
        /// game's code, v1.5.7).
        /// </summary>
        private static readonly KeySentence SpaceRunsTime = KeySentence.OfTheGames(
            "Space pauses or runs time.", "{0} pauses or runs time.", GameKeyId.TimeTogglePause);

        /// <summary>On the map that a player turned to from a menu in which the game runs no time (round 159): it takes none of its time keys there, so none is named.</summary>
        private static readonly KeySentence TimeStandsStill = KeySentence.Plain("Time stands still.");

        /// <summary>And there the map's keys that only read reach. They are the player's (round 153).</summary>
        private static readonly KeySentence TheMapIsRead = KeySentence.OfEach(
            "The brackets, M and Period read the map around you.", null,
            MapActions.NextDestination, MapActions.PreviousDestination, MapActions.RepeatDestination, MapActions.Spot);

        /// <summary>
        /// A menu with options where the game runs time, such as a siege's (round 158): Space
        /// chooses there, and these keys are the game's for time alone. Without them nothing told
        /// a player how to start time again that had stopped by itself.
        /// </summary>
        private static readonly KeySentence TimeBesideOptions = KeySentence.OfTheGames(
            "1 pauses time, 2 and 3 run it.", "{0} pauses time, {1} and {2} run it.", GameKeyId.TimeStop, GameKeyId.TimeNormal, GameKeyId.TimeFastForward);

        /// <summary>One key turns from a menu to the map, and back (round 158, the owner's word), also from one that does not wait (round 159).</summary>
        private static readonly KeySentence TurnsToTheMap = KeySentence.Of(MapActions.TurnToTheMap, "{0} turns to the map.");

        private static readonly KeySentence ReturnsToTheMenu = KeySentence.Of(MapActions.TurnToTheMap, "{0} returns to the menu.");

        /// <summary>What the key for the map says in a menu that leaves the map its keys as it is, such as captivity's wait: there is nothing to turn from.</summary>
        internal const string TheMapHasItsKeys = "The map's keys work here already.";

        /// <param name="panel">The panel beside the menu, by the mod's name for it, or null for none.</param>
        /// <param name="leaveOption">The option the game marks as leaving, by its text, or null for none.</param>
        /// <param name="hasOptions">Whether the menu has options to browse: captivity's wait has none.</param>
        /// <param name="timeRuns">Whether the game runs time in the menu and reads its own time keys there.</param>
        /// <param name="keys">The keys the player has, which the hint names. Left out, the keys as they come.</param>
        /// <param name="then">The list of the mod's own that Slash goes on to behind the panel, or null while it has nothing in it.</param>
        /// <param name="turnsToTheMap">Whether the player can turn from the menu to the map's keys now.</param>
        internal static IReadOnlyList<string> Parts(
            string? panel, string? leaveOption, bool hasOptions, bool timeRuns, KeyBindings? keys = null, string? then = null, bool turnsToTheMap = false)
        {
            keys ??= new KeyBindings(KeyActions.All);
            var parts = new List<string>();
            if (hasOptions)
            {
                parts.Add(Browse);
            }

            if (timeRuns)
            {
                AddWhatIsSaid(parts, KeySentence.Say(keys, hasOptions ? new[] { TimeBesideOptions } : new[] { SpaceRunsTime, TheMapIsRead }));
            }

            if (turnsToTheMap)
            {
                AddWhatIsSaid(parts, TurnsToTheMap.In(keys));
            }

            string? behindSlash = panel == null || then == null ? panel ?? then : $"{panel}, then the {then}";
            if (behindSlash != null)
            {
                parts.Add(SlashOpens(behindSlash));
            }

            if (!string.IsNullOrWhiteSpace(leaveOption))
            {
                AddWhatIsSaid(parts, ChoosesTheWayOut(leaveOption!).In(keys));
            }

            return parts;
        }

        /// <summary>
        /// The game's key for the option it marks as leaving, as the game binds it now (round
        /// 158); nothing where it binds none. The option's words are the game's: a brace in them
        /// is no place for a key.
        /// </summary>
        private static KeySentence ChoosesTheWayOut(string option)
        {
            string chooses = Sentences.Finish("chooses " + option);
            return KeySentence.OfTheGames("Tab " + chooses, "{0} " + chooses.Replace("{", "{{").Replace("}", "}}"), GameKeyId.Leave);
        }

        /// <summary>A sentence that says nothing for the keys of now is no part.</summary>
        private static void AddWhatIsSaid(List<string> parts, string said)
        {
            if (said.Length > 0)
            {
                parts.Add(said);
            }
        }

        /// <summary>What is said as the player turns from a menu to the map: where they are, the keys there, what becomes of time, and the way back.</summary>
        internal static string OnTheMap(KeyBindings keys, bool timeRuns) =>
            "Map. " + KeySentence.Say(keys, new[] { TheMapIsRead, timeRuns ? SpaceRunsTime : TimeStandsStill, ReturnsToTheMenu });

        /// <summary>What a key of the menu's own says while the player is on the map, where it rests.</summary>
        internal static string AtRestOnTheMap(KeyBindings keys) => "On the map. " + ReturnsToTheMenu.In(keys);

        /// <summary>Where Slash goes from the panel beside a menu: on to the list of the mod's own, while that has something in it, or back.</summary>
        internal static string FromThePanel(string? then) => then == null ? KeyNames.In("{Slash} returns to the menu.") : SlashOpens(then);

        private static string SlashOpens(string what) => KeyNames.In("{Slash} opens the ") + what + ".";

        /// <summary>The panel the game shows beside a menu of this overlay type (GameMenu.MenuOverlayType, v1.5.7), by the mod's name for it; null for none.</summary>
        public static string? PanelOf(string? overlayType) => overlayType switch
        {
            "SettlementWithParties" or "SettlementWithCharacters" or "SettlementWithBoth" => "settlement panel",
            "Encounter" => "encounter panel",
            _ => null,
        };
    }
}
