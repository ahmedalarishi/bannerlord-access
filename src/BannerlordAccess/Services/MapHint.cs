namespace BannerlordAccess.Services
{
    /// <summary>
    /// The line the campaign map begins with, once: the map's keys in short sentences. Each key
    /// it names is the player's (round 153, <see cref="KeySentence"/>), so it moved here from the
    /// root, which says it.
    /// </summary>
    internal static class MapHint
    {
        private static readonly KeySentence[] Parts =
        {
            KeySentence.Plain("Campaign map."),
            KeySentence.OfEach(
                "F1 date, F2 gold and party, F3 location, F4 character.", null,
                MapActions.DateAndTime, MapActions.Resources, MapActions.WhereYouAre, MapActions.Character),
            KeySentence.OfEach(
                "Brackets choose destinations, G travels.", null,
                MapActions.NextDestination, MapActions.PreviousDestination, MapActions.Travel),
        };

        /// <summary>The line, with the keys the player has.</summary>
        internal static string Arrival(KeyBindings keys) => KeySentence.Say(keys, Parts);
    }
}
