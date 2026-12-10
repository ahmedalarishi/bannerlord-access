namespace BannerlordAccess.Audio
{
    /// <summary>
    /// How a sound device lays the sound out: the renderings a player chooses among, and one
    /// for the tests. Declared beside the choice that names it (round 132); the device in the
    /// adapters takes it when it is made.
    /// </summary>
    internal enum RenderLayout
    {
        /// <summary>Two channels, plain panning.</summary>
        Stereo,

        /// <summary>Two channels, rendered for headphones with the library's ear data.</summary>
        Binaural,

        /// <summary>
        /// Four channels that keep every direction apart (first-order ambisonics): the
        /// whole sound, then its share to the left, upward, and ahead. Not for listening:
        /// the tests read the direction of a sound from it on all three axes.
        /// </summary>
        AllDirections,

        /// <summary>
        /// Two channels, rendered for headphones with the mod's own ear data
        /// (<c>Audio/HeadModel</c>, written as a file by <c>Audio/EarDataFile</c>): the
        /// plan's third rendering, to be compared with the library's by ear.
        /// </summary>
        BinauralHeadModel,
    }
}
