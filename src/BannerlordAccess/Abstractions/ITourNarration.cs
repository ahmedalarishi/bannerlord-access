namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// What an unattended tour needs of the mod's narration (round 131): a look at the screen
    /// on top, and the Down arrow's gesture. The narration coordinator stands behind it in the
    /// game, a fake under the offline tests.
    /// </summary>
    public interface ITourNarration
    {
        /// <summary>The screen the mod narrates on top, read live; null when it narrates none.</summary>
        TopScreenProbe? ProbeTop();

        /// <summary>The Down arrow: the next row, announced as a player hears it.</summary>
        void MoveNext();
    }
}
