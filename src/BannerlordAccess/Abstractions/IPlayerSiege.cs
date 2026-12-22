namespace BannerlordAccess.Abstractions
{
    /// <summary>
    /// The siege the player takes part in (round 158): what the map draws over it and no menu
    /// writes. The siege menu's text ends with how far the camp is. The game adapter reads it
    /// anew at every call; the tests set it.
    /// </summary>
    public interface IPlayerSiege
    {
        /// <summary>The siege as it is now; null where the player is in none, and where it cannot be read.</summary>
        PlayerSiegeState? Read();
    }

    /// <summary>The player's siege at one moment, as their side of it is shown to them.</summary>
    public sealed class PlayerSiegeState
    {
        public PlayerSiegeState(SiegeCampState? camp)
        {
            Camp = camp;
        }

        /// <summary>The camp, which besiegers build before anything else. Null for the besieged: the game shows them nothing of it.</summary>
        public SiegeCampState? Camp { get; }
    }

    /// <summary>How far the siege camp is, at one moment.</summary>
    public readonly struct SiegeCampState
    {
        public SiegeCampState(string title, float progress, bool isReady)
        {
            Title = title;
            Progress = progress;
            IsReady = isReady;
        }

        /// <summary>The game's own title of the bar that shows it: "Building Siege Camp".</summary>
        public string Title { get; }

        /// <summary>How much of it is built, from 0 to 1.</summary>
        public float Progress { get; }

        /// <summary>It is built, and the bar is gone.</summary>
        public bool IsReady { get; }
    }
}
