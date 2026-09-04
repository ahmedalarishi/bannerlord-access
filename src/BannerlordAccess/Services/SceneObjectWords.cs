namespace BannerlordAccess.Services
{
    /// <summary>
    /// Words for sittable scene objects as navigation targets (round 77). The seat's own
    /// word comes from the game ("Chair", "Sofa", "Log", "Ground" by the chair's type);
    /// the tavern board game's player seat is named for what it is for, since the sighted
    /// player tells it apart by the board on the table; an occupied seat says so, as the
    /// sighted player sees the occupant.
    /// </summary>
    public static class SceneObjectWords
    {
        public const string BoardGameSeat = "Board game seat";

        public const string DefaultSeat = "Chair";

        public const string Occupied = "occupied";

        public static string DescribeChair(string? description, bool boardGameSeat, bool occupied)
        {
            string name = boardGameSeat
                ? BoardGameSeat
                : string.IsNullOrWhiteSpace(description) ? DefaultSeat : description!.Trim();
            return occupied ? $"{name}, {Occupied}" : name;
        }
    }
}
