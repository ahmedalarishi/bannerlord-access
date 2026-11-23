namespace BannerlordAccess.Services
{
    /// <summary>
    /// Words for sittable scene objects as navigation targets (rounds 77 and 78). The
    /// seat's own word comes from the game ("Chair", "Sofa", "Log", "Ground" by the
    /// chair's type); the tavern board game's player seat is named for what it is for,
    /// since the sighted player tells it apart by the board on the table; an occupied
    /// seat says so, as the sighted player sees the occupant; a seat a character is
    /// walking to says "reserved" — the sighted player sees them heading for it, and
    /// the game refuses the seat once they arrive.
    /// </summary>
    public static class SceneObjectWords
    {
        public const string BoardGameSeat = "Board game seat";

        public const string DefaultSeat = "Chair";

        public const string Occupied = "occupied";

        public const string Reserved = "reserved";

        public static string DescribeChair(string? description, bool boardGameSeat, bool occupied, bool reserved)
        {
            string name = boardGameSeat
                ? BoardGameSeat
                : string.IsNullOrWhiteSpace(description) ? DefaultSeat : description!.Trim();
            if (occupied)
            {
                return $"{name}, {Occupied}";
            }

            return reserved ? $"{name}, {Reserved}" : name;
        }

        /// <summary>
        /// A door as the sighted prompt shows it (round 89): the destination ("Center",
        /// the location's own name, which the game uses as its door name) and the
        /// prompt's other line ("Door", or "Exit" for a mission exit), destination first.
        /// The field log read a bare "Center", which said nothing about being a door.
        /// </summary>
        public static string? DescribeDoor(string? destination, string? kind)
        {
            string place = destination?.Trim() ?? string.Empty;
            string what = kind?.Trim() ?? string.Empty;
            if (place.Length == 0)
            {
                return what.Length == 0 ? null : what;
            }

            return what.Length == 0 ? place : $"{place}, {what.ToLowerInvariant()}";
        }
    }
}
