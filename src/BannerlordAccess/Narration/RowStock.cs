using System;

namespace BannerlordAccess.Narration
{
    /// <summary>
    /// How many a row holds, where an arrow takes them away and the last one takes the row with
    /// it, as in a trade (round 155). While some are left, a step reads the row again with its new
    /// number. With the last one there is no row left to read: all that went since the arrow was
    /// pressed is said in its place, "Moved 12 Grain." That sum is the hold's and ends with it
    /// (NarrationCoordinator.HeldArrows.cs). The rows of such a list have identities, so the
    /// cursor stays where the row stood, and a held arrow does not go on with the next one.
    /// </summary>
    public sealed class RowStock
    {
        /// <param name="left">How many there are now. It has to answer once the row has left the list as well.</param>
        /// <param name="allGone">What is said once the last one has gone, given how many went.</param>
        public RowStock(Func<int> left, Func<int, string> allGone)
        {
            Left = left;
            AllGone = allGone;
        }

        public Func<int> Left { get; }

        public Func<int, string> AllGone { get; }
    }
}
