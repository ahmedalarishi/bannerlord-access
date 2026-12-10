namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The timing of the mod's work in a frame a key went down (round 115), behind a seam so
    /// that the mod's frame runs under the tests (round 132).
    /// </summary>
    public interface IKeyPressTiming
    {
        /// <summary>The clock's reading at the start of the work.</summary>
        long Start();

        /// <summary>The work is done: a slow one is written to the log, with where it was.</summary>
        void Finish(long started, string place);
    }
}
