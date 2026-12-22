namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The panel that the campaign map shows while the player's party belongs to an army (round
    /// 160): the army's cohesion, its food, its men and its parties.
    /// </summary>
    internal interface IArmyPanel
    {
        /// <summary>
        /// The view model of the panel that is on the map now, also under a menu, asked anew at each
        /// call. Null while there is none: the player is in no army, or the map is not on top, or the
        /// panel was not found, which the log says.
        /// </summary>
        object? Shown();
    }
}
