namespace BannerlordAccess.Narration
{
    /// <summary>
    /// What is behind a row whose page of the encyclopedia cannot come at the key (round 164): the
    /// mod's own panel that it stands on has to be gone first. The key asks it, and not the game's
    /// method: that one answers nothing, and where no page has come by its end the key says that
    /// there is none.
    /// </summary>
    internal interface IPageThatWaits
    {
        /// <summary>Has the page opened once nothing is in its way. False where the game has none: then nothing happens.</summary>
        bool OpenLater();
    }
}
