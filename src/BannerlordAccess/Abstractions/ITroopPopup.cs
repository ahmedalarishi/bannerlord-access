namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The popup a sighted player hovers on a troop's card, as the recruiting screen has one for
    /// each volunteer (round 164). The game makes it while the mouse rests there, so no view model
    /// holds it. The game's side asks the game's own code for it; the tests set what it says.
    /// </summary>
    public interface ITroopPopup
    {
        /// <summary>What the popup says under the troop's name: its tier, what its next rank takes, its wage and its skills; null where there is none.</summary>
        string? Stats(object? troop);

        /// <summary>The sentence that stands there in its place while a notable likes the player too little, with the relation there is and the one it takes; null where the game gives none.</summary>
        string? TooLittleRelation(int have, int need);
    }
}
