using BannerlordAccess.Abstractions;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What the player chose last on the campaign map, with the brackets or with a key that acts on
    /// the choice, such as M or G, as its row was read then (round 158). Each of these keys makes a
    /// new one, also for the same place: what is said once for a choice may be said again for the
    /// next.
    ///
    /// Of the row only the name is ever said again. Where the party is gone, the player knows it by
    /// that name, and one that is no more has none to ask for. And it stands before the ground where
    /// the game turns its camera to a notice's place, in the moment that chose the place (round 162).
    /// Whatever else is said of the choice is read anew.
    /// </summary>
    internal sealed class MapChoice
    {
        public MapChoice(MapDestination destination)
        {
            Destination = destination;
        }

        public MapDestination Destination { get; }

        /// <summary>The player has been told that this party is out of sight.</summary>
        public bool IsSaidToBeOutOfSight { get; set; }
    }
}
