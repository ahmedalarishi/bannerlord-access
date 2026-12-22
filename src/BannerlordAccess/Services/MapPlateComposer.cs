using System.Linq;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// What a name plate on the campaign map shows beside the name, in words: the color and the
    /// number of a party's plate, and the pictures and the banner of a settlement's (round 158).
    /// The adapter that reads the game says which of them the screen shows right now.
    /// </summary>
    public static class MapPlateComposer
    {
        /// <summary>
        /// "hostile, 12 troops". The plate's color tells an enemy, and its number counts who is fit
        /// to fight. Without a number where the plate shows a question mark, or no plate is shown.
        /// </summary>
        public static string? Party(bool isEnemy, int? troops)
        {
            return Join(
                isEnemy ? "hostile" : null,
                troops == null ? null : troops == 1 ? "1 troop" : $"{troops} troops");
        }

        /// <summary>
        /// "Sheep, quest available, Southern Empire". The picture above the name first, a siege or a
        /// rebellion; then those beside it in the game's order, what a village produces, a
        /// tournament and the quests; and last the banner, as the name of whose it is.
        /// </summary>
        public static string? Settlement(
            string? above, string? product, bool hasTournament, string? quests, string? kingdom)
        {
            return Join(above, product, hasTournament ? "tournament" : null, quests, kingdom);
        }

        private static string? Join(params string?[] parts)
        {
            string joined = string.Join(", ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
            return joined.Length == 0 ? null : joined;
        }
    }
}
