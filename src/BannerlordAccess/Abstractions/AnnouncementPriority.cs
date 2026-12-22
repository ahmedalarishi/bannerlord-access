namespace BannerlordAccess.Abstractions
{
    /// <summary>How a spoken line stands to the one before it: whether it cuts that off, and whether it may be dropped.</summary>
    public enum AnnouncementPriority
    {
        /// <summary>Cuts off what is being said, and is said also when the same words were just spoken: an answer to a key.</summary>
        Interrupt,

        /// <summary>
        /// Waits behind what is being said: a screen that opens or changes. The same words within
        /// half a second are dropped, as a screen tells each of its changes by itself.
        /// </summary>
        High,

        /// <summary>The default, and the game's message log: waits and is dropped as High is.</summary>
        Normal,

        /// <summary>Waits behind what is being said, and is said also when the same words were just spoken: a line that was cut off.</summary>
        Again,

        /// <summary>
        /// Cuts off lines of the game's message log, and waits behind everything else, the answer to
        /// a key above all: an enemy that comes into sight (round 158). Said also when the same
        /// words were just spoken.
        /// </summary>
        Warning,
    }
}
