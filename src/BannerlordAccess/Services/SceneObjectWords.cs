namespace BannerlordAccess.Services
{
    /// <summary>
    /// Words for sittable scene objects as navigation targets (rounds 77 and 78). The
    /// seat's own word comes from the game ("Chair", "Sofa", "Log", "Ground" by the
    /// chair's type); the tavern board game's player seat is named for what it is for,
    /// since the sighted player tells it apart by the board on the table; an occupied
    /// seat names who sits there, as the sighted player sees the occupant — "you" for
    /// the player's own seat (round 91, the user's ask: among many chairs, which one is
    /// mine); a seat a character is walking to says "reserved" — the sighted player sees
    /// them heading for it, and the game refuses the seat once they arrive.
    /// </summary>
    public static class SceneObjectWords
    {
        public const string BoardGameSeat = "Board game seat";

        public const string DefaultSeat = "Chair";

        public const string Occupied = "occupied";

        public const string Reserved = "reserved";

        /// <summary>
        /// The player, where the scene names who sits on a seat, whom someone follows or
        /// leads, or who takes part with someone: the short word "you" of a row (round 139,
        /// the translation's fifth family), said in the language of the game's texts where a
        /// translation has it. The sentence around it is still the mod's English.
        /// </summary>
        public static string You() => ShortWords.You();

        /// <summary>The player sat down: a sighted player sees it happen, and the game says nothing.</summary>
        public const string Sitting = "Sitting.";

        /// <summary>The player stood up from a seat.</summary>
        public const string StandingUp = "Standing up.";

        /// <summary>F beside a seat that someone sits on.</summary>
        public const string SeatTaken = "The seat is taken.";

        /// <summary>F beside a free seat the game would not let the player use from where they stand.</summary>
        public const string SeatOutOfReach = "The seat is out of reach. Step closer.";

        /// <param name="occupiedBy">
        /// Null for a vacant seat; otherwise who sits there (the game's name for them, or
        /// <see cref="You"/>); a blank name still reads "occupied".
        /// </param>
        public static string DescribeChair(string? description, bool boardGameSeat, string? occupiedBy, bool reserved)
        {
            string name = boardGameSeat
                ? BoardGameSeat
                : string.IsNullOrWhiteSpace(description) ? DefaultSeat : description!.Trim();
            if (occupiedBy != null)
            {
                return string.IsNullOrWhiteSpace(occupiedBy)
                    ? $"{name}, {Occupied}"
                    : $"{name}, {Occupied} by {occupiedBy.Trim()}";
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
