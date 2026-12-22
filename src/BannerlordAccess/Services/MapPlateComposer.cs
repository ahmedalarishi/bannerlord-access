using System;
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
        /// <summary>The red of a plate, a party's and a settlement's alike.</summary>
        private const string AtWarWithYou = "hostile";

        /// <summary>
        /// "hostile, 12 troops". The plate's color tells an enemy, and its number counts who is fit
        /// to fight. Without a number where the plate shows a question mark, or no plate is shown.
        /// </summary>
        public static string? Party(bool isEnemy, int? troops)
        {
            return Join(
                isEnemy ? AtWarWithYou : null,
                troops == null ? null : troops == 1 ? "1 troop" : $"{troops} troops");
        }

        /// <summary>
        /// The color of a settlement's plate: red is "hostile", green "yours", for your own kingdom
        /// or your clan alone, and blue "allied". Black is for everyone else and has no word. The
        /// plate asks in this order, so a settlement that is two of them has the first.
        /// </summary>
        public static string? Side(bool isAtWar, bool isYourKingdoms, bool isAllied)
        {
            if (isAtWar)
            {
                return AtWarWithYou;
            }

            return isYourKingdoms ? "yours" : isAllied ? "allied" : null;
        }

        /// <summary>
        /// "Sheep, quest available, Southern Empire". The picture above the name first, a siege or a
        /// rebellion; then those beside it in the game's order, what a village produces, a
        /// tournament and the quests; and last the banner, as the name of whose it is. A tournament
        /// and the quests have their pictures only in range (<see cref="IsInRange"/>): out of it
        /// they are not even asked for.
        /// </summary>
        public static string? Settlement(
            string? above, string? product, bool isInRange, Func<bool> hasTournament, Func<string?> quests, string? kingdom)
        {
            return Join(
                above,
                product,
                isInRange && hasTournament() ? "tournament" : null,
                isInRange ? quests() : null,
                kingdom);
        }

        /// <summary>
        /// Whether a settlement's plate shows the pictures that go with the distance: near enough to
        /// the player's party, or for a hideout as long as it is found (SettlementNameplateVM.IsInRange,
        /// read from the game's code, v1.5.7).
        /// </summary>
        public static bool IsInRange(bool isHideout, bool isVisible, bool isInspected) => isHideout ? isVisible : isInspected;

        private static string? Join(params string?[] parts)
        {
            string joined = string.Join(", ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
            return joined.Length == 0 ? null : joined;
        }
    }
}
