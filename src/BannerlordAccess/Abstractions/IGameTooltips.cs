namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What the mouse shows over a thing of the game's, wherever a screen draws one (round 164): a
    /// party, a person or a settlement. The game has a tooltip for each kind of thing, and a
    /// screen asks for it with the thing itself and a few switches (InformationManager.ShowTooltip,
    /// read from the game's code, v1.5.7). Which thing and which switches is each screen's to know.
    /// </summary>
    public interface IGameTooltips
    {
        /// <summary>The thing's tooltip in words, or null where the game shows none.</summary>
        /// <param name="thing">The game's own object, such as the party behind a portrait.</param>
        /// <param name="switches">What the screen hands the game beside it at a hover, in the game's order.</param>
        string? Over(object thing, params object[] switches);
    }
}
