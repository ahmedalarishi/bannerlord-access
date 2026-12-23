using System;
using System.Collections.Generic;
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
        /// <summary>The red of a plate, a party's and a settlement's alike, and of a name on a portrait beside a menu (<see cref="PortraitWords"/>).</summary>
        internal const string AtWarWithYou = "hostile";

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
        /// "2 quests available, your quest here, part of your quest": the quest pictures of a
        /// settlement's plate in range. Two of them say the last: the one beside the name, for a
        /// quest that needs someone there, and the marker above it, for a quest that needs the
        /// place itself. The plate has both also in a second look for the story's quests. The words
        /// are the same for all of them and are said once.
        /// </summary>
        /// <param name="available">The people's issues that nobody solves yet.</param>
        /// <param name="solvedWithoutAQuest">Those that are solved for the player without a quest, by a companion or by a lord's word.</param>
        /// <param name="givenHere">Each of the player's quests that has someone there: true for its giver, false for anyone else.</param>
        /// <param name="pointsAtThePlace">Whether one of the player's quests has the place itself among its targets.</param>
        public static string? Quests(int available, int solvedWithoutAQuest, IReadOnlyCollection<bool> givenHere, bool pointsAtThePlace)
        {
            int yours = solvedWithoutAQuest + givenHere.Count(given => given);
            return Join(
                available == 0 ? null : available == 1 ? QuestMarkerWords.Available : $"{available} quests available",
                yours == 0 ? null : yours == 1 ? QuestMarkerWords.Here : $"{yours} of your quests here",
                pointsAtThePlace || givenHere.Contains(false) ? QuestMarkerWords.PartOfQuest : null);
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
