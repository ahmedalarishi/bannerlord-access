using System.Collections.Generic;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// The words for the panel of the player's army on the campaign map (round 160): the game's for
    /// its numbers and its button, which the screen shows as pictures, and the mod's for the rest.
    /// Pure, with tests.
    /// </summary>
    internal static class ArmyPanelWords
    {
        /// <summary>The panel's name.</summary>
        internal const string Panel = "Army panel";

        /// <summary>The panel's keys.</summary>
        internal const string Hint = "Browse the army's numbers and parties. Right reads a number's breakdown. "
            + "Space opens a party's popup, which Left closes. {Period} reads more. Escape closes the panel.";

        internal const string Closed = "Army panel closed.";

        /// <summary>The player's party belongs to no army, so the map has no such panel.</summary>
        internal const string NoArmy = "You are in no army.";

        // The titles of what the mouse shows over the three numbers' pictures, the same texts by the
        // same ids (CampaignUIHelper's tooltips of an army, read from the game's code, v1.5.7).
        internal static readonly GameText Cohesion = new GameText("iZ3w6opW", "Cohesion");
        internal static readonly GameText Food = new GameText("ptTtBHU1", "Army's Food");
        internal static readonly GameText Men = new GameText("DRJOxrRF", "Troops in Army");

        /// <summary>
        /// The button to the army's management is a picture as well, and the mouse shows nothing
        /// over it but why it is grey. This is the title of the screen it opens (str_army_management,
        /// v1.5.7).
        /// </summary>
        internal static readonly GameText Management = new GameText("pPRYdrk7", "Army Management");

        /// <summary>
        /// What the portrait of an army's party shows by its look alone (ArmyOverlay.xml, v1.5.7):
        /// a frame around the leader's, and a picture on one that has not reached the army yet.
        /// </summary>
        internal static IEnumerable<string> Marks(bool leads, bool hasReachedTheArmy)
        {
            if (leads)
            {
                yield return "leader";
            }

            if (!hasReachedTheArmy)
            {
                yield return "on the way";
            }
        }
    }
}
